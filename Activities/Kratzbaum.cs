using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace DynamicIsland
{
    /// <summary>
    /// Hoher Kratzbaum (64 × 112) für die Seite der großen Island: Holz wie immer, in den Farben eines Spiels oder als eigener Baum zu einem Zelda-Layout.
    /// Sitzplätze und Maße sind bei allen gleich, nur das Aussehen wechselt. Die Katzen selbst bleiben, wie sie sind.
    /// </summary>
    public sealed class CatTower : Canvas
    {
        /// <summary>Plätze für bis zu 4 Katzen (Größe 26): oben, Boden rechts, Mitte links, Boden links.</summary>
        public static readonly Point[] Spots = { new Point(19, -4), new Point(37, 80), new Point(2, 38), new Point(1, 80) };

        /// <param name="look">Ergebnis von PlainStyles.TreeOf: „“, „wild“, „himmel“, „zwie“, „s-wild“, „s-himmel“ oder „color:…“.</param>
        public CatTower(string look = "")
        {
            Width = 64;
            Height = 112;
            IsHitTestVisible = false;
            switch (look)
            {
                case "wild": Wild(); break;
                case "himmel": Sky(); break;
                case "zwie": Twilight(); break;
                case "s-wild": StepShrine(); break;
                case "s-himmel": ArchShrine(); break;
                default: Wood(look != null && look.StartsWith("color:") ? PlainStyles.Of(look.Substring(6)) : null); break;
            }
        }

        // ---------------- Zeichnen ----------------
        /// <summary>Alles, was sich nicht bewegt, in einem Bild. Es wird je Aussehen nur einmal gezeichnet.</summary>
        sealed class Still : FrameworkElement
        {
            readonly Drawing art;
            public Still(Drawing art) { this.art = art; }
            protected override void OnRender(DrawingContext dc) => dc.DrawDrawing(art);
        }
        static readonly Dictionary<string, Drawing> stills = new Dictionary<string, Drawing>();
        void Fixed(string key, Action<Pencil> draw)
        {
            if (!stills.TryGetValue(key, out var art))
            {
                var g = new DrawingGroup();
                using (var dc = g.Open()) draw(new Pencil(dc));
                g.Freeze();
                stills[key] = art = g;
            }
            Children.Add(new Still(art));
        }

        readonly struct Pencil
        {
            readonly DrawingContext dc;
            public Pencil(DrawingContext dc) { this.dc = dc; }
            /// <summary>Linie oder Fläche aus Pfaddaten; fill null = nur Linie, line null = nur Fläche.</summary>
            public void P(string d, string line, double width = 0.8, string fill = null) => dc.DrawGeometry(Ink(fill), Stroke(line, width), Geometry.Parse(d));
            public void R(double x, double y, double w, double h, double r, string fill, string line = null, double width = 0.8) => dc.DrawRoundedRectangle(Ink(fill), Stroke(line, width), new Rect(x, y, w, h), r, r);
            public void C(double x, double y, double r, string fill, string line = null, double width = 0.8) => dc.DrawEllipse(Ink(fill), Stroke(line, width), new Point(x, y), r, r);
            static Pen Stroke(string c, double w) { if (c == null) return null; var p = new Pen(Ink(c), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }
        }
        static Brush Ink(string hex) => hex == null ? null : Ui.Br((Color)ColorConverter.ConvertFromString(hex));
        static string N(double v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        static string Leaf(double x, double y, double h, bool right) => $"M{N(x)},{N(y)} q{(right ? "1.4" : "-1.4")},{N(-h * .6)} {(right ? "2.4" : "-2.2")},{N(-h)} M{N(x + 1.2)},{N(y)} q0,{N(-h * .6)} .4,{N(-h * 1.15)}";
        static void Grass(Pencil p, double y, string a, string b, params double[] at) { for (int i = 0; i + 1 < at.Length; i += 2) p.P(Leaf(at[i], y, at[i + 1], i % 4 == 2), i % 4 == 2 ? b : a, .9); }

        /// <summary>Kleines bewegtes Teil aus Pfaddaten.</summary>
        Path Part(string d, string line, double width, string fill = null, Canvas on = null)
        {
            var e = new Path { Data = Geometry.Parse(d), Stroke = Ink(line), StrokeThickness = width, Fill = Ink(fill), StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
            (on ?? this).Children.Add(e);
            return e;
        }

        static void Loop(IAnimatable on, DependencyProperty what, double from, double to, double secs, double wait = 0)
        {
            if (Ui.ReduceMotion) return;
            on.BeginAnimation(what, new DoubleAnimation(from, to, TimeSpan.FromSeconds(secs))
            {
                AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromSeconds(-wait),
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            }.Ambient());
        }

        /// <summary>Spielzeug an der Schnur, schwingt wie immer um denselben Punkt.</summary>
        void Toy(string cord, Action<Canvas> draw)
        {
            var toy = new Canvas();
            var swing = new RotateTransform(0, 54, 28);
            toy.RenderTransform = swing;
            Part("M54,28 V40", cord, .8, null, toy);
            draw(toy);
            Children.Add(toy);
            Loop(swing, RotateTransform.AngleProperty, -14, 14, 1.7);
        }
        static void Glow(Canvas on, double x, double y, double r, string color, double alpha)
        {
            var e = new Ellipse { Width = 2 * r, Height = 2 * r, Fill = Ink(color), Opacity = alpha };
            SetLeft(e, x - r); SetTop(e, y - r); on.Children.Add(e);
        }

        // ---------------- Holz, auch in den Farben eines Spiels ----------------
        void Wood(PlainPalette p)
        {
            // Bretter, Kante, Sisal, Wicklung, Plüsch, Plüschkante, Ball
            string[] c = p == null
                ? new[] { "#B88B5E", "#8A623E", "#D9C29A", "#B0956A", "#E9DCC6", "#C4B49A", $"#{Ui.Pink.R:X2}{Ui.Pink.G:X2}{Ui.Pink.B:X2}" }
                : new[] { p.CardHover, p.Rim, Mix(p.A, "#FFFFFF", .72), Mix(p.A, "#7A8288", .62), p.A, Mix(p.A, "#000000", .32), p.B };
            Fixed("wood|" + p?.Key, q =>
            {
                q.R(2, 106, 60, 6, 3, c[0], c[1]);
                q.R(27.5, 22, 9, 84, 0, c[2], c[3], .6);
                for (double y = 30; y < 106; y += 2.8) q.P($"M27.8,{N(y)} L36.2,{N(y + .9)}", c[3], .6);
                q.R(0, 64, 30, 6, 3, c[4], c[5]);
                q.R(6, 22, 52, 6, 3, c[4], c[5]);
            });
            Toy("#8CFFFFFF", t => Glow(t, 54, 43, 3.5, c[6], 1));
        }
        static string Mix(string a, string b, double t)
        {
            Color x = (Color)ColorConverter.ConvertFromString(a), y = (Color)ColorConverter.ConvertFromString(b);
            byte M(byte u, byte v) => (byte)Math.Round(u + (v - u) * t);
            return $"#{M(x.R, y.R):X2}{M(x.G, y.G):X2}{M(x.B, y.B):X2}";
        }

        // ---------------- Breath of the Wild: Aussichtsturm auf einem alten Stein ----------------
        void Wild()
        {
            Fixed("wild", q =>
            {
                q.P("M3,112 L4.5,104.5 L15,102.5 L46,103 L59,105 L62,112 Z", "#48443E", .9, "#6F6A62");
                Grass(q, 105, "#6E9B3E", "#8DB956", 8, 6, 13, 4, 47, 5, 53, 7, 58, 4);
                q.P("M28,104 L29,24 H35 L36.4,104 Z", "#573A21", .8, "#8A5F3A");
                foreach (double from in new[] { 34.0, 76 }) for (double y = from; y < from + 25; y += 2.6) q.P($"M28.5,{N(y)} L35.7,{N(y + 1.2)}", "#E2CFA2", 1.9);
                q.P("M31,64 L52,28 M34,44 L14,28 M30,82 L8,70", "#6B4728", 2.2);
                foreach (var (x, y, w) in new[] { (0.0, 64.0, 31.0), (5, 22, 54) })
                {
                    q.R(x, y, w, 5.6, 1, "#A97947", "#573A21");
                    for (int i = 1; i < w / 8; i++) q.P($"M{N(x + i * 8)},{N(y + .6)} V{N(y + 5)}", "#573A21", .7);
                    q.P($"M{N(x + 1)},{N(y + 1.4)} H{N(x + w - 1)}", "#CB9C64", .8);
                }
            });
            // Licht im Stein und eine kleine Fahne
            foreach (var d in new[] { "M10,108 H25 M39,108 H54", "M29.4,107.8 A2.6,2.6 0 1 1 34.6,107.8 A2.6,2.6 0 1 1 29.4,107.8" }) Loop(Part(d, "#5AD8FF", 1.2), OpacityProperty, 1, .4, 2.1);
            var flag = new Canvas(); var wind = new SkewTransform(0, 0, 12, 28); flag.RenderTransform = wind;
            Part("M7,28 H18 V46 L12.5,42 L7,46 Z", "#1D567E", .7, "#2F7FB5", flag); Part("M7.4,32 H17.6 M12.5,34 V39", "#F1E7CB", 1, null, flag);
            Children.Add(flag); Loop(wind, SkewTransform.AngleXProperty, -5, 5, 1.5);
            Toy("#E2CFA2", t =>
            {
                Glow(t, 54, 43.6, 6, "#5AD8FF", .25);
                Part("M51.4,41 H56.6 L57.4,46.6 H50.6 Z", "#48443E", .9, "#BDF1FF", t); Part("M52,40.4 H56", "#48443E", 1.6, null, t);
            });
        }

        // ---------------- Tears of the Kingdom: schwebende Steinscheiben mit Gras ----------------
        void Sky()
        {
            var under = new Ellipse { Width = 60, Height = 6, Fill = Ink("#6BFFCF"), Opacity = .5 };
            SetLeft(under, 2); SetTop(under, 107.4); Children.Add(under); Loop(under, OpacityProperty, .3, .65, 2.4);
            void Stone(Pencil q, double x, double y, double w, double h)
            {
                q.P($"M{N(x)},{N(y)} H{N(x + w)} Q{N(x + w - 1)},{N(y + h * .55)} {N(x + w * .76)},{N(y + h * .8)} L{N(x + w * .56)},{N(y + h)} L{N(x + w * .4)},{N(y + h * .86)} Q{N(x + 2)},{N(y + h * .6)} {N(x)},{N(y)} Z", "#8D8F79", .8, "#D9D6BF");
                q.P($"M{N(x + w * .16)},{N(y + h * .5)} L{N(x + w * .3)},{N(y + h * .36)} M{N(x + w * .7)},{N(y + h * .62)} L{N(x + w * .8)},{N(y + h * .34)}", "#A9AA93", .8);
            }
            Fixed("himmel", q => { Stone(q, 3, 103, 58, 8.6); q.P("M27.6,104 Q30.4,64 28,26 H36 Q33.6,64 36.4,104 Z", "#8D8F79", .8, "#E7E4D0"); });
            var light = Part("M32,34 V60 M32,74 V98", "#22C795", 1.7); light.StrokeStartLineCap = light.StrokeEndLineCap = PenLineCap.Flat; light.StrokeDashArray = new DoubleCollection { 5 / 1.7, 3 / 1.7 };
            if (!Ui.ReduceMotion) light.BeginAnimation(Shape.StrokeDashOffsetProperty, new DoubleAnimation(0, -8 / 1.7, TimeSpan.FromSeconds(2)) { RepeatBehavior = RepeatBehavior.Forever }.Ambient());
            Fixed("himmel2", q =>
            {
                Stone(q, 0, 65, 31, 9); Stone(q, 5, 23, 54, 9.6);
                foreach (double y in new[] { 34.0, 58, 76, 98 }) q.R(27.4, y, 9.2, 2.8, 1.2, "#E0B24A", "#8A6114", .6);
                foreach (var (x, y, w) in new[] { (2.0, 101.8, 60.0), (-.6, 63.6, 32.2), (4.4, 21.6, 55.2) })
                {
                    q.R(x, y, w, 3.4, 1.7, "#7DB356", "#4C7A31", .7);
                    for (int i = 0; i < w / 6 - 1; i++) q.P($"M{N(x + 3 + i * 6)},{N(y + 3)} v{(i % 3 > 0 ? "2" : "3.6")}", "#5E9340", 1.5);
                }
                Grass(q, 22, "#8CC464", "#5E9340", 7, 4, 57, 4, 55.6, 3);
            });
            Toy("#8A6114", t =>
            {
                Glow(t, 54, 44.6, 6.4, "#6BFFCF", .35);
                Part("M54,38.4 C55.4,41 58,42.8 58,45.4 A4,4 0 0 1 50,45.4 C50,42.8 52.6,41 54,38.4 Z", "#E0B24A", 1, "#38DDAA", t);
            });
        }

        // ---------------- Schreine: dasselbe Bauwerk wie die Island ----------------
        /// <summary>Leuchtende Linie: breiter Schein, heller Kern.</summary>
        static void Lit(Pencil q, string d, string rgb, double width = 1.1) { q.P(d, "#22" + rgb, width + 4); q.P(d, "#55" + rgb, width + 1.8); q.P(d, "#" + rgb, width); }

        /// <summary>Stufentor: schwarzer Stein, jede Kante eine Stufe, blaues Licht.</summary>
        void StepShrine()
        {
            Fixed("s-wild", q =>
            {
                q.P("M1,112 V109.6 H5 V107.6 H9 V105.8 H55 V107.6 H59 V109.6 H63 V112 Z", "#3F5A6E", .7, "#0A1219"); Lit(q, "M9.6,105.8 H54.4", "36B2FF", .9);
                q.P("M24,105.4 V101 H26.4 V97 H28 V34 H26.4 V31 H24 V29 H40 V31 H37.6 V34 H36 V97 H37.6 V101 H40 V105.4 Z", "#2C4352", .7, "#0C151D");
                foreach (var (d, u) in new[] { ("M6,22 H58 V25 H54.4 V27.6 H50.8 V30 H13.2 V27.6 H9.6 V25 H6 Z", "M6.6,22 H57.4"), ("M0,64 H30 V67 H26.8 V69.6 H3.2 V67 H0 Z", "M.6,64 H29.4") }) { q.P(d, "#3F5A6E", .7, "#0A1219"); Lit(q, u, "36B2FF"); }
                q.P("M13.2,27.6 H50.8 M3.2,67 H26.8", "#1D4A6C", .7);
                foreach (double y in new[] { 40.0, 78 }) q.P($"M30,{N(y)} H34 M30,{N(y + 14)} H34", "#1D4A6C", .8);
            });
            var light = Part("M32,34 V100", "#36B2FF", 1.5); light.StrokeStartLineCap = light.StrokeEndLineCap = PenLineCap.Flat; light.StrokeDashArray = new DoubleCollection { 9 / 1.5, 4 / 1.5 };
            if (!Ui.ReduceMotion) light.BeginAnimation(Shape.StrokeDashOffsetProperty, new DoubleAnimation(0, -13 / 1.5, TimeSpan.FromSeconds(2.6)) { RepeatBehavior = RepeatBehavior.Forever }.Ambient());
            Toy("#3F5A6E", t =>
            {
                Glow(t, 54, 43.8, 7, "#36B2FF", .25);
                Part("M54,38.6 L59.2,43.8 L54,49 L48.8,43.8 Z", "#A9E2FF", 1, "#1D7FC4", t); Part("M54,41.4 L56.4,43.8 L54,46.2 L51.6,43.8 Z", null, 0, "#F1F9FF", t);
            });
        }

        /// <summary>Bogentor: grauer Stein mit geschwungenen Rillen, grünes Licht.</summary>
        void ArchShrine()
        {
            var under = new Ellipse { Width = 60, Height = 6, Fill = Ink("#4DF3A0"), Opacity = .45 };
            SetLeft(under, 2); SetTop(under, 107.4); Children.Add(under); Loop(under, OpacityProperty, .28, .6, 2.4);
            Fixed("s-himmel", q =>
            {
                q.P("M2,111.4 Q3.4,106 9,106 H55 Q60.6,106 62,111.4 Z", "#C2CAC4", .8, "#7F8A84");
                q.P("M24.4,106 Q30.4,66 24.4,28 H39.6 Q33.6,66 39.6,106 Z", "#B4BDB7", .8, "#7A847F");
                foreach (var d in new[] { "M27.4,102 Q32,66 27.4,32", "M36.6,102 Q32,66 36.6,32" }) { q.P(d, "#18201C", 2.2); q.P(d, "#4DF3A0", 1); }
                foreach (var (x, y, w) in new[] { (5.0, 22.0, 54.0), (0, 64, 30) })
                {
                    string plate = $"M{N(x)},{N(y + 3.2)} Q{N(x + 1.6)},{N(y)} {N(x + 5)},{N(y)} H{N(x + w - 5)} Q{N(x + w - 1.6)},{N(y)} {N(x + w)},{N(y + 3.2)} Q{N(x + w - 1.6)},{N(y + 6.6)} {N(x + w - 5)},{N(y + 6.6)} H{N(x + 5)} Q{N(x + 1.6)},{N(y + 6.6)} {N(x)},{N(y + 3.2)} Z";
                    q.P(plate, "#D0D8D2", .8, "#8E9892"); q.P($"M{N(x + 5)},{N(y + 4)} H{N(x + w - 5)}", "#18201C", 2); q.P($"M{N(x + 5)},{N(y + 4)} H{N(x + w - 5)}", "#4DF3A0", .9);
                }
                q.P("M8,109 H22 M42,109 H56", "#18201C", 1.8); q.P("M8,109 H22 M42,109 H56", "#4DF3A0", .8);
            });
            Toy("#98A29C", t =>
            {
                Glow(t, 54, 44, 7, "#4DF3A0", .25);
                Part("M54,37.8 Q60.4,44 54,50.2 Q47.6,44 54,37.8 Z", "#C2CAC4", 1, "#141B18", t); Part("M54,40.6 Q57.4,44 54,47.4 Q50.6,44 54,40.6 Z", "#C9FFE2", .8, "#4DF3A0", t);
            });
        }

        // ---------------- Twilight Princess: gewachsenes Holz, Samt mit Goldfransen ----------------
        void Twilight()
        {
            Fixed("zwie", q =>
            {
                q.P("M4,112 C12,109 20,107 25,100 C29,84 23,72 28,56 C31,44 28,34 27,24 H37 C36,36 39,46 36,60 C33,74 41,86 40,100 C45,107 53,109 61,112 Z", "#20150D", 1, "#4A3423");
                q.P("M29,98 C33,84 27,72 31,58 C34,46 31,38 31,28 M35,100 C35,88 31,78 33.6,66 M18,110 C24,107 27,104 28,100 M46,110 C40,107 38,104 37,101", "#7A5A3C", .8);
                foreach (double y in new[] { 40.0, 86 })
                {
                    q.P($"M26.6,{N(y)} Q32,{N(y + 2.6)} 38.2,{N(y)}", "#20150D", 4);
                    q.P($"M26.6,{N(y - .3)} Q32,{N(y + 2.2)} 38.2,{N(y - .3)}", "#8C8478", 2.4);
                    q.C(32, y + 1, .9, "#20150D");
                }
                q.P("M30,78 C22,78 14,74 9,70 M34,42 C44,40 50,34 53,28", "#4A3423", 3.2);
                foreach (var (x, y, w) in new[] { (0.0, 64.0, 30.0), (6, 22, 52) })
                {
                    q.R(x, y, w, 5.4, 2.6, "#7A2532", "#3A0F17", .9);
                    q.P($"M{N(x + 2.6)},{N(y + 1.6)} H{N(x + w - 2.6)}", "#B34B58", .9);
                    q.P($"M{N(x + 1)},{N(y + 5.6)} H{N(x + w - 1)}", "#E0B75C", 1.3);
                    for (int i = 1; i < w / 3 - .5; i++) q.P($"M{N(x + i * 3)},{N(y + 6)} v2.4", "#E0B75C", .9);
                }
            });
            // Schattenstücke steigen langsam auf
            for (int i = 0; i < 7 && !Ui.ReduceMotion; i++)
            {
                var bit = new Rectangle { Width = 2.2, Height = 2.2, Fill = Ink(i % 3 > 0 ? "#0B0B10" : "#4BF0D4"), Opacity = 0 };
                SetLeft(bit, 4 + i * 23 % 58); Children.Add(bit);
                var wait = TimeSpan.FromSeconds(-i * .37 % 1 * 6.2);
                var up = new TranslateTransform(); bit.RenderTransform = up;
                up.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(108, 12, TimeSpan.FromSeconds(6.2)) { RepeatBehavior = RepeatBehavior.Forever, BeginTime = wait }.Ambient());
                bit.BeginAnimation(OpacityProperty, new DoubleAnimation(0, .8, TimeSpan.FromSeconds(3.1)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, BeginTime = wait, EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut } }.Ambient());
            }
            Toy("#8C8478", t =>
            {
                Glow(t, 54, 45, 8.5, "#FFC25A", .28);
                Part("M50.8,41.6 H57.2 L58,48.6 H50 Z", "#20150D", 1, "#FFD98A", t); Part("M50.6,41.4 L54,38.6 L57.4,41.4 Z M54,41.6 V48.6", "#20150D", .9, "#3B2C1C", t);
            });
        }
    }
}
