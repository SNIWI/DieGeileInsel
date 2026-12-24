using System;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Journey: Dünen im Inneren, eine gestickte Kante und rote Stoffbänder, die bei einem Hinweis lang werden und aufleuchten.</summary>
    public sealed class JourneySkin : GameSkin
    {
        static readonly FontFamily font = new FontFamily("Candara, Segoe UI");
        public override FontFamily Font => font;
        public override string Battery => "M 0,-1.8 L 5.4,5.4 L 0,12.6 L -5.4,5.4 Z";
        public override (double, double, double) Cover => (0.56, 0.56, 0.5);

        static Color Mix(string a, string b, double k)
        {
            Color p = ((Ink)a).C, q = ((Ink)b).C;
            byte M(byte u, byte v) => (byte)(u + (v - u) * Math.Round(k * 12) / 12);
            return Color.FromRgb(M(p.R, q.R), M(p.G, q.G), M(p.B, q.B));
        }

        /// <summary>Stoffband im Wind nach links. lit = wie viele Zeichen leuchten (0 bis 1).</summary>
        static void Ribbon(Pinsel x, GameLook k, double x0, double y0, double len, double wide, double t, double phase, double lit, double drop)
        {
            int n = Math.Max(8, (int)Math.Round(len / 7));
            double X(int i) => x0 - len * i / n;
            double Y(int i) { double u = i / (double)n; return y0 + Math.Sin(u * len * .034 - t * 2.9 + phase) * (2 + 9 * u) + drop * u; }
            double W(int i) => wide * (1 - .28 * i / n);
            for (int i = 0; i < n; i++)
            {
                double s = .5 + .5 * Math.Cos(i / (double)n * len * .034 - t * 2.9 + phase);
                x.Begin().M(X(i) + .4, Y(i) - W(i)).L(X(i + 1) - .4, Y(i + 1) - W(i + 1)).L(X(i + 1) - .4, Y(i + 1) + W(i + 1)).L(X(i) + .4, Y(i) + W(i)).Z().Fill(k.Dark ? "#050302" : (Ink)Mix("#8E2418", "#EF5A42", s));
            }
            double e = X(n), f = Y(n), w = W(n);
            x.Begin().M(e, f - w).L(e - 11, f - w * 1.05).L(e - 5, f).L(e - 11, f + w * 1.05).L(e, f + w).Z().Fill(k.Dark ? "#050302" : "#C23B2A");
            x.Begin();
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i <= n; i++) { double b = Y(i) + s * (W(i) - (k.Dark ? 0 : 1.8)); if (i == 0) x.M(X(i), b); else x.L(X(i), b); }
                if (k.Dark) x.L(e - 11, f + s * w * 1.05).L(e - 5, f);
            }
            x.Line(k.Dark ? k.B : (Ink)"#FFC65C", 1.3);
            int m = (int)(len / 23);
            for (int i = 0; i < m; i++)
            {
                double u = (i + .6) / m, on = Cl(lit * m - i), z = wide * 1.05;
                int at = (int)Math.Round(u * n);
                var c = k.Dark || on > .3 ? k.A : ((Ink)"#5e1710").C;
                GameArt.Glyph(x.Dc, k.Style, i * 2 + (int)phase, X(at) - z / 2, Y(at) - z / 2, z, c, x.Alpha * (k.Dark ? .35 + .65 * on : .55 + .45 * on));
            }
        }

        public override void Behind(Pinsel x, SkinFrame g)
        {
            if (g.Page > .98 || g.Notch && g.H < 50) return;
            x.Save(); x.Alpha *= 1 - g.Page;
            double e = Pinsel.Ease(Cl(g.Act));
            Ribbon(x, g.Look, g.W - g.H * .36, g.H - 10, 90 + 150 * e, 9.5, g.T, 0, g.Act * 1.15, 34);
            Ribbon(x, g.Look, g.H * .62, g.H - 7, 56 + 126 * e, 8, g.T, 2, g.Act * 1.15 - .1, 24 + 42 * e);
            x.Restore();
        }

        static readonly (double Phase, double B, double A, string C)[] sand = { (0, 17, 15, "#7a3a1ebf"), (1.9, 11, 11, "#a85a2abf"), (3.6, 6, 8, "#d18a3ebf") };

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Begin().Box(0, 0, g.W, g.H).Fill(Pinsel.Lg(0, 0, 0, g.H, g.Notch ? "#000000" : "#5b2a1b", "#2c130c", "#160906"));
            if (g.Circle) return;
            foreach (var (ph, b, a, c) in sand)
            {
                x.Begin().M(0, g.H);
                for (int i = 0; i <= 40; i++) { double u = i / 40.0, e = Math.Pow(Math.Abs(u - .5) * 2, 3); x.L(u * g.W, g.H - b * .5 - e * a - 3 * Math.Sin(u * 9 + ph + g.T * .12)); }
                x.L(g.W, g.H).Z().Fill(c);
            }
            for (int i = 0; i < 14; i++)   // Sand glitzert
            {
                double z = Math.Sin(g.T * 2.4 + i * 2.1);
                if (z > .1) x.Rect(g.W * Rnd(i, 3), g.H - 3 - 12 * Rnd(i, 5), 1.8, 1.8, ((Ink)"#FFE7A8").Fade(z));
            }
        }

        static Pinsel Diamond(Pinsel x, double cx, double cy, double nx, double ny, double a, double b) =>
            x.M(cx - nx * a, cy - ny * a).L(cx + ny * b, cy - nx * b).L(cx + nx * a, cy + ny * a).L(cx - ny * b, cy + nx * b).Z();

        public override void Rim(Pinsel x, SkinFrame g)
        {
            if (g.Dark) { x.Use(g.Outline(1)); x.Glow(g.B, g.Circle ? 6 : 7, () => x.Line(g.B, 1.6)); }
            else if (g.Circle) { x.Use(g.Outline(1)).Line("#F0B64E", 1.8); return; }
            else
            {
                x.Use(g.Outline(3.4)).Line("#A62E20", 6.8);
                x.Use(g.Outline(.8)).Line("#F0B64E", 1.6);
                x.Use(g.Outline(7)).Line("#F0B64E", 1.1);
            }
            if (g.Circle) return;
            g.Rim(3.6, 4);
            int n = Math.Max(8, (int)Math.Round(g.Length / 13));
            var p = g.Rim(g.Dark ? 6.2 : 3.6, n);
            var calm = new Pinsel(x.Dc) { Alpha = x.Alpha * (g.Dark ? .45 : 1) }.Begin();
            var lit = new Pinsel(x.Dc) { Alpha = x.Alpha }.Begin();
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                bool on = g.Act > .02 && g.Act * 1.25 * n - (i + n / 4) % n > .4;   // das Licht läuft einmal herum
                any |= on;
                Diamond(on ? lit : calm, p[i].X, p[i].Y, p[i].Nx, p[i].Ny, 2.3, 3.4);
            }
            calm.Fill(g.A);
            if (any) lit.Glow(g.A, 7, () => lit.Fill("#FFF0C0"));
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            const int n = 14;
            double s = w / 4.2;
            if (!k.Dark) x.Begin().Arc(0, 0, m).Line("#A62E20", 9.5 * s);
            for (int i = 0; i < n; i++)
            {
                double a = -Math.PI / 2 + (i + .5) / n * Tau, f = Cl(p * n - i), nx = Math.Cos(a), ny = Math.Sin(a);
                Diamond(x.Begin(), nx * m, ny * m, nx, ny, 4.2 * s, 4.6 * s).Fill(k.Dark ? "#2a1b0c" : "#5e1710");
                if (f > .02) x.Glow(k.A, 6 * s, () => x.Fill(((Ink)k.A).Fade(f)));
            }
        }

        static double Dune(int j, double u) => j == 0 ? 170 + 18 * Math.Sin(u * 4.2 + .6) : j == 1 ? 200 + 20 * Math.Sin(u * 3.4 + 2.6) : 228 + 14 * Math.Sin(u * 5 + 4.4);
        static readonly string[,] dunes = { { "#d9833f", "#b8602e" }, { "#b4532c", "#8a3820" }, { "#7e3018", "#4a1a0e" } };
        static readonly string[] crest = { "#FFD98A", "#F0A052", "#C8663A" };

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            if (k.Dark)
            {
                Still(x, "journey+", y =>
                {
                    y.Begin().Arc(448, 130, 30); y.Glow(k.A, 12, () => y.Line(k.A, 2));
                    Wave(y, u => Dune(1, u)).Fill("#030405"); y.Glow(k.B, 10, () => y.Line(k.B, 1.6));
                });
                Ribbon(x, k, 520, 78, 84, 7, t, 0, 1, 10);
                Ribbon(x, k, 540, 42, 84, 7, t, 2, 1, 10);
                return;
            }
            Still(x, "journey/" + top, y =>
            {
                Sky(y, top, Pinsel.Lg(0, Math.Min(0, top), 0, 256, "#3d1511", "#b04a2a", "#f6b65a"));
                y.Begin().Arc(448, 130, 32); y.Glow("#FFE7B0", 40, () => y.Fill("#FFF0C8"));
                for (int j = 0; j < 3; j++)
                {
                    int l = j;
                    Wave(y, u => Dune(l, u)).Fill(Pinsel.Lg(0, 150, 0, 256, dunes[j, 0], dunes[j, 1]));
                    y.Begin();
                    for (int i = 0; i <= 71; i++) y.L(i * 8, Dune(j, i / 71.0));
                    y.Line(crest[j], 1.8);
                    if (j > 0) continue;
                    foreach (var (a, h, w) in new[] { (508.0, 58.0, 14.0), (548, 80, 16), (92, 50, 12) })   // Türme in der Ferne
                    {
                        double b = Dune(0, a / 568) + 6;
                        y.Begin().M(a - w, b).L(a - w + 2, b - h).L(a - w * .2, b - h - 9).L(a + w * .4, b - h + 2).L(a + w, b).Z().Fill("#6b2a18");
                        y.Begin().M(a - 4, b).L(a - 4, b - h * .45).Arc(a, b - h * .45, 4, Math.PI, Tau).L(a + 4, b).Z().Fill("#d9833f");
                    }
                }
            });
            Ribbon(x, k, 520, 80 + Math.Sin(t * .8) * 4, 84, 7, t, 0, 1, 10);
            Ribbon(x, k, 540, 42 + Math.Sin(t * .8 + 2) * 4, 66, 6, t, 2, 1, 10);
            for (int i = 0; i < 34; i++)   // Sand im Wind
            {
                double u = 1 - Frac(t * .12 * (1 + Rnd(i)) + Rnd(i, 2)), a = u * 568, b = 150 + Rnd(i, 6) * 96;
                x.Begin().M(a, b).L(a + 14, b - 1.5).Line(((Ink)"#FFE7B0").Fade(.25 + .5 * Rnd(i, 4)), 1.2);
            }
        }
    }
}
