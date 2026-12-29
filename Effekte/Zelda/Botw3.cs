using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    // Landschaften, Merkmal der Welt an der Kante und die Teilchen
    public sealed partial class Botw
    {
        // ==================== Landschaften (Fläche 560 × 310, unten mittig) ====================
        sealed class Land
        {
            public string Key; public Kn S, Himmel, Sonne, Wolken, Fern, Mitte, Strahl, Nah, VorNah, Vorne, Schreine, Turm, Regen, Schnee, Nebel, Blitz, GrasG;
            public readonly List<(MatrixTransform T, double X, double A)> Gras = new List<(MatrixTransform, double, double)>(); public Action<double> Male; public double C = double.NaN, Ta = double.NaN;
            /// <summary>Umrisse gibt es nur im Dark Mode; Doppel = Flächen, die nur wegen ihres Umrisses da sind.</summary>
            public readonly List<(Kn E, double Dick)> Strich = new List<(Kn, double)>(); public readonly List<Kn> Doppel = new List<Kn>();
            public void Umranden(bool an) { foreach (var (e, d) in Strich) e.Dick = an ? d : 0; foreach (var e in Doppel) e.An = an; }
        }
        List<Land> laender = new List<Land>(); Kn land, landInnen, schleier; readonly RectangleGeometry landForm = new RectangleGeometry(); readonly EllipseGeometry landLoch = new EllipseGeometry(); Feder kamera, turmA, schleierA; readonly Dictionary<string, Feder> himmel = new Dictionary<string, Feder>();

        /// <summary>Weiche Hügel von x = -200 bis 780 um die Höhe y.</summary>
        static string Huegel(double y, double amp, int saat, double schritt = 96)
        {
            var z = R.Zufall(saat); var q = new List<Point>(); for (double x = -200; x <= 780 + schritt; x += schritt) q.Add(new Point(x, y + (z() - .5) * 2 * amp));
            var d = new StringBuilder("M" + Z(q[0].X) + "," + Z(q[0].Y)); for (int i = 1; i < q.Count - 1; i++) d.Append(" Q" + Z(q[i].X) + "," + Z(q[i].Y) + " " + Z((q[i].X + q[i + 1].X) / 2) + "," + Z((q[i].Y + q[i + 1].Y) / 2)); return d + " L780,330 L-200,330 Z";
        }
        static string Laub(double x, double y, double b, double h, int saat, int n = 9)
        {
            var z = R.Zufall(saat); var d = new StringBuilder(); for (int i = 0; i < n; i++) { double a = (double)i / n * P, r = h * (.34 + z() * .2), cx = x - Math.Cos(a) * b * .72, cy = y - Math.Sin(a) * h * .62; string rx = Z(r), ry = Z(r * .9); d.Append("M" + Z(cx - r) + "," + Z(cy) + " a" + rx + "," + ry + " 0 1 1 " + Z(2 * r) + ",0 a" + rx + "," + ry + " 0 1 1 " + Z(-2 * r) + ",0 Z "); }
            return d + "M" + Z(x - b) + "," + Z(y) + " Q" + Z(x) + "," + Z(y - h) + " " + Z(x + b) + "," + Z(y) + " Q" + Z(x) + "," + Z(y + h * .5) + " " + Z(x - b) + "," + Z(y) + " Z";
        }
        static string Tanne(double x, double y, double h)
        {
            var d = new StringBuilder(); for (int i = 0; i < 3; i++) { double o = y - h + i * h * .24, b = h * (.13 + i * .075), u = o + h * .4; d.Append("M" + Z(x) + "," + Z(o) + " L" + Z(x + b) + "," + Z(u) + " L" + Z(x - b) + "," + Z(u) + " Z "); }
            return d + "M" + Z(x - 1.5) + "," + Z(y - h * .2) + " h3 V" + Z(y) + " h-3 Z ";
        }
        /// <summary>Vordergrund je Welt: ein Büschel um seinen Fuß bei 0,0; rand 0..1 = wie weit außen.</summary>
        static string Halm(string art, Func<double> r, double rand)
        {
            var d = new StringBuilder(); switch (art)
            {
                case "gras": for (int j = 0; j < 7; j++) { double x0 = (r() - .5) * 46, hoch = 30 + r() * 34 + rand * 62, n = (r() - .4) * 26; d.Append("M" + Z(x0 - 1.7) + ",0 Q" + Z(x0 + n * .2) + "," + Z(-hoch * .6) + " " + Z(x0 + n) + "," + Z(-hoch) + " Q" + Z(x0 + n * .35 + 2) + "," + Z(-hoch * .55) + " " + Z(x0 + 1.9) + ",0 Z "); } break;
                case "duerr": for (int j = 0; j < 4; j++) { double x0 = (r() - .5) * 34, hoch = 34 + r() * 26 + rand * 48, n = (r() - .3) * 34; d.Append("M" + Z(x0 - .9) + ",0 Q" + Z(x0 + n * .1) + "," + Z(-hoch * .7) + " " + Z(x0 + n) + "," + Z(-hoch) + " Q" + Z(x0 + n * .2 + 1) + "," + Z(-hoch * .6) + " " + Z(x0 + 1.1) + ",0 Z "); } break;
                case "tanne": { double a = (r() - .5) * 20, h = 74 + r() * 20 + rand * 66; d.Append(Tanne(a, 6, h)); a = (r() - .5) * 40 + 24; h = 58 + r() * 20 + rand * 40; d.Append(Tanne(a, 6, h)); break; }
                case "fels": for (int j = 0; j < 3; j++) { double x0 = (r() - .5) * 44, hoch = 26 + r() * 30 + rand * 54, b = 7 + r() * 9; d.Append("M" + Z(x0 - b) + ",4 L" + Z(x0 - b * .5) + "," + Z(-hoch * .7) + " L" + Z(x0 + b * .1) + "," + Z(-hoch) + " L" + Z(x0 + b * .6) + "," + Z(-hoch * .62) + " L" + Z(x0 + b) + ",4 Z "); } break;
                case "schilf": for (int j = 0; j < 5; j++) { double x0 = (r() - .5) * 42, hoch = 40 + r() * 30 + rand * 56, n = (r() - .5) * 12; d.Append("M" + Z(x0 - 1.2) + ",0 L" + Z(x0 + n - .5) + "," + Z(-hoch) + " L" + Z(x0 + n + .8) + "," + Z(-hoch) + " L" + Z(x0 + 1.2) + ",0 Z M" + Z(x0 + n - 2.4) + "," + Z(-hoch - 1) + " l2.6,-7 l2.6,7 l-2.6,4 Z "); } break;
                default:
                    for (int j = 0; j < 3; j++)
                    {
                        double n = (j - 1) * 34 + (r() - .5) * 16, hoch = 48 + r() * 22 + rand * 52; d.Append("M-1.4,0 Q" + Z(n * .2) + "," + Z(-hoch * .8) + " " + Z(n) + "," + Z(-hoch) + " Q" + Z(n * .25 + 3) + "," + Z(-hoch * .7) + " 1.6,0 Z ");
                        for (int k = 2; k < 8; k++) { double u = k / 8.0, x = n * u * u, y = -hoch * (1.6 * u - .6 * u * u), l = 15 * (1 - u * .72); foreach (int v in new[] { 1, -1 }) d.Append("M" + Z(x) + "," + Z(y) + " q" + Z(v * l * .6) + "," + Z(-l * .1) + " " + Z(v * l) + "," + Z(l * .5) + " q" + Z(-v * l * .5) + "," + Z(-l * .05) + " " + Z(-v * l) + "," + Z(-l * .1) + " Z "); }
                    }
                    break;
            }
            return d.ToString();
        }
        static string HalmArt(string key) => key switch { "gerudo" => "duerr", "hebra" => "tanne", "eldin" => "fels", "zora" => "schilf", "faron" => "farn", "korok" => "farn", _ => "gras" };
        const string WOLKE = "M-46,8 C-60,8 -60,-6 -44,-7 C-42,-20 -20,-22 -12,-12 C-2,-26 24,-22 24,-8 C40,-12 54,-4 48,4 C46,8 40,8 36,8 Z";

        /// <summary>Eine Fläche der Landschaft; mehr = weitere Angaben wie bei Svg.</summary>
        Kn Fl(Land l, string d, string farbe, Kn g, params object[] mehr) { var e = Isl.Svg("path", g, new object[] { "d", d, "fill", F(farbe), "stroke", F("strichT"), "stroke-width", striche ? 1.1 : 0 }.Concat(mehr).ToArray()); l.Strich.Add((e, 1.1)); return e; }
        /// <summary>Baumkrone aus vielen Kreisen: nur der äußere Umriss leuchtet, die inneren Linien deckt eine zweite Fläche zu.</summary>
        void Krone(Land l, string d, string farbe, Kn g) { var e = Isl.Svg("path", g, "d", d, "fill", F(farbe), "stroke", F("strichT"), "stroke-width", 2.2); e.An = striche; l.Doppel.Add(e); Isl.Svg("path", g, "d", d, "fill", F(farbe)); }
        Kn Strichweg(Kn g, string d, string farbe, double dick, params object[] mehr) => Isl.Svg("path", g, new object[] { "d", d, "fill", "none", "stroke", F(farbe), "stroke-width", dick }.Concat(mehr).ToArray());
        void LandEinlage(Land l, Func<double, double, Point> ort, Action<Color> male) => Dazu(ort, male, l, torR > 0 ? 1 : 0);

        /// <summary>Was jede Welt zwischen Himmel und Vordergrund zeigt; Rückgabe: Bewegung je Bild.</summary>
        Action<double> Weltbild(Land L)
        {
            switch (L.Key)
            {
                case "gerudo":
                    {
                        Fl(L, "M-200,190 L-40,190 L-30,154 L34,150 L46,190 L92,190 L102,170 L126,168 L133,120 L150,114 L204,116 L213,168 L236,172 L248,192 L322,192 L332,162 L350,158 L357,134 L420,130 L429,160 L452,164 L464,192 L780,192 L780,330 L-200,330 Z", "fern", L.Fern);
                        Fl(L, "M133,120 L150,114 L204,116 L206,126 L131,130 Z M129,146 L209,142 L210,149 L128,153 Z M357,134 L420,130 L422,139 L355,143 Z M352,152 L426,148 L427,154 L351,158 Z M-30,154 L34,150 L36,158 L-32,162 Z", "fernL", L.Fern);
                        Fl(L, "M-200,216 Q-60,178 40,208 Q96,224 150,206 Q230,174 318,210 Q380,228 440,204 Q540,172 780,216 L780,330 L-200,330 Z", "mitte", L.Mitte); Fl(L, "M150,206 Q230,174 318,210 Q262,196 228,232 Q196,204 150,206 Z M440,204 Q540,172 640,198 Q560,192 520,226 Q490,202 440,204 Z M-60,198 Q-10,186 40,208 Q0,204 -20,226 Q-40,200 -60,198 Z", "mitteL", L.Mitte);
                        Fl(L, "M-200,262 Q-60,214 110,250 Q230,274 330,246 Q470,208 780,262 L780,330 L-200,330 Z", "nah", L.Nah);
                        // Hitze: Luft, die über den Dünen flimmert
                        var hitze = Enumerable.Range(0, 4).Select(i => Isl.Svg("path", L.VorNah, "fill", "none", "stroke-width", 1.4, "stroke-linecap", "round", "stroke", F("wolke"))).ToArray();
                        return t => { for (int i = 0; i < 4; i++) { var w = new Weg(); for (int x = 0; x <= 12; x++) { double xx = 60 + i * 118 + x * 9, y = 172 + i % 2 * 13 + 2.2 * Math.Sin(x * 1.1 + t * 3 + i); if (x == 0) w.M(xx, y); else w.L(xx, y); } hitze[i].D = w.Geo(); hitze[i].Deck = .16 + .12 * Math.Sin(t * 1.3 + i * 1.7); } };
                    }
                case "hebra":
                    {
                        // Polarlicht: Bänder, unten hell, oben verlaufend
                        var pa = Isl.Linear(null, 0, 1, 0, 0, false, (0, F("b"), .62), (.35, "#6FF0B8", .3), (1, F("o"), 0)); var band = new[] { (76.0, 58.0, 0.0), (104, 46, 2.1), (58, 40, 4.4) }.Select(q => (E: Isl.Svg("path", L.Himmel, "fill", pa), Y: q.Item1, H: q.Item2, Ph: q.Item3)).ToArray();
                        Fl(L, "M-200,196 L-40,184 L10,150 L36,158 L74,112 L96,96 L112,70 L126,84 L142,76 L170,116 L196,138 L222,130 L258,160 L300,172 L338,140 L362,120 L380,96 L398,112 L416,104 L452,146 L500,166 L560,150 L620,172 L780,180 L780,330 L-200,330 Z", "fern", L.Fern);
                        Fl(L, "M74,112 L96,96 L112,70 L126,84 L142,76 L170,116 L156,112 L148,126 L136,104 L124,122 L114,98 L100,118 L92,108 Z M362,120 L380,96 L398,112 L416,104 L440,132 L424,126 L414,138 L400,122 L388,134 L378,112 Z M10,150 L36,158 L24,166 Z M196,138 L222,130 L240,146 L222,142 Z M560,150 L590,162 L566,160 Z", "fernL", L.Fern);
                        Fl(L, Huegel(206, 12, 4, 120), "mitte", L.Mitte); Fl(L, "M-200,206 Q-60,190 60,206 T300,204 T540,202 T780,206 L780,211 Q660,204 540,208 T300,210 T60,212 T-200,212 Z", "mitteL", L.Mitte); Fl(L, string.Join(" ", new[] { 46, 62, 170, 184, 198, 268, 398, 412, 566, 580 }.Select((x, i) => Tanne(x, 212, 22 + i % 3 * 6))), "nah", L.Mitte); Fl(L, Huegel(246, 9, 12, 130), "nah", L.Nah);
                        return t =>
                        {
                            for (int i = 0; i < 3; i++)
                            {
                                var q = band[i]; var w = new Weg(); var o = new Point[13]; for (int x = 0; x <= 12; x++) { double xx = -40 + x * 54, y = q.Y + 16 * Math.Sin(x * .62 + t * .22 + q.Ph) + 7 * Math.Sin(x * 1.4 - t * .3 + q.Ph); if (x == 0) w.M(xx, y); else w.L(xx, y); o[12 - x] = new Point(xx, y - q.H * (.75 + .25 * Math.Sin(x * .9 + t * .4 + i))); }
                                q.E.D = w.Zug(o, false).Z().Geo(); q.E.Deck = .62 + .22 * Math.Sin(t * .5 + i * 2);
                            }
                        };
                    }
                case "eldin":
                    {
                        var glut = Isl.Svg("ellipse", L.Fern, "cx", 172, "cy", 78, "rx", 120, "ry", 66); glut.Fuell = Isl.Radial(null, .5, .5, .5, false, new[] { (0.0, F("o"), .75), (1.0, F("o"), 0.0) });
                        var rauch = Isl.G(L.Fern); foreach (var (x, y, k, a) in new[] { (176, 52, 1.5, .5), (206, 26, 2.1, .38), (250, 6, 2.6, .28) }) Fl(L, WOLKE, "h2", rauch, "opacity", a).Lage(x, y, 0, k * .8, k * .7);
                        Fl(L, "M-200,198 L-20,188 L58,164 L112,120 L144,82 L154,79 L164,86 L182,85 L196,78 L206,82 L242,122 L300,164 L372,184 L430,168 L470,150 L500,166 L560,186 L780,190 L780,330 L-200,330 Z", "fern", L.Fern); Fl(L, "M112,120 L144,82 L154,79 L164,86 L158,108 L146,104 L138,126 L128,120 L104,146 Z M196,78 L206,82 L242,122 L262,140 L236,132 L220,120 L212,108 Z", "fernL", L.Fern);
                        var lava = Strichweg(L.Fern, "M166,86 L171,104 L163,118 L176,136 L168,152 L182,170 L178,190 M180,86 L186,98 L200,112 L204,130 L222,146 L228,164", "o", 2.4, "stroke-linejoin", "round"); lava.Schein(Isl.Pinsel(F("o")), 4);
                        Fl(L, "M-200,214 L-60,206 L-20,212 L16,196 L62,200 L78,212 L132,206 L176,214 L236,204 L262,210 L300,196 L352,192 L384,206 L440,200 L470,188 L508,196 L540,210 L620,200 L780,208 L780,330 L-200,330 Z", "mitte", L.Mitte); Fl(L, "M16,196 L62,200 L78,212 L40,208 Z M300,196 L352,192 L384,206 L336,204 Z M470,188 L508,196 L540,210 L492,204 Z", "mitteL", L.Mitte);
                        Fl(L, "M-200,248 L-40,238 L30,246 L88,234 L150,244 L214,238 L286,250 L350,240 L420,246 L486,232 L556,242 L640,236 L780,246 L780,330 L-200,330 Z", "nah", L.Nah); var risse = Strichweg(L.Nah, "M88,234 L96,248 L90,260 L106,274 M286,250 L276,262 L290,272 L284,290 M486,232 L480,248 L494,260 M-20,240 L-14,254 L-24,268 M560,242 L570,256 L562,270", "o", 1.7); risse.Schein(Isl.Pinsel(F("o")), 3);
                        return t => { double g = .5 + .5 * Math.Sin(t * 1.1); glut.Deck = .7 + .3 * g; lava.Deck = .8 + .2 * Math.Sin(t * 1.7); risse.Deck = .5 + .35 * g; rauch.Lage(8 * Math.Sin(t * .12), -3 * g); };
                    }
                case "zora":
                    {
                        Fl(L, "M-200,150 L-60,120 L-20,96 L30,104 L58,88 L92,112 L104,150 L122,204 L-200,220 Z M780,140 L640,112 L590,94 L540,106 L500,90 L466,118 L452,156 L434,206 L780,220 Z", "fern", L.Fern); Fl(L, "M-20,96 L30,104 L22,132 L6,116 Z M58,88 L92,112 L104,150 L84,130 L72,108 Z M590,94 L540,106 L552,134 L572,116 Z M500,90 L466,118 L452,156 L476,130 Z", "fernL", L.Fern);
                        var fall = new[] { (56, 100, 204, 9), (84, 128, 206, 5), (488, 104, 206, 9), (520, 118, 206, 5) }.Select(q => Strichweg(L.Fern, "M" + q.Item1 + "," + q.Item2 + " V" + q.Item3, "zeichen", q.Item4, "stroke-dasharray", "26 7 12 5", "opacity", .3)).ToArray();
                        // Leuchtende Bögen: schalten wie jede Einlage von der Ruhefarbe auf Blau
                        var boegen = new[] { (118.0, 2.6, .95, 112.0), (96, 1.6, .7, 92), (74, 1.2, .5, 72) }.Select(q => { double b = q.Item4, h = q.Item1, y = 208 - h * 1.32; return Isl.Svg("path", L.Mitte, "d", "M" + Z(278 - b) + ",208 C" + Z(278 - b) + "," + Z(y) + " " + Z(278 + b) + "," + Z(y) + " " + Z(278 + b) + ",208", "fill", "none", "stroke-width", q.Item2, "opacity", q.Item3); }).ToArray(); var knoten = Isl.Svg("path", L.Mitte, "d", "M278,119 l6,-9 l-6,-9 l-6,9 Z");
                        LandEinlage(L, (w, h) => new Point(w / 2, h - 170), c => { foreach (var e in boegen) e.StrichFarbe(c); knoten.FuellFarbe(c); }); boegen[0].Schein(Isl.Pinsel(F("b")), 4);
                        Fl(L, "M-200,206 H780 V330 H-200 Z", "mitte", L.Mitte); var z = R.Zufall(6); var d = new StringBuilder(); for (int i = 0; i < 40; i++) { double y = 210 + z() * 74, x = -120 + z() * 820, b = 8 + (y - 206) * .5 * z(); d.Append("M" + Z(x) + "," + Z(y) + " h" + Z(b) + " "); } var rippen = Strichweg(L.Mitte, d.ToString(), "fernL", 1.4, "stroke-linecap", "round");
                        var spiegel = Strichweg(L.Mitte, "M166,210 C166,262 390,262 390,210", "b", 2, "stroke-dasharray", "16 5 7 4", "opacity", .35); Fl(L, "M-200,240 L-60,230 L20,246 L70,262 L110,300 L110,330 L-200,330 Z M780,236 L640,226 L560,242 L510,262 L470,300 L470,330 L780,330 Z", "nah", L.Nah);
                        return t => { for (int i = 0; i < 4; i++) fall[i].Versatz = -(t * 46 + i * 13) % 50; rippen.Lage(7 * Math.Sin(t * .5), 0); rippen.Deck = .5 + .18 * Math.Sin(t * .9); spiegel.Lage(2.5 * Math.Sin(t * 1.4), 0); };
                    }
                case "faron":
                    {
                        Fl(L, Huegel(150, 26, 9, 110), "fern", L.Fern); Fl(L, Huegel(176, 14, 22, 84), "fernL", L.Fern, "opacity", .5);
                        foreach (var (x, y, b, h, st) in new[] { (30.0, 188.0, 66.0, 44.0, 1), (168, 196, 52, 36, 2), (300, 184, 58, 46, 3), (430, 190, 60, 40, 4), (560, 186, 66, 46, 5) }) { Fl(L, "M" + Z(x - 5) + "," + Z(y) + " L" + Z(x - 8) + ",236 H" + Z(x + 8) + " L" + Z(x + 4) + "," + Z(y) + " Z", "nah", L.Mitte); Krone(L, Laub(x, y, b, h, st), "mitte", L.Mitte); Krone(L, Laub(x - b * .18, y - h * .3, b * .5, h * .42, st + 20, 6), "mitteL", L.Mitte); }
                        Fl(L, Huegel(222, 7, 15, 90), "mitte", L.Mitte); Fl(L, Huegel(246, 9, 31, 90), "nah", L.Nah);
                        // Lianen hängen von oben herein
                        var ranken = new[] { 18, 120, 352, 470, 548 }.Select((x, i) =>
                        {
                            var b = Isl.G(L.Vorne); var m = new MatrixTransform(1, 0, 0, 1, x, 0); b.Transform = m; double l = 44 + i * 23 % 46; Strichweg(b, "M0,-4 Q" + (i % 2 == 1 ? 7 : -7) + "," + Z(l * .5) + " 0," + Z(l), "gras2", 2);
                            var bl = new StringBuilder(); for (int y = 12; y < l; y += 9) { int v = y / 9 % 2 == 1 ? 1 : -1; bl.Append("M0," + y + " q" + 7 * v + ",-3 " + 9 * v + ",4 q" + -6 * v + ",1 " + -9 * v + ",-4 Z "); } Isl.Svg("path", b, "d", bl.ToString(), "fill", F("gras")); return (m, x);
                        }).ToArray();
                        return t => { for (int i = 0; i < ranken.Length; i++) ranken[i].m.Matrix = new Matrix(1, 0, Math.Tan(2.4 * Math.Sin(t * .8 + i) * P / 180), 1, ranken[i].x, 0); };
                    }
                case "korok":
                    {
                        foreach (var (x, b) in new[] { (-40, 9.0), (24, 12), (92, 8), (150, 11), (404, 10), (462, 13), (520, 8), (580, 12), (640, 9) }) Fl(L, "M" + Z(x - b * .6) + ",-20 L" + Z(x - b) + ",230 H" + Z(x + b) + " L" + Z(x + b * .5) + ",-20 Z", "fern", L.Fern); L.Fern.Deck = .75;
                        var schein = Isl.Svg("ellipse", L.Mitte, "cx", 292, "cy", 170, "rx", 150, "ry", 96); schein.Fuell = Isl.Radial(null, .5, .5, .5, false, new[] { (0.0, F("o"), .5), (1.0, F("b"), 0.0) });
                        // Der große Baum: breiter Stamm mit Wurzeln, weite Krone
                        Fl(L, "M262,240 C266,206 258,180 262,150 C258,130 236,118 220,112 L228,106 C246,110 264,116 274,124 C276,108 272,94 266,82 L276,80 C284,94 288,108 290,120 C300,106 318,96 336,92 L340,100 C326,108 312,122 310,146 C314,180 306,204 322,240 L346,250 H236 Z", "nah", L.Mitte); Krone(L, Laub(282, 92, 132, 74, 11, 12), "mitte", L.Mitte); Krone(L, Laub(256, 66, 70, 38, 13, 8) + Laub(330, 74, 50, 30, 17, 7), "mitteL", L.Mitte);
                        Fl(L, "M280,236 C276,214 278,206 285,196 C292,206 294,214 290,236 Z", "feld", L.Mitte); var licht = Isl.Svg("path", L.Mitte, "d", "M282,236 C279,218 281,210 285,203 C289,210 291,218 288,236 Z", "fill", F("o"));
                        Fl(L, Huegel(236, 7, 8, 110), "mitte", L.Mitte); Fl(L, Huegel(252, 7, 5, 100), "nah", L.Nah); foreach (var (x, y, k) in new[] { (176, 250, 1.0), (196, 254, .7), (412, 246, 1), (70, 244, .8) }) { Fl(L, "M-1.6,0 V-9 H1.6 V0 Z", "fernL", L.Nah).Lage(x, y, 0, k); Fl(L, "M-8,-8 Q0,-19 8,-8 Z", "mitteL", L.Nah).Lage(x, y, 0, k); }
                        var nebel = new[] { (150.0, 20.0, .16), (206, 22, .2) }.Select(q => { var (y, h, a) = q; return Fl(L, "M-300," + Z(y) + " Q-120," + Z(y - h) + " 60," + Z(y) + " T420," + Z(y) + " T860," + Z(y) + " V" + Z(y + h) + " Q640," + Z(y + h * 1.6) + " 420," + Z(y + h) + " T0," + Z(y + h) + " T-300," + Z(y + h) + " Z", "wolke", L.VorNah, "opacity", a); }).ToArray();
                        return t => { schein.Deck = .8 + .2 * Math.Sin(t * .9); licht.Deck = .7 + .3 * Math.Sin(t * 1.3); for (int i = 0; i < 2; i++) nebel[i].Lage(40 * Math.Sin(t * .09 + i * 2), 0); };
                    }
                default:
                    Fl(L, "M-200,214 L-60,206 L4,180 L44,172 L84,142 L110,124 L128,100 L141,91 L151,95 L163,89 L177,106 L197,130 L224,148 L254,161 L290,174 L334,167 L360,152 L388,130 L401,126 L408,142 L416,128 L434,120 L456,142 L490,162 L544,174 L604,168 L780,182 L780,330 L-200,330 Z", "fern", L.Fern);
                    Fl(L, "M128,100 L141,91 L151,95 L163,89 L177,106 L197,130 L182,126 L170,136 L164,112 L152,124 L146,108 L136,122 Z M388,130 L401,126 L408,142 L402,150 L394,140 Z M416,128 L434,120 L456,142 L440,138 L430,148 Z", "fernL", L.Fern);
                    Fl(L, "M-200,214 C30,190 100,198 166,210 S276,220 336,200 S452,190 524,210 S650,218 780,208 L780,330 L-200,330 Z", "mitte", L.Mitte); Fl(L, "M-200,250 C40,222 140,232 226,244 S396,262 480,238 S650,230 780,238 L780,330 L-200,330 Z", "nah", L.Nah); return null;
            }
        }
        Land Landschaft()
        {
            string key = Welt; var s = Isl.G(landInnen); var L = new Land { Key = key, S = s }; var r = R.Zufall(41);
            Isl.Svg("rect", s, "x", -60, "y", -340, "width", 680, "height", 660).Fuell = Isl.Linear(null, 0, 0, 0, 1, false, (.485, F("h1"), 1), (.66, F("h2"), 1), (.8145, F("h3"), 1));
            L.Himmel = Isl.G(s); L.Sonne = Isl.Svg("ellipse", s, "cx", 250, "cy", 176, "rx", 210, "ry", 78); L.Sonne.Fuell = Isl.Radial(null, .5, .5, .5, false, new[] { (0.0, "#FFE3B0", .42), (1.0, "#FFE3B0", 0.0) });
            L.Wolken = Isl.G(s); foreach (var (x, y, k, a) in new[] { (60, 100, 1.5, .16), (330, 96, .9, .18), (420, 92, 1.7, .13), (-150, 110, 1.2, .16), (600, 118, 1.3, .16) }) Isl.Svg("path", L.Wolken, "d", WOLKE, "fill", F("wolke"), "opacity", a).Lage(x, y, 0, k, k * .62);
            L.Fern = Isl.G(s); L.Mitte = Isl.G(s); L.Strahl = Isl.Svg("path", L.Mitte, "d", "M337,122 L334,20 H346 L343,122 Z"); L.Strahl.Fuell = Isl.Linear(null, 0, 1, 0, 0, false, (0, "#FFFFFF", .55), (1, "#FFFFFF", 0)); L.Nah = Isl.G(s); L.VorNah = Isl.G(s); L.Vorne = Isl.G(s); L.Male = Weltbild(L);
            // Turm und Schreine: in jeder Welt dabei, ihr Licht schaltet wie jede Einlage
            L.Schreine = Isl.G(L.Mitte); L.Turm = Isl.G(L.Mitte); Strichweg(L.Turm, "M-9,0 L-5,-66 H5 L9,0 M-8.2,-13 L6.2,-34 M8.2,-13 L-6.2,-34 M-6.6,-34 L5.2,-56 M6.6,-34 L-5.2,-56 M-12,-66 H12 L8,-73 H-8 Z M0,-73 V-86", "fernL", 1.6);
            var lampe = Isl.G(L.Turm); lampe.Innen("<circle cy=\"-79\" r=\"9\" opacity=\".22\"/><circle cy=\"-79\" r=\"5\" opacity=\".35\"/><circle cy=\"-79\" r=\"2.6\"/><path d=\"M-9,-69.5 H9\" stroke-width=\"1.4\"/>"); LandEinlage(L, (w, h) => new Point(w / 2 + 60, h - 183), c => { lampe.FuellFarbe(c); lampe.StrichFarbe(c); });
            if (key != "zora") foreach (var (x, y, k) in key == "korok" ? new[] { (176, 232, .8), (420, 230, .8) } : new[] { (232, 217, 1), (292, 210, .8), (432, 200, .9) })
                {
                    var g = Isl.G(L.Schreine).Lage(x, y, 0, k); Isl.Svg("path", g, "d", "M-7,1 L-5,-5 Q0,-10 5,-5 L7,1 Z", "fill", F("nah")); var c1 = Isl.Svg("circle", g, "cy", -3, "r", 5, "opacity", .3); var c2 = Isl.Svg("circle", g, "cy", -3, "r", 1.9); LandEinlage(L, (w, h) => new Point(w / 2 + x - 280, h + y - 310), c => { c1.FuellFarbe(c); c2.FuellFarbe(c); });
                }
            string Streif(int zahl, string k) { var d = new StringBuilder(); for (int i = 0; i < zahl; i++) { double x = r() * 700 - 60, y = r() * 160; foreach (int v in new[] { -160, 0, 160 }) d.Append("M" + Z(x) + "," + Z(y + v) + " " + k + " "); } return d.ToString(); }
            L.Regen = Strichweg(s, Streif(46, "l-3.4,13"), "zeichen", 1.1, "opacity", 0); L.Schnee = Strichweg(s, Streif(56, "h.02"), "reif", 2.6, "stroke-linecap", "round", "opacity", 0);
            L.Nebel = Isl.G(s); L.Nebel.Deck = 0; foreach (var (y, h) in new[] { (150, 26), (190, 30), (232, 26) }) Isl.Svg("ellipse", L.Nebel, "cx", 280, "cy", y, "rx", 420, "ry", h, "fill", F("wolke"), "opacity", .16);
            L.Blitz = Isl.G(s); L.Blitz.Deck = 0; Isl.Svg("rect", L.Blitz, "x", -60, "y", -340, "width", 680, "height", 660, "fill", "#CDEFFF", "opacity", .3); Isl.Svg("path", L.Blitz, "d", "M214,-10 L196,52 L212,56 L190,112 L204,116 L186,166", "fill", "none", "stroke", "#F2FBFF", "stroke-width", 2.2, "stroke-linejoin", "round");
            // Vordergrund: Büschel, die sich um ihren Fuß neigen
            string art = HalmArt(key); bool fest = art == "fels" || art == "tanne"; L.GrasG = Isl.G(s);
            for (int i = 0; i < 16; i++) { double x = 6 + i * 48 + r() * 22, rand = Math.Min(1, Math.Abs(x - 280) / 280); var m = new MatrixTransform(1, 0, 0, 1, x, 312); var e = Isl.Svg("path", L.GrasG, "d", Halm(art, r, rand), "fill", F(i % 2 == 1 ? "gras" : "gras2")); if (fest) { e.Attr("stroke", F("strichT")).Dick = striche ? .8 : 0; L.Strich.Add((e, .8)); } e.Transform = m; L.Gras.Add((m, x, fest ? .18 : 1)); } if (Pro) L.Sonne.An = L.GrasG.An = L.Turm.An = L.Schreine.An = L.Strahl.An = false;       // nur die Hügel
            s.Dazu(L.Vorne); neu = true; return L;
        }
        void BaueLand()
        {
            land = Isl.G(Isl.Grund).Lage(7, 7); land.Schnitt = landForm; land.An = false; landInnen = Isl.G(land); kamera = Isl.Feder(0, .5, 1); turmA = Isl.Feder(1, .3, 1); schleierA = Isl.Feder(0, .4, 1);
            foreach (var k in new[] { "sonne", "wolken", "regen", "schnee", "nebel", "blitz" }) himmel[k] = Isl.Feder(0, .45, 1); Stimme(WCode, true); laender = new List<Land> { Landschaft() };
            schleier = Isl.Svg("rect", landInnen, "fill", "none"); schleier.Fuell = Isl.Linear(null, 0, 0, 1, 0, false, (0, F("feld"), 1), (.58, F("feld"), 1), (1, F("feld"), 0)); schleier.Deck = 0;       // dunkelt hinter Text ab
        }
        /// <summary>Welt wechseln: die neue Landschaft liegt sofort darüber und blendet weich ein.</summary>
        void NeueLandschaft()
        {
            var alt = laender[laender.Count - 1]; if (alt.Key == Welt) return; var frisch = Landschaft(); landInnen.Dazu(schleier); einlagen = einlagen.Where(e => e.Land != alt).ToList(); laender.Add(frisch); frisch.S.Deck = 0;
            Isl.Lauf(.45, q => frisch.S.Deck = R.Weich(q), null, 0, () => { alt.S.Fort(); laender = laender.Where(l => l != alt).ToList(); });
        }
        /// <summary>Himmel passend zum Wetter-Code.</summary>
        void Stimme(int c, bool sofort = false)
        {
            void Z(string k, double v) { if (sofort) himmel[k].Setze(v); else himmel[k].Ziel(v); }
            Z("sonne", c <= 1 ? 1 : c == 2 ? .7 : .12); Z("wolken", c <= 1 ? .15 : c == 2 ? 1 : 2.1); Z("regen", c >= 51 && c < 70 || c >= 80 && c < 85 || c >= 95 ? 1 : 0); Z("schnee", c >= 71 && c <= 77 || c == 85 || c == 86 ? 1 : 0); Z("nebel", c == 45 || c == 48 ? 1 : 0); Z("blitz", c >= 95 ? 1 : 0);
        }
        void MaleLand(double w, double h)
        {
            double t = Isl.T, c = kamera.V, hr = himmel["regen"].V, hs = himmel["schnee"].V, hb = himmel["blitz"].V; schleier.B = Math.Max(0, w - 14); schleier.H = Math.Max(0, h - 14); schleier.Deck = schleierA.V; schleier.An = schleierA.V > .002;
            foreach (var L in laender)
            {
                string key = L.Key; bool hebra = key == "hebra", faron = key == "faron"; double regen = hebra ? 0 : Math.Max(hr, faron ? .5 : 0), schnee = hebra ? Math.Max(.55, Math.Max(hs, hr)) : hs, blitz = Math.Max(hb, faron ? .7 : 0), ta = turmA.V;
                L.S.Lage(w / 2 - 287, h - 317);
                if (L.C != c)
                {
                    L.C = c; L.Fern.Lage(-c * 14, 0); L.Mitte.Lage(-c * 40, 0); L.Nah.Lage(-c * 70, 0); L.VorNah.Lage(-c * 40, 0); L.GrasG.Lage(-c * 96, 0); double k = M(1, .62, K((c - 1) * 2)), x = 340 + 116 * c; L.Turm.Lage(x, 206, 0, k); L.Schreine.Deck = K(1 - c * 1.4); L.Strahl.Lage(x - 340 * k, 206 - 206 * k, 0, k);
                }
                if (L.Ta != ta) { L.Ta = ta; L.Turm.Deck = ta; }
                L.Wolken.Lage(Math.Sin(t * .05) * 60 - c * 10 + t * .6 % 40, 0); foreach (var (m, x, a) in L.Gras) m.Matrix = new Matrix(1, 0, Math.Tan(a * (3.2 * Math.Sin(t * 1.15 - x * .012) + 1.6 * Math.Sin(t * 2.3 - x * .03) - 2) * P / 180), 1, x, 312); L.Male?.Invoke(t);
                L.Sonne.Deck = himmel["sonne"].V * (key switch { "hebra" => .2, "zora" => .5, "faron" => .45, "korok" => .25, _ => 1 }); L.Wolken.Deck = himmel["wolken"].V * (hebra ? .4 : 1); L.Nebel.Deck = Math.Max(himmel["nebel"].V, key == "korok" ? .5 : 0);
                L.Regen.Deck = regen * .5; if (regen > .01) { double v = t * 260 % 160; L.Regen.Lage(-v * .26, v); } L.Schnee.Deck = schnee * .75; if (schnee > .01) L.Schnee.Lage(Math.Sin(t * .8) * 10, t * 26 % 160);
                double b = t % (hb > .5 ? 4.2 : 6.8); L.Blitz.Deck = blitz * (b < .07 || b > .16 && b < .24 ? 1 : 0); L.Strahl.Deck = (.3 + .08 * Math.Sin(t * 1.4)) * turmA.V;
            }
        }

        // ==================== Merkmal der Welt an der Kante, schon in der Pille zu sehen ====================
        Kn merkmalG, merkmalOben, merkmalUnten; Action<double, double> merkmal; string merkmalKey;
        void BaueMerkmal()
        {
            merkmalG ??= Isl.G(Isl.Grund); merkmalG.Leeren(); var o = merkmalOben = Isl.G(merkmalG); var u = merkmalUnten = Isl.G(merkmalG); merkmalKey = Welt; merkmal = Merkmal(merkmalKey, o, u);
        }
        Kn Pfad(Kn g, string d, string farbe, double a = 1) => Isl.Svg("path", g, "d", d, "fill", farbe[0] == '#' ? farbe : F(farbe), "opacity", a);
        Action<double, double> Merkmal(string key, Kn o, Kn u)
        {
            var d = new StringBuilder(); switch (key)
            {
                case "gerudo": Pfad(u, "M-260,0 V-3 Q-200,-10 -140,-5 T-30,-6 T80,-4 T190,-7 T260,-4 V0 Z", "mitteL"); Strichweg(u, "M-260,-3 Q-200,-10 -140,-5 T-30,-6 T80,-4 T190,-7 T260,-4", "kante", 1, "opacity", .7); return null;
                case "hebra":
                    {
                        void Reif(double tief, int saat, double a) { var r = R.Zufall(saat); var s = new StringBuilder("M-260,0"); for (double x = -260; x < 260;) { double b = 3 + r() * 6, h = 1.5 + r() * r() * tief; s.Append(" L" + Z(x + b * .5) + "," + Z(h) + " L" + Z(x + b) + "," + Z(.8 + r())); x += b; } Pfad(o, s + " L260,0 Z", "reif", a); } Reif(9, 5, .42); Reif(5, 9, .85);
                        Pfad(u, "M-260,0 V-1.4 Q-210,-5 -160,-2.4 T-60,-2.6 T40,-2 T140,-3 T260,-1.6 V0 Z", "reif", .75);
                        var k = Strichweg(o, "M0,0 L15,3 M5,1 L8,6 M9,2 L12,-2 M0,0 L10,11 M4,4 L4,9 M7,7 L12,7 M0,0 L3,16 M1,6 L-2,9 M2,10 L6,12", "reif", 1, "opacity", .8); return (t, w) => k.Lage(-w / 2 + 5, 4);       // Eiskristalle am linken Rand
                    }
                case "eldin":
                    {
                        var r = R.Zufall(8); for (double x = -250; x < 250; x += 26 + r() * 40) { double h = 5 + r() * 5; d.Append("M" + Z(x) + ",0 l" + Z((r() - .5) * 6) + "," + Z(-h * .5) + " l" + Z((r() - .5) * 8) + "," + Z(-h * .5) + " m0,0 l" + Z((r() - .2) * 9) + "," + Z(-1 - r() * 2) + " "); }
                        var e = Strichweg(u, d.ToString(), "o", 1.5, "stroke-linejoin", "round"); e.Schein(Isl.Pinsel(F("o")), 3); var s = Isl.Svg("rect", u, "x", -260, "y", -2.4, "width", 520, "height", 2.4, "fill", F("o")); return (t, w) => { double g = .5 + .5 * Math.Sin(t * 1.3); e.Deck = .55 + .35 * g; s.Deck = .28 + .22 * g; };
                    }
                case "zora":
                    {
                        string W(double a, double y) { var q = new StringBuilder("M-300," + Z(y)); for (int x = -300; x < 300; x += 40) q.Append(" q10," + Z(-a) + " 20,0 t20,0"); return q.ToString(); }
                        var h = Pfad(u, W(3, -6) + " V2 H-300 Z", "b", .2); var v = Pfad(u, W(2.4, -4) + " V2 H-300 Z", "b", .32); var l = Strichweg(u, W(2.4, -4), "zeichen", 1.1, "opacity", .85); return (t, w) => { double a = t * 5 % 40; v.Lage(a, 0); l.Lage(a, 0); h.Lage(-t * 3 % 40, 0); };
                    }
                case "faron":
                    {
                        var r = R.Zufall(14); var d2 = new StringBuilder(); for (double x = -258; x < 258;) { double b = 9 + r() * 20, h = 2 + r() * 5; d.Append("M" + Z(x) + ",0 Q" + Z(x + b * .15) + "," + Z(h * 1.6) + " " + Z(x + b * .5) + "," + Z(h * 1.4) + " T" + Z(x + b) + ",0 Z "); if (r() < .45) d2.Append("M" + Z(x + b * .3) + ",0 q2,3.6 " + Z(b * .3) + ",3.2 t" + Z(b * .3) + ",-3.2 Z "); x += b * (.8 + r() * 1.3); }
                        Pfad(o, d.ToString(), "gras"); Pfad(o, d2.ToString(), "o", .6); Pfad(u, "M-260,0 V-1.6 Q-220,-5 -190,-2 T-120,-2.4 T-40,-1.6 T60,-3 T150,-1.8 T260,-3 V0 Z", "gras2"); return null;
                    }
                case "korok":
                    {
                        var r = R.Zufall(21); for (double x = -258; x < 258;) { double b = 12 + r() * 22; d.Append("M" + Z(x) + ",0 Q" + Z(x + b * .5) + "," + Z(3 + r() * 4) + " " + Z(x + b) + ",0 Z "); x += b * (1 + r() * 1.6); } Pfad(o, d.ToString(), "gras", .8);
                        foreach (var (x, k) in new[] { (-118, .62), (-106, .44), (66, .5), (-214, .7), (150, .6), (206, .5) }) { var g = Isl.G(u).Lage(x, 0, 0, k); Pfad(g, "M-1.6,0 V-9 H1.6 V0 Z", "kante"); Pfad(g, "M-8,-8 Q0,-19 8,-8 Z", "o"); } Pfad(u, "M-260,0 V-6 Q-180,-13 -90,-7 T90,-8 T260,-6 V0 Z", "wolke", .12); return null;
                    }
                default: { var r = R.Zufall(3); for (double x = -256; x < 256; x += 5 + r() * 26) { double h = 4 + r() * 7, n = (r() - .4) * 5; d.Append("M" + Z(x - .9) + ",0 Q" + Z(x) + "," + Z(-h * .6) + " " + Z(x + n) + "," + Z(-h) + " Q" + Z(x + n * .4 + 1) + "," + Z(-h * .5) + " " + Z(x + 1) + ",0 Z "); } Pfad(u, d.ToString(), "#7FA886", .8); return null; }
            }
        }

        // ---------- Teilchen der Welt: im Stein nur ein paar, auf den Seiten mehr ----------
        sealed class Korn { public Kn E; public int I; public double X, Y, Ab, V, Gr, A; }
        sealed class Staubart { public string D, Farbe; public double Strich, A, V, Flackern; /// <summary>(Korn, Weg 0..1, Breite, Höhe, Zeit) → x, y, Drehung.</summary>
            public Func<Korn, double, double, double, double, (double, double, double)> Ort; }
        static string Samen() { var d = "M0,0 L0,9 M-.6,9.6 h1.2"; for (int j = 0; j < 7; j++) { double w = (-150 + j * 20) * P / 180; d += " M0,0 L" + Z(Math.Cos(w) * 7) + "," + Z(Math.Sin(w) * 7); } return d; }
        static readonly Dictionary<string, Staubart> STAUB = new Dictionary<string, Staubart>
        {
            ["hyrule"] = new Staubart { D = Samen(), Strich = .9, Farbe = "t", A = .42, V = .06, Ort = (q, s, w, h, t) => (-14 + (w + 28) * s, q.Y * h - 6 * Math.Sin(s * 7 + q.I), 24 + 16 * Math.Sin(t * .9 + q.I * 2)) },
            ["gerudo"] = new Staubart { D = "M-5,0 H5", Strich = 1.1, Farbe = "kante", A = .5, V = .16, Ort = (q, s, w, h, t) => (-10 + (w + 20) * s, h * (.3 + .68 * q.Y) + 3 * Math.Sin(s * 11 + q.I), 0) },
            ["hebra"] = new Staubart { D = "M0,-3.4 V3.4 M-3,-1.7 L3,1.7 M-3,1.7 L3,-1.7", Strich = 1, Farbe = "reif", A = .7, V = .13, Ort = (q, s, w, h, t) => (w * q.X + 8 * Math.Sin(t * .7 + q.I), -5 + (h + 10) * s, t * 20 + q.I * 40) },
            ["eldin"] = new Staubart { D = "M0,-1.8 L1.3,0 L0,1.8 L-1.3,0 Z", Farbe = "o", A = .95, V = .17, Flackern = 1, Ort = (q, s, w, h, t) => (w * q.X + 9 * Math.Sin(s * 5 + q.I), h + 4 - (h + 8) * s, t * 60 + q.I * 50) },
            ["zora"] = new Staubart { D = "M2,0 A2,2 0 1 1 -2,0 A2,2 0 0 1 2,0", Strich = .9, Farbe = "zeichen", A = .55, V = .11, Ort = (q, s, w, h, t) => (w * q.X + 4 * Math.Sin(s * 9 + q.I), h + 3 - (h + 4) * s, 0) },
            ["faron"] = new Staubart { D = "M0,-4.4 Q3.6,-1 0,4.4 Q-3.6,-1 0,-4.4 Z", Farbe = "o", A = .6, V = .1, Ort = (q, s, w, h, t) => (w * q.X + 12 * Math.Sin(s * 6 + q.I), -6 + (h + 12) * s, 60 * Math.Sin(t * 1.1 + q.I)) },
            ["korok"] = new Staubart { D = "M1.7,0 A1.7,1.7 0 1 1 -1.7,0 A1.7,1.7 0 0 1 1.7,0 M4,0 A4,4 0 1 1 -4,0 A4,4 0 0 1 4,0", Farbe = "o", A = .5, V = .14, Flackern = .6, Ort = (q, s, w, h, t) => (w * q.X + 16 * Math.Sin(t * .31 + q.I * 1.9), h * q.Y + Math.Min(12, h * .2) * Math.Sin(t * .43 + q.I), 0) }
        };
        Kn staubG; Korn[] staub; string staubFarbe; Staubart staubArt;
        void BaueStaub()
        {
            var a = staubArt = STAUB[Welt]; var r = R.Zufall(5); staubG ??= Isl.G(Isl.Grund); staubG.Leeren(); staub = new Korn[34]; staubFarbe = null;
            for (int i = 0; i < 34; i++) { var e = Isl.Svg("path", staubG, "d", a.D, "opacity", 0); e.An = false; if (a.Strich > 0) e.Attr("fill", "none").Attr("stroke-linecap", "round").Dick = a.Strich; var q = staub[i] = new Korn { E = e, I = i }; q.X = .04 + r() * .92; q.Y = .12 + r() * .76; q.Ab = r(); q.V = .75 + r() * .5; q.Gr = .6 + r() * .45; }
        }
        void MaleStaub(double w, double h)
        {
            var a = staubArt; var q = Isl.Wahl.Teilchen; string z = Isl.Zustand; bool gr = Gross(z), weit = Insel.Art(z) == "seite" || z == "wetter"; int n = Pro || !Baukasten.Eigen(Isl, "teilchen") || Isl.Ruhig ? 0 : Math.Min(34, (int)Math.Round((gr ? 14 : z == "musik" ? 7 : z == "ruhe" ? 3 : 5) * (Welt == "korok" ? 1.3 : 1) * q.Menge)); string farbe = q.A ?? F(a.Farbe); double t = Isl.T * q.Tempo;
            if (staubFarbe != farbe) { staubFarbe = farbe; var p = Isl.Pinsel(farbe); foreach (var s in staub) if (a.Strich > 0) s.E.Strich = p; else s.E.Fuell = p; }
            foreach (var s in staub)
            {
                bool soll = s.I < n; if (!soll && s.A == 0) continue; double u = (s.Ab + t * a.V * s.V) % 1; var (x, y, dr) = a.Ort(s, u, w, h, t); double o = !soll ? 0 : a.A * K(Math.Min(1, Math.Min(u * 7, (1 - u) * 7))) * (a.Flackern > 0 ? 1 - a.Flackern * (.5 + .5 * Math.Sin(t * 6 + s.I * 1.7)) * .6 : 1);
                double leise = weit ? M(.34, 1, S(x, 330, 372)) : z == "ruhe" ? .8 : .55; s.A = o; s.E.An = o > 0; s.E.Deck = o * leise; if (o > 0) s.E.Lage(x, y, dr, s.Gr * (gr ? 1 : .68));       // hinter Text zurückhaltend
            }
        }
    }
}
