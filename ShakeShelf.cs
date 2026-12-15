using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Schüttel-Ablage: Datei ziehen und die Maus schütteln → eine kleine Ablagefläche erscheint unter dem Mauszeiger.
    /// Die Maus wird nur beobachtet, solange die linke Taste gedrückt ist (Abfrage der Taste alle 40 ms, kein Maus-Hook).
    /// Schütteln = mindestens 3 Richtungswechsel (je ≥ 28 px) in 0,5 s, und der Mauszeiger ist kein Pfeil/Textcursor
    /// (beim Ziehen von Dateien zeigt Windows den Zieh-Cursor – so löst Fenster-Verschieben nichts aus).
    /// </summary>
    public sealed class ShakeDetector
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CURSORINFO ci);
        [DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr inst, int id);
        [StructLayout(LayoutKind.Sequential)] struct CURSORINFO { public int cbSize, flags; public IntPtr hCursor; public Native.POINT pt; }

        static readonly IntPtr Arrow = LoadCursor(IntPtr.Zero, 32512), IBeam = LoadCursor(IntPtr.Zero, 32513),
                               SizeAll = LoadCursor(IntPtr.Zero, 32646), Hand = LoadCursor(IntPtr.Zero, 32649);

        readonly DispatcherTimer timer;
        readonly Func<bool> enabled;
        readonly Action<Native.POINT> shaken;
        readonly List<DateTime> turns = new List<DateTime>();
        int dir, anchorX;
        bool down;
        DateTime cooldown;

        public ShakeDetector(Func<bool> enabled, Action<Native.POINT> shaken)
        {
            this.enabled = enabled;
            this.shaken = shaken;
            timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(40) };
            timer.Tick += (s, e) => Tick();
            timer.Start();
        }

        void Tick()
        {
            bool pressed = (GetAsyncKeyState(0x01) & 0x8000) != 0;
            if (!pressed || !enabled() || Shelf.DraggingOut) { down = false; return; }
            Native.GetCursorPos(out var p);
            if (!down) { down = true; dir = 0; anchorX = p.X; turns.Clear(); return; }

            int dx = p.X - anchorX;
            if (Math.Abs(dx) < 28) return;
            int nd = Math.Sign(dx);
            if (dir != 0 && nd != dir) turns.Add(DateTime.Now);
            dir = nd;
            anchorX = p.X;
            turns.RemoveAll(t => (DateTime.Now - t).TotalMilliseconds > 500);
            if (turns.Count >= 3 && DateTime.Now > cooldown && IsDragCursor())
            {
                turns.Clear();
                cooldown = DateTime.Now.AddSeconds(2);
                shaken(p);
            }
        }

        static bool IsDragCursor()
        {
            var ci = new CURSORINFO { cbSize = Marshal.SizeOf<CURSORINFO>() };
            if (!GetCursorInfo(ref ci)) return false;
            var h = ci.hCursor;
            return h != IntPtr.Zero && h != Arrow && h != IBeam && h != SizeAll && h != Hand;
        }
    }

    /// <summary>Kleine Ablagefläche am Mauszeiger: Loslassen = in die Ablage. Verschwindet nach dem Ziehen von selbst.</summary>
    public sealed class ShakeShelfWindow : Window
    {
        readonly IslandWindow host;
        readonly Border card;
        readonly DispatcherTimer watch;
        DateTime shownAt = DateTime.Now;
        bool over;

        public ShakeShelfWindow(IslandWindow host, Point center)
        {
            this.host = host;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            Width = 240;
            Height = 158;   // 15 px Rand für den Schatten
            Left = center.X - Width / 2;
            Top = center.Y - Height / 2;
            AllowDrop = true;

            var label = Ui.Text("Hier ablegen", 14, Ui.White);
            int n = Shelf.Items.Count;
            var sub = Ui.Text(n == 0 ? "Ablage ist leer" : n == 1 ? "1 Eintrag in der Ablage" : n + " Einträge in der Ablage", 11.5, Ui.Dim, false);
            var sp = Ui.VStack(5, Ui.Glyph(ShelfActivity.Glyph, 26, Ui.Br(ShelfActivity.Tint)), label, sub);
            foreach (FrameworkElement c in sp.Children) c.HorizontalAlignment = HorizontalAlignment.Center;
            sp.VerticalAlignment = VerticalAlignment.Center;
            card = new Border
            {
                CornerRadius = new CornerRadius(26),
                Margin = new Thickness(15),
                Background = new SolidColorBrush(Color.FromRgb(12, 12, 14)),
                BorderBrush = Ui.Br(ShelfActivity.Tint, 150),
                BorderThickness = new Thickness(1.5),
                Child = sp,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new ScaleTransform(0.6, 0.6),
                Opacity = 0,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 24, ShadowDepth = 6, Opacity = 0.5 }
            };
            Content = card;

            DragEnter += (s, e) => { over = true; e.Effects = Shelf.CanTake(e.Data) ? DragDropEffects.Copy : DragDropEffects.None; Highlight(true); e.Handled = true; };
            DragOver += (s, e) => { e.Effects = Shelf.CanTake(e.Data) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
            DragLeave += (s, e) => { over = false; Highlight(false); };
            Drop += (s, e) =>
            {
                e.Handled = true;
                var added = Shelf.AddData(e.Data);
                Close();
                if (added != null)
                {
                    host.Celebrate(ShelfActivity.Tint, "copy");
                    host.Alert("shelf-shake", 2.5, g =>
                    {
                        g.Glyph = ShelfActivity.Glyph;
                        g.Accent = ShelfActivity.Tint;
                        g.LeftText = "In der Ablage";
                        g.RightText = added;
                        g.CompactW = 300;
                        g.TapAction = () => { host.ShowShelf(); return true; };
                    });
                }
            };

            // Zu, sobald die Maustaste los ist (ohne Treffer) oder nach 8 s
            watch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            watch.Tick += (s, e) =>
            {
                bool pressed = (Mouse.LeftButton == MouseButtonState.Pressed) || (GetAsyncKeyState(0x01) & 0x8000) != 0;
                if ((!pressed && !over && (DateTime.Now - shownAt).TotalMilliseconds > 400) || (DateTime.Now - shownAt).TotalSeconds > 8) Close();
            };
            Loaded += (s, e) =>
            {
                Native.MakeToolWindow(new System.Windows.Interop.WindowInteropHelper(this).Handle);
                Animate(1, 1);
                watch.Start();
            };
            Closed += (s, e) => watch.Stop();
        }

        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);

        /// <summary>Für die Test-Route: länger stehen lassen, auch ohne gedrückte Maustaste.</summary>
        public void HoldFor(double seconds) { shownAt = DateTime.Now.AddSeconds(seconds); over = true; var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) }; t.Tick += (s, e) => { t.Stop(); over = false; shownAt = DateTime.MinValue; }; t.Start(); }

        void Highlight(bool on)
        {
            card.BorderBrush = Ui.Br(ShelfActivity.Tint, (byte)(on ? 255 : 150));
            card.Background = on ? Ui.Br(ShelfActivity.Tint, 60) : new SolidColorBrush(Color.FromRgb(12, 12, 14));
            Animate(on ? 1.06 : 1, 1);
        }

        void Animate(double scale, double opacity)
        {
            var st = (ScaleTransform)card.RenderTransform;
            var ease = new System.Windows.Media.Animation.BackEase { Amplitude = 0.35, EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut };
            var d = TimeSpan.FromMilliseconds(260);
            st.BeginAnimation(ScaleTransform.ScaleXProperty, new System.Windows.Media.Animation.DoubleAnimation(scale, d) { EasingFunction = ease });
            st.BeginAnimation(ScaleTransform.ScaleYProperty, new System.Windows.Media.Animation.DoubleAnimation(scale, d) { EasingFunction = ease });
            card.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(opacity, TimeSpan.FromMilliseconds(160)));
        }
    }
}
