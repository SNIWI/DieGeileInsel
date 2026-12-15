using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DynamicIsland
{
    /// <summary>
    /// Akku und Energie für Laptops: Restzeit, Zeit bis voll, Akku-Zustand (Kapazität, Ladezyklen),
    /// Verlauf der letzten Stunden, Energiemodus (Effizienz / Ausbalanciert / Beste Leistung) und Energiesparmodus.
    /// Alles mit Windows-Bordmitteln – ohne Zusatzpakete.
    /// </summary>
    public sealed class PowerInfo
    {
        // ---------- Live-Werte (alle 2 s aus PollPower) ----------
        /// <summary>Restzeit im Akkubetrieb (null = unbekannt).</summary>
        public TimeSpan? TimeLeft { get; private set; }
        /// <summary>Zeit bis voll beim Laden (null = unbekannt oder schon voll).</summary>
        public TimeSpan? TimeToFull { get; private set; }
        /// <summary>Lade- (positiv) bzw. Entladeleistung (negativ) in Milliwatt.</summary>
        public int? RateMw { get; private set; }

        // ---------- Akku-Zustand (aus dem Akkubericht von Windows, ab und zu) ----------
        public int? DesignMwh { get; private set; }
        public int? FullMwh { get; private set; }
        public int? CycleCount { get; private set; }
        public DateTime ReportAt { get; private set; }
        /// <summary>Kapazität im Vergleich zu neu (0–1), null = unbekannt.</summary>
        public double? Health => DesignMwh > 0 && FullMwh > 0 ? Math.Min(1.0, FullMwh.Value / (double)DesignMwh.Value) : null;

        // ---------- Verlauf ----------
        public sealed class Sample { public DateTime T { get; set; } public int Pct { get; set; } public bool Ac { get; set; } }
        public const int HistoryHours = 12;
        readonly List<Sample> history = new List<Sample>();
        public IReadOnlyList<Sample> History => history;
        DateTime lastSample, lastSave;

        static string HistoryFile => Path.Combine(Program.DataDir, "akku-verlauf.json");

        public PowerInfo()
        {
            try
            {
                if (File.Exists(HistoryFile))
                {
                    var list = JsonSerializer.Deserialize<List<Sample>>(File.ReadAllText(HistoryFile));
                    var since = DateTime.Now.AddHours(-HistoryHours);
                    if (list != null) history.AddRange(list.Where(s => s.T >= since && s.T <= DateTime.Now.AddMinutes(1)));
                }
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Neue Werte übernehmen. lifeTimeSec = Restzeit laut Windows (-1 = unbekannt).</summary>
        public void Update(bool hasBattery, int pct, bool onAc, int lifeTimeSec)
        {
            TimeLeft = null; TimeToFull = null; RateMw = null;
            if (!hasBattery || pct < 0) return;
            int? remaining = null, full = null;
            try
            {
                var r = Windows.Devices.Power.Battery.AggregateBattery.GetReport();
                RateMw = r.ChargeRateInMilliwatts;
                remaining = r.RemainingCapacityInMilliwattHours;
                full = r.FullChargeCapacityInMilliwattHours;
                if (r.DesignCapacityInMilliwattHours > 0 && DesignMwh == null) DesignMwh = r.DesignCapacityInMilliwattHours;
                if (full > 0 && FullMwh == null) FullMwh = full;
            }
            catch { }

            if (!onAc)
            {
                if (lifeTimeSec > 0 && lifeTimeSec < 48 * 3600) TimeLeft = TimeSpan.FromSeconds(lifeTimeSec);
                else if (RateMw < -100 && remaining > 0) TimeLeft = TimeSpan.FromHours(remaining.Value / (double)-RateMw.Value);
            }
            else if (pct < 100 && RateMw > 100 && remaining > 0 && full > remaining)
            {
                var h = (full.Value - remaining.Value) / (double)RateMw.Value;
                if (h < 24) TimeToFull = TimeSpan.FromHours(h);
            }

            // Verlauf: ein Wert pro Minute, alle 10 min speichern (übersteht einen Neustart)
            var now = DateTime.Now;
            if ((now - lastSample).TotalSeconds >= 60)
            {
                lastSample = now;
                history.Add(new Sample { T = now, Pct = pct, Ac = onAc });
                var since = now.AddHours(-HistoryHours);
                history.RemoveAll(s => s.T < since);
                if ((now - lastSave).TotalMinutes >= 10) { lastSave = now; SaveHistory(); }
            }
        }

        public void SaveHistory()
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(HistoryFile)); File.WriteAllText(HistoryFile, JsonSerializer.Serialize(history)); }
            catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Akkubericht von Windows lesen (Kapazität neu/jetzt, Ladezyklen). Dauert etwa eine Sekunde – im Hintergrund.</summary>
        public async Task RefreshReportAsync(bool force = false)
        {
            if (!force && (DateTime.Now - ReportAt).TotalHours < 6) return;
            ReportAt = DateTime.Now;
            await Task.Run(() =>
            {
                string file = Path.Combine(Path.GetTempPath(), "insel-akkubericht-" + Environment.ProcessId + ".xml");
                try
                {
                    var psi = new ProcessStartInfo("powercfg", $"/batteryreport /xml /output \"{file}\"")
                    { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                    using (var p = Process.Start(psi)) { p?.WaitForExit(15000); }
                    if (!File.Exists(file)) return;
                    var doc = XDocument.Load(file);
                    var bat = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Battery");
                    if (bat == null) return;
                    int? Val(string name)
                    {
                        var e = bat.Elements().FirstOrDefault(x => x.Name.LocalName == name);
                        return e != null && int.TryParse(e.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : null;
                    }
                    DesignMwh = Val("DesignCapacity") ?? DesignMwh;
                    FullMwh = Val("FullChargeCapacity") ?? FullMwh;
                    CycleCount = Val("CycleCount") ?? CycleCount;
                }
                catch (Exception ex) { Program.Log(ex); }
                finally { try { File.Delete(file); } catch { } }
            });
        }

        // ---------- Energiemodus ----------
        [DllImport("powrprof.dll")] static extern uint PowerGetEffectiveOverlayScheme(out Guid overlay);
        [DllImport("powrprof.dll")] static extern uint PowerSetActiveOverlayScheme(Guid overlay);

        static readonly Guid Efficiency = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");
        static readonly Guid BetterBattery = new Guid("3af9b8d9-7c97-431d-ad78-34a8bfea439f");
        static readonly Guid Balanced = Guid.Empty;
        static readonly Guid Performance = new Guid("ded574b5-45a0-4f42-8737-46345c09c238");

        /// <summary>Die drei Modi wie in den Windows-Einstellungen (Schlüssel, Name, Symbol).</summary>
        public static readonly (string Key, string Name, string Glyph)[] Modes =
        {
            ("efficiency",  "Effizienz",      ""),   // Akku
            ("balanced",    "Ausbalanciert",  ""),   // Leistungskurve
            ("performance", "Beste Leistung", ""),   // Blitz
        };

        /// <summary>Aktueller Energiemodus (efficiency / balanced / performance), null = unbekannt (z. B. eigener Energiesparplan).</summary>
        public static string PowerMode()
        {
            try
            {
                if (PowerGetEffectiveOverlayScheme(out var g) != 0) return null;
                if (g == Efficiency || g == BetterBattery) return "efficiency";
                if (g == Balanced) return "balanced";
                if (g == Performance) return "performance";
            }
            catch { }
            return null;
        }

        public static bool SetPowerMode(string key)
        {
            var g = key switch { "efficiency" => Efficiency, "performance" => Performance, _ => Balanced };
            try { return PowerSetActiveOverlayScheme(g) == 0; }
            catch (Exception ex) { Program.Log(ex); return false; }
        }

        public static string ModeName(string key) => Modes.FirstOrDefault(m => m.Key == key).Name ?? "Unbekannt";
        public static string ModeGlyph(string key) => Modes.FirstOrDefault(m => m.Key == key).Glyph ?? "";

        /// <summary>Energiesparmodus von Windows an?</summary>
        public static bool EnergySaverOn()
        {
            try { return Windows.System.Power.PowerManager.EnergySaverStatus == Windows.System.Power.EnergySaverStatus.On; }
            catch { return false; }
        }

        // ---------- Text ----------
        /// <summary>„3:20 h“ bzw. „45 min“.</summary>
        public static string Duration(TimeSpan t) =>
            t.TotalMinutes < 60 ? $"{Math.Max(1, (int)Math.Round(t.TotalMinutes))} min" : $"{(int)t.TotalHours}:{t.Minutes:00} h";
    }
}
