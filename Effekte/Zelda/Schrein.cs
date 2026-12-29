using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using static System.Math;
using static DynamicIsland.Zelda.R;

namespace DynamicIsland.Zelda
{
    public partial class Totk
    {
        /// <summary>
        /// Schrein: Die Insel ist selbst das Bauwerk. Vor jedem Wechsel schließt sich ein Tor, dahinter wird der Inhalt getauscht, dann geht es wieder auf.
        /// Der Bau der Seiten kommt von Tears of the Kingdom, Umriss, Material, Tor und alle festen Teile sind eigene Entwürfe (Stufentor.cs, Bogentor.cs).
        /// </summary>
        public abstract class Schrein : Totk
        {
            /// <summary>So lange braucht das Tor zum Schließen; erst dann ist der neue Inhalt da.</summary>
            protected const double SPERRE = .15;
            const string ZURUECK = "M17,6 L9,12 L17,18 Z M7,6 V18", WEITER = "M7,6 L15,12 L7,18 Z M17,6 V18", PAUSE = "M9,6 V18 M15,6 V18", LOS = "M8,5.5 L18.5,12 L8,18.5 Z";

            // ================= Federn unter ihrem Namen =================
            readonly Dictionary<string, Feder> fe = new Dictionary<string, Feder>();
            protected double V(string n) => fe.TryGetValue(n, out var f) ? f.V : 0;
            protected void Setze(string n, double z, double an = .42, double da = 1, bool sofort = false) { if (!fe.TryGetValue(n, out var f)) { fe[n] = f = Isl.Feder(z); return; } if (sofort) f.Setze(z); else if (f.Z != z) f.Ziel(z, an, da); }
            /// <summary>Ein fester Teil: Mitte x/y (x von der Mitte der Insel), Größe und Deckkraft.</summary>
            protected void Platz(string n, (double X, double Y, double S, double A) o, bool sofort, double an, double da) { Setze(n + "x", o.X, an, da, sofort); Setze(n + "y", o.Y, an, da, sofort); Setze(n + "s", o.S, an, 1, sofort); Setze(n + "a", o.A, an * .8, 1, sofort); }

            // ================= Tor =================
            double wechselSeit = -9; bool ohneTor = true; double spaet;
            /// <summary>Sekunden, seit der Inhalt hinter dem Tor da ist.</summary>
            protected double Da => Isl.T - (Isl.Box?.Seit ?? 0) - spaet;
            protected bool MitTor => !ohneTor;
            /// <summary>0 offen, 1 zu: solange das Tor schließt. Danach zählt Da.</summary>
            protected double Schliesst => ohneTor ? 0 : R.Stueck(Isl.T - wechselSeit, 0, SPERRE);
            protected bool Getauscht => ohneTor || Isl.T - wechselSeit >= SPERRE;
            /// <summary>Claude ist fertig: Die ganze Insel spielt das Ende eines Schreins.</summary>
            protected bool Ende => Endet(D, Isl.Zustand, Isl.Wahl);
            private protected static bool Endet(Daten d, string z, Wahl w) => z == "hinweis" && w.SchreinEnde && d.Nachricht?.Fertig == true;
            protected bool Seitig => Grosser(Isl.Zustand);
            protected string ArtJetzt => Insel.Art(Isl.Zustand);
            /// <summary>Seiten mit eigenem Raum: Start, laufende Musik und laufender Timer. Alle anderen zeigen Listen und Knöpfe vor der Halle.</summary>
            protected string Raum { get { string z = ArtJetzt; if (z == "start") return "start"; if (z != "seite") return z == "wetter" ? "liste" : ""; var s = Isl.Box?.Seite; return RaumVon(s); } }
            protected static string RaumVon(Seite s) => s?.Key == "player" && s.Bloecke.OfType<PlayerTeil>().Any(p => p.M != null) ? "player" : s?.Key == "timer" && s.Haupt?.Wert != null && !s.Bloecke.OfType<Regler>().Any() ? "timer" : "liste";
            /// <summary>Beim Landen des Lichts: Sekunde im Ablauf vom Schrein-Ende.</summary>
            protected const double LANDET = 2.25;
            /// <summary>Wie viele der fünf Lichter an sind; nach fünf beginnt die Reihe neu. Beim Schrein-Ende geht das neue erst an, wenn es gelandet ist.</summary>
            protected int Lichter { get { int g = Max(Ende ? 1 : 0, D.Geschafft), n = g <= 0 ? 0 : (g - 1) % 5 + 1; return Ende && Da < LANDET ? n - 1 : n; } }
            protected int NeuesLicht => Ende ? Max(0, D.Geschafft - 1) % 5 : -1;

            // ================= Ebenen =================
            protected Kn mitteHinten, mitteGrund, mitteTor, mitteVorne; Kn uhrwerk, wetterZ, wetterG, wetterK; string wetterPlan;
            protected Kn Malen(Kn wo, Action<Stift> z) { var k = Isl.Neu("malen", wo); k.Zeichner = z; return k; }
            protected Color Far(string n) => Isl.Palette.Farbe(n);
            protected static Color C(string s) => Farben.Lies(s);
            protected Brush kapselSchatten;

            public override Kartenrand Rand => null;
            public override Thickness Ueberstand => new Thickness(0);
            public override bool Trifft(Point p) => false;
            /// <summary>Halber Umriss rechts von der Mitte, von oben nach unten.</summary>
            protected abstract List<Point> Halb(double w, double h, double innen = 0);
            protected static Geometry Ganz(List<Point> halb, double cx = 0) { var l = new List<Point>(halb.Count * 2); foreach (var p in halb) l.Add(new Point(cx + p.X, p.Y)); for (int i = halb.Count - 1; i >= 0; i--) if (halb[i].X > .001) l.Add(new Point(cx - halb[i].X, halb[i].Y)); return Stift.Zug(l, true); }
            public override Geometry Formweg(double w, double h, double r) => Ganz(Halb(w, h), w / 2);
            public override Geometry Lichtweg(double w, double h, double r) => Ganz(Halb(w, h, 1.1), w / 2);
            /// <summary>Stück eines Linienzugs zwischen zwei Längen; seite −1 spiegelt.</summary>
            protected static Geometry Teilstueck(IList<Point> p, double a, double b, int seite = 1)
            {
                var l = new List<Point>(); double u = 0; for (int i = 1; i < p.Count; i++) { double d = (p[i] - p[i - 1]).Length; if (d < 1e-6) continue; double x = Klemm((a - u) / d), y = Klemm((b - u) / d); if (y > x) { Point O(double q) => new Point(seite * Misch(p[i - 1].X, p[i].X, q), Misch(p[i - 1].Y, p[i].Y, q)); if (l.Count == 0) l.Add(O(x)); l.Add(O(y)); } u += d; }
                return Stift.Zug(l);
            }
            protected static double Laenge(IList<Point> p) { double l = 0; for (int i = 1; i < p.Count; i++) l += (p[i] - p[i - 1]).Length; return l; }
            /// <summary>Licht läuft vom Scheitel zu beiden Seiten um die Insel und verlischt von hinten nach vorne.</summary>
            protected static void Umlauf(Stift s, List<Point> p, double t, Color f, double dauer = 1.1, double nach = .42, double stark = 1)
            {
                double L = Laenge(p), k = L * Weich(R.Stueck(t, 0, dauer)), h = L * Weich(R.Stueck(t, nach, dauer + nach)); if (k - h < .5) return;
                foreach (int u in new[] { 1, -1 }) for (int i = 0; i < 6; i++) s.Leucht(Teilstueck(p, Misch(h, k, i / 6.0), k, u), i == 5 ? Colors.White : f, (i == 5 ? 1.6 : 2.6) * stark, .22 + i * .13, i % 2 == 1 ? 9 : 0);
            }

            public override void Baue()
            {
                Verlaeufe(); Material(); bo = Isl.Feder(0); takt = Isl.Feder(0); ladung = Isl.Feder(0); himmel = Isl.Feder(0); voll = Isl.Feder(AkkuVoll); mausX = Isl.Feder(0, .55, 1); mausX.Schmuck = true;
                schatten = Fl(Isl.G(Isl.Hinten), null, "schatten"); schatten.Schein(Isl.Pinsel("rgba(0,0,0,.34)"), 9, 0, 5); mitteHinten = Mitte(Isl.Hinten); mitteGrund = Mitte(Isl.Grund); mitteTor = Mitte(Isl.Flaeche); mitteVorne = Mitte(Isl.Vorne); kleber = Isl.G(mitteVorne);
                BaueRaum();
                wetterG = Isl.G(mitteTor); wetterG.Geh = "wetter"; wetterG.Griff = new Rect(-16, -16, 32, 32); wetterZ = Isl.G(wetterG); wetterK = Tx(wetterG, 14, 6.6, "", 19, "w", Zahlschrift, 600, "start");
                uhrwerk = Isl.G(mitteTor); uhr = Tx(uhrwerk, 0, 14.2, D.Zeit, 40, "w", Zahlschrift, 600); Hof(uhr, 5, "uhrhof"); WetterNeu();
            }
            protected Feder mausX;
            protected abstract string Zahlschrift { get; }
            /// <summary>Eigene Verläufe zum Material.</summary>
            protected abstract void Material();
            protected abstract void BaueRaum();
            /// <summary>Alle festen Teile an ihre Plätze schicken.</summary>
            protected abstract void Orte(string z, Seite s, double w, double h, bool sofort, double an, double da);
            protected abstract void Male(double w, double h, double t);
            void WetterNeu()
            {
                if (D.Wetter == null) { wetterPlan = null; wetterZ.Leeren(); wetterK.Text = ""; return; } string p = D.Wetter.Code + "|" + D.Wetter.Tag; wetterK.Text = D.Wetter.Grad + "°"; if (p == wetterPlan) return; wetterPlan = p; wetterZ.Leeren(); var g = Isl.G(wetterZ); g.Lage(-12, -12); g.Fuell = Pi("w"); g.Innen(WetterText(D.Wetter.Code, D.Wetter.Tag, "kapsel"));
            }

            public override void Bild(double w, double h, double r)
            {
                foreach (var k in mitten) k.Lage(w / 2, 0); if (Abs(mausX.Z - (Seitig ? Isl.MausX : 0)) > .03) mausX.Ziel(Isl.Ruhig ? 0 : Seitig ? Round(Isl.MausX * 25) / 25 : 0);
                string f = I($"{w:0.0},{h:0.0},{Formstand}"); if (f != formAlt) { formAlt = f; schatten.D = Formweg(w, h, r); }
                Male(w, h, Isl.T);
                double ua = Klemm(V("ua")) * Durchs(V("ux")); uhrwerk.An = ua > .02; if (ua > .02) { uhrwerk.Deck = ua; uhrwerk.Lage(F2(V("ux")), F2(V("uy")), 0, F2(Max(.05, V("us") / 40) * 100) / 100); }
                double wa = Klemm(V("wa")) * Durchs(V("wx")); wetterG.An = wa > .02 && D.Wetter != null; if (wetterG.An) { double s = V("ws"), g = Klemm(V("gross")); wetterG.Deck = wa; wetterG.Lage(F2(V("wx") - Misch(s * .62, 0, g)), F2(V("wy")), 0, F2(Max(.05, s / 24))); wetterK.Deck = Klemm(1 - g * 1.8); wetterK.An = wetterK.Deck > .01; }
            }
            /// <summary>Uhr, Wetter und Akku wandern zwischen den Räumen: 1 = zu sehen, 0 = gerade hinter dem geschlossenen Tor.</summary>
            protected virtual double Durchs(double x) => 1;
            string formAlt; protected virtual string Formstand => "";
            /// <summary>Zeit in groben Schritten: Schmuck braucht keine 60 Bilder.</summary>
            protected double Grob(double jeSekunde = 24) => Isl.Ruhig ? 0 : Floor(Isl.T * jeSekunde) / jeSekunde;

            // ================= Zustände =================
            public override Mass Mass(Insel isl, string z, Seite seite = null)
            {
                string a = Insel.Art(z);
                if (a == "hinweis") { if (Endet(isl.D, z, isl.Wahl)) return new Mass(Min(400, Max(300, Schriftbreite(isl, isl.D.Nachricht.Text, 13, false) + 90)), 94, 32); return new Mass(Textbreit(isl, isl.D.Nachricht, 0), 50, 25); }
                if (a == "warten") { var (_, _, ganz) = Knopfbreiten(isl); return new Mass(Textbreit(isl, isl.D.Warten, ganz > 0 ? ganz + 22 : 0), 50, 25); }
                if (a == "laden") return new Mass(230 + 2 * Seitenluft, 36, 18);
                return base.Mass(isl, z, seite);
            }
            /// <summary>So viel Platz nimmt das Mauerwerk links und rechts im kleinen Hinweis weg.</summary>
            protected abstract double Seitenluft { get; }
            double Schriftbreite(Insel isl, string s, double px, bool fett) => string.IsNullOrEmpty(s) ? 0 : isl.El(I($"font-size:{px}px;") + Stil(fett ? FETT : ""), null, s).Textbreite;
            double Textbreit(Insel isl, HinweisDaten n, double rechts) => n == null ? 300 : Round(Klemm(Max(Schriftbreite(isl, n.Wer, 15, true), Schriftbreite(isl, n.Text, 12.8, false)) + 58 + 2 * Seitenluft + 16 + rechts, 300, 390));

            static bool Leicht(string z) => MehrDaten.Ist(z) || z is "ruhe" or "musik" or "laden";
            public override bool Wechsel(Box alt, Box neu, string von, string nach)
            {
                var v = boxen[alt]; v.Geht = true; bool leise = Isl.Ruhig || Leicht(von) && Leicht(nach);   // Drüberfahren öffnet kein Tor
                if (leise) { ohneTor = true; spaet = 0; var p0 = v.Teile.Select(s => s.P).ToArray(); var teile = v.Teile.ToArray(); Isl.Lauf(.14, q => { for (int i = 0; i < teile.Length; i++) teile[i].Setz(p0[i] * (1 - Sinus(q))); }, null, 0, () => Isl.Entferne(alt)); return true; }
                ohneTor = false; wechselSeit = Isl.T; spaet = SPERRE; boxen[neu].Spaet = SPERRE; var n = neu.K; n.An = false; var extra = v.Extra.ToArray(); Isl.Lauf(SPERRE, q => { alt.K.Deck = 1 - Klemm(q * 1.3); foreach (var x in extra) x.Deck = alt.K.Deck; }, null, 0, () => { Isl.Entferne(alt); n.An = true; if (Isl.Box != null) Isl.Box.K.An = true; }); return true;
            }
            public override void Uebergang(string alt, string neu)
            {
                bool gross = Grosser(neu); double an = gross ? .44 : .38, da = gross ? .84 : 1; var m = Isl.Box.M; if (alt == null) { ohneTor = true; spaet = 0; }
                if (Endet(D, neu, Isl.Wahl)) Isl.Lauf(.01, _ => { }, null, SPERRE + LANDET, () => Isl.Gelandet?.Invoke()); Setze("gross", gross ? 1 : 0, an, 1, alt == null); Orte(neu, Isl.Box.Seite, m.W, m.H, alt == null, an, da); Stimmung(); if (alt != null) voll.Ziel(AkkuVoll, .5, 1);
            }
            public override void Frisch()
            {
                if (Isl.NurKreis) return; uhr.Text = D.Zeit; WetterNeu(); Stimmung(); voll.Ziel(AkkuVoll, .5, 1); if (Isl.Zustand != null && Isl.Box != null) Orte(Isl.Zustand, Isl.Box.Seite, Isl.Box.M.W, Isl.Box.M.H, false, .38, 1);
            }
            public override void Gewaehlt(string was) { formAlt = null; foreach (var k in Gemalt) k.Nochmal(); }
            protected abstract IEnumerable<Kn> Gemalt { get; }

            public override void Inhalt(Box box, string zustand, Seite seite)
            {
                var b = NeueBox(box); if (box.Neubau) { b.Spaet = spaet; box.K.An = Getauscht; } b.Sofort = Isl.Ruhig || Grosser(zustand) && Baukasten.Eigen(Isl, "auf"); if (Grosser(zustand)) b.Tempo = 1.25;
                switch (Insel.Art(zustand))
                {
                    case "maus": case "musikm": case "mehr": Mehr(b, Insel.Art(zustand)); break;
                    case "ruhe": if (D.Wetter == null && !D.HatAkku) Text(b, b.B.M.W - Seitenluft - 74, 10, D.Jetzt.ToString("ddd, d. MMM", CultureInfo.GetCultureInfo("de-DE")), 11.5, "t2", "text-align:right;", .1, 4, 66); break;
                    case "hinweis": if (Endet(D, zustand, Isl.Wahl)) EndeText(b); else Nachricht_(b, D.Nachricht, false); break;
                    case "warten": Nachricht_(b, D.Warten, true); break;
                    case "musik": Musik_(b); break;
                    case "laden": Laden_(b); break;
                    case "start": Start_(b); break;
                    case "wetter": Wetter_(b); break;
                    case "seite": var s = seite ?? new Seite(zustand.Substring(2), "", "kreis"); string raum = RaumVon(s); if (raum == "player") { ZurueckKnopf(b); Player_(b, s); } else if (raum == "timer") { ZurueckKnopf(b); Timer_(b, s); } else SeiteBauen(b, s); break;
                }
            }

            // ---------- Kleine Zustände ----------
            /// <summary>Fassung für Bild oder Zeichen, Mitte x/y, halbe Größe r.</summary>
            protected abstract Kn Rahmen(Kn wo, double x, double y, double r, string leucht);
            private protected void Marke(Bx b, HinweisDaten n, double x, double y, double r, string farbe)
            {
                var e = Isl.G(b.K); if (n.Bild != null) { Rahmen(e, x, y, r, farbe); Rundbild(e, n.Bild, x, y, r - 2.6); } else { Rahmen(e, x, y, r, farbe); Hof(Zeichne(e, n.Z ?? "glocke", x, y, r * 1.12, "w", 1.8), 2.5, farbe); }
                Stueck_(b, .08, p => { e.Deck = p; e.Lage(0, F2((1 - p) * -14)); }, .28, t => Federweg(t, .36, .72));
            }
            void Nachricht_(Bx b, HinweisDaten n, bool frage)
            {
                if (n == null) return; double w = b.B.M.W, l = Seitenluft, x = 33 + l, re = w - 16 - l; string f = frage ? "o" : n.Fehler ? "rot" : "g"; Marke(b, n, x, 25, 15, f); bool balken = !frage && n.Wert.HasValue; double hoch = balken ? -3 : 0;
                if (frage)
                {
                    double y = re; void Knopf(string s, double breit, bool haupt, Action tipp, double warte, string name)
                    {
                        var e = Isl.El(I($"left:{F2(y - breit)}px;top:11px;width:{breit}px;height:28px"), b.K); e.Klick = tipp; var u = Dauer(b, name, 0, .24, 1); var d = Flaechenform(0, 0, breit, 28, 14).Geo(); var hof = Hofbei(e, q => Hof(Fl(q, d, f), 6)); Rand_(Fl(e, d, haupt ? "tafelhell" : "kapsel"), haupt ? f : "ra", 1.2); Wort(e, 0, 6, s, 12.8, "w", FETT + "text-align:center;", breit); e.Rein = () => u.Ziel(1); e.Raus = () => u.Ziel(0); Stueck_(b, warte, Sanft(e, 8)); b.Immer.Add(t => hof(u.V * .8)); y -= breit + 7;
                    }
                    var (bj, bn, _) = Knopfbreiten(Isl); if (bj > 0) Knopf(n.JaText, bj, true, n.Ja, .24, "ja"); if (bn > 0) Knopf(n.NeinText, bn, false, n.Nein, .28, "nein"); re = y - 3;
                }
                double platz = Max(40, re - x - 25); Text(b, x + 25, Mittig(6.5, 50, 15, n.Text) + hoch, n.Wer, 15, n.Fehler ? "rot" : "w", FETT, .1, 5, platz); if (!string.IsNullOrEmpty(n.Text)) Text(b, x + 25, 26 + hoch, n.Text, 12.8, "t2", "", .16, 5, platz);
                if (balken) { var e = Isl.G(b.K); Energie(b, e, x + 26, 44, platz - 4, b.B, n.Wert.Value, f); Stueck_(b, .14, Sanft(e, 0)); }
            }
            /// <summary>Text beim Schrein-Ende; das Tor davor malt der Raum.</summary>
            void EndeText(Bx b)
            {
                var n = D.Nachricht; double w = b.B.M.W, platz = w - 60; void Zeile(double y, string s, double px, string f, string mehr, double warte) { var e = Wort(b.K, 30, y, s, px, f, mehr + "text-align:center;", platz, 1.2); Stueck_(b, warte, p => { e.Deck = p; e.Lage(0, F2((1 - p) * 4)); }, .3); }
                Zeile(10, "Geschafft", 12.5, "o3", FETT, EndeAb); Zeile(26, n.Wer, 20, "w", FETT, EndeAb + .06); if (!string.IsNullOrEmpty(n.Text)) Zeile(51, n.Text, 13, "t2", "", EndeAb + .22);
            }
            protected abstract double EndeAb { get; }
            void Musik_(Bx b)
            {
                var m = D.Musik; double w = b.B.M.W, l = Seitenluft; if (m == null) { Text(b, 20 + l, 10, "Keine Musik", 13, "w", FETT, .1, 5, w - 60); return; }
                Marke(b, new HinweisDaten { Bild = m.Bild, Z = "musik" }, 28 + l, 18, 12, "g"); double re = w - 44 - l; Text(b, 48 + l, Mittig(3, 36, 13, m.Wer), m.Titel, 13, "w", FETT, .1, 5, re - 48 - l); if (!string.IsNullOrEmpty(m.Wer)) Text(b, 48 + l, 18.5, m.Wer, 11, "t2", "", .14, 5, re - 48 - l);
                var g = Hof(Isl.G(b.K), 2); var st = Enumerable.Range(0, 5).Select(i => Re(g, re + 5 + i * 5, 10, 3, 14, 0, "g")).ToArray(); Stueck_(b, .16, p => g.Deck = p); double war = -1;
                b.Immer.Add(_ => { double t = Grob(20) + takt.V; if (t == war) return; war = t; for (int i = 0; i < 5; i++) { double h = F2(3 + 12 * Klemm(takt.V) * Pow(Abs(Sin(Isl.T * (2.6 + i * .37) + i * 1.9)), 1.3)); st[i].H = h; st[i].Y = 18 - h / 2; } });
            }
            void Laden_(Bx b)
            {
                var n = D.Laden; double w = b.B.M.W, l = Seitenluft; if (n == null) return; string f = n.Fehler ? "rot" : "g"; Marke(b, n, 27 + l, 17, 11.5, f); double re = w - 18 - l; var wert = Text(b, re, 9.5, n.Text, 12.5, f, FETT, .14, 4, 96, true); double bt = Min(96, wert.Textbreite); Text(b, 46 + l, 9, n.Wer, 13, n.Fehler ? "rot" : "w", FETT, .1, 4, Max(30, re - bt - 8 - 46 - l));
                if (n.Wert is double v) { var e = Isl.G(b.K); Energie(b, e, 46 + l, 30.5, re - 46 - l, b.B, v, f); Stueck_(b, .1, Sanft(e, 0)); }
            }

            // ---------- Drüberfahren ----------
            internal override double MehrRand(Bx b, string z) => b.B.M.W - 14 - Seitenluft * .7;
            new void Mehr(Bx b, string z)
            {
                var m = D.Mehr; if (m == null) return; bool zwei = m.Stufe == 2; double w = b.B.M.W, l = 14 + Seitenluft * .7, re = w - l;
                if (z == "maus")
                {
                    if (m.Zeile is MehrZeile q) Tafelzeile(b, q, 38, l, re, .06, "o"); if (zwei) { double x = l; if (m.Knoepfe.Count > 0) MehrKnoepfe(b, x, 65, re); else if (m.Zweite is MehrZeile p) Tafelzeile(b, p, 65, l, re, .1, "g"); } return;
                }
                if (z == "musikm")
                {
                    var q = D.Musik; if (q == null) { Text(b, l, 12, "Keine Musik", 14, "w", FETT, .08, 4, re - l); return; }
                    Marke(b, new HinweisDaten { Bild = q.Bild, Z = "musik" }, l + 17, 23, 16, "g"); double x = l + 42; Text(b, x, Mittig(6, 42, 14.5, q.Wer), q.Titel, 14.5, "w", FETT, .08, 4, re - x); if (!string.IsNullOrEmpty(q.Wer)) Text(b, x, 24, q.Wer, 12, "t2", "", .1, 4, re - x);
                    if (q.Laenge != "") { double y = 51; Text(b, l, y - 7.5, q.Zeit, 11.5, "g", FETT, .12, 3); Text(b, re, y - 7.5, q.Rest, 11.5, "t2", "", .12, 3, 0, true); var e = Isl.G(b.K); Energie(b, e, l + 36, y, re - l - 80, b.B, q.Pos, "g"); Stueck_(b, .08, Sanft(e, 0)); }
                    if (zwei) MehrKnoepfe(b, l, 65, re); return;
                }
                if (m.Zahl != "") { double px = 25, x = Max(l + 74, l + Isl.El(I($"font-size:{px}px;") + Stil(FETT), null, m.Zahl).Textbreite + 12); Text(b, l, 6, m.Zahl, px, "g", FETT, .06, 4); Text(b, x, string.IsNullOrEmpty(m.Text) ? 14 : 7, m.Titel, 13, "w", FETT, .08, 4, re - x); Text(b, x, 23, m.Text, 11.5, "t2", "", .1, 4, re - x); }
                else { Marke(b, new HinweisDaten { Bild = m.Bild, Z = m.Z }, l + 15, 22, 14, "g"); double x = l + 38; Text(b, x, Mittig(5, 42, 14, m.Text), m.Titel, 14, "w", FETT, .08, 4, re - x); Text(b, x, 23, m.Text, 12, "t2", "", .1, 4, re - x); }
                if (m.Wert is double v) { var e = Isl.G(b.K); Energie(b, e, l + 2, 49, re - l - 4, b.B, v, "g"); Stueck_(b, .08, Sanft(e, 0)); } else if (m.Fuss != "" && !zwei) Text(b, l, 42, m.Fuss, 11.5, "t2", "", .12, 4, re - l);
                if (zwei) { double x = MehrKnoepfe(b, l, 61, re); if (m.Fuss != "" && re - x > 40) Text(b, x + 4, 65, m.Fuss, 12, "t2", "", .16, 4, re - x - 4); }
            }
            /// <summary>Eine Zeile unter der Uhr: Zeit, Text und wie lange noch.</summary>
            private protected virtual void Tafelzeile(Bx b, MehrZeile q, double y, double l, double re, double warte, string farbe)
            {
                var e = Isl.El(I($"left:{l}px;top:{y}px;width:{re - l}px;height:20px"), b.K); if (q.Geh != null) e.Geh = q.Geh; var a = Wort(e, 0, 1.5, q.A, 13.2, farbe, FETT, re - l); double x = Min(re - l, a.Textbreite) + 9; Kn c = string.IsNullOrEmpty(q.C) ? null : WortR(e, re - l, 2, q.C, 12, "t2"); double r2 = re - l - (c != null ? c.Textbreite + 9 : 0); if (!string.IsNullOrEmpty(q.B) && r2 - x > 14) Wort(e, x, 1.5, q.B, 13.2, "w", "", r2 - x); Stueck_(b, warte, Sanft(e, 4));
            }

            // ---------- Start ----------
            protected struct Startzeile { public string Links, Text, Rechts, Z, Geh; public Action Tipp; public bool Termin; }
            /// <summary>Die drei Zeilen der Startseite: Termine, danach was sonst ansteht.</summary>
            protected List<Startzeile> Zeilen_()
            {
                var l = D.Termine.Take(3).Select(t => new Startzeile { Links = t.H + ":" + t.M.ToString("00"), Text = t.Text, Geh = "s:calendar", Termin = true }).ToList(); if (l.Count == 0 && D.Statt.Count < 3) l.Add(new Startzeile { Text = "Heute keine Termine mehr" });
                foreach (var q in D.Statt.Take(3 - l.Count)) l.Add(new Startzeile { Text = q.T, Rechts = q.R, Z = q.Z, Tipp = q.Tipp }); return l;
            }
            private protected abstract void Start_(Bx b);
            /// <summary>Zeile mitten auf Stufe oder Tafel: Uhrzeit oder Zeichen, Text, leiser Rest; zusammen mittig.</summary>
            protected void Zeilentext(Kn e, Startzeile q, double breit, double hoch, bool erste)
            {
                double max = breit - 28, x = 0; Kn a = null, r = null; const double px = 13.4; double y = hoch / 2 - px * .62 + (Zahlschrift == ZAHL ? 1.2 : -1); if (!string.IsNullOrEmpty(q.Links)) { a = Wort(e, 0, y, q.Links, px, erste ? "o" : "g4", FETT); x = a.Textbreite + 9; } else if (q.Z != null) x = 22;
                if (!string.IsNullOrEmpty(q.Rechts)) r = Wort(e, 0, y + .8, q.Rechts, 12, "t2"); double rb = r != null ? r.Textbreite + 9 : 0; var t = Wort(e, 0, y, q.Text, px, q.Links == null && q.Z == null ? "t2" : "w", "", Max(20, max - x - rb)); double tb = Min(Max(20, max - x - rb), t.Textbreite), ganz = x + tb + rb, x0 = (breit - ganz) / 2;
                if (a != null) a.Links = x0; else if (q.Z != null) Zeichne(e, q.Z, x0 + 8, hoch / 2 - .5, 14, "g", 1.8); t.Links = x0 + x; if (r != null) r.Links = x0 + x + tb + 9;
            }
            /// <summary>Regentropfen, Mitte x/y.</summary>
            protected Kn Tropfenbild(Kn wo, double x, double y, double s) { var g = Isl.G(wo); var q = Li(g, Weg.Aus("M12,3.4 Q18.4,11.4 18.4,15 Q18.4,21 12,21 Q5.6,21 5.6,15 Q5.6,11.4 12,3.4 Z"), "g4", 2.6); q.Lage(x - s / 2, y - s / 2, 0, s / 24); return Hof(g, 2.5); }
            /// <summary>Das Datum unter der Uhr, an Festtagen der Gruß.</summary>
            protected (string Text, bool Gruss) Datumzeile(double px, double platz) { var (tag, dat, gruss) = Tagtext(px, platz); return (gruss ? tag : dat == "" ? tag : tag + ", " + dat, gruss); }
            private protected void Kachelreihe(Bx b, double y, double weit, Func<double, double> senk)
            {
                b.Kacheln = true; var c = new Ct { X = b }; int n = Min(8, D.Kacheln.Count); if (n == 0) return; double je = n > 1 ? Min(weit, (BB - 70) / n) : 0; for (int i = 0; i < n; i++) { double v = i - (n - 1) / 2.0; Eiland(c, b.K, D.Kacheln[i], BB / 2 + v * je, y - senk(v), "k" + i, je - 2, i, .16 + Abs(v) * .03, true); }
            }
            /// <summary>Knöpfe eines eigenen Raums in einer Reihe.</summary>
            private protected void Knopfreihe(Bx b, List<Feld> l, double y, double weit, Func<double, double> senk = null)
            {
                var c = new Ct { X = b }; int n = l.Count; double je = n > 1 ? Min(weit, (BB - 56) / n) : weit; for (int i = 0; i < n; i++) { double v = i - (n - 1) / 2.0; Eiland(c, b.K, l[i], BB / 2 + v * je, y - (senk?.Invoke(v) ?? 0), "r" + i, je - 3, i, .16 + Abs(v) * .03, false); }
            }

            // ---------- Wetter ----------
            void Wetter_(Bx b)
            {
                ZurueckKnopf(b); var c = new Ct { X = b, Links = SeitenLinks, Unten = b.B.M.H - 13, S = new Seite("weather", "Wetter", "wolke") }; Text(b, KopfX, 15.5, D.Ort == "" ? "Wetter" : D.Ort, 18, "w", FETT, .06, 5, 220); var w = D.Wetter; if (w == null) { LeerBau(c, "Gerade kein Wetter", OBEN, 150); return; }
                double l = SeitenLinks + 4, y0 = 46, unten = 158 + DY * .45; var g = Isl.G(b.K); g.Lage(l, y0 + 4, 0, 2.1); g.Fuell = Pi("w"); g.Innen(WetterText(w.Code, w.Tag, "kapsel")); Stueck_(b, .08, p => g.Deck = p); Text(b, l + 60, y0 - 2, w.Grad + "°", 40, "w", FETT, .08, 5); Text(b, l + 60, y0 + 46, w.Min + " – " + w.Max + "°", 12.5, "t2", "", .1, 4);
                Text(b, l, y0 + 66, w.Text, 13, "w", FETT, .1, 4, 150); Text(b, l, y0 + 84, "Gefühlt " + w.Gefuehlt + "° · Wind " + w.Wind + " km/h", 11.5, "t2", "", .12, 4, 158);
                var st = D.Stunden.Skip(1).Take(8).ToList(); double x0 = l + 172, x1 = RECHTS - 4, je = st.Count > 0 ? (x1 - x0) / st.Count : 0; if (st.Count > 1)
                {
                    var e = Isl.G(b.K); var d = Flaechenform(x0 - 8, y0 - 4, x1 + 6, unten - 6, 12).Geo(); Rand_(Fl(e, d, "kapsel"), "ra2", 1).FuellDeck = .86; Stueck_(b, .1, Sanft(e, 6)); double tief = st.Min(q => q.Grad), hoch = Max(tief + 1, st.Max(q => q.Grad)), ya = y0 + 82, yb = y0 + 60; Point O(int i) => new Point(x0 + je * (i + .5), Misch(ya, yb, (st[i].Grad - tief) / (hoch - tief)));
                    Hof(Li(e, new Weg().Zug(Enumerable.Range(0, st.Count).Select(O)).Geo(), "g", 1.8), 3); for (int i = 0; i < st.Count; i++) { var p = O(i); Wort(e, p.X - je / 2, y0 + 1, i == 0 ? "Jetzt" : je < 44 ? st[i].H + ":00" : st[i].H + " Uhr", 11, i == 0 ? "w" : "t2", FETT + "text-align:center;", je); var z = Isl.G(e); z.Lage(p.X - 9.5, y0 + 18, 0, .8); z.Fuell = Pi("w"); z.Innen(WetterText(st[i].Code, st[i].Tag, "kapsel")); Kr(e, p.X, p.Y, 2.4, "w"); Wort(e, p.X - je / 2, ya + 6, st[i].Grad + "°", 12.5, "w", FETT + "text-align:center;", je); }
                }
                Tagesleiste(b);
            }

            // ---------- Musik und Timer ----------
            protected List<Feld> Musikknoepfe(Seite s, PlayerTeil p)
            {
                var l = new List<Feld>(); var m = p.M; if (p.Mischen != null) l.Add(new Feld { Z = "M4,7 H8 L16,17 H20 M4,17 H8 L16,7 H20 M17.6,4.6 L20,7 L17.6,9.4 M17.6,14.6 L20,17 L17.6,19.4", T = "Mischen", An = p.MischtAn, Tipp = p.Mischen });
                l.Add(new Feld { Z = ZURUECK, T = "Zurück", Tipp = m.Zurueck }); l.Add(new Feld { Z = m.Spielt ? PAUSE : LOS, T = m.Spielt ? "Pause" : "Los", Haupt = true, Tipp = m.Pause }); l.Add(new Feld { Z = WEITER, T = "Weiter", Tipp = m.Weiter });
                if (p.Wiederholen != null) l.Add(new Feld { Z = "M5,11 V9 Q5,6.5 7.5,6.5 H18 M15.6,4 L18.2,6.5 L15.6,9 M19,13 V15 Q19,17.5 16.5,17.5 H6 M8.4,15 L5.8,17.5 L8.4,20", T = "Nochmal", An = p.WiederholtAn, Tipp = p.Wiederholen });
                foreach (var k in s.Bloecke.OfType<Knoepfe>()) foreach (var f in k.Felder) if (l.Count < 8) l.Add(new Feld { Z = f.Z, T = f.T == "Großer Player" ? "Groß" : f.T, Tipp = f.Tipp, Geh = f.Geh, Bild = f.Bild }); return l;
            }
            protected List<Feld> Timerknoepfe(Seite s)
            {
                var l = new List<Feld>(); foreach (var r in s.Bloecke.OfType<Raster>()) l.AddRange(r.Felder); foreach (var k in s.Bloecke.OfType<Knoepfe>()) l.AddRange(k.Felder.Select(f => new Feld { Z = f.Z == "pause" ? PAUSE : f.T == "Weiter" ? LOS : f.Z, T = f.T, Haupt = f.Haupt, An = f.An, Tipp = f.Tipp })); return l.Take(6).ToList();
            }
            protected static string Endzeit(Seite s) => s.Bloecke.OfType<Liste>().SelectMany(l => l.Zeilen).FirstOrDefault()?.T ?? s.Haupt?.Unter ?? "";
            private protected abstract void Player_(Bx b, Seite s);
            private protected abstract void Timer_(Bx b, Seite s);
            /// <summary>Unsichtbarer Streifen zum Ziehen im Lied. Gibt die Stelle zurück, die gerade gilt.</summary>
            private protected Feder Suchlauf(Bx b, MusikDaten m, double x, double y, double breit)
            {
                var ort = Dauer(b, "lied" + m.Titel, Klemm(m.Pos), .5, 1); ort.Ziel(Klemm(m.Pos)); if (m.Springe == null) return ort;
                var zug = Isl.El(I($"left:{F2(x)}px;top:{F2(y - 11)}px;width:{F2(breit)}px;height:22px"), b.K); zug.Zeiger = true; double ziel = m.Pos; zug.Runter = zug.Zieht = p => { ziel = Klemm(p.X / breit); ort.Setze(ziel); }; zug.Hoch = p => m.Springe(ziel); return ort;
            }

            // ================= Bauteile der übrigen Seiten =================
            internal override double SeitenLinks => 18;
            internal override double RECHTS => BB - SeitenLinks;
            internal override double Kante(double y0, double y1) => RECHTS;
            internal override double KanteWeich(double y0, double y1) => RECHTS;
            internal override Weg Platte(double y0, double y1, double r, double li = 18) => Flaechenform(Max(li, SeitenLinks), y0, RECHTS, y1, r);
            internal override Weg Hugplatte(double y0, double y1, double r, double li = 18) => Platte(y0, y1, r, li);
            internal override Rect Frei(double y0, double y1, double luft, double li = 18) { li = Max(li, SeitenLinks); return new Rect(li + luft, y0 + luft, Max(1, RECHTS - li - 2 * luft), Max(1, y1 - y0 - 2 * luft)); }
            internal override bool Schmiegt(double y1) => false;
            internal override double Sprung => 0;
            internal override Geometry Knopfform(double w, double h) => Flaechenform(0, 0, w, h, h / 2).Geo();
            internal override (string Voll, string Text, string Leer) Knopffarben => ("url(#s-haupt)", "w", "url(#s-knopf)");
            internal override (double X, double B) GewohntOrt => (SeitenLinks + 2, RECHTS - SeitenLinks - 4);
            double kopfLinks; protected abstract double KopfRechts { get; }
            internal override double KopfEnde => kopfLinks - 8;
            internal override double AllesX => kopfLinks - 54;
            internal override void Kopfzahl(Bx x, Seite s)
            {
                kopfLinks = KopfRechts; var q = s.Haupt; if (q == null || string.IsNullOrEmpty(q.Text) || Gewohnt(s)) return; var e = WortR(x.K, KopfRechts, 13, q.Text, 19, "g", FETT, 130, 1.2); Hof(e, 3); Stueck_(x, .08, Sanft(e, 5)); kopfLinks -= Min(130, e.Textbreite) + 6;
                if (!string.IsNullOrEmpty(q.Unter)) { var u = WortR(x.K, kopfLinks, 18.5, q.Unter, 12, "t2", "", 110, 1.2); Stueck_(x, .1, Sanft(u, 5)); kopfLinks -= Min(110, u.Textbreite) + 6; }
            }
            internal override void KnoepfeBau(Ct c, Knoepfe b, double y0, double h, string name)
            {
                int n = b.Felder.Count; if (h <= 60 || n == 0) { base.KnoepfeBau(c, b, y0, h, name); return; } double bw = Min(118, (RECHTS - c.Links) / n), x0 = (c.Links + RECHTS) / 2 - bw * (n - 1) / 2.0; for (int i = 0; i < n; i++) Eiland(c, c.X.K, b.Felder[i], x0 + i * bw, y0 + h / 2 - 8, name + i, bw - 6, i, -1, false);
            }
            /// <summary>Zeichen einer Kachel; ganze Wege („M…“) gehen auch.</summary>
            protected Kn Kachelzeichen(Kn k, Feld f, double x, double y, double s, string farbe, bool kachel)
            {
                string t = f.T ?? ""; int zif = 0; while (zif < t.Length && char.IsDigit(t[zif])) zif++; var g = Isl.G(k);
                if (f.Bild != null) Rundbild(g, f.Bild, x, y, s * .72);
                else if (kachel && f.Z == "mehr") foreach (int d in new[] { -1, 0, 1 }) Kr(g, x + d * 5.4, y, 1.7, farbe);
                else if (f.Z != null && f.Z.StartsWith("M") && f.Z.Contains(",")) { var q = Li(g, Weg.Aus(f.Z), farbe, 1.9 * 19 / s); if (f.Z.Contains("Z")) q.Fuell = Pi(farbe); q.Attr("stroke-linejoin", "round"); q.Lage(x - s / 2, y - s / 2, 0, s / 24); }
                else if (kachel && KACHEL.TryGetValue(f.Z ?? "", out var linien)) { var q = Li(g, Weg.Aus(linien), farbe, 1.9 * 19 / s); q.Attr("stroke-linejoin", "round"); q.Lage(x - s / 2, y - s / 2, 0, s / 24); }
                else if (f.Z == "uhr" && zif > 0 && zif < 4 && t.Substring(zif).StartsWith(" Min")) Tx(g, x, y + 5.4, t.Substring(0, zif), zif > 2 ? 13 : 16, farbe, Zahlschrift);
                else Zeichne(g, f.Z ?? "kreis", x, y, s, farbe, 1.7);
                return Hof(g, 2.2);
            }
            /// <summary>Gemeinsames einer Kachel: Klick, Maus und Auftritt. male bekommt, wie stark die Maus drauf ist.</summary>
            private protected Ei Kachel(Ct c, Kn wo, Feld f, double x, double y, string key, double breit, double warte, double my, string farbe, Action<Kn> bau, Action<double> male, List<Action<double>> immer)
            {
                var b = c.X; var k = Isl.El("width:56px;height:62px", wo); k.Klick = f.Tipp; k.Rechts = f.Rechts; if (f.Tipp == null) k.Geh = f.Geh; bool hub = k.Klick != null || k.Geh != null || k.Rechts != null; Feder fe_ = hub ? Dauer(b, key, 0, .26, .8) : null; if (hub) { k.Rein = () => fe_.Ziel(1); k.Raus = () => fe_.Ziel(0); }
                bau(k); var ei = new Ei { K = k, X = x, Y = y }; ei.Name = Wort(k, 28 - breit / 2, 47, f.T, 11.5, farbe, FETT + "line-height:14px;text-align:center;", breit); double auf = 0, war = -1, warA = -1; ei.Lege_ = () => { k.Links = F2(ei.X - 28); k.Oben = F2(ei.Y - my); }; ei.Lege(x, y);
                Stueck_(b, warte >= 0 ? warte : .1 + Min(.3, c.N++ * .03), p => auf = p, .26, q => Aus(Klemm(q / .3))); (immer ?? b.Immer).Add(_ => { double v = F2(fe_?.V ?? 0); if (v == war && auf == warA) return; war = v; warA = auf; k.Deck = auf; k.Lage(0, F2((1 - auf) * 12)); male(v); }); return ei;
            }

            // ================= Licht am Rand =================
            public override Lauf Licht(LichtWunsch w)
            {
                if (Ende) return Isl.Lauf(.01, _ => { });   // das Schrein-Ende hat sein eigenes Licht
                double ganz = w.Alt ? 2.2 : 1.7, stark = Klemm(Sqrt(w.Menge), .7, 1.5); double t = 0; var k = Malen(mitteVorne, null); k.Zeichner = s => { var p = Halb(Isl.W.V, Isl.H.V, .8); s.Mit(w.Alt ? 1 - Weich(R.Stueck(t, 1, 2.1)) : 1, () => Umlauf(s, p, t, w.A, 1.1, w.Alt ? .75 : .42, stark)); if (w.B != w.A) s.Mit(.8, () => Umlauf(s, p, t - .16, w.B, 1.1, .34, stark * .7)); };
                return Isl.Lauf(ganz / w.Tempo, p => { t = p * ganz; k.Wenn(p * 1000, Isl.W.V, Isl.H.V); }, null, 0, k.Fort);
            }

            // ================= Kreise =================
            public override void BaueKreis() { Verlaeufe(); Material(); }
            /// <summary>Form eines Kreises um 0/0, d Pixel größer als er selbst.</summary>
            protected abstract Geometry Kreisform(double d);
            public override void Kreis(Kreis k)
            {
                base.Kreis(k); k.Blitz = () => { if (Isl.Ruhig) return; double t = 0; var e = Malen(k.El.Eltern, null); e.Zeichner = s => s.Um(k.El.Links + 18, k.El.Oben + 18, () => { double q = Aus(t), a = Sin(PI * Klemm(t * 1.15)); s.Leucht(Kreisform(5 * q), Far("g4"), 1.8, a, 7); s.Mit(a, () => s.Fl(Kreisform(-1), Far("g"), .35)); }); Isl.Lauf(1, p => { t = p; e.Wenn(p * 1000); }, null, 0, e.Fort); };
            }
        }
    }
}
