using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using Avalonia.Threading;

namespace DynamicIsland
{
    /// <summary>Farben mischen (unter Windows in Effekte/Zelda/Palette.cs).</summary>
    public static class Farben
    {
        public static Color Mische(Color a, Color b, double t)
        {
            if (t <= 0) return a;
            if (t >= 1) return b;
            byte M(byte x, byte y) => (byte)Math.Round(x + (y - x) * t);
            return Color.FromArgb(M(a.A, b.A), M(a.R, b.R), M(a.G, b.G), M(a.B, b.B));
        }
    }

    /// <summary>
    /// Alle Animationen nacheinander (Einstellungen › Animationen › „Alle abspielen“) und der Ablauf für die Vorführung der Kreise.
    /// Gezeigt wird, was es unter Linux gibt: Notch und Laptop-Animationen fehlen hier.
    /// </summary>
    public sealed partial class IslandWindow
    {
        DispatcherTimer animTour;
        int animTourStep;

        /// <summary>Läuft gerade die Vorführung aller Animationen?</summary>
        public bool AnimTourRunning => animTour != null && !ringTour;
        public int AnimTourCount => AnimTourSteps().Count;
        /// <summary>Fortschritt für die Einstellungen: Schritt (ab 1), Anzahl, Name – (0, n, null) = fertig/abgebrochen.</summary>
        public event Action<int, int, string> AnimTourProgress;

        List<(string Name, double Secs, Action Run)> AnimTourSteps() => FreeLightSteps().Concat(new List<(string, double, Action)>
        {
            ("Licht: Umlauf", 3.4, () => Glow(Ui.Accent, "orbit")),
            ("Licht: Schein", 2.0, () => Glow(Ui.Accent, "halo")),
            ("Licht: Glanz", 1.6, () => Glow(Ui.Accent, "shine")),
            ("Licht: Rahmen", 2.0, () => Glow(Ui.Accent, "ring")),
            ("Hüpfen", 1.4, Bounce),
            ("Licht + Hüpfen", 3.4, () => Celebrate(Ui.Accent, null, true, "glow,bounce")),
            ("Claude ist fertig", 5.5, () => PreviewAlert("claude")),
            ("Gerät verbunden", 4.5, () => PreviewAlert("device")),
            ("Nachricht", 4.5, () => PreviewAlert("message")),
            ("Timer abgelaufen", 4.5, () => TestEvent("timer", EventColor("timer", Ui.Orange))),
            ("Download fertig", 4.5, () => TestEvent("download", EventColor("download", Ui.Green))),
            ("Kopiert", 3.5, () => TestEvent("copy", EventColor("copy", Ui.Teal))),
            ("Aufladen", 5.0, () => ShowChargingAlert(true, 78)),
            ("Akkubetrieb", 4.0, () => ShowChargingAlert(false, 78)),
            ("Licht nach Akkustand", 4.5, () => PreviewBatteryGlow(20)),
        }).Concat(RingTourSteps(false)).ToList();

        /// <summary>
        /// Prüfbilder, nur von eigenen Fenstern: /test?event=snap&amp;path=Bild.png[&amp;high=620][&amp;bg=%23505058] = Island,
        /// /test?event=setupsnap&amp;path=… = Einstellungen. /test?event=tour spielt alle Animationen ab, /test?event=light&amp;kind=… ein einzelnes Licht.
        /// </summary>
        bool SnapTest(string evt, System.Collections.Specialized.NameValueCollection q)
        {
            if (PeekTestRoute(evt, q)) return true;   // Drueberfahren.cs
            if (evt == "tour") { PlayAllAnimations(); return true; }
            if (evt == "intro") { ShowIntro(int.TryParse(q["chapter"], out var ch) ? Math.Max(0, ch) : 0, q["single"] == "1"); return true; }   // Einführung ab Kapitel 0–15
            if (evt == "light") { ShowLight(q["kind"] ?? "", Ui.Accent); return true; }   // ein Licht vorführen: kind=lichtstoss|bluetenfest|…
            if (evt == "last" && q["path"] is string log) { System.IO.File.WriteAllText(log, "Animationen:\n" + WpfAnimation.Running() + "\nJedes Bild:\n" + CompositionTarget.Running() + "\n"); return true; }   // Was kostet gerade Leistung?
            if (evt != "snap" && evt != "setupsnap" || string.IsNullOrEmpty(q["path"])) return false;
            if (evt == "snap")
            {
                if (SeasonShot(q["bg"], double.TryParse(q["high"], out var h) ? h : 620) is { } shot) Shelf.SavePng(shot, q["path"]);
                return true;
            }
            if (setupWin?.Content is not Avalonia.Controls.Control all || all.Bounds.Width < 1) return true;
            var rt = new Avalonia.Media.Imaging.RenderTargetBitmap(new Avalonia.PixelSize((int)all.Bounds.Width, (int)all.Bounds.Height), new Avalonia.Vector(96, 96));
            using (var dc = rt.CreateDrawingContext())
            {
                dc.DrawRectangle(setupWin.Background, null, new Avalonia.Rect(all.Bounds.Size));   // Grund des Fensters
                DrawTree(dc, all);
            }
            Shelf.SavePng(rt, q["path"]);
            return true;
        }

        /// <summary>Alle Animationen nacheinander abspielen – erneut aufrufen bricht ab.</summary>
        public void PlayAllAnimations() => PlayTour(AnimTourSteps(), false);

        void PlayTour(List<(string Name, double Secs, Action Run)> steps, bool rings)
        {
            if (animTour != null)
            {
                bool same = ringTour == rings;
                StopAnimationTour();
                if (same) return;
            }
            ringTour = rings;
            animTourStep = 0;
            lastActive = DateTime.Now;
            animTour = new DispatcherTimer();
            DateTime minUntil = DateTime.MinValue, idleSince = DateTime.MinValue;
            void Next()
            {
                if (animTour == null) return;
                if (animTourStep >= steps.Count) { StopAnimationTour(); return; }
                var (name, secs, run) = steps[animTourStep++];
                lastActive = DateTime.Now;
                if (tucked) SetTucked(false);
                EndRingDemos();
                try { run(); } catch (Exception ex) { Program.Log(ex); }
                AnimTourProgress?.Invoke(animTourStep, steps.Count, name);
                // Mindestzeit, danach warten, bis Hinweis und Licht wirklich fertig sind (höchstens 12 s länger)
                minUntil = DateTime.Now.AddSeconds(Math.Max(1.2, secs - 1.5));
                idleSince = DateTime.MinValue;
                animTour.Interval = TimeSpan.FromMilliseconds(200);
                animTour.Start();
            }
            animTour.Tick += (s, e) =>
            {
                var now = DateTime.Now;
                if (now < minUntil) return;
                if (AnimBusy() && now < minUntil.AddSeconds(12)) { idleSince = DateTime.MinValue; return; }
                if (idleSince == DateTime.MinValue) idleSince = now;
                if ((now - idleSince).TotalMilliseconds < 450) return;   // kurze Pause zwischen zwei Schritten
                animTour.Stop();
                Next();
            };
            Next();
        }

        /// <summary>Läuft gerade noch etwas Sichtbares?</summary>
        bool AnimBusy()
        {
            var now = DateTime.Now;
            if (alertQueue.Count > 0 || ringHints.Count > 0) return true;
            if (activities.Any(x => x.IsAlert && !Transient(x) && !x.Finished && (!x.ExpiresAt.HasValue || x.ExpiresAt > now))) return true;
            return pillStage.Lit || pillStage.Until > now || pillStage.Wait != null;
        }

        public void StopAnimationTour()
        {
            if (animTour == null) return;
            animTour.Stop();
            animTour = null;
            EndRingDemos();
            if (ringTour) TestApi("/test?event=free&off=1");   // „Morgen frei“ endet mit
            AnimTourProgress?.Invoke(0, AnimTourSteps().Count, null);
        }
    }
}
