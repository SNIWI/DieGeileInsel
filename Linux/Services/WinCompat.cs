using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace DynamicIsland
{
    // =====================================================================
    //  Linux-Gegenstücke zu den Windows-Diensten (gleiche Namen und Schnittstellen),
    //  damit die übertragene Oberfläche unverändert darauf aufsetzen kann.
    // =====================================================================

    /// <summary>Bildschirme, Maus, Tastatur, Sperren – Gegenstück zu Native.cs (X11 bzw. XWayland, Desktop-Werkzeuge).</summary>
    public static class Native
    {
        public struct RECT { public int Left, Top, Right, Bottom; }
        public struct POINT { public int X, Y; }
        public struct SYSTEM_POWER_STATUS { public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag; public int BatteryLifeTime, BatteryFullLifeTime; }

        public sealed class Monitor { public string Name; public RECT Bounds; public bool Primary; public double Scaling = 1; }

        /// <summary>Liefert die Bildschirme (wird vom Insel-Fenster gesetzt).</summary>
        public static Func<IReadOnlyList<Screen>> ScreenSource;

        public static List<Monitor> Monitors()
        {
            var list = new List<Monitor>();
            try
            {
                var all = ScreenSource?.Invoke();
                if (all == null) return list;
                int i = 0;
                foreach (var s in all)
                {
                    i++;
                    list.Add(new Monitor
                    {
                        Name = string.IsNullOrEmpty(s.DisplayName) ? "Bildschirm " + i : s.DisplayName,
                        Bounds = new RECT { Left = s.Bounds.X, Top = s.Bounds.Y, Right = s.Bounds.Right, Bottom = s.Bounds.Bottom },
                        Primary = s.IsPrimary,
                        Scaling = s.Scaling,
                    });
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return list;
        }

        public static Monitor PrimaryMonitor() => Monitors().FirstOrDefault(m => m.Primary) ?? Monitors().FirstOrDefault()
                                                  ?? new Monitor { Name = "", Bounds = new RECT { Right = 1920, Bottom = 1080 }, Primary = true };

        public static Monitor MonitorAt(int x, int y) =>
            Monitors().FirstOrDefault(m => x >= m.Bounds.Left && x < m.Bounds.Right && y >= m.Bounds.Top && y < m.Bounds.Bottom);

        public static uint SystemDpi => 96;

        // ---- X11: Mauszeiger, Tasten, Feststelltaste ----
        [DllImport("libX11.so.6")] static extern IntPtr XOpenDisplay(IntPtr name);
        [DllImport("libX11.so.6")] static extern IntPtr XDefaultRootWindow(IntPtr d);
        [DllImport("libX11.so.6")] static extern bool XQueryPointer(IntPtr d, IntPtr w, out IntPtr root, out IntPtr child, out int rx, out int ry, out int wx, out int wy, out uint mask);
        [DllImport("libX11.so.6")] static extern int XkbGetIndicatorState(IntPtr d, uint deviceSpec, out uint state);
        static IntPtr display;
        static bool x11Failed;

        static IntPtr Display()
        {
            if (display != IntPtr.Zero || x11Failed) return display;
            try { display = XOpenDisplay(IntPtr.Zero); } catch { display = IntPtr.Zero; }
            if (display == IntPtr.Zero) x11Failed = true;
            return display;
        }

        [DllImport("user32.dll", EntryPoint = "GetCursorPos")] static extern bool Win32CursorPos(out POINT p);

        /// <summary>Ersatz ohne X11: unter Windows (nur zum Testen) die echte Position, sonst die letzte über einem eigenen Fenster.</summary>
        static bool FallbackCursor(out POINT p)
        {
            if (OperatingSystem.IsWindows()) { try { return Win32CursorPos(out p); } catch { } }
            p = Wpf.PointerInside ? new POINT { X = Wpf.PointerScreen.X, Y = Wpf.PointerScreen.Y } : new POINT { X = -100000, Y = -100000 };
            return true;
        }

        /// <summary>Mausposition in Bildschirm-Pixeln (X11/XWayland).</summary>
        public static bool GetCursorPos(out POINT p)
        {
            p = default;
            var d = Display();
            if (d == IntPtr.Zero) return FallbackCursor(out p);
            try
            {
                if (!XQueryPointer(d, XDefaultRootWindow(d), out _, out _, out int x, out int y, out _, out _, out _)) return false;
                p = new POINT { X = x, Y = y };
                return true;
            }
            catch { return false; }
        }

        /// <summary>Lässt sich der Maustasten-Zustand global abfragen? (X11/XWayland, unter Windows zum Testen; reines Wayland: nein)</summary>
        public static bool ButtonsKnown => Display() != IntPtr.Zero || OperatingSystem.IsWindows();

        [DllImport("user32.dll", EntryPoint = "GetAsyncKeyState")] static extern short Win32KeyState(int vk);
        /// <summary>Maustasten: 1 = links, 2 = rechts (wie GetAsyncKeyState 0x01/0x02).</summary>
        public static bool ButtonDown(int vk)
        {
            var d = Display();
            if (d == IntPtr.Zero) { try { return OperatingSystem.IsWindows() && (Win32KeyState(vk) & 0x8000) != 0; } catch { return false; } }
            try
            {
                if (!XQueryPointer(d, XDefaultRootWindow(d), out _, out _, out _, out _, out _, out _, out uint mask)) return false;
                return vk == 1 ? (mask & (1 << 8)) != 0 : vk == 2 ? (mask & (1 << 10)) != 0 : false;
            }
            catch { return false; }
        }

        public static bool CapsLock
        {
            get
            {
                var d = Display();
                if (d == IntPtr.Zero) return false;
                try { return XkbGetIndicatorState(d, 0x100, out uint st) == 0 && (st & 1) != 0; } catch { return false; }
            }
        }

        public static string DownloadsFolder() => LinuxPaths.Downloads();

        public static bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s)
        {
            s = new SYSTEM_POWER_STATUS { ACLineStatus = 1, BatteryFlag = 128, BatteryLifePercent = 255 };
            try
            {
                var dir = "/sys/class/power_supply";
                if (!Directory.Exists(dir)) return true;
                int sum = 0, n = 0; bool charging = false, ac = false, any = false;
                foreach (var d in Directory.GetDirectories(dir))
                {
                    string type = Read(Path.Combine(d, "type"));
                    if (type == "Mains" && Read(Path.Combine(d, "online")) == "1") ac = true;
                    if (type != "Battery" || Path.GetFileName(d).StartsWith("hid")) continue;
                    if (Read(Path.Combine(d, "scope")) == "Device") continue;
                    if (int.TryParse(Read(Path.Combine(d, "capacity")), out int c)) { sum += c; n++; any = true; }
                    string st = Read(Path.Combine(d, "status"));
                    if (st == "Charging" || st == "Full") charging = true;
                }
                if (!any) { s.ACLineStatus = 1; s.BatteryFlag = 128; return true; }
                s.BatteryLifePercent = (byte)Math.Clamp(sum / Math.Max(1, n), 0, 100);
                s.ACLineStatus = (byte)(ac || charging ? 1 : 0);
                s.BatteryFlag = (byte)(charging ? 8 : 0);
            }
            catch { }
            return true;
        }

        static string Read(string f) { try { return File.Exists(f) ? File.ReadAllText(f).Trim() : ""; } catch { return ""; } }

        /// <summary>Bildschirm sperren (loginctl, sonst xdg-screensaver).</summary>
        public static bool Lock()
        {
            try
            {
                var p = Process.Start(new ProcessStartInfo("loginctl", "lock-session") { UseShellExecute = false, CreateNoWindow = true });
                p?.WaitForExit(3000);
                if (p != null && p.ExitCode == 0) return true;
            }
            catch { }
            try { Process.Start(new ProcessStartInfo("xdg-screensaver", "lock") { UseShellExecute = false }); return true; } catch { return false; }
        }

        public static bool LockDisabledByPolicy => false;

        public static void Beep() => _ = Proc.RunAsync("canberra-gtk-play", "-i", "complete");

        /// <summary>Vollbild im Vordergrund (X11: _NET_ACTIVE_WINDOW mit _NET_WM_STATE_FULLSCREEN, über xprop).</summary>
        public static bool IsForegroundFullscreen(IntPtr self)
        {
            try
            {
                if (fsTask == null || fsTask.IsCompleted)
                {
                    if (fsTask?.IsCompleted == true) fsLast = fsTask.Result;
                    fsTask = Task.Run(async () =>
                    {
                        var (ok, a) = await Proc.RunAsync("xprop", "-root", "_NET_ACTIVE_WINDOW");
                        if (!ok || a == null) return false;
                        var id = a.Split(' ').LastOrDefault()?.Trim();
                        if (string.IsNullOrEmpty(id) || id == "0x0") return false;
                        var (ok2, st) = await Proc.RunAsync("xprop", "-id", id, "_NET_WM_STATE");
                        return ok2 && st != null && st.Contains("_NET_WM_STATE_FULLSCREEN");
                    });
                }
            }
            catch { }
            return fsLast;
        }
        static Task<bool> fsTask;
        static bool fsLast;

        public static void KeepTopmost(IntPtr h) { }
        public static void MakeToolWindow(IntPtr h) { }
        public static void UseDarkTitleBar(IntPtr h) { }
        public static void AddClipboardFormatListener(IntPtr h) { }
        public static void RemoveClipboardFormatListener(IntPtr h) { }
        // ---- Globale Tastenkürzel (X11: XGrabKey auf dem Wurzelfenster, eigene Verbindung und eigener Thread) ----
        [DllImport("libX11.so.6")] static extern int XGrabKey(IntPtr d, int keycode, uint modifiers, IntPtr win, bool ownerEvents, int pointerMode, int keyboardMode);
        [DllImport("libX11.so.6")] static extern int XUngrabKey(IntPtr d, int keycode, uint modifiers, IntPtr win);
        [DllImport("libX11.so.6")] static extern int XKeysymToKeycode(IntPtr d, IntPtr keysym);
        [DllImport("libX11.so.6")] static extern int XNextEvent(IntPtr d, byte[] ev);
        [DllImport("libX11.so.6")] static extern int XFlush(IntPtr d);

        /// <summary>Wird bei einem registrierten Kürzel mit dessen Nummer aufgerufen (wie WM_HOTKEY).</summary>
        public static Action<int> HotkeyPressed;
        static IntPtr hkDisplay;
        static readonly Dictionary<(int code, uint mods), int> hotkeys = new();
        static System.Threading.Thread hkThread;

        static uint XMods(uint m) => ((m & 1) != 0 ? 8u : 0) | ((m & 2) != 0 ? 4u : 0) | ((m & 4) != 0 ? 1u : 0) | ((m & 8) != 0 ? 64u : 0);
        static readonly uint[] LockVariants = { 0, 2, 16, 18 };   // ohne / Feststelltaste / NumLock / beides

        public static bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk)
        {
            try
            {
                if (hkDisplay == IntPtr.Zero)
                {
                    hkDisplay = XOpenDisplay(IntPtr.Zero);
                    if (hkDisplay == IntPtr.Zero) return false;
                }
                long keysym = vk >= 'A' && vk <= 'Z' ? vk + 32 : vk;   // Buchstaben: klein; Leertaste 0x20 = XK_space
                int code = XKeysymToKeycode(hkDisplay, new IntPtr(keysym));
                if (code == 0) return false;
                uint xm = XMods(mods & 0xF);
                var root = XDefaultRootWindow(hkDisplay);
                foreach (var l in LockVariants) XGrabKey(hkDisplay, code, xm | l, root, false, 1, 1);
                XFlush(hkDisplay);
                hotkeys[(code, xm)] = id;
                if (hkThread == null)
                {
                    hkThread = new System.Threading.Thread(HotkeyLoop) { IsBackground = true, Name = "Tastenkürzel" };
                    hkThread.Start();
                }
                return true;
            }
            catch { return false; }
        }

        public static bool UnregisterHotKey(IntPtr h, int id)
        {
            try
            {
                foreach (var kv in hotkeys.Where(k => k.Value == id).ToList())
                {
                    foreach (var l in LockVariants) XUngrabKey(hkDisplay, kv.Key.code, kv.Key.mods | l, XDefaultRootWindow(hkDisplay));
                    hotkeys.Remove(kv.Key);
                }
                if (hkDisplay != IntPtr.Zero) XFlush(hkDisplay);
            }
            catch { }
            return true;
        }

        static void HotkeyLoop()
        {
            var ev = new byte[192];
            while (true)
            {
                try
                {
                    XNextEvent(hkDisplay, ev);
                    if (BitConverter.ToInt32(ev, 0) != 2) continue;           // KeyPress
                    uint state = BitConverter.ToUInt32(ev, 80) & (1 | 4 | 8 | 64);
                    int code = BitConverter.ToInt32(ev, 84);
                    if (hotkeys.TryGetValue((code, state), out int id))
                        Dispatcher.UIThread.Post(() => HotkeyPressed?.Invoke(id));
                }
                catch { System.Threading.Thread.Sleep(500); }
            }
        }
        public static void Focus(IntPtr h) => WindowList.Activate(h);

        /// <summary>Symbol einer Datei (Linux: Symbol des Typs aus dem Icon-Thema, falls vorhanden).</summary>
        public static IImage FileIcon(string path)
        {
            try
            {
                string name = Directory.Exists(path) ? "folder" : MimeIcon(path);
                var f = NotificationService.Icons.Find(name) ?? NotificationService.Icons.Find("text-x-generic");
                if (f == null) return null;
                using var fs = File.OpenRead(f);
                return Bitmap.DecodeToWidth(fs, 64);
            }
            catch { return null; }
        }

        static string MimeIcon(string path)
        {
            string ext = Path.GetExtension(path ?? "").ToLowerInvariant();
            return ext switch
            {
                ".pdf" => "application-pdf",
                ".zip" or ".tar" or ".gz" or ".7z" or ".rar" or ".xz" => "package-x-generic",
                ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".svg" => "image-x-generic",
                ".mp3" or ".flac" or ".ogg" or ".wav" or ".m4a" => "audio-x-generic",
                ".mp4" or ".mkv" or ".webm" or ".mov" => "video-x-generic",
                ".deb" or ".rpm" or ".appimage" => "application-x-executable",
                _ => "text-x-generic",
            };
        }

        // ---- Sprachmemo: Gegenstück zur MCI-Aufnahme (pw-record, sonst parecord/arecord) ----
        static readonly Dictionary<string, (Process proc, string tmp)> recorders = new();

        /// <summary>Kleiner Ersatz für mciSendString (nur open/set/record/stop/save/close für Sprachmemos).</summary>
        public static int Mci(string cmd)
        {
            try
            {
                var parts = cmd.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) return -1;
                string verb = parts[0];
                string alias = verb == "open" ? parts.Last() : parts.Length > 1 ? parts[1] : "";
                switch (verb)
                {
                    case "open":
                        recorders[alias] = (null, Path.Combine(Path.GetTempPath(), "insel-memo-" + Guid.NewGuid().ToString("N") + ".wav"));
                        return 0;
                    case "set": return 0;
                    case "record":
                    {
                        if (!recorders.TryGetValue(alias, out var r)) return -1;
                        Process p = null;
                        foreach (var (exe, args) in new[] {
                            ("pw-record", new[] { "--channels", "1", "--rate", "44100", r.tmp }),
                            ("parecord", new[] { "--channels=1", "--rate=44100", "--file-format=wav", r.tmp }),
                            ("arecord", new[] { "-q", "-f", "S16_LE", "-c", "1", "-r", "44100", r.tmp }) })
                        {
                            if (!Proc.Exists(exe)) continue;
                            var psi = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
                            foreach (var a in args) psi.ArgumentList.Add(a);
                            p = Process.Start(psi);
                            if (p != null) break;
                        }
                        if (p == null) return -1;
                        recorders[alias] = (p, r.tmp);
                        return 0;
                    }
                    case "stop":
                    {
                        if (recorders.TryGetValue(alias, out var r) && r.proc != null && !r.proc.HasExited)
                        {
                            try { kill(r.proc.Id, 2); r.proc.WaitForExit(2000); } catch { }
                            try { if (!r.proc.HasExited) r.proc.Kill(); } catch { }
                        }
                        return 0;
                    }
                    case "save":
                    {
                        if (!recorders.TryGetValue(alias, out var r) || !File.Exists(r.tmp)) return -1;
                        string target = cmd.Substring(cmd.IndexOf('"') + 1).TrimEnd('"');
                        Directory.CreateDirectory(Path.GetDirectoryName(target));
                        File.Copy(r.tmp, target, true);
                        return 0;
                    }
                    case "close":
                    {
                        if (recorders.TryGetValue(alias, out var r))
                        {
                            try { if (r.proc != null && !r.proc.HasExited) r.proc.Kill(); } catch { }
                            try { if (File.Exists(r.tmp)) File.Delete(r.tmp); } catch { }
                            recorders.Remove(alias);
                        }
                        return 0;
                    }
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return -1;
        }

        [DllImport("libc", SetLastError = true)] static extern int kill(int pid, int sig);
    }

    // =====================================================================
    //  Ton: Lautstärke, Mikrofon, Ausgabegeräte (PipeWire/PulseAudio über pactl)
    // =====================================================================
    public sealed class AudioDevice
    {
        public string Id, Name;
        public bool IsDefault;
        public override string ToString() => Name;
    }

    public sealed class AudioService
    {
        public float? Volume, MicVolume;
        public bool? Muted;
        public bool? MicMuted;
        public string OutputName = "", InputName = "";
        public float Peak, MicPeak;

        List<AudioDevice> outputs = new(), inputs = new();
        bool busy;
        DateTime lastPoll = DateTime.MinValue;
        Process sub;
        DateTime subFailed = DateTime.MinValue;

        public AudioService() { _ = RefreshAsync(); }

        public List<AudioDevice> OutputDevices() => outputs.ToList();
        public List<AudioDevice> InputDevices() => inputs.ToList();

        public bool SetDefault(string id)
        {
            bool isInput = inputs.Any(d => d.Id == id);
            _ = Proc.RunAsync("pactl", isInput ? "set-default-source" : "set-default-sink", id).ContinueWith(_ => RefreshAsync());
            foreach (var d in isInput ? inputs : outputs) d.IsDefault = d.Id == id;
            return true;
        }

        /// <summary>Wird oft aufgerufen: liefert sofort die letzten Werte, frischt im Hintergrund auf.</summary>
        public void Poll()
        {
            EnsureSubscribe();
            bool live = sub != null && !sub.HasExited;
            if ((DateTime.Now - lastPoll).TotalSeconds > (live ? 10 : 1)) _ = RefreshAsync();
        }

        void EnsureSubscribe()
        {
            if ((sub != null && !sub.HasExited) || (DateTime.Now - subFailed).TotalSeconds < 60) return;
            sub = Proc.Watch("pactl", line =>
            {
                if (line.Contains("sink") || line.Contains("source") || line.Contains("server"))
                    Dispatcher.UIThread.Post(() => { _ = RefreshAsync(); });
            }, () => subFailed = DateTime.Now, "subscribe");
            if (sub == null) subFailed = DateTime.Now;
        }

        async Task RefreshAsync()
        {
            if (busy) return;
            busy = true;
            lastPoll = DateTime.Now;
            try
            {
                var (ok, info) = await Proc.RunAsync("pactl", "--format=json", "info");
                string defSink = null, defSource = null;
                if (ok && info != null)
                {
                    try { var j = JsonNode.Parse(info); defSink = j?["default_sink_name"]?.ToString(); defSource = j?["default_source_name"]?.ToString(); } catch { }
                }
                outputs = await ListAsync("sinks", defSink);
                inputs = (await ListAsync("sources", defSource)).Where(d => !d.Id.EndsWith(".monitor")).ToList();
                var o = outputs.FirstOrDefault(d => d.IsDefault); var i = inputs.FirstOrDefault(d => d.IsDefault);
                OutputName = o?.Name ?? ""; InputName = i?.Name ?? "";
                if (lastJson.TryGetValue("sinks:" + defSink, out var sv)) { Volume = sv.vol; Muted = sv.mute; }
                if (lastJson.TryGetValue("sources:" + defSource, out var mv)) { MicVolume = mv.vol; MicMuted = mv.mute; }
            }
            catch (Exception ex) { Program.Log(ex); }
            finally { busy = false; }
        }

        readonly Dictionary<string, (float vol, bool mute)> lastJson = new();

        async Task<List<AudioDevice>> ListAsync(string kind, string def)
        {
            var list = new List<AudioDevice>();
            var (ok, json) = await Proc.RunAsync("pactl", "--format=json", "list", kind);
            if (!ok || string.IsNullOrWhiteSpace(json)) return list;
            try
            {
                foreach (var d in JsonNode.Parse(json) as JsonArray ?? new JsonArray())
                {
                    string name = d?["name"]?.ToString() ?? "";
                    string desc = d?["description"]?.ToString() ?? name;
                    bool mute = d?["mute"]?.GetValue<bool>() ?? false;
                    float vol = 0;
                    if (d?["volume"] is JsonObject vo)
                    {
                        var first = vo.Select(kv => kv.Value?["value_percent"]?.ToString()).FirstOrDefault(v => v != null);
                        if (first != null && float.TryParse(first.TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out var pct)) vol = pct / 100f;
                    }
                    lastJson[kind + ":" + name] = (Math.Clamp(vol, 0, 1.5f), mute);
                    list.Add(new AudioDevice { Id = name, Name = desc, IsDefault = name == def });
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return list;
        }

        public void SetVolume(float v)
        {
            v = Math.Clamp(v, 0, 1);
            Volume = v;
            _ = Proc.RunAsync("pactl", "set-sink-volume", "@DEFAULT_SINK@", ((int)Math.Round(v * 100)).ToString(CultureInfo.InvariantCulture) + "%");
        }

        public void SetMicVolume(float v)
        {
            v = Math.Clamp(v, 0, 1);
            MicVolume = v;
            _ = Proc.RunAsync("pactl", "set-source-volume", "@DEFAULT_SOURCE@", ((int)Math.Round(v * 100)).ToString(CultureInfo.InvariantCulture) + "%");
        }

        public void ToggleMicMute()
        {
            MicMuted = !(MicMuted ?? false);
            _ = Proc.RunAsync("pactl", "set-source-mute", "@DEFAULT_SOURCE@", "toggle");
        }

        public void ToggleMute()
        {
            Muted = !(Muted ?? false);
            _ = Proc.RunAsync("pactl", "set-sink-mute", "@DEFAULT_SINK@", "toggle");
        }
    }

    // =====================================================================
    //  System: CPU, RAM; Kamera/Mikrofon in Benutzung
    // =====================================================================
    public sealed class SysStats
    {
        public double Cpu, Ram, RamUsedGb, RamTotalGb;
        long lastIdle, lastTotal;

        public void Sample()
        {
            try
            {
                var f = File.ReadLines("/proc/stat").First().Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(long.Parse).ToArray();
                long idle = f[3] + (f.Length > 4 ? f[4] : 0), total = f.Sum();
                if (lastTotal > 0 && total > lastTotal) Cpu = 1 - (double)(idle - lastIdle) / (total - lastTotal);
                lastIdle = idle; lastTotal = total;
                long memTotal = 0, avail = 0;
                foreach (var l in File.ReadLines("/proc/meminfo"))
                {
                    if (l.StartsWith("MemTotal:")) memTotal = long.Parse(l.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]);
                    else if (l.StartsWith("MemAvailable:")) avail = long.Parse(l.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]);
                }
                if (memTotal > 0)
                {
                    RamTotalGb = memTotal / 1048576.0;
                    RamUsedGb = (memTotal - avail) / 1048576.0;
                    Ram = (double)(memTotal - avail) / memTotal;
                }
            }
            catch { }
        }
    }

    /// <summary>Welche Apps gerade Kamera bzw. Mikrofon benutzen (PipeWire/PulseAudio, /dev/video*).</summary>
    public static class Privacy
    {
        static List<string> micCache = new(), camCache = new();
        static DateTime micAt, camAt;
        static bool micBusy, camBusy;

        public static List<string> AppsUsing(string capability)
        {
            if (capability == "microphone")
            {
                if ((DateTime.Now - micAt).TotalSeconds > 2 && !micBusy) { micBusy = true; _ = Task.Run(ReadMic); }
                return micCache;
            }
            if ((DateTime.Now - camAt).TotalSeconds > 3 && !camBusy) { camBusy = true; _ = Task.Run(ReadCam); }
            return camCache;
        }

        static async Task ReadMic()
        {
            try
            {
                var (ok, json) = await Proc.RunAsync("pactl", "--format=json", "list", "source-outputs");
                var list = new List<string>();
                if (ok && !string.IsNullOrWhiteSpace(json))
                    foreach (var so in JsonNode.Parse(json) as JsonArray ?? new JsonArray())
                    {
                        var props = so?["properties"];
                        string app = props?["application.name"]?.ToString() ?? props?["application.process.binary"]?.ToString();
                        string media = props?["media.class"]?.ToString() ?? "";
                        if (string.IsNullOrEmpty(app) || app.Contains("insel", StringComparison.OrdinalIgnoreCase)) continue;
                        if (props?["stream.monitor"]?.ToString() == "true") continue;
                        if (!list.Contains(app)) list.Add(app);
                    }
                micCache = list;
            }
            catch { }
            finally { micAt = DateTime.Now; micBusy = false; }
        }

        static void ReadCam()
        {
            var list = new List<string>();
            try
            {
                foreach (var pd in Directory.GetDirectories("/proc").Where(d => char.IsDigit(Path.GetFileName(d)[0])))
                {
                    try
                    {
                        foreach (var fd in Directory.GetFiles(Path.Combine(pd, "fd")))
                        {
                            var t = new FileInfo(fd).LinkTarget;
                            if (t != null && t.StartsWith("/dev/video"))
                            {
                                string comm = File.ReadAllText(Path.Combine(pd, "comm")).Trim();
                                if (!list.Contains(comm)) list.Add(comm);
                                break;
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }
            camCache = list;
            camAt = DateTime.Now; camBusy = false;
        }
    }

    // =====================================================================
    //  Bluetooth-Geräte (BlueZ): gleiches Verhalten wie BtScanner unter Windows
    // =====================================================================
    public sealed class BtDev
    {
        public string Name;
        public Guid? Container;
        public string Address, Path, Icon;
        public int? Battery;
        public bool IsAudio;
        public DateTime Since;
        internal int Seen, Missed;
        internal bool Announced;
    }

    public sealed class BtScanner
    {
        const int SeenToConnect = 2, MissedToDrop = 4;
        readonly Dictionary<string, BtDev> devs = new(StringComparer.OrdinalIgnoreCase);
        bool busy, first = true;
        int fails;
        public event Action Changed;

        public List<BtDev> Connected => devs.Values.Where(d => d.Announced).OrderByDescending(d => d.Since).ToList();

        public BtDev Headphones(Func<string, bool> skip = null) =>
            devs.Values.Where(d => d.Announced && d.IsAudio && (skip == null || !skip(d.Name))).OrderByDescending(d => d.Since).FirstOrDefault();

        static readonly string[] AudioHints = { "pod", "bud", "head", "ear", "wh-", "wf-", "jbl", "bose", "beats", "sony", "kopfh", "headset", "speaker", "lautspr", "soundcore", "jabra", "sennheiser", "marshall" };
        static bool LooksAudio(string n) { n = (n ?? "").ToLowerInvariant(); return AudioHints.Any(h => n.Contains(h)); }

        public async Task PollAsync(Action<string, int?> connected, Action<string> disconnected)
        {
            if (busy || fails >= 6) return;
            busy = true;
            bool changed = false;
            try
            {
                var res = await Bus.CallAsync(true, "org.bluez", "/", "org.freedesktop.DBus.ObjectManager", "GetManagedObjects");
                var objs = (res as JsonArray)?.FirstOrDefault() as JsonObject;
                if (objs == null) { fails++; return; }
                fails = 0;
                var now = new Dictionary<string, (string path, string addr, string icon, int? bat)>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in objs)
                {
                    var ifs = kv.Value as JsonObject;
                    if (ifs?["org.bluez.Device1"] is not JsonObject dev) continue;
                    if (!Bus.Bool(dev["Connected"])) continue;
                    string name = Bus.Str(dev["Alias"]); if (string.IsNullOrWhiteSpace(name)) name = Bus.Str(dev["Name"]);
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    int? bat = ifs["org.bluez.Battery1"] is JsonObject b ? (int?)Bus.Long(b["Percentage"]) : null;
                    now[name] = (kv.Key, Bus.Str(dev["Address"]), Bus.Str(dev["Icon"]), bat);
                }
                foreach (var kv in now)
                {
                    if (!devs.TryGetValue(kv.Key, out var dev)) devs[kv.Key] = dev = new BtDev { Name = kv.Key };
                    dev.Seen++; dev.Missed = 0;
                    dev.Path = kv.Value.path; dev.Address = kv.Value.addr; dev.Icon = kv.Value.icon;
                    dev.IsAudio = (dev.Icon ?? "").StartsWith("audio") || LooksAudio(kv.Key);
                    if (kv.Value.bat != dev.Battery) { dev.Battery = kv.Value.bat; changed = true; }
                    if (!dev.Announced && (first || dev.Seen >= SeenToConnect))
                    {
                        dev.Announced = true;
                        dev.Since = DateTime.Now;
                        if (!first) connected?.Invoke(dev.Name, dev.Battery);
                        changed = true;
                    }
                }
                foreach (var dev in devs.Values.ToList())
                {
                    if (now.ContainsKey(dev.Name)) continue;
                    dev.Seen = 0; dev.Missed++;
                    if (!dev.Announced) { devs.Remove(dev.Name); continue; }
                    if (dev.Missed < MissedToDrop) continue;
                    devs.Remove(dev.Name);
                    if ((DateTime.Now - dev.Since).TotalSeconds >= 60) disconnected?.Invoke(dev.Name);
                    changed = true;
                }
                first = false;
            }
            catch (Exception ex) { Program.Log(ex); }
            finally { busy = false; }
            if (changed) Changed?.Invoke();
        }

        /// <summary>Bluetooth an/aus (BlueZ Adapter1.Powered).</summary>
        public static async Task<bool?> PoweredAsync()
        {
            var a = await AdapterAsync();
            if (a == null) return null;
            var (ok, o) = await Proc.RunAsync("busctl", "--system", "get-property", "org.bluez", a, "org.bluez.Adapter1", "Powered");
            return ok && o != null ? o.Trim().EndsWith("true") : null;
        }

        public static async Task SetPoweredAsync(bool on)
        {
            var a = await AdapterAsync();
            if (a != null) await Proc.RunAsync("busctl", "--system", "set-property", "org.bluez", a, "org.bluez.Adapter1", "Powered", "b", on ? "true" : "false");
        }

        static async Task<string> AdapterAsync()
        {
            var res = await Bus.CallAsync(true, "org.bluez", "/", "org.freedesktop.DBus.ObjectManager", "GetManagedObjects");
            var objs = (res as JsonArray)?.FirstOrDefault() as JsonObject;
            return objs?.FirstOrDefault(kv => (kv.Value as JsonObject)?["org.bluez.Adapter1"] != null).Key;
        }
    }

    // =====================================================================
    //  Mitteilungen anderer Programme (freedesktop Notifications) – wie NotificationMirror
    // =====================================================================
    public sealed class NotificationMirror
    {
        readonly NotificationService svc = new NotificationService();
        bool started;
        public bool WantsRetry => false;
        public string Status { get; private set; } = "aus";
        public bool Active => svc.Running;
        /// <summary>App, Titel, Text, Symbol (Pfad).</summary>
        public event Action<string, string, string, string> Received;

        public NotificationMirror()
        {
            svc.Received += n => Dispatcher.UIThread.Post(() => Received?.Invoke(n.App, n.Title, n.Body, n.IconPath));
        }

        public Task<bool> InitAsync()
        {
            if (!started) { svc.Start(); started = true; }
            Status = svc.Running ? "an" : "nicht verfügbar (busctl fehlt?)";
            return Task.FromResult(svc.Running);
        }

        public void Disable() { svc.Stop(); started = false; Status = "aus"; }
        public Task PollAsync() { if (started && !svc.Running) svc.Start(); return Task.CompletedTask; }
    }

    /// <summary>App-Symbole für Mitteilungen (aus dem Icon-Thema statt aus Windows).</summary>
    public static class AppIcons
    {
        static readonly Dictionary<string, IImage> cache = new(StringComparer.OrdinalIgnoreCase);

        public static IImage Get(string iconOrApp, string app)
        {
            string key = iconOrApp ?? app ?? "";
            if (key.Length == 0) return null;
            if (cache.TryGetValue(key, out var img)) return img;
            try
            {
                var f = NotificationService.Icons.Find(iconOrApp) ?? NotificationService.Icons.Find(app);
                if (f != null) { using var fs = File.OpenRead(f); img = Bitmap.DecodeToWidth(fs, 64); }
            }
            catch { }
            cache[key] = img;
            return img;
        }

        public static Control Element(IImage img, double size) => img == null ? null : new Border
        {
            Width = size, Height = size, CornerRadius = new CornerRadius(size * 0.22), ClipToBounds = true,
            Child = new Image { Source = img, Width = size, Height = size, Stretch = Stretch.UniformToFill },
        };
    }

    public static class AppActivator
    {
        /// <summary>App nach vorn holen bzw. starten (gtk-launch, sonst xdg-open).</summary>
        public static bool Activate(string appName, string desktopEntry)
        {
            try
            {
                var win = WindowList.Open(IntPtr.Zero, 50).FirstOrDefault(w => (w.Title ?? "").IndexOf(appName ?? "\u0001", StringComparison.OrdinalIgnoreCase) >= 0
                                                                               || (w.Class ?? "").IndexOf(appName ?? "\u0001", StringComparison.OrdinalIgnoreCase) >= 0);
                if (win != null) { WindowList.Activate(win.Handle); return true; }
                string id = !string.IsNullOrEmpty(desktopEntry) ? desktopEntry : (appName ?? "").ToLowerInvariant().Replace(' ', '-');
                if (Proc.Exists("gtk-launch")) { _ = Proc.RunAsync("gtk-launch", id); return true; }
            }
            catch { }
            return false;
        }

        /// <summary>Fenster der App (X11 über wmctrl); IntPtr.Zero = nicht gefunden.</summary>
        public static IntPtr FindWindow(string appName, string aumid)
        {
            if (string.IsNullOrEmpty(appName)) return IntPtr.Zero;
            var w = WindowList.Open(IntPtr.Zero, 50).FirstOrDefault(x => (x.Title ?? "").IndexOf(appName, StringComparison.OrdinalIgnoreCase) >= 0
                                                                     || (x.Class ?? "").IndexOf(appName, StringComparison.OrdinalIgnoreCase) >= 0);
            return w?.Handle ?? IntPtr.Zero;
        }
    }

    // =====================================================================
    //  Fenster, Tasten, Zwischenablage, Helligkeit, Controller (Gegenstück zu SystemTools.cs)
    // =====================================================================
    public sealed class WindowInfo
    {
        public IntPtr Handle;
        public string Title = "", ExePath, Class;
    }

    /// <summary>Offene Fenster (X11 über wmctrl, falls installiert).</summary>
    public static class WindowList
    {
        public static List<WindowInfo> Open(IntPtr self, int max = 12)
        {
            var list = new List<WindowInfo>();
            try
            {
                var psi = new ProcessStartInfo("wmctrl", "-lpx") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
                using var p = Process.Start(psi);
                if (p == null) return list;
                string all = p.StandardOutput.ReadToEnd();
                p.WaitForExit(1500);
                foreach (var l in all.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = l.Split(' ', 6, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 6) continue;
                    if (parts[1] == "-1") continue;   // Leisten, Desktop
                    string title = parts[5].Contains(' ') ? parts[5].Substring(parts[5].IndexOf(' ') + 1) : parts[5];
                    if (string.IsNullOrWhiteSpace(title) || title.Contains("Die Geile Insel")) continue;
                    long id = Convert.ToInt64(parts[0], 16);
                    string exe = null;
                    if (int.TryParse(parts[2], out int pid) && pid > 0) { try { exe = new FileInfo("/proc/" + pid + "/exe").LinkTarget; } catch { } }
                    list.Add(new WindowInfo { Handle = new IntPtr(id), Title = title, ExePath = exe, Class = parts[3] });
                    if (list.Count >= max) break;
                }
            }
            catch { }
            return list;
        }

        public static void Activate(IntPtr h)
        {
            if (h == IntPtr.Zero) return;
            _ = Proc.RunAsync("wmctrl", "-i", "-a", "0x" + h.ToInt64().ToString("x8"));
        }

        /// <summary>Taste drücken (xdotool, falls installiert). vk = Windows-Tastencode.</summary>
        public static void Key(byte vk, bool ctrl = false)
        {
            string k = vk switch { 0x0D => "Return", 0x09 => "Tab", 0x1B => "Escape", 0x56 => "v", 0x43 => "c", 0x41 => "a", _ => ((char)vk).ToString().ToLowerInvariant() };
            _ = Proc.RunAsync("xdotool", "key", "--clearmodifiers", (ctrl ? "ctrl+" : "") + k);
        }

        public static void WinKey(byte vk) => _ = Proc.RunAsync("xdotool", "key", "super+" + ((char)vk).ToString().ToLowerInvariant());

        public static void SendPaste() => _ = Proc.RunAsync("xdotool", "key", "--clearmodifiers", "ctrl+v");
    }

    public sealed class ClipItem
    {
        public string Text;
        public string[] Files;
        public Bitmap Image;
        public bool Secret;
        public DateTime At = DateTime.Now;

        public string Preview
        {
            get
            {
                if (Image != null) return $"Bild · {Image.PixelSize.Width} × {Image.PixelSize.Height}";
                if (Files != null) return Files.Length == 1 ? Path.GetFileName(Files[0]) : $"{Files.Length} Dateien";
                if (Secret) return new string('•', Math.Min(Text.Length, 12));
                var t = Text.Replace("\r", " ").Replace("\n", " ").Trim();
                return t.Length > 70 ? t.Substring(0, 70) + "…" : t;
            }
        }

        public string Glyph => Image != null ? "" : Files != null ? "" : "";
    }

    public sealed class DisplayInfo
    {
        public string Name = "Bildschirm";
        public int Min, Max = 100, Current;
        public IntPtr Handle;
        public bool Wmi;
        public string Device, Bus;
        public double Fraction => Max > Min ? (double)(Current - Min) / (Max - Min) : 0;
    }

    /// <summary>Helligkeit: Laptop über /sys/class/backlight (brightnessctl), externe Monitore über ddcutil.</summary>
    public static class Brightness
    {
        public static Task<List<DisplayInfo>> LoadAsync() => Task.Run(async () =>
        {
            var list = new List<DisplayInfo>();
            try
            {
                if (Directory.Exists("/sys/class/backlight"))
                    foreach (var d in Directory.GetDirectories("/sys/class/backlight"))
                    {
                        if (!int.TryParse(File.ReadAllText(Path.Combine(d, "max_brightness")).Trim(), out int mx) || mx <= 0) continue;
                        int.TryParse(File.ReadAllText(Path.Combine(d, "brightness")).Trim(), out int cur);
                        list.Add(new DisplayInfo { Name = "Eingebauter Bildschirm", Min = 0, Max = mx, Current = cur, Wmi = true, Device = Path.GetFileName(d) });
                    }
                if (Proc.Exists("ddcutil"))
                {
                    var (ok, det) = await Proc.RunAsync("ddcutil", "detect", "--brief");
                    if (ok && det != null)
                    {
                        string bus = null, name = null;
                        foreach (var l in det.Split('\n'))
                        {
                            var t = l.Trim();
                            if (t.StartsWith("I2C bus:")) bus = t.Split('-').Last();
                            else if (t.StartsWith("Monitor:")) name = t.Split(':').Skip(2).FirstOrDefault()?.Trim() ?? t.Substring(8).Trim();
                            if (bus != null && name != null)
                            {
                                var (ok2, v) = await Proc.RunAsync("ddcutil", "--bus", bus, "getvcp", "10", "--brief");
                                var parts = v?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                                if (ok2 && parts != null && parts.Length >= 5 && int.TryParse(parts[3], out int c) && int.TryParse(parts[4], out int m))
                                    list.Add(new DisplayInfo { Name = string.IsNullOrEmpty(name) ? "Monitor" : name, Min = 0, Max = m, Current = c, Bus = bus });
                                bus = null; name = null;
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return list;
        });

        public static void Set(DisplayInfo d, double fraction)
        {
            fraction = Math.Clamp(fraction, 0, 1);
            int v = (int)Math.Round(d.Min + (d.Max - d.Min) * fraction);
            d.Current = v;
            if (d.Wmi)
            {
                int pct = (int)Math.Round(fraction * 100);
                if (Proc.Exists("brightnessctl")) _ = Proc.RunAsync("brightnessctl", "-q", "-d", d.Device, "set", Math.Max(1, pct) + "%");
                else _ = Bus.SendAsync(true, "org.freedesktop.login1", "/org/freedesktop/login1/session/auto", "org.freedesktop.login1.Session", "SetBrightness", "ssu", "backlight", d.Device, Math.Max(1, v).ToString());
            }
            else if (d.Bus != null) _ = Proc.RunAsync("ddcutil", "--bus", d.Bus, "setvcp", "10", v.ToString());
        }
    }

    /// <summary>Controller (Gegenstück zu XInput): Akku über /sys/class/power_supply der Controller.</summary>
    public static class XInput
    {
        public static bool Connected(int i) => Pads().Count > i;
        public static int? Battery(int i) { var p = Pads(); return p.Count > i ? p[i] : null; }

        static List<int?> Pads()
        {
            var list = new List<int?>();
            try
            {
                if (!Directory.Exists("/sys/class/power_supply")) return list;
                foreach (var d in Directory.GetDirectories("/sys/class/power_supply"))
                {
                    string n = Path.GetFileName(d).ToLowerInvariant();
                    if (!(n.Contains("controller") || n.Contains("sony") || n.Contains("ps-controller") || n.Contains("xpadneo") || n.Contains("nintendo") || n.Contains("gip"))) continue;
                    list.Add(int.TryParse(File.ReadAllText(Path.Combine(d, "capacity")).Trim(), out int c) ? c : null);
                }
            }
            catch { }
            return list;
        }
    }

    // =====================================================================
    //  Unter Linux nicht oder nur eingeschränkt möglich (gleiche Schnittstelle, ehrliche Antwort)
    // =====================================================================
    public static class LiquidGlass
    {
        public static string Problem => null;
        public static void Configure(bool glass, string tint) { }
    }


    /// <summary>Windows: Border mit Liquid-Glass-Fläche (Shader). Linux: normaler Border wie unter Windows ohne Glas.</summary>
    public sealed class GlassBorder : Border
    {
        public bool HasGlass => false;
        public void Lift(bool on) { }
    }
    /// <summary>Anruf-Knöpfe in fremden Fenstern drücken (Windows: UI Automation) – unter Linux nicht möglich.</summary>
    public static class CallUi
    {
        public static Task<bool> AnswerAsync(string app, bool accept) => Task.FromResult(false);
    }

    public static class DiscordUi
    {
        /// <summary>Windows: Knopf im Discord-Fenster drücken. Linux: Discord öffnen, damit man selbst beendet.</summary>
        public static Task<bool> StopStreamAsync(Action openDiscord) { openDiscord?.Invoke(); return Task.FromResult(false); }
    }

    /// <summary>Unsichtbar antworten (Windows: UI Automation) – unter Linux nicht möglich, es bleibt der normale Weg.</summary>
    public static class BackgroundReply
    {
        public sealed class Probe
        {
            public bool WindowFound, ChatOpen, ComposerFound, SendButtonFound;
            public string Note = "unter Linux nicht möglich";
            public bool Ready => false;
            public override string ToString() => Note;
        }

        public static bool Minimized(IntPtr h) => false;
        public static Probe Check(string app, string aumid, string sender) => new Probe();
        public static bool TrySend(string app, string aumid, string sender, string text, out Probe probe) { probe = new Probe(); return false; }
    }
}
