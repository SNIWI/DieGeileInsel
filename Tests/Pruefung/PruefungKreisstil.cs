using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Zelda;

namespace DynamicIsland.Pruefung
{
    static partial class Pruefung
    {
        /// <summary>Aussehen der Kreise: welcher Eintrag gilt, lesbare Farben, eigene Leuchtfarben und das Färben selbst (nachgemessen am Bild).</summary>
        static void RingLookTest()
        {
            // Wer bekommt welches Aussehen?
            var s = new Settings();
            Same("Anfangs machen alle Kreise mit der Island mit", "isle", RingStyles.ModeOf(RingStyles.For(s, "claude")));
            s.RingLook.Mode = "normal";
            s.RingLooks["claude"] = new RingLook { Mode = "game", Style = "zwie" };
            Ok("Ausnahme gilt nur für ihren Kreis", RingStyles.For(s, "claude").Style == "zwie" && RingStyles.For(s, "timer") == s.RingLook);
            Same("Ein Layout, das es gibt, gilt", "game", RingStyles.ModeOf(RingStyles.For(s, "claude")));
            Ok("„+2“ folgt „Alle Kreise“", RingStyles.For(s, null) == s.RingLook);
            Same("Unbekannter Stil = wie die Island", "isle", RingStyles.ModeOf(new RingLook { Mode = "game", Style = "gibt-es-nicht" }));
            foreach (var g in GameStyles.Wardrobe.Except(GameStyles.All)) Same("Entfernter Stil = wie die Island: " + g.Title, "isle", RingStyles.ModeOf(new RingLook { Mode = "game", Style = g.Key }));
            Same("Unbekannte Art = wie die Island", "isle", RingStyles.ModeOf(new RingLook { Mode = "quatsch" }));
            var first = new RingLook();
            s.GameStyle = "wild"; RingStyles.SetMode(s, first, "game");
            Same("„Eigenes Layout“ beginnt mit dem der Island", "wild", first.Style);
            first.Style = "zwie"; RingStyles.SetMode(s, first, "normal"); RingStyles.SetMode(s, first, "game");
            Same("Das ausgesuchte Layout bleibt gemerkt", "zwie", first.Style);
            first.Style = "mc"; RingStyles.SetMode(s, first, "game");
            Same("Statt eines entfernten Stils gilt das Layout der Island", "wild", first.Style);
            s.GameStyle = "mc"; first = new RingLook(); RingStyles.SetMode(s, first, "game");
            Same("… und ist auch das der Island entfernt, das erste", GameStyles.All[0].Key, first.Style);
            s.GameStyle = ""; first = new RingLook(); RingStyles.SetMode(s, first, "game");
            Ok("Ohne Layout der Island: das erste", GameStyles.Find(first.Style) != null);
            s.RingLook = null; s.RingLooks = null;
            Ok("Kaputte Einstellung stürzt nicht ab", RingStyles.ModeOf(RingStyles.For(s, "claude")) == "isle");

            // Lesbarkeit
            RingStyles.Rgb C(byte r, byte g, byte b) => new RingStyles.Rgb(r, g, b);
            Same("Weißer Grund: dunkles Symbol", "#141414", RingStyles.OnGround(new[] { C(255, 255, 255) }).ToString());
            Same("Blauer Grund: weißes Symbol", "#FFFFFF", RingStyles.OnGround(new[] { C(0x0A, 0x84, 0xFF) }).ToString());
            Ok("Verlauf zählt im Mittel", RingStyles.Bright(new[] { C(255, 255, 255), C(200, 200, 200) }) && !RingStyles.Bright(new[] { C(255, 255, 255), C(0, 0, 0) }) && !RingStyles.Bright(new RingStyles.Rgb[0]) && !RingStyles.Bright(null));
            bool dark = true, hue = true;
            for (int r = 0; r < 256; r += 51) for (int g = 0; g < 256; g += 51) for (int b = 0; b < 256; b += 51)
            {
                var from = C((byte)r, (byte)g, (byte)b); var to = RingStyles.Shade(from);
                dark &= to.Light <= RingStyles.ShadeLight + 0.01;
                hue &= Math.Abs(r * to.G - g * to.R) <= 256 && Math.Abs(g * to.B - b * to.G) <= 256;   // gleiche Mischung
            }
            Ok("Der aufgegangene Kreis ist nie zu hell für weiße Schrift", dark);
            Ok("… und behält den Farbton", hue);

            // Leuchtfarben der Island
            var i = new Settings();
            Same("Anfangs die Farben vom Spiel", "/", RingStyles.Inks(i, "zwie").A + "/" + RingStyles.Inks(i, "zwie").B);
            RingStyles.SetInk(i, "zwie", 1, "#FF2D95");
            Same("Nur die zweite geändert", "/#FF2D95", RingStyles.Inks(i, "zwie").A + "/" + RingStyles.Inks(i, "zwie").B);
            RingStyles.SetInk(i, "zwie", 0, "#112233");
            Ok("Jedes Layout hat seine eigenen", RingStyles.Inks(i, "zwie") == ("#112233", "#FF2D95") && RingStyles.Inks(i, "wild") == ("", ""));
            RingStyles.SetInk(i, "zwie", 0, ""); RingStyles.SetInk(i, "zwie", 1, "");
            Same("Zurückgesetzt bleibt nichts liegen", 0, i.GameInk.Count);
            var zwie = GameStyles.Find("zwie");
            Color ink = Color.FromRgb(0xFF, 0x2D, 0x95);
            Ok("Eigene Leuchtfarbe gilt im Dark Mode", new GameLook(zwie, true, null, "#FF2D95").A == ink && new GameLook(zwie, true, null, "#FF2D95").B == new GameLook(zwie, true).B);
            Ok("… aber nicht farbig", new GameLook(zwie, false, null, "#FF2D95").A == new GameLook(zwie, false).A);
            Ok("Andere Farben, anderer Schlüssel", new GameLook(zwie, true, null, "#FF2D95").Key != new GameLook(zwie, true).Key && new GameLook(zwie, true, null, "", "quatsch").Key == new GameLook(zwie, true).Key);

            // Einstellungen kommen zurück, Lücken werden gefüllt
            var save = new Settings { RingLook = new RingLook { Mode = "normal", Ground = "#FF2D95", Rim = "gemini", Symbol = null } };
            save.RingLooks["timer"] = new RingLook { Mode = "game", Style = "wild", World = "zora", Dark = true, InkA = "#FFD60A" };
            save.RingLooks["claude"] = null;
            save.GameInk["wild"] = "#111111 -";
            save.Save();
            var back = Settings.Load();
            Ok("Aussehen der Kreise kommt zurück", back.RingLook.Mode == "normal" && back.RingLook.Ground == "#FF2D95" && back.RingLook.Rim == "gemini" && back.RingLook.Symbol == "" &&
                back.RingLooks.Count == 1 && back.RingLooks["timer"].World == "zora" && back.RingLooks["timer"].Dark && back.RingLooks["timer"].InkA == "#FFD60A");
            Ok("Leuchtfarben der Island kommen zurück", back.GameInk["wild"] == "#111111 -" && RingStyles.Inks(back, "wild") == ("#111111", ""));
            new Settings().Save();

            var lines = new List<(string Name, bool Good, string More)>();
            void Note(string n, bool ok, string more) => lines.Add((n, ok, more));
            var bad = OnUi(() => { try { RingPaintTest(Note); LayoutRingTest(Note); } finally { RingDress.Notch = false; } });
            Ok("Kreise lassen sich färben", bad == null, bad?.Message);
            foreach (var (name, good, more) in lines) Ok(name, good, more);
        }

        /// <summary>Einen Kreis bauen, zeichnen und an festen Stellen die Farbe messen.</summary>
        static void RingPaintTest(Action<string, bool, string> check)
        {
            Color red = Color.FromRgb(255, 0, 0), blue = Color.FromRgb(0, 0, 255), green = Color.FromRgb(0, 255, 0);
            double width = 36;
            // Inhalt: grünes Quadrat in der Mitte des Symbols, daneben ein grünes Quadrat als „Text“
            FrameworkElement Layer(bool picture = false)
            {
                var g = new Grid { Width = 160, HorizontalAlignment = HorizontalAlignment.Left };
                foreach (var x in new[] { 13.0, 80.0 })
                    g.Children.Add(new System.Windows.Shapes.Rectangle { Width = 10, Height = 10, Fill = new SolidColorBrush(green), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(x, 0, 0, 0) });
                if (picture) g.Children.Add(new Image { Width = 4, Height = 4 });
                return g;
            }
            Grid content = null; Border body = null; RingDress dress = null;
            void Build(RingWear wear, FrameworkElement layer)
            {
                content = new Grid { Children = { layer } };
                body = new Border { Height = 36, Width = width, Background = Brushes.Black, Child = new Grid { Children = { content } } };
                dress = new RingDress(content, () => RingDress.Notch ? new CornerRadius(0, 0, 14, 14) : new CornerRadius(18));
                dress.Change(wear);
            }
            Color At(double x, double y)
            {
                body.Measure(new Size(width, 36)); body.Arrange(new Rect(0, 0, width, 36)); body.UpdateLayout();
                var rt = new RenderTargetBitmap((int)width, 36, 96, 96, PixelFormats.Pbgra32);
                rt.Render(body);
                var p = new byte[4];
                rt.CopyPixels(new Int32Rect((int)x, (int)y, 1, 1), p, 4, 0);
                return Color.FromRgb(p[2], p[1], p[0]);
            }
            bool Near(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) < 60;   // Kanten sind geglättet
            void Is(string name, Color want, double x, double y) { var got = At(x, y); check(name, Near(got, want), $"statt {want} steht dort {got}"); }

            var plain = Layer();
            Build(RingWear.Plain, plain); dress.Paint(false, false, false, plain, false);
            Is("Ohne Einstellung bleibt das Symbol, wie es ist", green, 18, 18);
            Is("… auf Schwarz", Colors.Black, 5, 18);

            var layer = Layer();
            var wear = RingWear.Of("t1", new[] { blue }, null, red);
            Build(wear, layer); dress.Paint(false, false, false, layer, false);
            Is("Eigene Farben: Grund", blue, 5, 18);
            Is("Eigene Farben: Symbol", red, 18, 18);
            dress.Paint(false, true, false, layer, false);
            Is("Warnung: Symbol in seiner Farbe", green, 18, 18);
            Is("Warnung: auf Schwarz", Colors.Black, 5, 18);
            dress.Paint(false, false, false, layer, false);
            Is("Nach der Warnung gelten wieder die eigenen", red, 18, 18);

            width = 150;
            layer = Layer();
            Build(wear, layer); dress.Paint(false, false, true, layer, false);
            Is("Aufgegangen: Symbol bleibt gefärbt", red, 18, 18);
            Is("Aufgegangen: Text behält seine Farbe", green, 85, 18);
            Is("Aufgegangen: volle Farbe unter dem Symbol", blue, 5, 18);
            var shade = RingStyles.Shade(new RingStyles.Rgb(0, 0, 255));
            Is("Aufgegangen: dunkler Ton unter dem Text", Color.FromRgb(shade.R, shade.G, shade.B), 120, 18);
            dress.Paint(true, false, false, layer, false);
            Is("Hinweis: Symbol des Ereignisses", green, 18, 18);
            Is("Hinweis: dunkler Ton auch links", Color.FromRgb(shade.R, shade.G, shade.B), 5, 18);
            width = 36;

            layer = Layer(picture: true);
            Build(wear, layer); dress.Paint(false, false, false, layer, false);
            check("Ein Bild wird nicht eingefärbt", dress.HasPicture(layer) && Near(At(18, 18), green), "");
            layer = Layer();
            Build(RingWear.Of("t2", new[] { Colors.White }, new[] { red }, null), layer); dress.Paint(false, false, false, layer, false);
            Is("Weißer Grund: Symbol wird von selbst dunkel", Color.FromRgb(0x14, 0x14, 0x14), 18, 18);
            Is("Rand in eigener Farbe", red, 0, 18);
            RingDress.Notch = true;
            layer = Layer();
            Build(RingWear.Of("t3", new[] { Colors.White }, new[] { red }, null), layer); dress.Paint(false, false, false, layer, false);
            Is("Notch: oben nahtlos in Schwarz", Colors.Black, 18, 0);
            Is("… und unten in voller Farbe", Colors.White, 18, 28);
            Is("Notch: Rand unten", red, 18, 35);
            RingDress.Notch = false;
        }

        /// <summary>Kreise im Zelda-Layout: jedes Spiel in jeder Welt, farbig und im Dark Mode, zu und offen, mit Wert, Hinweis und Warnung.</summary>
        static void LayoutRingTest(Action<string, bool, string> check)
        {
            var kinds = Beispiele.Kreise().Concat(new[]
            {
                new KreisDaten(),
                new KreisDaten { Art = "download", Z = "laden", Wert = 0.3, Text = "30 %", Name = "Download", Warnt = true },
                new KreisDaten { Art = "timer", Z = "uhr", Wert = 1, Text = "0:00", Name = "Timer", Farbe = Color.FromRgb(255, 0, 0), Hinweis = new HinweisDaten { Wer = "Mia", Text = "Bin in 10 Minuten da", Z = "chat" } },
                new KreisDaten { Art = "claude", Z = "gibt-es-nicht", Text = null, Name = null, Hinweis = new HinweisDaten { Wer = "Fehler", Text = "", Z = "claude", Fehler = true } }
            }).ToArray();
            foreach (var g in GameStyles.All)
                foreach (var dark in new[] { false, true })
                {
                    string fault = "", empty = ""; bool wide = true;
                    foreach (var world in GameWorlds.Of(g.Key))
                        for (int i = 0; i < kinds.Length; i++)
                        {
                            string at = $"{world.Key} {i}: ";
                            try
                            {
                                Spiel spiel = g.Key switch { "wild" => new Botw(), "himmel" => new Totk(), _ => new Tp() };
                                var isl = new Insel(spiel, new Daten(), new Wahl { Welt = world.Key }, dark, "ruhe", true);
                                var ring = isl.NeuerKreis(kinds[i]);
                                void Run() { foreach (var dt in new[] { 0, 0.05, 0.4, 1.0 }) { isl.Schritt(dt); isl.Bild(); } }
                                Run();
                                if (Drawn(isl.Wurzel, 36) < 150) empty += at;
                                ring.Auf.Ziel(1); Run();
                                wide &= (ring.Weit > 0 || kinds[i].Name == "") && Math.Abs(ring.Breite - 36 - ring.Weit) < 1;
                                ring.Auf.Ziel(0); Run();
                            }
                            catch (Exception ex) { fault += at + ex.GetType().Name + " " + ex.Message + (ex.StackTrace?.Split('\n').FirstOrDefault(l => l.Contains(".cs:"))?.Trim() ?? "") + "; "; }
                        }
                    string name = g.Title + (dark ? ", Dark Mode" : "") + ": ";
                    check(name + "Kreise lassen sich zeichnen", fault == "", fault);
                    check(name + "kein Kreis ist leer", empty == "", empty);
                    check(name + "offen ist er so breit, wie er sagt (ohne Text bleibt er rund)", wide, "");
                }
        }

        /// <summary>So viele Bildpunkte einer Zeichnung sind zu sehen.</summary>
        static int Drawn(Visual v, int size)
        {
            var rt = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            rt.Render(v);
            var p = new byte[size * size * 4];
            rt.CopyPixels(p, size * 4, 0);
            return p.Where((_, n) => n % 4 == 3).Count(a => a > 40);
        }
    }
}
