using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Der Spiel-Stil, der gerade zu sehen ist (Stil und Farbig/Dunkel). Setzt nur die Island (Fenster/Spielstil.cs).</summary>
    public sealed class GameLook
    {
        /// <summary>Was jetzt gilt; null = kein Spiel-Stil.</summary>
        public static GameLook Now;
        /// <summary>Akku als Herzen zeigen.</summary>
        public static bool Hearts;
        /// <summary>Die Island klebt als Notch am Bildschirmrand: Oben geht jede Fläche in Schwarz über.</summary>
        public static bool Notch;
        /// <summary>Manche Schriften laufen breiter: Hinweise bekommen etwas mehr Platz.</summary>
        public static double Wider => Now == null || !Type ? 1 : Now.Skin?.Wider ?? (Now.Is == "zwie" ? 1.08 : 1);
        /// <summary>Abschaltbar: Landschaft hinter großen Seiten, Schrift des Spiels, Zeichen im Hintergrund.</summary>
        public static bool Scene = true, Type = true, Signs = true;

        public readonly GameStyle Style;
        public readonly bool Dark;
        public readonly Color A, B;
        /// <summary>Eigene Zeichnung (Effekte/Spiele/); null = die ersten drei Zelda-Stile in GameArt.</summary>
        public readonly GameSkin Skin;

        /// <summary>Welt innerhalb des Stils; null = sein normales Aussehen.</summary>
        public readonly GameWorld World;
        /// <summary>Zeichnung der Welt (Effekte/Welten/); null = wie im Stil.</summary>
        public readonly GamePlace Place;

        /// <param name="inkA">Eigene Leuchtfarben, nur im Dark Mode („#RRGGBB“, leer = die vom Spiel).</param>
        public GameLook(GameStyle style, bool dark, GameWorld world = null, string inkA = null, string inkB = null)
        {
            Skin = GameSkin.Of(style.Key);
            Style = style; Dark = dark; World = world;
            Place = GamePlaces.Of(style.Key, world?.Key ?? (style.Key == "mc" ? "plains" : null));
            A = (Color)ColorConverter.ConvertFromString(world?.A ?? style.A);
            B = (Color)ColorConverter.ConvertFromString(world?.B ?? style.B);
            if (!dark) return;
            if (CatStyle.TryColor(inkA ?? "", out var a) && a != A) { A = a; own = true; }
            if (CatStyle.TryColor(inkB ?? "", out var b) && b != B) { B = b; own = true; }
        }

        public string Is => Style.Key;
        /// <summary>Was durch die Luft fliegt: aus der Welt, sonst aus dem Stil; null = steht in SpielTeilchen.cs.</summary>
        public Dust Dust => Place?.Dust ?? Skin?.Dust;
        /// <summary>Zeichnen, während die Farben der Welt gelten.</summary>
        public void Tinted(Action draw)
        {
            Ink.Tint = Place?.Tint;
            try { draw(); } finally { Ink.Tint = null; }
        }
        readonly bool own;   // eigene Leuchtfarben
        /// <summary>Stil, Welt und eigene Leuchtfarben, ohne Farbig/Dunkel.</summary>
        public string Site => Style.Key + (Place != null && World != null ? ":" + World.Key : "") + (own ? A.ToString() + B : "");
        public string Key => Site + (Dark ? "+dunkel" : "");
        /// <summary>Schrift des Stils; null = die normale.</summary>
        public FontFamily Font => !Type ? null : Style.Key == "zwie" ? Serif : Skin?.Font;
        public FontStyle Slant => Type ? Skin?.Slant ?? FontStyles.Normal : FontStyles.Normal;
        public double FontScale => Type ? Skin?.FontScale ?? 1 : 1;
        static readonly FontFamily Serif = new FontFamily("Sitka Text, Georgia, Segoe UI");
    }

    /// <summary>Was an einer Form (Island oder Kreis) gerade passiert: Hinweis, große Seite, Zerfall. Werte laufen weich von 0 bis 1.</summary>
    public sealed class GamePulse
    {
        public double Act, ActTo, Page, PageTo;
        /// <summary>Twilight Princess: Die Form zerfällt in Quadrate. Minecraft: Sie wächst Block für Block. Läuft von 0 bis 1, danach nichts.</summary>
        public double Break = 1;
        double breakTime = 0.75, hintTime;
        /// <summary>Sekunden seit dem letzten Hinweis, solange sein Effekt läuft (Welle, Dash, Ballon); 99 = keiner.</summary>
        public double At = 99;

        /// <summary>Ein Hinweis erscheint: Die Form baut sich neu auf, und der Effekt hinter der Island läuft einmal.</summary>
        public void Start(GameLook look)
        {
            if (look.Is == "zwie" || look.Skin?.Grows == true) { Break = 0; breakTime = look.Skin?.GrowTime ?? 0.75; }
            hintTime = look.Skin?.HintTime ?? 0;
            At = hintTime > 0 ? 0 : 99;
        }
        /// <summary>Deko hinter und auf der Island; 0 bei Festen, großen Stapeln und in der Bildschirmecke.</summary>
        public double Deco, DecoTo;
        /// <summary>Endgröße der Seite: Beim Auf- und Zuklappen steht die Landschaft still, nur ihr Ausschnitt wächst.</summary>
        public double PageW, PageH;
        /// <summary>Schwebt frei unter der Island (Hinweis-Pillen), klebt also auch in der Notch nicht am Rand.</summary>
        public bool Free;

        public bool Busy => Act != ActTo || Page != PageTo || Break < 1 || Deco != DecoTo || At < 99;

        /// <summary>Ein Bild weiter; true = noch unterwegs.</summary>
        public bool Step(double dt)
        {
            Act += (ActTo - Act) * Math.Min(1, dt * 3.2);
            if (Math.Abs(ActTo - Act) < 0.01) Act = ActTo;
            double d = dt * 4;
            Page = Math.Abs(PageTo - Page) <= d ? PageTo : Page + Math.Sign(PageTo - Page) * d;
            if (Break < 1) Break = Math.Min(1, Break + dt / breakTime);
            if (At < 99) At = At + dt >= hintTime ? 99 : At + dt;
            Deco = Math.Abs(DecoTo - Deco) <= d ? DecoTo : Deco + Math.Sign(DecoTo - Deco) * d;
            return Busy;
        }

        public void Jump() { Act = ActTo; Page = PageTo; Break = 1; At = 99; Deco = DecoTo; }
    }

    /// <summary>
    /// Werkzeuge und Bausteine der Spiel-Stile. Gezeichnet wird in „Vorschau-Einheiten“ (Pille 72 hoch), die Elemente halbieren das.
    /// Leuchten entsteht durch breitere, durchscheinende Striche: Ein echter Weichzeichner kostet bei jedem Bild Leistung.
    /// </summary>
    public static class GameArt
    {
        /// <summary>Uhr der Bewegungen; läuft nur, solange sich etwas bewegen soll.</summary>
        public static double T = 4;

        static readonly Dictionary<Color, SolidColorBrush> brushes = new Dictionary<Color, SolidColorBrush>();
        static readonly Dictionary<(Color, double, PenLineCap), Pen> pens = new Dictionary<(Color, double, PenLineCap), Pen>();
        static readonly Dictionary<string, Geometry> shapes = new Dictionary<string, Geometry>();

        public static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);
        /// <summary>Farbe mit Deckkraft 0 bis 1, in 32 Stufen (hält den Zwischenspeicher klein).</summary>
        public static Color Al(Color c, double a) => Color.FromArgb((byte)(Math.Round(Math.Max(0, Math.Min(1, a)) * 32) / 32 * 255), c.R, c.G, c.B);
        public static double Rnd(int i, double s = 1) { double v = Math.Sin(i * 127.1 + s * 311.7) * 43758.5453; return v - Math.Floor(v); }
        public static double Cl(double v, double a = 0, double b = 1) => Math.Max(a, Math.Min(b, v));

        public static SolidColorBrush Br(Color c)
        {
            if (!brushes.TryGetValue(c, out var b)) { b = new SolidColorBrush(c); b.Freeze(); brushes[c] = b; }
            return b;
        }

        public static Pen P(Color c, double w, PenLineCap cap = PenLineCap.Round)
        {
            if (!pens.TryGetValue((c, w, cap), out var p))
            {
                p = new Pen(Br(c), w) { StartLineCap = cap, EndLineCap = cap, LineJoin = PenLineJoin.Round };
                p.Freeze();
                if (pens.Count > 600) pens.Clear();
                pens[(c, w, cap)] = p;
            }
            return p;
        }

        public static Geometry G(string data)
        {
            if (!shapes.TryGetValue(data, out var g)) { g = Geometry.Parse(data); g.Freeze(); shapes[data] = g; }
            return g;
        }

        /// <summary>Verlauf zwischen zwei Punkten, Farben gleichmäßig verteilt.</summary>
        public static Brush Lg(double x0, double y0, double x1, double y1, params Color[] c)
        {
            var b = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(x0, y0), EndPoint = new Point(x1, y1) };
            for (int i = 0; i < c.Length; i++) b.GradientStops.Add(new GradientStop(c[i], c.Length < 2 ? 0 : i / (double)(c.Length - 1)));
            b.Freeze();
            return b;
        }

        static Color[] Hex(params string[] c) => c.Select(C).ToArray();
        static readonly Color[] Gold = Hex("#F0DB9C", "#8E6B2C", "#E3C27A", "#7A5A22"), OldGold = Hex("#F3DDA2", "#8F6A2E", "#D8B46A", "#6E4E1E", "#E9CB86");
        static readonly Color Slate = C("#56656F"), LightGold = C("#E9CB86"), White = Colors.White;

        static Color[] Hexed(string[] own, Color[] usual) => own == null ? usual : Array.ConvertAll(own, q => ((Ink)q).C);
        static Color[] FillOf(GameLook look) => look.Place?.Inner is { } own ? Hexed(own, null) : look.Is switch
        {
            "himmel" => Hex("#14302A", "#0A1A17", "#06100E"),
            "wild" => Hex("#26313A", "#151C22", "#0C1115"),
            _ => Hex("#231A2C", "#120C19", "#070409")
        };

        /// <summary>Linie mit Lichthof. dash: Längen in Einheiten.</summary>
        public static void Glow(DrawingContext dc, Geometry g, Color c, double w, double a = 1, double soft = 1, double[] dash = null, double offset = 0, Brush line = null)
        {
            if (a <= 0.02) return;
            void Pass(Color col, double width, Brush b)
            {
                if (dash == null && b == null) { dc.DrawGeometry(null, P(col, width), g); return; }
                var p = new Pen(b ?? Br(col), width) { LineJoin = PenLineJoin.Round };
                if (dash != null) { p.DashStyle = new DashStyle(dash.Select(d => d / width), offset / width); p.DashCap = PenLineCap.Flat; }
                p.Freeze();
                dc.DrawGeometry(null, p, g);
            }
            if (soft > 0) { Pass(Al(c, 0.10 * a), w + 9 * soft, null); Pass(Al(c, 0.2 * a), w + 4.5 * soft, null); }
            Pass(Al(c, a), w, line);
        }

        /// <summary>
        /// Umriss einer Form mit eigenen Eckradien, um inset nach innen gerückt. notch = oben offen (dort ist der Bildschirmrand),
        /// in der Ecke des Bildschirms auch an der Seite.
        /// </summary>
        public static Geometry Outline(double w, double h, CornerRadius r, double inset, bool notch = false, string corner = "center")
        {
            double x0 = inset, y0 = inset, x1 = w - inset, y1 = h - inset, max = Math.Max(0, Math.Min(w, h) / 2 - inset);
            double R(double v) => Math.Max(0, Math.Min(max, v - inset));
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
                    if (corner == "left") c.BeginFigure(new Point(0, y1), false, false);
                    else { c.BeginFigure(new Point(x0, 0), false, false); To(x0, y1 - bl); Arc(x0 + bl, y1, bl, SweepDirection.Counterclockwise); }
                    if (corner == "right") To(w, y1);
                    else { To(x1 - br, y1); Arc(x1, y1 - br, br, SweepDirection.Counterclockwise); To(x1, 0); }
                }
            }
            g.Freeze();
            return g;
        }

        // ---------------- Schriftzeichen ----------------
        /// <summary>Ein Zeichen des Stils mit Kantenlänge s, linke obere Ecke bei x, y.</summary>
        public static void Glyph(DrawingContext dc, GameStyle style, int i, double x, double y, double s, Color c, double a, double width = 1.05)
        {
            if (a < 0.02 || !GameLook.Signs) return;
            int n = style.Glyphs.Length;
            var g = G(style.Glyphs[((i % n) + n) % n]);
            dc.PushTransform(new MatrixTransform(s / 10, 0, 0, s / 10, x, y));
            if (a > 0.25) dc.DrawGeometry(null, P(Al(c, a * 0.22), width + 1.5), g);
            dc.DrawGeometry(null, P(Al(c, a), width), g);
            dc.Pop();
        }

        // ---------------- Gras ----------------
        static readonly Color[] Greens = Hex("#3F6D3A", "#58914A", "#78AD58", "#2F5633");

        /// <summary>Gras am unteren Rand, zu den Enden hin höher. Je Farbe ein Pfad.</summary>
        static void Grass(DrawingContext dc, double w, double h, GameLook look, double act)
        {
            double k = Cl(h / 72, 0.8, 1.5);
            int n = Math.Min(260, (int)(w / 3.6));
            var g = new StreamGeometry[4];
            var c = new StreamGeometryContext[4];
            for (int j = 0; j < 4; j++) { g[j] = new StreamGeometry(); c[j] = g[j].Open(); }
            for (int i = 0; i < n; i++)
            {
                double u = i / (double)n, x = u * w, edge = Math.Abs(u - 0.5) * 2;
                double H = (4 + 5 * Rnd(i, 2) + 22 * Math.Pow(edge, 4)) * k, sw = (Math.Sin(T * 1.7 + u * 7) + 0.5 * Math.Sin(T * 3.1 + u * 13)) * (1.5 + H * 0.17);
                int j = look.Dark ? (u < act * 1.2 ? 0 : 2) + (Rnd(i, 6) > 0.5 ? 1 : 0) : i % 4;
                c[j].BeginFigure(new Point(x, h + 1), false, false);
                c[j].QuadraticBezierTo(new Point(x + sw * 0.3, h - H * 0.6), new Point(x + sw, h - H), true, false);
            }
            for (int j = 0; j < 4; j++)
            {
                c[j].Close(); g[j].Freeze();
                dc.DrawGeometry(null, look.Dark ? P(Al(j < 2 ? look.A : look.B, j % 2 == 0 ? 0.34 : 0.6), 1.3) : P(Greens[j], 2.1), g[j]);
            }
        }

        // ---------------- Fläche ----------------
        static Geometry spiral;
        static Geometry Spiral
        {
            get
            {
                if (spiral != null) return spiral;
                var g = new StreamGeometry();
                using (var c = g.Open())
                    for (int i = 0; i < 70; i++)
                    {
                        double q = i * 0.17, r = 3 + q * 3.4;
                        var p = new Point(Math.Cos(q) * r, Math.Sin(q) * r);
                        if (i == 0) c.BeginFigure(p, false, false); else c.LineTo(p, true, true);
                    }
                g.Freeze();
                return spiral = g;
            }
        }

        static readonly (double U, double V)[] Stars = { (0, .62), (.05, .34), (.1, .16), (.16, .04), (.23, .1) };

        /// <summary>Füllung von Pille, Hinweis und Kreis (ohne Rand). shape = Umriss bei Formen, die niemand beschneidet; null = ganze Fläche.</summary>
        public static void Body(DrawingContext dc, GameLook look, double w, double h, CornerRadius r, GamePulse p, bool mini, Geometry shape)
        {
            void Fill(Brush b) { if (shape != null) dc.DrawGeometry(b, null, shape); else dc.DrawRectangle(b, null, new Rect(0, 0, w, h)); }
            bool circle = w < h + 10, details = p.Page < 0.99;
            if (look.Skin is { } skin && (!look.Dark || skin.OwnDark))
            {
                if (!details) { Fill(Br(Colors.Black)); return; }   // die Landschaft deckt alles ab
                if (shape != null) dc.PushClip(shape);
                look.Tinted(() => skin.Fill(new Pinsel(dc), SkinFrame.Of(look, w, h, r, p, mini)));
                if (!circle) look.Place?.Ground?.Invoke(new Pinsel(dc) { A1 = look.A, B1 = look.B }, w, h, T);   // Boden der Welt
                if (shape != null) dc.Pop();
                return;
            }
            if (look.Dark) Fill(Br(Colors.Black));
            else
            {
                var f = FillOf(look);
                if (GameLook.Notch && !p.Free) f[0] = Colors.Black;   // Notch: oben nahtlos in den Bildschirmrand
                Fill(Lg(0, 0, 0, h, f));
            }
            if (!details) return;
            if (shape != null && !circle) dc.PushClip(shape);
            if (p.Page > 0) dc.PushOpacity(1 - p.Page);

            if (look.Dark)
            {
                if (circle) Glyph(dc, look.Style, 1, w / 2 - 13, h / 2 - 13, 26, look.B, 0.2);
                else
                {
                    double s = mini ? 30 : 36, st = s * 1.5, off = T * 9 % st;
                    int n = (int)Math.Ceiling(w / st) + 2, first = (int)Math.Floor(T * 9 / st);
                    for (int i = 0; i < n; i++)
                    {
                        double x = -st + i * st + off, u = Cl((x + s / 2) / w), edge = Math.Abs(u - 0.5) * 2;
                        // Welle von links nach rechts, wenn ein Hinweis kommt; in der Mitte schwach, dort steht der Text
                        double wave = p.Act > 0.02 && p.Act < 0.98 ? Math.Max(0, 1 - Math.Abs(u - (p.Act * 1.5 - 0.25)) * 5) : 0;
                        int id = i - first;
                        Glyph(dc, look.Style, id, x, h / 2 - s / 2, s, ((id % 2) + 2) % 2 == 1 ? look.A : look.B, 0.07 + 0.23 * edge * edge + 0.7 * wave);
                    }
                }
                if (look.Is == "wild" && !circle && look.Place?.Ground == null) Grass(dc, w, h, look, p.Act);
            }
            else if (!circle)
                switch (look.Is)
                {
                    case "himmel":
                        foreach (int side in new[] { 1, -1 })
                        {
                            if (mini && side < 0) continue;
                            dc.PushTransform(new TranslateTransform(side > 0 ? w - h * 0.62 : h * 0.62, h / 2));
                            dc.PushTransform(new ScaleTransform(1, side));
                            dc.PushTransform(new RotateTransform(T * 14));
                            dc.DrawGeometry(null, P(Al(look.A, 0.12), 2), Spiral);
                            dc.Pop(); dc.Pop(); dc.Pop();
                        }
                        break;
                    case "wild":
                        if (look.Place?.Ground == null) Grass(dc, w, h, look, p.Act);
                        if (!mini) Constellation(dc, look, w, h, p.Act);
                        break;
                    case "zwie":
                        if (!mini) Runes(dc, look, w, h, p.Act);
                        break;
                }
            if (!circle && look.Place?.Ground is { } ground) ground(new Pinsel(dc) { Dark = look.Dark, A1 = look.A, B1 = look.B }, w, h, T);   // Boden der Welt
            if (p.Page > 0) dc.Pop();
            if (shape != null && !circle) dc.Pop();
        }

        /// <summary>Breath of the Wild: kleines Sternbild an beiden Enden, orange in Ruhe, blau bei einem Hinweis.</summary>
        static void Constellation(DrawingContext dc, GameLook look, double w, double h, double act)
        {
            double wide = Math.Min(w, 330);
            foreach (int side in new[] { 0, 1 })
            {
                Point last = default;
                for (int i = 0; i < Stars.Length; i++)
                {
                    var (u, v) = Stars[i];
                    double x = 9 + u * wide * 0.5, y = 6 + v * Math.Min(h, 90) * 0.42;
                    var at = new Point(side == 1 ? w - x : x, y);
                    var col = u < act * 1.4 ? look.A : look.B;
                    if (i > 0) dc.DrawLine(P(Al(col, 0.5), 1.3), last, at);
                    last = at;
                    double a = 0.75 + 0.25 * Math.Sin(T * 2 + i), r = i % 2 == 1 ? 1.7 : 2.4;
                    dc.DrawEllipse(Br(Al(col, a * 0.22)), null, at, r * 2.6, r * 2.6);
                    dc.DrawEllipse(Br(Al(col, a)), null, at, r, r);
                }
            }
        }

        /// <summary>Twilight Princess: eine Runenlinie unten, auf der ein türkises Licht wandert.</summary>
        static void Runes(DrawingContext dc, GameLook look, double w, double h, double act)
        {
            var g = new StreamGeometry();
            double y = h - 9, a = 26;
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(a, y), false, false);
                var steps = new[] { 34, 10, 46, 10, 60, 12, 38 };
                for (int i = 0; i < steps.Length; i++)
                {
                    double n = Math.Min(a + steps[i] * (w / 300), w - 26);
                    c.LineTo(new Point(n, i % 2 == 1 ? y - 7 : y), true, true);
                    c.LineTo(new Point(n + 5, i % 2 == 1 ? y : y - 7), true, true);
                    a = n + 5;
                }
            }
            g.Freeze();
            dc.DrawGeometry(null, P(Al(look.A, 0.19), 1.4), g);
            Glow(dc, g, look.A, 1.7, 1, 0.7, new[] { 46 + 90 * act, 190.0 }, -T * (46 + 130 * act));
        }

        // ---------------- Rand ----------------
        static void Diamond(DrawingContext dc, double x, double y, double s, Brush fill, Color line, double width)
        {
            dc.PushTransform(new TranslateTransform(x, y));
            dc.PushTransform(new RotateTransform(45));
            if (width > 0) Glow(dc, new RectangleGeometry(new Rect(-s, -s, 2 * s, 2 * s)), line, width, 1, 0.5);
            dc.DrawRectangle(fill, width > 0 ? P(line, width) : null, new Rect(-s, -s, 2 * s, 2 * s));
            dc.Pop(); dc.Pop();
        }

        /// <summary>Rand von Pille, Kreis oder Seite.</summary>
        public static void Edge(DrawingContext dc, GameLook look, double w, double h, CornerRadius r, GamePulse p, bool mini, string corner)
        {
            bool notch = GameLook.Notch && !p.Free, circle = mini && w < h + 10;
            Geometry O(double inset) => Outline(w, h, r, inset, notch, corner);
            double act = p.Act, per = 2 * (w + h);
            void Runner() => Glow(dc, O(1.4), White, 2, 0.82, 0.5, new[] { 70, Math.Max(60, per - 90) }, -T * (70 + 260 * act));   // ein Licht läuft um den Rand

            if (look.Skin is { } skin)
            {
                look.Tinted(() => skin.Rim(new Pinsel(dc), SkinFrame.Of(look, w, h, r, p, mini, corner)));
                if (look.Dark && !mini && !skin.OwnDark) Runner();
                return;
            }
            if (look.Dark)
            {
                if (circle) Glow(dc, O(1), look.B, 1.8, 1, 0.6);
                else
                {
                    var o = O(1.4);
                    Glow(dc, o, act > 0.3 ? look.A : look.B, 2, 1, 0.7 + 0.8 * act, null, 0, Lg(0, 0, w, h * 0.6, look.A, look.B, look.A));
                    if (!mini) Runner();
                }
                if (look.Is == "zwie" && !circle) foreach (double y in notch ? new[] { h - 1 } : new[] { 1, h - 1 }) Diamond(dc, w / 2, y, 5, Br(Colors.Black), look.A, 1.8);
                return;
            }

            switch (look.Is)
            {
                case "himmel":
                    dc.DrawGeometry(null, new Pen(Lg(0, 0, w, h, Hexed(look.Place?.Gold, Gold)), circle ? 2 : 2.4), O(1.2));
                    if (circle) break;
                    var line = O(5.5);
                    Glow(dc, line, look.A, 1.2, 0.18 + 0.34 * act, 0.4 + 0.9 * act);   // durchgehender Schein, darauf die wandernden Striche
                    Glow(dc, line, look.A, 1.2 + 0.8 * act, 0.4 + 0.6 * act, 0, new[] { 26.0, 7, 5, 7 }, -T * (8 + 60 * act));
                    break;
                case "wild":
                    dc.DrawGeometry(null, P(look.Place?.Stone is { } stone ? ((Ink)stone).C : Slate, 2), O(1));
                    if (act < 1) Glow(dc, O(1.5), look.B, circle ? 2 : 2.6, (0.55 + 0.2 * Math.Sin(T * 1.6)) * (1 - act), 0.8);
                    if (act > 0.01) Glow(dc, O(1.5), look.A, 2.6, 1, 1, act >= 1 ? null : new[] { act * per, per * 2 });   // Blau läuft einmal herum
                    break;
                case "zwie":
                    var metal = Hexed(look.Place?.Gold, OldGold);
                    var gold = Lg(0, 0, w, h, metal);
                    var LightGold = metal[metal.Length - 1];
                    dc.DrawGeometry(null, new Pen(gold, circle ? 2.2 : 2.6), O(1.2));
                    if (circle) { if (!notch) foreach (var (x, y) in new[] { (w / 2, 0.0), (w, h / 2), (w / 2, h), (0.0, h / 2) }) Diamond(dc, x, y, 3.2, Br(LightGold), LightGold, 0); break; }
                    dc.PushOpacity(0.55);
                    dc.DrawGeometry(null, new Pen(gold, 0.9), O(6));
                    dc.Pop();
                    foreach (double y in notch ? new[] { h - 1 } : new[] { 1, h - 1 })
                    {
                        Diamond(dc, w / 2, y, 5, Br(C("#120C19")), LightGold, 2);
                        Diamond(dc, w / 2, y, 2, Br(Al(look.A, 0.6 + 0.4 * Math.Sin(T * 2))), look.A, 0);
                    }
                    break;
            }
        }

        /// <summary>Twilight Princess: Bei einem Hinweis lösen sich Quadrate aus der Form und steigen auf.</summary>
        public static void Squares(DrawingContext dc, GameLook look, double w, double h, double at)
        {
            double dis = Math.Sin(Cl(at) * Math.PI);
            if (dis < 0.02) return;
            const double q = 12;
            int across = Math.Min(70, (int)Math.Ceiling(w / q)), down = Math.Min(8, (int)Math.Ceiling(h / q));
            for (int a = 0; a < across; a++)
                for (int b = 0; b < down; b++)
                {
                    double z = Rnd(a * 13 + b, 2);
                    if (z >= dis * 0.7) continue;
                    var c = Rnd(a + b, 4) > 0.4 ? look.A : look.B;
                    dc.DrawRectangle(Br(Al(C("#0A0610"), dis)), P(Al(c, dis), 1), new Rect(a * q, b * q - dis * 30 * z, q * 0.7, q * 0.7));
                }
        }

        // ---------------- Fortschritt in Kreisen ----------------
        static Geometry Arcs(double size, double thick, double fraction, int cells, double gapDeg)
        {
            var g = new StreamGeometry();
            double r = (size - thick) / 2, m = size / 2;
            Point At(double deg) => new Point(m + r * Math.Sin(deg * Math.PI / 180), m - r * Math.Cos(deg * Math.PI / 180));
            using (var c = g.Open())
                for (int i = 0; i < cells; i++)
                {
                    double f = Cl(fraction * cells - i), from = 360.0 / cells * i + gapDeg / 2, span = (360.0 / cells - gapDeg) * f;
                    if (f <= 0.01) continue;
                    c.BeginFigure(At(from), false, false);
                    if (span > 180) { c.ArcTo(At(from + span / 2), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false); }
                    c.ArcTo(At(Math.Min(from + span, from + 359.9)), new Size(r, r), 0, span / (span > 180 ? 2 : 1) > 180, SweepDirection.Clockwise, true, false);
                }
            g.Freeze();
            return g;
        }

        /// <summary>Ring im Stil: Tears of the Kingdom sechs Energiezellen, Breath of the Wild ein Ausdauerrad, Twilight Princess ein türkiser Bogen, die anderen in Effekte/Spiele/.</summary>
        public static void Gauge(DrawingContext dc, GameLook look, double size, double thick, double fraction, bool paused, bool drains)
        {
            if (look.Skin is { } skin)
            {
                var x = new Pinsel(dc) { Alpha = paused ? 0.45 : 1 };
                x.Save().Move(size / 2, size / 2);
                look.Tinted(() => skin.Gauge(x, look, (size - thick) / 2, thick, fraction, T));
                x.Restore();
                return;
            }
            bool cells = look.Is == "himmel";
            double t = look.Is == "wild" ? thick * 1.3 : cells ? thick * 1.15 : thick, a = paused ? 0.45 : 1;
            int n = cells ? 6 : 1;
            var col = look.Is == "wild" && drains && fraction < 0.25 ? C("#FF5A4A") : look.Is == "wild" && !look.Dark ? ((Ink)(look.Place?.Wheel ?? "#8BE05A")).C : look.A;
            dc.DrawGeometry(null, P(Al(White, 0.1), t, PenLineCap.Flat), Arcs(size, t, 1, n, cells ? 11 : 0));
            if (fraction <= 0.001) return;
            var arc = Arcs(size, t, fraction, n, cells ? 11 : 0);
            dc.DrawGeometry(null, P(Al(col, 0.2 * a), t + 2, PenLineCap.Flat), arc);
            dc.DrawGeometry(null, P(Al(col, a), t, PenLineCap.Flat), arc);
        }

        // ---------------- Herzen ----------------
        const string HeartPath = "M 0,3.4 C -1.4,-1 -7.4,-0.6 -6.6,4 C -6,7.4 -2,9.4 0,11.4 C 2,9.4 6,7.4 6.6,4 C 7.4,-0.6 1.4,-1 0,3.4 Z";
        public const double HeartStep = 15.5, HeartW = 13.4, HeartH = 11.6;

        public static void HeartRow(DrawingContext dc, GameLook look, int[] quarters)
        {
            if (look.Skin is { } skin) { Marks(dc, look, skin, quarters); return; }
            var g = G(HeartPath);
            Color red = look.Dark ? look.B : C(look.Is == "zwie" ? "#C9343C" : "#F0424E"), rim = look.Dark ? look.B : look.Is == "zwie" ? C("#D8B46A") : Al(White, 0.7);
            for (int i = 0; i < quarters.Length; i++)
            {
                dc.PushTransform(new TranslateTransform(HeartW / 2 + i * HeartStep, 0));
                dc.DrawGeometry(Br(Al(White, 0.11)), null, g);
                if (quarters[i] > 0)
                {
                    dc.PushClip(new RectangleGeometry(new Rect(-7, -1, 14 * quarters[i] / 4.0, 14)));
                    dc.DrawGeometry(Br(red), null, g);
                    dc.Pop();
                }
                dc.DrawGeometry(null, P(rim, 0.9), g);
                dc.Pop();
            }
        }

        /// <summary>Statt Herzen das Zeichen des Spiels: Laternen, Sterne, Blüten, Rauten, Tropfen oder Blöcke.</summary>
        static void Marks(DrawingContext dc, GameLook look, GameSkin skin, int[] quarters)
        {
            var g = G(skin.Battery);
            for (int i = 0; i < quarters.Length; i++)
            {
                dc.PushTransform(new MatrixTransform(0.86, 0, 0, 0.86, HeartW / 2 + i * HeartStep, 1.2));
                dc.DrawGeometry(Br(Al(White, 0.11)), null, g);
                if (quarters[i] > 0)
                {
                    dc.PushClip(new RectangleGeometry(new Rect(-7.5, -3, 15 * quarters[i] / 4.0, 17)));
                    dc.DrawGeometry(Br(skin.BatteryFill(look)), null, g);
                    skin.BatteryMark(new Pinsel(dc), look);
                    dc.Pop();
                }
                dc.DrawGeometry(null, P(skin.BatteryLine(look, quarters[i] == 4).C, 1), g);
                dc.Pop();
            }
        }

        /// <summary>Farben für Balken in der Akzentfarbe, solange der Stil an ist.</summary>
        public static Color[] Accent(GameLook look) => new[] { look.Is == "himmel" && !look.Dark && look.Place == null ? C("#2FA98A") : look.B, look.A };
    }

    /// <summary>Hintergrund im Spiel-Stil, hinter dem Inhalt der Island oder eines Kreises.</summary>
    public sealed class GameBack : FrameworkElement
    {
        readonly GamePulse pulse;
        readonly Func<CornerRadius> corners;   // nur Kreise: Die Pille beschneidet ihren Inhalt selbst
        /// <summary>Ecken der Pille (nur für Formen aus Blöcken).</summary>
        public Func<CornerRadius> Own = () => new CornerRadius(18);
        /// <summary>Eigener Stil dieses Kreises; null = der Stil der Island.</summary>
        public GameLook Worn;
        public GameBack(GamePulse pulse, Func<CornerRadius> corners = null) { this.pulse = pulse; this.corners = corners; IsHitTestVisible = false; }

        protected override void OnRender(DrawingContext dc)
        {
            var look = Worn ?? GameLook.Now;
            double w = ActualWidth, h = ActualHeight;
            if (look == null || w < 2 || h < 2) return;
            var c = (corners ?? Own)();
            var r = new CornerRadius(c.TopLeft * 2, c.TopRight * 2, c.BottomRight * 2, c.BottomLeft * 2);
            var shape = corners == null ? null : GameArt.Outline(w * 2, h * 2, r, 0);
            dc.PushTransform(half);
            GameArt.Body(dc, look, w * 2, h * 2, r, pulse, corners != null, shape);
            dc.Pop();
            if (pulse.Page <= 0) return;
            dc.PushOpacity(pulse.Page);
            if (!GameLook.Scene) { dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, w, h)); dc.Pop(); return; }   // ohne Landschaft: schwarz wie ohne Stil
            double pw = Math.Max(w, pulse.PageW), ph = Math.Max(h, pulse.PageH);
            dc.PushTransform(new TranslateTransform((w - pw) / 2, h - ph));
            GameScenes.Draw(dc, pw, ph, look, GameArt.T);
            dc.Pop(); dc.Pop();
        }

        internal static readonly Transform half = Freeze(new ScaleTransform(0.5, 0.5));
        static Transform Freeze(Transform t) { t.Freeze(); return t; }
    }

    /// <summary>Rand im Spiel-Stil, über dem Inhalt.</summary>
    public sealed class GameEdge : FrameworkElement
    {
        readonly GamePulse pulse;
        readonly Func<CornerRadius> corners;
        readonly bool mini;
        /// <summary>Notch in einer Bildschirmecke: „left“ oder „right“, sonst „center“.</summary>
        public Func<string> Corner = () => "center";
        /// <summary>Eigener Stil dieses Kreises; null = der Stil der Island.</summary>
        public GameLook Worn;
        public GameEdge(GamePulse pulse, Func<CornerRadius> corners, bool mini) { this.pulse = pulse; this.corners = corners; this.mini = mini; IsHitTestVisible = false; }

        protected override void OnRender(DrawingContext dc)
        {
            var look = Worn ?? GameLook.Now;
            double w = ActualWidth * 2, h = ActualHeight * 2;
            if (look == null || w < 4 || h < 4) return;
            var r = corners();
            dc.PushTransform(GameBack.half);
            GameArt.Edge(dc, look, w, h, new CornerRadius(r.TopLeft * 2, r.TopRight * 2, r.BottomRight * 2, r.BottomLeft * 2), pulse, mini, Corner());
            if (look.Is == "zwie" && pulse.Break < 1) GameArt.Squares(dc, look, w, h, pulse.Break);
            dc.Pop();
        }
    }

    /// <summary>Fortschrittsring im Spiel-Stil (TimerRing).</summary>
    public sealed class GameGauge : FrameworkElement
    {
        readonly double size, thick;
        readonly GameLook look = GameLook.Now;   // der Stil, für den der Inhalt gebaut wurde: Ein Kreis kann einen anderen haben als die Island
        /// <summary>So weit reicht der Platz in der Mitte (Halbmesser): Zahl oder Symbol.</summary>
        public double Inside => size / 2 - thick - 1;
        readonly bool drains;
        double fraction;
        bool paused;
        public GameGauge(double size, double thick, bool drains) { this.size = size; this.thick = thick; this.drains = drains; Width = size; Height = size; IsHitTestVisible = false; }
        public void Set(double fraction, bool paused) { this.fraction = fraction; this.paused = paused; InvalidateVisual(); }
        protected override void OnRender(DrawingContext dc) { if (look != null) GameArt.Gauge(dc, look, size, thick, Math.Max(0, Math.Min(1, fraction)), paused, drains); }
    }

    /// <summary>Der Akku als fünf Herzen, in Vierteln gefüllt; beim Laden mit kleinem Blitz.</summary>
    public sealed class HeartsView : FrameworkElement
    {
        int[] quarters = GameStyles.Hearts(100);
        bool charging;
        readonly double k;

        public HeartsView(double height = 9.5)
        {
            k = height / GameArt.HeartH;
            Height = height + 1;
            Width = ((GameStyles.HeartCount - 1) * GameArt.HeartStep + GameArt.HeartW + 1) * k;
            VerticalAlignment = VerticalAlignment.Center;
            IsHitTestVisible = false;
        }

        public void Set(int pct, bool charging)
        {
            var q = GameStyles.Hearts(pct);
            if (q.SequenceEqual(quarters) && charging == this.charging) return;
            quarters = q; this.charging = charging;
            Width = ((GameStyles.HeartCount - 1) * GameArt.HeartStep + GameArt.HeartW + 1 + (charging ? 11 : 0)) * k;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (!(GameLook.Now is { } look)) return;
            dc.PushTransform(new MatrixTransform(k, 0, 0, k, 0.5, 0.5));
            GameArt.HeartRow(dc, look, quarters);
            if (charging)
            {
                dc.PushTransform(new TranslateTransform(GameStyles.HeartCount * GameArt.HeartStep, 0));
                dc.DrawGeometry(GameArt.Br(look.A), null, GameArt.G("M 5,0 L 0.4,6.6 H 3.6 L 2.4,11.4 L 7.6,4.8 H 4.2 Z"));
                dc.Pop();
            }
            dc.Pop();
        }
    }
}
