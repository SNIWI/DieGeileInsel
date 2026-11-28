using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace DynamicIsland.Linux
{
    /// <summary>Eine Seite der großen Insel.</summary>
    public abstract class Page
    {
        protected readonly IslandWindow Host;
        Control view;
        protected Page(IslandWindow host) => Host = host;
        public abstract string Key { get; }
        public abstract string Glyph { get; }
        public virtual bool GlyphStroke => false;
        public Control View => view ??= Build();
        protected abstract Control Build();
        /// <summary>Wird ~4× pro Sekunde aufgerufen, solange die Seite sichtbar ist.</summary>
        public virtual void Update() { }

        protected static Grid Columns(params string[] defs)
        {
            var g = new Grid();
            foreach (var d in defs) g.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Parse(d)));
            return g;
        }

        protected static T At<T>(T c, int col, int row = 0) where T : Control
        {
            Grid.SetColumn(c, col); Grid.SetRow(c, row);
            return c;
        }
    }

    // ================= Start =================
    public sealed class HomePage : Page
    {
        public HomePage(IslandWindow h) : base(h) { }
        public override string Key => "home";
        public override string Glyph => Icons.Home;

        TextBlock time, date, wTemp, wText, batText, calTitle, calTime, mTitle, mArtist;
        ContentControl wIcon;
        BatteryGlyph bat;
        Border media, cal, batRow;
        Image mCover;
        ContentControl mPlay;
        int lastCode = -1; bool lastDay;

        protected override Control Build()
        {
            var g = Columns("*", "16", "*");
            // links: Uhr (antippen → Weltuhr)
            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2, Background = Brushes.Transparent };
            time = Ui.Text("", 52, null, FontWeight.Bold);
            date = Ui.Text("", 15, Ui.Dim, FontWeight.Medium);
            left.Children.Add(time);
            left.Children.Add(date);
            Ui.Press(left, () => Host.ShowPage("worldclock"));
            g.Children.Add(At(left, 0));

            var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 8 };
            // Wetter
            var w = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Background = Brushes.Transparent };
            wIcon = new ContentControl { Width = 30, Height = 30 };
            var wt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            wTemp = Ui.Text("–", 17, null, FontWeight.Bold);
            wText = Ui.Text("", 11.5, Ui.Dim, FontWeight.Medium);
            wt.Children.Add(wTemp); wt.Children.Add(wText);
            w.Children.Add(wIcon); w.Children.Add(wt);
            Ui.Press(w, () => Host.ShowPage("weather"));
            right.Children.Add(w);

            // Nächster Termin
            var cs = new StackPanel { Spacing = 0 };
            calTitle = Ui.Text("", 13); calTime = Ui.Text("", 11.5, Ui.Dim, FontWeight.Medium);
            cs.Children.Add(calTitle); cs.Children.Add(calTime);
            cal = new Border { BorderBrush = Ui.Br(Ui.Red), BorderThickness = new Thickness(2.5, 0, 0, 0), Padding = new Thickness(8, 1, 0, 1), Child = cs, Background = Brushes.Transparent };
            Ui.Press(cal, () => Host.ShowPage("calendar"));
            right.Children.Add(cal);

            // Akku
            var br = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7 };
            bat = new BatteryGlyph(22);
            batText = Ui.Text("", 12.5, Ui.Dim, FontWeight.Medium);
            br.Children.Add(bat); br.Children.Add(batText);
            batRow = new Border { Child = br };
            right.Children.Add(batRow);

            // Musik (klein)
            var mg = Columns("Auto", "8", "*", "Auto");
            mCover = new Image { Width = 30, Height = 30, Stretch = Stretch.UniformToFill };
            mg.Children.Add(At(new Border { CornerRadius = new CornerRadius(7), ClipToBounds = true, Child = mCover, Background = Ui.Fill }, 0));
            var mt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            mTitle = Ui.Text("", 12.5); mArtist = Ui.Text("", 11, Ui.Dim, FontWeight.Medium);
            mt.Children.Add(mTitle); mt.Children.Add(mArtist);
            mg.Children.Add(At(mt, 2));
            mPlay = new ContentControl();
            var pb = Ui.RoundButton(mPlay, 30, () => Host.Media.PlayPause());
            mg.Children.Add(At(pb, 3));
            media = new Border { Child = mg, Background = Brushes.Transparent };
            Ui.Press(media, () => Host.ShowPage("media"));
            right.Children.Add(media);

            g.Children.Add(At(right, 2));
            return g;
        }

        public override void Update()
        {
            var now = DateTime.Now;
            time.Text = now.ToString(Host.Settings.ShowSeconds ? "HH:mm:ss" : "HH:mm");
            date.Text = now.ToString("dddd, d. MMMM", Ui.De);

            var w = Host.Weather;
            if (w.HasData)
            {
                wTemp.Text = WeatherService.Deg(w.Temp);
                wText.Text = WeatherService.Text(w.Code) + (string.IsNullOrEmpty(w.Place) ? "" : " · " + w.Place);
                if (w.Code != lastCode || w.IsDay != lastDay) { wIcon.Content = WeatherIcon.Create(w.Code, w.IsDay, 30); lastCode = w.Code; lastDay = w.IsDay; }
            }
            else { wTemp.Text = "Wetter"; wText.Text = string.IsNullOrEmpty(w.Error) ? "wird geladen …" : w.Error; wIcon.Content = null; lastCode = -1; }

            var next = Host.Calendar.Upcoming(1, 24 * 7).FirstOrDefault();
            cal.IsVisible = next != null;
            if (next != null)
            {
                calTitle.Text = next.Title ?? "Termin";
                calTime.Text = CalendarPage.When(next);
            }

            var s = Host.System;
            batRow.IsVisible = s.HasBattery && !Host.Media.HasMedia;
            if (s.HasBattery) { bat.Set(s.Battery, s.Charging); batText.Text = s.Battery + " %" + (s.Charging ? " · lädt" : ""); }

            var m = Host.Media;
            media.IsVisible = m.HasMedia;
            if (m.HasMedia)
            {
                mTitle.Text = m.Title;
                mArtist.Text = string.IsNullOrEmpty(m.Artist) ? m.AppName : m.Artist;
                mCover.Source = m.Cover;
                string glyph = m.Playing ? Icons.Pause : Icons.Play;
                if (mPlay.Tag as string != glyph) { mPlay.Content = Ui.Icon(glyph, 15); mPlay.Tag = glyph; }
            }
        }
    }

    // ================= Musik =================
    public sealed class MediaPage : Page
    {
        public MediaPage(IslandWindow h) : base(h) { }
        public override string Key => "media";
        public override string Glyph => Icons.Music;

        Image cover;
        Border coverBox;
        TextBlock title, artist, app, elapsed, remain, empty;
        SeekBar seek;
        ContentControl playIcon;
        Border playBtn;
        Grid full;
        string shownGlyph;
        string lastTitle;

        protected override Control Build()
        {
            var root = new Panel();
            empty = Ui.Text("", 14, Ui.Dim, FontWeight.Medium);
            empty.HorizontalAlignment = HorizontalAlignment.Center;
            empty.TextWrapping = TextWrapping.Wrap;
            empty.TextAlignment = TextAlignment.Center;
            empty.MaxWidth = 340;
            root.Children.Add(empty);

            full = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto") };
            var top = Columns("Auto", "14", "*");
            cover = new Image { Stretch = Stretch.UniformToFill };
            coverBox = new Border
            {
                Width = 72, Height = 72, CornerRadius = new CornerRadius(14), ClipToBounds = true, Background = Ui.Fill, Child = cover,
                RenderTransform = new ScaleTransform(1, 1), RenderTransformOrigin = RelativePoint.Center,
                BoxShadow = new BoxShadows(new BoxShadow { Blur = 18, OffsetY = 4, Color = Color.FromArgb(120, 0, 0, 0) }),
            };
            top.Children.Add(At(coverBox, 0));
            var tx = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 1 };
            app = Ui.Text("", 11, Ui.Dim, FontWeight.Medium);
            title = Ui.Text("", 18, null, FontWeight.Bold);
            artist = Ui.Text("", 14, Ui.Dim, FontWeight.Medium);
            tx.Children.Add(app); tx.Children.Add(title); tx.Children.Add(artist);
            top.Children.Add(At(tx, 2));
            full.Children.Add(At(top, 0, 0));

            seek = new SeekBar { Margin = new Thickness(0, 14, 0, 0) };
            seek.Seeked += v => { if (Host.Media.Duration > TimeSpan.Zero) Host.Media.Seek(TimeSpan.FromSeconds(Host.Media.Duration.TotalSeconds * v)); };
            full.Children.Add(At(seek, 0, 2));

            var times = Columns("*", "*");
            elapsed = Ui.Text("", 11, Ui.Dim, FontWeight.Medium);
            remain = Ui.Text("", 11, Ui.Dim, FontWeight.Medium);
            remain.HorizontalAlignment = HorizontalAlignment.Right;
            times.Children.Add(At(elapsed, 0)); times.Children.Add(At(remain, 1));

            var controls = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 26, Margin = new Thickness(0, 2, 0, 0) };
            controls.Children.Add(Ui.RoundButton(Ui.Icon(Icons.Prev, 24), 44, () => { Host.Media.Previous(); }));
            playIcon = new ContentControl { RenderTransform = new ScaleTransform(1, 1), RenderTransformOrigin = RelativePoint.Center };
            playBtn = Ui.RoundButton(playIcon, 50, () => { Host.Media.PlayPause(); });
            controls.Children.Add(playBtn);
            controls.Children.Add(Ui.RoundButton(Ui.Icon(Icons.Next, 24), 44, () => { Host.Media.Next(); }));
            var bottom = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto") };
            bottom.Children.Add(At(times, 0, 0));
            bottom.Children.Add(At(controls, 0, 1));
            full.Children.Add(At(bottom, 0, 3));
            root.Children.Add(full);
            return root;
        }

        public override void Update()
        {
            var m = Host.Media;
            full.IsVisible = m.HasMedia;
            empty.IsVisible = !m.HasMedia;
            if (!m.HasMedia)
            {
                empty.Text = m.Available ? "Gerade läuft nichts.\nStarte Musik in Spotify, im Browser oder einem anderen Player."
                                         : "„playerctl“ fehlt.\nInstallieren: sudo apt install playerctl (bzw. dnf / pacman)";
                return;
            }
            title.Text = m.Title;
            artist.Text = m.Artist;
            app.Text = m.AppName.ToUpperInvariant();
            cover.Source = m.Cover;
            if (lastTitle != null && lastTitle != m.Title) Host.Pop(coverBox, 0.9);
            lastTitle = m.Title;

            bool hasLen = m.Duration > TimeSpan.Zero;
            seek.IsVisible = hasLen;
            elapsed.IsVisible = remain.IsVisible = hasLen;
            if (hasLen)
            {
                var p = m.Position;
                seek.Set(p.TotalSeconds / m.Duration.TotalSeconds);
                elapsed.Text = Ui.Duration(p);
                remain.Text = "-" + Ui.Duration(m.Duration - p);
            }

            // Wechsel Play ↔ Pause: kurz kleiner, Symbol tauschen, federnd zurück
            string glyph = m.Playing ? Icons.Pause : Icons.Play;
            if (glyph != shownGlyph)
            {
                bool first = shownGlyph == null;
                shownGlyph = glyph;
                playIcon.Content = Ui.Icon(glyph, 30);
                if (!first) Host.Pop(playIcon, 0.4);
                Host.Pop(coverBox, m.Playing ? 1.0 : 0.88, keep: true);
            }
        }
    }

    // ================= Wetter =================
    public sealed class WeatherPage : Page
    {
        public WeatherPage(IslandWindow h) : base(h) { }
        public override string Key => "weather";
        public override string Glyph => Icons.Cloud;

        TextBlock temp, desc, place, extra, msg;
        ContentControl icon;
        Avalonia.Controls.Primitives.UniformGrid hours;
        Grid full;
        DateTime built;

        protected override Control Build()
        {
            var root = new Panel();
            msg = Ui.Text("", 14, Ui.Dim, FontWeight.Medium);
            msg.HorizontalAlignment = HorizontalAlignment.Center;
            msg.TextWrapping = TextWrapping.Wrap;
            root.Children.Add(msg);

            full = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };
            var top = Columns("Auto", "12", "*", "Auto");
            icon = new ContentControl();
            top.Children.Add(At(icon, 0));
            var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            place = Ui.Text("", 12, Ui.Dim, FontWeight.Medium);
            temp = Ui.Text("", 40, null, FontWeight.Bold);
            t.Children.Add(place); t.Children.Add(temp);
            top.Children.Add(At(t, 2));
            var r = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            desc = Ui.Text("", 15); desc.HorizontalAlignment = HorizontalAlignment.Right;
            extra = Ui.Text("", 11.5, Ui.Dim, FontWeight.Medium); extra.HorizontalAlignment = HorizontalAlignment.Right;
            r.Children.Add(desc); r.Children.Add(extra);
            top.Children.Add(At(r, 3));
            full.Children.Add(At(top, 0, 0));

            hours = new Avalonia.Controls.Primitives.UniformGrid { Rows = 1 };
            full.Children.Add(At(new Border { Background = Ui.Br(Color.FromArgb(18, 255, 255, 255)), CornerRadius = new CornerRadius(16), Padding = new Thickness(6, 8), Child = hours }, 0, 1));
            root.Children.Add(full);
            return root;
        }

        public override void Update()
        {
            var w = Host.Weather;
            full.IsVisible = w.HasData;
            msg.IsVisible = !w.HasData;
            if (!w.HasData) { msg.Text = string.IsNullOrEmpty(w.Error) ? "Wetter wird geladen …" : w.Error; return; }
            if (built == w.LastUpdate) return;
            built = w.LastUpdate;
            icon.Content = WeatherIcon.Create(w.Code, w.IsDay, 54);
            temp.Text = WeatherService.Deg(w.Temp);
            place.Text = w.Place;
            desc.Text = WeatherService.Text(w.Code);
            var today = w.Days.FirstOrDefault();
            extra.Text = (today != null ? "H " + WeatherService.Deg(today.Max) + "  T " + WeatherService.Deg(today.Min) + " · " : "") + "Gefühlt " + WeatherService.Deg(w.Feels);
            hours.Children.Clear();
            foreach (var h in w.Hours.Take(7))
            {
                var col = new StackPanel { Spacing = 4 };
                var tt = Ui.Text(h.Time.Hour == DateTime.Now.Hour && h.Time.Date == DateTime.Today ? "Jetzt" : h.Time.ToString("HH"), 11, Ui.Dim, FontWeight.Medium);
                tt.HorizontalAlignment = HorizontalAlignment.Center;
                var ic = WeatherIcon.Create(h.Code, h.Day, 22); ic.HorizontalAlignment = HorizontalAlignment.Center;
                var te = Ui.Text(WeatherService.Deg(h.Temp), 13); te.HorizontalAlignment = HorizontalAlignment.Center;
                col.Children.Add(tt); col.Children.Add(ic); col.Children.Add(te);
                hours.Children.Add(col);
            }
        }
    }

    // ================= Weltuhr =================
    public sealed class WorldClockPage : Page
    {
        public WorldClockPage(IslandWindow h) : base(h) { }
        public override string Key => "worldclock";
        public override string Glyph => Icons.Globe;
        public override bool GlyphStroke => true;

        readonly List<(WorldCity city, TimeZoneInfo zone, Dial dial, TextBlock time, TextBlock off)> rows = new();
        Grid grid;
        string builtFor;

        protected override Control Build()
        {
            grid = new Grid { VerticalAlignment = VerticalAlignment.Center };
            return grid;
        }

        void Rebuild()
        {
            grid.Children.Clear(); grid.RowDefinitions.Clear(); grid.ColumnDefinitions.Clear(); rows.Clear();
            var cities = Host.Settings.WorldClocks.Take(6).ToList();
            bool two = cities.Count > 3;
            int perCol = two ? (cities.Count + 1) / 2 : cities.Count;
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            if (two) { grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(18))); grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star)); }
            for (int i = 0; i < perCol; i++) grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            if (cities.Count == 0)
            {
                var t = Ui.Text("Keine Städte – in den Einstellungen hinzufügen.", 14, Ui.Dim, FontWeight.Medium);
                t.HorizontalAlignment = HorizontalAlignment.Center;
                grid.Children.Add(t);
                return;
            }
            double dialSize = two ? 34 : 44;
            for (int i = 0; i < cities.Count; i++)
            {
                var c = cities[i];
                var zone = Zone(c.Zone);
                var row = Columns("Auto", "10", "*", "Auto");
                row.Margin = new Thickness(0, 3);
                var dial = new Dial { Width = dialSize, Height = dialSize };
                row.Children.Add(At(dial, 0));
                var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                names.Children.Add(Ui.Text(c.Name, two ? 13 : 16));
                var off = Ui.Text("", two ? 10.5 : 12, Ui.Dim, FontWeight.Medium);
                names.Children.Add(off);
                row.Children.Add(At(names, 2));
                var time = Ui.Text("", two ? 17 : 26, null, FontWeight.SemiBold);
                time.Margin = new Thickness(6, 0, 0, 0);
                row.Children.Add(At(time, 3));
                int col = two ? (i / perCol) * 2 : 0;
                grid.Children.Add(At(row, col, two ? i % perCol : i));
                rows.Add((c, zone, dial, time, off));
            }
        }

        public override void Update()
        {
            string sig = string.Join("|", Host.Settings.WorldClocks.Select(c => c.Zone + c.Name));
            if (sig != builtFor) { builtFor = sig; Rebuild(); }
            var here = DateTime.Now;
            bool two = rows.Count > 3;
            foreach (var r in rows)
            {
                var t = r.zone == null ? here : TimeZoneInfo.ConvertTime(DateTime.UtcNow, TimeZoneInfo.Utc, r.zone);
                r.dial.Time = t; r.dial.InvalidateVisual();
                r.time.Text = t.ToString("HH:mm");
                r.off.Text = Offset(t, here, two);
            }
        }

        public static string Offset(DateTime there, DateTime here, bool shortForm)
        {
            double h = Math.Round((there - here).TotalMinutes / 15) / 4.0;
            string day = there.Date == here.Date ? "Heute" : there.Date > here.Date ? "Morgen" : "Gestern";
            if (h == 0) return day + (shortForm ? ", gleich" : ", gleiche Zeit");
            string sign = h > 0 ? "+" : "−";
            double a = Math.Abs(h);
            string num = a % 1 == 0 ? a.ToString("0") : $"{(int)a}:{(int)Math.Round(a % 1 * 60):00}";
            return $"{day}, {sign}{num}" + (shortForm ? "" : " Std.");
        }

        static readonly Dictionary<string, TimeZoneInfo> zones = new();
        public static TimeZoneInfo Zone(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (zones.TryGetValue(id, out var z)) return z;
            try { z = TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch { try { if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var w)) z = TimeZoneInfo.FindSystemTimeZoneById(w); } catch { } }
            zones[id] = z;
            return z;
        }
    }

    // ================= Timer =================
    public sealed class TimerPage : Page
    {
        public TimerPage(IslandWindow h) : base(h) { }
        public override string Key => "timer";
        public override string Glyph => Icons.Timer;
        public override bool GlyphStroke => true;

        Ring ring;
        TextBlock big, sub;
        StackPanel setup, running, presets;
        ContentControl pauseIcon;
        string pauseGlyph;

        protected override Control Build()
        {
            var g = Columns("Auto", "22", "*");
            var ringBox = new Panel { Width = 128, Height = 128 };
            ring = new Ring { Color = Ui.Orange, Thickness = 6 };
            ringBox.Children.Add(ring);
            var center = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            big = Ui.Text("", 30, null, FontWeight.Bold); big.HorizontalAlignment = HorizontalAlignment.Center;
            sub = Ui.Text("", 11, Ui.Dim, FontWeight.Medium); sub.HorizontalAlignment = HorizontalAlignment.Center;
            center.Children.Add(big); center.Children.Add(sub);
            ringBox.Children.Add(center);
            g.Children.Add(At(ringBox, 0));

            var right = new Panel { VerticalAlignment = VerticalAlignment.Center };
            setup = new StackPanel { Spacing = 12 };
            var pm = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
            pm.Children.Add(Ui.RoundButton(Ui.Icon(Icons.Minus, 16, null, true, 2.4), 40, () => Change(-1), Ui.Fill));
            pm.Children.Add(Ui.RoundButton(Ui.Icon(Icons.Plus, 16, null, true, 2.4), 40, () => Change(1), Ui.Fill));
            setup.Children.Add(pm);
            presets = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
            setup.Children.Add(presets);
            var start = new Border
            {
                Background = Ui.Br(Ui.Orange), CornerRadius = new CornerRadius(18), Padding = new Thickness(0, 9), HorizontalAlignment = HorizontalAlignment.Left, Width = 196,
                Child = new TextBlock { Text = "Starten", FontFamily = Ui.Font, FontSize = 14, FontWeight = FontWeight.SemiBold, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center },
                RenderTransform = new ScaleTransform(1, 1), RenderTransformOrigin = RelativePoint.Center,
            };
            Ui.Press(start, () => Host.Timer.Start(TimeSpan.FromMinutes(Host.Settings.TimerMinutes)));
            setup.Children.Add(start);
            right.Children.Add(setup);

            running = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14 };
            pauseIcon = new ContentControl();
            running.Children.Add(Ui.RoundButton(pauseIcon, 54, () => Host.Timer.Toggle(), Ui.Br(Ui.Orange, 60)));
            running.Children.Add(Ui.RoundButton(Ui.Icon(Icons.Stop, 22), 54, () => Host.Timer.Stop(), Ui.Fill));
            right.Children.Add(running);
            g.Children.Add(At(right, 2));
            BuildPresets();
            return g;
        }

        void BuildPresets()
        {
            presets.Children.Clear();
            foreach (int m in new[] { 1, 5, 10, 25 })
                presets.Children.Add(Ui.Chip(m + " min", () => { Host.Settings.TimerMinutes = m; Host.Settings.Save(); BuildPresets(); }, Host.Settings.TimerMinutes == m));
        }

        void Change(int d)
        {
            int m = Host.Settings.TimerMinutes;
            m = d > 0 ? (m < 10 ? m + 1 : m < 60 ? m + 5 : m + 15) : (m > 60 ? m - 15 : m > 10 ? m - 5 : m - 1);
            Host.Settings.TimerMinutes = Math.Clamp(m, 1, 180);
            Host.Settings.Save();
            BuildPresets();
        }

        public override void Update()
        {
            var t = Host.Timer;
            setup.IsVisible = !t.Active;
            running.IsVisible = t.Active;
            if (t.Active)
            {
                big.Text = Ui.Duration(t.Remaining);
                sub.Text = t.Paused ? "pausiert" : "endet " + (DateTime.Now + t.Remaining).ToString("HH:mm");
                ring.Value = t.Total.TotalSeconds > 0 ? t.Remaining.TotalSeconds / t.Total.TotalSeconds : 0;
                string g = t.Paused ? Icons.Play : Icons.Pause;
                if (g != pauseGlyph) { pauseGlyph = g; pauseIcon.Content = Ui.Icon(g, 22, Ui.Br(Ui.Orange)); }
            }
            else
            {
                big.Text = Host.Settings.TimerMinutes + ":00";
                sub.Text = "Minuten";
                ring.Value = 1;
            }
            ring.InvalidateVisual();
        }
    }

    // ================= Kalender =================
    public sealed class CalendarPage : Page
    {
        public CalendarPage(IslandWindow h) : base(h) { }
        public override string Key => "calendar";
        public override string Glyph => Icons.Calendar;
        public override bool GlyphStroke => true;

        StackPanel list;
        TextBlock head, msg;
        string sig;

        protected override Control Build()
        {
            var root = new DockPanel();
            head = Ui.Text("", 13, Ui.Dim, FontWeight.SemiBold);
            head.Margin = new Thickness(0, 0, 0, 8);
            DockPanel.SetDock(head, Dock.Top);
            root.Children.Add(head);
            var p = new Panel();
            msg = Ui.Text("", 13.5, Ui.Dim, FontWeight.Medium);
            msg.TextWrapping = TextWrapping.Wrap;
            msg.VerticalAlignment = VerticalAlignment.Center;
            msg.HorizontalAlignment = HorizontalAlignment.Center;
            msg.TextAlignment = TextAlignment.Center;
            p.Children.Add(msg);
            list = new StackPanel { Spacing = 8 };
            p.Children.Add(list);
            root.Children.Add(p);
            return root;
        }

        public static string When(CalEvent e)
        {
            var now = DateTime.Now;
            string day = e.Start.Date == DateTime.Today ? "Heute" : e.Start.Date == DateTime.Today.AddDays(1) ? "Morgen" : e.Start.ToString("ddd, d. MMM", Ui.De);
            if (e.AllDay) return day + " · ganztägig";
            if (e.Start <= now && e.End > now) return "Jetzt · bis " + e.End.ToString("HH:mm");
            var until = e.Start - now;
            if (until.TotalMinutes < 60) return "in " + Math.Max(1, (int)Math.Ceiling(until.TotalMinutes)) + " min · " + e.Start.ToString("HH:mm");
            return day + " · " + e.Start.ToString("HH:mm") + "–" + e.End.ToString("HH:mm");
        }

        public override void Update()
        {
            var c = Host.Calendar;
            head.Text = DateTime.Now.ToString("dddd, d. MMMM", Ui.De);
            var ev = c.Upcoming(4, 24 * 7);
            string s = string.Join("|", ev.Select(e => e.Key)) + DateTime.Now.ToString("HHmm") + c.Status;
            if (s == sig) return;
            sig = s;
            list.Children.Clear();
            msg.IsVisible = ev.Count == 0;
            if (ev.Count == 0)
            {
                msg.Text = c.HasCalendars ? (c.Events.Count == 0 ? c.Status : "Keine Termine in den nächsten Tagen.") : "Kein Kalender verknüpft.\nTrage in den Einstellungen eine iCal-Adresse ein (Google, Outlook, iCloud, Nextcloud).";
                return;
            }
            var colors = new[] { Ui.Red, Ui.Blue, Ui.Green, Ui.Purple };
            int i = 0;
            foreach (var e in ev)
            {
                var row = Columns("4", "10", "*");
                row.Children.Add(At(new Border { CornerRadius = new CornerRadius(2), Background = Ui.Br(colors[i++ % colors.Length]) }, 0));
                var t = new StackPanel();
                t.Children.Add(Ui.Text(e.Title ?? "Termin", 14));
                t.Children.Add(Ui.Text(When(e) + (string.IsNullOrEmpty(e.Location) ? "" : " · " + e.Location), 11.5, Ui.Dim, FontWeight.Medium));
                row.Children.Add(At(t, 2));
                list.Children.Add(row);
            }
        }
    }
}
