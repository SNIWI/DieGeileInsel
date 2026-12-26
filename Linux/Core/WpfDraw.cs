global using DependencyProperty = Avalonia.AvaloniaProperty;

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DynamicIsland
{
    // =====================================================================
    //  Selbst gezeichnete Flächen wie unter WPF: OnRender mit Push/Pop und Wege mit denselben Befehlen.
    //  So bleiben Ringe, Lichter und Jahreszeiten im Port derselbe Code wie unter Windows.
    // =====================================================================

    /// <summary>Fläche, die sich mit OnRender selbst malt.</summary>
    public abstract class WpfCanvas : Control
    {
        protected abstract void OnRender(WpfDrawing dc);
        public sealed override void Render(DrawingContext context)
        {
            var dc = new WpfDrawing(context);
            try { OnRender(dc); }
            catch (Exception ex) { Program.Log(ex); }
            finally { dc.PopAll(); }
        }
    }

    /// <summary>DrawingContext mit den Befehlen aus WPF (PushTransform, PushOpacity, Pop …).</summary>
    public sealed class WpfDrawing
    {
        readonly DrawingContext dc;
        readonly Stack<DrawingContext.PushedState> stack = new Stack<DrawingContext.PushedState>();
        public WpfDrawing(DrawingContext dc) { this.dc = dc; }

        public void PushTransform(Transform t) => stack.Push(dc.PushTransform(t?.Value ?? Matrix.Identity));
        public void PushOpacity(double o) => stack.Push(dc.PushOpacity(Math.Max(0, Math.Min(1, o))));
        public void PushClip(Geometry g) => stack.Push(dc.PushGeometryClip(g));
        public void Pop() { if (stack.Count > 0) stack.Pop().Dispose(); }
        internal void PopAll() { while (stack.Count > 0) stack.Pop().Dispose(); }

        public void DrawGeometry(IBrush b, IPen p, Geometry g) { if (g != null) dc.DrawGeometry(b, p, g); }
        public void DrawEllipse(IBrush b, IPen p, Point c, double rx, double ry) => dc.DrawEllipse(b, p, c, rx, ry);
        public void DrawLine(IPen p, Point a, Point b) => dc.DrawLine(p, a, b);
        public void DrawRectangle(IBrush b, IPen p, Rect r) => dc.DrawRectangle(b, p, r);
        public void DrawRoundedRectangle(IBrush b, IPen p, Rect r, double rx, double ry) => dc.DrawRectangle(b, p, r, rx, ry);
    }

    /// <summary>StreamGeometry mit der Schreibweise von WPF: Ob eine Figur geschlossen ist, steht schon beim Anfang fest.</summary>
    public sealed class WpfStream
    {
        readonly StreamGeometry g = new StreamGeometry();
        public FillRule FillRule { get; set; } = FillRule.EvenOdd;
        public Pencil Open() => new Pencil(g.Open(), FillRule);
        public void Freeze() { }
        public static implicit operator Geometry(WpfStream s) => s?.g;

        public sealed class Pencil : IDisposable
        {
            readonly StreamGeometryContext c;
            bool open, close;
            internal Pencil(StreamGeometryContext c, FillRule rule) { this.c = c; c.SetFillRule(rule); }
            void End() { if (open) c.EndFigure(close); open = false; }
            public void BeginFigure(Point p, bool filled, bool closed) { End(); c.BeginFigure(p, filled); open = true; close = closed; }
            public void LineTo(Point p, bool stroked, bool smooth) => c.LineTo(p);
            public void BezierTo(Point a, Point b, Point p, bool stroked, bool smooth) => c.CubicBezierTo(a, b, p);
            public void QuadraticBezierTo(Point a, Point p, bool stroked, bool smooth) => c.QuadraticBezierTo(a, p);
            public void ArcTo(Point p, Size s, double angle, bool large, SweepDirection d, bool stroked, bool smooth) => c.ArcTo(p, s, angle, large, d);
            public void Dispose() { End(); c.Dispose(); }
        }
    }

    public static class WpfRects
    {
        public static Rect Offset(Rect r, double x, double y) => r.Translate(new Vector(x, y));
        public static Rect Inflate(Rect r, double x, double y) => r.Inflate(new Thickness(x, y));
        public static bool Contains(this Rect r, double x, double y) => r.Contains(new Point(x, y));
    }
}
