using System;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;

namespace DynamicIsland
{
    /// <summary>
    /// Spiegel: gespiegeltes Kamerabild als Seite. Die Kamera läuft nur, solange die Seite offen ist,
    /// nichts wird gespeichert. Ist die Kamera belegt, wird ein Hinweis gezeigt.
    /// </summary>
    public sealed partial class MirrorActivity : Activity, IToolPage
    {
        public const string Glyph = "";   // Kamera
        public static readonly Color Tint = Color.FromRgb(100, 210, 255);

        readonly IslandWindow host;
        MediaCapture capture;
        MediaFrameReader reader;
        WriteableBitmap wb;
        Image image;
        TextBlock status;
        string state = "";        // "", "start", "on", "busy", "none", "denied"
        bool starting, demo;
        int busyFrame;
        DateTime lastFrame;

        /// <summary>Test-Route: erfundenes Bild statt Kamera.</summary>
        public static bool Demo;

        public MirrorActivity(IslandWindow h)
        {
            host = h;
            Id = "mirror";
            Priority = 1;
        }

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(420, 240);

        public override FrameworkElement BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Tint)), Ui.Text("Spiegel", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override FrameworkElement BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Tint));

        public override FrameworkElement BuildExpanded()
        {
            var g = new Grid { Margin = new Thickness(18, 8, 18, 12) };
            image = new Image
            {
                Stretch = Stretch.UniformToFill,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new ScaleTransform(-1, 1),   // wie ein Spiegel
                Source = wb
            };
            var frame = new Border
            {
                CornerRadius = new CornerRadius(20),
                ClipToBounds = true,
                Background = Ui.Br(Colors.White, 12),
                Child = image
            };
            // runde Ecken auch für das Bild selbst
            frame.SizeChanged += (s, e) => frame.Clip = new RectangleGeometry(new Rect(e.NewSize), 20, 20);
            g.Children.Add(frame);

            status = Ui.Text("", 13, Ui.Dim, false);
            status.HorizontalAlignment = HorizontalAlignment.Center;
            status.VerticalAlignment = VerticalAlignment.Center;
            status.TextAlignment = TextAlignment.Center;
            g.Children.Add(status);

            var badge = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = Ui.Br(Colors.Black, 140),
                Padding = new Thickness(8, 3, 9, 3),
                Margin = new Thickness(10),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Child = Ui.HStack(5, Ui.Glyph(Glyph, 11, Ui.Br(Tint)), Ui.Text("Spiegel", 11.5, Ui.White, false))
            };
            g.Children.Add(badge);
            ShowState();
            return g;
        }

        void ShowState()
        {
            if (status == null) return;
            status.Text = state switch
            {
                "start" => "Kamera startet …",
                "busy" => "Kamera wird gerade von einer\nanderen App benutzt",
                "none" => "Keine Kamera gefunden",
                "denied" => "Kamera-Zugriff ist in Windows aus\n(Einstellungen › Datenschutz › Kamera)",
                _ => ""
            };
            status.Visibility = string.IsNullOrEmpty(status.Text) ? Visibility.Collapsed : Visibility.Visible;
        }

        public override void Update()
        {
            bool shown = host.IsShown(this);
            if (shown && capture == null && !starting && !demo) Start();
            else if (!shown && (capture != null || demo)) Stop();
            // seit 3 s kein Bild mehr (Kamera von anderer App übernommen)
            if (state == "on" && !demo && (DateTime.Now - lastFrame).TotalSeconds > 3) { state = "busy"; ShowState(); }
        }

        async void Start()
        {
            if (Demo) { ShowDemo(); return; }
            starting = true;
            state = "start";
            ShowState();
            try
            {
                var groups = await MediaFrameSourceGroup.FindAllAsync();
                var pick = groups.Select(gr => (gr, src: gr.SourceInfos.FirstOrDefault(i => i.SourceKind == MediaFrameSourceKind.Color && i.MediaStreamType == Windows.Media.Capture.MediaStreamType.VideoPreview)
                                                       ?? gr.SourceInfos.FirstOrDefault(i => i.SourceKind == MediaFrameSourceKind.Color)))
                                 .FirstOrDefault(x => x.src != null);
                if (pick.gr == null) { state = "none"; return; }

                var cap = new MediaCapture();
                try
                {
                    await cap.InitializeAsync(new MediaCaptureInitializationSettings
                    {
                        SourceGroup = pick.gr,
                        SharingMode = MediaCaptureSharingMode.SharedReadOnly,   // nimmt anderen Apps die Kamera nicht weg
                        MemoryPreference = MediaCaptureMemoryPreference.Cpu,
                        StreamingCaptureMode = StreamingCaptureMode.Video
                    });
                }
                catch (UnauthorizedAccessException) { cap.Dispose(); state = "denied"; return; }
                if (!host.IsShown(this)) { cap.Dispose(); return; }   // Seite inzwischen zu

                var source = cap.FrameSources[pick.src.Id];
                var rd = await cap.CreateFrameReaderAsync(source, Windows.Media.MediaProperties.MediaEncodingSubtypes.Bgra8);
                rd.AcquisitionMode = MediaFrameReaderAcquisitionMode.Realtime;
                rd.FrameArrived += OnFrame;
                var r = await rd.StartAsync();
                if (r != MediaFrameReaderStartStatus.Success)
                {
                    rd.Dispose(); cap.Dispose();
                    state = r == MediaFrameReaderStartStatus.DeviceNotAvailable || r == MediaFrameReaderStartStatus.ExclusiveControlNotAvailable ? "busy" : "none";
                    return;
                }
                capture = cap;
                reader = rd;
                state = "on";
                lastFrame = DateTime.Now;
            }
            catch (Exception ex)
            {
                Program.Log(ex);
                state = "busy";
            }
            finally
            {
                starting = false;
                ShowState();
            }
        }

        void OnFrame(MediaFrameReader sender, MediaFrameArrivedEventArgs args)
        {
            // höchstens ~24 Bilder/s, und nur eins gleichzeitig in Arbeit
            if (System.Threading.Interlocked.Exchange(ref busyFrame, 1) == 1) return;
            try
            {
                using var fr = sender.TryAcquireLatestFrame();
                var sb = fr?.VideoMediaFrame?.SoftwareBitmap;
                if (sb == null) { busyFrame = 0; return; }
                using var bgra = sb.BitmapPixelFormat == BitmapPixelFormat.Bgra8 && sb.BitmapAlphaMode != BitmapAlphaMode.Straight
                    ? SoftwareBitmap.Copy(sb)
                    : SoftwareBitmap.Convert(sb, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore);
                int w = bgra.PixelWidth, h = bgra.PixelHeight;
                var buf = new Windows.Storage.Streams.Buffer((uint)(w * h * 4));
                bgra.CopyToBuffer(buf);
                var px = buf.ToArray();
                host.Dispatcher.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        if (capture == null) return;
                        if (wb == null || wb.PixelWidth != w || wb.PixelHeight != h)
                        {
                            wb = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgr32, null);
                            if (image != null) image.Source = wb;
                        }
                        wb.WritePixels(new Int32Rect(0, 0, w, h), px, w * 4, 0);
                        lastFrame = DateTime.Now;
                        if (state != "on") { state = "on"; ShowState(); }
                    }
                    finally { busyFrame = 0; }
                }), System.Windows.Threading.DispatcherPriority.Render);
            }
            catch (Exception ex) { busyFrame = 0; Program.Log(ex); }
        }

        void ShowDemo()
        {
            demo = true;
            state = "on";
            // erfundenes Bild: Verlauf mit Umriss – kein echtes Kamerabild
            const int W = 640, H = 360;
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(40, 70, 110), Color.FromRgb(160, 120, 200), 30), null, new Rect(0, 0, W, H));
                var body = new SolidColorBrush(Color.FromArgb(200, 20, 24, 34));
                dc.DrawEllipse(body, null, new Point(W / 2, 150), 62, 74);
                dc.DrawRoundedRectangle(body, null, new Rect(W / 2 - 130, 230, 260, 180), 110, 110);
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)), null, new Point(120, 70), 90, 90);
            }
            var rt = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
            rt.Render(dv);
            wb = new WriteableBitmap(rt);
            if (image != null) image.Source = wb;
            ShowState();
        }

        void Stop()
        {
            demo = false;
            var rd = reader; var cap = capture;
            reader = null; capture = null;
            wb = null;
            if (image != null) image.Source = null;
            state = "";
            if (rd != null) { rd.FrameArrived -= OnFrame; _ = StopAsync(rd, cap); }
            else cap?.Dispose();
        }

        static async Task StopAsync(MediaFrameReader rd, MediaCapture cap)
        {
            try { await rd.StopAsync(); } catch { }
            try { rd.Dispose(); } catch { }
            try { cap?.Dispose(); } catch { }
        }

        public override void OnRemoved() => Stop();
    }
}
