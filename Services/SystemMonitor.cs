using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>
    /// Systemmonitor: CPU, Arbeitsspeicher, GPU-Last, Datenträger und Netzwerk mit kurzem Verlauf (90 s).
    /// CPU/RAM kommen aus <see cref="SysStats"/> (läuft ohnehin), der Rest wird nur gemessen, solange die Seite
    /// kürzlich offen war. Ohne Adminrechte, ohne Treiber, keine Temperaturen.
    /// </summary>
    public sealed class SystemMonitor
    {
        public const int HistoryLength = 90;
        public readonly List<double> CpuHist = new List<double>(), RamHist = new List<double>(), GpuHist = new List<double>(),
                                     DiskHist = new List<double>(), DownHist = new List<double>(), UpHist = new List<double>();
        public double Cpu, Ram, RamUsedGb, RamTotalGb;
        /// <summary>null = auf diesem System nicht messbar.</summary>
        public double? Gpu, Disk;
        public double DiskBytes, Down, Up;   // Bytes/s
        public bool DetailsRunning => loop != null;

        /// <summary>CPU oder RAM über 90 % für eine Minute: („cpu“ | „ram“, Prozent).</summary>
        public event Action<string, double> High;

        DateTime cpuHighSince = DateTime.MaxValue, ramHighSince = DateTime.MaxValue;
        bool cpuWarned, ramWarned;
        DateTime lastWanted = DateTime.MinValue;
        CancellationTokenSource loop;
        readonly object gate = new object();

        /// <summary>Jede Sekunde aus der Island (UI-Thread): CPU/RAM übernehmen, Warnung prüfen.</summary>
        public void Tick(SysStats st, bool warn)
        {
            Cpu = st.Cpu; Ram = st.Ram; RamUsedGb = st.RamUsedGb; RamTotalGb = st.RamTotalGb;
            lock (gate) { Push(CpuHist, Cpu); Push(RamHist, Ram); }
            if (warn) CheckHigh();
            // Details nach 5 min ohne offene Seite wieder abschalten
            if (loop != null && (DateTime.Now - lastWanted).TotalMinutes > 5) StopDetails();
        }

        void CheckHigh()
        {
            var now = DateTime.Now;
            if (Cpu >= 0.9) { if (cpuHighSince == DateTime.MaxValue) cpuHighSince = now; }
            else if (Cpu < 0.8) { cpuHighSince = DateTime.MaxValue; cpuWarned = false; }
            if (Ram >= 0.9) { if (ramHighSince == DateTime.MaxValue) ramHighSince = now; }
            else if (Ram < 0.85) { ramHighSince = DateTime.MaxValue; ramWarned = false; }
            if (!cpuWarned && (now - cpuHighSince).TotalSeconds >= 60) { cpuWarned = true; High?.Invoke("cpu", Cpu); }
            if (!ramWarned && (now - ramHighSince).TotalSeconds >= 60) { ramWarned = true; High?.Invoke("ram", Ram); }
        }

        static void Push(List<double> h, double v)
        {
            h.Add(v);
            if (h.Count > HistoryLength) h.RemoveRange(0, h.Count - HistoryLength);
        }

        /// <summary>Kopie eines Verlaufs (für das Zeichnen im UI-Thread).</summary>
        public double[] Snapshot(List<double> h) { lock (gate) return h.ToArray(); }

        /// <summary>Seite ist offen: GPU, Datenträger und Netzwerk messen (Hintergrund, 1×/s).</summary>
        public void WantDetails()
        {
            lastWanted = DateTime.Now;
            if (loop != null) return;
            loop = new CancellationTokenSource();
            var ct = loop.Token;
            Task.Run(async () =>
            {
                var probe = new DetailProbe();
                try
                {
                    while (!ct.IsCancellationRequested)
                    {
                        try
                        {
                            var r = probe.Sample();
                            Gpu = r.gpu; Disk = r.disk; DiskBytes = r.diskBytes; Down = r.down; Up = r.up;
                            lock (gate)
                            {
                                Push(GpuHist, Gpu ?? 0); Push(DiskHist, Math.Min(1, Disk ?? 0));
                                Push(DownHist, Down); Push(UpHist, Up);
                            }
                        }
                        catch (Exception ex) { Program.Log(ex); }
                        await Task.Delay(1000, ct).ContinueWith(_ => { });
                    }
                }
                finally { probe.Dispose(); }
            });
        }

        public void StopDetails()
        {
            try { loop?.Cancel(); } catch { }
            loop = null;
        }

        public static string Rate(double bytesPerSec)
        {
            if (bytesPerSec >= 1e9) return $"{bytesPerSec / 1e9:0.0} GB/s";
            if (bytesPerSec >= 1e6) return $"{bytesPerSec / 1e6:0.0} MB/s";
            if (bytesPerSec >= 1e3) return $"{bytesPerSec / 1e3:0} KB/s";
            return $"{bytesPerSec:0} B/s";
        }

        // =================================================================
        //  Messung je Betriebssystem
        // =================================================================
        sealed class DetailProbe : IDisposable
        {
            long lastRx = -1, lastTx = -1;
            DateTime lastNet;

            public (double? gpu, double? disk, double diskBytes, double down, double up) Sample()
            {
                var (down, up) = Network();
                var (gpu, disk, diskBytes) = Hardware();
                return (gpu, disk, diskBytes, down, up);
            }

            (double down, double up) Network()
            {
                long rx = 0, tx = 0;
                try
                {
                    foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                        try { var st = ni.GetIPStatistics(); rx += st.BytesReceived; tx += st.BytesSent; } catch { }
                    }
                }
                catch { return (0, 0); }
                var now = DateTime.Now;
                double secs = (now - lastNet).TotalSeconds;
                double d = 0, u = 0;
                if (lastRx >= 0 && secs > 0.2)
                {
                    d = Math.Max(0, (rx - lastRx) / secs);
                    u = Math.Max(0, (tx - lastTx) / secs);
                }
                lastRx = rx; lastTx = tx; lastNet = now;
                return (d, u);
            }

#if MACOS
            // macOS: GPU-Last und Datenträger-Auslastung bräuchten IOKit-Abfragen → vorerst nicht gemessen
            (double? gpu, double? disk, double bytes) Hardware() => (null, null, 0);
            public void Dispose() { }
#elif LINUX
            Dictionary<string, (long ticks, long sectors)> lastDisk;
            DateTime lastDiskAt;

            (double? gpu, double? disk, double bytes) Hardware()
            {
                double? gpu = null;
                try
                {
                    // AMD/Intel (neuere Kernel): /sys/class/drm/cardN/device/gpu_busy_percent
                    foreach (var dir in Directory.GetDirectories("/sys/class/drm", "card*"))
                    {
                        var f = Path.Combine(dir, "device", "gpu_busy_percent");
                        if (File.Exists(f) && double.TryParse(File.ReadAllText(f).Trim(), out var g)) { gpu = Math.Max(gpu ?? 0, g / 100.0); }
                    }
                }
                catch { }
                double? disk = null; double bytes = 0;
                try
                {
                    var now = DateTime.Now;
                    var cur = new Dictionary<string, (long, long)>();
                    foreach (var line in File.ReadAllLines("/proc/diskstats"))
                    {
                        var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (p.Length < 14) continue;
                        string name = p[2];
                        // nur ganze Datenträger (sda, nvme0n1, vda, mmcblk0), keine Partitionen / loop / ram
                        bool whole = (name.StartsWith("sd") || name.StartsWith("vd") || name.StartsWith("hd")) ? !char.IsDigit(name[^1])
                                   : (name.StartsWith("nvme") || name.StartsWith("mmcblk")) && !name.Contains('p', StringComparison.Ordinal);
                        if (!whole) continue;
                        long sectors = long.Parse(p[5]) + long.Parse(p[9]);
                        long ticks = long.Parse(p[12]);
                        cur[name] = (ticks, sectors);
                    }
                    if (lastDisk != null)
                    {
                        double ms = (now - lastDiskAt).TotalMilliseconds;
                        double busy = 0;
                        foreach (var kv in cur)
                            if (lastDisk.TryGetValue(kv.Key, out var o))
                            {
                                busy = Math.Max(busy, (kv.Value.Item1 - o.ticks) / ms);
                                bytes += (kv.Value.Item2 - o.sectors) * 512.0 / (ms / 1000);
                            }
                        disk = Math.Max(0, Math.Min(1, busy));
                    }
                    lastDisk = cur; lastDiskAt = now;
                }
                catch { }
                return (gpu, disk, Math.Max(0, bytes));
            }

            public void Dispose() { }
#else
            // Windows: Leistungsindikatoren (PDH), englische Namen – funktioniert in jeder Sprache
            IntPtr query;
            IntPtr gpuCounter, diskIdle, diskBytes;
            bool primed;

            public DetailProbe()
            {
                try
                {
                    if (PdhOpenQuery(null, IntPtr.Zero, out query) != 0) { query = IntPtr.Zero; return; }
                    if (PdhAddEnglishCounter(query, @"\GPU Engine(*engtype_3D)\Utilization Percentage", IntPtr.Zero, out gpuCounter) != 0) gpuCounter = IntPtr.Zero;
                    if (PdhAddEnglishCounter(query, @"\PhysicalDisk(_Total)\% Idle Time", IntPtr.Zero, out diskIdle) != 0) diskIdle = IntPtr.Zero;
                    if (PdhAddEnglishCounter(query, @"\PhysicalDisk(_Total)\Disk Bytes/sec", IntPtr.Zero, out diskBytes) != 0) diskBytes = IntPtr.Zero;
                    PdhCollectQueryData(query);
                }
                catch (Exception ex) { Program.Log(ex); query = IntPtr.Zero; }
            }

            (double? gpu, double? disk, double bytes) Hardware()
            {
                if (query == IntPtr.Zero) return (null, null, 0);
                if (PdhCollectQueryData(query) != 0) return (null, null, 0);
                if (!primed) { primed = true; return (null, null, 0); }   // Raten brauchen zwei Messungen
                double? gpu = gpuCounter != IntPtr.Zero ? SumArray(gpuCounter) / 100.0 : (double?)null;
                if (gpu != null) gpu = Math.Max(0, Math.Min(1, gpu.Value));
                double? disk = null;
                if (diskIdle != IntPtr.Zero && Value(diskIdle) is double idle) disk = Math.Max(0, Math.Min(1, 1 - idle / 100.0));
                double bytes = diskBytes != IntPtr.Zero ? Value(diskBytes) ?? 0 : 0;
                return (gpu, disk, bytes);
            }

            static double? Value(IntPtr counter)
            {
                if (PdhGetFormattedCounterValue(counter, PDH_FMT_DOUBLE | PDH_FMT_NOCAP100, out _, out var v) != 0) return null;
                return v.CStatus == 0 || v.CStatus == 1 ? v.doubleValue : (double?)null;
            }

            /// <summary>Summe über alle Instanzen (GPU: eine pro Prozess und Engine).</summary>
            static double SumArray(IntPtr counter)
            {
                uint size = 0, count = 0;
                int r = PdhGetFormattedCounterArray(counter, PDH_FMT_DOUBLE | PDH_FMT_NOCAP100, ref size, out count, IntPtr.Zero);
                if (r != PDH_MORE_DATA || size == 0) return 0;
                var buf = Marshal.AllocHGlobal((int)size);
                try
                {
                    if (PdhGetFormattedCounterArray(counter, PDH_FMT_DOUBLE | PDH_FMT_NOCAP100, ref size, out count, buf) != 0) return 0;
                    double sum = 0;
                    int itemSize = Marshal.SizeOf<PDH_FMT_COUNTERVALUE_ITEM>();
                    for (int i = 0; i < count; i++)
                    {
                        var item = Marshal.PtrToStructure<PDH_FMT_COUNTERVALUE_ITEM>(buf + i * itemSize);
                        if (item.Value.CStatus == 0 || item.Value.CStatus == 1) sum += item.Value.doubleValue;
                    }
                    return sum;
                }
                finally { Marshal.FreeHGlobal(buf); }
            }

            public void Dispose()
            {
                if (query != IntPtr.Zero) { try { PdhCloseQuery(query); } catch { } query = IntPtr.Zero; }
            }

            const uint PDH_FMT_DOUBLE = 0x00000200, PDH_FMT_NOCAP100 = 0x00008000;
            const int PDH_MORE_DATA = unchecked((int)0x800007D2);

            [StructLayout(LayoutKind.Explicit)]
            struct PDH_FMT_COUNTERVALUE
            {
                [FieldOffset(0)] public uint CStatus;
                [FieldOffset(8)] public double doubleValue;
            }

            [StructLayout(LayoutKind.Sequential)]
            struct PDH_FMT_COUNTERVALUE_ITEM
            {
                public IntPtr Name;
                public PDH_FMT_COUNTERVALUE Value;
            }

            [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhOpenQuery(string source, IntPtr user, out IntPtr query);
            [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhAddEnglishCounter(IntPtr query, string path, IntPtr user, out IntPtr counter);
            [DllImport("pdh.dll")] static extern int PdhCollectQueryData(IntPtr query);
            [DllImport("pdh.dll")] static extern int PdhGetFormattedCounterValue(IntPtr counter, uint format, out uint type, out PDH_FMT_COUNTERVALUE value);
            [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhGetFormattedCounterArray(IntPtr counter, uint format, ref uint size, out uint count, IntPtr buffer);
            [DllImport("pdh.dll")] static extern int PdhCloseQuery(IntPtr query);
#endif
        }
    }
}
