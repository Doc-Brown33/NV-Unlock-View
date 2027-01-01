using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace NvUnlockView
{
    public static class Updater
    {
        private const string ReleasesApiUrl = "https://api.github.com/repos/physicsdolphin/nv-uefi-unlocker/releases?per_page=15";

        static Updater()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch { }
        }

        public static List<ReleaseInfo> FetchReleases()
        {
            string json = DownloadString(ReleasesApiUrl);
            return ParseReleasesJson(json);
        }

        public static List<ReleaseInfo> ParseReleasesJson(string json)
        {
            var ser = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
            var arr = ser.DeserializeObject(json) as object[];
            var list = new List<ReleaseInfo>();
            if (arr == null) return list;

            foreach (var item in arr)
            {
                var dict = item as Dictionary<string, object>;
                if (dict == null) continue;
                bool draft = dict.ContainsKey("draft") && Convert.ToBoolean(dict["draft"]);
                if (draft) continue;

                var rel = new ReleaseInfo
                {
                    TagName = GetStr(dict, "tag_name"),
                    Name = GetStr(dict, "name"),
                    PreRelease = dict.ContainsKey("prerelease") && Convert.ToBoolean(dict["prerelease"]),
                    HtmlUrl = GetStr(dict, "html_url")
                };
                DateTime pub;
                if (DateTime.TryParse(GetStr(dict, "published_at"), null, System.Globalization.DateTimeStyles.RoundtripKind, out pub))
                    rel.PublishedAtUtc = pub.ToUniversalTime();

                var assets = dict.ContainsKey("assets") ? dict["assets"] as object[] : null;
                if (assets != null)
                {
                    foreach (var aObj in assets)
                    {
                        var ad = aObj as Dictionary<string, object>;
                        if (ad == null) continue;
                        var asset = new ReleaseAssetInfo
                        {
                            Name = GetStr(ad, "name"),
                            Size = ad.ContainsKey("size") ? Convert.ToInt64(ad["size"]) : 0,
                            DownloadUrl = GetStr(ad, "browser_download_url")
                        };
                        DateTime upd;
                        if (DateTime.TryParse(GetStr(ad, "updated_at"), null, System.Globalization.DateTimeStyles.RoundtripKind, out upd))
                            asset.UpdatedAtUtc = upd.ToUniversalTime();

                        rel.Assets.Add(asset);

                        string nl = asset.Name.ToLowerInvariant();
                        if (nl.StartsWith("nv-uefi-unlocker-") && nl.EndsWith(".zip"))
                            rel.ZipAsset = asset;
                        else if (nl.StartsWith("sha256sums") && !nl.EndsWith(".asc") && !nl.EndsWith(".sig") && !nl.EndsWith(".minisig"))
                            rel.ShaSumsAsset = asset;
                        else if (nl.StartsWith("bootx64.efi") && !nl.Contains("readonly"))
                            rel.BootEfiAssets.Add(asset);
                        else if (nl.StartsWith("ssdiag-") && nl.Contains("windows") && nl.EndsWith(".exe"))
                            rel.SsdiagAssets.Add(asset);
                    }
                }

                // Prefer newest ssdiag (e.g. hotfix) first
                rel.SsdiagAssets.Sort((a, b) => b.UpdatedAtUtc.CompareTo(a.UpdatedAtUtc));
                if (rel.ZipAsset != null)
                    rel.BootEfiAssets.RemoveAll(a => IsRedundantBaseBootEfi(a.Name, rel.TagName));
                rel.BootEfiAssets.Sort((a, b) => b.UpdatedAtUtc.CompareTo(a.UpdatedAtUtc));

                // Only include full releases that have an installable .zip pack
                if (rel.ZipAsset != null)
                    list.Add(rel);
            }
            return list;
        }

        public static bool IsRedundantBaseBootEfi(string assetName, string releaseTag)
        {
            if (string.IsNullOrWhiteSpace(assetName)) return false;
            string nl = assetName.Trim().ToLowerInvariant();
            string tag = (releaseTag ?? "").Trim().ToLowerInvariant();
            string tagNoV = tag.StartsWith("v") ? tag.Substring(1) : tag;
            if (nl == "bootx64.efi") return true;
            if (!string.IsNullOrEmpty(tagNoV))
            {
                if (nl == "bootx64.efi." + tagNoV || nl == "bootx64.efi-" + tagNoV) return true;
            }
            if (!string.IsNullOrEmpty(tag))
            {
                if (nl == "bootx64.efi." + tag || nl == "bootx64.efi-" + tag) return true;
            }
            return false;
        }

        public static Dictionary<string, string> ParseSha256Sums(string text)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(text)) return map;
            foreach (string raw in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var m = Regex.Match(raw.Trim(), @"^([0-9a-fA-F]{64})\s+\*?(.+)$");
                if (m.Success)
                {
                    string fname = m.Groups[2].Value.Trim();
                    if (fname.StartsWith("./") || fname.StartsWith(".\\")) fname = fname.Substring(2);
                    fname = Path.GetFileName(fname);
                    if (!string.IsNullOrEmpty(fname))
                        map[fname] = m.Groups[1].Value.ToLowerInvariant();
                }
            }
            return map;
        }

        public static string ComputeFileSha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(fs);
                var sb = new StringBuilder(64);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static List<UsbDriveCandidate> DetectAllUsbAndFat32Drives()
        {
            var list = new List<UsbDriveCandidate>();
            string sysRoot = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (!d.IsReady) continue;
                    string root = d.RootDirectory.FullName;
                    if (string.Equals(root, sysRoot, StringComparison.OrdinalIgnoreCase)) continue;
                    bool isFat32 = string.Equals(d.DriveFormat, "FAT32", StringComparison.OrdinalIgnoreCase);
                    bool isRemovable = d.DriveType == DriveType.Removable;
                    if (!isFat32 && !isRemovable) continue;

                    list.Add(new UsbDriveCandidate
                    {
                        RootPath = root,
                        VolumeLabel = d.VolumeLabel ?? "",
                        FileSystem = d.DriveFormat ?? "",
                        IsRemovable = isRemovable,
                        FreeBytes = d.AvailableFreeSpace,
                        TotalBytes = d.TotalSize,
                        IsEligibleFat32 = isFat32
                    });
                }
                catch { }
            }
            return list;
        }

        public static List<string> DetectEligibleFat32Drives()
        {
            var drives = new List<string>();
            foreach (var c in DetectAllUsbAndFat32Drives())
            {
                if (c.IsEligibleFat32) drives.Add(c.RootPath);
            }
            return drives;
        }

        /// <summary>
        /// Downloads the newest official ssdiag-x86_64-windows-*.exe directly into targetDir
        /// with fail-closed SHA-256 verification and automatic %TEMP% cleanup.
        /// </summary>
        public static InstallResult DownloadLatestSsdiag(string targetDir, Action<int, string> onProgress)
        {
            var res = new InstallResult();
            string stage = Path.Combine(Path.GetTempPath(), "NVUnlockSsdiag_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Action<int, string> report = (pct, msg) =>
            {
                res.Steps.Add(msg);
                if (onProgress != null) onProgress(pct, msg);
            };

            try
            {
                if (string.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir))
                    throw new InvalidOperationException("Target directory not accessible: " + targetDir);

                Directory.CreateDirectory(stage);
                report(15, "GitHub API: physicsdolphin/nv-uefi-unlocker...");
                var releases = FetchReleases();

                ReleaseInfo pickedRel = null;
                ReleaseAssetInfo pickedAsset = null;
                foreach (var rel in releases)
                {
                    if (rel.SsdiagAssets.Count > 0)
                    {
                        pickedRel = rel;
                        pickedAsset = rel.SsdiagAssets[0];
                        break;
                    }
                }
                if (pickedAsset == null)
                    throw new InvalidOperationException("No Windows ssdiag executable found in GitHub releases.");

                var checksums = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (pickedRel.ShaSumsAsset != null)
                {
                    report(35, "SHA-256: " + pickedRel.ShaSumsAsset.Name);
                    checksums = ParseSha256Sums(DownloadString(pickedRel.ShaSumsAsset.DownloadUrl));
                }

                string safeSsName = SanitizeAssetFileName(pickedAsset.Name);
                string tmpFile = Path.Combine(stage, safeSsName);
                report(60, "Download: " + safeSsName + " (" + pickedRel.TagName + ")");
                DownloadFile(pickedAsset.DownloadUrl, tmpFile);
                string expectedHash;
                bool hasChecksum = checksums.TryGetValue(safeSsName, out expectedHash);
                string tmpHash = VerifyChecksumOrThrow(tmpFile, safeSsName, checksums, requireEntry: false);
                report(82, hasChecksum ? ("SHA-256 OK: " + safeSsName) : ("SHA-256: not listed in SHA256SUMS (" + safeSsName + ")"));

                string dst = Path.Combine(targetDir, safeSsName);
                try
                {
                    // Copy first, verify exists & hash, THEN remove older ssdiag-*.exe (non-destructive on failure)
                    File.Copy(tmpFile, dst, true);
                    if (!File.Exists(dst))
                        throw new FileNotFoundException("File vanished after copy (Windows Defender quarantine): " + safeSsName);
                    string dstHash = ComputeFileSha256(dst);
                    if (!string.Equals(dstHash, tmpHash, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Post-copy SHA-256 mismatch for " + safeSsName);

                    foreach (string old in Directory.GetFiles(targetDir, "ssdiag-*.exe", SearchOption.TopDirectoryOnly))
                    {
                        if (!string.Equals(Path.GetFileName(old), safeSsName, StringComparison.OrdinalIgnoreCase))
                        {
                            try { File.Delete(old); } catch { }
                        }
                    }

                    report(100, I18n.T("ssdiag.dl_ok"));
                    res.Success = true;
                    res.Headline = I18n.T("ssdiag.dl_ok") + " (" + pickedRel.TagName + ")";
                    res.Details = string.Format("{0}\nSHA-256: {1}...", dst, dstHash.Substring(0, 16));
                }
                catch (UnauthorizedAccessException uaEx)
                {
                    res.Success = false;
                    res.Headline = I18n.T("ssdiag.dl_fail");
                    res.Details = uaEx.Message;
                }
                catch (Exception ex)
                {
                    if (IsLikelyAntivirusQuarantine(ex))
                    {
                        res.Success = true;
                        res.DefenderWarningOnSsdiag = true;
                        res.Headline = I18n.T("ssdiag.dl_av_title");
                        res.Details = I18n.T("upd.ssdiag_av") + "\n\n(" + ex.Message + ")";
                    }
                    else
                    {
                        res.Success = false;
                        res.Headline = I18n.T("ssdiag.dl_fail");
                        res.Details = ex.Message;
                    }
                }
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.Headline = I18n.T("ssdiag.dl_fail");
                res.Details = ex.Message;
            }
            finally
            {
                try { if (Directory.Exists(stage)) Directory.Delete(stage, true); } catch { }
            }
            return res;
        }

        public static InstallResult RunInstall(InstallOptions opts, Action<int, string> onProgress)
        {
            var res = new InstallResult();
            string stage = Path.Combine(Path.GetTempPath(), "NVUnlockView_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Action<int, string> report = (pct, msg) =>
            {
                res.Steps.Add(msg);
                if (onProgress != null) onProgress(pct, msg);
            };

            try
            {
                if (opts.Release == null || opts.Release.ZipAsset == null)
                    throw new InvalidOperationException("No release package selected.");
                if (string.IsNullOrEmpty(opts.TargetDrive) || !Directory.Exists(opts.TargetDrive))
                    throw new InvalidOperationException("Target USB drive not accessible: " + opts.TargetDrive);

                var drvInfo = new DriveInfo(Path.GetPathRoot(opts.TargetDrive));
                if (!string.Equals(drvInfo.DriveFormat, "FAT32", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Target drive must be FAT32 (found: " + drvInfo.DriveFormat + ").");

                Directory.CreateDirectory(stage);

                // 1. Download & parse SHA256SUMS if available
                var checksums = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                bool hasShaSumsFile = opts.Release.ShaSumsAsset != null;
                if (hasShaSumsFile)
                {
                    report(8, "SHA-256: " + opts.Release.ShaSumsAsset.Name);
                    string sumsText = DownloadString(opts.Release.ShaSumsAsset.DownloadUrl);
                    checksums = ParseSha256Sums(sumsText);
                    if (checksums.Count == 0)
                        throw new InvalidOperationException("SHA256SUMS file is empty or unreadable: " + opts.Release.ShaSumsAsset.Name);
                }

                // 2. Download release zip + verify SHA-256 (strictly fail-closed when SHA256SUMS is published)
                string safeZipName = SanitizeAssetFileName(opts.Release.ZipAsset.Name);
                string zipPath = Path.Combine(stage, safeZipName);
                report(20, "Download: " + safeZipName);
                DownloadFile(opts.Release.ZipAsset.DownloadUrl, zipPath);
                VerifyChecksumOrThrow(zipPath, safeZipName, checksums, requireEntry: hasShaSumsFile);
                report(35, hasShaSumsFile ? ("SHA-256 OK: " + safeZipName) : ("Downloaded (no SHA256SUMS): " + safeZipName));

                // 3. Extract zip into stage\pack
                string packDir = Path.Combine(stage, "pack");
                ZipFile.ExtractToDirectory(zipPath, packDir);

                string makerScript = FindFileRecursive(packDir, "make-usbroot.ps1");
                if (string.IsNullOrEmpty(makerScript))
                    throw new InvalidOperationException("make-usbroot.ps1 not found inside release archive.");
                string makerDir = Path.GetDirectoryName(makerScript);
                string makerSource = File.ReadAllText(makerScript);

                // 4. Optional hotfix BOOTX64.EFI download + SHA-256 verify
                string overrideBootEfiPath = null;
                string overrideBootEfiHash = null;
                if (opts.SelectedBootEfi != null)
                {
                    string safeEfiName = SanitizeAssetFileName(opts.SelectedBootEfi.Name);
                    overrideBootEfiPath = Path.Combine(stage, safeEfiName);
                    report(45, "Download: " + safeEfiName);
                    DownloadFile(opts.SelectedBootEfi.DownloadUrl, overrideBootEfiPath);
                    string dummyExp;
                    bool efiListed = checksums.TryGetValue(safeEfiName, out dummyExp);
                    overrideBootEfiHash = VerifyChecksumOrThrow(overrideBootEfiPath, safeEfiName, checksums, requireEntry: false);
                    report(50, efiListed ? ("SHA-256 OK: " + safeEfiName) : ("SHA-256: not listed in SHA256SUMS (" + safeEfiName + ")"));
                }

                // 5. Run official make-usbroot.ps1 with -ExecutionPolicy Bypass -Scope Process (via CLI -ExecutionPolicy Bypass)
                string usbOut = Path.Combine(stage, "usbroot");
                string psArgs = BuildMakerArgs(makerScript, makerSource, opts, usbOut, overrideBootEfiPath);
                report(60, "make-usbroot.ps1 (" + opts.Family + ") -> " + opts.TargetDrive);

                int rc;
                string psOut = RunPowerShell(psArgs, makerDir, out rc);
                if (rc != 0)
                {
                    string tail = TailLines(psOut, 18);
                    throw new InvalidOperationException("make-usbroot.ps1 exited with code " + rc + ":\n" + tail);
                }

                // 6. Ensure BOOTX64.EFI is properly placed at <Target>\EFI\BOOT\BOOTX64.EFI
                string dstEfiDir = Path.Combine(opts.TargetDrive, "EFI", "BOOT");
                string dstEfi = Path.Combine(dstEfiDir, "BOOTX64.EFI");
                if (!HasParam(makerSource, "InstallTo") || !File.Exists(dstEfi))
                {
                    // Fallback if older maker didn't support -InstallTo
                    if (Directory.Exists(usbOut))
                    {
                        CopyDirectorySafe(usbOut, opts.TargetDrive);
                    }
                }
                if (overrideBootEfiPath != null)
                {
                    Directory.CreateDirectory(dstEfiDir);
                    File.Copy(overrideBootEfiPath, dstEfi, true);
                }
                if (!File.Exists(dstEfi))
                    throw new InvalidOperationException("Verification failed: " + dstEfi + " is missing after install.");

                string installedEfiHash = ComputeFileSha256(dstEfi);
                if (overrideBootEfiHash != null && !string.Equals(installedEfiHash, overrideBootEfiHash, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("BOOTX64.EFI hash mismatch on target drive!");
                report(82, "BOOTX64.EFI OK -> " + dstEfi);

                // 7. Apply optional tx.ini additions (gpc_unlock / tpc_unlock / rebar) & enforce zero mixed legacy markers
                if (opts.EnableTuringGpcUnlock || opts.EnableTuringTpcUnlock || opts.EnableRebarArm)
                {
                    ApplyExtraTxIniOptions(opts.TargetDrive, opts);
                    report(88, "tx.ini updated");
                }
                else
                {
                    CleanupLegacyMarkersIfTxIniPresent(opts.TargetDrive);
                }

                // 8. Optional ssdiag*.exe download & placement (non-destructive; SHA-256 errors remain distinct from AV quarantine)
                if (opts.DownloadSsdiag && opts.SelectedSsdiag != null)
                {
                    string safeSsName = SanitizeAssetFileName(opts.SelectedSsdiag.Name);
                    string tmpSs = Path.Combine(stage, safeSsName);
                    report(92, "Download: " + safeSsName);
                    string ssHash;
                    try
                    {
                        DownloadFile(opts.SelectedSsdiag.DownloadUrl, tmpSs);
                        ssHash = VerifyChecksumOrThrow(tmpSs, safeSsName, checksums, requireEntry: false);
                    }
                    catch (Exception ex)
                    {
                        if (IsLikelyAntivirusQuarantine(ex))
                        {
                            res.DefenderWarningOnSsdiag = true;
                            report(96, "ssdiag AV warning: " + ex.Message);
                            ssHash = null;
                        }
                        else
                        {
                            throw;
                        }
                    }

                    if (ssHash != null)
                    {
                        try
                        {
                            string dstSs = Path.Combine(opts.TargetDrive, safeSsName);
                            File.Copy(tmpSs, dstSs, true);
                            if (!File.Exists(dstSs))
                                throw new FileNotFoundException("Windows Defender quarantined " + safeSsName);
                            string dstSsHash = ComputeFileSha256(dstSs);
                            if (!string.Equals(dstSsHash, ssHash, StringComparison.OrdinalIgnoreCase))
                                throw new InvalidOperationException("Post-copy SHA-256 mismatch for " + safeSsName);
                            foreach (string old in Directory.GetFiles(opts.TargetDrive, "ssdiag-*.exe", SearchOption.TopDirectoryOnly))
                            {
                                if (!string.Equals(Path.GetFileName(old), safeSsName, StringComparison.OrdinalIgnoreCase))
                                {
                                    try { File.Delete(old); } catch { }
                                }
                            }
                            report(96, "ssdiag OK -> " + safeSsName);
                        }
                        catch (Exception ex)
                        {
                            if (IsLikelyAntivirusQuarantine(ex))
                            {
                                res.DefenderWarningOnSsdiag = true;
                                report(96, "ssdiag AV warning: " + ex.Message);
                            }
                            else
                            {
                                report(96, "ssdiag copy warning: " + ex.Message);
                            }
                        }
                    }
                }

                report(100, I18n.T("upd.success"));
                res.Success = true;
                res.Headline = I18n.T("upd.success") + " — " + opts.Release.TagName;
                res.Details = string.Format("Drive: {0}\nBOOTX64.EFI: {1} (SHA-256: {2}...)",
                    opts.TargetDrive, dstEfi, installedEfiHash.Substring(0, 16));
                if (res.DefenderWarningOnSsdiag)
                    res.Details += "\n\n" + I18n.T("upd.ssdiag_av");
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.Headline = I18n.T("upd.failed");
                res.Details = ex.Message;
            }
            finally
            {
                try { if (Directory.Exists(stage)) Directory.Delete(stage, true); } catch { }
            }

            return res;
        }

        public static string BuildMakerArgs(string scriptPath, string scriptSource, InstallOptions opts, string outDir, string overrideBootEfi)
        {
            bool explicitFamily = !string.IsNullOrEmpty(opts.Family) && !string.Equals(opts.Family, "localhost", StringComparison.OrdinalIgnoreCase);
            if (explicitFamily) ValidateSafeToken(opts.Family, "Family");
            if (!string.IsNullOrEmpty(opts.AutoRun)) ValidateSafeToken(opts.AutoRun, "AutoRun");
            if (!string.IsNullOrEmpty(opts.ChainTarget)) ValidateSafeToken(opts.ChainTarget, "ChainTarget");

            var sb = new StringBuilder();
            sb.Append("-NoProfile -ExecutionPolicy Bypass -File ");
            sb.Append(QuoteArg(scriptPath));
            if (explicitFamily)
                sb.Append(" -Family ").Append(QuoteArg(opts.Family));
            sb.Append(" -Out ").Append(QuoteArg(outDir));

            if (HasParam(scriptSource, "NoInstallPrompt")) sb.Append(" -NoInstallPrompt");
            if (HasParam(scriptSource, "NoMarkerPrompt")) sb.Append(" -NoMarkerPrompt");
            if (HasParam(scriptSource, "InstallTo")) sb.Append(" -InstallTo ").Append(QuoteArg(opts.TargetDrive));
            if (HasParam(scriptSource, "AutoRun") && !string.IsNullOrEmpty(opts.AutoRun))
                sb.Append(" -AutoRun ").Append(QuoteArg(opts.AutoRun));
            if (opts.ConsoleProfile == "quiet" && HasParam(scriptSource, "Quiet"))
                sb.Append(" -Quiet");
            else if (opts.ConsoleProfile == "ultrafast" && HasParam(scriptSource, "Ultrafast"))
                sb.Append(" -Ultrafast");
            if (HasParam(scriptSource, "ChainTarget") && !string.IsNullOrEmpty(opts.ChainTarget))
                sb.Append(" -ChainTarget ").Append(QuoteArg(opts.ChainTarget));
            if (!string.IsNullOrEmpty(overrideBootEfi) && HasParam(scriptSource, "BootEfi"))
                sb.Append(" -BootEfi ").Append(QuoteArg(overrideBootEfi));

            return sb.ToString();
        }

        private static void ValidateSafeToken(string val, string name)
        {
            if (string.IsNullOrEmpty(val) || !Regex.IsMatch(val, @"^[A-Za-z0-9,._\\:-]+$"))
                throw new InvalidOperationException("Invalid " + name + " value: " + val);
        }

        private static string SanitizeAssetFileName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
                throw new InvalidOperationException("Empty release asset filename.");
            if (rawName.IndexOf('/') >= 0 || rawName.IndexOf('\\') >= 0 || rawName.Contains(".."))
                throw new InvalidOperationException("Unsafe release asset filename: " + rawName);
            string safe = Path.GetFileName(rawName);
            if (string.IsNullOrEmpty(safe) || !string.Equals(safe, rawName, StringComparison.Ordinal))
                throw new InvalidOperationException("Invalid release asset filename: " + rawName);
            return safe;
        }

        private static bool IsLikelyAntivirusQuarantine(Exception ex)
        {
            if (ex is FileNotFoundException) return true;
            if (ex is IOException)
            {
                int hr = ex.HResult;
                // 0x800700E1 = ERROR_VIRUS_INFECTED, 0x800700E2 = ERROR_VIRUS_DELETED
                if (hr == unchecked((int)0x800700E1) || hr == unchecked((int)0x800700E2))
                    return true;
                string m = ex.Message ?? "";
                if (m.IndexOf("virus", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    m.IndexOf("potentially unwanted", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    m.IndexOf("quarantine", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static bool HasParam(string source, string paramName)
        {
            return Regex.IsMatch(source, @"\$" + Regex.Escape(paramName) + @"\b", RegexOptions.IgnoreCase);
        }

        private static void ApplyExtraTxIniOptions(string targetDrive, InstallOptions opts)
        {
            string iniPath = Path.Combine(targetDrive, "tx.ini");
            var lines = File.Exists(iniPath)
                ? new List<string>(File.ReadAllLines(iniPath))
                : new List<string>();

            Action<string, string> setKey = (k, v) =>
            {
                int idx = lines.FindIndex(l => Regex.IsMatch(l.Trim(), @"^" + Regex.Escape(k) + @"\s*="));
                string entry = k + " = " + v;
                if (idx >= 0) lines[idx] = entry;
                else lines.Add(entry);
            };

            if (opts.EnableTuringGpcUnlock)
            {
                setKey("gpc_unlock", "all-off");
                // Official v2.3.0-rc7 tx-ini.md rule: gpc_unlock without tpc_unlock rolls back (GpcWithoutTpc)
                setKey("tpc_unlock", "all-off");
            }
            if (opts.EnableTuringTpcUnlock) setKey("tpc_unlock", "all-off");
            if (opts.EnableRebarArm)
            {
                setKey("rebar", "auto");
                setKey("rebar_realloc", "best-effort");
            }

            File.WriteAllLines(iniPath, lines.ToArray(), new UTF8Encoding(false));
            CleanupLegacyMarkersIfTxIniPresent(targetDrive);
        }

        public static int CleanupLegacyMarkersIfTxIniPresent(string targetDrive)
        {
            if (string.IsNullOrEmpty(targetDrive) || !Directory.Exists(targetDrive)) return 0;
            string iniPath = Path.Combine(targetDrive, "tx.ini");
            if (!File.Exists(iniPath)) return 0;

            int removed = 0;
            // Guard: never leave legacy marker files next to tx.ini (loader refuses mixed config)
            foreach (string legacy in new[] { "i_know_what_i_am_doing.txt", "tx-quiet.txt", "tx-ultrafast.txt", "chain-target.txt" })
            {
                string lp = Path.Combine(targetDrive, legacy);
                if (File.Exists(lp))
                {
                    var attrs = File.GetAttributes(lp);
                    if ((attrs & FileAttributes.ReadOnly) != 0)
                        File.SetAttributes(lp, attrs & ~FileAttributes.ReadOnly);
                    File.Delete(lp);
                    removed++;
                }
            }
            return removed;
        }

        public static string VerifyChecksumOrThrow(string filePath, string assetName, Dictionary<string, string> checksums, bool requireEntry)
        {
            string actual = ComputeFileSha256(filePath);
            string expected;
            if (checksums == null || !checksums.TryGetValue(assetName, out expected))
            {
                if (requireEntry)
                    throw new InvalidOperationException("SHA-256 entry missing in SHA256SUMS for " + assetName);
                return actual;
            }
            if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(string.Format("SHA-256 mismatch for {0}!\nExpected: {1}\nActual:   {2}", assetName, expected, actual));
            return actual;
        }

        private static string RunPowerShell(string args, string workingDir, out int exitCode)
        {
            string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
            var psi = new ProcessStartInfo
            {
                FileName = ps,
                Arguments = args,
                WorkingDirectory = workingDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            var sb = new StringBuilder();
            using (var proc = Process.Start(psi))
            {
                proc.OutputDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
                proc.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();
                bool exited = proc.WaitForExit(180000);
                if (!exited)
                {
                    try { proc.Kill(); } catch { }
                    lock (sb) sb.AppendLine("Timed out after 180s.");
                    exitCode = -1;
                }
                else
                {
                    // Flush async stdout/stderr callbacks before reading StringBuilder
                    proc.WaitForExit();
                    exitCode = proc.ExitCode;
                }
            }
            lock (sb) return sb.ToString();
        }

        private static void CopyDirectorySafe(string srcDir, string dstDir)
        {
            Directory.CreateDirectory(dstDir);
            foreach (string file in Directory.GetFiles(srcDir))
            {
                string name = Path.GetFileName(file);
                if (string.Equals(name, "NV-Unlock-View.exe", StringComparison.OrdinalIgnoreCase)) continue;
                File.Copy(file, Path.Combine(dstDir, name), true);
            }
            foreach (string sub in Directory.GetDirectories(srcDir))
            {
                CopyDirectorySafe(sub, Path.Combine(dstDir, Path.GetFileName(sub)));
            }
        }

        private static string FindFileRecursive(string dir, string fileName)
        {
            string[] hits = Directory.GetFiles(dir, fileName, SearchOption.AllDirectories);
            return hits.Length > 0 ? hits[0] : "";
        }

        private static string DownloadString(string url)
        {
            using (var wc = new WebClient())
            {
                wc.Encoding = Encoding.UTF8;
                wc.Headers.Add("User-Agent", "NV-Unlock-View/" + AppMeta.Version);
                wc.Headers.Add("Accept", "application/vnd.github+json");
                return wc.DownloadString(url);
            }
        }

        private static void DownloadFile(string url, string dest)
        {
            using (var wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "NV-Unlock-View/" + AppMeta.Version);
                wc.DownloadFile(url, dest);
            }
        }

        private static string GetStr(Dictionary<string, object> d, string k)
        {
            object v;
            return d.TryGetValue(k, out v) && v != null ? v.ToString() : "";
        }

        /// <summary>
        /// Escapes a single argument according to Windows CommandLineToArgvW rules.
        /// Crucial for drive roots such as G:\ so they encode as "G:\\" instead of "G:\" (which escapes the closing quote).
        /// </summary>
        public static string QuoteArg(string s)
        {
            if (string.IsNullOrEmpty(s)) return "\"\"";
            if (s.IndexOf('\0') >= 0 || s.IndexOf('\r') >= 0 || s.IndexOf('\n') >= 0)
                throw new InvalidOperationException("Argument contains illegal control character.");

            var sb = new StringBuilder();
            sb.Append('"');
            int backslashes = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\')
                {
                    backslashes++;
                }
                else if (c == '"')
                {
                    sb.Append('\\', backslashes * 2 + 1);
                    sb.Append('"');
                    backslashes = 0;
                }
                else
                {
                    if (backslashes > 0) sb.Append('\\', backslashes);
                    sb.Append(c);
                    backslashes = 0;
                }
            }
            if (backslashes > 0) sb.Append('\\', backslashes * 2);
            sb.Append('"');
            return sb.ToString();
        }

        private static string TailLines(string text, int maxLines)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int start = Math.Max(0, lines.Length - maxLines);
            var sb = new StringBuilder();
            for (int i = start; i < lines.Length; i++) sb.AppendLine(lines[i]);
            return sb.ToString().Trim();
        }
    }
}
