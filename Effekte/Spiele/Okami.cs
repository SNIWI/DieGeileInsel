using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Ōkami: Tusche auf Papier, ein Kirschzweig über der Island. Bei einem Hinweis zieht ein Pinsel den Rand neu und die Knospen gehen auf.</summary>
    public sealed class OkamiSkin : GameSkin
    {
        static readonly FontFamily font = new FontFamily("Sitka Heading, Sitka Text, Georgia, Segoe UI");
        public override FontFamily Font => font;
        public override double Wider => 1.06;
        public override string Battery => petals;
        public override Ink BatteryLine(GameLook look, bool full) => full ? look.Dark ? "#5c1f38" : "#C2527C" : look.A;
        public override (double, double, double) Cover => (0.56, 0.52, 0.42);

        static readonly string petals = Petals();
        static string Petals()
        {
            var d = "";
            for (int i = 0; i < 5; i++)
            {
                double c = Math.Cos(i * Tau / 5), s = Math.Sin(i * Tau / 5);
                string F(double a, double b) => FormattableString.Invariant($"{a * c - b * s:0.##},{5.4 + a * s + b * c:0.##}");
                d += $"M {F(0, 0)} C {F(-4.2, -2.4)} {F(-3.4, -6.6)} {F(0, -6.1)} C {F(3.4, -6.6)} {F(4.2, -2.4)} {F(0, 0)} Z ";
            }
            return "F1 " + d.Trim();
        }

        static void Blossom(Pinsel x, double px, double py, double r, double turn, Ink c, Ink mid, Ink line)
        {
            x.Save().Move(px, py).Turn(turn);
            for (int i = 0; i < 5; i++)
            {
                x.Save().Turn(i * Tau / 5);
                x.Begin().M(0, 0).B(-r * .75, -r * .35, -r * .55, -r * 1.05, -r * .12, -r).L(0, -r * .82).L(r * .12, -r).B(r * .55, -r * 1.05, r * .75, -r * .35, 0, 0).Z().Fill(c).Line(line, Math.Min(1.1, r * .14));
                x.Restore();
            }
            x.Begin().Arc(0, 0, r * .2).Fill(mid);
            x.Restore();
        }
        static void Blossom(Pinsel x, GameLook k, double px, double py, double r, double turn, bool pale)
        {
            if (k.Dark) x.Glow(k.A, r * .7, () => Blossom(x, px, py, r, turn, "#160a0f", k.A, k.A));
            else Blossom(x, px, py, r, turn, pale ? "#FFC4D8" : "#FF9DBF", "#E2452F", "#B94A72");
        }

        /// <summary>Trockene Pinselstriche, die links und rechts hinter der Island hervorschauen.</summary>
        public override void Behind(Pinsel x, SkinFrame g)
        {
            x.Save(); x.Cap = PenLineCap.Flat;
            double deco = x.Alpha * (1 - g.Page);
            for (int i = 0; i < 17; i++)
            {
                double y = -4 + i * (g.H + 7) / 16, a = -22 * (.3 + .8 * Rnd(i, 3)), b = g.W + 22 * (.2 + .8 * Rnd(i, 6)) * .55;
                x.Alpha = deco * (g.Dark ? .75 : .42 + .4 * Rnd(i, 8));
                x.Begin().M(a, y + 3).Q(g.W / 2, y - 3, b, y + 2 * Rnd(i, 2)).Line(g.Dark ? "#000000" : "#1a1512", 2.5 + 4 * Rnd(i, 4));
            }
            x.Cap = PenLineCap.Round;
            x.Restore();
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Begin().Box(0, 0, g.W, g.H).Fill(Pinsel.Lg(0, 0, 0, g.H, g.Notch ? "#000000" : "#332c26", "#1c1713", "#0f0c0a"));
            if (g.Circle) return;
            for (int pass = 0; pass < 2; pass++)   // Papierfasern
            {
                x.Begin();
                for (int i = 0; i < g.W / 9; i++)
                {
                    if (i % 3 == 0 != (pass == 0)) continue;
                    double a = Rnd(i, 2) * g.W, b = Rnd(i, 3) * g.H, z = Rnd(i, 4) * 3;
                    x.M(a, b).Q(a + 7, b + z, a + 16 * Rnd(i, 5) + 6, b - z);
                }
                x.Line(pass == 0 ? "#0000003a" : "#F2E2BC12", 1);
            }
            foreach (var (u, v, r) in new[] { (.08, .9, 38.0), (.93, .9, 46), (.8, 1, 30) }) x.Begin().Oval(g.W * u, g.H * v, r, r * .36).Fill("#F2E2BC16");
        }

        static readonly (double X, double Y, double R)[] buds = { (-124, -9, 8), (-108, 10, 6.6), (-94, -4, 7), (-66, -19, 8.4), (-48, -2, 7), (-22, 5, 8), (14, 3, 8.4), (4, 24, 6) };

        public override void Rim(Pinsel x, SkinFrame g)
        {
            bool page = g.Page > .5;
            var p = g.Rim(1.5, g.Circle ? 90 : page ? 220 : 170);
            double Thick(double u) => 1.5 + 2.6 * Math.Pow(Math.Max(0, Math.Sin(Cl(u * 1.02) * Math.PI)), .6) * (.55 + .45 * Pinsel.Noise(u, 3));
            bool whole = page || g.Mini;
            double k0 = whole || g.Notch ? 0 : .012, k1 = whole || g.Notch ? 1 : .985, fine = g.Mini ? .8 : 1;
            x.Band(p, q => Thick(q.U) * (g.Dark ? .4 : .6) * fine, q => -Thick(q.U) * (g.Dark ? .4 : .75) * fine, g.Closed, k0, k1);
            x.Glow(g.B, g.Dark ? 7 : 0, () => x.Fill(g.Dark ? g.B : (Ink)"#EFDDB2"));
            if (g.Mini) { if (g.Act > .02) Ink(x, g, p); return; }
            if (!g.Dark && !page && g.Closed)   // zum Ende hin wird der Pinsel trocken
                for (int j = 0; j < 3; j++)
                {
                    x.Begin();
                    for (int i = (int)(p.Count * (.8 + .05 * j)); i < p.Count * .985; i++) { double d = (j - 1) * 1.3; x.L(p[i].X + p[i].Nx * d, p[i].Y + p[i].Ny * d); }
                    x.Line("#1c1713", .8);
                }
            if (g.Act > .02 && !page) Ink(x, g, p);
            if (page || g.Notch || g.W < 260 || g.Deco < .02) return;

            // Kirschzweig, wächst aus der rechten oberen Ecke
            x.Save(); x.Alpha *= g.Deco * (1 - g.Page);
            double sw = Math.Sin(g.T * 1.1) * .012;
            x.Move(g.W, 0).Turn(sw);
            Ink bark = g.Dark ? "#8a7446" : "#3a2a20";
            x.Begin().M(4, 46).B(6, 24, -10, 8, -34, 1).B(-62, -7, -92, 2, -124, -9).Line(bark, 4.4);
            x.Begin().M(-34, 1).B(-44, -8, -52, -15, -66, -18).M(-80, -3).B(-90, 6, -98, 9, -108, 9).M(1, 28).B(10, 20, 14, 14, 15, 4).Line(bark, 2.6);
            for (int i = 0; i < buds.Length; i++)
            {
                var (a, b, r) = buds[i];
                double open = Cl(g.Act * 8.5 - i * .8);
                if (open < .05) x.Begin().Arc(a, b, 3.1).Fill(g.Dark ? "#000000" : (Ink)g.A).Line(g.A, 1.2);
                else Blossom(x, g.Look, a, b, r * (.45 + .55 * open) * 1.12, i + sw * 20, i % 3 == 0);
            }
            x.Restore();
        }

        /// <summary>Der Pinsel läuft einmal herum und zieht den Rand in Kirschblüte nach.</summary>
        static void Ink(Pinsel x, SkinFrame g, List<RimPoint> p)
        {
            double run = Pinsel.Ease(Cl(g.Act * 1.05)), fine = g.Mini ? .8 : 1;
            x.Band(p, q => (1 + 1.6 * Pinsel.Noise(q.U, 1)) * fine, q => (-1 - 2 * Pinsel.Noise(q.U, 6)) * fine, g.Closed, 0, Math.Min(.999, run));
            x.Glow(g.A, 10 * fine, () => x.Fill(g.A));
            if (run >= .985 || g.Mini) return;
            var q0 = p[(int)(run * p.Count) % p.Count];
            x.Save().Move(q0.X, q0.Y).Turn(Math.Atan2(q0.Ny, q0.Nx) + .5);
            x.Begin().M(13, 0).L(44, 0).Line("#A8713F", 4);
            x.Begin().M(15, -5).Q(4, -6, -3, 0).Q(4, 6, 15, 5).Z().Fill("#17110e");
            x.Begin().M(5, -4.6).Q(0, -3, -3, 0).Q(0, 3, 5, 4.6).Z().Fill(g.A);
            x.Restore();
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            x.Begin().Arc(0, 0, m).Line("#F2E2BC2c", w * .5);
            if (p <= .003) return;
            double to = Math.Min(p, .98), s = w / 4.2;
            var c = new List<RimPoint>();
            for (int i = 0; i <= 90; i++) { double a = -Math.PI / 2 + i / 90.0 * Tau; c.Add(new RimPoint { X = Math.Cos(a) * m, Y = Math.Sin(a) * m, Nx = Math.Cos(a), Ny = Math.Sin(a), U = i / 90.0 }); }
            double Thick(double u) => Math.Max(.5, .8 + 3.4 * Math.Sin(Cl(u / Math.Max(p, .08)) * 2.7 + .25) * (.7 + .3 * Pinsel.Noise(u, 2))) * s;
            x.Band(c, q => Thick(q.U) * .9, q => -Thick(q.U), false, 0, to);
            x.Glow(k.B, k.Dark ? 7 : 0, () => x.Fill(k.Dark ? k.B : (Ink)"#EFDDB2"));
            double end = -Math.PI / 2 + Tau * to;
            Blossom(x, k, Math.Cos(end) * m, Math.Sin(end) * m, 7.4 * s, end, false);
        }

        static double Hill(int j, double u) => j == 0
            ? 216 - 58 * Math.Exp(-Math.Pow((u - .72) / .13, 2)) - 34 * Math.Exp(-Math.Pow((u - .5) / .09, 2)) - 26 * Math.Exp(-Math.Pow((u - .1) / .12, 2))
            : 232 - 30 * Math.Exp(-Math.Pow((u - .9) / .16, 2)) - 22 * Math.Exp(-Math.Pow((u - .28) / .15, 2));

        static readonly (double X, double Y, double R)[] tree = { (446, 176, 10), (460, 186, 8), (472, 172, 9), (490, 184, 8), (506, 170, 10), (520, 146, 11), (532, 158, 8), (512, 152, 8), (538, 182, 10), (552, 204, 9), (452, 214, 9), (466, 204, 8), (482, 196, 8), (548, 228, 9) };

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            if (k.Dark)
            {
                Still(x, "okami+", y =>
                {
                    y.Begin().Arc(470, 124, 27); y.Glow(k.A, 10, () => y.Line(k.A, 2));
                    Wave(y, u => Hill(0, u)).Fill("#030405"); y.Glow(k.B, 10, () => y.Line(k.B, 1.6));
                    int i = 0;
                    foreach (var (a, b) in new[] { (430, 212), (468, 188), (500, 204), (532, 180), (552, 212) }) Blossom(y, k, a, b, 9, i++, false);
                });
                return;
            }
            Still(x, "okami/" + top, y =>
            {
                Sky(y, top, Pinsel.Lg(0, Math.Min(0, top), 0, 256, "#2a221c", "#8d745a", "#d8bd90"));
                y.Begin();
                for (int i = 0; i < 70; i++) { double a = Rnd(i, 2) * 568, b = top + Rnd(i, 3) * (256 - top); y.M(a, b).L(a + 18 * Rnd(i, 5) + 6, b + 6 * Rnd(i, 4) - 3); }
                y.Line("#ffffff0c", 1);
                y.Begin();
                for (int i = 0; i < 90; i++) { double a = i / 90.0 * Tau, r = 30 + .5 * Math.Sin(a * 3 + 1) + .35 * Math.Sin(a * 8); y.L(470 + Math.Cos(a) * r, 124 + Math.Sin(a) * r); }
                y.Z().Fill("#D5402B");
                for (int j = 0; j < 2; j++)
                {
                    int l = j;
                    Wave(y, u => Hill(l, u)).Fill(j == 1 ? Pinsel.Lg(0, 130, 0, 256, "#15110eee", "#3a2f26cc") : Pinsel.Lg(0, 130, 0, 256, "#2b231dee", "#5a4a3a70"));
                    for (int i = 0; i < 71; i++) y.Begin().M(i * 8, Hill(j, i / 71.0)).L((i + 1) * 8, Hill(j, (i + 1) / 71.0)).Line("#14100d", 1.2 + 3.2 * Pinsel.Noise(i / 71.0, j + 2));
                }
                y.Begin().M(574, 262).B(544, 236, 556, 206, 528, 186).B(506, 172, 478, 184, 446, 176).Line("#17110d", 11);
                y.Begin().M(536, 192).B(540, 170, 524, 160, 520, 146).M(500, 178).B(490, 196, 470, 200, 452, 214).Line("#17110d", 6);
                for (int i = 0; i < tree.Length; i++) Blossom(y, k, tree[i].X, tree[i].Y, tree[i].R * 1.15, i, i % 3 == 0);
            });
            for (int i = 0; i < 13; i++)   // Blütenblätter treiben nach links
            {
                double u = Frac(t * .05 * (1 + Rnd(i)) + Rnd(i, 2));
                x.Save(); x.Alpha *= Math.Sin(u * Math.PI);
                x.Move(568 - u * 540 - 20 * Rnd(i, 4), 90 + u * 150 + Math.Sin(t * 1.6 + i) * 9).Turn(t + i * 2);
                x.Begin().Oval(0, 0, 4.6, 2.6).Fill("#FFB3CD").Restore();
            }
        }
    }
}
