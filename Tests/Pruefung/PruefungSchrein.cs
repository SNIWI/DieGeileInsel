using System;
using System.Collections.Generic;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland.Pruefung
{
    static partial class Pruefung
    {
        /// <summary>Die zwei Schreine: Zähler von heute, Schrein-Ende an und aus, Landen des Lichts, Tippen und Ruhe.</summary>
        static void ShrineTest()
        {
            // Zähler: Um Mitternacht geht es von vorne los
            var s = new Settings(); var evening = new DateTime(2026, 12, 29, 23, 59, 30);
            Same("Zähler: am Anfang null", 0, IslandWindow.DoneOn(s, evening));
            IslandWindow.AddDone(s, evening); IslandWindow.AddDone(s, evening.AddSeconds(10));
            Same("Zähler: zwei geschafft", 2, IslandWindow.DoneOn(s, evening));
            Same("Zähler: nach Mitternacht wieder null", 0, IslandWindow.DoneOn(s, evening.AddMinutes(1)));
            IslandWindow.AddDone(s, evening.AddMinutes(1));
            Same("Zähler: der neue Tag beginnt mit eins", 1, IslandWindow.DoneOn(s, evening.AddMinutes(1)));
            Ok("Schrein-Ende ist am Anfang an", s.ShrineEnd && new Wahl().SchreinEnde);

            var faults = new List<string>();
            var bad = OnUi(() =>
            {
                foreach (var g in GameStyles.All.Where(x => x.Shrine))
                    foreach (var dark in new[] { false, true })
                    {
                        string at = g.Key + (dark ? "/dunkel" : "");
                        // mit Ende: Das Licht landet genau einmal, erst nach dem Tor
                        foreach (var (on, done, want) in new[] { (true, true, 1), (false, true, 0), (true, false, 0) })
                        {
                            int landed = 0; double when = 0, t = 0;
                            var d = Daten.Beispiel(); d.Geschafft = 3; d.Nachricht.Fertig = done;
                            var isl = new Insel(IslandWindow.LayoutGame(g.Key), d, new Wahl { SchreinEnde = on }, dark) { Gelandet = null };
                            isl.Gelandet = () => { landed++; when = t; };
                            for (int i = 0; i < 20; i++) { isl.Schritt(.05); isl.Bild(); }
                            isl.Gehe("hinweis");
                            for (; t < 5; t += .05) { isl.Schritt(.05); isl.Bild(); }
                            if (landed != want) faults.Add($"{at} Ende {on}/{done}: {landed}-mal gelandet");
                            if (want == 1 && (when < 1.5 || when > 3.2)) faults.Add($"{at}: landet nach {when:0.0} s");
                            // schnell hin und her: nichts bleibt hängen, danach Ruhe
                            foreach (var z in new[] { "ruhe", "start", "ruhe", "hinweis", "start", "maus", "ruhe" }) { isl.Gehe(z); for (int i = 0; i < 3; i++) { isl.Schritt(.04); isl.Bild(); } }
                            for (int i = 0; i < 400 && isl.Laeuft; i++) { isl.Schritt(.05); isl.Bild(); }
                            if (isl.Laeuft) faults.Add(at + ": kommt nicht zur Ruhe");
                            if (isl.Box?.Zustand != "ruhe") faults.Add(at + ": steht auf " + isl.Box?.Zustand);
                        }
                        // alle Kacheln der Startseite reagieren
                        var data = Daten.Beispiel(); int taps = 0; data.Kacheln.Clear();
                        for (int i = 0; i < 8; i++) data.Kacheln.Add(new Feld { T = "Feld " + i, Z = "uhr", Tipp = () => taps++ });
                        var page = new Insel(IslandWindow.LayoutGame(g.Key), data, new Wahl(), dark); page.Gehe("start");
                        for (int i = 0; i < 100; i++) { page.Schritt(.05); page.Bild(); }
                        for (double x = 4; x < page.SeiteB; x += 8) page.Klicke(new System.Windows.Point(x, page.SeiteH - 36), out _);
                        if (taps < 8) faults.Add($"{at}: nur {taps} Treffer auf den Kacheln");
                    }
            });
            Ok("Schreine: kein Fehler", bad == null, bad);
            Same("Schreine: Ende, Hin und Her, Tippen", "", string.Join(", ", faults));
        }
    }
}
