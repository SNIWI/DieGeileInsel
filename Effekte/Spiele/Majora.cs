using System;
using System.Windows.Media;
using static DynamicIsland.Land;

namespace DynamicIsland
{
    /// <summary>Majora’s Mask: violettes Holz mit bunten Stacheln, die Kreise sind Zahnräder einer Uhr. Bei einem Hinweis schiebt sich der Mond hinter der Island hervor.</summary>
    public sealed class MajoraSkin : GameSkin
    {
        public override FontFamily Font => OcarinaSkin.Serif;
        public override double Wider => 1.02;
        public override string Battery => OcarinaSkin.Heart;
        public override Color BatteryFill(GameLook look) => look.Dark ? look.B : ((Ink)"#F0424E").C;
        public override Ink BatteryLine(GameLook look, bool full) => look.Dark ? look.B : (Ink)"#FFB9BE";

        static readonly string[] spikes = { "#E8B23A", "#C2324A", "#3FA88A", "#E8752B" };

        static readonly Dust stars = new Dust { Way = 'a', Kind = 'y', Colors = new[] { "#FF8A2B", "#B565FF", "#3FA88A", "#E8B23A" }, Rate = 5, Size = 1.8, Sway = 18 };
        public override Dust Dust => stars;
        public override bool Quiet => true;

        public override void Behind(Pinsel x, SkinFrame g)
        {
            if (g.Page > .99 || g.Mini) return;
            (x.Dark, x.A1, x.B1) = (g.Dark, g.A, g.B);
            x.Save(); x.Alpha *= 1 - g.Page;
            var tint = Ink.Tint;
            Ink.Tint = null;   // der Mond sieht überall gleich aus
            if (g.Act > .02) HeroScenes.Moon(x, g.W * .5, g.H - 34 + 52 * Pinsel.Ease(Cl(g.Act * 1.05)), 54, g.T, g.Act);
            Ink.Tint = tint;
            int n = Math.Max(10, (int)Math.Round((g.W + g.H) / 30));
            var p = g.Rim(0, n * 2);
            for (int i = 0; i < n; i++)
            {
                var q = p[i * 2 + 1];
                if (q.Nx < -.5 && !g.LeftOpen || q.Nx > .5 && !g.RightOpen) continue;   // dort steht ein Kreis
                double l = (q.Ny < -.6 ? 9 : 15) * (1 + .5 * g.Act) * (i % 2 != 0 ? 1 : .76), b = 7.4, sx = -q.Ny, sy = q.Nx, tip = 2 * Math.Sin(g.T * 1.4 + i);
                Put(x.Begin().M(q.X + sx * b - q.Nx * 3, q.Y + sy * b - q.Ny * 3)
                    .Q(q.X + q.Nx * l * .5 + sx * b * .3, q.Y + q.Ny * l * .5 + sy * b * .3, q.X + q.Nx * l + sx * tip, q.Y + q.Ny * l + sy * tip)
                    .Q(q.X + q.Nx * l * .5 - sx * b * .3, q.Y + q.Ny * l * .5 - sy * b * .3, q.X - sx * b - q.Nx * 3, q.Y - sy * b - q.Ny * 3).Z(), spikes[i % 4], i % 2, 1.4, "#2c1038");
            }
            x.Restore();
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Begin().Box(0, 0, g.W, g.H).Fill(Lg(0, 0, 0, g.H, g.Notch ? "#000000" : "#4a1f66", "#2c1040", "#150722"));
            if (g.Circle)   // oben Tag, unten Nacht
            {
                x.Rect(0, 0, g.W, g.H / 2, "#E8B23A22"); x.Rect(0, g.H / 2, g.W, g.H / 2, "#5a7ad022");
                return;
            }
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 3; i++) x.Begin().Arc(s < 0 ? g.H * .5 : g.W - g.H * .5, g.H / 2, 12 + i * 9 + 2 * Math.Sin(g.T * 1.3 + i)).Line(Land.Of(i, "#E8B23A34", "#C2324A3c", "#3FA88A34"), 2);
        }

        /// <summary>Zahnrad: zwölf Zähne um den Kreis.</summary>
        static Pinsel Gear(Pinsel x, double r, double tooth)
        {
            x.Begin();
            for (int i = 0; i < 36; i++)
            {
                double a = i * Tau / 36 - .04, q = i % 3 == 1 ? r + tooth : r;
                x.L(Math.Cos(a) * q, Math.Sin(a) * q).L(Math.Cos(a + .11) * q, Math.Sin(a + .11) * q);
            }
            return x.Z();
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            if (g.Circle)
            {
                x.Save().Move(g.W / 2, g.H / 2);
                Gear(x, g.H / 2 - .6, 4.2);
                if (g.Dark) x.Glow(g.B, 6, () => x.Line(g.B, 2)); else x.Line("#2c1038", 4).Line("#a85ad0", 2.4);
                x.Restore();
                return;
            }
            x.Use(g.Outline(1.6));
            if (g.Dark) x.Glow(g.B, 8, () => x.Line(g.B, 2)); else x.Line(Lg(0, 0, g.W, g.H, "#8a4ab8", "#4a1f6a", "#a85ad0", "#3c1658"), 3.6);
            // Naht: kurze Striche, die langsam um den Rand wandern
            var probe = g.Rim(5.4, 8);
            var p = g.Rim(5.4, Math.Max(8, (int)Math.Round(g.Length / 12)));
            double f = Frac(g.T * .5);
            x.Begin();
            for (int i = 0; i < p.Count - (g.Closed ? 0 : 1); i++)
            {
                var a = p[i]; var b = p[(i + 1) % p.Count];
                double px = a.X + (b.X - a.X) * f, py = a.Y + (b.Y - a.Y) * f, dx = b.X - a.X, dy = b.Y - a.Y, l = Math.Max(.01, Math.Sqrt(dx * dx + dy * dy));
                x.M(px - dx / l * 1.4, py - dy / l * 1.4).L(px + dx / l * 1.4, py + dy / l * 1.4);
            }
            Ink c = g.Dark ? g.A : (Ink)"#E8B23A";
            x.Glow("#FF8A2B", 3 + 8 * g.Act, () => x.Line(c, 2.2));
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            const int n = 12;
            double l = Math.Min(w * .45, m * .19);
            for (int i = 0; i < n; i++)   // Zeigerstriche wie auf einem Zifferblatt
            {
                double a = -Math.PI / 2 + (i + .5) * Tau / n, on = Cl(p * n - i), ca = Math.Cos(a), sa = Math.Sin(a);
                x.Begin().M(ca * (m + l), sa * (m + l)).L(ca * (m - l), sa * (m - l));
                if (on < .02) { x.Line("#ffffff2c", w * .34); continue; }
                Ink c = k.Dark ? k.A : (Ink)"#FFB03A";
                x.Glow("#FF8A2B", 6, () => x.Line(c.Fade(.3 + .7 * on), w * .48));
            }
        }

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            (x.Dark, x.A1, x.B1) = (k.Dark, k.A, k.B);
            if (k.Place?.Scene is { } own) own(x, top, t); else HeroScenes.Majora(x, top, t);
        }
    }
}
