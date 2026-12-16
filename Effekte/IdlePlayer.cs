using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Ruhe-Player: Läuft Musik und ist eine Weile niemand am PC (1/3/5/10 min), füllt ein ruhiger Bildschirm
    /// mit großem Cover und großer Uhr den Monitor – Hintergrund in der Farbe des Covers. Nie über einem
    /// Vollbild-Programm. Jede Maus- oder Tastatureingabe blendet ihn wieder aus.
    /// </summary>
    public sealed class IdlePlayerWindow : Window
    {
        [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize, dwTime; }
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO li);

        /// <summary>Sekunden seit der letzten Maus- oder Tastatureingabe (systemweit).</summary>
        public static double IdleSeconds
        {
            get
            {
                var li = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
                if (!GetLastInputInfo(ref li)) return 0;
                return unchecked((uint)Environment.TickCount - li.dwTime) / 1000.0;
            }
        }

        static uint LastInput()
        {
            var li = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
            return GetLastInputInfo(ref li) ? li.dwTime : 0;
        }

        readonly MediaService media;
        readonly bool demo;
        readonly TextBlock clock, clockShade, date, title, artist;
        readonly Border cover;
        readonly Grid root;
        readonly DispatcherTimer timer;
        readonly uint inputAtStart;
        string artKey;

        public IdlePlayerWindow(MediaService media, Rect screen, bool demo = false)
        {
            this.media = media;
            this.demo = demo;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            ShowActivated = false;
            Left = screen.Left; Top = screen.Top; Width = screen.Width; Height = screen.Height;
            Background = Brushes.Black;
            Cursor = System.Windows.Input.Cursors.None;

            root = new Grid { ClipToBounds = true };
            Content = root;

            // links: Uhr mit Tiefe (zwei versetzte Schatten-Ebenen hinter der Zahl), Datum darunter
            double big = Math.Min(screen.Height * 0.26, screen.Width * 0.14);
            clockShade = new TextBlock { FontSize = big, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromArgb(70, 0, 0, 0)), RenderTransform = new TranslateTransform(big * 0.035, big * 0.05) };
            clock = new TextBlock
            {
                FontSize = big, FontWeight = FontWeights.Bold, Foreground = Brushes.White,
                Effect = new DropShadowEffect { BlurRadius = big * 0.35, ShadowDepth = big * 0.06, Direction = 290, Opacity = 0.45 }
            };
            date = new TextBlock { FontSize = big * 0.17, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromArgb(210, 255, 255, 255)), Margin = new Thickness(big * 0.04, 0, 0, 0) };
            var clockGrid = new Grid();
            clockGrid.Children.Add(clockShade);
            clockGrid.Children.Add(clock);
            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(clockGrid);
            left.Children.Add(date);

            // rechts: Cover groß, Titel und Interpret
            double cs = Math.Min(screen.Height * 0.42, screen.Width * 0.26);
            cover = new Border
            {
                Width = cs, Height = cs,
                CornerRadius = new CornerRadius(cs * 0.06),
                Background = new SolidColorBrush(Color.FromRgb(40, 40, 46)),
                Effect = new DropShadowEffect { BlurRadius = cs * 0.18, ShadowDepth = cs * 0.04, Direction = 270, Opacity = 0.5 }
            };
            title = new TextBlock { FontSize = cs * 0.085, FontWeight = FontWeights.Bold, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = cs * 1.4, Margin = new Thickness(0, cs * 0.08, 0, 0) };
            artist = new TextBlock { FontSize = cs * 0.065, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255)), TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = cs * 1.4 };
            var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            right.Children.Add(cover);
            right.Children.Add(title);
            right.Children.Add(artist);

            var row = new Grid { Margin = new Thickness(screen.Width * 0.08, 0, screen.Width * 0.08, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(right, 1);
            row.Children.Add(left);
            row.Children.Add(right);
            root.Children.Add(row);

            Opacity = 0;
            inputAtStart = LastInput();
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            timer.Tick += (s, e) => Tick();
            SourceInitialized += (s, e) => Native.MakeToolWindow(new WindowInteropHelper(this).Handle);
            Loaded += (s, e) =>
            {
                Tick();
                BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(1, TimeSpan.FromMilliseconds(900)));
                timer.Start();
            };
            Closed += (s, e) => timer.Stop();
        }

        /// <summary>Für die Test-Route: erfundener Song mit erzeugtem Cover.</summary>
        public void SetDemo(string t, string a, BitmapSource art, Color accent)
        {
            title.Text = t; artist.Text = a;
            ApplyArt(art, accent);
        }

        /// <summary>Test-Route: nur dieses Fenster als Bild speichern (halbe Größe).</summary>
        public void SaveSnapshot(string path)
        {
            int w = (int)Math.Max(1, ActualWidth), h = (int)Math.Max(1, ActualHeight);
            var rt = new RenderTargetBitmap(w / 2, h / 2, 48, 48, PixelFormats.Pbgra32);
            rt.Render(root);
            Shelf.SavePng(rt, path);
        }

        void ApplyArt(BitmapSource art, Color accent)
        {
            cover.Background = art != null ? new ImageBrush(art) { Stretch = Stretch.UniformToFill } : (Brush)new SolidColorBrush(Color.FromRgb(40, 40, 46));
            // Hintergrund: Cover-Farbe, nach unten dunkler, dazu ein weicher heller Schein
            Color dark = Color.FromRgb((byte)(accent.R * 0.35), (byte)(accent.G * 0.35), (byte)(accent.B * 0.35));
            Color mid = Color.FromRgb((byte)(accent.R * 0.7), (byte)(accent.G * 0.7), (byte)(accent.B * 0.7));
            root.Background = new LinearGradientBrush(new GradientStopCollection { new GradientStop(mid, 0), new GradientStop(dark, 0.75), new GradientStop(Color.FromRgb(8, 8, 10), 1) }, 75);
        }

        void Tick()
        {
            var now = DateTime.Now;
            clock.Text = clockShade.Text = now.ToString("HH:mm");
            date.Text = now.ToString("dddd, d. MMMM", Ui.De);
            if (!demo)
            {
                title.Text = media.Title;
                artist.Text = media.Artist;
                var key = media.Title + "|" + media.Artist + "|" + (media.Art?.GetHashCode() ?? 0);
                if (key != artKey) { artKey = key; ApplyArt(media.Art, media.Accent); }
            }
            // jede Eingabe beendet den Ruhe-Player
            if (LastInput() != inputAtStart) Close();
        }
    }

    public partial class IslandWindow
    {
        IdlePlayerWindow idlePlayer;
        DateTime idleNotPlayingSince = DateTime.MinValue;

        /// <summary>Jede Sekunde (aus InitTools): Ruhe-Player zeigen oder schließen.</summary>
        void IdlePlayerTick()
        {
            if (idlePlayer != null)
            {
                // Musik aus (länger als 10 s) oder Vollbild → weg
                if (!Media.Playing) { if (idleNotPlayingSince == DateTime.MinValue) idleNotPlayingSince = DateTime.Now; }
                else idleNotPlayingSince = DateTime.MinValue;
                if ((idleNotPlayingSince != DateTime.MinValue && (DateTime.Now - idleNotPlayingSince).TotalSeconds > 10) || !Settings.IdlePlayer)
                    idlePlayer.Close();
                return;
            }
            if (!Settings.IdlePlayer || !Media.Playing || Media.Fake || string.IsNullOrWhiteSpace(Media.Title)) return;
            int min = Settings.IdlePlayerMinutes is 1 or 3 or 5 or 10 ? Settings.IdlePlayerMinutes : 3;
            if (IdlePlayerWindow.IdleSeconds < min * 60 || FullscreenNow) return;
            ShowIdlePlayer(false);
        }

        void ShowIdlePlayer(bool demo)
        {
            try { idlePlayer?.Close(); } catch { }
            // Bildschirm der Island
            Native.Monitor mon = null;
            try { if (pill != null && pill.IsVisible) { var c = pill.PointToScreen(new Point(pill.ActualWidth / 2, 2)); mon = Native.MonitorAt((int)c.X, (int)c.Y); } } catch { }
            var b = (mon ?? Native.PrimaryMonitor()).Bounds;
            var tl = ScreenToDip(b.Left, b.Top);
            var br = ScreenToDip(b.Right, b.Bottom);
            idlePlayer = new IdlePlayerWindow(Media, new Rect(tl, br), demo);
            idlePlayer.Closed += (s, e) => { idlePlayer = null; idleNotPlayingSince = DateTime.MinValue; };
            idlePlayer.Show();
        }
    }
}
