using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Regeln für „Hinweise im Kreis“ (ohne Oberfläche): welcher Hinweis zu welcher Art Kreis gehört und wie lange er bleibt.</summary>
    public static class RingRules
    {
        /// <summary>Arten für die Einstellungen: Schlüssel und Name.</summary>
        public static readonly (string Key, string Name)[] Kinds =
        {
            ("claude", "Claude"), ("timer", "Timer"), ("github", "GitHub-Läufe"), ("calendar", "Termine"),
            ("download", "Downloads"), ("days", "Countdown und freie Tage"),
        };

        public static readonly string[] Styles = { "wide", "big", "light" };

        /// <summary>Art des Hinweises, null = hat nie einen eigenen Kreis (Nachrichten, Anrufe, Lautstärke …).</summary>
        public static string KindOf(string id, string category)
        {
            id ??= "";
            if (id is "claude-toast" or "claude-wait" || id.StartsWith("spotlight-claude")) return "claude";
            if (id is "timerdone" or "spotlight-timer") return "timer";
            if (id.StartsWith("gh-ci-")) return "github";
            if (id == "cal-alert") return "calendar";
            if (id is "dl-done" or "game-done" or "spotlight-download") return "download";
            if (id is "countdown-today" or "free-tomorrow" || id.StartsWith("ownday-")) return "days";
            if (id.StartsWith("again-"))   // nach dem Schlummern
                return category switch { "claude" => "claude", "github" => "github", "reminder" => "calendar", "download" => "download", _ => null };
            return null;
        }

        /// <summary>Wichtig: Claude wartet, Timer abgelaufen, Lauf fehlgeschlagen.</summary>
        public static bool Important(string id, string kind, bool failed) =>
            kind == "timer" || kind == "github" && failed || kind == "claude" && id is "claude-wait" or "spotlight-claudewait";

        /// <summary>Wie lange der Kreis offen bleibt. Wichtiges etwa doppelt so lange.</summary>
        public static double Seconds(double asked, bool important)
        {
            asked = Math.Max(3, Math.Min(12, asked));
            return important ? Math.Max(12, Math.Min(16, asked * 2)) : asked;
        }

        /// <summary>Im Kreis ist wenig Platz: „Tippen zum …“ fällt weg.</summary>
        public static string ShortSub(string sub)
        {
            sub ??= "";
            int i = sub.IndexOf(" · Tippen", StringComparison.Ordinal);
            return (i >= 0 ? sub.Substring(0, i) : sub).Trim();
        }
    }

    /// <summary>Platz neben der Island (ohne Oberfläche): Nichts darf über den Bildschirmrand ragen.</summary>
    public static class RingFit
    {
        /// <summary>Luft zum Bildschirmrand auf jeder Seite.</summary>
        public const double Margin = 8;

        /// <summary>
        /// So viele kleine Kreise passen auf eine Seite. room = Platz jetzt, calm = Platz, wenn die Island nichts Breites zeigt;
        /// dann soll neben den kleinen Kreisen noch einer aufgehen können (reserve). Einer passt immer, wenn für ihn Platz ist.
        /// </summary>
        public static int Cap(double room, double calm, double pitch, double reserve)
        {
            int N(double w) => Math.Max(0, (int)Math.Floor((w + 0.01) / pitch));
            return Math.Max(Math.Min(1, N(room)), Math.Min(N(room), N(calm - reserve)));
        }

        public readonly struct Need
        {
            public readonly double Extra; public readonly bool Hovered, Important, IsOpen; public readonly DateTime Start;
            public Need(double extra, bool hovered, bool important, bool isOpen, DateTime start) { Extra = extra; Hovered = hovered; Important = important; IsOpen = isOpen; Start = start; }
        }

        /// <summary>Welche Hinweise aufgehen dürfen, wenn free Platz übrig ist. Extra = Mehrbreite gegenüber dem kleinen Kreis.</summary>
        public static bool[] Open(double free, IReadOnlyList<Need> hints)
        {
            var open = new bool[hints.Count];
            foreach (int i in Enumerable.Range(0, hints.Count).OrderByDescending(i => hints[i].Hovered).ThenByDescending(i => hints[i].Important)
                                         .ThenByDescending(i => hints[i].IsOpen).ThenBy(i => hints[i].Start))
            {
                if (hints[i].Extra > free + 0.5) continue;
                open[i] = true;
                free -= Math.Max(0, hints[i].Extra);
            }
            return open;
        }
    }
}
