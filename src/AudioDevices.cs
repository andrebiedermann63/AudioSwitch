using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace AudioSwitch
{
    /// <summary>Ein Wiedergabegerät, wie Windows es kennt.</summary>
    public class AudioDevice
    {
        /// <summary>Endpunkt-ID, z.B. {0.0.0.00000000}.{b3f8fa53-...}</summary>
        public string Id;
        /// <summary>Voller Name, z.B. "Lautsprecher (Realtek(R) Audio)"</summary>
        public string FriendlyName;
        /// <summary>Kurzer Name, z.B. "Lautsprecher"</summary>
        public string Description;

        public override string ToString() { return FriendlyName; }

        /// <summary>Der GUID-Teil der ID, so wie ihn Equalizer APO bei "Device:" erkennt.</summary>
        public static string ApoGuid(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            int start = id.LastIndexOf('{');
            int end = id.LastIndexOf('}');
            if (start < 0 || end <= start) return id;
            return id.Substring(start, end - start + 1);
        }
    }

    /// <summary>Lautstärke eines Programms auf einem Gerät (wie im Windows-Lautstärkemixer).</summary>
    public class AppVolume
    {
        public int ProcessId;
        /// <summary>0.0 bis 1.0</summary>
        public float Volume;
        public bool Muted;
        /// <summary>Gibt gerade Ton aus.</summary>
        public bool Active;
    }

    /// <summary>
    /// Zugriff auf die Wiedergabegeräte über die Windows-Core-Audio-Schnittstelle.
    /// Das Standardgerät wird über IPolicyConfig gesetzt. Diese Schnittstelle ist nicht offiziell dokumentiert,
    /// wird aber seit Windows 7 unverändert von allen bekannten Umschalt-Tools (z.B. SoundSwitch) benutzt.
    /// </summary>
    public static class AudioDevices
    {
        private const int DEVICE_STATE_ACTIVE = 1;
        private const int STGM_READ = 0;

        private static IMMDeviceEnumerator enumerator;

        private static IMMDeviceEnumerator Enumerator
        {
            get
            {
                if (enumerator == null) enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                return enumerator;
            }
        }

        /// <summary>Alle aktiven (angeschlossenen und eingeschalteten) Wiedergabegeräte.</summary>
        public static List<AudioDevice> GetActive()
        {
            List<AudioDevice> list = new List<AudioDevice>();
            IMMDeviceCollection col;
            if (Enumerator.EnumAudioEndpoints(EDataFlow.eRender, DEVICE_STATE_ACTIVE, out col) != 0 || col == null) return list;
            try
            {
                int count;
                col.GetCount(out count);
                for (int i = 0; i < count; i++)
                {
                    IMMDevice dev;
                    if (col.Item(i, out dev) != 0 || dev == null) continue;
                    try
                    {
                        AudioDevice d = Describe(dev);
                        if (d != null) list.Add(d);
                    }
                    finally { Marshal.ReleaseComObject(dev); }
                }
            }
            finally { Marshal.ReleaseComObject(col); }
            list.Sort(delegate(AudioDevice a, AudioDevice b)
            {
                return string.Compare(a.FriendlyName, b.FriendlyName, StringComparison.CurrentCultureIgnoreCase);
            });
            return list;
        }

        /// <summary>ID des aktuellen Standard-Wiedergabegeräts (Rolle "Multimedia"), oder "" wenn keins.</summary>
        public static string GetDefaultId()
        {
            IMMDevice dev;
            if (Enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out dev) != 0 || dev == null) return "";
            try
            {
                string id;
                dev.GetId(out id);
                return id ?? "";
            }
            finally { Marshal.ReleaseComObject(dev); }
        }

        /// <summary>Voller Name eines Geräts, oder "" wenn unbekannt.</summary>
        public static string GetName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            IMMDevice dev;
            if (Enumerator.GetDevice(id, out dev) != 0 || dev == null) return "";
            try
            {
                AudioDevice d = Describe(dev);
                return d != null ? d.FriendlyName : "";
            }
            finally { Marshal.ReleaseComObject(dev); }
        }

        /// <summary>True, wenn das Gerät angeschlossen und aktiv ist.</summary>
        public static bool IsActive(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            IMMDevice dev;
            if (Enumerator.GetDevice(id, out dev) != 0 || dev == null) return false;
            try
            {
                int state;
                dev.GetState(out state);
                return state == DEVICE_STATE_ACTIVE;
            }
            finally { Marshal.ReleaseComObject(dev); }
        }

        /// <summary>Macht das Gerät zum Standardgerät (Multimedia + System, wahlweise auch Kommunikation).</summary>
        public static void SetDefault(string id, bool alsoCommunications)
        {
            IPolicyConfig pc = (IPolicyConfig)new CPolicyConfigClient();
            try
            {
                Check(pc.SetDefaultEndpoint(id, ERole.eConsole));
                Check(pc.SetDefaultEndpoint(id, ERole.eMultimedia));
                if (alsoCommunications) Check(pc.SetDefaultEndpoint(id, ERole.eCommunications));
            }
            finally { Marshal.ReleaseComObject(pc); }
        }

        /// <summary>
        /// Lautstärke und Stummschaltung aller Programme, die gerade auf diesem Gerät Ton ausgeben oder ausgeben könnten
        /// (laufende Programme mit offener Sitzung). Die Systemklänge werden übersprungen.
        /// </summary>
        public static List<AppVolume> GetAppVolumes(string deviceId)
        {
            List<AppVolume> list = new List<AppVolume>();
            if (string.IsNullOrEmpty(deviceId)) return list;
            IMMDevice dev;
            if (Enumerator.GetDevice(deviceId, out dev) != 0 || dev == null) return list;
            object mgrObj = null;
            IAudioSessionEnumerator sessions = null;
            try
            {
                Guid iid = typeof(IAudioSessionManager2).GUID;
                if (dev.Activate(ref iid, 23 /* CLSCTX_ALL */, IntPtr.Zero, out mgrObj) != 0 || mgrObj == null) return list;
                IAudioSessionManager2 mgr = (IAudioSessionManager2)mgrObj;
                if (mgr.GetSessionEnumerator(out sessions) != 0 || sessions == null) return list;
                int count;
                sessions.GetCount(out count);
                for (int i = 0; i < count; i++)
                {
                    object ctlObj;
                    if (sessions.GetSession(i, out ctlObj) != 0 || ctlObj == null) continue;
                    try
                    {
                        IAudioSessionControl2 ctl = ctlObj as IAudioSessionControl2;
                        ISimpleAudioVolume vol = ctlObj as ISimpleAudioVolume;
                        if (ctl == null || vol == null) continue;
                        int state;
                        ctl.GetState(out state);
                        if (state == 2 /* abgelaufen */) continue;
                        if (ctl.IsSystemSoundsSession() == 0) continue;
                        uint pid;
                        ctl.GetProcessId(out pid);
                        if (pid == 0) continue;
                        AppVolume a = new AppVolume();
                        a.ProcessId = (int)pid;
                        vol.GetMasterVolume(out a.Volume);
                        bool muted;
                        vol.GetMute(out muted);
                        a.Muted = muted;
                        a.Active = state == 1;
                        list.Add(a);
                    }
                    catch { }
                    finally { Marshal.ReleaseComObject(ctlObj); }
                }
            }
            finally
            {
                if (sessions != null) Marshal.ReleaseComObject(sessions);
                if (mgrObj != null) Marshal.ReleaseComObject(mgrObj);
                Marshal.ReleaseComObject(dev);
            }
            return list;
        }

        private static void Check(int hr)
        {
            if (hr != 0) Marshal.ThrowExceptionForHR(hr);
        }

        private static AudioDevice Describe(IMMDevice dev)
        {
            string id;
            if (dev.GetId(out id) != 0 || string.IsNullOrEmpty(id)) return null;
            AudioDevice d = new AudioDevice();
            d.Id = id;
            IPropertyStore store;
            if (dev.OpenPropertyStore(STGM_READ, out store) == 0 && store != null)
            {
                try
                {
                    d.FriendlyName = ReadString(store, PKEY_Device_FriendlyName);
                    d.Description = ReadString(store, PKEY_Device_DeviceDesc);
                }
                finally { Marshal.ReleaseComObject(store); }
            }
            if (string.IsNullOrEmpty(d.FriendlyName)) d.FriendlyName = string.IsNullOrEmpty(d.Description) ? id : d.Description;
            if (string.IsNullOrEmpty(d.Description)) d.Description = d.FriendlyName;
            return d;
        }

        private static string ReadString(IPropertyStore store, PropertyKey key)
        {
            PropVariant pv = new PropVariant();
            try
            {
                if (store.GetValue(ref key, out pv) != 0) return null;
                if (pv.vt == 31 /* VT_LPWSTR */ && pv.p != IntPtr.Zero) return Marshal.PtrToStringUni(pv.p);
                return null;
            }
            finally { PropVariantClear(ref pv); }
        }

        // ---------- COM-Deklarationen ----------

        private static readonly PropertyKey PKEY_Device_FriendlyName =
            new PropertyKey(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 14);
        private static readonly PropertyKey PKEY_Device_DeviceDesc =
            new PropertyKey(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 2);

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PropVariant pvar);

        private enum EDataFlow { eRender = 0, eCapture = 1, eAll = 2 }
        private enum ERole { eConsole = 0, eMultimedia = 1, eCommunications = 2 }

        [StructLayout(LayoutKind.Sequential)]
        private struct PropertyKey
        {
            public Guid fmtid;
            public int pid;
            public PropertyKey(Guid f, int p) { fmtid = f; pid = p; }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PropVariant
        {
            public ushort vt;
            public ushort r1, r2, r3;
            public IntPtr p;
            public IntPtr p2;
        }

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorCom { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(EDataFlow dataFlow, int stateMask, out IMMDeviceCollection devices);
            [PreserveSig] int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice endpoint);
            [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
            [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
            [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out int count);
            [PreserveSig] int Item(int index, out IMMDevice device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
            [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore properties);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
            [PreserveSig] int GetState(out int state);
        }

        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            [PreserveSig] int GetCount(out int count);
            [PreserveSig] int GetAt(int index, out PropertyKey key);
            [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
            [PreserveSig] int SetValue(ref PropertyKey key, ref PropVariant value);
            [PreserveSig] int Commit();
        }

        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2
        {
            [PreserveSig] int GetAudioSessionControl(IntPtr sessionGuid, int streamFlags, out IntPtr sessionControl);
            [PreserveSig] int GetSimpleAudioVolume(IntPtr sessionGuid, int streamFlags, out IntPtr audioVolume);
            [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessionEnum);
            [PreserveSig] int RegisterSessionNotification(IntPtr notification);
            [PreserveSig] int UnregisterSessionNotification(IntPtr notification);
            [PreserveSig] int RegisterDuckNotification(IntPtr sessionId, IntPtr notification);
            [PreserveSig] int UnregisterDuckNotification(IntPtr notification);
        }

        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator
        {
            [PreserveSig] int GetCount(out int count);
            [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
        }

        [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            // IAudioSessionControl
            [PreserveSig] int GetState(out int state);
            [PreserveSig] int GetDisplayName(out IntPtr name);
            [PreserveSig] int SetDisplayName(IntPtr name, IntPtr eventContext);
            [PreserveSig] int GetIconPath(out IntPtr path);
            [PreserveSig] int SetIconPath(IntPtr path, IntPtr eventContext);
            [PreserveSig] int GetGroupingParam(out Guid groupingParam);
            [PreserveSig] int SetGroupingParam(IntPtr groupingParam, IntPtr eventContext);
            [PreserveSig] int RegisterAudioSessionNotification(IntPtr client);
            [PreserveSig] int UnregisterAudioSessionNotification(IntPtr client);
            // IAudioSessionControl2
            [PreserveSig] int GetSessionIdentifier(out IntPtr id);
            [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr id);
            [PreserveSig] int GetProcessId(out uint pid);
            /// <summary>0 (S_OK) = Systemklänge, 1 (S_FALSE) = normales Programm</summary>
            [PreserveSig] int IsSystemSoundsSession();
            [PreserveSig] int SetDuckingPreference([MarshalAs(UnmanagedType.Bool)] bool optOut);
        }

        [ComImport, Guid("87CE5498-68D6-44E5-9215-6F5A3F1F0D0F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISimpleAudioVolume
        {
            [PreserveSig] int SetMasterVolume(float level, IntPtr eventContext);
            [PreserveSig] int GetMasterVolume(out float level);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr eventContext);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }

        [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
        private class CPolicyConfigClient { }

        /// <summary>Nur SetDefaultEndpoint wird benutzt; die anderen Einträge halten die Reihenfolge der Methoden ein.</summary>
        [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPolicyConfig
        {
            [PreserveSig] int GetMixFormat(IntPtr deviceName, IntPtr format);
            [PreserveSig] int GetDeviceFormat(IntPtr deviceName, int defaultFormat, IntPtr format);
            [PreserveSig] int ResetDeviceFormat(IntPtr deviceName);
            [PreserveSig] int SetDeviceFormat(IntPtr deviceName, IntPtr endpointFormat, IntPtr mixFormat);
            [PreserveSig] int GetProcessingPeriod(IntPtr deviceName, int defaultPeriod, IntPtr period, IntPtr minPeriod);
            [PreserveSig] int SetProcessingPeriod(IntPtr deviceName, IntPtr period);
            [PreserveSig] int GetShareMode(IntPtr deviceName, IntPtr mode);
            [PreserveSig] int SetShareMode(IntPtr deviceName, IntPtr mode);
            [PreserveSig] int GetPropertyValue(IntPtr deviceName, int fxStore, IntPtr key, IntPtr value);
            [PreserveSig] int SetPropertyValue(IntPtr deviceName, int fxStore, IntPtr key, IntPtr value);
            [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, ERole role);
            [PreserveSig] int SetEndpointVisibility(IntPtr deviceName, int visible);
        }
    }
}
