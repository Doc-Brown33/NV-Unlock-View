using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace NvUnlockView
{
    public static class LogParsers
    {
        public static string FindLoaderLog(string preferredDir)
        {
            if (!string.IsNullOrEmpty(preferredDir))
            {
                string direct = Path.Combine(preferredDir, "loader.log");
                if (File.Exists(direct)) return direct;
                string root = Path.GetPathRoot(preferredDir);
                if (!string.IsNullOrEmpty(root))
                {
                    string atRoot = Path.Combine(root, "loader.log");
                    if (File.Exists(atRoot)) return atRoot;
                }
            }
            // Scan mounted drives (prefer removable/FAT32 USB sticks first, system drive last)
            string sysRoot = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
            var drives = new List<DriveInfo>();
            foreach (var d in DriveInfo.GetDrives())
            {
                try { if (d.IsReady) drives.Add(d); } catch { }
            }
            drives.Sort((a, b) =>
            {
                int sa = DrivePriority(a, sysRoot);
                int sb = DrivePriority(b, sysRoot);
                if (sa != sb) return sb.CompareTo(sa);
                return string.Compare(a.RootDirectory.FullName, b.RootDirectory.FullName, StringComparison.OrdinalIgnoreCase);
            });
            foreach (var drv in drives)
            {
                try
                {
                    string p = Path.Combine(drv.RootDirectory.FullName, "loader.log");
                    if (File.Exists(p)) return p;
                }
                catch { }
            }
            return "";
        }

        private static int DrivePriority(DriveInfo d, string sysRoot)
        {
            int score = 0;
            try
            {
                if (string.Equals(d.RootDirectory.FullName, sysRoot, StringComparison.OrdinalIgnoreCase)) return -10;
                if (d.DriveType == DriveType.Removable) score += 2;
                if (string.Equals(d.DriveFormat, "FAT32", StringComparison.OrdinalIgnoreCase)) score += 1;
            }
            catch { }
            return score;
        }

        public static string FindSsdiagExe(string preferredDir)
        {
            var dirs = new List<string>();
            if (!string.IsNullOrEmpty(preferredDir))
            {
                dirs.Add(preferredDir);
                string root = Path.GetPathRoot(preferredDir);
                if (!string.IsNullOrEmpty(root) && !string.Equals(root, preferredDir, StringComparison.OrdinalIgnoreCase))
                    dirs.Add(root);
            }
            foreach (string d in dirs)
            {
                try
                {
                    if (!Directory.Exists(d)) continue;
                    string[] hits = Directory.GetFiles(d, "ssdiag*.exe", SearchOption.TopDirectoryOnly);
                    if (hits.Length > 0)
                    {
                        // Prefer newest modified (e.g. hotfix)
                        Array.Sort(hits, (a, b) => File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a)));
                        return hits[0];
                    }
                }
                catch { }
            }
            return "";
        }

        public static LoaderLogSummary ParseLoaderLogFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            string text = File.ReadAllText(path);
            var sum = ParseLoaderLogText(text);
            sum.FilePath = path;
            sum.LastWriteTimeUtc = File.GetLastWriteTimeUtc(path);
            return sum;
        }

        public static LoaderLogSummary ParseLoaderLogText(string text)
        {
            var summary = new LoaderLogSummary();
            if (string.IsNullOrEmpty(text)) return summary;

            var gpuByBdf = new Dictionary<string, LoaderGpuReport>(StringComparer.OrdinalIgnoreCase);
            Func<string, LoaderGpuReport> getGpu = bdf =>
            {
                string norm = HardwareProbe.NormalizeBdf(bdf);
                LoaderGpuReport g;
                if (!gpuByBdf.TryGetValue(norm, out g))
                {
                    g = new LoaderGpuReport { Bdf = norm };
                    gpuByBdf[norm] = g;
                    summary.Gpus.Add(g);
                }
                return g;
            };

            LoaderGpuReport enumCur = null;
            LoaderGpuReport txCur = null;

            foreach (string rawLine in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = rawLine.Trim();

                // Version banner: "nv-uefi-unlocker v2.2.0" / "v2.3.0-rc7"
                if (string.IsNullOrEmpty(summary.LoaderVersion))
                {
                    var mv = Regex.Match(line, @"nv-uefi-unlocker\s+(v?\d+\.\d+\.\d+(?:-[A-Za-z0-9._-]+)?)");
                    if (mv.Success) summary.LoaderVersion = mv.Groups[1].Value;
                }
                if (line.IndexOf("READONLY BUILD", StringComparison.OrdinalIgnoreCase) >= 0)
                    summary.IsReadOnlyBuild = true;

                // Enumeration GPU header: "NVIDIA GPU? 0000:01:00.0 device 24b0"
                var mEnum = Regex.Match(line, @"NVIDIA GPU\?\s+([0-9a-fA-F:.\-]+)\s+device\s+([0-9a-fA-F]{4})");
                if (mEnum.Success)
                {
                    enumCur = getGpu(mEnum.Groups[1].Value);
                    enumCur.PciDeviceId = "10de:" + mEnum.Groups[2].Value.ToLowerInvariant();
                    continue;
                }

                // Enumeration BAR1 info: "BAR1 supported [32G/16G/...] current 32768 MiB"
                if (enumCur != null && line.Contains("BAR1 supported"))
                {
                    var mCur = Regex.Match(line, @"current\s+(\d+)\s*MiB", RegexOptions.IgnoreCase);
                    if (mCur.Success)
                    {
                        enumCur.Bar1BeforeMiB = ParseInt(mCur.Groups[1].Value);
                        if (enumCur.Bar1AfterMiB == 0) enumCur.Bar1AfterMiB = enumCur.Bar1BeforeMiB;
                    }
                    var mSup = Regex.Match(line, @"BAR1 supported\s*\[([^\]]+)\]");
                    if (mSup.Success)
                        enumCur.Bar1MaxSupportedMiB = ParseMaxSizeTokenMiB(mSup.Groups[1].Value);
                    continue;
                }

                // Transaction target header: "TX: ===== target 1/2: 10de:24b0 @ 0000:01:00.0 ====="
                var mTgt = Regex.Match(line, @"TX:\s*=+\s*target\s+\d+/\d+:\s*([0-9a-fA-F]{4}:[0-9a-fA-F]{4})\s*@\s*([0-9a-fA-F:.]+)");
                if (mTgt.Success)
                {
                    txCur = getGpu(mTgt.Groups[2].Value);
                    txCur.PciDeviceId = mTgt.Groups[1].Value.ToLowerInvariant();
                    continue;
                }

                // Fallback single-GPU TPC-EDIT without TX header (e.g. excerpt logs)
                if (txCur == null)
                {
                    var mArm = Regex.Match(line, @"TPC-EDIT:\s*ARMED for\s+([0-9a-fA-F]{4}:[0-9a-fA-F]{4})");
                    if (mArm.Success)
                    {
                        txCur = summary.Gpus.Count > 0 ? summary.Gpus[0] : getGpu("01:00.0");
                        txCur.PciDeviceId = mArm.Groups[1].Value.ToLowerInvariant();
                    }
                }

                if (txCur == null) continue;

                // Asset family
                var mFam = Regex.Match(line, @"asset family '([^']+)'");
                if (mFam.Success) txCur.AssetFamily = mFam.Groups[1].Value.Trim();

                // Skipped
                if (line.Contains("TX: skip") || line.Contains("OUT-OF-SCOPE"))
                {
                    txCur.Skipped = true;
                    txCur.SkipReason = line;
                }

                // PLM flip: "PLM flip 0xffffff8f -> 0xffffffff"
                var mPlm = Regex.Match(line, @"PLM flip\s+(0x[0-9a-fA-F]+)\s*->\s*(0x[0-9a-fA-F]+)");
                if (mPlm.Success)
                {
                    txCur.PlmBefore = mPlm.Groups[1].Value.ToLowerInvariant();
                    txCur.PlmAfter = mPlm.Groups[2].Value.ToLowerInvariant();
                    txCur.PlmOpen = txCur.PlmAfter == "0xffffffff";
                }

                // Selector read/write SS0 & SS1
                var mSs0R = Regex.Match(line, @"selector read:\s*SS0=(0x[0-9a-fA-F]+)");
                if (mSs0R.Success) txCur.Ss0Before = mSs0R.Groups[1].Value.ToLowerInvariant();
                var mSs0W = Regex.Match(line, @"selector write:\s*SS0=(0x[0-9a-fA-F]+)");
                if (mSs0W.Success) txCur.Ss0After = mSs0W.Groups[1].Value.ToLowerInvariant();

                var mSs1R = Regex.Match(line, @"selector read:\s*SS1=(0x[0-9a-fA-F]+)");
                if (mSs1R.Success) txCur.Ss1Before = mSs1R.Groups[1].Value.ToLowerInvariant();
                var mSs1W = Regex.Match(line, @"selector write:\s*SS1=(0x[0-9a-fA-F]+)");
                if (mSs1W.Success) txCur.Ss1After = mSs1W.Groups[1].Value.ToLowerInvariant();

                // POST-PASS2 / POST-GOP / HANDOFF-OUT / SELECTOR RESULT
                var mPost = Regex.Match(line, @"(?:POST-PASS2|POST-GOP|HANDOFF-OUT|SELECTOR RESULT).*?SS0=(0x[0-9a-fA-F]+).*?SS1=(0x[0-9a-fA-F]+)", RegexOptions.IgnoreCase);
                if (mPost.Success)
                {
                    txCur.Ss0After = mPost.Groups[1].Value.ToLowerInvariant();
                    txCur.Ss1After = mPost.Groups[2].Value.ToLowerInvariant();
                    txCur.SsUnlocked = txCur.Ss0After != "0x0" && txCur.Ss0After != "0x00000000";
                }
                var mFeat = Regex.Match(line, @"FEAT_PLM=(0x[0-9a-fA-F]+)", RegexOptions.IgnoreCase);
                if (mFeat.Success)
                {
                    txCur.PlmAfter = mFeat.Groups[1].Value.ToLowerInvariant();
                    txCur.PlmOpen = txCur.PlmAfter == "0xffffffff";
                }

                // Quadro (ignore negative status lines)
                if (line.IndexOf("Quadro", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    line.IndexOf("not enabled", StringComparison.OrdinalIgnoreCase) < 0 &&
                    line.IndexOf("disabled", StringComparison.OrdinalIgnoreCase) < 0 &&
                    (line.Contains("0x03900888") ||
                     (line.IndexOf("enabled", StringComparison.OrdinalIgnoreCase) >= 0) ||
                     (line.Contains("READOUT_0") && !Regex.IsMatch(line, @"READOUT_0\s*=\s*0x0+\b", RegexOptions.IgnoreCase))))
                {
                    txCur.QuadroDetected = true;
                    txCur.QuadroRaw = line;
                }

                // TPC-EDIT die geometry: "TPC-EDIT: DIE TU106 (...) 3 GPC x 6 TPC = 18 TPC / 36 SM full-die"
                var mDie = Regex.Match(line, @"TPC-EDIT:\s*DIE\s+([A-Za-z0-9_]+).*?(\d+)\s*GPC\s*x\s*(\d+)\s*TPC\s*=\s*(\d+)\s*TPC\s*/\s*(\d+)\s*SM");
                if (mDie.Success)
                {
                    txCur.TpcEditRan = true;
                    txCur.DieName = mDie.Groups[1].Value;
                    txCur.FullDieGpcs = ParseInt(mDie.Groups[2].Value);
                    txCur.FullDieTpcs = ParseInt(mDie.Groups[4].Value);
                    txCur.FullDieSms = ParseInt(mDie.Groups[5].Value);
                }

                // GPC-LEVEL DISABLE before=0x1 after=0x0 ... touched=true
                var mGpc = Regex.Match(line, @"TPC-EDIT:\s*GPC-LEVEL\s+DISABLE\s+before=(0x[0-9a-fA-F]+)\s+after=(0x[0-9a-fA-F]+)");
                if (mGpc.Success && txCur.FullDieGpcs > 0)
                {
                    int bMask = ParseHex(mGpc.Groups[1].Value);
                    int aMask = ParseHex(mGpc.Groups[2].Value);
                    txCur.GpcsBefore = Math.Max(0, txCur.FullDieGpcs - PopCount(bMask, txCur.FullDieGpcs));
                    txCur.GpcsAfter = Math.Max(0, txCur.FullDieGpcs - PopCount(aMask, txCur.FullDieGpcs));
                    txCur.GpcUnlockTouched = line.Contains("touched=true") || (txCur.GpcsAfter > txCur.GpcsBefore);
                }

                // TPC-EDIT STATUS: "active_tpcs=7->18 active_sms=14->36" or "RESULT OK - active TPC 7 -> 18, SM 14 -> 36"
                var mStat = Regex.Match(line, @"active_tpcs=(\d+)->(\d+)\s+active_sms=(\d+)->(\d+)");
                if (mStat.Success)
                {
                    txCur.TpcEditRan = true;
                    txCur.TpcsBefore = ParseInt(mStat.Groups[1].Value);
                    txCur.TpcsAfter = ParseInt(mStat.Groups[2].Value);
                    txCur.SmsBefore = ParseInt(mStat.Groups[3].Value);
                    txCur.SmsAfter = ParseInt(mStat.Groups[4].Value);
                }
                else
                {
                    var mRes = Regex.Match(line, @"active\s+TPC\s+(\d+)\s*->\s*(\d+),\s*SM\s+(\d+)\s*->\s*(\d+)");
                    if (mRes.Success)
                    {
                        txCur.TpcEditRan = true;
                        txCur.TpcsBefore = ParseInt(mRes.Groups[1].Value);
                        txCur.TpcsAfter = ParseInt(mRes.Groups[2].Value);
                        txCur.SmsBefore = ParseInt(mRes.Groups[3].Value);
                        txCur.SmsAfter = ParseInt(mRes.Groups[4].Value);
                    }
                }

                // ReBAR resize lines in v2.3+: "ReBAR: ... 256 MiB -> 16384 MiB" or "aperture=16384 MiB"
                if (line.IndexOf("REBAR", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var mRb = Regex.Match(line, @"(\d+)\s*MiB\s*->\s*(\d+)\s*MiB", RegexOptions.IgnoreCase);
                    if (mRb.Success)
                    {
                        txCur.RebarAttempted = true;
                        txCur.Bar1BeforeMiB = ParseInt(mRb.Groups[1].Value);
                        txCur.Bar1AfterMiB = ParseInt(mRb.Groups[2].Value);
                        txCur.RebarChanged = txCur.Bar1AfterMiB > txCur.Bar1BeforeMiB;
                    }
                }

                // Canary & Final
                if (line.IndexOf("canary=intact", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("CANARY=intact", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    txCur.CanarySeen = true;
                    txCur.CanaryIntact = true;
                }
                else if (line.IndexOf("canary=cleared", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    txCur.CanarySeen = true;
                    txCur.CanaryIntact = false;
                }

                if (line.Contains("FINAL: transaction complete"))
                    txCur.TransactionComplete = true;
            }

            // Finalize SS flag if SS0After is non-zero
            foreach (var g in summary.Gpus)
            {
                if (!string.IsNullOrEmpty(g.Ss0After) && g.Ss0After != "0x0" && g.Ss0After != "0x00000000")
                    g.SsUnlocked = true;
                if (g.GpcsBefore == 0 && g.FullDieGpcs > 0 && g.GpcsAfter == 0)
                {
                    g.GpcsBefore = g.FullDieGpcs;
                    g.GpcsAfter = g.FullDieGpcs;
                }
            }

            return summary;
        }

        public static List<SsdiagGpuReport> ParseSsdiagOutput(string text)
        {
            var reports = new List<SsdiagGpuReport>();
            if (string.IsNullOrEmpty(text)) return reports;

            var invByIndex = new Dictionary<int, SsdiagGpuReport>();
            SsdiagGpuReport cur = null;
            foreach (string rawLine in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = Regex.Replace(rawLine, @"\x1B\[[0-9;]*[A-Za-z]", "").Trim();
                if (string.IsNullOrEmpty(line)) continue;

                // End of --inventory block: prevent post-inventory lines from attaching to last inventory GPU
                if (line.IndexOf("end inventory", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    cur = null;
                    continue;
                }

                // Detect inventory GPU header: "GPU 1 PCI: 10de:24b0 SUBSYS ... BDF 01:00.0"
                var mGpu = Regex.Match(line, @"GPU\s+(\d+)\s+PCI:\s*([0-9a-fA-F]{4}:[0-9a-fA-F]{4}).*?BDF\s+([0-9a-fA-F:.]+)");
                if (mGpu.Success)
                {
                    int gpuNum = ParseInt(mGpu.Groups[1].Value);
                    string pciId = mGpu.Groups[2].Value.ToLowerInvariant();
                    string bdf = HardwareProbe.NormalizeBdf(mGpu.Groups[3].Value);
                    cur = reports.Find(r => r.Bdf == bdf);
                    if (cur == null)
                    {
                        cur = new SsdiagGpuReport { Bdf = bdf, PciDeviceId = pciId };
                        reports.Add(cur);
                    }
                    else if (string.IsNullOrEmpty(cur.PciDeviceId))
                    {
                        cur.PciDeviceId = pciId;
                    }
                    invByIndex[gpuNum] = cur;
                    continue;
                }

                // Detect ssdiag 0.9.14 per-card dump header: "===== GPU 1/2: PCI\VEN_10DE&DEV_24B0&... ====="
                var mDump = Regex.Match(line, @"^={3,}\s*GPU\s+(\d+)\s*/\s*(\d+)\s*:\s*(.+?)\s*={3,}$");
                if (mDump.Success)
                {
                    int gpuNum = ParseInt(mDump.Groups[1].Value);
                    string desc = mDump.Groups[3].Value;
                    SsdiagGpuReport mapped;
                    if (invByIndex.TryGetValue(gpuNum, out mapped))
                    {
                        cur = mapped;
                    }
                    else if (gpuNum >= 1 && gpuNum <= reports.Count)
                    {
                        cur = reports[gpuNum - 1];
                        invByIndex[gpuNum] = cur;
                    }
                    else
                    {
                        cur = new SsdiagGpuReport();
                        var mVenDev = Regex.Match(desc, @"VEN_([0-9a-fA-F]{4})&DEV_([0-9a-fA-F]{4})", RegexOptions.IgnoreCase);
                        if (mVenDev.Success)
                            cur.PciDeviceId = (mVenDev.Groups[1].Value + ":" + mVenDev.Groups[2].Value).ToLowerInvariant();
                        reports.Add(cur);
                        invByIndex[gpuNum] = cur;
                    }
                    continue;
                }

                // Legacy per-card header fallback
                var mSec = Regex.Match(line, @"===\s*GPU\s*\d+.*?([0-9a-fA-F]{4}:[0-9a-fA-F]{4}).*?([0-9a-fA-F]{2}:[0-9a-fA-F]{2}\.[0-9a-fA-F])");
                if (mSec.Success)
                {
                    string bdf = HardwareProbe.NormalizeBdf(mSec.Groups[2].Value);
                    cur = reports.Find(r => r.Bdf == bdf);
                    if (cur == null)
                    {
                        cur = new SsdiagGpuReport { Bdf = bdf, PciDeviceId = mSec.Groups[1].Value.ToLowerInvariant() };
                        reports.Add(cur);
                    }
                    continue;
                }

                if (cur == null && (line.StartsWith("VERDICT") || line.StartsWith("CANARY:")))
                {
                    if (reports.Count > 0)
                    {
                        cur = reports[0];
                    }
                    else
                    {
                        cur = new SsdiagGpuReport { Bdf = "01:00.0" };
                        reports.Add(cur);
                    }
                }
                if (cur == null) continue;

                // Reconcile BDF from PLATFORM-REBAR line if missing
                if (string.IsNullOrEmpty(cur.Bdf))
                {
                    var mPlatBdf = Regex.Match(line, @"PLATFORM-REBAR:\s*GPU\s+([0-9a-fA-F]{2}:[0-9a-fA-F]{2}\.[0-9a-fA-F])", RegexOptions.IgnoreCase);
                    if (mPlatBdf.Success)
                        cur.Bdf = HardwareProbe.NormalizeBdf(mPlatBdf.Groups[1].Value);
                }

                // VERDICT [turing]: UNLOCKED / NOT_UNLOCKED
                var mVer = Regex.Match(line, @"VERDICT(?:\s*\[[^\]]+\])?\s*:\s*([A-Z_]+)");
                if (mVer.Success)
                {
                    cur.Verdict = mVer.Groups[1].Value;
                    if (cur.Verdict == "UNLOCKED") { cur.SsActive = true; cur.PlmOpen = true; }
                    else if (cur.Verdict == "NOT_UNLOCKED") { cur.SsActive = false; cur.PlmOpen = false; }
                }

                // CANARY: intact / cleared
                if (line.StartsWith("CANARY:", StringComparison.OrdinalIgnoreCase))
                {
                    if (line.IndexOf("cleared", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        cur.CanaryCleared = true;
                        cur.CanaryIntact = false;
                    }
                    else if (line.IndexOf("intact", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        cur.CanaryIntact = true;
                        cur.CanaryCleared = false;
                    }
                }

                // ReBAR line: "[OK] ReBAR: ... aperture=16384 MiB" or "[FAIL] ReBAR: ... aperture=256 MiB"
                var mRb = Regex.Match(line, @"\[(OK|PASS|FAIL)\]\s*ReBAR:.*?aperture=(\d+)\s*MiB", RegexOptions.IgnoreCase);
                if (mRb.Success)
                {
                    cur.RebarOk = !mRb.Groups[1].Value.Equals("FAIL", StringComparison.OrdinalIgnoreCase);
                    cur.Bar1MiB = ParseInt(mRb.Groups[2].Value);
                }

                // TPC / SM summary: "18/18 TPC = 36/36 SM" or "active_tpcs=18/18"
                var mTpc = Regex.Match(line, @"(\d+)/(\d+)\s*TPC.*?(\d+)/(\d+)\s*SM");
                if (mTpc.Success)
                {
                    cur.ActiveTpcs = ParseInt(mTpc.Groups[1].Value);
                    cur.TotalTpcs = ParseInt(mTpc.Groups[2].Value);
                    cur.ActiveSms = ParseInt(mTpc.Groups[3].Value);
                    cur.TotalSms = ParseInt(mTpc.Groups[4].Value);
                }
                var mGpc = Regex.Match(line, @"(\d+)/(\d+)\s*GPC");
                if (mGpc.Success)
                {
                    cur.ActiveGpcs = ParseInt(mGpc.Groups[1].Value);
                    cur.TotalGpcs = ParseInt(mGpc.Groups[2].Value);
                }
            }

            return reports;
        }

        public static List<MergedGpuStatus> Merge(List<GpuLiveInfo> liveList, LoaderLogSummary loader, List<SsdiagGpuReport> ssdiagList)
        {
            var merged = new List<MergedGpuStatus>();
            var usedLoader = new HashSet<LoaderGpuReport>();

            int idx = 0;
            if (liveList != null)
            {
                foreach (var live in liveList)
                {
                    LoaderGpuReport ldr = null;
                    if (loader != null)
                    {
                        ldr = loader.Gpus.Find(g => !usedLoader.Contains(g) && g.Bdf == live.Bdf);
                        if (ldr == null)
                            ldr = loader.Gpus.Find(g => !usedLoader.Contains(g) && g.PciDeviceId == live.PciDeviceId);
                        if (ldr != null) usedLoader.Add(ldr);
                    }
                    SsdiagGpuReport ssd = null;
                    if (ssdiagList != null)
                    {
                        ssd = ssdiagList.Find(s => s.Bdf == live.Bdf);
                        if (ssd == null && ssdiagList.Count == 1 && liveList.Count == 1) ssd = ssdiagList[0];
                        if (ssd == null && ssdiagList.Count == liveList.Count && idx < ssdiagList.Count && string.IsNullOrEmpty(ssdiagList[idx].Bdf))
                            ssd = ssdiagList[idx];
                    }
                    merged.Add(BuildMerged(idx++, live, ldr, ssd));
                }
            }

            // Include any loader-only GPU (e.g. testing with an offline log from another PC)
            if (loader != null)
            {
                foreach (var ldr in loader.Gpus)
                {
                    if (usedLoader.Contains(ldr)) continue;
                    SsdiagGpuReport ssd = ssdiagList != null ? ssdiagList.Find(s => s.Bdf == ldr.Bdf) : null;
                    merged.Add(BuildMerged(idx++, null, ldr, ssd));
                }
            }

            return merged;
        }

        private static MergedGpuStatus BuildMerged(int index, GpuLiveInfo live, LoaderGpuReport loader, SsdiagGpuReport ssdiag)
        {
            var m = new MergedGpuStatus
            {
                DisplayIndex = index,
                Live = live,
                Loader = loader,
                Ssdiag = ssdiag,
                Name = live != null && !string.IsNullOrEmpty(live.Name)
                    ? live.Name
                    : (loader != null && !string.IsNullOrEmpty(loader.DieName) ? "NVIDIA " + loader.DieName + " (" + loader.PciDeviceId + ")" : "NVIDIA GPU"),
                Bdf = live != null ? live.Bdf : (loader != null ? loader.Bdf : ""),
                PciDeviceId = live != null && !string.IsNullOrEmpty(live.PciDeviceId) ? live.PciDeviceId : (loader != null ? loader.PciDeviceId : "")
            };

            m.IsWorkstationNative = m.Name.IndexOf("RTX A", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    m.Name.IndexOf("Quadro", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    m.Name.IndexOf("RTX 4000", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    m.Name.IndexOf("RTX 5000", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    m.Name.IndexOf("RTX 6000", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    m.Name.IndexOf("Ada Generation", StringComparison.OrdinalIgnoreCase) >= 0;

            HardwareProbe.GetArchitectureSpecs(live, loader, out m.ArchLabel, out m.CudaPerSm, out m.TensorPerSm, out m.RtPerSm, out m.HasRtAndTensorHardware);

            m.LiveSms = (live != null && live.SmCount > 0) ? live.SmCount : (loader != null && loader.SmsAfter > 0 ? loader.SmsAfter : 0);
            m.BeforeSms = (loader != null && loader.SmsBefore > 0) ? loader.SmsBefore : m.LiveSms;

            m.LiveCudaCores = m.LiveSms * m.CudaPerSm;
            m.BeforeCudaCores = m.BeforeSms * m.CudaPerSm;
            m.LiveTensorCores = m.LiveSms * m.TensorPerSm;
            m.BeforeTensorCores = m.BeforeSms * m.TensorPerSm;
            m.LiveRtCores = m.LiveSms * m.RtPerSm;
            m.BeforeRtCores = m.BeforeSms * m.RtPerSm;

            // Compute overall verdict (live ssdiag wins if present)
            if (ssdiag != null && !string.IsNullOrEmpty(ssdiag.Verdict))
            {
                if (ssdiag.Verdict == "UNLOCKED") m.Verdict = UnlockVerdict.Unlocked;
                else if (ssdiag.CanaryCleared == true) m.Verdict = UnlockVerdict.ResetLost;
                else if (ssdiag.Verdict == "NOT_UNLOCKED")
                {
                    bool loaderUnlocked = loader != null && (loader.SsUnlocked || (loader.TpcEditRan && loader.SmsAfter > loader.SmsBefore) || loader.RebarChanged);
                    m.Verdict = loaderUnlocked ? UnlockVerdict.ResetLost : UnlockVerdict.Stock;
                }
                else m.Verdict = UnlockVerdict.Partial;
            }
            else if (loader != null)
            {
                bool anyUnlock = loader.SsUnlocked || (loader.TpcEditRan && loader.SmsAfter > loader.SmsBefore) || loader.RebarChanged;
                if (loader.TransactionComplete && anyUnlock && (!loader.CanarySeen || loader.CanaryIntact))
                    m.Verdict = UnlockVerdict.Unlocked;
                else if (loader.CanarySeen && !loader.CanaryIntact)
                    m.Verdict = UnlockVerdict.ResetLost;
                else if (anyUnlock)
                    m.Verdict = UnlockVerdict.Partial;
                else
                    m.Verdict = UnlockVerdict.Stock;
            }
            else if (live != null)
            {
                m.Verdict = UnlockVerdict.Stock;
            }
            else
            {
                m.Verdict = UnlockVerdict.Unknown;
            }

            return m;
        }

        private static int ParseMaxSizeTokenMiB(string bracketContent)
        {
            int max = 0;
            foreach (Match m in Regex.Matches(bracketContent, @"(\d+)\s*([GMK])", RegexOptions.IgnoreCase))
            {
                int val = ParseInt(m.Groups[1].Value);
                string u = m.Groups[2].Value.ToUpperInvariant();
                int mib = u == "G" ? val * 1024 : (u == "M" ? val : 0);
                if (mib > max) max = mib;
            }
            return max;
        }

        private static int ParseInt(string s)
        {
            int v;
            return int.TryParse((s ?? "").Trim(), out v) ? v : 0;
        }

        private static int ParseHex(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            s = s.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) s = s.Substring(2);
            int v;
            return int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        private static int PopCount(int mask, int bits)
        {
            int c = 0;
            for (int i = 0; i < bits; i++)
                if ((mask & (1 << i)) != 0) c++;
            return c;
        }
    }
}
