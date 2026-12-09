using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Kleine schwarze Pille oben am linken oder rechten Bildschirmrand (z. B. „Lädt“ mit Akku), unabhängig von der Island.
    /// Gleitet vom Rand herein, bleibt ein paar Sekunden und gleitet wieder hinaus. Klaut nie den Fokus, Klicks gehen durch.
    /// </summary>
    public sealed class SideToast : Window
    {
        static SideToast current;

        readonly bool right;
        readonly TranslateTransform move = new TranslateTransform();
        readonly Border pill;
        DispatcherTimer closeTimer;
        bool closing;

        SideToast(FrameworkElement content, bool right)
        {
            this.right = right;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            Focusable = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            pill = new Border
            {
                Background = Brushes.Black,
                CornerRadius = new CornerRadius(18),
                Height = 36,
                Padding = new Thickness(13, 0, 15, 0),
                Margin = new Thickness(14),   // Platz für den Schatten
                Child = content,
                RenderTransform = move,
                Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Direction = 270, Opacity = 0.5, Color = Colors.Black }
            };
            Content = pill;
            SourceInitialized += (s, e) =>
            {
                var h = new WindowInteropHelper(this).Handle;
                Native.MakeToolWindow(h);
                Native.MakeClickThrough(h);
            };
        }

        /// <summary>Zeigt die Pille oben am Rand des Bildschirms <paramref name="screen"/> (WPF-Einheiten). Ersetzt eine schon sichtbare.</summary>
        public static void Show(FrameworkElement content, bool right, Rect screen, double seconds = 3.5)
        {
            current?.Dismiss(true);
            var t = new SideToast(content, right);
            current = t;
            t.Left = -10000; t.Top = -10000;   // erst messen, dann an den Rand setzen
            t.Show();
            t.UpdateLayout();
            double w = t.ActualWidth;
            t.Left = right ? screen.Right - w - 4 : screen.Left + 4;
            t.Top = screen.Top + 2;
            Native.KeepTopmost(new WindowInteropHelper(t).Handle);
            t.SlideIn(w);
            t.closeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
            t.closeTimer.Tick += (s, e) => t.Dismiss(false);
            t.closeTimer.Start();
        }

        /// <summary>Ausgeblendet ziehen (auch für „Alle Test-Animationen stoppen“).</summary>
        public static void DismissCurrent() => current?.Dismiss(false);

        void SlideIn(double w)
        {
            double from = right ? w : -w;
            if (Ui.ReduceMotion)
            {
                pill.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)));
                return;
            }
            move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(from, 0, TimeSpan.FromMilliseconds(520))
            {
                EasingFunction = new SpringEase { Damping = 0.8 }
            });
        }

        void Dismiss(bool now)
        {
            if (closing) return;
            closing = true;
            closeTimer?.Stop();
            if (current == this) current = null;
            if (now || Ui.ReduceMotion) { Close(); return; }
            double to = right ? ActualWidth : -ActualWidth;
            var a = new DoubleAnimation(0, to, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
            a.Completed += (s, e) => Close();
            move.BeginAnimation(TranslateTransform.XProperty, a);
            pill.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(320)));
        }
    }
}
