using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>
    /// Restzeit des Akkus: Ladung geteilt durch das, was gerade hinein- oder herausfließt (/sys/class/power_supply).
    /// Meldet der Rechner das nicht (oder unter macOS), bleibt die Zeit leer.
    /// </summary>
    public sealed class PowerInfo
    {
        /// <summary>Restzeit im Akkubetrieb (null = unbekannt).</summary>
        public TimeSpan? TimeLeft { get { Read(); return left; } }
        /// <summary>Zeit bis voll beim Laden (null = unbekannt oder schon voll).</summary>
        public TimeSpan? TimeToFull { get { Read(); return full; } }

        TimeSpan? left, full;
        DateTime read;

        void Read()
        {
            if ((DateTime.Now - read).TotalSeconds < 10) return;
            read = DateTime.Now;
            left = full = null;
#if !MACOS
            try
            {
                const string root = "/sys/class/power_supply";
                if (!Directory.Exists(root)) return;
                var dir = Directory.GetDirectories(root).FirstOrDefault(d => Path.GetFileName(d).StartsWith("BAT", StringComparison.Ordinal));
                if (dir == null) return;
                double now = Value(dir, "energy_now"), max = Value(dir, "energy_full"), flow = Value(dir, "power_now");
                if (now <= 0) { now = Value(dir, "charge_now"); max = Value(dir, "charge_full"); flow = Value(dir, "current_now"); }
                string state = File.ReadAllText(Path.Combine(dir, "status")).Trim();
                (left, full) = Reckon(now, max, flow, state);
            }
            catch (Exception ex) { Program.Log(ex); }
#endif
        }

        /// <summary>Ladung, Fassungsvermögen und Fluss in derselben Einheit (Wh und W oder Ah und A, beide mal eine Million).</summary>
        public static (TimeSpan? Left, TimeSpan? Full) Reckon(double now, double max, double flow, string state)
        {
            if (now <= 0 || flow <= 0) return (null, null);
            TimeSpan? Span(double hours) => hours > 0 && hours < 48 ? TimeSpan.FromHours(hours) : null;
            return state == "Discharging" ? (Span(now / flow), null) : state == "Charging" && max > now ? (null, Span((max - now) / flow)) : (null, null);
        }

        /// <summary>Manche Treiber melden den Fluss beim Entladen negativ.</summary>
        static double Value(string dir, string name)
        {
            var f = Path.Combine(dir, name);
            return File.Exists(f) && double.TryParse(File.ReadAllText(f).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? Math.Abs(v) : 0;
        }
    }
}
