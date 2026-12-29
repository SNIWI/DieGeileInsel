using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    /// <summary>„Twilight Princess“: Welten mit Landschaft, Merkmal und Karte, Quadrate der Schattenwelt, Licht am Rand, Kreise.</summary>
    public sealed partial class Tp
    {
        // ================= Welten: Metall, Grund, Pergament, Landschaft =================
        sealed class WTafel { public Color[] Himmel; public double Stark; public string Zeichen; public Dictionary<string, string> F = new Dictionary<string, string>(); }
        static WTafel Tafel_(string himmel, double stark, string zeichen, string f) => new WTafel { Himmel = himmel?.Split(' ').Select(Farben.Lies).ToArray(), Stark = stark, Zeichen = zeichen, F = f == null ? new Dictionary<string, string>() : Lese(f) };
        static readonly Dictionary<string, WTafel> WELT = new Dictionary<string, WTafel>
        {
            ["realm"] = Tafel_(null, 0, "M3.5,4 H10 V10.5 H3.5 Z M13.4,6.6 H17.8 V11 H13.4 Z M7.6,13.6 H13 V19 H7.6 Z M16,14.4 H20.4 V18.8 H16 Z", null),
            ["faron"] = Tafel_("#0A1A12 #1F3B26 #8FA24E", .78, "M12,21 V11.6 M12,16.4 L8.4,13.6 M12,14.6 L15.2,12.4 M12,2.8 C7,2.8 5.2,6.6 7,8.8 C3.6,9.8 4.6,14.2 9,13.6 H15 C19.4,14.2 20.4,9.8 17,8.8 C18.8,6.6 17,2.8 12,2.8 Z",
                "g1:#F8F2C4 g2:#CDBE66 g3:#8C8438 g4:#4C4B1D g5:#20240E linie:#C6BC62 text:#F4F2DA text2:#C3C497 b1:#1D2B1B b2:#0F1810 b3:#070C08 seite:#0B110B luecke:#101A10 grav:#33360F f1:#2A3B22 f2:#0B120A p1:#414628 p2:#2D311D p3:#1F2214 prand:#80804A berg1:#16291C berg2:#07100A brand:#07100A land:#243A1C landl:#9FC65C fh1:#12261C fh2:#7C9440 spur:#080D08"),
            ["snowpeak"] = Tafel_("#1C2E44 #456079 #A9BECC", .84, "M2.6,19.4 L9,6 L13,13.2 L15.6,9 L21.4,19.4 Z M6.8,10.6 L8.8,12.4 L10.8,9.8 M14,11.6 L15.6,13 L17.2,11.8",
                "g1:#FFFFFF g2:#DADFDC g3:#95A3AB g4:#4C5D6A g5:#1B2731 linie:#C6D2D6 text:#F4F8FA text2:#B9C8D2 b1:#223242 b2:#131D27 b3:#0A1016 seite:#0E151D luecke:#16212C grav:#33434F f1:#30445A f2:#101922 p1:#3E4B58 p2:#2B3641 p3:#1D2630 prand:#7B8F9F berg1:#4A6278 berg2:#131E2A brand:#131E2A land:#DDE8EF landl:#EEF6FB fh1:#2A4058 fh2:#BCD2DE spur:#0B1118"),
            ["arbiter"] = Tafel_("#3A2536 #A85B36 #F6BC62", .82, "M5.6,3.6 H18.4 V6.6 H5.6 Z M7.8,6.6 V17.6 M12,6.6 V17.6 M16.2,6.6 V17.6 M5.6,17.6 H18.4 V20.6 H5.6 Z",
                "g1:#FFEBBE g2:#E2A95A g3:#A8692C g4:#5F3413 g5:#2E1808 linie:#D99E52 text:#FCEFD8 text2:#D9B98C b1:#36241B b2:#20140F b3:#110A07 seite:#160E0A luecke:#21150F grav:#4F2A0C f1:#462C1C f2:#180E09 p1:#5F442A p2:#432E1D p3:#2F2013 prand:#A5743F berg1:#7A4327 berg2:#1E110C brand:#1E110C land:#8A4E28 landl:#F0B568 fh1:#4A2A3A fh2:#F0A04A spur:#120B07 knopf1:#FFCB86 knopf2:#D98A34"),
            ["hylia"] = Tafel_("#12304A #3D7893 #EBD6A4", .78, "M2,14 H22 M7,5 V18 M17,5 V18 M2,12.4 Q5.4,11 7,5 Q12,15.4 17,5 Q18.6,11 22,12.4 M2.4,20.6 Q5,18.8 7.4,20.6 T12.2,20.6 T17,20.6 T21.8,20.6",
                "g1:#FFF8DE g2:#E5CC86 g3:#A98D4C g4:#5B4D26 g5:#22261F linie:#D8C07C text:#F6F4E6 text2:#BFCBC4 b1:#1C2F3D b2:#101C27 b3:#080E15 seite:#0B131B luecke:#12202B grav:#40371A f1:#274255 f2:#0D1821 p1:#37484F p2:#26343B p3:#19242A prand:#7D8E80 berg1:#1E4258 berg2:#0A1720 brand:#0A1720 land:#3F86A8 landl:#8FD6F6 fh1:#1C4460 fh2:#D8C48E spur:#090F15")
        };
        static WTafel WeltTafel(string id) => id != null && WELT.TryGetValue(id, out var w) ? w : WELT["realm"];

        /// <summary>Eine gebaute Welt: Landschaft der Seiten, Merkmal in und an der Pille, Karte unter dem Bogen.</summary>
        sealed class Welt_ { public Kn G, M, Rg, K, Fenster; public Feder F; public Action<double> Land, Leben; public Action<double, double, double> Form; public double Alt = -1; public int FormNr = -1; }
        readonly Dictionary<string, Welt_> welten = new Dictionary<string, Welt_>(); string weltId; Color[] himAlt, himJetzt; int formNr;
        void WeltNeu(string id, bool sofort)
        {
            if (!WELT.ContainsKey(id)) id = "realm"; if (!welten.ContainsKey(id)) { var q = new Welt_ { G = Gr(land), M = Gr(merkBlatt), Rg = Gr(reifBlatt), K = Gr(L["welt"].G), F = Isl.Feder(0, .5, 1) }; q.G.Lage(SZ / 2 - LB / 2 * LD, 0, 0, LD, 1); KarteMalen(id, q.K); Landschaft(id, q); Merkmal(id, q); welten[id] = q; }
            weltId = id; foreach (var p in welten) { double v = p.Key == id ? 1 : 0; if (sofort) p.Value.F.Setze(v); else p.Value.F.Ziel(v); } himAlt = himJetzt; if (himAlt != null && !sofort) himWeich.Setze(0); himWeich.Ziel(1); formNr++; himStand.Weg();
        }

        // ---------- Landschaft: 496 breit, Boden bei 164; mittig im Himmel und eine Spur gedehnt, damit sie an beiden Seiten bis zum Rand reicht ----------
        const double LB = 496, LD = 1.04;
        static string Turm(double x, double b, double o, double dach, double f = 2.4) => F($"M{x},164 L{x},{o + 3} L{x - f},{o} L{x - f * .4},{o} L{x + b / 2},{o - dach} L{x + b + f * .4},{o} L{x + b + f},{o} L{x + b},{o + 3} L{x + b},164 Z ");
        static string Zinnen(double x, double b, double y, int n) { var d = F($"M{x},164 V{y} "); double q = b / (2 * n - 1); for (int i = 0; i < 2 * n - 1; i++) d += F($"H{Weg.Z2(x + q * (i + 1))} V{(i % 2 == 1 ? y : y + 3.4)} "); return d + "V164 Z "; }
        Kn PfadA(Kn g, string d, object[] a, params object[] mehr) => Pfad(g, d, mehr.Length == 0 ? a : a.Concat(mehr).ToArray());
        Kn PfadGA(Kn g, Geometry d, object[] a, params object[] mehr) => PfadG(g, d, mehr.Length == 0 ? a : a.Concat(mehr).ToArray());
        static readonly object[] FERN = { "fill", "var(--berg1)", "opacity", .78, "stroke", "var(--brand)", "stroke-width", .7, "stroke-opacity", .4 }, NAH = { "fill", "var(--berg2)", "stroke", "var(--brand)", "stroke-width", .8, "stroke-linejoin", "round" };
        static Geometry Viele(IEnumerable<Geometry> g) { var q = new GeometryGroup { FillRule = FillRule.Nonzero }; foreach (var k in g) q.Children.Add(k); q.Freeze(); return q; }
        Kn FensterEl(Kn g, params double[] xy) { var d = new Weg(); for (int i = 0; i + 1 < xy.Length; i += 2) d.M(xy[i], xy[i + 1]).h(1.7).v(3).h(-1.7).Z(); return PfadG(g, d, "fill", "var(--fenster)"); }
        static string S2(double v) => Weg.Z2(v);
        void Landschaft(string id, Welt_ q)
        {
            var g = q.G;
            switch (id)
            {
                case "realm":
                {
                    PfadA(g, "M-20,164 L-20,118 L22,96 L48,110 L92,84 L128,112 L176,100 L226,124 L286,108 L330,122 L380,92 L414,108 L452,88 L516,118 L516,164 Z", FERN);
                    string burg = "M-20,164 L-20,140 C10,138 26,128 46,130 L60,126 L142,127 C156,131 160,136 172,137 L172,164 Z " + Zinnen(56, 80, 112, 9) + Turm(54, 11, 98, 17) + Turm(72, 14, 88, 24) + Zinnen(86, 24, 92, 3) + Turm(91, 13, 72, 30, 3) + Turm(110, 11, 84, 21) + Turm(126, 12, 101, 16);
                    var br = new Weg().M(168, 133).H(432).V(164).H(168).Z(); for (int i = 0; i < 7; i++) { double x = 178 + i * 36; br.M(x, 166).V(150).C(x, 140, x + 13, 138, x + 14, 138).C(x + 15, 138, x + 28, 140, x + 28, 150).V(166).Z(); }
                    PfadGA(g, br.Geo(true), NAH); PfadA(g, Zinnen(166, 14, 118, 3) + Zinnen(420, 16, 110, 3) + Turm(436, 9, 118, 13) + "M432,164 L432,132 C450,126 470,134 516,128 L516,164 Z", NAH); PfadA(g, burg, NAH);
                    q.Fenster = FensterEl(g, 78, 98, 78, 106, 96.5, 82, 96.5, 90, 115, 94, 59, 106, 131, 109, 100, 102, 426, 119); break;
                }
                case "faron":
                {
                    var r = R.Zufall(23);
                    string Stamm(double x, double b, double neig, double y0 = -14) { double w = b * .62, k = x + neig; return $"M{S2(k - w / 2)},{S2(y0)} C{S2(k - w / 2)},40 {S2(x - b / 2)},90 {S2(x - b * .56)},130 C{S2(x - b * .8)},148 {S2(x - b * 1.3)},158 {S2(x - b * 1.7)},164 H{S2(x + b * 1.7)} C{S2(x + b * 1.3)},158 {S2(x + b * .8)},148 {S2(x + b * .56)},130 C{S2(x + b / 2)},90 {S2(k + w / 2)},40 {S2(k + w / 2)},{S2(y0)} Z "; }
                    string fern = ""; for (int i = 0; i < 15; i++) fern += Stamm(8 + i * 35 + r() * 16, 5 + r() * 6, (r() - .5) * 14); PfadA(g, fern, FERN, "opacity", .62); var n1 = Oval(g, 0, 128, 190, 17, "fill", "url(#nebel)", "opacity", .5);
                    Geometry Ast(double x, double y, int s, double l) => new Ranke(Spirale(x, y, s > 0 ? -.35 : PI + .35, l, .004 * s, .05 * s, 16), 6, 1, WechselBlatt(7, .3, .98, 15, .7)).D();
                    PfadGA(g, Viele(new[] { Weg.Aus(Stamm(34, 27, 8) + Stamm(462, 31, -10) + Stamm(128, 14, -6) + Stamm(376, 13, 9)), Ast(42, 84, 1, 62), Ast(26, 66, -1, 40), Ast(450, 78, -1, 66), Ast(382, 92, 1, 34), Ast(124, 96, -1, 30) }), NAH);
                    string busch = "M-20,164 V146 "; for (int x = -20; x < 516; x += 17) busch += $"q{S2(3 + r() * 3)},{S2(-6 - r() * 7)} 8.5,{S2(-3 - r() * 3)} q5,{S2(-4 - r() * 5)} 8.5,{S2(5 + r() * 4)} L{x + 17},{S2(144 + r() * 6)} "; PfadA(g, busch + "V164 Z", NAH);
                    PfadG(g, Viele(WechselBlatt(16, 0, 1, 11, 1).Select((b, i) => new Ranke(Spirale(14 + i * 32, 152, -PI / 2 + (r() - .5), 16, 0, .09 * b.S, 10), 1.2, .5, WechselBlatt(5, .3, .98, 6, .8)).D()).ToArray()), "fill", "var(--land)", "opacity", .9);
                    var lat = new[] { (96.0, 74.0, 18.0), (306, 62, 22), (410, 76, 20) }.Select(p => { var k = Gr(Ort(g, p.Item1, p.Item2)); Pfad(k, "M0,-60 V0", "fill", "none", "stroke", "var(--linie)", "stroke-width", .7, "opacity", .55); Rund_(k, 0, 8, p.Item3, "fill", "url(#sch_gold)"); Pfad(k, "M-3.4,0 H3.4 L5,4 V12 L3.4,15 H-3.4 L-5,12 V4 Z", "fill", "var(--fenster)", "stroke", "var(--g3)", "stroke-width", 1.3); Pfad(k, "M0,1 V14 M-5,8 H5", "fill", "none", "stroke", "var(--g4)", "stroke-width", .8); return k; }).ToArray();
                    var n2 = Oval(g, 0, 146, 230, 15, "fill", "url(#nebel)", "opacity", .55); q.Land = t => { n1.Lage(190 + 46 * Math.Sin(t * .11), 0); n2.Lage(310 - 60 * Math.Sin(t * .08 + 1), 0); for (int i = 0; i < lat.Length; i++) lat[i].Lage(0, 0, 2.4 * Math.Sin(t * .8 + i * 2)); }; break;
                }
                case "snowpeak":
                {
                    var berge = new[] { new[] { -30, 110, 70, 132 }, new[] { 60, 62, 128, 124 }, new[] { 150, 96, 206, 130 }, new[] { 236, 74, 300, 126 }, new[] { 318, 100, 366, 130 }, new[] { 384, 54, 452, 126 }, new[] { 470, 92, 530, 130 } };
                    PfadA(g, "M-40,164 " + string.Concat(berge.Select(b => $"L{b[0] - 8},{b[1] + 9} L{b[0]},{b[1]} L{b[0] + 6},{b[1] + 7} L{b[2]},{b[3]} ")) + "L540,164 Z", FERN, "opacity", .85);
                    var kappen = new Weg(); foreach (var b in berge) { double x = b[0], y = b[1]; kappen.M(x, y).L(x - 13, y + 15).L(x - 7, y + 13).L(x - 4, y + 21).L(x + 1, y + 14).L(x + 6, y + 23).L(x + 10, y + 14).L(x + 16, y + 17).L(x + 6, y + 7).Z(); } PfadG(g, kappen, "fill", "var(--land)", "stroke", "var(--brand)", "stroke-width", .5, "opacity", .74);
                    var h = Ort(g, -42, 0); static string Bruch(double x, double b, double y, double s) => $"M{S2(x)},164 V{S2(y + 6)} L{S2(x + b * .2)},{S2(y + 2)} L{S2(x + b * .34)},{S2(y + 7)} L{S2(x + b * .55)},{S2(y - 3 * s)} L{S2(x + b * .7)},{S2(y + 3)} L{S2(x + b * .84)},{S2(y)} L{S2(x + b)},{S2(y + 8)} V164 Z ";
                    PfadA(h, "M-20,164 V142 C40,134 70,138 98,136 L300,136 C360,134 420,142 576,134 V164 Z " + Zinnen(112, 172, 116, 13) + Bruch(104, 26, 92, 1) + Turm(150, 13, 98, 20) + Zinnen(172, 54, 100, 5) + Turm(192, 14, 80, 28, 3) + Bruch(228, 18, 98, -1) + Bruch(262, 28, 88, 1.4), NAH);
                    Pfad(h, "M147,99 L156.5,78 L166,99 L161,96 L157,98.5 L152,96 Z M189,82 L199,53 L209,82 L204,78 L199,81.5 L194,78 Z M104,100 L110,95 L114,100 L119,91 L124,97 L130,102 L124,101 L119,98 L112,103 Z M262,96 L268,91 L272,96 L278,86 L282,93 L290,97 L283,98 L276,95 L270,100 Z M172,103 H226 V101 L218,99.4 L204,100.6 L190,99 L172,101 Z M-20,143 C40,134 70,138 98,136 L300,136 C360,134 420,142 576,134 V141 C430,149 360,139 300,142 L98,142 C70,144 40,141 -20,150 Z", "fill", "var(--land)", "stroke", "var(--brand)", "stroke-width", .5, "opacity", .95);
                    var r = R.Zufall(8); var ta = new Weg(); foreach (var xi in new[] { 18, 40, 66, 322, 346, 402, 428, 470 }) { double x = xi, l = 22 + r() * 14, y = 146 + r() * 4; ta.M(x, y - l).L(x + 6, y - l * .6).L(x + 3.4, y - l * .62).L(x + 8.6, y - l * .28).L(x + 4.6, y - l * .3).L(x + 11, y).H(x - 11).L(x - 4.6, y - l * .3).L(x - 8.6, y - l * .28).L(x - 3.4, y - l * .62).L(x - 6, y - l * .6).Z(); } PfadGA(g, ta, NAH);
                    q.Fenster = FensterEl(g, 156, 88, 156, 96, 114, 106, 164, 108); var fl = Enumerable.Range(0, 16).Select(_ => { double x = r() * 496, y = r() * 130, v = 6 + r() * 8, p = r() * 6; return (x, y, v, p, e: Rund_(g, 0, 0, .7 + r() * .9, "fill", "var(--landl)", "opacity", .8)); }).ToArray();
                    q.Land = t => { foreach (var f in fl) f.e.Lage(f.x + 9 * Math.Sin(t * .5 + f.p), 10 + (f.y + t * f.v) % 128); }; break;
                }
                case "arbiter":
                {
                    Rund_(g, 366, 112, 74, "fill", "url(#sch_gold)"); Rund_(g, 366, 112, 21, "fill", "url(#sonne)"); PfadA(g, "M-20,164 V122 L28,120 L36,108 L74,107 L82,122 L150,126 L262,118 L296,121 L304,111 L330,110 L338,122 L420,126 L440,112 L482,111 L490,124 L516,126 V164 Z", FERN);
                    static string Saeule(int x, int h, int b = 7) => $"M{x},164 V{152 - h} h-2 v-3 h{b + 4} v3 h-2 V164 Z ";
                    PfadA(g, "M60,164 L66,104 L70,104 L71,98 L79,98 L80,104 H92 L93,92 L104,92 L105,104 H118 L119,98 L127,98 L128,104 L132,104 L138,164 Z " + Turm(40, 15, 82, 8, 3) + "M146,164 L148,86 L145,82 L152,74 L156,79 L162,70 L166,77 L164,164 Z " + Saeule(182, 32) + Saeule(204, 24) + Saeule(226, 14) + Saeule(438, 26) + Saeule(460, 12) + "M180,118 H214 V123 H180 Z", NAH);
                    Pfad(g, "M90,164 V132 A9,9 0 0 1 108,132 V164 Z", "fill", "var(--fenster)", "opacity", .5); PfadA(g, "M-20,164 V146 C50,132 110,150 190,144 C270,138 330,148 400,140 C450,134 490,142 516,138 V164 Z", NAH); Pfad(g, "M-20,146 C50,132 110,150 190,144 C270,138 330,148 400,140 C450,134 490,142 516,138", "fill", "none", "stroke", "var(--landl)", "stroke-width", 1.1, "opacity", .75); Pfad(g, "M40,143 C90,150 130,152 176,150 M286,146 C330,152 370,150 420,144", "fill", "none", "stroke", "var(--landl)", "stroke-width", .7, "opacity", .4);
                    var r = R.Zufall(31); var sd = Enumerable.Range(0, 9).Select(_ => { double x = r() * 520, y = 116 + r() * 28, v = 14 + r() * 16, l = 5 + r() * 10; return (x, y, v, e: PfadG(g, new Weg().M(0, 0).H(l), "fill", "none", "stroke", "var(--landl)", "stroke-width", .8, "opacity", .45, "stroke-linecap", "round")); }).ToArray();
                    q.Land = t => { foreach (var s in sd) { double x = (s.x + t * s.v) % 520 - 12; s.e.Lage(x, s.y + 2 * Math.Sin(x * .05)); } }; break;
                }
                case "hylia":
                {
                    PfadA(g, "M-20,164 V112 L30,92 L66,108 L118,86 L160,110 L214,98 L262,112 L318,90 L362,108 L420,84 L470,106 L516,94 V164 Z", FERN); Recht(g, -20, 121, 536, 44, 0, "fill", "var(--land)", "stroke", "var(--brand)", "stroke-width", .6); Recht(g, -20, 121, 536, 44, 0, "fill", "url(#wasser)");
                    const double T1 = 124, T2 = 372; var h = new Weg(); for (int i = 1; i < 16; i++) { double u = i / 16.0, y = 62 * (1 - u) * (1 - u) + 2 * u * (1 - u) * 144 + 62 * u * u; h.M(R.Misch(T1, T2, u), y).V(108); } for (int i = 1; i < 8; i++) { double u = i / 8.0, y = 62 * (1 - u) * (1 - u) + 2 * u * (1 - u) * 104 + 110 * u * u; h.M(T1 - 150 * u, y).V(108).M(T2 + 150 * u, y).V(108); }
                    var hg = h.Geo(); PfadG(g, hg, "fill", "none", "stroke", "var(--berg2)", "stroke-width", .7); PfadG(g, hg, "fill", "none", "stroke", "var(--brand)", "stroke-width", .5); var ka = new Weg().M(T1, 62).Q((T1 + T2) / 2, 144, T2, 62).M(T1, 62).Q(T1 - 75, 104, T1 - 150, 110).M(T2, 62).Q(T2 + 75, 104, T2 + 150, 110).Geo(); foreach (var f in new[] { "berg2", "brand" }) PfadG(g, ka, "fill", "none", "stroke", "var(--" + f + ")", "stroke-width", f == "brand" ? 1 : 1.8);
                    string Pf(double x) => F($"M{x - 9},150 V72 L{x - 11},69 V64 H{x - 6} L{x - 5},58 H{x + 5} L{x + 6},64 H{x + 11} V69 L{x + 9},72 V150 H{x + 4} V122 A4,5 0 0 0 {x - 4},122 V150 Z M{x - 3.6},100 V84 A3.6,4.4 0 0 1 {x + 3.6},84 V100 Z "); PfadGA(g, Weg.Aus("M-20,108 H516 V113.5 H-20 Z " + Pf(T1) + Pf(T2) + Turm(118, 12, 58, 13, 1.4) + Turm(366, 12, 58, 13, 1.4), true), NAH);
                    q.Fenster = FensterEl(g, 123, 76, 371, 76); var gl = Enumerable.Range(0, 11).Select(i => { double l = 16 + Rausch(i, 7) * 54; return (x: Rausch(i, 4) * 496, e: PfadG(g, new Weg().M(-l / 2, 0).H(l / 2), "fill", "none", "stroke", "var(--landl)", "stroke-width", .9, "stroke-linecap", "round", "opacity", .25 + Rausch(i, 2) * .4), y: 124 + i * 3.1); }).ToArray();
                    q.Land = t => { for (int i = 0; i < gl.Length; i++) gl[i].e.Lage(gl[i].x + 14 * Math.Sin(t * .35 + i * 1.7), gl[i].y, 0, .75 + .25 * Math.Sin(t * .8 + i), 1); }; break;
                }
            }
        }

        // ---------- Merkmal: kleines Zeichen der Welt in und an der Pille ----------
        void Merkmal(string id, Welt_ q)
        {
            Kn g = q.M, rg = q.Rg; double W = 300, H = 40;
            switch (id)
            {
                case "realm": { var l = Pfad(g, null, "fill", "var(--sw)", "fill-opacity", .6, "stroke", "var(--zw)", "stroke-width", .8, "opacity", .5); q.Form = (w, h, r) => { var d = new Weg(); void K(double x, double y, double k) => d.M(x, y).h(k).v(k).h(-k).Z(); K(5, h - 9, 4); K(10.5, h - 7, 3); K(5.5, h - 14.5, 3); K(w - 9, 5, 4); K(w - 13.5, 4, 3); K(w - 8, 10.5, 3); l.D = d; }; break; }
                case "faron":
                {
                    var n = new[] { 0, 1 }.Select(_ => Oval(g, 0, 0, 100, 9, "fill", "url(#nebel)", "opacity", .6)).ToArray(); var f = new[] { 0, 1, 2 }.Select(_ => { var e = Rund_(g, 0, 0, 1.3, "fill", "var(--zw)"); e.Schein(Isl.Palette["zw"], 2); return e; }).ToArray(); var bl = Pfad(rg, null, "fill", "var(--landl)", "stroke", "var(--g5)", "stroke-width", .6);
                    q.Form = (w, h, r) => { W = w; H = h; foreach (var e in n) e.Rx = w * .34; var d = new Weg(); foreach (var (x, y, s) in new[] { (w * .16, 0.0, 1), (w * .19, 0, -1), (w * .71, 0, 1), (w * .27, h, -1), (w * .81, h, 1), (w * .84, h, -1) }) { double o = y > 0 ? 1 : -1; d.M(x, y).C(x + s * 2, y + o * 5, x + s * 7, y + o * 5.4, x + s * 9, y + o * 2).C(x + s * 6, y - o * .6, x + s * 3, y - o * .8, x, y).Z(); } bl.D = d; };
                    q.Leben = t => { for (int i = 0; i < 2; i++) n[i].Lage(W * (i == 1 ? .7 : .3) + W * .09 * Math.Sin(t * .16 + i * 2.4), H - 1); for (int i = 0; i < 3; i++) { f[i].Lage(W * (i == 0 ? .235 : i == 1 ? .64 : .93) + 5 * Math.Sin(t * .5 + i * 2), H * .5 + H * .28 * Math.Sin(t * .37 + i * 1.7)); f[i].Deck = .25 + .5 * Math.Max(0, Math.Sin(t * .9 + i * 2.2)); } }; break;
                }
                case "snowpeak":
                {
                    var sch = Recht(g, 0, 0, 10, 12, 0, "fill", "url(#reif)", "opacity", .5); Kn z = Pfad(rg, null, "fill", "url(#eis)", "stroke", "var(--landl)", "stroke-width", .4), k = Pfad(rg, null, "fill", "var(--landl)"); var lang = new[] { 6, 9, 5, 7, 4 };
                    q.Form = (w, h, r) =>
                    {
                        sch.B = Math.Max(0, w); var u = new Weg(); double x0 = r * .5, c = w / 2; void Stueckw(double a, double b) { u.M(a, 1).Q(a + 4, -2.4, a + 10, -2.2).L(b - 10, -2.2).Q(b - 4, -2.4, b, 1); int n = Math.Max(2, (int)Math.Round((b - a) / 9)); for (int i = 0; i < n; i++) { double xb = b - (i + 1) * (b - a) / n, xa = b - i * (b - a) / n; u.Q((xa + xb) / 2, 2 + Rausch(i, 6) * 4, xb, .4 + Rausch(i, 11) * .8); } u.Z(); }
                        Stueckw(x0, x0 + (c - x0) * .62); Stueckw(c + 34, w - x0 - 14); k.D = u; var e = new Weg(); foreach (var s in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { double x = c + s * (c - r - 4 - i * 8), l = lang[(i + (s > 0 ? 2 : 0)) % 5]; e.M(x - 1.7, h + .4).h(3.4).L(x, h + l).Z(); } z.D = e;
                    }; break;
                }
                case "arbiter":
                {
                    Kn so = Oval(g, 0, 0, 74, 26, "fill", "url(#sch_gold)", "opacity", .55), d = Pfad(g, null, "fill", "var(--land)", "opacity", .5), k = Pfad(g, null, "fill", "none", "stroke", "var(--landl)", "stroke-width", .8, "opacity", .6);
                    q.Form = (w, h, r) => { so.Lage(w - 40, h + 2); Weg L_() => new Weg().M(0, h - 4).C(w * .14, h - 10, w * .26, h - 3, w * .42, h - 3.4).C(w * .62, h - 3.4, w * .76, h - 11, w, h - 5); k.D = L_(); d.D = L_().V(h + 4).H(0).Z(); }; break;
                }
                case "hylia":
                {
                    Kn a = Pfad(g, null, "fill", "var(--land)", "opacity", .42), b = Pfad(g, null, "fill", "none", "stroke", "var(--landl)", "stroke-width", 1, "opacity", .8); q.Form = (w, h, r) => { W = w; H = h; };
                    q.Leben = t => { Weg L_() { var d = new Weg(); double y = H - 6.5; for (int i = 0; i <= 16; i++) { double x = W * i / 16, yy = y + 1.3 * Math.Sin(i * .95 + t * .9) + .7 * Math.Sin(i * 1.9 - t * .6); if (i == 0) d.M(x, yy); else d.L(x, yy); } return d; } b.D = L_(); a.D = L_().V(H + 5).H(0).Z(); }; break;
                }
            }
        }

        // ---------- Landkarte unter dem Bogen: Halbrund 184 × 71, Ursprung unten in der Mitte; frei erfundene Gegend je Welt ----------
        sealed class Karte_ { public string Wasser, Linien, Weg; public (double X, double Y, string D)[] Orte; public Point Ort; }
        static readonly Dictionary<string, Karte_> KARTE = new Dictionary<string, Karte_>
        {
            ["realm"] = new Karte_ { Wasser = "M-186,0 V-24 H-168 V-34 H-150 V-26 H-138 V-14 H-120 V-6 H-104 V0 Z M96,0 V-10 H112 V-22 H126 V-14 H140 V-30 H156 V-20 H186 V0 Z", Linien = "M-128,-44 q8,-9 16,0 q8,-7 14,1 M92,-50 q7,-8 14,0 q8,-6 13,1 M-60,-60 h14 v6 h12 M44,-62 h10 v7 h16", Weg = "M-132,-20 C-112,-30 -104,-42 -88,-38 C-70,-32 -84,-14 -66,-10 C-30,-3 30,-3 64,-10 C82,-14 76,-34 94,-36 C108,-38 112,-32 122,-40", Orte = new[] { (-100.0, -52.0, "M-5,5 V-2 L-3.6,-7 L-2.2,-2 H-1 V-6 L1,-11 L3,-6 V-1 H5 V5 Z"), (122, -44, "M-5,5 V-4 H-2 V-1 H2 V-4 H5 V5 Z") }, Ort = new Point(-88, -34) },
            ["faron"] = new Karte_ { Wasser = "M-186,0 C-160,-6 -158,-24 -140,-26 C-124,-28 -126,-12 -110,-10 C-96,-8 -98,0 -90,0 Z", Linien = string.Join(" ", new[] { (-124.0, -44.0), (-112, -50), (-100, -45), (-88, -52), (-116, -38), (104, -48), (116, -42), (92, -42), (128, -33), (110, -30), (140, -24), (152, -14), (-40, -64), (38, -65), (52, -61) }.Select(p => $"M{S2(p.Item1)},{S2(p.Item2)} v5 M{S2(p.Item1 - 4.4)},{S2(p.Item2)} q0,-6 4.4,-7 q4.4,1 4.4,7 q-4.4,2 -8.8,0 Z")), Weg = "M-106,-22 C-92,-30 -92,-40 -78,-34 C-64,-28 -78,-12 -60,-8 C-20,-1 34,-2 62,-9 C84,-15 80,-26 100,-22 C114,-20 120,-14 132,-10", Orte = new[] { (132.0, -12.0, "M-3,5 H3 L4.4,0 L3,-5 H-3 L-4.4,0 Z M0,-5 V-9"), (-76, -50, "M-6,5 C-6,-3 -3,-7 0,-7 C3,-7 6,-3 6,5 H2 V1 A2,2.4 0 0 0 -2,1 V5 Z") }, Ort = new Point(-78, -30) },
            ["snowpeak"] = new Karte_ { Wasser = "M100,0 C104,-10 118,-8 124,-16 C130,-24 146,-22 152,-14 C160,-6 176,-8 182,0 Z", Linien = string.Join(" ", new[] { (-136.0, -14.0, 1.0), (-122, -26, 1.3), (-104, -38, 1.5), (-86, -50, 1.1), (94, -50, 1.3), (112, -40, 1.1), (-150, -5, .8), (-30, -62, .9), (34, -63, 1) }.Select(p => { double x = p.Item1, y = p.Item2, s = p.Item3; return $"M{S2(x - 9 * s)},{S2(y + 6 * s)} L{S2(x)},{S2(y - 7 * s)} L{S2(x + 9 * s)},{S2(y + 6 * s)} M{S2(x - 3.4 * s)},{S2(y - 2 * s)} L{S2(x)},{S2(y + .4 * s)} L{S2(x + 3 * s)},{S2(y - 2.6 * s)}"; })), Weg = "M-116,-6 C-98,-8 -96,-20 -82,-22 C-66,-24 -76,-8 -58,-6 C-20,-2 36,-2 66,-8 C86,-12 76,-28 92,-30 C102,-32 108,-26 118,-28", Orte = new[] { (120.0, -30.0, "M-8,5 V-2 L-6,-6 L-4,-2 H-2 V-4 H2 V-2 H4 L6,-6 L8,-2 V5 Z") }, Ort = new Point(-82, -18) },
            ["arbiter"] = new Karte_ { Wasser = "M-186,0 C-174,-14 -160,-18 -146,-12 C-130,-6 -118,-14 -106,0 Z", Linien = "M-132,-30 q10,-9 22,-2 M-118,-38 q10,-9 22,-2 M-104,-24 q9,-8 20,-1 M86,-52 q10,-8 20,-1 M104,-40 q10,-9 22,-1 M130,-24 q9,-8 19,0 M146,-10 q8,-7 18,0 M-46,-62 q9,-7 19,0 M30,-63 q9,-7 19,0", Weg = "M-148,-14 C-128,-22 -112,-12 -98,-14 C-82,-17 -78,-30 -70,-22 C-62,-13 -60,-5 -30,-3 C10,-1 40,-2 64,-9 C80,-14 78,-26 92,-28", Orte = new[] { (96.0, -32.0, "M-7,5 H7 M-7,-6 H7 M-5,5 V-6 M0,5 V-6 M5,5 V-6"), (-92, -46, "M-4,4 A4,4 0 1 1 4,4 M0,-3 V-6 M-6,-1 L-8,-3 M6,-1 L8,-3") }, Ort = new Point(-100, -14) },
            ["hylia"] = new Karte_ { Wasser = "M-150,0 C-156,-18 -128,-22 -118,-34 C-106,-48 -76,-40 -62,-46 C-20,-56 34,-54 66,-46 C92,-40 108,-44 122,-32 C134,-22 152,-18 148,0 Z", Linien = "M-132,0 C-134,-12 -112,-18 -104,-27 C-92,-38 -70,-32 -56,-37 C-20,-46 32,-44 62,-37 C84,-32 100,-34 110,-25 C118,-16 132,-12 130,0 M-108,0 C-108,-8 -94,-12 -88,-18 M106,0 C106,-8 94,-10 90,-17 M-168,-10 q6,-5 11,0 M156,-12 q6,-5 11,0", Weg = "M-132,-44 L-104,-34 L-74,-24 L-40,-13 C-20,-7 24,-6 46,-13 L78,-26 L108,-40 L122,-46", Orte = new[] { (-104.0, -38.0, "M-3,6 V-6 H3 V6 M-8,0 Q-3,-1 -3,-6 M8,0 Q3,-1 3,-6 M-9,2 H9"), (108, -44, "M-3,6 V-6 H3 V6 M-8,0 Q-3,-1 -3,-6 M8,0 Q3,-1 3,-6 M-9,2 H9") }, Ort = new Point(-74, -22) }
        };
        void KarteMalen(string id, Kn wo)
        {
            var K = KARTE[id]; const string RUND = "M-184,0 A184,71 0 0 1 184,0 Z"; var g = Gr(wo); g.Schnitt = Weg.Aus(RUND); Pfad(g, RUND, "fill", "url(#perg)"); Pfad(g, K.Wasser, "fill", "var(--zw)", "opacity", .16); Pfad(g, K.Wasser, "fill", "none", "stroke", "var(--zw)", "stroke-width", 1, "opacity", .6);
            Pfad(g, string.Join(" ", new[] { -120, -60, 0, 60, 120 }.Select(x => $"M{x},0 Q{S2(x * .9)},-50 {S2(x * .5)},-74")) + " M-186,-24 Q0,-34 186,-24 M-186,-46 Q0,-58 186,-46", "fill", "none", "stroke", "var(--linie)", "stroke-width", .6, "opacity", .22); Pfad(g, K.Linien, "fill", "none", "stroke", "var(--linie)", "stroke-width", 1, "opacity", .75, "stroke-linecap", "round", "stroke-linejoin", "round");
            Pfad(g, K.Weg, "fill", "none", "stroke", "url(#wegd)", "stroke-width", 3, "opacity", .7, "stroke-linecap", "round"); Pfad(g, K.Weg, "fill", "none", "stroke", "url(#weg)", "stroke-width", 1.5, "stroke-dasharray", "3 3.6", "stroke-linecap", "round");
            foreach (var (x, y, d) in K.Orte) foreach (var (f, b) in new[] { ("g5", 3.0), ("g1", 1.2) }) Pfad(Ort(g, x, y), d, "fill", f == "g5" ? "none" : "var(--p3)", "stroke", "var(--" + f + ")", "stroke-width", b, "stroke-linejoin", "round", "stroke-linecap", "round");
            Oval(g, 0, -36, 104, 34, "fill", "url(#dunkel)"); Traene(g, K.Ort.X, K.Ort.Y - 8, .95).Setze(1);
        }

        /// <summary>Welten blenden ineinander; nur die sichtbare lebt.</summary>
        void WeltBild(double w, double h, double r, double t, bool an, bool neu)
        {
            double klein = 1 - R.Klemm(gross.V), dunkel = 1 - R.Klemm(sch.V); bool da = klein * dunkel > .02 && !Pro; merkBlatt.Deck = klein * dunkel; merkBlatt.An = da; if (neu) formNr++;
            foreach (var q in welten.Values)
            {
                double v = R.Klemm(q.F.V); if (v != q.Alt) { q.Alt = v; foreach (var e in new[] { q.G, q.M, q.Rg, q.K }) { e.Deck = v; e.An = v > .01; } }
                if (v <= .01) continue; if (q.FormNr != formNr) { q.FormNr = formNr; q.Form?.Invoke(w, h, r); } if (da) q.Leben?.Invoke(t); if (an) q.Land?.Invoke(t);
            }
        }

        // ---------- Ruhe-Teilchen: wenige, langsam, nur rund um den hängenden Tropfen ----------
        string teilStand = ""; Kn[] teil_ = Array.Empty<Kn>();
        void TeilchenBild(double w, double h, double t)
        {
            var o = Wahl.Teilchen; int n = Baukasten.Eigen(Isl, "teilchen") && !Isl.Ruhig && !Pro ? (int)Math.Round(4 * o.Menge) : 0; var (a, b) = n > 0 ? Baukasten.FarbenVon(Isl, "teilchen") : ("", ""); string k = weltId + n + a + b;
            if (k != teilStand)
            {
                teilStand = k; teilG.Leeren(); teilG.OhneSchein(); if (n > 0) teilG.Schein(Isl.Pinsel(a), 2);
                teil_ = Enumerable.Range(0, n).Select(i => { string f = i % 3 == 2 ? b : a; return weltId == "realm" ? Recht(teilG, -1.7, -1.7, 3.4, 3.4, 0, "fill", "var(--sw)", "stroke", f, "stroke-width", .9) : weltId == "hylia" ? Pfad(teilG, TRAENE, "fill", f) : Rund_(teilG, 0, 0, weltId == "arbiter" ? .9 : 1.4, "fill", weltId == "snowpeak" ? "#ffffff" : f); }).ToArray();
            }
            bool fall = weltId == "snowpeak" || weltId == "hylia";
            for (int i = 0; i < teil_.Length; i++) { double l = (4.6 + Rausch(i, 41) * 3) / Math.Max(.1, o.Tempo), p = (t / l + Rausch(i, 17)) % 1, x = w / 2 + (Rausch(i, 23) - .5) * Math.Min(w * .8, 190) + 6 * Math.Sin(p * 5 + i), y = h + (fall ? 6 + 32 * p : 38 - 30 * p); teil_[i].Lage(x, y, p * 130, (weltId == "hylia" ? .34 : 1) * (1 - .4 * p)); teil_[i].Deck = Math.Sin(PI * p) * .75; }
        }

        // ================= Quadrate der Schattenwelt =================
        /// <summary>Grenze, an der die Form in Felder zerfällt: erst zur Mitte, dann wieder hinaus.</summary>
        sealed class Front { public double T, A0, Zu, A1, Auf; public string F; public bool Direkt; }
        Front front;
        static double FrontWert(Front f, double t) { t -= f.T; if (f.Direkt) return R.Misch(f.A0, f.A1, R.Sinus(t / f.Auf)); return t < f.Zu ? R.Misch(f.A0, 20, R.Sinus(t / f.Zu)) : R.Misch(20, f.A1, R.Sinus((t - f.Zu) / f.Auf)); }
        /// <summary>Feste Zufallszahl 0..1 zu zwei ganzen Zahlen.</summary>
        static double Rausch(int a, int b) { unchecked { uint h = (uint)(int)((long)a * 374761393 + (long)b * 668265263) * 1274126177u; h ^= h >> 15; h *= 2246822519u; return (h ^ h >> 13) / 4294967296.0; } }
        const int FELD = 6;
        /// <summary>Ausschnitt aus kleinen Feldern: innen ganz, am Rand lösen sie sich einzeln. k = Felder an der Grenze.</summary>
        static (Geometry D, Geometry K) Felder(double f, double w, double h)
        {
            var d = new StreamGeometry { FillRule = FillRule.Nonzero }; var k = new StreamGeometry(); double c = w / 2; int z = (int)Math.Ceiling((h + 56) / FELD), innen = Math.Max(0, (int)Math.Floor((f - 14) / FELD));
            static void Eck(StreamGeometryContext g, double x, double y, double b, double hh) { g.BeginFigure(new Point(x, y), true, true); g.PolyLineTo(new[] { new Point(x + b, y), new Point(x + b, y + hh), new Point(x, y + hh) }, true, false); }
            using (var gd = d.Open()) using (var gk = k.Open())
            {
                if (innen > 0) Eck(gd, c - innen * FELD, -8, innen * 2 * FELD, z * FELD + .3);
                for (int j = 0; j < z; j++)
                {
                    double y = -8 + j * FELD;
                    foreach (var s in new[] { 1, -1 }) for (int i = innen; i * FELD < Math.Min(f + 14, w / 2 + 26); i++) { double n = i * FELD + Rausch(i * s + 900, j) * 28 - 14; if (n > f) continue; double x = c + (s > 0 ? i * FELD : -(i + 1) * FELD); Eck(gd, x, y, FELD + .3, FELD + .3); if (n > f - 9 && y > -4 && y < h - 2 && i * FELD < w / 2 - 4) Eck(gk, x, y, FELD, FELD); }
                }
            }
            d.Freeze(); k.Freeze(); return (d, k);
        }
        struct Flieger { public double X0, Y0, X1, Y1, Los, An, R, A, S, Dr, G, Weg, Sek; public Kn E; }
        sealed class Wirbel_ { public double T, Tempo, Ab = -1; public Kn G, Hg; public Flieger[] Q, Hoch; }
        readonly List<Wirbel_> wirbel = new List<Wirbel_>();
        void NeuerWirbel(double w0, double h0, double w1, double h1, string f, bool viele, double tempo, double menge)
        {
            var r = R.Zufall(1000 + nr * 77); double A0 = w0 / 2 + 8, A1 = w1 / 2 + 8; int n = (int)Math.Round((viele ? 46 : 28) * menge), m = (int)Math.Ceiling((viele ? 18 : 7) * menge); var b = new Wirbel_ { T = Isl.T, Tempo = tempo, G = Gr(wirbelBlatt), Hg = Gr(steigG), Q = new Flieger[n], Hoch = new Flieger[m] }; var pin = Isl.Pinsel(f); b.G.Schein(pin, 2.5); b.Hg.Schein(pin, 2.5); var gs = new[] { 3.4, 4.6, 6, 7.4 };
            Kn Feld_(Kn wo, double g, double dick) { var e = Recht(wo, -g / 2, -g / 2, g, g, 0, "fill", "var(--sw)", "stroke-width", dick); e.Strich = pin; e.Deck = 0; return e; }
            for (int i = 0; i < n; i++)
            {
                double s = i % 2 == 1 ? 1 : -1, x0 = s * R.Misch(22, A0, Math.Pow(r(), .55)), x1 = s * R.Misch(22, A1, Math.Pow(r(), .5)); var q = new Flieger { X0 = x0, X1 = x1, S = s }; q.Y0 = r() * h0; q.Y1 = 3 + r() * (h1 - 6); q.G = gs[(int)Math.Floor(r() * 4)]; q.Los = .19 * (1 - Math.Abs(x0) / A0) - .02; q.An = .25 + .34 * Math.Abs(x1) / A1 + r() * .05; q.R = 9 + r() * 17; q.A = r() * 6.28; double v = r() < .5 ? -1 : 1; q.Dr = v * (180 + 90 * Math.Floor(r() * 3)); q.E = Feld_(b.G, q.G, 1); b.Q[i] = q;
            }
            for (int i = 0; i < m; i++)
            {
                bool aussen = i % 3 == 0; var q = new Flieger(); if (aussen) { double v = r() < .5 ? -1 : 1; q.X0 = v * (w1 / 2 + 8 + r() * 24); } else q.X0 = (r() - .5) * w1 * .96; q.Y0 = aussen ? h1 * .7 + r() * 28 : h1 + 12 + r() * 26; q.Weg = aussen ? 26 + r() * 20 : 20 + r() * 26; q.Los = .5 + r() * .75; q.Sek = .8 + r() * .7; q.G = 2.6 + r() * 4; q.Dr = 45 + r() * 160; q.E = Feld_(b.Hg, q.G, .9); b.Hoch[i] = q;
            }
            wirbel.Add(b);
        }
        static void Quadrat(Kn e, double x, double y, double s, double a, double o) { if (o <= .01 || s < .02) { e.Deck = 0; return; } e.Lage(x, y, a, s); e.Deck = o; }
        void WirbelBild(double w)
        {
            double c = w / 2;
            for (int i = wirbel.Count - 1; i >= 0; i--)
            {
                var b = wirbel[i]; double t = (Isl.T - b.T) * b.Tempo, weg = b.Ab < 0 ? 1 : 1 - R.Stueck(Isl.T, b.Ab, b.Ab + .14); if (t > 2.8 || weg <= 0) { b.G.Fort(); b.Hg.Fort(); wirbel.RemoveAt(i); continue; }
                foreach (var q in b.Q) { double p = R.Stueck(t, q.Los, q.An), nach = R.Stueck(t, q.An, q.An + .16); if (t < q.Los || nach >= 1) { q.E.Deck = 0; continue; } double m = Math.Sin(PI * p), k = R.Weich(p), a = q.A + q.S * 5.2 * p; Quadrat(q.E, c + R.Misch(q.X0, q.X1, k) + Math.Cos(a) * q.R * m, Math.Max(-3, R.Misch(q.Y0, q.Y1, k) + (Math.Sin(a) * q.R * .8 + 9) * m), (1 + .25 * m) * (1 - nach * .5), q.Dr * (1 - k), R.Klemm((t - q.Los) / .05) * (1 - nach) * weg); }
                foreach (var q in b.Hoch) { double p = R.Stueck(t, q.Los, q.Los + q.Sek); Quadrat(q.E, c + q.X0 + Math.Sin(p * 5 + q.X0) * 2.5, q.Y0 - q.Weg * (1 - Math.Pow(1 - p, 1.7)), 1 - .65 * p, q.Dr * p, p > 0 && p < 1 ? Math.Sin(PI * Math.Pow(p, .6)) * .95 * weg : 0); }
            }
        }

        // ================= Licht: ein Zug aus Quadraten; vorne dicht und hell, hinten lösen sie sich einzeln ab =================
        struct Licht_ { public double S, Los, Ab, Sek, G, V, Weit, Dr, Sch; public Kn E; public int Zu, Farbe; }
        public override Lauf Licht(LichtWunsch o)
        {
            double tempo = Math.Max(.1, o.Tempo); var f = new SolidColorBrush(glut.Z > .5 ? o.B : o.A); f.Freeze(); var weiss = Brushes.White; var sw = Isl.Palette["sw"]; var g = Gr(Isl.LichtBlatt); g.Schein(f, 3);
            double dauer = 1.8 / tempo, nach = .55 / tempo, ganz = dauer + nach + .66; const double RUNDEN = 1.25; var r = R.Zufall(9 + nr); int n = (int)Math.Round(R.Klemm((Isl.W.Z + Isl.H.Z) * 2 * RUNDEN / 5.2 * o.Menge, 60, 380)); double kw = -1, kh = -1, kr = -1; int key = 0; Wegtafel tafel = null; var q = new Licht_[n];
            for (int i = 0; i < n; i++) { double s = (i + .5) / n, los = dauer * Math.Acos(1 - 2 * s) / PI; var k = new Licht_ { S = s, Los = los, Zu = -1 }; k.Ab = o.Alt ? dauer + .12 : los + nach * (.55 + .45 * r()); k.Sek = o.Alt ? .5 : .34 + .3 * r(); k.G = 2.4 + r() * 2.2; k.V = (r() - .5) * 2.4; k.Weit = 6 + r() * 11; k.Dr = (r() - .5) * 260; k.Sch = (r() - .5) * 12; k.E = Recht(g, -k.G / 2, -k.G / 2, k.G, k.G, 0, "stroke-width", 0); k.E.Strich = f; k.E.Fuell = weiss; k.E.Deck = 0; q[i] = k; }
            var spitz = Pfad(g, null, "fill", "none", "stroke", "#fff", "stroke-width", 2.6, "stroke-linecap", "round");
            return Isl.Lauf(ganz, p =>
            {
                double t = p * ganz, a0 = Math.Round(Isl.W.V * 1.5), b0 = Math.Round(Isl.H.V * 1.5), c0 = Math.Round(Isl.R_.V * 1.5); if (tafel == null || a0 != kw || b0 != kh || c0 != kr) { kw = a0; kh = b0; kr = c0; key++; tafel = new Wegtafel(Lichtweg(Isl.W.V, Isl.H.V, Math.Min(Isl.R_.V, Isl.H.V / 2)), true); }
                double u = tafel.Length, ende = u * RUNDEN, kopf = ende * R.Sinus(t / dauer);
                for (int i = 0; i < n; i++)
                {
                    ref var k = ref q[i]; double da = t - k.Los, weg = R.Stueck(t, k.Ab, k.Ab + k.Sek); if (da < 0 || weg >= 1) { if (k.Zu != 0) { k.E.Deck = 0; k.Zu = 0; } continue; }
                    if (da > .2 && weg == 0 && k.Zu == key + 1) continue; k.Zu = da > .2 && weg == 0 ? key + 1 : 1; var z = tafel.At(k.S * ende); double nx = z.Dy, ny = -z.Dx, a = R.Weich(weg), v = k.V + a * k.Weit, neu = 1 - R.Stueck(da, 0, .16);
                    int fa = neu > .45 ? 1 : weg > 0 ? 2 : 3; if (k.Farbe != fa) { k.Farbe = fa; k.E.Fuell = fa == 1 ? weiss : fa == 2 ? sw : f; k.E.Dick = fa == 2 ? .9 : 0; }
                    k.E.Lage(z.X + nx * v - ny * a * k.Sch * .3, Math.Max(-5.5, z.Y + ny * v + a * 3), Math.Atan2(nx, -ny) * 180 / PI + k.Dr * a, (1 + .5 * neu) * (1 - .55 * a)); k.E.Deck = 1 - R.Ein(weg);
                }
                double l = Math.Min(kopf, 22 * Math.Sin(PI * R.Klemm(t / dauer))); if (l > .5 && t < dauer) { spitz.D = tafel.Part(kopf - l, kopf); spitz.Deck = R.Klemm(l / 8); } else spitz.Deck = 0;
            }, null, 0, g.Fort);
        }

        // ================= Kreise: runde Goldfassung mit Dornen, innen eine Lichtträne =================
        /// <summary>Kleines Zusatzstück neben der Seite (für die Katzen): dunkle Fläche im Goldrahmen, Ranken in den Ecken, oben eine Knospe. Die Mitte bleibt frei.</summary>
        public override void Nebenform(Kn k, double w, double h, double r)
        {
            var flaeche = Weg.Rund(w, h, r, 2).Geo(); PfadG(k, flaeche, "fill", "url(#mulde)", "stroke", "var(--g5)", "stroke-width", Je(4, 0)); PfadG(k, flaeche, "fill", "none", "stroke", "url(#rand)", "stroke-width", Je(2.2, 1)); if (Pro) return; PfadG(k, Weg.Rund(w, h, r, 5).Geo(), "fill", "none", "stroke", "var(--linie)", "stroke-width", .5, "opacity", .5);
            Oval(k, w / 2, h - 16, w * .42, 13, "fill", "url(#sch_zw)", "opacity", .34); var oben = new Ranke(Spirale(6, 0, .04, 38, .012, .34, 26), 1.6, .7, new[] { new BlattAn(.24, 1, 4.6, .6), new BlattAn(.46, 1, 4.2, .7) }, 1.2).D(); var seite = new Ranke(Spirale(0, 0, PI / 2 - .02, 29, 0, .4, 24), 1.4, .6, new[] { new BlattAn(.2, 1, 4.2, .6), new BlattAn(.42, 1, 3.6, .7) }, 1.1).D();
            foreach (var y in new[] { 1, -1 }) foreach (var x in new[] { 1, -1 }) { PfadG(Ort(k, w / 2, y > 0 ? 9 : h - 9, x, y), oben, "fill", "url(#filigran)", "opacity", .9); PfadG(Ort(k, x > 0 ? w - 9 : 9, y > 0 ? 34 : h - 34, x, y), seite, "fill", "url(#filigran)", "opacity", .55); }
            Zier(Ort(k, w / 2, 8.6, .8), "M0,-6.4 C1.4,-4 3.4,-2.6 3.2,-.2 C3,1.8 1.2,2.4 0,4.4 C-1.2,2.4 -3,1.8 -3.2,-.2 C-3.4,-2.6 -1.4,-4 0,-6.4 Z"); Traene(k, w / 2, h - 9.5, .7).Setze(1);
        }
        public override void BaueKreis() { Verlaeufe(); gebaut = true; }
        public override void Kreis(Kreis k)
        {
            var d = k.D; string Farbe_() => k.D.Warnt || k.D.Hinweis?.Fehler == true ? "glut" : k.D.Art == "claude" ? "gold" : "zw"; string f = Farbe_(); var s = Gr(k.El); var koerper = Pfad(s, null, "fill", "url(#mulde)", "filter", "drop-shadow(0 2px 5px rgba(0,0,0,.4))");
            var dornen = Enumerable.Range(0, 4).Select(_ => Pfad(s, "M-3.4,1 Q-.9,-.6 0,-4 Q.9,-.6 3.4,1 Z", "fill", "url(#gold)", "stroke", "var(--g5)", "stroke-width", .6)).ToArray(); Kn r1 = Pfad(s, null, "fill", "none", "stroke", "var(--g5)", "stroke-width", 3.2), r2 = Pfad(s, null, "fill", "none", "stroke", "url(#ring)", "stroke-width", Je(2, 1)), r3 = Pfad(s, null, "fill", "none", "stroke", "var(--linie)", "stroke-width", .5, "opacity", .45); if (Pro) { r1.An = r3.An = false; foreach (var e in dornen) e.An = false; }
            Kn hof = Rund_(s, 18, 19, 15, "fill", "url(#sch_" + f + ")"), innen = Gr(s), ring = null; Traene_ tr = null; ImageSource bild = null; string stand = null; double weit = -1, ringR = 14.6;
            void Neu()
            {
                // Bild: runde Fassung mit Fortschritt; Wert: Lichtträne; sonst nur das Zeichen
                f = Farbe_(); hof.Attr("fill", "url(#sch_" + f + ")"); innen.Leeren(); tr = null; ring = null; bild = k.D.Hinweis?.Bild ?? k.D.Bild; string z = k.D.Hinweis?.Z ?? k.D.Z ?? "kreis", eigen = k.D.Symbol is Color sy ? $"#{sy.R:X2}{sy.G:X2}{sy.B:X2}" : null; double? w = k.D.Hinweis != null ? k.D.Hinweis.Wert : k.D.Wert;
                if (bild != null) { var b = Ort(innen, 18, 18); Rundbild(b, bild, 13); ringR = 14.6; if (w.HasValue) ring = Pfad(innen, null, "fill", "none", "stroke", "var(--" + (f == "gold" ? "s2" : f) + ")", "stroke-width", 1.8, "stroke-linecap", "round"); return; }
                if (!w.HasValue) { Strich(Ort(innen, 18, 18), z, 17, f == "glut" ? "var(--glut)" : eigen); return; }
                if (k.D.Art == "countdown" && k.D.Hinweis == null) { string rf = "var(--" + f + ")"; Pfad(innen, null, "fill", "none", "stroke", rf, "stroke-width", 2.2, "opacity", .2).D = new EllipseGeometry(new Point(18, 18), 12.4, 12.4); ring = Pfad(innen, null, "fill", "none", "stroke", rf, "stroke-width", 2.6, "stroke-linecap", "round", "filter", "drop-shadow(0 0 4px " + rf + ")"); ringR = 12.4; if (k.D.Zahl is string zl) { double gz = zl.Length > 2 ? 10 : 13.5; var e = Txt(innen, 4, 18 - gz * .625, 28, zl, gz, "text", true, "center", 700); if (k.D.Symbol is Color cz) e.Farbe = new SolidColorBrush(cz); } else Strich(Ort(innen, 18, 18), z, 13.5, eigen); return; } tr = Traene(innen, 18, 19.4, 1.42, f); var g = Ort(innen, 18, 22.2); string zd = ZeichenWeg(z); foreach (var (st, b, o) in new[] { ("luecke", 6.4, .75), ("text", 3.0, 1.0) }) Pfad(Ort(g, -4.4, -4.4, .366), zd, "fill", "none", "stroke", st == "text" && eigen != null && f != "glut" ? eigen : "var(--" + st + ")", "stroke-width", b, "stroke-linejoin", "round", "stroke-linecap", "round", "opacity", o);
            }
            var t = Gr(k.El); Kn n1 = Txt(t, 37, 3.5, 150, "", 10.5, "text2"), n2 = Txt(t, 37, 15.5, 150, "", 13.5, "text", true, null, 700); double alt = -1; k.Weit = 78;
            k.Bild = zeit =>
            {
                var q = k.D; var h = q.Hinweis; string nun = h != null ? "h|" + h.Wer + "|" + h.Text + "|" + h.Z + "|" + h.Fehler + "|" + (h.Wert.HasValue ? 1 : 0) : q.Z + "|" + q.Name + "|" + q.Text + "|" + q.Warnt + "|" + (q.Wert.HasValue ? 1 : 0);
                if (nun != stand || !ReferenceEquals(bild, h?.Bild ?? q.Bild)) { stand = nun; Neu(); n1.Text = h != null ? h.Wer : q.Name; n2.Text = h != null ? h.Text : q.Text; n1.B = n2.B = 400; double b1 = Math.Max(n1.Textbreite, n2.Textbreite), soll = R.Klemm(b1 + 15, 70, Math.Max(q.Platz, h != null ? 230 : 190)); n1.B = n2.B = soll - 6; Kurz(n1); Kurz(n2); if (weit != soll) { k.Weit = weit = soll; alt = -1; } }
                double b = k.Breite; if (b != alt) { alt = b; var w = Weg.Rund(b, 36, 18, 1).Geo(); koerper.D = r1.D = r2.D = w; r3.D = Weg.Rund(b, 36, 18, 3.8); dornen[0].Lage(b / 2, .6, 0, 1, .86); dornen[1].Lage(b - .6, 18, 90, 1, .86); dornen[2].Lage(b / 2, 35.4, 180, 1, .86); dornen[3].Lage(.6, 18, 270, 1, .86); double o = R.Stueck(k.Auf.V, .45, 1); t.Deck = o; t.An = o > 0; t.Lage(-8 * (1 - o), 0); }
                double wert_ = R.Klemm((h != null ? h.Wert : q.Wert) ?? 0) * R.Klemm(k.Da.V); tr?.Setze(R.Klemm(wert_ + (q.Art == "claude" ? .04 * Math.Sin(zeit * 1.7) : 0))); if (ring != null) ring.D = Kreisbogen(18, 18, ringR, wert_); hof.Deck = .42 + .16 * Math.Sin(zeit * 1.5 + q.Art.Length * 2);
            };
        }
        /// <summary>Kreisstück ab oben im Uhrzeigersinn, v = Anteil 0..1.</summary>
        static Geometry Kreisbogen(double x, double y, double r, double v)
        {
            v = R.Klemm(v); if (v < .004) return Geometry.Empty; if (v > .9995) return new EllipseGeometry(new Point(x, y), r, r); double a = v * 2 * PI - PI / 2; return new Weg().M(x, y - r).A(r, v > .5, true, x + Math.Cos(a) * r, y + Math.Sin(a) * r).Geo();
        }
    }
}
