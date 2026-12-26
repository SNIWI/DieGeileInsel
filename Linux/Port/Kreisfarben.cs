using System;
using System.Collections.Generic;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
namespace DynamicIsland
{
    /// <summary>Fertig aufgelöstes Aussehen eines Kreises: ein Zelda-Layout oder eigene Farben auf Schwarz. Gleicher Schlüssel = nichts neu zu zeichnen.</summary>
    public sealed class RingWear
    {
        public static readonly RingWear Plain = new RingWear("");
        public readonly string Key;
        /// <summary>Grund in voller Farbe (kleiner Kreis) und als dunkler Ton (aufgegangen); null = schwarz.</summary>
        public IBrush Ground, Shade;
        public IBrush Rim;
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

        static IBrush Fill(Color[] cols, double angle)
        {
            if (cols.Length > 1) return Schemes.Gradient(cols, 0, 255, angle);
            var b = new SolidColorBrush(cols[0]);
            return b;
        }
    }

    /// <summary>Farbiger Grund: unter dem Symbol die volle Farbe, im aufgegangenen Kreis ihr dunkler Ton. In der Notch läuft er oben in Schwarz aus.</summary>
    public sealed class RingGround : WpfCanvas
    {
        const double Disc = 36;
        static readonly StyledProperty<double> OnProperty = AvaloniaProperty.Register<RingGround, double>("On", 1.0);
        static readonly StyledProperty<double> FullProperty = AvaloniaProperty.Register<RingGround, double>("Full", 1.0);
        static RingGround() { AffectsRender<RingGround>(OnProperty, FullProperty); }
        readonly IBrush full, shade;
        readonly Func<CornerRadius> corners;
        static readonly IBrush top = Top();
        static IBrush Top()
        {
            var b = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Absolute), EndPoint = new RelativePoint(0, 16, RelativeUnit.Absolute), GradientStops = { new GradientStop(Colors.Black, 0), new GradientStop(Color.FromArgb(0, 0, 0, 0), 1) } };
            return b;
        }

        public RingGround(IBrush full, IBrush shade, Func<CornerRadius> corners) { this.full = full; this.shade = shade; this.corners = corners; IsHitTestVisible = false; }

        /// <param name="on">Überhaupt farbig (Warnungen stehen auf Schwarz).</param>
        /// <param name="disc">Volle Farbe unter dem Symbol (bei Hinweisen nur der dunkle Ton).</param>
        public void To(bool on, bool disc, bool smooth)
        {
            void Go(StyledProperty<double> p, double to)
            {
                if (smooth && !Ui.ReduceMotion) this.BeginAnimation(p, new DoubleAnimation(to, TimeSpan.FromMilliseconds(RingDress.FadeMs)));
                else { this.BeginAnimation(p, null); SetValue(p, to); }
            }
            Go(OnProperty, on ? 1 : 0);
            Go(FullProperty, disc ? 1 : 0);
        }

        protected override void OnRender(WpfDrawing dc)
        {
            double w = Bounds.Width, h = Bounds.Height, on = GetValue(OnProperty), part = GetValue(FullProperty);
            if (w < 2 || h < 2 || on < 0.01) return;
            var c = corners();
            var r = new CornerRadius(c.TopLeft * 2, c.TopRight * 2, c.BottomRight * 2, c.BottomLeft * 2);
            dc.PushTransform(RoundShape.Half);
            dc.PushOpacity(on);
            var shape = RoundShape.Outline(w * 2, h * 2, r, 0);
            dc.DrawGeometry(shade, null, shape);
            if (part > 0.01)
            {
                dc.PushOpacity(part);
                double foot = Math.Min(r.BottomLeft, Disc), head = r.TopLeft > 0 ? foot : 0;
                dc.DrawGeometry(full, null, w <= Disc + 0.5 ? shape : RoundShape.Outline(Disc * 2, Math.Min(h, Disc) * 2, new CornerRadius(head, head, foot, foot), 0));
                dc.Pop();
            }
            if (RingDress.Notch) dc.DrawGeometry(top, null, shape);
            dc.Pop(); dc.Pop();
        }
    }

    /// <summary>Farbiger Rand, einfarbig oder als Verlauf; in der Notch oben offen.</summary>
    public sealed class RingRim : WpfCanvas
    {
        readonly Pen pen;
        readonly Func<CornerRadius> corners;
        public RingRim(IBrush brush, Func<CornerRadius> corners) { this.corners = corners; pen = new Pen(brush, 3.6); IsHitTestVisible = false; }

        protected override void OnRender(WpfDrawing dc)
        {
            double w = Bounds.Width * 2, h = Bounds.Height * 2;
            if (w < 4 || h < 4) return;
            var c = corners();
            dc.PushTransform(RoundShape.Half);
            dc.DrawGeometry(null, pen, RoundShape.Outline(w, h, new CornerRadius(c.TopLeft * 2, c.TopRight * 2, c.BottomRight * 2, c.BottomLeft * 2), 1.8, RingDress.Notch));
            dc.Pop();
        }
    }

    /// <summary>
    /// Kleid eines Kreises rund um seinen Inhalt: Grund und Rand in eigenen Farben, dazu die Farbe des Symbols.
    /// Das Symbol wird nicht umgebaut: Eine Farbfläche in seiner Form liegt darüber, das Original ist an der Stelle ausgeblendet. So läuft jede
    /// Bewegung im Kreis weiter, und beim Aufgehen bleibt der Text daneben, wie er ist.
    /// </summary>
    public sealed class RingDress
    {
        /// <summary>Die Island klebt als Notch am Bildschirmrand: Oben geht jede Fläche in Schwarz über.</summary>
        public static bool Notch;
        public const double FadeMs = 220;
        const double Small = 36, Beside = 34;   // so breit ist das Symbol: allein und neben dem Text

        readonly Grid frame, hold, content;
        readonly Func<CornerRadius> corners;
        readonly Rectangle cover;
        readonly List<Control> worn = new List<Control>();
        RingGround ground;
        bool tinted;
        int run;

        public RingWear Wear { get; private set; } = RingWear.Plain;

        /// <summary>content liegt schon in einem Grid und bekommt dort einen Rahmen, in dem sich das Symbol ausblenden lässt.</summary>
        public RingDress(Grid content, Func<CornerRadius> corners)
        {
            this.content = content; this.corners = corners;
            frame = (Grid)content.Parent;
            int at = frame.Children.IndexOf(content);
            frame.Children.RemoveAt(at);
            hold = new Grid { Children = { content } };
            cover = new Rectangle
            {
                Width = Small, Height = Small, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false, IsVisible = false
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
            ground = null;
            void Add(Control el, bool over) { int at = frame.Children.IndexOf(hold); frame.Children.Insert(over ? at + 2 : at, el); worn.Add(el); }
            if (to.Ground != null) Add(ground = new RingGround(to.Ground, to.Shade, corners), false);
            if (to.Rim != null) Add(new RingRim(to.Rim, corners), true);
            return true;
        }

        /// <summary>Farben an das anpassen, was gerade im Kreis steht.</summary>
        /// <param name="plain">Hinweis oder „fertig“: Dort gehört die Farbe zum Ereignis.</param>
        /// <param name="warn">Warnung: Symbol in seiner Farbe auf Schwarz.</param>
        /// <param name="layer">Inhalt, dessen Symbol gefärbt wird.</param>
        public void Paint(bool plain, bool warn, bool wide, Control layer, bool smooth)
        {
            ground?.To(!warn, !warn && !plain, smooth);
            Tint(plain || warn || HasPicture(layer) ? null : Wear.Symbol, wide ? Beside : Small, smooth && !Ui.ReduceMotion);
        }

        void Tint(Color? color, double wide, bool smooth)
        {
            int mine = ++run;
            if (color is { } c)
            {
                Geometry spot = new RectangleGeometry(new Rect(0, 0, wide, Small));
                cover.Fill = new SolidColorBrush(c);
                cover.OpacityMask ??= new VisualBrush(content)
                {
                    Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, TileMode = TileMode.None,
                    SourceRect = new RelativeRect(0, 0, Small, Small, RelativeUnit.Absolute), DestinationRect = new RelativeRect(0, 0, Small, Small, RelativeUnit.Absolute)
                };
                cover.Clip = spot;
                cover.IsVisible = true;
                void Hide() => hold.Clip = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(-60, -60, 1200, 400)), spot);
                if (tinted || !smooth) { cover.BeginAnimation(Control.OpacityProperty, null); cover.Opacity = 1; Hide(); }
                else Fade(0, 1, () => { if (mine == run) Hide(); });
                tinted = true;
                return;
            }
            hold.Clip = null;
            if (!tinted) return;
            tinted = false;
            if (!smooth) { cover.BeginAnimation(Control.OpacityProperty, null); cover.IsVisible = false; return; }
            Fade(cover.Opacity, 0, () => { if (mine == run) cover.IsVisible = false; });
        }

        void Fade(double from, double to, Action done)
        {
            var a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(FadeMs));
            a.Completed += (s, e) => done();
            cover.BeginAnimation(Control.OpacityProperty, a);
        }

        /// <summary>Ein Bild (Cover, Logo einer App) wird nie eingefärbt.</summary>
        public bool HasPicture(Control layer) => Wear.Symbol != null && (Find<Image>(layer) != null || Any(layer, el => el is Shape { Fill: ImageBrush } || el is Border { Background: ImageBrush }));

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
