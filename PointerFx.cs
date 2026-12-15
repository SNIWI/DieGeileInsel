using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Mauszeiger-Effekte nahe der Island: Radar (Ringe), Leuchten (weicher Schein) oder Partikel.
    /// Nur wenn die Maus höchstens 60 px von der Island entfernt ist. Gezeichnet wird in einem
    /// durchsichtigen Fenster, durch das alle Klicks hindurchgehen. Läuft nur, wenn ein Effekt gewählt ist.
    /// </summary>
    public sealed class PointerFxWindow : Window
    {
        const double Pad = 90;              // Rand um die Island, in dem gezeichnet werden darf
        const double Near = 60;             // so nah muss die Maus sein
        readonly IslandWindow host;
        readonly Canvas canvas = new Canvas
        {
            IsHitTestVisible = false,
            // leichter Schatten: auf hellen Fenstern sichtbar
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 6, ShadowDepth = 0, Opacity = 0.45 }
        };
        readonly DispatcherTimer timer;
        readonly List<(FrameworkElement el, Vector v, DateTime born, double life)> parts = new List<(FrameworkElement, Vector, DateTime, double)>();
        readonly Random rnd = new Random();
        Ellipse glow;
        DateTime lastRing, lastSpark;
        Point lastPos;
        string mode = "";
        /// <summary>Test-Route: Mauszeiger an dieser Stelle (relativ zur Island-Mitte unten) vorspielen.</summary>
        public Point? Fake;
        public DateTime FakeUntil;

        public PointerFxWindow(IslandWindow host)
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
            SourceInitialized += (s, e) =>
            {
                var h = new WindowInteropHelper(this).Handle;
                Native.MakeToolWindow(h);
                Native.MakeClickThrough(h);
            };
            timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
            timer.Tick += (s, e) => Tick();
            timer.Start();
        }

        public void Stop() { timer.Stop(); Close(); }

        void Tick()
        {
            mode = host.Settings.PointerFx ?? "";
            var r = host.IslandScreenRect();   // in WPF-Einheiten
            if (mode == "" || r.IsEmpty || host.FullscreenNow) { Clear(); if (IsVisible) Hide(); return; }

            // Fenster folgt der Island
            double L = r.Left - Pad, T = Math.Max(0, r.Top - Pad), W = r.Width + 2 * Pad, H = r.Bottom + Pad - T;
            if (Math.Abs(Left - L) > 0.5 || Math.Abs(Top - T) > 0.5) { Left = L; Top = T; }
            if (Math.Abs(Width - W) > 0.5 || Math.Abs(Height - H) > 0.5) { Width = W; Height = H; }

            Point m;
            bool fake = Fake.HasValue && DateTime.Now < FakeUntil;
            if (fake) m = new Point(r.Left + r.Width / 2 + Fake.Value.X + Math.Sin(DateTime.Now.TimeOfDay.TotalSeconds * 5) * 40, r.Bottom + Fake.Value.Y);   // wackelt hin und her
            else { Native.GetCursorPos(out var p); m = host.ScreenToDip(p.X, p.Y); }

            // Abstand zur Island (0 = darüber)
            double dx = Math.Max(Math.Max(r.Left - m.X, 0), m.X - r.Right);
            double dy = Math.Max(Math.Max(r.Top - m.Y, 0), m.Y - r.Bottom);
            bool near = Math.Sqrt(dx * dx + dy * dy) <= Near;

            if (!near && parts.Count == 0 && glow == null) { if (IsVisible) Hide(); return; }
            if (!IsVisible) Show();
            var local = new Point(m.X - Left, m.Y - Top);

            var now = DateTime.Now;
            if (near)
            {
                switch (mode)
                {
                    case "radar":
                        if ((now - lastRing).TotalMilliseconds > 650) { lastRing = now; Ring(local); }
                        break;
                    case "glow":
                        Glow(local, true);
                        break;
                    case "particles":
                        double speed = (local - lastPos).Length;
                        if ((now - lastSpark).TotalMilliseconds > (speed > 2 ? 22 : 120)) { lastSpark = now; Spark(local); }
                        break;
                }
            }
            if (mode != "glow" || !near) Glow(local, false);
            lastPos = local;
            Animate(now);
        }

        /// <summary>Akzentfarbe; sehr helle (fast weiße) Akzente werden zu Blau, sonst sieht man nichts.</summary>
        static Color Accent
        {
            get
            {
                var c = Ui.Accent;
                return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) > 225 ? Ui.Blue : c;
            }
        }

        /// <summary>Test-Route: nur das Effekt-Fenster (auf dunklem Grund) als Bild speichern – nie der Bildschirm.</summary>
        public void SaveSnapshot(string path)
        {
            int w = (int)Math.Max(1, ActualWidth), h = (int)Math.Max(1, ActualHeight);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(40, 40, 46)), null, new Rect(0, 0, w, h));
                var r = host.IslandScreenRect();
                if (!r.IsEmpty) dc.DrawRoundedRectangle(Brushes.Black, null, new Rect(r.Left - Left, r.Top - Top, r.Width, r.Height), r.Height / 2, r.Height / 2);
                dc.DrawRectangle(new VisualBrush(canvas) { Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, w, h), ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, w, h) }, null, new Rect(0, 0, w, h));
            }
            var rt = new System.Windows.Media.Imaging.RenderTargetBitmap(w * 2, h * 2, 192, 192, PixelFormats.Pbgra32);
            rt.Render(dv);
            Shelf.SavePng(rt, path);
        }

        void Ring(Point at)
        {
            var e = new Ellipse { Width = 10, Height = 10, Stroke = new SolidColorBrush(Accent), StrokeThickness = 2 };
            Canvas.SetLeft(e, at.X - 5); Canvas.SetTop(e, at.Y - 5);
            canvas.Children.Add(e);
            parts.Add((e, new Vector(at.X, at.Y), DateTime.Now, 1.1));   // v = Mittelpunkt
        }

        void Spark(Point at)
        {
            double size = 3 + rnd.NextDouble() * 3;
            var c = Accent;
            if (rnd.NextDouble() < 0.4) c = Colors.White;
            var e = new Ellipse { Width = size, Height = size, Fill = new SolidColorBrush(c) };
            Canvas.SetLeft(e, at.X - size / 2); Canvas.SetTop(e, at.Y - size / 2);
            canvas.Children.Add(e);
            double ang = rnd.NextDouble() * Math.PI * 2, sp = 0.6 + rnd.NextDouble() * 1.6;
            parts.Add((e, new Vector(Math.Cos(ang) * sp, Math.Sin(ang) * sp + 0.4), DateTime.Now, 0.7 + rnd.NextDouble() * 0.5));
        }

        void Glow(Point at, bool on)
        {
            if (on && glow == null)
            {
                var c = Accent;
                glow = new Ellipse
                {
                    Width = 110, Height = 110, Opacity = 0,
                    Fill = new RadialGradientBrush(Color.FromArgb(150, c.R, c.G, c.B), Color.FromArgb(0, c.R, c.G, c.B))
                };
                canvas.Children.Add(glow);
            }
            if (glow == null) return;
            Canvas.SetLeft(glow, at.X - 55); Canvas.SetTop(glow, at.Y - 55);
            glow.Opacity = Math.Clamp(glow.Opacity + (on ? 0.12 : -0.08), 0, 1);
            if (!on && glow.Opacity <= 0) { canvas.Children.Remove(glow); glow = null; }
        }

        void Animate(DateTime now)
        {
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var (el, v, born, life) = parts[i];
                double t = (now - born).TotalSeconds / life;
                if (t >= 1) { canvas.Children.Remove(el); parts.RemoveAt(i); continue; }
                if (mode == "radar" || el is Ellipse { Stroke: not null })
                {
                    double d = 10 + t * 90;
                    el.Width = el.Height = d;
                    Canvas.SetLeft(el, v.X - d / 2); Canvas.SetTop(el, v.Y - d / 2);
                    el.Opacity = (1 - t) * 0.9;
                }
                else
                {
                    Canvas.SetLeft(el, Canvas.GetLeft(el) + v.X);
                    Canvas.SetTop(el, Canvas.GetTop(el) + v.Y);
                    parts[i] = (el, new Vector(v.X * 0.97, v.Y * 0.97 + 0.03), born, life);
                    el.Opacity = 1 - t;
                }
            }
        }

        void Clear()
        {
            canvas.Children.Clear();
            parts.Clear();
            glow = null;
        }
    }
}
