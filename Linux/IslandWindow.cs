using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;

namespace DynamicIsland.Linux
{
    /// <summary>
    /// Die Insel: schwarze Pille oben in der Mitte. Kompakt zeigt sie Uhrzeit, Musik oder Timer,
    /// angeklickt wächst sie federnd zu Seiten (Start, Musik, Wetter, Weltuhr, Timer, Kalender).
    /// </summary>
    public sealed class IslandWindow : Window
    {
        public readonly Settings Settings;
        public readonly MediaService Media = new MediaService();
        public readonly WeatherService Weather;
        public readonly CalendarService Calendar;
        public readonly SystemInfo System = new SystemInfo();
        public readonly TimerService Timer = new TimerService();

        const double Shadow = 26;
        const double PageW = 440, PageH = 252, PageR = 40;
        const string SettingsGlyph = "M4 7h9 M17 7h3 M15 5v4 M4 17h3 M11 17h9 M9 15v4";

        readonly Border pill;
        readonly Panel compactLayer, alertLayer, expandedLayer, pageHost;
        readonly StackPanel nav;
        readonly Spring w = new Spring(200), h = new Spring(34), r = new Spring(17);
        readonly Spring pageX = new Spring(0) { Stiffness = 380, Damping = 0.9, Epsilon = 0.3 };
        readonly List<(Control c, ScaleTransform st, Spring s)> pops = new();
        readonly List<Page> allPages;
        List<Page> pages;
        Page page;
        bool expanded, hover, frameQueued;
        double winW, winH;
        DateTime lastFrame;
        readonly DispatcherTimer tick, collapseTimer, barsTimer;
        int tickCount;

        // kompakte Ansichten
        Grid idleView, mediaView, timerView;
        TextBlock idleTime, idleRight, mediaTitle, timerText;
        ContentControl idleIcon;
        Image mediaCover;
        Bars bars;

        // Hinweis
        string alertKind;
        DateTime alertUntil;
        double alertW, alertH;

        public IslandWindow(Settings settings, bool demo)
        {
            Settings = settings;
            Weather = new WeatherService(settings);
            Calendar = new CalendarService(settings);
            Media.Demo = demo;
            System.Demo = demo;
            Ui.Accent = Ui.ParseColor(settings.Accent, Ui.Blue);

            Title = "Die Geile Insel";
            SystemDecorations = SystemDecorations.None;
            TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
            Background = Brushes.Transparent;
            CanResize = false;
            ShowInTaskbar = false;
            Topmost = true;
            ShowActivated = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            SizeToContent = SizeToContent.Manual;
            FontFamily = Ui.Font;

            compactLayer = new Panel();
            alertLayer = new Panel { IsVisible = false };
            expandedLayer = new Panel { IsVisible = false, Opacity = 0 };
            pageHost = new Panel { ClipToBounds = false };
            nav = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center };

            var exp = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), Margin = new Thickness(24, 10, 24, 20) };
            var navRow = new Grid();
            navRow.Children.Add(nav);
            var gear = Ui.RoundButton(Ui.Icon(SettingsGlyph, 14, Ui.Faint, true, 2), 26, OpenSettings);
            gear.HorizontalAlignment = HorizontalAlignment.Right;
            navRow.Children.Add(gear);
            exp.Children.Add(navRow);
            Grid.SetRow(pageHost, 1);
            pageHost.Margin = new Thickness(0, 10, 0, 0);
            exp.Children.Add(pageHost);
            expandedLayer.Children.Add(exp);

            BuildCompact();

            pill = new Border
            {
                Background = Brushes.Black,
                ClipToBounds = true,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Width = w.Value, Height = h.Value,
                CornerRadius = new CornerRadius(r.Value),
                BoxShadow = new BoxShadows(new BoxShadow { Blur = 22, OffsetY = 6, Color = Color.FromArgb(110, 0, 0, 0) }),
                Child = new Panel { Children = { compactLayer, alertLayer, expandedLayer } },
            };
            Content = new Panel { Children = { pill } };
            pill.Margin = new Thickness(Shadow, 0, Shadow, Shadow);

            pill.PointerEntered += (s, e) => { hover = true; collapseTimer.Stop(); Relayout(); };
            pill.PointerExited += (s, e) => { hover = false; if (expanded) collapseTimer.Start(); Relayout(); };
            pill.PointerReleased += OnPillClick;
            pill.PointerWheelChanged += (s, e) =>
            {
                if (!expanded) return;
                double d = Math.Abs(e.Delta.X) > Math.Abs(e.Delta.Y) ? e.Delta.X : e.Delta.Y;
                if (Math.Abs(d) < 0.5) return;
                Step(d < 0 ? 1 : -1);
                e.Handled = true;
            };
            Deactivated += (s, e) => { if (expanded && !hover) Collapse(); };

            var menu = new ContextMenu();
            menu.Items.Add(Item("Einstellungen", OpenSettings));
            MenuItem demoItem = null;
            demoItem = Item(demo ? "Demo-Modus beenden" : "Demo-Modus", () =>
            {
                Media.Demo = System.Demo = !Media.Demo;
                demoItem.Header = Media.Demo ? "Demo-Modus beenden" : "Demo-Modus";
                Media.RefreshAsync();
            });
            menu.Items.Add(demoItem);
            menu.Items.Add(new Separator());
            menu.Items.Add(Item("Beenden", () => App.Quit()));
            pill.ContextMenu = menu;

            allPages = new List<Page> { new HomePage(this), new MediaPage(this), new WeatherPage(this), new WorldClockPage(this), new TimerPage(this), new CalendarPage(this) };
            ApplyPages();

            Media.TrackChanged += () => { if (Settings.TrackAlerts && !expanded) ShowAlert("track", 3.2); };
            System.PowerChanged += on => { if (Settings.BatteryAlerts) ShowAlert(on ? "plug" : "unplug", 2.6); };
            System.BatteryLow += p => { if (Settings.BatteryAlerts) ShowAlert("low", 4); };
            Timer.Finished += () => ShowAlert("timerdone", 6);

            collapseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
            collapseTimer.Tick += (s, e) => { collapseTimer.Stop(); if (!hover) Collapse(); };
            tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            tick.Tick += (s, e) => OnTick();
            barsTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
            barsTimer.Tick += (s, e) => bars.InvalidateVisual();

            Opened += (s, e) =>
            {
                winW = winH = 0;
                Relayout();
                SyncWindow(true);
                tick.Start();
                System.Refresh();
                Media.RefreshAsync();
                Weather.RefreshAsync();
                Calendar.RefreshAsync();
                OnTick();
                // Demo: einmal den Titel-Hinweis zeigen (für Aufnahmen)
                if (demo) DispatcherTimer.RunOnce(() => { if (!expanded) ShowAlert("track", 3.2); }, TimeSpan.FromSeconds(2.5));
            };
        }

        static MenuItem Item(string text, Action a)
        {
            var m = new MenuItem { Header = text };
            m.Click += (s, e) => a();
            return m;
        }

        // ---------------- kompakte Ansichten ----------------
        void BuildCompact()
        {
            idleView = Row();
            idleTime = Ui.Text("", 13.5);
            idleView.Children.Add(Cell(idleTime, 0));
            var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, HorizontalAlignment = HorizontalAlignment.Right };
            idleIcon = new ContentControl();
            idleRight = Ui.Text("", 13);
            right.Children.Add(idleIcon); right.Children.Add(idleRight);
            idleView.Children.Add(Cell(right, 2));

            mediaView = Row();
            mediaCover = new Image { Width = 22, Height = 22, Stretch = Stretch.UniformToFill };
            mediaView.Children.Add(Cell(new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(6), ClipToBounds = true, Background = Ui.Fill, Child = mediaCover }, 0));
            mediaTitle = Ui.Text("", 12, Ui.Dim, FontWeight.Medium);
            mediaTitle.Margin = new Thickness(10, 0);
            mediaTitle.HorizontalAlignment = HorizontalAlignment.Center;
            mediaView.Children.Add(Cell(mediaTitle, 1));
            bars = new Bars();
            mediaView.Children.Add(Cell(bars, 2));

            timerView = Row();
            var tl = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            tl.Children.Add(Ui.Icon(Icons.Timer, 15, Ui.Br(Ui.Orange), true, 2.2));
            tl.Children.Add(Ui.Text("Timer", 13, Ui.Br(Ui.Orange)));
            timerView.Children.Add(Cell(tl, 0));
            timerText = Ui.Text("", 14, Ui.Br(Ui.Orange), FontWeight.SemiBold);
            timerView.Children.Add(Cell(timerText, 2));

            compactLayer.Children.Add(idleView);
            compactLayer.Children.Add(mediaView);
            compactLayer.Children.Add(timerView);
        }

        static Grid Row() => new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            Margin = new Thickness(14, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };

        static Control Cell(Control c, int col) { Grid.SetColumn(c, col); c.VerticalAlignment = VerticalAlignment.Center; return c; }

        string CompactKind => Timer.Active ? "timer" : Media.HasMedia ? "media" : "idle";

        void UpdateCompact()
        {
            string k = CompactKind;
            idleView.IsVisible = k == "idle";
            mediaView.IsVisible = k == "media";
            timerView.IsVisible = k == "timer";
            var now = DateTime.Now;
            idleTime.Text = now.ToString("HH:mm");
            if (k == "idle")
            {
                if (Weather.HasData)
                {
                    idleRight.Text = WeatherService.Deg(Weather.Temp);
                    string sig = Weather.Code + "/" + Weather.IsDay;
                    if (idleIcon.Tag as string != sig) { idleIcon.Content = WeatherIcon.Create(Weather.Code, Weather.IsDay, 17); idleIcon.Tag = sig; }
                }
                else if (System.HasBattery) { idleRight.Text = System.Battery + " %"; idleIcon.Content = null; idleIcon.Tag = null; }
                else { idleRight.Text = now.ToString("ddd d.", Ui.De); idleIcon.Content = null; idleIcon.Tag = null; }
            }
            else if (k == "media")
            {
                mediaCover.Source = Media.Cover;
                mediaTitle.Text = Media.Title;
                bars.Playing = Media.Playing;
                bars.Color = Media.Playing ? Ui.Accent : Ui.Gray;
            }
            else timerText.Text = Ui.Duration(Timer.Remaining);

            bool animBars = k == "media" && Media.Playing && !expanded && alertKind == null;
            if (animBars && !barsTimer.IsEnabled) barsTimer.Start();
            else if (!animBars && barsTimer.IsEnabled) { barsTimer.Stop(); bars.InvalidateVisual(); }
        }

        // ---------------- Hinweise ----------------
        public void ShowAlert(string kind, double seconds)
        {
            alertKind = kind;
            alertUntil = DateTime.Now.AddSeconds(seconds);
            alertLayer.Children.Clear();
            alertH = 40; alertW = 300;
            Control content;
            switch (kind)
            {
                case "track":
                {
                    var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,12,*,Auto"), Margin = new Thickness(10, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
                    var img = new Image { Source = Media.Cover, Width = 38, Height = 38, Stretch = Stretch.UniformToFill };
                    g.Children.Add(Cell(new Border { Width = 38, Height = 38, CornerRadius = new CornerRadius(10), ClipToBounds = true, Background = Ui.Fill, Child = img }, 0));
                    var t = new StackPanel();
                    t.Children.Add(Ui.Text(Media.Title, 14));
                    t.Children.Add(Ui.Text(string.IsNullOrEmpty(Media.Artist) ? Media.AppName : Media.Artist, 12, Ui.Dim, FontWeight.Medium));
                    g.Children.Add(Cell(t, 2));
                    var b = new Bars { Playing = true, Color = Ui.Accent, Margin = new Thickness(10, 0, 0, 0) };
                    g.Children.Add(Cell(b, 3));
                    content = g; alertW = 360; alertH = 58;
                    var bt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
                    bt.Tick += (s, e) => { b.InvalidateVisual(); if (alertKind != "track") bt.Stop(); };
                    bt.Start();
                    break;
                }
                case "plug":
                case "unplug":
                case "low":
                {
                    var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(14, 0), VerticalAlignment = VerticalAlignment.Center };
                    var col = kind == "plug" ? Ui.Green : kind == "low" ? Ui.Red : Ui.White.Color();
                    g.Children.Add(Cell(Ui.Text(kind == "plug" ? "Lädt" : kind == "low" ? "Akku schwach" : "Akku", 13.5, Ui.Br(col)), 0));
                    var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7, HorizontalAlignment = HorizontalAlignment.Right };
                    right.Children.Add(Ui.Text(System.Battery + " %", 13.5, Ui.Br(col)));
                    var bg = new BatteryGlyph(26); bg.Set(System.Battery, kind == "plug");
                    right.Children.Add(bg);
                    g.Children.Add(Cell(right, 2));
                    content = g; alertW = 280; alertH = 38;
                    break;
                }
                case "timerdone":
                {
                    var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,10,*,Auto"), Margin = new Thickness(14, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
                    g.Children.Add(Cell(Ui.Icon(Icons.Bell, 18, Ui.Br(Ui.Orange), true, 2), 0));
                    g.Children.Add(Cell(Ui.Text("Timer abgelaufen", 14, Ui.Br(Ui.Orange)), 2));
                    var again = Ui.Chip("Nochmal", () => { Timer.Start(Timer.Total); EndAlert(); });
                    g.Children.Add(Cell(again, 3));
                    content = g; alertW = 320; alertH = 44;
                    break;
                }
                default: return;
            }
            alertLayer.Children.Add(content);
            Relayout();
        }

        void EndAlert() { alertKind = null; Relayout(); }

        // ---------------- Seiten ----------------
        public void ApplyPages()
        {
            pages = allPages.Where(p => Settings.Pages.Contains(p.Key)).ToList();
            if (pages.Count == 0) pages = allPages.Take(1).ToList();
            nav.Children.Clear();
            foreach (var p in pages)
            {
                var pp = p;
                var icon = Ui.Icon(p.Glyph, 15, Ui.Faint, p.GlyphStroke, 2);
                var b = Ui.RoundButton(icon, 28, () => ShowPage(pp.Key));
                b.Tag = p;
                nav.Children.Add(b);
            }
            if (page != null && !pages.Contains(page)) page = null;
            HighlightNav();
        }

        void HighlightNav()
        {
            foreach (var c in nav.Children.OfType<Border>())
            {
                bool on = c.Tag == page;
                c.Background = on ? Ui.Fill : Brushes.Transparent;
                if (c.Child is Viewbox vb && vb.Child is Canvas cv && cv.Children[0] is Avalonia.Controls.Shapes.Path p)
                {
                    var br = on ? Ui.White : Ui.Faint;
                    if (p.Stroke != null) p.Stroke = br; else p.Fill = br;
                }
            }
        }

        public void ShowPage(string key)
        {
            var p = pages.FirstOrDefault(x => x.Key == key) ?? allPages.FirstOrDefault(x => x.Key == key);
            if (p == null) return;
            int dir = page == null ? 0 : Math.Sign(pages.IndexOf(p) - pages.IndexOf(page));
            SetPage(p, dir);
            if (!expanded) Expand();
        }

        void Step(int d)
        {
            if (pages.Count < 2) return;
            int i = Math.Max(0, pages.IndexOf(page));
            int n = Math.Clamp(i + d, 0, pages.Count - 1);
            if (n != i) SetPage(pages[n], d);
        }

        void SetPage(Page p, int dir)
        {
            if (p == page) return;
            page = p;
            pageHost.Children.Clear();
            var v = p.View;
            v.RenderTransform = new TranslateTransform();
            pageHost.Children.Add(v);
            p.Update();
            if (dir != 0) { pageX.Value = dir * 46; pageX.Velocity = 0; pageX.Target = 0; }
            else pageX.Snap(0);
            HighlightNav();
            Animate();
        }

        void OnPillClick(object sender, PointerReleasedEventArgs e)
        {
            if (e.InitialPressMouseButton != MouseButton.Left || e.Handled) return;
            if (expanded) return;
            if (alertKind == "track" || CompactKind == "media") ShowPage("media");
            else if (CompactKind == "timer" || alertKind == "timerdone") ShowPage("timer");
            else ShowPage(page?.Key ?? "home");
            if (page == null) ShowPage(pages[0].Key);
            alertKind = null;
            Relayout();
        }

        void Expand()
        {
            expanded = true;
            if (page == null) SetPage(pages[0], 0);
            Activate();
            Relayout();
        }

        public void Collapse()
        {
            if (!expanded) return;
            expanded = false;
            Relayout();
        }

        // ---------------- Größe, Federn, Fenster ----------------
        void Relayout()
        {
            if (alertKind != null && DateTime.Now > alertUntil) alertKind = null;
            double tw, th, tr;
            if (expanded) { tw = PageW; th = PageH; tr = PageR; }
            else if (alertKind != null) { tw = alertW; th = alertH; tr = alertH / 2; }
            else
            {
                switch (CompactKind)
                {
                    case "media": tw = 320; break;
                    case "timer": tw = 236; break;
                    default: tw = 210; break;
                }
                th = 34; tr = 17;
                if (hover) { tw += 12; th += 3; tr += 1.5; }
            }
            // größer werden: federnd mit Überschwingen; kleiner werden: ruhiger
            bool grow = tw > w.Target || th > h.Target;
            w.Damping = h.Damping = r.Damping = grow ? 0.72 : 0.9;
            w.Stiffness = h.Stiffness = r.Stiffness = expanded ? 260 : 320;
            w.Target = tw; h.Target = th; r.Target = tr;

            alertLayer.IsVisible = alertKind != null && !expanded;
            expandedLayer.IsVisible = expanded || expandedLayer.Opacity > 0.01;
            UpdateCompact();
            Animate();
        }

        void Animate()
        {
            if (frameQueued) return;
            frameQueued = true;
            lastFrame = DateTime.Now;
            RequestAnimationFrame(Frame);
        }

        void Frame(TimeSpan _)
        {
            frameQueued = false;
            var now = DateTime.Now;
            double dt = Math.Clamp((now - lastFrame).TotalSeconds, 0.001, 0.05);
            lastFrame = now;
            w.Step(dt); h.Step(dt); r.Step(dt); pageX.Step(dt);
            pill.Width = Math.Max(20, w.Value);
            pill.Height = Math.Max(20, h.Value);
            pill.CornerRadius = new CornerRadius(Math.Clamp(r.Value, 0, pill.Height / 2));

            // Inhalt an die Größe gekoppelt einblenden (erst wenn genug Platz ist)
            double pr = Math.Clamp((h.Value - 60) / (PageH - 60), 0, 1);
            expandedLayer.Opacity = expanded ? pr * pr : Math.Min(expandedLayer.Opacity, pr * pr * 0.6);
            expandedLayer.IsVisible = expandedLayer.Opacity > 0.01;
            double cTarget = expanded ? 0 : 1;
            compactLayer.Opacity += (cTarget - compactLayer.Opacity) * Math.Min(1, dt * (expanded ? 30 : 9));
            compactLayer.IsVisible = alertKind == null && compactLayer.Opacity > 0.01;
            if (alertLayer.IsVisible) alertLayer.Opacity = Math.Clamp((h.Value - 30) / Math.Max(1, alertH - 30), 0, 1);

            if (page != null && pageHost.Children.Count > 0 && pageHost.Children[0].RenderTransform is TranslateTransform tt)
            {
                tt.X = pageX.Value;
                pageHost.Children[0].Opacity = 1 - Math.Min(1, Math.Abs(pageX.Value) / 60);
            }

            bool busy = !w.Resting || !h.Resting || !r.Resting || !pageX.Resting;
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var (c, st, s) = pops[i];
                s.Step(dt);
                st.ScaleX = st.ScaleY = s.Value;
                if (s.Resting) pops.RemoveAt(i); else busy = true;
            }
            busy |= (expanded && expandedLayer.Opacity < 0.99) || (Math.Abs(compactLayer.Opacity - cTarget) > 0.01);
            SyncWindow(!busy);
            if (busy) Animate();
        }

        /// <summary>Federnder Skalierungs-Effekt: von „from“ auf 1 (oder mit keep auf „from“ bleiben).</summary>
        public void Pop(Control c, double from, bool keep = false)
        {
            if (c.RenderTransform is not ScaleTransform st) { st = new ScaleTransform(1, 1); c.RenderTransform = st; c.RenderTransformOrigin = RelativePoint.Center; }
            pops.RemoveAll(p => p.c == c);
            var s = new Spring(keep ? st.ScaleX : from) { Target = keep ? from : 1, Stiffness = 420, Damping = keep ? 0.85 : 0.55, Epsilon = 0.002 };
            pops.Add((c, st, s));
            Animate();
        }

        /// <summary>Fenstergröße folgt der Insel: beim Wachsen sofort groß, beim Schrumpfen erst wenn die Feder ruht
        /// (sonst würde die durchsichtige Fläche Klicks auf Fenster darunter abfangen).</summary>
        void SyncWindow(bool resting)
        {
            double needW = Math.Max(w.Value, w.Target) + 2 * Shadow;
            double needH = Math.Max(h.Value, h.Target) + Shadow;
            double nw = winW, nh = winH;
            if (needW > winW) nw = needW + 24;
            if (needH > winH) nh = needH + 16;
            if (resting) { nw = w.Target + 2 * Shadow; nh = h.Target + Shadow; }
            if (Math.Abs(nw - winW) < 0.5 && Math.Abs(nh - winH) < 0.5) return;
            winW = nw; winH = nh;
            Width = winW; Height = winH;
            Place();
        }

        void Place()
        {
            var screens = Screens?.All;
            if (screens == null || screens.Count == 0) return;
            var sc = Settings.Screen > 0 && Settings.Screen < screens.Count ? screens[Settings.Screen] : (Screens.Primary ?? screens[0]);
            double scale = sc.Scaling;
            var b = sc.Bounds;
            int x = b.X + (int)Math.Round((b.Width - winW * scale) / 2);
            int y = b.Y + (int)Math.Round(Settings.TopOffset * scale);
            var pos = new PixelPoint(x, y);
            if (Position != pos) Position = pos;
        }

        public void Reposition() { winW = winH = 0; SyncWindow(true); }

        // ---------------- Takt ----------------
        void OnTick()
        {
            tickCount++;
            Timer.Tick();
            if (tickCount % 4 == 0) Media.RefreshAsync();
            if (tickCount % 8 == 0) System.Refresh();
            if (tickCount % 240 == 1) Weather.RefreshAsync();
            if (tickCount % 2400 == 1) Calendar.RefreshAsync();
            if (alertKind != null && DateTime.Now > alertUntil) EndAlert();
            if (expanded) page?.Update();
            UpdateCompact();
            // Größe kann sich ändern (Musik startet, Timer endet …)
            Relayout();
        }

        void OpenSettings()
        {
            Collapse();
            SettingsWindow.ShowFor(this);
        }

        public void SettingsChanged()
        {
            Ui.Accent = Ui.ParseColor(Settings.Accent, Ui.Blue);
            ApplyPages();
            Weather.RefreshAsync(true);
            Calendar.RefreshAsync();
            Reposition();
            Relayout();
        }
    }

    static class ColorExt
    {
        public static Color Color(this IBrush b) => b is ISolidColorBrush s ? s.Color : Colors.White;
    }
}
