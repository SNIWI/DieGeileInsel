using System;
using System.Windows.Media;
using static DynamicIsland.HeroScenes;

namespace DynamicIsland
{
    /// <summary>A Link to the Past: grobe 16-Bit-Pixel, goldener Rahmen und Büsche an den Enden. Bei einem Hinweis läuft ein heller Streifen durch, dahinter wird aus der Light World die Dark World.</summary>
    public sealed class LinkToThePastSkin : GameSkin
    {
        internal static readonly FontFamily Pixels = new FontFamily("Cascadia Mono, Consolas, Segoe UI");
        internal const string PixelHeart = "M -2,0 L -5,0 L -5,1.5 L -6.5,1.5 L -6.5,5 L -5,5 L -5,6.6 L -3.4,6.6 L -3.4,8.2 L -1.7,8.2 L -1.7,10 L 1.7,10 L 1.7,8.2 L 3.4,8.2 L 3.4,6.6 L 5,6.6 L 5,5 L 6.5,5 L 6.5,1.5 L 5,1.5 L 5,0 L 2,0 L 2,1.7 L -2,1.7 Z";
        public override FontFamily Font => Pixels;
        public override double FontScale => 0.91;
        public override double Wider => 1.2;
        public override string Battery => PixelHeart;
        public override Color BatteryFill(GameLook look) => ((Ink)(look.Dark ? look.A : (Ink)"#F0424E")).C;
        public override Ink BatteryLine(GameLook look, bool full) => look.Dark ? look.A : (Ink)"#F0424E";
        public override bool OwnDark => true;

        /// <summary>So weit (0 bis 1) ist die Dark World von links schon da.</summary>
        static double Front(SkinFrame g) => g.Mini ? -1 : g.Act * 1.25 - .1;

        /// <summary>In der Dark World ist es umgekehrt. Im Dark Mode tauschen dort schon die beiden Farben.</summary>
        static bool Flip(SkinFrame g) => !g.Dark && g.Look.Place?.Flip == true;

        static readonly Dust dots = new Dust { Way = 'v', Kind = 'k', Colors = new[] { "#F2CE6B", "#5FE08A", "#C77DFF" }, Rate = 3.4, Size = 1.6 };
        public override Dust Dust => dots;
        public override bool Quiet => true;

        public override void Behind(Pinsel x, SkinFrame g)
        {
            if (g.Page > .99 || g.Mini) return;
            (x.Dark, x.A1, x.B1) = (g.Dark, g.A, g.B);
            x.Save(); x.Alpha *= 1 - g.Page;
            void Bushes(double a, bool low) => Shrub(x, a, g.H - (low ? 16 : 22), 3.4, a / g.W < Front(g) != Flip(g));
            if (g.LeftOpen) Bushes(-17, true);
            if (g.RightOpen) Bushes(g.W - 10, true);
            Bushes(Math.Round(g.W * .16), true); Bushes(Math.Round(g.W * .76), true);
            x.Restore();
        }

        /// <summary>Muster der Fläche, 28 Kästchen breit: Danach wiederholt es sich.</summary>
        static void Cloth(Pinsel x, string name, double w, int rows, string c1, string c2, bool dark)
        {
            const int c = 4, n = 28;
            for (int k = -(int)Math.Ceiling(w / 2 / (n * c)); k * n * c < w / 2; k++)
            {
                x.Save().Move(w / 2 + k * n * c, 0);
                Still(x, $"alttp:{name}/{rows}/{c1}", y =>
                {
                    var o = new System.Collections.Generic.List<(int, int, string)>();
                    for (int i = 0; i < n; i++)
                        for (int j = 0; j < rows; j++)
                            if (dark) { if ((i + j) % 7 == 0 && j % 3 == 0) o.Add((i, j, c1)); }
                            else if ((i + j) % 4 == 0) o.Add((i, j, c1));
                            else if ((i - j + 700) % 7 == 0) o.Add((i, j, c2));
                    Pixel.Paint(y, o, c);
                });
                x.Restore();
            }
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Rect(0, 0, g.W, g.H, g.Dark || g.Notch ? "#000000" : "#1a1408");
            if (g.H > 260) return;   // Seite geht auf: gleich liegt die Landschaft darüber
            double f = Math.Round(Cl(Front(g)) * g.W / 4) * 4, y = Pixel.Top(g, 4);
            int rows = Pixel.Rows(g, 4);
            void Part(double a, double b, bool gloom)
            {
                if (b - a < 1) return;
                x.Save().Begin().Box(a, 0, b - a, g.H).Clip();
                if (!g.Dark) x.Rect(a, g.Notch ? 8 : 0, b - a, g.H, gloom ? "#241033" : "#12301c");
                x.Move(0, y);
                if (g.Dark) Cloth(x, "dark", g.W, rows, ((Ink)(gloom ? g.B : g.A)).With("28").Hex, null, true);
                else if (gloom) Cloth(x, "gloom", g.W, rows, "#2e1542", "#3a1c52", false);
                else Cloth(x, "light", g.W, rows, "#1a4226", "#205030", false);
                x.Restore();
            }
            Part(0, f, !Flip(g)); Part(f, g.W, Flip(g));
            if (!g.Dark && g.Act > .02 && g.Act < .96) x.Rect(f - 4, 0, 12, g.H, "#FFF6D0");
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            string a = ((Ink)g.A).Hex, b = ((Ink)g.B).Hex;
            double f = Front(g);
            bool flip = Flip(g);
            if (g.Page < .99)
            {
                x.Save(); x.Alpha *= 1 - g.Page;
                Pixel.Edge(x, g, 4, (q, u) =>
                {
                    bool gloom = u < f != flip;
                    if (g.Dark) return q.N == 0 ? gloom || g.Circle ? b : a : "#000000";
                    if (g.Act > .02 && g.Act < .96 && Math.Abs(u - f) < .018) return "#FFF6D0";
                    return gloom ? q.N == 0 ? "#160a20" : q.N == 1 ? "#C77DFF" : "#6a3a92" : q.N == 0 ? "#1a1408" : q.N == 1 ? "#F2CE6B" : "#8a6420";
                });
                x.Restore();
            }
            if (g.Page < .01) return;
            x.Save(); x.Alpha *= g.Page;
            Pixel.Edge(x, g, 6, (q, u) => g.Dark ? q.N == 0 ? a : "#000000" : flip ? q.N == 0 ? "#160a20" : q.N == 1 ? (q.I + q.J + 500) % 5 == 0 ? "#E8C8FF" : "#C77DFF" : "#6a3a92" : q.N == 0 ? "#1a1408" : q.N == 1 ? (q.I + q.J + 500) % 5 == 0 ? "#FFF1B0" : "#F2CE6B" : "#8a6420");
            x.Restore();
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            if (k.Dark) Pixel.Ring(x, m + w * .8, p, ((Ink)k.B).Fade(.5).Hex, (i, j) => ((Ink)k.A).Hex, "#141418");
            else if (k.Place?.Flip == true) Pixel.Ring(x, m + w * .8, p, "#160a20", (i, j) => (i + j) % 4 != 0 ? "#C77DFF" : "#E8C8FF", "#2c2440");
            else Pixel.Ring(x, m + w * .8, p, "#1a1408", (i, j) => (i + j) % 4 != 0 ? "#5FE08A" : "#A6F0B8", "#3a2a4a");
        }

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            (x.Dark, x.A1, x.B1) = (k.Dark, k.A, k.B);
            if (k.Place?.Scene is { } own) own(x, top, t); else Past(x, top, t);
        }
    }
}
