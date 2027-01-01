using System;
using System.Collections.Generic;

namespace NvUnlockView
{
    public static class AppMeta
    {
        public const string FallbackVersion = "1.0.0";
        public const string ReleasesUrl = "https://github.com/Doc-Brown33/NV-Unlock-View/releases/latest";

        private static string _displayVersion;
        public static string DisplayVersion
        {
            get
            {
                if (_displayVersion == null)
                {
                    string v = null;
                    try
                    {
                        var attrs = typeof(AppMeta).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false);
                        if (attrs != null && attrs.Length > 0)
                        {
                            var info = attrs[0] as System.Reflection.AssemblyInformationalVersionAttribute;
                            if (info != null && !string.IsNullOrWhiteSpace(info.InformationalVersion))
                                v = info.InformationalVersion.Trim();
                        }
                    }
                    catch { }
                    if (string.IsNullOrEmpty(v)) v = "v" + FallbackVersion;
                    if (!v.StartsWith("v", StringComparison.OrdinalIgnoreCase)) v = "v" + v;
                    _displayVersion = v;
                }
                return _displayVersion;
            }
        }

        public static string Version
        {
            get
            {
                string d = DisplayVersion;
                return d.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? d.Substring(1) : d;
            }
        }
    }

    public enum Lang { Fr, En }

    public enum UnlockVerdict
    {
        Unlocked,
        Partial,
        Stock,
        ResetLost,
        Unknown
    }

    public sealed class GpuLiveInfo
    {
        public int Index;
        public string Name = "";
        public string Bdf = "";              // normalized "01:00.0"
        public string PciDeviceId = "";      // normalized "10de:24b0"
        public string SubsysId = "";         // normalized "103c:14ad"
        public string Vbios = "";
        public string DriverVersion = "";
        public string GspVersion = "";       // "N/A" or version string
        public int VramMiB;
        public int Bar1TotalMiB;             // live BAR1 aperture from nvidia-smi -q
        public int PcieGenCurrent;
        public int PcieGenMax;
        public int PcieWidthCurrent;
        public int PcieWidthMax;
        public string PowerLimitW = "";
        public string PowerMaxW = "";
        public string DriverModelCurrent = "";   // "WDDM" or "TCC"
        public string DriverModelPending = "";   // "WDDM" or "TCC"
        public bool DisplayActive;               // true if monitor connected (TCC unsafe!)
        public string PState = "";               // "P0".."P8"
        public bool EccEnabled;                  // true if ECC reserves ~6.25% VRAM (e.g. 15 GiB on 16 GiB A4000)

        // From nvcuda.dll
        public bool CudaProbed;
        public int SmCount;
        public int CcMajor;
        public int CcMinor;
        public int L2CacheBytes;
        public int ClockKhz;

        // From nvlddmkm registry
        public int? RegEnableGpuFirmware;             // 1 = GSP enabled, 0 = legacy, null = default/absent
        public int? RegEnableRuntimePowerManagement;  // 0 = RTD3 disabled (optimal), non-zero/null = default
    }

    public sealed class LoaderGpuReport
    {
        public string Bdf = "";              // "01:00.0"
        public string PciDeviceId = "";      // "10de:24b0"
        public string AssetFamily = "";      // "ga102", "tu10x", "tu11x", "ad102"
        public string DieName = "";          // e.g. "TU106", "GA104"

        // BAR1 / ReBAR
        public int Bar1BeforeMiB;
        public int Bar1AfterMiB;
        public int Bar1MaxSupportedMiB;
        public bool RebarAttempted;
        public bool RebarChanged;

        // Tensor half-speed (SS0 / SS1) & FEAT_PLM
        public string PlmBefore = "";
        public string PlmAfter = "";
        public string Ss0Before = "";
        public string Ss0After = "";
        public string Ss1Before = "";
        public string Ss1After = "";
        public bool PlmOpen;
        public bool SsUnlocked;

        // Compute units (GPC / TPC / SM)
        public bool TpcEditRan;
        public int FullDieGpcs;
        public int FullDieTpcs;
        public int FullDieSms;
        public int TpcsBefore;
        public int TpcsAfter;
        public int SmsBefore;
        public int SmsAfter;
        public int GpcsBefore;
        public int GpcsAfter;
        public bool GpcUnlockTouched;

        // Quadro & Handoff & Canary
        public bool QuadroDetected;
        public string QuadroRaw = "";
        public bool CanaryIntact;
        public bool CanarySeen;
        public bool TransactionComplete;
        public bool Skipped;
        public string SkipReason = "";
    }

    public sealed class LoaderLogSummary
    {
        public string FilePath = "";
        public DateTime LastWriteTimeUtc;
        public string LoaderVersion = "";    // e.g. "v2.2.0" or "v2.3.0-rc7"
        public bool IsReadOnlyBuild;
        public List<LoaderGpuReport> Gpus = new List<LoaderGpuReport>();
    }

    public sealed class SsdiagGpuReport
    {
        public string Bdf = "";
        public string PciDeviceId = "";
        public string Verdict = "";          // "UNLOCKED", "NOT_UNLOCKED", "PARTIAL", etc.
        public bool? PlmOpen;
        public bool? SsActive;
        public bool? CanaryIntact;
        public bool? CanaryCleared;
        public int ActiveTpcs;
        public int TotalTpcs;
        public int ActiveSms;
        public int TotalSms;
        public int ActiveGpcs;
        public int TotalGpcs;
        public int Bar1MiB;
        public bool? RebarOk;
        public string RawSummary = "";
    }

    public sealed class MergedGpuStatus
    {
        public int DisplayIndex;
        public GpuLiveInfo Live;
        public LoaderGpuReport Loader;
        public SsdiagGpuReport Ssdiag;

        public string Name;
        public string Bdf;
        public string PciDeviceId;
        public string ArchLabel;
        public UnlockVerdict Verdict;
        public bool IsWorkstationNative;
        public bool HasRtAndTensorHardware;

        // Computed CUDA/Tensor/RT counts
        public int CudaPerSm;
        public int TensorPerSm;
        public int RtPerSm;

        public int LiveSms;
        public int BeforeSms;
        public int LiveCudaCores;
        public int BeforeCudaCores;
        public int LiveTensorCores;
        public int BeforeTensorCores;
        public int LiveRtCores;
        public int BeforeRtCores;
    }

    public sealed class ReleaseAssetInfo
    {
        public string Name = "";
        public long Size;
        public string DownloadUrl = "";
        public DateTime UpdatedAtUtc;
    }

    public sealed class ReleaseInfo
    {
        public string TagName = "";
        public string Name = "";
        public bool PreRelease;
        public DateTime PublishedAtUtc;
        public string HtmlUrl = "";
        public List<ReleaseAssetInfo> Assets = new List<ReleaseAssetInfo>();

        public ReleaseAssetInfo ZipAsset;
        public ReleaseAssetInfo ShaSumsAsset;
        public List<ReleaseAssetInfo> BootEfiAssets = new List<ReleaseAssetInfo>();
        public List<ReleaseAssetInfo> SsdiagAssets = new List<ReleaseAssetInfo>();

        public string DisplayLabel(Lang lang)
        {
            string kind = PreRelease
                ? (lang == Lang.Fr ? "Pré-version" : "Pre-release")
                : (lang == Lang.Fr ? "Stable" : "Stable");
            string date = PublishedAtUtc == DateTime.MinValue ? "" : PublishedAtUtc.ToLocalTime().ToString("yyyy-MM-dd");
            return string.Format("{0}  [{1} · {2}]", TagName, kind, date);
        }
    }

    public sealed class InstallOptions
    {
        public ReleaseInfo Release;
        public ReleaseAssetInfo SelectedBootEfi;   // optional override (null = use zip's default BOOTX64.EFI)
        public ReleaseAssetInfo SelectedSsdiag;    // optional ssdiag download
        public string TargetDrive = "";            // e.g. "G:\"
        public string Family = "localhost";        // "localhost", "all", "40", "30", "20", "16", "30,40"
        public string AutoRun = "5";               // "off", "0", "5", "10"
        public string ConsoleProfile = "quiet";    // "normal", "quiet", "ultrafast"
        public string ChainTarget = "windows";     // "windows", "off"
        public bool EnableTuringGpcUnlock;
        public bool EnableTuringTpcUnlock;
        public bool EnableRebarArm;
        public bool DownloadSsdiag = true;
    }

    public sealed class UsbDriveCandidate
    {
        public string RootPath = "";       // e.g. "G:\"
        public string VolumeLabel = "";
        public string FileSystem = "";     // "FAT32", "exFAT", "NTFS"
        public bool IsRemovable;
        public long FreeBytes;
        public long TotalBytes;
        public bool IsEligibleFat32;

        public string DisplayLabel(Lang lang)
        {
            double freeGb = FreeBytes / (1024.0 * 1024.0 * 1024.0);
            string kind = IsRemovable
                ? (lang == Lang.Fr ? "Clé USB" : "USB Stick")
                : (lang == Lang.Fr ? "Partition FAT32" : "FAT32 Partition");
            string vol = string.IsNullOrEmpty(VolumeLabel) ? kind : (VolumeLabel + " · " + kind);
            string freeTxt = lang == Lang.Fr
                ? string.Format("{0:0.#} Go libres", freeGb)
                : string.Format("{0:0.#} GB free", freeGb);
            return string.Format("{0}  —  {1} ({2} · {3})", RootPath, vol, FileSystem, freeTxt);
        }
    }

    public sealed class TensorBenchResult
    {
        public bool Success;
        public string Bdf = "";
        public double Fp16AccFp32Tflops;
        public double Fp16AccFp16Tflops;
        public double ElapsedMs;
        public string ArchUsed = "";
        public string ErrorMessage = "";

        public double Ratio
        {
            get { return Fp16AccFp16Tflops > 0.01 ? (Fp16AccFp32Tflops / Fp16AccFp16Tflops) : 0.0; }
        }

        public bool IsFullRate
        {
            get { return Success && Ratio >= 0.78; }
        }

        public double StockBaselineTflops
        {
            get { return IsFullRate ? (Fp16AccFp16Tflops * 0.5) : Fp16AccFp32Tflops; }
        }

        public double SpeedupVsStock
        {
            get { return (Success && StockBaselineTflops > 0.01) ? (Fp16AccFp32Tflops / StockBaselineTflops) : 0.0; }
        }
    }

    public sealed class InstallResult
    {
        public bool Success;
        public string Headline = "";
        public string Details = "";
        public List<string> Steps = new List<string>();
        public bool DefenderWarningOnSsdiag;
    }
}
