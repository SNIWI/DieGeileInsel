using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace DynamicIsland
{
    // ---- Windows Core Audio: Sitzungen pro App (wie der Lautstärkemixer) ----
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr guid, int flags, out IntPtr control);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr guid, int flags, out IntPtr volume);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, out IAudioSessionControl2 session);
    }

    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        [PreserveSig] int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, ref Guid ctx);
        [PreserveSig] int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string path);
        [PreserveSig] int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, ref Guid ctx);
        [PreserveSig] int GetGroupingParam(out Guid param);
        [PreserveSig] int SetGroupingParam(ref Guid param, ref Guid ctx);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr client);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr client);
        [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetProcessId(out uint pid);
        [PreserveSig] int IsSystemSoundsSession();
        [PreserveSig] int SetDuckingPreference([MarshalAs(UnmanagedType.Bool)] bool optOut);
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimpleAudioVolume
    {
        [PreserveSig] int SetMasterVolume(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolume(out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    /// <summary>Eine App, die Ton ausgibt (alle Sitzungen desselben Programms zusammengefasst).</summary>
    public sealed class AppAudio
    {
        public string Key = "", Name = "", Exe;
        public float Volume = 1;
        public bool Muted, Active;
        internal readonly List<ISimpleAudioVolume> Vols = new List<ISimpleAudioVolume>();
    }

    /// <summary>
    /// Lautstärke pro App über die Audio-Sitzungen des Standard-Ausgabegeräts – dieselbe Schnittstelle,
    /// die der Windows-Lautstärkemixer benutzt. Ohne Adminrechte, nur lokal.
    /// </summary>
    public static class AppVolume
    {
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder sb, ref int size);

        static IMMDeviceEnumerator en;
        static readonly Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Test-Modus: erfundene Apps statt der echten (Test-Route, Bilder für die Doku).</summary>
        public static List<AppAudio> Demo;

        /// <summary>Alle Apps mit Audio-Sitzung; laufende zuerst.</summary>
        public static List<AppAudio> List()
        {
            if (Demo != null) return Demo;
            var map = new Dictionary<string, AppAudio>(StringComparer.OrdinalIgnoreCase);
            try
            {
                en ??= (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                if (en.GetDefaultAudioEndpoint(0, 1, out var dev) != 0 || dev == null) return new List<AppAudio>();
                var iid = typeof(IAudioSessionManager2).GUID;
                if (dev.Activate(ref iid, 23, IntPtr.Zero, out var o) != 0 || !(o is IAudioSessionManager2 mgr)) return new List<AppAudio>();
                if (mgr.GetSessionEnumerator(out var sessions) != 0 || sessions == null) return new List<AppAudio>();
                sessions.GetCount(out int n);
                uint self = (uint)Environment.ProcessId;
                for (int i = 0; i < n; i++)
                {
                    try
                    {
                        if (sessions.GetSession(i, out var s) != 0 || s == null) continue;
                        if (s.IsSystemSoundsSession() == 0) continue;           // Systemklänge: bleiben beim Gesamtregler
                        s.GetState(out int state);
                        if (state == 2) continue;                               // abgelaufen
                        s.GetProcessId(out uint pid);
                        if (pid == 0 || pid == self) continue;
                        string exe = ExeOf(pid);
                        s.GetDisplayName(out string dn);
                        string key = exe ?? ("pid:" + pid);
                        if (!map.TryGetValue(key, out var a))
                        {
                            a = new AppAudio { Key = key, Exe = exe, Name = NameOf(exe, dn) };
                            map[key] = a;
                        }
                        if (s is ISimpleAudioVolume v)
                        {
                            a.Vols.Add(v);
                            if (v.GetMasterVolume(out float lvl) == 0 && a.Vols.Count == 1) a.Volume = lvl;
                            if (v.GetMute(out bool m) == 0 && a.Vols.Count == 1) a.Muted = m;
                        }
                        if (state == 1) a.Active = true;
                    }
                    catch { }
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return map.Values.OrderByDescending(a => a.Active).ThenBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        public static void SetVolume(AppAudio a, float v)
        {
            a.Volume = Math.Clamp(v, 0f, 1f);
            var g = Guid.Empty;
            foreach (var s in a.Vols)
            {
                try
                {
                    s.SetMasterVolume(a.Volume, ref g);
                    if (a.Volume > 0 && a.Muted) s.SetMute(false, ref g);
                }
                catch { }
            }
            if (a.Volume > 0) a.Muted = false;
        }

        public static void ToggleMute(AppAudio a)
        {
            a.Muted = !a.Muted;
            var g = Guid.Empty;
            foreach (var s in a.Vols) { try { s.SetMute(a.Muted, ref g); } catch { } }
        }

        static string ExeOf(uint pid)
        {
            var p = OpenProcess(0x1000, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION
            if (p == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(1024);
                int size = sb.Capacity;
                return QueryFullProcessImageName(p, 0, sb, ref size) ? sb.ToString() : null;
            }
            finally { CloseHandle(p); }
        }

        /// <summary>Schöner Name: Beschreibung der EXE („Spotify“, „Google Chrome“), sonst Dateiname.</summary>
        static string NameOf(string exe, string display)
        {
            if (!string.IsNullOrWhiteSpace(display) && !display.StartsWith("@")) return display;
            if (exe == null) return "App";
            if (names.TryGetValue(exe, out var n)) return n;
            try
            {
                var fi = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe);
                n = !string.IsNullOrWhiteSpace(fi.FileDescription) ? fi.FileDescription.Trim() : null;
            }
            catch { }
            if (string.IsNullOrWhiteSpace(n)) n = System.IO.Path.GetFileNameWithoutExtension(exe);
            if (n.Length > 22) n = n.Substring(0, 21) + "…";
            names[exe] = n;
            return n;
        }
    }
}
