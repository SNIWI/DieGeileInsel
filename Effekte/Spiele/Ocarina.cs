using System;
using System.Windows.Media;
using static DynamicIsland.Land;

namespace DynamicIsland
{
    /// <summary>Ocarina of Time: blaue Keramik mit goldenem Band und Grifflöchern an den Enden. Bei einem Hinweis schwingen Notenlinien unter der Island, die Töne laufen darauf entlang.</summary>
    public sealed class OcarinaSkin : GameSkin
    {
        internal static readonly FontFamily Serif = new FontFamily("Sitka Heading, Georgia, Segoe UI");
        internal const string Heart = "M 0,3.4 C -1.4,-1 -7.4,-0.6 -6.6,4 C -6,7.4 -2,9.4 0,11.4 C 2,9.4 6,7.4 6.6,4 C 7.4,-0.6 1.4,-1 0,3.4 Z";
        public override FontFamily Font => Serif;
        public override double Wider => 1.02;
        public override string Battery => Heart;
        public override Color BatteryFill(GameLook look) => look.Dark ? look.B : ((Ink)"#F0424E").C;
        public override Ink BatteryLine(GameLook look, bool full) => look.Dark ? look.B : (Ink)"#FFB9BE";

        static readonly Dust notes = new Dust { Way = 'a', Kind = 'n', Colors = new[] { "#BFD9FF", "#F2CE6B", "#6FA8FF" }, Rate = 2.4, Size = 3 };
        public override Dust Dust => notes;
        public override bool Quiet => true;

        public override void Behind(Pinsel x, SkinFrame g)
        {
            double a = g.Act * (1 - g.Page);
            if (a < .02 || g.Mini) return;
            double Y(double u, int j) => g.H + 12 + j * 7 + Math.Sin(u * 7 + g.T * 2) * 6 * a;
            x.Save(); x.Alpha *= a;
            for (int j = 0; j < 5; j++)
            {
                x.Begin();
                for (int i = 0; i <= 50; i++) x.L(-6 + i / 50.0 * (g.W + 12), Y(i / 50.0, j));
                x.Line(g.Dark ? ((Ink)g.A).With("c0") : (Ink)"#F2CE6Bb0", 1.4);
            }
            double all = x.Alpha;
            for (int i = 0; i < 7; i++)   // Töne
            {
                double u = Frac(g.T * .16 + i / 7.0);
                int line = Land.Of(i, 3, 1, 2, 0, 4, 2, 1);
                Ink c = g.Dark ? i % 2 != 0 ? g.A : g.B : i % 2 != 0 ? "#BFD9FF" : "#FFE9A8";
                x.Alpha = all * Math.Sqrt(Math.Max(0, Math.Sin(u * Math.PI)));
                x.Save().Move(-6 + u * (g.W + 12), Y(u, line) - 5).Scale(1.35, 1.35).Turn(.18 * Math.Sin(g.T * 3 + i));
                x.Glow(c, 5, () => x.Begin().Oval(-2.4, 5, 3.2, 2.4).Fill(c));
                x.Begin().M(.6, 4.6).L(.6, -7).Q(2, -3, 5.6, -3.4).Line(c, 1.7).Restore();
            }
            x.Alpha = all; x.Restore();
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            double w = g.W, h = g.H;
            x.Begin().Box(0, 0, w, h).Fill(Lg(0, 0, 0, h, g.Notch ? "#000000" : "#3f78d8", "#1f4a9c", "#0f2a62"));
            if (g.Circle) { x.Begin().Arc(w / 2, h / 2, h * .32).Fill("#071636b0"); return; }
            double end = Math.Min(w * .16, 90);   // in der Mitte dunkler, dort steht Text
            x.Begin().Box(0, 0, end, h).Fill(Lg(0, 0, end, 0, "#07163600", "#071636d0"));
            x.Rect(end, 0, w - 2 * end, h, "#071636d0");
            x.Begin().Box(w - end, 0, end, h).Fill(Lg(w - end, 0, w, 0, "#071636d0", "#07163600"));
            if (!g.Notch) x.Begin().Oval(w / 2, 7, w * .42, 5).Fill("#ffffff38");
            x.Begin().Oval(g.T * 70 % (w * 2.4), h * .2, 34, 5).Fill("#ffffff26");
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            x.Use(g.Outline(1.4));
            if (g.Dark) x.Glow(g.B, 8, () => x.Line(g.B, g.Circle ? 2 : 2.6)); else x.Line(Lg(0, 0, g.W, g.H, "#FBE9A8", "#A87A2A", "#F2CE6B", "#8a6020", "#FBE9A8"), 3);
            if (g.Mini || g.Page > .99) return;
            x.Save(); x.Alpha *= 1 - g.Page;
            double all = x.Alpha;
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 3; i++)   // Grifflöcher, die bei einem Hinweis nacheinander leuchten
                {
                    double a = Land.Of(i, 12.5, 17, 12.5), px = s < 0 ? a : g.W - a, py = g.H * Land.Of(i, .3, .52, .74), on = g.Act * (.5 + .5 * Math.Sin(g.T * 7 + i * 2 + s));
                    x.Begin().Arc(px, py, 3.6).Fill(g.Dark ? "#000000" : "#071636").Line(g.Dark ? g.A : (Ink)"#F2CE6B", 1.3);
                    if (on < .05) continue;
                    x.Alpha = all * on;
                    x.Glow("#FFF1B0", 10, () => x.Begin().Arc(px, py, 2.8).Fill(g.Dark ? g.B : (Ink)"#FFF1B0"));
                    x.Alpha = all;
                }
            x.Restore();
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            const int n = 12;
            double r = Math.Min(w * .6, m * .215);
            for (int i = 0; i < n; i++)
            {
                double a = -Math.PI / 2 + (i + .5) * Tau / n, on = Cl(p * n - i), px = Math.Cos(a) * m, py = Math.Sin(a) * m;
                x.Begin().Arc(px, py, r * .78).Fill(k.Dark ? "#1a2230" : "#081a40");
                if (on < .02) continue;
                Ink c = k.Dark ? k.A : (Ink)"#FFE9A8";
                x.Glow(c, 6, () => x.Begin().Arc(px, py, r * (.55 + .45 * on)).Fill(c));
            }
        }

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            (x.Dark, x.A1, x.B1) = (k.Dark, k.A, k.B);
            if (k.Place?.Scene is { } own) own(x, top, t); else HeroScenes.Ocarina(x, top, t);
        }
    }
}
