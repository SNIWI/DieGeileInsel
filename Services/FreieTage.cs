using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace DynamicIsland
{
    public enum FreeKind { Holiday, School, Bridge }

    /// <summary>Eintrag der Seite „Freie Tage“.</summary>
    public sealed class FreeEntry
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public string Name { get; set; } = "";
        public string Note { get; set; } = "";
        public FreeKind Kind { get; set; }
    }

    /// <summary>Was morgen gemeldet wird: Überschrift, Grund und wie viele Tage es am Stück sind.</summary>
    public sealed class FreeNews
    {
        public string Title, Name;
        public int Days;
        public string Sub => Name + (Days > 1 ? " · " + Days + " Tage am Stück" : "");
    }

    /// <summary>Gesetzliche Feiertage je Bundesland und Brückentage, gerechnet ohne Internet. Nur Schulferien kommen von OpenHolidays.</summary>
    public static class FreeDays
    {
        public static readonly (string Key, string Name)[] Lands =
        {
            ("BW", "Baden-Württemberg"), ("BY", "Bayern"), ("BE", "Berlin"), ("BB", "Brandenburg"), ("HB", "Bremen"), ("HH", "Hamburg"), ("HE", "Hessen"),
            ("MV", "Mecklenburg-Vorpommern"), ("NI", "Niedersachsen"), ("NW", "Nordrhein-Westfalen"), ("RP", "Rheinland-Pfalz"), ("SL", "Saarland"),
            ("SN", "Sachsen"), ("ST", "Sachsen-Anhalt"), ("SH", "Schleswig-Holstein"), ("TH", "Thüringen")
        };

        public static bool Known(string land) => Lands.Any(l => l.Key == land);
        public static string LandName(string land) => Lands.FirstOrDefault(l => l.Key == land).Name ?? "";

        /// <summary>Feiertage eines Jahres. Tage, die nur in einzelnen Gemeinden gelten, fehlen; Mariä Himmelfahrt gilt in den meisten bayerischen Gemeinden und steht deshalb drin.</summary>
        public static SortedDictionary<DateTime, string> Holidays(int y, string land)
        {
            var d = new SortedDictionary<DateTime, string>();
            if (!Known(land)) return d;
            bool In(string lands) => (" " + lands + " ").Contains(" " + land + " ");
            var easter = Feste.Easter(y);
            d[new DateTime(y, 1, 1)] = "Neujahr";
            if (In("BW BY ST")) d[new DateTime(y, 1, 6)] = "Heilige Drei Könige";
            if (land == "BE" && y >= 2019 || land == "MV" && y >= 2023) d[new DateTime(y, 3, 8)] = "Frauentag";
            d[easter.AddDays(-2)] = "Karfreitag";
            if (land == "BB") d[easter] = "Ostersonntag";
            d[easter.AddDays(1)] = "Ostermontag";
            d[new DateTime(y, 5, 1)] = "Tag der Arbeit";
            d[easter.AddDays(39)] = "Christi Himmelfahrt";
            if (land == "BB") d[easter.AddDays(49)] = "Pfingstsonntag";
            d[easter.AddDays(50)] = "Pfingstmontag";
            if (In("BW BY HE NW RP SL")) d[easter.AddDays(60)] = "Fronleichnam";
            if (land == "BE" && y == 2028) d[new DateTime(y, 6, 17)] = "75 Jahre Volksaufstand";   // einmaliger Feiertag
            if (In("BY SL")) d[new DateTime(y, 8, 15)] = "Mariä Himmelfahrt";
            if (land == "TH" && y >= 2019) d[new DateTime(y, 9, 20)] = "Weltkindertag";
            d[new DateTime(y, 10, 3)] = "Tag der Deutschen Einheit";
            if (In("BB MV SN ST TH") || y >= 2018 && In("HB HH NI SH")) d[new DateTime(y, 10, 31)] = "Reformationstag";
            if (In("BW BY NW RP SL")) d[new DateTime(y, 11, 1)] = "Allerheiligen";
            if (land == "SN")
            {
                var bb = new DateTime(y, 11, 22);   // Mittwoch vor dem 23. November
                while (bb.DayOfWeek != DayOfWeek.Wednesday) bb = bb.AddDays(-1);
                d[bb] = "Buß- und Bettag";
            }
            d[new DateTime(y, 12, 25)] = "1. Weihnachtstag";
            d[new DateTime(y, 12, 26)] = "2. Weihnachtstag";
            return d;
        }

        public static string HolidayOn(DateTime day, string land) => Holidays(day.Year, land).TryGetValue(day.Date, out var n) ? n : null;
        static bool Weekend(DateTime d) => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        public static bool IsFree(DateTime day, string land) => Weekend(day) || HolidayOn(day, land) != null;

        /// <summary>
        /// Lohnt sich heute die Meldung für morgen? Ja vor einem Feiertag unter der Woche und vor einem langen Wochenende,
        /// nie vor einem gewöhnlichen Wochenende (auch wenn der Feiertag selbst auf Samstag oder Sonntag fällt).
        /// </summary>
        public static FreeNews Tomorrow(DateTime today, string land)
        {
            if (!Known(land)) return null;
            var t = today.Date.AddDays(1);
            int days = 0;
            string first = null;
            for (var d = t; days < 14 && IsFree(d, land); d = d.AddDays(1))
            {
                days++;
                if (first == null && !Weekend(d)) first = HolidayOn(d, land);
            }
            if (first == null) return null;
            if (!Weekend(t)) return new FreeNews { Title = "Morgen frei", Name = first, Days = days };
            return IsFree(today, land) ? null : new FreeNews { Title = "Langes Wochenende", Name = first, Days = days };
        }

        /// <summary>Einzelne Arbeitstage zwischen freien Tagen, die mindestens vier freie Tage am Stück ergeben.</summary>
        public static List<(DateTime Day, int Free)> Bridges(DateTime from, DateTime to, string land)
        {
            var list = new List<(DateTime, int)>();
            if (!Known(land)) return list;
            for (var d = from.Date; d <= to.Date; d = d.AddDays(1))
            {
                if (IsFree(d, land) || !IsFree(d.AddDays(-1), land) || !IsFree(d.AddDays(1), land)) continue;
                int n = 1;
                for (var x = d.AddDays(-1); IsFree(x, land); x = x.AddDays(-1)) n++;
                for (var x = d.AddDays(1); IsFree(x, land); x = x.AddDays(1)) n++;
                if (n >= 4) list.Add((d, n));
            }
            return list;
        }

        /// <summary>Alles, was in den nächsten zwölf Monaten kommt, nach Datum. Laufende Ferien stehen oben.</summary>
        public static List<FreeEntry> Coming(DateTime today, string land, bool bridges, IEnumerable<FreeEntry> school)
        {
            var end = today.Date.AddYears(1);
            var list = new List<FreeEntry>();
            foreach (var y in new[] { today.Year, today.Year + 1 })
                foreach (var h in Holidays(y, land).Where(h => h.Key >= today.Date && h.Key <= end))
                    list.Add(new FreeEntry { From = h.Key, To = h.Key, Name = h.Value, Kind = FreeKind.Holiday });
            if (bridges)
                foreach (var (day, free) in Bridges(today, end, land))
                    list.Add(new FreeEntry { From = day, To = day, Name = "Brückentag möglich", Note = free + " Tage frei", Kind = FreeKind.Bridge });
            if (school != null) list.AddRange(school.Where(f => f.To >= today.Date && f.From <= end));
            return list.OrderBy(e => e.From).ThenBy(e => e.Kind).ToList();
        }

        /// <summary>„Fr 25.12.“ oder „24.12. – 08.01.“.</summary>
        public static string DateText(FreeEntry e) => e.From == e.To
            ? new[] { "So", "Mo", "Di", "Mi", "Do", "Fr", "Sa" }[(int)e.From.DayOfWeek] + " " + e.From.ToString("dd.MM.")
            : e.From.ToString("dd.MM.") + " – " + e.To.ToString("dd.MM.");

        // ---------------- Schulferien (OpenHolidays) ----------------
        public static List<FreeEntry> ParseSchool(string json)
        {
            var list = new List<FreeEntry>();
            using var doc = JsonDocument.Parse(json);
            foreach (var e in doc.RootElement.EnumerateArray())
            {
                if (!e.TryGetProperty("startDate", out var a) || !e.TryGetProperty("endDate", out var b)) continue;
                if (!DateTime.TryParseExact(a.GetString(), "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var from)
                    || !DateTime.TryParseExact(b.GetString(), "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var to) || to < from) continue;
                string name = "Schulferien";
                if (e.TryGetProperty("name", out var names) && names.ValueKind == JsonValueKind.Array)
                    foreach (var n in names.EnumerateArray())
                        if (n.TryGetProperty("text", out var t) && !string.IsNullOrWhiteSpace(t.GetString())) { name = t.GetString().Trim(); break; }
                if (name.Length > 60) name = name.Substring(0, 60);
                if (!list.Any(x => x.From == from && x.To == to)) list.Add(new FreeEntry { From = from, To = to, Name = name, Kind = FreeKind.School });
            }
            return list;
        }
    }

    /// <summary>Holt die Schulferien höchstens einmal im Monat und nur, wenn sie eingeschaltet sind. Der Dienst erfährt nur das Bundesland.</summary>
    public sealed class SchoolHolidays
    {
        sealed class Cache
        {
            public string Land { get; set; } = "";
            public DateTime At { get; set; }
            public List<FreeEntry> List { get; set; } = new List<FreeEntry>();
        }

        static readonly HttpClient http = MakeClient();
        static HttpClient MakeClient()
        {
            var c = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd("DieGeileInsel");
            return c;
        }

        static string FilePath => Path.Combine(Program.DataDir, "ferien.json");
        Cache cache;
        bool busy;
        DateTime retryAt;
        public event Action Changed;

        public List<FreeEntry> For(string land) { Load(); return cache.Land == land ? cache.List : new List<FreeEntry>(); }
        /// <summary>Letzter Versuch schlug fehl und es gibt nichts Gespeichertes.</summary>
        public bool Failed(string land) => retryAt > DateTime.Now && For(land).Count == 0;
        public void NetworkBack() => retryAt = DateTime.MinValue;

        void Load()
        {
            if (cache != null) return;
            try { if (File.Exists(FilePath)) cache = JsonSerializer.Deserialize<Cache>(File.ReadAllText(FilePath)); }
            catch (Exception ex) { Program.Log(ex); }
            cache ??= new Cache();
            cache.List ??= new List<FreeEntry>();
        }

        public async Task TickAsync(string land)
        {
            Load();
            var now = DateTime.Now;
            if (busy || !FreeDays.Known(land) || now < retryAt || cache.Land == land && (now - cache.At).TotalDays < 30) return;
            busy = true;
            try
            {
                string url = "https://openholidaysapi.org/SchoolHolidays?countryIsoCode=DE&subdivisionCode=DE-" + land + "&languageIsoCode=DE"
                    + "&validFrom=" + now.AddDays(-60).ToString("yyyy-MM-dd") + "&validTo=" + now.AddDays(430).ToString("yyyy-MM-dd");
                var list = FreeDays.ParseSchool(await http.GetStringAsync(url));
                cache = new Cache { Land = land, At = now, List = list };
                File.WriteAllText(FilePath, JsonSerializer.Serialize(cache));
            }
            catch (Exception ex)
            {
                retryAt = DateTime.Now.AddHours(1);
                if (!Program.IsOffline(ex)) Program.Log(ex);
            }
            finally { busy = false; }
            Changed?.Invoke();
        }
    }
}
