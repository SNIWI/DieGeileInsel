using System;
using System.Collections.Generic;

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
    /// <summary>
    /// Ein Rand als Linienzug mit Längenmaß: Wo ist man nach s Pixeln, und wie sieht das Stück von s0 bis s1 aus?
    /// Einmal zerlegt ist das schnell genug für jedes Bild (GetPointAtFractionLength wäre es nicht).
    /// </summary>
    public sealed class Wegtafel
    {
        readonly List<Point> p = new List<Point>();
        readonly List<double> s = new List<double>();
        public bool Closed { get; private set; }
        public double Length { get; private set; } = 1;
        public int Count => p.Count;

        public Wegtafel(IEnumerable<Point> points, bool closed)
        {
            Closed = closed;
            foreach (var q in points) Add(q);
            if (closed && p.Count > 1) Add(p[0]);
            Length = s.Count > 1 ? Math.Max(1e-3, s[s.Count - 1]) : 1;
        }

        /// <summary>Avalonia zerlegt keine Formen in Geraden, darum wird der Rand abgetastet.</summary>
        public Wegtafel(Geometry g, bool closed) : this(Sample(g), closed) { }

        static IEnumerable<Point> Sample(Geometry g)
        {
            double all = g?.ContourLength ?? 0;
            int n = Math.Max(2, Math.Min(900, (int)Math.Ceiling(all / 1.5)));
            for (int i = 0; i <= n && all > 0; i++) if (g.TryGetPointAtDistance(all * i / n, out var q)) yield return q;
        }

        void Add(Point q)
        {
            if (p.Count == 0) { p.Add(q); s.Add(0); return; }
            double dx = q.X - p[p.Count - 1].X, dy = q.Y - p[p.Count - 1].Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-3) return;
            p.Add(q); s.Add(s[s.Count - 1] + d);
        }

        double Wrap(double at) => Closed ? ((at % Length) + Length) % Length : Math.Max(0, Math.Min(Length, at));

        int Find(double at)
        {
            int a = 0, b = s.Count - 1;
            while (b - a > 1) { int m = (a + b) / 2; if (s[m] <= at) a = m; else b = m; }
            return a;
        }

        /// <summary>Punkt nach at Pixeln; Dx, Dy zeigen in Laufrichtung.</summary>
        public (double X, double Y, double Dx, double Dy) At(double at)
        {
            if (p.Count < 2) return (0, 0, 1, 0);
            at = Wrap(at);
            int i = Find(at);
            double l = s[i + 1] - s[i], k = at - s[i];
            double dx = (p[i + 1].X - p[i].X) / l, dy = (p[i + 1].Y - p[i].Y) / l;
            return (p[i].X + dx * k, p[i].Y + dy * k, dx, dy);
        }

        /// <summary>Das Stück von from bis to als offener Linienzug (höchstens eine Runde, auch über den Anfang hinweg).</summary>
        public Geometry Part(double from, double to)
        {
            var g = new WpfStream();
            double left = Math.Min(to - from, Length);
            if (p.Count < 2 || left < 0.05) return g;
            using (var c = g.Open())
            {
                double at = Wrap(from);
                int i = Find(at);
                var a = At(at);
                c.BeginFigure(new Point(a.X, a.Y), false, false);
                for (int n = 0; n <= p.Count + 1 && left > 1e-3; n++)
                {
                    double rest = s[i + 1] - at;
                    if (rest >= left) { double k = (at + left - s[i]) / (s[i + 1] - s[i]); c.LineTo(p[i] + (p[i + 1] - p[i]) * k, true, true); break; }
                    c.LineTo(p[i + 1], true, true);
                    left -= rest;
                    i++;
                    if (i >= p.Count - 1) { if (!Closed) break; i = 0; }
                    at = s[i];
                }
            }
            return g;
        }

        /// <summary>Abgerundetes Rechteck, Start oben in der Mitte, im Uhrzeigersinn; inset = so weit innen.</summary>
        public static Wegtafel Pill(double w, double h, double r, double inset)
        {
            r = Math.Max(0.1, Math.Min(r, Math.Min(w, h) / 2) - inset);
            double x = w - inset, y = h - inset;
            var q = new List<Point> { new Point(w / 2, inset) };
            int n = Math.Max(4, (int)Math.Ceiling(r / 2));
            void Corner(double cx, double cy, double from) { for (int i = 0; i <= n; i++) { double k = from + Math.PI / 2 * i / n; q.Add(new Point(cx + Math.Cos(k) * r, cy + Math.Sin(k) * r)); } }
            Corner(x - r, inset + r, -Math.PI / 2); Corner(x - r, y - r, 0); Corner(inset + r, y - r, Math.PI / 2); Corner(inset + r, inset + r, Math.PI);
            return new Wegtafel(q, true);
        }
    }
}
