using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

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

        public Wegtafel(Geometry g, bool closed)
        {
            Closed = closed;
            foreach (var f in Flat(g).Figures)
            {
                Add(f.StartPoint);
                foreach (var seg in f.Segments)
                {
                    if (seg is PolyLineSegment pl) foreach (var q in pl.Points) Add(q);
                    else if (seg is LineSegment l) Add(l.Point);
                }
                break;   // ein Rand hat nur eine Figur
            }
            if (closed && p.Count > 1) Add(p[0]);
            Length = s.Count > 1 ? Math.Max(1e-3, s[s.Count - 1]) : 1;
        }

        /// <summary>In Geraden zerlegt. WPF lässt dabei Figuren weg, die nicht gefüllt sind, darum gelten hier alle als gefüllt.</summary>
        public static PathGeometry Flat(Geometry g)
        {
            var c = PathGeometry.CreateFromGeometry(g);
            if (c.IsFrozen) c = c.Clone();
            foreach (var f in c.Figures) f.IsFilled = true;
            return c.GetFlattenedPathGeometry(0.08, ToleranceType.Absolute);
        }

        void Add(Point q)
        {
            if (p.Count == 0) { p.Add(q); s.Add(0); return; }
            double d = (q - p[p.Count - 1]).Length;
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
            var g = new StreamGeometry();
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
            g.Freeze();
            return g;
        }

        /// <summary>Abgerundetes Rechteck, Start oben in der Mitte, im Uhrzeigersinn; inset = so weit innen.</summary>
        public static Wegtafel Pill(double w, double h, double r, double inset)
        {
            r = Math.Max(0.1, Math.Min(r, Math.Min(w, h) / 2) - inset);
            double x = w - inset, y = h - inset;
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                var z = new Size(r, r);
                c.BeginFigure(new Point(w / 2, inset), false, true);
                void L(double a, double b) => c.LineTo(new Point(a, b), true, false);
                void A(double a, double b) => c.ArcTo(new Point(a, b), z, 0, false, SweepDirection.Clockwise, true, false);
                L(x - r, inset); A(x, inset + r); L(x, y - r); A(x - r, y); L(inset + r, y); A(inset, y - r); L(inset, inset + r); A(inset + r, inset);
            }
            return new Wegtafel(g, true);
        }
    }
}
