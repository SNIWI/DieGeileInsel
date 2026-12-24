using System;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Hollow Knight: dunkles Blau mit blassem Rand, Farne im Inneren, hängende Laternen, die bei einem Hinweis angehen.</summary>
    public sealed class HollowKnightSkin : GameSkin
    {
        static readonly FontFamily font = new FontFamily("Palatino Linotype, Book Antiqua, Georgia, Segoe UI");
        public override FontFamily Font => font;
        public override double Wider => 1.03;
        public override string Battery => "M 0,-1.4 C 2,2 5.4,3 5.4,6 C 5.4,9 2.4,9.4 0,12.4 C -2.4,9.4 -5.4,9 -5.4,6 C -5.4,3 -2,2 0,-1.4 Z";
        public override (double, double, double) Cover => (0.5, 0.44, 0.36);

        static readonly (double U, double L)[] hung = { (.17, 14), (.33, 34), (.5, 20), (.67, 40), (.83, 16) };

        public override void Behind(Pinsel x, SkinFrame g)
        {
            x.Save(); x.Alpha *= 1 - g.Page;
            if (!g.Notch)
                foreach (int s in new[] { 1, -1 })
                {
                    if (s > 0 ? !g.RightOpen : !g.LeftOpen) continue;
                    foreach (int v in new[] { 1, -1 })
                    {
                        double k = .74 + .1 * g.Act + Math.Sin(g.T * 1.4 + v + s) * .025;   // schmal genug für die Katzen daneben
                        x.Save().Move(s > 0 ? g.W - 6 : 6, g.H / 2 + v * 2).Scale(s * k, v * k);
                        x.Begin().M(0, 1).B(16, 0, 29, 9, 25, 29).B(20, 18, 12, 15, 1, 19).Z().M(14, 5).B(24, 1, 30, 3, 35, -1).B(33, 9, 27, 12, 20, 12).Z();
                        if (g.Dark) { x.Fill("#000000"); x.Glow(g.B, 6, () => x.Line(g.B, 1.5)); }
                        else x.Fill("#E4EDFF").Line("#1a2848", 1.4);
                        x.Restore();
                    }
                }
            for (int i = 0; i < hung.Length; i++) Lantern(x, g.Look, g.W * hung[i].U, g.H - 3, hung[i].L, g.T, i, Cl(g.Act * 6.2 - i));
            x.Restore();
        }

        static Pinsel Cocoon(Pinsel x) => x.Begin().M(0, 0).B(2, 3, 6, 4, 6, 8.6).B(6, 12.6, 2.4, 13.6, 0, 17.6).B(-2.4, 13.6, -6, 12.6, -6, 8.6).B(-6, 4, -2, 3, 0, 0).Z();

        static void Lantern(Pinsel x, GameLook k, double px, double py, double len, double t, int i, double lit, double s = 1)
        {
            x.Save().Move(px, py).Turn(Math.Sin(t * 1.25 + i * 1.9) * .13);
            x.Begin().M(0, 0).L(0, len).Line(k.Dark ? k.B : (Ink)"#101a33", 1.5);
            x.Move(0, len).Scale(s, s);
            x.Glow(k.A, 5 + 16 * lit, () => Cocoon(x).Fill(k.Dark ? (lit > .5 ? k.A : (Ink)"#05070c") : lit > .5 ? "#EAF2FF" : "#5670B4"));
            x.Line(k.Dark ? k.A : (Ink)"#17264d", 1.3);
            x.Begin().M(-5.4, 8.8).L(5.4, 8.8).Line(lit > .5 ? "#7f97d6" : "#101a33", .9);
            x.Restore();
        }

        static void Fern(Pinsel x, double px, double py, double h, double lean, Ink c, double w = 1.6)
        {
            (double X, double Y) At(double u) => (px + lean * h * u * u + (u > .8 ? (u - .8) * -lean * h * 1.2 : 0), py - h * Math.Sin(u * 1.45));
            x.Begin();
            for (int i = 0; i <= 12; i++) { var (a, b) = At(i / 12.0); x.L(a, b); }
            x.Line(c, w).Begin();
            for (int i = 2; i < 12; i++)
            {
                double u = i / 12.0, l = h * .3 * (1 - u * .75);
                var (a, b) = At(u);
                foreach (int s in new[] { -1, 1 }) x.M(a, b).Q(a + s * l * .7, b - l * .25, a + s * l, b + l * .3);
            }
            // Blätter sind nur Linien: als offene Bögen nachziehen
            x.Line(c, w * .85);
        }

        static readonly (double U, double H, double Lean)[] ferns = { (.05, 46, .3), (.1, 30, .5), (.15, 20, -.4), (.21, 15, .4) };
        static readonly string[] blues = { "#2f4a8c", "#263d78", "#2f4a8c", "#223566" };

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Begin().Box(0, 0, g.W, g.H).Fill(Pinsel.Lg(0, 0, 0, g.H, g.Notch ? "#000000" : "#22335f", "#111a33", "#070b17"));
            if (g.Circle) return;
            for (int i = 0; i < 4; i++) x.Begin().Oval((Frac((i * .31 + g.T * .018) / 1.2) * 1.2 - .1) * g.W, g.H - 4, 70, 15).Fill("#8fb0ff0e");
            double wide = Math.Min(g.W, 330), k = Math.Min(1.15, g.H / 72);
            for (int i = 0; i < ferns.Length; i++)
            {
                var (u, h, lean) = ferns[i];
                double s = Math.Sin(g.T * 1.1 + i) * .07;
                Fern(x, u * wide, g.H + 2, h * k, lean + s, blues[i]);
                Fern(x, g.W - u * wide, g.H + 2, h * k, -lean + s, blues[(i + 1) % 4]);
            }
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            var p = g.Rim(1, g.Circle ? 60 : 140);
            double thin = g.Circle ? .75 : 1;
            if (g.Dark)
            {
                x.Band(p, q => .2 + 1.5 * thin * Pinsel.Noise(q.U, 2), q => -.6 - 1.5 * thin * Pinsel.Noise(q.U, 5), g.Closed);
                x.Glow(g.B, 8 + 10 * g.Act, () => x.Fill(g.Circle ? Pinsel.Lg(0, 0, g.W, g.H, "#6F8CFF", "#6F8CFF") : Pinsel.Lg(0, 0, g.W, g.H, "#D6E6FF", "#6F8CFF", "#D6E6FF")));
                return;
            }
            x.Band(p, q => .4 + 1.8 * thin * Pinsel.Noise(q.U, 2), q => -.7 - 2 * thin * Pinsel.Noise(q.U, 5), g.Closed);
            x.Glow("#9FC0FF", 4 + 16 * g.Act, () => x.Fill("#E9F1FF"));
            if (!g.Mini) x.Use(g.Outline(6.5)).Line("#8FB0FF55", 1);
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            double r = m - w * .9, y = r * (1 - 2 * p);
            x.Save(); x.Begin().Arc(0, 0, r).Clip();   // die Flüssigkeit steigt mit dem Fortschritt
            x.Begin().M(-r, r);
            for (int i = 0; i <= 16; i++) { double a = -r + 2 * r * i / 16; x.L(a, y + Math.Sin(a * .16 + t * 2.2) * r * .08); }
            x.L(r, r).Z().Fill(k.Dark ? ((Ink)k.B).Fade(.25) : "#6F8CFF66");
            x.Restore();
            x.Begin().Arc(0, 0, m).Line("#ffffff16", w);
            if (p <= .003) return;
            double a1 = -Math.PI / 2 + Tau * p;
            x.Begin().Arc(0, 0, m, -Math.PI / 2, a1);
            x.Glow(k.A, w * 1.6, () => x.Line(k.A, w));
            x.Begin().Arc(Math.Cos(a1) * m, Math.Sin(a1) * m, w * .8);
            x.Glow("#ffffff", w * 1.6, () => x.Fill("#ffffff"));
        }

        static readonly double[] ridge = { 0, 150, 34, 176, 60, 168, 92, 212, 150, 222, 190, 206, 232, 226, 330, 224, 372, 204, 410, 220, 452, 206, 486, 164, 506, 176, 534, 132, 568, 120 };
        static Pinsel Ridge(Pinsel x)
        {
            x.Begin().M(-4, 262);
            for (int i = 0; i < ridge.Length; i += 2) x.L(ridge[i], ridge[i + 1]);
            return x.L(572, 262).Z();
        }
        static readonly (double X, double L)[] lamps = { (468, 58), (500, 28), (530, 84) };
        static readonly (double X, double H, double Lean)[] front = { (40, 70, .25), (74, 46, -.3), (112, 38, .3), (404, 40, -.3), (446, 52, .25), (500, 84, -.2), (540, 66, .3) };

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            void Lamps() { for (int i = 0; i < 3; i++) Lantern(x, k, lamps[i].X, top, lamps[i].L, t, i, .5 + .5 * Math.Sin(t * 1.2 + i * 2), 1.1); }
            if (k.Dark)
            {
                Still(x, "hk+", y => { Ridge(y).Fill("#030405"); y.Glow(k.B, 10, () => y.Line(k.B, 1.6)); });
                Lamps();
                return;
            }
            Still(x, "hk/" + top, y =>
            {
                Sky(y, top, Pinsel.Lg(0, Math.Min(0, top), 0, 256, "#0a1226", "#1d3060", "#4766b0"));
                var moon = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = new Point(440, 150), GradientOrigin = new Point(440, 150), RadiusX = 150, RadiusY = 150 };
                moon.GradientStops.Add(new GradientStop(((Ink)"#E4EEFFcc").C, 0)); moon.GradientStops.Add(new GradientStop(((Ink)"#A9C4FF66").C, .25)); moon.GradientStops.Add(new GradientStop(((Ink)"#A9C4FF00").C, 1));
                Sky(y, top, moon);
                for (int i = 0; i < 5; i++) y.Begin().M(410 + i * 14, top).L(420 + i * 14, top).L(360 + i * 46, 256).L(330 + i * 46, 256).Z().Fill("#24397244");
                foreach (var (a, b, r, h) in new[] { (120.0, 250.0, 70.0, 150.0), (330, 260, 84, 170) })   // Bögen einer verlassenen Halle
                    y.Begin().M(a - r, b).L(a - r, b - h + r).Arc(a, b - h + r, r, Math.PI, Tau).L(a + r, b).Line("#1b2c5a", 16);
            });
            Lamps();
            Still(x, "hk", y =>
            {
                Ridge(y).Fill("#0c1530");
                for (int i = 0; i < front.Length; i++) Fern(y, front[i].X, 258, front[i].H, front[i].Lean, i % 2 == 1 ? "#101b3c" : "#16244e", 2.4);
            });
            for (int i = 0; i < 14; i++)   // Lumaflies steigen auf
            {
                double u = Frac(t * .05 * (1 + Rnd(i)) + Rnd(i, 2));
                x.Save(); x.Alpha *= Math.Sin(u * Math.PI) * (.5 + .5 * Math.Sin(t * 4 + i * 2));
                x.Begin().Arc(Rnd(i, 7) * 568 + Math.Sin(t + i) * 12, 246 - u * 120, 2.4);
                x.Glow("#D6E6FF", 10, () => x.Fill("#F1F6FF"));
                x.Restore();
            }
        }
    }
}
