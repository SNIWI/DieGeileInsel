using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Minecraft: alles aus Blöcken, je nach Biom (Effekte/Welten/Biome.cs) oben Gras, Sand oder Schnee, darunter Erde und Stein. Bei einem Hinweis setzt sich die Island Block für Block zusammen.</summary>
    public sealed class MinecraftSkin : GameSkin
    {
        static readonly FontFamily font = new FontFamily("Consolas, Cascadia Mono, Segoe UI");
        public override FontFamily Font => font;
        public override double FontScale => 0.91;
        public override double Wider => 1.13;
        public override string Battery => "F1 M 0,-1.4 L 6,1.9 V 8.6 L 0,12 L -6,8.6 V 1.9 Z M 6,1.9 L 0,5.2 L -6,1.9 M 0,5.2 V 12";
        public override Ink BatteryLine(GameLook look, bool full) => full ? "#2c5a14" : "#86E04Aaa";
        public override bool OwnDark => true;
        public override bool Grows => true;
        public override (double, double, double) Cover => (0.6, 0.56, 0.44);

        static string Of(string[] c, double z) => c[Math.Min(c.Length - 1, (int)(z * c.Length))];

        /// <summary>Ein Block: Ecke, Spalte (0 = rechts der Mitte), Reihe, Tiefe unter der Oberkante und ob er am Rand sitzt.</summary>
        struct Block { public double X, Y; public int I, J, D; public bool Edge; }
        static readonly Dictionary<(int, int, int, int, bool, bool), List<Block>> grids = new Dictionary<(int, int, int, int, bool, bool), List<Block>>();

        /// <summary>Raster der Form aus Kästchen der Größe c, um die Mitte ausgerichtet. edgeOnly = nur die am Rand (große Seiten).</summary>
        static List<Block> Grid(SkinFrame g, double c, bool edgeOnly)
        {
            int nx = Math.Max((int)Math.Round(g.H / c), (int)Math.Round(g.W / (2 * c)) * 2), ny = Math.Max(1, (int)Math.Round(g.H / c));
            double r = Math.Min(g.R.BottomLeft, ny * c / 2);
            var key = (nx, ny, (int)Math.Round(r), (int)(c * 10), g.Notch, edgeOnly);
            if (grids.TryGetValue(key, out var o)) return o;
            bool In(int i, int j)
            {
                if (i < 0 || j < 0 || i >= nx || j >= ny) return false;
                double px = Math.Abs((i + .5) * c - nx * c / 2), py = (j + .5) * c - ny * c / 2;
                if (g.Notch) py = Math.Max(0, py);   // oben gerade am Bildschirmrand
                double qx = Math.Max(px - (nx * c / 2 - r), 0), qy = Math.Max(Math.Abs(py) - (ny * c / 2 - r), 0);
                return qx * qx + qy * qy <= r * r;
            }
            o = new List<Block>();
            for (int i = 0; i < nx; i++)
            {
                int top = -1;
                for (int j = 0; j < ny; j++)
                {
                    if (!In(i, j)) continue;
                    if (top < 0) top = j;
                    bool open = !In(i - 1, j) || !In(i + 1, j) || !In(i, j + 1) || !g.Notch && !In(i, j - 1);
                    if (open || !edgeOnly) o.Add(new Block { X = (i - nx / 2.0) * c, Y = j * c, I = i - nx / 2, J = j, D = g.Notch ? 9 : j - top, Edge = open });
                }
            }
            if (grids.Count > 60) grids.Clear();
            return grids[key] = o;
        }

        static string ColorOf(Block b, bool notch, Biome e)
        {
            string[] dirt = e.Dirt, stone = e.Inner, grass = e.Top;
            double z = Rnd(b.I, b.J + 3), n = Rnd(b.I, b.J + 9);
            if (notch) return b.J < 1 ? "#000000" : b.Edge ? Of(dirt, n) : Of(stone, n);
            if (b.D == 0 || b.D == 1 && z > .42) return Of(grass, z);
            return b.D <= 1 || b.D == 2 && z > .45 || b.D == 3 && z > .86 ? Of(dirt, n) : Of(stone, n);
        }

        /// <summary>Alle Blöcke, je Farbe ein Pfad. Solange die Form wächst, fallen die äußeren von oben herein.</summary>
        static void Lay(Pinsel x, SkinFrame g, double c, bool edgeOnly)
        {
            var e = g.Look.Place.Biome;
            string mark = ((Ink)g.B).With("99").Hex;
            var by = new Dictionary<string, Pinsel>();
            Pinsel For(string col) { if (!by.TryGetValue(col, out var p)) by[col] = p = new Pinsel(x.Dc) { Alpha = x.Alpha }.Begin(); return p; }
            foreach (var b in Grid(g, c, edgeOnly))
            {
                double lift = 0;
                if (g.Grow < 1)
                {
                    double k = Cl((g.W / 2 + 4 - Math.Abs(b.X)) / (g.W / 2) + g.Grow * 1.5 - .5);
                    k = Cl(k * 1.7 - .7 * Rnd((int)Math.Floor(b.I / 3.0), b.J / 3 + 5));
                    if (k < .08) continue;
                    lift = Math.Round((1 - k) * (1 - k) * 34 / 3) * 3;
                }
                double px = g.W / 2 + b.X, py = b.Y - lift;
                if (g.Dark)
                {
                    double z = Rnd(b.I, b.J + 3);
                    For("#000000").Box(px - .2, py - .2, c + .4, c + .4);
                    if (!(b.D == 0 || b.D == 1 && z > .42) && b.D <= 2 && z > .5) For(mark).Box(px + 1.4, py + 1.4, c - 2.8, c - 2.8);
                    continue;
                }
                For(ColorOf(b, g.Notch, e)).Box(px, py, c + .15, c + .15);
            }
            foreach (var p in by) p.Value.Fill(p.Key);
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Rect(0, 0, g.W, g.H, g.Dark || g.Notch ? "#000000" : "#1b1b1f");
            if (g.H > 220) return;   // Seite geht auf: gleich liegt die Landschaft darüber
            Lay(x, g, 6, false);
            if (g.Mini) return;
            foreach (var b in Grid(g, 6, false))   // Erz blinkt an den Rändern, bei Hinweisen auch in der Mitte
            {
                if (b.D < 4 || Rnd(b.I * 3 + 1, b.J) < .94) continue;
                bool low = b.J * 6 > g.H - 18, side = b.X > g.W / 2 - 60 || b.X < -g.W / 2 + 40;
                double at = side && !low ? .55 : low ? (side ? .55 : 0) + (side ? .45 : .9) * g.Act : 0;   // in der Mitte nur unten, dort steht kein Text
                if (at < .05 || g.Grow < 1) continue;
                Ink c = b.I % 2 != 0 ? g.A : (Ink)g.Look.Place.Biome.Ore;
                x.Save(); x.Alpha *= at;
                x.Begin().Box(g.W / 2 + b.X + 1, b.Y + 1, 4, 4);
                x.Glow(c, 4 + 8 * g.Act, () => x.Fill(c)).Restore();
            }
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            x.Join = PenLineJoin.Miter;
            if (g.Page < .99)
            {
                x.Save(); x.Alpha *= 1 - g.Page;
                Frame(x, g, 6, 2.4);
                if (!g.Mini && !g.Notch && g.Deco > .02 && g.Grow >= 1 && g.Look.Place.Biome.Plants is { } plants)
                {
                    x.Alpha *= g.Deco;
                    foreach (var (i, parts) in plants)   // Gras, Blumen, Kakteen oben drauf
                    {
                        double a = g.W / 2 + i * 6;
                        if (a < g.H * .6 || a > g.W - g.H * .6) continue;
                        foreach (var (px, py, w, h, col, second) in parts) x.Rect(a + px * 3, py * 3, w * 3, h * 3, g.Dark ? ((Ink)(second ? g.B : g.A)).With("d0") : col);
                    }
                }
                x.Restore();
            }
            if (g.Page > .01) { x.Save(); x.Alpha *= g.Page; Frame(x, g, 8, 2.4); x.Restore(); }
        }

        /// <summary>Die Blöcke am Rand noch einmal über dem Inhalt, mit dunkler (oder leuchtender) Kontur: So wird die runde Form eckig.</summary>
        static void Frame(Pinsel x, SkinFrame g, double c, double line)
        {
            var o = new Pinsel(x.Dc) { Alpha = x.Alpha }.Begin();
            foreach (var b in Grid(g, c, true))
            {
                double l = g.Grow < 1 && Math.Abs(b.X) > g.W * .5 * g.Grow ? 0 : line;
                if (l > 0) o.Box(g.W / 2 + b.X - l, b.Y - (g.Notch && b.J == 0 ? 0 : l), c + 2 * l, c + 2 * l);
            }
            if (g.Dark) o.Glow(g.Circle ? g.B : g.A, 6, () => o.Fill(g.Circle ? g.B : g.A)); else o.Fill("#101012");
            Lay(x, g, c, true);
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            double r = m + w * .7, c = r / 5;
            var on = new Pinsel(x.Dc) { Alpha = x.Alpha }.Begin();
            var off = new Pinsel(x.Dc) { Alpha = x.Alpha }.Begin();
            for (int i = -5; i < 5; i++)
                for (int j = -5; j < 5; j++)
                {
                    double a = i + .5, b = j + .5, d = Math.Sqrt(a * a + b * b);
                    if (d > 5.15 || d < 3.9) continue;
                    double u = Frac((Math.Atan2(b, a) + Math.PI / 2 + Tau) / Tau);
                    (u < p ? on : off).Box(i * c, j * c, c * (k.Dark ? .86 : 1) + .1, c * (k.Dark ? .86 : 1) + .1);
                }
            off.Fill(k.Dark ? "#2a2119" : k.Place.Biome.Dirt[0]);
            if (k.Dark) on.Glow(k.A, 5, () => on.Fill(k.A)); else on.Fill(k.A);
        }

        static readonly (int A, int B, int N)[] clouds = { (8, 13, 9), (11, 12, 4), (30, 10, 8), (33, 9, 3), (60, 16, 9), (62, 15, 4) };

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            const int c = 8;
            var e = k.Place.Biome;
            string key = "mc:" + (k.World?.Key ?? "plains");
            x.Dark = k.Dark; x.A1 = k.A; x.B1 = k.B;
            x.Join = PenLineJoin.Miter;
            Land.Still(x, key + "/" + top, y =>
            {
                int last = -1;
                for (int j = (int)Math.Floor(top / c); j < 32 && !y.Dark; j++)   // jedes Band bis nach unten, sonst blitzen Fugen durch
                {
                    int at = Math.Max(0, Math.Min(e.Sky.Length - 1, (int)Math.Floor(j / 26.0 * e.Sky.Length)));
                    if (at != last) y.Rect(-4, j * c, 576, 32 * c + .3 - j * c, e.Sky[last = at]);
                }
                if (e.Sun == null) return;
                if (y.Dark) Land.Stamp(y, Land.Blocks(56, 11, 4, 4, ""));
                else y.Rect(448, 88, 32, 32, e.Sun[0]).Rect(456, 96, 16, 16, e.Sun[1]);
            });
            int move = (int)Math.Floor(t * .8);
            if (e.Clouds != null && !k.Dark) foreach (var (a, b, n) in clouds) x.Rect(((a + move) % 80 - 5) * c, b * c, n * c, c, e.Clouds);
            e.Back?.Invoke(x, e.At, t);
            Land.Still(x, key, y =>
            {
                if (y.Dark)
                {
                    y.Join = PenLineJoin.Miter;
                    y.Begin().M(-9, 262);
                    for (int i = 0; i < 71; i++) y.L(i * c, e.At(i) * c).L(i * c + c, e.At(i) * c);
                    y.L(577, 262).Z().Fill("#030405"); y.Glow(y.B1, 9, () => y.Line(y.B1, 1.6));
                    return;
                }
                for (int i = 0; i < 71; i++)
                    for (int j = e.At(i); j < 33; j++)
                    {
                        double z = Rnd(i, j); int d = j - e.At(i);
                        y.Rect(i * c, j * c, c + .3, c + .3, d == 0 ? Of(e.Top, z) : d < 3 || d == 3 && z > .5 ? Of(e.Dirt, z) : z > .955 ? e.Ore : Of(e.Rock, z));
                    }
            });
            e.Front?.Invoke(x, e.At, t);
        }
    }
}
