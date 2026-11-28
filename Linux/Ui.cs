using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace DynamicIsland.Linux
{
    /// <summary>Farben, Texte, Symbole und kleine Bausteine (gleicher Look wie die Windows-Version).</summary>
    public static class Ui
    {
        public static readonly CultureInfo De = new CultureInfo("de-DE");
        public static readonly FontFamily Font = new FontFamily("fonts:Inter#Inter");

        // Apple-Systemfarben (Dark Mode)
        public static readonly Color Orange = Color.FromRgb(0xFF, 0x9F, 0x0A);
        public static readonly Color Green = Color.FromRgb(0x30, 0xD1, 0x58);
        public static readonly Color Red = Color.FromRgb(0xFF, 0x45, 0x3A);
        public static readonly Color Blue = Color.FromRgb(0x0A, 0x84, 0xFF);
        public static readonly Color Yellow = Color.FromRgb(0xFF, 0xD6, 0x0A);
        public static readonly Color Purple = Color.FromRgb(0xBF, 0x5A, 0xF2);
        public static readonly Color Teal = Color.FromRgb(0x64, 0xD2, 0xFF);
        public static readonly Color Gray = Color.FromRgb(0x8E, 0x8E, 0x93);
        public static readonly Color Pink = Color.FromRgb(0xFF, 0x37, 0x5F);

        public static Color Accent = Blue;
        public static IBrush AccentBrush => Br(Accent);

        public static readonly IBrush White = Brushes.White;
        public static readonly IBrush Dim = Br(Color.FromArgb(0x99, 0xEB, 0xEB, 0xF5));
        public static readonly IBrush Faint = Br(Color.FromArgb(38, 255, 255, 255));
        public static readonly IBrush Fill = Br(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF));
        public static readonly IBrush Card = Br(Color.FromRgb(0x1C, 0x1C, 0x1E));
        public static readonly IBrush Track = Br(Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF));

        public static IBrush Br(Color c) => new SolidColorBrush(c);
        public static IBrush Br(Color c, byte a) => new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B));

        public static Color ParseColor(string hex, Color fallback)
        {
            try { return string.IsNullOrWhiteSpace(hex) ? fallback : Color.Parse(hex.Trim()); } catch { return fallback; }
        }

        public static TextBlock Text(string s, double size, IBrush fg = null, FontWeight? weight = null)
        {
            return new TextBlock
            {
                Text = s ?? "",
                FontSize = size,
                FontFamily = Font,
                FontWeight = weight ?? FontWeight.SemiBold,
                Foreground = fg ?? White,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
                // kleine Schrift etwas weiter, große etwas enger (wie SF Pro)
                LetterSpacing = size < 13 ? 0.2 : size > 24 ? -0.6 : 0,
            };
        }

        /// <summary>Vektorsymbol aus einer 24 × 24-Pfadangabe.</summary>
        public static Control Icon(string data, double size, IBrush brush = null, bool stroke = false, double thickness = 2)
        {
            var p = new Path { Data = Geometry.Parse(data) };
            if (stroke)
            {
                p.Stroke = brush ?? White;
                p.StrokeThickness = thickness;
                p.StrokeLineCap = PenLineCap.Round;
                p.StrokeJoin = PenLineJoin.Round;
            }
            else p.Fill = brush ?? White;
            var host = new Canvas { Width = 24, Height = 24, Children = { p } };
            return new Viewbox { Width = size, Height = size, Child = host, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center };
        }

        /// <summary>Runder Knopf mit Symbol, gedrückt etwas kleiner (wie iOS).</summary>
        public static Border RoundButton(Control content, double size, Action click, IBrush fill = null)
        {
            var b = new Border
            {
                Width = size, Height = size,
                CornerRadius = new CornerRadius(size / 2),
                Background = fill ?? Brushes.Transparent,
                Child = content,
                Cursor = new Cursor(StandardCursorType.Hand),
                RenderTransform = new ScaleTransform(1, 1),
                RenderTransformOrigin = RelativePoint.Center,
            };
            content.HorizontalAlignment = HorizontalAlignment.Center;
            content.VerticalAlignment = VerticalAlignment.Center;
            Press(b, click);
            return b;
        }

        /// <summary>Klick mit kleinem Drück-Effekt.</summary>
        public static void Press(Control c, Action click)
        {
            c.Cursor = new Cursor(StandardCursorType.Hand);
            c.PointerPressed += (s, e) =>
            {
                if (!e.GetCurrentPoint(c).Properties.IsLeftButtonPressed) return;
                if (c.RenderTransform is ScaleTransform st) { st.ScaleX = st.ScaleY = 0.88; }
                e.Handled = true;
            };
            c.PointerReleased += (s, e) =>
            {
                if (c.RenderTransform is ScaleTransform st) { st.ScaleX = st.ScaleY = 1; }
                if (e.InitialPressMouseButton != MouseButton.Left) return;
                var pt = e.GetPosition(c);
                if (pt.X >= 0 && pt.Y >= 0 && pt.X <= c.Bounds.Width && pt.Y <= c.Bounds.Height) click?.Invoke();
                e.Handled = true;
            };
            c.PointerExited += (s, e) => { if (c.RenderTransform is ScaleTransform st) { st.ScaleX = st.ScaleY = 1; } };
        }

        /// <summary>Kleiner runder Chip mit Text (Vorauswahl beim Timer usw.).</summary>
        public static Border Chip(string text, Action click, bool active = false)
        {
            var b = new Border
            {
                Padding = new Thickness(10, 5),
                CornerRadius = new CornerRadius(13),
                Background = active ? AccentBrush : Fill,
                Child = Text(text, 12),
                RenderTransform = new ScaleTransform(1, 1),
                RenderTransformOrigin = RelativePoint.Center,
            };
            Press(b, click);
            return b;
        }

        public static string Two(int v) => v.ToString("00");

        public static string Duration(TimeSpan t)
        {
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{(int)t.TotalMinutes}:{t.Seconds:00}";
        }

        /// <summary>Abgerundetes Rechteck als Geometrie.</summary>
        public static Geometry RoundRect(double x, double y, double w, double h, double r)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(x + r, y), true);
                c.LineTo(new Point(x + w - r, y));
                c.ArcTo(new Point(x + w, y + r), new Size(r, r), 0, false, SweepDirection.Clockwise);
                c.LineTo(new Point(x + w, y + h - r));
                c.ArcTo(new Point(x + w - r, y + h), new Size(r, r), 0, false, SweepDirection.Clockwise);
                c.LineTo(new Point(x + r, y + h));
                c.ArcTo(new Point(x, y + h - r), new Size(r, r), 0, false, SweepDirection.Clockwise);
                c.LineTo(new Point(x, y + r));
                c.ArcTo(new Point(x + r, y), new Size(r, r), 0, false, SweepDirection.Clockwise);
                c.EndFigure(true);
            }
            return g;
        }
    }

    /// <summary>Symbole (24 × 24).</summary>
    public static class Icons
    {
        public const string Play = "M8 5.6v12.8a1.1 1.1 0 0 0 1.7.93l10-6.4a1.1 1.1 0 0 0 0-1.86l-10-6.4A1.1 1.1 0 0 0 8 5.6z";
        public const string Pause = "M6.5 5.5a1 1 0 0 1 1-1h2.4a1 1 0 0 1 1 1v13a1 1 0 0 1-1 1H7.5a1 1 0 0 1-1-1z M13.1 5.5a1 1 0 0 1 1-1h2.4a1 1 0 0 1 1 1v13a1 1 0 0 1-1 1h-2.4a1 1 0 0 1-1-1z";
        public const string Next = "M3.5 6.4v11.2a.9.9 0 0 0 1.4.75L12 13.3v4.3a.9.9 0 0 0 1.4.75l7.6-5.6a.9.9 0 0 0 0-1.5l-7.6-5.6a.9.9 0 0 0-1.4.75v4.3L4.9 5.65a.9.9 0 0 0-1.4.75z";
        public const string Prev = "M20.5 6.4v11.2a.9.9 0 0 1-1.4.75L12 13.3v4.3a.9.9 0 0 1-1.4.75L3 12.75a.9.9 0 0 1 0-1.5l7.6-5.6a.9.9 0 0 1 1.4.75v4.3l7.1-5.05a.9.9 0 0 1 1.4.75z";
        public const string Home = "M4 6a2 2 0 0 1 2-2h3a2 2 0 0 1 2 2v3a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2z M13 6a2 2 0 0 1 2-2h3a2 2 0 0 1 2 2v3a2 2 0 0 1-2 2h-3a2 2 0 0 1-2-2z M4 15a2 2 0 0 1 2-2h3a2 2 0 0 1 2 2v3a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2z M13 15a2 2 0 0 1 2-2h3a2 2 0 0 1 2 2v3a2 2 0 0 1-2 2h-3a2 2 0 0 1-2-2z";
        public const string Music = "M9 17.5a3 3 0 1 1-2-2.83V6.2a1 1 0 0 1 .76-.97l10-2.5A1 1 0 0 1 19 3.7v11.8a3 3 0 1 1-2-2.83V7.3l-8 2z";
        public const string Cloud = "M7 19h10.5a4.5 4.5 0 0 0 .7-8.95A6.5 6.5 0 0 0 5.6 9.3 4.9 4.9 0 0 0 7 19z";
        public const string Globe = "M12 3a9 9 0 1 0 0 18a9 9 0 1 0 0-18z M3.5 12h17 M12 3c2.4 2.5 3.6 5.5 3.6 9s-1.2 6.5-3.6 9 M12 3c-2.4 2.5-3.6 5.5-3.6 9s1.2 6.5 3.6 9";
        public const string Timer = "M12 5a8 8 0 1 0 0 16a8 8 0 1 0 0-16z M12 9v4.2l2.6 1.6 M9.5 2.5h5";
        public const string Calendar = "M6 5h12a2 2 0 0 1 2 2v11a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z M4 10h16 M8.5 3v4 M15.5 3v4";
        public const string Plus = "M12 5v14 M5 12h14";
        public const string Minus = "M5 12h14";
        public const string Stop = "M6 7.5a1.5 1.5 0 0 1 1.5-1.5h9A1.5 1.5 0 0 1 18 7.5v9a1.5 1.5 0 0 1-1.5 1.5h-9A1.5 1.5 0 0 1 6 16.5z";
        public const string Bolt = "M13 2 4.5 13.5H11L10 22l8.5-11.5H12z";
        public const string Pin = "M12 21s-6.5-5.6-6.5-11a6.5 6.5 0 0 1 13 0c0 5.4-6.5 11-6.5 11z M12 7.5a2.5 2.5 0 1 0 0 5a2.5 2.5 0 1 0 0-5z";
        public const string Plug = "M9 3v5 M15 3v5 M6.5 8h11v3a5.5 5.5 0 0 1-11 0z M12 16.5V21";
        public const string Bell = "M6 16V11a6 6 0 0 1 12 0v5l1.5 2h-15z M10 20.5a2.2 2.2 0 0 0 4 0";
    }

    /// <summary>Akkusymbol mit Füllstand.</summary>
    public sealed class BatteryGlyph : Canvas
    {
        readonly Border fill;
        readonly Control bolt;
        public BatteryGlyph(double w = 24)
        {
            double h = w / 2;
            Width = w + 2.5; Height = h;
            var body = new Border { Width = w, Height = h, CornerRadius = new CornerRadius(h * 0.32), BorderBrush = Ui.Br(Colors.White, 110), BorderThickness = new Thickness(1.1) };
            fill = new Border { Height = h - 4.4, CornerRadius = new CornerRadius(h * 0.2), Background = Ui.White };
            SetLeft(fill, 2.2); SetTop(fill, 2.2);
            var cap = new Border { Width = 1.6, Height = h * 0.38, CornerRadius = new CornerRadius(0, 1, 1, 0), Background = Ui.Br(Colors.White, 110) };
            SetLeft(cap, w + 0.6); SetTop(cap, h * 0.31);
            bolt = Ui.Icon(Icons.Bolt, h * 0.95, Brushes.Black);
            SetLeft(bolt, w / 2 - h * 0.475); SetTop(bolt, h * 0.025);
            Children.Add(body); Children.Add(fill); Children.Add(cap); Children.Add(bolt);
        }

        public void Set(int percent, bool charging)
        {
            double inner = Width - 2.5 - 4.4;
            fill.Width = Math.Max(1.5, inner * Math.Clamp(percent, 0, 100) / 100.0);
            fill.Background = charging ? Ui.Br(Ui.Green) : percent <= 20 ? Ui.Br(Ui.Red) : Ui.White;
            bolt.IsVisible = charging;
        }
    }

    /// <summary>Platzhalter-Cover mit Farbverlauf (Demo und Titel ohne Bild).</summary>
    public static class DemoCover
    {
        public static Bitmap Create(uint c1, uint c2)
        {
            var rtb = new RenderTargetBitmap(new PixelSize(160, 160));
            using (var dc = rtb.CreateDrawingContext())
            {
                var g = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                    GradientStops = { new GradientStop(Color.FromUInt32(c1), 0), new GradientStop(Color.FromUInt32(c2), 1) }
                };
                dc.DrawRectangle(g, null, new Rect(0, 0, 160, 160));
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)), null, new Point(110, 60), 46, 46);
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(36, 0, 0, 0)), null, new Point(40, 130), 60, 60);
            }
            return rtb;
        }
    }

    /// <summary>Spulleiste: dünne Spur, Füllung, Knopf nur bei Zeiger darüber oder beim Ziehen.</summary>
    public sealed class SeekBar : Control
    {
        public double Value;             // 0..1
        public event Action<double> Seeked;
        bool hover, drag;
        double dragValue;
        public SeekBar() { Height = 14; Cursor = new Cursor(StandardCursorType.Hand); }

        public void Set(double v) { if (!drag) { Value = Math.Clamp(v, 0, 1); InvalidateVisual(); } }

        public override void Render(DrawingContext dc)
        {
            double w = Bounds.Width, cy = Bounds.Height / 2, th = hover || drag ? 6 : 4;
            double v = drag ? dragValue : Value;
            dc.DrawRectangle(Ui.Track, null, new RoundedRect(new Rect(0, cy - th / 2, w, th), th / 2));
            if (v > 0) dc.DrawRectangle(Ui.Br(Color.FromArgb(225, 255, 255, 255)), null, new RoundedRect(new Rect(0, cy - th / 2, Math.Max(th, w * v), th), th / 2));
            if (hover || drag) dc.DrawEllipse(Ui.White, null, new Point(Math.Clamp(w * v, 6, w - 6), cy), 6, 6);
        }

        protected override void OnPointerEntered(PointerEventArgs e) { hover = true; InvalidateVisual(); }
        protected override void OnPointerExited(PointerEventArgs e) { hover = false; InvalidateVisual(); }
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            drag = true; dragValue = Math.Clamp(e.GetPosition(this).X / Math.Max(1, Bounds.Width), 0, 1);
            e.Pointer.Capture(this); e.Handled = true; InvalidateVisual();
        }
        protected override void OnPointerMoved(PointerEventArgs e)
        {
            if (!drag) return;
            dragValue = Math.Clamp(e.GetPosition(this).X / Math.Max(1, Bounds.Width), 0, 1);
            InvalidateVisual();
        }
        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            if (!drag) return;
            drag = false; Value = dragValue; e.Pointer.Capture(null); e.Handled = true; InvalidateVisual();
            Seeked?.Invoke(Value);
        }
    }

    /// <summary>Kleiner Equalizer (vier Balken) für die kompakte Insel beim Abspielen.</summary>
    public sealed class Bars : Control
    {
        public bool Playing;
        public Color Color = Colors.White;
        readonly double[] phase = { 0, 1.7, 0.6, 2.4 };
        public Bars() { Width = 20; Height = 16; }
        public override void Render(DrawingContext dc)
        {
            double t = Environment.TickCount64 / 1000.0;
            double bw = 2.6, gap = (Width - 4 * bw) / 3;
            for (int i = 0; i < 4; i++)
            {
                double amp = Playing ? 0.35 + 0.65 * Math.Abs(Math.Sin(t * (3.1 + i * 0.7) + phase[i])) : 0.22;
                double h = Math.Max(bw, Height * amp);
                dc.DrawRectangle(new SolidColorBrush(Color), null, new RoundedRect(new Rect(i * (bw + gap), (Height - h) / 2, bw, h), bw / 2));
            }
        }
    }

    /// <summary>Kreisring mit Fortschritt (Timer).</summary>
    public sealed class Ring : Control
    {
        public double Value;
        public Color Color = Colors.Orange;
        public double Thickness = 5;
        public override void Render(DrawingContext dc)
        {
            double s = Math.Min(Bounds.Width, Bounds.Height), r = s / 2 - Thickness / 2;
            var c = new Point(Bounds.Width / 2, Bounds.Height / 2);
            dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color, 0.22), Thickness), c, r, r);
            double v = Math.Clamp(Value, 0, 1);
            if (v <= 0) return;
            if (v >= 0.999) { dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color), Thickness), c, r, r); return; }
            double a0 = -Math.PI / 2, a1 = a0 + v * 2 * Math.PI;
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                ctx.BeginFigure(new Point(c.X + r * Math.Cos(a0), c.Y + r * Math.Sin(a0)), false);
                ctx.ArcTo(new Point(c.X + r * Math.Cos(a1), c.Y + r * Math.Sin(a1)), new Size(r, r), 0, v > 0.5, SweepDirection.Clockwise);
                ctx.EndFigure(false);
            }
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color), Thickness, lineCap: PenLineCap.Round), g);
        }
    }

    /// <summary>Analoges Mini-Zifferblatt (Tag hell, Nacht dunkel) für die Weltuhr.</summary>
    public sealed class Dial : Control
    {
        public DateTime Time;
        public override void Render(DrawingContext dc)
        {
            double s = Math.Min(Bounds.Width, Bounds.Height), r = s / 2;
            var c = new Point(Bounds.Width / 2, Bounds.Height / 2);
            bool day = Time.Hour >= 6 && Time.Hour < 18;
            IBrush face = day ? Brushes.White : new SolidColorBrush(Color.FromRgb(0x2C, 0x2C, 0x2E));
            var ink = day ? Brushes.Black : Brushes.White;
            dc.DrawEllipse(face, null, c, r, r);
            for (int i = 0; i < 12; i++)
            {
                double a = i * Math.PI / 6;
                double r1 = r * (i % 3 == 0 ? 0.72 : 0.8), r2 = r * 0.88;
                dc.DrawLine(new Pen(new SolidColorBrush(day ? Color.FromArgb(140, 0, 0, 0) : Color.FromArgb(140, 255, 255, 255)), i % 3 == 0 ? 1.4 : 0.8),
                    new Point(c.X + Math.Sin(a) * r1, c.Y - Math.Cos(a) * r1), new Point(c.X + Math.Sin(a) * r2, c.Y - Math.Cos(a) * r2));
            }
            double hA = ((Time.Hour % 12) + Time.Minute / 60.0) * Math.PI / 6, mA = (Time.Minute + Time.Second / 60.0) * Math.PI / 30, sA = Time.Second * Math.PI / 30;
            dc.DrawLine(new Pen(ink, 2.2, lineCap: PenLineCap.Round), c, new Point(c.X + Math.Sin(hA) * r * 0.48, c.Y - Math.Cos(hA) * r * 0.48));
            dc.DrawLine(new Pen(ink, 1.6, lineCap: PenLineCap.Round), c, new Point(c.X + Math.Sin(mA) * r * 0.72, c.Y - Math.Cos(mA) * r * 0.72));
            dc.DrawLine(new Pen(new SolidColorBrush(Ui.Orange), 0.9, lineCap: PenLineCap.Round), c, new Point(c.X + Math.Sin(sA) * r * 0.78, c.Y - Math.Cos(sA) * r * 0.78));
            dc.DrawEllipse(new SolidColorBrush(Ui.Orange), null, c, 1.6, 1.6);
        }
    }
}
