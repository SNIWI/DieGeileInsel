using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Was gerade gefeiert wird: Zeichnung (Look), Text in der Pille und Kostüm der Katzen.</summary>
    public sealed class DayTheme
    {
        public string Key = "", Look = "", Greeting = "", Costume = "";
        /// <summary>Stiller Tag: nur eine Kerze, nichts bewegt sich.</summary>
        public bool Quiet => Look == "candle";
        /// <summary>Dauert Wochen (Advent, Ramadan): Der Text erscheint nur ab und zu, damit das Wetter sichtbar bleibt.</summary>
        public bool Long;
        /// <summary>Kerzen im Advent, Lichter an Chanukka.</summary>
        public int Count;
        /// <summary>0 eigener Geburtstag, 1 andere eigene Tage, 2 Feiertage, 3 Jahreszeit.</summary>
        public int Rank;
    }

    /// <summary>Eine Jahreszeit oder ein Feiertag mit seinen Zeiträumen je Kalenderjahr.</summary>
    public sealed class FeastDef
    {
        public string Key, Title, Group, Look, Greeting, Costume = "", When = "";
        public bool Long, Eve;
        public Func<int, IEnumerable<(DateTime From, DateTime To)>> Ranges;
    }

    /// <summary>
    /// Kalender für Jahreszeiten, christliche, muslimische und jüdische Feiertage und eigene Tage.
    /// Rechnet alles selbst (Osterformel, UmAlQura- und jüdischer Kalender aus .NET), ohne Internet und ohne Oberfläche.
    /// </summary>
    public static class Feste
    {
        // ---------------- Uhr (für Vorschau und Tests verstellbar) ----------------
        static TimeSpan offset;
        static DateTime fakeUntil;
        static string forceKey;
        /// <summary>Erfundene eigene Tage der Vorschau (nie gespeichert).</summary>
        public static List<OwnDay> DemoDays;

        public static bool Faked => DateTime.Now < fakeUntil;
        public static DateTime Now => Faked ? DateTime.Now + offset : DateTime.Now;

        /// <summary>Uhr für einige Sekunden verstellen; key = nur dieses Fest zeigen, days = erfundene eigene Tage.</summary>
        public static void Fake(DateTime at, double seconds, string key = null, List<OwnDay> days = null)
        {
            offset = at - DateTime.Now;
            fakeUntil = DateTime.Now.AddSeconds(seconds);
            forceKey = key;
            DemoDays = days;
        }

        public static void FakeOff() { fakeUntil = DateTime.MinValue; forceKey = null; DemoDays = null; }

        // ---------------- Rechnen ----------------
        /// <summary>Ostersonntag (gregorianisch, Formel nach Butcher).</summary>
        public static DateTime Easter(int y)
        {
            int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7;
            int m = (a + 11 * h + 22 * l) / 451, n = h + l - 7 * m + 114;
            return new DateTime(y, n / 31, n % 31 + 1);
        }

        /// <summary>1. Advent: der vierte Sonntag vor dem 25. Dezember.</summary>
        public static DateTime Advent(int y)
        {
            var x = new DateTime(y, 12, 24);
            return x.AddDays(-(int)x.DayOfWeek - 21);
        }

        static readonly UmAlQuraCalendar Hijri = new UmAlQuraCalendar();
        static readonly HebrewCalendar Hebrew = new HebrewCalendar();

        /// <summary>Tage im islamischen Kalender, die im Kalenderjahr y beginnen.</summary>
        static IEnumerable<(DateTime, DateTime)> InHijri(int y, int month, int day, int days)
        {
            if (y < 1901 || y > 2076) yield break;   // so weit reicht der Kalender in .NET
            int from = Hijri.GetYear(new DateTime(y, 1, 1)), to = Hijri.GetYear(new DateTime(y, 12, 31));
            for (int h = from; h <= to; h++)
            {
                var d = Hijri.ToDateTime(h, month, day, 0, 0, 0, 0);
                if (d.Year == y) yield return Eve(d, days > 0 ? days : Hijri.GetDaysInMonth(h, month));
            }
        }

        /// <summary>Tage im jüdischen Kalender. Monat wie im Gemeinjahr gezählt (Tischri = 1); ab Purim verschiebt der Schaltmonat.</summary>
        static IEnumerable<(DateTime, DateTime)> InHebrew(int y, int month, int day, int days)
        {
            if (y < 1601 || y > 2238) yield break;
            int from = Hebrew.GetYear(new DateTime(y, 1, 1)), to = Hebrew.GetYear(new DateTime(y, 12, 31));
            for (int h = from; h <= to; h++)
            {
                var d = Hebrew.ToDateTime(h, month >= 6 && Hebrew.IsLeapYear(h) ? month + 1 : month, day, 0, 0, 0, 0);
                if (d.Year == y) yield return Eve(d, days);
            }
        }

        /// <summary>Beginn am Vorabend um 18 Uhr, Ende am letzten Tag um 18 Uhr.</summary>
        static (DateTime, DateTime) Eve(DateTime d, int days) => (d.AddHours(-6), d.AddDays(days).AddHours(-6));

        static (DateTime, DateTime)[] Days(DateTime d, int n = 1) => new[] { (d, d.AddDays(n)) };
        static (DateTime, DateTime)[] Months(int y, int from, int to) => new[] { (new DateTime(y, from, 1), new DateTime(y, to, 1).AddMonths(1)) };

        static FeastDef Christ(string key, string title, string look, string greet, Func<int, IEnumerable<(DateTime, DateTime)>> r, string costume = "", bool lng = false) =>
            new FeastDef { Key = key, Title = title, Group = "christian", Look = look, Greeting = greet, Ranges = r, Costume = costume, Long = lng };
        static FeastDef Muslim(string key, string title, string look, string greet, int m, int d, int days, bool lng = false) =>
            new FeastDef { Key = key, Title = title, Group = "muslim", Look = look, Greeting = greet, Ranges = y => InHijri(y, m, d, days), Eve = true, Long = lng };
        static FeastDef Jewish(string key, string title, string look, string greet, int m, int d, int days) =>
            new FeastDef { Key = key, Title = title, Group = "jewish", Look = look, Greeting = greet, Ranges = y => InHebrew(y, m, d, days), Eve = true };

        public static readonly FeastDef[] All =
        {
            // Innerhalb einer Gruppe gilt: weiter oben geht vor
            new FeastDef { Key = "nye", Title = "Silvester", Group = "season", Look = "nye", Greeting = "Guten Rutsch", Costume = "party:#FFD60A", When = "31. Dezember ab 18 Uhr bis 1 Uhr nachts",
                Ranges = y => new[] { (new DateTime(y, 1, 1).AddHours(-6), new DateTime(y, 1, 1, 1, 0, 0)) } },
            new FeastDef { Key = "halloween", Title = "Halloween", Group = "season", Look = "halloween", Greeting = "Buh!", Costume = "witch:#FF9F0A", When = "31. Oktober", Ranges = y => Days(new DateTime(y, 10, 31)) },
            new FeastDef { Key = "winter", Title = "Winter", Group = "season", Look = "winter", Costume = "scarf:#4C86E0", When = "Dezember bis Februar", Ranges = y => Months(y, 1, 2).Concat(Months(y, 12, 12)) },
            new FeastDef { Key = "spring", Title = "Frühling", Group = "season", Look = "spring", Costume = "flower:#FF9EC0", When = "März bis Mai", Ranges = y => Months(y, 3, 5) },
            new FeastDef { Key = "summer", Title = "Sommer", Group = "season", Look = "summer", Costume = "shades:#111111", When = "Juni bis August, Glühwürmchen abends", Ranges = y => Months(y, 6, 8) },
            new FeastDef { Key = "autumn", Title = "Herbst", Group = "season", Look = "autumn", When = "September bis November", Ranges = y => Months(y, 9, 11) },

            Christ("epiphany", "Heilige Drei Könige", "epiphany", "Dreikönigstag", y => Days(new DateTime(y, 1, 6))),
            Christ("goodfriday", "Karfreitag", "candle", "Karfreitag", y => Days(Easter(y).AddDays(-2))),
            Christ("easter", "Ostern", "easter", "Frohe Ostern", y => Days(Easter(y), 2), "bunny:#F4EDE8"),
            Christ("ascension", "Christi Himmelfahrt", "clouds", "Christi Himmelfahrt", y => Days(Easter(y).AddDays(39))),
            Christ("pentecost", "Pfingsten", "pentecost", "Frohe Pfingsten", y => Days(Easter(y).AddDays(49), 2)),
            Christ("allsaints", "Allerheiligen", "candle", "Allerheiligen", y => Days(new DateTime(y, 11, 1))),
            Christ("nikolaus", "Nikolaus", "nikolaus", "Schönen Nikolaustag", y => Days(new DateTime(y, 12, 6)), "santa:#E0303A"),
            Christ("advent", "Advent", "advent", "Advent", y => new[] { (Advent(y), new DateTime(y, 12, 24)) }, "", true),
            Christ("xmas", "Weihnachten", "xmas", "Frohe Weihnachten", y => Days(new DateTime(y, 12, 24), 3), "santa:#E0303A"),

            Muslim("qadr", "Nacht der Bestimmung", "ramadan", "Lailat al-Qadr", 9, 27, 1),
            Muslim("ramadan", "Ramadan", "ramadan", "Ramadan Mubarak", 9, 1, 0, true),
            Muslim("eid", "Zuckerfest", "eid", "Eid Mubarak", 10, 1, 3),
            Muslim("adha", "Opferfest", "eid", "Eid Mubarak", 12, 10, 4),
            Muslim("hijri", "Islamisches Neujahr", "moon", "Islamisches Neujahr", 1, 1, 1),
            Muslim("ashura", "Aschura", "candle", "Aschura", 1, 10, 1),
            Muslim("mawlid", "Geburtstag des Propheten", "eid", "Mawlid Mubarak", 3, 12, 1),

            Jewish("rosh", "Rosch ha-Schana", "rosh", "Schana Towa", 1, 1, 2),
            Jewish("kippur", "Jom Kippur", "candle", "Jom Kippur", 1, 10, 1),
            Jewish("sukkot", "Sukkot", "sukkot", "Sukkot Sameach", 1, 15, 7),
            Jewish("simchat", "Simchat Tora", "stars", "Simchat Tora", 1, 23, 1),
            Jewish("hanukkah", "Chanukka", "hanukkah", "Chanukka", 3, 25, 8),
            Jewish("purim", "Purim", "purim", "Purim Sameach", 6, 14, 1),
            Jewish("pessach", "Pessach", "pessach", "Pessach Sameach", 7, 15, 8),
            Jewish("schawuot", "Schawuot", "schawuot", "Schawuot Sameach", 9, 6, 2),
        };

        public static FeastDef Find(string key) => All.FirstOrDefault(d => d.Key == key);

        /// <summary>Muslimische Tage lassen sich um einen Tag verschieben (je nach Land und Gemeinde).</summary>
        static TimeSpan Shift(FeastDef d, Settings s) => TimeSpan.FromDays(d.Group == "muslim" ? s.MuslimShift : 0);

        static IEnumerable<(DateTime From, DateTime To)> Around(FeastDef d, DateTime t, Settings s) =>
            Enumerable.Range(t.Year - 1, 4).SelectMany(d.Ranges).Select(r => (r.From + Shift(d, s), r.To + Shift(d, s)));

        /// <summary>Laufender oder nächster Zeitraum.</summary>
        public static (DateTime From, DateTime To)? Next(FeastDef d, DateTime t, Settings s)
        {
            foreach (var r in Around(d, t, s).OrderBy(x => x.From)) if (r.To > t) return r;
            return null;
        }

        /// <summary>Datum fürs Auge: bei Festen, die am Vorabend beginnen, der erste volle Tag.</summary>
        public static DateTime FirstDay(FeastDef d, DateTime from) => d.Eve ? from.AddHours(6).Date : from.Date;

        public static bool GroupOn(string group, Settings s) => group switch
        {
            "christian" => s.FeastsChristian, "muslim" => s.FeastsMuslim, "jewish" => s.FeastsJewish, _ => true
        };

        public static bool Enabled(FeastDef d, Settings s) => s.SeasonsOn && GroupOn(d.Group, s) && !s.SeasonsOff.Contains(d.Key);

        // ---------------- Eigene Tage ----------------
        /// <summary>Der Tag im Jahr y (29. Februar wird in normalen Jahren zum 28.).</summary>
        public static DateTime InYear(OwnDay o, int y) => new DateTime(y, o.Month, Math.Min(o.Day, DateTime.DaysInMonth(y, o.Month)));

        public static bool Valid(OwnDay o) => o != null && o.Month is >= 1 and <= 12 && o.Day >= 1 && o.Day <= DateTime.DaysInMonth(2024, o.Month);

        public static DateTime NextDay(OwnDay o, DateTime today)
        {
            var d = InYear(o, today.Year);
            return d < today.Date ? InYear(o, today.Year + 1) : d;
        }

        public static string NameOf(OwnDay o) => o.Me ? "Dein Geburtstag" : string.IsNullOrWhiteSpace(o.Name) ? "Eigener Tag" : o.Name;

        /// <summary>„wird 50“, „5 Jahre“ – leer ohne Jahr.</summary>
        public static string AgeText(OwnDay o, DateTime on)
        {
            int n = on.Year - o.Year;
            if (o.Year <= 0 || n <= 0) return "";
            return o.Birthday ? "wird " + n : n == 1 ? "1 Jahr" : n + " Jahre";
        }

        public static string Greeting(OwnDay o, DateTime on)
        {
            if (o.Me) return "Alles Gute zum Geburtstag!";
            var age = AgeText(o, on);
            if (o.Birthday) return age == "" ? NameOf(o) + " hat Geburtstag" : NameOf(o) + " " + age;
            return age == "" ? NameOf(o) : NameOf(o) + ", " + age;
        }

        static DayTheme ThemeOf(OwnDay o, DateTime on) => new DayTheme
        {
            Key = "own|" + NameOf(o), Rank = o.Me ? 0 : 1, Greeting = Greeting(o, on),
            Look = o.Me ? "me" : o.Birthday ? "cake" : o.Look is "confetti" or "stars" or "candle" ? o.Look : "hearts",
            Costume = o.Birthday ? "party:#FFD60A" : ""
        };

        public static List<OwnDay> OwnList(Settings s) => (Faked && DemoDays != null ? DemoDays : s.OwnDays).Where(Valid).ToList();

        // ---------------- Was gilt jetzt? ----------------
        static DayTheme ThemeOf(FeastDef d, (DateTime From, DateTime To) r, DateTime t)
        {
            var th = new DayTheme { Key = d.Key, Look = d.Look, Greeting = d.Greeting ?? "", Costume = d.Costume, Long = d.Long, Rank = d.Group == "season" ? 3 : 2 };
            int day = (int)(t - r.From).TotalDays;   // volle Tage seit Beginn
            if (d.Key == "advent") { th.Count = Math.Min(4, day / 7 + 1); th.Greeting = t.DayOfWeek == DayOfWeek.Sunday ? th.Count + ". Advent" : "Schönen Advent"; }
            if (d.Key == "hanukkah") { th.Count = Math.Min(8, day + 1); th.Greeting = "Chanukka, " + th.Count + ". Licht"; }
            if (d.Key == "nye" && t.Month == 1) th.Greeting = "Frohes neues Jahr!";
            return th;
        }

        /// <summary>Alles, was jetzt gilt, das Wichtigste zuerst; leer = nichts zu feiern.</summary>
        public static List<DayTheme> Active(Settings s)
        {
            var t = Now;
            var list = new List<DayTheme>();
            if (Faked && forceKey != null)
            {
                var f = Find(forceKey);
                foreach (var r in Around(f, t, s)) if (t >= r.From && t < r.To) { list.Add(ThemeOf(f, r, t)); break; }
                return list;
            }
            if (!s.SeasonsOn && !(Faked && DemoDays != null)) return list;
            foreach (var o in OwnList(s)) if (NextDay(o, t.Date) == t.Date) list.Add(ThemeOf(o, t));
            if (Faked && DemoDays != null && list.Count > 0) return list;
            foreach (var d in All)
                if (Enabled(d, s))
                    foreach (var r in Around(d, t, s)) if (t >= r.From && t < r.To) { list.Add(ThemeOf(d, r, t)); break; }
            if (list.Any(x => x.Key == "qadr")) list.RemoveAll(x => x.Key == "ramadan");   // die Nacht liegt im Ramadan
            return list.OrderBy(x => x.Rank).ToList();   // stabil: Reihenfolge der Tabelle bleibt
        }

        static readonly string[] officeFeasts = { "nye", "xmas", "halloween", "winter" };

        /// <summary>
        /// Schmuck im Claude-Büro (<c>PixelOffice.Feast</c>); null = keiner. Im Advent oder an einem Geburtstag bleibt der Winterschmuck darunter hängen,
        /// an stillen Tagen (Kerze) nicht.
        /// </summary>
        public static string ForOffice(Settings s)
        {
            if (!s.SeasonOffice) return null;
            var l = Active(s);
            return l.Count == 0 || l[0].Look == "candle" ? null : l.Select(x => x.Key).FirstOrDefault(k => officeFeasts.Contains(k));
        }

        /// <summary>Das eine Thema von jetzt: höchster Rang; bei mehreren gleichen wechselt es alle 10 Minuten (Jahreszeiten: das speziellere).</summary>
        public static DayTheme Current(Settings s)
        {
            var l = Active(s);
            if (l.Count == 0) return null;
            var top = l.Where(x => x.Rank == l[0].Rank).ToList();
            return top[0].Rank == 3 ? top[0] : top[(int)(Now.TimeOfDay.TotalMinutes / 10) % top.Count];
        }
    }
}
