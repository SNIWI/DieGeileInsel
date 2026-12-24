using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace DynamicIsland
{
    /// <summary>Fertig aufgelöstes Aussehen eines Kreises: ein Spiel-Stil oder eigene Farben auf Schwarz. Gleicher Schlüssel = nichts neu zu zeichnen.</summary>
    public sealed class RingWear
    {
        public static readonly RingWear Plain = new RingWear("");
        public readonly string Key;
        public GameLook Game;
        /// <summary>Grund in voller Farbe (kleiner Kreis) und als dunkler Ton (aufgegangen); null = schwarz.</summary>
        public Brush Ground, Shade;
        public Brush Rim;
        /// <summary>Farbe des Symbols; null = jedes Symbol behält seine.</summary>
        public Color? Symbol;
        public RingWear(string key) { Key = key; }

        /// <summary>Eigene Farben: Grund und Rand als Farbe oder Verlauf, Symbol als Farbe. Leere Listen und null = nichts ausgesucht.</summary>
        public static RingWear Of(string key, Color[] ground, Color[] rim, Color? symbol)
        {
            var w = new RingWear(key) { Symbol = symbol };
            if (rim != null && rim.Length > 0) w.Rim = Fill(rim, 45);
            if (ground == null || ground.Length == 0) return w;
            var rgb = ground.Select(c => new RingStyles.Rgb(c.R, c.G, c.B)).ToList();
            Color C(RingStyles.Rgb c) => Color.FromRgb(c.R, c.G, c.B);
            w.Ground = Fill(ground, 45);
            w.Shade = Fill(rgb.Select(c => C(RingStyles.Shade(c))).ToArray(), 0);
            w.Symbol ??= C(RingStyles.OnGround(rgb));
            return w;
        }

        static Brush Fill(Color[] cols, double angle)
        {
            if (cols.Length > 1) { var g = Schemes.Gradient(cols, 0, 255, angle); if (g.CanFreeze) g.Freeze(); return g; }
            var b = new SolidColorBrush(cols[0]);
            b.Freeze();
            return b;
        }
    }

    /// <summary>Farbiger Grund: unter dem Symbol die volle Farbe, im aufgegangenen Kreis ihr dunkler Ton. In der Notch läuft er oben in Schwarz aus.</summary>
    public sealed class RingGround : FrameworkElement
    {
        const double Disc = 36;
        static readonly DependencyProperty OnProperty = DependencyProperty.Register("On", typeof(double), typeof(RingGround), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));
        static readonly DependencyProperty FullProperty = DependencyProperty.Register("Full", typeof(double), typeof(RingGround), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));
        readonly Brush full, shade;
        readonly Func<CornerRadius> corners;
        static readonly Brush top = Top();
        static Brush Top()
        {
            var b = new LinearGradientBrush(Colors.Black, Color.FromArgb(0, 0, 0, 0), new Point(0, 0), new Point(0, 16)) { MappingMode = BrushMappingMode.Absolute };
            b.Freeze();
            return b;
        }

        public RingGround(Brush full, Brush shade, Func<CornerRadius> corners) { this.full = full; this.shade = shade; this.corners = corners; IsHitTestVisible = false; }

        /// <param name="on">Überhaupt farbig (Warnungen stehen auf Schwarz).</param>
        /// <param name="disc">Volle Farbe unter dem Symbol (bei Hinweisen nur der dunkle Ton).</param>
        public void To(bool on, bool disc, bool smooth)
        {
            void Go(DependencyProperty p, double to)
            {
                if (smooth && !Ui.ReduceMotion) BeginAnimation(p, new DoubleAnimation(to, TimeSpan.FromMilliseconds(RingDress.FadeMs)));
                else { BeginAnimation(p, null); SetValue(p, to); }
            }
            Go(OnProperty, on ? 1 : 0);
            Go(FullProperty, disc ? 1 : 0);
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight, on = (double)GetValue(OnProperty), part = (double)GetValue(FullProperty);
            if (w < 2 || h < 2 || on < 0.01) return;
            var c = corners();
            var r = new CornerRadius(c.TopLeft * 2, c.TopRight * 2, c.BottomRight * 2, c.BottomLeft * 2);
            dc.PushTransform(GameBack.half);
            dc.PushOpacity(on);
            var shape = GameArt.Outline(w * 2, h * 2, r, 0);
            dc.DrawGeometry(shade, null, shape);
            if (part > 0.01)
            {
                dc.PushOpacity(part);
                double foot = Math.Min(r.BottomLeft, Disc), head = r.TopLeft > 0 ? foot : 0;
                dc.DrawGeometry(full, null, w <= Disc + 0.5 ? shape : GameArt.Outline(Disc * 2, Math.Min(h, Disc) * 2, new CornerRadius(head, head, foot, foot), 0));
                dc.Pop();
            }
            if (GameLook.Notch) dc.DrawGeometry(top, null, shape);
            dc.Pop(); dc.Pop();
        }
    }

    /// <summary>Farbiger Rand, einfarbig oder als Verlauf; in der Notch oben offen.</summary>
    public sealed class RingRim : FrameworkElement
    {
        readonly Pen pen;
        readonly Func<CornerRadius> corners;
        public RingRim(Brush brush, Func<CornerRadius> corners) { this.corners = corners; pen = new Pen(brush, 3.6); pen.Freeze(); IsHitTestVisible = false; }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth * 2, h = ActualHeight * 2;
            if (w < 4 || h < 4) return;
            var c = corners();
            dc.PushTransform(GameBack.half);
            dc.DrawGeometry(null, pen, GameArt.Outline(w, h, new CornerRadius(c.TopLeft * 2, c.TopRight * 2, c.BottomRight * 2, c.BottomLeft * 2), 1.8, GameLook.Notch));
            dc.Pop();
        }
    }

    /// <summary>
    /// Kleid eines Kreises rund um seinen Inhalt: Hintergrund und Rand im Spiel-Stil oder in eigenen Farben, dazu die Farbe des Symbols.
    /// Das Symbol wird nicht umgebaut: Eine Farbfläche in seiner Form liegt darüber, das Original ist an der Stelle ausgeblendet. So läuft jede
    /// Bewegung im Kreis weiter, und beim Aufgehen bleibt der Text daneben, wie er ist.
    /// </summary>
    public sealed class RingDress
    {
        public const double FadeMs = 220;
        const double Small = 36, Beside = 34;   // so breit ist das Symbol: allein und neben dem Text

        readonly Grid frame, hold, content;
        readonly Func<CornerRadius> corners;
        readonly GamePulse pulse;
        readonly Rectangle cover;
        readonly List<FrameworkElement> worn = new List<FrameworkElement>();
        RingGround ground;
        bool tinted;
        int run;

        public RingWear Wear { get; private set; } = RingWear.Plain;
        public GameBack Back { get; private set; }
        public GameEdge Edge { get; private set; }

        /// <summary>content liegt schon in einem Grid und bekommt dort einen Rahmen, in dem sich das Symbol ausblenden lässt.</summary>
        public RingDress(Grid content, GamePulse pulse, Func<CornerRadius> corners)
        {
            this.content = content; this.pulse = pulse; this.corners = corners;
            frame = (Grid)content.Parent;
            int at = frame.Children.IndexOf(content);
            frame.Children.RemoveAt(at);
            hold = new Grid { Children = { content } };
            cover = new Rectangle
            {
                Width = Small, Height = Small, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false, Visibility = Visibility.Collapsed
            };
            frame.Children.Insert(at, hold);
            frame.Children.Insert(at + 1, cover);
        }

        /// <summary>Aussehen wechseln. false = es ist schon das richtige.</summary>
        public bool Change(RingWear to)
        {
            if (to.Key == Wear.Key) return false;
            Wear = to;
            foreach (var el in worn) frame.Children.Remove(el);
            worn.Clear();
            Back = null; Edge = null; ground = null;
            System.Windows.Documents.TextElement.SetFontStyle(content, to.Game?.Slant ?? FontStyles.Normal);
            void Add(FrameworkElement el, bool over) { int at = frame.Children.IndexOf(hold); frame.Children.Insert(over ? at + 2 : at, el); worn.Add(el); }
            if (to.Game != null)
            {
                Add(Back = new GameBack(pulse, corners) { Worn = to.Game }, false);
                Add(Edge = new GameEdge(pulse, corners, true) { Worn = to.Game }, true);
            }
            if (to.Ground != null) Add(ground = new RingGround(to.Ground, to.Shade, corners), false);
            if (to.Rim != null) Add(new RingRim(to.Rim, corners), true);
            return true;
        }

        /// <summary>Farben an das anpassen, was gerade im Kreis steht.</summary>
        /// <param name="plain">Hinweis oder „fertig“: Dort gehört die Farbe zum Ereignis.</param>
        /// <param name="warn">Warnung: Symbol in seiner Farbe auf Schwarz.</param>
        /// <param name="layer">Inhalt, dessen Symbol gefärbt wird.</param>
        public void Paint(bool plain, bool warn, bool wide, FrameworkElement layer, bool smooth)
        {
            ground?.To(!warn, !warn && !plain, smooth);
            Tint(plain || warn || HasPicture(layer) ? null : Wear.Symbol, Wear.Game == null ? null : Find<GameGauge>(layer), wide ? Beside : Small, smooth && !Ui.ReduceMotion);
        }

        void Tint(Color? color, GameGauge gauge, double wide, bool smooth)
        {
            int mine = ++run;
            if (color is { } c)
            {
                // Im Spiel-Stil bleibt der Fortschrittsring, wie er ist; gefärbt wird, was in ihm steht
                Geometry spot = gauge != null ? new EllipseGeometry(new Point(Small / 2, Small / 2), gauge.Inside, gauge.Inside) : new RectangleGeometry(new Rect(0, 0, wide, Small));
                cover.Fill = new SolidColorBrush(c);
                cover.OpacityMask ??= new VisualBrush(content)
                {
                    Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, TileMode = TileMode.None,
                    ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, Small, Small), ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, Small, Small)
                };
                cover.Clip = spot;
                cover.Visibility = Visibility.Visible;
                void Hide() => hold.Clip = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(-60, -60, 1200, 400)), spot);
                if (tinted || !smooth) { cover.BeginAnimation(UIElement.OpacityProperty, null); cover.Opacity = 1; Hide(); }
                else Fade(0, 1, () => { if (mine == run) Hide(); });
                tinted = true;
                return;
            }
            hold.Clip = null;
            if (!tinted) return;
            tinted = false;
            if (!smooth) { cover.BeginAnimation(UIElement.OpacityProperty, null); cover.Visibility = Visibility.Collapsed; return; }
            Fade(cover.Opacity, 0, () => { if (mine == run) cover.Visibility = Visibility.Collapsed; });
        }

        void Fade(double from, double to, Action done)
        {
            var a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(FadeMs));
            a.Completed += (s, e) => done();
            cover.BeginAnimation(UIElement.OpacityProperty, a);
        }

        /// <summary>Ein Bild (Cover, Logo einer App) wird nie eingefärbt.</summary>
        public bool HasPicture(FrameworkElement layer) => Wear.Symbol != null && (Find<Image>(layer) != null || Any(layer, el => el is Shape { Fill: ImageBrush } || el is Border { Background: ImageBrush }));

        static T Find<T>(DependencyObject at) where T : class { T hit = null; Any(at, el => { hit ??= el as T; return hit != null; }); return hit; }

        static bool Any(DependencyObject at, Func<DependencyObject, bool> test)
        {
            if (at == null) return false;
            if (test(at)) return true;
            if (!(at is Visual)) return false;
            for (int i = 0, n = VisualTreeHelper.GetChildrenCount(at); i < n; i++) if (Any(VisualTreeHelper.GetChild(at, i), test)) return true;
            return false;
        }
    }
}
