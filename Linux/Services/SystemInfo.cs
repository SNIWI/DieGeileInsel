using System;
using System.IO;
using System.Linq;

namespace DynamicIsland.Linux
{
    /// <summary>Akku, CPU und Arbeitsspeicher aus /sys und /proc.</summary>
    public sealed class SystemInfo
    {
        public bool HasBattery { get; private set; }
        public int Battery { get; private set; } = -1;
        public bool Charging { get; private set; }
        public bool OnPower { get; private set; } = true;
        public double Cpu { get; private set; }
        public double Ram { get; private set; }
        public double RamUsedGb { get; private set; }
        public double RamTotalGb { get; private set; }

        /// <summary>Ladekabel angesteckt (true) oder abgezogen (false).</summary>
        public event Action<bool> PowerChanged;
        public event Action<int> BatteryLow;

        long lastIdle, lastTotal;
        bool? lastPower;
        bool warned;
        public bool Demo;

        public void Refresh()
        {
            if (Demo)
            {
                HasBattery = true; Battery = 76; Charging = false; OnPower = false;
                Cpu = 0.18 + 0.05 * Math.Sin(DateTime.Now.Second / 3.0); Ram = 0.46; RamUsedGb = 7.4; RamTotalGb = 16;
                return;
            }
            ReadBattery();
            ReadCpu();
            ReadRam();
        }

        void ReadBattery()
        {
            try
            {
                const string root = "/sys/class/power_supply";
                if (!Directory.Exists(root)) return;
                var bats = Directory.GetDirectories(root)
                    .Where(d => File.Exists(Path.Combine(d, "type")) && File.ReadAllText(Path.Combine(d, "type")).Trim() == "Battery"
                             && File.Exists(Path.Combine(d, "capacity")) && !Path.GetFileName(d).StartsWith("hid", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                var mains = Directory.GetDirectories(root)
                    .Where(d => File.Exists(Path.Combine(d, "type")) && File.ReadAllText(Path.Combine(d, "type")).Trim() == "Mains").ToList();

                HasBattery = bats.Count > 0;
                if (HasBattery)
                {
                    Battery = (int)Math.Round(bats.Average(b => double.Parse(File.ReadAllText(Path.Combine(b, "capacity")).Trim())));
                    string status = File.ReadAllText(Path.Combine(bats[0], "status")).Trim();
                    Charging = status == "Charging" || status == "Full";
                }
                bool power = mains.Count > 0
                    ? mains.Any(m => File.Exists(Path.Combine(m, "online")) && File.ReadAllText(Path.Combine(m, "online")).Trim() == "1")
                    : Charging;
                OnPower = power || !HasBattery;
                if (HasBattery && lastPower.HasValue && lastPower.Value != power) PowerChanged?.Invoke(power);
                lastPower = power;

                if (HasBattery && !OnPower && Battery <= 20 && !warned) { warned = true; BatteryLow?.Invoke(Battery); }
                if (OnPower || Battery > 25) warned = false;
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        void ReadCpu()
        {
            try
            {
                if (!File.Exists("/proc/stat")) return;
                var parts = File.ReadLines("/proc/stat").First().Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(long.Parse).ToArray();
                long idle = parts[3] + (parts.Length > 4 ? parts[4] : 0);
                long total = parts.Sum();
                if (lastTotal > 0 && total > lastTotal)
                    Cpu = 1 - (double)(idle - lastIdle) / (total - lastTotal);
                lastIdle = idle; lastTotal = total;
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        void ReadRam()
        {
            try
            {
                if (!File.Exists("/proc/meminfo")) return;
                long total = 0, avail = 0;
                foreach (var l in File.ReadLines("/proc/meminfo"))
                {
                    if (l.StartsWith("MemTotal:")) total = Kb(l);
                    else if (l.StartsWith("MemAvailable:")) avail = Kb(l);
                }
                if (total <= 0) return;
                RamTotalGb = total / 1048576.0;
                RamUsedGb = (total - avail) / 1048576.0;
                Ram = (double)(total - avail) / total;
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        static long Kb(string line) => long.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]);
    }
}
