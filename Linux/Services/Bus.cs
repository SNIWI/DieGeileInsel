using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>
    /// D-Bus über „busctl“ (Teil von systemd, bei praktisch allen Distributionen vorhanden – auch Bazzite, Fedora, Ubuntu, Arch).
    /// Ausgabe als JSON, Varianten werden zu einfachen Werten ausgepackt.
    /// </summary>
    public static class Bus
    {
        static bool? available;
        public static bool Available => available ?? true;

        /// <summary>Methode aufrufen; liefert das ausgepackte Ergebnis (Array der Rückgabewerte) oder null.</summary>
        public static async Task<JsonNode> CallAsync(bool system, string dest, string path, string iface, string method, params string[] args)
        {
            var all = new List<string> { system ? "--system" : "--user", "--json=short", "--timeout=3", "call", dest, path, iface, method };
            all.AddRange(args);
            var (ok, output) = await Proc.RunAsync("busctl", all.ToArray());
            if (output == null) { available = false; return null; }
            available = true;
            if (!ok || string.IsNullOrWhiteSpace(output)) return null;
            try { return Unwrap(JsonNode.Parse(output)); } catch { return null; }
        }

        /// <summary>Methode ohne Rückgabe aufrufen (Steuerbefehle).</summary>
        public static Task<(bool ok, string output)> SendAsync(bool system, string dest, string path, string iface, string method, params string[] args)
        {
            var all = new List<string> { system ? "--system" : "--user", "--timeout=3", "call", dest, path, iface, method };
            all.AddRange(args);
            return Proc.RunAsync("busctl", all.ToArray());
        }

        /// <summary>{"type":…,"data":…} rekursiv zu „data“ auspacken.</summary>
        public static JsonNode Unwrap(JsonNode n)
        {
            switch (n)
            {
                case JsonObject o when o.Count == 2 && o.ContainsKey("type") && o.ContainsKey("data"):
                    return Unwrap(o["data"]?.DeepClone());
                case JsonObject o:
                {
                    var r = new JsonObject();
                    foreach (var kv in o) r[kv.Key] = Unwrap(kv.Value?.DeepClone());
                    return r;
                }
                case JsonArray a:
                {
                    var r = new JsonArray();
                    foreach (var x in a) r.Add(Unwrap(x?.DeepClone()));
                    return r;
                }
                default:
                    return n?.DeepClone();
            }
        }

        public static string Str(JsonNode n)
        {
            try
            {
                if (n == null) return "";
                if (n is JsonArray a) return string.Join(", ", a.Select(Str).Where(s => s.Length > 0));
                return n.GetValue<object>()?.ToString() ?? "";
            }
            catch { return n?.ToString() ?? ""; }
        }

        public static long Long(JsonNode n)
        {
            try { return n == null ? 0 : n.GetValue<long>(); } catch { }
            try { return (long)n.GetValue<double>(); } catch { }
            return long.TryParse(Str(n), out var l) ? l : 0;
        }

        public static bool Bool(JsonNode n)
        {
            try { return n != null && n.GetValue<bool>(); } catch { return false; }
        }
    }

    /// <summary>Unterprozesse: einmalig ausführen oder dauerhaft Zeilen lesen.</summary>
    public static class Proc
    {
        /// <summary>Führt ein Programm aus. output == null heißt: Programm nicht gefunden.</summary>
        public static async Task<(bool ok, string output)> RunAsync(string file, params string[] args)
        {
            try
            {
                var psi = new ProcessStartInfo(file) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
                foreach (var a in args) psi.ArgumentList.Add(a);
                using var p = Process.Start(psi);
                var outTask = p.StandardOutput.ReadToEndAsync();
                var errTask = p.StandardError.ReadToEndAsync();
                var done = await Task.Run(() => p.WaitForExit(5000));
                if (!done) { try { p.Kill(true); } catch { } return (false, ""); }
                return (p.ExitCode == 0, await outTask);
            }
            catch (System.ComponentModel.Win32Exception) { return (false, null); }
            catch (Exception ex) { Program.Log(ex); return (false, ""); }
        }

        /// <summary>Startet ein Programm dauerhaft und meldet jede Zeile (im Hintergrund). Liefert null, wenn es fehlt.</summary>
        public static Process Watch(string file, Action<string> line, Action exited, params string[] args)
        {
            try
            {
                var psi = new ProcessStartInfo(file) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
                foreach (var a in args) psi.ArgumentList.Add(a);
                var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
                p.OutputDataReceived += (s, e) => { if (e.Data != null) line(e.Data); };
                p.ErrorDataReceived += (s, e) => { };
                p.Exited += (s, e) => exited?.Invoke();
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                AppDomain.CurrentDomain.ProcessExit += (s, e) => { try { if (!p.HasExited) p.Kill(); } catch { } };
                return p;
            }
            catch (System.ComponentModel.Win32Exception) { return null; }
            catch (Exception ex) { Program.Log(ex); return null; }
        }

        /// <summary>Adresse oder Datei mit dem Standardprogramm öffnen.</summary>
        public static void Open(string target)
        {
            if (string.IsNullOrWhiteSpace(target)) return;
            try
            {
                if (OperatingSystem.IsLinux())
                    Process.Start(new ProcessStartInfo("xdg-open") { ArgumentList = { target }, UseShellExecute = false, CreateNoWindow = true });
                else
                    Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        public static bool Exists(string file)
        {
            var path = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (var dir in path.Split(System.IO.Path.PathSeparator))
            {
                try { if (System.IO.File.Exists(System.IO.Path.Combine(dir, file))) return true; } catch { }
            }
            return false;
        }
    }
}
