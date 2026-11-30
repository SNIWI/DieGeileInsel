using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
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
    /// Liest Mitteilungen mit, die Programme an den Desktop schicken (org.freedesktop.Notifications.Notify),
    /// über „busctl monitor“. Die Mitteilung selbst zeigt weiterhin der Desktop; die Insel zeigt zusätzlich einen Hinweis.
    /// </summary>
    public sealed class NotificationService
    {
        public event Action<DesktopNotification> Received;
        public bool Running => proc != null && !proc.HasExited;
        Process proc;
        DateTime failed = DateTime.MinValue;

        public void Start()
        {
            if (Running || (DateTime.Now - failed).TotalSeconds < 60 || !OperatingSystem.IsLinux()) return;
            proc = Proc.Watch("busctl", OnLine, () => failed = DateTime.Now,
                "--user", "--json=short", "monitor", "--match=type='method_call',interface='org.freedesktop.Notifications',member='Notify'");
            if (proc == null) failed = DateTime.Now;
        }

        public void Stop()
        {
            try { if (Running) proc.Kill(); } catch { }
            proc = null;
        }

        void OnLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line) || line[0] != '{') return;
            try
            {
                var msg = JsonNode.Parse(line);
                if (Bus.Str(msg?["member"]) != "Notify") return;
                var data = Bus.Unwrap(msg["payload"]) as JsonArray;
                if (data == null || data.Count < 5) return;
                var n = new DesktopNotification
                {
                    App = Bus.Str(data[0]).Trim(),
                    Title = Clean(Bus.Str(data[3])),
                    Body = Clean(Bus.Str(data[4])),
                };
                var hints = data.Count > 6 ? data[6] as JsonObject : null;
                string desktop = Bus.Str(hints?["desktop-entry"]);
                if (n.App.Length == 0) n.App = desktop;
                n.IconPath = Icons.Find(Bus.Str(hints?["image-path"])) ?? Icons.Find(Bus.Str(data[2])) ?? Icons.Find(desktop) ?? Icons.Find(n.App);
                if (n.Title.Length == 0 && n.Body.Length == 0) return;
                Dispatcher.UIThread.Post(() => Received?.Invoke(n));
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Einfaches Markup der Mitteilungen (&lt;b&gt;, &lt;a&gt; …) entfernen, eine Zeile.</summary>
        static string Clean(string s)
        {
            s = Regex.Replace(s ?? "", "<[^>]+>", "");
            s = WebUtility.HtmlDecode(s);
            return Regex.Replace(s, @"\s+", " ").Trim();
        }

        /// <summary>App-Symbole aus dem Icon-Thema suchen (nur Rastergrafiken).</summary>
        public static class Icons
        {
            static readonly Dictionary<string, string> cache = new();
            static readonly string[] Roots =
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/share/icons/hicolor"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/share/flatpak/exports/share/icons/hicolor"),
                "/var/lib/flatpak/exports/share/icons/hicolor",
                "/usr/share/icons/hicolor",
            };
            static readonly string[] Sizes = { "64x64", "48x48", "128x128", "96x96", "256x256", "32x32" };

            public static string Find(string nameOrPath)
            {
                if (string.IsNullOrWhiteSpace(nameOrPath)) return null;
                string s = nameOrPath.Trim();
                if (s.StartsWith("file://")) { try { s = new Uri(s).LocalPath; } catch { return null; } }
                if (s.StartsWith("/")) return File.Exists(s) && !s.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) ? s : null;
                lock (cache)
                {
                    if (cache.TryGetValue(s, out var c)) return c;
                    string found = null;
                    foreach (var name in new[] { s, s.ToLowerInvariant() }.Distinct())
                    {
                        foreach (var root in Roots)
                        {
                            foreach (var size in Sizes)
                            {
                                var f = Path.Combine(root, size, "apps", name + ".png");
                                if (File.Exists(f)) { found = f; break; }
                            }
                            if (found != null) break;
                        }
                        if (found == null && File.Exists("/usr/share/pixmaps/" + name + ".png")) found = "/usr/share/pixmaps/" + name + ".png";
                        if (found != null) break;
                    }
                    cache[s] = found;
                    return found;
                }
            }
        }
    }

    // ===================== Bluetooth =====================
    public sealed class BtDevice
    {
        public string Path = "", Name = "", Icon = "";
        public int Battery = -1;
    }

    /// <summary>Verbundene Bluetooth-Geräte über BlueZ (Systembus), alle 4 Sekunden abgefragt.</summary>
    public sealed class BluetoothService
    {
        public event Action<BtDevice, bool> Changed;     // Gerät, verbunden?
        public List<BtDevice> Connected { get; private set; } = new();
        public bool Available { get; private set; } = true;
        bool first = true, busy;
        int fails;

        public async Task RefreshAsync()
        {
            if (busy || !OperatingSystem.IsLinux() || fails > 5) return;
            busy = true;
            try
            {
                var res = await Bus.CallAsync(true, "org.bluez", "/", "org.freedesktop.DBus.ObjectManager", "GetManagedObjects");
                if ((res as JsonArray)?.FirstOrDefault() is not JsonObject objs) { fails++; Available = false; return; }
                fails = 0; Available = true;
                var now = new List<BtDevice>();
                foreach (var kv in objs)
                {
                    if (kv.Value is not JsonObject ifaces || ifaces["org.bluez.Device1"] is not JsonObject dev) continue;
                    if (!Bus.Bool(dev["Connected"])) continue;
                    var d = new BtDevice
                    {
                        Path = kv.Key,
                        Name = Bus.Str(dev["Alias"]) is { Length: > 0 } a ? a : Bus.Str(dev["Name"]),
                        Icon = Bus.Str(dev["Icon"]),
                    };
                    if (ifaces["org.bluez.Battery1"] is JsonObject bat) d.Battery = (int)Bus.Long(bat["Percentage"]);
                    now.Add(d);
                }
                if (!first)
                {
                    foreach (var d in now.Where(d => Connected.All(o => o.Path != d.Path))) Changed?.Invoke(d, true);
                    foreach (var d in Connected.Where(o => now.All(n => n.Path != o.Path))) Changed?.Invoke(d, false);
                }
                first = false;
                Connected = now;
            }
            catch (Exception ex) { Program.Log(ex); }
            finally { busy = false; }
        }

        /// <summary>Passendes Symbol (24 × 24) zum BlueZ-Gerätetyp.</summary>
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
    /// <summary>
    /// Lautstärke über PipeWire/PulseAudio („pactl subscribe“ meldet Änderungen, gelesen mit wpctl oder pactl),
    /// Helligkeit aus /sys/class/backlight. Meldet nur Änderungen, nicht den Startwert.
    /// </summary>
    public sealed class OsdService
    {
        public event Action<int, bool> VolumeChanged;    // Prozent, stumm
        public event Action<int> BrightnessChanged;      // Prozent
        public int Volume { get; private set; } = -1;
        public bool Muted { get; private set; }
        public int Brightness { get; private set; } = -1;

        Process sub;
        bool poll, reading, readQueued;
        int tick;
        string backlight;
        bool? hasWpctl;

        public void Start()
        {
            if (!OperatingSystem.IsLinux()) return;
            sub = Proc.Watch("pactl", l =>
            {
                if (l.Contains("'change'") && (l.Contains(" sink ") || l.Contains(" server"))) Dispatcher.UIThread.Post(QueueRead);
            }, () => poll = true, "subscribe");
            poll = sub == null;
            ReadVolumeAsync(true);
            try
            {
                backlight = Directory.Exists("/sys/class/backlight")
                    ? Directory.GetDirectories("/sys/class/backlight").FirstOrDefault(d => File.Exists(Path.Combine(d, "max_brightness")))
                    : null;
            }
            catch { backlight = null; }
            ReadBrightness(true);
        }

        /// <summary>4× pro Sekunde: Helligkeit lesen; ohne pactl die Lautstärke alle 0,75 s abfragen.</summary>
        public void Tick()
        {
            if (!OperatingSystem.IsLinux()) return;
            tick++;
            ReadBrightness(false);
            if (poll && tick % 3 == 0) ReadVolumeAsync(false);
        }

        void QueueRead()
        {
            if (readQueued) return;
            readQueued = true;
            DispatcherTimer.RunOnce(() => { readQueued = false; ReadVolumeAsync(false); }, TimeSpan.FromMilliseconds(40));
        }

        async void ReadVolumeAsync(bool initial)
        {
            if (reading) return;
            reading = true;
            try
            {
                int vol = -1; bool mute = false;
                if (hasWpctl != false)
                {
                    var (ok, o) = await Proc.RunAsync("wpctl", "get-volume", "@DEFAULT_AUDIO_SINK@");
                    hasWpctl = o != null;
                    var m = ok ? Regex.Match(o, @"Volume:\s*([\d.]+)") : Match.Empty;
                    if (m.Success)
                    {
                        vol = (int)Math.Round(double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) * 100);
                        mute = o.Contains("MUTED");
                    }
                }
                if (vol < 0)
                {
                    var (ok, o) = await Proc.RunAsync("pactl", "get-sink-volume", "@DEFAULT_SINK@");
                    var m = ok ? Regex.Match(o, @"(\d+)%") : Match.Empty;
                    if (!m.Success) return;
                    vol = int.Parse(m.Groups[1].Value);
                    var (ok2, o2) = await Proc.RunAsync("pactl", "get-sink-mute", "@DEFAULT_SINK@");
                    mute = ok2 && (o2.Contains("yes") || o2.Contains("ja"));
                }
                bool changed = vol != Volume || mute != Muted;
                bool report = !initial && Volume >= 0 && changed;
                Volume = vol; Muted = mute;
                if (report) VolumeChanged?.Invoke(vol, mute);
            }
            catch (Exception ex) { Program.Log(ex); }
            finally { reading = false; }
        }

        void ReadBrightness(bool initial)
        {
            if (backlight == null) return;
            try
            {
                double max = double.Parse(File.ReadAllText(Path.Combine(backlight, "max_brightness")).Trim(), CultureInfo.InvariantCulture);
                double cur = double.Parse(File.ReadAllText(Path.Combine(backlight, "brightness")).Trim(), CultureInfo.InvariantCulture);
                if (max <= 0) return;
                int p = (int)Math.Round(cur / max * 100);
                bool report = !initial && Brightness >= 0 && p != Brightness;
                Brightness = p;
                if (report) BrightnessChanged?.Invoke(p);
            }
            catch { backlight = null; }
        }
    }
}
