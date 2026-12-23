using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Buchführung fürs Claude-Büro: Wer ist da, was tut er, wer braucht eine Erlaubnis, wer ist fertig?
    /// Gefüttert von den Hooks von Claude Code (<see cref="Handle"/>) und ergänzt aus den Verläufen (<see cref="Refresh"/>).
    /// Ohne Oberfläche. Alles bleibt im Arbeitsspeicher, nichts davon wird gespeichert oder protokolliert.
    /// Die Texte für Sprechblasen und Punkte stehen in BueroTexte.cs.
    /// </summary>
    public sealed partial class OfficeBook
    {
        /// <summary>So lange zählt ein Hook, der nach „Fertig“ oder „Weg“ eintrifft, als Nachzügler (Hooks überholen sich).</summary>
        const double Late = 4;
        /// <summary>So lange darf ein „Werkzeug startet“ hinter der Frage nach der Erlaubnis herhinken, ohne sie zu löschen.</summary>
        const double Overtaken = 2;
        const string Thinks = "Denkt nach …";
        public const string WaitsForYou = "Wartet auf deine Antwort";

        /// <summary>Ein Werkzeug, das gestartet, aber noch nicht fertig gemeldet ist.</summary>
        sealed class Call { public string Id, Tool, Sig, Question; public DateTime At; }

        /// <summary>Eine offene Frage nach der Erlaubnis. Loose = nur aus einer Meldung geschlossen, nicht sicher zugeordnet.</summary>
        sealed class Wish { public string ToolId = "", Tool = "", Sig = "", Text = ""; public DateTime At; public bool Loose; }

        /// <summary>Gestarteter Auftrag (Werkzeug „Agent“), zu dem der Subagent noch nicht bekannt ist.</summary>
        sealed class Launch { public string ToolId, Kind, Name; public DateTime At; }

        class Member
        {
            public readonly OfficePerson P = new OfficePerson();
            /// <summary>Letztes Lebenszeichen, letzter Werkzeug-Start, letztes Werkzeug-Ende.</summary>
            public DateTime Sign, LastPre, LastPost;
            public readonly List<Call> Open = new List<Call>();
            public readonly List<string> Closed = new List<string>();
            public readonly List<Wish> Wishes = new List<Wish>();
            /// <summary>Name ohne Nummer; die Nummer unterscheidet Gleichnamige.</summary>
            public string Base = "";
            public int Nr = 1;
        }

        sealed class Worker : Member
        {
            public string AgentId = "", ToolId = "";
            public DateTime Started, MetaTime;
        }

        sealed class Chat : Member
        {
            public string Transcript = "", Title = "", PromptId = "";
            public int TitleRank = -1;
            public DateTime PromptAt, DoneAt, RestAt;
            public bool NeedStart, NeedAnswer, SawProcess;
            public readonly List<Worker> Workers = new List<Worker>();
            public readonly List<Launch> Launches = new List<Launch>();
            public readonly HashSet<string> Helped = new HashSet<string>();
            // nur von Refresh benutzt: wie weit der Verlauf gelesen ist
            public string ReadPath = "";
            public long ReadTo;
            public readonly HashSet<string> MetaSeen = new HashSet<string>();

            public bool Finished => P.State == OfficeState.Queued || P.State == OfficeState.Resting;
        }

        readonly object gate = new object(), reading = new object();
        readonly List<Chat> chats = new List<Chat>();
        /// <summary>Wer kürzlich gegangen ist: Nachzügler dürfen ihn nicht zurückholen.</summary>
        readonly Dictionary<string, DateTime> left = new Dictionary<string, DateTime>();
        readonly Dictionary<string, (DateTime At, bool Started)> ended = new Dictionary<string, (DateTime, bool)>();
        DateTime clock = DateTime.MinValue;
        int version, shown = new HashCode().ToHashCode();

        /// <summary>Läuft auf diesem PC ein Claude? Für Prüfungen austauschbar.</summary>
        public Func<bool> ClaudeRuns { get; set; } = ProcessRuns;

        /// <summary>Erhöht sich bei jeder sichtbaren Änderung.</summary>
        public int Version => Volatile.Read(ref version);

        // =====================================================================
        //  Abfragen
        // =====================================================================

        /// <summary>Aktueller Stand als Kopien: Chats in der Reihenfolge ihres Erscheinens, danach die Subagents.</summary>
        public List<OfficePerson> People(DateTime now)
        {
            lock (gate)
            {
                Clock(now);
                GoHome(now);
                Changed();
                return chats.Select(c => Copy(c.P)).Concat(chats.SelectMany(c => c.Workers).Select(w => Copy(w.P))).ToList();
            }
        }

        static OfficePerson Copy(OfficePerson p) => new OfficePerson
        {
            Id = p.Id, BossId = p.BossId, Name = p.Name, Project = p.Project, Act = p.Act, Ask = p.Ask, State = p.State, Since = p.Since, Took = p.Took,
            Done = new List<string>(p.Done), Helpers = p.Helpers, Prompt = p.Prompt, Cwd = p.Cwd, Demo = p.Demo
        };

        /// <summary>Arbeitet der Chat gerade oder fragt er nach einer Erlaubnis?</summary>
        public bool Busy(string id) { lock (gate) return Find(id) is Chat c && !c.Finished; }

        /// <summary>Wartet der Chat auf eine Erlaubnis? Mit helpers zählt auch, wenn einer seiner Subagents fragt.</summary>
        public bool Asks(string id, bool helpers = true)
        {
            lock (gate) return Find(id) is Chat c && (c.P.State == OfficeState.Asking || helpers && c.Workers.Any(w => w.P.State == OfficeState.Asking));
        }

        /// <summary>Ordner, in dem der Chat arbeitet ("" = unbekannt).</summary>
        public string Folder(string id) { lock (gate) return Find(id)?.P.Cwd ?? ""; }

        // =====================================================================
        //  Von außen
        // =====================================================================

        /// <summary>Der Chat hat präsentiert: Pause am Tisch.</summary>
        public void Seen(string id)
        {
            lock (gate)
            {
                if (Find(id) is Chat c && c.P.State == OfficeState.Queued) { c.P.State = OfficeState.Resting; c.RestAt = clock == DateTime.MinValue ? DateTime.Now : clock; }
                Changed();
            }
        }

        /// <summary>Chat samt Subagents entfernen (Abbruch mit Esc, Sitzung weg). Bei der Id eines Subagents geht nur dieser.</summary>
        public void Gone(string id)
        {
            lock (gate)
            {
                var at = clock == DateTime.MinValue ? DateTime.Now : clock;
                if (Find(id) is Chat c) Leave(c, at);
                else foreach (var b in chats) if (FindWorker(b, id) is Worker w) { Dismiss(b, w, at); break; }
                Changed();
            }
        }

        public void Clear()
        {
            lock (gate) { chats.Clear(); left.Clear(); ended.Clear(); Changed(); }
        }

        // =====================================================================
        //  Hooks
        // =====================================================================

        /// <summary>Verarbeitet ein Hook-Ereignis von Claude Code.</summary>
        public void Handle(JsonNode hook, DateTime now)
        {
            if (!(hook is JsonObject j)) return;
            lock (gate)
            {
                Clock(now);
                try { Take(j, now); }
                finally { Changed(); }
            }
        }

        void Take(JsonObject j, DateTime now)
        {
            string ev = Str(j, "hook_event_name"), sid = Str(j, "session_id"), agent = Key(Str(j, "agent_id"));
            if (sid == "") sid = "claude";
            bool away = left.TryGetValue(sid, out var leftAt);
            if (away && ev != "UserPromptSubmit" && (now - leftAt).TotalSeconds < Late) return;   // Nachzügler nach Esc oder Sitzungsende
            var chat = Find(sid);
            if (agent != "") { FromHelper(ev, agent, chat, sid, away, j, now); return; }

            if (chat != null)
            {
                chat.Sign = now;
                if (Str(j, "transcript_path") is string t && t != "") chat.Transcript = t;
                if (chat.P.Cwd == "") Place(chat, Str(j, "cwd"));
            }

            switch (ev)
            {
                case "UserPromptSubmit":
                    chat ??= Enter(sid, j, now);
                    Message(chat, j, now);
                    break;

                case "PreToolUse":
                    // „Werkzeug startet“ kann „Fertig“ überholen: direkt danach ignorieren. Später arbeitet Claude ohne neue Nachricht weiter.
                    if (chat != null && chat.Finished && (now - chat.DoneAt).TotalSeconds < Late) break;
                    if (chat == null) { chat = Enter(sid, j, now); chat.NeedStart = true; }
                    else if (chat.Finished) Resume(chat, now);
                    Begin(chat, chat, j, now);
                    break;

                case "PostToolUse":
                case "PostToolUseFailure":
                    if (chat != null) Finish(chat, chat, j, now);
                    break;

                case "PermissionRequest":
                    if (Str(j, "permission_mode") == "dontAsk") break;   // fragt dich nie, lehnt von selbst ab
                    if (chat == null) { chat = Enter(sid, j, now); chat.NeedStart = true; }
                    else if (chat.Finished) Resume(chat, now);
                    Request(chat, j, now);
                    break;

                case "Notification":
                    Notice(chat, sid, j, now);
                    break;

                case "PreCompact":
                    if (chat != null && chat.P.State == OfficeState.Working) { chat.P.Act = "Fasst das Gespräch zusammen"; chat.LastPre = now; }
                    break;

                case "Stop":
                    if (chat != null) Stop(chat, j, now);
                    break;

                case "SessionEnd":
                    if (chat == null) { left[sid] = now; break; }
                    // Die Claude-App beendet Sitzungen, die gerade nichts tun. Wer noch ansteht, wartet trotzdem auf dich.
                    if (chat.P.State == OfficeState.Queued && Str(j, "reason") == "other")
                        foreach (var w in chat.Workers.ToList()) Dismiss(chat, w, now);
                    else Leave(chat, now);
                    break;
            }
        }

        /// <summary>Ereignis aus einem Subagent (Hooks tragen dann agent_id). Der Chat selbst bleibt, wie er ist.</summary>
        void FromHelper(string ev, string agent, Chat chat, string sid, bool away, JsonObject j, DateTime now)
        {
            string kind = Str(j, "agent_type");
            var w = chat == null ? null : FindWorker(chat, agent);
            bool was = ended.TryGetValue(agent, out var end);
            if (chat != null) chat.Sign = now;

            if (ev == "SubagentStop" || ev == "Stop")
            {
                if (w != null) Dismiss(chat, w, now);
                else if (!was) ended[agent] = (now, false);
                return;
            }
            if (w == null)
            {
                // Schon fertig: Nachzügler ignorieren. Ein neuer Start nach einem bekannten Start ist eine Fortsetzung.
                if (was && (now - end.At).TotalSeconds < Late && !(ev == "SubagentStart" && end.Started)) return;
                if (ev != "SubagentStart" && ev != "PreToolUse" && ev != "PermissionRequest") return;
                // Interne Helfer von Claude Code (z. B. Vorschläge) haben keinen Namen und kein Auftrag gehört zu ihnen
                if (kind == "" && (chat == null || chat.Launches.Count == 0)) return;
                if (chat == null)
                {
                    chat = Enter(sid, j, now, helper: true);
                    if (away) { chat.P.State = OfficeState.Resting; chat.P.Act = "Fertig"; chat.RestAt = now; }   // abgebrochen, der Subagent läuft aber noch
                    else { chat.NeedStart = true; chat.P.Act = "Wartet auf Helfer"; }
                }
                w = Hire(chat, agent, kind, now);
            }
            w.Sign = now;
            // Frage nur aus einer Meldung geschlossen und dem Chat zugeschrieben: Geht es beim Subagent weiter, war er wohl gemeint
            if (ev != "Notification" && ev != "PermissionRequest" && chat.P.State == OfficeState.Asking && chat.Wishes.All(x => x.Loose)) Settle(chat);

            switch (ev)
            {
                case "SubagentStart": w.Started = now; break;
                case "PreToolUse": Begin(chat, w, j, now); break;
                case "PostToolUse":
                case "PostToolUseFailure": Finish(chat, w, j, now); break;
                case "PermissionRequest": if (Str(j, "permission_mode") != "dontAsk") Request(w, j, now); break;
                case "Notification": Notice(chat, sid, j, now, w); break;
                case "PreCompact": if (w.P.State == OfficeState.Working) { w.P.Act = "Fasst das Gespräch zusammen"; w.LastPre = now; } break;
            }
        }

        Chat Enter(string sid, JsonObject j, DateTime now, bool helper = false)
        {
            left.Remove(sid);
            var c = new Chat { Sign = now, LastPre = now, PromptAt = now };
            c.P.Id = sid; c.P.Since = now; c.P.State = OfficeState.Working; c.P.Act = Thinks;
            chats.Add(c);
            var t = Str(j, "transcript_path");
            if (!helper || !t.Contains("subagents")) c.Transcript = t;
            Place(c, Str(j, "cwd"));
            return c;
        }

        /// <summary>Neue Nachricht an den Chat. Auch ein fertiger Hintergrund-Subagent meldet sich so zurück.</summary>
        void Message(Chat c, JsonObject j, DateTime now)
        {
            string raw = Str(j, "prompt"), title = Str(j, "session_title");
            if (title != "") SetTitle(c, title, 3);
            c.PromptId = Str(j, "prompt_id");
            c.PromptAt = now;
            c.Open.Clear();
            if (IsReport(raw))
            {
                // Bericht eines Subagents: gehört zur selben Aufgabe, deine Nachricht und die Zahl der Helfer bleiben stehen
                foreach (var id in ReportIds(raw)) if (FindWorker(c, Key(id)) is Worker w) Dismiss(c, w, now);
                if (c.P.State == OfficeState.Resting) c.P.Since = now;
            }
            else
            {
                Place(c, Str(j, "cwd"));
                c.P.Since = now;
                c.P.Prompt = CleanPrompt(raw);
                Recount(c);
            }
            c.NeedStart = false;
            BackToWork(c);
            c.P.Act = Thinks;
            c.LastPre = now;
        }

        /// <summary>Ein fertiger Chat arbeitet ohne neue Nachricht weiter (z. B. Fortsetzung in der Claude-App).</summary>
        void Resume(Chat c, DateTime now)
        {
            c.P.Since = now;
            c.NeedStart = true;
            Recount(c);
            BackToWork(c);
        }

        static void BackToWork(Chat c)
        {
            Settle(c);
            c.P.Took = TimeSpan.Zero;
            c.P.Done = new List<string>();
            c.NeedAnswer = false;
        }

        /// <summary>Neue Aufgabe: Es zählen nur noch die Subagents, die gerade laufen.</summary>
        static void Recount(Chat c)
        {
            c.Helped.Clear();
            foreach (var w in c.Workers) c.Helped.Add(w.P.Id);
            c.P.Helpers = c.Helped.Count;
        }

        void Stop(Chat c, JsonObject j, DateTime now)
        {
            // „Fertig“ der vorigen Aufgabe kam erst nach deiner neuen Nachricht an
            string pid = Str(j, "prompt_id");
            if (pid != "" && c.PromptId != "" && pid != c.PromptId && !c.Finished && (now - c.PromptAt).TotalSeconds < 5) return;

            // Laufende Hintergrund-Aufgaben stehen im Ereignis: Wer dort fehlt, ist schon fertig
            if (j["background_tasks"] is JsonArray tasks)
            {
                var ids = tasks.OfType<JsonObject>().Where(t => Str(t, "type") != "shell").Select(t => Key(Str(t, "id"))).ToHashSet();
                if (ids.Count == 0 || c.Workers.Any(w => ids.Contains(w.AgentId)))
                    foreach (var w in c.Workers.Where(w => !ids.Contains(w.AgentId)).ToList()) Dismiss(c, w, now);
            }
            Done(c, now, Points(Str(j, "last_assistant_message")));
            c.NeedAnswer = !j.ContainsKey("last_assistant_message");   // ältere Fassungen: Antwort aus dem Verlauf nachholen
        }

        static void Done(Chat c, DateTime now, List<string> points)
        {
            if (!c.Finished) c.P.Took = now > c.P.Since ? now - c.P.Since : TimeSpan.Zero;
            c.Open.Clear(); c.Launches.Clear(); c.Wishes.Clear();
            c.P.Ask = "";
            c.P.State = OfficeState.Queued;
            c.P.Act = "Fertig";
            c.P.Done = points;
            c.DoneAt = now;
            c.NeedStart = false;
        }

        // ---------------- Werkzeuge ----------------

        void Begin(Chat c, Member m, JsonObject j, DateTime now)
        {
            string tool = Str(j, "tool_name"), id = Str(j, "tool_use_id");
            var input = j["tool_input"];
            string sig = Sig(tool, input);
            bool over = id != "" && m.Closed.Remove(id);   // „fertig“ war schneller als „startet“
            m.Open.RemoveAll(x => (now - x.At).TotalSeconds > 15);   // Neues beginnt erst, wenn alles Alte fertig ist: Dessen Ende wurde nicht gemeldet
            if (!over) m.Open.Add(new Call { Id = id, Tool = tool, Sig = sig, Question = Question(tool, input), At = now });
            m.LastPre = now;
            if (over) m.LastPost = now;
            m.P.Act = Doing(tool, input);
            if (IsLaunch(tool) && !over)
                c.Launches.Add(new Launch { ToolId = id, Kind = Str(input, "subagent_type"), Name = Squeeze(Str(input, "description"), 60), At = now });

            if (m.P.State == OfficeState.Asking)
            {
                // Dieses Werkzeug hat gerade gefragt, sein „startet“ kam nur später an
                var own = m.Wishes.Find(x => !x.Loose && x.ToolId == "" && ((now - x.At).TotalSeconds < 5 && x.Sig == sig || (now - x.At).TotalSeconds < Overtaken && x.Tool == tool));
                if (own != null) { own.ToolId = id; return; }
                if (m.Wishes.Any(x => !x.Loose && (now - x.At).TotalSeconds < Overtaken)) { if (AsksItself(tool) && !over) Want(m, tool, sig, id, Question(tool, input), now); return; }
                Settle(m);
            }
            if (AsksItself(tool) && !over) Want(m, tool, sig, id, Question(tool, input), now);
        }

        void Finish(Chat c, Member m, JsonObject j, DateTime now)
        {
            string tool = Str(j, "tool_name"), id = Str(j, "tool_use_id");
            m.LastPost = now;
            int k = id != "" ? m.Open.FindIndex(x => x.Id == id) : m.Open.FindLastIndex(x => x.Tool == tool);
            if (k >= 0) m.Open.RemoveAt(k);
            else if (id != "") { m.Closed.Add(id); if (m.Closed.Count > 20) m.Closed.RemoveAt(0); }

            if (m.P.State == OfficeState.Asking)
            {
                // Von mehreren gleichzeitigen Werkzeugen ist eines fertig: Die Frage zu einem anderen bleibt stehen
                string sig = Sig(tool, j["tool_input"]);
                if (id == "") m.Wishes.Clear();
                else m.Wishes.RemoveAll(x => x.Loose || x.ToolId == id || x.ToolId == "" && (x.Sig == sig || x.Tool == tool || (now - x.At).TotalSeconds >= Overtaken));
                ShowWish(m);
            }
            if (IsLaunch(tool)) Launched(c, id, j["tool_input"], j["tool_response"] as JsonObject, now);
        }

        /// <summary>Das Werkzeug „Agent“ ist zurück: Der Subagent ist fertig, oder er läuft im Hintergrund weiter.</summary>
        void Launched(Chat c, string toolId, JsonNode input, JsonObject answer, DateTime now)
        {
            string status = Str(answer, "status"), agent = Key(Str(answer, "agentId"));
            c.Launches.RemoveAll(x => x.ToolId == toolId);
            var w = agent != "" ? FindWorker(c, agent) : null;
            w ??= toolId != "" ? FindWorker(c, toolId) : null;
            if (!status.Contains("launched") && !status.Contains("spawned"))
            {
                if (w != null) Dismiss(c, w, now);
                return;
            }
            if (w == null)
            {
                if (agent == "" || ended.ContainsKey(agent)) return;
                w = Hire(c, agent, Str(input, "subagent_type"), now, new Launch { ToolId = toolId, Name = Squeeze(Str(input, "description"), 60) });
            }
            if (agent != "") w.AgentId = agent;
            w.ToolId = toolId;
        }

        // ---------------- Erlaubnis ----------------

        void Request(Member m, JsonObject j, DateTime now)
        {
            string tool = Str(j, "tool_name"), sig = Sig(tool, j["tool_input"]);
            var call = m.Open.FindLast(x => x.Sig == sig) ?? m.Open.FindLast(x => x.Tool == tool);
            Want(m, tool, sig, call?.Id ?? "", Question(tool, j["tool_input"]), now);
        }

        /// <summary>Meldung von Claude Code. Nur „braucht eine Erlaubnis“ ist eine Frage, „wartet auf deine Eingabe“ nicht.</summary>
        void Notice(Chat c, string sid, JsonObject j, DateTime now, Worker from = null)
        {
            string kind = Str(j, "notification_type"), text = Str(j, "message");
            bool Has(string s) => text.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0;
            bool permission = kind != "" ? kind == "permission_prompt" : Has("permission") || Has("Berechtigung") || Has("Erlaubnis");
            bool idle = kind != "" ? kind == "idle_prompt" : !permission && (Has("waiting for your input") || Has("wartet auf deine Eingabe"));
            bool form = kind == "elicitation_dialog" || kind == "elicitation_url_dialog";

            if (permission || form)
            {
                if (c == null) { c = Enter(sid, j, now); c.NeedStart = true; }
                if (c.P.State == OfficeState.Asking || c.Workers.Any(w => w.P.State == OfficeState.Asking)) return;   // schon über PermissionRequest bekannt
                if (form) { Want(c, "", "", "", "Ich brauche eine Angabe von dir", now, true); return; }
                string tool = ToolIn(text);
                Member m = from ?? WhoAsks(c, tool);
                var call = m.Open.FindLast(x => tool == "" || x.Tool == tool) ?? m.Open.LastOrDefault(x => !IsLaunch(x.Tool));
                if (m == c && c.Finished) Resume(c, now);
                Want(m, call?.Tool ?? tool, call?.Sig ?? "", call?.Id ?? "", call?.Question ?? Question(tool, null), now, true);
            }
            else if (kind == "elicitation_complete" || kind == "elicitation_response")
            {
                if (c != null && c.P.State == OfficeState.Asking && c.Wishes.All(x => x.Loose)) Settle(c);
            }
            else if (idle && c != null && c.P.State == OfficeState.Working && c.Workers.Count == 0)
                Done(c, now, new List<string> { WaitsForYou });   // „Fertig“ kam nie an (z. B. Fehler): Er wartet trotzdem auf dich
        }

        /// <summary>Wer hat wohl gefragt? Der mit dem zuletzt gestarteten, noch offenen Werkzeug, bevorzugt mit dem aus der Meldung.</summary>
        static Member WhoAsks(Chat c, string tool)
        {
            var open = new Member[] { c }.Concat(c.Workers).SelectMany(m => m.Open.Where(x => !IsLaunch(x.Tool) || x.Tool == tool).Select(x => (m, x))).OrderByDescending(t => t.x.At).ToList();
            var hit = open.FirstOrDefault(t => tool != "" && t.x.Tool == tool);
            return hit.m ?? open.FirstOrDefault().m ?? (c.Finished ? c.Workers.LastOrDefault() : null) ?? (Member)c;
        }

        static void Want(Member m, string tool, string sig, string id, string text, DateTime now, bool loose = false)
        {
            if (!m.Wishes.Any(x => id != "" && x.ToolId == id || sig != "" && x.Sig == sig && x.ToolId == "" && (now - x.At).TotalSeconds < 5))
                m.Wishes.Add(new Wish { Tool = tool, Sig = sig, ToolId = id, Text = text, At = now, Loose = loose });
            ShowWish(m);
        }

        static void ShowWish(Member m)
        {
            m.P.Ask = m.Wishes.Count > 0 ? m.Wishes[0].Text : "";
            m.P.State = m.Wishes.Count > 0 ? OfficeState.Asking : OfficeState.Working;
        }

        /// <summary>Keine Frage mehr offen, weiter an die Arbeit.</summary>
        static void Settle(Member m)
        {
            foreach (var w in m.Wishes) if (w.ToolId != "") m.Open.RemoveAll(x => x.Id == w.ToolId);   // abgelehnt: endet ohne Meldung
            m.Wishes.Clear();
            ShowWish(m);
        }

        // ---------------- Subagents ----------------

        Worker Hire(Chat c, string agent, string kind, DateTime now, Launch job = null)
        {
            if (job == null)
            {
                job = c.Launches.Find(x => x.ToolId == agent || x.Kind == kind || x.Kind == "" && kind == "general-purpose") ?? (kind == "" ? c.Launches.FirstOrDefault() : null);
                if (job != null) c.Launches.Remove(job);
            }
            var w = new Worker { AgentId = agent, ToolId = job?.ToolId ?? "", Started = now, Sign = now, LastPre = now };
            w.P.Id = agent; w.P.BossId = c.P.Id; w.P.Project = c.P.Project; w.P.Cwd = c.P.Cwd;
            w.P.Since = now; w.P.State = OfficeState.Working; w.P.Act = Thinks;
            ended.Remove(agent);
            Label(w, string.IsNullOrEmpty(job?.Name) ? KindName(kind) : job.Name, c.Workers);
            c.Workers.Add(w);
            c.Helped.Add(w.P.Id);
            c.P.Helpers = c.Helped.Count;
            return w;
        }

        void Dismiss(Chat c, Worker w, DateTime now)
        {
            c.Workers.Remove(w);
            if (w.AgentId != "") ended[w.AgentId] = (now, true);
            if (w.ToolId != "") ended[w.ToolId] = (now, true);
        }

        void Leave(Chat c, DateTime now, bool remember = true)
        {
            foreach (var w in c.Workers.ToList()) Dismiss(c, w, now);
            chats.Remove(c);
            if (remember) left[c.P.Id] = now;
        }

        // ---------------- Namen ----------------

        void Place(Chat c, string cwd)
        {
            if (string.IsNullOrWhiteSpace(cwd)) return;
            c.P.Cwd = cwd;
            c.P.Project = FolderName(cwd);
            Rename(c);
        }

        void SetTitle(Chat c, string title, int rank)
        {
            title = Squeeze(title, 80);
            if (title == "" || rank < c.TitleRank) return;
            c.TitleRank = rank;
            c.Title = title;
            Rename(c);
        }

        void Rename(Chat c) => Label(c, c.Title != "" ? c.Title : c.P.Project != "" ? c.P.Project : "Chat", chats);

        /// <summary>Name setzen; Gleichnamige bekommen eine Nummer, die bleibt, auch wenn der erste geht.</summary>
        static void Label(Member m, string name, IEnumerable<Member> others)
        {
            if (m.Base == name) return;
            m.Base = name;
            var used = others.Where(x => x != m && x.Base == name).Select(x => x.Nr).ToHashSet();
            m.Nr = 1;
            while (used.Contains(m.Nr)) m.Nr++;
            m.P.Name = m.Nr == 1 ? name : name + " " + m.Nr;
        }

        // =====================================================================
        //  Aus Dateien nachholen und aufräumen
        // =====================================================================

        /// <summary>
        /// Holt Titel, Aufträge und Abbrüche aus den Verläufen nach und räumt auf. Etwa alle 2 s aus einem Hintergrund-Task aufrufen.
        /// Gelesen wird nur Neues und nur, wenn sich die Datei geändert hat, und nie, während das Büro gesperrt ist.
        /// </summary>
        public void Refresh(DateTime now)
        {
            if (!Monitor.TryEnter(reading)) return;   // der vorige Durchgang liest noch
            try
            {
                List<Chat> all;
                lock (gate) { Clock(now); all = chats.ToList(); }
                foreach (var c in all)
                {
                    string path; bool start, answer; Worker[] workers; Launch[] jobs;
                    lock (gate) { path = c.Transcript; start = c.NeedStart; answer = c.NeedAnswer; workers = c.Workers.ToArray(); jobs = c.Launches.ToArray(); }
                    if (path == "") continue;
                    var found = ReadNew(c, path);
                    if (found == null) continue;
                    DateTime? began = start ? ClaudeTracker.LastPromptTime(path) : null;
                    string last = answer ? LastAnswer(path) : null;
                    var metas = ReadMetas(c, path, workers, jobs.Length > 0, now);
                    lock (gate) if (chats.Contains(c) && c.Transcript == path) Apply(c, found, start, began, answer, last, metas, now);
                }
                bool runs = ClaudeRuns();
                lock (gate)
                {
                    foreach (var c in chats.ToList()) Tidy(c, runs, now);
                    GoHome(now);
                    foreach (var k in left.Where(x => (now - x.Value).TotalHours > 8).Select(x => x.Key).ToList()) left.Remove(k);
                    foreach (var k in ended.Where(x => (now - x.Value.At).TotalHours > 1).Select(x => x.Key).ToList()) ended.Remove(k);
                    Changed();
                }
            }
            finally { Monitor.Exit(reading); }
        }

        /// <summary>Was in den neuen Zeilen eines Verlaufs stand.</summary>
        sealed class Found
        {
            public string Title, Prompt;
            public int Rank = -1;
            public DateTime Write;
            public DateTime? Interrupted;
            public readonly List<(string Id, DateTime At)> Started = new List<(string, DateTime)>();
        }

        sealed class Meta { public string Agent, Name, Kind, ToolId; public bool Finished; public DateTime Time, Sign; }

        void Apply(Chat c, Found f, bool start, DateTime? began, bool answer, string last, List<Meta> metas, DateTime now)
        {
            if (f.Write > c.Sign) c.Sign = f.Write;
            if (f.Title != null) SetTitle(c, f.Title, f.Rank);
            if (f.Prompt != null && c.P.Prompt == "") c.P.Prompt = CleanPrompt(f.Prompt);
            if (start && c.NeedStart)
            {
                // Beginn der Aufgabe = deine letzte Nachricht im Verlauf (z. B. nach einem Neustart der Island)
                if (began is DateTime b && b > c.DoneAt && b < c.P.Since) c.P.Since = b;
                c.NeedStart = false;
            }
            if (answer && c.NeedAnswer && c.Finished) { c.P.Done = Points(last); c.NeedAnswer = false; }
            // Der Aufruf läuft wirklich: Die Erlaubnis ist erteilt. Steht nur bei neueren Fassungen im Verlauf.
            foreach (var (id, at) in f.Started)
                if (c.Wishes.RemoveAll(x => x.ToolId == id && !AsksItself(x.Tool) && at > x.At.AddMilliseconds(250)) > 0) ShowWish(c);
            if (f.Interrupted is DateTime stop && stop > c.P.Since && !c.Finished) { Leave(c, now); return; }

            foreach (var m in metas)
            {
                var w = FindWorker(c, m.Agent) ?? (m.ToolId != "" ? FindWorker(c, m.ToolId) : null);
                if (w == null)
                {
                    // Auftrag ohne den Hook „SubagentStart“: Die Datei verrät die Kennung
                    var job = m.ToolId == "" ? null : c.Launches.Find(x => x.ToolId == m.ToolId);
                    if (job == null) continue;
                    c.Launches.Remove(job);
                    if (m.Finished || ended.ContainsKey(m.Agent) || ended.ContainsKey(m.ToolId)) continue;
                    w = Hire(c, m.Agent, m.Kind, now, job);
                    w.P.Since = w.Started = job.At;
                }
                w.AgentId = m.Agent;
                if (m.ToolId != "") { w.ToolId = m.ToolId; c.Launches.RemoveAll(x => x.ToolId == m.ToolId); }
                if (m.Name != "") Label(w, Squeeze(m.Name, 60), c.Workers);
                if (m.Sign > w.Sign) w.Sign = m.Sign;
                if (m.Time > w.MetaTime)
                {
                    w.MetaTime = m.Time;
                    if (m.Finished && m.Time > w.Started) Dismiss(c, w, now);
                }
            }
            // Ältere Fassungen ohne diese Dateien: Der Auftrag selbst wird zur Figur, bis das Werkzeug fertig ist
            foreach (var job in c.Launches.Where(x => (now - x.At).TotalSeconds > 3).ToList())
            {
                bool open = new Member[] { c }.Concat(c.Workers).Any(m => m.Open.Any(x => x.Id == job.ToolId));
                if (open && job.ToolId != "" && !Directory.Exists(HelperFolder(c.Transcript))) { c.Launches.Remove(job); Hire(c, job.ToolId, job.Kind, now, job).P.Since = job.At; }
                else if ((now - job.At).TotalSeconds > 60) c.Launches.Remove(job);
            }
        }

        /// <summary>Wer lange kein Lebenszeichen gibt, ist weg: Absturz, Fenster zu, abgebrochen. Zeiten wie in ClaudeActivity.</summary>
        void Tidy(Chat c, bool runs, DateTime now)
        {
            if (runs) c.SawProcess = true;
            // ohne eigene Kennung (ältere Fassungen) zählt das Lebenszeichen des Chats
            foreach (var w in c.Workers.ToList()) if (Silent(w, w.AgentId == w.ToolId ? c.Sign : w.Sign, now)) Dismiss(c, w, now);
            if (c.Finished)
            {
                if (!runs && c.SawProcess) foreach (var w in c.Workers.ToList()) Dismiss(c, w, now);
                return;
            }
            if (!runs && c.SawProcess) { Leave(c, now); return; }
            if (Silent(c, c.Workers.Select(w => w.Sign).Append(c.Sign).Max(), now)) Leave(c, now, false);
        }

        static bool Silent(Member m, DateTime sign, DateTime now)
        {
            double quiet = (now - sign).TotalMinutes;
            if (m.P.State == OfficeState.Asking) return quiet > 30;
            return quiet > (m.Open.Count > 0 && m.LastPre > m.LastPost ? 12 : 6);
        }

        /// <summary>Feierabend nach der Pause und „Denkt nach“ zwischen zwei Werkzeugen. Braucht keine Dateien.</summary>
        void GoHome(DateTime now)
        {
            foreach (var c in chats.ToList())
            {
                foreach (var m in new Member[] { c }.Concat(c.Workers))
                    if (m.P.State == OfficeState.Working && m.Open.Count == 0 && m.LastPost > m.LastPre && (now - m.LastPost).TotalSeconds > 1.5) m.P.Act = Thinks;
                if (c.Workers.Count > 0) continue;   // der Boss bleibt, solange noch jemand für ihn arbeitet
                if (c.P.State == OfficeState.Resting && (now - c.RestAt).TotalMinutes > 30 || c.P.State == OfficeState.Queued && (now - c.DoneAt).TotalHours > 8) Leave(c, now);
            }
        }

        // ---------------- Dateien ----------------

        /// <summary>Ordner mit den Dateien der Subagents: &lt;Projekt&gt;/&lt;Sitzung&gt;/subagents.</summary>
        static string HelperFolder(string transcript) => Path.Combine(Path.GetDirectoryName(transcript) ?? "", Path.GetFileNameWithoutExtension(transcript), "subagents");

        static byte[] ReadPart(string path, long from, long to)
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            to = Math.Min(to, fs.Length);
            if (from >= to) return Array.Empty<byte>();
            fs.Seek(from, SeekOrigin.Begin);
            var buf = new byte[to - from];
            int n = 0;
            while (n < buf.Length) { int k = fs.Read(buf, n, buf.Length - n); if (k <= 0) break; n += k; }
            return n == buf.Length ? buf : buf.AsSpan(0, n).ToArray();
        }

        const int Peek = 256 * 1024, Most = 4 * 1024 * 1024;

        /// <summary>Liest die neuen Zeilen eines Verlaufs. Beim ersten Mal das Ende, für den Titel höchstens 4 MB zurück. null = nicht lesbar.</summary>
        static Found ReadNew(Chat c, string path)
        {
            try
            {
                var fi = new FileInfo(path);
                if (!fi.Exists) return new Found();
                var f = new Found { Write = fi.LastWriteTime };
                long len = fi.Length;
                bool first = c.ReadPath != path || len < c.ReadTo;
                if (first) { c.ReadPath = path; c.ReadTo = 0; }
                if (len == c.ReadTo) return f;
                long from = Math.Max(c.ReadTo, len - (first ? Peek : Most));
                var data = ReadPart(path, from, len);
                int used = Scan(data, from > c.ReadTo, first, f);
                if (first && f.Title == null && from > 0)
                {
                    from = Math.Max(0, len - Most);
                    data = ReadPart(path, from, len);
                    f = new Found { Write = f.Write };
                    used = Scan(data, from > 0, true, f);
                }
                c.ReadTo = from + used;
                return f;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { return null; }
        }

        /// <summary>Geht die vollständigen Zeilen durch und gibt zurück, wie viele Bytes davon verbraucht sind.</summary>
        static int Scan(byte[] data, bool torn, bool first, Found f)
        {
            int at = 0;
            if (torn) { int n = Array.IndexOf(data, (byte)10); if (n < 0) return data.Length; at = n + 1; }   // mitten in einer Zeile angefangen
            while (at < data.Length)
            {
                int e = Array.IndexOf(data, (byte)10, at);
                if (e < 0) break;
                Line(data.AsSpan(at, e - at), first, f);
                at = e + 1;
            }
            return at;
        }

        static void Line(ReadOnlySpan<byte> line, bool first, Found f)
        {
            string type = RootType(line);
            void Title(string value, int rank) { if (value != "" && rank >= f.Rank) { f.Title = value; f.Rank = rank; } }
            switch (type)
            {
                case "custom-title": Title(Str(Json(line), "customTitle"), 3); break;
                case "agent-name": Title(Str(Json(line), "agentName"), 2); break;
                case "ai-title": Title(Str(Json(line), "aiTitle"), 1); break;
                case "summary": Title(Str(Json(line), "summary"), 0); break;
                case "last-prompt": if (Str(Json(line), "lastPrompt") is string p && p != "" && !IsReport(p)) f.Prompt = p; break;
                case "call-started": if (!first && Json(line) is JsonObject s && Time(s) is DateTime t) f.Started.Add((Str(s, "toolUseId"), t)); break;
                case "assistant": if (line.IndexOf("\"isSidechain\":true"u8) < 0) f.Interrupted = null; break;
                case "user":
                    if (line.IndexOf("\"tool_result\""u8) >= 0 || line.IndexOf("\"isMeta\":true"u8) >= 0 || line.IndexOf("\"isSidechain\":true"u8) >= 0) break;
                    // genau der Vermerk als eigener Text, nicht zitiert
                    f.Interrupted = line.IndexOf("\"text\":\"[Request interrupted by user"u8) >= 0 ? Time(Json(line)) : null;
                    break;
            }
        }

        /// <summary>Feld „type“ der obersten Ebene, ohne den Rest der Zeile auszuwerten (manche Zeilen sind über 1 MB groß).</summary>
        static string RootType(ReadOnlySpan<byte> line)
        {
            try
            {
                var r = new Utf8JsonReader(line);
                if (!r.Read() || r.TokenType != JsonTokenType.StartObject) return "";
                while (r.Read() && r.TokenType == JsonTokenType.PropertyName)
                {
                    bool type = r.ValueTextEquals("type"u8);
                    if (!r.Read()) return "";
                    if (type) return r.TokenType == JsonTokenType.String ? r.GetString() : "";
                    if (!r.TrySkip()) return "";
                }
            }
            catch (JsonException) { }
            catch (InvalidOperationException) { }
            return "";
        }

        static JsonObject Json(ReadOnlySpan<byte> line)
        {
            try { return JsonNode.Parse(line) as JsonObject; } catch (JsonException) { return null; }
        }

        static DateTime? Time(JsonObject j) =>
            DateTimeOffset.TryParse(Str(j, "timestamp"), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var t) ? t.LocalDateTime : (DateTime?)null;

        /// <summary>Beschreibungen der Subagents lesen: für bekannte bei Änderung, für neue nur, solange ein Auftrag offen ist.</summary>
        static List<Meta> ReadMetas(Chat c, string transcript, Worker[] workers, bool search, DateTime now)
        {
            var list = new List<Meta>();
            try
            {
                var dir = HelperFolder(transcript);
                if (!Directory.Exists(dir)) return list;
                foreach (var w in workers) if (ReadMeta(dir, w.AgentId, w.MetaTime) is Meta m) list.Add(m);
                if (!search) return list;
                foreach (var file in Directory.EnumerateFiles(dir, "agent-*.meta.json"))
                {
                    string id = Path.GetFileName(file).Substring(6); id = id.Substring(0, id.Length - 10);
                    if (c.MetaSeen.Contains(id) || list.Any(x => x.Agent == id)) continue;
                    if (!(ReadMeta(dir, id, DateTime.MinValue) is Meta m) || m.ToolId == "") continue;
                    list.Add(m);
                    if ((now - m.Time).TotalSeconds > 60) c.MetaSeen.Add(id);   // gehört zu einem alten Auftrag, nicht noch einmal lesen
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { }
            return list;
        }

        static Meta ReadMeta(string dir, string id, DateTime known)
        {
            if (id == "" || id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
            var m = new Meta { Agent = id, Name = "", Kind = "", ToolId = "" };
            var fi = new FileInfo(Path.Combine(dir, "agent-" + id + ".meta.json"));
            var log = new FileInfo(Path.Combine(dir, "agent-" + id + ".jsonl"));
            if (log.Exists) m.Sign = log.LastWriteTime;
            if (!fi.Exists) return log.Exists ? m : null;
            m.Time = fi.LastWriteTime;
            if (m.Time <= known || fi.Length > Peek) return m;
            if (!(Json(ReadPart(fi.FullName, 0, fi.Length)) is JsonObject j)) { m.Time = DateTime.MinValue; return m; }   // wird gerade geschrieben
            m.Name = Str(j, "description"); m.Kind = Str(j, "agentType"); m.ToolId = Str(j, "toolUseId"); m.Finished = Str(j, "finished") == "true";
            return m;
        }

        /// <summary>Text der letzten Antwort aus dem Ende des Verlaufs, falls „Stop“ ihn nicht mitschickt.</summary>
        static string LastAnswer(string path)
        {
            try
            {
                long len = new FileInfo(path).Length;
                var data = ReadPart(path, Math.Max(0, len - Peek), len);
                int end = data.Length;
                while (end > 0)
                {
                    int at = Array.LastIndexOf(data, (byte)10, end - 1) + 1;
                    var line = data.AsSpan(at, end - at);
                    if (line.IndexOf("\"type\":\"text\""u8) >= 0 && line.IndexOf("\"isSidechain\":true"u8) < 0 && RootType(line) == "assistant"
                        && Json(line)?["message"] is JsonObject msg && msg["content"] is JsonArray parts)
                    {
                        var text = string.Join("\n", parts.OfType<JsonObject>().Where(x => Str(x, "type") == "text").Select(x => Str(x, "text")));
                        if (text.Trim() != "") return text;
                    }
                    end = at - 1;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { }
            return "";
        }

        static long nextLook;
        static bool lastLook = true;

        static bool ProcessRuns()
        {
            if (Environment.TickCount64 < nextLook) return lastLook;
            nextLook = Environment.TickCount64 + 5000;
            try
            {
                var procs = System.Diagnostics.Process.GetProcessesByName("claude");
                lastLook = procs.Length > 0;
                foreach (var p in procs) p.Dispose();
            }
            catch { lastLook = true; }
            return lastLook;
        }

        // =====================================================================
        //  Kleinkram
        // =====================================================================

        void Clock(DateTime now) { if (now > clock) clock = now; }
        Chat Find(string id) => chats.Find(c => c.P.Id == id);
        static Worker FindWorker(Chat c, string id) => string.IsNullOrEmpty(id) ? null : c.Workers.Find(w => w.P.Id == id || w.AgentId == id || w.ToolId == id);

        /// <summary>agent_id ohne den Vorsatz „agent-“, wie in den Dateinamen.</summary>
        static string Key(string id) => id.StartsWith("agent-") ? id.Substring(6) : id;

        static bool IsLaunch(string tool) => tool == "Agent" || tool == "Task";
        /// <summary>Werkzeuge, die immer auf dich warten, auch ohne den Hook „PermissionRequest“.</summary>
        static bool AsksItself(string tool) => tool == "AskUserQuestion" || tool == "ExitPlanMode";
        static string Sig(string tool, JsonNode input) => tool + ":" + (input?.ToJsonString() ?? "").GetHashCode();

        static string Str(JsonNode j, string key)
        {
            try { return j is JsonObject o && o.TryGetPropertyValue(key, out var v) && v != null ? v.ToString() : ""; }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException) { return ""; }   // doppelte Felder
        }

        /// <summary>Hat sich etwas Sichtbares geändert? Dann zählt die Fassung hoch.</summary>
        void Changed()
        {
            var h = new HashCode();
            foreach (var p in chats.Select(c => c.P).Concat(chats.SelectMany(c => c.Workers).Select(w => w.P)))
            {
                h.Add(p.Id); h.Add(p.BossId); h.Add(p.Name); h.Add(p.Project); h.Add(p.Act); h.Add(p.Ask); h.Add(p.State);
                h.Add(p.Since); h.Add(p.Took); h.Add(p.Helpers); h.Add(p.Prompt); h.Add(p.Cwd);
                foreach (var d in p.Done) h.Add(d);
            }
            int now = h.ToHashCode();
            if (now == shown) return;
            shown = now;
            Volatile.Write(ref version, version + 1);
        }
    }
}
