using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Was die Island oder ein Kreis gerade trägt: Zelda-Layout, Welt, Dark Mode und eigene Leuchtfarben. Gezeichnet wird es in Effekte/Zelda/.</summary>
    public sealed class GameLook
    {
        public readonly GameStyle Style;
        public readonly bool Dark;
        public readonly GameWorld World;
        /// <summary>Die zwei Leuchtfarben, die gelten: eigene (nur im Dark Mode), sonst die der Welt.</summary>
        public readonly Color A, B;
        /// <summary>Eigene Leuchtfarben („#RRGGBB“), null = die der Welt.</summary>
        public readonly string InkA, InkB;

        /// <summary>Serie „Zelda Pro“, soweit es das Spiel darin gibt.</summary>
        public readonly bool Pro;

        public GameLook(GameStyle style, bool dark, GameWorld world = null, string inkA = null, string inkB = null, bool pro = false)
        {
            Style = style; Dark = dark; World = world; Pro = pro && style.Pro;
            A = (Color)ColorConverter.ConvertFromString(world?.A ?? style.A);
            B = (Color)ColorConverter.ConvertFromString(world?.B ?? style.B);
            if (!dark) return;
            if (CatStyle.TryColor(inkA ?? "", out var a) && a != A) { A = a; InkA = Hex(a); }
            if (CatStyle.TryColor(inkB ?? "", out var b) && b != B) { B = b; InkB = Hex(b); }
        }
        static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        /// <summary>Spiel, Pro, Dark Mode und eigene Farben: Ändert sich davon etwas, wird neu gebaut. Die Welt wechselt weich.</summary>
        public string Build => Style.Key + (Dark ? "+dark" : "") + (Pro ? "+pro" : "") + InkA + "/" + InkB;
        public string Key => Build + "|" + World?.Key;
    }

    /// <summary>Umriss einer Form mit eigenen Eckradien (Kreise mit eigenen Farben).</summary>
    public static class RoundShape
    {
        public static readonly Transform Half = Freeze(new ScaleTransform(0.5, 0.5));
        static Transform Freeze(Transform t) { t.Freeze(); return t; }

        /// <summary>Um inset nach innen gerückt; notch = oben offen, dort ist der Bildschirmrand.</summary>
        public static Geometry Outline(double w, double h, CornerRadius r, double inset, bool notch = false)
        {
            double x0 = inset, y0 = inset, x1 = w - inset, y1 = h - inset, max = System.Math.Max(0, System.Math.Min(w, h) / 2 - inset);
            double R(double v) => System.Math.Max(0, System.Math.Min(max, v - inset));
            double tl = R(r.TopLeft), tr = R(r.TopRight), br = R(r.BottomRight), bl = R(r.BottomLeft);
            var g = new StreamGeometry();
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
                    c.BeginFigure(new Point(x0, 0), false, false); To(x0, y1 - bl); Arc(x0 + bl, y1, bl, SweepDirection.Counterclockwise);
                    To(x1 - br, y1); Arc(x1, y1 - br, br, SweepDirection.Counterclockwise); To(x1, 0);
                }
            }
            g.Freeze();
            return g;
        }
    }
}
