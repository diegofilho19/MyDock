using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Devices.Radios;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace MyDock
{
    public static class WinRtHelper
    {
        public static T AwaitOp<T>(IAsyncOperation<T> op, int timeoutMs)
        {
            if (op == null) return default(T);
            using (ManualResetEventSlim mre = new ManualResetEventSlim(false))
            {
                op.Completed = delegate(IAsyncOperation<T> asyncInfo, AsyncStatus status)
                {
                    mre.Set();
                };
                if (op.Status == AsyncStatus.Completed)
                {
                    return op.GetResults();
                }
                if (mre.Wait(timeoutMs) && op.Status == AsyncStatus.Completed)
                {
                    return op.GetResults();
                }
            }
            return default(T);
        }
    }

    public static class RadioService
    {
        public static bool IsRadioOn(RadioKind kind)
        {
            try
            {
                IReadOnlyList<Radio> radios = WinRtHelper.AwaitOp(Radio.GetRadiosAsync(), 1500);
                if (radios == null) return false;
                foreach (Radio r in radios)
                {
                    if (r.Kind == kind)
                    {
                        return r.State == RadioState.On;
                    }
                }
            }
            catch { }
            return false;
        }

        public static bool HasRadio(RadioKind kind)
        {
            try
            {
                IReadOnlyList<Radio> radios = WinRtHelper.AwaitOp(Radio.GetRadiosAsync(), 1500);
                if (radios == null) return false;
                foreach (Radio r in radios)
                {
                    if (r.Kind == kind) return true;
                }
            }
            catch { }
            return false;
        }

        public static bool SetRadioState(RadioKind kind, bool turnOn)
        {
            try
            {
                WinRtHelper.AwaitOp(Radio.RequestAccessAsync(), 1500);
                IReadOnlyList<Radio> radios = WinRtHelper.AwaitOp(Radio.GetRadiosAsync(), 1500);
                if (radios == null) return false;
                foreach (Radio r in radios)
                {
                    if (r.Kind == kind)
                    {
                        RadioAccessStatus status = WinRtHelper.AwaitOp(
                            r.SetStateAsync(turnOn ? RadioState.On : RadioState.Off), 2500);
                        return status == RadioAccessStatus.Allowed;
                    }
                }
            }
            catch { }
            return false;
        }
    }

    public class AudioOutputDevice
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public bool IsDefault { get; set; }
    }

    public class AppAudioSessionInfo
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public string ExecutablePath { get; set; }
        public bool IsSystemSounds { get; set; }
        public float Volume { get; set; }
        public bool IsMuted { get; set; }
        public List<uint> ProcessIds { get; set; }

        public AppAudioSessionInfo()
        {
            ProcessIds = new List<uint>();
        }
    }

    public static class AudioDeviceService
    {
        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorComObject { }

        [ComImport]
        [Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
        private class PolicyConfigClientComObject { }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPERTYKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct PROPVARIANT
        {
            [FieldOffset(0)] public ushort vt;
            [FieldOffset(8)] public IntPtr pwszVal;
        }

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT pvar);

        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig]
            int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);
            [PreserveSig]
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
        }

        [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            [PreserveSig]
            int GetCount(out uint pcDevices);
            [PreserveSig]
            int Item(uint nDevice, out IMMDevice ppDevice);
        }

        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig]
            int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            [PreserveSig]
            int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);
            [PreserveSig]
            int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
        }

        [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            [PreserveSig]
            int GetCount(out uint cProps);
            [PreserveSig]
            int GetAt(uint iProp, out PROPERTYKEY pkey);
            [PreserveSig]
            int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
        }

        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            int RegisterControlChangeNotify(IntPtr pNotify);
            int UnregisterControlChangeNotify(IntPtr pNotify);
            int GetChannelCount(out uint pnChannelCount);
            int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
            int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
            int GetMasterVolumeLevel(out float pfLevelDB);
            int GetMasterVolumeLevelScalar(out float pfLevel);
            int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
            int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
            int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
            int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
            int GetMute(out bool pbMute);
        }

        [Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPolicyConfig
        {
            int GetMixFormat(string pszDeviceName, IntPtr ppFormat);
            int GetDeviceFormat(string pszDeviceName, int bDefault, IntPtr ppFormat);
            int ResetDeviceFormat(string pszDeviceName);
            int SetDeviceFormat(string pszDeviceName, IntPtr pEndpointFormat, IntPtr mixFormat);
            int GetProcessingPeriod(string pszDeviceName, int bDefault, IntPtr pmftDefaultPeriod, IntPtr pmftMinimumPeriod);
            int SetProcessingPeriod(string pszDeviceName, IntPtr pmftPeriod);
            int GetShareMode(string pszDeviceName, IntPtr pMode);
            int SetShareMode(string pszDeviceName, IntPtr mode);
            int GetPropertyValue(string pszDeviceName, int bFxStore, IntPtr key, IntPtr pv);
            int SetPropertyValue(string pszDeviceName, int bFxStore, IntPtr key, IntPtr pv);
            [PreserveSig]
            int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string wszDeviceId, int role);
            int SetEndpointVisibility(string pszDeviceName, int bVisible);
        }

        [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2
        {
            [PreserveSig] int GetAudioSessionControl(IntPtr AudioSessionGuid, uint StreamFlags, out IntPtr SessionControl);
            [PreserveSig] int GetSimpleAudioVolume(IntPtr AudioSessionGuid, uint StreamFlags, out IntPtr AudioVolume);
            [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator SessionEnum);
        }

        [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator
        {
            [PreserveSig] int GetCount(out int SessionCount);
            [PreserveSig] int GetSession(int SessionCount, [MarshalAs(UnmanagedType.IUnknown)] out object Session);
        }

        [Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            [PreserveSig] int GetState(out int pRetVal);
            [PreserveSig] int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);
            [PreserveSig] int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);
            [PreserveSig] int GetGroupingParam(out Guid pRetVal);
            [PreserveSig] int SetGroupingParam(ref Guid Override, ref Guid EventContext);
            [PreserveSig] int RegisterAudioSessionNotification(IntPtr NewNotifications);
            [PreserveSig] int UnregisterAudioSessionNotification(IntPtr NewNotifications);
            [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int GetProcessId(out uint pRetVal);
            [PreserveSig] int IsSystemSoundsSession();
            [PreserveSig] int SetDuckingPreference(bool optOut);
        }

        [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISimpleAudioVolume
        {
            [PreserveSig] int SetMasterVolume(float fLevel, ref Guid EventContext);
            [PreserveSig] int GetMasterVolume(out float pfLevel);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid EventContext);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
        }

        private static IAudioSessionManager2 GetSessionManager()
        {
            try
            {
                IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
                IMMDevice device;
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) != 0 || device == null)
                    return null;

                Guid iid = new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");
                object obj;
                if (device.Activate(ref iid, 23, IntPtr.Zero, out obj) != 0)
                    return null;
                return obj as IAudioSessionManager2;
            }
            catch { return null; }
        }

        public static List<AppAudioSessionInfo> ListAppSessions()
        {
            Dictionary<string, AppAudioSessionInfo> grouped = new Dictionary<string, AppAudioSessionInfo>(StringComparer.OrdinalIgnoreCase);
            try
            {
                IAudioSessionManager2 mgr = GetSessionManager();
                if (mgr == null) return new List<AppAudioSessionInfo>();

                IAudioSessionEnumerator enumerator;
                if (mgr.GetSessionEnumerator(out enumerator) != 0 || enumerator == null)
                    return new List<AppAudioSessionInfo>();

                int count = 0;
                enumerator.GetCount(out count);

                for (int i = 0; i < count; i++)
                {
                    try
                    {
                        object rawSession;
                        if (enumerator.GetSession(i, out rawSession) != 0 || rawSession == null) continue;

                        IAudioSessionControl2 ctrl = rawSession as IAudioSessionControl2;
                        ISimpleAudioVolume vol = rawSession as ISimpleAudioVolume;
                        if (ctrl == null || vol == null) continue;

                        int state;
                        ctrl.GetState(out state);
                        if (state == 2 /* AudioSessionStateExpired */) continue;

                        bool isSys = (ctrl.IsSystemSoundsSession() == 0);
                        uint pid = 0;
                        ctrl.GetProcessId(out pid);

                        string key;
                        string name;
                        string exePath = "";

                        if (isSys)
                        {
                            key = "__SYSTEM_SOUNDS__";
                            name = "Sons do Sistema";
                        }
                        else
                        {
                            if (pid == 0) continue;
                            exePath = Win32Interop.GetProcessPath(pid) ?? "";
                            if (string.IsNullOrEmpty(exePath))
                            {
                                string disp;
                                ctrl.GetDisplayName(out disp);
                                name = !string.IsNullOrEmpty(disp) ? disp : ("App #" + pid);
                                key = "PID_" + pid;
                            }
                            else
                            {
                                key = exePath;
                                name = Path.GetFileNameWithoutExtension(exePath);
                                try
                                {
                                    FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(exePath);
                                    if (!string.IsNullOrEmpty(fvi.ProductName) && fvi.ProductName.Length <= 28)
                                        name = fvi.ProductName.Trim();
                                    else if (!string.IsNullOrEmpty(fvi.FileDescription) && fvi.FileDescription.Length <= 28)
                                        name = fvi.FileDescription.Trim();
                                }
                                catch { }
                            }
                        }

                        float level = 1.0f;
                        bool muted = false;
                        vol.GetMasterVolume(out level);
                        vol.GetMute(out muted);

                        AppAudioSessionInfo info;
                        if (!grouped.TryGetValue(key, out info))
                        {
                            info = new AppAudioSessionInfo
                            {
                                Key = key,
                                Name = name,
                                ExecutablePath = exePath,
                                IsSystemSounds = isSys,
                                Volume = level,
                                IsMuted = muted
                            };
                            grouped[key] = info;
                        }
                        if (!info.ProcessIds.Contains(pid))
                            info.ProcessIds.Add(pid);
                    }
                    catch { }
                }
            }
            catch { }

            List<AppAudioSessionInfo> list = new List<AppAudioSessionInfo>(grouped.Values);
            list.Sort(delegate(AppAudioSessionInfo a, AppAudioSessionInfo b)
            {
                if (a.IsSystemSounds != b.IsSystemSounds) return a.IsSystemSounds ? 1 : -1;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        public static void SetAppVolume(AppAudioSessionInfo target, float level, bool? muteOverride)
        {
            if (target == null) return;
            try
            {
                IAudioSessionManager2 mgr = GetSessionManager();
                if (mgr == null) return;

                IAudioSessionEnumerator enumerator;
                if (mgr.GetSessionEnumerator(out enumerator) != 0 || enumerator == null) return;

                int count = 0;
                enumerator.GetCount(out count);
                Guid ctx = Guid.Empty;
                float clamped = Math.Max(0f, Math.Min(1f, level));

                for (int i = 0; i < count; i++)
                {
                    try
                    {
                        object rawSession;
                        if (enumerator.GetSession(i, out rawSession) != 0 || rawSession == null) continue;
                        IAudioSessionControl2 ctrl = rawSession as IAudioSessionControl2;
                        ISimpleAudioVolume vol = rawSession as ISimpleAudioVolume;
                        if (ctrl == null || vol == null) continue;

                        bool isSys = (ctrl.IsSystemSoundsSession() == 0);
                        uint pid = 0;
                        ctrl.GetProcessId(out pid);

                        bool match = false;
                        if (target.IsSystemSounds && isSys)
                        {
                            match = true;
                        }
                        else if (!target.IsSystemSounds && !isSys)
                        {
                            if (target.ProcessIds.Contains(pid))
                            {
                                match = true;
                            }
                            else if (!string.IsNullOrEmpty(target.ExecutablePath))
                            {
                                string p = Win32Interop.GetProcessPath(pid);
                                if (string.Equals(p, target.ExecutablePath, StringComparison.OrdinalIgnoreCase))
                                    match = true;
                            }
                        }

                        if (match)
                        {
                            vol.SetMasterVolume(clamped, ref ctx);
                            if (muteOverride.HasValue)
                            {
                                vol.SetMute(muteOverride.Value, ref ctx);
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static IAudioEndpointVolume GetEndpointVolume()
        {
            try
            {
                IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
                IMMDevice device;
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) != 0 || device == null)
                    return null;

                Guid iid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
                object obj;
                if (device.Activate(ref iid, 23, IntPtr.Zero, out obj) != 0)
                    return null;

                return obj as IAudioEndpointVolume;
            }
            catch { return null; }
        }

        public static float GetVolume()
        {
            IAudioEndpointVolume vol = GetEndpointVolume();
            if (vol == null) return 0.5f;
            float level = 0.5f;
            try { vol.GetMasterVolumeLevelScalar(out level); } catch { }
            return level;
        }

        public static void SetVolume(float level)
        {
            IAudioEndpointVolume vol = GetEndpointVolume();
            if (vol == null) return;
            try
            {
                Guid ctx = Guid.Empty;
                vol.SetMasterVolumeLevelScalar(Math.Max(0f, Math.Min(1f, level)), ref ctx);
            }
            catch { }
        }

        public static bool GetMute()
        {
            IAudioEndpointVolume vol = GetEndpointVolume();
            if (vol == null) return false;
            bool muted = false;
            try { vol.GetMute(out muted); } catch { }
            return muted;
        }

        public static void SetMute(bool muted)
        {
            IAudioEndpointVolume vol = GetEndpointVolume();
            if (vol == null) return;
            try
            {
                Guid ctx = Guid.Empty;
                vol.SetMute(muted, ref ctx);
            }
            catch { }
        }

        public static List<AudioOutputDevice> ListOutputDevices()
        {
            List<AudioOutputDevice> list = new List<AudioOutputDevice>();
            try
            {
                IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
                string defaultId = "";
                IMMDevice defDev;
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out defDev) == 0 && defDev != null)
                {
                    defDev.GetId(out defaultId);
                }

                IMMDeviceCollection col;
                if (enumerator.EnumAudioEndpoints(0, 1, out col) != 0 || col == null)
                    return list;

                uint count = 0;
                col.GetCount(out count);

                PROPERTYKEY pkeyFriendly = new PROPERTYKEY
                {
                    fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
                    pid = 14
                };

                for (uint i = 0; i < count; i++)
                {
                    IMMDevice dev;
                    if (col.Item(i, out dev) != 0 || dev == null) continue;

                    string id;
                    dev.GetId(out id);
                    string friendly = "Dispositivo de Áudio";

                    IPropertyStore store;
                    if (dev.OpenPropertyStore(0, out store) == 0 && store != null)
                    {
                        PROPVARIANT pv;
                        if (store.GetValue(ref pkeyFriendly, out pv) == 0)
                        {
                            if (pv.vt == 31 && pv.pwszVal != IntPtr.Zero)
                            {
                                friendly = Marshal.PtrToStringUni(pv.pwszVal);
                            }
                            PropVariantClear(ref pv);
                        }
                    }

                    list.Add(new AudioOutputDevice
                    {
                        Id = id,
                        Name = friendly,
                        IsDefault = string.Equals(id, defaultId, StringComparison.OrdinalIgnoreCase)
                    });
                }
            }
            catch { }
            return list;
        }

        public static bool SetDefaultOutputDevice(string deviceId)
        {
            if (string.IsNullOrEmpty(deviceId)) return false;
            try
            {
                IPolicyConfig policy = (IPolicyConfig)(new PolicyConfigClientComObject());
                policy.SetDefaultEndpoint(deviceId, 0);
                policy.SetDefaultEndpoint(deviceId, 1);
                policy.SetDefaultEndpoint(deviceId, 2);
                return true;
            }
            catch { return false; }
        }
    }

    public static class BrightnessService
    {
        public static int GetBrightness()
        {
            try
            {
                using (System.Management.ManagementObjectSearcher searcher =
                    new System.Management.ManagementObjectSearcher(@"root\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness"))
                {
                    foreach (System.Management.ManagementObject obj in searcher.Get())
                    {
                        return Convert.ToInt32(obj["CurrentBrightness"]);
                    }
                }
            }
            catch { }
            return -1;
        }

        public static void SetBrightness(int percent)
        {
            byte level = (byte)Math.Max(0, Math.Min(100, percent));
            try
            {
                using (System.Management.ManagementObjectSearcher searcher =
                    new System.Management.ManagementObjectSearcher(@"root\WMI", "SELECT * FROM WmiMonitorBrightnessMethods"))
                {
                    foreach (System.Management.ManagementObject obj in searcher.Get())
                    {
                        obj.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, level });
                    }
                }
            }
            catch { }
        }
    }

    public class WifiNetworkInfo
    {
        public string Ssid { get; set; }
        public int SignalPercent { get; set; }
        public bool IsSecured { get; set; }
        public bool IsConnected { get; set; }
        public bool HasProfile { get; set; }
        public string ProfileName { get; set; }
    }

    public static class WifiService
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WLAN_INTERFACE_INFO
        {
            public Guid InterfaceGuid;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string strInterfaceDescription;
            public int isState;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DOT11_SSID
        {
            public uint uSSIDLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] ucSSID;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WLAN_AVAILABLE_NETWORK
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string strProfileName;
            public DOT11_SSID dot11Ssid;
            public int dot11BssType;
            public uint uNumberOfBssids;
            public bool bNetworkConnectable;
            public uint wlanNotConnectableReason;
            public uint uNumberOfPhyTypes;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
            public int[] dot11PhyTypes;
            public bool bMorePhyTypes;
            public uint wlanSignalQuality;
            public bool bSecurityEnabled;
            public int dot11DefaultAuthAlgorithm;
            public int dot11DefaultCipherAlgorithm;
            public uint dwFlags;
            public uint dwReserved;
        }

        [DllImport("wlanapi.dll")]
        private static extern uint WlanOpenHandle(uint dwClientVersion, IntPtr pReserved, out uint pdwNegotiatedVersion, out IntPtr phClientHandle);

        [DllImport("wlanapi.dll")]
        private static extern uint WlanCloseHandle(IntPtr hClientHandle, IntPtr pReserved);

        [DllImport("wlanapi.dll")]
        private static extern uint WlanEnumInterfaces(IntPtr hClientHandle, IntPtr pReserved, out IntPtr ppInterfaceList);

        [DllImport("wlanapi.dll")]
        private static extern uint WlanScan(IntPtr hClientHandle, ref Guid pInterfaceGuid, IntPtr pDot11Ssid, IntPtr pIeData, IntPtr pReserved);

        [DllImport("wlanapi.dll")]
        private static extern uint WlanGetAvailableNetworkList(IntPtr hClientHandle, ref Guid pInterfaceGuid, uint dwFlags, IntPtr pReserved, out IntPtr ppAvailableNetworkList);

        [DllImport("wlanapi.dll")]
        private static extern void WlanFreeMemory(IntPtr pMemory);

        private static string RunNetsh(string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("netsh", args)
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process p = Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(3000);
                    return output;
                }
            }
            catch { return ""; }
        }

        public static string GetConnectedSsid()
        {
            List<WifiNetworkInfo> nets = ScanNetworks(false);
            foreach (WifiNetworkInfo n in nets)
            {
                if (n.IsConnected) return n.Ssid;
            }
            return "";
        }

        public static List<WifiNetworkInfo> ScanNetworks(bool triggerActiveScan)
        {
            Dictionary<string, WifiNetworkInfo> bySsid = new Dictionary<string, WifiNetworkInfo>(StringComparer.OrdinalIgnoreCase);
            IntPtr hClient = IntPtr.Zero;
            uint negVer;

            if (WlanOpenHandle(2, IntPtr.Zero, out negVer, out hClient) != 0 || hClient == IntPtr.Zero)
                return new List<WifiNetworkInfo>();

            try
            {
                IntPtr pIfList;
                if (WlanEnumInterfaces(hClient, IntPtr.Zero, out pIfList) != 0 || pIfList == IntPtr.Zero)
                    return new List<WifiNetworkInfo>();

                try
                {
                    int ifCount = Marshal.ReadInt32(pIfList, 0);
                    long offset = 8; // dwNumberOfItems (4) + dwIndex (4)
                    int ifStructSize = Marshal.SizeOf(typeof(WLAN_INTERFACE_INFO));

                    for (int i = 0; i < ifCount; i++)
                    {
                        IntPtr pIf = new IntPtr(pIfList.ToInt64() + offset + (i * ifStructSize));
                        WLAN_INTERFACE_INFO iface = (WLAN_INTERFACE_INFO)Marshal.PtrToStructure(pIf, typeof(WLAN_INTERFACE_INFO));

                        if (triggerActiveScan)
                        {
                            WlanScan(hClient, ref iface.InterfaceGuid, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                            Thread.Sleep(700);
                        }

                        IntPtr pNetList;
                        if (WlanGetAvailableNetworkList(hClient, ref iface.InterfaceGuid, 3 /* INCLUDE_ALL */, IntPtr.Zero, out pNetList) == 0 && pNetList != IntPtr.Zero)
                        {
                            try
                            {
                                int netCount = Marshal.ReadInt32(pNetList, 0);
                                long netOffset = 8;
                                int netSize = Marshal.SizeOf(typeof(WLAN_AVAILABLE_NETWORK));

                                for (int j = 0; j < netCount; j++)
                                {
                                    IntPtr pNet = new IntPtr(pNetList.ToInt64() + netOffset + (j * netSize));
                                    WLAN_AVAILABLE_NETWORK net = (WLAN_AVAILABLE_NETWORK)Marshal.PtrToStructure(pNet, typeof(WLAN_AVAILABLE_NETWORK));

                                    if (net.dot11Ssid.uSSIDLength == 0) continue;
                                    string ssid = Encoding.UTF8.GetString(net.dot11Ssid.ucSSID, 0, (int)net.dot11Ssid.uSSIDLength).Trim();
                                    if (string.IsNullOrEmpty(ssid)) continue;

                                    bool isConn = (net.dwFlags & 1) != 0;
                                    bool hasProf = ((net.dwFlags & 2) != 0) || !string.IsNullOrEmpty(net.strProfileName);
                                    int sig = (int)net.wlanSignalQuality;

                                    WifiNetworkInfo existing;
                                    if (bySsid.TryGetValue(ssid, out existing))
                                    {
                                        if (isConn) existing.IsConnected = true;
                                        if (hasProf) { existing.HasProfile = true; existing.ProfileName = net.strProfileName; }
                                        if (sig > existing.SignalPercent) existing.SignalPercent = sig;
                                    }
                                    else
                                    {
                                        bySsid[ssid] = new WifiNetworkInfo
                                        {
                                            Ssid = ssid,
                                            SignalPercent = sig,
                                            IsSecured = net.bSecurityEnabled,
                                            IsConnected = isConn,
                                            HasProfile = hasProf,
                                            ProfileName = net.strProfileName ?? ""
                                        };
                                    }
                                }
                            }
                            finally
                            {
                                WlanFreeMemory(pNetList);
                            }
                        }
                    }
                }
                finally
                {
                    WlanFreeMemory(pIfList);
                }
            }
            finally
            {
                WlanCloseHandle(hClient, IntPtr.Zero);
            }

            List<WifiNetworkInfo> result = new List<WifiNetworkInfo>(bySsid.Values);
            result.Sort(delegate(WifiNetworkInfo a, WifiNetworkInfo b)
            {
                if (a.IsConnected != b.IsConnected) return a.IsConnected ? -1 : 1;
                if (a.HasProfile != b.HasProfile) return a.HasProfile ? -1 : 1;
                return b.SignalPercent.CompareTo(a.SignalPercent);
            });
            return result;
        }

        public static void ConnectSaved(string profileOrSsid)
        {
            RunNetsh("wlan connect name=\"" + profileOrSsid + "\"");
        }

        public static void Disconnect()
        {
            RunNetsh("wlan disconnect");
        }

        public static void ConnectWithPassword(string ssid, string password)
        {
            string safeSsid = SecurityElement.Escape(ssid);
            string safePass = SecurityElement.Escape(password);
            string xml = "<?xml version=\"1.0\"?>" +
                "<WLANProfile xmlns=\"http://www.microsoft.com/networking/WLAN/profile/v1\">" +
                "<name>" + safeSsid + "</name>" +
                "<SSIDConfig><SSID><name>" + safeSsid + "</name></SSID></SSIDConfig>" +
                "<connectionType>ESS</connectionType><connectionMode>auto</connectionMode>" +
                "<MSM><security><authEncryption><authentication>WPA2PSK</authentication>" +
                "<encryption>AES</encryption><useOneX>false</useOneX></authEncryption>" +
                "<sharedKey><keyType>passPhrase</keyType><protected>false</protected>" +
                "<keyMaterial>" + safePass + "</keyMaterial></sharedKey></security></MSM></WLANProfile>";

            string tempFile = Path.Combine(Path.GetTempPath(), "mydock_wifi_" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                File.WriteAllText(tempFile, xml, Encoding.UTF8);
                RunNetsh("wlan add profile filename=\"" + tempFile + "\" user=current");
                RunNetsh("wlan connect name=\"" + ssid + "\"");
            }
            finally
            {
                try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
            }
        }
    }

    public class BluetoothDeviceInfo
    {
        public string Name { get; set; }
        public ulong Address { get; set; }
        public bool IsConnected { get; set; }
        public bool IsPaired { get; set; }
        public int BatteryPercent { get; set; } // -1 if unavailable

        public BluetoothDeviceInfo()
        {
            BatteryPercent = -1;
        }
    }

    public static class BluetoothService
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEMTIME
        {
            public ushort wYear, wMonth, wDayOfWeek, wDay, wHour, wMinute, wSecond, wMilliseconds;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct BLUETOOTH_DEVICE_INFO
        {
            public uint dwSize;
            public ulong Address;
            public uint ulClassofDevice;
            [MarshalAs(UnmanagedType.Bool)] public bool fConnected;
            [MarshalAs(UnmanagedType.Bool)] public bool fRemembered;
            [MarshalAs(UnmanagedType.Bool)] public bool fAuthenticated;
            public SYSTEMTIME stLastSeen;
            public SYSTEMTIME stLastUsed;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)]
            public string szName;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BLUETOOTH_DEVICE_SEARCH_PARAMS
        {
            public uint dwSize;
            [MarshalAs(UnmanagedType.Bool)] public bool fReturnAuthenticated;
            [MarshalAs(UnmanagedType.Bool)] public bool fReturnRemembered;
            [MarshalAs(UnmanagedType.Bool)] public bool fReturnUnknown;
            [MarshalAs(UnmanagedType.Bool)] public bool fReturnConnected;
            [MarshalAs(UnmanagedType.Bool)] public bool fIssueInquiry;
            public byte cTimeoutMultiplier;
            public IntPtr hRadio;
        }

        [DllImport("BluetoothAPIs.dll", SetLastError = true)]
        private static extern IntPtr BluetoothFindFirstDevice(ref BLUETOOTH_DEVICE_SEARCH_PARAMS pbtsp, ref BLUETOOTH_DEVICE_INFO pbtdi);

        [DllImport("BluetoothAPIs.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool BluetoothFindNextDevice(IntPtr hFind, ref BLUETOOTH_DEVICE_INFO pbtdi);

        [DllImport("BluetoothAPIs.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool BluetoothFindDeviceClose(IntPtr hFind);

        [DllImport("BluetoothAPIs.dll", SetLastError = true)]
        private static extern uint BluetoothSetServiceState(IntPtr hRadio, ref BLUETOOTH_DEVICE_INFO pbtdi, ref Guid pGuidService, uint dwServiceFlags);

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVINFO_DATA
        {
            public uint cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DEVPROPKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr SetupDiGetClassDevs(IntPtr ClassGuid, string Enumerator, IntPtr hwndParent, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInfo(IntPtr DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool SetupDiGetDeviceInstanceId(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, StringBuilder DeviceInstanceId, int DeviceInstanceIdSize, out int RequiredSize);

        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool SetupDiGetDeviceProperty(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, ref DEVPROPKEY PropertyKey, out uint PropertyType, byte[] PropertyBuffer, int PropertyBufferSize, out int RequiredSize, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

        public static Dictionary<string, int> GetBluetoothBatteriesByName()
        {
            Dictionary<string, int> result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            IntPtr hDevInfo = SetupDiGetClassDevs(IntPtr.Zero, null, IntPtr.Zero, 0x04 /* DIGCF_ALLCLASSES */ | 0x02 /* DIGCF_PRESENT */);
            if (hDevInfo == IntPtr.Zero || hDevInfo == new IntPtr(-1))
                return result;

            try
            {
                DEVPROPKEY keyBattery = new DEVPROPKEY
                {
                    fmtid = new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"),
                    pid = 2
                };
                DEVPROPKEY keyFriendly = new DEVPROPKEY
                {
                    fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
                    pid = 14
                };
                DEVPROPKEY keyDesc = new DEVPROPKEY
                {
                    fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
                    pid = 2
                };

                SP_DEVINFO_DATA devData = new SP_DEVINFO_DATA();
                devData.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
                StringBuilder idSb = new StringBuilder(512);
                byte[] batBuf = new byte[16];
                byte[] nameBuf = new byte[512];

                for (uint i = 0; SetupDiEnumDeviceInfo(hDevInfo, i, ref devData); i++)
                {
                    int req = 0;
                    idSb.Length = 0;
                    if (!SetupDiGetDeviceInstanceId(hDevInfo, ref devData, idSb, idSb.Capacity, out req))
                        continue;

                    string instId = idSb.ToString();
                    if (!instId.StartsWith("BTH", StringComparison.OrdinalIgnoreCase))
                        continue;

                    uint propType = 0;
                    if (!SetupDiGetDeviceProperty(hDevInfo, ref devData, ref keyBattery, out propType, batBuf, batBuf.Length, out req, 0) || req < 1)
                        continue;

                    int batteryPct = batBuf[0];
                    if (batteryPct < 0 || batteryPct > 100) continue;

                    string name = "";
                    if (SetupDiGetDeviceProperty(hDevInfo, ref devData, ref keyFriendly, out propType, nameBuf, nameBuf.Length, out req, 0) && req >= 2)
                    {
                        name = Encoding.Unicode.GetString(nameBuf, 0, req).TrimEnd('\0').Trim();
                    }
                    if (string.IsNullOrEmpty(name) &&
                        SetupDiGetDeviceProperty(hDevInfo, ref devData, ref keyDesc, out propType, nameBuf, nameBuf.Length, out req, 0) && req >= 2)
                    {
                        name = Encoding.Unicode.GetString(nameBuf, 0, req).TrimEnd('\0').Trim();
                    }
                    if (string.IsNullOrEmpty(name)) continue;

                    // Clean common Hands-Free suffix so it matches the paired device name
                    string clean = name
                        .Replace(" Hands-Free AG Audio", "")
                        .Replace(" Hands-Free AG", "")
                        .Replace(" Hands-Free", "")
                        .Replace(" Stereo", "")
                        .Trim();

                    if (!string.IsNullOrEmpty(clean))
                    {
                        result[clean] = batteryPct;
                    }
                }
            }
            catch { }
            finally
            {
                SetupDiDestroyDeviceInfoList(hDevInfo);
            }
            return result;
        }

        public static List<BluetoothDeviceInfo> GetConnectedDevicesWithBattery()
        {
            List<BluetoothDeviceInfo> connected = new List<BluetoothDeviceInfo>();
            List<BluetoothDeviceInfo> all = GetDevices(false);
            foreach (BluetoothDeviceInfo d in all)
            {
                if (d.IsConnected && d.BatteryPercent >= 0)
                {
                    connected.Add(d);
                }
            }
            return connected;
        }

        public static List<BluetoothDeviceInfo> GetDevices(bool scanNearby)
        {
            Dictionary<string, BluetoothDeviceInfo> byName = new Dictionary<string, BluetoothDeviceInfo>(StringComparer.OrdinalIgnoreCase);

            // 1. Classic Bluetooth + optional live nearby inquiry scan
            try
            {
                BLUETOOTH_DEVICE_SEARCH_PARAMS search = new BLUETOOTH_DEVICE_SEARCH_PARAMS
                {
                    dwSize = (uint)Marshal.SizeOf(typeof(BLUETOOTH_DEVICE_SEARCH_PARAMS)),
                    fReturnAuthenticated = true,
                    fReturnRemembered = true,
                    fReturnConnected = true,
                    fReturnUnknown = scanNearby,
                    fIssueInquiry = scanNearby,
                    cTimeoutMultiplier = scanNearby ? (byte)2 : (byte)0,
                    hRadio = IntPtr.Zero
                };

                BLUETOOTH_DEVICE_INFO info = new BLUETOOTH_DEVICE_INFO
                {
                    dwSize = (uint)Marshal.SizeOf(typeof(BLUETOOTH_DEVICE_INFO))
                };

                IntPtr hFind = BluetoothFindFirstDevice(ref search, ref info);
                if (hFind != IntPtr.Zero)
                {
                    try
                    {
                        do
                        {
                            if (!string.IsNullOrEmpty(info.szName))
                            {
                                byName[info.szName] = new BluetoothDeviceInfo
                                {
                                    Name = info.szName,
                                    Address = info.Address,
                                    IsConnected = info.fConnected,
                                    IsPaired = info.fAuthenticated || info.fRemembered
                                };
                            }
                            info.dwSize = (uint)Marshal.SizeOf(typeof(BLUETOOTH_DEVICE_INFO));
                        }
                        while (BluetoothFindNextDevice(hFind, ref info));
                    }
                    finally
                    {
                        BluetoothFindDeviceClose(hFind);
                    }
                }
            }
            catch { }

            // 2. WinRT Classic + BLE paired devices (modern headphones, mice, controllers)
            AddWinRtBluetoothDevices(byName, BluetoothDevice.GetDeviceSelectorFromPairingState(true));
            AddWinRtBluetoothDevices(byName, BluetoothLEDevice.GetDeviceSelectorFromPairingState(true));

            // 3. Attach live PnP Bluetooth battery percentages
            Dictionary<string, int> batteries = GetBluetoothBatteriesByName();
            foreach (KeyValuePair<string, BluetoothDeviceInfo> kvp in byName)
            {
                int pct;
                if (batteries.TryGetValue(kvp.Key, out pct))
                {
                    kvp.Value.BatteryPercent = pct;
                }
                else
                {
                    foreach (KeyValuePair<string, int> b in batteries)
                    {
                        if (kvp.Key.IndexOf(b.Key, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            b.Key.IndexOf(kvp.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            kvp.Value.BatteryPercent = b.Value;
                            break;
                        }
                    }
                }
            }

            List<BluetoothDeviceInfo> list = new List<BluetoothDeviceInfo>(byName.Values);
            list.Sort(delegate(BluetoothDeviceInfo a, BluetoothDeviceInfo b)
            {
                if (a.IsConnected != b.IsConnected) return a.IsConnected ? -1 : 1;
                if (a.IsPaired != b.IsPaired) return a.IsPaired ? -1 : 1;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        private static void AddWinRtBluetoothDevices(Dictionary<string, BluetoothDeviceInfo> map, string aqsSelector)
        {
            try
            {
                string[] props = new string[] { "System.Devices.Aep.IsConnected" };
                DeviceInformationCollection col = WinRtHelper.AwaitOp(
                    DeviceInformation.FindAllAsync(aqsSelector, props), 1800);
                if (col == null) return;

                foreach (DeviceInformation d in col)
                {
                    if (string.IsNullOrEmpty(d.Name)) continue;
                    bool isConn = false;
                    object val;
                    if (d.Properties != null && d.Properties.TryGetValue("System.Devices.Aep.IsConnected", out val) && val is bool)
                    {
                        isConn = (bool)val;
                    }

                    BluetoothDeviceInfo existing;
                    if (map.TryGetValue(d.Name, out existing))
                    {
                        if (isConn) existing.IsConnected = true;
                        existing.IsPaired = true;
                    }
                    else
                    {
                        map[d.Name] = new BluetoothDeviceInfo
                        {
                            Name = d.Name,
                            Address = 0,
                            IsConnected = isConn,
                            IsPaired = true
                        };
                    }
                }
            }
            catch { }
        }

        public static void ToggleAudioConnection(BluetoothDeviceInfo dev, bool connect)
        {
            if (dev.Address == 0)
            {
                try { Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true }); } catch { }
                return;
            }
            try
            {
                BLUETOOTH_DEVICE_INFO info = new BLUETOOTH_DEVICE_INFO
                {
                    dwSize = (uint)Marshal.SizeOf(typeof(BLUETOOTH_DEVICE_INFO)),
                    Address = dev.Address,
                    szName = dev.Name
                };
                uint flags = connect ? 1u : 0u;
                Guid audioSink = new Guid("0000110B-0000-1000-8000-00805F9B34FB");
                Guid handsFree = new Guid("0000111E-0000-1000-8000-00805F9B34FB");
                BluetoothSetServiceState(IntPtr.Zero, ref info, ref audioSink, flags);
                BluetoothSetServiceState(IntPtr.Zero, ref info, ref handsFree, flags);
            }
            catch { }
        }
    }

    public class MediaPreviewInfo
    {
        public bool HasMedia { get; set; }
        public string Title { get; set; }
        public string Artist { get; set; }
        public string AppName { get; set; }
        public bool IsPlaying { get; set; }
        public ImageSource Thumbnail { get; set; }
    }

    public static class MediaService
    {
        public static MediaPreviewInfo GetCurrentMedia()
        {
            MediaPreviewInfo result = new MediaPreviewInfo { HasMedia = false };
            try
            {
                GlobalSystemMediaTransportControlsSessionManager mgr =
                    WinRtHelper.AwaitOp(GlobalSystemMediaTransportControlsSessionManager.RequestAsync(), 1200);
                if (mgr == null) return result;

                GlobalSystemMediaTransportControlsSession session = mgr.GetCurrentSession();
                if (session == null) return result;

                GlobalSystemMediaTransportControlsSessionPlaybackInfo pb = session.GetPlaybackInfo();
                if (pb != null)
                {
                    result.IsPlaying = pb.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                }

                string appId = session.SourceAppUserModelId ?? "";
                if (appId.IndexOf("firefox", StringComparison.OrdinalIgnoreCase) >= 0) result.AppName = "Firefox";
                else if (appId.IndexOf("chrome", StringComparison.OrdinalIgnoreCase) >= 0) result.AppName = "Chrome";
                else if (appId.IndexOf("msedge", StringComparison.OrdinalIgnoreCase) >= 0) result.AppName = "Edge";
                else if (appId.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0) result.AppName = "Spotify";
                else result.AppName = Path.GetFileNameWithoutExtension(appId);

                GlobalSystemMediaTransportControlsSessionMediaProperties props =
                    WinRtHelper.AwaitOp(session.TryGetMediaPropertiesAsync(), 1200);
                if (props != null)
                {
                    result.Title = props.Title ?? "";
                    result.Artist = !string.IsNullOrEmpty(props.Artist) ? props.Artist : (props.Subtitle ?? result.AppName);
                    result.HasMedia = !string.IsNullOrEmpty(result.Title);

                    if (props.Thumbnail != null)
                    {
                        try
                        {
                            using (IRandomAccessStreamWithContentType ras = WinRtHelper.AwaitOp(props.Thumbnail.OpenReadAsync(), 1000))
                            {
                                if (ras != null && ras.Size > 0 && ras.Size < 10 * 1024 * 1024)
                                {
                                    uint size = (uint)ras.Size;
                                    using (DataReader reader = new DataReader(ras.GetInputStreamAt(0)))
                                    {
                                        WinRtHelper.AwaitOp(reader.LoadAsync(size), 1000);
                                        byte[] bytes = new byte[size];
                                        reader.ReadBytes(bytes);
                                        using (MemoryStream ms = new MemoryStream(bytes))
                                        {
                                            BitmapImage bmp = new BitmapImage();
                                            bmp.BeginInit();
                                            bmp.CacheOption = BitmapCacheOption.OnLoad;
                                            bmp.StreamSource = ms;
                                            bmp.EndInit();
                                            bmp.Freeze();
                                            result.Thumbnail = bmp;
                                        }
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return result;
        }

        public static void TogglePlayPause()
        {
            try
            {
                GlobalSystemMediaTransportControlsSessionManager mgr =
                    WinRtHelper.AwaitOp(GlobalSystemMediaTransportControlsSessionManager.RequestAsync(), 800);
                if (mgr != null)
                {
                    GlobalSystemMediaTransportControlsSession s = mgr.GetCurrentSession();
                    if (s != null) { WinRtHelper.AwaitOp(s.TryTogglePlayPauseAsync(), 500); return; }
                }
            }
            catch { }
            Win32Interop.SendMediaKey(Win32Interop.VK_MEDIA_PLAY_PAUSE);
        }

        public static void NextTrack()
        {
            try
            {
                GlobalSystemMediaTransportControlsSessionManager mgr =
                    WinRtHelper.AwaitOp(GlobalSystemMediaTransportControlsSessionManager.RequestAsync(), 800);
                if (mgr != null)
                {
                    GlobalSystemMediaTransportControlsSession s = mgr.GetCurrentSession();
                    if (s != null) { WinRtHelper.AwaitOp(s.TrySkipNextAsync(), 500); return; }
                }
            }
            catch { }
            Win32Interop.SendMediaKey(Win32Interop.VK_MEDIA_NEXT_TRACK);
        }

        public static void PreviousTrack()
        {
            try
            {
                GlobalSystemMediaTransportControlsSessionManager mgr =
                    WinRtHelper.AwaitOp(GlobalSystemMediaTransportControlsSessionManager.RequestAsync(), 800);
                if (mgr != null)
                {
                    GlobalSystemMediaTransportControlsSession s = mgr.GetCurrentSession();
                    if (s != null) { WinRtHelper.AwaitOp(s.TrySkipPreviousAsync(), 500); return; }
                }
            }
            catch { }
            Win32Interop.SendMediaKey(Win32Interop.VK_MEDIA_PREV_TRACK);
        }
    }

    public class InstalledAppInfo
    {
        public string Name { get; set; }
        public string ShortcutPath { get; set; }
        public string TargetPath { get; set; }
        public string Arguments { get; set; }
        public string AppUserModelId { get; set; }
        public string SearchKeywords { get; set; }
        public bool IsUwp { get; set; }
    }

    public static class InstalledAppsService
    {
        private const uint SHGFI_DISPLAYNAME = 0x000000200;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(
            string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        public static string GetLocalizedDisplayName(string path)
        {
            try
            {
                SHFILEINFO shfi = new SHFILEINFO();
                IntPtr res = SHGetFileInfo(path, 0, ref shfi, (uint)Marshal.SizeOf(shfi), SHGFI_DISPLAYNAME);
                if (res != IntPtr.Zero && !string.IsNullOrEmpty(shfi.szDisplayName))
                {
                    string display = shfi.szDisplayName.Trim();
                    if (display.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                        display = display.Substring(0, display.Length - 4).Trim();
                    if (!string.IsNullOrEmpty(display))
                        return display;
                }
            }
            catch { }
            return Path.GetFileNameWithoutExtension(path);
        }

        private static List<InstalledAppInfo> _cachedApps = null;
        private static bool _warmedUp = false;
        private static readonly object _lock = new object();

        public static bool IsCacheReady
        {
            get { lock (_lock) { return _cachedApps != null; } }
        }

        public static void WarmUpAsync()
        {
            lock (_lock)
            {
                if (_warmedUp) return;
                _warmedUp = true;
            }

            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    List<InstalledAppInfo> apps = GetInstalledApps(false);
                    // Pre-cache all app icons in background so typing never stalls on Shell I/O
                    for (int i = 0; i < apps.Count; i++)
                    {
                        InstalledAppInfo a = apps[i];
                        string iconPath = !string.IsNullOrEmpty(a.ShortcutPath)
                            ? a.ShortcutPath
                            : (!string.IsNullOrEmpty(a.TargetPath) ? a.TargetPath : (a.IsUwp && !string.IsNullOrEmpty(a.AppUserModelId) ? ("shell:AppsFolder\\" + a.AppUserModelId) : ""));
                        if (!string.IsNullOrEmpty(iconPath) && IconExtractor.TryGetCachedIcon(iconPath) == null)
                        {
                            IconExtractor.GetIconForPath(iconPath, IntPtr.Zero);
                        }
                    }
                }
                catch { }
            });
        }

        public static List<InstalledAppInfo> GetInstalledApps(bool forceRefresh)
        {
            lock (_lock)
            {
                if (!forceRefresh && _cachedApps != null)
                    return _cachedApps;

                Dictionary<string, InstalledAppInfo> byName = new Dictionary<string, InstalledAppInfo>(StringComparer.OrdinalIgnoreCase);

                string[] roots = new string[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs")
                };

                foreach (string root in roots)
                {
                    ScanFolder(root, byName);
                }

                // Merge Microsoft Store / UWP / Packaged apps from shell:AppsFolder
                // so the list matches Windows Start Menu search results.
                ScanShellAppsFolder(byName);

                List<InstalledAppInfo> list = new List<InstalledAppInfo>(byName.Values);
                list.Sort(delegate(InstalledAppInfo a, InstalledAppInfo b)
                {
                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                });
                _cachedApps = list;
                return _cachedApps;
            }
        }

        private static void ScanShellAppsFolder(Dictionary<string, InstalledAppInfo> map)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("Shell.Application");
                if (shellType == null) return;
                object shell = Activator.CreateInstance(shellType);
                object folder = shellType.InvokeMember(
                    "NameSpace",
                    System.Reflection.BindingFlags.InvokeMethod,
                    null, shell, new object[] { "shell:AppsFolder" });
                if (folder == null) return;

                object items = folder.GetType().InvokeMember(
                    "Items",
                    System.Reflection.BindingFlags.InvokeMethod,
                    null, folder, null);
                if (items == null) return;

                System.Collections.IEnumerable enumItems = items as System.Collections.IEnumerable;
                if (enumItems == null) return;

                foreach (object item in enumItems)
                {
                    try
                    {
                        Type it = item.GetType();
                        string name = it.InvokeMember("Name", System.Reflection.BindingFlags.GetProperty, null, item, null) as string;
                        string parsePath = it.InvokeMember("Path", System.Reflection.BindingFlags.GetProperty, null, item, null) as string;
                        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(parsePath)) continue;

                        name = name.Trim();
                        string lower = name.ToLowerInvariant();
                        if (lower.Contains("uninstall") || lower.Contains("desinstalar") ||
                            lower.Contains("readme") || lower.Contains("manual") ||
                            lower.Contains("website") || lower.Contains("ajuda"))
                            continue;

                        if (map.ContainsKey(name)) continue;

                        bool isFilePath = File.Exists(parsePath);
                        if (isFilePath)
                        {
                            string target, args, resolvedName;
                            IconExtractor.ResolveShortcut(parsePath, out target, out args, out resolvedName);
                            map[name] = new InstalledAppInfo
                            {
                                Name = name,
                                ShortcutPath = parsePath,
                                TargetPath = !string.IsNullOrEmpty(target) ? target : parsePath,
                                Arguments = args ?? "",
                                AppUserModelId = "",
                                IsUwp = false
                            };
                        }
                        else
                        {
                            map[name] = new InstalledAppInfo
                            {
                                Name = name,
                                ShortcutPath = "",
                                TargetPath = "",
                                Arguments = "",
                                AppUserModelId = parsePath,
                                IsUwp = true
                            };
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static void ScanFolder(string dir, Dictionary<string, InstalledAppInfo> map)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;

            try
            {
                foreach (string file in Directory.GetFiles(dir, "*.lnk"))
                {
                    string rawName = Path.GetFileNameWithoutExtension(file);
                    if (string.IsNullOrEmpty(rawName)) continue;

                    string name = GetLocalizedDisplayName(file);
                    if (string.IsNullOrEmpty(name)) name = rawName;

                    string lower = (rawName + " " + name).ToLowerInvariant();
                    if (lower.Contains("uninstall") || lower.Contains("desinstalar") ||
                        lower.Contains("readme") || lower.Contains("help") ||
                        lower.Contains("manual") || lower.Contains("website") ||
                        lower.Contains("ajuda"))
                        continue;

                    if (!map.ContainsKey(name))
                    {
                        string target, args, resolvedName;
                        IconExtractor.ResolveShortcut(file, out target, out args, out resolvedName);
                        map[name] = new InstalledAppInfo
                        {
                            Name = name,
                            ShortcutPath = file,
                            TargetPath = !string.IsNullOrEmpty(target) ? target : file,
                            Arguments = args ?? ""
                        };
                    }
                }

                foreach (string sub in Directory.GetDirectories(dir))
                {
                    ScanFolder(sub, map);
                }
            }
            catch { }
        }
    }

    public class TrayAppInfo
    {
        public string Name { get; set; }
        public string ExecutablePath { get; set; }
        public int ProcessId { get; set; }
        public IntPtr MainWindowHandle { get; set; }
    }

    public static class TrayAppsService
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern uint ExtractIconEx(string lpszFile, int nIconIndex, IntPtr[] phiconLarge, IntPtr[] phiconSmall, uint nIcons);

        private static bool HasEmbeddedIcon(string exePath)
        {
            try
            {
                return ExtractIconEx(exePath, -1, null, null, 0) > 0;
            }
            catch
            {
                return false;
            }
        }

        private static readonly HashSet<string> NeverShowInTray = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "MyDock.exe",
            "explorer.exe",
            "Taskmgr.exe",
            "svchost.exe",
            "dllhost.exe",
            "MoNotificationUx.exe",
            "firefox.exe",
            "chrome.exe",
            "msedge.exe",
            "brave.exe",
            "opera.exe"
        };

        private static readonly HashSet<string> AlwaysAllowIfRunning = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SecurityHealthSystray.exe",
            "OneDrive.exe",
            "nvcontainer.exe",
            "RadeonSoftware.exe",
            "vgtray.exe"
        };

        private static string ExpandKnownFolderGuid(string rawPath)
        {
            if (string.IsNullOrEmpty(rawPath)) return "";
            string p = rawPath.Trim();
            if (p.StartsWith("{6D809377-6AF0-444B-8957-A3773F02200E}", StringComparison.OrdinalIgnoreCase))
                return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + p.Substring(38);
            if (p.StartsWith("{7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E}", StringComparison.OrdinalIgnoreCase))
                return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) + p.Substring(38);
            if (p.StartsWith("{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}", StringComparison.OrdinalIgnoreCase))
                return Environment.GetFolderPath(Environment.SpecialFolder.System) + p.Substring(38);
            if (p.StartsWith("{F38BF404-1D43-42F2-9305-67DE0B28FC23}", StringComparison.OrdinalIgnoreCase))
                return Environment.GetFolderPath(Environment.SpecialFolder.Windows) + p.Substring(38);
            return p;
        }

        private static Dictionary<string, string> ReadKnownTrayExeTooltips()
        {
            // Maps full exe path (and fallback exe filename) -> tooltip label from Windows 11 NotifyIconSettings
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (Microsoft.Win32.RegistryKey root = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings"))
                {
                    if (root == null) return map;
                    foreach (string subName in root.GetSubKeyNames())
                    {
                        try
                        {
                            using (Microsoft.Win32.RegistryKey sub = root.OpenSubKey(subName))
                            {
                                if (sub == null) continue;
                                string rawExe = sub.GetValue("ExecutablePath") as string;
                                if (string.IsNullOrEmpty(rawExe)) continue;

                                string expanded = ExpandKnownFolderGuid(rawExe);
                                string tip = sub.GetValue("InitialTooltip") as string;
                                if (!string.IsNullOrEmpty(tip))
                                {
                                    tip = tip.Trim();
                                    // Keep tooltips concise and clean
                                    int dashIdx = tip.IndexOf(" — ");
                                    if (dashIdx > 0) tip = tip.Substring(0, dashIdx).Trim();
                                    if (tip.Length > 36) tip = tip.Substring(0, 36).Trim();
                                }
                                else
                                {
                                    tip = "";
                                }

                                string fileName = Path.GetFileName(expanded);
                                if (!string.IsNullOrEmpty(expanded))
                                {
                                    string existing;
                                    if (!map.TryGetValue(expanded, out existing) || string.IsNullOrEmpty(existing))
                                        map[expanded] = tip;
                                }
                                if (!string.IsNullOrEmpty(fileName))
                                {
                                    string existing;
                                    if (!map.TryGetValue(fileName, out existing) || string.IsNullOrEmpty(existing))
                                        map[fileName] = tip;
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return map;
        }

        public static List<TrayAppInfo> GetBackgroundTrayApps()
        {
            Dictionary<string, TrayAppInfo> byExePath = new Dictionary<string, TrayAppInfo>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> knownTray = ReadKnownTrayExeTooltips();
            int mySession = Process.GetCurrentProcess().SessionId;

            try
            {
                Process[] procs = Process.GetProcesses();
                foreach (Process p in procs)
                {
                    try
                    {
                        if (p.SessionId != mySession) continue;

                        string path = Win32Interop.GetProcessPath((uint)p.Id);
                        if (string.IsNullOrEmpty(path)) continue;

                        string exeName = Path.GetFileName(path);
                        if (string.IsNullOrEmpty(exeName)) continue;
                        if (NeverShowInTray.Contains(exeName)) continue;

                        // Keep only processes registered in Windows 11 NotifyIconSettings OR explicitly allowed system tray apps
                        string tooltip;
                        bool isKnownTray = knownTray.TryGetValue(path, out tooltip);
                        if (!isKnownTray)
                        {
                            isKnownTray = knownTray.TryGetValue(exeName, out tooltip);
                        }
                        if (!isKnownTray && !AlwaysAllowIfRunning.Contains(exeName))
                            continue;

                        // Ensure the executable actually has an embedded icon so no blank placeholder icons appear
                        if (!AlwaysAllowIfRunning.Contains(exeName) && !HasEmbeddedIcon(path))
                            continue;

                        // Skip browsers that only show a tray icon during temporary events (camera/mic sharing)
                        if (string.Equals(exeName, "firefox.exe", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(exeName, "chrome.exe", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(exeName, "msedge.exe", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(exeName, "brave.exe", StringComparison.OrdinalIgnoreCase))
                        {
                            if (p.MainWindowHandle != IntPtr.Zero && Win32Interop.IsWindowVisible(p.MainWindowHandle))
                                continue;
                        }

                        // Resolve the real UI window (including hidden-to-tray windows, ignoring dummy helper windows like Winit 14x14 targets)
                        IntPtr bestHwnd = Win32Interop.FindBestAppWindowForPid((uint)p.Id, true);

                        // Deduplicate by exact executable path (preferring an instance with a real app window handle)
                        TrayAppInfo existing;
                        if (byExePath.TryGetValue(path, out existing))
                        {
                            if (existing.MainWindowHandle == IntPtr.Zero && bestHwnd != IntPtr.Zero)
                            {
                                existing.MainWindowHandle = bestHwnd;
                                existing.ProcessId = p.Id;
                            }
                            continue;
                        }

                        string friendly = !string.IsNullOrEmpty(tooltip) ? tooltip : Path.GetFileNameWithoutExtension(path);
                        if (string.IsNullOrEmpty(tooltip))
                        {
                            try
                            {
                                FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(path);
                                if (!string.IsNullOrEmpty(fvi.ProductName) && fvi.ProductName.Length <= 32)
                                    friendly = fvi.ProductName.Trim();
                                else if (!string.IsNullOrEmpty(fvi.FileDescription) && fvi.FileDescription.Length <= 32)
                                    friendly = fvi.FileDescription.Trim();
                            }
                            catch { }
                        }

                        if (string.Equals(exeName, "SecurityHealthSystray.exe", StringComparison.OrdinalIgnoreCase))
                            friendly = "Segurança do Windows";
                        else if (string.Equals(exeName, "nvcontainer.exe", StringComparison.OrdinalIgnoreCase))
                            friendly = "NVIDIA";

                        byExePath[path] = new TrayAppInfo
                        {
                            Name = friendly,
                            ExecutablePath = path,
                            ProcessId = p.Id,
                            MainWindowHandle = bestHwnd
                        };
                    }
                    catch { }
                    finally
                    {
                        try { p.Dispose(); } catch { }
                    }
                }
            }
            catch { }

            List<TrayAppInfo> list = new List<TrayAppInfo>(byExePath.Values);
            list.Sort(delegate(TrayAppInfo a, TrayAppInfo b)
            {
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }
    }

    public class NotificationItemInfo
    {
        public uint Id { get; set; }
        public string AppName { get; set; }
        public string AppUserModelId { get; set; }
        public string Title { get; set; }
        public string Body { get; set; }
        public string TimeText { get; set; }
    }

    public static class NotificationService
    {
        private static readonly HashSet<uint> _dismissedIds = new HashSet<uint>();
        private static readonly object _dismissLock = new object();

        public static List<NotificationItemInfo> GetNotifications(out bool accessGranted)
        {
            accessGranted = false;
            List<NotificationItemInfo> list = new List<NotificationItemInfo>();
            try
            {
                UserNotificationListener listener = UserNotificationListener.Current;
                if (listener == null) return list;

                UserNotificationListenerAccessStatus status = listener.GetAccessStatus();
                if (status == UserNotificationListenerAccessStatus.Unspecified)
                {
                    status = WinRtHelper.AwaitOp(listener.RequestAccessAsync(), 1200);
                }
                if (status != UserNotificationListenerAccessStatus.Allowed)
                    return list;

                accessGranted = true;
                IReadOnlyList<UserNotification> notifs = WinRtHelper.AwaitOp(
                    listener.GetNotificationsAsync(NotificationKinds.Toast), 1500);
                if (notifs == null) return list;

                foreach (UserNotification n in notifs)
                {
                    try
                    {
                        lock (_dismissLock)
                        {
                            if (_dismissedIds.Contains(n.Id)) continue;
                        }

                        string appName = "Windows";
                        string aumid = "";
                        if (n.AppInfo != null)
                        {
                            aumid = n.AppInfo.AppUserModelId ?? "";
                            if (n.AppInfo.DisplayInfo != null && !string.IsNullOrEmpty(n.AppInfo.DisplayInfo.DisplayName))
                                appName = n.AppInfo.DisplayInfo.DisplayName;
                        }

                        string title = "";
                        string body = "";
                        if (n.Notification != null && n.Notification.Visual != null)
                        {
                            NotificationBinding binding = n.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric);
                            if (binding != null)
                            {
                                IReadOnlyList<AdaptiveNotificationText> texts = binding.GetTextElements();
                                if (texts != null && texts.Count > 0)
                                {
                                    title = texts[0].Text ?? "";
                                    StringBuilder bodySb = new StringBuilder();
                                    for (int i = 1; i < texts.Count; i++)
                                    {
                                        if (!string.IsNullOrEmpty(texts[i].Text))
                                        {
                                            if (bodySb.Length > 0) bodySb.Append(" ");
                                            bodySb.Append(texts[i].Text);
                                        }
                                    }
                                    body = bodySb.ToString();
                                }
                            }
                        }

                        if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(body))
                            title = "Nova notificação";

                        list.Add(new NotificationItemInfo
                        {
                            Id = n.Id,
                            AppName = appName,
                            AppUserModelId = aumid,
                            Title = title,
                            Body = body,
                            TimeText = n.CreationTime.LocalDateTime.ToString("HH:mm")
                        });
                    }
                    catch { }
                }

                list.Reverse();
            }
            catch { }
            return list;
        }

        public static void RemoveNotification(uint id)
        {
            lock (_dismissLock)
            {
                _dismissedIds.Add(id);
            }
            try
            {
                UserNotificationListener listener = UserNotificationListener.Current;
                if (listener != null) listener.RemoveNotification(id);
            }
            catch { }
        }

        public static void ClearAll(List<NotificationItemInfo> currentItems)
        {
            if (currentItems != null)
            {
                lock (_dismissLock)
                {
                    foreach (NotificationItemInfo item in currentItems)
                    {
                        _dismissedIds.Add(item.Id);
                    }
                }
            }
            try
            {
                UserNotificationListener listener = UserNotificationListener.Current;
                if (listener != null)
                {
                    if (currentItems != null)
                    {
                        foreach (NotificationItemInfo item in currentItems)
                        {
                            try { listener.RemoveNotification(item.Id); } catch { }
                        }
                    }
                    listener.ClearNotifications();
                }
            }
            catch { }
        }

        public static void OpenNotificationApp(NotificationItemInfo item)
        {
            if (item == null) return;

            // 1. Try focusing an already open window matching this app
            try
            {
                List<RunningWindowInfo> wins = WindowTracker.GetOpenWindows(IntPtr.Zero);
                foreach (RunningWindowInfo w in wins)
                {
                    if ((!string.IsNullOrEmpty(item.AppName) &&
                         (w.AppName.IndexOf(item.AppName, StringComparison.OrdinalIgnoreCase) >= 0 ||
                          item.AppName.IndexOf(w.AppName, StringComparison.OrdinalIgnoreCase) >= 0 ||
                          w.Title.IndexOf(item.AppName, StringComparison.OrdinalIgnoreCase) >= 0)))
                    {
                        Win32Interop.FocusOrToggleWindow(w.Hwnd);
                        return;
                    }
                }
            }
            catch { }

            // 2. Launch via AppUserModelId (works for UWP/Store apps and registered Win32 apps)
            if (!string.IsNullOrEmpty(item.AppUserModelId))
            {
                try
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", "shell:AppsFolder\\" + item.AppUserModelId) { UseShellExecute = true });
                    return;
                }
                catch { }
            }

            // 3. Fallback: match installed Start Menu apps by name
            if (!string.IsNullOrEmpty(item.AppName))
            {
                try
                {
                    List<InstalledAppInfo> apps = InstalledAppsService.GetInstalledApps(false);
                    foreach (InstalledAppInfo app in apps)
                    {
                        if (app.Name.IndexOf(item.AppName, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            item.AppName.IndexOf(app.Name, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            Process.Start(new ProcessStartInfo(app.ShortcutPath) { UseShellExecute = true });
                            return;
                        }
                    }
                }
                catch { }
            }
        }
    }

    public static class BatterySaverService
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;
            public byte BatteryFlag;
            public byte BatteryLifePercent;
            public byte SystemStatusFlag;
            public int BatteryLifeTime;
            public int BatteryFullLifeTime;
        }

        [DllImport("kernel32.dll")]
        private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS sps);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr hMem);

        [DllImport("powrprof.dll")]
        private static extern uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

        [DllImport("powrprof.dll")]
        private static extern uint PowerSetActiveScheme(IntPtr UserRootPowerKey, ref Guid SchemeGuid);

        [DllImport("powrprof.dll")]
        private static extern uint PowerReadACValueIndex(
            IntPtr RootPowerKey, ref Guid SchemeGuid, ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid, out uint AcValueIndex);

        [DllImport("powrprof.dll")]
        private static extern uint PowerReadDCValueIndex(
            IntPtr RootPowerKey, ref Guid SchemeGuid, ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid, out uint DcValueIndex);

        [DllImport("powrprof.dll")]
        private static extern uint PowerWriteACValueIndex(
            IntPtr RootPowerKey, ref Guid SchemeGuid, ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid, uint AcValueIndex);

        [DllImport("powrprof.dll")]
        private static extern uint PowerWriteDCValueIndex(
            IntPtr RootPowerKey, ref Guid SchemeGuid, ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid, uint DcValueIndex);

        [DllImport("powrprof.dll")]
        private static extern uint PowerGetActualOverlayScheme(out Guid ActualOverlayGuid);

        [DllImport("powrprof.dll")]
        private static extern uint PowerSetActiveOverlayScheme(ref Guid OverlaySchemeGuid);

        private static readonly Guid SubEnergySaver = new Guid("de830923-a562-41af-a086-e3a2c6bad2da");
        private static readonly Guid SettingBattThreshold = new Guid("e69653ca-cf7f-4f05-aa73-cb833fa90ad4");
        private static readonly Guid OverlayBetterBattery = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");

        private static bool _cachedEnabled = false;
        private static int _lastCheckTick = 0;
        private static bool _hasCached = false;

        private static string RestoreFilePath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MyDock");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return Path.Combine(dir, "battery_saver_restore.txt");
            }
        }

        private static bool TryGetActiveSchemeGuid(out Guid scheme)
        {
            scheme = Guid.Empty;
            IntPtr ptr = IntPtr.Zero;
            try
            {
                if (PowerGetActiveScheme(IntPtr.Zero, out ptr) == 0 && ptr != IntPtr.Zero)
                {
                    scheme = (Guid)Marshal.PtrToStructure(ptr, typeof(Guid));
                    return true;
                }
            }
            catch { }
            finally
            {
                if (ptr != IntPtr.Zero) LocalFree(ptr);
            }
            return false;
        }

        public static bool IsEnabledFast()
        {
            int now = Environment.TickCount;
            if (_hasCached && unchecked(now - _lastCheckTick) < 2500)
            {
                return _cachedEnabled;
            }
            return IsEnabled();
        }

        public static bool IsEnabled()
        {
            bool active = false;
            try
            {
                SYSTEM_POWER_STATUS sps;
                if (GetSystemPowerStatus(out sps) && sps.SystemStatusFlag == 1)
                {
                    active = true;
                }

                if (!active)
                {
                    try
                    {
                        using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Power"))
                        {
                            if (k != null)
                            {
                                object val = k.GetValue("EnergySaverState");
                                if (val is int && (int)val == 1)
                                {
                                    active = true;
                                }
                            }
                        }
                    }
                    catch { }
                }

                if (!active)
                {
                    Guid scheme;
                    if (TryGetActiveSchemeGuid(out scheme))
                    {
                        Guid sub = SubEnergySaver;
                        Guid set = SettingBattThreshold;
                        uint dc = 0;
                        if (PowerReadDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, out dc) == 0 && dc >= 100)
                        {
                            active = true;
                        }
                    }
                }

                if (!active && File.Exists(RestoreFilePath))
                {
                    Guid curOverlay;
                    if (PowerGetActualOverlayScheme(out curOverlay) == 0 && curOverlay == OverlayBetterBattery)
                    {
                        active = true;
                    }
                }
            }
            catch { }

            _cachedEnabled = active;
            _lastCheckTick = Environment.TickCount;
            _hasCached = true;
            return active;
        }

        public static bool SetEnabled(bool enable)
        {
            try
            {
                Guid scheme;
                if (!TryGetActiveSchemeGuid(out scheme))
                    return false;

                Guid sub = SubEnergySaver;
                Guid set = SettingBattThreshold;

                if (enable)
                {
                    uint curDc = 20;
                    uint curAc = 0;
                    PowerReadDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, out curDc);
                    PowerReadACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, out curAc);

                    Guid curOverlay = Guid.Empty;
                    PowerGetActualOverlayScheme(out curOverlay);

                    // Save previous threshold & power overlay before forcing 100% / BetterBattery
                    if (curDc < 100 && !File.Exists(RestoreFilePath))
                    {
                        try
                        {
                            File.WriteAllText(RestoreFilePath, curDc + "|" + curAc + "|" + curOverlay.ToString());
                        }
                        catch { }
                    }

                    uint wDc = PowerWriteDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, 100);
                    PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, 100);
                    PowerSetActiveScheme(IntPtr.Zero, ref scheme);

                    Guid eco = OverlayBetterBattery;
                    uint wOv = PowerSetActiveOverlayScheme(ref eco);

                    if (wDc == 0 || wOv == 0)
                    {
                        _cachedEnabled = true;
                        _lastCheckTick = Environment.TickCount;
                        _hasCached = true;
                        return true;
                    }
                }
                else
                {
                    uint restoreDc = 20;
                    uint restoreAc = 0;
                    Guid restoreOverlay = Guid.Empty;

                    try
                    {
                        if (File.Exists(RestoreFilePath))
                        {
                            string raw = (File.ReadAllText(RestoreFilePath) ?? "").Trim();
                            string[] parts = raw.Split('|');
                            if (parts.Length >= 1) uint.TryParse(parts[0], out restoreDc);
                            if (parts.Length >= 2) uint.TryParse(parts[1], out restoreAc);
                            if (parts.Length >= 3)
                            {
                                try { restoreOverlay = new Guid(parts[2]); } catch { }
                            }
                            File.Delete(RestoreFilePath);
                        }
                    }
                    catch { }

                    if (restoreDc >= 100) restoreDc = 20;
                    if (restoreAc >= 100) restoreAc = 0;

                    uint wDc = PowerWriteDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, restoreDc);
                    PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, restoreAc);
                    PowerSetActiveScheme(IntPtr.Zero, ref scheme);
                    uint wOv = PowerSetActiveOverlayScheme(ref restoreOverlay);

                    if (wDc == 0 || wOv == 0)
                    {
                        _cachedEnabled = false;
                        _lastCheckTick = Environment.TickCount;
                        _hasCached = true;
                        return true;
                    }
                }
            }
            catch { }

            return IsEnabled() == enable;
        }
    }
}
