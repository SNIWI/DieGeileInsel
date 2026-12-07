using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>
    /// Verschlüsselt geheime Werte (KI-Schlüssel, To-Do-Token, Kalender-Adressen) – Gegenstück zu DPAPI unter Windows.
    /// AES-GCM mit einem zufälligen Schlüssel in ~/.config/die-geile-insel/.schluessel (nur für den eigenen Benutzer lesbar).
    /// </summary>
    static class Secret
    {
        static byte[] key;

        static byte[] Key()
        {
            if (key != null) return key;
            string f = Path.Combine(Program.DataDir, ".schluessel");
            try
            {
                if (File.Exists(f)) { var k = File.ReadAllBytes(f); if (k.Length == 32) return key = k; }
                Directory.CreateDirectory(Program.DataDir);
                var nk = RandomNumberGenerator.GetBytes(32);
                File.WriteAllBytes(f, nk);
                try { File.SetUnixFileMode(f, UnixFileMode.UserRead | UnixFileMode.UserWrite); } catch { }
                return key = nk;
            }
            catch (Exception ex) { Program.Log(ex); return key = SHA256.HashData(Encoding.UTF8.GetBytes("die-geile-insel/" + Environment.UserName)); }
        }

        public static string Protect(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return null;
            try
            {
                var data = Encoding.UTF8.GetBytes(plain);
                var nonce = RandomNumberGenerator.GetBytes(12);
                var tag = new byte[16];
                var enc = new byte[data.Length];
                using (var g = new AesGcm(Key(), 16)) g.Encrypt(nonce, data, enc, tag);
                return "lx1:" + Convert.ToBase64String(nonce.Concat(tag).Concat(enc).ToArray());
            }
            catch (Exception ex) { Program.Log(ex); return null; }
        }

        public static string Unprotect(string stored)
        {
            if (string.IsNullOrEmpty(stored) || !stored.StartsWith("lx1:")) return null;
            try
            {
                var all = Convert.FromBase64String(stored.Substring(4));
                var nonce = all.AsSpan(0, 12); var tag = all.AsSpan(12, 16); var enc = all.AsSpan(28);
                var plain = new byte[enc.Length];
                using (var g = new AesGcm(Key(), 16)) g.Decrypt(nonce, enc, tag, plain);
                return Encoding.UTF8.GetString(plain);
            }
            catch { return null; }
        }
    }

    /// <summary>Sprachausgabe (Termine, To Do) über speech-dispatcher oder espeak-ng, falls installiert.</summary>
    public static class Speaker
    {
        public static async Task SpeakAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
#if MACOS
            if ((await Proc.RunAsync("/usr/bin/say", "-v", "Anna", text)).ok) return;
            await Proc.RunAsync("/usr/bin/say", text);
            return;
#endif
            if ((await Proc.RunAsync("spd-say", "-l", "de", "-w", text)).output != null) return;
            await Proc.RunAsync("espeak-ng", "-v", "de", text);
        }
    }

    /// <summary>Pfade, die unter Linux anders liegen als unter Windows.</summary>
    public static class LinuxPaths
    {
        public static string RuntimeDir => Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") ?? Path.GetTempPath();

        /// <summary>Discord-RPC-Socket Nummer i (normal, Flatpak, Snap); null = gibt es nicht.</summary>
        public static string DiscordSocket(int i)
        {
            string name = "discord-ipc-" + i;
            foreach (var dir in new[] { RuntimeDir, Path.Combine(RuntimeDir, "app", "com.discordapp.Discord"), Path.Combine(RuntimeDir, "snap.discord"), "/tmp" })
            {
                string p = Path.Combine(dir, name);
                if (File.Exists(p) || IsSocket(p)) return p;
            }
            return null;
        }

        static bool IsSocket(string p)
        {
            try { return (File.GetAttributes(p) & FileAttributes.Device) != 0 || new FileInfo(p).Exists; } catch { return false; }
        }

        public static string Downloads()
        {
            try
            {
                string cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "user-dirs.dirs");
                if (File.Exists(cfg))
                    foreach (var l in File.ReadAllLines(cfg))
                        if (l.StartsWith("XDG_DOWNLOAD_DIR="))
                        {
                            var v = l.Substring(17).Trim('"').Replace("$HOME", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                            if (Directory.Exists(v)) return v;
                        }
            }
            catch { }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }
    }

    /// <summary>Ungefährer Standort über GeoClue 2 (freedesktop). null = nicht verfügbar oder nicht erlaubt.</summary>
    public static class LinuxLocation
    {
        public static async Task<(double, double)?> GetAsync()
        {
            try
            {
                var c = Bus.Str(await Bus.CallAsync(true, "org.freedesktop.GeoClue2", "/org/freedesktop/GeoClue2/Manager", "org.freedesktop.GeoClue2.Manager", "GetClient"));
                if (string.IsNullOrEmpty(c)) return null;
                await Proc.RunAsync("busctl", "--system", "set-property", "org.freedesktop.GeoClue2", c, "org.freedesktop.GeoClue2.Client", "DesktopId", "s", "die-geile-insel");
                await Proc.RunAsync("busctl", "--system", "set-property", "org.freedesktop.GeoClue2", c, "org.freedesktop.GeoClue2.Client", "RequestedAccuracyLevel", "u", "4");
                await Bus.CallAsync(true, "org.freedesktop.GeoClue2", c, "org.freedesktop.GeoClue2.Client", "Start");
                for (int i = 0; i < 20; i++)
                {
                    await Task.Delay(500);
                    var loc = (await Proc.RunAsync("busctl", "--system", "get-property", "org.freedesktop.GeoClue2", c, "org.freedesktop.GeoClue2.Client", "Location")).output?.Trim();
                    if (string.IsNullOrEmpty(loc) || loc.EndsWith("\"/\"")) continue;
                    string path = loc.Split(' ').Last().Trim('"');
                    double? Get(string prop)
                    {
                        var t = Proc.RunAsync("busctl", "--system", "get-property", "org.freedesktop.GeoClue2", path, "org.freedesktop.GeoClue2.Location", prop).Result;
                        var v = t.output?.Trim().Split(' ').Last();
                        return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
                    }
                    var la = Get("Latitude"); var lo = Get("Longitude");
                    _ = Bus.CallAsync(true, "org.freedesktop.GeoClue2", c, "org.freedesktop.GeoClue2.Client", "Stop");
                    if (la != null && lo != null) return (la.Value, lo.Value);
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return null;
        }
    }

    /// <summary>Autostart über ~/.config/autostart (Gegenstück zum Run-Schlüssel der Registry).</summary>
    public static class Autostart
    {
#if MACOS
        // macOS: Startobjekt in ~/Library/LaunchAgents (startet die App beim Anmelden)
        static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents", "de.diegeileinsel.plist");

        public static bool Enabled => File.Exists(FilePath);

        public static void Set(bool on)
        {
            try
            {
                if (!on) { if (File.Exists(FilePath)) File.Delete(FilePath); return; }
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string exe = Environment.ProcessPath ?? "";
                int app = exe.IndexOf(".app/Contents/MacOS/", StringComparison.Ordinal);
                string args = app > 0
                    ? "<string>/usr/bin/open</string><string>-a</string><string>" + System.Security.SecurityElement.Escape(exe.Substring(0, app + 4)) + "</string>"
                    : "<string>" + System.Security.SecurityElement.Escape(exe) + "</string>";
                File.WriteAllText(FilePath,
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n" +
                    "<plist version=\"1.0\"><dict><key>Label</key><string>de.diegeileinsel</string><key>ProgramArguments</key><array>" + args +
                    "</array><key>RunAtLoad</key><true/></dict></plist>\n");
            }
            catch (Exception ex) { Program.Log(ex); }
        }
#else
        static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "autostart", "die-geile-insel.desktop");

        public static bool Enabled => File.Exists(FilePath);

        public static void Set(bool on)
        {
            try
            {
                if (!on) { if (File.Exists(FilePath)) File.Delete(FilePath); return; }
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath,
                    "[Desktop Entry]\nType=Application\nName=Die Geile Insel\nExec=\"" + Environment.ProcessPath + "\"\nIcon=die-geile-insel\nX-GNOME-Autostart-enabled=true\nNoDisplay=false\n");
            }
            catch (Exception ex) { Program.Log(ex); }
        }
#endif
    }

    /// <summary>Einstellungen, die es nur unter Linux gibt, und die Übernahme der früheren Linux-Einstellungen.</summary>
    public sealed partial class Settings
    {
        /// <summary>Apps ohne Hinweis (Komma-Liste) – Mitteilungen dieser Apps zeigt die Insel nicht.</summary>
        public string NotificationMuted { get; set; } = "";
        /// <summary>Hinweis beim Ändern der Bildschirmhelligkeit (Laptop).</summary>
        public bool ShowBrightness { get; set; } = true;
        /// <summary>Regen in den nächsten 60 Minuten melden.</summary>
        public bool RainAlerts { get; set; } = true;
        /// <summary>Bei GitHub nach neuen Linux-Versionen suchen.</summary>
        public bool UpdateCheck { get; set; } = true;
        public string UpdateSeen { get; set; } = "";
        /// <summary>Stand der Linux-Einstellungen (2 = Windows-Aufbau).</summary>
        public int LinuxLayout { get; set; }

        // ---- frühere Linux-Schlüssel (nur lesen, werden übernommen und nicht mehr geschrieben) ----
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string Accent { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? TopOffset { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? ShowSeconds { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? TimerMinutes { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? Notifications { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? BluetoothAlerts { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? VolumeOsd { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? BrightnessOsd { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? CalendarReminder { get; set; }

        void MigrateLinux()
        {
            if (LinuxLayout >= 2) return;
            if (!string.IsNullOrEmpty(Accent)) AccentColor = Accent;
            if (TopOffset.HasValue) PosY = Math.Max(0, TopOffset.Value - 6);
            if (ShowSeconds.HasValue) ClockSeconds = ShowSeconds.Value;
            if (TimerMinutes.HasValue) LastTimerSeconds = Math.Max(60, TimerMinutes.Value * 60);
            if (Notifications.HasValue) MirrorNotifications = Notifications.Value;
            if (BluetoothAlerts.HasValue) ShowBluetooth = BluetoothAlerts.Value;
            if (VolumeOsd.HasValue) ShowVolume = VolumeOsd.Value;
            if (BrightnessOsd.HasValue) ShowBrightness = BrightnessOsd.Value;
            if (CalendarReminder.HasValue) CalendarRemind = CalendarReminder.Value;
            // frühere Linux-Seiten → Windows-Seiten (System-Seite bleibt)
            if (Pages != null && Pages.Contains("home"))
            {
                var map = new Dictionary<string, string> { ["home"] = "dashboard", ["media"] = "player", ["weather"] = "weather", ["worldclock"] = "worldclock", ["calendar"] = "calendar", ["system"] = "system" };
                Pages = Pages.Where(map.ContainsKey).Select(k => map[k]).Distinct().ToList();
                PagesVersion = 0;   // Windows-Migrationen ergänzen die übrigen Seiten
                Pages = null;
            }
            // Kalender-Adressen lagen unter Linux im Klartext – jetzt verschlüsselt wie unter Windows
            if (CalendarUrls != null && CalendarUrls.Any(u => u.StartsWith("http", StringComparison.OrdinalIgnoreCase) || u.StartsWith("webcal", StringComparison.OrdinalIgnoreCase)))
                CalendarUrls = CalendarUrls.Select(u => u.StartsWith("lx1:") ? u : Secret.Protect(u.Trim()) ?? u).ToList();
            Accent = null; TopOffset = null; ShowSeconds = null; TimerMinutes = null; Notifications = null;
            BluetoothAlerts = null; VolumeOsd = null; BrightnessOsd = null; CalendarReminder = null;
            LinuxLayout = 2;
        }
    }
}
