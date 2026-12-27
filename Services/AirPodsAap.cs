using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32.SafeHandles;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace DynamicIsland
{
    /// <summary>
    /// Draht zu den AirPods, auf zwei Wegen:
    /// 1. Zusammen mit wair-pods (Standard): Die App läuft weiter, die Island liest ihren Stand (WairPods.cs) und schaltet
    ///    die Geräuschkontrolle über sie um. State = Shared.
    /// 2. Direkt (Apples AAP-Protokoll auf L2CAP PSM 0x1001): Windows lässt normale Apps diesen Kanal nicht öffnen; der Dienst
    ///    von wair-pods bzw. WPods kann es und reicht ihn über die Named Pipe \\.\pipe\WPods.Aap weiter. State = Connected.
    ///    Den Kanal kann immer nur ein Programm halten – darum nur, wenn wair-pods nicht läuft.
    /// Damit kann die Island Geräuschkontrolle (Aus/ANC/Transparenz/Adaptiv) und Konversationserkennung umschalten
    /// und bekommt genaue Akkuwerte (1 %) und eine schnelle Ohrerkennung.
    ///
    /// Pipe-Vertrag (aus WPods.Service/Protocol.cs): App → Dienst zuerst "AP" + u64 Bluetooth-Adresse;
    /// Dienst → App 0x02 + u32 Fehler (0 offen, 1167 keine Verbindung, 170 schon offen, 1225 abgelehnt, 121 Zeitüberschreitung).
    /// Danach: App → Dienst ein AAP-Paket pro Nachricht; Dienst → App 0x00 + Paket, 0x01 + u32 = Kanal zu.
    /// </summary>
    public sealed class AapLink : IDisposable
    {
        public enum LinkState { Off, NoService, NoAirPods, Busy, Connecting, Connected, Failed, Shared }

        // ---------------- AAP-Pakete (LibrePods-Dokumentation / WPods) ----------------
        static readonly byte[] Handshake = { 0x00, 0x00, 0x04, 0x00, 0x01, 0x00, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };
        static readonly byte[] FeatureFlags = { 0x04, 0x00, 0x04, 0x00, 0x4D, 0x00, 0xFF, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };
        static readonly byte[] RequestNotifications = { 0x04, 0x00, 0x04, 0x00, 0x0F, 0x00, 0xFF, 0xFF, 0xFF, 0xFF };
        // Die Lautstärke der Hinweistöne trägt hinter dem Wert noch 0x50, alle anderen Einstellungen Nullen
        static byte[] Setting(byte id, byte value) => new byte[] { 0x04, 0x00, 0x04, 0x00, 0x09, 0x00, id, value, id == ToneId ? (byte)0x50 : (byte)0x00, 0x00, 0x00 };

        public const byte ModeOff = 1, ModeAnc = 2, ModeTransparency = 3, ModeAdaptive = 4;
        const byte ListeningModeId = 0x0D, ConversationId = 0x28, AllowOffId = 0x34;
        /// <summary>Weitere Einstellungen der AirPods (Nummern aus der LibrePods-Dokumentation). Schalter: 1 an, 2 aus.</summary>
        public const byte MicId = 0x01, EarId = 0x0A, PressId = 0x17, HoldId = 0x18, CycleId = 0x1A, OneBudId = 0x1B, ToneId = 0x1F, PersonalId = 0x26, StrengthId = 0x2E;
        readonly byte?[] values = new byte?[256];

        const string PipePath = @"\\.\pipe\WPods.Aap";
        const uint PipeAccess = 0x00100183;      // Lesen/Schreiben + Attribute + SYNCHRONIZE (genau das, was die Pipe-ACL erlaubt)
        const uint OpenExisting = 3;
        const uint PipeFlags = 0x40000000 | 0x00100000 | 0x00010000; // OVERLAPPED | SECURITY_SQOS_PRESENT | SECURITY_IDENTIFICATION

        [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafePipeHandle CreateFile(string path, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);

        [DllImport("kernel32.dll", EntryPoint = "WaitNamedPipeW", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool WaitNamedPipe(string name, uint timeoutMs);

        readonly Settings s;
        readonly Dispatcher ui;
        readonly SemaphoreSlim writeLock = new SemaphoreSlim(1, 1);
        CancellationTokenSource life;
        NamedPipeClientStream pipe;
        TaskCompletionSource<bool> firstPacket;
        DateTime readyAt = DateTime.MaxValue;

        public LinkState State { get; private set; } = LinkState.Off;
        public string StateText { get; private set; } = "Aus";
        /// <summary>Stand und Geräuschkontrolle sind da (egal auf welchem Weg).</summary>
        public bool Connected => State == LinkState.Connected || State == LinkState.Shared;
        /// <summary>Eigener Kanal: Konversation, Lautstärke und Bedienung am Stiel sind einstellbar.</summary>
        public bool Full => State == LinkState.Connected;
        /// <summary>wair-pods läuft und hält den Kanal; die Island liest mit.</summary>
        public bool Shared => State == LinkState.Shared;
        /// <summary>Modell, wenn der Kanal es meldet (sonst null).</summary>
        public string Model { get; private set; }
        public PodCan Can => PodModels.Of(Model);

        // Zustand der AirPods (vom Kanal)
        public int? Left, Right, Case, Single;
        public bool LeftCharging, RightCharging, CaseCharging;
        public DateTime BatteryAt = DateTime.MinValue;
        public byte? ListeningMode;
        public bool? Conversation;
        public int PrimaryEar = -1, SecondaryEar = -1;   // 0 im Ohr, 1 draußen, 2 im Case, 3 getrennt
        public DateTime EarAt = DateTime.MinValue;

        public event Action Changed;      // irgendetwas Sichtbares
        public event Action EarChanged;   // Ohrstatus (für Auto-Pause)
        public event Action<byte> ModeSwitched;   // Geräuschkontrolle außerhalb der Island umgeschaltet (Stiel, Tastenkürzel, iPhone)
        public event Action<string> Log;

        public AapLink(Settings settings, Dispatcher dispatcher)
        {
            s = settings;
            ui = dispatcher;
        }

        public int InEarCount => (PrimaryEar == 0 ? 1 : 0) + (SecondaryEar == 0 ? 1 : 0);
        public bool HasBattery => (DateTime.Now - BatteryAt).TotalMinutes < 5 && (Left.HasValue || Right.HasValue || Single.HasValue);

        public void Start()
        {
            if (life != null) return;
            life = new CancellationTokenSource();
            var token = life.Token;
            Task.Run(() => LoopAsync(token));
        }

        public void Stop()
        {
            life?.Cancel();
            life = null;
            ClosePipe();
            Forget();
            SetState(LinkState.Off, "Aus");
        }

        /// <summary>Verbindung weg: nichts Altes weiter anzeigen.</summary>
        void Forget()
        {
            Left = Right = Case = Single = null;
            LeftCharging = RightCharging = CaseCharging = false;
            BatteryAt = DateTime.MinValue;
            ListeningMode = null; Conversation = null;
            PrimaryEar = SecondaryEar = -1;
            primaryLeft = null;
            Array.Clear(values, 0, values.Length);
        }

        // ------------------------------------------------------------------
        //  Zusammen mit wair-pods
        // ------------------------------------------------------------------

        /// <summary>Soll wair-pods den Kanal behalten? Nur mit „Insel übernimmt“ nicht.</summary>
        bool Together => !s.AirPodsTakeOver && WairPods.Running;

        async Task FollowWairAsync(CancellationToken ct)
        {
            var file = WairPods.StateFile;
            var seen = DateTime.MinValue;
            bool first = true;
            while (!ct.IsCancellationRequested && Together)
            {
                DateTime at;
                try { at = File.GetLastWriteTimeUtc(file); } catch { at = seen; }
                if (at != seen)
                {
                    string text = null;
                    try { using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); using var rd = new StreamReader(fs); text = await rd.ReadToEndAsync(); }
                    catch (IOException) { }                 // wird gerade ersetzt → beim nächsten Mal
                    catch (UnauthorizedAccessException) { }
                    var st = text == null ? null : WairState.Parse(text);
                    if (st != null) { seen = at; Take(st, first); first = false; }
                }
                await Task.Delay(700, ct);
            }
            if (!ct.IsCancellationRequested) { Forget(); SetState(LinkState.Connecting, "Verbinde mit den AirPods …"); }
        }

        void Take(WairState st, bool first)
        {
            if (!st.Connected) { Forget(); SetState(LinkState.NoAirPods, "AirPods nicht mit dem PC verbunden"); return; }
            Model = st.Model ?? Model;
            Left = st.Left; Right = st.Right; Case = st.Case; Single = st.Single;
            LeftCharging = st.LeftCharging || st.SingleCharging; RightCharging = st.RightCharging; CaseCharging = st.CaseCharging;
            BatteryAt = DateTime.Now;
            var mode = st.Mode;
            bool switched = !first && mode.HasValue && ListeningMode.HasValue && mode != ListeningMode && DateTime.Now >= ownSwitchUntil;
            // kurz nach dem eigenen Umschalten steht in der Datei noch der alte Modus → nicht zurückspringen
            if (DateTime.Now >= ownSwitchUntil || mode == ListeningMode) ListeningMode = mode;
            primaryLeft = true;
            int a = st.LeftInEar == true ? 0 : st.LeftInEar == false ? 1 : -1, b = st.RightInEar == true ? 0 : st.RightInEar == false ? 1 : -1;
            bool ear = a != PrimaryEar || b != SecondaryEar;
            PrimaryEar = a; SecondaryEar = b;
            if (ear) EarAt = DateTime.Now;
            SetState(LinkState.Shared, "Zusammen mit wair-pods");
            ui.InvokeAsync(() =>
            {
                if (ear) EarChanged?.Invoke();
                Changed?.Invoke();
                if (switched) ModeSwitched?.Invoke(mode.Value);
            });
        }

        DateTime ownSwitchUntil;
        bool? primaryLeft;   // welcher AirPod ist der „erste“ in den Ohr-Meldungen (null = unbekannt)

        /// <summary>Steckt dieser AirPod im Ohr? null = die AirPods sagen nicht, welcher es ist.</summary>
        public bool? InEar(bool left)
        {
            if (PrimaryEar < 0 || primaryLeft == null) return null;
            return (left == primaryLeft.Value ? PrimaryEar : SecondaryEar) == 0;
        }

        // ------------------------------------------------------------------
        //  Verbindung
        // ------------------------------------------------------------------
        async Task LoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try { await RunOnceAsync(ct); }
                catch (OperationCanceledException) { }
                catch (Exception ex) { Program.Log(ex); SetState(LinkState.Failed, "Fehler: " + ex.Message); }
                ClosePipe();
                if (State == LinkState.Connected) { Forget(); SetState(LinkState.Failed, "Verbindung getrennt"); }
                double wait = Together || State == LinkState.Connecting ? 0.5 : State == LinkState.Busy ? 15 : 8;
                try { await Task.Delay(TimeSpan.FromSeconds(wait), ct); }
                catch (OperationCanceledException) { return; }
            }
        }

        async Task RunOnceAsync(CancellationToken ct)
        {
            if (Together) { await FollowWairAsync(ct); return; }
            if (WairPods.Faked) { await PretendAsync(ct); return; }
            ulong address = await FindAddressAsync(s.AirPodsNameFilter);
            if (address == 0) { SetState(LinkState.NoAirPods, "Keine gekoppelten AirPods gefunden"); return; }

            var h = CreateFile(PipePath, PipeAccess, 0, IntPtr.Zero, OpenExisting, PipeFlags, IntPtr.Zero);
            int err = h.IsInvalid ? Marshal.GetLastWin32Error() : 0;
            if (err == 231 && WaitNamedPipe(PipePath, 2000))
            {
                h.Dispose();
                h = CreateFile(PipePath, PipeAccess, 0, IntPtr.Zero, OpenExisting, PipeFlags, IntPtr.Zero);
                err = h.IsInvalid ? Marshal.GetLastWin32Error() : 0;
            }
            if (err != 0)
            {
                h.Dispose();
                SetState(LinkState.NoService, err == 2 ? "wair-pods ist nicht installiert oder der Dienst läuft nicht" : "Dienst von wair-pods nicht erreichbar (Fehler " + err + ")");
                return;
            }

            pipe = new NamedPipeClientStream(PipeDirection.InOut, true, true, h);
            pipe.ReadMode = PipeTransmissionMode.Message;
            SetState(LinkState.Connecting, "Verbinde mit den AirPods …");

            var hello = new byte[10];
            hello[0] = (byte)'A';
            hello[1] = (byte)'P';
            BitConverter.GetBytes(address).CopyTo(hello, 2);
            await pipe.WriteAsync(hello, 0, hello.Length, ct);

            var buf = new byte[2048];
            int n;
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                n = await ReadMessageAsync(buf, timeout.Token);
            }
            int result = n == 5 && buf[0] == 0x02 ? BitConverter.ToInt32(buf, 1) : -1;
            if (result != 0)
            {
                switch (result)
                {
                    case 170: SetState(LinkState.Busy, "wair-pods nutzt die AirPods gerade"); break;
                    case 1167: SetState(LinkState.NoAirPods, "AirPods nicht mit dem PC verbunden"); break;
                    case 1225: SetState(LinkState.Failed, "Die AirPods haben abgelehnt"); break;
                    case 121: SetState(LinkState.Failed, "Keine Antwort von den AirPods"); break;
                    default: SetState(LinkState.Failed, "Öffnen fehlgeschlagen (" + result + ")"); break;
                }
                return;
            }

            // Kanal offen → Pakete lesen (eigener Task) und Handshake schicken
            firstPacket = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var reader = ReadLoopAsync(ct);
            _ = reader.ContinueWith(t => _ = t.Exception, System.Threading.CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);   // Fehler immer beobachten
            await WriteAsync(Handshake, ct);
            var first = await Task.WhenAny(firstPacket.Task, Task.Delay(10000, ct));
            if (first != firstPacket.Task) { SetState(LinkState.Failed, "AirPods antworten nicht"); return; }
            await Task.Delay(100, ct);
            await WriteAsync(FeatureFlags, ct);
            await WriteAsync(RequestNotifications, ct);
            readyAt = DateTime.Now.AddSeconds(2);   // Einstellungen wirken erst nach ~2 s
            SetState(LinkState.Connected, "Verbunden – Steuerung aktiv");
            await Task.Delay(1000, ct);
            if (Can.HasFlag(PodCan.AllowOff)) await WriteAsync(Setting(AllowOffId, 0x01), ct);   // „Aus“ als Modus erlauben
            // Startet inzwischen wair-pods, bekommt es den Kanal – sonst ginge dort nichts mehr
            while (!reader.IsCompleted)
            {
                await Task.WhenAny(reader, Task.Delay(3000, ct));
                if (!reader.IsCompleted && Together) { ClosePipe(); break; }
            }
            try { await reader; } catch when (Together) { }
        }

        async Task ReadLoopAsync(CancellationToken ct)
        {
            var buf = new byte[4096];
            while (!ct.IsCancellationRequested && pipe != null && pipe.IsConnected)
            {
                int n = await ReadMessageAsync(buf, ct);
                if (n <= 0) break;
                byte kind = buf[0];
                if (kind == 0x00 && n > 1)
                {
                    var p = new byte[n - 1];
                    Buffer.BlockCopy(buf, 1, p, 0, p.Length);
                    firstPacket?.TrySetResult(true);
                    Handle(p);
                }
                else if (kind == 0x01) break;   // Kanal zu (AirPods weg oder ins Case)
            }
        }

        async Task<int> ReadMessageAsync(byte[] buf, CancellationToken ct)
        {
            int total = 0;
            do
            {
                int n = await pipe.ReadAsync(buf, total, buf.Length - total, ct);
                if (n == 0) return total;
                total += n;
            }
            while (!pipe.IsMessageComplete && total < buf.Length);
            return total;
        }

        /// <summary>Test-Insel: erfundene AirPods statt des echten Kanals. Geschriebenes landet in befehl.txt, nie bei deinen AirPods.</summary>
        async Task PretendAsync(CancellationToken ct)
        {
            var st = File.Exists(WairPods.StateFile) ? WairState.Parse(File.ReadAllText(WairPods.StateFile)) : null;
            if (st?.Connected != true) { SetState(LinkState.NoAirPods, "AirPods nicht mit dem PC verbunden"); return; }
            Take(st, true);
            values[PressId] = 0; values[HoldId] = 1; values[CycleId] = (byte)(PodMode.Bit(PodMode.Anc) | PodMode.Bit(PodMode.Adaptive)); values[OneBudId] = 2; values[PersonalId] = 1; values[ToneId] = 75; values[StrengthId] = 50; values[EarId] = 1; values[MicId] = 0;
            Conversation = true;
            SetState(LinkState.Connected, "Verbunden – Steuerung aktiv");
            _ = ui.InvokeAsync(() => Changed?.Invoke());
            while (!Together) await Task.Delay(500, ct);
        }

        async Task WriteAsync(byte[] packet, CancellationToken ct)
        {
            if (WairPods.Faked) { File.AppendAllText(Path.Combine(Path.GetDirectoryName(WairPods.StateFile), "befehl.txt"), Convert.ToHexString(packet) + "\n"); return; }
            await writeLock.WaitAsync(ct);
            try { await pipe.WriteAsync(packet, 0, packet.Length, ct); }
            finally { writeLock.Release(); }
        }

        void ClosePipe()
        {
            try { pipe?.Dispose(); } catch { }
            pipe = null;
            readyAt = DateTime.MaxValue;
        }

        static async Task<ulong> FindAddressAsync(string filter)
        {
            try
            {
                var devs = await DeviceInformation.FindAllAsync(BluetoothDevice.GetDeviceSelectorFromPairingState(true));
                ulong best = 0;
                foreach (var d in devs)
                {
                    if (string.IsNullOrEmpty(d.Name) || d.Name.IndexOf(filter ?? "AirPods", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    using var bd = await BluetoothDevice.FromIdAsync(d.Id);
                    if (bd == null) continue;
                    if (bd.ConnectionStatus == BluetoothConnectionStatus.Connected) return bd.BluetoothAddress;
                    if (best == 0) best = bd.BluetoothAddress;
                }
                return best;
            }
            catch (Exception ex) { Program.Log(ex); return 0; }
        }

        // ------------------------------------------------------------------
        //  Eingehende Pakete
        // ------------------------------------------------------------------
        void Handle(byte[] p)
        {
            if (p.Length < 6 || p[0] != 0x04 || p[1] != 0x00 || p[2] != 0x04 || p[3] != 0x00) return;
            int op = p[4] | (p[5] << 8);
            bool changed = false, ear = false;
            switch (op)
            {
                case 0x04: // Akku: Anzahl, dann je 5 Bytes [Typ][-][Stand][Status][-]
                    if (p.Length < 7) break;
                    int count = p[6];
                    for (int i = 0; i < count && 7 + i * 5 + 3 < p.Length; i++)
                    {
                        int o = 7 + i * 5;
                        byte type = p[o], level = p[o + 2], status = p[o + 3];
                        if (status == 0x03 || status == 0x04 || level > 100) continue;  // keine Messung / getrennt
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
                case 0x06: // Ohr: [primär][sekundär]  00 Ohr · 01 draußen · 02 Case · 03 getrennt · 04 in Bewegung
                    if (p.Length < 8) break;
                    int a = p[6] == 0x04 ? PrimaryEar : p[6];
                    int b = p[7] == 0x04 ? SecondaryEar : p[7];
                    if (a != PrimaryEar || b != SecondaryEar)   // Reihenfolge: siehe 0x08
                    {
                        PrimaryEar = a;
                        SecondaryEar = b;
                        EarAt = DateTime.Now;
                        ear = changed = true;
                    }
                    break;
                case 0x08: // Rolle: 1 = der linke AirPod führt, 2 = der rechte
                    if (p.Length >= 7 && (p[6] == 1 || p[6] == 2)) { primaryLeft = p[6] == 1; changed = true; }
                    break;
                case 0x1D: // Geräteangaben als Text, darunter die Modellnummer („A3056“)
                    var m = System.Text.RegularExpressions.Regex.Match(System.Text.Encoding.ASCII.GetString(p, 6, p.Length - 6), "\\bA[0-9]{4}\\b");
                    if (m.Success && PodModels.ByNumber(m.Value) is string known) { Model = known; changed = true; }
                    break;
                case 0x09: // Einstellung: [Id][Wert]
                    if (p.Length < 8) break;
                    values[p[6]] = p[7];
                    if (p[6] == ListeningModeId)
                    {
                        bool other = ListeningMode.HasValue && ListeningMode != p[7] && DateTime.Now >= ownSwitchUntil;
                        ListeningMode = p[7]; changed = true;
                        if (other) { byte now = p[7]; ui.InvokeAsync(() => ModeSwitched?.Invoke(now)); }
                    }
                    else if (p[6] == ConversationId) { Conversation = p[7] == 0x01; changed = true; }
                    else changed = true;
                    break;
            }
            if (changed || ear)
                ui.InvokeAsync(() =>
                {
                    if (ear) EarChanged?.Invoke();
                    if (changed) Changed?.Invoke();
                });
        }

        // ------------------------------------------------------------------
        //  Steuern
        // ------------------------------------------------------------------

        /// <summary>Aus / ANC / Transparenz / Adaptiv.</summary>
        public Task SetListeningModeAsync(byte mode)
        {
            ListeningMode = mode;
            ownSwitchUntil = DateTime.Now.AddSeconds(3);
            Changed?.Invoke();
            if (Shared) return Task.Run(() => { WairPods.SetMode(mode); });
            return SendSettingAsync(Setting(ListeningModeId, mode));
        }

        /// <summary>Zuletzt gemeldeter oder gesetzter Wert einer Einstellung; null = die AirPods haben noch nichts gesagt.</summary>
        public byte? Value(byte id) => values[id];
        public bool? IsOn(byte id) => values[id] is byte v ? v == 1 : null;

        /// <summary>Einstellung der AirPods setzen (nur über den eigenen Kanal). Sie steht danach in den AirPods selbst.</summary>
        public Task SetValueAsync(byte id, byte value)
        {
            if (!Full) return Task.CompletedTask;
            values[id] = value;
            Changed?.Invoke();
            return SendSettingAsync(Setting(id, value));
        }

        public Task SetOnAsync(byte id, bool on) => SetValueAsync(id, on ? (byte)1 : (byte)2);

        public Task SetConversationAsync(bool on)
        {
            Conversation = on;
            Changed?.Invoke();
            return SendSettingAsync(Setting(ConversationId, on ? (byte)0x01 : (byte)0x02));
        }

        // Die AirPods übernehmen eine Einstellung nur ~2 s nach dem Handshake und wenn sie zweimal kommt.
        async Task SendSettingAsync(byte[] packet)
        {
            if (!Full || pipe == null) return;
            try
            {
                var wait = readyAt - DateTime.Now;
                if (wait > TimeSpan.Zero && wait < TimeSpan.FromSeconds(3)) await Task.Delay(wait);
                var ct = life?.Token ?? CancellationToken.None;
                await WriteAsync(packet, ct);
                await Task.Delay(80);
                await WriteAsync(packet, ct);
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        // ------------------------------------------------------------------
        //  Wer steuert?
        // ------------------------------------------------------------------

        /// <summary>„Insel übernimmt“ an: wair-pods beenden, eigener Kanal. Aus: wair-pods wieder starten und mitlesen.</summary>
        public void SetTakeOver(bool on)
        {
            s.AirPodsTakeOver = on;
            s.Save();
            var run = Task.Run(() => { if (on) WairPods.Close(); else if (!WairPods.Running) WairPods.Show(); });
            run.ContinueWith(_ => ui.InvokeAsync(() => { if (life == null) return; Stop(); Start(); }));
        }

        void SetState(LinkState st, string text)
        {
            bool diff = st != State || text != StateText;
            State = st;
            StateText = text;
            if (diff) ui.InvokeAsync(() => { Log?.Invoke("AAP: " + text); Changed?.Invoke(); });
        }

        public void Dispose() => Stop();
    }
}
