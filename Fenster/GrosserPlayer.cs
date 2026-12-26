using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Großer Player: öffnet sich über den Erweitern-Knopf im Player. Das Cover liegt verschwommen im Hintergrund,
    /// der Songtext läuft groß über die ganze Breite (Sänger links, rechts, gemeinsam in der Mitte), oben Titel und Reiter,
    /// unten Zeit und Steuerung. Schließt bei Klick daneben, Esc oder X – nicht von selbst.
    /// </summary>
    public partial class IslandWindow
    {
        /// <summary>Feste Bühnengröße des großen Players (wird als Ganzes vergrößert).</summary>
        public const double BigW = 720, BigH = 460;
        BigPlayerActivity bigPlayer;
        bool bigWindow, prevEsc;

        /// <summary>Etwa halb so breit wie der Bildschirm und nie höher als ~66 %.</summary>
        double BigK
        {
            get
            {
                var r = MonRect;
                double sc = Math.Max(0.5, Scale);
                double byW = r.Width * 0.5 / BigW;
                double byH = r.Height * 0.66 / (BigH + NotchPagePad);
                return Math.Max(0.8, Math.Min(byW, byH) / sc);
            }
        }

        /// <summary>Bühnen haben eine eigene feste Größe, keine Seitensymbole und werden als Ganzes vergrößert.</summary>
        static bool IsStage(Activity a) => a is IntroActivity || a is BigPlayerActivity;

        /// <summary>Spielt gerade der eingebaute Spotify-Player (sonst der Windows-Player)?</summary>
        public bool BigUsesSpotify => PlayerAct() is SpotifyActivity;

        public void ShowBigPlayer(string tab = null)
        {
            if (IntroRunning) return;
            playerWanted = DateTime.Now;
            if (Spotify.Connected) SyncSpotify();
            SyncMedia();
            if (bigPlayer == null || bigPlayer.Finished || !activities.Contains(bigPlayer))
            {
                bigPlayer = new BigPlayerActivity(this) { Host = this };
                activities.Add(bigPlayer);
            }
            if (tab != null) bigPlayer.SetTab(tab);
            BigWindow(true);
            pinnedId = bigPlayer.Id;
            Expand(bigPlayer);
        }

        public void CloseBigPlayer()
        {
            if (bigPlayer == null) return;
            if (expandedAct == bigPlayer) { Collapse(); lastActive = DateTime.Now; }
            else bigPlayer.Finished = true;
        }

        /// <summary>Fenster für den großen Player auf Bildschirmgröße bringen – und danach wieder zurück.</summary>
        void BigWindow(bool on)
        {
            if (on == bigWindow) return;
            bigWindow = on;
            if (IntroRunning) return;   // die Einführung kümmert sich selbst um die Fenstergröße
            var r = MonRect;
            Width = on ? Math.Max(1600, Math.Ceiling(r.Width)) : WantedW(r.Width);
            Height = on ? Math.Max(580, Math.Ceiling(r.Height)) : 580;
            RePlace();
        }

        /// <summary>Jeder Takt: Esc schließt den großen Player, danach Fenster wieder normal.</summary>
        void BigPlayerTick()
        {
            bool open = bigPlayer != null && !bigPlayer.Finished && expandedAct == bigPlayer;
            short es = GetAsyncKeyState(0x1B);
            bool esc = (es & 0x8000) != 0;
            bool press = (esc && !prevEsc) || (!esc && (es & 1) != 0);
            prevEsc = esc;
            if (open && press && !typing) { CloseBigPlayer(); open = false; }
            if (!open && bigPlayer != null && (bigPlayer.Finished || expandedAct != bigPlayer))
            {
                bigPlayer.Finished = true;
                activities.Remove(bigPlayer);
                if (pinnedId == bigPlayer.Id) pinnedId = null;
                bigPlayer = null;
            }
            if (!open && bigWindow) BigWindow(false);
        }

        /// <summary>Neuester Hinweis, seit der große Player offen ist (für die kleine Pille am oberen Rand).</summary>
        public Activity BigAlert(DateTime since) =>
            activities.Where(a => a.IsAlert && !a.Finished && a.CreatedAt > since && (DateTime.Now - a.CreatedAt).TotalSeconds < 6)
                      .OrderByDescending(a => a.CreatedAt).FirstOrDefault();
    }

    public sealed class BigPlayerActivity : Activity
    {
        readonly IslandWindow host;
        readonly DateTime opened = DateTime.Now;
        string tab = "lyrics";
        /// <summary>Geöffnete Playlist (bleibt beim Neuaufbau der Island erhalten).</summary>
        SpotifyPlaylist openPl;

        Grid root, body, toastHost;
        Image bgArt, smallArt;
        Border bgFallback, smallBox;
        TextBlock title, artist, pos, rest, playG, shuffleG, extraG;
        DragBar seek;
        LyricStage lyrics;
        readonly Dictionary<string, Border> tabButtons = new Dictionary<string, Border>();
        Color accent = Color.FromRgb(0x9B, 0x4D, 0xC0);
        object shownArt;
        string shownSong;
        Activity shownToast;

        public BigPlayerActivity(IslandWindow h)
        {
            host = h;
            Id = "bigplayer";
            Priority = 1;
        }

        public override double CompactWidth => 300;
        public override Size ExpandedSize => new Size(IslandWindow.BigW, IslandWindow.BigH);
        public override FrameworkElement BuildCompact() => Ui.Row3(Ui.Glyph("", 14, Ui.White), Ui.Text("Großer Player", 13, Ui.White), null, new Thickness(13, 0, 15, 0));
        public override bool OnTap() => true;

        // ---------- Quelle: eingebauter Spotify-Player oder Windows-Player ----------
        bool Sp => host.BigUsesSpotify;
        SpotifyService S => host.Spotify;
        MediaService M => host.Media;
        string Title => Sp ? S.Track?.Title : M.Title;
        string Artist => Sp ? S.Track?.Artist : M.Artist;
        TimeSpan Position => Sp ? S.Position : M.Position;
        TimeSpan Duration => Sp ? S.Duration : M.Duration;
        bool Playing => Sp ? S.Playing || (M.AppName == "Spotify" && M.Playing) : M.Playing;
        ImageSource Art => Sp ? WebAvatar.Load(S.Track?.ArtUrl) : M.Art;

        void PlayPause() { if (Sp) S.PlayPause(); else M.PlayPause(); }
        void Next() { if (Sp) S.Next(); else M.Next(); }
        void Prev() { if (Sp) S.Previous(); else M.Previous(); }
        void SeekTo(double f) { if (Sp) S.Seek(f); else M.Seek(f); }
        void Shuffle() { if (Sp) S.ToggleShuffle(); else M.ToggleShuffle(); }
        void Extra() { if (Sp) S.ToggleLike(); else M.CycleRepeat(); }

        public void SetTab(string t)
        {
            if (string.IsNullOrEmpty(t) || t == tab && body?.Children.Count > 0 && openPl == null) return;
            tab = t;
            openPl = null;
            if (body != null) ShowTab(true);
        }

        // ---------- Farben des Layouts ----------
        (Color A, Color B)? ink; GradientStop[] shadeStops; readonly List<(Border Knob, TextBlock Sign)> solid = new List<(Border, TextBlock)>();
        static Color Dim(Color c, double f, byte a = 255) => Color.FromArgb(a, (byte)(c.R * f), (byte)(c.G * f), (byte)(c.B * f));
        static readonly Color InkDark = Color.FromRgb(0x1A, 0x10, 0x20);
        /// <summary>Eingeschaltetes (Reiter, Zufall, Haken): weiß, mit Layout ein heller Ton seiner Farbe.</summary>
        Brush On => ink is { } i ? Ui.Br(Zelda.Farben.Mische(i.A, Colors.White, .45)) : Ui.White;
        /// <summary>Fläche hinter Ausgewähltem.</summary>
        Brush Pick(byte alpha) => ink is { } i ? Ui.Br(i.A, (byte)Math.Min(255, alpha * 1.7)) : Ui.Br(Colors.White, alpha);
        /// <summary>Knöpfe, Balken und Abdunklung in den zwei Farben des Layouts; ohne Layout wie immer.</summary>
        void Tint()
        {
            ink = host.PlayerInk;
            foreach (var (knob, sign) in solid) { knob.Background = ink is { } i ? Ui.Br(i.A) : Ui.White; sign.Foreground = Ui.Br(ink is { } q ? Dim(q.A, .16) : InkDark); }
            seek.Bar.Fill = ink is { } b ? new LinearGradientBrush(b.A, b.B, 0) : Ui.Br(Colors.White, 225);
            var shadow = new byte[] { 150, 70, 70, 170 }; var tinted = new byte[] { 178, 118, 118, 200 };
            for (int n = 0; n < 4; n++) shadeStops[n].Color = ink is { } s ? Dim(s.A, n is 1 or 2 ? .2 : .1, tinted[n]) : Color.FromArgb(shadow[n], 0, 0, 0);
            Base();
        }
        /// <summary>Grund hinter dem Cover: aus dem Cover, ohne Cover aus den Farben des Layouts.</summary>
        void Base()
        {
            var c = ink is { } i && shownArt as ImageSource == null ? i.A : accent;
            bgFallback.Background = FallbackBrush(c); root.Background = new SolidColorBrush(Dim(c, .3));
        }

        public override FrameworkElement BuildExpanded()
        {
            solid.Clear(); ink = host.PlayerInk;
            root = new Grid { Width = IslandWindow.BigW, Height = IslandWindow.BigH, ClipToBounds = true, Background = Brushes.Black };
            root.Children.Add(Backdrop());
            // abdunkeln, oben und unten etwas mehr – damit Schrift und Knöpfe auf jedem Cover lesbar bleiben
            var shade = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            shadeStops = new[] { new GradientStop(Colors.Black, 0), new GradientStop(Colors.Black, 0.3), new GradientStop(Colors.Black, 0.7), new GradientStop(Colors.Black, 1) };
            foreach (var stop in shadeStops) shade.GradientStops.Add(stop);
            root.Children.Add(new Border { Background = shade });

            var g = new Grid { Margin = new Thickness(26, 18, 26, 14) };
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.Children.Add(Header());
            body = new Grid { Margin = new Thickness(0, 12, 0, 8) };
            Grid.SetRow(body, 1);
            g.Children.Add(body);
            var bottom = Bottom();
            Grid.SetRow(bottom, 2);
            g.Children.Add(bottom);
            root.Children.Add(g);

            toastHost = new Grid { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
            root.Children.Add(toastHost);

            shownArt = this; shownSong = null; shownToast = null;   // „this“ = noch nichts gezeigt (auch „kein Cover“ ist ein Zustand)
            lyrics = null;
            Tint();
            ShowTab(false);
            Update();
            return root;
        }

        // ---------- Hintergrund: Cover stark verschwommen, bewegt sich langsam ----------
        FrameworkElement Backdrop()
        {
            // klein rendern und groß skalieren: die Unschärfe kostet so kaum Rechenzeit
            var holder = new Grid { Width = 150, Height = 150, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            bgFallback = new Border();
            bgArt = new Image { Stretch = Stretch.UniformToFill };
            holder.Children.Add(bgFallback);
            holder.Children.Add(bgArt);
            holder.Effect = new BlurEffect { Radius = 22, KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Performance };
            var scale = new ScaleTransform(8, 8);
            var rot = new RotateTransform(0);
            var move = new TranslateTransform();
            var tg = new TransformGroup();
            tg.Children.Add(rot); tg.Children.Add(scale); tg.Children.Add(move);
            holder.RenderTransform = tg;
            holder.RenderTransformOrigin = new Point(0.5, 0.5);
            if (!Ui.ReduceMotion && !Ui.SaveEnergy)   // im Akkubetrieb steht der Hintergrund still
            {
                rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(90)) { RepeatBehavior = RepeatBehavior.Forever }.Ambient());
                var sx = new DoubleAnimation(8, 9.4, TimeSpan.FromSeconds(13)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } }.Ambient();
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, sx);
                move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-60, 60, TimeSpan.FromSeconds(17)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } }.Ambient());
                move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-30, 30, TimeSpan.FromSeconds(11)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } }.Ambient());
            }
            var clip = new Grid { ClipToBounds = true, IsHitTestVisible = false };
            clip.Children.Add(holder);
            return clip;
        }

        /// <summary>Ohne Cover (Beispielsong, manche Browser): weicher Verlauf aus der Akzentfarbe und zwei Nachbarfarben.</summary>
        static Brush FallbackBrush(Color c)
        {
            Color Shift(double k, double h) => Color.FromRgb((byte)Math.Min(255, c.R * k + h * 40), (byte)Math.Min(255, c.G * k), (byte)Math.Min(255, c.B * k + (1 - h) * 50));
            var dg = new DrawingGroup();
            dg.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb((byte)(c.R * 0.25), (byte)(c.G * 0.2), (byte)(c.B * 0.3))), null, new RectangleGeometry(new Rect(0, 0, 100, 100))));
            void Blob(Color col, double x, double y, double r)
            {
                var rb = new RadialGradientBrush(col, Color.FromArgb(0, col.R, col.G, col.B));
                dg.Children.Add(new GeometryDrawing(rb, null, new EllipseGeometry(new Point(x, y), r, r)));
            }
            Blob(Shift(1.1, 1), 28, 32, 42);
            Blob(Shift(0.6, 0), 74, 66, 46);
            Blob(Shift(1.25, 0.6), 62, 20, 30);
            return new DrawingBrush(dg) { Stretch = Stretch.Fill };
        }

        // ---------- Kopf: kleines Cover, Titel, Reiter, X ----------
        FrameworkElement Header()
        {
            smallArt = new Image { Stretch = Stretch.UniformToFill };
            smallBox = new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(9), ClipToBounds = true, Background = Ui.Br(Colors.White, 30), Child = smallArt };
            smallBox.Clip = new RectangleGeometry(new Rect(0, 0, 44, 44), 9, 9);
            title = Ui.Text("", 15.5, Ui.White);
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            artist = Ui.Text("", 12.5, Ui.Br(Colors.White, 175), false);
            artist.TextTrimming = TextTrimming.CharacterEllipsis;
            var texts = Ui.VStack(1, title, artist);
            texts.Margin = new Thickness(11, 0, 12, 0);
            texts.VerticalAlignment = VerticalAlignment.Center;

            var tabs = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            void Tab(string key, string glyph, string tip)
            {
                var b = Ui.RoundButton(glyph, 14, () => SetTab(key), 32, Brushes.Transparent, Ui.Br(Colors.White, 210));
                b.ToolTip = tip;
                b.Margin = new Thickness(3, 0, 0, 0);
                tabButtons[key] = b;
                tabs.Children.Add(b);
            }
            tabButtons.Clear();
            Tab("lyrics", "", "Songtext");
            Tab("queue", "", "Als Nächstes");
            Tab("playlists", "", "Playlists");
            Tab("search", "", "Suche");
            Tab("devices", "", "Geräte");
            var close = Ui.RoundButton("", 12, host.CloseBigPlayer, 32, Ui.Br(Colors.White, 34), Ui.White);
            close.ToolTip = "Schließen (Esc)";
            close.Margin = new Thickness(10, 0, 0, 0);
            tabs.Children.Add(close);

            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(texts, 1); Grid.SetColumn(tabs, 2);
            g.Children.Add(smallBox); g.Children.Add(texts); g.Children.Add(tabs);
            return g;
        }

        // ---------- Unten: Fortschritt, Zeit, Steuerung ----------
        FrameworkElement Bottom()
        {
            seek = PlayerUi.SeekBar();
            seek.Changed = f => { pos.Text = Ui.Fmt(TimeSpan.FromTicks((long)(Duration.Ticks * f))); rest.Text = "-" + Ui.Fmt(TimeSpan.FromTicks((long)(Duration.Ticks * (1 - f)))); };
            seek.Committed = f => SeekTo(f);
            pos = Ui.Text("0:00", 11.5, Ui.Br(Colors.White, 170), false, true);
            rest = Ui.Text("", 11.5, Ui.Br(Colors.White, 170), false, true);
            rest.HorizontalAlignment = HorizontalAlignment.Right;

            var shuffle = Ui.RoundButton("", 15, Shuffle, 36, Brushes.Transparent, Ui.Br(Colors.White, 170));
            shuffle.ToolTip = "Zufallswiedergabe";
            shuffleG = (TextBlock)shuffle.Child;
            Border prev = null, next = null;
            prev = Ui.RoundButton("", 19, () => { PlayerUi.Nudge(prev, -1); Prev(); }, 44, Brushes.Transparent, Ui.White);
            var play = Ui.RoundButton("", 20, PlayPause, 46, Ui.White, Ui.Br(Color.FromRgb(0x1A, 0x10, 0x20)));
            playG = (TextBlock)play.Child;
            solid.Add((play, playG));
            next = Ui.RoundButton("", 19, () => { PlayerUi.Nudge(next, 1); Next(); }, 44, Brushes.Transparent, Ui.White);
            var extra = Ui.RoundButton("", 16, Extra, 36, Brushes.Transparent, Ui.Br(Colors.White, 170));
            extraG = (TextBlock)extra.Child;
            extra.ToolTip = "Gefällt mir / Wiederholen";
            var ctrl = Ui.HStack(18, shuffle, prev, play, next, extra);
            ctrl.HorizontalAlignment = HorizontalAlignment.Center;

            var row = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
            pos.VerticalAlignment = VerticalAlignment.Center; rest.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(ctrl, 1); Grid.SetColumn(rest, 2);
            row.Children.Add(pos); row.Children.Add(ctrl); row.Children.Add(rest);
            return Ui.VStack(0, seek, row);
        }

        // ---------- Reiter ----------
        void ShowTab(bool animate)
        {
            foreach (var kv in tabButtons)
            {
                bool on = kv.Key == tab;
                kv.Value.Background = on ? Pick(46) : Brushes.Transparent;
                ((TextBlock)kv.Value.Child).Foreground = on ? On : Ui.Br(Colors.White, 190);
            }
            FrameworkElement el;
            switch (tab)
            {
                case "queue": el = ListPage(LoadQueue); break;
                case "playlists": el = openPl != null ? PlaylistPage(openPl, BackToPlaylists) : ListPage(LoadPlaylists); break;
                case "search": el = SearchPage(); break;
                case "devices": el = ListPage(LoadDevices); break;
                default:
                    lyrics = new LyricStage(f => SeekTo(f));
                    shownSong = null;
                    el = lyrics;
                    break;
            }
            if (tab != "lyrics") lyrics = null;
            body.Children.Clear();
            body.Children.Add(el);
            if (animate && !Ui.ReduceMotion)
            {
                var tt = new TranslateTransform(0, 14);
                el.RenderTransform = tt;
                el.Opacity = 0;
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                el.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)));
                tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(380)) { EasingFunction = ease });
            }
        }

        /// <summary>Hinweis für Reiter, die das Spotify-Konto brauchen.</summary>
        FrameworkElement NeedSpotify() => Center(Ui.EmptyState("", "Playlists, Suche und Geräte gibt es mit deinem Spotify-Konto.", "Mit Spotify verbinden", () => { host.CloseBigPlayer(); host.OpenSetup("spotify"); }));

        static FrameworkElement Center(FrameworkElement e) { e.VerticalAlignment = VerticalAlignment.Center; e.HorizontalAlignment = HorizontalAlignment.Center; return e; }

        /// <summary>Liste mit „Wird geladen …“, gefüllt von einer Ladefunktion.</summary>
        FrameworkElement ListPage(Action<StackPanel, Action<FrameworkElement>> load)
        {
            if (!Sp && !S.Connected) return NeedSpotify();
            var list = new StackPanel();
            var holder = new Grid();
            var scroll = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
            holder.Children.Add(scroll);
            list.Children.Add(Note("Wird geladen …"));
            load(list, page => { holder.Children.Clear(); holder.Children.Add(page); });
            return holder;
        }

        static TextBlock Note(string s)
        {
            var t = Ui.Text(s, 13, Ui.Br(Colors.White, 170), false);
            t.Margin = new Thickness(6, 14, 0, 0);
            return t;
        }

        static FrameworkElement Cover(string url, string glyph, double size = 40, bool round = false)
        {
            var img = WebAvatar.Load(url);
            double r = round ? size / 2 : 7;
            if (img != null)
            {
                var im = new Image { Source = img, Width = size, Height = size, Stretch = Stretch.UniformToFill };
                im.Clip = new RectangleGeometry(new Rect(0, 0, size, size), r, r);
                return im;
            }
            return new Border { Width = size, Height = size, CornerRadius = new CornerRadius(r), Background = Ui.Br(Colors.White, 34), Child = Ui.Glyph(glyph, size * 0.38, Ui.Br(Colors.White, 200)) };
        }

        Border Row(FrameworkElement icon, string main, string sub, string right, bool selected, Action click)
        {
            var t1 = Ui.Text(main, 14, Ui.White, selected);
            t1.TextTrimming = TextTrimming.CharacterEllipsis;
            var t2 = Ui.Text(sub ?? "", 11.5, Ui.Br(Colors.White, 165), false);
            t2.TextTrimming = TextTrimming.CharacterEllipsis;
            var texts = Ui.VStack(1, t1, t2);
            texts.Margin = new Thickness(12, 0, 10, 0);
            texts.VerticalAlignment = VerticalAlignment.Center;
            // Symbol (Pfeil, Haken) aus der Symbolschrift, sonst Text (Dauer)
            FrameworkElement r = right != null && right.Length == 1 && right[0] >= '\uE000'
                ? Ui.Glyph(right, 12, Ui.Br(Colors.White, selected ? (byte)235 : (byte)150))
                : Ui.Text(right ?? "", 12, Ui.Br(Colors.White, 165), false, true);
            r.VerticalAlignment = VerticalAlignment.Center;
            var row = new Border
            {
                Height = 54,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(8, 0, 12, 0),
                Cursor = Cursors.Hand,
                Background = selected ? Pick(38) : Brushes.Transparent,
                Child = Ui.Row3(icon, texts, r, new Thickness(0))
            };
            row.MouseEnter += (o, e) => { if (!selected) row.Background = Ui.Br(Colors.White, 22); };
            row.MouseLeave += (o, e) => { if (!selected) row.Background = Brushes.Transparent; };
            row.MouseLeftButtonDown += (o, e) => e.Handled = true;
            row.MouseLeftButtonUp += (o, e) =>
            {
                e.Handled = true;
                try { click(); } catch (Exception ex) { Program.Log(ex); }
            };
            return row;
        }

        static string Dur(int ms) => ms > 0 ? Ui.Fmt(TimeSpan.FromMilliseconds(ms)) : "";

        async void LoadQueue(StackPanel list, Action<FrameworkElement> swap)
        {
            List<SpotifyTrack> q = null;
            try { q = await S.QueueAsync(12); } catch (Exception ex) { Program.Log(ex); }
            list.Children.Clear();
            list.Children.Add(Section("Als Nächstes"));
            if (q == null || q.Count == 0) { list.Children.Add(Note("Danach kommt nichts mehr.")); return; }
            for (int i = 0; i < q.Count; i++)
            {
                int idx = i;
                var t = q[i];
                list.Children.Add(Row(Cover(t.ArtUrl, ""), t.Title, t.Artist, Dur(t.DurationMs), false, async () => { await S.SkipToAsync(idx); SetTab("lyrics"); }));
            }
        }

        async void LoadPlaylists(StackPanel list, Action<FrameworkElement> swap)
        {
            List<SpotifyPlaylist> pls = null;
            try { pls = await S.PlaylistsAsync(); } catch (Exception ex) { Program.Log(ex); }
            list.Children.Clear();
            list.Children.Add(Section("Deine Playlists"));
            if (pls == null || pls.Count == 0) { list.Children.Add(Note("Keine Playlists gefunden.")); return; }
            foreach (var p in pls)
            {
                var pl = p;
                list.Children.Add(Row(Cover(pl.ImageUrl, ""), pl.Name, pl.Tracks + " Titel", "", false, () => { openPl = pl; swap(PlaylistPage(pl, BackToPlaylists)); }));
            }
        }

        void SetTabForce(string t) { tab = t; ShowTab(true); }
        void BackToPlaylists() { openPl = null; SetTabForce("playlists"); }

        /// <summary>Songs einer Playlist; ein Song startet die Playlist ab dieser Stelle.</summary>
        FrameworkElement PlaylistPage(SpotifyPlaylist pl, Action back)
        {
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var backLink = Ui.Link("‹ Playlists", back, 12.5);
            backLink.Foreground = Ui.Br(Colors.White, 190);
            var name = Ui.Text(pl.Name, 20, Ui.White);
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            var playAll = Ui.RoundButton("", 15, async () => { if (pl.Uri != null) await S.PlayContextAsync(pl.Uri); SetTab("lyrics"); }, 40, Ui.White, Ui.Br(Color.FromRgb(0x1A, 0x10, 0x20)));
            playAll.ToolTip = "Playlist abspielen";
            if (ink is { } own) { playAll.Background = Ui.Br(own.A); ((TextBlock)playAll.Child).Foreground = Ui.Br(Dim(own.A, .16)); }
            var mid = Ui.VStack(2, backLink, name);
            mid.Margin = new Thickness(14, 0, 10, 0);
            mid.VerticalAlignment = VerticalAlignment.Center;
            var head = Ui.Row3(Cover(pl.ImageUrl, "", 56), mid, playAll, new Thickness(4, 0, 4, 8));
            g.Children.Add(head);
            var list = new StackPanel();
            list.Children.Add(Note("Wird geladen …"));
            var scroll = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
            Grid.SetRow(scroll, 1);
            g.Children.Add(scroll);
            Load();
            return g;

            async void Load()
            {
                List<SpotifyTrack> tracks = null;
                try { tracks = await S.PlaylistTracksAsync(pl.Uri); } catch (Exception ex) { Program.Log(ex); }
                list.Children.Clear();
                if (tracks == null || tracks.Count == 0) { list.Children.Add(Note("Diese Playlist ist leer oder lässt sich nicht lesen.")); return; }
                foreach (var t in tracks)
                {
                    var tr = t;
                    bool now = tr.Id != null && tr.Id == S.Track?.Id;
                    list.Children.Add(Row(Cover(tr.ArtUrl, ""), tr.Title, tr.Artist, Dur(tr.DurationMs), now, async () => { await S.PlayTrackAsync(tr.Uri, pl.Uri); SetTab("lyrics"); }));
                }
            }
        }

        async void LoadDevices(StackPanel list, Action<FrameworkElement> swap)
        {
            List<SpotifyDevice> devs = null;
            try { devs = await S.DevicesAsync(); } catch (Exception ex) { Program.Log(ex); }
            list.Children.Clear();
            list.Children.Add(Section("Abspielen auf"));
            if (devs == null || devs.Count == 0) { list.Children.Add(Note("Kein Gerät gefunden – öffne Spotify auf einem Gerät.")); return; }
            foreach (var d in devs)
            {
                var dev = d;
                string glyph = (dev.Type ?? "").ToLowerInvariant() switch { "smartphone" => "", "speaker" => "", "tv" => "", "tablet" => "", _ => "" };
                var icon = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), Background = Ui.Br(Colors.White, dev.Active ? (byte)60 : (byte)26), Child = Ui.Glyph(glyph, 16, Ui.White) };
                list.Children.Add(Row(icon, dev.Name, dev.Active ? "Spielt hier" : DeviceKind(dev.Type), dev.Active ? "" : "", dev.Active, async () =>
                {
                    if (!dev.Active && dev.Id != null) await S.TransferAsync(dev.Id);
                    SetTabForce("devices");
                }));
            }
        }

        static string DeviceKind(string type) => (type ?? "").ToLowerInvariant() switch
        {
            "smartphone" => "Handy", "speaker" => "Lautsprecher", "tv" => "Fernseher", "tablet" => "Tablet",
            "computer" => "Computer", "castvideo" or "castaudio" => "Cast-Gerät", "automobile" => "Auto", _ => type ?? ""
        };

        static TextBlock Section(string s)
        {
            var t = Ui.Text(s, 13, Ui.Br(Colors.White, 200));
            t.Margin = new Thickness(8, 0, 0, 6);
            return t;
        }

        // ---------- Suche ----------
        string query = "";
        TextBox input;
        DispatcherTimer debounce;
        StackPanel results;
        int searchRun;

        FrameworkElement SearchPage()
        {
            if (!Sp && !S.Connected) return NeedSpotify();
            input = new TextBox
            {
                Text = query,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Ui.White,
                CaretBrush = Ui.White,
                SelectionBrush = Ui.AccentBrush,
                FontFamily = Ui.FontFor(15),
                FontSize = 15,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(0),
                FocusVisualStyle = null
            };
            var ph = Ui.Text("Songs, Alben, Künstler, Playlists", 15, Ui.Br(Colors.White, 140), false);
            ph.IsHitTestVisible = false;
            ph.VerticalAlignment = VerticalAlignment.Center;
            ph.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            debounce?.Stop();
            debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
            debounce.Tick += (s, e) => { debounce.Stop(); RunSearch(); };
            input.TextChanged += (s, e) =>
            {
                query = input.Text;
                ph.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                debounce.Stop(); debounce.Start();
            };
            input.PreviewMouseLeftButtonDown += (s, e) => host.BeginTyping(input);
            input.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { e.Handled = true; debounce.Stop(); RunSearch(); }
                else if (e.Key == Key.Escape) { e.Handled = true; host.EndTyping(true); host.CloseBigPlayer(); }
            };
            var field = new Grid();
            field.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            field.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var icon = Ui.Glyph("", 15, Ui.Br(Colors.White, 190));
            icon.Margin = new Thickness(0, 0, 10, 0);
            icon.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(ph, 1); Grid.SetColumn(input, 1);
            field.Children.Add(icon); field.Children.Add(ph); field.Children.Add(input);
            var box = new Border { Height = 44, CornerRadius = new CornerRadius(22), Background = Ui.Br(Colors.White, 34), Padding = new Thickness(16, 0, 16, 0), Child = field, Cursor = Cursors.IBeam };
            box.MouseLeftButtonDown += (s, e) => { e.Handled = true; host.BeginTyping(input); };

            results = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.Children.Add(box);
            var scroll = new ScrollViewer { Content = results, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
            Grid.SetRow(scroll, 1);
            g.Children.Add(scroll);
            if (query.Length > 0) RunSearch();
            else results.Children.Add(Note("Tippe, wonach du suchst – Enter sucht sofort."));
            return g;
        }

        /// <summary>Für die Test-Route: Suchbegriff setzen und suchen, ohne zu tippen.</summary>
        public void TestSearch(string q)
        {
            query = q ?? "";
            SetTabForce("search");
        }

        /// <summary>Für die Test-Route: erste Playlist öffnen.</summary>
        public async void TestPlaylist()
        {
            List<SpotifyPlaylist> pls = null;
            try { pls = await S.PlaylistsAsync(); } catch (Exception ex) { Program.Log(ex); }
            if (pls == null || pls.Count == 0) return;
            tab = "playlists";
            openPl = pls[0];
            if (body != null) ShowTab(false);
        }

        async void RunSearch()
        {
            if (results == null) return;
            int run = ++searchRun;
            var q = query.Trim();
            results.Children.Clear();
            if (q.Length == 0) { results.Children.Add(Note("Tippe, wonach du suchst – Enter sucht sofort.")); return; }
            results.Children.Add(Note("Suche …"));
            List<SpotifyHit> hits = null;
            try { hits = await S.SearchAsync(q); } catch (Exception ex) { Program.Log(ex); }
            if (run != searchRun) return;   // inzwischen weitergetippt
            results.Children.Clear();
            if (hits == null || hits.Count == 0) { results.Children.Add(Note("Nichts gefunden.")); return; }
            foreach (var h in hits)
            {
                var hit = h;
                string glyph = hit.Kind == "artist" ? "" : hit.Kind == "album" ? "" : hit.Kind == "playlist" ? "" : "";
                results.Children.Add(Row(Cover(hit.ImageUrl, glyph, 40, hit.Kind == "artist"), hit.Title, hit.Sub, "", false, async () =>
                {
                    if (hit.Kind == "track") await S.PlayTrackAsync(hit.Uri);
                    else await S.PlayContextAsync(hit.Uri);
                    host.EndTyping(false);
                    SetTab("lyrics");
                }));
            }
        }

        // ---------- Takt ----------
        public override void Update()
        {
            if (root == null) return;
            if (ink != host.PlayerInk) { Tint(); ShowTab(false); }   // Welt gewechselt oder in den Einstellungen umgestellt
            var t = Title ?? "";
            var a = Artist ?? "";
            title.Text = t.Length > 0 ? t : "Nichts läuft";
            artist.Text = a;

            var art = Art;
            if (!ReferenceEquals(art, shownArt))
            {
                shownArt = art;
                bgArt.Source = art; smallArt.Source = art;
                accent = Color.FromRgb(0x9B, 0x4D, 0xC0);
                if (art is BitmapSource bs)
                {
                    void Apply()
                    {
                        try { var c = MediaService.AccentOf(bs); if (c != Colors.White) accent = c; } catch { }
                        Base();
                    }
                    if (bs is BitmapImage bi && bi.IsDownloading) bi.DownloadCompleted += (s, e) => Apply();
                    else Apply();
                }
                Base();
                smallBox.Child = art != null ? smallArt : (UIElement)Ui.Glyph("", 17, Ui.Br(Colors.White, 200));
            }

            bool playing = Playing;
            playG.Text = playing ? "" : "";
            var dur = Duration; var p = Position;
            if (!seek.Dragging)
            {
                pos.Text = dur > TimeSpan.Zero ? Ui.Fmt(p) : "";
                rest.Text = dur > TimeSpan.Zero ? "-" + Ui.Fmt(dur - p) : "";
                seek.Bar.Value = dur.TotalSeconds > 0 ? Math.Min(1, p.TotalSeconds / dur.TotalSeconds) : 0;
            }
            bool shuf = Sp ? S.Shuffle : M.Shuffle;
            shuffleG.Foreground = shuf ? On : Ui.Br(Colors.White, 130);
            if (Sp) { extraG.Text = S.Liked ? "" : ""; extraG.Foreground = S.Liked ? Ui.SpotifyBrush : Ui.Br(Colors.White, 190); }
            else { extraG.Text = M.Repeat == 1 ? "" : ""; extraG.Foreground = M.Repeat != 0 ? On : Ui.Br(Colors.White, 130); }

            if (lyrics != null)
            {
                string song = t + "|" + a;
                LyricsResult r = null;
                string state;
                if (t.Length == 0) state = "Gerade läuft nichts.";
                else if (!host.Settings.Lyrics) state = "Songtexte sind aus – einschalten unter Einstellungen › Player.";
                else if (IslandWindow.Demo && !M.Fake) state = "Im Demo-Modus gibt es keine Songtexte.";
                else
                {
                    r = host.Lyrics.For(t, a, dur);
                    state = r == null ? "Kein Songtext gefunden." : r.State switch
                    {
                        LyricsResult.Kind.Loading => "Songtext wird geladen …",
                        LyricsResult.Kind.Instrumental => "Instrumental – hier wird nicht gesungen.",
                        LyricsResult.Kind.None => "Zu diesem Song gibt es keinen Songtext.",
                        _ => null
                    };
                }
                lyrics.Show(song, r, state, dur);
                lyrics.Tick(p, playing);
            }

            UpdateToast();
        }

        /// <summary>Neuer Hinweis, während der große Player offen ist: als kleine Pille oben, Antippen schließt den Player.</summary>
        void UpdateToast()
        {
            var a = host.BigAlert(opened);
            if (a == shownToast) { if (a != null) try { a.Update(); } catch { } return; }
            shownToast = a;
            toastHost.Children.Clear();
            if (a == null) return;
            FrameworkElement inner;
            try { inner = a.BuildCompact(); } catch (Exception ex) { Program.Log(ex); return; }
            var pill = new Border
            {
                Width = Math.Min(a.CompactWidth, 380),
                Height = a.CompactHeight,
                CornerRadius = new CornerRadius(a.CompactHeight / 2),
                Background = Brushes.Black,
                Child = inner,
                Cursor = Cursors.Hand,
                Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 0, Opacity = 0.5 }
            };
            pill.MouseLeftButtonDown += (s, e) => e.Handled = true;
            pill.MouseLeftButtonUp += (s, e) => { e.Handled = true; host.CloseBigPlayer(); };
            toastHost.Children.Add(pill);
            if (!Ui.ReduceMotion)
            {
                var st = new ScaleTransform(0.6, 0.6);
                pill.RenderTransform = st;
                pill.RenderTransformOrigin = new Point(0.5, 0.5);
                var ease = new ElasticEase { Oscillations = 1, Springiness = 6, EasingMode = EasingMode.EaseOut };
                st.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.6, 1, TimeSpan.FromMilliseconds(600)) { EasingFunction = ease });
                st.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.6, 1, TimeSpan.FromMilliseconds(600)) { EasingFunction = ease });
            }
        }
    }

    /// <summary>
    /// Songtext über die volle Breite: aktuelle Zeile hell, kommende halb durchsichtig, vergangene noch blasser;
    /// oben und unten blendet der Text weich aus. Beim Zeilenwechsel rollt alles federnd weiter.
    /// Mausrad blättert (nach 4 s geht es von selbst zurück), Klick auf eine Zeile springt dorthin.
    /// </summary>
    public sealed class LyricStage : Grid
    {
        const double Width0 = IslandWindow.BigW - 52;
        readonly Action<double> seek;
        readonly StackPanel list = new StackPanel { Width = Width0 };
        readonly TranslateTransform slide = new TranslateTransform();
        readonly Grid message = new Grid();
        readonly List<TextBlock> rows = new List<TextBlock>();
        readonly List<(double Op, double Sc)> shown = new List<(double, double)>();
        LyricsResult res;
        string song, stateText;
        int cur = -2;
        TimeSpan duration;
        double manual;
        DateTime manualUntil;
        static readonly IEasingFunction Ease = new QuinticEase { EasingMode = EasingMode.EaseOut };

        public LyricStage(Action<double> seekTo)
        {
            seek = seekTo;
            // Außen die Hülle mit dem Ausblend-Verlauf, innen der beschnittene Bereich. Läge der Verlauf direkt auf dem
            // beschnittenen Bereich, bezöge WPF ihn auf die ganze (lange, verschobene) Textliste.
            Background = Brushes.Transparent;   // Mausrad überall
            var mask = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            mask.GradientStops.Add(new GradientStop(Colors.Transparent, 0));
            mask.GradientStops.Add(new GradientStop(Colors.Black, 0.16));
            mask.GradientStops.Add(new GradientStop(Colors.Black, 0.74));
            mask.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
            OpacityMask = mask;
            // Canvas: die Liste bekommt ihre volle Höhe (ein Grid schnitte sie auf die sichtbare Höhe zu)
            var view = new Canvas { ClipToBounds = true, Background = Brushes.Transparent };
            list.RenderTransform = slide;
            view.Children.Add(list);
            Children.Add(view);
            Children.Add(message);
            PreviewMouseWheel += (s, e) =>
            {
                e.Handled = true;
                if (rows.Count == 0) return;
                manual += e.Delta * 0.45;
                manualUntil = DateTime.Now.AddSeconds(4);
                slide.BeginAnimation(TranslateTransform.YProperty, null);
                slide.Y = Target() + manual;
            };
            SizeChanged += (s, e) => { if (cur != -2) Roll(true); };
        }

        /// <summary>Neuer Song oder neuer Zustand (lädt, kein Text …).</summary>
        public void Show(string songKey, LyricsResult r, string state, TimeSpan dur)
        {
            duration = dur;
            bool same = songKey == song && ReferenceEquals(r, res) && state == stateText;
            if (same) return;
            bool newSong = songKey != song;
            song = songKey; res = r; stateText = state;
            message.Children.Clear();
            rows.Clear(); shown.Clear();
            list.Children.Clear();
            cur = -2; manual = 0;
            if (state != null || r == null)
            {
                var e = Ui.EmptyState("", state ?? "Kein Songtext gefunden.");
                e.VerticalAlignment = VerticalAlignment.Center;
                message.Children.Add(e);
                return;
            }
            if (r.State == LyricsResult.Kind.Plain)
            {
                // nur Text ohne Zeiten: zum Mitlesen, Mausrad blättert
                var tb = Ui.Text(r.Plain, 20, Ui.Br(Colors.White, 225));
                tb.TextWrapping = TextWrapping.Wrap;
                tb.LineHeight = 30;
                tb.Margin = new Thickness(0, 30, 0, 60);
                list.Children.Add(tb);
                slide.BeginAnimation(TranslateTransform.YProperty, null);
                slide.Y = 0;
                return;
            }
            bool duet = r.Voices != null;
            for (int i = 0; i < r.Lines.Count; i++)
            {
                var text = r.Lines[i].Text;
                byte voice = duet && i < r.Voices.Count ? r.Voices[i] : (byte)0;
                bool bg = text.Length > 2 && text.StartsWith("(") && text.EndsWith(")");
                bool gap = text.Length == 0;
                var tb = Ui.Text(gap ? "• • •" : text, gap ? 17 : bg ? 18 : 25, Ui.White);
                tb.TextWrapping = TextWrapping.Wrap;
                tb.Margin = new Thickness(0, 0, 0, gap ? 10 : bg ? 8 : 14);
                tb.MaxWidth = duet && voice != 2 ? Width0 * 0.78 : Width0;
                var al = voice == 1 ? HorizontalAlignment.Right : voice == 2 && duet ? HorizontalAlignment.Center : HorizontalAlignment.Left;
                tb.HorizontalAlignment = al;
                tb.TextAlignment = al == HorizontalAlignment.Right ? TextAlignment.Right : al == HorizontalAlignment.Center ? TextAlignment.Center : TextAlignment.Left;
                tb.RenderTransformOrigin = new Point(al == HorizontalAlignment.Right ? 1 : al == HorizontalAlignment.Center ? 0.5 : 0, 0.5);
                tb.RenderTransform = new ScaleTransform(0.94, 0.94);
                tb.Opacity = 0.5;
                tb.Cursor = Cursors.Hand;
                tb.Tag = i;
                tb.MouseLeftButtonDown += (s, e) => e.Handled = true;
                tb.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    int k = (int)((TextBlock)s).Tag;
                    if (res != null && k < res.Lines.Count && duration.TotalSeconds > 0)
                    {
                        manual = 0; manualUntil = DateTime.MinValue;
                        seek(Math.Min(0.999, res.Lines[k].At.TotalSeconds / duration.TotalSeconds));
                    }
                };
                list.Children.Add(tb);
                rows.Add(tb);
                shown.Add((0.5, 0.94));
            }
            if (newSong && !Ui.ReduceMotion)
            {
                list.Opacity = 0;
                list.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(450)));
            }
        }

        /// <summary>Abspielzeit → aktuelle Zeile hervorheben und hinrollen.</summary>
        public void Tick(TimeSpan pos, bool playing)
        {
            if (res == null || !res.HasSynced || rows.Count == 0) return;
            res.LineAt(pos, out _, out int idx);
            bool back = manual != 0 && DateTime.Now > manualUntil;
            if (idx == cur && !back) return;
            bool first = cur == -2;
            cur = idx;
            if (back) manual = 0;
            if (DateTime.Now < manualUntil) { Restyle(first); return; }
            Restyle(first);
            // erst nach dem Messen rollen (beim ersten Mal stehen die Zeilen noch nicht)
            if (first) Dispatcher.BeginInvoke(new Action(() => Roll(true)), DispatcherPriority.Loaded);
            else Roll(false);
        }

        double Target()
        {
            if (rows.Count == 0) return 0;
            int i = Math.Max(0, cur);
            var el = rows[i];
            double y = 0;
            try { y = el.TranslatePoint(new Point(0, 0), list).Y; } catch { }
            return -(y - ActualHeight * 0.34);
        }

        void Roll(bool instant)
        {
            double to = Target();
            if (instant || Ui.ReduceMotion) { slide.BeginAnimation(TranslateTransform.YProperty, null); slide.Y = to; return; }
            slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(700)) { EasingFunction = Ease });
        }

        void Restyle(bool instant)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                bool bg = rows[i].FontSize < 21;
                double op = i == cur ? 1 : i < cur ? 0.28 : Math.Max(0.32, 0.6 - (i - cur - 1) * 0.07);
                if (bg && i != cur) op *= 0.8;
                double sc = i == cur ? 1 : 0.94;
                if (Math.Abs(shown[i].Op - op) < 0.01 && Math.Abs(shown[i].Sc - sc) < 0.001) continue;
                shown[i] = (op, sc);
                var st = (ScaleTransform)rows[i].RenderTransform;
                if (instant || Ui.ReduceMotion)
                {
                    rows[i].BeginAnimation(OpacityProperty, null); rows[i].Opacity = op;
                    st.BeginAnimation(ScaleTransform.ScaleXProperty, null); st.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    st.ScaleX = st.ScaleY = sc;
                    continue;
                }
                var d = TimeSpan.FromMilliseconds(i == cur ? 420 : 520);
                rows[i].BeginAnimation(OpacityProperty, new DoubleAnimation(op, d));
                var sa = new DoubleAnimation(sc, d) { EasingFunction = new BackEase { Amplitude = i == cur ? 0.35 : 0, EasingMode = EasingMode.EaseOut } };
                st.BeginAnimation(ScaleTransform.ScaleXProperty, sa);
                st.BeginAnimation(ScaleTransform.ScaleYProperty, sa);
            }
        }
    }
}
