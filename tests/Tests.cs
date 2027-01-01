using System;
using System.Collections.Generic;
using System.IO;

namespace NvUnlockView.Tests
{
    public static class TestRunner
    {
        private static int _passed;
        private static int _failed;

        private static void Check(bool cond, string name, string detail = "")
        {
            if (cond)
            {
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            else
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
            }
        }

        public static int Main(string[] args)
        {
            Test_ParseIssue449_TuringGpcTpcUnlock();
            Test_ParseRebarUpgradeLog();
            Test_ParseSsdiagVerdicts();
            Test_ParseSha256Sums();
            Test_ParseGitHubReleasesJson();
            Test_CleanupLegacyMarkersIfTxIniPresent();
            Test_TuringPciIdMatching();
            Test_NvApiDrsReadOnlyAndTccEligibility();
            Test_ParseRealStickLoaderLogAndLiveGpus();
            Test_I18nCoverage();
            Test_RayonX_Invariants();
            Test_LiveFieldFixes();
            Test_TensorBench();

            Console.WriteLine(string.Format("\nTOTAL: {0} passed, {1} failed", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        private static void Test_ParseIssue449_TuringGpcTpcUnlock()
        {
            string sample = @"
[    144ms] INFO : loader::logging: nv-uefi-unlocker v2.3.0-rc7
[   1640ms] INFO : loader::pci: NVIDIA GPU? 0000:01:00.0 device 1f0a
[   1664ms] INFO : loader::pci:     BAR1 supported [4G/2G/1G/512M/256M] current 4096 MiB
[   2905ms] INFO : loader: TX: ===== target 1/1: 10de:1f0a @ 0000:01:00.0 =====
[   2919ms] INFO : loader: TX: device 10de:1f0a -> asset family 'tu10x'
TPC-EDIT: DIE TU106 (die_id=0x166 PMC_BOOT_0=0x166000a1) 3 GPC x 6 TPC = 18 TPC / 36 SM full-die
TPC-EDIT: GPC-LEVEL DISABLE before=0x1 after=0x0 CP before=0x0 after=0x0 DEF before=0x0 after=0x0 CTRL before=0x0 after=0x0 touched=true
TPC-EDIT: STATUS before=[0x3f,0x15,0x5,0x0,0x0,0x0,0x0] after=[0,0,0,0,0,0,0] active_tpcs=7->18 active_sms=14->36 STAT_GPC before=0x39 after=0x38
POST-PASS2 FEAT_PLM=0xffffffff SS0=0x88888888 SS1=0x00000008
FINAL: transaction complete
CANARY=intact(0x0164c0de/0x0165cafe)
";
            var sum = LogParsers.ParseLoaderLogText(sample);
            Check(sum.LoaderVersion == "v2.3.0-rc7", "449: version v2.3.0-rc7", sum.LoaderVersion);
            Check(sum.Gpus.Count == 1, "449: 1 GPU parsed");
            var g = sum.Gpus[0];
            Check(g.Bdf == "01:00.0" && g.PciDeviceId == "10de:1f0a", "449: BDF + PCI ID");
            Check(g.SmsBefore == 14 && g.SmsAfter == 36, "449: SM 14->36", g.SmsBefore + "->" + g.SmsAfter);
            Check(g.TpcsBefore == 7 && g.TpcsAfter == 18, "449: TPC 7->18");
            Check(g.GpcsBefore == 2 && g.GpcsAfter == 3, "449: GPC 2->3", g.GpcsBefore + "->" + g.GpcsAfter);
            Check(g.PlmOpen && g.SsUnlocked && g.CanaryIntact, "449: PLM+SS+Canary intact");

            var live = new List<GpuLiveInfo>
            {
                new GpuLiveInfo { Index = 0, Name = "NVIDIA GeForce GTX 1650", Bdf = "01:00.0", PciDeviceId = "10de:1f0a", CcMajor = 7, CcMinor = 5, SmCount = 36, Bar1TotalMiB = 4096, VramMiB = 4096 }
            };
            var merged = LogParsers.Merge(live, sum, null);
            Check(merged.Count == 1 && merged[0].Verdict == UnlockVerdict.Unlocked, "449: merged UNLOCKED");
            Check(merged[0].BeforeCudaCores == 896 && merged[0].LiveCudaCores == 2304, "449: CUDA 896->2304", merged[0].BeforeCudaCores + "->" + merged[0].LiveCudaCores);
            Check(merged[0].HasRtAndTensorHardware && merged[0].LiveRtCores == 36, "449: TU106 RT cores 36");
        }

        private static void Test_ParseRebarUpgradeLog()
        {
            string sample = @"
nv-uefi-unlocker v2.3.0-rc6
NVIDIA GPU? 0000:01:00.0 device 2684
  BAR1 supported [32G/16G/8G/4G/2G/1G/512M/256M] current 256 MiB
TX: ===== target 1/1: 10de:2684 @ 0000:01:00.0 =====
TX: device 10de:2684 -> asset family 'ad102'
ReBAR: BAR1 resized 256 MiB -> 32768 MiB
PLM flip 0xffffff8f -> 0xffffffff
POST-GOP: FEAT_PLM=0xffffffff SS0=0x88888888 SS1=0x8 CANARY=intact
FINAL: transaction complete
";
            var sum = LogParsers.ParseLoaderLogText(sample);
            var g = sum.Gpus[0];
            Check(g.RebarChanged && g.Bar1BeforeMiB == 256 && g.Bar1AfterMiB == 32768, "ReBAR: 256 -> 32768 MiB");
            Check(g.Bar1MaxSupportedMiB == 32768, "ReBAR: max supported 32768 MiB");

            var live = new List<GpuLiveInfo> { new GpuLiveInfo { Name = "NVIDIA GeForce RTX 4090", Bdf = "01:00.0", PciDeviceId = "10de:2684", CcMajor = 8, CcMinor = 9, SmCount = 128, Bar1TotalMiB = 32768 } };
            var merged = LogParsers.Merge(live, sum, null);
            Check(merged[0].ArchLabel.Contains("Ada"), "Ada 8.9 arch label", merged[0].ArchLabel);
        }

        private static void Test_ParseSsdiagVerdicts()
        {
            string txt = @"
GPU 1 PCI: 10de:1f0a SUBSYS 81211462 BDF 01:00.0
  [FAIL] ReBAR: BAR1 base=0x6000000000 aperture=256 MiB
VERDICT [turing]: NOT_UNLOCKED
CANARY: cleared + SS gone - a reset hit this boot
";
            var reps = LogParsers.ParseSsdiagOutput(txt);
            Check(reps.Count == 1, "ssdiag: 1 report");
            Check(reps[0].Verdict == "NOT_UNLOCKED" && reps[0].CanaryCleared == true && reps[0].Bar1MiB == 256, "ssdiag: cleared canary + NOT_UNLOCKED");

            var merged = LogParsers.Merge(
                new List<GpuLiveInfo> { new GpuLiveInfo { Name = "GTX 1650", Bdf = "01:00.0", PciDeviceId = "10de:1f0a" } },
                null, reps);
            Check(merged[0].Verdict == UnlockVerdict.ResetLost, "ssdiag: merged ResetLost verdict");
        }

        private static void Test_ParseSha256Sums()
        {
            string sums = "c1530ce3368bf8eaeed102b04a52ae08f01097d2f79943904ad3bbeed1af3f47 *BOOTX64.EFI.2.3.0-rc7\n" +
                          "679641cc7588193a4f94a2cd80376ba98eb647175a001bbf61603a84e44ecc5f  nv-uefi-unlocker-v2.3.0-rc7.zip\n";
            var map = Updater.ParseSha256Sums(sums);
            Check(map.Count == 2, "SHA256SUMS: 2 entries");
            Check(map["BOOTX64.EFI.2.3.0-rc7"] == "c1530ce3368bf8eaeed102b04a52ae08f01097d2f79943904ad3bbeed1af3f47", "SHA256SUMS: asterisk stripped");
            Check(map["nv-uefi-unlocker-v2.3.0-rc7.zip"] == "679641cc7588193a4f94a2cd80376ba98eb647175a001bbf61603a84e44ecc5f", "SHA256SUMS: space format");
        }

        private static void Test_ParseGitHubReleasesJson()
        {
            string json = @"[{
                ""tag_name"":""v2.3.0-rc7"",
                ""name"":""v2.3.0-rc7"",
                ""draft"":false,
                ""prerelease"":true,
                ""published_at"":""2025-12-30T10:00:00Z"",
                ""html_url"":""https://github.com/physicsdolphin/nv-uefi-unlocker/releases/tag/v2.3.0-rc7"",
                ""assets"":[
                    {""name"":""nv-uefi-unlocker-v2.3.0-rc7.zip"",""size"":12345,""updated_at"":""2025-12-30T10:00:00Z"",""browser_download_url"":""https://example/pack.zip""},
                    {""name"":""SHA256SUMS.2.3.0-rc7"",""size"":512,""updated_at"":""2025-12-30T10:00:00Z"",""browser_download_url"":""https://example/SHA256SUMS""},
                    {""name"":""BOOTX64.EFI.2.3.0-rc7"",""size"":99999,""updated_at"":""2025-12-30T10:00:00Z"",""browser_download_url"":""https://example/boot.efi""},
                    {""name"":""BOOTX64.EFI.2.3.0-rc7-hotfix1"",""size"":99999,""updated_at"":""2025-12-30T12:00:00Z"",""browser_download_url"":""https://example/boot-hf1.efi""},
                    {""name"":""BOOTX64.EFI.2.3.0-rc7-hotfix2"",""size"":99999,""updated_at"":""2025-12-31T10:00:00Z"",""browser_download_url"":""https://example/boot-hf2.efi""},
                    {""name"":""ssdiag-windows-x64.exe"",""size"":55555,""updated_at"":""2025-12-30T10:00:00Z"",""browser_download_url"":""https://example/ssdiag.exe""}
                ]
            }]";
            var rels = Updater.ParseReleasesJson(json);
            Check(rels.Count == 1, "ReleasesJSON: 1 release");
            Check(rels[0].ZipAsset != null && rels[0].ShaSumsAsset != null, "ReleasesJSON: zip + SHA256SUMS");
            Check(rels[0].BootEfiAssets.Count == 2 && rels[0].BootEfiAssets[0].Name == "BOOTX64.EFI.2.3.0-rc7-hotfix2", "ReleasesJSON: base excluded & newest BOOTX64.EFI hotfix sorted first");
            Check(rels[0].SsdiagAssets.Count == 1, "ReleasesJSON: ssdiag detected");
        }

        private static void Test_CleanupLegacyMarkersIfTxIniPresent()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "nvuv_test_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tmp);
            try
            {
                File.WriteAllText(Path.Combine(tmp, "tx.ini"), "autorun = 5\n");
                File.WriteAllText(Path.Combine(tmp, "i_know_what_i_am_doing.txt"), "");
                File.WriteAllText(Path.Combine(tmp, "tx-quiet.txt"), "");
                File.WriteAllText(Path.Combine(tmp, "NV-Unlock-View.exe"), "keep");
                int removed = Updater.CleanupLegacyMarkersIfTxIniPresent(tmp);
                Check(removed == 2, "LegacyCleanup: 2 markers removed", removed.ToString());
                Check(!File.Exists(Path.Combine(tmp, "i_know_what_i_am_doing.txt")) && !File.Exists(Path.Combine(tmp, "tx-quiet.txt")), "LegacyCleanup: markers gone");
                Check(File.Exists(Path.Combine(tmp, "tx.ini")) && File.Exists(Path.Combine(tmp, "NV-Unlock-View.exe")), "LegacyCleanup: tx.ini & app preserved");
            }
            finally
            {
                try { Directory.Delete(tmp, true); } catch { }
            }
        }

        private static void Test_TuringPciIdMatching()
        {
            Check(WindowsTweaks.IsTuringPciId("10de:1f0a"), "Turing: GTX 1650 TU106 matched");
            Check(WindowsTweaks.IsTuringPciId("PCI\\VEN_10DE&DEV_1E04&SUBSYS_0000"), "Turing: RTX 2080 Ti matched");
            Check(WindowsTweaks.IsTuringPciId("10de:1f82"), "Turing: GTX 1650 TU117 matched");
            Check(WindowsTweaks.IsTuringPciId("10de:2182"), "Turing: GTX 1660 Ti TU116 matched");
            Check(WindowsTweaks.IsTuringPciId("10de:21c4"), "Turing: GTX 1660 SUPER matched");
            Check(!WindowsTweaks.IsTuringPciId("10de:24b0"), "Non-Turing: RTX A4000 Ampere excluded");
            Check(!WindowsTweaks.IsTuringPciId("10de:2684"), "Non-Turing: RTX 4090 Ada excluded");
            Check(!WindowsTweaks.IsTuringPciId("8086:4680"), "Non-NVIDIA: Intel excluded");
        }

        private static void Test_NvApiDrsReadOnlyAndTccEligibility()
        {
            var snap = NvApiDrs.ReadGlobalSnapshot();
            if (snap.Available)
                Check(true, "NvAPI DRS: live read-only session succeeded");
            else
                Console.WriteLine("[SKIP] NvAPI DRS unavailable: " + snap.Error);

            var rtxA4000 = new GpuLiveInfo { Name = "NVIDIA RTX A4000", DriverModelCurrent = "WDDM", DisplayActive = false };
            var rtx4090  = new GpuLiveInfo { Name = "NVIDIA GeForce RTX 4090", DriverModelCurrent = "WDDM", DisplayActive = false };
            Check(WindowsTweaks.IsTccEligibleGpu(rtxA4000), "TCC: RTX A4000 eligible");
            Check(!WindowsTweaks.IsTccEligibleGpu(rtx4090), "TCC: consumer GeForce RTX 4090 excluded");
            Check(WindowsTweaks.IsTccEligibleGpu(new GpuLiveInfo { Name = "NVIDIA A40", DriverModelCurrent = "WDDM" }), "TCC: A40 eligible");
            Check(WindowsTweaks.IsTccEligibleGpu(new GpuLiveInfo { Name = "NVIDIA L4", DriverModelCurrent = "WDDM" }), "TCC: L4 eligible");
            Check(WindowsTweaks.IsTccEligibleGpu(new GpuLiveInfo { Name = "NVIDIA T4", DriverModelCurrent = "WDDM" }), "TCC: T4 eligible");
            Check(!WindowsTweaks.IsTccEligibleGpu(new GpuLiveInfo { Name = "NVIDIA GeForce RTX 3060", DriverModelCurrent = "WDDM" }), "TCC: consumer RTX 3060 excluded");
            Check(!WindowsTweaks.IsTccEligibleGpu(new GpuLiveInfo { Name = "NVIDIA GeForce GTX TITAN X", DriverModelCurrent = "WDDM" }), "TCC: consumer GTX TITAN X excluded");

            var live = HardwareProbe.ProbeAllGpus();
            if (live.Count >= 2 &&
                live[0].Name.IndexOf("RTX A4000", StringComparison.OrdinalIgnoreCase) >= 0 &&
                live[1].Name.IndexOf("RTX A4000", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Check(!string.IsNullOrEmpty(live[0].DriverModelCurrent), "Live GPU0 DriverModel probed", live[0].DriverModelCurrent);
                Check(live[0].DisplayActive && !live[1].DisplayActive, "Live dual RTX A4000: GPU0 display=Enabled, GPU1 headless=Disabled");
            }
            else
            {
                Console.WriteLine("[SKIP] Dual RTX A4000 rig not present");
            }
        }

        private static void Test_ParseRealStickLoaderLogAndLiveGpus()
        {
            if (File.Exists(@"G:\loader.log"))
            {
                var sum = LogParsers.ParseLoaderLogFile(@"G:\loader.log");
                Check(sum != null && !string.IsNullOrEmpty(sum.LoaderVersion) && sum.Gpus.Count >= 1,
                    "Real G:\\loader.log: parsed version & >=1 GPU",
                    sum == null ? "null" : (sum.LoaderVersion + " / " + sum.Gpus.Count));

                var live = HardwareProbe.ProbeAllGpus();
                if (live.Count >= 2 &&
                    live[0].Name.IndexOf("RTX A4000", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Check(true, "Real live GPUs detected (>=2)");
                    var merged = LogParsers.Merge(live, sum, null);
                    Check(merged.Count == 2 && merged[0].Verdict == UnlockVerdict.Unlocked && merged[1].Verdict == UnlockVerdict.Unlocked,
                        "Real dual RTX A4000 merged UNLOCKED");
                    Check(merged[0].LiveSms == 48 && merged[0].LiveCudaCores == 6144,
                        "Real RTX A4000: 48 SM / 6144 CUDA", merged[0].LiveSms + " SM / " + merged[0].LiveCudaCores);
                }
                else
                {
                    Console.WriteLine("[SKIP] Real dual RTX A4000 hardware not present");
                }
            }
            else
            {
                Console.WriteLine("[SKIP] G:\\loader.log not present");
            }
        }

        private static void Test_I18nCoverage()
        {
            Check(I18n.DetectLanguage("fr") == Lang.Fr, "I18n OS lang: fr -> FR");
            Check(I18n.DetectLanguage("en") == Lang.En && I18n.DetectLanguage("de") == Lang.En && I18n.DetectLanguage("zh") == Lang.En, "I18n OS lang: non-FR -> EN");
            I18n.Current = Lang.Fr;
            Check(I18n.FormatMiB(16384) == "16 Go" && I18n.FormatMiB(256) == "256 Mo", "I18n FR MiB formatting");
            I18n.Current = Lang.En;
            Check(I18n.FormatMiB(16384) == "16 GB" && I18n.FormatMiB(256) == "256 MB", "I18n EN MiB formatting");
        }

        private static void Test_RayonX_Invariants()
        {
            // 1. Windows CommandLineToArgvW escaping (P0-1)
            Check(Updater.QuoteArg(@"G:\") == "\"G:\\\\\"", "RayonX P0-1: QuoteArg trailing backslash G:\\", Updater.QuoteArg(@"G:\"));
            Check(Updater.QuoteArg(@"C:\My Dir\file.ps1") == "\"C:\\My Dir\\file.ps1\"", "RayonX P0-1: QuoteArg spaces");
            Check(Updater.QuoteArg("a\"b\\") == "\"a\\\"b\\\\\"", "RayonX P0-1: QuoteArg quotes + trailing backslash");

            // 2. Fail-closed SHA-256 verification (P1-1)
            string tmpFile = Path.Combine(Path.GetTempPath(), "nvuv_sha_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".bin");
            try
            {
                File.WriteAllText(tmpFile, "nv-unlock-view-test");
                string actual = Updater.ComputeFileSha256(tmpFile);
                var emptyMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                bool missingThrew = false;
                try { Updater.VerifyChecksumOrThrow(tmpFile, "pack.zip", emptyMap, requireEntry: true); }
                catch (InvalidOperationException) { missingThrew = true; }
                Check(missingThrew, "RayonX P1-1: VerifyChecksumOrThrow fails closed when entry missing");

                var badMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    { "pack.zip", new string('0', 64) }
                };
                bool mismatchThrew = false;
                try { Updater.VerifyChecksumOrThrow(tmpFile, "pack.zip", badMap, requireEntry: true); }
                catch (InvalidOperationException) { mismatchThrew = true; }
                Check(mismatchThrew, "RayonX P1-1: VerifyChecksumOrThrow throws on hash mismatch");

                var okMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    { "pack.zip", actual }
                };
                string verifiedHash = Updater.VerifyChecksumOrThrow(tmpFile, "pack.zip", okMap, requireEntry: true);
                Check(string.Equals(verifiedHash, actual, StringComparison.OrdinalIgnoreCase), "RayonX P1-1: VerifyChecksumOrThrow returns hash on match");
            }
            finally
            {
                try { if (File.Exists(tmpFile)) File.Delete(tmpFile); } catch { }
            }

            // 3. Exact x64 NVDRS_SETTING struct size ABI (P0-2 / P3-1)
            Check(NvApiDrs.SettingStructSize == 12320, "RayonX ABI: NVDRS_SETTING x64 size == 12320", NvApiDrs.SettingStructSize.ToString());

            // 4. TCC eligibility rejects N/A and GeForce, accepts Workstation WDDM (P2-6)
            Check(!WindowsTweaks.IsTccEligibleGpu(new GpuLiveInfo { Name = "NVIDIA RTX A4000", DriverModelCurrent = "[N/A]" }), "RayonX P2-6: TCC rejects [N/A]");
            Check(!WindowsTweaks.IsTccEligibleGpu(new GpuLiveInfo { Name = "NVIDIA RTX A4000", DriverModelCurrent = "N/A" }), "RayonX P2-6: TCC rejects N/A");
            Check(!WindowsTweaks.IsTccEligibleGpu(new GpuLiveInfo { Name = "NVIDIA GeForce RTX 3090", DriverModelCurrent = "WDDM" }), "RayonX P2-6: TCC rejects GeForce");
            Check(WindowsTweaks.IsTccEligibleGpu(new GpuLiveInfo { Name = "NVIDIA RTX A4000", DriverModelCurrent = "WDDM" }), "RayonX P2-6: TCC accepts RTX A4000 WDDM");

            // 5. Architecture specs for Pascal, Volta, Hopper, Ada (P2-5)
            string archLabel; int cudaPerSm, tensorPerSm, rtPerSm; bool hasRtTensor;
            HardwareProbe.GetArchitectureSpecs(new GpuLiveInfo { CcMajor = 6, CcMinor = 1 }, null, out archLabel, out cudaPerSm, out tensorPerSm, out rtPerSm, out hasRtTensor);
            Check(archLabel.Contains("Pascal") && !hasRtTensor && cudaPerSm == 128, "RayonX P2-5: Pascal 6.1", archLabel);

            HardwareProbe.GetArchitectureSpecs(new GpuLiveInfo { CcMajor = 7, CcMinor = 0 }, null, out archLabel, out cudaPerSm, out tensorPerSm, out rtPerSm, out hasRtTensor);
            Check(archLabel.Contains("Volta") && cudaPerSm == 64 && tensorPerSm == 8 && rtPerSm == 0, "RayonX P2-5: Volta 7.0", archLabel);

            HardwareProbe.GetArchitectureSpecs(new GpuLiveInfo { CcMajor = 9, CcMinor = 0 }, null, out archLabel, out cudaPerSm, out tensorPerSm, out rtPerSm, out hasRtTensor);
            Check(archLabel.Contains("Hopper") && cudaPerSm == 128 && rtPerSm == 0, "RayonX P2-5: Hopper 9.0", archLabel);

            HardwareProbe.GetArchitectureSpecs(new GpuLiveInfo { CcMajor = 8, CcMinor = 9 }, null, out archLabel, out cudaPerSm, out tensorPerSm, out rtPerSm, out hasRtTensor);
            Check(archLabel.Contains("Ada") && cudaPerSm == 128 && rtPerSm == 1 && hasRtTensor, "RayonX P2-5: Ada 8.9", archLabel);

            // 6. ssdiag NOT_UNLOCKED sets SsActive=false and PlmOpen=false overriding stale loader.log (P1-7)
            var staleLoader = LogParsers.ParseLoaderLogText(@"
nv-uefi-unlocker v2.3.0-rc7
TX: ===== target 1/1: 10de:24b0 @ 0000:01:00.0 =====
POST-GOP: FEAT_PLM=0xffffffff SS0=0x88888888 SS1=0x8 CANARY=intact
FINAL: transaction complete
");
            var ssReps = LogParsers.ParseSsdiagOutput(@"
GPU 0 PCI: 10de:24b0 SUBSYS 00000000 BDF 01:00.0
VERDICT [ampere]: NOT_UNLOCKED
");
            Check(ssReps.Count == 1 && ssReps[0].SsActive == false && ssReps[0].PlmOpen == false, "RayonX P1-7: NOT_UNLOCKED clears SsActive & PlmOpen");
            var mergedOverride = LogParsers.Merge(
                new List<GpuLiveInfo> { new GpuLiveInfo { Name = "NVIDIA RTX A4000", Bdf = "01:00.0", PciDeviceId = "10de:24b0", CcMajor = 8, CcMinor = 6, SmCount = 48 } },
                staleLoader, ssReps);
            Check(mergedOverride.Count == 1 && mergedOverride[0].Verdict == UnlockVerdict.ResetLost &&
                  mergedOverride[0].Ssdiag.SsActive == false && mergedOverride[0].Ssdiag.PlmOpen == false,
                "RayonX P1-7: ssdiag NOT_UNLOCKED overrides stale loader.log");
        }

        private static void Test_LiveFieldFixes()
        {
            // 1. Real ssdiag 0.9.14 dual-GPU output with inventory + ANSI codes + PCI\VEN_... dump headers
            string dualSsdiag = @"
===== ssdiag inventory v0.9.14 (read-only; no admin, no driver) =====
GPU 1: NVIDIA RTX A4000
GPU 1 PCI: 10de:24b0 SUBSYS 14AD103C BDF 01:00.0
GPU 2: NVIDIA RTX A4000
GPU 2 PCI: 10de:24b0 SUBSYS 14AD103C BDF 07:00.0
===== end inventory =====
===== GPU 1/2: PCI\VEN_10DE&DEV_24B0&SUBSYS_14AD103C&REV_A1\4&365b4216&0&0008 =====
  [OK] ReBAR: BAR1 base=0x5000000000 aperture=16384 MiB live_idx=14
VERDICT [ga10x]: " + "\x1b[32mUNLOCKED\x1b[0m" + @" (override values live)
CANARY: intact + SS live - no reset
===== GPU 2/2: PCI\VEN_10DE&DEV_24B0&SUBSYS_14AD103C&REV_A1\4&3acccc39&0&00E4 =====
  [OK] ReBAR: BAR1 base=0x4000000000 aperture=16384 MiB live_idx=14
VERDICT [ga10x]: " + "\x1b[32mUNLOCKED\x1b[0m" + @" (override values live)
CANARY: intact + SS live - no reset
";
            var dualReps = LogParsers.ParseSsdiagOutput(dualSsdiag);
            Check(dualReps.Count == 2, "LiveFix ssdiag 0.9.14 dual: 2 reports", dualReps.Count.ToString());
            if (dualReps.Count == 2)
            {
                Check(dualReps[0].Bdf == "01:00.0" && dualReps[0].Verdict == "UNLOCKED" && dualReps[0].CanaryIntact == true && dualReps[0].Bar1MiB == 16384,
                    "LiveFix ssdiag 0.9.14 dual: GPU 01:00.0 UNLOCKED + Canary + 16384 MiB");
                Check(dualReps[1].Bdf == "07:00.0" && dualReps[1].Verdict == "UNLOCKED" && dualReps[1].CanaryIntact == true && dualReps[1].Bar1MiB == 16384,
                    "LiveFix ssdiag 0.9.14 dual: GPU 07:00.0 UNLOCKED + Canary + 16384 MiB");
            }

            // 2. Hybrid multi-GPU (RTX A4000 UNLOCKED + RTX 3060 NOT_UNLOCKED)
            string hybridSsdiag = @"
===== ssdiag inventory v0.9.14 =====
GPU 1 PCI: 10de:24b0 SUBSYS 14AD103C BDF 01:00.0
GPU 2 PCI: 10de:2504 SUBSYS 00000000 BDF 07:00.0
===== end inventory =====
===== GPU 1/2: PCI\VEN_10DE&DEV_24B0&SUBSYS_14AD103C&REV_A1\4&aaa =====
VERDICT [ga10x]: UNLOCKED (override values live)
CANARY: intact + SS live
===== GPU 2/2: PCI\VEN_10DE&DEV_2504&SUBSYS_00000000&REV_A1\4&bbb =====
VERDICT [ga10x]: NOT_UNLOCKED
";
            var hybReps = LogParsers.ParseSsdiagOutput(hybridSsdiag);
            var hybLive = new List<GpuLiveInfo>
            {
                new GpuLiveInfo { Name = "NVIDIA RTX A4000", Bdf = "01:00.0", PciDeviceId = "10de:24b0", CcMajor = 8, CcMinor = 6, SmCount = 48 },
                new GpuLiveInfo { Name = "NVIDIA GeForce RTX 3060", Bdf = "07:00.0", PciDeviceId = "10de:2504", CcMajor = 8, CcMinor = 6, SmCount = 28 }
            };
            var hybMerged = LogParsers.Merge(hybLive, null, hybReps);
            Check(hybMerged.Count == 2 && hybMerged[0].Verdict == UnlockVerdict.Unlocked && hybMerged[1].Verdict == UnlockVerdict.Stock,
                "LiveFix hybrid A4000+3060: independent UNLOCKED vs Stock verdicts");

            // 3. Redundant standalone BOOTX64.EFI.<version> filter
            Check(Updater.IsRedundantBaseBootEfi("BOOTX64.EFI.2.3.0-rc7", "v2.3.0-rc7"),
                "LiveFix IsRedundantBaseBootEfi: matches standalone base binary");
            Check(!Updater.IsRedundantBaseBootEfi("bootx64.efi.2.3.0-rc7-rebar-noA4G-fix-PackOrder", "v2.3.0-rc7"),
                "LiveFix IsRedundantBaseBootEfi: keeps hotfix binary");

            // 4. BuildMakerArgs omits -Family when localhost, keeps explicit -Family
            string sampleScript = "param([string[]]$Family, [string]$Out, [switch]$NoInstallPrompt)";
            string argsAuto = Updater.BuildMakerArgs(@"C:\tmp\make-usbroot.ps1", sampleScript, new InstallOptions { Family = "localhost", TargetDrive = @"G:\" }, @"C:\tmp\out", null);
            string argsExp = Updater.BuildMakerArgs(@"C:\tmp\make-usbroot.ps1", sampleScript, new InstallOptions { Family = "30,40", TargetDrive = @"G:\" }, @"C:\tmp\out", null);
            Check(argsAuto.IndexOf("-Family", StringComparison.OrdinalIgnoreCase) < 0,
                "LiveFix BuildMakerArgs: omits -Family for localhost", argsAuto);
            Check(argsExp.IndexOf("-Family \"30,40\"", StringComparison.OrdinalIgnoreCase) >= 0,
                "LiveFix BuildMakerArgs: keeps explicit -Family \"30,40\"", argsExp);

            // 5. IsAiPresetActive accurately reflects all 6 AI/CUDA preset conditions
            var gpusOk = new List<GpuLiveInfo>
            {
                new GpuLiveInfo { RegEnableRuntimePowerManagement = 0 },
                new GpuLiveInfo { RegEnableRuntimePowerManagement = 0 }
            };
            var drsOk10 = new DrsSnapshot
            {
                Available = true,
                CudaForceP2State = NvApiDrs.VAL_P2_OFF,
                CudaSysmemFallback = NvApiDrs.VAL_SYSMEM_NO_FALLBACK,
                ShaderCacheSize = NvApiDrs.VAL_CACHE_10GB,
                ThreadedOptimization = NvApiDrs.VAL_THREADED_ON
            };
            Check(NvApiDrs.IsAiPresetActive(drsOk10, 60, gpusOk), "LiveFix IsAiPresetActive: true when all 6 active (10 GB)");
            var drsOkUnlim = new DrsSnapshot
            {
                Available = true,
                CudaForceP2State = NvApiDrs.VAL_P2_OFF,
                CudaSysmemFallback = NvApiDrs.VAL_SYSMEM_NO_FALLBACK,
                ShaderCacheSize = NvApiDrs.VAL_CACHE_UNLIMITED,
                ThreadedOptimization = NvApiDrs.VAL_THREADED_ON
            };
            Check(NvApiDrs.IsAiPresetActive(drsOkUnlim, 60, gpusOk), "LiveFix IsAiPresetActive: true when all 6 active (Unlimited)");
            Check(!NvApiDrs.IsAiPresetActive(drsOk10, 2, gpusOk), "LiveFix IsAiPresetActive: false when TDR < 60");
            Check(!NvApiDrs.IsAiPresetActive(drsOk10, 60, new List<GpuLiveInfo> { new GpuLiveInfo { RegEnableRuntimePowerManagement = 0 }, new GpuLiveInfo { RegEnableRuntimePowerManagement = null } }),
                "LiveFix IsAiPresetActive: false when RTD3 unset on any GPU");
            var drsBadP2 = new DrsSnapshot { Available = true, CudaForceP2State = NvApiDrs.VAL_P2_ON, CudaSysmemFallback = NvApiDrs.VAL_SYSMEM_NO_FALLBACK, ShaderCacheSize = NvApiDrs.VAL_CACHE_10GB, ThreadedOptimization = NvApiDrs.VAL_THREADED_ON };
            Check(!NvApiDrs.IsAiPresetActive(drsBadP2, 60, gpusOk), "LiveFix IsAiPresetActive: false when P2 is On");
            var drsBadSys = new DrsSnapshot { Available = true, CudaForceP2State = NvApiDrs.VAL_P2_OFF, CudaSysmemFallback = NvApiDrs.VAL_SYSMEM_PREFER, ShaderCacheSize = NvApiDrs.VAL_CACHE_10GB, ThreadedOptimization = NvApiDrs.VAL_THREADED_ON };
            Check(!NvApiDrs.IsAiPresetActive(drsBadSys, 60, gpusOk), "LiveFix IsAiPresetActive: false when Sysmem != No Fallback");
            var drsBadCache = new DrsSnapshot { Available = true, CudaForceP2State = NvApiDrs.VAL_P2_OFF, CudaSysmemFallback = NvApiDrs.VAL_SYSMEM_NO_FALLBACK, ShaderCacheSize = NvApiDrs.VAL_CACHE_4GB, ThreadedOptimization = NvApiDrs.VAL_THREADED_ON };
            Check(!NvApiDrs.IsAiPresetActive(drsBadCache, 60, gpusOk), "LiveFix IsAiPresetActive: false when Shader Cache == 4 GB");
            var drsBadThread = new DrsSnapshot { Available = true, CudaForceP2State = NvApiDrs.VAL_P2_OFF, CudaSysmemFallback = NvApiDrs.VAL_SYSMEM_NO_FALLBACK, ShaderCacheSize = NvApiDrs.VAL_CACHE_10GB, ThreadedOptimization = NvApiDrs.VAL_THREADED_OFF };
            Check(!NvApiDrs.IsAiPresetActive(drsBadThread, 60, gpusOk), "LiveFix IsAiPresetActive: false when Threaded Opt is Off");

            // 6. Dynamic AppMeta version consistency
            Check(AppMeta.DisplayVersion.StartsWith("v") && !string.IsNullOrEmpty(AppMeta.Version) && AppMeta.DisplayVersion.Substring(1) == AppMeta.Version,
                "LiveFix AppMeta: DisplayVersion and Version consistent", AppMeta.DisplayVersion + " / " + AppMeta.Version);
        }

        private static void Test_TensorBench()
        {
            // 1. TensorBenchResult math — unlocked (~1.00x ratio)
            var rFull = new TensorBenchResult { Success = true, Bdf = "07:00.0", Fp16AccFp32Tflops = 76.1, Fp16AccFp16Tflops = 76.0 };
            Check(rFull.IsFullRate, "TensorBench: unlocked 76.1/76.0 is full rate");
            Check(Math.Abs(rFull.Ratio - (76.1 / 76.0)) < 0.001, "TensorBench: unlocked ratio ~1.00x", rFull.Ratio.ToString("0.000"));
            Check(Math.Abs(rFull.StockBaselineTflops - 38.0) < 0.01, "TensorBench: unlocked stock baseline ~38.0 TFLOPS", rFull.StockBaselineTflops.ToString("0.00"));
            Check(Math.Abs(rFull.SpeedupVsStock - (76.1 / 38.0)) < 0.01, "TensorBench: unlocked speedup ~2.00x", rFull.SpeedupVsStock.ToString("0.00"));

            // 2. TensorBenchResult math — factory capped (~0.50x ratio)
            var rCap = new TensorBenchResult { Success = true, Bdf = "01:00.0", Fp16AccFp32Tflops = 26.1, Fp16AccFp16Tflops = 52.3 };
            Check(!rCap.IsFullRate, "TensorBench: capped 26.1/52.3 is NOT full rate");
            Check(Math.Abs(rCap.Ratio - (26.1 / 52.3)) < 0.001, "TensorBench: capped ratio ~0.50x", rCap.Ratio.ToString("0.000"));
            Check(Math.Abs(rCap.StockBaselineTflops - 26.1) < 0.01, "TensorBench: capped stock baseline = measured", rCap.StockBaselineTflops.ToString("0.00"));
            Check(Math.Abs(rCap.SpeedupVsStock - 1.0) < 0.001, "TensorBench: capped speedup = 1.00x", rCap.SpeedupVsStock.ToString("0.00"));

            // 3. TensorBenchResult math — failed
            var rFail = new TensorBenchResult { Success = false, ErrorMessage = "boom" };
            Check(!rFail.IsFullRate && rFail.SpeedupVsStock == 0.0, "TensorBench: failed result safe defaults");

            // 4. IsSupportedGpu gating
            Check(TensorBench.IsSupportedGpu(new MergedGpuStatus { HasRtAndTensorHardware = true, Live = new GpuLiveInfo { CudaProbed = true, CcMajor = 8, CcMinor = 6 } }),
                "TensorBench: Ampere 8.6 supported");
            Check(TensorBench.IsSupportedGpu(new MergedGpuStatus { HasRtAndTensorHardware = true, Live = new GpuLiveInfo { CudaProbed = true, CcMajor = 7, CcMinor = 5 } }),
                "TensorBench: Turing RTX 7.5 supported");
            Check(!TensorBench.IsSupportedGpu(new MergedGpuStatus { HasRtAndTensorHardware = false, Live = new GpuLiveInfo { CudaProbed = true, CcMajor = 7, CcMinor = 5 } }),
                "TensorBench: GTX 16 (no Tensor) excluded");
            Check(!TensorBench.IsSupportedGpu(new MergedGpuStatus { HasRtAndTensorHardware = false, Live = new GpuLiveInfo { CudaProbed = true, CcMajor = 6, CcMinor = 1 } }),
                "TensorBench: Pascal 6.1 excluded");

            // 6. Live hardware verification (skipped gracefully on headless CI without NVIDIA GPUs)
            var live = HardwareProbe.ProbeAllGpus();
            if (live.Count == 0)
            {
                Console.WriteLine("[INFO] TensorBench live check skipped (no NVIDIA GPU detected)");
                return;
            }

            foreach (var g in live)
            {
                if (!g.CudaProbed) continue;
                string arch; int cSm, tSm, rSm; bool hasRt;
                HardwareProbe.GetArchitectureSpecs(g, null, out arch, out cSm, out tSm, out rSm, out hasRt);
                if (!hasRt) continue; // skip GTX 16 (TU11x, CC 7.5 without Tensor Cores)
                if (!(g.CcMajor >= 8 || (g.CcMajor == 7 && g.CcMinor >= 5))) continue;
                var b = TensorBench.RunForBdf(g.Bdf);
                Console.WriteLine(string.Format("[INFO] TensorBench live {0} ({1}, {2}): OK={3} FP16->FP32={4:0.0} TF | FP16->FP16={5:0.0} TF | Ratio={6:0.00}x | {7:0.0} ms {8}",
                    g.Bdf, g.Name, b.ArchUsed, b.Success, b.Fp16AccFp32Tflops, b.Fp16AccFp16Tflops, b.Ratio, b.ElapsedMs, b.ErrorMessage));
                Check(b.Success, "TensorBench live success: " + g.Bdf, b.ErrorMessage);
                Check(b.Fp16AccFp32Tflops > 5.0 && b.Fp16AccFp16Tflops > 5.0,
                    "TensorBench live throughput > 5 TFLOPS: " + g.Bdf,
                    string.Format("{0:0.0}/{1:0.0}", b.Fp16AccFp32Tflops, b.Fp16AccFp16Tflops));
                Check(b.Ratio > 0.35 && b.Ratio < 1.25,
                    "TensorBench live ratio sane (0.35..1.25): " + g.Bdf,
                    b.Ratio.ToString("0.00"));
            }
        }
    }
}
