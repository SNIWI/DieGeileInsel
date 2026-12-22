using System;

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
}
