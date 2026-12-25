using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace DynamicIsland
{
    /// <summary>
    /// Hinweise schlummern und Verlauf: Mit der Maus auf einem Hinweis erscheint rechts ein Mond, dahinter 10 Min, 1 Std und Morgen.
    /// Geschlummertes liegt verschlüsselt im Datenordner (Services/Schlummern.cs), der Verlauf nur im Arbeitsspeicher.
    /// </summary>
    public partial class IslandWindow
    {
        // ---------------- Verlauf ----------------
        const int HintMax = 60;
        static readonly string[] HintKinds = { "message", "claude", "reminder", "download", "github", "timer", "call", "device" };
        static readonly string[] HintIds = { "lowbat", "batcrit", "batfull", "update", "sys-high", "free-tomorrow" };
        readonly List<HintCopy> hintLog = new List<HintCopy>();
        List<HintCopy> hintDemo;
        List<SnoozedHint> snoozeDemo;
        int hintsVersion;
        DateTime hintMute;   // Vorschauen aus den Einstellungen gehören nicht in den Verlauf

        public List<HintCopy> HintList => hintDemo ?? (Demo ? new List<HintCopy>() : hintLog.Where(c => c.At.Date == DateTime.Today).ToList());
        public List<SnoozedHint> SnoozedList => (snoozeDemo ?? (Demo ? new List<SnoozedHint>() : snoozed)).OrderBy(h => h.Due).ToList();
        public string HintsState => hintsVersion + "|" + DateTime.Now.ToString("HHmm");

        static HintCopy CopyHint(Activity a)
        {
            if (a is HintAgainActivity again) return again.Copy;
            var c = new HintCopy { At = DateTime.Now, Id = a.Id ?? "", Category = CategoryOf(a), EventAt = a.EventAt, Source = new WeakReference(a) };
            if (a is GenericActivity g)
            {
                c.Title = g.Title ?? g.LeftText; c.Sub = g.Subtitle ?? g.RightText;
                c.Glyph = g.Glyph; c.GlyphFont = g.GlyphFont; c.Accent = g.Accent; c.Icon = g.IconFactory; c.Tap = g.TapAction;
                if (c.Category == "message") c.Buttons = g.Buttons.ToList();   // „Antworten“ bleibt auch später
            }
            else if (a is SpotlightActivity s)
            {
                c.Title = s.TitleText; c.Sub = s.SubText; c.Accent = s.Tint; c.Tap = s.Tap;
                c.Glyph = FocusSummaryActivity.CatGlyph(c.Category); c.GlyphFont = Ui.IconFont;
                if (c.Category == "claude") c.Icon = size => Logos.Claude(size);
            }
            else return null;
            c.Title = Ui.OneLine(c.Title); c.Sub = Ui.OneLine(c.Sub);
            return string.IsNullOrWhiteSpace(c.Title) ? null : c;
        }

        /// <summary>Jeder neue Hinweis kommt hier vorbei, auch wenn er wartet oder vom Fokus zurückgehalten wird.</summary>
        void RememberHint(Activity a)
        {
            if (!a.IsAlert || a is HintAgainActivity || !Settings.HintLog || Demo || IntroRunning || Transient(a) || DateTime.Now < hintMute) return;
            string cat = CategoryOf(a), id = a.Id ?? "";
            if (id == "nye") return;   // der Countdown zählt jede Sekunde
            if (Array.IndexOf(HintKinds, cat) < 0 && Array.IndexOf(HintIds, id) < 0) return;
            if (cat is "message" or "call" && !Settings.MessageHistory) return;   // wer keinen Nachrichten-Verlauf will, bekommt hier auch keinen
            var c = CopyHint(a);
            if (c == null) return;
            var last = hintLog.FirstOrDefault(x => ReferenceEquals(x.Source?.Target, a));
            if (last != null && last.Title == c.Title && last.Sub == c.Sub) return;   // derselbe Hinweis rückt nur nach
            hintLog.Insert(0, c);
            hintLog.RemoveAll(x => x.At.Date != DateTime.Today);
            if (hintLog.Count > HintMax) hintLog.RemoveRange(HintMax, hintLog.Count - HintMax);
            hintsVersion++;
        }

        public void ClearHints()
        {
            if (hintDemo != null) hintDemo = new List<HintCopy>(); else hintLog.Clear();
            hintsVersion++;
        }

        public void SetHintLog(bool on)
        {
            Settings.HintLog = on;
            if (!on) hintLog.Clear();
            hintsVersion++;
            Settings.Save();
        }

        public void ShowHints()
        {
            var a = activities.OfType<HintsActivity>().FirstOrDefault() ?? new HintsActivity(this) { Host = this };
            if (activities.Contains(a)) Rebuild(a); else Add(a);
            Expand(a);
        }

        /// <summary>Einen Hinweis noch einmal zeigen (Verlauf oder nach dem Schlummern).</summary>
        public void ShowHintAgain(HintCopy c, double seconds = 8, string sub = null, bool asked = true, SnoozedHint from = null)
        {
            if (expandedAct != null) Collapse();
            if (sub == null && c.EventAt != null) sub = Snooze.SubText(new SnoozedHint { Category = c.Category, Title = c.Title, Sub = c.Sub, At = c.At, EventAt = c.EventAt }, DateTime.Now);   // „in 15 Minuten“ stimmt später nicht mehr
            var g = new HintAgainActivity
            {
                Copy = c, Asked = asked, From = from, Host = this, Id = "again-" + Guid.NewGuid().ToString("N"), Category = c.Category, IsAlert = true, Expandable = false,
                Banner = true, CompactW = 400, Title = c.Title, Subtitle = sub ?? c.Sub, Glyph = c.Glyph, GlyphFont = c.GlyphFont ?? Ui.IconFont,
                Accent = c.Accent, IconFactory = c.Icon, EventAt = c.EventAt, ExpiresAt = DateTime.Now.AddSeconds(seconds)
            };
            foreach (var b in c.Buttons ?? new List<ActionButton>())
            {
                var old = b;
                g.Buttons.Add(new ActionButton(b.Glyph, b.Background, () => { g.Finished = true; old.Click?.Invoke(); Relayout(); }, b.Font));
            }
            g.TapAction = () =>
            {
                g.Finished = true;
                bool done = true;
                if (c.Tap != null) done = c.Tap(); else OpenHintPage(c.Category);
                Relayout();
                return done;
            };
            Add(g);
        }

        /// <summary>Nach einem Neustart ist die Aktion des Originals weg: dann öffnet sich die passende Seite.</summary>
        void OpenHintPage(string category)
        {
            switch (category)
            {
                case "message": ShowMessageHistory(); break;
                case "reminder": ShowCalendar(); break;
                case "download": ShowDownloads(); break;
                case "github": ShowGitHub(); break;
                default: ShowHints(); break;
            }
        }

        // ---------------- Schlummern ----------------
        List<SnoozedHint> snoozed = new List<SnoozedHint>();
        DateTime snoozeReady = DateTime.MaxValue;
        bool? atPcTest;   // Test: „niemand da“ vorspielen

        /// <summary>Sitzt jemand am PC? (Maus oder Tastatur in den letzten zwei Minuten)</summary>
        bool AtPc => atPcTest ?? IdlePlayerWindow.IdleSeconds < 120;

        void InitSnooze()
        {
            snoozed = Snooze.Load();
            snoozeReady = DateTime.Now.AddSeconds(15);   // nach dem Start erst zur Ruhe kommen
        }

        bool CanSnooze(Activity a) => a != null && a.IsAlert && !a.Finished && Snooze.Allowed(a.Id, CategoryOf(a), a.Category);

        void SnoozeAlert(Activity a, string choice)
        {
            // gemeint ist der Hinweis, bei dem der Mond angetippt wurde: Kam inzwischen eine neue Nachricht, bleibt die stehen
            var c = snoozePick == a && snoozePickCopy != null ? snoozePickCopy : CopyHint(a);
            var now = CopyHint(a);
            bool replaced = c != null && now != null && (c.Title != now.Title || c.Sub != now.Sub);
            snoozePick = null; snoozePickCopy = null;
            if (c == null) { Relayout(); return; }
            snoozed.Add(new SnoozedHint { Category = c.Category, Title = c.Title, Sub = c.Sub ?? "", At = c.At, EventAt = c.EventAt, Due = Snooze.Due(choice, DateTime.Now), Source = c });
            Snooze.Save(snoozed);
            hintsVersion++;
            if (!replaced) a.Finished = true;
            HintsTick();
            Relayout();
        }

        public void DropSnoozed(SnoozedHint h)
        {
            snoozeDemo?.Remove(h);
            if (snoozed.Remove(h)) Snooze.Save(snoozed);
            hintsVersion++;
            HintsTick();
        }

        /// <summary>Geschlummerten Hinweis jetzt zeigen (Zeit um oder angetippt).</summary>
        public void WakeSnoozed(SnoozedHint h, bool asked = true)
        {
            var c = CopyOf(h);
            snoozeDemo?.Remove(h);
            if (snoozed.Remove(h)) Snooze.Save(snoozed);
            hintsVersion++;
            ShowHintAgain(c, 12, Snooze.SubText(h, DateTime.Now), asked, h);
            HintsTick();
        }

        public HintCopy CopyOf(SnoozedHint h) => h.Source as HintCopy ?? new HintCopy
        {
            At = h.At, Id = "", Category = h.Category, Title = h.Title, Sub = h.Sub, EventAt = h.EventAt,
            Glyph = FocusSummaryActivity.CatGlyph(h.Category), GlyphFont = Ui.IconFont, Accent = FocusSummaryActivity.CatColor(h.Category),
            Icon = h.Category == "claude" ? size => Logos.Claude(size) : null
        };

        /// <summary>Alle zwei Sekunden: Ringe abgleichen und Fälliges zeigen, einen nach dem anderen.</summary>
        void HintsTick()
        {
            var now = DateTime.Now;
            var soon = Demo ? new List<SnoozedHint>() : snoozed.Where(h => (h.Due - now).TotalMinutes <= Snooze.RingMinutes).ToList();   // Fällige behalten ihren Ring, der Hinweis kommt dort heraus (Kreise.cs)
            foreach (var r in activities.OfType<SnoozeRingActivity>().Where(r => !soon.Contains(r.Hint)).ToList()) End(r);
            foreach (var h in soon.Where(h => h.Due > now && !activities.OfType<SnoozeRingActivity>().Any(r => r.Hint == h))) Add(new SnoozeRingActivity(this, h));

            if (snoozePick != null && !hovering && now > snoozePickUntil && !ringHints.Values.Any(h => h.Source == snoozePick && FaceOf(h.Owner)?.Over == true)) { snoozePick = null; Relayout(); }
            if (Demo || now < snoozeReady || fsHidden || IntroRunning || expandedAct != null || alertQueue.Count > 0) return;
            if (ringHints.Count > 0 || !AtPc || activities.Any(x => x.IsAlert && !x.Finished && !Transient(x))) return;   // einer nach dem anderen, und nur wenn jemand da ist
            var due = snoozed.Where(h => h.Due <= now).OrderBy(h => h.Due).FirstOrDefault();
            if (due != null) WakeSnoozed(due, false);
        }

        // ---------------- Mond und Auswahl in der Pille ----------------
        const double SnoozeMoonW = 40, SnoozePickW = 330;
        Grid snoozeLayer;
        string snoozeLayerKey = "";
        Activity snoozePick;
        HintCopy snoozePickCopy;   // Stand beim Antippen des Mondes
        DateTime snoozePickUntil, snoozeHoverTest;

        /// <summary>
        /// Legt Mond oder Auswahl über die Pille, ohne den Hinweis neu aufzubauen (sonst liefe seine Einblendung noch einmal).
        /// Rückgabe: Breite, um die die Pille wächst.
        /// </summary>
        double UpdateSnoozeLayer(Activity show, bool expanded, double w, double h)
        {
            bool can = !expanded && CanSnooze(show);
            if (snoozePick != null && !InRing(snoozePick) && (!can || snoozePick != show)) snoozePick = null;
            bool pick = can && snoozePick == show;
            bool moon = can && !pick && (hovering || DateTime.Now < snoozeHoverTest);
            int one = show == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(show);   // gleiche Kennung, neuer Hinweis: die Knöpfe gehören zum neuen
            string key = pick ? "pick|" + one + "|" + h : moon ? "moon|" + one + "|" + h : "";
            if (key != snoozeLayerKey)
            {
                snoozeLayerKey = key;
                if (snoozeLayer == null)
                {
                    snoozeLayer = new Grid();
                    (contentHost.Parent as Panel)?.Children.Add(snoozeLayer);
                }
                snoozeLayer.Children.Clear();
                // Im Zelda-Layout erst, wenn der Auftritt des Hinweises vorbei ist (Quadrate, Fäden, Wellen)
                double rest = LayoutOn && show != null && !Ui.ReduceMotion ? layout.Spiel.Auftritt - (DateTime.Now - show.CreatedAt).TotalSeconds : 0;
                snoozeLayer.BeginAnimation(OpacityProperty, rest <= 0 ? null : new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) { BeginTime = TimeSpan.FromSeconds(rest), FillBehavior = FillBehavior.HoldEnd });
                snoozeLayer.Opacity = rest <= 0 ? 1 : 0;
                if (pick) snoozeLayer.Children.Add(SnoozePicker(show, h));
                else if (moon)
                {
                    if (LayoutOn)   // der Text läuft unter dem Mond ins Dunkle aus
                        snoozeLayer.Children.Add(new Border
                        {
                            Width = 74, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, HintRight, 6), IsHitTestVisible = false,
                            Background = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(0, 0x0C, 0x12, 0x14), 0), new GradientStop(Color.FromRgb(0x0C, 0x12, 0x14), 0.5) }, 0)
                        });
                    snoozeLayer.Children.Add(MoonButton(show, h));
                }
                contentHost.Margin = new Thickness(0, 0, moon ? SnoozeMoonW : 0, 0);
                contentHost.Opacity = pick ? 0 : 1;
                contentHost.IsHitTestVisible = !pick;
            }
            if (LayoutOn) return 0;   // Mond und Auswahl liegen über dem Text, die Karte bleibt stehen
            return pick ? Math.Max(0, SnoozePickW - w) : moon ? SnoozeMoonW : 0;
        }

        /// <summary>Das ✓ von „Claude ist fertig“ liegt über der Pille und macht dem Mond Platz.</summary>
        void FitDoneCheck()
        {
            if (doneCheck == null) return;
            doneCheck.Margin = new Thickness(0, 0, snoozeLayerKey.StartsWith("moon") ? SnoozeMoonW : 0, 0);
            doneCheck.Visibility = snoozePick != null ? Visibility.Hidden : Visibility.Visible;
        }

        FrameworkElement MoonButton(Activity a, double h)
        {
            double box = Math.Min(LayoutOn ? 26 : 30, h - 8);
            var b = Ui.RoundButton("\uE708", box * 0.44, () =>
            {
                snoozePick = a;
                snoozePickCopy = CopyHint(a);
                snoozePickUntil = DateTime.Now.AddSeconds(8);
                Relayout();
            }, box, Ui.Br(HintsActivity.Tint, 60), Ui.Br(HintsActivity.Tint));
            b.ToolTip = "Später erinnern";
            b.HorizontalAlignment = HorizontalAlignment.Right;
            b.VerticalAlignment = VerticalAlignment.Center;
            b.Margin = new Thickness(0, 0, LayoutOn ? HintRight + 5 : Math.Max(6, (h - box) / 2), 0);
            return b;
        }

        FrameworkElement SnoozePicker(Activity a, double h)
        {
            double box = Math.Min(30, h - 8);
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var moon = Ui.Glyph("\uE708", box * 0.48, Ui.Br(HintsActivity.Tint));
            moon.VerticalAlignment = VerticalAlignment.Center;
            moon.Margin = new Thickness(0, 0, 10, 0);
            row.Children.Add(moon);
            foreach (var (text, choice) in new[] { ("10 Min", "10"), ("1 Std", "60"), ("Morgen", "morgen") })
            {
                var t = Ui.Text(text, 12.5, Ui.White, true, true);
                t.HorizontalAlignment = HorizontalAlignment.Center;
                t.VerticalAlignment = VerticalAlignment.Center;
                var chip = new Border { Height = box, CornerRadius = new CornerRadius(box / 2), Background = Ui.Br(Colors.White, 38), Padding = new Thickness(LayoutOn ? 10 : 13, 0, LayoutOn ? 10 : 13, 0), Margin = new Thickness(0, 0, LayoutOn ? 5 : 7, 0), Cursor = Cursors.Hand, Child = t };
                if (choice == "morgen") chip.ToolTip = "Kommt um 9 Uhr wieder";
                Ui.Pressable(chip, 0.94);
                chip.MouseLeftButtonDown += (s, e) => e.Handled = true;
                chip.MouseLeftButtonUp += (s, e) => { e.Handled = true; SnoozeAlert(a, choice); };
                row.Children.Add(chip);
            }
            var close = Ui.RoundButton("\uE711", box * 0.32, () => { snoozePick = null; Relayout(); }, box);
            close.ToolTip = "Doch nicht";
            row.Children.Add(close);
            // durchsichtiger Grund: ein Klick daneben soll nicht den Hinweis öffnen
            var back = new Grid { Background = Brushes.Transparent };
            if (LayoutOn)   // deckt nur den Text vom Hinweis zu, Karte und Rahmen bleiben zu sehen
                back.Children.Add(new Border { Background = Ui.Br(Color.FromRgb(0x0C, 0x12, 0x14)), CornerRadius = new CornerRadius(Math.Min(14, h / 2 - 5)), Margin = new Thickness(6, 6, 0, 6) });
            back.Margin = new Thickness(0, 0, HintRight, 0);
            back.MouseLeftButtonDown += (s, e) => e.Handled = true;
            back.MouseLeftButtonUp += (s, e) => e.Handled = true;
            back.Children.Add(row);
            return back;
        }

        // ---------------- Vorführen ----------------
        /// <summary>/test?event=snooze: kind=cal|msg|dl|claude, hover=1 Mond, pick=1 Auswahl, choose=10|60|morgen, secs=…, wake=1, reload=1, clear=1 · hints: demo=1|0</summary>
        bool HintsTest(string evt, NameValueCollection q)
        {
            if (evt == "hints")
            {
                if (q["demo"] == "1")
                {
                    HintCopy C(string cat, string title, string sub, int ago) => new HintCopy
                    {
                        At = DateTime.Now.AddMinutes(-ago), Category = cat, Title = title, Sub = sub, Glyph = FocusSummaryActivity.CatGlyph(cat), GlyphFont = Ui.IconFont,
                        Accent = FocusSummaryActivity.CatColor(cat), Icon = cat == "claude" ? s => Logos.Claude(s) : null, Tap = () => true
                    };
                    snoozeDemo = new List<SnoozedHint> { new SnoozedHint { Category = "reminder", Title = "Zahnarzt", Sub = "Praxis am Markt", At = DateTime.Now, Due = DateTime.Now.AddMinutes(8) } };
                    hintDemo = new List<HintCopy> { C("message", "Lena", "Kommst du später?", 11), C("download", "Download fertig", "bericht.pdf", 42), C("claude", "Claude ist fertig", "Projekt aufgeräumt", 80), C("github", "PR gemergt · #12", "insel", 125), C("reminder", "Team-Runde", "in 10 Minuten", 190) };
                }
                else if (q["demo"] == "0") { hintDemo = null; snoozeDemo = null; }
                hintsVersion++;
                if (q["open"] != "0") ShowHints();
                return true;
            }
            if (evt != "snooze") return false;
            if (q["pc"] is string pc) { atPcTest = pc == "1" ? true : pc == "0" ? false : null; return true; }   // pc=0 „niemand am PC“, pc=1 „jemand da“, pc=echt
            if (q["clear"] == "1") { foreach (var h in snoozed.ToList()) DropSnoozed(h); return true; }
            if (q["wake"] == "1") { var h = snoozed.OrderBy(x => x.Due).FirstOrDefault(); if (h != null) WakeSnoozed(h); return true; }
            if (q["reload"] == "1") { snoozed = Snooze.Load(); hintsVersion++; HintsTick(); return true; }   // wie nach einem Neustart
            if (int.TryParse(q["secs"], out var secs)) { foreach (var h in snoozed) h.Due = DateTime.Now.AddSeconds(secs); Snooze.Save(snoozed); hintsVersion++; HintsTick(); return true; }
            if (q["mute"] == "1") hintMute = DateTime.Now.AddMilliseconds(300);
            switch (q["kind"])
            {
                case "cal": CalendarAlert(new CalEvent { Uid = "test", Title = "Zahnarzt", Location = "Praxis am Markt", Start = DateTime.Now.AddMinutes(15), End = DateTime.Now.AddMinutes(60) }, "in 15 Min · " + DateTime.Now.AddMinutes(15).ToString("HH:mm")); break;
                case "msg": ShowMessage("WhatsApp", "Lena", "Kommst du später?", null, null); break;
                case "dl": Alert("dl-done", 8, g => { g.Banner = true; g.Glyph = "\uE73E"; g.Accent = Ui.Green; g.Title = "Download fertig"; g.Subtitle = "bericht.pdf"; }); break;
                case "claude": PreviewAlert("claude"); break;
            }
            if (q["hover"] == "1") { snoozeHoverTest = DateTime.Now.AddSeconds(4); Relayout(); }
            var cur = activities.Where(a => a.IsAlert && CanSnooze(a)).OrderByDescending(a => a.CreatedAt).FirstOrDefault()
                      ?? ringHints.Values.Select(h => h.Source).LastOrDefault(CanSnooze);   // Hinweis im Kreis
            if (cur != null && q["pick"] == "1") { snoozePick = cur; snoozePickCopy = CopyHint(cur); snoozePickUntil = DateTime.Now.AddSeconds(8); Relayout(); }
            if (cur != null && q["choose"] != null) SnoozeAlert(cur, q["choose"]);
            return true;
        }
    }
}
