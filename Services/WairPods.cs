using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Win32;

namespace DynamicIsland
{
    /// <summary>Stand der AirPods, wie ihn wair-pods in state.json schreibt.</summary>
    public sealed class WairState
    {
        public bool Connected;
        public string Name, Model;
        public byte? Mode;
        public int? Left, Right, Case, Single;
        public bool LeftCharging, RightCharging, CaseCharging, SingleCharging;
        /// <summary>null = noch nicht gemeldet.</summary>
        public bool? LeftInEar, RightInEar;

        /// <summary>Unlesbares oder halb geschriebenes JSON → null (dann gilt der letzte Stand weiter).</summary>
        public static WairState Parse(string json)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(json)) return null;
                using var doc = JsonDocument.Parse(json);
                var r = doc.RootElement;
                if (r.ValueKind != JsonValueKind.Object || !r.TryGetProperty("connected", out var c)) return null;
                var s = new WairState { Connected = c.ValueKind == JsonValueKind.True };
                if (!s.Connected) return s;
                s.Name = Str(r, "name");
                s.Model = Str(r, "model");
                s.Mode = PodMode.Parse(Str(r, "listeningMode"));
                if (r.TryGetProperty("battery", out var b)) { s.Left = Pct(b, "left"); s.Right = Pct(b, "right"); s.Case = Pct(b, "case"); s.Single = Pct(b, "headphone"); }
                if (r.TryGetProperty("charging", out var g))
                {
                    s.LeftCharging = Flag(g, "left") == true; s.RightCharging = Flag(g, "right") == true;
                    s.CaseCharging = Flag(g, "case") == true; s.SingleCharging = Flag(g, "headphone") == true;
                }
                if (r.TryGetProperty("inEar", out var e)) { s.LeftInEar = Flag(e, "left"); s.RightInEar = Flag(e, "right"); }
                return s;
            }
            catch (JsonException) { return null; }
        }

        static string Str(JsonElement o, string k) => o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        static int? Pct(JsonElement o, string k) =>
            o.ValueKind == JsonValueKind.Object && o.TryGetProperty(k, out var v) && v.TryGetInt32Safe(out int n) && n >= 0 && n <= 100 ? n : null;
        static bool? Flag(JsonElement o, string k) =>
            o.ValueKind == JsonValueKind.Object && o.TryGetProperty(k, out var v) ? v.ValueKind == JsonValueKind.True ? true : v.ValueKind == JsonValueKind.False ? false : null : null;
    }

    static class JsonZahl
    {
        public static bool TryGetInt32Safe(this JsonElement e, out int n) { n = 0; return e.ValueKind == JsonValueKind.Number && e.TryGetInt32(out n); }
    }

    /// <summary>
    /// Verbindung zur App wair-pods (github.com/Yurcek/wair-pods, GPL-3.0) über ihre dokumentierte Schnittstelle für andere
    /// Programme: state.json lesen, „wair-pods.exe --listening-mode“ aufrufen. Kein Code und keine Bilder von dort.
    /// So kann wair-pods weiterlaufen (Mikrofon-Modi, Mixer), und die Island zeigt trotzdem alles an.
    /// </summary>
    public static class WairPods
    {
        /// <summary>Nur für die Test-Instanz: Ordner mit einer erfundenen state.json; Befehle landen dort in befehl.txt.</summary>
        static readonly string testDir = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("INSEL_INSTANZ")) ? null : Environment.GetEnvironmentVariable("INSEL_WAIR");
        public static bool Faked => testDir != null;

        public static string StateFile => testDir != null ? Path.Combine(testDir, "state.json")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WPods", "state.json");

        static DateTime runCheckedAt = DateTime.MinValue;
        static bool running;
        static string exe;

        /// <summary>Läuft die App? (höchstens alle 2 s neu gefragt)</summary>
        public static bool Running
        {
            get
            {
                if (testDir != null) return File.Exists(StateFile);
                if ((DateTime.Now - runCheckedAt).TotalSeconds < 2) return running;
                runCheckedAt = DateTime.Now;
                bool any = false;
                try
                {
                    foreach (var p in Process.GetProcessesByName("wair-pods"))
                    {
                        any = true;
                        if (exe == null) try { exe = p.MainModule?.FileName; } catch { }
                        p.Dispose();
                    }
                }
                catch { }
                return running = any;
            }
        }

        /// <summary>Pfad der installierten App oder null.</summary>
        public static string Exe
        {
            get
            {
                if (exe != null && File.Exists(exe)) return exe;
                try
                {
                    foreach (var root in new[] { Registry.LocalMachine, Registry.CurrentUser })
                    {
                        using var list = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
                        foreach (var name in list?.GetSubKeyNames() ?? Array.Empty<string>())
                        {
                            using var k = list.OpenSubKey(name);
                            if (k?.GetValue("DisplayName") as string != "wair-pods") continue;
                            var f = Path.Combine(k.GetValue("InstallLocation") as string ?? "", "wair-pods.exe");
                            if (File.Exists(f)) return exe = f;
                        }
                    }
                }
                catch { }
                var std = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "wair-pods", "wair-pods.exe");
                return File.Exists(std) ? exe = std : null;
            }
        }

        public static bool Installed => testDir != null || Exe != null;

        /// <summary>Geräuschkontrolle umschalten: Der zweite Start gibt den Wunsch an die laufende App weiter.</summary>
        public static bool SetMode(byte mode)
        {
            var key = PodMode.Key(mode);
            if (key == "") return false;
            if (testDir != null) { File.AppendAllText(Path.Combine(testDir, "befehl.txt"), "--listening-mode " + key + "\n"); return true; }
            return Run("--listening-mode", key);
        }

        /// <summary>App starten bzw. ihr Fenster nach vorne holen.</summary>
        public static bool Show()
        {
            if (testDir != null) { File.AppendAllText(Path.Combine(testDir, "befehl.txt"), "show\n"); return true; }
            runCheckedAt = DateTime.MinValue;
            return Run();
        }

        static bool Run(params string[] args)
        {
            var f = Exe;
            if (f == null) return false;
            try
            {
                var info = new ProcessStartInfo(f) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(f) };
                foreach (var a in args) info.ArgumentList.Add(a);
                using var p = Process.Start(info);
                return p != null;
            }
            catch (Exception ex) { Program.Log(ex); return false; }
        }

        /// <summary>
        /// App beenden, damit die Island den AirPods-Kanal bekommt. Nur nach einem Klick auf „Insel übernimmt“ –
        /// nie von selbst. Der Dienst läuft weiter. Auch die ältere App WPods wird erkannt.
        /// </summary>
        public static bool Close()
        {
            if (testDir != null) { File.AppendAllText(Path.Combine(testDir, "befehl.txt"), "close\n"); return true; }
            bool any = false;
            foreach (var name in new[] { "wair-pods", "WPods" })
                foreach (var p in Process.GetProcessesByName(name))
                {
                    try
                    {
                        if (name == "wair-pods" && exe == null) try { exe = p.MainModule?.FileName; } catch { }   // zum späteren Neustart merken
                        p.Kill();
                        p.WaitForExit(2000);
                        any = true;
                    }
                    catch (Exception ex) { Program.Log(ex); }
                    finally { p.Dispose(); }
                }
            runCheckedAt = DateTime.MinValue;
            return any;
        }

        /// <summary>Läuft der Dienst, der den Kanal zu den AirPods öffnet?</summary>
        public static bool ServiceRunning
        {
            get
            {
                try
                {
                    var all = Process.GetProcessesByName("wair-service").Concat(Process.GetProcessesByName("WPods.Service")).ToList();
                    foreach (var p in all) p.Dispose();
                    return all.Count > 0;
                }
                catch { return false; }
            }
        }
    }
}
