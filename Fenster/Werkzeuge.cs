using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>Seite eines der neuen Werkzeuge (Terminal, Spiegel, Teleprompter …): zählt als Panel.</summary>
    public interface IToolPage { }

    /// <summary>
    /// Version 2.3, zweiter Teil: Lautstärke pro App, Warteschlange, Terminal, Konverter und Teilen,
    /// Schüttel-Ablage, Webcam-Spiegel, Mauszeiger-Effekte, Teleprompter, Profile, App-Bubbles,
    /// Ruhe-Player und Last.fm. In IslandWindow.cs stehen nur kurze Haken.
    /// </summary>
    public partial class IslandWindow
    {
        // ---- Seiten der Werkzeuge: eine Tabelle statt vieler Einträge in IslandWindow.cs ----
        sealed class ToolPageInfo
        {
            public string Key, Title, Glyph;
            public Color Color;
            public Func<Activity, bool> Is;
            public Action<IslandWindow> Open;
        }

        static readonly ToolPageInfo[] ToolPages =
        {
            new ToolPageInfo { Key = "terminal", Title = "Terminal", Glyph = TerminalActivity.Glyph, Color = TerminalActivity.Tint, Is = a => a is TerminalActivity, Open = h => h.ShowTerminal() },
            new ToolPageInfo { Key = "mirror",   Title = "Spiegel",  Glyph = MirrorActivity.Glyph,   Color = MirrorActivity.Tint,   Is = a => a is MirrorActivity,   Open = h => h.ShowMirror() },
            new ToolPageInfo { Key = "countdown", Title = "Countdown", Glyph = Countdowns.Glyph, Color = Countdowns.Tint, Is = a => a is CountdownActivity, Open = h => h.ShowCountdown() },
            new ToolPageInfo { Key = "prompter", Title = "Teleprompter", Glyph = PrompterActivity.Glyph, Color = PrompterActivity.Tint, Is = a => a is PrompterActivity, Open = h => h.ShowPrompter() },
            new ToolPageInfo { Key = "hints", Title = "Hinweise", Glyph = HintsActivity.Glyph, Color = HintsActivity.Tint, Is = a => a is HintsActivity, Open = h => h.ShowHints() },
            new ToolPageInfo { Key = "freedays", Title = "Freie Tage", Glyph = FreeDaysActivity.Glyph, Color = FreeDaysActivity.Tint, Is = a => a is FreeDaysActivity, Open = h => h.ShowFreeDays() },
        };

        /// <summary>Ist diese Seite gerade groß zu sehen?</summary>
        public bool IsShown(Activity a) => a != null && a == expandedAct && currentAct == a;

        static ToolPageInfo ToolPage(string key) => ToolPages.FirstOrDefault(p => p.Key == key);
        static string ToolKeyOf(Activity a) => ToolPages.FirstOrDefault(p => p.Is(a))?.Key;
        bool OpenToolPage(string key) { var p = ToolPage(key); p?.Open(this); return p != null; }

        /// <summary>Für die Einstellungen (Seiten &amp; Widgets): Schlüssel, Name, Symbol.</summary>
        public static IEnumerable<(string key, string name, string glyph)> ToolPageList => ToolPages.Select(p => (p.Key, p.Title, p.Glyph));

        /// <summary>Test-Routen der neuen Werkzeuge. true = erledigt.</summary>
        (string, string)? testMonitorSaved;

        /// <summary>Lage der Island und der Bildschirme als JSON (Abfrage /monitor, nur zum Testen).</summary>
        string MonitorState()
        {
            var all = Native.Monitors();
            var wr = Native.WindowRect(hwnd);
            var on = wr is Native.RECT r ? Native.MonitorAtOrNull((r.Left + r.Right) / 2, r.Top + 4) : null;
            return System.Text.Json.JsonSerializer.Serialize(new
            {
                saved = Settings.MonitorName, savedId = Settings.MonitorId,
                picked = all.Count > 0 ? PickMonitor(all).Name : "",
                on = on?.Name, ok = WindowOnRightMonitor(),
                window = wr is Native.RECT w ? new[] { w.Left, w.Top, w.Right, w.Bottom } : null,
                monitors = all.Select(m => new { m.Name, m.Primary, hasId = !string.IsNullOrEmpty(m.Id),
                                                bounds = new[] { m.Bounds.Left, m.Bounds.Top, m.Bounds.Right, m.Bounds.Bottom } })
            });
        }

        bool ToolsTest(string path, NameValueCollection q)
        {
            if (!path.StartsWith("/test")) return false;
            switch (q["event"])
            {
                case "monitor":   // Abstecken nachstellen: mode=lost (Fenster ins Nichts), gone (gewählter Bildschirm fehlt), back, change
                    switch (q["mode"])
                    {
                        case "lost": Native.MoveWindowPx(hwnd, -32000, -32000); break;   // der Wächter muss es binnen 2 s zurückholen
                        case "gone":
                            testMonitorSaved ??= (Settings.MonitorName, Settings.MonitorId);
                            Settings.MonitorName = @"\\.\DISPLAY99"; Settings.MonitorId = @"\\?\DISPLAY#TEST0000#abgesteckt";
                            RePlace(); break;
                        case "back":
                            if (testMonitorSaved is (string n, string i)) { Settings.MonitorName = n; Settings.MonitorId = i; testMonitorSaved = null; }
                            RePlace(); break;
                        case "to":   // auf Bildschirm &name= setzen; &renamed=1 = Windows hat ihm inzwischen eine andere Nummer gegeben
                            if (Native.Monitors().FirstOrDefault(m => m.Name == q["name"]) is Native.Monitor tm)
                            {
                                testMonitorSaved ??= (Settings.MonitorName, Settings.MonitorId);
                                Settings.MonitorName = q["renamed"] == "1" ? @"\\.\DISPLAY77" : tm.Name; Settings.MonitorId = tm.Id;
                                RePlace();
                            }
                            break;
                        default: OnDisplaysChanged(); break;
                    }
                    return true;
                case "seek":   // Vorspulen wie mit dem Balken (?to=0.5 = Mitte); Songtext muss mitspringen
                    if (double.TryParse(q["to"], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double to))
                    {
                        if (Spotify.Connected && PlayerAct() == spotifyAct && spotifyAct != null) Spotify.Seek(to);
                        else Media.Seek(to);
                    }
                    return true;
                case "bigplayer":   // großer Player (&tab=lyrics|queue|playlists|search|devices, &q=Suchbegriff, &off=1 schließen)
                    if (q["off"] == "1") { CloseBigPlayer(); return true; }
                    ShowBigPlayer(q["tab"]);
                    if (q["q"] != null) bigPlayer?.TestSearch(q["q"]);
                    if (q["playlist"] == "1") bigPlayer?.TestPlaylist();
                    return true;
                case "intro":   // Einführung abspielen (&step=0–15 ab Kapitel, &key=player Kapitel per Name, &single=1 nur dieses, &end=1 beenden)
                    if (q["end"] == "1") { if (Intro is IntroActivity ia) ia.Close(); return true; }
                    int st = 0;
                    if (!int.TryParse(q["step"], out st) && q["key"] != null) st = Math.Max(0, IntroActivity.IndexOf(q["key"]));
                    ShowIntro(st, q["single"] == "1");
                    return true;
                case "appvol":   // Lautstärke pro App mit erfundenen Apps (?off=1 = wieder echte Apps)
                    AppVolume.Demo = q["off"] == "1" ? null : new List<AppAudio>
                    {
                        new AppAudio { Key = "demo-spotify", Name = "Spotify", Volume = 0.85f, Active = true },
                        new AppAudio { Key = "demo-browser", Name = "Browser", Volume = 0.4f, Active = true },
                        new AppAudio { Key = "demo-discord", Name = "Discord", Volume = 0.7f, Muted = true, Active = true },
                    };
                    ShowSound();
                    return true;
                case "queue":    // Warteschlange mit Beispielsong (Spotify-Vorführmodus, ohne Konto); ?player=1 zeigt den Player mit Knopf
                    GeilerPlayer.Demo(true);
                    if (q["player"] == "1") { Media.Select("Spotify.exe"); ShowPlayer(); } else ShowSpotifyQueue();
                    return true;
                case "terminal": // Terminal mit fester Beispielausgabe – führt NICHTS aus (keine Route darf Befehle starten)
                    TerminalActivity.FillDemo();
                    ShowTerminal();
                    return true;
                case "dropzones": // Flächen beim Ziehen: Ablage · (Obsidian) · Teilen · Umwandeln
                {
                    ShowShelf();
                    var sa = ShelfAct();
                    sa.Tools = true;
                    sa.BeginDrop(q["obs"] == "1");
                    var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
                    t.Tick += (s, e) => { t.Stop(); sa.EndDrop(); };
                    t.Start();
                    return true;
                }
                case "mirror":   // Spiegel mit erfundenem Bild (?real=1 = echte Kamera)
                    MirrorActivity.Demo = q["real"] != "1";
                    activities.OfType<MirrorActivity>().FirstOrDefault()?.OnRemoved();
                    ShowMirror();
                    return true;
                case "pointerfx": // Effekt vorspielen: ?mode=radar|glow|particles (&snap=pfad = nur das Effekt-Fenster als Bild), Maus wird 3 s lang unter der Island vorgetäuscht
                {
                    var keep = Settings.PointerFx;
                    Settings.PointerFx = q["mode"] ?? "radar";
                    PointerFxChanged();
                    pointerFx.Fake = new Point(40, 22);
                    pointerFx.FakeUntil = DateTime.Now.AddSeconds(3);
                    var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) };
                    t.Tick += (s, e) => { t.Stop(); Settings.PointerFx = keep; PointerFxChanged(); };
                    t.Start();
                    if (!string.IsNullOrEmpty(q["snap"])) { var snapPath = q["snap"]; var ts = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.3) }; ts.Tick += (s, e) => { ts.Stop(); pointerFx?.SaveSnapshot(snapPath); }; ts.Start(); }
                    return true;
                }
                case "prompter": // Teleprompter mit Beispieltext, läuft sofort los
                    PrompterActivity.DemoText = "Willkommen zur Vorführung der Geilen Insel.\n\nDer Text läuft langsam nach oben, direkt unter der Kamera – so bleibt der Blick fast in der Linse.\n\nMit Plus und Minus wird das Tempo angepasst, ein Klick auf den Text hält ihn an.\n\nUnd wer möchte, lässt ihn nur laufen, solange gesprochen wird.";
                    Prompter?.Close();
                    ShowPrompter(q["start"] != "0");
                    return true;
                case "profile":  // Profil vortäuschen: ?name=Coding (leer = keins) – danach Island antippen wie per Maus
                {
                    var p = (Settings.Profiles ?? new List<AppProfile>()).FirstOrDefault(x => x.Name == q["name"]);
                    if (p != null) { p = new AppProfile { Name = p.Name, Apps = p.Apps, FirstPage = p.FirstPage, Hold = p.Hold, On = true }; }
                    bool keep = Settings.ProfilesOn;
                    Settings.ProfilesOn = true;
                    SetProfile(p);
                    Collapse();
                    ExpandStart();
                    if (!keep) { var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) }; t.Tick += (s, e) => { t.Stop(); Settings.ProfilesOn = false; SetProfile(null); }; t.Start(); }
                    return true;
                }
                case "bubbles":  // erfundene Fenster als Bubbles; &hover=1 zeigt die Vorschau der ersten, &snap=pfad speichert nur Bubbles + Vorschau
                {
                    BubblesWindow.Demo = new List<(string, string, string, Color)>
                    {
                        ("Explorer", "Dokumente", "", Ui.Orange), ("Browser", "Startseite", "", Ui.Blue),
                        ("Musik", "Blaue Stunde", "", Ui.Green), ("Mail", "Posteingang", "", Ui.Teal),
                        ("Editor", "notizen.txt", "", Color.FromRgb(191, 90, 242)), ("Rechner", "Standard", "", Ui.Gray),
                        ("Fotos", "Urlaub", "", Ui.Red), ("Karten", "Route", "", Ui.Green)
                    };
                    bool keepB = Settings.AppBubbles;
                    Settings.AppBubbles = true;
                    Collapse();
                    BubblesChanged();
                    var tb = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                    tb.Tick += (s, e) => { tb.Stop(); BubblesWindow.Demo = null; Settings.AppBubbles = keepB; BubblesChanged(); };
                    tb.Start();
                    if (q["hover"] == "1")
                    {
                        var th = new DispatcherTimer { Interval = TimeSpan.FromSeconds(0.9) };
                        th.Tick += (s, e) => { th.Stop(); var c = bubbles?.Content as System.Windows.Controls.Canvas; if (c?.Children.Count > 0 && c.Children[0] is FrameworkElement b) bubbles.ShowPreview(b, IntPtr.Zero, "Explorer", "Dokumente", Ui.Orange); };
                        th.Start();
                    }
                    if (!string.IsNullOrEmpty(q["snap"])) { var sp = q["snap"]; var ts = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.6) }; ts.Tick += (s, e) => { ts.Stop(); bubbles?.SaveSnapshot(sp); }; ts.Start(); }
                    return true;
                }
                case "idleplayer": // Ruhe-Player mit erfundenem Song, schließt nach 3 s; &snap=pfad speichert nur sein Bild
                {
                    ShowIdlePlayer(true);
                    var dv = new DrawingVisual();
                    using (var dc = dv.RenderOpen())
                    {
                        dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(255, 120, 80), Color.FromRgb(120, 40, 160), 45), null, new Rect(0, 0, 600, 600));
                        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(220, 255, 220, 120)), null, new Point(380, 230), 110, 110);
                        dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(120, 20, 10, 40)), null, new Rect(0, 420, 600, 180));
                    }
                    var art = new System.Windows.Media.Imaging.RenderTargetBitmap(600, 600, 96, 96, PixelFormats.Pbgra32);
                    art.Render(dv);
                    idlePlayer.SetDemo("Blaue Stunde", "Beispiel Eins", art, Color.FromRgb(200, 90, 130));
                    var ip = idlePlayer;
                    if (!string.IsNullOrEmpty(q["snap"])) { var sp = q["snap"]; var ts = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) }; ts.Tick += (s, e) => { ts.Stop(); ip.SaveSnapshot(sp); }; ts.Start(); }
                    var tc = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
                    tc.Tick += (s, e) => { tc.Stop(); try { ip.Close(); } catch { } };
                    tc.Start();
                    return true;
                }
                case "lastfm":   // nur die Pille „Gescrobbelt“ – ohne Netz, ohne Konto
                    ScrobbledPill("Blaue Stunde");
                    return true;
                case "backup":   // &file=… laden, &apply=1 übernehmen, &undo=1 zurück, &save=… speichern (&days=1 mit eigenen Tagen)
                {
                    if (q["save"] != null) { System.IO.File.WriteAllText(q["save"], Backup.Export(Settings, q["days"] == "1", AppUpdate.CurrentText, DateTime.Now)); return true; }
                    OpenSetup("general");
                    if (q["file"] != null) setupWin?.OpenBackup(q["file"]);
                    if (q["apply"] == "1") setupWin?.ApplyBackup();
                    if (q["undo"] == "1") setupWin?.UndoBackup();
                    return true;
                }
                case "setupsnap": // Einstellungsseite öffnen und nur das Fenster als Bild speichern: ?page=tools&path=…&scroll=px
                {
                    OpenSetup(q["page"] ?? "tools");
                    var sp = q["path"];
                    double.TryParse(q["scroll"], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var down);
                    var ts = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
                    ts.Tick += (s, e) =>
                    {
                        ts.Stop();
                        if (setupWin?.Content is not FrameworkElement c || sp == null) return;
                        System.Windows.Controls.ScrollViewer best = null;
                        void Walk(DependencyObject o) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var ch = VisualTreeHelper.GetChild(o, i); if (ch is System.Windows.Controls.ScrollViewer sv && (best == null || sv.ViewportWidth > best.ViewportWidth)) best = sv; Walk(ch); } }
                        Walk(c);
                        best?.ScrollToVerticalOffset(down);
                        c.UpdateLayout();
                        var rt = new System.Windows.Media.Imaging.RenderTargetBitmap((int)c.ActualWidth, (int)c.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                        rt.Render(c);
                        Shelf.SavePng(rt, sp);
                    };
                    ts.Start();
                    return true;
                }
                case "shake":    // Schüttel-Ablage in der Bildschirmmitte, steht 4 s (ohne Ziehen)
                {
                    var wa = SystemParameters.WorkArea;
                    var src = PresentationSource.FromVisual(this);
                    double m = src?.CompositionTarget?.TransformToDevice.M11 ?? 1;
                    ShowShakeShelfAt(new Native.POINT { X = (int)(wa.Width / 2 * m), Y = (int)(wa.Height / 2 * m) }, 4);
                    return true;
                }
                case "convert":  // Umwandeln mit einem erfundenen Bild (im Temp-Ordner, keine echte Datei)
                    ShowConvert(new[] { DemoImage() });
                    if (!string.IsNullOrEmpty(q["to"])) activities.OfType<ConvertActivity>().FirstOrDefault()?.Run(q["to"]);   // ?to=pdf|jpg|png|small|zip
                    return true;
            }
            return false;
        }

        /// <summary>Erfundenes Beispielbild für die Test-Routen (Verlauf in Island-Farben).</summary>
        static string DemoImage()
        {
            var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "insel-demo");
            System.IO.Directory.CreateDirectory(dir);
            var path = System.IO.Path.Combine(dir, "Urlaubsfoto.png");
            if (!System.IO.File.Exists(path))
            {
                var dv = new DrawingVisual();
                using (var dc = dv.RenderOpen())
                {
                    dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(255, 159, 10), Color.FromRgb(191, 90, 242), 45), null, new Rect(0, 0, 1600, 1000));
                    dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)), null, new Point(1150, 330), 160, 160);
                }
                var rt = new System.Windows.Media.Imaging.RenderTargetBitmap(1600, 1000, 96, 96, PixelFormats.Pbgra32);
                rt.Render(dv);
                Shelf.SavePng(rt, path);
            }
            return path;
        }

        // ---- Start: Hintergrund-Teile der Werkzeuge ----
        ShakeDetector shake;

        void InitTools()
        {
            shake = new ShakeDetector(() => Settings.ShakeShelf, ShowShakeShelf);
            PointerFxChanged();
            BubblesChanged();
            var slow = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            slow.Tick += (s, e) =>
            {
                try { ProfileTick(); } catch (Exception ex) { Program.Log(ex); }
                try { IdlePlayerTick(); } catch (Exception ex) { Program.Log(ex); }
                try { ScrobbleTick(); } catch (Exception ex) { Program.Log(ex); }
            };
            slow.Start();
        }

        // ---- App-Profile ----
        AppProfile activeProfile, profileCandidate;
        DateTime profileCandidateSince, profileStarted;

        /// <summary>Gerade gültiges Profil (null = keins).</summary>
        public AppProfile ActiveProfile => Settings.ProfilesOn ? activeProfile : null;
        /// <summary>Was das Profil zurückhält (wie beim Fokus), sonst null.</summary>
        List<string> ProfileHold => ActiveProfile?.Hold is { Count: > 0 } h ? h : null;

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        /// <summary>Programmname (ohne .exe) des Fensters vorne; null für die Island selbst oder ohne Fenster.</summary>
        static string ForegroundExe()
        {
            var h = GetForegroundWindow();
            if (h == IntPtr.Zero) return null;
            GetWindowThreadProcessId(h, out var pid);
            if (pid == 0 || pid == Environment.ProcessId) return null;
            try { using var p = System.Diagnostics.Process.GetProcessById((int)pid); return p.ProcessName; } catch { return null; }
        }

        /// <summary>Jede Sekunde: Ist eine Profil-App 3 s lang vorne, gilt ihr Profil.</summary>
        void ProfileTick()
        {
            if (!Settings.ProfilesOn || Settings.Profiles == null) { if (activeProfile != null) SetProfile(null); return; }
            var exe = ForegroundExe();
            if (exe == null) return;   // Island / Einstellungen vorne: nichts ändern
            var match = Settings.Profiles.FirstOrDefault(p => p.On && p.Apps != null && p.Apps.Any(a => string.Equals(a?.Trim().Replace(".exe", ""), exe, StringComparison.OrdinalIgnoreCase)));
            if (match != profileCandidate) { profileCandidate = match; profileCandidateSince = DateTime.Now; return; }
            if (match != activeProfile && (DateTime.Now - profileCandidateSince).TotalSeconds >= 3) SetProfile(match);
        }

        void SetProfile(AppProfile p)
        {
            var old = activeProfile;
            var dur = DateTime.Now - profileStarted;
            activeProfile = p;
            profileStarted = DateTime.Now;
            // Profil mit zurückgehaltenen Hinweisen ist vorbei (und kein Fokus an): Zusammenfassung wie beim Fokus
            if (old != null && !FocusOn && focusMissed.Count > 0 && (p == null || p.Hold == null || p.Hold.Count == 0))
            {
                var missed = focusMissed.ToList();
                focusMissed.Clear();
                var sum = new FocusSummaryActivity(this, missed, dur) { Host = this, ExpiresAt = DateTime.Now.AddMinutes(15) };
                foreach (var o in activities.OfType<FocusSummaryActivity>().ToList()) o.Finished = true;
                activities.Add(sum);
                Alert("focus-done", 10, g =>
                {
                    g.Banner = true; g.Glyph = FocusActivity.Glyph; g.Accent = FocusActivity.Tint;
                    g.Title = "Profil „" + old.Name + "“ vorbei";
                    g.Subtitle = "Verpasst: " + FocusSummaryActivity.Summary(missed);
                    g.TapAction = () => { if (activities.Contains(sum)) Expand(sum); return true; };
                });
            }
        }

        /// <summary>Island antippen / Notch-Hover: erste Seite des Profils, sonst die Übersicht.</summary>
        void ExpandStart()
        {
            var k = ActiveProfile?.FirstPage;
            if (!string.IsNullOrEmpty(k) && k != "dashboard" && PageKeys().Contains(k)) { OpenPage(k); return; }
            Expand(dashboard);
        }

        // ---- Hilfen für Fenster neben der Island (Mauszeiger, Bubbles) ----
        /// <summary>Sichtbare Island (die Pille) in WPF-Einheiten auf dem Bildschirm; leer, wenn versteckt.</summary>
        public Rect IslandScreenRect()
        {
            try
            {
                if (pill == null || !pill.IsVisible || pill.ActualWidth < 1) return Rect.Empty;
                var a = pill.PointToScreen(new Point(0, 0));
                var b = pill.PointToScreen(new Point(pill.ActualWidth, pill.ActualHeight));
                return new Rect(ScreenToDip((int)a.X, (int)a.Y), ScreenToDip((int)b.X, (int)b.Y));
            }
            catch { return Rect.Empty; }
        }

        public Point ScreenToDip(int x, int y)
        {
            var src = PresentationSource.FromVisual(this);
            var m = src?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
            return m.Transform(new Point(x, y));
        }

        /// <summary>Ein Vollbild-Programm ist vorne (Spiele, Videos).</summary>
        public bool FullscreenNow => fsHidden || Native.IsForegroundFullscreen(hwnd);

        // ---- Last.fm ----
        string scrobbleKey;
        double scrobblePlayed;
        DateTime scrobbleStarted;
        bool scrobbleDone;
        public const string LastFmGlyph = "";
        public static readonly Color LastFmRed = Color.FromRgb(213, 16, 7);

        /// <summary>Jede Sekunde: gespielte Zeit des aktuellen Titels zählen und nach Last.fm-Regel scrobbeln.</summary>
        void ScrobbleTick()
        {
            if (!Settings.LastFmOn || string.IsNullOrEmpty(Settings.LastFmSession) || string.IsNullOrEmpty(Settings.LastFmKey)) return;
            if (Media.Fake || string.IsNullOrWhiteSpace(Media.Title) || string.IsNullOrWhiteSpace(Media.Artist)) return;
            string key = Media.Artist + "\u0001" + Media.Title;
            if (key != scrobbleKey)
            {
                scrobbleKey = key; scrobblePlayed = 0; scrobbleDone = false; scrobbleStarted = DateTime.Now;
                if (Media.Playing) _ = SendLastFm(false, Media.Artist, Media.Title, Media.Duration.TotalSeconds, scrobbleStarted);
                return;
            }
            if (!Media.Playing || scrobbleDone) return;
            scrobblePlayed += 1;
            if (LastFm.Due(scrobblePlayed, Media.Duration.TotalSeconds))
            {
                scrobbleDone = true;
                _ = SendLastFm(true, Media.Artist, Media.Title, Media.Duration.TotalSeconds, scrobbleStarted);
            }
        }

        async System.Threading.Tasks.Task SendLastFm(bool scrobble, string artist, string title, double secs, DateTime started)
        {
            try
            {
                string k = Settings.LastFmKey, sec = Settings.LastFmSecret, sk = Settings.LastFmSession;
                if (scrobble) await LastFm.ScrobbleAsync(k, sec, sk, artist, title, started, (int)secs);
                else await LastFm.NowPlayingAsync(k, sec, sk, artist, title, (int)secs);
                if (scrobble) Dispatcher.Invoke(() => ScrobbledPill(title));
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Kurz in der Pille: „gescrobbelt“.</summary>
        void ScrobbledPill(string title) => Alert("lastfm", 2, g =>
        {
            g.Glyph = LastFmGlyph;
            g.Accent = LastFmRed;
            g.LeftText = "Gescrobbelt";
            g.RightText = title;
            g.CompactW = 280;
        });

        // ---- App-Bubbles ----
        BubblesWindow bubbles;
        /// <summary>Island ist gerade groß (aufgeklappt).</summary>
        public bool IsBig => expandedAct != null;

        public void BubblesChanged()
        {
            if (Settings.AppBubbles && bubbles == null) bubbles = new BubblesWindow(this);
            else if (!Settings.AppBubbles && bubbles != null) { bubbles.Stop(); bubbles = null; }
        }

        // ---- Mauszeiger-Effekte ----
        PointerFxWindow pointerFx;

        /// <summary>Effekt an/aus: das Fenster gibt es nur, solange ein Effekt gewählt ist.</summary>
        public void PointerFxChanged()
        {
            bool on = !string.IsNullOrEmpty(Settings.PointerFx);
            if (on && pointerFx == null) pointerFx = new PointerFxWindow(this);
            else if (!on && pointerFx != null) { pointerFx.Stop(); pointerFx = null; }
        }

        // ---- Schüttel-Ablage ----
        ShakeShelfWindow shakeWin;

        /// <summary>Ablagefläche am Mauszeiger (Bildschirmpixel → WPF-Einheiten).</summary>
        void ShowShakeShelf(Native.POINT p) => ShowShakeShelfAt(p, 0);

        void ShowShakeShelfAt(Native.POINT p, double hold)
        {
            try { shakeWin?.Close(); } catch { }
            var src = PresentationSource.FromVisual(this);
            double m = src?.CompositionTarget?.TransformFromDevice.M11 ?? 1;
            shakeWin = new ShakeShelfWindow(this, new Point(p.X * m, p.Y * m));
            shakeWin.Closed += (s, e) => shakeWin = null;
            shakeWin.Show();
            if (hold > 0) shakeWin.HoldFor(hold);
        }

        // ---- Ablageflächen: Teilen und Umwandeln ----
        /// <summary>Auf „Teilen“ oder „Umwandeln“ fallen gelassen. false = keine Dateien dabei.</summary>
        bool DropTool(string tool, IDataObject data)
        {
            string[] files = null;
            try { files = data.GetData(DataFormats.FileDrop) as string[]; } catch { }
            if (files == null || files.Length == 0) return false;
            if (tool == "share") ShareFiles(files);
            else if (tool == "phone") ShowPhoneShare(files);
            else ShowConvert(files);
            return true;
        }

        public void ShareFiles(IReadOnlyList<string> files)
        {
            try { FileTools.Share(new System.Windows.Interop.WindowInteropHelper(this).Handle, files); }
            catch (Exception ex)
            {
                Program.Log(ex);
                Alert("share-fail", 3, g => { g.Glyph = ""; g.Accent = Ui.Red; g.LeftText = "Teilen geht hier nicht"; g.CompactW = 260; });
            }
        }

        public void ShowConvert(IEnumerable<string> files)
        {
            var a = activities.OfType<ConvertActivity>().FirstOrDefault() ?? new ConvertActivity(this) { Host = this };
            a.SetFiles(files);
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }
        // ---- Warteschlange (Spotify) ----
        public void ShowSpotifyQueue()
        {
            var a = activities.OfType<SpotifyListActivity>().FirstOrDefault(x => x.Queue)
                    ?? new SpotifyListActivity(this, Spotify, false, queueMode: true);
            a.ExpiresAt = DateTime.Now.AddSeconds(30);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
            a.Reload();
        }

        // ---- Teleprompter ----
        PrompterActivity Prompter => activities.OfType<PrompterActivity>().FirstOrDefault(p => !p.Finished);

        /// <summary>Teleprompter läuft: Island bleibt offen und auch über Vollbild sichtbar.</summary>
        public bool PrompterOpen => Prompter != null;

        public void KeepVisible() => lastActive = DateTime.Now;

        /// <summary>Kürzel: öffnen und starten – oder anhalten / weiterlaufen lassen.</summary>
        public void TogglePrompter()
        {
            var p = Prompter;
            if (p != null) { p.Toggle(); if (expandedAct != p) Expand(p); return; }
            ShowPrompter(true);
        }

        public void ShowPrompter(bool start = false)
        {
            var a = Prompter ?? new PrompterActivity(this) { Host = this };
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
            if (start && !a.Running) a.Toggle();
        }

        // ---- Spiegel (Webcam) ----
        public void ShowMirror()
        {
            var a = activities.OfType<MirrorActivity>().FirstOrDefault() ?? new MirrorActivity(this) { Host = this };
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        // ---- Terminal ----
        public void ShowTerminal(bool focus = false)
        {
            var a = activities.OfType<TerminalActivity>().FirstOrDefault() ?? new TerminalActivity(this) { Host = this };
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) { if (!a.Typing) Rebuild(a); }
            else Add(a);
            Expand(a);
            if (focus) Dispatcher.BeginInvoke(new Action(a.FocusInput), DispatcherPriority.Loaded);
        }
    }
}
