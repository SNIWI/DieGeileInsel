using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Direkter Draht zu den AirPods: Apples AAP-Protokoll auf L2CAP PSM 0x1001. Windows braucht dafür den
    /// WPods-Dienst; unter Linux öffnet die Island den Kanal selbst über einen Bluetooth-Socket von BlueZ
    /// (wie LibrePods). Pakete und Auswertung sind dieselben wie in der Windows-Fassung (Services/AirPodsAap.cs).
    /// Damit schaltet die Island Geräuschkontrolle (Aus/ANC/Transparenz/Adaptiv) und Konversationserkennung
    /// und bekommt genaue Akkuwerte (1 %) und eine schnelle Ohrerkennung.
    /// </summary>
    public sealed class AapLink : IDisposable
    {
        public enum LinkState { Off, NoService, NoAirPods, Busy, Connecting, Connected, Failed }

        // ---------------- AAP-Pakete (LibrePods-Dokumentation) ----------------
        static readonly byte[] Handshake = { 0x00, 0x00, 0x04, 0x00, 0x01, 0x00, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };
        static readonly byte[] FeatureFlags = { 0x04, 0x00, 0x04, 0x00, 0x4D, 0x00, 0xFF, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };
        static readonly byte[] RequestNotifications = { 0x04, 0x00, 0x04, 0x00, 0x0F, 0x00, 0xFF, 0xFF, 0xFF, 0xFF };
        static byte[] Setting(byte id, byte value) => new byte[] { 0x04, 0x00, 0x04, 0x00, 0x09, 0x00, id, value, 0x00, 0x00, 0x00 };

        public const byte ModeOff = 1, ModeAnc = 2, ModeTransparency = 3, ModeAdaptive = 4;
        const byte ListeningModeId = 0x0D, ConversationId = 0x28, AllowOffId = 0x34;

        // ---------------- Bluetooth-Socket (libc) ----------------
        const int AF_BLUETOOTH = 31, SOCK_SEQPACKET = 5, BTPROTO_L2CAP = 0, PSM_AAP = 0x1001;
        const short POLLIN = 1;
        [StructLayout(LayoutKind.Sequential)] struct PollFd { public int fd; public short events; public short revents; }
        [DllImport("libc", SetLastError = true)] static extern int socket(int domain, int type, int protocol);
        [DllImport("libc", SetLastError = true)] static extern int connect(int fd, byte[] addr, int len);
        [DllImport("libc", SetLastError = true)] static extern nint send(int fd, byte[] buf, nint len, int flags);
        [DllImport("libc", SetLastError = true)] static extern nint recv(int fd, byte[] buf, nint len, int flags);
        [DllImport("libc", SetLastError = true)] static extern int poll([In, Out] PollFd[] fds, nuint n, int timeout);
        [DllImport("libc", SetLastError = true)] static extern int close(int fd);
        [DllImport("libc", SetLastError = true)] static extern int shutdown(int fd, int how);

        readonly Settings s;
        readonly Dispatcher ui;
        readonly object writeLock = new object();
        CancellationTokenSource life;
        volatile int sock = -1;
        TaskCompletionSource<bool> firstPacket;
        DateTime readyAt = DateTime.MaxValue;

        public LinkState State { get; private set; } = LinkState.Off;
        public string StateText { get; private set; } = "Aus";
        public bool Connected => State == LinkState.Connected;

        // Zustand der AirPods (vom Kanal)
        public int? Left, Right, Case, Single;
        public bool LeftCharging, RightCharging, CaseCharging;
        public DateTime BatteryAt = DateTime.MinValue;
        public byte? ListeningMode;
        public bool? Conversation;
        public int PrimaryEar = -1, SecondaryEar = -1;   // 0 im Ohr, 1 draußen, 2 im Case, 3 getrennt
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
            if (!OperatingSystem.IsLinux()) { SetState(LinkState.NoService, "Nur unter Linux verfügbar"); return; }
            life = new CancellationTokenSource();
            var token = life.Token;
            Task.Run(() => LoopAsync(token));
        }

        public void Stop()
        {
            life?.Cancel();
            life = null;
            CloseSocket();
            SetState(LinkState.Off, "Aus");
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
                CloseSocket();
                if (State == LinkState.Connected) SetState(LinkState.Failed, "Verbindung getrennt");
                try { await Task.Delay(TimeSpan.FromSeconds(State == LinkState.Busy ? 15 : 8), ct); }
                catch (OperationCanceledException) { return; }
            }
        }

        async Task RunOnceAsync(CancellationToken ct)
        {
            var (mac, connected) = await FindAddressAsync(s.AirPodsNameFilter);
            if (mac == null) { SetState(LinkState.NoAirPods, "Keine gekoppelten AirPods gefunden"); return; }
            if (!connected) { SetState(LinkState.NoAirPods, "AirPods nicht mit dem PC verbunden"); return; }

            SetState(LinkState.Connecting, "Verbinde mit den AirPods …");
            int fd = socket(AF_BLUETOOTH, SOCK_SEQPACKET, BTPROTO_L2CAP);
            if (fd < 0) { SetState(LinkState.NoService, "Bluetooth-Socket nicht verfügbar (Fehler " + Marshal.GetLastWin32Error() + ")"); return; }

            // struct sockaddr_l2 { u16 family; u16 psm; u8 bdaddr[6]; u16 cid; u8 bdaddr_type; }
            var addr = new byte[14];
            addr[0] = AF_BLUETOOTH;
            addr[2] = PSM_AAP & 0xFF;
            addr[3] = PSM_AAP >> 8;
            var parts = mac.Split(':');
            for (int i = 0; i < 6; i++) addr[4 + i] = Convert.ToByte(parts[5 - i], 16);   // Adresse rückwärts (BlueZ)
            int rc = await Task.Run(() => connect(fd, addr, addr.Length), ct);
            if (rc != 0)
            {
                int err = Marshal.GetLastWin32Error();
                close(fd);
                switch (err)
                {
                    case 16: SetState(LinkState.Busy, "Ein anderes Programm (z. B. LibrePods) nutzt die AirPods gerade"); break;   // EBUSY
                    case 111: SetState(LinkState.Failed, "Die AirPods haben abgelehnt"); break;                                  // ECONNREFUSED
                    case 110: case 112: case 113: SetState(LinkState.Failed, "Keine Antwort von den AirPods"); break;           // Zeitüberschreitung / nicht erreichbar
                    case 1: case 13: SetState(LinkState.NoService, "Keine Berechtigung für Bluetooth-Sockets"); break;
                    default: SetState(LinkState.Failed, "Öffnen fehlgeschlagen (Fehler " + err + ")"); break;
                }
                return;
            }
            sock = fd;

            // Kanal offen → Pakete lesen (eigener Thread) und Handshake schicken
            firstPacket = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var reader = Task.Run(() => ReadLoop(ct), ct);
            _ = reader.ContinueWith(t => _ = t.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            Write(Handshake);
            var first = await Task.WhenAny(firstPacket.Task, Task.Delay(10000, ct));
            if (first != firstPacket.Task) { SetState(LinkState.Failed, "AirPods antworten nicht"); return; }
            await Task.Delay(100, ct);
            Write(FeatureFlags);
            Write(RequestNotifications);
            readyAt = DateTime.Now.AddSeconds(2);   // Einstellungen wirken erst nach ~2 s
            SetState(LinkState.Connected, "Verbunden – Steuerung aktiv");
            await Task.Delay(1000, ct);
            Write(Setting(AllowOffId, 0x01));   // „Aus“ als Modus erlauben
            await reader;
        }

        void ReadLoop(CancellationToken ct)
        {
            var buf = new byte[4096];
            var pfd = new PollFd[1];
            while (!ct.IsCancellationRequested)
            {
                int fd = sock;
                if (fd < 0) break;
                pfd[0] = new PollFd { fd = fd, events = POLLIN };
                int r = poll(pfd, 1, 500);
                if (r == 0) continue;
                if (r < 0) break;
                nint n = recv(fd, buf, buf.Length, 0);
                if (n <= 0) break;   // Kanal zu (AirPods weg oder ins Case)
                var p = new byte[n];
                Buffer.BlockCopy(buf, 0, p, 0, (int)n);
                firstPacket?.TrySetResult(true);
                Handle(p);
            }
        }

        void Write(byte[] packet)
        {
            lock (writeLock)
            {
                int fd = sock;
                if (fd < 0) throw new IOException("Kanal geschlossen");
                if (send(fd, packet, packet.Length, 0) < 0) throw new IOException("Senden fehlgeschlagen (Fehler " + Marshal.GetLastWin32Error() + ")");
            }
        }

        void CloseSocket()
        {
            int fd = sock;
            sock = -1;
            if (fd >= 0) { try { shutdown(fd, 2); close(fd); } catch { } }
            readyAt = DateTime.MaxValue;
        }

        /// <summary>Gekoppelte AirPods über bluetoothctl: (Adresse, verbunden).</summary>
        static async Task<(string mac, bool connected)> FindAddressAsync(string filter)
        {
            try
            {
                var (ok, outp) = await Proc.RunAsync("bluetoothctl", "devices", "Paired");
                if (!ok || string.IsNullOrWhiteSpace(outp)) (ok, outp) = await Proc.RunAsync("bluetoothctl", "paired-devices");
                string best = null;
                string want = string.IsNullOrWhiteSpace(filter) ? "AirPods" : filter;
                foreach (var line in (outp ?? "").Split('\n'))
                {
                    var p = line.Trim().Split(' ', 3);
                    if (p.Length < 3 || p[0] != "Device") continue;
                    if (p[2].IndexOf(want, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    var info = (await Proc.RunAsync("bluetoothctl", "info", p[1])).output ?? "";
                    if (info.Contains("Connected: yes")) return (p[1], true);
                    best ??= p[1];
                }
                return (best, false);
            }
            catch (Exception ex) { Program.Log(ex); return (null, false); }
        }

        // ------------------------------------------------------------------
        //  Eingehende Pakete (gleiche Auswertung wie unter Windows)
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
                case 0x06: // Ohr: [primär][sekundär]  00 Ohr · 01 draußen · 02 Case · 03 getrennt · 04 in Bewegung
                    if (p.Length < 8) break;
                    int a = p[6] == 0x04 ? PrimaryEar : p[6];
                    int b = p[7] == 0x04 ? SecondaryEar : p[7];
                    if (a != PrimaryEar || b != SecondaryEar)
                    {
                        PrimaryEar = a;
                        SecondaryEar = b;
                        EarAt = DateTime.Now;
                        ear = changed = true;
                    }
                    break;
                case 0x09: // Einstellung: [Id][Wert]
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

        // ------------------------------------------------------------------
        //  Steuern
        // ------------------------------------------------------------------
        /// <summary>Aus / ANC / Transparenz / Adaptiv.</summary>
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

        // Die AirPods übernehmen eine Einstellung nur ~2 s nach dem Handshake und wenn sie zweimal kommt.
        async Task SendSettingAsync(byte[] packet)
        {
            if (!Connected || sock < 0) return;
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

        /// <summary>Anderes Programm mit dem AirPods-Kanal (LibrePods) beenden, damit die Island ihn nutzen kann.</summary>
        public static bool CloseWPodsApp()
        {
            bool any = false;
            foreach (var name in new[] { "librepods", "LibrePods" })
                foreach (var p in Process.GetProcessesByName(name))
                {
                    try { p.Kill(); any = true; } catch { }
                    finally { p.Dispose(); }
                }
            return any;
        }

        /// <summary>Unter Linux braucht es keinen Zusatzdienst – BlueZ reicht.</summary>
        public static bool ServiceInstalled() => OperatingSystem.IsLinux();

        void SetState(LinkState st, string text)
        {
            bool diff = st != State || text != StateText;
            State = st;
            StateText = text;
            if (diff) ui.Post(() => { Log?.Invoke("AAP: " + text); Changed?.Invoke(); });
        }

        public void Dispose() => Stop();
    }
}
