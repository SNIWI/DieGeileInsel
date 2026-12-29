using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    /// <summary>Alles, was die Layouts anzeigen. Die Island füllt es, die Zeichnung liest es nur.</summary>
    public sealed class Daten
    {
        public DateTime Jetzt = new DateTime(2026, 12, 24, 14, 32, 0);
        public string Zeit = "14:32", Datum = "Donnerstag, 24. Dezember", Ort = "Musterstadt";
        /// <summary>„Frohe Weihnachten“ an Festtagen, sonst null.</summary>
        public string Gruss;
        /// <summary>Stunde als Zahl, 14,53 = 14:32.</summary>
        public double Stunde => Jetzt.TimeOfDay.TotalHours;
        public bool HatAkku = true, Laedt; public int Akku = 64;
        /// <summary>Claude arbeitet gerade; wie viele Aufgaben heute schon fertig wurden (Lichter der Schreine).</summary>
        public bool Arbeitet; public int Geschafft;
        public WetterDaten Wetter = new WetterDaten { Grad = 7, Gefuehlt = 5, Wind = 14, Feuchte = 71, Code = 2, Tag = true, Text = "Teilweise bewölkt", Max = 9, Min = 2 };
        /// <summary>Stunden: die erste ist gerade vorbei, die zweite ist jetzt. Leer = kein Wetter.</summary>
        public List<StundeDaten> Stunden = new List<StundeDaten>();
        public List<TagDaten> Tage = new List<TagDaten>();
        /// <summary>Termine von heute, die noch kommen (höchstens drei).</summary>
        public List<TerminDaten> Termine = new List<TerminDaten>();
        /// <summary>Alle Termine von heute mit Uhrzeit, auch die vergangenen: für die Tageslinie.</summary>
        public List<Gipfel> Heute = new List<Gipfel>();
        /// <summary>Was in den Zeilen steht, die ohne Termin frei wären (höchstens drei zusammen mit den Terminen).</summary>
        public List<Zeile> Statt = new List<Zeile>();
        /// <summary>Läuft ein Fokus-Modus, und wie viele Hinweise hält er gerade zurück?</summary>
        public bool Fokus; public int Wartend;
        /// <summary>null = es läuft nichts.</summary>
        public MusikDaten Musik;
        /// <summary>Der Hinweis im Zustand „hinweis“.</summary>
        public HinweisDaten Nachricht = new HinweisDaten { Wer = "Mia", Text = "Bin in 10 Minuten da", App = "Nachricht", Z = "chat" };
        /// <summary>Die Frage im Zustand „warten“.</summary>
        public HinweisDaten Warten = new HinweisDaten { Wer = "Claude braucht dich", Text = "Darf ich die Tests starten?", Z = "claude" };
        /// <summary>Was gerade läuft (Zustand „laden“): Akku, Download, Timer, Claude … Wert 0..1 oder null.</summary>
        public HinweisDaten Laden = new HinweisDaten { Wer = "Lädt", Text = "64 %", Z = "akku", Wert = .64, Akku = true };
        /// <summary>Kacheln der Übersicht (höchstens acht, die letzte ist „Mehr“).</summary>
        public List<Feld> Kacheln = new List<Feld>();
        /// <summary>Für die Karte: Timer und System, 0..1 mit Text.</summary>
        public KartenWert Timer, System;
        /// <summary>„noch 4 Std.“, leer = unbekannt.</summary>
        public string AkkuRest = "";
        /// <summary>Was am Rand der runden Karte steht, schon ausgewählt und nach Uhrzeit (Services/Kartenrand.cs).</summary>
        public List<RimPin> Pins = new List<RimPin>();
        /// <summary>Die acht Felder vom Schnellrad der Karte.</summary>
        public List<Feld> Rad = new List<Feld>();
        /// <summary>Was beim Drüberfahren dazukommt (Zustände „maus“, „musikm“ und „mehr“), sonst null.</summary>
        public MehrDaten Mehr;

        /// <summary>Beispieldaten wie in der Vorschau.</summary>
        public static Daten Beispiel()
        {
            var d = new Daten { Musik = new MusikDaten { Titel = "Nachtflug", Wer = "Die Lampions", Pos = .38, Zeit = "1:24", Laenge = "3:41", Spielt = true }, Timer = new KartenWert { Wert = .62, Text = "4:12" }, System = new KartenWert { Wert = .23, Text = "23 %" } };
            foreach (var (h, c, g) in new[] { (13, 0, 8), (14, 2, 7), (15, 2, 7), (16, 3, 6), (17, 80, 5), (18, 61, 4), (19, 61, 4), (20, 95, 3), (21, 3, 2), (22, 71, 0), (23, 71, -1), (0, 0, -2), (1, 0, -2) }) d.Stunden.Add(new StundeDaten { H = h, Code = c, Grad = g, Tag = h >= 8 && h < 17 });
            foreach (var (t, c, a, i) in new[] { ("Heute", 2, 9, 2), ("Fr", 0, 8, 1), ("Sa", 3, 7, 0), ("So", 61, 6, -1), ("Mo", 95, 5, -2), ("Di", 71, 4, -3) }) d.Tage.Add(new TagDaten { Tag = t, Code = c, Max = a, Min = i });
            d.Termine.AddRange(new[] { new TerminDaten { H = 15, M = 0, Text = "Team-Runde" }, new TerminDaten { H = 17, M = 30, Text = "Zahnarzt" }, new TerminDaten { H = 20, M = 0, Text = "Kino mit Mia" } });
            d.Heute.AddRange(new[] { new Gipfel(9 * 60, 60), new Gipfel(11 * 60 + 30, 45), new Gipfel(15 * 60, 90), new Gipfel(17 * 60 + 30, 45), new Gipfel(20 * 60, 120) });
            foreach (var (t, z, s) in new[] { ("Notiz", "stift", "note"), ("Timer", "uhr", "timer"), ("Kopieren", "kopieren", "clipboard"), ("GitHub", "zweig", "github"), ("Büro", "buero", "office"), ("Ton", "ton", "sound"), ("Kalender", "kalender", "calendar"), ("Mehr", "mehr", "apps") }) d.Kacheln.Add(new Feld { T = t, Z = z, Geh = "s:" + s });
            return d;
        }
    }
    public sealed class WetterDaten { public int Grad, Gefuehlt, Wind, Feuchte, Code, Max, Min; public bool Tag = true; public string Text = ""; }
    public sealed class StundeDaten { public int H, Code, Grad; public bool Tag; }
    public sealed class TagDaten { public string Tag; public int Code, Max, Min; }
    public sealed class TerminDaten { public int H, M; public string Text; public string Zeit => H.ToString("00") + ":" + M.ToString("00"); }
    public sealed class MusikDaten { public string Titel = "", Wer = "", Album = "", Zeit = "", Laenge = "", Rest = ""; public double Pos; public bool Spielt; public ImageSource Bild; public Action Zurueck, Weiter, Pause; public Action<double> Springe; }
    public sealed class HinweisDaten { public string Wer = "", Text = "", App = "", Z = "glocke", Zahl; public ImageSource Bild; public Color? Farbe; public double? Wert; public bool Akku, Fehler, Gut; /// <summary>Claude ist mit einer Aufgabe fertig: Bei den Schreinen spielt dann die ganze Insel das Ende.</summary>
        public bool Fertig; public Action Ja, Nein; public string JaText = "Ja", NeinText = "Nein"; }
    public sealed class KartenWert { public double? Wert; public string Text = "", Unter = "", Z; }
    /// <summary>Ein kleiner Kreis: Art = timer, claude, download, musik, … ; Z = Zeichen aus Zeichen.Linien.</summary>
    public sealed class KreisDaten { public string Art = "", Z = "kreis", Text = "", Name = ""; public double? Wert; public ImageSource Bild; public Color? Farbe;
        /// <summary>Kurze Zahl, die statt des Zeichens in der Mitte steht (Tage beim Countdown).</summary>
        public string Zahl;
        /// <summary>Selbst gewählte Farbe für das Zeichen (Einstellungen › Aussehen der Kreise). Warnungen behalten ihre.</summary>
        public Color? Symbol;
        /// <summary>Hinweis, der gerade in diesem Kreis steht.</summary>
        public HinweisDaten Hinweis; public bool Warnt;
        /// <summary>So breit darf der Text höchstens werden. Wartende Hinweise unter der Island haben mehr Platz als Kreise daneben.</summary>
        public double Platz = 190; }

    // ==================== Seiten ====================
    /// <summary>Eine Seite der Island als Daten. Jedes Spiel zeichnet dieselben Bausteine auf seine Weise.</summary>
    public sealed class Seite
    {
        public string Key, Titel, Z;
        /// <summary>Die wichtigste Zahl: steht in der runden Karte oder auf dem Himmelsbogen.</summary>
        public Haupt Haupt = new Haupt();
        public readonly List<Baustein> Bloecke = new List<Baustein>();
        /// <summary>Zusätzliche Höhe in Pixeln. Nur für das Büro: Alle anderen Seiten sind so groß wie in der gewohnten Island.</summary>
        public double Mehr;
        /// <summary>Öffnet die Ansicht mit allen Funktionen; null = es gibt nichts weiter.</summary>
        public Action Alles;
        public Seite(string key, string titel, string z) { Key = key; Titel = titel; Z = z; }
        public Seite Dazu(params Baustein[] b) { Bloecke.AddRange(b.Where(q => q != null)); return this; }
        /// <summary>Alles Sichtbare als Text: gleicher Text = es gibt nichts neu zu zeichnen.</summary>
        public string Stand
        {
            get
            {
                var s = new System.Text.StringBuilder(); void A(params object[] w) { foreach (var x in w) s.Append(x is double z ? z.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) : x is ImageSource i ? "bild" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(i) : x?.ToString()).Append('·'); s.Append('\n'); }
                A(Key, Titel, Z, Haupt.Wert, Haupt.Text, Haupt.Unter, Haupt.Z, Mehr, Alles != null);
                foreach (var b in Bloecke) switch (b)
                {
                    case Liste l: A("liste", l.Zeilen.Count, l.Zeilen.Count == 0 ? l.Leer : ""); foreach (var z in l.Zeilen) A(" ", z.Z, z.T, z.U, z.R, z.W, z.An, z.Fertig, z.Schalter, z.Farbe, z.Fehler, z.Bild); break;
                    case Regler r: A("regler"); foreach (var z in r.Zeilen) A(" ", z.Z, z.T, z.Text, z.W); break;
                    case Raster r: A("raster", r.Spalten, r.Felder.Count == 0 ? r.Leer : ""); foreach (var f in r.Felder) A(" ", f.Z, f.T, f.An, f.Haupt, f.Geh, f.Bild); break;
                    case Knoepfe k: A("knoepfe"); foreach (var f in k.Felder) A(" ", f.Z, f.T, f.An, f.Haupt, f.Geh, f.Bild); break;
                    case Kurve k: A("kurve", k.Text, k.Von, k.Bis, k.Einheit, string.Join(" ", k.Werte.Select(v => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)))); break;
                    case Ringe r: A("ringe"); foreach (var t in r.Teile) A(" ", t.T, t.Text, t.W, t.Warnt); break;
                    case Textfeld t: A("text", t.Form, t.Eigen != null ? "eigen" : string.Join("|", t.Zeilen), t.Pos); break;
                    case Chat c: A("chat", c.Denkt, c.Zeilen.Count == 0 ? c.Leer : ""); foreach (var z in c.Zeilen) A(" ", z.Ich, z.T); break;
                    case Eingabe e: A("eingabe", e.Key, e.Text, e.Z); break;
                    case Monat m: A("monat", m.Name, m.Tag, m.Erster, m.Tage, m.Wahl, string.Join(",", m.Punkte)); break;
                    case Uhren u: A("uhren"); foreach (var o in u.Orte) A(" ", o.T, o.Zeit, o.Tag); break;
                    case PlayerTeil p: A("player", p.M?.Titel, p.M?.Wer, p.M?.Album, p.M?.Zeit, p.M?.Laenge, p.M?.Spielt, p.M?.Bild, p.Zeile, p.Danach, p.MischtAn, p.WiederholtAn); break;
                    case Eigen e: A("eigen", e.Key, e.Element?.GetType().Name); break;
                }
                return s.ToString();
            }
        }
        /// <summary>Gleicher Bauplan = nur Werte haben sich geändert.</summary>
        public string Bauplan => Key + "|" + string.Join("|", Bloecke.Select(b => b.Plan));
    }
    public sealed class Haupt { public double? Wert; public string Text = "", Unter = "", Z = "kreis"; }
    public abstract class Baustein { public abstract string Plan { get; } }

    public sealed class Zeile
    {
        /// <summary>Zeichen (Zeichen.Linien), "mensch" = Anfangsbuchstabe, "farbe" = Farbfeld aus Farbe.</summary>
        public string Z = "kreis", T = "", U = "", R = "";
        /// <summary>Balken 0..1.</summary>
        public double? W;
        /// <summary>Hervorgehoben; erledigt (To Do: durchgestrichen mit Haken).</summary>
        public bool An, Fertig;
        /// <summary>true/false = Schalter rechts; Umlegen wird gerufen.</summary>
        public bool? Schalter; public Action Umlegen;
        public ImageSource Bild; public Color? Farbe; public bool Fehler;
        public Action Tipp, Rechts, Loeschen;
    }
    /// <summary>Liste; passt nicht alles hinein, rollt sie mit dem Mausrad.</summary>
    public sealed class Liste : Baustein { public List<Zeile> Zeilen = new List<Zeile>(); public string Leer = "Hier ist noch nichts"; public Liste(params Zeile[] z) { Zeilen.AddRange(z.Where(q => q != null)); } public override string Plan => "liste" + Zeilen.Count + string.Concat(Zeilen.Select(z => (z.W.HasValue ? "w" : "") + (z.U == "" ? "" : "u") + (z.Schalter.HasValue ? "s" : ""))); }
    public sealed class Schieber { public string Z = "kreis", T = "", Text = ""; public double W; public Action<double> Setze; /// <summary>Klick auf das Zeichen (stumm).</summary>
        public Action Tipp; public Func<double, string> Schreibe; }
    public sealed class Regler : Baustein { public List<Schieber> Zeilen = new List<Schieber>(); public Regler(params Schieber[] z) { Zeilen.AddRange(z.Where(q => q != null)); } public override string Plan => "regler" + Zeilen.Count; }
    public sealed class Feld { public string Z = "kreis", T = "", Geh; public bool An, Haupt; public ImageSource Bild; public Action Tipp, Rechts; }
    public sealed class Raster : Baustein { public int Spalten = 3; public List<Feld> Felder = new List<Feld>(); public string Leer = "Hier ist noch nichts"; public Raster(int spalten, params Feld[] f) { Spalten = spalten; Felder.AddRange(f.Where(q => q != null)); } public override string Plan => "raster" + Spalten + "x" + Felder.Count; }
    public sealed class Knoepfe : Baustein { public List<Feld> Felder = new List<Feld>(); public Knoepfe(params Feld[] f) { Felder.AddRange(f.Where(q => q != null)); } public override string Plan => "knoepfe" + Felder.Count; }
    public sealed class Kurve : Baustein { public List<double> Werte = new List<double>(); public string Von = "", Bis = "", Text = "", Einheit = " %"; public override string Plan => "kurve"; }
    public sealed class RingTeil { public string T = "", Text = ""; public double W; public bool Warnt; public Action Tipp; }
    public sealed class Ringe : Baustein { public List<RingTeil> Teile = new List<RingTeil>(); public Ringe(params RingTeil[] t) { Teile.AddRange(t.Where(q => q != null)); } public override string Plan => "ringe" + Teile.Count; }
    /// <summary>form: notiz, terminal oder laufend (Teleprompter; Pos = gelesen 0..1). Eigen = echtes Eingabefeld darüber.</summary>
    public sealed class Textfeld : Baustein { public string Form = "notiz"; public List<string> Zeilen = new List<string>(); public double Pos; public FrameworkElement Eigen; public string EigenKey; public override string Plan => "text" + Form + (Eigen != null ? "e" : Zeilen.Count.ToString()); }
    public sealed class Spruch { public bool Ich; public string T = ""; }
    public sealed class Chat : Baustein { public List<Spruch> Zeilen = new List<Spruch>(); public bool Denkt; public string Leer = "Frag einfach los"; public override string Plan => "chat" + Zeilen.Count; }
    /// <summary>Eine Zeile zum Tippen. Die Zeichnung malt nur den Rahmen, das Feld selbst ist ein echtes Textfeld.</summary>
    public sealed class Eingabe : Baustein { public string Key = "eingabe", Text = "", Z = "teilen"; public Action<string> Sende; public Action<string> Tippt; public override string Plan => "eingabe"; }
    public sealed class Monat : Baustein { public string Name = ""; /// <summary>Heute (0 = nicht in diesem Monat), Wochentag des Ersten (0 = Montag), Anzahl Tage, gewählter Tag.</summary>
        public int Tag, Erster, Tage = 31, Wahl; public List<int> Punkte = new List<int>(); public Action<int> Waehle; public Action Zurueck, Weiter; public override string Plan => "monat"; }
    public sealed class Uhr { public string T = "", Zeit = ""; public bool Tag; public DateTime Wann; }
    public sealed class Uhren : Baustein { public List<Uhr> Orte = new List<Uhr>(); public override string Plan => "uhren" + Orte.Count; }
    public sealed class PlayerTeil : Baustein { public MusikDaten M; public List<double> Welle = new List<double>(); /// <summary>Aktuelle Liedzeile, null = kein Liedtext.</summary>
        public string Zeile, Danach; public Action Mischen, Wiederholen; public bool MischtAn, WiederholtAn; public override string Plan => "player" + (Zeile != null ? "l" : ""); }
    /// <summary>Etwas, das die Island selbst zeichnet (Büro, Spiegel, Widgets): das Spiel malt nur den Rahmen darum.</summary>
    public sealed class Eigen : Baustein { public string Key = "eigen"; public FrameworkElement Element; public bool Rahmen = true; public override string Plan => "eigen" + Key; }
}
