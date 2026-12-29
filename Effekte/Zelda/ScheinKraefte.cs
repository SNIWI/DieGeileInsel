using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    // Vier Kräfte und ihr Schwur: eigene Entwürfe zu Wasser, Wind, Fels und Blitz. Namen, Formen und Farben sind selbst ausgedacht,
    // gezeichnet ist alles selbst, ohne Figuren, Zeichen und Effekte aus dem Spiel. Laufen nur, wenn man sie aussucht.
    public static partial class Schein
    {
        /// <summary>Eigene Grundfarben: Sie gehören zur Kraft und richten sich nicht nach Welt oder Hinweis. Eigene Farben aus den Einstellungen gehen vor.</summary>
        static readonly Dictionary<string, (string A, string B)> Eigen = new Dictionary<string, (string, string)>
        {
            ["quellteich"] = ("#2ED3CF", "#E2FFF4"), ["steilflug"] = ("#63E6C4", "#4F86FF"), ["felshuelle"] = ("#FF7A3A", "#FFE0B0"), ["donnerschlag"] = ("#B9EA2E", "#FFCF33"), ["schwur"] = ("#FFCF73", "#FFF4D6")
        };

        // ---------------- Helfer ----------------
        /// <summary>Mehrere Linien oder Flächen in einer Form: ein Teil statt vieler.</summary>
        static Geometry Viele(IEnumerable<IList<Point>> alle, bool zu = false)
        {
            var g = new StreamGeometry { FillRule = FillRule.Nonzero };
            using (var c = g.Open()) foreach (var p in alle) { if (p.Count < 2) continue; c.BeginFigure(p[0], zu, zu); for (int i = 1; i < p.Count; i++) c.LineTo(p[i], true, true); }
            g.Freeze(); return g;
        }
        /// <summary>Nachschwingen nach einem Stoß zur Zeit t0.</summary>
        static double Nach(double t, double t0, double f, double d) { if (t < t0) return 0; double k = Math.Exp(-d * (t - t0)); return k < .01 ? 0 : k * Math.Sin((t - t0) * f); }   // unter 1 % steht sie still und muss nicht mehr neu gemalt werden
        /// <summary>Weicher Lichtfleck, innen kräftig, außen weg.</summary>
        static Kn Fleck(C c, Kn wo, Color f)
        {
            var b = new RadialGradientBrush { GradientStops = { new GradientStop(f, 0), new GradientStop(Color.FromArgb(90, f.R, f.G, f.B), .45), new GradientStop(Color.FromArgb(0, f.R, f.G, f.B), 1) } }; b.Freeze();
            var e = c.I.Svg("circle", wo, "stroke", "none"); e.Fuell = b; e.An = false; return e;
        }
        static void Fleck(Kn e, double x, double y, double r, double deck) { if (Deck(e, r > .1 ? deck * Math.Min(1, deck < 0 ? 0 : 1) : 0)) { e.Rund = r; Mitte(e, x, y); } }
        /// <summary>Fläche der Form, für alles, was in der Island liegt.</summary>
        static Geometry Flaeche(C c) { int n = Math.Max(24, (int)(c.U / 3)); return Zug(Enumerable.Range(0, n).Select(i => { var q = c.Ort(c.U * i / n); return new Point(q.X, q.Y); }).ToArray(), true); }
        /// <summary>Punkt am Rand, um ab nach außen versetzt.</summary>
        static Point Am(C c, double l, double ab = 0) { var q = c.Ort(l); return new Point(q.X + q.Dy * ab, q.Y - q.Dx * ab); }
        /// <summary>Gezackte Linie; gleiche Saat, gleiche Zacken.</summary>
        static Point[] Zacken(Point a, Point b, int n, double weite, int saat)
        {
            var r = R.Zufall(saat * 7919 + 13); double dx = b.X - a.X, dy = b.Y - a.Y, l = Math.Max(.01, Math.Sqrt(dx * dx + dy * dy)); r(); var p = new Point[n + 1];
            for (int i = 0; i <= n; i++) { double v = (double)i / n, o = i > 0 && i < n ? (r() - .5) * 2 * weite : 0; p[i] = new Point(a.X + dx * v - dy / l * o, a.Y + dy * v + dx / l * o); } return p;
        }
        static Point[] Oval(double x, double y, double rx, double ry, double von = 0, double bis = 2 * P, int n = 40) => Enumerable.Range(0, n + 1).Select(i => { double w = M(von, bis, (double)i / n); return new Point(x + Math.Cos(w) * rx, y + Math.Sin(w) * ry); }).ToArray();
        /// <summary>Lichtsaum von der Stelle „mitte“ aus nach beiden Seiten; kopf und ende laufen von 0 bis 1 um den halben Rand.</summary>
        static void Saum(C c, Kn e, double mitte, double kopf, double ende)
        {
            if (!Deck(e, kopf > .004 && ende < .996 ? 1 : 0)) return; double u = c.U / 2; var g = new GeometryGroup();
            foreach (int s in new[] { 1, -1 }) g.Children.Add(Stueck(c.Ort, mitte + s * u * ende, mitte + s * u * kopf, .4)); g.Freeze(); e.D = g;
        }
        /// <summary>Hält eine Ebene am Bildschirm fest, während sich die Island bewegt.</summary>
        static void Fest(Kn g, double w, double dx, double dy, double grad)
        {
            double b = -grad * P / 180, co = Math.Cos(b), si = Math.Sin(b); g.Drehpunkt(w / 2, 0); g.Lage(-(dx * co - dy * si), -(dx * si + dy * co), -grad);
        }

        // ==================== Quellteich ====================
        /// <summary>Quellteich: Die Island verliert ihre Kraft, unter ihr öffnet sich ein Teich, Tropfen steigen auf und füllen sie wieder. Zum Schluss schließt sich ein heller Saum.</summary>
        static Action<double> Quellteich(C c)
        {
            bool kl = c.Klein; int n = kl ? 5 : 13; var r = R.Zufall(7); var g = c.G(c.Hinten, c.A); var rand = c.G(c.Vorne, c.B); var tief = Mi(c.A, Color.FromRgb(0, 40, 90), .55); double tiefe = kl ? 13 : 58;
            var hof = Fleck(c, c.I.G(c.Hinten), c.A); var teich = Enumerable.Range(0, kl ? 2 : 4).Select(i => c.Weg(g, kl ? 1 : 1.6, i % 2 == 0 ? c.A : Mi(c.B, c.A, .3))).ToArray(); var tropfen = c.Weg(g, 0, null, Mi(c.A, Weiss, .2)); tropfen.Strich = null; var eintritt = c.Weg(rand, kl ? 1.3 : 2, c.B);
            var innen = c.I.G(c.Vorne); var schleier = c.Weg(innen, 0, null, Colors.Black); var hinten = c.Weg(innen, 0, null, tief); var vorne = c.Weg(innen, 0); schleier.Strich = hinten.Strich = vorne.Strich = null;
            var fuell = new LinearGradientBrush(c.A, tief, 90); fuell.Freeze(); vorne.Fuell = fuell; var hell = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0), GradientStops = { new GradientStop(Color.FromArgb(0, 255, 255, 255), .1), new GradientStop(Mi(c.B, Weiss, .4), .5), new GradientStop(Color.FromArgb(0, 255, 255, 255), .9) } }; hell.Freeze();
            var strahl = Enumerable.Range(0, kl ? 2 : 4).Select(i => { var e = c.Weg(innen, 0); e.Strich = null; e.Fuell = hell; return e; }).ToArray(); var saum = c.Weg(rand, kl ? 1.6 : 2.4, c.B); var gipfel = Fleck(c, c.I.G(c.Vorne), c.B);
            var fall = Enumerable.Range(0, n).Select(i => (X: .09 + .82 * (i * 5 % n) / (n - 1.0), Von: .08 + i * 1.1 / n, S: (r() - .5) * (kl ? 6 : 34), G: (kl ? 1.1 : 2) + r() * (kl ? .7 : 1.7), T: tiefe * (.86 + r() * .4))).ToArray(); double unten = 0;
            return t =>
            {
                double w = c.W, h = c.H; if (c.Neu) { unten = Bei(c.T, w / 2, h); var f = Flaeche(c); innen.Schnitt = f; schleier.D = f; }
                Fleck(hof, w / 2, h + 4, kl ? 26 : Math.Max(120, w * .42), .34 * S(t, .1, .6) * (1 - S(t, 1.9, 2.5)));
                for (int i = 0; i < teich.Length; i++) { double v = S(t, i * .3, 1.15 + i * .3); if (!Deck(teich[i], Math.Sin(v * P) * .85)) continue; double rx = (kl ? 17 : Math.Min(210, w * .54)) * R.Aus(v); teich[i].D = Ellipse(w / 2, h + tiefe, rx, rx * (kl ? .22 : .13)); }
                var weg = new Weg(); var ein = new List<IList<Point>>(); bool da = false;
                foreach (var q in fall)
                {
                    double v = S(t, q.Von, q.Von + .52); if (v <= 0) continue; double gr = q.G * S(v, 0, .25), x = q.X * w + q.S * (1 - v) * (1 - v), y = M(h + q.T, h, v * v * v * .55 + v * .45), st = 1 + 1.1 * v;
                    if (v < 1) { da = true; weg.M(x, y - gr * .9).C(x + gr * 1.15, y - gr * .6, x + gr, y + gr, x, y + gr * 1.5 * st).C(x - gr, y + gr, x - gr * 1.15, y - gr * .6, x, y - gr * .9).Z(); }
                    else { double k = Math.Sin(S(t, q.Von + .5, q.Von + .92) * P) * (kl ? 5 : 15); if (k > .3) { double l = unten - (q.X - .5) * w; ein.Add(Enumerable.Range(0, 7).Select(i => Am(c, l - k + 2 * k * i / 6, .3)).ToArray()); } }
                }
                if (Deck(tropfen, da ? 1 : 0)) tropfen.D = weg.Geo(); if (Deck(eintritt, ein.Count > 0 ? .7 : 0)) eintritt.D = Viele(ein);
                Deck(schleier, .62 * R.Weich(S(t, 0, .3)) * (1 - R.Weich(S(t, 1.45, 1.95))));
                double voll = R.Weich(S(t, .3, 1.6)), geht = R.Weich(S(t, 2, 2.6)), hub = (kl ? 1.6 : 4.2) * (1 - S(voll, .72, 1)) * S(voll, 0, .1), y0 = M(h + 5, -5, voll); bool wasser = voll > 0 && geht < 1;
                Geometry Stand(double ph, double tempo) { var p = new List<Point> { new Point(-2, h + 2) }; for (double x = -2; x <= w + 6; x += 6) p.Add(new Point(x, y0 + Math.Sin(x * .045 + t * tempo + ph) * hub + Math.Sin(x * .021 - t * 3.1) * hub * .5)); p.Add(new Point(w + 6, h + 2)); return Zug(p, true); }
                if (Deck(hinten, wasser ? .5 * (1 - geht) : 0)) hinten.D = Stand(1.7, -5.2); if (Deck(vorne, wasser ? .62 * (1 - geht) : 0)) vorne.D = Stand(0, 6.4);
                double li = S(t, 1.3, 2.15); for (int i = 0; i < strahl.Length; i++) { if (!Deck(strahl[i], li <= 0 || li >= 1 ? 0 : .55 * (1 - i * .2) * Math.Sin(li * P))) continue; double x = M(-60, w + 50, R.Weich(li)) - i * 21, b = 15 - i * 3, s = h * .22; strahl[i].D = Zug(new[] { new Point(x - b + s, 0), new Point(x + b + s, 0), new Point(x + b - s, h), new Point(x - b - s, h) }, true); }
                Saum(c, saum, unten, R.Weich(S(t, 1.3, 2)), R.Weich(S(t, 1.75, 2.55))); Fleck(gipfel, w / 2, 0, kl ? 14 : 46, .5 * Math.Sin(S(t, 1.92, 2.5) * P));
            };
        }

        // ==================== Steilflug ====================
        /// <summary>Steilflug: Die Island duckt sich, die Luft sammelt sich kreisend unter ihr und schießt sie in einer Säule nach oben. Zwischen Federn segelt sie zurück.</summary>
        static Action<double> Steilflug(C c)
        {
            bool kl = c.Klein; int nb = kl ? 3 : 5, ns = kl ? 5 : 18, nf = kl ? 3 : 8; var r = R.Zufall(12); var hell = Mi(c.A, Weiss, .82); double tiefe = kl ? 13 : 58, breit = kl ? .16 : 1;
            var hf = c.I.G(c.Hinten); var hof = Fleck(c, hf, c.A); var hg = c.G(hf, c.A); var vf = c.I.G(c.Vorne); var vg = c.G(vf, c.A); var rand = c.G(c.Vorne, c.A);
            var sammel = new[] { c.A, c.B }.Select(f => c.Weg(hg, kl ? 1.3 : 2.2, f)).ToArray(); var stoss = c.Weg(hg, kl ? .8 : 1.1, hell);
            var band = Enumerable.Range(0, nb).Select(i => { var f = i % 2 == 1 ? Mi(c.B, Weiss, .2) : c.A; double d = kl ? 1.3 : 2.7 - i * .25; return (H: c.Weg(hg, d, f), V: c.Weg(vg, d, f)); }).ToArray(); var druck = c.Weg(rand, kl ? 1.7 : 2.6, c.A); var saum = c.Weg(rand, kl ? 1.5 : 2.2, c.A);
            var hoch = new[] { 40, 4, 62, 22, 50, 10, 70, 30 }; var federn = Enumerable.Range(0, nf).Select(i =>
            {
                var g = c.I.G(hf); var f = i % 3 == 0 ? c.B : i % 3 == 1 ? c.A : Mi(c.B, Weiss, .8); double s = (8 + r() * 4) * (kl ? .4 : 1); var fahne = c.Weg(g, 0, null, f); fahne.Strich = null; fahne.An = true; fahne.D = new Weg().M(0, -s).C(s * .5, -s * .55, s * .42, s * .3, 0, s * .62).L(-s * .16, s * .3).L(-s * .34, s * .34).C(-s * .44, -s * .3, -s * .3, -s * .7, 0, -s).Z().Geo();
                var kiel = c.Weg(g, kl ? .5 : .8, Mi(f, Color.FromRgb(20, 45, 70), .45)); kiel.An = true; kiel.D = Strecke(0, -s * .85, 0, s * 1.05); g.An = false; return (G: g, X: nf == 1 ? 0 : (double)i / (nf - 1) - .5, H: hoch[i % 8] * (kl ? .15 : 1), Von: 1.15 + r() * .45, V: .8 + r() * .35, Ph: r() * 6);
            }).ToArray();
            var strei = Enumerable.Range(0, ns).Select(_ => (X: (r() - .5) * 2, Von: .55 + r() * .75, L: (16 + r() * 22) * (kl ? .3 : 1))).ToArray(); double unten = 0;
            return t =>
            {
                double w = c.W, h = c.H, cx = w / 2, bo = h + tiefe; if (c.Neu) unten = Bei(c.T, w / 2, h);
                // Große Seiten und Banner verlassen den Bildschirm nicht, sie heben nur kurz ab
                double oben = h > 90 ? -12 : -(h + 28), dy = c.Flug * (t < .62 ? 10 * R.Weich(S(t, 0, .5)) : t < 1.3 ? M(10, oben, R.Aus(S(t, .62, .92))) : M(oben, 0, R.Weich(S(t, 1.35, 2.45)))), gl = c.Flug * S(t, 1.35, 1.6) * (1 - S(t, 2.2, 2.7)), wieg = gl * Math.Sin((t - 1.35) * 5.2), dx = wieg * 9, gr = h > 90 ? 0 : wieg * 2;
                c.Bewege?.Invoke(dx, dy, gr); Fest(hf, w, dx, dy, gr); Fest(vf, w, dx, dy, gr);
                double sam = S(t, 0, .6), kraft = S(t, .5, .72) * (1 - S(t, 1.25, 1.75)); Fleck(hof, cx, bo - 10, kl ? 22 : 120, .32 * Math.Max(sam * (1 - S(t, .8, 1.2)), kraft));
                for (int f = 0; f < 2; f++) { double a = Math.Sin(S(t, f * .07, .66 + f * .04) * P); if (!Deck(sammel[f], a)) continue; sammel[f].D = Viele(new[] { f, f + 2 }.Select(i => { double k = S(t, i * .07, .62 + i * .04), wi = t * 8.5 + i * P / 2, q = M(135, 26, R.Weich(k)) * breit; return Oval(cx, bo - (kl ? 1 : 4 + i * 3), q, q * .2, wi, wi + 2.2, 18); })); }
                double hoehe = bo + 34;
                for (int i = 0; i < nb; i++)
                {
                    double kopf = S(t, .56 + i * .1, .92 + i * .1), ende = S(t, .95 + i * .1, 1.6 + i * .1), a = kopf > 0 && ende < 1 ? .9 * (1 - S(t, 1.3, 1.75)) : 0; bool da = Deck(band[i].H, a) & Deck(band[i].V, a); if (!da) continue;
                    var teile = new[] { new List<IList<Point>>(), new List<IList<Point>>() }; List<Point> p = null; int war = -1; for (int j = 0; j <= 46; j++)
                    {
                        double v = M(ende, kopf, j / 46.0), wi = i * 1.257 + v * 6.4 - t * 5, rad = (30 + 105 * Math.Pow(v, 1.35)) * breit; int seite = Math.Cos(wi) > 0 ? 1 : 0; var q = new Point(cx + Math.Sin(wi) * rad, bo + (kl ? 2 : 8) - v * hoehe + Math.Cos(wi) * rad * .13);
                        if (seite != war) { p?.Add(q); p = new List<Point>(); teile[seite].Add(p); war = seite; } p.Add(q);
                    }
                    band[i].H.D = Viele(teile[0]); band[i].V.D = Viele(teile[1]);
                }
                var li = new List<IList<Point>>(); foreach (var q in strei) { double v = S(t, q.Von, q.Von + .42); if (v <= 0 || v >= 1) continue; double y = bo + 10 - v * (hoehe + 12), x = cx + q.X * (28 + 84 * v) * breit, l = q.L * Math.Sin(v * P); li.Add(new[] { new Point(x, y), new Point(x + q.X * 7 * breit, y - l) }); }
                if (Deck(stoss, li.Count > 0 ? .7 : 0)) stoss.D = Viele(li);
                double an = S(t, .3, .6) * (1 - S(t, 1.5, 2.1)), la = Math.Min(c.U * .23, kl ? 14 : 125) * an; if (Deck(druck, an)) druck.D = Stueck(c.Ort, unten - la, unten + la, .4);
                Saum(c, saum, unten, R.Weich(S(t, 1.75, 2.45)), R.Weich(S(t, 2.15, 2.9)));
                foreach (var q in federn) { double v = S(t, q.Von, q.Von + 1.45 / q.V); if (!Deck(q.G, v <= 0 || v >= 1 ? 0 : S(v, 0, .1) * (1 - S(v, .72, 1)))) continue; double pe = Math.Sin(v * 9 + q.Ph); q.G.Lage(cx + q.X * (w * .9) + pe * (kl ? 2 : 11), -10 - q.H + v * (bo + 26), (.9 + pe * .65) * 180 / P); }
            };
        }

        // ==================== Felshuelle ====================
        /// <summary>Felshülle: Glühende Platten schließen sich um die Island, zwei Brocken prallen ab, der Stoß läuft durch die Platten. Dann springen sie auseinander.</summary>
        static Action<double> Felshuelle(C c)
        {
            const double T1 = .92, T2 = 1.36; bool kl = c.Klein; var r = R.Zufall(44); int n = kl ? 9 : Math.Max(14, Math.Min(44, (int)Math.Round(c.U / 29))); var dunkel = Mi(c.A, Color.FromRgb(70, 0, 10), .55); double gross = kl ? .42 : 1;
            var hof = Fleck(c, c.I.G(c.Hinten), c.A); var g = c.G(c.Hinten, c.A); var toene = new[] { Mi(c.A, dunkel, .5), c.A, Mi(c.A, dunkel, .3), Mi(c.A, dunkel, .85) }.Select(f => { var e = c.Weg(g, 0, null, f); e.Strich = null; return e; }).ToArray(); var kante = c.Weg(c.I.G(c.Hinten), kl ? .6 : .9, c.B);
            var gg = c.I.G(c.Hinten); var platten = Enumerable.Range(0, n).Select(i => { var e = c.Weg(gg, 0, null, c.B); e.Strich = null; return (H0: (11 + r() * 3.5) * gross, H1: (10 + r() * 4) * gross, K: .3 + r() * .4, E: e); }).ToArray(); var rand = c.Weg(c.G(c.Vorne, c.A), kl ? 1.2 : 1.8, c.A);
            var grau = Color.FromRgb(0x6D, 0x62, 0x5C); var staub = Color.FromRgb(0xC9, 0xB8, 0xA8); var lose = c.I.G(c.Hinten); double z = kl ? .38 : 1;
            var treffer = new[] { (T: T1, Dreh: 172.0), (T: T2, Dreh: 515.0) }.Select(q =>
            {
                var spur = c.Weg(lose, 0, null, staub); spur.Strich = null; var stein = c.Weg(lose, 1, Mi(staub, Weiss, .3), grau); stein.D = Zug(new[] { new Point(7 * z, 0), new Point(3 * z, 6 * z), new Point(-4 * z, 5 * z), new Point(-7 * z, -z), new Point(-2 * z, -6.5 * z), new Point(5 * z, -5 * z) }, true);
                var teile = new[] { staub, c.A }.Select(f => { var e = c.Weg(lose, 0, null, f); e.Strich = null; return e; }).ToArray(); var licht = Fleck(c, c.I.G(c.Vorne), c.B); var sp = Enumerable.Range(0, kl ? 5 : 11).Select(i => (W: (r() - .5) * 2.3, V: (26 + r() * 46) * z, G: (1.2 + r() * 2) * (kl ? .5 : 1), D: r() * 9)).ToArray(); return (q.T, q.Dreh, Spur: spur, Stein: stein, Teile: teile, Licht: licht, Sp: sp);
            }).ToArray(); double unten = 0, stand = -1; var wo = new double[2]; var fertig = new bool[n];
            return t =>
            {
                double w = c.W, h = c.H, u = c.U, weg = S(t, 2.02, 2.6), s1 = Nach(t, T1, 25, 7), s2 = Nach(t, T2, 25, 7); if (c.Neu) { unten = Bei(c.T, w / 2, h); wo[0] = Bei(c.T, w, h * .62); wo[1] = Bei(c.T, w * .22, h); stand = -1; Array.Clear(fertig, 0, n); }
                c.Bewege?.Invoke(c.Flug * (-7 * s1 + 1.5 * s2), c.Flug * -4 * s2, 0); double an = S(t, .05, .5) * (1 - S(t, 2.05, 2.6)); Fleck(hof, w / 2, h / 2, kl ? 34 : Math.Max(150, w * .66), .24 * an); if (Deck(rand, an) && c.Neu) rand.D = Stueck(c.Ort, 0, u, .3);
                double Auf(double m) { double d = Math.Abs(m - unten); d = Math.Min(d, u - d) / u; return Feder1(S(t, .03 + d * .75, .5 + d * .75)); }
                Point[] Ecken(int i, double k) { var q = platten[i]; double a = (i + .07) * u / n, b = (i + .93) * u / n, ab = (2.5 + (1 - k) * 14 + 17 * R.Aus(weg)) * (kl ? .6 : 1), m = M(a, b, q.K), f = Math.Min(1.5, (b - a) * .1); return new[] { Am(c, a, ab), Am(c, a + f, ab + q.H0), Am(c, m, ab + Math.Max(q.H0, q.H1) + 1.2 * gross), Am(c, b - f, ab + q.H1), Am(c, b, ab), Am(c, m, ab + 4 * gross) }; }
                // Neu gezeichnet wird nur, solange sich die Platten bewegen
                double jetzt = t < 1.05 ? t : weg > 0 ? 2 + weg : 1.5; bool sicht = t > .03 && weg < 1; foreach (var e in toene) Deck(e, sicht ? 1 - weg : 0); Deck(kante, sicht ? .75 * (1 - weg) : 0);
                if (sicht && jetzt != stand)
                {
                    stand = jetzt; var fl = Enumerable.Range(0, 4).Select(_ => new List<IList<Point>>()).ToArray(); var ka = new List<IList<Point>>();
                    for (int i = 0; i < n; i++) { double k = Auf((i + .5) / n * u); if (k <= .02) continue; var p = Ecken(i, k); fl[0].Add(new[] { p[0], p[1], p[2], p[3], p[4] }); fl[1].Add(new[] { p[1], p[2], p[5] }); fl[2].Add(new[] { p[2], p[3], p[5] }); fl[3].Add(new[] { p[0], p[1], p[5] }); ka.Add(new[] { p[1], p[2], p[3] }); }
                    for (int i = 0; i < 4; i++) toene[i].D = Viele(fl[i], true); kante.D = Viele(ka);
                }
                for (int i = 0; i < n; i++)
                {
                    double m = (i + .5) / n * u, glut = 0; for (int j = 0; j < 2; j++) { double v = t - treffer[j].T; if (v <= 0) continue; double e = Math.Abs(m - wo[j]); e = Math.Min(e, u - e) / gross; double x = (v * 520 - e) / 46, y = e / 34; glut = Math.Max(glut, Math.Max(Math.Exp(-x * x) * Math.Exp(-2.2 * v), Math.Exp(-y * y) * Math.Exp(-4 * v))); }
                    if (Deck(platten[i].E, glut < .03 ? 0 : glut * .8 * (1 - weg))) { if (fertig[i] && weg <= 0) continue; fertig[i] = true; var p = Ecken(i, 1); platten[i].E.D = Zug(new[] { p[0], p[1], p[2], p[3], p[4] }, true); }
                }
                for (int j = 0; j < 2; j++)
                {
                    var q = treffer[j]; var o = Am(c, wo[j], 13 * gross); var n0 = c.Ort(wo[j]); double f = S(t, q.T - .42, q.T), sx = j == 0 ? o.X + (kl ? 20 : 78) : o.X - (kl ? 18 : 118), sy = o.Y + (kl ? 16 : 66); Point Bahn(double v) => new Point(M(sx, o.X, v), M(sy, o.Y, v) - Math.Sin(v * P) * 9 * gross); bool fliegt = f > 0 && f < 1; double sicher = S(f, 0, .2);
                    if (Deck(q.Stein, fliegt ? sicher : 0)) { var p = Bahn(f); q.Stein.Lage(p.X, p.Y, q.Dreh * 3 * t); } if (Deck(q.Spur, fliegt ? .35 * sicher : 0)) { var p = Bahn(f); var e = Bahn(Math.Max(0, f - .28)); double dx = p.X - e.X, dy = p.Y - e.Y, l = Math.Max(.1, Math.Sqrt(dx * dx + dy * dy)), b = 5 * z; q.Spur.D = Zug(new[] { e, new Point(p.X - dy / l * b, p.Y + dx / l * b), new Point(p.X + dy / l * b, p.Y - dx / l * b) }, true); }
                    double k = S(t, q.T, q.T + .4); Fleck(q.Licht, o.X, o.Y, (12 + 26 * R.Aus(k)) * gross, k <= 0 ? 0 : .85 * (1 - k)); double v = t - q.T, a = v <= 0 || v >= .85 ? 0 : 1 - S(v, .4, .85), wn = Math.Atan2(-n0.Dx, n0.Dy);
                    for (int i = 0; i < 2; i++) if (Deck(q.Teile[i], a)) q.Teile[i].D = Viele(q.Sp.Where((_, m) => m % 2 == i).Select(s => { double wi = wn + s.W, d = R.Aus(v / .85) * s.V, x = o.X + Math.Cos(wi) * d, y = o.Y + Math.Sin(wi) * d + 60 * z * v * v, co = Math.Cos(s.D + v * 8) * s.G, si = Math.Sin(s.D + v * 8) * s.G; return (IList<Point>)new[] { new Point(x + co * 1.5, y + si * 1.5), new Point(x - co - si, y - si + co), new Point(x - co * .7 + si, y - si * .7 - co) }; }), true);
                }
            };
        }

        // ==================== Donnerschlag ====================
        /// <summary>Donnerschlag: Ladung kriecht um den Rand, dann schlagen drei Blitze unter der Island ein, der stärkste in der Mitte.</summary>
        static Action<double> Donnerschlag(C c)
        {
            bool kl = c.Klein; double tiefe = kl ? 14 : 60, z = kl ? .32 : 1; var kern = Mi(c.B, Weiss, .92); var hg = c.G(c.Hinten, c.A); var hb = c.G(c.Hinten, c.B, 5); var klar = c.I.G(c.Hinten); var rand = c.G(c.Vorne, c.A); var hof = Fleck(c, klar, c.B); var innen = c.I.G(c.Vorne);
            var schlag = (kl ? new[] { (T: .8, X: .5, G: 1.3) } : new[] { (T: .68, X: .17, G: 1.0), (T: .94, X: .83, G: 1.0), (T: 1.24, X: .5, G: 1.6) }).Select((q, i) => (q.T, q.X, q.G, Nr: i, Glut: Fleck(c, klar, c.B), Welle: c.Weg(hb, 2, c.B), Welle2: c.Weg(hg, 1.6, c.A), Ast: c.Weg(hg, 1.5 * (kl ? .6 : 1), c.A), Blitz: c.Weg(hb, 3.6 * q.G * (kl ? .5 : 1), c.B), Kern: c.Weg(klar, 1.4 * q.G * (kl ? .6 : 1), kern), Funken: c.Weg(hb, kl ? 1 : 2, i % 2 == 0 ? c.A : c.B), Innen: Fleck(c, innen, c.B))).ToArray();
            foreach (var q in schlag) { q.Kern.Attr("stroke-linecap", "round"); q.Kern.Attr("stroke-linejoin", "round"); q.Kern.Fuell = null; }
            var spur = c.Weg(rand, kl ? 1.4 : 2, c.A); var zitter = c.Weg(rand, kl ? .7 : .9, kern); var knister = new[] { c.A, c.B }.Select(f => c.Weg(rand, kl ? .8 : 1.1, f)).ToArray(); double unten = 0;
            return t =>
            {
                double w = c.W, h = c.H, bo = h + tiefe, lade = S(t, 0, .6), rest = 1 - S(t, 1.5, 2.4), l = c.U / 2 * R.Weich(lade), kick = 0; int takt = (int)(t * 16); if (c.Neu) { unten = Bei(c.T, w / 2, h); innen.Schnitt = Flaeche(c); }
                foreach (var q in schlag) kick -= 3.4 * q.G * Math.Max(0, Nach(t, q.T, 24, 8)); c.Bewege?.Invoke(0, c.Flug * kick, 0); Fleck(hof, w / 2, h / 2, kl ? 34 : Math.Max(140, w * .62), .3 * lade * rest);
                foreach (var q in schlag)
                {
                    double x = w * q.X, v = S(t, q.T + .04, q.T + .75), v2 = S(v, .22, 1); bool an = v > 0 && v < 1; Fleck(q.Glut, x, bo, 46 * q.G * z, an ? .6 * (1 - v) : 0); Fleck(q.Innen, x, h, 62 * q.G * z, .5 * S(t, q.T, q.T + .05) * (1 - S(t, q.T + .1, q.T + .6)));
                    if (Deck(q.Welle, an ? 1 - v : 0)) q.Welle.D = Ellipse(x, bo, 60 * q.G * z * R.Aus(v), 11 * q.G * z * R.Aus(v)); if (Deck(q.Welle2, v2 > 0 && v2 < 1 ? 1 - v2 : 0)) q.Welle2.D = Ellipse(x, bo, 60 * q.G * z * R.Aus(v2), 11 * q.G * z * R.Aus(v2));
                    if (Deck(q.Funken, an ? 1 - S(v, .6, 1) : 0)) { var r = R.Zufall(91 + q.Nr); q.Funken.D = Viele(Enumerable.Range(0, kl ? 4 : 9).Select(_ => { double s = (r() - .5) * 2, ho = 18 + r() * 26 * q.G, fx = x + s * 52 * q.G * z * v, fy = bo - ho * z * 4 * v * (1 - v); return (IList<Point>)new[] { new Point(fx, fy), new Point(fx + s * 1.6, fy - 1.2) }; })); }
                    double b = t - q.T, a = b < 0 || b > .5 ? 0 : 1 - S(b, .14, .5); bool da = Deck(q.Blitz, a) & Deck(q.Kern, a); if (!da) { q.Ast.An = false; continue; }
                    int saat = q.Nr * 40 + 3 + (takt >> 1) * 7; double k = S(b, 0, .06); var p = Zacken(new Point(x, h - 2), new Point(x + (q.G > 1.2 ? 0 : 6 * z), bo), 9, 6.5 * z, saat); q.Blitz.D = q.Kern.D = Zug(p.Take(3 + (int)(7 * k)).ToArray());
                    if (Deck(q.Ast, k >= 1 ? a * .9 : 0)) q.Ast.D = Viele(new[] { (2, 1), (4, -1), (6, 1) }.Select(e => (IList<Point>)Zacken(p[e.Item1], new Point(p[e.Item1].X + e.Item2 * (19 + e.Item1 * 2) * q.G * z, p[e.Item1].Y + 17 * z), 4, 3 * z, saat + e.Item1)));
                }
                if (Deck(spur, rest > 0 && l > 1 ? .85 * rest : 0)) spur.D = Stueck(c.Ort, unten - l, unten + l, .3); var zu = R.Zufall(takt * 5 + 1); zu();
                if (Deck(zitter, l > 1 ? rest * .9 : 0)) { int n = Math.Max(3, (int)(2 * l / 6)); zitter.D = Zug(Enumerable.Range(0, n + 1).Select(i => Am(c, unten - l + 2 * l * i / n, (zu() - .4) * 3.4 * rest * (kl ? .5 : 1))).ToArray()); }
                double st = Math.Max(lade * (1 - S(t, .7, .9)), .55 * rest * S(t, .9, 1)); for (int f = 0; f < 2; f++) if (Deck(knister[f], l > 1 ? st : 0)) knister[f].D = Viele(Enumerable.Range(0, kl ? 2 : 5).Select(i => { double b = unten + (zu() - .5) * 2 * l; return (IList<Point>)Zacken(Am(c, b), Am(c, b + (zu() - .5) * 26 * z, (7 + zu() * 8) * (kl ? .5 : 1)), 4, 2.4 * z, takt * 11 + i + f * 50); }));
            };
        }

        // ==================== Der Schwur ====================
        /// <summary>Vierer-Schwur: Vier Lichter in ihren Farben ziehen je ein Band um die Island. Die Bänder umschlingen sich, werden zu einem goldenen Ring und unten besiegelt.</summary>
        static Action<double> Schwur(C c)
        {
            bool kl = c.Klein; double z = kl ? .42 : 1; var farben = new[] { "quellteich", "felshuelle", "steilflug", "donnerschlag" }.Select(k => Farben.Lies(k == "steilflug" ? Eigen[k].B : Eigen[k].A)).ToArray(); var gh = c.G(c.Hinten, c.A); var ringe = new[] { c.Weg(gh, kl ? 1 : 1.8, c.A), c.Weg(gh, kl ? .8 : 1.2, c.A) }; var rand = c.G(c.Vorne, c.A);
            var baender = farben.Select(f => { var g = c.G(c.Vorne, f, 3); return (Band: c.Weg(g, kl ? 1.2 : 2.1, f), Schweif: c.Weg(g, 0, null, f), Hof: Fleck(c, g, f), Punkt: c.Kreis(g, kl ? 1.7 : 3.3, f), Mitte: c.Kreis(g, kl ? .9 : 1.7, Weiss)); }).ToArray(); foreach (var b in baender) b.Schweif.Strich = null;
            var gold = c.Weg(rand, kl ? 1.7 : 2.7, c.A); var licht = c.Weg(c.I.G(c.Vorne), kl ? .7 : 1.1, c.B); var schein = Fleck(c, c.I.G(c.Vorne), c.A); var siegel = c.I.G(c.G(c.Vorne, c.A, 3)); siegel.An = false; var braun = Mi(c.A, Color.FromRgb(70, 30, 0), .78);
            var wachs = new RadialGradientBrush { Center = new Point(.4, .36), GradientOrigin = new Point(.36, .32), RadiusX = .62, RadiusY = .62, GradientStops = { new GradientStop(c.B, 0), new GradientStop(c.A, .45), new GradientStop(Mi(c.A, Color.FromRgb(150, 70, 0), .5), 1) } }; wachs.Freeze();
            var platte = c.Weg(siegel, 0); platte.Strich = null; platte.Fuell = wachs; platte.An = true; platte.D = Zug(Enumerable.Range(0, 48).Select(i => { double w = i / 48.0 * 2 * P, q = 8.6 + .55 * Math.Sin(w * 5 + .6) + .35 * Math.Sin(w * 3); return new Point(Math.Cos(w) * q, Math.Sin(w) * q); }).ToArray(), true);
            var innen = c.I.G(c.Vorne); innen.An = false; var kreis = c.Kreis(innen, 6.2, null, braun, .8); kreis.An = true; kreis.StrichDeck = .55; kreis.Fuell = null; var haken = c.Weg(innen, 1.6, braun); haken.Fuell = null; haken.Attr("stroke-linecap", "round"); haken.Attr("stroke-linejoin", "round"); double unten = 0; var platz = new double[4];
            return t =>
            {
                double w = c.W, h = c.H, u = c.U; if (c.Neu) { unten = Bei(c.T, w / 2, h); double li = Bei(c.T, 0, h / 2), re = Bei(c.T, w, h / 2); platz[0] = li + u * .02; platz[1] = unten + Math.Min(70, u * .12); platz[2] = unten - Math.Min(70, u * .12); platz[3] = re - u * .02; }
                double lauf = R.Weich(S(t, .72, 1.5)), fest = R.Weich(S(t, 1.5, 1.9)), au = S(t, 1.62, 1.95), geht = R.Weich(S(t, 2.42, 2.95)), druck = Math.Max(-.4, Nach(t, 1.95, 22, 6.5)), sg = S(t, 1.72, 1.97), weite = M(kl ? 3.6 : 8.5, 0, fest), amp = M(kl ? 1.4 : 3.6, 0, fest); int wellen = kl ? 4 : Math.Max(7, (int)Math.Round(u / 65));
                double Ab(int i, double l) => weite + (i % 2 == 1 ? -1 : 1) * amp * Math.Sin(l / u * 2 * P * wellen); c.Bewege?.Invoke(0, c.Flug * 2.4 * druck, 0);
                for (int i = 0; i < 4; i++)
                {
                    var b = baender[i]; int s = i % 2 == 1 ? -1 : 1; double da = S(t, .02 + i * .05, .62 + i * .04), vor = s * u * .56 * lauf, sicht = S(da, 0, .2) * (1 - S(t, 1.45, 1.7)); Point ort;
                    if (Deck(b.Band, lauf > 0 ? 1 - S(au, .4, 1) : 0)) { b.Band.StrichFarbe(Mi(farben[i], c.A, au)); int n = Math.Max(4, (int)(Math.Abs(vor) / 4)); b.Band.D = Zug(Enumerable.Range(0, n + 1).Select(k => { double l = platz[i] + vor * k / n; return Am(c, l, Ab(i, l)); }).ToArray()); }
                    var ziel = Am(c, platz[i], Ab(i, platz[i])); Point Bogen(double v) { double x0 = i switch { 0 => -88 * z, 1 => w * .14, 2 => w * .86, _ => w + 88 * z }, y0 = h + (i % 3 == 0 ? 50 : 62) * z, mx = (x0 + ziel.X) / 2 + (i < 2 ? -24 : 24) * z, my = (y0 + ziel.Y) / 2 + 20 * z, q = 1 - v; return new Point(q * q * x0 + 2 * q * v * mx + v * v * ziel.X, q * q * y0 + 2 * q * v * my + v * v * ziel.Y); }
                    double weg = R.Weich(da); if (lauf <= 0) ort = Bogen(weg); else { double l = platz[i] + vor; ort = Am(c, l, Ab(i, l)); }
                    if (Deck(b.Schweif, lauf <= 0 && da > 0 && da < 1 ? .8 : 0)) { var e = Bogen(Math.Max(0, weg - .3)); double dx = ort.X - e.X, dy = ort.Y - e.Y, l = Math.Max(.1, Math.Sqrt(dx * dx + dy * dy)), d = 1.7 * z; b.Schweif.D = Zug(new[] { e, new Point(ort.X - dy / l * d, ort.Y + dx / l * d), new Point(ort.X + dy / l * d, ort.Y - dx / l * d) }, true); }
                    Fleck(b.Hof, ort.X, ort.Y, kl ? 7 : 14, .7 * sicht); if (Deck(b.Punkt, sicht)) Mitte(b.Punkt, ort.X, ort.Y); if (Deck(b.Mitte, sicht)) Mitte(b.Mitte, ort.X, ort.Y);
                }
                double lg = u / 2 * (1 - geht); if (Deck(gold, geht < 1 ? au : 0) & Deck(licht, geht < 1 ? au : 0)) gold.D = licht.D = Stueck(c.Ort, unten - lg, unten + lg, .3);
                for (int i = 0; i < 2; i++) { double p = S(S(t, 1.96, 2.6), i * .2, 1); if (Deck(ringe[i], p <= 0 || p >= 1 ? 0 : (1 - p) * .9)) ringe[i].D = Ellipse(w / 2, h + 1.5, (8 + 44 * R.Aus(p)) * z, (8 + 23 * R.Aus(p)) * z); }
                double gs = M(1.6, 1, R.Ein(sg)) * (1 - R.Ein(S(t, 2.65, 2.95))) * (kl ? .5 : 1), a = sg <= 0 ? 0 : S(sg, 0, .5); Fleck(schein, w / 2, h + 1.5, 27 * z, .55 * a * (1 - S(t, 2.4, 2.9))); if (Deck(siegel, gs > .02 ? a : 0) & Deck(innen, gs > .02 ? a : 0)) { siegel.Lage(w / 2, h + 1.5, 0, gs); innen.Lage(w / 2, h + 1.5, 0, gs); }
                double hk = S(t, 1.98, 2.22) * 9.35; if (Deck(haken, hk > 0 ? 1 : 0)) { var p = new List<Point> { new Point(-3, .2) }; double v = Math.Min(1, hk / 3.18); p.Add(new Point(M(-3, -.8, v), M(.2, 2.5, v))); if (hk > 3.18) { v = (hk - 3.18) / 6.17; p.Add(new Point(M(-.8, 3.2, v), M(2.5, -2.2, v))); } haken.D = Zug(p); }
            };
        }
    }
}
