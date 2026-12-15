using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace DynamicIsland
{
    /// <summary>
    /// Einführung: stellt die Island in 5 kurzen Schritten vor (Willkommen, Antippen, Halten, Funktionen, Fertig).
    /// Läuft von allein weiter, Antippen springt weiter, „Überspringen“ beendet. Kommt beim ersten Start von selbst,
    /// danach über Einstellungen › Allgemein oder das Halte-Menü.
    /// </summary>
    public sealed class IntroActivity : Activity
    {
        public const string Glyph = "";   // Stern

        static readonly double[] Seconds = { 3.6, 3.8, 3.8, 4.4, 7.0 };
        const int Steps = 5;

        readonly IslandWindow host;
        Grid stage;
        StackPanel dots;
        TextBlock skip;
        int step = -1;
        DateTime stepStart;
        bool closing;

        public IntroActivity(IslandWindow h)
        {
            host = h;
            Id = "intro";
            Priority = 9;
        }

        bool Calm => Ui.ReduceMotion;
        TimeSpan Ms(double ms) => TimeSpan.FromMilliseconds(Calm ? 1 : ms);

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(420, 240);

        public override FrameworkElement BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Ui.Yellow)), Ui.Text("Einführung", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override FrameworkElement BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Ui.Yellow));

        public override FrameworkElement BuildExpanded()
        {
            var root = new Grid { Margin = new Thickness(18, 10, 18, 10), Background = Brushes.Transparent, ClipToBounds = false };
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            stage = new Grid();
            root.Children.Add(stage);

            var bottom = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            dots = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            for (int i = 0; i < Steps; i++)
                dots.Children.Add(new Border { Height = 6, Width = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(3, 0, 3, 0), Background = Ui.Faint });
            bottom.Children.Add(dots);
            skip = Ui.Link("Überspringen", Close, 12);
            skip.Foreground = Ui.Dim;
            skip.HorizontalAlignment = HorizontalAlignment.Right;
            skip.VerticalAlignment = VerticalAlignment.Center;
            bottom.Children.Add(skip);
            Grid.SetRow(bottom, 1);
            root.Children.Add(bottom);

            int show = Math.Max(0, step);
            step = -1;
            Go(show);
            return root;
        }

        public override void Update()
        {
            if (closing || step < 0) return;
            if ((DateTime.Now - stepStart).TotalSeconds < Seconds[step]) return;
            if (step < Steps - 1) Go(step + 1);
            else Close();
        }

        /// <summary>Antippen: nächster Schritt (am Ende schließen).</summary>
        public void Next()
        {
            if (step < Steps - 1) Go(step + 1);
            else Close();
        }

        public void Close()
        {
            if (closing) return;
            closing = true;
            host.EndIntro(this);
        }

        /// <summary>Zu einem Schritt wechseln: altes Bild weich weg, neues mit Bewegung herein.</summary>
        public void Go(int n)
        {
            if (stage == null) { step = n; return; }
            n = Math.Clamp(n, 0, Steps - 1);
            stepStart = DateTime.Now;
            if (n == step) return;
            step = n;

            foreach (UIElement old in stage.Children)
            {
                var o = old;
                var fade = new DoubleAnimation(0, Ms(180));
                fade.Completed += (s, e) => stage.Children.Remove(o);
                o.IsHitTestVisible = false;
                o.BeginAnimation(UIElement.OpacityProperty, fade);
            }
            var view = n switch { 0 => Welcome(), 1 => Tap(), 2 => Hold(), 3 => Features(), _ => Done() };
            stage.Children.Add(view);

            for (int i = 0; i < dots.Children.Count; i++)
            {
                var d = (Border)dots.Children[i];
                d.BeginAnimation(FrameworkElement.WidthProperty, new DoubleAnimation(i == n ? 18 : 6, Ms(320)) { EasingFunction = new BackEase { Amplitude = 0.4 } });
                d.Background = i == n ? Ui.White : Ui.Faint;
            }
            skip.Visibility = n == Steps - 1 ? Visibility.Hidden : Visibility.Visible;
        }

        // ---------------------------------------------------------------- Schritte

        FrameworkElement Welcome()
        {
            var g = new Grid();
            // Lichtringe, die von der Mitte nach außen laufen
            for (int i = 0; i < 3; i++) g.Children.Add(Ripple(Ui.Yellow, 1.2 * i, 2.4));

            var title = new TextBlock
            {
                Text = "Die Geile Insel",
                FontSize = 30,
                FontWeight = FontWeights.Bold,
                FontFamily = Ui.FontFor(30),
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = Shimmer()
            };
            var sub = Ui.Text("Deine Insel oben am Bildschirmrand", 14, Ui.Dim, false);
            sub.HorizontalAlignment = HorizontalAlignment.Center;
            var col = Ui.VStack(6, title, sub);
            col.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(col);
            Rise(title, 0, 26, true);
            Rise(sub, 380, 14);
            return g;
        }

        FrameworkElement Tap()
        {
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // kleine Insel, die nach dem Antippen aufklappt – und wieder zu
            var mini = MiniIsland(96, 26);
            var inner = Ui.HStack(8, Ui.Glyph(DashTiles.Get("player")?.Glyph ?? "", 15, Ui.Br(Ui.Pink)), Ui.Text("Gerade läuft", 12, Ui.White));
            inner.HorizontalAlignment = HorizontalAlignment.Center;
            inner.VerticalAlignment = VerticalAlignment.Center;
            inner.Opacity = 0;
            mini.Child = inner;
            var host2 = new Grid { VerticalAlignment = VerticalAlignment.Center };
            host2.Children.Add(mini);
            var tapDot = Ripple(Ui.WhiteC, 0.1, 2.6, 46, false);
            host2.Children.Add(tapDot);
            g.Children.Add(host2);

            if (!Calm)
            {
                var ease = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut };
                Loop(mini, FrameworkElement.WidthProperty, 96, 230, 0.5, 2.6, ease);
                Loop(mini, FrameworkElement.HeightProperty, 26, 64, 0.5, 2.6, ease);
                Loop(inner, UIElement.OpacityProperty, 0, 1, 0.75, 2.6, null);
            }
            else { mini.Width = 230; mini.Height = 64; inner.Opacity = 1; }

            var txt = Caption("Antippen", "Die Insel klappt auf – Musik, Timer, Hinweise ganz groß.");
            Grid.SetRow(txt, 1);
            g.Children.Add(txt);
            Rise(txt, 120, 12);
            return g;
        }

        FrameworkElement Hold()
        {
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Ring füllt sich wie beim Gedrückthalten, dann springen die Kacheln auf
            const double d = 58, t = 4;
            var ringBg = new Ellipse { Width = d, Height = d, Stroke = Ui.Faint, StrokeThickness = t };
            double len = Math.PI * (d - t) / t;
            var ring = new Ellipse
            {
                Width = d, Height = d, Stroke = Ui.Br(Ui.Blue), StrokeThickness = t,
                StrokeDashArray = new DoubleCollection { len, len }, StrokeDashOffset = len,
                StrokeDashCap = PenLineCap.Round, RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(-90)
            };
            var finger = Ui.Glyph(DashTiles.More.Glyph, 20, Ui.White);
            finger.HorizontalAlignment = HorizontalAlignment.Center;
            finger.VerticalAlignment = VerticalAlignment.Center;
            var knob = new Grid { Width = d, Height = d, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            knob.Children.Add(ringBg);
            knob.Children.Add(ring);
            knob.Children.Add(finger);
            var sc = new ScaleTransform(1, 1);
            knob.RenderTransformOrigin = new Point(0.5, 0.5);
            knob.RenderTransform = sc;
            g.Children.Add(knob);

            if (!Calm)
            {
                var fill = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = TimeSpan.FromSeconds(2.4) };
                fill.KeyFrames.Add(new DiscreteDoubleKeyFrame(len, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                fill.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.3)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                fill.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.0))));
                fill.KeyFrames.Add(new EasingDoubleKeyFrame(len, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.4)), new QuadraticEase()));
                ring.BeginAnimation(Shape.StrokeDashOffsetProperty, fill);

                var press = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = TimeSpan.FromSeconds(2.4) };
                press.KeyFrames.Add(new EasingDoubleKeyFrame(0.88, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.25)), new QuadraticEase()));
                press.KeyFrames.Add(new DiscreteDoubleKeyFrame(0.88, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.3))));
                press.KeyFrames.Add(new EasingDoubleKeyFrame(1.12, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.55)), new BackEase { Amplitude = 0.6 }));
                press.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.0)), new QuadraticEase()));
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, press);
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, press);
            }
            else ring.StrokeDashOffset = 0;

            var txt = Caption("Gedrückt halten", "Zeigt alle Funktionen auf einen Blick.");
            Grid.SetRow(txt, 1);
            g.Children.Add(txt);
            Rise(knob, 0, 14, true);
            Rise(txt, 140, 12);
            return g;
        }

        FrameworkElement Features()
        {
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var head = Ui.Text("Alles an einem Ort", 17, Ui.White);
            head.HorizontalAlignment = HorizontalAlignment.Center;
            g.Children.Add(head);
            Rise(head, 0, 10);

            var keys = new[] { "player", "messages", "timer", "focus", "github", "shelf", "weather", "cats" };
            var grid = new UniformGrid4();
            for (int i = 0; i < keys.Length; i++)
            {
                var t = DashTiles.Get(keys[i]);
                if (t == null) continue;
                var tile = Tile(t);
                grid.Add(tile);
                Pop(tile, 160 + 90 * i);
            }
            var panel = grid.Panel;
            panel.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(panel, 1);
            g.Children.Add(panel);
            return g;
        }

        FrameworkElement Done()
        {
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var check = new Grid { Width = 48, Height = 48, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            check.Children.Add(new Ellipse { Fill = Ui.Br(Ui.Green) });
            var mark = Ui.Glyph("\uE73E", 22, Ui.White);
            mark.HorizontalAlignment = HorizontalAlignment.Center;
            mark.VerticalAlignment = VerticalAlignment.Center;
            check.Children.Add(mark);
            g.Children.Add(check);
            Pop(check, 0, 0.5);

            var txt = Caption("Los geht’s", "Diese Einführung findest du in den Einstellungen unter Allgemein und im Halte-Menü.");
            var btn = new Border
            {
                Background = Ui.Br(Ui.Green), CornerRadius = new CornerRadius(14), Padding = new Thickness(22, 5, 22, 6),
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand, Child = Ui.Text("Fertig", 13, Ui.White)
            };
            btn.MouseLeftButtonDown += (s, e) => e.Handled = true;
            btn.MouseLeftButtonUp += (s, e) => { e.Handled = true; Close(); };
            btn.MouseEnter += (s, e) => btn.Opacity = 0.85;
            btn.MouseLeave += (s, e) => btn.Opacity = 1;
            txt.Children.Add(btn);
            Grid.SetRow(txt, 1);
            g.Children.Add(txt);
            Rise(txt, 220, 12);
            return g;
        }

        // ---------------------------------------------------------------- Bausteine

        static StackPanel Caption(string title, string sub)
        {
            var t = Ui.Text(title, 17, Ui.White);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            var s = Ui.Text(sub, 12.5, Ui.Dim, false);
            s.HorizontalAlignment = HorizontalAlignment.Center;
            s.TextAlignment = TextAlignment.Center;
            s.TextWrapping = TextWrapping.Wrap;
            s.MaxWidth = 330;
            return Ui.VStack(3, t, s);
        }

        static Border MiniIsland(double w, double h) => new Border
        {
            Width = w, Height = h,
            CornerRadius = new CornerRadius(22),
            Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x1E)),
            BorderBrush = Ui.Faint, BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            ClipToBounds = true
        };

        FrameworkElement Tile(DashTile t)
        {
            var c = t.Emoji ? Ui.Yellow : t.Tint;
            if (c.R + c.G + c.B < 150) c = Color.FromRgb(0x8E, 0x8E, 0x93);   // GitHub-Schwarz wäre auf Schwarz unsichtbar
            var icon = Ui.Glyph(t.Glyph, 18, t.Emoji ? null : Ui.Br(c), t.Emoji ? Ui.EmojiFont : null);
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.VerticalAlignment = VerticalAlignment.Center;
            var box = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(12), Background = Ui.Br(c, 46), Child = icon, HorizontalAlignment = HorizontalAlignment.Center };
            var label = Ui.Text(t.Short ?? t.Label, 11, Ui.Dim, false);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            return Ui.VStack(4, box, label);
        }

        /// <summary>Lichtring, der sich ausdehnt und verblasst (Endlosschleife).</summary>
        FrameworkElement Ripple(Color c, double delay, double period, double size = 70, bool center = true)
        {
            var e = new Ellipse
            {
                Width = size, Height = size, Stroke = Ui.Br(c), StrokeThickness = 2, Opacity = 0,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                RenderTransformOrigin = new Point(0.5, 0.5), IsHitTestVisible = false
            };
            var sc = new ScaleTransform(0.3, 0.3);
            e.RenderTransform = sc;
            if (Calm) return e;
            var begin = TimeSpan.FromSeconds(delay);
            var grow = new DoubleAnimation(0.3, center ? 3.4 : 2.0, TimeSpan.FromSeconds(period * 0.8))
            { BeginTime = begin, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var fade = new DoubleAnimationUsingKeyFrames { BeginTime = begin, RepeatBehavior = RepeatBehavior.Forever, Duration = TimeSpan.FromSeconds(period * 0.8) };
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(0.4, KeyTime.FromPercent(0.1)));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
            if (center)
            {
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
                e.BeginAnimation(UIElement.OpacityProperty, fade);
            }
            else
            {
                var g2 = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = TimeSpan.FromSeconds(period) };
                g2.KeyFrames.Add(new DiscreteDoubleKeyFrame(0.3, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                g2.KeyFrames.Add(new EasingDoubleKeyFrame(1.4, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.55)), new CubicEase()));
                var f2 = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = TimeSpan.FromSeconds(period) };
                f2.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                f2.KeyFrames.Add(new LinearDoubleKeyFrame(0.7, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.08))));
                f2.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.55))));
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, g2);
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, g2);
                e.BeginAnimation(UIElement.OpacityProperty, f2);
            }
            return e;
        }

        /// <summary>Schimmernder Verlauf über den Titel (Licht wandert von links nach rechts).</summary>
        Brush Shimmer()
        {
            var b = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5),
                MappingMode = BrushMappingMode.RelativeToBoundingBox,
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Ui.Yellow, 0), new GradientStop(Ui.Orange, 0.35),
                    new GradientStop(Colors.White, 0.5), new GradientStop(Ui.Pink, 0.65), new GradientStop(Ui.Purple, 1)
                },
                SpreadMethod = GradientSpreadMethod.Reflect
            };
            var tr = new TranslateTransform();
            b.RelativeTransform = tr;
            if (!Calm)
                tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-0.6, 0.6, TimeSpan.FromSeconds(2.6))
                { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
            return b;
        }

        /// <summary>Von unten hereinschweben und einblenden (optional mit leichtem Aufzoomen).</summary>
        void Rise(UIElement e, double delayMs, double dy, bool zoom = false)
        {
            if (Calm) return;
            var tg = new TransformGroup();
            var sc = new ScaleTransform(zoom ? 0.85 : 1, zoom ? 0.85 : 1);
            var tr = new TranslateTransform(0, dy);
            tg.Children.Add(sc); tg.Children.Add(tr);
            e.RenderTransformOrigin = new Point(0.5, 0.5);
            e.RenderTransform = tg;
            e.Opacity = 0;
            var begin = TimeSpan.FromMilliseconds(delayMs);
            var ease = new BackEase { Amplitude = 0.3, EasingMode = EasingMode.EaseOut };
            e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, Ms(420)) { BeginTime = begin });
            tr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(dy, 0, Ms(560)) { BeginTime = begin, EasingFunction = ease });
            if (zoom)
            {
                var z = new DoubleAnimation(0.85, 1, Ms(640)) { BeginTime = begin, EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 6, EasingMode = EasingMode.EaseOut } };
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, z);
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, z);
            }
        }

        /// <summary>Aufploppen mit Federung (Kacheln, Häkchen).</summary>
        void Pop(UIElement e, double delayMs, double from = 0.4)
        {
            if (Calm) return;
            var sc = new ScaleTransform(from, from);
            e.RenderTransformOrigin = new Point(0.5, 0.5);
            e.RenderTransform = sc;
            e.Opacity = 0;
            var begin = TimeSpan.FromMilliseconds(delayMs);
            var spring = new DoubleAnimation(from, 1, Ms(620)) { BeginTime = begin, EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 5, EasingMode = EasingMode.EaseOut } };
            sc.BeginAnimation(ScaleTransform.ScaleXProperty, spring);
            sc.BeginAnimation(ScaleTransform.ScaleYProperty, spring);
            e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, Ms(260)) { BeginTime = begin });
        }

        /// <summary>Hin und zurück in Schleife: halten, aufklappen, halten, zuklappen.</summary>
        static void Loop(UIElement e, DependencyProperty p, double a, double b, double startAt, double period, IEasingFunction ease)
        {
            var k = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = TimeSpan.FromSeconds(period) };
            k.KeyFrames.Add(new DiscreteDoubleKeyFrame(a, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            k.KeyFrames.Add(new DiscreteDoubleKeyFrame(a, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(startAt))));
            k.KeyFrames.Add(new EasingDoubleKeyFrame(b, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(startAt + 0.55)), ease));
            k.KeyFrames.Add(new DiscreteDoubleKeyFrame(b, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(period - 0.5))));
            k.KeyFrames.Add(new EasingDoubleKeyFrame(a, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(period - 0.1)), new QuadraticEase()));
            e.BeginAnimation(p, k);
        }

        /// <summary>Zwei Reihen à vier Kacheln.</summary>
        sealed class UniformGrid4
        {
            public readonly System.Windows.Controls.Primitives.UniformGrid Panel =
                new System.Windows.Controls.Primitives.UniformGrid { Columns = 4, Width = 330, HorizontalAlignment = HorizontalAlignment.Center };
            public void Add(UIElement e) { if (e is FrameworkElement f) f.Margin = new Thickness(0, 4, 0, 4); Panel.Children.Add(e); }
        }
    }
}
