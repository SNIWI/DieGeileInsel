using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
namespace DynamicIsland {
    public static class RoundShape
    {
        public static readonly Transform Half = Freeze(new ScaleTransform(0.5, 0.5));
        static Transform Freeze(Transform t) { return t; }

        /// <summary>Um inset nach innen gerückt; notch = oben offen, dort ist der Bildschirmrand.</summary>
        public static Geometry Outline(double w, double h, CornerRadius r, double inset, bool notch = false)
        {
            double x0 = inset, y0 = inset, x1 = w - inset, y1 = h - inset, max = System.Math.Max(0, System.Math.Min(w, h) / 2 - inset);
            double R(double v) => System.Math.Max(0, System.Math.Min(max, v - inset));
            double tl = R(r.TopLeft), tr = R(r.TopRight), br = R(r.BottomRight), bl = R(r.BottomLeft);
            var g = new WpfStream();
            using (var c = g.Open())
            {
                void To(double x, double y) => c.LineTo(new Point(x, y), true, true);
                void Arc(double x, double y, double rad, SweepDirection d) { if (rad > 0.05) c.ArcTo(new Point(x, y), new Size(rad, rad), 0, false, d, true, true); }
                if (!notch)
                {
                    c.BeginFigure(new Point(x0 + tl, y0), true, true);
                    To(x1 - tr, y0); Arc(x1, y0 + tr, tr, SweepDirection.Clockwise);
                    To(x1, y1 - br); Arc(x1 - br, y1, br, SweepDirection.Clockwise);
                    To(x0 + bl, y1); Arc(x0, y1 - bl, bl, SweepDirection.Clockwise);
                    To(x0, y0 + tl); Arc(x0 + tl, y0, tl, SweepDirection.Clockwise);
                }
                else
                {
                    c.BeginFigure(new Point(x0, 0), false, false); To(x0, y1 - bl); Arc(x0 + bl, y1, bl, SweepDirection.CounterClockwise);
                    To(x1 - br, y1); Arc(x1, y1 - br, br, SweepDirection.CounterClockwise); To(x1, 0);
                }
            }
            return g;
        }
    }
}
