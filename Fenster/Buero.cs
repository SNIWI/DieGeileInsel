using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Claude-Büro: verbindet die Daten (Services/Buero.cs) mit der Seite in der Island (Activities/OfficeActivity.cs)
    /// und, wer mag, einem Fenster am Bildschirmrand (Effekte/BueroFenster.cs). Dazu Beispiel und Test-Routen.
    /// </summary>
    public partial class IslandWindow
    {
        OfficeWindow officeWin;

        // ---------------- Leute ----------------
        List<OfficePerson> officeDemo, officeShown;
        DateTime officeDemoUntil;
        int officeVersion = -1;
        bool officeQueue;
        DateTime officeAsked;

        /// <summary>Wer gerade im Büro ist: Chats und Subagents von Claude Code, beim Beispiel ausgedachte.</summary>
        public List<OfficePerson> OfficePeople()
        {
            if (officeDemo != null)
            {
                if (DateTime.Now < officeDemoUntil) return officeDemo;
                officeDemo = null;
                officeVersion = -1;
            }
            if (!Settings.ClaudeEnabled) return new List<OfficePerson>();
            // Mehrere Ansichten fragen mehrmals pro Sekunde: nur bei Änderungen neu zusammenstellen, spätestens nach 5 s
            if (officeShown != null && officeVersion == Claude.Office.Version && officeQueue == Settings.OfficeQueue && (DateTime.Now - officeAsked).TotalSeconds < 5) return officeShown;
            officeShown = Claude.Office.People(DateTime.Now);
            officeVersion = Claude.Office.Version;
            officeQueue = Settings.OfficeQueue;
            officeAsked = DateTime.Now;
            if (!officeQueue) foreach (var p in officeShown) if (p.State == OfficeState.Queued) p.State = OfficeState.Resting;   // „Fertige Chats stellen sich an“ ist aus
            return officeShown;
        }

        /// <summary>Uhr für Himmel und Wanduhr im Büro (Test-Route: feste Zeit).</summary>
        public DateTime OfficeNow => officeClock ?? Feste.Now;
        DateTime? officeClock;

        /// <summary>Womit das Büro gerade geschmückt ist (null = gar nicht); einmal pro Sekunde neu nachgesehen.</summary>
        public string OfficeFeast
        {
            get
            {
                long s = Environment.TickCount64 / 1000;
                if (s == officeFeastAt) return officeFeast;
                officeFeastAt = s;
                return officeFeast = officeFeastTest ?? (IntroRunning ? null : Settings.SeasonOffice && DateTime.Now < nyeUntil ? "nye" : Feste.ForOffice(Settings));
            }
        }
        string officeFeast, officeFeastTest;   // Test-Route: „off“ und alles Unbekannte = kein Schmuck
        long officeFeastAt = -1;

        /// <summary>Der Chat hat präsentiert: zurück an seinen Tisch.</summary>
        public void OfficeSeen(string id)
        {
            if (officeDemo?.FirstOrDefault(p => p.Id == id) is OfficePerson d) { d.State = OfficeState.Resting; return; }
            Claude.Office.Seen(id);
        }

        /// <summary>Figur angetippt: ihren Chat nach vorne holen (Subagent: den seines Bosses).</summary>
        public void OfficeOpenChat(OfficePerson p)
        {
            if (p == null) return;
            if (p.Demo)
            {
                if (p.State == OfficeState.Asking) { p.State = OfficeState.Working; p.Ask = ""; return; }   // im Beispiel heißt Antippen „erlaubt“
                OfficeAlert("Nur ein Beispiel");
                return;
            }
            if (p.IsWorker && OfficePeople().FirstOrDefault(x => x.Id == p.BossId) is OfficePerson boss) p = boss;
            if (!FocusAgent(p)) OfficeAlert("Fenster nicht gefunden");
        }

        void OfficeAlert(string text) => Alert("office-send", 2.5, g => { g.Glyph = OfficeActivity.Glyph; g.Accent = ClaudeTracker.Orange; g.LeftText = text; g.CompactW = 260; });

        // ---------------- Fenster am Rand ----------------
        /// <summary>Kein Büro am Rand: Vollbild ist vorne oder die Einführung läuft.</summary>
        public bool OfficeAway => FullscreenNow || IntroRunning;
        /// <summary>Ein Bildschirm-Pixel in WPF-Einheiten.</summary>
        public double OfficePx => DipPerPx;
        /// <summary>Ein Bildschirm-Pixel in Einheiten einer Seite der großen Island (die hat ihre eigene Vergrößerung).</summary>
        public double OfficePagePx => DipPerPx / (Scale * PageScale);
        /// <summary>So hoch muss die Seite „Büro“ mindestens sein: Neben dem Kratzbaum so hoch wie alle Seiten.</summary>
        public double OfficePageMin => CatStrip ? PageH - NavTop : 0;
        /// <summary>So breit darf die Seite „Büro“ höchstens werden (Einheiten der Seite): knapp drei Viertel des Bildschirms, samt Kratzbaum.</summary>
        public double OfficePageMax => Math.Min(Math.Max(1100, 880 / PageScale), MonRect.Width * 0.72 / (Scale * PageScale) - (CatStrip ? CatColW : 0));
        /// <summary>Räume kamen dazu oder gingen: Seite in der neuen Breite zeigen.</summary>
        public void OfficeResize(Activity a) { if (expandedAct == a) Relayout(); }

        /// <summary>Freie Fläche (ohne Taskleiste) auf dem Bildschirm der Island, WPF-Einheiten.</summary>
        public Rect OfficeArea
        {
            get
            {
                var w = CurrentMonitor().Work;
                double k = DipPerPx;
                return w.Right > w.Left && w.Bottom > w.Top ? new Rect(w.Left * k, w.Top * k, (w.Right - w.Left) * k, (w.Bottom - w.Top) * k) : MonRect;
            }
        }

        /// <summary>Gleiten in den Bildschirmrand: gleiche Dauer und Kurve wie beim Verstecken der Island (SPEZIFIKATION 8.14).</summary>
        internal static void EdgeSlide(TranslateTransform t, DependencyProperty along, double to, bool hide, Action done)
        {
            var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 1 : TuckMs)) { EasingFunction = TuckEase(hide) };
            a.Completed += (s, e) => done();
            t.BeginAnimation(along, a);
        }

        /// <summary>Einstellung geändert: das Fenster gibt es nur, solange das Büro am Rand eingeschaltet ist.</summary>
        public void OfficeChanged()
        {
            bool on = Settings.OfficeDock != "off" && (Settings.ClaudeEnabled || officeDemo != null);
            if (on && officeWin == null) officeWin = new OfficeWindow(this);
            else if (!on && officeWin != null) { officeWin.Stop(); officeWin = null; }
            else officeWin?.Replace();
        }

        bool officeReading;

        /// <summary>Alle 2 s: Chat-Titel und Aufträge nachlesen (im Hintergrund), Fenster an- und ausschalten.</summary>
        void OfficeTick()
        {
            if ((Settings.OfficeDock != "off" && Settings.ClaudeEnabled) != (officeWin != null) && officeDemo == null) OfficeChanged();
            if (officeReading || !Settings.ClaudeEnabled) return;
            officeReading = true;
            Task.Run(() =>
            {
                try { Claude.Office.Refresh(DateTime.Now); }
                catch (Exception ex) { Program.Log(ex); }
                finally { officeReading = false; }
            });
        }

        // ---------------- Seite in der Island ----------------
        public void ShowOffice() => ShowOffice(null);

        /// <summary>Büro öffnen. who = diesen Chat anschreiben und, wenn er schon wartet, gleich präsentieren lassen.</summary>
        public void ShowOffice(string who)
        {
            var a = activities.OfType<OfficeActivity>().FirstOrDefault() ?? new OfficeActivity(this) { Host = this };
            a.ExpiresAt = DateTime.Now.AddSeconds(90);
            if (who != null) a.Choose(who);
            if (a != expandedAct) a.Measure();
            if (activities.Contains(a)) { if (a != expandedAct) Rebuild(a); }
            else Add(a);
            Expand(a);
        }

        DateTime officeHold;
        /// <summary>Büro noch nicht von selbst zuklappen: Es ging von allein auf oder spielt das Beispiel.</summary>
        bool OfficeHolds => expandedAct is OfficeActivity && (DateTime.Now < officeHold || OfficePinned);
        /// <summary>Test-Route: auch Klicks neben die Insel lassen das Büro offen.</summary>
        bool OfficePinned => DateTime.Now < officePinned;
        DateTime officePinned;

        /// <summary>Claude angetippt: ins Büro zu diesem Chat. false = einfache große Ansicht (so eingestellt, oder nur ein Beispiel-Kreis).</summary>
        bool OfficeFor(ClaudeActivity a)
        {
            if (!Settings.OfficeOnTap || !Settings.ClaudeEnabled || string.IsNullOrEmpty(a.Session)) return false;
            ShowOffice(a.Session);
            return true;
        }

        /// <summary>Ein Chat braucht deine Erlaubnis: das Büro geht von selbst auf, wenn du das so willst und gerade nichts anderes offen ist.</summary>
        public void OfficeAsks(ClaudeActivity a)
        {
            if (!Settings.OfficeOnPermission || FullscreenNow || typing || expandedAct != null && !(expandedAct is OfficeActivity)) return;
            officeHold = DateTime.Now.AddSeconds(8);
            ShowOffice(a.Session);
        }

        DateTime officeLooked;
        bool officeHooked;
        /// <summary>Gehört die Seite in die Reihe? Nur, wenn Claude Code verbunden ist oder schon jemand da ist.</summary>
        bool OfficeReady
        {
            get
            {
                if (officeDemo != null) return true;
                if (!Settings.ClaudeEnabled) return false;
                if ((DateTime.Now - officeLooked).TotalSeconds > 60) { officeLooked = DateTime.Now; officeHooked = ClaudeTracker.HooksInstalled(); }
                return officeHooked || OfficePeople().Count > 0;
            }
        }

        // ---------------- Chat nach vorne holen ----------------
        /// <summary>Fenster eines Chats nach vorn holen: Fenstertitel mit dem Chat-Titel oder dem Ordner, sonst ein Claude-Fenster,
        /// sonst die Claude-App. Windows verrät nicht, welches Terminal zu welcher Sitzung gehört: Ist es nur geraten, sagt ein Hinweis das
        /// (Services/BueroFensterwahl.cs). false = kein Fenster gefunden.</summary>
        public bool FocusAgent(OfficePerson a)
        {
            if (a == null || a.Demo) return false;
            var others = OfficePeople().Where(p => !p.IsWorker && p.Id != a.Id).Select(p => (p.Name, p.Project));
            var hit = OfficeWindows.Pick(WindowList.Open(hwnd, 40).Select(x => (x.Title, x)), a.Name, a.Project, others);
            Collapse();
            if (hit.Fit == OfficeFit.None) return AppActivator.Activate("Claude", null);
            WindowList.Activate(hit.Id.Handle);
            // Das Fenster der Claude-App heißt immer nur „Claude“: Dort steht die Liste der Chats daneben, ein Hinweis bei jedem Öffnen würde nur nerven
            if (hit.Fit == OfficeFit.Guess && !hit.Id.Title.Trim().Equals("Claude", StringComparison.OrdinalIgnoreCase)) OfficeAlert("Ist das der richtige Chat?");
            return true;
        }

        // ---------------- Beispiel ----------------
        static OfficePerson Demo_(string id, string name, string act, double mins, string boss = null, OfficeState state = OfficeState.Working, int helpers = 0, params string[] done) => new OfficePerson
        {
            Id = "demo-" + id, BossId = boss == null ? null : "demo-" + boss, Name = name, Act = act, Project = name, State = state, Demo = true, Helpers = helpers,
            Since = DateTime.Now.AddMinutes(-mins), Took = TimeSpan.FromMinutes(mins), Done = done.ToList()
        };

        /// <summary>Ausgedachte Belegschaft: Großraum mit drei Chats, zwei Teams mit Subagents.</summary>
        static List<OfficePerson> OfficeCast() => new List<OfficePerson>
        {
            Demo_("web", "Website", "Bearbeitet preise.html", 4, null, OfficeState.Working, 0, "Preisseite neu gebaut", "Tabelle passt aufs Handy", "Alle Links geprüft"),
            Demo_("note", "Notizen", "Fasst drei Dateien zusammen", 2, null, OfficeState.Working, 0, "Drei Notizen zusammengefasst", "Doppelte Einträge entfernt"),
            Demo_("api", "API", "Liest routes.ts", 7, null, OfficeState.Working, 0, "Zwei Fehler behoben", "Tests laufen durch"),
            Demo_("game", "Spiel-Projekt", "Verteilt die Aufgaben", 12, null, OfficeState.Working, 3, "Level 3 ist fertig", "Fehler beim Springen behoben", "Neue Grafik eingebaut"),
            Demo_("app", "Handy-App", "Prüft die Farben", 9, null, OfficeState.Working, 2, "Dunkler Modus fertig", "Texte gekürzt"),
            Demo_("g1", "Fehler suchen", "Sucht „Sprung“", 5, "game"),
            Demo_("g2", "Grafik", "Zeichnet Bäume", 5, "game"),
            Demo_("g3", "Tests", "Führt Tests aus", 4, "game"),
            Demo_("s1", "Texte", "Kürzt Knöpfe", 3, "app"),
            Demo_("s2", "Farben", "Vergleicht Kontraste", 3, "app")
        };

        /// <summary>Beispiel zum Ansehen: jemand fragt, Subagents melden sich ab, Chats werden fertig und stellen sich an.</summary>
        public void OfficeDemo() => OfficeDemo(true);

        void OfficeDemo(bool play)
        {
            var cast = OfficeCast();
            officeDemo = cast;
            officeDemoUntil = DateTime.Now.AddSeconds(75);
            OfficeChanged();
            if (officeWin != null) officeWin.Fold.Set(true, DateTime.Now.AddSeconds(8));
            else { officeHold = DateTime.Now.AddSeconds(play ? 44 : 6); ShowOffice(); }
            if (!play) return;
            void At(double s, Action act) { var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(s) }; t.Tick += (o, e) => { t.Stop(); if (officeDemo == cast) act(); }; t.Start(); }
            OfficePerson P(string id) => cast.FirstOrDefault(p => p.Id == "demo-" + id) ?? new OfficePerson();
            void Ask(string id, string what) { if (P(id).State == OfficeState.Working) { P(id).Ask = what; P(id).State = OfficeState.Asking; } }
            void Go(string id) { if (P(id).State == OfficeState.Asking) { P(id).State = OfficeState.Working; P(id).Ask = ""; } }
            void Home(string id) => cast.RemoveAll(p => p.Id == "demo-" + id);
            At(3, () => Ask("web", "Darf ich „npm test“ ausführen?"));
            At(11, () => Go("web"));
            At(13, () => Home("g1"));
            At(16, () => P("note").State = OfficeState.Queued);
            At(20, () => Ask("s1", "Darf ich ins Internet?"));
            At(28, () => { Go("s1"); P("api").State = OfficeState.Queued; });
            At(33, () => Home("s2"));
            At(36, () => { Home("s1"); P("app").State = OfficeState.Queued; });
            At(75, () => { officeDemo = null; officeVersion = -1; OfficeChanged(); });
        }

        // ---------------- Test-Routen ----------------
        /// <summary>
        /// test?event=office: ohne weitere Angaben das Beispiel. &amp;still=1 Beispiel ohne Ablauf · &amp;end=1 Beispiel beenden ·
        /// &amp;dock=right|left|bottom|off, &amp;size=2|3|4 (nicht gespeichert) · &amp;open=1|0 auf/zu · &amp;over=1|0|auto Maus vortäuschen ·
        /// &amp;who=web mit &amp;set=ask|work|queue|rest|home|new · &amp;hover=web|none · &amp;click=web · &amp;button=0|1 · &amp;page=1 Seite in der Island
        /// (&amp;to=web gleich zu diesem Chat, &amp;hold=20 so lange offen halten, &amp;swipe=1|-1 weiterwischen) · &amp;tap=1 Claude antippen ·
        /// &amp;many=1 viele Leute · &amp;clock=22.5 Uhrzeit · &amp;feast=winter|xmas|nye|halloween|off|auto Festtags-Deko · &amp;path=… Bild vom Fenster (&amp;bg=none durchsichtig)
        /// </summary>
        bool OfficeTest(string evt, NameValueCollection q)
        {
            if (evt != "office") return false;
            if (q.Count == 1) { OfficeDemo(true); return true; }
            if (q["end"] == "1") { officeDemo = null; officeVersion = -1; officeClock = null; officeFeastTest = null; officeFeastAt = -1; OfficeChanged(); return true; }
            if (q["feast"] is string feast) { officeFeastTest = feast == "auto" ? null : feast; officeFeastAt = -1; }
            if (q["clock"] is string c) officeClock = double.TryParse(c, NumberStyles.Float, CultureInfo.InvariantCulture, out var h) ? DateTime.Today.AddHours(h) : (DateTime?)null;
            if (q["dock"] is string dock) { Settings.OfficeDock = dock; OfficeChanged(); }
            if (int.TryParse(q["size"], out var size)) { Settings.OfficeSize = size; OfficeChanged(); }
            if (q["still"] == "1") { OfficeDemo(false); officeDemoUntil = DateTime.Now.AddMinutes(10); }
            if (q["many"] == "1") OfficeMany();
            if (q["who"] is string who && officeDemo != null)
            {
                var p = officeDemo.FirstOrDefault(x => x.Id == "demo-" + who);
                switch (q["set"])
                {
                    case "ask" when p != null: p.Ask = q["ask"] ?? "Darf ich „npm test“ ausführen?"; p.State = OfficeState.Asking; break;
                    case "work" when p != null: p.State = OfficeState.Working; p.Ask = ""; break;
                    case "queue" when p != null: p.State = OfficeState.Queued; break;
                    case "rest" when p != null: p.State = OfficeState.Resting; break;
                    case "home": officeDemo.RemoveAll(x => x.Id == "demo-" + who || x.BossId == "demo-" + who); break;
                    case "new" when p == null: officeDemo.Add(Demo_(who, q["name"] ?? who, "Fängt gerade an", 0, q["boss"])); break;
                }
            }
            if (q["over"] is string ov && officeWin != null) officeWin.TestOver = ov == "1" ? true : ov == "0" ? false : (bool?)null;
            if (q["open"] is string op) officeWin?.Fold.Set(op == "1", DateTime.Now.AddSeconds(op == "1" ? 30 : 0));
            if (q["page"] == "1") ShowOffice(q["to"] is string to ? "demo-" + to : null);
            if (q["tap"] == "1")   // Claude antippen, wo er gerade ist: im Kreis oder in der Pille
            {
                var ring = activities.OfType<ClaudeActivity>().FirstOrDefault(c => RingShown(c));
                if (ring != null) RingTapped(ring); else OnTap();
            }
            if (int.TryParse(q["swipe"], out var dir)) SwipePage(dir);
            if (double.TryParse(q["hold"], NumberStyles.Float, CultureInfo.InvariantCulture, out var hold)) officePinned = DateTime.Now.AddSeconds(hold);
            var view = (q["in"] == "page" ? null : officeWin?.View) ?? activities.OfType<OfficeActivity>().FirstOrDefault()?.View;
            if (view != null)
            {
                if (q["hover"] is string hov) view.TestHover = hov == "none" ? null : "demo-" + hov;
                if (q["click"] is string cl) view.Click(OfficePeople().FirstOrDefault(p => p.Id == "demo-" + cl || p.Id == cl));
                if (int.TryParse(q["button"], out var button)) view.ClickCard(button);
            }
            if (q["path"] is string path) officeWin?.Snapshot(path, q["bg"]);
            if (q["info"] is string info)
                System.IO.File.AppendAllText(info, $"{DateTime.Now:HH:mm:ss.fff} Fenster: {officeWin != null}, sichtbar: {officeWin?.IsVisible}, offen: {officeWin?.IsOpen}, Seite: {expandedAct is OfficeActivity}, zeigt: {view?.Office.Presenting ?? "–"}, Maus: {view?.MouseHere}, Pixel: {view?.Unit:0.##} × {view?.Office.MaxLength} (alles: {view?.Office.FullLength}), {view?.Office.Report()}, Leute: {string.Join(", ", OfficePeople().Select(p => (p.Demo ? "" : "echt:" + p.Project + ":") + p.State))}{Environment.NewLine}");
            return true;
        }

        /// <summary>Viele Leute auf einmal: sieben einzelne Chats, ein Boss mit sechs Subagents.</summary>
        void OfficeMany()
        {
            var cast = OfficeCast();
            cast.InsertRange(3, new[] { Demo_("d1", "Rezepte sammeln", "Liest kuchen.md", 1), Demo_("d2", "Steuer 2026", "Rechnet nach", 6), Demo_("d3", "Übersetzung", "Schreibt en.json", 3), Demo_("d4", "Wetterdaten auswerten", "Führt Python aus", 8) });
            cast.AddRange(new[] { Demo_("g4", "Musik", "Sucht Klänge", 2, "game"), Demo_("g5", "Texte prüfen", "Liest dialog.txt", 2, "game"), Demo_("g6", "Doku", "Schreibt README.md", 1, "game") });
            officeDemo = cast;
            officeDemoUntil = DateTime.Now.AddMinutes(10);
            OfficeChanged();
        }
    }
}
