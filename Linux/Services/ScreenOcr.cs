using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace DynamicIsland
{
    /// <summary>
    /// Text vom Bildschirm lesen – gleiche Schritte wie unter Windows: Bildschirm einfrieren, Bereich aufziehen,
    /// Text erkennen. Aufnahme mit dem passenden Werkzeug (grim, gnome-screenshot, spectacle, scrot, import),
    /// Erkennung mit tesseract (Deutsch + Englisch).
    /// </summary>
    public static class ScreenOcr
    {
        /// <summary>Hauptbildschirm aufnehmen.</summary>
        public static Bitmap CapturePrimary()
        {
            string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "insel-shot-" + Guid.NewGuid().ToString("N") + ".png");
#if MACOS
            // macOS: screencapture (Hauptbildschirm, ohne Ton). Ohne Erlaubnis „Bildschirmaufnahme“ kommt nur der Hintergrund.
            try
            {
                using (var p = Process.Start(new ProcessStartInfo("/usr/sbin/screencapture", "-x -m \"" + file + "\"") { UseShellExecute = false, CreateNoWindow = true }))
                    p?.WaitForExit(8000);
                if (!File.Exists(file) || new FileInfo(file).Length == 0)
                    throw new Exception("Bildschirmfoto fehlgeschlagen – bitte der Insel „Bildschirmaufnahme“ erlauben (Systemeinstellungen → Datenschutz & Sicherheit).");
                using var fs = File.OpenRead(file);
                return new Bitmap(fs);
            }
            finally { try { if (File.Exists(file)) File.Delete(file); } catch { } }
#endif
            bool wayland = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"));
            var tools = wayland
                ? new[] { ("grim", new[] { file }), ("gnome-screenshot", new[] { "-f", file }), ("spectacle", new[] { "-b", "-n", "-f", "-o", file }) }
                : new[] { ("scrot", new[] { "-o", file }), ("import", new[] { "-window", "root", file }), ("gnome-screenshot", new[] { "-f", file }), ("spectacle", new[] { "-b", "-n", "-f", "-o", file }), ("grim", new[] { file }) };
            try
            {
                foreach (var (exe, args) in tools)
                {
                    if (!Proc.Exists(exe)) continue;
                    var psi = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
                    foreach (var a in args) psi.ArgumentList.Add(a);
                    using var p = Process.Start(psi);
                    p?.WaitForExit(8000);
                    if (File.Exists(file) && new FileInfo(file).Length > 0)
                    {
                        using var fs = File.OpenRead(file);
                        return new Bitmap(fs);
                    }
                }
                throw new Exception("Kein Bildschirmfoto-Werkzeug gefunden (grim, gnome-screenshot, spectacle, scrot oder ImageMagick installieren).");
            }
            finally { try { if (File.Exists(file)) File.Delete(file); } catch { } }
        }

        /// <summary>Bereich auf dem eingefrorenen Bild aufziehen lassen. null = abgebrochen.</summary>
        public static Task<Bitmap> PickRegionAsync(Bitmap shot)
        {
            var tcs = new TaskCompletionSource<Bitmap>();
            if (shot == null) { tcs.SetResult(null); return tcs.Task; }
            var w = new RegionPicker(shot, tcs);
            w.Show();
            w.Activate();
            return tcs.Task;
        }

        /// <summary>Text im Bild erkennen (tesseract, Deutsch und Englisch).</summary>
        public static async Task<string> RecognizeAsync(Bitmap bmp)
        {
#if MACOS
            // macOS: Texterkennung des Systems (Vision), offline, Deutsch und Englisch
            {
                string f = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "insel-ocr-" + Guid.NewGuid().ToString("N") + ".png");
                try
                {
                    using (var fs = File.Create(f)) bmp.Save(fs);
                    return await Task.Run(() => MacVision.Recognize(f));
                }
                finally { try { if (File.Exists(f)) File.Delete(f); } catch { } }
            }
#endif
            if (!Proc.Exists("tesseract")) throw new Exception("Für die Texterkennung fehlt tesseract (Paket „tesseract“ bzw. „tesseract-ocr“ mit deutscher Sprache).");
            string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "insel-ocr-" + Guid.NewGuid().ToString("N") + ".png");
            try
            {
                // kleine Ausschnitte vergrößern (Texterkennung mag Buchstaben ab ~20 px)
                Bitmap src = bmp;
                int minSide = Math.Min(bmp.PixelSize.Width, bmp.PixelSize.Height);
                if (minSide < 160)
                {
                    double scale = Math.Min(3, 160.0 / Math.Max(1, minSide));
                    src = bmp.CreateScaledBitmap(new PixelSize((int)(bmp.PixelSize.Width * scale), (int)(bmp.PixelSize.Height * scale)), BitmapInterpolationMode.HighQuality);
                }
                using (var fs = File.Create(file)) src.Save(fs);
                var (ok, langs) = await Proc.RunAsync("tesseract", "--list-langs");
                string lang = langs != null && langs.Contains("deu") ? (langs.Contains("eng") ? "deu+eng" : "deu") : "eng";
                var (ok2, text) = await Proc.RunAsync("tesseract", file, "stdout", "-l", lang);
                if (!ok2 && string.IsNullOrWhiteSpace(text)) throw new Exception("Die Texterkennung ist fehlgeschlagen.");
                return (text ?? "").Trim();
            }
            finally { try { if (File.Exists(file)) File.Delete(file); } catch { } }
        }

        /// <summary>Vollbild über dem eingefrorenen Bildschirm: Rechteck aufziehen.</summary>
        sealed class RegionPicker : Window
        {
            readonly Bitmap shot;
            readonly TaskCompletionSource<Bitmap> tcs;
            readonly Canvas canvas = new Canvas();
            readonly Avalonia.Controls.Shapes.Path dim;
            readonly Rectangle frame;
            Rect hole;
            Point start;
            bool down, done;

            public RegionPicker(Bitmap shot, TaskCompletionSource<Bitmap> tcs)
            {
                this.shot = shot;
                this.tcs = tcs;
                SystemDecorations = SystemDecorations.None;
                CanResize = false;
                ShowInTaskbar = false;
                Topmost = true;
#if MACOS
                // macOS: kein Vollbild-Modus (eigener Schreibtisch mit Animation), sondern randloses Fenster über dem Hauptbildschirm
                Opened += (s, e) =>
                {
                    var scr = Screens.Primary ?? Screens.All.FirstOrDefault();
                    if (scr != null)
                    {
                        Position = scr.Bounds.Position;
                        Width = scr.Bounds.Width / scr.Scaling;
                        Height = scr.Bounds.Height / scr.Scaling;
                    }
                    InputShape.Float(InputShape.NSWindow(this), 1000);
                };
#else
                WindowState = WindowState.FullScreen;
#endif
                Cursor = new Cursor(StandardCursorType.Cross);
                Background = new ImageBrush(shot) { Stretch = Stretch.Fill };
                UseLayoutRounding = true;

                dim = new Avalonia.Controls.Shapes.Path { Fill = new SolidColorBrush(Color.FromArgb(0x8C, 0, 0, 0)) };
                frame = new Rectangle { Stroke = Brushes.White, StrokeThickness = 1.5, RadiusX = 6, RadiusY = 6, IsVisible = false };
                canvas.Children.Add(dim);
                canvas.Children.Add(frame);

                var hint = new Border
                {
                    CornerRadius = new CornerRadius(18),
                    Background = new SolidColorBrush(Color.FromArgb(0xE6, 0x1C, 0x1C, 0x1E)),
                    Padding = new Thickness(18, 9, 18, 9),
                    Child = Ui.Text("Bereich mit Text aufziehen  ·  Doppelklick = ganzer Bildschirm  ·  Esc = abbrechen", 13, Ui.White, false),
                    IsHitTestVisible = false,
                };
                hint.LayoutUpdated += (s, e) => { Canvas.SetLeft(hint, (Bounds.Width - hint.Bounds.Width) / 2); Canvas.SetTop(hint, 28); };
                canvas.Children.Add(hint);
                Content = canvas;
                LayoutUpdated += (s, e) => UpdateDim();

                PointerPressed += OnDown;
                PointerMoved += OnMove;
                PointerReleased += OnUp;
                KeyDown += (s, e) => { if (e.Key == Key.Escape) Finish(null); };
                Deactivated += (s, e) => { if (!down) Finish(null); };
            }

            void UpdateDim()
            {
                var full = new RectangleGeometry(new Rect(Bounds.Size));
                dim.Data = hole.Width > 0
                    ? new CombinedGeometry(GeometryCombineMode.Exclude, full, new RectangleGeometry(hole) { RadiusX = 6, RadiusY = 6 })
                    : full;
            }

            void OnDown(object s, PointerPressedEventArgs e)
            {
                if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
                if (e.ClickCount == 2) { Finish(shot); return; }
                down = true;
                start = e.GetPosition(canvas);
                e.Pointer.Capture(this);
            }

            void OnMove(object s, PointerEventArgs e)
            {
                if (!down) return;
                var r = new Rect(start, e.GetPosition(canvas));
                hole = r;
                UpdateDim();
                frame.IsVisible = true;
                frame.Width = r.Width;
                frame.Height = r.Height;
                Canvas.SetLeft(frame, r.X);
                Canvas.SetTop(frame, r.Y);
            }

            void OnUp(object s, PointerReleasedEventArgs e)
            {
                if (!down) return;
                down = false;
                e.Pointer.Capture(null);
                var r = new Rect(start, e.GetPosition(canvas));
                if (r.Width < 8 || r.Height < 8) { hole = new Rect(); UpdateDim(); frame.IsVisible = false; return; }
                double sx = shot.PixelSize.Width / Bounds.Width, sy = shot.PixelSize.Height / Bounds.Height;
                int x = (int)Math.Max(0, r.X * sx), y = (int)Math.Max(0, r.Y * sy);
                int w = (int)Math.Min(shot.PixelSize.Width - x, r.Width * sx), h = (int)Math.Min(shot.PixelSize.Height - y, r.Height * sy);
                if (w < 4 || h < 4) { Finish(null); return; }
                var crop = new RenderTargetBitmap(new PixelSize(w, h));
                using (var dc = crop.CreateDrawingContext())
                    dc.DrawImage(shot, new Rect(x, y, w, h), new Rect(0, 0, w, h));
                Finish(crop);
            }

            void Finish(Bitmap result)
            {
                if (done) return;
                done = true;
                tcs.TrySetResult(result);
                Close();
            }
        }
    }
}
