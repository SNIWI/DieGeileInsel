using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Avalonia.Media;
using Avalonia.Threading;

namespace DynamicIsland
{
    /// <summary>Seite eines der Werkzeuge (Terminal, Teleprompter, Countdown): zählt als Panel.</summary>
    public interface IToolPage { }

    /// <summary>
    /// Werkzeuge der Version 2.3–2.5 im Port: Terminal, Teleprompter, Countdown und Last.fm.
    /// Unter Windows zusätzlich: Spiegel, Schüttel-Ablage, Mauszeiger-Effekte, Bubbles (hier nicht verfügbar).
    /// In IslandWindow.cs stehen nur kurze Haken.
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

        /// <summary>Test-Routen der Werkzeuge. true = erledigt.</summary>
        bool ToolsTest(string path, NameValueCollection q)
        {
            if (!path.StartsWith("/test")) return false;
            switch (q["event"])
            {
                case "terminal": // Terminal mit fester Beispielausgabe – führt NICHTS aus (keine Route darf Befehle starten)
                    TerminalActivity.FillDemo();
                    ShowTerminal();
                    return true;
                case "prompter": // Teleprompter mit Beispieltext, läuft sofort los
                    PrompterActivity.DemoText = "Willkommen zur Vorführung der Geilen Insel.\n\nDer Text läuft langsam nach oben, direkt unter der Kamera – so bleibt der Blick fast in der Linse.\n\nMit Plus und Minus wird das Tempo angepasst, ein Klick auf den Text hält ihn an.";
                    Prompter?.Close();
                    ShowPrompter(q["start"] != "0");
                    return true;
                case "convert":  // Umwandeln mit einem erfundenen Bild (im Temp-Ordner, keine echte Datei)
                    ShowConvert(new[] { DemoImage() });
                    if (!string.IsNullOrEmpty(q["to"])) activities.OfType<ConvertActivity>().FirstOrDefault()?.Run(q["to"]);   // ?to=pdf|jpg|png|small|zip
                    return true;
                case "idleplayer": // Ruhe-Player mit erfundenem Song, schließt nach 3 s
                    IdlePlayerDemo();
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
                case "lastfm":   // nur die Pille „Gescrobbelt“ – ohne Netz, ohne Konto
                    ScrobbledPill("Blaue Stunde");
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
                using var bmp = new SkiaSharp.SKBitmap(1600, 1000);
                using (var c = new SkiaSharp.SKCanvas(bmp))
                {
                    using var shader = SkiaSharp.SKShader.CreateLinearGradient(new SkiaSharp.SKPoint(0, 0), new SkiaSharp.SKPoint(1600, 1000),
                        new[] { new SkiaSharp.SKColor(255, 159, 10), new SkiaSharp.SKColor(191, 90, 242) }, SkiaSharp.SKShaderTileMode.Clamp);
                    using var bg = new SkiaSharp.SKPaint { Shader = shader };
                    c.DrawRect(0, 0, 1600, 1000, bg);
                    using var sun = new SkiaSharp.SKPaint { Color = new SkiaSharp.SKColor(255, 255, 255, 200), IsAntialias = true };
                    c.DrawCircle(1150, 330, 160, sun);
                }
                using var img = SkiaSharp.SKImage.FromBitmap(bmp);
                using var data = img.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
                System.IO.File.WriteAllBytes(path, data.ToArray());
            }
            return path;
        }

        // ---- App-Profile (App vorne über SystemState: macOS lsappinfo, Linux nur X11) ----
        AppProfile activeProfile, profileCandidate;
        DateTime profileCandidateSince, profileStarted;

        /// <summary>Gerade gültiges Profil (null = keins).</summary>
        public AppProfile ActiveProfile => Settings.ProfilesOn ? activeProfile : null;
        /// <summary>Was das Profil zurückhält (wie beim Fokus), sonst null.</summary>
        List<string> ProfileHold => ActiveProfile?.Hold is { Count: > 0 } h ? h : null;

        /// <summary>Jede Sekunde: Ist eine Profil-App 3 s lang vorne, gilt ihr Profil.</summary>
        void ProfileTick()
        {
            if (!Settings.ProfilesOn || Settings.Profiles == null) { if (activeProfile != null) SetProfile(null); return; }
            var app = SystemState.ForegroundApp;
            if (app == null) return;   // Island / unbekannt: nichts ändern
            var match = Settings.Profiles.FirstOrDefault(p => p.On && p.Apps != null && p.Apps.Any(a => string.Equals(a?.Trim().Replace(".app", ""), app, StringComparison.OrdinalIgnoreCase)));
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

        /// <summary>Island antippen: erste Seite des Profils, sonst die Übersicht.</summary>
        void ExpandStart()
        {
            var k = ActiveProfile?.FirstPage;
            if (!string.IsNullOrEmpty(k) && k != "dashboard" && PageKeys().Contains(k)) { OpenPage(k); return; }
            Expand(dashboard);
        }

        // ---- Last.fm ----
        string scrobbleKey;
        double scrobblePlayed;
        DateTime scrobbleStarted;
        bool scrobbleDone;
        public const string LastFmGlyph = "\uE93C";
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
                if (scrobble) Dispatcher.UIThread.Post(() => ScrobbledPill(title));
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

        // ---- Teleprompter ----
        PrompterActivity Prompter => activities.OfType<PrompterActivity>().FirstOrDefault(p => !p.Finished);

        /// <summary>Teleprompter läuft: Island bleibt offen.</summary>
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

        // ---- Umwandeln (Dateien auf die Island ziehen) ----
        public void ShowConvert(IEnumerable<string> files)
        {
            var a = activities.OfType<ConvertActivity>().FirstOrDefault() ?? new ConvertActivity(this) { Host = this };
            a.SetFiles(files);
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
            if (focus) FocusPage(a.FocusInput);
        }
    }
}
