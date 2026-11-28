using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace DynamicIsland.Linux
{
    public sealed class WorldCity
    {
        public string Name { get; set; }
        public string Country { get; set; }
        public string Zone { get; set; }
    }

    /// <summary>Einstellungen als JSON unter ~/.config/die-geile-insel/einstellungen.json.</summary>
    public sealed class Settings
    {
        public string WeatherCity { get; set; } = "";
        public bool WeatherEnabled { get; set; } = true;
        public List<WorldCity> WorldClocks { get; set; }
        public List<string> CalendarUrls { get; set; } = new List<string>();
        public string Accent { get; set; } = "#0A84FF";
        /// <summary>Abstand vom oberen Bildschirmrand in Pixeln (z. B. unter einer Leiste von GNOME/KDE).</summary>
        public int TopOffset { get; set; } = 6;
        /// <summary>Bildschirm (0 = Hauptbildschirm).</summary>
        public int Screen { get; set; }
        public bool ShowSeconds { get; set; }
        public bool TrackAlerts { get; set; } = true;
        public bool BatteryAlerts { get; set; } = true;
        public int TimerMinutes { get; set; } = 5;
        public List<string> Pages { get; set; }

        public static readonly string[] AllPages = { "home", "media", "weather", "worldclock", "timer", "calendar" };

        public static string Dir
        {
            get
            {
                string cfg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
                if (string.IsNullOrWhiteSpace(cfg))
                    cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
                return Path.Combine(cfg, "die-geile-insel");
            }
        }

        static string FilePath => Path.Combine(Dir, "einstellungen.json");
        static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { WriteIndented = true };

        public static Settings Load()
        {
            Settings s = null;
            try
            {
                if (File.Exists(FilePath)) s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Opt);
            }
            catch (Exception ex) { Program.Log(ex); }
            s ??= new Settings();
            s.WorldClocks ??= new List<WorldCity>
            {
                new WorldCity { Name = "New York", Country = "USA", Zone = "America/New_York" },
                new WorldCity { Name = "London", Country = "Vereinigtes Königreich", Zone = "Europe/London" },
                new WorldCity { Name = "Tokio", Country = "Japan", Zone = "Asia/Tokyo" },
            };
            s.CalendarUrls ??= new List<string>();
            if (s.Pages == null || s.Pages.Count == 0) s.Pages = new List<string>(AllPages);
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(this, Opt));
                // enthält evtl. geheime Kalender-Adressen → nur für den eigenen Benutzer lesbar
                if (!OperatingSystem.IsWindows())
                    File.SetUnixFileMode(tmp, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                File.Move(tmp, FilePath, true);
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        // ---- Autostart (XDG) ----
        static string AutostartFile => Path.Combine(Path.GetDirectoryName(Dir), "autostart", "die-geile-insel.desktop");

        public static bool Autostart
        {
            get => File.Exists(AutostartFile);
            set
            {
                try
                {
                    if (!value) { if (File.Exists(AutostartFile)) File.Delete(AutostartFile); return; }
                    Directory.CreateDirectory(Path.GetDirectoryName(AutostartFile));
                    string exe = Environment.ProcessPath ?? "die-geile-insel";
                    File.WriteAllText(AutostartFile,
                        "[Desktop Entry]\nType=Application\nName=Die Geile Insel\nComment=Dynamic Island für Linux\n" +
                        "Exec=\"" + exe + "\"\nIcon=die-geile-insel\nX-GNOME-Autostart-enabled=true\nTerminal=false\n");
                }
                catch (Exception ex) { Program.Log(ex); }
            }
        }
    }
}
