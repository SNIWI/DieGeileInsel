using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Fallout: ein grüner Röhrenbildschirm im Metallgehäuse. Bei einem Hinweis geht die Röhre an, und der Text wird Zeichen für Zeichen getippt.</summary>
    public sealed class FalloutSkin : GameSkin
    {
        static readonly FontFamily font = new FontFamily("Consolas, Cascadia Mono, Segoe UI");
        public override FontFamily Font => font;
        public override double FontScale => 0.93;
        public override double Wider => 1.13;
        static readonly string cap = Teeth();
        static string Teeth()
        {
            var o = new System.Text.StringBuilder();
            for (int i = 0; i < 28; i++) { double a = i / 28.0 * Tau, r = i % 2 == 1 ? 7 : 6; o.Append(FormattableString.Invariant($"{(i == 0 ? "M" : "L")} {Math.Cos(a) * r:0.##},{5.3 + Math.Sin(a) * r:0.##} ")); }
            return o + "Z";
        }
        public override string Battery => cap;
        public override void BatteryMark(Pinsel x, GameLook look) { x.Begin().Arc(0, 5.3, 3.4).Line("#04120a", 1.3); x.Begin().Arc(0, 5.3, 1.1).Fill("#04120a"); }
        public override bool Grows => true;
        public override double GrowTime => 1.4;
        public override (double, double, double) Cover => (0.5, 0.52, 0.46);

        const string Glass = "#04120a";

        /// <summary>Bildschirm mit kleineren Ecken als die Island.</summary>
        static Pinsel Screen(Pinsel x, SkinFrame g, double e, bool start = true)
        {
            double r = Math.Max(4, 20 + 8 * g.Page - e), x0 = e, y0 = g.Notch ? -r : e, x1 = g.W - e, y1 = g.H - e;
            if (g.Notch && g.Corner == "left") x0 = -r;
            if (g.Notch && g.Corner == "right") x1 = g.W + r;
            if (start) x.Begin();
            return x.Round(x0, y0, x1 - x0, y1 - y0, r);
        }

        public override void Behind(Pinsel x, SkinFrame g)
        {
            bool dark = g.Dark; double act = g.Act * (1 - g.Page), ol = g.LeftOpen ? 13 : 6, or = g.RightOpen ? 13 : 6, v = 10, y0 = g.Notch ? -30 : -v;
            if (g.Page < .5 && !g.Notch && g.RightOpen)   // Antenne an der rechten Ecke
            {
                double ax = g.W + 5, bx = ax + 24, by = -7;
                x.Begin().M(ax, 16).L(bx, by).Line(dark ? g.A : (Ink)"#2b2f26", 4.4); if (!dark) x.Line("#aab09c", 2.2);
                if (act > .02)
                    for (int i = 0; i < 3; i++)
                    {
                        double u = Frac(g.T * .8 + i / 3.0), r = 6 + u * 18;
                        x.Begin().Arc(bx, by, r, -.36, .36).M(bx - Math.Cos(.36) * r, by + Math.Sin(.36) * r).Arc(bx, by, r, Math.PI - .36, Math.PI + .36).Line(((Ink)g.A).Fade(act * (1 - u)), 2.4);
                    }
                x.Begin().Arc(bx, by, 3.2 + act * (1 + Math.Sin(g.T * 9)));
                x.Glow(g.A, 9 + 6 * act, () => x.Fill(g.A));
            }
            foreach (var (s, on) in new[] { (-ol - 6, g.LeftOpen), (g.W + or - 2, g.RightOpen) }) if (on) x.Begin().Round(s, g.H * .32, 8, g.H * .36, 2).Fill(dark ? "#000000" : "#2f3329").Line(dark ? g.A : (Ink)"#15170f", 1.3);
            x.Begin().Round(-ol, y0, g.W + ol + or, g.H + v - y0, 26 + 8 * g.Page);
            if (dark) x.Fill("#000000").Line(((Ink)g.A).Fade(.56), 1.6);
            else
            {
                x.Fill(Pinsel.Lg(0, -v, 0, g.H + v, "#a3a88f", "#6d7360", "#4a4f40", "#5d6351")).Line("#1d1f18", 2);
                for (int i = 0; i < 9; i++) x.Begin().Oval(6 + Rnd(i, 3) * (g.W - 12), i % 2 == 1 && !g.Notch ? 2 - v : g.H + v - 3, 5 + Rnd(i, 5) * 9, 2).Fill("#8a5a2c55");   // Rost
            }
            foreach (var (a, b, on) in new[] { (-ol + 9, -1.0, !g.Notch && g.LeftOpen), (g.W + or - 9, -1, !g.Notch && g.RightOpen), (-ol + 9, g.H + 1, g.LeftOpen), (g.W + or - 9, g.H + 1, g.RightOpen) })
            {
                if (!on) continue;
                x.Begin().Arc(a, b, 4).Fill(dark ? "#0b2a15" : "#2b2e25"); x.Begin().Arc(a, b, 2.9).Fill(dark ? g.A : (Ink)"#b9bda6");
                x.Begin().M(a - 2, b - 1.4).L(a + 2, b + 1.4).Line("#1d1f18", 1);
            }
        }

        public override void Fill(Pinsel x, SkinFrame g)
        {
            x.Rect(0, 0, g.W, g.H, Glass);
            double r = g.W * .56;
            x.Begin().Box(0, 0, g.W, g.H).Fill(Halo(g.W / 2, g.H / 2, r, "#14522b", "#04120a00"));
            x.Rect(0, g.T * 26 % (g.H + 40) - 26, g.W, 20, "#3DFF7C14");
            for (double y = 0; y < g.H; y += 3) x.Rect(0, y, g.W, 1.3, "#00000052");
            if (g.Notch) x.Begin().Box(0, 0, g.W, g.H * .5).Fill(Pinsel.Lg(0, 0, 0, g.H * .5, "#000000", "#00000000"));
        }

        /// <summary>Röhre geht an (ein Strich, der aufklappt), danach tippt ein Block den Inhalt frei.</summary>
        static void Tube(Pinsel x, SkinFrame g)
        {
            double a = Cl(g.Grow / .1), b = Cl((g.Grow - .1) / .24), c = Cl((g.Grow - .34) / .62);
            x.Save().Use(g.Outline(0)).Clip();
            if (c < 1)
            {
                double at = g.H * .5 + Math.Floor(c * (g.W - g.H * .5) / 11) * 11;
                x.Rect(at, 0, g.W - at, g.H, "#062012");
                for (double y = 0; y < g.H; y += 3) x.Rect(at, y, g.W - at, 1.3, "#00000052");
                if (b >= 1) x.Rect(at + 2, g.H / 2 - 13, 9, 26, g.B);
            }
            if (b < 1)
            {
                double h = 2 + b * b * g.H;
                x.Rect(0, 0, g.W, (g.H - h) / 2, "#010502").Rect(0, (g.H + h) / 2, g.W, (g.H - h) / 2, "#010502");
                x.Rect(g.W / 2 * (1 - a), (g.H - h) / 2, g.W * a, h, ((Ink)g.B).Fade(1 - b));
            }
            x.Restore();
        }

        public override void Rim(Pinsel x, SkinFrame g)
        {
            if (g.Circle)
            {
                x.Use(g.Outline(1));
                if (g.Dark) { x.Glow(g.A, 6, () => x.Line(((Ink)g.A).Fade(.75), 1.6)); return; }
                x.Line("#1d1f18", 5.4).Line("#8b9079", 3.2);
                x.Use(g.Outline(4)).Line(((Ink)g.A).Fade(.55), 1);
                return;
            }
            var corner = new List<double>();
            {
                double r = 20 + 8 * g.Page;   // Umriss des Bildschirms als Punkte, nur um die Ecken zu füllen
                bool l = !g.Notch || g.Corner != "left", q = !g.Notch || g.Corner != "right";
                void Turn(double cx, double cy, double from) { for (int i = 0; i <= 6; i++) { double z = from + i / 6.0 * Math.PI / 2; corner.Add(cx + Math.Cos(z) * r); corner.Add(cy + Math.Sin(z) * r); } }
                void At(double a, double b) { corner.Add(a); corner.Add(b); }
                if (g.Notch) { At(0, 0); At(g.W, 0); } else { Turn(r, r, Math.PI); Turn(g.W - r, r, -Math.PI / 2); }
                if (q) Turn(g.W - r, g.H - r, 0); else At(g.W, g.H);
                if (l) Turn(r, g.H - r, Math.PI / 2); else At(0, g.H);
            }
            Corners(x, g, corner.ToArray()).Fill(g.Dark ? "#000000" : Glass);
            if (g.Grow < 1 && !g.Mini && g.Page < .5) Tube(x, g);
            x.Save();
            if (g.Notch) x.Begin().Box(-6, 0, g.W + 12, g.H + 8).Clip();
            if (!g.Dark) Screen(x, g, 0).Line("#14160f", 5);
            Screen(x, g, 3.4); x.Glow(g.A, 8, () => x.Line(((Ink)g.A).Fade(g.Dark ? 1 : .75), 1.5));
            if (g.Page < .5) { Screen(x, g, 4).Clip(); Poly(x, g.W * .62, 0, g.W * .78, 0, g.W * .7, g.H, g.W * .54, g.H).Fill("#ffffff12"); }   // Spiegelung im Glas
            x.Restore();
        }

        public override void Gauge(Pinsel x, GameLook k, double m, double w, double p, double t)
        {
            double s = w / 4.2;
            const double from = Math.PI * .75, all = Tau * .75;
            x.Cap = PenLineCap.Flat;
            for (int on = 0; on < 2; on++)
            {
                x.Begin();
                for (int i = 0; i <= 24; i++)
                {
                    if (i / 24.0 <= p != (on == 1)) continue;
                    double a = from + i / 24.0 * all, r = m - (i % 6 == 0 ? 3 : 0) * s;
                    x.M(Math.Cos(a) * r, Math.Sin(a) * r).L(Math.Cos(a) * (m + 4.4 * s), Math.Sin(a) * (m + 4.4 * s));
                }
                x.Line(on == 1 ? k.A : k.Dark ? (Ink)"#174626" : "#1f5a34", 2 * s);
            }
            Bow(x, m - 3 * s, .75, from).Line(((Ink)k.A).Fade(.25), 1.4 * s);
            if (p > .002) { Bow(x, m - 3 * s, p * .75, from); x.Glow(k.A, 6 * s, () => x.Line(k.A, 2.2 * s)); }
            x.Save().Turn(from + p * all + Math.Sin(t * 11) * .02);
            Poly(x, m - 9 * s, -3 * s, m + 4 * s, 0, m - 9 * s, 3 * s); x.Glow(k.B, 6 * s, () => x.Fill(k.B));
            x.Restore();
        }

        /// <summary>Ödland: Strommasten, Wasserturm und eine Ruine.</summary>
        static void Waste(Pinsel x, Ink thin, Action<int, Func<double, double>> hill, Action<double[]> form, Ink thick)
        {
            void Lines(Ink c, double w, params double[][] s) { x.Begin(); foreach (var v in s) { x.M(v[0], v[1]); for (int i = 2; i < v.Length; i += 2) x.L(v[i], v[i + 1]); } x.Line(c, w); }
            void Mast(double a, double b, double s) => Lines(thin, 1.8, new[] { a - s * .2, b, a - s * .05, b - s, a + s * .05, b - s, a + s * .2, b }, new[] { a - s * .34, b - s * .78, a + s * .34, b - s * .78 },
                new[] { a - s * .26, b - s * .6, a + s * .26, b - s * .6 }, new[] { a - s * .17, b - s * .2, a + s * .1, b - s * .5, a - s * .09, b - s * .72 }, new[] { a + s * .17, b - s * .2, a - s * .1, b - s * .5, a + s * .09, b - s * .72 });
            hill(0, u => 159 + 9 * Math.Sin(u * 7 + 1));
            Mast(341, 169, 58); Mast(432, 164, 44);
            x.Begin();
            foreach (int s in new[] { -1, 1 }) x.M(341 + s * 20, 124).Q(386, 154, 432 + s * 15, 130).Q(500, 154, 578, 92);
            x.Line(thin, 1.1);
            const double a = 500, b = 195;
            form(new[] { a - 20, b - 68, a + 20, b - 68, a + 18, b - 38, a - 18, b - 38 }); form(new[] { a - 23, b - 68, a, b - 82, a + 23, b - 68 });
            Lines(thick, 2.2, new[] { a - 15, b - 38, a - 19, b }, new[] { a + 15, b - 38, a + 19, b }, new[] { a - 17, b - 20, a + 17, b - 20 }, new[] { a - 16, b - 36, a + 17, b - 4 }, new[] { a + 16, b - 36, a - 17, b - 4 }, new[] { a, b - 38, a, b });
            hill(1, u => 195 + 7 * Math.Sin(u * 9 + 3));
            const double q = 250, r = 205;
            form(new[] { q - 34, r + 6, q - 34, r - 28, q - 22, r - 34, q - 18, r - 22, q - 4, r - 26, q + 4, r - 12, q + 20, r - 16, q + 20, r + 6 });
            hill(2, u => 220 + 5 * Math.Sin(u * 12 + 5));
        }

        public override void Scene(Pinsel x, GameLook k, double top, double t)
        {
            if (k.Dark)
            {
                Still(x, "fallout+" + top, y =>
                {
                    Waste(y, ((Ink)k.A).Fade(.75), (i, f) => Neon(Wave(y, f), k.A, 8, 1.5), v => Neon(Poly(y, v), k.B, 8, 1.6), k.B);
                    for (double b = top; b < 256; b += 3) y.Rect(0, b, 568, 1.2, "#00000060");
                });
                x.Rect(0, top + t * 30 % (316 - top) - 40, 568, 26, ((Ink)k.A).Fade(.05));
                return;
            }
            Still(x, "fallout/" + top, y =>
            {
                Sky(y, top, Pinsel.Lg(0, Math.Min(0, top), 0, 256, "#0b2f1a", "#1c6a3a", "#3f9a5c"));
                y.Begin().Box(0, top, 568, 256 - top).Fill(Halo(398, 118, 130, "#c4ffd6", "#8af0acd0", "#5fe08a70", "#3DFF7C30", "#3DFF7C00"));
                Waste(y, "#0c3a20", (i, f) => Wave(y, f).Fill(i == 0 ? "#1a5c34" : i == 1 ? "#0d3a21" : "#061c10"), v => Poly(y, v).Fill("#072413"), "#072413");
                for (double b = top; b < 256; b += 3) y.Rect(0, b, 568, 1.3, "#00000038");
            });
            x.Rect(0, top + t * 30 % (316 - top) - 40, 568, 26, "#C4FFD61c");
        }
    }
}
