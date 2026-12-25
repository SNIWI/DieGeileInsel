using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>
    /// Kleines Ausfalten beim Drüberfahren (Einstellungen › Aussehen): wie weit, nach welcher Wartezeit und was in Ruhe dasteht.
    /// Ohne Oberfläche, geprüft in Tests/Pruefung. Gezeichnet wird in Effekte/Zelda/Mehr.cs und Fenster/Drueberfahren.cs.
    /// </summary>
    public static class Peek
    {
        public const string Off = "off", Some = "some", More = "more";
        public static readonly string[] Levels = { Off, Some, More };
        public static readonly string[] LevelNames = { "Aus", "Etwas mehr", "Mit Knöpfen" };

        public static readonly string[] Delays = { "now", "short", "long" };
        public static readonly string[] DelayNames = { "Sofort", "Kurz warten", "Länger warten" };

        public static readonly (string Key, string Name)[] Lines = { ("termin", "Nächster Termin"), ("wetter", "Wetter"), ("akku", "Akku"), ("datum", "Datum") };

        /// <summary>0 = aus, 1 = etwas mehr, 2 = mit Knöpfen. Unbekanntes zählt wie „Etwas mehr“.</summary>
        public static int LevelOf(string s) => s == Off ? 0 : s == More ? 2 : 1;
        /// <summary>Wartezeit in Sekunden, bis die Island aufgeht: Wer nur vorbeifährt, löst nichts aus.</summary>
        public static double Wait(string s) => s == "now" ? 0 : s == "long" ? .5 : .16;
        public static string LineOf(string s) => Lines.Any(l => l.Key == s) ? s : "termin";

        /// <summary>„noch 4 Std.“, „voll in 50 Min.“, leer = unbekannt.</summary>
        public static string Battery(bool ac, TimeSpan? left, TimeSpan? full)
        {
            string z = Span(ac ? full : left);
            return z == "" ? ac ? "lädt" : "" : (ac ? "voll in " : "noch ") + z;
        }
        static string Span(TimeSpan? t)
        {
            if (!(t is TimeSpan s) || s.TotalMinutes < 1) return "";
            if (s.TotalMinutes < 90) return Math.Max(1, (int)Math.Round(s.TotalMinutes)) + " Min.";
            return (int)Math.Round(s.TotalHours) + " Std.";
        }

        static string Fall(int code) => code >= 95 ? "Gewitter" : code >= 71 && code <= 77 || code == 85 || code == 86 ? "Schnee" : code >= 51 && code <= 67 || code >= 80 && code <= 82 ? "Regen" : "";
        /// <summary>Wann das Wetter als Nächstes kippt und wohin („Regen“, „Schnee“, „Gewitter“, leer = trocken); null = es bleibt so.</summary>
        public static (DateTime? At, string What) Turn(int now, IEnumerable<(DateTime Time, int Code)> hours, DateTime at, double span)
        {
            string jetzt = Fall(now);
            foreach (var h in hours.Where(h => h.Time > at && h.Time <= at.AddHours(span)).OrderBy(h => h.Time))
                if (Fall(h.Code) != jetzt) return (h.Time, Fall(h.Code));
            return (null, "");
        }
        /// <summary>Was sich als Nächstes am Wetter ändert: „Regen ab 17 Uhr“, „trocken ab 19 Uhr“; leer = es bleibt die nächsten 12 Stunden so.</summary>
        public static string Change(int now, IEnumerable<(DateTime Time, int Code)> hours, DateTime at)
        {
            var (when, what) = Turn(now, hours, at, 12);
            return when is DateTime t ? (what == "" ? "trocken" : what) + " ab " + t.Hour + " Uhr" : "";
        }
    }
}
