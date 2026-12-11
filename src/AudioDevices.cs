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
