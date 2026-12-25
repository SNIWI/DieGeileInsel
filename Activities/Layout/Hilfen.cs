using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Übersetzt das, was die gewohnte Ansicht benutzt (Segoe-Zeichen, Kategorien, Farben), in das der Zelda-Layouts.</summary>
    static class LayoutTexte
    {
        /// <summary>Kategorie eines Hinweises → Zeichen; null = keine eigene.</summary>
        public static string Kategorie(string c) => c switch
        {
            "message" => "chat", "call" => "anruf", "claude" or "claudewait" => "claude", "timer" => "uhr", "reminder" => "kalender",
            "download" => "laden", "device" => "funk", "copy" => "kopieren", "github" => "zweig", _ => null
        };

        /// <summary>Segoe-Zeichen → Zeichen des Layouts; null = kein passendes.</summary>
        public static string Zeichen(string glyph) => string.IsNullOrEmpty(glyph) ? null : glyph[0] switch
        {
            '\uE701' or '\uE702' or '\uE724' => "funk", '\uE706' or '\uE9CA' => "sonne", '\uE708' => "mond", '\uE70B' => "stift",
            '\uE711' or '\uE71A' or '\uE74D' or '\uE7E8' => "weg", '\uE713' or '\uE90F' => "zahnrad", '\uE714' or '\uE722' or '\uEB9F' => "bild",
            '\uE716' => "gruppe", '\uE717' or '\uE778' or '\uE8EA' => "anruf", '\uE71D' or '\uE7C4' or '\uE8A9' => "apps", '\uE720' => "mikro",
            '\uE72D' or '\uE898' or '\uE97A' or '\uE8AB' => "teilen", '\uE72E' or '\uE785' => "schloss", '\uE734' or '\uE735' or '\uE80F' or '\uE7FC' => "stern",
            '\uE73A' or '\uE73E' => "haken", '\uE74F' or '\uE767' or '\uE7F5' => "ton", '\uE756' => "terminal", '\uE765' => "tasten", '\uE769' => "pause",
            '\uE77F' or '\uE8C8' => "kopieren", '\uE787' or '\uEC92' => "kalender", '\uE790' => "farbe", '\uE7B8' or '\uE8B7' or '\uE838' => "ordner",
            '\uE7F4' or '\uE7F8' or '\uE88E' or '\uE9D2' or '\uE9D9' or '\uEDA2' => "chip", '\uE7F6' => "kopf", '\uE804' => "karte", '\uE821' => "buero",
            '\uE823' or '\uE916' => "uhr", '\uE83F' or '\uE850' or '\uE945' => "akku", '\uE895' or '\uE896' => "laden", '\uE8A4' => "text", '\uE8A5' => "datei",
            '\uE8A7' => "link", '\uE8BD' => "chat", '\uE8D6' or '\uE93C' or '\uE768' => "musik", '\uE909' => "welt", '\uE943' => "zweig", '\uE962' => "maus",
            '\uEA86' or '\uE710' => "plus", '\uEB51' => "herz", '\uE946' or '\uE783' or '\uE7BA' or '\uEA8F' or '\uE897' => "glocke", _ => null
        };

        /// <summary>Aufschrift für einen Knopf, der bisher nur ein Segoe-Zeichen hat.</summary>
        public static string Aufschrift(string glyph) => string.IsNullOrEmpty(glyph) ? "OK" : glyph[0] switch
        {
            '\uE717' => "Annehmen", '\uE778' => "Auflegen", '\uE714' => "Beitreten", '\uE97A' => "Antworten", '\uE8B7' or '\uE838' => "Ordner", '\uE722' => "Text lesen",
            '\uE7B8' => "Ablage", '\uE787' => "Kalender", '\uE768' => "Start", '\uE769' => "Pause", '\uE73E' => "OK", '\uE711' => "Schließen", '\uE71A' => "Stopp",
            '\uE896' => "Laden", '\uE8A7' => "Öffnen", '\uE720' => "Stumm", '\uE8C8' => "Kopieren", '\uE74D' => "Löschen",
            >= '\uE000' and <= '\uF8FF' => "Öffnen", _ => glyph.Length <= 12 && !char.IsSurrogate(glyph[0]) ? glyph : "Los"
        };

        /// <summary>Farbe zum Weitergeben. Rot und Grün bedeuten im Layout „Fehler“ und „gut“: Wo sie nur Schmuck sind, bleibt sie weg, ebenso Weiß und Grau.</summary>
        public static Color? Schmuck(Color c) => c == Ui.Red || c == Ui.Green || c == Ui.WhiteC || c == Ui.Gray ? null : c;

        /// <summary>Langen Text in Zeilen von höchstens n Zeichen teilen, möglichst zwischen Wörtern.</summary>
        public static List<string> Umbruch(string text, int n)
        {
            var aus = new List<string>();
            foreach (var absatz in (text ?? "").Replace("\r", "").Split('\n'))
            {
                string z = "";
                foreach (var w in absatz.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    var wort = w;
                    while (wort.Length > n) { if (z != "") { aus.Add(z); z = ""; } aus.Add(wort.Substring(0, n)); wort = wort.Substring(n); }
                    if (z == "") z = wort; else if (z.Length + 1 + wort.Length <= n) z += " " + wort; else { aus.Add(z); z = wort; }
                }
                if (z != "") aus.Add(z);
            }
            return aus;
        }

        /// <summary>Text auf höchstens n Zeichen kürzen.</summary>
        public static string Kurz(string s, int n) { s = Ui.OneLine(s) ?? ""; return s.Length <= n ? s : s.Substring(0, Math.Max(1, n - 1)).TrimEnd() + "…"; }

        /// <summary>„in 28 Min.“, „in 3 Std.“, „morgen“, „Mo“.</summary>
        public static string Bis(DateTime t, DateTime jetzt)
        {
            double min = (t - jetzt).TotalMinutes;
            if (min < 60) return "in " + Math.Max(1, (int)Math.Ceiling(min)) + " Min.";
            if (t.Date == jetzt.Date) return "in " + (int)Math.Round(min / 60) + " Std.";
            return Tag(t, jetzt);
        }
        /// <summary>Ein kommender Tag: „morgen“, „Mo“, „12. Jan“.</summary>
        public static string Tag(DateTime t, DateTime jetzt) =>
            t.Date == jetzt.Date.AddDays(1) ? "morgen" : (t.Date - jetzt.Date).TotalDays < 7 ? t.ToString("ddd", Ui.De) : t.ToString("d. MMM", Ui.De).TrimEnd('.');
    }
}
