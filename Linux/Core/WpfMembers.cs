using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace DynamicIsland
{
    public enum Visibility { Visible, Hidden, Collapsed }
    public enum NumeralAlignment { Normal, Proportional, Tabular }

    [Flags] public enum ModifierKeys { None = 0, Alt = 1, Control = 2, Shift = 4, Windows = 8 }

    /// <summary>Gemeinsamer Zustand für die WPF-Gegenstücke (letzter Zeiger, Tasten).</summary>
    public static class Wpf
    {
        public static IPointer LastPointer;
        public static KeyModifiers Mods;
        /// <summary>Letzte Zeigerposition über einem eigenen Fenster (Bildschirm-Pixel) und ob er gerade darüber ist.</summary>
        public static PixelPoint PointerScreen;
        public static bool PointerInside;
        static bool init;

        public static void Init()
        {
            if (init) return;
            init = true;
            // WPF dreht und skaliert standardmäßig um die linke obere Ecke, Avalonia um die Mitte
            Visual.RenderTransformOriginProperty.OverrideDefaultValue<Control>(RelativePoint.TopLeft);
            InputElement.PointerPressedEvent.AddClassHandler<InputElement>((s, e) => { LastPointer = e.Pointer; Mods = e.KeyModifiers; }, RoutingStrategies.Tunnel, true);
            InputElement.PointerMovedEvent.AddClassHandler<InputElement>((s, e) => { LastPointer ??= e.Pointer; Mods = e.KeyModifiers; }, RoutingStrategies.Tunnel, true);
            InputElement.KeyDownEvent.AddClassHandler<InputElement>((s, e) => Mods = e.KeyModifiers, RoutingStrategies.Tunnel, true);
            InputElement.KeyUpEvent.AddClassHandler<InputElement>((s, e) => Mods = e.KeyModifiers, RoutingStrategies.Tunnel, true);
            // Mausposition ohne X11 (reines Wayland, Test unter Windows): aus den Zeigerereignissen der eigenen Fenster
            InputElement.PointerMovedEvent.AddClassHandler<TopLevel>((s, e) =>
            {
                try { var sp = s.PointToScreen(e.GetPosition(s)); PointerScreen = new PixelPoint(sp.X, sp.Y); PointerInside = true; } catch { }
            }, RoutingStrategies.Tunnel, true);
            InputElement.PointerExitedEvent.AddClassHandler<TopLevel>((s, e) => PointerInside = false, RoutingStrategies.Direct | RoutingStrategies.Bubble, true);
        }

        public static int WheelDelta(PointerWheelEventArgs e) => (int)Math.Round(e.Delta.Y * 120);
    }

    public enum MouseButtonState { Released, Pressed }

    /// <summary>Zeit des Bildes, wie unter WPF.</summary>
    public sealed class RenderingEventArgs : EventArgs { public TimeSpan RenderingTime; }

    /// <summary>Bild-für-Bild-Rückruf wie CompositionTarget.Rendering (läuft nur, solange jemand zuhört).</summary>
    public static class CompositionTarget
    {
        static EventHandler handlers;
        static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        static DispatcherTimer timer;

        /// <summary>Wer gerade jedes Bild mitrechnet (Test-Route „last“).</summary>
        public static string Running() => handlers == null ? "" : string.Join("\n", handlers.GetInvocationList().Select(h => h.Method.DeclaringType?.Name + "." + h.Method.Name));

        public static event EventHandler Rendering
        {
            add
            {
                handlers += value;
                if (timer == null)
                {
                    timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
                    timer.Tick += (s, e) => handlers?.Invoke(null, new RenderingEventArgs { RenderingTime = clock.Elapsed });
                }
                if (!timer.IsEnabled) timer.Start();
            }
            remove
            {
                handlers -= value;
                if (handlers == null) timer?.Stop();
            }
        }
    }

    public static class Keyboard
    {
        public static ModifierKeys Modifiers => (ModifierKeys)(int)Wpf.Mods;
        public static void Focus(IInputElement e) => (e as InputElement)?.Focus();
        public static void ClearFocus()
        {
            try
            {
                if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime d)
                    foreach (var w in d.Windows) w.FocusManager?.ClearFocus();
            }
            catch { }
        }
    }

    public static class Cursors
    {
        public static readonly Cursor Hand = new(StandardCursorType.Hand);
        public static readonly Cursor Cross = new(StandardCursorType.Cross);
        public static readonly Cursor Arrow = new(StandardCursorType.Arrow);
        public static readonly Cursor IBeam = new(StandardCursorType.Ibeam);
        public static readonly Cursor SizeNS = new(StandardCursorType.SizeNorthSouth);
        public static readonly Cursor SizeWE = new(StandardCursorType.SizeWestEast);
        public static readonly Cursor SizeAll = new(StandardCursorType.SizeAll);
        public static readonly Cursor ScrollNS = new(StandardCursorType.SizeNorthSouth);
        public static readonly Cursor Wait = new(StandardCursorType.Wait);
        public static readonly Cursor No = new(StandardCursorType.No);
        public static readonly Cursor None = new(StandardCursorType.None);
    }

    public static class Typography
    {
        public static void SetNumeralAlignment(AvaloniaObject o, NumeralAlignment a)
        {
            if (a != NumeralAlignment.Tabular) return;
            try
            {
                var f = new FontFeatureCollection { FontFeature.Parse("tnum") };
                if (o is TextBlock tb) tb.FontFeatures = f;
                else if (o is TemplatedControl tc) tc.FontFeatures = f;
            }
            catch { }
        }
    }

    /// <summary>Linie mit X1/Y1/X2/Y2 wie in WPF.</summary>
    public class Line : Avalonia.Controls.Shapes.Line
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Shapes.Line);
        public double X1 { get => StartPoint.X; set => StartPoint = new Point(value, StartPoint.Y); }
        public double Y1 { get => StartPoint.Y; set => StartPoint = new Point(StartPoint.X, value); }
        public double X2 { get => EndPoint.X; set => EndPoint = new Point(value, EndPoint.Y); }
        public double Y2 { get => EndPoint.Y; set => EndPoint = new Point(EndPoint.X, value); }
    }

    /// <summary>WPF-Ereignisse, die es in Avalonia so nicht gibt (Vorschau = Tunnel, linke/rechte Taste gefiltert).</summary>
    public static class WpfEvents
    {
        static bool Left(PointerPressedEventArgs e, Visual v) => e.GetCurrentPoint(v).Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonPressed;
        static bool Right(PointerPressedEventArgs e, Visual v) => e.GetCurrentPoint(v).Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed;

        public static void LeftDown(InputElement c, EventHandler<PointerPressedEventArgs> h) =>
            c.AddHandler(InputElement.PointerPressedEvent, (s, e) => { if (Left(e, c)) h(s, e); });
        public static void LeftUp(InputElement c, EventHandler<PointerReleasedEventArgs> h) =>
            c.AddHandler(InputElement.PointerReleasedEvent, (s, e) => { if (e.InitialPressMouseButton == MouseButton.Left) h(s, e); });
        public static void RightDown(InputElement c, EventHandler<PointerPressedEventArgs> h) =>
            c.AddHandler(InputElement.PointerPressedEvent, (s, e) => { if (Right(e, c)) h(s, e); });
        public static void RightUp(InputElement c, EventHandler<PointerReleasedEventArgs> h) =>
            c.AddHandler(InputElement.PointerReleasedEvent, (s, e) => { if (e.InitialPressMouseButton == MouseButton.Right) h(s, e); });
        public static void AnyDown(InputElement c, EventHandler<PointerPressedEventArgs> h) =>
            c.AddHandler(InputElement.PointerPressedEvent, h);
        public static void AnyUp(InputElement c, EventHandler<PointerReleasedEventArgs> h) =>
            c.AddHandler(InputElement.PointerReleasedEvent, h);

        public static void PreviewLeftDown(InputElement c, EventHandler<PointerPressedEventArgs> h) =>
            c.AddHandler(InputElement.PointerPressedEvent, (s, e) => { if (Left(e, c)) h(s, e); }, RoutingStrategies.Tunnel);
        public static void PreviewLeftUp(InputElement c, EventHandler<PointerReleasedEventArgs> h) =>
            c.AddHandler(InputElement.PointerReleasedEvent, (s, e) => { if (e.InitialPressMouseButton == MouseButton.Left) h(s, e); }, RoutingStrategies.Tunnel);
        public static void PreviewAnyDown(InputElement c, EventHandler<PointerPressedEventArgs> h) =>
            c.AddHandler(InputElement.PointerPressedEvent, h, RoutingStrategies.Tunnel);
        public static void PreviewMove(InputElement c, EventHandler<PointerEventArgs> h) =>
            c.AddHandler(InputElement.PointerMovedEvent, h, RoutingStrategies.Tunnel);
        public static void PreviewWheel(InputElement c, EventHandler<PointerWheelEventArgs> h) =>
            c.AddHandler(InputElement.PointerWheelChangedEvent, h, RoutingStrategies.Tunnel);
        public static void PreviewKeyDown(InputElement c, EventHandler<KeyEventArgs> h) =>
            c.AddHandler(InputElement.KeyDownEvent, h, RoutingStrategies.Tunnel);
        public static void PreviewKeyUp(InputElement c, EventHandler<KeyEventArgs> h) =>
            c.AddHandler(InputElement.KeyUpEvent, h, RoutingStrategies.Tunnel);
        public static void LostKeyboardFocus(InputElement c, EventHandler<RoutedEventArgs> h) => c.LostFocus += h;
        public static void GotKeyboardFocus(InputElement c, EventHandler<GotFocusEventArgs> h) => c.GotFocus += h;
        public static void LostMouseCapture(InputElement c, EventHandler<PointerCaptureLostEventArgs> h) => c.PointerCaptureLost += h;
        public static void DragEnter(InputElement c, EventHandler<DragEventArgs> h) { DragDrop.SetAllowDrop(c, true); c.AddHandler(DragDrop.DragEnterEvent, h); }
        public static void DragOver(InputElement c, EventHandler<DragEventArgs> h) { DragDrop.SetAllowDrop(c, true); c.AddHandler(DragDrop.DragOverEvent, h); }
        public static void DragLeave(InputElement c, EventHandler<DragEventArgs> h) { DragDrop.SetAllowDrop(c, true); c.AddHandler(DragDrop.DragLeaveEvent, h); }
        public static void Drop(InputElement c, EventHandler<DragEventArgs> h) { DragDrop.SetAllowDrop(c, true); c.AddHandler(DragDrop.DropEvent, h); }
    }

    public static class WpfMembers
    {
        extension(Visual v)
        {
            public Visibility Visibility
            {
                get => v.IsVisible ? Visibility.Visible : Visibility.Collapsed;
                set => v.IsVisible = value == Visibility.Visible;
            }
        }

        extension(AvaloniaObject o)
        {
            public bool IsFrozen => false;
        }

        extension(InputElement e)
        {
            public bool IsKeyboardFocused => e.IsFocused;
            public bool IsMouseCaptured => Wpf.LastPointer?.Captured == e;
            public object FocusVisualStyle { get => null; set { } }
            public void CaptureMouse() => Wpf.LastPointer?.Capture(e);
            public void ReleaseMouseCapture() { if (Wpf.LastPointer?.Captured == e) Wpf.LastPointer.Capture(null); }
        }

        extension(Control c)
        {
            public bool SnapsToDevicePixels { get => c.UseLayoutRounding; set { } }

            /// <summary>
            /// Ersatz für WPF-LayoutTransform bei gleichmäßiger Skalierung eines mittig ausgerichteten Elements
            /// (feste Breite/Höhe = Platz / Faktor): sieht gleich aus, skaliert um die Mitte.
            /// </summary>
            public ITransform LayoutTransform
            {
                get => c.RenderTransform;
                set { c.RenderTransform = value; if (value != null) c.RenderTransformOrigin = RelativePoint.Center; }
            }
        }

        extension(TextBox t)
        {
            public void AppendText(string s) => t.Text = (t.Text ?? "") + s;
            public void ScrollToEnd() => t.CaretIndex = (t.Text ?? "").Length;
            public int LineCount => (t.Text ?? "").Split('\n').Length;
            public ScrollBarVisibility VerticalScrollBarVisibility
            {
                get => ScrollViewer.GetVerticalScrollBarVisibility(t);
                set => ScrollViewer.SetVerticalScrollBarVisibility(t, value);
            }
            public ScrollBarVisibility HorizontalScrollBarVisibility
            {
                get => ScrollViewer.GetHorizontalScrollBarVisibility(t);
                set => ScrollViewer.SetHorizontalScrollBarVisibility(t, value);
            }
        }

        extension(Control c)
        {
            public bool AllowDrop { get => DragDrop.GetAllowDrop(c); set => DragDrop.SetAllowDrop(c, value); }
        }

        extension(DragEventArgs e)
        {
            public DragDropEffects Effects { get => e.DragEffects; set => e.DragEffects = value; }
        }

        extension(IDataObject d)
        {
            public bool GetDataPresent(string format) => d.Contains(format);
            public object GetData(string format)
            {
                if (format == DataFormats.Files)
                    return d.GetFiles()?.Select(f => f.TryGetLocalPath()).Where(p => p != null).ToArray();
                return d.Get(format);
            }
        }

        extension(TextBox t)
        {
            public double VerticalOffset => Avalonia.VisualTree.VisualExtensions.FindDescendantOfType<ScrollViewer>(t)?.Offset.Y ?? 0;
            public void ScrollToVerticalOffset(double y)
            {
                var sv = Avalonia.VisualTree.VisualExtensions.FindDescendantOfType<ScrollViewer>(t);
                if (sv != null) sv.Offset = new Vector(sv.Offset.X, Math.Max(0, y));
            }
        }

        extension(ScrollViewer sv)
        {
            public double VerticalOffset => sv.Offset.Y;
            public double HorizontalOffset => sv.Offset.X;
            public double ScrollableHeight => Math.Max(0, sv.Extent.Height - sv.Viewport.Height);
            public void ScrollToVerticalOffset(double y) => sv.Offset = new Vector(sv.Offset.X, Math.Max(0, y));
            public void ScrollToHorizontalOffset(double x) => sv.Offset = new Vector(Math.Max(0, x), sv.Offset.Y);
            public void ScrollToTop() => sv.Offset = new Vector(sv.Offset.X, 0);
        }

        extension(PointerEventArgs e)
        {
            public MouseButtonState LeftButton => e.GetCurrentPoint(null).Properties.IsLeftButtonPressed ? MouseButtonState.Pressed : MouseButtonState.Released;
            public MouseButtonState RightButton => e.GetCurrentPoint(null).Properties.IsRightButtonPressed ? MouseButtonState.Pressed : MouseButtonState.Released;
        }

        extension(PointerPressedEventArgs e)
        {
            public MouseButton ChangedButton => e.GetCurrentPoint(null).Properties.PointerUpdateKind switch
            {
                PointerUpdateKind.RightButtonPressed => MouseButton.Right,
                PointerUpdateKind.MiddleButtonPressed => MouseButton.Middle,
                PointerUpdateKind.XButton1Pressed => MouseButton.XButton1,
                PointerUpdateKind.XButton2Pressed => MouseButton.XButton2,
                _ => MouseButton.Left,
            };
        }

        extension(PointerReleasedEventArgs e)
        {
            public MouseButton ChangedButton => e.InitialPressMouseButton;
        }

        extension(RoutedEventArgs e)
        {
            public object OriginalSource => e.Source;
        }

        extension(MenuItem m)
        {
            public bool IsCheckable
            {
                get => m.ToggleType == MenuItemToggleType.CheckBox;
                set => m.ToggleType = value ? MenuItemToggleType.CheckBox : MenuItemToggleType.None;
            }
        }

        extension(Avalonia.Media.Imaging.Bitmap b)
        {
            public bool CanFreeze => false;
            public void Freeze() { }
        }

        extension(Dispatcher d)
        {
            public DispatcherOperation BeginInvoke(Action a) => d.InvokeAsync(a);
            public DispatcherOperation BeginInvoke(Action a, DispatcherPriority p) => d.InvokeAsync(a, p);
            public DispatcherOperation BeginInvoke(DispatcherPriority p, Action a) => d.InvokeAsync(a, p);
        }
    }
}
