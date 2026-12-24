using System;
using System.Linq;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Media;

namespace DynamicIsland.Pruefung
{
    static partial class Pruefung
    {
        /// <summary>Spiel-Stile: Tabelle, Vorrang vor Jahreszeiten, Kostüme, Herzen und gespeicherte Werte.</summary>
        static void GameTest()
        {
            Same("Dreiundzwanzig Stile", 23, GameStyles.All.Length);
            Same("Kurznamen sind eindeutig", 23, GameStyles.All.Select(g => g.Key).Distinct().Count());
            Ok("Zelda zeichnet GameArt, alle anderen haben eine eigene Haut", GameStyles.All.All(g => GameSkin.Of(g.Key) == null == (g.Key is "himmel" or "wild" or "zwie")));
            foreach (var g in GameStyles.All)
            {
                Ok(g.Title + ": beide Farben lesbar", ColorConverter.ConvertFromString(g.A) is Color && ColorConverter.ConvertFromString(g.B) is Color);
                Ok(g.Title + ": sechs Zeichen auf 10 × 10", g.Glyphs.Length == 6 && g.Glyphs.All(d => { var b = Geometry.Parse(d).Bounds; return b.Left >= 0 && b.Top >= 0 && b.Right <= 10 && b.Bottom <= 10; }));
            }
            Ok("Unbekannter Stil = aus", GameStyles.Find("gibt-es-nicht") == null && GameStyles.Find("") == null && GameStyles.Find(null) == null);
            var keys = GameStyles.All.SelectMany(g => g.Costumes.Select(c => c.Key)).ToList();
            Same("Jedes Kostüm gibt es nur einmal", keys.Count, keys.Distinct().Count());
            Ok("Guardian gehört zu Breath of the Wild", GameStyles.StyleOfCostume("waechter")?.Key == "wild");

            // Feste gehen vor, normale Jahreszeiten nicht
            Ok("Kein Fest: der Stil zeigt seine Deko", GameStyles.OwnsDeco(null));
            foreach (var k in new[] { "winter", "spring", "summer", "autumn" }) Ok("Stil geht vor: " + k, GameStyles.OwnsDeco(new DayTheme { Key = k }));
            foreach (var k in new[] { "nye", "halloween", "xmas", "eid", "hanukkah", "own" }) Ok("Fest geht vor: " + k, !GameStyles.OwnsDeco(new DayTheme { Key = k }));

            // Kostüm je Katze
            var wild = GameStyles.Find("wild");
            Same("Erste Katze von selbst", "waechter", GameStyles.CostumeFor(wild, "", 0));
            Same("Zweite Katze trägt etwas anderes", "wander", GameStyles.CostumeFor(wild, null, 1));
            Same("Fünfte Katze fängt von vorn an", "waechter", GameStyles.CostumeFor(wild, "", 4));
            Same("Ausgesucht: das dritte", "wald", GameStyles.CostumeFor(wild, "3", 0));
            Same("Kein Kostüm", "", GameStyles.CostumeFor(wild, "0", 0));
            Same("Wahl aus einem Stil mit mehr Kostümen", "priester", GameStyles.CostumeFor(GameStyles.Find("himmel"), "4", 0));
            Same("Stil aus: kein Kostüm", "", GameStyles.CostumeFor(null, "1", 0));

            // Herzen in Vierteln
            string H(int pct) => string.Join("", GameStyles.Hearts(pct));
            Same("Herzen 100 %", "44444", H(100));
            Same("Herzen 99 %: noch nicht voll", "44443", H(99));
            Same("Herzen 50 %", "44200", H(50));
            Same("Herzen 1 %: ein Viertel bleibt", "10000", H(1));
            Same("Herzen 0 %", "00000", H(0));
            Same("Herzen über 100 %", "44444", H(140));
            Ok("Herzen werden nie mehr, wenn der Akku sinkt", Enumerable.Range(0, 100).All(p => GameStyles.Hearts(p).Sum() <= GameStyles.Hearts(p + 1).Sum()));
            Ok("Mehr Deko = kürzere Pausen", GameStyles.RestMinutes("dezent") == 10 && GameStyles.RestMinutes("normal") == 5 && GameStyles.RestMinutes("viel") == 2 && GameStyles.RestMinutes("quatsch") == 10);

            WorldTest();

            // Einstellungen
            var s = new Settings();
            Ok("Anfangs ist keine Welt gewählt und nichts wechselt", s.GameWorld.Count == 0 && s.GameChange.Count == 0);
            Ok("Anfangs ist der Stil aus", s.GameStyle == "" && !s.GameDark && s.GameCats && s.GameHearts && s.GameDeco == "dezent");
            s.GameStyle = "zwie"; s.GameDark = true; s.GameWorld["zwie"] = "snowpeak"; s.GameWorld["mc"] = "nether"; s.GameChange["mc"] = "wetter"; s.Cats.Clear(); s.Cats.Add(new CatConfig { GameLook = "2" });
            s.Save();
            var r = Settings.Load();
            Ok("Stil und Kostüm-Wahl kommen zurück", r.GameStyle == "zwie" && r.GameDark && r.Cats.Count == 1 && r.Cats[0].GameLook == "2");

            Ok("Welt und Wechsel kommen je Stil zurück", r.GameWorld.Count == 2 && r.GameWorld["zwie"] == "snowpeak" && r.GameWorld["mc"] == "nether" && r.GameChange.Count == 1 && r.GameChange["mc"] == "wetter");

            // Zeichnen: jedes Kostüm, jede Landschaft, jeder Rand, ohne Fehler (braucht einen Oberflächen-Faden)
            Exception bad = null;
            string empty = "";
            var ui = new Thread(() =>
            {
                try
                {
                    foreach (var g in GameStyles.All)
                        foreach (var dark in new[] { false, true })
                        {
                            foreach (var c in g.Costumes)
                            {
                                int n = 0;
                                foreach (var part in new[] { "back", "mid", "front" }) { var into = new Canvas(); CatCostumes.Draw(c.Key, part, into, dark ? g : null); n += into.Children.Count; }
                                if (n < 3) empty += c.Key + " ";
                            }
                            foreach (var look in new GameWorld[] { null }.Concat(GameWorlds.Of(g.Key)).Select(o => new GameLook(g, dark, o)))
                            foreach (var (w, h) in new[] { (72.0, 72.0), (460, 72), (568, 256), (2.0, 2.0) })
                                foreach (var notch in new[] { false, true })
                                {
                                    GameLook.Notch = notch;
                                    var v = new DrawingVisual();
                                    using var dc = v.RenderOpen();
                                    var r = new System.Windows.CornerRadius(notch ? 0 : 36, notch ? 0 : 36, 36, 36);
                                    foreach (var (act, page, grow, at) in new[] { (0.0, 0.0, 1.0, 99.0), (0.2, 0.0, 0.05, 0.0), (0.4, 0.0, 0.3, 0.6), (0.4, 0.5, 0.5, 2.2), (1.0, 0.0, 1.0, 4.4), (1.0, 1.0, 1.0, 99.0) })
                                    {
                                        var p = new GamePulse { Act = act, Page = page, Break = grow, Deco = 1, At = at };
                                        look.Skin?.Behind(new Pinsel(dc), SkinFrame.Of(look, w, h, r, p, false));
                                        GameArt.Body(dc, look, w, h, r, p, w < 100, null);
                                        foreach (var side in new[] { "left", "center", "right" }) GameArt.Edge(dc, look, w, h, r, p, w < 100, side);
                                    }
                                    GameArt.Squares(dc, look, w, h, 0.5);
                                    GameScenes.Draw(dc, w, h, look, 3);
                                    foreach (var f in new[] { 0, 0.01, 0.5, 0.75, 1 }) GameArt.Gauge(dc, look, 28, 2.6, f, false, true);
                                    GameArt.HeartRow(dc, look, GameStyles.Hearts(63));
                                }
                        }
                }
                catch (Exception ex) { bad = ex; }
                finally { GameLook.Notch = false; }
            });
            ui.SetApartmentState(ApartmentState.STA);
            ui.Start(); ui.Join();
            Ok("Alles lässt sich zeichnen", bad == null, bad?.Message);
            Same("Kein Kostüm ist leer", "", empty);

            // Umriss: geschlossen einmal herum, in der Notch oben offen
            var plain = new GameLook(GameStyles.Find("hk"), false);
            SkinFrame Form(bool notch, string side) { GameLook.Notch = notch; try { return SkinFrame.Of(plain, 400, 72, new System.Windows.CornerRadius(notch ? 0 : 36, notch ? 0 : 36, 36, 36), new GamePulse(), false, side); } finally { GameLook.Notch = false; } }
            var ring = Form(false, "center").Rim(2, 120);
            Ok("Umriss bleibt in der Form", ring.Count == 120 && ring.All(q => q.X >= 1.9 && q.X <= 398.1 && q.Y >= 1.9 && q.Y <= 70.1));
            Ok("Umriss zeigt nach außen", ring.All(q => Math.Abs(q.Nx * q.Nx + q.Ny * q.Ny - 1) < 0.001 && (q.X - 200) * q.Nx + (q.Y - 36) * q.Ny > 0));
            var open = Form(true, "center").Rim(2, 120);
            Ok("Notch: kein Rand am Bildschirmrand oben", open.First().Y == 0 && open.Last().Y == 0 && open.First().X > 390 && open.Last().X < 10);
            Ok("Notch links in der Ecke: kein Rand an der linken Seite", Form(true, "left").Rim(2, 120).All(q => q.Nx > -0.5));
            Ok("Notch rechts in der Ecke: kein Rand an der rechten Seite", Form(true, "right").Rim(2, 120).All(q => q.Nx < 0.5));

            // Hinweis: läuft weich ein, zerfällt einmal und kommt zur Ruhe
            var pulse = new GamePulse { ActTo = 1, PageTo = 1, Break = 0, DecoTo = 1 };
            int steps = 0;
            while (pulse.Step(0.033) && steps < 400) steps++;
            Ok("Bewegung kommt zur Ruhe", steps < 100 && pulse.Act == 1 && pulse.Page == 1 && pulse.Break == 1 && pulse.Deco == 1, steps + " Bilder");
            foreach (var g in GameStyles.All.Where(g => GameSkin.Of(g.Key)?.HintTime > 0))   // Welle, Dash, Ballon …: genau einmal, dann ist Schluss
            {
                var p = new GamePulse { ActTo = 1 };
                p.Start(new GameLook(g, false));
                bool runs = p.At == 0 && p.Busy;
                double time = 0;
                while (p.Step(0.033) && time < 20) time += 0.033;
                Ok(g.Title + ": Effekt endet von selbst", runs && p.At == 99 && Math.Abs(time - GameSkin.Of(g.Key).HintTime) < 0.1, time.ToString("0.0") + " s");
            }
            var quick = new GamePulse { ActTo = 1 };
            quick.Start(new GameLook(GameStyles.Find("ac"), false));
            quick.Jump();
            Ok("Weniger Bewegung: kein halber Effekt bleibt stehen", quick.At == 99 && !quick.Busy);
        }

        /// <summary>Farben einer Welt gelten nur, solange der Stil zeichnet.</summary>
        static bool Swapped()
        {
            var look = new GameLook(GameStyles.Find("oot"), false, GameWorlds.Find("oot", "kokiri"));
            Color inside = default, faint = default;
            look.Tinted(() => { inside = ((Ink)"#6FA8FF").C; faint = ((Ink)"#6fa8ff80").C; });
            Color to = (Color)ColorConverter.ConvertFromString("#9BE86A");
            return inside == to && faint == Color.FromArgb(0x80, to.R, to.G, to.B) && ((Ink)"#6fa8ff").C == (Color)ColorConverter.ConvertFromString("#6fa8ff");
        }

        /// <summary>Welten der Stile: Tabelle, Wahl, täglicher Wechsel und Wechsel nach Wetter.</summary>
        static void WorldTest()
        {
            var with = GameStyles.All.Where(g => GameWorlds.Of(g.Key).Length > 0).ToList();
            Same("Welten insgesamt", 51, with.Sum(g => GameWorlds.Of(g.Key).Length));
            foreach (var g in with)
            {
                var w = GameWorlds.Of(g.Key);
                Same(g.Title + ": jede Welt gibt es einmal", w.Length, w.Select(o => o.Key).Distinct().Count());
                Ok(g.Title + ": Farben der Welten lesbar", w.All(o => (o.A == null || ColorConverter.ConvertFromString(o.A) is Color) && (o.B == null || ColorConverter.ConvertFromString(o.B) is Color)));
                Ok(g.Title + ": jede weitere Welt hat eine Zeichnung", w.Skip(1).All(o => GamePlaces.Of(g.Key, o.Key) != null));
                Ok(g.Title + ": Hinweis zum Wetter", GameWorlds.Hint(g.Key) != "");
            }
            // Einführung und Vorführung: Jeder gezeigte Stil und jede Welt muss es geben, die beiden Hauptspiele zuerst
            Same("Einführung: Kapitel", 17, IntroActivity.Chapters.Length);
            Ok("Einführung: Spiel-Stile vor den Katzen", IntroActivity.IndexOf("styles") == IntroActivity.IndexOf("cats") - 1);
            Ok("Vorführung beginnt mit Twilight Princess und Breath of the Wild", IntroActivity.StyleHighlights.Select(o => o.Style).Distinct().SequenceEqual(new[] { "zwie", "wild" }));
            foreach (var o in IntroActivity.StyleHighlights) Ok("Vorführung: " + IntroActivity.StyleName(o), GameStyles.Find(o.Style) != null && GameWorlds.Find(o.Style, o.World)?.Key == o.World);
            Ok("Farbtausch: alte Farbe wird neu, Deckkraft bleibt", Swapped());
            Ok("Stil ohne Welten", GameWorlds.Of("hk").Length == 0 && GameWorlds.Of(null).Length == 0 && GameWorlds.Pick("hk", "nether", "tag", DateTime.Now, null) == null);

            string At(string style, string wish, string change, DateTime day, params string[] moods) => GameWorlds.Pick(style, wish, change, day, moods)?.Key;
            var one = new DateTime(2026, 12, 23, 9, 0, 0);
            Same("Ohne Wahl gilt die erste Welt", "plains", At("mc", null, null, one, "snow"));
            Same("Fest: die ausgesuchte bleibt, egal wie das Wetter ist", "nether", At("mc", "nether", "fest", one, "snow"));
            Same("Unbekannte Welt fällt auf die erste zurück", "plains", At("mc", "gibt-es-nicht", "fest", one));
            Same("Jeden Tag: morgens und abends dieselbe", At("mc", "", "tag", one), At("mc", "", "tag", one.AddHours(14)));
            Same("Jeden Tag: nach neun Tagen war jede einmal dran", 9, Enumerable.Range(0, 9).Select(i => At("mc", "", "tag", one.AddDays(i))).Distinct().Count());
            Ok("Jeden Tag geht auch bei falsch gestellter Uhr", At("mc", "", "tag", new DateTime(1999, 5, 5)) != null);
            Same("Nach Wetter: Schnee", "snowy", At("mc", "nether", "wetter", one, "snow", "night"));
            Same("Nach Wetter: passt nichts, bleibt die ausgesuchte", "nether", At("mc", "nether", "wetter", one, "quatsch"));
            Same("Nach Wetter ohne Wetterdaten", "nether", GameWorlds.Pick("mc", "nether", "wetter", one, null)?.Key);
            Same("Wetter: Gewitter in der Nacht", "storm rain night cloud", string.Join(" ", GameWorlds.Moods(95, 18, false, 23)));
            Same("Wetter: Schneeschauer am Tag", "snow cloud", string.Join(" ", GameWorlds.Moods(85, -2, true, 11)));
            Same("Wetter: heiß und klar", "hot clear", string.Join(" ", GameWorlds.Moods(0, 31, true, 14)));
            Same("Wetter: Sommerabend", "evening clear", string.Join(" ", GameWorlds.Moods(1, 22, true, 20)));
            Same("Wetter: Nebel", "fog cloud", string.Join(" ", GameWorlds.Moods(45, 6, true, 8)));
            Same("Wetter: Winterabend, es ist schon dunkel", "evening night clear", string.Join(" ", GameWorlds.Moods(0, 4, false, 18)));
            Same("Wetter: Winternacht", "night clear", string.Join(" ", GameWorlds.Moods(0, 4, false, 20)));
            Same("Wetter: früher Morgen ist kein Abend", "night clear", string.Join(" ", GameWorlds.Moods(0, 4, false, 6)));
            string Dark(string style, int hour) => GameWorlds.Pick(style, null, "wetter", one, GameWorlds.Moods(0, 4, false, hour))?.Key;
            Same("Winterabend: Link’s Awakening zeigt Mabe Village", "mabe", Dark("la", 18));
            Same("Winterabend: Skyward Sword zeigt Eldin Volcano", "eldin", Dark("ss", 18));
            Same("Winterabend ohne Abendwelt: Minecraft zeigt schon The End", "end", Dark("mc", 18));
            Same("Winternacht: Link’s Awakening zeigt Mysterious Forest", "forest", Dark("la", 22));
            Same("Mehr Deko: nächste Bewegung rückt vor", one.AddMinutes(2), GameStyles.NextMove(one.AddMinutes(9), one, "viel"));
            Same("Weniger Deko: nächste Bewegung bleibt", one.AddMinutes(1), GameStyles.NextMove(one.AddMinutes(1), one, "dezent"));
        }
    }
}
