using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace DynamicIsland
{
    /// <summary>
    /// Texte fürs Claude-Büro: die Frage in der Sprechblase, die wichtigsten Punkte aus einer Antwort, Namen der Subagents.
    /// Alles kurz, auf Deutsch und ohne Schlüssel oder Passwörter.
    /// </summary>
    public sealed partial class OfficeBook
    {
        const int AskMax = 60;
        public const string Finished = "Aufgabe erledigt";

        // =====================================================================
        //  Frage in der Sprechblase
        // =====================================================================

        /// <summary>Kurze Frage zu einem Werkzeug, höchstens 60 Zeichen, z. B. „Darf ich „npm test“ ausführen?“.</summary>
        public static string Question(string tool, JsonNode input)
        {
            tool ??= "";
            string q = "Darf ich weitermachen?";
            switch (tool)
            {
                case "Bash":
                case "PowerShell":
                {
                    var c = Command(Str(input, "command"), AskMax - 22);
                    q = c == "" ? "Darf ich einen Befehl ausführen?" : "Darf ich „" + c + "“ ausführen?";
                    break;
                }
                case "Write":
                case "Edit":
                case "MultiEdit":
                case "NotebookEdit": q = "Darf ich " + FileIn(input, "eine Datei", AskMax - 17) + " ändern?"; break;
                case "Read": q = "Darf ich " + FileIn(input, "eine Datei", AskMax - 16) + " lesen?"; break;
                case "Glob":
                case "Grep":
                case "LS": q = "Darf ich in deinen Dateien suchen?"; break;
                case "WebFetch":
                {
                    var host = Host(Str(input, "url"));
                    q = "Darf ich " + (host == "" ? "eine Webseite" : Cut(host, AskMax - 16)) + " öffnen?";
                    break;
                }
                case "WebSearch": q = "Darf ich im Web suchen?"; break;
                case "Agent":
                case "Task": q = "Darf ich einen Helfer losschicken?"; break;
                case "Skill":
                {
                    var s = Str(input, "skill");
                    q = s == "" ? "Darf ich eine Fähigkeit nutzen?" : "Darf ich die Fähigkeit „" + Cut(s.Substring(s.LastIndexOf(':') + 1), AskMax - 31) + "“ nutzen?";
                    break;
                }
                case "Artifact": q = "Darf ich eine Seite veröffentlichen?"; break;
                case "EnterPlanMode": q = "Soll ich zuerst einen Plan machen?"; break;
                case "ExitPlanMode": q = "Passt der Plan so?"; break;
                case "AskUserQuestion":
                {
                    string ask = "";
                    try { ask = Clean(Str((input as JsonObject)?["questions"] is JsonArray a && a.Count > 0 ? a[0] : null, "question")); } catch (ArgumentException) { }
                    q = ask == "" ? "Ich habe eine Frage an dich" : ask;
                    break;
                }
                default:
                    if (tool.StartsWith("mcp__")) q = "Darf ich " + Server(tool) + " benutzen?";
                    break;
            }
            return Cut(q, AskMax);
        }

        /// <summary>Was gerade passiert. Wie in der Pille, aber Befehle ohne Beschreibung nur mit den ersten Wörtern.</summary>
        static string Doing(string tool, JsonNode input)
        {
            if (tool == "SubagentHandback") return "Berichtet dem Chef";
            if ((tool == "Bash" || tool == "PowerShell") && Str(input, "description") == "")
            {
                var c = Command(Str(input, "command"), 36);
                return c == "" ? "Führt einen Befehl aus" : "Führt „" + c + "“ aus";
            }
            string s = ClaudeTracker.Describe(tool, input as JsonObject);
            return tool.StartsWith("mcp__") && s.StartsWith("Benutzt ") ? "Benutzt " + Server(tool) : s;
        }

        static readonly Regex Private = new Regex(@"pass(w|phrase|\b)|secret|token|geheim|kennwort|api[_-]?key|credential|bearer|authorization|private[_-]?key", RegexOptions.IgnoreCase);
        static readonly HashSet<string> Moves = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "cd", "pushd", "popd", "set-location", "export", "set", "source", "." };
        static readonly HashSet<string> Scripts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "if", "for", "foreach", "while", "until", "function", "do", "case", "try", "switch" };
        /// <summary>Befehle, bei denen schon das nächste Wort Inhalt oder ein Passwort sein kann.</summary>
        static readonly HashSet<string> Talkers = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "echo", "printf", "write-output", "write-host", "sshpass", "openssl", "htpasswd", "net", "mysql", "read", "setx", "cmdkey", "security" };
        static readonly HashSet<string> FileCommands = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "rm", "cp", "mv", "ls", "mkdir", "chmod", "ln" };

        /// <summary>Die ersten Wörter eines Befehls, ohne Schalter, Inhalte und alles, was nach einem Schlüssel aussieht. "" = lieber nichts zeigen.</summary>
        static string Command(string line, int max)
        {
            foreach (var part in Regex.Split(line ?? "", @"\s*(?:&&|\|\||;|\||\r?\n)\s*"))
            {
                var words = Regex.Matches(part, "\"[^\"]*\"|'[^']*'|\\S+").Select(m => m.Value).ToList();
                while (words.Count > 0 && (words[0] == "&" || Regex.IsMatch(words[0], @"^\w+=") )) words.RemoveAt(0);   // NAME=wert vorweg
                if (words.Count == 0 || words[0].StartsWith("#") || Moves.Contains(words[0])) continue;

                string first = Last(words[0].Trim('"', '\''));
                first = Regex.Replace(first, @"\.(exe|cmd|bat|com)$", "", RegexOptions.IgnoreCase);
                if (first == "" || !char.IsLetterOrDigit(first[0]) || first.IndexOfAny("=()<>`$".ToCharArray()) >= 0 || Scripts.Contains(first) || first.Length > max || ClipGuard.LooksSecret(first)) return "";
                var show = new List<string> { first };
                if (Talkers.Contains(first) || Private.IsMatch(line)) return first;

                foreach (var w in words.Skip(1))
                {
                    if (show.Count >= 3) break;
                    if (FileCommands.Contains(first) && Regex.IsMatch(w, "^-[a-zA-Z]{1,3}$")) { show.Add(w); continue; }
                    if (w.Contains("://") || !(char.IsLetterOrDigit(w[0]) || w[0] == '.' || w[0] == '/' || w[0] == '@') || w.IndexOfAny("=()<>`$\"'*".ToCharArray()) >= 0) break;
                    var word = w[0] == '@' ? w : Last(w);
                    if (word.Trim('.') == "" || ClipGuard.LooksSecret(word) || string.Join(" ", show).Length + 1 + word.Length > max) break;
                    show.Add(word);
                }
                while (show.Count > 1 && show[show.Count - 1].StartsWith("-")) show.RemoveAt(show.Count - 1);
                return string.Join(" ", show);
            }
            return "";
        }

        /// <summary>Letzter Teil eines Pfads.</summary>
        static string Last(string path)
        {
            path = path.TrimEnd('/', '\\');
            return path.Substring(path.LastIndexOfAny(new[] { '/', '\\' }) + 1);
        }

        static string FileIn(JsonNode input, string none, int max)
        {
            var p = Str(input, "file_path");
            if (p == "") p = Str(input, "notebook_path");
            if (p == "") p = Str(input, "path");
            p = Last(p.Trim());
            if (p == "") return none;
            if (p.Length <= max) return p;
            int dot = p.LastIndexOf('.');   // Endung behalten: „sehr-langer-na….html“
            var end = dot > 0 && p.Length - dot <= 8 ? p.Substring(dot) : "";
            return p.Substring(0, max - end.Length - 1) + "…" + end;
        }

        static string Host(string url)
        {
            if (url != "" && !url.Contains("://")) url = "https://" + url;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return "";
            return u.Host.StartsWith("www.") ? u.Host.Substring(4) : u.Host;
        }

        /// <summary>Anbieter eines MCP-Werkzeugs im vierten Fall: „den Browser“, „Google Drive“. Reine Kennungen bleiben ungenannt.</summary>
        static string Server(string tool)
        {
            var parts = tool.Split(new[] { "__" }, StringSplitOptions.None);
            string s = parts.Length > 1 ? parts[1] : "";
            if (s.IndexOf("browser", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("chrome", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("playwright", StringComparison.OrdinalIgnoreCase) >= 0) return "den Browser";
            if (s == "computer-use") return "deinen PC";
            s = Regex.Replace(s, "^(claude_ai_|plugin_)", "");
            if (s == "" || Regex.IsMatch(s, "^[0-9a-f]{8}-[0-9a-f]{4}-", RegexOptions.IgnoreCase)) return "ein Zusatzwerkzeug";
            return Cut(s.Replace('_', ' ').Replace('-', ' ').Trim(), 30);
        }

        /// <summary>Werkzeug aus einer Meldung wie „Claude needs your permission to use Bash“.</summary>
        static string ToolIn(string message)
        {
            var m = Regex.Match(message, @"permission to use ([\w-]+)", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : "";
        }

        // =====================================================================
        //  Nachrichten und Namen
        // =====================================================================

        /// <summary>Kommt diese „Nachricht“ von einer Hintergrund-Aufgabe statt von dir?</summary>
        public static bool IsReport(string prompt) => (prompt ?? "").TrimStart().StartsWith("<task-notification>");

        static IEnumerable<string> ReportIds(string prompt) => Regex.Matches(prompt, @"<task-id>\s*([^<\s]+)\s*</task-id>").Select(m => m.Groups[1].Value);

        /// <summary>Deine Nachricht ohne die Zusätze, die Claude Code selbst hineinschreibt.</summary>
        static string CleanPrompt(string s)
        {
            s = Regex.Replace(s ?? "", @"<system-reminder[^>]*>.*?</system-reminder[^>]*>", "", RegexOptions.Singleline);
            s = Regex.Replace(s, @"</?pasted_content[^>]*>", "").Trim();
            return s.Length <= 1000 ? s : s.Substring(0, 999) + "…";
        }

        static string Squeeze(string s, int max) => Cut(Regex.Replace(s ?? "", @"\s+", " ").Trim(), max);

        /// <summary>Ordnername; bei Arbeitskopien unter .claude/worktrees zählt das Projekt darüber.</summary>
        static string FolderName(string cwd)
        {
            int w = cwd.Replace('\\', '/').IndexOf("/.claude/worktrees/", StringComparison.OrdinalIgnoreCase);
            return Last(w > 0 ? cwd.Substring(0, w) : cwd);
        }

        /// <summary>Name für einen Subagent ohne Auftrag, z. B. Explore → „Suche“.</summary>
        static string KindName(string kind)
        {
            switch (kind ?? "")
            {
                case "":
                case "general-purpose":
                case "claude":
                case "fork": return "Helfer";
                case "Explore": return "Suche";
                case "Plan": return "Planung";
                case "web-fetch": return "Webseite lesen";
                case "claude-code-guide": return "Anleitung";
                case "statusline-setup": return "Statuszeile";
            }
            var s = kind.Substring(kind.LastIndexOf(':') + 1).Replace('-', ' ').Replace('_', ' ').Trim();   // „mein-plugin:code-reviewer“
            return s == "" ? "Helfer" : Cut(char.ToUpper(s[0]) + s.Substring(1), 40);
        }

        // =====================================================================
        //  Die wichtigsten Punkte einer Antwort
        // =====================================================================

        /// <summary>
        /// Platz auf der Karte (<see cref="PixelCards.Card"/>): Eine Zeile ist 100 Kunst-Pixel breit, das sind etwa 20 Zeichen. Alle Punkte zusammen
        /// bekommen vier Zeilen, damit die Karte (dann 103 hoch) auf die Seite in der Island passt. Lieber zwei ganze Aussagen als drei halbe.
        /// </summary>
        const int LineWidth = 100, AllLines = 4;

        const string De = "ist|sind|war|waren|wird|werden|wurde|wurden|hat|habe|haben|hatte|hatten|kann|können|muss|müssen|soll|sollen|sollte|darf|dürfen|will|wollen|gibt|gab|geht|gehen|ging|läuft|laufen|lief|liefen|steht|stehen|stand|liegt|liegen|lag|lädt|laden|"
            + "zeigt|zeigen|kommt|kommen|kam|kamen|bleibt|bleiben|blieb|passt|passen|fehlt|fehlen|fehlte|funktioniert|funktionieren|startet|starten|öffnet|öffnen|klappt|klappen|braucht|brauchen|brauchte|nutzt|nutzen|benutzt|verwendet|macht|machen|machte|sitzt|sitzen|bekommt|"
            + "bekommen|heißt|heißen|enthält|stimmt|stimmen|gilt|gelten|sieht|sehen|hält|halten|findet|finden|baut|bauen|spart|dauert|dauerte|meldet|melden|lässt|lassen|hängt|hängen|verhindert|erscheint|erscheinen|ersetzt|merkt|speichert|speichern|reagiert|reagieren|schreibt|"
            + "schreiben|liest|lesen|prüft|prüfen|springt|verschwindet|wartet|warten|nimmt|nehmen|bringt|kostet|lautet|besteht|bestehen|endet|beginnt|folgt|sorgt|schließt|wechselt|sucht|erkennt|erkennen|steigt|stieg|sinkt|fällt|fiel|führt|führen|zählt|reicht|gehört|scheitert|bricht|stürzt";
        const string En = @"is|are|was|were|has|have|had|can|could|will|would|should|must|does|do|did|works?|runs?|ran|pass|passes|fails?|shows?|loads?|uses?|needs?|takes?|took|keeps?|opens?|starts?|returns?|supports?|looks?|makes?|made|built|wrote|found|\w{3,}ed|\w+'(?:s|re|ve|m|t|d|ll)";
        static readonly Regex VerbDe = new Regex(@"(?<!\w)(" + De + @")(?!\w)"), VerbEn = new Regex(@"(?<!\w)(" + En + @")(?!\w)");
        static readonly Regex English = new Regex(@"(?<!\w)(the|and|of|with|this|are|is|to|for|it)(?!\w)", RegexOptions.IgnoreCase);
        /// <summary>Verb, das nicht in der Liste steht: kleingeschrieben auf „t“ oder „en“ direkt hinter einem Hauptwort („Der Warenkorb rechnet …“).</summary>
        static readonly Regex VerbNew = new Regex(@"(?<=(?<!\w)\p{Lu}[\w-]* )(?!(mit|seit|statt|nicht|jetzt|selbst|sonst|dort|oft|fast|meist|gut|leicht|direkt|komplett|insgesamt|samt|zuerst|zuletzt|erst|acht|gegen|neben|zwischen|wegen|oben|unten|hinten|innen|außen|eben|morgen|zusammen|sieben|allen|beiden|\w*einen)(?!\w))\p{Ll}{2,}(t|en)(?!\w)");
        /// <summary>„habe … geändert“, „kann … werden“: Vor dem letzten Wort ist der Gedanke noch nicht fertig.</summary>
        static readonly Regex Bracket = new Regex(@"(?<!\w)(hat|habe|haben|hatte|hatten|wird|werden|wurde|wurden|kann|können|muss|müssen|soll|sollen|sollte|darf|dürfen|will|wollen)(?!\w)");
        /// <summary>Kleingeschriebenes Wort, das einen Satz abschließt: „geändert“, „eingebaut“, „repariert“, „fertig“.</summary>
        static readonly Regex Ending = new Regex(@"(?<!\w)((?:\p{Ll}+)?ge\p{Ll}{2,}(?:t|en)|(?:um|ab|an|vor|aus)?(?:be|er|ver|ent|zer|über|unter|wider|wieder)\p{Ll}{2,}(?:t|en)|\p{Ll}+iert|\p{Ll}{3,}ed|fertig|online|bereit|aktiv|weg|möglich|erreichbar|nötig|sichtbar|leer|kaputt|grün|rot|done|ready|live|green|built|fixed)$");
        static readonly Regex Dangling = new Regex(@"(?<!\w)(der|die|das|den|dem|des|eine|einen|einem|einer|im|in|am|für|von|vom|zum|zur|gegen|ohne|und|oder|sowie|als|wie|dass|the|a|an|of|to|for|with|from|by|at|and|or|that|not)$", RegexOptions.IgnoreCase);
        /// <summary>Was das einschränkt, was davor steht: darf beim Kürzen nie stillschweigend wegfallen.</summary>
        static readonly Regex Limit = new Regex(@"(?<!\w)(aber|nichts?|nur|noch|kein\w*|außer|allerdings|jedoch|doch|sondern|ohne|wenn|falls|sobald|solange|bis|erst|not|only|but|except|unless|if|until|without|no|never|yet)(?!\w)|n't(?!\w)", RegexOptions.IgnoreCase);
        static readonly Regex Condition = new Regex(@"^(wenn|falls|sobald|solange|als|weil|ob|nachdem|bevor|während|obwohl|damit|um|if|when|once|after|before|because|since|although|while|unless)(?!\w)", RegexOptions.IgnoreCase);
        static readonly Regex Because = new Regex(@"^(weil|denn|da|damit|sodass|so dass|also|because|so|since)(?!\w)", RegexOptions.IgnoreCase);
        static readonly Regex Extra = new Regex(@"^(als|mit|dazu|darunter|davon|inklusive|samt|sowie|auch|etwa|zum Beispiel|z\. B\.|which|including|for example|such as|e\.g\.|plus|with|(auf|in|an|aus|für|mit|von|bei) (dem|denen|der))(?!\w)", RegexOptions.IgnoreCase);
        static readonly Regex Content = new Regex(@"^(dass|ob|wie|was|wo|warum|wer|wann|that|whether|how|what|why|where|who)(?!\w)|(?<!\w)(\p{Ll}*zu \p{Ll}+n|to \p{Ll}+)$", RegexOptions.IgnoreCase);

        /// <summary>Sagt nichts darüber, was gemacht wurde.</summary>
        static readonly Regex Filler = new Regex("^(alles )?(fertig|erledigt|geschafft|okay|ok|klar|perfekt|super|prima|passt|done|gerne|sicher|verstanden|zusammenfassung|summary|all done|all set|great|perfect|sure|got it)( gemacht)?$", RegexOptions.IgnoreCase);
        /// <summary>Kündigt nur an, was danach kommt.</summary>
        static readonly Regex Opener = new Regex(@"^(hier|das (habe|wurde|ist) |so |here|this is|these are)|(?<!\w)(folgende[srnm]?|following)(?!\w)", RegexOptions.IgnoreCase);
        static readonly Regex Later = new Regex(@"offen|nächste|später|ungeprüft|nicht (getestet|geprüft|ausprobiert)|frage|entscheidung|hinweis|todo|to do|zu tun|musst du|selbst machen|next|open|remaining|question|note|not tested|untested|your turn", RegexOptions.IgnoreCase);
        /// <summary>Was du tun oder antworten kannst: hilft auf der Karte nicht, dafür gibt es „Chat öffnen“.</summary>
        static readonly Regex Offer = new Regex(@"^(du kannst|zur wahl|sag |schreib |antworte|gib |melde dich|wenn du (willst|möchtest|magst)|falls du|soll ich|let me know|you can|if you|would you|want me)|(?<!\w)(kannst du|könnt ihr|you can)$", RegexOptions.IgnoreCase);
        /// <summary>Beginnt mit einem Wort, das ohne den Satz davor niemand versteht: „Es steht …“, „Davon …“.</summary>
        static readonly Regex Pointing = new Regex(@"^(es (?!(gibt|gab|sind|war|waren|ist|fehlt|fehlen|kam) )|(er|sie|ihn|dies|diese[rsnm]?|dabei|dafür|davon|daran|darin|dazu|dadurch|damit|dort|it|they|this|that|these|those) |das (?-i:[a-zäöü])|(der|die|den|the) (anderen?|ersten?|zweiten?|rest|others?|first|second) )", RegexOptions.IgnoreCase);
        /// <summary>Nennt selbst, worum es geht, und braucht kein Stichwort davor: „Die Seite …“, „Alle 48 Tests …“, aber nicht „Ab dem zehnten …“.</summary>
        static readonly Regex Alone = new Regex(@"^(der|die|das|eine?|alle|jede[rs]?|beide|mehrere|viele|einige|einzelne|ich|the|all|both|each|every|several|I|\d+)(?!\w)", RegexOptions.IgnoreCase);

        /// <summary>Wie wichtig ein Fund ist, die kleinste Zahl zuerst. Weak kommt nur dran, wenn es sonst nichts gibt.</summary>
        const int CaveatRank = 1, FirstListRank = 2, OpeningRank = 3, ListRank = 4, ProseRank = 5, WeakRank = 9;

        /// <summary>
        /// Ein bis drei Punkte aus Claudes Antwort, so lang, wie die Karte Platz hat: zuerst das Ergebnis (der erste Satz, der etwas aussagt), dann
        /// Einschränkungen und Aufzählungen vom Anfang, dann der Rest der Reihe nach. Code, Tabellen, Überschriften und Fragen fallen weg.
        /// Jeder Punkt ist eine ganze Aussage: Was nicht passt, endet an einer Satzgrenze oder kommt nicht dran. Nie leer.
        /// </summary>
        public static List<string> Points(string answer, int max = 3)
        {
            var found = new List<(int Rank, string Lead, string Text)>();
            var headings = new List<string>();
            var topics = new HashSet<int>();
            var block = new StringBuilder();
            bool code = false, later = false, offer = false, listed = false, headed = false;

            int parent = -1;   // „- Datenbank“: ein Stichwort, zu dem erst die Unterpunkte etwas sagen
            void Say(string raw, int rank, bool item, bool deep = false)
            {
                var (lead, text) = Read(raw, item);
                if (text == "") return;
                if (!deep) parent = item && lead == "" && text.Split(' ').Length < 4 && !Whole(text) ? found.Count : -1;
                else if (parent < 0) rank = WeakRank;
                else
                {
                    topics.Add(parent);
                    rank = found[parent].Rank;
                    if (lead == "") lead = found[parent].Text;
                }
                // Bruchstück („den Platz wechseln“), kein kleingeschriebener Dateiname
                bool piece = item && lead == "" && char.IsLower(text[0]) && !Ending.IsMatch(text) && !Regex.IsMatch(raw, @"^\W*`|^[\w-]*[./_\\]");
                bool pointing = (item || found.Count > 0 && !OfficeCaveat.In(text)) && (Pointing.IsMatch(text) || (headed || listed) && text.StartsWith("Es "));
                bool label = item && lead == "" && Regex.IsMatch(raw, @"^(\*\*|__)[^*_]+(\*\*|__):?$") && text.Split(' ').Length < 4 && !Whole(text) && !Ending.IsMatch(text);   // „- **Viele Räume**“: nur ein Stichwort
                if (piece || pointing || label || text.EndsWith("?") || Offer.IsMatch(text) || Later.IsMatch(lead)) rank = WeakRank;
                foreach (var s in item ? new[] { text } : Clauses(text)) found.Add((rank, lead, s));
            }
            void Flush()
            {
                bool asked = false;
                foreach (var s in Sentences(block.ToString()))
                {
                    if (s.EndsWith("?")) asked = true;   // danach kommt höchstens die Antwort darauf
                    var bare = Clean(s.Length > 1000 ? s.Substring(0, 1000) : s);
                    if (bare.EndsWith(":") && (Opener.IsMatch(bare) || !Whole(bare.TrimEnd(':', ' ')))) continue;
                    Say(s, later || asked ? WeakRank : headed || listed ? ProseRank : found.Count > 0 && OfficeCaveat.In(bare) ? CaveatRank : OpeningRank, false);
                }
                block.Clear();
            }

            foreach (var raw in (answer ?? "").Replace("\r", "").Split('\n').Take(600))
            {
                var t = raw.Trim();
                if (t.StartsWith("```") || t.StartsWith("~~~")) { code = !code; Flush(); continue; }
                if (code) continue;
                if (t == "") { Flush(); continue; }
                if (t.StartsWith("|") || Regex.Matches(t, @" \| ").Count > 1 || Regex.IsMatch(t, @"^[\s|:+=*_-]{3,}$")) { Flush(); continue; }   // Tabelle, Trennlinie
                t = t.TrimStart('>', ' ');
                bool wholeBold = Regex.IsMatch(t, @"^(\*\*|__)[^*]+(\*\*|__):?$"), sentence = wholeBold && Regex.IsMatch(t, @"[.!]\W*$");
                if (t.StartsWith("#") || wholeBold && !sentence)   // Überschrift
                {
                    Flush();
                    var h = Clean(t.TrimStart('#', ' ')).TrimEnd(':', ' ');
                    later = Later.IsMatch(h);
                    offer = Offer.IsMatch(h);
                    headed = true;
                    if (!later && !offer) headings.Add(h);
                    continue;
                }
                var m = Regex.Match(t, @"^(?:[-*•+–]|\d{1,2}[.)])\s+(?:\[[ xX]\]\s+)?(.+)$");
                if (m.Success || t.StartsWith("**") && !sentence)
                {
                    Flush();
                    if (!m.Success) offer = false;   // neuer Absatz mit fettem Anfang
                    Say(m.Success ? m.Groups[1].Value : t, later || offer ? WeakRank : headed ? ListRank : FirstListRank, true, m.Success && raw.Length - raw.TrimStart().Length > 1);
                    listed = true;
                }
                else
                {
                    if (t.EndsWith(":")) { later = Later.IsMatch(t); offer = Offer.IsMatch(Clean(t).TrimEnd(':', ' ')); }   // „Noch offen:“ vor einer Aufzählung
                    if (block.Length > 0) block.Append(' ');
                    block.Append(t);
                }
            }
            Flush();

            bool list = found.Any(f => f.Rank == FirstListRank);   // dann sind dessen Punkte wichtiger als weitere Sätze davor
            var usable = Enumerable.Range(0, found.Count).Where(i => found[i].Rank < WeakRank && !topics.Contains(i) && Useful(found[i].Text)).Take(60).ToList();
            var others = usable.Where(i => !(list && found[i].Rank == OpeningRank)).OrderBy(i => found[i].Rank).ToList();
            List<string> Choose(int first, int lines)   // first = welcher Fund das Ergebnis ist, lines = so viel Platz bekommt es
            {
                var chosen = new List<(int At, string Text)>();
                int left = AllLines;
                void Add(int at, int room)
                {
                    var s = Fit(found[at].Lead, found[at].Text, room);
                    if (s == null || chosen.Any(c => c.Text.Contains(s, StringComparison.OrdinalIgnoreCase) || s.Contains(c.Text, StringComparison.OrdinalIgnoreCase))) return;
                    chosen.Add((at, s));
                    left -= Lines(s);
                }
                Add(first, lines);
                foreach (int i in others) if (i != first && chosen.Count > 0 && chosen.Count < max && left > 0) Add(i, left);
                return chosen.OrderBy(c => c.At).Select(c => c.Text).ToList();
            }
            foreach (int i in usable)
            {
                var both = Choose(i, AllLines / 2);   // kurz genug für einen zweiten Punkt, sonst darf das Ergebnis alles haben
                if (both.Count < 2) both = Choose(i, AllLines);
                if (both.Count > 0) return both;
            }

            // Notlösungen: einen langen Satz kürzen, dann Fragen und Offenes, dann Überschriften
            foreach (var f in found.OrderBy(f => f.Rank == WeakRank)) if (Useful(f.Text)) return new List<string> { Fit(f.Lead, f.Text, AllLines) ?? Shrink(f.Text) };
            foreach (var h in headings) if (Useful(h)) return new List<string> { Shrink(h) };
            return new List<string> { Finished };
        }

        static bool Useful(string s) => s.Length >= 8 && s.Any(char.IsLetter) && !Filler.IsMatch(s);

        /// <summary>Teilt in Sätze, ohne bei „z. B.“, „3. Mai“ oder „preise.html“ zu trennen.</summary>
        static IEnumerable<string> Sentences(string text)
        {
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '.' && text[i] != '!' && text[i] != '?') continue;
                if (i + 1 < text.Length && !char.IsWhiteSpace(text[i + 1]) && text[i + 1] != '*') continue;
                if (text[i] == '.')
                {
                    int w = i;
                    while (w > start && char.IsLetterOrDigit(text[w - 1])) w--;
                    var word = text.Substring(w, i - w);
                    if (word.Length == 1 && char.IsLetter(word[0]) || word.Length is > 0 and < 3 && word.All(char.IsDigit) || Regex.IsMatch(word, "^(bzw|ca|usw|etc|Nr|evtl|ggf|inkl|Std|Min|vgl|bspw|Dr|St|max|min)$")) continue;
                }
                var s = text.Substring(start, i + 1 - start).Trim(' ', '*', '_');
                if (s != "") yield return s;
                start = i + 1;
            }
            var rest = text.Substring(start).Trim(' ', '*', '_');
            if (rest != "") yield return rest;
        }

        /// <summary>Macht aus Markdown ein Stichwort („Räume: …“, oft leer) und die erste Aussage dahinter. item = Zeile einer Aufzählung.</summary>
        static (string Lead, string Text) Read(string text, bool item)
        {
            text = text.Trim();
            if (text.Length > 1000) text = text.Substring(0, 1000);
            string lead = "", rest = text;
            var bold = Regex.Match(text, @"^(?:\*\*|__)(.+?)(?:\*\*|__)\s*[:–—-]?\s*(.*)$");
            var plain = Regex.Match(text, @"^([^\s:]+(?: [^\s:]+){0,2}): +(.+)$");   // „Räume: …“ ohne fett
            if (bold.Success && item || plain.Success)
            {
                var m = bold.Success && item ? bold : plain;
                lead = Clean(m.Groups[1].Value).TrimEnd(':', '.', '!', ' ', '–', '-');
                rest = m.Groups[2].Value;
            }
            if (Regex.IsMatch(lead, "^(fertig|erledigt|done|ergebnis|result|kurz|kurz gesagt|kurzfassung|in short|zusammenfassung|summary)$", RegexOptions.IgnoreCase)) lead = "";
            rest = Clean(item ? Sentences(rest).FirstOrDefault() ?? "" : rest).TrimEnd('.', '!', ':', ';', ',', ' ');
            return rest == "" || Whole(lead) ? ("", lead == "" ? rest : lead) : (lead, rest);   // „Preise aktualisiert: …“ sagt schon alles
        }

        /// <summary>Ganze Aussage: mit Verb („Tests laufen durch“) oder am Ende fertig („Bilder verkleinert“), und nichts hängt in der Luft.</summary>
        static bool Whole(string s)
        {
            int cut = s.LastIndexOf(' ');
            if (cut < 1 || Dangling.IsMatch(s) || !Balanced(s)) return false;
            if (Ending.IsMatch(s)) return true;
            if (Bracket.IsMatch(s)) return Regex.IsMatch(s, @" \p{Ll}{3,}(en|t)$") && !Bracket.IsMatch(s.Substring(cut));
            return Verb(char.ToLower(s[0]) + s.Substring(1, cut - 1)) || Verb(s) && !Regex.IsMatch(s, " (ist|sind|war|waren)$");
        }

        static bool Verb(string s) => VerbDe.IsMatch(s) || VerbEn.IsMatch(s) || VerbNew.IsMatch(s) && !English.IsMatch(s);

        /// <summary>„Die Seite ist fertig, und die Bilder sind kleiner“ sind zwei Aussagen.</summary>
        static IEnumerable<string> Clauses(string s)
        {
            if (!Condition.IsMatch(s))
                foreach (Match m in Regex.Matches(s, "(?:, (?:und|and)|;) "))
                {
                    string a = s.Substring(0, m.Index), b = s.Substring(m.Index + m.Length);
                    if (!Whole(a) || !Whole(b) || Content.IsMatch(b)) continue;
                    yield return a;
                    foreach (var c in Clauses(char.ToUpper(b[0]) + b.Substring(1))) yield return c;
                    yield break;
                }
            yield return s;
        }

        /// <summary>Die längste Fassung, die in so viele Zeilen passt und noch eine ganze Aussage ist. null = keine.</summary>
        static string Fit(string lead, string text, int lines)
        {
            var shorter = Shorter(text).Where(Useful).ToList();
            if (lead != "" && shorter.Find(s => Lines(lead + ": " + s) <= lines) is string both) return lead + ": " + both;
            if (lead != "" && !(Alone.IsMatch(text) && Whole(text))) return null;   // ohne das Stichwort nicht zu verstehen
            return shorter.Find(s => Lines(s) <= lines);
        }

        /// <summary>Immer kürzere Fassungen: ganz, ohne Klammern, dann bis zu einer Stelle, hinter der nichts Wesentliches fehlt.</summary>
        static IEnumerable<string> Shorter(string s)
        {
            yield return s;
            var p = Regex.Replace(s, @" \([^()]*\)", m => Limit.IsMatch(m.Value) ? m.Value : "");
            if (p != s) yield return p;
            var q = Regex.Replace(p, @"(?<=\w) (dafür|davon|dabei|übrigens|außerdem)(?= \w)(?! ab\b)", "");   // zeigt auf den Satz davor, den hier niemand sieht
            if (q != p) yield return p = q;
            if (Condition.IsMatch(p)) yield break;
            foreach (Match m in Regex.Matches(p, " [–—] |; |, | (?:und|and) ").Reverse())
            {
                string a = p.Substring(0, m.Index), b = p.Substring(m.Index + m.Length);
                if (a.Length < 12 || b == "" || !Whole(a) || m.Value == ", " && Verb(b.Split(' ')[0])) continue;   // „Startet der PC neu, bleibt …“
                bool ok = !Limit.IsMatch(b);
                if (m.Value == ", ") ok = Because.IsMatch(b) || ok && !Content.IsMatch(b) && (Extra.IsMatch(b) || Whole(b));
                else if (m.Value.EndsWith("d ")) ok &= Ending.IsMatch(a) || VerbEn.IsMatch(b.Split(' ')[0]);
                if (!ok) continue;
                yield return a;
                if (Middle(a) is string c) yield return c;
            }
            if (Middle(p) is string d) yield return d;
        }

        /// <summary>„Ich habe die Preise in der Datei … für alle Länder neu berechnet“ → „Ich habe die Preise … neu berechnet“. null = geht nicht.</summary>
        static string Middle(string s)
        {
            var m = Regex.Match(s, @"^(.{8,60}? \p{Lu}[\w.-]+)( (?:in|im|für|mit|auf|aus|bei|von|vom|an|am|nach|unter|zum|zur) .+?)((?: (?:neu|wieder|komplett|ganz))? \p{Ll}+)$");
            if (!m.Success || !Bracket.IsMatch(m.Groups[1].Value) || !Ending.IsMatch(s) || Limit.IsMatch(m.Groups[2].Value)) return null;
            return m.Groups[2].Value.Split(' ').Any(w => Ending.IsMatch(w)) ? null : m.Groups[1].Value + " …" + m.Groups[3].Value;   // sonst steckt dazwischen noch ein Satz
        }

        static int Lines(string s) => s.Length > 300 ? 99 : PixFont.Wrap(PixFont.Clean(s), LineWidth).Count;

        /// <summary>Notfall: am Wortende mit „…“ kürzen, bis es auf die Karte passt.</summary>
        static string Shrink(string s)
        {
            for (int max = 96; ; max -= 6) { var c = Cut(s, max); if (max < 30 || Lines(c) <= AllLines) return c; }
        }

        static bool Balanced(string s) => s.Count(c => c == '(') == s.Count(c => c == ')') && s.Count(c => c == '„') == s.Count(c => c == '“');

        /// <summary>Entfernt Markdown, Links, HTML, Emojis und alles, was wie ein Schlüssel aussieht; aus Pfaden wird der Dateiname.</summary>
        static string Clean(string s)
        {
            s = Regex.Replace(s ?? "", @"!\[[^\]]*\]\([^)]*\)", "");
            s = Regex.Replace(s, @"\[([^\]]+)\]\([^)]*\)", "$1");
            s = Regex.Replace(s, @"\[\^?\d+\]", "");
            s = Regex.Replace(s, @"<?(https?://|www\.)[^\s>)]+>?", "");
            s = Regex.Replace(s, @"</?(br|b|i|em|strong|code|kbd|sub|sup|p|div|span|a|details|summary|img|u)\b[^>]*>", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\\([*_`#\[\]])", "$1");
            s = Regex.Replace(s, @"(\*\*|~~|`+)", "");
            s = Regex.Replace(s, @"(?<![\w*])[*_]([^*_\s][^*_]*)[*_](?![\w*])", "$1");
            s = Regex.Replace(s, @"(?<![\w/\\])(?:[A-Za-z]:|\.{1,2}|~)?(?:[\w.-]*[\\/]){2,}([\w.-]+)", "$1");   // Pfad → Dateiname
            s = Regex.Replace(s, @"\b(sk|pk|ghp|gho|github_pat|xox[a-z]|AKIA|eyJ)[-_A-Za-z0-9]{10,}\S*|\b(?=\w*[a-z])(?=\w*[A-Z])(?=\w*\d)\w{24,}\b", "•••");
            var b = new StringBuilder();
            foreach (var r in s.EnumerateRunes())
            {
                int v = r.Value;
                if (v >= 0x1F000 || v >= 0x2600 && v <= 0x27BF || v >= 0x2B00 && v <= 0x2BFF || v >= 0x2300 && v <= 0x23FF || v == 0xFE0F || v == 0x200D || v == 0x20E3) continue;   // Emojis
                b.Append(r.ToString());
            }
            s = Regex.Replace(b.ToString().Replace("()", "").Replace("„“", ""), @"\s+", " ");
            return Regex.Replace(s, @" ([.,;:!?)])", "$1").Trim();
        }

        /// <summary>Kürzt am Wortende mit „…“, ohne eine offene Klammer oder ein offenes Anführungszeichen stehen zu lassen.</summary>
        static string Cut(string s, int max)
        {
            s ??= "";
            if (s.Length <= max) return s;
            var t = s.Substring(0, max - 1);
            if (!char.IsWhiteSpace(s[max - 1]))
            {
                int k = t.LastIndexOf(' ');
                if (k > max / 2) t = t.Substring(0, k);
                else if (char.IsHighSurrogate(t[t.Length - 1])) t = t.Substring(0, t.Length - 1);
            }
            foreach (var (open, close) in new[] { ('(', ')'), ('„', '“') })
            {
                int o = t.LastIndexOf(open);
                if (o > max / 3 && t.IndexOf(close, o) < 0) t = t.Substring(0, o);
            }
            return t.TrimEnd(' ', ',', ';', ':', '.', '–', '-', '(', '„') + "…";
        }
    }
}
