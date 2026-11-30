using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>
    /// Öffnet Ziele wie die Windows-Version (Process.Start mit Shell), übersetzt dabei Windows-Ziele
    /// (ms-settings:, shell:, calc.exe, …) auf die passenden Programme des Linux-Desktops.
    /// </summary>
    public static class LinuxShell
    {
        static string Desktop => (Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "").ToUpperInvariant();
        static bool Kde => Desktop.Contains("KDE");
        static bool Gnome => Desktop.Contains("GNOME") || Desktop.Contains("UNITY") || Desktop.Contains("BUDGIE");
        static bool Xfce => Desktop.Contains("XFCE");
        static bool Cinnamon => Desktop.Contains("CINNAMON");

        /// <summary>Programm im Suchpfad finden (null = nicht installiert).</summary>
        public static string Which(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (name.Contains('/')) return File.Exists(name) ? name : null;
            foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "/usr/bin:/bin").Split(':'))
            {
                try { var p = Path.Combine(dir, name); if (File.Exists(p)) return p; } catch { }
            }
            return null;
        }

        static bool Run(string file, params string[] args)
        {
            if (Which(file) == null) return false;
            try
            {
                var psi = new ProcessStartInfo(file) { UseShellExecute = false };
                foreach (var a in args) psi.ArgumentList.Add(a);
                Process.Start(psi);
                return true;
            }
            catch { return false; }
        }

        /// <summary>Erstes vorhandene Programm starten. Jeder Eintrag: Programm und Argumente.</summary>
        static bool First(params string[][] candidates) => candidates.Any(c => Run(c[0], c.Skip(1).ToArray()));

        static bool XdgOpen(string what) => Run("xdg-open", what) || Run("gio", "open", what);

        public static void Open(string target)
        {
            var t = Environment.ExpandEnvironmentVariables((target ?? "").Trim().Trim('"'));
            if (t.Length == 0) throw new ArgumentException("Kein Ziel");
            if (OperatingSystem.IsWindows())   // nur beim Testen der Linux-Fassung unter Windows
            {
                Process.Start(new ProcessStartInfo(t) { UseShellExecute = true });
                return;
            }
            if (TryMapped(t)) return;
            if (t.StartsWith("~/")) t = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), t[2..]);
            if (t.EndsWith(".desktop") && File.Exists(t)) { if (Run("gio", "launch", t) || Run("dex", t) || Run("kioclient", "exec", t) || Run("gtk-launch", Path.GetFileNameWithoutExtension(t))) return; }
            if ((t.EndsWith(".AppImage") || t.EndsWith(".sh")) && File.Exists(t)) { Process.Start(new ProcessStartInfo(t) { UseShellExecute = false }); return; }
            if (t.Contains("://") || t.StartsWith("mailto:") || File.Exists(t) || Directory.Exists(t)) { if (!XdgOpen(t)) throw new InvalidOperationException("xdg-open fehlt"); return; }
            // Befehl mit Argumenten (z. B. "code ~/projekt")
            var parts = t.Split(' ', 2);
            if (Which(parts[0]) != null)
            {
                var psi = new ProcessStartInfo(parts[0], parts.Length > 1 ? parts[1] : "") { UseShellExecute = false };
                Process.Start(psi);
                return;
            }
            // .desktop-Name (z. B. "firefox" oder "org.gnome.Nautilus")
            var id = t.EndsWith(".desktop") ? t[..^8] : t;
            if (Run("gtk-launch", id) || Run("kioclient", "exec", id + ".desktop")) return;
            if (!XdgOpen(t)) throw new FileNotFoundException("Nicht gefunden: " + t);
        }

        /// <summary>Datei im Dateimanager markieren (wie explorer /select).</summary>
        public static void ShowInFolder(string path)
        {
            if (OperatingSystem.IsWindows()) { Process.Start("explorer.exe", "/select,\"" + path + "\""); return; }
            var uri = new Uri(Path.GetFullPath(path)).AbsoluteUri;
            if (Run("gdbus", "call", "--session", "--dest", "org.freedesktop.FileManager1", "--object-path", "/org/freedesktop/FileManager1",
                    "--method", "org.freedesktop.FileManager1.ShowItems", "['" + uri.Replace("'", "%27") + "']", "")) return;
            XdgOpen(Path.GetDirectoryName(path) ?? path);
        }

        static bool TryMapped(string t)
        {
            string low = t.ToLowerInvariant();
            if (low.StartsWith("ms-settings:")) return OpenSettings(low.Substring(12));
            if (low == "settings") return OpenSettings("");
            if (low == "downloads") low = "shell:downloads";
            if (low.StartsWith("shell:"))
            {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string dir = low.Substring(6) switch
                {
                    "downloads" => LinuxPaths.Downloads(),
                    "desktop" => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "my pictures" or "pictures" => Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                    "my music" or "music" => Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
                    "my video" or "videos" => Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                    "personal" or "documents" => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    _ => home
                };
                return XdgOpen(string.IsNullOrEmpty(dir) ? home : dir);
            }
            switch (low)
            {
                case "explorer.exe":
                case "explorer":
                case "files":
                    return XdgOpen(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                case "calc.exe":
                case "calc":
                case "calculator":
                    return First(new[] { "gnome-calculator" }, new[] { "kcalc" }, new[] { "qalculate-gtk" }, new[] { "galculator" }, new[] { "mate-calc" }, new[] { "xcalc" });
                case "taskmgr.exe":
                case "taskmgr":
                case "system-monitor":
                    return First(new[] { "gnome-system-monitor" }, new[] { "plasma-systemmonitor" }, new[] { "ksysguard" }, new[] { "xfce4-taskmanager" },
                                 new[] { "mate-system-monitor" }, new[] { "missioncenter" }, new[] { "x-terminal-emulator", "-e", "htop" });
                case "ms-screenclip:":
                case "snippingtool.exe":
                case "screenshot":
                    return First(new[] { "flameshot", "gui" }, new[] { "spectacle", "-r" }, new[] { "gnome-screenshot", "-i" },
                                 new[] { "xfce4-screenshooter", "-r" }, new[] { "ksnip", "-r" }, new[] { "gnome-screenshot", "-a" });
                case "notepad.exe":
                case "notepad":
                    return First(new[] { "gnome-text-editor" }, new[] { "gedit" }, new[] { "kate" }, new[] { "kwrite" }, new[] { "mousepad" }, new[] { "xed" });
                case "cmd.exe":
                case "powershell.exe":
                case "wt.exe":
                    return First(new[] { "x-terminal-emulator" }, new[] { "gnome-terminal" }, new[] { "konsole" }, new[] { "ptyxis" }, new[] { "kgx" },
                                 new[] { "xfce4-terminal" }, new[] { "alacritty" }, new[] { "kitty" }, new[] { "xterm" });
            }
            return false;
        }

        /// <summary>Windows-Einstellungsseite → Einstellungen des Linux-Desktops (GNOME, KDE, XFCE, Cinnamon).</summary>
        static bool OpenSettings(string page)
        {
            string area = page switch
            {
                "bluetooth" or "connecteddevices" => "bluetooth",
                "sound" or "apps-volume" or "sound-devices" => "sound",
                "display" or "nightlight" => page == "nightlight" ? "nightlight" : "display",
                "privacy-notifications" or "notifications" => "notifications",
                "storagesense" or "storage" => "storage",
                "network" or "network-wifi" => "network",
                "batterysaver" or "powersleep" => "power",
                _ => ""
            };
            if (Kde)
            {
                string kcm = area switch
                {
                    "bluetooth" => "kcm_bluetooth", "sound" => "kcm_pulseaudio", "display" => "kcm_kscreen", "nightlight" => "kcm_nightlight",
                    "notifications" => "kcm_notifications", "network" => "kcm_networkmanagement", "power" => "kcm_powerdevilprofilesconfig", _ => null
                };
                if (area == "storage" && First(new[] { "filelight" }, new[] { "partitionmanager" })) return true;
                if (kcm != null && (Run("systemsettings", kcm) || Run("kcmshell6", kcm) || Run("kcmshell5", kcm))) return true;
                if (Run("systemsettings")) return true;
            }
            if (Gnome || (!Kde && !Xfce && !Cinnamon))
            {
                string panel = area switch
                {
                    "bluetooth" => "bluetooth", "sound" => "sound", "display" or "nightlight" => "display", "notifications" => "notifications",
                    "network" => "wifi", "power" => "power", _ => null
                };
                if (area == "storage" && First(new[] { "baobab" }, new[] { "filelight" })) return true;
                if (panel != null && Run("gnome-control-center", panel)) return true;
                if (Run("gnome-control-center")) return true;
            }
            if (Cinnamon)
            {
                string mod = area switch { "bluetooth" => "blueberry", "sound" => "sound", "display" or "nightlight" => "display", "notifications" => "notifications", "network" => "network", "power" => "power", _ => null };
                if (mod == "blueberry" && Run("blueberry")) return true;
                if (mod != null && Run("cinnamon-settings", mod)) return true;
                if (Run("cinnamon-settings")) return true;
            }
            if (Xfce)
            {
                if (area == "bluetooth" && Run("blueman-manager")) return true;
                if (area == "sound" && Run("pavucontrol")) return true;
                if (area == "display" && Run("xfce4-display-settings")) return true;
                if (area == "notifications" && Run("xfce4-notifyd-config")) return true;
                if (area == "power" && Run("xfce4-power-manager-settings")) return true;
                if (Run("xfce4-settings-manager")) return true;
            }
            // allgemeine Helfer, falls der Desktop keine passende Seite hat
            return area switch
            {
                "bluetooth" => First(new[] { "blueman-manager" }, new[] { "blueberry" }, new[] { "overskride" }),
                "sound" => First(new[] { "pavucontrol" }, new[] { "pwvucontrol" }),
                "storage" => First(new[] { "baobab" }, new[] { "filelight" }, new[] { "qdirstat" }),
                "network" => First(new[] { "nm-connection-editor" }),
                _ => false
            };
        }
    }
}

namespace DynamicIsland
{
    /// <summary>Spracheingabe (Windows: Win+H). Linux: nerd-dictation – offline, tippt ins aktive Fenster.</summary>
    public static class Dictation
    {
        public enum Result { Started, Stopped, Missing }
        static bool running;

        public static Result Toggle()
        {
            if (LinuxShell.Which("nerd-dictation") == null) return Result.Missing;
            try
            {
                if (running)
                {
                    System.Diagnostics.Process.Start("nerd-dictation", "end");
                    running = false;
                    return Result.Stopped;
                }
                System.Diagnostics.Process.Start("nerd-dictation", "begin --timeout=8 --punctuate-from-previous-timeout=2");
                running = true;
                return Result.Started;
            }
            catch (System.Exception ex) { Program.Log(ex); return Result.Missing; }
        }
    }
}
