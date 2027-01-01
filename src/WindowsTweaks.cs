using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace NvUnlockView
{
    public sealed class TweakResult
    {
        public bool Success;
        public int AdaptersFound;
        public int AdaptersChanged;
        public string Message = "";
    }

    public static class WindowsTweaks
    {
        private const string DisplayClassPath    = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        private const string NvEnumPath          = @"SYSTEM\CurrentControlSet\Services\nvlddmkm\Enum";
        private const string GraphicsDriversPath = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers";

        public static int? ReadTdrDelaySeconds()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(GraphicsDriversPath, writable: false))
                {
                    if (k == null) return null;
                    object v = k.GetValue("TdrDelay");
                    if (v == null) return null;
                    int tdr = Convert.ToInt32(v);
                    object d = k.GetValue("TdrDdiDelay");
                    if (d != null) return Math.Min(tdr, Convert.ToInt32(d));
                    return tdr;
                }
            }
            catch { return null; }
        }

        public static bool IsTccEligibleGpu(GpuLiveInfo g)
        {
            if (g == null) return false;
            string dm = (g.DriverModelCurrent ?? "").Trim();
            if (string.IsNullOrEmpty(dm) || string.Equals(dm, "N/A", StringComparison.OrdinalIgnoreCase) || string.Equals(dm, "[N/A]", StringComparison.OrdinalIgnoreCase))
                return false;
            string n = (g.Name ?? "").ToUpperInvariant();
            bool isWorkstation = n.Contains("QUADRO") || n.Contains("TESLA") || n.Contains("RTX A") ||
                                 n.Contains("RTX 6000") || n.Contains("RTX 5000") || n.Contains("RTX 4000") ||
                                 n.Contains("RTX 4500") || n.Contains("RTX 3500") || n.Contains("RTX 2000") ||
                                 n.Contains("TITAN V") || n.Contains("TITAN RTX") ||
                                 n.Contains("L40") || n.Contains("A100") || n.Contains("H100") ||
                                 Regex.IsMatch(n, @"\b(A10|A30|A40|L4|T4)\b");
            return isWorkstation;
        }

        /// <summary>
        /// Exact Turing PCI device-id check from official tools/windows/enable-turing-unlock.ps1:
        /// 0x1E02..0x1FFF (TU102/TU104/TU106/TU116/TU117) and 0x2182..0x21D1 (TU116/TU117 desktop+mobile).
        /// </summary>
        public static bool IsTuringPciId(string pciId)
        {
            if (string.IsNullOrWhiteSpace(pciId)) return false;
            var m = Regex.Match(pciId, @"(?:10de:|ven_10de&dev_)([0-9a-fA-F]{4})", RegexOptions.IgnoreCase);
            if (!m.Success) return false;
            int dev;
            if (!int.TryParse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out dev))
                return false;
            return (dev >= 0x1E02 && dev <= 0x1FFF) || (dev >= 0x2182 && dev <= 0x21D1);
        }

        public static bool HasAnyTuringGpu(List<MergedGpuStatus> gpus)
        {
            if (gpus == null) return false;
            foreach (var g in gpus)
            {
                if (IsTuringPciId(g.PciDeviceId)) return true;
            }
            return false;
        }

        public static bool IsAdministrator()
        {
            try
            {
                using (var id = WindowsIdentity.GetCurrent())
                {
                    var p = new WindowsPrincipal(id);
                    return p.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        /// <summary>
        /// Runs a registry tweak elevated (via UAC self-relaunch if needed) and returns its result.
        /// Actions: "rtd3-disable", "rtd3-restore", "turing-gsp-on", "turing-gsp-off".
        /// </summary>
        public static TweakResult RunElevatedTweak(string action)
        {
            if (IsAdministrator())
                return ExecuteTweakAction(action);

            string exe = Process.GetCurrentProcess().MainModule.FileName;
            string tmpRes = Path.Combine(Path.GetTempPath(), "nvuv_tweak_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".txt");
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = string.Format("--apply-tweak {0} {1}", Updater.QuoteArg(action), Updater.QuoteArg(tmpRes)),
                    Verb = "runas",
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                bool timedOut = false;
                using (var proc = Process.Start(psi))
                {
                    if (proc != null && !proc.WaitForExit(30000))
                    {
                        timedOut = true;
                        try { proc.Kill(); } catch { }
                    }
                }
                if (timedOut)
                    return new TweakResult { Success = false, Message = "Timed out waiting for elevated helper (30s)." };
                if (File.Exists(tmpRes))
                {
                    string[] lines = File.ReadAllLines(tmpRes, Encoding.UTF8);
                    bool ok = lines.Length > 0 && lines[0].Trim() == "OK";
                    string msg = lines.Length > 1 ? string.Join("\n", lines, 1, lines.Length - 1) : "";
                    return new TweakResult { Success = ok, Message = msg };
                }
                return new TweakResult { Success = false, Message = I18n.T("tweak.uac_cancelled") };
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return new TweakResult { Success = false, Message = I18n.T("tweak.uac_cancelled") };
            }
            catch (Exception ex)
            {
                return new TweakResult { Success = false, Message = ex.Message };
            }
            finally
            {
                try { if (File.Exists(tmpRes)) File.Delete(tmpRes); } catch { }
            }
        }

        public static TweakResult ExecuteTweakAction(string action)
        {
            string act = (action ?? "").Trim();
            string lower = act.ToLowerInvariant();
            if (lower == "rtd3-disable")        return ApplyRtd3(disableRtd3: true);
            if (lower == "rtd3-restore")        return ApplyRtd3(disableRtd3: false);
            if (lower == "turing-gsp-on")       return ApplyTuringGsp(enableGsp: true);
            if (lower == "turing-gsp-off")      return ApplyTuringGsp(enableGsp: false);
            if (lower == "tdr-60")              return ApplyTdrDelay(60);
            if (lower == "tdr-restore")         return ApplyTdrDelay(null);
            if (lower == "preset-ai-all")       return ApplyFullAiPreset();
            if (lower == "preset-restore-all")  return RestoreFullAiDefaults();
            if (lower == "drs-preset-ai")       return NvApiDrs.ApplyRecommendedAiDrsPreset();
            if (lower == "drs-restore-all")     return NvApiDrs.RestoreAllAiDrsDefaults();

            if (lower.StartsWith("tcc-enable:"))
            {
                int idx;
                if (int.TryParse(act.Substring("tcc-enable:".Length), out idx) && idx >= 0)
                    return ApplyTccMode(idx, enableTcc: true);
            }
            if (lower.StartsWith("tcc-disable:"))
            {
                int idx;
                if (int.TryParse(act.Substring("tcc-disable:".Length), out idx) && idx >= 0)
                    return ApplyTccMode(idx, enableTcc: false);
            }
            if (lower.StartsWith("drs-set:"))
            {
                string[] p = act.Split(':');
                uint sid, val;
                if (p.Length == 3 &&
                    TryParseHexUInt(p[1], out sid) &&
                    TryParseHexUInt(p[2], out val))
                {
                    return NvApiDrs.SetGlobalSettings(new Dictionary<uint, uint?> { { sid, val } });
                }
            }
            if (lower.StartsWith("drs-restore:"))
            {
                string[] p = act.Split(':');
                uint sid;
                if (p.Length == 2 && TryParseHexUInt(p[1], out sid))
                    return NvApiDrs.SetGlobalSettings(new Dictionary<uint, uint?> { { sid, null } });
            }

            return new TweakResult { Success = false, Message = "Unknown tweak action: " + action };
        }

        private static bool TryParseHexUInt(string raw, out uint val)
        {
            val = 0;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string s = raw.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) s = s.Substring(2);
            return uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out val);
        }

        private static TweakResult ApplyFullAiPreset()
        {
            var sb = new StringBuilder();
            bool allOk = true;

            var rDrs = NvApiDrs.ApplyRecommendedAiDrsPreset();
            sb.AppendLine("=== NVIDIA Control Panel (DRS) ===");
            sb.AppendLine(rDrs.Message);
            if (!rDrs.Success) allOk = false;

            var rTdr = ApplyTdrDelay(60);
            sb.AppendLine("\n=== Windows TDR ===");
            sb.AppendLine(rTdr.Message);
            if (!rTdr.Success) allOk = false;

            var rRtd3 = ApplyRtd3(disableRtd3: true);
            sb.AppendLine("\n=== GPU RTD3 ===");
            sb.AppendLine(rRtd3.Message);
            if (!rRtd3.Success) allOk = false;

            return new TweakResult { Success = allOk, Message = sb.ToString().Trim() };
        }

        private static TweakResult RestoreFullAiDefaults()
        {
            var sb = new StringBuilder();
            bool allOk = true;

            var rDrs = NvApiDrs.RestoreAllAiDrsDefaults();
            sb.AppendLine("=== NVIDIA Control Panel (DRS) ===");
            sb.AppendLine(rDrs.Message);
            if (!rDrs.Success) allOk = false;

            var rTdr = ApplyTdrDelay(null);
            sb.AppendLine("\n=== Windows TDR ===");
            sb.AppendLine(rTdr.Message);
            if (!rTdr.Success) allOk = false;

            var rRtd3 = ApplyRtd3(disableRtd3: false);
            sb.AppendLine("\n=== GPU RTD3 ===");
            sb.AppendLine(rRtd3.Message);
            if (!rRtd3.Success) allOk = false;

            return new TweakResult { Success = allOk, Message = sb.ToString().Trim() };
        }

        private static TweakResult ApplyTdrDelay(int? seconds)
        {
            var res = new TweakResult();
            try
            {
                using (var k = Registry.LocalMachine.CreateSubKey(GraphicsDriversPath))
                {
                    if (k == null) throw new InvalidOperationException("Cannot open GraphicsDrivers registry key.");
                    if (seconds.HasValue)
                    {
                        k.SetValue("TdrDelay", seconds.Value, RegistryValueKind.DWord);
                        k.SetValue("TdrDdiDelay", seconds.Value, RegistryValueKind.DWord);
                        object v = k.GetValue("TdrDelay");
                        if (v == null || Convert.ToInt32(v) != seconds.Value)
                            throw new InvalidOperationException("TdrDelay readback verification failed.");
                        res.Success = true;
                        res.AdaptersChanged = 1;
                        res.Message = string.Format("[+] TdrDelay = {0}s, TdrDdiDelay = {0}s (OK)\n{1}", seconds.Value, I18n.T("tweak.reboot_note"));
                    }
                    else
                    {
                        k.DeleteValue("TdrDelay", throwOnMissingValue: false);
                        k.DeleteValue("TdrDdiDelay", throwOnMissingValue: false);
                        res.Success = true;
                        res.AdaptersChanged = 1;
                        res.Message = "[-] TdrDelay & TdrDdiDelay removed -> Windows default (2s) (OK)\n" + I18n.T("tweak.reboot_note");
                    }
                }
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.Message = ex.Message;
            }
            return res;
        }

        private static TweakResult ApplyTccMode(int gpuIndex, bool enableTcc)
        {
            var res = new TweakResult();
            if (gpuIndex < 0)
            {
                res.Success = false;
                res.Message = "Invalid GPU index: " + gpuIndex;
                return res;
            }
            try
            {
                string smi = HardwareProbe.FindNvidiaSmi();

                // Fail-closed anti-black-screen safety guard: require exitCode==0 AND display_active=="Disabled"
                if (enableTcc)
                {
                    int chkRc;
                    string chk = RunSmiWithCode(smi, string.Format("-i {0} --query-gpu=display_active,name --format=csv,noheader", gpuIndex), out chkRc);
                    string firstField = string.IsNullOrEmpty(chk) ? "" : chk.Split(',')[0].Trim();
                    if (chkRc != 0 || !string.Equals(firstField, "Disabled", StringComparison.OrdinalIgnoreCase))
                    {
                        res.Success = false;
                        res.Message = I18n.T("ai.tcc.blocked_display") + (string.IsNullOrEmpty(chk) ? "" : "\n(" + chk + ")");
                        return res;
                    }
                }

                string args = string.Format("-i {0} -dm {1}", gpuIndex, enableTcc ? 1 : 0);
                int rc;
                string output = RunSmiWithCode(smi, args, out rc);
                res.Success = rc == 0;
                res.Message = (output ?? "").Trim() + (res.Success ? "\n" + I18n.T("tweak.reboot_note") : "");
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.Message = ex.Message;
            }
            return res;
        }

        private static string RunSmiWithCode(string smi, string args, out int exitCode)
        {
            var psi = new ProcessStartInfo
            {
                FileName = smi,
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            var sb = new StringBuilder();
            using (var p = Process.Start(psi))
            {
                if (p == null) { exitCode = -1; return ""; }
                p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
                p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                bool exited = p.WaitForExit(10000);
                if (!exited)
                {
                    try { p.Kill(); } catch { }
                    exitCode = -1;
                    lock (sb) sb.AppendLine("nvidia-smi timed out (10s).");
                }
                else
                {
                    p.WaitForExit();
                    exitCode = p.ExitCode;
                }
            }
            lock (sb) return sb.ToString().Trim();
        }

        /// <summary>
        /// Equivalent to official tools/disable-rtd3.ps1:
        /// Dynamically resolves each active NVIDIA display adapter driver key via nvlddmkm\Enum -> Enum\<id>\Driver
        /// and sets EnableRuntimePowerManagement = 0 (DWORD) with readback, or removes it on restore.
        /// </summary>
        private static TweakResult ApplyRtd3(bool disableRtd3)
        {
            var res = new TweakResult();
            var sb = new StringBuilder();
            try
            {
                var driverKeys = ResolveActiveNvidiaDriverClassKeys();
                res.AdaptersFound = driverKeys.Count;
                if (driverKeys.Count == 0)
                {
                    res.Success = false;
                    res.Message = I18n.T("tweak.no_nv_gpu");
                    return res;
                }

                int opened = 0;
                foreach (var kv in driverKeys)
                {
                    string relPath = kv.Key;
                    string label = kv.Value;
                    using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\" + relPath, writable: true))
                    {
                        if (key == null) continue;
                        opened++;
                        object cur = key.GetValue("EnableRuntimePowerManagement");
                        if (disableRtd3)
                        {
                            if (cur != null && Convert.ToInt32(cur) == 0)
                            {
                                sb.AppendLine("[=] " + label + " : EnableRuntimePowerManagement = 0");
                            }
                            else
                            {
                                key.SetValue("EnableRuntimePowerManagement", 0, RegistryValueKind.DWord);
                                object verify = key.GetValue("EnableRuntimePowerManagement");
                                if (verify == null || Convert.ToInt32(verify) != 0)
                                    throw new InvalidOperationException("Readback verification failed for " + label);
                                res.AdaptersChanged++;
                                sb.AppendLine("[+] " + label + " : EnableRuntimePowerManagement -> 0 (OK)");
                            }
                        }
                        else
                        {
                            if (cur != null)
                            {
                                key.DeleteValue("EnableRuntimePowerManagement", throwOnMissingValue: false);
                                if (key.GetValue("EnableRuntimePowerManagement") != null)
                                    throw new InvalidOperationException("Delete verification failed for " + label);
                                res.AdaptersChanged++;
                                sb.AppendLine("[-] " + label + " : EnableRuntimePowerManagement removed (OK)");
                            }
                            else
                            {
                                sb.AppendLine("[=] " + label + " : already default");
                            }
                        }
                    }
                }

                if (opened == 0)
                {
                    res.Success = false;
                    res.Message = I18n.T("tweak.no_nv_gpu");
                    return res;
                }

                res.Success = true;
                sb.AppendLine();
                sb.Append(I18n.T("tweak.reboot_note"));
                res.Message = sb.ToString().Trim();
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.Message = ex.Message;
            }
            return res;
        }

        /// <summary>
        /// Equivalent to official tools/windows/enable-turing-unlock.ps1:
        /// Targets only active Turing adapters (0x1E02..0x1FFF and 0x2182..0x21D1) and sets/removes EnableGpuFirmware = 1 (DWORD).
        /// </summary>
        private static TweakResult ApplyTuringGsp(bool enableGsp)
        {
            var res = new TweakResult();
            var sb = new StringBuilder();
            try
            {
                var driverKeys = ResolveActiveNvidiaDriverClassKeys();
                foreach (var kv in driverKeys)
                {
                    string relPath = kv.Key;
                    using (var sk = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\" + relPath, writable: true))
                    {
                        if (sk == null) continue;
                        string matchId = sk.GetValue("MatchingDeviceId") as string ?? "";
                        if (!IsTuringPciId(matchId)) continue;

                        res.AdaptersFound++;
                        string desc = sk.GetValue("DriverDesc") as string ?? kv.Value;
                        object cur = sk.GetValue("EnableGpuFirmware");

                        if (enableGsp)
                        {
                            if (cur != null && Convert.ToInt32(cur) == 1)
                            {
                                sb.AppendLine("[=] " + desc + " : EnableGpuFirmware = 1");
                            }
                            else
                            {
                                sk.SetValue("EnableGpuFirmware", 1, RegistryValueKind.DWord);
                                object verify = sk.GetValue("EnableGpuFirmware");
                                if (verify == null || Convert.ToInt32(verify) != 1)
                                    throw new InvalidOperationException("Readback verification failed for " + desc);
                                res.AdaptersChanged++;
                                sb.AppendLine("[+] " + desc + " : EnableGpuFirmware -> 1 (OK)");
                            }
                        }
                        else
                        {
                            if (cur != null)
                            {
                                sk.DeleteValue("EnableGpuFirmware", throwOnMissingValue: false);
                                if (sk.GetValue("EnableGpuFirmware") != null)
                                    throw new InvalidOperationException("Delete verification failed for " + desc);
                                res.AdaptersChanged++;
                                sb.AppendLine("[-] " + desc + " : EnableGpuFirmware removed (OK)");
                            }
                            else
                            {
                                sb.AppendLine("[=] " + desc + " : already stock");
                            }
                        }
                    }
                }

                if (res.AdaptersFound == 0)
                {
                    res.Success = false;
                    res.Message = I18n.T("tweak.no_turing_gpu");
                    return res;
                }

                res.Success = true;
                sb.AppendLine();
                sb.Append(I18n.T("tweak.turing_reboot_note"));
                res.Message = sb.ToString().Trim();
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.Message = ex.Message;
            }
            return res;
        }

        private static Dictionary<string, string> ResolveActiveNvidiaDriverClassKeys()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // Step 1: Bound active devices from nvlddmkm\Enum -> Enum\<pnpId>\Driver
            using (var enumKey = Registry.LocalMachine.OpenSubKey(NvEnumPath))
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
                            string friendly = devKey.GetValue("FriendlyName") as string ?? devKey.GetValue("DeviceDesc") as string ?? pnpId;
                            if (!string.IsNullOrEmpty(drvRel) && !result.ContainsKey(drvRel))
                                result[drvRel] = friendly;
                        }
                    }
                }
            }

            // Fallback: scan Display class for VEN_10DE if nvlddmkm\Enum had none
            if (result.Count == 0)
            {
                using (var clsKey = Registry.LocalMachine.OpenSubKey(DisplayClassPath))
                {
                    if (clsKey != null)
                    {
                        foreach (string sub in clsKey.GetSubKeyNames())
                        {
                            if (sub.Length != 4) continue;
                            using (var sk = clsKey.OpenSubKey(sub))
                            {
                                if (sk == null) continue;
                                string matchId = sk.GetValue("MatchingDeviceId") as string ?? "";
                                if (matchId.IndexOf("ven_10de", StringComparison.OrdinalIgnoreCase) < 0) continue;
                                string drvRel = "{4d36e968-e325-11ce-bfc1-08002be10318}\\" + sub;
                                string desc = sk.GetValue("DriverDesc") as string ?? ("NVIDIA " + sub);
                                if (!result.ContainsKey(drvRel)) result[drvRel] = desc;
                            }
                        }
                    }
                }
            }

            return result;
        }
    }
}
