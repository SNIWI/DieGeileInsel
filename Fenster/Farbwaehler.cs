using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DynamicIsland
{
    /// <summary>
    /// Freier Farbwähler im Stil der Island: Farbfeld (Sättigung/Helligkeit), Regenbogen-Regler (Farbton),
    /// Hex-Feld, schnelle Palette und zuletzt benutzte Farben. Öffnet als Popup an einem Element der Einstellungen.
    /// </summary>
    public static class ColorPicker
    {
        public static readonly string[] Quick = { "#FF453A", "#FF9F0A", "#FFD60A", "#30D158", "#64D2FF", "#0A84FF", "#5E5CE6", "#BF5AF2", "#FF375F", "#F5F5F7" };
        const double W = 260, H = 150;
        static Popup open;
        /// <summary>Gerade offener Farbwähler (für die Test-Route pickersnap).</summary>
        public static Popup Current => open;

        /// <param name="onDefault">Knopf „Standardfarbe“ (null = keiner).</param>
        /// <param name="onRemove">Knopf „Entfernen“ (null = keiner), z. B. eine Farbe aus einem Verlauf.</param>
        public static void Show(FrameworkElement anchor, string current, Settings s, Action<string> pick, Action onDefault = null, Action onRemove = null)
        {
            open?.SetValue(Popup.IsOpenProperty, false);
            if (!CatStyle.TryColor(current ?? "", out var start)) start = Color.FromRgb(0x0A, 0x84, 0xFF);
            ToHsv(start, out double h, out double sat, out double val);

            var hueRect = new Rectangle { Width = W, Height = H, RadiusX = 12, RadiusY = 12 };
            var white = new Rectangle { Width = W, Height = H, RadiusX = 12, RadiusY = 12, Fill = new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), 0) };
            var black = new Rectangle { Width = W, Height = H, RadiusX = 12, RadiusY = 12, Fill = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, 90) };
            var knob = Knob();
            var field = new Canvas { Width = W, Height = H, Background = Brushes.Transparent, Cursor = Cursors.Cross, ClipToBounds = false };
            field.Children.Add(hueRect); field.Children.Add(white); field.Children.Add(black); field.Children.Add(knob);

            var rainbow = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            foreach (var (c, o) in new[] { (Colors.Red, 0.0), (Colors.Yellow, 1 / 6.0), (Colors.Lime, 2 / 6.0), (Colors.Cyan, 3 / 6.0), (Colors.Blue, 4 / 6.0), (Colors.Magenta, 5 / 6.0), (Colors.Red, 1.0) })
                rainbow.GradientStops.Add(new GradientStop(c, o));
            var hueBar = new Rectangle { Width = W, Height = 14, RadiusX = 7, RadiusY = 7, Fill = rainbow };
            var hueKnob = Knob();
            var hue = new Canvas { Width = W, Height = 14, Background = Brushes.Transparent, Cursor = Cursors.Hand, Margin = new Thickness(0, 14, 0, 6) };
            hue.Children.Add(hueBar); hue.Children.Add(hueKnob);

            var swatch = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), BorderBrush = Ui.Br(Colors.White, 90), BorderThickness = new Thickness(1.5) };
            var hex = new TextBox
            {
                Width = 96, FontSize = 13.5, FontFamily = new FontFamily("Consolas"), Foreground = Ui.White, Background = Ui.Br(Colors.White, 22),
                CaretBrush = Ui.White, BorderThickness = new Thickness(0), Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(10, 0, 0, 0),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            bool busy = false;
            void Paint(bool fromHex = false)
            {
                busy = true;
                var c = FromHsv(h, sat, val);
                hueRect.Fill = new SolidColorBrush(FromHsv(h, 1, 1));
                Canvas.SetLeft(knob, sat * W - 9); Canvas.SetTop(knob, (1 - val) * H - 9);
                Canvas.SetLeft(hueKnob, h / 360 * W - 9); Canvas.SetTop(hueKnob, -2);
                swatch.Background = new SolidColorBrush(c);
                if (!fromHex) hex.Text = Hex(c);
                busy = false;
            }
            void Drag(FrameworkElement el, Action<double, double> set)
            {
                void At(MouseEventArgs e)
                {
                    var p = e.GetPosition(el);
                    set(Math.Clamp(p.X / el.ActualWidth, 0, 1), Math.Clamp(p.Y / el.ActualHeight, 0, 1));
                    Paint();
                }
                el.MouseLeftButtonDown += (o, e) => { el.CaptureMouse(); At(e); e.Handled = true; };
                el.MouseMove += (o, e) => { if (el.IsMouseCaptured) At(e); };
                el.MouseLeftButtonUp += (o, e) => { el.ReleaseMouseCapture(); e.Handled = true; };
            }
            Drag(field, (x, y) => { sat = x; val = 1 - y; });
            Drag(hue, (x, y) => { h = Math.Min(359.9, x * 360); });
            hex.TextChanged += (o, e) =>
            {
                if (busy) return;
                var t = hex.Text.Trim();
                if (!t.StartsWith("#")) t = "#" + t;
                if (t.Length == 7 && CatStyle.TryColor(t, out var c)) { ToHsv(c, out h, out sat, out val); Paint(true); }
            };

            StackPanel Dots(IEnumerable<string> cols)
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
                foreach (var hx in cols)
                {
                    if (!CatStyle.TryColor(hx, out var c)) continue;
                    var d = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), Background = new SolidColorBrush(c), Margin = new Thickness(0, 0, 6, 0), Cursor = Cursors.Hand, ToolTip = hx.ToUpperInvariant() };
                    d.MouseLeftButtonUp += (o, e) => { ToHsv(c, out h, out sat, out val); Paint(); e.Handled = true; };
                    sp.Children.Add(d);
                }
                return sp;
            }

            var popup = new Popup { PlacementTarget = anchor, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade, VerticalOffset = 6 };
            void Close() => popup.IsOpen = false;
            Button Btn(string text, Action a, bool filled = false)
            {
                var b = new Button
                {
                    Content = text, FontSize = 13, Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Hand,
                    Foreground = filled ? Brushes.White : Ui.Br(Ui.Blue), Background = filled ? Ui.Br(Ui.Blue) : Ui.Br(Colors.White, 22), BorderThickness = new Thickness(0)
                };
                b.Template = RoundTemplate();
                b.Click += (o, e) => a();
                return b;
            }
            var buttons = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
            buttons.Children.Add(Btn("Übernehmen", () =>
            {
                var hx = Hex(FromHsv(h, sat, val));
                Remember(s, hx);
                Close();
                pick(hx);
            }, true));
            if (onDefault != null) buttons.Children.Add(Btn("Standardfarbe", () => { Close(); onDefault(); }));
            if (onRemove != null) buttons.Children.Add(Btn("Entfernen", () => { Close(); onRemove(); }));

            var hexRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
            hexRow.Children.Add(swatch); hexRow.Children.Add(hex);
            var body = new StackPanel { Width = W };
            body.Children.Add(Ui.Text("Farbe wählen", 14.5, Ui.White));
            var fieldWrap = new Border { Margin = new Thickness(0, 10, 0, 0), Child = field };
            body.Children.Add(fieldWrap);
            body.Children.Add(hue);
            body.Children.Add(hexRow);
            body.Children.Add(Small("Schnell"));
            body.Children.Add(Dots(Quick));
            var recent = s?.RecentColors ?? new List<string>();
            if (recent.Count > 0) { body.Children.Add(Small("Zuletzt benutzt")); body.Children.Add(Dots(recent)); }
            body.Children.Add(buttons);

            popup.Child = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x2C, 0x2C, 0x2E)), CornerRadius = new CornerRadius(16), Padding = new Thickness(16),
                BorderBrush = Ui.Br(Colors.White, 26), BorderThickness = new Thickness(1), Child = body,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 24, ShadowDepth = 4, Opacity = 0.5 }
            };
            popup.KeyDown += (o, e) => { if (e.Key == Key.Escape) Close(); else if (e.Key == Key.Enter) { var hx = Hex(FromHsv(h, sat, val)); Remember(s, hx); Close(); pick(hx); } };
            Paint();
            open = popup;
            popup.IsOpen = true;
        }

        static TextBlock Small(string t)
        {
            var tb = Ui.Text(t, 11.5, Ui.Dim, false);
            tb.Margin = new Thickness(0, 10, 0, 0);
            return tb;
        }

        static Ellipse Knob() => new Ellipse
        {
            Width = 18, Height = 18, Stroke = Brushes.White, StrokeThickness = 3, IsHitTestVisible = false,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 4, ShadowDepth = 0, Opacity = 0.7 }
        };

        static ControlTemplate RoundTemplate()
        {
            var t = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            bd.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            bd.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            bd.AppendChild(cp);
            t.VisualTree = bd;
            return t;
        }

        /// <summary>Farbe vorne in „Zuletzt benutzt“ einreihen (höchstens 8, ohne die schnellen Farben).</summary>
        static void Remember(Settings s, string hx)
        {
            if (s == null || Quick.Contains(hx, StringComparer.OrdinalIgnoreCase)) return;
            s.RecentColors ??= new List<string>();
            s.RecentColors.RemoveAll(x => string.Equals(x, hx, StringComparison.OrdinalIgnoreCase));
            s.RecentColors.Insert(0, hx);
            if (s.RecentColors.Count > 8) s.RecentColors.RemoveRange(8, s.RecentColors.Count - 8);
        }

        public static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        public static Color FromHsv(double h, double s, double v)
        {
            double F(double n) { double k = (n + h / 60) % 6; return v - v * s * Math.Max(Math.Min(Math.Min(k, 4 - k), 1), 0); }
            return Color.FromRgb((byte)Math.Round(F(5) * 255), (byte)Math.Round(F(3) * 255), (byte)Math.Round(F(1) * 255));
        }

        public static void ToHsv(Color c, out double h, out double s, out double v)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            h = 0;
            if (d > 0)
            {
                if (max == r) h = (g - b) / d % 6;
                else if (max == g) h = (b - r) / d + 2;
                else h = (r - g) / d + 4;
                h *= 60;
                if (h < 0) h += 360;
            }
            s = max > 0 ? d / max : 0;
            v = max;
        }
    }
}
