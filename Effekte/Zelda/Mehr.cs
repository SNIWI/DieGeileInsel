using System;
using System.Collections.Generic;
using System.Globalization;
using static System.Math;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    // Kleines Ausfalten beim Drüberfahren: Aus der kleinen Ansicht wird eine etwas größere mit mehr Angaben.
    // Die Daten sind für alle Designs gleich, gezeichnet wird je Spiel. Die gewohnte schwarze Island zeichnet sie in Fenster/Blick.cs.

    /// <summary>Eine Zeile mit Zeichen: A steht vorn (Uhrzeit, Prozent), B dahinter, C leise am Ende. Geh = Seite beim Antippen.</summary>
    public sealed class MehrZeile { public string A = "", B = "", C = "", Z = "kalender", Geh; }

    /// <summary>Was beim Drüberfahren dazukommt.</summary>
    public sealed class MehrDaten
    {
        /// <summary>1 = etwas mehr, 2 = mehr mit Knöpfen.</summary>
        public int Stufe = 1;
        /// <summary>Nur bei der Uhr: eine Zeile, bei Stufe 2 eine zweite.</summary>
        public MehrZeile Zeile, Zweite;
        /// <summary>Große Zahl vorn (Restzeit); leer = Titel steht vorn.</summary>
        public string Zahl = "";
        public string Titel = "", Text = "", Fuss = "";
        public string Z = "kreis"; public ImageSource Bild; public Color? Farbe;
        public double? Wert;
        /// <summary>Knöpfe der Stufe 2; ohne T nur das Zeichen.</summary>
        public List<Feld> Knoepfe = new List<Feld>();
        public string Stand => string.Join("·", Stufe, Zahl, Titel, Text, Fuss, Z, Wert?.ToString("0.000", CultureInfo.InvariantCulture), Zeile?.A, Zeile?.B, Zeile?.C, Zweite?.A, Zweite?.B, Zweite?.C, string.Join(",", Knoepfe.Select(k => k.Z + k.T)));

        /// <summary>So groß ist die Island ausgefaltet, in jedem Design.</summary>
        public static (double W, double H) Mass(bool musik, int stufe) => stufe == 2 ? (musik ? (320, 98) : (300, 94)) : (musik ? 300 : 264, 64);
        public static Mass Form(Insel isl, string z, double r) { var (w, h) = Mass(Insel.Art(z) == "musikm", isl.D.Mehr?.Stufe ?? 1); return new Mass(w, h, Math.Min(h / 2, r)); }
        /// <summary>Ist das ein ausgefalteter Zustand?</summary>
        public static bool Ist(string z) => z is "maus" or "musikm" or "mehr";
    }

    // ==================== Breath of the Wild ====================
    public sealed partial class Botw
    {
        Lagen MehrLage(string z, Func<double, double, Ort> karte)
        {
            bool zwei = D.Mehr?.Stufe == 2; var k = zwei ? karte(z == "musikm" ? 88 : 84, 5) : karte(56, 4);
            switch (z)
            {
                case "maus":
                    var l = zwei ? new Lagen { Karte = k, Zeit = new Ort { X = 14, Y = 21, S = 24 }, Ring = new Ort { X = 98, Y = 21, D = 30 }, Band = new Ort { X = 119, Y = 8, W = 86, H = 26, P = 26, S = 17 } }
                                 : new Lagen { Karte = k, Zeit = new Ort { X = 13, Y = 19, S = 20 }, Ring = new Ort { X = 84, Y = 19, D = 27 }, Band = new Ort { X = 104, Y = 6, W = 84, H = 26, P = 25, S = 17 } };
                    if (!D.HatAkku) { l.Band.X -= 32; l.Band.W += 32; } return l;
                case "musikm": return new Lagen { Karte = k, Laut = zwei ? new Ort { X = 188, Y = 21, W = 68, H = 24 } : new Ort { X = 192, Y = 20, W = 78, H = 24 } };
                default: return new Lagen { Karte = k };
            }
        }
        /// <summary>Rechte Kante des Platzes neben der Karte.</summary>
        double MehrRand(Box box, string z) => box.M.W - (D.Mehr?.Stufe == 2 ? 5 + (z == "musikm" ? 88 : 84) : 60) - 8;

        Action<double> MehrReihe(Box box, double x, double y, double bis, MehrZeile q, bool lang, double v)
        {
            const double px = 12.5; const string stil = "font-size:12.5px;line-height:16px;"; string vorn = lang && q.B != "" ? q.A + "  " + q.B : q.A, leise = lang ? q.C : q.B; double cb = lang ? Breit(Isl, stil + SCHMAL, leise) + 8 : 0;
            var r = Rune(box.K, q.Z, px + 2, x, y + .5, "zeichen", 2); r.Deck = 0; var a = Schreib(box.K, vorn, stil + "font-weight:600;" + SCHMAL, x + px + 7, y, 16, Math.Max(30, bis - x - px - 7 - cb)); double x2 = x + px + 13 + a.Breite;
            var c = string.IsNullOrEmpty(leise) || bis - x2 < 20 ? null : Schreib(box.K, leise, stil + SCHMAL, x2, y, 16, bis - x2, "t2");
            if (q.Geh != null) { var e = Isl.El(I($"left:{x - 4}px;top:{y - 4}px;width:{bis - x + 6}px;height:24px"), box.K); e.Geh = q.Geh; }
            return t => { r.Deck = S(t, v, v + .14); a.Zeige(S(t, v, v + .24)); c?.Zeige(S(t, v + .06, v + .3)); };
        }
        Action<double> MehrKnoepfe(Box box, double x, double y, double bis, out double ende)
        {
            var l = new List<(Kn K, Kn R, Kn T, Feder U)>(); const string stil = "font-size:12px;line-height:24px;font-weight:600;white-space:nowrap;";
            foreach (var f in D.Mehr.Knoepfe)
            {
                bool wort = !string.IsNullOrEmpty(f.T); double b = wort ? Math.Round(Breit(Isl, stil + SCHMAL, f.T)) + 34 : 34; if (x + b > bis) break; var k = Isl.El(I($"left:{x}px;top:{y}px;width:{b}px;height:24px;border-radius:4px;"), box.K); k.RandDick = 1; k.Rand = Isl.Pinsel(F("rand")); k.Grund = Isl.Pinsel(F("feldT")); k.Klick = f.Tipp;
                var r = Rune(k, f.Z, 13, wort ? 9 : 10.5, 5.5, "t", 2); var t = wort ? Isl.El("left:26px;top:0px;" + stil + SCHMAL + "color:" + F("t"), k, f.T) : null; var u = Isl.Feder(0, .24, 1); k.Rein = () => u.Ziel(1); k.Raus = () => u.Ziel(0); l.Add((k, r, t, u)); x += b + 6;
            }
            ende = x; return t => { int i = 0; foreach (var (k, r, w, u) in l) { double q = R.Aus(S(t, .16 + i * .04, .36 + i++ * .04)); k.Deck = q; k.Lage(0, 6 * (1 - q)); var c = Mische(ft, fb, u.V); r.SchriftFarbe(c); w?.SchriftFarbe(c); k.Rand = u.V > .02 ? Isl.Pinsel(F("b")) : Isl.Pinsel(F("rand")); } };
        }
        void Mehr(Box box, string z)
        {
            var m = D.Mehr; if (m == null) return; bool zwei = m.Stufe == 2; double bis = MehrRand(box, z); var l = new List<Action<double>>();
            void Wort(string s, string stil, double x, double y, double hoch, double max, double v, string farbe = "t") { if (string.IsNullOrEmpty(s) || max < 12) return; var q = Schreib(box.K, s, stil, x, y, hoch, max, farbe); l.Add(t => q.Zeige(S(t, v, v + .24))); }
            if (z == "maus")
            {
                if (m.Zeile != null) l.Add(MehrReihe(box, 13, zwei ? 45 : 40, bis, m.Zeile, zwei, .1)); if (zwei && m.Zweite != null) l.Add(MehrReihe(box, 13, 67, bis, m.Zweite, false, .17));
                if (!HatWetter) Wort(KurzDatum, "font-size:13px;line-height:16px;" + SCHMAL, (D.HatAkku ? 104 : 72) + (zwei ? 14 : 0), zwei ? 13 : 11, 16, bis - (D.HatAkku ? 104 : 72), .05, "t2");
            }
            else if (z == "musikm")
            {
                var q = D.Musik; double x = zwei ? 214 : 226, my = zwei ? 52.5 : 51.5; Wort(q?.Titel ?? "Keine Musik", "font-size:14.5px;line-height:17.5px;font-weight:600", 14, string.IsNullOrEmpty(q?.Wer) ? 14 : 7, 18, 132, .08); Wort(q?.Wer, "font-size:12px;line-height:15px;" + SCHMAL, 14, 24, 15, 132, .14, "t2");
                if (q != null && q.Laenge != "")
                {
                    const string st = "font-size:11.5px;line-height:14px;" + SCHMAL; double zb = Breit(Isl, st, q.Zeit), rb = Breit(Isl, st, q.Rest); Wort(q.Zeit, st, 14, my - 7, 14, 60, .1); Wort(q.Rest, st, x - rb, my - 7, 14, 60, .2, "t2");
                    double x0 = 14 + zb + 9; var ba = Bahn(Isl.G(box.K), x0, my, Math.Max(20, x - rb - 9 - x0), false, 4); l.Add(t => ba.Male(K(q.Pos) * R.Aus(S(t, .12, .4))));
                }
                if (zwei) l.Add(MehrKnoepfe(box, 14, 65, bis, out _));
            }
            else
            {
                double unten = zwei ? 47 : 46;
                if (m.Zahl != "")
                {
                    string gross = I($"font-size:{(zwei ? 28 : 25)}px;line-height:30px;font-weight:600;") + SCHMAL; double x = Math.Max(88, 14 + Breit(Isl, gross, m.Zahl) + 12); Wort(m.Zahl, gross, 14, 6, 30, 130, .06); Wort(m.Titel, "font-size:13px;line-height:16px;font-weight:600", x, string.IsNullOrEmpty(m.Text) ? 13 : 7, 16, bis - x, .1); Wort(m.Text, "font-size:11.5px;line-height:14px;" + SCHMAL, x, 22, 14, bis - x, .14, "t2");
                    if (m.Fuss != "") l.Add(MehrReihe(box, 13, zwei ? 42 : 40, bis, new MehrZeile { A = m.Fuss, Z = "uhr" }, false, .12));
                }
                else
                {
                    bool dritte = m.Wert != null || m.Fuss != "" && !zwei; double y = dritte || zwei ? 6 : 13; Wort(m.Titel, "font-size:14px;line-height:17px;font-weight:600", 14, y, 17, bis - 14, .08); Wort(m.Text, "font-size:12px;line-height:15px;" + SCHMAL, 14, y + 17, 15, bis - 14, .14, "t2");
                    if (m.Wert is double w) { var ba = Bahn(Isl.G(box.K), 16, unten + 3, bis - 20, false, 4); l.Add(t => ba.Male(K(w) * R.Aus(S(t, .12, .4)))); } else if (dritte) Wort(m.Fuss, "font-size:11.5px;line-height:14px;" + SCHMAL, 14, 41, 14, bis - 14, .2, "t2");
                }
                if (zwei) { double y = m.Zahl != "" || m.Wert != null ? 63 : 52; l.Add(MehrKnoepfe(box, 13, y, bis, out double ende)); if (m.Zahl == "" && m.Fuss != "") Wort(m.Fuss, "font-size:12px;line-height:24px;" + SCHMAL, ende + 4, y, 24, bis - ende - 4, .22, "t2"); }
            }
            box.Bei(t => { foreach (var f in l) f(t); });
        }
    }

    // ==================== Tears of the Kingdom ====================
    public partial class Totk
    {
        Lagen MehrLagen(string z, bool ak, bool we)
        {
            bool zwei = D.Mehr?.Stufe == 2; var m = MehrDaten.Form(Isl, z, 25);
            var l = new Lagen { W = m.W, H = m.H, R = m.R, Karte = zwei ? z == "musikm" ? A(271, 49, 43) : A(253, 47, 41) : z == "musikm" ? A(267, 32, 27) : A(231, 32, 27) };
            if (z == "maus") { l.Zeit = zwei ? A(16, 9, 23) : A(15, 7, 19); if (ak) l.Zellen = zwei ? A(96, 11, .72) : A(80, 8.5, .6); if (we) l.Band = zwei ? A(14, 60, 190, 25, 27, 18, 17) : A(13, 33, 182, 23, 25, 16, 16); }
            else if (z == "musikm" && ak) l.Zellen = zwei ? A(154, 12, .86) : A(172, 10, .86);
            return l;
        }
        internal virtual double MehrRand(Bx b, string z) { bool zwei = D.Mehr?.Stufe == 2; return b.B.M.W - (zwei ? (z == "musikm" ? 92 : 88) : 60) - 8; }
        /// <summary>Zeichen, fetter und leiser Teil nebeneinander.</summary>
        void MehrReihe(Bx b, double x, double y, double bis, string z, string fett, string leise, double warte, string geh = null)
        {
            var e = Isl.El(I($"left:{x}px;top:{y}px;width:{bis - x}px;height:18px"), b.K); Zeichne(e, z, 7, 8, 14, "o", 2.4); var a = Wort(e, 20, 0, fett, 12.5, "w", TEXT + FETT, Math.Max(24, bis - x - 20)); double x2 = 20 + Min(a.Textbreite, bis - x - 20) + 6;
            if (!string.IsNullOrEmpty(leise) && bis - x - x2 > 16) Wort(e, x2, 0, leise, 12.5, "t2", TEXT, bis - x - x2); if (geh != null) e.Geh = geh; Stueck_(b, warte, Sanft(e, 5));
        }
        double MehrKnoepfe(Bx b, double x, double y, double bis)
        {
            int i = 0; foreach (var f in D.Mehr.Knoepfe)
            {
                bool wort = !string.IsNullOrEmpty(f.T); double br = wort ? Round(Isl.El("font-size:12px;" + TEXT + FETT, null, f.T).Textbreite) + 36 : 34; if (x + br > bis) break; var e = Isl.El(I($"left:{x}px;top:{y}px;width:{br}px;height:24px;border-radius:12px"), b.K); e.Klick = f.Tipp; var u = Dauer(b, "mehr" + i, 0, .24, 1);
                var hof = Hofbei(e, q => Hof(Fl(q, Flaechenform(0, 0, br, 24, 12), "g"), 6)); Fl(e, Flaechenform(.5, .5, br - .5, 23.5, 12), "kapsel"); Li(e, Flaechenform(.5, .5, br - .5, 23.5, 12), "ra", 1); Zeichne(e, f.Z, wort ? 16 : br / 2, 12, 13, "g", 2.4); if (wort) Wort(e, 27, 4.5, f.T, 12, "w", TEXT + FETT);
                e.Rein = () => u.Ziel(1); e.Raus = () => u.Ziel(0); Stueck_(b, .16 + i * .04, Sanft(e, 7)); b.Immer.Add(t => hof(u.V * .8)); x += br + 6; i++;
            }
            return x;
        }
        void Mehr(Bx b, string z)
        {
            var m = D.Mehr; if (m == null) return; bool zwei = m.Stufe == 2, ak = D.HatAkku; double bis = MehrRand(b, z); void Zwei(double x, double y, double y2, string s, string t, double px, double p2, double max) { Text(b, x, Mittig(y, 40, px, t), s, px, "w", TEXT + FETT, .1, 5, max); if (!string.IsNullOrEmpty(t)) Text(b, x, y2, t, p2, "t2", TEXT, .14, 5, max); }
            if (z == "maus")
            {
                var q = m.Zeile; if (q == null) return; double x = ak ? 135 : 84; bool we = HatWetter(D);
                if (zwei) { MehrReihe(b, 16, 38, bis, q.Z, q.B == "" ? q.A : q.A + "  " + q.B, q.C, .12, q.Geh); if (!we && m.Zweite is MehrZeile p) MehrReihe(b, 16, 64, bis, p.Z, p.A, p.B, .17, p.Geh); }
                else if (we) { var e = Isl.El(I($"left:{x}px;top:3px;width:{bis - x}px;height:29px"), b.K); Wort(e, 0, 1.5, q.A, 12, "o", ZAHL + FETT, bis - x); Wort(e, 0, 15, q.B, 10.5, "t2", TEXT, bis - x); if (q.Geh != null) e.Geh = q.Geh; Stueck_(b, .12, Sanft(e, 5)); }
                else MehrReihe(b, 16, 37, bis, q.Z, q.A, q.B, .12, q.Geh);
                if (!we) Text(b, zwei ? x + 12 : x, zwei ? 13 : 9, D.Jetzt.ToString("ddd, d. MMM", CultureInfo.GetCultureInfo("de-DE")), 12, "t2", TEXT, .1, 4, bis - x);
            }
            else if (z == "musikm")
            {
                var q = D.Musik; double y = zwei ? 52 : 51, max = (ak ? (zwei ? 154 : 172) : bis) - 16 - 8; Zwei(16, 7, 24.5, q?.Titel ?? "Keine Musik", q?.Wer, 14.5, 12, max);
                if (q != null && q.Laenge != "")
                {
                    double Br(string s) => Isl.El("font-size:11.5px;" + ZAHL + FETT, null, s).Textbreite; double zb = Br(q.Zeit), rb = Br(q.Rest), re = zwei ? 212 : 226; Text(b, 16, y - 7, q.Zeit, 11.5, "g", ZAHL + FETT, .14, 5); Text(b, re - rb, y - 7, q.Rest, 11.5, "t2", ZAHL, .18, 5);
                    double x0 = 16 + zb + 9; var e = Isl.G(b.K); Energie(b, e, x0, y, Max(20, re - rb - 9 - x0), b.B, q.Pos, "g"); Stueck_(b, .08, Sanft(e, 0));
                }
                if (zwei) MehrKnoepfe(b, 15, 66, bis);
            }
            else
            {
                if (m.Zahl != "")
                {
                    double px = zwei ? 27 : 25, x = Max(90, 16 + Isl.El(I($"font-size:{px}px;") + ZAHL + FETT, null, m.Zahl).Textbreite + 12); Text(b, 16, 6, m.Zahl, px, "g", ZAHL + FETT, .08, 5); Text(b, x, string.IsNullOrEmpty(m.Text) ? 14 : 7, m.Titel, 13, "w", TEXT + FETT, .1, 5, bis - x); Text(b, x, 23, m.Text, 11.5, "t2", TEXT, .14, 5, bis - x);
                    if (m.Fuss != "") MehrReihe(b, 16, zwei ? 41 : 40, bis, "uhr", m.Fuss, "", .14);
                }
                else
                {
                    bool dritte = m.Wert != null || m.Fuss != "" && !zwei; double y = dritte || zwei ? 6 : 14; Text(b, 16, y, m.Titel, 14, "w", TEXT + FETT, .1, 5, bis - 16); Text(b, 16, y + 17.5, m.Text, 12, "t2", TEXT, .14, 5, bis - 16);
                    if (m.Wert is double w) { var e = Isl.G(b.K); Energie(b, e, 18, zwei ? 49 : 50, bis - 22, b.B, w, "g"); Stueck_(b, .08, Sanft(e, 0)); } else if (dritte) Text(b, 16, 41, m.Fuss, 11.5, "t2", TEXT, .18, 5, bis - 16);
                }
                if (zwei) { double y = m.Zahl != "" || m.Wert != null ? 63 : 54, x = MehrKnoepfe(b, 14, y, bis); if (m.Zahl == "" && m.Fuss != "" && bis - x > 30) Text(b, x + 4, y + 4, m.Fuss, 12, "t2", TEXT, .2, 5, bis - x - 4); }
            }
        }
    }

    // ==================== Twilight Princess ====================
    public sealed partial class Tp
    {
        static readonly double[] MZEIT = { 0, 18, 14, 0 }, MHERZ = { 60, 18, .6, 0 }, MZEICHEN = { -88, 23, 13, 0 }, MGRAD = { -60, 18, 11, 0 };
        /// <summary>zeit, herz, bogen, zeichen, grad wie in P. Der Himmelsbogen spannt sich bei der Uhr über die Mitte, sonst steht er links.</summary>
        double[][] MehrP(string a)
        {
            bool zwei = D.Mehr?.Stufe == 2;
            if (a == "maus") return zwei ? new[] { new[] { 0, 42.0, 28, 1 }, new[] { 106, 40, .86, 1 }, new[] { 0, 60, 64, 48, 6.6, 1 }, new[] { -120, 38.0, 26, 1 }, new[] { -90, 38.0, 18, 1 } }
                                         : new[] { new[] { 0, 27.0, 19, 1 }, new[] { 91, 25, .78, 1 }, new[] { 0, 38.5, 48, 31, 5, 1 }, new[] { -106, 24.0, 21, 1 }, new[] { -78, 24.0, 16, 1 } };
            return new[] { MZEIT, MHERZ, a == "musikm" ? zwei ? new[] { -116, 51.0, 27, 33, 6, 1 } : new[] { -115, 42, 23, 29, 5.4, 1 } : zwei ? new[] { -102, 60.0, 34, 42, 7, 1 } : new[] { -94, 42, 25, 29, 5.4, 1 }, MZEICHEN, MGRAD };
        }
        Info MehrInfo(string a)
        {
            if (a == "musikm") return new Info { Art = D.Musik != null && D.Musik.Laenge != "" ? "ranke" : "stein", Wert = D.Musik?.Pos ?? 0, Z = "Note", Seite = true };
            var m = D.Mehr; return new Info { Art = m?.Wert == null ? "stein" : m.Zahl != "" ? "licht" : "traenen", Wert = m?.Wert ?? .5, Z = m?.Z ?? "kreis", Seite = true };
        }
        const string MKNOPF = "M6,.8 H{0} C{1},4 {2},5 {3},6 V18 C{2},19 {1},20 {0},23.2 H6 C5,20 4,19 .8,18 V6 C4,5 5,4 6,.8 Z";
        double MehrKnoepfe(Fach b, double x, double y, double bis)
        {
            int i = 0; foreach (var f in D.Mehr.Knoepfe)
            {
                var e = Kasten(b.K, x, y, 34, 24); var gr = Gr(e); bool wort = !string.IsNullOrEmpty(f.T); double w = 36; if (wort) { var t = Txt(e, 24, 4.6, 200, f.T, 11.5, "text", false, null, 700); w = Math.Round(t.Textbreite) + 34; t.B = w - 26; }
                if (x + w > bis) { e.Fort(); break; } e.B = w; string d = string.Format(CultureInfo.InvariantCulture, MKNOPF, w - 6, w - 5, w - 4, w - .8); Pfad(gr, d, "fill", "url(#mulde)", "stroke", "url(#rand)", "stroke-width", 1.2); var hell = Pfad(gr, d, "fill", "var(--zw)", "opacity", 0); Strich(Ort(gr, wort ? 14 : w / 2, 12), f.Z, 13);
                e.Zeiger = true; Heiss(b, e, v => hell.Deck = v * .3, f.Tipp); Teil(b, e, .3 + i * .1, 1, 0, 5); x += w + 6; i++;
            }
            return x;
        }
        /// <summary>Ranke von x0 nach x1, bis zum Wert golden mit Lichtpunkt.</summary>
        void MehrRanke(Fach b, double x0, double x1, double y, double wert)
        {
            var pts = new List<Point>(); for (double x = x0; x <= x1; x += 4) pts.Add(new Point(x, y + Math.Sin((x - x0) * .075) * 1.8)); if (pts.Count < 3) return; var g = Gr(b.K); PfadG(g, new Ranke(pts, 1.1, 1).D(), "fill", "var(--linie)", "opacity", .45); var re = new Ranke(pts, 1.9, 1.7);
            var voll = PfadG(g, null, "fill", "url(#goldS)"); var k = Rund_(g, 0, 0, 3.2, "fill", "var(--zw)"); k.Schein(Isl.Palette["zw"], 3); Teil(b, g, .1, .8, 0, 0, 1, p => { double q = Math.Max(.01, R.Klemm(wert) * p); voll.D = re.D(q); var (x, yy, _) = re.Bei(q); k.Cx = x; k.Cy = yy; });
        }
        void Mehr_(Fach b, string a)
        {
            var m = D.Mehr; if (m == null) return; bool zwei = m.Stufe == 2; double W = b.B.M.W, c = W / 2;
            Kn T(double x, double y, double w, string s, double g, double von, string f = "text", bool kopf = false, string aus = null, int fett = 400) { if (string.IsNullOrEmpty(s) || w < 12) return null; return Teil(b, Kurz(Txt(b.K, x, y, w, s, g, f, kopf, aus, fett)), von, Math.Min(1, von + .7), 0, 4); }
            if (a == "maus")
            {
                Treffer(b, 10, 3, 70, 36, "wetter"); var z = m.Zeile;
                if (z != null) { var e = T(c - 122, zwei ? 68 : 40.5, 244, zwei ? z.A + "  " + z.B + (z.C != "" ? ", " + z.C : "") : z.A + "  " + z.B, zwei ? 13 : 12, .25, "text", false, "center"); if (e != null && z.Geh != null) e.Geh = z.Geh; }
                if (zwei) { if (D.Wetter != null) T(c - 147, 53, 84, D.Wetter.Min + "° bis " + D.Wetter.Max + "°", 10.5, .35, "text2", false, "center"); if (D.HatAkku) T(c + 65, 53, 82, D.AkkuRest != "" ? D.AkkuRest : AkkuWort, 10.5, .35, "text2", false, "center"); }
                return;
            }
            if (a == "musikm")
            {
                var q = D.Musik; double x = zwei ? 80 : 68; bool zeit = q != null && q.Laenge != ""; T(x, zwei ? 9 : 6, W - x - 78, q?.Titel ?? "Keine Musik", 15.5, .1, "text", true, null, 700); T(x, zwei ? 28 : 24.5, W - x - 78, q?.Wer, 11.5, .2, "text2"); if (!zeit) { if (zwei) MehrKnoepfe(b, x, 64, W - 12); return; }
                T(W - 78, zwei ? 11 : 8, 62, q.Rest, 13, .2, "text", true, "right"); MehrRanke(b, x + 1, W - 18, zwei ? 53 : 50, q.Pos); if (zwei) { MehrKnoepfe(b, x, 64, W - 12); T(12, 70, 64, q.Zeit, 11, .3, "text2", false, "center"); } return;
            }
            double l = zwei ? 98 : 76, bis = W - 14;
            if (m.Zahl != "")
            {
                double px = zwei ? 27 : 24; var n = T(l, zwei ? 7 : 5, 130, m.Zahl, px, .1, "text", true); double x = Math.Max(l + 82, l + (n?.Textbreite ?? 0) + 12); T(x, (zwei ? 9 : 7) + (m.Text == "" ? 7 : 0), bis - x, m.Titel, 13.5, .2, "text", true, null, 700); T(x, zwei ? 25 : 22, bis - x, m.Text, 11, .25, "text2"); T(l, zwei ? 42 : 40, bis - l, m.Fuss, 12, .3);
            }
            else
            {
                bool dritte = m.Wert != null || m.Fuss != "" && !zwei; double y = dritte || zwei ? 6 : 13; if (zwei) y += 2; T(l, y, bis - l, m.Titel, 14.5, .1, "text", true, null, 700); T(l, y + 18, bis - l, m.Text, 11.5, .2, "text2");
                if (m.Wert is double w) MehrRanke(b, l + 1, W - 18, zwei ? 50 : 49, w); else if (dritte) T(l, 42, bis - l, m.Fuss, 11.5, .3, "text2");
            }
            if (zwei) { double y = m.Zahl != "" || m.Wert != null ? 62 : 54, x = MehrKnoepfe(b, l, y, bis); if (m.Zahl == "" && bis - x > 30) T(x + 4, y + 5, bis - x - 4, m.Fuss, 11, .4, "text2"); }
        }
    }
}
