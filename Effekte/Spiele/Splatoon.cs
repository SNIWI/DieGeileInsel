using System;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Splatoon: Neongelb gegen Violett. Bei einem Hinweis klatscht Farbe hinter die Island, läuft innen durch und tropft unten heraus.</summary>
    public sealed class SplatoonSkin : GameSkin
    {
        public override string Battery => "M 0,-2 C 1.4,2.6 6,4 6,7.4 C 6,10.6 3.4,12 0,12 C -3.4,12 -6,10.6 -6,7.4 C -6,4 -1.4,2.6 0,-2 Z";
        public override (double, double, double) Cover => (0.56, 0.54, 0.54);

        /// <summary>Farbklecks: Mitte, Finger mit Tropfen, Spritzer. line = nur ein leuchtender Umriss (Dark Mode).</summary>
        static void Splat(Pinsel x, double cx, double cy, double r, int seed, Ink c, double k = 1, Ink? line = null)
        {
            if (k <= .02) return;
            int n = 9 + (int)(Rnd(seed, 3) * 4);
            void Go(double e, Ink f)
            {
                x.Begin().Arc(cx, cy, r * .72 * k + e).Fill(f);
                for (int i = 0; i < n; i++)
                {
                    double a = (i + Rnd(seed + i, 5) * .7) / n * Tau, d = r * (.78 + .75 * Math.Pow(Rnd(seed + i, 7), 1.6)) * k, q = r * (.1 + .15 * Rnd(seed + i, 9)) * k;
                    double px = cx + Math.Cos(a) * d, py = cy + Math.Sin(a) * d;
                    x.Begin().M(cx, cy).L(px, py).Line(f, q * 1.35 + e * 2);
                    x.Begin().Arc(px, py, q + e).Fill(f);
                    if (i % 3 == 0) x.Begin().Arc(cx + Math.Cos(a + .12) * d * 1.32, cy + Math.Sin(a + .12) * d * 1.32, q * .5 + e * .7).Fill(f);
                }
            }
            if (line is { } l) { Go(1.8, l); Go(0, c); return; }
            Go(0, c);
            x.Begin().Oval(cx - r * .26 * k, cy - r * .3 * k, r * .2 * k, r * .1 * k).Fill("#ffffff66");
        }

        static readonly (double U, double W, double L)[] drips = { (.13, 10, 9), (.21, 14, 20), (.31, 9, 7), (.44, 12, 13), (.57, 9, 24), (.68, 15, 11), (.79, 10, 18), (.87, 9, 6) };

        public override void Behind(Pinsel x, SkinFrame g)
        {
            double w = g.W, h = g.H, act = g.Act;
            x.Save(); x.Alpha *= 1 - g.Page;
            if (act > .01)
            {
                double Pop(int i) { double q = Cl(act * 1.7 - i * .13); return q <= 0 ? 0 : Math.Min(1, q * 1.25) + Math.Sin(q * Math.PI) * .18; }
                var at = new[] { (-4.0, h * .8, 25.0, 1), (w + 2, 8, 24, 1), (w * .27, -2, 19, 1), (w * .72, h + 3, 24, 1), (16, 2, 21, 0), (w - 18, h - 4, 25, 0), (w * .52, -1, 14, 0) };
                for (int i = 0; i < at.Length; i++)
                {
                    var (a, b, r, c) = at[i];
                    if (g.Notch && b < 10) continue;
                    var col = c == 1 ? g.B : g.A;
                    if (g.Dark) Splat(x, a, b, r, i * 7 + 3, "#000000", Pop(i), col); else Splat(x, a, b, r, i * 7 + 3, col, Pop(i));
                }
            }
            // laufende Farbe am unteren Rand
            double yb = h - 5, x0 = h * .24, wide = w - h * .48;
            x.Begin().M(h * .3, yb - 8);
            for (int i = 0; i < drips.Length; i++)
            {
                var (u, W, L) = drips[i];
                double a = x0 + u * wide, z = W / 2, l = 5 + L * (.55 + .12 * Math.Sin(g.T * .9 + i * 2) + (.95 + .3 * Math.Sin(i * 3)) * act);
                x.L(a - z - 7, yb + 3).Q(a - z, yb + 3, a - z, yb + 11).L(a - z, yb + 5 + l).B(a - z - 1.6, yb + 11 + l + z, a + z + 1.6, yb + 11 + l + z, a + z, yb + 5 + l).L(a + z, yb + 11).Q(a + z, yb + 3, a + z + 7, yb + 3);
            }
            x.L(w - h * .3, yb - 8).Z();
            if (g.Dark) { x.Fill("#000000"); x.Glow(g.A, 7, () => x.Line(g.A, 1.8)); }
            else
            {
                x.Fill(g.A).Begin();
                foreach (var (u, W, L) in drips) if (W >= 10) x.Round(x0 + u * wide - W * .28, yb + 9, 2.2, 5 + L * .35, 1.1);
                x.Fill("#ffffffb0");
            }
            x.Restore();
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            double w = g.W, h = g.H;
            x.Begin().Box(0, 0, w, h).Fill(Pinsel.Lg(0, 0, 0, h, g.Notch ? "#000000" : "#2a1c50", "#170f2e", "#0d0819"));
            if (g.Circle) return;
            Splat(x, w - 22, h - 6, 30, 41, "#331b69", 1, "#331b69");
            Splat(x, 12, 4, 24, 44, "#331b69", 1, "#331b69");
            if (g.Act <= .01) return;
            double f = -30 + (w + 80) * Pinsel.Ease(Cl(g.Act * 1.15));   // die Farbe läuft von links durch
            x.Begin().M(-5, -2);
            for (int i = 0; i <= 14; i++) x.L(f + Math.Sin(i * 1.1 + g.T * 3) * 7 + Math.Sin(i * 2.3) * 9, -2 + i * (h + 4) / 14);
            x.L(-5, h + 2).Z().Fill(Pinsel.Lg(0, 0, 0, h, "#6b34d6", "#4a1ea8"));
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            double B(double u, double s) => 1 + 1.5 * Math.Pow(.5 + .5 * Math.Sin(u * Tau * 9 + s + g.T * .8), 2) + .8 * Math.Sin(u * Tau * 4 + s);
            if (g.Circle)
            {
                double r = g.W / 2, m = g.W / 2;
                x.Save().Move(m, g.H / 2);
                if (g.Dark)
                {
                    x.Begin().Round(-r * .5 - 4.5, r * .8, 9, r * .42 + 2 * Math.Sin(g.T), 4.5).Fill("#000000");
                    x.Glow(g.B, 7, () => { x.Line(g.B, 1.8); x.Use(new EllipseGeometry(new Point(), r - 1, r - 1)).Line(g.B, 1.8); });
                }
                else
                {
                    if (!g.Notch) x.Begin().Round(-r * .5 - 4.5, r * .8, 9, r * .42 + 2 * Math.Sin(g.T), 4.5).Fill(g.B);
                    x.Restore().Save();
                    x.Band(g.Rim(0, 60), q => 1.8 + 1.6 * Math.Sin(q.U * Tau * 5 + 1) + 1.1 * Math.Sin(q.U * Tau * 3 + g.T * .7), q => -3, g.Closed).Fill(g.B);
                }
                x.Restore();
                return;
            }
            x.Band(g.Rim(1.6, g.Page > .5 ? 260 : 180), q => 1 + B(q.U, 1) * (g.Dark ? .35 : .8), q => -1.2 - B(q.U, 4) * (g.Dark ? .35 : 1.05), g.Closed);
            if (g.Dark) x.Glow(g.A, 9, () => x.Fill(Pinsel.Lg(0, 0, g.W, g.H, "#D8FF2E", "#D8FF2E", "#9B5CFF", "#D8FF2E"))); else x.Fill(g.A);
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            w *= 1.35; m -= w * .1;
            x.Begin().Arc(0, 0, m).Line("#ffffff1a", w);
            if (p <= .003) return;
            double a0 = -Math.PI / 2, e = a0 + Tau * p, s = w / 6.5;
            void Paint()
            {
                x.Begin().Arc(0, 0, m, a0, e).Line(k.A, w);
                x.Begin();
                for (double a = a0; a < e; a += .55) { double q = m + 1.4 * s * Math.Sin(a * 7), r = (3.9 + .8 * Math.Sin(a * 5)) * s; x.Oval(Math.Cos(a) * q, Math.Sin(a) * q, r, r); }
                x.Oval(Math.Cos(e) * m, Math.Sin(e) * m, 5.4 * s, 5.4 * s).Fill(k.A);
            }
            if (k.Dark) x.Glow(k.A, w * .8, Paint); else Paint();
        }

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            if (k.Dark)
            {
                Still(x, "splat+", y =>
                {
                    Wave(y, u => 222 + 9 * Math.Sin(u * 17) + 7 * Math.Sin(u * 29 + 1)).Fill("#030405"); y.Glow(k.B, 10, () => y.Line(k.B, 1.6));
                    Splat(y, 490, 128, 30, 5, "#000000", 1, k.A);
                    Splat(y, 70, 138, 24, 12, "#000000", 1, k.B);
                });
                return;
            }
            Still(x, "splat/" + top, y =>
            {
                Sky(y, top, Pinsel.Lg(0, Math.Min(0, top), 0, 256, "#1a1236", "#33236a", "#46308e"));
                y.Begin();
                for (int j = (int)Math.Floor(top / 16); j < 17; j++)   // Ziegelwand
                {
                    y.M(0, j * 16).L(568, j * 16);
                    for (int i = 0; i < 20; i++) { double a = i * 32 + Math.Abs(j % 2) * 16; y.M(a, j * 16).L(a, j * 16 + 16); }
                }
                y.Line("#150d2e", 2);
                for (int j = (int)Math.Floor(top / 16); j < 17; j++) for (int i = 0; i < 20; i++) if (Rnd(i, j) > .86) y.Rect(i * 32 + Math.Abs(j % 2) * 16 + 1, j * 16 + 1, 30, 14, "#ffffff0c");
                Splat(y, 478, 140, 46, 5, k.A); Splat(y, 92, 196, 34, 12, k.B); Splat(y, 420, 222, 15, 23, k.B); Splat(y, 528, 214, 22, 31, k.B);
                GameArt.Glyph(y.Dc, k.Style, 2, 452, 112, 52, ((Ink)"#1a1236").C, .9);
                GameArt.Glyph(y.Dc, k.Style, 5, 76, 180, 30, Colors.White, .85);
            });
            x.Begin();
            foreach (var (a, l, w, i) in new[] { (452.0, 30.0, 9.0, 0), (476, 52, 11, 1), (496, 22, 8, 2) }) x.Round(a, 150, w, l + 30 + 4 * Math.Sin(t + i), w / 2);
            x.Fill(k.A);
            Wave(x, u => 236 + 6 * Math.Sin(u * 19 + t * .8) + 5 * Math.Sin(u * 31 + 1 - t * .5)).Fill(k.A);
        }
    }
}
