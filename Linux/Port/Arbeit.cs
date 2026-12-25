using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
namespace DynamicIsland
{
    /// <summary>
    /// Version 2.3: GitHub (Läufe, PRs, Reviews, Benachrichtigungen), Systemmonitor, Fokus-Modus und Update-Hinweis.
    /// </summary>
    public partial class IslandWindow
    {
        GitHubService gitHub;
        public GitHubService GitHub => gitHub ??= new GitHubService(Settings);
        public readonly SystemMonitor SysMon = new SystemMonitor();

        void InitWork()
        {
            GitHub.RunChanged += r => Dispatcher.UIThread.BeginInvoke(new Action(() => OnRunChanged(r)));
            GitHub.Event += e => Dispatcher.UIThread.BeginInvoke(new Action(() => OnGitHubEvent(e)));
            GitHub.Changed += () => Dispatcher.UIThread.Post(OnGitHubChanged);
            GitHub.Start();
            SysMon.High += (what, v) => Dispatcher.UIThread.BeginInvoke(new Action(() => OnSystemHigh(what, v)));
#if !LINUX
            _ = CheckUpdateAsync(TimeSpan.FromSeconds(40));
#endif
        }

        /// <summary>Test-Route aus den Einstellungen auslösen (Vorschau-Knöpfe), z. B. "/test?event=github".</summary>
        public void TestApi(string url)
        {
            try
            {
                var uri = new Uri("http://localhost" + url);
                OnApi(uri.AbsolutePath, System.Web.HttpUtility.ParseQueryString(uri.Query), "");
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        void StopWork()
        {
            GitHub.Stop();
            SysMon.StopDetails();
        }

        int workTicks;

        /// <summary>Einmal pro Sekunde.</summary>
        void WorkTick()
        {
            SysMon.Tick(Stats, Settings.SysWarn);
            // Pomodoro beendet (Stopp-Knopf) → Fokus endet mit
            if (focusPomodoro != null && (focusPomodoro.Finished || !activities.Contains(focusPomodoro)) && !activities.OfType<TimerActivity>().Any(t => t.Pomodoro && t.Label.StartsWith("Fokus")))
                StopFocus(true);
#if !LINUX
            if (++workTicks % 3600 == 0) _ = CheckUpdateAsync(TimeSpan.Zero);   // stündlich nachsehen, ob der Tag um ist
#endif
        }

        // =================================================================
        //  GitHub
        // =================================================================
        public void ShowGitHub()
        {
            var a = activities.OfType<GitHubActivity>().FirstOrDefault() ?? new GitHubActivity(this) { Host = this };
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        void OnGitHubChanged()
        {
            // Seite „GitHub“ erscheint erst mit Token in der Seitenleiste
            if (expandedAct != null) { var key = GitHub.HasToken ? "1" : "0"; if (key != ghPageKey) { ghPageKey = key; pageCache.Clear(); Rebuild(expandedAct); } }
            else ghPageKey = GitHub.HasToken ? "1" : "0";
        }
        string ghPageKey;

        void OnRunChanged(GhRun run)
        {
            var id = "gh-run-" + run.Id;
            var pill = activities.OfType<CiActivity>().FirstOrDefault(c => c.Id == id);
            if (run.Active && Settings.GitHubCiPill)
            {
                if (pill != null) pill.Set(run);
                else Add(new CiActivity(run) { Host = this });
            }
            else if (pill != null)
            {
                pill.Finished = true;
                Relayout();
            }
        }

        void OnGitHubEvent(GhEvent e)
        {
            if (!Settings.GitHubAlerts.Contains(e.Kind)) return;   // nur auf der Seite
            Color c = e.Tone switch { "ok" => Ui.Green, "fail" => Ui.Red, "warn" => Ui.Orange, _ => Ui.Blue };
            string id = (e.Kind == "ci" ? "gh-ci-" : "gh-") + e.Key;
            Alert(id, e.Tone == "fail" ? 12 : 7, g =>
            {
                g.Banner = true;
                g.Category = "github";
                g.Glyph = e.Tone == "ok" ? "" : e.Tone == "fail" ? "" : "";
                g.IconFactory = s => Logos.GitHub(s * 0.9);
                g.Accent = c;
                g.TitleColor = e.Tone == "fail" ? Ui.Red : (Color?)null;
                g.Title = e.Title;
                g.Subtitle = e.Subtitle;
                g.TapAction = () => { if (!string.IsNullOrEmpty(e.Url)) Open(e.Url); return true; };
            });
        }

        /// <summary>Test-Route: Lauf mit Fortschritt vorführen, danach Ergebnis-Hinweis.</summary>
        async void GitHubDemo(bool fail)
        {
            GitHub.FillDemo();
            const int total = 5;
            for (int i = 0; i <= total; i++)
            {
                var run = GitHubService.DemoRun(i, total);
                if (i == total) { run.Status = "completed"; run.Conclusion = fail ? "failure" : "success"; }
                OnRunChanged(run);
                await Task.Delay(i == 0 ? 1500 : 1100);
            }
            OnGitHubEvent(new GhEvent
            {
                Kind = "ci", Key = "demo", Url = "https://github.com", Tone = fail ? "fail" : "ok",
                Title = (fail ? "CI rot" : "CI grün") + " · insel", Subtitle = "CI · main · Neue Seite „GitHub“",
            });
        }

        // =================================================================
        //  Systemmonitor
        // =================================================================
        public void ShowSystem()
        {
            var a = activities.OfType<SystemActivity>().FirstOrDefault() ?? new SystemActivity(this) { Host = this };
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        void OnSystemHigh(string what, double v)
        {
            Alert("sys-high", 8, g =>
            {
                g.Banner = true;
                g.Glyph = SystemActivity.Glyph;
                g.Accent = Ui.Orange;
                g.Title = (what == "cpu" ? "CPU" : "Arbeitsspeicher") + $" seit 1 Minute bei {Math.Round(v * 100)} %";
                g.Subtitle = "Antippen: Systemmonitor";
                g.TapAction = () => { ShowSystem(); return true; };
            });
        }

        // =================================================================
        //  Fokus-Modus
        // =================================================================
        FocusActivity focusAct;
        TimerActivity focusPomodoro;   // Fokus läuft mit einer Pomodoro-Fokusrunde
        DateTime focusStarted;
        readonly List<FocusMissed> focusMissed = new List<FocusMissed>();
        public bool FocusOn => focusAct != null || focusPomodoro != null;
        public int FocusMissedCount => focusMissed.Count;

        public void ToggleFocus()
        {
            if (FocusOn) StopFocus(true);
            else { StartFocus(Settings.FocusMinutes); if (focusAct != null) Expand(focusAct); }
        }

        /// <summary>Fokus starten (minutes 0 = ohne Ende). Mit Pomodoro: keine eigene Pille.</summary>
        public void StartFocus(int minutes, TimerActivity pomodoro = null)
        {
            if (!FocusOn) { focusMissed.Clear(); focusStarted = DateTime.Now; }
            if (pomodoro != null)
            {
                focusPomodoro = pomodoro;
                if (focusAct != null) { focusAct.Finished = true; focusAct = null; }
            }
            else if (focusAct != null) focusAct.SetMinutes(minutes);
            else
            {
                focusAct = new FocusActivity(this, minutes) { Host = this };
                Add(focusAct);
            }
            Alert("focus-on", 2.2, g =>
            {
                g.Glyph = FocusActivity.Glyph; g.Accent = FocusActivity.Tint;
                g.LeftText = "Fokus"; g.RightText = minutes > 0 ? minutes + " min" : "An";
                g.RightColor = Color.FromArgb(170, 255, 255, 255);
                g.CompactW = 220;
            });
            Relayout();
        }

        /// <summary>Fokus beenden; mit Zusammenfassung der zurückgehaltenen Hinweise.</summary>
        public void StopFocus(bool summary)
        {
            if (!FocusOn) return;
            var dur = DateTime.Now - focusStarted;
            if (focusAct != null) { focusAct.Finished = true; if (expandedAct == focusAct) expandedAct = null; }
            focusAct = null;
            focusPomodoro = null;
            var missed = focusMissed.ToList();
            focusMissed.Clear();
            Relayout();
            if (!summary) return;
            if (missed.Count == 0)
            {
                Alert("focus-done", 4, g =>
                {
                    g.Banner = true; g.Glyph = FocusActivity.Glyph; g.Accent = FocusActivity.Tint;
                    g.Title = $"Fokus vorbei · {(int)Math.Max(1, dur.TotalMinutes)} min";
                    g.Subtitle = "Nichts verpasst";
                });
                return;
            }
            var sum = new FocusSummaryActivity(this, missed, dur) { Host = this, ExpiresAt = DateTime.Now.AddMinutes(15) };
            foreach (var old in activities.OfType<FocusSummaryActivity>().ToList()) old.Finished = true;
            activities.Add(sum);
            Alert("focus-done", 10, g =>
            {
                g.Banner = true; g.Glyph = FocusActivity.Glyph; g.Accent = FocusActivity.Tint;
                g.Title = $"Fokus vorbei · {(int)Math.Max(1, dur.TotalMinutes)} min";
                g.Subtitle = "Verpasst: " + FocusSummaryActivity.Summary(missed);
                g.TapAction = () => { if (activities.Contains(sum)) Expand(sum); return true; };
            });
        }

        /// <summary>Wird dieser Hinweis gerade zurückgehalten?</summary>
        bool FocusHolds(Activity a)
        {
            if ((!FocusOn && ProfileHold == null) || a == null || !a.IsAlert || Transient(a)) return false;   // Fokus oder App-Profil (Werkzeuge.cs)
            var id = a.Id ?? "";
            if (id.StartsWith("focus") || a is HintAgainActivity { Asked: true }) return false;
            string cat = CategoryOf(a);
            // kommt immer durch: Anrufe, Timer-Ende, Claude-Erlaubnisanfragen, Akku fast leer, CI-Ergebnisse
            if (cat == "call" || cat == "timer") return false;
            if (a.Category == "claudewait" || id == "claude-wait") return false;
            if (id == "nye") return false;   // Silvester-Countdown
            if (id == "lowbat" || id == "batcrit") return false;
            if (id.StartsWith("gh-ci-")) return false;
            return Settings.FocusHold != null && Settings.FocusHold.Contains(cat);
        }

        void RememberMissed(Activity a)
        {
            string title = null, sub = null;
            if (a is GenericActivity g) { title = g.Title ?? g.LeftText; sub = g.Subtitle ?? g.RightText; }
            title ??= a.GetType().Name.Replace("Activity", "");
            // gleicher Hinweis (gleiche Id) ersetzt den alten Eintrag
            focusMissed.RemoveAll(m => m.Source != null && m.Source.Id == a.Id && !(a is GenericActivity ga && ga.Category == "message"));
            focusMissed.Add(new FocusMissed { At = DateTime.Now, Category = CategoryOf(a), Title = Ui.OneLine(title), Subtitle = Ui.OneLine(sub), Source = a });
            if (focusAct != null && currentAct == focusAct) focusAct.Update();
        }

        /// <summary>Eintrag der Zusammenfassung nochmal als Hinweis zeigen.</summary>
        public void ReplayMissed(FocusMissed m)
        {
            if (m.Source == null) return;
            m.Source.Finished = false;
            m.Source.ExpiresAt = DateTime.Now.AddSeconds(6);
            m.Source.CreatedAt = DateTime.Now;
            Collapse();
            Add(m.Source);
        }

#if LINUX
        // macOS/Linux: eigener Update-Hinweis (UpdateService, Tags mac-v… / linux-v…), öffnet die Release-Seite
        public void CheckUpdateNow() => _ = updates.CheckAsync(Settings, true);
#else
        // =================================================================
        //  Update-Hinweis (Windows-EXE)
        // =================================================================
        async Task CheckUpdateAsync(TimeSpan delay, bool force = false)
        {
            try
            {
                if (delay > TimeSpan.Zero) await Task.Delay(delay);
                var v = await AppUpdate.CheckAsync(Settings, force);
                Settings.Save();
                if (v != null) ShowUpdateAlert(v);
                else if (force) Alert("update", 3, g => { g.Glyph = ""; g.Accent = Ui.Green; g.LeftText = "Aktuell"; g.RightText = AppUpdate.CurrentText; g.RightColor = Ui.Green; g.CompactW = 230; });
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        public void CheckUpdateNow() => _ = CheckUpdateAsync(TimeSpan.Zero, true);

        void ShowUpdateAlert(string version, bool demo = false)
        {
            bool self = Settings.UpdateMode != "page" && (demo || !AppUpdate.IsDevBuild);
            Alert("update", 30, g =>
            {
                g.Banner = true;
                g.Glyph = "";
                g.Accent = Ui.Green;
                g.Title = $"Version {version} ist da";
                g.Subtitle = $"Du hast {AppUpdate.CurrentText} · " + (self ? "Jetzt aktualisieren?" : "Antippen: was ist neu");
                g.Buttons.Clear();
                g.Buttons.Add(new ActionButton(self ? "" : "", Ui.Br(Ui.Green, 90), () =>
                {
                    g.Finished = true;
                    if (demo) { Relayout(); return; }
                    if (self) _ = InstallUpdateAsync(version);
                    else Open(AppUpdate.LatestPage ?? AppUpdate.ReleasesPage);
                    Relayout();
                }));
                g.Buttons.Add(new ActionButton("", Ui.Br(Colors.White, 40), () =>
                {
                    g.Finished = true;
#if !LINUX
                    Settings.UpdateSnoozed = version + "|" + DateTime.Today.ToString("yyyy-MM-dd");
                    Settings.Save();
#endif
                    Relayout();
                }));
                g.TapAction = () => { Open(AppUpdate.LatestPage ?? AppUpdate.ReleasesPage); return true; };
            });
        }

        /// <summary>Knopf in den Einstellungen: vorige Version wieder einsetzen und neu starten.</summary>
        public void GoBackVersion()
        {
            if (AppUpdate.GoBack(Settings)) Application.Current.Shutdown();
            else Alert("update-fail", 6, g => { g.Glyph = "\uE7BA"; g.Accent = Ui.Orange; g.LeftText = "Zurück ging nicht"; g.CompactW = 260; });
        }

        async Task InstallUpdateAsync(string version)
        {
            var g = Alert("update-dl", 600, a =>
            {
                a.Banner = true; a.Glyph = ""; a.Accent = Ui.Green;
                a.Title = $"Lade Version {version} …"; a.Subtitle = "Die Island startet danach neu";
                a.Progress = 0;
            });
            bool ok = await AppUpdate.InstallAsync(p => Dispatcher.UIThread.BeginInvoke(new Action(() => { g.Progress = p; g.Refresh(); })));
            if (ok)
            {
                Settings.Save();
                Application.Current.Shutdown();
                return;
            }
            g.Finished = true;
            Alert("update-fail", 8, a =>
            {
                a.Banner = true; a.Glyph = ""; a.Accent = Ui.Orange; a.Progress = null;
                a.Title = "Selbst aktualisieren ging nicht";
                a.Subtitle = "Release-Seite ist offen – dort die neue EXE laden";
            });
            Open(AppUpdate.LatestPage ?? AppUpdate.ReleasesPage);
        }
#endif
    }
}
