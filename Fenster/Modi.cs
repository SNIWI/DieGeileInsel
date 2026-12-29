using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace DynamicIsland
{
    // Modi (früher Fokus und App-Profile): starten, beenden, von selbst wechseln, Hinweise zurückhalten, AirPods und Aussehen.
    // Die Regeln stehen ohne Oberfläche in Services/Modi.cs.
    public partial class IslandWindow
    {
        FocusActivity focusAct;
        TimerActivity focusPomodoro;   // läuft mit einer Pomodoro-Fokusrunde, ohne eigene Pille
        DateTime focusStarted;
        readonly List<FocusMissed> focusMissed = new List<FocusMissed>();
        readonly ModeAuto modeAuto = new ModeAuto();
        IslandMode mode;
        bool modeByHand;
        string lastExe;
        bool lastFull;
        ModeContext modeFake;   // Test-Route: vorgetäuschte Uhrzeit, App, Termin

        /// <summary>Der laufende Modus; null = keiner.</summary>
        public IslandMode ActiveMode => mode;
        public bool FocusOn => mode != null;
        public int FocusMissedCount => focusMissed.Count;
        /// <summary>Katzen schlafen, solange der Modus es will.</summary>
        bool ModeCats => mode?.CatsSleep == true;
        /// <summary>Ruhiger Modus (hält Nachrichten zurück): Dann pausiert auch die Deko. In „Freizeit“ bleibt sie.</summary>
        bool ModeQuiet => mode != null && mode.Hold.Contains("message");

        // ---------------- Starten und beenden ----------------
        /// <summary>Kachel, Kürzel und API: aus, wenn einer läuft, sonst der zuletzt benutzte.</summary>
        public void ToggleFocus()
        {
            if (FocusOn) StopFocus(true);
            else { StartMode(Settings.LastMode); if (focusAct != null) Expand(focusAct); }
        }

        /// <summary>Früherer Fokus (API /focus, Pomodoro): startet „Arbeiten“. Läuft schon ein Modus, bleibt er.</summary>
        public void StartFocus(int minutes, TimerActivity pomodoro = null)
        {
            if (pomodoro != null && FocusOn && focusPomodoro == null) return;
            StartMode("arbeit", minutes, pomodoro: pomodoro);
        }

        /// <summary>Modus einschalten; minutes -1 = seine eigene Dauer, 0 = ohne Ende. Läuft ein anderer, wird gewechselt.</summary>
        public void StartMode(string key, int minutes = -1, bool auto = false, TimerActivity pomodoro = null)
        {
            var m = ModeRules.Find(Settings, key) ?? ModeRules.Find(Settings, "arbeit");
            if (m == null) return;
            if (minutes < 0) minutes = auto ? 0 : m.Minutes;
            if (mode == null) focusMissed.Clear();   // beim Wechseln warten die Hinweise weiter
            bool same = mode == m;
            if (!same) focusStarted = DateTime.Now;
            mode = m;
            modeByHand = !auto;
            focusPomodoro = pomodoro;
            if (!auto && pomodoro == null && Settings.LastMode != m.Key) { Settings.LastMode = m.Key; Settings.Save(); }
            if (focusAct != null && (pomodoro != null || focusAct.Mode != m || focusAct.Auto != auto)) { focusAct.Finished = true; activities.Remove(focusAct); if (expandedAct == focusAct) expandedAct = null; focusAct = null; }
            if (pomodoro == null)
            {
                if (focusAct != null) focusAct.SetMinutes(minutes);
                else
                {
                    focusAct = new FocusActivity(this, m, minutes, auto) { Host = this };
                    if (auto) focusAct.SetEnd(ModeRules.WindowEnd(m, ModeNow));
                    Add(focusAct);
                }
            }
            if (!same) { ModePodsStart(); ModeLook(); }
            var end = focusAct?.Ends;
            ModeAlert("focus-on", 2.4, g =>
            {
                g.LeftText = m.Name;
                g.RightText = auto && end.HasValue ? "bis " + end.Value.ToString("HH:mm") : minutes > 0 ? minutes + " min" : "An";
                g.RightColor = Color.FromArgb(170, 255, 255, 255);
                g.CompactW = 250;
            });
            Relayout();
            if (!same) ModeLight(m);   // Kraefte.cs
        }

        /// <summary>Modus beenden; auf Wunsch mit der Liste der zurückgehaltenen Hinweise.</summary>
        public void StopFocus(bool summary)
        {
            if (mode == null) return;
            var m = mode;
            var dur = DateTime.Now - focusStarted;
            if (focusAct != null) { focusAct.Finished = true; if (expandedAct == focusAct) expandedAct = null; }
            focusAct = null;
            focusPomodoro = null;
            mode = null;
            modeAuto.Stopped(m.Key);
            ModePodsBack();
            ModeLook();
            var missed = focusMissed.ToList();
            focusMissed.Clear();
            Relayout();
            if (!summary) return;
            string title = $"{m.Name} vorbei · {ModeTime(dur)}";
            if (missed.Count == 0) { ModeAlert("focus-done", 4, g => { g.Banner = true; g.Title = title; g.Subtitle = "Nichts verpasst"; }, m); return; }
            var sum = new FocusSummaryActivity(this, m, missed, dur) { Host = this, ExpiresAt = DateTime.Now.AddMinutes(15) };
            foreach (var old in activities.OfType<FocusSummaryActivity>().ToList()) old.Finished = true;
            activities.Add(sum);
            ModeAlert("focus-done", 10, g =>
            {
                g.Banner = true; g.Title = title;
                g.Subtitle = "Verpasst: " + FocusSummaryActivity.Summary(missed);
                g.TapAction = () => { if (activities.Contains(sum)) Expand(sum); return true; };
            }, m);
        }

        static string ModeTime(TimeSpan t) => t.TotalMinutes < 90 ? (int)Math.Max(1, t.TotalMinutes) + " min" : $"{(int)t.TotalHours} h {t.Minutes:00}";

        void ModeAlert(string id, double seconds, Action<GenericActivity> setup, IslandMode of = null)
        {
            var m = of ?? mode;
            var tone = ModeArt.Tone(m);
            Alert(id, seconds, g =>
            {
                g.Glyph = FocusActivity.Glyph; g.Accent = tone; g.TapAction = null;
                g.IconFactory = size => size < 24 ? ModeArt.Icon(m.Icon, size + 2, Ui.Br(tone)) : ModeArt.Badge(m.Icon, tone, size);
                g.LayoutZ = ModeArt.LayoutZ(m.Icon);
                setup(g);
            });
        }

        // ---------------- Seiten ----------------
        /// <summary>Kachel „Modi“: läuft einer, seine Seite, sonst die Auswahl.</summary>
        public void ShowModes() { if (focusAct != null && activities.Contains(focusAct)) Expand(focusAct); else ShowModePicker(); }
        public void ShowModePicker()
        {
            var a = activities.OfType<ModesActivity>().FirstOrDefault() ?? new ModesActivity(this) { Host = this };
            if (activities.Contains(a)) Rebuild(a); else Add(a);
            Expand(a);
        }

        /// <summary>„+“: eigenen Modus anlegen und gleich in den Einstellungen öffnen.</summary>
        public void NewMode()
        {
            var m = ModeRules.Add(Settings);
            if (m == null) return;
            Settings.Save();
            SetupWindow.ModeKey = m.Key;
            OpenSetup("focus");
        }

        // ---------------- Von selbst ----------------
        DateTime ModeNow => modeFake?.Now ?? DateTime.Now;

        ModeContext ModeSituation()
        {
            if (modeFake != null) return modeFake;
            var c = new ModeContext { Now = DateTime.Now };
            if (Settings.Modes.Any(m => m.AutoApps || m.Full != ""))
            {
                // Island oder Einstellungen vorne: Es gilt weiter, was davor war
                if (ForegroundExe() is string exe) { lastExe = exe; lastFull = Native.IsForegroundFullscreen(hwnd); }
                c.Exe = lastExe; c.Fullscreen = lastFull;
            }
            if (Settings.Modes.Any(m => m.AutoCalendar))
                c.Events = Calendar.Events.Where(e => !e.AllDay && e.Start <= c.Now && e.End > c.Now).Select(e => e.Title ?? "").ToList();
            return c;
        }

        /// <summary>Jede Sekunde: passt ein Modus von selbst, sind die AirPods inzwischen da, läuft die Pomodoro-Runde noch?</summary>
        void ModeTick()
        {
            if (IntroRunning) return;
            if (focusPomodoro != null && (focusPomodoro.Finished || !activities.Contains(focusPomodoro))) StopFocus(true);   // Runde abgebrochen
            var c = ModeSituation();
            var (fit, why) = ModeRules.Pick(Settings.Modes, c);
            var step = modeAuto.Step(fit?.Key, why, mode != null && modeByHand, DateTime.Now);
            if (step == "") StopFocus(true);
            else if (step != null) StartMode(step, auto: true);
            else if (focusAct?.Auto == true) focusAct.SetEnd(why == "time" && fit == mode ? ModeRules.WindowEnd(mode, c.Now) : null);
            ModePodsApply();
            ModeLook();
        }

        // ---------------- Hinweise ----------------
        /// <summary>So sieht der Modus einen Hinweis.</summary>
        ModeHint ModeHintOf(Activity a)
        {
            var id = a.Id ?? "";
            var g = a as GenericActivity;
            string cat = CategoryOf(a);
            return new ModeHint
            {
                Category = cat, Call = cat == "call", App = g?.FromApp ?? "", Sender = g?.FromWho ?? "",
                // Claude wartet auf dich, CI-Ergebnisse
                Urgent = a.Category == "claudewait" || id == "claude-wait" || id.StartsWith("gh-ci-"),
                // eigene Meldungen, selbst Angetipptes, Silvester, Akku fast leer, eben umgeschaltete AirPods
                Always = id.StartsWith("focus") || a is HintAgainActivity { Asked: true } || id is "nye" or "lowbat" or "batcrit" or "airpods-mode",
            };
        }

        /// <summary>Wird dieser Hinweis gerade zurückgehalten?</summary>
        bool FocusHolds(Activity a) => mode != null && a != null && a.IsAlert && !Transient(a) && ModeRules.Holds(mode, ModeHintOf(a));

        /// <summary>Licht und Hüpfen zu einem Ereignis, dessen Hinweis der Modus zurückhält.</summary>
        bool ModeHoldsEvent(string evt, bool waits)
        {
            if (mode == null || evt == null) return false;
            string cat = evt switch { "reminder" => "reminder", "device" => "device", "copy" => "copy", "download" => "download", "claude" => "claude", "obsidian" => "other", _ => null };
            return cat != null && ModeRules.Holds(mode, new ModeHint { Category = cat, Urgent = cat == "claude" && waits });
        }

        /// <summary>Absender mit allem, was nach einem Namen aussieht: Titel und bei Gruppen „Mia: Hallo“ der Anfang der Nachricht.</summary>
        static string WhoWrote(string title, string body)
        {
            int i = body?.IndexOf(':') ?? -1;
            return title + (i > 0 && i <= 40 ? "\n" + body.Substring(0, i) : "");
        }

        void RememberMissed(Activity a)
        {
            string title = null, sub = null, cat = CategoryOf(a);
            if (a is GenericActivity g) { title = g.Title ?? g.LeftText; sub = g.Subtitle ?? g.RightText; }
            title ??= a.GetType().Name.Replace("Activity", "");
            // gleicher Hinweis (gleiche Id) ersetzt den alten Eintrag, Nachrichten und Anrufe zählen einzeln
            if (cat is not ("message" or "call")) focusMissed.RemoveAll(m => m.Source != null && m.Source.Id == a.Id);
            focusMissed.Add(new FocusMissed { At = DateTime.Now, Category = cat, Title = Ui.OneLine(title), Subtitle = Ui.OneLine(sub), Source = a });
            if (focusAct != null) focusAct.Update();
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

        // ---------------- AirPods ----------------
        byte podsWant, podsBefore, podsSet;   // 0 = nichts

        void ModePodsStart()
        {
            podsWant = PodMode.Parse(mode.AirPods) ?? 0;
            if (podsWant == 0) ModePodsBack();   // Wechsel in einen Modus ohne Wunsch: zurück auf den Stand davor
            else ModePodsApply();
        }

        /// <summary>Einmal pro Modus umschalten, auch wenn die AirPods erst später verbunden werden. Danach darfst du frei wählen.</summary>
        void ModePodsApply()
        {
            var aap = AirPods?.Aap;
            if (podsWant == 0 || mode == null || aap == null || !Settings.AirPodsEnabled || !aap.Connected || aap.ListeningMode is not byte now || now == 0) return;
            byte want = podsWant;
            podsWant = 0;
            if (!PodModels.Modes(aap.Can).Any(x => x.Mode == want)) return;   // kann dieses Modell nicht
            if (podsBefore == 0) podsBefore = now;
            podsSet = want;
            if (now != want) _ = aap.SetListeningModeAsync(want);
        }

        /// <summary>Zurück auf den Modus von vorher – aber nur, wenn du inzwischen nichts anderes gewählt hast.</summary>
        void ModePodsBack()
        {
            var aap = AirPods?.Aap;
            if (podsBefore != 0 && podsBefore != podsSet && aap?.Connected == true && aap.ListeningMode == podsSet) _ = aap.SetListeningModeAsync(podsBefore);
            podsWant = podsBefore = podsSet = 0;
        }

        // ---------------- Aussehen ----------------
        double modeOpacity = 1;

        /// <summary>Gedimmt nur, solange nichts los ist: Maus drauf, offene Seite und Hinweise sind normal hell.</summary>
        void ModeLook()
        {
            bool busy = hovering || catsHover || expandedAct != null || ringHints.Count > 0 || activities.Any(a => a.IsAlert && !a.Finished);
            double to = mode?.Dim == true && !busy ? 0.42 : 1;
            if (rootGrid == null || Math.Abs(to - modeOpacity) < 0.01) return;
            modeOpacity = to;
            rootGrid.BeginAnimation(OpacityProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 1 : ShapeMotion.Ms(true))) { EasingFunction = ShapeMotion.SmoothEase });
        }

        /// <summary>„Versteckt sich“: Laufende Dinge halten die Insel nicht mehr oben, nur du und Hinweise, die durchkommen.</summary>
        bool ModeHides => mode?.Hide == true;
        bool ModeHideBusy() => hovering || mouseDown || rightDown || menuOpen || expandedAct != null || catsHover || (setupWin != null && setupWin.IsActive)
                               || ringHints.Count > 0 || RingHovered || activities.Any(a => a.IsAlert && !a.Finished) || CursorInZone();

        /// <summary>„Keine Kreise“: Nur Anrufe, Timer und der Modus selbst bleiben.</summary>
        void ModeRings(List<Activity> rings)
        {
            if (mode?.RingsOff == true) rings.RemoveAll(a => LiveKey(a) is not ("call" or "timer" or "stopwatch" or "focus") && !ringHints.ContainsKey(a));
        }

        /// <summary>Erste Seite des Modus, wenn es sie gibt.</summary>
        bool OpenModePage()
        {
            var k = mode?.FirstPage;
            if (string.IsNullOrEmpty(k) || k == "dashboard") return false;
            if (!PageKeys().Contains(k) && (k is "github" or "ai" or "office" or "player" || !PanelKeys.Contains(k) && ToolPage(k) == null)) return false;
            OpenPage(k);
            return true;
        }

        // ---------------- Vorführen ----------------
        /// <summary>
        /// ?event=mode: &amp;key=lernen startet (&amp;min=50), &amp;stop=1, &amp;open=pick|run öffnet die Seiten, &amp;own=4 legt eigene an, &amp;edit=lernen wählt ihn in den Einstellungen, &amp;people=Mia und &amp;auto=time|apps|full|calendar richten ihn ein.
        /// &amp;at=22:30 (&amp;day=1–7), &amp;exe=…, &amp;full=1, &amp;title=… täuschen die Lage vor (&amp;real=1 beendet das). &amp;from=Mia&amp;app=Teams&amp;text=… schickt eine erfundene
        /// Nachricht (&amp;call=1 Anruf). &amp;info=Pfad hängt den Zustand an eine Datei an.
        /// </summary>
        bool ModeTest(string evt, NameValueCollection q)
        {
            if (evt != "mode") return false;
            var m = ModeRules.Find(Settings, q["key"]);
            if (int.TryParse(q["own"], out var more)) for (int i = 0; i < more; i++) if (ModeRules.Add(Settings) is { } fresh) SetupWindow.ModeKey = fresh.Key;   // eigene Modi anlegen
            if (q["edit"] != null) SetupWindow.ModeKey = q["edit"];   // diesen in den Einstellungen zeigen
            if (m != null)
            {
                if (q["people"] != null) { m.People.Clear(); m.People.AddRange(q["people"].Split(',', StringSplitOptions.RemoveEmptyEntries)); }
                if (q["auto"] != null) { m.AutoTime = q["auto"] == "time"; m.AutoApps = q["auto"] == "apps"; m.AutoCalendar = q["auto"] == "calendar"; m.Full = q["auto"] == "full" ? q["kind"] ?? "game" : ""; if (q["apps"] != null) m.StartApps = q["apps"].Split(',').ToList(); }
                else StartMode(m.Key, int.TryParse(q["min"], out var min) ? min : -1);
            }
            if (q["at"] != null || q["exe"] != null || q["title"] != null)
            {
                var day = DateTime.Today;
                if (int.TryParse(q["day"], out var wd)) while ((day.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)day.DayOfWeek) != wd) day = day.AddDays(1);
                modeFake = new ModeContext { Now = day + (ModeRules.Clock(q["at"]) ?? DateTime.Now.TimeOfDay), Exe = q["exe"], Fullscreen = q["full"] == "1", Events = q["title"] is string t ? new List<string> { t } : new List<string>() };
            }
            if (q["real"] == "1") modeFake = null;
            if (q["from"] != null) ShowMessage(q["app"] ?? "Teams", q["from"], q["call"] == "1" ? "Eingehender Anruf" : q["text"] ?? "Hast du kurz Zeit?", null, null);
            if (q["stop"] == "1") StopFocus(true);
            if (q["open"] == "pick") ShowModePicker(); else if (q["open"] == "run") ShowModes(); else if (q["open"] == "start") { Collapse(); ExpandStart(); }
            if (q["info"] is string path)
                File.AppendAllText(path, System.Text.Json.JsonSerializer.Serialize(new
                {
                    modus = mode?.Key, vonHand = modeByHand, ende = focusAct?.Ends?.ToString("HH:mm", CultureInfo.InvariantCulture), warten = focusMissed.Select(x => x.Category + ": " + x.Title),
                    hinweise = activities.Where(a => a.IsAlert && !a.Finished).Select(a => a.Id), offen = expandedAct?.Id, versteckt = tucked, hell = modeOpacity, kreise = ringsRight.Concat(ringsLeft).Select(a => a.Id),
                    katzen = catViews.Select(c => c.Sleeping), airpods = PodMode.Key(AirPods?.Aap.ListeningMode ?? 0), mitte = pill?.PointToScreen(new Point(pill.ActualWidth / 2, 0)).X,
                }) + "\n");
            return true;
        }
    }
}
