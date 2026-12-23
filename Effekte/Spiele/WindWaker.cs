using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>The Wind Waker: helles Meer mit Schaumkämmen, ein Seil als Rand. Bei einem Hinweis rollt eine große Welle hinter der Island durch, dazu Windlinien mit Kringeln.</summary>
    public sealed class WindWakerSkin : GameSkin
    {
        public override string Battery => "M 0,12.4 C -8,9 -8.4,1.4 -5,-0.6 C -3,-2.4 3,-2.4 5,-0.6 C 8.4,1.4 8,9 0,12.4 Z";
        public override Color BatteryFill(GameLook look) => look.B;
        public override Ink BatteryLine(GameLook look, bool full) => look.Dark ? look.B : (Ink)"#a8701c";
        public override void BatteryMark(Pinsel x, GameLook look)
        {
            x.Begin();
            foreach (double a in new[] { -3.6, 0, 3.6 }) x.M(0, 11.6).L(a, .6);
            x.Line(look.Dark ? "#000000" : "#a8701c", .9);
        }
        public override double HintTime => 3.4;
        public override (double, double, double) Cover => (0.62, 0.62, 0.52);

        /// <summary>Farben des Wassers (dunkel, hell, Schaum), der Pille und des Seils je Welt.</summary>
        static string[] SeaOf(GameLook k) => k.Place?.Sea ?? new[] { "#1f6fd0", "#35A7FF", "#8fd3ff" };
        static string[] InnerOf(GameLook k) => k.Place?.Inner ?? new[] { "#134a87", "#0f3d74", "#0b2f5e" };
        static string[] RopeOf(GameLook k) => k.Place?.Rope ?? new[] { "#6e4413", k.Style.B, "#a8701c" };

        /// <summary>Windlinie, die in einem Kringel endet; k = 0 bis 1 zieht sie durch.</summary>
        static void Wind(Pinsel x, double px, double py, double len, double r, double k, Ink c, double w = 2.6)
        {
            var p = new List<Point>();
            for (int i = 0; i <= 30; i++) p.Add(new Point(px + i / 30.0 * len, py + Math.Sin(i / 6.0) * 3 * (1 - i / 30.0)));
            for (int i = 1; i <= 44; i++) { double a = Math.PI / 2 - i / 44.0 * Tau * 1.45, q = r * (1 - i / 44.0 * .82); p.Add(new Point(px + len + Math.Cos(a) * q, py - r + Math.Sin(a) * q)); }
            int from = (int)Math.Floor(Cl(k * 2 - 1) * p.Count), to = (int)Math.Ceiling(Cl(k * 2) * p.Count);
            if (to - from < 2) return;
            x.Begin();
            for (int i = from; i < to; i++) x.L(p[i].X, p[i].Y);
            x.Line(c, w);
        }

        /// <summary>Trickfilm-Wasser mit spitzen Kämmen, läuft an den Enden aus. ub = Stelle der großen Welle, hb = ihre Höhe, deep = so weit reicht es nach unten.</summary>
        static void Water(Pinsel x, GameLook look, double a, double b, double y0, double yb, double k, double t, Ink c, Ink foam, double ub = -9, double hb = 0, double deep = 4)
        {
            const int n = 90;
            var top = new Point[n + 1];
            for (int i = 0; i <= n; i++)
            {
                double u = i / (double)n, e = Math.Pow(Math.Sin(Math.PI * u) + 1e-6, .4), px = a + u * (b - a), v = 1 - Math.Abs(Math.Sin(px / 15 + t * 1.5)), d = (u - ub) * (b - a) / 78;
                top[i] = new Point(px, yb - (yb - y0 + v * k) * e - (hb > 0 ? hb * Math.Exp(-d * d) * e : 0));
            }
            x.Begin();
            foreach (var q in top) x.L(q.X, q.Y);
            for (int i = n; i >= 0; i -= 3) { double u = i / (double)n, px = a + u * (b - a); x.L(px, yb + (deep + 2.4 * Math.Sin(px / 17 - t)) * Math.Pow(Math.Sin(Math.PI * u) + 1e-6, .5)); }
            x.Z().Fill(look.Dark ? "#02060c" : c);
            if (look.Dark) x.Line(foam.Fade(.38), 1.2);
            x.Begin();
            foreach (var q in top) x.L(q.X, q.Y);
            if (look.Dark) x.Glow(foam, 7, () => x.Line(foam, 1.8)); else x.Line(foam, 2.6);
        }

        static void Boat(Pinsel x, GameLook k, double cx, double cy, double s, double r)
        {
            x.Save().Move(cx, cy).Turn(r).Scale(s, s);
            void Part(Ink c) { if (k.Dark) x.Fill("#000000").Line(k.B, 1.1); else x.Fill(c).Line("#5a2a10", .8); }
            x.Begin().M(1, -13).B(8, -11, 9, -5, 8, -2).L(1, -2).Z(); Part(k.B);
            x.Begin().M(-9, 0).L(10, 0).B(8, 5, 6, 6, 3, 6).L(-4, 6).B(-7, 6, -9, 3, -9, 0).Z(); Part("#c9573a");
            x.Restore();
        }

        public override void Behind(Pinsel x, SkinFrame g)
        {
            bool dark = g.Dark;
            double a = g.LeftOpen ? -20 : -6, b = g.W + (g.RightOpen ? 20 : 6), yb = g.H + 10 + 6 * g.Page, u = -9, hb = 0;
            if (g.Since < HintTime) { u = -.15 + g.Since / HintTime * 1.3; hb = g.Notch ? 0 : 37; }
            Water(x, g.Look, a, b, g.H * (.52 + .32 * g.Page), yb, 9, g.T, SeaOf(g.Look)[0], dark ? g.A : (Ink)SeaOf(g.Look)[2], u, hb, (14 + g.Act * 16) * (1 - g.Page) + 3 * g.Page);
            if (u > 0 && u < 1 && !g.Notch)   // Schaumkringel auf dem Kamm
            {
                double cx = a + u * (b - a) + 7, cy = -3;
                x.Begin();
                for (int i = 0; i <= 30; i++) { double q = -2.4 + i / 30.0 * Tau * 1.25, r = 7 * (1 - i / 30.0 * .8); x.L(cx + Math.Cos(q) * r, cy + Math.Sin(q) * r); }
                x.Line(dark ? g.A : (Ink)"#ffffff", 2.6);
            }
            if (g.Act < .02 || g.Page > .5) return;
            double K(double q) => Frac(g.T * .42 + q);
            x.Save(); x.Alpha *= g.Act;
            Wind(x, -6, g.H + 48, g.W * .42, 10, K(0), dark ? g.B : (Ink)"#ffffffe0");
            Wind(x, g.W * .38, g.H + 66, g.W * .4, 12, K(.35), dark ? g.A : (Ink)"#ffffffc0", 2.2);
            Wind(x, g.W * .62, g.H + 44, g.W * .3, 8, K(.7), dark ? g.B : (Ink)"#ffffffd0", 2.2);
            x.Restore();
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            var deep = InnerOf(g.Look);
            x.Rect(0, 0, g.W, g.H, deep[0]);
            foreach (var (c, y, s, v) in new[] { (deep[1], .42, 0.0, .5), (deep[2], .7, 2, -.7) })
            {
                x.Begin().M(0, g.H + 4);
                for (int i = 0; i <= 40; i++) { double u = i / 40.0; x.L(u * g.W, g.H * y + 5 * Math.Sin(u * Tau * 2.2 + g.T * v + s)); }
                x.L(g.W, g.H + 4).Z().Fill(c);
            }
            if (g.Notch) x.Begin().Box(0, 0, g.W, g.H * .7).Fill(Pinsel.Lg(0, 0, 0, g.H * .7, "#000000", "#00000000"));
            else if (!g.Circle) x.Begin().Round(26, 9, g.W * .34, 5, 2.5).Round(34 + g.W * .34, 9, 16, 5, 2.5).Fill("#ffffff18");
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            double l = g.Circle ? 3.6 : 5.6 + 1.4 * g.Page, at = g.Dark ? 1.2 : l * .3;
            var rope = RopeOf(g.Look);
            x.Use(g.Outline(at));
            if (g.Dark) x.Glow(g.A, 10, () => x.Line(g.A, 2)); else x.Line(rope[0], l + 2).Line(rope[1], l);
            g.Rim(at, 4);
            int n = Math.Max(16, (int)Math.Round(g.Length / (g.Circle ? 7 : 9 + 2 * g.Page)));
            double q = l * .42;
            x.Begin();
            foreach (var p in g.Rim(at, n)) x.M(p.X - p.Nx * q + p.Ny * 2.6, p.Y - p.Ny * q - p.Nx * 2.6).L(p.X + p.Nx * q - p.Ny * 2.6, p.Y + p.Ny * q + p.Nx * 2.6);   // gedrehtes Seil
            x.Line(g.Dark ? ((Ink)g.B).Fade(.75) : rope[2], g.Circle ? 1.1 : 1.5);
            if (g.Mini) return;
            double o = 14, big = g.Page;
            Water(x, g.Look, g.LeftOpen ? -o : -4, g.W + (g.RightOpen ? o : 4), g.H - 1 - big, g.H + 8 + 6 * big, 6, -g.T * 1.1 + 2, g.Dark ? g.A : (Ink)SeaOf(g.Look)[1], g.Dark ? g.B : (Ink)"#ffffff", -9, 0, (7 + g.Act * 7) * (1 - big) + 2 * big);
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            double s = w / 4.2;
            Bow(x, m, 1).Line(k.Dark ? "#0e2a48" : "#0a2850", 8 * s);
            if (p > .002) { Bow(x, m, p).Line(k.Dark ? k.A : (Ink)"#ffffff", (k.Dark ? 3 : 8) * s); if (!k.Dark) Bow(x, m, p).Line(k.A, 5 * s); }
            double a = -Math.PI / 2 + p * Tau;
            x.Save().Turn(a);   // Kompassnadel
            Poly(x, m - 7 * s, 0, m + 6 * s, -6 * s, m + 6 * s, 6 * s);
            if (k.Dark) x.Glow(k.B, 7 * s, () => x.Fill(k.B)); else x.Fill(k.B).Line("#6e4413", 1.2 * s);
            x.Restore();
        }

        static void Isle(Pinsel x, double cx, double y, double s, Ink c1, Ink c2)
        {
            x.Begin().M(cx - s, y).B(cx - s * .8, y - s * .5, cx - s * .6, y - s * .6, cx - s * .3, y - s * .7).L(cx + s * .4, y - s * .66).B(cx + s * .7, y - s * .5, cx + s * .8, y - s * .3, cx + s, y).Z().Fill(c2);
            x.Begin().Oval(cx + s * .03, y - s * .68, s * .52, s * .24).Fill(c1);
        }

        internal static void Cloud(Pinsel x, double cx, double cy, double s, Ink c)
        {
            x.Begin();
            foreach (var (a, b, r) in new[] { (0, 0, .5), (-.6, .14, .36), (.6, .12, .38), (.2, -.22, .4) }) x.Oval(cx + a * s, cy + b * s, r * s, r * s);
            x.Box(cx - s * .9, cy + s * .12, s * 1.8, s * .36).Fill(c);
        }

        static double Sea(double u, double y, double t, double v, double s, double k) => y - (1 - Math.Abs(Math.Sin(u * Tau * 3.4 + t * v + s))) * k;

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            if (k.Dark)
            {
                foreach (var (a, b, r) in new[] { (443.0, 92.0, 17.0), (352, 77, 11) })
                {
                    x.Begin().M(a - 70, b + r).L(a, b + r);
                    for (int i = 0; i <= 30; i++) { double z = Math.PI / 2 - i / 30.0 * Tau * 1.4, q = r * (1 - i / 30.0 * .8); x.L(a + Math.Cos(z) * q, b + Math.Sin(z) * q); }
                    x.Glow(k.B, 8, () => x.Line(k.B, 1.8));
                }
                foreach (var (y, s, v, c) in new[] { (169.0, 0.0, .8, k.A), (200, 2, -.6, k.A), (225, 4, .7, k.B) }) Neon(Wave(x, u => Sea(u, y, t, v, s, 9)), c, 9, 1.8);
                Boat(x, k, 432, 184 + Math.Sin(t * 1.4) * 3, 1.9, Math.Sin(t * 1.4 + 1) * .07);
                return;
            }
            Still(x, "ww/" + top, y =>
            {
                Sky(y, top, Pinsel.Lg(0, Math.Min(0, top), 0, 160, "#3fa9e8", "#7dd2fa", "#b9ebff"));
                Isle(y, 352, 159, 34, "#6cc04a", "#b98a55"); Isle(y, 488, 161, 56, "#5cb13f", "#a97845");
                foreach (var (a, s) in new[] { (477.0, 26.0), (511, 20) })   // Palmen
                {
                    y.Begin().M(a, 128).Q(a + 4, 128 - s * .6, a + 2, 128 - s).Line("#7a4e24", 3);
                    for (int i = 0; i < 5; i++) { y.Save().Move(a + 2, 128 - s).Turn(-2.9 + i * .68); y.Begin().M(0, 0).Q(7.5, -4.5, 15, 0).Q(7.5, 4.5, 0, 0).Z().Fill("#3f9a35").Restore(); }
                }
            });
            foreach (var (a, b, s, v) in new[] { (358.0, 92.0, 27.0, 5.0), (540, 108, 20, 4), (96, 70, 24, 6) })
            {
                double q = a + Math.Sin(t * .2 + a) * v;
                Cloud(x, q, b, s, "#ffffff");
                x.Begin();
                for (int i = 0; i <= 26; i++) { double z = 1.2 + i / 26.0 * Tau * 1.2, r = s * .36 * (1 - i / 26.0 * .78); x.L(q + Math.Cos(z) * r + s * .12, b - s * .08 + Math.Sin(z) * r); }
                x.Line("#8fd3f5", 3);
            }
            foreach (var (c, y, s, v, h) in new[] { ("#1a6fd6", 154.0, 0.0, .8, 5.0), ("#2b8bee", 179, 2, -.6, 7), ("#35A7FF", 210, 4, .7, 8) }) Wave(x, u => Sea(u, y, t, v, s, h)).Fill(c).Line("#ffffffd0", 2.4);
            Boat(x, k, 420, 184 + Math.Sin(t * 1.4) * 3, 1.9, Math.Sin(t * 1.4 + 1) * .07);
        }
    }
}
