using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using static System.Math;
using static DynamicIsland.Zelda.R;

namespace DynamicIsland.Zelda
{
    /// <summary>
    /// Tears of the Kingdom: Die Island ist die Anzeige des Purah Pads.
    /// Feste Teile (Karte, Wetterband, Uhrzeit, Energiezellen, Temperatur) gibt es genau einmal, sie wandern mit Federn von Zustand zu Zustand.
    /// Was ein Zustand nicht braucht, fährt unter die Karte und kommt von dort wieder heraus. Alle Lagen zählen ab der Mitte der Form.
    /// </summary>
    public partial class Totk : Spiel
    {
        const double PI = Math.PI;
        const string ZAHL = "font-family:Bahnschrift,'Segoe UI Variable Text','Segoe UI',sans-serif;", TEXT = "font-family:'Segoe UI Variable Text','Segoe UI',sans-serif;", FETT = "font-weight:600;";

        public override string Key => "himmel";
        public override Thickness Ueberstand => new Thickness(0);

        // ================= Farben =================
        static Dictionary<string, string> F(string s) => s.Split(' ').Select(q => q.Split(':')).ToDictionary(q => q[0], q => q[1]);
        static readonly Dictionary<string, string> HELL = F("g:#6BFFCF g2:#22B98C g3:#0E5B47 o:#F0C766 o2:#8A6B30 w:#FFFFFF t2:#C3D6CD s1:#22342C s2:#111E19 s3:#080F0C kapsel:#020504 nut:#040B09 k1:#1B5245 k2:#0A211B insel:#5E9C80 insel2:#2F6B56 blau:#58B4FF rot:#FF6B4A heiss:#E9FFF7 him:#17362D him2:#0F241E knopf:#6BFFCF knopfText:#04261B ra:#F0C766 ra2:#8A6B30 fein:#443A22 platte:#0C1713 stift:#04261B");
        static readonly Dictionary<string, string> DUNKEL = F("g:#6BFFCF g2:#6BFFCF g3:#0A3A2D o:#F0C766 o2:#7A5F2B w:#6BFFCF t2:#F0C766 s1:#000 s2:#000 s3:#000 kapsel:#000 nut:#000 k1:#000 k2:#000 insel:#000 insel2:#000 blau:#6BFFCF rot:#F0C766 heiss:#6BFFCF him:#000 him2:#000 knopf:#000 knopfText:#6BFFCF ra:#F0C766 ra2:#7A5F2B fein:#5C4A22 platte:#000 stift:#000");
        /// <summary>Welten: jede eine eigene Fassung in Farbe, Material, Landschaft und Karte.</summary>
        static readonly Dictionary<string, Dictionary<string, string>> WELT = new Dictionary<string, Dictionary<string, string>>
        {
            ["sky"] = new Dictionary<string, string>(),
            ["surface"] = F("s1:#33412A s2:#1A2415 s3:#0B1009 k1:#46683A k2:#15240F insel:#A3BC72 insel2:#5B7B3E him:#2C4423 him2:#1E2F1A ra:#D8C795 ra2:#7C6E48 fein:#423C28 platte:#121A0E t2:#D0D9C2 kapsel:#050803 nut:#080D06"),
            ["depths"] = F("g2:#D8903A g3:#5E3A14 heiss:#FFF6DE s1:#1E1620 s2:#0D090F s3:#040305 k1:#33202F k2:#0B0710 insel:#8A4A62 insel2:#46243A him:#24161F him2:#170F18 ra:#B98A58 ra2:#5E4334 fein:#33241F platte:#100B12 t2:#DCCDBF kapsel:#030204 nut:#070508 stift:#2A1700 knopfText:#2A1700"),
            ["thunder"] = F("g2:#3FA6D6 g3:#17435F heiss:#F2FBFF s1:#2B3247 s2:#151A2A s3:#080A13 k1:#34466F k2:#0E1526 insel:#7F97BF insel2:#3D5380 him:#232D4A him2:#181F35 ra:#B4C0DE ra2:#5A6688 fein:#333C55 platte:#10152A t2:#C6D0E4 kapsel:#03050B nut:#060912 stift:#04202E knopfText:#04202E")
        };
        string Welt => WELT.ContainsKey(Wahl.Welt ?? "") ? Wahl.Welt : "sky";

        internal virtual Dictionary<string, string> Werte()
        {
            var q = WeltFarben.Von(Key, Welt); string a = q.A, b = q.B; var z = new Dictionary<string, string>(Isl.Dunkel ? DUNKEL : HELL);
            if (!Isl.Dunkel) { foreach (var p in WELT[Welt]) z[p.Key] = p.Value; z["g"] = z["knopf"] = a; z["o"] = b; }
            else
            {
                foreach (var n in new[] { "g", "g2", "w", "blau", "heiss", "knopfText" }) z[n] = a; foreach (var n in new[] { "o", "t2", "rot", "ra" }) z[n] = b;
                z["g3"] = Farben.Mische("#000000", a, .24); z["ra2"] = Farben.Mische("#000000", b, .5); z["fein"] = Farben.Mische("#000000", b, .36);
            }
            if (Pro) Gedeckt(z);
            // Eigene Farben des Nutzers nur für eine Bewegung; ohne Wahl gelten die der Welt
            foreach (var (n, w) in new[] { ("hi", Wahl.Hinweis), ("au", Wahl.Auf), ("te", Wahl.Teilchen) }) { z[n + "-g"] = w.A ?? z["g"]; z[n + "-o"] = w.B ?? z["o"]; }
            return z;
        }
        bool gefaerbt; Lauf farbLauf;
        /// <summary>Farben der Welt oder Dark Mode; im Betrieb gleiten sie in 0,35 s hinüber.</summary>
        public override void Farbe()
        {
            var z = Werte(); farbLauf?.Stopp(); farbLauf = null;
            if (!gefaerbt) { Isl.Palette.Setze(z); gefaerbt = true; return; }
            var tausch = Isl.Palette.Tausch; if (z.All(p => { var c = Farben.Lies(p.Value); return Isl.Palette.Farbe(p.Key) == (tausch?.Invoke(c) ?? c); })) return;
            Isl.Palette.Ziele(z); farbLauf = Isl.Lauf(.35, Isl.Palette.Mische);
        }

        // ================= Kleine Helfer zum Zeichnen =================
        static string I(FormattableString s) => FormattableString.Invariant(s);
        /// <summary>Zwei Stellen reichen: So ändert sich in Ruhe wirklich nichts mehr.</summary>
        static double F2(double v) => Round(v * 100) / 100;
        Brush Pi(string f) => f == null ? null : f[0] == '#' || f.StartsWith("url(") ? Isl.Pinsel(f) : Isl.Palette[f];
        /// <summary>Gefüllte Fläche.</summary>
        Kn Fl(Kn wo, Geometry d, string farbe, double deck = 1) { var k = Isl.Svg("path", wo); k.D = d; k.Fuell = Pi(farbe); if (deck < 1) k.Deck = deck; return k; }
        /// <summary>Linie ohne Füllung.</summary>
        Kn Li(Kn wo, Geometry d, string farbe, double dick, double deck = 1, bool rund = true) { var k = Isl.Svg("path", wo); k.D = d; k.Fuell = null; k.Strich = Pi(farbe); k.Dick = dick; if (rund) k.Attr("stroke-linecap", "round"); if (deck < 1) k.Deck = deck; return k; }
        Kn Kr(Kn wo, double x, double y, double r, string fuell, string strich = null, double dick = 1, double deck = 1) { var k = Isl.Svg("circle", wo); k.Cx = x; k.Cy = y; k.Rund = r; k.Fuell = Pi(fuell); if (strich != null) { k.Strich = Pi(strich); k.Dick = dick; } if (deck < 1) k.Deck = deck; return k; }
        Kn Re(Kn wo, double x, double y, double b, double h, double rund, string fuell, string strich = null, double dick = 1) { var k = Isl.Svg("rect", wo); k.X = x; k.Y = y; k.B = b; k.H = h; k.Rund = rund; k.Fuell = Pi(fuell); if (strich != null) { k.Strich = Pi(strich); k.Dick = dick; } return k; }
        Kn Rand_(Kn k, string farbe, double dick, double deck = 1) { k.Strich = Pi(farbe); k.Dick = dick; if (deck < 1) k.StrichDeck = deck; return k; }
        /// <summary>Lichthof wie drop-shadow(0 0 …px var(--…)).</summary>
        Kn Hof(Kn k, double weich, string farbe = "g") => k.Schein(Pi(farbe), Pro ? weich * .5 : weich);
        /// <summary>Text in SVG-Maßen (y = Grundlinie).</summary>
        Kn Tx(Kn wo, double x, double y, string s, double px, string farbe, string schrift = ZAHL, int fett = 600, string anker = "middle") { var k = Isl.Svg("text", wo, "x", x, "y", y, "text-anchor", anker, "style", schrift + I($"font-weight:{fett};font-size:{px}px")); k.Fuell = Pi(farbe); k.Text = s; return k; }
        /// <summary>Eine Zeile Text; breit > 0 kürzt mit „…“.</summary>
        Kn Wort(Kn wo, double x, double y, string s, double px, string farbe = "w", string mehr = "", double breit = 0, double hoch = 1.25)
        {
            var k = Isl.El(I($"left:{F2(x)}px;top:{F2(y)}px;font-size:{px}px;line-height:{hoch};white-space:nowrap;") + (breit > 0 ? I($"width:{F2(breit)}px;text-overflow:ellipsis;") : "") + Stil(mehr), wo, s); k.Farbe = Pi(farbe); return k;
        }
        /// <summary>Schriftart eines Worts; ein Schrein hat seine eigene.</summary>
        internal virtual string Stil(string mehr) => mehr.Contains("font-family") ? mehr : TEXT + mehr;
        /// <summary>Form von Platten, Knöpfen und Feldern: hier abgerundet, in den Schreinen aus Stein gehauen.</summary>
        internal virtual Weg Flaechenform(double x0, double y0, double x1, double y1, double r, Weg an = null) => Rechteck(x0, y0, x1, y1, r, an);
        /// <summary>Rechtsbündig an der Stelle rechts; nie breiter als höchstens.</summary>
        Kn WortR(Kn wo, double rechts, double y, string s, double px, string farbe, string mehr = "", double hoechstens = 0, double hoch = 1.25)
        {
            var k = Wort(wo, 0, y, s, px, farbe, mehr, 0, hoch); double b = k.Textbreite; if (hoechstens > 0 && b > hoechstens) { k.Attr("text-overflow", "ellipsis"); k.B = b = hoechstens; } k.Links = rechts - b; return k;
        }

        /// <summary>Weg einer Feder von 0 auf 1 als geschlossene Formel: gleiches t = gleiches Bild.</summary>
        double Federweg(double t, double antwort = .42, double daempf = .78)
        {
            if (t <= 0) return 0; if (Isl.Ruhig) daempf = Max(1, daempf); double o = 2 * PI / antwort; if (daempf >= 1) return 1 - Exp(-o * t) * (1 + o * t);
            double d = o * Sqrt(1 - daempf * daempf); return 1 - Exp(-daempf * o * t) * (Cos(d * t) + daempf * o / d * Sin(d * t));
        }

        // ================= Formen =================
        static readonly Dictionary<(double, double, double, double, double, double), Geometry> spiralen = new Dictionary<(double, double, double, double, double, double), Geometry>();
        static Geometry Spirale(double umdr, double r0, double r1, double dreh = 0, double hoch = 1, double mitte = 0)
        {
            var key = (umdr, r0, r1, dreh, hoch, mitte); if (spiralen.TryGetValue(key, out var fertig)) return fertig; if (spiralen.Count > 400) spiralen.Clear();
            int n = (int)Ceiling(umdr * 14); double s = umdr * 2 * PI / n; Point Ort(double i, double w = 1) { double p = Klemm(i / n), a = i * s + dreh, r = (r0 + (r1 - r0) * Pow(p, hoch)) * w; return new Point(mitte + Cos(a) * r, mitte + Sin(a) * r); }
            var o = Ort(0); var g = new Weg().M(o.X, o.Y); for (int i = 1; i <= n; i++) { var q = Ort(i - .5, 1 / Cos(s / 2)); var z = Ort(i); g.Q(q.X, q.Y, z.X, z.Y); }
            return spiralen[key] = g.Geo();
        }
        /// <summary>Kreisbogen um 0,0; Grad ab oben im Uhrzeigersinn.</summary>
        static Weg Bogen(double r, double von, double bis, Weg an = null) { double a = (von - 90) * GRAD, b = (bis - 90) * GRAD; return (an ?? new Weg()).M(Cos(a) * r, Sin(a) * r).A(r, bis - von > 180, true, Cos(b) * r, Sin(b) * r); }
        static Weg Speiche(double r0, double r1, double grad, Weg an = null) { double a = (grad - 90) * GRAD; return (an ?? new Weg()).M(Cos(a) * r0, Sin(a) * r0).L(Cos(a) * r1, Sin(a) * r1); }
        /// <summary>Ganzer Kreis, Start oben, im Uhrzeigersinn (für Ringe, die sich füllen).</summary>
        static Geometry Rundherum(double r) => new Weg().M(0, -r).A(r, false, true, 0, r).A(r, false, true, 0, -r).Geo();
        static Weg Rechteck(double x0, double y0, double x1, double y1, double r, Weg an = null)
        {
            r = Max(0, Min(r, Min((y1 - y0) / 2, (x1 - x0) / 2))); return (an ?? new Weg()).M(x0 + r, y0).L(x1 - r, y0).A(r, false, true, x1, y0 + r).L(x1, y1 - r).A(r, false, true, x1 - r, y1).L(x0 + r, y1).A(r, false, true, x0, y1 - r).L(x0, y0 + r).A(r, false, true, x0 + r, y0).Z();
        }
        /// <summary>Runder, unregelmäßiger Umriss (Höhenlinie, Insel von oben).</summary>
        static Geometry Fleck(double x, double y, double r, int saat, double wild = 1, double streck = 1)
        {
            var z = Zufall(saat); double a0 = z() * 6.3, a1 = z() * 6.3, a2 = z() * 6.3; const int n = 36; var p = new Point[n];
            for (int i = 0; i < n; i++) { double t = i / (double)n * 2 * PI, q = r * (1 + wild * (.13 * Sin(t + a0) + .11 * Sin(2 * t + a1) + .07 * Sin(3 * t + a2))); p[i] = new Point(x + Cos(t) * q * streck, y + Sin(t) * q / streck); }
            var v = p[n - 1]; var g = new Weg().M((v.X + p[0].X) / 2, (v.Y + p[0].Y) / 2); for (int i = 0; i < n; i++) { var q = p[(i + 1) % n]; g.Q(p[i].X, p[i].Y, (p[i].X + q.X) / 2, (p[i].Y + q.Y) / 2); }
            return g.Z().Geo();
        }
        /// <summary>Schwebende Insel von der Seite: oben flach mit Buckeln, unten zackig. Gibt Körper und Oberkante zurück.</summary>
        static (Geometry, Geometry) Schwebe(double x, double y, double b, double h, int saat)
        {
            var z = Zufall(saat); const int n = 7, m = 9; Weg ob = new Weg().M(x - b / 2, y), ko = new Weg().M(x - b / 2, y);
            for (int i = 1; i <= n; i++) { double x1 = x - b / 2 + b * i / n, x0 = x1 - b / n, cy = y - b * (.03 + .06 * z()) * Sin(PI * (i - .5) / n); ob.Q((x0 + x1) / 2, cy, x1, y); ko.Q((x0 + x1) / 2, cy, x1, y); }
            for (int i = 1; i < m; i++) { double p = i / (double)m, q = 1 - Abs(p - .46) / .54, tief = h * Pow(Max(0, q), 1.5) * (i % 2 == 1 ? 1 : .74) * (.85 + .3 * z()); ko.L(x + b / 2 - b * p, y + 2 + tief); }
            return (ko.Z().Geo(), ob.Geo());
        }

        // ================= Zeichen =================
        const string BLASE = "M7.4,4.6 H16.6 A3,3 0 0 1 19.6,7.6 V12.6 A3,3 0 0 1 16.6,15.6 H12.4 L8,19.4 V15.6 H7.4 A3,3 0 0 1 4.4,12.6 V7.6 A3,3 0 0 1 7.4,4.6 Z";
        /// <summary>Eigene, feinere Fassungen für die Kacheln der Übersicht.</summary>
        static readonly Dictionary<string, string> KACHEL = new Dictionary<string, string>
        {
            ["stift"] = "M5,19 L5.8,15 L15.6,5.2 L18.8,8.4 L9,18.2 Z M13.4,7.4 L16.6,10.6", ["uhr"] = "M12,6.5 A6.9,6.9 0 1 1 12,20.3 A6.9,6.9 0 1 1 12,6.5 M12,13.4 L14.8,10.6 M9.8,3.4 H14.2 M12,3.4 V6.4",
            ["kopieren"] = "M11.2,8.6 H16.8 A2.6,2.6 0 0 1 19.4,11.2 V16.8 A2.6,2.6 0 0 1 16.8,19.4 H11.2 A2.6,2.6 0 0 1 8.6,16.8 V11.2 A2.6,2.6 0 0 1 11.2,8.6 Z M15.2,4.8 H7.2 A2.4,2.4 0 0 0 4.8,7.2 V15.2",
            ["zweig"] = "M9.2,6 A2.2,2.2 0 1 1 4.8,6 A2.2,2.2 0 1 1 9.2,6 M9.2,18 A2.2,2.2 0 1 1 4.8,18 A2.2,2.2 0 1 1 9.2,18 M19.2,8 A2.2,2.2 0 1 1 14.8,8 A2.2,2.2 0 1 1 19.2,8 M7,8.2 V15.8 M17,10.2 C17,14.4 8.4,12 7.2,15.8",
            ["buero"] = "M4,19.4 H20 M6,19.4 V7.2 L13,4.4 V19.4 M13,10 H18 V19.4 M9.5,9.6 V9.7 M9.5,13 V13.1 M9.5,16.4 V16.5", ["ton"] = "M4.4,9.8 H7.8 L12.2,6 V18 L7.8,14.2 H4.4 Z M15.2,9.2 A4,4 0 0 1 15.2,14.8 M17.7,6.8 A7.4,7.4 0 0 1 17.7,17.2",
            ["kalender"] = "M7.2,6 H16.8 A2.6,2.6 0 0 1 19.4,8.6 V16.8 A2.6,2.6 0 0 1 16.8,19.4 H7.2 A2.6,2.6 0 0 1 4.6,16.8 V8.6 A2.6,2.6 0 0 1 7.2,6 Z M4.6,10.6 H19.4 M8.6,3.8 V7.4 M15.4,3.8 V7.4"
        };
        static Geometry Linie(string z) => z == "claude" ? Spirale(2.2, 1.2, 9.2, 0, .9, 12) : Weg.Aus(Zeichen.Linie(z));
        /// <summary>Linien-Zeichen mit Mitte x,y und Größe s.</summary>
        Kn Zeichne(Kn wo, string z, double x, double y, double s, string farbe = "g", double dick = 1.8) { var k = Li(wo, Linie(z), farbe, dick * 24 / s); k.Attr("stroke-linejoin", "round"); k.Lage(x - s / 2, y - s / 2, 0, s / 24); return k; }
        /// <summary>Rundes Bild (Profil, Cover, App).</summary>
        Kn Rundbild(Kn wo, ImageSource b, double x, double y, double r) { var k = Kr(wo, x, y, r, null); k.Bild = b; return k; }
        string WetterText(int code, bool tag, string luecke) => Zeichen.Wetter("totk", code, tag).Replace("var(--luecke,#000)", "var(--" + luecke + ")");

        /// <summary>24 Stunden im Kreis: Mittag oben, Mitternacht unten.</summary>
        static double Tagwinkel(double h) => (h - 12) * 15;
        /// <summary>Wohin der Pfeil in der Karte zeigt: mit Uhr-Rand auf jetzt, sonst auf die Tageszeit.</summary>
        double Pfeilwinkel(double h) { if (rand?.An != true) return Tagwinkel(h); double a = rand.Zeiger; return a > 180 ? a - 360 : a; }
        /// <summary>−10 bis 35 Grad auf 270 Grad Bogen.</summary>
        static double Waerme(double g) => Klemm((g + 10) / 45) * 270 - 135;

        // ================= Lagen =================
        /// <summary>karte x,y,r · band x,y,w,h, z = Breite einer Stunde, d = Lage des Dreiecks, s = Größe der Symbole · zeit x,y,s (links oben) · zellen x,y,s · grad x,y,s (Mitte).</summary>
        sealed class Lagen { public double W, H, R; public double[] Karte, Band, Zeit, Zellen, Grad; }
        static double[] A(params double[] a) => a;
        static bool Grosser(string z) => Insel.Gross(z);
        static bool HatWetter(Daten d) => d.Wetter != null && d.Stunden.Count > 1;

        /// <summary>Lagen eines Zustands. Ohne Akku oder Wetter rückt der Rest zusammen, lange Hinweise machen die Pille breiter.</summary>
        Lagen LagenVon(Insel isl, string zustand, Seite seite)
        {
            double B = isl.SeiteB, H = isl.SeiteH, dx = B - 546, dy = H - 248; var d = isl.D; bool ak = d.HatAkku, we = HatWetter(d); string art = Insel.Art(zustand);
            Lagen L(double w, double h, double[] karte, double[] zeit, double[] band = null, double[] zellen = null, double[] grad = null, double r = 0) => new Lagen { W = w, H = h, R = r > 0 ? r : h / 2, Karte = karte, Zeit = zeit, Band = we ? band : null, Zellen = zellen, Grad = we ? grad : null };
            switch (art)
            {
                case "hinweis": { double x = Mehrbreit(isl, art); return L(300 + x, 50, A(275 + x, 25, 21), A(218 + x, 8, 11.5)); }
                case "warten": { double x = Mehrbreit(isl, art); return L(300 + x, 50, A(275 + x, 25, 21), null); }
                case "maus": case "musikm": case "mehr": return MehrLagen(art, ak, we);
                case "musik": return L(300, 36, A(282, 18, 15), A(226, 11, 13), null, A(13, 9, .72));
                case "laden": return L(230, 36, A(212, 18, 15), isl.Wahl.Pro && !d.Laden.Akku ? null : A(156, 11, 13), null, d.Laden.Akku ? A(13, 9, .72) : null);
                case "start": return L(B, H, A(474 + dx, 72, 60), A(23, 10, 36), A(18, 53 + dy * .1, 384 + dx, 33, 38 + dx * .1, 38, 22), ak && !isl.Wahl.Zelle ? A(330 + dx, 12, .94) : null, A(306 + dx, 124 + dy * .3, 1.15), 32);
                case "wetter": return L(B, H, A(474 + dx, 72, 60), we ? A(24, 50, 13.5) : A(352 + dx, 21, 14), A(16, 68, 386 + dx, 29, 31 + dx / 12, 30, 19), null, null, 32);
                case "seite" when seite?.Key == "office": return L(B, H + seite.Mehr, A(505 + dx, 26, 19), A(352 + dx, 21, 14), null, null, null, 32);   // das Büro braucht die ganze Breite
                case "seite": return Gewohnt(seite) ? L(B, H, A(500 + dx, 42, 32), A(352 + dx, 21, 14), null, null, null, 32) : L(B, H + (seite?.Mehr ?? 0), A(474 + dx, 72, 60), A(352 + dx, 21, 14), null, null, null, 32);
                default:
                    if (isl.Wahl.Pro && TagBild.DaIn(isl)) return TagLagen(ak);
                    if (we) return L(200, 36, A(182, 18, 15), A(12, 9.5, 16.5), ak ? A(97, 6.5, 66, 23, 23, 14, 16) : A(62, 6.5, 100, 23, 23, 14, 16), ak ? A(59, 11.5, .47) : null);
                    return L(200, 36, A(182, 18, 15), A(12, 9.5, 16.5), null, ak ? A(59, 11.5, .47) : null);
            }
        }
        /// <summary>So viel breiter als in der Vorschau, damit ein langer Text mehr Platz hat.</summary>
        static double Mehrbreit(Insel isl, string art)
        {
            double Breit(string s, double px, bool fett) => string.IsNullOrEmpty(s) ? 0 : isl.El(I($"font-size:{px}px;") + TEXT + (fett ? FETT : ""), null, s).Textbreite;
            if (art == "hinweis") { var n = isl.D.Nachricht; return Round(Klemm(Max(Breit(n.Wer, 14.5, true) - 158, Breit(n.Text, 12.5, false) - 196), 0, 60)); }
            var w = isl.D.Warten; double kn = Knopfbreiten(isl).Summe, platz = kn > 0 ? 194 - kn - 8 : 198; return Round(Klemm(Max(Breit(w.Wer, 14.5, true), Breit(w.Text, 12.5, false)) + 1 - platz, 0, 60));
        }
        static (double Ja, double Nein, double Summe) Knopfbreiten(Insel isl)
        {
            var w = isl.D.Warten; double B(Action a, string s) => a == null ? 0 : Max(46, Round(isl.El("font-size:12.5px;" + TEXT + FETT, null, s).Textbreite + 21)); double j = B(w.Ja, w.JaText), n = B(w.Nein, w.NeinText); return (j, n, j + n + (j > 0 && n > 0 ? 7 : 0));
        }
        public override Mass Mass(Insel isl, string zustand, Seite seite = null) { var l = LagenVon(isl, zustand, seite); return new Mass(l.W, l.H, l.R); }

        // ================= Federn =================
        Feder kx, ky, kr, bx, by, bw, bh, bz, bd, bs, zx, zy, zs, cx, cy, cs, gx, gy, gs, bo, takt, ladung, himmel, voll;
        double rueck; Lauf ladeLauf, rueckLauf, landLauf;
        /// <summary>Federn, die nicht zu einer Box gehören und wieder gebraucht werden (der Motor kennt kein Abmelden).</summary>
        readonly Stack<Feder> frei = new Stack<Feder>();
        Feder Leihe(double v, double antwort, double daempf)
        {
            Feder f; if (frei.Count > 0) f = frei.Pop(); else { f = Isl.Feder(v, antwort, daempf); if (f.Box != null) { f.Box.Federn.Remove(f); f.Box = null; } }
            f.Setze(v); f.Antwort = antwort; f.Daempf = daempf; return f;
        }
        void Zurueck(Feder f) { if (f == null) return; f.Setze(0); frei.Push(f); }
        /// <summary>Federn für Dinge auf einer Seite, die einen Neubau überleben (Schweben, Schalter …), unter ihrem Namen.</summary>
        readonly Dictionary<string, Feder> dauer = new Dictionary<string, Feder>();
        Feder Dauer(Bx b, string name, double v, double antwort = .24, double daempf = .85)
        {
            string k = b.B.Zustand + "|" + name; if (!dauer.TryGetValue(k, out var f)) dauer[k] = f = Leihe(v, antwort, daempf); else if (!b.B.Neubau && b.Neu.Add(k)) f.Setze(v); return f;
        }
        void Zu(double an, double da, Feder[] f, double[] werte, double minus) { for (int i = 0; i < f.Length; i++) { double z = i == 0 ? werte[0] - minus : werte[i]; if (f[i].Z != z) f[i].Ziel(z, an, da); } }
        Feder[] fKarte, fBand, fZeit, fZellen, fGrad;
        /// <summary>Alle festen Teile an ihre Plätze schicken; was keinen hat, fährt unter die Karte.</summary>
        void Schicke(string zustand, Seite seite, double an, double da)
        {
            var l = LagenVon(Isl, zustand, seite); double h = l.W / 2, x = l.Karte[0], y = l.Karte[1];
            Zu(an, da, fKarte, l.Karte, h); Zu(an, da, fBand, l.Band ?? A(x - 10, y - 9, 18, 18, 18, 9, 10), h); Zu(an, da, fZeit, l.Zeit ?? A(x - 12, y - 5, 8), h); Zu(an, da, fZellen, l.Zellen ?? A(x - 4, y - 6, .2), h); Zu(an, da, fGrad, l.Grad ?? A(x, y, .2), h);
        }

        // ================= Feste Teile bauen =================
        Kn schatten, boden, rand1, rand2, gravur, szenen, merkInnen, merkAussen, uhr, wirbel, kleber; readonly List<Kn> mitten = new List<Kn>(); double fw = -1, fh, fr;
        Kn Mitte(Kn wo) { var k = Isl.G(wo); mitten.Add(k); return k; }

        void Verlaeufe()
        {
            var g = Isl.G(null); g.Innen(@"<linearGradient id=""t-s"" x1="".2"" y1=""0"" x2="".8"" y2=""1""><stop offset=""0"" stop-color=""var(--s1)""/><stop offset="".55"" stop-color=""var(--s2)""/><stop offset=""1"" stop-color=""var(--s3)""/></linearGradient>
                <linearGradient id=""t-s13"" x1=""0"" y1=""0"" x2=""0"" y2=""1""><stop offset=""0"" stop-color=""var(--s1)""/><stop offset=""1"" stop-color=""var(--s3)""/></linearGradient>
                <linearGradient id=""t-o"" x1="".2"" y1=""0"" x2="".8"" y2=""1""><stop offset=""0"" stop-color=""var(--ra)""/><stop offset="".5"" stop-color=""var(--ra2)""/><stop offset=""1"" stop-color=""var(--ra)""/></linearGradient>
                <radialGradient id=""t-k"" cx="".42"" cy="".36"" r="".75""><stop offset=""0"" stop-color=""var(--k1)""/><stop offset=""1"" stop-color=""var(--k2)""/></radialGradient>
                <radialGradient id=""t-schatten""><stop offset="".72"" stop-color=""#000"" stop-opacity="".6""/><stop offset=""1"" stop-color=""#000"" stop-opacity=""0""/></radialGradient>
                <linearGradient id=""t-w"" x1=""0"" x2=""1""><stop offset="".04"" stop-color=""var(--blau)""/><stop offset="".45"" stop-color=""var(--heiss)""/><stop offset="".62"" stop-color=""var(--o)""/><stop offset="".96"" stop-color=""var(--rot)""/></linearGradient>
                <linearGradient id=""t-grad"" x1=""0"" x2=""1""><stop offset="".05"" stop-color=""var(--blau)""/><stop offset="".48"" stop-color=""var(--heiss)""/><stop offset="".95"" stop-color=""var(--rot)""/></linearGradient>
                <radialGradient id=""t-hof""><stop offset=""0"" stop-color=""var(--g)"" stop-opacity="".6""/><stop offset="".4"" stop-color=""var(--g)"" stop-opacity="".2""/><stop offset=""1"" stop-color=""var(--g)"" stop-opacity=""0""/></radialGradient>
                <radialGradient id=""t-hofk""><stop offset=""0"" stop-color=""var(--g)"" stop-opacity="".75""/><stop offset="".4"" stop-color=""var(--g)"" stop-opacity="".26""/><stop offset=""1"" stop-color=""var(--g)"" stop-opacity=""0""/></radialGradient>
                <radialGradient id=""t-blitz""><stop offset=""0"" stop-color=""var(--heiss)"" stop-opacity="".9""/><stop offset=""1"" stop-color=""var(--o)"" stop-opacity=""0""/></radialGradient>
                <radialGradient id=""t-jetzt""><stop offset=""0"" stop-color=""var(--w)"" stop-opacity="".34""/><stop offset=""1"" stop-color=""var(--w)"" stop-opacity=""0""/></radialGradient>
                <linearGradient id=""t-zelle"" x1=""0"" y1=""0"" x2=""0"" y2=""1""><stop offset=""0"" stop-color=""var(--heiss)""/><stop offset="".3"" stop-color=""var(--g)""/><stop offset=""1"" stop-color=""var(--g2)""/></linearGradient>
                <linearGradient id=""t-zeile"" x1=""0"" x2=""1""><stop offset=""0"" stop-color=""var(--g)"" stop-opacity="".3""/><stop offset="".55"" stop-color=""var(--g)"" stop-opacity="".04""/><stop offset=""1"" stop-color=""var(--g)"" stop-opacity=""0""/></linearGradient>
                <linearGradient id=""t-kurve"" x1=""0"" y1=""0"" x2=""0"" y2=""1""><stop offset=""0"" stop-color=""var(--g)"" stop-opacity="".34""/><stop offset=""1"" stop-color=""var(--g)"" stop-opacity=""0""/></linearGradient>
                <linearGradient id=""t-spiegel"" x1=""0"" y1=""0"" x2=""0"" y2=""1""><stop offset=""0"" stop-color=""var(--k1)""/><stop offset=""1"" stop-color=""var(--k2)""/></linearGradient>
                <linearGradient id=""t-rand"" x1=""0"" y1=""0"" x2=""1"" y2=""1""><stop offset=""0"" stop-color=""var(--ra)""/><stop offset="".45"" stop-color=""var(--ra2)""/><stop offset=""1"" stop-color=""var(--ra)""/></linearGradient>");
        }

        public override void Baue()
        {
            Verlaeufe(); var l = LagenVon(Isl, "ruhe", null); double h = l.W / 2; Feder[] Neu(double[] w) => w.Select((v, i) => Isl.Feder(i == 0 ? v - h : v)).ToArray(); double x = l.Karte[0], y = l.Karte[1];
            fKarte = Neu(l.Karte); fBand = Neu(l.Band ?? A(x - 10, y - 9, 18, 18, 18, 9, 10)); fZeit = Neu(l.Zeit); fZellen = Neu(l.Zellen ?? A(x - 4, y - 6, .2)); fGrad = Neu(l.Grad ?? A(x, y, .2));
            kx = fKarte[0]; ky = fKarte[1]; kr = fKarte[2]; bx = fBand[0]; by = fBand[1]; bw = fBand[2]; bh = fBand[3]; bz = fBand[4]; bd = fBand[5]; bs = fBand[6]; zx = fZeit[0]; zy = fZeit[1]; zs = fZeit[2]; cx = fZellen[0]; cy = fZellen[1]; cs = fZellen[2]; gx = fGrad[0]; gy = fGrad[1]; gs = fGrad[2];
            bo = Isl.Feder(0); takt = Isl.Feder(0); ladung = Isl.Feder(0); himmel = Isl.Feder(0); voll = Isl.Feder(AkkuVoll);

            schatten = Isl.El("background:#000", Isl.Hinten); schatten.Schein(Isl.Pinsel("rgba(0,0,0,.34)"), 9, 0, 5);
            boden = Isl.El("background:linear-gradient(180deg,var(--s1) 0,var(--s2) 38%,var(--s3) 100%)", Isl.Grund);
            // Gravur: große Spiralen, sehr zart
            var hg = Mitte(Isl.Grund); gravur = Isl.G(hg);
            foreach (var (gxx, gyy, r, n, d) in new[] { (-196.0, 150.0, 62.0, 2.6, .4), (118, 236, 74, 2.8, 2.6), (-60, 268, 40, 2.2, 5) }) { Li(gravur, Spirale(n, 4, r, d), "#000", 1.2, .4).Lage(gxx, gyy + 1.4); Li(gravur, Spirale(n, 4, r, d), "ra", 1.4, .14).Lage(gxx, gyy); }
            szenen = Isl.G(hg); merkInnen = Isl.G(Isl.Grund); merkAussen = Isl.G(Isl.Hinten); SetzeWelt(); BaueGlimmen();
            var teile = Mitte(Isl.Grund); BaueZellen(teile); BaueGrad(teile); BaueBand(teile); if (Pro) BaueTag(teile);
            uhr = Isl.El("font-size:40px;line-height:40px;font-weight:600;white-space:nowrap;transform-origin:0 0;letter-spacing:.01em;" + ZAHL, teile, D.Zeit); uhr.Farbe = Pi("w");
            wirbel = Mitte(Isl.Flaeche);
            rand1 = Re(Isl.Flaeche, .7, .7, 1, 1, 0, null, "url(#t-rand)", Je(1.4, 1)); rand2 = Re(Isl.Flaeche, 3.6, 3.6, 1, 1, 0, null, "ra", .7); rand2.Deck = .3; if (Pro) rand2.An = gravur.An = false;
            var vorne = Mitte(Isl.Vorne); kleber = Isl.G(vorne); BaueKarte(vorne);
            rand = new Kartenrand(Isl, false, ZAHL, n => "var(--" + (n == "a" ? "g" : n == "t" ? "w" : n == "tief" ? "k2" : n) + ")", () => (Isl.W.V / 2 + kx.V, ky.V, kr.V));
        }

        Kartenrand rand;
        /// <summary>Der Rand der Karte: Uhr, Pins, Schnellrad.</summary>
        public override Kartenrand Rand => rand;
        double AkkuVoll => D.HatAkku ? Klemm(D.Akku / 20.0, 0, 5) : 0;

        // ---------- Energiezellen ----------
        Kn zellen, fluss; Kn[] zelle = new Kn[5];
        void BaueZellen(Kn wo)
        {
            zellen = Isl.G(wo); var strich = Weg.Aus("M2,26.4 H64"); if (!Pro) Li(zellen, strich, "ra2", 1.4); fluss = Li(zellen, strich, "g", 1.8); fluss.Muster(9, 24); var huelle = Isl.G(zellen); var licht = Hof(Isl.G(zellen), 2.6);
            if (Pro) { zelle = new Kn[10]; for (int i = 0; i < 10; i++) { Re(huelle, i * 7 + .8, 2.5, 4.6, 20, 1.6, "g").Deck = .18; zelle[i] = Re(huelle, i * 7 + .8, 2.5, 4.6, 20, 1.6, "g"); } return; }   // schmal, ohne Fassung
            for (int i = 0; i < 5; i++) { double x = i * 14; Re(huelle, x + 3, -2, 4, 3, 1, "ra"); Rand_(Re(huelle, x + .5, .5, 9, 24, 4, "nut"), "ra", 1, .85); zelle[i] = Re(licht, x + 2.4, 2.5, 5.2, 20, 2.4, "url(#t-zelle)"); }
        }
        void ZeigeZellen()
        {
            bool an = cs.V > .24; zellen.An = an; if (!an) return; zellen.Lage(cx.V, cy.V, 0, cs.V); double t = Isl.T, m = Klemm(takt.V), l = Klemm(ladung.V);
            for (int i = 0; i < zelle.Length; i++)
            {
                double v = Klemm(voll.V * zelle.Length / 5 - i); if (l > .01 && v > .02 && v < .98) v = Klemm(v + .12 * l * (1 - Cos(t * 3.2)));
                if (m > .001) v = Misch(v, .5 + .26 * Sin(t * (5.1 + i * .9) + i * 1.7) + .2 * Sin(t * (8.3 - i * .7) + i), m);
                double h = F2(20 * Klemm(v)); var e = zelle[i]; e.An = h > .6; if (h > .6) { e.H = h; e.Y = 22.5 - h; }
            }
            fluss.An = l > .02; if (l > .02) { fluss.Deck = l; fluss.Versatz = F2(-(t * 46 % 33)); }
        }

        // ---------- Temperatur ----------
        Kn grad, gradNadel, gradText;
        void BaueGrad(Kn wo)
        {
            grad = Isl.G(wo); grad.Geh = "wetter"; grad.Griff = new Rect(-20, -20, 40, 40); Rand_(Kr(grad, 0, 0, 20, "kapsel"), "ra", 1, .5); Li(grad, Bogen(15.6, -128, 128), "url(#t-grad)", 3.2);
            gradNadel = Fl(grad, Weg.Aus("M0,-20.5 L-3.6,-10.4 Q0,-12.2 3.6,-10.4 Z"), "w"); Rand_(gradNadel, "kapsel", 1.6).Attr("paint-order", "stroke"); gradText = Tx(grad, 1.6, 6.2, "", 15, "w"); GradText();
        }
        void GradText() { if (D.Wetter == null) return; gradNadel.Lage(0, 0, Waerme(D.Wetter.Grad)); gradText.Text = D.Wetter.Grad + "°"; }

        // ---------- Wetterband: schwarze Kapsel, das Dreieck steht über „jetzt“ ----------
        Kn band, kapsel, bandS, bandSchein, bandZeichen, dreieck; readonly List<Kn> stunden = new List<Kn>(), striche = new List<Kn>(); readonly RectangleGeometry bandForm = new RectangleGeometry(); string bandKey, bandDaten = "?";
        void BaueBand(Kn wo)
        {
            band = Isl.El("", wo); band.Geh = "wetter"; kapsel = Isl.El("background:var(--kapsel);border:1px solid var(--fein)", band); bandS = Isl.G(kapsel); bandS.Lage(1, 1); bandS.Schnitt = bandForm;
            bandSchein = Kr(bandS, 0, 0, 10, "url(#t-jetzt)"); bandZeichen = Isl.G(bandS); var oben = Isl.G(band); dreieck = Hof(Fl(oben, null, "w"), 2, "w"); BandDaten();
        }
        void BandDaten()
        {
            string neu = string.Join(",", D.Stunden.Select(s => s.H + ":" + s.Code + s.Tag)); if (neu == bandDaten) return; bandDaten = neu; bandKey = null; bandZeichen.Leeren(); stunden.Clear(); striche.Clear();
            for (int i = 0; i < D.Stunden.Count; i++) { var s = D.Stunden[i]; var g = Isl.G(bandZeichen); g.Fuell = Pi("w"); if (i == 1) Hof(g, 3, "w"); g.Innen(WetterText(s.Code, s.Tag, "kapsel")); stunden.Add(g); }
            for (int i = 0; i <= D.Stunden.Count; i++) { var e = Re(bandZeichen, 0, 0, 1.2, 1, .6, "w"); e.Deck = .5; striche.Add(e); }
        }
        static readonly double[] HELLE = { .34, 1, .8, .64, .56, .52 };
        void ZeigeBand()
        {
            double x = bx.V, y = by.V, w = Max(6, bw.V), h = Max(6, bh.V), z = bz.V, d = bd.V, s = bs.V, ver = bo.V + (D.Stunde % 1 - .5) * .9; bool an = D.Stunden.Count > 1 && (bw.Z > 24 || HatWetter(D) && bw.V > 24);
            string key = I($"{x:0.00},{y:0.00},{w:0.00},{h:0.00},{z:0.00},{d:0.00},{s:0.00},{ver:0.00},{an}"); if (key == bandKey) return; bandKey = key; band.An = an; if (!an) return;
            band.Links = x; band.Oben = y; band.B = w; band.H = h; kapsel.B = w; kapsel.H = h; kapsel.Rund = h / 2; bandForm.Rect = new Rect(0, 0, Max(0, w - 2), Max(0, h - 2)); bandForm.RadiusX = bandForm.RadiusY = h / 2 - 1;
            double m = h / 2 - 1 - h * .02;
            for (int i = 0; i < stunden.Count; i++)
            {
                double c = d - 1 + (i - 1 - ver) * z; var g = stunden[i]; bool da = c > -s && c < w + s; g.An = da; if (!da) continue;
                double ab = Abs(i - 1 - ver), n = i - 1 - ver < 0 ? Misch(1, HELLE[0], Klemm(ab)) : Misch(HELLE[Min(5, 1 + (int)Floor(ab))], HELLE[Min(5, 2 + (int)Floor(ab))], ab % 1);
                g.Lage(c - s / 2, m - s / 2, 0, s / 24); g.Deck = n;
            }
            double sh = h * .15; for (int i = 0; i < striche.Count; i++) { double c = d - 1 + (i - 1.5 - ver) * z; var e = striche[i]; e.An = c > h * .28 && c < w - h * .28; if (!e.An) continue; e.X = F2(c - .6); e.Y = F2(h - 2 - sh); e.H = F2(sh); }
            bandSchein.Cx = d - 1; bandSchein.Cy = m; bandSchein.Rund = s * .95;
            double q = Min(5.4, h * .19) * Klemm((w - 30) / 40); dreieck.D = new Weg().M(d - q, -1.2).L(d + q, -1.2).L(d, q * 1.05 - .6).Z();
        }
        static string Nass(int c) => c >= 95 ? "Gewitter" : c >= 71 && c <= 77 || c == 85 || c == 86 ? "Schnee" : c >= 51 && c <= 67 || c >= 80 && c <= 82 ? "Regen" : null;
        /// <summary>Wann es nass wird: („Regen“, „ab 17 Uhr“).</summary>
        (string Was, string Wann) Regen()
        {
            var l = D.Stunden.Skip(1).ToList(); if (l.Count == 0) return ("", ""); var jetzt = Nass(l[0].Code);
            if (jetzt != null) { int i = l.FindIndex(s => Nass(s.Code) == null); return (jetzt, i < 0 ? "hält an" : "bis " + l[i].H + " Uhr"); }
            int j = l.FindIndex(s => Nass(s.Code) != null); return j < 0 ? ("Kein Regen", "in Sicht") : (Nass(l[j].Code), "ab " + l[j].H + " Uhr");
        }

        // ================= Bild =================
        public override void Bild(double w, double h, double r)
        {
            foreach (var k in mitten) k.Lage(w / 2, 0);
            if (w != fw || h != fh || r != fr)
            {
                fw = w; fh = h; fr = r; schatten.B = boden.B = w; schatten.H = boden.H = h; schatten.Rund = r;
                foreach (var (e, i) in new[] { (rand1, .7), (rand2, 3.6) }) { e.B = Max(1, w - 2 * i); e.H = Max(1, h - 2 * i); e.Rund = Max(0, r - i); }
            }
            double a = Klemm(himmel.V), t = Isl.T; var we = welt; we.Szene.An = a > .01; szenen.Lage(0, Max(0, h - 310));
            if (a > .01) { we.Szene.Deck = a; for (int i = 0; i < we.Eb.Length; i++) we.Eb[i].Lage(F2(2.4 * (i + 1) * Sin(t * .12 + i)), F2((1 - a) * 26 * (i + 1) + 1.2 * Sin(t * .35 + i * 2))); we.Male?.Invoke(t); if (we.Staub != null) we.Staub.An = Baukasten.Eigen(Isl, "teilchen") && !Pro; }
            double kl = Pro ? 0 : Klemm(1 - a * 2.2 - Max(0, h - 90) / 60); merkInnen.An = merkAussen.An = kl > .01; if (kl > .01) { merkInnen.Lage(0, h); merkAussen.Lage(0, h); merkInnen.Deck = merkAussen.Deck = kl; we.Merk(t); }
            Glimmen(kl); gravur.Deck = 1 - .5 * a; uhr.Lage(zx.V, zy.V, 0, zs.V / 40); uhr.Deck = zs.Z < 9 ? Klemm((zs.V - 8) / 3) : 1;
            ZeigeZellen(); grad.An = gs.V > .22; if (grad.An) grad.Lage(gx.V, gy.V, 0, gs.V); ZeigeBand(); if (Pro) MaleTag(); ZeigeKarte(); rand.Male(instrument == "tag");
        }
        public override Geometry Lichtweg(double w, double h, double r) => Umriss(1.2).Geo();
        public override bool Trifft(Point p) { double dx = p.X - Isl.W.V / 2 - kx.V, dy = p.Y - ky.V; return dx * dx + dy * dy <= kr.V * kr.V; }

        /// <summary>Weg außen um Form und Karte herum, Start oben in der Mitte, im Uhrzeigersinn.</summary>
        Weg Umriss(double i)
        {
            double w = Isl.W.V, h = Isl.H.V, r = Min(Isl.R_.V, h / 2), mx = kx.V + w / 2, my = ky.V, R = kr.V + i, o = -i, x1 = w + i, y1 = h + i, rr = r + i;
            double a0 = R > my - o ? mx - Sqrt(Max(0, R * R - (my - o) * (my - o))) : mx; var d = new Weg().M(w / 2, o).L(a0, o);
            if (R > y1 - my) d.A(R, true, true, mx - Sqrt(R * R - (y1 - my) * (y1 - my)), y1);
            else { double y0 = my + Sqrt(Max(0, R * R - (x1 - mx) * (x1 - mx))); d.A(R, false, true, x1, y0).L(x1, Max(y0, y1 - rr)).A(rr, false, true, x1 - rr, y1); }
            return d.L(rr - i, y1).A(rr, false, true, o, y1 - rr).L(o, rr - i).A(rr, false, true, rr - i, o).Z();
        }

        // ================= Boxen =================
        /// <summary>Ein Stück Inhalt, das mit p 0..1 erscheint und auf demselben Weg wieder verschwindet.</summary>
        internal sealed class Teil { public double Warte, Dauer = .24, P; public Func<double, double> Kurve; public Action<double> Setz; }
        internal sealed class Bx
        {
            public Box B; public Kn K; public bool Sofort, Kacheln, Geht, Ruhig; public double Tempo = 1, ZugTempo = 1, Zt, Spaet; public int N;
            public readonly List<Teil> Teile = new List<Teil>(); public readonly List<Kn> Extra = new List<Kn>(), Zeilen = new List<Kn>(); public readonly List<Action<double>> Immer = new List<Action<double>>();
            public Action<double, double> Kleb; public Func<double, double> Zug; public Kn Puls; public readonly HashSet<string> Neu = new HashSet<string>();
        }
        readonly Dictionary<Box, Bx> boxen = new Dictionary<Box, Bx>();

        Bx NeueBox(Box b)
        {
            bool g = Grosser(b.Zustand), eigen = Baukasten.Eigen(Isl, "auf"); var x = new Bx { B = b, K = b.K, Sofort = g && !eigen, Tempo = g && eigen ? Wahl.Auf.Tempo : 1 }; boxen[b] = x; b.Bei(t => Laufe(x, t));
            b.Weg = () => { foreach (var e in x.Extra) e.Fort(); boxen.Remove(b); if (Isl.Box == null || Isl.Box.Zustand != b.Zustand) foreach (var k in dauer.Keys.Where(k => k.StartsWith(b.Zustand + "|")).ToList()) { Zurueck(dauer[k]); dauer.Remove(k); } };
            return x;
        }
        void Laufe(Bx b, double zeit)
        {
            if (b.Geht) return; zeit -= b.Spaet; double t = b.Sofort ? zeit + 4 : zeit * b.Tempo; int war = b.Teile.Count; Zeige(b, 0, t); foreach (var f in b.Immer) f(t); if (b.Teile.Count > war) Zeige(b, war, t);
        }
        static void Zeige(Bx b, int von, double t) { for (int i = von; i < b.Teile.Count; i++) { var s = b.Teile[i]; double q = b.Sofort ? 1 : s.Kurve != null ? s.Kurve(t - s.Warte) : Sinus(R.Stueck(t, s.Warte, s.Warte + s.Dauer)); if (Abs(q - s.P) < 1e-4 && q != 1 && q != 0 || q == s.P) continue; s.P = q; s.Setz(q); } }
        static void Stueck_(Bx b, double warte, Action<double> setz, double dauer = .24, Func<double, double> kurve = null) { b.Teile.Add(new Teil { Warte = warte, Dauer = dauer, Kurve = kurve, Setz = setz }); setz(0); }
        static Action<double> Sanft(Kn e, double weg = 6) => p => { e.Deck = p; e.Lage(0, F2((1 - p) * weg)); };
        /// <summary>Textzeile, die sanft erscheint. rechts: x ist die rechte Kante.</summary>
        Kn Text(Bx b, double x, double y, string s, double px, string farbe = "w", string mehr = "", double warte = .12, double weg = 6, double breit = 0, bool rechts = false)
        {
            var e = rechts ? WortR(b.K, x, y, s, px, farbe, mehr, breit, 1.2) : Wort(b.K, x, y, s, px, farbe, mehr, breit, 1.2); Stueck_(b, warte, Sanft(e, weg)); return e;
        }

        /// <summary>Hinweis: Die Karte wirft Fäden aus Klebe-Energie, zieht Symbol und Text heran, die Fäden reißen, alles federt nach.</summary>
        void Heranziehen(Bx b, HinweisDaten h, double y, double r, bool spiral)
        {
            var l = LagenVon(Isl, b.B.Zustand, null); double x0 = -l.W / 2, KX_ = l.Karte[0] + x0, KY_ = l.Karte[1], KR_ = l.Karte[2]; bool eigen = Baukasten.Eigen(Isl, "hinweis"); double T = Wahl.Hinweis.Tempo, menge = Wahl.Hinweis.Menge; int zahl = menge < .75 ? 1 : menge > 1.6 ? 4 : menge > 1.2 ? 3 : 2; double stark = Klemm(Sqrt(menge), .75, 1.35);
            double zielX = x0 + 13 + r, zielY = y, vonX = zielX - 34, vonY = y + 74; var g = Isl.G(kleber); b.Extra.Add(g); b.Ruhig = !eigen || Isl.Ruhig || Pro; b.ZugTempo = eigen ? T : 1;
            var glanz = Hof(Isl.G(g), 4, "hi-g"); var lang = new Faden[zahl]; for (int i = 0; i < zahl; i++) lang[i] = new Faden(this, glanz); var kurz = new[] { new Faden(this, glanz), new Faden(this, glanz) }; var pfuetze = Fl(glanz, null, "hi-g");
            var marke = Isl.G(g); Kr(marke, 0, 0, r, "url(#t-s13)", "ra", Je(1.5, 1)); string farbe = h.Fehler ? "rot" : "g"; var bild = Isl.G(marke);
            if (h.Bild != null) Rundbild(bild, h.Bild, 0, 0, r - 2.4);
            else if (spiral) Li(bild, Spirale(2.1, 1.5, r * .62, 0, .9), farbe, 2.6);
            else if (h.Z == "chat") Fl(bild, Weg.Aus(BLASE), farbe).Lage(-r * .62, -r * .62, 0, r * 1.24 / 24);
            else { var z = Zeichne(bild, h.Z, 0, 0, r * 1.24, farbe, 1.9 * r * 1.24 / 24); if (h.Farbe is Color c && !Isl.Dunkel) z.StrichFarbe(c); }
            const double RISS = .4; bool ruhig = b.Ruhig, still = false;
            (double, double) Wo(double t) { if (ruhig) return (zielX, zielY + 7 * (1 - Sinus(t / .24))); double q = 1 - Federweg(t - .1, .4, .6); return (Misch(zielX, vonX, q), Misch(zielY, vonY, q) - Sin(Klemm(q) * PI) * 8); }
            b.Zug = t => ruhig ? .18 * (1 - Sinus((t - .06) / .24)) : 1 - Federweg(t - .16, .44, .62);   // Versatz des Textes, 1 = noch draußen
            b.Kleb = (t, q) =>   // q = Verlassen 0..1: Die Marke fährt unter die Karte
            {
                var (mx, my) = Wo(t); double wurf = Aus(R.Stueck(t, 0, .12)), riss = t - RISS, ax = KX_ - KR_ * .86, ax2 = KX_ - KR_ * .8, ex = Misch(ax, mx + 6, wurf), ey = Misch(KY_, my, wurf), d = Sqrt((ex - ax) * (ex - ax) + (ey - KY_) * (ey - KY_)), duenn = Klemm(1.9 - d / 260 - Klemm(t / RISS) * .7, .5, 2);
                if (q > 0 || ruhig) { foreach (var f in lang) f.Aus(); foreach (var f in kurz) f.Aus(); }
                else
                {
                    lang[0].Setze(ax, KY_ - 6, ex, ey - 5, 7, 6 * wurf, duenn * stark, 5 * Sin(t * 24) * (1 - Klemm(t / .5)) - 5, riss); if (zahl > 1) lang[1].Setze(ax2, KY_ + 11, ex, ey + 7, 6, 6 * wurf, duenn * .8 * stark, 6 + 4 * Sin(t * 21 + 1), riss - .035);
                    if (zahl > 2) lang[2].Setze(ax - 2, KY_ + 2, ex, ey + 1, 5, 4 * wurf, duenn * .6 * stark, 13 + 5 * Sin(t * 19 + 2), riss + .03); if (zahl > 3) lang[3].Setze(ax2, KY_ - 12, ex, ey - 9, 5, 4 * wurf, duenn * .6 * stark, -14 + 5 * Sin(t * 22 + 3), riss - .06);
                    double zx_ = zielX + r + 12 + b.Zug(t) * 64, zy_ = y + b.Zug(t) * 34, rk = t - .62;
                    for (int i = 0; i < 2; i++) { if (t < .14 || rk > .13) kurz[i].Aus(); else kurz[i].Setze(mx + r - 2, my + (i == 1 ? 7 : -7), zx_ - 3, zy_ + (i == 1 ? 9 : -9), 4, 3, Klemm(1.7 - (t - .14) * 3, .35, 2), i == 1 ? 2 : -2, rk - i * .04); }
                }
                double satt = t > .22 && !ruhig ? Exp(-(t - .22) * 5) : 0, pr = r + .9 + satt * 5;
                if (!(still && q == 0))   // steht alles, wird der Rand nicht mehr neu gerechnet
                {
                    var w = new Weg(); if (t <= .1 && !ruhig) { double k = Max(.01, 8.5 * wurf); w.M(ex - k, ey).a(k, true, false, 2 * k, 0).a(k, true, false, -2 * k, 0); }
                    else for (int i = 0; i < 28; i++) { double a = i / 28.0 * 2 * PI, rr = pr + satt * 2.6 * Sin(a * 5 + t * 14) + .9 * Sin(a * 3 + 1), px = mx + Cos(a) * rr, py = my + Sin(a) * rr; if (i == 0) w.M(px, py); else w.L(px, py); }
                    pfuetze.D = w.Z(); still = t > 2 && satt < .001;
                }
                pfuetze.Deck = Misch(.5, 1, satt) * (1 - Klemm(q * 3)) * (ruhig ? Klemm(t / .24) : 1) * Je(1, 0);
                double gr = ruhig ? 1 : Misch(.55, 1, Federweg(t - .06, .4, .6)), hin = Sinus(q); marke.Lage(F2(Misch(mx, kx.V, hin)), F2(Misch(my, ky.V, hin) + Sin(hin * PI) * 10), F2(-200 * hin), F2(gr * Misch(1, .3, hin))); marke.Deck = Klemm(ruhig ? t / .24 : (t - .03) / .07);
                if (spiral && h.Bild == null) bild.Lage(0, 0, F2(Isl.T * 70 % 360));
            };
            b.Kleb(0, 0); b.Immer.Add(zeit => { double t = b.Zt = zeit * b.ZugTempo; b.Kleb(t, 0); double z = b.Zug(t); foreach (var e in b.Zeilen) e.Lage(F2(z * 64), F2(z * 34)); });
        }
        /// <summary>Zeile, die am Symbol klebt und mit ihm herangezogen wird.</summary>
        Kn Gezogen(Bx b, Kn e) { b.Zeilen.Add(e); Stueck_(b, b.Ruhig ? .06 : .2 / b.ZugTempo, p => e.Deck = p, b.Ruhig ? .24 : .16 / b.ZugTempo); return e; }

        /// <summary>Zäher Faden: an den Enden dick, in der Mitte dünn, mit goldenem Kern; reißt er, bleiben zwei Tropfen an Stielen.</summary>
        sealed class Faden
        {
            readonly Kn haut, kern;
            public Faden(Totk t, Kn g) { haut = t.Fl(g, null, "hi-g"); kern = t.Li(g, null, "hi-o", 1.1); }
            /// <summary>ea, eb = Dicke an den Enden, halb = in der Mitte, bog = Durchhang, riss = Sekunden seit dem Abreißen (negativ = hält noch).</summary>
            public void Setze(double ax, double ay, double bx, double by, double ea, double eb, double halb, double bog, double riss)
            {
                double L = Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)); if (L == 0) L = 1;
                if (riss < 0)
                {
                    if (L < .5) { Aus(); return; } double ux = (bx - ax) / L, uy = (by - ay) / L, nx = -uy, ny = ux, c = halb * 1.33 - (ea + eb) / 6, x1 = ax + ux * L * .3, y1 = ay + uy * L * .3, x2 = bx - ux * L * .3, y2 = by - uy * L * .3; Point P(double x, double y, double n) => new Point(x + nx * n, y + ny * n);
                    Point a = P(ax, ay, ea), c1 = P(x1, y1, c + bog), c2 = P(x2, y2, c + bog), b = P(bx, by, eb), b2 = P(bx, by, -eb), c3 = P(x2, y2, -c + bog), c4 = P(x1, y1, -c + bog), a2 = P(ax, ay, -ea);
                    haut.D = new Weg().M(a.X, a.Y).C(c1.X, c1.Y, c2.X, c2.Y, b.X, b.Y).L(b2.X, b2.Y).C(c3.X, c3.Y, c4.X, c4.Y, a2.X, a2.Y).Z(); kern.D = new Weg().M(ax, ay).Q((ax + bx) / 2 - (by - ay) / L * bog * 1.5, (ay + by) / 2 + (bx - ax) / L * bog * 1.5, bx, by); haut.An = kern.An = true; return;
                }
                kern.An = false; double l = L * .5 * Exp(-11 * riss) * (1 + .25 * Sin(riss * 38)); haut.An = l >= 1.2; if (l < 1.2) return;
                double t = Min(2.6, 1 + l * .05); var w = new Weg(); Stummel(w, ax, ay, bx, by, ea * .8, l, t); Stummel(w, bx, by, ax, ay, eb * .8, l, t); haut.D = w;
            }
            static void Stummel(Weg w, double ax, double ay, double bx, double by, double e, double L, double tr)
            {
                double l = Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)); if (l == 0) l = 1; double ux = (bx - ax) / l, uy = (by - ay) / l, nx = -uy, ny = ux; Point P(double s, double n) => new Point(ax + ux * s + nx * n, ay + uy * s + ny * n);
                Point p = P(0, e), a = P(L * .3, e * .3), b = P(L * .55, .5), c = P(L, tr), d = P(L, -tr), f = P(L * .55, -.5), g = P(L * .3, -e * .3), h = P(0, -e); w.M(p.X, p.Y).C(a.X, a.Y, b.X, b.Y, c.X, c.Y).A(tr, true, false, d.X, d.Y).C(f.X, f.Y, g.X, g.Y, h.X, h.Y).Z();
            }
            public void Aus() { haut.An = kern.An = false; }
        }

        /// <summary>Runder Knopf links oben, führt zurück zur Übersicht.</summary>
        internal virtual void ZurueckKnopf(Bx b)
        {
            var f = Dauer(b, "zurueck", 0, .24, .8); var z = Isl.El("left:18px;top:14px;width:28px;height:28px", b.K); z.Geh = "start"; var hof = Hofbei(z, q => Hof(Kr(q, 14, 14, 13.2, "g"), 5)); Kr(z, 14, 14, 13.2, "kapsel", "ra", 1.2);
            var p = Li(z, Weg.Aus("M16.4,8.6 L10.8,14 L16.4,19.4"), "w", 2); p.Attr("stroke-linejoin", "round"); z.Rein = () => f.Ziel(1); z.Raus = () => f.Ziel(0); Stueck_(b, .1, Sanft(z)); b.Immer.Add(t => { hof(f.V); p.Lage(F2(-2 * f.V), 0); });
        }

        // ================= Inhalte =================
        public override void Inhalt(Box box, string zustand, Seite seite)
        {
            var b = NeueBox(box);
            switch (Insel.Art(zustand))
            {
                case "maus": case "musikm": case "mehr": Mehr(b, Insel.Art(zustand)); break;
                case "ruhe": if (!HatWetter(D) && !HatTag) Text(b, D.HatAkku ? 98 : 62, 10, D.Jetzt.ToString(D.HatAkku ? "d. MMM" : "ddd, d. MMM", System.Globalization.CultureInfo.GetCultureInfo("de-DE")), 12, "t2", "", .1, 4, D.HatAkku ? 66 : 102); break;
                case "hinweis": Hinweis(b); break;
                case "warten": Warten(b); break;
                case "musik": Musik(b); break;
                case "laden": Laden(b); break;
                case "start": Start(b); break;
                case "wetter": WetterSeite(b); break;
                case "seite": SeiteBauen(b, seite ?? new Seite(zustand.Substring(2), "", "kreis")); break;
            }
            if (Pro) EbenenMarke(b);
        }
        /// <summary>Wochentag und Datum; an Festtagen oben der Gruß und darunter das kurze Datum, wenn er hineinpasst.</summary>
        (string Tag, string Dat, bool Gruss) Tagtext(double px, double platz)
        {
            int i = D.Datum.IndexOf(", "); string tag = i < 0 ? D.Datum : D.Datum.Substring(0, i), dat = i < 0 ? "" : D.Datum.Substring(i + 2);
            if (!string.IsNullOrEmpty(D.Gruss) && Isl.El(I($"font-size:{px}px;") + TEXT + FETT, null, D.Gruss).Textbreite <= platz) return (D.Gruss, i < 2 ? dat : tag.Substring(0, 2) + ", " + dat, true); return (tag, dat, false);
        }
        /// <summary>Obere Zeile von zweien; fehlt die untere, steht sie allein in der Mitte der Höhe.</summary>
        static double Mittig(double oben, double hoch, double px, string unten) => string.IsNullOrEmpty(unten) ? hoch / 2 - px * .625 - .3 : oben;

        void Hinweis(Bx b)
        {
            var n = D.Nachricht; double x = b.B.M.W - 300; Heranziehen(b, n, 25, 16, false); bool balken = n.Wert.HasValue; double y = balken ? -3 : 0;
            Gezogen(b, Wort(b.K, 54, Mittig(7, balken ? 43 : 50, 14.5, n.Text) + y, n.Wer, 14.5, n.Fehler ? "rot" : "w", FETT, 160 + x)); Gezogen(b, Wort(b.K, 54, 25.5 + y, n.Text, 12.5, "t2", "", 198 + x));
            if (balken) { double lang = 206 + x, yy = 46; var e = Isl.G(b.K); Energie(b, e, 63, yy, lang, b.B, n.Wert.Value, n.Fehler ? "rot" : "g"); Gezogen(b, e); }
        }
        /// <summary>Dünne Energieleitung mit hellem Kopf; der Wert federt, auch wenn neue Daten kommen.</summary>
        void Energie(Bx b, Kn wo, double x, double y, double lang, Box box, double wert, string farbe)
        {
            Li(wo, new Weg().M(x, y).h(lang), "ra2", 2.6, .6); var v = Li(wo, null, farbe, 2.6); var kopf = Hof(Kr(wo, 0, y, 2.8, "heiss"), 3, farbe); var f = Isl.Feder(Klemm(wert), .3, 1); double war = -1; b.Immer.Add(t => { double w = F2(x + lang * Klemm(f.V)); if (w == war) return; war = w; v.D = new Weg().M(x, y).L(Max(w, x + .01), y); kopf.Cx = w; });
        }

        void Warten(Bx b)
        {
            var n = D.Warten; double x = b.B.M.W - 300; Heranziehen(b, n, 25, 16, n.Z == "claude"); var (bj, bn, ganz) = Knopfbreiten(Isl); double platz = 198 + x - (ganz > 0 ? ganz + 12 : 0);
            Gezogen(b, Wort(b.K, 54, Mittig(7, 50, 14.5, n.Text), n.Wer, 14.5, "o", FETT, platz)); Gezogen(b, Wort(b.K, 54, 25.5, n.Text, 12.5, "t2", "", platz));
            void Knopf(string s, double links, double breit, bool haupt, Action tipp, double warte, string name)
            {
                var e = Isl.El(I($"left:{links}px;top:11px;width:{breit}px;height:28px;border-radius:14px"), b.K); e.Klick = tipp; var f = Dauer(b, name, 0, .24, 1); double yy = 0; var hof = Hofbei(e, q => Hof(Fl(q, Rechteck(0, 0, breit, 28, 14), "g"), 6));
                Fl(e, Rechteck(.5, .5, breit - .5, 27.5, 14), haupt ? "knopf" : "kapsel"); Li(e, Rechteck(.5, .5, breit - .5, 27.5, 14), haupt ? "g" : "ra", 1); Wort(e, 0, 6.2, s, 12.5, haupt ? "knopfText" : "w", FETT + "text-align:center;", breit); e.Rein = () => f.Ziel(1); e.Raus = () => f.Ziel(0);
                Stueck_(b, warte, p => { e.Deck = p * 2; yy = (1 - p) * 30; e.Lage(0, F2(yy)); }, .24, t => Federweg(t, .42, .62)); b.Immer.Add(t => { e.Lage(0, F2(yy), 0, F2(1 + .04 * f.V)); hof(f.V * .8); });
            }
            double re = 248 + x; if (bj > 0) { Knopf(n.JaText, re - bj, bj, true, n.Ja, .32, "ja"); re -= bj + 7; } if (bn > 0) Knopf(n.NeinText, re - bn, bn, false, n.Nein, .36, "nein");
            var puls = b.Puls = Kr(kleber, -b.B.M.W / 2 + 29, 25, 16.5, null, "o", 2); b.Extra.Add(puls); b.Immer.Add(t => { double p = Klemm(t > .9 ? (t - .9) % 2.2 / 1.1 : 1); puls.Rund = 16.5 + 6 * Aus(p); puls.Dick = Max(.01, 2 * (1 - p)); puls.Deck = 1 - p; });
        }

        void Musik(Bx b)
        {
            var m = D.Musik; Text(b, 72, Mittig(3, 36, 13, m?.Wer), m == null ? "Keine Musik" : m.Titel, 13, "w", FETT, .14, 6, 146); if (m == null) return;
            Text(b, 72, 18.5, m.Wer, 11, "t2", "", .18, 6, 146);
        }
        void Laden(Bx b)
        {
            var l = D.Laden; if (Pro && !l.Akku) { LadenPro(b, l); return; } if (l.Akku) { Text(b, 72, Mittig(3, 36, 13, l.Text), l.Wer, 13, "w", FETT, .14, 6, 78); Text(b, 72, 18, l.Text, 12, "g", ZAHL + FETT, .2, 6, 78); return; }
            Text(b, 16, Mittig(3, 36, 13, l.Text), l.Wer, 13, l.Fehler ? "rot" : "w", FETT, .14, 6, 134); Text(b, 16, 18.5, l.Text, 11.5, l.Fehler ? "rot" : "g", FETT, .2, 6, 134);
        }

        void Start(Bx b)
        {
            bool wetter = HatWetter(D); double re = (MitZelle ? 166 : D.HatAkku ? 190 : 270) + DX; var (tag, dat, gruss) = Tagtext(13.5, re); Text(b, 124, 15, tag, 13.5, gruss ? "o" : "w", FETT, .16, 6, re); Text(b, 124, 32, dat, 12.5, "t2", "", .19, 6, re);
            if (MitZelle) Batteriereihe(b, 356 + DX, 23, "s:battery", .14);
            if (D.HatAkku) Text(b, (MitZelle ? 321 : 328) + DX, MitZelle ? 35 : 38, D.Akku + " %", 11.5, MitZelle ? D.Akku < 20 ? STROM_KNAPP : "#6FD6FF" : "g", ZAHL + FETT + "width:70px;text-align:center;", .2, 4);
            double y0 = wetter ? 92 + DY * .35 : 66, breit = (wetter ? 196 : 300) + DX, ab = 22 + DY * .12; int i = 0;
            double tx = Max(56, 24 + Isl.El("font-size:13px;line-height:20px;" + ZAHL + FETT, null, "00:00").Textbreite);   // große Schrift: der Text rückt hinter die Uhrzeit
            foreach (var t in D.Termine.Take(3))
            {
                var z = Isl.El(I($"left:24px;top:{y0 + i * ab}px;width:{256 + DX}px;height:20px;font-size:12.5px;line-height:20px"), b.K); z.Geh = "s:calendar"; Fl(z, Weg.Aus("M5,17 C4.2,12.6 .4,11.2 .4,7.4 A4.6,4.6 0 0 1 9.6,7.4 C9.6,11.2 5.8,12.6 5,17 Z"), i > 0 ? "o" : "w"); Kr(z, 5, 7.4, 1.7, "s2");
                Wort(z, 18, 1.5, t.H + ":" + t.M.ToString("00"), 13, "w", ZAHL + FETT + "line-height:20px;"); Wort(z, tx, 0, t.Text, 12.5, "w", "line-height:20px;", breit + 56 - tx); Stueck_(b, .2 + i * .045, Sanft(z, 10)); i++;
            }
            // Freie Zeilen: was sonst gerade ansteht
            if (i == 0 && D.Statt.Count < 3) { Text(b, 24, y0 + (D.Statt.Count == 0 ? 12 : 1), "Heute keine Termine mehr", 12.5, "t2", "", .2, 10, (wetter ? 170 : 280) + DX); i = 1; }
            foreach (var q in D.Statt.Take(3 - i).ToList())
            {
                var z = Isl.El(I($"left:24px;top:{y0 + i * ab}px;width:{256 + DX}px;height:20px;font-size:12.5px;line-height:20px"), b.K); z.Klick = q.Tipp; z.Zeiger = true; Zeichne(z, q.Z, 5, 10, 14, "g", 1.6);
                var hin = string.IsNullOrEmpty(q.R) ? null : Wort(z, 0, 0, q.R, 11.5, "t2", "line-height:20px;"); double max = breit + 38 - (hin != null ? hin.Textbreite + 10 : 0); var te = Wort(z, 18, 0, q.T, 12.5, "w", "line-height:20px;", max); if (hin != null) hin.Links = 18 + Min(max, te.Textbreite) + 10;
                Stueck_(b, .2 + i * .045, Sanft(z, 10)); i++;
            }
            if (wetter) { var (was, wann) = Regen(); Text(b, 337 + DX, 108 + DY * .3, was, 13, "w", FETT, .26, 6, 80); Text(b, 337 + DX, 124 + DY * .3, wann, 12, "t2", "", .29, 6, 84); }
            // Bogen der Kacheln: ein Stück eines großen Auswahl-Rads, jede Kachel eine kleine schwebende Insel
            const double R0 = 1700; double halb = BB / 2 - 17; Point Ort(double v) => new Point(BB / 2 + v, 201 + DY - (R0 - Sqrt(R0 * R0 - v * v))); Point p0 = Ort(-halb), p1 = Ort(halb); double lang = 2 * R0 * Asin(halb / R0);
            var weg = Li(b.K, new Weg().M(p0.X, p0.Y).A(R0, false, false, p1.X, p1.Y), "ra", 1.3, .55, false); Stueck_(b, .1, p => { weg.An = p > .001; if (p >= 1) weg.Muster(null); else weg.Muster(0, lang / 2 * (1 - p), lang * p, lang); }, .4);
            b.Kacheln = true; var c = new Ct { X = b }; int n = Min(8, D.Kacheln.Count); double weit = n > 1 ? Min(72, (BB - 82) / (n - 1)) : 0;
            for (int j = 0; j < n; j++) { var f = D.Kacheln[j]; double v = j - (n - 1) / 2.0; var o = Ort(v * weit); Eiland(c, b.K, f, o.X, o.Y - 1, "k" + j, 68, j, .1 + Abs(v) * .035, true).Lege(o.X, o.Y - 1); }
        }

        void WetterSeite(Bx b)
        {
            var W = D.Wetter; ZurueckKnopf(b);
            if (!HatWetter(D)) { Text(b, 56, 17, "Wetter", 18, "w", FETT, .12); Text(b, 56, 120, "Gerade ist kein Wetter da", 13.5, "t2", "", .16); if (D.Tage.Count == 0) return; }
            else
            {
                Text(b, 56, 7, W.Text, 17, "w", FETT, .12, 6, 330 + DX); Text(b, 56, 28, (string.IsNullOrEmpty(D.Ort) ? "" : D.Ort + " · ") + "gefühlt " + W.Gefuehlt + "° · Wind " + W.Wind + " km/h", 11.5, "t2", "", .15, 6, 330 + DX);
                var (was, wann) = Regen(); Text(b, 398 + DX, 51, was + " " + wann, 12, "g", FETT, .18, 6, 220, true);
                // Stunden und Temperaturkurve genau unter dem Band
                var l = D.Stunden.Skip(1).Take(12).ToList(); double hi = l.Max(v => v.Grad), lo = l.Min(v => v.Grad); double unten = 149 + DY * .4; double X(int i) => 46 + i * (31 + DX / 12); double Y(double g) => unten - (hi > lo ? (g - lo) / (hi - lo) : .5) * (20 + DY * .35);
                Weg Zug(Weg d, bool neu) { if (neu) d.M(X(0), Y(l[0].Grad)); for (int i = 1; i < l.Count; i++) { double m = (X(i - 1) + X(i)) / 2; d.C(m, Y(l[i - 1].Grad), m, Y(l[i].Grad), X(i), Y(l[i].Grad)); } return d; }
                var kurve = Isl.G(b.K); var flaeche = Fl(kurve, Zug(new Weg(), true).L(X(l.Count - 1), unten + 8).L(X(0), unten + 8).Z(), "url(#t-kurve)"); var bahn = Zug(new Weg(), true).Geo(); double L = new Wegtafel(bahn, false).Length; var linie = Hof(Li(kurve, bahn, "g", 2.2), 3);
                Stueck_(b, .16, p => { linie.An = p > .01; if (p >= 1) linie.Muster(null); else linie.Muster(L * p, L + 9); flaeche.Deck = p * 1.6 - .6; }, .5);
                for (int i = 0; i < l.Count; i += 2)
                {
                    int j = i; Text(b, X(i) - 13, 98, l[i].H.ToString(), 11, "t2", ZAHL + "width:26px;text-align:center;", .16 + i * .018, 5); Text(b, X(i) - 13, Y(l[i].Grad) - 17, l[i].Grad + "°", 11.5, "w", ZAHL + FETT + "width:28px;text-align:center;", .2 + i * .02, 5);
                    var p = Kr(b.K, X(i), Y(l[i].Grad), 0, i > 0 ? "g" : "w", "s2", 1.2); Stueck_(b, .22 + i * .03, q => p.Rund = 2.8 * Klemm(q), .16);
                }
            }
            // Die nächsten Tage: dieselbe Kapsel, nur hoch, mit denselben Strichen unten
            bool da = false; Stueck_(b, .05, p => { if (p <= 0 || da) return; da = true; Tagesleiste(b); }, .01);
        }
        /// <summary>Die nächsten Tage. Kommt erst ein paar Bilder nach dem Öffnen dazu (vorher ist sie unsichtbar): So bleibt der Aufbau kurz.</summary>
        /// <summary>Abstand der Wochenleiste vom Rand und ihre Rundung.</summary>
        internal virtual (double X, double Rund) Leiste => (14, 21);
        void Tagesleiste(Bx b)
        {
            int n = Min(7, D.Tage.Count); if (n == 0) return; var t = Isl.El(I($"left:{Leiste.X}px;top:{164 + DY * .45}px;width:{BB - 2 * Leiste.X}px;height:{73 + DY * .55}px;border-radius:{Leiste.Rund}px;background:var(--kapsel);border:1px solid var(--fein)"), b.K); double br = (BB - 2 * Leiste.X - 2) / n, tz = DY * .22, tg = DY * .42, ts_ = DY * .55; Stueck_(b, .14, p => { t.Deck = p * 2; t.Lage(0, F2((1 - p) * 60)); }, .24, q => Federweg(q, .46, .8));
            var ts = Isl.G(t); ts.Lage(1, 1); Fl(ts, new Weg().M(br / 2 - 5, -1.2).h(10).l_(-5, 5.6).Z(), "w");
            for (int i = 0; i < n; i++)
            {
                var v = D.Tage[i]; double m = br * (i + .5); var g = Isl.G(ts); g.Lage(m - 11, 19 + tz, 0, .917); g.Fuell = Pi("w"); if (i > 0) g.Deck = .86; g.Innen(WetterText(v.Code, true, "kapsel")); if (i > 0) Re(ts, br * i - .6, 64 + ts_, 1.2, 6, .6, "w").Deck = .5;
                Wort(ts, m - br / 2, 4, v.Tag, 12, i > 0 ? "t2" : "w", FETT + "line-height:15px;text-align:center;", br); var hoch = Wort(ts, 0, 45.5 + tg, v.Max + "°", 13, "w", ZAHL + FETT + "line-height:16px;"); var tief = Wort(ts, 0, 45.5 + tg, v.Min + "°", 13, "t2", ZAHL + "line-height:16px;"); double b1 = hoch.Textbreite, b2 = tief.Textbreite; hoch.Links = m - (b1 + b2 + 6) / 2; tief.Links = hoch.Links + b1 + 6;
            }
        }

        // ================= Übergänge =================
        static bool Rueckwaerts(string alt, string neu) => neu == "ruhe" && !MehrDaten.Ist(alt) || neu == "start" && alt != "start" && Grosser(alt);

        public override bool Wechsel(Box alt, Box neu, string von, string nach)
        {
            if (EbenenWechsel(alt, neu, von, nach)) return true; var v = boxen[alt]; v.Geht = true; var p0 = v.Teile.Select(s => s.P).ToArray(); var teile = v.Teile.ToArray();
            Isl.Lauf(v.Kacheln ? .22 : .14, q => { for (int i = 0; i < teile.Length; i++) teile[i].Setz(p0[i] * (1 - Sinus(teile[i].Kurve != null ? q : Klemm(q * 2.2)))); }, null, 0, () => { if (v.Kleb == null) Isl.Entferne(alt); });
            if (v.Kleb != null) Isl.Lauf(.3, q => { v.Kleb(v.Zt, Max(.001, q)); if (v.Puls != null) v.Puls.Deck = 0; }, null, 0, () => Isl.Entferne(alt));
            return true;
        }

        public override void Uebergang(string alt, string neu)
        {
            string art = Insel.Art(neu); bool glatt = art == "hinweis" || art == "warten" || art == "laden" || art == "ruhe"; var seite = Isl.Box.Seite;
            if (alt == null) { Schicke(neu, seite, .42, 1); foreach (var f in fKarte.Concat(fBand).Concat(fZeit).Concat(fZellen).Concat(fGrad)) f.Setze(f.Z); } else Schicke(neu, seite, glatt ? .38 : .42, glatt ? 1 : .78);
            SetzeInstrument(InstrumentVon(neu, seite), alt == null); Stimmung(); himmel.Ziel(Himmel(neu, art == "start" ? .45 : art == "wetter" ? 1 : art == "seite" ? .72 : 0), .7, 1); tagDa?.Ziel(art == "ruhe" && HatTag ? 1 : 0); if (alt == null) tagDa?.Setze(tagDa.Z); bo.Ziel(0, .5, .8);
            karteGreif.Geh = Grosser(neu) ? art == "start" ? Isl.Wahl.KartenSeite(D) : "start" : null; ladeLauf?.Stopp(); ladeLauf = null;
            // Baukasten-Enthüllung: Das Gerüst nimmt die alte Fläche weg, hier gehen nur Marke und Faden mit
            foreach (var b in boxen.Values.ToList()) { if (b.B == Isl.Box || b.Geht) continue; b.Geht = true; var x = b; if (x.Extra.Count > 0) Isl.Lauf(.2, q => x.Kleb?.Invoke(x.Zt, Max(.001, q)), null, 0, () => { foreach (var e in x.Extra) e.Fort(); }); }
            if (alt == null) return; if (boxen[Isl.Box].Sofort) himmel.Setze(himmel.Z);
            if (neu == "laden" && D.Laden.Akku) { double v0 = voll.V; ladeLauf = Isl.Lauf(1.5, p => { double t = p * 1.5; voll.Setze(t < .2 ? Misch(v0, 0, Sinus(t / .2)) : AkkuVoll * Weich(R.Stueck(t, .26, 1.5))); }, null, 0, () => ladeLauf = null); } else voll.Ziel(AkkuVoll, .5, 1);
            if (Isl.Ruhig || Pro) return; if (Rueckwaerts(alt, neu)) { if (Baukasten.Eigen(Isl, "auf")) Spule(alt); bo.G -= 26; } else if (LagenVon(Isl, neu, seite).Band != null) bo.G += neu == "maus" ? 12 : 22;
        }
        /// <summary>Was die Zellen gerade tun: im Takt schlagen, laden oder still den Akku zeigen.</summary>
        void Stimmung() { takt.Ziel(Isl.Zustand is "musik" or "musikm" && D.Musik?.Spielt == true ? 1 : 0, .5, 1); ladung.Ziel(Isl.Zustand == "laden" && D.Laden.Akku || D.HatAkku && D.Laedt ? 1 : 0, .5, 1); }

        /// <summary>Zeit zurückspulen: Eine Spirale läuft rückwärts und zieht sich in die Karte hinein.</summary>
        void Spule(string alt)
        {
            double tempo = Wahl.Auf.Tempo, menge = Wahl.Auf.Menge; bool weit = Grosser(alt); var g = Hof(Isl.G(wirbel), 4, "au-g"); double R1 = weit ? 420 : 200, sek = (weit ? .62 : .46) / tempo; double[] breit = { 3.2, 2.2, 1.4, 1.4, 1.8, 1.8, 1.2, 1.2 }; int zahl = (int)Round(Klemm(4 * menge, 2, 8));
            var arme = (zahl == 4 ? new[] { (0, "au-g"), (PI, "au-g"), (PI / 2, "au-o"), (PI * 1.5, "au-o") } : Enumerable.Range(0, zahl).Select(i => (i * 2 * PI / zahl, i % 2 == 1 ? "au-o" : "au-g")).ToArray()).Select(q => Li(g, Spirale(1.7, 8, 100, q.Item1, 1.5), q.Item2, 1)).ToArray();
            rueckLauf?.Stopp(); double v0 = rueck; rueckLauf = Isl.Lauf((weit ? .7 : .55) / tempo, p => rueck = p >= 1 ? 0 : Misch(v0, -360, Sinus(p)));
            Isl.Lauf(sek, p => { double q = Sinus(p), s = Max(.02, R1 / 100 * Pow(1 - q, 1.25)); g.Lage(kx.V, ky.V, -330 * q, s); for (int i = 0; i < arme.Length; i++) arme[i].Dick = breit[i] / s; g.Deck = Klemm(p / .12) * .8; }, null, 0, g.Fort);
        }

        // ================= Neue Daten, neue Wahl =================
        public override void Frisch()
        {
            if (Isl.NurKreis) return; uhr.Text = D.Zeit; GradText(); BandDaten(); NadelDaten(); TagNeu(); tagDa?.Ziel(Insel.Art(Isl.Zustand ?? "") == "ruhe" && HatTag ? 1 : 0); Stimmung(); if (ladeLauf == null) voll.Ziel(AkkuVoll, .5, 1);
            if (Isl.Zustand == null) return; Schicke(Isl.Zustand, Isl.Box?.Seite, .38, 1); if (Insel.Art(Isl.Zustand) != "seite") SetzeInstrument(InstrumentVon(Isl.Zustand, Isl.Box?.Seite));
        }
        public override void Gewaehlt(string was)
        {
            if (was == "welt") { SetzeWelt(); SetzeLand(); } if (was == "welt" || was == "karte") SetzeInstrument(InstrumentVon(Isl.Zustand, Isl.Box?.Seite));
        }
    }
}
