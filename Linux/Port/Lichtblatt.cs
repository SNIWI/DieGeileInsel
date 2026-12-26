using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DynamicIsland
{
    /// <summary>Ein Teil einer Licht-Zeichnung: Gruppe, Weg oder Kreis. Kleine Ausgabe der Windows-Zeichnung (Effekte/Zelda/Kn.cs) für die freien Lichter.</summary>
    sealed class Kn
    {
        public readonly List<Kn> Kinder = new List<Kn>();
        public readonly Kn Eltern;
        public bool An = true;
        public double Deck = 1, Cx, Cy, Rund, Dick = 1;
        public Geometry D;
        /// <summary>Farben; null = nichts.</summary>
        public object Strich { get => strich; set => strich = value as Color?; }
        Color? strich, fuell;
        /// <summary>Leuchten rund um alles in dieser Gruppe.</summary>
        public readonly List<(Color Farbe, double Weich)> Hof = new List<(Color, double)>();
        public Kn(Kn eltern) { Eltern = eltern; eltern?.Kinder.Add(this); }
        public void StrichFarbe(Color c) => strich = c;
        public void FuellFarbe(Color c) => fuell = c;
        public void Fort() => Eltern?.Kinder.Remove(this);

        static readonly (double Breit, double Deck)[] Stufen = { (2.4, .02), (1.9, .035), (1.45, .06), (1.05, .085), (.7, .11), (.35, .13) };
        static readonly (double Breit, double Deck)[] StufenKlein = { (2.0, .05), (1.3, .10), (.75, .13), (.35, .15) };
        static IBrush Farbe(Color c, double deck) => deck <= 0 ? null : new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.FromArgb((byte)Math.Round(c.A * Math.Min(1, deck)), c.R, c.G, c.B));
        static Pen Stift(IBrush b, double w) => new Pen(b, w) { LineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };

        public void Male(WpfDrawing dc, double deck = 1)
        {
            deck *= Deck; if (!An || deck <= .004) return;
            var g = D ?? (Rund > 0 ? new EllipseGeometry(new Rect(Cx - Rund, Cy - Rund, 2 * Rund, 2 * Rund)) : null);
            double w = strich == null ? 0 : Dick;
            if (g != null && (fuell != null || w > 0))
            {
                for (var k = this; k != null; k = k.Eltern)
                    foreach (var q in k.Hof)
                        foreach (var (breit, a) in q.Weich < 3.5 ? StufenKlein : Stufen)
                        {
                            var b = Farbe(q.Farbe, deck * (fuell != null ? a : a * R.Klemm(.95 * w / q.Weich + .12)));
                            dc.DrawGeometry(fuell != null ? b : null, Stift(b, w + 2 * breit * q.Weich), g);
                        }
                dc.DrawGeometry(fuell is { } f ? Farbe(f, deck) : null, w > 0 ? Stift(Farbe(strich.Value, deck), w) : null, g);
            }
            foreach (var k in Kinder) k.Male(dc, deck);
        }
    }

    /// <summary>Eine Ebene vor oder hinter der Form, auf der ein Licht gemalt wird.</summary>
    sealed class Lichtebene : WpfCanvas
    {
        public readonly Kn Blatt = new Kn(null);
        public Lichtebene() { IsHitTestVisible = false; ClipToBounds = false; }
        protected override void OnRender(WpfDrawing dc) => Blatt.Male(dc);
    }

    /// <summary>Wo ein freies Licht läuft: Ebenen vor und hinter der Form, ihre Größe und ihr Rand.</summary>
    sealed class Scheinort
    {
        public Lichtebene Vorne, Hinten; public Func<Size> Form; public Func<double, double, Wegtafel> Rand;
        /// <summary>Kleiner Kreis: weniger und kleinere Teile.</summary>
        public bool Klein;
    }

    static partial class Schein
    {
        const double P = Math.PI;
        static double K(double v) => R.Klemm(v);
        static double M(double a, double b, double t) => a + (b - a) * t;
        static double S(double t, double von, double bis) => R.Stueck(t, von, bis);

        sealed class Blaetter { public Kn G(Kn wo) => new Kn(wo); }
        /// <summary>Gerüst eines Lichts: Ebenen, Weg und Farben.</summary>
        sealed class C
        {
            public readonly Blaetter I = new Blaetter(); public Kn Vorne, Hinten; public Wegtafel T; public bool Klein, Neu; public double St = 1, W, H; public Color A, B;
            public double U => T.Length;
            public (double X, double Y, double Dx, double Dy) Ort(double l) => T.At(l);
            /// <summary>Gruppe mit Leuchten in der Farbe f.</summary>
            public Kn G(Kn wo, Color f, double r = 4) { var g = new Kn(wo); g.Hof.Add((f, r * M(.5, 1, K(St)))); if (St > 1) g.Hof.Add((f, r * 1.6)); return g; }
            public Kn Weg(Kn wo, double dick, Color? strich = null, Color? fuell = null) { var e = new Kn(wo) { Dick = dick, An = false }; if (strich is { } s) e.StrichFarbe(s); if (fuell is { } f) e.FuellFarbe(f); return e; }
            public Kn Kreis(Kn wo, double r, Color? fuell = null, Color? strich = null, double dick = 1) { var e = Weg(wo, dick, strich, fuell); e.Rund = r; return e; }
        }
        static Color Mi(Color a, Color b, double t) { t = K(t); return Color.FromRgb((byte)Math.Round(M(a.R, b.R, t)), (byte)Math.Round(M(a.G, b.G, t)), (byte)Math.Round(M(a.B, b.B, t))); }
        static readonly Color Weiss = Colors.White;
        /// <summary>Deckkraft; ganz durchsichtig = aus der Zeichnung.</summary>
        static bool Deck(Kn e, double v) { bool an = v > .004; e.An = an; if (an) e.Deck = v; return an; }
        static void Mitte(Kn e, double x, double y) { e.Cx = x; e.Cy = y; }
        static EllipseGeometry Ei(Point m, double rx, double ry) => new EllipseGeometry(new Rect(m.X - rx, m.Y - ry, 2 * rx, 2 * ry));

        static Geometry Zug(IList<Point> p, bool zu = false)
        {
            var g = new WpfStream { FillRule = FillRule.NonZero };
            if (p.Count > 1) using (var c = g.Open()) { c.BeginFigure(p[0], zu, zu); for (int i = 1; i < p.Count; i++) c.LineTo(p[i], true, true); }
            return g;
        }
        static Geometry Strecke(double x0, double y0, double x1, double y1) => Zug(new[] { new Point(x0, y0), new Point(x1, y1) });
        /// <summary>Stück des Wegs von a bis b, um ab nach außen versetzt.</summary>
        static Geometry Stueck(Func<double, (double X, double Y, double Dx, double Dy)> ort, double a, double b, double ab = 0, int n = 0)
        {
            if (n <= 0) n = Math.Max(2, (int)Math.Ceiling(Math.Abs(b - a) / 6)); var p = new Point[n + 1]; for (int i = 0; i <= n; i++) { var q = ort(M(a, b, (double)i / n)); p[i] = new Point(q.X + q.Dy * ab, q.Y - q.Dx * ab); }
            return Zug(p);
        }
        /// <summary>Stelle auf dem Weg, die (x, y) am nächsten liegt.</summary>
        static double Bei(Wegtafel t, double x, double y) { double b = 0, d = 1e9; for (int i = 0; i < 90; i++) { double l = t.Length * i / 90; var p = t.At(l); double q = (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y); if (q < d) { d = q; b = l; } } return b; }

        static readonly Dictionary<string, (double Sek, Func<C, Action<double>> Baue)> Alle = new Dictionary<string, (double, Func<C, Action<double>>)>
        {
            ["lichtstoss"] = (2.0, Lichtstoss), ["bluetenfest"] = (2.65, Bluetenfest), ["windstoss"] = (2.1, Windstoss), ["sternschnuppe"] = (2.25, Sternschnuppe), ["wellenschlag"] = (2.6, Wellenschlag)
        };

        /// <summary>Licht starten; ende kommt genau einmal. false = kein solches Licht.</summary>
        public static bool Los(string key, Scheinort o, Color a, Color b, double tempo, double staerke, bool aufEinmal, Action ende)
        {
            if (!Alle.TryGetValue(key, out var art)) return false;
            var c = new C { Klein = o.Klein, St = staerke, A = a, B = b, Vorne = new Kn(o.Vorne.Blatt), Hinten = new Kn(o.Hinten.Blatt) };
            double grund = staerke < 1 ? .6 : 1, sek = art.Sek, bis = aufEinmal ? .72 : 1, aw = -1, ah = -1; c.Vorne.Deck = c.Hinten.Deck = grund;
            Action<double> bild = null; var uhr = Stopwatch.StartNew(); bool aus = false;
            void Fertig() { if (aus) return; aus = true; CompositionTarget.Rendering -= Bild; ende?.Invoke(); }
            void Bild(object s, EventArgs e)
            {
                try
                {
                    double p = uhr.Elapsed.TotalSeconds * Math.Max(.1, tempo) / (sek * bis);
                    if (p >= 1 || p > .05 && o.Vorne.Parent == null) { Fertig(); return; }
                    var z = o.Form(); double w = Math.Max(8, z.Width), h = Math.Max(4, z.Height);
                    c.Neu = Math.Abs(w - aw) > .3 || Math.Abs(h - ah) > .3; if (c.Neu) { aw = c.W = w; ah = c.H = h; c.T = o.Rand(w, h); }
                    bild ??= art.Baue(c); if (aufEinmal) c.Vorne.Deck = c.Hinten.Deck = grund * (1 - R.Weich(S(p, .55, 1)));
                    bild(p * sek * bis); o.Vorne.InvalidateVisual(); o.Hinten.InvalidateVisual();
                }
                catch (Exception ex) { Program.Log(ex); Fertig(); }
            }
            CompositionTarget.Rendering += Bild;
            return true;
        }
    }
}
