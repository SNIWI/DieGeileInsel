using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using static System.Math;
using static DynamicIsland.Zelda.R;

namespace DynamicIsland.Zelda
{
    // Welten (Landschaft, Merkmal an der Pille, Teilchen), die runde Karte mit ihren Instrumenten, das Licht und die Kreise.
    public partial class Totk
    {
        // ================= Welten =================
        sealed class WeltTeile { public string Name; public Kn G, Innen, Aussen, Szene, Staub; public Kn[] Eb; public Action<double> Male, Merk; }
        WeltTeile welt; Action weltAlt;

        /// <summary>Ferner Blitz: zwei kurze Zuckungen alle paar Sekunden, sonst 0.</summary>
        static double Blitz(double t) { double z = (t + 1.2) % 6.4; return z < .09 ? 1 - z * 5 : z > .16 && z < .34 ? .8 * (1 - (z - .16) / .18) : 0; }
        static readonly Geometry BOLZEN = Weg.Aus("M6,-26 L-7,4 L1,4 L-6,27 L10,-4 L1.5,-4 Z"), RAUTE = Weg.Aus("M0,-2.4 L1.7,0 L0,2.4 L-1.7,0 Z");

        static Geometry Huegel(double y, double hub, int saat, double tief = 310) { var z = Zufall(saat); double a = z() * 6, b = z() * 6; var g = new Weg().M(-260, tief); for (double x = -260; x <= 260; x += 13) g.L(x, y + hub * (Sin(x * .013 + a) + .45 * Sin(x * .031 + b))); return g.L(260, tief).Z().Geo(); }
        static Geometry Wolkenbank(double x, double y, double b, double h, int saat, Weg an = null)
        {
            var z = Zufall(saat); int n = (int)Max(4, Floor(b / (h * .62) + .5)); var p = new Point[n + 1]; for (int i = 0; i <= n; i++) { double s = i / (double)n, px = x - b / 2 + b * Klemm(s + (i > 0 && i < n ? (z() - .5) * .5 / n : 0)); p[i] = new Point(px, y - h * .62 * Pow(Max(0, Sin(PI * s)), .7) * (.72 + .5 * z())); }
            p[0].Y = p[n].Y = y; var g = (an ?? new Weg()).M(p[0].X, y); for (int i = 1; i <= n; i++) { double l = (p[i] - p[i - 1]).Length, r = l * (.52 + .12 * z()); g.A(r, false, true, p[i].X, p[i].Y); }
            return g.Q(x + b * .3, y + h * .16, x, y + h * .1).Q(x - b * .3, y + h * .04, p[0].X, y).Z().Geo();
        }

        void SzeneBauen(WeltTeile n)
        {
            var g = n.Szene; Kn a = Isl.G(null), b = Isl.G(null), c = Isl.G(null); n.Eb = new[] { a, b, c };
            void Schweber(Kn wo, double x, double y, double br, double h, int saat, string farbe, double deck, string kante, double dick, double kd) { var (k, o) = Schwebe(x, y, br, h, saat); Fl(wo, k, farbe, deck); Li(wo, o, kante, dick, kd, false); }
            switch (n.Name)
            {
                case "surface":
                    g.Dazu(a); g.Dazu(b); g.Dazu(c); Fl(a, Huegel(206, 13, 3), "him2", .95);
                    foreach (var (x, y, w, h, s) in new[] { (-150.0, 128.0, 74.0, 32.0, 3), (40, 148, 52, 24, 9), (196, 178, 84, 36, 14) }) { Schweber(b, x, y, w, h, s, "him", .8, "insel", 1.2, .5); var z = Zufall(s); var br = new Weg(); for (int i = 0; i < 4; i++) { double bx1 = x - w * .3 + z() * w * .6, by1 = y + h + 5 + z() * 9; br.M(bx1, by1).l_(3, -2.4).l_(3, 2).l_(-2, 3).Z(); } Fl(b, br, "him", .9); }
                    Fl(c, Huegel(236, 9, 8), "him"); Li(c, Huegel(236, 9, 8), "insel", 1, .35, false);
                    var ruine = Isl.G(c); ruine.Deck = .85; Rand_(Fl(ruine, Weg.Aus("M-196,244 V204 L-190,199 L-186,204 V212 Q-172,196 -158,212 V206 L-154,202 L-148,207 V244 H-158 V222 Q-172,206 -186,222 V244 Z M-132,246 V222 L-128,218 L-122,223 V246 Z M-112,247 V234 L-104,231 V247 Z"), "insel2"), "ra", .9, .5).Lage(0, 2); Rand_(Fl(ruine, Weg.Aus("M116,252 V224 L121,219 L126,226 V252 Z M138,252 V212 H134 V207 H152 V212 H148 V252 Z M164,253 V236 L169,232 L174,238 V253 Z"), "insel2"), "ra", .9, .5);
                    Ellipse(c, 60, 262, 44, 8, "o", .22); Ellipse(c, 60, 262, 26, 4.4, "o", .4);
                    { var z = Zufall(12); var gras = new Weg(); for (int i = 0; i < 90; i++) { double x = -250 + i * 5.6 + z() * 4, y = 284 + z() * 10, h = 7 + z() * 12, q1 = (z() - .5) * 3, q2 = (z() - .4) * 7; gras.M(x, y + 6).q(q1, -h * .6, q2, -h); } Fl(g, Huegel(274, 5, 5), "s3", .8); Li(g, gras, "insel", 1.5, .5); }
                    n.Staub = Isl.G(g); var funken = Enumerable.Range(0, 6).Select(_ => Kr(n.Staub, 0, 0, 1.5, "o")).ToArray();
                    n.Male = t => { for (int i = 0; i < 6; i++) { double s = (t * .16 + i * .17) % 1; funken[i].Lage(F2(36 + i * 9 + 4 * Sin(t + i * 2)), F2(260 - 46 * s)); funken[i].Deck = .8 * Sin(PI * s); } }; break;
                case "depths":
                    g.Dazu(a); g.Dazu(b); g.Dazu(c); Fl(a, Huegel(196, 16, 21), "him2", .9); Fl(b, Huegel(232, 12, 9), "him", .8); var hoefe = new List<(Kn E, double S)>();
                    foreach (var (w, x, y, s, saat) in new[] { (a, -196.0, 196.0, .5, 2.0), (b, 176, 246, .92, 1), (c, -62, 268, .72, 3) })
                    {
                        var q = Isl.G(w); q.Lage(x, y, 0, s); q.Deck = w == a ? .9 : .5; hoefe.Add((Kr(q, 0, -30, 74, "url(#t-hof)"), saat)); var d = new Weg().M(0, 10).C(-3, -8, 3, -20, 0, -36);
                        foreach (var (v, dx, dy) in new[] { (-1.0, 34.0, 40.0), (1, 32, 46), (-1, 20, 56), (1, 18, 62), (-1, 44, 22), (1, 46, 26) }) d.M(0, -dy * .3).C(v * dx * .3, -dy * .55, v * dx * .9, -dy * .5, v * dx, -dy).q(v * 2, -7, -v * 5, -6);
                        var geo = d.Geo(); Li(q, geo, "g2", 4, .5); Li(q, geo, "g", 1.8); Kr(q, 0, -40, 6.5, "heiss", "g", 2);
                    }
                    foreach (var (x, y, r) in new[] { (-160.0, 276.0, 62.0), (70, 282, 78), (230, 280, 40) }) { Ellipse(c, x, y, r, r * .16, "o", .2); Ellipse(c, x + 4, y, r * .6, r * .09, "o", .42); }
                    Fl(g, Weg.Aus("M-260,-6 H260 V14 L236,30 L222,16 L196,24 L180,12 L-120,12 L-150,26 L-164,14 L-206,40 L-226,18 L-260,34 Z"), "s3", .7);
                    n.Staub = Isl.G(g); var zs1 = Zufall(31); var sporen = Enumerable.Range(0, 14).Select(_ => { double x = -236 + zs1() * 472, y = 120 + zs1() * 150, ph = zs1() * 6.3, r = .9 + zs1() * 1.1; return (x, y, ph, e: Kr(n.Staub, 0, 0, r, zs1() < .3 ? "o" : "g")); }).ToArray();
                    n.Male = t => { foreach (var (e, s) in hoefe) e.Deck = .8 + .2 * Sin(t * .9 + s); foreach (var q in sporen) { q.e.Lage(F2(q.x + 7 * Sin(t * .3 + q.ph)), F2(q.y + 9 * Sin(t * .22 + q.ph * 2))); q.e.Deck = .35 + .35 * Sin(t * .8 + q.ph); } }; break;
                case "thunder":
                    var licht = Isl.G(g); licht.Deck = 0; Kr(licht, 96, 190, 150, "url(#t-blitz)"); g.Dazu(a); g.Dazu(b); g.Dazu(c);
                    foreach (var (x, y, w, h, s) in new[] { (-196.0, 134.0, 210.0, 44.0, 3), (60, 122, 240, 40, 6) }) Fl(a, Wolkenbank(x, y, w, h, s), "him2", .95);
                    var strahl = Hof(Li(g, Weg.Aus("M108,112 L96,146 L106,148 L88,184 L100,186 L78,232"), "heiss", 2.2), 5); strahl.Attr("stroke-linejoin", "round"); strahl.Deck = 0;
                    foreach (var (x, y, w, h, s) in new[] { (-96.0, 178.0, 104.0, 50.0, 5), (196, 200, 100, 48, 11) }) Schweber(b, x, y, w, h, s, "him", 1, "ra", 1.1, .4);
                    var zr = Zufall(17); var re = new Weg(); for (int i = 0; i < 46; i++) { double x = -250 + zr() * 520, y = 90 + zr() * 210, l = 7 + zr() * 8; re.M(x, y).l_(-l * .28, l).M(x, y - 210).l_(-l * .28, l); } var regen = Li(g, re, "g", 1, .3);
                    // die Wolken unten liegen in Ebene c, also hinter dem Regen – wie in der Vorschau
                    foreach (var (x, y, w, h, s) in new[] { (-170.0, 268.0, 220.0, 40.0, 8), (40, 280, 230, 44, 2), (214, 270, 150, 36, 5) }) { Fl(c, Wolkenbank(x, y, w, h, s), "him", .92); Li(c, Wolkenbank(x, y - 1, w * .98, h, s), "ra", 1, .18, false); } Re(c, -260, 272, 520, 40, 0, "him").Deck = .92;
                    n.Male = t => { double f = Blitz(t); licht.Deck = f * .55; strahl.Deck = f; double y = t * 170 % 210; regen.Lage(F2(-y * .28), F2(y)); }; break;
                default:
                    foreach (var (x, y, w, h, s) in new[] { (-206.0, 118.0, 92.0, 46.0, 3), (-60, 96, 46, 24, 9), (92, 172, 70, 34, 14) }) Schweber(a, x, y, w, h, s, "him2", .75, "g", 1.1, .24); foreach (var (x, y, w, h, s) in new[] { (-118.0, 176.0, 130.0, 60.0, 5), (206, 206, 118, 58, 11) }) Schweber(b, x, y, w, h, s, "him", .8, "ra", 1.1, .42); foreach (var (x, y, w, h, s) in new[] { (-214.0, 236.0, 84.0, 44.0, 8), (30, 226, 104, 50, 21) }) Schweber(c, x, y, w, h, s, "him", .95, "g", 1.1, .36);
                    g.Dazu(a); g.Dazu(b); g.Dazu(c); foreach (var (x, y, w, h, s) in new[] { (-150.0, 262.0, 170.0, 20.0, 4), (150, 272, 210, 24, 7), (-10, 288, 260, 22, 2) }) Fl(g, Wolkenbank(x, y, w, h, s), "k1", .5);
                    foreach (var (x, y, w, o) in new[] { (-240.0, 150.0, 190.0, .1), (-20, 132, 150, .08), (60, 208, 170, .1) }) Li(g, new Weg().M(x, y).h(w).M(x + 24, y + 5).h(w * .55), "w", 1.6, o); break;
            }
        }
        Kn Ellipse(Kn wo, double x, double y, double rx, double ry, string farbe, double deck) { var k = Isl.Svg("ellipse", wo); k.Cx = x; k.Cy = y; k.Rx = rx; k.Ry = ry; k.Fuell = Pi(farbe); k.Deck = deck; return k; }

        /// <summary>Kleines Merkmal an der Pille: Sky Islands ein treibender Brocken, Hyrule Gras, The Depths Wurzeln, Thunderhead Isles Regen. Nullpunkt = Ecke unten links.</summary>
        void MerkmalBauen(WeltTeile n)
        {
            Kn innen = n.Innen, aussen = n.Aussen;
            switch (n.Name)
            {
                case "surface":
                    var z = Zufall(9); Weg d = new Weg(), e = new Weg(); for (int i = 0; i < 60; i++) { double x = 16 + i * 3.6 + z() * 2, h = 2.6 + z() * 4.6 * Sin(PI * Min(1, i / 22.0 + .2)), q1 = z() - .5, q2 = (z() - .35) * 3.4; (z() < .5 ? d : e).M(x, 0).q(q1, -h * .6, q2, -h); }
                    var ga = Li(innen, d, "insel", 1.3, .8); var gb = Li(innen, e, "insel2", 1.3); Kr(innen, 74, -6.4, 1.7, "o"); Kr(innen, 101, -5, 1.4, "o"); double wa = 99, wb = 99;
                    n.Merk = t => { double u = Round(3 * Sin(t * 1.1), 1), v = Round(3 * Sin(t * .9 + 1), 1); if (u != wa) ga.Attr("transform", I($"skewX({wa = u})")); if (v != wb) gb.Attr("transform", I($"skewX({wb = v})")); }; break;
                case "depths":
                    var hh = new[] { (20.0, -4.0, 32.0), (146, -1, 26), (204, 0, 24) }.Select(q => Kr(innen, q.Item1, q.Item2, q.Item3, "url(#t-hof)")).ToArray(); Li(innen, Weg.Aus("M8,-22 C14,-10 12,-5 26,-3 S60,-5 74,-2 S130,-6 150,-2 S186,-5 220,-2 M20,-4 q4,-7 1,-12 M146,-3 q-4,-5 0,-8 M204,-3 q4,-5 1,-8"), "g", 1.3, .75);
                    foreach (var (x, y) in new[] { (21.0, -16.5), (146, -11.5), (205, -11.5) }) Kr(innen, x, y, 1.7, "heiss"); Ellipse(innen, 66, 1, 26, 3.6, "o", .55); n.Merk = t => { for (int i = 0; i < 3; i++) hh[i].Deck = .75 + .25 * Sin(t * .9 + i * 2); }; break;
                case "thunder":
                    var r = new Weg(); var zz = Zufall(5); for (int i = 0; i < 26; i++) { double x = 8 + zz() * 330, y = -60 * zz(), l = 4 + zz() * 4; r.M(x, y).l_(-l * .28, l).M(x, y - 60).l_(-l * .28, l); }
                    var p = Li(innen, r, "g", 1, .3); var f = Kr(innen, 60, -30, 100, "url(#t-blitz)"); f.Deck = 0; var wo = new Weg(); Wolkenbank(44, 1, 66, 9, 4, wo); Rand_(Fl(innen, Wolkenbank(92, 1, 48, 7, 2, wo), "insel2"), "ra", .8, .6);
                    n.Merk = t => { double y = t * 60 % 60; p.Lage(F2(-y * .28), F2(y)); f.Deck = Blitz(t) * .5; }; break;
                default:
                    var b = Isl.G(aussen); var (k, o) = Schwebe(0, 0, 25, 10, 5); Rand_(Fl(b, k, "s2"), "ra2", 1).Attr("stroke-linejoin", "round"); Li(b, o, "g", 1.6); var s = Rand_(Fl(aussen, Weg.Aus("M26,-1 l2.6,-1.8 l2.6,1.6 l-1.6,2.6 Z"), "s2"), "ra2", .8);
                    n.Merk = t => { b.Lage(47, F2(6 + 1.1 * Sin(t * 1.1))); s.Lage(42, F2(7.5 + 1.3 * Sin(t * 1.4 + 2))); }; break;
            }
        }
        /// <summary>Landschaft und Merkmal der Welt; im Betrieb blendet die neue über die alte.</summary>
        void SetzeWelt()
        {
            string w = Welt; var alt = welt; if (alt?.Name == w) return; var n = welt = new WeltTeile { Name = w, G = Isl.G(szenen), Innen = Isl.G(merkInnen), Aussen = Isl.G(merkAussen) }; n.Szene = Isl.G(n.G); SzeneBauen(n); MerkmalBauen(n); if (alt == null) return;
            Kn[] teile = { alt.G, alt.Innen, alt.Aussen }, neu = { n.G, n.Innen, n.Aussen }; weltAlt?.Invoke(); weltAlt = () => { foreach (var e in teile) e.Fort(); };
            Isl.Lauf(.35, p => { foreach (var e in neu) e.Deck = p; foreach (var e in teile) e.Deck = 1 - p; }, null, 0, () => { foreach (var e in teile) e.Fort(); });
        }

        // ---------- Eigene Ruhe-Teilchen, sparsam unter der Pille ----------
        Kn glimmG; string glimmKey = ""; (double X, double Los, double Sek, double Ph, double Gr, Kn E)[] glimm = Array.Empty<(double, double, double, double, double, Kn)>();
        void BaueGlimmen() => glimmG = Isl.G(Isl.TeilchenBlatt);
        void Glimmen(double sicht)
        {
            bool an = sicht > .01 && Baukasten.Eigen(Isl, "teilchen"); glimmG.An = an; if (!an) return; var o = Wahl.Teilchen; string w = Welt; int n = (int)Round(Klemm(6 * o.Menge, 2, 14)); string neu = w + n;
            if (neu != glimmKey)
            {
                glimmKey = neu; glimmG.Leeren(); glimmG.OhneSchein(); if (w != "surface") Hof(glimmG, 2.4, "te-g"); var z = Zufall(23); glimm = new (double, double, double, double, double, Kn)[n];
                var form = w == "surface" ? Weg.Aus("M0,2.6 C-1,1 -1,-.4 0,-1 C1,-.4 1,1 0,2.6 Z M0,-1 L-2.4,-3.4 M0,-1 V-4 M0,-1 L2.4,-3.4") : w == "depths" ? Weg.Aus("M-1.7,0 a1.7,1.7 0 1 1 3.4,0 a1.7,1.7 0 1 1 -3.4,0 Z") : w == "thunder" ? Weg.Aus("M0,-3.4 Q1.9,.2 0,1.6 Q-1.9,.2 0,-3.4 Z") : RAUTE;
                for (int i = 0; i < n; i++) { double x = (i + .2 + .6 * z()) / n, los = z() * 9, sek = 3.2 + z() * 2.4, ph = z() * 6.3, gr = .8 + z() * .5; var e = Fl(glimmG, form, i % 3 != 0 ? "te-g" : "te-o"); if (w == "surface") Rand_(e, "t2", .6); glimm[i] = (x, los, sek, ph, gr, e); }
            }
            glimmG.Deck = sicht; double t = Isl.T * o.Tempo, W = Isl.W.V, H = Isl.H.V;
            foreach (var k in glimm)
            {
                double v = (t + k.Los) % (k.Sek * 1.8) / k.Sek; k.E.An = v < 1; if (v >= 1) continue; double x = W * Misch(.06, .8, k.X);
                var (dx, dy, dr, licht) = w == "surface" ? (26 * v + 3 * Sin(t * 1.4 + k.Ph), 4 + 15 * v + 2 * Sin(t * 2 + k.Ph), 16 * Sin(t * 1.3 + k.Ph), .85) : w == "thunder" ? (-6 * v * v, 26 * v * v, 13.0, .9) : w == "depths" ? (5 * Sin(t * .8 + k.Ph), 21 - 17 * v, 0.0, .75 + .2 * Sin(t * 3 + k.Ph)) : (3 * Sin(t * 1.1 + k.Ph), 23 - 20 * v, 0.0, .7 + .3 * Sin(t * 6 + k.Ph));
                k.E.Lage(F2(x + dx), F2(H + dy), F2(dr), F2(k.Gr)); k.E.Deck = licht * Sin(PI * v);
            }
        }

        // ================= Karte =================
        Kn karte, karteInnen, karteLand, karteBilder, kartePfeil, karteStapel, karteTag, karteRinge, karteVorbei, karteSpitze, karteNadeln, karteGreif, karteStrich, karteHaupt; double karteR = -1; string nadelKey;
        readonly List<(Kn E, double Klein, double Gross)> kartePx = new List<(Kn, double, double)>(); readonly List<(Kn E, double W)> nadeln = new List<(Kn, double)>(); List<Instr> instrumente = new List<Instr>(); string instrument = "tag";
        sealed class LandTeil { public string Welt; public Kn G, Klein, Gross; }
        LandTeil land; static readonly Geometry SCHEIBE = Fest(new EllipseGeometry(new Point(0, 0), 82, 82)), RING = Rundherum(90), ZEIGER = Weg.Aus("M0,-1 C-1.6,6 -8,9 -8,16.4 A8,8 0 0 0 8,16.4 C8,9 1.6,6 0,-1 Z");
        static Geometry Fest(Geometry g) { g.Freeze(); return g; }
        const double UMFANG = 2 * PI * 90;

        void BaueKarte(Kn wo)
        {
            var g = karte = Isl.G(wo); Kr(g, 0, 3, 116, "url(#t-schatten)"); Kr(g, 0, 0, 100, "url(#t-s)"); kartePx.Add((Kr(g, 0, 0, 97.6, null, "url(#t-o)"), Je(1.25, .9), Je(1.6, 1)));
            // Karteninneres: einmal klein (wenige kräftige Linien), einmal groß (feine Höhenlinien)
            karteInnen = Isl.G(g); karteInnen.Schnitt = SCHEIBE; Kr(karteInnen, 0, 0, 82, "url(#t-k)"); karteLand = Isl.G(karteInnen); karteBilder = Isl.G(karteInnen); SetzeLand();
            foreach (var (tag, y) in new[] { (false, 66.0), (true, -66) }) { var e = Isl.G(karteBilder); e.Lage(-8, y - 8, 0, .667); e.Fuell = Pi("w"); e.Deck = .85; e.Innen(Zeichen.Wetter("totk", 0, tag)); }
            kartePfeil = Isl.G(karteInnen); var pf = Rand_(Fl(kartePfeil, Weg.Aus("M0,-46 L21,24 L0,11 L-21,24 Z"), "o"), "k2", 4); pf.Attr("stroke-linejoin", "round"); pf.Attr("paint-order", "stroke"); Fl(kartePfeil, Weg.Aus("M0,-46 L0,11 L-21,24 Z"), "w", .4); Li(karteInnen, Bogen(74, -62, -14), "w", 3.4, .09);
            if (Pro) { kartePfeil.Leeren(); Li(kartePfeil, Weg.Aus("M0,0 V-52"), "w", 6); Kr(kartePfeil, 0, 0, 9, "w"); karteLand.Deck = .55; }   // ein ruhiger Zeiger statt des Pfeils
            karteStapel = Isl.G(g);
            // Ring: Tag (Uhr), Fortschritt (Musik), Wärme (Wetter) – beim Wechsel dreht er wie eine Skala weiter
            kartePx.Add((Kr(g, 0, 0, 90, null, "nut"), Je(4.4, 2.6), Je(9.5, 5))); karteTag = Isl.G(g); karteRinge = Isl.G(g); Weg kl = new Weg(), gr = new Weg(); for (int h = 0; h < 24; h++) if (h % 6 == 0) Speiche(85, 95, h * 15, gr); else Speiche(87.5, 92.5, h * 15, kl);
            karteStrich = Li(karteTag, kl, "t2", 1.5, .45, false); karteHaupt = Li(karteTag, gr, "ra", 1.5, .95, false); karteVorbei = Hof(Li(karteTag, RING, "g", 3), 5); karteVorbei.Lage(0, 0, 180); kartePx.Add((karteVorbei, Je(2.5, 1.4), Je(3.4, 1.8))); karteSpitze = Kr(karteTag, 0, 0, 5, "heiss", "g"); kartePx.Add((karteSpitze, .9, 1.6));
            karteNadeln = Isl.G(g); NadelDaten(); karteGreif = Isl.Svg("circle", g, "r", 100); karteGreif.Fuell = Brushes.Transparent;
        }
        void NadelDaten()
        {
            string neu = string.Join(",", D.Termine.Select(t => t.Zeit)); if (neu == nadelKey) return; nadelKey = neu; karteNadeln.Leeren(); nadeln.Clear();
            for (int i = 0; i < D.Termine.Count; i++) { var t = D.Termine[i]; var e = Isl.G(karteNadeln); Rand_(Fl(e, ZEIGER, i > 0 ? "o" : "w"), "k2", 2.4).Attr("paint-order", "stroke"); Kr(e, 0, 16.4, 3.1, "k2"); nadeln.Add((e, Tagwinkel(t.H + t.M / 60.0))); }
        }
        /// <summary>Karteninneres der Welt; beim Wechsel wächst das neue aus der Mitte über das alte.</summary>
        void SetzeLand()
        {
            string w = Welt; var alt = land; if (alt?.Welt == w) return; var g = Isl.G(karteLand); var decke = alt != null ? Kr(g, 0, 0, 82, "k2") : null; land = new LandTeil { Welt = w, G = g, Klein = Isl.G(g), Gross = Isl.G(g) }; Land(w, land.Klein, land.Gross); karteR = -1; if (alt == null) return;
            landLauf?.Stopp(); landLauf = Isl.Lauf(.45, p => g.Lage(0, 0, 0, Max(.001, Sinus(p))), null, 0, () => { while (karteLand.Erstes != g) karteLand.Erstes.Fort(); decke.Fort(); g.Lage(0, 0); });
        }

        void Kreislinien(Kn g, string farbe, double dick, double deck, params (double X, double Y, double R, int S, double Wild)[] l) { foreach (var q in l) { var k = Li(g, Fleck(q.X, q.Y, q.R, q.S, q.Wild), farbe, dick, 1, false); k.StrichDeck = deck; } }
        void Inselchen(Kn g, params (double X, double Y, double R, int S, double St)[] l) { foreach (var (x, y, r, s, st) in l) { Fl(g, Fleck(x + r * .2, y + r * .34, r * .98, s, 1.5, st), "#000", .34); Rand_(Fl(g, Fleck(x, y, r, s, 1.5, st), "insel2"), "ra", 1.1, .85); Fl(g, Fleck(x - r * .1, y - r * .12, r * .58, s, 1.5, st), "insel", .8); } }
        /// <summary>Leuchtender Punkt mit Hof (Lichtwurzel auf der Karte).</summary>
        void Lichthof(Kn g, double x, double y, double r, double kern) { Kr(g, x, y, r, "url(#t-hofk)"); Kr(g, x, y, kern, "heiss", "g", kern * .5); }

        /// <summary>Inneres der Karte: klein = wenige kräftige Formen für die Pille, groß = feine Fassung für die Seiten.</summary>
        void Land(string w, Kn klein, Kn gross)
        {
            if (w == "surface")
            {
                Kreislinien(klein, "g", 3.2, .34, (-34, 26, 48, 3, 1), (-34, 26, 25, 3, 1)); Li(klein, Weg.Aus("M20,-90 C4,-52 46,-34 26,-4 C8,22 40,44 22,92"), "blau", 9, .55, false); var gl = Rand_(Fl(klein, Fleck(48, 28, 25, 34, 1.4), "o"), "o", 3); gl.FuellDeck = .42; Rand_(Fl(klein, Fleck(-44, -36, 22, 21, 1.4), "insel"), "ra", 3, .8);
                double[] r1 = { 66, 55, 44, 34, 24, 14 }, r2 = { 40, 30, 20, 10 }; for (int i = 0; i < 6; i++) Kreislinien(gross, "g", .8, .36, (-34 + i * 1.6, 32 - i * 1.4, r1[i], 3, 1)); for (int i = 0; i < 4; i++) Kreislinien(gross, "g", .8, .3, (52 - i, -46 + i, r2[i], 8, 1));
                Li(gross, Weg.Aus("M14,-86 C0,-52 40,-36 22,-6 C6,20 32,44 18,86"), "blau", 5, .5); Li(gross, Weg.Aus("M-80,-14 C-46,-30 -30,2 -4,-10 S40,-30 82,-16"), "ra", 1.6, .8, false).Muster(3.4, 3.6); gl = Rand_(Fl(gross, Fleck(48, 34, 20, 34, 1.5), "o"), "o", 1.3); gl.FuellDeck = .3; Fl(gross, Fleck(50, 34, 10, 31, 1.5), "o").FuellDeck = .45;
                var z = Zufall(6); var wald = new Weg(); for (int i = 0; i < 26; i++) { double x = -52 + z() * 40, y = -56 + z() * 30; wald.M(x, y).l_(2.6, 5).h(-5.2).Z(); } Fl(gross, wald, "insel", .75); var turm = new Weg(); foreach (var (x, y) in new[] { (-24.0, 40.0), (-50, 18), (34, -52) }) turm.M(x - 4, y + 4).v(-6).M(x, y + 4).v(-9).M(x + 4, y + 4).v(-5); Li(gross, turm, "ra", 2, 1, false); Inselchen(gross, (-6, -60, 7, 5, 1.3));
            }
            else if (w == "depths")
            {
                Li(klein, Weg.Aus("M-42,-34 Q-24,-8 2,-2 T36,26 M2,-2 Q-6,26 -26,44 M44,-48 Q30,-20 2,-2"), "g", 3, .4, false); Fl(klein, Fleck(46, 46, 24, 9, 1.5), "o", .5); foreach (var (x, y, r, k) in new[] { (-42.0, -34.0, 40.0, 9.0), (36, 22, 34, 8), (-28, 46, 30, 7), (44, -48, 26, 6) }) Lichthof(klein, x, y, r, k);
                Kreislinien(gross, "insel", .9, .45, (-20, 20, 62, 3, 1), (-20, 20, 48, 3, 1), (-20, 20, 34, 3, 1), (46, -42, 34, 8, 1), (46, -42, 22, 8, 1)); var gl = Rand_(Fl(gross, Fleck(50, 46, 20, 9, 1.6), "o"), "o", 1, .8); gl.FuellDeck = .4; Fl(gross, Fleck(-50, -66, 13, 12, 1.6), "o", .3);
                Li(gross, Weg.Aus("M-42,-34 Q-24,-8 2,-2 T36,26 M2,-2 Q-6,26 -26,44 M44,-48 Q30,-20 2,-2 M-66,14 Q-34,2 2,-2 M36,26 Q52,40 70,38 M-26,44 Q-30,64 -14,76"), "g", 1.2, .5, false); int i = 0; foreach (var (x, y) in new[] { (-42.0, -34.0), (36, 26), (-26, 44), (44, -48), (2, -2), (-66, 14) }) { Lichthof(gross, x, y, i % 2 == 1 ? 20 : 27, i % 2 == 1 ? 2.6 : 3.4); i++; }
            }
            else if (w == "thunder")
            {
                Kreislinien(klein, "g", 3.4, .34, (-34, 30, 48, 3, 1), (40, -44, 38, 8, 1)); Rand_(Fl(klein, Fleck(-40, -36, 24, 21, 1.6, 1.2), "insel"), "ra", 3); Li(klein, Spirale(1.5, 4, 30, 1), "w", 4, .5).Lage(-30, 38); Fl(klein, BOLZEN, "o").Lage(44, 30, 0, 1.15);
                double[] r1 = { 68, 57, 46, 36, 26, 16 }; for (int i = 0; i < 6; i++) Kreislinien(gross, "g", .8, .34, (-30 + i * 1.6, 34 - i * 1.4, r1[i], 3, 1)); Inselchen(gross, (-44, -40, 19, 21, 1.25), (38, 30, 15, 34, 1.3), (6, -64, 8, 5, 1.3), (-60, 10, 7, 17, 1));
                foreach (var (x, y, r, a) in new[] { (-20.0, 34.0, 24.0, 1.0), (48, -36, 19, 3), (4, 66, 13, 5) }) { Li(gross, Spirale(1.8, 2, r, a), "w", 1.8, .55).Lage(x, y); Li(gross, Weg.Aus(I($"M{F2(x - r * 1.4)},{F2(y + r * .9)} q{F2(r * .5)},{F2(-r * .4)} {F2(r)},0 t{F2(r)},0 t{F2(r * .7)},-2")), "w", 1.4, .4); } Fl(gross, BOLZEN, "o").Lage(52, 8, 0, .52);
            }
            else
            {
                Kreislinien(klein, "g", 3.4, .38, (-34, 30, 50, 3, 1), (-34, 30, 26, 3, 1), (40, -44, 40, 8, 1)); foreach (var (x, y, r, s) in new[] { (-40.0, -34.0, 25.0, 21), (38, 34, 21, 34) }) Rand_(Fl(klein, Fleck(x, y, r, s, 1.6, 1.2), "insel"), "ra", 3, .8);
                double[] r1 = { 70, 59, 48, 38, 29, 20, 11 }, r2 = { 56, 45, 35, 25, 15, 7 }; for (int i = 0; i < 7; i++) Kreislinien(gross, "g", i % 3 != 0 ? .7 : 1.15, .4, (-30 + i * 1.6, 34 - i * 1.4, r1[i], 3, 1)); for (int i = 0; i < 6; i++) Kreislinien(gross, "g", i % 3 != 0 ? .7 : 1.15, .36, (48 - i * 1.2, -44 + i, r2[i], 8, 1.1)); Inselchen(gross, (-44, -36, 21, 21, 1.25), (-12, -58, 9, 5, 1.3), (40, 36, 16, 34, 1.3), (12, 58, 9, 12, 1.4), (-62, 4, 7, 17, 1));
            }
        }
        /// <summary>Landkarte als Instrument: kräftiger gefüllt, mit Weg, Ziel und Windrose.</summary>
        Action<double> Weltkarte(Kn g, string w)
        {
            Kr(g, 0, 0, 82, "k1"); if (w == "surface") { Rand_(Fl(g, Fleck(-20, 14, 76, 3, 1.5), "insel2"), "ra", 1.4, .7); Fl(g, Fleck(-34, 28, 42, 3, 1.2), "insel", .35); } else if (w == "depths") Kr(g, 0, 0, 82, "#000").Deck = .45; else for (int i = 0; i < 7; i++) Li(g, Weg.Aus(I($"M-86,{-66 + i * 23} q14,-9 28,0 t28,0 t28,0 t28,0 t28,0 t28,0")), "w", 2.2, .11);
            Kn klein = Isl.G(g), gross = Isl.G(g), zier = Isl.G(g); gross.Lage(0, 0, -28, 1.08); Land(w, klein, gross); Li(zier, Weg.Aus("M-52,30 C-30,46 -16,8 6,14 S30,-18 46,-22"), "w", 2.4).Muster(1, 6); Rand_(Fl(zier, Weg.Aus("M46,-22 C44.6,-28 38,-31 38,-38 A8,8 0 0 1 54,-38 C54,-31 47.4,-28 46,-22 Z"), "o"), "k2", 2).Attr("paint-order", "stroke"); Kr(zier, 46, -38, 2.8, "k2"); Kr(zier, -52, 30, 3.6, null, "w", 2);
            Rand_(Fl(zier, Weg.Aus("M0,-15 L3.6,-3.6 L15,0 L3.6,3.6 L0,15 L-3.6,3.6 L-15,0 L-3.6,-3.6 Z"), "ra"), "k2", 1.6).Attr("paint-order", "stroke").Lage(-6, 60, 0, .95); return G => { klein.Deck = 1 - G * 1.8; gross.Deck = zier.Deck = G * 1.8 - .35; };
        }

        void ZeigeKarte()
        {
            double r = Max(4, kr.V), s = r / 100, G = R.Stueck(r, 26, 56), auf = 0; foreach (var i in instrumente) auf = Max(auf, i.Auf.V); double tag = Klemm(1 - auf); karte.Lage(kx.V, ky.V, 0, s);
            if (karteR != r)
            {
                karteR = r; foreach (var (e, a, b) in kartePx) e.Dick = Misch(a, b, G) / s; foreach (var i in instrumente) foreach (var (e, a, b) in i.Px) e.Dick = Misch(a, b, G) / s;
                double gr = G * 1.8 - .35; land.Klein.Deck = 1 - G * 1.8; land.Gross.Deck = gr; karteBilder.Deck = gr; karteStrich.Deck = .45 * G; karteSpitze.Rund = Misch(1.9, 3.4, G) / s; karteHaupt.Dick = Misch(1, 1.6, G) / s;
            }
            bool plus = rand?.An == true; karteBilder.An = !plus; double st = D.Stunde; kartePfeil.Lage(0, 0, F2(Pfeilwinkel(st) + rueck), Misch(1.02, .46, G)); double jetzt = ((st / 24 + rueck / 360) % 1 + 1) % 1; karteTag.An = !plus && tag > .01; karteTag.Deck = tag; karteTag.Lage(0, 0, (1 - tag) * 90);
            if (tag > .01) { karteVorbei.Muster(Max(.01, F2(UMFANG * jetzt)), UMFANG); double a = (jetzt * 360 + 90) * GRAD; karteSpitze.Lage(F2(Cos(a) * 90), F2(Sin(a) * 90)); }
            foreach (var (e, w) in nadeln) { e.An = !plus && tag > .02; if (e.An) { double a = (w - 90) * GRAD, q = Misch(96, 88, G) + (1 - tag) * 30; e.Lage(Cos(a) * q, Sin(a) * q, w, Misch(1.35, 1, G) * tag); } }
            karteInnen.An = tag > .005;
            // Fertig zugedeckte oder ganz eingefahrene Instrumente werden abgebaut
            if (instrumente.Count > 0)
            {
                var oben = instrumente[instrumente.Count - 1]; foreach (var i in instrumente.ToArray()) if (i.Auf.Z == 0 && i.Auf.V < .01 || i != oben && oben.Auf.Z == 1 && oben.Auf.V > .995) { Loese(i); instrumente.Remove(i); }
                for (int n = 0; n < instrumente.Count; n++) { var i = instrumente[n]; double q = Klemm(i.Auf.V), zu = n == instrumente.Count - 1 ? q : q * (1 - Klemm(oben.Auf.V)); i.G.Lage(0, 0, 0, Max(.001, q)); i.R.Deck = zu; i.R.Lage(0, 0, F2((zu - 1) * 90)); i.Male(Isl.T, q, G); }
            }
        }

        // ================= Instrumente der Karte =================
        // Die Karte trägt immer genau ein Instrument. Ein neues wächst aus der Mitte über das alte, sein Ring dreht wie eine Skala an seinen Platz.
        sealed class Instr { public string Key, Form, Plan; public Haupt H; public Seite S; public ImageSource Bild; public Kn G, R; public Feder Auf, Wert; public readonly List<(Kn E, double Klein, double Gross)> Px = new List<(Kn, double, double)>(); public Action<double, double, double> Male; public double Winkel, War = -1; }
        static readonly Dictionary<string, string> FORM = F("sound:rad brightness:strahl battery:zellen bluetooth:zellen system:tacho ci:tacho downloads:fuell timer:ablauf focus:ablauf countdown:ablauf teams:ablauf calendar:kalender freedays:kalender worldclock:globus todo:felder player:musik claude:spirale prompter:felder widgets:zellen");
        /// <summary>Welches Instrument gehört zum Zustand? null = die Karte selbst.</summary>
        Instr InstrumentVon(string z, Seite s)
        {
            Instr N(string key, string form, Haupt h = null, ImageSource b = null) => new Instr { Key = key, Form = form, H = h ?? new Haupt(), S = s, Bild = b }; bool wetter = HatWetter(D); string art = Insel.Art(z);
            if (art == "seite") { if (s == null) return null; string form = FORM.TryGetValue(s.Key, out var f) ? f : "zeichen"; return N(z, form, s.Haupt); }
            if (art is "musik" or "musikm") return N("musik", "musik", null, D.Musik?.Bild); if (art == "wetter" && wetter) return N("wetter", "wetter");
            if (art == "mehr" || art == "laden" && !D.Laden.Akku) return N("laden:" + D.Laden.Z, "lauf", new Haupt { Wert = D.Laden.Wert, Text = D.Laden.Text, Z = D.Laden.Z }, D.Laden.Bild);
            switch (Wahl.Karte)
            {
                case "musik": return D.Musik == null ? null : N("musik", "musik", null, D.Musik.Bild);
                case "wetter": return wetter ? N("wetter", "wetter") : null;
                case "tag" when art == "ruhe" && HatTag && wetter: return N("wetter", "wetter");   // die Tageslinie hat den Platz vom Wetterband
                case "akku": return D.HatAkku ? N("k:akku", "zellen", new Haupt { Wert = D.Akku / 100.0, Text = D.Akku + " %", Unter = "Akku", Z = "akku" }) : null;
                case "timer": return D.Timer == null ? null : N("k:timer", "ablauf", new Haupt { Wert = D.Timer.Wert, Text = D.Timer.Text, Unter = D.Timer.Unter == "" ? "läuft" : D.Timer.Unter, Z = D.Timer.Z ?? "uhr" });
                case "system": return D.System == null ? null : N("k:system", "tacho", new Haupt { Wert = D.System.Wert, Text = D.System.Text, Unter = D.System.Unter == "" ? "Prozessor" : D.System.Unter, Z = D.System.Z ?? "chip" });
                case "welt": return N("k:welt:" + Welt, "welt");
                default: return null;
            }
        }
        static int Nr(object o) => o == null ? 0 : RuntimeHelpers.GetHashCode(o);
        /// <summary>Was am Instrument fest gezeichnet ist; ändert sich das, wird es an Ort und Stelle neu gebaut.</summary>
        string PlanVon(Instr i) => i.Form switch { "wetter" => I($"{D.Wetter.Code}{D.Wetter.Tag}{D.Wetter.Grad}/{D.Wetter.Min}/{D.Wetter.Max}"), "musik" => Nr(i.Bild) + i.H.Z, "lauf" => i.H.Z + Nr(i.Bild), "kalender" => D.Jetzt.ToString("yyyyMMdd") + i.H.Z + string.Join(",", MonatPunkte(i.S)), "felder" => i.H.Z + Felder(i.H).N, _ => i.H.Z };

        void SetzeInstrument(Instr neu, bool sofort = false)
        {
            string key = neu?.Key ?? "tag"; var da = instrumente.FirstOrDefault(i => i.Key == key);
            if (da != null) { da.H = neu.H; da.S = neu.S; da.Bild = neu.Bild; da.Wert.Ziel(Klemm(neu.H.Wert ?? 0)); if (PlanVon(da) != da.Plan) BaueInstrument(da); }
            if (instrument == key) return; instrument = key; if (neu == null) { foreach (var i in instrumente) i.Auf.Ziel(0); return; }
            if (da != null) { int wo = instrumente.IndexOf(da); for (int i = 0; i < instrumente.Count; i++) instrumente[i].Auf.Ziel(i > wo ? 0 : 1); return; }
            neu.Auf = Leihe(0, .5, 1); neu.Wert = Leihe(Klemm(neu.H.Wert ?? 0), .3, 1); BaueInstrument(neu); if (sofort) neu.Auf.Setze(1); else neu.Auf.Ziel(1); instrumente.Add(neu);
        }
        void BaueInstrument(Instr i)
        {
            if (i.G == null) { i.G = Isl.G(karteStapel); i.R = Isl.G(karteRinge); } else { i.G.Leeren(); i.R.Leeren(); i.Px.Clear(); } i.Plan = PlanVon(i); Kr(i.G, 0, 0, 82, "url(#t-k)"); karteR = -1;
            i.Male = i.Form switch { "musik" => IMusik(i), "wetter" => IWetter(i), "rad" => IRad(i), "strahl" => IStrahl(i), "zellen" => IZellen(i), "tacho" => ITacho(i), "fuell" => IFuell(i), "ablauf" => IAblauf(i), "kalender" => IKalender(i), "globus" => IGlobus(i), "felder" => IFelder(i), "spirale" => ISpirale(i), "welt" => IWelt(i), "lauf" => ILauf(i), _ => IZeichen(i) };
        }
        void Loese(Instr i) { i.G.Fort(); i.R.Fort(); Zurueck(i.Auf); Zurueck(i.Wert); }

        /// <summary>Bogen auf dem Ring: gibt fn(p) zurück, die ihn bis p füllt.</summary>
        Action<double> Ringbogen(Instr i, double von, double spanne, double klein, double gross, string farbe = "g") { var e = Hof(Li(i.R, RING, farbe, 3), 5, farbe); e.Lage(0, 0, von); i.Px.Add((e, klein * Je(1, .6), gross * Je(1, .55))); return p => { e.An = p > .002; if (e.An) e.Muster(F2(UMFANG * spanne / 360 * Klemm(p)), UMFANG); }; }
        /// <summary>n gleiche Teile, von denen die ersten v leuchten; das letzte halbe leuchtet halb.</summary>
        sealed class Leuchten
        {
            readonly Kn voll, halb; readonly int n; readonly Action<Weg, int> teil; int war = -1; public Leuchten(Kn voll, Kn halb, int n, Action<Weg, int> teil) { this.voll = voll; this.halb = halb; this.n = n; this.teil = teil; }
            public void Setze(double v)
            {
                v = Klemm(v, 0, n); int k = (int)Floor(v + 1e-6); double rest = Klemm(v - k);
                if (k != war) { war = k; voll.An = k > 0; if (k > 0) { var w = new Weg(); for (int j = 0; j < k; j++) teil(w, j); voll.D = w; } if (halb != null && k < n) { var w = new Weg(); teil(w, k); halb.D = w; } } if (halb != null) { halb.An = k < n && rest > .004; halb.Deck = rest; }
            }
        }
        static Weg Alle(int n, Action<Weg, int> teil) { var w = new Weg(); for (int j = 0; j < n; j++) teil(w, j); return w; }
        static string Kurz(string s, int n) => s == null ? "" : s.Length > n ? s.Substring(0, n - 1).TrimEnd() + "…" : s;

        /// <summary>Zeichen, Zahl und Zeile darunter. In der kleinen Karte bleibt nur die Zahl, dafür größer. Gibt fn(G, anderer Text) zurück.</summary>
        Action<double, string> Beschrifte(Instr i, double gr = 38, double y = 14, double zy = -36, double zg = 30, double uy = 36, double ug = 14)
        {
            var z = zg > 0 ? Zeichne(i.G, i.H.Z, 0, zy, zg, i.S != null || i.Key.StartsWith("k:") ? "g" : "w", 2.4) : null; var a = Isl.G(i.G); var e = Tx(a, 0, 0, "", gr, "w"); var u = Tx(i.G, 0, uy, "", ug, "t2", TEXT); double px = gr, kl = 1; string war = null, unter = null;
            return (G, neu) =>
            {
                string s = Kurz(neu ?? i.H.Text, 14); if (s != war) { war = s; double l = Max(1, s.Length) * .55; px = Min(gr, 118 / l); kl = Min(44, 104 / l) / px; e.Gr = px; e.Text = s; }
                if (i.H.Unter != unter) { unter = i.H.Unter ?? ""; var t = Kurz(unter, 22); u.Gr = Min(ug, 128 / (Max(1, t.Length) * .54)); u.Text = t; }
                a.Lage(0, Misch(kl * px * .35, y, G), 0, Misch(kl, 1, G)); double o = G * 2 - 1; if (z != null) z.Deck = o; u.Deck = o;
            };
        }
        /// <summary>Prozentzahlen laufen beim Ziehen mit, alles andere steht wie geliefert.</summary>
        static string Mitlaufend(Instr i) => i.Wert.Ruht || i.H.Text == null || !i.H.Text.EndsWith("%") ? null : Round(Klemm(i.Wert.V) * 100) + " %";

        Action<double, double, double> IMusik(Instr i)
        {
            bool h = i.S != null; var rille = Isl.G(i.G); Kr(rille, 0, 0, 82, "k2"); int j = 0; foreach (double v in new[] { 82.0, 74, 66, 58, 50, 42 }) Kr(rille, 0, 0, v - 3, null, "ra", j++ % 2 == 1 ? 1.2 : 2.2, .26); bool bild = !h && i.Bild != null; double m = h ? 45 : bild ? 46 : 27;
            for (j = 0; j < 3; j++) Li(rille, Spirale(h ? .5 : .62, m + 1, 78, j * 2.094, .8), "g", h ? 3 : 5, .85); Kr(rille, 0, 0, m, "s2", "ra", h ? 2 : 4); if (bild) Rundbild(rille, i.Bild, 0, 0, m - 3); else if (!h) Li(rille, Spirale(1.6, 3, 18), "o", 4);
            var wort = h ? Beschrifte(i, 34, 8, -36, 0, 26) : null; var lauf = Ringbogen(i, 0, 360, 2.6, 4.4);
            return (t, q, G) => { var mu = i.S?.Bloecke.OfType<PlayerTeil>().FirstOrDefault()?.M ?? D.Musik; if (i.War < 0) i.Winkel = t * 40; else if (mu?.Spielt == true) i.Winkel += (t - i.War) * 40; i.War = t; rille.Lage(0, 0, F2(i.Winkel % 360)); lauf((h ? i.H.Wert ?? mu?.Pos ?? 0 : D.Musik?.Pos ?? 0) * q); wort?.Invoke(G, null); };
        }
        Action<double, double, double> IWetter(Instr i)
        {
            var W = D.Wetter; Li(i.G, Spirale(2.3, 34, 80, 2.2), "g", 1, .16, false); var w = Isl.G(i.G); w.Lage(-24, -55, 0, 2); w.Fuell = Pi("w"); w.Innen(WetterText(W.Code, W.Tag, "k2")); var gz = Isl.G(i.G); Tx(gz, 5, 0, W.Grad + "°", 41, "w"); gz.Lage(0, 32); var u = Tx(i.G, 1, 55, W.Min + "° bis " + W.Max + "°", 14.5, "t2", ZAHL, 400);
            i.Px.Add((Li(i.R, Bogen(90, -135, 135), "url(#t-w)", 4), Je(3, 1.5), Je(6, 3))); var z = Fl(i.R, Weg.Aus("M0,-84 L-7.5,-67 Q0,-71 7.5,-67 Z"), "w"); foreach (int v in new[] { W.Min, W.Max }) Li(i.R, Speiche(85, 95, Waerme(v)), "s3", 2.4, 1, false); return (t, q, G) => { z.Lage(0, 0, F2(Misch(-135, Waerme(W.Grad), q))); u.Deck = G * 2 - 1; if (!Pro) return; w.Deck = G * 1.6 - .3; gz.Lage(-3 * (1 - G), Misch(27, 32, G), 0, Misch(W.Grad is > -10 and < 100 ? 1.85 : 1.5, 1, G)); };   // in der Pille nur die Zahl, dafür groß
        }
        /// <summary>Lautstärke-Rad: gekerbter Drehknopf, außen Striche, die mit dem Wert angehen.</summary>
        Action<double, double, double> IRad(Instr i)
        {
            const int n = 28; Action<Weg, int> st = (w, j) => Speiche(74, 81, -135 + 270.0 * j / (n - 1), w); Li(i.G, Alle(n, st), "g", 3, .18); var an = new Leuchten(Li(i.G, null, "g", 3), null, n, st); var knopf = Isl.G(i.G); Kr(knopf, 0, 0, 66, "url(#t-s)", "ra", 2); Li(knopf, Alle(24, (w, j) => Speiche(59, 63.5, j * 15, w)), "ra2", 1.8, 1, false); Fl(knopf, Weg.Aus("M0,-63 L-7,-50 Q0,-53.5 7,-50 Z"), "o");
            var wort = Beschrifte(i, 34, 14); var lauf = Ringbogen(i, -135, 270, 2.6, 4.4); return (t, q, G) => { double v = i.Wert.V * q; an.Setze(v <= .0005 ? i.Wert.V > 0 ? 1 : 0 : Floor((v + .001) * (n - 1)) + 1); knopf.Lage(0, 0, F2(-135 + 270 * v)); lauf(v); wort(G, Mitlaufend(i)); };
        }
        /// <summary>Sonne aus Punkten: je heller, desto mehr Strahlen brennen.</summary>
        Action<double, double, double> IStrahl(Instr i)
        {
            const int n = 16; Action<Weg, int> st = (w, j) => Speiche(60, j % 2 == 1 ? 72 : 77, j * 360.0 / n, w); Li(i.G, Alle(n, st), "g", 6, .16); var an = new Leuchten(Li(i.G, null, "g", 6), Li(i.G, null, "g", 6), n, st); Kr(i.G, 0, 0, 50, "kapsel", "ra", 1.8);
            var wort = Beschrifte(i, 29, 12, -27, 21, 28, 12.6); var lauf = Ringbogen(i, 0, 360, 2.6, 4.4); return (t, q, G) => { double v = i.Wert.V * q; an.Setze(v * n); lauf(v); wort(G, Mitlaufend(i)); };
        }
        /// <summary>Energie-Vorrat: zwölf Zellen im Kreis.</summary>
        Action<double, double, double> IZellen(Instr i)
        {
            const int n = 12; var z = new Kn[n]; for (int j = 0; j < n; j++) { var e = Isl.G(i.G); e.Lage(0, 0, j * 30 + 15); Rand_(Re(e, -9.5, -80, 19, 23, 6, "nut"), "ra", 1.5, .85); z[j] = Hof(Re(e, -6.2, -76.8, 12.4, 16.6, 3.6, "g"), 4); }
            var wort = Beschrifte(i, 32, 11, -26, 26, 30, 13); var lauf = Ringbogen(i, 0, 360, 2.6, 3.4); return (t, q, G) => { double v = i.Wert.V * q * n; for (int j = 0; j < n; j++) { double p = F2(16.6 * Klemm(v - j)); z[j].An = p > .8; if (p > .8) { z[j].H = p; z[j].Y = -60.2 - p; } } lauf(i.Wert.V * q); wort(G, null); };
        }
        /// <summary>Zeiger-Anzeige mit Skala.</summary>
        Action<double, double, double> ITacho(Instr i)
        {
            const int n = 22; string Farbe_(int j) => j > n * .78 ? "rot" : j > n * .55 ? "o" : "g"; Kn St(int j, double deck) => Li(i.G, Speiche(j % 3 != 0 ? 73 : 69, 80, -135 + 270.0 * j / (n - 1)), Farbe_(j), 3.4, deck); var st = Enumerable.Range(0, n).Select(j => St(j, .2)).ToArray();
            var nadel = Fl(i.G, Weg.Aus("M0,-66 L-6.5,-48 Q0,-51.5 6.5,-48 Z"), "o"); Li(i.G, Spirale(1.6, 8, 44, 1), "g", 1.2, .16, false); var wort = Beschrifte(i, 36, 13); var lauf = Ringbogen(i, -135, 270, 2.6, 4.4);
            return (t, q, G) => { double v = Klemm((i.Wert.V + (i.H.Wert.HasValue ? .012 * Sin(t * 1.7) + .008 * Sin(t * 2.9) : 0)) * q); for (int j = 0; j < n; j++) st[j].Deck = j / (n - 1.0) <= v ? 1 : .2; nadel.Lage(0, 0, F2(-135 + 270 * v)); lauf(v); wort(G, null); };
        }
        /// <summary>Füllstand: Die Scheibe läuft mit Energie voll.</summary>
        Action<double, double, double> IFuell(Instr i)
        {
            var c = Isl.G(i.G); c.Schnitt = SCHEIBE; var hinten = Fl(c, null, "g2", .35); var vorn = Rand_(Fl(c, null, "g3"), "g", 2.4); var perlen = Enumerable.Range(0, 5).Select(_ => Kr(c, 0, 0, 2.4, "g")).ToArray(); var wort = Beschrifte(i, 38, 13); var lauf = Ringbogen(i, 0, 360, 2.6, 4.4);
            static Weg Welle(double y, double t, double f) { var d = new Weg().M(-90, 90); for (int x = -90; x <= 90; x += 12) d.L(x, y + 3.2 * Sin(x * .05 + t * 2 + f) + 1.6 * Sin(x * .09 - t * 1.5)); return d.L(90, 90).Z(); }
            return (t, q, G) => { double y = 82 - 164 * i.Wert.V * q; hinten.D = Welle(y - 5, -t, 2); vorn.D = Welle(y, t, 0); for (int j = 0; j < 5; j++) { double s = (t * .22 + j * .21) % 1; perlen[j].Lage(F2(-52 + j * 26 + 4 * Sin(t * 2 + j)), F2(Misch(80, y + 8, s))); perlen[j].Deck = .55 * Sin(PI * s) * q; } lauf(i.Wert.V * q); wort(G, null); };
        }
        /// <summary>Ablaufende Zeit: 60 Striche, der Ring wird kürzer, der Zeiger wandert zurück.</summary>
        Action<double, double, double> IAblauf(Instr i)
        {
            Action<Weg, int> fein = (w, j) => { if (j % 5 != 0) Speiche(76, 81, j * 6, w); }, dick = (w, j) => { if (j % 5 == 0) Speiche(71, 81, j * 6, w); }; Li(i.G, Alle(60, fein), "g", 1.6, .22); Li(i.G, Alle(60, dick), "g", 3, .22); Leuchten a = new Leuchten(Li(i.G, null, "g", 1.6, .94), null, 60, fein), b = new Leuchten(Li(i.G, null, "g", 3, .94), null, 60, dick);
            var zeiger = Fl(i.G, Weg.Aus("M0,-69 L-7,-54 Q0,-58 7,-54 Z"), "o"); var wort = Beschrifte(i, 38, 14); var lauf = Ringbogen(i, 0, 360, 2.6, 4.4); return (t, q, G) => { double v = i.Wert.V * q, k = v < .0005 ? 0 : Floor(v * 60) + 1; a.Setze(k); b.Setze(k); zeiger.Lage(0, 0, F2(360 * v)); lauf(v); wort(G, null); };
        }
        List<int> punkte = new List<int>();
        List<int> MonatPunkte(Seite s) { var m = s?.Bloecke.OfType<Monat>().FirstOrDefault(); if (m != null && m.Tag > 0) punkte = m.Punkte; return punkte; }
        /// <summary>Kalenderscheibe: ein Punkt je Tag, heute leuchtet, Termine sind farbig.</summary>
        Action<double, double, double> IKalender(Instr i)
        {
            int n = DateTime.DaysInMonth(D.Jetzt.Year, D.Jetzt.Month), tag = D.Jetzt.Day; var pkt = MonatPunkte(i.S); for (int j = 1; j <= n; j++) { bool heute = j == tag, ist = pkt.Contains(j); double a = ((j - tag) * 360.0 / n - 90) * GRAD; var e = Kr(i.G, Cos(a) * 71, Sin(a) * 71, heute ? 6.4 : ist ? 4 : 2.6, heute ? "g" : ist ? "o" : "t2"); if (!heute && !ist) e.Deck = j < tag ? .28 : .6; if (heute) Hof(e, 5); }
            Fl(i.G, Weg.Aus("M0,-60 L-5,-52 H5 Z"), "w"); var wort = Beschrifte(i, 34, 14, -31, 26, 35); var lauf = Ringbogen(i, 0, 360, 2.6, 4.4); return (t, q, G) => { lauf((i.H.Wert.HasValue ? i.Wert.V : 1) * q); wort(G, null); };
        }
        /// <summary>Erdkugel, die sich langsam dreht; der Ring ist der Tag.</summary>
        Action<double, double, double> IGlobus(Instr i)
        {
            var kugel = Isl.G(i.G); kugel.Schnitt = SCHEIBE; var laengen = new Kn[6]; for (int j = 0; j < 6; j++) { var e = Isl.Svg("ellipse", kugel); e.Ry = 80; e.Fuell = null; e.Strich = Pi("g"); e.Dick = 1.3; e.Deck = .34; laengen[j] = e; } var br = new Weg(); foreach (double y in new[] { -52.0, -27, 0, 27, 52 }) { double b = Sqrt(6400 - y * y); br.M(-b, y).H(b); } Li(kugel, br, "g", 1.3, .34, false); Fl(kugel, Weg.Aus("M0,-84 A84,84 0 0 0 0,84 A120,120 0 0 1 0,-84 Z"), "#000", .4); Re(i.G, -58, -20, 116, 62, 18, "k2").Deck = .82;
            var wort = Beschrifte(i, 36, 12, -40, 26, 32); var lauf = Ringbogen(i, 180, 360, 2.6, 4.4); return (t, q, G) => { for (int j = 0; j < 6; j++) laengen[j].Rx = F2(80 * Abs(Cos(t * .16 + j * PI / 6))); lauf(D.Stunde / 24 * q); wort(G, null); };
        }
        static (int N, double Voll) Felder(Haupt h) { var t = (h.Text ?? "").Split('/'); if (t.Length == 2 && int.TryParse(t[0].Trim(), out int a) && int.TryParse(t[1].Trim(), out int b) && b > 0) return b <= 24 ? (b, a) : (24, 24.0 * a / b); return (10, 10 * (h.Wert ?? 0)); }
        /// <summary>Ein Feld je Aufgabe oder Abschnitt.</summary>
        Action<double, double, double> IFelder(Instr i)
        {
            int n = Felder(i.H).N; double l = 360.0 / n, lu = Min(5, l * .22); Action<Weg, int> f = (w, j) => { if (n == 1) { Bogen(72, 5, 355, w); return; } Bogen(72, j * l + lu, (j + 1) * l - lu, w); }; Li(i.G, Alle(n, f), "nut", 13); Li(i.G, Alle(n, f), "g", 7, .14); var an = new Leuchten(Li(i.G, null, "g", 7), Li(i.G, null, "g", 7), n, f); double war = -1; Feder v = i.Wert;
            var wort = Beschrifte(i, 34, 13, -30, 26, 33); var lauf = Ringbogen(i, 0, 360, 2.6, 3.4); return (t, q, G) => { double ziel = Felder(i.H).Voll / n; if (ziel != war) { if (war < 0) v.Setze(ziel); else v.Ziel(ziel); war = ziel; } an.Setze(v.V * n * q); lauf(v.V * q); wort(G, null); };
        }
        /// <summary>Claude arbeitet: Die Spirale windet sich langsam auf.</summary>
        Action<double, double, double> ISpirale(Instr i)
        {
            var d = Spirale(3.4, 24, 78, 0, .9); double L = new Wegtafel(d, false).Length; var dreh = Isl.G(i.G); Li(dreh, d, "ra2", 3, .55); var e = Li(dreh, d, "o", 3.6); Kr(i.G, 0, 0, 44, "k2").Deck = .86; var wort = Beschrifte(i, 31, 9, -36, 0, 27); var lauf = Ringbogen(i, 0, 360, 2.6, 4.4);
            return (t, q, G) => { dreh.Lage(0, 0, F2(-t * 14 % 360)); e.Muster(Max(.01, F2(L * Klemm(.35 + .65 * i.Wert.V + .06 * Sin(t * 1.4)) * q)), L * 2); lauf(i.Wert.V * q); wort(G, null); };
        }
        /// <summary>Seiten ohne Zahl: großes Zeichen vor einer Gravur, die sich langsam dreht.</summary>
        Action<double, double, double> IZeichen(Instr i)
        {
            var dreh = Isl.G(i.G); for (int j = 0; j < 4; j++) Li(dreh, Spirale(.42, 54, 79, j * PI / 2, 1.2), "ra", 1.8, .5); Kr(i.G, 0, 0, 50, null, "ra2", 1.2, .8); for (int j = 0; j < 8; j++) Fl(i.R, Weg.Aus("M0,-96 L4.4,-90 L0,-84 L-4.4,-90 Z"), j % 2 == 1 ? "ra2" : "g").Lage(0, 0, j * 45);
            var wort = Beschrifte(i, 34, 21, -29, 32, 39); return (t, q, G) => { dreh.Lage(0, 0, F2(t * 9 % 360)); wort(G, null); };
        }
        /// <summary>Landkarte der Welt, frei erfunden.</summary>
        Action<double, double, double> IWelt(Instr i) { var l = Isl.G(i.G); l.Schnitt = SCHEIBE; var bild = Weltkarte(l, Welt); for (int j = 0; j < 4; j++) Fl(i.R, Weg.Aus("M0,-97 L6,-90 L0,-83 L-6,-90 Z"), j > 0 ? "ra" : "o").Lage(0, 0, j * 90); return (t, q, G) => bild(G); }
        /// <summary>Was gerade läuft, in der kleinen Karte: Zeichen in der Mitte, Fortschritt außen; ohne Wert wandert ein Stück im Kreis.</summary>
        Action<double, double, double> ILauf(Instr i)
        {
            Kr(i.G, 0, 0, 82, "k2"); var dreh = Isl.G(i.G); for (int j = 0; j < 3; j++) Li(dreh, Spirale(.5, 56, 80, j * 2.094, 1), "ra", 3, .5); Kr(i.G, 0, 0, 52, "kapsel", "ra", 3); Kn sp = null; if (i.Bild != null) Rundbild(i.G, i.Bild, 0, 0, 48); else if (i.H.Z == "claude") sp = Li(i.G, Spirale(2.1, 4, 33, 0, .9), "o", 8); else Zeichne(i.G, i.H.Z, 0, 0, 62, "g", 6);
            var lauf = Ringbogen(i, 0, 360, 2.6, 4.4); return (t, q, G) => { dreh.Lage(0, 0, F2(t * 30 % 360)); sp?.Lage(0, 0, F2(t * 70 % 360)); lauf((i.H.Wert.HasValue ? i.Wert.V : .22) * q); if (!i.H.Wert.HasValue) i.R.Lage(0, 0, F2(t * 160 % 360)); };
        }

        // ================= Licht am Rand =================
        /// <summary>Ein zäher Faden aus Energie mit Goldkern. Das Ende zieht sich nach vorne zusammen, am Kopf bleibt ein kleiner Funke.</summary>
        public override Lauf Licht(LichtWunsch w)
        {
            double stark = Klemm(Sqrt(w.Menge), .7, 1.4); int zahl = (int)Round(Klemm(8 * w.Menge, 4, 16)); var g = Isl.G(Isl.LichtBlatt); Brush a = new SolidColorBrush(w.A), b = new SolidColorBrush(w.B); a.Freeze(); b.Freeze(); Kn haut = Fl(g, null, "g"), kern = Fl(g, null, "o"), kopf = Kr(g, 0, 0, 1.9, "heiss"), funke = Isl.G(g); haut.Fuell = a; kern.Fuell = b; haut.Schein(a, 4); funke.Schein(a, 3);
            var strahlen = Enumerable.Range(0, zahl).Select(i => { var s = Kr(funke, 0, 0, 1.5, "heiss"); if (i % 2 == 1) s.Fuell = b; return s; }).ToArray(); const double dauer = 1.85, nach = .5, ganz = 2.5; const int n = 56; Wegtafel tafel = null; string form = ""; var pkt = new (double X, double Y, double Dx, double Dy)[n + 1];
            return Isl.Lauf(ganz / w.Tempo, p =>
            {
                double t = p * ganz; string gestalt = string.Join(",", new[] { Isl.W.V, Isl.H.V, Isl.R_.V, kx.V, ky.V, kr.V }.Select(v => (int)Round(v * 1.5))); if (gestalt != form) { form = gestalt; tafel = new Wegtafel(Umriss(1.4), true); } double u = tafel.Length;
                // eine Runde und dann bis zur Stelle „jetzt“ am Rand der Karte
                double R1 = kr.V + 1.4, a0 = Asin(Klemm((ky.V + 1.4) / R1)), bis = u + kx.V - Sqrt(Max(0, R1 * R1 - (ky.V + 1.4) * (ky.V + 1.4))) + (Pfeilwinkel(D.Stunde) * GRAD + PI / 2 - a0) * R1, vorn = bis * Sinus(t / dauer);
                double hinten = w.Alt ? Max(0, vorn - u * .42) : Max(vorn - u * .5, bis * Pow(Sinus((t - nach) / (dauer - nach + .16)), 1.15)), L = vorn - hinten; bool an = L > .8 && (w.Alt || t < dauer + .16); haut.An = kern.An = kopf.An = an; if (w.Alt) g.Deck = 1 - Weich(R.Stueck(t, 1, ganz - .3));
                if (an)
                {
                    double dick = stark * (1 + .5 * Klemm(1 - L / (u * .22)) * Klemm(t / .5)); for (int i = 0; i <= n; i++) pkt[i] = tafel.At(hinten + L * i / n);
                    Weg Bahn(double f)
                    {
                        var hin = new Point[n + 1]; var her = new Point[n + 1];
                        for (int i = 0; i <= n; i++)
                        {
                            double s = i / (double)n, ss = hinten + L * s; var v = pkt[Max(0, i - 1)]; var z = pkt[Min(n, i + 1)]; double l = Sqrt((z.X - v.X) * (z.X - v.X) + (z.Y - v.Y) * (z.Y - v.Y)); if (l == 0) l = 1; double nx = -(z.Y - v.Y) / l, ny = (z.X - v.X) / l;
                            double perle = .55 * Sin(ss * .075 - t * 5) * Klemm(s * 4) * Klemm((1 - s) * 5), q = (.25 + 1.75 * Pow(s, .8) + perle) * f * dick * Min(1, (1 - s) * 14 + .35), ab = .9 * Sin(ss * .05 + t * 6) * (1 - s), x = pkt[i].X + nx * ab, y = pkt[i].Y + ny * ab; hin[i] = new Point(x + nx * q, y + ny * q); her[n - i] = new Point(x - nx * q, y - ny * q);
                        }
                        return new Weg().Zug(hin).Zug(her, false).Z();
                    }
                    haut.D = Bahn(1); kern.D = Bahn(.42); kopf.Lage(pkt[n].X, pkt[n].Y, 0, dick); haut.Deck = t / .15;
                }
                double fz = R.Stueck(t, dauer + .06, ganz); funke.An = !w.Alt && fz > 0 && fz < 1; if (funke.An) { var e = tafel.At(bis); for (int i = 0; i < zahl; i++) { double q = i * 2 * PI / zahl, r = 3 + 9 * stark * Aus(fz) * (i % 2 == 1 ? .8 : 1); strahlen[i].Lage(e.X + Cos(q) * r, e.Y + Sin(q) * r, 0, Max(.01, 1 - fz)); } }
            }, null, 0, g.Fort);
        }

        // ================= Zusatzstück =================
        /// <summary>Kleines Brett neben der Seite (für die Katzen): dunkle Platte mit Gravur, Goldrand und einer Lichtleiste, wie ein Stück vom Purah Pad.</summary>
        public override void Nebenform(Kn k, double w, double h, double r)
        {
            r = Min(r, Min(w, h) / 2); var schatten = Isl.El(I($"width:{w}px;height:{h}px;border-radius:{r}px;background:#000"), k); schatten.Schein(Isl.Pinsel("rgba(0,0,0,.34)"), 7, 0, 4);
            Isl.El(I($"width:{w}px;height:{h}px;border-radius:{r}px;background:linear-gradient(180deg,var(--s1) 0,var(--s2) 38%,var(--s3) 100%)"), k);
            var innen = Isl.G(k); innen.Schnitt = new RectangleGeometry(new Rect(0, 0, w, h), r, r); double m = w / 2, a = w * .42, y = h * .34;
            // Gravur wie im Deckel der Seite, unten eine schwebende Insel als Boden
            Li(innen, Spirale(2.6, 3, a, .6), "#000", 1.2, .4).Lage(m, y + 1.4); Li(innen, Spirale(2.6, 3, a, .6), "ra", 1.3, .2).Lage(m, y);
            Fl(innen, new Weg().M(w * .1, h - 21).L(w * .9, h - 21).L(w * .72, h - 12).L(w * .58, h - 9.5).L(m, h - 4).L(w * .4, h - 10).L(w * .24, h - 13).Z().Geo(), "him"); Li(innen, new Weg().M(w * .1, h - 21).L(w * .9, h - 21).Geo(), "insel", 1.2, .55);
            Rand_(Re(k, .7, .7, w - 1.4, h - 1.4, r - .7, null), "url(#t-rand)", 1.4); Rand_(Re(k, 3.6, 3.6, w - 7.2, h - 7.2, Max(0, r - 3.6), null), "ra", .7).Deck = .3;
            Hof(Li(k, new Weg().M(m - 9, 8.5).L(m + 9, 8.5).Geo(), "g", 1.8), 3);
        }

        // ================= Kreise =================
        public override void BaueKreis() => Verlaeufe();
        internal virtual double KapselRund => 13;
        internal virtual void KreisPlatte(Kn el, bool warnt) => Kr(el, 18, 18, 17.4, "url(#t-s13)", warnt ? "rot" : "ra", 1.2);
        /// <summary>Der Weg, auf dem sich der Wert um das Zeichen legt, und seine Länge.</summary>
        internal virtual (Geometry Form, double Lang) KreisRing => (Rundherum(13.6), 2 * PI * 13.6);
        /// <summary>Kleine Scheibe neben der Island; beim Drüberfahren gleitet eine Kapsel mit dem Text heraus.</summary>
        public override void Kreis(Kreis k)
        {
            string plan = null; Action<double> male = null; Kn kap = null, name = null, wert = null; string n0 = null, w0 = null;
            void Texte()
            {
                var h = k.D.Hinweis; string n = h != null ? h.Wer : k.D.Name, w = h != null ? h.Text : k.D.Text; if (n == n0 && w == w0) return; n0 = n; w0 = w; name.Text = n; wert.Text = w; name.B = wert.B = 0; double a = name.Textbreite, b = wert.Textbreite, l = string.IsNullOrEmpty(n) || string.IsNullOrEmpty(w) ? 0 : 5;
                double max = h != null ? k.D.Platz - 19 - l - Min(b, (k.D.Platz - 19) * .45) : 92; if (a > max) name.B = a = max; double platz = k.D.Platz - 19 - a - l; if (b > platz) wert.B = b = platz; wert.Links = name.Links + a + l; k.Weit = a + b <= 0 ? 0 : Min(k.D.Platz, 19 + a + l + b);
            }
            void Bau()
            {
                k.El.Leeren(); n0 = w0 = null; var d = k.D; var h = d.Hinweis; string art = h != null ? "" : d.Art; string z = h != null ? h.Z : d.Z; var bild = h != null ? h.Bild : d.Bild; bool warnt = d.Warnt || h?.Fehler == true; string leucht = warnt ? "rot" : "g";
                kap = Isl.El(I($"left:16px;top:5px;height:26px;border-radius:{KapselRund}px;overflow:hidden;") + "background:var(--kapsel);border:1px solid var(--fein)", k.El); name = Wort(kap, 25, 1, "", 12, h != null ? "w" : "t2", "line-height:24px;text-overflow:ellipsis;" + (h != null ? FETT : "")); wert = Wort(kap, 25, 1, "", h != null ? 12 : 13, h != null ? "t2" : "w", "line-height:24px;text-overflow:ellipsis;" + (h != null ? "" : ZAHL + FETT));
                KreisPlatte(k.El, warnt); var g = Isl.G(k.El); g.Lage(18, 18); double U = KreisRing.Lang; double Da() => Klemm(k.Da.V * 1.4 - .4); var f = Leihe(Klemm(d.Wert ?? 0), .4, 1); Kn ring = null; bool zelle_ = art == "download" && d.Wert.HasValue && bild == null;
                if (!zelle_ && (d.Wert ?? h?.Wert).HasValue) { Li(g, KreisRing.Form, "nut", 3.4, 1, false); ring = Hof(Li(g, KreisRing.Form, leucht, 2.4), 2, leucht); }
                void Ring() { f.Ziel(Klemm(d.Wert ?? h?.Wert ?? 0)); if (ring == null) return; double v = f.V * Da(); ring.An = v > .004; if (ring.An) ring.Muster(F2(U * v), U); }
                if (bild != null) { Rundbild(g, bild, 0, 0, ring != null ? 11 : 14.4); male = t => Ring(); }
                else if (art == "timer" && d.Wert.HasValue) { var n = Fl(g, Weg.Aus("M0,-9 L4,4.6 L0,2 L-4,4.6 Z"), "o"); if (d.Symbol is Color ns) n.FuellFarbe(ns); male = t => { Ring(); n.Lage(0, 0, F2(360 * f.V * Da())); }; }
                else if (z == "claude") { var s = Li(g, Spirale(2, 1, 8.6, 0, .9), warnt ? "rot" : "o", 1.9); if (d.Symbol is Color cs && !warnt) s.StrichFarbe(cs); male = t => { Ring(); s.Lage(0, 0, F2(t * 60 % 360)); }; }
                else if (zelle_) { Re(g, -2.6, -12.6, 5.2, 3, 1, "ra"); Re(g, -6, -10.4, 12, 21.4, 4.6, "nut", "ra", 1.1); var v = Hof(Re(g, -3.9, -8.3, 7.8, 17.2, 2.8, "url(#t-zelle)"), 2.4); male = t => { f.Ziel(Klemm(d.Wert ?? 0)); double q = F2(17.2 * Klemm(f.V * Da() + .03 * Sin(t * 2.4) * Da())); v.An = q > .6; if (v.An) { v.H = q; v.Y = 8.9 - q; } }; }
                else if (h == null && d.Zahl != null) { var s = Wort(k.El, 4, 9, d.Zahl, d.Zahl.Length > 2 ? 10.5 : 13.5, "w", "line-height:18px;text-align:center;" + ZAHL + FETT, 28); if (d.Symbol is Color cz) s.Farbe = new SolidColorBrush(cz); male = t => Ring(); }
                else { var s = Zeichne(g, z, 0, 0, ring != null ? 15 : 18, warnt ? "rot" : ring != null ? "w" : "g", 1.5); if ((d.Symbol ?? (Isl.Dunkel ? null : h?.Farbe ?? d.Farbe)) is Color c && !warnt) s.StrichFarbe(c); male = t => Ring(); }
                if (warnt) { var p = Kr(k.El, 18, 18, 17.4, null, "rot", 1.6); var alt = male; male = t => { alt(t); double q = t % 1.8 / 1.1; p.An = q < 1; if (q < 1) { p.Lage(18 * -.22 * Aus(q), 18 * -.22 * Aus(q), 0, 1 + .22 * Aus(q)); p.Deck = 1 - q; } }; }
            }
            void Takt(double t)
            {
                var d = k.D; var h = d.Hinweis; string neu = $"{d.Art}|{d.Z}|{d.Zahl}|{Nr(d.Bild)}|{d.Wert.HasValue}|{d.Warnt}|{d.Farbe}|{Isl.Dunkel}|{Nr(h)}|{Nr(d)}"; if (neu != plan) { plan = neu; Bau(); } Texte(); kap.B = Max(1, k.Breite - 16); kap.Deck = k.Auf.V * 5; male(t);
            }
            k.Bild = Takt; Takt(0);
        }
    }
}
