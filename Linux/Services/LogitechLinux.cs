using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>
    /// Logitech-Akkus unter Linux: Der Kernel-Treiber hid-logitech-hidpp liest HID++ selbst
    /// (Empfänger und Bluetooth) und legt die Werte unter /sys/class/power_supply/hidpp_battery_* ab.
    /// </summary>
    public static class LogitechSysfs
    {
        public static List<LogiDevice> Scan()
        {
            var list = new List<LogiDevice>();
            try
            {
                const string root = "/sys/class/power_supply";
                if (!Directory.Exists(root)) return list;
                foreach (var d in Directory.GetDirectories(root))
                {
                    string id = Path.GetFileName(d);
                    string maker = Read(d, "manufacturer");
                    if (!id.StartsWith("hidpp_battery") && maker.IndexOf("logitech", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    string name = Read(d, "model_name");
                    if (name.Length == 0) name = "Logitech-Gerät";
                    int pct;
                    if (!int.TryParse(Read(d, "capacity"), out pct))
                    {
                        pct = Read(d, "capacity_level") switch
                        {
                            "Full" => 100, "High" => 80, "Normal" => 50, "Low" => 20, "Critical" => 5, _ => -1,
                        };
                        if (pct < 0 && int.TryParse(Read(d, "voltage_now"), out int uv) && uv > 0) pct = VoltPercent(uv / 1000);
                    }
                    if (pct < 0) continue;
                    string st = Read(d, "status");
                    list.Add(new LogiDevice
                    {
                        Key = id, Name = name, Kind = KindOf(name), Percent = Math.Clamp(pct, 0, 100),
                        Charging = st == "Charging", Full = st == "Full",
                    });
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return list.GroupBy(d => d.Name).Select(g => g.First()).OrderBy(d => d.IsKeyboard ? 1 : 0).ToList();
        }

        static int KindOf(string n)
        {
            n = n.ToLowerInvariant();
            if (n.Contains("keyboard") || n.Contains("keys") || n.Contains("tastatur") || n.StartsWith("k") || n.Contains("craft")) return 0;
            if (n.Contains("headset") || n.Contains("pro x") || n.Contains("g435") || n.Contains("g733") || n.Contains("astro")) return 8;
            if (n.Contains("trackball") || n.Contains("ergo m575") || n.Contains("mx ergo")) return 5;
            if (n.Contains("touchpad") || n.Contains("t650")) return 4;
            return 3;
        }

        static int VoltPercent(int mv)
        {
            int[,] t = { { 4186, 100 }, { 4067, 90 }, { 3989, 80 }, { 3922, 70 }, { 3859, 60 }, { 3811, 50 }, { 3778, 40 }, { 3751, 30 }, { 3717, 20 }, { 3671, 10 }, { 3646, 5 }, { 3579, 2 }, { 3500, 0 } };
            if (mv >= t[0, 0]) return 100;
            for (int i = 1; i < t.GetLength(0); i++)
                if (mv >= t[i, 0])
                {
                    double f = (mv - t[i, 0]) / (double)(t[i - 1, 0] - t[i, 0]);
                    return (int)Math.Round(t[i, 1] + f * (t[i - 1, 1] - t[i, 1]));
                }
            return 0;
        }

        static string Read(string dir, string f)
        {
            try { var p = Path.Combine(dir, f); return File.Exists(p) ? File.ReadAllText(p).Trim() : ""; } catch { return ""; }
        }
    }
}
