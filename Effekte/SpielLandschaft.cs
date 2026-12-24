using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>
    /// Landschaften hinter den großen Seiten in den Spiel-Stilen: Tears of the Kingdom, Breath of the Wild und Twilight Princess, farbig oder dunkel.
    /// Gezeichnet wird in Einheiten (Boden bei y = 256, Höhe der Vorlage 256), ein Maßstab passt sie an die Seite an:
    /// Formen behalten ihre Proportionen, breite Seiten zeigen mehr davon. Festes liegt je Größe eingefroren im Speicher,
    /// jedes Bild zeichnet nur das Bewegte neu. Alles selbst gezeichnet.
    /// </summary>
    public static class GameScenes
    {
        const double Ground = 256;
        static readonly Brush Dim = Ice(new SolidColorBrush(Color.FromArgb(138, 0, 0, 0)));
        const int Steps = 16, MaxScenes = 8;

        /// <summary>Füllt 0,0 bis w,h (geräteunabhängige Pixel). t = Zeit in Sekunden, nur sie bewegt etwas; gleiches t = gleiches Bild.</summary>
        public static void Draw(DrawingContext dc, double w, double h, GameLook look, double t, bool shade = true)
        {
            if (dc == null || look == null || !(w >= 1) || !(h >= 1) || double.IsInfinity(w) || double.IsInfinity(h)) return;
            if (double.IsNaN(t) || double.IsInfinity(t)) t = 0;
            Look k; Scene s;
            bool dark = look.Dark, own = look.Skin != null || look.Place?.Scene != null;
            lock (scenes) { k = LookOf(look); s = SceneOf(k, dark, w, h, own); }
            if (own) { Skinned(dc, look, k, s, w, h, t, shade); return; }

            dc.PushClip(Ice(new RectangleGeometry(new Rect(0, 0, w, h))));
            dc.PushTransform(Ice(new MatrixTransform(s.S, 0, 0, s.S, (w - s.U * s.S) / 2, h - Ground * s.S)));
            if (dark) { dc.DrawDrawing(s.Back); Signs(dc, s, k, t); }
            else dc.DrawDrawing(s.Back);
            switch (k.Key)
            {
                case "himmel": Sky(dc, s, k, dark, t); break;
                case "wild": Wild(dc, s, k, dark, t); break;
                case "zwie": Dusk(dc, s, k, dark, t); break;
            }
            dc.Pop();
            if (!dark && shade) dc.DrawRectangle(k.Cover, null, new Rect(0, 0, w, h));
            dc.Pop();
        }

        /// <summary>Landschaften aus Effekte/Spiele/ und Effekte/Welten/: 568 breit, Boden bei 256, mittig; der Himmel reicht so weit nach oben wie die Seite.</summary>
        static void Skinned(DrawingContext dc, GameLook look, Look k, Scene s, double w, double h, double t, bool shade)
        {
            bool dark = look.Dark, place = look.Place?.Scene != null || look.Skin?.Quiet == true;
            dc.PushClip(Ice(new RectangleGeometry(new Rect(0, 0, w, h))));
            void Glyphs()
            {
                dc.PushTransform(Ice(new MatrixTransform(s.S, 0, 0, s.S, (w - s.U * s.S) / 2, h - Ground * s.S)));
                Signs(dc, s, k, t);
                dc.Pop();
            }
            if (dark) dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, w, h));
            if (dark && !place) Glyphs();
            double z = Math.Max(w / 568, h / 420);
            dc.PushTransform(Ice(new MatrixTransform(z, 0, 0, z, (w - 568 * z) / 2, h - Ground * z)));
            double top = Math.Floor(Math.Min(0, Ground - h / z));
            if (look.Place?.Scene is { } land && look.Skin?.Quiet != true) land(new Pinsel(dc) { Dark = dark, A1 = look.A, B1 = look.B }, top, t);
            else look.Skin.Scene(new Pinsel(dc), look, top, t);
            dc.Pop();
            if (dark && place)
            {
                if (shade) dc.DrawRectangle(Dim, null, new Rect(0, 0, w, h));   // sonst leuchten die Umrisse stärker als die Schrift darüber
                Glyphs();
            }
            if (!dark && shade) dc.DrawRectangle(k.Cover, null, new Rect(0, 0, w, h));
            dc.Pop();
        }

        // ---------------- Bewegtes ----------------

        static void Sky(DrawingContext dc, Scene s, Look k, bool dark, double t)
        {
            if (!dark)
                for (int i = 0; i < s.Clouds; i++)
                {
                    double span = s.U + 160, x = Frac(Rnd(i, 1) + t * (2.2 + i % 3) / span) * span - 80;
                    dc.PushTransform(Move(x, s.Top + 34 + (i * 47 % 96)));
                    dc.DrawGeometry(k.Cloud[i % 2], null, cloud);
                    dc.Pop();
                }
            Sea(dc, k, dark, 0, s, -t * 3.1, 232);
            foreach (var m in s.Islands)
            {
                double y = m.Y + Math.Sin(t * .6 + m.Phase) * 4;
                dc.PushTransform(Move(m.X, y));
                dc.DrawDrawing(m.Body);
                if (m.Swirl != null)
                {
                    var q = Matrix.Identity;
                    q.Rotate(t * 34 % 360);
                    q.Translate(0, m.SwirlY);
                    dc.PushTransform(Ice(new MatrixTransform(q)));
                    dc.DrawGeometry(null, k.SwirlWide[dark ? 1 : 0], m.Swirl);
                    dc.DrawGeometry(null, k.SwirlLine[dark ? 1 : 0], m.Swirl);
                    dc.Pop();
                }
                dc.Pop();
            }
            Sea(dc, k, dark, 1, s, -t * 6.3 - 40, 246);
            // Lichtpunkte steigen auf
            var lamp = dark ? k.DarkA : k.LightA;
            for (int i = 0, n = (int)(s.U / 34); i < n; i++)
            {
                double v = Frac(t * .035 * (1 + Rnd(i, 21)) + Rnd(i, 22)), r = 1.1 + 1.1 * Rnd(i, 23);
                int a = Level(Math.Sin(v * Math.PI) * (.55 + .45 * Math.Sin(t * 1.7 + i * 2)));
                if (a == 0) continue;
                var p = new Point(Rnd(i, 24) * s.U + Math.Sin(t * .7 + i) * 7, Ground - v * (Ground - s.Top) * .8);
                dc.DrawEllipse(lamp[a / 5], null, p, r * 2.6, r * 2.6);
                dc.DrawEllipse(lamp[a], null, p, r, r);
            }
        }

        static void Sea(DrawingContext dc, Look k, bool dark, int layer, Scene s, double shift, double y)
        {
            shift = -Frac(-shift / SeaLoop) * SeaLoop;
            dc.PushTransform(Move(shift, y));
            if (dark)
            {
                dc.DrawGeometry(black, null, s.Sea);
                dc.DrawGeometry(null, k.SeaLine[layer], s.Sea);
            }
            else dc.DrawGeometry(k.Sea[layer], null, s.Sea);
            dc.Pop();
        }

        static void Wild(DrawingContext dc, Scene s, Look k, bool dark, double t)
        {
            // Krater glüht langsam auf und ab
            double heat = .62 + .22 * Math.Sin(t * .9) + .1 * Math.Sin(t * 2.3);
            var fire = dark ? k.DarkB : k.LightB;
            var c = new Point(s.CraterX - 1, 127.5);
            dc.DrawEllipse(fire[Level(heat * .16)], null, c, 34, 17);
            dc.DrawEllipse(fire[Level(heat * .24)], null, c, 22, 9);
            dc.DrawEllipse(fire[Level(heat)], null, c, 13, 2.6);
            dc.DrawDrawing(s.Front);

            // Licht im Turm wechselt weich zwischen den beiden Farben
            double blue = Smooth(.5 + 1.3 * Math.Sin(t * .8));
            TowerLight(dc, dark ? k.DarkB : k.LightB, s.TowerX, 1 - blue);
            TowerLight(dc, dark ? k.DarkA : k.LightA, s.TowerX, blue);

            if (!dark)
                for (int i = 0; i < 3; i++)
                {
                    double u = Frac(t * .055 + i * .37);
                    int a = Level(Math.Sin(u * Math.PI));
                    if (a == 0) continue;
                    dc.PushTransform(Move(u * (s.U + 240) - 60, s.Top + 40 + i * 46));
                    dc.DrawGeometry(null, k.Wind[a], gust);
                    dc.Pop();
                }
            for (int g = 0; g < s.Grass.Length; g++)
            {
                var brush = dark ? k.DarkGrass[g] : k.Grass[g];
                dc.DrawGeometry(brush, null, Blades(s.Grass[g], t));
            }
        }

        static void TowerLight(DrawingContext dc, Brush[] b, double x, double a)
        {
            if (Level(a) == 0) return;
            dc.DrawRectangle(b[Level(a * .16)], null, new Rect(x - 5, 104, 10, 96));
            dc.DrawRectangle(b[Level(a)], null, new Rect(x - 1.4, 106, 2.8, 92));
            var top = new Point(x, 80);
            dc.DrawEllipse(b[Level(a * .1)], null, top, 17, 17);
            dc.DrawEllipse(b[Level(a * .22)], null, top, 9, 9);
            dc.DrawEllipse(b[Level(a)], null, top, 3.8, 3.8);
        }

        /// <summary>Alle Halme einer Farbe als eine Geometrie.</summary>
        static Geometry Blades(Blade[] blades, double t)
        {
            var g = new StreamGeometry { FillRule = FillRule.Nonzero };
            using (var c = g.Open())
                foreach (var b in blades)
                {
                    double sway = (Math.Sin(t * 1.6 + b.Phase) + .35 * Math.Sin(t * 2.9 + b.Phase * 1.9)) * b.H * .24;
                    double mid = Ground - b.H * .6;
                    c.BeginFigure(new Point(b.X - 1.5, Ground + 2), true, true);
                    c.QuadraticBezierTo(new Point(b.X - 1 + sway * .3, mid), new Point(b.X + sway, Ground - b.H), false, false);
                    c.QuadraticBezierTo(new Point(b.X + 1.3 + sway * .3, mid), new Point(b.X + 1.5, Ground + 2), false, false);
                }
            g.Freeze();
            return g;
        }

        static void Dusk(DrawingContext dc, Scene s, Look k, bool dark, double t)
        {
            if (dark) dc.DrawDrawing(s.Front);
            int n = (int)(s.U / (dark ? 40 : 15));
            double rise = (Ground - s.Top) * .92;
            for (int i = 0; i < n; i++)
            {
                double u = Frac(t * .05 * (1 + Rnd(i, 1)) + Rnd(i, 2)), q = 4 + 10 * Rnd(i, 3) * (1 - u), x = Rnd(i, 7) * s.U;
                double a = Math.Sin(u * Math.PI);
                if (dark) a *= Middle(x / s.U);
                int l = Level(a);
                if (l == 0) continue;
                bool first = Rnd(i, 5) > .35;
                dc.DrawRectangle(k.Ash[l], (first ? k.SquareA : k.SquareB)[dark ? 1 : 0][l], new Rect(x, Ground - u * rise, q, q));
            }
        }

        /// <summary>Dunkel-Modus: Schriftzeichen steigen langsam auf, hinter der Mitte schwach, an den Seiten kräftiger. Je Farbe und Stufe eine Geometrie.</summary>
        static void Signs(DrawingContext dc, Scene s, Look k, double t)
        {
            if (!GameLook.Signs) return;
            double high = Ground - s.Top;
            int cols = Math.Max(6, (int)Math.Round(s.U / 38)), rows = Math.Max(4, (int)Math.Round(high / 51));
            var geo = new StreamGeometry[2 * (Steps + 1)];
            var ctx = new StreamGeometryContext[geo.Length];
            for (int c = 0; c < cols; c++)
            {
                double size = 16 + 9 * Rnd(c, 3), speed = .012 * (1 + .6 * Rnd(c, 2)), mid = 20 + c * (s.U - 40) / (cols - 1), side = Middle(mid / s.U);
                for (int j = 0; j < rows; j++)
                {
                    double v = Frac((double)j / rows + t * speed + Rnd(c, 8));
                    double a = (.3 + .7 * Rnd(c * 7 + j, 4)) * Math.Min(1, 1.7 * Math.Sin(v * Math.PI)) * (.7 + .3 * Math.Sin(t * 1.1 + c * 2 + j)) * side;
                    int l = Level(a);
                    if (l == 0) continue;
                    int at = ((c + j) % 3 == 0 ? Steps + 1 : 0) + l;
                    if (geo[at] == null) ctx[at] = (geo[at] = new StreamGeometry()).Open();
                    k.Signs[(c * 3 + j) % k.Signs.Length].Write(ctx[at], mid - size / 2, Ground - v * (high + size) , size / 10);
                }
            }
            for (int i = 0; i < geo.Length; i++)
            {
                if (geo[i] == null) continue;
                ctx[i].Close();
                geo[i].Freeze();
                int l = i % (Steps + 1);
                bool b = i > Steps;
                if (l >= 7) dc.DrawGeometry(null, (b ? k.HaloB : k.HaloA)[l], geo[i]);
                dc.DrawGeometry(null, (b ? k.SignB : k.SignA)[l], geo[i]);
            }
        }

        /// <summary>1 an den Seiten, schwach in der Mitte, wo die Schrift steht.</summary>
        static double Middle(double u) => .3 + .7 * Smooth((Math.Abs(u - .5) * 2 - .42) / .5);

        // ---------------- Farben, Pinsel und Stifte je Stil ----------------

        sealed class Look
        {
            /// <summary>Key = Stil, Site = Stil und Welt.</summary>
            public string Key, Site;
            public Color A, B;
            public Brush Cover;
            public Sign[] Signs;
            public Brush[] LightA, LightB, DarkA, DarkB, Cloud, Sea, Grass, DarkGrass, Ash;
            public Pen[] SignA, SignB, HaloA, HaloB, Wind, SwirlWide, SwirlLine, SeaLine;
            public Pen[][] SquareA, SquareB;
        }

        static readonly Dictionary<string, Look> looks = new Dictionary<string, Look>();
        static readonly Brush black = Fill("#030506");

        static Look LookOf(GameLook look)
        {
            var g = look.Style;
            string key = g.Key ?? "", site = look.Site;
            if (looks.TryGetValue(site, out var k)) return k;
            k = new Look { Key = key, Site = site, A = look.A, B = look.B, Signs = Array.ConvertAll(g.Glyphs ?? new string[0], d => new Sign(d)) };
            if (k.Signs.Length == 0) k.Signs = new[] { new Sign("M 5,2 L 8,5 L 5,8 L 2,5 Z") };
            // Abdeckung für die Lesbarkeit: oben am dichtesten, unten bleibt mehr Stimmung
            k.Cover = GameSkin.Of(key) is { } skin ? Shade(skin.Cover.Top, skin.Cover.Mid, skin.Cover.Low) : key == "himmel" ? Shade(.64, .58, .60) : key == "wild" ? Shade(.60, .54, .53) : Shade(.55, .54, .52);
            k.LightA = Fade(k.A, .85); k.LightB = Fade(k.B, .85);
            k.DarkA = Fade(k.A, .33); k.DarkB = Fade(k.B, .38);
            k.SignA = Fade(k.A, .32, 2.1); k.SignB = Fade(k.B, .34, 2.1);
            k.HaloA = Fade(k.A, .05, 6); k.HaloB = Fade(k.B, .05, 6);
            k.Cloud = new[] { Fill("#1EFFFFFF"), Fill("#14FFFFFF") };
            k.Sea = new[] { Fill("#20D8FFF0"), Fill("#2AE4FFF2") };
            k.SeaLine = new[] { Line(With(k.A, .14), 1.3), Line(With(k.A, .24), 1.5) };
            k.SwirlWide = new[] { Line(With(k.A, .2), 5), Line(With(k.A, .06), 5) };
            k.SwirlLine = new[] { Line(With(k.A, .8), 1.7), Line(With(k.A, .3), 1.7) };
            k.Wind = Fade(Colors.White, .2, 1.6);
            k.Grass = new[] { Fill("#2F5633"), Fill("#3F6D3A"), Fill("#58914A"), Fill("#6FA352") };
            k.DarkGrass = new[] { Fill(With(k.B, .13)), Fill(With(k.B, .22)), Fill(With(k.B, .32)), Fill(With(k.A, .28)) };
            k.Ash = Fade(Hex("#0A0610"), .9);
            k.SquareA = new[] { Fade(k.A, .75, 1.1), Fade(k.A, .32, 1.1) };
            k.SquareB = new[] { Fade(k.B, .8, 1.1), Fade(k.B, .4, 1.1) };
            return looks[site] = k;
        }

        static Brush Shade(double top, double mid, double low) => Ice(new LinearGradientBrush(new GradientStopCollection
        {
            new GradientStop(With(Colors.Black, top), 0), new GradientStop(With(Colors.Black, mid), .55), new GradientStop(With(Colors.Black, low), 1)
        }, new Point(0, 0), new Point(0, 1)));

        /// <summary>Deckkraft in Stufen statt PushOpacity: 0 bis Steps.</summary>
        static Brush[] Fade(Color c, double max)
        {
            var r = new Brush[Steps + 1];
            for (int i = 0; i <= Steps; i++) r[i] = Fill(With(c, max * i / Steps));
            return r;
        }

        static Pen[] Fade(Color c, double max, double width)
        {
            var r = new Pen[Steps + 1];
            for (int i = 0; i <= Steps; i++) r[i] = Line(With(c, max * i / Steps), width);
            return r;
        }

        // ---------------- Festes je Größe ----------------

        struct Blade { public double X, H, Phase; }

        sealed class Island
        {
            public double X, Y, Phase, SwirlY;
            public Drawing Body;
            public Geometry Swirl;
        }

        sealed class Scene
        {
            /// <summary>Maßstab, Breite und Oberkante in Einheiten.</summary>
            public double S, U, Top;
            public double CraterX, TowerX;
            public int Clouds;
            public Drawing Back, Front;
            public Geometry Sea;
            public Island[] Islands;
            public Blade[][] Grass;
            public long Used;
        }

        static readonly Dictionary<(string, bool, int, int), Scene> scenes = new Dictionary<(string, bool, int, int), Scene>();
        static long clock;

        static Scene SceneOf(Look k, bool dark, double w, double h, bool own)
        {
            int w4 = (int)Math.Ceiling(Math.Min(w, 8000) / 4), h4 = (int)Math.Ceiling(Math.Min(h, 8000) / 4);
            var key = (k.Site, dark, w4, h4);
            if (!scenes.TryGetValue(key, out var s))
            {
                if (scenes.Count >= MaxScenes)
                {
                    var old = key; long min = long.MaxValue;
                    foreach (var e in scenes) if (e.Value.Used < min) { min = e.Value.Used; old = e.Key; }
                    scenes.Remove(old);
                }
                double W = w4 * 4, H = h4 * 4, scale = Math.Max(.6, Math.Min(1.4, Math.Min(H / Ground, W / 400)));
                s = new Scene { S = scale, U = W / scale, Top = Ground - H / scale };
                if (own) { }   // malt sich selbst (Skinned)
                else if (k.Key == "himmel") BuildSky(s, k, dark);
                else if (k.Key == "wild") BuildWild(s, k, dark);
                else if (k.Key == "zwie") BuildDusk(s, k, dark);
                else s.Back = Record(dc => dc.DrawRectangle(Brushes.Black, null, All(s)));
                scenes[key] = s;
            }
            s.Used = ++clock;
            return s;
        }

        static Rect All(Scene s) => new Rect(-8, s.Top - 8, s.U + 16, Ground - s.Top + 16);

        // ---- Tears of the Kingdom ----
        const double SeaLoop = 132;

        static void BuildSky(Scene s, Look k, bool dark)
        {
            double U = s.U;
            s.Clouds = Math.Max(3, (int)(U / 130));
            s.Sea = Path(c =>
            {
                double x = -8;
                c.BeginFigure(new Point(x, 40), true, true);
                c.LineTo(new Point(x, 0), false, false);
                while (x < U + SeaLoop + 8)
                    foreach (var (dx, dy) in new[] { (40.0, -4.0), (28, 3), (36, -3), (28, 4) })
                    {
                        x += dx;
                        c.ArcTo(new Point(x, dy == 4 ? 0 : dy), new Size(dx * .62, dx * .5), 0, false, SweepDirection.Clockwise, true, false);
                    }
                c.LineTo(new Point(x, 40), false, false);
            });
            s.Back = Record(dc =>
            {
                if (dark) { dc.DrawRectangle(Brushes.Black, null, All(s)); return; }
                dc.DrawRectangle(Down(s.Top, Ground, ("#0B2B2F", 0), ("#1B5450", .5), ("#4C8270", .85), ("#6B9A7C", 1)), null, All(s));
                dc.DrawEllipse(Halo("#5CC8FFE4", "#00C8FFE4"), null, new Point(U * .72, 118), 190, 120);
                // Ferne Inseln im Dunst
                var haze = Fill("#3A7468");
                for (int i = 0, n = (int)(U / 75); i < n; i++)
                {
                    double r = 9 + 9 * Rnd(i, 31), x = (i + .2 + .6 * Rnd(i, 32)) * U / n, y = 112 + 46 * Rnd(i, 33);
                    dc.DrawGeometry(haze, null, Path(c => { Box(c, x - r - 1, y - 2, 2 * r + 2, 4, 2); Shape(c, true, Rock(x, y, r, i + 40)); }));
                }
            });

            // Vorlage mit 568 Einheiten; Abstände passen sich an, die Inseln selbst nicht
            var plan = new[] { (70.0, 192.0, 44.0), (180, 226, 28), (328, 206, 58), (500, 172, 54), (582, 226, 30) };
            int times = Math.Max(1, (int)Math.Round(U / 568));
            double part = U / times;
            var list = new List<Island>();
            for (int p = 0; p < times; p++)
                for (int i = 0; i < plan.Length; i++)
                {
                    var (x, y, r) = plan[i];
                    r *= Math.Max(.82, Math.Min(1, part / 520));
                    bool gate = i % 2 == 0;
                    list.Add(new Island
                    {
                        X = (p + x / 568) * part, Y = y + (p % 2) * 6, Phase = i * 1.4 + p, SwirlY = -7 - r * .27,
                        Body = IslandBody(r, i + p * 5, gate, k, dark), Swirl = gate ? Swirl(r * .25) : null
                    });
                }
            s.Islands = list.ToArray();
        }

        static Point[] Rock(double x, double y, double r, int seed)
        {
            var p = new Point[11];
            p[0] = new Point(x - r, y); p[1] = new Point(x + r, y);
            for (int j = 1; j <= 9; j++)
            {
                double u = 1 - j / 10.0, deep = Math.Sin(u * Math.PI);
                p[j + 1] = new Point(x - r + 2 * r * u, y + 3 + deep * r * (.34 + .34 * deep + .4 * Rnd(j + seed * 9, 1)));
            }
            return p;
        }

        static Drawing IslandBody(double r, int seed, bool gate, Look k, bool dark) => Record(dc =>
        {
            var rock = Rock(0, 0, r, seed);
            Geometry body = Path(c =>
            {
                Shape(c, true, rock);
                for (int j = 0; j < 3; j++) // Bröckchen darunter
                {
                    double q = 2 + 2.6 * Rnd(j, seed + 3), a = (j - 1) * r * .5 + 5 * Rnd(j, seed), b = r * (.86 + .2 * Rnd(j, seed + 7)) - Math.Abs(j - 1) * r * .24 + 8;
                    Shape(c, true, new Point(a - q, b - q * .5), new Point(a + q, b - q * .6), new Point(a + q * .5, b + q * .6), new Point(a - q * .3, b + q));
                }
            });
            Geometry turf = Path(c => Box(c, -r - 2, -5, 2 * r + 4, 8, 4));
            double a0 = r * .3, foot = -4, high = -7 - r * .27;
            Geometry arch = Path(c =>
            {
                c.BeginFigure(new Point(-a0, foot), false, false);
                c.LineTo(new Point(-a0, high), true, false);
                c.ArcTo(new Point(a0, high), new Size(a0, a0), 0, false, SweepDirection.Clockwise, true, false);
                c.LineTo(new Point(a0, foot), true, false);
            });
            double tx = r * (gate ? .7 : -.25), tall = gate ? 12 : 17;
            Geometry trunk = Path(c => Shape(c, true, new Point(tx - 1.2, -4), new Point(tx - .8, -tall), new Point(tx + .8, -tall), new Point(tx + 1.2, -4)));
            Geometry crown = Path(c => { Disc(c, tx, -tall - 5, 6.4); Disc(c, tx - 5, -tall - 1, 4.6); Disc(c, tx + 5.4, -tall - 1.4, 4.4); });

            if (dark)
            {
                var all = Group(body, turf, trunk, crown);
                Edge(dc, all, k.B, 1);
                dc.DrawGeometry(black, null, all);
                if (gate) Edge(dc, arch, k.B, .5);
                return;
            }
            dc.DrawGeometry(Down(0, r, ("#46655A", 0), ("#264139", .45), ("#152B26", 1)), null, body);
            // Flächen im Fels, abwechselnd im Licht und im Schatten
            foreach (int odd in new[] { 0, 1 })
                dc.DrawGeometry(Fill(odd == 0 ? "#16FFFFFF" : "#26000000"), null, Path(c =>
                {
                    for (int j = 2 + odd; j < 10; j += 2)
                        Shape(c, true, new Point(rock[j].X * .96, 2), new Point(rock[j + 1].X * .96, 2), rock[j + 1], rock[j]);
                }));
            dc.DrawGeometry(Fill("#3E6E45"), null, Path(c =>
            {
                for (double x = -r + 3; x < r - 4; x += 7) Shape(c, true, new Point(x, 1), new Point(x + 6, 1), new Point(x + 3, 5 + 5 * Rnd((int)(x + r), seed)));
            }));
            dc.DrawGeometry(Fill("#54693F"), null, trunk);
            dc.DrawGeometry(Fill("#4B8752"), null, crown);
            dc.DrawGeometry(Fill("#5F9A55"), null, turf);
            dc.DrawGeometry(Fill("#40D8FFA8"), null, Path(c => Box(c, -r, -4.6, 2 * r, 2, 1)));
            if (gate)
            {
                dc.DrawGeometry(null, Line(Hex("#6E5526"), 5, false), arch);
                dc.DrawGeometry(null, Line(Hex("#C9A85C"), 3, false), arch);
            }
            if (!gate || r < 50) return;
            // Wasserfall
            dc.DrawRectangle(Down(0, 58, ("#90CFFFF0", 0), ("#50CFFFF0", .5), ("#00CFFFF0", 1)), null, new Rect(-r * .72, -3, 4, 61));
        });

        static Geometry Swirl(double r) => Path(c =>
        {
            c.BeginFigure(new Point(0, 0), false, false);
            for (int q = 1; q < 34; q++) c.LineTo(new Point(Math.Cos(q * .4) * r * q / 33, Math.Sin(q * .4) * r * q / 33), true, true);
        });

        static readonly Geometry cloud = Path(c =>
        {
            c.BeginFigure(new Point(-58, 0), true, true);
            foreach (var (x, y, r) in new[] { (-37.0, -9.0, 13.0), (-6, -16, 19), (32, -9, 23), (58, 0, 15) })
                c.ArcTo(new Point(x, y), new Size(r, r * .8), 0, false, SweepDirection.Clockwise, false, false);
        });

        // ---- Breath of the Wild ----

        static void BuildWild(Scene s, Look k, bool dark)
        {
            double U = s.U;
            s.CraterX = U * .4;
            s.TowerX = U * .8;
            var far = Range(s.CraterX + 48, new[] { (-22.0, 158.0), (0, 138), (30, 160) }, U, 34, 148, 166, 60);
            var near = Range(s.CraterX, new[] { (-104.0, 180.0), (-66, 152), (-54, 155), (-22, 125), (-14, 128), (-3, 131), (9, 128), (16, 121), (21, 120), (36, 138), (48, 145), (74, 170) }, U, 58, 148, 178, 80);
            Geometry farShape = Land(far), nearShape = Land(near);
            Geometry tower = Path(c =>
            {
                double x = s.TowerX;
                Shape(c, true, new Point(x - 4.5, 96), new Point(x + 4.5, 96), new Point(x + 6.5, 224), new Point(x - 6.5, 224));
                Shape(c, true, new Point(x - 11, 84), new Point(x + 11, 84), new Point(x + 18, 98), new Point(x - 18, 98));
                Shape(c, true, new Point(x - 1, 80), new Point(x + 1, 80), new Point(x + 2.5, 85), new Point(x - 2.5, 85));
                foreach (var y in new[] { 126.0, 152, 178 }) Box(c, x - 9, y, 18, 3.4, 1);
                Shape(c, true, new Point(x - 14, 224), new Point(x - 6, 202), new Point(x + 6, 202), new Point(x + 14, 224));
            });
            Geometry hill = Path(c =>
            {
                c.BeginFigure(new Point(-8, 270), true, true);
                c.LineTo(new Point(-8, 208), true, false);
                c.QuadraticBezierTo(new Point(U * .26, 178), new Point(U * .58, 216), true, true);
                c.QuadraticBezierTo(new Point(U * .8, 236), new Point(U + 8, 196), true, true);
                c.LineTo(new Point(U + 8, 270), true, false);
            });
            Geometry trees = Path(c =>
            {
                foreach (var (u, y, q) in new[] { (.05, 210.0, 1.0), (.085, 207, .75), (.13, 206, 1.1), (.55, 219, .7), (.585, 221, .95), (.925, 217, 1.15), (.965, 211, .85) })
                    for (int j = 0; j < 3; j++)
                    {
                        double x = u * U, b = y - j * 7 * q, r = (8 - 2 * j) * q;
                        Shape(c, true, new Point(x - r, b), new Point(x, b - 12 * q), new Point(x + r, b));
                    }
            });
            Geometry front = Path(c =>
            {
                c.BeginFigure(new Point(-8, 270), true, true);
                c.LineTo(new Point(-8, 226), true, false);
                c.QuadraticBezierTo(new Point(U * .4, 252), new Point(U + 8, 224), true, true);
                c.LineTo(new Point(U + 8, 270), true, false);
            });

            s.Back = Record(dc =>
            {
                if (dark) { dc.DrawRectangle(Brushes.Black, null, All(s)); return; }
                dc.DrawRectangle(Down(s.Top, 196, ("#16303E", 0), ("#3E6A78", .55), ("#A98C74", .82), ("#D9A06C", 1)), null, All(s));
                dc.DrawGeometry(Down(130, 190, ("#5B7F88", 0), ("#7F8C86", 1)), null, farShape);
                dc.DrawGeometry(Down(118, 200, ("#2F505C", 0), ("#3B5C62", 1)), null, nearShape);
                dc.DrawGeometry(Fill("#18FFE2B8"), null, Path(c => Sides(c, near)));
            });
            // Vor dem Glühen des Kraters: Kraterrand, Turm, Wiese
            s.Front = Record(dc =>
            {
                if (dark)
                {
                    Edge(dc, farShape, k.A, .35);
                    dc.DrawGeometry(black, null, farShape);
                    Edge(dc, nearShape, k.B, 1);
                    dc.DrawGeometry(black, null, nearShape);
                    Edge(dc, tower, k.B, .9);
                    dc.DrawGeometry(black, null, tower);
                    var low = Group(hill, trees);
                    Edge(dc, low, k.B, .55);
                    dc.DrawGeometry(black, null, low);
                    return;
                }
                dc.DrawGeometry(Fill("#1B2F33"), null, tower);
                dc.DrawGeometry(Fill("#1D3B33"), null, trees);
                dc.DrawGeometry(Down(190, 250, ("#31594A", 0), ("#234236", 1)), null, hill);
                dc.DrawGeometry(Fill("#1C3A2A"), null, front);
            });

            // Halme: an den Seiten hoch, unter der Schrift in der Mitte kurz
            int groups = dark ? k.DarkGrass.Length : k.Grass.Length, count = (int)(U / 3.7);
            var sets = new List<Blade>[groups];
            for (int g = 0; g < groups; g++) sets[g] = new List<Blade>();
            for (int i = 0; i < count; i++)
            {
                double x = (i + .5 * Rnd(i, 9)) * 3.7, e = Math.Abs(x / U - .5) * 2;
                sets[(i * 3 + i / 5) % groups].Add(new Blade { X = x, H = 8 + 11 * Rnd(i, 2) + 20 * Math.Pow(e, 3), Phase = x / 568 * 9 });
            }
            s.Grass = Array.ConvertAll(sets, l => l.ToArray());
        }

        /// <summary>Bergkette: ein festes Stück um cx, nach außen abwechselnd Gipfel und Tal, bis die Seite voll ist.</summary>
        static List<Point> Range(double cx, (double X, double Y)[] core, double U, double step, double peak, double valley, int seed)
        {
            var p = new List<Point>();
            foreach (var (x, y) in core) p.Add(new Point(cx + x, y));
            for (int dir = -1; dir <= 1; dir += 2)
            {
                double x = dir < 0 ? p[0].X : p[p.Count - 1].X;
                bool up = true;
                for (int i = 0; dir < 0 ? x > -20 : x < U + 20; i++, up = !up)
                {
                    x += dir * step * (.8 + .5 * Rnd(i, seed + dir));
                    var q = new Point(x, up ? peak + 16 * (Rnd(i, seed + 5 + dir) - .5) : valley + 8 * (Rnd(i, seed + 9 + dir) - .5));
                    if (dir < 0) p.Insert(0, q); else p.Add(q);
                }
            }
            return p;
        }

        static Geometry Land(List<Point> top) => Path(c =>
        {
            c.BeginFigure(new Point(top[0].X, 270), true, true);
            foreach (var p in top) c.LineTo(p, true, false);
            c.LineTo(new Point(top[top.Count - 1].X, 270), true, false);
        });

        /// <summary>Beleuchtete rechte Seiten der Gipfel.</summary>
        static void Sides(StreamGeometryContext c, List<Point> top)
        {
            for (int i = 1; i < top.Count - 1; i++)
            {
                Point a = top[i], b = top[i + 1];
                if (a.Y > top[i - 1].Y || b.Y - a.Y < 9) continue;
                Shape(c, true, a, b, new Point(b.X - (b.X - a.X) * .2, b.Y + 10), new Point(a.X + (b.X - a.X) * .16, a.Y + (b.Y - a.Y) * .55));
            }
        }

        static readonly Geometry gust = Path(c =>
        {
            c.BeginFigure(new Point(-120, 0), false, false);
            c.BezierTo(new Point(-72, -13), new Point(-40, 11), new Point(0, 0), true, true);
            c.BezierTo(new Point(18, -8), new Point(6, -19), new Point(-3, -11), true, true);
        });

        // ---- Twilight Princess ----

        static void BuildDusk(Scene s, Look k, bool dark)
        {
            double U = s.U, castleX = Math.Max(118, U * .34), sunX = U * .79;
            var far = Range(U * .62, new[] { (-30.0, 190.0), (0, 176), (34, 192) }, U, 46, 180, 194, 20);
            var ground = Range(castleX + 150, new[] { (-20.0, 213.0), (20, 209) }, U, 62, 206, 217, 30);
            Geometry farShape = Land(far), low = Land(ground), castle = Castle(castleX, 1);
            if (U > 860) castle = Group(castle, Castle(U * .9, .55));
            Geometry windows = Path(c =>
            {
                foreach (var (x, y) in new[] { (-61.5, 160.0), (-1.5, 138), (-1.5, 158), (56.5, 160), (-101, 178), (-34, 188), (30, 188) }) Box(c, castleX + x, y, 3, 8, 1.4);
            });

            void Paint(DrawingContext dc)
            {
                var sun = new Point(sunX, 166);
                if (dark)
                {
                    Edge(dc, new EllipseGeometry(sun, 26, 26), k.B, .6);
                    dc.DrawEllipse(black, null, sun, 26, 26);
                    Edge(dc, farShape, k.A, .35);
                    dc.DrawGeometry(black, null, farShape);
                    var all = Group(castle, low);
                    Edge(dc, all, k.B, 1);
                    dc.DrawGeometry(black, null, all);
                    dc.DrawGeometry(Fill(With(k.A, .33)), null, windows);
                    return;
                }
                dc.DrawRectangle(Down(s.Top, 214, ("#1C1226", 0), ("#43252C", .42), ("#8A5033", .78), ("#C27F43", 1)), null, All(s));
                dc.DrawEllipse(Halo("#90FFC98A", "#00FFB070"), null, sun, 96, 84);
                dc.DrawEllipse(Fill("#E0AE78"), null, sun, 26, 26);
                dc.DrawGeometry(Fill("#59301F30"), null, Path(c =>
                {
                    for (int i = 0; i < 6; i++) // schmale Wolken, eine zieht vor der Sonne vorbei
                    {
                        double x = i == 0 ? sunX - 58 : Rnd(i, 51) * U - 40, y = i == 0 ? 170 : 104 + 62 * Rnd(i, 52), l = 70 + 60 * Rnd(i, 53);
                        Box(c, x, y, l, 3.2, 1.6); Box(c, x + l * .3, y + 3.2, l * .8, 2.6, 1.3);
                    }
                }));
                dc.DrawGeometry(Down(172, 215, ("#4C2A2D", 0), ("#6E3F30", 1)), null, farShape);
                dc.DrawGeometry(null, Line(Hex("#50FFB469"), 2), castle);
                dc.DrawGeometry(Down(70, 210, ("#1A0F1C", 0), ("#241420", 1)), null, castle);
                dc.DrawGeometry(Fill("#40FFB050"), Line(Hex("#30FFB050"), 4), windows);
                dc.DrawGeometry(Fill("#F0BC72"), null, windows);
                dc.DrawGeometry(Fill("#170D19"), null, low);
            }

            if (dark) { s.Back = Record(dc => dc.DrawRectangle(Brushes.Black, null, All(s))); s.Front = Record(Paint); }
            else s.Back = Record(Paint);
        }

        /// <summary>Burg mit Zinnen und einer Bogenbrücke nach rechts. Mitte bei x, q = Größe (Fuß bei y = 212).</summary>
        static Geometry Castle(double x, double q)
        {
            Point P(double a, double b) => new Point(x + a * q, 212 + (b - 212) * q);
            return Path(c =>
            {
                void Tower(double l, double w, double top, double tip, double low)
                {
                    Shape(c, true, P(l, top), P(l + w, top), P(l + w, low), P(l, low));
                    Shape(c, true, P(l - 3, top + 1), P(l + w / 2, tip), P(l + w + 3, top + 1));
                    Shape(c, true, P(l + w / 2 - .7, tip - 7), P(l + w / 2 + .7, tip - 7), P(l + w / 2 + .9, tip + 4), P(l + w / 2 - .9, tip + 4));
                }
                void Wall(double l, double w, double top)
                {
                    Shape(c, true, P(l, top), P(l + w, top), P(l + w, 222), P(l, 222));
                    for (double a = l + 1; a + 4 <= l + w; a += 8) Shape(c, true, P(a, top - 4), P(a + 4, top - 4), P(a + 4, top + 1), P(a, top + 1));
                }
                Tower(-18, 36, 128, 72, 222); Tower(-27, 9, 144, 124, 222); Tower(18, 9, 140, 118, 222);
                Tower(-74, 28, 150, 106, 222); Tower(46, 24, 150, 116, 222); Tower(-106, 13, 171, 142, 222);
                Wall(-94, 22, 182); Wall(-47, 30, 176); Wall(17, 30, 178);
                Shape(c, true, P(-160, 224), P(-124, 200), P(-108, 194), P(70, 198), P(104, 206), P(150, 224));
                // Brücke mit runden Bögen
                c.BeginFigure(P(68, 190), true, true);
                c.LineTo(P(184, 190), true, false);
                c.LineTo(P(184, 230), true, false);
                for (int i = 3; i >= 0; i--)
                {
                    double r = 74 + i * 27 + 22, l = 74 + i * 27;
                    c.LineTo(P(r, 230), true, false);
                    c.LineTo(P(r, 206), true, false);
                    c.ArcTo(P(l, 206), new Size(11 * q, 11 * q), 0, false, SweepDirection.Counterclockwise, true, false);
                    c.LineTo(P(l, 230), true, false);
                }
                c.LineTo(P(68, 230), true, false);
                Tower(180, 11, 178, 160, 226);
            });
        }

        // ---------------- Schriftzeichen ----------------

        /// <summary>Ein Zeichen auf 10 × 10, zerlegt, damit viele in eine Geometrie passen.</summary>
        sealed class Sign
        {
            readonly List<(char Op, Point P, Point Q, Point R, bool Flag, bool Way)> ops = new List<(char, Point, Point, Point, bool, bool)>();

            public Sign(string data)
            {
                foreach (var f in PathGeometry.CreateFromGeometry(Geometry.Parse(data)).Figures)
                {
                    ops.Add(('M', f.StartPoint, default, default, f.IsClosed, false));
                    foreach (var g in f.Segments)
                        switch (g)
                        {
                            case LineSegment l: Add('L', l.Point); break;
                            case PolyLineSegment l: foreach (var p in l.Points) Add('L', p); break;
                            case BezierSegment b: Add('C', b.Point1, b.Point2, b.Point3); break;
                            case PolyBezierSegment b: for (int i = 0; i + 2 < b.Points.Count; i += 3) Add('C', b.Points[i], b.Points[i + 1], b.Points[i + 2]); break;
                            case ArcSegment a: ops.Add(('A', a.Point, new Point(a.Size.Width, a.Size.Height), default, a.IsLargeArc, a.SweepDirection == SweepDirection.Clockwise)); break;
                        }
                }
            }

            void Add(char op, Point p, Point q = default, Point r = default) => ops.Add((op, p, q, r, false, false));

            public void Write(StreamGeometryContext c, double x, double y, double z)
            {
                Point At(Point p) => new Point(x + p.X * z, y + p.Y * z);
                foreach (var o in ops)
                    switch (o.Op)
                    {
                        case 'M': c.BeginFigure(At(o.P), false, o.Flag); break;
                        case 'L': c.LineTo(At(o.P), true, true); break;
                        case 'C': c.BezierTo(At(o.P), At(o.Q), At(o.R), true, true); break;
                        case 'A': c.ArcTo(At(o.P), new Size(o.Q.X * z, o.Q.Y * z), 0, o.Flag, o.Way ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, true); break;
                    }
            }
        }

        // ---------------- Kleinkram ----------------

        static double Rnd(double i, double s) { var v = Math.Sin(i * 127.1 + s * 311.7) * 43758.5453; return v - Math.Floor(v); }
        static double Frac(double v) => v - Math.Floor(v);
        static double Clamp(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static double Smooth(double v) { v = Clamp(v); return v * v * (3 - 2 * v); }
        static int Level(double a) => (int)Math.Round(Clamp(a) * Steps);
        static T Ice<T>(T f) where T : Freezable { f.Freeze(); return f; }
        static Transform Move(double x, double y) => Ice(new TranslateTransform(x, y));
        static Color Hex(string c) => (Color)ColorConverter.ConvertFromString(c);
        static Color With(Color c, double a) => Color.FromArgb((byte)Math.Round(255 * Clamp(a)), c.R, c.G, c.B);
        static Brush Fill(Color c) => Ice(new SolidColorBrush(c));
        static Brush Fill(string c) => Fill(Hex(c));
        static Pen Line(Color c, double width, bool round = true)
        {
            var cap = round ? PenLineCap.Round : PenLineCap.Flat;
            return Ice(new Pen(Fill(c), width) { StartLineCap = cap, EndLineCap = cap, LineJoin = PenLineJoin.Round });
        }

        /// <summary>Senkrechter Verlauf zwischen zwei Höhen.</summary>
        static Brush Down(double y0, double y1, params (string C, double At)[] stops)
        {
            var b = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, y0), EndPoint = new Point(0, y1) };
            foreach (var (c, at) in stops) b.GradientStops.Add(new GradientStop(Hex(c), at));
            return Ice(b);
        }

        static Brush Halo(string inside, string outside) => Ice(new RadialGradientBrush(Hex(inside), Hex(outside)));

        /// <summary>Leuchtkante ohne Effekte: drei Striche. Die Form danach füllen, dann bleibt nur die äußere Hälfte stehen.</summary>
        static void Edge(DrawingContext dc, Geometry g, Color c, double power)
        {
            dc.DrawGeometry(null, Line(With(c, .045 * power), 15), g);
            dc.DrawGeometry(null, Line(With(c, .075 * power), 8), g);
            dc.DrawGeometry(null, Line(With(c, .34 * power), 2.8), g);
        }

        static Drawing Record(Action<DrawingContext> paint)
        {
            var d = new DrawingGroup();
            using (var dc = d.Open()) paint(dc);
            return Ice(d);
        }

        static Geometry Path(Action<StreamGeometryContext> write)
        {
            var g = new StreamGeometry { FillRule = FillRule.Nonzero };
            using (var c = g.Open()) write(c);
            return Ice(g);
        }

        static Geometry Group(params Geometry[] parts)
        {
            var g = new GeometryGroup { FillRule = FillRule.Nonzero };
            foreach (var p in parts) g.Children.Add(p);
            return Ice(g);
        }

        /// <summary>Vieleck, immer im Uhrzeigersinn, damit sich überlappende Teile nicht aufheben.</summary>
        static void Shape(StreamGeometryContext c, bool closed, params Point[] p)
        {
            double area = 0;
            for (int i = 0; i < p.Length; i++) { Point a = p[i], b = p[(i + 1) % p.Length]; area += a.X * b.Y - b.X * a.Y; }
            bool turn = area < 0;
            for (int i = 0; i < p.Length; i++)
            {
                var q = p[turn ? p.Length - 1 - i : i];
                if (i == 0) c.BeginFigure(q, true, closed); else c.LineTo(q, true, false);
            }
        }

        static void Disc(StreamGeometryContext c, double x, double y, double r)
        {
            c.BeginFigure(new Point(x - r, y), true, true);
            c.ArcTo(new Point(x + r, y), new Size(r, r), 0, false, SweepDirection.Clockwise, true, true);
            c.ArcTo(new Point(x - r, y), new Size(r, r), 0, false, SweepDirection.Clockwise, true, true);
        }

        static void Box(StreamGeometryContext c, double x, double y, double w, double h, double r)
        {
            r = Math.Min(r, Math.Min(w, h) / 2);
            var z = new Size(r, r);
            c.BeginFigure(new Point(x + r, y), true, true);
            c.LineTo(new Point(x + w - r, y), true, false);
            c.ArcTo(new Point(x + w, y + r), z, 0, false, SweepDirection.Clockwise, true, false);
            c.LineTo(new Point(x + w, y + h - r), true, false);
            c.ArcTo(new Point(x + w - r, y + h), z, 0, false, SweepDirection.Clockwise, true, false);
            c.LineTo(new Point(x + r, y + h), true, false);
            c.ArcTo(new Point(x, y + h - r), z, 0, false, SweepDirection.Clockwise, true, false);
            c.LineTo(new Point(x, y + r), true, false);
            c.ArcTo(new Point(x + r, y), z, 0, false, SweepDirection.Clockwise, true, false);
        }
    }
}
