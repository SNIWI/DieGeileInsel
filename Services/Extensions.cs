using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Eine gefundene Erweiterung (Skript oder Programm im Ordner „Erweiterungen“).</summary>
    public sealed class ExtensionInfo
    {
        public string Key;          // Dateiname relativ zum Ordner, z. B. „uhr.ps1“ oder „wetter/start.py“
        public string Name;         // Anzeigename
        public string Path;
        public string Description;  // erste Kommentarzeile
    }

    /// <summary>
    /// Erweiterungen: eigene Skripte, die mit der Island starten und über die lokale API (localhost:7843) Pillen,
    /// Hinweise und Seiten steuern. Liegen in „Erweiterungen“ im Datenordner – als einzelne Datei oder als Ordner
    /// mit einer Datei „start.*“. Laufen nur, wenn sie in den Einstellungen eingeschaltet sind; Ausgaben landen in
    /// „&lt;Name&gt;.log“ daneben. Die Island gibt jeder Erweiterung INSEL_API, INSEL_PORT und INSEL_ERWEITERUNG mit.
    /// </summary>
    public static class Extensions
    {
#if LINUX
        static readonly string[] Types = { ".sh", ".py", ".js", ".AppImage", "" };
#else
        static readonly string[] Types = { ".ps1", ".py", ".pyw", ".js", ".exe", ".bat", ".cmd" };
#endif
        static readonly Dictionary<string, Process> running = new Dictionary<string, Process>(StringComparer.OrdinalIgnoreCase);
        public static event Action Changed;

        public static string Folder => System.IO.Path.Combine(Program.DataDir, "Erweiterungen");

        public static bool IsRunning(string key)
        {
            lock (running) return running.TryGetValue(key, out var p) && !HasExited(p);
        }

        static bool HasExited(Process p) { try { return p.HasExited; } catch { return true; } }

        /// <summary>Alle Erweiterungen im Ordner (Dateien direkt darin und Ordner mit „start.*“).</summary>
        public static List<ExtensionInfo> Scan()
        {
            var list = new List<ExtensionInfo>();
            try
            {
                if (!Directory.Exists(Folder)) return list;
                foreach (var f in Directory.GetFiles(Folder).Where(IsRunnable).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                    list.Add(Info(f, System.IO.Path.GetFileName(f), System.IO.Path.GetFileNameWithoutExtension(f)));
                foreach (var d in Directory.GetDirectories(Folder).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
                {
                    var start = Directory.GetFiles(d, "start*").FirstOrDefault(IsRunnable);
                    if (start != null) list.Add(Info(start, System.IO.Path.GetFileName(d) + "/" + System.IO.Path.GetFileName(start), System.IO.Path.GetFileName(d)));
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return list;
        }

        static bool IsRunnable(string f)
        {
            string ext = System.IO.Path.GetExtension(f);
            if (f.EndsWith(".log", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".md", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) return false;
#if LINUX
            if (ext == "") { try { return (File.GetUnixFileMode(f) & UnixFileMode.UserExecute) != 0; } catch { return false; } }
#endif
            return ext != "" && Types.Contains(ext, StringComparer.OrdinalIgnoreCase);
        }

        static ExtensionInfo Info(string path, string key, string name)
        {
            string desc = null;
            try
            {
                if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase))
                    foreach (var line in File.ReadLines(path).Take(15))
                    {
                        var t = line.Trim();
                        if (t.StartsWith("#!") || t.Length == 0) continue;
                        if (t.StartsWith("#") || t.StartsWith("//") || t.StartsWith("::") || t.StartsWith("REM ", StringComparison.OrdinalIgnoreCase))
                        {
                            desc = t.TrimStart('#', '/', ':').Trim();
                            if (desc.StartsWith("REM ", StringComparison.OrdinalIgnoreCase)) desc = desc.Substring(4).Trim();
                            if (desc.Length > 0) break;
                        }
                        else break;
                    }
            }
            catch { }
            return new ExtensionInfo { Key = key.Replace('\\', '/'), Name = name, Path = path, Description = desc };
        }

        /// <summary>Alle eingeschalteten Erweiterungen starten (beim Start der Island).</summary>
        public static void StartEnabled(Settings s)
        {
            var all = Scan();
            foreach (var e in all.Where(e => s.Extensions.Contains(e.Key))) Start(e);
        }

        /// <summary>Neue, noch nie gemeldete Erweiterungen (für den Hinweis „in den Einstellungen einschalten“).</summary>
        public static List<ExtensionInfo> Unseen(Settings s)
        {
            var fresh = Scan().Where(e => !s.ExtensionsSeen.Contains(e.Key) && !s.Extensions.Contains(e.Key)).ToList();
            foreach (var e in fresh) s.ExtensionsSeen.Add(e.Key);
            return fresh;
        }

        public static void Start(ExtensionInfo e)
        {
            if (IsRunning(e.Key)) return;
            try
            {
                var psi = StartInfo(e.Path);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.WorkingDirectory = System.IO.Path.GetDirectoryName(e.Path);
                psi.Environment["INSEL_API"] = $"http://localhost:{LocalApi.Port}";
                psi.Environment["INSEL_PORT"] = LocalApi.Port.ToString();
                psi.Environment["INSEL_ERWEITERUNG"] = e.Name;
                var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
                string log = System.IO.Path.Combine(Folder, e.Name + ".log");
                try { if (File.Exists(log) && new FileInfo(log).Length > 256 * 1024) File.Delete(log); } catch { }
                void Write(string line) { if (line == null) return; try { lock (running) File.AppendAllText(log, DateTime.Now.ToString("HH:mm:ss ") + line + Environment.NewLine); } catch { } }
                p.OutputDataReceived += (o, a) => Write(a.Data);
                p.ErrorDataReceived += (o, a) => Write(a.Data);
                p.Exited += (o, a) =>
                {
                    int code = -1;
                    try { code = p.ExitCode; } catch { }
                    Write("beendet (Code " + code + ")");
                    Changed?.Invoke();
                };
                Write("Start: " + psi.FileName + " " + psi.Arguments);
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                lock (running) running[e.Key] = p;
            }
            catch (Exception ex) { Program.Log(ex); }
            Changed?.Invoke();
        }

        static ProcessStartInfo StartInfo(string path)
        {
            string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
            string q = "\"" + path + "\"";
            switch (ext)
            {
#if LINUX
                case ".sh": return new ProcessStartInfo("sh", q);
                case ".py": return new ProcessStartInfo("python3", "-u " + q);
                case ".js": return new ProcessStartInfo("node", q);
#else
                case ".ps1": return new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File " + q);
                case ".py":
                case ".pyw": return new ProcessStartInfo(FindOnPath("python.exe") ?? "py.exe", "-u " + q);
                case ".js": return new ProcessStartInfo("node.exe", q);
                case ".bat":
                case ".cmd": return new ProcessStartInfo("cmd.exe", "/c " + q);
#endif
                default: return new ProcessStartInfo(path);
            }
        }

        static string FindOnPath(string exe)
        {
            try
            {
                foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(System.IO.Path.PathSeparator))
                {
                    var f = System.IO.Path.Combine(dir.Trim(), exe);
                    // die Store-Weiterleitung (WindowsApps\python.exe) startet kein Python
                    if (File.Exists(f) && !f.Contains("WindowsApps", StringComparison.OrdinalIgnoreCase)) return f;
                }
            }
            catch { }
            return null;
        }

        public static void Stop(string key)
        {
            Process p;
            lock (running) { if (!running.TryGetValue(key, out p)) return; running.Remove(key); }
            try { if (!p.HasExited) p.Kill(true); } catch { }
            try { p.Dispose(); } catch { }
            Changed?.Invoke();
        }

        public static void StopAll()
        {
            string[] keys;
            lock (running) keys = running.Keys.ToArray();
            foreach (var k in keys) Stop(k);
        }

        /// <summary>Beispiel-Erweiterung anlegen (zeigt die CPU-Last als Pille, Knopf öffnet den Task-Manager).</summary>
        public static string WriteExample()
        {
            Directory.CreateDirectory(Folder);
#if LINUX
            string path = System.IO.Path.Combine(Folder, "beispiel-cpu.sh");
            File.WriteAllText(path, ExampleSh.Replace("\r\n", "\n"));
            try { File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute); } catch { }
#else
            string path = System.IO.Path.Combine(Folder, "beispiel-cpu.ps1");
            File.WriteAllText(path, ExamplePs1, new System.Text.UTF8Encoding(true));
#endif
            return path;
        }

        const string ExamplePs1 = @"# Beispiel: zeigt die CPU-Last als Pille; Knopf öffnet den Task-Manager
# Läuft, solange die Island läuft. Ausgaben stehen in beispiel-cpu.log.
$api = $env:INSEL_API
if (-not $api) { $api = 'http://localhost:7843' }

# Ereignisse (Antippen, Knöpfe) im Hintergrund mitlesen
$job = Start-Job -ArgumentList $api -ScriptBlock {
    param($api)
    $client = New-Object System.Net.Http.HttpClient
    $client.Timeout = [TimeSpan]::FromDays(1)
    $reader = New-Object System.IO.StreamReader($client.GetStreamAsync(""$api/events"").Result)
    while ($null -ne ($line = $reader.ReadLine())) {
        if ($line -like 'data:*' -and $line -like '*""id"":""cpu""*' -and $line -like '*""button""*') { Start-Process taskmgr }
    }
}

try {
    while ($true) {
        $cpu = [int](Get-CimInstance Win32_Processor | Measure-Object LoadPercentage -Average).Average
        $farbe = if ($cpu -ge 80) { 'FF453A' } elseif ($cpu -ge 50) { 'FF9F0A' } else { '30D158' }
        $q = ""id=cpu&title=CPU&right=$cpu%25&icon=E9D9&color=$farbe&progress=$($cpu / 100)&btn=E9D9&detail=Knopf%20%3D%20Task-Manager""
        try { Invoke-RestMethod ""$api/show?$q"" | Out-Null } catch { }
        Start-Sleep -Seconds 3
    }
}
finally {
    try { Invoke-RestMethod ""$api/hide?id=cpu"" | Out-Null } catch { }
    Stop-Job $job -ErrorAction SilentlyContinue
}
";

        const string ExampleSh = @"#!/bin/sh
# Beispiel: zeigt die CPU-Last als Pille; Knopf öffnet den Systemmonitor
api=${INSEL_API:-http://localhost:7843}

# Ereignisse (Antippen, Knöpfe) im Hintergrund mitlesen
curl -sN ""$api/events"" | while read -r line; do
  case ""$line"" in
    *'""id"":""cpu""'*'""button""'*|*'""button""'*'""id"":""cpu""'*) (gnome-system-monitor || plasma-systemmonitor || xfce4-taskmanager) >/dev/null 2>&1 & ;;
  esac
done &
trap 'curl -s ""$api/hide?id=cpu"" >/dev/null; kill 0' EXIT INT TERM

prev=$(head -1 /proc/stat)
while true; do
  sleep 3
  cur=$(head -1 /proc/stat)
  cpu=$(printf '%s\n%s\n' ""$prev"" ""$cur"" | awk 'NR==1{for(i=2;i<=NF;i++)a+=$i; ai=$5} NR==2{for(i=2;i<=NF;i++)b+=$i; bi=$5; printf ""%d"", 100*((b-a)-(bi-ai))/(b-a)}')
  prev=$cur
  if [ ""$cpu"" -ge 80 ]; then c=FF453A; elif [ ""$cpu"" -ge 50 ]; then c=FF9F0A; else c=30D158; fi
  curl -s ""$api/show?id=cpu&title=CPU&right=$cpu%25&icon=E9D9&color=$c&progress=$(awk ""BEGIN{print $cpu/100}"")&btn=E9D9"" >/dev/null
done
";
    }
}
