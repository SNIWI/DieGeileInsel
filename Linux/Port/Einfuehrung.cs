using System;
using System.Collections.Generic;
using System.Linq;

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
    /// Einführung: beim ersten Start von selbst, sonst über Einstellungen › Allgemein (auch einzelne Kapitel) oder das Halte-Menü.
    /// Während sie läuft, ist die Island so groß wie der Bildschirm erlaubt, die Katzen warten aufs Finale,
    /// echte Hinweise warten bis danach, und die Seiten zeigen Beispieldaten (Song, GitHub, Büro).
    /// </summary>
    public partial class IslandWindow
    {
        /// <summary>Feste Bühnengröße der Einführung (wird als Ganzes vergrößert).</summary>
        public const double IntroW = 960, IntroH = 540;

        IntroActivity Intro => introActive;
        bool IntroRunning => introActive != null;
        IntroActivity introActive;
        bool introAlertsOpen, introStartedFake, introStartedGitHubDemo;
        readonly List<Activity> introHeld = new List<Activity>();
        readonly List<string> introHid = new List<string>();

        /// <summary>Vergrößerung der Bühne: so breit, wie der Bildschirm (abzüglich Rand) erlaubt, und nie höher als ~88 %.</summary>
        double IntroK
        {
            get
            {
                var r = MonRect;
                double sc = Math.Max(0.5, Scale);
                double byW = r.Width * 0.92 / IntroW;
                double byH = r.Height * 0.88 / IntroH;
                return Math.Max(0.6, Math.Min(byW, byH) / sc);
            }
        }

        /// <summary>Einführung abspielen – von vorn, ab einem Kapitel oder nur ein einzelnes Kapitel.</summary>
        public void ShowIntro(int chapter = 0, bool single = false)
        {
            var old = introActive;
            if (old != null) { old.Abort(); old.Finished = true; activities.Remove(old); if (expandedAct == old) expandedAct = null; }
            bool fresh = old == null;
            var a = new IntroActivity(this, chapter, single) { Host = this };
            introActive = a;
            if (fresh) IntroSetup();
            activities.Add(a);
            pinnedId = a.Id;
            currentKey = "";
            Relayout();
            a.Begin();
        }

        /// <summary>Bühne vorbereiten: Fenster groß, Katzen weg, Beispieldaten an.</summary>
        void IntroSetup()
        {
            var r = MonRect;
            Width = Math.Max(1600, Math.Ceiling(r.Width));
            Height = Math.Max(580, Math.Ceiling(r.Height));
            // Beispielsong statt echter Musik
            if (!Media.Fake) { introStartedFake = true; LyricsDemo(true, "none"); }
            foreach (var mid in new[] { spotifyAct?.Id ?? "spotify", "media" })   // kein Player-Kreis neben der Bühne
                if (!hidden.Contains(mid)) { hidden.Add(mid); introHid.Add(mid); }
            // GitHub mit ausgedachten Läufen, Büro mit ausgedachten Leuten
            if (!GitHub.Demo) { introStartedGitHubDemo = true; try { GitHub.FillDemo(); } catch (Exception ex) { Program.Log(ex); } }
            officeDemo = OfficeCast().Take(3).ToList();   // nur der Großraum, sonst wird das Bild zu klein
            officeDemo[0].State = OfficeState.Asking;
            officeDemo[0].Ask = "Darf ich „npm test“ ausführen?";
            officeDemo[1].State = OfficeState.Queued;
            officeDemoUntil = DateTime.Now.AddMinutes(5);
            RePlace();
            PlaceCats();
        }

        /// <summary>Einführung beenden (Überspringen, Fertig oder Zeit um) – alles kommt so zurück, wie es war.</summary>
        public void EndIntro(IntroActivity a)
        {
            a.Finished = true;
            if (introActive != a) { Relayout(); return; }
            IntroLetAlerts(false);
            introActive = null;
            if (pinnedId == a.Id) pinnedId = null;
            IntroShift(0);
            if (expandedAct == a) expandedAct = null;
            if (introStartedFake) { introStartedFake = false; LyricsDemo(false, "none"); }
            if (introStartedGitHubDemo) { introStartedGitHubDemo = false; try { GitHub.ResetToken(); } catch (Exception ex) { Program.Log(ex); } }
            officeDemo = null;
            officeVersion = -1;
            foreach (var id in introHid) hidden.Remove(id);
            introHid.Clear();
            Width = WantedW(MonRect.Width);
            Height = 580;
            currentKey = "";
            RePlace();
            UpdateHoverScale();
            PlaceCats();
            // zurückgehaltene Hinweise nachholen
            var held = introHeld.ToList();
            introHeld.Clear();
            foreach (var h in held)
            {
                if (h.ExpiresAt.HasValue && h.ExpiresAt < DateTime.Now.AddSeconds(3)) h.ExpiresAt = DateTime.Now.AddSeconds(5);
                Add(h);
            }
        }

        /// <summary>Hat die Einführung die Bühne verloren (Klick daneben, Verschieben, Gedrückthalten, Vollbild, andere Seite),
        /// ist sie zu Ende. Sonst blieben Beispieldaten an und Hinweise zurückgehalten, bis die Island neu startet.</summary>
        void IntroTick()
        {
            if (introActive == null || expandedAct == introActive || mouseDown || rightDown || dragging) return;
            introActive.Close();
        }

        /// <summary>Echte Hinweise während der Einführung zurückhalten – außer in den Live-Kapiteln, die selbst welche zeigen.</summary>
        bool IntroHolds(Activity a)
        {
            if (introActive == null || introAlertsOpen || a is IntroActivity || !a.IsAlert) return false;
            introHeld.RemoveAll(x => x.Id == a.Id);
            introHeld.Add(a);
            return true;
        }

        // ---- Haken für IntroActivity ----

        public bool IntroExpanded(IntroActivity a) => expandedAct == a;
        DateTime introLiveSince = DateTime.MaxValue;

        /// <summary>Live-Kapitel: Hinweise durchlassen. Beim Schließen verschwinden alle Beispiele, die dabei entstanden sind,
        /// samt Warteschlange – sonst drängten sie sich später vor das nächste Kapitel.</summary>
        public void IntroLetAlerts(bool open)
        {
            if (open == introAlertsOpen) return;
            introAlertsOpen = open;
            if (open) { introLiveSince = DateTime.Now; return; }
            var since = introLiveSince;
            introLiveSince = DateTime.MaxValue;
            foreach (var x in activities.Where(x => x.CreatedAt >= since && !(x is IntroActivity) && x != mediaAct && x != spotifyAct).ToList())
                RemoveInternal(x);
            alertQueue.RemoveAll(q => q.queued >= since);
            currentKey = "";
            Relayout();
        }
        public void IntroExpand(IntroActivity a) { pinnedId = a.Id; Expand(a); }
        public void IntroRebuild(IntroActivity a) { currentKey = ""; Rebuild(a); }

        public void IntroCollapse(IntroActivity a)
        {
            pinnedId = a.Id;
            if (expandedAct == a) { expandedAct = null; collapseTimer.Stop(); }
            currentKey = "";
            Relayout();
            UpdateHoverScale();
        }

        /// <summary>Island nach unten fallen lassen und zurückfedern (dy in Pixeln, 0 = zurück).</summary>
        public void IntroShift(double dy)
        {
            if (Ui.ReduceMotion || (dy == 0 && pillShift.Y == 0))
            {
                pillShift.BeginAnimation(TranslateTransform.YProperty, null);
                pillShift.Y = 0;
                return;
            }
            IEasingFunction ease = dy > 0 ? new BounceEase { Bounces = 2, Bounciness = 2.5, EasingMode = EasingMode.EaseOut }
                                          : new BackEase { Amplitude = 0.6, EasingMode = EasingMode.EaseOut };
            pillShift.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(dy, TimeSpan.FromMilliseconds(dy > 0 ? 560 : 420)) { EasingFunction = ease });
        }

        /// <summary>Echte Seite für die Einführung bauen – eigene Instanzen mit Beispieldaten, ohne KI-Verlauf oder echte Songs.</summary>
        public (Control, Activity) IntroPage(string key)
        {
            Activity act = key switch
            {
                "player" => new MediaActivity(Media, Audio),
                "dashboard" => new DashboardActivity(this),
                "ai" => new AiActivity(this),
                "weather" => new WeatherActivity(this),
                "github" => new GitHubActivity(this),
                "system" => new SystemActivity(this),
                "office" => new OfficeActivity(this),
                _ => null
            };
            if (act == null) return (null, null);
            act.Host = this;
            (act as OfficeActivity)?.Measure();
            Control el = null;
            try { el = act.BuildExpanded(); }
            catch (Exception ex) { Program.Log(ex); }
            return (el, act);
        }

        /// <summary>Beim allerersten Start: kurz warten, bis die Island steht, dann vorstellen. true = läuft.</summary>
        bool MaybeFirstIntro()
        {
            if (Settings.IntroSeen) return false;
            Settings.IntroSeen = true;
            Settings.Save();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
            t.Tick += (s, e) => { t.Stop(); ShowIntro(); };
            t.Start();
            return true;
        }
    }
}
