using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace DynamicIsland
{
    // ===================== Mitteilungen =====================
    public sealed class DesktopNotification
    {
        public string App = "", Title = "", Body = "", IconPath;
        public DateTime Time = DateTime.Now;
    }

    /// <summary>
    /// Liest Mitteilungen anderer Apps aus der Datenbank der Mitteilungszentrale mit (macOS bietet dafür keine
    /// Schnittstelle). Dafür braucht die Insel „Festplattenvollzugriff“ (Systemeinstellungen → Datenschutz & Sicherheit).
    /// Die Mitteilung zeigt weiterhin macOS; die Insel zeigt zusätzlich einen Hinweis.
    /// </summary>
    public sealed class NotificationService
    {
        public event Action<DesktopNotification> Received;
        public bool Running => timer != null && dbPath != null;
        public string Problem { get; private set; }
        Timer timer;
        string dbPath;
        long lastId = -1;
        int busy;

        static IEnumerable<string> Candidates()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            yield return Path.Combine(home, "Library/Group Containers/group.com.apple.usernoted/db2/db");   // macOS 15 und neuer
            string dir = null;
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("/usr/bin/getconf", "DARWIN_USER_DIR") { RedirectStandardOutput = true, UseShellExecute = false };
                using var p = System.Diagnostics.Process.Start(psi);
                dir = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(2000);
            }
            catch { }
            if (!string.IsNullOrEmpty(dir)) yield return Path.Combine(dir, "com.apple.notificationcenter/db2/db");
        }

        public void Start()
        {
            if (Running) return;
            dbPath = null;
            foreach (var c in Candidates())
            {
                try { using (File.OpenRead(c)) { } dbPath = c; break; }
                catch (UnauthorizedAccessException) { Problem = "Festplattenvollzugriff fehlt"; }
                catch { }
            }
            if (dbPath == null) { Problem ??= "Datenbank nicht gefunden"; return; }
            Problem = null;
            lastId = -1;
            timer = new Timer(_ => Poll(), null, 500, 2000);
        }

        public void Stop()
        {
            timer?.Dispose();
            timer = null;
        }

        void Poll()
        {
            if (Interlocked.Exchange(ref busy, 1) == 1) return;
            try
            {
                if (lastId < 0)
                {
                    var (ok0, max) = Proc.RunAsync("/usr/bin/sqlite3", "-readonly", dbPath, "select coalesce(max(rec_id),0) from record;").Result;
                    if (ok0 && long.TryParse(max?.Trim(), out long m)) lastId = m;
                    return;
                }
                var (ok, rows) = Proc.RunAsync("/usr/bin/sqlite3", "-readonly", "-separator", "|", dbPath,
                    $"select r.rec_id, a.identifier, hex(r.data) from record r join app a on r.app_id = a.app_id where r.rec_id > {lastId} order by r.rec_id limit 20;").Result;
                if (!ok || string.IsNullOrWhiteSpace(rows)) return;
                foreach (var line in rows.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = line.Split('|');
                    if (parts.Length < 3 || !long.TryParse(parts[0], out long id)) continue;
                    lastId = Math.Max(lastId, id);
                    var n = Parse(parts[1], parts[2]);
                    if (n != null) Dispatcher.UIThread.Post(() => Received?.Invoke(n));
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            finally { Interlocked.Exchange(ref busy, 0); }
        }

        static DesktopNotification Parse(string bundle, string hex)
        {
            try
            {
                var plist = BPlist.Parse(Convert.FromHexString(hex.Trim())) as Dictionary<string, object>;
                if (plist == null) return null;
                var req = plist.TryGetValue("req", out var r) ? r as Dictionary<string, object> : null;
                string Get(string k) => req != null && req.TryGetValue(k, out var v) ? v as string ?? "" : "";
                string title = Get("titl"), sub = Get("subt"), body = Get("body");
                if (sub.Length > 0) body = body.Length > 0 ? sub + " – " + body : sub;
                if (title.Length == 0 && body.Length == 0) return null;
                string app = plist.TryGetValue("app", out var a) && a is string s && s.Length > 0 ? s : bundle;
                return new DesktopNotification
                {
                    App = MacApps.NameOfBundle(app) ?? app,
                    Title = title.Trim(),
                    Body = body.Replace('\n', ' ').Trim(),
                    IconPath = Icons.Find(app),
                };
            }
            catch { return null; }
        }

        /// <summary>App-Symbole aus den App-Paketen (als PNG zwischengespeichert).</summary>
        public static class Icons
        {
            static readonly Dictionary<string, string> cache = new();

            public static string Find(string nameOrPath)
            {
                if (string.IsNullOrWhiteSpace(nameOrPath)) return null;
                string s = nameOrPath.Trim();
                if (s.StartsWith("file://")) { try { s = new Uri(s).LocalPath; } catch { return null; } }
                if (s.StartsWith("/") && File.Exists(s) && !s.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) && !s.EndsWith(".icns")) return s;
                lock (cache)
                {
                    if (cache.TryGetValue(s, out var c)) return c;
                    string found = null;
                    try
                    {
                        string app = s.EndsWith(".app") && Directory.Exists(s) ? s : MacApps.Find(s);
                        if (app != null)
                        {
                            string dir = Path.Combine(Program.DataDir, "symbole");
                            Directory.CreateDirectory(dir);
                            string f = Path.Combine(dir, Path.GetFileNameWithoutExtension(app).Replace('/', '_') + ".png");
                            if (!File.Exists(f) || (DateTime.Now - File.GetLastWriteTime(f)).TotalDays > 30)
                            {
                                var png = ObjC.IconPng(app);
                                if (png != null) File.WriteAllBytes(f, png);
                            }
                            if (File.Exists(f)) found = f;
                        }
                    }
                    catch { }
                    cache[s] = found;
                    return found;
                }
            }
        }
    }

    /// <summary>Kleiner Leser für binäre Property-Listen (bplist00), wie sie die Mitteilungszentrale speichert.</summary>
    static class BPlist
    {
        public static object Parse(byte[] b)
        {
            if (b.Length < 40 || Encoding.ASCII.GetString(b, 0, 8) != "bplist00") return null;
            int t = b.Length - 32;
            int offSize = b[t + 6], refSize = b[t + 7];
            long numObjects = BE(b, t + 8, 8), top = BE(b, t + 16, 8), tableOff = BE(b, t + 24, 8);
            long Offset(long i) => BE(b, (int)(tableOff + i * offSize), offSize);
            object Obj(long idx, int depth)
            {
                if (depth > 30 || idx >= numObjects) return null;
                int o = (int)Offset(idx);
                int marker = b[o], hi = marker >> 4, lo = marker & 0xF;
                (long n, int start) Len()
                {
                    if (lo != 0xF) return (lo, o + 1);
                    int sz = 1 << (b[o + 1] & 0xF);
                    return (BE(b, o + 2, sz), o + 2 + sz);
                }
                switch (hi)
                {
                    case 0x0: return lo == 0x8 ? false : lo == 0x9 ? true : null;
                    case 0x1: return BE(b, o + 1, 1 << lo);
                    case 0x2: return lo == 3 ? BitConverter.Int64BitsToDouble(BE(b, o + 1, 8)) : (double)BitConverter.Int32BitsToSingle((int)BE(b, o + 1, 4));
                    case 0x3: return DateTime.UnixEpoch.AddSeconds(978307200 + BitConverter.Int64BitsToDouble(BE(b, o + 1, 8)));
                    case 0x4: { var (n, s) = Len(); return b.AsSpan(s, (int)n).ToArray(); }
                    case 0x5: { var (n, s) = Len(); return Encoding.ASCII.GetString(b, s, (int)n); }
                    case 0x6: { var (n, s) = Len(); return Encoding.BigEndianUnicode.GetString(b, s, (int)n * 2); }
                    case 0x8: return BE(b, o + 1, lo + 1);
                    case 0xA:
                    {
                        var (n, s) = Len();
                        var list = new List<object>();
                        for (int i = 0; i < n; i++) list.Add(Obj(BE(b, s + i * refSize, refSize), depth + 1));
                        return list;
                    }
                    case 0xD:
                    {
                        var (n, s) = Len();
                        var d = new Dictionary<string, object>();
                        for (int i = 0; i < n; i++)
                        {
                            var k = Obj(BE(b, s + i * refSize, refSize), depth + 1) as string;
                            var v = Obj(BE(b, s + (int)(n + i) * refSize, refSize), depth + 1);
                            if (k != null) d[k] = v;
                        }
                        return d;
                    }
                }
                return null;
            }
            return Obj(top, 0);
        }

        static long BE(byte[] b, int o, int n)
        {
            long v = 0;
            for (int i = 0; i < n; i++) v = (v << 8) | b[o + i];
            return v;
        }
    }

    // ===================== Bluetooth =====================
    public sealed class BtDevice
    {
        public string Path = "", Name = "", Icon = "";
        public int Battery = -1;
    }

    /// <summary>Verbundene Bluetooth-Geräte (system_profiler), alle 4 Sekunden abgefragt.</summary>
    public sealed class BluetoothService
    {
        public event Action<BtDevice, bool> Changed;
        public List<BtDevice> Connected { get; private set; } = new();
        public bool Available { get; private set; } = true;
        bool first = true, busy;

        public async Task RefreshAsync()
        {
            if (busy) return;
            busy = true;
            try
            {
                await MacBt.Refresh();
                var now = MacBt.Devices.Where(d => d.Connected).Select(d => new BtDevice
                {
                    Path = d.Address ?? d.Name, Name = d.Name,
                    Icon = d.IsAudio ? "audio-headphones" : d.Kind switch
                    {
                        "Mouse" or "Maus" => "input-mouse", "Keyboard" or "Tastatur" => "input-keyboard",
                        "Gamepad" or "Game Controller" => "input-gaming", "Phone" or "Telefon" => "phone", _ => "",
                    },
                    Battery = d.Battery ?? -1,
                }).ToList();
                if (!first)
                {
                    foreach (var d in now.Where(d => Connected.All(o => o.Path != d.Path))) Changed?.Invoke(d, true);
                    foreach (var d in Connected.Where(o => now.All(n => n.Path != o.Path))) Changed?.Invoke(d, false);
                }
                first = false;
                Connected = now;
                Available = MacBt.Powered != false;
            }
            catch (Exception ex) { Program.Log(ex); }
            finally { busy = false; }
        }

        public static string Glyph(string icon) => icon switch
        {
            var i when i.StartsWith("audio-head") || i.StartsWith("audio-card") => DynamicIsland.Icons.Headphones,
            var i when i.StartsWith("input-gaming") => DynamicIsland.Icons.Gamepad,
            var i when i.StartsWith("input-mouse") => DynamicIsland.Icons.Mouse,
            var i when i.StartsWith("input-keyboard") => DynamicIsland.Icons.Keyboard,
            var i when i.StartsWith("phone") => DynamicIsland.Icons.Phone,
            _ => DynamicIsland.Icons.Bluetooth,
        };
    }

    // ===================== Lautstärke und Helligkeit =====================
    /// <summary>Lautstärke (CoreAudio) und Helligkeit des eingebauten Bildschirms; meldet nur Änderungen.</summary>
    public sealed class OsdService
    {
        public event Action<int, bool> VolumeChanged;
        public event Action<int> BrightnessChanged;
        public int Volume { get; private set; } = -1;
        public bool Muted { get; private set; }
        public int Brightness { get; private set; } = -1;
        uint display;

        public void Start()
        {
            display = DisplayServices.BuiltIn();
            ReadVolume(true);
            ReadBrightness(true);
        }

        /// <summary>4× pro Sekunde.</summary>
        public void Tick()
        {
            ReadVolume(false);
            ReadBrightness(false);
        }

        void ReadVolume(bool initial)
        {
            try
            {
                uint dev = CoreAudio.DefaultOutput;
                if (dev == 0) return;
                var v = CoreAudio.Volume(dev, false);
                if (!v.HasValue) return;
                int vol = (int)Math.Round(v.Value * 100);
                bool mute = CoreAudio.Muted(dev, false) ?? false;
                bool report = !initial && Volume >= 0 && (vol != Volume || mute != Muted);
                Volume = vol; Muted = mute;
                if (report) VolumeChanged?.Invoke(vol, mute);
            }
            catch { }
        }

        void ReadBrightness(bool initial)
        {
            if (display == 0) return;
            var b = DisplayServices.Get(display);
            if (!b.HasValue) { display = 0; return; }
            int p = (int)Math.Round(b.Value * 100);
            bool report = !initial && Brightness >= 0 && p != Brightness;
            Brightness = p;
            if (report) BrightnessChanged?.Invoke(p);
        }
    }
}
