using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    // Seiten: linke Spalte = Einträge wie im Abenteuer-Buch, rechts oben das Instrument, darunter die Knöpfe
    public sealed partial class Botw
    {
        const double SX = 18, OBEN = 50, KB = 112; double SB => 388 + DX; double KX => 422 + DX; const string HAKEN = "M-3.6,.2 L-1,2.8 L3.8,-2.6";

        // ==================== Kleine Helfer ====================
        /// <summary>Ein Klick hier schließt die Seite nicht. Nur für Flächen, in denen nichts anderes anklickbar ist.</summary>
        static Kn Fest(Kn k) { k.Runter = _ => { }; return k; }
        static Kn Fuehlt(Kn k, Feder u) { k.Rein = () => u.Ziel(1); k.Raus = () => u.Ziel(0); return k; }
        Feder Flink() => Isl.Feder(0, .24, 1);
        double Blink => Isl.T % 1.1 < .62 ? 1 : 0;
        Kn Tafel(Kn wo, double x, double y, double w, double h, double deck, string rand = "rand", double randDeck = .6) { var r = Isl.Svg("rect", wo, "x", x + .5, "y", y + .5, "width", Math.Max(0, w - 1), "height", Math.Max(0, h - 1), "rx", 5, "stroke-width", 1, "fill", F("feld"), "stroke", F(rand)); r.FuellDeck = deck; r.StrichDeck = randDeck; return r; }
        Kn Flaeche(Kn wo, double w, double h, string farbe, double deck, double x = 0, double y = 0) { var k = Isl.El(I($"left:{x}px;top:{y}px;width:{w}px;height:{h}px;border-radius:5px;background:{farbe}"), wo); k.Deck = deck; return k; }
        /// <summary>Ruhige leere Seite: graues Zeichen und ein kurzer Satz.</summary>
        void Leer(Kn wo, double x, double y, double b, double h, string z, string t)
        {
            Tafel(wo, x, y, b, h, .5, "rand", .5); bool gr = h >= 84; if (gr) Rune(wo, z, 30, x + b / 2 - 15, y + h / 2 - 32, "t2", 1.5).Deck = .8; Isl.El(I($"left:{x + 10}px;top:{y + h / 2 + (gr ? 8 : -9)}px;width:{b - 20}px;text-align:center;font-size:13.5px;line-height:18px;white-space:nowrap;text-overflow:ellipsis;color:{F("t2")}"), wo, t ?? "");
        }
        static readonly Dictionary<string, double> wortBreite = new Dictionary<string, double>();
        /// <summary>Text auf die Breite max umbrechen (Wortbreiten werden gemerkt).</summary>
        List<string> Umbruch(string text, string stil, double max)
        {
            Kn p = null; if (wortBreite.Count > 6000) wortBreite.Clear(); double B(string w) { string key = Isl.Seitenschrift + stil + "|" + w; if (!wortBreite.TryGetValue(key, out var b)) { p ??= Isl.El("white-space:nowrap;font-family:" + SCHRIFT + ";" + stil, null, ""); p.Text = w; wortBreite[key] = b = p.Textbreite; } return b; }
            double luft = B(" "); var l = new List<string>(); foreach (var absatz in (text ?? "").Replace("\r", "").Split('\n'))
            {
                string z = ""; double br = 0; foreach (var wort in absatz.Split(' '))
                {
                    string w = wort; double b = B(w); while (b > max && w.Length > 1) { if (z != "") { l.Add(z); z = ""; br = 0; } int n = Math.Max(1, (int)(w.Length * max / b * .96)); l.Add(w.Substring(0, n)); w = w.Substring(n); b = B(w); }
                    if (z == "") { z = w; br = b; } else if (br + luft + b <= max) { z += " " + w; br += luft + b; } else { l.Add(z); z = w; br = b; }
                }
                l.Add(z);
            }
            return l;
        }
        /// <summary>Platz für einen Baustein, 0,0 = seine Ecke. Ist er höher als der Platz, rollt er; rechts zeigt ein Strich, wo man steht.</summary>
        Roller roller;      // der zuletzt angelegte, null = es passt alles hinein
        Kn Ausschnitt(Box box, string key, double x, double y, double w, double h, double ganz, bool vonUnten = false)
        {
            roller = null;
            if (ganz <= h + .5) return Isl.G(box.K).Lage(x, y);
            if (vonUnten) { string rk = "roll:" + box.Zustand + ":" + key, ek = "ende:" + box.Zustand + ":" + key; double max = ganz - h; if (!Isl.Merk.TryGetValue(rk, out var war) || !Isl.Merk.TryGetValue(ek, out var ende) || war >= ende - 2) Isl.Merk[rk] = max; Isl.Merk[ek] = max; }
            var fl = Isl.El(I($"left:{x - 6}px;top:{y}px;width:{w + 9}px;height:{h}px"), box.K); var halt = Isl.G(fl); var innen = Isl.G(halt).Lage(6, 0); var ro = roller = new Roller(Isl, box, key, fl, halt, ganz, 44);
            double sx = x + w + 7; Isl.Svg("path", box.K, "d", new Weg().M(sx, y + 2).V(y + h - 2), "fill", "none", "stroke", F("rille"), "stroke-width", 3.4, "stroke-linecap", "round"); var st = Isl.Svg("path", box.K, "fill", "none", "stroke", F("b"), "stroke-width", 1.8, "stroke-linecap", "round"); double alt = -1;
            box.Bei(t => { double v = ro.Stand; if (v == alt) return; alt = v; double l = Math.Max(14, (h - 4) * ro.Teil), a = y + 2 + (h - 4 - l) * v; st.D = new Weg().M(sx, a).V(a + l).Geo(); }); return innen;
        }

        // ---------- Eingelegte Leiterbahn: ruht orange, füllt sich blau bis zum Wert; mit Raute zum Ziehen ----------
        sealed class Leiste
        {
            internal Kn Ruht, Raute, G; internal RectangleGeometry Schnitt; internal double X, Y, B; double v0 = double.NaN, u0;
            public void Male(double v, double u = 0) { if (v == v0 && u == u0) return; v0 = v; u0 = u; Schnitt.Rect = new Rect(X - 4, Y - 8, Math.Max(0, 4 + B * v), 16); Ruht.Deck = v <= 0 ? .25 : .5; Raute?.Lage(X + B * v, Y, 0, 1 + .18 * u); }
        }
        Leiste Bahn(Kn wo, double x, double y, double b, bool knopf = false, double dick = 5.5)
        {
            var g = Isl.G(wo); g.Attr("fill", "none").Attr("stroke-linecap", "round"); var l = new Leiste { G = g, X = x, Y = y, B = b, Schnitt = new RectangleGeometry() }; var d = new Weg(); for (double q = 0; q < b;) { double s = Math.Min(13, b - q); d.M(x + q, y).h(Math.Max(.02, s)); q += s + 5; if (q < b - 1) { d.M(x + q, y).h(.02); q += 5; } }
            var weg = d.Geo(); Isl.Svg("path", g, "d", new Weg().M(x, y).h(b), "stroke-width", dick, "stroke", F("rille")); l.Ruht = Isl.Svg("path", g, "d", weg, "stroke-width", 1.8, "opacity", .5, "stroke", F("o")); var voll = Isl.G(g); voll.Schnitt = l.Schnitt; Isl.Svg("path", voll, "d", weg, "stroke-width", 2.4, "stroke", F("b")).Schein(Isl.Pinsel(F("b")), 2.5);
            if (knopf) { l.Raute = Isl.G(g); Isl.Svg("path", l.Raute, "d", "M0,-8 L8,0 L0,8 L-8,0 Z", "fill", F("s2"), "stroke", F("b"), "stroke-width", 1.6); Isl.Svg("circle", l.Raute, "r", 2.2, "fill", F("t"), "stroke", "none"); }
            return l;
        }
        /// <summary>Kleiner Schalter aus zwei Steinen, 34 × 18. Rückgabe: umlegen.</summary>
        Action Schalter(List<Action<double>> takt, Feder v, Kn wo, double x, double y, bool an, Action um, bool klickbar)
        {
            var g = Isl.G(wo).Lage(x, y); var r = Isl.Svg("rect", g, "x", .6, "y", .6, "width", 32.8, "height", 16.8, "rx", 5, "stroke-width", 1.2, "fill", F("rille")); var k = Isl.Svg("path", g, "d", "M0,-5.4 L5.4,0 L0,5.4 L-5.4,0 Z"); double z = double.NaN; int f = -1;
            takt.Add(t => { if (z == v.V && f == fa) return; z = v.V; f = fa; var c = Mische(fo, fb, K(z)); r.StrichFarbe(c); k.FuellFarbe(c); k.Lage(9 + 16 * z, 9); }); void Um() { v.Ziel(v.Z > .5 ? 0 : 1); um?.Invoke(); } if (klickbar) { g.Klick = Um; g.Griff = new Rect(-5, -7, 44, 32); } return Um;
        }

        // ==================== Nur ein Gespräch auf der Seite: große Tafel mit laufender Stimme ====================
        void Allein(Box box, Zeile q, double x, double y, double w, double h)
        {
            var s = Isl.G(box.K); Tafel(s, x, y, w, h, .66, "b"); var g = Isl.G(s).Lage(x + 42, y + 42); var hof = Isl.Svg("circle", g, "r", 30, "fill", "none", "stroke-width", 1.2, "stroke", F("b")); Isl.Svg("circle", g, "r", 25, "fill", "url(#bw-stein)"); Isl.Svg("circle", g, "r", 22, "fill", F("tief2"), "stroke", F("b"), "stroke-width", 1.8);
            if (q.Bild != null) { Isl.Svg("circle", g, "r", 21).Bild = q.Bild; } else if (q.Z == "mensch") Isl.El(I($"left:{x + 20}px;top:{y + 20}px;width:44px;height:44px;line-height:44px;text-align:center;font-size:21px;font-weight:600;color:{F("t")}"), s, Anfang(q.T)); else Rune(s, q.Z, 26, x + 29, y + 29, "zeichen");
            Text(s, x + 84, y + 18, "font-size:19px;line-height:25px;font-weight:600", q.T, q.Fehler ? "warn" : "t", w - 96); Text(s, x + 84, y + 44, "font-size:13.5px;line-height:18px;" + SCHMAL, string.Join(" · ", new[] { q.U, q.R }.Where(v => !string.IsNullOrEmpty(v))), "t2", w - 96);
            double my = y + 82 + (h - 94) / 2; var linie = new[] { .35, 1 }.Select((a, i) => Isl.Svg("path", s, "fill", "none", "stroke-width", i == 1 ? 2 : 1.4, "stroke-linejoin", "round", "opacity", a, "stroke", F("b"))).ToArray();
            box.Bei(t => { double z = Isl.T, laut = (.35 + .65 * Math.Abs(Math.Sin(z * .9) * Math.Sin(z * 2.3 + 1))) * S(t, .15, .5), a = Math.Min(26, (h - 96) / 2) * laut; for (int i = 0; i < 2; i++) linie[i].D = Welle(x + 16, x + w - 16, my, a * (i == 1 ? 1 : .7), z * 1.6 + (i == 1 ? 0 : 1.7), .16); hof.Rund = 25 + 6 * laut; hof.Deck = .9 - .6 * laut; });
            var fl = Isl.El(I($"left:{x}px;top:{y}px;width:{w}px;height:{h}px"), box.K); if (q.Tipp != null) fl.Klick = q.Tipp; else Fest(fl); fl.Rechts = q.Rechts;
        }
        static string Anfang(string t) => string.IsNullOrEmpty(t) ? "?" : char.IsHighSurrogate(t[0]) && t.Length > 1 ? t.Substring(0, 2) : t.Substring(0, 1).ToUpper();

        // ==================== Liste: Einträge mit Punkt und Linie ====================
        static double ZeileMin(Zeile q) => (string.IsNullOrEmpty(q.U) ? 33 : 40) + (q.W != null ? 5 : 0);
        static double ZeileMax(Zeile q) => (string.IsNullOrEmpty(q.U) ? 44 : 54) + (q.W != null ? 6 : 0);
        sealed class Eintrag { public double My, H; public Feder Fertig, Hin, Um; public Action<double> Male; public readonly List<Action<double>> Takt = new List<Action<double>>(); }
        void BaueListe(Box box, Seite seite, Liste b, string key, double x, double y, double w, double h)
        {
            int n = b.Zeilen.Count; if (n == 0) { Leer(box.K, x, y, w, h, seite.Z, b.Leer); return; }
            double natur = b.Zeilen.Sum(ZeileMin); bool rollt = natur > h + .5; var last = b.Zeilen.Select(q => (string.IsNullOrEmpty(q.U) ? 1 : 1.2) + (q.W != null ? .16 : 0)).ToArray(); double sum = last.Sum(); var hoehen = b.Zeilen.Select((q, i) => rollt ? ZeileMin(q) : h * last[i] / sum).ToArray(); bool aufgaben = seite.Key == "todo";
            var wo = Ausschnitt(box, key, x, y, w, h, natur); var ro = roller; var s = Isl.G(wo); Kn Linie(string farbe, double a) => Isl.Svg("path", s, "fill", "none", "stroke-width", 1.3, "opacity", a, "stroke", F(farbe)); Kn ruht = Linie("o", .5), blau = Linie("b", 1);
            var e = new Eintrag[n]; double oben0 = 0; for (int i = 0; i < n; i++) { e[i] = new Eintrag { My = oben0 + hoehen[i] / 2, Fertig = Isl.Feder(b.Zeilen[i].Fertig ? 1 : 0, .32, .8) }; if (box.Neubau) e[i].Fertig.Ziel(b.Zeilen[i].Fertig ? 1 : 0); e[i].Hin = Flink(); if (b.Zeilen[i].Schalter is bool sa) { e[i].Um = Isl.Feder(sa ? 1 : 0, .3, .8); if (box.Neubau) e[i].Um.Ziel(sa ? 1 : 0); } e[i].H = hoehen[i] / 2; oben0 += hoehen[i]; } if (n > 1) ruht.D = new Weg().M(8, e[0].My).V(e[n - 1].My).Geo();
            // Lange Listen: eine Zeile entsteht erst, wenn sie in Sicht kommt
            bool Sicht(Eintrag z) => ro == null || z.My + z.H > ro.Weg - 8 && z.My - z.H < ro.Weg + h + 8; void Baue(int i) => BaueZeile(b.Zeilen[i], i, e, wo, s, w, hoehen[i] - 4, aufgaben, seite); for (int i = 0; i < n; i++) if (Sicht(e[i])) Baue(i);
            double bisAlt = double.NaN; box.Bei(t =>
            {
                for (int i = 0; i < n; i++) if (Sicht(e[i])) { if (e[i].Male == null) Baue(i); e[i].Male(t); foreach (var f in e[i].Takt) f(t); } if (!aufgaben) return; double bis = e[0].My; for (int i = 0; i < n; i++) { double v = K(e[i].Fertig.V); if (i > 0 && v > 0) bis = M(bis, e[i].My, v); if (v < 1) break; } if (bis != bisAlt) { bisAlt = bis; blau.D = new Weg().M(8, e[0].My).V(bis).Geo(); }
            });
        }
        void BaueZeile(Zeile q, int i, Eintrag[] alle, Kn wo, Kn s, double w, double hz, bool aufgaben, Seite seite)
        {
            var e = alle[i]; double my = e.My, wz = w - 19; bool unter = !string.IsNullOrEmpty(q.U), mitW = q.W != null, tippbar = q.Tipp != null || q.Umlegen != null; var u = e.Hin; var fertig = e.Fertig; string zf = q.Fehler ? "warn" : q.An ? "b" : "zeichen";
            var z = Fuehlt(Isl.El(I($"left:19px;top:{my - hz / 2}px;width:{wz}px;height:{hz}px"), wo), u); z.Rechts = q.Rechts; if (!tippbar) Fest(Isl.El(I($"left:0;top:0;width:{wz}px;height:{hz}px"), z));
            var grund = Flaeche(z, wz, hz, F("feld"), q.An ? .62 : 0); var licht = Isl.Svg("rect", z, "width", wz, "height", hz, "rx", 5, "opacity", 0); licht.Fuell = Isl.Pinsel("linear-gradient(90deg," + F("b") + ",transparent 85%)"); if (q.An) Isl.Svg("rect", z, "x", .5, "y", .5, "width", wz - 1, "height", hz - 1, "rx", 4.5, "fill", "none", "stroke", F("b"), "stroke-width", 1, "opacity", .6);
            var innen = Isl.G(z); double oben = hz / 2 - (mitW ? 4 : 0);
            if (aufgaben) { }
            else if (q.Bild != null) Isl.El(I($"left:8px;top:{hz / 2 - 12}px;width:24px;height:24px;border-radius:{(q.Z == "mensch" ? 12 : 4)}px"), innen).Bild = q.Bild;
            else if (q.Z == "mensch") Isl.El(I($"left:7px;top:{hz / 2 - 13}px;width:26px;height:26px;border-radius:13px;background:{F("tief2")};border:1.4px solid {F(q.An ? "b" : "kante")};text-align:center;font-size:13px;line-height:26px;font-weight:600;color:{F("t")}"), innen, Anfang(q.T));
            else if (q.Z == "farbe") { var r = Isl.Svg("path", innen, "d", "M0,-9.7 L9.7,0 L0,9.7 L-9.7,0 Z", "stroke", F("t"), "stroke-width", 1).Lage(20, hz / 2); r.FuellFarbe(q.Farbe ?? fb); }
            else Rune(innen, q.Z, 20, 10, hz / 2 - 10, zf);
            double tx = aufgaben ? 10 : 40, rb = 0; bool haken = q.R == "✓"; Kn rechts = null; Action um = null;
            if (q.Schalter != null) { um = Schalter(e.Takt, e.Um, innen, wz - 43, hz / 2 - 9, q.Schalter.Value, q.Umlegen, q.Umlegen != null); rb = 48; }
            else if (haken) { rechts = Rune(innen, "haken", 19, wz - 29, hz / 2 - 9.5, "b"); rb = 32; }
            else if (!string.IsNullOrEmpty(q.R)) { rechts = Text(innen, 0, oben - (unter ? 17 : 9), "font-size:12.5px;line-height:18px;" + SCHMAL, q.R, q.Fehler ? "warn" : q.An ? "b" : "t2"); double br = Math.Min(rechts.Textbreite, 130); if (rechts.Textbreite > 130) { rechts.B = 130; rechts.Attr("text-overflow", "ellipsis"); } rechts.Links = wz - 10 - br; rb = 14 + br; }
            Kn weg = null; if (q.Loeschen != null) { weg = Isl.G(innen).Lage(wz - (q.Schalter != null ? 66 : 24), hz / 2 - 7.5); Rune(weg, "weg", 15, 0, 0, "o", 2); weg.Griff = new Rect(-7, -7, 29, 29); weg.Klick = q.Loeschen; weg.Deck = 0; rb = Math.Max(rb, q.Schalter != null ? 72 : 28); }
            double tb = Math.Max(20, wz - tx - 6 - rb); var te = Text(innen, tx, oben - (unter ? 18 : 10), "font-size:14px;line-height:20px;font-weight:" + (q.An ? 600 : 400), q.T, q.Fehler ? "warn" : "t", tb); if (unter) Text(innen, tx, oben + 1, "font-size:12px;line-height:16px;" + SCHMAL, q.U, "t2", Math.Max(20, wz - tx - 10 - (haken || q.Schalter != null ? rb : 0)));
            Kn durch = null; double breit = 0; if (aufgaben) { breit = Math.Min(te.Textbreite, tb); durch = Isl.Svg("rect", innen, "x", tx - 2, "y", oben - (unter ? 8 : 0), "width", 0, "height", 1.5, "fill", F("b")); }
            var k = Isl.G(s).Lage(8, my); var hof = Isl.Svg("circle", k, "r", 8); var kern = Isl.Svg("circle", k, "r", 4.4); var loch = Isl.Svg("circle", k, "r", 1.9, "fill", F("tief")); var zeichen = Isl.Svg("path", k, "d", HAKEN, "fill", "none", "stroke-width", 1.8, "stroke", F("aufblau"));
            var fort = mitW ? Bahn(innen, tx, hz - 7, wz - tx - 12, false, 4) : null;
            if (aufgaben && q.Tipp != null) z.Klick = () => { fertig.Ziel(fertig.Z > .5 ? 0 : 1); int m = alle.Count(v => v.Fertig.Z > .5); if (seite.Haupt.Text.Contains("/")) SetzeHaupt((double)m / alle.Length, m + " / " + alle.Length); q.Tipp(); }; else if (q.Tipp != null) z.Klick = q.Tipp; else if (q.Umlegen != null) z.Klick = um ?? q.Umlegen;
            double gu = double.NaN, gf = -1; int f = -1; double staerke = tippbar || q.Rechts != null ? 1 : .45; e.Male = t =>
            {
                double v = u.V * staerke, fe = K(fertig.V), akt = Math.Max(Math.Max(fe, q.An ? 1 : 0), v), puls = q.An ? .5 + .5 * Math.Sin(Isl.T * 2.4 + i) : 0; hof.Deck = q.An ? .18 + .2 * puls : .25 * v; fort?.Male(K(q.W.Value) * R.Aus(S(t, .2, .8))); if (gu == v && gf == fe && f == fa) return; gu = v; gf = fe; f = fa;
                var farbe = q.Fehler ? fwarn : Mische(fo, fb, akt); kern.FuellFarbe(farbe); hof.FuellFarbe(farbe); kern.Rund = 4.2 + 1.8 * fe + .6 * v; loch.Deck = 1 - fe; zeichen.Deck = fe; licht.Deck = .2 * v; grund.Deck = Math.Max(q.An ? .62 : 0, .4 * v); innen.Lage(3 * v, 0);
                if (weg != null) { weg.Deck = u.V; if (rechts != null) rechts.Deck = 1 - u.V; } if (durch != null) { durch.B = (breit + 4) * fe; te.Deck = 1 - .3 * fe; }
            };
        }

        // ==================== Regler: Leiterbahn mit Raute ====================
        void BaueRegler(Box box, Seite seite, Regler b, string key, double x, double y, double w, double h)
        {
            int n = b.Zeilen.Count; if (n == 0) { Leer(box.K, x, y, w, h, seite.Z, "Nichts zu regeln"); return; } double hz = Math.Max(40, h / n), bx = 46, bb = w - 54; var wo = Ausschnitt(box, key, x, y, w, h, hz * n > h + .5 ? hz * n : h);
            for (int j = 0; j < n; j++)
            {
                int i = j; var q = b.Zeilen[i]; double my = hz * i + hz / 2, wert = K(q.W); bool da = false, haupt = i == 0 && seite.Haupt.Wert != null && Math.Abs(seite.Haupt.Wert.Value - q.W) < .006; var v = Isl.Feder(box.Neubau ? wert : 0, .3, 1); var u = Flink(); var k = Feld(wo, 0, my - 15, 30, q.Z, 18); if (q.Tipp != null) { var uk = Flink(); Fuehlt(k.H, uk); k.H.Klick = q.Tipp; box.Bei(t => k.H.Lage(0, 0, 0, 1 + .06 * uk.V)); }
                Text(wo, 41, my - 17, "font-size:14px;line-height:18px", q.T, "t", w - 41 - 84); var r = Isl.El(I($"left:{w - 84}px;width:80px;top:{my - 17}px;text-align:right;font-size:13.5px;line-height:18px;white-space:nowrap;{SCHMAL}color:{F("t2")}"), wo, q.Text); var ba = Bahn(wo, bx, my + 9, bb, true);
                string Wort(double a) => q.Schreibe?.Invoke(a) ?? (a < .01 ? "stumm" : Math.Round(a * 100) + " %"); void Setze(Point p) { wert = Math.Round(K(p.X / bb) * 100) / 100; v.Ziel(wert, .3); r.Text = Wort(wert); if (haupt) SetzeHaupt(wert, Wort(wert)); q.Setze?.Invoke(wert); }
                var griff = Fuehlt(Isl.El(I($"left:{bx}px;top:{my - 2}px;width:{bb}px;height:22px"), wo), u); griff.Zeiger = true; griff.Griff = new Rect(-8, 0, bb + 16, 22); griff.Runter = p => { da = true; Setze(p); }; griff.Zieht = p => { if (da) Setze(p); }; griff.Hoch = _ => da = false;
                box.Bei(t => { if (!da && v.Z != wert && t > .12) v.Ziel(wert, box.Neubau ? .3 : .55); ba.Male(K(v.V), u.V); k.Faerbe(K(Math.Max(v.V > .01 ? 1 : 0, u.V)), .8, fo); });
            }
        }

        // ==================== Raster: Runen-Felder ====================
        static int Reihen(Raster b) => Math.Max(1, (b.Felder.Count + b.Spalten - 1) / Math.Max(1, b.Spalten));
        void BaueRaster(Box box, Seite seite, Raster b, string key, double x, double y, double w, double h)
        {
            int n = b.Felder.Count, sp = Math.Max(1, b.Spalten), rz = Reihen(b); if (n == 0) { Leer(box.K, x, y, w, h, seite.Z, b.Leer); return; } double fb0 = (w - (sp - 1) * 8) / sp, fh = Math.Max(56, (h - (rz - 1) * 8) / rz); var wo = Ausschnitt(box, key, x, y, w, h, rz * fh + (rz - 1) * 8); var ro = roller; int an = b.Felder.FindIndex(q => q.An || q.Haupt); bool wahl = an >= 0;
            var fe = new Feldbild[n]; var hell = b.Felder.Select((q, i) => { var f = Isl.Feder(i == an || q.An ? 1 : 0, .28, .75); if (box.Neubau) f.Ziel(i == an || q.An ? 1 : 0); return f; }).ToArray(); void Zieh(int m) { for (int j = 0; j < n; j++) hell[j].Ziel(j == m ? 1 : j == an || b.Felder[j].An ? m < 0 ? 1 : .55 : 0); }
            bool Sicht(int i) { if (ro == null) return true; double o = i / sp * (fh + 8); return o + fh > ro.Weg - 8 && o < ro.Weg + h + 8; }
            void Baue(int i)
            {
                var q = b.Felder[i]; var k = fe[i] = Feld(wo, i % sp * (fb0 + 8), i / sp * (fh + 8), fb0, q.Z, Math.Min(28, fh * .42), q.T, fh, 12, q.Bild); k.V0 = hell[i];
                k.H.Rein = () => Zieh(i); k.H.Raus = () => Zieh(-1); k.H.Rechts = q.Rechts; if (q.Tipp != null) k.H.Klick = () => { if (wahl && !q.Haupt) { an = i; Zieh(i); } q.Tipp(); }; else if (q.Geh != null) k.H.Geh = q.Geh; else Fest(k.H);
            }
            for (int i = 0; i < n; i++) if (Sicht(i)) Baue(i);
            box.Bei(t => { for (int i = 0; i < n; i++) { if (!Sicht(i)) continue; if (fe[i] == null) Baue(i); var k = fe[i]; double v = k.V0.V; k.Waehle(v); if (v == k.V1 && k.Da == 1) continue; double da = R.Aus(S(t, .12 + Math.Min(i, 14) * .025, .42 + Math.Min(i, 14) * .025)); k.V1 = v; k.Da = da; k.H.Lage(0, 10 * (1 - da), 0, 1 + .035 * v); } });
        }

        // ==================== Kurve: Höhenprofil ====================
        void BaueKurve(Box box, Seite seite, Kurve b, double x, double y, double w, double h)
        {
            var we = b.Werte; int n = we.Count; if (n < 2) { Leer(box.K, x, y, w, h, seite.Z, "Noch keine Werte"); return; } double mn = we.Min(), mx = we.Max(); if (mx - mn < .001) { mx += 1; mn -= 1; } double lo = Math.Max(Math.Min(0, mn), mn - (mx - mn) * .55), y0 = y + 26, y1 = y + h - 19; var pk = we.Select((v, i) => new Point(x + 6 + (w - 12) * i / (n - 1), y1 - (y1 - y0) * (v - lo) / (mx - lo))).ToArray();
            var g = Isl.G(box.K); Tafel(g, x, y, w, h, .55); var cl = new RectangleGeometry(); var innen = Isl.G(g); innen.Schnitt = cl; Weg Kamm(double faktor, int versatz) => new Weg().Zug(pk.Select((p, i) => new Point(p.X, y1 - (y1 - pk[(i + versatz) % n].Y) * faktor))); Geometry Voll(double q, int v) => Kamm(q, v).V(y1).H(pk[0].X).Z().Geo();
            foreach (var (q, v, a) in new[] { (.72, 2, .1), (.45, 1, .16) }) Isl.Svg("path", innen, "d", Voll(q, v), "opacity", a, "fill", F("zeichen")); Isl.Svg("path", innen, "d", Voll(1, 0), "fill", "url(#bw-hoch)"); Isl.Svg("path", innen, "d", Kamm(1, 0), "fill", "none", "stroke-width", 2, "stroke-linejoin", "round", "stroke", F("b")); if (n <= 40) { var pu = Isl.G(innen); pu.Attr("fill", F("zeichen")); foreach (var p in pk) Isl.Svg("circle", pu, "cx", p.X, "cy", p.Y, "r", 2); }
            Isl.Svg("path", g, "d", new Weg().M(x + 6, y1 + .5).H(x + w - 6), "fill", "none", "stroke-width", 1, "opacity", .6, "stroke", F("t2")); var ende = Isl.G(g); ende.Attr("fill", F("o")); var hof = Isl.Svg("circle", ende, "r", 8, "opacity", .25); Isl.Svg("circle", ende, "r", 4); var lot = Isl.Svg("path", g, "fill", "none", "stroke-width", 1, "stroke-dasharray", "2 3", "stroke", F("o"));
            Text(g, x + 9, y + 5, "font-size:12.5px;line-height:16px", b.Text, "t", w - 90); Text(g, x + 9, y1 + 2, "font-size:11px;line-height:15px;" + SCHMAL, b.Von, "t2"); Isl.El(I($"left:{x + w - 129}px;width:120px;top:{y1 + 2}px;text-align:right;white-space:nowrap;font-size:11px;line-height:15px;{SCHMAL}color:{F("t2")}"), g, b.Bis); var zahl = Isl.El(I($"left:{x + w - 79}px;width:70px;top:{y + 5}px;text-align:right;white-space:nowrap;font-size:14px;line-height:16px;font-weight:600;color:{F("t")}"), g, "");
            var wo = Isl.Feder(n - 1, .24, 1); if (box.Neubau) wo.Ziel(n - 1); var fang = Fest(Isl.El(I($"left:{x + 6}px;top:{y}px;width:{w - 12}px;height:{h}px"), box.K)); fang.Ueber = p => wo.Ziel(Math.Round(K(p.X / (w - 12)) * (n - 1))); fang.Raus = () => wo.Ziel(n - 1); double k = -1, alt = double.NaN;
            box.Bei(t =>
            {
                double da = R.Aus(S(t, .15, .85)); if (k != da) { k = da; cl.Rect = new Rect(x, y, w * da, h); } hof.Deck = .2 + .14 * Math.Sin(Isl.T * 2.4); double v = K(wo.V, 0, n - 1) * da; if (v == alt) return; alt = v; int i = Math.Min(n - 2, (int)Math.Floor(v)); double u = v - i, a = M(pk[i].X, pk[i + 1].X, u), z = M(pk[i].Y, pk[i + 1].Y, u);
                ende.Lage(a, z); lot.D = new Weg().M(a, Math.Min(y1, z + 6)).V(y1).Geo(); zahl.Text = Math.Round(M(we[i], we[i + 1], u)).ToString(CultureInfo.CurrentCulture) + b.Einheit;
            });
        }

        // ==================== Ringe: Ausdauer-Ringe ====================
        void BaueRinge(Box box, Seite seite, Ringe b, double x, double y, double w, double h)
        {
            int n = b.Teile.Count; if (n == 0) { Leer(box.K, x, y, w, h, seite.Z, "Noch keine Werte"); return; } double sp = w / n, d = Math.Min(74, Math.Min(sp - 12, h - 24)), dick = d * .115, r = d / 2 - dick / 2 - 1;
            for (int j = 0; j < n; j++)
            {
                int i = j; var q = b.Teile[i]; double cx = x + sp * (i + .5), cy = y + d / 2 + 1; string farbe = F(q.Warnt ? "o" : "akku"); var g = Isl.G(box.K); var hin = Flink(); Kn Rund(double rr, double di, string f, double a) => Isl.Svg("circle", g, "cx", cx, "cy", cy, "r", rr, "fill", "none", "stroke-width", di, "stroke", f, "opacity", a);
                Isl.Svg("circle", g, "cx", cx, "cy", cy, "r", d / 2, "fill", F("tief"), "opacity", .88); Rund(r, dick, farbe, .2); var voll = Isl.Svg("path", g, "fill", "none", "stroke-width", dick, "stroke", farbe); var halo = Rund(d / 2 + 2, 1.4, F("b"), 0); double innen = d - 2 * dick - 6; var tx = Isl.El(I($"left:{cx - d / 2}px;top:{cy - d / 2}px;width:{d}px;height:{d}px;line-height:{d}px;text-align:center;white-space:nowrap;font-size:{(q.Text.Length > 5 ? 13 : 15)}px;{SCHMAL}color:{F("t")}"), g, q.Text); double br = tx.Textbreite; if (br > innen) tx.Gr = Math.Max(9, tx.Gr * innen / br);
                Isl.El(I($"left:{cx - sp / 2 + 2}px;width:{sp - 4}px;top:{y + d + 5}px;text-align:center;font-size:12.5px;line-height:16px;white-space:nowrap;text-overflow:ellipsis;color:{F("t2")}"), g, q.T); var fl = Fuehlt(Isl.El(I($"left:{cx - d / 2}px;top:{cy - d / 2}px;width:{d}px;height:{d}px"), g), hin); if (q.Tipp != null) fl.Klick = q.Tipp; else Fest(fl);
                var wert = Isl.Feder(K(q.W), .5, 1); if (box.Neubau) wert.Ziel(K(q.W)); double alt = -1; box.Bei(t => { halo.Deck = hin.V; double v = wert.V * R.Weich(S(t, .15 + i * .07, .8 + i * .07)); if (Math.Abs(v - alt) < .0015 && v != wert.Z || v == alt) return; alt = v; voll.D = Bogen(cx, cy, r, v); });
            }
        }

        // ==================== Texte: Notiz, Terminal, Teleprompter ====================
        const string NOTIZ = "font-size:14px;line-height:22px;", TERMI = "font:14px/20px Consolas,monospace;", LAUF = "font-size:17px;";
        void BaueText(Box box, Textfeld b, string key, double x, double y, double w, double h)
        {
            var s = Isl.G(box.K); Tafel(s, x, y, w, h, b.Form == "terminal" ? .86 : .6, "rand", .7); var ze = b.Zeilen; void Echt(double l, double o, double br, double ho) { var p = Isl.El(I($"left:{x + l}px;top:{y + o}px;width:{br}px;height:{ho}px;font-size:14px;color:{F("t")}"), s); Isl.Haenge(p, b.EigenKey ?? key, b.Eigen); }
            if (b.Form == "terminal")
            {
                for (int i = 0; i < 3; i++) Isl.Svg("circle", s, "cx", x + 16 + i * 13, "cy", y + 14, "r", 3.2, "fill", F(i == 0 ? "o" : "rand")); Isl.Svg("path", s, "d", new Weg().M(x + 1, y + 27).H(x + w - 1), "fill", "none", "stroke-width", 1, "opacity", .5, "stroke", F("rand")); if (b.Eigen != null) { Echt(8, 31, w - 16, h - 37); return; }
                var li = ze.Skip(Math.Max(0, ze.Count - 40)).ToList(); double frei = h - 42, zh = li.Count * 24 <= frei ? 24 : 20; var wo = Ausschnitt(box, key, x + 14, y + 38, w - 24, frei, li.Count * zh, true);
                for (int i = 0; i < li.Count; i++)
                {
                    string z = li[i] ?? ""; bool p = z.StartsWith(">"), wartet = p && z.Trim('>', ' ') is "_" or ""; double l = 0; if (p) { var pf = Isl.El(I($"left:0;top:{i * zh}px;white-space:pre;color:{F("b")};") + TERMI, wo, "❯"); l = Math.Ceiling(pf.Textbreite) + 8; }
                    if (p && wartet) { var st = Isl.Svg("rect", wo, "x", l, "y", i * zh + 3, "width", 8, "height", 15, "fill", F("b")); box.Bei(t => st.Deck = Isl.T % 1.1 < .62 ? 1 : .15); } else Isl.El(I($"left:{l}px;top:{i * zh}px;width:{w - 24 - l}px;white-space:pre;text-overflow:ellipsis;color:{F(p ? "t" : "t2")};") + TERMI, wo, p ? z.Substring(1).TrimStart() : z);
                }
                return;
            }
            if (b.Form == "laufend")
            {
                if (b.Eigen != null) { Echt(12, 8, w - 24, h - 16); return; } var li = ze.SelectMany(z => Umbruch(z, LAUF, w - 50)).Take(400).ToList(); int n = li.Count; if (n == 0) { Leer(s, x, y, w, h, "text", "Noch kein Text"); return; } double zh = Math.Min(38, (h - 24) / n); bool lang = zh < 26; if (lang) zh = 30; double oben = lang ? 0 : (h - zh * n) / 2;
                var fl = Isl.El(I($"left:{x + 1}px;top:{y + 4}px;width:{w - 2}px;height:{h - 8}px;overflow:hidden"), s); var g = Isl.G(fl); double o0 = oben - 4; var e = new Kn[n]; var br = new double[n]; var m = Isl.Svg("path", g, "d", "M0,-6 L8,0 L0,6 Z", "fill", F("b")); var st = Isl.Svg("path", g, "fill", "none", "stroke-width", 2.2, "stroke-linecap", "round", "stroke", F("b"));
                for (int i = 0; i < n; i++) { e[i] = Text(g, 33, o0 + zh * i, LAUF + I($"line-height:{zh}px"), li[i]); br[i] = e[i].Textbreite; } double soll = K(b.Pos) * n; var pos = Isl.Feder(soll, .7, 1); pos.Ziel(soll); double alt = -1;
                box.Bei(t =>
                {
                    double v = K(pos.V, 0, n - .001); if (v == alt) return; alt = v; int i = (int)Math.Floor(v); double u = v - i, my = o0 + zh * (i + .5), hoch = lang ? K(o0 + zh * (v + .5) - h * .4, 0, Math.Max(0, zh * n - h + 12)) : 0; g.Lage(0, -hoch); m.Lage(14, my); st.D = new Weg().M(33, my + 13).h(Math.Max(.02, br[i] * u)).Geo();
                    int von = lang ? Math.Max(0, (int)(hoch / zh) - 1) : 0, bis = lang ? Math.Min(n, von + (int)(h / zh) + 3) : n; for (int j = 0; j < n; j++) { bool an = j >= von && j < bis; e[j].An = an; if (an) e[j].Deck = j == i ? 1 : j < i ? .5 : .74; }
                }); return;
            }
            // Notiz: Linien, links die Heftung
            const double z0 = 27; double ob = y + 14; var d = new Weg(); for (int i = 0; ob + z0 * (i + 1) < y + h - 4; i++) d.M(x + 30, ob + z0 * (i + 1)).H(x + w - 14); if (b.Eigen == null) Isl.Svg("path", s, "d", d, "fill", "none", "stroke-width", 1, "opacity", .2, "stroke", F("t2")); Isl.Svg("path", s, "d", new Weg().M(x + 19, y + 12).V(y + h - 12), "fill", "none", "stroke-width", 1.3, "opacity", .7, "stroke", F("o")); foreach (var v in new[] { 0, .5, 1 }) Isl.Svg("circle", s, "cx", x + 19, "cy", M(y + 14, y + h - 14, v), "r", 3, "fill", F("o"));
            if (b.Eigen != null) { Echt(28, 8, w - 38, h - 16); return; }
            var ln = ze.Take(1).SelectMany(z => Umbruch(z, "font-size:16px;font-weight:600", w - 50).Take(2)).Select(z => (T: z, Kopf: true)).Concat(ze.Skip(1).SelectMany(z => Umbruch(z, NOTIZ, w - 50)).Select(z => (T: z, Kopf: false))).Take(120).ToList(); if (ln.Count == 0) { Text(s, x + 32, ob + 3, NOTIZ, "Noch nichts notiert", "t2"); return; }
            var halt = Ausschnitt(box, key, x + 32, ob, w - 48, h - 20, ln.Count * z0); Kn letzte = null; for (int i = 0; i < ln.Count; i++) letzte = Text(halt, 0, z0 * i + 3, ln[i].Kopf ? "font-size:16px;line-height:22px;font-weight:600" : NOTIZ, ln[i].T); var strich = Isl.Svg("rect", halt, "x", letzte.Textbreite + 3, "y", z0 * (ln.Count - 1) + 6, "width", 2, "height", 15, "fill", F("b")); box.Bei(t => strich.Deck = Blink);
        }

        // ==================== Chat: Steintafeln ====================
        void BaueChat(Box box, Seite seite, Chat b, string key, double x, double y, double w, double h)
        {
            var ze = b.Zeilen.Skip(Math.Max(0, b.Zeilen.Count - 30)).ToList(); if (ze.Count == 0 && !b.Denkt) { Leer(box.K, x, y, w, h, seite.Z, b.Leer); return; } const string stil = "font-size:14px;line-height:20px;"; var t0 = ze.Select(q => Umbruch(q.T, stil, w * .82 - 30)).ToList(); var hoch = t0.Select(q => q.Count * 20.0 + 20).ToList(); if (b.Denkt) hoch.Add(34); double ganz = hoch.Sum() + 10 * (hoch.Count - 1), oben = Math.Max(0, h - ganz); var wo = Ausschnitt(box, key, x, y, w, h, ganz, true); int n = hoch.Count;
            for (int j = 0; j < n; j++)
            {
                int i = j; bool denkt = i == ze.Count, ich = !denkt && ze[i].Ich; double hz = hoch[i], br = 62; var g = Isl.G(wo); Kn te = null; if (!denkt) { te = Isl.El("left:15px;top:10px;white-space:nowrap;font-family:" + SCHRIFT + ";" + stil + "color:" + F("t"), null, ""); br = Math.Ceiling(t0[i].Max(z => { te.Text = z; return te.Textbreite; })) + 30; te.Text = string.Join("\n", t0[i]); }
                double l = ich ? w - br : 0, r = 7, k = 2, R1 = ich ? k : r, R2 = ich ? r : k; g.Lage(l, oben); double W = br - .5, H = hz - .5; var form = new Weg().M(.5 + r, .5).H(W - r).A(r, false, true, W, .5 + r).V(H - R1).A(R1, false, true, W - R1, H).H(.5 + R2).A(R2, false, true, .5, H - R2).V(.5 + r).A(r, false, true, .5 + r, .5).Z().Geo(); Isl.Svg("path", g, "d", form, "fill", F(ich ? "b" : "feld"), "opacity", ich ? .2 : .74); Isl.Svg("path", g, "d", form, "fill", "none", "stroke-width", 1, "stroke", F(ich ? "b" : "rand"));
                if (te != null) g.Dazu(te); Kn[] pu = null; if (denkt) pu = Enumerable.Range(0, 3).Select(q => Isl.Svg("circle", g, "cx", 19 + q * 12, "cy", 17, "r", 3, "fill", F("b"))).ToArray(); double yy = oben, alt = -1; int hinten = n - 1 - i; oben += hz + 10; double ab = .12 + Math.Max(0, 1 - hinten) * .22;
                box.Bei(t => { double v = R.Aus(S(t, ab, ab + .28)); if (v != alt) { alt = v; g.Deck = v; g.Lage(l, yy + 9 * (1 - v)); } if (pu != null) for (int q = 0; q < 3; q++) pu[q].Deck = .3 + .7 * Math.Max(0, Math.Sin(Isl.T * 5 - q * .9)); });
            }
        }

        // ==================== Eingabe ====================
        void BaueEingabe(Box box, Eingabe b, double x, double y, double w, double h)
        {
            var u = Flink(); var z = Fuehlt(Isl.El(I($"left:{x}px;top:{y}px;width:{w}px;height:{h}px"), box.K), u); Fest(Isl.El(I($"left:0;top:0;width:{w}px;height:{h}px"), z)); Flaeche(z, w, h, F("feld"), .8); var r = Isl.Svg("rect", z, "x", .5, "y", .5, "width", w - 1, "height", h - 1, "rx", 4.5, "fill", "none", "stroke-width", 1); var st = Isl.Svg("rect", z, "x", 14, "y", h / 2 - 8, "width", 2, "height", 16, "fill", F("b"));
            var leer = Text(z, 22, 0, I($"line-height:{h}px;font-size:13.5px"), b.Text, "t2", w - 70); var platz = Isl.El(I($"left:12px;top:0;width:{w - 58}px;height:{h}px;font-size:13.5px;line-height:{h}px;color:{F("t")}"), z); Isl.Eingabefeld(platz, b, leer); var k = Isl.G(z).Lage(w - 31, h / 2 - 9.5); var ru = Rune(k, "senden", 19, 0, 0); k.Griff = new Rect(-8, -8, 35, 35);
            // Der Pfeil schickt ab, was gerade im Feld steht (das Feld selbst gehört der Bühne)
            k.Klick = () => Isl.Sende?.Invoke(b.Key);
            double v = -1; int f = -1; box.Bei(t => { st.Deck = leer.An ? Blink : 0; if (v == u.V && f == fa) return; v = u.V; f = fa; r.StrichFarbe(Mische(frand, fb, v)); ru.SchriftFarbe(Mische(fo, fb, v)); });
        }

        // ==================== Knöpfe unter dem Instrument ====================
        void BaueKnoepfe(Box box, Knoepfe b, double x, double y, double w, double h)
        {
            int n = b.Felder.Count; double takt = n <= 3 && h >= 118 ? 42 : n <= 4 ? 36 : 30, kh = takt == 42 ? 34 : takt == 36 ? 31 : 26; var wo = Ausschnitt(box, "knoepfe", x, y, w, h, n * takt - (takt - kh));
            for (int j = 0; j < n; j++)
            {
                int i = j; var q = b.Felder[i]; bool haupt = q.Haupt || q.An, rot = q.T is "Auflegen" or "Verlassen" or "Beenden"; var u = Flink(); var z = Fuehlt(Isl.El(I($"left:0;top:{i * takt}px;width:{w}px;height:{kh}px"), wo), u); z.Rechts = q.Rechts; if (q.Tipp != null) z.Klick = q.Tipp; else if (q.Geh != null) z.Geh = q.Geh; else Fest(z);
                Flaeche(z, w, kh, F(haupt ? rot ? "warn" : "b" : "feld"), haupt ? 1 : .8); var licht = Flaeche(z, w, kh, haupt ? "#FFFFFF" : F("b"), 0); var r = haupt ? null : Isl.Svg("rect", z, "x", .6, "y", .6, "width", w - 1.2, "height", kh - 1.2, "rx", 4.5, "fill", "none", "stroke-width", 1.2); string farbe = haupt ? rot ? "auforange" : "aufblau" : "t";
                bool zei = q.Bild != null || !string.IsNullOrEmpty(q.Z); var t = Text(z, 0, (kh - 18) / 2, "font-size:13px;line-height:18px;font-weight:600;" + SCHMAL, q.T, farbe); double max = w - 10 - (zei ? 22 : 0), br = t.Textbreite; if (br > max) { t.Attr("font-stretch", "75%"); br = t.Textbreite; } if (br > max) { t.Gr = Math.Max(11, 13 * max / br); br = t.Textbreite; } if (br > max) { t.B = max; t.Attr("text-overflow", "ellipsis"); br = max; }
                double x0 = (w - br - (zei ? 22 : 0)) / 2; if (q.Bild != null) Isl.El(I($"left:{x0}px;top:{kh / 2 - 8}px;width:16px;height:16px;border-radius:3px"), z).Bild = q.Bild; else if (zei) Rune(z, q.Z, 16, x0, kh / 2 - 8, farbe, 2); t.Links = x0 + (zei ? 22 : 0);
                double v = -1, d0 = -1; int f = -1; box.Bei(s => { double da = R.Aus(S(s, .2 + Math.Min(i, 5) * .06, .48 + Math.Min(i, 5) * .06)); if (d0 != da) { d0 = da; z.Deck = da; z.Lage(12 * (1 - da), 0); } if (v == u.V && f == fa) return; v = u.V; f = fa; licht.Deck = (haupt ? .28 : .22) * v; r?.StrichFarbe(Mische(fo, fb, v)); });
            }
        }

        // ==================== Monat: die Termine sind Schreine, eine Linie verbindet sie ====================
        void BaueMonat(Box box, Monat b, double x, double y, double w, double h)
        {
            var s = Isl.G(box.K); double kopf = 17; if (b.Zurueck != null || b.Weiter != null)
            {
                Isl.El(I($"left:{x + 40}px;width:{w - 80}px;top:{y - 2}px;text-align:center;white-space:nowrap;font-size:14px;line-height:18px;font-weight:600;color:{F("t")}"), s, b.Name); void Pfeil(double px, string z, Action a) { if (a == null) return; var u = Flink(); var g = Fuehlt(Isl.G(box.K).Lage(px, y - 1), u); var ru = Rune(g, z, 16, 0, 0, null, 2.2); g.Griff = new Rect(-8, -4, 32, 24); g.Klick = a; box.Bei(t => ru.SchriftFarbe(Mische(fz, fo, u.V))); } Pfeil(x + 14, "zurueck", b.Zurueck); Pfeil(x + w - 30, "weiter", b.Weiter); y += 21; h -= 21;
            }
            double sp = w / 7, zh = (h - kopf) / Math.Ceiling((b.Erster + b.Tage) / 7.0); Point Ort(double t) { double i = b.Erster + t - 1; return new Point(x + sp * (i % 7 + .5), y + kopf + zh * (Math.Floor(i / 7) + .5)); }
            for (int i = 0; i < 7; i++) Isl.El(I($"left:{x + sp * i}px;width:{sp}px;top:{y - 1}px;text-align:center;font-size:11.5px;line-height:15px;color:{F("t2")}"), s, new[] { "Mo", "Di", "Mi", "Do", "Fr", "Sa", "So" }[i]); var pk = b.Punkte.Where(t => t >= 1 && t <= b.Tage).Select(t => (T: t, P: Ort(t) + new Vector(13, 0))).ToArray(); if (pk.Length > 1) Isl.Svg("path", s, "d", new Weg().Zug(pk.Select(q => q.P)), "fill", "none", "stroke-width", 1, "opacity", .32, "stroke", F("o"));
            if (b.Tag > 0) { var o = Ort(b.Tag); var ra = Isl.Svg("path", s, "d", new Weg().M(0, -zh * .62).L(18, 0).L(0, zh * .62).L(-18, 0).Z(), "stroke-width", 1.4, "fill", F("b"), "stroke", F("b")); ra.FuellDeck = .24; ra.Lage(o.X, o.Y); }
            int ruht = b.Wahl > 0 && b.Wahl != b.Tag ? b.Wahl : 0; var wo = Isl.Feder(ruht > 0 ? ruht : Math.Max(1, b.Tag), .26, .85); var hin = Isl.Feder(ruht > 0 ? .8 : 0, .24, 1); if (box.Neubau) { hin.Ziel(ruht > 0 ? .8 : 0); wo.Ziel(ruht > 0 ? ruht : wo.Z); } var wahl = Isl.Svg("circle", s, "r", zh * .52, "fill", "none", "stroke-width", 1.2, "stroke", F("t"));
            for (int j = 1; j <= b.Tage; j++)
            {
                int t = j; var o = Ort(t); bool we = (b.Erster + t - 1) % 7 > 4, heute = t == b.Tag; var e = Isl.El(I($"left:{o.X - sp / 2}px;width:{sp}px;top:{o.Y - zh / 2}px;height:{zh}px;line-height:{zh}px;text-align:center;font-size:{(heute ? 13.5 : 13)}px;font-weight:{(heute ? 600 : 400)};color:{F(heute || !we ? "t" : "t2")};opacity:{(t < b.Tag ? .72 : 1)}"), box.K, t.ToString()); e.Rein = () => { wo.Ziel(t); hin.Ziel(1); }; e.Raus = () => { hin.Ziel(ruht > 0 ? .8 : 0); if (ruht > 0) wo.Ziel(ruht); }; if (b.Waehle != null) e.Klick = () => { ruht = t; b.Waehle(t); }; else Fest(e);
            }
            foreach (var q in pk) Isl.Svg("circle", s, "cx", q.P.X, "cy", q.P.Y, "r", 2.6, "fill", F(q.T < b.Tag ? "b" : "o"));
            box.Bei(_ => { wahl.Deck = hin.V; if (hin.V <= 0) return; double v = K(wo.V, 1, b.Tage), f = Math.Floor(v); Point p0 = Ort(f), p1 = Ort(Math.Min(b.Tage, f + 1)); wahl.Cx = M(p0.X, p1.X, v - f); wahl.Cy = M(p0.Y, p1.Y, v - f); });
        }

        // ==================== Weltuhr: kleine Karten mit Zeigern ====================
        void BaueUhren(Box box, Seite seite, Uhren b, string key, double x, double y, double w, double h)
        {
            int n = b.Orte.Count, rz = (n + 1) / 2; if (n == 0) { Leer(box.K, x, y, w, h, seite.Z, "Noch keine Orte"); return; } double fb0 = (w - 8) / 2, fh = Math.Max(81, (h - 8 * (rz - 1)) / rz); var wo = Ausschnitt(box, key, x, y, w, h, rz * fh + (rz - 1) * 8);
            for (int j = 0; j < n; j++)
            {
                int i = j; var q = b.Orte[i]; double a = i % 2 * (fb0 + 8), v = i / 2 * (fh + 8), r = Math.Min(30, fh * .36), cx = a + 12 + r, cy = v + fh / 2; int hh = q.Wann.Hour, mm = q.Wann.Minute; var te = (q.Zeit ?? "").Split(':'); if (te.Length == 2 && int.TryParse(te[0], out var h1) && int.TryParse(te[1], out var m1)) { hh = h1; mm = m1; }
                Tafel(wo, a, v, fb0, fh, .62, q.Tag ? "b" : "rand", q.Tag ? .55 : .7); var g = Isl.G(wo).Lage(cx, cy); Isl.Svg("circle", g, "r", r, "fill", "url(#bw-stein)"); Isl.Svg("circle", g, "r", r - 3, "fill", F(q.Tag ? "tief2" : "tief"), "stroke", F(q.Tag ? "b" : "o"), "stroke-width", 1.4); var d = new Weg(); for (int k = 0; k < 12; k++) { double z = k * 30 * P / 180; d.M(Math.Sin(z) * (r - 6), -Math.Cos(z) * (r - 6)).L(Math.Sin(z) * (r - 8.5), -Math.Cos(z) * (r - 8.5)); }
                Isl.Svg("path", g, "d", d, "fill", "none", "stroke-width", 1, "opacity", .7, "stroke", F("t2")); Isl.Svg("path", g, "d", new Weg().M(0, 3).V(-r + 8), "fill", "none", "stroke-width", 1.6, "stroke-linecap", "round", "stroke", F("t")).Lage(0, 0, mm * 6); var std = Isl.Svg("path", g, "d", new Weg().M(0, -r * .58).L(3.2, 2.4).L(0, .8).L(-3.2, 2.4).Z(), "fill", F("pfeil"));
                Text(wo, cx + r + 10, cy - 21, "font-size:13px;line-height:17px", q.T, "t2", a + fb0 - 8 - cx - r - 10); Text(wo, cx + r + 10, cy - 4, "font-size:20px;line-height:25px;" + SCHMAL, q.Zeit); Isl.G(wo).Innen(Zeichen.Wetter("botw", 0, q.Tag)).Lage(a + fb0 - 23, v + 8, 0, .62).Attr("fill", F(q.Tag ? "pfeil" : "zeichen"));
                double alt = double.NaN; box.Bei(t => { double u = R.Aus(S(t, .12 + i * .05, .7 + i * .05)), k = (hh % 12 * 30 + mm / 2.0) * u; if (k != alt) { alt = k; std.Lage(0, 0, k); } });
            }
        }

        // ==================== Eigenes der Island (Büro, Spiegel, gewohnte Seiten): das Spiel malt nur den Rahmen ====================
        void Rahmen(Kn wo, double x, double y, double w, double h, bool an = true)
        {
            Tafel(wo, x, y, w, h, .7, an ? "b" : "o"); const double e = 9; double a = x + 4, v = y + 4, b = x + w - 4, u = y + h - 4; Isl.Svg("path", wo, "d", new Weg().M(a, v + e).V(v).h(e).M(b - e, v).h(e).v(e).M(b, u - e).v(e).h(-e).M(a + e, u).h(-e).v(-e), "fill", "none", "stroke-width", 1.5, "stroke", F(an ? "b" : "o"));
        }
        void BaueEigen(Box box, Seite seite, Eigen b, bool allein, bool knoepfe, double x, double y, double w, double h)
        {
            if (allein && !knoepfe && b.Element is Viewbox { Child: FrameworkElement kind } && kind.Width > 0 && kind.Height > 0)
            {
                // Breite Seiten bekommen die ganze Tafel unter der Karte, hohe die linke Spalte: was größer wird, gewinnt
                double q = kind.Width / kind.Height, y2 = 124, w2 = 448, h2 = y + h - y2; if (Math.Min(w2, h2 * q) > Math.Min(w, h * q) * 1.03) { y = y2; w = w2; h = h2; }
            }
            if (b.Key == "buero") w = BB - 2 * x;   // die Karte steht klein in der Kopfzeile, siehe LageVon
            var s = Isl.G(box.K); if (b.Rahmen) Rahmen(s, x, y, w, h); if (b.Element == null) { Rune(s, seite.Z, 40, x + w / 2 - 20, y + h / 2 - 20, "zeichen", 1.4).Deck = .6; return; }
            double i = b.Rahmen ? 3 : 0; var p = Isl.El(I($"left:{x + i}px;top:{y + i}px;width:{w - 2 * i}px;height:{h - 2 * i}px"), s); Isl.Haenge(p, b.Key, b.Element);
        }

        // ==================== Player: Welle als Fortschritt ====================
        static string MinSek(double s) => (int)(s / 60) + ":" + ((int)s % 60).ToString("00");
        static double Sekunden(string t) { double s = 0; foreach (var q in (t ?? "").Split(':')) s = s * 60 + (double.TryParse(q, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0); return s; }
        void BauePlayer(Box box, Seite seite, PlayerTeil b, double x, double y, double w, double h)
        {
            var m = b.M; if (m == null) { Leer(box.K, x, y, w, h, "musik", "Gerade läuft nichts"); return; } var s = Isl.G(box.K); const double cg = 54; var g = Isl.G(s).Lage(x, y); Isl.Svg("rect", g, "x", .5, "y", .5, "width", cg - 1, "height", cg - 1, "rx", 5, "fill", "url(#bw-stein)", "stroke", F("kante"), "stroke-width", 1); var stern = new List<Kn>();
            if (m.Bild != null) Isl.El("left:1px;top:1px;width:52px;height:52px;border-radius:5px", g).Bild = m.Bild; else { var st = Isl.G(g); st.Attr("fill", F("b")).Attr("stroke", F("b")); Isl.Svg("path", st, "d", "M10,38 L20,18 L31,27 L43,11 M31,27 L42,42", "fill", "none", "stroke-width", 1.3, "opacity", .8); var o = new[] { (10, 38), (20, 18), (31, 27), (43, 11), (42, 42) }; for (int i = 0; i < 5; i++) stern.Add(Isl.Svg("circle", st, "cx", o[i].Item1, "cy", o[i].Item2, "r", i == 2 ? 3.6 : 2.5)); }
            Text(s, x + cg + 13, y + 5, "font-size:19px;line-height:24px;font-weight:600", m.Titel, "t", w - cg - 13); Text(s, x + cg + 13, y + 30, "font-size:13.5px;line-height:18px;" + SCHMAL, string.Join(" · ", new[] { m.Wer, m.Album }.Where(q => !string.IsNullOrEmpty(q))), "t2", w - cg - 13);
            var we = b.Welle; if (we == null || we.Count < 2) { var r = R.Zufall((m.Titel ?? "").Sum(c => c) % 9999 + 1); we = Enumerable.Range(0, 24).Select(_ => 3 + Math.Round(r() * 7)).ToList(); }
            int n = we.Count * 2 - 1; double wy = y + cg + 32, wh = 19, bb = w / n; double ziel = K(m.Pos), ganz = Sekunden(m.Laenge); bool da = false, laeuft = m.Spielt; var pos = Isl.Feder(box.Neubau ? ziel : 0, .5, 1); var u = Flink(); var spiel = Isl.Feder(laeuft ? 1 : 0, .3, 1); if (box.Neubau) spiel.Ziel(laeuft ? 1 : 0);
            var ba = new (Kn E, double V)[n]; var bg = Isl.G(s); bg.Attr("stroke-linecap", "round").Attr("fill", "none"); Geometry Balken(int i, double hh) => new Weg().M(x + bb * (i + .5), wy - hh).V(wy + hh).Geo(); for (int i = 0; i < n; i++) { double a = i / 2.0, v = K(i % 2 == 1 ? (we[(int)Math.Floor(a)] + we[(int)Math.Ceiling(a)]) / 2 * .82 : we[(int)a], .6, 10); ba[i] = (Isl.Svg("path", bg, "d", Balken(i, v / 10 * wh), "stroke-width", bb * .52), v); }
            var jetzt = Isl.G(s); Isl.Svg("path", jetzt, "d", new Weg().M(0, -wh - 5).V(wh + 5), "fill", "none", "stroke-width", 1.6, "stroke", F("t")); Isl.Svg("path", jetzt, "d", new Weg().M(0, -wh - 10).l_(4.5, 5).l_(-4.5, 5).l_(-4.5, -5).Z(), "fill", F("t")); var links = Text(s, x, wy + wh + 6, "font-size:12.5px;line-height:16px;" + SCHMAL, m.Zeit, "t2"); Isl.El(I($"left:{x + w - 60}px;width:60px;top:{wy + wh + 6}px;text-align:right;white-space:nowrap;font-size:12.5px;line-height:16px;{SCHMAL}color:{F("t2")}"), s, m.Laenge);
            var griff = Fuehlt(Isl.El(I($"left:{x}px;top:{wy - wh - 6}px;width:{w}px;height:{2 * wh + 12}px"), box.K), u); void Setze(Point p) { ziel = K(p.X / w); pos.Ziel(ziel, .2); links.Text = ganz > 0 ? MinSek(ganz * ziel) : m.Zeit; SetzeHaupt(ziel, ganz > 0 ? links.Text : null); } if (m.Springe != null) { griff.Zeiger = true; griff.Runter = p => { da = true; Setze(p); }; griff.Zieht = p => { if (da) Setze(p); }; griff.Hoch = _ => { if (da) { da = false; m.Springe(ziel); } }; } else Fest(griff);
            double ky = wy + wh + 23; void Knopf(double dx, string z, double gr, double zg, double ruht, Action a) { var k = Feld(box.K, x + w / 2 - gr / 2 + dx, ky - gr / 2, gr, z, zg); var hin = Flink(); Fuehlt(k.H, hin); if (a != null) k.H.Klick = a; else Fest(k.H); box.Bei(_ => k.Waehle(Math.Max(ruht, hin.V))); }
            Knopf(-46, "rueck", 28, 15, 0, m.Zurueck); Knopf(0, laeuft ? "pause" : "spiel", 34, 17, .8, m.Pause); Knopf(46, "vor", 28, 15, 0, m.Weiter); if (b.Mischen != null) Knopf(-88, "mischen", 26, 14, b.MischtAn ? .8 : 0, b.Mischen); if (b.Wiederholen != null) Knopf(88, "wieder", 26, 14, b.WiederholtAn ? .8 : 0, b.Wiederholen);
            if (b.Zeile != null) { Isl.El(I($"left:{x}px;width:{w}px;top:{ky + 23}px;text-align:center;white-space:nowrap;text-overflow:ellipsis;font-size:14px;line-height:19px;font-weight:600;color:{F("t")}"), s, b.Zeile); Isl.El(I($"left:{x}px;width:{w}px;top:{ky + 42}px;text-align:center;white-space:nowrap;text-overflow:ellipsis;font-size:12.5px;line-height:17px;{SCHMAL}color:{F("t2")}"), s, b.Danach ?? ""); }
            int hell = -1, f = -1; var nahe = new bool[n]; box.Bei(t =>
            {
                if (!da && pos.Z != ziel && t > .1) pos.Ziel(ziel, .5); double v = K(pos.V), tk = Isl.T, sv = spiel.V; int bis = (int)Math.Ceiling(v * n - .5); if (bis != hell || f != fa) { hell = bis; f = fa; for (int i = 0; i < n; i++) { bool an = i < bis; ba[i].E.StrichFarbe(an ? fb : fo); ba[i].E.Deck = an ? 1 : .45; } }
                for (int i = 0; i < n; i++) { double nah = K(1 - Math.Abs((i + .5) / n - v) / .1) * sv; if (nah > 0 || nahe[i]) { nahe[i] = nah > 0; ba[i].E.D = Balken(i, ba[i].V / 10 * wh * (1 + .32 * nah * Math.Sin(tk * 7 + i * 1.3))); } } jetzt.Lage(x + w * v, wy); for (int i = 0; i < stern.Count; i++) stern[i].Deck = .6 + .4 * Math.Sin(tk * 3 + i * 1.6) * sv;
            });
        }

        // ==================== Aufteilung ====================
        /// <summary>Kleinste, größte und rollend noch brauchbare Höhe eines Bausteins: so gehen alle Seiten auf.</summary>
        static (double Mn, double Mx, double Not) Hoehe(Baustein b, Seite seite)
        {
            double mehr = K(seite.Mehr, 0, 300); switch (b)
            {
                case Liste l: { if (l.Zeilen.Count == 0) return (64, 150, 40); double mn = l.Zeilen.Sum(ZeileMin); return (mn, l.Zeilen.Sum(ZeileMax), Math.Min(mn, 96)); }
                case Regler r: return r.Zeilen.Count == 0 ? (64, 120, 40) : (r.Zeilen.Count * 40, r.Zeilen.Count * 54, Math.Min(r.Zeilen.Count * 40, 80));
                case Raster r: { if (r.Felder.Count == 0) return (64, 150, 40); int z = Reihen(r); return (z * 56 + (z - 1) * 8, z * 84 + (z - 1) * 8, z > 1 ? 88 : 56); }
                case Kurve _: return (96, 134, 80);
                case Ringe _: return (88, 100, 80);
                case Textfeld _: return (120, 224 + mehr, 90);
                case Chat _: return (120, 176 + mehr, 90);
                case Eingabe _: return (35, 38, 34);
                case Monat m: { double k = m.Zurueck != null || m.Weiter != null ? 21 : 0; return (118 + k, 136 + k, 112 + k); }
                case Uhren u: { int z = Math.Max(1, (u.Orte.Count + 1) / 2), z2 = Math.Min(z, 2); return (z * 81 + (z - 1) * 8, z * 108 + (z - 1) * 8, z2 * 81 + (z2 - 1) * 8); }
                case PlayerTeil p: { double k = p.M != null && p.Zeile != null ? 42 : 0; return (148 + k, 152 + k, 148 + k); }
                default: return (150, 224 + mehr, 90);
            }
        }
        void BaueSeite(Box box, Seite seite)
        {
            if (seite == null) return; double ende = box.M.H - 13; var zurueck = Feld(box.K, 17, 14, 28, "zurueck", 15); var hin = Flink(); zurueck.H.Geh = "start"; Fuehlt(zurueck.H, hin); box.Bei(_ => zurueck.Waehle(hin.V)); Text(box.K, 55, 16, "font-size:18px;line-height:24px;font-weight:600", seite.Titel, "t", (seite.Alles != null ? 246 : 304) + DX);
            if (seite.Alles != null)
            {
                var u = Flink(); var k = Fuehlt(Isl.El(I($"left:{308 + DX}px;top:16px;width:50px;height:24px"), box.K), u); k.Klick = seite.Alles; Flaeche(k, 50, 24, F("feld"), .8); var li = Flaeche(k, 50, 24, F("b"), 0); var r = Isl.Svg("rect", k, "x", .5, "y", .5, "width", 49, "height", 23, "rx", 4.5, "fill", "none", "stroke-width", 1); Isl.El("left:0;top:0;width:50px;text-align:center;font-size:12.5px;line-height:24px;" + SCHMAL + "color:" + F("t"), k, "Alles"); box.Bei(_ => { li.Deck = .22 * u.V; r.StrichFarbe(Mische(frand, fb, u.V)); });
            }
            var bl = seite.Bloecke.Where(b => !(b is Knoepfe)).ToList(); var kn = seite.Bloecke.OfType<Knoepfe>().SelectMany(k => k.Felder).ToArray(); unten = OBEN; if (kn.Length > 0) BaueKnoepfe(box, new Knoepfe(kn), KX, 134, KB, ende - 134);
            if (bl.Count == 0) { if (kn.Length > 0) return; Leer(box.K, SX, OBEN, SB, 150, seite.Z, "Hier ist noch nichts"); unten = OBEN + 160; return; }
            bool ruf = bl.Count == 1 && bl[0] is Liste { Zeilen: { Count: 1 } } && seite.Key is "call" or "teams" or "discord"; ruf = ruf && bl.Count == 1 && bl[0] is Liste q1 && q1.Zeilen.Count == 1;
            var hoch = bl.Select(b => ruf ? (Mn: 146.0, Mx: 146.0, Not: 146.0) : Hoehe(b, seite)).ToList(); double frei = ende - OBEN - 10 * (bl.Count - 1), mn = hoch.Sum(q => q.Mn), mx = hoch.Sum(q => q.Mx), no = hoch.Sum(q => q.Not);
            // Reicht der Platz, wächst alles gleich; sonst geben zuerst die nach, die rollen können
            double auf = K((frei - mn) / Math.Max(1, mx - mn)), gibt = mn > frei ? K((mn - frei) / Math.Max(1, mn - no)) : 0, eng = no > frei ? frei / no : 1, y = OBEN; for (int i = 0; i < bl.Count; i++)
            {
                double h = Math.Floor(mn > frei ? M(hoch[i].Mn, hoch[i].Not, gibt) * eng : M(hoch[i].Mn, hoch[i].Mx, auf)); string key = "b" + i; switch (bl[i])
                {
                    case Liste l when ruf: Allein(box, l.Zeilen[0], SX, y, SB, h); break;
                    case Liste l: BaueListe(box, seite, l, key, SX, y, SB, h); break;
                    case Regler r: BaueRegler(box, seite, r, key, SX, y, SB, h); break;
                    case Raster r: BaueRaster(box, seite, r, key, SX, y, SB, h); break;
                    case Kurve k: BaueKurve(box, seite, k, SX, y, SB, h); break;
                    case Ringe r: BaueRinge(box, seite, r, SX, y, SB, h); break;
                    case Textfeld t: BaueText(box, t, key, SX, y, SB, h); break;
                    case Chat c: BaueChat(box, seite, c, key, SX, y, SB, h); break;
                    case Eingabe e: BaueEingabe(box, e, SX, y, SB, h); break;
                    case Monat m: BaueMonat(box, m, SX, y, SB, h); break;
                    case Uhren u: BaueUhren(box, seite, u, key, SX, y, SB, h); break;
                    case PlayerTeil p: BauePlayer(box, seite, p, SX, y, SB, h); break;
                    case Eigen e: BaueEigen(box, seite, e, bl.Count == 1, kn.Length > 0, SX, y, SB, h); break;
                }
                y += h + 10;
            }
            unten = y;
        }
    }
}
