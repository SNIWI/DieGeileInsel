using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>
    /// Mal-Helfer der Welten: Berge, Bäume, Wolken, Wasser, Blöcke. Eine Zeichnung gilt für beide Fälle: farbig gefüllt, im Dark Mode
    /// schwarz mit leuchtendem Umriss in einer der beiden Farben (second = die zweite). Die Welt ist 568 breit, der Boden liegt bei 256.
    /// </summary>
    static class Land
    {
        public const double Tau = Math.PI * 2;
        const string Night = "#030405";

        // ---------------- Grundlagen ----------------
        public static double Rnd(double i, double s = 1) { double v = Math.Sin(i * 127.1 + s * 311.7) * 43758.5453; return v - Math.Floor(v); }
        public static double Cl(double v, double a = 0, double b = 1) => Math.Max(a, Math.Min(b, v));
        /// <summary>0 in der Mitte, 1 an den Enden.</summary>
        public static double Ends(double u) => Math.Abs(u - .5) * 2;
        /// <summary>Abstand vom Winkel und Vorzeichen wie in der Vorlage: Rest immer ab 0.</summary>
        public static int Mod(int a, int n) => (a % n + n) % n;
        public static T Of<T>(double i, params T[] c) => c[Math.Max(0, Math.Min(c.Length - 1, (int)i))];
        /// <summary>Farbe nach Zufallswert 0 bis 1.</summary>
        public static string Pick(string[] c, double z) => c[Math.Min(c.Length - 1, (int)Math.Floor(z * c.Length))];
        public static Geometry G(string data) => GameArt.G("F1 " + data);
        public static IEnumerable<(int, T)> Nr<T>(params T[] v) { for (int i = 0; i < v.Length; i++) yield return (i, v[i]); }
        static Ink Glow(Pinsel x, int second) => second != 0 ? x.B1 : x.A1;

        /// <summary>Aktuellen Pfad malen; rim = dunkler Rand im farbigen Bild.</summary>
        public static void Put(Pinsel x, Paint fill, int second = 0, double w = 1.5, string rim = null)
        {
            if (x.Dark) { x.Fill(Night); var c = Glow(x, second); x.Glow(c, 7, () => x.Line(c, w)); return; }
            if (fill.Brush != null) x.Fill(fill.Brush); else x.Fill(fill.Ink);
            if (rim != null) x.Line(rim, 1.2);
        }
        public static void Put(Pinsel x, Geometry g, Paint fill, int second = 0, double w = 1.5, string rim = null) => Put(x.Use(g), fill, second, w, rim);

        /// <summary>Aktuellen Pfad nachziehen, mit Lichthof im Dark Mode oder wenn blur angegeben ist.</summary>
        public static void Stroke(Pinsel x, string c, double w, int second = 0, double blur = 0)
        {
            Ink q = x.Dark ? Glow(x, second) : (Ink)c;
            if (x.Dark || blur > 0) x.Glow(q, blur > 0 ? blur : 6, () => x.Line(q, x.Dark ? Math.Min(w, 1.8) : w)); else x.Line(q, w);
        }

        /// <summary>Verschoben, skaliert und gedreht malen.</summary>
        public static void At(Pinsel x, double cx, double y, double s, Action draw, double turn = 0)
        {
            x.Save().Move(cx, y).Scale(s, s);
            if (turn != 0) x.Turn(turn);
            draw();
            x.Restore();
        }

        public static void Dot(Pinsel x, double cx, double cy, double r, Ink c) => x.Begin().Arc(cx, cy, Math.Max(0, r)).Fill(c);
        public static Pinsel Poly(Pinsel x, params double[] v) => x.Begin().Go(v).Z();
        public static Brush Lg(double x0, double y0, double x1, double y1, params string[] c) => Pinsel.Lg(x0, y0, x1, y1, c);

        /// <summary>Lichtkreis, der nach außen verschwindet (nur im farbigen Bild).</summary>
        public static void Shine(Pinsel x, double cx, double cy, double r, string c, string alpha = "b0")
        {
            if (x.Dark) return;
            var k = ((Ink)c).C;
            var b = new RadialGradientBrush(((Ink)c).With(alpha).C, Color.FromArgb(0, k.R, k.G, k.B));
            b.Freeze();
            x.Dc.DrawEllipse(b, null, new Point(cx, cy), r, r);
        }

        /// <summary>Festes einfrieren; Dark Mode und Farben gelten auch darin.</summary>
        public static void Still(Pinsel x, string key, Action<Pinsel> paint) =>
            GameSkin.Freeze(x, key + (x.Dark ? "+" : ""), y => { y.Dark = x.Dark; y.A1 = x.A1; y.B1 = x.B1; paint(y); });

        public static List<(int I, int J, string C)> Join(params IEnumerable<(int, int, string)>[] parts)
        {
            var o = new List<(int, int, string)>();
            foreach (var p in parts) o.AddRange(p);
            return o;
        }
        public static Pinsel Poly(Pinsel x, (int X, int Y)[] p) { x.Begin(); foreach (var (a, b) in p) x.L(a, b); return x.Z(); }

        // ---------------- Himmel ----------------
        /// <summary>Verlauf von oben nach unten; der Himmel reicht so weit hinauf wie die Seite.</summary>
        public static void Heaven(Pinsel x, double top, params string[] c)
        {
            if (!x.Dark) x.Begin().Box(-4, top - 4, 576, 264 - top).Fill(Pinsel.Lg(0, Math.Min(0, top * .6), 0, 256, c));
        }

        public static void Disc(Pinsel x, double cx, double cy, double r, string c, int second = 0, double blur = 0)
        {
            x.Begin().Arc(cx, cy, r);
            if (blur > 0 && !x.Dark) x.Glow(c, blur, () => x.Fill(c)); else Put(x, c, second, 1.8);
        }

        public static void Stars(Pinsel x, int n, string c, double t, double high = 150)
        {
            for (int i = 0; i < n; i++)
            {
                double a = x.Alpha;
                x.Alpha = a * (.35 + .55 * Math.Abs(Math.Sin(t * .7 + i * 2.1)));
                Dot(x, Rnd(i, 1) * 568, Rnd(i, 2) * high, .7 + 1.3 * Rnd(i, 4), x.Dark ? i % 2 != 0 ? x.A1 : x.B1 : c);
                x.Alpha = a;
            }
        }

        public static void Puff(Pinsel x, double cx, double cy, double s, string c, int second = 0) =>
            At(x, cx, cy, s, () => Put(x, G("M -26,6 C -34,6 -34,-5 -25,-5 C -25,-14 -12,-16 -8,-9 C -3,-17 12,-15 12,-6 C 20,-10 30,-4 26,6 Z"), c, second, 1.3));

        public static void Mist(Pinsel x, double y, double h, string c)
        {
            if (!x.Dark) x.Begin().Box(-4, y, 576, h).Fill(Pinsel.Lg(0, y, 0, y + h, c + "00", c, c + "00"));
        }

        // ---------------- Boden ----------------
        /// <summary>Zackiger Berggrat; snow = Farbe der Kappen.</summary>
        public static void Ridge(Pinsel x, double y, double amp, double step, double seed, string f, string snow = null, int second = 0)
        {
            var p = new List<Point>();
            for (int i = -1; i <= 568 / step + 1; i++) p.Add(new Point(i * step + step * .35 * (Rnd(i, seed + 3) - .5), y - (i % 2 != 0 ? amp * (.55 + .45 * Rnd(i, seed)) : amp * .22 * Rnd(i, seed + 7))));
            x.Begin().M(-9, 262);
            foreach (var q in p) x.L(q.X, q.Y);
            Put(x.L(577, 262).Z(), f, second);
            if (snow == null) return;
            for (int i = 1; i < p.Count - 1; i++)
            {
                double a = p[i].X, b = p[i].Y, d = amp * .34;
                if (b > p[i - 1].Y || b > p[i + 1].Y) continue;
                Point Q(Point e) { double k = Math.Min(.7, d / Math.Max(1, e.Y - b)); return new Point(a + (e.X - a) * k, b + (e.Y - b) * k); }
                Point l = Q(p[i - 1]), r = Q(p[i + 1]);
                Put(Poly(x, a, b, r.X, r.Y, r.X - (r.X - a) * .45, r.Y - d * .3, a + 1, b + d * .95, l.X + (a - l.X) * .5, l.Y - d * .28, l.X, l.Y), snow, 1, 1.2);
            }
        }

        public static void Hills(Pinsel x, double y, double amp, double k, double ph, string f, int second = 0)
        {
            x.Begin().M(-9, 262);
            for (int i = 0; i <= 72; i++) { double u = i / 72.0; x.L(u * 568, y - amp * (.6 * Math.Sin(u * k + ph) + .4 * Math.Sin(u * k * 2.3 + ph * 2))); }
            Put(x.L(577, 262).Z(), f, second);
        }

        /// <summary>Düne: weicher Anstieg, scharfe Kante, Schattenseite.</summary>
        public static void Dune(Pinsel x, double cx, double y, double w, double h, string f, string shade, int second = 0)
        {
            Put(x.Begin().M(cx - w, 262).L(cx - w, y + h).B(cx - w * .5, y + h * .9, cx - w * .2, y + h * .1, cx, y).B(cx + w * .3, y + h * .5, cx + w * .5, y + h * .9, cx + w, y + h).L(cx + w, 262).Z(), f, second);
            if (!x.Dark) x.Begin().M(cx, y).B(cx + w * .3, y + h * .5, cx + w * .5, y + h * .9, cx + w, y + h).L(cx + w * .2, y + h).B(cx + w * .1, y + h * .6, cx - w * .02, y + h * .4, cx, y).Fill(shade);
        }

        /// <summary>Wasserfläche mit Glanzstrichen.</summary>
        public static void Flood(Pinsel x, double y, string c, double t, string shine = null, double a = 1.6, double k = .7, double v = 1.2, int second = 0)
        {
            x.Begin().M(-9, 262);
            for (int i = 0; i <= 72; i++) x.L(i / 72.0 * 568, y + a * Math.Sin(i * k + t * v));
            Put(x.L(577, 262).Z(), c, second);
            if (x.Dark || shine == null) return;
            double full = x.Alpha;
            for (int i = 0; i < 14; i++)
            {
                double p = Rnd(i, 2) * 568, q = y + 8 + Rnd(i, 3) * (250 - y), l = 8 + 22 * Rnd(i, 5);
                x.Alpha = full * (.25 + .5 * Math.Abs(Math.Sin(t * .8 + i)));
                x.Begin().M(p - l, q).L(p + l, q).Line(shine, 1.6);
            }
            x.Alpha = full;
        }

        /// <summary>Halme, die sich im Wind wiegen; je Farbe ein Pfad.</summary>
        public static void Blades(Pinsel x, double y, string[] c, double t, double h = 15, int n = 120, double l = 2.3)
        {
            int kinds = x.Dark ? 4 : c.Length;
            for (int k = 0; k < kinds; k++)
            {
                x.Begin();
                for (int i = 0; i < n; i++)
                {
                    if ((x.Dark ? (i % 3 != 0 ? 0 : 1) + (i % 2 != 0 ? 0 : 2) : i % c.Length) != k) continue;
                    double u = i / (double)n, a = u * 568 + 3 * Rnd(i, 3), H = h * (.6 + .6 * Rnd(i, 2)), s = (Math.Sin(t * 1.7 + u * 11) + .4 * Math.Sin(t * 3 + u * 23)) * H * .16;
                    x.M(a, y + 2).Q(a + s * .3, y - H * .6, a + s + (Rnd(i, 6) - .5) * 4, y - H);
                }
                x.Line(x.Dark ? (k % 2 == 0 ? x.A1 : x.B1).With(k < 2 ? "90" : "50") : (Ink)c[k], l);
            }
        }

        /// <summary>Wasserfall: Streifen, die nach unten laufen.</summary>
        public static void Falls(Pinsel x, double cx, double y0, double y1, double w, string c, double t)
        {
            x.Save();
            x.Begin().Box(cx - w / 2, y0, w, y1 - y0);
            if (x.Dark) x.Fill(Night); else x.Fill(Pinsel.Lg(0, y0, 0, y1, c, "#ffffffd0"));
            x.Clip().Begin();
            for (int i = 0; i < w / 6; i++)
            {
                double len = 14 + 20 * Rnd(i, 2), step = len + 9, at = cx - w / 2 + 3 + i * 6;
                for (double y = y0 - step + (t * 70 + 40 * Rnd(i, 3)) % step; y < y1; y += step) x.M(at, y).L(at, y + len);
            }
            x.Line(x.Dark ? x.A1 : "#ffffffb0", x.Dark ? 1.3 : 2).Restore();
        }

        /// <summary>Schwebende Insel: Fels unten, Boden oben.</summary>
        public static void Floating(Pinsel x, double cx, double cy, double w, string rock, string ground, int second = 0)
        {
            x.Begin().M(cx - w, cy);
            for (int i = 1; i < 9; i++) x.L(cx - w + i * w * 2 / 9, cy + Math.Sin(i / 9.0 * Math.PI) * w * .75 * (.6 + .6 * Rnd(i, Math.Round(cx))) + 3);
            Put(x.L(cx + w, cy).Z(), rock, 1);
            Put(x.Begin().Round(cx - w * 1.03, cy - 5, w * 2.06, 8, 4), ground, second);
        }

        // ---------------- Pflanzen und Bauten ----------------
        public static void Fir(Pinsel x, double cx, double y, double s, string f, string trunk, string snow = null) => At(x, cx, y, s, () =>
        {
            if (!x.Dark) x.Rect(-2.4, -3, 4.8, 6, trunk);
            Put(x, G("M 0,-44 L 9,-29 L 5,-30 L 14,-15 L 8,-17 L 18,-2 L -18,-2 L -8,-17 L -14,-15 L -5,-30 L -9,-29 Z"), f);
            if (snow != null && !x.Dark) x.Use(G("M 0,-44 L 5,-35.6 L 0,-37 L -5,-35.6 Z M -8,-24.6 L 0,-28 L 9,-23.4 L 3,-24.6 L -2,-22.6 Z M -12,-11 L -2,-15 L 13,-9.6 L 4,-10.6 L -4,-8.6 Z")).Fill(snow);
        });

        public static void Tree(Pinsel x, double cx, double y, double s, string trunk, string f, string light, int second = 0) => At(x, cx, y, s, () =>
        {
            Put(x, G("M -3,2 L -2,-18 L 2,-18 L 3.4,2 Z"), trunk, 1, 1.2);
            foreach (var (a, b, r) in new[] { (0.0, -30.0, 15.0), (-11, -22, 10), (11, -22, 10.6) }) Put(x.Begin().Arc(a, b, r), f, second, 1.3);
            if (!x.Dark) foreach (var (a, b, r) in new[] { (-3.0, -34.0, 8.0), (-12, -25, 5), (9, -26, 5.4) }) Dot(x, a, b, r, light);
        });

        public static void Palm(Pinsel x, double cx, double y, double s, string trunk, string f, double t = 0) => At(x, cx, y, s, () =>
        {
            double w = Math.Sin(t * 1.1 + cx) * 1.6;
            Put(x.Begin().M(-2.6, 2).Q(3, -20, 5 + w * .5, -40).L(8 + w * .5, -40).Q(7, -18, 3, 2).Z(), trunk, 1, 1.1);
            for (int i = 0; i < 6; i++)
            {
                double a = -3 + i * .6, c = Math.Cos(a), v = Math.Sin(a);
                Put(x.Begin().M(6 + w * .5, -41).Q(6 + c * 13.2, -47 + v * 19.8, 6 + c * 22 + w, -32 + v * 12.1).Q(6 + c * 11, -41 + v * 11, 6 + w * .5, -41), f, 0, 1.1);
            }
        });

        public static void Shroom(Pinsel x, double cx, double y, double s, string stem, string hat, string dots = null, int second = 0) => At(x, cx, y, s, () =>
        {
            Put(x, G("M -4,2 C -3,-8 -3,-12 -4,-18 L 4,-18 C 3,-12 3,-8 4,2 Z"), stem, 1, 1.1);
            Put(x, G("M -17,-16 C -17,-34 17,-34 17,-16 C 10,-13 -10,-13 -17,-16 Z"), hat, second, 1.4);
            if (x.Dark || string.IsNullOrEmpty(dots)) return;
            x.Begin();
            foreach (var (a, b, r) in new[] { (-8.0, -22.0, 3.0), (2, -26, 3.6), (10, -20, 2.4), (-1, -18, 1.8) }) x.Oval(a, b, r, r * .8);
            x.Fill(dots);
        });

        public static void Pillar(Pinsel x, double cx, double y, double w, double h, string f, bool broken, int second = 0)
        {
            x.Begin();
            if (broken) x.M(cx - w / 2, y).L(cx - w / 2, y - h * .92).L(cx - w * .2, y - h).L(cx + w * .1, y - h * .9).L(cx + w / 2, y - h * .97).L(cx + w / 2, y).Z();
            else x.Box(cx - w / 2, y - h, w, h).Box(cx - w * .74, y - h - 7, w * 1.48, 8).Box(cx - w * .7, y - 5, w * 1.4, 6);
            Put(x, f, second, 1.4);
            if (!x.Dark) x.Begin().M(cx - .2 * w, y - h * .86).L(cx - .2 * w, y - 6).M(cx + .12 * w, y - h * .86).L(cx + .12 * w, y - 6).Line("#00000030", 1.4);
        }

        /// <summary>Kleines Blatt mit Ansatz bei cx, cy.</summary>
        public static void Leaf(Pinsel x, double cx, double cy, double turn, double l, Ink c, Ink? rim = null, double b = .3)
        {
            x.Save().Move(cx, cy).Turn(turn);
            x.Begin().M(0, 0).Q(l * .5, -l * b * 1.5, l, 0).Q(l * .5, l * b * 1.5, 0, 0).Fill(c);
            if (rim is { } r) { x.Line(r, .9); x.Begin().M(0, 0).L(l * .8, 0).Line(r, .9); }
            x.Restore();
        }

        /// <summary>Klippe aus x, y, x, y … mit Schattenseite rechts.</summary>
        public static void Cliff(Pinsel x, string f, string shade, int second, params double[] v)
        {
            Put(Poly(x, v), f, second, 1.6);
            if (x.Dark || shade == null) return;
            double l = 9999, m = -9999;
            for (int i = 0; i < v.Length; i += 2) { l = Math.Min(l, v[i]); m = Math.Max(m, v[i]); }
            x.Save().Clip().Rect(l + (m - l) * .56, 0, m - l, 262, shade).Restore();
        }

        // ---------------- The Wind Waker ----------------
        /// <summary>Wolke mit Kringel, wie im Zeichentrick.</summary>
        public static void Curl(Pinsel x, double cx, double cy, double s, string c, string line)
        {
            if (x.Dark)
            {
                x.Begin().M(cx - s * 1.6, cy + s * .5).L(cx, cy + s * .5);
                for (int i = 0; i <= 30; i++) { double z = Math.PI / 2 - i / 30.0 * Tau * 1.4, q = s * .5 * (1 - i / 30.0 * .8); x.L(cx + Math.Cos(z) * q, cy + Math.Sin(z) * q); }
                Stroke(x, "", 1.8, 1);
                return;
            }
            WindWakerSkin.Cloud(x, cx, cy, s, c);
            x.Begin();
            for (int i = 0; i <= 26; i++) { double z = 1.2 + i / 26.0 * Tau * 1.2, q = s * .36 * (1 - i / 26.0 * .78); x.L(cx + Math.Cos(z) * q + s * .12, cy - s * .08 + Math.Sin(z) * q); }
            x.Line(line, 3);
        }

        /// <summary>Drei Reihen Wellen mit Schaumkante.</summary>
        public static void Sea(Pinsel x, double t, string[] c, double y0 = .62)
        {
            for (int i = 0; i < c.Length; i++)
            {
                x.Begin().M(-4, 260);
                for (int j = 0; j <= 71; j++) x.L(j * 8.0, 256 * (y0 + i * .11) - (1 - Math.Abs(Math.Sin(j / 71.0 * Tau * 3.4 + t * Of(i % 3, .8, -.6, .7) + i * 2))) * (5 + i * 1.6));
                x.L(572, 260).Z();
                if (x.Dark) { x.Fill(Night); var q = i % 2 != 0 ? x.B1 : x.A1; x.Glow(q, 8, () => x.Line(q, 1.7)); } else x.Fill(c[i]).Line("#ffffffd0", 2.4);
            }
        }

        /// <summary>Himmel in drei Stufen, jede 46 hoch; die oberste reicht bis top.</summary>
        public static void Bands(Pinsel x, double top, params string[] c)
        {
            if (!x.Dark) for (int i = 0; i < c.Length; i++) { double y = i > 0 ? i * 46 : Math.Min(0, top) - 4; x.Rect(-4, y, 576, 264 - y, c[i]); }
        }

        // ---------------- Blöcke ----------------
        /// <summary>Blockgruppe aus Spalte, Reihe und Farbe; im Dark Mode nur der gemeinsame Umriss.</summary>
        public static void Stamp(Pinsel x, IEnumerable<(int I, int J, string C)> blocks, int second = 0, double c = 8)
        {
            if (!x.Dark)
            {
                var last = new Dictionary<(int, int), string>();   // liegen zwei übereinander, gilt der spätere
                foreach (var (i, j, f) in blocks) last[(i, j)] = f;
                Pixel.Paint(x, last.Select(q => (q.Key.Item1, q.Key.Item2, q.Value)), c);
                return;
            }
            Pinsel Path(double e) { x.Begin(); foreach (var (i, j, _) in blocks) x.Box(i * c - e, j * c - e, c + 2 * e, c + 2 * e); return x; }
            var q = Glow(x, second);
            x.Glow(q, 6, () => Path(1.4).Fill(q));
            Path(.1).Fill(Night);
        }

        /// <summary>Rechteck aus Blöcken; f gibt die Farbe zu Spalte und Reihe.</summary>
        public static List<(int I, int J, string C)> Blocks(int i, int j, int w, int h, Func<int, int, string> f)
        {
            var o = new List<(int, int, string)>();
            for (int a = 0; a < w; a++) for (int b = 0; b < h; b++) o.Add((i + a, j + b, f(a, b)));
            return o;
        }
        public static List<(int I, int J, string C)> Blocks(int i, int j, int w, int h, string f) => Blocks(i, j, w, h, (a, b) => f);

        public static readonly string[] Wood = { "#6b4323", "#7a4f2b" }, Leaves = { "#3f8a24", "#4c9c2c", "#357a1e" };

        /// <summary>Laubbaum: Stamm in Spalte i auf Bodenhöhe g.</summary>
        public static void BlockTree(Pinsel x, int i, int g, int high, string[] trunk, string[] crown)
        {
            Stamp(x, Blocks(i, g - high, 1, high, (a, b) => trunk[b % 2 != 0 ? 0 : 1]), 1);
            var o = new List<(int, int, string)>();
            for (int a = -3; a <= 3; a++)
                for (int b = 0; b < 5; b++)
                    if (!(Math.Abs(a) == 3 && (b == 0 || b == 4) || b == 0 && Math.Abs(a) > 1)) o.Add((i + a, g - high - 4 + b, Pick(crown, Rnd(i + a, b))));
            Stamp(x, o);
        }

        /// <summary>Fichte, auf Wunsch verschneit.</summary>
        public static void BlockFir(Pinsel x, int i, int g, int h, string[] trunk, string[] crown, string snow)
        {
            Stamp(x, Blocks(i, g - 2, 1, 2, trunk[0]), 1);
            var o = new List<(int, int, string)>();
            for (int b = 0; b < h; b++)
            {
                int w = b == 0 ? 0 : b % 2 != 0 ? 1 + b / 3 : b / 3;
                for (int a = -w; a <= w; a++) o.Add((i + a, g - 2 - h + b, b == 0 || Math.Abs(a) == w && b % 2 != 0 ? snow : Pick(crown, Rnd(i + a, b))));
            }
            Stamp(x, o);
        }
    }
}
