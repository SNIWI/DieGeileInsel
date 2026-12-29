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
        /// Schrein zu Tears of the Kingdom: grauer Stein, grünes Licht. Die Insel besteht aus zwei Steinhälften mit eingemeißelten Rillen,
        /// die sich in der Mitte treffen und wieder öffnen. Eigener Entwurf.
        /// </summary>
        public sealed class Bogentor : Schrein
        {
            public override string Key => "s-himmel";
            protected override string Zahlschrift => TEXT;
            internal override string Stil(string mehr) => mehr.Contains(ZAHL) ? TEXT + mehr.Replace(ZAHL, "") : mehr.Contains("font-family") ? mehr : TEXT + mehr;
            protected override double Seitenluft => 14;
            protected override double KopfRechts => BB - 52;
            internal override double KopfX => 88;
            protected override double EndeAb => .95;
            internal override double SeitenLinks => 40;
            internal override (double X, double Rund) Leiste => (36, 16);

            static readonly Dictionary<string, string> STEIN = F("g:#4DF3A0 g2:#1FA868 g3:#0E4A30 g4:#C9FFE2 o:#C9FFE2 o2:#5E8A74 o3:#C9FFE2 w:#FFFFFF t2:#C4D0C9 s1:#5E6662 s2:#3B423E s3:#1E2321 kapsel:#141B18 nut:#0A100D k1:#3A4240 k2:#171B1A insel:#7F8A84 insel2:#525B56 blau:#8FD8FF rot:#FF7A5A heiss:#EFFFF7 him:#26302B him2:#1A211E knopf:#4DF3A0 knopfText:#06281A ra:#98A29C ra2:#5A635E fein:#39413D platte:#1A211E stift:#06281A uhrhof:#0B3F2A schatten:#171B1A tafelhell:#2C3A33 sa:#A3ABA6 sb:#6B736F sc:#C2CAC4 sd:#3B413E h1:#3A4240 h2:#171B1A ta:#6A736E tb:#3B423E grat:#C9D1CB");
            internal override Dictionary<string, string> Werte()
            {
                var z = new Dictionary<string, string>(STEIN); if (Isl.Dunkel) foreach (var p in F("sa:#4B514E sb:#2C312F sc:#5F6763 sd:#171A19 h1:#141817 h2:#070908 ta:#39403D tb:#1B1F1D grat:#59615D s1:#2C312F s2:#171B19 s3:#0A0C0B kapsel:#080B0A platte:#0B0F0D schatten:#070908 ra:#66706A ra2:#39413D fein:#262C29")) z[p.Key] = p.Value;
                foreach (var (n, w) in new[] { ("hi", Wahl.Hinweis), ("au", Wahl.Auf), ("te", Wahl.Teilchen) }) { z[n + "-g"] = w.A ?? z["g"]; z[n + "-o"] = w.B ?? z["o"]; } return z;
            }
            Color G => Far("g"); Color G2 => Far("g4");

            // ================= Umriss und Form =================
            static List<Point> Rundlich(double w, double h, double r)
            {
                double x = w / 2; r = Min(r, Min(h / 2, x)); var p = new List<Point> { new Point(0, 0) }; for (int i = 0; i <= 10; i++) { double a = -PI / 2 + i / 10.0 * PI / 2; p.Add(new Point(x - r + Cos(a) * r, r + Sin(a) * r)); } for (int i = 0; i <= 10; i++) { double a = i / 10.0 * PI / 2; p.Add(new Point(x - r + Cos(a) * r, h - r + Sin(a) * r)); } p.Add(new Point(0, h)); return p;
            }
            protected override List<Point> Halb(double w, double h, double innen = 0) { var p = Rundlich(w - 2 * innen, h - 2 * innen, Max(1, V("r") - innen)); if (innen > 0) for (int i = 0; i < p.Count; i++) p[i] = new Point(p[i].X, p[i].Y + innen); return p; }
            protected override string Formstand => I($"{V("r"):0.0}");
            static Weg Tafelform(double x0, double y0, double x1, double y1, double e, Weg an = null)
            {
                double H = (y1 - y0) / 2, y = y0 + H; return (an ?? new Weg()).M(x0 + e, y0).L(x1 - e, y0).Q(x1 - e * .35, y - H * .7, x1, y).Q(x1 - e * .35, y + H * .7, x1 - e, y1).L(x0 + e, y1).Q(x0 + e * .35, y + H * .7, x0, y).Q(x0 + e * .35, y - H * .7, x0 + e, y0).Z();
            }
            internal override Weg Flaechenform(double x0, double y0, double x1, double y1, double r, Weg an = null) { double b = x1 - x0, h = y1 - y0; return b < 15 || h > 58 ? Rechteck(x0, y0, x1, y1, Min(r, Min(b, h) / 2), an) : Tafelform(x0, y0, x1, y1, Min(h * .55, 13), an); }
            protected override Kn Rahmen(Kn wo, double x, double y, double r, string leucht) { Kr(wo, x, y, r + 1, "url(#b-stein)"); Kr(wo, x, y, r - 1.4, "nut"); var ring = Li(wo, Rundherum(r - .6), leucht, 1.6); ring.Lage(x, y); double u = 2 * PI * (r - .6); ring.Muster(u * .24, u * .0933); return Hof(ring, 2.6, leucht); }
            internal override Kn Fassung(Kn wo, double x, double y, double r, string fuell) => Kr(wo, x, y, r, fuell);
            internal override void GriffBau(Kn g) { Kr(g, 0, 0, 8.5, "url(#b-stein)"); Kr(g, 0, 0, 5.4, "nut", "g", 1.4); Kr(g, 0, 0, 1.8, "heiss"); }
            internal override double RollX => 28;
            internal override double Akkuplatz(Ct c)
            {
                if (!MitZelle) return c.Links; double h = Min(c.Unten - OBEN, 172 + DX * .2), b = h * BUENDEL_B / BUENDEL_H; Buendel(c.X, 44, OBEN - 4 + (c.Unten - OBEN - h) / 2, h, .12); return Round(44 + b + 6);
            }
            internal override Weg Zeilengravur(double w, double hz) => new Weg().M(16, 2.6).L(w - 16, 2.6);
            protected override void Material() => Isl.G(null).Innen(@"<radialGradient id=""b-stein"" cx="".35"" cy="".28"" r="".85""><stop offset=""0"" stop-color=""var(--sc)""/><stop offset="".45"" stop-color=""var(--sa)""/><stop offset=""1"" stop-color=""var(--sb)""/></radialGradient>
                <linearGradient id=""s-haupt"" x1=""0"" y1=""0"" x2=""0"" y2=""1""><stop offset=""0"" stop-color=""#1C7D50""/><stop offset=""1"" stop-color=""#0E4A30""/></linearGradient><linearGradient id=""s-knopf"" x1=""0"" y1=""0"" x2=""0"" y2=""1""><stop offset=""0"" stop-color=""var(--ta)""/><stop offset=""1"" stop-color=""var(--tb)""/></linearGradient>
                <linearGradient id=""b-tafel"" x1=""0"" y1=""0"" x2=""0"" y2=""1""><stop offset=""0"" stop-color=""var(--ta)""/><stop offset=""1"" stop-color=""var(--tb)""/></linearGradient>");
            internal override void ZurueckKnopf(Bx b)
            {
                var f = Dauer(b, "zurueck", 0, .24, .8); var z = Isl.El("left:50px;top:11px;width:30px;height:30px", b.K); z.Geh = "start"; var hof = Hofbei(z, q => Hof(Kr(q, 15, 15, 14, "g"), 5)); Kr(z, 15, 15, 14.4, "url(#b-stein)"); Kr(z, 15, 15, 11.2, "nut", "g", 1.1).StrichDeck = .7; var p = Li(z, Weg.Aus("M17,10.2 L12,15 L17,19.8"), "w", 2);
                z.Rein = () => f.Ziel(1); z.Raus = () => f.Ziel(0); Stueck_(b, .06, Sanft(z, 4)); b.Immer.Add(t => { hof(f.V); p.Lage(F2(-1.6 * f.V), 0); });
            }
            /// <summary>Halbe Öffnung in der Höhe y: oben und unten schmal, in der Mitte weit.</summary>
            static double Oeffnung(double y, double h, double e, double m) { double q = Klemm(2 * y / h - 1, -1, 1); return e + (m - e) * Pow(1 - q * q, .72); }

            // ================= Feste Teile =================
            Kn grund, stein, rillen, nischen, akku, akkuText, akkuGriff, schwelle, rand_, strahl, blitz;
            protected override IEnumerable<Kn> Gemalt => new[] { grund, stein, rillen, nischen, akku, schwelle, rand_, strahl, blitz };
            protected override void BaueRaum()
            {
                strahl = Malen(mitteHinten, null); grund = Malen(mitteGrund, null); blitz = Malen(mitteGrund, null); stein = Malen(mitteTor, null); rillen = Malen(mitteTor, null); nischen = Malen(mitteTor, null); akku = Malen(mitteTor, null); akkuText = Tx(mitteTor, 0, 0, "", 13.5, "w", TEXT, 700); akkuGriff = Isl.El("", mitteTor); akkuGriff.Geh = "s:battery"; schwelle = Malen(mitteTor, null); rand_ = Malen(mitteVorne, null);
            }
            protected override void Orte(string z, Seite s, double w, double h, bool sofort, double an, double da)
            {
                string a = Insel.Art(z), raum = a == "start" ? "start" : a == "seite" ? RaumVon(s) : a == "wetter" ? "liste" : ""; bool gross = raum != "", eigen = gross && raum != "liste", ak = D.HatAkku, ende = Endet(D, z, Wahl); double hw = w / 2, k = hw - 210;
                Setze("r", gross ? 34 : ende ? 32 : h > 60 ? 24 : h / 2, an, 1, sofort); var (e, m) = eigen ? (112 + .6 * k, 154 + .74 * k) : gross ? (hw - 44, hw - 20) : ende ? (hw - 40, hw - 18) : h < 40 ? (hw - 29, hw - 21) : (hw - 30, hw - 20); Setze("oe", e, an, da, sofort); Setze("om", m, an, da, sofort);
                Platz("u", a == "ruhe" ? (D.Wetter == null && ak ? -28 : 0, 18, 17.5, 1) : a == "maus" ? (D.Wetter == null && ak ? -36 : 0, 20, 23, 1) : raum == "start" ? (0, 45, 48, 1) : eigen ? (-(hw - 33), 54, 15, 1) : (0, 14, 12, 0), sofort, an, da);
                Platz("w", D.Wetter == null ? (0, 14, 12, 0) : a == "ruhe" ? (-47, 18, 17, 1) : a == "maus" ? (-76, 20, 21, 1) : raum == "start" ? (-(hw - 33), 64, 25, 1) : (-60, 14, 12, 0), sofort, an, da);
                Setze("fa", ak && (a == "ruhe" || a == "maus") ? 1 : 0, an * .8, 1, sofort); Setze("fx", (a == "maus" ? 44 : 30) - (D.Wetter == null ? 18 : 0), an, 1, sofort); Setze("nische", raum == "start" && D.Wetter == null ? 0 : 1, .3, 1, sofort); Setze("fh", a == "maus" ? 13 : 11, an, 1, sofort); Setze("eigen", eigen ? 1 : 0, .4, 1, sofort); Setze("nl", raum == "start" ? 154 : 28, an, 1, sofort); Setze("prozent", eigen && ak ? 1 : 0, .4, 1, sofort);
                if (ende) Isl.Lauf(3.2, _ => { }); else if (!sofort) Isl.Lauf(.9, _ => { });
            }

            double torZu;
            /// <summary>Was auf dem Stein sitzt, bleibt zu sehen; in der Öffnung verdeckt es das Tor.</summary>
            protected override double Durchs(double x) => Misch(Klemm(1 - torZu * 1.5), 1, Klemm((Abs(x) - V("oe") + 20) / 20));

            protected override void Male(double w, double h, double zeit)
            {
                double g = Klemm(V("gross")), t = Da, e = V("oe"), m = V("om"), mx = Round(mausX.V * 50) / 50, eig = Klemm(V("eigen")); bool ende = Ende; var p = Halb(w, h);
                double zu = torZu = !MitTor ? 0 : !Getauscht ? Weich(Schliesst) : ende ? 1 - Aus(R.Stueck(t, .8, 1.35)) + (t < .8 ? .02 * Sin(t * 60) * R.Stueck(t, .55, .8) : 0) : 1 - Aus(R.Stueck(t, .1, .55));
                grund.Zeichner = s => Halle(s, w, h, m, g * (.4 + .6 * eig), mx, Min(t, .8)); grund.Wenn(w, h, m, g, eig, g > .03 ? mx : 0, g > .03 ? Min(t, .8) : 0);
                double bl = ende ? Sin(PI * R.Stueck(t, .6, 1.5)) : 0; blitz.An = bl > .01; if (blitz.An) { blitz.Zeichner = s => s.Re(-w / 2, 0, w, h, Stift.Schein(0, h / 2, w * .5, w * .5, (0, Stift.Klar(G2, bl * .9)), (.4, Stift.Klar(G, bl * .5)), (1, Stift.Klar(G, 0)))); blitz.Wenn(w, h, bl); }
                stein.Zeichner = s => Stein(s, w, h, e, m, zu, g); stein.Wenn(w, h, e, m, zu, g);
                double fluss = D.Arbeitet && !Isl.Ruhig ? Grob(20) : 0, puls = ArtJetzt == "warten" ? Grob(20) : 0, da = ende ? t : Getauscht ? Min(t, .85) : 0; rillen.Zeichner = s => Rillen(s, w, h, e, m, zu, g, t); rillen.Wenn(w, h, e, m, zu, g, fluss, puls, da, ende ? 1 : 0);
                double ni = eig * R.Stueck(t, .05, .3); nischen.An = ni > .01; if (nischen.An) { double hw = w / 2, nl = V("nl"), pr = V("prozent"); double nw = Klemm(V("nische")); nischen.Zeichner = s => { Nische(s, -(hw - 33), 38 + (nl < 100 ? 2 : 0), 48, nl, ni * nw); if (pr > .02) Nische(s, hw - 53, Isl.SeiteH - 66, 52, 24, ni * pr); }; nischen.Wenn(w, nl, ni, pr, nw); }
                Akku_(w, h, ni);
                schwelle.An = ende; if (ende) { schwelle.Zeichner = s => Schwelle(s, h, t); schwelle.Wenn(h, t); }
                rand_.Zeichner = s => { s.Li(Ganz(p), Far("grat"), 1, .8); if (ende) Umlauf(s, p, t - .85, G2, 1, .5); }; rand_.Wenn(w, h, V("r"), ende ? t : 0);
                strahl.An = ende && t > .8 && t < 3.1; if (strahl.An) { strahl.Zeichner = s => { for (int i = 0; i < 3; i++) { double v = R.Stueck(t, .85 + i * .13, 1.2 + i * .13) * (1 - R.Stueck(t, 1.6 + i * .2, 2.4 + i * .2)), r = (w * .28 + i * 46) * Misch(.6, 1, Aus(R.Stueck(t, .85 + i * .13, 1.6 + i * .13))); if (v > 0) s.Leucht(new Weg().M(-r, h + 14).A(r, r * .15, false, false, r, h + 14).Geo(), G, 2.6 - i * .6, v, 12); } }; strahl.Wenn(w, h, t); }
            }

            /// <summary>Halle hinter dem Tor: gleiche Bögen, immer kleiner, und Licht vom Boden.</summary>
            void Halle(Stift s, double w, double h, double m, double g, double mx, double t)
            {
                double vx = -mx * 8; s.Re(-w / 2, 0, w, h, Stift.Verlauf(0, 0, 0, h, (0, Far("h1")), (1, Far("h2")))); double rr = Max(40, h * 1.05); s.Re(-w / 2, 0, w, h, Stift.Schein(vx, h * .78, rr, rr, (0, Stift.Klar(G, Isl.Dunkel ? .34 : .4)), (.35, Stift.Klar(Far("g2"), .2)), (1, Stift.Klar(Far("g2"), 0)))); s.Korn(new Rect(-w / 2, 0, w, h), false, .16, .3); if (g < .03) return;
                s.Mit(g, () =>
                {
                    for (int k = 3; k >= 1; k--)
                    {
                        double sk = 1 / (1 + .3 * k), da = Aus(R.Stueck(t, .05 * k, .35 + .06 * k)), vy = h * .56; foreach (int u in new[] { -1, 1 })
                        {
                            Point O(int i, double ab) { double y = h * (.5 - .5 * Cos(PI * i / 30.0)), q = Klemm(2 * y / h - 1, -1, 1); return new Point(vx * (1 - sk) + u * sk * (Oeffnung(y, h, 26, m) + ab * Sqrt(Max(0, 1 - q * q))), vy + (y - vy) * sk * 1.12); }
                            List<Point> Bg(double ab) => Enumerable.Range(0, 31).Select(i => O(i, ab)).ToList(); var innen = Bg(0); var ring = innen.Concat(Bg(34).AsEnumerable().Reverse()).ToList(); double x0 = O(15, 0).X, x1 = O(15, 30).X; s.Li(Stift.Zug(innen), Colors.Black, 12, .16); s.Li(Stift.Zug(innen), Colors.Black, 5, .2);
                            s.Fl(Stift.Zug(ring, true), Stift.Verlauf(x0, 0, x1, 0, (0, Stift.Misch(Far("sa"), Stift.Misch(Colors.Black, Far("g2"), .42), .42 + k * .13)), (1, Stift.Misch(Far("sd"), Stift.Misch(Colors.Black, Far("g2"), .16), .4 + k * .15)))); s.Leucht(Stift.Zug(Bg(.6)), G, .9 * sk + .2, da * .55, 6); s.Li(Stift.Zug(Bg(9)), G, .7, da * .3);
                        }
                    }
                    s.Fl(Stift.Zug(true, (vx - 26, -4), (vx + 26, -4), (74, h), (-74, h)), Stift.Verlauf(0, 0, 0, h, (0, Stift.Klar(G2, .02)), (1, Stift.Klar(G2, .14))));
                });
            }
            static Geometry Kurve_(int s, double h, double e, double m, double weg, double ab, double von, double bis) => Stift.Zug(Enumerable.Range(0, 27).Select(i => { double y = von + (bis - von) * i / 26; return new Point(s * (Oeffnung(y, h, e, m) - weg + ab), y); }).ToList());
            /// <summary>Lichtbahnen im Stein: vom Rand der Insel zur Öffnung.</summary>
            static List<Point> Bahn(double w, double h, double e, double m, double weg, double g, double y, int k) { double x0 = w / 2 + 4, x1 = Abs(Oeffnung(y * h, h, e, m) - weg + Misch(16, 30, g)), sp = h * .085 * k; return new List<Point> { new Point(x0, y * h), new Point(Misch(x0, x1, .34), y * h), new Point(Misch(x0, x1, .46), y * h + sp), new Point(x1, y * h + sp) }; }
            static readonly (double Y, int K)[] BAHNEN = { (.24, 1), (.5, 0), (.76, -1) };
            void Stein(Stift s, double w, double h, double e, double m, double zu, double g)
            {
                Color sa = Far("sa"), sb = Far("sb"), sc = Far("sc"), dunkel = C("#0A0E0C"); double weg = e * zu;
                foreach (int u in new[] { -1, 1 })
                {
                    double X(double y, double ab = 0) => u * (Oeffnung(y, h, e, m) - weg + ab); Geometry K_(double ab, double von = -2, double? bis = null) => Kurve_(u, h, e, m, weg, ab, von, bis ?? h + 2);
                    var kante = Enumerable.Range(0, 27).Select(i => { double y = -2 + (h + 4) * i / 26; return new Point(X(y), y); }).ToList(); var fl = kante.ToList(); fl.Add(new Point(u * 460, h + 4)); fl.Add(new Point(u * 460, -4)); var flaeche = Stift.Zug(fl, true); var linie = Stift.Zug(kante);
                    s.Um(-u * Misch(1, 4, g), 0, () => { foreach (var (d, a) in new[] { (22.0, .10), (13, .14), (6, .2) }) s.Li(linie, Colors.Black, Misch(d * .35, d, g), a); }); s.Fl(flaeche, Stift.Verlauf(X(h / 2), 0, u * w / 2, 0, (0, sc), (.16, sa), (1, sb)));
                    s.In(flaeche, () =>
                    {
                        s.Korn(new Rect(u > 0 ? 0 : -w / 2, 0, w / 2, h), true, .2, .3); foreach (var (y0, y1, f, a) in new[] { (0, .21, Colors.White, .07), (.21, .46, Colors.Black, .05), (.46, .73, Colors.White, .04), (.73, 1, Colors.Black, .08) }) s.Re(-300, y0 * h, 600, (y1 - y0) * h, f, a);
                        var licht = kante.ToList(); double b = Misch(2.2, 5, g); for (int i = 26; i >= 0; i--) licht.Add(new Point(kante[i].X + u * b, kante[i].Y)); s.Fl(Stift.Zug(licht, true), C("#EBF5EE"), .42); s.Re(-300, 0, 600, h, Stift.Verlauf(0, 0, 0, h, (0, Stift.Klar(Colors.White, .2)), (.35, Stift.Klar(Colors.White, 0)), (.36, Stift.Klar(Colors.Black, 0)), (1, Stift.Klar(Colors.Black, .4))));
                        double fa = Max(g, R.Stueck(h, 70, 94) * .7); if (fa > .05) foreach (var (y, k) in new[] { (.21, 5), (.46, -4), (.73, 4) }) foreach (var (d, f, a, l) in new[] { (0, dunkel, .62, 1.3), (1.2, Colors.White, .22, .7) }) s.Li(Stift.Zug(false, (X(y * h), y * h + d), (X(y * h, 22), y * h + k * .5 + d), (X(y * h, 24), y * h + k + d), (u * 300, y * h + k * 1.4 + d)), f, l, a * fa);
                        double frei_ = R.Stueck(w / 2 - Abs(X(h / 2)), 84, 118); if (frei_ > 0) foreach (var (y, k) in BAHNEN) { var q = Bahn(w, h, e, m, weg, g, y, k); s.Li(Teilstueck(q, 0, 1e4, u), dunkel, 3.4, .72 * frei_, true); s.Fl(new EllipseGeometry(new Point(u * q[3].X, q[3].Y), 2.6, 2.6), C("#141C18"), frei_); }
                        foreach (var (d, l, von, bis) in new[] { (Misch(5.5, 11, g), Misch(1.5, 2.4, g), .06, .94), (Misch(9.5, 18, g), Misch(1, 1.5, g), .24, .76) }) { s.Li(K_(d, von * h, bis * h), dunkel, l + 1.3, .8, true); s.Li(K_(d, von * h + .8, bis * h + .8), Colors.White, .6, .18); }
                        if (g > .05) foreach (double y in new[] { .12, .335, .6, .87 }) s.Fl(Stift.Raute(X(y * h, 27), y * h, 3.6), dunkel, g * .75);
                    });
                    s.Li(linie, sc, 1.1, .9); s.Leucht(K_(.7), G, 1.2, .35 + .4 * zu, 7);
                }
            }
            /// <summary>Licht in den Rillen: links die Arbeit von Claude, beim Öffnen ein Schub, beim Schrein-Ende läuft es zur Mitte.</summary>
            double Kraft(double y, int s, double zu, double t)
            {
                if (Ende) { double r = (1 - Abs(y - .5) * 2) * .35, v = R.Stueck(t, .1 + r, .3 + r); return .15 + v * (t < .85 ? 1.3 : Misch(1.3, .9, R.Stueck(t, .85, 2))); } if (ArtJetzt == "warten") return .45 + .55 * Pow(Sin(Isl.T * 3), 2);
                double fluss = D.Arbeitet && s < 0 && !Isl.Ruhig ? .75 * Pow(Max(0, Sin((y * 1.1 + Isl.T * .55) * 2 * PI)), 4) : 0; return .5 + fluss + (Getauscht ? .8 * Sin(PI * R.Stueck(t, .1, .8)) : .4 * zu);
            }
            void Rillen(Stift s, double w, double h, double e, double m, double zu, double g, double t)
            {
                double weg = e * zu; foreach (int u in new[] { -1, 1 })
                {
                    foreach (var (d, l, von, bis) in new[] { (Misch(5.5, 11, g), Misch(1.5, 2.4, g), .06, .94), (Misch(9.5, 18, g), Misch(1, 1.5, g), .24, .76) })
                        for (int i = 0; i < 9; i++) { double y0 = Misch(von, bis, i / 9.0), y1 = Misch(von, bis, (i + 1) / 9.0), k = Kraft((y0 + y1) / 2, u, zu, t); var seg = Stift.Zug(Enumerable.Range(0, 5).Select(j => { double y = Misch(y0, y1, j / 4.0) * h; return new Point(u * (Oeffnung(y, h, e, m) - weg + d), y); }).ToList()); s.Leucht(seg, k > 1 ? G2 : G, l, Min(1, k), 7 * Min(1.6, k)); }
                    if (g > .05) foreach (double y in new[] { .12, .335, .6, .87 }) s.Glut(Stift.Raute(u * (Oeffnung(y * h, h, e, m) - weg + 27), y * h, 1.6), G, G, 5, g * Min(1, Kraft(y, u, zu, t)));
                    if (!Ende) continue; double fr = R.Stueck(w / 2 - Abs(Oeffnung(h / 2, h, e, m) - weg), 84, 118), v = R.Stueck(t, .08, .55); if (fr > 0 && v > 0) foreach (var (y, k) in BAHNEN) { var q = Bahn(w, h, e, m, weg, g, y, k); double L = Laenge(q), vo = L * Weich(v); s.Leucht(Teilstueck(q, 0, vo, u), G, 1.9, fr, 8); if (v < 1) s.Leucht(Teilstueck(q, vo - 14, vo, u), G2, 2.4, fr, 9); else s.Kugel(u * q[3].X, q[3].Y, 2.4, G2, G, 5, fr); }
                }
                if (zu > .9) s.Leucht(Stift.Strecken(new[] { (0.0, -2.0, 0.0, h * .06), (0, h * .94, 0, h + 2) }), G2, 2, 1, 11);
            }
            void Nische(Stift s, double x, double y, double b, double h, double a)
            {
                if (a <= .01) return; double r = b / 2 > h / 2 ? h / 2 : b / 2; Geometry F_(double d) => new RectangleGeometry(new Rect(x - b / 2 + d, y + d, b - 2 * d, h - 2 * d), Max(1, r - d), Max(1, r - d)); s.Mit(a, () => { s.Fl(F_(-1), Colors.White, .35); s.Fl(F_(0), Stift.Verlauf(0, y, 0, y + h, (0, C("#0B110E")), (1, C("#1D2824")))); s.Fl(F_(0), Stift.Schein(x, y + h, h * .9, h * .9, (0, Stift.Klar(G, .3)), (1, Stift.Klar(G, 0)))); s.Leucht(F_(2.6), G, .8, .55, 0); });
            }
            /// <summary>Zwei flache Batterien in der kleinen Insel, daneben oder darunter der Ladestand.</summary>
            void Akku_(double w, double h, double ni)
            {
                double a = Klemm(V("fa")) * Durchs(V("fx")), v = Klemm(voll.V / 5), x = V("fx"), y = V("uy"), H = V("fh"), l = Isl.Ruhig ? 0 : Klemm(ladung.V), atem = l > .02 ? Round((.5 + .5 * Cos(Isl.T * 3.4)) * 10) / 10 * l : 0; var strom = C(v < ZELLE_KNAPP ? STROM_KNAPP : STROM); akku.An = a > .01;
                if (akku.An) { akku.Zeichner = s => s.Mit(a, () => Flach(s, x, y, H, v, 2, strom, atem)); akku.Wenn(x, y, H, v, a, atem); }
                double pr = Klemm(V("prozent")) * ni; bool gross = pr > .02; akkuText.An = gross; if (gross) { akkuText.Text = D.Akku + " %"; akkuText.Deck = pr; akkuText.Lage(F2(w / 2 - 53), Isl.SeiteH - 49.2); } akkuGriff.An = gross || a > .5; akkuGriff.Links = gross ? w / 2 - 80 : x - 3; akkuGriff.Oben = gross ? Isl.SeiteH - 68 : y - H; akkuGriff.B = gross ? 56 : H * 3.6; akkuGriff.H = gross ? 28 : 2 * H;
            }
            static void Flach(Stift s, double x, double y, double H, double v, int zahl, Color strom, double atem)
            {
                double m = H / 15.6, W = 23.4 * m, N = 2.2 * m, L = 1.8 * m, R0 = 2.4 * m, zb = (W - 2 * R0 - 2 * m) / 3, zh = H - 2 * R0, n0 = H * .31, y0 = y - H / 2; int alle = zahl * 3, dran = Min(alle - 1, (int)(v * alle));
                for (int i = 0; i < zahl; i++)
                {
                    double bx = x + i * (W + N + L); var huelle = Stift.Zug(true, (bx, y0), (bx + W, y0), (bx + W, y0 + n0), (bx + W + N, y0 + n0), (bx + W + N, y0 + H - n0), (bx + W, y0 + H - n0), (bx + W, y0 + H), (bx, y0 + H)); s.Fl(huelle, C("#16291F")); s.Li(huelle, C("#54806F"), .8);
                    for (int j = 0; j < 3; j++) { int k = i * 3 + j; double q = Klemm(v * alle - k), px = bx + R0 + j * (zb + m); s.Re(px, y0 + R0, zb, zh, C("#0A1410")); if (q > .06) s.Re(px, y0 + R0, zb * q, zh, strom, k == dran ? 1 - .55 * atem : 1); } s.Re(bx + R0, y0 + R0, W - 2 * R0, zh * .22, Colors.White, .16);
                }
            }
            static Geometry Tropfen(double x, double y, double s) => new Weg().M(x, y - s * 1.15).Q(x + s, y, x + s * .82, y + s * .35).A(s * .82, true, true, x - s * .82, y + s * .35).Q(x - s, y, x, y - s * 1.15).Z().Geo();
            /// <summary>Schrein-Ende: Tropfen für das, was heute geschafft ist, auf der Schwelle.</summary>
            void Schwelle(Stift s, double h, double t)
            {
                const double gap = 17; int an = Lichter, neu = NeuesLicht; for (int i = 0; i < 5; i++)
                {
                    double x = (i - 2) * gap, a = R.Stueck(t, 1.05 + i * .05, 1.35 + i * .05), b = i == neu ? 1 - R.Stueck(t, LANDET, LANDET + .6) : 0; if (i == neu && t > LANDET && b > 0) s.Leucht(new EllipseGeometry(new Point(x, h - 16), 5 + 18 * (1 - b), 5 + 18 * (1 - b)), G2, 1.6, b, 8);
                    var d = Tropfen(x, h - 16, 5.6); if (i < an) s.Glut(d, i == neu ? Colors.White : G, G, 7, a); else s.Fl(d, C("#060E0A"), a * .8); s.Li(d, G, .9, a);
                }
                double f = R.Stueck(t, 1.45, LANDET), v = Weich(f); if (f > 0 && f < 1) s.Kugel(Misch(0, (neu - 2) * gap, v) + 44 * Sin(PI * v), Misch(h * .7, h - 16, v) - 62 * Sin(PI * v), 4.6, Colors.White, G, 18);
            }

            // ================= Bauteile =================
            Kn Tafel(Kn wo, double b, double h, bool an) { var g = Isl.G(wo); var d = Tafelform(0, 0, b, h, Min(h * .62, 16)).Geo(); var sch = Fl(g, d, "url(#b-tafel)"); sch.Schein(Isl.Pinsel("rgba(0,0,0,.42)"), 4, 0, 2.5); Rand_(sch, "sc", .8, .55); var r = Li(g, Tafelform(2.6, 2.6, b - 2.6, h - 2.6, Min(h * .62, 16) * .92).Geo(), "g", an ? 1.3 : .7, an ? 1 : .36, false); if (an) Hof(r, 2.6); return g; }
            private protected override void Tafelzeile(Bx b, MehrZeile q, double y, double l, double re, double warte, string farbe) { var e = Isl.El(I($"left:{l + 6}px;top:{y - 2}px;width:{re - l - 12}px;height:23px"), b.K); Tafel(e, re - l - 12, 23, farbe == "o"); Stueck_(b, warte, Sanft(e, 4)); base.Tafelzeile(b, q, y - .4, l + 22, re - 20, warte + .02, farbe == "o" ? "g4" : "g"); }
            internal override Ei Eiland(Ct c, Kn wo, Feld f, double x, double y, string key, double breit, int seed, double warte, bool kachel, List<Action<double>> immer = null)
            {
                bool an = f.An || f.Haupt; Kn ring = null, zei = null; Action<double> hof = null; double r = f.Haupt ? 19 : 17.5; return Kachel(c, wo, f, x, y, key, breit, warte, 21, an ? "g" : "w", k =>
                {
                    Kr(k, 28, 21, r, "url(#b-stein)").Schein(Isl.Pinsel("rgba(0,0,0,.42)"), 4, 0, 2.5); hof = Hofbei(k, q => Hof(Kr(q, 28, 21, r - 3, "g"), 6)); Kr(k, 28, 21, r - 4, "nut"); var g = Isl.G(k); g.Lage(28, 21); ring = Li(g, Rundherum(r - 4), "g", an ? 2 : 1.5); double u = 2 * PI * (r - 4); ring.Muster(u * .2, u * .1333); Hof(ring, 2.4); zei = Kachelzeichen(k, f, 28, 21, r * 1.02, an ? "g4" : "w", kachel);
                }, v => { ring.Lage(0, 0, F2(v * 120)); ring.StrichDeck = F2(.75 + .25 * v); hof(v * .55); zei.Lage(0, F2(-v)); }, immer);
            }
            internal override void KreisPlatte(Kn el, bool warnt) { Kr(el, 18, 18, 18, "url(#b-stein)"); Kr(el, 18, 18, 15.6, "nut", warnt ? "rot" : "sd", .8); }
            protected override Geometry Kreisform(double d) => new EllipseGeometry(new Point(0, 0), 18 + d / 2, 18 + d / 2);
            public override void Nebenform(Kn k, double w, double h, double r)
            {
                r = Min(r, Min(w, h) / 2); var d = new RectangleGeometry(new Rect(0, 0, w, h), r, r); var sch = Fl(k, d, "#000"); sch.Schein(Isl.Pinsel("rgba(0,0,0,.34)"), 7, 0, 4); var m = Isl.G(k); m.Lage(w / 2, 0); m.Schnitt = new RectangleGeometry(new Rect(-w / 2, 0, w, h), r, r);
                var z = Malen(m, s => { Halle(s, w, h, w * .36, .9, 0, 1); Stein(s, w, h, w / 2 - 17, w / 2 - 9, 0, 0); foreach (int u in new[] { -1, 1 }) s.Leucht(Kurve_(u, h, w / 2 - 17, w / 2 - 9, 0, 5.5, h * .1, h * .9), G, 1.4, .55, 4); }); z.Wenn(1); Rand_(Fl(k, d, null), "grat", 1, .8);
            }

            // ================= Räume =================
            /// <summary>Lichtspirale, flach auf dem Boden liegend, dazu aufsteigender Staub.</summary>
            void Spirale_(Stift s, double x, double y, double r, double zt, double a, double flach = .24)
            {
                foreach (var (d, l, f, st) in new[] { (0.0, 2.0, G, .85), (PI, 1.1, G2, .45) }) s.Leucht(Stift.Zug(Enumerable.Range(0, 91).Select(i => { double q = i / 90.0, w = q * 2.6 * 2 * PI - zt * .9 + d, u = r * Pow(q, .8); return new Point(x + Cos(w) * u, y + Sin(w) * u * flach); }).ToList()), f, l, a * st, d == 0 ? 8 : 0);
            }
            void Staub(Stift s, double w, double h, double zt, double a, int n = 16) { var z = Zufall(31); for (int i = 0; i < n; i++) { double x = (z() - .5) * w, v = z(), sek = 5 + z() * 6, p = (zt / sek + v) % 1, g = .7 + z() * 1.1; s.Kugel(x + 6 * Sin(zt * .7 + v * 9), h * (1 - p), g, G2, G, 3, a * Sin(PI * p) * .8); } }
            void Batterie(Bx b) { if (MitZelle) { double h = Isl.SeiteH - 108, breit = h * BUENDEL_B / BUENDEL_H; Buendel(b, BB / 2 - 53 - breit / 2, 36, h, .12, mitteTor); } }
            private protected override void Start_(Bx b)
            {
                double hw = BB / 2, H = Isl.SeiteH; var g = Isl.G(b.K); g.Lage(hw, 0); var geist = Malen(g, null); b.Immer.Add(t => { double zt = Grob(20), auf = Aus(R.Stueck(t, .15, .8)); geist.Zeichner = s => { Spirale_(s, 0, H - 40, 110 * auf, zt, .7); if (!Isl.Ruhig) Staub(s, 260, H, zt, auf); }; geist.Wenn(zt, auf); });
                var (dat, gruss) = Datumzeile(13, 220); var e = Wort(b.K, hw - 112, 66, dat, 13, gruss ? "g4" : "t2", "text-align:center;", 224, 1.2); Stueck_(b, .2, Sanft(e, 4)); int j = 0; double ab = 28 + DY * .12; const double br = 312;
                foreach (var q in Zeilen_())
                {
                    var z = Isl.El(I($"left:{F2(hw - br / 2)}px;top:{F2(91 + j * ab)}px;width:{br}px;height:24px"), b.K); var ta = Tafel(z, br, 24, j == 0 && q.Termin); z.Klick = q.Tipp; if (q.Tipp == null) z.Geh = q.Geh; if (z.Klick != null || z.Geh != null) { var f = Dauer(b, "zeile" + j, 0, .24, .9); z.Rein = () => f.Ziel(1); z.Raus = () => f.Ziel(0); var hell = Fl(z, Tafelform(0, 0, br, 24, 14.9).Geo(), "g"); b.Immer.Add(_ => hell.Deck = F2(.16 * f.V)); } Zeilentext(z, q, br, 24, j == 0 && q.Termin); Stueck_(b, .18 + j * .06, Sanft(z, 8)); j++;
                }
                if (D.Wetter != null)
                {
                    var oben = Isl.G(mitteTor); b.Extra.Add(oben); double x = -(hw - 33); void T(double y, string s, double px, string f, string mehr, double warte) { var k = Wort(oben, x - 27, y, s, px, f, mehr + "text-align:center;", 54, 1.2); k.Geh = "wetter"; Stueck_(b, warte, Sanft(k, 4)); }
                    T(80, D.Wetter.Grad + "°", 19, "w", FETT, .3); var (was, wann) = Regen(); var tr = Isl.G(oben); Tropfenbild(tr, x, 116, 15); Stueck_(b, .34, p => tr.Deck = p); T(125, was.Replace("Kein Regen", "trocken"), 10.8, "w", FETT, .36); T(138, was == "Kein Regen" ? "" : wann.Replace(" Uhr", " h"), 10.8, "t2", "", .38); T(161, D.Wetter.Min + "–" + D.Wetter.Max + "°", 11.5, "w", FETT, .4);
                }
                Batterie(b); Kachelreihe(b, H - 44, 42, v => .85 * v * v);
            }
            private protected override void Player_(Bx b, Seite s)
            {
                var pt = s.Bloecke.OfType<PlayerTeil>().First(); var m = pt.M; double hw = BB / 2, my = 88 + DY * .3, r0 = 36; bool text = !Leer(pt.Zeile); Hof(Text(b, hw - 140, 9, text && !Leer(m.Wer) ? m.Titel + " – " + m.Wer : m.Titel, text ? 17 : 20, "w", FETT + "text-align:center;", .1, 5, 280), 3, "uhrhof"); Text(b, hw - 150, my + 55, text ? pt.Zeile : m.Wer, 13, text ? "g4" : "t2", (text ? FETT : "") + "text-align:center;", .18, 4, 300);
                var g = Isl.G(b.K); g.Lage(hw, 0); var strahlen = Malen(g, null); var platte = Isl.G(g); platte.Lage(0, my); Kr(platte, 0, 0, r0, "url(#b-stein)").Schein(Isl.Pinsel("rgba(0,0,0,.5)"), 6, 0, 3); if (m.Bild != null) { Rundbild(platte, m.Bild, 0, 0, r0 - 4); Hof(Li(platte, Rundherum(r0 - 4), "g", 1.6), 3); } else { Kr(platte, 0, 0, r0 - 5, "nut"); Hof(Li(platte, Spirale(2.4, 2, r0 - 9, 0, .8), "g", 2), 3.4); Li(platte, Spirale(2.4, 2, r0 - 9, PI, .8), "g4", 1.1, .5); } Stueck_(b, .1, p => { platte.Deck = p; platte.Lage(0, my, 0, F2(.8 + .2 * p)); });
                double y = my + 80, breit = 118; var lied = Suchlauf(b, m, hw - breit, y, 2 * breit); var bahn = Malen(g, null); b.Immer.Add(t =>
                {
                    double z = Min(t, 1), zt = takt.V > .01 ? Grob(24) : 0; strahlen.Zeichner = q => { for (int i = 0; i < 44; i++) { double a = i / 44.0 * 2 * PI - PI / 2, k = .16 + Klemm(takt.V) * (.14 + .7 * Pow(Abs(Sin(zt * 3 + i * .9)), 1.5) * (.6 + .4 * Sin(i * 1.7 + zt * 2))), l = 15 * k * Aus(R.Stueck(z, .2, .6)); q.Leucht(Stift.Strich(Cos(a) * (r0 + 4), my + Sin(a) * (r0 + 4), Cos(a) * (r0 + 5 + l), my + Sin(a) * (r0 + 5 + l)), G, 2.4, .9, i % 2 == 0 ? 5 : 0); } }; strahlen.Wenn(z, zt, takt.V);
                    double pos = Klemm(lied.V) * Aus(R.Stueck(z, .2, .8)), l0 = 2 * breit * pos; bahn.Zeichner = q => { q.Li(Stift.Strich(-breit, y, breit, y), C("#0A100D"), 4.6, .85, true); q.Leucht(Stift.Strich(-breit, y, -breit + Max(.1, l0), y), G, 2.6, 1, 6); q.Kugel(-breit + l0, y, 4, Colors.White, G, 5); }; bahn.Wenn(z, pos * 200);
                });
                Text(b, hw - breit - 46, y - 8, m.Zeit, 12, "g4", "text-align:right;", .3, 3, 40); Text(b, hw + breit + 6, y - 8, m.Laenge, 12, "t2", "", .3, 3, 40); Batterie(b); Knopfreihe(b, Musikknoepfe(s, pt), Isl.SeiteH - 42, 42, v => .85 * v * v);
            }
            private protected override void Timer_(Bx b, Seite s)
            {
                double hw = BB / 2, H = 158 + DY * .6; const double y0 = 9, br = 78; double X(double y) => br * Pow(1 - Pow(Klemm(2 * (y - y0) / H - 1, -1, 1), 2), .72); var halb = Enumerable.Range(0, 37).Select(i => { double y = y0 + H * (.5 - .5 * Cos(PI * i / 36.0)); return new Point(X(y), y); }).ToList(); var mandel = Ganz(halb); var g = Isl.G(b.K); g.Lage(hw, 0); var raum = Malen(g, null); double stand = Klemm(s.Haupt.Wert ?? 0);
                b.Immer.Add(t =>
                {
                    double zt = Grob(20), st = stand * Aus(R.Stueck(t, .25, 1.3)), y = y0 + H * (1 - st); raum.Zeichner = q =>
                    {
                        q.Fl(mandel, C("#080E0B"), .78); q.In(mandel, () => { var l = new List<Point> { new Point(-br, y0 + H + 4) }; for (double x = -br; x <= br; x += 6) l.Add(new Point(x, y + Sin(x * .09 + zt * 2.2) * 1.8)); l.Add(new Point(br, y0 + H + 4)); q.Fl(Stift.Zug(l, true), Stift.Verlauf(0, y, 0, y0 + H, (0, Stift.Klar(G, .62)), (1, Stift.Klar(Far("g2"), .75)))); if (!Isl.Ruhig) q.Um(0, y0, () => Staub(q, 120, H, zt, 1, 12)); }); q.Leucht(mandel, G, 1.8, 1, 9);
                    }; raum.Wenn(zt, st);
                });
                Hof(Text(b, hw - 80, 52, s.Haupt.Text, 42, "w", FETT + "text-align:center;", .12, 5, 160), 5, "uhrhof"); Hof(Text(b, hw - 66, 100, Endzeit(s).Replace("Endet um ", "bis "), 12.5, "w", FETT + "text-align:center;", .16, 4, 132), 3, "uhrhof"); Batterie(b); Knopfreihe(b, Timerknoepfe(s), Isl.SeiteH - 42, 54, v => .85 * v * v);
            }
        }
    }
}
