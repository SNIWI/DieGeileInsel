using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DynamicIsland.Pruefung
{
    /// <summary>„Nur Farben“, Animationen und Kratzbaum für die gewohnte Island (Services/Stilfarben.cs): lesbar, unterscheidbar, robust.</summary>
    static partial class Pruefung
    {
        static void PlainTest()
        {
            Ok("Aus ist aus", PlainStyles.Of("") == null && PlainStyles.Of(null) == null);
            foreach (var bad in new[] { "quatsch", "wild:quatsch", "wild:gerudo:x", ":", "zwie:gerudo" }) Ok("Unbekannt wird schwarz: " + bad, PlainStyles.Of(bad) == null);
            // Gedämpfter Text (Ui.Dim: #EBEBF5 mit 60 %) auf einer Fläche
            string Dim(string on)
            {
                int C(string h, int i) => int.Parse(h.Substring(i, 2), NumberStyles.HexNumber);
                return "#" + string.Concat(new[] { 1, 3, 5 }.Select(i => ((int)Math.Round(C("#EBEBF5", i) * .6 + C(on, i) * .4)).ToString("X2")));
            }
            foreach (var g in GameStyles.All)
            {
                var keys = PlainStyles.KeysOf(g.Key);
                Same(g.Title + ": Grundfarben und alle Welten", 1 + GameWorlds.Of(g.Key).Length, keys.Length);
                foreach (var key in keys)
                {
                    var p = PlainStyles.Of(key);
                    Ok(key + ": gibt es", p != null && p.Key == key && p.Style == g.Key && !string.IsNullOrEmpty(p.Title));
                    foreach (var (name, on, dim) in new[] { ("Grund", p.Ground, 5.5), ("Verlauf", p.Ground2, 4.5), ("Karte", p.Card, 4.5), ("Karte mit Maus", p.CardHover, 3.6) })
                    {
                        Ok($"{key}, {name}: Text lesbar ({PlainStyles.Contrast("#FFFFFF", on):0.0})", PlainStyles.Contrast("#FFFFFF", on) >= 7);
                        Ok($"{key}, {name}: gedämpfter Text lesbar ({PlainStyles.Contrast(Dim(on), on):0.0})", PlainStyles.Contrast(Dim(on), on) >= dim);
                    }
                    Ok(key + ": Akzent lesbar", PlainStyles.Contrast(p.A, p.Ground2) >= 4.5);
                    Ok(key + ": Karte hebt sich ab", PlainStyles.Luminance(p.CardHover) > PlainStyles.Luminance(p.Card) && PlainStyles.Luminance(p.Card) > PlainStyles.Luminance(p.Ground));
                }
                Same(g.Title + ": jede Welt sieht anders aus", keys.Length, keys.Select(k => PlainStyles.Of(k).Ground2).Distinct().Count());
                Same(g.Title + ": Animationen", g.Key, PlainStyles.AnimsOf(g.Key));
            }
            Ok("Animationen: Unbekanntes ist aus", PlainStyles.AnimsOf("") == null && PlainStyles.AnimsOf("quatsch") == null && PlainStyles.AnimsOf(null) == null);

            // Kratzbaum
            Same("Baum: ohne alles Holz", "", PlainStyles.TreeOf("match", null, ""));
            Same("Baum: passt zum Layout", "himmel", PlainStyles.TreeOf("match", "himmel", ""));
            Same("Baum: passt zum Schrein", "s-himmel", PlainStyles.TreeOf("match", "s-himmel", ""));
            Same("Baum: Layout geht vor Farben", "zwie", PlainStyles.TreeOf("match", "zwie", "wild"));
            Same("Baum: nimmt die Farben an", "color:wild:eldin", PlainStyles.TreeOf("match", null, "wild:eldin"));
            Same("Baum: „Immer Holz“ gilt überall", "", PlainStyles.TreeOf("wood", "himmel", "wild"));
            Same("Baum: Unbekanntes bleibt Holz", "", PlainStyles.TreeOf("match", "quatsch", "quatsch"));

            // Jeder Baum lässt sich zeichnen, und die vier Aussehen sind wirklich verschieden
            Exception broken = null; var shots = new System.Collections.Generic.Dictionary<string, string>();
            var draw = new Thread(() =>
            {
                try
                {
                    foreach (var look in new[] { "", "wild", "himmel", "zwie", "s-wild", "s-himmel", "color:wild", "color:himmel:thunder", "color:zwie", "color:quatsch" })
                    {
                        var tree = new CatTower(look); tree.Measure(new Size(64, 112)); tree.Arrange(new Rect(0, 0, 64, 112)); tree.UpdateLayout();
                        var bmp = new RenderTargetBitmap(64, 112, 96, 96, PixelFormats.Pbgra32); bmp.Render(tree);
                        var px = new byte[64 * 112 * 4]; bmp.CopyPixels(px, 64 * 4, 0);
                        int full = 0; for (int i = 3; i < px.Length; i += 4) if (px[i] > 200) full++;
                        Ok("Kratzbaum „" + look + "“ ist zu sehen", full > 700, full);
                        shots[look] = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(px));
                    }
                }
                catch (Exception ex) { broken = ex; }
            });
            draw.SetApartmentState(ApartmentState.STA); draw.Start(); draw.Join();
            Ok("Kratzbäume: kein Fehler beim Zeichnen", broken == null, broken);
            Same("Kratzbäume: alle verschieden", 9, shots.Where(x => x.Key != "color:quatsch").Select(x => x.Value).Distinct().Count());
            foreach (var cell in new[] { "voll", "leer", "wenig" })
            {
                using var file = typeof(Zelda.Totk).Assembly.GetManifestResourceStream("bilder/batterie-" + cell);
                Ok("Batterie: Bild „" + cell + "“ ist dabei", file != null && file.Length > 10000);
            }

            // Röhrenfächer: füllt sich stetig und bleibt im Bild
            double last = -1; bool grows = true;
            for (int i = 0; i <= 100; i += 2) { double area = Zelda.Totk.Buendelstand(i / 100.0, 100).GetArea(); if (area < last - .01) grows = false; last = area; }
            Ok("Batterie: leer ist leer", Zelda.Totk.Buendelstand(0, 100).IsEmpty() || Zelda.Totk.Buendelstand(0, 100).GetArea() < .01);
            Ok("Batterie: füllt sich stetig", grows && last > 800, last);
            Ok("Batterie: volle Röhren liegen im Bild", new Rect(0, 0, 82.6, 100).Contains(Zelda.Totk.Buendelstand(1, 100).Bounds), Zelda.Totk.Buendelstand(1, 100).Bounds);

            var s = new Settings();
            Ok("Anfangs schwarz, eigene Animationen, Baum passend, große Zelle an", s.PlainColors == "" && s.PlainAnims == "" && s.CatTree == PlainStyles.Match && s.LayoutCell);
        }
    }
}
