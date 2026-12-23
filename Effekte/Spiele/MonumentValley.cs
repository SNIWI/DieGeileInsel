using System;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Monument Valley: wie aus Papier gefaltet, Klötze mit drei Farbflächen. Bei einem Hinweis wachsen unter der Island Bögen und Treppen heraus.</summary>
    public sealed class MonumentSkin : GameSkin
    {
        static readonly FontFamily font = new FontFamily("Corbel, Segoe UI");
        public override FontFamily Font => font;
        public override string Battery => "M 0,-2.4 C 1,-0.4 4.6,0.2 4.6,3.2 L 4.6,12.6 L -4.6,12.6 L -4.6,3.2 C -4.6,0.2 -1,-0.4 0,-2.4 Z";
        public override void BatteryMark(Pinsel x, GameLook look)
        {
            x.Begin().M(-1.8, 13).L(-1.8, 8.8).Arc(0, 8.8, 1.8, Math.PI, Tau).L(1.8, 13).Z().Fill(look.Dark ? "#000000" : "#7c3450");
            x.Rect(-4.6, 3, 9.2, 1.5, "#5AD1C4");
        }
        public override (double, double, double) Cover => (0.56, 0.58, 0.5);

        const string Cream = "#FFE3C4", Teal = "#5AD1C4", TealDark = "#3aa79c";
        static Brush Paper(SkinFrame g) => Pinsel.Lg(0, 0, g.W, g.H, "#5a2a4e", "#3b2450", "#23385a");

        static void Cube(Pinsel x, bool dark, double cx, double cy, double s, Ink o, Ink l, Ink r, double h)
        {
            double a = s * .87;
            void Side(Ink c, params double[] v) { Poly(x, v); if (dark) x.Fill("#040506").Line(c, 1.1); else x.Fill(c); }
            Side(o, cx, cy - s, cx + a, cy - s * .5, cx, cy, cx - a, cy - s * .5);
            Side(l, cx - a, cy - s * .5, cx, cy, cx, cy + h, cx - a, cy + h - s * .5);
            Side(r, cx + a, cy - s * .5, cx, cy, cx, cy + h, cx + a, cy + h - s * .5);
        }

        static Pinsel DomeShape(Pinsel x, double cx, double y, double r) => x.Begin().M(cx - r, y).B(cx - r * 1.15, y - r * .9, cx - r * .3, y - r * 1.1, cx, y - r * 1.9).B(cx + r * .3, y - r * 1.1, cx + r * 1.15, y - r * .9, cx + r, y).Z();

        static void Tower(Pinsel x, bool dark, double cx, double y, double b, double h, Ink c1, Ink c2, Ink d1, Ink d2)
        {
            double r = b * .62;
            if (dark) { Neon(x.Begin().Box(cx - b / 2, y - h, b, h), c1, 6, 1.2); x.Begin().M(cx, y - h).L(cx, y).Line(c1.Fade(.5), .8); Neon(DomeShape(x, cx, y - h, r), d1, 6, 1.2); }
            else
            {
                x.Rect(cx - b / 2, y - h, b / 2, h, c1).Rect(cx, y - h, b / 2, h, c2);
                DomeShape(x, cx, y - h, r).Fill(d1);
                x.Begin().M(cx, y - h).L(cx, y - h - r * 1.9).B(cx + r * .3, y - h - r * 1.1, cx + r * 1.15, y - h - r * .9, cx + r, y - h).Z().Fill(d2);
            }
            Arch(x, cx - b * .32, y - h * .62, b * .2, h * .34).Fill(dark ? d1 : "#5a2a4a");
        }

        /// <summary>Torbogen: oben rund, unten gerade.</summary>
        static Pinsel Arch(Pinsel x, double a, double y, double w, double h, bool start = true)
        {
            if (start) x.Begin();
            double r = Math.Min(w / 2, h);
            return x.M(a, y + h).L(a, y + r).Arc(a + r, y + r, r, Math.PI, Tau).L(a + w, y + h).Z();
        }

        public override void Behind(Pinsel x, SkinFrame g)
        {
            bool dark = g.Dark; double d = 12 + g.Page, u = d * .7, b = g.H, act = g.Act * (1 - g.Page), low = 12 - 4 * g.Page;
            int n = Math.Max(1, (int)Math.Floor((g.W - 70) / 54)); double z = (g.W - 70) / n;
            for (int i = 0; i < n; i++)
            {
                double a = 35 + i * z, q = low + 54 * Pinsel.Ease(Cl(act * 1.7 - Math.Abs(i - (n - 1) / 2.0) / n * 1.3)), arch = q - 9;
                if (dark)
                {
                    Neon(x.Begin().Box(a, b, z, q), g.A, 6, 1.2);
                    if (q > 18) Neon(Arch(x, a + z * .2, b + 9, z * .6, arch), g.B, 6, 1.2);
                    continue;
                }
                x.Rect(a, b, z + .6, q, i % 2 == 1 ? "#FF8F80" : "#f7a08c").Rect(a + z * .86, b, z * .14 + .6, q, "#d8685f").Rect(a, b + q - 3, z + .6, 3, Cream);
                if (q <= 18) continue;
                Arch(x, a + z * .2, b + 9, z * .56, q - 12).Fill("#7c3450");
                x.Save().Clip(); Arch(x, a + z * .32, b + 14, z * .56, q).Fill("#a34d60").Restore();
            }
            double k = Pinsel.Ease(Cl(act * 1.8 - .7)), full = low + 54 * k;
            foreach (int s in new[] { -1, 1 })   // Treppen
                for (int i = 0; i < 6 && g.Page < .5; i++)
                {
                    if (k <= .01 && i > 0) break;
                    double a = s < 0 ? 35 - (i + 1) * 9.5 : g.W - 35 + i * 9.5, y = b + full * i / 6;
                    if (dark) { Neon(x.Begin().Box(a, y, 9.5, b + full - y), g.B, 5, 1.1); continue; }
                    x.Rect(a, y, 9.8, b + full - y, s < 0 ? Teal : TealDark).Rect(a, y, 9.8, 2.6, "#d8fff6");
                }
            if (g.Notch) return;
            Poly(x, 0, 0, u, -u, g.W + u, -u, g.W, 0); if (dark) Neon(x, g.A, 7, 1.4); else x.Fill(Cream);   // Klotz: Oberseite und rechte Seite
            Poly(x, g.W, 0, g.W + u, -u, g.W + u, g.H - u, g.W, g.H); if (dark) Neon(x, g.B, 7, 1.4); else x.Fill("#2f8f86");
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Begin().Box(0, 0, g.W, g.H).Fill(Paper(g));
            double s = g.H / 2;
            for (int i = -1; i < g.W / s + 1; i++)
            {
                double a = .1 + .08 * Math.Sin(g.T * .7 + i * 1.3);
                if (i % 2 != 0) Poly(x, i * s, g.H, (i + 1) * s, 0, (i + 2) * s, g.H).Fill(((Ink)"#FF8F80").Fade(a));
                else Poly(x, i * s, 0, (i + 2) * s, 0, (i + 1) * s, g.H).Fill(((Ink)Teal).Fade(a));
            }
            if (g.Notch) x.Begin().Box(0, 0, g.W, g.H * .7).Fill(Pinsel.Lg(0, 0, 0, g.H * .7, "#000000", "#00000000"));
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            bool dark = g.Dark;
            if (g.Circle)
            {
                x.Use(g.Outline(1.2));
                if (dark) x.Glow(g.A, 6, () => x.Line(g.A, 1.6)); else x.Line("#d8685f", 3);
                if (g.Notch) return;
                double r = g.W / 2 - 1.2;   // rechts unten im Schatten: türkis
                x.Begin().Arc(g.W / 2, g.H / 2, r, -Math.PI / 4, Math.PI * .75).Line(dark ? g.B : (Ink)Teal, dark ? 1.6 : 3);
                return;
            }
            Corners(x, g, new[] { 0, 0, g.W, 0, g.W, g.H, 0, g.H }); if (dark) x.Fill("#000000"); else x.Fill(g.Page > .5 ? Pinsel.Lg(0, 0, 0, g.H, "#29213b", "#3f2b4a", "#452b48") : Paper(g));   // Seite: Farben der Landschaft
            x.Join = PenLineJoin.Miter;
            if (dark) { if (g.Notch) Trace(x, 0, 0, 0, g.H, g.W, g.H, g.W, 0); else x.Begin().Box(1, 1, g.W - 2, g.H - 2); x.Glow(g.A, 9, () => x.Line(g.A, 2)); return; }
            if (!g.Notch) x.Rect(0, 0, g.W, 4, "#FF8F80");
            x.Rect(0, 0, 4, g.H, "#FF8F80").Rect(0, g.H - 4, g.W, 4, "#d8685f").Rect(g.W - 4, 0, 4, g.H, "#d8685f");
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            const int n = 12;
            double s = w / 4.2;
            for (int i = 0; i < n; i++)
            {
                double a = -Math.PI / 2 + i * Tau / n, f = Cl(p * n - i), r = Math.Min(5.4 * s, m * .27) * (f > 0 ? 1 : .86);
                x.Save(); if (f <= 0) x.Alpha *= .5;
                if (f > 0) Cube(x, k.Dark, Math.Cos(a) * m, Math.Sin(a) * m, r, k.Dark ? k.A : (Ink)Cream, k.A, k.B, r);
                else Cube(x, k.Dark, Math.Cos(a) * m, Math.Sin(a) * m, r, k.Dark ? k.A : (Ink)"#7a5a86", k.Dark ? k.A : (Ink)"#5f4272", k.Dark ? k.B : (Ink)"#4a3462", r);
                x.Restore();
            }
        }

        static void Castle(Pinsel x, bool dark, double cx, double cy, double s)
        {
            Ink o = dark ? "#FF8F80" : "#FFE9D2", l = dark ? "#FF8F80" : "#f2917f", r = dark ? Teal : "#c9606a";
            void K(double a, double b, double c, double h) => Cube(x, dark, cx + (a - b) * s * .87, cy + (a + b) * s * .5 - c * s, s, o, l, r, s * h);
            foreach (var (a, b, c, h) in new[] { (-2, -2, 0, 3), (-1, -2, 0, 3), (-2, -1, 0, 3), (0, -2, 1, 4), (-1, -1, 2, 5), (1, -2, 0, 3), (-2, 0, 1, 4), (0, -1, 1, 4), (-1, 0, 1, 4), (-2, 1, 0, 3), (2, -2, -1, 2), (0, 0, 0, 3), (1, -1, 0, 3), (-1, 1, 0, 3) }) K(a, b, c, h);
            for (int i = 0; i < 4; i++) K(1 + i * .5, 1, -.4 - i * .5, 3 - i * .5);
            void T(double a, double b, double c, double z, string d1, string d2) => Tower(x, dark, cx + (a - b) * s * .87, cy + (a + b) * s * .5 - c * s - s * .35, s * .9, s * z, o, dark ? r : "#c9606a", dark ? Teal : d1, d2);
            T(-1, -1, 2, 1.2, Teal, TealDark); T(0, -2, 1, .8, "#FFD27A", "#e0a64a"); T(-2, 0, 1, .8, Teal, TealDark);
        }

        static Pinsel Ridge(Pinsel x, params double[] v) { x.Begin().M(-4, 262); for (int i = 0; i < v.Length; i++) x.L(i * 568.0 / (v.Length - 1), v[i] * 256); return x.L(572, 262).Z(); }

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            double cx = 477, cy = 174 + Math.Sin(t * .8) * 2.5;
            if (k.Dark)
            {
                Still(x, "mv+", y => Neon(Ridge(y, .86, .74, .88, .72, .86, .7, .84), k.A, 8, 1.4));
                x.Save().Move(cx, cy); Still(x, "mvb+", y => Castle(y, true, 0, 0, 16)); x.Restore();
                return;
            }
            Still(x, "mv/" + top, y =>
            {
                Sky(y, top, Pinsel.Lg(0, Math.Min(0, top), 0, 256, "#5d4a86", "#b8688f", "#f59a86", "#ffd2a8"));
                y.Begin().Arc(364, 97, 22).Fill("#ffd9a6");
                Ridge(y, .74, .6, .76, .56, .72, .62, .74).Fill("#c9708f"); Ridge(y, .86, .76, .88, .74, .86, .72, .84).Fill("#8a5590");
            });
            x.Save().Move(cx, cy); Still(x, "mvb/", y => Castle(y, false, 0, 0, 16)); x.Restore();
            double q = cx - 30.6;   // Wasserfall
            x.Rect(q - 4, cy + 20, 8, 90, "#8ff0e6");
            for (int i = 0; i < 5; i++) x.Rect(q - 3 + i % 3 * 2.4, cy + 20 + (t * 46 + i * 31) % 80, 1.6, 12, "#e6fffb");
            x.Begin();   // Vögel
            for (int i = 0; i < 4; i++) { double a = 284 + (t * 9 + i * 37) % 284, b = 87 + i * 7, f = 3 * Math.Sin(t * 5 + i); x.M(a - 6, b - f).L(a, b).L(a + 6, b - f); }
            x.Line("#ffffffc0", 1.8);
        }
    }
}
