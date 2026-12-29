using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    /// <summary>
    /// Breath of the Wild: Tafel aus Schiefer mit eingelegten Linien. Orange in Ruhe, Blau sobald etwas aktiv ist.
    /// Grund = Stein, Landschaft, Merkmal der Welt. Inhalt = Texte je Zustand. stand = Anzeigen, die in jedem Zustand dieselben sind und nur wandern.
    /// Die runde Karte ist das Leitinstrument: Ihr Gesicht wechselt, Fassung und Ring bleiben dieselben.
    /// </summary>
    public sealed partial class Botw : Spiel
    {
        public override string Key => "wild";
        public override Thickness Ueberstand => new Thickness(0);
        public override double Auftritt => 1.4;

        const double P = Math.PI, OFFEN = 340, TIEFE = 148;      // OFFEN: Halbmesser, ab dem alles freiliegt; TIEFE: so weit fällt der Tropfen
        const string SCHRIFT = "Bahnschrift,\"Segoe UI Variable Text\",\"Segoe UI\",sans-serif", SCHMAL = "font-stretch:87.5%;";

        // ---------- Rechnen ----------
        static double M(double a, double b, double t) => a + (b - a) * t;
        static double K(double v, double a = 0, double b = 1) => v < a ? a : v > b ? b : v;
        static double S(double t, double von, double bis) => K((t - von) / (bis - von));
        static double Rund2(double v) => Math.Round(v * 100) / 100;
        static string F(string n) => "var(--bw-" + n + ")";
        /// <summary>Zahlen im SVG-Text immer mit Punkt.</summary>
        static string I(FormattableString s) => FormattableString.Invariant(s);
        static string Z(double v) => Weg.Z2(v);
        static bool Gross(string z) => z != null && Insel.Gross(z);
        static Color Mische(Color a, Color b, double v) => Farben.Mische(a, b, v);

        // ==================== Farben: Hyrule Field ist die Grundfassung, jede Welt ändert Stein, Landschaft und die zwei Leuchtfarben ====================
        static Dictionary<string, string> Lies(string s) => s.Split(' ').Select(q => q.Split(':')).ToDictionary(q => q[0], q => q[1]);
        static readonly Dictionary<string, string> HELL = Lies("t:#F4F8F9 t2:#B9C8CF akku:#6FE67F pfeil:#FFE08A aufblau:#06222D auforange:#2A1500 s1:#5A6572 s2:#363E48 s3:#252B33 kante:#8E9CAC gravur:#FFFFFF gravurA:.085 tief:#10171C tief2:#1D3039 rille:#13181D rand:#5C6773 h1:#14212C h2:#1F3947 h3:#3B6A72 fern:#294754 fernL:#3B6070 mitte:#1F3A42 mitteL:#2A4C55 nah:#152A30 gras:#2B5247 gras2:#1C3A35 wolke:#A9CBD6 feld:#0C1418 feldA:.72 strichA:0 reif:#F2FAFF");
        static readonly Dictionary<string, Dictionary<string, string>> WELT = new Dictionary<string, Dictionary<string, string>>
        {
            ["hyrule"] = Lies("t2:#BCCBBE s1:#4F6350 s2:#2F3F33 s3:#1F2B23 kante:#8FAF92 tief:#0E1711 tief2:#1C3625 rille:#111A14 rand:#4F6854 h1:#10211A h2:#1C3B2C h3:#3F6E52 fern:#264A38 fernL:#356350 mitte:#1C3D2B mitteL:#28523A nah:#12291D gras:#2A5C3A gras2:#1A4029 wolke:#A5C7B2 feld:#0A130D"),
            ["gerudo"] = Lies("t:#FCF8EC t2:#DFD2B2 s1:#B08F4E s2:#71572A s3:#48361A kante:#E6C882 gravurA:.12 tief:#1C150A tief2:#453415 rille:#261C0C rand:#9A7B42 h1:#2E2A2C h2:#6E5430 h3:#C08F3E fern:#7C5D2C fernL:#A8823F mitte:#6A5124 mitteL:#96763A nah:#403112 gras:#7A6428 gras2:#574719 wolke:#F0D28E feld:#171106 feldA:.7"),
            ["hebra"] = Lies("t2:#C4D2E0 s1:#8298AE s2:#46586C s3:#2B384A kante:#D5E6F6 gravurA:.13 tief:#0E1620 tief2:#22384F rille:#18222E rand:#7389A0 h1:#0B1424 h2:#17304A h3:#3B6684 fern:#2A4560 fernL:#9DBBD2 mitte:#2E4D69 mitteL:#6F92AE nah:#1D3449 gras:#16293A gras2:#20384D wolke:#C6DAEA feld:#0A121B feldA:.72"),
            ["eldin"] = Lies("t:#FCF3EF t2:#DDBDB2 s1:#5E3A34 s2:#35201D s3:#1D1110 kante:#A8604F gravurA:.08 tief:#150A08 tief2:#451A12 rille:#0D0605 rand:#7A4336 h1:#1C0A0C h2:#521A16 h3:#A8371F fern:#451A18 fernL:#74291F mitte:#301413 mitteL:#5C231D nah:#1A0C0B gras:#3A1B17 gras2:#281211 wolke:#A85A48 feld:#120807 feldA:.74"),
            ["zora"] = Lies("t2:#BCD3E2 s1:#5E8CA6 s2:#2B526B s3:#1A3448 kante:#A8DCEE gravurA:.12 tief:#0A1722 tief2:#133A52 rille:#0F2231 rand:#4E7F99 h1:#0B1830 h2:#143E5E h3:#2D7690 fern:#1E4C68 fernL:#4B8CA8 mitte:#14415C mitteL:#2C6D88 nah:#0C2638 gras:#1C5B74 gras2:#134359 wolke:#9CCFE6 feld:#07131D feldA:.72"),
            ["faron"] = Lies("t2:#C4D6B4 s1:#5F7F48 s2:#36502C s3:#1F3019 kante:#A8D47C gravurA:.09 tief:#0C170A tief2:#1B3D18 rille:#121D0E rand:#5C7F42 h1:#102413 h2:#1E4F26 h3:#57924A fern:#2A6432 fernL:#3F8040 mitte:#1A4A22 mitteL:#2F6D2C nah:#0F2C12 gras:#3B8430 gras2:#235A1F wolke:#B4D8A4 feld:#0A1408 feldA:.72"),
            ["korok"] = Lies("t2:#C0D3C8 s1:#647668 s2:#3A483F s3:#242E28 kante:#A3BFAE gravurA:.09 tief:#0D1613 tief2:#1D3A30 rille:#131B17 rand:#5B6F62 h1:#12211F h2:#284B43 h3:#5A8573 fern:#33594E fernL:#4A7566 mitte:#1D3A31 mitteL:#356152 nah:#10231D gras:#295A43 gras2:#183D2E wolke:#BFE0D0 feld:#091310 feldA:.7")
        };
        string Welt => WeltFarben.Von(Key, Isl.Wahl.Welt).Key;
        static string Mf(string a, string b, double t) => Farben.Mische(a, b, t);

        /// <summary>Alle Farben der Welt; Farben mit Deckkraft sind schon fertig gemischt (feldT, strichT, gravurT).</summary>
        Dictionary<string, string> Werte()
        {
            var w = WeltFarben.Von(Key, Isl.Wahl.Welt); string b = w.A, o = w.B, k = w.Key; var q = new Dictionary<string, string>(HELL); foreach (var e in WELT[k]) q[e.Key] = e.Value;
            q["b"] = b; q["o"] = o; q["gravur"] = "#FFFFFF"; q["zeichen"] = Mf(b, "#FFFFFF", .74); q["warn"] = k == "hyrule" || k == "eldin" ? o : "#FF9A3C"; q["aufblau"] = Mf(b, "#000000", .86);      // Warten und Auflegen bleiben in jeder Welt eine Warnfarbe, nie Grün oder Eisblau
            if (Pro) { Gedeckt(q); b = q["b"]; o = q["o"]; q["aufblau"] = Mf(b, "#000000", .86); }
            if (Isl.Dunkel)       // Dark Mode: schwarz, nur die zwei Leuchtfarben der Welt
            {
                string Dunkler(double v) => Mf(b, "#000000", v);
                foreach (var n in "s1 s2 s3 tief tief2 rille h1 fern mitte nah feld".Split(' ')) q[n] = "#000000";
                q["h2"] = Dunkler(.93); q["h3"] = Dunkler(.74);      // am Horizont glüht die Farbe der Welt
                q["t"] = Mf(b, "#FFFFFF", .74); q["t2"] = Mf(b, "#9AA6AC", .5); q["zeichen"] = b; q["akku"] = b; q["pfeil"] = o; q["kante"] = Dunkler(.5); q["gravur"] = b; q["gravurA"] = ".1"; q["rand"] = Dunkler(.66);
                q["fernL"] = Dunkler(.78); q["mitteL"] = Dunkler(.86); q["gras"] = Dunkler(.76); q["gras2"] = Dunkler(.83); q["wolke"] = Dunkler(.8); q["feldA"] = ".8"; q["strichA"] = ".4"; q["reif"] = Dunkler(.42);
            }
            string Mit(string farbe, string a) { var c = Farben.Lies(farbe); return I($"rgba({c.R},{c.G},{c.B},{a})"); }
            var r = new Dictionary<string, string>(); foreach (var e in q) if (!e.Key.EndsWith("A")) r["bw-" + e.Key] = e.Value;
            r["bw-feldT"] = Mit(q["feld"], q["feldA"]); r["bw-strichT"] = Mit(b, q["strichA"]); r["bw-gravurT"] = Mit(q["gravur"], q["gravurA"]); r["luecke"] = q["tief"]; return r;
        }

        // Die Farben, die je Bild gemischt werden; fa zählt bei jeder Änderung hoch
        Color ft, ft2, fb, fo, fz, fwarn, fakku, faufblau, fauforange, frand; int fa; bool neu = true, gebaut, striche; string farbKey; Lauf farbLauf;
        static readonly Color Warm = Farben.Lies("#E9F2DF");
        void Lesen()
        {
            Color C(string n) => Isl.Palette.Farbe("bw-" + n);
            ft = C("t"); ft2 = C("t2"); fb = C("b"); fo = C("o"); fz = C("zeichen"); fwarn = C("warn"); fakku = C("akku"); faufblau = C("aufblau"); fauforange = C("auforange"); frand = C("rand"); fa++; neu = true;
            bool an = C("strichT").A > 0; if (an != striche) { striche = an; foreach (var l in laender) l.Umranden(an); }
        }
        public override void Farbe()
        {
            string key = Welt + (Isl.Dunkel ? "|dunkel" : "") + "|" + Isl.Wahl.LeuchtA + "|" + Isl.Wahl.LeuchtB;
            if (!gebaut) { farbKey = key; Isl.Palette.Setze(Werte()); Lesen(); return; }
            if (farbKey == key) { neu = true; return; }
            farbKey = key; farbLauf?.Stopp(); Isl.Palette.Ziele(Werte()); farbLauf = Isl.Lauf(.32, q => { Isl.Palette.Mische(R.Weich(q)); Lesen(); });
        }

        // ==================== Symbole: gerade Linien mit Punkten an den Gelenken, wie Sternbilder ====================
        static string Pk(params double[] xy) { string s = ""; for (int i = 0; i < xy.Length; i += 2) s += I($"<circle cx=\"{xy[i]}\" cy=\"{xy[i + 1]}\" r=\"1.75\" fill=\"currentColor\" stroke=\"none\"/>"); return s; }
        static string Pf(string d) => "<path d=\"" + d + "\"/>";
        static readonly Dictionary<string, string> RUNE = new Dictionary<string, string>
        {
            ["weiter"] = Pf("M9.5,5 L16.5,12 L9.5,19"),
            ["Notiz"] = Pf("M6,3.5 H14.5 L18.5,7.5 V20.5 H6 Z M9.5,12 H15 M9.5,16 H13") + Pk(18.5, 7.5),
            ["Timer"] = Pf("M6.5,3.5 H17.5 M6.5,20.5 H17.5 M8,3.5 V7.5 L16,16.5 V20.5 M16,3.5 V7.5 L8,16.5 V20.5") + Pk(12, 12),
            ["kopieren"] = Pf("M9,9 H20 V20 H9 Z M6,15 H4 V4 H15 V6") + Pk(4, 4, 20, 20),
            ["zweig"] = Pf("M7,5.5 V18.5 M17,8 V11 L7,15.5") + Pk(7, 4.6, 7, 19.4, 17, 7),
            ["Buero"] = Pf("M3.5,8 H20.5 V19.5 H3.5 Z M9,8 V4.5 H15 V8 M3.5,13 H20.5") + Pk(12, 13),
            ["ton"] = Pf("M4,9.5 H8 L13,5 V19 L8,14.5 H4 Z M16.7,9.5 V14.5 M20.3,6.5 V17.5"),
            ["kalender"] = Pf("M4,6 H20 V20 H4 Z M4,10.5 H20 M8.5,3.5 V6 M15.5,3.5 V6") + Pk(12, 15.3),
            ["Mehr"] = Pf("M12,5 L19,12 L12,19 L5,12 Z") + Pk(12, 5, 19, 12, 12, 19, 5, 12),
            ["chat"] = Pf("M3.5,5 H20.5 V16 H11.5 L7,20 V16 H3.5 Z") + Pk(8.2, 10.6, 12, 10.6, 15.8, 10.6),
            ["achtung"] = "<path d=\"M12,4.2 V14\" stroke-width=\"2.6\"/><circle cx=\"12\" cy=\"18.8\" r=\"1.9\" fill=\"currentColor\" stroke=\"none\"/>",
            ["claude"] = Pf("M5,7 L12,12 L19,7 M12,12 V19.5") + Pk(5, 7, 19, 7, 12, 12, 12, 19.5),
            ["laden"] = Pf("M12,3.5 V14.5 M7,10 L12,15 L17,10 M5,20 H19") + Pk(5, 20, 19, 20),
            ["uhr"] = Pf("M12,3.5 L20.5,12 L12,20.5 L3.5,12 Z M12,8 V12.4 L15,14") + Pk(12, 3.5, 12, 20.5),
            ["mensch"] = Pf("M15.8,7.8 A3.8,3.8 0 1 1 8.2,7.8 A3.8,3.8 0 0 1 15.8,7.8 M4.5,20.5 V17.5 L8,14.5 H16 L19.5,17.5 V20.5"),
            ["stern"] = Pf("M12,3 L14.4,9.6 L21,12 L14.4,14.4 L12,21 L9.6,14.4 L3,12 L9.6,9.6 Z"),
            ["vor"] = Pf("M5,5 L13,12 L5,19 Z M17.5,5 V19"), ["rueck"] = Pf("M19,5 L11,12 L19,19 Z M6.5,5 V19"), ["spiel"] = Pf("M7,4.5 L19,12 L7,19.5 Z"), ["senden"] = Pf("M5,12 H18 M12.5,6.5 L18.5,12 L12.5,17.5"),
            ["mischen"] = Pf("M3.5,7 H7.5 L15.5,17 H20 M3.5,17 H7.5 L15.5,7 H20 M17.5,4.5 L20,7 L17.5,9.5 M17.5,14.5 L20,17 L17.5,19.5"), ["wieder"] = Pf("M4,11.5 V7 H18 M15,3.8 L18.4,7 L15,10.2 M20,12.5 V17 H6 M9,13.8 L5.6,17 L9,20.2")
        };
        /// <summary>Namen, für die es eine eigene Rune gibt; in der Übersicht heißen Stift, Uhr, Büro und Mehr anders als auf den Seiten.</summary>
        static string RuneInnen(string name) => name == "sanduhr" ? RUNE["Timer"] : RUNE.TryGetValue(name ?? "", out var r) ? r : Pf(Zeichen.Linie(name));
        static string KachelRune(string z) => z switch { "stift" => "Notiz", "uhr" => "Timer", "buero" => "Buero", "mehr" => "Mehr", _ => z };
        /// <summary>Rune der Größe gr mit linker oberer Ecke bei x, y. Farbe über Attr("color") oder SchriftFarbe.</summary>
        Kn Rune(Kn wo, string name, double gr, double x, double y, string farbe = null, double dick = 1.7)
        {
            var g = Isl.G(wo); g.Attr("fill", "none").Attr("stroke", "currentColor"); g.Dick = dick; if (farbe != null) g.Attr("color", F(farbe)); g.Innen(RuneInnen(name)); return g.Lage(x, y, 0, gr / 24);
        }
        // Wetter: Grundform aus Zeichen.cs, für die kleine Größe nachgezogen (Wolke hinter der Sonne klarer)
        const string WolkeW = "M6,18 C2.4,18 1.9,13.3 5.4,12.7 C5.5,8.9 10,7.7 11.9,10.3 C13.9,7.4 18.7,8.5 18.5,12.5 C22.2,12.8 22,18 18.4,18 Z";
        static string Wetter(int code, bool tag)
        {
            if (code == 2) return "<g transform=\"translate(8.1,-2.4) scale(.68)\">" + Zeichen.Wetter("botw", 0, tag) + "</g><path transform=\"translate(-1.6,4.6) scale(.95)\" d=\"" + WolkeW + "\" stroke=\"var(--luecke)\" stroke-width=\"2.6\" paint-order=\"stroke\"/>";
            if (code == 3) return "<path transform=\"translate(8.4,-2.2) scale(.7)\" d=\"" + WolkeW + "\"/><path transform=\"translate(-1.6,4.2) scale(.95)\" d=\"" + WolkeW + "\" stroke=\"var(--luecke)\" stroke-width=\"2.6\" paint-order=\"stroke\"/>";
            return Zeichen.Wetter("botw", code, tag);
        }
        Kn WetterZeichen(Kn wo, int code, bool tag) { var g = Isl.G(wo); g.Attr("fill", F("zeichen")); if (!Pro) g.Schein(Isl.Pinsel(F("b")), 2.4); g.Innen(Wetter(code, tag)); return g; }
        static string Wort(int c) => c <= 1 ? "Klar" : c == 2 ? "Teilweise bewölkt" : c == 3 ? "Bewölkt" : c == 45 || c == 48 ? "Nebel" : c >= 95 ? "Gewitter" : c >= 71 && c <= 77 || c == 85 || c == 86 ? "Schnee" : c >= 80 ? "Schauer" : "Regen";

        // ==================== Wege: gerade Stücke und Bögen mit Länge, damit Rillen, Licht und Rand dieselbe Form benutzen ====================
        sealed class Umriss
        {
            struct Teil { public bool Rund; public double L, A, B, C, D, R; }      // gerade: von A,B nach C,D · Bogen: Mitte A,B, Halbmesser R, Winkel C bis D
            readonly List<Teil> l = new List<Teil>(); public double U;
            public Umriss Gerade(double a, double b, double c, double d) { double n = Math.Sqrt((c - a) * (c - a) + (d - b) * (d - b)); if (n < 1e-6) n = 1e-6; l.Add(new Teil { L = n, A = a, B = b, C = c, D = d }); U += n; return this; }
            public Umriss Bogen(double x, double y, double r, double a, double b) { double n = Math.Max(1e-6, r * (b - a)); l.Add(new Teil { Rund = true, L = n, A = x, B = y, R = r, C = a, D = b }); U += n; return this; }
            static Point Ort(Teil t, double s) { double q = s / t.L; if (!t.Rund) return new Point(t.A + (t.C - t.A) * q, t.B + (t.D - t.B) * q); double w = t.C + (t.D - t.C) * q; return new Point(t.A + Math.Cos(w) * t.R, t.B + Math.Sin(w) * t.R); }
            static void Dran(Weg g, Teil t, double s, double e) { var q = Ort(t, e); if (t.Rund) g.A(t.R, (t.D - t.C) * (e - s) / t.L > P, true, q.X, q.Y); else g.L(q.X, q.Y); }
            double Um(double s) => (s % U + U) % U;
            public Point Punkt(double s) { s = Um(s); foreach (var t in l) { if (s <= t.L) return Ort(t, s); s -= t.L; } return Ort(l[0], 0); }
            /// <summary>Stück von s0 bis s1 (kürzer als eine Runde).</summary>
            public Geometry Stueck(double s0, double s1)
            {
                double rest = s1 - s0, s = Um(s0); var a = Punkt(s); var g = new Weg().M(a.X, a.Y); int i = 0; for (; i < l.Count - 1 && s > l[i].L; i++) s -= l[i].L;
                for (int n = 0; n < 24 && rest > .004; n++) { var t = l[i]; double e = Math.Min(t.L, s + rest); if (e > s) Dran(g, t, s, e); rest -= e - s; s = 0; i = (i + 1) % l.Count; }
                return g.Geo();
            }
            public Geometry Ganz() { var a = Ort(l[0], 0); var g = new Weg().M(a.X, a.Y); foreach (var t in l) Dran(g, t, 0, t.L); return g.Z().Geo(); }
        }
        static Umriss Tafelweg(double w, double h, double r, double i)
        {
            r = Math.Max(.5, r - i); double x = w - i, y = h - i;
            return new Umriss().Gerade(w / 2, i, x - r, i).Bogen(x - r, i + r, r, -P / 2, 0).Gerade(x, i + r, x, y - r).Bogen(x - r, y - r, r, 0, P / 2).Gerade(x - r, y, i + r, y).Bogen(i + r, y - r, r, P / 2, P).Gerade(i, y - r, i, i + r).Bogen(i + r, i + r, r, P, 1.5 * P).Gerade(i + r, i, w / 2, i);
        }
        /// <summary>Umriss der ganzen Form: Tafel samt überstehender Karte (Mitte kx, ky, Halbmesser kr).</summary>
        static Umriss UmrissMit(double w, double h, double r, double kx, double ky, double kr, double i)
        {
            double q = kr - i, x = w - i, y = h - i; r = Math.Max(.5, Math.Min(r, h / 2) - i);
            if (!(q > 4) || ky - q > i || kx + q < x) return Tafelweg(w, h, r + i, i);
            double xo = kx - Math.Sqrt(q * q - (ky - i) * (ky - i)), a0 = Math.Atan2(i - ky, xo - kx), dx = x - kx, yr = ky + Math.Sqrt(Math.Max(0, q * q - dx * dx)); var u = new Umriss().Gerade(w / 2, i, xo, i);
            if (yr > y - r) { double xu = kx - Math.Sqrt(Math.Max(0, q * q - (y - ky) * (y - ky))); u.Bogen(kx, ky, q, a0, Math.Atan2(y - ky, xu - kx)).Gerade(xu, y, i + r, y); }
            else u.Bogen(kx, ky, q, a0, Math.Atan2(yr - ky, dx)).Gerade(x, yr, x, y - r).Bogen(x - r, y - r, r, 0, P / 2).Gerade(x - r, y, i + r, y);
            return u.Bogen(i + r, y - r, r, P / 2, P).Gerade(i, y - r, i, i + r).Bogen(i + r, i + r, r, P, 1.5 * P).Gerade(i + r, i, w / 2, i);
        }
        public override Geometry Lichtweg(double w, double h, double r) => UmrissMit(w, h, r, w / 2 + tKarte.X.V, tKarte.Y.V, tKarte.D.V / 2, 1.2).Ganz();
        public override bool Trifft(Point p) { if (tKarte == null) return false; double x = p.X - Isl.W.V / 2 - tKarte.X.V, y = p.Y - tKarte.Y.V, r = tKarte.D.V / 2; return x * x + y * y < r * r; }

        // ==================== Maße und Lagen: wo jede Anzeige in jedem Zustand sitzt ====================
        // Große Seiten sind genau so groß wie die der gewohnten Island. Gezeichnet für 546 × 248; DX und DY sagen, wie viel Platz mehr oder weniger da ist.
        double BB => Isl.SeiteB; double BH => Isl.SeiteH; double DX => Isl.SeiteB - 546; double DY => Isl.SeiteH - 248;
        double Kachelschritt => (BB - 94) / 7; double Kachelbreite => Math.Min(56, Kachelschritt - 6); double Stundenbreite => (BB - 28) / 13.2; double Tagbreite => (BB - 25.2) / 6;
        sealed class Ort { public double X, Y, D, S, W, H, P = 20.5, Von = 1, St, A = 1; }
        sealed class Lagen { public Ort Karte, Zeit, Ring, Band, Temp, Laut, Tag; }
        sealed class Teil { public Feder X, Y, D, S, W, H, P, Von, St, A; }
        Teil tKarte, tZeit, tRing, tBand, tTemp, tLaut;
        bool HatWetter => D.Wetter != null && D.Stunden.Count > 0;
        // Das Wetter kann fehlen (ausgeschaltet, noch nicht geladen) und später wieder verschwinden
        int WCode => D.Wetter?.Code ?? 1; double WGrad => D.Wetter?.Grad ?? 0; string WSpanne => D.Wetter == null ? "" : D.Wetter.Min + "° bis " + D.Wetter.Max + "°";
        /// <summary>„Frohe Weihnachten“ statt des Datums, wenn es hineinpasst.</summary>
        string Tagtext(string datum, string stil, double max) => !string.IsNullOrEmpty(D.Gruss) && Breit(Isl, stil, D.Gruss) <= max ? D.Gruss : datum;

        static double Breit(Insel isl, string stil, string t) => string.IsNullOrEmpty(t) ? 0 : isl.El("white-space:nowrap;font-family:" + SCHRIFT + ";" + stil, null, t).Textbreite;
        const string WerStil = "font-size:15px;line-height:18px;font-weight:600", TextStil = "font-size:12.5px;line-height:16px", FrageStil = "font-size:15.5px;line-height:20px;font-weight:600", FrageText = "font-size:13px;line-height:18px;font-stretch:87.5%", KnopfStil = "font-size:13px;line-height:30px;font-weight:600";
        static double KnopfBreit(Insel isl, string t) => K(Math.Ceiling(Breit(isl, KnopfStil, t)) + 22, 40, 118);
        /// <summary>Lange Hinweise machen die Tafel breiter, erst danach wird gekürzt.</summary>
        static double BreiteVon(Insel isl, string z)
        {
            var d = isl.D;
            if (z == "hinweis") return K(Math.Ceiling(54 + Math.Max(Breit(isl, WerStil, d.Nachricht.Wer), Breit(isl, TextStil, d.Nachricht.Text)) + 60), 300, 360);
            double kn = (d.Warten.Ja != null ? KnopfBreit(isl, d.Warten.JaText) + 8 : 0) + (d.Warten.Nein != null ? KnopfBreit(isl, d.Warten.NeinText) + 8 : 0);
            return K(Math.Ceiling(54 + Math.Max(Breit(isl, FrageStil, d.Warten.Wer), Breit(isl, FrageText, d.Warten.Text)) + 8 + kn + 54), 300, 360);
        }
        public override Mass Mass(Insel isl, string z, Seite seite = null)
        {
            switch (Insel.Art(z))
            {
                case "maus": case "musikm": case "mehr": return MehrDaten.Form(isl, z, 15);
                case "hinweis": return new Mass(BreiteVon(isl, "hinweis"), 50, 15);
                case "warten": return new Mass(BreiteVon(isl, "warten"), 50, 15);
                case "musik": return new Mass(300, 36, 13);
                case "laden": return new Mass(230, 36, 13);
                case "start": case "wetter": return new Mass(isl.SeiteB, isl.SeiteH, 24);
                case "seite": return new Mass(isl.SeiteB, isl.SeiteH + (seite != null ? K(seite.Mehr, 0, 300) : 0), 24);
                default: return new Mass(TagBild.DaIn(isl) ? 246 : 200, 36, 13);
            }
        }
        /// <summary>Lage eines Zustands bei Breite w. Steht das Wetter schon in der Karte, macht die Temperatur dem Band Platz; ohne Akku rückt das Band auf.</summary>
        Lagen LageVon(string z, double w)
        {
            Ort Karte(double d, double ab = 3) => new Ort { X = w - ab - d / 2, Y = ab + d / 2, D = d };      // Karte: liegt ganz in der Form
            Lagen l; bool wk = Isl.Wahl.Karte == "wetter" && HatWetter, akku = D.HatAkku;
            switch (Insel.Art(z))
            {
                                case "hinweis": l = new Lagen { Karte = Karte(42, 4), Ring = new Ort { X = 26, Y = 25, D = 30, A = 0 } }; break;
                case "warten": l = new Lagen { Karte = Karte(42, 4), Ring = new Ort { X = 26, Y = 25, D = 30, A = 0 } }; break;
                case "maus": case "musikm": case "mehr": l = MehrLage(z, Karte); break;
                case "musik": l = new Lagen { Karte = Karte(30), Laut = new Ort { X = 212, Y = 18, W = 92, H = 22 } }; break;
                case "laden": l = new Lagen { Karte = Karte(30), Ring = D.Laden.Akku ? new Ort { X = 21, Y = 18, D = 24 } : null }; break;
                case "start": l = new Lagen { Karte = Karte(124, 12), Zeit = new Ort { X = 20, Y = 34, S = 42 }, Ring = new Ort { X = DX + (wk ? 322 : 274), Y = 33, D = 42 }, Temp = new Ort { X = 322 + DX, Y = 33, D = 42 }, Laut = new Ort { X = 370 + DX, Y = 33, W = 42, H = 42 }, Band = new Ort { X = 252 + DX, Y = 62, W = 140, H = 28, P = 22, S = 19 } }; break;
                case "wetter": l = new Lagen { Karte = Karte(84, 10), Zeit = new Ort { X = 402 + DX, Y = 25, S = 17 }, Ring = new Ort { X = 382 + DX, Y = 25, D = 28 }, Temp = new Ort { X = 58, Y = 55, D = 88 }, Band = new Ort { X = 14, Y = 103 + DY * .3, W = BB - 28, H = 38, P = Stundenbreite, S = 21, Von = 0, St = 1 } }; break;
                case "seite": l = new Lagen { Karte = z == "s:office" ? Karte(42, 5) : Karte(112, 12),   /* das Büro braucht die ganze Breite */ Zeit = new Ort { X = 366 + DX, Y = 28, S = 17 } }; break;
                default: l = new Lagen { Karte = Karte(30), Zeit = new Ort { X = 12, Y = 18, S = 16 }, Ring = new Ort { X = 69, Y = 18, D = 24 }, Band = new Ort { X = 86, Y = 6, W = 76, H = 24, P = 23, S = 16 } }; if (!akku) { l.Band.X -= 27; l.Band.W += 27; } break;
            }
            if (!akku) l.Ring = null; if (!HatWetter) { l.Band = null; l.Temp = null; } if (wk && z != "wetter") l.Temp = null;
            if (HatTag && Insel.Art(z) == "ruhe") { l.Band = null; l.Tag = new Ort { X = akku ? 92 : 65, Y = 7, W = akku ? 76 : 103, H = 21 }; } return l;
        }
        /// <summary>Alle Anzeigen auf ihre Plätze schicken. Gleiche Feder wie die Form: Anzeigen und Tafel bewegen sich als Einheit. Wer nicht gebraucht wird, fährt hinter die Karte ein.</summary>
        void Richte(string z, bool sofort)
        {
            double w = z != "ruhe" && Isl.Box != null && Isl.Zustand == z ? Isl.Box.M.W : Mass(Isl, z).W; var l = LageVon(z, w); string a = Insel.Art(z); bool glatt = a == "hinweis" || a == "warten" || a == "laden" || a == "ruhe"; double an = glatt ? .38 : .42, da = glatt ? 1 : .78, kx = l.Karte.X, ky = l.Karte.Y;
            void Zu(Feder f, double v, bool deck = false) { if (f == null) return; if (sofort) f.Setze(v); else if (deck) f.Ziel(v, .34, 1); else f.Ziel(v, an, da); }
            void Alle(Teil t, Ort o) { Zu(t.X, o.X - w / 2); Zu(t.Y, o.Y); Zu(t.D, o.D); Zu(t.S, o.S); Zu(t.W, o.W); Zu(t.H, o.H); Zu(t.P, o.P); Zu(t.Von, o.Von); Zu(t.St, o.St); Zu(t.A, o.A, true); }
            Alle(tKarte, l.Karte); Alle(tRing, l.Ring ?? new Ort { X = kx, Y = ky, D = 20, A = 0 }); Alle(tZeit, l.Zeit ?? new Ort { X = kx - 14, Y = ky, S = 14, A = 0 }); Alle(tBand, l.Band ?? new Ort { X = kx - 14, Y = ky - 11, W = 28, H = 22, S = 15, A = 0 });
            if (tTag != null) Alle(tTag, l.Tag ?? new Ort { X = kx - 14, Y = ky - 11, W = 28, H = 21, A = 0 });
            Alle(tTemp, l.Temp ?? new Ort { X = kx, Y = ky, D = 20, A = 0 }); Alle(tLaut, l.Laut ?? new Ort { X = kx, Y = ky, W = 24, H = 22, A = 0 });
        }

        // ==================== Einlagen: alles, was von Orange auf Blau schaltet. Eine Front läuft vom Ursprung aus darüber ====================
        sealed class Einlage { public double V, Alt, Ziel, Gemalt = -1; public Func<double, double, Point> Ort; public Action<Color> Male; public Land Land; }
        sealed class Front { public Func<Point> Ort; public bool Rein, Funkeln; public double R; }
        List<Einlage> einlagen = new List<Einlage>(); Front front; Lauf frontLauf;
        void Dazu(Func<double, double, Point> ort, Action<Color> male, Land land = null, double v = 0) => einlagen.Add(new Einlage { V = v, Alt = v, Ziel = v, Ort = ort, Male = male, Land = land });
        void Schalte(double ziel, Func<Point> ort, double dauer = .4, double warte = 0, bool rein = false, double weit = 420, bool funkeln = false, Action danach = null)
        {
            foreach (var e in einlagen) { e.Alt = e.V; e.Ziel = ziel; }
            frontLauf?.Stopp(); var fr = front = new Front { Ort = ort, Rein = rein, R = rein ? weit : -30, Funkeln = funkeln };
            frontLauf = Isl.Lauf(dauer, q => fr.R = rein ? M(weit, -40, q) : M(-10, weit + 30, q), null, warte, () => { foreach (var e in einlagen) e.V = e.Ziel; front = null; neu = true; danach?.Invoke(); });
        }
        /// <summary>Wellen als Ringe um ort(), von 0 auf r1.</summary>
        void Wellen(Kn wo, Func<Point> ort, double r1, double dauer, Brush farbe, double warte = 0, int zahl = 3, double abstand = .16, double staerke = 1)
        {
            if (Isl.Ruhig) return;
            for (int n = 0; n < zahl; n++)
            {
                int i = n; Kn c = null; Isl.Lauf(dauer, q => { c ??= Isl.Svg("circle", wo, "fill", "none", "stroke", farbe); var p = ort(); c.Cx = p.X; c.Cy = p.Y; c.Rund = Math.Max(0, r1 * R.Aus(q)); c.Dick = Math.Max(.6, M(3.2, .8, q) - i * .5); c.Deck = staerke * Math.Pow(1 - q, 1.3) * Math.Max(.25, 1 - i * .24); }, null, warte + i * abstand, () => c?.Fort());
            }
        }

        // ==================== Texte, die sich von links schreiben: vorn blau leuchtend, dahinter hell ====================
        sealed class Schrift
        {
            readonly Kn h, b, w, s; readonly double breit, hoch; double zuletzt = -1; readonly RectangleGeometry cb = new RectangleGeometry(), cw = new RectangleGeometry();
            public readonly Kn H; public double Breite => breit;
            public Schrift(Insel isl, Kn wo, string text, string stil, double x, double y, double hoch, double max, string farbe, string blau)
            {
                this.hoch = hoch; H = h = isl.El(I($"left:{x}px;top:{y}px;white-space:nowrap;{stil}"), wo); b = isl.El("color:" + F(blau), h, text ?? ""); w = isl.El("color:" + F(farbe), h, text ?? ""); breit = Math.Max(1, b.Textbreite);
                if (max > 0 && breit > max) { breit = max; foreach (var k in new[] { b, w }) { k.B = max; k.Attr("text-overflow", "ellipsis"); } }
                s = isl.El(I($"left:0;top:{hoch * .08}px;width:2px;height:{hoch * .84}px;opacity:0;background:{F(blau)}"), h);
            }
            public void Zeige(double q)
            {
                q = K(q); if (q == zuletzt) return; zuletzt = q; double v = q * (breit + 26);
                if (q >= 1) { b.An = false; w.Schnitt = null; } else { b.An = true; cb.Rect = new Rect(-3, -3, 3 + Math.Min(breit + 3, v), hoch + 6); b.Schnitt = cb; cw.Rect = new Rect(-3, -3, Math.Max(0, 3 + Math.Min(breit + 3, v - 26)), hoch + 6); w.Schnitt = cw; }
                s.Lage(Math.Min(v, breit), 0); s.Deck = q > 0 && q < 1 ? 1 - S(q, .75, 1) : 0;
            }
            /// <summary>Ohne eigene Animation: ganz da, gleitet nur ruhig herein.</summary>
            public void Ruhig(double q) { if (q == zuletzt) return; zuletzt = q; b.An = false; w.Schnitt = null; h.Deck = q; h.Lage(8 * (1 - R.Aus(q)), 0); }
        }
        Schrift Schreib(Kn wo, string text, string stil, double x, double y, double hoch, double max = 0, string farbe = "t", string blau = "b") => new Schrift(Isl, wo, text, stil, x, y, hoch, max, farbe, blau);
        /// <summary>Fester Text; max > 0 kürzt mit „…“.</summary>
        Kn Text(Kn wo, double x, double y, string stil, string t, string farbe = "t", double max = 0) => Isl.El(I($"left:{x}px;top:{y}px;white-space:nowrap;color:{F(farbe)};") + (max > 0 ? I($"width:{max}px;text-overflow:ellipsis;") : "") + stil, wo, t ?? "");

        // Mitte der Schrift bei SVG-Texten (dominant-baseline: central)
        static double mitte = double.NaN;
        static double Mitte { get { if (double.IsNaN(mitte)) { var q = new FontFamily("Bahnschrift, Segoe UI"); mitte = q.Baseline - q.LineSpacing / 2; } return mitte; } }
        static void Mittig(Kn t, double y, double gr) { t.Gr = gr; t.Y = y + Mitte * gr; }
        /// <summary>SVG-Text auf Breite max kürzen.</summary>
        static void Kuerze(Kn t, string wort, double max)
        {
            t.Text = wort; if (t.Textbreite <= max) return; int n = wort.Length; while (n > 1) { n--; t.Text = wort.Substring(0, n).TrimEnd() + "…"; if (t.Textbreite <= max) return; }
        }

        // ==================== Runen-Feld: Rahmen, Ecken und Zeichen ====================
        sealed class Feldbild
        {
            readonly Botw s; public Kn H, Rand, Ecken, An, Zei, T, Bild; double v = -1; int fa = -1; public Feder V0; public double V1 = double.NaN, Da = -1;
            public Feldbild(Botw s) { this.s = s; }
            /// <summary>Rahmen und Zeichen zwischen Orange (ruhe) und Blau.</summary>
            public void Faerbe(double v, double stark, Color ruhe) { var c = Mische(ruhe, s.fb, v); Rand.StrichFarbe(c); Ecken.StrichFarbe(c); Zei?.SchriftFarbe(c); Rand.Deck = .45 * stark; Ecken.Deck = stark; An.Deck = v * .55; }
            /// <summary>Feld in einem Raster: v 0 = ruht, 1 = gewählt oder unter der Maus.</summary>
            public void Waehle(double w)
            {
                w = K(w); if (v == w && fa == s.fa) return; v = w; fa = s.fa; var c = Mische(s.ft2, s.fb, v); Rand.StrichFarbe(c); Ecken.StrichFarbe(c); An.Deck = v; Rand.Deck = M(.35, 1, v); Ecken.Deck = M(.55, 1, v);
                Zei?.SchriftFarbe(Mische(s.fz, s.Isl.Dunkel ? s.fb : Colors.White, v)); T?.SchriftFarbe(Mische(s.Isl.Dunkel ? s.ft2 : Mische(s.ft2, Colors.White, .4), s.ft, v));
            }
        }
        Feldbild Feld(Kn wo, double x, double y, double b, string name, double zg, string mitText = null, double h = 0, double fs = 10.5, ImageSource bild = null)
        {
            if (h <= 0) h = b; var q = new Feldbild(this); var e0 = q.H = Isl.El(I($"left:{x}px;top:{y}px;width:{b}px;height:{h}px"), wo);
            Kn Kasten(string fuell) => Isl.Svg("rect", e0, "x", .5, "y", .5, "width", b - 1, "height", h - 1, "rx", Je(4, 9), "fill", fuell);
            Kasten(F("feldT")); q.An = Kasten("url(#bw-feld)"); q.An.Deck = 0; q.Rand = Kasten("none"); q.Rand.Dick = 1;
            double e = Math.Min(7, h * .2), a = 3.5, B = b - 3.5, H = h - 3.5; q.Ecken = Isl.Svg("path", e0, "d", new Weg().M(a, a + e).V(a).H(a + e).M(B - e, a).H(B).V(a + e).M(B, H - e).V(H).H(B - e).M(a + e, H).H(a).V(H - e), "fill", "none", "stroke-width", 1.4); if (Pro) q.Ecken.An = false;
            double oben = mitText != null ? Math.Max(5, (h - zg - fs - 7) / 2) : (h - zg) / 2;
            if (bild != null) { q.Bild = Isl.El(I($"left:{(b - zg) / 2}px;top:{oben}px;width:{zg}px;height:{zg}px;border-radius:4px"), e0); q.Bild.Bild = bild; } else q.Zei = Rune(e0, name, zg, (b - zg) / 2, oben);
            if (mitText != null) q.T = Isl.El(I($"left:3px;top:{oben + zg + 3}px;width:{b - 6}px;text-align:center;font-size:{fs}px;line-height:{fs + 3}px;font-stretch:87.5%;white-space:nowrap;text-overflow:ellipsis"), e0, mitText);
            if (mitText != null && q.T.Textbreite is var tb && tb > b - 10) q.T.Gr = Math.Max(9, fs * (b - 10) / tb);   // lange Namen etwas kleiner, sonst stoßen sie an die Ecken
            return q;
        }
        /// <summary>Kreisbogen als Weg: anteil 0..1, Start oben.</summary>
        static Geometry Bogen(double x, double y, double r, double anteil, double von = 0)
        {
            if (r <= 0 || anteil <= 0) return Geometry.Empty; if (anteil > .9995) return new EllipseGeometry(new Point(x, y), r, r);
            double a = (von - .25) * 2 * P, b = a + anteil * 2 * P; return new Weg().M(x + Math.Cos(a) * r, y + Math.Sin(a) * r).A(r, anteil > .5, true, x + Math.Cos(b) * r, y + Math.Sin(b) * r).Geo();
        }

        // ==================== Leitinstrument: die runde Karte (Fläche 120 × 120, Mitte 60) ====================
        sealed class Punkt { public int Min; public Feder Auf; }
        List<Punkt> punkte = new List<Punkt>(); int naechster = -1, jetzt;
        /// <summary>Uhrzeit = Richtung wie auf dem Zifferblatt.</summary>
        static double Richtung(double min) => min / 60 % 12 * 30;
        static Point AufKarte(double min, double r) { double a = Richtung(min) * P / 180; return new Point(60 + Math.Sin(a) * r, 60 - Math.Cos(a) * r); }
        /// <summary>Geschlossene Höhenlinie um (x, y): eckig = gerade Stücke, sonst weich.</summary>
        static string Hoehenlinie(double x, double y, double r, int saat, bool eckig = false, double stauch = .8)
        {
            var z = R.Zufall(saat); int n = eckig ? 9 : 11; var q = new Point[n]; for (int i = 0; i < n; i++) { double a = (double)i / n * 2 * P, g = r * (.82 + z() * .36); q[i] = new Point(x + Math.Cos(a) * g, y + Math.Sin(a) * g * stauch); }
            string T(Point p) => Z(p.X) + "," + Z(p.Y); string Mi(Point a, Point b) => Z((a.X + b.X) / 2) + "," + Z((a.Y + b.Y) / 2);
            return eckig ? "M" + string.Join(" L", q.Select(T)) + " Z" : "M" + Mi(q[n - 1], q[0]) + " " + string.Join(" ", q.Select((v, i) => "Q" + T(v) + " " + Mi(v, q[(i + 1) % n]))) + " Z";
        }
        static string Satz(double x, double y, double[] radien, int saat, bool eckig = false, double stauch = .8) => string.Join(" ", radien.Select((r, i) => Hoehenlinie(x + i * 1.2, y - i * .8, r, saat + i, eckig, stauch)));
        static double[] A(params double[] a) => a;
        /// <summary>Gelände der Karte je Welt: Flächen (Wasser, Land, Glut), Höhenlinien und Spuren (Fluss, Lava, Pfad).</summary>
        static string Gelaende(string key)
        {
            string wasser = "", land = "", glut = "", linien = "", spur = "", glutspur = "";
            switch (key)
            {
                case "gerudo": land = Hoehenlinie(84, 34, 20, 3, true); for (int i = 0; i < 9; i++) { double y = 14 + i * 12.5; linien += I($"M-4,{y} Q14,{y - 9 - i % 3 * 2} 32,{y + 1} T66,{y + 2} T100,{y - 1} T134,{y + 2} "); } linien += Satz(84, 34, A(20, 14, 8), 3, true); spur = "M8,112 L30,92 L46,96 L66,74"; break;
                case "hebra": land = Hoehenlinie(40, 36, 13, 8, true) + " " + Hoehenlinie(84, 74, 11, 21, true); linien = Satz(40, 36, A(34, 26, 19, 12, 6), 8, true, .9) + " " + Satz(84, 74, A(28, 20, 12, 6), 21, true, .9); break;
                case "eldin": glut = Hoehenlinie(56, 46, 9, 5, true); linien = Satz(56, 46, A(48, 38, 29, 21, 14), 5, true, .9); glutspur = "M56,52 L62,66 L56,78 L66,92 L62,122 M48,50 L36,60 L30,76 L12,86"; break;
                case "zora": wasser = Hoehenlinie(62, 64, 36, 14) + " M86,38 C98,26 96,12 108,-4 L120,-4 L120,20 C110,28 104,40 92,46 Z"; linien = Satz(62, 64, A(44, 52, 60), 14) + " " + Satz(62, 64, A(28, 19), 15) + " M4,20 Q24,28 36,8 M-4,34 Q26,42 48,4"; break;
                case "faron": wasser = "M-4,38 C18,30 26,52 46,48 S70,28 82,42 S96,74 124,66 L124,75 C94,84 82,60 76,50 S58,48 48,58 S18,46 -4,50 Z"; foreach (var (x, y, r, s) in new[] { (24, 20, 13, 2), (54, 22, 11, 4), (92, 24, 15, 6), (28, 84, 17, 8), (66, 82, 13, 10), (100, 100, 14, 12) }) linien += Satz(x, y, A(r, r * .55), s) + " "; break;
                case "korok": land = Hoehenlinie(62, 56, 13, 31); linien = Satz(62, 56, A(20, 29, 39, 50, 62), 31, false, .95) + " M62,56 m-5,0 a5,5 0 1 0 10,0 a5,5 0 1 0 -10,0"; spur = "M18,112 Q30,92 22,78 T44,60"; break;
                default: wasser = "M2,74 C18,64 30,80 44,88 S66,100 74,120 L0,120 Z"; linien = "M10,26 C24,10 52,4 72,12 S108,34 104,52 S86,76 66,70 S42,74 30,60 S2,40 10,26 Z M22,30 C34,18 54,13 70,20 S96,38 92,50 S78,64 64,59 S44,62 36,52 S16,38 22,30 Z M34,33 C42,26 56,22 67,28 S83,40 80,46 S70,52 60,48 S48,50 43,44 S29,38 34,33 Z M78,120 C74,104 84,92 98,88 S122,80 124,70 M92,122 C90,110 98,102 110,99 S124,94 126,88 M47,34 C52,31 59,31 64,34 S69,40 64,41 S44,38 47,34 Z"; break;
            }
            string W(string d, string stil) => d == "" ? "" : "<path d=\"" + d.Trim() + "\" style=\"" + stil + "\"/>";
            return W(wasser, "fill:" + F("b") + ";fill-opacity:.2") + W(land, "fill:" + F("fernL") + ";fill-opacity:.4") + W(glut, "fill:" + F("o") + ";fill-opacity:.55") + W(linien, "fill:none;stroke:" + F("zeichen")) + W(glutspur, "fill:none;stroke:" + F("o") + ";stroke-width:1.6;stroke-opacity:.8") + W(spur, "fill:none;stroke:" + F("b") + ";stroke-width:1.4;stroke-dasharray:.1 4;stroke-linecap:round;stroke-opacity:.8");
        }

        // ---------- Gesichter: sie zeichnen in g und geben zurück, was je Bild passiert (Zeit, klein 0..1, Durchmesser) ----------
        sealed class Gesicht
        {
            public string Key, Art = "text", Text, Unter = "", Z = "kreis", Kurz, Sig = ""; public bool HatKurz, Gruen, Striche, Termine, Dick, Tiefer; public double? Wert; public ImageSource Bild;
            public Kn G, Innen, TextE, UnterE, ZE; public Action<double, double, double> Male; public double Da, Gd = double.NaN; public Lauf Lauf; public string Wort;
        }
        Gesicht gesicht; double ks = 1;       // ks: Bildpunkte je Kartenmaß
        double Px(double v) => v / ks;
        /// <summary>Kranz aus Strichen von..bis (Grad, 0 = oben), der bis zum Wert blau leuchtet.</summary>
        Action<double> Kranz(Kn g, int n, double von, double bis, double r0, Func<double, double> r1, double dick)
        {
            var e = new Kn[n]; for (int i = 0; i < n; i++) { double a = (M(von, bis, bis - von >= 360 ? (double)i / n : (double)i / (n - 1)) - 90) * P / 180, r = r1((double)i / (n - 1)); e[i] = Isl.Svg("path", g, "d", new Weg().M(60 + Math.Cos(a) * r0, 60 + Math.Sin(a) * r0).L(60 + Math.Cos(a) * r, 60 + Math.Sin(a) * r), "fill", "none", "stroke-width", dick); }
            int alt = -1, f = -1; return v => { int m = (int)Math.Floor(v * n + .5); if (m == alt && f == fa) return; alt = m; f = fa; for (int i = 0; i < n; i++) { bool an = i < m; e[i].StrichFarbe(an ? fb : fo); e[i].Deck = an ? 1 : .32; } };
        }
        /// <summary>Welle wie in der Geräusch-Anzeige.</summary>
        static Geometry Welle(double x0, double x1, double y, double a, double t, double dichte = .3)
        {
            var w = new Weg(); int n = Math.Max(26, (int)Math.Round((x1 - x0) / 4)); for (int i = 0; i <= n; i++) { double u = (double)i / n, x = M(x0, x1, u), h = y + a * Math.Sin(P * u) * (Math.Sin((x - x0) * dichte - t * 3.2) * .7 + Math.Sin((x - x0) * dichte * 1.7 + t * 2.1) * .3); if (i == 0) w.M(x, h); else w.L(x, h); }
            return w.Geo();
        }
        Kn Pfeil(Kn g) => Isl.Svg("path", g, "d", "M0,-7.6 L5.6,6.2 L0,3 L-5.6,6.2 Z", "fill", F("pfeil"), "stroke", F("tief"), "paint-order", "stroke", "stroke-width", 2.4);
        const double VON = -128, BIS = 128;
        Color Skala(double x) => x < .5 ? Mische(fb, Warm, x * 2) : Mische(Warm, fo, x * 2 - 1);

        Action<double, double, double> BaueGesicht(Gesicht n)
        {
            var g = n.Innen;
            switch (n.Art)
            {
                case "tag" when Pro: return TagesGesicht(g);
                case "tag":     // Der Tag: Uhrzeit = Richtung, weiter draußen = später
                {
                    var weg = Isl.Svg("path", g, "d", "M38,104 L30,88 L44,78 L41,66 L60,60", "fill", "none", "stroke-linecap", "round", "opacity", .85, "stroke", F("b"));
                    var pk = punkte.ToArray(); var ort = pk.Select((q, i) => AufKarte(q.Min, i == 0 ? 27 : i == 1 ? 36 : i == 2 ? 41 : 42)).ToArray(); var lw = new Weg().M(60, 60); foreach (var o in ort) lw.L(o.X, o.Y);
                    var linie = Isl.Svg("path", g, "d", lw, "fill", "none", "opacity", .6, "stroke", F("o")); var pg = pk.Select(_ => Isl.G(g).Innen("<circle r=\"7.4\" opacity=\".22\"/><circle r=\"4.6\" fill=\"none\"/><circle r=\"2.7\"/>")).ToArray(); var pfeil = Pfeil(g); double alt = double.NaN; int erst = naechster, min = jetzt; bool plus = rand?.An == true; double zeigt = plus ? Rim.Angle(min, Isl.Wahl.Rand.Hours) : Richtung(min); if (plus) { weg.An = linie.An = false; foreach (var q in pg) q.An = false; }
                    return (t, klein, d) =>
                    {
                        if (alt != d) { alt = d; weg.Dick = Px(M(1.9, 1.3, klein)); weg.Muster(.01, Px(M(4.6, 2.9, klein))); linie.Dick = Px(1); pfeil.Lage(60, 60, zeigt, Px(M(.82, .62, klein))); }
                        if (plus) return;
                        for (int i = 0; i < pk.Length; i++)
                        {
                            double auf = pk[i].Auf.V, atem = i == erst ? .5 + .5 * Math.Sin(t * 2.2) : 0; var q = pg[i]; q.Lage(ort[i].X, ort[i].Y, 0, Px(M(1.02, .56, klein)) * (1 + .5 * auf)); var c = Mische(fo, fb, Math.Max(pk[i].Min <= min ? 1 : 0, K(auf)));
                            q.FuellFarbe(c); q.Kind(1).StrichFarbe(c); q.Kind(0).Deck = .2 + .22 * atem; q.Kind(1).Deck = i == erst ? .55 + .35 * atem : .5;
                        }
                    };
                }
                case "welt":    // Landkarte der gewählten Welt: dazu Türme, Schreine und der eigene Standort
                {
                    double[] ox = { 30, 88, 92, 36 }, oy = { 40, 30, 82, 90 }; var e = new Kn[4]; for (int i = 0; i < 4; i++) { e[i] = Isl.G(g); e[i].Attr("fill", F(i < 2 ? "b" : "o")); e[i].Innen((i % 2 == 1 ? "<path d=\"M-5,4 L-3,-2 Q0,-6.5 3,-2 L5,4 Z\"/>" : "<path d=\"M-3.4,5 L-1.8,-4 H1.8 L3.4,5 Z M-4.4,-4 H4.4 L3,-7 H-3 Z\"/>") + "<circle r=\"1.6\" cy=\"" + (i % 2 == 1 ? 1 : -9) + "\"/>"); }
                    var pfeil = Pfeil(g); return (t, klein, d) => { pfeil.Lage(62, 60, 28 + 6 * Math.Sin(t * .6), Px(M(.86, .62, klein))); double s = Px(M(1, .56, klein)); for (int i = 0; i < 4; i++) e[i].Lage(ox[i], oy[i], 0, s); };
                }
                case "ausdauer":        // Der Ring der Karte wird dick: Timer füllt ihn, Fokus leert ihn, beide mit Strichen
                    if (!n.Striche) return null; { var k = Kranz(g, 12, 0, 360, 41, _ => 44, 1.2); return (t, klein, d) => { k(1); g.Deck = .55 * (1 - klein); }; }
                case "laut": { var k = Kranz(g, 31, -135, 135, 44, _ => 51, 2.5); var w = Isl.Svg("path", g, "fill", "none", "stroke-linejoin", "round", "stroke", F("b")); return (t, klein, d) => { k(wert.V); w.Dick = Px(M(1.8, 1.4, klein)); w.D = Welle(38, 82, 99, 3.6, t); }; }
                case "strahlen": { var k = Kranz(g, 28, 0, 360, 43, u => 48 + 4 * ((int)Math.Round(u * 27) % 2), 2); return (t, klein, d) => k(wert.V); }
                case "bloecke": { var k = Kranz(g, 30, 0, 360, 44, _ => 52, 7.4); var w = Isl.Svg("path", g, "d", "M34,34 L42,34 L46,27 L52,41 L58,30 L63,34 L86,34", "fill", "none", "stroke-width", 1.7, "stroke-linejoin", "round", "stroke", F("b")); return (t, klein, d) => { k(wert.V + .012 * Math.Sin(t * 1.3)); w.Deck = 1 - klein; }; }
                case "musik":
                {
                    var w2 = Isl.Svg("path", g, "fill", "none", "opacity", .4, "stroke", F("b")); var w = Isl.Svg("path", g, "fill", "none", "stroke-linejoin", "round", "stroke", F("b"));
                    return (t, klein, d) => { double y = M(36, 60, K(klein * 1.6 - .2)), h = M(7, 17, klein) * (D.Musik?.Spielt == true ? 1 : .22), a = M(36, 24, klein), di = M(.42, .22, klein); if (D.Musik?.Spielt != true) t = 1; w.Dick = Px(M(1.9, 1.8, klein)); w2.Dick = Px(1.2); w.D = Welle(a, 120 - a, y, h, t, di); w2.D = Welle(a, 120 - a, y, h * .8, t + 1.4, di); };
                }
                case "uhr":     // Uhr mit Terminen am Rand
                {
                    var k = Kranz(g, 12, 0, 360, 47.5, _ => 51.5, 1.6); Kn erst = null; if (n.Termine) for (int i = 0; i < punkte.Count; i++) { var o = AufKarte(punkte[i].Min, 49.5); var e = Isl.G(g); e.Attr("fill", F("o")); e.Innen("<circle r=\"6\" opacity=\".3\"/><circle r=\"3.4\"/>").Lage(o.X, o.Y); if (i == naechster) erst = e.Erstes; }
                    Point a = AufKarte(jetzt, 44), b = AufKarte(jetzt, 52); Isl.Svg("path", g, "d", new Weg().M(a.X, a.Y).L(b.X, b.Y), "stroke-width", 3.4, "stroke-linecap", "round", "stroke", F("pfeil")); return (t, klein, d) => { k(1); if (erst != null) erst.Deck = .25 + .25 * Math.Sin(t * 2.4); };
                }
                case "sensor":  // ruhige Ringe, Punkte schlagen an, wenn die Welle sie erreicht
                {
                    var r = R.Zufall(9); int zahl = Anzahl(n.Text); foreach (var v in new[] { 20, 34, 47 }) Isl.Svg("circle", g, "cx", 60, "cy", 60, "r", v, "fill", "none", "stroke-width", .9, "opacity", .28, "stroke", F("b")); var pk = new (Kn E, double D)[zahl];
                    for (int i = 0; i < zahl; i++) { double a = ((double)i / zahl + r() * .1) * 2 * P - .9, d = 38 + r() * 8; var e = Isl.G(g); e.Attr("fill", F("o")); e.Innen("<circle r=\"6.5\" opacity=\".2\"/><circle r=\"3\"/>").Lage(60 + Math.Cos(a) * d, 60 + Math.Sin(a) * d); pk[i] = (e.Erstes, d); }
                    var w = Isl.Svg("circle", g, "cx", 60, "cy", 60, "fill", "none", "stroke-width", 2, "stroke", F("b")); return (t, klein, d) => { double u = t * .42 % 1; w.Rund = u * 54; w.Deck = (1 - u) * .8; foreach (var (e, ab) in pk) { double nah = K(1 - Math.Abs(u * 54 - ab - 3) / 9); e.Deck = .18 + .6 * nah; e.Rund = 6 + 3 * nah; } };
                }
                case "wetter":
                {
                    const int zahl = 15; var seg = new Kn[zahl]; for (int i = 0; i < zahl; i++) { double a = (M(VON, BIS, (i + .08) / zahl) - 90) * P / 180, e = (M(VON, BIS, (i + .92) / zahl) - 90) * P / 180; seg[i] = Isl.Svg("path", g, "d", new Weg().M(60 + Math.Cos(a) * 50, 60 + Math.Sin(a) * 50).A(50, false, true, 60 + Math.Cos(e) * 50, 60 + Math.Sin(e) * 50), "fill", "none", "stroke-width", 5); }
                    var z = WetterZeichen(g, D.Wetter.Code, D.Wetter.Tag); int f = -1; double hier = (D.Wetter.Grad + 15) / 55.0 * zahl;
                    return (t, klein, d) => { if (f != fa) { f = fa; for (int i = 0; i < zahl; i++) { seg[i].StrichFarbe(Skala((i + .5) / zahl)); seg[i].Deck = M(1, .3, K(Math.Abs(i + .5 - hier) / 2.6)); } } double gr = M(29, 42, klein); z.Lage(60 - gr / 2, M(33.5, 37, klein) - gr / 2, 0, gr / 24); if (Pro) z.Deck = 1 - S(klein, .5, .9); };
                }
                case "bild": Isl.Svg("circle", g, "cx", 60, "cy", 60, "r", 56).Bild = n.Bild; return null;      // Cover oder Logo
                case "zeichen": { var z = Rune(g, n.Z, 24, 36, 36, "zeichen", 1.9); double alt = double.NaN; return (t, klein, d) => { if (alt != d) { alt = d; double gr = Px(M(44, 25, klein)); z.Lage(60 - gr / 2, 60 - gr / 2, 0, gr / 24); } }; }
                default: return null;
            }
        }
        static int Anzahl(string s) { int i = 0, n = 0; s ??= ""; while (i < s.Length && char.IsDigit(s[i]) && n < 100) n = n * 10 + s[i++] - '0'; return n == 0 ? 1 : Math.Min(6, n); }

        /// <summary>Welches Gesicht gehört zu einem Zustand? Auf Seiten gewinnt deren wichtigste Zahl, sonst die Wahl des Nutzers.</summary>
        Gesicht GesichtVon(string z, Seite seite)
        {
            string tagSig = jetzt + "|" + Isl.Wahl.Rand.On + Isl.Wahl.Rand.Hours + "|" + string.Join(",", punkte.Select(q => q.Min)); Gesicht Tag() => new Gesicht { Key = "tag", Art = "tag", Sig = tagSig };
            Gesicht Zahl(string key, string art, double? w, string text, string unter, string zeichen) => new Gesicht { Key = key, Art = art, Wert = w, Text = text ?? "", Unter = unter ?? "", Z = zeichen ?? "kreis", Dick = art == "ausdauer" || art == "musik" };
            if (Insel.Art(z) == "seite")
            {
                if (seite == null) return Tag(); var h = seite.Haupt ?? new Haupt(); string k = seite.Key, art = k switch { "player" => "musik", "sound" => "laut", "brightness" => "strahlen", "system" => "bloecke", "calendar" => "uhr", "worldclock" => "uhr", "messages" => "sensor", "hints" => "sensor", "discord" => "sensor", "call" => "sensor", _ => h.Wert == null ? "text" : "ausdauer" };
                var q = Zahl(k, art, h.Wert, h.Text, h.Unter, h.Z); q.Gruen = k == "battery" || k == "bluetooth"; q.Striche = k == "timer" || k == "focus"; q.Termine = k == "calendar"; q.Sig = art == "uhr" ? tagSig : art == "sensor" ? Anzahl(h.Text).ToString() : ""; return q;
            }
            if (z is "laden" or "mehr" && !(z == "laden" && D.Laden.Akku)) { var l = D.Laden; return new Gesicht { Key = "laden", Art = l.Bild != null ? "bild" : "zeichen", Z = l.Z, Bild = l.Bild, Wert = l.Wert, Dick = l.Wert != null, Sig = l.Z + (l.Bild?.GetHashCode() ?? 0) }; }
            if (z is "musik" or "musikm" && D.Musik?.Bild != null) return new Gesicht { Key = "cover", Art = "bild", Bild = D.Musik.Bild, Sig = D.Musik.Bild.GetHashCode().ToString() };
            if (z == "ruhe" || z == "maus" || z == "start") switch (z == "ruhe" && HatTag && HatWetter && Isl.Wahl.Karte == "tag" ? "wetter" : Isl.Wahl.Karte)
                {
                    case "akku": if (!D.HatAkku) break; { var q = Zahl("battery", "ausdauer", D.Akku / 100.0, D.Akku + " %", D.Laedt ? "lädt" : "Akku", "akku"); q.Gruen = q.HatKurz = true; q.Kurz = D.Akku.ToString(); return q; }
                    case "musik": { var m = D.Musik; var q = Zahl("player", "musik", m?.Pos ?? 0, m == null ? "" : m.Zeit == "" ? "–" : m.Zeit, m?.Titel ?? "keine Musik", "musik"); q.HatKurz = true; q.Kurz = ""; return q; }
                    case "timer": { var w = D.Timer; var q = Zahl("timer", "ausdauer", w == null ? 0 : w.Wert, w?.Text ?? "–", w == null ? "kein Timer" : w.Unter == "" ? "Timer" : w.Unter, w?.Z ?? "uhr"); q.Striche = true; return q; }
                    case "system": { var w = D.System; if (w == null) break; var q = Zahl("system", "bloecke", w.Wert, w.Text, w.Unter == "" ? "Prozessor" : w.Unter, w.Z ?? "chip"); q.HatKurz = true; q.Kurz = w.Text.Replace(" ", ""); return q; }
                    case "wetter": if (!HatWetter) break; { var w = D.Wetter; var q = Zahl("wetter", "wetter", null, w.Grad + "°", w.Min + "° bis " + w.Max + "°", ""); q.HatKurz = q.Tiefer = true; q.Kurz = w.Grad + "°"; q.Sig = w.Code + "|" + w.Tag + "|" + w.Grad; return q; }
                    case "welt": return new Gesicht { Key = "welt-" + Welt, Art = "welt" };
                }
            return Tag();
        }
        Feder fort, wert, dicke, gruen, landA, ringTag;
        /// <summary>Gesicht des Zustands zeigen. Ist es schon da, werden nur Zahlen und Punkte nachgezogen.</summary>
        void ZeigeGesicht(string z, Seite seite, bool sofort)
        {
            var n = GesichtVon(z, seite); var alt = gesicht; void Setze(Feder f, double v) { if (sofort) f.Setze(v); else f.Ziel(v); }
            Setze(ringTag, n.Gruen && Insel.Art(z) != "seite" ? 1 : 0); double w = n.Wert ?? 1; Setze(wert, w); Setze(fort, z is "musik" or "musikm" ? D.Musik?.Pos ?? 0 : n.Dick ? w : 1); Setze(dicke, n.Dick ? 1 : 0); Setze(gruen, n.Gruen ? 1 : 0); Setze(landA, n.Art == "tag" ? 1 : n.Art == "welt" ? 2.6 : .5);
            if (alt != null && alt.Key == n.Key && alt.Art == n.Art)
            {
                alt.Wert = n.Wert; alt.Kurz = n.Kurz; alt.Text = n.Text; alt.Dick = n.Dick; alt.Bild = n.Bild;
                if (alt.UnterE != null && alt.Unter != n.Unter) { alt.Unter = n.Unter; alt.Gd = double.NaN; }
                if (alt.Z != n.Z) { alt.Z = n.Z; if (alt.ZE != null) { alt.ZE.Innen(RuneInnen(n.Z)); alt.Gd = double.NaN; } }
                if (alt.Sig != n.Sig) { alt.Sig = n.Sig; alt.Innen.Leeren(); alt.Male = BaueGesicht(alt); }
                return;
            }
            n.G = Isl.G(kGesichter); n.Innen = Isl.G(n.G); n.Male = BaueGesicht(n); gesicht = n;
            if (n.Text != null)
            {
                n.TextE = Isl.Svg("text", n.G, "x", 60, "text-anchor", "middle", "fill", F("t"), "font-stretch", "87.5%"); n.UnterE = Isl.Svg("text", n.G, "x", 60, "text-anchor", "middle", "fill", F("t2"), "font-stretch", "87.5%");
                if (n.Art != "musik" && n.Art != "bloecke" && n.Art != "wetter") n.ZE = Rune(n.G, n.Z, 24, 48, 23, "zeichen", 1.9);
            }
            // Umschalten: das alte Gesicht zieht sich in die Mitte zurück, das neue wächst aus ihr
            static void Zeige(Gesicht x, double v, double gr) { x.Da = v; x.G.Deck = v; if (v >= 1) x.G.Lage(0, 0); else x.G.Lage(60 - 60 * gr, 60 - 60 * gr, 0, gr); }
            if (sofort || alt == null) { alt?.G.Fort(); Zeige(n, 1, 1); return; }
            alt.Lauf?.Stopp(); double a0 = alt.Da; Isl.Lauf(.14, x => Zeige(alt, a0 * (1 - x), M(1, .8, x)), null, 0, () => alt.G.Fort()); Zeige(n, 0, .72); n.Lauf = Isl.Lauf(.3, x => Zeige(n, R.Aus(x), M(.72, 1, R.Aus(x))), null, .1);
        }
        /// <summary>Die Zahl im Instrument sofort ändern, z. B. wenn eine Aufgabe abgehakt oder ein Regler gezogen wird.</summary>
        void SetzeHaupt(double? w, string txt) { var q = gesicht; if (w != null) { wert.Ziel(w.Value); if (q.Dick) fort.Ziel(w.Value); } if (txt != null && q.TextE != null) q.Text = txt; }

        Kn kG, kLand, kGesichter, kAussen, kFlaeche, kNord, kSpur, kRing, kSpitze; readonly Kn[] kWellen = new Kn[3]; EllipseGeometry kClip; Color kFarbe; bool kNeu; double kD = double.NaN, kR = 56, kRing0 = -1, kRing1, kRing2, kRing3, kFade = 1; Lauf gelaendeLauf;
        void BaueKarte(Kn wo)
        {
            var g = kG = Isl.G(wo); g.Geh = "start"; g.Griff = new Rect(0, 0, 120, 120); g.Schnitt = new EllipseGeometry(new Point(60, 60), 60, 60);
            Isl.Svg("circle", g, "cx", 60, "cy", 60, "r", 60, "fill", "url(#bw-stein)"); kAussen = Isl.Svg("circle", g, "cx", 60, "cy", 60, "r", 59.4, "fill", "none", "stroke", F("kante")); kFlaeche = Isl.Svg("circle", g, "cx", 60, "cy", 60, "r", 56, "fill", "url(#bw-kf)");
            var inn = Isl.G(g); inn.Schnitt = kClip = new EllipseGeometry(new Point(60, 60), 56, 56); kLand = Isl.G(inn); kLand.Innen(Gelaende(Welt)); kGesichter = Isl.G(inn); for (int i = 0; i < 3; i++) { kWellen[i] = Isl.Svg("circle", inn, "cx", 60, "cy", 60, "r", 0, "fill", "none", "opacity", 0); }
            kNord = Isl.Svg("path", g, "d", "M60,1.4 L63.4,7.6 L56.6,7.6 Z", "fill", F("t2")); kSpur = Isl.Svg("circle", g, "cx", 60, "cy", 60, "r", 55, "fill", "none"); kRing = Isl.Svg("path", g, "fill", "none"); kSpitze = Isl.Svg("circle", g, "r", 3, "fill", F("t"), "opacity", 0);
            Dazu((w, h) => new Point(w / 2 + tKarte.X.V, tKarte.Y.V), c => { kFarbe = c; kNeu = true; });
        }
        sealed class Sensor { public double Ab, Takt, A; public double? Bis; public Color Farbe; }
        Sensor sensor;
        void MaleKarte(double w)
        {
            double d = tKarte.D.V, s = ks = d / 120, t = Isl.T; kG.Lage(w / 2 + tKarte.X.V - d / 2, tKarte.Y.V - d / 2, 0, s); double klein = 1 - K((d - 52) / 60); bool frisch = neu || kD != d;
            if (frisch)
            {
                double rand = M(5.6, 3.6, klein) / s; kR = 60 - rand; kFlaeche.Rund = kR; kClip.RadiusX = kClip.RadiusY = kR; kAussen.Dick = Px(1); kAussen.Rund = 60 - .5 / s; kLand.Dick = Px(.8);
                double q = M(1, .9, klein); kNord.Lage(60 - 60 * q, rand * .5 - 4.4 * q, 0, q); kNord.Deck = Pro ? 0 : 1 - klein;
            }
            kLand.Deck = Math.Min(1, M(.26, .13, klein) * landA.V) * kFade * Je(1, .45);
            // Der Ring: dünn = nur Fassung, dick = Ausdauer-Ring mit Wert
            double di = dicke.V, we = K(fort.V), gr = gruen.V;
            if (frisch || kNeu || kRing0 != d || kRing1 != di || kRing2 != we || kRing3 != gr)
            {
                kRing0 = d; kRing1 = di; kRing2 = we; kRing3 = gr; kNeu = false; double b = Math.Max(.1, M(M(Je(2.2, 1.1), Je(1.7, .9), klein), M(Je(7.4, 3.6), Je(4.3, 2.2), klein), di)) / s, ri = kR - b / 2 + .9 / s; kSpur.Rund = ri; kSpur.Dick = kRing.Dick = b; kRing.D = Bogen(60, 60, ri, we);
                kRing.StrichFarbe(gr > .01 ? Mische(kFarbe, fakku, gr) : kFarbe); kSpur.StrichFarbe(gr > .5 ? fakku : fo); kSpur.Deck = M(.4, .22, di); bool sp = di > .3 && we < .999; kSpitze.Deck = sp ? 1 : 0; if (sp) { double a = (we * 360 - 90) * P / 180; kSpitze.Cx = 60 + Math.Cos(a) * ri; kSpitze.Cy = 60 + Math.Sin(a) * ri; kSpitze.Rund = b * .42; }
            }
            MaleGesicht(gesicht, t, klein, d); kD = d; rand.Male(gesicht?.Art == "tag");
            // Hinweis und Warten: Wellen in der Karte
            for (int i = 0; i < 3; i++)
            {
                double a = 0; var p0 = sensor; if (p0 != null && t >= p0.Ab) { double x = (t - p0.Ab) / p0.Takt - i * .3; if (x > 0 && (p0.Bis == null || Math.Floor(x) * p0.Takt < p0.Bis)) { double q = x % 1; a = (1 - q) * p0.A; kWellen[i].Rund = q * kR; kWellen[i].StrichFarbe(p0.Farbe); kWellen[i].Dick = Px(M(2.4, 1, q)); } } kWellen[i].Deck = a;
            }
        }
        void MaleGesicht(Gesicht q, double t, double klein, double d)
        {
            if (q == null) return; q.Male?.Invoke(t, klein, d); if (q.TextE == null) return; string wort = klein > .5 && q.HatKurz ? q.Kurz ?? "" : q.Text; if (q.Wort != wort) { q.Wort = wort; q.Gd = double.NaN; }
            if (Nah(q.Gd, d, .3)) return; q.Gd = d; double s = d / 120; int n = wort.Length; double a = n <= 3 ? 33 : n == 4 ? 30 : n == 5 ? 26 : 21, b = n <= 2 ? 17 : n == 3 ? 15 : n == 4 ? 14 : 12.5, gross = K((.5 - klein) * 2.4), gr = Px(M(a * d / 124, b, klein)), y = M(q.Tiefer ? 65 : 63, q.Tiefer && !Pro ? 85 : 61.5, klein);
            q.TextE.Text = wort; q.TextE.Gr = gr; double br = q.TextE.Textbreite, max = 2 * kR - (klein > .5 ? 22 : 24); if (br > max && n > 0) gr = Math.Max(Px(8.5), gr * max / br); Mittig(q.TextE, y, gr); if (br > max) Kuerze(q.TextE, wort, max);
            q.UnterE.Deck = gross; if (gross > 0) { Mittig(q.UnterE, M(84, 90, klein), Px(11.5)); Kuerze(q.UnterE, q.Unter ?? "", 82); } if (q.ZE != null) { double gz = 17 / s; q.ZE.Lage(60 - gz / 2, 35 - gz / 2, 0, gz / 24); q.ZE.Deck = gross; }
        }

        // ==================== Ausdauer-Ring (Akku). Steht der Akku schon in der Karte, zeigt er die Minuten bis zum nächsten Termin ====================
        Kn rG, rTief, rSpur, rVoll, rBlink, rHalo, rText, rBolzen; double rD = double.NaN, rW; string rWort; Feder akku, lade; double ladeBlitz; Lauf ladeLauf;
        void BaueRing(Kn wo)
        {
            var g = rG = Isl.G(wo); rTief = Isl.Svg("circle", g, "cx", 50, "cy", 50, "r", 50, "fill", F("tief")); rSpur = Isl.Svg("circle", g, "cx", 50, "cy", 50, "fill", "none", "opacity", .2); rVoll = Isl.Svg("path", g, "fill", "none"); rBlink = Isl.Svg("path", g, "fill", "none", "stroke", "#fff", "opacity", 0);
            rHalo = Isl.Svg("circle", g, "cx", 50, "cy", 50, "fill", "none", "stroke", F("akku"), "opacity", 0); rText = Isl.Svg("text", g, "x", 50, "text-anchor", "middle", "fill", F("t"), "font-stretch", "87.5%"); rBolzen = Isl.Svg("path", g, "d", "M14.6,1.8 L5,13.2 L10.6,13.2 L8.6,22.2 L19,9.8 L13,9.8 Z", "fill", F("t"), "opacity", 0); rBolzen.Lage(50 - 12 * 1.72, 50 - 12 * 1.72, 0, 1.72);
        }
        void MaleRing(double w)
        {
            double a = tRing.A.V, d = tRing.D.V, s = d / 100; rG.An = a >= .01; if (a < .01) return; rG.Lage(w / 2 + tRing.X.V - d / 2, tRing.Y.V - d / 2, 0, s); rG.Deck = K(a);
            bool ter = naechster >= 0; int bis = ter ? punkte[naechster].Min - jetzt : 0; double tag = ter ? K(ringTag.V) : 0, dick = (1.5 + d * .092) * Je(1, .6) / s, ra = 50 - dick / 2 - .6 / s, voll = M(akku.V, K(bis / 60.0), tag), b = ladeBlitz; var c = b > 0 ? Mische(Colors.White, fakku, R.Aus(b)) : Mische(fakku, fo, tag);
            string wort = tag > .5 ? bis.ToString() : D.Akku.ToString();
            if (neu || !Nah(rD, d, .25) || rW != voll || rWort != wort) { rD = d; rW = voll; rSpur.Rund = ra; rSpur.Dick = rVoll.Dick = rBlink.Dick = dick; rVoll.D = Bogen(50, 50, ra, voll); if (rWort != wort) rText.Text = rWort = wort; double gr = Math.Max(11, 4.4 + d * .235) / s; if (wort.Length > 2) gr *= .82; Mittig(rText, 51.5, gr); }
            rVoll.StrichFarbe(c); rSpur.StrichFarbe(c); double l = lade.V; rText.Deck = 1 - l; rBolzen.Deck = l;
            // beim Laden läuft ein heller Abschnitt durch die Füllung
            if (l > .01 && b <= 0) { double x = Isl.T * .55 % 1; rBlink.D = Bogen(50, 50, ra, .09, Math.Max(0, voll - .09) * x); rBlink.Deck = l * .75 * Math.Sin(P * x); } else rBlink.Deck = 0;
            rHalo.Deck = b > 0 ? 1 - b : 0; if (b > 0) { rHalo.Rund = 50 + 26 * b; rHalo.Dick = M(9, 1.5, b); }
        }

        // ==================== Temperatur: runde Skala von Blau nach Orange, Zeiger auf dem Wert ====================
        Kn tG, tBogen, tStriche, tZeiger, tText, tUnten; readonly Kn[] tBoegen = new Kn[15]; Feder grad; double tD = double.NaN, tV;
        void BaueTemp(Kn wo)
        {
            var g = tG = Isl.G(wo); g.Geh = "wetter"; g.Griff = new Rect(0, 0, 100, 100); Isl.Svg("circle", g, "cx", 50, "cy", 50, "r", 50, "fill", F("tief"), "fill-opacity", .88); tBogen = Isl.G(g); tBogen.Attr("fill", "none"); for (int i = 0; i < 15; i++) tBoegen[i] = Isl.Svg("path", tBogen);
            var st = new Weg(); for (int i = 0; i <= 10; i++) { double a = (VON + (BIS - VON) * i / 10 - 90) * P / 180, r = i % 5 != 0 ? 34.6 : 32.6; st.M(50 + Math.Cos(a) * 37, 50 + Math.Sin(a) * 37).L(50 + Math.Cos(a) * r, 50 + Math.Sin(a) * r); } tStriche = Isl.Svg("path", g, "d", st, "fill", "none", "stroke", F("t2"), "stroke-width", .9);
            tZeiger = Isl.Svg("path", g, "fill", F("t")); tText = Isl.Svg("text", g, "x", 51, "text-anchor", "middle", "fill", F("t"), "font-stretch", "87.5%"); tUnten = Isl.Svg("text", g, "x", 50, "y", 80, "text-anchor", "middle", "font-size", 10.4, "fill", F("t2")); tUnten.Text = WSpanne; grad = Isl.Feder(WGrad, .45, .8);
        }
        void MaleTemp(double w)
        {
            double a = tTemp.A.V, d = tTemp.D.V, s = d / 100; tG.An = a >= .01; if (a < .01) return; tG.Lage(w / 2 + tTemp.X.V - d / 2, tTemp.Y.V - d / 2, 0, s); tG.Deck = K(a);
            double gr = K((d - 44) / 60), g = grad.V; if (!neu && Nah(tD, d, d * .02) && Nah(tV, g, .02)) return; tD = d; tV = g; double dick = (1.7 + d * .046) / s, r = 50 - dick / 2 - .8 / s, hier = (g + 15) / 55 * 15; tBogen.Dick = dick;
            for (int i = 0; i < 15; i++) { double v = (VON + (BIS - VON) * (i + .06) / 15 - 90) * P / 180, e = (VON + (BIS - VON) * (i + .94) / 15 - 90) * P / 180; var b = tBoegen[i]; b.D = new Weg().M(50 + Math.Cos(v) * r, 50 + Math.Sin(v) * r).A(r, false, true, 50 + Math.Cos(e) * r, 50 + Math.Sin(e) * r).Geo(); b.StrichFarbe(Skala((i + .5) / 15)); b.Deck = M(1, .3, K(Math.Abs(i + .5 - hier) / 2.6)); }
            tStriche.Deck = gr * .7; tUnten.Deck = gr;
            // Zeiger: klein ein Dreieck am Rand, groß eine schmale Nadel
            double innen = r - dick / 2, lang = M(9, 15, gr), br = M(4.4, 2.6, gr), oben = 50 - innen; tZeiger.D = new Weg().M(0, oben + M(-3, 1, gr) - 50).L(br, oben + lang - 50).L(-br, oben + lang - 50).Z().Geo(); tZeiger.Lage(50, 50, M(VON, BIS, K((g + 15) / 55)));
            tText.Text = (int)Math.Round(g) + "°"; Mittig(tText, M(52.5, 53, gr), Math.Max(11.5, 3 + d * .325) / s);
        }

        // ==================== Geräusch: runde Anzeige mit Welle, bei Musik breit ====================
        Kn lG, lR, lA, lB; Feder laerm;
        void BaueLaut(Kn wo)
        {
            var g = lG = Isl.G(wo); lR = Isl.Svg("rect", g, "fill", F("tief"), "stroke", F("rand"), "fill-opacity", .88, "stroke-width", 1); lB = Isl.Svg("path", g, "fill", "none", "stroke", F("b"), "stroke-width", 1.4, "opacity", .38); lA = Isl.Svg("path", g, "fill", "none", "stroke", F("b"), "stroke-width", 2, "stroke-linejoin", "round", "stroke-linecap", "round"); laerm = Isl.Feder(0, .5, 1);
        }
        void MaleLaut(double w)
        {
            double a = tLaut.A.V; lG.An = a >= .01; if (a < .01) return; double W = tLaut.W.V, H = tLaut.H.V, x0 = w / 2 + tLaut.X.V - W / 2, y = tLaut.Y.V, t = Isl.T; lG.Deck = K(a); lR.X = x0; lR.Y = y - H / 2; lR.B = Math.Max(0, W); lR.H = Math.Max(0, H); lR.Rund = H / 2;
            double breit = K((W - 44) / 120), laut = laerm.V, hub = M(.1, .36, laut) * H * (laut > .3 ? .55 + .45 * Math.Abs(Math.Sin(t * 2.9) * Math.Sin(t * 1.7 + 1)) : 1), rand = M(7, 13, breit), dichte = M(.42, .24, breit), hoch = M(1, .55, breit), tempo = M(1.6, 6.4, laut); int n = (int)Math.Round(M(18, 70, breit)); if (W - 2 * rand < 2) { lA.An = lB.An = false; return; } lA.An = lB.An = true;
            Geometry Zug(double v, double k)
            {
                var q = new Weg(); for (int i = 0; i <= n; i++) { double u = (double)i / n, x = x0 + rand + (W - 2 * rand) * u, z = x - x0, h = Math.Pow(Math.Sin(P * u) + 1e-12, hoch), huelle = laut < .3 ? 1 : .45 + .55 * Math.Abs(Math.Sin(z * .043 - t * 1.9 + v) * Math.Cos(z * .019 + t * .9)), yy = y + hub * k * h * huelle * (Math.Sin(z * dichte * 1.9 - t * tempo + v) * .72 + Math.Sin(z * dichte * 3.1 + t * 3.1 * laut + v) * .28); if (i == 0) q.M(x, yy); else q.L(x, yy); }
                return q.Geo();
            }
            lA.D = Zug(0, 1); lB.D = Zug(1.9, .8);
        }

        // ==================== Wetterband ====================
        Kn bG, bKapsel, bHier, bInnen, bDreieck; RectangleGeometry bClip; Feder zeiger; readonly List<(Kn H, Kn Z, Kn T)> bStunden = new List<(Kn, Kn, Kn)>(); string bSig = ""; readonly double[] bAlt = new double[9];
        void BaueBand(Kn wo)
        {
            var g = bG = Isl.G(wo); g.Geh = "wetter"; bKapsel = Isl.Svg("rect", g, "fill", F("tief"), "stroke", F("rand"), "fill-opacity", .88, "stroke-width", 1); bHier = Isl.Svg("rect", g, "fill", F("b"), "opacity", .16, "rx", 8); bInnen = Isl.G(g); bInnen.Schnitt = bClip = new RectangleGeometry(); bDreieck = Isl.Svg("path", g, "d", "M-4,-4.4 H4 L0,1.8 Z");
            zeiger = Isl.Feder(1, .3, .85); BandNeu(); Dazu((w, h) => new Point(w / 2 + tBand.X.V + 20, 6), c => bDreieck.FuellFarbe(c));
        }
        /// <summary>Stunden neu anlegen, wenn sich das Wetter geändert hat.</summary>
        void BandNeu()
        {
            string sig = string.Join(",", D.Stunden.Select(q => q.H + "|" + q.Code + "|" + q.Tag)); if (sig == bSig) return; bSig = sig; bInnen.Leeren(); bStunden.Clear(); bAlt[0] = double.NaN;
            for (int i = 0; i < Math.Min(13, D.Stunden.Count); i++) { var q = D.Stunden[i]; var h = Isl.G(bInnen); var z = WetterZeichen(h, q.Code, q.Tag); var t = Isl.Svg("text", h, "text-anchor", "middle", "font-size", 11, "fill", F(i == 1 ? "t" : "t2"), "font-stretch", "87.5%"); t.Text = i == 1 ? "jetzt" : q.H.ToString("00"); if (i < 1) h.Deck = .42; bStunden.Add((h, z, t)); }
        }
        void MaleBand(double w)
        {
            double a = tBand.A.V; bG.An = a >= .01; if (a < .01) return; bG.Deck = K(a); double x = w / 2 + tBand.X.V, y = tBand.Y.V, W = Math.Max(0, tBand.W.V), H = Math.Max(0, tBand.H.V), p0 = tBand.P.V, s = tBand.S.V, von = tBand.Von.V, st = K(tBand.St.V), wo = zeiger.V;
            var k = bAlt; if (!neu && Nah(k[0], x, .03) && Nah(k[1], y, .03) && Nah(k[2], W, .03) && Nah(k[3], H, .03) && Nah(k[4], p0, .003) && Nah(k[5], s, .03) && Nah(k[6], von, .002) && Nah(k[7], st, .003) && Nah(k[8], wo, .002)) return; k[0] = x; k[1] = y; k[2] = W; k[3] = H; k[4] = p0; k[5] = s; k[6] = von; k[7] = st; k[8] = wo;
            double rr = Math.Min(H / 2, 16); bClip.Rect = new Rect(x, y, W, H); bClip.RadiusX = bClip.RadiusY = rr; bKapsel.X = x; bKapsel.Y = y; bKapsel.B = W; bKapsel.H = H; bKapsel.Rund = rr; double Mi(double i) => x + 5 + (i - von + .5) * p0; double ym = y + H / 2 - st * 5.6, ta = S(st, .5, 1);
            for (int i = 0; i < bStunden.Count; i++) { var (h, z, t) = bStunden[i]; double m = Mi(i); bool an = m > x - p0 && m < x + W + p0; h.An = an; if (!an) continue; z.Lage(m - s / 2, ym - s / 2, 0, s / 24); t.Lage(m, y + H - 5.6); t.Deck = ta; }
            double hier = Mi(wo); bDreieck.Lage(hier, y + .4, 0, M(.8, 1.15, st)); bHier.X = hier - p0 / 2 + 1; bHier.B = Math.Max(0, p0 - 2); bHier.Y = y + 2; bHier.H = Math.Max(0, H - 4); bHier.Deck = st * .17;
        }

        /// <summary>So nah, dass man es nicht sieht: dann bleibt die alte Zeichnung stehen (spart im Auslauf der Federn).</summary>
        static bool Nah(double a, double b, double e) => Math.Abs(a - b) <= e;

        // ==================== Uhrzeit ====================
        Kn zG, zText;
        void BaueZeit(Kn wo) { zG = Isl.G(wo); zText = Isl.Svg("text", zG, "fill", F("t"), "font-stretch", "87.5%"); zText.Text = D.Zeit; Mittig(zText, 0, 32); }
        void MaleZeit(double w) { double a = tZeit.A.V, s = tZeit.S.V; zG.An = a >= .01; if (a < .01) return; zG.Lage(w / 2 + tZeit.X.V, tZeit.Y.V + s * .04, 0, s / 32); zG.Deck = K(a) * K(a); }

        // ==================== Stein, Gravur und Rille ====================
        Kn steinK, gravur, nut, rille, kante; LinearGradientBrush steinB; readonly List<(Kn E, double X, double Y)> sterne = new List<(Kn, double, double)>();
        void BaueStein()
        {
            steinK = Isl.Svg("rect", Isl.Grund); steinB = Isl.Linear("bw-tafel", 0, 0, 0, 1, true, (0, F("s1"), 1), (.38, F("s2"), 1), (1, F("s3"), 1)); steinK.Fuell = steinB;
            gravur = Isl.G(Isl.Grund); var r = R.Zufall(97);
            // Sternbilder im Stein: Punkte, dazwischen gerade Linien
            var pk = new List<Point>(); for (int y = 0; y < 5; y++) for (int x = 0; x < 12; x++) { double a = -253 + x * 46 + y % 2 * 20 + (r() - .5) * 20; pk.Add(new Point(a, 9 + y * 21 + (r() - .5) * 13)); }
            var alle = new Weg(); var tupfen = new Weg(); foreach (var p in pk) tupfen.M(p.X, p.Y).h(.02);
            void Linie(Weg w, Point a, Point b) { double k = 4 / (b - a).Length; w.M(M(a.X, b.X, k), M(a.Y, b.Y, k)).L(M(a.X, b.X, 1 - k), M(a.Y, b.Y, 1 - k)); }
            if (Pro) return; for (int i = 0; i < pk.Count; i++) for (int j = i + 1; j < pk.Count; j++) if ((pk[j] - pk[i]).Length < 47 && r() < .5)
                    {
                        Linie(alle, pk[i], pk[j]); var w = new Weg(); Linie(w, pk[i], pk[j]); w.M(pk[i].X, pk[i].Y).h(.02); sterne.Add((Isl.Svg("path", gravur, "d", w, "fill", "none", "stroke-width", 1.5, "stroke-linecap", "round", "opacity", 0, "stroke", F("b")), (pk[i].X + pk[j].X) / 2, (pk[i].Y + pk[j].Y) / 2));
                    }
            Isl.Svg("path", gravur, "d", alle, "fill", "none", "stroke", F("gravurT"), "stroke-width", .9); Isl.Svg("path", gravur, "d", tupfen, "fill", "none", "stroke", F("gravurT"), "stroke-width", 2.8, "stroke-linecap", "round");
        }
        /// <summary>Rille am Rand mit eingelegten Stücken: Anteil am Umfang von..bis, gleich = ein Punkt. Wenige lange Stücke, dazwischen Luft.</summary>
        static readonly List<(double A, double B)> RILLE = Stuecke();
        static List<(double, double)> Stuecke()
        {
            var r = R.Zufall(7); var a = new List<(double, double)>(); double s = .016; double[] lang = { .062, .026, .078, .04 };
            for (int i = 0; s < .97; i++) { double l = lang[i % 4] * (.85 + r() * .3); a.Add((s, Math.Min(.985, s + l))); s += l; if (i % 4 != 1) { a.Add((s + .013, s + .013)); s += .013; } if (i % 4 == 2) { a.Add((s + .012, s + .012)); s += .012; } s += .026 + r() * .03; }
            return a.Where(q => q.Item2 < .99).ToList();
        }
        readonly List<(Kn E, double A, double B)> stuecke = new List<(Kn, double, double)>(); Point[] stueckOrt;
        void BaueRille()
        {
            var s = Isl.G(Isl.Flaeche); nut = Isl.Svg("path", s, "fill", "none", "stroke-width", 2.6, "stroke", F("rille"), "opacity", .75); rille = Isl.G(s); rille.Attr("fill", "none").Attr("stroke-linecap", "round"); stueckOrt = new Point[RILLE.Count];
            for (int n = 0; n < RILLE.Count; n++) { int i = n; var (a, b) = RILLE[i]; var e = Isl.Svg("path", rille, "stroke-width", a == b ? 2.9 : 1.5); stuecke.Add((e, a, b)); Dazu((w, h) => stueckOrt[i], c => e.StrichFarbe(c)); }
            kante = Isl.Svg("path", s, "fill", "none", "stroke-width", 1, "stroke", F("kante"), "opacity", .55);
            if (Pro) { nut.An = rille.An = false; kante.Strich = Isl.Linear("bw-kante", 0, 0, 0, 1, false, (0, F("kante"), .95), (.45, F("kante"), .34), (1, F("kante"), .16)); kante.Deck = .9; }       // nur eine feine Kante, oben fällt Licht darauf
        }

        // ---------- Schatten und Leuchten hinter der Form ----------
        Kn schatten, schattenK; readonly Kn[] schein = new Kn[2], scheinT = new Kn[2], scheinK = new Kn[2]; double zuck = -9;
        void BaueHinten()
        {
            Kn Dunkel() { var k = Isl.Svg("rect", Isl.Hinten, "fill", "rgba(4,10,16,.9)"); var p = Isl.Pinsel("rgba(4,10,16,.42)"); k.Schein(p, 8, 0, 5); k.Schein(Isl.Pinsel("rgba(4,10,16,.5)"), 1.5, 0, 1); return k; }
            schatten = Dunkel(); schattenK = Dunkel(); for (int i = 0; i < 2; i++) { var g = schein[i] = Isl.G(Isl.Hinten); g.Deck = 0; string c = F(i == 0 ? "warn" : "b"); scheinT[i] = Isl.Svg("rect", g, "fill", c); scheinK[i] = Isl.Svg("rect", g, "fill", c); scheinT[i].Schein(Isl.Pinsel(c), 8); scheinK[i].Schein(Isl.Pinsel(c), 8); }
        }

        // ==================== Öffnen und Schließen: ein Tropfen fällt, das Blau legt die Seite frei ====================
        const string TROPFEN = "M0,-11 C2,-5.4 5.4,-1.6 5.4,2.6 A5.4,5.4 0 0 1 -5.4,2.6 C-5.4,-1.6 -2,-5.4 0,-11 Z";
        Kn ueber, tropfen, tropfenT, faden; readonly Kn[] saum = new Kn[3]; double torR, torSaum, landDa = 1; Lauf torLauf;
        void BaueTropfen()
        {
            ueber = Isl.G(Isl.Flaeche); tropfen = Isl.G(ueber); tropfen.Deck = 0; faden = Isl.Svg("path", tropfen, "stroke-width", 1.5, "fill", "none", "opacity", .5); tropfenT = Isl.G(tropfen); Isl.Svg("path", tropfenT, "d", TROPFEN); Isl.Svg("path", tropfenT, "d", TROPFEN, "transform", "translate(0 .6) scale(.5)", "fill", "#fff");
            for (int i = 0; i < 3; i++) saum[i] = Isl.Svg("circle", ueber, "fill", "none", "r", 0, "opacity", 0, "stroke-width", i == 0 ? 2.6 : i == 1 ? 1.6 : 1.1);
        }
        double TorFarbe()
        {
            var a = Isl.Pinsel(Baukasten.FarbenVon(Isl, "auf").A); faden.Strich = a; var t = tropfenT.Erstes; t.Fuell = a; t.OhneSchein(); t.Schein(a, 5); for (int i = 0; i < 3; i++) saum[i].Strich = a; saum[0].OhneSchein(); saum[0].Schein(a, 5); return Isl.Wahl.Auf.Tempo;
        }
        void ZeigeTropfen(double y, double gr, double zug = 0, double a = 1)
        {
            if (gr <= 0 || a <= 0) { tropfen.Deck = 0; return; } tropfen.Deck = a; double x = Isl.W.V / 2; tropfenT.Lage(x, y, 0, gr * (1 - zug * .22), gr * (1 + zug * .5)); faden.D = zug > .05 ? new Weg().M(x, Math.Max(0, y - 14 - 46 * zug)).V(Math.Max(0, y - 12)).Geo() : Geometry.Empty;
        }
        double Tief => Math.Min(TIEFE, Isl.H.V * .52);
        Point TorOrt() => new Point(Isl.W.V / 2, Tief);
        void Oeffne()
        {
            double tempo = TorFarbe(), von = torR; torLauf?.Stopp(); landDa = 1;
            void Frei(double r0, double dauer) => torLauf = Isl.Lauf(dauer / tempo, q => { torR = M(r0, OFFEN, R.Aus(q)); torSaum = 1 - q; }, null, 0, () => { torR = OFFEN; torSaum = 0; });
            if (von > 3) { ZeigeTropfen(0, 0); Schalte(1, TorOrt, .32 / tempo); Frei(von, .42); return; }       // war noch nicht zu: gleich wieder auf
            torLauf = Isl.Lauf(.27 / tempo, q => { double t = q * .27, wachs = R.Aus(t / .1), fall = Math.Pow(K((t - .07) / .2), 1.8); ZeigeTropfen(M(4, Tief, fall), wachs, Math.Min(1, fall * 2) * (1 - S(q, .9, 1))); }, null, 0, () => { ZeigeTropfen(0, 0); Schalte(1, TorOrt, .42 / tempo, weit: 330); Frei(0, .62); });
        }
        void Schliesse(Action danach)
        {
            double tempo = TorFarbe(), von = Math.Min(torR, 300); torLauf?.Stopp(); landDa = 1; if (von <= 1) { torR = torSaum = 0; ZeigeTropfen(0, 0); Schalte(0, TorOrt, .2, rein: true, weit: 200, danach: danach); return; }
            Schalte(0, TorOrt, .24 / tempo, rein: true, weit: 320, danach: danach);
            torLauf = Isl.Lauf(.25 / tempo, q => { torR = von * (1 - R.Sinus(q)); torSaum = -.9 * S(q, 0, .2); }, null, 0, () => { torR = torSaum = 0; torLauf = Isl.Lauf(.2 / tempo, q => ZeigeTropfen(M(Tief, -9, R.Ein(q) * .5 + q * .5), M(1, .7, q), .35 * Math.Sin(P * q)), null, 0, () => ZeigeTropfen(0, 0)); });
        }
        /// <summary>Ohne eigene Enthüllung: Die Landschaft ist sofort da und blendet nur kurz.</summary>
        void Blende(bool auf, Action danach = null)
        {
            double von = torR > 0 ? landDa : 0; torLauf?.Stopp(); ZeigeTropfen(0, 0); torSaum = 0; torR = OFFEN; Schalte(auf ? 1 : 0, TorOrt, .3, rein: !auf, weit: 330, danach: danach);
            torLauf = Isl.Lauf(.18, q => landDa = M(von, auf ? 1 : 0, q), null, 0, () => { if (!auf) { torR = 0; landDa = 1; } });
        }
        /// <summary>Eine Seite samt ihrer Freilegung. Wird sie wegen neuer Daten neu gebaut, zieht nur B um.</summary>
        sealed class Blatt { public Box B; public bool Weg, Eigen; public Lauf Lauf; public readonly EllipseGeometry E = new EllipseGeometry(); }
        List<Blatt> seiten = new List<Blatt>(); Blatt blatt;
        static Blatt BlattVon(Box b) { if (!(b.K.Merk is Blatt q)) b.K.Merk = q = new Blatt { B = b }; return q; }
        static void Kreisloch(Blatt b, double r, double x, double y) { b.E.Center = new Point(x, y); b.E.RadiusX = b.E.RadiusY = Math.Max(0, r); b.B.K.Schnitt = b.E; }
        void MaleTor(double w, double h)
        {
            bool zu = torR <= 0, ganz = torR >= OFFEN; double y = Tief; land.An = !zu; land.Deck = landDa * Je(1, .62);
            if (!zu) { landForm.Rect = new Rect(0, 0, Math.Max(0, w - 14), Math.Max(0, h - 14)); landForm.RadiusX = landForm.RadiusY = Math.Max(0, Isl.R_.V - 7); if (ganz) landInnen.Schnitt = null; else { landLoch.Center = new Point(w / 2 - 7, y - 7); landLoch.RadiusX = landLoch.RadiusY = torR; landInnen.Schnitt = landLoch; } }
            foreach (var b in seiten) { if (b.Eigen) continue; if (ganz && !b.Weg) b.B.K.Schnitt = null; else Kreisloch(b, torR, b.B.M.W / 2, y); }
            double s = Math.Abs(torSaum); for (int i = 0; i < 3; i++) { bool an = s > 0 && !zu; saum[i].An = an; if (!an) continue; saum[i].Deck = Math.Min(1, s * 1.3) * (i == 0 ? 1 : i == 1 ? .6 : .35); saum[i].Rund = torR * (i == 0 ? 1 : i == 1 ? .8 : .58); saum[i].Cx = w / 2; saum[i].Cy = y; }
            if (!zu) MaleLand(w, h);
        }

        // ==================== Anlegen ====================
        Feder puls; Feder[] felder; Lauf merkmalLauf;
        void Verlaeufe()
        {
            Isl.Wurzel.Attr("font-family", SCHRIFT);
            Isl.Linear("bw-stein", .2, 0, .7, 1, false, (0, F("s1"), 1), (.5, F("s2"), 1), (1, F("s3"), 1)); Isl.Linear("bw-feld", 0, 0, 0, 1, false, (0, F("b"), .1), (1, F("b"), .52)); Isl.Linear("bw-hoch", 0, 0, 0, 1, false, (0, F("b"), .5), (1, F("b"), .06)); Isl.Radial("bw-kf", .5, .5, .5, false, new[] { (0.0, F("tief2"), 1.0), (1.0, F("tief"), 1.0) });
        }
        /// <summary>Uhrzeit und Termine übernehmen.</summary>
        void PunkteNeu()
        {
            jetzt = D.Jetzt.Hour * 60 + D.Jetzt.Minute; var alt = punkte; punkte = D.Termine.Take(3).Select((t, i) => new Punkt { Min = t.H * 60 + t.M, Auf = i < alt.Count ? alt[i].Auf : Isl.Feder(0, .3, .7) }).ToList(); naechster = punkte.FindIndex(q => q.Min > jetzt); TagNeu();
        }
        public override void Baue()
        {
            Verlaeufe(); PunkteNeu(); Teil T(string f) { Feder X(char c) => f.IndexOf(c) >= 0 ? Isl.Feder(0) : null; return new Teil { X = X('x'), Y = X('y'), D = X('d'), S = X('s'), W = X('w'), H = X('h'), P = X('p'), Von = X('v'), St = X('t'), A = X('a') }; }
            tKarte = T("xyd"); tRing = T("xyda"); tZeit = T("xysa"); tBand = T("xywhpsvta"); tTemp = T("xyda"); tLaut = T("xywha"); if (Pro) tTag = T("xywha"); Feder Ruhig(double v, double an = .45) => Isl.Feder(v, an, 1);
            fort = Ruhig(1, .5); wert = Ruhig(1, .5); dicke = Ruhig(0); gruen = Ruhig(0); landA = Ruhig(1); ringTag = Ruhig(0, .3); akku = Isl.Feder(D.Akku / 100.0); lade = Ruhig(0, .3); puls = Ruhig(0, .3); felder = Enumerable.Range(0, 8).Select(i => Isl.Feder(i == 3 ? 1 : 0, .28, .75)).ToArray();
            BaueStein(); BaueLand(); BaueMerkmal(); if (Pro) merkmalG.An = false; BaueStaub(); wellenBlatt = Isl.G(Isl.Grund); BaueRille(); BaueTropfen(); BaueHinten();
            var s = Isl.G(Isl.Vorne); BaueZeit(s); BaueRing(s); BaueBand(s); if (Pro) BaueTag(s); BaueLaut(s); BaueTemp(s); BaueKarte(s); gebaut = true;
            rand = new Kartenrand(Isl, true, "font-family:Bahnschrift,'Segoe UI Variable Text','Segoe UI',sans-serif;" + SCHMAL, n => F(n == "a" ? "b" : n == "rot" ? "warn" : n), () => (Isl.W.V / 2 + tKarte.X.V, tKarte.Y.V, tKarte.D.V / 2));
        }
        Kn wellenBlatt; Kartenrand rand;
        /// <summary>Der Rand der Karte: Uhr, Pins, Schnellrad.</summary>
        public override Kartenrand Rand => rand;

        // ==================== Inhalt je Zustand: nur was die gemeinsamen Anzeigen nicht zeigen ====================
        static readonly string[] Tage = { "So", "Mo", "Di", "Mi", "Do", "Fr", "Sa" }, Monate = { "Jan.", "Feb.", "März", "Apr.", "Mai", "Juni", "Juli", "Aug.", "Sep.", "Okt.", "Nov.", "Dez." };
        string KurzDatum => Tage[(int)D.Jetzt.DayOfWeek] + ", " + D.Jetzt.Day + ". " + Monate[D.Jetzt.Month - 1];
        double unten = 290;
        public override void Inhalt(Box box, string z, Seite seite)
        {
            if (box.Neubau && Isl.Box?.K.Merk is Blatt b) { b.B = box; box.K.Merk = b; }
            switch (Insel.Art(z))
            {
                case "hinweis": Hinweis(box); break;
                case "warten": Warten(box); break;
                case "musik": { var m = D.Musik; var a = Schreib(box.K, m?.Titel ?? "Keine Musik", "font-size:13px;line-height:16px;font-weight:600", 14, 3, 16, 144); var c = Schreib(box.K, m?.Wer ?? "", "font-size:11px;line-height:14px;" + SCHMAL, 14, 18.5, 14, 144, "t2"); box.Bei(t => { a.Zeige(S(t, .1, .32)); c.Zeige(S(t, .18, .42)); }); break; }
                case "laden": Laden(box); break;
                case "maus": case "musikm": case "mehr": Mehr(box, z); break;
                case "start": Start(box); break;
                case "wetter": Wetterseite(box); break;
                case "seite": BaueSeite(box, seite); if (box.Neubau) ZeigeGesicht(z, seite, false); break;
                default: if (!HatWetter && !HatTag) { const string stil = "font-size:13px;line-height:16px;" + SCHMAL; var d = Schreib(box.K, Tagtext(KurzDatum, stil, D.HatAkku ? 78 : 104), stil, D.HatAkku ? 86 : 60, 10, 16, D.HatAkku ? 78 : 104, "t2"); box.Bei(t => d.Zeige(S(t, .05, .3))); } break;
            }
        }
        /// <summary>Quadrat links im Hinweis: Rune, oder Profilbild beziehungsweise Logo.</summary>
        Feldbild HinweisFeld(Kn wo, HinweisDaten d, double y, string z, double gr) { var q = Feld(wo, 9, y, 34, z, d.Bild != null ? 26 : gr, bild: d.Bild); return q; }
        void Hinweis(Box box)
        {
            var d = D.Nachricht; double max = box.M.W - 54 - 54; string farbe = d.Fehler ? "warn" : "t"; var z = HinweisFeld(box.K, d, 8, d.Z, 20); var a = Schreib(box.K, d.Wer, WerStil, 54, 7, 18, max, farbe); var c = Schreib(box.K, d.Text, TextStil, 54, 25.5, 16, max);
            bool eigen = Baukasten.Eigen(Isl, "hinweis") && !Isl.Ruhig; double tempo = Isl.Wahl.Hinweis.Tempo; Leiste l = d.Wert != null ? Bahn(Isl.G(box.K), 54, 44.5, max, false, 3) : null; var ziel = d.Fehler ? fwarn : d.Gut ? fakku : fb;
            box.Bei(t =>
            {
                ziel = d.Fehler ? fwarn : d.Gut ? fakku : fb; void Farbig(double v) { z.Faerbe(v, 1, fo); if (d.Fehler || d.Gut) { var q = Mische(fo, ziel, v); z.Rand.StrichFarbe(q); z.Ecken.StrichFarbe(q); z.Zei?.SchriftFarbe(q); } }
                if (!eigen) { double q = S(t, .06, .3); Farbig(1); z.H.Deck = q; z.H.Lage(8 * (1 - R.Aus(q)), 0); a.Ruhig(q); c.Ruhig(q); l?.Male(d.Wert.Value * q); return; }
                t *= tempo; Farbig(S(t, .3, .44)); z.H.Deck = S(t, .06, .2); a.Zeige(S(t, .28, .46)); c.Zeige(S(t, .36, .74)); l?.Male(d.Wert.Value * R.Aus(S(t, .4, .9)));
            });
        }
        void Warten(Box box)
        {
            var d = D.Warten; var z = HinweisFeld(box.K, d, 8, d.Z == "glocke" || d.Z == "claude" ? "achtung" : d.Z, 22); if (z.Zei != null) z.Zei.Dick = 2.2; bool eigen = Baukasten.Eigen(Isl, "hinweis") && !Isl.Ruhig; double tempo = Isl.Wahl.Hinweis.Tempo, x = box.M.W - 54;
            var kn = new List<(Kn K, Feder U, bool Haupt)>(); void Knopf(string t, Action was, bool haupt)
            {
                double b = KnopfBreit(Isl, t); x -= b; var k = Isl.El(I($"left:{x}px;top:10px;width:{b}px;height:30px;border-radius:5px;text-align:center;white-space:nowrap;text-overflow:ellipsis;") + KnopfStil, box.K, t); var u = Isl.Feder(0, .25, 1); if (!haupt) k.RandDick = 1.2; k.Klick = was; k.Rein = () => u.Ziel(1); k.Raus = () => u.Ziel(0); kn.Add((k, u, haupt)); x -= 8;
            }
            if (d.Ja != null) Knopf(d.JaText, d.Ja, true); if (d.Nein != null) Knopf(d.NeinText, d.Nein, false); double max = kn.Count > 0 ? x - 54 : box.M.W - 54 - 54;
            var a = Schreib(box.K, d.Wer, FrageStil, 54, 6, 20, max, "t", "warn"); var c = Schreib(box.K, d.Text, FrageText, 54, 25, 18, max, "t", "warn");
            box.Bei(t =>
            {
                double pu = .5 + .5 * Math.Sin(t * 4.2), q = S(t, .06, .3); z.Faerbe(0, .7 + .3 * pu, fwarn);
                if (eigen) { t *= tempo; z.H.Deck = S(t, .06, .2); a.Zeige(S(t, .24, .46)); c.Zeige(S(t, .32, .66)); foreach (var (k, _, _) in kn) { k.Deck = S(t, .38, .56); k.Lage(10 * (1 - R.Aus(S(t, .38, .62))), 0); } }
                else { z.H.Deck = q; a.Ruhig(q); c.Ruhig(q); foreach (var (k, _, _) in kn) k.Deck = q; }
                foreach (var (k, u, haupt) in kn) { var f = Mische(fwarn, fb, u.V); if (haupt) { k.GrundFarbe(f); k.SchriftFarbe(u.V > .5 ? faufblau : fauforange); } else { k.Rand = Isl.Pinsel(F("rand")); k.Grund = Isl.Pinsel(F("feldT")); k.SchriftFarbe(Mische(ft, fb, u.V)); } }
            });
        }
        void Laden(Box box)
        {
            var d = D.Laden; bool ak = d.Akku; double x0 = ak ? 41 : 14, x1 = box.M.W - 42, w = ak ? akku.Z : K(d.Wert ?? 0); string zahl = ak ? D.Akku + " %" : d.Text ?? ""; double bz = Breit(Isl, "font-size:18px;" + SCHMAL, zahl); bool gr = ak || zahl.Length > 0 && bz <= 64;
            var a = Schreib(box.K, ak ? "Laden" : d.Wer, "font-size:13px;line-height:16px;font-weight:600", x0, gr && !ak && d.Wert == null ? 10 : 3, 16, (gr ? x1 - bz - 8 : x1) - x0); Kn z = null; Schrift c = null;
            if (gr) z = Isl.El(I($"left:{x1 - 80}px;top:6px;width:80px;text-align:right;font-size:18px;line-height:24px;white-space:nowrap;{SCHMAL}color:{F("t")}"), box.K, zahl); else if (zahl.Length > 0) c = Schreib(box.K, zahl, "font-size:11px;line-height:14px;" + SCHMAL, x0, 18.5, 14, x1 - x0, "t2");
            // Zehn Kästchen; ist die Zahl ein langer Text, steht der Fortschritt nur im Ring der Karte
            int n = gr && (ak || d.Wert != null) ? Pro ? 18 : 10 : 0; double fb1 = Je(6.4, 2.9), fa1 = Je(8.6, 4.75); var f = new Kn[n]; for (int i = 0; i < n; i++) f[i] = Isl.Svg("rect", box.K, "x", x0 + .5 + i * fa1, "y", Je(23, 23.5), "width", fb1, "height", Je(5, 4), "rx", Je(1.2, .8), "fill", F(ak ? "akku" : d.Fehler ? "warn" : "b"));
            box.Bei(t =>
            {
                a.Zeige(S(t, .1, .3)); c?.Zeige(S(t, .16, .4)); double v = (ak ? akku.V : fort.V * (d.Wert != null ? 1 : 0)) * n; for (int i = 0; i < n; i++) f[i].Deck = K(t / .2) * (v > i + .995 ? 1 : v > i + .005 ? ladeBlitz == 0 && t > 1 ? .55 + .35 * Math.Sin(t * 3.4) : .8 : .2);
                if (z != null) { if (ak) z.Text = (int)Math.Round(akku.V * 100) + " %"; z.Deck = S(t, .1, .3); }
            });
        }
        void Start(Box box)
        {
            var k = box.K; Text(k, 21, 60, "font-size:13.5px;line-height:18px;" + SCHMAL, Tagtext(D.Datum, "font-size:13.5px;" + SCHMAL, 220 + DX), "t", (HatWetter ? 220 : 370) + DX);
            // Termine wie Einträge im Abenteuer-Buch: Punkt, Zeit, Text; eine gerade Linie verbindet sie
            int zahl = punkte.Count; double y0 = 105 + DY * .25, ab0 = 24 + DY * .22; if (zahl > 1) Isl.Svg("path", k, "d", new Weg().M(27, y0).V(y0 + ab0 * (zahl - 1)), "fill", "none", "stroke-width", 1, "opacity", .55, "stroke", F("o"));
            double tx = Math.Max(64, 34 + Breit(Isl, "font-size:13.5px;line-height:22px;" + SCHMAL, "00:00"));   // große Schrift: der Text rückt hinter die Uhrzeit
            for (int n = 0; n < zahl; n++)
            {
                int i = n; var q = D.Termine[i]; double y = y0 + i * ab0; bool dran = punkte[i].Min <= jetzt, erst = i == naechster; var g = Isl.G(k); g.Attr("fill", F(dran ? "b" : "o")); g.Innen(I($"<circle r=\"7.5\" opacity=\"{(erst ? .28 : 0)}\"/><circle r=\"{(erst ? 4 : 3.3)}\"/><circle r=\"{(erst ? 1.5 : 1.7)}\" fill=\"var(--bw-tief)\"/>")).Lage(27, y);
                var z = Isl.El(I($"left:14px;top:{y - 11}px;width:{378 + DX}px;height:22px;line-height:22px;font-size:13.5px"), k); z.Geh = "s:calendar"; Text(z, 27, 0, SCHMAL, q.H + ":" + q.M.ToString("00"), erst ? "t" : "t2"); int bis = punkte[i].Min - jetzt; var rest = erst ? Text(z, 0, 0, "font-size:12.5px;" + SCHMAL, bis < 90 ? "in " + bis + " Min." : "in " + (bis + 30) / 60 + " Std.", "o") : null;
                double max = 374 - tx + DX - (rest != null ? rest.Textbreite + 11 : 0); var te = Text(z, tx, 0, erst ? "font-weight:600" : "", q.Text, "t", max); if (rest != null) rest.Links = tx + Math.Min(max, te.Textbreite) + 11; z.Rein = () => { if (i < punkte.Count) punkte[i].Auf.Ziel(1); }; z.Raus = () => { if (i < punkte.Count) punkte[i].Auf.Ziel(0); };
            }
            // Freie Zeilen: was sonst gerade ansteht, mit seiner Rune statt eines Punkts
            int frei = zahl; if (zahl == 0 && D.Statt.Count < 3) { Text(k, 22, y0 + (D.Statt.Count == 0 ? 7 : -9), "font-size:13.5px;line-height:18px", "Heute steht nichts mehr an", "t2"); frei = 1; }
            foreach (var q in D.Statt.Take(3 - frei))
            {
                double y = y0 + frei++ * ab0; Rune(k, KachelRune(q.Z), 15, 19.5, y - 7.5, "b"); var z = Isl.El(I($"left:14px;top:{y - 11}px;width:{378 + DX}px;height:22px;line-height:22px;font-size:13.5px"), k); z.Klick = q.Tipp; z.Zeiger = true;
                var re = string.IsNullOrEmpty(q.R) ? null : Text(z, 0, 0, "font-size:12.5px;" + SCHMAL, q.R, "t2"); double max = 347 + DX - (re != null ? re.Textbreite + 11 : 0); var te = Text(z, 27, 0, "", q.T, "t", max); if (re != null) re.Links = 27 + Math.Min(max, te.Textbreite) + 11;
            }
            Text(k, 410 + DX, Isl.Wahl.Rand.Dots ? 147 : 141, "text-align:center;font-size:12px;line-height:16px;" + SCHMAL, D.Ort, "t2", 124);
            // Runen: ein waagerechtes Band quadratischer Felder
            int m = Math.Min(8, D.Kacheln.Count); bool eigen = Baukasten.Eigen(Isl, "auf") && !Isl.Ruhig; var fe = new Feldbild[m];
            for (int n = 0; n < m; n++) { int i = n; var q = D.Kacheln[i]; var f = fe[i] = Feld(k, 19 + i * Kachelschritt + (56 - Kachelbreite) / 2, 185 + DY, Kachelbreite, KachelRune(q.Z), 22, q.T, h: 50, bild: q.Bild); if (q.Tipp != null) f.H.Klick = q.Tipp; else f.H.Geh = q.Geh ?? "s:apps"; f.H.Rechts = q.Rechts; f.H.Rein = () => { for (int j = 0; j < 8; j++) felder[j].Ziel(i == j ? 1 : 0); }; }
            box.Bei(t => { for (int i = 0; i < m; i++) { var f = fe[i]; double v = felder[i].V, ab = Math.Abs(i - 3.5) * .035, da = eigen ? R.Aus(S(t, .3 + ab, .62 + ab)) : 1; f.Waehle(v); f.H.Lage(0, 14 * (1 - da) - 2.5 * v, 0, 1 + .1 * v); } });
        }
        void Wetterseite(Box box)
        {
            var k = box.K; if (!HatWetter) { Leer(k, 60, 44, 340 + DX, 170 + DY, "sonne", "Noch kein Wetter"); return; }
            var w = D.Wetter; int regen = D.Stunden.FindIndex(1, q => q.Code >= 51), nh = Math.Min(13, D.Stunden.Count); string Ab() => regen > 0 ? (D.Stunden[regen].Code is int c && (c >= 71 && c <= 77 || c == 85 || c == 86) ? "Schnee ab " : "Regen ab ") + D.Stunden[regen].H + " Uhr" : "Bleibt trocken";
            var h = Text(k, 122, 10, "font-size:17px;line-height:22px;font-weight:600", w.Text, "t", (D.HatAkku ? 236 : 266) + DX); var h2 = Text(k, 122, 32, "font-size:13px;line-height:17px", Ab(), "b", 260 + DX); double ws = 92 + DX / 3, yb = DY * .3, yt = 164 + DY * .6, ht = 71 + DY * .4;
            var werte = new[] { ("Gefühlt", w.Gefuehlt + "°"), ("Wind", w.Wind + " km/h"), ("Feuchte", w.Feuchte + " %") }; for (int i = 0; i < 3; i++) { Text(k, 122 + i * ws, 56, "font-size:12px;line-height:15px", werte[i].Item1, "t2"); Text(k, 122 + i * ws, 71, "font-size:15.5px;line-height:19px;" + SCHMAL, werte[i].Item2); }
            Isl.Svg("path", k, "d", new Weg().M(111 + ws, 58).V(90).M(111 + 2 * ws, 58).V(90), "fill", "none", "stroke-width", 1, "opacity", .28, "stroke", F("t2"));
            // Grad unter dem Band; Maus auf einer Stunde: Dreieck, Skala und Landschaft gehen mit
            void Zeige(int i) { var q = D.Stunden[i]; zeiger.Ziel(i); grad.Ziel(q.Grad); Stimme(i == 1 ? w.Code : q.Code); h.Text = i == 1 ? w.Text : Wort(q.Code); h2.Text = i == 1 ? Ab() : "um " + q.H + " Uhr"; }
            for (int n = 0; n < nh; n++)
            {
                int i = n; var e = Text(k, 14 + i * Stundenbreite + Stundenbreite * .107, 143 + yb, "text-align:center;font-size:12px;line-height:15px;" + SCHMAL + (i == 1 ? "font-weight:600" : ""), D.Stunden[i].Grad + "°", "t", Stundenbreite); e.Deck = i == 1 ? 1 : i > 0 ? .88 : .55;
                var z = Isl.El(I($"left:{14 + (i + .107) * Stundenbreite}px;top:{101 + yb}px;width:{Stundenbreite}px;height:58px"), k); z.Rein = () => Zeige(i); z.Raus = () => Zeige(Math.Min(1, nh - 1));
            }
            for (int i = 0; i < Math.Min(6, D.Tage.Count); i++)
            {
                var q = D.Tage[i]; double m = 12.6 + (i + .5) * Tagbreite; bool erst = i == 0; Isl.Svg("rect", k, "x", m - Tagbreite / 2 + 2.9, "y", yt, "width", Tagbreite - 5.8, "height", ht, "rx", 5, "stroke-width", 1, "fill", F("feld"), "fill-opacity", erst ? .78 : .6, "stroke", F(erst ? "b" : "rand"), "stroke-opacity", erst ? .8 : .55);
                Text(k, m - 34, yt + 3 + DY * .05, "text-align:center;font-size:12px;line-height:16px;" + (erst ? "font-weight:600" : ""), q.Tag, erst ? "t" : "t2", 68); WetterZeichen(k, q.Code, true).Lage(m - 12, yt + 20 + DY * .2, 0, 1);
                double yg = yt + ht - 21; var a = Text(k, 0, yg, "font-size:13.5px;line-height:17px;" + SCHMAL, q.Max + "°"); var b = Text(k, 0, yg, "font-size:13.5px;line-height:17px;" + SCHMAL, q.Min + "°", "t2"); double br = a.Textbreite + 7 + b.Textbreite; a.Links = m - br / 2; b.Links = a.Links + a.Textbreite + 7;
            }
        }

        // ==================== Wechsel ====================
        /// <summary>Wohin ein Klick auf Karte, Ring, Uhr und Geräusch führt.</summary>
        void Ziele(string z)
        {
            bool s = z == "start"; kG.Geh = !s ? "start" : Isl.Wahl.KartenSeite(D);
            rG.Geh = s ? "s:battery" : null; lG.Geh = s ? "s:sound" : null; zG.Geh = s ? "s:calendar" : null; tG.Geh = bG.Geh = z == "wetter" ? null : "wetter"; rG.Griff = new Rect(0, 0, 100, 100);
        }
        /// <summary>Von wo aus sich eine Seite öffnet: aus ihrer Kachel, aus dem Wetterband oder aus dem Instrument.</summary>
        Point Ursprung(string von, string nach)
        {
            string a = von == "start" ? nach : nach == "start" ? von : null; if (a == "wetter" || nach == "wetter") return new Point(322 + DX, 76); int i = a != null ? D.Kacheln.FindIndex(q => q.Geh == a) : -1; return i >= 0 && i < 8 ? new Point(47 + i * Kachelschritt, 210 + DY) : new Point(BB - 74, 74);
        }
        bool EigenAuf => Baukasten.Eigen(Isl, "auf");
        public override bool Wechsel(Box alt, Box neuB, string za, string zn)
        {
            bool von = Gross(za), zu = Gross(zn), offen = torR >= OFFEN; double tempo = Isl.Wahl.Auf.Tempo; var a = BlattVon(alt); var n = BlattVon(neuB); bool eigen = a.Eigen; a.Lauf?.Stopp(); double a0 = alt.K.Deck; void Fertig() { Isl.Entferne(alt); seiten.Remove(a); }
            if (Isl.Ruhig) { Isl.Lauf(.12, q => alt.K.Deck = a0 * (1 - q), null, 0, Fertig); n.B.K.Deck = 0; Isl.Lauf(.2, q => n.B.K.Deck = q, null, .08); return true; }
            if (von && !zu && !eigen) { a.Weg = true; Isl.Lauf(.25 / tempo, q => alt.K.Deck = a0 * (1 - S(q, .55, 1)), null, 0, Fertig); }         // die Seite zieht sich mit dem Blau in den Tropfen zurück
            else if (von && zu && offen && !eigen && zn == "start")        // zurück zur Übersicht: die Seite schrumpft in ihre Kachel
            {
                var o = Ursprung(za, zn); a.Eigen = true; Isl.Inhalt.Dazu(alt.K); Isl.Lauf(.3 / tempo, q => { Kreisloch(a, 420 * (1 - R.Sinus(q)), o.X, o.Y); alt.K.Deck = a0 * (1 - S(q, .45, .95)); }, null, 0, Fertig);
                neuB.K.Deck = 0; seiten.Add(n); n.Lauf = Isl.Lauf(.26 / tempo, q => n.B.K.Deck = q, null, .1 / tempo); return true;
            }
            else { var weg = new RectangleGeometry(); if (!von) alt.K.Schnitt = weg; Isl.Lauf(.12, q => { alt.K.Deck = a0 * (1 - q); if (!von) weg.Rect = new Rect(0, -20, Math.Max(0, alt.M.W * (1 - q)), alt.M.H + 40); }, null, 0, Fertig); }
            if (!zu) return true; seiten.Add(n); if (!von || !offen) return true;
            // hinein: der neue Inhalt wächst als Welle aus Kachel, Band oder Instrument
            var u = Ursprung(za, zn); double dauer = .46 / tempo; n.Eigen = true; Kreisloch(n, 0, u.X, u.Y); n.Lauf = Isl.Lauf(dauer, q => Kreisloch(n, 470 * R.Aus(q), u.X, u.Y), null, .07, () => { n.Eigen = false; n.B.K.Schnitt = null; });
            Wellen(ueber, () => u, 470, dauer, Isl.Pinsel(Baukasten.FarbenVon(Isl, "auf").A), .07, 1, staerke: .9); return true;
        }
        public override void Uebergang(string alt, string z)
        {
            var m = Isl.Box.M; var seite = Isl.Box.Seite; bool sofort = alt == null || Isl.W.V == m.W && Isl.H.V == m.H && Isl.W.G == 0 && Mass(Isl, alt).W != m.W, von = Gross(alt), zu = Gross(z), eigenAuf = EigenAuf, ruhe = z == "ruhe", wach = !ruhe && z != "warten"; Point O() => new Point(Isl.W.V / 2 + tKarte.X.V, tKarte.Y.V);
            if (alt == "wetter") { zeiger.Ziel(1); grad.Ziel(WGrad); Stimme(WCode); } blatt = BlattVon(Isl.Box); if (sofort && zu && !seiten.Contains(blatt)) seiten.Add(blatt); if (!eigenAuf || Isl.Ruhig) seiten.Clear();
            Richte(z, sofort); ZeigeGesicht(z, seite, sofort); Ziele(z);
            if (zu)
            {
                bool art = Insel.Art(z) == "seite"; kamera.Ziel(z == "wetter" ? 1 : z == "start" ? 0 : 1.5); turmA.Ziel(art && seite?.Bloecke.Any(b => b is Knoepfe) == true ? 0 : 1); schleierA.Ziel(z == "start" ? .4 : z == "wetter" ? .55 : M(.42, .72, S(unten, 160, 260))); if (!von) foreach (var q in new[] { kamera, turmA, schleierA }) q.Setze(q.Z);
            }
            puls.Ziel(z == "warten" ? 1 : 0); laerm.Ziel(z is "musik" or "musikm" && D.Musik?.Spielt == true ? 1 : 0); sensor = null;
            // Laden: der Ring füllt sich von null im Kreis und blinkt kurz auf
            ladeLauf?.Stopp(); ladeLauf = null; ladeBlitz = 0; bool la = z == "laden" && D.Laden.Akku; lade.Ziel(la ? 1 : 0); akku.Setze(D.Akku / 100.0);
            if (la && !sofort) ladeLauf = Isl.Lauf(.8, q => akku.Setze(D.Akku / 100.0 * R.Weich(q)), null, 0, () => ladeLauf = Isl.Lauf(.55, q => ladeBlitz = q < 1 ? Math.Max(.001, q) : 0, null, 0, () => ladeLauf = null));
            if (sofort) { torLauf?.Stopp(); torR = zu ? OFFEN : 0; torSaum = 0; landDa = 1; front = null; frontLauf?.Stopp(); foreach (var e in einlagen) e.V = e.Alt = e.Ziel = wach ? 1 : 0; neu = true; return; }
            var (ha, _) = Baukasten.FarbenVon(Isl, "hinweis"); var wh = Isl.Wahl.Hinweis; double tempo = wh.Tempo; bool eigenHin = Baukasten.Eigen(Isl, "hinweis") && !Isl.Ruhig, hin = z == "hinweis" || z == "warten"; Color ca = Farben.Lies(ha), cb = wh.B != null ? Farben.Lies(wh.B) : fwarn; int zahl = Pro ? 1 : (int)Math.Round(K(3 * wh.Menge, 1, 6));
            if (zu && !von) { if (eigenAuf && !Isl.Ruhig) Oeffne(); else Blende(true); return; }
            if (von && !zu)
            {
                Action danach = !wach ? null : () => { foreach (var e in einlagen) e.V = 0; Schalte(1, O, .4); }; if (eigenAuf && !Isl.Ruhig) Schliesse(danach); else Blende(false, danach);
                if (eigenHin && hin) sensor = new Sensor { Ab = Isl.T + .3, Takt = 1.5 / tempo, A = .9, Farbe = z == "warten" ? cb : ca, Bis = z == "warten" ? (double?)null : 1.4 }; return;
            }
            if (von && zu) return;
            if (hin && !eigenHin) { Schalte(z == "hinweis" ? 1 : 0, O, .36, weit: 380); return; }
            if (z == "hinweis") { Schalte(1, O, .5 / tempo, .06, weit: 350, funkeln: true); Wellen(wellenBlatt, O, 380, .95 / tempo, new SolidColorBrush(ca), .04, zahl, .15 / tempo, Je(1, .5)); sensor = new Sensor { Ab = Isl.T, Takt = .8 / tempo, A = 1, Farbe = ca, Bis = 1.5 }; zuck = Isl.T; }
            else if (z == "warten") { Schalte(0, O, .4 / tempo, weit: 380); Wellen(wellenBlatt, O, 400, 1.1 / tempo, new SolidColorBrush(cb), .04, zahl, .2 / tempo, Je(1, .5)); sensor = new Sensor { Ab = Isl.T, Takt = 1.9 / tempo, A = .95, Farbe = cb }; }
            else if (ruhe) Schalte(0, O, .3, rein: true, weit: 330); else Schalte(1, O, .36, weit: 360);
        }
        /// <summary>Einstellung im laufenden Betrieb geändert: Karte blendet um, Welt überblendet Landschaft, Merkmal und Gelände.</summary>
        public override void Gewaehlt(string was)
        {
            string z = Isl.Zustand; if (was == "karte") { ZeigeGesicht(z, Isl.Box?.Seite, false); Richte(z, false); Ziele(z); }
            if (merkmalKey == Welt) return; NeueLandschaft(); BaueMerkmal(); BaueStaub(); merkmalLauf?.Stopp(); merkmalLauf = Isl.Lauf(.35, q => merkmalG.Deck = q);
            gelaendeLauf?.Stopp(); double a0 = kFade; gelaendeLauf = Isl.Lauf(.16, q => kFade = a0 * (1 - q), null, 0, () => { kLand.Innen(Gelaende(Welt)); gelaendeLauf = Isl.Lauf(.24, q => kFade = q); }); ZeigeGesicht(z, Isl.Box?.Seite, false);
        }
        bool warAkku = true, warWetter = true, warTag;
        /// <summary>Uhr, Akku, Wetter und Termine nachziehen, ohne dass etwas zappelt.</summary>
        public override void Frisch()
        {
            if (Isl.NurKreis) return; string z = Isl.Zustand; zText.Text = D.Zeit; PunkteNeu(); BandNeu(); tUnten.Text = WSpanne; if (ladeLauf == null) akku.Ziel(D.Akku / 100.0);
            if (zeiger.Z == 1) { grad.Ziel(WGrad); Stimme(WCode); } laerm.Ziel(z is "musik" or "musikm" && D.Musik?.Spielt == true ? 1 : 0); lade.Ziel(z == "laden" && D.Laden.Akku ? 1 : 0);
            if (warAkku != D.HatAkku || warWetter != HatWetter || warTag != HatTag || z == "laden" || z == "hinweis" || z == "warten") { warAkku = D.HatAkku; warWetter = HatWetter; warTag = HatTag; Richte(z, false); Ziele(z); } ZeigeGesicht(z, Isl.Box?.Seite, false); neu = true;
        }

        // ==================== Jedes Bild ====================
        double bW, bH, bR, bK, bKx, altPuls = -1;
        public override void Bild(double w, double h, double r)
        {
            double kx = w / 2 + tKarte.X.V, ky = tKarte.Y.V, kd = tKarte.D.V;
            if (neu || !Nah(bW, w, .04) || !Nah(bH, h, .04) || !Nah(bR, r, .04) || !Nah(bK, kd, .04) || !Nah(bKx, kx - w / 2, .04))
            {
                bW = w; bH = h; bR = r; bK = kd; bKx = kx - w / 2; steinK.B = Math.Max(0, w); steinK.H = Math.Max(0, h); double si = Math.Sin(168 * P / 180), co = -Math.Cos(168 * P / 180), l = (w * si + h * co) / 2; steinB.StartPoint = new Point(w / 2 - si * l, h / 2 - co * l); steinB.EndPoint = new Point(w / 2 + si * l, h / 2 + co * l); gravur.Lage(w / 2, 0);
                var weg = Tafelweg(w, h, r, 3.5); nut.D = weg.Ganz(); kante.D = Tafelweg(w, h, r, .5).Ganz(); for (int i = 0; i < stuecke.Count; i++) { var (e, a, b) = stuecke[i]; e.D = weg.Stueck(a * weg.U, a == b ? a * weg.U + .03 : b * weg.U); stueckOrt[i] = weg.Punkt((a + b) / 2 * weg.U); }
                foreach (var e in new[] { schatten, scheinT[0], scheinT[1] }) { e.X = e.Y = .5; e.B = Math.Max(0, w - 1); e.H = Math.Max(0, h - 1); e.Rund = r; } foreach (var e in new[] { schattenK, scheinK[0], scheinK[1] }) { e.X = kx - kd / 2 + 1; e.Y = ky - kd / 2 + 1; e.B = e.H = Math.Max(0, kd - 2); e.Rund = kd / 2; }
            }
            // Front der Umschaltung
            var f = front; if (f != null)
            {
                var o = f.Ort(); foreach (var e in einlagen) { var p = e.Ort(w, h); double d = Math.Sqrt((p.X - o.X) * (p.X - o.X) + (p.Y - o.Y) * (p.Y - o.Y)); e.V = M(e.Alt, e.Ziel, K((f.Rein ? d - f.R : f.R - d) / 16)); }
                if (f.Funkeln && !f.Rein) foreach (var (e, x, y) in sterne) e.Deck = .75 * K(1 - Math.Abs(f.R - 40 - Math.Sqrt((x + w / 2 - o.X) * (x + w / 2 - o.X) + (y - o.Y) * (y - o.Y))) / 70);
            }
            else if (funkelt) foreach (var (e, _, _) in sterne) e.Deck = 0; funkelt = f != null && f.Funkeln;
            double pu = puls.V, pw = fwarn == fo ? 0 : Math.Round(K(pu) * 20) / 20; bool frisch = neu || altPuls != pw; if (f != null || frisch) { altPuls = pw; var ruhe = Mische(fo, fwarn, pw); foreach (var e in einlagen) { double v = Math.Round(e.V * 40) / 40; if (e.Gemalt != v || frisch) { e.Gemalt = v; e.Male(Mische(ruhe, fb, v)); } } }
            rille.Deck = M(1, .5 + .5 * Math.Sin(Isl.T * 4.2 + 1), pu); double zu = Isl.T - zuck; schein[0].Deck = pu * (.32 + .34 * (.5 + .5 * Math.Sin(Isl.T * 4.2 + 1))); schein[1].Deck = Math.Max(0, .75 * S(zu, .05, .3) * (1 - S(zu, .7, 1.9)));
            merkmal?.Invoke(Isl.T, w); merkmalOben.Lage(w / 2, 0, 0, 1, 1.4); merkmalUnten.Lage(w / 2, h, 0, 1, 1.4); MaleStaub(w, h); MaleRing(w); MaleZeit(w); MaleBand(w); MaleTag(w); MaleLaut(w); MaleTemp(w); MaleKarte(w); MaleTor(w, h); neu = false;
        }
        bool funkelt;

        // ==================== Kreise: kleine Schreine. Eine Scheibe wie die Karte, die Tafel fährt zur Seite aus ====================

        // ==================== Katzenplatz neben der Seite: eine kleine Steintafel ====================
        public override void Nebenform(Kn k, double w, double h, double r)
        {
            string blau = F("b"); Brush stein = Isl.Linear(null, .2, 0, .7, 1, false, (0, F("s1"), 1), (.5, F("s2"), 1), (1, F("s3"), 1)); double i = 6, rr = Math.Max(4, r - i); k.Attr("font-family", SCHRIFT);
            Isl.Svg("rect", k, "x", .5, "y", .5, "width", w - 1, "height", h - 1, "rx", r, "stroke", F("kante"), "stroke-width", 1).Fuell = stein;
            // Fenster in die Landschaft der Welt: Himmel, zwei Hügel, Halme am Boden
            var bild = Isl.G(k); bild.Schnitt = Weg.Rund(w, h, r, i).Geo(); Isl.Svg("rect", bild, "width", w, "height", h).Fuell = Isl.Linear(null, 0, 0, 0, 1, false, (0, F("h1"), 1), (.6, F("h2"), 1), (1, F("h3"), 1));
            Isl.Svg("path", bild, "d", new Weg().M(0, h * .62).L(w * .2, h * .5).L(w * .34, h * .57).L(w * .56, h * .42).L(w * .8, h * .55).L(w, h * .5).V(h).H(0).Z(), "fill", F("fern"), "stroke", F("strichT"), "stroke-width", 1); Isl.Svg("path", bild, "d", new Weg().M(0, h * .74).Q(w * .3, h * .62, w * .6, h * .7).Q(w * .85, h * .76, w, h * .68).V(h).H(0).Z(), "fill", F("mitte"), "stroke", F("strichT"), "stroke-width", 1);
            var z = R.Zufall(23); string art = HalmArt(Welt); for (int n = 0; n < 5; n++) Isl.Svg("path", bild, "d", Halm(art, z, 0), "fill", F(n % 2 == 1 ? "gras" : "gras2")).Lage(4 + n * (w - 8) / 4, h - i + 2, 0, .62);
            Isl.Svg("rect", bild, "width", w, "height", h, "fill", F("feld"), "opacity", .34); Isl.Svg("path", k, "d", Weg.Rund(w, h, r, i), "fill", "none", "stroke", F("rand"), "stroke-width", 1);
            // Leuchtende Rille mit wenigen Stücken, unten in der zweiten Farbe
            var g = Isl.G(k); g.Attr("fill", "none").Attr("stroke-linecap", "round"); Isl.Svg("path", g, "d", Weg.Rund(w, h, r, 3.2), "stroke", F("rille"), "stroke-width", 2.6, "opacity", .8); var u = Tafelweg(w, h, r, 3.2); var a = Isl.G(g); a.Schein(Isl.Pinsel(blau), 2); foreach (var (von, bis) in RILLE) { double m = (von + bis) / 2; Isl.Svg("path", a, "d", u.Stueck(von * u.U, bis * u.U + (von == bis ? .03 : 0)), "stroke-width", von == bis ? 2.6 : 1.5, "stroke", m > .44 && m < .56 ? F("o") : blau); }
        }

        public override void BaueKreis() { Verlaeufe(); gebaut = true; }
        public override void Kreis(Kreis k)
        {
            var d = k.D; var h = k.El; h.Griff = new Rect(0, 0, 36, 36); var tafel = Isl.Svg("path", h, "stroke", F("rand"), "stroke-width", 1); tafel.Fuell = Isl.Linear("bw-kt", .3, 0, .7, 1, false, (0, F("s1"), 1), (1, F("s3"), 1)); var texte = Isl.G(h); var schnitt = new RectangleGeometry(); texte.Schnitt = schnitt;
            var ta = Isl.El("left:43px;top:4px;line-height:28px;font-size:13px;white-space:nowrap;color:" + F("t"), texte, ""); var tb = Isl.El("left:43px;top:4px;line-height:28px;font-size:12px;white-space:nowrap;color:" + F("t2"), texte, "");
            var s = Isl.G(h); var scheibe = Isl.Svg("circle", s, "cx", 18, "cy", 18, "r", 18, "fill", "url(#bw-stein)"); scheibe.Schein(Isl.Pinsel("rgba(4,10,16,.45)"), 4, 0, 2); Isl.Svg("circle", s, "cx", 18, "cy", 18, "r", 17.5, "fill", "none", "stroke", F("kante"), "stroke-width", 1); Isl.Svg("circle", s, "cx", 18, "cy", 18, "r", 14.6, "fill", F("tief"));
            var spur = Isl.Svg("circle", s, "cx", 18, "cy", 18, "r", 13.9, "fill", "none", "stroke-width", Je(2.4, 1.2)); var voll = Isl.Svg("path", s, "fill", "none", "stroke-width", Je(2.6, 1.6)); var punkt = Isl.Svg("circle", s, "r", Je(2.5, 1.6), "fill", F("t")); var bild = Isl.Svg("circle", s, "cx", 18, "cy", 18, "r", 11.6); Kn rune = null;
            string sig = null, worte = null; double war = -1, br = -1; k.Bild = zeit =>
            {
                var hin = d.Hinweis; var bi = hin?.Bild ?? d.Bild; string z = hin?.Z ?? d.Z, neuSig = z + (bi?.GetHashCode() ?? 0); if (neuSig != sig) { sig = neuSig; rune?.Fort(); rune = null; bild.An = bi != null; bild.Bild = bi; if (bi == null && hin == null && d.Zahl != null) { rune = Isl.El("left:4px;top:9px;width:28px;text-align:center;line-height:18px;font-weight:600;white-space:nowrap;font-size:" + (d.Zahl.Length > 2 ? "11px" : "14px") + ";color:" + F("t"), s, d.Zahl); if (d.Symbol is Color sy) rune.Farbe = new SolidColorBrush(sy); } else if (bi == null) rune = Rune(s, z == "uhr" ? "sanduhr" : z, 15, 10.5, 10.5, "zeichen", 2); }
                // Text: Name und Wert; bei einem Hinweis, wer und was
                string a = hin != null ? hin.Wer : d.Text, b = hin != null ? hin.Text : d.Name; if (a + "\n" + b != worte)
                {
                    worte = a + "\n" + b; bool vorn = hin != null || d.Art != "claude"; double max = d.Platz - 20; tb.Text = b ?? ""; Kuerze(ta, a ?? "", hin != null ? max - 6 - Math.Min(tb.Textbreite, max * .45) : 110); double ba = ta.Textbreite; Kuerze(tb, b ?? "", Math.Max(20, max - 24 - ba)); double bb = tb.Textbreite, luft = ba > 0 && bb > 0 ? 6 : 0;
                    ta.Links = vorn ? 43 : 43 + bb + luft; tb.Links = vorn ? 43 + ba + luft : 43; k.Weit = K(Math.Ceiling(ba + bb + luft) + 18, 40, d.Platz); br = -1;
                }
                double wert = d.Wert ?? 1, puls = .5 + .5 * Math.Sin(zeit * 4.2); var ruhe = d.Warnt ? fwarn : fo; bool ring = d.Wert != null; voll.StrichFarbe(d.Warnt ? fwarn : fb); bool cd = d.Art == "countdown" && d.Hinweis == null; spur.StrichFarbe(!cd && (d.Warnt || ring) ? ruhe : fb); spur.Deck = cd ? .22 : d.Warnt && !ring ? .55 + .45 * puls : 1; voll.An = punkt.An = ring;
                if (ring && war != wert) { war = wert; voll.D = Bogen(18, 18, 13.9, K(wert)); double w = (K(wert) * 360 - 90) * P / 180; punkt.Cx = 18 + Math.Cos(w) * 13.9; punkt.Cy = 18 + Math.Sin(w) * 13.9; } punkt.Deck = d.Art == "timer" ? 1 : .6 + .4 * Math.Sin(zeit * 2.6);
                double breit = (22 + k.Weit) * k.Auf.V; if (br == breit) return; br = breit; bool offen = breit >= 1; tafel.An = texte.An = offen; if (!offen) return; double x1 = 14 + breit - .5, r = Math.Min(9, breit / 2); tafel.D = new Weg().M(14, 4.5).L(x1 - r, 4.5).A(r, false, true, x1, 4.5 + r).L(x1, 31.5 - r).A(r, false, true, x1 - r, 31.5).L(14, 31.5).Z().Geo();
                schnitt.Rect = new Rect(14, 0, breit, 36); texte.Deck = S(k.Auf.V, .35, .85); h.Griff = new Rect(0, 0, 36 + k.Weit * k.Auf.V, 36);
            };
        }

        // ==================== Licht: Strom in Leiterbahnen. Stücke und Punkte gehen einzeln an und, von hinten nach vorne, einzeln aus ====================
        public override Lauf Licht(LichtWunsch q)
        {
            if (Isl.Wahl.Licht.Art != "spiel" || Isl.NurKreis) return null; Color ca = q.A, cb = Isl.Wahl.Licht.B != null ? q.B : q.A; double runden = 1.2, dauer = 1.65 / q.Tempo, nach = .62 * K(q.Menge, .5, 1.5) / q.Tempo, lang = q.Alt ? dauer + .4 : dauer + nach + .12, schweif = K(.52 * q.Menge, .2, .9); var r = R.Zufall(33);
            var g = Isl.G(Isl.LichtBlatt); g.Attr("fill", "none").Attr("stroke-linecap", "round"); var schein = new SolidColorBrush(ca); schein.Freeze(); g.Schein(schein, 4); double[] laengen = { .034, 0, .018, 0, 0, .046, 0 }; var marken = new List<(double S, double L, Kn E)>();
            for (double s = 0; s < runden;) { double l = laengen[marken.Count % 7]; var e = Isl.Svg("path", g, "stroke-width", l > 0 ? Je(2.4, 1.3) : Je(4, 1.8), "opacity", 0); marken.Add((s, l, e)); s += l + .0135 + r() * .003; }
            double aw = -1, ah = -1, ad = -1;
            return Isl.Lauf(lang, p =>
            {
                double t = p * lang, w = Isl.W.V, h = Isl.H.V, d = tKarte.D.V, kopf = runden * R.Sinus(t / dauer), hinten = q.Alt ? -1 : Math.Max(runden * R.Sinus((t - nach) / dauer), kopf - schweif); if (q.Alt) g.Deck = 1 - R.Weich(S(t, 1, lang));
                if (w != aw || h != ah || d != ad) { aw = w; ah = h; ad = d; var weg = UmrissMit(w, h, Isl.R_.V, w / 2 + tKarte.X.V, tKarte.Y.V, d / 2, 1.1); foreach (var (s, l, e) in marken) e.D = weg.Stueck(s * weg.U, s * weg.U + Math.Max(.03, l * weg.U)); }
                foreach (var (s, l, e) in marken) { double a = K((kopf - s) / .012) * (1 - K((hinten - s) / .02)); e.Deck = a; if (a > 0) e.StrichFarbe(Mische(Colors.White, l > 0 ? ca : cb, K((kopf - s - .01) / .09))); }
            }, null, 0, () => g.Fort());
        }
    }
}
