using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace DynamicIsland
{
    /// <summary>
    /// Version 2.5: Countdowns, Regenwarnung und „Aufs Handy“.
    /// In IslandWindow.cs stehen nur kurze Haken (Takt, Test-Routen).
    /// </summary>
    public partial class IslandWindow
    {
        // ---------------- Countdown ----------------
        public void ShowCountdown()
        {
            var a = activities.OfType<CountdownActivity>().FirstOrDefault() ?? new CountdownActivity(this) { Host = this };
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        /// <summary>Ringe für Countdowns an/aus; Hinweis „Heute: …“ einmal am Tag.</summary>
        void CountdownTick()
        {
            if (Countdowns.FillStarts(Settings)) Settings.Save();   // ohne Starttag (ältere Version, alte Sicherung): zählt ab heute
            var want = (Settings.CountdownPill ? Countdowns.WithRing(Settings) : new List<CountdownItem>())
                .Concat(Countdowns.OwnSoon(Settings)).GroupBy(Countdowns.KeyOf).Select(g => g.First()).ToList();   // Geburtstage und eigene Tage
            var rings = activities.OfType<CountdownPillActivity>().ToList();
            foreach (var p in rings.Where(p => !want.Any(c => Countdowns.KeyOf(c) == Countdowns.KeyOf(p.Item)))) End(p);
            foreach (var c in want.Where(c => !rings.Any(p => Countdowns.KeyOf(c) == Countdowns.KeyOf(p.Item)))) Add(new CountdownPillActivity(this, c) { Host = this });

            string today = DateTime.Today.ToString("yyyy-MM-dd");
            if (Settings.CountdownShown == today || DateTime.Now.Hour < 7 || fsHidden || seasonFull || IntroRunning || !AtPc) return;   // nicht um Mitternacht an einen leeren Stuhl
            var due = Countdowns.Upcoming(Settings).Where(c => Countdowns.DaysLeft(c) == 0).Select(c => c.Name).ToList();
            if (due.Count == 0) return;
            Settings.CountdownShown = today;
            Settings.Save();
            CountdownAlert(due.Count == 1 ? due[0] : string.Join(", ", due.Take(due.Count - 1)) + " und " + due[^1]);
        }

        void CountdownAlert(string name)
        {
            Alert("countdown-today", 8, g =>
            {
                g.Category = "reminder";
                g.Glyph = Countdowns.Glyph; g.Accent = Countdowns.Tint;
                g.LeftText = "Heute: " + name; g.CompactW = 280;
                g.Banner = true; g.Title = "Heute ist es so weit"; g.Subtitle = name + " 🎉";
                g.TapAction = () => { ShowCountdown(); return true; };
            });
            if (!lastToRing) Glow(Countdowns.Tint, "ring", Schemes.Colors(Settings, "rainbow"));
        }

        // ---------------- Regenwarnung ----------------
        DateTime rainChecked = DateTime.MinValue, rainWarned = DateTime.MinValue;
        bool rainBusy;

        async void RainTick()
        {
            if (!Settings.RainAlert || !Settings.WeatherEnabled || rainBusy) return;
            if ((DateTime.Now - rainChecked).TotalMinutes < 15 || (DateTime.Now - rainWarned).TotalHours < 2) return;
            rainBusy = true;
            rainChecked = DateTime.Now;
            try
            {
                var r = await Weather.RainSoonAsync();
                if (Weather.Offline) rainChecked = DateTime.Now.AddMinutes(-10);   // ohne Internet: in 5 statt 15 Minuten noch einmal
                if (r is (int min, bool thunder)) { rainWarned = DateTime.Now; RainAlert(min, thunder); }
            }
            finally { rainBusy = false; }
        }

        void RainAlert(int minutes, bool thunder)
        {
            string what = thunder ? "Gewitter" : "Regen";
            Alert("rain-soon", 8, g =>
            {
                g.Category = "reminder";
                g.IconFactory = s => WeatherIcon.Create(thunder ? 95 : 61, true, s); g.Accent = thunder ? Ui.Yellow : Ui.Teal;
                g.LeftText = what + " in " + minutes + " Min"; g.CompactW = 270;
                g.Banner = true; g.Title = what + " in etwa " + minutes + " Minuten";
                g.Subtitle = string.IsNullOrEmpty(Weather.Place) ? "Laut Open-Meteo" : Weather.Place;
                g.TapAction = () => { ShowWeather(); return true; };
            });
        }

        // ---------------- Aufs Handy ----------------
        readonly PhoneShare phone = new PhoneShare();
        bool phoneHooked;

        public void ShowPhoneShare(IEnumerable<string> files, bool demo = false)
        {
            if (!phoneHooked)
            {
                phoneHooked = true;
                phone.Downloaded += name => Dispatcher.BeginInvoke(new Action(() =>
                    Alert("phone-done", 4, g => { g.Glyph = PhoneActivity.Glyph; g.Accent = PhoneActivity.Tint; g.LeftText = "Auf dem Handy"; g.RightText = name; g.CompactW = 300; })));
            }
            var old = activities.OfType<PhoneActivity>().FirstOrDefault();
            if (old != null) End(old);
            if (phone.Start(files, demo) == null)
            {
                Alert("phone-fail", 4, g => { g.Glyph = PhoneActivity.Glyph; g.Accent = Ui.Red; g.LeftText = "Kein WLAN gefunden"; g.CompactW = 260; });
                return;
            }
            var a = new PhoneActivity(this, phone) { Host = this, ExpiresAt = phone.Until };
            Add(a);
            Expand(a);
        }

        public void StopPhoneShare()
        {
            phone.Stop();
            var a = activities.OfType<PhoneActivity>().FirstOrDefault();
            if (a != null) End(a);
        }

        /// <summary>Aktivität beenden (zuklappen, falls sie offen ist).</summary>
        void End(Activity a)
        {
            if (expandedAct == a) Collapse();
            a.Finished = true;
            Relayout();
        }

        // ---------------- Verläufe in der Island: Rand, Laden, Akzent-Balken ----------------
        Border islandRim;
        string islandRimKey;

        /// <summary>Einstellungen „Farbverläufe › In der Island“ anwenden (auch aus dem Takt, damit es nach dem Start greift).</summary>
        public void ApplyIslandRim()
        {
            BatteryIcon.ChargeColors = Schemes.Colors(Settings, Settings.ChargeScheme ?? "");
            Ui.AccentColors = LayoutOn ? new[] { layoutLook.B, layoutLook.A } : plainPaint != null ? new[] { PlainC(plainPaint.B), PlainC(plainPaint.A) } : Schemes.Colors(Settings, Settings.AccentScheme ?? "");
            if (pillStackRef == null || pill == null) return;
            bool fine = !LayoutOn && plainPaint != null;   // ein Zelda-Layout bringt seinen Rand mit, „Nur Farben“ einen feinen
            var cols = LayoutOn ? null : fine ? new[] { PlainC(plainPaint.Rim), PlainC(plainPaint.Rim) } : Schemes.Colors(Settings, Settings.IslandRim ?? "");
            string key = cols == null ? "" : string.Join(",", cols) + (NotchOn ? "n" : "") + (fine ? "f" : "");
            if (key == islandRimKey && (cols == null || islandRim != null && pillStackRef.Children.Contains(islandRim))) return;
            islandRimKey = key;
            if (islandRim != null) { pillStackRef.Children.Remove(islandRim); islandRim = null; }
            if (cols == null) return;
            var tg = new TransformGroup();
            tg.Children.Add(pillScale); tg.Children.Add(pillFx); tg.Children.Add(pillShift); tg.Children.Add(pillFlight);
            islandRim = new Border
            {
                BorderBrush = Schemes.Gradient(cols), BorderThickness = NotchEdgeThickness(fine ? 1 : 1.6), Opacity = 0.9,
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false,
                RenderTransformOrigin = pill.RenderTransformOrigin, RenderTransform = tg
            };
            islandRim.SetBinding(WidthProperty, new System.Windows.Data.Binding("Width") { Source = pill });
            islandRim.SetBinding(HeightProperty, new System.Windows.Data.Binding("Height") { Source = pill });
            islandRim.SetBinding(Border.CornerRadiusProperty, new System.Windows.Data.Binding("CornerRadius") { Source = pill });
            int at = pillStackRef.Children.IndexOf(pill);
            pillStackRef.Children.Insert(at >= 0 ? at + 1 : pillStackRef.Children.Count, islandRim);
        }

        // ---------------- Takt und Test-Routen ----------------
        int extrasTick;

        /// <summary>Aus dem Haupttakt: alle 2 s Countdown und Regen.</summary>
        void ExtrasTick()
        {
            if (++extrasTick % 40 != 0) return;
            try { ApplyIslandRim(); CountdownTick(); HintsTick(); FreeTick(); RainTick(); OfficeTick(); }
            catch (Exception ex) { Program.Log(ex); }
        }

        bool ExtrasTest(string evt, NameValueCollection q)
        {
            if (PlainTest(evt, q) || SeasonTest(evt, q) || HintsTest(evt, q) || RingHintTest(evt, q) || FreeTest(evt, q) || OfficeTest(evt, q) || GameTest(evt, q) || RingLookTest(evt, q) || AirPodsTest(evt, q) || ModeTest(evt, q)) return true;   // Jahreszeiten.cs, Hinweise.cs, Kreise.cs, FreieTage.cs, Buero.cs, Spielstil.cs, Kreisstil.cs
            switch (evt)
            {
                case "countdown":   // &demo=1 erfundene Liste (30 s, nie gespeichert), &pill=1|0, &today=1 Hinweis „Heute“
                    if (q["demo"] == "1")
                    {
                        Countdowns.DemoUntil = DateTime.Now.AddSeconds(30);
                        Countdowns.Demo = new List<CountdownItem>
                        {
                            new CountdownItem { Name = "Urlaub", Date = DateTime.Today.AddDays(24).ToString("yyyy-MM-dd"), Start = DateTime.Today.AddDays(-16).ToString("yyyy-MM-dd") },
                            new CountdownItem { Name = "Geburtstag", Date = DateTime.Today.AddDays(84).ToString("yyyy-MM-dd"), Start = DateTime.Today.AddDays(-281).ToString("yyyy-MM-dd") },
                            new CountdownItem { Name = "Konzert", Important = true, Date = DateTime.Today.AddDays(70).ToString("yyyy-MM-dd"), Start = DateTime.Today.AddDays(-25).ToString("yyyy-MM-dd") },
                            new CountdownItem { Name = "Abgabe", Date = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"), Start = DateTime.Today.AddDays(-9).ToString("yyyy-MM-dd") },
                        };
                    }
                    if (q["pill"] != null) { Settings.CountdownPill = q["pill"] == "1"; extrasTick = 39; ExtrasTick(); return true; }
                    if (q["today"] == "1") { CountdownAlert("Urlaub"); return true; }
                    ShowCountdown();
                    return true;
                case "timerdemo":   // Beispiel-Timer, &done=60 (% schon rum), &open=1 öffnet ihn; &pick=1 zeigt die Auswahl der Dauer
                {
                    if (q["pick"] == "1") { ShowTimerMenu(); return true; }
                    var demo = new TimerActivity(TimeSpan.FromMinutes(25), "Pizza", Ui.Orange) { Host = this, Id = "demo-timer" }.Started(int.TryParse(q["done"], out int rum) ? rum / 100.0 : .6);
                    Add(demo);
                    if (q["open"] == "1") Expand(demo);
                    return true;
                }
                case "rain":   // &min=10&thunder=1 Hinweis zeigen; &check=1 echte Abfrage sofort
                    if (q["check"] == "1") { rainChecked = rainWarned = DateTime.MinValue; RainTick(); return true; }
                    RainAlert(int.TryParse(q["min"], out int m) ? m : 10, q["thunder"] == "1");
                    return true;
                case "pickersnap":   // Farbwähler auf der Seite Farbverläufe öffnen und als Bild speichern (&path=…)
                {
                    OpenSetup("gradients");
                    var sp = q["path"];
                    var t1 = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
                    t1.Tick += (s, e) =>
                    {
                        t1.Stop();
                        if (setupWin?.Content is not FrameworkElement c) return;
                        ColorPicker.Show(c, q["color"] ?? "#FF375F", Settings, _ => { }, () => { });
                        var t2 = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(0.8) };
                        t2.Tick += (s2, e2) =>
                        {
                            t2.Stop();
                            if (sp == null || ColorPicker.Current?.Child is not FrameworkElement pc) return;
                            var rt = new System.Windows.Media.Imaging.RenderTargetBitmap((int)pc.ActualWidth, (int)pc.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                            rt.Render(pc);
                            Shelf.SavePng(rt, sp);
                        };
                        t2.Start();
                    };
                    t1.Start();
                    return true;
                }
                case "accentbar":   // Balken in der Akzentfarbe (Einstellung „Balken“ unter Farbverläufe)
                    Alert("accentbar", 4, g => { g.Glyph = "\uE896"; g.Accent = Ui.Accent; g.LeftText = "Lädt herunter …"; g.RightText = "64 %"; g.Progress = 0.64; g.BarInCompact = true; g.CompactW = 300; });
                    return true;
                case "phone":   // &demo=1 QR-Code mit erfundener Datei (ohne Server), &off=1 beenden, &file=Pfad echte Freigabe
                    if (q["off"] == "1") { StopPhoneShare(); return true; }
                    if (!string.IsNullOrEmpty(q["file"])) ShowPhoneShare(new[] { q["file"] });
                    else ShowPhoneShare(new[] { @"C:\Beispiel\Urlaub.jpg" }, true);
                    return true;
            }
            return false;
        }

        /// <summary>Zustand der Freigabe für die Abfrage /phone (nur zum Prüfen, nur von diesem PC).</summary>
        public string PhoneState() => System.Text.Json.JsonSerializer.Serialize(new { running = phone.Running, url = phone.Url, downloads = phone.Downloads });
    }
}
