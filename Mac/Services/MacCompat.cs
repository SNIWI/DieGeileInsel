using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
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
    //  macOS-Gegenstücke zu den Windows-Diensten (gleiche Namen und Schnittstellen wie WinCompat.cs der
    //  Linux-Version), damit die übertragene Oberfläche unverändert darauf aufsetzen kann.
    // =====================================================================

    public static class Native
    {
        public struct RECT { public int Left, Top, Right, Bottom; }
        public struct POINT { public int X, Y; }
        public struct SYSTEM_POWER_STATUS { public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag; public int BatteryLifeTime, BatteryFullLifeTime; }

        public sealed class Monitor { public string Name; public RECT Bounds; public bool Primary; public double Scaling = 1; }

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
                                                  ?? new Monitor { Name = "", Bounds = new RECT { Right = 2880, Bottom = 1800 }, Primary = true, Scaling = 2 };

        public static Monitor MonitorAt(int x, int y) =>
            Monitors().FirstOrDefault(m => x >= m.Bounds.Left && x < m.Bounds.Right && y >= m.Bounds.Top && y < m.Bounds.Bottom);

        public static uint SystemDpi => 96;

        /// <summary>Mausposition in Bildschirm-Pixeln (Punkte × Skalierung des Hauptbildschirms, wie Avalonias Bildschirmflächen).</summary>
        public static bool GetCursorPos(out POINT p)
        {
            try
            {
                var pt = CG.Mouse();
                double k = PrimaryMonitor().Scaling;
                p = new POINT { X = (int)Math.Round(pt.X * k), Y = (int)Math.Round(pt.Y * k) };
                return true;
            }
            catch { p = default; return false; }
        }

        /// <summary>Lässt sich der Maustasten-Zustand global abfragen? macOS: immer (CoreGraphics, ohne Bedienungshilfen-Recht).</summary>
        public static bool ButtonsKnown => true;

        /// <summary>Maustasten: 1 = links, 2 = rechts.</summary>
        public static bool ButtonDown(int vk)
        {
            try { return CG.CGEventSourceButtonState(0, vk == 2 ? 1u : 0u); } catch { return false; }
        }

        public static bool CapsLock
        {
            get { try { return (CG.CGEventSourceFlagsState(0) & CG.FlagCaps) != 0; } catch { return false; } }
        }

        public static string DownloadsFolder() => LinuxPaths.Downloads();

        public static bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s)
        {
            var (pct, ac, charging, has) = MacPower.Get();
            s = has
                ? new SYSTEM_POWER_STATUS { ACLineStatus = (byte)(ac ? 1 : 0), BatteryFlag = (byte)(charging ? 8 : 0), BatteryLifePercent = (byte)Math.Clamp(pct, 0, 100) }
                : new SYSTEM_POWER_STATUS { ACLineStatus = 1, BatteryFlag = 128, BatteryLifePercent = 255 };
            return true;
        }

        public static bool Lock() => MacMisc.Lock();
        public static bool LockDisabledByPolicy => false;
        public static void Beep() => _ = Proc.RunAsync("/usr/bin/afplay", "/System/Library/Sounds/Glass.aiff");

        /// <summary>Vollbild im Vordergrund: Fenster der vordersten App bedeckt einen ganzen Bildschirm.</summary>
        public static bool IsForegroundFullscreen(IntPtr self)
        {
            try
            {
                if (fsTask == null || fsTask.IsCompleted)
                {
                    if (fsTask?.IsCompleted == true) fsLast = fsTask.Result;
                    fsTask = Task.Run(() =>
                    {
                        int pid = MacApps.FrontPid();
                        if (pid <= 0 || pid == Environment.ProcessId) return false;
                        var screens = Monitors();
                        foreach (var w in CG.Windows().Where(w => w.Pid == pid && w.Layer == 0))
                            foreach (var m in screens)
                            {
                                double k = m.Scaling <= 0 ? 1 : m.Scaling;
                                double sw = (m.Bounds.Right - m.Bounds.Left) / k, sh = (m.Bounds.Bottom - m.Bounds.Top) / k;
                                if (w.W >= sw - 1 && w.H >= sh - 1) return true;
                            }
                        return false;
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

        // ---- Globale Tastenkürzel (Carbon) ----
        public static Action<int> HotkeyPressed
        {
            get => CarbonHotkeys.Pressed;
            set => CarbonHotkeys.Pressed = value;
        }

        public static bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk) => CarbonHotkeys.Register(id, mods, vk);
        public static bool UnregisterHotKey(IntPtr h, int id) { CarbonHotkeys.Unregister(id); return true; }

        public static void Focus(IntPtr h) => WindowList.Activate(h);

        /// <summary>Symbol einer Datei (Finder-Symbol).</summary>
        public static IImage FileIcon(string path)
        {
            try
            {
                var png = ObjC.IconPng(path);
                if (png == null) return null;
                using var ms = new MemoryStream(png);
                return Bitmap.DecodeToWidth(ms, 64);
            }
            catch { return null; }
        }

        // ---- Sprachmemo: Gegenstück zur MCI-Aufnahme (AVAudioRecorder) ----
        static readonly Dictionary<string, (IntPtr rec, string tmp)> recorders = new();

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
                        recorders[alias] = (IntPtr.Zero, Path.Combine(Path.GetTempPath(), "insel-memo-" + Guid.NewGuid().ToString("N") + ".wav"));
                        return 0;
                    case "set": return 0;
                    case "record":
                    {
                        if (!recorders.TryGetValue(alias, out var r)) return -1;
                        var rec = Recorder.Start(r.tmp);
                        if (rec == IntPtr.Zero) return -1;
                        recorders[alias] = (rec, r.tmp);
                        return 0;
                    }
                    case "stop":
                        if (recorders.TryGetValue(alias, out var rs) && rs.rec != IntPtr.Zero) Recorder.Stop(rs.rec);
                        return 0;
                    case "save":
                    {
                        if (!recorders.TryGetValue(alias, out var r) || !File.Exists(r.tmp)) return -1;
                        string target = cmd.Substring(cmd.IndexOf('"') + 1).TrimEnd('"');
                        Directory.CreateDirectory(Path.GetDirectoryName(target));
                        File.Copy(r.tmp, target, true);
                        return 0;
                    }
                    case "close":
                        if (recorders.TryGetValue(alias, out var rc))
                        {
                            if (rc.rec != IntPtr.Zero) { Recorder.Stop(rc.rec); ObjC.Release(rc.rec); }
                            try { if (File.Exists(rc.tmp)) File.Delete(rc.tmp); } catch { }
                            recorders.Remove(alias);
                        }
                        return 0;
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return -1;
        }

        /// <summary>Aufnahme mit AVAudioRecorder (WAV, mono, 44,1 kHz). macOS fragt beim ersten Mal nach dem Mikrofon.</summary>
        static class Recorder
        {
            public static IntPtr Start(string file)
            {
                if (!ObjC.Load("AVFoundation")) return IntPtr.Zero;
                return Dispatcher.UIThread.Invoke(() => ObjC.Pool(() =>
                {
                    var settings = ObjC.Dict(("AVFormatIDKey", ObjC.Num(CoreAudio.FourCC("lpcm"))), ("AVSampleRateKey", ObjC.NumD(44100)),
                                             ("AVNumberOfChannelsKey", ObjC.Num(1)), ("AVLinearPCMBitDepthKey", ObjC.Num(16)));
                    IntPtr err = IntPtr.Zero;
                    IntPtr rec;
                    unsafe { rec = ObjC.SendPPP(ObjC.Call("AVAudioRecorder", "alloc"), ObjC.Sel("initWithURL:settings:error:"), ObjC.FileUrl(file), settings, &err); }
                    if (rec == IntPtr.Zero) return IntPtr.Zero;
                    if (!ObjC.Bool(rec, "record")) { ObjC.Release(rec); return IntPtr.Zero; }
                    return rec;
                }));
            }

            public static void Stop(IntPtr rec) => Dispatcher.UIThread.Invoke(() => ObjC.Call(rec, "stop"));
        }
    }

    // =====================================================================
    //  Ton: Lautstärke, Mikrofon, Ausgabegeräte (CoreAudio)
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
        DateTime lastPoll = DateTime.MinValue, lastList = DateTime.MinValue;

        public AudioService() { Refresh(true); }

        public List<AudioDevice> OutputDevices() { Refresh(true); return outputs.ToList(); }
        public List<AudioDevice> InputDevices() { Refresh(true); return inputs.ToList(); }

        public bool SetDefault(string id)
        {
            if (!uint.TryParse(id, out uint dev)) return false;
            bool isInput = inputs.Any(d => d.Id == id);
            bool ok = CoreAudio.SetDefault(dev, isInput);
            Refresh(true);
            return ok;
        }

        public void Poll()
        {
            if ((DateTime.Now - lastPoll).TotalMilliseconds < 250) return;
            Refresh((DateTime.Now - lastList).TotalSeconds > 5);
        }

        void Refresh(bool lists)
        {
            lastPoll = DateTime.Now;
            try
            {
                uint o = CoreAudio.DefaultOutput, i = CoreAudio.DefaultInput;
                if (lists)
                {
                    lastList = DateTime.Now;
                    var all = CoreAudio.Devices();
                    outputs = all.Where(d => d.Output).Select(d => new AudioDevice { Id = d.Id.ToString(), Name = d.Name, IsDefault = d.Id == o }).ToList();
                    inputs = all.Where(d => d.Input).Select(d => new AudioDevice { Id = d.Id.ToString(), Name = d.Name, IsDefault = d.Id == i }).ToList();
                }
                OutputName = outputs.FirstOrDefault(d => d.Id == o.ToString())?.Name ?? OutputName;
                InputName = inputs.FirstOrDefault(d => d.Id == i.ToString())?.Name ?? InputName;
                foreach (var d in outputs) d.IsDefault = d.Id == o.ToString();
                foreach (var d in inputs) d.IsDefault = d.Id == i.ToString();
                if (o != 0) { Volume = CoreAudio.Volume(o, false); Muted = CoreAudio.Muted(o, false); }
                if (i != 0) { MicVolume = CoreAudio.Volume(i, true); MicMuted = CoreAudio.Muted(i, true); }
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        public void SetVolume(float v)
        {
            v = Math.Clamp(v, 0, 1);
            Volume = v;
            uint o = CoreAudio.DefaultOutput;
            if (o != 0) { CoreAudio.SetVolume(o, false, v); if (v > 0 && Muted == true) { CoreAudio.SetMuted(o, false, false); Muted = false; } }
        }

        public void SetMicVolume(float v)
        {
            v = Math.Clamp(v, 0, 1);
            MicVolume = v;
            uint i = CoreAudio.DefaultInput;
            if (i != 0) CoreAudio.SetVolume(i, true, v);
        }

        public void ToggleMicMute()
        {
            uint i = CoreAudio.DefaultInput;
            MicMuted = !(MicMuted ?? false);
            if (i != 0)
            {
                if (CoreAudio.Muted(i, true).HasValue) CoreAudio.SetMuted(i, true, MicMuted.Value);
                else CoreAudio.SetVolume(i, true, MicMuted.Value ? 0 : (MicVolume is > 0 ? MicVolume.Value : 0.7f));
            }
        }

        public void ToggleMute()
        {
            uint o = CoreAudio.DefaultOutput;
            Muted = !(Muted ?? false);
            if (o != 0) CoreAudio.SetMuted(o, false, Muted.Value);
        }
    }

    // =====================================================================
    //  System: CPU, RAM; Kamera/Mikrofon in Benutzung
    // =====================================================================
    public sealed class SysStats
    {
        public double Cpu, Ram, RamUsedGb, RamTotalGb;
        long lastBusy, lastTotal;

        public void Sample()
        {
            try
            {
                var (busy, total) = MachStats.CpuTicks();
                if (lastTotal > 0 && total > lastTotal) Cpu = (double)(busy - lastBusy) / (total - lastTotal);
                lastBusy = busy; lastTotal = total;
                var (used, all) = MachStats.Memory();
                if (all > 0)
                {
                    RamTotalGb = all / 1073741824.0;
                    RamUsedGb = used / 1073741824.0;
                    Ram = used / all;
                }
            }
            catch { }
        }
    }

    /// <summary>Welche Apps gerade Kamera bzw. Mikrofon benutzen (CoreAudio-Prozesse, CoreMediaIO).</summary>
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

        static void ReadMic()
        {
            var list = new List<string>();
            try
            {
                var pids = CoreAudio.PidsRecording();
                if (pids != null)
                {
                    foreach (var pid in pids.Distinct())
                    {
                        if (pid == Environment.ProcessId) continue;
                        var n = MacApps.NameOfPid(pid);
                        if (!string.IsNullOrEmpty(n) && !list.Contains(n)) list.Add(n);
                    }
                }
                else
                {
                    uint i = CoreAudio.DefaultInput;
                    if (i != 0 && CoreAudio.RunningSomewhere(i)) list.Add("Unbekannte App");
                }
            }
            catch { }
            micCache = list;
            micAt = DateTime.Now; micBusy = false;
        }

        static void ReadCam()
        {
            var list = new List<string>();
            try { if (CameraIO.AnyRunning()) list.Add("Unbekannte App"); } catch { }
            camCache = list;
            camAt = DateTime.Now; camBusy = false;
        }
    }

    // =====================================================================
    //  Bluetooth-Geräte: gleiches Verhalten wie BtScanner unter Windows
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
        const int SeenToConnect = 1, MissedToDrop = 2;
        readonly Dictionary<string, BtDev> devs = new(StringComparer.OrdinalIgnoreCase);
        bool busy, first = true;
        public event Action Changed;

        public List<BtDev> Connected => devs.Values.Where(d => d.Announced).OrderByDescending(d => d.Since).ToList();

        public BtDev Headphones(Func<string, bool> skip = null) =>
            devs.Values.Where(d => d.Announced && d.IsAudio && (skip == null || !skip(d.Name))).OrderByDescending(d => d.Since).FirstOrDefault();

        public async Task PollAsync(Action<string, int?> connected, Action<string> disconnected)
        {
            if (busy) return;
            busy = true;
            bool changed = false;
            try
            {
                await MacBt.Refresh();
                var now = MacBt.Devices.Where(d => d.Connected && !string.IsNullOrWhiteSpace(d.Name))
                                       .GroupBy(d => d.Name).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
                foreach (var kv in now)
                {
                    if (!devs.TryGetValue(kv.Key, out var dev)) devs[kv.Key] = dev = new BtDev { Name = kv.Key };
                    dev.Seen++; dev.Missed = 0;
                    dev.Address = kv.Value.Address; dev.Path = kv.Value.Address;
                    dev.Icon = kv.Value.IsAudio ? "audio-headphones" : kv.Value.Kind;
                    dev.IsAudio = kv.Value.IsAudio;
                    if (kv.Value.Battery != dev.Battery) { dev.Battery = kv.Value.Battery; changed = true; }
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

        public static Task<bool?> PoweredAsync() => Task.FromResult(MacBt.PowerState());

        public static Task SetPoweredAsync(bool on) { MacBt.SetPower(on); return Task.CompletedTask; }
    }

    // =====================================================================
    //  Mitteilungen anderer Apps (Datenbank der Mitteilungszentrale) – wie NotificationMirror
    // =====================================================================
    public sealed class NotificationMirror
    {
        readonly NotificationService svc = new NotificationService();
        bool started;
        public bool WantsRetry => false;
        public string Status { get; private set; } = "aus";
        public bool Active => svc.Running;
        public event Action<string, string, string, string> Received;

        public NotificationMirror()
        {
            svc.Received += n => Dispatcher.UIThread.Post(() => Received?.Invoke(n.App, n.Title, n.Body, n.IconPath));
        }

        public Task<bool> InitAsync()
        {
            if (!started) { svc.Start(); started = true; }
            Status = svc.Running ? "an" : svc.Problem ?? "nicht verfügbar";
            return Task.FromResult(svc.Running);
        }

        public void Disable() { svc.Stop(); started = false; Status = "aus"; }
        public Task PollAsync() { if (started && !svc.Running) svc.Start(); return Task.CompletedTask; }
    }

    /// <summary>App-Symbole für Mitteilungen (aus dem App-Paket).</summary>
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
                string f = NotificationService.Icons.Find(iconOrApp) ?? NotificationService.Icons.Find(app);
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
        /// <summary>App nach vorn holen bzw. starten.</summary>
        public static bool Activate(string appName, string desktopEntry)
        {
            try
            {
                var run = MacApps.Running().FirstOrDefault(a => Matches(a, appName) || Matches(a, desktopEntry));
                if (run != null) return MacApps.Activate(run.Pid);
                var path = MacApps.Find(desktopEntry) ?? MacApps.Find(appName);
                if (path != null) { Process.Start("/usr/bin/open", "\"" + path + "\""); return true; }
            }
            catch { }
            return false;
        }

        static bool Matches(MacApps.App a, string n) => !string.IsNullOrEmpty(n) &&
            (a.Name.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0 || string.Equals(a.BundleId, n, StringComparison.OrdinalIgnoreCase));

        /// <summary>„Fenster“ der App: unter macOS die Prozessnummer (IntPtr.Zero = läuft nicht).</summary>
        public static IntPtr FindWindow(string appName, string aumid)
        {
            if (string.IsNullOrEmpty(appName) && string.IsNullOrEmpty(aumid)) return IntPtr.Zero;
            var run = MacApps.Running().FirstOrDefault(a => Matches(a, appName) || Matches(a, aumid));
            return run == null ? IntPtr.Zero : new IntPtr(run.Pid);
        }
    }

    // =====================================================================
    //  Fenster, Tasten, Zwischenablage, Helligkeit, Controller
    // =====================================================================
    public sealed class WindowInfo
    {
        public IntPtr Handle;
        public string Title = "", ExePath, Class;
    }

    /// <summary>Offene Apps mit Fenster (CoreGraphics). Handle = Prozessnummer der App.</summary>
    public static class WindowList
    {
        public static List<WindowInfo> Open(IntPtr self, int max = 12)
        {
            var list = new List<WindowInfo>();
            try
            {
                var apps = MacApps.Running().ToDictionary(a => a.Pid);
                foreach (var w in CG.Windows())
                {
                    if (w.Layer != 0 || w.W < 80 || w.H < 60 || w.Pid == Environment.ProcessId) continue;
                    if (!apps.TryGetValue(w.Pid, out var app)) continue;
                    if (list.Any(x => x.Handle == new IntPtr(w.Pid))) continue;
                    string title = string.IsNullOrWhiteSpace(w.Title) ? app.Name : w.Title;
                    list.Add(new WindowInfo { Handle = new IntPtr(w.Pid), Title = title, ExePath = app.Path, Class = app.Name });
                    if (list.Count >= max) break;
                }
            }
            catch { }
            return list;
        }

        public static void Activate(IntPtr h)
        {
            if (h == IntPtr.Zero) return;
            MacApps.Activate((int)h.ToInt64());
        }

        /// <summary>Taste drücken (braucht die Erlaubnis „Bedienungshilfen“). Strg wird unter macOS zu Befehl.</summary>
        public static void Key(byte vk, bool ctrl = false)
        {
            var code = CG.KeyCode(vk);
            if (code != 0xFFFF) CG.Key(code, ctrl ? CG.FlagCommand : 0);
        }

        public static void WinKey(byte vk)
        {
            var code = CG.KeyCode(vk);
            if (code != 0xFFFF) CG.Key(code, CG.FlagCommand);
        }

        public static void SendPaste() => CG.Key(9, CG.FlagCommand);   // Befehl + V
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
                if (Files != null) return Files.Length == 1 ? System.IO.Path.GetFileName(Files[0]) : $"{Files.Length} Dateien";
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

    /// <summary>Helligkeit: eingebauter Bildschirm über DisplayServices, externe Monitore über m1ddc (falls installiert).</summary>
    public static class Brightness
    {
        public static Task<List<DisplayInfo>> LoadAsync() => Task.Run(async () =>
        {
            var list = new List<DisplayInfo>();
            try
            {
                uint builtIn = DisplayServices.BuiltIn();
                if (builtIn != 0 && DisplayServices.Get(builtIn) is float b)
                    list.Add(new DisplayInfo { Name = "Eingebauter Bildschirm", Min = 0, Max = 100, Current = (int)Math.Round(b * 100), Wmi = true, Handle = new IntPtr(builtIn) });
                if (Proc.Exists("m1ddc"))
                {
                    var (ok, det) = await Proc.RunAsync("m1ddc", "display", "list");
                    if (ok && det != null)
                        foreach (var l in det.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                        {
                            // Zeile z. B. "[1] DELL U2720Q (…)"
                            var m = System.Text.RegularExpressions.Regex.Match(l, @"^\[(\d+)\]\s*(.+?)(\s*\(.*\))?$");
                            if (!m.Success) continue;
                            string n = m.Groups[1].Value;
                            var (ok2, v) = await Proc.RunAsync("m1ddc", "display", n, "get", "luminance");
                            if (ok2 && int.TryParse(v?.Trim(), out int cur))
                                list.Add(new DisplayInfo { Name = m.Groups[2].Value.Trim(), Min = 0, Max = 100, Current = cur, Bus = n });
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
            if (d.Wmi) DisplayServices.Set((uint)d.Handle.ToInt64(), (float)fraction);
            else if (d.Bus != null) _ = Proc.RunAsync("m1ddc", "display", d.Bus, "set", "luminance", v.ToString());
        }
    }

    /// <summary>Controller (Gegenstück zu XInput): Akku über das GameController-Framework.</summary>
    public static class XInput
    {
        public static bool Connected(int i) => Pads().Count > i;
        public static int? Battery(int i) { var p = Pads(); return p.Count > i ? p[i] : null; }

        static List<int?> cache = new();
        static DateTime at = DateTime.MinValue;

        static List<int?> Pads()
        {
            if ((DateTime.Now - at).TotalSeconds < 5) return cache;
            at = DateTime.Now;
            var list = new List<int?>();
            try
            {
                if (!ObjC.Load("GameController")) return cache = list;
                ObjC.Pool(() =>
                {
                    foreach (var c in ObjC.Items(ObjC.Call("GCController", "controllers")))
                    {
                        var bat = ObjC.Call(c, "battery");
                        if (bat == IntPtr.Zero) { list.Add(null); continue; }
                        float lvl = ObjC.SendRetF(bat, ObjC.Sel("batteryLevel"));
                        list.Add(lvl >= 0 ? (int)Math.Round(lvl * 100) : null);
                    }
                });
            }
            catch { }
            return cache = list;
        }
    }

    // =====================================================================
    //  Unter macOS nicht oder nur eingeschränkt möglich (gleiche Schnittstelle, ehrliche Antwort)
    // =====================================================================
    public static class LiquidGlass
    {
        public static string Problem => null;
        public static void Configure(bool glass, string tint) { }
    }

    public sealed class GlassBorder : Border
    {
        public bool HasGlass => false;
        public void Lift(bool on) { }
    }

    /// <summary>Anruf-Knöpfe in fremden Fenstern drücken – unter macOS ohne Bedienungshilfen-Skript nicht verlässlich.</summary>
    public static class CallUi
    {
        public static Task<bool> AnswerAsync(string app, bool accept) => Task.FromResult(false);
    }

    public static class DiscordUi
    {
        public static Task<bool> StopStreamAsync(Action openDiscord) { openDiscord?.Invoke(); return Task.FromResult(false); }
    }

    public static class BackgroundReply
    {
        public sealed class Probe
        {
            public bool WindowFound, ChatOpen, ComposerFound, SendButtonFound;
            public string Note = "unter macOS nicht möglich";
            public bool Ready => false;
            public override string ToString() => Note;
        }

        public static bool Minimized(IntPtr h) => false;
        public static Probe Check(string app, string aumid, string sender) => new Probe();
        public static bool TrySend(string app, string aumid, string sender, string text, out Probe probe) { probe = new Probe(); return false; }
    }
}
