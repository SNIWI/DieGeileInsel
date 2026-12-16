using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// App-Bubbles: offene Fenster als kleine Kreise links und rechts neben der kleinen Island (je höchstens 3).
    /// Antippen holt das Fenster nach vorne, Maus darüber zeigt eine Live-Vorschau (DWM) mit Name, Titel und ×.
    /// „+N“ öffnet die Seite „Offene Apps“. Aus, solange die Island groß ist, bei Vollbild und im Ecken-Modus.
    /// Das Fenster ist durchsichtig: Klicks neben den Bubbles gehen durch (auch auf die Island).
    /// </summary>
    public sealed class BubblesWindow : Window
    {
        const double Size = 30, Gap = 7, Side = 3 * (30 + 7) + 8;
        readonly IslandWindow host;
        readonly Canvas canvas = new Canvas();
        readonly DispatcherTimer timer;
        List<WindowInfo> wins = new List<WindowInfo>();
        string shownKey = "";
        DateTime listedAt;
        BubblePreview preview;

        /// <summary>Test-Route: erfundene Fenster statt der echten.</summary>
        public static List<(string name, string title, string glyph, Color color)> Demo;

        public BubblesWindow(IslandWindow host)
        {
            this.host = host;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            Content = canvas;
            Width = 10; Height = 10;
            SourceInitialized += (s, e) => Native.MakeToolWindow(new WindowInteropHelper(this).Handle);
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            timer.Tick += (s, e) => { try { Tick(); } catch (Exception ex) { Program.Log(ex); } };
            timer.Start();
        }

        public void Stop() { timer.Stop(); preview?.Close(); Close(); }

        void Tick()
        {
            var r = host.IslandScreenRect();
            bool show = host.Settings.AppBubbles && !r.IsEmpty && !host.IsBig && !host.FullscreenNow
                        && (host.Settings.NotchCorner ?? "center") == "center";
            if (!show) { if (IsVisible) Hide(); preview?.Close(); preview = null; return; }

            // Fensterliste alle 1,5 s
            if ((DateTime.Now - listedAt).TotalSeconds > 1.5)
            {
                listedAt = DateTime.Now;
                var self = new WindowInteropHelper(host).Handle;
                wins = Demo != null ? new List<WindowInfo>() : WindowList.Open(self, 14).Where(w => !IsOwn(w.Handle)).ToList();
            }

            double L = r.Left - Side, W = r.Width + 2 * Side, H = Math.Max(r.Height, Size + 4);
            double T = r.Top + (r.Height - H) / 2;
            if (Math.Abs(Left - L) > 0.5) Left = L;
            if (Math.Abs(Top - T) > 0.5) Top = T;
            if (Math.Abs(Width - W) > 0.5) Width = W;
            if (Math.Abs(Height - H) > 0.5) Height = H;

            int count = Demo?.Count ?? wins.Count;
            string key = count + "|" + string.Join(",", Demo != null ? Demo.Select(d => d.name) : wins.Select(w => w.Handle.ToString())) + "|" + Math.Round(r.Width);
            if (key != shownKey) { shownKey = key; Build(r.Width, H); }
            if (!IsVisible && count > 0) Show();
            if (count == 0 && IsVisible) Hide();
        }

        static bool IsOwn(IntPtr h)
        {
            GetWindowThreadProcessId(h, out var pid);
            return pid == Environment.ProcessId;
        }
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        void Build(double islandW, double h)
        {
            canvas.Children.Clear();
            int count = Demo?.Count ?? wins.Count;
            bool more = count > 6;
            int shown = more ? 5 : Math.Min(6, count);
            // abwechselnd: 1. links neben der Island, 2. rechts, 3. links …
            for (int i = 0; i < shown; i++)
            {
                bool left = i % 2 == 0;
                int slot = i / 2;
                var b = Demo != null ? DemoBubble(i) : Bubble(wins[i]);
                Place(b, left, slot, islandW, h);
            }
            if (more)
            {
                var pt = Ui.Text("+" + (count - 5), 11.5, Ui.White);
                pt.HorizontalAlignment = HorizontalAlignment.Center; pt.VerticalAlignment = VerticalAlignment.Center;
                var plus = Circle(pt, Ui.Br(Colors.White, 40));
                plus.ToolTip = "Alle Fenster";
                plus.MouseLeftButtonUp += (s, e) => { e.Handled = true; host.ShowApps(); };
                Place(plus, false, 2, islandW, h);
            }
        }

        void Place(FrameworkElement b, bool left, int slot, double islandW, double h)
        {
            double x = left ? Side - 8 - (slot + 1) * (Size + Gap) + Gap : Side + islandW + 8 + slot * (Size + Gap);
            Canvas.SetLeft(b, x);
            Canvas.SetTop(b, (h - Size) / 2);
            canvas.Children.Add(b);
            // sanft auftauchen
            b.Opacity = 0;
            b.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(1, TimeSpan.FromMilliseconds(220)) { BeginTime = TimeSpan.FromMilliseconds(40 * slot) });
        }

        Border Circle(UIElement child, Brush bg) => new Border
        {
            Width = Size, Height = Size,
            CornerRadius = new CornerRadius(Size / 2),
            Background = bg ?? new SolidColorBrush(Color.FromRgb(16, 16, 18)),
            BorderBrush = Ui.Br(Colors.White, 34),
            BorderThickness = new Thickness(1),
            Cursor = Cursors.Hand,
            Child = child,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 8, ShadowDepth = 1, Opacity = 0.45 }
        };

        Border Bubble(WindowInfo w)
        {
            var icon = w.ExePath != null ? Native.FileIcon(w.ExePath) : null;
            UIElement inner = icon != null
                ? new Image { Source = icon, Width = 18, Height = 18 }
                : Ui.Glyph("", 14, Ui.Dim);
            var b = Circle(inner, null);
            if (inner is FrameworkElement fe) { fe.HorizontalAlignment = HorizontalAlignment.Center; fe.VerticalAlignment = VerticalAlignment.Center; }
            b.MouseLeftButtonUp += (s, e) => { e.Handled = true; preview?.Close(); preview = null; WindowList.Activate(w.Handle); };
            b.MouseEnter += (s, e) => ShowPreview(b, w.Handle, AppName(w), w.Title, null);
            b.MouseLeave += (s, e) => HidePreviewSoon();
            return b;
        }

        Border DemoBubble(int i)
        {
            var d = Demo[i];
            var g = Ui.Glyph(d.glyph, 14, Ui.Br(d.color));
            g.HorizontalAlignment = HorizontalAlignment.Center; g.VerticalAlignment = VerticalAlignment.Center;
            var b = Circle(g, null);
            b.MouseEnter += (s, e) => ShowPreview(b, IntPtr.Zero, d.name, d.title, d.color);
            b.MouseLeave += (s, e) => HidePreviewSoon();
            return b;
        }

        static string AppName(WindowInfo w)
        {
            try
            {
                if (w.ExePath == null) return "App";
                var fv = System.Diagnostics.FileVersionInfo.GetVersionInfo(w.ExePath);
                var n = string.IsNullOrWhiteSpace(fv.FileDescription) ? System.IO.Path.GetFileNameWithoutExtension(w.ExePath) : fv.FileDescription.Trim();
                return n.Length > 28 ? n.Substring(0, 27) + "…" : n;
            }
            catch { return System.IO.Path.GetFileNameWithoutExtension(w.ExePath ?? "App"); }
        }

        DispatcherTimer hideTimer;

        public void ShowPreview(FrameworkElement bubble, IntPtr target, string name, string title, Color? demoColor)
        {
            hideTimer?.Stop();
            preview?.Close();
            var p = bubble.PointToScreen(new Point(Size / 2, Size));
            var at = host.ScreenToDip((int)p.X, (int)p.Y);
            preview = new BubblePreview(host, target, name, title, demoColor, () => { preview = null; shownKey = ""; listedAt = DateTime.MinValue; });
            preview.Left = Math.Clamp(at.X - BubblePreview.W / 2, SystemParameters.VirtualScreenLeft + 6, SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - BubblePreview.W - 6);
            preview.Top = at.Y + 8;
            preview.MouseEnter += (s, e) => hideTimer?.Stop();
            preview.MouseLeave += (s, e) => HidePreviewSoon();
            preview.Show();
        }

        void HidePreviewSoon()
        {
            hideTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            hideTimer.Tick -= HideTick;
            hideTimer.Tick += HideTick;
            hideTimer.Start();
        }

        void HideTick(object s, EventArgs e) { hideTimer.Stop(); preview?.Close(); preview = null; }

        /// <summary>Test-Route: Bubbles samt Vorschau (ohne Bildschirm) als Bild speichern.</summary>
        public void SaveSnapshot(string path)
        {
            int w = (int)Math.Max(1, ActualWidth), h = (int)Math.Max(1, ActualHeight) + (preview != null ? (int)BubblePreview.H + 12 : 0);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(40, 40, 46)), null, new Rect(0, 0, w, h));
                var r = host.IslandScreenRect();
                if (!r.IsEmpty) dc.DrawRoundedRectangle(Brushes.Black, null, new Rect(r.Left - Left, r.Top - Top, r.Width, r.Height), r.Height / 2, r.Height / 2);
                dc.DrawRectangle(new VisualBrush(canvas) { Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, ActualWidth, ActualHeight), ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, ActualWidth, ActualHeight) }, null, new Rect(0, 0, ActualWidth, ActualHeight));
                if (preview?.Content is FrameworkElement pc)
                    dc.DrawRectangle(new VisualBrush(pc) { Stretch = Stretch.None }, null, new Rect(preview.Left - Left, preview.Top - Top, BubblePreview.W, BubblePreview.H));
            }
            var rt = new System.Windows.Media.Imaging.RenderTargetBitmap(w * 2, h * 2, 192, 192, PixelFormats.Pbgra32);
            rt.Render(dv);
            Shelf.SavePng(rt, path);
        }
    }

    /// <summary>Vorschau unter einer Bubble: Live-Bild des Fensters (DWM), App-Name, Fenstertitel und ×.</summary>
    public sealed class BubblePreview : Window
    {
        public const double W = 240, H = 172;
        const double ThumbH = 118;
        [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr thumb);
        [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr thumb);
        [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr thumb, ref DWM_THUMBNAIL_PROPERTIES props);
        [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr thumb, out SIZE size);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential)]
        struct DWM_THUMBNAIL_PROPERTIES
        {
            public int dwFlags;
            public RECT rcDestination, rcSource;
            public byte opacity;
            public bool fVisible, fSourceClientAreaOnly;
        }

        readonly IntPtr target;
        IntPtr thumb;
        readonly Border slot;

        public BubblePreview(IslandWindow host, IntPtr target, string name, string title, Color? demoColor, Action closed)
        {
            this.target = target;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            Width = W; Height = H;
            Background = new SolidColorBrush(Color.FromRgb(18, 18, 20));

            slot = new Border
            {
                Height = ThumbH,
                CornerRadius = new CornerRadius(10),
                Background = demoColor is Color c
                    ? new LinearGradientBrush(Color.FromRgb(c.R, c.G, c.B), Color.FromRgb(30, 30, 36), 60)
                    : (Brush)Ui.Br(Colors.White, 10),
                Margin = new Thickness(10, 10, 10, 6)
            };
            var nameT = Ui.Text(name ?? "", 12.5, Ui.White);
            nameT.TextTrimming = TextTrimming.CharacterEllipsis;
            var titleT = Ui.Text(title ?? "", 11, Ui.Dim, false);
            titleT.TextTrimming = TextTrimming.CharacterEllipsis;
            var texts = Ui.VStack(0, nameT, titleT);
            var close = Ui.RoundButton("", 9, () =>
            {
                if (target != IntPtr.Zero) PostMessage(target, 0x0010, IntPtr.Zero, IntPtr.Zero);   // WM_CLOSE: Fenster bittet ggf. selbst ums Speichern
                Close();
            }, 22);
            var row = new Grid { Margin = new Thickness(12, 0, 8, 8) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(close, 1);
            close.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(texts);
            row.Children.Add(close);
            var root = new StackPanel();
            root.Children.Add(slot);
            root.Children.Add(row);
            Content = root;

            SourceInitialized += (s, e) =>
            {
                var h = new WindowInteropHelper(this).Handle;
                Native.MakeToolWindow(h);
                int round = 2; DwmSetWindowAttribute(h, 33, ref round, 4);   // runde Ecken (Windows 11)
                int dark = 1; DwmSetWindowAttribute(h, 20, ref dark, 4);
            };
            Loaded += (s, e) => Thumb();
            Closed += (s, e) => { if (thumb != IntPtr.Zero) DwmUnregisterThumbnail(thumb); thumb = IntPtr.Zero; closed?.Invoke(); };
        }

        void Thumb()
        {
            if (target == IntPtr.Zero) return;
            var me = new WindowInteropHelper(this).Handle;
            if (DwmRegisterThumbnail(me, target, out thumb) != 0) { thumb = IntPtr.Zero; return; }
            DwmQueryThumbnailSourceSize(thumb, out var src);
            // Platz in Gerätepixeln
            var m = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
            double bx = 10 * m.M11, by = 10 * m.M22, bw = (W - 20) * m.M11, bh = ThumbH * m.M22;
            double scale = src.cx > 0 && src.cy > 0 ? Math.Min(bw / src.cx, bh / src.cy) : 1;
            double tw = src.cx * scale, th = src.cy * scale;
            var props = new DWM_THUMBNAIL_PROPERTIES
            {
                dwFlags = 0x1 | 0x4 | 0x8 | 0x10,   // Ziel, Deckkraft, sichtbar, nur Inhalt
                rcDestination = new RECT { Left = (int)(bx + (bw - tw) / 2), Top = (int)(by + (bh - th) / 2), Right = (int)(bx + (bw + tw) / 2), Bottom = (int)(by + (bh + th) / 2) },
                opacity = 255,
                fVisible = true,
                fSourceClientAreaOnly = false
            };
            DwmUpdateThumbnailProperties(thumb, ref props);
        }
    }
}
