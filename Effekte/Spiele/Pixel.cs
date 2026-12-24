using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Pixel-Rand, Pixel-Bilder und Pixel-Ring für A Link to the Past und Link’s Awakening.</summary>
    static class Pixel
    {
        /// <summary>Kästchen am Rand: Spalte (0 = rechts der Mitte), Reihe und wie viele Kästchen es bis zum Rand sind (0 bis 2).</summary>
        public struct Cell { public int I, J, N; }
        static readonly Dictionary<(int, int, int, int, bool, string), List<Cell>> frames = new Dictionary<(int, int, int, int, bool, string), List<Cell>>();

        public static int Cols(SkinFrame g, double c) => Math.Max(1, (int)Math.Round(g.W / c / 2)) * 2;
        public static int Rows(SkinFrame g, double c) => Math.Max(1, (int)Math.Round(g.H / c / 2)) * 2;
        /// <summary>Oberkante der ersten Reihe. In der Notch sitzt das Raster unten auf, oben geht es in den Bildschirmrand über.</summary>
        public static double Top(SkinFrame g, double c) => (g.H - Rows(g, c) * c) / (g.Notch ? 1 : 2);

        /// <summary>Die drei äußeren Reihen der Form.</summary>
        public static List<Cell> Frame(SkinFrame g, double c)
        {
            int nx = Cols(g, c), ny = Rows(g, c);
            double w = nx * c, h = ny * c, r = Math.Min(g.R.BottomLeft > 0 ? g.R.BottomLeft : g.R.BottomRight, h / 2);
            string corner = g.Notch ? g.Corner : "";
            var key = (nx, ny, (int)Math.Round(r), (int)(c * 10), g.Notch, corner);
            if (frames.TryGetValue(key, out var o)) return o;
            bool In(int i, int j, double e)
            {
                double px = (i + .5) * c - w / 2, py = (j + .5) * c - h / 2, round = Math.Max(0, r - e);
                if (corner == "left") px = Math.Max(0, px);
                if (corner == "right") px = Math.Min(0, px);
                px = Math.Abs(px);
                py = g.Notch ? Math.Max(0, py) : Math.Abs(py);
                double qx = Math.Max(px - (w / 2 - r), 0), qy = Math.Max(py - (h / 2 - r), 0);
                return px < w / 2 - e && py < h / 2 - e && qx * qx + qy * qy <= round * round;
            }
            o = new List<Cell>();
            int skip = (int)(r / c) + 4;
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    if (i == skip && nx > 2 * skip && j >= 4 && j < ny - 4) i = nx - skip;   // die Mitte hat keinen Rand
                    if (!In(i, j, 0)) continue;
                    int n = 0;
                    while (n < 3 && In(i, j, (n + 1) * c - .4)) n++;
                    if (n < 3) o.Add(new Cell { I = i - nx / 2, J = j, N = n });
                }
            if (frames.Count > 60) frames.Clear();
            return frames[key] = o;
        }

        /// <summary>Rand malen; color bekommt das Kästchen und seine Stelle von links (0 bis 1).</summary>
        public static void Edge(Pinsel x, SkinFrame g, double c, Func<Cell, double, string> color)
        {
            var by = new Dictionary<string, Pinsel>();
            double y = Top(g, c);
            int nx = Cols(g, c);
            foreach (var q in Frame(g, c)) For(x, by, color(q, q.I / (double)nx + .5)).Box(g.W / 2 + q.I * c, y + q.J * c, c + .15, c + .15);
            foreach (var p in by) p.Value.Fill(p.Key);
        }

        static Pinsel For(Pinsel x, Dictionary<string, Pinsel> by, string col)
        {
            if (!by.TryGetValue(col, out var p)) by[col] = p = new Pinsel(x.Dc) { Alpha = x.Alpha }.Begin();
            return p;
        }

        /// <summary>Kästchen aus Spalte, Reihe und Farbe, je Farbe ein Pfad.</summary>
        public static void Paint(Pinsel x, IEnumerable<(int I, int J, string C)> cells, double c)
        {
            var by = new Dictionary<string, Pinsel>();
            foreach (var (i, j, col) in cells) For(x, by, col).Box(i * c, j * c, c + .2, c + .2);
            foreach (var p in by) p.Value.Fill(p.Key);
        }

        /// <summary>
        /// Kleines Bild aus Zeichen; keys und colors geben die Farbe je Zeichen an. Im Dark Mode nur der leuchtende Umriss.
        /// name = einmal zeichnen und wiederverwenden, null = das Bild gehört schon zu etwas Festem.
        /// </summary>
        public static void Picture(Pinsel x, string name, string[] rows, double cx, double cy, double c, string keys, string[] colors, int second)
        {
            void Draw(Pinsel y)
            {
                var o = new List<(int, int, string)>();
                for (int j = 0; j < rows.Length; j++)
                    for (int i = 0; i < rows[j].Length; i++)
                        if (keys.IndexOf(rows[j][i]) is var k && k >= 0) o.Add((i, j, colors[k]));
                if (y.Dark) Land.Stamp(y, o, second, c); else Paint(y, o, c);
            }
            x.Save().Move(cx, cy);
            if (name == null) Draw(x); else Land.Still(x, $"px:{name}/{c}/{x.A1.C}/{x.B1.C}", Draw);
            x.Restore();
        }

        /// <summary>Pixel-Ring um den Nullpunkt, sechs Kästchen Radius: außen eine dunkle Reihe, innen der Balken.</summary>
        public static void Ring(Pinsel x, double r, double p, string edge, Func<int, int, string> on, string off)
        {
            const int n = 6;
            double c = r / n;
            var by = new Dictionary<string, Pinsel>();
            for (int i = -n; i < n; i++)
                for (int j = -n; j < n; j++)
                {
                    double a = i + .5, b = j + .5, d = Math.Sqrt(a * a + b * b);
                    if (d > n + .1 || d < n - 2.5) continue;
                    double u = (Math.Atan2(b, a) + Math.PI / 2 + Pinsel.Tau) % Pinsel.Tau / Pinsel.Tau;
                    For(x, by, d > n - .9 ? edge : u < p ? on(i, j) : off).Box(i * c, j * c, c + .12, c + .12);
                }
            foreach (var q in by) q.Value.Fill(q.Key);
        }
    }
}
