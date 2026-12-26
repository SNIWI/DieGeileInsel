using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Rechnungen für die Seiten der Layouts, ohne Oberfläche: Schriftgröße und was in freien Zeilen der Startseite steht.</summary>
    public static class LayoutPages
    {
        // ---------------- Schrift ----------------
        /// <summary>„Schrift in den Seiten“ steht ab Werk auf 1,2. Das ist die Größe, für die die Layouts gezeichnet sind.</summary>
        public const double PlainFont = 1.2;
        /// <summary>Faktor für die Texte eines Layouts aus der Einstellung der Seite.</summary>
        public static double FontFactor(double pageFont) => Math.Max(.85, Math.Min(1.34, (pageFont <= 0 ? PlainFont : pageFont) / PlainFont));

        /// <summary>
        /// Größe eines Textes: Kleines wächst voll mit, große Zahlen kaum (sie sind schon gut lesbar und haben keinen Platz),
        /// sehr Kleines wird auch ohne Einstellung etwas größer. line = Zeilenhöhe, über die nichts hinauswachsen darf (0 = keine).
        /// </summary>
        public static double FontSize(double size, double factor, double line = 0)
        {
            double g = size < 12 ? 12 - (12 - size) * .5 : size, share = Math.Max(0, Math.Min(1, (28 - g) / 14));
            double r = g * (1 + (factor - 1) * share);
            return line > 0 ? Math.Min(r, Math.Max(size, line * .92)) : r;
        }

        // ---------------- Freie Zeilen der Startseite ----------------
        /// <summary>Eine Zeile: Kind = music, timer, todo, tomorrow, rain; Page = wohin ein Klick führt.</summary>
        public sealed class Line { public string Kind, Icon, Text, Right = "", Page; }

        /// <summary>Was in den Zeilen ohne Termin steht, das Wichtigste zuerst. Aufgaben höchstens zwei, damit auch anderes Platz hat.</summary>
        public static List<Line> Fill(int free, string music, bool playing, string timer, IEnumerable<(string Title, DateTime? Due)> todos, (DateTime Start, string Title)? tomorrow, string rain, DateTime now)
        {
            var all = new List<Line>();
            if (free <= 0) return all;
            if (!string.IsNullOrWhiteSpace(timer)) all.Add(new Line { Kind = "timer", Icon = "uhr", Text = "Timer läuft", Right = timer, Page = "timer" });
            if (!string.IsNullOrWhiteSpace(music)) all.Add(new Line { Kind = "music", Icon = "musik", Text = music, Right = playing ? "läuft" : "Pause", Page = "player" });
            var open = (todos ?? Enumerable.Empty<(string, DateTime?)>()).Where(t => !string.IsNullOrWhiteSpace(t.Item1)).ToList();
            foreach (var (title, due) in open.Take(2)) all.Add(new Line { Kind = "todo", Icon = "haken", Text = title, Right = DueText(due, now), Page = "todo" });
            if (tomorrow is { } m) all.Add(new Line { Kind = "tomorrow", Icon = "kalender", Text = m.Title, Right = "morgen " + m.Start.ToString("H:mm"), Page = "calendar" });
            if (!string.IsNullOrWhiteSpace(rain)) all.Add(new Line { Kind = "rain", Icon = "wolken", Text = rain, Page = "weather" });
            // Zu viel für den Platz: Die zweite Aufgabe weicht zuerst
            if (all.Count > free && all.Count(l => l.Kind == "todo") > 1) all.Remove(all.Last(l => l.Kind == "todo"));
            return all.Take(free).ToList();
        }

        /// <summary>Restzeit in ganzen Minuten: Die Startseite soll nicht jede Sekunde neu gezeichnet werden.</summary>
        public static string Left(TimeSpan t) => t.TotalMinutes < 1 ? "unter 1 Min." : t.TotalMinutes < 90 ? "noch " + Math.Ceiling(t.TotalMinutes) + " Min." : "noch " + (Math.Round(t.TotalHours * 2) / 2).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " Std.";

        static string DueText(DateTime? due, DateTime now)
        {
            if (due is not { } d) return "";
            int days = (d.Date - now.Date).Days;
            return days < 0 ? "überfällig" : days == 0 ? "heute" : days == 1 ? "morgen" : days < 7 ? "in " + days + " Tagen" : d.ToString("d.M.");
        }

        /// <summary>„Regen ab 17 Uhr“ für die nächsten zwölf Stunden, sonst null. hours: Stunde und Wettercode, die erste ist die laufende.</summary>
        public static string Rain(IReadOnlyList<(int Hour, int Code)> hours)
        {
            if (hours == null || hours.Count < 2 || hours[0].Code >= 51) return null;
            for (int i = 1; i < Math.Min(13, hours.Count); i++)
                if (hours[i].Code >= 51) return (hours[i].Code is >= 71 and <= 77 or 85 or 86 ? "Schnee" : hours[i].Code >= 95 ? "Gewitter" : "Regen") + " ab " + hours[i].Hour + " Uhr";
            return null;
        }
    }
}
