using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>
    /// Kapitel „Zelda-Layouts“ der Einführung: ein kleiner Bildschirm, auf dem die echte Island jedes der drei Spiele vorführt
    /// (Pille, Hinweis, große Seite, andere Welt, Pille), dazu zwei Katzen im passenden Kostüm.
    /// </summary>
    public sealed partial class IntroActivity
    {
        /// <summary>Was das Kapitel und „Alle Animationen abspielen“ zeigen: Spiel, Welt, Dark Mode. Je Spiel zwei Welten hintereinander, am Ende die beiden Schreine.
        /// Kein static-Feld: Chapters (andere Datei) wird vorher angelegt und bekäme sonst null.</summary>
        public static (string Style, string World, bool Dark)[] StyleHighlights => new[]
        {
            ("wild", "hyrule", false), ("wild", "hebra", false),
            ("himmel", "sky", false), ("himmel", "depths", true),
            ("zwie", "realm", false), ("zwie", "snowpeak", false),
            ("s-wild", "", false), ("s-himmel", "", false)   // die Schreine haben nur ein Aussehen
        };

        // Eine Geschichte in Sekunden: Pille, Hinweis, große Seite, andere Welt, wieder Pille, nächstes Spiel
        const double TaleHint = 1.0, TalePage = 2.7, TaleWorld = 5.0, TaleBack = 6.7, TaleLong = 7.5;
        // Schrein: Pille, Tor schließt und öffnet sich (Claude ist fertig), große Seite, wieder Pille
        const double ShrineHint = 0.8, ShrinePage = 3.4, ShrineBack = 5.2, ShrineLong = 6.0;
        public static double StyleSeconds => StyleHighlights.Select(s => s.Style).Distinct().Sum(k => GameStyles.Find(k).Shrine ? ShrineLong : TaleLong) + 0.4;

        /// <summary>Welten und Kostüme zählen mit, wenn neue dazukommen.</summary>
        static string[] StylePoints => new[]
        {
            "Drei Spiele als ganzes Layout: Pille, Hinweise, Seiten und Kreise",
            $"{GameStyles.All.Sum(g => GameWorlds.Of(g.Key).Length)} Welten, auf Wunsch jeden Tag eine andere oder nach Wetter",
            "Karte und Animationen stellst du selbst ein, dazu Dark Mode",
            "Zwei Schreine: Ist Claude fertig, öffnet sich das Tor",
            $"{GameStyles.Wardrobe.Sum(g => g.Costumes.Length)} Katzenkostüme aus {GameStyles.Wardrobe.Length} Spielen, die du selbst aussuchst"
        };

        /// <summary>„Twilight Princess · Snowpeak“, im Dark Mode mit „· Dark Mode“ dahinter.</summary>
        public static string StyleName((string Style, string World, bool Dark) s) =>
            GameStyles.Find(s.Style).Title + (GameWorlds.Find(s.Style, s.World) is { } w ? " · " + w.Title : "") + (s.Dark ? " · Dark Mode" : "");
        public static GameLook StyleLook((string Style, string World, bool Dark) s) => new GameLook(GameStyles.Find(s.Style), s.Dark, GameWorlds.Find(s.Style, s.World));

        FrameworkElement StylesLive()
        {
            const double w = 520, h = 320;
            var show = new LayoutShow(Calm, w, h);
            Grid Seat(HorizontalAlignment side) => new Grid { HorizontalAlignment = side, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 10, 9) };
            var left = Seat(HorizontalAlignment.Left); var right = Seat(HorizontalAlignment.Right);
            var label = Ui.Text("", 12, Ui.White);
            var tag = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255)), CornerRadius = new CornerRadius(14), Padding = new Thickness(11, 4, 11, 5),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 14), Child = label
            };

            void Cat(Grid at, CatConfig cfg, GameStyle style, int index, bool dark)
            {
                at.Children.Clear();
                cfg.Costume = style.Costumes[index % style.Costumes.Length].Key;
                cfg.CostumeDark = dark;
                try
                {
                    var v = new CatView(cfg, 70) { IsHitTestVisible = false };
                    at.Children.Add(v);
                    if (Calm) return;
                    v.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, Ms(320)));
                    At(0.5 + index * 0.25, () => { v.Wake(); v.Hop(); });
                }
                catch (Exception ex) { Program.Log(ex); }
            }
            var mimi = new CatConfig { Name = "Mimi", Breed = "black", Mood = "playful" };
            var simba = new CatConfig { Name = "Simba", Breed = "orange", Mood = "playful" };
            void Dress((string Style, string World, bool Dark) s) { var g = GameStyles.Find(s.Style); if (g.Costumes.Length == 0) return; Cat(left, mimi, g, 0, s.Dark); Cat(right, simba, g, 1, s.Dark); }
            void Say((string Style, string World, bool Dark) s) { label.Text = StyleName(s); Rise(tag, 0, 8); }

            // Erst loslegen, wenn das Bild wirklich zu sehen ist: Beim Aufklappen baut die Island ein Kapitel mehrmals und zeigt nur das letzte
            void Play()
            {
                void Step(double s, Action act) { if (s <= 0) act(); else At(s, () => { if (show.IsLoaded) act(); }); }
                double start = 0;
                foreach (var tale in StyleHighlights.GroupBy(s => s.Style))
                {
                    var one = tale.First(); var two = tale.Last();
                    if (GameStyles.Find(one.Style).Shrine)
                    {
                        Step(start, () => { show.Wear(StyleLook(one), "ruhe"); Say(one); });
                        Step(start + ShrineHint, () => show.Go("hinweis"));
                        Step(start + ShrinePage, () => show.Go("start"));
                        Step(start + ShrineBack, () => show.Go("ruhe"));
                        start += ShrineLong;
                        continue;
                    }
                    string page = one.Style == "himmel" ? "wetter" : "start";
                    Step(start, () => { show.Wear(StyleLook(one), "ruhe"); Say(one); Dress(one); });
                    Step(start + TaleHint, () => show.Go("hinweis"));
                    Step(start + TalePage, () => show.Go(page));
                    Step(start + TaleWorld, () => { show.Wear(StyleLook(two), page); Say(two); if (two.Dark != one.Dark) Dress(two); });
                    Step(start + TaleBack, () => show.Go("ruhe"));
                    start += TaleLong;
                }
            }
            bool played = false;
            show.Loaded += (s, e) => { if (played) return; played = true; Play(); };
            // Der Schein liegt hinter dem Bild statt darauf: Sonst müsste er bei jeder Bewegung neu gerechnet werden
            return new Grid { Width = w, Height = h, Children = { Card(null, Ui.Teal, w, h), show, left, right, tag } };
        }

        /// <summary>Erfundene Werte für die Vorführung, nichts vom echten Rechner.</summary>
        static Daten StyleDaten()
        {
            var d = new Daten
            {
                Jetzt = new DateTime(2026, 6, 18, 14, 32, 0), Zeit = "14:32", Datum = "Donnerstag, 18. Juni", Ort = "Musterstadt", HatAkku = true, Akku = 80,
                Wetter = new WetterDaten { Grad = 21, Gefuehlt = 22, Wind = 9, Feuchte = 48, Code = 1, Tag = true, Text = "Meist sonnig", Max = 23, Min = 12 },
                Nachricht = new HinweisDaten { Wer = "Claude ist fertig", Text = "insel · 4 Min", App = "Claude", Z = "claude", Gut = true, Fertig = true }, Geschafft = 3
            };
            foreach (var (h, code, grad) in new[] { (13, 1, 20), (14, 1, 21), (15, 0, 22), (16, 0, 23), (17, 2, 22), (18, 2, 21), (19, 3, 19), (20, 3, 18), (21, 80, 16), (22, 61, 15), (23, 61, 14), (0, 3, 13), (1, 0, 12) })
                d.Stunden.Add(new StundeDaten { H = h, Code = code, Grad = grad, Tag = h >= 5 && h < 22 });
            foreach (var (tag, code, max, min) in new[] { ("Heute", 1, 23, 12), ("Fr", 0, 25, 13), ("Sa", 2, 24, 14), ("So", 80, 19, 12), ("Mo", 95, 17, 11), ("Di", 3, 20, 10) })
                d.Tage.Add(new TagDaten { Tag = tag, Code = code, Max = max, Min = min });
            d.Termine.Add(new TerminDaten { H = 15, M = 30, Text = "Team-Runde" });
            d.Termine.Add(new TerminDaten { H = 18, M = 0, Text = "Kino mit Mia" });
            foreach (var (t, z, s) in new[] { ("Notiz", "stift", "note"), ("Timer", "uhr", "timer"), ("Kopieren", "kopieren", "clipboard"), ("GitHub", "zweig", "github"), ("Büro", "buero", "office"), ("Ton", "ton", "sound"), ("Kalender", "kalender", "calendar"), ("Mehr", "mehr", "apps") })
                d.Kacheln.Add(new Feld { T = t, Z = z, Geh = "s:" + s });
            return d;
        }

        /// <summary>
        /// Kleiner Bildschirm mit der echten Zeichnung der Layouts: oben mittig, wächst nach unten, die Mitte bleibt stehen.
        /// Spiel und Dark Mode blenden in eine neue Bühne über, Welt und Zustand wechseln in derselben. Weg vom Bildschirm schlafen die Bühnen.
        /// </summary>
        sealed class LayoutShow : Grid
        {
            // Große Seiten verkleinert, Pille und Hinweis vergrößert: beides gut lesbar und über den Katzen
            const double Small = 1.2, Large = 0.71, Top = 21;
            readonly bool calm;
            readonly double wide;
            readonly SolidColorBrush tone = new SolidColorBrush(Colors.Transparent);
            readonly Daten daten = StyleDaten();
            Buehne stage;
            GameLook look;

            public LayoutShow(bool calm, double w, double h)
            {
                this.calm = calm;
                wide = w;
                Width = w; Height = h;
                IsHitTestVisible = false;
                var corner = new CornerRadius(26.5); var inside = new Thickness(1.5);
                var ground = new LinearGradientBrush(Color.FromRgb(0x17, 0x1B, 0x20), Color.FromRgb(0x08, 0x0A, 0x0C), 90);
                ground.Freeze();
                // ein Hauch der Farbe dieser Welt, nach unten weg
                var fall = new LinearGradientBrush(Color.FromArgb(255, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), 90);
                fall.Freeze();
                Children.Add(new Border { CornerRadius = corner, Margin = inside, Background = ground });
                Children.Add(new Border { CornerRadius = corner, Margin = inside, Background = tone, OpacityMask = fall, Opacity = 0.13 });
            }

            /// <summary>Spiel, Welt und Dark Mode anziehen. Ist nur die Welt neu, färbt sich die Island selbst weich um.</summary>
            public void Wear(GameLook to, string state)
            {
                bool same = look != null && look.Build == to.Build;
                look = to;
                if (calm) tone.Color = to.A;
                else tone.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(to.A, S(0.6)));
                if (same)
                {
                    stage.Insel.Wahl.Welt = to.World?.Key;
                    stage.Insel.Waehle("welt");
                    Go(state);
                    Settle();
                    return;
                }

                var before = stage;
                var now = new Buehne { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Fehler = Program.Log };
                var at = new TranslateTransform(0, Top);
                now.RenderTransform = at;
                now.K.Setze(Insel.Gross(state) ? Large : Small);
                now.Bild += _ => { if (now.Insel is { } i) at.X = wide / 2 - i.W.V * now.K.V / 2; };
                now.Lebt = () => !calm && now == stage;
                now.Insel = new Insel(IslandWindow.LayoutGame(to.Style.Key), daten, IslandWindow.LayoutPlain(to), to.Dark, state) { Ruhig = calm };
                stage = now;
                Children.Add(now);
                Settle();
                if (before == null) return;
                if (calm) { Remove(before); return; }
                now.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, S(0.4)));
                var fade = new DoubleAnimation(0, S(0.4)) { BeginTime = S(0.12) };
                fade.Completed += (s, e) => Remove(before);
                before.BeginAnimation(OpacityProperty, fade);
            }

            /// <summary>In einen Zustand wechseln: ruhe, hinweis, start, wetter.</summary>
            public void Go(string state)
            {
                if (stage == null) return;
                double k = Insel.Gross(state) ? Large : Small;
                if (calm) stage.K.Setze(k); else stage.K.Ziel(k);
                stage.Insel.Gehe(state, calm);
                Settle();
                stage.Wecke();
            }

            /// <summary>„Bewegung reduzieren“: vorspulen, bis alles steht, und nur das Endbild zeigen.</summary>
            void Settle()
            {
                if (!calm || stage?.Insel == null) return;
                for (int i = 0; i < 3; i++) { stage.Insel.Schritt(2); stage.Schritt(0); }
            }

            void Remove(Buehne old) { old.Insel = null; Children.Remove(old); }
        }
    }
}
