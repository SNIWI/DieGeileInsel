using System;
using System.Windows.Media;
using static DynamicIsland.Land;

namespace DynamicIsland
{
    /// <summary>The Minish Cap: winzig klein zwischen riesigen Blättern, Halmen und einer Eichel. Bei einem Hinweis wachsen die Halme und Marienkäfer krabbeln los.</summary>
    public sealed class MinishSkin : GameSkin
    {
        public override string Battery => OcarinaSkin.Heart;
        public override Color BatteryFill(GameLook look) => look.Dark ? look.B : ((Ink)"#F0424E").C;
        public override Ink BatteryLine(GameLook look, bool full) => look.Dark ? look.B : (Ink)"#FFB9BE";

        static readonly Dust leaves = new Dust { Way = 'v', Kind = 'l', Colors = new[] { "#8FE36A", "#FF6F5E", "#F2E6B0" }, Rate = 4, Size = 2.8, Sway = 26 };
        public override Dust Dust => leaves;
        public override bool Quiet => true;

        public override void Behind(Pinsel x, SkinFrame g)
        {
            if (g.Page > .99 || g.Mini) return;
            (x.Dark, x.A1, x.B1) = (g.Dark, g.A, g.B);
            x.Save(); x.Alpha *= 1 - g.Page;
            double w = g.W, h = g.H, big = 1 + .14 * g.Act;
            void Leaves(double at, params (double At, double L, double Turn, string C, int Second)[] all)
            {
                foreach (var (a, l, turn, c, second) in all) HeroScenes.BigLeaf(x, at + a, h * .56, l * big, turn, c, "#2c6a28", g.T, second);
            }
            if (g.LeftOpen) Leaves(0, (16, 54, 2.72, "#4FA040", 0), (22, 46, 2.2, "#6cbc50", 1), (20, 44, -2.86, "#5aae46", 0));
            if (g.RightOpen) Leaves(w, (-16, 54, .42, "#4FA040", 0), (-22, 46, .94, "#6cbc50", 1), (-20, 44, -.28, "#5aae46", 0));
            var below = g.Look.Place?.Below;
            below?.Invoke(x, g);
            int n = Math.Max(4, (int)Math.Floor(w / 11));
            for (int i = 0; i < n && below == null; i++)
            {
                double a = 24 + (i + .5) / n * (w - 48), l = (8 + 12 * Rnd(i, 2)) * (1 + 1.5 * g.Act), sway = Math.Sin(g.T * 1.5 + i) * 4;
                Put(x.Begin().M(a - 3.4, h - 4).Q(a - 2, h + l * .6, a + sway, h + l).Q(a + 4, h + l * .5, a + 3.4, h - 4).Z(), Land.Of(i % 3, "#5aae46", "#79c85a", "#3f8a36"), i % 3 == 1 ? 1 : 0, 1.2);
            }
            HeroScenes.Acorn(x, w - 38, h + 8 + 2 * Math.Sin(g.T * 1.4), 1.05, -.2 + .08 * Math.Sin(g.T * 1.7));
            if (g.Act > .02) for (int i = 0; i < 3; i++) HeroScenes.Ladybird(x, 20 + Frac(g.T * .16 + i * .33) * (w - 40), h + 7, .76 * Cl(g.Act * 2));
            x.Restore();
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            double w = g.W, h = g.H;
            x.Begin().Box(0, 0, w, h).Fill(Lg(0, 0, 0, h, g.Notch ? "#000000" : "#2f5a34", "#1f4025", "#122916"));
            x.Begin().M(0, h / 2).L(w, h / 2);   // Adern eines Blatts
            for (int i = 0; i < w / 22; i++) x.M(i * 22, h / 2).L(i * 22 + 18, 0).M(i * 22, h / 2).L(i * 22 + 18, h);
            x.Line("#8FE36A1c", 2);
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            x.Use(g.Outline(1.6));
            if (g.Dark) x.Glow(g.A, 8, () => x.Line(g.A, 2)); else x.Line(Lg(0, 0, g.W, g.H, "#B8E07A", "#4f8a34", "#9ad05e", "#3c6e2a"), g.Circle ? 2.6 : 3.4);
            if (g.Mini || g.Notch || g.Page > .99) return;
            (x.Dark, x.A1, x.B1) = (g.Dark, g.A, g.B);
            x.Save(); x.Alpha *= 1 - g.Page;
            foreach (var (u, s) in new[] { (.2, 1), (.5, -1), (.8, 1) })   // kleine Blätter oben am Rand
            {
                x.Save().Move(g.W * u, 2).Turn(s > 0 ? -.5 : -2.64);
                Put(x.Begin().M(0, 0).Q(7, -6, 14, 0).Q(7, 5, 0, 0).Z(), "#79c85a", 1, 1.2, "#2c6a28");
                x.Restore();
            }
            x.Restore();
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            const int n = 14;
            double s = Math.Min(w * .19, m * .072);
            for (int i = 0; i < n; i++)   // Kranz aus Blättern
            {
                bool on = p * n - i > .02;
                x.Save().Turn(-Math.PI / 2 + (i + .5) * Tau / n).Move(m, 0).Turn(1.2).Scale(s, s);
                x.Begin().M(-7, 0).Q(0, -6.4, 7, 0).Q(0, 6.4, -7, 0).Z();
                if (k.Dark) { x.Fill("#000000"); x.Glow(k.A, on ? 6 : 0, () => x.Line(on ? k.A : (Ink)"#ffffff30", 1.6)); }
                else x.Fill(on ? "#8FE36A" : "#1c3a20").Line(on ? "#2c6a28" : "#0c1f10", 1);
                x.Restore();
            }
        }

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            (x.Dark, x.A1, x.B1) = (k.Dark, k.A, k.B);
            if (k.Place?.Scene is { } own) own(x, top, t); else HeroScenes.Minish(x, top, t);
        }
    }
}
