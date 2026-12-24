using System;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Persona 5: Rot, Schwarz und Weiß, schiefe Schrift, Rasterpunkte. Bei einem Hinweis schießen Zacken hinter der Island hervor.</summary>
    public sealed class PersonaSkin : GameSkin
    {
        public override FontStyle Slant => FontStyles.Italic;
        public override double Wider => 1.04;
        public override string Battery => "M .4,-2 L 2.2,2.8 L 7.2,2.6 L 3.4,6 L 5.4,11.8 L .2,8.6 L -4.8,12 L -3.2,6.4 L -7.2,3.4 L -2,3 Z";
        public override Ink BatteryLine(GameLook look, bool full) => "#ffffffd0";
        public override (double, double, double) Cover => (0.66, 0.62, 0.55);

        /// <summary>Zacken rund um die Form. ring = nur der Saum außen, die Mitte bleibt frei.</summary>
        static void Shards(Pinsel x, SkinFrame g, double amp, int seed, double dx, double dy, bool ring = false)
        {
            g.Rim(0, 4);
            int n = Math.Max(20, (int)Math.Round(g.Length / 84) * 4);
            var p = g.Rim(0, n);
            x.Begin();
            for (int i = 0; i < n; i++)
            {
                double big = Rnd(i, seed) > .8 ? 1.7 : 1;
                double d = i % 2 == 1 ? 1.5 + 2 * Rnd(i, seed + 4) : amp * (.4 + .6 * Rnd(i, seed)) * big * (p[i].Ny < -.4 ? .52 : Math.Abs(p[i].Nx) > .5 ? .5 : .8);
                double sk = (Rnd(i, seed + 7) - .5) * amp * .8;
                x.L(p[i].X + dx + p[i].Nx * d + p[i].Ny * sk, p[i].Y + dy + p[i].Ny * d - p[i].Nx * sk);
            }
            x.Z();
            if (!ring) return;
            for (int i = n - 1; i >= 0; i--) x.L(p[i].X, p[i].Y);
            x.Z();
        }

        public override void Behind(Pinsel x, SkinFrame g)
        {
            int f = (int)Math.Floor(g.T * (g.Act > .05 ? 9 : 3.5)) % 4;   // springt wie ein Daumenkino
            double m = 1 - .25 * g.Page, act = g.Act;
            x.Join = PenLineJoin.Miter;
            if (g.Dark)
            {
                Shards(x, g, (9 + 27 * act) * m, 11 + f, 3, 3);
                x.Glow(g.A, 8, () => x.Fill("#000000").Line(g.A, 1.8));
                if (act > .05) { Shards(x, g, (4 + 15 * act) * m, 31 + f, -3, -2); x.Fill("#000000").Line("#ffffff", 1.3); }
                return;
            }
            Shards(x, g, (11 + 31 * act) * m, 11 + f, 5, 5); x.Fill("#0a0a0c");
            Shards(x, g, (10 + 29 * act) * m, 11 + f, 1, 1); x.Fill("#E8192E");
            Shards(x, g, (4 + 15 * act) * m, 31 + f, -2, -1); x.Fill("#ffffff");
        }

        static void Dots(Pinsel x, double x0, double y0, double x1, double y1, double st, Func<double, double, double> size, Ink c)
        {
            x.Begin();
            int i = 0;
            for (double a = 0; x0 + a <= x1; a += st / 2, i++)
                for (double b = i % 2 * st / 2; y0 + b <= y1; b += st)
                {
                    double r = size(x0 + a, y0 + b);
                    if (r > .35) { r = Math.Min(r, st * .62); x.Oval(x0 + a, y0 + b, r, r); }
                }
            x.Fill(c);
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Rect(0, 0, g.W, g.H, g.Notch ? "#000000" : "#0b0b0d");
            if (g.Circle) return;
            x.Begin();
            for (int i = -2; i < g.W / 26; i++) { double a = i * 26 + g.T * 8 % 26; x.M(a, g.H).L(a + 9, g.H).L(a + 9 + g.H * .6, 0).L(a + g.H * .6, 0).Z(); }
            x.Fill("#ffffff0d");
            Dots(x, g.W * .55, 0, g.W, g.H, 9, (a, b) => 4.6 * Cl((a - g.W * .55) / (g.W * .45)) * Cl(.25 + b / g.H), "#C9162999");
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            x.Join = PenLineJoin.Miter;
            if (g.Mini)
            {
                int f = (int)Math.Floor(g.T * 3.5) % 4;
                if (g.Dark) { Shards(x, g, 6 + 12 * g.Act, 17 + f, 1, 1, true); x.Glow(g.A, 6, () => x.Fill("#000000").Line(g.A, 1.6)); }
                else { Shards(x, g, 9 + 14 * g.Act, 17 + f, 3, 3, true); x.Fill("#0a0a0c"); Shards(x, g, 8 + 14 * g.Act, 17 + f, 0, 0, true); x.Fill("#E8192E"); }
                x.Use(g.Outline(1.4)).Line("#ffffff", g.Dark ? 1.6 : 2.8);
                return;
            }
            if (g.Dark) { x.Use(g.Outline(1.4)); x.Glow("#ffffff", 5 + 8 * g.Act, () => x.Line("#ffffff", 2)); return; }
            x.Use(g.Outline(1.6)).Line("#ffffff", 3.2);
            x.Use(g.Outline(5.4)).Line("#E8192E", 1.8);
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            w *= 1.5; m -= w * .12;
            x.Cap = PenLineCap.Flat;
            x.Begin().Arc(0, 0, m).Line("#ffffff1c", w);
            if (p <= .003) return;
            double a = -Math.PI / 2 + Tau * p, s = w / 7;
            x.Begin().Arc(0, 0, m, -Math.PI / 2, a);
            if (k.Dark) x.Glow(k.A, w * 1.2, () => x.Line(k.A, w)); else x.Line(k.A, w);
            x.Save().Turn(a).Move(m, 0).Scale(s, s);
            x.Begin().M(-6, -1.5).L(7, -3.5).L(5, 2.5).L(-5, 2).Z().Fill("#ffffff").Restore();
        }

        static readonly double[] city = { 0, 196, 26, 196, 30, 164, 66, 158, 70, 200, 96, 200, 100, 146, 122, 122, 142, 146, 146, 206, 196, 212, 200, 178, 236, 172, 240, 216, 330, 214, 334, 186, 372, 192, 376, 212, 402, 212, 406, 150, 424, 150, 430, 104, 436, 150, 456, 150, 460, 200, 492, 196, 496, 160, 540, 152, 544, 190, 568, 190 };
        static Pinsel City(Pinsel x)
        {
            x.Begin().M(-4, 262);
            for (int i = 0; i < city.Length; i += 2) x.L(city[i], city[i + 1]);
            return x.L(572, 262).Z();
        }
        static readonly (double X, double Y)[] windows = { (108, 158), (128, 158), (108, 176), (414, 164), (438, 164), (414, 182), (40, 176), (54, 176), (506, 170), (522, 170), (522, 186), (212, 190), (346, 200), (128, 192), (438, 200) };

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            if (k.Dark)
            {
                Still(x, "p5+", y => { y.Join = PenLineJoin.Miter; City(y).Fill("#030405"); y.Glow("#ffffff", 8, () => y.Line("#ffffff", 1.6)); });
                return;
            }
            Sky(x, top, Pinsel.Lg(0, 0, 568, 256, "#8E0F1C", "#D3182B", "#F0283C"));
            double high = 256 - top, lean = high * .51;
            x.Begin();
            for (int i = -2; i < 7; i++) { double a = -90 + i * 110 + t * 9 % 110; x.M(a, 256).L(a + 46, 256).L(a + 46 + lean, top).L(a + lean, top).Z(); }
            x.Fill("#00000030");
            x.Save().Move(452, 126).Turn(Math.Sin(t * .5) * .05);
            foreach (var (r, f) in new[] { (50.0, "#0b0b0d"), (42, "#ffffff"), (32, "#D3182B") })
            {
                x.Begin();
                for (int i = 0; i < 20; i++) { double a = i / 20.0 * Tau, q = i % 2 == 1 ? r * .62 : r * (.9 + .35 * Rnd(i, 3)); x.L(Math.Cos(a) * q, Math.Sin(a) * q); }
                x.Z().Fill(f);
            }
            x.Restore();
            Still(x, "p5", y =>
            {
                Dots(y, 0, 90, 568, 256, 13, (a, b) => 6.4 * Cl((b - 104) / 150) * (1 - .55 * Cl((a - 120) / 420)), "#0b0b0d");
                City(y).Fill("#0b0b0d");
            });
            for (int i = 0; i < windows.Length; i++) if (Math.Sin(t * .7 + i * 2.3) > -.75) x.Rect(windows[i].X, windows[i].Y, 7, 8, "#ffffff");
        }
    }
}
