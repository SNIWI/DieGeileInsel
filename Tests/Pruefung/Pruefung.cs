using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace DynamicIsland.Pruefung
{
    /// <summary>
    /// Automatische Prüfungen der Teile ohne Oberfläche: Feiertage, eigene Tage, freie Tage, Schlummern, Sicherung, Claude-Büro, Einstellungen, Update, Zwischenablage,
    /// Regenwarnung, Protokoll und lokale Schnittstelle. Alles in einem eigenen Datenordner, nie in dem der echten Island.
    /// Rückgabe 0 = alles in Ordnung, 1 = mindestens eine Prüfung falsch.
    /// </summary>
    static partial class Pruefung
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

        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args.Length == 2 && args[0] == "bilder") return Pictures(args[1]);   // PruefungBilder.cs
            dir = Path.Combine(Path.GetTempPath(), "insel-pruefung-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            Environment.SetEnvironmentVariable("INSEL_DATEN", dir);
            Environment.SetEnvironmentVariable("INSEL_CLAUDE", Path.Combine(dir, "claude"));   // nie die echten Einstellungen von Claude Code
            Environment.SetEnvironmentVariable("INSEL_API_PORT", "7896");
            Environment.SetEnvironmentVariable("INSEL_INSTANZ", "pruefung");
            try
            {
                Run("Haupttakt", Ticks);
                Run("Feiertage", Holidays);
                Run("Was gilt wann", Current);
                Run("Eigene Tage", OwnDays);
                Run("Einstellungen", SettingsFile);
                Run("Zurück zur vorigen Version", WayBack);
                Run("Spiel-Stile", GameTest);
                Run("Zelda Pro", ProTest);
                Run("Nur Farben, Animationen, Kratzbaum", PlainTest);
                Run("Aussehen der Kreise", RingLookTest);
                Run("Licht am Rand", LightTest);
                Run("Countdown- und Timer-Ring", ElapsedTest);
                Run("Was im Kreis startet", RingStartTest);
                Run("Hüpfen und Seite der Katzen", HopTest);
                Run("Zelda-Layouts: Größe", LayoutSizeTest);
                Run("Schreine", ShrineTest);
                Run("Seiten der Layouts", PagesTest);
                Run("Karte als Uhr", RimRulesTest);
                Run("Karte mit der Maus", RimMouseTest);
                Run("Ausfalten beim Drüberfahren", PeekTest);
                Run("Licht je Anlass", LightWhyTest);
                Run("Freie Tage", FreeDaysTest);
                Run("Hinweise im Kreis", RingHintTest);
                Run("Schlummern", SnoozeTest);
                Run("Modi", ModesTest);
                Run("Modi: Übernahme", ModesMoveTest);
                Run("AirPods", PodsTest);
                Run("Sicherung", BackupTest);
                Run("Büro: Ablauf", OfficeFlow);
                Run("Büro: Hooks überholen sich", OfficeRaces);
                Run("Büro: nur alte Hooks", OfficeOldHooks);
                Run("Büro: Verläufe", OfficeFiles);
                Run("Büro: Aufräumen", OfficeTidy);
                Run("Büro: Fragen", OfficeQuestions);
                Run("Büro: Chat öffnen", OfficeWindowPick);
                Run("Büro: Karte beim Präsentieren", OfficeCardPoints);
                Run("Büro: Punkte", OfficePoints);
                Run("Büro: Hooks eintragen", OfficeHooks);
                Run("Büro am Rand", OfficeFold);
                Run("Büro als Seite", OfficeSize);
                Run("Büro: Figuren", OfficeFigures);
                Run("Update", Updates);
                Run("Zwischenablage", Clip);
                Run("Regenwarnung", Rain);
                Run("Zwischenablage leihen", ClipLoans);
                Run("Protokoll", Logging);
                Run("Schnittstelle", () => Api().GetAwaiter().GetResult());
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine(bad == 0 ? $"Alles in Ordnung: {good} Prüfungen." : $"{bad} von {good + bad} Prüfungen falsch.");
            return bad == 0 ? 0 : 1;
        }

        static void Run(string name, Action test)
        {
            if (Environment.GetEnvironmentVariable("INSEL_NUR") is { Length: > 0 } only && !name.Contains(only)) return;   // nur diesen Teil prüfen
            // INSEL_TEIL=1, 2 oder 3: drei Läufe gleichzeitig statt eines langen; die langsamen Bilder-Prüfungen sind auf 1 und 2 verteilt
            string share = name == "Spiel-Stile" ? "1" : name is "Büro: Figuren" or "Zelda-Layouts: Größe" or "Büro: Karte beim Präsentieren" ? "2" : "3";
            if (Environment.GetEnvironmentVariable("INSEL_TEIL") is { Length: > 0 } part && part != share) return;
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
            OfficeFeast();
        }

        /// <summary>Womit sich das Claude-Büro schmückt: Was es nicht kennt, lässt den Winter darunter stehen.</summary>
        static void OfficeFeast()
        {
            var s = new Settings { FeastsMuslim = true, FeastsJewish = true };
            string At(string when) { Feste.Fake(D(when), 60); var t = Feste.ForOffice(s); Feste.FakeOff(); return t; }
            void Is(string what, string want, string when) => Same("Büro, " + what, want, At(when));
            Is("Wintertag", "winter", "2027-01-20T12:00");
            Is("Advent", "winter", "2026-12-23T12:00");
            Is("Heiligabend", "xmas", "2026-12-24T09:00");
            Is("zweiter Feiertag abends", "xmas", "2026-12-26T23:00");
            Is("nach Weihnachten", "winter", "2026-12-27T00:01");
            Is("Silvester vor 18 Uhr", "winter", "2026-12-31T17:59");
            Is("Silvester ab 18 Uhr", "nye", "2026-12-31T18:01");
            Is("Neujahr 0:30", "nye", "2027-01-01T00:30");
            Is("Neujahr 1:30", "winter", "2027-01-01T01:30");
            Is("Halloween", "halloween", "2026-10-31T20:00");
            Is("Sommer", null, "2027-07-01T12:00");
            Is("Ostern", null, "2027-03-28T12:00");
            s.OwnDays.Add(new OwnDay { Me = true, Day = 24, Month = 12 });
            Is("Geburtstag an Heiligabend", "xmas", "2026-12-24T09:00");
            s.OwnDays.Clear();
            s.OwnDays.Add(new OwnDay { Name = "Stiller Tag", Birthday = false, Look = "candle", Day = 25, Month = 12 });
            Is("stiller Tag an Weihnachten", null, "2026-12-25T09:00");
            s.OwnDays.Clear();
            s.SeasonsOff.Add("xmas");
            Is("Weihnachten abgewählt", "winter", "2026-12-25T12:00");
            s.SeasonOffice = false;
            Is("Schalter aus", null, "2026-12-31T20:00");
            s.SeasonOffice = true; s.SeasonsOn = false;
            Is("Jahreszeiten aus", null, "2026-12-31T20:00");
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

        // ---------------- Zurück zur vorigen Version und wieder her ----------------
        static void WayBack()
        {
            string file = Path.Combine(dir, "einstellungen.json"), kept = Settings.KeptPath(AppUpdate.CurrentText), later = Settings.KeptPath("99.0.0");
            var s = Settings.Fix(new Settings());
            s.OwnDays.Add(new OwnDay { Name = "Mama", Day = 3, Month = 3 }); s.RingMax = 4; s.AccentColor = "#111111"; s.SpotifyRefreshToken = "test-refresh-123";
            s.Countdowns.Add(new CountdownItem { Name = "Urlaub", Date = "2027-02-14", Important = true });
            s.Countdowns.Add(new CountdownItem { Name = "Umzug", Date = "2027-05-01", Important = true });
            s.Hotkeys["weg"] = "Ctrl+Alt+W";
            s.Save();
            s.Keep(AppUpdate.CurrentText);
            Ok("aufgehobener Stand ohne Token im Klartext", File.Exists(kept) && !File.ReadAllText(kept).Contains("test-refresh-123"));

            // die ältere Version speichert ohne die neuen Felder, danach ändert jemand etwas
            var old = JsonNode.Parse(File.ReadAllText(file)).AsObject();
            foreach (var n in new[] { "OwnDays", "RingMax", "UpdateSkipped" }) old.Remove(n);
            foreach (var c in old["Countdowns"].AsArray()) c.AsObject().Remove("Important");
            old["Countdowns"][1]["Date"] = "2027-06-01";
            old["AccentColor"] = "#222222"; old["Hotkeys"].AsObject().Remove("weg");
            File.WriteAllText(file, old.ToJsonString());
            File.WriteAllText(later, "{\"Zukunft\":1}");
            var r = Settings.Load();
            Ok("neue Felder sind wieder da", r.OwnDays.Count == 1 && r.OwnDays[0].Name == "Mama" && r.RingMax == 4);
            Ok("in der alten Version Geändertes gilt", r.AccentColor == "#222222" && !r.Hotkeys.ContainsKey("weg") && r.Countdowns[1].Date == "2027-06-01");
            Ok("neues Feld in einem unveränderten Eintrag", r.Countdowns.Count == 2 && r.Countdowns[0].Important && !r.Countdowns[1].Important);
            Same("Token bleibt", "test-refresh-123", r.SpotifyRefreshToken);
            Ok("aufgehobener Stand ist aufgeräumt", !File.Exists(kept));
            Ok("Stand einer neueren Version bleibt liegen", File.Exists(later) && !File.ReadAllText(file).Contains("Zukunft"));
            r.RingMax = 5; r.Save();
            Same("kein zweites Mal zurückgeholt", 5, Settings.Load().RingMax);
            File.Delete(later);

            r.Save(); s.Keep(AppUpdate.CurrentText); File.WriteAllText(file, "{ kaputt");
            Settings.Load();
            Ok("kaputte Datei: aufgehobener Stand bleibt", File.Exists(kept));
            File.Delete(kept);

            // Felder einer neueren Version
            File.WriteAllText(file, "{\"RingMax\":6,\"NeuIn27\":{\"a\":[1,2]},\"GitHubToken\":\"klartext-1\",\"SpotifyAccessToken\":\"klartext-2\"}");
            var u = Settings.Load(); u.RingMax = 7; u.Save();
            var text = File.ReadAllText(file);
            Ok("unbekannte Felder bleiben erhalten", JsonNode.Parse(text)["NeuIn27"]?["a"]?.AsArray().Count == 2 && Settings.Load().RingMax == 7);
            Ok("dabei bleibt kein Token im Klartext stehen", !text.Contains("klartext"));
            File.Delete(file);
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
            // Platz neben der Island: nichts ragt über den Rand
            Same("Full HD: acht Kreise neben drei Katzen", 8, Math.Min(8, RingFit.Cap(712, 712, 44, 294)));
            Same("kleiner Laptop: rechts weniger, damit einer aufgehen kann", 3, RingFit.Cap(435, 435, 44, 294));
            Same("breiter Hinweis in der Island: Kreise bleiben", 9, RingFit.Cap(500, 712, 44, 294));
            Same("breiter Hinweis, wirklich kein Platz", 4, RingFit.Cap(190, 712, 44, 294));
            Same("ein Kreis geht immer", 1, RingFit.Cap(60, 60, 44, 294));
            Same("gar kein Platz", 0, RingFit.Cap(30, 30, 44, 294));
            var t0 = new DateTime(2026, 12, 23, 12, 0, 0);
            RingFit.Need N(double extra, bool over = false, bool imp = false, bool isOpen = false, int s = 0) => new RingFit.Need(extra, over, imp, isOpen, t0.AddSeconds(s));
            string O(double free, params RingFit.Need[] h) => string.Concat(RingFit.Open(free, h).Select(b => b ? "1" : "0"));
            Same("alle passen", "111", O(700, N(200), N(200), N(200)));
            Same("Platz für zwei: die ältesten", "110", O(450, N(200, s: 1), N(200, s: 2), N(200, s: 3)));
            Same("Wichtiges zuerst", "011", O(450, N(200, s: 1), N(200, imp: true, s: 2), N(200, imp: true, s: 3)));
            Same("Maus darauf geht vor", "001", O(250, N(200, imp: true), N(200, isOpen: true), N(200, over: true, s: 9)));
            Same("Offenes bleibt offen", "01", O(250, N(200, s: 1), N(200, isOpen: true, s: 2)));
            Same("Lücke für einen schmalen", "101", O(300, N(200, s: 1), N(200, s: 2), N(90, s: 3)));
            for (int i = 0; i < 200; i++)   // Summe der offenen nie größer als der Platz
            {
                var rnd = new Random(i);
                var h = Enumerable.Range(0, 8).Select(x => N(rnd.Next(0, 295), rnd.Next(8) == 0, rnd.Next(3) == 0, rnd.Next(2) == 0, x)).ToList();
                double free = rnd.Next(0, 1500);
                var open = RingFit.Open(free, h);
                if (h.Where((x, j) => open[j]).Sum(x => x.Extra) > free + 0.5) Ok("offene Kreise passen immer (Lauf " + i + ")", false);
            }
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
            var risky = new[] { "Token", "Secret", "Key", "Client", "Refresh", "Url", "Vault", "City", "Seen", "Session", "Device" };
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

            // Benutzerordner und Gerätenamen
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var p = Settings.Fix(new Settings());
            p.Shortcuts = new List<ShortcutConfig> { new ShortcutConfig { Name = "Spiel", Target = Path.Combine(home, "Desktop", "Spiel.lnk") }, new ShortcutConfig { Name = "Ordner", Target = home }, new ShortcutConfig { Name = "Rechner", Target = "calc.exe" } };
            p.DeviceColors["Kims Kopfhörer"] = "#FF0000";
            string pj = Backup.Export(p, true, "2.6.0", D("2026-12-22"));
            Ok("kein Benutzerordner, kein Gerätename in der Datei", !pj.Contains(System.Text.Json.JsonEncodedText.Encode(home).ToString(), StringComparison.OrdinalIgnoreCase) && pj.Contains("%USERPROFILE%") && !pj.Contains("Kims") && !pj.Contains("DeviceColors"));
            var q = Settings.Fix(new Settings()); q.DeviceColors["Maus"] = "#00FF00";
            Backup.Apply(Backup.Read(pj, out _), q, new[] { "look", "pages" }, photos);
            Ok("Kurzbefehle gehen nach dem Laden wieder", q.Shortcuts.Count == 3 && q.Shortcuts[0].Target == Path.Combine(home, "Desktop", "Spiel.lnk") && q.Shortcuts[1].Target == home && q.Shortcuts[2].Target == "calc.exe", q.Shortcuts[0].Target);
            Ok("Gerätefarben bleiben beim Laden", q.DeviceColors.Count == 1 && q.DeviceColors.ContainsKey("Maus"));
            string Js(string t) => System.Text.Json.JsonSerializer.Serialize(t);
            Same("anderer PC, anderer Name", Js(@"D:\Leute\Tom$1\Bild.png"), Backup.ShowPaths(Backup.HidePaths(Js(@"c:\users\Jörg\Bild.png"), @"C:\Users\Jörg\"), @"D:\Leute\Tom$1"));
            Same("mit Schrägstrichen", Js("file:///%USERPROFILE%/a.html"), Backup.HidePaths(Js("file:///C:/Users/Kim/a.html"), @"C:\Users\Kim"));
            Same("ähnlicher Ordnername bleibt", Js(@"C:\Users\Kim2\a"), Backup.HidePaths(Js(@"C:\Users\Kim2\a"), @"C:\Users\Kim"));

            // Standardfarbe (leer) ist auch eine Einstellung
            var green = Settings.Fix(new Settings()); green.ChargeColor = null;
            var red = Settings.Fix(new Settings()); red.ChargeColor = "#FF0000";
            Backup.Apply(Backup.Read(Backup.Export(green, false, "", D("2026-12-22")), out _), red, new[] { "look" }, photos);
            Same("Ladefarbe bleibt ohne den Bereich", "#FF0000", red.ChargeColor);
            Backup.Apply(Backup.Read(Backup.Export(green, false, "", D("2026-12-22")), out _), red, new[] { "alerts" }, photos);
            Same("Standard-Ladefarbe wird übernommen", null, red.ChargeColor);

            // Rückgängig: genau der alte Stand, auch große Fotos, leere Werte und eigene Schreibweisen
            string big = Path.Combine(dir, "gross.png"); File.WriteAllBytes(big, new byte[5 * 1024 * 1024]);
            var u = Settings.Fix(new Settings());
            u.ChargeColor = null; u.PageScale = 0.4; u.OwnDays.Add(new OwnDay { Name = "Oma", Day = 5, Month = 5 });
            u.Shortcuts = new List<ShortcutConfig> { new ShortcutConfig { Name = "A", Target = @"%USERPROFILE%\a.txt" }, new ShortcutConfig { Name = "B", Target = Path.Combine(home, "b.txt") } };
            u.Cats = new List<CatConfig> { new CatConfig { Name = "Mimi", UsePhoto = true, PhotoPath = big } };
            string before = System.Text.Json.JsonSerializer.Serialize(u), undo = Backup.Snapshot(u, "2.6.0", D("2026-12-22"));
            red.ChargeColor = "#FF0000"; red.Cats = new List<CatConfig> { new CatConfig { Name = "Tom" } };
            Backup.Apply(Backup.Read(Backup.Export(red, true, "", D("2026-12-22")), out _), u, Backup.Groups.Select(g => g.Key).ToList(), photos);
            Ok("Laden hat etwas geändert", u.ChargeColor == "#FF0000" && u.Cats[0].Name == "Tom" && u.OwnDays.Count == 0);
            var uf = Backup.Read(undo, out _);
            Backup.Restore(uf, u);
            Ok("Rückgängig stellt alles genau wieder her", uf.Exact && System.Text.Json.JsonSerializer.Serialize(u) == before);
            Ok("normale Sicherung ist nicht „genau“", !pj.Contains("\"Exact\"") && !Backup.Read(pj, out _).Exact);
            uf.Settings["RingMax"] = System.Text.Json.JsonSerializer.SerializeToElement("vier"); uf.Settings["Scale"] = System.Text.Json.JsonSerializer.SerializeToElement(1.7);
            bool refused = false; try { Backup.Restore(uf, u); } catch (System.Text.Json.JsonException) { refused = true; }
            Ok("unlesbarer Stand ändert nichts", refused && System.Text.Json.JsonSerializer.Serialize(u) == before);
        }

        // ---------------- Claude-Büro ----------------
        /// <summary>Hook-Ereignis zum Prüfen. more: weitere Felder, z. B. "\"prompt\":\"Hallo\"".</summary>
        static JsonNode Hook(string ev, string sid, string more = "", string cwd = "laden") =>
            JsonNode.Parse("{\"hook_event_name\":\"" + ev + "\",\"session_id\":\"" + sid + "\",\"cwd\":\"C:\\\\Projekte\\\\" + cwd + "\"" + (more == "" ? "" : "," + more) + "}");
        static string Tool(string name, string id, string input = "{}") => $"\"tool_name\":\"{name}\",\"tool_use_id\":\"{id}\",\"tool_input\":{input}";
        static string By(string agent, string kind) => $",\"agent_id\":\"{agent}\",\"agent_type\":\"{kind}\"";

        /// <summary>Ein Büro mit eigener Uhr: At(Sekunden seit dem vorigen Ereignis, Ereignis, Felder, Sitzung).</summary>
        sealed class Desk
        {
            public readonly OfficeBook Book = new OfficeBook { ClaudeRuns = () => true };
            public DateTime Now = DateTime.Now;
            public void At(double seconds, string ev, string more = "", string sid = "chat-1", string cwd = "laden") { Now = Now.AddSeconds(seconds); Book.Handle(Hook(ev, sid, more, cwd), Now); }
            public List<OfficePerson> All => Book.People(Now);
            public OfficePerson this[string id] => All.Find(p => p.Id == id);
            public string Who => string.Join(" ", All.Select(p => p.Id + ":" + p.State));
        }

        static void OfficeFlow()
        {
            var d = new Desk();
            Same("leeres Büro", 0, d.All.Count);
            Same("nichts passiert, nichts geändert", 0, d.Book.Version);
            d.At(0, "UserPromptSubmit", "\"prompt\":\"<system-reminder>intern</system-reminder>Preise prüfen\"");
            var c = d["chat-1"];
            Ok("Chat erscheint mit der Nachricht", c != null && c.State == OfficeState.Working && !c.IsWorker && c.Name == "laden" && c.Project == "laden", d.Who);
            Same("Nachricht ohne Zusätze", "Preise prüfen", c.Prompt);
            int v = d.Book.Version;
            d.All.Clear(); d["chat-1"].Name = "verändert";
            Ok("Stand ist eine Kopie, Nachsehen ändert nichts", d.Book.Version == v && d["chat-1"].Name == "laden");
            d.At(2, "PreToolUse", Tool("Edit", "t1", "{\"file_path\":\"C:\\\\Projekte\\\\laden\\\\preise.html\"}"));
            Same("was er tut", "Bearbeitet preise.html", d["chat-1"].Act);
            Ok("Änderung zählt hoch", d.Book.Version > v);
            d.At(1, "PostToolUse", Tool("Edit", "t1"));
            d.Now = d.Now.AddSeconds(2);
            Same("zwischen zwei Werkzeugen", "Denkt nach …", d["chat-1"].Act);

            // zwei Subagents gleichzeitig
            d.At(1, "PreToolUse", Tool("Agent", "a1", "{\"description\":\"Texte lesen\",\"subagent_type\":\"Explore\"}"));
            d.At(0.1, "PreToolUse", Tool("Agent", "a2", "{\"description\":\"Zahlen rechnen\",\"subagent_type\":\"general-purpose\"}"));
            d.At(0.1, "SubagentStart", "\"x\":0" + By("w2", "general-purpose"));
            d.At(0.1, "SubagentStart", "\"x\":0" + By("agent-w1", "Explore"));
            Ok("Subagents mit Auftrag als Name", d["w1"]?.Name == "Texte lesen" && d["w2"]?.Name == "Zahlen rechnen" && d["w1"].BossId == "chat-1" && d["w1"].IsWorker, d.Who);
            Ok("erst Chats, dann Subagents", d.All[0].Id == "chat-1" && d.All.Count == 3);
            Same("zwei Helfer", 2, d["chat-1"].Helpers);
            string boss = d["chat-1"].Act;
            d.At(1, "PreToolUse", Tool("Read", "r1", "{\"file_path\":\"/x/liste.txt\"}") + By("w1", "Explore"));
            Ok("Werkzeug des Subagents gehört zu ihm", d["w1"].Act == "Liest liste.txt" && d["chat-1"].Act == boss, d["chat-1"].Act);

            // Erlaubnis für einen Subagent
            d.At(1, "PreToolUse", Tool("Bash", "b1", "{\"command\":\"npm test\"}") + By("w2", "general-purpose"));
            d.At(0.1, "PermissionRequest", "\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"npm test\"}" + By("w2", "general-purpose"));
            Ok("Subagent kommt nach vorne", d["w2"].State == OfficeState.Asking && d["w2"].Ask == "Darf ich „npm test“ ausführen?" && d["chat-1"].State == OfficeState.Working, d.Who);
            Ok("Asks und Busy", d.Book.Asks("chat-1") && !d.Book.Asks("chat-1", false) && d.Book.Busy("chat-1") && !d.Book.Busy("fremd"));
            d.At(6, "Notification", "\"message\":\"Claude needs your permission\",\"notification_type\":\"permission_prompt\"");
            Ok("Meldung dazu fragt nicht doppelt", d["chat-1"].State == OfficeState.Working && d["w2"].State == OfficeState.Asking, d.Who);
            d.At(1, "PostToolUse", Tool("Read", "r1") + By("w1", "Explore"));
            Same("anderer Subagent löscht die Frage nicht", OfficeState.Asking, d["w2"].State);
            d.At(3, "PostToolUse", Tool("Bash", "b1", "{\"command\":\"npm test\"}") + By("w2", "general-purpose"));
            Ok("Erlaubnis erteilt: weiter", d["w2"].State == OfficeState.Working && d["w2"].Ask == "");

            // Subagents gehen, der Chat wird fertig
            d.At(1, "SubagentStop", "\"last_assistant_message\":\"ok\"" + By("w1", "Explore"));
            d.At(0.1, "PostToolUse", Tool("Read", "r9") + By("w1", "Explore"));
            d.At(0.1, "PreToolUse", Tool("Read", "r9") + By("w1", "Explore"));
            Ok("Subagent geht, Nachzügler holen ihn nicht zurück", d["w1"] == null && d["w2"] != null, d.Who);
            d.At(1, "Stop", "\"last_assistant_message\":\"- Preise in der Tabelle angepasst\\n- Tests laufen durch\",\"background_tasks\":[{\"id\":\"w2\",\"type\":\"subagent\",\"status\":\"running\"}]");
            c = d["chat-1"];
            Ok("fertig: steht an, mit Dauer und Punkten", c.State == OfficeState.Queued && c.Took.TotalSeconds > 15 && c.Took.TotalSeconds < 40 && string.Join("|", c.Done) == "Preise in der Tabelle angepasst|Tests laufen durch", c.Took + " " + string.Join("|", c.Done));
            Ok("Hintergrund-Subagent bleibt", d["w2"] != null && c.Helpers == 2);
            d.At(1, "PreToolUse", Tool("Read", "r2"));
            Same("verspätetes Werkzeug direkt nach „Fertig“", OfficeState.Queued, d["chat-1"].State);
            d.At(60, "Notification", "\"message\":\"Claude is waiting for your input\",\"notification_type\":\"idle_prompt\"");
            Same("„wartet auf Eingabe“ ist keine Erlaubnis", OfficeState.Queued, d["chat-1"].State);
            d.At(1, "PreToolUse", Tool("Read", "r3") + By("w2", "general-purpose"));
            Same("Werkzeug des Subagents holt den Chat nicht zurück", OfficeState.Queued, d["chat-1"].State);
            v = d.Book.Version;
            d.Book.Seen("chat-1");
            Ok("angesehen: Pause", d["chat-1"].State == OfficeState.Resting && d["chat-1"].Done.Count == 2 && d.Book.Version > v);

            // der Hintergrund-Subagent meldet sich zurück
            d.At(5, "SubagentStop", "\"last_assistant_message\":\"\"" + By("w2", "general-purpose"));
            d.At(0.2, "UserPromptSubmit", "\"prompt\":\"<task-notification>\\n<task-id>w2</task-id><status>completed</status></task-notification>\"");
            c = d["chat-1"];
            Ok("Bericht des Subagents ist keine Nachricht von dir", c.State == OfficeState.Working && c.Prompt == "Preise prüfen" && c.Helpers == 2 && d.All.Count == 1, d.Who + " " + c.Prompt);
            d.At(5, "Stop", "\"last_assistant_message\":\"Alles zusammengefasst.\"");
            d.At(9, "UserPromptSubmit", "\"prompt\":\"Und jetzt die Bilder\"");
            c = d["chat-1"];
            Ok("neue Nachricht: neue Aufgabe", c.State == OfficeState.Working && c.Helpers == 0 && c.Done.Count == 0 && c.Prompt == "Und jetzt die Bilder" && c.Since == d.Now);
            d.At(1, "SessionEnd", "\"reason\":\"prompt_input_exit\"");
            Same("Sitzung beendet", 0, d.All.Count);
        }

        static void OfficeRaces()
        {
            // Frage vor „Werkzeug startet“
            var d = new Desk();
            d.At(0, "UserPromptSubmit", "\"prompt\":\"Los\",\"prompt_id\":\"p1\"");
            d.At(2, "PermissionRequest", "\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"git push\"}");
            d.At(0.2, "PreToolUse", Tool("Bash", "t1", "{\"command\":\"git push\"}"));
            Same("überholtes „startet“ löscht die Frage nicht", OfficeState.Asking, d["chat-1"].State);
            d.At(0.1, "PreToolUse", Tool("Read", "t2", "{\"file_path\":\"a.txt\"}"));
            d.At(0.1, "PostToolUse", Tool("Read", "t2", "{\"file_path\":\"a.txt\"}"));
            Ok("gleichzeitiges Werkzeug auch nicht", d["chat-1"].State == OfficeState.Asking && d["chat-1"].Ask == "Darf ich „git push“ ausführen?", d["chat-1"].Ask);
            d.At(8, "PostToolUse", Tool("Bash", "t1", "{\"command\":\"git push\"}"));
            Same("erlaubt und fertig", OfficeState.Working, d["chat-1"].State);

            // zwei Fragen auf einmal
            foreach (var u in new[] { "eins", "zwei" }) d.At(0.1, "PreToolUse", Tool("WebFetch", u, "{\"url\":\"https://www." + u + ".example/x\"}"));
            foreach (var u in new[] { "eins", "zwei" }) d.At(0.1, "PermissionRequest", "\"tool_name\":\"WebFetch\",\"tool_input\":{\"url\":\"https://www." + u + ".example/x\"}");
            Same("erste Frage", "Darf ich eins.example öffnen?", d["chat-1"].Ask);
            d.At(4, "PostToolUse", Tool("WebFetch", "eins", "{\"url\":\"https://www.eins.example/x\"}"));
            Ok("dann die zweite", d["chat-1"].State == OfficeState.Asking && d["chat-1"].Ask == "Darf ich zwei.example öffnen?", d["chat-1"].Ask);
            d.At(5, "PreToolUse", Tool("Read", "t5"));
            Same("abgelehnt, Claude macht anders weiter", OfficeState.Working, d["chat-1"].State);
            d.At(1, "PermissionRequest", "\"permission_mode\":\"dontAsk\",\"tool_name\":\"Bash\",\"tool_input\":{}");
            Same("„dontAsk“ fragt dich nicht", OfficeState.Working, d["chat-1"].State);
            d.At(1, "PreToolUse", Tool("AskUserQuestion", "q1", "{\"questions\":[{\"question\":\"Welche **Farbe** soll es sein?\",\"options\":[]}]}"));
            Ok("Frage an dich, auch ohne PermissionRequest", d["chat-1"].State == OfficeState.Asking && d["chat-1"].Ask == "Welche Farbe soll es sein?", d["chat-1"].Ask);
            d.At(0.1, "PermissionRequest", "\"tool_name\":\"AskUserQuestion\",\"tool_input\":{\"questions\":[{\"question\":\"Welche **Farbe** soll es sein?\",\"options\":[]}]}");
            d.At(9, "PostToolUse", Tool("AskUserQuestion", "q1"));
            Same("beantwortet", OfficeState.Working, d["chat-1"].State);

            // „Fertig“ der alten Aufgabe kommt nach der neuen Nachricht
            d.At(3, "UserPromptSubmit", "\"prompt\":\"Weiter\",\"prompt_id\":\"p2\"");
            d.At(0.2, "Stop", "\"prompt_id\":\"p1\",\"last_assistant_message\":\"alt\"");
            Same("altes „Fertig“ zählt nicht", OfficeState.Working, d["chat-1"].State);
            d.At(3, "Stop", "\"prompt_id\":\"p2\",\"last_assistant_message\":\"\"");
            Ok("leere Antwort", d["chat-1"].State == OfficeState.Queued && d["chat-1"].Done[0] == OfficeBook.Finished);
            d.At(10, "PreToolUse", Tool("Read", "t7"));
            Ok("arbeitet ohne neue Nachricht weiter", d["chat-1"].State == OfficeState.Working && d["chat-1"].Took == TimeSpan.Zero && d["chat-1"].Prompt == "Weiter");

            // Ende eines Subagents vor seinem Start
            d.At(1, "SubagentStop", "\"x\":0" + By("flink", "Explore"));
            d.At(0.2, "SubagentStart", "\"x\":0" + By("flink", "Explore"));
            Same("Start nach dem Ende", 1, d.All.Count);
            d.At(9, "SubagentStart", "\"x\":0" + By("flink", "Explore"));
            Ok("später fortgesetzt, Name aus der Art", d["flink"]?.Name == "Suche", d.Who);
            d.At(1, "SubagentStop", "\"x\":0" + By("intern", ""));
            d.At(5, "PreToolUse", Tool("Read", "t8") + By("intern", ""));
            Same("interne Helfer bleiben unsichtbar", 2, d.All.Count);

            // Abbruch mit Esc
            d.Book.Gone("chat-1");
            d.At(0.5, "PreToolUse", Tool("Read", "t9"));
            Same("weg samt Subagents, Nachzügler ändern nichts", 0, d.All.Count);
            d.At(9, "PreToolUse", Tool("Read", "t10") + By("bg", "Plan"));
            Ok("Subagent läuft nach dem Abbruch weiter: der Chat pausiert nur", d["chat-1"]?.State == OfficeState.Resting && d["bg"]?.Name == "Planung", d.Who);
            d.Book.Gone("bg");
            Same("einzelnen Subagent entfernen", 1, d.All.Count);
            d.Book.Clear();
            Same("alles leer", 0, d.All.Count);
            foreach (var odd in new[] { "[]", "\"x\"", "{}", "{\"hook_event_name\":5}", "{\"hook_event_name\":\"PreToolUse\",\"tool_name\":[1],\"tool_input\":\"x\"}", "{\"hook_event_name\":\"PreToolUse\",\"tool_name\":\"Bash\",\"tool_input\":\"x\"}", "{\"hook_event_name\":\"PostToolUse\",\"tool_name\":\"Agent\",\"tool_response\":\"x\"}", "{\"hook_event_name\":\"Stop\",\"background_tasks\":7}" })
                d.Book.Handle(JsonNode.Parse(odd), d.Now);
            d.Book.Handle(null, d.Now);
            Ok("seltsame Ereignisse stürzen nicht ab", true);
        }

        static void OfficeOldHooks()
        {
            // nur die sieben alten Hooks
            var d = new Desk();
            d.At(0, "PreToolUse", Tool("Bash", "t1", "{\"command\":\"npm install\"}"));
            Same("erscheint mit dem ersten Werkzeug", OfficeState.Working, d["chat-1"].State);
            d.At(6, "Notification", "\"message\":\"Claude needs your permission to use Bash\"");
            Ok("Erlaubnis über die Meldung", d["chat-1"].State == OfficeState.Asking && d["chat-1"].Ask == "Darf ich „npm install“ ausführen?", d["chat-1"].Ask);
            d.At(0.2, "PostToolUse", Tool("Bash", "t1"));
            Same("erteilt", OfficeState.Working, d["chat-1"].State);
            d.At(1, "PreToolUse", Tool("Task", "a1", "{\"description\":\"Bilder suchen\",\"subagent_type\":\"Explore\"}"));
            d.At(2, "PreToolUse", Tool("Grep", "g1", "{\"pattern\":\"x\"}") + By("w1", "Explore"));
            Ok("Subagent am ersten Werkzeug erkannt", d["w1"]?.Name == "Bilder suchen" && d["chat-1"].Helpers == 1, d.Who);
            d.At(1, "PreToolUse", Tool("Bash", "g2", "{\"command\":\"ls -la\"}") + By("w1", "Explore"));
            d.At(7, "Notification", "\"message\":\"Claude needs your permission to use Bash\"");
            Ok("Meldung dem Subagent zugeordnet", d["w1"].State == OfficeState.Asking && d["chat-1"].State == OfficeState.Working, d.Who);
            d.At(1, "PostToolUse", Tool("Bash", "g2") + By("w1", "Explore"));
            d.At(1, "PostToolUse", Tool("Task", "a1", "{}") + ",\"tool_response\":{\"status\":\"completed\",\"agentId\":\"w1\"}");
            Ok("Auftrag zurück: Subagent geht", d["w1"] == null && d["chat-1"].Helpers == 1, d.Who);
            d.At(1, "PreToolUse", Tool("Agent", "a2", "{\"description\":\"Nachts prüfen\",\"subagent_type\":\"general-purpose\"}"));
            d.At(0.5, "PostToolUse", Tool("Agent", "a2", "{\"description\":\"Nachts prüfen\"}") + ",\"tool_response\":{\"status\":\"async_launched\",\"agentId\":\"w5\"}");
            Same("im Hintergrund gestartet", "Nachts prüfen", d["w5"]?.Name);
            d.At(2, "Stop");
            Ok("Chat fertig, Subagent arbeitet weiter", d["chat-1"].State == OfficeState.Queued && d["w5"] != null, d.Who);
            d.At(30, "UserPromptSubmit", "\"prompt\":\"<task-notification><task-id>w5</task-id></task-notification>\"");
            Ok("Bericht beendet ihn", d["w5"] == null && d["chat-1"].State == OfficeState.Working, d.Who);
            d.At(61, "Notification", "\"message\":\"Claude is waiting for your input\"");
            Ok("„Fertig“ kam nie an: wartet trotzdem auf dich", d["chat-1"].State == OfficeState.Queued && d["chat-1"].Done[0] == OfficeBook.WaitsForYou);

            // ganz alt: ohne agent_id und ohne Dateien der Subagents
            string log = Path.Combine(dir, "buero-alt", "chat-2.jsonl"); Directory.CreateDirectory(Path.GetDirectoryName(log)); File.WriteAllText(log, "");
            d.At(9, "PreToolUse", Tool("Task", "a9", "{\"description\":\"Alt\",\"subagent_type\":\"Plan\"}") + ",\"transcript_path\":" + JsonValue.Create(log).ToJsonString(), "chat-2");
            d.Book.Refresh(d.Now);
            Same("Auftrag ohne Kennung: erst kurz warten", null, d["a9"]);
            d.Now = d.Now.AddSeconds(4);
            d.Book.Refresh(d.Now);
            Ok("dann steht der Auftrag selbst für den Subagent", d["a9"]?.Name == "Alt" && d["a9"].BossId == "chat-2", d.Who);
            d.At(3, "PostToolUse", Tool("Task", "a9"), "chat-2");
            Same("und geht mit ihm", null, d["a9"]);
        }

        static void OfficeFiles()
        {
            string home = Path.Combine(dir, "buero"), log = Path.Combine(home, "chat-1.jsonl"), sub = Path.Combine(home, "chat-1", "subagents");
            Directory.CreateDirectory(sub);
            string path = "\"transcript_path\":" + JsonValue.Create(log).ToJsonString();
            string T(DateTime t) => t.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
            void Add(string line) => File.AppendAllText(log, line + "\n");
            var d = new Desk();
            d.Now = DateTime.Now.AddMinutes(-3);
            Add("{\"type\":\"custom-title\",\"customTitle\":\"Alter Titel\"}");
            Add("{\"type\":\"user\",\"message\":{\"content\":\"zitiert: {\\\"type\\\":\\\"custom-title\\\",\\\"customTitle\\\":\\\"Falsch\\\"}\"},\"timestamp\":\"" + T(d.Now) + "\"}");
            Add("{\"type\":\"blob\",\"data\":{\"type\":\"custom-title\",\"customTitle\":\"Auch falsch\"},\"fill\":\"" + new string('x', 300_000) + "\"}");
            d.Now = d.Now.AddMinutes(2);
            d.At(0, "PreToolUse", path + "," + Tool("Agent", "toolu_1", "{\"description\":\"Kurz\",\"subagent_type\":\"general-purpose\"}"));
            d.At(0, "UserPromptSubmit", "\"prompt\":\"x\"", "chat-2");
            Ok("ohne Titel: Ordner, unterscheidbar", d["chat-1"].Name == "laden" && d["chat-2"].Name == "laden 2", d["chat-2"].Name);
            d.Book.Refresh(d.Now);
            Same("Titel aus dem Verlauf, auch weiter hinten", "Alter Titel", d["chat-1"].Name);
            Ok("Beginn aus dem Verlauf", (d.Now - d["chat-1"].Since).TotalSeconds > 100, d.Now - d["chat-1"].Since);
            Add("{\"type\":\"ai-title\",\"aiTitle\":\"Von Claude\"}");
            Add("{\"sessionId\":\"x\",\"type\":\"custom-title\",\"customTitle\":\"Neuer Titel\"}");
            File.AppendAllText(log, "{\"type\":\"custom-title\",\"customTitle\":\"halbe Zeile");
            d.Book.Refresh(d.Now);
            Same("neuer Titel, halbe Zeile wartet", "Neuer Titel", d["chat-1"].Name);
            File.AppendAllText(log, " fertig\"}\n");
            d.Book.Refresh(d.Now);
            Same("jetzt vollständig", "halbe Zeile fertig", d["chat-1"].Name);
            d.At(0, "UserPromptSubmit", "\"prompt\":\"y\",\"session_title\":\"halbe Zeile fertig\"", "chat-2");
            Same("gleicher Titel: Nummer", "halbe Zeile fertig 2", d["chat-2"].Name);

            // Beschreibung eines Subagents, ohne den Hook „SubagentStart“
            string meta = Path.Combine(sub, "agent-abc123.meta.json"), own = Path.Combine(sub, "agent-abc123.jsonl");
            File.WriteAllText(own, "");
            File.WriteAllText(meta, "{\"agentType\":\"general-purpose\",\"description\":\"Kurz\",\"toolUseId\":\"toolu_1\"}");
            d.Book.Refresh(d.Now);
            Ok("Subagent aus der Datei", d["abc123"]?.Name == "Kurz" && d["abc123"].BossId == "chat-1", d.Who);
            d.At(1, "SubagentStart", "\"x\":0" + By("def456", "Explore"));
            Same("erst die Art", "Suche", d["def456"].Name);
            File.WriteAllText(Path.Combine(sub, "agent-def456.meta.json"), "{\"agentType\":\"Explore\",\"description\":\"Quellen sammeln\",\"toolUseId\":\"toolu_2\"}");
            d.Book.Refresh(d.Now);
            Same("dann der Auftrag", "Quellen sammeln", d["def456"].Name);
            File.WriteAllText(meta, "{\"agentType\":\"general-purpose\",\"description\":\"Kurz\",\"toolUseId\":\"toolu_1\",\"finished\":true}");
            File.SetLastWriteTime(meta, DateTime.Now.AddSeconds(5));
            d.Book.Refresh(d.Now);
            Ok("fertig laut Datei", d["abc123"] == null && d["def456"] != null, d.Who);

            // Erlaubnis erteilt, der Befehl läuft noch
            d.Now = DateTime.Now;
            d.At(0, "PreToolUse", Tool("Bash", "toolu_9", "{\"command\":\"npm test\"}"));
            d.At(0, "PermissionRequest", "\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"npm test\"}");
            Add("{\"type\":\"call-started\",\"toolUseId\":\"toolu_9\",\"timestamp\":\"" + T(d.Now.AddSeconds(-1)) + "\"}");
            d.Book.Refresh(d.Now);
            Same("Startzeile vor der Frage zählt nicht", OfficeState.Asking, d["chat-1"].State);
            Add("{\"type\":\"call-started\",\"toolUseId\":\"toolu_9\",\"timestamp\":\"" + T(d.Now.AddSeconds(3)) + "\"}");
            d.Book.Refresh(d.Now.AddSeconds(4));
            Ok("Startzeile danach: erlaubt", d["chat-1"].State == OfficeState.Working && d["chat-1"].Act == "Führt „npm test“ aus", d["chat-1"].Act);

            // „Stop“ ohne Text: Antwort aus dem Verlauf
            Add("{\"type\":\"assistant\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"Die Startseite lädt jetzt schneller.\"}]}}");
            Add("{\"type\":\"assistant\",\"isSidechain\":true,\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"Etwas ganz anderes hier.\"}]}}");
            d.At(5, "Stop");
            d.Book.Refresh(d.Now);
            Same("Punkte aus dem Verlauf", "Die Startseite lädt jetzt schneller", d["chat-1"].Done[0]);

            // Abbruch mit Esc steht nur im Verlauf
            d.At(10, "UserPromptSubmit", "\"prompt\":\"noch was\"");
            Add("{\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"[Request interrupted by user]\"}]},\"timestamp\":\"" + T(d.Now.AddMinutes(-1)) + "\"}");
            d.Book.Refresh(d.Now);
            Ok("alter Abbruch zählt nicht", d["chat-1"] != null);
            Add("{\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"[Request interrupted by user for tool use]\"}]},\"timestamp\":\"" + T(d.Now.AddSeconds(2)) + "\"}");
            Add("{\"type\":\"custom-title\",\"customTitle\":\"Neuer Titel\"}");
            d.Book.Refresh(d.Now.AddSeconds(3));
            Ok("abgebrochen: weg", d["chat-1"] == null && d["chat-2"] != null, d.Who);
            Same("nichts in den Ordner geschrieben", 4, Directory.GetFiles(home, "*", SearchOption.AllDirectories).Length);

            // gleichzeitig aus mehreren Threads
            Add("{\"type\":\"user\",\"message\":{\"content\":\"weiter\"},\"timestamp\":\"" + T(DateTime.Now) + "\"}");
            Parallel.For(0, 400, i =>
            {
                if (i % 4 == 0) d.Book.Refresh(DateTime.Now);
                else if (i % 4 == 1) d.Book.People(DateTime.Now);
                else d.Book.Handle(Hook(i % 3 == 0 ? "UserPromptSubmit" : i % 5 == 0 ? "Stop" : "PreToolUse", "c" + i % 7, path + "," + Tool("Read", "x" + i)), DateTime.Now);
            });
            Ok("mehrere Threads", d.All.Count >= 7, d.All.Count);
        }

        static void OfficeTidy()
        {
            var d = new Desk(); var start = d.Now;
            foreach (var s in new[] { "pause", "schlange", "still", "befehl", "frage" }) d.At(0, "UserPromptSubmit", "\"prompt\":\"x\"", s, s);
            d.At(1, "Stop", "\"last_assistant_message\":\"x\"", "pause"); d.At(0, "Stop", "\"last_assistant_message\":\"x\"", "schlange");
            d.Book.Seen("pause");
            d.At(0, "PreToolUse", Tool("Bash", "l", "{\"command\":\"make\"}"), "befehl");
            d.At(0, "PermissionRequest", "\"tool_name\":\"Bash\",\"tool_input\":{}", "frage");
            string After(double minutes) { d.Now = start.AddMinutes(minutes); d.Book.Refresh(d.Now); return string.Join(" ", d.All.Select(p => p.Id)); }
            Same("nach 5 min alle da", "pause schlange still befehl frage", After(5));
            Same("nach 7 min ist der Stille weg", "pause schlange befehl frage", After(7));
            Same("nach 13 min auch der lange Befehl", "pause schlange frage", After(13));
            Same("nach 32 min nur noch die Schlange", "schlange", After(32));
            Same("nach 7 h steht er noch an", "schlange", After(420));
            Same("nach 8 h geht er", "", After(482));

            // ein arbeitender Subagent hält seinen Boss
            d = new Desk();
            d.At(0, "UserPromptSubmit", "\"prompt\":\"x\"");
            d.At(1, "SubagentStart", "\"x\":0" + By("w1", "Explore"));
            for (int i = 0; i < 6; i++) { d.At(300, "PreToolUse", Tool("Read", "r" + i) + By("w1", "Explore")); d.Book.Refresh(d.Now); }
            Same("Boss wartet auf seinen Subagent", 2, d.All.Count);
            d.Now = d.Now.AddMinutes(14); d.Book.Refresh(d.Now);
            Same("beide ohne Lebenszeichen", 0, d.All.Count);

            // Claude beendet
            bool runs = true;
            d = new Desk(); d.Book.ClaudeRuns = () => runs;
            d.At(0, "UserPromptSubmit", "\"prompt\":\"x\"", "a"); d.At(0, "UserPromptSubmit", "\"prompt\":\"x\"", "b");
            d.At(1, "Stop", "\"last_assistant_message\":\"x\"", "b");
            d.Book.Refresh(d.Now); runs = false; d.Book.Refresh(d.Now);
            Same("kein Claude mehr: nur der Fertige steht noch an", "b:Queued", d.Who);
            d.At(9, "SessionEnd", "\"reason\":\"other\"", "b");
            Same("Sitzung schläft ein, Ergebnis noch nicht gesehen", "b:Queued", d.Who);
            d.Book.Seen("b"); d.At(5, "SessionEnd", "\"reason\":\"other\"", "b");
            Same("gesehen: dann geht er", 0, d.All.Count);
        }

        static void OfficeQuestions()
        {
            void Q(string want, string tool, string input) => Same("Frage " + tool, want, OfficeBook.Question(tool, input == null ? null : JsonNode.Parse(input)));
            void B(string want, string command) => Same("Befehl " + command.Split(' ')[0], want, OfficeBook.Question("Bash", new JsonObject { ["command"] = command }));
            B("Darf ich „npm test“ ausführen?", "npm test");
            B("Darf ich „npm run build“ ausführen?", "cd /c/x && npm run build -- --watch | tail -5");
            B("Darf ich „git commit“ ausführen?", "git commit -m \"Text der Änderung\"");
            B("Darf ich „rm -rf node_modules“ ausführen?", "rm -rf ./node_modules");
            B("Darf ich „dotnet build Laden.csproj“ ausführen?", "\"C:\\Program Files\\dotnet\\dotnet.exe\" build src\\Laden.csproj -c Debug");
            B("Darf ich „curl“ ausführen?", "curl -H \"Authorization: Bearer abc\" https://example.com");
            B("Darf ich „node“ ausführen?", "API_KEY=abc123 node server.js");
            B("Darf ich „mysql“ ausführen?", "mysql laden hunter2");
            B("Darf ich „echo“ ausführen?", "echo hunter2 | docker login");
            B("Darf ich „ssh“ ausführen?", "ssh Sommer2026 host");
            B("Darf ich einen Befehl ausführen?", "for f in *; do cat $f; done");
            B("Darf ich einen Befehl ausführen?", "$env:X = 'abc'");
            B("Darf ich einen Befehl ausführen?", "");
            Q("Darf ich preise.html ändern?", "Edit", "{\"file_path\":\"C:\\\\Projekte\\\\laden\\\\preise.html\"}");
            Q("Darf ich preise.html ändern?", "Write", "{\"file_path\":\"/srv/preise.html\"}");
            Q("Darf ich eine Datei ändern?", "Edit", null);
            Q("Darf ich notizen.txt lesen?", "Read", "{\"file_path\":\"notizen.txt\"}");
            Q("Darf ich beispiel.de öffnen?", "WebFetch", "{\"url\":\"https://nutzer:wort@www.beispiel.de/a?token=1\"}");
            Q("Darf ich eine Webseite öffnen?", "WebFetch", "{\"url\":\"::\"}");
            Q("Darf ich im Web suchen?", "WebSearch", "{}");
            Q("Ich habe eine Frage an dich", "AskUserQuestion", "{}");
            Q("Ich habe eine Frage an dich", "AskUserQuestion", "{\"questions\":[5]}");
            Q("Passt der Plan so?", "ExitPlanMode", "{\"plan\":\"# x\"}");
            Q("Darf ich den Browser benutzen?", "mcp__Claude_Browser__computer", "{}");
            Q("Darf ich deinen PC benutzen?", "mcp__computer-use__key", "{}");
            Q("Darf ich Google Drive benutzen?", "mcp__claude_ai_Google_Drive__search", "{}");
            Q("Darf ich ein Zusatzwerkzeug benutzen?", "mcp__12345678-04da-521d-bda7-7f71b9f9e01c__batch", "{}");
            Q("Darf ich weitermachen?", "Unbekannt", "{}");
            Q("Darf ich weitermachen?", null, null);
            string A(int n) => new string('a', n);
            var longest = new[]
            {
                ("Edit", "{\"file_path\":\"" + A(200) + ".html\"}"), ("Bash", "{\"command\":\"" + A(200) + " b\"}"), ("Bash", "{\"command\":\"" + A(30) + " " + A(30) + "\"}"), ("Skill", "{\"skill\":\"" + A(200) + "\"}"),
                ("WebFetch", "{\"url\":\"https://" + string.Join(".", Enumerable.Repeat("abcdefghij", 12)) + "\"}"), ("mcp__" + A(200) + "__x", "{}"),
                ("AskUserQuestion", "{\"questions\":[{\"question\":\"" + string.Concat(Enumerable.Repeat("Soll ich das so machen ", 20)) + "\"}]}")
            }.Select(x => OfficeBook.Question(x.Item1, JsonNode.Parse(x.Item2))).ToList();
            Ok("alle höchstens 60 Zeichen", longest.All(x => x.Length <= 60), string.Join(" | ", longest));
            Ok("lange Datei behält die Endung", longest[0].Contains("….html"), longest[0]);
        }

        static void OfficePoints()
        {
            void P(string what, string want, string answer) => Same(what, want, string.Join("|", OfficeBook.Points(answer)));
            P("Aufzählung", "Preise in der Tabelle angepasst|Bilder verkleinert|Tests laufen durch", "Fertig!\n\n- Preise in der Tabelle angepasst.\n- Bilder verkleinert\n  - nur die großen\n* Tests laufen durch\n- Noch etwas Viertes");
            P("fett gesetzter Anfang", "Räume: Einzelne Chats sitzen im Großraum|Neue Startseite gebaut", "**Räume:** Einzelne Chats sitzen im Großraum, Chats mit Helfern bekommen ein eigenes Büro.\n\n**Neue Startseite gebaut** – sie lädt deutlich schneller als die alte und sieht besser aus.");
            P("Nummern und Kästchen", "Datei angelegt und geprüft|Zweiter Schritt erledigt|Dritter Schritt auch", "1. Datei angelegt und geprüft\n2) Zweiter Schritt erledigt\n- [x] Dritter Schritt auch");
            P("Sätze", "Die Preise stehen jetzt in preise.html|Ab dem 3. Mai gilt das z. B. auch für Brot", "Erledigt. Die Preise stehen jetzt in `preise.html`. Ab dem 3. Mai gilt das z. B. auch für Brot. Alle anderen Waren bleiben, wie sie sind.");
            P("Links, Emojis, Code, Tabelle", "Anleitung ergänzt|Seite ist online", "## Ergebnis 🎉\n\n| Datei | Zeilen |\n|---|---|\n| a.cs | 3 |\n\n```js\n- kein Punkt\nconst x = 1;\n```\n- ✅ [Anleitung](https://example.com/geheim) ergänzt\n- 🚀 Seite ist online https://example.com/x");
            P("Pfad wird Dateiname", "Buero.cs neu angelegt|Alte Fassung gelöscht", "- `C:\\Projekte\\laden\\Services\\Buero.cs` neu angelegt\n- Alte Fassung gelöscht");
            P("offene Punkte zuletzt", "Suche beschleunigt|Tests ergänzt", "- Suche beschleunigt\n- Tests ergänzt\n\n**Noch offen:**\n- Auf dem Mac ungeprüft");
            P("nur eine Frage", "Welche Farbe soll der Knopf haben?", "Welche Farbe soll der Knopf haben?");
            P("ein Punkt: erster Satz davor", "Die Suche ist jetzt schnell|Index neu gebaut", "Die Suche ist jetzt schnell. Mehr gibt es nicht.\n\n- Index neu gebaut");
            foreach (var empty in new[] { null, "", "   \n\n", "```\ncode\n```", "🎉", "Fertig.", "---", "| a | b |\n|---|---|" }) P("nie leer: " + (empty ?? "null").Replace("\n", " "), OfficeBook.Finished, empty);
            string key = "sk-ant-" + new string('a', 30);
            Ok("kein Schlüssel", !string.Join("", OfficeBook.Points("- Schlüssel " + key + " eingetragen")).Contains("sk-ant"));
            var big = new StringBuilder("Hier ist die Zusammenfassung der Änderungen:\n\n");
            for (int i = 0; i < 300; i++) big.Append("- **Teil ").Append(i).Append(":** ").Append(string.Concat(Enumerable.Repeat("Donaudampfschifffahrt (mit „Anker“) und ", 1 + i % 5))).Append("\n    ```\n    x\n    ```\n");
            var w = Stopwatch.StartNew();
            var pts = OfficeBook.Points(big.ToString());
            Ok("lange Antwort: mehrere Punkte, die zusammen auf die Karte passen", pts.Count is 2 or 3 && CardHeight(pts) <= 103 && pts.All(x => x.Length >= 8 && !x.Contains("**") && x.Contains('(') == x.Contains(')')), string.Join(" | ", pts));
            foreach (var hard in new[] { new string('*', 20000), new string('[', 20000), string.Concat(Enumerable.Repeat("a/", 10000)), string.Concat(Enumerable.Repeat("**a", 8000)), new string('x', 60000), string.Concat(Enumerable.Repeat("<b", 9000)), string.Concat(Enumerable.Repeat("_a ", 9000)) })
                Ok("harte Nuss " + hard.Substring(0, 3), OfficeBook.Points(hard) is var few && few.All(x => x.Length > 0) && CardHeight(few) <= 103);
            Ok("schnell genug", w.ElapsedMilliseconds < 1500, w.ElapsedMilliseconds + " ms");
        }

        static void OfficeHooks()
        {
            string real = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "settings.json");
            DateTime touched = File.Exists(real) ? File.GetLastWriteTimeUtc(real) : default;
            string claude = Path.Combine(dir, "claude"), file = Path.Combine(claude, "settings.json");
            Same("eigener Ordner für die Prüfung", file, ClaudeTracker.ClaudeSettingsPath);
            if (ClaudeTracker.ClaudeSettingsPath != file) return;   // nie die echte Datei beschreiben
            Ok("nichts eingetragen", !ClaudeTracker.HooksComplete() && !ClaudeTracker.HooksInstalled());
            Same("eintragen ohne Datei", null, ClaudeTracker.InstallHooks());
            Ok("alles da", ClaudeTracker.HooksComplete() && ClaudeTracker.HooksInstalled());

            // nur die alten sieben, dazu Eigenes des Nutzers
            string ours = JsonValue.Create(ClaudeTracker.HookCommand).ToJsonString();
            string Entry(string cmd) => "{\"hooks\":[{\"type\":\"command\",\"command\":" + cmd + ",\"timeout\":5,\"async\":true}]}";
            string old = "{\n// Kommentar\n\"model\":\"größer > kleiner\",\"statusLine\":{\"type\":\"command\",\"command\":\"meins\"},\"hooks\":{" +
                string.Join(",", new[] { "UserPromptSubmit", "PreToolUse", "PostToolUse", "Notification", "SessionEnd", "PreCompact" }.Select(e => "\"" + e + "\":[" + Entry(ours) + "]")) +
                ",\"Stop\":[" + Entry("\"mein-skript\"") + "," + Entry(ours) + "],\"SubagentStop\":[" + Entry("\"mein-anderes\"") + "],}}";
            File.WriteAllText(file, old);
            Ok("nur die alten: verbunden, aber nicht vollständig", ClaudeTracker.HooksInstalled() && !ClaudeTracker.HooksComplete());
            Same("nachtragen", null, ClaudeTracker.InstallHooks());
            string text = File.ReadAllText(file);
            var root = JsonNode.Parse(text); var hooks = root["hooks"].AsObject();
            Ok("jetzt vollständig, zehn Ereignisse", ClaudeTracker.HooksComplete() && hooks.Count == 10, hooks.Count);
            Ok("jedes genau einmal", hooks.All(h => h.Value.AsArray().Count(e => e.ToJsonString().Contains("7843/claude")) == 1));
            Ok("Eigenes bleibt", hooks["Stop"].AsArray().Count == 2 && hooks["SubagentStop"].AsArray().Count == 2 && hooks["SubagentStop"][0]["hooks"][0]["command"].ToString() == "mein-anderes" && root["statusLine"]["command"].ToString() == "meins" && text.Contains("größer > kleiner"));
            foreach (var ev in new[] { "SubagentStart", "SubagentStop", "PermissionRequest" })
            {
                var h = hooks[ev].AsArray().Last()["hooks"][0];
                Ok(ev + " läuft im Hintergrund und gibt nichts aus", h["async"].GetValue<bool>() && h["command"].ToString().Contains(">/dev/null 2>&1") && hooks[ev].AsArray().Last()["matcher"] == null);
            }
            File.SetLastWriteTimeUtc(file, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            Same("noch einmal", null, ClaudeTracker.InstallHooks());
            Ok("nichts zu tun: Datei bleibt unberührt", File.GetLastWriteTimeUtc(file) == new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) && File.ReadAllText(file) == text);
            Same("Sicherung daneben", old, File.ReadAllText(file + ".bak-dynamicisland"));
            Same("trennen", null, ClaudeTracker.RemoveHooks());
            hooks = JsonNode.Parse(File.ReadAllText(file))["hooks"].AsObject();
            Ok("nur Eigenes übrig", !ClaudeTracker.HooksInstalled() && hooks.Count == 2 && hooks["Stop"].AsArray().Count == 1, hooks.Count);
            File.WriteAllText(file, "[1]");
            Ok("fremder Inhalt: Meldung statt Schaden", ClaudeTracker.InstallHooks() != null && File.ReadAllText(file) == "[1]" && !ClaudeTracker.HooksComplete());
            Same("echte Datei nicht angefasst", touched, File.Exists(real) ? File.GetLastWriteTimeUtc(real) : default);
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

            // die andere Version startet nicht: die laufende muss an ihrem Platz bleiben
            string neu = exe + ".neu", ran = null;
            void Broken(string x) { ran = File.ReadAllText(x); throw new System.ComponentModel.Win32Exception(193); }
            bool Fails(Action a) { try { a(); return false; } catch (System.ComponentModel.Win32Exception) { return true; } }
            File.WriteAllText(exe, "läuft"); File.WriteAllText(alt, "vorige");
            Ok("Rückweg startet nicht: alles wie vorher", Fails(() => AppUpdate.SwapAndStart(exe, alt, Broken)) && ran == "vorige" && File.ReadAllText(exe) == "läuft" && File.ReadAllText(alt) == "vorige");
            AppUpdate.SwapAndStart(exe, alt, x => ran = File.ReadAllText(x));
            Ok("Rückweg startet die vorige", ran == "vorige" && File.ReadAllText(alt) == "läuft");
            File.WriteAllText(exe, "läuft"); File.WriteAllText(neu, "neue");
            Ok("Update startet nicht: laufende bleibt", Fails(() => AppUpdate.Replace(exe, neu, alt, Broken)) && ran == "neue" && File.ReadAllText(exe) == "läuft" && !File.Exists(alt) && !File.Exists(neu));
            File.WriteAllText(neu, "neue");
            AppUpdate.Replace(exe, neu, alt, x => ran = File.ReadAllText(x) + "!");
            Ok("Update: neue am Platz, laufende als vorige", ran == "neue!" && File.ReadAllText(exe) == "neue" && File.ReadAllText(alt) == "läuft" && !File.Exists(neu));
        }

        // ---------------- Zwischenablage ----------------
        static void Clip()
        {
            foreach (var t in new[] { "Max-Mustermann", "E-Mail-Adresse", "Kreise.cs", "Fenster/IslandWindow.cs", @"%AppData%\Insel", "Max.Mustermann@example.com", "MeineListe<Text>", "Geile_Insel", "achtung!" }) Ok("bleibt sichtbar: " + t, !ClipGuard.LooksSecret(t));
            foreach (var t in new[] { "Sommer!Regen", "Katze#Hund", "Geheim$Wort", "Sommer2026", "aB3dE5fG", "p4ss-wort!", "sk1a2b3c4d5e6f7g8h" }) Ok("sieht geheim aus: " + t, ClipGuard.LooksSecret(t));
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
        /// <summary>Im Leerlauf zählt der Takt doppelt. Egal, ob er gerade oder ungerade beginnt: Jede regelmäßige Aufgabe muss drankommen.</summary>
        static void Ticks()
        {
            foreach (int start in new[] { 201, 202 })
                foreach (int every in new[] { 4, 10, 20, 40, 60, 100, 200, 1200, 2400 })
                {
                    int count = start, hits = 0, steps = 0;
                    while (steps++ < 6000) { count = Takt.Next(count, true); if (count % every == 0) hits++; }   // 10 Minuten Leerlauf
                    Ok($"Leerlauf ab {start}, alle {every} Takte: {hits}-mal statt {12000 / every}-mal", Math.Abs(hits - 12000 / every) <= 1);
                }
            Ok("Im normalen Takt zählt jeder einzeln", Takt.Next(7, false) == 8 && Takt.Next(8, false) == 9);
        }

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

            // /player: Player wechseln geht den normalen Weg, die Lyrics-Zeile nicht
            int start = calls;
            await http.GetStringAsync(url + "/player?app=chrome");
            Same("/player?app=… kommt an", start + 1, calls);
            await http.GetStringAsync(url + "/player?bye=1");
            Same("/player ohne app bleibt bei der Lyrics-Zeile", start + 1, calls);
            using (var spot = new HttpRequestMessage(HttpMethod.Get, url + "/player?app=chrome&bye=1"))
            {
                spot.Headers.Add("Origin", GeilerPlayer.SpotifyOrigin); spot.Headers.Add("Sec-Fetch-Site", "cross-site");
                Same("Spotify-App: angenommen", 200, (int)(await http.SendAsync(spot)).StatusCode);
                Same("Spotify-App darf den Player nicht wechseln", start + 1, calls);
            }
            using (var web = new HttpRequestMessage(HttpMethod.Get, url + "/player?app=chrome"))
            {
                web.Headers.Add("Origin", "https://example.com"); web.Headers.Add("Sec-Fetch-Site", "cross-site");
                Same("Webseite darf den Player nicht wechseln", 403, (int)(await http.SendAsync(web)).StatusCode);
                Same("und kommt nicht an", start + 1, calls);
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
