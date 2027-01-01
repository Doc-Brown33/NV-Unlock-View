using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace NvUnlockView
{
    public sealed class DrsSnapshot
    {
        public bool Available;
        public string Error = "";
        public uint? CudaForceP2State;       // 0 = Off (P0 max VRAM), 1 = On (stock P2)
        public uint? CudaSysmemFallback;     // 0 = Default, 1 = No Sysmem (strict VRAM), 2 = Prefer Sysmem
        public uint? ShaderCacheSize;        // 0x1000=4GB, 0x2800=10GB, 0xFFFFFFFF=Unlimited
        public uint? ThreadedOptimization;   // 0 = Auto, 1 = On, 2 = Off
        public uint? PowerManagementMode;    // 0 = Adaptive, 1 = Max Perf, 5 = Optimal
    }

    /// <summary>
    /// Native managed P/Invoke wrapper for nvapi64.dll DRS (NVIDIA Control Panel Global Profile).
    /// Struct layout & QueryInterface IDs verified against NVIDIA/nvapi & Orbmu2k/nvidiaProfileInspector.
    /// Zero external dependencies, zero unsafe code, zero DLL patching.
    /// </summary>
    public static class NvApiDrs
    {
        // Verified NvAPI DRS Setting IDs (NVIDIA NvApiDriverSettings.h & CustomSettingNames.xml)
        public const uint ID_CUDA_FORCE_P2_STATE  = 0x50166C5E;
        public const uint ID_CUDA_SYSMEM_FALLBACK = 0x10ECECC9;
        public const uint ID_SHADER_CACHE_SIZE    = 0x00AC8497;
        public const uint ID_THREADED_OPT         = 0x20C1221E;
        public const uint ID_POWER_MGMT_MODE      = 0x1057EB71;

        public const uint VAL_P2_OFF              = 0x00000000;
        public const uint VAL_P2_ON               = 0x00000001;
        public const uint VAL_SYSMEM_DEFAULT      = 0x00000000;
        public const uint VAL_SYSMEM_NO_FALLBACK  = 0x00000001;
        public const uint VAL_SYSMEM_PREFER       = 0x00000002;
        public const uint VAL_CACHE_4GB           = 0x00001000;
        public const uint VAL_CACHE_10GB          = 0x00002800;
        public const uint VAL_CACHE_UNLIMITED     = 0xFFFFFFFF;
        public const uint VAL_THREADED_AUTO       = 0x00000000;
        public const uint VAL_THREADED_ON         = 0x00000001;
        public const uint VAL_THREADED_OFF        = 0x00000002;
        public const uint VAL_POWER_ADAPTIVE      = 0x00000000;
        public const uint VAL_POWER_MAX_PERF      = 0x00000001;
        public const uint VAL_POWER_OPTIMAL       = 0x00000005;

        private const int NVAPI_OK = 0;
        private const int NVAPI_SETTING_NOT_FOUND = -161;
        private const int NVAPI_UNICODE_STRING_MAX = 2048;

        [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr QueryInterface(uint id);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvInitDel();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DrsCreateSessionDel(ref IntPtr hSession);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DrsDestroySessionDel(IntPtr hSession);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DrsLoadSettingsDel(IntPtr hSession);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DrsSaveSettingsDel(IntPtr hSession);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DrsGetBaseProfileDel(IntPtr hSession, ref IntPtr hProfile);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DrsGetSetting5Del(IntPtr hSession, IntPtr hProfile, uint settingId, ref NVDRS_SETTING setting, ref uint x);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DrsGetSetting4Del(IntPtr hSession, IntPtr hProfile, uint settingId, ref NVDRS_SETTING setting);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DrsSetSetting5Del(IntPtr hSession, IntPtr hProfile, ref NVDRS_SETTING setting, uint x, uint y);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DrsSetSetting3Del(IntPtr hSession, IntPtr hProfile, ref NVDRS_SETTING setting);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DrsRestoreDefaultDel(IntPtr hSession, IntPtr hProfile, uint settingId);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DrsDeleteSettingDel(IntPtr hSession, IntPtr hProfile, uint settingId);

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        private struct NVDRS_SETTING_UNION
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4100)]
            public byte[] rawData;

            public uint DwordValue
            {
                get { return (rawData != null && rawData.Length >= 4) ? BitConverter.ToUInt32(rawData, 0) : 0u; }
                set
                {
                    rawData = new byte[4100];
                    Buffer.BlockCopy(BitConverter.GetBytes(value), 0, rawData, 0, 4);
                }
            }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8, CharSet = CharSet.Unicode)]
        private struct NVDRS_SETTING
        {
            public uint version;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = NVAPI_UNICODE_STRING_MAX)]
            public string settingName;
            public uint settingId;
            public int settingType;        // 0 = DWORD
            public int settingLocation;    // 0 = Current, 1 = Global, 2 = Base, 3 = Default
            public uint isCurrentPredefined;
            public uint isPredefinedValid;
            public NVDRS_SETTING_UNION predefinedValue;
            public NVDRS_SETTING_UNION currentValue;
        }

        private static readonly uint NVDRS_SETTING_VER = (uint)(Marshal.SizeOf(typeof(NVDRS_SETTING)) | (1 << 16));
        public static int SettingStructSize { get { return Marshal.SizeOf(typeof(NVDRS_SETTING)); } }

        private static readonly object _bindLock = new object();
        private static bool _bound;
        private static bool _available;
        private static NvInitDel _init;
        private static DrsCreateSessionDel _createSession;
        private static DrsDestroySessionDel _destroySession;
        private static DrsLoadSettingsDel _loadSettings;
        private static DrsSaveSettingsDel _saveSettings;
        private static DrsGetBaseProfileDel _getBaseProfile;
        private static DrsGetSetting5Del _getSetting5;
        private static DrsGetSetting4Del _getSetting4;
        private static DrsSetSetting5Del _setSetting5;
        private static DrsSetSetting3Del _setSetting3;
        private static DrsRestoreDefaultDel _restoreDefault;
        private static DrsDeleteSettingDel _deleteSetting;

        private static T Bind<T>(uint id) where T : class
        {
            IntPtr ptr = QueryInterface(id);
            if (ptr == IntPtr.Zero) return null;
            return Marshal.GetDelegateForFunctionPointer(ptr, typeof(T)) as T;
        }

        private static bool EnsureBound()
        {
            lock (_bindLock)
            {
                if (_bound) return _available;
                try
                {
                    _init = Bind<NvInitDel>(0x0150E828);
                    if (_init == null || _init() != NVAPI_OK)
                    {
                        _available = false;
                        return false;
                    }

                    _createSession  = Bind<DrsCreateSessionDel>(0x0694D52E);
                    _destroySession = Bind<DrsDestroySessionDel>(0xDAD9CFF8);
                    _loadSettings   = Bind<DrsLoadSettingsDel>(0x375DBD6B);
                    _saveSettings   = Bind<DrsSaveSettingsDel>(0xFCBC7E14);
                    _getBaseProfile = Bind<DrsGetBaseProfileDel>(0xDA8466A0);

                    _getSetting5    = Bind<DrsGetSetting5Del>(0xEA99498D);
                    if (_getSetting5 == null) _getSetting4 = Bind<DrsGetSetting4Del>(0x73BF8338);

                    _setSetting5    = Bind<DrsSetSetting5Del>(0x8A2CF5F5);
                    if (_setSetting5 == null) _setSetting3 = Bind<DrsSetSetting3Del>(0x577DD202);

                    // Use standard 3-arg NvAPI_DRS_RestoreProfileDefaultSetting & DeleteProfileSetting (never Ex variants on 3-arg delegate)
                    _restoreDefault = Bind<DrsRestoreDefaultDel>(0x53F0381E);
                    _deleteSetting  = Bind<DrsDeleteSettingDel>(0xE4A26362);

                    _available = _createSession != null && _destroySession != null &&
                                 _loadSettings != null && _saveSettings != null && _getBaseProfile != null &&
                                 (_getSetting5 != null || _getSetting4 != null) &&
                                 (_setSetting5 != null || _setSetting3 != null);
                }
                catch
                {
                    _available = false;
                }
                finally
                {
                    _bound = true;
                }
                return _available;
            }
        }

        private static int CallGetSetting(IntPtr session, IntPtr profile, uint settingId, ref NVDRS_SETTING s)
        {
            if (_getSetting5 != null)
            {
                uint x = 0;
                return _getSetting5(session, profile, settingId, ref s, ref x);
            }
            return _getSetting4(session, profile, settingId, ref s);
        }

        private static int CallSetSetting(IntPtr session, IntPtr profile, ref NVDRS_SETTING s)
        {
            if (_setSetting5 != null)
                return _setSetting5(session, profile, ref s, 0, 0);
            return _setSetting3(session, profile, ref s);
        }

        private static uint? ReadDwordInSession(IntPtr session, IntPtr profile, uint settingId)
        {
            var s = new NVDRS_SETTING
            {
                version = NVDRS_SETTING_VER,
                predefinedValue = new NVDRS_SETTING_UNION { rawData = new byte[4100] },
                currentValue = new NVDRS_SETTING_UNION { rawData = new byte[4100] }
            };
            int st = CallGetSetting(session, profile, settingId, ref s);
            if (st != NVAPI_OK) return null;
            return s.currentValue.DwordValue;
        }

        public static DrsSnapshot ReadGlobalSnapshot()
        {
            var snap = new DrsSnapshot();
            if (!EnsureBound())
            {
                snap.Available = false;
                snap.Error = "nvapi64.dll DRS unavailable";
                return snap;
            }

            IntPtr session = IntPtr.Zero;
            try
            {
                int st = _createSession(ref session);
                if (st != NVAPI_OK) { snap.Error = "DRS_CreateSession failed (" + st + ")"; return snap; }
                st = _loadSettings(session);
                if (st != NVAPI_OK) { snap.Error = "DRS_LoadSettings failed (" + st + ")"; return snap; }
                IntPtr profile = IntPtr.Zero;
                st = _getBaseProfile(session, ref profile);
                if (st != NVAPI_OK) { snap.Error = "DRS_GetBaseProfile failed (" + st + ")"; return snap; }

                snap.Available = true;
                snap.CudaForceP2State     = ReadDwordInSession(session, profile, ID_CUDA_FORCE_P2_STATE);
                snap.CudaSysmemFallback   = ReadDwordInSession(session, profile, ID_CUDA_SYSMEM_FALLBACK);
                snap.ShaderCacheSize      = ReadDwordInSession(session, profile, ID_SHADER_CACHE_SIZE);
                snap.ThreadedOptimization = ReadDwordInSession(session, profile, ID_THREADED_OPT);
                snap.PowerManagementMode  = ReadDwordInSession(session, profile, ID_POWER_MGMT_MODE);
            }
            catch (Exception ex)
            {
                snap.Available = false;
                snap.Error = ex.Message;
            }
            finally
            {
                if (session != IntPtr.Zero) try { _destroySession(session); } catch { }
            }
            return snap;
        }

        public static TweakResult SetGlobalSettings(Dictionary<uint, uint?> updates)
        {
            var res = new TweakResult();
            if (!EnsureBound())
            {
                res.Success = false;
                res.Message = "nvapi64.dll DRS unavailable";
                return res;
            }

            IntPtr session = IntPtr.Zero;
            try
            {
                int st = _createSession(ref session);
                if (st != NVAPI_OK) throw new InvalidOperationException("DRS_CreateSession failed (" + st + ")");
                st = _loadSettings(session);
                if (st != NVAPI_OK) throw new InvalidOperationException("DRS_LoadSettings failed (" + st + ")");
                IntPtr profile = IntPtr.Zero;
                st = _getBaseProfile(session, ref profile);
                if (st != NVAPI_OK) throw new InvalidOperationException("DRS_GetBaseProfile failed (" + st + ")");

                var sb = new StringBuilder();
                foreach (var kv in updates)
                {
                    if (kv.Value.HasValue)
                    {
                        var setting = new NVDRS_SETTING
                        {
                            version = NVDRS_SETTING_VER,
                            settingId = kv.Key,
                            settingType = 0, // DWORD
                            predefinedValue = new NVDRS_SETTING_UNION { rawData = new byte[4100] },
                            currentValue = new NVDRS_SETTING_UNION { DwordValue = kv.Value.Value }
                        };
                        int rc = CallSetSetting(session, profile, ref setting);
                        if (rc != NVAPI_OK)
                            throw new InvalidOperationException(string.Format("DRS_SetSetting(0x{0:X8}) failed ({1})", kv.Key, rc));
                        res.AdaptersChanged++;
                        sb.AppendLine(string.Format("[+] 0x{0:X8} -> 0x{1:X}", kv.Key, kv.Value.Value));
                    }
                    else
                    {
                        if (_restoreDefault == null && _deleteSetting == null)
                            throw new InvalidOperationException("DRS restore/delete API unavailable");

                        int rc = _restoreDefault != null ? _restoreDefault(session, profile, kv.Key) : NVAPI_SETTING_NOT_FOUND;
                        if (rc != NVAPI_OK && rc != NVAPI_SETTING_NOT_FOUND && _deleteSetting != null)
                            rc = _deleteSetting(session, profile, kv.Key);
                        if (rc != NVAPI_OK && rc != NVAPI_SETTING_NOT_FOUND)
                            throw new InvalidOperationException(string.Format("DRS_RestoreDefault(0x{0:X8}) failed ({1})", kv.Key, rc));
                        if (rc == NVAPI_OK) res.AdaptersChanged++;
                        sb.AppendLine(string.Format("[-] 0x{0:X8} -> Default", kv.Key));
                    }
                }

                st = _saveSettings(session);
                if (st != NVAPI_OK) throw new InvalidOperationException("DRS_SaveSettings failed (" + st + ")");

                res.Success = true;
                res.Message = sb.ToString().Trim();
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.Message = ex.Message;
            }
            finally
            {
                if (session != IntPtr.Zero) try { _destroySession(session); } catch { }
            }
            return res;
        }

        /// <summary>
        /// Recommended 1-click AI/CUDA NVIDIA Control Panel preset (per user spec):
        /// - CUDA Force P2 State = Off (0x0) -> full P0 VRAM clock
        /// - CUDA Sysmem Fallback = Prefer No Sysmem Fallback (0x1) -> strict VRAM, zero surprise RAM crawl
        /// - Shader Cache Size = 10 GB (0x2800)
        /// - Threaded Optimization = On (0x1)
        /// Note: Power Management Mode is intentionally NOT forced by the 1-click preset (separate user choice).
        /// </summary>
        public static TweakResult ApplyRecommendedAiDrsPreset()
        {
            var updates = new Dictionary<uint, uint?>
            {
                { ID_CUDA_FORCE_P2_STATE,  VAL_P2_OFF },
                { ID_CUDA_SYSMEM_FALLBACK, VAL_SYSMEM_NO_FALLBACK },
                { ID_SHADER_CACHE_SIZE,    VAL_CACHE_10GB },
                { ID_THREADED_OPT,         VAL_THREADED_ON }
            };
            return SetGlobalSettings(updates);
        }

        public static TweakResult RestoreAllAiDrsDefaults()
        {
            var updates = new Dictionary<uint, uint?>
            {
                { ID_CUDA_FORCE_P2_STATE,  null },
                { ID_CUDA_SYSMEM_FALLBACK, null },
                { ID_SHADER_CACHE_SIZE,    null },
                { ID_THREADED_OPT,         null },
                { ID_POWER_MGMT_MODE,      null }
            };
            return SetGlobalSettings(updates);
        }

        public static bool IsAiPresetActive(DrsSnapshot drs, int? tdrDelaySec, List<GpuLiveInfo> gpus)
        {
            if (drs == null || !drs.Available) return false;
            bool p2Off = drs.CudaForceP2State.HasValue && drs.CudaForceP2State.Value == VAL_P2_OFF;
            bool sysmemNo = drs.CudaSysmemFallback.HasValue && drs.CudaSysmemFallback.Value == VAL_SYSMEM_NO_FALLBACK;
            bool cacheOk = drs.ShaderCacheSize.HasValue && (drs.ShaderCacheSize.Value == VAL_CACHE_10GB || drs.ShaderCacheSize.Value == VAL_CACHE_UNLIMITED);
            bool threadOn = drs.ThreadedOptimization.HasValue && drs.ThreadedOptimization.Value == VAL_THREADED_ON;
            bool tdrOk = tdrDelaySec.HasValue && tdrDelaySec.Value >= 60;
            bool rtd3Ok = true;
            if (gpus != null && gpus.Count > 0)
            {
                foreach (var g in gpus)
                {
                    if (!g.RegEnableRuntimePowerManagement.HasValue || g.RegEnableRuntimePowerManagement.Value != 0)
                    {
                        rtd3Ok = false;
                        break;
                    }
                }
            }
            return p2Off && sysmemNo && cacheOk && threadOn && tdrOk && rtd3Ok;
        }
    }
}
