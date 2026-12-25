using System;
using System.Collections.Generic;
using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
namespace DynamicIsland
{
    /// <summary>
    /// Baut einen Weg mit denselben Buchstaben wie SVG: groß = feste Stelle, klein = ab der letzten Stelle.
    /// Für alles, was sich in jedem Bild ändert. Feste Wege besser einmal mit Weg.Aus("M0,0 …") lesen.
    /// </summary>
    public sealed class Weg
    {
        struct Bef { public char A; public double X1, Y1, X2, Y2, X, Y; }
        readonly List<Bef> l = new List<Bef>();
        double x, y, sx, sy;

        void Neu(char a, double nx, double ny, double x1 = 0, double y1 = 0, double x2 = 0, double y2 = 0)
        {
            l.Add(new Bef { A = a, X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, X = nx, Y = ny });
            x = nx; y = ny;
        }
        public Weg M(double a, double b) { Neu('M', a, b); sx = a; sy = b; return this; }
        public Weg L(double a, double b) { Neu('L', a, b); return this; }
        public Weg H(double a) => L(a, y);
        public Weg V(double b) => L(x, b);
        public Weg C(double a, double b, double c, double d, double e, double f) { Neu('C', e, f, a, b, c, d); return this; }
        public Weg Q(double a, double b, double e, double f) { Neu('Q', e, f, a, b); return this; }
        /// <summary>Bogen mit gleichem Halbmesser in beide Richtungen.</summary>
        public Weg A(double r, bool gross, bool rechts, double e, double f) { Neu('A', e, f, r, r, gross ? 1 : 0, rechts ? 1 : 0); return this; }
        public Weg A(double rx, double ry, bool gross, bool rechts, double e, double f) { Neu('A', e, f, rx, ry, gross ? 1 : 0, rechts ? 1 : 0); return this; }
        public Weg Z() { l.Add(new Bef { A = 'Z' }); x = sx; y = sy; return this; }

        public Weg m(double a, double b) => M(x + a, y + b);
        public Weg l_(double a, double b) => L(x + a, y + b);
        public Weg h(double a) => L(x + a, y);
        public Weg v(double b) => L(x, y + b);
        public Weg c(double a, double b, double c, double d, double e, double f) => C(x + a, y + b, x + c, y + d, x + e, y + f);
        public Weg q(double a, double b, double e, double f) => Q(x + a, y + b, x + e, y + f);
        public Weg a(double r, bool gross, bool rechts, double e, double f) => A(r, gross, rechts, x + e, y + f);

        /// <summary>Viele Punkte als Linienzug anhängen; neu = mit M beginnen, sonst mit L.</summary>
        public Weg Zug(IEnumerable<Point> p, bool neu = true) { foreach (var q in p) { if (neu) { M(q.X, q.Y); neu = false; } else L(q.X, q.Y); } return this; }

        public Geometry Geo(bool gerade = false)
        {
            var g = new WpfStream { FillRule = gerade ? FillRule.EvenOdd : FillRule.NonZero };
            using (var k = g.Open())
            {
                for (int i = 0; i < l.Count; i++)
                {
                    var b = l[i];
                    switch (b.A)
                    {
                        case 'M':
                            int e = i + 1; while (e < l.Count && l[e].A != 'M' && l[e].A != 'Z') e++;
                            k.BeginFigure(new Point(b.X, b.Y), true, e < l.Count && l[e].A == 'Z'); break;
                        case 'L': k.LineTo(new Point(b.X, b.Y), true, false); break;
                        case 'C': k.BezierTo(new Point(b.X1, b.Y1), new Point(b.X2, b.Y2), new Point(b.X, b.Y), true, false); break;
                        case 'Q': k.QuadraticBezierTo(new Point(b.X1, b.Y1), new Point(b.X, b.Y), true, false); break;
                        case 'A': k.ArcTo(new Point(b.X, b.Y), new Size(Math.Max(0, b.X1), Math.Max(0, b.Y1)), 0, b.X2 > 0, b.Y2 > 0 ? SweepDirection.Clockwise : SweepDirection.CounterClockwise, true, false); break;
                    }
                }
            }
            return g;
        }
        public static implicit operator Geometry(Weg w) => w.Geo();

        static readonly Dictionary<string, Geometry> fertig = new Dictionary<string, Geometry>();
        /// <summary>SVG-Text lesen; gleiche Texte werden nur einmal gelesen. gerade = fill-rule evenodd.</summary>
        public static Geometry Aus(string d, bool gerade = false)
        {
            if (string.IsNullOrWhiteSpace(d)) return new StreamGeometry();
            string key = (gerade ? "0" : "1") + d;
            if (fertig.TryGetValue(key, out var g)) return g;
            g = Geometry.Parse((gerade ? "F0 " : "F1 ") + d.Trim());
            if (fertig.Count > 3000) fertig.Clear();
            return fertig[key] = g;
        }

        /// <summary>Zahl für SVG-Texte: zwei Stellen, immer mit Punkt.</summary>
        public static string Z2(double v) => Math.Round(v, 2).ToString(CultureInfo.InvariantCulture);

        /// <summary>Abgerundetes Rechteck, Start oben in der Mitte, im Uhrzeigersinn; i = so weit innen.</summary>
        public static Weg Rund(double w, double h, double r, double i = 0)
        {
            r = Math.Max(0, Math.Min(r, Math.Min(h / 2, w / 2)) - i); double x = w - i, y = h - i;
            return new Weg().M(w / 2, i).L(x - r, i).A(r, false, true, x, i + r).L(x, y - r).A(r, false, true, x - r, y).L(i + r, y).A(r, false, true, i, y - r).L(i, i + r).A(r, false, true, i + r, i).Z();
        }
    }
}
