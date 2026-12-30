using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Zelda;

namespace DynamicIsland.Pruefung
{
    static partial class Pruefung
    {
        /// <summary>Welten eines Layouts; die Schreine haben nur ein Aussehen und damit genau eine leere.</summary>
        static string[] LayoutWorlds(string key) => GameWorlds.Of(key).Select(w => w.Key).DefaultIfEmpty("").ToArray();

        /// <summary>Zelda-Layouts: Tabellen, Vorrang vor Jahreszeiten, Kostüme, gespeicherte Werte, Farbtausch und die Zeichnungen selbst.</summary>
        static void GameTest()
        {
            Same("Drei Spiele, dann die zwei Schreine", "wild himmel zwie s-wild s-himmel", string.Join(" ", GameStyles.All.Select(g => g.Key)));
            Same("Dreiundzwanzig Spiele im Kostüm-Vorrat", 23, GameStyles.Wardrobe.Length);
            Same("Kurznamen sind eindeutig", 23, GameStyles.Wardrobe.Select(g => g.Key).Distinct().Count());
            foreach (var g in GameStyles.Wardrobe) Ok(g.Title + ": beide Farben lesbar", ColorConverter.ConvertFromString(g.A) is Color && ColorConverter.ConvertFromString(g.B) is Color);
            Ok("Unbekannter Stil = aus", GameStyles.Find("gibt-es-nicht") == null && GameStyles.Find("") == null && GameStyles.Find(null) == null);
            Ok("Die entfernten Stile sind aus", GameStyles.Wardrobe.Except(GameStyles.All).All(g => GameStyles.Find(g.Key) == null && GameWorlds.Of(g.Key).Length == 0));

            // Kostüme: aus allen Spielen, selbst ausgesucht, das Layout hat damit nichts zu tun
            var keys = GameStyles.Wardrobe.SelectMany(g => g.Costumes.Select(c => c.Key)).ToList();
            Same("Dreißig Kostüme zum Aussuchen", 30, keys.Count);
            Same("Jedes Kostüm gibt es nur einmal", keys.Count, keys.Distinct().Count());
            Ok("Jedes Spiel hat mindestens eins", GameStyles.Wardrobe.All(g => g.Costumes.Length > 0 && g.Costumes.All(c => c.Name != "")));
            Ok("Guardian gehört zu Breath of the Wild", GameStyles.StyleOfCostume("waechter")?.Key == "wild");
            Ok("Ein Kostüm aus einem entfernten Stil bleibt", GameStyles.StyleOfCostume("miner")?.Key == "mc" && GameStyles.CostumeName("miner") == "Miner");
            Ok("Eine neue Katze trägt kein Kostüm", new CatConfig().Costume == "" && !new CatConfig().CostumeDark);
            Same("Name des Kostüms", "Wolf Link", GameStyles.CostumeName("wolf"));
            Ok("Leeres oder unbekanntes Kostüm = keins", GameStyles.StyleOfCostume("") == null && GameStyles.StyleOfCostume(null) == null && GameStyles.StyleOfCostume("gibt-es-nicht") == null && GameStyles.CostumeName("x") == "");

            // Feste gehen vor, normale Jahreszeiten nicht
            Ok("Kein Fest: Platz für das Layout", GameStyles.OwnsDeco(null));
            foreach (var k in new[] { "winter", "spring", "summer", "autumn" }) Ok("Layout geht vor: " + k, GameStyles.OwnsDeco(new DayTheme { Key = k }));
            foreach (var k in new[] { "nye", "halloween", "xmas", "eid", "hanukkah", "own" }) Ok("Fest geht vor: " + k, !GameStyles.OwnsDeco(new DayTheme { Key = k }));
            Ok("Mehr Bewegung = kürzere Pausen", GameStyles.RestMinutes("dezent") == 10 && GameStyles.RestMinutes("normal") == 5 && GameStyles.RestMinutes("viel") == 2 && GameStyles.RestMinutes("quatsch") == 10);

            WorldTest();
            LayoutSettingsTest();
            InkSwapTest();
            CostumeDrawTest();
            LayoutDrawTest();
        }

        /// <summary>Welten der Layouts: Tabelle, Wahl, täglicher Wechsel und Wechsel nach Wetter.</summary>
        static void WorldTest()
        {
            Same("Welten insgesamt", 16, GameStyles.All.Sum(g => GameWorlds.Of(g.Key).Length));
            foreach (var g in GameStyles.All)
            {
                var w = GameWorlds.Of(g.Key);
                if (g.Shrine)
                {
                    Ok(g.Title + ": ein Aussehen, keine Welten", w.Length == 0 && WeltFarben.Alle[g.Key].Length == 1 && g.Costumes.Length == 0);
                    Same(g.Title + ": Farben der Zeichnung", g.A + g.B, WeltFarben.Alle[g.Key][0].A + WeltFarben.Alle[g.Key][0].B);
                    continue;
                }
                Same(g.Title + ": jede Welt gibt es einmal", w.Length, w.Select(o => o.Key).Distinct().Count());
                Ok(g.Title + ": Hinweis zum Wetter", GameWorlds.Hint(g.Key) != "");
                // Auswahl und Zeichnung führen eigene Tabellen: gleiche Welten, gleiche Namen, gleiche Farben
                Same(g.Title + ": Welten der Zeichnung", string.Join(" ", w.Select(o => $"{o.Key}={o.Title},{o.A ?? g.A},{o.B ?? g.B}")), string.Join(" ", WeltFarben.Alle[g.Key].Select(o => $"{o.Key}={o.Name},{o.A},{o.B}")));
            }
            // Breath of the Wild: Die Hauptfarben müssen sich auf einen Blick unterscheiden (Abstand im Farbkreis oder deutlich blasser)
            var main = WeltFarben.Alle["wild"].Select(o => (o.Name, Q: Farbtausch.Hsv(Farben.Lies(o.A)))).ToArray();
            for (int i = 0; i < main.Length; i++)
                for (int j = i + 1; j < main.Length; j++)
                {
                    double d = Math.Abs(main[i].Q.H - main[j].Q.H) % 360;
                    Ok($"Hauptfarben verschieden: {main[i].Name} und {main[j].Name}", Math.Min(d, 360 - d) >= 25 || Math.Abs(main[i].Q.S - main[j].Q.S) >= 0.35, $"{Math.Min(d, 360 - d):0}°");
                }
            Same("Die Zeichnung kennt keine weiteren Spiele", GameStyles.All.Length, WeltFarben.Alle.Count);

            // Einführung und Vorführung: jedes Spiel, jede gezeigte Welt muss es geben
            Same("Einführung: Kapitel", 17, IntroActivity.Chapters.Length);
            Ok("Einführung: Zelda-Layouts vor den Katzen", IntroActivity.IndexOf("styles") == IntroActivity.IndexOf("cats") - 1);
            Ok("Vorführung zeigt alle drei Spiele und beide Schreine, jedes am Stück", IntroActivity.StyleHighlights.Select(o => o.Style).Distinct().Count() == GameStyles.All.Length
                && IntroActivity.StyleHighlights.Zip(IntroActivity.StyleHighlights.Skip(1), (a, b) => a.Style != b.Style).Count(x => x) == GameStyles.All.Length - 1);
            Ok("Vorführung zeigt auch den Dark Mode", IntroActivity.StyleHighlights.Any(o => o.Dark));
            foreach (var o in IntroActivity.StyleHighlights) Ok("Vorführung: " + IntroActivity.StyleName(o), GameStyles.Find(o.Style) is { } st && (st.Shrine ? o.World == "" && IntroActivity.StyleLook(o).World == null : GameWorlds.Find(o.Style, o.World)?.Key == o.World && IntroActivity.StyleLook(o).World.Key == o.World));
            Ok("Vorführung dauert 30 bis 36 Sekunden", IntroActivity.StyleSeconds >= 30 && IntroActivity.StyleSeconds <= 36, IntroActivity.StyleSeconds);
            Ok("Einführung zählt Welten und Kostüme richtig", IntroActivity.Chapters[IntroActivity.IndexOf("styles")].Points is { Length: 5 } p && p[1].StartsWith("16 ") && p[4].StartsWith("30 ") && p[4].Contains(" 23 "));

            string At(string style, string wish, string change, DateTime day, params string[] moods) => GameWorlds.Pick(style, wish, change, day, moods)?.Key;
            var one = new DateTime(2026, 12, 23, 9, 0, 0);
            Ok("Unbekanntes Spiel hat keine Welten", GameWorlds.Of("mc").Length == 0 && GameWorlds.Of(null).Length == 0 && GameWorlds.Pick("mc", "nether", "tag", one, null) == null);
            Same("Ohne Wahl gilt die erste Welt", "hyrule", At("wild", null, null, one, "snow"));
            Same("Fest: die ausgesuchte bleibt, egal wie das Wetter ist", "eldin", At("wild", "eldin", "fest", one, "snow"));
            Same("Unbekannte Welt fällt auf die erste zurück", "hyrule", At("wild", "gibt-es-nicht", "fest", one));
            Same("Jeden Tag: morgens und abends dieselbe", At("wild", "", "tag", one), At("wild", "", "tag", one.AddHours(14)));
            Same("Jeden Tag: nach sieben Tagen war jede einmal dran", 7, Enumerable.Range(0, 7).Select(i => At("wild", "", "tag", one.AddDays(i))).Distinct().Count());
            Ok("Jeden Tag geht auch bei falsch gestellter Uhr", At("wild", "", "tag", new DateTime(1999, 5, 5)) != null);
            Same("Nach Wetter: Schnee", "hebra", At("wild", "eldin", "wetter", one, "snow", "night"));
            Same("Nach Wetter: passt nichts, bleibt die ausgesuchte", "eldin", At("wild", "eldin", "wetter", one, "quatsch"));
            Same("Nach Wetter ohne Wetterdaten", "eldin", GameWorlds.Pick("wild", "eldin", "wetter", one, null)?.Key);
            Same("Wetter: Gewitter in der Nacht", "storm rain night cloud", string.Join(" ", GameWorlds.Moods(95, 18, false, 23)));
            Same("Wetter: Schneeschauer am Tag", "snow cloud", string.Join(" ", GameWorlds.Moods(85, -2, true, 11)));
            Same("Wetter: heiß und klar", "hot clear", string.Join(" ", GameWorlds.Moods(0, 31, true, 14)));
            Same("Wetter: Sommerabend", "evening clear", string.Join(" ", GameWorlds.Moods(1, 22, true, 20)));
            Same("Wetter: Nebel", "fog cloud", string.Join(" ", GameWorlds.Moods(45, 6, true, 8)));
            Same("Wetter: Winterabend, es ist schon dunkel", "evening night clear", string.Join(" ", GameWorlds.Moods(0, 4, false, 18)));
            Same("Wetter: Winternacht", "night clear", string.Join(" ", GameWorlds.Moods(0, 4, false, 20)));
            Same("Wetter: früher Morgen ist kein Abend", "night clear", string.Join(" ", GameWorlds.Moods(0, 4, false, 6)));
            string Dark(string style, int hour) => GameWorlds.Pick(style, null, "wetter", one, GameWorlds.Moods(0, 4, false, hour))?.Key;
            Same("Winterabend: Twilight Princess zeigt Twilight Realm", "realm", Dark("zwie", 18));
            Same("Winterabend ohne Abendwelt: Breath of the Wild zeigt schon Eldin", "eldin", Dark("wild", 18));
            Same("Winternacht: Tears of the Kingdom zeigt The Depths", "depths", Dark("himmel", 22));
            Same("Mehr Bewegung: die nächste rückt vor", one.AddMinutes(2), GameStyles.NextMove(one.AddMinutes(9), one, "viel"));
            Same("Weniger Bewegung: die nächste bleibt", one.AddMinutes(1), GameStyles.NextMove(one.AddMinutes(1), one, "dezent"));
        }

        /// <summary>Speichern und Laden: neue Werte, kaputte Werte, eine Datei aus Version 2.7 mit einem entfernten Stil.</summary>
        static void LayoutSettingsTest()
        {
            string file = Path.Combine(dir, "einstellungen.json");
            var s = new Settings();
            Ok("Anfangs ist das Layout aus", s.GameStyle == "" && !s.GameDark && s.GameDeco == "dezent" && s.LayoutMap == "tag" && s.LayoutAnims.Count == 0);
            Ok("Anfangs ist keine Welt gewählt und nichts wechselt", s.GameWorld.Count == 0 && s.GameChange.Count == 0);
            s.GameStyle = "zwie"; s.GameDark = true; s.GameWorld["zwie"] = "snowpeak"; s.GameWorld["wild"] = "zora"; s.GameChange["wild"] = "wetter"; s.LayoutMap = "akku";
            s.LayoutAnims["hinweis"] = new LayoutAnim { Kind = "wellen", A = "#FF2D95", Speed = 1.5, Amount = 0.5 };
            s.Cats.Clear(); s.Cats.Add(new CatConfig { Costume = "wolf", CostumeDark = true });
            s.Save();
            var r = Settings.Load();
            Ok("Layout und Kostüm kommen zurück", r.GameStyle == "zwie" && r.GameDark && r.Cats.Count == 1 && r.Cats[0].Costume == "wolf" && r.Cats[0].CostumeDark);
            Ok("Welt und Wechsel kommen je Spiel zurück", r.GameWorld.Count == 2 && r.GameWorld["zwie"] == "snowpeak" && r.GameWorld["wild"] == "zora" && r.GameChange.Count == 1 && r.GameChange["wild"] == "wetter");
            Same("Karte und Animation kommen zurück", "akku hinweis=wellen,#FF2D95,,1.5,0.5", r.LayoutMap + " " + string.Join(" ", r.LayoutAnims.Select(x => x.Key + "=" + x.Value)));

            // von Hand verändert oder aus einer anderen Version: kaputte Werte werden zu den üblichen
            var j = JsonNode.Parse(File.ReadAllText(file)).AsObject();
            j["LayoutMap"] = null;
            j["LayoutAnims"] = JsonNode.Parse("{\"hinweis\":{\"Kind\":null,\"A\":null,\"B\":null,\"Speed\":0,\"Amount\":99},\"auf\":null,\"teilchen\":{\"Kind\":\"schnee\",\"Speed\":0.5,\"Amount\":2}}");
            File.WriteAllText(file, j.ToJsonString());
            r = Settings.Load();
            Same("Kaputte Animationen werden beim Laden geheilt", "hinweis=spiel,,,1,1 teilchen=schnee,,,0.5,2", string.Join(" ", r.LayoutAnims.OrderBy(x => x.Key).Select(x => x.Key + "=" + x.Value)));
            Same("Fehlt die Karte, zeigt sie „Mein Tag“", "tag", r.LayoutMap);
            j["LayoutAnims"] = null;
            File.WriteAllText(file, j.ToJsonString());
            Ok("Ganz ohne Animationen geht es auch", Settings.Load().LayoutAnims?.Count == 0);

            // Version 2.7 mit einem Stil, den es nicht mehr gibt
            j["GameStyle"] = "mc"; j["GameHearts"] = true; j["GameScene"] = false; j["GameFont"] = true; j["GameSigns"] = false;
            j["GameWorld"] = JsonNode.Parse("{\"mc\":\"nether\",\"wild\":\"zora\"}"); j["GameChange"] = JsonNode.Parse("{\"mc\":\"wetter\"}"); j["GameInk"] = JsonNode.Parse("{\"mc\":\"#112233 -\"}");
            j["RingLook"] = JsonNode.Parse("{\"Mode\":\"game\",\"Style\":\"mc\",\"World\":\"nether\"}");
            j["Cats"] = JsonNode.Parse("[{\"Name\":\"Mimi\",\"Breed\":\"black\",\"Costume\":\"miner\",\"CostumeDark\":true}]");
            j.Remove("LayoutMap"); j.Remove("LayoutAnims");
            File.WriteAllText(file, j.ToJsonString());
            r = Settings.Load();
            Ok("Alter Stil: das Layout ist aus", r.GameStyle == "mc" && GameStyles.Find(r.GameStyle) == null && GameWorlds.Pick(r.GameStyle, "nether", "wetter", DateTime.Now, new[] { "snow" }) == null);
            Ok("Alter Stil: die Katze behält ihr Kostüm", r.Cats.Count == 1 && r.Cats[0].Costume == "miner" && r.Cats[0].CostumeDark && GameStyles.CostumeName(r.Cats[0].Costume) == "Miner");
            Ok("Alter Stil: der Rest bleibt, Neues bekommt Standardwerte", r.GameWorld["wild"] == "zora" && r.LayoutMap == "tag" && r.LayoutAnims.Count == 0);
            Same("Alter Stil: Kreise machen mit der Island mit", "isle", RingStyles.ModeOf(RingStyles.For(r, "timer")));

            // Sicherung: Karte und Animationen gehören dazu und kommen heil zurück
            Ok("Sicherung kennt Karte und Animationen", new[] { "LayoutMap", "LayoutAnims" }.All(n => Backup.Groups.Any(g => g.Key == "look" && g.Names.Contains(n)) && !Backup.Never.Contains(n)));
            s.LayoutAnims["auf"] = new LayoutAnim { Kind = "kreis", Speed = -3 };
            var f = Backup.Read(Backup.Export(s, false, "1.0.0", new DateTime(2026, 12, 24)), out _);
            var target = new Settings();
            Backup.Apply(f, target, new[] { "look" }, dir);
            Same("Sicherung bringt Karte und Animationen zurück", "akku auf=kreis,,,1,1 hinweis=wellen,#FF2D95,,1.5,0.5", target.LayoutMap + " " + string.Join(" ", target.LayoutAnims.OrderBy(x => x.Key).Select(x => x.Key + "=" + x.Value)));
            new Settings().Save();

            // Was sich einstellen lässt, muss die Zeichnung kennen
            Ok("Karte: „Mein Tag“ steht zuerst", Wahl.Karten[0].Key == new Settings().LayoutMap && Wahl.Karten.Select(k => k.Key).Distinct().Count() == Wahl.Karten.Length);
            Ok("Animationen: die vom Spiel steht zuerst", Wahl.Arten.Count == 3 && Wahl.Arten.Values.All(a => a[0].Key == new LayoutAnim().Kind && a.Select(x => x.Key).Distinct().Count() == a.Length));
        }

        /// <summary>Eigene Leuchtfarben: Nur was im Ton der alten Farbe leuchtet, bekommt den neuen.</summary>
        static void InkSwapTest()
        {
            Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);
            double Tone(Color c) => Farbtausch.Hsv(c).H;
            double Far(double a, double b) { double d = Math.Abs(a - b) % 360; return Math.Min(d, 360 - d); }
            Ok("Farbtausch: ohne neue Farbe gibt es nichts zu tun", Farbtausch.Aus(("#5AD8FF", null), ("#FF9A3C", "")) == null);
            var swap = Farbtausch.Aus(("#5AD8FF", "#FF2D95"), ("#FF9A3C", null));
            Same("Farbtausch: die alte Farbe wird genau die neue", C("#FF2D95"), swap(C("#5AD8FF")));
            foreach (var hex in new[] { "#000000", "#0A0C0E", "#808080", "#C3C8CD", "#FFFFFF" }) Same("Farbtausch: Grau, Schwarz und Weiß bleiben: " + hex, C(hex), swap(C(hex)));
            var deep = swap(C("#1E6F88"));
            Ok("Farbtausch: ein dunkler Ton der alten bekommt den neuen Ton und bleibt dunkel", Far(Tone(deep), Tone(C("#FF2D95"))) < 8 && Farbtausch.Hsv(deep).V < 0.7, deep);
            Same("Farbtausch: Deckkraft bleibt", (byte)0x55, swap(Color.FromArgb(0x55, 0x5A, 0xD8, 0xFF)).A);
            Same("Farbtausch: die zweite Farbe ohne neue bleibt", C("#FF9A3C"), swap(C("#FF9A3C")));
            Same("Farbtausch: ein fremder Ton bleibt", C("#C23BFF"), swap(C("#C23BFF")));
            var both = Farbtausch.Aus(("#5AD8FF", "#FF9A3C"), ("#FF9A3C", "#5AD8FF"));
            Ok("Farbtausch: beide Farben tauschen die Plätze", both(C("#5AD8FF")) == C("#FF9A3C") && both(C("#FF9A3C")) == C("#5AD8FF"));

            var zwie = GameStyles.Find("zwie"); var snow = GameWorlds.Find("zwie", "snowpeak");
            var dark = new GameLook(zwie, true, snow, "#FF2D95", "#7A5CFF"); var bright = new GameLook(zwie, false, snow, "#FF2D95", "#7A5CFF");
            Ok("Eigene Farben gelten im Dark Mode", dark.A == C("#FF2D95") && dark.B == C("#7A5CFF") && dark.InkA == "#FF2D95" && dark.InkB == "#7A5CFF");
            Ok("… farbig gelten die der Welt", bright.A == C(snow.A) && bright.B == C(snow.B) && bright.InkA == null && bright.InkB == null);
            Ok("Die Farbe der Welt noch einmal ausgesucht = keine eigene", new GameLook(zwie, true, snow, snow.A).InkA == null);
        }

        /// <summary>Jedes Kostüm hat eine Zeichnung, farbig und im Dark Mode.</summary>
        static void CostumeDrawTest()
        {
            string empty = "";
            var bad = OnUi(() =>
            {
                foreach (var g in GameStyles.Wardrobe)
                    foreach (var c in g.Costumes)
                        foreach (var dark in new[] { false, true })
                        {
                            int n = 0;
                            foreach (var part in new[] { "back", "mid", "front" }) { var into = new Canvas(); CatCostumes.Draw(c.Key, part, into, dark ? g : null); n += into.Children.Count; }
                            if (n < 3) empty += c.Key + " ";
                        }
            });
            Ok("Alle Kostüme lassen sich zeichnen", bad == null, bad?.Message);
            Same("Kein Kostüm ist leer", "", empty);
        }

        /// <summary>
        /// Jedes Spiel in jeder Welt, farbig und im Dark Mode: durch alle Zustände schicken und dabei zeichnen, auch ohne Wetter, Akku, Musik und Termine.
        /// Die Seiten verteilen sich auf die Welten, damit es schnell bleibt: Jede kommt je Spiel farbig, im Dark Mode und mit leeren Daten dran.
        /// </summary>
        static void LayoutDrawTest()
        {
            string[] small = { "ruhe", "maus", "hinweis", "warten", "musik", "laden", "start", "wetter" };
            var faults = new List<string>(); var seen = new HashSet<string>(); int steps = 0; string restless = "";
            var clock = Stopwatch.StartNew();
            Daten Bare() => new Daten { Wetter = null, HatAkku = false, Musik = null, Nachricht = new HinweisDaten(), Warten = new HinweisDaten(), Laden = new HinweisDaten() };

            void Tour(string key, string world, bool dark, bool bare, IEnumerable<string> states, bool pro = false)
            {
                string place = $"{key}/{world}{(dark ? "/dunkel" : "")}{(bare ? "/leer" : "")}{(pro ? "/pro" : "")}", now = "bauen";
                void Fault(Exception ex)
                {
                    // Meldung mit der Zeile in der Zeichnung: So lässt sich der Fehler gleich finden
                    var at = ex.StackTrace?.Split('\n').FirstOrDefault(l => l.Contains(".cs:"))?.Trim() ?? "";
                    faults.Add($"{place} {now}: {ex.GetType().Name} {ex.Message} {at.Substring(at.LastIndexOfAny(new[] { '\\', '/' }) + 1)}");
                }
                Insel isl;
                try { isl = new Insel(IslandWindow.LayoutGame(key), bare ? Bare() : Daten.Beispiel(), new Wahl { Welt = world, Pro = pro }, dark); } catch (Exception ex) { Fault(ex); return; }
                foreach (var z in states)
                {
                    now = z;
                    try
                    {
                        isl.Gehe(z, false, z.StartsWith("s:") ? Beispiele.Seite(z.Substring(2)) : null);
                        foreach (var dt in new[] { 0.05, 0.05, 0.4, 1.6 }) { isl.Schritt(dt); isl.Bild(); steps++; }
                        if (!bare && !pro) seen.Add(key + (dark ? "/dunkel " : " ") + z);
                    }
                    catch (Exception ex) { Fault(ex); }
                }
                // Wieder zusammengeklappt muss alles stehen bleiben: Sonst rechnet die Island ewig weiter
                if (world != LayoutWorlds(key)[0]) return;
                for (int i = 0; i < 400 && isl.Laeuft; i++) { isl.Schritt(0.05); isl.Bild(); steps++; }
                if (isl.Laeuft) restless += place + " ";
            }

            var pages = Beispiele.Keys.Select(k => "s:" + k).ToArray();
            var bad = OnUi(() =>
            {
                foreach (var g in GameStyles.All)
                {
                    var worlds = LayoutWorlds(g.Key);
                    foreach (var dark in new[] { false, true })
                        for (int i = 0; i < worlds.Length; i++) Tour(g.Key, worlds[i], dark, false, small.Concat(pages.Where((_, n) => n % worlds.Length == i)).Append("ruhe"));
                    Tour(g.Key, worlds[0], false, true, small.Concat(pages).Append("s:gibt-es-nicht").Append("ruhe"));
                    if (!g.Pro) continue;
                    foreach (var w in worlds) Tour(g.Key, w, w == worlds[1], false, small.Append("s:player").Append("s:calendar").Append("ruhe"), true);
                    Tour(g.Key, worlds[0], false, true, small.Append("ruhe"), true);
                }
            });
            Ok("Zeichnungen laufen ohne Absturz", bad == null, bad?.Message);
            foreach (var f in faults.Take(40)) Ok("Zeichnen: " + f, false);
            Same("Alle Zustände und Seiten lassen sich zeichnen", GameStyles.All.Length * 2 * (small.Length + pages.Length), seen.Count);
            Same("Danach kommt jedes Layout zur Ruhe", "", restless);
            Ok("… und das dauert nicht zu lange", clock.Elapsed.TotalSeconds < 45, $"{clock.Elapsed.TotalSeconds:0.0} s, {steps} Bilder");
        }

        /// <summary>Zelda Pro: Tageslinie, Schlüssel und die Pille, die mit dem letzten Termin wieder schmal wird.</summary>
        static void ProTest()
        {
            var day = new[] { new Gipfel(20 * 60, 120), new Gipfel(9 * 60, 60), new Gipfel(15 * 60, 90) };
            var line = new Tageslinie(day, 14 * 60 + 30);
            Same("Termine stehen nach Uhrzeit", 9 * 60, line.Alle[0].Ab); Same("Der nächste ist der um 15 Uhr", 1, line.Naechster);
            Ok("Der nächste Gipfel ist der höchste", line.Hoehe(line.Alle[1].Mitte) > line.Hoehe(line.Alle[2].Mitte) && line.Hoehe(line.Alle[2].Mitte) > line.Hoehe(line.Alle[0].Mitte));
            // Fehlte ein Knopf (null), ging Einstellungen › Zelda-Layouts gar nicht erst auf
            int shown = -1; var noRow = OnUi(() => shown = ((System.Windows.Controls.WrapPanel)SetupWindow.ButtonRow(new System.Windows.Controls.Border(), null, new System.Windows.Controls.Border())).Children.Count);
            Ok("Knopfreihe mit fehlendem Knopf: " + noRow?.Message, noRow == null && shown == 2);
            Ok("Längere Termine sind breiter", Tageslinie.Hoehe(new Gipfel(600, 180), 600) > Tageslinie.Hoehe(new Gipfel(660, 60), 600));
            Same("Ein laufender Termin bleibt der nächste", 1, new Tageslinie(day, 16 * 60).Naechster);
            Ok("Nach dem letzten Termin gibt es keine Linie", !new Tageslinie(day, 22 * 60).Da); Ok("Ohne Termine auch nicht", !new Tageslinie(new Gipfel[0], 600).Da);
            var early = new Tageslinie(new[] { new Gipfel(5 * 60, 30), new Gipfel(23 * 60, 60) }, 4 * 60);
            Ok("Frühe und späte Termine passen auf die Linie", early.Ort(5 * 60) > 0 && early.Ort(23 * 60) < 1 && early.Von >= 0 && early.Bis <= 24 * 60);
            var wild = GameStyles.Find("wild");
            Ok("Pro baut neu", new GameLook(wild, false, pro: true).Build != new GameLook(wild, false).Build);
            foreach (var g in GameStyles.All.Where(g => g.Shrine)) Ok("Schreine haben keine Pro-Fassung: " + g.Title, !new GameLook(g, false, pro: true).Pro);
            foreach (var g in GameStyles.All.Where(g => !g.Shrine)) Ok("Pro gibt es für " + g.Title, new GameLook(g, false, pro: true).Pro && !new GameLook(g, false).Pro);
            Ok("Pro ist am Anfang aus", !new Settings().GamePro);
            var bad = OnUi(() =>
            {
                void Run(Insel i) { for (int n = 0; n < 40; n++) { i.Schritt(.05); i.Bild(); } }
                foreach (var g in GameStyles.All.Where(g => g.Pro))
                {
                    string welt = GameWorlds.Of(g.Key)[0].Key; Insel Neu(Daten x, bool pro) => new Insel(IslandWindowGame(g.Key), x, new Wahl { Welt = welt, Pro = pro }, false);
                    var d = Daten.Beispiel(); var isl = Neu(d, true); Run(isl); double wide = isl.Spiel.Mass(isl, "ruhe").W;
                    d.Heute.Clear(); isl.Frisch(); Run(isl); Ok("Ohne Termine wird die Pille schmal: " + g.Title, isl.Spiel.Mass(isl, "ruhe").W < wide);
                    var alt = Neu(Daten.Beispiel(), false); Same("Klassisch bleibt so breit wie immer: " + g.Title, 200.0, alt.Spiel.Mass(alt, "ruhe").W);
                }
                // Twilight Princess: Schattenseite, sobald im Fokus etwas wartet
                var f = Daten.Beispiel(); var tp = new Insel(new Tp(), f, new Wahl { Welt = GameWorlds.Of("zwie")[0].Key, Pro = true }, false); Run(tp); double still = tp.Spiel.Mass(tp, "ruhe").W;
                f.Fokus = true; tp.Frisch(); Run(tp); Same("Fokus ohne Wartende braucht keinen Platz", still, tp.Spiel.Mass(tp, "ruhe").W);
                f.Wartend = 12; tp.Frisch(); Run(tp); Ok("Wartende Hinweise bekommen Platz für ihre Zahl", tp.Spiel.Mass(tp, "ruhe").W > still);
                // Tears of the Kingdom: morgen, heute, Verlauf
                Ok("Drei Ebenen", Totk.Ebene("s:morgen") == 1 && Totk.Ebene("start") == 0 && Totk.Ebene("s:verlauf") == -1 && Totk.Ebene("s:calendar") == null && Totk.Ebene("ruhe") == null);
                var tk = new Insel(new Totk(), Daten.Beispiel(), new Wahl { Welt = "sky", Pro = true }, false); Run(tk);
                foreach (var z in new[] { "start", "s:morgen", "start", "s:verlauf", "s:morgen", "start", "ruhe" })
                {
                    tk.Gehe(z, false, z == "s:morgen" || z == "s:verlauf" ? LevelDemo.Page(z == "s:morgen") : null); tk.Schritt(.05); tk.Bild(); Run(tk);
                    Ok("Ebene steht nach dem Wechsel gerade: " + z, tk.Zustand == z && Math.Abs(tk.Hub.V) < .01 && Math.Abs(tk.Box.K.Deck - 1) < .01);
                }
                tk.Gehe("start"); Run(tk); string go = null; for (double y = 138; y < 170 && go != "ebene:1"; y += 1) tk.Klicke(new System.Windows.Point(tk.W.V - 11, y), out go);
                Same("Der untere Strich führt zu morgen", "ebene:1", go);
            });
            Ok("Pro läuft ohne Absturz", bad == null, bad?.ToString());
        }

        /// <summary>Auf einem eigenen Oberflächen-Faden laufen lassen; liefert den Fehler oder null.</summary>
        static Exception OnUi(Action act)
        {
            Exception bad = null;
            var t = new Thread(() => { try { act(); Zelda.Kn.Fertig(); /* nichts Halbgemaltes für den nächsten Faden übrig lassen */ } catch (Exception ex) { bad = ex; } });
            t.SetApartmentState(ApartmentState.STA);
            t.Start(); t.Join();
            return bad;
        }
    }
}
