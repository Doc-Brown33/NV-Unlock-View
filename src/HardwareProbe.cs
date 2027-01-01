using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace NvUnlockView
{
    public static class HardwareProbe
    {
        // CUDA Driver API (nvcuda.dll — shipped with every NVIDIA driver)
        private const int CU_DEVICE_ATTRIBUTE_MULTIPROCESSOR_COUNT = 16;
        private const int CU_DEVICE_ATTRIBUTE_CLOCK_RATE = 13;
        private const int CU_DEVICE_ATTRIBUTE_PCI_BUS_ID = 33;
        private const int CU_DEVICE_ATTRIBUTE_PCI_DEVICE_ID = 34;
        private const int CU_DEVICE_ATTRIBUTE_L2_CACHE_SIZE = 38;
        private const int CU_DEVICE_ATTRIBUTE_PCI_DOMAIN_ID = 50;
        private const int CU_DEVICE_ATTRIBUTE_COMPUTE_CAPABILITY_MAJOR = 75;
        private const int CU_DEVICE_ATTRIBUTE_COMPUTE_CAPABILITY_MINOR = 76;

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuInit(uint flags);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuDeviceGetCount(out int count);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuDeviceGet(out int device, int ordinal);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuDeviceGetAttribute(out int pi, int attrib, int dev);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuDeviceTotalMem_v2(out UIntPtr bytes, int dev);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        private static extern int cuDeviceGetName(StringBuilder name, int len, int dev);

        public static string NormalizeBdf(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            // Accept "00000000:01:00.0", "0000:01:00.0", "01:00.0"
            var m = Regex.Match(raw.Trim(), @"([0-9a-fA-F]{2}):([0-9a-fA-F]{2})\.([0-9a-fA-F])$");
            if (!m.Success) return raw.Trim().ToLowerInvariant();
            return string.Format("{0}:{1}.{2}", m.Groups[1].Value.ToLowerInvariant(), m.Groups[2].Value.ToLowerInvariant(), m.Groups[3].Value.ToLowerInvariant());
        }

        public static string NormalizePciId(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string s = raw.Trim().ToLowerInvariant();
            // "0x24b010de" -> "10de:24b0"
            var mHex = Regex.Match(s, @"^0x([0-9a-f]{4})([0-9a-f]{4})$");
            if (mHex.Success)
                return mHex.Groups[2].Value + ":" + mHex.Groups[1].Value;
            var mColon = Regex.Match(s, @"([0-9a-f]{4}):([0-9a-f]{4})");
            if (mColon.Success)
                return mColon.Groups[1].Value + ":" + mColon.Groups[2].Value;
            return s;
        }

        public static List<GpuLiveInfo> ProbeAllGpus()
        {
            var gpus = QueryNvidiaSmiCsv();
            EnrichWithNvidiaSmiVerbose(gpus);
            EnrichWithCuda(gpus);
            EnrichWithDriverRegistry(gpus);
            return gpus;
        }

        private static string RunHidden(string fileName, string args, int timeoutMs = 8000)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = args,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                var outSb = new StringBuilder();
                using (var proc = Process.Start(psi))
                {
                    if (proc == null) return "";
                    proc.OutputDataReceived += (s, e) => { if (e.Data != null) lock (outSb) outSb.AppendLine(e.Data); };
                    // Drain stderr to avoid OS pipe buffer deadlock
                    proc.ErrorDataReceived += (s, e) => { };
                    proc.BeginOutputReadLine();
                    proc.BeginErrorReadLine();
                    if (!proc.WaitForExit(timeoutMs))
                    {
                        try { proc.Kill(); } catch { }
                        return "";
                    }
                    proc.WaitForExit();
                }
                lock (outSb) return outSb.ToString();
            }
            catch
            {
                return "";
            }
        }

        public static string FindNvidiaSmi()
        {
            string sys = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "nvidia-smi.exe");
            if (File.Exists(sys)) return sys;
            string pf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"NVIDIA Corporation\NVSMI\nvidia-smi.exe");
            if (File.Exists(pf)) return pf;
            return "nvidia-smi.exe";
        }

        private static List<GpuLiveInfo> QueryNvidiaSmiCsv()
        {
            var list = new List<GpuLiveInfo>();
            string smi = FindNvidiaSmi();
            string outText = RunHidden(smi,
                "--query-gpu=index,name,pci.bus_id,pci.device_id,pci.sub_device_id,vbios_version,driver_version,memory.total,pcie.link.gen.current,pcie.link.gen.max,pcie.link.width.current,pcie.link.width.max,power.limit,power.max_limit,driver_model.current,driver_model.pending,display_active,pstate,ecc.mode.current --format=csv,noheader");
            if (string.IsNullOrWhiteSpace(outText)) return list;

            foreach (string rawLine in outText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = rawLine.Split(',');
                if (parts.Length < 12) continue;
                var g = new GpuLiveInfo
                {
                    Index = ParseInt(parts[0]),
                    Name = parts[1].Trim(),
                    Bdf = NormalizeBdf(parts[2]),
                    PciDeviceId = NormalizePciId(parts[3]),
                    SubsysId = NormalizePciId(parts[4]),
                    Vbios = parts[5].Trim(),
                    DriverVersion = parts[6].Trim(),
                    VramMiB = ParseLeadingInt(parts[7]),
                    PcieGenCurrent = ParseInt(parts[8]),
                    PcieGenMax = ParseInt(parts[9]),
                    PcieWidthCurrent = ParseInt(parts[10]),
                    PcieWidthMax = ParseInt(parts[11]),
                    PowerLimitW = CleanNa(parts.Length > 12 ? parts[12] : ""),
                    PowerMaxW = CleanNa(parts.Length > 13 ? parts[13] : ""),
                    DriverModelCurrent = CleanNa(parts.Length > 14 ? parts[14] : ""),
                    DriverModelPending = CleanNa(parts.Length > 15 ? parts[15] : ""),
                    DisplayActive = parts.Length > 16 && string.Equals(parts[16].Trim(), "Enabled", StringComparison.OrdinalIgnoreCase),
                    PState = parts.Length > 17 ? parts[17].Trim() : "",
                    EccEnabled = parts.Length > 18 && string.Equals(parts[18].Trim(), "Enabled", StringComparison.OrdinalIgnoreCase)
                };
                list.Add(g);
            }
            return list;
        }

        private static void EnrichWithNvidiaSmiVerbose(List<GpuLiveInfo> gpus)
        {
            if (gpus.Count == 0) return;
            string smi = FindNvidiaSmi();
            string text = RunHidden(smi, "-q", 10000);
            if (string.IsNullOrWhiteSpace(text)) return;

            // Split by "GPU 0000" blocks
            string[] blocks = Regex.Split(text, @"(?m)^GPU\s+[0-9A-Fa-f]{4,8}:");
            // blocks[0] is header; each subsequent block corresponds to a GPU
            var bdfMatches = Regex.Matches(text, @"(?m)^GPU\s+([0-9A-Fa-f]{4,8}:[0-9A-Fa-f]{2}:[0-9A-Fa-f]{2}\.[0-9A-Fa-f])");
            for (int i = 0; i < bdfMatches.Count && i + 1 < blocks.Length; i++)
            {
                string bdf = NormalizeBdf(bdfMatches[i].Groups[1].Value);
                string body = blocks[i + 1];
                GpuLiveInfo target = gpus.Find(x => x.Bdf == bdf);
                if (target == null && i < gpus.Count) target = gpus[i];
                if (target == null) continue;

                var mGsp = Regex.Match(body, @"GSP Firmware Version\s*:\s*(.+)");
                if (mGsp.Success) target.GspVersion = mGsp.Groups[1].Value.Trim();

                var mBar1 = Regex.Match(body, @"BAR1 Memory Usage\s*\r?\n\s*Total\s*:\s*(\d+)\s*MiB");
                if (mBar1.Success) target.Bar1TotalMiB = ParseInt(mBar1.Groups[1].Value);
            }
        }

        private static void EnrichWithCuda(List<GpuLiveInfo> gpus)
        {
            try
            {
                if (cuInit(0) != 0) return;
                int count;
                if (cuDeviceGetCount(out count) != 0 || count <= 0) return;

                for (int i = 0; i < count; i++)
                {
                    int dev;
                    if (cuDeviceGet(out dev, i) != 0) continue;

                    int bus = 0, slot = 0, sm = 0, maj = 0, min = 0, l2 = 0, clk = 0;
                    cuDeviceGetAttribute(out bus, CU_DEVICE_ATTRIBUTE_PCI_BUS_ID, dev);
                    cuDeviceGetAttribute(out slot, CU_DEVICE_ATTRIBUTE_PCI_DEVICE_ID, dev);
                    cuDeviceGetAttribute(out sm, CU_DEVICE_ATTRIBUTE_MULTIPROCESSOR_COUNT, dev);
                    cuDeviceGetAttribute(out maj, CU_DEVICE_ATTRIBUTE_COMPUTE_CAPABILITY_MAJOR, dev);
                    cuDeviceGetAttribute(out min, CU_DEVICE_ATTRIBUTE_COMPUTE_CAPABILITY_MINOR, dev);
                    cuDeviceGetAttribute(out l2, CU_DEVICE_ATTRIBUTE_L2_CACHE_SIZE, dev);
                    cuDeviceGetAttribute(out clk, CU_DEVICE_ATTRIBUTE_CLOCK_RATE, dev);

                    string bdf = string.Format("{0:x2}:{1:x2}.0", bus, slot);
                    GpuLiveInfo target = gpus.Find(x => x.Bdf == bdf);
                    if (target == null)
                    {
                        var sb = new StringBuilder(256);
                        cuDeviceGetName(sb, sb.Capacity, dev);
                        UIntPtr memBytes;
                        int memMiB = 0;
                        if (cuDeviceTotalMem_v2(out memBytes, dev) == 0)
                            memMiB = (int)(memBytes.ToUInt64() / (1024UL * 1024UL));
                        target = new GpuLiveInfo
                        {
                            Index = gpus.Count,
                            Name = sb.ToString().Trim(),
                            Bdf = bdf,
                            VramMiB = memMiB
                        };
                        gpus.Add(target);
                    }

                    target.CudaProbed = true;
                    target.SmCount = sm;
                    target.CcMajor = maj;
                    target.CcMinor = min;
                    target.L2CacheBytes = l2;
                    target.ClockKhz = clk;
                }
            }
            catch
            {
                // nvcuda.dll absent or driver unavailable — degrade gracefully
            }
        }

        private static void EnrichWithDriverRegistry(List<GpuLiveInfo> gpus)
        {
            if (gpus.Count == 0) return;
            try
            {
                // Resolve ONLY active nvlddmkm-bound driver class keys (no ghost adapters from old installs)
                var activeClassRelPaths = new List<string>();
                using (var enumKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\nvlddmkm\Enum"))
                {
                    if (enumKey != null)
                    {
                        foreach (string vn in enumKey.GetValueNames())
                        {
                            int dummy;
                            if (!int.TryParse(vn, out dummy)) continue;
                            string pnpId = enumKey.GetValue(vn) as string;
                            if (string.IsNullOrEmpty(pnpId) || pnpId.IndexOf("VEN_10DE", StringComparison.OrdinalIgnoreCase) < 0)
                                continue;
                            using (var devKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\" + pnpId))
                            {
                                if (devKey == null) continue;
                                string drvRel = devKey.GetValue("Driver") as string;
                                if (!string.IsNullOrEmpty(drvRel) && !activeClassRelPaths.Contains(drvRel))
                                    activeClassRelPaths.Add(drvRel);
                            }
                        }
                    }
                }

                var assigned = new HashSet<GpuLiveInfo>();
                foreach (string relPath in activeClassRelPaths)
                {
                    using (var sk = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\" + relPath))
                    {
                        if (sk == null) continue;
                        string matchId = sk.GetValue("MatchingDeviceId") as string ?? "";
                        var mDev = Regex.Match(matchId, @"dev_([0-9a-fA-F]{4})", RegexOptions.IgnoreCase);
                        if (!mDev.Success) continue;
                        string devHex = "10de:" + mDev.Groups[1].Value.ToLowerInvariant();

                        object gspObj = sk.GetValue("EnableGpuFirmware");
                        object rtd3Obj = sk.GetValue("EnableRuntimePowerManagement");

                        // Prefer assigning each active class key to an unassigned GPU with the matching PCI ID
                        GpuLiveInfo target = gpus.Find(g => !assigned.Contains(g) && g.PciDeviceId == devHex);
                        if (target == null) target = gpus.Find(g => g.PciDeviceId == devHex);
                        if (target != null)
                        {
                            assigned.Add(target);
                            if (gspObj != null) target.RegEnableGpuFirmware = Convert.ToInt32(gspObj);
                            if (rtd3Obj != null) target.RegEnableRuntimePowerManagement = Convert.ToInt32(rtd3Obj);
                        }
                    }
                }
            }
            catch
            {
                // Registry read failed — non-fatal
            }
        }

        public static void GetArchitectureSpecs(GpuLiveInfo live, LoaderGpuReport loader, out string archLabel, out int cudaPerSm, out int tensorPerSm, out int rtPerSm, out bool hasRtTensor)
        {
            string dev = (live != null ? live.PciDeviceId : (loader != null ? loader.PciDeviceId : "")).ToLowerInvariant();
            string fam = (loader != null ? loader.AssetFamily : "").ToLowerInvariant();
            int devNum = 0;
            var m = Regex.Match(dev, @"10de:([0-9a-f]{4})");
            if (m.Success) int.TryParse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out devNum);

            bool isTu11x = fam == "tu11x" || (devNum >= 0x1F81 && devNum <= 0x1FFF) || (devNum >= 0x2182 && devNum <= 0x21D1);
            int maj = live != null ? live.CcMajor : 0;
            int min = live != null ? live.CcMinor : 0;

            if (maj == 7 && min == 5)
            {
                archLabel = isTu11x ? "Turing (GTX 16 · TU11x)" : "Turing (RTX 20 / TU10x)";
                cudaPerSm = 64;
                tensorPerSm = isTu11x ? 0 : 8;
                rtPerSm = isTu11x ? 0 : 1;
                hasRtTensor = !isTu11x;
            }
            else if (maj == 7 && min == 0)
            {
                archLabel = "Volta (GV100)";
                cudaPerSm = 64; tensorPerSm = 8; rtPerSm = 0; hasRtTensor = true;
            }
            else if (maj == 6)
            {
                archLabel = "Pascal";
                cudaPerSm = (min == 0) ? 64 : 128; tensorPerSm = 0; rtPerSm = 0; hasRtTensor = false;
            }
            else if (maj > 0 && maj <= 5)
            {
                archLabel = maj == 5 ? "Maxwell" : "Kepler/Legacy";
                cudaPerSm = 128; tensorPerSm = 0; rtPerSm = 0; hasRtTensor = false;
            }
            else if (maj == 8 && min == 0)
            {
                archLabel = "Ampere (GA100)";
                cudaPerSm = 64; tensorPerSm = 4; rtPerSm = 0; hasRtTensor = true;
            }
            else if (maj == 8 && min == 9)
            {
                archLabel = "Ada Lovelace (AD10x)";
                cudaPerSm = 128; tensorPerSm = 4; rtPerSm = 1; hasRtTensor = true;
            }
            else if (maj == 8 && min >= 6)
            {
                archLabel = "Ampere (GA10x)";
                cudaPerSm = 128; tensorPerSm = 4; rtPerSm = 1; hasRtTensor = true;
            }
            else if (maj == 9 && min == 0)
            {
                archLabel = "Hopper (GH100)";
                cudaPerSm = 128; tensorPerSm = 4; rtPerSm = 0; hasRtTensor = true;
            }
            else if (maj >= 10)
            {
                archLabel = "Blackwell";
                cudaPerSm = 128; tensorPerSm = 4; rtPerSm = 1; hasRtTensor = true;
            }
            else
            {
                // Fallback from family when CUDA wasn't probed
                if (fam == "tu10x") { archLabel = "Turing (TU10x)"; cudaPerSm = 64; tensorPerSm = 8; rtPerSm = 1; hasRtTensor = true; }
                else if (fam == "tu11x") { archLabel = "Turing (TU11x)"; cudaPerSm = 64; tensorPerSm = 0; rtPerSm = 0; hasRtTensor = false; }
                else if (fam == "ga102" || fam == "ga10x") { archLabel = "Ampere (GA10x)"; cudaPerSm = 128; tensorPerSm = 4; rtPerSm = 1; hasRtTensor = true; }
                else if (fam == "ad102" || fam == "ad10x") { archLabel = "Ada Lovelace (AD10x)"; cudaPerSm = 128; tensorPerSm = 4; rtPerSm = 1; hasRtTensor = true; }
                else { archLabel = "NVIDIA"; cudaPerSm = 128; tensorPerSm = 0; rtPerSm = 0; hasRtTensor = false; }
            }
        }

        private static string CleanNa(string s)
        {
            string t = (s ?? "").Trim();
            if (string.Equals(t, "N/A", StringComparison.OrdinalIgnoreCase) || string.Equals(t, "[N/A]", StringComparison.OrdinalIgnoreCase))
                return "";
            return t;
        }

        private static int ParseInt(string s)
        {
            int v;
            return int.TryParse((s ?? "").Trim(), out v) ? v : 0;
        }

        private static int ParseLeadingInt(string s)
        {
            var m = Regex.Match(s ?? "", @"\d+");
            return m.Success ? ParseInt(m.Value) : 0;
        }
    }
}
