using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace DynamicIsland.Pruefung
{
    /// <summary>
    /// Automatische Prüfungen der Teile ohne Oberfläche: Feiertage, eigene Tage, freie Tage, Schlummern, Sicherung, Einstellungen, Update, Zwischenablage,
    /// Regenwarnung, Protokoll und lokale Schnittstelle. Alles in einem eigenen Datenordner, nie in dem der echten Island.
    /// Rückgabe 0 = alles in Ordnung, 1 = mindestens eine Prüfung falsch.
    /// </summary>
    static class Pruefung
    {
        static int good, bad;
        static string dir;

        static void Ok(string what, bool ok, object got = null)
        {
            if (ok) { good++; return; }
            bad++;
            Console.WriteLine("  FALSCH: " + what + (got == null ? "" : "  → " + got));
        }

        static void Same<T>(string what, T want, T got) => Ok(what + " (soll " + want + ")", EqualityComparer<T>.Default.Equals(want, got), got);

        static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            dir = Path.Combine(Path.GetTempPath(), "insel-pruefung-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            Environment.SetEnvironmentVariable("INSEL_DATEN", dir);
            Environment.SetEnvironmentVariable("INSEL_API_PORT", "7896");
            Environment.SetEnvironmentVariable("INSEL_INSTANZ", "pruefung");
            try
            {
                Run("Feiertage", Holidays);
                Run("Was gilt wann", Current);
                Run("Eigene Tage", OwnDays);
                Run("Einstellungen", SettingsFile);
                Run("Freie Tage", FreeDaysTest);
                Run("Hinweise im Kreis", RingHintTest);
                Run("Schlummern", SnoozeTest);
                Run("Sicherung", BackupTest);
                Run("Update", Updates);
                Run("Zwischenablage", Clip);
                Run("Regenwarnung", Rain);
                Run("Protokoll", Logging);
                Run("Schnittstelle", () => Api().GetAwaiter().GetResult());
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine(bad == 0 ? $"Alles in Ordnung: {good} Prüfungen." : $"{bad} von {good + bad} Prüfungen falsch.");
            return bad == 0 ? 0 : 1;
        }

        static void Run(string name, Action test)
        {
            var w = Stopwatch.StartNew(); int g = good, b = bad;
            try { test(); } catch (Exception ex) { bad++; Console.WriteLine("  ABSTURZ: " + ex); }
            Console.WriteLine($"{(bad == b ? "ok    " : "FEHLER")} {name}: {good - g} Prüfungen, {w.ElapsedMilliseconds} ms");
        }

        // ---------------- Feiertage ----------------
        static DateTime D(string s) => DateTime.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

        static void Holidays()
        {
            foreach (var (y, d) in new[] { (2024, "2024-03-31"), (2025, "2025-04-20"), (2026, "2026-04-05"), (2027, "2027-03-28"), (2028, "2028-04-16"), (2038, "2038-04-25") }) Same("Ostern " + y, D(d), Feste.Easter(y));
            foreach (var (y, d) in new[] { (2025, "2025-11-30"), (2026, "2026-11-29"), (2027, "2027-11-28"), (2028, "2028-12-03") }) Same("1. Advent " + y, D(d), Feste.Advent(y));
            var s = new Settings();
            DateTime First(string key, string from) { var d = Feste.Find(key); return Feste.FirstDay(d, Feste.Next(d, D(from), s).Value.From); }
            // jüdische Feste (erster voller Tag), auch rund um das Schaltjahr 5787
            Same("Pessach 2026", D("2026-04-02"), First("pessach", "2026-01-10"));
            Same("Rosch ha-Schana 2026", D("2026-09-12"), First("rosh", "2026-05-01"));
            Same("Jom Kippur 2026", D("2026-09-21"), First("kippur", "2026-05-01"));
            Same("Chanukka 2026", D("2026-12-05"), First("hanukkah", "2026-05-01"));
            Same("Purim 2027 (Schaltjahr)", D("2027-03-23"), First("purim", "2027-01-10"));
            Same("Pessach 2027 (Schaltjahr)", D("2027-04-22"), First("pessach", "2027-01-10"));
            Same("Schawuot 2027", D("2027-06-11"), First("schawuot", "2027-01-10"));
            // muslimische Feste nach dem Kalender von Mekka
            Same("Ramadan 2027", D("2027-02-08"), First("ramadan", "2027-01-10"));
            Same("Zuckerfest 2027", D("2027-03-09"), First("eid", "2027-01-10"));
            Same("Opferfest 2027", D("2027-05-16"), First("adha", "2027-01-10"));
            s.MuslimShift = 1;
            Same("Zuckerfest 2027, einen Tag verschoben", D("2027-03-10"), First("eid", "2027-01-10"));
            // keine Lücken: jedes Fest kommt bis 2060 jedes Jahr wieder
            s.MuslimShift = 0;
            foreach (var d in Feste.All)
                for (int y = 2026; y < 2060; y += 3)
                    Ok(d.Key + " nach " + y, Feste.Next(d, new DateTime(y, 7, 1), s) is (DateTime from, DateTime to) && to > from && (from - new DateTime(y, 7, 1)).TotalDays < 400);
        }

        static void Current()
        {
            var s = new Settings { FeastsMuslim = true, FeastsJewish = true };
            string At(string when) { Feste.Fake(D(when), 60); var t = Feste.Current(s); Feste.FakeOff(); return t?.Key; }
            Same("Wintertag", "winter", At("2027-01-20T12:00"));
            Same("Heiligabend", "xmas", At("2026-12-24T09:00"));
            Same("Silvester vor 18 Uhr", "winter", At("2026-12-31T17:59"));
            Same("Silvester ab 18 Uhr", "nye", At("2026-12-31T18:01"));
            Same("Neujahr 0:30", "nye", At("2027-01-01T00:30"));
            Same("Neujahr 1:30", "winter", At("2027-01-01T01:30"));
            Same("Karfreitag", "goodfriday", At("2027-03-26T12:00"));
            Same("Halloween", "halloween", At("2026-10-31T20:00"));
            Same("Zuckerfest am Vorabend 17 Uhr", "ramadan", At("2027-03-08T17:00"));
            Same("Zuckerfest am Vorabend 19 Uhr", "eid", At("2027-03-08T19:00"));
            var two = new HashSet<string>();
            for (int i = 0; i < 60; i += 10) two.Add(At("2027-05-16T12:" + i.ToString("00")));
            Ok("Pfingsten und Opferfest wechseln sich ab", two.SetEquals(new[] { "pentecost", "adha" }), string.Join(", ", two));
            s.OwnDays.Add(new OwnDay { Me = true, Day = 24, Month = 12 });
            Same("eigener Geburtstag geht vor", "own|Dein Geburtstag", At("2026-12-24T09:00"));
            s.OwnDays.Clear();
            s.SeasonsOff.Add("xmas");
            Same("Weihnachten abgewählt", "winter", At("2026-12-25T12:00"));
            s.SeasonsOn = false;
            Same("alles aus", null, At("2026-12-25T12:00"));
        }

        static void OwnDays()
        {
            Ok("14.05.", SetupWindow.ParseOwnDay("14.05.") is OwnDay a && a.Day == 14 && a.Month == 5 && a.Year == 0);
            Ok("14.5.90", SetupWindow.ParseOwnDay("14.5.90")?.Year == 1990);
            Ok("3.3.1977", SetupWindow.ParseOwnDay("3.3.1977")?.Year == 1977);
            Ok("29.02. ohne Jahr", SetupWindow.ParseOwnDay("29.02.") != null);
            foreach (var t in new[] { "", "14", "31.04.", "29.02.2023", "32.1.2000", "1.13.", "abc", "1.1.3000", "1.1.1700" }) Ok("ungültig: " + t, SetupWindow.ParseOwnDay(t) == null);
            var leap = new OwnDay { Day = 29, Month = 2, Year = 2000 };
            Same("29. Februar im normalen Jahr", D("2027-02-28"), Feste.NextDay(leap, D("2027-01-01")));
            Same("29. Februar im Schaltjahr", D("2028-02-29"), Feste.NextDay(leap, D("2028-01-01")));
            Same("heute zählt noch", D("2027-05-14"), Feste.NextDay(new OwnDay { Day = 14, Month = 5 }, D("2027-05-14")));
            Same("Alter", "wird 50", Feste.AgeText(new OwnDay { Birthday = true, Day = 1, Month = 1, Year = 1977 }, D("2027-01-01")));
        }

        // ---------------- Einstellungen ----------------
        static void SettingsFile()
        {
            string file = Path.Combine(dir, "einstellungen.json");
            var s = Settings.Load();
            Ok("Erststart hat Standardwerte", s.SeasonsOn && s.FeastsChristian && !s.FeastsMuslim && s.OwnDaySoon == 3 && s.OwnDays != null);
            s.OwnDays.Add(new OwnDay { Name = "Mama", Day = 3, Month = 3, Year = 1977 });
            s.SeasonStrength = "viel"; s.RingMax = 4; s.SpotifyRefreshToken = "test-refresh-123";
            s.Save();
            Ok("Token steht nicht im Klartext in der Datei", !File.ReadAllText(file).Contains("test-refresh-123"));
            var r = Settings.Load();
            Ok("Werte kommen zurück", r.OwnDays.Count == 1 && r.OwnDays[0].Name == "Mama" && r.SeasonStrength == "viel" && r.RingMax == 4);
            Same("Token kommt zurück", "test-refresh-123", r.SpotifyRefreshToken);
            r.Save();   // jetzt gibt es eine Sicherung
            File.WriteAllText(file, "{ kaputt");
            Same("kaputte Datei: Sicherung greift", "viel", Settings.Load().SeasonStrength);
            Ok("kaputte Datei bleibt aufgehoben", File.Exists(file + ".bad"));
            File.WriteAllText(file, "{\"OwnDays\":null,\"SeasonsOff\":null,\"LiveRank\":null,\"LivePlace\":null,\"GitHubAlerts\":null,\"FocusHold\":null,\"DashboardTiles\":null,\"Cats\":null}");
            var old = Settings.Load();
            Ok("leere Listen aus alten Dateien", old.OwnDays != null && old.SeasonsOff != null && old.GitHubAlerts != null && old.FocusHold != null && old.DashboardTiles != null && old.Cats != null);
        }

        // ---------------- Freie Tage ----------------
        // amtliche Termine 2027/2028 je Bundesland (OpenHolidays, abgerufen am 22.12.2026; nur landesweite Feiertage)
        const string Official = @"
BB 2027 0101 0326 0328 0329 0501 0506 0516 0517 1003 1031 1225 1226
BB 2028 0101 0414 0416 0417 0501 0525 0604 0605 1003 1031 1225 1226
BE 2027 0101 0308 0326 0329 0501 0506 0517 1003 1225 1226
BE 2028 0101 0308 0414 0417 0501 0525 0605 0617 1003 1225 1226
BW 2027 0101 0106 0326 0329 0501 0506 0517 0527 1003 1101 1225 1226
BW 2028 0101 0106 0414 0417 0501 0525 0605 0615 1003 1101 1225 1226
BY 2027 0101 0106 0326 0329 0501 0506 0517 0527 0815 1003 1101 1225 1226
BY 2028 0101 0106 0414 0417 0501 0525 0605 0615 0815 1003 1101 1225 1226
HB 2027 0101 0326 0329 0501 0506 0517 1003 1031 1225 1226
HB 2028 0101 0414 0417 0501 0525 0605 1003 1031 1225 1226
HE 2027 0101 0326 0329 0501 0506 0517 0527 1003 1225 1226
HE 2028 0101 0414 0417 0501 0525 0605 0615 1003 1225 1226
HH 2027 0101 0326 0329 0501 0506 0517 1003 1031 1225 1226
HH 2028 0101 0414 0417 0501 0525 0605 1003 1031 1225 1226
MV 2027 0101 0308 0326 0329 0501 0506 0517 1003 1031 1225 1226
MV 2028 0101 0308 0414 0417 0501 0525 0605 1003 1031 1225 1226
NI 2027 0101 0326 0329 0501 0506 0517 1003 1031 1225 1226
NI 2028 0101 0414 0417 0501 0525 0605 1003 1031 1225 1226
NW 2027 0101 0326 0329 0501 0506 0517 0527 1003 1101 1225 1226
NW 2028 0101 0414 0417 0501 0525 0605 0615 1003 1101 1225 1226
RP 2027 0101 0326 0329 0501 0506 0517 0527 1003 1101 1225 1226
RP 2028 0101 0414 0417 0501 0525 0605 0615 1003 1101 1225 1226
SH 2027 0101 0326 0329 0501 0506 0517 1003 1031 1225 1226
SH 2028 0101 0414 0417 0501 0525 0605 1003 1031 1225 1226
SL 2027 0101 0326 0329 0501 0506 0517 0527 0815 1003 1101 1225 1226
SL 2028 0101 0414 0417 0501 0525 0605 0615 0815 1003 1101 1225 1226
SN 2027 0101 0326 0329 0501 0506 0517 1003 1031 1117 1225 1226
SN 2028 0101 0414 0417 0501 0525 0605 1003 1031 1122 1225 1226
ST 2027 0101 0106 0326 0329 0501 0506 0517 1003 1031 1225 1226
ST 2028 0101 0106 0414 0417 0501 0525 0605 1003 1031 1225 1226
TH 2027 0101 0326 0329 0501 0506 0517 0920 1003 1031 1225 1226
TH 2028 0101 0414 0417 0501 0525 0605 0920 1003 1031 1225 1226";

        static void FreeDaysTest()
        {
            foreach (var line in Official.Split('\n').Select(l => l.Trim()).Where(l => l != ""))
            {
                var p = line.Split(' ');
                Same("Feiertage " + p[0] + " " + p[1], string.Join(" ", p.Skip(2)), string.Join(" ", FreeDays.Holidays(int.Parse(p[1]), p[0]).Keys.Select(d => d.ToString("MMdd"))));
            }
            Same("16 Bundesländer", 16, FreeDays.Lands.Length);
            Ok("ohne Bundesland nichts", FreeDays.Holidays(2027, "").Count == 0 && FreeDays.Tomorrow(D("2026-12-24"), "") == null && FreeDays.Coming(D("2026-12-24"), "", true, null).Count == 0);
            string News(string day, string land) { var n = FreeDays.Tomorrow(D(day), land); return n == null ? null : n.Title + ": " + n.Sub; }
            Same("Heiligabend 2026", "Morgen frei: 1. Weihnachtstag · 3 Tage am Stück", News("2026-12-24", "BY"));
            Same("1. Weihnachtstag: nur noch Wochenende", null, News("2026-12-25", "BY"));
            Same("normaler Freitag", null, News("2027-01-15", "BY"));
            Same("Gründonnerstag", "Morgen frei: Karfreitag · 4 Tage am Stück", News("2027-03-25", "NW"));
            Same("Ostersonntag", "Morgen frei: Ostermontag", News("2027-03-28", "NW"));
            Same("Freitag vor Pfingsten", "Langes Wochenende: Pfingstmontag · 3 Tage am Stück", News("2027-05-14", "NW"));
            Same("Feiertag am Samstag zählt nicht", null, News("2027-04-30", "NW"));
            Same("Dreikönig nur in drei Ländern", null, News("2027-01-05", "NW"));
            Same("Dreikönig in Bayern", "Morgen frei: Heilige Drei Könige", News("2027-01-05", "BY"));
            Same("Buß- und Bettag", "Morgen frei: Buß- und Bettag", News("2027-11-16", "SN"));
            Same("Neujahr über den Jahreswechsel", "Morgen frei: Neujahr · 3 Tage am Stück", News("2026-12-31", "HE"));
            Same("Brückentage Bayern 2027", "0507 0528", string.Join(" ", FreeDays.Bridges(D("2027-01-01"), D("2027-12-31"), "BY").Select(b => b.Day.ToString("MMdd"))));
            Ok("jeder Brückentag bringt mindestens vier Tage", FreeDays.Lands.All(l => FreeDays.Bridges(D("2026-01-01"), D("2030-12-31"), l.Key).All(b => b.Free >= 4 && !FreeDays.IsFree(b.Day, l.Key))));

            var school = FreeDays.ParseSchool("[{\"startDate\":\"2026-12-24\",\"endDate\":\"2027-01-08\",\"name\":[{\"language\":\"DE\",\"text\":\"Weihnachtsferien\"}]},{\"startDate\":\"quatsch\",\"endDate\":\"2027-01-08\"},{\"startDate\":\"2027-02-08\",\"endDate\":\"2027-02-01\"},{}]");
            Same("Ferien gelesen, Unsinn übersprungen", "Weihnachtsferien 24.12. – 08.01.", string.Join("|", school.Select(e => e.Name + " " + FreeDays.DateText(e))));
            var list = FreeDays.Coming(D("2026-12-28"), "BY", true, school);
            Same("laufende Ferien stehen oben", "Weihnachtsferien", list[0].Name);
            Ok("Liste ist nach Datum sortiert und reicht ein Jahr", list.Zip(list.Skip(1), (a, b) => a.From <= b.From).All(x => x) && list.All(e => e.From <= D("2027-12-28")));
            Same("Datum eines einzelnen Tags", "Fr 25.12.", FreeDays.DateText(new FreeEntry { From = D("2026-12-25"), To = D("2026-12-25") }));
        }

        // ---------------- Hinweise im Kreis ----------------
        static void RingHintTest()
        {
            foreach (var (id, cat, want) in new[]
            {
                ("spotlight-claude", "claude", "claude"), ("spotlight-claudewait", "claude", "claude"), ("claude-toast", "claude", "claude"), ("timerdone", "timer", "timer"), ("spotlight-timer", "timer", "timer"),
                ("gh-ci-ci-42", "github", "github"), ("cal-alert", "reminder", "calendar"), ("dl-done", "download", "download"), ("game-done", "download", "download"),
                ("countdown-today", "reminder", "days"), ("free-tomorrow", "other", "days"), ("ownday-Mama", "reminder", "days"), ("again-1", "reminder", "calendar"), ("again-1", "claude", "claude"),
                ("msg", "message", null), ("spotlight-message", "message", null), ("again-1", "message", null), ("call-in", "call", null), ("volume", "other", null), ("clip", "copy", null), ("gh-prc-1", "github", null), (null, null, null)
            }) Same("Kreis zu " + (id ?? "leer") + "/" + cat, want, RingRules.KindOf(id, cat));
            Ok("wichtig: Claude wartet, Timer, Lauf fehlgeschlagen", RingRules.Important("spotlight-claudewait", "claude", false) && RingRules.Important("timerdone", "timer", false) && RingRules.Important("gh-ci-1", "github", true));
            Ok("nicht wichtig: Claude fertig, Lauf grün, Download", !RingRules.Important("spotlight-claude", "claude", false) && !RingRules.Important("gh-ci-1", "github", false) && !RingRules.Important("dl-done", "download", true));
            Same("Dauer normal", 5.0, RingRules.Seconds(5, false));
            Same("Dauer wichtig", 16.0, RingRules.Seconds(8, true));
            Same("Dauer wichtig, mindestens", 12.0, RingRules.Seconds(3, true));
            Same("Untertitel ohne Tippen", "Download fertig · 24 MB", RingRules.ShortSub("Download fertig · 24 MB · Tippen zum Öffnen"));
            Same("leerer Untertitel", "", RingRules.ShortSub(null));
            var s = new Settings { RingHintStyle = "bunt", RingHintMain = null };
            Settings.Fix(s);
            Ok("unbekannter Stil wird Breit, leere Liste bleibt heil", s.RingHintStyle == "wide" && s.RingHintMain != null && s.RingHints);
        }

        // ---------------- Schlummern ----------------
        static void SnoozeTest()
        {
            var now = D("2026-12-22T14:32:00");
            Same("10 Minuten", D("2026-12-22T14:42:00"), Snooze.Due("10", now));
            Same("1 Stunde", D("2026-12-22T15:32:00"), Snooze.Due("60", now));
            Same("Morgen um 9", D("2026-12-23T09:00:00"), Snooze.Due("morgen", now));
            Same("Morgen, am Jahresende", D("2027-01-01T09:00:00"), Snooze.Due("morgen", D("2026-12-31T23:50:00")));
            Same("nachts um eins ist der kommende Morgen gemeint", D("2026-12-23T09:00:00"), Snooze.Due("morgen", D("2026-12-23T01:00:00")));
            foreach (var c in new[] { "message", "reminder", "download", "github", "claude" }) Ok("darf schlummern: " + c, Snooze.Allowed("x", c));
            foreach (var c in new[] { "call", "copy", "timer", "device", "other" }) Ok("darf nicht schlummern: " + c, !Snooze.Allowed("x", c));
            Ok("Rückfrage von Claude und Regen nicht", !Snooze.Allowed("claude-wait", "claude") && !Snooze.Allowed("x", "claude", "claudewait") && !Snooze.Allowed("rain-soon", "reminder"));

            var h = new SnoozedHint { Category = "reminder", Title = "Zahnarzt", Sub = "in 15 Min · 14:45 · Praxis am Markt", At = now, EventAt = D("2026-12-22T14:45:00") };
            Same("Termin neu gerechnet", "in 3 Minuten · 14:45 · Praxis am Markt", Snooze.SubText(h, now.AddMinutes(10)));
            Same("Termin läuft schon", "seit 47 Minuten · 14:45 · Praxis am Markt", Snooze.SubText(h, now.AddMinutes(60)));
            Same("Termin lange vorbei", "war heute um 14:45 · Praxis am Markt", Snooze.SubText(h, now.AddHours(3)));
            Same("Termin war gestern", "war am 22.12. um 14:45 · Praxis am Markt", Snooze.SubText(h, D("2026-12-23T09:00:00")));
            var m = new SnoozedHint { Category = "message", Title = "Lena", Sub = "Kommst du später?", At = now, Due = D("2026-12-23T09:00:00") };
            Same("Nachricht am selben Tag", "Kommst du später? · von 14:32", Snooze.SubText(m, now.AddHours(1)));
            Same("Nachricht am nächsten Tag", "Kommst du später? · von gestern 14:32", Snooze.SubText(m, m.Due));
            Same("Liste: morgen", "morgen 9:00", Snooze.DueText(m.Due, now));
            Same("Liste: heute", "14:42", Snooze.DueText(now.AddMinutes(10), now));

            string file = Path.Combine(dir, "geschlummert.dat");
            Snooze.Save(new List<SnoozedHint> { h, m });
            string raw = File.ReadAllText(file);
            Ok("Datei verrät nichts", !raw.Contains("Zahnarzt") && !raw.Contains("Lena") && !raw.Contains("Title"));
            var back = Snooze.Load();
            Ok("nach dem Neustart wieder da", back.Count == 2 && back[0].Title == "Zahnarzt" && back[0].EventAt == h.EventAt && back[1].Due == m.Due);
            File.WriteAllText(file, "kaputt");
            Same("kaputte Datei", 0, Snooze.Load().Count);
            Snooze.Save(new List<SnoozedHint>());
            Ok("leer: Datei weg", !File.Exists(file));
        }

        // ---------------- Sicherung ----------------
        static void BackupTest()
        {
            // jedes Feld ist genau einmal eingeteilt: mitnehmen oder nie
            var all = typeof(Settings).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Select(p => p.Name).ToList();
            var sorted = Backup.Groups.SelectMany(g => g.Names).Concat(Backup.Never).ToList();
            Same("Felder ohne Entscheidung für die Sicherung", "", string.Join(" ", all.Except(sorted)));
            Same("Felder, die es nicht gibt", "", string.Join(" ", sorted.Except(all)));
            Same("doppelt eingeteilt", "", string.Join(" ", sorted.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key)));
            var risky = new[] { "Token", "Secret", "Key", "Client", "Refresh", "Url", "Vault", "City", "Seen", "Session" };
            Same("nichts Verdächtiges in den Gruppen", "", string.Join(" ", Backup.Groups.SelectMany(g => g.Names).Where(n => risky.Any(r => n.Contains(r, StringComparison.Ordinal)))));

            string photo = Path.Combine(dir, "Mimi Geheimpfad.png");
            File.WriteAllBytes(photo, new byte[] { 1, 2, 3, 4 });
            var a = Settings.Fix(new Settings());
            a.AccentColor = "#123456"; a.Scale = 1.2; a.AlertSize = "ios"; a.RingMax = 3; a.FreeLand = "HE";
            a.Hotkeys["test"] = "Ctrl+Alt+T";
            a.Cats = new List<CatConfig> { new CatConfig { Name = "Mimi", UsePhoto = true, PhotoPath = photo }, new CatConfig { Name = "Tom", UsePhoto = true, PhotoPath = Path.Combine(dir, "weg.png") } };
            a.OwnDays.Add(new OwnDay { Name = "Mama", Day = 3, Month = 3 }); a.FeastsMuslim = true;
            a.SpotifyRefreshToken = "geheim-1"; a.CalendarUrls = new List<string> { "https://geheim-2.example/kalender.ics" }; a.WeatherCity = "Geheimstadt"; a.PrompterText = "geheim-3"; a.PosX = 77;
            string json = Backup.Export(a, false, "2.6.0", D("2026-12-22T12:00:00"));
            Ok("Datei ohne Zugänge, Adressen, Orte und Pfade", !json.ToLowerInvariant().Contains("geheim"));
            Ok("eigene Tage und Religion nur auf Wunsch", !json.Contains("Mama") && !json.Contains("OwnDays") && !json.Contains("Feasts") && Backup.Export(a, true, "", D("2026-12-22")).Contains("Mama"));

            var f = Backup.Read(json, out var err);
            Ok("lässt sich lesen", f != null && err == null && f.Version == "2.6.0" && f.At == D("2026-12-22T12:00:00") && !Backup.Has(f, Backup.DaysKey) && Backup.Has(f, "cats"));
            string photos = Path.Combine(dir, "Katzen");
            var b = Settings.Fix(new Settings());
            b.OwnDays.Add(new OwnDay { Name = "Papa", Day = 1, Month = 1 }); b.SpotifyRefreshToken = "bleibt"; b.RingMax = 7; b.PosX = 5;
            Backup.Apply(f, b, new[] { "look", "cats", Backup.DaysKey }, photos);
            Ok("gewählte Bereiche übernommen", b.AccentColor == "#123456" && b.Scale == 1.2 && b.Cats.Count == 2 && b.Cats[0].Name == "Mimi");
            Ok("nicht gewählte bleiben", b.RingMax == 7 && b.AlertSize != "ios" && !b.Hotkeys.ContainsKey("test") && b.FreeLand == "");
            Ok("Zugänge, eigene Tage und Platz bleiben", b.SpotifyRefreshToken == "bleibt" && b.OwnDays.Count == 1 && b.OwnDays[0].Name == "Papa" && b.PosX == 5);
            Ok("Katzenfoto ist mitgekommen", b.Cats[0].UsePhoto && b.Cats[0].PhotoPath.StartsWith(photos) && File.ReadAllBytes(b.Cats[0].PhotoPath).Length == 4);
            Ok("fehlendes Foto: gezeichnete Katze", !b.Cats[1].UsePhoto && b.Cats[1].PhotoPath == "");

            Same("fremde Datei", null, Backup.Read("{\"name\":\"etwas\"}", out err));
            Ok("fremde Datei mit Erklärung", !string.IsNullOrEmpty(err));
            Same("kaputte Datei", null, Backup.Read("{ kaputt", out _));
            Same("Liste statt Sicherung", null, Backup.Read("[1,2]", out _));
            Same("neuere Fassung", null, Backup.Read(json.Replace("\"Format\": 1", "\"Format\": 2"), out _));
            var odd = Backup.Read("{\"App\":\"DieGeileInsel\",\"Format\":1,\"Settings\":{\"Scale\":500,\"PageWide\":\"breit\",\"Hotkeys\":null,\"Cats\":[null,{\"Name\":\"X\",\"UsePhoto\":true,\"PhotoPath\":\"..\\\\..\\\\boese.exe\"}],\"SpotifyRefreshTokenEnc\":\"fremd\",\"Extensions\":[\"boese\"]},\"Photos\":{\"..\\\\..\\\\boese.exe\":\"AAAA\"}}", out _);
            var c = Settings.Fix(new Settings()); string enc = c.SpotifyRefreshTokenEnc; double wide = c.PageWide;
            Backup.Apply(odd, c, Backup.Groups.Select(g => g.Key).ToList(), photos);
            Ok("verrückte Werte werden begrenzt oder übersprungen", c.Scale == 2 && c.PageWide == wide && c.Hotkeys != null, c.Scale + " " + c.PageWide);
            Ok("nur Bilder als Foto, nichts außerhalb der Liste", c.Cats.Count == 1 && !c.Cats[0].UsePhoto && c.SpotifyRefreshTokenEnc == enc && (c.Extensions == null || !c.Extensions.Contains("boese")) && !Directory.GetFiles(dir, "*.exe", SearchOption.AllDirectories).Any(x => x.Contains("boese")));
        }

        // ---------------- Update ----------------
        static void Updates()
        {
            string h = new string('a', 64), text = new string('b', 64) + "  andere.exe\r\n" + h.ToUpper() + "  DynamicIsland.exe\r\n";
            Same("Prüfsumme gefunden", h, AppUpdate.SumFor(text, "DynamicIsland.exe"));
            Same("Prüfsumme mit Stern", h, AppUpdate.SumFor(h + " *DynamicIsland.exe\n", "DynamicIsland.exe"));
            Same("Prüfsumme fehlt", null, AppUpdate.SumFor(new string('b', 64) + "  andere.exe", "DynamicIsland.exe"));
            Same("leerer Text", null, AppUpdate.SumFor("", "DynamicIsland.exe"));
            Same("halbe Prüfsumme zählt nicht", null, AppUpdate.SumFor("abc123  DynamicIsland.exe", "DynamicIsland.exe"));
            string exe = Path.Combine(dir, "x.exe"), alt = exe + ".alt";
            File.WriteAllText(exe, "abc"); File.WriteAllText(alt, "vorher");
            Same("SHA-256 von „abc“", "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", AppUpdate.HashOf(exe));
            AppUpdate.Swap(exe, alt);
            Ok("Rückweg tauscht beide Dateien", File.ReadAllText(exe) == "vorher" && File.ReadAllText(alt) == "abc" && !File.Exists(exe + ".tausch"));
            File.Delete(alt);
            bool threw = false; try { AppUpdate.Swap(exe, alt); } catch (IOException) { threw = true; }
            Ok("Tausch ohne vorige Version lässt alles stehen", threw && File.ReadAllText(exe) == "vorher");
            Ok("selbst gebaut: kein Rückweg", !AppUpdate.CanGoBack);
        }

        // ---------------- Zwischenablage ----------------
        static void Clip()
        {
            foreach (var t in new[] { "Sommer2026", "aB3dE5fG", "p4ss-wort!", "sk1a2b3c4d5e6f7g8h" }) Ok("sieht geheim aus: " + t, ClipGuard.LooksSecret(t));
            foreach (var t in new[] { "Hallo", "Donaudampfschifffahrt", "+49 170 1234567", "01701234567", "https://example.com/Ab12", "Treffen um 12 Uhr", "22.12.2026", "" }) Ok("nicht geheim: " + t, !ClipGuard.LooksSecret(t));
            var plain = new DataObject(DataFormats.UnicodeText, "x");
            Ok("normaler Text", !ClipGuard.Marked(plain));
            var pm = new DataObject(DataFormats.UnicodeText, "x"); pm.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream(new byte[4]));
            Ok("Passwort-Manager", ClipGuard.Marked(pm));
            DataObject History(int v) { var o = new DataObject(DataFormats.UnicodeText, "x"); o.SetData("CanIncludeInClipboardHistory", new MemoryStream(BitConverter.GetBytes(v))); return o; }
            Ok("nicht in den Verlauf", ClipGuard.Marked(History(0)));
            Ok("darf in den Verlauf", !ClipGuard.Marked(History(1)));
        }

        // ---------------- Regen ----------------
        static void Rain()
        {
            var now = D("2026-12-22T14:07");
            List<(DateTime, double, int)> Steps(params double[] mm) => mm.Select((x, i) => (D("2026-12-22T14:00").AddMinutes(i * 15), x, 0)).ToList();
            Ok("trocken", WeatherService.RainSoon(Steps(0, 0, 0, 0), now) == null);
            Ok("regnet schon", WeatherService.RainSoon(Steps(1, 1, 0, 0), now) == null);
            Same("Regen in etwa 10 Minuten (gerundet)", 10, WeatherService.RainSoon(Steps(0, 0.5, 1, 1), now)?.Minutes ?? -1);
            Ok("erst in 38 Minuten: keine Warnung", WeatherService.RainSoon(Steps(0, 0, 0, 2), now) == null);
        }

        // ---------------- Protokoll ----------------
        static void Logging()
        {
            string log = Path.Combine(dir, "fehler.log"), old = Path.Combine(dir, "fehler.alt.log");
            if (File.Exists(log)) File.Delete(log);
            var net = new HttpRequestException("Name nicht gefunden", new SocketException(11001));
            Ok("kein Internet erkannt", Program.IsOffline(net) && Program.IsOffline(new AggregateException(net)) && Program.IsOffline(new TaskCanceledException("x", new TimeoutException())));
            Ok("echte Fehler nicht verschluckt", !Program.IsOffline(new InvalidOperationException()) && !Program.IsOffline(new HttpRequestException("x", null, System.Net.HttpStatusCode.InternalServerError)) && !Program.IsOffline(new AggregateException(net, new InvalidOperationException())));
            for (int i = 0; i < 20; i++) Program.Log(new HttpRequestException("Nr. " + i, new SocketException(11001)));
            Same("20 Verbindungsfehler geben eine Zeile", 1, File.ReadAllText(log).Split("Keine Verbindung").Length - 1);
            File.WriteAllText(log, new string('x', 600 * 1024));
            Program.Log(new InvalidOperationException("danach"));
            Ok("volles Protokoll wird umbenannt", File.Exists(old) && new FileInfo(log).Length < 4096 && File.ReadAllText(log).Contains("danach"));
        }

        // ---------------- Schnittstelle ----------------
        static async Task Api()
        {
            int calls = 0; string lastBody = null;
            var api = new LocalApi { Query = (p, q) => p == "/state" ? "{\"ok\":true}" : null };
            api.Start((p, q, b) => { Interlocked.Increment(ref calls); lastBody = b; });
            Ok("läuft", api.Running);
            string url = "http://localhost:" + LocalApi.Port;
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
            Same("/state", "{\"ok\":true}", await http.GetStringAsync(url + "/state"));

            // eine Verbindung kündigt Inhalt an und schickt nie etwas
            using (var stuck = new TcpClient("localhost", LocalApi.Port))
            {
                var head = Encoding.ASCII.GetBytes($"POST /show?id=x HTTP/1.1\r\nHost: localhost:{LocalApi.Port}\r\nContent-Length: 10\r\n\r\n");
                stuck.GetStream().Write(head, 0, head.Length);
                await Task.Delay(200);
                var w = Stopwatch.StartNew();
                try { await http.GetStringAsync(url + "/state"); } catch { }
                Ok("hängende Verbindung hält andere nicht auf", w.ElapsedMilliseconds < 1000, w.ElapsedMilliseconds + " ms");
            }

            string big = "{\"text\":\"" + new string('ä', 200_000) + "\"}";
            await http.PostAsync(url + "/claude", new StringContent(big, Encoding.UTF8, "application/json"));
            Ok("großer Inhalt mit Umlauten kommt ganz an", lastBody == big, lastBody?.Length);

            using (var web = new HttpRequestMessage(HttpMethod.Get, url + "/state"))
            {
                web.Headers.Add("Sec-Fetch-Site", "cross-site");
                Same("Aufruf aus einer Webseite", 403, (int)(await http.SendAsync(web)).StatusCode);
            }

            // Ereignis-Strom: einer liest, einer verschwindet
            using var live = new HttpClient();
            using var read = new StreamReader(await live.GetStreamAsync(url + "/events"));
            var gone = new HttpClient(); var goneStream = await gone.GetStreamAsync(url + "/events"); gone.Dispose(); goneStream.Dispose();
            Ok("Zuhörer verbunden", api.HasListeners);
            for (int i = 0; i < 40; i++) api.Broadcast("tap", new { type = "tap", id = "n" + i + "!" });
            var got = new List<string>();
            using var limit = new CancellationTokenSource(5000);
            try { while (got.Count < 40) { var line = await read.ReadLineAsync(limit.Token); if (line == null) break; if (line.StartsWith("data:")) got.Add(line); } } catch (OperationCanceledException) { }
            Ok("Ereignisse kommen vollständig und der Reihe nach", got.Count == 40 && got.Select((x, i) => x.Contains("n" + i + "!")).All(x => x), string.Join(" | ", got));
            api.Stop();
            Ok("beendet", !api.Running);
        }
    }
}
