using System;
using System.Collections.Generic;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland.Pruefung
{
    static partial class Pruefung
    {
        /// <summary>Seiten der Layouts: Schriftgröße, freie Zeilen der Startseite und wann die Zeichnung zur Ruhe kommt.</summary>
        static void PagesTest()
        {
            // ---- Schrift ----
            Near("Schrift ab Werk: Faktor 1", 1, LayoutPages.FontFactor(1.2), 1e-9);
            Near("… keine Angabe zählt wie ab Werk", 1, LayoutPages.FontFactor(0), 1e-9);
            Ok("… größer und kleiner wirken, aber begrenzt", LayoutPages.FontFactor(1.4) > 1.1 && LayoutPages.FontFactor(1.0) < .9 && LayoutPages.FontFactor(9) <= 1.34 && LayoutPages.FontFactor(.1) >= .85);
            Near("Normaler Text bleibt ab Werk gleich groß", 13.5, LayoutPages.FontSize(13.5, 1), 1e-9);
            Ok("… sehr kleiner wird etwas größer", LayoutPages.FontSize(9, 1) is > 10 and < 11);
            Ok("… mit großer Schrift wächst Kleines voll mit", LayoutPages.FontSize(12, 1.3) > 15);
            Ok("… große Zahlen bleiben fast gleich", LayoutPages.FontSize(42, 1.3) == 42);
            Ok("… nichts wächst über seine Zeile hinaus", LayoutPages.FontSize(13, 1.34, 16) <= 16 * .92 && LayoutPages.FontSize(15, 1.34, 14) == 15);
            bool grows = true; for (double g = 7, last = 0; g < 45; g += .5) { double v = LayoutPages.FontSize(g, 1.34); grows &= v >= last; last = v; }
            Ok("… größer gezeichnet heißt nie kleiner geschrieben", grows);

            // ---- Freie Zeilen ----
            var now = new DateTime(2026, 12, 26, 14, 0, 0);
            var tasks = new[] { ("Paket abholen", (DateTime?)now), ("Rechnung", now.AddDays(-2)), ("Backen", (DateTime?)null) };
            var morgen = ((DateTime, string)?)(now.Date.AddDays(1).AddHours(9), "Zahnarzt");
            string Kinds(List<LayoutPages.Line> l) => string.Join(" ", l.Select(x => x.Kind));
            Same("Nichts los: keine Zeile", 0, LayoutPages.Fill(3, null, false, null, null, null, null, now).Count);
            Same("Drei Termine: kein Platz", 0, LayoutPages.Fill(0, "Lied", true, "noch 5 Min.", tasks, morgen, "Regen ab 17 Uhr", now).Count);
            Same("Reihenfolge: Timer, Musik, Aufgabe", "timer music todo", Kinds(LayoutPages.Fill(3, "Lied", true, "noch 5 Min.", tasks, morgen, "Regen ab 17 Uhr", now)));
            Same("Nur Aufgaben: höchstens zwei", "todo todo", Kinds(LayoutPages.Fill(3, null, false, null, tasks, null, null, now)));
            Same("Zweite Aufgabe weicht dem Termin von morgen", "music todo tomorrow", Kinds(LayoutPages.Fill(3, "Lied", false, null, tasks, morgen, null, now)));
            Same("Ein freier Platz: nur das Wichtigste", "music", Kinds(LayoutPages.Fill(1, "Lied", true, null, tasks, morgen, null, now)));
            var all = LayoutPages.Fill(3, null, false, null, tasks, morgen, null, now);
            Same("Fälligkeit in Worten", "heute", all[0].Right); Same("… überfällig", "überfällig", all[1].Right); Same("… morgen mit Uhrzeit", "morgen 9:00", all[2].Right);
            Ok("Jede Zeile führt auf eine Seite", LayoutPages.Fill(9, "Lied", true, "noch 5 Min.", tasks, morgen, "Regen ab 17 Uhr", now).All(l => !string.IsNullOrEmpty(l.Page) && Zeichen.Linien.ContainsKey(l.Icon) | l.Icon is "uhr" or "musik" or "haken" or "kalender" or "wolken"));
            Same("Restzeit in ganzen Minuten", "noch 5 Min.", LayoutPages.Left(TimeSpan.FromSeconds(270))); Same("… die letzte", "unter 1 Min.", LayoutPages.Left(TimeSpan.FromSeconds(40))); Same("… lange in Stunden", "noch 2,5 Std.", LayoutPages.Left(TimeSpan.FromMinutes(150)));
            Same("Regen in den nächsten Stunden", "Regen ab 17 Uhr", LayoutPages.Rain(new[] { (15, 3), (16, 3), (17, 61), (18, 61) }));
            Same("… Schnee heißt Schnee", "Schnee ab 16 Uhr", LayoutPages.Rain(new[] { (15, 3), (16, 73) }));
            Ok("… es regnet schon oder bleibt trocken: keine Zeile", LayoutPages.Rain(new[] { (15, 61), (16, 61) }) == null && LayoutPages.Rain(new[] { (15, 1), (16, 2) }) == null && LayoutPages.Rain(null) == null);

            // ---- Zeichnung: Startseite mit freien Zeilen, klein und groß geschrieben, und danach Ruhe ----
            Exception bad = OnUi(() =>
            {
                foreach (var g in GameStyles.All)
                {
                    foreach (double font in new[] { 1.0, 1.2, 1.6 })
                    {
                        var d = Daten.Beispiel(); d.Termine.Clear(); d.Statt.Clear(); var tapped = new HashSet<string>();
                        foreach (var l in LayoutPages.Fill(3, "Ein ziemlich langer Titel · Die Lampions", true, null, new[] { ("Geschenke einpacken und zur Post bringen", (DateTime?)now) }, morgen, null, now)) { var p = l.Page; d.Statt.Add(new Zeile { Z = l.Icon, T = l.Text, R = l.Right, Tipp = () => tapped.Add(p) }); }
                        Spiel game = g.Key == "wild" ? new Botw() : g.Key == "himmel" ? new Totk() : new Tp();
                        var isl = new Insel(game, d, new Wahl { Welt = GameWorlds.Of(g.Key)[0].Key }, false) { SchriftFaktor = () => LayoutPages.FontFactor(font) };
                        isl.Gehe("start"); for (int i = 0; i < 400; i++) { isl.Schritt(1 / 50.0); isl.Bild(); }
                        Ok($"{g.Title}, Schrift {font}: Startseite kommt zur Ruhe", !isl.Laeuft && !isl.Pendelt, isl.Wovon);
                        for (double x = 6; x < isl.SeiteB; x += 8) for (double y = 6; y < isl.SeiteH; y += 6) isl.Klicke(new System.Windows.Point(x, y), out _);
                        Same("… ein Klick auf die freien Zeilen öffnet ihre Seite", "calendar player todo", string.Join(" ", tapped.OrderBy(t => t)));
                        Near($"… und schreibt mit dem Faktor der Seite", LayoutPages.FontFactor(font), isl.Box.K.Seitenschrift ?? 0, 1e-9);
                    }
                }
            });
            Ok("Startseiten zeichnen ohne Fehler", bad == null, bad);
        }
    }
}
