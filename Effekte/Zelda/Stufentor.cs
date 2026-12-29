using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using static System.Math;
using static DynamicIsland.Zelda.R;

namespace DynamicIsland.Zelda
{
    public partial class Totk
    {
        /// <summary>
        /// Schrein zu Breath of the Wild: schwarzer Stein, blaues Licht. Der gestufte Umriss der Insel wiederholt sich als Tor hinter Tor in die Tiefe,
        /// verschlossen wird sie von einem Gitter aus Licht. Eigener Entwurf.
        /// </summary>
        public sealed class Stufentor : Schrein
        {
            public override string Key => "s-wild";
            protected override string Zahlschrift => ZAHL;
            internal override string Stil(string mehr) => mehr.Contains("font-family") ? mehr : ZAHL + mehr;
            protected override double Seitenluft => 0;
            protected override double KopfRechts => BB - 60;
            internal override double KopfX => 88;
            protected override double EndeAb => .15;
            internal override (double X, double Rund) Leiste => (14, 3);

            static readonly Dictionary<string, string> STEIN = F("g:#36B2FF g2:#1D7FC4 g3:#0A2F4E g4:#A9E2FF o:#FF9540 o2:#8A4A1C o3:#A9E2FF w:#F1F9FF t2:#A3BED2 s1:#131E28 s2:#080E14 s3:#020406 kapsel:#040A10 nut:#10212E k1:#12334E k2:#050E17 insel:#2E6B96 insel2:#173A55 blau:#7CCBFF rot:#FF6B4A heiss:#E6F6FF him:#0A2238 him2:#06141F knopf:#36B2FF knopfText:#03192B ra:#4C86AE ra2:#24455E fein:#18303F platte:#060E15 stift:#03192B grat:#3F5A6E halle:#1C78BE uhrhof:#36B2FF schatten:#020406 tafelhell:#1A0E05");
            internal override Dictionary<string, string> Werte()
            {
                var z = new Dictionary<string, string>(STEIN); if (Isl.Dunkel) foreach (var p in F("s1:#04070A s2:#010203 s3:#000000 kapsel:#000000 platte:#000000 k1:#071826 k2:#000000 t2:#8FB4CE halle:#0C3E66 grat:#24455E him:#04101A him2:#000000")) z[p.Key] = p.Value;
                foreach (var (n, w) in new[] { ("hi", Wahl.Hinweis), ("au", Wahl.Auf), ("te", Wahl.Teilchen) }) { z[n + "-g"] = w.A ?? z["g"]; z[n + "-o"] = w.B ?? z["o"]; } return z;
            }
            Color B => Far("g"); Color B2 => Far("g4"); Color O => Far("o");

            // ================= Umriss =================
            static List<Point> Stufig(double w, double h, double dx, double dy, double cut)
            {
                double x = w / 2; return new List<Point> { new Point(0, 0), new Point(x - 3 * dx, 0), new Point(x - 3 * dx, dy), new Point(x - 2 * dx, dy), new Point(x - 2 * dx, 2 * dy), new Point(x - dx, 2 * dy), new Point(x - dx, 3 * dy), new Point(x, 3 * dy), new Point(x, h - cut), new Point(x - cut, h), new Point(0, h) };
            }
            protected override List<Point> Halb(double w, double h, double innen = 0)
            {
                double dy = Min(V("dy"), h / 7), dx = Min(V("dx"), w / 12); var p = Stufig(w - 2 * innen, h - 2 * innen, dx, dy, Misch(3, 6, Klemm(V("gross")))); if (innen > 0) for (int i = 0; i < p.Count; i++) p[i] = new Point(p[i].X, p[i].Y + innen); return p;
            }
            protected override string Formstand => I($"{V("dx"):0.00},{V("dy"):0.00}");
            internal override Weg Flaechenform(double x0, double y0, double x1, double y1, double r, Weg an = null)
            {
                double b = x1 - x0, h = y1 - y0; var g = an ?? new Weg(); if (b < 15 || h < 14) return g.M(x0, y0).L(x1, y0).L(x1, y1).L(x0, y1).Z(); double d = Min(3.4, h / 9), c = Min(3, h / 10);
                return g.M(x0 + 2 * d, y0).L(x1 - 2 * d, y0).L(x1 - 2 * d, y0 + d).L(x1 - d, y0 + d).L(x1 - d, y0 + 2 * d).L(x1, y0 + 2 * d).L(x1, y1 - c).L(x1 - c, y1).L(x0 + c, y1).L(x0, y1 - c).L(x0, y0 + 2 * d).L(x0 + d, y0 + 2 * d).L(x0 + d, y0 + d).L(x0 + 2 * d, y0 + d).Z();
            }
            protected override Kn Rahmen(Kn wo, double x, double y, double r, string leucht) { var k = Fl(wo, Ganz(Stufig(2 * r, 2 * r, r * .17, r * .17, 0)), "platte"); Rand_(k, leucht, 1.4); k.Lage(x, y - r); return Hof(k, 3, leucht); }
            internal override Kn Fassung(Kn wo, double x, double y, double r, string fuell) { var k = Fl(wo, Ganz(Stufig(2 * r, 2 * r, r * .17, r * .17, 0)), fuell); k.Lage(x, y - r); return k; }
            internal override void GriffBau(Kn g) { Rand_(Fl(g, Stift.Raute(0, 0, 6), "s2"), "g", 1.5); Fl(g, Stift.Raute(0, 0, 2.4), "heiss"); }
            internal override double RollX => 7;
            internal override bool MitZelle => false;
            internal override double Akkuplatz(Ct c) => D.HatAkku ? 70 : c.Links;
            internal override void LeerZier(Kn g, double mx, double my) { foreach (double r in new[] { 21.0, 27, 33 }) Li(g, Ganz(Stufig(2 * r, 1.6 * r, r * .17, r * .12, 0)), "g", 1, .34 - r * .007).Lage(mx, my - .8 * r); Rahmen(g, mx, my, 15, "ra"); }
            internal override Weg Zeilengravur(double w, double hz) => new Weg().M(8, .6).L(w - 8, .6);
            protected override void Material() => Isl.G(null).Innen(@"<linearGradient id=""s-kreis"" x1=""0"" y1=""0"" x2=""0"" y2=""1""><stop offset=""0"" stop-color=""var(--s1)""/><stop offset=""1"" stop-color=""var(--s3)""/></linearGradient>
                <linearGradient id=""s-haupt"" x1=""0"" y1=""0"" x2=""0"" y2=""1""><stop offset=""0"" stop-color=""#17598C""/><stop offset=""1"" stop-color=""#0A2A44""/></linearGradient><linearGradient id=""s-knopf"" x1=""0"" y1=""0"" x2=""0"" y2=""1""><stop offset=""0"" stop-color=""var(--s1)""/><stop offset=""1"" stop-color=""var(--s3)""/></linearGradient>
                <linearGradient id=""s-strahl"" x1=""0"" y1=""0"" x2=""0"" y2=""1""><stop offset=""0"" stop-color=""var(--g)"" stop-opacity=""0""/><stop offset=""1"" stop-color=""var(--g)"" stop-opacity="".9""/></linearGradient>");
            internal override void ZurueckKnopf(Bx b)
            {
                var f = Dauer(b, "zurueck", 0, .24, .8); var z = Isl.El("left:50px;top:12px;width:28px;height:28px", b.K); z.Geh = "start"; var d = Ganz(Stufig(27, 26, 2.6, 2.6, 2), 14); var hof = Hofbei(z, q => Hof(Fl(q, d, "g"), 5)); Rand_(Fl(z, d, "platte"), "g", 1.2).StrichDeck = .7; var p = Li(z, Weg.Aus("M16.2,8.2 L10.8,13.6 L16.2,19"), "w", 2);
                z.Rein = () => f.Ziel(1); z.Raus = () => f.Ziel(0); Stueck_(b, .06, Sanft(z, 4)); b.Immer.Add(t => { hof(f.V); p.Lage(F2(-2 * f.V), 0); });
            }

            // ================= Feste Teile =================
            Kn grund, leit, akku, akkuText, akkuGriff, gitter, linie, rand_, strahl;
            protected override IEnumerable<Kn> Gemalt => new[] { grund, leit, akku, gitter, linie, rand_, strahl };
            protected override void BaueRaum()
            {
                strahl = Malen(mitteHinten, null); grund = Malen(mitteGrund, null); leit = Malen(mitteGrund, null); akku = Malen(mitteTor, null); akkuText = Tx(mitteTor, 0, 0, "", 14, "w", ZAHL, 600); akkuGriff = Isl.El("", mitteTor); akkuGriff.Geh = "s:battery"; linie = Malen(mitteTor, null); gitter = Malen(mitteTor, null); rand_ = Malen(mitteVorne, null);
            }
            protected override void Orte(string z, Seite s, double w, double h, bool sofort, double an, double da)
            {
                string a = Insel.Art(z), raum = a == "start" ? "start" : a == "seite" ? RaumVon(s) : a == "wetter" ? "liste" : ""; bool gross = raum != "", eigen = gross && raum != "liste", ak = D.HatAkku, zwei = MehrDaten.Ist(z) && D.Mehr?.Stufe == 2, ende = Endet(D, z, Wahl); double hw = w / 2;
                var (dx, dy) = gross ? (15.0, 11.0) : ende ? (10, 8) : a == "hinweis" || a == "warten" ? (6, 5) : MehrDaten.Ist(z) ? zwei ? (8, 7) : (7, 6) : (5, 4); Setze("dx", dx, an, da, sofort); Setze("dy", dy, an, da, sofort);
                Platz("u", a == "ruhe" ? (ak ? D.Wetter == null ? -50 : -60 : -44, 16.5, 17, 1) : a == "maus" ? (-hw + 40, 20, 22, 1) : raum == "start" ? (0, 57, 47, 1) : eigen ? (hw - 36, 50, 15, 1) : (0, 14, 12, 0), sofort, an, da);
                Platz("w", D.Wetter == null ? (0, 14, 12, 0) : a == "ruhe" ? (ak ? 4 : 42, 16, 18, 1) : a == "maus" ? (ak ? 2 : 70, 20, 21, 1) : raum == "start" ? (hw - 36, 58, 26, 1) : (0, 12, 13, 0), sofort, an, da);
                bool strom = s?.Key == "battery"; Setze("saeule", gross ? 1 : 0, an, 1, sofort); Setze("aa", ak && (eigen || strom || a == "ruhe" || a == "maus") ? 1 : 0, an * .8, 1, sofort); Setze("am", a == "maus" ? 1 : 0, an, 1, sofort); bool klein = a == "ruhe" || a == "maus" && !zwei;
                Setze("ng", ende ? 19 : gross ? 0 : 9, an, 1, sofort); Setze("ns", ende ? 5.4 : klein ? 1.7 : 0, an, 1, sofort); Setze("ny", ende ? 14 : 5, an, 1, sofort); Setze("or", a == "warten" ? 1 : 0, .4, 1, sofort); Setze("hell", raum == "liste" ? .5 : 1, .4, 1, sofort);
                if (ende) Isl.Lauf(3.2, _ => { }); else if (!sofort) Isl.Lauf(.75, _ => { });
            }

            /// <summary>Farbe an der Stelle x: Beim Schrein-Ende läuft Blau von der Mitte nach außen.</summary>
            Color Farbe_(double x, double t) { if (!Ende) return Stift.Misch(B, O, V("or")); double r = 260 * Weich(R.Stueck(t, .3, 1)); return Stift.Misch(O, B, R.Stueck(r - Abs(x), -14, 14)); }

            protected override void Male(double w, double h, double zeit)
            {
                double g = Klemm(V("gross")), t = Da, e = Ende ? t : 9, mx = Round(mausX.V * 50) / 50, q = V("dx") + V("dy") * 100, wo = V("or"); var p = Halb(w, h);
                grund.Zeichner = s => Grund(s, w, h, g, p, mx, Min(t, .95)); grund.Wenn(w, h, g, q, g > .01 ? mx : 0, g > .01 ? Min(t, .95) : 0, V("hell"));
                bool start = Raum == "start"; leit.An = start; if (start) { double lt = t < 1.1 ? Round(t * 60) / 60 : Grob(20); leit.Zeichner = s => Leitung(s, w, lt, t); leit.Wenn(w, lt, Min(t, 1.1), g); }
                Akku_(w); double zu = Schliesst, auf = MitTor && Getauscht ? Ende ? R.Stueck(t, 1, 1.75) : R.Stueck(t, .1, .55) : 0; if (!MitTor) { zu = 0; auf = 1; } else if (Getauscht) zu = 1;
                gitter.An = zu > 0 && auf < 1; if (gitter.An) { gitter.Zeichner = s => Gitter(s, w, h, zu, auf, e); gitter.Wenn(w, h, zu, auf, e, wo); }
                double ns = V("ns"); linie.An = ns > .2; if (linie.An) { double lauf = D.Arbeitet && !Ende ? Grob(24) : 0; linie.Zeichner = s => Linie_(s, w, h, e, t); linie.Wenn(w, h, ns, V("ng"), V("ny"), wo, lauf, Lichter, Ende ? t : 0); }
                double puls = ArtJetzt == "warten" ? .35 + .3 * Sin(Grob(20) * 3) : 0; rand_.Zeichner = s => Rand__(s, w, h, p, e, t, puls); rand_.Wenn(w, h, q, wo, puls, Ende ? t : 0);
                strahl.An = Ende && t > .9 && t < 3.1; if (strahl.An) { strahl.Zeichner = s => { for (int i = 0; i < 4; i++) { double v = R.Stueck(t, 1 + i * .1, 1.3 + i * .1) * (1 - R.Stueck(t, 1.7 + i * .16, 2.4 + i * .16)), b = w / 2 + 6 + i * 17, y = h + 9 + i * 9; s.Leucht(Stift.Zug(false, (-b, y + 9), (-b, y), (b, y), (b, y + 9)), B, 2.4 - i * .3, v * (1 - i * .16), 12); } }; strahl.Wenn(w, h, t); }
            }

            void Grund(Stift s, double w, double h, double g, List<Point> p, double mx, double t)
            {
                var ganz = new Rect(-w / 2, 0, w, h); s.Re(-w / 2, 0, w, h, Stift.Verlauf(0, 0, 0, h, (0, Stift.Misch(Far("s1"), Colors.Black, .25)), (.5, Stift.Misch(Far("s2"), Colors.Black, .3)), (1, Far("s3")))); s.Korn(ganz, false, .3, .3);
                if (g > .01) s.Mit(Weich(g) * V("hell"), () => Halle(s, w, h, mx, t));
                foreach (int u in new[] { 1, -1 }) for (int i = 0; i < 3; i++) { double x0 = p[7 - 2 * i].X, y0 = p[7 - 2 * i].Y, x1 = p[6 - 2 * i].X, hh = Misch(9, 30, g); var c = Stift.Misch(B, B2, .4); s.Re(Min(u * x0, u * x1), y0, Abs(x0 - x1), hh, Stift.Verlauf(0, y0, 0, y0 + hh, (0, Stift.Klar(c, .22)), (1, Stift.Klar(c, 0)))); }
            }
            void Halle(Stift s, double w, double h, double mx, double t)
            {
                double vx = -mx * 9; const double vy = 64; double T_(double k) => 1 / (1 + .46 * k); var hell = Far("halle"); var schwarz = C("#010305"); Color D_(double a) => Stift.Misch(schwarz, hell, a);
                s.Re(-w / 2, 0, w, h, Stift.Schein(vx, vy + 16, 250, 230, (0, D_(1)), (.16, D_(.55)), (.42, D_(.26)), (.8, D_(.07)), (1, schwarz)));
                double by(double k) => vy + (h + 6 - vy) * T_(k); double u4 = by(4), k4 = (w / 2 + 4) * T_(4); var boden = Stift.Zug(true, (vx - k4, u4), (vx + k4, u4), (w / 2 + 14, h + 6), (-w / 2 - 14, h + 6));
                s.In(boden, () =>
                {
                    s.Re(-w / 2, u4, w, h, Stift.Verlauf(0, u4, 0, h, (0, D_(.42)), (1, D_(.03)))); s.Re(-w / 2, u4 - 10, w, h, Stift.Schein(vx, u4, 130, 143, (0, Stift.Klar(B, .55)), (1, Stift.Klar(B, 0))));
                    s.Li(Stift.Strecken(Enumerable.Range(-6, 13).Select(i => (vx + i * 12, u4, vx + i * 66, h + 40))), B2, .7, .13);
                });
                Geometry Tor(double f, double k, bool offen) { double sk = T_(k); var l = Stufig(w + 4 - 2 * f, h + 30 - f, 15, 11, 0).Select(q => new Point(q.X, vy + (q.Y + f - vy) * sk)).ToList(); if (offen) l = l.Take(9).ToList(); var alle = new List<Point>(); for (int i = l.Count - 1; i > 0; i--) alle.Add(new Point(vx * (1 - sk) - l[i].X * sk, l[i].Y)); foreach (var q in l) alle.Add(new Point(vx * (1 - sk) + q.X * sk, q.Y)); return Stift.Zug(alle, !offen); }
                for (int k = 4; k >= 1; k--)
                {
                    double sk = T_(k), da = Aus(R.Stueck(t, .02 + .06 * k, .4 + .07 * k)); var innen = Tor(15, k, false); var ring = new CombinedGeometry(GeometryCombineMode.Exclude, Tor(-6, k, false), innen); ring.Freeze();
                    s.Li(innen, Colors.Black, 9, .22); s.Li(innen, Colors.Black, 4, .3); s.Fl(ring, Stift.Verlauf(0, 0, 0, h, (0, Stift.Misch(C("#04080C"), D_(.42), k / 7.0)), (1, Stift.Misch(C("#010304"), D_(.27), k / 7.0)))); s.Leucht(Tor(15, k, true), B, 1.5 * sk + .2, da * Misch(.62, .28, k / 5.0), 7); s.Li(Tor(11, k, true), B, .6, da * .22);
                }
                s.Korn(new Rect(-w / 2, 0, w, h), false, .16, .42);
            }
            /// <summary>Lichtgitter: fällt zu und löst sich von unten nach oben auf.</summary>
            void Gitter(Stift s, double w, double h, double zu, double auf, double t)
            {
                int n = (int)Round(w / 13); var z = Zufall(9);
                for (int i = 0; i <= n; i++)
                {
                    double x = (i / (double)n - .5) * w, d = Abs(i / (double)n - .5) * 2, voll_ = h * Weich(R.Stueck(zu, d * .3, .7 + d * .3)), unten = voll_ - voll_ * Weich(R.Stueck(auf, d * .38, .62 + d * .38)), q = z(); var f = Farbe_(x, t); bool dick = i % 4 == 0;
                    if (unten > .5) s.Leucht(Stift.Strich(x, 0, x, unten), f, dick ? 1.7 : .9, dick ? .95 : .62, dick ? 6 : 4);
                    if (auf > 0 && unten > 1) for (int j = 0; j < 3; j++) { double v = (q * 7 + j * .37 + auf * 2.2) % 1, g = 2.6 * (1 - v * .5); s.Re(x + (q - .5) * 9 * v - g / 2, unten - 16 * v - g / 2, g, g, f, (1 - v) * .9); }
                }
                for (int j = 1; j * 13 < h; j++) { double y = j * 13, v = R.Stueck(zu, y / h * .7, y / h * .7 + .3) * (1 - R.Stueck(auf, .62 * (1 - y / h), .62 * (1 - y / h) + .2)); if (v > 0) foreach (int u in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { double x0 = u * w / 8 * i; s.Leucht(Stift.Strich(x0, y, u * w / 8 * (i + v), y), Farbe_(x0, t), j % 3 != 0 ? .7 : 1.3, .5, j % 3 != 0 ? 0 : 4); } }
            }
            void Leitung(Stift s, double w, double zt, double t)
            {
                double hw = w / 2; foreach (int u in new[] { 1, -1 })
                {
                    var p = new[] { new Point(hw - 57, 112), new Point(hw - 74, 112), new Point(hw - 82, 120), new Point(hw - 82, 152) }; double L = Laenge(p); s.Li(Teilstueck(p, 0, L, u), B, .9, .55 * R.Stueck(t, .5, .9)); double k = (zt * .28 + (u > 0 ? .5 : 0)) % 1 * (L + 14); s.Leucht(Teilstueck(p, k - 14, k, u), B2, 1.6, R.Stueck(t, .8, 1), 6);
                    double x = u * (hw - 82), a = .7 * R.Stueck(t, .6, .9); s.Leucht(Stift.Zug(true, (x - 4, 151), (x + 4, 151), (x + 4, 159), (x - 4, 159)), B, .9, a, 4); s.Re(x - 1.6, 153.4, 3.2, 3.2, B2, a * 1.4);
                }
            }
            /// <summary>Akku: fünf Zellen, liegend in der kleinen Insel, als Säule in der großen.</summary>
            void Akku_(double w)
            {
                double s_ = Klemm(V("saeule")), a = Klemm(V("aa")), m = V("am"), v = Klemm(voll.V / 5), l = Isl.Ruhig ? 0 : Klemm(ladung.V); akku.An = a > .01; akkuText.An = akkuGriff.An = false; if (a <= .01) return; double hw = w / 2, X0 = Misch(D.Wetter == null ? 34 : 48, hw - 58, m), Y0 = Misch(16.5, 20, m), sx = -(hw - 36); var f = v < .2 ? O : B; double atem = l > .02 ? Round((.5 + .5 * Cos(Isl.T * 3.4)) * 10) / 10 * l : 0;
                akku.Zeichner = s => s.Mit(a, () =>
                {
                    if (s_ > .02) s.Mit(s_, () => { s.Re(sx - 12, 46, 24, 122, C("#02070B")); s.Li(Stift.Zug(true, (sx - 12, 46), (sx + 12, 46), (sx + 12, 168), (sx - 12, 168)), B, .8, .55); s.Leucht(Stift.Strecken(new[] { (sx - 17, 46.0, sx + 17, 46.0), (sx - 17, 168, sx + 17, 168) }), B, 1.6, .9, 6); });
                    for (int i = 0; i < 5; i++)
                    {
                        double X = Misch(X0 + i * 7.4, sx - 9, s_), Y = Misch(Y0 - 5.5, 143.5 - i * 23.5, s_), br = Misch(5.6, 18, s_), ho = Misch(11, 21, s_), q = Klemm(v * 5 - i); s.Re(X, Y, br, ho, Far("nut")); if (q <= .02) continue; double an = i == Min(4, (int)(v * 5)) ? 1 - .55 * atem : 1; var r = s_ > .5 ? new Rect(X, Y + ho * (1 - q), br, ho * q) : new Rect(X, Y, br * q, ho); s.Glut(new RectangleGeometry(r), f, f, 5, an); s.Re(r.X, r.Y, r.Width, 1.5, Colors.White, .35 * an);
                    }
                });
                akku.Wenn(w, s_, a, m, v, atem); bool saeule = s_ > .6, maus = m > .3 && s_ < .3; akkuText.An = saeule || maus; if (akkuText.An) { akkuText.Text = D.Akku + " %"; akkuText.Deck = a * (saeule ? s_ : m); akkuText.Lage(saeule ? F2(sx) : F2(X0 - 20), saeule ? 187 : F2(Y0 + 4.6)); }
                akkuGriff.An = true; akkuGriff.Links = saeule ? sx - 18 : X0 - 4; akkuGriff.Oben = saeule ? 42 : Y0 - 9; akkuGriff.B = saeule ? 36 : 44; akkuGriff.H = saeule ? 150 : 18;
            }
            /// <summary>Grundlinie mit den heutigen Lichtern: in der kleinen Insel winzig, beim Schrein-Ende groß.</summary>
            void Linie_(Stift s, double w, double h, double e, double t)
            {
                double y = h - V("ny"), gap = V("ng"), gr = V("ns"), mitte = gap * 2 + 8 + gr, lang = w / 2 - 12; int an = Lichter, neu = NeuesLicht;
                foreach (int u in new[] { 1, -1 })
                {
                    if (lang <= mitte) continue; s.Leucht(Stift.Strich(u * mitte, y, u * lang, y), Farbe_(u * mitte, e), 1, Ende ? .9 : .55, 4);
                    if (Ende) { double v = R.Stueck(t, LANDET, LANDET + .4); if (v > 0 && v < 1) s.Leucht(Stift.Strich(u * Misch(mitte, lang, Klemm(v * 1.3 - .3)), y, u * Misch(mitte, lang, v), y), Colors.White, 2.4, 1, 10); }
                    else if (D.Arbeitet && u < 0 && !Isl.Ruhig) { double v = Isl.T * .7 % 1; s.Leucht(Stift.Strich(-Misch(lang, mitte, Klemm(v - .22)), y, -Misch(lang, mitte, v), y), O, 1.6, Sin(PI * v), 6); }
                }
                for (int i = 0; i < 5; i++)
                {
                    double x = (i - 2) * gap; bool da = i < an, frisch = i == neu; double blitz = frisch ? 1 - R.Stueck(t, LANDET, LANDET + .6) : 0; if (blitz > 0 && t > LANDET) s.Leucht(new EllipseGeometry(new Point(x, y), 5 + 20 * (1 - blitz), 5 + 20 * (1 - blitz)), B2, 1.6, blitz, 8);
                    var r = Stift.Raute(x, y, gr); if (da) s.Glut(r, frisch ? Colors.White : B, B, gr > 3 ? 7 : 4); else s.Fl(r, C("#06141F")); s.Li(r, B, .8);
                }
                if (Ende) { double f = R.Stueck(t, 1.35, LANDET), v = Weich(f); if (f > 0 && f < 1) s.Kugel(Misch(0, (neu - 2) * gap, v) + 40 * Sin(PI * v), Misch(8, y, v * v) - 10 * Sin(PI * v), 4.6, Colors.White, B, 18); }
            }
            void Rand__(Stift s, double w, double h, List<Point> p, double e, double t, double puls)
            {
                s.Li(Ganz(p), Far("grat"), .9, .9);
                foreach (int u in new[] { 1, -1 })
                {
                    for (int i = 0; i < 3; i++) { var a = p[7 - 2 * i]; double xb = p[6 - 2 * i].X, v = Ende ? R.Stueck(t, .3 + (2 - i) * .18, .5 + (2 - i) * .18) : 0, b = Sin(PI * v); s.Leucht(Stift.Strich(u * a.X, a.Y, u * xb, a.Y), Farbe_(u * (a.X + xb) / 2, e), 1.6 + 1.2 * b, .95, 7 + 8 * b); }
                    s.Leucht(Stift.Strich(0, .5, u * p[1].X, .5), Farbe_(u * p[1].X / 2, e), 1.3, .85, 6);
                }
                if (puls > 0) s.Leucht(Ganz(p), O, 1.4, puls, 9); if (Ende) Umlauf(s, p, t - 1, B2, 1, .5);
            }

            // ================= Bauteile =================
            /// <summary>Eine Stufe aus Trittfläche und Stirn.</summary>
            void Stufe(Stift s, double y, double hw, double hh, Color f, bool an, double v)
            {
                if (v <= .01) return; s.Mit(v, () => s.Um(0, 12 * (1 - v), () => { var h = Far("halle"); s.Fl(Stift.Zug(true, (-hw * .95, y - 6), (hw * .95, y - 6), (hw, y), (-hw, y)), Stift.Verlauf(0, y - 6, 0, y, (0, Stift.Misch(Colors.Black, h, .3)), (1, Stift.Misch(Colors.Black, h, .58)))); s.Re(-hw, y, 2 * hw, hh, Stift.Verlauf(0, y, 0, y + hh, (0, C("#0A1722")), (1, C("#03080D")))); s.Leucht(Stift.Strich(-hw, y, hw, y), f, an ? 2 : 1.2, an ? 1 : .75, an ? 9 : 5); }));
            }
            /// <summary>Käfig aus Licht um die Uhr: vorne und hinten ein Rahmen, dazwischen Kanten.</summary>
            void Kaefig(Stift s, double t, double mx, double b = 82)
            {
                double vx = -mx * 9; const double o = 16, u = 101, q = .86; s.Re(-b, o, 2 * b, u - o, Stift.Verlauf(0, o, 0, u, (0, Stift.Klar(C("#041A2E"), .35)), (1, Stift.Klar(Far("halle"), .36)))); double X(double x) => vx + (x - vx) * q; double Y(double y) => 64 + (y - 64) * q; double a = R.Stueck(t, .4, .7);
                for (int i = -6; i <= 6; i++) { double v = Aus(R.Stueck(t, .1 + Abs(i) * .03, .5 + Abs(i) * .03)), x = i / 6.0 * b; bool r = Abs(i) == 6; s.Leucht(Stift.Strich(x, u, x, u - (u - o) * v), r ? B2 : B, r ? 2 : .7, r ? 1 : .2, r ? 9 : 0); }
                s.Leucht(Stift.Strecken(new[] { (-b, o, X(-b), Y(o)), (b, o, X(b), Y(o)), (-b, u, X(-b), Y(u)), (b, u, X(b), Y(u)) }), B, .8, .4 * a, 3); s.Leucht(Stift.Zug(true, (X(-b), Y(o)), (X(b), Y(o)), (X(b), Y(u)), (X(-b), Y(u))), B, .8, .35 * a, 3); s.Leucht(Stift.Strich(-b, o, b, o), B2, 1.5, R.Stueck(t, .45, .65), 8);
            }
            /// <summary>Sockel als Knopf: Das Zeichen schwebt im Licht darüber, der Name steht im Stein.</summary>
            internal override Ei Eiland(Ct c, Kn wo, Feld f, double x, double y, string key, double breit, int seed, double warte, bool kachel, List<Action<double>> immer = null)
            {
                bool an = f.An || f.Haupt; Kn strahl_ = null, zei = null; Action<double> hof = null; double b = Min(66, Max(50, breit + 2));
                return Kachel(c, wo, f, x, y, key, breit, warte, 14, an ? "g4" : "w", k =>
                {
                    strahl_ = Fl(k, Stift.Zug(true, (28 - b * .2, 0), (28 + b * .2, 0), (28 + b * .31, 28), (28 - b * .31, 28)), "url(#s-strahl)"); var g = new Weg().M(28 - b * .36, 28).L(28 + b * .36, 28).L(28 + b * .36, 31.5).L(28 + b * .43, 31.5).L(28 + b * .43, 35).L(28 + b * .5, 35).L(28 + b * .5, 64).L(28 - b * .5, 64).L(28 - b * .5, 35).L(28 - b * .43, 35).L(28 - b * .43, 31.5).L(28 - b * .36, 31.5).Z();
                    Fl(k, g, "url(#s-kreis)"); Li(k, new Weg().M(28 - b * .5, 60).L(28 - b * .5, 35).L(28 - b * .43, 35).M(28 + b * .5, 60).L(28 + b * .5, 35).L(28 + b * .43, 35), "g", .8, .5, false); var kante = new Weg().M(28 - b * .36, 28).L(28 + b * .36, 28).Geo(); Hof(Li(k, kante, an ? "g4" : "g", 1.5, 1, false), an ? 4 : 2.6); hof = Hofbei(k, q => Hof(Li(q, kante, "g4", 2.2, 1, false), 5)); zei = Kachelzeichen(k, f, 28, 14, 17, "w", kachel);
                }, v => { strahl_.Deck = F2(.3 + .45 * v + (an ? .18 : 0)); hof(v); zei.Lage(0, F2(-2 * v)); }, immer);
            }
            internal override void KreisPlatte(Kn el, bool warnt) => Rand_(Fl(el, Ganz(Stufig(35.4, 35.4, 4, 3.4, 3), 18), "url(#s-kreis)"), warnt ? "rot" : "grat", 1);
            static readonly (Geometry, double) RING = Ring_(); static (Geometry, double) Ring_() { var p = Stufig(33.4, 33.4, 4, 3.4, 3).Select(q => new Point(q.X, q.Y - 16.7)).ToList(); return (Ganz(p), 2 * Laenge(p)); }
            internal override (Geometry Form, double Lang) KreisRing => RING;
            internal override double KapselRund => 3;
            protected override Geometry Kreisform(double d) => Ganz(Stufig(35.4 + d, 35.4 + d, 4 + d * .1, 3.4 + d * .1, 3).Select(q => new Point(q.X, q.Y - 17.7 - d / 2)).ToList());
            public override void Nebenform(Kn k, double w, double h, double r)
            {
                var d = Ganz(Stufig(w, h, 7, 6, 4), w / 2); var sch = Fl(k, d, "#000"); sch.Schein(Isl.Pinsel("rgba(0,0,0,.34)"), 7, 0, 4); var m = Isl.G(k); m.Lage(w / 2, 0); m.Schnitt = Ganz(Stufig(w, h, 7, 6, 4));
                var z = Malen(m, s => { s.Re(-w / 2, 0, w, h, Stift.Verlauf(0, 0, 0, h, (0, Far("s1")), (1, Far("s3")))); s.Re(-w / 2, 0, w, h, Stift.Schein(0, h * .8, w * .8, h * .7, (0, Stift.Klar(Far("halle"), .5)), (1, Stift.Klar(Far("halle"), 0)))); for (int i = 3; i > 0; i--) s.Leucht(Ganz(Stufig(w * (1 - i * .2), h, 5, 4, 0).Select(q => new Point(q.X, q.Y + i * 11)).ToList()), B, .9, .5 - i * .1, 3); s.Korn(new Rect(-w / 2, 0, w, h), false, .25, .3); Stufe(s, h - 9, w * .42, 9, B, false, 1); }); z.Wenn(1);
                Rand_(Fl(k, d, null), "grat", 1); foreach (int u in new[] { 1, -1 }) Hof(Li(k, new Weg().M(w / 2 + u * (w / 2 - 21), .6).L(w / 2, .6), "g", 1.3, 1, false), 2.6);
            }

            // ================= Räume =================
            private protected override void Start_(Bx b)
            {
                double hw = BB / 2, y0 = 107, ab = 26, tief = DY * .35; var g = Isl.G(b.K); g.Lage(hw, 0); double[] breit = { 122, 147, 172 }; var raum = Malen(g, null); b.Immer.Add(t => { double mx = Round(mausX.V * 50) / 50, z = Min(t, 1.05); raum.Zeichner = s => { for (int i = 0; i < 3; i++) Stufe(s, y0 + i * (ab + tief / 3), breit[i], 19, i == 0 ? O : B, i == 0, Aus(R.Stueck(z, .5 - i * .1, .85 - i * .1))); Kaefig(s, z, mx); }; raum.Wenn(z, mx); });
                var (dat, gruss) = Datumzeile(12.5, 156); var e = Wort(b.K, hw - 79, 79, dat, 12.5, gruss ? "o" : "t2", "text-align:center;", 158, 1.2); Stueck_(b, .3, Sanft(e, 4)); int j = 0;
                foreach (var q in Zeilen_())
                {
                    double w = 2 * breit[j], y = y0 + j * (ab + tief / 3); var z = Isl.El(I($"left:{F2(hw - w / 2)}px;top:{F2(y)}px;width:{w}px;height:20px"), b.K); z.Klick = q.Tipp; if (q.Tipp == null) z.Geh = q.Geh; if (z.Klick != null || z.Geh != null) { var f = Dauer(b, "zeile" + j, 0, .24, .9); z.Rein = () => f.Ziel(1); z.Raus = () => f.Ziel(0); var hell = Re(z, 0, 0, w, 19, 0, "g"); b.Immer.Add(_ => hell.Deck = F2(.16 * f.V)); } Zeilentext(z, q, w, 19.5, j == 0 && q.Termin); Stueck_(b, .42 - j * .06, Sanft(z, 6)); j++;
                }
                if (D.Wetter != null)
                {
                    double x = BB - 36; void T(double y, string s, double px, string f, string fett, double warte) { var k = Wort(b.K, x - 35, y, s, px, f, fett + "text-align:center;", 70, 1.2); k.Geh = "wetter"; Stueck_(b, warte, Sanft(k, 4)); }
                    T(75, D.Wetter.Grad + "°", 21, "w", FETT, .3); var (was, wann) = Regen(); var tr = Isl.G(b.K); Tropfenbild(tr, x, 112, 15); Stueck_(b, .34, p => tr.Deck = p); T(121, was, 11.5, "w", "", .36); T(135, wann, 11.5, "t2", "", .38); T(163, D.Wetter.Min + " – " + D.Wetter.Max + "°", 12.5, "t2", "", .4);
                }
                Kachelreihe(b, Isl.SeiteH - 49, 62, v => 0);
            }
            private protected override void Player_(Bx b, Seite s)
            {
                var pt = s.Bloecke.OfType<PlayerTeil>().First(); var m = pt.M; double hw = BB / 2; bool bild = m.Bild != null, text = !Leer(pt.Zeile); double x0 = bild ? hw - 150 : hw - 170, br = bild ? 304 : 340, x1 = bild ? x0 + 56 : x0; if (bild) { var r = Isl.G(b.K); Rahmen(r, x0 + 22, 41, 22, "g"); var bi = Re(r, x0 + 4, 23, 36, 36, 0, null); bi.Bild = m.Bild; Stueck_(b, .1, Sanft(r, 6)); }
                string mitte = bild ? "" : "text-align:center;"; Hof(Text(b, x1, 22, m.Titel, 21, "w", FETT + mitte, .1, 5, br), 4); Text(b, x1, 49, m.Wer, 13.5, "t2", mitte, .16, 4, br); if (text) Text(b, hw - 175, 73, pt.Zeile, 13.5, "g4", FETT + "text-align:center;", .2, 4, 350);
                var g = Isl.G(b.K); g.Lage(hw, 0); double yb = 162 + DY * .4, breit = 176; var lied = Suchlauf(b, m, hw - breit + 8, yb + 9, 2 * breit - 16); var kl = Malen(g, null); var balken = Malen(g, null); double max = text ? 58 : 76;
                b.Immer.Add(t =>
                {
                    double z = Min(t, 1), zt = takt.V > .01 ? Grob(24) : 0; balken.Zeichner = q => { for (int i = 0; i < 21; i++) { double d = Abs(i - 10), v = Aus(R.Stueck(z, .1 + d * .03, .5 + d * .03)), k = .28 + (.22 + .5 * Pow(Abs(Sin(zt * 3.1 - d * .42)), 1.6) * (.7 + .3 * Sin(i * 2.3 + zt * 1.7))) * Klemm(takt.V), hh = Max(4, (max + 8 - d * 5.2) * v * k), x = (i - 10) * 15.4; q.Re(x - 5.6, yb - hh, 11.2, hh, Stift.Verlauf(0, yb - hh, 0, yb, (0, B2), (.14, B), (1, Stift.Klar(Far("g2"), .35)))); q.Re(x - 5.6, yb + 2, 11.2, Min(7, hh * .3), B, .14); } }; balken.Wenn(z, zt, takt.V);
                    double pos = Klemm(lied.V) * Aus(R.Stueck(z, .2, .8)), xl = -breit + 8, l = (2 * breit - 16) * pos; kl.Zeichner = q => { Stufe(q, yb + 9, breit, 9, Far("ra2"), false, R.Stueck(z, .1, .4)); q.Leucht(Stift.Strich(xl, yb + 9, xl + Max(.1, l), yb + 9), B2, 3, 1, 8); q.Glut(Stift.Raute(xl + l, yb + 9, 4), Colors.White, B, 8); }; kl.Wenn(z, pos * 200);
                });
                Text(b, hw - breit - 44, yb + 2, m.Zeit, 12, "t2", "text-align:right;", .3, 3, 40); Text(b, hw + breit + 4, yb + 2, m.Laenge, 12, "t2", "", .3, 3, 40); Knopfreihe(b, Musikknoepfe(s, pt), Isl.SeiteH - 49, 66);
            }
            private protected override void Timer_(Bx b, Seite s)
            {
                double hw = BB / 2; var g = Isl.G(b.K); g.Lage(hw, 0); var raum = Malen(g, null); var kugel = Isl.G(g); var u = Wort(b.K, hw - 130, 28, s.Haupt.Text, 47, "w", FETT + "text-align:center;", 260, 1.2); Hof(u, 5); Stueck_(b, .1, Sanft(u, 5)); Text(b, hw - 130, 81, Endzeit(s), 12.5, "t2", "text-align:center;", .2, 4, 260); Text(b, KopfX, 15.5, s.Titel, 15, "w", FETT, .06, 5, 90);
                Hof(Kr(kugel, 0, 0, 5.2, "w"), 9); const int n = 8; double stand = Klemm(s.Haupt.Wert ?? 0), je = 9.3 + DY * .03;
                b.Immer.Add(t =>
                {
                    double z = Min(t, 1.45), st = stand * n * Aus(R.Stueck(z, .3, 1.4)); int hoch = (int)Floor(st); raum.Zeichner = q => { Kaefig(q, z, 0, 96); for (int i = 0; i < n; i++) { int k = n - 1 - i; Stufe(q, 110 + i * je, 92 + i * 10.5, je, k < st ? B : Far("ra2"), k == hoch, Aus(R.Stueck(z, .04 * i, .3 + .04 * i))); } }; raum.Wenn(z);
                    int kk = Min(n - 1, hoch); kugel.Lage(0, F2(110 + (n - 1 - kk) * je - 9 + Sin(Grob(24) * 2.4))); kugel.Deck = R.Stueck(z, .3, .5);
                });
                Knopfreihe(b, Timerknoepfe(s), Isl.SeiteH - 49, 74);
            }
        }
    }
}
