using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    /// <summary>
    /// Layout „Twilight Princess“: ein geschmiedetes Stück Altgold in der Dämmerung.
    /// Uhrzeit, Herzen, Himmelsbogen, Wetterzeichen und Laterne gibt es nur einmal; sie wandern zwischen den Zuständen.
    /// Tp.cs: Farben, feste Teile, Wechsel, jedes Bild. Tp3.cs: Welten, Quadrate, Licht, Kreise. TpSeiten.cs: Inhalte und Bausteine.
    /// </summary>
    public sealed partial class Tp : Spiel
    {
        public override string Key => "zwie";
        const double PI = Math.PI, SZ = 546;   // Himmel und Landschaft sind 546 breit gezeichnet
        /// <summary>Große Seiten sind so groß wie die der gewohnten Island; DX und DY sagen, wie viel mehr oder weniger als 546 × 248.</summary>
        double SW => Isl.SeiteB; double SH => Isl.SeiteH; double DX => Isl.SeiteB - 546; double DY => Isl.SeiteH - 248;
        const string KOPF = "\"Palatino Linotype\",\"Book Antiqua\",Constantia,serif", LAUF = "\"Sitka Text\",\"Sitka Small\",Constantia,serif";
        static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
        static string F(FormattableString s) => FormattableString.Invariant(s);

        // ================= Farben =================
        static Dictionary<string, string> Lese(string s) => s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(q => q.Split(':')).ToDictionary(q => q[0], q => q[1]);
        static readonly Dictionary<string, string> Hell = Lese("g1:#FFF4CC g2:#E6C270 g3:#B5853A g4:#6B4719 g5:#3A240C linie:#DDB768 text:#FAF0D7 text2:#D2BF95 zw:#4BF0D4 glut:#FF8A4A " +
            "b1:#2A1F1C b2:#17110F b3:#0B090C seite:#120E11 luecke:#1B1310 grav:#4A2F10 f1:#3A2A1E f2:#130D0B sw:#050507 p1:#4B3A25 p2:#33261A p3:#241A12 prand:#8D6C3E " +
            "h1:#FF8B72 h2:#D42A35 h3:#8E1022 hleer:#2B1A17 s1:#FFF7D0 s2:#FFC95A s3:#E88A2C regen:#8FEBDD berg1:#1C2230 berg2:#0E0D14 brand:#0E0D14 spur:#0F0A0A land:#1C2230 landl:#4BF0D4 " +
            "fh1:#1A2444 fh2:#B8683C knopf1:#FFB07A knopf2:#E8682A knopft:#1E0E05 fenster:#FFC668 rost:#000000 fehler:#FF6A5C");
        /// <summary>Dark Mode: schwarzer Grund, nur die zwei Leuchtfarben der Welt.</summary>
        static Dictionary<string, string> DunkelTafel(string t, string o)
        {
            var f = Hell.Keys.ToDictionary(k => k, k => "#000000");
            foreach (var k in "g1 g2 g3 g4 linie text zw prand regen brand landl".Split(' ')) f[k] = t;
            foreach (var k in "glut h1 h2 h3 s1 s2 s3 knopf1 knopf2 fenster fehler".Split(' ')) f[k] = o;
            f["text2"] = Farben.Mische(t, "#000000", .18); return f;
        }
        WeltFarben WeltJetzt => WeltFarben.Von(Key, Wahl.Welt);
        Dictionary<string, string> TafelVoll()
        {
            var w = WeltJetzt; if (Isl.Dunkel) return DunkelTafel(w.A, w.B);
            var f = new Dictionary<string, string>(Hell) { ["zw"] = w.A, ["glut"] = w.B, ["regen"] = Farben.Mische(w.A, "#ffffff", .4) };
            if (w.Key != "realm") { f["knopf1"] = Farben.Mische(w.B, "#ffffff", .32); f["knopf2"] = Farben.Mische(w.B, "#000000", .06); }
            foreach (var p in WeltTafel(w.Key).F) f[p.Key] = p.Value;
            return f;
        }

        bool gebaut, dunkelWar; Lauf farbLauf;
        sealed class EigenStop { public GradientStop S; public Color Hell, Von, Nach; public bool Band; }
        readonly List<EigenStop> eigenStops = new List<EigenStop>();
        /// <summary>Farben laufen in 0,34 s über; alles hängt an Farb-Namen, gezeichnet wird nichts neu.</summary>
        public override void Farbe()
        {
            if (!gebaut) { Isl.Palette.Setze(Tafel()); return; }
            if (Isl.NurKreis) { Isl.Palette.Ziele(Tafel()); farbLauf?.Stopp(); farbLauf = Isl.Lauf(.34, Isl.Palette.Mische, R.Weich); return; }
            Isl.Palette.Ziele(Tafel()); var w = WeltJetzt.Key; if (weltId != w) WeltNeu(w, false);
            StopZiele(); farbLauf?.Stopp(); farbLauf = Isl.Lauf(.34, p => { Isl.Palette.Mische(p); StopMische(p); }, R.Weich);
            if (dunkelWar != Isl.Dunkel) DunkelNeu(false);
            himStand.Weg(); bk.Weg(); pk.Weg();
        }
        void StopZiele() { var tint = WeltTafel(WeltJetzt.Key).Himmel; foreach (var q in eigenStops) { q.Von = q.S.Color; q.Nach = Isl.Dunkel ? Colors.Black : Ruhe(q.Band && tint != null ? Farben.Mische(q.Hell, tint[1], .22) : q.Hell); } }
        void StopMische(double p) { foreach (var q in eigenStops) q.S.Color = Farben.Mische(q.Von, q.Nach, p); }
        void DunkelNeu(bool sofort)
        {
            dunkelWar = Isl.Dunkel; himAlt = himJetzt; if (!sofort) himWeich.Setze(0); himWeich.Ziel(1); schein.An = sterne.An = !Isl.Dunkel; land.Deck = Isl.Dunkel ? .62 : 1; r1.An = !Isl.Dunkel && !Pro; r2.Dick = Pro ? 1 : Isl.Dunkel ? 1.5 : 2.1;
        }

        void Lin(string id, double x1, double y1, double x2, double y2, bool fest, params (double, string, double)[] s) { var g = Isl.Linear(id, x1, y1, x2, y2, fest, s); double dx = x2 - x1, dy = y2 - y1; if (!fest && dx != 0 && dy != 0) { g.StartPoint = new Point(0, 0); g.EndPoint = new Point(0, 1); g.RelativeTransform = new MatrixTransform(1, -dx / dy, 0, (dx * dx + dy * dy) / dy, 0, y1 + x1 * dx / dy); } }   // schräg wie in SVG: das Gefälle dehnt sich mit der Fläche
        void LinV(string id, params (double, string, double)[] s) => Isl.Linear(id, 0, 0, 0, 1, false, s);
        void Rad(string id, double cy, double r, params (double, string, double)[] s) => Isl.Radial(id, .5, cy, r, false, s);
        /// <summary>Verläufe, die alle Teile gemeinsam benutzen (auch die Kreise).</summary>
        void Verlaeufe()
        {
            LinV("gold", (0, "g1", 1), (.35, "g2", 1), (.7, "g3", 1), (1, "g4", 1));
            Isl.Linear("goldS", 0, 0, 5, 20, true, (0, "g1", 1), (.5, "g2", 1), (1, "g3", 1)).SpreadMethod = GradientSpreadMethod.Reflect;
            double fz = Je(1, .3); Isl.Linear("filigran", 0, -6, 3, 8, true, (0, "g1", fz), (.3, "g2", fz), (.62, "g3", fz), (1, "g4", fz)).SpreadMethod = GradientSpreadMethod.Reflect;
            Lin("ring", 0, 0, 1, 1, false, (0, "g1", 1), (.22, "g2", 1), (.46, "g4", 1), (.6, "g2", 1), (.74, "g1", 1), (.88, "g3", 1), (1, "g4", 1));
            Lin("rand", 0, 0, .16, 1, false, (0, "g1", 1), (.16, "g2", 1), (.42, "g4", 1), (.58, "g3", 1), (.8, "g1", 1), (.92, "g3", 1), (1, "g4", 1));
            LinV("sonne", (0, "s1", 1), (.5, "s2", 1), (1, "s3", 1)); LinV("herz", (0, "h1", 1), (.5, "h2", 1), (1, "h3", 1)); Lin("perg", 0, 0, .2, 1, false, (0, "p1", 1), (.5, "p2", 1), (1, "p3", 1));
            LinV("goldknopf", (0, "g1", 1), (.35, "g2", 1), (1, "g3", 1)); LinV("knopf", (0, "knopf1", 1), (1, "knopf2", 1)); LinV("zimmer", (0, "fh1", 1), (1, "fh2", 1)); Lin("glas", 0, 0, .4, 1, false, (0, "fh1", 1), (.6, "f1", 1), (1, "f2", 1)); LinV("wiese", (0, "zw", .5), (1, "zw", 0));
            Rad("mulde", .35, .7, (0, "f1", 1), (1, "f2", 1));
            Rad("tr_zw", .68, .6, (0, "#F4FFFB", 1), (.42, "zw", 1), (1, "zw", .72)); Rad("tr_glut", .68, .6, (0, "#FFF3DC", 1), (.42, "glut", 1), (1, "glut", .75)); Rad("tr_gold", .68, .62, (0, "s1", 1), (.5, "s2", 1), (1, "s3", 1));
            Rad("sch_zw", .5, .5, (0, "zw", .5), (1, "zw", 0)); Rad("sch_glut", .5, .5, (0, "glut", .62), (1, "glut", 0)); Rad("sch_gold", .5, .5, (0, "s2", .6), (1, "s2", 0));
        }

        // ================= Kleine Helfer =================
        Kn Gr(Kn wo, string tr = null) { var g = Isl.G(wo); if (tr != null) g.Attr("transform", tr); return g; }
        /// <summary>Gruppe an einer festen Stelle.</summary>
        Kn Ort(Kn wo, double x, double y, double sx = 1, double sy = double.NaN) => Isl.G(wo).Lage(x, y, 0, sx, sy);
        Kn Pfad(Kn wo, string d, params object[] w) { var k = Isl.Svg("path", wo, w); if (!string.IsNullOrEmpty(d)) k.Attr("d", d); return k; }
        Kn PfadG(Kn wo, Geometry d, params object[] w) { var k = Isl.Svg("path", wo, w); if (d != null) k.D = d; return k; }
        Kn Rund_(Kn wo, double cx, double cy, double r, params object[] w) { var k = Isl.Svg("circle", wo, w); k.Cx = cx; k.Cy = cy; k.Rund = r; return k; }
        Kn Oval(Kn wo, double cx, double cy, double rx, double ry, params object[] w) { var k = Isl.Svg("ellipse", wo, w); k.Cx = cx; k.Cy = cy; k.Rx = rx; k.Ry = ry; return k; }
        Kn Recht(Kn wo, double x, double y, double b, double h, double r, params object[] w) { var k = Isl.Svg("rect", wo, w); k.X = x; k.Y = y; k.B = Math.Max(0, b); k.H = Math.Max(0, h); k.Rund = r; return k; }
        Kn Kasten(Kn wo, double x, double y, double b, double h) { var e = Isl.El(null, wo); e.Links = x; e.Oben = y; e.B = Math.Max(0, b); e.H = Math.Max(0, h); return e; }
        /// <summary>Text an einer festen Stelle; g = Größe, f = Farbe aus der Palette, kopf = Überschriften-Schrift.</summary>
        Kn Txt(Kn wo, double x, double y, double w, string text, double g = 12, string f = "text", bool kopf = false, string a = null, int b = 400)
        {
            var e = Isl.El(null, wo, text ?? ""); e.Links = x; e.Oben = y; e.B = Math.Max(1, w); e.H = g * 1.25; e.Attr("font-family", kopf ? KOPF : LAUF); e.Gr = g; if (b != 400) e.Attr("font-weight", b == 700 ? "700" : "600");
            if (a != null) e.Attr("text-align", a); e.Farbe = Isl.Palette[f]; e.Attr("white-space", "nowrap"); return e;
        }
        static Kn Kurz(Kn e) { e.Attr("text-overflow", "ellipsis"); return e; }
        Kn Schatten(Kn e, string s = "0 1px 3px rgba(0,0,0,.8)") { e.Attr("text-shadow", s); return e; }
        /// <summary>Merkt sich Zahlen und sagt, ob sich etwas geändert hat (auf 0,005 genau).</summary>
        sealed class Merker { double[] a = Array.Empty<double>(); public bool Neu(params double[] v) { bool n = a.Length != v.Length; for (int i = 0; !n && i < v.Length; i++) n = !(Math.Abs(a[i] - v[i]) < .005); if (n) a = v; return n; } public void Weg() => a = Array.Empty<double>(); }

        // ================= Form: runde Ecken, geschweifte Spitzen an den Seiten, hängende Spitze unten =================
        Geometry Umriss(double w, double h, double r, double i = 0)
        {
            if (Pro) return Weg.Rund(w, h, r, i).Geo();   // glatt, ohne Spitzen
            double s = R.Klemm(h * .2, 7, 15), e = 6, m = h / 2, x = w - i, y = h - i, c = w / 2, bs = 24, be = 4, q = Math.Max(1, Math.Min(r, m - s) - i), ee = e - i * .4;
            return new Weg().M(c, i).L(x - q, i).A(q, false, true, x, i + q).L(x, m - s).C(x, m - s * .38, x + ee * .3, m - .7, x + ee, m).C(x + ee * .3, m + .7, x, m + s * .38, x, m + s).L(x, y - q).A(q, false, true, x - q, y)
                .L(c + bs, y).C(c + bs * .4, y, c + 2, y + be * .3, c, y + be).C(c - 2, y + be * .3, c - bs * .4, y, c - bs, y).L(i + q, y).A(q, false, true, i, y - q).L(i, m + s).C(i, m + s * .38, i - ee * .3, m + .7, i - ee, m).C(i - ee * .3, m - .7, i, m - s * .38, i, m - s).L(i, i + q).A(q, false, true, i + q, i).Z().Geo();
        }
        Geometry formG; double formW, formH, formR;
        public override Geometry Formweg(double w, double h, double r) { if (formG == null || formW != w || formH != h || formR != r) { formG = Umriss(w, h, r, .8); formW = w; formH = h; formR = r; } return formG; }
        public override Geometry Lichtweg(double w, double h, double r) => Umriss(w, h, r, .4);
        public override Thickness Ueberstand => new Thickness(8, 5, 8, 20);

        // ================= Ranken: eine Linie mit Dicke, Blättern und Kugel =================
        struct BlattAn { public double T, G, W; public int S; public BlattAn(double t, int s, double g, double w = .8) { T = t; S = s; G = g; W = w; } }
        static List<Point> Spirale(double x, double y, double a, double l, double c0, double c1, int n = 26)
        {
            var p = new List<Point> { new Point(x, y) }; double ds = l / n;
            for (int i = 0; i < n; i++) { double t = i / (double)n; x += Math.Cos(a) * ds; y += Math.Sin(a) * ds; a += R.Misch(c0, c1, Math.Pow(t, 1.6)) * ds; p.Add(new Point(x, y)); }
            return p;
        }
        BlattAn[] WechselBlatt(int n, double von, double bis, double g, double w = .8) => Enumerable.Range(0, Pro ? 0 : Math.Max(0, n)).Select(i => new BlattAn(R.Misch(von, bis, n > 1 ? i / (n - 1.0) : 0), i % 2 == 1 ? -1 : 1, g * (1 - .18 * (i % 3)), w)).ToArray();
        sealed class Ranke
        {
            readonly IList<Point> p; public readonly double[] T; public readonly double L; readonly double b0, b1, kugel; readonly BlattAn[] bl;
            public Ranke(IList<Point> pts, double b0 = 1.6, double b1 = .5, BlattAn[] blaetter = null, double kugel = 0)
            {
                p = pts; this.b0 = b0; this.b1 = b1; bl = blaetter ?? Array.Empty<BlattAn>(); this.kugel = kugel; T = new double[p.Count];
                for (int i = 1; i < p.Count; i++) T[i] = T[i - 1] + (p[i] - p[i - 1]).Length;
                L = Math.Max(1e-6, T[p.Count - 1]); for (int i = 0; i < T.Length; i++) T[i] /= L;
            }
            public (double X, double Y, double A) Bei(double u)
            {
                u = R.Klemm(u); int i = 1; while (i < T.Length - 1 && T[i] < u) i++; double d = T[i] - T[i - 1], f = (u - T[i - 1]) / (d == 0 ? 1 : d); var a = p[i - 1]; var b = p[i];
                return (R.Misch(a.X, b.X, f), R.Misch(a.Y, b.Y, f), Math.Atan2(b.Y - a.Y, b.X - a.X));
            }
            /// <summary>Nur das gewachsene Stück 0..1.</summary>
            public Geometry D(double g = 1)
            {
                if (g <= .004) return Geometry.Empty;
                var li = new List<Point>(T.Length + 1); var re = new List<Point>(T.Length + 1);
                void Punkt(double u) { var (x, y, a) = Bei(u); double b = R.Misch(b0, b1, u) * Math.Min(1, (g - u) / .08 + .12) / 2, s = Math.Sin(a), c = Math.Cos(a); li.Add(new Point(x + s * b, y - c * b)); re.Add(new Point(x - s * b, y + c * b)); }
                foreach (var u in T) { if (u >= g) break; Punkt(u); }
                Punkt(Math.Min(g, 1)); re.Reverse();
                var geo = new StreamGeometry { FillRule = FillRule.Nonzero };
                using (var k = geo.Open())
                {
                    k.BeginFigure(li[0], true, true); if (li.Count > 1) k.PolyLineTo(li.GetRange(1, li.Count - 1), true, false); k.PolyLineTo(re, true, false);
                    foreach (var b in bl)
                    {
                        double q = R.Aus(R.Stueck(g, b.T, b.T + .14)); if (q < .03) continue; var (x, y, a) = Bei(b.T); double w = a + b.S * b.W, l = b.G * q, c = Math.Cos(w), n = Math.Sin(w), h = l * .34;
                        Point P(double u, double v) => new Point(x + c * l * u - n * h * v, y + n * l * u + c * h * v);
                        k.BeginFigure(P(0, 0), true, true); k.BezierTo(P(.2, .95 * b.S), P(.62, .85 * b.S), P(1, -.15 * b.S), true, false); k.BezierTo(P(.7, -.5 * b.S), P(.3, -.55 * b.S), P(0, 0), true, false);
                    }
                    double kr = kugel * R.Stueck(g, .9, 1); if (kr > .05) { var (x, y, _) = Bei(1); var z = new Size(kr, kr); k.BeginFigure(new Point(x - kr, y), true, true); k.ArcTo(new Point(x + kr, y), z, 0, true, SweepDirection.Counterclockwise, true, false); k.ArcTo(new Point(x - kr, y), z, 0, true, SweepDirection.Counterclockwise, true, false); }
                }
                geo.Freeze(); return geo;
            }
        }

        // ================= Zeichen =================
        const string HERZ = "M6,11.2 C1.6,8 .5,5.7 .5,3.8 C.5,2 1.9,.8 3.3,.8 C4.5,.8 5.5,1.5 6,2.7 C6.5,1.5 7.5,.8 8.7,.8 C10.1,.8 11.5,2 11.5,3.8 C11.5,5.7 10.4,8 6,11.2 Z";
        const string TRAENE = "M0,-7.4 C1.1,-3.6 4.9,-1.4 4.9,2.5 A4.9,4.9 0 0 1 -4.9,2.5 C-4.9,-1.4 -1.1,-3.6 0,-7.4 Z";   // 9,8 breit, 14,8 hoch
        const string WOLKE = "M5.6,19 C1.6,19 1,14.2 4.4,13.2 C3.6,9 8.4,7 10.7,9.6 C12.3,5.8 18.6,6.4 18.9,11.4 C23.2,11.6 23.4,19 18.9,19 Z";
        const string RINGE = "M7.4,16.6 C4.9,16.2 5.2,12.9 7.4,12.9 C9.3,12.9 9.5,15.2 8,15.3 M12.4,16.7 C17.6,17.6 18.9,10.4 14.9,9.8 C12,9.5 11.5,13.4 13.8,13.8 C15.4,14 15.7,12.2 14.7,11.9";
        const string BLUETE = "M0,.6 C-3.2,-1.8 -3.2,-5.6 0,-7 C3.2,-5.6 3.2,-1.8 0,.6 Z";
        static string Strahl(double a, double von, double bis, double b)
        {
            double c = Math.Cos(a), s = Math.Sin(a); string P(double r, double q) => Weg.Z2(12 + c * r - s * q) + "," + Weg.Z2(12 + s * r + c * q); double m = R.Misch(von, bis, .45);
            return "M" + P(von, -b) + " Q" + P(m, -b * .55) + " " + P(bis, 0) + " Q" + P(m, b * .55) + " " + P(von, b) + " Q" + P(von + .7, 0) + " " + P(von, -b) + " Z";
        }
        static readonly string SONNE = string.Join(" ", Enumerable.Range(0, 8).Select(i => Strahl(i * PI / 4 - PI / 2, 5.9, i % 2 == 1 ? 9.6 : 11.8, i % 2 == 1 ? 1.5 : 1.9)));
        static readonly Dictionary<int, string> wetterText = new Dictionary<int, string>();
        /// <summary>Wettersymbol, graviertes Gold mit Lichtkante, Fläche 24 × 24.</summary>
        static string Wz(int code, bool tag = true)
        {
            int key = code * 2 + (tag ? 1 : 0); if (wetterText.TryGetValue(key, out var fertig)) return fertig;
            const string grav = "fill=\"none\" stroke=\"var(--grav)\" stroke-width=\"1.15\" stroke-linecap=\"round\"";
            string sonne = "<path d=\"" + SONNE + "\" fill=\"url(#sonne)\"/><circle cx=\"12\" cy=\"12\" r=\"4.9\" fill=\"url(#sonne)\"/><circle cx=\"12\" cy=\"12\" r=\"2.9\" fill=\"none\" stroke=\"var(--grav)\" stroke-width=\".9\" opacity=\".75\"/>";
            string mond = "<path d=\"M14.2,2.6 A9.6,9.6 0 1 0 21.4,15 C15.8,16.8 11.2,10 14.2,2.6 Z\" fill=\"url(#gold)\"/><path d=\"M8.4,8.2 C6.4,11.6 7.4,16.4 11,18.4\" " + grav + " opacity=\".7\"/><path d=\"M18.8,3.4 L19.7,6.2 L22.3,7.1 L19.7,8 L18.8,10.8 L17.9,8 L15.3,7.1 L17.9,6.2 Z\" fill=\"url(#sonne)\"/>";
            string licht = tag ? sonne : mond, i;
            string W(string tr, string g = "1.15") => "<g transform=\"" + tr + "\"><path d=\"" + WOLKE + "\" fill=\"url(#gold)\" stroke=\"var(--luecke)\" stroke-width=\"1.6\" paint-order=\"stroke\"/><path d=\"" + RINGE + "\" fill=\"none\" stroke=\"var(--grav)\" stroke-width=\"" + g + "\" stroke-linecap=\"round\"/></g>";
            string T(string x, string y, string s) => "<path transform=\"translate(" + x + "," + y + ") scale(" + s + ")\" d=\"" + TRAENE + "\" fill=\"var(--regen)\"/>";
            if (code <= 1) i = licht;
            else if (code == 2) i = "<g transform=\"translate(7.6,-2.4) scale(.76)\">" + licht + "</g>" + W("translate(-1.4,4) scale(.92)");
            else if (code == 3) i = W("translate(7.6,-2.4) scale(.68)", "1.3") + W("translate(-1.4,4) scale(.92)");
            else if (code == 45 || code == 48) i = "<path d=\"M3,8.4 H14.6 C19.4,8.4 19.2,3 15.4,3.4 C13.2,3.7 13.2,6.4 15.2,6.4 M6,12.6 H21.4 M2.6,16.8 H15.4 C19.6,16.8 19.6,21.6 16,21.4 C14.2,21.2 14.2,19 15.8,19\" fill=\"none\" stroke=\"url(#gold)\" stroke-width=\"2\" stroke-linecap=\"round\"/>";
            else if (code >= 95) i = W("translate(.4,-4.4) scale(.95)") + "<path d=\"M13.8,11.4 L7.4,18.2 L11.4,18.2 L9.4,23.8 L17,16.2 L12.8,16.2 L15,11.4 Z\" fill=\"var(--glut)\" stroke=\"var(--luecke)\" stroke-width=\"1.6\" paint-order=\"stroke\"/>";
            else if (Schnee(code)) i = string.Concat(new[] { 0, 60, 120 }.Select(a => "<g transform=\"rotate(" + a + " 12 12)\"><path d=\"M12,.8 L13.2,3.8 L12.7,12 L13.2,20.2 L12,23.2 L10.8,20.2 L11.3,12 L10.8,3.8 Z\" fill=\"url(#gold)\"/><path d=\"M8.8,3.6 L12,7 L15.2,3.6 M8.8,20.4 L12,17 L15.2,20.4\" fill=\"none\" stroke=\"url(#gold)\" stroke-width=\"1.5\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/></g>")) + "<circle cx=\"12\" cy=\"12\" r=\"1.9\" fill=\"var(--grav)\"/>";
            else i = (code >= 80 ? "<g transform=\"translate(9,-3) scale(.62)\">" + licht + "</g>" : "") + W("translate(.4,-4.6) scale(.95)") + (code >= 80 ? T("8.4", "19.4", ".5") + T("15", "20", ".5") : T("5.8", "19", ".46") + T("11.8", "20.6", ".5") + T("17.8", "19", ".46"));
            return wetterText[key] = i;
        }
        static bool Schnee(int c) => c >= 71 && c <= 77 || c == 85 || c == 86;
        /// <summary>Kurzes Wort zum Wetter-Code.</summary>
        static string WetterWort(int c) => c <= 0 ? "Klar" : c == 1 ? "Meist klar" : c == 2 ? "Teils bewölkt" : c == 3 ? "Bewölkt" : c == 45 || c == 48 ? "Nebel" : c >= 95 ? "Gewitter" : c == 85 || c == 86 ? "Schneeschauer" : Schnee(c) ? "Schnee" : c >= 80 ? "Schauer" : c <= 57 ? "Nieselregen" : "Regen";
        static string Art_(int c) => c >= 95 ? "Gewitter" : Schnee(c) ? "Schnee" : c >= 51 ? "Regen" : null;
        /// <summary>„Regen ab 17 Uhr“, „Regen bis 18 Uhr“ oder „Heute trocken“; null ohne Wetter.</summary>
        string Aussicht()
        {
            var s = D.Stunden; if (s.Count < 2) return null; string jetzt = Art_(s[1].Code);
            if (jetzt != null) { for (int i = 2; i < s.Count; i++) if (Art_(s[i].Code) == null) return jetzt + " bis " + s[i].H + " Uhr"; return jetzt + " bleibt"; }
            for (int i = 2; i < s.Count; i++) if (Art_(s[i].Code) is string a) return a + " ab " + s[i].H + " Uhr";
            return "Es bleibt trocken";
        }

        static readonly Dictionary<string, string> Linien = new Dictionary<string, string>   // eigene Strichzeichen, 24 × 24
        {
            ["Notiz"] = "M19.8,3.6 C12,4 7.4,8.6 6.4,15.6 M6.4,15.6 C13.2,15.4 18.8,11 19.8,3.6 M4.4,20.6 C5.4,16.6 9.4,12 14.6,8.4 M11.4,20.4 H19.4",
            ["Timer"] = "M6.4,3.4 H17.6 M6.4,20.6 H17.6 M8,3.4 C8,8.4 11.2,9.8 11.2,12 C11.2,14.2 8,15.6 8,20.6 M16,3.4 C16,8.4 12.8,9.8 12.8,12 C12.8,14.2 16,15.6 16,20.6 M10.4,18.2 H13.6",
            ["Kopieren"] = "M9,8 H19.6 V20.6 H9 Z M15,8 V3.4 H4.4 V16 H9 M12,12.2 H16.6 M12,16 H16.6",
            ["GitHub"] = "M7,8.2 V15.8 M17,10.8 C17,14.6 7,12.2 7,15.8 M9.3,5.8 A2.3,2.3 0 1 1 4.7,5.8 A2.3,2.3 0 1 1 9.3,5.8 M9.3,18.2 A2.3,2.3 0 1 1 4.7,18.2 A2.3,2.3 0 1 1 9.3,18.2 M19.3,8.4 A2.3,2.3 0 1 1 14.7,8.4 A2.3,2.3 0 1 1 19.3,8.4",
            ["Büro"] = "M3.6,8 H20.4 V19.2 H3.6 Z M9,8 V4.8 H15 V8 M3.6,12.4 C8,15 16,15 20.4,12.4 M12,12.6 V15.6",
            ["Ton"] = "M4,9.4 H7.6 L12.4,5 V19 L7.6,14.6 H4 Z M15.6,9 C17.2,10.6 17.2,13.4 15.6,15 M18.2,6.4 C21.4,9.6 21.4,14.4 18.2,17.6",
            ["Kalender"] = "M4.4,6 H19.6 V20.2 H4.4 Z M4.4,10.4 H19.6 M8.4,3.6 V7.6 M15.6,3.6 V7.6 M12,12.8 L14.2,15.3 L12,17.8 L9.8,15.3 Z",
            ["Mehr"] = "M5.4,9.4 L7.6,12 L5.4,14.6 L3.2,12 Z M12,9.4 L14.2,12 L12,14.6 L9.8,12 Z M18.6,9.4 L20.8,12 L18.6,14.6 L16.4,12 Z",
            ["Brief"] = "M3.4,6.2 H20.6 V18.4 H3.4 Z M3.6,6.6 L12,13.2 L20.4,6.6 M3.8,18 L9.4,11.4 M20.2,18 L14.6,11.4",
            ["Note"] = "M9,17.6 V5.6 L18.6,3.6 V15.6 M9,9 L18.6,7 M9,17.6 A2.5,2.1 0 1 1 4,17.6 A2.5,2.1 0 1 1 9,17.6 M18.6,15.6 A2.5,2.1 0 1 1 13.6,15.6 A2.5,2.1 0 1 1 18.6,15.6",
            ["Laterne"] = "M12,1.8 V4.4 M7,8.4 C7,5.6 9.6,4.6 12,4.6 C14.4,4.6 17,5.6 17,8.4 M6,8.4 H18 C19.6,12 19.4,15.4 17,18.6 H7 C4.6,15.4 4.4,12 6,8.4 Z M9,18.6 L10,21.6 H14 L15,18.6 M12,10.2 C13.6,12.4 14.2,13.4 14.2,14.5 A2.2,2.2 0 0 1 9.8,14.5 C9.8,13.4 10.4,12.4 12,10.2 Z",
            ["Zurueck"] = "M14.6,5.4 L8,12 L14.6,18.6", ["Pfeil"] = "M12,4 V15.4 M6.8,10.6 L12,15.8 L17.2,10.6 M5.4,20 H18.6", ["Stern"] = "M12,3 L13.8,10.2 L21,12 L13.8,13.8 L12,21 L10.2,13.8 L3,12 L10.2,10.2 Z"
        };
        static readonly Dictionary<string, string> Namen = new Dictionary<string, string> { ["stift"] = "Notiz", ["sanduhr"] = "Timer", ["kopieren"] = "Kopieren", ["zweig"] = "GitHub", ["ton"] = "Ton", ["kalender"] = "Kalender", ["brief"] = "Brief", ["musik"] = "Note", ["laden"] = "Pfeil", ["claude"] = "Stern", ["akku"] = "Laterne" };
        /// <summary>Weg zu einem Zeichen: eigene Fassung, sonst das gemeinsame Zeichen; „M…“ ist schon ein Weg.</summary>
        static string ZeichenWeg(string n) { n ??= "kreis"; if (n.StartsWith("M") && n.Contains(",")) return n; if (Linien.TryGetValue(n, out var d) || Namen.TryGetValue(n, out var m) && Linien.TryGetValue(m, out d)) return d; return Zeichen.Linie(n); }

        // ================= Himmel nach Stunde =================
        static readonly (double H, Color A, Color B, Color C)[] HIMMEL = new[] { (0, "#050716", "#0A1130", "#18264E"), (5.5, "#0A1030", "#232E58", "#6A4F70"), (7.6, "#1C2946", "#5E4A62", "#E0956A"), (9.5, "#1F3848", "#41606A", "#CDA874"), (13, "#1E3B4B", "#3D616C", "#C4A36C"), (15.5, "#203645", "#52605E", "#DDA25A"), (17, "#1E2040", "#74424C", "#F08A44"), (18.3, "#10142F", "#2C2C58", "#A8566C"), (20, "#070A1E", "#111A3E", "#274A72"), (24.0, "#050716", "#0A1130", "#18264E") }.Select(q => (q.Item1, Farben.Lies(q.Item2), Farben.Lies(q.Item3), Farben.Lies(q.Item4))).ToArray();
        static Color[] HimmelBei(double h) { h = (h % 24 + 24) % 24; int i = 1; while (i < HIMMEL.Length - 1 && HIMMEL[i].H < h) i++; var a = HIMMEL[i - 1]; var b = HIMMEL[i]; double t = (h - a.H) / (b.H - a.H); return new[] { Farben.Mische(a.A, b.A, t), Farben.Mische(a.B, b.B, t), Farben.Mische(a.C, b.C, t) }; }
        // Der Bogen reicht von 4 Uhr bis 4 Uhr
        static readonly (double H, string F)[] BAND = { (4, "#1B2752"), (6.6, "#4B3C6E"), (8, "#E79A6C"), (10, "#8DB4B4"), (13, "#A9C6B6"), (15.4, "#E6C27A"), (17, "#F08A44"), (18.4, "#93497A"), (20, "#2C3270"), (28, "#141C42") };
        static double AufBogen(double h) => R.Klemm((h - 4) / 24);
        static double TagAnteil(double h) { h = (h % 24 + 24) % 24; return R.Weich(R.Stueck(h, 7.2, 8)) * (1 - R.Weich(R.Stueck(h, 17, 17.8))); }
        static double Bogenstunde(double h) => h < 4 ? h + 24 : h;
        double Jetzt => Bogenstunde(D.Stunde);

        // ================= Bausteine aus Gold =================
        /// <summary>Runde Goldfassung um den Nullpunkt, mit kleinen Dornen.</summary>
        Kn Fassung(Kn wo, double r, int dornen = 4, double dl = 3.4, double dick = 2)
        {
            if (Pro) { dornen = 0; dick = Math.Min(dick, 1); } var g = Gr(wo); var d = new Weg();
            for (int i = 0; i < dornen; i++) { double a = i / (double)dornen * 2 * PI, c = Math.Cos(a), s = Math.Sin(a); Point P(double q, double v) => new Point(c * q - s * v, s * q + c * v); Point p0 = P(r - .4, -2.6), p1 = P(r + 1, -.8), p2 = P(r + dl, 0), p3 = P(r + 1, .8), p4 = P(r - .4, 2.6); d.M(p0.X, p0.Y).Q(p1.X, p1.Y, p2.X, p2.Y).Q(p3.X, p3.Y, p4.X, p4.Y).Z(); }
            Rund_(g, 0, 0, r + .2, "fill", "url(#mulde)"); if (dornen > 0) PfadG(g, d, "fill", "url(#gold)");
            Rund_(g, 0, 0, r, "fill", "none", "stroke", "var(--g5)", "stroke-width", dick + 1.4, "opacity", .8); Rund_(g, 0, 0, r, "fill", "none", "stroke", "url(#ring)", "stroke-width", dick);
            if (!Pro) Rund_(g, 0, 0, r - dick - .6, "fill", "none", "stroke", "var(--linie)", "stroke-width", .5, "opacity", .45); return g;
        }
        Kn Strich(Kn wo, string name, double gr, string farbe = null)
        {
            var g = Ort(wo, -gr / 2, -gr / 2, gr / 24); string d = ZeichenWeg(name); if (!Pro) Pfad(g, d, "fill", "none", "stroke", "var(--rost)", "stroke-width", 2, "opacity", .7, "stroke-linecap", "round", "stroke-linejoin", "round").Lage(0, 1.1);
            Pfad(g, d, "fill", "none", "stroke", farbe ?? "url(#goldS)", "stroke-width", Je(1.8, 1.45), "stroke-linecap", "round", "stroke-linejoin", "round"); return g;
        }
        /// <summary>Rundes Bild (Cover, Profil, App-Symbol) um den Nullpunkt, mit feinem Goldring.</summary>
        void Rundbild(Kn wo, ImageSource bild, double r) { var c = Rund_(wo, 0, 0, r, "fill", "var(--sw)"); c.Bild = bild; Rund_(wo, 0, 0, r, "fill", "none", "stroke", "var(--g5)", "stroke-width", .8, "opacity", .8); }
        /// <summary>Lichtträne, füllt sich von unten.</summary>
        sealed class Traene_
        {
            public Kn G, Voll, Glanz; public Brush Schein; readonly RectangleGeometry rg = new RectangleGeometry(new Rect(-6, 9, 12, 17)); double v = -1; bool hell;
            public Traene_(Kn voll) { Voll = voll; voll.Schnitt = rg; }
            public void Setze(double w) { if (Math.Abs(w - v) < .002) return; v = w; rg.Rect = new Rect(-6, 7.6 - 15.2 * v, 12, 17); Glanz.Deck = .75 * R.Stueck(v, .35, .6); bool an = v > .98; if (an != hell) { hell = an; if (an) Voll.Schein(Schein, 2); else Voll.OhneSchein(); } }
        }
        Traene_ Traene(Kn wo, double x, double y, double s, string farbe = "zw")
        {
            var g = Ort(wo, x, y, s); Pfad(g, TRAENE, "fill", "var(--sw)", "fill-opacity", .72); var t = new Traene_(Pfad(g, TRAENE, "fill", "url(#tr_" + farbe + ")")) { G = g, Schein = Isl.Palette[farbe == "gold" ? "s2" : farbe] };
            Pfad(g, TRAENE, "fill", "none", "stroke", "url(#goldS)", "stroke-width", 1.1 / Math.Sqrt(s)); t.Glanz = Oval(g, -1.9, 1.8, .8, 1.7, "fill", "#fff", "opacity", 0); t.Setze(0); return t;
        }
        /// <summary>Blüte, die an einer Ranke wandert.</summary>
        sealed class Bluete_
        {
            public Kn G, Hof, B; public Kn[] Bl; double d0, d1, o = -1;
            public void Dreh(double a) { d1 = a; B.Lage(0, 0, d0 + d1, gr); }
            double gr = 1; public void Atme(double s) => gr = s;
            public void Setze(double x, double y, double dreh = 0, double s = 1, double offen = 1) { G.Lage(x, y, 0, s); d0 = dreh; Dreh(d1); if (offen != o) { o = offen; Hof.Deck = .8 * offen; for (int i = 0; i < 5; i++) Bl[i].Lage(0, 0, i * 72, R.Misch(.42, 1, offen), R.Misch(.62, 1, offen)); } }
        }
        Bluete_ Bluete(Kn wo)
        {
            var q = new Bluete_ { G = Gr(wo) }; q.Hof = Rund_(q.G, 0, 0, 11, "fill", "url(#sch_zw)", "opacity", .8); q.B = Gr(q.G); q.Bl = Enumerable.Range(0, 5).Select(_ => Pfad(q.B, BLUETE, "fill", "var(--text)", "stroke", "var(--grav)", "stroke-width", .6)).ToArray();
            Rund_(q.B, 0, 0, 1.9, "fill", "var(--glut)"); q.Setze(0, 0); return q;
        }
        /// <summary>Wettersymbol mit der Mitte bei x, y.</summary>
        Kn WetterEl(Kn wo, double x, double y, double g, int code, bool tag) => Ort(wo, x - g / 2, y - g / 2, g / 24).Innen(Wz(code, tag));
        /// <summary>Dunkler Rand und Gold darüber.</summary>
        void Zier(Kn g, string d, double dick = 1.3) => ZierG(g, Weg.Aus(d), dick);
        void ZierG(Kn g, Geometry d, double dick = 1.3) { PfadG(g, d, "fill", "var(--g5)", "stroke", "var(--g5)", "stroke-width", dick, "stroke-linejoin", "round"); PfadG(g, d, "fill", "url(#filigran)"); }

        // ================= Ein Zustand mit seinen Teilen =================
        sealed class Heisser { public Feder F; public double Alt = double.NaN; public Action<double> Fn; }
        sealed class Fach
        {
            public Box B; public string Zustand => B.Zustand; public Kn K => B.K;
            /// <summary>Auftritt 0..1 und sein Ziel.</summary>
            public double V, Z = 1, Sek = .34, Warte, Alt = -1; public bool Fremd;
            public readonly List<Action<double>> Teile = new List<Action<double>>(), Leben = new List<Action<double>>(); public readonly List<Heisser> Heiss = new List<Heisser>(); public Action<bool> KarteNeu;
        }
        readonly List<Fach> faecher = new List<Fach>(); Fach frisch;
        /// <summary>Teil eines Zustands, das sich mit dem Auftritt einblendet; läuft rückwärts genauso heraus.</summary>
        static Kn Teil(Fach b, Kn e, double von, double bis, double dx = 0, double dy = 0, double s = 1, Action<double> fn = null)
        {
            if (bis > 1) { von = Math.Max(0, von - (bis - 1)); bis = 1; }
            b.Teile.Add(v => { double p = R.Aus(R.Stueck(v, von, bis)); e.Deck = p; if (dx != 0 || dy != 0 || s != 1) { if (p >= 1) e.Lage(0, 0); else e.Lage(dx * (1 - p), dy * (1 - p), 0, R.Misch(s, 1, p)); } fn?.Invoke(p); }); return e;
        }
        /// <summary>Maus auf einem Teil: fn(v) mit v 0..1.</summary>
        Feder Heiss(Fach b, Kn e, Action<double> fn, Action klick = null)
        {
            var f = Isl.Feder(0, .24, 1); e.Rein = () => f.Ziel(1); e.Raus = () => f.Ziel(0); if (klick != null) e.Klick = klick; b.Heiss.Add(new Heisser { F = f, Fn = fn }); return f;
        }
        static void Zug(ref double v, double z, ref double warte, double dt, double sek) { if (warte > 0) { warte -= dt; return; } double d = z - v; if (d != 0) v += Math.Sign(d) * Math.Min(Math.Abs(d), dt / sek); }
        void Stelle(Fach b, double t)
        {
            if (b.V != b.Alt) { b.Alt = b.V; foreach (var q in b.Teile) q(b.V); }
            foreach (var q in b.Heiss) if (!(q.F.V == q.Alt)) { q.Alt = q.F.V; q.Fn(q.F.V); }
            foreach (var q in b.Leben) q(t);
        }

        // ================= Plätze der wandernden Teile: x von der Mitte aus =================
        static readonly Dictionary<string, double[]> M = new Dictionary<string, double[]> { ["ruhe"] = new[] { 200.0, 36, 12 }, ["hinweis"] = new[] { 300.0, 50, 15 }, ["warten"] = new[] { 300.0, 50, 15 }, ["musik"] = new[] { 300.0, 36, 12 }, ["laden"] = new[] { 230.0, 36, 12 } };
        public override Mass Mass(Insel isl, string zustand, Seite seite = null)
        {
            if (MehrDaten.Ist(zustand)) return MehrDaten.Form(isl, zustand, 16); if (isl.Wahl.Pro && zustand == "ruhe") return new Mass(RuheBreit(isl), 36, 12);
            string a = Insel.Art(zustand); if (Insel.Gross(zustand)) return new Mass(isl.SeiteB, isl.SeiteH + (seite?.Mehr ?? 0), 24); if (!M.TryGetValue(a, out var m)) m = M["ruhe"]; double b = m[0], h = m[1];
            if (a == "warten" && isl.D?.Warten is HinweisDaten w && (w.Ja != null || w.Nein != null)) b = 360;
            return new Mass(b, h, m[2]);
        }
        sealed class Lagen { public double[] Zeit, Herz, Bogen, Zeichen, Grad, IText, IZ; public double[][] Alle => new[] { Zeit, Herz, Bogen, Zeichen, Grad, IText, IZ }; }
        //                  zeit: x y größe da | herz: x y s da | bogen: x y a b dicke da | zeichen: x y größe da | grad: x y größe da
        static readonly Dictionary<string, double[][]> P = new Dictionary<string, double[][]>
        {
            ["ruhe"] = new[] { new[] { 2, 18.5, 18, 1 }, new[] { 57, 18.0, .72, 1 }, new[] { -74, 27.5, 18, 17, 3.8, 1 }, new[] { -74, 23.0, 14, 1 }, new[] { -41, 18.5, 14, 1 } },
            ["hinweis"] = new[] { new[] { 118, 18, 12.5, 1 }, new[] { 118, 34, .5, 0 }, new[] { -122, 34.0, 15, 19, 4, 0 }, new[] { -122, 25.0, 13, 0 }, new[] { -98, 25.0, 11, 0 } },
            ["warten"] = new[] { new[] { 0, 25.0, 14, 0 }, new[] { 60, 25, .6, 0 }, new[] { -122, 34.0, 15, 19, 4, 0 }, new[] { -122, 25.0, 13, 0 }, new[] { -98, 25.0, 11, 0 } },
            ["musik"] = new[] { new[] { 123, 18.5, 14, 1 }, new[] { 96, 18, .6, 0 }, new[] { -131, 27.5, 14, 17, 3.8, 0 }, new[] { -131, 18.0, 13, 0 }, new[] { -110, 18.0, 11, 0 } },
            ["laden"] = new[] { new[] { 66, 34.0, 10, 0 }, new[] { 66, 18, .86, 1 }, new[] { -74, 27.5, 14, 17, 3.8, 0 }, new[] { -74, 23.0, 13, 0 }, new[] { -41, 18.5, 12, 0 } },
            ["start"] = new[] { new[] { 0, 46.0, 38, 1 }, new[] { 206, 24, 1.05, 1 }, new[] { 0, 86.0, 172, 66, 11, 1 }, new[] { -236, 26.0, 27, 1 }, new[] { -207, 26.0, 20, 1 } },
            ["wetter"] = new[] { new[] { -228, 23.0, 18, 1 }, new[] { 206, 23.0, 1, 1 }, new[] { 0, 98.0, 184, 78, 12, 1 }, new[] { -32, 48.0, 36, 1 }, new[] { 25, 47.0, 38, 1 } },
            ["seite"] = new[] { new[] { 228, 26.0, 17, 1 }, new[] { 206, 26, .8, 0 }, new[] { 0, 78.0, 140, 56, 9, 1 }, new[] { -236, 27.0, 20, 0 }, new[] { -207, 27.0, 16, 0 } }
        };
        static bool Gross(string z) => Insel.Gross(z);
        static bool Hart(string z) => z == "hinweis" || z == "warten";

        // ================= Leitinstrument: Was der Bogen gerade zeigt =================
        // Schichten des Bogens je Art; „tag“ folgt der Uhrzeit, alle anderen einem Wert 0..1
        static readonly Dictionary<string, Dictionary<string, double>> ARTEN = new Dictionary<string, string> { ["tag"] = "band marken gestirn", ["wetter"] = "temp wz sonne", ["fuell"] = "fuell med", ["licht"] = "fuell sonne", ["sonne"] = "rest sonne", ["mond"] = "fuell mond", ["ranke"] = "ranke bluete", ["zellen"] = "zellen med", ["traenen"] = "traenen", ["herzen"] = "", ["linie"] = "fuell", ["welt"] = "band:.4 welt", ["stein"] = "band:.5 med" }
            .ToDictionary(q => q.Key, q => q.Value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToDictionary(s => s.Split(':')[0], s => s.Contains(":") ? double.Parse(s.Split(':')[1], CultureInfo.InvariantCulture) : 1));
        static readonly Dictionary<string, string> SEITENART = new Dictionary<string, string> { ["player"] = "ranke", ["brightness"] = "licht", ["battery"] = "herzen", ["system"] = "zellen", ["timer"] = "licht", ["teams"] = "sonne", ["focus"] = "mond", ["worldclock"] = "tag", ["downloads"] = "traenen", ["claude"] = "traenen", ["ci"] = "traenen", ["countdown"] = "traenen", ["todo"] = "traenen", ["widgets"] = "traenen", ["prompter"] = "traenen", ["calendar"] = "sonne" };
        sealed class Info { public string Art = "tag", Text, Z, Sub, Cap; public double? Wert; public bool Seite; }
        /// <summary>Gewählter Inhalt des Bogens; fehlen die Daten dazu, zeigt er den Tag.</summary>
        string KarteKey { get { string k = Wahl.Karte ?? "tag"; return k == "wetter" && D.Stunden.Count < 2 || k == "akku" && !D.HatAkku || k == "musik" && D.Musik == null || k == "timer" && D.Timer == null || k == "system" && D.System == null ? "tag" : k; } }
        Info KarteInfo()
        {
            string aus = Aussicht();
            switch (KarteKey)
            {
                case "wetter": return new Info { Art = "wetter", Wert = 1 / 12.0, Sub = aus, Cap = aus };
                case "akku": return new Info { Art = ProArt("herzen"), Wert = D.Akku / 100.0, Text = D.Akku + " %", Z = "Laterne", Sub = D.Laedt ? "Akku lädt" : "Akku", Cap = "Akku " + D.Akku + " %" + (D.Laedt ? ", lädt" : "") };
                case "musik": return new Info { Art = ProArt("ranke"), Wert = D.Musik.Pos, Text = D.Musik.Zeit, Z = "Note", Sub = D.Musik.Titel, Cap = D.Musik.Titel + (string.IsNullOrEmpty(D.Musik.Wer) ? "" : ", " + D.Musik.Wer) };
                case "timer": return new Info { Art = ProArt("licht"), Wert = D.Timer.Wert ?? 0, Text = D.Timer.Text, Z = "Timer", Sub = "Timer läuft", Cap = "Timer, noch " + D.Timer.Text };
                case "system": return new Info { Art = "zellen", Wert = D.System.Wert ?? 0, Text = D.System.Text, Z = "chip", Sub = "Prozessor", Cap = "Prozessor " + D.System.Text + (string.IsNullOrEmpty(D.System.Unter) ? "" : ", " + D.System.Unter) };
                case "welt": var w = WeltJetzt; return new Info { Art = "welt", Z = WeltTafel(w.Key).Zeichen, Sub = w.Name, Cap = w.Name };
                default: return new Info { Sub = aus };
            }
        }
        Seite SeiteJetzt => baustelle ?? Isl.Box?.Seite; Seite baustelle;
        Info InfoVon(string z)
        {
            string a = Insel.Art(z); if (a is "musikm" or "mehr") return MehrInfo(a); if (a == "ruhe" || a == "maus" || a == "start") return KarteInfo(); if (a == "wetter") return new Info(); if (a != "seite") return null;
            var h = SeiteJetzt?.Haupt ?? new Haupt(); string key = z.Substring(2); return new Info { Art = h.Wert == null ? "stein" : SEITENART.TryGetValue(key, out var s) && !(s == "herzen" && !D.HatAkku) ? ProArt(s) : "fuell", Wert = h.Wert ?? .5, Text = h.Text, Z = h.Z, Seite = true };
        }
        /// <summary>Lagen der wandernden Teile: Zustand und gewählte Karte zusammen. IText = Zahl des Instruments, IZ = sein Zeichen.</summary>
        Lagen LagenVon(string z)
        {
            string a = Insel.Art(z), k = KarteKey; bool auf = MehrDaten.Ist(z); double[][] p; if (auf) p = MehrP(a); else if (!P.TryGetValue(a, out p)) p = P[a = "ruhe"]; bool ruhe = a == "ruhe"; if (Gross(z) && DX != 0) { bool weit = a != "seite"; p = p.Select((q, i) => { var n = (double[])q.Clone(); if (Math.Abs(n[0]) > 100) n[0] += Math.Sign(n[0]) * DX / 2; if (i == 2 && weit) n[2] += DX * .4; return n; }).ToArray(); }
            var o = new Lagen { Zeit = p[0], Herz = p[1], Bogen = p[2], Zeichen = p[3], Grad = p[4], IText = new[] { p[2][0], a == "start" ? 60 : p[2][1] - 6, 14, 0 }, IZ = new[] { p[2][0], p[3][1], 13, 0 } };
            static double[] Fort(double[] l) { var n = (double[])l.Clone(); n[n.Length - 1] = 0; return n; }
            if (ruhe)
            {
                if (k == "akku" || k == "musik" || k == "timer" || k == "system") { o.IText = new[] { -62, 20.5, 15.5, 1 }; o.IZ = new[] { p[2][0], 25.5, 14, 1 }; o.Zeichen = Fort(p[3]); o.Grad = Fort(p[4]); }
                if (k == "akku") { o.Zeichen = Fort(p[3]); o.Grad = Fort(p[4]); }
                if (k == "welt") { o.Zeichen = Fort(p[3]); o.IZ = new[] { p[2][0], 24.5, 15, 1 }; }
            }
            if (a is "musikm" or "mehr") o.IZ = new[] { p[2][0], p[2][1] - 5, a == "musikm" ? 14.0 : 16, 1 };
            if (a == "start" && k == "akku") o.IText = new[] { 178 + DX / 2, 26.0, 20, 1 };
            if (a == "seite")
            {
                bool bat = z == "s:battery" && D.HatAkku; string t = SeiteJetzt?.Haupt.Text ?? ""; int folge = 0; bool wort = t.EndsWith("_"); foreach (char c in t) { folge = c >= (char)97 && c <= (char)122 || c == (char)228 || c == (char)246 || c == (char)252 || c == (char)95 ? folge + 1 : 0; if (folge >= 3) wort = true; }
                double g = wort ? 31 : 38, br = iText.Breite(t) * g / 40, max = bat && !Pro ? 128 : 190; if (br > max) g *= max / br;
                if (Schlicht(SeiteJetzt)) o.Bogen = Fort(o.Bogen); o.IText = wort ? new[] { 0, 47, g * .86, 1 } : new[] { bat && !Pro ? 30 : 0, 48, g * .86, 1 }; if (bat) o.Herz = new[] { p[1][0], p[1][1], 1, 1 };
            }
            if (!D.HatAkku) { o.Herz = Fort(o.Herz); if (a == "laden") o.Zeit = new[] { 66, 18.5, 17, 1 }; }
            if (D.Wetter == null) { o.Zeichen = Fort(o.Zeichen); o.Grad = Fort(o.Grad); }
            if (Pro) ProLagen(o, a, InfoVon(z)?.Art); return o;
        }

        // ================= Feste Teile =================
        /// <summary>Großes Wort, das wandert: um die eigene Mitte gesetzt, 40 px groß und dann verkleinert.</summary>
        sealed class Wort
        {
            public Kn G, T; public string Neu; public Lauf Lauf;
            public void Setze(string s) { s ??= ""; if (T.Text == s) return; T.Text = s; double b = T.Textbreite; T.B = Math.Max(1, b); T.Links = -b / 2; G.Griff = new Rect(-b / 2, -20, Math.Max(1, b), 40); }
            public double Breite(string s) { var alt = T.Text; T.Text = s; double b = T.Textbreite; T.Text = alt; return b; }
        }
        Wort NeuesWort(string t)
        {
            var w = new Wort { G = Gr(dauerM) }; w.T = Isl.El(null, w.G, ""); w.T.Attr("font-family", KOPF); w.T.Gr = 40; w.T.Attr("line-height", "40px"); w.T.H = 40; w.T.Oben = -18.4; w.T.Farbe = Isl.Palette["text"]; w.T.Attr("white-space", "nowrap"); w.T.Attr("text-shadow", "0 1.5px 3px rgba(0,0,0,.55)"); w.Setze(t); return w;
        }
        sealed class Schicht { public Kn G; public Feder F; public double Alt = -1; }
        sealed class Tor { public double V, Z, Auf = .82, Zu = .5, Warte; public bool Blend; }
        readonly Tor tor = new Tor();
        Kn hinten, koerper, steigG, grundFarbe, szene, szG, schein, sterne, land, ruhig2, riss, schatten, glutL, rankenBlatt, rankenUnten, dauer, dauerM, kartenBlatt, rand, glueh, glueh2, r1, r2, r3, r4, krone, fuss, laterne, latSchein, kaefig, kaefigV, oelF, flamme, flammeA, flammeB, flammeC, kappe, latZ, reifBlatt, merkBlatt, teilG, wirbelBlatt, kante, herzG, zeichenG, zeichenI, izG, izI, griffB;
        Kn[] wolken, schG, glutTeile; (Ranke R, Kn E, double[] V)[] ranken; (Kn G, int S)[] enden; Wort zeitW, gradW, iText; Herz_[] herzen = Array.Empty<Herz_>(); int viertel = -1;
        sealed class Herz_ { public Kn G, Voll; }
        readonly Dictionary<string, Schicht> L = new Dictionary<string, Schicht>();
        Kn bG, bDunkel, bSpur, bBand, bTemp, bFuell, bRest, bZAus, bZAn, bRaus, bRin, bStriche, bRAlt, bRNeu, bLicht, bSonne, bMond, bMed, bMedZ, bMedP, bMarken, bWz; Kn[] bKugeln; Bluete_ bBluete; (Kn G, double P, Traene_ T)[] bTraenen; List<(Kn G, double H)> marken = new List<(Kn, double)>(); List<(Kn G, double P)> wzeichen = new List<(Kn, double)>(); Ranke bRanke;
        Feder[] fZeit, fHerz, fBogen, fZeichen, fGrad, fIText, fIZ; Feder[][] fAlle;
        Feder herzBogen, posM, werteM, wert, std, szY, sch, glut, gross, himWeich, lat, oel, schwung, latX, latY, mehr;
        double bewegtAb;

        public override void Baue()
        {
            Verlaeufe();
            Lin("fuell", 0, 0, 1, 0, false, (0, "zw", .3), (.55, "zw", .75), (1, "zw", 1)); Lin("rest", 0, 0, 1, 0, false, (0, "s1", 1), (.2, "s2", 1), (1, "s3", .35));
            void Weg4(string id, string f) => Lin(id, -186, 0, 186, 0, true, (0, f, 1), (.25, f, 1), (.33, f, 0), (.67, f, 0), (.75, f, 1), (1, f, 1)); Weg4("weg", "zw"); Weg4("wegd", "g5");
            Rad("dunkel", .5, .5, (0, "b3", .62), (.55, "b3", .34), (1, "b3", 0)); Rad("nebel", .5, .5, (0, "text2", .5), (1, "text2", 0)); LinV("wasser", (0, "fh2", .5), (.35, "land", 0), (1, "berg2", .75)); LinV("reif", (0, "landl", .55), (1, "landl", 0)); LinV("eis", (0, "landl", 1), (1, "landl", .25));
            LinV("boden", (0, "seite", 0), (1, "seite", 1)); Lin("heul", 194, 0, 194 + 118, 0, true, (0, "zw", 0), (.4, "zw", .8), (1, "zw", 1)); LinV("oel", (0, "s2", .9), (1, "s3", .55));
            var temp = Isl.Linear("temp", 0, 0, 1, 0, true, new[] { (0, "#F4C062"), (.3, "#E98F4E"), (.5, "#8A7FA0"), (.72, "#5C8CC0"), (1.0, "#A8D4F0") }.Select(q => ((double)q.Item1, q.Item2, 1.0)).ToArray()); foreach (var s in temp.GradientStops) eigenStops.Add(new EigenStop { S = s, Hell = s.Color });
            var bandS = BAND.Select(q => ((1 - Math.Cos(PI * AufBogen(q.H))) / 2, q.F, 1.0)).ToArray(); var band = Isl.Linear("band", 0, 0, 1, 0, true, bandS); var bandk = Isl.Linear("bandk", 0, 0, 1, 0, false, bandS); foreach (var s in bandk.GradientStops) eigenStops.Add(new EigenStop { S = s, Hell = s.Color, Band = true }); foreach (var s in band.GradientStops) eigenStops.Add(new EigenStop { S = s, Hell = s.Color, Band = true });
            Isl.Linear("himmel", 0, 0, 0, 1, false, (0, "#000000", 1), (.52, "#000000", 1), (.98, "#000000", 1));

            // Form: Schatten und Grund
            teilG = Gr(Isl.Hinten); hinten = Gr(Isl.Hinten); koerper = Pfad(hinten, null, "fill", "var(--b3)", "filter", "drop-shadow(0 3px 7px rgba(0,0,0,.45))"); steigG = Gr(Isl.Hinten);
            grundFarbe = Isl.Svg("rect", Isl.Grund, "x", -10, "y", 0); grundFarbe.Fuell = Isl.Linear(null, 0, 0, 0, 1, false, (0, "b1", 1), (.45, "b2", 1), (1, "b3", 1));

            // Szene der Seiten: Himmel, Berge, Welt
            szene = Gr(Isl.Grund); szG = Gr(szene); Recht(szG, -20, -60, SZ + 40, 222, 0, "fill", "url(#himmel)"); schein = Rund_(szG, 0, 0, 120, "fill", "url(#sch_gold)"); sterne = Gr(szG);
            { var r = R.Zufall(77); for (int i = 0; i < 22; i++) { double x = 14 + r() * (SZ - 28), y = 6 + r() * 100, s = .8 + r() * 1.5; PfadG(sterne, new Weg().M(x, y - s * 1.8).L(x + s * .5, y).L(x, y + s * 1.8).L(x - s * .5, y).Z(), "fill", "var(--text)"); } }
            wolken = new[] { (60.0, 58.0, 1.7, .16), (330, 76, 2.3, .13), (210, 30, 1.5, .1) }.Select(q => { var g = Gr(szG); var h = Ort(g, q.Item1, q.Item2, q.Item3 * 1.5, q.Item3 * .62); Pfad(h, WOLKE, "fill", "var(--text)", "opacity", q.Item4); Pfad(h, RINGE, "fill", "none", "stroke", "var(--text)", "stroke-width", .7, "opacity", q.Item4 * 1.5); return g; }).ToArray();
            land = Gr(szG); Recht(szG, -20, 134, SZ + 40, 28, 0, "fill", "url(#boden)"); Recht(szG, -20, 161, SZ + 40, 900, 0, "fill", "var(--seite)");
            var ruhig = Gr(szene); foreach (var (cx, cy, rx, ry, o) in new[] { (84.0, 26.0, 130.0, 34.0, .7), (436, 27, 100, 32, .62), (SZ / 2, 66, 122, 42, .8) }) Oval(ruhig, cx, cy, rx, ry, "fill", "url(#dunkel)", "opacity", o); ruhig2 = Oval(ruhig, SZ / 2, 108, 124, 30, "fill", "url(#dunkel)", "opacity", 0);
            riss = Pfad(Isl.Grund, null, "fill", "none", "stroke", "var(--zw)", "stroke-width", 1.6, "opacity", 0);

            // Schattenwelt: Quadrate an den Enden, einmal in der ersten, einmal in der zweiten Leuchtfarbe
            schatten = Gr(Isl.Grund); { var r = R.Zufall(41); var d = new Weg(); for (int i = 0; i < 74; i++) { double s = r() < .5 ? -1 : 1, q = Math.Pow(r(), .7), x = s * (70 + q * 136), k = new[] { 3, 4, 6, 8 }[(int)(r() * 4)] * (.5 + q * .6), y = r() * 62; d.M(x, y).h(k).v(k).h(-k).Z(); }
                var dg = d.Geo(); schG = new[] { "zw", "glut" }.Select(f => { var g = Gr(schatten); Recht(g, -230, 0, 460, 64, 0, "fill", "var(--sw)", "opacity", .82); foreach (var x in new[] { -206, 206 }) Oval(g, x, 34, 120, 46, "fill", "url(#sch_" + f + ")", "opacity", .6); if (!Pro) PfadG(g, dg, "fill", "var(--sw)", "fill-opacity", .75, "stroke", "var(--" + f + ")", "stroke-width", .7, "stroke-opacity", .38); return g; }).ToArray(); }
            glutL = Gr(schatten); glutTeile = Enumerable.Range(0, 9).Select(_ => Recht(glutL, -.5, -.5, 1, 1, 0, "fill", "var(--glut)")).ToArray();

            // Ranken der Seite: vier Stück, wachsen von der Mitte oben und unten nach außen
            rankenBlatt = Gr(Isl.Grund); rankenUnten = Gr(rankenBlatt);
            List<Point> Lauf_(double h, double y0) { var p = new List<Point>(); double r = 22, xr = SW - 7.5, c = SW / 2; for (double x = c + y0; x < xr - r; x += 5) p.Add(new Point(x, 7.5 + Math.Sin((x - c) * .09) * 1.1)); for (int i = 0; i <= 8; i++) { double a = -PI / 2 + i / 8.0 * PI / 2; p.Add(new Point(xr - r + Math.Cos(a) * r, 7.5 + r + Math.Sin(a) * r)); } for (double y = 7.5 + r + 5; y < h; y += 5) p.Add(new Point(xr + Math.Sin((y - 30) * .11), y)); var z = p[p.Count - 1]; p.AddRange(Spirale(z.X, z.Y, PI / 2 + .25, 30, .02, .52, 22).Skip(1)); return p; }
            var o1 = new Ranke(Lauf_(104, 20), 1.9, .8, WechselBlatt(9, .1, .82, 7.5, .75), 1.7); var o2 = new Ranke(Lauf_(104, 34), 1.9, .8, WechselBlatt(8, .16, .82, 7, .75), 1.7);
            ranken = new[] { (o1, rankenBlatt, (string)null), (o1, rankenBlatt, F($"translate({SW},0) scale(-1,1)")), (o2, rankenUnten, F($"translate(0,{SH}) scale(1,-1)")), (o2, rankenUnten, F($"translate({SW},{SH}) scale(-1,-1)")) }.Select(q => (q.Item1, Pfad(Gr(q.Item2, q.Item3), null, "fill", "url(#filigran)", "opacity", .85), new[] { -1.0 })).ToArray();

            merkBlatt = Gr(Isl.Grund); kartenBlatt = Gr(Isl.Grund);
            dauer = Gr(Isl.Flaeche); dauerM = Gr(dauer);
            BaueBogen();
            // Wetterzeichen, Grad, Uhrzeit, Zahl des Instruments, Herzen
            zeichenG = Gr(dauerM); zeichenG.Griff = new Rect(-12, -12, 24, 24); zeichenG.Geh = "wetter"; zeichenI = Ort(zeichenG, -12, -12); gradW = NeuesWort(""); gradW.G.Geh = "wetter"; zeitW = NeuesWort(D.Zeit); iText = NeuesWort(""); iText.G.Faengt = false; izG = Gr(dauerM); izG.Faengt = false; izI = Gr(izG); herzG = Gr(dauerM); herzG.Faengt = false;
            Feder[] Fs(double[] l) => l.Select(v => Isl.Feder(v, .46, 1)).ToArray(); var lg = LagenVon("ruhe"); fZeit = Fs(lg.Zeit); fHerz = Fs(lg.Herz); fBogen = Fs(lg.Bogen); fZeichen = Fs(lg.Zeichen); fGrad = Fs(lg.Grad); fIText = Fs(lg.IText); fIZ = Fs(lg.IZ); fAlle = new[] { fZeit, fHerz, fBogen, fZeichen, fGrad, fIText, fIZ };
            herzBogen = Isl.Feder(0, .5, .9); posM = Isl.Feder(AufBogen(Jetzt), .55, .9); werteM = Isl.Feder(0, .5, 1); wert = Isl.Feder(0, .6, 1);

            BaueRand(); if (Pro) BauePro();
            std = Isl.Feder(Jetzt, .7, 1); szY = Isl.Feder(-46, .5, 1); sch = Isl.Feder(0, .3, 1); glut = Isl.Feder(0, .3, 1); gross = Isl.Feder(0, .46, 1); himWeich = Isl.Feder(1, .6, 1); mehr = Isl.Feder(0, .42, 1);
            foreach (var q in eigenStops) q.Von = q.Hell; StopZiele(); StopMische(1); gebaut = true; WeltNeu(WeltJetzt.Key, true); DunkelNeu(true); WetterFest(); HerzenNeu(); BogenZeichen();
        }

        void BaueBogen()
        {
            // Himmelsbogen: dunkle Rinne, darin wechselnde Schichten, goldene Schienen, obenauf der Zeiger (Sonne, Mond, Medaillon, Blüte)
            bG = Gr(dauerM); Kn Bog(Kn wo, string s, params object[] w) => Pfad(wo, null, new object[] { "fill", "none", "stroke", s }.Concat(w).ToArray()); Kn Sch(string n, Kn wo = null) { var q = new Schicht { G = Gr(wo ?? bG), F = Isl.Feder(0, .42, 1) }; L[n] = q; return q.G; }
            Sch("welt", kartenBlatt); bDunkel = Bog(bG, "var(--g5)"); bSpur = Bog(bG, "var(--spur)"); bBand = Bog(Sch("band"), "url(#band)"); bTemp = Bog(Sch("temp"), "url(#temp)"); bFuell = Bog(Sch("fuell"), "url(#fuell)", "stroke-linecap", "round"); bRest = Bog(Sch("rest"), "url(#rest)", "stroke-linecap", "round");
            { var g = Sch("zellen"); bZAus = Bog(g, "var(--linie)", "opacity", .22); bZAn = Bog(g, "var(--zw)"); }
            bRaus = Bog(bG, "url(#rand)"); bRin = Bog(bG, "url(#rand)"); bKugeln = new[] { 0, 1 }.Select(_ => Rund_(bG, 0, 0, 1, "fill", "url(#gold)", "stroke", "var(--g5)", "stroke-width", .5)).ToArray(); bStriche = Bog(bG, "var(--g5)", "stroke-width", 1.1);
            { var g = Sch("ranke"); bRAlt = Pfad(g, null, "fill", "var(--linie)", "opacity", .45); bRNeu = Pfad(g, null, "fill", "url(#goldS)"); }
            bMarken = Sch("marken"); bWz = Sch("wz"); { var g = Sch("traenen"); bTraenen = Enumerable.Range(0, 9).Select(i => { var q = Gr(g); return (q, (i + .5) / 9, Traene(q, 0, 0, 1)); }).ToArray(); }
            bLicht = Rund_(bG, 0, 0, 10, "fill", "url(#sch_gold)"); bSonne = Gr(bG); Ort(bSonne, -12, -12).Innen("<circle cx=\"12\" cy=\"12\" r=\"6.2\" fill=\"var(--luecke)\" opacity=\".5\"/>" + Wz(0, true)); bMond = Gr(bG); Ort(bMond, -12, -12).Innen("<circle cx=\"12\" cy=\"12\" r=\"11\" fill=\"var(--luecke)\" opacity=\".45\"/>" + Wz(0, false));
            foreach (var n in new[] { "gestirn", "sonne", "mond" }) Sch(n); { var g = Sch("med"); bMed = Gr(g); Fassung(bMed, 12, 4, 3); bMedZ = Gr(bMed); bMedP = Rund_(bMed, 0, 0, 6.4, "fill", "var(--zw)"); }
            bBluete = Bluete(Sch("bluete")); griffB = Gr(dauerM); griffB.Geh = "wetter"; griffB.An = false;
        }

        void BaueRand()
        {
            // Goldrand mit Zierrat (vor der Form)
            var rb = rand = Gr(Isl.Vorne); glueh2 = Pfad(rb, null, "fill", "none", "stroke", "var(--glut)", "stroke-width", 2.4, "opacity", 0, "filter", "drop-shadow(0 0 6px var(--glut))"); glueh = Pfad(rb, null, "fill", "none", "stroke-width", 2.4, "opacity", 0);
            r1 = Pfad(rb, null, "fill", "none", "stroke", "var(--g5)", "stroke-width", 3.4); r2 = Pfad(rb, null, "fill", "none", "stroke", "url(#rand)", "stroke-width", 2.1); r3 = Pfad(rb, null, "fill", "none", "stroke", "var(--g1)", "stroke-width", .5, "opacity", .7); r4 = Pfad(rb, null, "fill", "none", "stroke", "var(--linie)", "stroke-width", .55, "opacity", .42);
            // Enden: Speerspitze und zwei Voluten
            var v1 = new Ranke(Spirale(-6.5, -9.5, -.42, 24, .02, .62, 24), 1.2, 1.2, new[] { new BlattAn(.28, -1, 5, .5) }, 1.5).D();
            enden = new[] { 1, -1 }.Select(s => { var g = Gr(rb); foreach (var q in new[] { 1, -1 }) ZierG(Ort(g, 0, 0, 1, q), v1); Zier(g, "M-1,0 C1.5,-3.6 5,-2.2 6.6,-1.5 C8.6,-.8 11,-.3 13,0 C11,.3 8.6,.8 6.6,1.5 C5,2.2 1.5,3.6 -1,0 Z"); Rund_(g, 2.7, 0, 1, "fill", "var(--g1)"); return (g, s); }).ToArray();
            // Krone oben, Ranken unten
            var o = new Ranke(Spirale(3, -1, -.22, 30, .012, .5, 26), 1.9, .9, new[] { new BlattAn(.34, -1, 4.6, .55) }, 1.3).D(); krone = Gr(rb); foreach (var q in new[] { 1, -1 }) ZierG(Ort(krone, 0, 0, q, 1), o); Zier(krone, "M0,-6.4 C1.4,-4 3.4,-2.6 3.2,-.2 C3,1.8 1.2,2.4 0,4.4 C-1.2,2.4 -3,1.8 -3.2,-.2 C-3.4,-2.6 -1.4,-4 0,-6.4 Z"); Rund_(krone, 0, -.6, 1.1, "fill", "var(--g1)");
            var un = new Ranke(Spirale(4, -.6, .3, 38, -.022, -.42, 28), 2.1, .9, new[] { new BlattAn(.3, 1, 5.4, .55), new BlattAn(.52, 1, 4, .7) }, 1.4).D(); fuss = Gr(rb); foreach (var q in new[] { 1, -1 }) ZierG(Ort(fuss, 0, 0, q, 1), un);
            // Laterne: in Ruhe ein kleiner Tropfen, beim Laden groß
            reifBlatt = Gr(rb); lat = Isl.Feder(0, .55, .8); oel = Isl.Feder(0, 1.1, 1); schwung = Isl.Feder(0, 1.5, .16); schwung.Schmuck = true; latX = Isl.Feder(0, .5, .9); latY = Isl.Feder(2.5, .5, .9);
            laterne = Gr(rb); latSchein = Rund_(laterne, 0, 0, 30, "fill", "url(#sch_zw)"); kaefig = Gr(laterne); const string GLAS = "M-10,15 C-17,22 -17,36 -9,43 L9,43 C17,36 17,22 10,15 Z"; Pfad(kaefig, GLAS, "fill", "var(--sw)", "fill-opacity", .78); var og = Gr(kaefig); og.Schnitt = Weg.Aus(GLAS); oelF = Pfad(og, null, "fill", "url(#oel)");
            flamme = Gr(laterne); flammeA = Pfad(flamme, TRAENE, "fill", "url(#tr_zw)"); flammeB = Pfad(flamme, TRAENE, "fill", "url(#tr_glut)"); flammeC = Pfad(flamme, TRAENE, "fill", "url(#tr_gold)"); latZ = Ort(laterne, 0, 30.5); latZ.An = false;
            kaefigV = Gr(laterne); Zier(kaefigV, "M-4.4,15 C-8.4,23 -8.4,35 -4.4,43 L-3.2,43 C-7,35 -7,23 -3.2,15 Z M4.4,15 C8.4,23 8.4,35 4.4,43 L3.2,43 C7,35 7,23 3.2,15 Z", .5); Pfad(kaefigV, GLAS, "fill", "none", "stroke", "url(#rand)", "stroke-width", 1.7);
            Zier(kaefigV, "M-12,15.6 C-12,10.4 -5,10.4 -3,5.4 L3,5.4 C5,10.4 12,10.4 12,15.6 C6,13.8 -6,13.8 -12,15.6 Z M-11,42.4 C-5,44.2 5,44.2 11,42.4 C11,47 5,48 3,50.4 L0,56 L-3,50.4 C-5,48 -11,47 -11,42.4 Z"); Rund_(kaefigV, 0, 2.6, 2.7, "fill", "none", "stroke", "url(#ring)", "stroke-width", 1.5);
            kappe = Gr(laterne); Zier(kappe, "M-2.7,5.4 C-2.9,3.2 -1,2.8 0,.2 C1,2.8 2.9,3.2 2.7,5.4 C1,4.6 -1,4.6 -2.7,5.4 Z", .9);
            wirbelBlatt = Gr(Isl.Vorne); kante = Pfad(wirbelBlatt, null, "fill", "none", "stroke-width", 1);
        }

        // ================= Uhr, Akku, Wetter nachziehen =================
        string zeichenText; StundeDaten stundeJetzt;
        void WetterFest()
        {
            var s = stundeJetzt; int code = s?.Code ?? D.Wetter?.Code ?? 0; bool tag = s?.Tag ?? D.Wetter?.Tag ?? true; string k = Wz(code, tag);
            gradW.Setze((s?.Grad ?? D.Wetter?.Grad ?? 0) + "°"); if (zeichenText != k) { zeichenText = k; zeichenI.Innen(k); }
        }
        void HerzenNeu()
        {
            if (Pro) { AkkuLinie(); return; }
            int v = D.HatAkku ? Math.Max(D.Akku > 0 ? 1 : 0, (int)Math.Round(D.Akku / 5.0, MidpointRounding.AwayFromZero)) : 0; if (v == viertel) return; viertel = v; herzG.Leeren(); hk.Weg();
            herzen = Enumerable.Range(0, 5).Select(i =>
            {
                var g0 = Gr(herzG); var g = Ort(g0, -6, -6); int n = Math.Max(0, Math.Min(4, viertel - i * 4)); Pfad(g, HERZ, "fill", "var(--hleer)", "stroke", "var(--g5)", "stroke-width", 2.4); Kn voll = null;
                if (n > 0) { voll = Pfad(g, HERZ, "fill", "url(#herz)"); voll.Schnitt = Weg.Aus(n == 1 ? "M0,0 H6 V5.8 H0 Z" : n == 2 ? "M0,0 H6 V12 H0 Z" : n == 3 ? "M0,0 H6 V5.8 H12 V12 H0 Z" : "M0,0 H12 V12 H0 Z"); Oval(g, 3.4, 3.4, 1.3, 1, "fill", "#fff", "opacity", .55, "transform", "rotate(-30 3.4 3.4)"); }
                Pfad(g, HERZ, "fill", "none", "stroke", "url(#ring)", "stroke-width", 1.1); return new Herz_ { G = g0, Voll = voll };
            }).ToArray();
        }
        string stundenText;
        /// <summary>Wetterzeichen auf dem Bogen: im Tagesbogen höchstens drei Wechsel, im Wetterbogen alle zwei Stunden eins.</summary>
        void BogenZeichen()
        {
            string neu = string.Join(";", D.Stunden.Select(s => s.H + "," + s.Code + "," + s.Tag)); if (neu == stundenText) return; stundenText = neu; bk.Weg(); bMarken.Leeren(); bWz.Leeren(); marken.Clear(); wzeichen.Clear(); if (D.Stunden.Count < 2) return;
            Kn Z(Kn wo, StundeDaten s) { var g = Gr(wo); Ort(g, -12, -12).Innen(Wz(s.Code, s.Tag)); return g; }
            static int Klasse(int c) => c >= 95 ? 5 : Schnee(c) ? 4 : c >= 51 ? 3 : c == 45 || c == 48 ? 2 : c >= 2 ? 1 : 0;
            double h0 = Bogenstunde(D.Stunden[1].H); var kand = new List<(StundeDaten S, double H)>(); for (int i = 3; i < D.Stunden.Count; i++) if (h0 + i - 1 <= 27.4) kand.Add((D.Stunden[i], h0 + i - 1));
            var wahl = new List<(StundeDaten S, double H)>(); int klasse = Klasse(D.Stunden[1].Code) >= 2 ? Klasse(D.Stunden[1].Code) : -1; foreach (var q in kand) { int k = Klasse(q.S.Code); if (k < 2) continue; if (wahl.Count < 3 && k != klasse && (wahl.Count == 0 || q.H - wahl[wahl.Count - 1].H >= 2)) { wahl.Add(q); klasse = k; } }
            if (wahl.Count == 0) foreach (var q in kand) if (wahl.Count < 2 && (int)q.H % 4 == 0) wahl.Add(q);
            foreach (var q in wahl) marken.Add((Z(bMarken, q.S), q.H));
            for (int i = 0; i < 5 && 3 + 2 * i < D.Stunden.Count; i++) wzeichen.Add((Z(bWz, D.Stunden[3 + 2 * i]), (i + 1.6) / 6));
        }
        public override void Frisch()
        {
            if (Isl.NurKreis || !gebaut) return; zeitW.Setze(D.Zeit); WetterFest(); HerzenNeu(); BogenZeichen(); TagNeu(); if (Isl.Zustand == null) return;
            Ziele(Isl.Zustand, .46, 1); Instrument(Isl.Zustand, false, true);
        }
        /// <summary>Karte oder Welt umgestellt: Der Bogen verwandelt sich weich.</summary>
        public override void Gewaehlt(string was) { if (Isl.Zustand == null) return; Ziele(Isl.Zustand, .46, 1); Instrument(Isl.Zustand, false); }

        void Ziele(string z, double antwort, double daempf, bool sofort = false)
        {
            if (Pro) ProZiele(z, sofort); var l = LagenVon(z).Alle; for (int n = 0; n < fAlle.Length; n++) for (int i = 0; i < fAlle[n].Length; i++) { double v = l[n][i]; bool letzter = i == fAlle[n].Length - 1; if (sofort) fAlle[n][i].Setze(v); else if (letzter) fAlle[n][i].Ziel(v, v > 0 ? .4 : .2, 1); else fAlle[n][i].Ziel(v, antwort, daempf); }
        }
        /// <summary>Inhalt eines Teils tauschen: kurz weg, neu gesetzt, wieder da.</summary>
        sealed class Tausch { public string Neu; public Lauf Lauf; }
        void Tausche(Kn e, string neu, Action setz, bool gleich)
        {
            var q = e.Merk as Tausch; if (q == null) e.Merk = q = new Tausch(); if (q.Neu == neu) return; q.Neu = neu; q.Lauf?.Stopp(); q.Lauf = null; if (gleich) { e.Deck = 1; setz(); return; }
            bool da = false; q.Lauf = Isl.Lauf(.28, p => { if (p >= .4 && !da) { da = true; setz(); } e.Deck = p < .4 ? 1 - p / .4 : (p - .4) / .6; });
        }
        string artJetzt = "tag", scheinFarbe = "gold";
        /// <summary>Stellt den Bogen auf das ein, was der Zustand zeigt. still = nur neue Werte, nichts blendet.</summary>
        void Instrument(string z, bool sofort, bool still = false)
        {
            var I = InfoVon(z); string art = I?.Art ?? artJetzt; var an = ARTEN[art]; void S(Feder f, double v) { if (sofort) f.Setze(v); else f.Ziel(v); } foreach (var q in L) S(q.Value.F, an.TryGetValue(q.Key, out var o) ? o : 0);
            double w = R.Klemm(I?.Wert ?? 0), pos = art == "sonne" ? .5 + .46 * (1 - w) : art == "stein" ? .5 : art == "wetter" ? 1 / 12.0 : .015 + .97 * w;
            if (I != null) { if (art == "tag") { posM.Setze(posM.V); S(werteM, 0); } else { if (werteM.Z == 0) posM.Setze(R.Misch(AufBogen(std.V), posM.V, werteM.V)); werteM.Setze(1); S(posM, pos); S(wert, w); } }
            S(herzBogen, art == "herzen" ? 1 : 0); artJetzt = art; if (I != null && stundeJetzt == null) StdZiel(art == "sonne" && I.Seite ? 16.5 + (1 - w) * 1.2 : art == "mond" ? 20.6 : Jetzt); scheinFarbe = art == "tag" || art == "sonne" || art == "licht" || art == "wetter" || art == "welt" ? "gold" : "zw";
            var q0 = LagenVon(z); bool stumm = sofort || still || fIText[3].V < .05; if (q0.IText[3] > 0 && I?.Text != null) Tausche(iText.T, I.Text, () => iText.Setze(I.Text), stumm);
            if (I?.Z != null) { Action Malen(Kn g, double gr) => () => { g.Leeren(); Strich(g, I.Z, gr); }; Tausche(izI, I.Z, Malen(izI, 24), sofort || still || fIZ[3].V < .05); Tausche(bMedZ, I.Z, Malen(bMedZ, 14), sofort || still || L["med"].F.V < .05); }
            if (sofort) std.Setze(std.Z);
        }
        void StdZiel(double h) { if (Math.Abs(std.V - h) > 15) std.Setze(h); else std.Ziel(h); }   // um 4 Uhr früh beginnt der Bogen von vorne

        // ================= Wechsel =================
        bool gewechselt; int nr;
        public override bool Wechsel(Box alt, Box neu, string von, string nach) { gewechselt = true; return true; }
        /// <summary>Solange Quadrate fliegen oder etwas hereinfährt, darf der Motor nicht schlafen.</summary>
        public override double Auftritt => wirbel.Count > 0 || front != null || tor.V != tor.Z || faecher.Any(b => !b.Fremd && b.V != b.Z) ? 1e9 : 0;
        public override void Uebergang(string alt, string z)
        {
            string a = Insel.Art(z); bool eigenAuf = Baukasten.Eigen(Isl, "auf"), eigenHin = Baukasten.Eigen(Isl, "hinweis") && !Pro, gr = Gross(z), warGross = alt != null && Gross(alt), fremd = alt != null && !eigenAuf && (gr || warGross), sofort = alt == null || !gewechselt && !fremd; gewechselt = false;
            bool vorSeite = !sofort && warGross, zer = !sofort && !gr && eigenHin && (Hart(z) || Hart(alt)), ruhig = Hart(z) && !eigenHin; double ta = eigenAuf ? Wahl.Auf.Tempo : 1, th = eigenHin ? Wahl.Hinweis.Tempo : 1; var box = frisch; faecher.RemoveAll(b => !b.K.Da); if (box == null) return;
            // Inhalt: alte Teile laufen rückwärts heraus, neue herein. Kommt derselbe Zustand zurück, geht es von dort weiter. Bei fremder Animation schneidet das Gerüst die Teile frei.
            var gleich = fremd || alt == z ? null : faecher.Find(b => b.Zustand == z && b != box && !b.Fremd); box.V = sofort || fremd && gr ? 1 : gleich != null ? R.Klemm(gleich.V) : 0; box.Z = 1;
            box.Sek = gr ? (vorSeite ? .54 : .82) / ta : ruhig ? .24 : zer ? .34 / th : .34; box.Warte = gleich != null || sofort ? 0 : zer ? .2 / th : gr ? (vorSeite ? .03 / ta : 0) : vorSeite ? .26 / ta : ruhig ? .06 : .1;
            if (gleich != null) { faecher.Remove(gleich); Isl.Entferne(gleich.B); }
            foreach (var b in faecher) { b.K.Faengt = false; if (b.Fremd) continue; if (fremd && b.Zustand == alt) { b.Fremd = true; continue; } b.Z = 0; b.Warte = 0; b.Sek = Gross(b.Zustand) ? (gr ? .22 : .5) / ta : .13; }
            faecher.Add(box); var m = Isl.Box.M;
            // Größe: auf und zu mit derselben Feder
            if (!Isl.FesteForm && !sofort && (gr || vorSeite)) { double da = gr && !vorSeite ? .84 : 1; Isl.W.Ziel(m.W, .5, da); Isl.H.Ziel(m.H, .5, da); Isl.R_.Ziel(m.R, .5, 1); }
            tor.Z = gr ? 1 : 0; tor.Auf = fremd ? .14 : Je(.82, .36) / ta; tor.Zu = fremd ? .26 : Je(.5, .3) / ta; if (fremd || tor.V < .02 || tor.V > .98) tor.Blend = fremd || Pro; if (sofort) tor.V = tor.Z; if (gr && !vorSeite) { var f = Isl.Pinsel(Baukasten.FarbenVon(Isl, "auf").A); riss.Strich = f; riss.OhneSchein(); riss.Schein(f, 4); }
            double me = Math.Max(0, m.H - SH); if (gr) { if (vorSeite) mehr.Ziel(me); else mehr.Setze(me); }
            // Wandernde Teile
            if (gr || vorSeite) Ziele(z, .52, .88, sofort); else Ziele(z, .4, 1, sofort);
            void S(Feder f, double v) { if (sofort) f.Setze(v); else f.Ziel(v); } bool bat = z == "s:battery" && D.HatAkku, la = z == "laden" || bat; S(gross, gr ? 1 : 0); S(sch, Hart(z) ? 1 : 0); S(glut, z == "warten" ? 1 : 0);
            if (la && lat.V < .05) { latX.Setze(bat ? -50 : 0); latY.Setze(bat ? 30 : 2.5); } else if (la) { latX.Ziel(bat ? -50 : 0); latY.Ziel(bat ? 30 : 2.5); } S(lat, la ? 1 : 0); LaterneNeu(z);
            if (gr) { double y = z == "wetter" ? 0 : -46; if (vorSeite || tor.V > .05 && !sofort) szY.Ziel(y); else szY.Setze(y); }
            if (!sofort) schwung.G += (nr % 2 == 1 ? -1 : 1) * (gr && vorSeite ? 20 : gr || vorSeite ? 60 : z == "laden" ? 70 : 34);
            griffB.Geh = a == "wetter" || a == "seite" ? "start" : z == "start" && Isl.Wahl.Karte != "tag" ? Isl.Wahl.KartenSeite(D) : "wetter"; zeitW.G.Geh = a == "wetter" || a == "seite" ? "start" : z == "start" ? "s:calendar" : "start"; Stunde_(null); Instrument(z, sofort);
            // Zerfall in Quadrate
            var F0 = front; foreach (var b in wirbel) if (b.Ab < 0) b.Ab = Isl.T;
            if (zer) { double w0 = Isl.W.V, h0 = Isl.H.V, A0 = F0 != null ? Math.Max(24, FrontWert(F0, Isl.T)) : w0 / 2 + 26; var (fa, fb) = Baukasten.FarbenVon(Isl, "hinweis"); string f = z == "warten" || alt == "warten" && !Hart(z) ? fb : fa; front = new Front { T = Isl.T, A0 = A0, Zu = .19 / th, A1 = m.W / 2 + 44, Auf = .42 / th, F = f }; NeuerWirbel(w0, h0, m.W, m.H, f, Hart(z), th, Wahl.Hinweis.Menge); }
            else if (F0 != null && !sofort) front = new Front { T = Isl.T, A0 = FrontWert(F0, Isl.T), Zu = 0, A1 = m.W / 2 + 44, Auf = .3, Direkt = true, F = F0.F };
            if (!sofort) nr++;
        }
        string latZeichen; bool latAkku = true;
        /// <summary>Die Laterne füllt sich mit dem Akku oder mit dem, was gerade läuft.</summary>
        void LaterneNeu(string z)
        {
            bool bat = z == "s:battery" && D.HatAkku; if (z != "laden" && !bat) { oel.Ziel(0); return; } var l = D.Laden; latAkku = bat || l == null || l.Akku; oel.Ziel(latAkku ? D.Akku / 100.0 : R.Klemm(l.Wert ?? .5));
            string n = latAkku ? null : l.Z ?? "kreis"; if (n == latZeichen) return; latZeichen = n; latZ.Leeren(); if (n == null) return;
            var g = Ort(latZ, -8.5, -8.5, 17 / 24.0); string d = ZeichenWeg(n); Pfad(g, d, "fill", "none", "stroke", "var(--luecke)", "stroke-width", 5.4, "opacity", .8, "stroke-linecap", "round", "stroke-linejoin", "round"); Pfad(g, d, "fill", "none", "stroke", "var(--text)", "stroke-width", 2.2, "stroke-linecap", "round", "stroke-linejoin", "round");
        }
        Action<StundeDaten> stundeText;
        /// <summary>Stunde unter der Maus auf der Wetterseite: Sonne und Himmel wandern dorthin.</summary>
        void Stunde_(StundeDaten s) { stundeJetzt = s; if (s != null || Insel.Art(Isl.Zustand) != "seite") StdZiel(s != null ? Bogenstunde(s.H) + .001 : Jetzt); WetterFest(); stundeText?.Invoke(s); }


        // ================= Jedes Bild =================
        double tAlt = -1, torAlt = -1; bool blendAlt, glutWar, glutFarbe, herzZu; string latFarbe; int pulsHerz = -1; double lichtO = -1; string lichtFarbe; readonly Merker formM = new Merker(), himStand = new Merker(), bk = new Merker(), pk = new Merker(), hk = new Merker(); readonly Merker[] lageM = Enumerable.Range(0, 5).Select(_ => new Merker()).ToArray();
        LinearGradientBrush vBand, vTemp, vHimmel; double wfAlt = -1; double[] ortB = new double[4];

        /// <summary>Riss in der Luft: die Öffnung, durch die eine Seite sichtbar wird.</summary>
        Geometry Risslinse(double v)
        {
            double b = R.Stueck(v, 0, .42), h = R.Weich(R.Stueck(v, .12, .66)), A = Math.Max(SZ, SW) * .62 * R.Aus(b) * (1 + h * 1.4), B = 2 + 330 * h, k6 = 14 * R.Klemm(h * 6); const double cx = SZ / 2, cy = 34; const int n = 22; var o = new List<Point>(); var q = new List<Point>(); static double St(double x) => Math.Floor(x / 7 + .5) * 7;
            for (int i = 0; i <= n; i++)
            {
                double t = i / (double)n * 2 - 1, k = Math.Pow(Math.Max(0, 1 - t * t), .7), x = cx + St(A * t), ro = (Rausch(i, 3) - .5) * k6, ru = (Rausch(i, 9) - .5) * k6; if (o.Count > 0) { o.Add(new Point(x, o[o.Count - 1].Y)); q.Add(new Point(x, q[q.Count - 1].Y)); }
                o.Add(new Point(x, cy - Math.Max(1, St(B * k * .8 + ro)))); q.Add(new Point(x, cy + Math.Max(1, St(B * k + ru))));
            }
            q.Reverse(); return new Weg().Zug(o.Concat(q)).Z().Geo();
        }
        static Point BogenPunkt(double x, double y, double a, double b, double p) => new Point(x - Math.Cos(PI * p) * a, y - Math.Sin(PI * p) * b);
        static Geometry BogenWeg(double x, double y, double a, double b) { a = Math.Max(.1, a); b = Math.Max(.1, b); return new Weg().M(x - a, y).A(a, b, false, true, x + a, y).Geo(); }
        static void BogenStueck(Weg g, double x, double y, double a, double b, double p0, double p1) { var u = BogenPunkt(x, y, a, b, p0); var v = BogenPunkt(x, y, a, b, p1); g.M(u.X, u.Y).A(a, b, false, true, v.X, v.Y); }
        static Geometry BogenTeil(double x, double y, double a, double b, double p0, double p1) { var g = new Weg(); BogenStueck(g, x, y, a, b, p0, p1); return g.Geo(); }

        /// <summary>Der Bogen mit allen Schichten; gerechnet wird nur, wenn sich etwas geändert hat.</summary>
        void BogenBild(double t)
        {
            double bx = fBogen[0].V, by = fBogen[1].V, ba = fBogen[2].V, bb = fBogen[3].V, bd = fBogen[4].V, bo = fBogen[5].V; HerzBild(bx, by, ba, bb, bd);
            bool zu = bo <= .01; bG.An = !zu; griffB.An = !zu && ba > 60; if (zu) { bk.Weg(); foreach (var n in new[] { "welt" }) L[n].G.An = false; return; } bG.Deck = R.Klemm(bo);
            int da = 0, bit = 1; foreach (var q in L.Values) { double v = R.Klemm(q.F.V); if (v > .01) da |= bit; bit <<= 1; if (v != q.Alt) { q.Alt = v; q.G.Deck = v; } q.G.An = v > .01; }
            bool Sicht(string n) => L[n].Alt > .01; double std_ = std.V, pm = R.Misch(AufBogen(std_), posM.V, werteM.V), wf = wert.V, det = R.Stueck(ba, 60, 150), tg = TagAnteil(std_); bool neu = bk.Neu(bx, by, ba, bb, bd, da);
            if (neu)
            {
                var d = BogenWeg(bx, by, ba, bb); double dr = R.Misch(1, 1.5, det); vBand ??= (LinearGradientBrush)Isl.Verlauf("band"); vTemp ??= (LinearGradientBrush)Isl.Verlauf("temp"); vBand.StartPoint = vTemp.StartPoint = new Point(bx - ba, 0); vBand.EndPoint = vTemp.EndPoint = new Point(bx + ba, 0);
                foreach (var e in new[] { bBand, bTemp, bSpur }) { e.D = d; e.Dick = bd; } if (Pro) { foreach (var e in new[] { bBand, bTemp, bSpur }) e.Dick = bd * .5; } bDunkel.D = d; bDunkel.Dick = bd + dr * 2 + .8;
                bRaus.D = BogenWeg(bx, by, ba + bd / 2 + dr / 2, bb + bd / 2 + dr / 2); bRin.D = BogenWeg(bx, by, ba - bd / 2 - dr / 2, bb - bd / 2 - dr / 2); bRaus.Dick = bRin.Dick = dr; if (Pro && Isl.Dunkel) { bRaus.An = true; bRaus.D = d; bRaus.Dick = 1; }
                for (int i = 0; i < 2; i++) { bKugeln[i].Cx = bx + (i == 1 ? ba : -ba); bKugeln[i].Cy = by + bd * .15; bKugeln[i].Rund = bd * .5 + dr; }
                bStriche.An = det > .1 && !Pro; if (det > .1) { var s = new Weg(); for (int i = 1; i < 24; i++) { double p = i / 24.0, q = i % 6 != 0 ? .24 : .5; var u = BogenPunkt(bx, by, ba + bd / 2, bb + bd / 2, p); var v = BogenPunkt(bx, by, ba + bd / 2 - bd * q, bb + bd / 2 - bd * q, p); s.M(u.X, u.Y).L(v.X, v.Y); } bStriche.D = s; bStriche.Deck = det * .55; }
                if (Sicht("marken")) foreach (var q in marken) { var z = BogenPunkt(bx, by, ba, bb, AufBogen(q.H)); q.G.Lage(z.X, z.Y, 0, bd * 1.02 / 24); q.G.Deck = det; }
                if (Sicht("wz")) foreach (var q in wzeichen) { var z = BogenPunkt(bx, by, ba, bb, q.P); q.G.Lage(z.X, z.Y, 0, bd * R.Misch(1.7, 1.55, det) / 24); q.G.Deck = R.Misch(q.P < .35 || q.P > .8 ? 0 : 1, 1, det); }
                if (Sicht("traenen")) foreach (var q in bTraenen) { var z = BogenPunkt(bx, by, ba, bb, q.P); q.G.Lage(z.X, z.Y, 0, bd * R.Misch(1.15, 1.72, det) / 14.8); }
                if (Sicht("ranke"))
                {
                    var pts = new List<Point>(41); for (int i = 0; i <= 40; i++) { double p = i / 40.0, s = Math.Sin(p * 34) * bd * .12; pts.Add(BogenPunkt(bx, by, ba + s, bb + s, p)); }
                    bRanke = new Ranke(pts, R.Misch(1.4, 2.4, det), R.Misch(1.2, 2, det), WechselBlatt(det > .4 ? 17 : 9, .04, .97, bd * .95, .85)); bRAlt.D = new Ranke(pts, 1, 1).D();
                }
                if (griffB.An) { griffB.Griff = new Rect(bx - ba - 14, by - bb - 14, 2 * ba + 28, bb + 24); griffB.Schnitt = new Weg().M(bx - ba - 12, by + 8).A(ba + 12, bb + 12, false, true, bx + ba + 12, by + 8).L(bx + ba - 12, by + 8).A(ba - 12, bb - 12, false, false, bx - ba + 12, by + 8).Z().Geo(); }
            }
            var welt = L["welt"]; if (welt.Alt > .01) { welt.G.Lage(bx, by, 0, ba / 196, bb / 80); welt.G.Deck = welt.Alt * R.Klemm(bo) * R.Stueck(det, .25, .75); }
            if (pk.Neu(pm * 40, wf * 40, tg * 9) | neu)
            {
                var so_ = BogenPunkt(bx, by, ba, bb, pm); double sx = so_.X, sy = so_.Y, gs = R.Misch(bd * 2.5, bd * 2.15, det) / 24;
                if (Sicht("fuell")) { bFuell.D = BogenTeil(bx, by, ba, bb, .012, Math.Max(.013, pm)); bFuell.Dick = bd * Je(.62, .42); } if (Sicht("rest")) { bRest.D = BogenTeil(bx, by, ba, bb, pm, .988); bRest.Dick = bd * Je(.62, .42); }
                if (Sicht("zellen")) { const int n = 18; int an = (int)Math.Round(wf * n); Weg a = new Weg(), b = new Weg(); for (int i = 0; i < n; i++) BogenStueck(i < an ? a : b, bx, by, ba, bb, .02 + (i + .16) / n * .96, .02 + (i + .84) / n * .96); bZAn.D = a; bZAus.D = b; bZAn.Dick = bZAus.Dick = bd * Je(.66, .46); }
                if (Sicht("traenen") && wf != wfAlt) { wfAlt = wf; for (int i = 0; i < bTraenen.Length; i++) bTraenen[i].T.Setze(R.Klemm(wf * 9 - i)); }
                if (Sicht("ranke") && bRanke != null) { double x = R.Klemm(pm) * 40; int i = Math.Min(39, (int)Math.Floor(x)); bRNeu.D = bRanke.D(Math.Max(.01, R.Misch(bRanke.T[i], bRanke.T[i + 1], x - i))); bBluete.Setze(sx, sy, pm * 300, R.Misch(.95, 1.05, det) * bd / 9); }
                double ges = L["gestirn"].Alt, so = Math.Max(ges * tg, L["sonne"].Alt), mo = Math.Max(ges * (1 - tg), L["mond"].Alt); foreach (var (e, o) in new[] { (bSonne, so), (bMond, mo) }) { e.An = o > .01; e.Lage(sx, sy, 0, gs * (.7 + .3 * o)); e.Deck = o; }
                if (Sicht("med")) { bMed.Lage(sx, sy, 0, R.Misch(bd * .82, bd * 1.18, det) / 12); bMedZ.An = det > .3; bMedP.Deck = 1 - R.Stueck(det, .1, .4); }
                bLicht.Lage(sx, sy, 0, bd * .24); schein.Lage(SZ / 2 + sx / Math.Max(1, SW / SZ), sy - szY.V); ortB = new[] { sx, sy, gs, 0 };
            }
            if (lichtFarbe != scheinFarbe) bLicht.Attr("fill", "url(#sch_" + (lichtFarbe = scheinFarbe) + ")"); double lo = artJetzt == "herzen" || artJetzt == "traenen" || artJetzt == "welt" ? 0 : 1; if (lichtO != lo) bLicht.An = (lichtO = lo) > 0;
            if (det > .3 && Sicht("ranke")) bBluete.Dreh(t * 9 % 360);
        }
        /// <summary>Herzen: als Reihe oder auf dem Bogen verteilt, dazwischen wandern sie.</summary>
        void HerzBild(double bx, double by, double ba, double bb, double bd)
        {
            if (Pro) { AkkuBild(); return; }
            double x = fHerz[0].V, y = fHerz[1].V, s = fHerz[2].V, o = fHerz[3].V, hb = herzBogen.V; if (!(hb > .002 ? hk.Neu(x, y, s, o, hb, bx, by, ba, bb, bd) : hk.Neu(x, y, s, o, hb))) return; herzZu = o <= .01; herzG.An = !herzZu; if (herzZu) return; herzG.Deck = R.Klemm(o);
            double gb = R.Misch(1.95, 1.6, R.Stueck(ba, 60, 150)) * bd / 12; for (int i = 0; i < herzen.Length; i++) { var a = BogenPunkt(bx, by, ba, bb, .09 + i * .205); herzen[i].G.Lage(R.Misch(x + s * (-27.5 + i * 13.75), a.X, hb), R.Misch(y, a.Y, hb), 0, R.Misch(s, gb, hb)); }
        }
        void LageVon(int nr_, Kn e, Feder[] f, double teiler) { if (!lageM[nr_].Neu(f[0].V, f[1].V, f[2].V, f[3].V)) return; double o = R.Klemm(f[3].V); e.An = o > .01; e.Deck = o; e.Lage(f[0].V, f[1].V, 0, f[2].V / teiler); }

        public override void Bild(double w, double h, double r)
        {
            if (!gebaut || Isl.NurKreis) return; double t = Isl.T, dt = tAlt < 0 ? 0 : Math.Max(0, t - tAlt); tAlt = t; Zug(ref tor.V, tor.Z, ref tor.Warte, dt, tor.Z > 0 ? tor.Auf : tor.Zu); double gr = gross.V, to = tor.V, mitte = w / 2;
            // Form
            bool form = formM.Neu(w, h, r); if (form)
            {
                var d = Umriss(w, h, r, .6); koerper.D = r1.D = r2.D = glueh.D = glueh2.D = d; r3.D = Umriss(w, h, r, .1); r4.D = Umriss(w, h, r, 3.6); grundFarbe.B = w + 20; grundFarbe.H = h + 5;
                double g = .56 + .24 * gr; foreach (var e in enden) e.G.Lage(e.S > 0 ? w + 2 : -2, h / 2, 0, e.S * g, g); krone.Lage(mitte, .8, 0, .66 + .24 * gr); fuss.Lage(mitte, h + 1, 0, .62 + .38 * gr);
                schatten.Lage(mitte, 0, 0, w / 408, Math.Min(h, 70) / 62); szene.Lage(mitte - SZ / 2, 0); rankenBlatt.Lage(mitte - SW / 2, 0); riss.Lage(mitte - SZ / 2, 0); dauerM.Lage(mitte, 0); kartenBlatt.Lage(mitte, 0);
            }
            rankenUnten.Lage(0, mehr.V);
            // Zerfall
            if (front != null)
            {
                bool aus = t - front.T >= front.Zu + front.Auf; Geometry d = null, k = null; if (!aus) (d, k) = Felder(FrontWert(front, t), w, h); foreach (var e in new[] { Isl.Grund, Isl.Inhalt, dauer, rand, hinten }) e.Schnitt = d; kante.D = k; if (aus) front = null; else kante.Strich = Isl.Pinsel(front.F ?? "var(--zw)");
            }
            if (wirbel.Count > 0) WirbelBild(w);
            // Schattenwelt und Glut
            double sc = sch.V, gl = glut.V, puls = .5 + .5 * Math.Sin(t * 2.3); schatten.An = sc > .01; if (sc > .01) { schG[0].Deck = sc * (1 - gl); schG[1].Deck = sc * gl; }
            if (sc > .01 || glutWar)
            {
                bool gf = gl > .5; if (!glutWar || gf != glutFarbe) { glutFarbe = gf; var f = Isl.Palette[gf ? "glut" : "zw"]; glueh.Strich = f; glueh.OhneSchein(); glueh.Schein(f, 3); } glutWar = sc > .01; glueh.An = glutWar; glueh.Deck = sc * (gf ? .55 + .45 * puls : .6); glueh2.An = glutWar && gf; glueh2.Deck = gf ? sc * puls * .8 : 0;
            }
            glutL.An = gl > .02 && !Pro; if (glutL.An) for (int i = 0; i < glutTeile.Length; i++) { double l = 2.6 + Rausch(i, 1) * 2, p = (t / l + Rausch(i, 2)) % 1, g = 1.5 + 2.2 * Rausch(i, 5); Quadrat(glutTeile[i], -196 + i * 49 + Math.Sin(p * 6 + i) * 4, 64 - p * 46, g * (1 - p * .5), p * 120, Math.Sin(PI * p) * .75 * gl); }
            // Seiten: Riss, Szene, Ranken
            bool an = to > .001; szene.An = an; rankenBlatt.An = an && !Pro; if (an)
            {
                if (to != torAlt || blendAlt != tor.Blend)
                {
                    bool bl = blendAlt = tor.Blend; szene.Deck = rankenBlatt.Deck = bl ? to : 1; if (bl) { szene.Schnitt = null; riss.Deck = 0; } else { var d = Risslinse(to); szene.Schnitt = to > .8 ? null : d; riss.D = d; riss.Deck = R.Klemm(to / .06) * (1 - R.Stueck(to, .5, .72)); }
                    double v = bl ? 1 : R.Sinus(R.Stueck(to, .08, .92)); if (ranken[0].V[0] != v) { var d1 = ranken[0].R.D(v); var d2 = ranken[2].R.D(v); for (int i = 0; i < 4; i++) { ranken[i].V[0] = v; ranken[i].E.D = i < 2 ? d1 : d2; } }
                }
                // Breite Seiten: die Landschaft etwas strecken
                double bz = Math.Max(1, SW / SZ); szG.Lage(SZ / 2 * (1 - bz), szY.V, 0, bz, 1); ruhig2.Deck = R.Stueck(szY.V, -46, 0); for (int i = 0; i < wolken.Length; i++) wolken[i].Lage(Math.Sin(t * .05 + i * 2.1) * 22, 0);
                double hw = R.Klemm(himWeich.V); if (himStand.Neu(std.V, hw, Isl.Dunkel ? 1 : 0))
                {
                    var ti = WeltTafel(weltId); double tg = TagAnteil(std.V), nacht = 1 - tg; var c = Isl.Dunkel ? new[] { Colors.Black, Colors.Black, Colors.Black } : HimmelBei(std.V); if (ti.Himmel != null && !Isl.Dunkel) for (int i = 0; i < 3; i++) c[i] = Farben.Mische(Farben.Mische(c[i], ti.Himmel[i], ti.Stark), Color.FromRgb(4, 6, 12), nacht * .42); if (Pro && !Isl.Dunkel) for (int i = 0; i < 3; i++) c[i] = Ruhe(c[i]);
                    if (hw < 1 && himAlt != null) for (int i = 0; i < 3; i++) c[i] = Farben.Mische(himAlt[i], c[i], hw); himJetzt = c; vHimmel ??= (LinearGradientBrush)Isl.Verlauf("himmel"); for (int i = 0; i < 3; i++) vHimmel.GradientStops[i].Color = c[i]; sterne.Deck = .8 * nacht; foreach (var q in welten.Values) if (q.Fenster != null) q.Fenster.Deck = R.Misch(1, .5, tg);
                }
            }
            else if (torAlt > 0) riss.Deck = 0; torAlt = to; WeltBild(w, h, r, t, an, form); TeilchenBild(w, h, t);
            BogenBild(t); LageVon(0, zeichenG, fZeichen, 24); LageVon(1, izG, fIZ, 24); LageVon(2, gradW.G, fGrad, 40); LageVon(3, zeitW.G, fZeit, 40); LageVon(4, iText.G, fIText, 40);
            if (Pro) ProBild(w, h); else LaterneBild(w, h, t, gl);
            // Inhalte
            for (int i = faecher.Count - 1; i >= 0; i--)
            {
                var b = faecher[i]; if (b.Fremd) { if (!b.K.Da) { faecher.RemoveAt(i); continue; } foreach (var q in b.Leben) q(t); continue; }
                Zug(ref b.V, b.Z, ref b.Warte, dt, b.Sek); Stelle(b, t); if (b.V <= 0 && b.Z == 0) { faecher.RemoveAt(i); Isl.Entferne(b.B); }
            }
        }

        void LaterneBild(double w, double h, double t, double gl)
        {
            double la = R.Klemm(lat.V, 0, 1.2), oe = oel.V, ly = R.Misch(h + 3.2, latY.V, la), ruhe = Isl.Ruhig ? 0 : 1, wi = schwung.V + ruhe * Math.Sin(t * 1.05) * 1.6 * (1 - .4 * la), fl = 1 + ruhe * (.05 * Math.Sin(t * 9) * la + .04 * Math.Sin(t * 5.3 + 1) * la); if (schwung.V != 0 && Math.Abs(schwung.V) < .15 && Math.Abs(schwung.G) < .6) schwung.Setze(0);
            laterne.Lage(w / 2 + latX.V * la, ly, wi); double ks = R.Misch(.24, 1, la), ka = R.Klemm(la * 1.6); foreach (var e in new[] { kaefig, kaefigV }) { e.An = ka > .02; e.Deck = ka; e.Lage(0, 0, 0, ks); } kappe.Deck = R.Klemm(1 - la * 2); kappe.An = la < .5;
            double fg = R.Misch(.92, .55 + .85 * oe, la) * fl, fy = R.Misch(11.6, 31.5, la); flamme.Lage(0, fy, 0, fg, fg * (1 + ruhe * .06 * Math.Sin(t * 7) * la)); double gold = R.Klemm(la), warm = R.Klemm(gl) * (1 - gold); foreach (var (e, o) in new[] { (flammeC, gold), (flammeB, warm), (flammeA, (1 - gold) * (1 - warm)) }) { e.Deck = o; e.An = o > .005; }
            string sf = la > .5 ? "gold" : gl > .5 ? "glut" : "zw"; if (sf != latFarbe) { latFarbe = sf; latSchein.Attr("fill", "url(#sch_" + sf + ")"); } latSchein.Lage(0, fy, 0, R.Misch(11 + ruhe * 1.5 * Math.Sin(t * 1.4), 22 + 14 * oe, la) / 30); latSchein.Deck = R.Misch(.75, 1, la);
            bool z = !latAkku && la > .02; latZ.An = z; if (z) latZ.Deck = R.Klemm(la * 1.6 - .4);
            if (la > .02)
            {
                double offen = !latAkku && D.Laden != null && D.Laden.Wert == null ? .12 * Math.Sin(t * 2) : 0, y = 43.5 - 28.5 * R.Klemm(oe + offen), q = ruhe * Math.Sin(t * 2.2) * 1.1; oelF.D = new Weg().M(-18, y + q).Q(-9, y - q * 1.6, 0, y).Q(9, y + q * 1.6, 18, y - q).V(46).H(-18).Z();
                int hz = latAkku && viertel > 0 ? (viertel - 1) / 4 : -1; if (hz != pulsHerz) { foreach (var e in herzen) if (e.Voll != null) e.Voll.Deck = 1; pulsHerz = hz; } if (hz >= 0 && hz < herzen.Length && herzen[hz].Voll != null) herzen[hz].Voll.Deck = 1 - .5 * R.Klemm(la) * (.5 + .5 * Math.Sin(t * 3.4));
            }
            else if (pulsHerz >= 0) { pulsHerz = -1; foreach (var e in herzen) if (e.Voll != null) e.Voll.Deck = 1; }
        }
    }
}
