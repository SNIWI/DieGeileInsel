using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static DynamicIsland.Zelda.R;

namespace DynamicIsland.Zelda
{
    /// <summary>Malt frei auf eine Ebene (Kn der Art „malen“): Flächen, Linien und Licht. Farben sind fest, dadurch bleibt jedes Bild billig.</summary>
    public sealed class Stift
    {
        public readonly DrawingContext Dc; double deck = 1;
        public Stift(DrawingContext dc) => Dc = dc;

        static readonly Dictionary<Color, SolidColorBrush> pinsel = new Dictionary<Color, SolidColorBrush>();
        public static SolidColorBrush P(Color c) { if (pinsel.TryGetValue(c, out var b)) return b; if (pinsel.Count > 3000) pinsel.Clear(); b = new SolidColorBrush(c); b.Freeze(); return pinsel[c] = b; }
        public static Color Klar(Color c, double a) { c.A = (byte)Math.Round(c.A * Klemm(a)); return c; }
        public static Color Misch(Color a, Color b, double t) { t = Klemm(t); byte M(byte x, byte y) => (byte)Math.Round(x + (y - x) * t); return Color.FromArgb(M(a.A, b.A), M(a.R, b.R), M(a.G, b.G), M(a.B, b.B)); }

        /// <summary>Alles in m mit dieser Deckkraft.</summary>
        public void Mit(double a, Action m) { double war = deck; deck *= Klemm(a); if (deck > .006) m(); deck = war; }
        public void Um(Transform t, Action m) { t.Freeze(); Dc.PushTransform(t); m(); Dc.Pop(); }
        public void Um(double x, double y, Action m) => Um(new TranslateTransform(x, y), m);
        public void In(Geometry g, Action m) { Dc.PushClip(g); m(); Dc.Pop(); }

        public void Fl(Geometry g, Color c, double a = 1) { a *= deck; if (a > .004) Dc.DrawGeometry(P(Klar(c, a)), null, g); }
        public void Fl(Geometry g, Brush b, double a = 1) { a *= deck; if (a <= .004) return; if (a < .999) { Dc.PushOpacity(a); Dc.DrawGeometry(b, null, g); Dc.Pop(); } else Dc.DrawGeometry(b, null, g); }
        public void Re(double x, double y, double b, double h, Color c, double a = 1) { a *= deck; if (a > .004 && b > 0 && h > 0) Dc.DrawRectangle(P(Klar(c, a)), null, new Rect(x, y, b, h)); }
        public void Re(double x, double y, double b, double h, Brush p, double a = 1) { a *= deck; if (a <= .004 || b <= 0 || h <= 0) return; if (a < .999) Dc.PushOpacity(a); Dc.DrawRectangle(p, null, new Rect(x, y, b, h)); if (a < .999) Dc.Pop(); }
        public void Li(Geometry g, Color c, double dick, double a = 1, bool rund = false) { a *= deck; if (a <= .004) return; Dc.DrawGeometry(null, Feder(Klar(c, a), dick, rund), g); }
        static Pen Feder(Color c, double dick, bool rund) { var p = new Pen(P(c), dick) { LineJoin = rund ? PenLineJoin.Round : PenLineJoin.Miter, MiterLimit = 4 }; if (rund) p.StartLineCap = p.EndLineCap = PenLineCap.Round; p.Freeze(); return p; }
        static readonly (double Breit, double Deck)[] Hof = { (1.5, .05), (.95, .09), (.5, .16), (.2, .22) };
        /// <summary>Leuchtende Linie: heller Kern mit weichem Hof.</summary>
        public void Leucht(Geometry g, Color c, double dick = 1.2, double a = 1, double hof = 6)
        {
            a *= Klemm(a) > 0 ? 1 : 0; if (a * deck <= .006) return; a = Klemm(a);
            if (hof > .3) foreach (var (br, d) in Hof) Dc.DrawGeometry(null, Feder(Klar(c, a * deck * d), dick + br * hof, true), g);
            Dc.DrawGeometry(null, Feder(Klar(c, a * deck), dick, false), g);
        }
        /// <summary>Gefüllte Form mit Hof.</summary>
        public void Glut(Geometry g, Color kern, Color c, double hof, double a = 1)
        {
            a = Klemm(a); if (a * deck <= .006) return; foreach (var (br, d) in Hof) Dc.DrawGeometry(null, Feder(Klar(c, a * deck * d * 1.3), br * hof, true), g); Dc.DrawGeometry(P(Klar(kern, a * deck)), null, g);
        }
        public void Kugel(double x, double y, double r, Color kern, Color c, double hof, double a = 1) => Glut(new EllipseGeometry(new Point(x, y), r, r), kern, c, hof, a);
        /// <summary>Raute, wie die kleinen Lichter auf der Schwelle.</summary>
        public static Geometry Raute(double x, double y, double r) => Zug(true, (x, y - r * 1.414), (x + r * 1.414, y), (x, y + r * 1.414), (x - r * 1.414, y));

        public static Geometry Zug(bool zu, params (double X, double Y)[] p) => Zug(p.Select(q => new Point(q.X, q.Y)).ToList(), zu);
        public static Geometry Zug(IList<Point> p, bool zu = false)
        {
            if (p.Count < 2) return Geometry.Empty; var g = new StreamGeometry(); using (var k = g.Open()) { k.BeginFigure(p[0], zu, zu); k.PolyLineTo(p.Skip(1).ToList(), true, true); } g.Freeze(); return g;
        }
        /// <summary>Viele einzelne Strecken in einer Form.</summary>
        public static Geometry Strecken(IEnumerable<(double X0, double Y0, double X1, double Y1)> l) { var g = new StreamGeometry(); using (var k = g.Open()) foreach (var q in l) { k.BeginFigure(new Point(q.X0, q.Y0), false, false); k.LineTo(new Point(q.X1, q.Y1), true, false); } g.Freeze(); return g; }
        public static Geometry Strich(double x0, double y0, double x1, double y1) => Strecken(new[] { (x0, y0, x1, y1) });

        static GradientStopCollection Halte((double, Color)[] h) => new GradientStopCollection(h.Select(q => new GradientStop(q.Item2, q.Item1)));
        public static Brush Verlauf(double x0, double y0, double x1, double y1, params (double, Color)[] h) { var b = new LinearGradientBrush(Halte(h), new Point(x0, y0), new Point(x1, y1)) { MappingMode = BrushMappingMode.Absolute }; b.Freeze(); return b; }
        public static Brush Schein(double x, double y, double rx, double ry, params (double, Color)[] h) { var b = new RadialGradientBrush(Halte(h)) { MappingMode = BrushMappingMode.Absolute, Center = new Point(x, y), GradientOrigin = new Point(x, y), RadiusX = rx, RadiusY = ry }; b.Freeze(); return b; }

        // ---------- Steinkorn ----------
        static readonly Dictionary<(bool, double), Brush> korn = new Dictionary<(bool, double), Brush>(); static BitmapSource[] kachel;
        /// <summary>Weiches Rauschen in fünf Größen, einmal berechnet. hell: für grauen Stein; sonst für schwarzen, wo helle Körner kaum zu sehen sind.</summary>
        static BitmapSource Kachel(bool hell)
        {
            if (kachel == null)
            {
                const int n = 256; var z = Zufall(77); var lagen = new[] { 8, 16, 32, 64, 128 }.Select(k => (K: k, W: Enumerable.Range(0, k * k).Select(_ => z()).ToArray())).ToArray(); double[] stark = { .9, .7, .6, .5, .5 }; var a = new byte[n * n * 4]; var b = new byte[n * n * 4];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                    {
                        double s = 0, m = 0;
                        for (int i = 0; i < 5; i++) { var (k, w) = lagen[i]; double f = x / (double)n * k, h = y / (double)n * k; int c = (int)f, d = (int)h; double u = Weich(f - c), v = Weich(h - d); double Q(int p, int o) => w[o % k * k + p % k]; s += stark[i] * R.Misch(R.Misch(Q(c, d), Q(c + 1, d), u), R.Misch(Q(c, d + 1), Q(c + 1, d + 1), u), v); m += stark[i]; }
                        s = Klemm((s / m - .5) * 2.1 + .5); int o0 = (y * n + x) * 4; byte alpha = (byte)Math.Round(Math.Abs(s - .5) * 510); bool weiss = s > .5; for (int j = 0; j < 3; j++) { a[o0 + j] = weiss ? alpha : (byte)0; b[o0 + j] = weiss ? (byte)(alpha * .14) : (byte)0; } a[o0 + 3] = alpha; b[o0 + 3] = weiss ? (byte)(alpha * .14) : alpha;
                    }
                BitmapSource Bild(byte[] q) { var e = BitmapSource.Create(n, n, 96, 96, PixelFormats.Pbgra32, null, q, n * 4); e.Freeze(); return e; }
                kachel = new[] { Bild(a), Bild(b) };
            }
            return kachel[hell ? 0 : 1];
        }
        public static Brush KornPinsel(bool hell, double mass)
        {
            if (korn.TryGetValue((hell, mass), out var b)) return b; var i = new ImageBrush(Kachel(hell)) { TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 256 * mass, 256 * mass), Stretch = Stretch.Fill }; i.Freeze(); return korn[(hell, mass)] = i;
        }
        public void Korn(Rect r, bool hell, double stark, double mass) => Re(r.X, r.Y, r.Width, r.Height, KornPinsel(hell, mass), stark);
    }
}
