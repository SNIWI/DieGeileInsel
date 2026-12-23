using System;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Animal Crossing: cremefarbener, weicher Rand mit Gras und Blumen. Bei einem Hinweis bringt ein Ballon ein Paket, es geht auf, und Blätter fliegen heraus.</summary>
    public sealed class CrossingSkin : GameSkin
    {
        static readonly FontFamily font = new FontFamily("Segoe UI Variable Display Semibold, Segoe UI Semibold, Segoe UI");
        public override FontFamily Font => font;
        public override double Wider => 1.03;
        public override string Battery => "M -7.2,5.3 C -4.6,-1.4 1.4,-2.8 3.4,3.4 L 7,-0.4 L 7,11 L 3.4,7.2 C 1.4,13.4 -4.6,12 -7.2,5.3 Z";
        public override Color BatteryFill(GameLook look) => look.B;
        public override Ink BatteryLine(GameLook look, bool full) => look.Dark ? look.A : full ? "#1f5240" : look.B;
        public override void BatteryMark(Pinsel x, GameLook look) => x.Begin().Arc(-3.3, 4.4, 1).Fill("#12352a");
        public override double HintTime => 5;
        public override (double, double, double) Cover => (0.6, 0.6, 0.5);

        const string Edge = "#2f6b3d", Coral = "#FF9C8A", Sun = "#FFC65C";

        static void Flower(Pinsel x, bool dark, double cx, double cy, double r, Ink c, Ink m)
        {
            x.Begin();
            for (int i = 0; i < 5; i++) { double a = i * Tau / 5 - 1.57; x.Oval(cx + Math.Cos(a) * r * .6, cy + Math.Sin(a) * r * .6, r * .47, r * .47); }
            if (dark) x.Line(c, 1); else x.Fill(c);
            x.Begin().Arc(cx, cy, r * .34).Fill(m);
        }

        /// <summary>Blatt um den Nullpunkt.</summary>
        static void Leaf(Pinsel x, double s, Ink c, Ink vein)
        {
            x.Begin().M(-s, s * .7).B(-s * 1.2, -s * .5, -s * .1, -s * 1.1, s, -s * .8).B(s * 1.1, s * .4, 0, s * 1.1, -s * .75, s * .62).Z().Fill(c);
            x.Begin().M(-s, s * .75).L(s * .35, -s * .3).Line(vein, s * .16);
        }

        static void Gift(Pinsel x, SkinFrame g)
        {
            bool dark = g.Dark; double s = g.Since, u = Cl(s / 5), bx = g.W * (.12 + .62 * u), by = g.H + 40 + Math.Sin(s * 2.2) * 4, open = Cl((s - 1.7) / .35);
            x.Save(); x.Alpha *= Cl(s / .4) * Cl((5 - s) / .5);
            x.Save().Move(bx, by - open * Cl(s - 2) * 8).Turn(Math.Sin(s * 2.2) * .08);
            x.Begin().Oval(0, -12, 12.5, 14.5);
            if (dark) Neon(x, g.A, 9, 1.8); else { x.Fill(Coral).Line("#a44a3c", 1.4); x.Begin().Oval(-4.4, -17, 2.4, 4).Fill("#ffffff90"); }
            Poly(x, 0, 1.6, -3.4, 6, 3.4, 6).Fill(dark ? g.A : (Ink)Coral);
            x.Begin().M(0, 6).L(0, 17).Line(dark ? g.B : (Ink)"#ffffff", 1.4);
            void Box(Ink c) { if (dark) Neon(x, g.B, 8, 1.6); else x.Fill(c).Line(Edge, 1.4); }
            x.Begin().Box(-12, 20, 24, 18); Box("#7FDB8E");
            x.Rect(-2.4, 20, 4.8, 18, g.A);
            foreach (int d in new[] { -1, 1 }) { x.Save().Move(d * 12, 19).Turn(d * open * 1.9); x.Begin().Box(d < 0 ? -1 : -12, -5, 13, 6); Box("#a4ebb0"); x.Restore(); }
            x.Restore();
            for (int i = 0; i < 20 && open > 0; i++)
            {
                double z = s - 1.8 - Rnd(i, 1) * 1.2, v = 60 + 60 * Rnd(i, 3);
                if (z < 0 || z > 2.4) continue;
                x.Save().Move(bx + (Rnd(i, 2) - .5) * 150 * z * .9, by + 18 - v * z + 62 * z * z).Turn(i + z * 3); x.Alpha *= Cl(2.4 - z);
                Ink c = dark ? (i % 2 == 0 ? g.B : g.A) : (i % 4) switch { 0 => g.B, 1 => g.A, 2 => Sun, _ => Coral };
                if (i % 3 != 0) Leaf(x, 4.6, c, dark ? "#000000" : Edge); else Flower(x, dark, 0, 0, 4.6, c, dark ? g.A : (Ink)"#ffb347");
                x.Restore();
            }
            x.Restore();
        }

        public override void Behind(Pinsel x, SkinFrame g)
        {
            bool dark = g.Dark;
            if (!g.Notch)
            {
                int n = Math.Max(2, (int)Math.Round(g.W / (24 + 6 * g.Page)));
                double r = Math.Min(g.R.TopLeft, g.H / 2) * .6;
                for (int part = 0; part < 2; part++)   // Grasbüschel
                {
                    x.Begin();
                    for (int i = 0; i < n; i++)
                    {
                        double a = r + i * (g.W - 2 * r) / (n - 1), s = Math.Sin(g.T * 1.6 + i) * 2;
                        foreach (int d in new[] { -1, 0, 1 }) if (d == 0 == (part == 1)) x.M(a + d * 3, 1).L(a + d * 6 + s, -6 - (d == 0 ? 3 : 0) - 3 * Rnd(i, 2));
                    }
                    x.Line(dark ? g.B : part == 0 ? (Ink)"#5cb86a" : "#7FDB8E", dark ? 1.4 : 3);
                }
                int k = 0;
                foreach (var (u, c) in new[] { (.24, Coral), (.42, "#FFF1CF"), (.68, Sun), (.9, Coral) })
                {
                    double a = g.W * u, s = Math.Sin(g.T * 1.5 + k) * 2;
                    x.Begin().M(a, 0).L(a + s, -5).Line(dark ? g.B : (Ink)"#4a9a58", 2.2);
                    Flower(x, dark, a + s, -6.4, 5 + g.Act * .6, dark ? (k % 2 == 1 ? g.B : g.A) : (Ink)c, dark ? g.A : (Ink)"#ffb347");
                    k++;
                }
            }
            if (g.Since < HintTime && g.Page < .5) Gift(x, g);
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Begin().Box(0, 0, g.W, g.H).Fill(Pinsel.Lg(0, 0, 0, g.H, g.Notch ? "#000000" : "#2b6a4c", "#1f5240", "#1b4638"));
            const double s = 34;
            double o = g.T * 5 % (s * 2);
            x.Save(); x.Alpha *= .13;
            for (int j = g.Notch ? 1 : -1; j < g.H / s + 1; j++)
                for (int i = -2; i < g.W / s + 1; i++)
                {
                    if ((i + j) % 2 != 0) continue;
                    x.Save().Move(i * s + o + s / 2, j * s + s / 2).Turn(i % 3 * .6); Leaf(x, 8, "#7FDB8E", "#1f5240"); x.Restore();
                }
            x.Restore();
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            // weiche Wellen statt einer geraden Kante
            int n = g.Circle ? 90 : 170;
            var p = g.Rim(g.Circle ? 1.6 : 2.4, n);
            int waves = Math.Max(5, (int)Math.Round(g.Length / (46 + 18 * g.Page)));
            double amp = g.Circle ? 1 : 1.8 + .5 * g.Page, l = g.Circle ? 4 : 7 + 3 * g.Page;
            x.Begin();
            foreach (var q in p) { double d = Math.Sin(q.U * Tau * waves + g.T * 1.1) * amp; x.L(q.X + q.Nx * d, q.Y + q.Ny * d); }
            if (g.Closed) x.Z();
            if (g.Dark) x.Glow(g.A, g.Circle ? 6 : 10, () => x.Line(g.A, 2.4)); else x.Line(Edge, l + 3.4).Line(g.A, l);
            if (g.Mini || g.Page > .98 || g.Notch) return;
            x.Save().Move(52, -1).Turn(-.07); x.Alpha *= 1 - g.Page;   // Schildchen mit Blatt
            x.Begin().Round(-23, -11, 46, 21, 10.5); if (g.Dark) Neon(x, g.B, 8, 1.6); else x.Fill(g.B).Line(Edge, 1.8);
            x.Save().Move(-6, 0).Turn(.1); Leaf(x, 5.4, g.Dark ? g.B : g.A, g.Dark ? "#000000" : Edge); x.Restore();
            for (int i = 0; i < 2; i++) x.Begin().Arc(7 + i * 7, 0, 1.9).Fill(g.Dark ? g.B : g.A);
            x.Restore();
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            const int n = 12;
            double s = w / 4.2, rx = 5.2 * s, ry = Math.Min(4.6 * s, m * .24);
            for (int i = 0; i < n; i++)
            {
                double f = Cl(p * n - i);
                x.Save().Turn(-Math.PI / 2 + (i + .5) * Tau / n).Begin().Oval(m, 0, rx, ry);
                if (k.Dark) { x.Fill(f > 0 ? ((Ink)k.A).Fade(.19) : "#000000"); x.Glow(k.A, f > 0 ? 5 * s : 0, () => x.Line(f > 0 ? k.A : ((Ink)k.B).Fade(.4), 1.5 * s)); }
                else { x.Fill(Edge); x.Begin().Oval(m, 0, rx * .82, ry * .78).Fill(f > 0 ? k.A : (Ink)"#4d9463"); }
                x.Restore();
            }
        }

        static void Tree(Pinsel x, GameLook k, double cx, double y, double s)
        {
            if (k.Dark)
            {
                Neon(x.Begin().Box(cx - s * .09, y - s * .5, s * .18, s * .5), k.A, 5, 1.2);
                x.Begin(); foreach (var (a, b, r) in new[] { (0.0, -.85, .36), (-.27, -.62, .3), (.27, -.62, .3) }) x.Oval(cx + a * s, y + b * s, r * s, r * s);
                Neon(x, k.B, 7, 1.3);
                return;
            }
            x.Rect(cx - s * .09, y - s * .5, s * .18, s * .5, "#8a5f38").Begin();
            foreach (var (a, b, r) in new[] { (0.0, -.85, .36), (-.27, -.62, .3), (.27, -.62, .3), (0, -.55, .3) }) x.Oval(cx + a * s, y + b * s, r * s, r * s);
            x.Fill("#4fae58").Begin();
            foreach (var (a, b, r) in new[] { (-.08, -.94, .16), (-.32, -.68, .13), (.2, -.7, .13) }) x.Oval(cx + a * s, y + b * s, r * s, r * s);
            x.Fill("#86d97e");
        }

        static void House(Pinsel x, GameLook k, double a, double b, double s)
        {
            void Part(Ink c, params double[] v) { for (int i = 0; i < v.Length; i += 2) { v[i] = a + v[i] * s; v[i + 1] = b + v[i + 1] * s; } Poly(x, v); if (k.Dark) Neon(x, k.A, 7, 1.5); else x.Fill(c).Line("#5a3a24", 1.6); }
            Part("#c98a5a", .24, -.9, .4, -.9, .4, -.5, .24, -.5); Part("#FFF1CF", -.55, 0, -.55, -.46, .55, -.46, .55, 0); Part("#e8735c", -.7, -.42, -.42, -.88, .42, -.88, .7, -.42);
            double r = s * .13;
            x.Begin().M(a - r, b).L(a - r, b - s * .32 + r).Arc(a, b - s * .32 + r, r, Math.PI, Tau).L(a + r, b).Z(); if (k.Dark) Neon(x, k.B, 6, 1.4); else x.Fill("#8a5f38");
            foreach (double d in new[] { -.36, .36 }) x.Begin().Arc(a + d * s, b - s * .22, s * .09).Fill(k.Dark ? k.B : (Ink)"#ffd36b");
        }

        static double Hill(double u) => 256 * (.8 - .2 * Math.Exp(-Math.Pow((u - .78) * 3.2, 2)) - .06 * Math.Sin(u * 4));

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            if (k.Dark)
            {
                Still(x, "ac+", y =>
                {
                    Neon(Wave(y, Hill), k.B, 9, 1.8); Tree(y, k, 341, 189, 48); Tree(y, k, 528, 189, 56); House(y, k, 437, 187, 58);
                    Neon(Wave(y, u => 256 * (.9 - .05 * Math.Sin(u * 5 + 1))), k.A, 9, 1.7);
                    for (int i = 0; i < 10; i++) Flower(y, true, 568 * (.07 + i * .095), 243, 5, i % 2 == 1 ? k.A : k.B, i % 2 == 1 ? k.B : k.A);
                });
                return;
            }
            Still(x, "ac/" + top, y => { Sky(y, top, Pinsel.Lg(0, Math.Min(0, top), 0, 150, "#58b9e0", "#a9e2f2", "#d9f3ea")); y.Rect(-4, 143, 576, 120, "#4fb9d6"); });
            foreach (var (a, b, s, q) in new[] { (409.0, 97.0, 20.0, 0.0), (522, 92, 14, 2), (120, 80, 18, 4) }) WindWakerSkin.Cloud(x, a + Math.Sin(t * .2 + q) * 8, b, s, "#ffffffe0");
            for (int i = 0; i < 8; i++) x.Rect((Rnd(i, 1) * 568 + t * 6) % 568, 256 * (.59 + .02 * (i % 4)), 16, 1.8, "#ffffffa0");
            Still(x, "acb/", y =>
            {
                Wave(y, u => 256 * (.7 - .05 * Math.Sin(u * Math.PI))).Fill("#fff8e4"); Wave(y, u => 256 * (.72 - .05 * Math.Sin(u * Math.PI))).Fill("#f0d9a0");
                Wave(y, Hill).Fill("#7ccf72"); Tree(y, k, 341, 184, 48); Tree(y, k, 528, 184, 56); House(y, k, 437, 184, 58);
                Wave(y, u => 256 * (.88 - .05 * Math.Sin(u * 5 + 1))).Fill("#5fbb60");
                for (int i = 0; i < 13; i++) Flower(y, false, 568 * (.05 + i * .076), 256 * (.93 + .04 * Rnd(i, 2)), 5, new Ink[] { "#FFF1CF", Coral, "#FFD36B" }[i % 3], "#ffb347");
            });
            double bx = 341, by = 74 + Math.Sin(t * 1.2) * 3;   // Ballon mit Paket
            x.Begin().M(bx, by + 10).L(bx, by + 24).Line("#ffffff", 1.3);
            x.Begin().Oval(bx, by, 9, 11).Fill(Coral);
            x.Rect(bx - 7, by + 23, 14, 11, "#7FDB8E").Rect(bx - 1.6, by + 23, 3.2, 11, "#FFF1CF");
        }
    }
}
