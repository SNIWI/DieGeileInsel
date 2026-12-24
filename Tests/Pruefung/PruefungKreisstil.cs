using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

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
            s.RingLooks["claude"] = new RingLook { Mode = "game", Style = "mc" };
            Ok("Ausnahme gilt nur für ihren Kreis", RingStyles.For(s, "claude").Style == "mc" && RingStyles.For(s, "timer") == s.RingLook);
            Ok("„+2“ folgt „Alle Kreise“", RingStyles.For(s, null) == s.RingLook);
            Same("Unbekannter Stil = wie die Island", "isle", RingStyles.ModeOf(new RingLook { Mode = "game", Style = "gibt-es-nicht" }));
            Same("Unbekannte Art = wie die Island", "isle", RingStyles.ModeOf(new RingLook { Mode = "quatsch" }));
            var first = new RingLook();
            s.GameStyle = "wild"; RingStyles.SetMode(s, first, "game");
            Same("„Eigener Stil“ beginnt mit dem der Island", "wild", first.Style);
            first.Style = "mc"; RingStyles.SetMode(s, first, "normal"); RingStyles.SetMode(s, first, "game");
            Same("Der ausgesuchte Stil bleibt gemerkt", "mc", first.Style);
            s.GameStyle = ""; first = new RingLook(); RingStyles.SetMode(s, first, "game");
            Ok("Ohne Stil der Island: der erste", GameStyles.Find(first.Style) != null);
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
            Ok("Jeder Stil hat seine eigenen", RingStyles.Inks(i, "zwie") == ("#112233", "#FF2D95") && RingStyles.Inks(i, "wild") == ("", ""));
            RingStyles.SetInk(i, "zwie", 0, ""); RingStyles.SetInk(i, "zwie", 1, "");
            Same("Zurückgesetzt bleibt nichts liegen", 0, i.GameInk.Count);
            var zwie = GameStyles.Find("zwie");
            Color ink = Color.FromRgb(0xFF, 0x2D, 0x95);
            Ok("Eigene Leuchtfarbe gilt im Dark Mode", new GameLook(zwie, true, null, "#FF2D95").A == ink && new GameLook(zwie, true, null, "#FF2D95").B == new GameLook(zwie, true).B);
            Ok("… aber nicht farbig", new GameLook(zwie, false, null, "#FF2D95").A == new GameLook(zwie, false).A);
            Ok("Andere Farben, anderer Schlüssel", new GameLook(zwie, true, null, "#FF2D95").Key != new GameLook(zwie, true).Key && new GameLook(zwie, true, null, "", "quatsch").Key == new GameLook(zwie, true).Key);

            // Einstellungen kommen zurück, Lücken werden gefüllt
            var save = new Settings { RingLook = new RingLook { Mode = "normal", Ground = "#FF2D95", Rim = "gemini", Symbol = null }, GameScene = false, GameFont = false, GameSigns = false };
            save.RingLooks["timer"] = new RingLook { Mode = "game", Style = "wild", World = "zora", Dark = true, InkA = "#FFD60A" };
            save.RingLooks["claude"] = null;
            save.GameInk["wild"] = "#111111 -";
            save.Save();
            var back = Settings.Load();
            Ok("Aussehen der Kreise kommt zurück", back.RingLook.Mode == "normal" && back.RingLook.Ground == "#FF2D95" && back.RingLook.Rim == "gemini" && back.RingLook.Symbol == "" &&
                back.RingLooks.Count == 1 && back.RingLooks["timer"].World == "zora" && back.RingLooks["timer"].Dark && back.RingLooks["timer"].InkA == "#FFD60A");
            Ok("Schalter und Leuchtfarben der Island kommen zurück", !back.GameScene && !back.GameFont && !back.GameSigns && back.GameInk["wild"] == "#111111 -");
            new Settings().Save();

            Exception bad = null;
            var lines = new List<(string Name, bool Good, string More)>();
            var ui = new Thread(() => { try { RingPaintTest((n, ok, more) => lines.Add((n, ok, more))); } catch (Exception ex) { bad = ex; } finally { GameLook.Now = null; GameLook.Notch = false; GameLook.Signs = GameLook.Scene = GameLook.Type = true; } });
            ui.SetApartmentState(ApartmentState.STA);
            ui.Start(); ui.Join();
            Ok("Kreise lassen sich färben", bad == null, bad?.Message);
            foreach (var (name, good, more) in lines) Ok(name, good, more);
        }

        /// <summary>Einen Kreis bauen, zeichnen und an festen Stellen die Farbe messen.</summary>
        static void RingPaintTest(Action<string, bool, string> check)
        {
            Color red = Color.FromRgb(255, 0, 0), blue = Color.FromRgb(0, 0, 255), green = Color.FromRgb(0, 255, 0);
            double width = 36;
            // Inhalt: grünes Quadrat in der Mitte des Symbols, daneben ein grünes Quadrat als „Text“
            FrameworkElement Layer(bool picture = false, bool gauge = false)
            {
                var g = new Grid { Width = 160, HorizontalAlignment = HorizontalAlignment.Left };
                if (gauge) g.Children.Add(new GameGauge(28, 2.6, false) { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) });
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
                dress = new RingDress(content, new GamePulse { Free = true }, () => GameLook.Notch ? new CornerRadius(0, 0, 14, 14) : new CornerRadius(18));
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
            GameLook.Notch = true;
            layer = Layer();
            Build(RingWear.Of("t3", new[] { Colors.White }, new[] { red }, null), layer); dress.Paint(false, false, false, layer, false);
            Is("Notch: oben nahtlos in Schwarz", Colors.Black, 18, 0);
            Is("… und unten in voller Farbe", Colors.White, 18, 28);
            Is("Notch: Rand unten", red, 18, 35);
            GameLook.Notch = false;

            // Spiel-Stil: Der Fortschrittsring bleibt, gefärbt wird nur, was in ihm steht
            foreach (var g in GameStyles.All)
            {
                var look = new GameLook(g, true);
                Color[] Shot(Color? symbol)
                {
                    GameLook.Now = look;
                    var l = Layer(gauge: true);
                    GameLook.Now = null;
                    l.Measure(new Size(160, 36));
                    foreach (var gg in ((Grid)l).Children.OfType<GameGauge>()) gg.Set(1, false);
                    Build(new RingWear("g" + g.Key + symbol) { Game = look, Symbol = symbol }, l);
                    dress.Paint(false, false, false, l, false);
                    return new[] { At(18, 5), At(18, 18) };
                }
                Color[] own = Shot(null), dyed = Shot(red);
                check(g.Title + ": Symbol gefärbt, Fortschrittsring nicht", own[0] == dyed[0] && Near(own[1], green) && Near(dyed[1], red), $"Ring {own[0]} → {dyed[0]}, Symbol {own[1]} → {dyed[1]}");
            }

            // Schalter der Island: Ohne Landschaft ist die große Seite schwarz
            GameLook.Now = new GameLook(GameStyles.Find("wild"), false);
            Color Page(bool scene)
            {
                GameLook.Scene = scene;
                var back = new GameBack(new GamePulse { Page = 1, PageTo = 1, PageW = 300, PageH = 160 });
                back.Measure(new Size(300, 160)); back.Arrange(new Rect(0, 0, 300, 160));
                var rt = new RenderTargetBitmap(300, 160, 96, 96, PixelFormats.Pbgra32);
                rt.Render(back);
                var p = new byte[300 * 160 * 4];
                rt.CopyPixels(p, 300 * 4, 0);
                return Color.FromRgb((byte)p.Where((_, n) => n % 4 == 2).Average(v => v), (byte)p.Where((_, n) => n % 4 == 1).Average(v => v), (byte)p.Where((_, n) => n % 4 == 0).Average(v => v));
            }
            var with = Page(true); var without = Page(false);
            check("Landschaft an: man sieht sie", with.R + with.G + with.B > 60, with.ToString());
            check("Landschaft aus: schwarz", without == Colors.Black, without.ToString());
            GameLook.Type = false;
            check("Schrift des Spiels aus: die normale", GameStyles.All.All(g => { var l = new GameLook(g, false); return l.Font == null && l.FontScale == 1 && l.Slant == FontStyles.Normal; }), "");
        }
    }
}
