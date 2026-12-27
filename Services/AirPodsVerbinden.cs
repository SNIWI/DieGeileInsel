using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>
    /// Gekoppelte Bluetooth-Kopfhörer verbinden – dasselbe, was der Knopf „Verbinden“ in den Windows-Einstellungen macht:
    /// Audio-Endpunkt → Gerätetopologie → IKsControl → KSPROPERTY_ONESHOT_RECONNECT (von Microsoft dokumentiert).
    /// </summary>
    public static class BluetoothAudioConnect
    {
        /// <summary>true = Windows hat den Wunsch angenommen (die Verbindung selbst dauert danach noch 1–5 s).</summary>
        public static Task<bool> ConnectAsync(string nameFilter) => Task.Run(() =>
        {
            try { return Send(nameFilter, 0); }
            catch (Exception ex) { Program.Log(ex); return false; }
        });

        /// <summary>Gibt es gekoppelte Kopfhörer mit diesem Namen, die man verbinden könnte?</summary>
        public static Task<bool> KnownAsync(string nameFilter) => Task.Run(() =>
        {
            try { bool any = false; Each(nameFilter, _ => any = true); return any; }
            catch { return false; }
        });

        static bool Send(string filter, uint property)
        {
            bool ok = false;
            Each(filter, device =>
            {
                var topo = Activate<IDeviceTopology>(device, typeof(IDeviceTopology).GUID);
                if (topo == null || topo.GetConnector(0, out var conn) != 0) return;
                if (conn.GetDeviceIdConnectedTo(out var id) != 0 || string.IsNullOrEmpty(id)) return;
                if (((IMMDeviceEnumerator)new MMDeviceEnumerator()).GetDevice(id, out var filterDevice) != 0) return;
                var ks = Activate<IKsControl>(filterDevice, typeof(IKsControl).GUID);
                if (ks == null) return;
                var p = new KsProperty { Set = BtAudio, Id = property, Flags = 1 };   // KSPROPERTY_TYPE_GET
                if (ks.KsProperty(ref p, Marshal.SizeOf<KsProperty>(), IntPtr.Zero, 0, out _) == 0) ok = true;
            });
            return ok;
        }

        /// <summary>Alle Wiedergabegeräte mit dem Filter im Namen – auch die gerade nicht verbundenen.</summary>
        static void Each(string filter, Action<IMMDevice> use)
        {
            if (string.IsNullOrWhiteSpace(filter)) return;
            var en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            if (en.EnumAudioEndpoints(0, 0x1 | 0x8 | 0x4, out var list) != 0) return;   // aktiv, nicht angesteckt, nicht vorhanden
            list.GetCount(out uint n);
            for (uint i = 0; i < n; i++)
            {
                if (list.Item(i, out var d) != 0 || d.OpenPropertyStore(0, out var store) != 0) continue;
                var key = FriendlyName;
                if (store.GetValue(ref key, out var v) != 0) continue;
                string name = v.Type == 31 ? Marshal.PtrToStringUni(v.Value) : null;
                PropVariantClear(ref v);
                if (name != null && name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) use(d);
            }
        }

        static T Activate<T>(IMMDevice d, Guid iid) where T : class => d.Activate(ref iid, 23, IntPtr.Zero, out var o) == 0 ? o as T : null;

        static readonly Guid BtAudio = new Guid("7fa06c40-b8f6-4c7e-8556-e8c33a12e54d");   // KSPROPSETID_BtAudio
        static readonly PropKey FriendlyName = new PropKey { Id = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), Pid = 14 };

        [StructLayout(LayoutKind.Sequential)] struct KsProperty { public Guid Set; public uint Id, Flags; }
        [StructLayout(LayoutKind.Sequential)] struct PropKey { public Guid Id; public uint Pid; }
        [StructLayout(LayoutKind.Sequential)] struct PropVar { public ushort Type, R1, R2, R3; public IntPtr Value, Value2; }
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVar v);

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int flow, uint mask, out IMMDeviceCollection list);
            [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
            [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out uint n);
            [PreserveSig] int Item(uint i, out IMMDevice device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, uint context, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
            [PreserveSig] int OpenPropertyStore(uint access, out IPropertyStore store);
        }

        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore
        {
            [PreserveSig] int GetCount(out uint n);
            [PreserveSig] int GetAt(uint i, out PropKey key);
            [PreserveSig] int GetValue(ref PropKey key, out PropVar value);
        }

        [ComImport, Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDeviceTopology
        {
            [PreserveSig] int GetConnectorCount(out uint n);
            [PreserveSig] int GetConnector(uint i, out IConnector c);
        }

        [ComImport, Guid("9c2c4058-23f5-41de-877a-df3af236a09e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IConnector
        {
            [PreserveSig] int GetType(out int t);
            [PreserveSig] int GetDataFlow(out int f);
            [PreserveSig] int ConnectTo(IConnector to);
            [PreserveSig] int Disconnect();
            [PreserveSig] int IsConnected(out bool on);
            [PreserveSig] int GetConnectedTo(out IConnector to);
            [PreserveSig] int GetConnectorIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string id);
            [PreserveSig] int GetDeviceIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }

        [ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IKsControl
        {
            [PreserveSig] int KsProperty(ref KsProperty p, int size, IntPtr data, int dataSize, out int returned);
            [PreserveSig] int KsMethod(IntPtr m, int size, IntPtr data, int dataSize, out int returned);
            [PreserveSig] int KsEvent(IntPtr e, int size, IntPtr data, int dataSize, out int returned);
        }
    }
}
