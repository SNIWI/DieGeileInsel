using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>Ein Actions-Lauf (Workflow-Run) mit seinen Jobs.</summary>
    public sealed class GhRun
    {
        public long Id;
        public string Repo, Workflow, Branch, Title, Status, Conclusion, Url;
        public DateTime Created, Updated;
        public int JobsDone, JobsTotal;
        public List<GhJob> Jobs = new List<GhJob>();
        public bool Active => Status == "queued" || Status == "in_progress" || Status == "waiting" || Status == "pending" || Status == "requested";
        public bool Failed => Conclusion == "failure" || Conclusion == "timed_out" || Conclusion == "startup_failure";
        public string RepoShort => Repo?.Contains('/') == true ? Repo.Substring(Repo.IndexOf('/') + 1) : Repo;
    }

    public sealed class GhJob
    {
        public string Name, Status, Conclusion;
    }

    /// <summary>Pull Request (eigener oder mit Review-Anfrage).</summary>
    public sealed class GhPr
    {
        public string Repo, Title, Url, Author;
        public int Number;
        public DateTime Updated;
        public bool Draft, Conflict;
        /// <summary>approved, changes, commented oder leer.</summary>
        public string Review = "";
        public string RepoShort => Repo?.Contains('/') == true ? Repo.Substring(Repo.IndexOf('/') + 1) : Repo;
    }

    /// <summary>Ungelesene GitHub-Benachrichtigung (ein Thread: Issue, PR, Release …).</summary>
    public sealed class GhNote
    {
        public string Id, Repo, Type, Title, Reason, Url;
        public DateTime Updated;
        /// <summary>issue, comment, release, ownrelease.</summary>
        public string Kind;
        public int Pending;          // seit dem letzten Hinweis aufgelaufen (Bündeln)
        public DateTime LastAlert;
    }

    /// <summary>Etwas, das als Hinweis gemeldet werden kann.</summary>
    public sealed class GhEvent
    {
        /// <summary>ci, pr, review, ownrelease, issue, comment, release.</summary>
        public string Kind;
        public string Key, Title, Subtitle, Url;
        /// <summary>ok (grün), fail (rot), info (neutral), warn (orange).</summary>
        public string Tone = "info";
    }

    /// <summary>
    /// GitHub-Anbindung: Actions-Läufe zu deinen Pushes, deine PRs, Review-Anfragen und Benachrichtigungen.
    /// Token: eigener (verschlüsselt in den Einstellungen) oder der der GitHub CLI (<c>gh auth token</c>).
    /// Fragt jede Minute ab, solange ein Lauf aktiv ist, sonst alle 5 Minuten. Nur lesend.
    /// </summary>
    public sealed class GitHubService
    {
        static readonly HttpClient http = CreateClient();
        readonly Settings s;
        readonly object gate = new object();
        CancellationTokenSource cts;
        readonly SemaphoreSlim wake = new SemaphoreSlim(0);

        public string Login { get; private set; }
        /// <summary>„gh“ (GitHub CLI), „eigener“ oder leer.</summary>
        public string TokenSource { get; private set; } = "";
        public string Error { get; private set; }
        /// <summary>Benachrichtigungen abrufbar (fine-grained Tokens dürfen das nicht).</summary>
        public bool NotificationsOk { get; private set; } = true;
        public DateTime LastPoll { get; private set; }
        public bool Running => cts != null;
        public bool HasToken => !string.IsNullOrEmpty(token) || demo;
        bool demo;
        /// <summary>Zeigt gerade ausgedachte Beispieldaten (Test-Route, Einführung).</summary>
        public bool Demo => demo;

        public List<GhRun> Runs { get; private set; } = new List<GhRun>();
        public List<GhPr> MyPrs { get; private set; } = new List<GhPr>();
        public List<GhPr> ReviewRequests { get; private set; } = new List<GhPr>();
        public List<GhNote> Notes { get; private set; } = new List<GhNote>();

        /// <summary>Aktiver Lauf neu/aktualisiert/fertig (läuft im Hintergrund-Thread).</summary>
        public event Action<GhRun> RunChanged;
        public event Action<GhEvent> Event;
        /// <summary>Daten neu geladen (Seite neu zeichnen).</summary>
        public event Action Changed;
        /// <summary>Zähler: steigt bei jeder neuen Abfrage (Seite zeichnet nur bei Änderung neu).</summary>
        public int Version { get; private set; }
        void Notify() { Version++; Changed?.Invoke(); }

        string token;
        DateTime ghTried;
        List<string> repos = new List<string>();
        DateTime reposAt;
        string notesModified;
        bool seeded;
        DateTime prevPoll;
        readonly Dictionary<long, string> runState = new Dictionary<long, string>();
        readonly Dictionary<string, (DateTime upd, string review, bool conflict)> prState = new Dictionary<string, (DateTime, string, bool)>();
        readonly HashSet<string> reviewSeen = new HashSet<string>();
        readonly Dictionary<string, GhNote> noteState = new Dictionary<string, GhNote>();

        public GitHubService(Settings settings) { s = settings; }

        static HttpClient CreateClient()
        {
            var c = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd("DieGeileInsel");   // GitHub verlangt einen Namen, ohne persönliche Daten
            c.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            c.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
            return c;
        }

        public void Start()
        {
            if (cts != null) return;
            cts = new CancellationTokenSource();
            var ct = cts.Token;
            Task.Run(() => Loop(ct));
        }

        public void Stop()
        {
            try { cts?.Cancel(); } catch { }
            cts = null;
        }

        /// <summary>Sofort neu abfragen (z. B. beim Öffnen der Seite oder nach neuem Token).</summary>
        public void Poke() { try { wake.Release(); } catch { } }

        /// <summary>Token neu ermitteln (nach Änderung in den Einstellungen).</summary>
        public void ResetToken()
        {
            demo = false;
            token = null; TokenSource = ""; Login = null; Error = null; ghTried = DateTime.MinValue;
            NotificationsOk = true; seeded = false; notesModified = null;
            lock (gate) { runState.Clear(); prState.Clear(); reviewSeen.Clear(); noteState.Clear(); }
            Runs = new List<GhRun>(); MyPrs = new List<GhPr>(); ReviewRequests = new List<GhPr>(); Notes = new List<GhNote>();
            Notify();
            Poke();
        }

        async Task Loop(CancellationToken ct)
        {
            await Task.Delay(4000, ct).ContinueWith(_ => { });   // Start der Island nicht ausbremsen
            while (!ct.IsCancellationRequested)
            {
                bool active = false;
                try
                {
                    if (s.GitHubEnabled && await EnsureTokenAsync())
                    {
                        await PollAsync();
                        active = Runs.Any(r => r.Active);
                    }
                }
                catch (Exception ex) { Program.Log(ex); }
                try { await wake.WaitAsync(TimeSpan.FromSeconds(active ? 60 : 300), ct); }
                catch (OperationCanceledException) { break; }
            }
        }

        async Task<bool> EnsureTokenAsync()
        {
            var own = s.GitHubToken;
            if (!string.IsNullOrWhiteSpace(own))
            {
                if (token != own.Trim()) { token = own.Trim(); TokenSource = "eigener"; Login = null; }
                return true;
            }
            if (TokenSource == "eigener") { token = null; TokenSource = ""; Login = null; }
            if (!string.IsNullOrEmpty(token)) return true;
            if ((DateTime.Now - ghTried).TotalMinutes < 10) return false;
            ghTried = DateTime.Now;
            var t = await GhCliTokenAsync();
            if (string.IsNullOrEmpty(t)) { Error = null; return false; }
            token = t; TokenSource = "gh"; Login = null;
            return true;
        }

        /// <summary>Token der GitHub CLI, falls sie installiert und angemeldet ist.</summary>
        public static async Task<string> GhCliTokenAsync()
        {
            foreach (var exe in GhCandidates())
            {
                try
                {
                    var psi = new ProcessStartInfo(exe, "auth token")
                    {
                        RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true
                    };
                    using var p = Process.Start(psi);
                    if (p == null) continue;
                    var outTask = p.StandardOutput.ReadToEndAsync();
                    if (!p.WaitForExit(6000)) { try { p.Kill(); } catch { } continue; }
                    var t = (await outTask).Trim();
                    if (p.ExitCode == 0 && t.Length > 20 && !t.Contains(' ')) return t;
                }
                catch { }   // gh nicht installiert
            }
            return null;
        }

        static IEnumerable<string> GhCandidates()
        {
            yield return "gh";
#if MACOS
            yield return "/opt/homebrew/bin/gh";
            yield return "/usr/local/bin/gh";
#elif LINUX
            yield return "/usr/bin/gh";
            yield return "/usr/local/bin/gh";
#else
            yield return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "GitHub CLI", "gh.exe");
#endif
        }

        // ---------------------------------------------------------------
        //  Abfragen
        // ---------------------------------------------------------------
        async Task<(HttpStatusCode code, JsonNode json, HttpResponseHeaders headers)> GetAsync(string url, string ifModified = null)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url.StartsWith("http") ? url : "https://api.github.com" + url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (ifModified != null) req.Headers.TryAddWithoutValidation("If-Modified-Since", ifModified);
            using var res = await http.SendAsync(req);
            if (res.StatusCode == HttpStatusCode.NotModified) return (res.StatusCode, null, res.Headers);
            var body = await res.Content.ReadAsStringAsync();
            JsonNode json = null;
            if (res.IsSuccessStatusCode) { try { json = JsonNode.Parse(body); } catch { } }
            return (res.StatusCode, json, res.Headers);
        }

        async Task PollAsync()
        {
            prevPoll = LastPoll == default ? DateTime.Now : LastPoll;
            LastPoll = DateTime.Now;
            if (Login == null)
            {
                var (code, me, _) = await GetAsync("/user");
                if (code == HttpStatusCode.Unauthorized)
                {
                    Error = "Token ungültig oder abgelaufen";
                    if (TokenSource == "gh") token = null;   // nach 10 min neu bei gh nachfragen
                    Notify();
                    return;
                }
                Login = me?["login"]?.GetValue<string>();
                if (Login == null) { Error = "GitHub nicht erreichbar"; Notify(); return; }
            }
            Error = null;
            try { await PollRunsAsync(); } catch (Exception ex) when (Net(ex)) { }
            try { await PollPrsAsync(); } catch (Exception ex) when (Net(ex)) { }
            try { await PollNotesAsync(); } catch (Exception ex) when (Net(ex)) { }
            seeded = true;
            Notify();
        }

        static bool Net(Exception ex) => ex is HttpRequestException || ex is TaskCanceledException;

        static string Str(JsonNode n, string key) { try { return n?[key]?.GetValue<string>(); } catch { return null; } }
        static DateTime Date(JsonNode n, string key) => DateTime.TryParse(Str(n, key), out var d) ? d.ToLocalTime() : DateTime.MinValue;

        /// <summary>Läufe der letzten 24 h in Repos, in die du in den letzten 3 Tagen gepusht hast.</summary>
        async Task PollRunsAsync()
        {
            if ((DateTime.Now - reposAt).TotalMinutes > 10)
            {
                var (_, list, _) = await GetAsync("/user/repos?sort=pushed&per_page=20&affiliation=owner,collaborator,organization_member");
                if (list is JsonArray arr)
                {
                    repos = arr.Where(r => Date(r, "pushed_at") > DateTime.Now.AddDays(-3))
                               .Select(r => Str(r, "full_name")).Where(n => n != null).Take(6).ToList();
                    reposAt = DateTime.Now;
                }
            }
            var all = new List<GhRun>();
            foreach (var repo in repos)
            {
                var (_, json, _) = await GetAsync($"/repos/{repo}/actions/runs?per_page=6&actor={Uri.EscapeDataString(Login ?? "")}");
                if (!(json?["workflow_runs"] is JsonArray wr)) continue;
                foreach (var r in wr)
                {
                    var run = new GhRun
                    {
                        Id = r["id"]?.GetValue<long>() ?? 0,
                        Repo = repo,
                        Workflow = Str(r, "name"),
                        Branch = Str(r, "head_branch"),
                        Title = Str(r, "display_title"),
                        Status = Str(r, "status"),
                        Conclusion = Str(r, "conclusion"),
                        Url = Str(r, "html_url"),
                        Created = Date(r, "created_at"),
                        Updated = Date(r, "updated_at"),
                    };
                    if (run.Created < DateTime.Now.AddHours(-24)) continue;
                    all.Add(run);
                }
            }
            // Jobs der aktiven Läufe (für den Ring) und der gerade fertig gewordenen (für die Liste)
            foreach (var run in all.Where(r => r.Active || (runState.TryGetValue(r.Id, out var st) && st != "completed")))
            {
                var (_, jobs, _) = await GetAsync($"/repos/{run.Repo}/actions/runs/{run.Id}/jobs?per_page=50");
                if (jobs?["jobs"] is JsonArray ja)
                {
                    run.Jobs = ja.Select(j => new GhJob { Name = Str(j, "name"), Status = Str(j, "status"), Conclusion = Str(j, "conclusion") }).ToList();
                    run.JobsTotal = run.Jobs.Count;
                    run.JobsDone = run.Jobs.Count(j => j.Status == "completed");
                }
            }
            Runs = all.OrderByDescending(r => r.Created).ToList();

            foreach (var run in Runs)
            {
                runState.TryGetValue(run.Id, out var before);
                runState[run.Id] = run.Status;
                if (run.Active) { RunChanged?.Invoke(run); continue; }
                // fertig: melden, wenn wir ihn laufen gesehen haben oder er seit der letzten Abfrage neu ist (nicht alte Läufe beim Start)
                if ((before != null && before != "completed") || (before == null && seeded && run.Created > prevPoll))
                {
                    RunChanged?.Invoke(run);
                    bool ok = run.Conclusion == "success";
                    Event?.Invoke(new GhEvent
                    {
                        Kind = "ci", Key = "ci-" + run.Id, Url = run.Url,
                        Tone = ok ? "ok" : run.Failed ? "fail" : "warn",
                        Title = (ok ? "CI grün" : run.Failed ? "CI rot" : "CI " + ConclusionText(run.Conclusion)) + " · " + run.RepoShort,
                        Subtitle = (run.Workflow ?? "") + (string.IsNullOrEmpty(run.Branch) ? "" : " · " + run.Branch) + (string.IsNullOrEmpty(run.Title) ? "" : " · " + run.Title),
                    });
                }
            }
            // vergessene Läufe aufräumen
            var keep = new HashSet<long>(Runs.Select(r => r.Id));
            foreach (var id in runState.Keys.Where(k => !keep.Contains(k)).ToList()) runState.Remove(id);
        }

        public static string ConclusionText(string c) => c switch
        {
            "success" => "erfolgreich",
            "failure" => "fehlgeschlagen",
            "cancelled" => "abgebrochen",
            "skipped" => "übersprungen",
            "timed_out" => "Zeit überschritten",
            "action_required" => "wartet auf Freigabe",
            "neutral" => "neutral",
            _ => c ?? "",
        };

        async Task PollPrsAsync()
        {
            if (Login == null) return;   // Zugang gerade getrennt oder Vorschau beendet
            var login = Uri.EscapeDataString(Login);
            var (_, mine, _) = await GetAsync($"/search/issues?q=is:pr+is:open+author:{login}&per_page=30&sort=updated");
            var (_, rev, _) = await GetAsync($"/search/issues?q=is:pr+is:open+review-requested:{login}&per_page=30&sort=updated");
            var nowPrs = ParseSearch(mine);
            var nowReviews = ParseSearch(rev);

            // eigene PRs: Reviews und Konflikte nur nachladen, wenn sich etwas geändert hat
            foreach (var pr in nowPrs)
            {
                string key = pr.Repo + "#" + pr.Number;
                prState.TryGetValue(key, out var old);
                if (old.upd == pr.Updated) { pr.Review = old.review; pr.Conflict = old.conflict; continue; }
                var (_, reviews, _) = await GetAsync($"/repos/{pr.Repo}/pulls/{pr.Number}/reviews?per_page=50");
                if (reviews is JsonArray ra)
                {
                    // letzter Stand je Prüfer (ohne dich selbst)
                    var last = ra.Where(r => !string.Equals(Str(r?["user"], "login"), Login, StringComparison.OrdinalIgnoreCase))
                                 .Select(r => (who: Str(r?["user"], "login"), st: Str(r, "state")))
                                 .Where(x => x.st == "APPROVED" || x.st == "CHANGES_REQUESTED" || x.st == "COMMENTED")
                                 .GroupBy(x => x.who).Select(g => g.Last().st).ToList();
                    pr.Review = last.Contains("CHANGES_REQUESTED") ? "changes" : last.Contains("APPROVED") ? "approved" : last.Count > 0 ? "commented" : "";
                }
                var (_, detail, _) = await GetAsync($"/repos/{pr.Repo}/pulls/{pr.Number}");
                pr.Conflict = Str(detail, "mergeable_state") == "dirty";
                pr.Draft = detail?["draft"]?.GetValue<bool>() ?? pr.Draft;
                if (seeded && old.upd != default)
                {
                    if (pr.Review != old.review && pr.Review != "")
                        Event?.Invoke(new GhEvent
                        {
                            Kind = "pr", Key = "pr-" + key, Url = pr.Url,
                            Tone = pr.Review == "approved" ? "ok" : pr.Review == "changes" ? "warn" : "info",
                            Title = (pr.Review == "approved" ? "PR freigegeben" : pr.Review == "changes" ? "Änderungen gewünscht" : "Review-Kommentar") + $" · #{pr.Number}",
                            Subtitle = pr.RepoShort + " · " + pr.Title,
                        });
                    if (pr.Conflict && !old.conflict)
                        Event?.Invoke(new GhEvent { Kind = "pr", Key = "prc-" + key, Url = pr.Url, Tone = "warn", Title = $"Merge-Konflikt · #{pr.Number}", Subtitle = pr.RepoShort + " · " + pr.Title });
                }
                prState[key] = (pr.Updated, pr.Review, pr.Conflict);
            }
            // verschwundene eigene PRs: gemergt oder geschlossen?
            var nowKeys = new HashSet<string>(nowPrs.Select(p => p.Repo + "#" + p.Number));
            foreach (var key in prState.Keys.Where(k => !nowKeys.Contains(k)).ToList())
            {
                prState.Remove(key);
                if (!seeded) continue;
                var old = MyPrs.FirstOrDefault(p => p.Repo + "#" + p.Number == key);
                int hash = key.LastIndexOf('#');
                var (_, detail, _) = await GetAsync($"/repos/{key.Substring(0, hash)}/pulls/{key.Substring(hash + 1)}");
                bool merged = detail?["merged"]?.GetValue<bool>() ?? false;
                if (detail == null) continue;
                Event?.Invoke(new GhEvent
                {
                    Kind = "pr", Key = "prm-" + key, Url = Str(detail, "html_url"),
                    Tone = merged ? "ok" : "info",
                    Title = (merged ? "PR gemergt" : "PR geschlossen") + " · #" + key.Substring(hash + 1),
                    Subtitle = (old?.RepoShort ?? key.Substring(0, hash)) + " · " + (Str(detail, "title") ?? ""),
                });
            }
            // neue Review-Anfragen
            foreach (var pr in nowReviews)
            {
                string key = pr.Repo + "#" + pr.Number;
                if (reviewSeen.Add(key) && seeded)
                    Event?.Invoke(new GhEvent { Kind = "review", Key = "rr-" + key, Url = pr.Url, Tone = "info", Title = $"Review angefragt · #{pr.Number}", Subtitle = pr.RepoShort + " · " + pr.Title + (pr.Author != null ? " · von " + pr.Author : "") });
            }
            reviewSeen.IntersectWith(nowReviews.Select(p => p.Repo + "#" + p.Number));
            MyPrs = nowPrs;
            ReviewRequests = nowReviews;
        }

        static List<GhPr> ParseSearch(JsonNode json)
        {
            var list = new List<GhPr>();
            if (!(json?["items"] is JsonArray items)) return list;
            foreach (var i in items)
            {
                var repoUrl = Str(i, "repository_url") ?? "";   // https://api.github.com/repos/o/r
                int at = repoUrl.IndexOf("/repos/", StringComparison.Ordinal);
                list.Add(new GhPr
                {
                    Repo = at >= 0 ? repoUrl.Substring(at + 7) : repoUrl,
                    Number = i["number"]?.GetValue<int>() ?? 0,
                    Title = Str(i, "title"),
                    Url = Str(i, "html_url"),
                    Author = Str(i?["user"], "login"),
                    Updated = Date(i, "updated_at"),
                    Draft = i["draft"]?.GetValue<bool>() ?? false,
                });
            }
            return list;
        }

        /// <summary>Ungelesene Benachrichtigungen (Issues, Kommentare, Releases) – richtet sich nach deinen Watch-Einstellungen.</summary>
        async Task PollNotesAsync()
        {
            if (!NotificationsOk) return;
            var (code, json, headers) = await GetAsync("/notifications?per_page=50", notesModified);
            if (code == HttpStatusCode.Forbidden || code == HttpStatusCode.NotFound || code == HttpStatusCode.Unauthorized)
            {
                NotificationsOk = false;   // fine-grained Token: Benachrichtigungen nicht erlaubt
                return;
            }
            if (code == HttpStatusCode.NotModified) { FlushPending(); return; }
            if (headers != null && headers.TryGetValues("Last-Modified", out var lm)) notesModified = lm.FirstOrDefault();
            if (!(json is JsonArray arr)) return;
            var now = new List<GhNote>();
            foreach (var n in arr)
            {
                string type = Str(n?["subject"], "type") ?? "";
                string reason = Str(n, "reason") ?? "";
                if (type == "CheckSuite" || reason == "ci_activity" || reason == "review_requested") continue;   // kommt schon über Läufe / Review-Anfragen
                string repo = Str(n?["repository"], "full_name") ?? "";
                string owner = Str(n?["repository"]?["owner"], "login") ?? "";
                string id = Str(n, "id");
                var note = new GhNote
                {
                    Id = id, Repo = repo, Type = type, Reason = reason,
                    Title = Str(n?["subject"], "title"),
                    Updated = Date(n, "updated_at"),
                    Url = HtmlUrl(Str(n?["subject"], "url"), repo, type),
                };
                if (type == "Release") note.Kind = string.Equals(owner, Login, StringComparison.OrdinalIgnoreCase) ? "ownrelease" : "release";
                else if (noteState.ContainsKey(id) || reason == "comment" || reason == "mention" || reason == "author" || reason == "team_mention") note.Kind = "comment";
                else note.Kind = "issue";
                now.Add(note);

                if (noteState.TryGetValue(id, out var old))
                {
                    note.Pending = old.Pending; note.LastAlert = old.LastAlert;
                    if (note.Updated > old.Updated) note.Pending++;
                }
                else if (seeded) note.Pending = 1;
                noteState[id] = note;
            }
            // gelesene (verschwundene) Threads vergessen
            var ids = new HashSet<string>(now.Select(x => x.Id));
            foreach (var k in noteState.Keys.Where(k => !ids.Contains(k)).ToList()) noteState.Remove(k);
            Notes = now.OrderByDescending(x => x.Updated).ToList();
            FlushPending();
        }

        /// <summary>Gebündelt melden: höchstens ein Hinweis pro Thread alle 5 Minuten.</summary>
        void FlushPending()
        {
            foreach (var note in noteState.Values)
            {
                if (note.Pending <= 0 || (DateTime.Now - note.LastAlert).TotalMinutes < 5) continue;
                int n = note.Pending;
                note.Pending = 0;
                note.LastAlert = DateTime.Now;
                string what = note.Kind switch
                {
                    "ownrelease" => "Release veröffentlicht",
                    "release" => "Neues Release",
                    "issue" => note.Type == "PullRequest" ? "Neuer PR" : note.Type == "Discussion" ? "Neue Diskussion" : "Neues Issue",
                    _ => n == 1 ? "Neuer Kommentar" : $"{n} neue Kommentare",
                };
                Event?.Invoke(new GhEvent
                {
                    Kind = note.Kind, Key = "n-" + note.Id, Url = note.Url, Tone = note.Kind == "ownrelease" ? "ok" : "info",
                    Title = what + " · " + (note.Repo.Contains('/') ? note.Repo.Substring(note.Repo.IndexOf('/') + 1) : note.Repo),
                    Subtitle = note.Title ?? "",
                });
            }
        }

        /// <summary>API-Adresse eines Threads → Adresse im Browser.</summary>
        static string HtmlUrl(string api, string repo, string type)
        {
            if (string.IsNullOrEmpty(api)) return "https://github.com/" + repo + (type == "Release" ? "/releases" : "");
            if (type == "Release") return "https://github.com/" + repo + "/releases";
            var u = api.Replace("https://api.github.com/repos/", "https://github.com/");
            u = u.Replace("/pulls/", "/pull/").Replace("/commits/", "/commit/");
            return u;
        }

        // ---------------------------------------------------------------
        //  Vorführen ohne Token (Test-Route, Einstellungen „Vorschau“)
        // ---------------------------------------------------------------
        public static GhRun DemoRun(int done, int total, string status = "in_progress", string conclusion = null)
        {
            var names = new[] { "build (windows)", "build (linux)", "build (macos)", "test", "lint", "release" };
            var run = new GhRun
            {
                Id = 4242, Repo = "beispiel/insel", Workflow = "CI", Branch = "main", Title = "Neue Seite „GitHub“",
                Status = status, Conclusion = conclusion, Url = "https://github.com", Created = DateTime.Now.AddMinutes(-3), Updated = DateTime.Now,
                JobsTotal = total, JobsDone = done,
            };
            for (int i = 0; i < total; i++)
                run.Jobs.Add(new GhJob { Name = names[i % names.Length], Status = i < done ? "completed" : i == done ? "in_progress" : "queued", Conclusion = i < done ? (conclusion == "failure" && i == done - 1 ? "failure" : "success") : null });
            return run;
        }

        /// <summary>Beispieldaten für die Seite (Test-Route).</summary>
        public void FillDemo()
        {
            demo = true;
            Login = "beispiel"; TokenSource = "Vorschau";
            Runs = new List<GhRun>
            {
                DemoRun(2, 5),
                new GhRun { Id = 1, Repo = "beispiel/insel", Workflow = "CI", Branch = "fix-akku", Title = "Akku-Verlauf", Status = "completed", Conclusion = "failure", Created = DateTime.Now.AddMinutes(-40), Url = "https://github.com" },
                new GhRun { Id = 2, Repo = "beispiel/website", Workflow = "Deploy", Branch = "main", Title = "Startseite", Status = "completed", Conclusion = "success", Created = DateTime.Now.AddHours(-2), Url = "https://github.com" },
            };
            MyPrs = new List<GhPr>
            {
                new GhPr { Repo = "beispiel/insel", Number = 12, Title = "Systemmonitor als Seite", Review = "approved", Url = "https://github.com" },
                new GhPr { Repo = "beispiel/insel", Number = 9, Title = "Fokus-Modus", Review = "changes", Url = "https://github.com" },
                new GhPr { Repo = "beispiel/website", Number = 3, Title = "Neue Bilder", Conflict = true, Url = "https://github.com" },
            };
            ReviewRequests = new List<GhPr> { new GhPr { Repo = "freund/tool", Number = 41, Title = "Dark Mode", Author = "freund", Url = "https://github.com" } };
            Notes = new List<GhNote>
            {
                new GhNote { Id = "a", Repo = "beispiel/insel", Kind = "comment", Type = "Issue", Title = "Island flackert", Url = "https://github.com" },
                new GhNote { Id = "b", Repo = "beispiel/insel", Kind = "issue", Type = "Issue", Title = "Wunsch: Wetter-Radar", Url = "https://github.com" },
                new GhNote { Id = "c", Repo = "andere/lib", Kind = "release", Type = "Release", Title = "v3.1.0", Url = "https://github.com" },
            };
            Notify();
        }
    }
}
