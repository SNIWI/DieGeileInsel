using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: Gespräch mit Gemini, Aufgaben mit kopiertem Text, Ergebnis
    public sealed partial class AiActivity
    {
        DateTime lKopiert, lSchluesselAm; bool lSchluessel;
        /// <summary>Ist ein Schlüssel da? Er liegt verschlüsselt, deshalb nur alle zwei Sekunden nachsehen.</summary>
        bool Bereit { get { if ((DateTime.Now - lSchluesselAm).TotalSeconds > 2) { lSchluesselAm = DateTime.Now; lSchluessel = host.Gemini.HasKey; } return lSchluessel; } }

        public override Seite Layout()
        {
            if (mode == Mode.Drop) return null;   // Text wird darübergezogen: Die Ablagefelder gibt es nur in der gewohnten Ansicht
            string name = host.Gemini.Name; bool da = Bereit, eben = (DateTime.Now - lKopiert).TotalSeconds < 1.5;
            var s = new Seite("ai", name, "funke");
            s.Haupt = mode == Mode.Busy ? new Haupt { Text = "…", Unter = "denkt nach", Z = "funke" } : mode == Mode.Result && !resultIsText ? new Haupt { Text = "Fertig", Unter = "Antwort", Z = "funke" }
                : mode == Mode.Result ? new Haupt { Text = "Fertig", Unter = "Text", Z = "text" } : !da ? new Haupt { Text = "–", Unter = "Schlüssel", Z = "schloss" } : new Haupt { Text = "Frag", Unter = "mich", Z = "funke" };

            var c = new Chat { Leer = da ? "Frag einfach los oder zieh markierten Text hierher" : name + "-Schlüssel fehlt noch" };
            var verlauf = host.Gemini.History;
            foreach (var (rolle, text) in verlauf.Skip(Math.Max(0, verlauf.Count - 6))) c.Zeilen.Add(new Spruch { Ich = rolle == "user", T = Frage(text, rolle) });
            if (mode == Mode.Busy)
            {
                c.Denkt = true;
                c.Zeilen.Add(new Spruch { Ich = true, T = busyLabel });
                if (!string.IsNullOrWhiteSpace(sourceText)) c.Zeilen.Add(new Spruch { Ich = true, T = LayoutTexte.Kurz(sourceText, 90) });
            }
            else if (mode == Mode.Result && !(verlauf.Count > 0 && verlauf[verlauf.Count - 1].Text == resultText))
            {
                c.Zeilen.Clear();   // Zusammenfassung, erkannter Text, Rechnung: allein zeigen
                c.Zeilen.Add(new Spruch { Ich = true, T = resultTitle });
                c.Zeilen.Add(new Spruch { T = resultText });
            }

            var eingabe = new Eingabe { Key = "ai", Text = mode == Mode.Result && resultIsText ? "Frage zu diesem Text …" : "Frage stellen …", Z = "teilen", Tippt = t => draft = t, Sende = t => { draft = t; Send(); host.LayoutNeu(); } };
            Feld F(string z, string t, Action a, bool haupt = false) => new Feld { Z = z, T = t, Haupt = haupt, Tipp = () => { a(); host.LayoutNeu(); } };
            if (mode == Mode.Busy) return s.Dazu(c, new Knoepfe(F("weg", "Abbrechen", Cancel, true)), eingabe);
            if (mode == Mode.Result)
            {
                bool weiter = resultIsText && !string.IsNullOrWhiteSpace(resultText);
                Feld kopie = F(eben ? "haken" : "kopieren", eben ? "Kopiert" : "Kopieren", () => { try { Clipboard.SetText(resultText ?? ""); lKopiert = DateTime.Now; } catch { } }, true), zu = F("weg", "Schließen", Schliessen);
                return s.Dazu(c,
                    weiter ? new Raster(6, F("text", "Kürzen", () => RunTask("sum", resultText)), F("welt", "Übersetzen", () => RunTask("tr", resultText)), F("stift", "Korrigieren", () => RunTask("fix", resultText)), F("glocke", "Erklären", () => RunTask("explain", resultText)), kopie, zu) : new Knoepfe(kopie, zu), eingabe);
            }
            if (c.Zeilen.Count > 0) return s.Dazu(c, new Knoepfe(F("plus", "Neuer Chat", () => host.Gemini.History.Clear(), true), F("bild", "Bildschirm lesen", host.StartOcr)), eingabe);
            var was = new Raster(da ? 3 : 4, F("bild", "Bildschirm lesen", host.StartOcr), F("text", "Kopiertes kürzen", () => FromClipboard("sum")), F("welt", "Kopiertes übersetzen", () => FromClipboard("tr")));
            if (!da) was.Felder.Add(new Feld { Z = "schloss", T = "Einrichten", Haupt = true, An = true, Tipp = () => host.OpenSetup("ai") });
            // Rechnen und Bildschirm lesen gehen auch ohne Schlüssel
            return da ? s.Dazu(c, was, eingabe) : s.Dazu(new Liste { Leer = c.Leer }, was, eingabe);
        }

        /// <summary>Hinter einer Frage zu einem Text steht für Gemini der ganze Text: Gezeigt wird nur die Frage.</summary>
        static string Frage(string t, string rolle) { int i = rolle == "user" ? t.IndexOf("\n\nBezogen auf diesen Text:", StringComparison.Ordinal) : -1; return i > 0 ? t.Substring(0, i) : t; }

        public override HinweisDaten Kurz() => new HinweisDaten { Z = "funke", Wer = host.Gemini.Name, Text = mode == Mode.Busy ? "denkt nach" : "" };
    }
}
