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
    /// <summary>
    /// Das Licht, das bei einem Hinweis um den Rand von Island, Notch oder Kreis läuft. Es folgt der Form, während sie noch wächst,
    /// und zeichnet sich jedes Bild neu, bis es verloschen ist. Die Zeiten stehen in Services/Randlichter.cs.
    /// </summary>
    public sealed class Randlicht : WpfCanvas
    {
        const double Tau = Math.PI * 2;
        readonly Func<double, double, Wegtafel> outline;
        readonly Color[] cols;
        readonly string kind, end;
        readonly double speed, thick;
        readonly Action done;
        Wegtafel way;
        double wayW = -1, wayH = -1, t;
        TimeSpan last;
        bool running;
        Bit[] bits;
        List<(double At, double Len)> dashes;

        sealed class Bit { public double At, Born, Gone, Fall, Size, Off, Far, Spin; public Color C; }

        /// <summary>cols: die Farbe am Kopf zuerst, danach die am Ende des Schweifs (auch mehr als zwei).</summary>
        public Randlicht(Func<double, double, Wegtafel> outline, Color[] cols, string kind, string end, double speed, double thick, Action done)
        {
            this.outline = outline; this.cols = cols; this.kind = kind; this.end = end; this.speed = speed; this.thick = thick; this.done = done;
            IsHitTestVisible = false;
            Loaded += (s, e) => { if (running) return; running = true; CompositionTarget.Rendering += Frame; };
            Unloaded += (s, e) => Stop();
        }

        bool Bits => kind == "squares" || kind == "sparks";
        double All => Lights.Length(end, speed) + (Bits && end == Lights.Back ? 0.6 : 0);

        void Stop() { if (!running) return; running = false; CompositionTarget.Rendering -= Frame; }

        void Frame(object s, EventArgs e)
        {
            var now = ((RenderingEventArgs)e).RenderingTime;
            if (now == last) return;
            if (last != default) t += Math.Min(0.05, (now - last).TotalSeconds);
            last = now;
            if (t >= All) { Stop(); done?.Invoke(); return; }
            InvalidateVisual();
        }

        /// <summary>Für Prüfbilder: diesen Augenblick zeichnen, ohne dass die Zeit läuft.</summary>
        public void Freeze(double at) { t = at; InvalidateVisual(); }

        protected override void OnRender(WpfDrawing dc)
        {
            double w = Bounds.Width, h = Bounds.Height;
            if (w < 8 || h < 4) return;
            if (way == null || Math.Abs(w - wayW) > 0.4 || Math.Abs(h - wayH) > 0.4)
            {
                var next = outline(w, h);
                if (next == null || next.Count < 2) return;
                way = next; wayW = w; wayH = h;
            }
            double u = way.Length;
            var (head, tail, alpha) = Lights.At(t, u, end, way.Closed, speed, kind);
            if (alpha <= 0.01) return;
            if (alpha < 1) dc.PushOpacity(alpha);
            switch (kind)
            {
                case "line": Strand(dc, tail, head); break;
                case "thread": Thread(dc, tail, head); break;
                case "trace": Trace(dc, tail, head, u); break;
                case "squares": case "sparks": Swarm(dc, tail, head, u); break;
                case "double": Comet(dc, tail, head, u, 0); Comet(dc, tail + u / 2, head + u / 2, u, 1); break;
                default: Comet(dc, tail, head, u, 0); break;
            }
            if (alpha < 1) dc.Pop();
        }

        // ---------------- Farben ----------------
        /// <summary>Farbe im Schweif: k = 0 am Kopf, 1 ganz hinten.</summary>
        Color Tone(double k)
        {
            if (cols.Length == 1) return cols[0];
            k = Math.Max(0, Math.Min(0.9999, k)) * (cols.Length - 1);
            int i = (int)k;
            return CatStyle.Mix(cols[i], cols[i + 1], k - i);
        }
        static Color White(Color c, double k) => CatStyle.Mix(c, Colors.White, k);

        static Pen Stroke(Color c, double w, double a, PenLineCap cap)
        {
            var p = new Pen(new SolidColorBrush(Color.FromArgb((byte)Math.Round(255 * Math.Max(0, Math.Min(1, a))), c.R, c.G, c.B)), w) { LineCap = cap, LineJoin = PenLineJoin.Round };
            return p;
        }

        // ---------------- Arten ----------------
        /// <summary>Komet: übereinandergelegte Stücke, zum Kopf hin heller.</summary>
        void Comet(WpfDrawing dc, double tail, double head, double u, int which)
        {
            double len = head - tail;
            if (len < 0.4) return;
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                double part = len * (1 - i / (double)n);
                var c = which == 1 && cols.Length > 1 ? cols[cols.Length - 1] : Tone(1 - i / (double)n);
                dc.DrawGeometry(null, Stroke(White(c, 0.18), thick, 0.17, PenLineCap.Flat), way.Part(head - part, head));
            }
            dc.DrawGeometry(null, Stroke(White(cols[0], 0.6), thick + 0.6, 1, PenLineCap.Round), way.Part(head - Math.Min(len, u * 0.03), head));
        }

        void Strand(WpfDrawing dc, double tail, double head)
        {
            if (head - tail < 0.4) return;
            if (cols.Length == 1) { dc.DrawGeometry(null, Stroke(White(cols[0], 0.18), thick, 1, PenLineCap.Round), way.Part(tail, head)); return; }
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                double a = tail + (head - tail) * i / n, b = tail + (head - tail) * (i + 1) / n + (i < n - 1 ? 0.4 : 0);
                dc.DrawGeometry(null, Stroke(White(Tone(1 - (i + 0.5) / n), 0.18), thick, 1, i == 0 || i == n - 1 ? PenLineCap.Round : PenLineCap.Flat), way.Part(a, b));
            }
        }

        /// <summary>Faden: hinten dünn, vorne kräftig, er zittert leicht nach.</summary>
        void Thread(WpfDrawing dc, double tail, double head)
        {
            double len = head - tail;
            if (len < 1) return;
            const int n = 48;
            Geometry Band(double f)
            {
                var g = new WpfStream();
                var back = new Point[n + 1];
                using (var c = g.Open())
                {
                    for (int i = 0; i <= n; i++)
                    {
                        double k = i / (double)n, s = tail + len * k;
                        var o = way.At(s);
                        double wide = (0.3 + 1.9 * Math.Pow(k, 0.8)) * f * Math.Min(1, (1 - k) * 14 + 0.4), sway = 1.1 * Math.Sin(s * 0.05 + t * 6) * (1 - k);
                        double x = o.X + o.Dy * sway, y = o.Y - o.Dx * sway;
                        var q = new Point(x + o.Dy * wide, y - o.Dx * wide);
                        if (i == 0) c.BeginFigure(q, true, true); else c.LineTo(q, false, false);
                        back[i] = new Point(x - o.Dy * wide, y + o.Dx * wide);
                    }
                    for (int i = n; i >= 0; i--) c.LineTo(back[i], false, false);
                }
                return g;
            }
            dc.DrawGeometry(Ui.Br(White(cols[0], 0.1)), null, Band(1));
            dc.DrawGeometry(Ui.Br(cols.Length > 1 ? White(cols[cols.Length - 1], 0.35) : White(cols[0], 0.7)), null, Band(0.45));
        }

        /// <summary>Leiterbahn: Striche und Punkte leuchten nacheinander auf und gehen in derselben Reihenfolge aus.</summary>
        void Trace(WpfDrawing dc, double tail, double head, double u)
        {
            if (dashes == null)
            {
                var r = new Random(41);
                double[] steps = { 0.034, 0, 0.018, 0, 0, 0.046, 0 };
                dashes = new List<(double, double)>();
                double rounds = Lights.Rounds(end, way.Closed, kind), gap = Math.Max(0.0135, 5.5 / u);
                for (double s = 0; s < rounds;) { double l = steps[dashes.Count % steps.Length]; dashes.Add((s, l)); s += l + gap + r.NextDouble() * 0.003; }
            }
            foreach (var (at, l) in dashes)
            {
                double s = at * u, on = Math.Min(1, (head - s) / (u * 0.012)), off = tail <= s ? 0 : Math.Min(1, (tail - s) / (u * 0.02)), a = on * (1 - off);
                if (a <= 0.02) continue;
                dc.DrawGeometry(null, Stroke(White(l > 0 ? cols[0] : cols[cols.Length - 1], 0.15), l > 0 ? 2.4 : 4, a, PenLineCap.Round), way.Part(s, s + Math.Max(0.5, l * u)));
            }
        }

        /// <summary>Quadrate und Funken: Der Kopf legt sie ab, von hinten her lösen sie sich und fallen weg.</summary>
        void Swarm(WpfDrawing dc, double tail, double head, double u)
        {
            bool quad = kind == "squares";
            double at = t * speed;
            if (bits == null)
            {
                var r = new Random(41);
                double rounds = Lights.Rounds(end, way.Closed, kind), small = Math.Max(0.5, Math.Min(1, u / 420));
                int n = (int)Math.Max(u < 200 ? 14 : 40, Math.Min(260, u * rounds / (quad ? 6 : 9)));
                bits = Enumerable.Range(0, n).Select(i =>
                {
                    double s = (i + 0.5) / n * rounds, born = Lights.Run * Math.Acos(1 - 2 * (s / rounds)) / Math.PI;
                    return new Bit
                    {
                        At = s, Born = born, Gone = end == Lights.Back ? born + Lights.After * (0.5 + 0.5 * r.NextDouble()) : 99, Fall = 0.3 + 0.35 * r.NextDouble(),
                        Size = (quad ? 2.2 + r.NextDouble() * 2.2 : 1 + r.NextDouble() * 1.1) * small, Off = (r.NextDouble() - 0.5) * 2.4, Far = (6 + r.NextDouble() * 13) * small,
                        Spin = (r.NextDouble() - 0.5) * 220, C = White(r.NextDouble() < 0.25 ? cols[cols.Length - 1] : cols[0], 0.12)
                    };
                }).ToArray();
            }
            foreach (var b in bits)
            {
                double age = at - b.Born, w = Math.Max(0, Math.Min(1, (at - b.Gone) / b.Fall));
                if (age < 0 || w >= 1) continue;
                var o = way.At(b.At * u);
                double x = o.X + o.Dy * (b.Off + w * b.Far), y = o.Y - o.Dx * (b.Off + w * b.Far) + w * w * 6, g = b.Size * (1 - 0.6 * w);
                var br = Ui.Br(age < 0.12 ? Colors.White : b.C, (byte)Math.Round(255 * (1 - w * w)));
                if (!quad) { dc.DrawEllipse(br, null, new Point(x, y), g, g); continue; }
                if (w > 0) { var tr = new MatrixTransform(Matrix.CreateTranslation(-x, -y) * Matrix.CreateRotation(b.Spin * w * Math.PI / 180) * Matrix.CreateTranslation(x, y)); dc.PushTransform(tr); }
                dc.DrawRectangle(br, null, new Rect(x - g, y - g, g * 2, g * 2));
                if (w > 0) dc.Pop();
            }
            if (at < Lights.Run && head > 1)
            {
                double tip = Math.Min(head, Math.Max(u < 200 ? 6 : 0, 16 * Math.Sin(Math.PI * at / Lights.Run)));
                dc.DrawGeometry(null, Stroke(Colors.White, thick, 1, PenLineCap.Round), way.Part(head - tip, head));
            }
        }
    }
}
