using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>Kapitel „Spiel-Stile“ der Einführung: zuerst Twilight Princess und Breath of the Wild mit Welten, Dark Mode und verkleideten Katzen, danach kurz vier andere Spiele.</summary>
    public sealed partial class IntroActivity
    {
        /// <summary>Was das Kapitel und „Alle Animationen abspielen“ von den beiden Hauptspielen zeigen: Stil, Welt, Dark Mode.
        /// Kein static-Feld: Chapters (andere Datei) wird vorher angelegt und bekäme sonst null.</summary>
        public static (string Style, string World, bool Dark)[] StyleHighlights => new[]
        {
            ("zwie", "realm", false), ("zwie", "snowpeak", false), ("zwie", "realm", true),
            ("wild", "hyrule", false), ("wild", "zora", false), ("wild", "korok", true)
        };
        static (string Style, string World, bool Dark)[] StyleExtras => new[] { ("oot", "kokiri", false), ("mc", "cherry", false), ("hk", (string)null, false), ("hades", null, false) };
        const double StyleLong = 3.1, StyleShort = 1.7;
        public static double StyleSeconds => StyleHighlights.Length * StyleLong + StyleExtras.Length * StyleShort + 0.8;

        /// <summary>„23 Spiele …“ und „51 Welten …“ zählen mit, wenn neue dazukommen.</summary>
        static string[] StylePoints => new[]
        {
            $"{GameStyles.All.Count()} Spiele für Insel, Kreise, Hinweise und Seiten",
            $"{GameStyles.All.Sum(g => GameWorlds.Of(g.Key).Length)} Welten, auf Wunsch jeden Tag oder nach Wetter",
            "Dark Mode mit zwei Farben und eigenen Zeichen",
            "Passende Kostüme für die Katzen"
        };

        /// <summary>„Twilight Princess · Snowpeak“ oder „… · Dark Mode“.</summary>
        public static string StyleName((string Style, string World, bool Dark) s) =>
            GameStyles.Find(s.Style).Title + (s.Dark ? " · Dark Mode" : GameWorlds.Find(s.Style, s.World) is { } w ? " · " + w.Title : "");
        public static GameLook StyleLook((string Style, string World, bool Dark) s) => new GameLook(GameStyles.Find(s.Style), s.Dark, GameWorlds.Find(s.Style, s.World));

        FrameworkElement StylesLive()
        {
            var show = new StyleShow(Calm);
            var left = new Grid { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(18, 0, 0, 10) };
            var right = new Grid { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 18, 10) };
            var label = Ui.Text("", 14.5, Ui.White);
            var tag = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(170, 0, 0, 0)), CornerRadius = new CornerRadius(15), Padding = new Thickness(14, 5, 14, 6),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 16), Child = label
            };
            var g = new Grid { Children = { show, left, right, tag } };
            var card = Card(g, Ui.Teal);
            card.Padding = new Thickness(0);

            void Cat(Grid at, CatConfig cfg, GameStyle style, int index, bool dark)
            {
                at.Children.Clear();
                CatView.SeasonCostume = "game:" + GameStyles.CostumeFor(style, null, index) + ":" + (dark ? "1" : "0");
                try
                {
                    var v = new CatView(cfg, 78) { IsHitTestVisible = false };
                    at.Children.Add(v);
                    if (!Calm) At(0.5 + index * 0.25, () => { v.Wake(); v.Hop(); });
                }
                catch (Exception ex) { Program.Log(ex); }
                finally { CatView.SeasonCostume = null; }
            }
            var mimi = new CatConfig { Name = "Mimi", Breed = "black", Mood = "playful" };
            var simba = new CatConfig { Name = "Simba", Breed = "orange", Mood = "playful" };

            double when = 0;
            foreach (var step in StyleHighlights.Concat(StyleExtras))
            {
                var now = step;
                void Go()
                {
                    show.Set(StyleLook(now));
                    label.Text = StyleName(now);
                    Rise(tag, 0, 10);
                    var style = GameStyles.Find(now.Style);
                    Cat(left, mimi, style, 0, now.Dark); Cat(right, simba, style, 1, now.Dark);
                    At(0.55, () => show.Hint(true));
                }
                if (when == 0) Go(); else At(when, Go);
                when += StyleHighlights.Contains(step) ? StyleLong : StyleShort;
            }
            return card;
        }

        /// <summary>Kleiner Bildschirm in einem Spiel-Stil: Landschaft, Island und Kreis, gezeichnet wie die echten (GameScenes, GameArt).</summary>
        sealed class StyleShow : FrameworkElement
        {
            readonly bool calm;
            readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
            GameLook look, before;
            GamePulse pulse = new GamePulse { Free = true };
            double fade = 1, time = 4;
            DateTime last;

            public StyleShow(bool calm)
            {
                this.calm = calm;
                IsHitTestVisible = false;
                timer.Tick += (s, e) => Frame();
                Loaded += (s, e) => { last = DateTime.Now; if (!calm) timer.Start(); };
                Unloaded += (s, e) => timer.Stop();
            }

            public void Set(GameLook to)
            {
                before = calm ? null : look;
                look = to;
                fade = before == null ? 1 : 0;
                pulse = new GamePulse { Free = true, Deco = 1, DecoTo = 1 };
                InvalidateVisual();
            }

            public void Hint(bool on)
            {
                pulse.ActTo = on ? 1 : 0;
                if (on) pulse.Start(look);
                if (calm) { pulse.Jump(); InvalidateVisual(); }
            }

            void Frame()
            {
                double dt = Math.Min(0.06, (DateTime.Now - last).TotalSeconds);
                last = DateTime.Now;
                time += dt;
                GameArt.T += dt;
                fade = Math.Min(1, fade + dt * 2.6);
                if (fade >= 1) before = null;
                pulse.Step(dt);
                InvalidateVisual();
            }

            protected override void OnRender(DrawingContext dc)
            {
                double w = ActualWidth, h = ActualHeight;
                if (look == null || w < 60 || h < 60) return;
                var clip = new RectangleGeometry(new Rect(0, 0, w, h), 27, 27);
                clip.Freeze();
                dc.PushClip(clip);
                if (before != null) GameScenes.Draw(dc, w, h, before, time, false);
                dc.PushOpacity(fade);
                GameScenes.Draw(dc, w, h, look, time, false);

                // Island und Kreis in Vorschau-Einheiten (Pille 72 hoch); die Island bleibt in der Mitte und wird beim Hinweis breiter
                const double k = 0.62, high = 72;
                double act = Pinsel.Ease(pulse.Act), wide = 430 + 130 * act;
                dc.PushTransform(new MatrixTransform(k, 0, 0, k, w / 2 - wide * k / 2 - 14, 30));
                Shape(dc, wide, false);
                Say(dc, look.Style.Title, null, wide, 1 - act * 2);
                Say(dc, "Claude ist fertig", "insel · 4 Min", wide, act * 2 - 1);
                dc.PushTransform(new TranslateTransform(wide + 20, 0));
                Shape(dc, high, true);
                dc.PushTransform(new TranslateTransform(13, 13));
                GameArt.Gauge(dc, look, high - 26, 7, 0.68, false, false);
                dc.Pop(); dc.Pop(); dc.Pop();
                dc.Pop(); dc.Pop();
            }

            void Shape(DrawingContext dc, double w, bool ring)
            {
                const double h = 72;
                var r = new CornerRadius(h / 2);
                var outline = GameArt.Outline(w, h, r, 0);
                look.Tinted(() => look.Skin?.Behind(new Pinsel(dc), SkinFrame.Of(look, w, h, r, pulse, ring)));
                GameArt.Body(dc, look, w, h, r, pulse, ring, outline);
                GameArt.Edge(dc, look, w, h, r, pulse, ring, "center");
            }

            /// <summary>Text der Island in der Schrift des Stils: Titel mittig, mit Untertitel zweizeilig.</summary>
            void Say(DrawingContext dc, string title, string sub, double wide, double alpha)
            {
                if (alpha <= 0.02) return;
                FormattedText Line(string text, double size, Brush color, FontWeight weight) => new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                    new Typeface(look.Font ?? Ui.FontFor(size / 2), look.Slant, weight, FontStretches.Normal), size * (look.Skin?.FontScale ?? 1), color, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.PushOpacity(Math.Min(1, alpha));
                var a = Line(title, 25, Ui.White, FontWeights.SemiBold);
                var b = sub == null ? null : Line(sub, 20, Ui.Dim, FontWeights.Normal);
                double y = (72 - a.Height - (b?.Height ?? 0) * 0.92) / 2 - (b == null ? 0 : 2);
                dc.DrawText(a, new Point((wide - a.Width) / 2, y));
                if (b != null) dc.DrawText(b, new Point((wide - b.Width) / 2, y + a.Height * 0.94));
                dc.Pop();
            }
        }
    }
}
