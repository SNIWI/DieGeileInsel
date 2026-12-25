using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    // Fünf weitere Lichter, für jedes Layout und für die schwarze Island
    public static partial class Schein
    {
        /// <summary>Lichtstoß: Der Rand sammelt sein Licht an beiden Enden, dort wächst ein heller Kern, dann fährt es nach links und rechts hinaus.</summary>
        static Action<double> Lichtstoss(C c)
        {
            bool kl = c.Klein; int n = kl ? 10 : 36, nf = kl ? 4 : 11; var r = R.Zufall(61); var g = c.G(c.Vorne, c.A); var hof = c.G(c.Hinten, c.A, 7); double lang = kl ? 14 : 74;
            var teile = Enumerable.Range(0, n).Select(i => (V: (i + .5) / n, E: c.Weg(g, kl ? 1.8 : 2.6, c.B))).ToArray();
            var enden = new[] { 1, -1 }.Select(v => (V: v, Kern: c.Kreis(hof, 5, c.A), Mitte: c.Kreis(g, 3, Weiss), Strahl: c.Weg(hof, 0, null, c.A), Innen: c.Weg(hof, 0, null, Weiss), Ring: c.Kreis(hof, 5, null, c.A, kl ? 1 : 1.6))).ToArray(); foreach (var q in enden) q.Strahl.Strich = q.Innen.Strich = null;
            var funken = Enumerable.Range(0, nf * 2).Select(i => (V: i % 2 == 0 ? 1 : -1, W: (r() - .5) * 1.5, L: .4 + r() * .8, E: c.Weg(hof, kl ? 1 : 1.5, i % 3 == 0 ? c.B : c.A))).ToArray(); double mitte = 0;
            return t =>
            {
                double u = c.U, w = c.W, h = c.H; if (c.Neu) mitte = Bei(c.T, w, h / 2); double lade = S(t, .05, .95), stoss = S(t, 1.02, 1.2), weg = S(t, 1.35, 1.95), zitter = lade * (1 - stoss) * Math.Sin(t * 70) * .6;
                foreach (var q in teile)
                {
                    // jedes Stück wandert vom Rand zum nächsten Ende und wird dabei kürzer
                    double start = q.V, v = R.Ein(S(lade, .1 + .5 * Math.Abs(start - .5), .62 + .7 * Math.Abs(start - .5))); double lage = mitte + M(start, Math.Round(start * 2) / 2, v) * u;
                    if (Deck(q.E, S(t, 0, .12) * (1 - S(v, .9, 1)))) { double l = (kl ? 3 : 7) * (1 - .6 * v); q.E.D = Stueck(c.Ort, lage - l, lage + l, .5); q.E.StrichFarbe(Mi(c.B, c.A, v)); }
                }
                foreach (var q in enden)
                {
                    double x = q.V > 0 ? w + 1 : -1, y = h / 2 + zitter, k = R.Aus(lade) * (1 - weg), gr = (kl ? 3.4 : 8) * k * (1 + .5 * stoss * (1 - weg)); if (Deck(q.Kern, k * .55)) { q.Kern.Rund = gr; Mitte(q.Kern, x, y); } if (Deck(q.Mitte, k)) { q.Mitte.Rund = gr * .52; Mitte(q.Mitte, x, y); }
                    double vor = R.Aus(stoss), nach = R.Ein(weg), dick = (kl ? 2.6 : 6.5) * (1 - .75 * weg) * S(stoss, 0, .2);
                    if (Deck(q.Strahl, stoss <= 0 ? 0 : (1 - weg) * .7)) { double x0 = x + q.V * lang * nach, x1 = x + q.V * lang * vor; q.Strahl.D = Keil(x0, x1, y, dick, dick * .03); q.Innen.An = true; q.Innen.Deck = 1 - weg; q.Innen.D = Keil(x0, x1 - q.V * lang * .2, y, dick * .42, dick * .02); } else q.Innen.An = false;
                    double ri = S(t, 1.04, 1.6); if (Deck(q.Ring, ri <= 0 || ri >= 1 ? 0 : (1 - ri) * .9)) { q.Ring.Rund = (kl ? 3 : 7) + (kl ? 8 : 22) * R.Aus(ri); Mitte(q.Ring, x, y); }
                }
                foreach (var q in funken) { double v = S(t, 1.05, 1.7); if (!Deck(q.E, v <= 0 ? 0 : 1 - S(v, .4, 1))) continue; double x = q.V > 0 ? w : 0, a = R.Aus(v) * lang * .62 * q.L, l = (kl ? 2 : 6) * (1 - v), co = Math.Cos(q.W) * q.V, si = Math.Sin(q.W); q.E.D = Strecke(x + co * a, h / 2 + si * a, x + co * (a + l), h / 2 + si * (a + l)); }
            };
        }
        static Geometry Keil(double x0, double x1, double y, double d0, double d1) => Zug(new[] { new Point(x0, y - d0), new Point(x1, y - d1), new Point(x1, y + d1), new Point(x0, y + d0) }, true);

        /// <summary>Blütenfest: Ranken wachsen unter der Island herab, eine Blüte nach der anderen springt auf, alle wippen im Takt und lassen Blätter fallen.</summary>
        static Action<double> Bluetenfest(C c)
        {
            bool kl = c.Klein; int n = kl ? 3 : 9; var r = R.Zufall(77); var g = c.G(c.Hinten, c.A, 3); var rand = c.G(c.Vorne, c.A); var leiste = c.Weg(rand, kl ? 1.6 : 2.4, c.A);
            // Alle Stiele, Blätter und Blüten liegen in wenigen gemeinsamen Zeichnungen, und nur die Stiele leuchten: Alles andere wäre zu teuer für jedes Bild
            var ranken = Enumerable.Range(0, n).Select(i => { double a = (double)i / (n - 1) - .5; return (A: a, L: (kl ? 7 : 15) + r() * (kl ? 3 : 13), Ph: r() * 2 * P, D: Math.Abs(a) * .5, Hell: i % 2); }).ToArray();
            var stiele = c.Weg(g, kl ? 1 : 1.5, c.A); var matt = c.I.G(c.Hinten); var laub = c.Weg(matt, 0, null, c.A); var blueten = new[] { c.Weg(matt, 0, null, c.B), c.Weg(matt, 0, null, Mi(c.B, Weiss, .45)) }; var kerne = c.Weg(matt, 0, null, Weiss); foreach (var e in blueten.Append(laub).Append(kerne)) e.Strich = null;
            var fall = Enumerable.Range(0, kl ? 3 : 10).Select(i => (X: r(), V: .7 + r() * .6, Ph: r() * 6, D: r() * .5, E: c.Weg(matt, 0, null, i % 2 == 0 ? c.B : c.A))).ToArray(); foreach (var f in fall) f.E.Strich = null; double unten = 0;
            return t =>
            {
                double u = c.U, w = c.W, h = c.H; if (c.Neu) unten = Bei(c.T, w / 2, h); double br = kl ? w * .62 : w - 58, an = R.Aus(S(t, 0, .4)), zu = R.Weich(S(t, 2.05, 2.6)), takt = S(t, .9, 1.1) * (1 - S(t, 2, 2.3));
                if (Deck(leiste, zu < 1 ? 1 : 0)) leiste.D = Stueck(c.Ort, unten - br / 2 * an * (1 - zu), unten + br / 2 * an * (1 - zu), .4);
                var st = new Weg(); var bl = new Weg(); var kr = new[] { Kreise(), Kreise() }; var ke = Kreise(); bool an0 = false, auf0 = false;
                foreach (var q in ranken)
                {
                    double wa = R.Aus(S(t, .12 + q.D, .72 + q.D)) * (1 - zu), auf = Feder1(S(t, .55 + q.D, 1.15 + q.D)) * (1 - zu); if (wa <= .03) continue;
                    double x0 = w / 2 + q.A * br, wipp = takt * Math.Sin((t - .9) * 2 * P * 1.6 + (q.A > 0 ? 0 : P)), l = q.L * wa * (1 + .1 * Math.Abs(wipp)), bieg = Math.Sin(q.Ph) * 3 + wipp * (kl ? 1.6 : 4.2), x1 = x0 + bieg, y1 = h + 1 + l; an0 = true;
                    st.M(x0, h).Q(x0 - bieg * .4, h + l * .6, x1, y1); double s = kl ? 0 : (q.A > 0 ? 1 : -1) * 5.5 * wa * S(wa, .5, .8), yb = h + l * .45; if (s != 0) bl.M(x0, yb).Q(x0 + s * .5, yb - 3.4, x0 + s, yb).Q(x0 + s * .5, yb + 2.6, x0, yb).Z();
                    if (auf <= .02) continue; auf0 = true; double gr = (kl ? 1.5 : 2.7) * auf; for (int k = 0; k < 5; k++) { double w0 = k * 2 * P / 5 + q.Ph + wipp * .5; kr[q.Hell].Children.Add(new EllipseGeometry(new Point(x1 + Math.Cos(w0) * gr * 1.15, y1 + Math.Sin(w0) * gr * 1.15), gr, gr)); } ke.Children.Add(new EllipseGeometry(new Point(x1, y1), gr * .62, gr * .62));
                }
                if (Deck(stiele, an0 ? .9 : 0)) stiele.D = st.Geo(); if (Deck(laub, an0 && !kl ? .85 : 0)) laub.D = bl.Geo(); for (int i = 0; i < 2; i++) if (Deck(blueten[i], auf0 ? .95 : 0)) { kr[i].Freeze(); blueten[i].D = kr[i]; } if (Deck(kerne, auf0 ? 1 : 0)) { ke.Freeze(); kerne.D = ke; }
                foreach (var f in fall) { double v = S(t, 1.05 + f.D, 2.35 + f.D * .6); if (!Deck(f.E, v <= 0 ? 0 : S(v, 0, .15) * (1 - S(v, .65, 1)))) continue; double x = w / 2 + (f.X - .5) * br + Math.Sin(v * 6 + f.Ph) * (kl ? 2 : 7), y = h + (kl ? 8 : 18) + v * (kl ? 9 : 30) * f.V, d = v * 7 + f.Ph, s = kl ? 1.5 : 2.8; double cx = Math.Cos(d) * s, sy = Math.Sin(d) * s; f.E.D = new Weg().M(x - cx, y - sy).Q(x + sy, y - cx, x + cx, y + sy).Q(x - sy * .4, y + cx * .4, x - cx, y - sy).Z().Geo(); }
            };
        }
        static GeometryGroup Kreise() => new GeometryGroup { FillRule = FillRule.Nonzero };
        /// <summary>Aufspringen: über das Ziel hinaus und zurück.</summary>
        static double Feder1(double v) => v <= 0 ? 0 : v >= 1 ? 1 : 1 + Math.Exp(-6 * v) * -Math.Cos(v * 9.5);

        /// <summary>Windstoß: Eingerollte Luftlinien ziehen von links nach rechts unter der Island durch und nehmen Blätter mit.</summary>
        static Action<double> Windstoss(C c)
        {
            bool kl = c.Klein; int n = kl ? 2 : 4, nb = kl ? 3 : 9; var r = R.Zufall(19); var g = c.G(c.Hinten, c.A, 4); var rand = c.G(c.Vorne, c.A); var spur = c.Weg(rand, kl ? 1.8 : 2.6, c.A);
            var boeen = Enumerable.Range(0, n).Select(i => (Y: (kl ? 5 : 8) + i * (kl ? 5 : 8.5), D: i * .16, L: .5 + r() * .3, Auf: i % 2 == 0 ? -1 : 1, E: c.Weg(g, (kl ? 1.1 : 2) - i * .2, i % 2 == 0 ? c.A : Mi(c.A, Weiss, .4)))).ToArray();
            var blatt = Enumerable.Range(0, nb).Select(i => (Y: r() * (kl ? 12 : 32), D: r() * .7, V: .8 + r() * .5, Ph: r() * 6, E: c.Weg(g, 0, null, i % 3 == 0 ? c.A : c.B))).ToArray(); foreach (var f in blatt) f.E.Strich = null; double links = 0; var wege = new Wegtafel[n];
            return t =>
            {
                double u = c.U, w = c.W, h = c.H;
                if (c.Neu) { links = Bei(c.T, 0, h / 2); for (int i = 0; i < n; i++) { var q = boeen[i]; double x0 = -(kl ? 8 : 46), x1 = w * (.62 + q.L * .5), y = h + q.Y, ro = kl ? 3.4 : 8.5 - i; var z = new List<Point>(); for (int k = 0; k <= 40; k++) { double v = k / 40.0; z.Add(new Point(M(x0, x1, v), y + Math.Sin(v * 5 + i) * (kl ? 1.2 : 3.4))); } var e = z[z.Count - 1]; for (int k = 1; k <= 26; k++) { double a = k / 26.0 * 1.55 * 2 * P, rr = ro * (1 - .62 * k / 26.0); z.Add(new Point(e.X + Math.Sin(a) * rr, e.Y + q.Auf * (rr * -Math.Cos(a) + ro) * -1)); } wege[i] = new Wegtafel(Zug(z), false); } }
                for (int i = 0; i < n; i++) { var q = boeen[i]; double kopf = R.Sinus(S(t, .05 + q.D, 1.05 + q.D)), ende = R.Sinus(S(t, .6 + q.D, 1.7 + q.D)), l = wege[i].Length; if (Deck(q.E, kopf > .01 && ende < .99 ? .85 : 0)) q.E.D = wege[i].Part(l * ende, l * kopf); }
                double k0 = R.Sinus(S(t, .1, 1.25)), k1 = R.Sinus(S(t, .5, 1.75)); if (Deck(spur, k0 > .005 && k1 < .995 ? 1 : 0)) spur.D = Stueck(c.Ort, links - u * k1, links - u * k0, .4);
                foreach (var f in blatt) { double v = S(t, .2 + f.D, .2 + f.D + 1.25 / f.V); if (!Deck(f.E, v <= 0 ? 0 : S(v, 0, .12) * (1 - S(v, .8, 1)))) continue; double x = M(-30, w + (kl ? 14 : 56), v), y = h + 5 + f.Y + Math.Sin(v * 7 + f.Ph) * (kl ? 2.4 : 8), d = v * 11 + f.Ph, s = kl ? 1.6 : 3.5, cx = Math.Cos(d) * s, sy = Math.Sin(d) * s; f.E.D = new Weg().M(x - cx, y - sy).Q(x + sy * .9, y - cx * .9, x + cx, y + sy).Q(x - sy * .9, y + cx * .9, x - cx, y - sy).Z().Geo(); }
            };
        }

        /// <summary>Sternschnuppe: Ein Stern läuft mit langem Schweif einmal um die Island, löst sich unten rechts und zerstiebt.</summary>
        static Action<double> Sternschnuppe(C c)
        {
            bool kl = c.Klein; int n = kl ? 12 : 34, nf = kl ? 5 : 14; var r = R.Zufall(88); var g = c.G(c.Vorne, c.A); var hg = c.G(c.Hinten, c.A, 6); var schweif = Enumerable.Range(0, n).Select(i => c.Weg(g, M(kl ? 2.6 : 4, .5, (double)i / n), Mi(Weiss, c.A, i * 2.4 / n))).ToArray(); var stern = c.Weg(hg, 0, null, Weiss); stern.Strich = null; var flug = c.Weg(hg, kl ? 1.4 : 2.2, c.A);
            var staub = Enumerable.Range(0, nf).Select(i => (V: (i + r() * .7) / nf, Dx: (r() - .5) * 12, G: 1 + r() * 1.2, E: c.Kreis(hg, 1, i % 3 == 0 ? c.B : c.A))).ToArray(); var funken = Enumerable.Range(0, kl ? 6 : 12).Select(i => (W: i * 2 * P / (kl ? 6 : 12), L: .7 + r() * .6, E: c.Weg(hg, kl ? 1 : 1.5, i % 2 == 0 ? c.A : c.B))).ToArray(); double start = 0;
            return t =>
            {
                double u = c.U, w = c.W, h = c.H; if (c.Neu) start = Bei(c.T, w * .86, h); double lauf = R.Weich(S(t, 0, 1.25)), ab = R.Ein(S(t, 1.2, 1.6)), l = u * (kl ? .34 : .3), kopf = start + u * lauf; var o = c.Ort(kopf); double zx = o.X + (kl ? 13 : 58), zy = o.Y + (kl ? 12 : 34), x = M(o.X, zx, ab), y = M(o.Y, zy, ab);
                for (int i = 0; i < n; i++) { double a = l * i / n, e = l * (i + 1) / n, hol = l * R.Weich(S(t, 1.05, 1.5)), da = Math.Min(u * lauf, l - hol); if (Deck(schweif[i], a < da ? 1 - (double)i / n : 0)) schweif[i].D = Stueck(c.Ort, kopf - a, kopf - Math.Min(e, da), .4, 2); }
                double sg = (kl ? 3.6 : 7) * S(t, 0, .12) * (1 - S(t, 1.56, 1.66)); if (Deck(stern, sg > .1 ? 1 : 0)) { var p = new Point[8]; for (int i = 0; i < 8; i++) { double wi = i * P / 4 + t * 2.6, rr = i % 2 == 0 ? sg : sg * .36; p[i] = new Point(x + Math.Cos(wi) * rr, y + Math.Sin(wi) * rr); } stern.D = Zug(p, true); }
                if (Deck(flug, ab > 0 ? 1 - S(t, 1.55, 1.8) : 0)) { double z = Math.Max(0, ab - .55); flug.D = Strecke(M(o.X, zx, z), M(o.Y, zy, z), x, y); }
                foreach (var q in staub) { double los = 1.25 * (.12 + .8 * q.V), v = S(t, los, los + .75); if (!Deck(q.E, v <= 0 ? 0 : 1 - v)) continue; var s = c.Ort(start + u * R.Weich(los / 1.25)); q.E.Rund = q.G * (1 - .5 * v) * (kl ? .7 : 1); Mitte(q.E, s.X + s.Dy * 5 * v + q.Dx * v, s.Y - s.Dx * 5 * v + (kl ? 6 : 16) * v * v); }
                foreach (var q in funken) { double v = S(t, 1.58, 2.2); if (!Deck(q.E, v <= 0 ? 0 : 1 - S(v, .4, 1))) continue; double a = R.Aus(v) * (kl ? 8 : 25) * q.L, e = a + (kl ? 2 : 6) * (1 - v), co = Math.Cos(q.W), si = Math.Sin(q.W); q.E.D = Strecke(zx + co * a, zy + si * a, zx + co * e, zy + si * e); }
            };
        }

        /// <summary>Wellenschlag: Ein Tropfen fällt von der Island, unter ihr laufen Wasserringe auseinander, und der Rand schwappt einmal nach.</summary>
        static Action<double> Wellenschlag(C c)
        {
            bool kl = c.Klein; int nr = kl ? 3 : 4, ns = kl ? 4 : 9; var r = R.Zufall(31); var g = c.G(c.Hinten, c.A, 4); var rand = c.G(c.Vorne, c.A); var tropfen = c.Weg(g, 0, null, c.A); tropfen.Strich = null; var welle = c.Weg(rand, kl ? 1.8 : 2.6, c.A); var hell = c.Weg(rand, kl ? 1 : 1.4, Weiss);
            var ringe = Enumerable.Range(0, nr).Select(i => (D: i * .19, E: c.Weg(g, kl ? 1.1 : 1.9 - i * .25, i == 1 ? c.B : c.A))).ToArray(); var sp = Enumerable.Range(0, ns).Select(i => (X: ((i + .5) / ns - .5) * 2, H: .6 + r() * .6, E: c.Kreis(g, (kl ? .9 : 1.4) + r(), i % 3 == 0 ? c.B : c.A))).ToArray(); double unten = 0;
            return t =>
            {
                double u = c.U, w = c.W, h = c.H, tief = kl ? 13 : 36; if (c.Neu) unten = Bei(c.T, w / 2, h);
                double haengt = R.Weich(S(t, 0, .5)), faellt = S(t, .5, .84), y = h + 3 + (kl ? 2 : 4) * haengt + (tief - (kl ? 5 : 7)) * faellt * faellt, s = (kl ? 2.2 : 4.4) * haengt; if (Deck(tropfen, faellt < 1 && haengt > .03 ? 1 : 0)) { double st = 1 + .7 * S(t, .36, .56) - .3 * faellt; tropfen.D = new Weg().M(w / 2, y - s * 1.7 * st).C(w / 2 + s * .5, y - s * .7, w / 2 + s, y - s * .2, w / 2 + s, y + s * .3).C(w / 2 + s, y + s * 1.3, w / 2 - s, y + s * 1.3, w / 2 - s, y + s * .3).C(w / 2 - s, y - s * .2, w / 2 - s * .5, y - s * .7, w / 2, y - s * 1.7 * st).Z().Geo(); }
                foreach (var q in ringe) { double v = S(t, .84 + q.D, 1.95 + q.D); if (!Deck(q.E, v <= 0 || v >= 1 ? 0 : (1 - v) * .95)) continue; double rx = (kl ? 17 : w * .46) * R.Aus(v), ry = rx * (kl ? .3 : .13); q.E.D = Ellipse(w / 2, h + tief, rx, ry); }
                foreach (var q in sp) { double v = S(t, .84, 1.5); if (!Deck(q.E, v <= 0 ? 0 : 1 - S(v, .7, 1))) continue; Mitte(q.E, w / 2 + q.X * (kl ? 9 : 34) * v, h + tief - (kl ? 12 : 27) * q.H * 4 * v * (1 - v)); }
                // Der Rand schwappt: von unten nach außen und oben wieder zusammen
                double kopf = R.Sinus(S(t, .84, 1.6)), ende = R.Sinus(S(t, 1.25, 2.15));
                if (Deck(welle, kopf > .005 && ende < .995 ? 1 : 0)) { var gr = new GeometryGroup(); gr.Children.Add(Wasser(c, unten, u, ende, kopf, 1, t, kl)); gr.Children.Add(Wasser(c, unten, u, ende, kopf, -1, t, kl)); welle.D = gr; }
                double z0 = Math.Max(ende, kopf - .12); if (Deck(hell, kopf > .02 && ende < .99 ? 1 - S(t, 1.55, 1.85) : 0)) { var gr = new GeometryGroup(); gr.Children.Add(Wasser(c, unten, u, z0, kopf, 1, t, kl)); gr.Children.Add(Wasser(c, unten, u, z0, kopf, -1, t, kl)); hell.D = gr; }
            };
        }
        static Geometry Ellipse(double x, double y, double rx, double ry) { var e = new EllipseGeometry(new Point(x, y), Math.Max(.1, rx), Math.Max(.1, ry)); e.Freeze(); return e; }
        static Geometry Wasser(C c, double von, double u, double a, double b, int seite, double t, bool kl)
        {
            int n = Math.Max(3, (int)(Math.Abs(b - a) * u / 2 / 4)); var p = new Point[n + 1]; for (int i = 0; i <= n; i++) { double l = M(a, b, (double)i / n) * u / 2; var q = c.Ort(von + seite * l); double ab = (kl ? .8 : 2) * Math.Sin(l * (kl ? .5 : .16) - t * 9) * S(b - l / (u / 2), 0, .1); p[i] = new Point(q.X + q.Dy * ab, q.Y - q.Dx * ab); }
            return Zug(p);
        }
    }
}
