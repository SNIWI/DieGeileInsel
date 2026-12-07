using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace DynamicIsland
{
    // =====================================================================
    //  AirPods unter macOS: gleiche Klassen wie unter Windows und Linux. Pakete der AirPods über CoreBluetooth,
    //  Pause/Weiter über die Medien-Steuerung, Audioausgabe über CoreAudio, Geräuschkontrolle über IOBluetooth.
    //  Die Auswertung (AirPodsParser, AirPodsEngine) ist dieselbe Datei wie unter Windows.
    // =====================================================================

    /// <summary>Empfängt die Apple-Werbepakete (Akku, Ohr, Case) über CoreBluetooth.</summary>
    public sealed unsafe class AirPodsWatcher : IDisposable
    {
        static AirPodsWatcher current;
        IntPtr manager, del;
        volatile bool disposed;
        string lastLoggedHex = "";
        DateTime lastLogTime = DateTime.MinValue;

        public event Action<AirPodsStatus> StatusReceived;
        public event Action<string> Log;
        public int RssiThreshold { get; set; } = -65;

        public void Start()
        {
            if (disposed || manager != IntPtr.Zero) return;
            try
            {
                if (!ObjC.Load("CoreBluetooth")) { Log?.Invoke("CoreBluetooth nicht verfügbar."); return; }
                current = this;
                Dispatcher.UIThread.Invoke(() =>
                {
                    delegate* unmanaged<IntPtr, IntPtr, IntPtr, void> state = &DidUpdateState;
                    delegate* unmanaged<IntPtr, IntPtr, IntPtr, IntPtr, IntPtr, IntPtr, void> found = &DidDiscover;
                    var cls = ObjC.MakeClass("InselBleDelegate", "NSObject", new[] { "CBCentralManagerDelegate" },
                        ("centralManagerDidUpdateState:", (IntPtr)state, "v@:@"),
                        ("centralManager:didDiscoverPeripheral:advertisementData:RSSI:", (IntPtr)found, "v@:@@@@"));
                    del = ObjC.Call(ObjC.Call(cls, "alloc"), "init");
                    manager = ObjC.Send(ObjC.Call("CBCentralManager", "alloc"), ObjC.Sel("initWithDelegate:queue:"), del, IntPtr.Zero);
                });
                Log?.Invoke("Bluetooth-Suche über CoreBluetooth gestartet.");
            }
            catch (Exception ex) { Log?.Invoke($"Bluetooth-Suche konnte nicht starten ({ex.Message})."); }
        }

        public void Stop()
        {
            var m = manager;
            manager = IntPtr.Zero;
            if (m != IntPtr.Zero)
                try { Dispatcher.UIThread.Invoke(() => { ObjC.Call(m, "stopScan"); ObjC.Release(m); }); } catch { }
        }

        [UnmanagedCallersOnly]
        static void DidUpdateState(IntPtr self, IntPtr sel, IntPtr central)
        {
            try
            {
                long st = ObjC.Long(central, "state");
                if (st == 5)   // CBManagerStatePoweredOn
                {
                    var opts = ObjC.Dict(("kCBScanOptionAllowDuplicates", ObjC.NumB(true)));
                    ObjC.Send(central, ObjC.Sel("scanForPeripheralsWithServices:options:"), IntPtr.Zero, opts);
                }
                else if (st == 3 || st == 4) current?.Log?.Invoke(st == 3 ? "Keine Erlaubnis für Bluetooth (Systemeinstellungen → Datenschutz → Bluetooth)." : "Bluetooth ist aus.");
            }
            catch { }
        }

        [UnmanagedCallersOnly]
        static void DidDiscover(IntPtr self, IntPtr sel, IntPtr central, IntPtr peripheral, IntPtr adv, IntPtr rssi)
        {
            try
            {
                var w = current;
                if (w == null || w.disposed) return;
                var md = ObjC.Bytes(ObjC.Get(adv, "kCBAdvDataManufacturerData"));
                if (md == null || md.Length < 11) return;
                if ((md[0] | md[1] << 8) != AirPodsParser.AppleCompanyId) return;
                var bytes = md.Skip(2).ToArray();      // wie BlueZ: ohne Firmenkennung
                short r = (short)ObjC.NumLong(rssi);
                if (r == 0 || r == 127) return;
                var status = AirPodsParser.TryParse(bytes, r);
                if (status == null) return;
                bool accepted = status.Rssi >= w.RssiThreshold;
                w.LogThrottled(status, accepted);
                if (accepted) w.StatusReceived?.Invoke(status);
            }
            catch { }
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

    /// <summary>Pausiert und startet Medien (Spotify, Musik, andere Player über media-control) und merkt sich, was wir pausiert haben.</summary>
    public sealed class AirPodsMedia
    {
        readonly HashSet<string> pausedByUs = new();
        public DateTime PausedAt { get; private set; }
        public bool HasPaused => pausedByUs.Count > 0;

        public async Task<int> PauseAllPlayingAsync()
        {
            pausedByUs.Clear();
            foreach (var app in new[] { "Spotify", "Music" })
            {
                var (ok, st) = await MacScript.RunAsync($"if application \"{app}\" is running then tell application \"{app}\" to return player state as string");
                if (!ok || st?.Trim() != "playing") continue;
                await MacScript.RunAsync($"tell application \"{app}\" to pause");
                pausedByUs.Add(app);
            }
            if (Proc.Exists("media-control"))
            {
                var (ok, json) = await Proc.RunAsync("media-control", "get");
                if (ok && json != null && json.Contains("\"playing\":true") && !json.Contains("com.spotify.client") && !json.Contains("com.apple.Music"))
                {
                    await Proc.RunAsync("media-control", "pause");
                    pausedByUs.Add("media-control");
                }
            }
            if (pausedByUs.Count > 0) PausedAt = DateTime.Now;
            return pausedByUs.Count;
        }

        public async Task<int> ResumeAsync()
        {
            int n = 0;
            foreach (var p in pausedByUs.ToList())
            {
                bool ok = p == "media-control"
                    ? (await Proc.RunAsync("media-control", "play")).ok
                    : (await MacScript.RunAsync($"tell application \"{p}\" to play")).ok;
                if (ok) n++;
            }
            pausedByUs.Clear();
            return n;
        }

        public void Forget() => pausedByUs.Clear();
    }

    public sealed record AirPodsEndpoint(string Id, string Name);

    /// <summary>Findet die AirPods als Audiogerät (CoreAudio) und macht sie zum Standard.</summary>
    public static class AirPodsAudio
    {
        public static Task<AirPodsEndpoint> FindAsync(string filter)
        {
            if (string.IsNullOrWhiteSpace(filter)) return Task.FromResult<AirPodsEndpoint>(null);
            var d = CoreAudio.Devices().FirstOrDefault(x => x.Output && x.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
            return Task.FromResult(d == null ? null : new AirPodsEndpoint(d.Id.ToString(), d.Name));
        }

        public static bool IsDefault(string id) => CoreAudio.DefaultOutput.ToString() == id;

        public static Task<bool> DefaultMatchesAsync(string filter)
        {
            uint o = CoreAudio.DefaultOutput;
            var d = CoreAudio.Devices().FirstOrDefault(x => x.Id == o);
            return Task.FromResult(d != null && d.Name.IndexOf(filter ?? "\u0001", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        public static bool SetDefault(string id, bool includeCommunications)
        {
            if (!uint.TryParse(id, out uint dev)) return false;
            bool ok = CoreAudio.SetDefault(dev, false);
            if (includeCommunications)
            {
                var inDev = CoreAudio.Devices().FirstOrDefault(x => x.Input && x.Uid != null && CoreAudio.Devices().Any(o => o.Id == dev && o.Uid != null && x.Uid.StartsWith(o.Uid.Split(':')[0])));
                if (inDev != null) CoreAudio.SetDefault(inDev.Id, true);
            }
            return ok;
        }
    }

    /// <summary>
    /// Direkter Draht zu den AirPods: Apples AAP-Protokoll auf L2CAP PSM 0x1001, unter macOS über IOBluetooth.
    /// Pakete und Auswertung wie in der Windows- und Linux-Fassung. macOS selbst steuert die AirPods ebenfalls;
    /// lehnt das System einen zweiten Kanal ab, bleibt die Geräuschkontrolle im Kontrollzentrum.
    /// </summary>
    public sealed class AapLink : IDisposable
    {
        public enum LinkState { Off, NoService, NoAirPods, Busy, Connecting, Connected, Failed }

        static readonly byte[] Handshake = { 0x00, 0x00, 0x04, 0x00, 0x01, 0x00, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };
        static readonly byte[] FeatureFlags = { 0x04, 0x00, 0x04, 0x00, 0x4D, 0x00, 0xFF, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };
        static readonly byte[] RequestNotifications = { 0x04, 0x00, 0x04, 0x00, 0x0F, 0x00, 0xFF, 0xFF, 0xFF, 0xFF };
        static byte[] Setting(byte id, byte value) => new byte[] { 0x04, 0x00, 0x04, 0x00, 0x09, 0x00, id, value, 0x00, 0x00, 0x00 };

        public const byte ModeOff = 1, ModeAnc = 2, ModeTransparency = 3, ModeAdaptive = 4;
        const byte ListeningModeId = 0x0D, ConversationId = 0x28, AllowOffId = 0x34;
        const ushort PSM_AAP = 0x1001;

        static AapLink current;
        readonly Settings s;
        readonly Dispatcher ui;
        CancellationTokenSource life;
        IntPtr channel, del;
        TaskCompletionSource<bool> firstPacket, closed;
        DateTime readyAt = DateTime.MaxValue;

        public LinkState State { get; private set; } = LinkState.Off;
        public string StateText { get; private set; } = "Aus";
        public bool Connected => State == LinkState.Connected;

        public int? Left, Right, Case, Single;
        public bool LeftCharging, RightCharging, CaseCharging;
        public DateTime BatteryAt = DateTime.MinValue;
        public byte? ListeningMode;
        public bool? Conversation;
        public int PrimaryEar = -1, SecondaryEar = -1;
        public DateTime EarAt = DateTime.MinValue;

        public event Action Changed;
        public event Action EarChanged;
        public event Action<string> Log;

        public AapLink(Settings settings, Dispatcher dispatcher) { s = settings; ui = dispatcher ?? Dispatcher.UIThread; }

        public int InEarCount => (PrimaryEar == 0 ? 1 : 0) + (SecondaryEar == 0 ? 1 : 0);
        public bool HasBattery => (DateTime.Now - BatteryAt).TotalMinutes < 5 && (Left.HasValue || Right.HasValue || Single.HasValue);

        public void Start()
        {
            if (life != null) return;
            if (!ObjC.Load("IOBluetooth")) { SetState(LinkState.NoService, "IOBluetooth nicht verfügbar"); return; }
            current = this;
            life = new CancellationTokenSource();
            var token = life.Token;
            Task.Run(() => LoopAsync(token));
        }

        public void Stop()
        {
            life?.Cancel();
            life = null;
            CloseChannel();
            SetState(LinkState.Off, "Aus");
        }

        async Task LoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try { await RunOnceAsync(ct); }
                catch (OperationCanceledException) { }
                catch (Exception ex) { Program.Log(ex); SetState(LinkState.Failed, "Fehler: " + ex.Message); }
                CloseChannel();
                if (State == LinkState.Connected) SetState(LinkState.Failed, "Verbindung getrennt");
                try { await Task.Delay(TimeSpan.FromSeconds(State == LinkState.Busy ? 30 : 10), ct); }
                catch (OperationCanceledException) { return; }
            }
        }

        async Task RunOnceAsync(CancellationToken ct)
        {
            string want = string.IsNullOrWhiteSpace(s.AirPodsNameFilter) ? "AirPods" : s.AirPodsNameFilter;
            IntPtr device = IntPtr.Zero; bool connected = false;
            await ui.InvokeAsync(() => ObjC.Pool(() =>
            {
                foreach (var d in ObjC.Items(ObjC.Call("IOBluetoothDevice", "pairedDevices")))
                {
                    var n = ObjC.ToStr(ObjC.Call(d, "name")) ?? "";
                    if (n.IndexOf(want, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    bool c = ObjC.Bool(d, "isConnected");
                    if (device == IntPtr.Zero || c) { device = ObjC.Retain(d); connected = c; }
                    if (c) break;
                }
            }));
            if (device == IntPtr.Zero) { SetState(LinkState.NoAirPods, "Keine gekoppelten AirPods gefunden"); return; }
            try
            {
                if (!connected) { SetState(LinkState.NoAirPods, "AirPods nicht mit dem Mac verbunden"); return; }
                SetState(LinkState.Connecting, "Verbinde mit den AirPods …");
                firstPacket = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                closed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                int rc = -1;
                await ui.InvokeAsync(() =>
                {
                    EnsureDelegate();
                    IntPtr ch = IntPtr.Zero;
                    unsafe { rc = ObjC.SendOpen(device, ObjC.Sel("openL2CAPChannelSync:withPSM:delegate:"), &ch, PSM_AAP, del); }
                    if (rc == 0 && ch != IntPtr.Zero) channel = ObjC.Retain(ch);
                });
                if (rc != 0 || channel == IntPtr.Zero)
                {
                    SetState(LinkState.Busy, "macOS nutzt den AirPods-Kanal selbst (Geräuschkontrolle im Kontrollzentrum)");
                    return;
                }
                Write(Handshake);
                var first = await Task.WhenAny(firstPacket.Task, Task.Delay(10000, ct));
                if (first != firstPacket.Task) { SetState(LinkState.Failed, "AirPods antworten nicht"); return; }
                await Task.Delay(100, ct);
                Write(FeatureFlags);
                Write(RequestNotifications);
                readyAt = DateTime.Now.AddSeconds(2);
                SetState(LinkState.Connected, "Verbunden – Steuerung aktiv");
                await Task.Delay(1000, ct);
                Write(Setting(AllowOffId, 0x01));
                await Task.WhenAny(closed.Task, Task.Delay(Timeout.Infinite, ct));
            }
            finally { ObjC.Release(device); }
        }

        unsafe void EnsureDelegate()
        {
            if (del != IntPtr.Zero) return;
            delegate* unmanaged<IntPtr, IntPtr, IntPtr, IntPtr, nuint, void> data = &OnData;
            delegate* unmanaged<IntPtr, IntPtr, IntPtr, void> close = &OnClosed;
            var cls = ObjC.MakeClass("InselAapDelegate", "NSObject", new[] { "IOBluetoothL2CAPChannelDelegate" },
                ("l2capChannelData:data:length:", (IntPtr)data, "v@:@^vQ"),
                ("l2capChannelClosed:", (IntPtr)close, "v@:@"));
            del = ObjC.Call(ObjC.Call(cls, "alloc"), "init");
        }

        [UnmanagedCallersOnly]
        static void OnData(IntPtr self, IntPtr sel, IntPtr ch, IntPtr data, nuint len)
        {
            try
            {
                var me = current;
                if (me == null || data == IntPtr.Zero || len == 0) return;
                var p = new byte[(int)len];
                Marshal.Copy(data, p, 0, p.Length);
                me.firstPacket?.TrySetResult(true);
                me.Handle(p);
            }
            catch { }
        }

        [UnmanagedCallersOnly]
        static void OnClosed(IntPtr self, IntPtr sel, IntPtr ch)
        {
            try { current?.closed?.TrySetResult(true); } catch { }
        }

        void Write(byte[] packet)
        {
            var ch = channel;
            if (ch == IntPtr.Zero) throw new IOException("Kanal geschlossen");
            int rc = 0;
            ui.Invoke(() => { unsafe { fixed (byte* p = packet) rc = ObjC.SendWrite(ch, ObjC.Sel("writeSync:length:"), p, (ushort)packet.Length); } });
            if (rc != 0) throw new IOException("Senden fehlgeschlagen (Fehler " + rc + ")");
        }

        void CloseChannel()
        {
            var ch = channel;
            channel = IntPtr.Zero;
            readyAt = DateTime.MaxValue;
            if (ch != IntPtr.Zero)
                try { ui.Invoke(() => { ObjC.Call(ch, "closeChannel"); ObjC.Release(ch); }); } catch { }
        }

        void Handle(byte[] p)
        {
            if (p.Length < 6 || p[0] != 0x04 || p[1] != 0x00 || p[2] != 0x04 || p[3] != 0x00) return;
            int op = p[4] | (p[5] << 8);
            bool changed = false, ear = false;
            switch (op)
            {
                case 0x04:
                    if (p.Length < 7) break;
                    int count = p[6];
                    for (int i = 0; i < count && 7 + i * 5 + 3 < p.Length; i++)
                    {
                        int o = 7 + i * 5;
                        byte type = p[o], level = p[o + 2], status = p[o + 3];
                        if (status == 0x03 || status == 0x04 || level > 100) continue;
                        bool charging = status == 0x01;
                        switch (type)
                        {
                            case 0x01: Single = level; LeftCharging = charging; break;
                            case 0x02: Right = level; RightCharging = charging; break;
                            case 0x04: Left = level; LeftCharging = charging; break;
                            case 0x08: if (level > 0 || charging) { Case = level; CaseCharging = charging; } break;
                        }
                    }
                    BatteryAt = DateTime.Now;
                    changed = true;
                    break;
                case 0x06:
                    if (p.Length < 8) break;
                    int a = p[6] == 0x04 ? PrimaryEar : p[6];
                    int b = p[7] == 0x04 ? SecondaryEar : p[7];
                    if (a != PrimaryEar || b != SecondaryEar)
                    {
                        PrimaryEar = a; SecondaryEar = b; EarAt = DateTime.Now;
                        ear = changed = true;
                    }
                    break;
                case 0x09:
                    if (p.Length < 8) break;
                    if (p[6] == ListeningModeId) { ListeningMode = p[7]; changed = true; }
                    else if (p[6] == ConversationId) { Conversation = p[7] == 0x01; changed = true; }
                    break;
            }
            if (changed || ear)
                ui.Post(() =>
                {
                    if (ear) EarChanged?.Invoke();
                    if (changed) Changed?.Invoke();
                });
        }

        public Task SetListeningModeAsync(byte mode)
        {
            ListeningMode = mode;
            Changed?.Invoke();
            return SendSettingAsync(Setting(ListeningModeId, mode));
        }

        public Task SetConversationAsync(bool on)
        {
            Conversation = on;
            Changed?.Invoke();
            return SendSettingAsync(Setting(ConversationId, on ? (byte)0x01 : (byte)0x02));
        }

        async Task SendSettingAsync(byte[] packet)
        {
            if (!Connected || channel == IntPtr.Zero) return;
            try
            {
                var wait = readyAt - DateTime.Now;
                if (wait > TimeSpan.Zero && wait < TimeSpan.FromSeconds(3)) await Task.Delay(wait);
                await Task.Run(() => Write(packet));
                await Task.Delay(80);
                await Task.Run(() => Write(packet));
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Andere Programme mit dem AirPods-Kanal beenden (unter macOS keine bekannten Helfer).</summary>
        public static bool CloseWPodsApp() => false;

        /// <summary>Unter macOS braucht es keinen Zusatzdienst.</summary>
        public static bool ServiceInstalled() => true;

        void SetState(LinkState st, string text)
        {
            bool diff = st != State || text != StateText;
            State = st;
            StateText = text;
            if (diff) ui.Post(() => { Log?.Invoke("AAP: " + text); Changed?.Invoke(); });
        }

        public void Dispose() => Stop();
    }

    /// <summary>AppleScript ausführen (Spotify, Musik). macOS fragt beim ersten Mal nach der Erlaubnis „Automation“.</summary>
    public static class MacScript
    {
        public static Task<(bool ok, string output)> RunAsync(string script) => Proc.RunAsync("/usr/bin/osascript", "-e", script);
    }

    /// <summary>Logitech-Akkus unter macOS: per Bluetooth verbundene Logitech-Geräte melden den Akku an macOS.</summary>
    public static class LogitechSysfs
    {
        public static List<LogiDevice> Scan()
        {
            var list = new List<LogiDevice>();
            try
            {
                MacBt.Refresh().Wait(3000);
                foreach (var d in MacBt.Devices.Where(d => d.Connected && d.Battery.HasValue))
                {
                    string n = d.Name ?? "";
                    bool logi = n.StartsWith("MX ", StringComparison.OrdinalIgnoreCase) || n.IndexOf("Logi", StringComparison.OrdinalIgnoreCase) >= 0
                                || n.StartsWith("ERGO", StringComparison.OrdinalIgnoreCase) || n.StartsWith("POP ", StringComparison.OrdinalIgnoreCase)
                                || n.StartsWith("Pebble", StringComparison.OrdinalIgnoreCase) || n.StartsWith("Lift", StringComparison.OrdinalIgnoreCase);
                    if (!logi) continue;
                    string low = n.ToLowerInvariant();
                    int kind = low.Contains("key") || low.Contains("keyboard") || d.Kind == "Keyboard" ? 0 : low.Contains("ergo m575") || low.Contains("mx ergo") ? 5 : 3;
                    list.Add(new LogiDevice { Key = d.Address ?? n, Name = n, Kind = kind, Percent = d.Battery.Value });
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return list.OrderBy(d => d.IsKeyboard ? 1 : 0).ToList();
        }
    }
}
