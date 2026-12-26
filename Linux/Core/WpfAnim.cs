using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace DynamicIsland
{
    // =====================================================================
    //  Nachbildung der WPF-Animationen (DoubleAnimation, Schlüsselbilder, Kurven, BeginAnimation)
    //  auf Avalonia. So laufen die Animationen der Windows-Version mit denselben Zeiten und Kurven.
    //  Verhalten wie WPF: je Ziel und Eigenschaft eine Animation; eine neue übernimmt ab dem aktuellen Wert;
    //  BeginAnimation(p, null) stellt den Grundwert wieder her; FillBehavior.Stop springt am Ende zurück.
    // =====================================================================

    public interface IEasingFunction { double Ease(double normalizedTime); }

    public enum EasingMode { EaseIn, EaseOut, EaseInOut }
    public enum FillBehavior { HoldEnd, Stop }

    public abstract class EasingFunctionBase : IEasingFunction
    {
        public EasingMode EasingMode { get; set; } = EasingMode.EaseOut;
        protected abstract double EaseInCore(double t);

        public double Ease(double t)
        {
            t = Math.Clamp(t, 0, 1);
            return EasingMode switch
            {
                EasingMode.EaseIn => EaseInCore(t),
                EasingMode.EaseOut => 1 - EaseInCore(1 - t),
                _ => t < 0.5 ? EaseInCore(t * 2) / 2 : (1 - EaseInCore((1 - t) * 2)) / 2 + 0.5,
            };
        }
    }

    public sealed class CubicEase : EasingFunctionBase { protected override double EaseInCore(double t) => t * t * t; }
    public sealed class QuadraticEase : EasingFunctionBase { protected override double EaseInCore(double t) => t * t; }
    public sealed class QuarticEase : EasingFunctionBase { protected override double EaseInCore(double t) => t * t * t * t; }
    public sealed class QuinticEase : EasingFunctionBase { protected override double EaseInCore(double t) => t * t * t * t * t; }
    public sealed class SineEase : EasingFunctionBase { protected override double EaseInCore(double t) => 1 - Math.Sin(Math.PI / 2 * (1 - t)); }
    public sealed class CircleEase : EasingFunctionBase { protected override double EaseInCore(double t) => 1 - Math.Sqrt(1 - t * t); }

    public sealed class PowerEase : EasingFunctionBase
    {
        public double Power { get; set; } = 2;
        protected override double EaseInCore(double t) => Math.Pow(t, Math.Max(0, Power));
    }

    public sealed class ExponentialEase : EasingFunctionBase
    {
        public double Exponent { get; set; } = 2;
        protected override double EaseInCore(double t) => Math.Abs(Exponent) < 1e-6 ? t : (Math.Exp(Exponent * t) - 1) / (Math.Exp(Exponent) - 1);
    }

    public sealed class BackEase : EasingFunctionBase
    {
        public double Amplitude { get; set; } = 1;
        protected override double EaseInCore(double t) => Math.Pow(t, 3) - t * Math.Max(0, Amplitude) * Math.Sin(Math.PI * t);
    }

    /// <summary>Wie WPF-BounceEase: springt ein paarmal auf und ab.</summary>
    public sealed class BounceEase : EasingFunctionBase
    {
        public int Bounces { get; set; } = 3;
        public double Bounciness { get; set; } = 2;
        protected override double EaseInCore(double t)
        {
            double bounces = Math.Max(0, Bounces), b = Bounciness <= 1.0 ? 1.001 : Bounciness;
            double pow = Math.Pow(b, bounces), omb = 1 - b;
            double sum = (1 - pow) / omb + pow * 0.5, unit = t * sum;
            double start = Math.Floor(Math.Log(-unit * omb + 1, b)), end = start + 1;
            double t0 = (1 - Math.Pow(b, start)) / (omb * sum), t1 = (1 - Math.Pow(b, end)) / (omb * sum);
            double mid = (t0 + t1) * 0.5, rel = t - mid, r = mid - t0;
            double amp = Math.Pow(1 / b, bounces - start);
            return (-amp / (r * r)) * (rel - r) * (rel + r);
        }
    }

    public sealed class ElasticEase : EasingFunctionBase
    {
        public int Oscillations { get; set; } = 3;
        public double Springiness { get; set; } = 3;
        protected override double EaseInCore(double t)
        {
            double o = Math.Max(0, Oscillations), s = Math.Max(0, Springiness);
            double exp = Math.Abs(s) < 1e-6 ? t : (Math.Exp(s * t) - 1) / (Math.Exp(s) - 1);
            return exp * Math.Sin((Math.PI * 2 * o + Math.PI / 2) * t);
        }
    }

    /// <summary>Apple-Feder (gleich wie in Ui.cs der Windows-Version).</summary>
    public sealed class SpringEase : IEasingFunction
    {
        public double Damping { get; set; } = 0.8;

        public double Ease(double t)
        {
            if (t >= 1) return 1;
            if (t <= 0) return 0;
            if (Ui.ReduceMotion) return 1 - Math.Pow(1 - t, 3);
            double z = Math.Max(0.3, Math.Min(1.0, Damping));
            double w = 7.5 / z;
            if (z >= 0.999) return 1 - Math.Exp(-w * t) * (1 + w * t);
            double wd = w * Math.Sqrt(1 - z * z);
            return 1 - Math.Exp(-z * w * t) * (Math.Cos(wd * t) + z * w / wd * Math.Sin(wd * t));
        }
    }

    public readonly struct Duration
    {
        public readonly TimeSpan TimeSpan;
        public readonly bool HasTimeSpan;
        public Duration(TimeSpan t) { TimeSpan = t; HasTimeSpan = true; }
        public static implicit operator Duration(TimeSpan t) => new Duration(t);
        public static Duration Automatic => default;
    }

    public readonly struct RepeatBehavior
    {
        public readonly double Count;     // 0 = einmal, ∞ = endlos
        public RepeatBehavior(double count) { Count = count; }
        public static RepeatBehavior Forever => new RepeatBehavior(double.PositiveInfinity);
        public bool IsForever => double.IsPositiveInfinity(Count);
    }

    public readonly struct KeyTime
    {
        public readonly TimeSpan? Time;
        public readonly double? Percent;
        KeyTime(TimeSpan? t, double? p) { Time = t; Percent = p; }
        public static KeyTime FromTimeSpan(TimeSpan t) => new KeyTime(t, null);
        public static KeyTime FromPercent(double p) => new KeyTime(null, p);
        public static implicit operator KeyTime(TimeSpan t) => FromTimeSpan(t);
        public double Ms(double totalMs) => Time.HasValue ? Time.Value.TotalMilliseconds : (Percent ?? 0) * totalMs;
    }

    // ---------------------------------------------------------------- Zeitlinien

    public abstract class AnimationTimeline
    {
        public TimeSpan? BeginTime { get; set; } = TimeSpan.Zero;
        public Duration Duration { get; set; }
        public bool AutoReverse { get; set; }
        public RepeatBehavior RepeatBehavior { get; set; }
        public FillBehavior FillBehavior { get; set; } = FillBehavior.HoldEnd;
        public double SpeedRatio { get; set; } = 1;
        /// <summary>Höchstens so viele Bilder pro Sekunde (0 = so oft wie möglich); Endlos-Animationen drosseln.</summary>
        public int MaxFps { get; set; }
        public event EventHandler Completed;

        internal virtual double NaturalMs => 1000;
        internal double DurationMs => Duration.HasTimeSpan ? Duration.TimeSpan.TotalMilliseconds : NaturalMs;
        /// <summary>Wert zur Zeit (ms in der aktuellen Runde) bei Ausgangswert 'from'.</summary>
        internal abstract object Value(double ms, object from);
        internal void RaiseCompleted() => Completed?.Invoke(this, EventArgs.Empty);
    }

    public sealed class DoubleAnimation : AnimationTimeline
    {
        public double? From { get; set; }
        public double? To { get; set; }
        public double? By { get; set; }
        public IEasingFunction EasingFunction { get; set; }

        public DoubleAnimation() { }
        public DoubleAnimation(double to, Duration d) { To = to; Duration = d; }
        public DoubleAnimation(double to, Duration d, FillBehavior f) { To = to; Duration = d; FillBehavior = f; }
        public DoubleAnimation(double from, double to, Duration d) { From = from; To = to; Duration = d; }
        public DoubleAnimation(double from, double to, Duration d, FillBehavior f) { From = from; To = to; Duration = d; FillBehavior = f; }

        internal override object Value(double ms, object from)
        {
            double f = From ?? (from is double d ? d : 0);
            double t = To ?? (By.HasValue ? f + By.Value : (from is double d2 ? d2 : 0));
            double p = DurationMs <= 0 ? 1 : Math.Clamp(ms / DurationMs, 0, 1);
            if (EasingFunction != null) p = EasingFunction.Ease(p);
            return f + (t - f) * p;
        }
    }

    public sealed class ColorAnimation : AnimationTimeline
    {
        public Color? From { get; set; }
        public Color? To { get; set; }
        public IEasingFunction EasingFunction { get; set; }

        public ColorAnimation() { }
        public ColorAnimation(Color to, Duration d) { To = to; Duration = d; }
        public ColorAnimation(Color from, Color to, Duration d) { From = from; To = to; Duration = d; }

        internal override object Value(double ms, object from)
        {
            var f = From ?? (from is Color c ? c : Colors.Transparent);
            var t = To ?? f;
            double p = DurationMs <= 0 ? 1 : Math.Clamp(ms / DurationMs, 0, 1);
            if (EasingFunction != null) p = EasingFunction.Ease(p);
            return Lerp.Color(f, t, p);
        }
    }

    public sealed class ThicknessAnimation : AnimationTimeline
    {
        public Thickness? From { get; set; }
        public Thickness? To { get; set; }
        public IEasingFunction EasingFunction { get; set; }

        public ThicknessAnimation() { }
        public ThicknessAnimation(Thickness to, Duration d) { To = to; Duration = d; }
        public ThicknessAnimation(Thickness from, Thickness to, Duration d) { From = from; To = to; Duration = d; }

        internal override object Value(double ms, object from)
        {
            var f = From ?? (from is Thickness th ? th : default);
            var t = To ?? f;
            double p = DurationMs <= 0 ? 1 : Math.Clamp(ms / DurationMs, 0, 1);
            if (EasingFunction != null) p = EasingFunction.Ease(p);
            return Lerp.Thickness(f, t, p);
        }
    }

    static class Lerp
    {
        public static double D(double a, double b, double p) => a + (b - a) * p;
        public static Color Color(Color a, Color b, double p) => Avalonia.Media.Color.FromArgb(
            (byte)Math.Clamp(Math.Round(D(a.A, b.A, p)), 0, 255), (byte)Math.Clamp(Math.Round(D(a.R, b.R, p)), 0, 255),
            (byte)Math.Clamp(Math.Round(D(a.G, b.G, p)), 0, 255), (byte)Math.Clamp(Math.Round(D(a.B, b.B, p)), 0, 255));
        public static Thickness Thickness(Thickness a, Thickness b, double p) =>
            new(D(a.Left, b.Left, p), D(a.Top, b.Top, p), D(a.Right, b.Right, p), D(a.Bottom, b.Bottom, p));
    }

    // ---------------------------------------------------------------- Schlüsselbilder

    public abstract class KeyFrame<T>
    {
        public T Value { get; set; }
        public KeyTime KeyTime { get; set; }
        /// <summary>Wert zwischen dem vorigen Schlüsselbild (p = 0) und diesem (p = 1).</summary>
        internal abstract T Interpolate(T from, double p);
    }

    public abstract class DoubleKeyFrame : KeyFrame<double> { }
    public sealed class LinearDoubleKeyFrame : DoubleKeyFrame
    {
        public LinearDoubleKeyFrame() { }
        public LinearDoubleKeyFrame(double v, KeyTime k) { Value = v; KeyTime = k; }
        internal override double Interpolate(double from, double p) => Lerp.D(from, Value, p);
    }
    public sealed class DiscreteDoubleKeyFrame : DoubleKeyFrame
    {
        public DiscreteDoubleKeyFrame() { }
        public DiscreteDoubleKeyFrame(double v, KeyTime k) { Value = v; KeyTime = k; }
        internal override double Interpolate(double from, double p) => p < 1 ? from : Value;
    }
    public sealed class EasingDoubleKeyFrame : DoubleKeyFrame
    {
        public IEasingFunction EasingFunction { get; set; }
        public EasingDoubleKeyFrame() { }
        public EasingDoubleKeyFrame(double v, KeyTime k) { Value = v; KeyTime = k; }
        public EasingDoubleKeyFrame(double v, KeyTime k, IEasingFunction e) { Value = v; KeyTime = k; EasingFunction = e; }
        internal override double Interpolate(double from, double p) => Lerp.D(from, Value, EasingFunction?.Ease(p) ?? p);
    }

    public abstract class ColorKeyFrame : KeyFrame<Color> { }
    public sealed class LinearColorKeyFrame : ColorKeyFrame
    {
        public LinearColorKeyFrame() { }
        public LinearColorKeyFrame(Color v, KeyTime k) { Value = v; KeyTime = k; }
        internal override Color Interpolate(Color from, double p) => Lerp.Color(from, Value, p);
    }
    public sealed class DiscreteColorKeyFrame : ColorKeyFrame
    {
        public DiscreteColorKeyFrame() { }
        public DiscreteColorKeyFrame(Color v, KeyTime k) { Value = v; KeyTime = k; }
        internal override Color Interpolate(Color from, double p) => p < 1 ? from : Value;
    }
    public sealed class EasingColorKeyFrame : ColorKeyFrame
    {
        public IEasingFunction EasingFunction { get; set; }
        public EasingColorKeyFrame() { }
        public EasingColorKeyFrame(Color v, KeyTime k) { Value = v; KeyTime = k; }
        public EasingColorKeyFrame(Color v, KeyTime k, IEasingFunction e) { Value = v; KeyTime = k; EasingFunction = e; }
        internal override Color Interpolate(Color from, double p) => Lerp.Color(from, Value, EasingFunction?.Ease(p) ?? p);
    }

    public abstract class ThicknessKeyFrame : KeyFrame<Thickness> { }
    public sealed class LinearThicknessKeyFrame : ThicknessKeyFrame
    {
        public LinearThicknessKeyFrame() { }
        public LinearThicknessKeyFrame(Thickness v, KeyTime k) { Value = v; KeyTime = k; }
        internal override Thickness Interpolate(Thickness from, double p) => Lerp.Thickness(from, Value, p);
    }
    public sealed class DiscreteThicknessKeyFrame : ThicknessKeyFrame
    {
        public DiscreteThicknessKeyFrame() { }
        public DiscreteThicknessKeyFrame(Thickness v, KeyTime k) { Value = v; KeyTime = k; }
        internal override Thickness Interpolate(Thickness from, double p) => p < 1 ? from : Value;
    }
    public sealed class EasingThicknessKeyFrame : ThicknessKeyFrame
    {
        public IEasingFunction EasingFunction { get; set; }
        public EasingThicknessKeyFrame() { }
        public EasingThicknessKeyFrame(Thickness v, KeyTime k) { Value = v; KeyTime = k; }
        public EasingThicknessKeyFrame(Thickness v, KeyTime k, IEasingFunction e) { Value = v; KeyTime = k; EasingFunction = e; }
        internal override Thickness Interpolate(Thickness from, double p) => Lerp.Thickness(from, Value, EasingFunction?.Ease(p) ?? p);
    }

    public abstract class KeyFrameAnimation<T, TFrame> : AnimationTimeline where TFrame : KeyFrame<T>
    {
        public List<TFrame> KeyFrames { get; } = new();

        internal override double NaturalMs
        {
            get
            {
                double max = 0;
                foreach (var k in KeyFrames) if (k.KeyTime.Time.HasValue) max = Math.Max(max, k.KeyTime.Time.Value.TotalMilliseconds);
                return max > 0 ? max : 1000;
            }
        }

        internal override object Value(double ms, object from)
        {
            if (KeyFrames.Count == 0) return from;
            double total = DurationMs;
            T prev = from is T f ? f : default;
            double prevMs = 0;
            foreach (var k in KeyFrames.OrderBy(k => k.KeyTime.Ms(total)))
            {
                double at = k.KeyTime.Ms(total);
                if (ms < at)
                {
                    double p = at - prevMs <= 0 ? 1 : (ms - prevMs) / (at - prevMs);
                    return k.Interpolate(prev, Math.Clamp(p, 0, 1));
                }
                prev = k.Value;
                prevMs = at;
            }
            return prev;
        }
    }

    public sealed class DoubleAnimationUsingKeyFrames : KeyFrameAnimation<double, DoubleKeyFrame> { }
    public sealed class ColorAnimationUsingKeyFrames : KeyFrameAnimation<Color, ColorKeyFrame> { }
    public sealed class ThicknessAnimationUsingKeyFrames : KeyFrameAnimation<Thickness, ThicknessKeyFrame> { }

    // ---------------------------------------------------------------- Uhr

    public static class WpfAnimation
    {
        sealed class Base { public object Value, LastSet; public bool Has; }

        sealed class Clock
        {
            public AvaloniaObject Target;
            public AvaloniaProperty Prop;
            public AnimationTimeline Tl;
            public object From;
            public double StartMs, DelayMs;
            public double LastMs = double.NegativeInfinity;
        }

        static readonly ConditionalWeakTable<AvaloniaObject, Dictionary<AvaloniaProperty, Base>> bases = new();
        static readonly Dictionary<(AvaloniaObject, AvaloniaProperty), Clock> clocks = new();
        static readonly Stopwatch sw = Stopwatch.StartNew();
        static DispatcherTimer timer;

        static Base BaseOf(AvaloniaObject o, AvaloniaProperty p)
        {
            var d = bases.GetOrCreateValue(o);
            if (!d.TryGetValue(p, out var b)) d[p] = b = new Base();
            return b;
        }

        static object Current(AvaloniaObject o, AvaloniaProperty p)
        {
            var v = o.GetValue(p);
            if (v is double d && double.IsNaN(d) && o is Layoutable l)
            {
                if (p == Layoutable.WidthProperty) return l.Bounds.Width;
                if (p == Layoutable.HeightProperty) return l.Bounds.Height;
            }
            return v;
        }

        static void Set(Clock c, object v)
        {
            try { c.Target.SetValue(c.Prop, v); BaseOf(c.Target, c.Prop).LastSet = v; }
            catch (Exception ex) { Program.Log(ex); }
        }

        public static void Begin(AvaloniaObject target, AvaloniaProperty prop, AnimationTimeline tl)
        {
            if (target == null || prop == null) return;
            var key = (target, prop);
            var b = BaseOf(target, prop);
            var cur = target.GetValue(prop);
            clocks.Remove(key);

            if (tl == null)
            {
                // wie WPF: Animation entfernen, Grundwert zeigen (außer der Code hat inzwischen selbst etwas gesetzt)
                if (b.Has)
                {
                    var restore = Equals(cur, b.LastSet) ? b.Value : cur;
                    try { target.SetValue(prop, restore); } catch { }
                    b.Has = false;
                }
                return;
            }

            if (!b.Has || !Equals(cur, b.LastSet)) { b.Value = cur; b.Has = true; }
            b.LastSet = cur;

            var c = new Clock
            {
                Target = target, Prop = prop, Tl = tl, From = Current(target, prop),
                StartMs = sw.Elapsed.TotalMilliseconds, DelayMs = (tl.BeginTime ?? TimeSpan.Zero).TotalMilliseconds,
            };
            clocks[key] = c;
            if (timer == null)
            {
                timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
                timer.Tick += (s, e) => Tick();
            }
            if (!timer.IsEnabled) timer.Start();
            if (c.DelayMs <= 0) Step(c, sw.Elapsed.TotalMilliseconds, out _);
        }

        /// <summary>Was gerade läuft (Test-Route „last“).</summary>
        public static string Running() => string.Join("\n", clocks.Values.Select(c => $"{c.Target.GetType().Name}.{c.Prop.Name} fps={c.Tl.MaxFps} immer={c.Tl.RepeatBehavior.IsForever}"));

        static readonly List<Clock> finished = new();

        static void Tick()
        {
            double now = sw.Elapsed.TotalMilliseconds;
            finished.Clear();
            foreach (var c in clocks.Values.ToList())
            {
                Step(c, now, out bool done);
                if (done) finished.Add(c);
            }
            foreach (var c in finished)
            {
                var key = (c.Target, c.Prop);
                if (clocks.TryGetValue(key, out var cur) && cur == c) clocks.Remove(key);
                if (c.Tl.FillBehavior == FillBehavior.Stop)
                {
                    var b = BaseOf(c.Target, c.Prop);
                    if (b.Has) { try { c.Target.SetValue(c.Prop, b.Value); } catch { } b.Has = false; }
                }
                try { c.Tl.RaiseCompleted(); } catch (Exception ex) { Program.Log(ex); }
            }
            if (clocks.Count == 0) timer?.Stop();
        }

        static void Step(Clock c, double now, out bool done)
        {
            done = false;
            double el = (now - c.StartMs - c.DelayMs) * Math.Max(0.0001, c.Tl.SpeedRatio);
            if (el < 0) return;
            if (c.Tl.MaxFps > 0 && now - c.LastMs < 1000.0 / c.Tl.MaxFps) return;   // gedrosselt (Ambient)
            c.LastMs = now;
            double d = Math.Max(1, c.Tl.DurationMs);
            double cycle = c.Tl.AutoReverse ? 2 * d : d;
            double rounds = c.Tl.RepeatBehavior.IsForever ? double.PositiveInfinity : Math.Max(1, c.Tl.RepeatBehavior.Count);
            double total = cycle * rounds;
            double t = el;
            if (t >= total) { done = true; t = c.Tl.AutoReverse ? 0 : d; }
            else
            {
                t %= cycle;
                if (c.Tl.AutoReverse && t > d) t = 2 * d - t;
            }
            Set(c, c.Tl.Value(t, c.From));
        }
    }

    public static class WpfAnimationExtensions
    {
        public static void BeginAnimation(this AvaloniaObject target, AvaloniaProperty prop, AnimationTimeline tl) =>
            WpfAnimation.Begin(target, prop, tl);
    }
}
