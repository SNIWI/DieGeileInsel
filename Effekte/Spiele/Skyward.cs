using System;
using System.Windows.Media;
using static DynamicIsland.Land;

namespace DynamicIsland
{
    /// <summary>Skyward Sword: Die Island ruht auf Wolken und hat Flügel aus hellen Federn. Bei einem Hinweis fliegt ein großer roter Vogel unter ihr durch.</summary>
    public sealed class SkywardSkin : GameSkin
    {
        public override string Battery => OcarinaSkin.Heart;
        public override Color BatteryFill(GameLook look) => look.Dark ? look.A : ((Ink)"#F0424E").C;
        public override Ink BatteryLine(GameLook look, bool full) => look.Dark ? look.A : (Ink)"#FFB9BE";
        public override double HintTime => 4;

        static readonly Dust feathers = new Dust { Way = 'v', Kind = 'f', Colors = new[] { "#FFFDF4", "#FF5F63", "#CFE6F6" }, Rate = 4, Size = 2.6, Sway = 30 };
        public override Dust Dust => feathers;
        public override bool Quiet => true;

        public override void Behind(Pinsel x, SkinFrame g)
        {
            if (g.Page > .99 || g.Mini) return;
            (x.Dark, x.A1, x.B1) = (g.Dark, g.A, g.B);
            x.Save(); x.Alpha *= 1 - g.Page;
            foreach (int s in new[] { -1, 1 })
                if (s < 0 ? g.LeftOpen : g.RightOpen) HeroScenes.Wing(x, s < 0 ? 12 : g.W - 12, g.H * (g.Notch ? .5 : .44), .95 + .2 * g.Act, s, g.T + g.Act * 3, "#FFFDF4", "#E3EEF6");
            int n = Math.Max(5, (int)Math.Round(g.W / 50));
            for (int i = 0; i < n; i++)
                Puff(x, g.W * (.07 + .86 * (i + .5) / n) + 3 * Math.Sin(g.T * .5 + i), g.H + 9 + 5 * Rnd(i, 2), 1.15 + .3 * Rnd(i, 3), Land.Of(i % 3, "#ffffff", "#e2f0fa", "#f2e8ea"), i % 2);
            double u = g.Since / 3.6;
            if (u < 1.1) HeroScenes.Bird(x, -60 + u * (g.W + 150), g.H + 50 - 12 * Math.Sin(u * Math.PI), 1.25, g.T, "#E2464C", "#B52E38", "#F2B84A");
            x.Restore();
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Begin().Box(0, 0, g.W, g.H).Fill(Lg(0, 0, 0, g.H, g.Notch ? "#000000" : "#2f5f92", "#234a78", "#16304f"));
            for (int i = 0; i < (g.Circle ? 3 : 10); i++) x.Begin().Oval(Rnd(i, 3) * g.W, Rnd(i, 5) * g.H, 40 + 50 * Rnd(i, 7), 7 + 8 * Rnd(i, 8)).Fill(i % 2 != 0 ? "#ffffff0b" : "#8FD8FF10");   // Wasserfarbe
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            x.Use(g.Outline(1.6));
            if (g.Dark) x.Glow(g.B, 8, () => x.Line(g.B, 2)); else x.Line(Lg(0, 0, g.W, g.H, "#FFFBEA", "#C8B88A", "#FFF6D8", "#b8a878"), g.Circle ? 2.6 : 3.4);
            x.Save(); x.Alpha *= .5 + .5 * g.Act;
            x.Use(g.Outline(g.Circle ? 4.6 : 5.8)).Line(g.Dark ? g.A : (Ink)"#FF5F63", 1.3).Restore();
            if (g.Mini || g.Page > .99) return;
            (x.Dark, x.A1, x.B1) = (g.Dark, g.A, g.B);
            x.Save(); x.Alpha *= 1 - g.Page;
            foreach (double y in g.Notch ? new[] { g.H - 2 } : new[] { 2, g.H - 2 })   // Edelsteine in der Mitte
                Put(x.Begin().M(g.W / 2 - 13, y).Q(g.W / 2, y - 8, g.W / 2 + 13, y).Q(g.W / 2, y + 8, g.W / 2 - 13, y).Z(), "#FF5F63", 0, 1.5, "#FFF6D8");
            x.Restore();
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            const int n = 14;
            double s = Math.Min(w * .16, m * .062);
            for (int i = 0; i < n; i++)   // Kranz aus Federn
            {
                bool on = p * n - i > .02;
                x.Save().Turn(-Math.PI / 2 + (i + .5) * Tau / n).Move(m - 8 * s, 0).Scale(s, s);
                x.Begin().M(0, -4.6).Q(13, -6, 17, 1).Q(9, 5, 0, 4.6).Z();
                if (k.Dark) { x.Fill("#000000"); x.Glow(k.A, on ? 7 : 0, () => x.Line(on ? k.A : ((Ink)k.B).Fade(.35), on ? 2 : 1.2)); }
                else x.Fill(on ? "#FF5F63" : "#9fb4c8").Line(on ? "#8a1f28" : "#5d7488", 1);
                x.Restore();
            }
        }

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            (x.Dark, x.A1, x.B1) = (k.Dark, k.A, k.B);
            if (k.Place?.Scene is { } own) own(x, top, t); else HeroScenes.Skyward(x, top, t);
        }
    }
}
