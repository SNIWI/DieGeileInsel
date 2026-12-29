using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    /// <summary>Echte Feder: Ziel(wert) lenkt sie um, ohne zu springen; V = Wert jetzt.</summary>
    public sealed class Feder
    {
        public double V, Z, G, Antwort = .42, Daempf = .78; internal Box Box;
        public Feder Ziel(double z, double antwort = 0, double daempf = 0) { Z = z; if (antwort > 0) Antwort = antwort; if (daempf > 0) Daempf = daempf; return this; }
        public void Setze(double x) { V = Z = x; G = 0; }
        public bool Ruht => V == Z && G == 0;
        /// <summary>Pendelt nur zur Zierde: hält die Zeichnung nicht im schnellen Takt und kommt früher zur Ruhe.</summary>
        public bool Schmuck;
        internal void Schritt(double dt, bool ruhig)
        {
            if (Ruht) return;
            double da = ruhig ? Math.Max(1, Daempf) : Daempf, k = 2 * Math.PI / Antwort;
            for (double r = dt; r > 1e-6;) { double h = Math.Min(.004, r); G += (-k * k * (V - Z) - 2 * da * k * G) * h; V += G * h; r -= h; }
            if (Math.Abs(V - Z) < (Schmuck ? .05 : .002) && Math.Abs(G) < (Schmuck ? .3 : .01)) { V = Z; G = 0; }
        }
    }

    /// <summary>Läuft einmal von 0 bis 1. Stopp() bricht ab.</summary>
    public sealed class Lauf
    {
        internal double T, Sek; internal Action<double> Fn; internal Func<double, double> Ease; internal Action Ende; public bool Aus; internal Box Box;
        public void Stopp() => Aus = true;
    }

    /// <summary>Der Inhalt eines Zustands: eine Fläche in den Maßen des Zustands, mittig in der Form.</summary>
    public sealed class Box
    {
        public Kn K; public string Zustand; public Mass M; public Seite Seite;
        /// <summary>Wird in jedem Bild mit der Zeit seit dem Erscheinen gerufen (t, Breite, Höhe der Form jetzt).</summary>
        public readonly List<Action<double, double, double>> Takt = new List<Action<double, double, double>>();
        public void Bei(Action<double> f) => Takt.Add((t, w, h) => f(t));
        internal double Seit; internal readonly List<Feder> Federn = new List<Feder>(); internal string Bau;
        /// <summary>true, solange die Box nur wegen neuer Daten neu gebaut wird: nichts hereinfahren lassen.</summary>
        public bool Neubau;
        /// <summary>Aufräumen, wenn die Box verschwindet.</summary>
        public Action Weg;
    }

    public readonly struct Mass { public readonly double W, H, R; public Mass(double w, double h, double r = 0) { W = w; H = h; R = r > 0 ? r : h / 2; } }

    /// <summary>
    /// Motor eines Layouts: Zustände, Federn, Zeitläufe und die Ebenen Hinten, Grund, Inhalt, Vorne.
    /// Rechnet in Maßen der Zeichnung; die Bühne vergrößert das Ganze. Kennt keine Fenster und läuft darum auch ohne Island (Prüfungen, Bilder).
    /// </summary>
    public sealed class Insel
    {
        public readonly Spiel Spiel; public readonly string Key; public readonly int Nr;
        static int nr;
        public Daten D; public Wahl Wahl;
        public bool Dunkel; public double T; public double Dichte = 1.5;
        /// <summary>Vergrößerung am Ziel (Größe der großen Island). Gemerkte Bilder entstehen in dieser Auflösung.</summary>
        public double Zoom = 1;
        /// <summary>Die Island ändert gerade Form oder Zustand (sagt die Bühne). Solange darf auch Schrift als fertiges Bild mitfahren.</summary>
        public bool Faehrt;
        /// <summary>Breite und Höhe großer Seiten in Maßen der Zeichnung: Mal Zoom ergibt genau die Seite der gewohnten Island.</summary>
        public readonly double SeiteB, SeiteH;
        /// <summary>Clean oder „Bewegung reduzieren“: nichts federt nach.</summary>
        public bool Ruhig;
        /// <summary>Text eines Eingabefelds abschicken (Knopf neben der Zeile); die Bühne trägt sich hier ein.</summary>
        public Action<string> Sende;
        /// <summary>Runde Karte: anderer Inhalt gewünscht, Merker setzen und löschen; die Island trägt sich hier ein.</summary>
        public Action<string> KarteZeigt; public Action<DateTime> MerkerNeu, MerkerWeg;
        public string Zustand { get; private set; } public Box Box { get; private set; } public double Seit;
        public readonly Feder W, H, R_;
        /// <summary>So weit ist der Inhalt der Seite beim Wischen verschoben.</summary>
        public readonly Feder Zug;
        /// <summary>Dasselbe senkrecht: Ebenen der Übersicht.</summary>
        public readonly Feder Hub;
        public readonly Palette Palette = new Palette();
        public Kn Wurzel, KreisEbene, Hinten, Flaeche, Grund, Inhalt, Vorne, LichtBlatt, EffektBlatt, TeilchenBlatt;
        public readonly List<Kreis> Kreise = new List<Kreis>();
        public event Action<string> UnbekannteAngabe;
        List<Feder> federn = new List<Feder>(); List<Lauf> laeufe = new List<Lauf>(); readonly List<Box> gehende = new List<Box>(); Box imBau;
        readonly Dictionary<string, GradientBrush> verlauf = new Dictionary<string, GradientBrush>(); readonly Dictionary<string, Geometry> schnitt = new Dictionary<string, Geometry>();
        Teilchen teilchen;

        public Insel(Spiel spiel, Daten d, Wahl wahl, bool dunkel, string zustand = "ruhe", bool nurKreis = false, double seiteB = 546, double seiteH = 248)
        {
            SeiteB = seiteB; SeiteH = seiteH;
            Spiel = spiel; Key = spiel.Key; Nr = ++nr; D = d; Wahl = wahl ?? new Wahl(); Dunkel = dunkel; NurKreis = nurKreis;
            Wurzel = new Kn(this, "g", null); KreisEbene = G(Wurzel); Hinten = G(Wurzel); Flaeche = G(Wurzel); Grund = G(Flaeche); Inhalt = G(Flaeche); Vorne = G(Wurzel);
            var m = spiel.Mass(this, zustand); W = Feder(m.W); H = Feder(m.H); R_ = Feder(m.R); Zug = Feder(0, .38, 1); Hub = Feder(0, .38, 1);
            spiel.Isl = this;
            if (!nurKreis) { EffektBlatt = G(Hinten); TeilchenBlatt = G(Hinten); teilchen = new Teilchen(this); }
            Faerbe(); if (nurKreis) { spiel.BaueKreis(); return; }
            spiel.Baue(); LichtBlatt = G(Vorne); Gehe(zustand, true);
        }
        /// <summary>Nur die Farben und Ebenen für einen kleinen Kreis neben der Island.</summary>
        public readonly bool NurKreis;
        /// <summary>Schrein-Ende: Das Licht ist auf der Schwelle gelandet.</summary>
        public Action Gelandet;

        // ================= Bauen =================
        public Kn G(Kn wohin) => new Kn(this, "g", wohin);
        internal Kn Neu(string art, Kn wohin) => new Kn(this, art, wohin);
        /// <summary>Wie E.svg('path', { d: …, fill: 'none', 'stroke-width': 2 }, wohin) – Angaben paarweise: Name, Wert.</summary>
        public Kn Svg(string art, Kn wohin, params object[] werte)
        {
            var k = new Kn(this, art, wohin);
            for (int i = 0; i + 1 < werte.Length; i += 2)
            {
                var n = (string)werte[i]; var v = werte[i + 1];
                switch (v) { case null: break; case string s: k.Attr(n, s); break; case Weg w: k.D = w.Geo(); break; case Geometry g: if (n == "clip-path") k.Schnitt = g; else k.D = g; break; case Brush b: if (n == "stroke") k.Strich = b; else k.Fuell = b; break; default: k.Attr(n, Convert.ToDouble(v, CultureInfo.InvariantCulture)); break; }
            }
            return k;
        }
        /// <summary>Wie E.el('div', 'left:3px;top:4px;…', wohin, text). Alles liegt absolut.</summary>
        public Kn El(string css, Kn wohin, string text = null) { var k = new Kn(this, "div", wohin); if (css != null) k.Css(css); if (text != null) k.Text = text; return k; }

        // ================= Farben =================
        /// <summary>"var(--g1)", "url(#id)", "#RRGGBB", "rgba()", "linear-gradient(…)", "none", "currentColor".</summary>
        public Brush Pinsel(string s, Brush aktuell = null)
        {
            s = s.Trim();
            if (s == "none" || s == "" || s == "transparent") return null;
            if (s == "currentColor") return aktuell;
            var v = Farben.VarName(s);
            if (v != null) { if (!Palette.Kennt(v) && s.IndexOf(',') is int c && c > 0) return Pinsel(s.Substring(c + 1, s.LastIndexOf(')') - c - 1), aktuell); return Palette[v]; }
            if (s.StartsWith("url(")) { var id = s.Substring(s.IndexOf('#') + 1).TrimEnd(')', '"', '\''); if (verlauf.TryGetValue(id, out var g)) return g; Unbekannt(s); return null; }
            if (s.StartsWith("linear-gradient(") || s.StartsWith("radial-gradient(")) return CssVerlauf(s);
            var b = new SolidColorBrush(Farben.Lies(s)); b.Freeze(); return b;
        }
        GradientBrush CssVerlauf(string s)
        {
            string z = s.Substring(s.IndexOf('(') + 1); z = z.Substring(0, z.Length - 1); var t = new List<string>(); int tief = 0, von = 0;
            for (int i = 0; i <= z.Length; i++) { if (i < z.Length && z[i] == '(') tief++; if (i < z.Length && z[i] == ')') tief--; if (i == z.Length || z[i] == ',' && tief == 0) { t.Add(z.Substring(von, i - von).Trim()); von = i + 1; } }
            bool rund = s[0] == 'r'; double grad = 180; double cx = .5, cy = .5, rad = .707;
            if (!rund && (t[0].EndsWith("deg") || t[0].StartsWith("to "))) { grad = t[0] switch { "to right" => 90, "to left" => 270, "to top" => 0, "to bottom" => 180, _ => double.Parse(t[0].Replace("deg", ""), CultureInfo.InvariantCulture) }; t.RemoveAt(0); }
            if (rund && (t[0].Contains("at ") || t[0].StartsWith("circle") || t[0].StartsWith("ellipse"))) { int a = t[0].IndexOf("at "); if (a >= 0) { var p = t[0].Substring(a + 3).Split(' '); cx = P(p[0]); cy = p.Length > 1 ? P(p[1]) : .5; } t.RemoveAt(0); }
            static double P(string q) => q.EndsWith("%") ? double.Parse(q.TrimEnd('%'), CultureInfo.InvariantCulture) / 100 : q == "center" ? .5 : q == "left" || q == "top" || q == "0" ? 0 : 1;
            var st = t.Select((q, i) => { int l = q.LastIndexOf(' '); bool wo = l > 0 && !q.EndsWith(")"); string f = wo ? q.Substring(0, l).Trim() : q; double o = !wo ? (t.Count > 1 ? (double)i / (t.Count - 1) : 0) : P(q.Substring(l + 1)); return (o, f, 1.0); }).ToArray();
            // „transparent“ heißt bei CSS: die Nachbarfarbe, nur durchsichtig
            for (int i = 0; i < st.Length; i++) if (st[i].f == "transparent") st[i] = (st[i].o, st[i > 0 ? i - 1 : i + 1].f, 0);
            if (rund) return Radial(null, cx, cy, rad, false, st);
            double w = grad * Math.PI / 180, dx = Math.Sin(w) / 2, dy = -Math.Cos(w) / 2; return Linear(null, .5 - dx, .5 - dy, .5 + dx, .5 + dy, false, st);
        }
        /// <summary>Verlauf anlegen (wie linearGradient mit id). fest = Koordinaten in Pixeln (userSpaceOnUse), sonst 0..1 der Form.</summary>
        public LinearGradientBrush Linear(string id, double x1, double y1, double x2, double y2, bool fest, params (double Wo, string Farbe, double Deck)[] stops)
        {
            var g = new LinearGradientBrush { StartPoint = new Point(x1, y1), EndPoint = new Point(x2, y2), MappingMode = fest ? BrushMappingMode.Absolute : BrushMappingMode.RelativeToBoundingBox };
            foreach (var (wo, f, d) in stops) g.GradientStops.Add(Palette.Halt(wo, f, d)); if (id != null) verlauf[id] = g; return g;
        }
        public RadialGradientBrush Radial(string id, double cx, double cy, double r, bool fest, (double Wo, string Farbe, double Deck)[] stops, double fx = double.NaN, double fy = double.NaN)
        {
            var g = new RadialGradientBrush { Center = new Point(cx, cy), GradientOrigin = new Point(double.IsNaN(fx) ? cx : fx, double.IsNaN(fy) ? cy : fy), RadiusX = r, RadiusY = r, MappingMode = fest ? BrushMappingMode.Absolute : BrushMappingMode.RelativeToBoundingBox };
            foreach (var (wo, f, d) in stops) g.GradientStops.Add(Palette.Halt(wo, f, d)); if (id != null) verlauf[id] = g; return g;
        }
        /// <summary>Schon angelegter Verlauf, um ihn später zu verschieben (StartPoint …).</summary>
        public GradientBrush Verlauf(string id) => verlauf[id];
        /// <summary>clipPath mit id merken; veränderliche Formen (RectangleGeometry …) wirken live.</summary>
        public void SchnittMerken(string id, Geometry g) => schnitt[id] = g;
        public Geometry SchnittVon(string url) { var id = url.Substring(url.IndexOf('#') + 1).TrimEnd(')', '"', '\''); if (schnitt.TryGetValue(id, out var g)) return g; Unbekannt("clip " + id); return null; }
        internal void Unbekannt(string was) => UnbekannteAngabe?.Invoke(was);
        internal void Entfernt(Kn k) { if (heiss != null && !heiss.Da) heiss = null; }

        // ================= Bewegung =================
        public Feder Feder(double v, double antwort = .42, double daempf = .78)
        {
            var f = new Feder { V = v, Z = v, Antwort = antwort, Daempf = daempf, Box = imBau }; federn.Add(f);
            if (imBau != null) { int i = imBau.Federn.Count; imBau.Federn.Add(f); if (alteFedern != null && i < alteFedern.Count) { var a = alteFedern[i]; f.V = a.V; f.G = a.G; f.Antwort = a.Antwort; f.Daempf = a.Daempf; } }   // Neubau wegen neuer Daten: da weitermachen, wo die alte Feder war
            return f;
        }
        List<Feder> alteFedern;
        public Lauf Lauf(double sek, Action<double> fn, Func<double, double> ease = null, double warte = 0, Action ende = null)
        {
            var l = new Lauf { T = -warte, Sek = Math.Max(.001, sek), Fn = fn, Ease = ease, Ende = ende, Box = imBau }; if (warte <= 0) fn(ease?.Invoke(0) ?? 0); laeufe.Add(l); return l;
        }

        static readonly HashSet<string> Grosse = new HashSet<string> { "start", "wetter", "seite" };
        public static string Art(string z) => z == null ? "ruhe" : z.StartsWith("s:") ? "seite" : z;
        public static bool Gross(string z) => Grosse.Contains(Art(z));

        /// <summary>Maße der Form von außen vorgeben (die Island hat ihre eigene Feder); sonst federt der Motor selbst.</summary>
        public bool FesteForm;

        /// <summary>neu = noch einmal auftreten, auch wenn der Zustand derselbe ist (ein anderer Hinweis). In einen Zustand wechseln: ruhe, maus, hinweis, warten, musik, laden, start, wetter oder "s:&lt;seite&gt;".</summary>
        public void Gehe(string z, bool sofort = false, Seite seite = null, bool neu = false)
        {
            if (z == Zustand && seite == null && Box != null && !neu) return;
            if (z == Zustand && Box != null && !neu) { Seitenwechsel(seite); return; }
            string alt = Zustand; Zustand = z; Seit = T; federn.RemoveAll(f => f.Box != null && f.Box != Box && !gehende.Contains(f.Box));
            var m = Spiel.Mass(this, z, seite); string a = Art(z); bool glatt = a == "hinweis" || a == "warten" || a == "laden" || a == "ruhe"; double an = glatt ? .38 : .42, da = glatt ? 1 : .78;
            if (!FesteForm) { if (sofort) { W.Setze(m.W); H.Setze(m.H); R_.Setze(m.R); } else { W.Ziel(m.W, an, da); H.Ziel(m.H, an, da); R_.Ziel(m.R, an, 1); } }
            var vorher = Box; Box = BaueBox(z, m, seite, null);
            if (vorher != null) { vorher.K.Faengt = false; gehende.Add(vorher); }
            bool eigen = Wahl.Auf.Art != "spiel", gross = Gross(z), warGross = alt != null && Gross(alt);
            if (sofort || vorher == null) { if (vorher != null) Entferne(vorher); }
            else if (eigen && (gross || warGross))
            {
                if (warGross) Baukasten.Oeffne(this, vorher, Wahl.Auf, true); else { var v = vorher; Lauf(.11, p => v.K.Deck = 1 - p, null, 0, () => Entferne(v)); }
                if (gross) Baukasten.Oeffne(this, Box, Wahl.Auf, false); else { var n = Box; n.K.Deck = 0; Lauf(.24, p => n.K.Deck = p, null, .11); }
            }
            else if (!Spiel.Wechsel(vorher, Box, alt, z)) Blende(vorher, Box);
            Spiel.Uebergang(alt, z);
            if (!sofort && (a == "hinweis" || a == "warten") && Wahl.Hinweis.Art != "spiel") Baukasten.Hinweis(this, Wahl.Hinweis);
        }
        /// <summary>Alt in 110 ms weg, neu nach 110 ms in 240 ms da.</summary>
        public void Blende(Box vorher, Box neu) { Lauf(.11, p => vorher.K.Deck = 1 - p, null, 0, () => Entferne(vorher)); neu.K.Deck = 0; Lauf(.24, p => neu.K.Deck = p, null, .11); }
        /// <summary>Eine alte Box endgültig wegnehmen. Wer Wechsel() selbst macht, muss das am Ende rufen.</summary>
        public void Entferne(Box b) { b.K.Fort(); Haengt.RemoveAll(h => h.Box == b); gehende.Remove(b); b.Weg?.Invoke(); b.Weg = null; federn.RemoveAll(f => f.Box == b); }

        /// <summary>Schrift-Faktor der offenen Seite (Einstellungen › Seiten), null in der kleinen Island.</summary>
        internal double? Seitenschrift; public Func<double> SchriftFaktor;
        Box BaueBox(string z, Mass m, Seite seite, Box alt)
        {
            var b = new Box { Zustand = z, M = m, Seite = seite, Seit = alt?.Seit ?? T, Neubau = alt != null, Bau = seite?.Bauplan };
            Seitenschrift = z is "start" or "wetter" || seite != null ? SchriftFaktor?.Invoke() ?? 1 : (double?)null;
            b.K = El(null, Inhalt); b.K.Seitenschrift = Seitenschrift; b.K.B = m.W; b.K.H = m.H; b.K.Links = W.V / 2 - m.W / 2;
            imBau = b; alteFedern = alt != null && alt.Bau == b.Bau ? alt.Federn : null; try { Spiel.Inhalt(b, z, seite); } finally { imBau = null; alteFedern = null; }
            return b;
        }
        /// <summary>Neue Daten auf derselben Seite: neu bauen, ohne dass etwas noch einmal hereinfährt.</summary>
        void Seitenwechsel(Seite seite)
        {
            if (gezogen != null) return;   // während man zieht, bleibt alles stehen
            var alt = Box; var m = Spiel.Mass(this, Zustand, seite); if (!FesteForm && (m.W != alt.M.W || m.H != alt.M.H)) { W.Ziel(m.W, .38, 1); H.Ziel(m.H, .38, 1); }
            Box = BaueBox(Zustand, m, seite, alt); Box.K.Deck = alt.K.Deck; Box.K.Schnitt = alt.K.Schnitt; Entferne(alt); foreach (var f in Box.Takt) f(T - Box.Seit, W.V, H.V); if (maus.HasValue) Bewege(maus.Value);
        }
        /// <summary>Daten haben sich geändert (Uhr, Akku, Wetter, Musik …).</summary>
        public void Frisch()
        {
            Spiel.Frisch(); if (NurKreis || Box == null || Art(Zustand) == "seite") return;
            Seitenwechsel(Box.Seite);
        }
        /// <summary>Die Welt mit den Farben, die gelten: eigene Leuchtfarben gehen vor.</summary>
        public WeltFarben Welt { get { var w = WeltFarben.Von(Key, Wahl.Welt); return Wahl.LeuchtA == null && Wahl.LeuchtB == null ? w : w.Mit(Wahl.LeuchtA, Wahl.LeuchtB); } }
        /// <summary>Spiel färben lassen; was in den Farben der Welt leuchtet, bekommt dabei die eigenen.</summary>
        void Faerbe() { var w = WeltFarben.Von(Key, Wahl.Welt); Palette.Tausch = Farbtausch.Aus((w.A, Wahl.LeuchtA), (w.B, Wahl.LeuchtB)); Spiel.Farbe(); }
        public void Waehle(string was) { Faerbe(); if (NurKreis) return; Spiel.Gewaehlt(was); if (Box != null) Seitenwechsel(Box.Seite); }

        /// <summary>Das Licht am Rand nach der Wahl des Nutzers; null = kein Licht.</summary>
        public Lauf Leuchte(LichtWunsch w) => Spiel.Licht(w) ?? Baukasten.Licht(this, w);

        // ================= Echte Felder =================
        /// <summary>Ein echtes WPF-Element, das über einem Teil der Zeichnung liegt (Textfeld, Büro, Spiegel).</summary>
        public sealed class Haenger { public Kn Platz, Leer; public string Key; public FrameworkElement Element; public Eingabe Eingabe; public Box Box; }
        public readonly List<Haenger> Haengt = new List<Haenger>();
        /// <summary>Element über platz (div mit Breite und Höhe) legen. Gleicher key = nach einem Neubau dasselbe Element.</summary>
        public void Haenge(Kn platz, string key, FrameworkElement e) { Haengt.RemoveAll(h => h.Key == key); Haengt.Add(new Haenger { Platz = platz, Key = key, Element = e, Box = imBau }); }
        /// <summary>Textfeld zum Tippen über platz: Schrift und Farbe nimmt es von platz. leer = der blasse Beispieltext, der beim Tippen verschwindet.</summary>
        public void Eingabefeld(Kn platz, Eingabe e, Kn leer) { Haengt.RemoveAll(h => h.Key == e.Key); Haengt.Add(new Haenger { Platz = platz, Leer = leer, Key = e.Key, Eingabe = e, Box = imBau }); }
        /// <summary>Kleine Merker, die einen Neubau überleben (Rollstand einer Liste …).</summary>
        public readonly Dictionary<string, double> Merk = new Dictionary<string, double>();

        // ================= Kreise =================
        /// <summary>Einen kleinen Kreis zeichnen lassen (eigene Insel mit NurKreis).</summary>
        public Kreis NeuerKreis(KreisDaten d) { var k = new Kreis { D = d, Isl = this, El = G(Wurzel), Da = Feder(1, .4, 1), Auf = Feder(0, .38, 1) }; Spiel.Kreis(k); k.Bild?.Invoke(T); Kreise.Add(k); return k; }   // einmal zeichnen: erst dann steht fest, wie breit er offen ist

        // ================= Takt =================
        /// <summary>Bewegt sich noch etwas von selbst (nicht nur Schmuck)?</summary>
        public bool Laeuft => laeufe.Count > 0 || Box != null && T - Box.Seit < Spiel.Auftritt || gezogen != null || federn.Any(f => !f.Ruht && !f.Schmuck);
        /// <summary>Etwas pendelt noch zur Zierde aus.</summary>
        public bool Pendelt => federn.Any(f => f.Schmuck && !f.Ruht);
        /// <summary>Für die Test-Route gameinfo: was die Zeichnung gerade wach hält.</summary>
        public string Wovon => "Läufe " + laeufe.Count + ", Auftritt " + (Box != null && T - Box.Seit < Spiel.Auftritt) + ", Federn " + string.Join(" ", federn.Where(f => !f.Ruht).Take(4).Select(f => f.V.ToString("0.###") + ">" + f.Z.ToString("0.###")));
        public void Schritt(double dt)
        {
            // Clean: Die Island ist nach 0,17 s fast am Ziel. Beim Wechsel ziehen die Teile mit, sonst stünden sie außerhalb der Form.
            double zug = Ruhig && FesteForm && T - Seit < .6 ? dt / .56 : dt;
            T += dt; for (int i = 0; i < federn.Count; i++) federn[i].Schritt(zug, Ruhig);
            var jetzt = laeufe; laeufe = new List<Lauf>();
            foreach (var l in jetzt)
            {
                if (l.Aus) continue; l.T += dt; if (l.T < 0) { laeufe.Add(l); continue; }
                double p = R.Klemm(l.T / l.Sek); l.Fn(l.Ease?.Invoke(p) ?? p); if (p >= 1) l.Ende?.Invoke(); else laeufe.Add(l);
            }
        }
        readonly RectangleGeometry form = new RectangleGeometry();
        public void Bild()
        {
            double w = W.V, h = H.V, r = Math.Min(R_.V, h / 2);
            if (!NurKreis)
            {
                var g = Spiel.Formweg(w, h, r); if (g != null) Flaeche.Schnitt = g; else { form.Rect = new Rect(0, 0, Math.Max(0, w), Math.Max(0, h)); form.RadiusX = form.RadiusY = Math.Max(0, r); Flaeche.Schnitt = form; }
                Spiel.Bild(w, h, r); Inhalt.Lage(Zug.V, Hub.V); Inhalt.Deck = 1 - Math.Min(.8, Math.Max(Math.Abs(Zug.V), Math.Abs(Hub.V)) / 260);
                foreach (var b in gehende.ToArray()) { b.K.Links = w / 2 - b.M.W / 2; foreach (var f in b.Takt) f(T - b.Seit, w, h); }
                if (Box != null) { Box.K.Links = w / 2 - Box.M.W / 2; foreach (var f in Box.Takt) f(T - Box.Seit, w, h); }
                teilchen.Bild();
            }
            foreach (var k in Kreise) k.Bild?.Invoke(T);
            Kn.Fertig(); Kn.NaechstesBild();
            if (NurKreis) return;
            double mass = Dichte * Zoom; Hinten.Merke(mass, Faehrt); Vorne.Merke(mass, Faehrt); foreach (var k in Flaeche.Kinder) k.Merke(mass, Faehrt);
        }

        // ================= Maus =================
        Kn heiss, gezogen; Point? maus; readonly List<Kn> kette = new List<Kn>();
        /// <summary>Handzeiger zeigen?</summary>
        public bool Hand { get { for (var k = heiss; k != null; k = k.Eltern) if (k.Zeiger || k.Klick != null || k.Geh != null) return true; return false; } }
        public bool Zieht => gezogen != null;
        /// <summary>Wo die Maus steht, −1 (links) bis 1 (rechts); 0 ohne Maus.</summary>
        public double MausX => maus is Point p ? R.Klemm(p.X / Math.Max(1, W.V) * 2 - 1, -1, 1) : 0;
        public void Bewege(Point p)
        {
            maus = p; if (gezogen != null) { gezogen.Zieht?.Invoke(gezogen.ZuMir(p)); return; }
            heiss = Wurzel.Treffer(Wurzel.Hinein().HasInverse ? p : p); var neu = new List<Kn>(); for (var k = heiss; k != null; k = k.Eltern) if (k.Heiss) neu.Add(k);
            foreach (var k in kette.ToArray()) if (!neu.Contains(k)) { kette.Remove(k); if (k.Da) k.Raus?.Invoke(); }
            foreach (var k in neu) if (!kette.Contains(k)) { kette.Add(k); k.Rein?.Invoke(); }
            foreach (var k in neu) k.Ueber?.Invoke(k.ZuMir(p));
        }
        public void Verlasse() { maus = null; foreach (var k in kette.ToArray()) { kette.Remove(k); if (k.Da) k.Raus?.Invoke(); } heiss = null; }
        /// <summary>Gedrückt: true = ein Regler hat die Maus genommen.</summary>
        public bool Druecke(Point p) { Bewege(p); foreach (var k in kette) if (k.Runter != null) { gezogen = k; k.Runter(k.ZuMir(p)); return true; } return false; }
        public void Lasse(Point p) { var g = gezogen; gezogen = null; g?.Hoch?.Invoke(g.ZuMir(p)); }
        /// <summary>Geklickt. verbraucht = etwas auf der Seite hat reagiert; seite = dorthin soll es gehen (data-geh).</summary>
        public bool Klicke(Point p, out string seite)
        {
            seite = null; Bewege(p); for (var k = heiss; k != null; k = k.Eltern) { if (k.Klick != null) { k.Klick(); return true; } if (k.Geh != null) { seite = k.Geh; return true; } if (k.Runter != null) return true; } return false;
        }
        public bool Rechtsklick(Point p) { Bewege(p); for (var k = heiss; k != null; k = k.Eltern) if (k.Rechts != null) { k.Rechts(); return true; } return false; }
        public bool Rolle(Point p, double d) { Bewege(p); for (var k = heiss; k != null; k = k.Eltern) if (k.Rad != null && k.Rad(d)) return true; return false; }
    }

    /// <summary>Rollen mit dem Mausrad: verschiebt inhalt in der zugeschnittenen Fläche; der Stand übersteht einen Neubau.</summary>
    public sealed class Roller
    {
        readonly Insel isl; readonly string key; readonly Kn inhalt; readonly double sichtbar, ganz, schritt; readonly Feder f;
        /// <summary>flaeche ist ein div (Breite, Höhe), inhalt liegt darin; ganz = Höhe des Inhalts, schritt = eine Raste am Mausrad.</summary>
        public Roller(Insel isl, Box box, string key, Kn flaeche, Kn inhalt, double ganz, double schritt = 40)
        {
            this.isl = isl; this.key = "roll:" + box.Zustand + ":" + key; this.inhalt = inhalt; sichtbar = flaeche.H; this.ganz = ganz; this.schritt = schritt;
            flaeche.Attr("overflow", "hidden"); isl.Merk.TryGetValue(this.key, out var war); f = isl.Feder(0, .3, 1); f.Setze(R.Klemm(war, 0, Max));
            if (Max > 0) flaeche.Rad = d => { double z = R.Klemm(f.Z - Math.Sign(d) * this.schritt, 0, Max); if (z == f.Z) return false; f.Ziel(z); isl.Merk[this.key] = z; return true; };
            box.Bei(t => { if (inhalt.Oben != -f.V) inhalt.Oben = -f.V; }); inhalt.Oben = -f.V;
        }
        public double Max => Math.Max(0, ganz - sichtbar);
        /// <summary>0 = oben, 1 = ganz unten; und wie viel vom Inhalt zu sehen ist (für einen Rollbalken).</summary>
        public double Stand => Max <= 0 ? 0 : R.Klemm(f.V / Max); public double Teil => Math.Min(1, sichtbar / Math.Max(1, ganz));
        public double Weg => f.V;
        public bool Noetig => Max > .5;
    }

    /// <summary>Ein kleiner Kreis neben der Island (36 hoch, wird beim Drüberfahren breit).</summary>
    public sealed class Kreis
    {
        public Insel Isl; public KreisDaten D; public Kn El; public Feder Da, Auf;
        /// <summary>So viel breiter wird er offen (Text daneben).</summary>
        public double Weit = 96;
        /// <summary>Breite jetzt.</summary>
        public double Breite => 36 + Weit * Auf.V;
        public Action<double> Bild;
        /// <summary>Kurz aufleuchten, wenn das Schrein-Ende landet; null = kann dieses Spiel nicht.</summary>
        public Action Blitz;
    }

    /// <summary>Ein Spiel: zeichnet die Form, alle Zustände, die Bausteine der Seiten und die Kreise. Eine Instanz gehört zu genau einer Insel.</summary>
    public abstract class Spiel
    {
        public Insel Isl; public Daten D => Isl.D; public Wahl Wahl => Isl.Wahl;
        public abstract string Key { get; }
        /// <summary>So weit ragt etwas über die Form hinaus: links, oben, rechts, unten (Karte, Spitzen).</summary>
        public virtual Thickness Ueberstand => new Thickness(0);
        /// <summary>So lange fährt der Inhalt einer neuen Seite herein (danach darf der Motor schlafen).</summary>
        public virtual double Auftritt => 1.6;
        /// <summary>Größe der Form in einem Zustand; seite darf bei "s:…" die Höhe ändern.</summary>
        public abstract Mass Mass(Insel isl, string zustand, Seite seite = null);
        /// <summary>Farben der Welt und des Dark Mode in Isl.Palette schreiben. Läuft vor Baue und bei jeder Änderung.</summary>
        public abstract void Farbe();
        /// <summary>Feste Teile einmal anlegen.</summary>
        public abstract void Baue();
        /// <summary>Den Inhalt eines Zustands in box.K zeichnen.</summary>
        public abstract void Inhalt(Box box, string zustand, Seite seite);
        /// <summary>Selbst vom alten zum neuen Inhalt wechseln (true) oder überblenden lassen (false).</summary>
        public virtual bool Wechsel(Box alt, Box neu, string von, string nach) => false;
        public virtual void Uebergang(string alt, string neu) { }
        /// <summary>In jedem Bild: Form, Rand, feste Teile.</summary>
        public abstract void Bild(double w, double h, double r);
        /// <summary>Eigener Umriss (für Zuschnitt und Licht); null = abgerundetes Rechteck.</summary>
        public virtual Geometry Formweg(double w, double h, double r) => null;
        /// <summary>Umriss, an dem das Licht läuft (Standard: 1,2 innen).</summary>
        public virtual Geometry Lichtweg(double w, double h, double r) => Formweg(w, h, r) ?? Weg.Rund(w, h, r, 1.2);
        /// <summary>Karte, Welt oder eine eigene Animation wurde umgestellt ("karte", "welt", "hinweis" …).</summary>
        public virtual void Gewaehlt(string was) { }
        /// <summary>Uhr, Akku, Wetter … haben sich geändert: feste Teile nachziehen.</summary>
        public virtual void Frisch() { }
        /// <summary>Eigenes Licht des Spiels, wenn w.Art "spiel" ist; sonst null.</summary>
        public virtual Lauf Licht(LichtWunsch w) => null;
        /// <summary>Kleines Zusatzstück neben der Island (Katzenbaum): Fläche und Rand in w × h mit Radius r in k zeichnen. Läuft auch mit NurKreis.</summary>
        public virtual void Nebenform(Kn k, double w, double h, double r)
        {
            var c = Isl.Welt; Isl.Svg("rect", k, "x", .8, "y", .8, "width", w - 1.6, "height", h - 1.6, "rx", r, "fill", "#0E1210", "fill-opacity", .94, "stroke", c.B, "stroke-opacity", .55, "stroke-width", 1.2);
        }
        public virtual void BaueKreis() { }
        public abstract void Kreis(Kreis k);
        /// <summary>Trifft die Maus etwas, das über die Form hinausragt (die Karte)?</summary>
        public virtual bool Trifft(Point p) => false;
        /// <summary>Der Rand der runden Karte; null = dieses Spiel hat keine.</summary>
        public virtual Kartenrand Rand => null;
    }
}
