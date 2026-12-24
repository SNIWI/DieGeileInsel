using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Hades: Unterwelt in Tusche und Glut, mit Mäander-Rand und Lorbeer. Bei einem Hinweis schlagen Flammen hoch, und der Lorbeer glüht auf.</summary>
    public sealed class HadesSkin : GameSkin
    {
        static readonly FontFamily font = new FontFamily("Constantia, Georgia, Segoe UI");
        public override FontFamily Font => font;
        public override double Wider => 1.02;
        public override string Battery => "M -3.4,-2 L 3.4,-2 L 3,-0.2 L 2.2,1 C 7.6,3.4 6,9.4 2.4,11.4 L 3,12.6 L -3,12.6 L -2.4,11.4 C -6,9.4 -7.6,3.4 -2.2,1 L -3,-0.2 Z";
        public override void BatteryMark(Pinsel x, GameLook look) => Trace(x, -6, 4.6, -3, 6.4, 0, 4.6, 3, 6.4, 6, 4.6).Line("#3d0a12", 1.1);
        public override (double, double, double) Cover => (0.6, 0.6, 0.5);

        /// <summary>Flammenzunge nach oben, Höhe s.</summary>
        static Pinsel Tongue(Pinsel x, double cx, double cy, double s, double t, int i)
        {
            double w = Math.Sin(t * 6 + i * 2.1) * s * .16, b = s * .34;
            return x.M(cx - b, cy).B(cx - b * 1.5, cy - s * .4, cx - b * .2 + w * .4, cy - s * .5, cx + w, cy - s).B(cx + b * .5 + w * .6, cy - s * .62, cx + b * 1.6, cy - s * .36, cx + b, cy).Z();
        }

        static void Leaf(Pinsel x, double cx, double cy, double a, double l, Ink c, Ink rim, double b = .3)
        {
            x.Save().Move(cx, cy).Turn(a);
            x.Begin().M(0, 0).Q(l * .5, -l * b * 1.5, l, 0).Q(l * .5, l * b * 1.5, 0, 0).Z().Fill(c).Line(rim, .9);
            x.Begin().M(0, 0).L(l * .8, 0).Line(rim, .9).Restore();
        }

        static Ink Mix(string a, string b, double k)
        {
            Color p = ((Ink)a).C, q = ((Ink)b).C;
            byte M(byte u, byte v) => (byte)(u + (v - u) * Math.Round(Cl(k) * 12) / 12);
            return Color.FromRgb(M(p.R, q.R), M(p.G, q.G), M(p.B, q.B));
        }

        public override void Behind(Pinsel x, SkinFrame g)
        {
            bool dark = g.Dark; double act = g.Act * (1 - g.Page), r = Math.Min(g.R.BottomLeft, g.H / 2);
            if (!g.Notch)   // Flammen hinter der Oberkante
            {
                int n = (int)Math.Round(g.W / (20 + 6 * g.Page));
                foreach (var (k, c) in dark ? new (double, Ink)[] { (1, g.A), (.55, "#FFC46B") } : new (double, Ink)[] { (1.14, "#3d0a12"), (1, g.A), (.58, "#FFC46B") })
                {
                    x.Begin();
                    for (int i = 0; i < n; i++)
                    {
                        double u = (i + .5) / n, z = (9 + act * 9 * (.55 + .45 * Math.Sin(u * Math.PI))) * (.62 + .38 * Math.Abs(Math.Sin(g.T * 3.2 + i * 1.9)));
                        Tongue(x, r * .5 + u * (g.W - r), 4, z * k, g.T, i);
                    }
                    x.Fill(dark ? c.Fade(.85) : c);
                }
            }
            if (act > .02)   // Feuerschein unter der Island
            {
                x.Save(); x.Alpha *= act;
                x.Begin().Oval(g.W / 2, g.H, g.W * .46, 34 + 4 * Math.Sin(g.T * 5)).Fill(Halo(g.W / 2, g.H, 1, "#FF6A2B00", "#FF6A2B00"));
                for (int i = 0; i < 9; i++) { double z = Frac(g.T * .5 + Rnd(i, 3)), a = g.W * (.08 + .84 * Rnd(i, 5)) + Math.Sin(g.T * 2 + i) * 8, s = (1 - z) * 3.4; x.Begin().Arc(a, g.H + 46 - 46 * z, s); x.Glow(g.A, 7, () => x.Fill(i % 3 == 0 ? "#FFC46B" : (Ink)g.A)); }
                x.Restore();
            }
            foreach (int s in new[] { -1, 1 })   // Lorbeer um die unteren Ecken
            {
                if (!(s < 0 ? g.LeftOpen : g.RightOpen)) continue;
                double m = r + 9; int n = g.Page > .5 ? 0 : 7;
                x.Save().Move(s < 0 ? r : g.W - r, g.H - r).Scale(s, 1); x.Alpha *= 1 - g.Page;
                double from = g.Notch ? -.1 : -.95;
                x.Begin().Arc(0, 0, m, from, 1.35).Line(dark ? g.B : (Ink)"#6a4a1c", 2.2);
                for (int i = 0; i < n; i++)
                {
                    double a = 1.25 - i * .33, k = Cl(act * 2.6 - i * .24);
                    if (a < from) break;
                    Ink c = dark ? (k > .5 ? g.A : g.B) : Mix("#8c6a2e", "#FFB24A", k);
                    foreach (int d in new[] { 1, -1 }) Leaf(x, Math.Cos(a) * m, Math.Sin(a) * m, a - Math.PI / 2 + d * .62, d > 0 ? 15 : 12, dark ? "#0a0308" : c, dark ? c : "#3d2408");
                }
                x.Restore();
            }
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Begin().Box(0, 0, g.W, g.H).Fill(Pinsel.Lg(0, 0, 0, g.H, g.Notch ? "#000000" : "#1c0d2b", "#2a1038", "#4a1226"));
            double k = Math.Round(g.Act * 8) / 8;
            x.Begin().Box(0, 0, g.W, g.H).Fill(Halo(g.W / 2, g.H * 1.3, g.W * .6, k > .5 ? "#FF6A2B70" : "#FF6A2B50", "#FF6A2B00"));
            for (int i = 0; i < 9; i++) { double u = Frac(g.T * (.1 + .1 * Rnd(i, 2)) + Rnd(i, 3)); x.Rect(Rnd(i, 4) * g.W + Math.Sin(g.T + i) * 6, g.H * (1 - u), 1.8, 1.8, ((Ink)"#FFC46B").Fade(.5 * (1 - u))); }
        }

        /// <summary>Mäander entlang des Rands zwischen den Tiefen a und b.</summary>
        static Pinsel Meander(Pinsel x, SkinFrame g, double a, double b, double step)
        {
            const int n = 720;
            var p = g.Rim(0, n);
            int m = Math.Max(4, (int)Math.Round(g.Length / step));
            void To(double s, double d, bool start)
            {
                int i = (int)Math.Round(s / m * n);
                if (!g.Closed) i = Math.Min(i, n - 1);
                var q = p[i % n]; double z = a + (b - a) * d;
                if (start) x.M(q.X - q.Nx * z, q.Y - q.Ny * z); else x.L(q.X - q.Nx * z, q.Y - q.Ny * z);
            }
            x.Begin();
            for (int i = 0; i < m; i++)
            {
                To(i, 1, true); To(i, 0, false); To(i + .78, 0, false); To(i + .78, .75, false); To(i + .32, .75, false); To(i + .32, .38, false); To(i + .52, .38, false);
                To(i, 1, true); To(i + .5, 1, false); To(i + 1, 1, false);
            }
            return x;
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            x.Use(g.Outline(1.2));
            if (g.Dark) x.Glow(g.A, g.Circle ? 6 : 10, () => x.Line(g.A, g.Circle ? 1.6 : 2));
            else x.Line("#16060c", g.Circle ? 4.4 : 6).Line("#E9A94A", g.Circle ? 2 : 3);
            if (g.Mini) return;
            x.Join = PenLineJoin.Miter; x.Cap = PenLineCap.Flat;
            Meander(x, g, 4.4, 10.8 + 3 * g.Page, 15 + 5 * g.Page);
            if (g.Dark) x.Glow(g.B, 5, () => x.Line(((Ink)g.B).Fade(.85), 1.4)); else x.Line("#1a0710", 3.6).Line("#E9A94A", 1.6);
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            double s = w / 4.2;
            int n = (int)Math.Round(p * 20);
            Bow(x, m, 1).Line(k.Dark ? "#2c1a3a" : "#4a2f14", 6.4 * s);
            foreach (var (z, c) in new (double, Ink)[] { (1, k.A), (.55, "#FFC46B") })
            {
                for (int i = 0; i < n; i++) { x.Save().Turn(i * Tau / 20 + .12).Begin(); Tongue(x, 0, -m, (8 + 2 * Math.Sin(t * 5 + i * 1.7)) * z * s, t, i).Fill(c).Restore(); }
            }
            if (p > .002) { Bow(x, m, p); x.Glow(k.A, 6 * s, () => x.Line(k.Dark ? k.A : (Ink)"#FFB24A", 4 * s)); }
            Bow(x, m - 4.6 * s, 1).Line(k.Dark ? ((Ink)k.B).Fade(.5) : "#E9A94A", 1.2 * s);
        }

        static void Column(Pinsel x, GameLook k, double a, double y, double b, double h, Ink c1, Ink c2)
        {
            if (k.Dark)
            {
                Neon(x.Begin().Box(a - b * .75, y - h, b * 1.5, b * .4), c1, 6, 1.2); Neon(x.Begin().Box(a - b / 2, y - h + b * .4, b, h - b * .4), c1, 6, 1.2);
                x.Begin(); for (int i = 1; i < 4; i++) x.M(a - b / 2 + i * b / 4, y - h + b * .5).L(a - b / 2 + i * b / 4, y); x.Line(c1.Fade(.44), .8);
                return;
            }
            x.Rect(a - b / 2, y - h, b, h, c1);
            for (int i = 0; i < 3; i++) x.Rect(a - b / 2 + b * .12 + i * b * .3, y - h, b * .13, h, c2);
            x.Rect(a - b * .75, y - h - b * .35, b * 1.5, b * .35, c1).Rect(a - b * .62, y - h, b * 1.24, b * .2, c1);
        }

        static void Bowl(Pinsel x, GameLook k, double a, double b, double s, double t)
        {
            foreach (var (z, c) in new[] { (1.0, "#FF6A2B"), (.56, "#FFD27A") })
            {
                x.Begin();
                for (int i = 0; i < 3; i++) Tongue(x, a + (i - 1) * .5 * s * .7, b - s * .7, s * (i == 1 ? 1.5 : 1.05) * z, t, i);
                x.Glow("#FF6A2B", z == 1 ? 12 : 0, () => x.Fill(c));
            }
            foreach (var v in new[] { new[] { a - s * .7, b - s * .75, a + s * .7, b - s * .75, a + s * .3, b - s * .35, a - s * .3, b - s * .35 }, new[] { a - s * .12, b - s * .35, a + s * .12, b - s * .35, a + s * .3, b + s * .4, a - s * .3, b + s * .4 } })
            {
                Poly(x, v);
                if (k.Dark) Neon(x, k.A, 7, 1.4); else x.Fill("#5c3a1c").Line("#1c0a10", 1.4);
            }
        }

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            double Lava(double u, double y) => y + (k.Dark ? 4 : 3) * Math.Sin(u * Tau * 2 + t * .8 + (k.Dark ? y / 28 : 0));
            if (k.Dark)
            {
                Still(x, "hades+", y => { for (int i = 0; i < 5; i++) Column(y, k, 568 * (.14 + i * .19), 195, 16, 90, k.B, k.B); });
                foreach (double y in new[] { 200.0, 223 }) Neon(Wave(x, u => Lava(u, y)), k.A, 11, 2);
                Bowl(x, k, 457, 215, 24, t); Bowl(x, k, 133, 235, 15, t + 3);
                return;
            }
            Still(x, "hades/" + top, y =>
            {
                Sky(y, top, Pinsel.Lg(0, Math.Min(0, top), 0, 256, "#1d0e33", "#4a1d5e", "#a13a4a", "#e8683a"));
                for (int i = 0; i < 6; i++) Column(y, k, 568 * (.12 + i * .165), 184, 14, 128, "#3c1a4e", "#2a1038");
                y.Rect(0, 42, 568, 9, "#2a1038");
                y.Begin().Box(0, top, 568, 256 - top).Fill(Halo(409, 192, 180, "#FFB24A90", "#FF6A2B00"));
                Column(y, k, 318, 205, 22, 113, "#7a3a5a", "#5a2648"); Column(y, k, 528, 210, 28, 133, "#7a3a5a", "#5a2648");
                Wave(y, u => 195 + 4 * Math.Sin(u * 9)).Fill("#1c0a18");
            });
            Wave(x, u => Lava(u, 210)).Fill(Pinsel.Lg(0, 205, 0, 256, "#FFC46B", "#FF6A2B", "#b52a1c"));
            x.Begin();
            for (int i = 0; i < 9; i++) { double a = (Rnd(i, 2) * 568 + t * 13) % 568, b = 256 * (.86 + .1 * Rnd(i, 3)); x.M(a, b).Q(a + 14, b - 4, a + 30, b); }
            x.Line("#fff0c4c0", 2);
            Poly(x, -4, 262, 0, 220, 102, 215, 170, 243, 216, 260, 341, 260, 386, 238, 454, 225, 568, 220, 572, 262).Fill("#16060f");
            Bowl(x, k, 432, 212, 24, t);
            for (int i = 0; i < 22; i++)   // Glut steigt auf
            {
                double u = Frac(t * (.07 + .08 * Rnd(i, 1)) + Rnd(i, 2));
                x.Begin().Arc(Rnd(i, 3) * 568 + Math.Sin(t + i) * 9, 230 - u * (230 - top) * .9, 1 + 1.3 * Rnd(i, 4)).Fill(((Ink)(i % 3 != 0 ? "#FF9A4A" : "#FFE0A0")).Fade(1 - u));
            }
        }
    }
}
