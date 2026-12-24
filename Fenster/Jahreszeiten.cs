using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Version 2.6: Jahreszeiten, Feiertage und eigene Tage. Was wann gilt, rechnet Services/Festtage.cs;
    /// gezeichnet wird in Effekte/Jahreszeiten.cs. In IslandWindow.cs stehen nur kurze Haken.
    /// </summary>
    public partial class IslandWindow
    {
        SeasonFxWindow seasonWin;
        DayTheme seasonTheme;
        string seasonCostume = "";
        int seasonSecond = -1;
        bool seasonHover, seasonFull;
        DateTime seasonNext = DateTime.Now.AddMinutes(1), nyeUntil, fireUntil;
        string nyeDone;
        GenericActivity nyeHint;   // der laufende Countdown

        /// <summary>Text statt des Wetters in der Uhr-Pille („Frohe Weihnachten“); null = Wetter.</summary>
        public string SeasonGreeting { get; private set; }

        double SeasonStrengthFactor => Settings.SeasonStrength switch { "viel" => 1.8, "normal" => 1.0, _ => 0.5 };

        /// <summary>Keine Bewegung: Vollbild, Fokus, Akku oder Windows-Animationen aus. Die Vorschau darf trotzdem.</summary>
        bool SeasonPaused => tucked || SeasonResting;
        bool SeasonResting => Ui.ReduceMotion || seasonFull || !Feste.Faked && DateTime.Now >= gamePreview && (FocusOn || Ui.SaveEnergy);
        Rect seasonScreen = Rect.Empty;   // Bildschirm der Island, einmal pro Sekunde
        Rect seasonRest;   // Lage der Pille ohne das Wegfahren

        /// <summary>Aus dem Haupttakt (alle 50 ms): dem Fenster die Lage der Pille melden; einmal pro Sekunde Thema und Zeiten prüfen.</summary>
        void SeasonTick()
        {
            try
            {
                int s = Feste.Now.Second;
                if (s != seasonSecond) { seasonSecond = s; SeasonSecond(); }
                if (seasonWin == null) return;
                if (hovering != seasonHover)
                {
                    seasonHover = hovering;
                    if (hovering && !SeasonPaused && SeasonHour && expandedAct == null) { seasonWin.Move(20); GameMove(20); }   // Maus auf der Island: kurz etwas los
                }
                SeasonFollow();
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Glühwürmchen nur abends.</summary>
        bool SeasonHour => seasonTheme?.Look != "summer" || Feste.Now.Hour >= 19 || Feste.Now.Hour < 5;

        void SeasonSecond()
        {
            seasonFull = FullscreenNow;
            seasonScreen = MonRect;
            NewYearTick();
            OwnDayTick();

            var th = IntroRunning ? null : DateTime.Now < nyeUntil ? new DayTheme { Key = "nye", Look = "nye", Greeting = "Frohes neues Jahr!", Costume = "party:#FFD60A", Rank = 3 } : Feste.Current(Settings);
            string feast = Settings.SeasonCats && th != null ? th.Costume : "";
            th = GameTheme(th);   // Spiel-Stil, wenn kein Fest ist (Spielstil.cs)
            string costume = GameCats(feast);   // erst danach: richtet sich nach dem neuen Stil
            seasonTheme = th;

            if (costume != seasonCostume) { seasonCostume = costume; RefreshCatsIfChanged(); }

            if (th == null)
            {
                SeasonGreeting = null;
                if (seasonWin != null) { seasonWin.Stop(); seasonWin = null; }
                return;
            }
            if (seasonWin == null)
            {
                if (!IsVisible) return;
                seasonWin = new SeasonFxWindow(this) { AskIsland = SeasonFollow };
            }
            seasonWin.Layer.Game = gameDeco ? game : null;
            seasonWin.SetTheme(th, gameDeco ? GameStyles.Strength(Settings.GameDeco) : SeasonStrengthFactor);

            // Feuerwerk: startet, sobald das Fenster da und die Island zu sehen ist (auch wenn der PC erst nach Mitternacht aufwacht)
            bool party = DateTime.Now < nyeUntil;
            seasonWin.Fireworks(DateTime.Now < fireUntil && !tucked && !Ui.ReduceMotion && !seasonFull);
            if (party ? Ui.ReduceMotion || seasonFull : SeasonResting) seasonWin.Calm();   // einmal im Jahr auch mit Akku und im Fokus
            else if (!tucked)   // weggefahren: was noch fällt, darf ausfallen
            {
                if (SeasonHour && DateTime.Now >= seasonNext)
                {
                    seasonNext = DateTime.Now.AddMinutes(gameDeco ? GameStyles.RestMinutes(Settings.GameDeco) : 10);
                    seasonWin.Move(20);
                    GameMove(20);
                }
            }
            // Wochenlange Zeiten (Advent, Ramadan) grüßen nur, wenn sich etwas bewegt – sonst bliebe das Wetter weg
            SeasonGreeting = string.IsNullOrEmpty(th.Greeting) || th.Long && !hovering && !seasonWin.Layer.Emitting ? null : th.Greeting;
        }

        void SeasonFollow()
        {
            if (seasonWin == null) return;
            var r = IslandScreenRect();
            bool gone = tucked && (seasonWin.TuckedAway || !seasonWin.IsVisible);
            if (r.IsEmpty || seasonFull && !(tucked && seasonWin.Tucking) || gone || IntroRunning) { if (seasonWin.IsVisible) seasonWin.Hide(); return; }
            // Lage ohne das Wegfahren (das macht die Deko selbst mit); Rundungen auf ganze Pixel nicht als Bewegung werten
            r.Offset(0, -tuckIsland.Y * Scale);
            if (tuckIsland.Y != 0 && Math.Abs(r.Y - seasonRest.Y) < 1.6) r.Y = seasonRest.Y;
            if (tuckIsland.Y != 0 && Math.Abs(r.Height - seasonRest.Height) < 1.6) r.Height = seasonRest.Height;
            seasonRest = r;
            double k = Math.Max(0.1, pillScale.ScaleX);
            seasonWin.Follow(new SeasonFxWindow.IslandLook
            {
                Pill = r,
                Screen = seasonScreen,
                Radius = (NotchOn ? pill.CornerRadius.BottomLeft : pill.CornerRadius.TopLeft) * k,
                Notch = NotchOn,
                LeftFree = RingsWidth(ringPanelL), RightFree = GameRightFree,
                // große Island, Hinweise darunter oder nur der schmale Strich: Deko weg, die Schneedecke bleibt
                Deco = expandedAct == null && stackViews.Count == 0 && r.Width >= 100 && r.Height < 60 * Scale,
                Busy = expandedAct != null || stackViews.Count > 0
            });
        }

        /// <summary>Aus SetTucked: Die Island fährt nach oben weg oder kommt zurück, die Deko macht dieselbe Bewegung.</summary>
        void SeasonTuck(bool hide)
        {
            if (seasonWin == null || hide && !seasonWin.IsVisible) return;
            try
            {
                seasonFull = FullscreenNow;
                seasonWin.Tuck(hide, (targetH + 40) * Scale, Ui.ReduceMotion ? 1 : TuckMs, TuckEase(hide), !SeasonResting && SeasonHour && expandedAct == null);
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Katze für neben die Island oder den Kratzbaum: mit dem Kostüm der Jahreszeit, das eigene Zubehör bleibt gespeichert.</summary>
        CatView SeasonCat(CatConfig cfg, double size)
        {
            CatView.SeasonCostume = seasonCostume.StartsWith("game|") ? GameCostume(cfg) : seasonCostume;
            try { return new CatView(cfg, size); }
            finally { CatView.SeasonCostume = null; }
        }

        // ---------------- Silvester ----------------
        void NewYearTick()
        {
            var now = Feste.Now;
            var nye = Feste.Find("nye");
            bool last = now.Month == 12 && now.Day == 31 && now.Hour == 23 && now.Minute == 59;
            bool first = now.Month == 1 && now.Day == 1 && now.Hour == 0 && now.Minute == 0 && now.Second < 30;
            if (!last && !first) { nyeHint = null; return; }
            if (!Feste.Enabled(nye, Settings) && !Feste.Faked || seasonFull || IntroRunning || expandedAct != null) return;   // eine offene Seite geht vor
            if (last)
            {
                if (nyeHint?.Finished == true) return;   // weggewischt: erst um Mitternacht wieder
                int left = 60 - now.Second;
                nyeUntil = DateTime.Now.AddSeconds(2);
                void Look(GenericActivity g) => NyeLook(g, "Noch", left == 1 ? "1 Sekunde" : left + " Sekunden");
                int i = nyeHint == null ? -1 : alertQueue.FindIndex(q => q.a == nyeHint);
                if (i < 0) { nyeHint = Alert("nye", 2.2, Look); return; }
                // wartet als Pille unter einem anderen Hinweis: dort weiterzählen, statt jede Sekunde neu aufzutauchen
                Look(nyeHint);
                nyeHint.Refresh();
                alertQueue[i] = (nyeHint, TimeSpan.FromSeconds(2.2), DateTime.Now);
                if (stackShownAt.ContainsKey(nyeHint)) stackShownAt[nyeHint] = DateTime.Now;
                return;
            }
            string key = now.Year + (Feste.Faked ? "demo" : "");
            if (nyeDone == key) return;
            nyeDone = key;
            nyeHint = null;
            nyeUntil = DateTime.Now.AddSeconds(30);
            fireUntil = nyeUntil.AddSeconds(-2);   // die letzten Funken dürfen ausgehen
            Alert("nye", 30, g => NyeLook(g, "Frohes neues Jahr!", now.Year.ToString()));
        }

        static void NyeLook(GenericActivity g, string left, string right)
        {
            g.Category = "timer";   // kommt auch im Fokus durch
            g.Glyph = "\uE735"; g.Accent = Ui.Yellow;
            g.LeftText = left; g.RightText = right; g.RightColor = Ui.Yellow;
            g.CompactW = 250;
        }

        // ---------------- Eigene Tage ----------------
        /// <summary>Am Tag selbst ein Hinweis pro Eintrag, erst ab 7 Uhr und wenn jemand am PC ist.</summary>
        void OwnDayTick()
        {
            if (Settings.OwnDays.Count == 0 || Feste.Faked) return;
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            if (Settings.OwnDayShown == today || DateTime.Now.Hour < 7 || seasonFull || IntroRunning) return;
            if (!AtPc) return;
            var due = Feste.OwnList(Settings).Where(o => Feste.NextDay(o, DateTime.Today) == DateTime.Today).ToList();
            if (due.Count == 0) return;
            Settings.OwnDayShown = today;
            Settings.Save();
            foreach (var o in due) OwnDayAlert(o, DateTime.Today);
        }

        void OwnDayAlert(OwnDay o, DateTime on)
        {
            bool quiet = !o.Birthday && o.Look == "candle";
            Alert("ownday-" + Feste.NameOf(o), 9, g =>
            {
                g.Category = "reminder";
                g.Accent = quiet ? Ui.Gray : Countdowns.Tint;
                g.Glyph = o.Birthday ? "\U0001F382" : quiet ? "\uE787" : "\uEB51";   // Torte, Kalender, Herz
                g.GlyphFont = o.Birthday ? Ui.EmojiFont : Ui.IconFont;
                g.LeftText = Feste.Greeting(o, on); g.CompactW = 300;
                g.Banner = true;
                g.Title = o.Me ? "Alles Gute zum Geburtstag!" : o.Birthday ? Feste.NameOf(o) + " hat heute Geburtstag" : Feste.NameOf(o);
                var age = Feste.AgeText(o, on);
                g.Subtitle = o.Me ? (age == "" ? "Hab einen schönen Tag" : "Du " + age.Replace("wird", "wirst") + ". Hab einen schönen Tag")
                    : age == "" ? "Heute" : o.Birthday ? char.ToUpper(age[0]) + age.Substring(1) : "Heute vor " + (o.Year == on.Year - 1 ? "einem Jahr" : on.Year - o.Year + " Jahren");
            });
            if (o.Me && !lastToRing) Glow(Countdowns.Tint, "ring", Schemes.Colors(Settings, "rainbow"));
        }

        // ---------------- Vorschau und Test ----------------
        static readonly string[] OwnDemos = { "me", "other", "hearts", "confetti", "stars", "candle" };

        static OwnDay OwnDemo(string kind, DateTime on) => new OwnDay
        {
            Me = kind == "me", Birthday = kind is "me" or "other", Name = kind is "me" ? "" : kind == "other" ? "Mama" : kind == "candle" ? "Todestag Opa" : "Jahrestag",
            Day = on.Day, Month = on.Month, Year = kind == "other" ? on.Year - 50 : kind == "me" ? 0 : on.Year - 5, Look = kind
        };

        /// <summary>
        /// Test: season&amp;key=xmas (Fest vorspielen, auch „nye“) · &amp;own=me|other|hearts|confetti|stars|candle (erfundener Tag, &amp;alert=1 mit Hinweis)
        /// · &amp;date=2027-03-26T12:00 (Uhr verstellen, es gilt der echte Kalender) · &amp;secs=… Dauer · &amp;still=1 ohne Bewegung · &amp;soon=2 Ring vorher · &amp;off=1
        /// seasonsnap&amp;path=… speichert Island und Effekt-Fenster als Bild (nie den Bildschirm); &amp;bg=#RRGGBB
        /// </summary>
        bool SeasonTest(string evt, NameValueCollection q)
        {
            if (evt == "seasonsnap") { SeasonSnap(q["path"], q["bg"]); return true; }
            if (evt == "seasoninfo") { System.IO.File.AppendAllText(q["path"], $"{seasonTheme?.Key ?? "nichts"}, Takt läuft: {seasonWin?.Running == true}, Pause: {SeasonPaused}, Fenster sichtbar: {seasonWin?.IsVisible == true}, Kostüm: {seasonCostume}, Gruß: {SeasonGreeting}\r\n"); return true; }   // Zustand in eine Datei (&path=…)
            if (evt == "seasonsetup") { OpenSetup("seasons"); setupWin?.OpenFeasts(q["open"], q["demo"] == "1"); return true; }   // Gruppe aufklappen (open=muslim), demo=1 erfundene Tage zeigen
            if (evt != "season") return false;
            if (q["enabled"] != null) { Settings.SeasonsOn = q["enabled"] == "1"; SeasonSecond(); return true; }   // für die Messung (nicht gespeichert)
            if (q["tuck"] is string tk)   // tuck=1 wegfahren, tuck=0 zurück; &path=… speichert dabei 8 Bilder (…-1.png bis …-8.png)
            {
                lastActive = tk == "1" ? DateTime.MinValue : DateTime.Now;
                SetTucked(tk == "1");
                string into = q["path"];
                if (string.IsNullOrEmpty(into)) return true;
                int shot = 0;
                var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
                tm.Tick += (s, e) => { SeasonSnap(into + "-" + ++shot + ".png", q["bg"]); if (shot >= 8) tm.Stop(); };
                tm.Start();
                return true;
            }
            if (q["off"] == "1") { Feste.FakeOff(); nyeUntil = fireUntil = DateTime.MinValue; seasonWin?.Fireworks(false); SeasonSecond(); return true; }
            double secs = double.TryParse(q["secs"], NumberStyles.Any, CultureInfo.InvariantCulture, out var sv) ? sv : 16;
            nyeDone = null; nyeHint = null;

            if (q["date"] is string ds && DateTime.TryParse(ds, CultureInfo.InvariantCulture, DateTimeStyles.None, out var at)) Feste.Fake(at, secs);
            else if (q["soon"] is string so && int.TryParse(so, out int days))   // Ring vor dem Tag
            {
                Feste.Fake(DateTime.Now, secs, null, new List<OwnDay> { OwnDemo("other", DateTime.Today.AddDays(days)) });
                CountdownTick();
                return true;
            }
            else if (q["own"] is string own && OwnDemos.Contains(own))
            {
                var o = OwnDemo(own, DateTime.Today);
                Feste.Fake(DateTime.Now, secs, null, new List<OwnDay> { o });
                if (q["alert"] == "1") OwnDayAlert(o, DateTime.Today);
            }
            else if (Feste.Find(q["key"] ?? "") is FeastDef d && Feste.Next(d, DateTime.Now, Settings) is (DateTime from, DateTime to))
            {
                var when = d.Key switch
                {
                    "nye" => from.Date.AddHours(24).AddSeconds(-10),   // 10 s Countdown, dann Feuerwerk
                    "advent" => from.AddDays(14).AddHours(12), "hanukkah" => from.AddDays(3).AddHours(1), "summer" => from.Date.AddHours(21), _ => from.AddHours(2)
                };
                if (d.Key == "nye" && q["secs"] == null) secs = 42;
                Feste.Fake(when, secs, d.Key);
            }
            else return true;

            lastActive = DateTime.Now;
            if (tucked) SetTucked(false);
            SeasonSecond();
            if (q["still"] != "1" && !SeasonPaused && seasonWin != null) { SeasonFollow(); seasonWin.Move(Math.Max(1, secs - 4)); seasonWin.Layer.Warm(3); SeasonSecond(); }
            else seasonNext = DateTime.Now.AddMinutes(10);
            Relayout();
            return true;
        }

        /// <summary>Test-Bild: nur die Fenster der Island übereinander auf einfarbigem Grund.</summary>
        void SeasonSnap(string path, string bg)
        {
            if (!string.IsNullOrEmpty(path) && SeasonShot(bg) is { } shot) Shelf.SavePng(shot, path);
        }

        System.Windows.Media.Imaging.BitmapSource SeasonShot(string bg)
        {
            if (rootGrid == null || rootGrid.ActualWidth < 1) return null;
            var isl = new Rect(Left, Top, rootGrid.ActualWidth, rootGrid.ActualHeight);
            var all = isl;
            bool fx = seasonWin != null && seasonWin.IsVisible;
            if (fx) all.Union(new Rect(seasonWin.Left, seasonWin.Top, seasonWin.Width, seasonWin.Height));
            if (fx) { double w = Math.Max(640, seasonWin.Width + 60); all = new Rect(seasonWin.Left + seasonWin.Width / 2 - w / 2, all.Y, w, all.Height); }   // nur die Mitte
            all = new Rect(all.X, Math.Max(all.Y, Top - 2), all.Width, Math.Min(all.Bottom - Math.Max(all.Y, Top - 2), fx ? seasonWin.Height : 260));
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(string.IsNullOrEmpty(bg) ? Color.FromRgb(0x58, 0x68, 0x80) : (Color)ColorConverter.ConvertFromString(bg)), null, new Rect(0, 0, all.Width, all.Height));
                void Draw(Visual v, Rect at) => dc.DrawRectangle(new VisualBrush(v) { Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, at.Width, at.Height), ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(at.X - all.X, at.Y - all.Y, at.Width, at.Height) }, null, new Rect(at.X - all.X, at.Y - all.Y, at.Width, at.Height));
                Draw(rootGrid, isl);
                if (fx) Draw(seasonWin.Layer, new Rect(seasonWin.Left, seasonWin.Top, seasonWin.Width, seasonWin.Height));
            }
            var rt = new RenderTargetBitmap((int)(all.Width * 2), (int)(all.Height * 2), 192, 192, PixelFormats.Pbgra32);
            rt.Render(dv);
            return rt;
        }
    }
}
