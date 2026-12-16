using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace DynamicIsland
{
    /// <summary>
    /// Bewegte Symbole für die Laptop-Hinweise: Tacho für den Energiemodus, Blatt fürs Energiesparen,
    /// Bildschirm, der hereinrutscht, startendes/landendes Flugzeug, Bluetooth mit Funkwellen und ein
    /// zitternder Akku bei 5 %. Jede Animation besteht aus Teilen („Ablauf“), die einzeln an- und abschaltbar sind
    /// (Einstellungen › Animationen › Laptop). speed = 0 → ruhiges Symbol (auch wenn Windows-Animationen aus sind).
    /// </summary>
    public static class LaptopAnims
    {
        /// <summary>Ereignisse mit eigener Karte unter Animationen › Laptop.</summary>
        public static readonly (string Key, string Name, string Glyph)[] Events =
        {
            ("batcrit",   "Akku fast leer (5 %)",           ""),
            ("powermode", "Energiemodus & Energiesparen",   ""),
            ("monitor",   "Bildschirm verbunden",           ""),
            ("radio",     "Flugmodus & Bluetooth",          ""),
        };

        /// <summary>Teile der Animation je Ereignis (Schlüssel, Name in den Einstellungen).</summary>
        public static (string Key, string Name)[] Parts(string evt) => evt switch
        {
            "batcrit"   => new[] { ("pulse", "Pulsieren"), ("shake", "Zittern"), ("count", "Countdown") },
            "powermode" => new[] { ("needle", "Nadel schwingt"), ("arc", "Abschnitt leuchtet"), ("leaf", "Blatt wächst") },
            "monitor"   => new[] { ("slide", "Hereinrutschen"), ("flash", "Aufleuchten"), ("shake", "Zittern beim Trennen") },
            "radio"     => new[] { ("fly", "Flugzeug fliegt"), ("tilt", "Neigen"), ("waves", "Funkwellen"), ("pop", "Aufspringen") },
            _ => Array.Empty<(string, string)>()
        };

        /// <summary>Standard: alle Teile an.</summary>
        public static string DefaultParts(string evt) => string.Join(",", Parts(evt).Select(p => p.Key));

        static bool Still(double speed) => speed <= 0 || Ui.ReduceMotion;

        static Duration D(double ms, double speed) => TimeSpan.FromMilliseconds(ms / Math.Max(0.2, speed));
        static TimeSpan T(double ms, double speed) => TimeSpan.FromMilliseconds(ms / Math.Max(0.2, speed));

        static DoubleAnimation Anim(double from, double to, double ms, double speed, double beginMs = 0, IEasingFunction ease = null) =>
            new DoubleAnimation(from, to, D(ms, speed)) { BeginTime = T(beginMs, speed), EasingFunction = ease ?? new CubicEase { EasingMode = EasingMode.EaseOut } };

        /// <summary>Startet die Animation, sobald das Element sichtbar ist (und nur einmal).</summary>
        static TEl OnShow<TEl>(TEl el, Action run) where TEl : FrameworkElement
        {
            bool done = false;
            el.Loaded += (s, e) => { if (done) return; done = true; run(); };
            return el;
        }

        static Grid Box(double size) => new Grid { Width = size, Height = size, ClipToBounds = false };

        static TextBlock Centered(TextBlock t)
        {
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.RenderTransformOrigin = new Point(0.5, 0.5);
            return t;
        }

        static void Scale(ScaleTransform sc, double from, double to, double ms, double speed, double begin = 0, IEasingFunction ease = null)
        {
            sc.BeginAnimation(ScaleTransform.ScaleXProperty, Anim(from, to, ms, speed, begin, ease));
            sc.BeginAnimation(ScaleTransform.ScaleYProperty, Anim(from, to, ms, speed, begin, ease));
        }

        static DoubleAnimationUsingKeyFrames Keys(double totalMs, double speed, double beginMs, bool linear, params (double ms, double v)[] k)
        {
            var a = new DoubleAnimationUsingKeyFrames { BeginTime = T(beginMs, speed), Duration = D(totalMs, speed) };
            foreach (var (ms, v) in k)
                a.KeyFrames.Add(linear ? new LinearDoubleKeyFrame(v, KeyTime.FromTimeSpan(T(ms, speed)))
                                       : new EasingDoubleKeyFrame(v, KeyTime.FromTimeSpan(T(ms, speed)), new SineEase()));
            return a;
        }

        // ------------------------------------------------------------
        //  Energiemodus: kleiner Tacho, die Nadel schwingt zum neuen Modus, der Abschnitt leuchtet auf
        // ------------------------------------------------------------
        static double ModeAngle(string mode) => mode == "efficiency" ? -62 : mode == "performance" ? 62 : 0;

        public static FrameworkElement PowerGauge(double size, string mode, string fromMode, Color c, double speed, ISet<string> parts)
        {
            var g = Box(size);
            double s = size, cx = s / 2, cy = s * 0.64, r = s * 0.42;
            var canvas = new Canvas { Width = s, Height = s };
            (double a0, double a1, string key)[] seg = { (-88, -34, "efficiency"), (-26, 26, "balanced"), (34, 88, "performance") };
            Path active = null;
            foreach (var (a0, a1, key) in seg)
            {
                var p = new Path
                {
                    Data = Arc(cx, cy, r, a0, a1),
                    Stroke = Ui.Br(key == mode ? c : Color.FromArgb(70, 255, 255, 255)),
                    StrokeThickness = s * 0.11, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
                };
                if (key == mode) active = p;
                canvas.Children.Add(p);
            }
            var rot = new RotateTransform(ModeAngle(mode), cx, cy);
            var needle = new Line
            {
                X1 = cx, Y1 = cy, X2 = cx, Y2 = cy - r * 0.86,
                Stroke = Ui.White, StrokeThickness = s * 0.085, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                RenderTransform = rot
            };
            var hub = new Ellipse { Width = s * 0.2, Height = s * 0.2, Fill = Ui.White };
            Canvas.SetLeft(hub, cx - s * 0.1); Canvas.SetTop(hub, cy - s * 0.1);
            canvas.Children.Add(needle); canvas.Children.Add(hub);
            g.Children.Add(canvas);
            if (Still(speed)) return g;
            return OnShow(g, () =>
            {
                if (parts.Contains("needle"))
                {
                    double from = fromMode == null || fromMode == mode ? ModeAngle(mode) - 45 : ModeAngle(fromMode);
                    rot.BeginAnimation(RotateTransform.AngleProperty, Anim(from, ModeAngle(mode), 950, speed, 120, new SpringEase { Damping = 0.42 }));
                }
                if (parts.Contains("arc") && active != null)
                {
                    // Abschnitt glimmt auf und wird kurz dicker, wenn die Nadel ankommt
                    active.BeginAnimation(UIElement.OpacityProperty, Keys(900, speed, 300, false, (0, 0.25), (350, 1), (550, 0.6), (900, 1)));
                    active.BeginAnimation(Shape.StrokeThicknessProperty, Keys(900, speed, 300, false, (0, s * 0.11), (350, s * 0.17), (900, s * 0.11)));
                }
            });
        }

        static Geometry Arc(double cx, double cy, double r, double a0, double a1)
        {
            Point P(double a) { double rad = (a - 90) * Math.PI / 180; return new Point(cx + r * Math.Cos(rad), cy + r * Math.Sin(rad)); }
            var fig = new PathFigure { StartPoint = P(a0), IsClosed = false };
            fig.Segments.Add(new ArcSegment(P(a1), new Size(r, r), 0, a1 - a0 > 180, SweepDirection.Clockwise, true));
            return new PathGeometry(new[] { fig });
        }

        // ------------------------------------------------------------
        //  Energiesparen: Blatt wächst federnd und wippt (an) bzw. welkt (aus)
        // ------------------------------------------------------------
        public static FrameworkElement Leaf(double size, bool on, Color c, double speed, ISet<string> parts)
        {
            var g = Box(size);
            // eigenes Blatt (Segoe hat kein passendes Symbol)
            var leafPath = new Path { Data = Geometry.Parse("M3,21 C3,9 10,3 21,3 C21,14 15,21 3,21 Z"), Fill = Ui.Br(c) };
            var vein = new Path
            {
                Data = Geometry.Parse("M4.5,19.5 L15,9"), Stroke = Ui.Br(Color.FromArgb(150, 0, 0, 0)), StrokeThickness = 1.6,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            };
            var leaf = new Viewbox
            {
                Width = size * 0.8, Height = size * 0.8, Child = new Canvas { Width = 24, Height = 24, Children = { leafPath, vein } },
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                RenderTransformOrigin = new Point(0.15, 0.85)   // dreht um den Stiel
            };
            var sc = new ScaleTransform(1, 1); var rt = new RotateTransform(0);
            leaf.RenderTransform = new TransformGroup { Children = { sc, rt } };
            g.Children.Add(leaf);
            if (!on) leaf.Opacity = 0.5;
            if (Still(speed) || !parts.Contains("leaf")) return g;
            return OnShow(g, () =>
            {
                if (on)
                {
                    Scale(sc, 0.15, 1, 750, speed, 0, new SpringEase { Damping = 0.45 });
                    rt.BeginAnimation(RotateTransform.AngleProperty, Keys(900, speed, 550, false, (0, 0), (220, -14), (450, 9), (680, -4), (900, 0)));
                }
                else
                {
                    rt.BeginAnimation(RotateTransform.AngleProperty, Anim(0, 22, 800, speed, 100));
                    leaf.BeginAnimation(UIElement.OpacityProperty, Anim(1, 0.5, 800, speed, 100));
                    sc.BeginAnimation(ScaleTransform.ScaleYProperty, Anim(1, 0.85, 800, speed, 100));
                }
            });
        }

        // ------------------------------------------------------------
        //  Bildschirm: rutscht mit Feder herein und leuchtet auf (verbunden) bzw. zittert und fällt hinaus (getrennt)
        // ------------------------------------------------------------
        public static FrameworkElement Monitor(double size, bool connected, Color c, double speed, ISet<string> parts)
        {
            var g = Box(size);
            var tt = new TranslateTransform();
            var glyph = Centered(Ui.Glyph("", size * 0.86, Ui.Br(c)));
            glyph.RenderTransform = tt;
            var screen = new Border
            {
                Width = size * 0.6, Height = size * 0.36, CornerRadius = new CornerRadius(1.5), Background = Ui.Br(c),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 0, size * 0.16), Opacity = 0, RenderTransform = tt
            };
            g.Children.Add(screen); g.Children.Add(glyph);
            if (Still(speed)) { if (!connected) glyph.Opacity = 0.55; return g; }
            return OnShow(g, () =>
            {
                if (connected)
                {
                    if (parts.Contains("slide"))
                    {
                        tt.BeginAnimation(TranslateTransform.XProperty, Anim(size * 0.9, 0, 750, speed, 0, new SpringEase { Damping = 0.55 }));
                        glyph.BeginAnimation(UIElement.OpacityProperty, Anim(0, 1, 250, speed));
                    }
                    if (parts.Contains("flash"))
                        screen.BeginAnimation(UIElement.OpacityProperty, Keys(700, speed, parts.Contains("slide") ? 520 : 100, false, (0, 0), (120, 0.85), (700, 0)));
                }
                else
                {
                    double begin = 0;
                    if (parts.Contains("shake"))
                    {
                        tt.BeginAnimation(TranslateTransform.XProperty, Keys(420, speed, 0, true, (0, 0), (70, -2.5), (140, 2.5), (210, -2.0), (280, 1.5), (420, 0)));
                        begin = 450;
                    }
                    if (parts.Contains("slide"))
                    {
                        tt.BeginAnimation(TranslateTransform.YProperty, Anim(0, size * 0.5, 500, speed, begin, new CubicEase { EasingMode = EasingMode.EaseIn }));
                        glyph.BeginAnimation(UIElement.OpacityProperty, Anim(1, 0, 500, speed, begin));
                    }
                    else glyph.BeginAnimation(UIElement.OpacityProperty, Anim(1, 0.55, 500, speed, begin));
                }
            });
        }

        // ------------------------------------------------------------
        //  Flugmodus: Flugzeug hebt ab (an) bzw. setzt auf (aus)
        // ------------------------------------------------------------
        public static FrameworkElement Plane(double size, bool on, Color c, double speed, ISet<string> parts)
        {
            var g = Box(size);
            var glyph = Centered(Ui.Glyph("", size * 0.82, Ui.Br(c)));
            var rt = new RotateTransform(0); var tt = new TranslateTransform();
            glyph.RenderTransform = new TransformGroup { Children = { rt, tt } };
            g.Children.Add(glyph);
            if (Still(speed)) { if (!on) glyph.Opacity = 0.6; return g; }
            return OnShow(g, () =>
            {
                var spring = new SpringEase { Damping = 0.6 };
                bool fly = parts.Contains("fly"), tilt = parts.Contains("tilt");
                if (on)
                {
                    if (fly)
                    {
                        tt.BeginAnimation(TranslateTransform.XProperty, Anim(-size * 1.1, 0, 800, speed, 0, spring));
                        tt.BeginAnimation(TranslateTransform.YProperty, Anim(size * 0.55, 0, 800, speed, 0, spring));
                    }
                    if (tilt) rt.BeginAnimation(RotateTransform.AngleProperty, Anim(-25, 0, 900, speed, 100, spring));
                }
                else
                {
                    if (fly)
                    {
                        tt.BeginAnimation(TranslateTransform.XProperty, Anim(-size * 0.8, 0, 850, speed, 0, spring));
                        tt.BeginAnimation(TranslateTransform.YProperty, Anim(-size * 0.5, 0, 850, speed, 0, new BounceEase { Bounces = 1, Bounciness = 4, EasingMode = EasingMode.EaseOut }));
                    }
                    if (tilt) rt.BeginAnimation(RotateTransform.AngleProperty, Anim(18, 0, 700, speed));
                    glyph.BeginAnimation(UIElement.OpacityProperty, Anim(1, 0.6, 400, speed, fly ? 800 : 0));
                }
            });
        }

        // ------------------------------------------------------------
        //  Bluetooth: Funkwellen breiten sich aus (an) bzw. Symbol schrumpft und wird blass (aus)
        // ------------------------------------------------------------
        public static FrameworkElement Bluetooth(double size, bool on, Color c, double speed, ISet<string> parts)
        {
            var g = Box(size);
            var glyph = Centered(Ui.Glyph("", size * 0.78, Ui.Br(c)));
            var sc = new ScaleTransform(1, 1);
            glyph.RenderTransform = sc;
            var rings = new Ellipse[2];
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i] = new Ellipse
                {
                    Width = size, Height = size, Stroke = Ui.Br(c), StrokeThickness = 1.6, Opacity = 0,
                    RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new ScaleTransform(0.4, 0.4)
                };
                g.Children.Add(rings[i]);
            }
            g.Children.Add(glyph);
            if (Still(speed)) { if (!on) glyph.Opacity = 0.55; return g; }
            return OnShow(g, () =>
            {
                if (on)
                {
                    if (parts.Contains("pop")) Scale(sc, 0.5, 1, 600, speed, 0, new SpringEase { Damping = 0.45 });
                    if (parts.Contains("waves"))
                        for (int i = 0; i < rings.Length; i++)
                        {
                            var r = rings[i]; var rs = (ScaleTransform)r.RenderTransform;
                            double begin = 150 + i * 280;
                            var grow = Anim(0.4, 1.45, 900, speed, begin); grow.RepeatBehavior = new RepeatBehavior(2);
                            rs.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
                            rs.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
                            var fade = Anim(0.9, 0, 900, speed, begin); fade.RepeatBehavior = new RepeatBehavior(2);
                            r.BeginAnimation(UIElement.OpacityProperty, fade);
                        }
                }
                else
                {
                    if (parts.Contains("pop")) Scale(sc, 1.15, 0.85, 500, speed);
                    glyph.BeginAnimation(UIElement.OpacityProperty, Anim(1, 0.5, 500, speed, 100));
                }
            });
        }

        // ------------------------------------------------------------
        //  Akku 5 %: Akku zittert alle zwei Sekunden kurz, die Füllung pulsiert
        // ------------------------------------------------------------
        public static FrameworkElement CriticalBattery(int pct, Color c, double speed, ISet<string> parts)
        {
            var b = new BatteryIcon();
            b.Set(pct, false);
            if (Still(speed)) return b;
            if (parts.Contains("pulse")) b.Pulse(c);
            if (!parts.Contains("shake")) return b;
            var tt = new TranslateTransform();
            b.RenderTransform = tt;
            var shake = Keys(2200, speed, 0, true, (0, 0), (60, -2.0), (120, 2.0), (180, -1.5), (240, 1.5), (300, 0), (2200, 0));
            shake.RepeatBehavior = RepeatBehavior.Forever;
            shake.Ambient();
            b.Loaded += (s, e) => tt.BeginAnimation(TranslateTransform.XProperty, shake);
            b.Unloaded += (s, e) => tt.BeginAnimation(TranslateTransform.XProperty, null);
            return b;
        }
    }
}
