using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Celeste: Schneehaube, Eiszapfen und Kristalle. Bei einem Hinweis zischt ein Dash im Zickzack unter der Island durch und lässt Nachbilder zurück.</summary>
    public sealed class CelesteSkin : GameSkin
    {
        static readonly FontFamily font = new FontFamily("Trebuchet MS, Segoe UI");
        public override FontFamily Font => font;
        public override double Wider => 1.03;
        public override string Battery => "M -4.6,1.2 L -2.4,1 L -3.4,-2.2 L 0,-0.6 L 3.4,-2.2 L 2.4,1 L 4.6,1.2 C 7.6,3.4 5.8,8.4 3.2,10.8 C 2,11.8 1,12.4 0,12.6 C -1,12.4 -2,11.8 -3.2,10.8 C -5.8,8.4 -7.6,3.4 -4.6,1.2 Z";
        public override Ink BatteryLine(GameLook look, bool full) => look.Dark ? look.B : full ? "#8f1f49" : look.A;
        public override void BatteryMark(Pinsel x, GameLook look)
        {
            foreach (var (a, b) in new[] { (-3.0, 4.6), (3, 4.6), (0, 6.4), (-1.8, 9), (1.8, 9) }) x.Rect(a - .5, b - .7, 1, 1.5, "#FFE9A8");
            Poly(x, -4.6, 1.2, -2.4, 1, -3.4, -2.2, 0, -.6, 3.4, -2.2, 2.4, 1, 4.6, 1.2, 1.6, 2, 0, 3.4, -1.6, 2).Fill("#5BC46A");
        }
        public override double HintTime => 2.6;
        public override (double, double, double) Cover => (0.6, 0.6, 0.54);

        const string Snow = "#fbfeff";

        static void Crystal(Pinsel x, bool dark, double cx, double cy, double l, double b, double a, int side, Ink c1, Ink c2)
        {
            x.Save().Move(cx, cy).Scale(side, 1).Turn(a);
            if (dark) { Poly(x, 0, b, l * .7, b * .8, l, 0, l * .7, -b * .6, 0, -b); Neon(x, c1, 6, 1.2); x.Begin().M(0, 0).L(l, 0).Line(c1.Fade(.56), .8); }
            else
            {
                Poly(x, 0, b, l * .7, b * .8, l, 0, 0, 0).Fill(c1); Poly(x, 0, -b, l * .7, -b * .6, l, 0, 0, 0).Fill(c2);
                Trace(x, 0, b, l * .7, b * .8, l, 0, l * .7, -b * .6, 0, -b).Line("#3d7fa8", .8);
            }
            x.Restore();
        }

        internal static void Berry(Pinsel x, bool dark, double s)
        {
            x.Save().Scale(s, s).Begin().M(0, -4).B(7, -7, 8, 1, 4, 5).B(2, 7.6, 0, 8.4, 0, 8.4).B(0, 8.4, -2, 7.6, -4, 5).B(-8, 1, -7, -7, 0, -4).Z();
            x.Fill("#FF5C93").Line(dark ? "#A5E8FF" : "#8f1f49", .9);
            foreach (var (a, b) in new[] { (-2.6, -.6), (2.6, -.6), (0, 1.8), (-2, 4), (2, 4) }) x.Rect(a - .5, b - .7, 1, 1.5, "#FFE9A8");
            Poly(x, 0, -3, -5, -3.6, -2.4, -5.4, -3, -8, 0, -6.2, 3, -8, 2.4, -5.4, 5, -3.6).Fill("#5BC46A");
            x.Restore();
        }

        static void Dash(Pinsel x, SkinFrame g)
        {
            double h = g.H, w = g.W, s = g.Since, all = 0;
            var z = new[] { new Point(-4, h + 60), new Point(w * .3, h + 60), new Point(w * .42, h + 26), new Point(w * .7, h + 26), new Point(w * .8, h + 58), new Point(w * 1.03, h + 58) };
            var sum = new double[z.Length];
            for (int i = 1; i < z.Length; i++) sum[i] = all += (z[i] - z[i - 1]).Length;
            double head = Cl(s / 1.1) * all, fade = 1 - Cl((s - 1.2) / 1.2);
            Point At(double d) { int i = 1; while (i < z.Length - 1 && sum[i] < d) i++; return z[i - 1] + (z[i] - z[i - 1]) * Cl((d - sum[i - 1]) / (sum[i] - sum[i - 1])); }
            x.Save(); x.Alpha *= fade; x.Join = PenLineJoin.Miter;
            x.Begin().M(z[0].X, z[0].Y);
            for (int i = 1; i < z.Length && sum[i] < head; i++) x.L(z[i].X, z[i].Y);
            var q = At(head);
            x.L(q.X, q.Y);
            x.Glow(g.A, 12, () => x.Line(g.A, 7 * Math.Max(.35, fade))).Line("#ffffff", 2.4 * Math.Max(.35, fade));
            for (int i = 1; i < z.Length; i++)   // Ringe an den Ecken
            {
                double u = Cl((s - sum[i] / all * 1.1) / .6);
                if (sum[i] <= head && u < 1) x.Begin().Arc(z[i].X, z[i].Y, 5 + u * 20).Line(((Ink)g.B).Fade(1 - u), 3);
            }
            x.Save().Move(q.X, q.Y + Math.Sin(g.T * 3) * 1.5); Berry(x, g.Dark, 1.35); x.Restore();
            x.Restore();
        }

        public override void Behind(Pinsel x, SkinFrame g)
        {
            double calm = 1 - g.Page;
            if (g.Since < 1.1 && !g.Notch && g.Page < .5)
                for (int i = 4; i > 0; i--)   // Nachbilder der Island
                {
                    x.Save(); x.Alpha *= (1 - g.Since / 1.1) * (.75 - i * .13);
                    Ink c = i % 2 == 1 ? g.A : g.B;
                    x.Begin().Round(-i * 15 * Cl(g.Since / .25), 3, g.W, g.H - 6, g.H / 2).Fill(c.Fade(.31)).Line(c, 2.4).Restore();
                }
            if (g.Since < HintTime && g.Page < .5) Dash(x, g);
            double k = 1 + .3 * g.Page;
            foreach (int s in new[] { -1, 1 })
            {
                if (!(s < 0 ? g.LeftOpen : g.RightOpen)) continue;
                double cx = s < 0 ? 8 : g.W - 8, cy = g.H * (.5 + .3 * g.Page);
                foreach (var (a, l, b, dy) in new[] { (-.75, 34.0, 6.0, -8.0), (-.2, 40, 7, 4), (.42, 32, 6, 18) })
                    if (!g.Notch || dy > 0) Crystal(x, g.Dark, cx, cy + dy * k, l * k * (1 - .38 * g.Page) + g.Act * 4 * calm, b * k * (1 - .2 * g.Page), a, s, g.B, "#e4f8ff");
            }
            int n = (int)Math.Floor(g.W / 26);
            double r = Math.Min(g.R.BottomLeft, g.H / 2) * .7;
            for (int i = 0; i < n; i++)   // Eiszapfen
            {
                double a = r + i * (g.W - 2 * r) / (n - 1), l = 5 + 13 * Rnd(i, 4);
                Poly(x, a - 4.4, g.H - 1, a + 4.4, g.H - 1, a + Rnd(i, 6) * 2 - 1, g.H + l);
                if (g.Dark) Neon(x, g.B, 5, 1.1); else x.Fill(Pinsel.Lg(0, g.H, 0, g.H + l, "#A5E8FF", "#f2fbff")).Line("#5aa6cf", .8);
            }
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Begin().Box(0, 0, g.W, g.H).Fill(Pinsel.Lg(0, 0, 0, g.H, g.Notch ? "#000000" : "#3b2a6a", "#241c4c", "#171335"));
            if (!g.Circle)
            {
                x.Begin().M(0, g.H + 4);
                for (int i = 0; i < 9; i++) x.L(i * g.W / 8, g.H * (i % 2 == 1 ? .42 + .2 * Rnd(i, 3) : .86));
                x.L(g.W, g.H + 4).Z().Fill("#4a3a8680");
            }
            for (int i = 0; i < 14; i++) x.Rect(Frac(Rnd(i, 1) - g.T * 9 * (1 + Rnd(i, 3)) / g.W) * g.W, (Rnd(i, 2) * g.H + g.T * 10) % g.H, 1.8, 1.8, "#ffffff50");
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            bool dark = g.Dark; double k = g.Circle ? .7 : 1 + .4 * g.Page;
            x.Use(g.Outline(1.2));
            if (!dark) x.Line("#1b3c5e", g.Circle ? 4 : 5);
            x.Glow(g.B, dark ? 10 : 0, () => x.Line(g.B, dark ? 2 : g.Circle ? 2 : 3));
            if (g.Notch) return;
            // Schneehaube: oben entlang, von der linken bis zur rechten Rundung
            const int n = 400;
            var p = g.Rim(1.2, n);
            double r = Math.Min(g.R.TopLeft, g.H / 2), all = g.Length, turn = (g.Circle ? .8 : 1.02) * r, flat = g.W - 2 * r;
            int from = -(int)Math.Round(turn / all * n), to = (int)Math.Round((flat + turn) / all * n), m = to - from;
            if (m < 8) return;
            RimPoint P(int i) => p[((from + i) % n + n) % n];
            double E(int i) => Math.Pow(Math.Max(0, Math.Sin(Math.PI * i / m)), .35);
            void Cap(double more)
            {
                x.Begin();
                for (int i = 0; i <= m; i++) { var q = P(i); double d = (4.5 + 4 * Pinsel.Noise(i / (double)n, 2)) * E(i) * k; x.L(q.X + q.Nx * d, q.Y + q.Ny * d); }
                for (int i = m; i >= 0; i--) { var q = P(i); double s = i * all / n / 7, d = -((3 + 4.5 * Math.Abs(Math.Sin(s)) * (.4 + .6 * Rnd((int)Math.Floor(s / Math.PI), 2))) * E(i) * k + more); x.L(q.X + q.Nx * d, q.Y + q.Ny * d); }
                x.Z();
            }
            if (dark) { Cap(0); x.Fill("#000000"); x.Glow("#ffffff", 6, () => x.Line("#eaf8ff", 1.4)); }
            else { Cap(1.6 * k); x.Fill("#8fc4e6"); Cap(0); x.Fill(Snow); }
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            double s = w / 4.2;
            Bow(x, m, 1).Line(k.Dark ? "#16303a" : "#4d4488", 7 * s);
            Bow(x, m + 4.4 * s, 1).Line(k.Dark ? ((Ink)k.B).Fade(.63) : k.B, 1.6 * s);
            const int n = 12;   // Spur wird zum Kopf hin breiter und heller
            for (int i = 0; i < n && p > .002; i++) Bow(x, m, p / n * 1.12, -Math.PI / 2 + i * p / n * Tau).Line(((Ink)k.A).Fade(.35 + .65 * i / n), (2 + 6.0 * i / n) * s);
            double a = -Math.PI / 2 + p * Tau;
            x.Save().Move(Math.Cos(a) * m, Math.Sin(a) * m).Turn(a + Math.PI / 2);
            Poly(x, 9 * s, 0, 0, -5.4 * s, -6 * s, 0, 0, 5.4 * s); x.Glow(k.A, 8 * s, () => x.Fill("#ffffff").Line(k.A, 1.6 * s));
            x.Restore();
        }

        static Pinsel Peak(Pinsel x, params double[] v) { x.Begin().M(-4, 262); for (int i = 0; i < v.Length; i += 2) x.L(v[i] * 568, v[i + 1] * 256); return x.L(572, 262).Z(); }
        static readonly double[] back = { 0, .6, .12, .46, .24, .6, .4, .4, .5, .52, .56, .4, .655, .24, .74, .42, .84, .36, 1, .54 };
        static readonly double[] cap = { 331.7, 92.2, 372, 61.4, 406.7, 94.7, 391.9, 88.3, 381.7, 102.4, 366.4, 87, 349.3, 102.4 };

        static void Flake(Pinsel x, double cx, double cy, double r, double a, Ink c, double w)
        {
            x.Begin();
            for (int i = 0; i < 3; i++) { double z = a + i * Math.PI / 3; x.M(cx + Math.Cos(z) * r, cy + Math.Sin(z) * r).L(cx - Math.Cos(z) * r, cy - Math.Sin(z) * r); }
            x.Line(c, w);
        }

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            double tall = 256 - top;
            if (k.Dark)
            {
                Still(x, "celeste+", y =>
                {
                    y.Save().Move(0, 30); Neon(Peak(y, back), k.B, 10, 1.8); Neon(Poly(y, cap), "#eaf8ff", 9, 1.5); y.Restore();   // tiefer, damit die Uhr frei bleibt
                    Neon(Peak(y, 0, .78, .2, .7, .36, .8, .55, .68, .7, .78, .86, .66, 1, .74), k.A, 10, 1.7);
                    for (int i = 0; i < 9; i++) { double a = 568 * (.06 + i * .115), s = 30 + 16 * Rnd(i, 6); Poly(y, a - s * .34, 243, a, 243 - s * 1.1, a + s * .34, 243); Neon(y, k.B, 6, 1.2); }
                });
                for (int i = 0; i < 26; i++) Flake(x, Frac(Rnd(i, 8) - t * 14 / 568) * 568, top + (Rnd(i, 9) * tall + t * 20 * (1 + Rnd(i, 4))) % tall, 2 + 2.6 * Rnd(i, 7), t + i, i % 4 != 0 ? k.B : k.A, 1);
                return;
            }
            Sky(x, top, Pinsel.Lg(0, Math.Min(0, top), 0, 256, "#1b1647", "#3a2c78", "#6a4a9c", "#a06aa8"));
            for (int i = 0; i < 40; i++) x.Begin().Arc(Rnd(i, 1) * 568, top + Rnd(i, 2) * (tall - 128), .7 + Rnd(i, 3)).Fill(((Ink)"#ffffff").Fade(.4 + .5 * Math.Abs(Math.Sin(t + i))));
            for (int j = 0; j < 2; j++)   // Polarlicht
            {
                x.Begin();
                for (int i = 0; i <= 40; i++) x.L(i * 14.2, 51 + j * 23 + 13 * Math.Sin(i * .24 + t * .35 + j * 2));
                for (int i = 40; i >= 0; i--) x.L(i * 14.2, 84 + j * 23 + 17 * Math.Sin(i * .22 + t * .35 + j * 2 + .6));
                x.Z().Fill(Pinsel.Lg(0, 0, 568, 0, "#A5E8FF00", j == 1 ? "#FF5C9355" : "#A5E8FF55", "#A5E8FF00"));
            }
            Still(x, "celeste/", y =>
            {
                y.Begin().Arc(528, 95, 17).Fill("#ffffff30"); y.Begin().Arc(528, 95, 12).Fill("#fdf6ff");
                Peak(y, back).Fill(Pinsel.Lg(284, 0, 568, 0, "#5a7fc0", "#34418a"));
                y.Save().Clip(); Poly(y, 372, 61.4, 318, 102.4, 272.6, 138, 318, 256, 363.5, 153.6).Fill("#8fb4e6").Restore();
                Poly(y, cap).Fill(Snow);
                Peak(y, 0, .74, .2, .64, .36, .74, .55, .62, .7, .72, .86, .6, 1, .68).Fill("#8da6dc");
                for (int i = 0; i < 13; i++)
                {
                    double a = 568 * (.04 + i * .078), b = 256 * (.78 + .07 * Rnd(i, 5)), s = 20 + 18 * Rnd(i, 6);
                    for (int j = 0; j < 3; j++)
                    {
                        Poly(y, a - s * (.2 + j * .1), b - s * (.62 - j * .28), a, b - s * (1.1 - j * .26), a + s * (.2 + j * .1), b - s * (.62 - j * .28)).Fill("#23305f");
                        Poly(y, a - s * .1, b - s * (.92 - j * .26), a, b - s * (1.1 - j * .26), a + s * .1, b - s * (.92 - j * .26)).Fill("#dbe8fb");
                    }
                }
                Wave(y, u => 220 + 6 * Math.Sin(u * 9 + 1)).Fill("#b3c6ee");
            });
            x.Begin();
            for (int i = 0; i < 46; i++) { double r = .8 + 1.5 * Rnd(i, 7); x.Oval(Frac(Rnd(i, 8) - t * 14 * (1 + Rnd(i, 4)) / 568) * 568, top + (Rnd(i, 9) * tall + t * 22 * (1 + Rnd(i, 4))) % tall, r, r); }
            x.Fill("#ffffffd0");
        }
    }
}
