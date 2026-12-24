using System;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Cuphead: ein Trickfilm aus den 1930ern mit Filmstreifen, Tuscherand, Körnung und Kratzern. Bei einem Hinweis öffnet sich eine Kreisblende.</summary>
    public sealed class CupheadSkin : GameSkin
    {
        static readonly FontFamily font = new FontFamily("Georgia, Segoe UI");
        public override FontFamily Font => font;
        public override double Wider => 1.04;
        public override string Battery => "M -3.6,-2 L 3.6,-2 A 1.6,1.6 0 0 1 5.2,-0.4 L 5.2,11 A 1.6,1.6 0 0 1 3.6,12.6 L -3.6,12.6 A 1.6,1.6 0 0 1 -5.2,11 L -5.2,-0.4 A 1.6,1.6 0 0 1 -3.6,-2 Z";
        public override void BatteryMark(Pinsel x, GameLook look) => Poly(x, 0, 1, 3, 5.3, 0, 9.6, -3, 5.3).Fill(look.Dark ? "#000000" : "#F2553D");
        public override bool Grows => true;
        public override double GrowTime => 0.95;
        public override double HintTime => 4.7;
        public override (double, double, double) Cover => (0.66, 0.66, 0.6);

        static void Holes(Pinsel x, double a, double b, double y, double off, Ink c, bool line, double w = 10, double h = 7, double st = 18)
        {
            x.Begin();
            for (double q = a + Frac(off / st) * st; q < b - w + 1; q += st) x.Round(q, y, w, h, 2);
            if (line) x.Line(c, 1.1); else x.Fill(c);
        }

        static void Rays(Pinsel x, double cx, double cy, double r, int n, double a, Ink c, double sy = 1)
        {
            x.Begin();
            for (int i = 0; i < n; i++) { double q = a + i * Tau / n, z = q + Math.PI / n; x.M(cx, cy).L(cx + Math.Cos(q) * r, cy + Math.Sin(q) * r * sy).L(cx + Math.Cos(z) * r, cy + Math.Sin(z) * r * sy).Z(); }
            x.Fill(c);
        }

        public override void Behind(Pinsel x, SkinFrame g)
        {
            bool dark = g.Dark;
            double e = g.Notch ? 15 : 15 - 4 * g.Page, ol = g.LeftOpen ? 28 - 18 * g.Page : 6, or = g.RightOpen ? 28 - 18 * g.Page : 6;
            double off = g.T * 16 + (g.Since < HintTime ? 612 * Pinsel.Ease(Cl(g.Since / HintTime)) : 0), a = -ol, b = g.W + or, act = g.Act * (1 - g.Page);
            if (act > .02)   // Sonne aus Papier dahinter
            {
                double k = .6 + .4 * act, cy = g.H / 2 + 26;
                x.Save(); x.Alpha *= act;
                x.Begin();
                for (int i = 0; i < 120; i++) { double q = i / 120.0 * Tau, z = (1 + .022 * Math.Sin(q * 36)) * k; x.L(g.W / 2 + Math.Cos(q) * (g.W / 2 + 34) * z, cy + Math.Sin(q) * 64 * z); }
                x.Z();
                var shape = x.Shape;
                x.Fill(dark ? "#000000" : "#F8E9C2");
                x.Save().Clip();
                Rays(x, g.W / 2, cy, g.W * .7, 18, g.T * .5, dark ? ((Ink)g.B).Fade(.38) : g.B, .42);
                x.Restore();
                x.Use(shape).Line(dark ? g.B : (Ink)"#1d1510", dark ? 1.6 : 3).Restore();
            }
            double y0 = g.Notch ? -8 : -e;
            x.Begin().Round(a, y0, b - a, g.H + e - y0, 5).Fill(dark ? "#000000" : "#1d1510").Line(dark ? ((Ink)g.A).Fade(.63) : "#0c0806", 1.4);
            x.Save().Begin().Box(a + 2, y0, b - a - 4, g.H + e - y0).Clip();
            Ink hole = dark ? g.A : (Ink)"#F0DFB4";
            if (!g.Notch) Holes(x, a - 18, b + 18, -e + 3.4, off, hole, dark);
            Holes(x, a - 18, b + 18, g.H + e - 10.4, off, hole, dark);
            x.Restore();
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Rect(0, 0, g.W, g.H, g.Notch ? "#0c0806" : "#2b1d14");
            if (!g.Notch) Rays(x, g.W / 2, g.H * 1.1, g.W * .75, 16, g.T * .12, "#46301f");
            x.Begin().Box(0, 0, g.W, g.H).Fill(Pinsel.Lg(0, 0, g.W, 0, "#140c08d0", "#140c0800", "#140c0800", "#140c08d0"));
            int f = (int)Math.Floor(g.T * 12);
            for (int i = 0; i < 16; i++) x.Rect(Rnd(i, f) * g.W, Rnd(i, f + 3) * g.H, 1.2, 1.2 + Rnd(i, f + 5) * 1.6, "#F8E9C240");
            if (Rnd(f, 9) > .4) x.Rect(Rnd(f / 5, 2) * g.W, 0, 1, g.H, "#F8E9C222");
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            if (g.Grow < 1 && !g.Mini && g.Page < .5)   // Kreisblende über dem Inhalt
            {
                double k = Pinsel.Ease(Cl((g.Grow - .06) / .9)), r = Math.Max(1, k * g.W * .56), cx = g.W / 2, cy = g.H / 2;
                x.Save().Use(g.Outline(0)).Clip();
                x.Begin().Box(-9, -9, g.W + 18, g.H + 18).M(cx + r, cy).Arc(cx, cy, r, 0, -Math.PI).Arc(cx, cy, r, -Math.PI, -Tau + .002).Z().Fill("#000000");
                x.Begin().Arc(cx, cy, r + 1.5).Line(g.A, 3).Restore();
            }
            int f = (int)Math.Floor(g.T * 7) % 3;
            double s = g.Circle ? .62 : 1, z = g.Dark ? 1 : 1.4 * s;
            var p = g.Rim(z, g.Circle ? 80 : 160);
            double Q(RimPoint q, double n) => (Pinsel.Noise(q.U, n + f * 1.7) - .5) * 2.2;
            if (g.Dark) { x.Band(p, q => 1 + Q(q, 1), q => -1 + Q(q, 1), g.Closed); x.Glow(g.A, 8, () => x.Fill(g.A)); return; }
            x.Band(p, q => (4.6 + Q(q, 1)) * s, q => (-4.4 + Q(q, 2)) * s, g.Closed).Fill("#1d1510");
            x.Band(p, q => (2.8 + Q(q, 3) * .7) * s, q => (-2.6 + Q(q, 4) * .7) * s, g.Closed).Fill(g.A);
            if (!g.Circle) x.Use(g.Outline(8.4)).Line(((Ink)g.B).Fade(.75), 1.3);
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            double s = w / 4.2;
            x.Cap = PenLineCap.Flat;
            Bow(x, m, 1).Line(k.Dark ? "#2a2620" : "#120b07", 8 * s);
            Bow(x, m, 1).Line(k.Dark ? ((Ink)k.A).Fade(.63) : k.A, (k.Dark ? 1.4 : 4.4) * s);
            if (p > .002) { Bow(x, m, p); x.Glow(k.B, (k.Dark ? 7 : 0) * s, () => x.Line(k.B, 4.6 * s)); }
            x.Begin();
            for (int i = 0; i < 4; i++) { double q = i * Tau / 4; x.M(Math.Cos(q) * (m - 7 * s), Math.Sin(q) * (m - 7 * s)).L(Math.Cos(q) * (m - 4 * s), Math.Sin(q) * (m - 4 * s)); }
            x.Line(((Ink)k.A).Fade(.6), 1.4 * s);
            double a = -Math.PI / 2 + p * Tau;   // Zeiger wie im Vorspann
            x.Begin().M(Math.Cos(a) * (m - 7 * s), Math.Sin(a) * (m - 7 * s)).L(Math.Cos(a) * (m + 5 * s), Math.Sin(a) * (m + 5 * s)).Line(k.Dark ? k.A : (Ink)"#1d1510", 2.6 * s);
        }

        static double Hill(double u) => 154 - 22 * Math.Sin(u * 3.4 - .9);

        static void Mill(Pinsel x, GameLook k, double t, bool wings)
        {
            const double mx = 398, my = 141;
            Ink ink = "#3a2a1c";
            x.Save().Move(mx * .22, my * .22).Scale(.78, .78);
            if (!wings)
            {
                if (k.Dark) { Poly(x, mx - 13, my, mx - 8, my - 52, mx, my - 68, mx + 8, my - 52, mx + 13, my); Neon(x, k.A, 8, 1.5); }
                else
                {
                    Poly(x, mx - 13, my, mx - 8, my - 52, mx + 8, my - 52, mx + 13, my).Fill("#efe0bb").Line(ink, 1.8);
                    Poly(x, mx - 11, my - 51, mx, my - 68, mx + 11, my - 51).Fill("#c04a35").Line(ink, 1.8);
                }
                x.Restore();
                return;
            }
            x.Save().Move(mx, my - 50).Turn(t * .5 + .4);
            for (int i = 0; i < 4; i++)
            {
                x.Save().Turn(i * Math.PI / 2).Begin().Round(3, -2, 30, 9, 1);
                if (k.Dark) Neon(x, k.B, 7, 1.4); else { x.Fill("#f8e9c2").Line(ink, 1.5); x.Begin().M(0, -2).L(33, -2).Line(ink, 1.5); }
                x.Restore();
            }
            x.Restore();
            if (!k.Dark) x.Begin().Arc(mx, my - 50, 3).Fill(ink);
            x.Restore();
        }

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            if (k.Dark)
            {
                x.Save(); x.Alpha *= .16; Rays(x, 398, 184, 568, 18, t * .05, k.B); x.Restore();
                Still(x, "cup+" + top, y =>
                {
                    Neon(Wave(y, Hill), k.A, 8, 1.7);
                    Mill(y, k, 0, false);
                    foreach (int s in new[] { 1, -1 })
                        for (int i = 0; i < 4; i++) { double a = (s > 0 ? 0 : 568) + s * (8 + i * 13); y.Begin().M(a, top).B(a, 102, a - s * i * 5, 179, a - s * i * 8, 256); y.Glow(k.B, 7, () => y.Line(k.B, 1.6)); }
                });
                Mill(x, k, t, true);
                return;
            }
            Sky(x, top, Pinsel.Lg(0, Math.Min(0, top), 0, 256, "#e9c98a", "#f2dca8", "#e0a96c"));
            Rays(x, 352, 159, 600, 20, t * .05, "#fff3cf60");
            Still(x, "cup/", y =>
            {
                foreach (var (c, f) in new (string, Func<double, double>)[] { ("#a9b487", Hill), ("#7f9668", u => 174 + 16 * Math.Sin(u * 6 + 2.6)), ("#5b7850", u => 205 + 10 * Math.Sin(u * 7 + 4)) }) Wave(y, f).Fill(c).Line("#3a2a1c", 1.8);
                Mill(y, k, 0, false);
            });
            Mill(x, k, t, true);
            Still(x, "cupv/" + top, y =>
            {
                void Side(double a, double b)
                {
                    int d = b > a ? 1 : -1;
                    y.Begin().M(a, top).L(b, top).B(b - 6 * d, 102, (a + b) / 2, 179, (a + b) / 2 + 6 * d, 260).L(a, 260).Z().Fill(Pinsel.Lg(a, 0, b, 0, "#7c1a18", "#c23a2e", "#8f211d", "#bf3529", "#6e1413")).Line("#2c0b09", 2);
                }
                Side(-2, 66); Side(570, 510);
                y.Begin().M(0, top);
                for (int i = 0; i < 8; i++) { double a = i * 71; y.L(a, top + 12).Q(a + 35.5, top + 32, a + 71, top + 12); }
                y.L(568, top).Z().Fill("#a82a24");
                y.Begin();
                for (int i = 0; i < 8; i++) { double a = i * 71; y.M(a, top + 12).Q(a + 35.5, top + 32, a + 71, top + 12); }
                y.Line("#F0C766", 2.6);
            });
            int g = (int)Math.Floor(t * 12);
            for (int i = 0; i < 30; i++) x.Rect(Rnd(i, g) * 568, Rnd(i, g + 3) * 256, 1.4, 1.4, "#2c1a1050");
        }
    }
}
