using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace DynamicIsland
{
    // =====================================================================
    //  AirPods unter Linux: gleiche Klassen wie unter Windows, aber über BlueZ (Bluetooth-Pakete),
    //  MPRIS (Pause/Weiter) und pactl (Audioausgabe). Die Auswertung (AirPodsParser, AirPodsEngine)
    //  ist dieselbe Datei wie unter Windows.
    // =====================================================================

    /// <summary>Empfängt die Apple-Pakete der AirPods über BlueZ (Suche läuft über bluetoothctl).</summary>
    public sealed class AirPodsWatcher : IDisposable
    {
        Process scan;
        Timer poll;
        volatile bool disposed, busy;
        string lastLoggedHex = "";
        DateTime lastLogTime = DateTime.MinValue;
        readonly Dictionary<string, string> lastHex = new();

        public event Action<AirPodsStatus> StatusReceived;
        public event Action<string> Log;
        public int RssiThreshold { get; set; } = -65;

        public void Start()
        {
            if (disposed) return;
            try
            {
                if (!Proc.Exists("bluetoothctl")) { Log?.Invoke("bluetoothctl fehlt – AirPods-Pakete können nicht empfangen werden."); return; }
                var psi = new ProcessStartInfo("bluetoothctl") { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
                scan = Process.Start(psi);
                if (scan != null)
                {
                    scan.OutputDataReceived += (s, e) => { };
                    scan.BeginOutputReadLine();
                    scan.StandardInput.WriteLine("menu scan");
                    scan.StandardInput.WriteLine("transport le");
                    scan.StandardInput.WriteLine("duplicate-data on");
                    scan.StandardInput.WriteLine("back");
                    scan.StandardInput.WriteLine("scan on");
                    scan.StandardInput.Flush();
                }
                poll = new Timer(_ => _ = PollAsync(), null, 1000, 1000);
                Log?.Invoke("Bluetooth-Scan gestartet.");
            }
            catch (Exception ex) { Log?.Invoke($"Bluetooth-Scan konnte nicht starten ({ex.Message})."); }
        }

        public void Stop()
        {
            poll?.Dispose(); poll = null;
            try
            {
                if (scan != null && !scan.HasExited)
                {
                    scan.StandardInput.WriteLine("scan off");
                    scan.StandardInput.WriteLine("quit");
                    scan.StandardInput.Flush();
                    if (!scan.WaitForExit(1500)) scan.Kill();
                }
            }
            catch { }
            scan = null;
        }

        async Task PollAsync()
        {
            if (busy || disposed) return;
            busy = true;
            try
            {
                var res = await Bus.CallAsync(true, "org.bluez", "/", "org.freedesktop.DBus.ObjectManager", "GetManagedObjects");
                if ((res as JsonArray)?.FirstOrDefault() is not JsonObject objs) return;
                foreach (var kv in objs)
                {
                    if ((kv.Value as JsonObject)?["org.bluez.Device1"] is not JsonObject dev) continue;
                    var md = Bus.Unwrap(dev["ManufacturerData"]) as JsonObject;
                    if (md == null || !md.TryGetPropertyValue(AirPodsParser.AppleCompanyId.ToString(), out var apple)) continue;
                    var arr = Bus.Unwrap(apple) as JsonArray;
                    if (arr == null || arr.Count < 9) continue;
                    var bytes = arr.Select(n => (byte)Bus.Long(n)).ToArray();
                    string hex = Convert.ToHexString(bytes);
                    short rssi = (short)Bus.Long(dev["RSSI"]);
                    if (rssi == 0) continue;     // kein frisches Paket (nur gespeichertes Gerät)
                    lastHex[kv.Key] = hex;
                    var status = AirPodsParser.TryParse(bytes, rssi);
                    if (status == null) continue;
                    bool accepted = status.Rssi >= RssiThreshold;
                    LogThrottled(status, accepted);
                    if (accepted) StatusReceived?.Invoke(status);
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            finally { busy = false; }
        }

        void LogThrottled(AirPodsStatus s, bool accepted)
        {
            var now = DateTime.Now;
            if (s.RawHex == lastLoggedHex && (now - lastLogTime).TotalSeconds < 5) return;
            lastLoggedHex = s.RawHex;
            lastLogTime = now;
            Log?.Invoke($"{(accepted ? "✓" : "✗ zu weit")} {s.Model}  RSSI {s.Rssi}  L {s.Left.Battery?.ToString() ?? "–"}  R {s.Right.Battery?.ToString() ?? "–"}  Case {s.CaseBattery?.ToString() ?? "–"}  [{s.RawHex}]");
        }

        public void Dispose() { disposed = true; Stop(); }
    }

    /// <summary>Pausiert und startet Medien über MPRIS und merkt sich, was wir pausiert haben.</summary>
    public sealed class AirPodsMedia
    {
        readonly HashSet<string> pausedByUs = new();
        public DateTime PausedAt { get; private set; }
        public bool HasPaused => pausedByUs.Count > 0;

        static async Task<List<string>> PlayersAsync()
        {
            var res = await Bus.CallAsync(false, "org.freedesktop.DBus", "/org/freedesktop/DBus", "org.freedesktop.DBus", "ListNames");
            var arr = (res as JsonArray)?.FirstOrDefault() as JsonArray;
            return arr?.Select(n => n?.ToString()).Where(n => n != null && n.StartsWith("org.mpris.MediaPlayer2.")).ToList() ?? new List<string>();
        }

        public async Task<int> PauseAllPlayingAsync()
        {
            pausedByUs.Clear();
            foreach (var p in await PlayersAsync())
            {
                var (ok, st) = await Proc.RunAsync("busctl", "--user", "get-property", p, "/org/mpris/MediaPlayer2", "org.mpris.MediaPlayer2.Player", "PlaybackStatus");
                if (!ok || st == null || !st.Contains("Playing")) continue;
                var (ok2, _) = await Bus.SendAsync(false, p, "/org/mpris/MediaPlayer2", "org.mpris.MediaPlayer2.Player", "Pause");
                if (ok2) pausedByUs.Add(p);
            }
            if (pausedByUs.Count > 0) PausedAt = DateTime.Now;
            return pausedByUs.Count;
        }

        public async Task<int> ResumeAsync()
        {
            int n = 0;
            foreach (var p in pausedByUs.ToList())
            {
                var (ok, _) = await Bus.SendAsync(false, p, "/org/mpris/MediaPlayer2", "org.mpris.MediaPlayer2.Player", "Play");
                if (ok) n++;
            }
            pausedByUs.Clear();
            return n;
        }

        public void Forget() => pausedByUs.Clear();
    }

    public sealed record AirPodsEndpoint(string Id, string Name);

    /// <summary>Findet die AirPods als Audiogerät (PipeWire/PulseAudio) und macht sie zum Standard.</summary>
    public static class AirPodsAudio
    {
        static readonly string[] HandsFreeHints = { "Hands-Free", "Freisprech", "Headset", "handsfree", "headset_head_unit", "hfp", "hsp" };
        static string defaultSink;

        static async Task<List<(string id, string name)>> SinksAsync()
        {
            var list = new List<(string, string)>();
            var (ok, json) = await Proc.RunAsync("pactl", "--format=json", "list", "sinks");
            if (!ok || string.IsNullOrWhiteSpace(json)) return list;
            try
            {
                foreach (var d in JsonNode.Parse(json) as JsonArray ?? new JsonArray())
                    list.Add((d?["name"]?.ToString() ?? "", d?["description"]?.ToString() ?? ""));
            }
            catch { }
            var (ok2, def) = await Proc.RunAsync("pactl", "get-default-sink");
            if (ok2 && def != null) defaultSink = def.Trim();
            return list;
        }

        public static async Task<AirPodsEndpoint> FindAsync(string filter)
        {
            if (string.IsNullOrWhiteSpace(filter)) return null;
            AirPodsEndpoint fallback = null;
            foreach (var (id, name) in await SinksAsync())
            {
                if (name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                bool hf = HandsFreeHints.Any(h => (name + " " + id).IndexOf(h, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!hf) return new AirPodsEndpoint(id, name);
                fallback ??= new AirPodsEndpoint(id, name);
            }
            return fallback;
        }

        public static bool IsDefault(string id) => string.Equals(defaultSink, id, StringComparison.OrdinalIgnoreCase);

        public static async Task<bool> DefaultMatchesAsync(string filter)
        {
            var sinks = await SinksAsync();
            var d = sinks.FirstOrDefault(x => x.id == defaultSink);
            return d.name != null && d.name.IndexOf(filter ?? "\u0001", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool SetDefault(string id, bool includeCommunications)
        {
            try
            {
                var p = Process.Start(new ProcessStartInfo("pactl", "set-default-sink " + id) { UseShellExecute = false, CreateNoWindow = true });
                p?.WaitForExit(2000);
                bool ok = p != null && p.ExitCode == 0;
                if (ok) defaultSink = id;
                return ok;
            }
            catch { return false; }
        }
    }

}
