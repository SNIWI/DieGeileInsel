using System;
using System.Windows.Media;
using static DynamicIsland.HeroScenes;

namespace DynamicIsland
{
    /// <summary>Link’s Awakening: vier Grüntöne wie auf einem alten Handheld, unten laufen Pixel-Wellen. Bei einem Hinweis hüpfen Noten heraus und die Wellen schlagen höher.</summary>
    public sealed class LinksAwakeningSkin : GameSkin
    {
        public override FontFamily Font => LinkToThePastSkin.Pixels;
        public override double FontScale => 0.91;
        public override double Wider => 1.2;
        public override string Battery => LinkToThePastSkin.PixelHeart;
        public override bool OwnDark => true;
        public override double HintTime => 3.4;

        static readonly string[] note = { ".xx.", ".xxx", ".x.x", ".x..", "xx..", "xx.." };
        static readonly int[] near = { 0, 1, 1, 2, 1, 1, 0, 0 }, far = { 0, 0, 1, 1, 2, 1, 1, 0 };

        static readonly Dust dots = new Dust { Way = 'a', Kind = 'k', Colors = new[] { Greens[3], Greens[2] }, Rate = 3.4, Size = 1.5 };
        public override Dust Dust => dots;
        public override bool Quiet => true;

        public override void Behind(Pinsel x, SkinFrame g)
        {
            if (g.Since > HintTime || g.Page > .5 || g.Mini) return;
            (x.Dark, x.A1, x.B1) = (g.Dark, g.A, g.B);
            for (int i = 0; i < 8; i++)   // Noten hüpfen in Pixel-Schritten nach unten weg
            {
                double u = g.Since * .55 - i * .12;
                if (u < 0 || u > 1) continue;
                x.Save(); x.Alpha *= 1 - Math.Max(0, u - .7) / .3;
                double y = g.H - 14 + Math.Round(u * 62 / 4) * 4 - Math.Round(Math.Abs(Math.Sin(u * 9)) * 10 / 4) * 4;
                Pixel.Picture(x, "note" + i % 2, note, Math.Round(g.W * (.08 + .12 * i)), y, 4, "x", new[] { Greens[i % 2 != 0 ? 3 : 2] }, i % 2);
                x.Restore();
            }
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            const double c = 4;
            string[] q = Greens;
            x.Rect(0, 0, g.W, g.H, g.Dark || g.Notch ? "#000000" : q[0]);
            if (g.H > 260) return;   // Seite geht auf: gleich liegt die Landschaft darüber
            var place = g.Look.Place;
            int[] near = place?.Near ?? LinksAwakeningSkin.near, far = place?.Far ?? LinksAwakeningSkin.far;
            int nx = Pixel.Cols(g, c), ny = Pixel.Rows(g, c), s = place?.Near != null ? 0 : (int)Math.Floor(g.T * 3);
            double x0 = g.W / 2 - nx * c / 2, y0 = Pixel.Top(g, c);
            if (!g.Dark)
            {
                x.Rect(0, g.Notch ? 8 : 0, g.W, g.H, "#152d15");
                x.Begin();
                for (int j = 2; j < 5; j++) for (int i = 0; i < nx; i++) if ((i + j) % 2 == 0) x.Box(x0 + i * c, y0 + j * c, c, c);
                x.Fill("#1b3a1b");
            }
            // Wellen: hinten und vorn gegeneinander, in der Mitte flach
            Pinsel New() => new Pinsel(x.Dc) { Alpha = x.Alpha }.Begin();
            Pinsel back = New(), front = New(), crest = New();
            for (int i = 0; i < nx; i++)
            {
                double e = Math.Abs((i + .5) / nx - .5) * 2;
                int k = i - nx / 2, high = g.Mini ? 2 : (int)Math.Round(Math.Pow(e, 2.4) * (3 + 3 * g.Act)) + 1;
                int a = Math.Min(ny / 2, high + near[Land.Mod(k + s, 8)]), b = Math.Min(a, high - 1 + far[Land.Mod(k - s, 8)]);
                double px = x0 + i * c, low = y0 + ny * c;
                if (a > b) back.Box(px, low - a * c, c + .15, (a - b) * c);
                if (b > 0) front.Box(px, low - b * c, c + .15, b * c);
                crest.Box(px, low - (a + 1) * c, c + .15, c);
            }
            if (g.Dark) { back.Fill(((Ink)g.B).With("18")); front.Fill(((Ink)g.B).With("28")); crest.Fill(g.B); }
            else { back.Fill(q[1]); front.Fill(q[2]); crest.Fill(q[3]); }
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            string a = ((Ink)(g.Circle ? g.B : g.A)).Hex;
            void Frame(double c, double alpha)
            {
                if (alpha < .01) return;
                x.Save(); x.Alpha *= alpha;
                Pixel.Edge(x, g, c, (q, u) => g.Dark ? q.N == 0 ? a : "#000000" : q.N == 0 ? Greens[0] : q.N == 1 ? Greens[3] : Greens[1]);
                x.Restore();
            }
            Frame(4, 1 - g.Page); Frame(6, g.Page);
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            if (k.Dark) Pixel.Ring(x, m + w * .8, p, ((Ink)k.B).Fade(.5).Hex, (i, j) => ((Ink)k.A).Hex, "#12180c");
            else Pixel.Ring(x, m + w * .8, p, Greens[0], (i, j) => Greens[3], Greens[1]);
        }

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            (x.Dark, x.A1, x.B1) = (k.Dark, k.A, k.B);
            if (k.Place?.Scene is { } own) own(x, top, t); else Awakening(x, top, t);
        }
    }
}
