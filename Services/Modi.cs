using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Serialization;

namespace DynamicIsland
{
    /// <summary>
    /// Ein Modus wie am iPhone: was durchkommt, wie die AirPods klingen, wie die Insel aussieht und wann er von selbst beginnt.
    /// Farbe als Text und Symbol als Schlüssel, damit auch Linux und macOS die Einstellungen lesen können.
    /// </summary>
    public sealed class IslandMode
    {
        public string Key { get; set; } = "";
        public string Name { get; set; } = "";
        /// <summary>Schlüssel aus ModeRules.Icons.</summary>
        public string Icon { get; set; } = "stern";
        public string Color { get; set; } = "#7D7AFF";
        /// <summary>Zurückgehaltene Hinweis-Arten (IslandWindow.AlertCategories).</summary>
        public List<string> Hold { get; set; } = new List<string>();
        /// <summary>Anrufe: all, people (nur die Personen) oder none.</summary>
        public string Calls { get; set; } = "all";
        /// <summary>Claude wartet auf dich und CI-Ergebnisse kommen durch.</summary>
        public bool Urgent { get; set; } = true;
        /// <summary>Kommen immer durch. Die Namen liegen getrennt in Settings.ModePeople, damit sie nie in einer Sicherung landen.</summary>
        [JsonIgnore] public List<string> People { get; set; } = new List<string>();
        /// <summary>Apps, die immer durchkommen.</summary>
        public List<string> Apps { get; set; } = new List<string>();
        /// <summary>Apps, die immer warten – auch wenn Nachrichten sonst durchkommen.</summary>
        public List<string> HoldApps { get; set; } = new List<string>();
        /// <summary>Dauer beim Einschalten von Hand; 0 = bis du ihn beendest.</summary>
        public int Minutes { get; set; }
        /// <summary>AirPods beim Start: "" (nichts ändern), anc, transparency, adaptive oder off.</summary>
        public string AirPods { get; set; } = "";
        /// <summary>Seite beim Antippen der Insel ("" = wie sonst).</summary>
        public string FirstPage { get; set; } = "";
        public bool LightOff { get; set; }
        public bool RingsOff { get; set; }
        public bool CatsSleep { get; set; }
        public bool Dim { get; set; }
        public bool Hide { get; set; }

        // ---- von selbst starten, alles am Anfang aus ----
        public bool AutoTime { get; set; }
        public string From { get; set; } = "09:00";
        public string To { get; set; } = "17:00";
        /// <summary>1 = Montag … 7 = Sonntag; der Tag, an dem die Zeit beginnt.</summary>
        public List<int> Days { get; set; } = new List<int> { 1, 2, 3, 4, 5, 6, 7 };
        /// <summary>Samstag und Sonntag zusätzlich den ganzen Tag.</summary>
        public bool Weekend { get; set; }
        public bool AutoApps { get; set; }
        /// <summary>Programmnamen ohne .exe.</summary>
        public List<string> StartApps { get; set; } = new List<string>();
        public bool AutoCalendar { get; set; }
        /// <summary>Wörter im Titel eines laufenden Termins, mit Komma getrennt.</summary>
        public string Words { get; set; } = "";
        /// <summary>Bei Vollbild: "", game oder video.</summary>
        public string Full { get; set; } = "";
    }

    /// <summary>Ein Hinweis, so wie ihn ein Modus beurteilt.</summary>
    public sealed class ModeHint
    {
        public string Category = "other", App = "", Sender = "";
        public bool Call;
        /// <summary>Claude wartet auf dich, CI-Ergebnis.</summary>
        public bool Urgent;
        /// <summary>Kommt in jedem Modus durch: Timer-Ende, Akku fast leer, eigene Meldungen der Modi.</summary>
        public bool Always;
    }

    /// <summary>Was gerade los ist – danach startet ein Modus von selbst.</summary>
    public sealed class ModeContext
    {
        public DateTime Now;
        /// <summary>Programm vorne, ohne .exe.</summary>
        public string Exe;
        public bool Fullscreen;
        /// <summary>Titel der gerade laufenden Termine.</summary>
        public List<string> Events = new List<string>();
    }

    public static class ModeRules
    {
        public const int Max = 12;
        public static readonly string[] Kinds = { "message", "download", "github", "claude", "reminder", "device", "copy", "other" };
        public static readonly string[] Icons = { "mond", "tasche", "hut", "pad", "bett", "buch", "film", "haus", "stern", "herz", "note", "tasse" };
        public static readonly string[] Colors = { "#7D7AFF", "#0A84FF", "#64D2FF", "#30D158", "#FFD60A", "#FF9F0A", "#FF375F", "#BF5AF2" };
        static List<string> All => Kinds.ToList();
        static List<string> But(params string[] pass) => Kinds.Except(pass).ToList();
        static readonly StringComparison Ig = StringComparison.CurrentCultureIgnoreCase;

        public static List<IslandMode> Defaults() => new List<IslandMode>
        {
            new IslandMode { Key = "still", Name = "Nicht stören", Icon = "mond", Color = "#7D7AFF", Hold = All, Urgent = false, LightOff = true, From = "12:00", To = "13:00" },
            new IslandMode { Key = "arbeit", Name = "Arbeiten", Icon = "tasche", Color = "#0A84FF", Hold = new List<string> { "message", "download", "github" }, Apps = new List<string> { "Teams" }, Minutes = 25,
                AirPods = "anc", FirstPage = "calendar", CatsSleep = true, From = "09:00", To = "17:00", Days = new List<int> { 1, 2, 3, 4, 5 }, Words = "Meeting, Besprechung" },
            new IslandMode { Key = "lernen", Name = "Lernen", Icon = "hut", Color = "#FF9F0A", Hold = But("reminder"), Minutes = 50, AirPods = "anc", From = "15:00", To = "17:00", Days = new List<int> { 1, 2, 3, 4, 5 }, Words = "Lernen, Prüfung, Klausur" },
            new IslandMode { Key = "spiel", Name = "Spielen", Icon = "pad", Color = "#30D158", Hold = All, Apps = new List<string> { "Discord" }, AirPods = "adaptive", FirstPage = "system", From = "20:00", To = "23:00" },
            new IslandMode { Key = "schlaf", Name = "Schlafen", Icon = "bett", Color = "#64D2FF", Hold = All, Calls = "people", Urgent = false, LightOff = true, RingsOff = true, CatsSleep = true, Dim = true, From = "23:00", To = "07:00" },
            new IslandMode { Key = "lesen", Name = "Lesen", Icon = "buch", Color = "#FFD60A", Hold = All, Urgent = false, AirPods = "transparency", LightOff = true, RingsOff = true, CatsSleep = true, From = "21:00", To = "22:00" },
            new IslandMode { Key = "film", Name = "Film", Icon = "film", Color = "#FF375F", Hold = All, Calls = "none", Urgent = false, AirPods = "anc", LightOff = true, Hide = true, From = "20:15", To = "22:15" },
            new IslandMode { Key = "frei", Name = "Freizeit", Icon = "haus", Color = "#BF5AF2", Hold = new List<string> { "github" }, HoldApps = new List<string> { "Teams", "Outlook", "Slack" }, FirstPage = "player",
                From = "18:00", To = "23:00", Days = new List<int> { 1, 2, 3, 4, 5 }, Weekend = true },
        };

        public static bool Standard(string key) => Defaults().Any(m => m.Key == key);
        public static IslandMode Find(Settings s, string key) => s?.Modes?.FirstOrDefault(m => string.Equals(m.Key, key, StringComparison.OrdinalIgnoreCase) || string.Equals(m.Name, key, StringComparison.OrdinalIgnoreCase));

        /// <summary>Neuer eigener Modus mit freiem Schlüssel; null, wenn schon zwölf da sind.</summary>
        public static IslandMode Add(Settings s, string name = "Mein Modus")
        {
            if (s.Modes.Count >= Max) return null;
            int n = 1;
            while (Find(s, "eigen" + n) != null) n++;
            string title = name;
            for (int i = 2; s.Modes.Any(x => x.Name == title); i++) title = name + " " + i;
            var m = new IslandMode { Key = "eigen" + n, Name = title, Hold = new List<string> { "message", "download", "github" }, Icon = "stern", Color = Colors[s.Modes.Count % Colors.Length] };
            s.Modes.Add(m);
            Fix(s);
            return m;
        }

        public static void Remove(Settings s, IslandMode m)
        {
            if (m == null || Standard(m.Key)) return;
            s.Modes.Remove(m);
            s.ModePeople.Remove(m.Key);
        }

        /// <summary>Standard-Modus wieder wie ausgeliefert (die Personen bleiben).</summary>
        public static IslandMode Reset(Settings s, IslandMode m)
        {
            var d = Defaults().FirstOrDefault(x => x.Key == m?.Key);
            int i = s.Modes.IndexOf(m);
            if (d == null || i < 0) return m;
            s.Modes[i] = d;
            Fix(s);
            return d;
        }

        // ---------------- Laden und Übernehmen ----------------
        /// <summary>Kaputte oder fehlende Werte ersetzen, Personen anhängen. Nach dem Laden und nach dem Einspielen einer Sicherung.</summary>
        public static void Fix(Settings s)
        {
            s.Modes ??= Defaults();
            s.Modes.RemoveAll(m => m == null || string.IsNullOrWhiteSpace(m.Key));
            s.Modes = s.Modes.GroupBy(m => m.Key).Select(g => g.First()).ToList();
            foreach (var d in Defaults()) if (Find(s, d.Key) == null) s.Modes.Add(d);
            while (s.Modes.Count > Max && s.Modes.FindLastIndex(m => !Standard(m.Key)) is int last && last >= 0) s.Modes.RemoveAt(last);
            s.ModePeople ??= new Dictionary<string, List<string>>();
            foreach (var m in s.Modes)
            {
                if (string.IsNullOrWhiteSpace(m.Name)) m.Name = Defaults().FirstOrDefault(d => d.Key == m.Key)?.Name ?? "Modus";
                if (!Icons.Contains(m.Icon)) m.Icon = "stern";
                if (!ValidColor(m.Color)) m.Color = Colors[0];
                m.Hold = (m.Hold ?? new List<string>()).Where(k => Kinds.Contains(k)).Distinct().ToList();
                m.Apps ??= new List<string>();
                m.HoldApps ??= new List<string>();
                m.StartApps ??= new List<string>();
                m.Words ??= "";
                m.FirstPage ??= "";
                if (m.Calls is not ("all" or "people" or "none")) m.Calls = "all";
                if (m.AirPods is not ("" or "anc" or "transparency" or "adaptive" or "off")) m.AirPods = "";
                if (m.Full is not ("" or "game" or "video")) m.Full = "";
                if (Clock(m.From) == null) m.From = "09:00";
                if (Clock(m.To) == null) m.To = "17:00";
                m.Days = (m.Days ?? new List<int>()).Where(d => d >= 1 && d <= 7).Distinct().OrderBy(d => d).ToList();
                m.Minutes = Math.Max(0, Math.Min(24 * 60, m.Minutes));
                if (!s.ModePeople.TryGetValue(m.Key, out var who) || who == null) s.ModePeople[m.Key] = who = new List<string>();
                m.People = who;
            }
            if (Find(s, s.LastMode) == null) s.LastMode = "arbeit";
        }

        static bool ValidColor(string c) => c?.Length == 7 && c[0] == '#' && int.TryParse(c.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _);

        /// <summary>
        /// Einmal: der frühere Fokus wird zu „Arbeiten“, die App-Profile gehen in den Modi auf. Profile, die nie benutzt und nie geändert
        /// wurden, waren nur Vorschläge und fallen weg. Von selbst startet nur, was vorher schon von selbst galt.
        /// </summary>
        public static void Migrate(Settings s)
        {
            if (s.ModesVersion >= 1) return;
            s.Modes = Defaults();
            var work = s.Modes.First(m => m.Key == "arbeit");
            if (s.FocusHold != null) work.Hold = s.FocusHold.Where(k => Kinds.Contains(k)).Distinct().ToList();
            work.Minutes = Math.Max(0, s.FocusMinutes);
            var suggested = AppProfile.Defaults();
            foreach (var p in s.Profiles ?? new List<AppProfile>())
            {
                if (p == null || string.IsNullOrWhiteSpace(p.Name)) continue;
                bool on = s.ProfilesOn && p.On;
                var was = suggested.FirstOrDefault(d => d.Name == p.Name);
                bool touched = was == null || p.On || !Same(was.Apps, p.Apps) || !Same(was.Hold, p.Hold) || (was.FirstPage ?? "") != (p.FirstPage ?? "");
                if (!touched) continue;
                var m = p.Name == "Spielen" ? s.Modes.First(x => x.Key == "spiel") : s.Modes.Count < Max ? new IslandMode { Key = "profil" + s.Modes.Count, Name = p.Name.Trim(), Icon = "stern", Color = Colors[s.Modes.Count % Colors.Length] } : null;
                if (m == null) continue;
                if (!s.Modes.Contains(m)) s.Modes.Add(m);
                m.StartApps = (p.Apps ?? new List<string>()).Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()).ToList();
                m.AutoApps = on && m.StartApps.Count > 0;
                if (m.Key != "spiel" || p.Hold?.Count > 0) m.Hold = (p.Hold ?? new List<string>()).ToList();
                if (!string.IsNullOrEmpty(p.FirstPage)) m.FirstPage = p.FirstPage;
            }
            s.ModesVersion = 1;
            static bool Same(List<string> a, List<string> b) => (a ?? new List<string>()).SequenceEqual(b ?? new List<string>());
        }

        // ---------------- Was kommt durch? ----------------
        public static bool Holds(IslandMode m, ModeHint h)
        {
            if (m == null || h == null || h.Always) return false;
            bool known = IsPerson(m, h.Sender);
            // ohne eingetragene Personen klingelt lieber jeder, als dass ein Anruf untergeht
            if (h.Call) return m.Calls == "none" || m.Calls == "people" && m.People?.Count > 0 && !known;
            if (h.Urgent) return !m.Urgent;
            if (h.Category == "timer") return false;
            if (known || Names(m.Apps, h.App)) return false;
            return Names(m.HoldApps, h.App) || m.Hold?.Contains(h.Category) == true;
        }

        public static bool IsPerson(IslandMode m, string sender) => m?.People?.Any(p => HasWords(sender, p)) == true;

        static bool Names(List<string> list, string app) => !string.IsNullOrWhiteSpace(app) && list?.Any(a => !string.IsNullOrWhiteSpace(a) && app.IndexOf(a.Trim(), Ig) >= 0) == true;

        /// <summary>Steht der Name als ganze Wörter im Text? „Mia“ passt auf „Mia Beispiel“, nicht auf „Miami“.</summary>
        static bool HasWords(string text, string name)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(name)) return false;
            for (int i = text.IndexOf(name, Ig); i >= 0; i = i + 1 < text.Length ? text.IndexOf(name, i + 1, Ig) : -1)
                if ((i == 0 || !char.IsLetterOrDigit(text[i - 1])) && (i + name.Length >= text.Length || !char.IsLetterOrDigit(text[i + name.Length]))) return true;
            return false;
        }

        static readonly Dictionary<string, string> KindNames = new Dictionary<string, string>
        {
            ["message"] = "Nachrichten", ["reminder"] = "Termine", ["download"] = "Downloads", ["github"] = "GitHub", ["claude"] = "Claude", ["device"] = "Geräte", ["copy"] = "Kopieren", ["other"] = "Sonstiges",
        };

        /// <summary>Kurz in Worten, was durchkommt – aus den Einstellungen, nicht ausgedacht.</summary>
        public static string Through(IslandMode m)
        {
            var parts = new List<string>();
            if (m.Calls == "all" || m.Calls == "people" && !(m.People?.Count > 0)) parts.Add("Anrufe");
            else if (m.Calls == "people") parts.Add("Anrufe von " + Short(m.People));
            if (m.People?.Count > 0 && m.Calls != "people") parts.Add(Short(m.People));
            foreach (var k in new[] { "message", "reminder" }) if (!m.Hold.Contains(k)) parts.Add(KindNames[k]);
            if (m.Hold.Contains("message") || m.Apps.Count > 0 && m.Hold.Count == Kinds.Length) parts.AddRange(m.Apps.Take(2));
            if (m.Urgent) parts.Add("Claude-Fragen");
            var rest = Kinds.Where(k => k != "message" && k != "reminder" && !m.Hold.Contains(k)).ToList();
            if (rest.Count == 1) parts.Add(KindNames[rest[0]]);
            else if (rest.Count > 1) parts.Add("mehr");
            if (parts.Count == 0) return "nur Timer und Akku fast leer";
            return parts.Count == 1 ? "nur " + parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " und " + parts[parts.Count - 1];
            static string Short(List<string> p) => p.Count <= 2 ? string.Join(" und ", p) : p[0] + " +" + (p.Count - 1);
        }

        /// <summary>Kurz in Worten, was sich an der Insel ändert.</summary>
        public static string Look(IslandMode m, Func<string, string> pageName = null)
        {
            var parts = new List<string>();
            if (m.Hide) parts.Add("versteckt sich");
            if (m.Dim) parts.Add("gedimmt");
            if (!string.IsNullOrEmpty(m.FirstPage)) parts.Add((pageName?.Invoke(m.FirstPage) ?? m.FirstPage) + " zuerst");
            if (m.LightOff) parts.Add("kein Licht");
            if (m.RingsOff) parts.Add("keine Kreise");
            if (m.CatsSleep) parts.Add("Katzen schlafen");
            return parts.Count == 0 ? "wie immer" : string.Join(", ", parts.Take(3));
        }

        // ---------------- Von selbst starten ----------------
        /// <summary>„9:05“ → 9 h 5 min; null = keine Uhrzeit.</summary>
        public static TimeSpan? Clock(string t) => TimeSpan.TryParseExact(t?.Trim(), new[] { @"h\:mm", @"hh\:mm" }, CultureInfo.InvariantCulture, out var v) && v < TimeSpan.FromDays(1) ? v : null;

        static int DayOf(DateTime d) => d.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)d.DayOfWeek;

        /// <summary>Ende des laufenden Zeitfensters, auch über Mitternacht; null = gerade keins.</summary>
        public static DateTime? WindowEnd(IslandMode m, DateTime now)
        {
            if (m == null || !m.AutoTime) return null;
            DateTime? best = null;
            void Take(DateTime from, DateTime to) { if (now >= from && now < to && (best == null || to > best)) best = to; }
            if (Clock(m.From) is TimeSpan a && Clock(m.To) is TimeSpan b)
                for (int back = 0; back <= 1; back++)   // heute begonnen oder gestern Abend
                {
                    var day = now.Date.AddDays(-back);
                    if (m.Days.Contains(DayOf(day))) Take(day + a, b > a ? day + b : day.AddDays(1) + b);
                }
            if (m.Weekend && DayOf(now) >= 6) Take(now.Date, now.Date.AddDays(1));
            return best;
        }

        static readonly string[] VideoApps = { "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "vlc", "mpv", "mpc-hc", "mpc-hc64", "mpc-be64", "potplayermini64", "plex", "kodi", "netflix", "disneyplus", "applicationframehost", "video.ui", "microsoft.media.player", "wmplayer" };
        static readonly string[] WorkApps = { "powerpnt", "winword", "excel", "code", "devenv", "rider64", "idea64", "windowsterminal", "explorer", "teams", "ms-teams", "zoom", "mstsc", "vmconnect", "obs64", "photoshop", "acrobat", "dynamicisland" };
        static string Bare(string exe) { exe = (exe ?? "").Trim(); return exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? exe.Substring(0, exe.Length - 4) : exe; }

        /// <summary>Vollbild ist ein Video (Browser, Player), Arbeit (Präsentation, Editor …) oder sonst ein Spiel.</summary>
        public static string FullKind(string exe)
        {
            exe = Bare(exe).ToLowerInvariant();
            return exe == "" || WorkApps.Contains(exe) ? "" : VideoApps.Contains(exe) ? "video" : "game";
        }

        /// <summary>Warum ein Modus jetzt passt: app, full, calendar, time – oder null.</summary>
        public static string Why(IslandMode m, ModeContext c)
        {
            if (m.AutoApps && m.StartApps.Any(a => Bare(a).Length > 0 && string.Equals(Bare(a), Bare(c.Exe), StringComparison.OrdinalIgnoreCase))) return "app";
            if (m.Full != "" && c.Fullscreen && FullKind(c.Exe) == m.Full) return "full";
            if (m.AutoCalendar && m.Words.Split(',', ';').Any(w => w.Trim().Length > 0 && c.Events.Any(t => t?.IndexOf(w.Trim(), Ig) >= 0))) return "calendar";
            return WindowEnd(m, c.Now) != null ? "time" : null;
        }

        /// <summary>Der passende Modus: erst App und Vollbild, dann Termin, dann Uhrzeit; bei Gleichstand der obere in der Liste.</summary>
        public static (IslandMode mode, string why) Pick(IEnumerable<IslandMode> modes, ModeContext c)
        {
            (IslandMode, string) best = (null, null);
            int rank = 99;
            foreach (var m in modes ?? Enumerable.Empty<IslandMode>())
            {
                var why = Why(m, c);
                int r = why switch { "app" => 0, "full" => 0, "calendar" => 1, "time" => 2, _ => 99 };
                if (r < rank) { rank = r; best = (m, why); }
            }
            return best;
        }
    }

    /// <summary>
    /// Merkt sich, was von selbst lief: Von Hand geht vor. Beendest du einen Modus, startet er nicht gleich wieder – erst wenn sein
    /// Auslöser einmal vorbei war. Ein kurzer Blick in ein anderes Fenster beendet ihn auch nicht.
    /// </summary>
    public sealed class ModeAuto
    {
        /// <summary>Schlüssel des Modus, der gerade von selbst läuft.</summary>
        public string Running { get; private set; }
        string blocked, seen, reason;
        DateTime seenSince;

        /// <summary>Rückgabe: null = nichts tun, "" = beenden, sonst diesen Modus starten.</summary>
        public string Step(string fit, string why, bool byHand, DateTime now)
        {
            if (fit != seen) { seen = fit; seenSince = now; }
            double held = (now - seenSince).TotalSeconds;
            double leave = reason is "app" or "full" ? 20 : 3;   // Alt+Tab ist noch kein Ende
            if (blocked != null && fit != blocked && held >= leave) blocked = null;
            if (byHand) { Running = null; return null; }
            if (fit == Running) { if (fit != null) reason = why; return null; }
            if (fit == null) { if (Running == null || held < leave) return null; Running = null; return ""; }
            if (fit == blocked || held < 3) return null;
            Running = fit;
            reason = why;
            return fit;
        }

        /// <summary>Von Hand beendet: Dieser Modus bleibt aus, bis sein Auslöser vorbei ist.</summary>
        public void Stopped(string key) { if (key != null && (key == Running || key == seen)) blocked = key; Running = null; }
        public void Clear() { Running = null; blocked = null; seen = null; reason = null; }
    }
}
