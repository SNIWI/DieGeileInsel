using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DynamicIsland
{
    /// <summary>Wie gut ein Fenster zu einem Chat passt.</summary>
    public enum OfficeFit
    {
        /// <summary>Kein passendes Fenster.</summary>
        None,
        /// <summary>Geraten: könnte auch ein anderer Chat sein.</summary>
        Guess,
        /// <summary>Der Fenstertitel nennt genau diesen Chat und nur ein Fenster kommt infrage.</summary>
        Sure
    }

    /// <summary>
    /// Welches Fenster gehört zu welchem Chat von Claude Code? Windows verrät es nicht, nur der Fenstertitel hilft.
    /// Ohne Oberfläche, damit es sich prüfen lässt. Im Zweifel „geraten“: Dann sagt die Island dazu, dass es ein anderer Chat sein kann.
    /// </summary>
    public static class OfficeWindows
    {
        /// <summary>Zeichen, die Claude Code vor den Titel eines Terminals setzt (✳ wartet, Punktmuster arbeitet).</summary>
        static readonly Regex Mark = new Regex(@"^[✳✻✽✶✢∗\u2801-\u28FF]\s*");
        static readonly Regex Claude = new Regex(@"\bClaude\b(?!\.\w)", RegexOptions.IgnoreCase), Starts = new Regex(@"^Claude\b(?!\.\w)", RegexOptions.IgnoreCase);
        /// <summary>Hier heißt „Claude“ im Titel nur, dass eine Datei so heißt.</summary>
        static readonly Regex Editor = new Regex(@"[-–—] (Visual Studio.*|Cursor|Windsurf|Notepad.*|Editor|Obsidian.*|Word|Excel|PowerPoint|Datei-Explorer|File Explorer)$", RegexOptions.IgnoreCase);
        static readonly Regex Browser = new Regex(@"[-–—] (Google Chrome|Chromium|Microsoft Edge|Mozilla Firefox|Firefox|Opera|Brave|Vivaldi|Arc)( .*)?$", RegexOptions.IgnoreCase);
        const string Gap = @"\s+[-–—|·:]\s+";   // trennt in Fenstertiteln Dokument, Ordner und Programm

        /// <summary>Namen, die in jedem zweiten Fenstertitel stehen können.</summary>
        static readonly HashSet<string> General = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "claude", "claude code", "chat", "neuer chat", "new chat", "neue sitzung", "new session", "unbenannt", "untitled", "terminal", "windows powershell", "powershell",
            "eingabeaufforderung", "command prompt", "projekt", "project", "projekte", "projects", "website", "webseite", "homepage", "startseite", "dokumente", "documents",
            "downloads", "desktop", "schreibtisch", "einstellungen", "settings", "programme", "github", "source", "workspace", "frontend", "backend", "notizen", "übersicht"
        };

        /// <summary>
        /// Das beste Fenster für einen Chat. windows = Titel und Kennung, das zuletzt benutzte zuerst; others = die anderen Chats im Büro.
        /// </summary>
        public static (OfficeFit Fit, T Id) Pick<T>(IEnumerable<(string Title, T Id)> windows, string name, string project, IEnumerable<(string Name, string Project)> others)
        {
            name = Tidy(name);
            project = Tidy(project);
            var rest = (others ?? Enumerable.Empty<(string, string)>()).Select(o => (Name: Tidy(o.Item1), Project: Tidy(o.Item2))).ToList();
            var wins = (windows ?? Enumerable.Empty<(string, T)>()).Select(w => (Title: Tidy(w.Item1), w.Item2)).Where(w => w.Title != "").ToList();

            // Gleichnamige Chats heißen im Büro „Steuer“ und „Steuer 2“, ihre Fenster aber beide „Steuer“
            bool twin = rest.Any(o => Same(o.Name, name) || Same(Unnumbered(o.Name), name));
            if (!wins.Any(w => Has(w.Title, name)) && rest.Any(o => Same(o.Name, Unnumbered(name)) || Same(Unnumbered(o.Name), Unnumbered(name)))) { name = Unnumbered(name); twin = true; }
            bool folder = Same(name, project);   // Chat ohne Titel heißt wie sein Ordner
            bool shared = rest.Any(o => Same(o.Project, project));

            int best = 0, count = 0;
            (string Title, T Id) hit = default;
            foreach (var w in wins)
            {
                int r = Rank(w.Title);
                if (r > best) { best = r; count = 1; hit = w; }
                else if (r == best && r > 0) count++;
            }
            if (best == 0) return (OfficeFit.None, default);

            bool sure = count == 1 && (folder || best == 40
                ? !shared && Telling(project) && IsClaude(hit.Title) && Same(Bare(hit.Title), project)
                : !twin && Telling(name) && (best == 60 && Names(hit.Title, name) || best == 50 && Same(Bare(hit.Title), name)));
            return (sure ? OfficeFit.Sure : OfficeFit.Guess, hit.Id);

            // Je höher, desto besser. 0 = kommt nicht infrage
            int Rank(string title)
            {
                bool claude = IsClaude(title), browser = Browser.IsMatch(title);
                bool own = Has(title, name);
                if (rest.Any(o => (!own || o.Name.Length > name.Length) && !Same(o.Name, project) && Has(title, o.Name))) return claude ? 10 : 0;   // nennt einen anderen Chat
                if (own && claude) return browser ? 45 : 60;
                if (own && !browser && Telling(name) && name.Contains(' ')) return 50;
                if (Has(title, project) && claude && !browser) return 40;
                if (claude && (Mark.IsMatch(title) || Starts.IsMatch(title))) return browser ? 15 : 30;
                return !browser && (own || Has(title, project)) ? 20 : 0;   // Editor oder Explorer mit dem Ordner
            }
        }

        /// <summary>Unsichtbare Zeichen und den Zusatz von Fenstern mit Adminrechten weg; „…“ am Ende heißt: Name war zu lang.</summary>
        static string Tidy(string s)
        {
            s = Regex.Replace(s ?? "", @"[\u200B-\u200F\u2060\uFE0F\uFEFF]", "");
            s = Regex.Replace(s, @"\s+", " ").Trim();
            return Regex.Replace(s, "^(Administrator|Auswählen|Select): ?", "", RegexOptions.IgnoreCase);
        }

        static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        static bool IsClaude(string title) => Mark.IsMatch(title) || title.Contains('✳') || title.Contains('✻') || Claude.IsMatch(title) && !Editor.IsMatch(title);
        static string Unnumbered(string s) => Regex.Replace(s, @" \d{1,2}$", "");
        static string Bare(string title) => Regex.Replace(Mark.Replace(title, ""), Gap + "Claude( Code)?$", "", RegexOptions.IgnoreCase);

        /// <summary>Steht der Name als ganzes Wort im Titel?</summary>
        static bool Has(string title, string name)
        {
            bool cut = name.EndsWith("…");
            name = name.TrimEnd('…', ' ');
            if (name.Length < 3) return false;
            for (int i = title.IndexOf(name, StringComparison.OrdinalIgnoreCase); i >= 0; i = title.IndexOf(name, i + 1, StringComparison.OrdinalIgnoreCase))
                if ((i == 0 || !char.IsLetterOrDigit(title[i - 1])) && (cut || i + name.Length == title.Length || !char.IsLetterOrDigit(title[i + name.Length]))) return true;
            return false;
        }

        /// <summary>Ist der Name ein ganzer Abschnitt des Titels („✳ Name“, „Name – Claude“) und nicht nur ein Stück eines längeren Namens?</summary>
        static bool Names(string title, string name)
        {
            title = Mark.Replace(title, "");
            if (name.EndsWith("…")) return title.StartsWith(name.TrimEnd('…'), StringComparison.OrdinalIgnoreCase);
            return Regex.IsMatch(title, "(^|" + Gap + ")" + Regex.Escape(name) + "($|" + Gap + ")", RegexOptions.IgnoreCase);
        }

        /// <summary>Lang und eigen genug, um einen Chat zu erkennen.</summary>
        static bool Telling(string name) => name.Count(char.IsLetterOrDigit) >= 8 && !General.Contains(name);
    }
}
