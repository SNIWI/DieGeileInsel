using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    /// <summary>Wo ein Anlass-Licht läuft: Ebenen vor und hinter der Form, ihre Größe und ihr Rand.</summary>
    public sealed class Scheinort
    {
        public Kn Vorne, Hinten; public Func<double> W, H; public Func<Wegtafel> Rand;
        /// <summary>Kleiner Kreis: weniger und kleinere Teile.</summary>
        public bool Klein;
        /// <summary>Bewegt die ganze Form (x, y, Grad), samt Licht. null = sie bleibt stehen.</summary>
        public Action<double, double, double> Bewege;
        /// <summary>Wie weit sie sich bewegen darf: 0 = gar nicht, 1 = ganz.</summary>
        public double Flug;
    }

    /// <summary>
    /// Zwölf Lichter, für jeden Anlass eins pro Spiel, dazu fünf freie (ScheinFrei.cs). Alle sind selbst entworfen und gezeichnet.
    /// Jedes arbeitet auf dem Rand der Island oder eines Kreises und verlischt von hinten nach vorne. Namen und Regeln stehen in Services/Randlichter.cs.
    /// </summary>
    public static partial class Schein
    {
        const double P = Math.PI;
        static double K(double v) => R.Klemm(v);
        static double M(double a, double b, double t) => a + (b - a) * t;
        static double S(double t, double von, double bis) => R.Stueck(t, von, bis);

        /// <summary>Gerüst eines Lichts: Ebenen, Weg und Farben.</summary>
        sealed class C
        {
            public Insel I; public Kn Vorne, Hinten; public Wegtafel T; public bool Klein, Neu; public double St = 1, W, H, Flug; public Action<double, double, double> Bewege; public Color A, B, Gut, Rot;
            public double U => T.Length;
            public (double X, double Y, double Dx, double Dy) Ort(double l) => T.At(l);
            /// <summary>Gruppe mit Leuchten in der Farbe f.</summary>
            public Kn G(Kn wo, Color f, double r = 4) { var g = I.G(wo); g.Attr("fill", "none").Attr("stroke-linecap", "round").Attr("stroke-linejoin", "round"); g.Schein(Pinsel(f), r * M(.5, 1, K(St))); if (St > 1) g.Schein(Pinsel(f), r * 1.6); return g; }
            public Kn Weg(Kn wo, double dick, Color? strich = null, Color? fuell = null) { var e = I.Svg("path", wo, "stroke-width", dick); if (strich is { } s) e.StrichFarbe(s); if (fuell is { } f) e.FuellFarbe(f); return Aus(e); }
            public Kn Kreis(Kn wo, double r, Color? fuell = null, Color? strich = null, double dick = 1) { var e = I.Svg("circle", wo, "r", r, "stroke-width", dick); if (fuell is { } f) e.FuellFarbe(f); if (strich is { } s) e.StrichFarbe(s); return Aus(e); }
            static Kn Aus(Kn e) { e.An = false; return e; }
        }
        static Brush Pinsel(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
        static Color Mi(Color a, Color b, double t) { t = K(t); return Color.FromRgb((byte)Math.Round(M(a.R, b.R, t)), (byte)Math.Round(M(a.G, b.G, t)), (byte)Math.Round(M(a.B, b.B, t))); }
        static readonly Color Weiss = Colors.White;
        /// <summary>Deckkraft; ganz durchsichtig = aus der Zeichnung.</summary>
        static bool Deck(Kn e, double v) { bool an = v > .004; e.An = an; if (an) e.Deck = v; return an; }
        static void Mitte(Kn e, double x, double y) { e.Cx = x; e.Cy = y; }

        static Geometry Zug(IList<Point> p, bool zu = false)
        {
            var g = new StreamGeometry { FillRule = FillRule.Nonzero }; if (p.Count > 1) using (var c = g.Open()) { c.BeginFigure(p[0], zu, zu); for (int i = 1; i < p.Count; i++) c.LineTo(p[i], true, true); }
            g.Freeze(); return g;
        }
        static Geometry Strecke(double x0, double y0, double x1, double y1) => Zug(new[] { new Point(x0, y0), new Point(x1, y1) });
        /// <summary>Stück des Wegs von a bis b, um ab nach außen versetzt.</summary>
        static Geometry Stueck(Func<double, (double X, double Y, double Dx, double Dy)> ort, double a, double b, double ab = 0, int n = 0)
        {
            if (n <= 0) n = Math.Max(2, (int)Math.Ceiling(Math.Abs(b - a) / 6)); var p = new Point[n + 1]; for (int i = 0; i <= n; i++) { var q = ort(M(a, b, (double)i / n)); p[i] = new Point(q.X + q.Dy * ab, q.Y - q.Dx * ab); }
            return Zug(p);
        }
        /// <summary>Stelle auf dem Weg, die (x, y) am nächsten liegt.</summary>
        static double Bei(Wegtafel t, double x, double y) { double b = 0, d = 1e9; for (int i = 0; i < 90; i++) { double l = t.Length * i / 90; var p = t.At(l); double q = (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y); if (q < d) { d = q; b = l; } } return b; }

        static readonly Dictionary<string, (double Sek, Func<C, Action<double>> Baue)> Alle = new Dictionary<string, (double, Func<C, Action<double>>)>
        {
            ["erwacht"] = (2.7, Erwacht), ["sternbild"] = (3.1, Sternbild), ["huelle"] = (1.95, Lichtschluss), ["zielstrahl"] = (2.5, Zielstrahl),
            ["spirale"] = (2.5, Spirale), ["bodenringe"] = (2.9, Bodenringe), ["vierlichter"] = (2.6, VierLichter), ["dunst"] = (2.7, Dunst),
            ["faeden"] = (2.8, Faeden), ["schattenlinien"] = (2.9, Schattenlinien), ["traenen"] = (2.6, Traenen), ["schattentor"] = (2.5, Schattentor),
            ["lichtstoss"] = (2.0, Lichtstoss), ["bluetenfest"] = (2.65, Bluetenfest), ["windstoss"] = (2.1, Windstoss), ["sternschnuppe"] = (2.25, Sternschnuppe), ["wellenschlag"] = (2.6, Wellenschlag),
            ["quellteich"] = (2.6, Quellteich), ["steilflug"] = (3.0, Steilflug), ["felshuelle"] = (2.7, Felshuelle), ["donnerschlag"] = (2.5, Donnerschlag), ["schwur"] = (3.0, Schwur)
        };
        public static bool Kennt(string key) => key != null && Alle.ContainsKey(key);
        public static double Sekunden(string key) => Alle.TryGetValue(key, out var q) ? q.Sek : 0;

        /// <summary>Grundfarben je Spiel: Farbe 1, Farbe 2, hell und die Farbe für Fehler.</summary>
        static (string A, string B, string Gut, string Rot) Grund(string spiel) => spiel switch
        {
            "totk" => ("#6BFFCF", "#F0C766", "#F4FFE9", "#FF3B52"), "tp" => ("#FFD98A", "#4BF0D4", "#FFF3C9", "#FF7A3D"), _ => ("#5AD8FF", "#FF9A3C", "#9BF0FF", "#FF4B5C")
        };

        /// <summary>Licht starten. welt = Farben der Welt, wenn das Licht zum Layout an dieser Stelle gehört; a und b = eigene Farben (null = von selbst). null = kein solches Licht.</summary>
        public static Lauf Los(Insel isl, string key, Scheinort o, string spiel, WeltFarben welt, Color? a, Color? b, double tempo, double staerke, bool aufEinmal = false, Action ende = null)
        {
            if (!Alle.TryGetValue(key, out var art)) return null;
            var g = Grund(spiel); Color F(string s) => Farben.Lies(s);
            string h1 = g.A, h2 = g.B; if (welt != null) { if (spiel == "tp") h2 = welt.A; else { h1 = welt.A; h2 = welt.B; } }
            if (Eigen.TryGetValue(key, out var eigen)) { h1 = eigen.A; h2 = eigen.B; }   // die Kräfte behalten ihre Farben (ScheinKraefte.cs)
            var c = new C { I = isl, Klein = o.Klein, Flug = o.Bewege == null ? 0 : o.Flug, Bewege = o.Bewege, St = staerke, A = a ?? F(h1), B = b ?? F(h2), Gut = F(g.Gut), Rot = a ?? F(g.Rot), Vorne = isl.G(o.Vorne), Hinten = isl.G(o.Hinten) };
            c.W = o.W(); c.H = o.H(); c.T = o.Rand(); c.Neu = true; double grund = staerke < 1 ? .6 : 1, sek = art.Sek, bis = aufEinmal ? .72 : 1, aw = -1, ah = -1; c.Vorne.Deck = c.Hinten.Deck = grund;
            Action<double> bild = null;
            return isl.Lauf(sek * bis / Math.Max(.1, tempo), p =>
            {
                double w = o.W(), h = o.H(); bild ??= art.Baue(c); c.Neu = Math.Abs(w - aw) > .3 || Math.Abs(h - ah) > .3; if (c.Neu) { aw = c.W = w; ah = c.H = h; c.T = o.Rand(); }
                double t = p * sek * bis; if (aufEinmal) c.Vorne.Deck = c.Hinten.Deck = grund * (1 - R.Weich(S(p, .55, 1))); bild(t);
            }, null, 0, () => { c.Vorne.Fort(); c.Hinten.Fort(); ende?.Invoke(); });
        }

        // ==================== Breath of the Wild ====================
        /// <summary>Schrein erwacht: Unter der Island läuft Strom aus dem Boden herauf, teilt sich und zieht links und rechts am Rand hoch. Orange wird blau.</summary>
        static Action<double> Erwacht(C c)
        {
            bool kl = c.Klein; var r = R.Zufall(12); var rand = c.G(c.Vorne, c.A); var boden = c.G(c.Hinten, c.A); int n = kl ? 7 : 19; double fuss = 0; var teile = new List<(int S, double V, double L, bool Pkt, Kn E)>();
            foreach (int s in new[] { 1, -1 }) for (int i = 0; i < n; i++) { bool pkt = i % 3 == 2; teile.Add((s, (i + .12) / n, pkt ? 0 : (.72 - .2 * r()) / n, pkt, c.Weg(rand, pkt ? kl ? 3.2 : 4.4 : kl ? 2 : 2.5, c.A))); }
            // Leiterbahnen im Boden: kommen von außen, knicken und treffen sich unter der Mitte
            double G = kl ? 14 : 34; var lage = kl ? new[] { (0.0, 1.0), (9, .7), (-9, .7) } : new[] { (0.0, 1.0), (16, .86), (-16, .86), (38, .62), (-38, .62), (66, .4), (-66, .4) };
            var bahnen = lage.Select(q => (X: q.Item1, Y: G * q.Item2, L: c.Weg(boden, kl ? 1.6 : 2.1, c.B), K: c.Kreis(boden, kl ? 2 : 3.1, null, c.B, kl ? 1.3 : 1.7), P: c.Kreis(boden, kl ? .8 : 1.2, c.B))).ToArray(); var wege = new Wegtafel[bahnen.Length];
            var blitz = c.Weg(rand, kl ? 3 : 4, Weiss);
            return t =>
            {
                double u = c.U, w = c.W, h = c.H;
                if (c.Neu)
                {
                    fuss = Bei(c.T, w / 2, h); foreach (var m in teile) { double l0 = fuss + m.S * m.V * u / 2; m.E.D = m.Pkt ? Stueck(c.Ort, l0, l0 + .05, kl ? 0 : .6, 1) : Stueck(c.Ort, l0, l0 + m.S * m.L * u / 2, kl ? 0 : .6); }
                    for (int i = 0; i < bahnen.Length; i++) { var q = bahnen[i]; double y0 = h + 4, xm = w / 2 + q.X * .32, x1 = w / 2 + q.X, kn = Math.Min(q.Y * .55, Math.Abs(x1 - xm)); wege[i] = new Wegtafel(Zug(new[] { new Point(x1, y0 + q.Y - 3.4), new Point(x1, y0 + Math.Max(2, q.Y * .3) + kn * .25), new Point(xm, y0 + 1) }), false); Mitte(q.K, x1, y0 + q.Y); Mitte(q.P, x1, y0 + q.Y); }
                }
                double kopf = R.Sinus((t - .28) / .95), hinten = R.Sinus((t - 1.35) / 1.1);
                for (int i = 0; i < bahnen.Length; i++)
                {
                    var q = bahnen[i]; double v = R.Aus(S(t, .02 + i * .02, .34 + i * .02)), zu = R.Ein(S(t, .95 + i * .035, 1.4 + i * .035)), len = wege[i].Length; if (Deck(q.L, v > .01 && zu < 1 ? 1 : 0)) q.L.D = wege[i].Part(len * zu, len * v);
                    double um = S(t, .16, .4); var f = um < .5 ? Mi(c.B, Weiss, um * 2) : Mi(Weiss, c.A, um * 2 - 1); q.L.StrichFarbe(f); q.K.StrichFarbe(f); q.P.FuellFarbe(f); double d = v * (1 - S(zu, 0, .3)); Deck(q.K, d); Deck(q.P, d);
                }
                foreach (var m in teile) if (Deck(m.E, t < .28 ? 0 : S(kopf, m.V - .01, m.V + .02) * (1 - S(hinten, m.V - .02, m.V + .05)))) m.E.StrichFarbe(Mi(Weiss, c.A, S(kopf - m.V, .02, .16)));
                double g = S(t, 1.2, 1.3) * (1 - S(t, 1.35, 2.5)), ob = fuss + u / 2, L = M(kl ? 5 : 16, 0, S(t, 1.9, 2.5)); if (Deck(blitz, g)) blitz.D = Stueck(c.Ort, ob - L, ob + L, .4);
            };
        }

        /// <summary>Sternbild: Unter der Island leuchten Punkte auf, Linien verbinden sie der Reihe nach, und so gehen sie auch wieder aus.</summary>
        static Action<double> Sternbild(C c)
        {
            bool kl = c.Klein; var g = c.G(c.Hinten, c.B); var rand = c.G(c.Vorne, c.B, 3); var pk = kl ? new[] { (-13, 12), (-4, 17), (6, 13), (14, 19) } : new[] { (-118, 14), (-86, 27), (-50, 16), (-20, 33), (16, 22), (46, 34), (80, 17), (112, 26) }; int n = pk.Length, m = kl ? 12 : 34;
            var linie = pk.Skip(1).Select(_ => c.Weg(g, kl ? 1.1 : 1.5, c.B)).ToArray(); var extra = (kl ? new (int, int)[0] : new[] { (1, 3), (4, 6) }).Select(q => { var e = c.Weg(g, 1, c.B); e.Muster(1.5, 4); return (q.Item1, q.Item2, E: e); }).ToArray();
            var stern = pk.Select(_ => { var f = c.Weg(g, 1, c.B); f.Muster(1, 3.4); return (Hof: c.Kreis(g, kl ? 3.4 : 5.6, null, c.B, kl ? .9 : 1.2), K: c.Kreis(g, kl ? 1.4 : 2.4, Weiss), Faden: f); }).ToArray(); var rs = Enumerable.Range(0, m).Select(_ => c.Kreis(rand, kl ? 1.1 : 1.6, c.B)).ToArray();
            return t =>
            {
                double w = c.W, h = c.H, f = Math.Min(1.12, w / 290); double X(int i) => w / 2 + pk[i].Item1 * (kl ? 1 : f); double Y(int i) => h + pk[i].Item2;
                if (c.Neu)
                {
                    for (int i = 0; i < m; i++) { var p = c.Ort(c.U * i / m); Mitte(rs[i], p.X, p.Y); }
                    for (int i = 0; i < n; i++) { Mitte(stern[i].Hof, X(i), Y(i)); Mitte(stern[i].K, X(i), Y(i)); stern[i].Faden.D = Strecke(X(i), Y(i) - 7, X(i), h + 3); }
                    foreach (var q in extra) q.E.D = Strecke(X(q.Item1), Y(q.Item1), X(q.Item2), Y(q.Item2));
                }
                double pu = .5 + .5 * Math.Sin(t * 5);
                for (int i = 0; i < n; i++)
                {
                    double an = S(t, .1 + i * .11, .28 + i * .11), q = an * (1 - S(t, 2 + i * .1, 2.22 + i * .1)), sp = 1 + 1.2 * (1 - S(t, .2 + i * .11, .55 + i * .11)); Deck(stern[i].K, q); if (Deck(stern[i].Hof, q * (.55 + .35 * pu))) stern[i].Hof.Rund = (kl ? 3.4 : 5.6) * (an < 1 ? 1 : sp); Deck(stern[i].Faden, q * .55);
                }
                for (int i = 0; i < linie.Length; i++) { double v = R.Sinus(S(t, .2 + i * .11, .42 + i * .11)), l = R.Sinus(S(t, 2.08 + i * .1, 2.3 + i * .1)); if (Deck(linie[i], v > l ? 1 : 0)) linie[i].D = Strecke(M(X(i), X(i + 1), l), M(Y(i), Y(i + 1), l), M(X(i), X(i + 1), v), M(Y(i), Y(i + 1), v)); }
                for (int i = 0; i < extra.Length; i++) Deck(extra[i].E, .6 * S(t, .7 + i * .3, 1 + i * .3) * (1 - S(t, 2.1 + i * .3, 2.4 + i * .3)));
                double k = R.Sinus(t / 1.1), hh = R.Sinus((t - 1.7) / 1.1); for (int i = 0; i < m; i++) { double v = (double)i / m, q = S(k, v, v + .05) * (1 - S(hh, v, v + .05)); Deck(rs[i], q * (.5 + .5 * Math.Sin(t * 6 - i * .9)) + q * .25); }
            };
        }

        /// <summary>Lichtschluss: Von oben laufen zwei Lichter links und rechts um die Island und treffen sich unten. Der Ring ist zu, eine Welle geht hinaus, Funken steigen.</summary>
        static Action<double> Lichtschluss(C c)
        {
            bool kl = c.Klein; var g = c.G(c.Vorne, c.A); var hof = c.G(c.Hinten, c.A, 6); double dick = kl ? 2 : 2.8; int nf = kl ? 5 : 12; var r = R.Zufall(23);
            var seiten = new[] { 1, -1 }.Select(v => (V: v, Spur: c.Weg(g, dick, c.A), Kopf: c.Kreis(g, kl ? 2.2 : 3.4, Weiss))).ToArray(); var wellen = new[] { 0.0, .17 }.Select(v => (V: v, E: c.Weg(hof, kl ? 1 : 1.6, c.A))).ToArray(); var blitz = c.Weg(g, kl ? 3 : 4.4, Weiss);
            var funken = Enumerable.Range(0, nf).Select(i => (X: ((i + .5) / nf - .5) * 2, H: .5 + r() * .5, D: r() * .16, E: c.Kreis(hof, (kl ? 1 : 1.5) + r() * .9, i % 3 == 0 ? c.B : c.A))).ToArray(); double oben = 0;
            return t =>
            {
                double u = c.U, w = c.W, h = c.H; if (c.Neu) oben = Bei(c.T, w / 2, 0);
                double vor = R.Weich(S(t, .02, .66)), zu = R.Sinus(S(t, 1.15, 1.9)); var ton = Mi(c.B, c.A, S(t, .5, .74));
                foreach (var q in seiten)
                {
                    if (Deck(q.Spur, vor > .002 && zu < .998 ? 1 : 0)) { q.Spur.D = Stueck(c.Ort, oben + q.V * zu * u / 2, oben + q.V * vor * u / 2, kl ? 0 : .5); q.Spur.StrichFarbe(ton); }
                    if (Deck(q.Kopf, S(t, .02, .08) * (1 - S(t, .66, .76)))) { var o = c.Ort(oben + q.V * vor * u / 2); Mitte(q.Kopf, o.X, o.Y); }
                }
                // unten geschlossen: heller Schlag, der sich nach beiden Seiten verteilt
                double sch = S(t, .64, .7) * (1 - S(t, .72, 1.1)), L = M(kl ? 4 : 10, kl ? 16 : 74, R.Aus(S(t, .64, 1.1))); if (Deck(blitz, sch)) blitz.D = Stueck(c.Ort, oben + u / 2 - L, oben + u / 2 + L, kl ? 0 : .5);
                foreach (var q in wellen) { double v = S(t, .68 + q.V, 1.42 + q.V); if (Deck(q.E, v <= 0 || v >= 1 ? 0 : (1 - v) * (1 - v) * .8)) q.E.D = Stueck(c.Ort, oben, oben + u, R.Aus(v) * (kl ? 6 : 13)); }
                foreach (var q in funken) { double v = S(t, .68 + q.D, 1.62 + q.D); if (!Deck(q.E, v <= 0 ? 0 : S(v, 0, .1) * (1 - S(v, .55, 1)))) continue; double e = R.Aus(v), f = 4 * v * (1 - v); Mitte(q.E, w / 2 + q.X * (kl ? 15 : w * .34) * e, h + 3 + (kl ? 9 : 22) * q.H * f + (kl ? 3 : 8) * v); }
            };
        }

        /// <summary>Zielstrahl: Eine dünne Linie tastet die Island ab, der Zielring zieht sich dreimal zu, dann glüht der Rand und verlischt.</summary>
        static Action<double> Zielstrahl(C c)
        {
            bool kl = c.Klein; var rot = c.Rot; var g = c.G(c.Vorne, rot); var lin = c.Weg(g, kl ? 1.2 : 1.6, rot); var ring = new[] { c.Kreis(g, 13, null, rot, 2), c.Kreis(g, 17, null, rot, 1.1) }; var kreuz = c.Weg(g, 1.6, rot); int n = kl ? 14 : 44; var rs = Enumerable.Range(0, n).Select(i => c.Weg(g, i % 4 == 3 ? 3.8 : 2.4, rot)).ToArray();
            return t =>
            {
                double u = c.U, w = c.W, h = c.H; if (c.Neu) for (int i = 0; i < n; i++) rs[i].D = Stueck(c.Ort, u * (i + .15) / n, u * (i + (i % 4 == 3 ? .2 : .8)) / n, .4);
                double x = kl ? w / 2 : 26, y = h / 2, such = S(t, 0, .85), da = 1 - S(t, .92, 1.02), hx = M(w + 60, x, R.Aus(such)), hy = y + Math.Sin(t * 13) * h * .32 * (1 - such); if (Deck(lin, da * (t > .02 ? .9 : 0))) lin.D = Strecke(w + (kl ? 24 : 120), h + (kl ? 22 : 78), hx, hy);
                double zu = M(kl ? 20 : 26, kl ? 9 : 13, R.Aus(K(t / .9) * 3 % 1)); for (int i = 0; i < 2; i++) { Mitte(ring[i], hx, hy); ring[i].Rund = zu + i * 4; Deck(ring[i], da * (i == 1 ? .5 : 1)); }
                if (Deck(kreuz, da)) { var k = new Weg(); for (int i = 0; i < 4; i++) { double q = i * P / 2 + t * 1.6, r = zu + 2; k.M(hx + Math.Cos(q) * r, hy + Math.Sin(q) * r).L(hx + Math.Cos(q) * (r + 6), hy + Math.Sin(q) * (r + 6)); } kreuz.D = k.Geo(); }
                double gl = S(t, .92, 1), hint = R.Sinus((t - 1.35) / 1.05), fl = 1 - .45 * (.5 + .5 * Math.Sin((t - .95) * 16)) * (1 - S(t, 1.3, 1.5)); var f = Mi(Weiss, rot, S(t, .95, 1.2)); for (int i = 0; i < n; i++) { double v = (double)i / n; if (Deck(rs[i], gl * (1 - S(hint, v - .02, v + .05)) * fl)) rs[i].StrichFarbe(f); }
            };
        }

        // ==================== Tears of the Kingdom ====================
        /// <summary>Lichtspirale: Zwei Bänder winden sich um die Island, vorne herum und hinten herum. Das Ende holt den Kopf ein.</summary>
        static Action<double> Spirale(C c)
        {
            bool kl = c.Klein; double dreh = kl ? 1.6 : 3.2; int n = kl ? 44 : 120, nf = kl ? 4 : 12;
            var bz = new[] { 0, 1 }.Select(i => { var f = i == 1 ? c.B : c.A; var hi = c.G(c.Hinten, c.A, 5); var vo = c.G(c.Vorne, c.A); var h = c.Weg(hi, 0, null, f); h.FuellDeck = .8; var v = c.Weg(vo, 0, null, f); h.Strich = v.Strich = null; var kern = c.Weg(vo, kl ? .7 : 1.1, Weiss); kern.StrichDeck = .75; return (I: i, H: h, V: v, Kern: kern, Kopf: c.Kreis(vo, kl ? 1.8 : 2.8, Weiss)); }).ToArray();
            var r = R.Zufall(5); var fu = Enumerable.Range(0, nf).Select(i => (V: (i + r()) / nf, Dx: (r() - .5) * 18, G: 1 + r() * 1.4, E: c.Kreis(c.Hinten, 1, i % 3 != 0 ? c.A : c.B))).ToArray();
            return t =>
            {
                double w = c.W, h = c.H, kopf = R.Sinus(t / 1.65), hint = Math.Max(R.Sinus((t - .62) / 1.75), kopf - .62), ab = kl ? 5 : 9, A = h / 2 + (kl ? 5 : 8); (double X, double Y, double Z) Ort3(double s, double ph) { double q = s * dreh * 2 * P + ph; return (M(-ab, w + ab, s), h / 2 + Math.Sin(q) * A, Math.Cos(q)); }
                foreach (var x in bz)
                {
                    double ph = x.I * P - P / 2; var vorn = new StreamGeometry { FillRule = FillRule.Nonzero }; var hinten = new StreamGeometry { FillRule = FillRule.Nonzero }; var mitte = new StreamGeometry(); var lauf = new List<(double X, double Y, double B)>(); bool? vor = null; bool hatV = false, hatH = false;
                    using (var cv = vorn.Open()) using (var ch = hinten.Open()) using (var ck = mitte.Open())
                    {
                        void Zu()
                        {
                            if (lauf.Count < 2) return; int z = lauf.Count; var li = new Point[z]; var re = new Point[z];
                            for (int i = 0; i < z; i++) { var a = lauf[Math.Max(0, i - 1)]; var b = lauf[Math.Min(z - 1, i + 1)]; double dx = b.X - a.X, dy = b.Y - a.Y, le = Math.Sqrt(dx * dx + dy * dy); if (le < 1e-6) le = 1; var p = lauf[i]; li[i] = new Point(p.X - dy / le * p.B, p.Y + dx / le * p.B); re[z - 1 - i] = new Point(p.X + dy / le * p.B, p.Y - dx / le * p.B); }
                            var q = vor == true ? cv : ch; q.BeginFigure(li[0], true, true); q.PolyLineTo(li, false, false); q.PolyLineTo(re, false, false); if (vor == true) { hatV = true; ck.BeginFigure(new Point(lauf[0].X, lauf[0].Y), false, false); ck.PolyLineTo(lauf.Select(p => new Point(p.X, p.Y)).ToArray(), true, true); } else hatH = true;
                        }
                        int m = Math.Max(2, (int)Math.Ceiling(n * (kopf - hint)));
                        if (kopf - hint > .004) for (int i = 0; i <= m; i++)
                            {
                                double k = (double)i / m; var (px, py, pz) = Ort3(M(hint, kopf, k), ph); double br = (kl ? .9 : 1.55) * (.75 + .45 * pz) * (.25 + .75 * Math.Pow(k, .6)) * Math.Min(1, (1 - k) * 12 + .35) * (.8 + .2 * c.St); bool front = pz >= 0;
                                if (vor.HasValue && front != vor) { lauf.Add((px, py, br)); Zu(); lauf.Clear(); } vor = front; lauf.Add((px, py, br));
                            }
                        Zu();
                    }
                    vorn.Freeze(); hinten.Freeze(); mitte.Freeze(); if (Deck(x.V, hatV ? 1 : 0)) x.V.D = vorn; if (Deck(x.H, hatH ? 1 : 0)) x.H.D = hinten; if (Deck(x.Kern, hatV ? 1 : 0)) x.Kern.D = mitte; var o = Ort3(kopf, ph); Mitte(x.Kopf, o.X, o.Y); Deck(x.Kopf, o.Z > -.1 && t < 1.68 ? K(t / .12) : 0);
                }
                foreach (var q in fu) { double t0 = .15 + q.V * 1.5, l = S(t, t0, t0 + .85); if (!Deck(q.E, l > 0 && l < 1 ? Math.Sin(P * l) : 0)) continue; Mitte(q.E, M(-ab, w + ab, q.V) + q.Dx * l, h + 4 + 24 * l); q.E.Rund = q.G * (1 - .5 * l) * (kl ? .7 : 1); }
            };
        }

        /// <summary>Bodenringe: Leuchtende Ringe mit kleinen Haken breiten sich um die Island aus, wie auf dem Boden vor einem Schrein.</summary>
        static Action<double> Bodenringe(C c)
        {
            bool kl = c.Klein; var g = c.G(c.Hinten, c.B); var rs = Enumerable.Range(0, 3).Select(i => (E: c.Weg(g, new[] { 2.6, 1.8, 1.3 }[i] * (kl ? .7 : 1), i % 2 == 1 ? c.A : c.B), H: c.Weg(g, kl ? 1 : 1.5, i % 2 == 1 ? c.A : c.B))).ToArray();
            return t =>
            {
                for (int i = 0; i < 3; i++)
                {
                    var q = rs[i]; double t0 = i * .17, v = R.Aus(S(t, t0, t0 + .75)), ab = M(1, (kl ? new[] { 4.0, 8, 12 } : new[] { 7.0, 15, 24 })[i], v) + (kl ? .5 : 1.2) * Math.Sin(t * 3.4 - i), zu = R.Sinus((t - 1.55 - i * .14) / .95); if (v <= 0 || zu >= 1) { Deck(q.E, 0); Deck(q.H, 0); continue; }
                    double B = c.W + 2 * ab, H = c.H + 2 * ab; var T = Wegtafel.Pill(B, H, Math.Min(H / 2, B / 2), 0); double U = T.Length, dr = (i % 2 == 1 ? -1 : 1) * t * 22; int n = kl ? 4 : new[] { 10, 12, 14 }[i]; var d = new StreamGeometry(); var k = new StreamGeometry(); bool hat = false;
                    using (var cd = d.Open()) using (var ck = k.Open())
                        for (int j = 0; j < n; j++)
                        {
                            double s0 = (double)j / n; if (s0 < zu) continue; hat = true; double l0 = s0 * U + dr, l1 = l0 + U / n * (i == 1 ? .52 : .74); int m = Math.Max(2, (int)Math.Ceiling((l1 - l0) / 6)); for (int a = 0; a <= m; a++) { var p = T.At(M(l0, l1, (double)a / m)); var pt = new Point(p.X - ab, p.Y - ab); if (a == 0) cd.BeginFigure(pt, false, false); else cd.LineTo(pt, true, true); }
                            var e = T.At(l1); double s = (kl ? 2 : 3.6) * (i == 2 ? .8 : 1), nx = e.Dy, ny = -e.Dx, x = e.X - ab, y = e.Y - ab; ck.BeginFigure(new Point(x, y), false, false); double x2 = x + (e.Dx + nx) * s, y2 = y + (e.Dy + ny) * s; ck.QuadraticBezierTo(new Point(x + e.Dx * s, y + e.Dy * s), new Point(x2, y2), true, true);
                            ck.QuadraticBezierTo(new Point(x2 - e.Dx * s * .1 + nx * s * .4, y2 - e.Dy * s * .1 + ny * s * .4), new Point(x2 - e.Dx * s * .8 + nx * s * .3, y2 - e.Dy * s * .8 + ny * s * .3), true, true);
                        }
                    d.Freeze(); k.Freeze(); double da = hat ? v * new[] { 1, .85, .6 }[i] : 0; if (Deck(q.E, da)) q.E.D = d; if (Deck(q.H, da)) q.H.D = k;
                }
            };
        }

        /// <summary>Vier Lichter: Sie steigen unten auf, kreisen einmal um die Island und werden oben zu einem.</summary>
        static Action<double> VierLichter(C c)
        {
            bool kl = c.Klein; var vo = c.G(c.Vorne, c.A, 5); var hi = c.G(c.Hinten, c.A, 5); (Kn G, Kn Sch, Kn K, Kn R) Licht(Kn wo) { var g = c.I.G(wo); var s = c.Weg(g, kl ? 1.4 : 2.4, c.A); s.StrichDeck = .7; s.An = true; var k = c.Kreis(g, kl ? 2 : 3.6, c.Gut); var r = c.Kreis(g, kl ? 3 : 5.6, null, c.B, kl ? .7 : 1.1); k.An = r.An = true; g.An = false; return (g, s, k, r); }
            var li = Enumerable.Range(0, 4).Select(_ => new[] { Licht(vo), Licht(hi) }).ToArray(); var stern = c.Weg(vo, 0, null, Weiss); stern.Strich = null; int n = kl ? 12 : 40; var rs = Enumerable.Range(0, n).Select(_ => c.Weg(vo, kl ? 1.8 : 2.6, c.A)).ToArray(); double ob = 0;
            (double X, double Y, double Z) Ort3(double t, int i) { double w = c.W, h = c.H, auf = R.Aus(S(t, 0, .4)), zus = R.Weich(S(t, .85, 1.45)), dr = i * P / 2 + R.Weich(S(t, 0, 1.45)) * 2 * P * 1.25, x = w / 2 + Math.Cos(dr) * (w / 2 + (kl ? 5 : 13)), y = h / 2 + Math.Sin(dr) * (h / 2 + (kl ? 3 : 7)) * .55 + (1 - auf) * (kl ? 16 : 40); return (M(x, w / 2, zus), M(y, -1, zus), Math.Sin(dr) + zus); }
            double V(int i) => Math.Floor(i / 2.0) / (n / 2.0);
            return t =>
            {
                double u = c.U, w = c.W; if (c.Neu) { ob = Bei(c.T, w / 2, 0); for (int i = 0; i < n; i++) { int s = i % 2 == 1 ? -1 : 1; double l0 = ob + s * V(i) * u / 2; rs[i].D = Stueck(c.Ort, l0, l0 + s * u / n * .72, .4); } }
                for (int i = 0; i < 4; i++)
                {
                    var o = Ort3(t, i); double da = K(t / .18) * (1 - S(t, 1.38, 1.46)); Geometry sch = null; for (int j = 0; j < 2; j++) { var s = li[i][j]; if (!Deck(s.G, o.Z >= 0 == (j == 0) ? da : 0)) continue; s.Sch.D = sch ??= Zug(Enumerable.Range(0, 10).Select(a => { var p = Ort3(Math.Max(0, t - a * .028), i); return new Point(p.X, p.Y); }).ToArray()); Mitte(s.K, o.X, o.Y); Mitte(s.R, o.X, o.Y); }
                }
                double bl = S(t, 1.4, 1.52) * (1 - S(t, 1.6, 2.1)), G = (kl ? 7 : 15) * (.5 + .5 * R.Aus(S(t, 1.4, 1.62)));
                if (Deck(stern, bl)) { double q = G * .16, m = w / 2; stern.D = Zug(new[] { new Point(m, -G), new Point(m + q, -q), new Point(m + G * 1.7, 0), new Point(m + q, q), new Point(m, G * .8), new Point(m - q, q), new Point(m - G * 1.7, 0), new Point(m - q, -q) }, true); }
                double kopf = R.Sinus((t - 1.42) / .6), hint = R.Sinus((t - 1.75) / .8); for (int i = 0; i < n; i++) { double v = V(i); if (Deck(rs[i], t < 1.42 ? 0 : S(kopf, v - .02, v + .02) * (1 - S(hint, v - .02, v + .06)))) rs[i].StrichFarbe(Mi(Weiss, c.A, S(kopf - v, .02, .25))); }
            };
        }

        /// <summary>Roter Dunst: Er quillt dunkelrot um den Rand und löst sich von links nach rechts auf, Glut steigt auf.</summary>
        static Action<double> Dunst(C c)
        {
            bool kl = c.Klein; var rot = c.Rot; var g = c.G(c.Hinten, rot, 6); var fl = c.Weg(g, kl ? 1.2 : 1.8, rot, Mi(Colors.Black, rot, .28)); var fl2 = c.Weg(c.Hinten, 1, rot); fl2.Attr("fill", "none"); var r = R.Zufall(31); var gl = Enumerable.Range(0, kl ? 6 : 18).Select(_ => (V: r(), T0: .2 + r() * 1.5, Dx: (r() - .5) * 26, G: 1 + r() * 1.8, E: c.Kreis(g, 1, rot))).ToArray(); int n = kl ? 48 : 150;
            var a0 = new Point[n]; var b0 = new Point[n];
            return t =>
            {
                double w = c.W, h = c.H, auf = R.Aus(S(t, 0, .5)), G = (kl ? 5 : 11) * (.8 + .2 * c.St), da = 1 - S(t, 2.3, 2.5);
                for (int i = 0; i < n; i++)
                {
                    var p = c.Ort(c.U * i / n); double v = p.X / w, zu = R.Weich(S(t, 1.25 + v * .75, 1.75 + v * .75)), q = (double)i / n * 2 * P, wo = .55 + .3 * Math.Sin(q * 9 + t * 3.1) + .24 * Math.Sin(q * 17 - t * 4.3 + 1) + .16 * Math.Sin(q * 31 + t * 2.2), a = G * auf * (1 - zu) * Math.Max(0, wo) - 1.5 * zu, b = a * 1.6 + 1; a0[i] = new Point(p.X + p.Dy * a, p.Y - p.Dx * a); b0[i] = new Point(p.X + p.Dy * b, p.Y - p.Dx * b);
                }
                if (Deck(fl, da)) fl.D = Zug(a0, true); if (Deck(fl2, da * .45 * auf * (1 - S(t, 1.4, 2.2)) * .5)) fl2.D = Zug(b0, true);
                foreach (var q in gl) { double l = S(t, q.T0, q.T0 + .9); if (!Deck(q.E, l > 0 && l < 1 ? Math.Sin(P * l) : 0)) continue; Mitte(q.E, w * q.V + q.Dx * l, h + 3 + (kl ? 12 : 30) * l * (.5 + q.V * .5)); q.E.Rund = q.G * (1 - .6 * l) * (kl ? .7 : 1); }
            };
        }

        // ==================== Twilight Princess ====================
        const string TRAENE = "M0,-7.4 C1.1,-3.6 4.9,-1.4 4.9,2.5 A4.9,4.9 0 0 1 -4.9,2.5 C-4.9,-1.4 -1.1,-3.6 0,-7.4 Z";
        static Kn Traene(C c, Kn wo) { var g = c.I.G(wo); var t = c.I.Svg("path", g, "d", TRAENE); t.FuellFarbe(c.B); var e = c.I.Svg("ellipse", g, "cx", -1.6, "cy", 2, "rx", 1.1, "ry", 2, "opacity", .8); e.FuellFarbe(Weiss); g.An = false; return g; }

        /// <summary>Goldene Fäden: Zwei Fäden umschlingen den Rand, hinter ihnen lösen sich Lichttropfen und fallen.</summary>
        static Action<double> Faeden(C c)
        {
            bool kl = c.Klein; var vo = c.G(c.Vorne, c.A); var fa = new[] { c.Weg(vo, 0, null, c.A), c.Weg(vo, 0, null, Weiss) }; foreach (var f in fa) f.Strich = null; var kopf = c.Kreis(vo, kl ? 1.9 : 3.2, Weiss); var hof = c.Kreis(vo, kl ? 3.6 : 6.6, null, c.A); var hi = c.G(c.Hinten, c.B); int nT = kl ? 3 : 8;
            var tr = Enumerable.Range(0, nT).Select(i => (V: (i + .5) / nT, G: Traene(c, hi), R: c.Ellipse(hi))).ToArray();
            return t =>
            {
                double u = c.U, w = c.W, h = c.H, Z = 1.18, kv = Z * R.Sinus(t / 1.75), hv = Math.Max(Z * R.Sinus((t - .6) / 1.8), kv - .55), L = kv - hv, welle = kl ? 5 : Math.Round(u / 34); int n = kl ? 40 : 96;
                for (int j = 0; j < 2; j++)
                {
                    if (!Deck(fa[j], L < .004 ? 0 : 1)) continue; var p = new Point[2 * n + 2];
                    for (int i = 0; i <= n; i++) { double k = (double)i / n, s = hv + L * k, ph = s * welle * 2 * P + j * P, ab = Math.Sin(ph) * (kl ? 1.5 : 2.7) * Math.Min(1, k * 5), br = (kl ? .7 : 1.15) * (1 + .35 * Math.Cos(ph)) * (.2 + .8 * Math.Pow(k, .7)) * (.8 + .2 * c.St) * (j == 1 ? .62 : 1); var o = c.Ort(s * u); p[i] = new Point(o.X + o.Dy * (ab + br), o.Y - o.Dx * (ab + br)); p[2 * n + 1 - i] = new Point(o.X + o.Dy * (ab - br), o.Y - o.Dx * (ab - br)); }
                    fa[j].D = Zug(p, true);
                }
                var q0 = c.Ort(kv * u); double da = K(t / .12) * (1 - S(t, 1.7, 1.85)); Mitte(kopf, q0.X, q0.Y); Mitte(hof, q0.X, q0.Y); Deck(kopf, da); Deck(hof, da * .6);
                foreach (var q in tr)
                {
                    double x = M(w * .93, w * .07, q.V), t0 = .62 + q.V * .72, wa = R.Aus(S(t, t0, t0 + .28)), f = S(t, t0 + .24, t0 + .86), G = (kl ? .45 : .85) * wa * (1 - .25 * f), y = h + (kl ? 3 : 5) + (kl ? 14 : 34) * f * f; if (Deck(q.G, wa * (1 - S(f, .88, 1)))) q.G.Lage(x, y, 0, G * (1 - .15 * f), G * (1 + .25 * f));
                    double rg = S(t, t0 + .84, t0 + 1.3); if (Deck(q.R, rg > 0 && rg < 1 ? .9 * (1 - rg) : 0)) { Mitte(q.R, x, h + (kl ? 18 : 42)); q.R.Rx = (kl ? 5 : 13) * R.Aus(rg); q.R.Ry = (kl ? 1.4 : 3.4) * R.Aus(rg); }
                }
            };
        }
        static Kn Ellipse(this C c, Kn wo) { var e = c.I.Svg("ellipse", wo, "rx", 1, "ry", 1, "stroke-width", 1.1); e.StrichFarbe(c.B); e.An = false; return e; }

        /// <summary>Schattenlinien: Aus dem Rand wachsen eckige Linien, pulsieren und ziehen sich der Reihe nach zurück.</summary>
        static Action<double> Schattenlinien(C c)
        {
            bool kl = c.Klein; var f = c.B; var g = c.G(c.Vorne, f); int n = kl ? 7 : 22; var r = R.Zufall(16);
            var li = Enumerable.Range(0, n).Select(i => { double h = (kl ? 5 : 9) + r() * (kl ? 4 : 11); int s = r() < .5 ? -1 : 1; double q = 3 + r() * (kl ? 3 : 7); var e = c.Weg(g, kl ? 1.3 : 2, f); e.Attr("stroke-linecap", "butt").Attr("stroke-linejoin", "miter"); var k = c.I.Svg("rect", g); k.FuellFarbe(f); k.An = false; return (V: (i + .5) / n, H: h, S: s, Q: q, E: e, K: k); }).ToArray(); var rand = c.Weg(g, kl ? 1.5 : 2.2, f);
            return t =>
            {
                double u = c.U, kv = R.Sinus(t / .95), hv = R.Sinus((t - 1.55) / 1.15); if (Deck(rand, kv > hv + .002 ? 1 : 0)) rand.D = Stueck(c.Ort, hv * u, kv * u - .1, .3);
                foreach (var q in li)
                {
                    double au = R.Aus(S(kv, q.V, q.V + .16)), zu = S(hv, q.V - .06, q.V + .06), l = au * (1 - R.Ein(zu)); bool an = Deck(q.E, l > .02 ? .6 + .4 * Math.Sin(t * 5 - q.V * 9) * S(t, .9, 1.1) : 0); Deck(q.K, l > .75 ? S(l, .75, .95) : 0); if (!an) continue;
                    var p = c.Ort(q.V * u); double nx = p.Dy, ny = -p.Dx, H = q.H * Math.Min(1, l * 1.6), Q = q.Q * q.S * K((l - .55) / .45), x1 = p.X + nx * H, y1 = p.Y + ny * H, x2 = x1 + p.Dx * Q, y2 = y1 + p.Dy * Q, z = H * .36 * K((l - .8) / .2); q.E.D = Zug(new[] { new Point(p.X, p.Y), new Point(x1, y1), new Point(x2, y2), new Point(x2 - nx * z, y2 - ny * z) });
                    double G = kl ? 2 : 3.2; q.K.B = q.K.H = G; q.K.X = x1 + nx * (G + 1.5) - G / 2; q.K.Y = y1 + ny * (G + 1.5) - G / 2;
                }
            };
        }

        /// <summary>Lichttränen: Tränen aus Licht kommen herbei und füllen den Rand Stück für Stück mit Gold.</summary>
        static Action<double> Traenen(C c)
        {
            bool kl = c.Klein; var hi = c.G(c.Hinten, c.B); var vo = c.G(c.Vorne, c.A); int n = kl ? 5 : 12, m = kl ? 16 : 48; var r = R.Zufall(44);
            var tr = Enumerable.Range(0, n).Select(i => { double w = M(.12, .88, (i + r()) / n) * P, d = (kl ? 20 : 56) + r() * (kl ? 6 : 26); var f = c.Weg(hi, 1.2, c.B); return (V: (i + .5) / n, W: w, D: d, T0: .05 + i * (.72 / n), G: Traene(c, hi), F: f); }).ToArray(); var rs = Enumerable.Range(0, m).Select(_ => c.Weg(vo, kl ? 2 : 3, c.A)).ToArray(); var x0s = new double[m];
            return t =>
            {
                double u = c.U, w = c.W, h = c.H; if (c.Neu) for (int i = 0; i < m; i++) { double l0 = u * i / m; x0s[i] = c.Ort(l0 + u / m / 2).X / w; rs[i].D = Stueck(c.Ort, l0, l0 + u / m * .8, .4); }
                foreach (var q in tr)
                {
                    double x1 = w * q.V, y1 = h, x0 = w / 2 - Math.Cos(q.W) * (w / 2 + q.D * .5), y0 = h + Math.Sin(q.W) * q.D, p = R.Weich(S(t, q.T0, q.T0 + .72)), hub = kl ? 4 : 12, x = M(x0, x1, p), y = M(y0, y1, p) + Math.Sin(p * P) * hub, an = S(t, q.T0, q.T0 + .16) * (1 - S(p, .95, 1)); if (Deck(q.G, an)) q.G.Lage(x, y, 0, (kl ? .45 : .8) * M(1, .7, p));
                    double p2 = R.Weich(S(t - .09, q.T0, q.T0 + .72)); if (Deck(q.F, an * .3)) q.F.D = Strecke(x, y + 3, M(x0, x1, p2), M(y0, y1, p2) + Math.Sin(p2 * P) * hub + 3);
                }
                double kopf = t < .75 ? 0 : K((t - .75) / .8), hint = R.Sinus((t - 1.75) / .8); for (int i = 0; i < m; i++) { double e = x0s[i]; if (Deck(rs[i], S(kopf, e * .92, e * .92 + .08) * (1 - S(hint, e * .94, e * .94 + .06)))) rs[i].StrichFarbe(Mi(Weiss, c.A, S(t, .75 + e * .8, 1.15 + e * .8))); }
            };
        }

        /// <summary>Schattentor: Der Rand bricht in Quadrate, die von links nach rechts auseinandertreiben.</summary>
        static Action<double> Schattentor(C c)
        {
            bool kl = c.Klein; var rot = c.Rot; var g = c.G(c.Vorne, rot, 3); int n = kl ? 26 : 92; var r = R.Zufall(61); var dunkel = Color.FromRgb(10, 6, 8);
            var q = Enumerable.Range(0, n).Select(i => { double v = (i + r() * .7) / n, gr = (kl ? 2 : 3) + r() * (kl ? 2 : 4.4), ab = (r() - .4) * (kl ? 4 : 8), hub = (kl ? 10 : 20) + r() * (kl ? 12 : 30), dr = Math.Round((r() - .5) * 4) * 45, d = r() * .22; var f = r() < .7 ? rot : c.B; var e = c.I.Svg("rect", g, "x", -gr / 2, "y", -gr / 2, "width", gr, "height", gr, "stroke-width", 1.1); e.Attr("stroke-linejoin", "miter"); e.StrichFarbe(f); e.FuellFarbe(f); e.An = false; return (V: v, G: gr, Ab: ab, Hub: hub, Dr: dr, D: d, F: f, E: e); }).ToArray(); var rand = c.Weg(g, kl ? 1.6 : 2.4, rot);
            return t =>
            {
                double u = c.U, w = c.W, h = c.H, fl = S(t, 0, .1) * (1 - S(t, .3, .5)) * (.6 + .4 * Math.Sin(t * 60)); if (Deck(rand, fl)) rand.D = Stueck(c.Ort, 0, u - .1, .3);
                foreach (var k in q)
                {
                    var p = c.Ort(k.V * u); double x0 = p.X / w, an = S(t, .12 + k.D * .5, .24 + k.D * .5), l = S(t, .62 + x0 * .7 + k.D, 1.3 + x0 * .7 + k.D); if (!Deck(k.E, an * (1 - S(l, .8, 1)))) continue;
                    double y = p.Y - p.Dx * k.Ab + (p.Y > h / 2 ? 1 : -.35) * k.Hub * R.Ein(l), x = p.X + p.Dy * k.Ab + Math.Sin(l * 5 + k.V * 40) * 2, G = 1 - .7 * l; k.E.Lage(x, y, k.Dr * R.Weich(l), G); k.E.FuellFarbe(l > .02 || an < 1 ? dunkel : k.F);
                }
            };
        }
    }
}
