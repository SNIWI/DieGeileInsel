using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using static DynamicIsland.Land;

namespace DynamicIsland
{
    /// <summary>Bauteile für die Welten der weiteren Zelda-Stile: Lichtschein, Feen, Baumstämme, Häuser, Wasserfarbe.</summary>
    static class HeroParts
    {
        /// <summary>Farben eines Stils tauschen, je Eintrag „alt neu“. Gilt für Rand, Fläche, Ring und Deko (Ink.Tint).</summary>
        public static Dictionary<string, string> Swap(params string[] pairs)
        {
            var o = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in pairs) o[p.Substring(0, 7)] = p.Substring(8);
            return o;
        }

        static readonly Dictionary<Color, Brush> beams = new Dictionary<Color, Brush>();
        /// <summary>Weicher Lichtschein, nach außen durchsichtig (nur im farbigen Bild).</summary>
        public static void Beam(Pinsel x, double cx, double cy, double r, Ink c)
        {
            if (x.Dark || x.Alpha < .02) return;
            if (!beams.TryGetValue(c.C, out var b))
            {
                if (beams.Count > 60) beams.Clear();
                beams[c.C] = b = new RadialGradientBrush(c.C, Color.FromArgb(0, c.C.R, c.C.G, c.C.B));
                b.Freeze();
            }
            if (x.Alpha < 1) x.Dc.PushOpacity(x.Alpha);
            x.Dc.DrawEllipse(b, null, new Point(cx, cy), r, r);
            if (x.Alpha < 1) x.Dc.Pop();
        }

        /// <summary>Kleine Lichter, die auf der Stelle tanzen.</summary>
        public static void Fairies(Pinsel x, (int X, int Y)[] at, double t, string c)
        {
            foreach (var (i, (a, b)) in Nr(at))
            {
                double u = a + 14 * Math.Sin(t * .6 + i * 2), v = b + 9 * Math.Sin(t * .9 + i * 3);
                Beam(x, u, v, 26, c + "90");
                x.Glow(c, 12, () => Dot(x, u, v, 2.6, x.Dark ? i % 2 != 0 ? x.A1 : x.B1 : (Ink)"#fff"));
            }
        }

        /// <summary>Baumstamm, der nach oben aus dem Bild reicht.</summary>
        public static void Trunk(Pinsel x, double a, double w, string f, int second) =>
            Put(x.Begin().M(a - w * 1.3, 262).Q(a - w * .5, 210, a - w * .5, 150).L(a - w * .5, -400).L(a + w * .5, -400).L(a + w * .5, 150).Q(a + w * .5, 210, a + w * 1.3, 262).Z(), f, second, 1.4);

        static readonly (double, double)[] two = { (.2, .72), (.62, .72) };
        /// <summary>Haus mit Spitzdach und hellen Fenstern; beam = Farbe des Fachwerks, door = 0 ohne Tür.</summary>
        public static void House(Pinsel x, double a, double y, double w, double h, string wall, string top, double t, string beam = null, double roof = 0, int door = 1, (double, double)[] lights = null)
        {
            Put(x.Begin().Box(a, y - h, w, h + 4), wall, 1, 1.4);
            if (!x.Dark && beam != null)
                x.Begin().M(a + 1.5, y - h).L(a + 1.5, y).M(a + w - 1.5, y - h).L(a + w - 1.5, y).M(a, y - h * .5).L(a + w, y - h * .5).M(a + w * .5, y - h).L(a + w * .5, y - h * .5).Line(beam, 3);
            Put(x.Begin().M(a - 7, y - h).L(a + w / 2, y - h - (roof > 0 ? roof : w * .6)).L(a + w + 7, y - h).Z(), top, 0, 1.5);
            foreach (var (p, q) in lights ?? two) x.Glow("#FFD98A", 7, () => x.Begin().Box(a + w * p, y - h * q, w * .18, h * .2).Fill(x.Dark ? x.A1 : (Ink)"#FFD98A"));
            if (door != 0) Put(x.Begin().Gate(a + w * .38, y - h * .36, w * .24, h * .36 + 2, w * .12), "#4a2c1c", 1, 1.2);
        }

        /// <summary>Zarte Flecken wie von Wasserfarbe.</summary>
        public static void Wash(Pinsel x, string[] c, double s = 3)
        {
            if (x.Dark) return;
            for (int i = 0; i < 14; i++) x.Begin().Oval(Rnd(i, s) * 568, Rnd(i, s + 2) * 200, 60 + 60 * Rnd(i, s + 4), 16 + 16 * Rnd(i, s + 5)).Fill(((Ink)c[i % c.Length]).With("16"));
        }

        /// <summary>Leuchtender Kreis aus wandernden Strichen: der Rand der Zeitblase.</summary>
        public static void TimeRing(Pinsel x, double cx, double cy, double r, double t)
        {
            double all = Tau * r;
            x.Begin();
            void Dash(double from, double to)
            {
                from = Math.Max(0, from) / r; to = Math.Min(all, to) / r;
                if (to > from) x.M(cx + Math.Cos(from) * r, cy + Math.Sin(from) * r).Arc(cx, cy, r, from, to);
            }
            for (double s = t * 20 % 36 - 36; s < all; s += 36) { Dash(s, s + 16); Dash(s + 24, s + 28); }
            x.Glow("#B98AFF", 14, () => x.Line(x.Dark ? x.A1 : (Ink)"#c8a0ff", x.Dark ? 2 : 3.4));
        }
    }
}
