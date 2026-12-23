using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Farbe eines Strichs: „#RRGGBB“, „#RRGGBBAA“ (Deckkraft hinten, wie in den Vorschau-Seiten) oder eine fertige Farbe.</summary>
    public readonly struct Ink
    {
        public readonly Color C;
        Ink(Color c) { C = c; }
        static readonly Dictionary<string, Color> known = new Dictionary<string, Color>();
        /// <summary>Solange ein Stil in einer Welt mit anderen Farben zeichnet: alte Farbe → neue (GameLook.Tinted).</summary>
        internal static Dictionary<string, string> Tint;

        public static implicit operator Ink(Color c) => new Ink(c);
        public static implicit operator Ink(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return new Ink(Colors.Transparent);
            if (Tint != null && hex.Length >= 7 && Tint.TryGetValue(hex.Length == 7 ? hex : hex.Substring(0, 7), out var other)) hex = other + hex.Substring(7);
            if (!known.TryGetValue(hex, out var c))
            {
                byte B(int i) => Convert.ToByte(hex.Substring(i, 2), 16);
                if (hex.Length == 4) return "#" + hex[1] + hex[1] + hex[2] + hex[2] + hex[3] + hex[3];
                known[hex] = c = Color.FromArgb(hex.Length > 7 ? B(7) : (byte)255, B(1), B(3), B(5));
            }
            return new Ink(c);
        }

        /// <summary>Mit Deckkraft als zwei Hex-Ziffern, wie hinten an „#RRGGBBAA“.</summary>
        /// <summary>„#RRGGBBAA“, so wie Farben hier geschrieben werden (Color.ToString stellt die Deckkraft nach vorn).</summary>
        public string Hex => $"#{C.R:X2}{C.G:X2}{C.B:X2}{C.A:X2}";
        public Ink With(string alpha) => new Ink(Color.FromArgb(Convert.ToByte(alpha, 16), C.R, C.G, C.B));
        public Ink Fade(double a) => new Ink(Color.FromArgb((byte)Math.Round(C.A * Math.Max(0, Math.Min(1, a))), C.R, C.G, C.B));
    }

    /// <summary>Womit gefüllt oder gezogen wird: eine Farbe oder ein Verlauf.</summary>
    public readonly struct Paint
    {
        public readonly Ink Ink;
        public readonly Brush Brush;
        Paint(Ink i, Brush b) { Ink = i; Brush = b; }
        public static implicit operator Paint(string hex) => new Paint(hex, null);
        public static implicit operator Paint(Ink i) => new Paint(i, null);
        public static implicit operator Paint(Color c) => new Paint(c, null);
        public static implicit operator Paint(Brush b) => new Paint(default, b);
    }

    /// <summary>Punkt auf dem Umriss mit der Richtung nach außen; U läuft von 0 bis 1.</summary>
    public struct RimPoint { public double X, Y, Nx, Ny, U; }

    /// <summary>
    /// Zeichenfläche für die Spiel-Stile: Pfad anfangen, Punkte setzen, füllen oder nachziehen. Verschieben, Drehen, Ausschneiden und
    /// Deckkraft gelten bis zum passenden Restore. Glow legt breitere, durchscheinende Striche unter die Form (kein Weichzeichner, der kostet Leistung).
    /// </summary>
    public sealed class Pinsel
    {
        public const double Tau = Math.PI * 2;
        readonly DrawingContext dc;
        readonly List<(char Op, Point A, Point B, Point C)> path = new List<(char, Point, Point, Point)>();
        readonly Stack<(double Alpha, Ink Halo, double Blur, int Pushed, Paint Fill, Paint Line, double Thick)> kept = new Stack<(double, Ink, double, int, Paint, Paint, double)>();
        Geometry built;
        bool started;
        int pushed;
        Ink halo; double blur;

        public double Alpha = 1;
        public PenLineCap Cap = PenLineCap.Round;
        public PenLineJoin Join = PenLineJoin.Round;

        /// <summary>Dark Mode und die beiden Farben, für Zeichnungen, die auf einem Pinsel für beide Fälle gelten (Effekte/Welten/).</summary>
        public bool Dark;
        public Ink A1, B1;
        /// <summary>Farben und Strichstärke für Fill() und Line() ohne Angabe.</summary>
        public Paint FillWith, LineWith;
        public double Thick = 1;

        public Pinsel(DrawingContext dc) { this.dc = dc; }
        public DrawingContext Dc => dc;

        // ---------------- Pfad ----------------
        void Add(char op, Point a, Point b = default, Point c = default) { path.Add((op, a, b, c)); built = null; }
        public Pinsel Begin() { path.Clear(); built = null; started = false; return this; }
        public Pinsel M(double x, double y) { Add('M', new Point(x, y)); started = true; return this; }
        public Pinsel L(double x, double y) { if (!started) return M(x, y); Add('L', new Point(x, y)); return this; }
        public Pinsel Q(double a, double b, double x, double y) { Add('Q', new Point(a, b), new Point(x, y)); return this; }
        public Pinsel B(double a, double b, double c, double d, double x, double y) { Add('B', new Point(a, b), new Point(c, d), new Point(x, y)); return this; }
        public Pinsel Z() { Add('Z', default); started = false; return this; }

        /// <summary>Kreisbogen von a0 bis a1 (Bogenmaß), hängt sich an den letzten Punkt.</summary>
        public Pinsel Arc(double cx, double cy, double r, double a0 = 0, double a1 = Tau)
        {
            r = Math.Max(0.01, r);
            if (Math.Abs(a1 - a0) >= Tau - 0.001) return Oval(cx, cy, r, r);
            L(cx + Math.Cos(a0) * r, cy + Math.Sin(a0) * r);
            int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(a1 - a0) / 1.6));
            for (int i = 1; i <= n; i++)
            {
                double a = a0 + (a1 - a0) * i / n;
                Add(a1 > a0 ? 'A' : 'a', new Point(cx + Math.Cos(a) * r, cy + Math.Sin(a) * r), new Point(r, r));
            }
            return this;
        }

        public Pinsel Oval(double cx, double cy, double rx, double ry)
        {
            rx = Math.Max(0.01, rx); ry = Math.Max(0.01, ry);
            M(cx - rx, cy);
            Add('A', new Point(cx + rx, cy), new Point(rx, ry));
            Add('A', new Point(cx - rx, cy), new Point(rx, ry));
            return Z();
        }

        /// <summary>Bogen einer gedrehten Ellipse, hängt sich an den letzten Punkt; ganz herum ist er geschlossen.</summary>
        public Pinsel Oval(double cx, double cy, double rx, double ry, double turn, double a0, double a1)
        {
            bool all = Math.Abs(a1 - a0) >= Tau - 0.001;
            if (all) a1 = a0 + Tau;
            int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(a1 - a0) / 1.2));
            double d = (a1 - a0) / n, k = 4 / 3.0 * Math.Tan(d / 4), c = Math.Cos(turn), s = Math.Sin(turn);
            Point P(double u, double v) => new Point(cx + u * rx * c - v * ry * s, cy + u * rx * s + v * ry * c);
            var at = P(Math.Cos(a0), Math.Sin(a0));
            if (all) M(at.X, at.Y); else L(at.X, at.Y);
            for (int i = 0; i < n; i++)
            {
                double p = a0 + d * i, q = p + d;
                Add('B', P(Math.Cos(p) - k * Math.Sin(p), Math.Sin(p) + k * Math.Cos(p)), P(Math.Cos(q) + k * Math.Sin(q), Math.Sin(q) - k * Math.Cos(q)), P(Math.Cos(q), Math.Sin(q)));
            }
            return all ? Z() : this;
        }

        /// <summary>Oben rund, unten gerade (Fenster, Tore).</summary>
        public Pinsel Gate(double x, double y, double w, double h, double r)
        {
            M(x, y + h).L(x, y + r); Add('A', new Point(x + r, y), new Point(r, r));
            L(x + w - r, y); Add('A', new Point(x + w, y + r), new Point(r, r));
            return L(x + w, y + h).Z();
        }

        /// <summary>Linienzug aus x, y, x, y …; hängt sich an den letzten Punkt.</summary>
        public Pinsel Go(params double[] v) { for (int i = 0; i + 1 < v.Length; i += 2) L(v[i], v[i + 1]); return this; }

        public Pinsel Box(double x, double y, double w, double h) => M(x, y).L(x + w, y).L(x + w, y + h).L(x, y + h).Z();

        public Pinsel Round(double x, double y, double w, double h, double r)
        {
            r = Math.Max(0, Math.Min(r, Math.Min(w, h) / 2));
            if (r < 0.05 || w <= 0 || h <= 0) return Box(x, y, Math.Max(0, w), Math.Max(0, h));
            var s = new Point(r, r);
            M(x + r, y).L(x + w - r, y); Add('A', new Point(x + w, y + r), s);
            L(x + w, y + h - r); Add('A', new Point(x + w - r, y + h), s);
            L(x + r, y + h); Add('A', new Point(x, y + h - r), s);
            L(x, y + r); Add('A', new Point(x + r, y), s);
            return Z();
        }

        /// <summary>Fertige Form statt eines eigenen Pfads.</summary>
        public Pinsel Use(Geometry g) { Begin(); built = g; return this; }

        public Geometry Shape
        {
            get
            {
                if (built != null) return built;
                var g = new StreamGeometry { FillRule = FillRule.Nonzero };
                using (var c = g.Open())
                    for (int i = 0; i < path.Count; i++)
                    {
                        var (op, a, b, d) = path[i];
                        switch (op)
                        {
                            case 'M':
                                int e = i + 1;
                                while (e < path.Count && path[e].Op != 'M' && path[e].Op != 'Z') e++;
                                c.BeginFigure(a, true, e < path.Count && path[e].Op == 'Z');
                                break;
                            case 'L': c.LineTo(a, true, false); break;
                            case 'Q': c.QuadraticBezierTo(a, b, true, false); break;
                            case 'B': c.BezierTo(a, b, d, true, false); break;
                            case 'A': c.ArcTo(a, new Size(b.X, b.Y), 0, false, SweepDirection.Clockwise, true, false); break;
                            case 'a': c.ArcTo(a, new Size(b.X, b.Y), 0, false, SweepDirection.Counterclockwise, true, false); break;
                        }
                    }
                g.Freeze();
                return built = g;
            }
        }

        // ---------------- Farbe aufs Papier ----------------
        static readonly Dictionary<(Color, int, PenLineCap, PenLineJoin), Pen> pens = new Dictionary<(Color, int, PenLineCap, PenLineJoin), Pen>();
        Pen PenOf(Color c, double w)
        {
            int key = (int)Math.Round(Math.Max(0.05, w) * 20);   // in Zwanzigsteln, damit der Zwischenspeicher klein bleibt
            if (pens.TryGetValue((c, key, Cap, Join), out var p)) return p;
            p = new Pen(GameArt.Br(c), key / 20.0) { StartLineCap = Cap, EndLineCap = Cap, LineJoin = Join, MiterLimit = 4 };
            p.Freeze();
            if (pens.Count > 800) pens.Clear();
            return pens[(c, key, Cap, Join)] = p;
        }
        Color Now(Ink c, double a = 1) => GameArt.Al(c.C, c.C.A / 255.0 * Alpha * a);

        void Halo(Geometry g, double w)
        {
            if (blur <= 0) return;
            dc.DrawGeometry(null, PenOf(Now(halo, 0.10), w + blur * 0.95), g);
            dc.DrawGeometry(null, PenOf(Now(halo, 0.20), w + blur * 0.45), g);
        }

        public Pinsel Fill() => FillWith.Brush == null ? Fill(FillWith.Ink) : Fill(FillWith.Brush);
        public Pinsel Line() => LineWith.Brush == null ? Line(LineWith.Ink, Thick) : Line(LineWith.Brush, Thick);
        public Pinsel Line(Brush b, double w)
        {
            if (Alpha <= 0.015) return this;
            var pen = new Pen(b, w) { StartLineCap = Cap, EndLineCap = Cap, LineJoin = Join };
            pen.Freeze();
            if (Alpha < 1) dc.PushOpacity(Alpha);
            dc.DrawGeometry(null, pen, Shape);
            if (Alpha < 1) dc.Pop();
            return this;
        }
        public Pinsel Rect(double x, double y, double w, double h)
        {
            if (FillWith.Brush == null) return Rect(x, y, w, h, FillWith.Ink);
            if (Alpha > 0.015) dc.DrawRectangle(FillWith.Brush, null, new Rect(x, y, Math.Max(0, w), Math.Max(0, h)));
            return this;
        }
        public Pinsel Fill(Ink c) { if (Alpha > 0.015) { Halo(Shape, 0); dc.DrawGeometry(GameArt.Br(Now(c)), null, Shape); } return this; }
        public Pinsel Fill(Brush b)
        {
            if (Alpha <= 0.015) return this;
            Halo(Shape, 0);
            if (Alpha < 1) dc.PushOpacity(Alpha);
            dc.DrawGeometry(b, null, Shape);
            if (Alpha < 1) dc.Pop();
            return this;
        }
        public Pinsel Line(Ink c, double w) { if (Alpha > 0.015) { Halo(Shape, w); dc.DrawGeometry(null, PenOf(Now(c), w), Shape); } return this; }
        /// <summary>Rechteck ohne Pfad (für viele kleine Kästchen).</summary>
        public Pinsel Rect(double x, double y, double w, double h, Ink c) { if (Alpha > 0.015 && w > 0 && h > 0) dc.DrawRectangle(GameArt.Br(Now(c)), null, new Rect(x, y, w, h)); return this; }

        // ---------------- Zustand ----------------
        public Pinsel Save() { kept.Push((Alpha, halo, blur, pushed, FillWith, LineWith, Thick)); return this; }
        public Pinsel Restore() { int p; (Alpha, halo, blur, p, FillWith, LineWith, Thick) = kept.Pop(); while (pushed > p) { dc.Pop(); pushed--; } return this; }
        Pinsel Push(Transform t) { t.Freeze(); dc.PushTransform(t); pushed++; return this; }
        public Pinsel Move(double x, double y) => Push(new TranslateTransform(x, y));
        public Pinsel Turn(double rad) => Push(new RotateTransform(rad * 180 / Math.PI));
        public Pinsel Scale(double x, double y) => Push(new ScaleTransform(x, y));
        /// <summary>Ab hier nur noch innerhalb des Pfads.</summary>
        public Pinsel Clip() { dc.PushClip(Shape); pushed++; return this; }
        public Pinsel Glow(Ink c, double blur, Action draw)
        {
            var (h, b, f, l, t) = (halo, this.blur, FillWith, LineWith, Thick);
            halo = c; this.blur = blur;
            draw();
            (halo, this.blur, FillWith, LineWith, Thick) = (h, b, f, l, t);
            return this;
        }

        public static Brush Lg(double x0, double y0, double x1, double y1, params string[] c)
        {
            var cols = new Color[c.Length];
            for (int i = 0; i < c.Length; i++) cols[i] = ((Ink)c[i]).C;
            return GameArt.Lg(x0, y0, x1, y1, cols);
        }

        // ---------------- Bänder um einen Umriss ----------------
        /// <summary>Band wechselnder Breite entlang der Punkte (außen und innen je Punkt), von k0 bis k1.</summary>
        public Pinsel Band(IList<RimPoint> p, Func<RimPoint, double> outside, Func<RimPoint, double> inside, bool closed, double k0 = 0, double k1 = 1)
        {
            Begin();
            int n = p.Count, a = (int)Math.Floor(k0 * n), b = Math.Min((int)Math.Ceiling(k1 * n), closed ? n : n - 1);
            if (n < 2 || b <= a) return this;
            // geschlossen und ganz herum: zwei Umrisse, sonst entstünde eine Naht
            if (closed && b - a >= n)
            {
                for (int i = 0; i < n; i++) { double d = outside(p[i]); L(p[i].X + p[i].Nx * d, p[i].Y + p[i].Ny * d); }
                Z();
                for (int i = n - 1; i >= 0; i--) { double d = inside(p[i]); L(p[i].X + p[i].Nx * d, p[i].Y + p[i].Ny * d); }
                return Z();
            }
            for (int i = a; i <= b; i++) { var q = p[i % n]; double d = outside(q); L(q.X + q.Nx * d, q.Y + q.Ny * d); }
            for (int i = b; i >= a; i--) { var q = p[i % n]; double d = inside(q); L(q.X + q.Nx * d, q.Y + q.Ny * d); }
            return Z();
        }

        public static double Noise(double u, double s) => 0.5 + 0.25 * Math.Sin(u * Tau * 3 + s) + 0.15 * Math.Sin(u * Tau * 7 + s * 2.3) + 0.1 * Math.Sin(u * Tau * 13 + s * 4.1);
        public static double Ease(double k) => k < 0.5 ? 2 * k * k : 1 - Math.Pow(-2 * k + 2, 2) / 2;
    }
}
