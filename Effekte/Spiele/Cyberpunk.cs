using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Cyberpunk 2077: abgeschnittene Ecken, Strichcode, grelles Gelb und Cyan. Bei einem Hinweis springt das Bild kurz in Streifen.</summary>
    public sealed class CyberpunkSkin : GameSkin
    {
        static readonly FontFamily font = new FontFamily("Bahnschrift SemiCondensed, Bahnschrift, Segoe UI");
        public override FontFamily Font => font;
        public override string Battery => "M -3.4,-2 L 7,-2 L 5.2,9.4 L 2.6,12.6 L -7,12.6 L -5.2,1.2 Z";
        public override void BatteryMark(Pinsel x, GameLook look) => x.Rect(-3, 8.4, 5, 1.5, "#0b0c12");
        public override bool Grows => true;
        public override double GrowTime => 0.9;
        public override (double, double, double) Cover => (0.62, 0.62, 0.58);

        static Brush Night(SkinFrame g) => Pinsel.Lg(0, 0, g.W, g.H, "#15151f", "#0c0d14", "#10202a");

        /// <summary>Links oben und rechts unten fehlt eine große Ecke, sonst eine kleine. In der Notch bleibt oben alles gerade.</summary>
        static double[] Cut(SkinFrame g)
        {
            double c = 20 + 14 * g.Page, d = 6 + 3 * g.Page, w = g.W, h = g.H;
            var o = new List<double>();
            if (g.Notch) o.AddRange(new[] { 0.0, 0, w, 0 }); else o.AddRange(new[] { c, 0.0, w - d, 0, w, d });
            if (g.Notch && g.Corner == "right") o.AddRange(new[] { w, h }); else o.AddRange(new[] { w, h - c, w - c, h });
            if (g.Notch && g.Corner == "left") o.AddRange(new[] { 0, h }); else o.AddRange(new[] { d, h, 0, h - d });
            if (!g.Notch) o.AddRange(new[] { 0, c });
            return o.ToArray();
        }

        static double[] Octagon(double cx, double cy, double r)
        {
            var o = new double[16];
            for (int i = 0; i < 8; i++) { double a = (i + .5) * Tau / 8; o[i * 2] = cx + Math.Cos(a) * r; o[i * 2 + 1] = cy + Math.Sin(a) * r; }
            return o;
        }

        static void Code(Pinsel x, double a, double y, double h, int n, int seed, Ink c)
        {
            for (int i = 0; i < n; i++) { double b = 1 + Math.Floor(Rnd(i, seed) * 3); x.Rect(a, y, b, h, c); a += b + 1.5 + Math.Floor(Rnd(i, seed + 4) * 2); }
        }

        public override void Behind(Pinsel x, SkinFrame g)
        {
            bool dark = g.Dark; double y = g.H, act = g.Act, big = g.Page, e = g.W * (.5 + .42 * act);
            x.Save(); if (dark) x.Alpha *= .85;
            Poly(x, 8, y + 3, e, y + 3, e - 8, y + 11 - big, 16, y + 11 - big).Fill(dark ? ((Ink)g.A).Fade(.38) : g.A);
            x.Begin();
            for (int i = 0; i < 5; i++) x.M(26 + i * 9, y + 3).L(31 + i * 9, y + 3).L(25 + i * 9, y + 11 - big).L(20 + i * 9, y + 11 - big).Z();
            x.Fill("#0b0c12");
            if (big < .5) Code(x, g.W - 104, y + 14, 12, 24, 3, dark ? ((Ink)g.B).Fade(.7) : g.B);
            if (!g.Notch)
            {
                x.Cap = PenLineCap.Flat; x.Join = PenLineJoin.Miter;
                double o = g.RightOpen ? 6 : 3;
                Trace(x, g.W * .62, -6, g.W - 14, -6, g.W + o, 14, g.W + o, y * .55).Line(g.B, 2);
                x.Rect(g.W * .62 - 5, -8, 8, 4, g.B);
            }
            if (act > .02 && big < .5)
                for (int i = 0; i < 7; i++)   // Lichtspuren im Verkehr
                {
                    double u = Frac(g.T * .8 + i / 7.0), a = g.W * (.1 + i * .12);
                    x.Rect(a, y + 20 + u * 46, 24 + u * 60, 2, ((Ink)(i % 2 == 1 ? g.A : g.B)).Fade(act * (1 - u)));
                }
            x.Restore();
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Begin().Box(0, 0, g.W, g.H).Fill(Night(g));
            for (int i = 0; i < g.W / 22; i++) x.Rect(i * 22, 0, 1, g.H, "#22E3FF12");
            for (double y = 0; y < g.H; y += 4) x.Rect(0, y, g.W, 1.5, "#00000040");
            x.Rect(0, g.T * 38 % (g.H + 30) - 20, g.W, 12, "#22E3FF16");
            if (!g.Circle) x.Rect(0, 0, 7, g.H, "#FCEE0A");
            if (g.Notch) x.Begin().Box(0, 0, g.W, g.H * .6).Fill(Pinsel.Lg(0, 0, 0, g.H * .6, "#000000", "#00000000"));
        }

        /// <summary>Das Bild springt: Streifen verschwinden, daneben stehen farbige Reste.</summary>
        static void Glitch(Pinsel x, SkinFrame g)
        {
            double k = 1 - g.Grow * .92;
            int f = (int)Math.Floor(g.Grow * 15), i = 0;
            x.Save().Use(g.Outline(0)).Clip();
            for (double y = -4; y < g.H + 4; i++)
            {
                double s = 5 + Rnd(i, f) * 13, v = (Rnd(i, f + 7) - .5) * 2;
                if (Math.Abs(v) > .36 + .5 * g.Grow)
                {
                    double from = v > 0 ? g.W * (.1 + .5 * Rnd(i, f + 2)) : 0, wide = g.W * (.25 + .5 * Rnd(i, f + 5));
                    x.Rect(from, y, wide, s, "#0c0d14");
                    x.Rect(from, y, 8 + 60 * k * Rnd(i, f + 9), s * .5, ((Ink)(i % 2 == 1 ? g.A : g.B)).Fade(.75));
                    x.Rect(from + wide * .5, y + s * .4, wide * .3 * k, 2, i % 2 == 1 ? g.B : g.A);
                }
                y += s;
            }
            x.Restore();
            for (int j = 0; j < 5; j++) x.Rect(-16 + Rnd(j, f + 11) * g.W, -8 + Rnd(j, f + 13) * (g.H + 16), (14 + Rnd(j, f + 17) * 46) * k, 2.5, j % 2 == 1 ? g.A : g.B);
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            x.Join = PenLineJoin.Miter; x.Cap = PenLineCap.Flat;
            bool dark = g.Dark;
            if (g.Circle && !g.Notch)
            {
                var o = Octagon(g.W / 2, g.H / 2, g.W / 2 * 1.04);
                Corners(x, g, o).Fill(dark ? "#000000" : "#0f1018");
                Poly(x, o).Line(dark ? ((Ink)g.A).Fade(.6) : "#0a0a10", dark ? 1.6 : 4.4);
                if (!dark) x.Line(g.A, 2.2);
                return;
            }
            var shape = Cut(g);
            Corners(x, g, shape); if (dark) x.Fill("#000000"); else x.Fill(Night(g));
            if (g.Grow < 1 && !g.Mini && g.Page < .5) Glitch(x, g);
            if (g.Notch) Trace(x, shape[2..]).L(0, 0); else Poly(x, shape);   // Notch: keine Linie am Bildschirmrand
            if (!dark) x.Line("#0a0a10", 6);
            x.Glow(g.A, dark ? 10 : 0, () => x.Line(g.A, dark ? 2.2 : 3.2));
            double c = 20 + 14 * g.Page, l = 5 + g.Page;
            if (!g.Notch) Trace(x, -1, c + 10, -1, c, c, -1, c + 14, -1).Line(g.A, l);
            if (!g.Notch || g.Corner != "right") Trace(x, g.W + 1, g.H - c - 10, g.W + 1, g.H - c, g.W - c, g.H + 1, g.W - c - 14, g.H + 1).Line(g.B, l);
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            double s = w / 4.2;
            const int n = 36;
            x.Cap = PenLineCap.Flat;
            void Marks(bool on, Ink c, double wide)
            {
                x.Begin();
                for (int i = 0; i < n; i++)
                {
                    if (i / (double)n < p != on) continue;
                    double a = -Math.PI / 2 + i * Tau / n, r = m - (i % 9 == 0 ? 6 : 3.6) * s;
                    x.M(Math.Cos(a) * r, Math.Sin(a) * r).L(Math.Cos(a) * (m + 3.8 * s), Math.Sin(a) * (m + 3.8 * s));
                }
                x.Line(c, wide * s);
            }
            Marks(false, k.Dark ? "#34341f" : "#3a3b46", 1.8);
            Marks(true, k.A, 3);
            double e = -Math.PI / 2 + p * Tau;
            x.Begin().M(Math.Cos(e) * (m - 7 * s), Math.Sin(e) * (m - 7 * s)).L(Math.Cos(e) * (m + 6 * s), Math.Sin(e) * (m + 6 * s));
            x.Glow(k.B, 6 * s, () => x.Line(k.B, 4 * s));
        }

        static IEnumerable<(double X, double W, double H, int I)> City(int seed, int n, double low, double more)
        {
            for (int i = 0; i < n; i++) yield return (i * 568.0 / n - 4, 568.0 / n + 3, low + more * Rnd(i, seed), i);
        }
        static Pinsel Tower(Pinsel x, double a, double w, double h) => Poly(x, a, 262, a, 256 - h, a + w * .7, 256 - h, a + w, 256 - h + w * .3, a + w, 262);

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            x.Join = PenLineJoin.Miter;
            if (k.Dark)
            {
                Still(x, "cyber+", y =>
                {
                    y.Join = PenLineJoin.Miter;
                    foreach (var q in City(2, 17, 60, 80)) Neon(y.Begin().Box(q.X, 256 - q.H, q.W, q.H + 6), k.B, 6, 1.1);
                    foreach (var q in City(5, 12, 34, 84))
                    {
                        Neon(Tower(y, q.X, q.W, q.H), k.A, 8, 1.6);
                        for (int a = 0; a < 3; a++) for (int r = 0; r < q.H / 14 - 1; r++) if (Rnd(q.I * 31 + a * 7 + r, 5) > .7) y.Rect(q.X + 8 + a * (q.W - 14) / 3, 256 - q.H + 14 + r * 14, 5, 2.5, ((Ink)k.A).Fade(.56));
                    }
                });
            }
            else
            {
                Still(x, "cyber/" + top, y =>
                {
                    Sky(y, top, Pinsel.Lg(0, Math.Min(0, top), 0, 256, "#0d1030", "#23204e", "#1c5a72", "#3fb0b8"));
                    foreach (var (c, s, n, b, v, f) in new[] { ("#1f3a5c", 2, 17, 70.0, 80.0, "#22E3FF60"), ("#131a33", 5, 12, 46, 96, "#FCEE0A") })
                        foreach (var q in City(s, n, b, v))
                        {
                            Tower(y, q.X, q.W, q.H).Fill(c);
                            for (int a = 0; a < 4; a++) for (int r = 0; r < q.H / 11 - 1; r++) if (Rnd(q.I * 31 + a * 7 + r, s) > .68) y.Rect(q.X + 6 + a * (q.W - 10) / 4, 256 - q.H + 11 + r * 11, s > 3 ? 5 : 3, 3, f);
                        }
                });
                foreach (var (a, y, i, c) in new[] { (398.0, 113.0, 2, k.A), (500, 128, 4, k.B), (312, 154, 3, k.B) })   // Leuchtschilder flackern
                {
                    double on = Rnd((int)Math.Floor(t * 9), i) > .9 ? .3 : 1;
                    x.Save(); x.Alpha *= on;
                    x.Begin().Box(a - 15, y - 15, 30, 30).Fill("#0b0c12"); x.Glow(c, 10, () => x.Line(c, 2));
                    GameArt.Glyph(x.Dc, k.Style, i, a - 10, y - 10, 20, c, x.Alpha);
                    x.Restore();
                }
            }
            for (int i = 0; i < 6; i++)   // Verkehr in der Luft
            {
                double u = Frac(t * (.1 + .05 * Rnd(i, 1)) + Rnd(i, 2)); int d = i % 2 == 1 ? 1 : -1;
                double a = (d > 0 ? u : 1 - u) * 728 - 80, y = 87 + 23 * i;
                Ink c = i % 3 != 0 ? k.A : k.B;
                x.Rect(Math.Min(a, a - d * 40), y, 40, 2.4, c.Fade(.35)); x.Rect(Math.Min(a, a - d * 14), y, 14, 2.4, c);
            }
            if (k.Dark) return;
            x.Begin();   // Regen
            for (int i = 0; i < 46; i++) { double a = Rnd(i, 6) * 628, y = top + Frac(Rnd(i, 7) + t * 1.3) * (286 - top) - 20; x.M(a, y).L(a - 5, y + 17); }
            x.Line("#ffffff26", 1);
        }
    }
}
