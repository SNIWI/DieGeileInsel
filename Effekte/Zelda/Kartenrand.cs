using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using static System.Math;

namespace DynamicIsland.Zelda
{
    /// <summary>
    /// Die runde Karte mit Nutzen (Breath of the Wild und Tears of the Kingdom): Ihr Rand ist die Uhr der nächsten Stunden, mit Pins für alles, was noch kommt.
    /// Pins antippen öffnet die Seite, eine freie Uhrzeit setzt einen Merker, das Mausrad blättert, die Mitte öffnet Seite oder Schnellrad.
    /// Gerechnet wird in Kartenmaßen: Mitte 0,0 und Halbmesser 100. Regeln stehen in Services/Kartenrand.cs.
    /// </summary>
    public sealed class Kartenrand
    {
        readonly Insel isl; readonly bool raute; readonly Func<string, string> farbe; readonly string schrift; readonly Func<(double X, double Y, double R)> mitte;
        readonly Kn g, stunden, bogen, zeiger, pinG, greif, geist, tafel, unten, punkte; readonly Kn[] wellen = new Kn[2], texte = new Kn[3];
        readonly Feder da, info, bis;
        sealed class Pin { public RimPin P; public double Min, Ab; public bool Innen; public Kn G, Punkt; public Point Ort; }
        List<Pin> pins = new List<Pin>(); string pinKey = "?", stundenKey = "?", punkteKey = "?", bogenKey = "?", untenKey = "?", tafelKey = "?";
        RimPin drauf; int frei = -1; Point? maus; bool nachsehen; bool start, tag; DateTime rollt; Lauf schlag; double schlagT = -1, schlagTakt = 1; int schlaege = 2;

        MapRim Look => isl.Wahl.Rand; Daten D => isl.D;
        public bool An => Look.On;
        public (double X, double Y, double R) Mitte => mitte();
        double Jetzt => Floor(D.Jetzt.TimeOfDay.TotalMinutes);
        /// <summary>Winkel des Zeigers in der Mitte, in Grad von oben.</summary>
        public double Zeiger => Rim.Angle(Jetzt, Look.Hours);

        static double K(double v) => R.Klemm(v); static double M(double a, double b, double t) => R.Misch(a, b, t); static double S(double t, double a, double b) => R.Stueck(t, a, b);
        static string I(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);
        static double Z1(double v) => Round(v * 10) / 10;
        static Point Ort(double grad, double r) { double a = (grad - 90) * PI / 180; return new Point(Cos(a) * r, Sin(a) * r); }
        Brush F(string f) => isl.Pinsel(f[0] == '#' ? f : farbe(f));
        string FarbeVon(RimPin p) => Look.Colors.TryGetValue(p.Kind, out var c) && Lesbar(c) ? c : p.Kind switch { "termin" => "o", "eigen" => "t", "akku" => "rot", _ => "a" };
        static bool Lesbar(string hex) => hex != null && hex.Length == 7 && hex[0] == '#' && hex.Skip(1).All(Uri.IsHexDigit);

        /// <summary>farbe übersetzt a, o, t, t2, tief und rot in die Farben des Spiels; mitte sagt, wo die Karte gerade ist (in Maßen der Form).</summary>
        public Kartenrand(Insel isl, bool raute, string schrift, Func<string, string> farbe, Func<(double, double, double)> mitte)
        {
            this.isl = isl; this.raute = raute; this.schrift = schrift; this.farbe = farbe; this.mitte = mitte;
            da = isl.Feder(0, .4, 1); info = isl.Feder(0, .24, 1); bis = isl.Feder(0, .5, 1);
            g = isl.G(isl.Vorne); for (int i = 0; i < 2; i++) { wellen[i] = isl.Svg("circle", g, "r", 100, "fill", "none", "opacity", 0); }
            stunden = isl.G(g); bogen = Strich(g, null, F("t"), 5); zeiger = isl.Svg("path", g, "d", "M0,-99 L-6,-86 Q0,-89 6,-86 Z", "fill", farbe("t")); pinG = isl.G(g);
            greif = isl.Svg("circle", g, "r", 100); greif.Fuell = Brushes.Transparent; greif.Ueber = Ueber; greif.Raus = () => { maus = null; Waehle(null, -1); }; greif.Rad = Rolle;
            geist = isl.G(g); geist.Faengt = false; geist.Deck = 0;
            var gk = isl.Svg("circle", geist, "r", 10, "fill", farbe("t"), "fill-opacity", .25, "stroke", farbe("t"), "stroke-width", 2, "stroke-dasharray", "3.4 3"); Strich(geist, "M0,-4.5 V4.5 M-4.5,0 H4.5", F("t"), 2);
            tafel = isl.G(g); tafel.Faengt = false; tafel.Deck = 0; isl.Svg("circle", tafel, "r", 70, "fill", farbe("tief"), "fill-opacity", .93);
            foreach (var (i, y, px, b, f) in new[] { (0, -22.0, 30.0, 700, "a"), (1, 6, 16.5, 600, "t"), (2, 28, 15, 400, "t2") }) texte[i] = Text(tafel, y, px, b, f);
            unten = Text(g, 57, 16.5, 600, "t"); unten.Strich = F("tief"); unten.Dick = 4; unten.Attr("paint-order", "stroke"); unten.Attr("stroke-linejoin", "round"); unten.Faengt = false;
            punkte = isl.G(g);
        }
        Kn Text(Kn wo, double y, double px, int fett, string f) { var k = isl.Svg("text", wo, "y", y + px * .36, "text-anchor", "middle", "style", schrift + I($"font-weight:{fett};font-size:{px}px")); k.Fuell = F(f); return k; }
        Kn Strich(Kn wo, string d, Brush b, double dick) { var k = isl.Svg("path", wo, "fill", "none", "stroke-linecap", "round", "stroke-linejoin", "round"); if (d != null) k.Attr("d", d); k.Strich = b; k.Dick = dick; return k; }
        static void Kuerze(Kn t, string s, double max) { t.Text = s; for (int n = s.Length; n > 1 && t.Textbreite > max;) t.Text = s.Substring(0, --n).TrimEnd() + "…"; }

        // ================= Teile, die sich selten ändern =================
        void BaueStunden(MapRim l)
        {
            string k = l.Ticks + l.Hours; if (k == stundenKey) return; stundenKey = k; stunden.Leeren(); if (l.Ticks == "off") return;
            for (int i = 0; i < 12; i++)
            {
                bool gross = i % 3 == 0; double w = i * 30; var b = F(gross ? "t" : "t2"); double deck = gross ? .9 : .55;
                if (l.Ticks == "numbers" && gross)
                {
                    var o = Ort(w, 78); int h = l.Hours == 24 ? (12 + i * 2) % 24 : i == 0 ? 12 : i; var t = isl.Svg("text", stunden, "x", o.X, "y", o.Y + 4.7, "text-anchor", "middle", "style", schrift + "font-weight:700;font-size:13px"); t.Fuell = b; t.Text = h.ToString(); t.Deck = deck; continue;
                }
                if (l.Ticks == "dots") { var o = Ort(w, 92); var p = isl.Svg("circle", stunden, "cx", o.X, "cy", o.Y, "r", gross ? 2.6 : 1.6); p.Fuell = b; p.Deck = deck; continue; }
                var s = Strich(stunden, gross ? "M0,-87 V-95" : "M0,-90 V-95", b, gross ? 2.6 : 1.6); s.Lage(0, 0, w); s.Deck = deck;
            }
        }
        void BauePins(MapRim l)
        {
            string k = l.Hours + l.Size + D.Jetzt.Date.DayOfYear + string.Join("|", D.Pins.Select(p => p.Stand + FarbeVon(p))); if (k == pinKey) return; bool erstes = pinKey == "?"; pinKey = k;
            var alt = pins; pins = new List<Pin>(); pinG.Leeren(); bool neu = false; double z = l.Size == "small" ? .8 : l.Size == "big" ? 1.25 : 1;
            foreach (var p in D.Pins)
            {
                var war = alt.FirstOrDefault(q => q.P.Kind == p.Kind && q.P.Text == p.Text); var q = new Pin { P = p, Min = Rim.Minutes(p.At, D.Jetzt), Ab = war?.Ab ?? (erstes ? -9 : isl.T), G = isl.G(pinG) }; neu |= war == null; pins.Add(q);
                var b = F(FarbeVon(p)); var i = isl.G(q.G); i.Lage(0, 0, 0, z); var kopf = raute ? isl.Svg("path", i, "d", "M0,-12 L12,0 L0,12 L-12,0 Z") : isl.Svg("circle", i, "r", 11); kopf.Fuell = F("tief"); kopf.Strich = b; kopf.Dick = 2.4;
                Strich(i, Zeichen.Linie(p.Icon), b, 2.6).Lage(-6.4, -6.4, 0, .533); q.Punkt = isl.Svg("circle", q.G, "r", 11); q.Punkt.Fuell = b;
            }
            var innen = Rim.Inner(pins.Select(q => q.Min).ToList(), l.Hours); for (int i = 0; i < pins.Count; i++) pins[i].Innen = innen[i];
            if (pins.Count > 0) { double b = Max(1, pins[0].Min - Jetzt); if (erstes || alt.Count == 0) bis.Setze(b); } else bis.Setze(0);
            if (neu && !erstes) isl.Lauf(.4, _ => { });
            nachsehen = true;   // unter der stehenden Maus kann jetzt etwas anderes liegen, z. B. der gerade gesetzte Merker
            if (drauf != null) { var n = pins.FirstOrDefault(q => q.P.Kind == drauf.Kind && q.P.At == drauf.At)?.P; if (n == null) Waehle(null, -1); else drauf = n; }
        }
        List<string> Reihe => Rim.Turn(Look, isl.Wahl.Karte, D.Wetter != null && D.Stunden.Count > 0 ? "" : "wetter", D.HatAkku ? "" : "akku", D.Musik != null ? "" : "musik", D.Timer != null ? "" : "timer");
        void BauePunkte(MapRim l)
        {
            var r = Reihe; string k = l.Dots && r.Count > 1 ? isl.Wahl.Karte + string.Join(",", r) : ""; if (k == punkteKey) return; punkteKey = k; punkte.Leeren(); if (k == "") return;
            for (int i = 0; i < r.Count; i++)
            {
                string f = r[i]; double x = (i - (r.Count - 1) / 2.0) * 11, y = raute ? 111 : 113; var p = isl.Svg("circle", punkte, "cx", x, "cy", y, "r", 2.8, "fill", farbe("t"), "opacity", f == isl.Wahl.Karte ? 1 : .35);
                p.Griff = new Rect(x - 5.5, y - 8, 11, 16); p.Klick = () => isl.KarteZeigt?.Invoke(f);
            }
        }

        // ================= Maus =================
        double Winkel(Point p) => (Atan2(p.Y, p.X) * 180 / PI + 90 + 360) % 360;
        void Ueber(Point p)
        {
            var l = Look; maus = p; if (!start || !tag) { Waehle(null, -1); return; }
            double r = Sqrt(p.X * p.X + p.Y * p.Y), gr = l.Size == "small" ? 12 : l.Size == "big" ? 17 : 14;
            var q = pins.Where(x => (x.Ort - p).Length < gr).OrderBy(x => (x.Ort - p).Length).FirstOrDefault();
            if (q == null && r >= 66) { double w = Winkel(p); q = pins.Where(x => Abstand(Rim.Angle(x.Min, l.Hours), w) < (x.Innen ? 3 : 8)).OrderBy(x => Abstand(Rim.Angle(x.Min, l.Hours), w)).FirstOrDefault(); if (q == null && l.Marks) { Waehle(null, Rim.At(w, Jetzt, l.Hours)); return; } }
            Waehle(q?.P, -1);
        }
        static double Abstand(double a, double b) { double d = Abs(a - b) % 360; return Min(d, 360 - d); }
        /// <summary>Was unter der Maus liegt: ein Pin, eine freie Uhrzeit oder nichts (die Mitte). Danach richtet sich, was ein Klick tut.</summary>
        void Waehle(RimPin p, int min)
        {
            if (p != drauf || min != frei) { drauf = p; frei = min; info.Ziel(p != null || min >= 0 ? 1 : 0); }
            greif.Klick = null; greif.Geh = null; greif.Rechts = null; if (!start) return;
            if (p != null) { if (p.Go != null) greif.Geh = p.Go; else greif.Klick = () => { }; if (p.Kind == "eigen") greif.Rechts = () => { Waehle(null, -1); isl.MerkerWeg?.Invoke(p.At); }; }
            else if (min >= 0) greif.Klick = () => { Waehle(null, -1); isl.MerkerNeu?.Invoke(D.Jetzt.Date.AddMinutes(min)); };
            else if (Look.Click == "wheel" && D.Rad.Count > 0) greif.Klick = OeffneRad; else greif.Geh = isl.Wahl.KartenSeite(D);
        }
        bool Rolle(double d)
        {
            if (!start || !Look.Scroll || rad != null) return false; var r = Reihe; if (r.Count < 2) return false; if (DateTime.UtcNow < rollt) return true;
            rollt = DateTime.UtcNow.AddMilliseconds(230); Waehle(null, -1); isl.KarteZeigt?.Invoke(Rim.Next(r, isl.Wahl.Karte, d < 0 ? 1 : -1)); return true;
        }

        // ================= Puls =================
        /// <summary>Eine kurze Folge von Schlägen. Dazwischen darf alles schlafen.</summary>
        public void Schlage()
        {
            var p = Rim.Beats(D.Pins, Look, D.Jetzt); if (p == null || schlag != null || isl.Ruhig) return;
            schlagTakt = Rim.Beat(Rim.Near((p.At - D.Jetzt).TotalMinutes, Look.PulseFrom)); schlaege = Look.Pulse == "strong" ? 3 : 2; double sek = schlagTakt * (schlaege + .22);
            schlag = isl.Lauf(sek, q => schlagT = q * sek, null, 0, () => { schlag = null; schlagT = -1; });
        }

        // ================= In jedem Bild =================
        public void Male(bool zeigtTag)
        {
            var l = Look; var (x, y, r) = mitte(); string art = Insel.Art(isl.Zustand ?? "ruhe"); bool warStart = start; start = art == "start"; tag = zeigtTag; double gross = S(r, 34, 60);
            if (rad != null) MaleRad();
            da.Ziel(l.On && zeigtTag && (l.Small || Insel.Gross(isl.Zustand ?? "ruhe")) ? 1 : 0, zeigtTag ? .4 : .16, 1); double d = K(da.V);
            greif.An = start && rad == null; bool pz = start && rad == null; punkte.An = pz && gross > .01; if (pz) { BauePunkte(l); punkte.Deck = gross; }
            if (start != warStart) Waehle(null, -1); else if (start && drauf == null && frei < 0) Waehle(null, -1);
            g.An = d > .005 || pz; if (!g.An) return; g.Lage(Z1(x), Z1(y), 0, r / 100);
            bool rand = d > .005; foreach (var k in new[] { stunden, bogen, zeiger, pinG }) k.An = rand; if (!rand) { tafel.Deck = geist.Deck = unten.Deck = 0; foreach (var k in wellen) k.Deck = 0; return; }
            BaueStunden(l); BauePins(l); double jetzt = Jetzt; var erst = pins.FirstOrDefault(); if (erst != null) bis.Ziel(Max(1, erst.Min - jetzt)); double b = bis.V;
            stunden.Deck = d * gross; zeiger.Deck = d * gross; zeiger.Lage(0, 0, Z1(Rim.Angle(jetzt, l.Hours)));
            double runde = Rim.Round(l.Hours), lang = erst == null || !l.Arc ? 0 : K(b / runde) * 360, von = Rim.Angle(jetzt, l.Hours); string bk = I($"{von:0.0}|{lang:0.0}");
            if (bk != bogenKey) { bogenKey = bk; bogen.D = lang <= 0 ? null : Weg.Aus(Bogen(von, von + Max(.8, Min(359, lang)), 91)); } bogen.Strich = F(raute ? "o" : "a"); bogen.Dick = Z1(M(9, 5, gross)); bogen.Deck = d * M(1, .9, gross);
            // Pins
            double t = schlagT, kraft = Rim.Power(l.Pulse), puls = t < 0 || t >= schlaege * schlagTakt ? 0 : Max(0, 1 - t % schlagTakt / Min(schlagTakt, .9)); var schlaegt = t < 0 ? null : Rim.Beats(D.Pins, l, D.Jetzt);
            for (int i = pins.Count - 1; i >= 0; i--)
            {
                var q = pins[i]; bool e = q == erst, wahl = drauf == q.P; double auf = 1; if (q.Ab >= 0) { double v = K((isl.T - q.Ab) / .35); auf = v < 1 ? R.Aus(v) * (1 + .25 * Sin(PI * v)) : 1; }
                q.Ort = Ort(Rim.Angle(e ? jetzt + b : q.Min, l.Hours), M(92, q.Innen ? 60 : 86, gross)); double gr = M(e ? 1.15 : .8, wahl ? 1.35 : 1, gross) * d * auf * (q.P == schlaegt ? 1 + .3 * puls * kraft : 1);
                q.G.Lage(Z1(q.Ort.X), Z1(q.Ort.Y), 0, Max(.001, Round(gr * 1000) / 1000)); q.G.Deck = d * M(e ? 1 : .8, (drauf != null || frei >= 0) && !wahl ? .45 : 1, gross); q.Punkt.Deck = 1 - gross;
            }
            if (nachsehen) { nachsehen = false; if (maus is Point m) Ueber(m); }
            // Tafel in der Mitte: was der Pin unter der Maus ist
            double an = K(info.V) * d * gross; tafel.Deck = an; tafel.Lage(0, 0, 0, Round(M(.86, 1, K(info.V)) * 100) / 100);
            if (drauf != null || frei >= 0)
            {
                double m = drauf != null ? Rim.Minutes(drauf.At, D.Jetzt) : frei; string w = drauf == null ? "Merker setzen" : drauf.Text, u = drauf?.Kind == "eigen" ? "Rechtsklick löscht" : Rim.In(m - jetzt), tk = m + w + u;
                if (tk != tafelKey) { tafelKey = tk; texte[0].Text = Rim.Clock(m); Kuerze(texte[1], w, 134); Kuerze(texte[2], u, 134); }
            }
            string nt = Rim.Note(l.Note, erst?.P, D.Jetzt.Date.AddMinutes(jetzt)); if (nt != untenKey) { untenKey = nt; Kuerze(unten, nt, 108); } unten.Deck = nt == "" ? 0 : (1 - K(info.V)) * d * S(gross, .6, 1);
            if (frei >= 0) { var o = Ort(Rim.Angle(frei, l.Hours), 86); geist.Lage(Z1(o.X), Z1(o.Y)); geist.Deck = d; } else geist.Deck = 0;
            // Wellen
            for (int i = 0; i < 2; i++)
            {
                double q = t < 0 ? -1 : t / schlagTakt - i * .22; if (q < 0 || q >= schlaege || schlaegt == null) { wellen[i].Deck = 0; continue; } q %= 1;
                wellen[i].Rund = Z1(M(100, M(146, 117, gross), R.Aus(q))); wellen[i].Deck = kraft * d * (1 - q) * .9; wellen[i].Dick = Z1(M(5, 1, q) * M(1.8, 1, gross)); wellen[i].Strich = F(schlagTakt < 1.1 ? "o" : "a");
            }
        }
        static string Bogen(double a, double b, double r) { var p = Ort(a, r); var q = Ort(b, r); return I($"M{p.X:0.##},{p.Y:0.##} A{r},{r} 0 {(b - a > 180 ? 1 : 0)} 1 {q.X:0.##},{q.Y:0.##}"); }

        // ================= Schnellrad: acht Felder um die Mitte, gewählt wird in Richtung der Maus =================
        sealed class RadFeld { public Kn G, Flaeche, Bild; public Feld F; public Feder An; public double Winkel; }
        sealed class Rad { public Kn Wo, Dunkel, G, Wort; public Feder Auf; public Point Von, Klick; public bool Bewegt; public int N = -1; public List<RadFeld> Felder = new List<RadFeld>(); public bool Zu; public double W, H; }
        Rad rad;
        public bool RadOffen => rad != null && !rad.Zu;
        const double R0 = 47;
        public void OeffneRad()
        {
            if (rad != null || D.Rad.Count == 0) return; Waehle(null, -1); double w = isl.W.V, h = isl.H.V, r1 = Min(118, h / 2 - 4); var (mx, my, _) = mitte(); int zahl = D.Rad.Count; double teil = 360.0 / zahl;
            var q = rad = new Rad { Wo = isl.G(isl.Vorne), Auf = isl.Feder(0, .34, .86), Von = new Point(mx, my) }; q.Auf.Ziel(1); var (_, _, mr) = mitte(); q.Klick = maus is Point k0 ? new Point(mx + k0.X * mr / 100, my + k0.Y * mr / 100) : q.Von;
            q.Dunkel = isl.Svg("path", q.Wo, "fill", "#000", "opacity", 0); q.G = isl.G(q.Wo);
            for (int i = 0; i < zahl; i++)
            {
                double a0 = i * teil - teil / 2 + 1.6, a1 = i * teil + teil / 2 - 1.6; Point p0 = Ort(a0, R0), p1 = Ort(a0, r1), p2 = Ort(a1, r1), p3 = Ort(a1, R0), m = Ort(i * teil, (R0 + r1) / 2); var f = new RadFeld { G = isl.G(q.G), F = D.Rad[i], An = isl.Feder(0, .2, 1), Winkel = i * teil };
                f.Flaeche = isl.Svg("path", f.G, "d", I($"M{p0.X:0.##},{p0.Y:0.##} L{p1.X:0.##},{p1.Y:0.##} A{r1:0.##},{r1:0.##} 0 0 1 {p2.X:0.##},{p2.Y:0.##} L{p3.X:0.##},{p3.Y:0.##} A{R0},{R0} 0 0 0 {p0.X:0.##},{p0.Y:0.##} Z"), "fill-opacity", .95, "stroke", farbe("o"), "stroke-width", 1.2, "stroke-linejoin", "round");
                f.Bild = Strich(f.G, Zeichen.Linie(f.F.Z), F("t"), 1.9); f.Bild.Lage(m.X - 13, m.Y - 13, 0, 1.083); q.Felder.Add(f);
            }
            isl.Svg("circle", q.G, "r", R0 - 4, "fill", farbe("tief"), "stroke", farbe("o"), "stroke-width", 1.2); q.Wort = Text(q.G, 0, 14.5, 600, "t"); q.Wort.Text = "Schnellrad";
            q.Wo.Ueber = p => { if (!q.Bewegt && (p - q.Klick).Length < 12) return; q.Bewegt = true;   /* ein Doppelklick auf die Karte wählt nichts aus */ double dx = p.X - isl.W.V / 2, dy = p.Y - isl.H.V / 2; RadWaehle(dx * dx + dy * dy < 26 * 26 ? -1 : (int)Round(Winkel(new Point(dx, dy)) / teil) % zahl); };
            q.Wo.Klick = () => { var f = q.N < 0 ? null : q.Felder[q.N].F; RadZu(); f?.Tipp?.Invoke(); }; MaleRad();
        }
        void RadWaehle(int n) { var q = rad; if (q == null || q.Zu || q.N == n) return; q.N = n; for (int i = 0; i < q.Felder.Count; i++) q.Felder[i].An.Ziel(i == n ? 1 : 0); Kuerze(q.Wort, n < 0 ? "Schließen" : q.Felder[n].F.T, 2 * R0 - 20); }
        void RadZu() { var q = rad; if (q == null || q.Zu) return; q.Zu = true; q.Wo.Faengt = false; q.Auf.Ziel(0, .24, 1); isl.Lauf(.22, _ => { }, null, 0, () => { q.Wo.Fort(); if (rad == q) rad = null; }); }
        void MaleRad()
        {
            var q = rad; if (Insel.Art(isl.Zustand ?? "ruhe") != "start") RadZu(); double w = isl.W.V, h = isl.H.V, p = q.Auf.V, k = K(p);
            if (Abs(w - q.W) > .05 || Abs(h - q.H) > .05) { q.W = w; q.H = h; q.Dunkel.D = Weg.Rund(w, h, Min(isl.R_.V, h / 2)).Geo(); q.Wo.Griff = new Rect(0, 0, Max(0, w), Max(0, h)); }
            q.Dunkel.Deck = k * .62; q.G.Lage(M(q.Von.X, w / 2, k), M(q.Von.Y, h / 2, k), (1 - k) * -70, Max(.02, p)); q.G.Deck = S(k, .05, .5);
            foreach (var f in q.Felder) { double v = K(f.An.V); f.Flaeche.Fuell = F(v > .5 ? "a" : "tief"); f.Bild.Strich = F(v > .5 ? "tief" : "t"); var o = Ort(f.Winkel, 5 * v); f.G.Lage(o.X, o.Y); }
        }
    }
}
