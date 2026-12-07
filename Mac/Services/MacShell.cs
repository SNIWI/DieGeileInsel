using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>
    /// Öffnet Ziele wie die Windows-Version und übersetzt Windows-Ziele (ms-settings:, shell:, calc.exe, …)
    /// auf die passenden macOS-Apps und Systemeinstellungen. (Klassenname wie in der Linux-Version.)
    /// </summary>
    public static class LinuxShell
    {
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

        static bool OpenWith(params string[] args)
        {
            try
            {
                var psi = new ProcessStartInfo("/usr/bin/open") { UseShellExecute = false };
                foreach (var a in args) psi.ArgumentList.Add(a);
                using var p = Process.Start(psi);
                p?.WaitForExit(3000);
                return p != null && p.ExitCode == 0;
            }
            catch { return false; }
        }

        static bool App(params string[] names) => names.Any(n => OpenWith("-a", n));

        public static void Open(string target)
        {
            var t = Environment.ExpandEnvironmentVariables((target ?? "").Trim().Trim('"'));
            if (t.Length == 0) throw new ArgumentException("Kein Ziel");
            if (TryMapped(t)) return;
            if (t.StartsWith("~/")) t = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), t[2..]);
            if (t.EndsWith(".sh") && File.Exists(t)) { Process.Start(new ProcessStartInfo("/bin/sh", "\"" + t + "\"") { UseShellExecute = false }); return; }
            if (t.Contains("://") || t.StartsWith("mailto:") || File.Exists(t) || Directory.Exists(t)) { if (!OpenWith(t)) throw new InvalidOperationException("Konnte nicht geöffnet werden: " + t); return; }
            // Befehl mit Argumenten (z. B. "code ~/projekt")
            var parts = t.Split(' ', 2);
            if (Which(parts[0]) != null)
            {
                Process.Start(new ProcessStartInfo(parts[0], parts.Length > 1 ? parts[1] : "") { UseShellExecute = false });
                return;
            }
            // App-Name oder Bundle-ID (z. B. "Safari" oder "com.apple.Notes")
            if (t.Contains('.') && !t.Contains(' ') && OpenWith("-b", t)) return;
            if (App(t.EndsWith(".app") ? t[..^4] : t)) return;
            throw new FileNotFoundException("Nicht gefunden: " + t);
        }

        /// <summary>Datei im Finder markieren (wie explorer /select).</summary>
        public static void ShowInFolder(string path)
        {
            if (!OpenWith("-R", path)) OpenWith(Path.GetDirectoryName(path) ?? path);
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
                    "desktop" => Path.Combine(home, "Desktop"),
                    "my pictures" or "pictures" => Path.Combine(home, "Pictures"),
                    "my music" or "music" => Path.Combine(home, "Music"),
                    "my video" or "videos" => Path.Combine(home, "Movies"),
                    "personal" or "documents" => Path.Combine(home, "Documents"),
                    _ => home,
                };
                return OpenWith(Directory.Exists(dir) ? dir : home);
            }
            switch (low)
            {
                case "explorer.exe": case "explorer": case "files":
                    return OpenWith(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                case "calc.exe": case "calc": case "calculator":
                    return App("Calculator", "Rechner");
                case "taskmgr.exe": case "taskmgr": case "system-monitor":
                    return App("Activity Monitor", "Aktivitätsanzeige");
                case "ms-screenclip:": case "snippingtool.exe": case "screenshot":
                    try { Process.Start(new ProcessStartInfo("/usr/sbin/screencapture", "-i -c -U") { UseShellExecute = false }); return true; }
                    catch { return App("Screenshot", "Bildschirmfoto"); }
                case "notepad.exe": case "notepad":
                    return App("TextEdit");
                case "cmd.exe": case "powershell.exe": case "wt.exe":
                    return App("Terminal");
            }
            return false;
        }

        /// <summary>Windows-Einstellungsseite → Bereich der Systemeinstellungen.</summary>
        static bool OpenSettings(string page)
        {
            string id = page switch
            {
                "bluetooth" or "connecteddevices" => "com.apple.BluetoothSettings",
                "sound" or "apps-volume" or "sound-devices" => "com.apple.Sound-Settings.extension",
                "display" or "nightlight" => "com.apple.Displays-Settings.extension",
                "privacy-notifications" or "notifications" => "com.apple.Notifications-Settings.extension",
                "storagesense" or "storage" => "com.apple.settings.Storage",
                "network" or "network-wifi" => "com.apple.wifi-settings-extension",
                "batterysaver" or "powersleep" => "com.apple.Battery-Settings.extension",
                "privacy-microphone" => "com.apple.preference.security?Privacy_Microphone",
                "privacy-webcam" => "com.apple.preference.security?Privacy_Camera",
                _ => null,
            };
            if (id != null && OpenWith("x-apple.systempreferences:" + id)) return true;
            return App("System Settings", "System Preferences");
        }

        /// <summary>Datenschutz-Bereich der Systemeinstellungen öffnen (z. B. „Privacy_AllFiles“, „Privacy_Accessibility“).</summary>
        public static void OpenPrivacy(string anchor) =>
            OpenWith("x-apple.systempreferences:com.apple.preference.security?" + anchor);
    }

    /// <summary>Spracheingabe (Windows: Win+H). macOS: Diktierfunktion des Systems (zweimal die Fn- bzw. Globus-Taste).</summary>
    public static class Dictation
    {
        public enum Result { Started, Stopped, Missing }

        public static Result Toggle()
        {
            // Die Diktierfunktion lässt sich von außen nicht starten; die Insel zeigt den Kurzbefehl.
            return Result.Missing;
        }
    }
}
