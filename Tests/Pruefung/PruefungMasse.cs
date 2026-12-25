using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using DynamicIsland.Zelda;

namespace DynamicIsland.Pruefung
{
    static partial class Pruefung
    {
        static void Near(string what, double want, double got, double slack) => Ok($"{what} (soll {want})", Math.Abs(want - got) <= slack, got);

        /// <summary>Ringe von Countdown und Timer: Sie füllen sich mit dem, was schon rum ist.</summary>
        static void ElapsedTest()
        {
            static string D(DateTime d) => d.ToString("yyyy-MM-dd");
            var today = new DateTime(2026, 12, 25);
            var c = new CountdownItem { Name = "Urlaub", Start = "2026-12-15", Date = "2027-01-04" };
            Near("Countdown: 10 von 20 Tagen sind rum", 0.5, Countdowns.Elapsed(c, today), 1e-9);
            Near("… am Starttag leer", 0, Countdowns.Elapsed(c, new DateTime(2026, 12, 15)), 1e-9);
            Near("… am Tag selbst voll", 1, Countdowns.Elapsed(c, new DateTime(2027, 1, 4)), 1e-9);
            Near("… danach bleibt er voll", 1, Countdowns.Elapsed(c, new DateTime(2027, 2, 1)), 1e-9);
            Near("… vor dem Start leer, nie negativ", 0, Countdowns.Elapsed(c, new DateTime(2026, 12, 1)), 1e-9);
            double last = -1; bool grows = true;
            for (var d = new DateTime(2026, 12, 15); d <= new DateTime(2027, 1, 4); d = d.AddDays(1)) { double v = Countdowns.Elapsed(c, d); grows &= v > last; last = v; }
            Ok("… und wächst jeden Tag", grows);
            Near("Start nach dem Tag: leer statt Unsinn", 0, Countdowns.Elapsed(new CountdownItem { Start = "2027-02-01", Date = "2027-01-04" }, today), 1e-9);
            Near("Kaputtes Datum: leer", 0, Countdowns.Elapsed(new CountdownItem { Start = "gestern", Date = "bald" }, today), 1e-9);
            Near("Ohne Eintrag: leer", 0, Countdowns.Elapsed(null, today), 1e-9);

            Near("… am Mittag zählt der halbe Tag mit", 0.525, Countdowns.Elapsed(c, today.AddHours(12)), 1e-9);
            // Was der Ring zeigt: ab dem Starttag immer ein Stück, am Tag selbst geschlossen
            Ok("Ring: am Starttag schon ein Stück zu sehen", Countdowns.Ring(c, new DateTime(2026, 12, 15)) is > .02 and < .06);
            Near("… danach genau so weit wie die Zeit", 0.5, Countdowns.Ring(c, today), 1e-9);
            Near("… am Tag selbst geschlossen", 1, Countdowns.Ring(c, new DateTime(2027, 1, 4)), 1e-9);
            Ok("… kurz davor noch offen", Countdowns.Ring(c, new DateTime(2027, 1, 3, 12, 0, 0)) < 1);
            Near("… vor dem Start leer", 0, Countdowns.Ring(c, new DateTime(2026, 12, 1)), 1e-9);
            Near("… kaputtes Datum: leer", 0, Countdowns.Ring(new CountdownItem { Start = "gestern", Date = "bald" }, today), 1e-9);
            Same("Zahl im Ring: Tage", "39", Countdowns.Number(39));
            Same("… sehr weit weg: gekürzt", "…", Countdowns.Number(1200));

            var s = new Settings();
            s.Countdowns.Add(new CountdownItem { Name = "alt", Date = D(DateTime.Today.AddDays(9)) });
            s.Countdowns.Add(new CountdownItem { Name = "neu", Date = D(DateTime.Today.AddDays(9)), Start = D(DateTime.Today.AddDays(-9)) });
            Ok("Alter Countdown ohne Starttag zählt ab heute", Countdowns.FillStarts(s) && s.Countdowns[0].Start == D(DateTime.Today));
            Same("… ein eingetragener Starttag bleibt", D(DateTime.Today.AddDays(-9)), s.Countdowns[1].Start);
            Ok("… beim zweiten Mal ist nichts zu tun", !Countdowns.FillStarts(s));

            // Geburtstage zählen ab dem letzten Geburtstag, auch am 29. Februar
            var next = DateTime.Today.AddDays(12);
            s = new Settings { OwnDaySoon = 30 };
            s.OwnDays.Add(new OwnDay { Name = "Mia", Day = next.Day, Month = next.Month });
            s.OwnDays.Add(new OwnDay { Name = "Schalttag", Day = 29, Month = 2 });
            var soon = Countdowns.OwnSoon(s).FirstOrDefault(x => x.Name.Contains("Mia"));
            Ok("Geburtstag bekommt einen Ring", soon != null);
            if (soon != null) Ok("… der ab dem letzten Geburtstag zählt", Countdowns.StartOf(soon) == next.AddYears(-1) && Countdowns.Elapsed(soon) is > 0.95 and < 1, soon.Start);
            Ok("29. Februar geht auch im normalen Jahr", Feste.InYear(s.OwnDays[1], 2027).Year == 2027 && Feste.InYear(s.OwnDays[1], 2028) == new DateTime(2028, 2, 29));

            Exception bad = OnUi(() =>
            {
                var t = new TimerActivity(TimeSpan.FromMinutes(20), "Pizza", Colors.Orange);
                Near("Timer: frisch gestartet leer", 0, t.Fraction, 0.01);
                Near("Timer: nach einem Viertel zu einem Viertel voll", 0.25, t.Started(0.25).Fraction, 0.01);
                Near("Timer: am Ende voll", 1, t.Started(1).Fraction, 0.01);
            });
            Ok("Timer lässt sich rechnen", bad == null, bad?.Message);
        }

        /// <summary>Hüpfen und Seite der Katzen: neue Felder, Umstellung alter Einstellungen.</summary>
        static void RingStartTest()
        {
            Ok("Musik startet im Kreis", Settings.StartsInRing("music"));
            Ok("… Claude und Countdown auch", Settings.StartsInRing("claude") && Settings.StartsInRing("countdown"));
            Ok("… Anrufe, Timer und der Rest nicht", !new[] { "call", "memo", "timer", "stopwatch", "focus", "github", "other" }.Any(Settings.StartsInRing));
            Ok("Eine eigene Wahl ist am Anfang nicht gesetzt", new Settings().LivePlace.Count == 0);
        }

        static void HopTest()
        {
            var s = new Settings { FeatureVersion = 2 };
            s.AnimModes = new Dictionary<string, string> { ["message"] = "app,glow", ["claude"] = "appglow", ["device"] = "glow", ["timer"] = "glow" };
            Settings.Fix(s);
            Ok("Nachricht und Claude hüpfen jetzt mit", s.AnimModes["message"] == "app,glow,bounce" && s.AnimModes["claude"] == "app,glow,bounce");
            Ok("Eigene Wahl bleibt", s.AnimModes["device"] == "glow" && s.AnimModes["timer"] == "glow");
            Same("Anfangs hüpft es deutlich", "clear", s.HopMode);
            s.AnimModes["message"] = "app,glow"; s.HopMode = "soft"; Settings.Fix(s);
            Ok("Danach wird nichts mehr umgestellt", s.AnimModes["message"] == "app,glow" && s.HopMode == "soft");
            s.HopMode = "wild"; s.CatsSide = "oben"; Settings.Fix(s);
            Ok("Unbekannte Werte werden zu den üblichen", s.HopMode == "clear" && s.CatsSide == "");
            s.CatsSide = "left"; Settings.Fix(s);
            Same("Gewählte Seite der Katzen bleibt", "left", s.CatsSide);
        }

        /// <summary>Zelda-Layouts sind genau so groß wie die normale Island, bei jeder Größe und Breite.</summary>
        /// <summary>Klick auf die runde Karte der Startseite: öffnet die Seite zu ihrem Inhalt, und nichts führt ins Leere.</summary>
        static void MapClickTest()
        {
            var faults = new List<string>();
            var bad = OnUi(() =>
            {
                foreach (var g in GameStyles.All)
                    foreach (var map in Wahl.Karten)
                    {
                        Spiel game = g.Key switch { "himmel" => new Totk(), "zwie" => new Tp(), _ => new Botw() };
                        var d = Daten.Beispiel();
                        var isl = new Insel(game, d, new Wahl { Welt = GameWorlds.Of(g.Key)[0].Key, Karte = map.Key }, true);
                        isl.Gehe("start", false, null);
                        foreach (var dt in new[] { 0.05, 0.4, 1.6 }) { isl.Schritt(dt); isl.Bild(); }
                        var m = game.Mass(isl, "start", null);
                        var hits = new HashSet<string>();
                        for (double x = 6; x < m.W; x += 12) for (double y = 6; y < m.H; y += 12) { isl.Klicke(new System.Windows.Point(x, y), out var go); if (go != null) hits.Add(go); }
                        string want = isl.Wahl.KartenSeite(d);
                        if (!hits.Contains(want)) faults.Add($"{g.Key}/{map.Key}: {want} fehlt");
                        if (hits.Contains("ruhe") || hits.Contains("start")) faults.Add($"{g.Key}/{map.Key}: führt ins Leere");
                    }
            });
            Ok("Karte lässt sich anklicken", bad == null, bad?.Message);
            Same("Jede Karte öffnet ihre Seite", "", string.Join(", ", faults));
            var none = Daten.Beispiel(); none.Musik = null; none.HatAkku = false; none.Wetter = null;
            foreach (var map in new[] { "musik", "akku", "wetter" }) Same($"Karte „{map}“ ohne Inhalt öffnet den Kalender", "s:calendar", new Wahl { Karte = map }.KartenSeite(none));
        }

        static void LayoutSizeTest()
        {
            var wrong = new List<string>();
            foreach (var scale in new[] { 0.6, 0.75, 0.9, 1 })
                foreach (var wide in new[] { 1, 1.15, 1.3, 1.45, 1.5 })
                {
                    double pw = 420 * wide, ph = 248;
                    var (k, w, h) = IslandWindow.LayoutFit(pw, ph, scale);
                    if (Math.Abs(w * k - pw * scale) > 0.01 || Math.Abs(h * k - ph * scale) > 0.01 || w < 484 - 0.01) wrong.Add($"{scale}/{wide}: {w * k:0.0}×{h * k:0.0}");
                }
            Same("Seite so groß wie gewohnt", "", string.Join(" ", wrong));

            // Jede Seite in den Grenzgrößen: gleiche Maße, kein Absturz, und danach kehrt Ruhe ein
            var faults = new List<string>();
            var bad = OnUi(() =>
            {
                foreach (var g in GameStyles.All)
                    foreach (var wide in new[] { 1, 1.5 })
                    {
                        var (_, w, h) = IslandWindow.LayoutFit(420 * wide, 248, 1);
                        Spiel game = g.Key switch { "himmel" => new Totk(), "zwie" => new Tp(), _ => new Botw() };
                        var isl = new Insel(game, Daten.Beispiel(), new Wahl { Welt = GameWorlds.Of(g.Key)[0].Key }, true, seiteB: w, seiteH: h);
                        foreach (var key in Beispiele.Keys.Append(null))
                        {
                            string at = $"{g.Key} {wide} {key ?? "start"}";
                            try
                            {
                                var page = key == null ? null : Beispiele.Seite(key);
                                string state = key == null ? "start" : "s:" + key;
                                isl.Gehe(state, false, page);
                                isl.Faehrt = true;
                                foreach (var dt in new[] { 0.05, 0.05, 0.4, 1.6 }) { isl.Schritt(dt); isl.Bild(); }
                                isl.Faehrt = false; isl.Bild(); isl.Bild();
                                var m = game.Mass(isl, state, page);
                                if (key != "office" && (Math.Abs(m.W - w) > 0.6 || Math.Abs(m.H - h) > 0.6)) faults.Add($"{at}: {m.W:0}×{m.H:0} statt {w:0}×{h:0}");
                            }
                            catch (Exception ex) { faults.Add(at + ": " + ex.Message); }
                        }
                    }
            });
            Ok("Seiten in schmal und breit", bad == null, bad?.Message);
            MapClickTest();
            foreach (var f in faults.Take(20)) Ok("Seitengröße: " + f, false);
            Same("Jede Seite hat die Maße der gewohnten", 0, faults.Count);
        }
    }
}
