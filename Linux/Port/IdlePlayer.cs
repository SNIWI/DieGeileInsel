using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Ruhe-Player (Port): Läuft Musik und ist eine Weile niemand am Rechner (1/3/5/10 min), füllt ein ruhiger Bildschirm
    /// mit großem Cover und großer Uhr den Monitor – Hintergrund in der Farbe des Covers. Nie über einem Vollbild-Programm.
    /// Jede Maus- oder Tastatureingabe blendet ihn wieder aus. Leerlaufzeit: SystemState (macOS ioreg, Linux nur X11).
    /// </summary>
    public sealed class IdlePlayerWindow : Window
    {
        readonly MediaService media;
        readonly bool demo;
        readonly TextBlock clock, clockShade, date, title, artist;
        readonly Border cover;
        readonly Grid root;
        readonly DispatcherTimer timer;
        readonly DateTime opened = DateTime.Now;
        double idleAtStart;
        string artKey;

        public IdlePlayerWindow(MediaService media, PixelRect screen, double scaling, bool demo = false)
        {
            this.media = media;
            this.demo = demo;
            SystemDecorations = SystemDecorations.None;
            CanResize = false;
            ShowInTaskbar = false;
            Topmost = true;
            ShowActivated = false;
            Background = Brushes.Black;
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.None);
            Position = screen.Position;
            double w = screen.Width / Math.Max(0.5, scaling), h = screen.Height / Math.Max(0.5, scaling);
            Width = w; Height = h;

            root = new Grid { ClipToBounds = true };
            Content = root;

            // links: Uhr mit Tiefe, Datum darunter
            double big = Math.Min(h * 0.26, w * 0.14);
            clockShade = new TextBlock { FontSize = big, FontWeight = FontWeight.Bold, Foreground = new SolidColorBrush(Color.FromArgb(70, 0, 0, 0)), RenderTransform = new TranslateTransform(big * 0.035, big * 0.05) };
            clock = new TextBlock { FontSize = big, FontWeight = FontWeight.Bold, Foreground = Brushes.White };
            date = new TextBlock { FontSize = big * 0.17, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.FromArgb(210, 255, 255, 255)), Margin = new Thickness(big * 0.04, 0, 0, 0) };
            var clockGrid = new Grid();
            clockGrid.Children.Add(clockShade);
            clockGrid.Children.Add(clock);
            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(clockGrid);
            left.Children.Add(date);

            // rechts: Cover groß, Titel und Interpret
            double cs = Math.Min(h * 0.42, w * 0.26);
            cover = new Border
            {
                Width = cs, Height = cs, ClipToBounds = true,
                CornerRadius = new CornerRadius(cs * 0.06),
                Background = new SolidColorBrush(Color.FromRgb(40, 40, 46)),
                BoxShadow = new BoxShadows(new BoxShadow { Blur = cs * 0.18, OffsetY = cs * 0.04, Color = Color.FromArgb(128, 0, 0, 0) })
            };
            title = new TextBlock { FontSize = cs * 0.085, FontWeight = FontWeight.Bold, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = cs * 1.4, Margin = new Thickness(0, cs * 0.08, 0, 0) };
            artist = new TextBlock { FontSize = cs * 0.065, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255)), TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = cs * 1.4 };
            var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            right.Children.Add(cover);
            right.Children.Add(title);
            right.Children.Add(artist);

            var row = new Grid { Margin = new Thickness(w * 0.08, 0, w * 0.08, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(right, 1);
            row.Children.Add(left);
            row.Children.Add(right);
            root.Children.Add(row);

            Opacity = 0;
            idleAtStart = SystemState.IdleSeconds;
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            timer.Tick += (s, e) => Tick();
            // Eingaben direkt auf dem Ruhe-Player beenden ihn sofort (nach einer kurzen Schonzeit)
            PointerMoved += (s, e) => { if ((DateTime.Now - opened).TotalSeconds > 1.2) Close(); };
            PointerPressed += (s, e) => Close();
            KeyDown += (s, e) => Close();
            Opened += (s, e) =>
            {
                Tick();
                this.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(900)));
                timer.Start();
            };
            Closed += (s, e) => timer.Stop();
        }

        /// <summary>Für die Test-Route: erfundener Song mit erzeugtem Cover.</summary>
        public void SetDemo(string t, string a, Bitmap art, Color accent)
        {
            title.Text = t; artist.Text = a;
            ApplyArt(art, accent);
        }

        void ApplyArt(Bitmap art, Color accent)
        {
            cover.Background = art != null ? new ImageBrush(art) { Stretch = Stretch.UniformToFill } : (IBrush)new SolidColorBrush(Color.FromRgb(40, 40, 46));
            // Hintergrund: Cover-Farbe, nach unten dunkler
            Color dark = Color.FromRgb((byte)(accent.R * 0.35), (byte)(accent.G * 0.35), (byte)(accent.B * 0.35));
            Color mid = Color.FromRgb((byte)(accent.R * 0.7), (byte)(accent.G * 0.7), (byte)(accent.B * 0.7));
            root.Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0.3, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0.5, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops { new GradientStop(mid, 0), new GradientStop(dark, 0.75), new GradientStop(Color.FromRgb(8, 8, 10), 1) }
            };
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
                // jede Eingabe irgendwo beendet den Ruhe-Player: die Leerlaufzeit fällt dann zurück
                double idle = SystemState.IdleSeconds;
                if (idle + 1.5 < idleAtStart) Close();
                else idleAtStart = Math.Max(idleAtStart, idle);
            }
        }
    }

    public partial class IslandWindow
    {
        IdlePlayerWindow idlePlayer;
        DateTime idleNotPlayingSince = DateTime.MinValue;

        /// <summary>Jede Sekunde: Ruhe-Player zeigen oder schließen.</summary>
        void IdlePlayerTick()
        {
            if (idlePlayer != null)
            {
                // Musik aus (länger als 10 s) → weg
                if (!Media.Playing) { if (idleNotPlayingSince == DateTime.MinValue) idleNotPlayingSince = DateTime.Now; }
                else idleNotPlayingSince = DateTime.MinValue;
                if ((idleNotPlayingSince != DateTime.MinValue && (DateTime.Now - idleNotPlayingSince).TotalSeconds > 10) || !Settings.IdlePlayer)
                    idlePlayer.Close();
                return;
            }
            if (!Settings.IdlePlayer || !Media.Playing || Media.Fake || string.IsNullOrWhiteSpace(Media.Title)) return;
            int min = Settings.IdlePlayerMinutes is 1 or 3 or 5 or 10 ? Settings.IdlePlayerMinutes : 3;
            if (SystemState.IdleSeconds < min * 60 || Native.IsForegroundFullscreen(hwnd)) return;
            ShowIdlePlayer(false);
        }

        void ShowIdlePlayer(bool demo)
        {
            try { idlePlayer?.Close(); } catch { }
            // Bildschirm der Island
            var scr = Screens.ScreenFromWindow(this) ?? Screens.Primary;
            if (scr == null) return;
            idlePlayer = new IdlePlayerWindow(Media, scr.Bounds, scr.Scaling, demo);
            idlePlayer.Closed += (s, e) => { idlePlayer = null; idleNotPlayingSince = DateTime.MinValue; };
            idlePlayer.Show();
        }

        /// <summary>Test-Route „idleplayer“: Ruhe-Player mit erfundenem Song, schließt nach 3 s.</summary>
        void IdlePlayerDemo()
        {
            ShowIdlePlayer(true);
            Bitmap art = null;
            try
            {
                using var bmp = new SkiaSharp.SKBitmap(600, 600);
                using (var c = new SkiaSharp.SKCanvas(bmp))
                {
                    using var shader = SkiaSharp.SKShader.CreateLinearGradient(new SkiaSharp.SKPoint(0, 0), new SkiaSharp.SKPoint(600, 600),
                        new[] { new SkiaSharp.SKColor(255, 120, 80), new SkiaSharp.SKColor(120, 40, 160) }, SkiaSharp.SKShaderTileMode.Clamp);
                    using var bg = new SkiaSharp.SKPaint { Shader = shader };
                    c.DrawRect(0, 0, 600, 600, bg);
                    using var sun = new SkiaSharp.SKPaint { Color = new SkiaSharp.SKColor(255, 220, 120, 220), IsAntialias = true };
                    c.DrawCircle(380, 230, 110, sun);
                }
                using var img = SkiaSharp.SKImage.FromBitmap(bmp);
                using var data = img.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
                using var ms = new System.IO.MemoryStream(data.ToArray());
                art = new Bitmap(ms);
            }
            catch (Exception ex) { Program.Log(ex); }
            var ip = idlePlayer;
            ip?.SetDemo("Blaue Stunde", "Beispiel Eins", art, Color.FromRgb(200, 90, 130));
            var tc = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            tc.Tick += (s, e) => { tc.Stop(); try { ip?.Close(); } catch { } };
            tc.Start();
        }
    }
}
