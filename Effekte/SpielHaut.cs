using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>
    /// Alles, was eine Zeichnung über die Form wissen muss (Island, Kreis, Hinweis oder Seite), in Vorschau-Einheiten (Pille 72 hoch).
    /// Act läuft bei einem Hinweis von 0 auf 1, Page beim Öffnen einer Seite, Grow einmal beim Erscheinen eines Hinweises.
    /// </summary>
    public sealed class SkinFrame
    {
        public GameLook Look;
        public double W, H, T, Act, Page, Grow = 1, Deco = 1;
        /// <summary>Sekunden seit dem Hinweis (für Welle, Dash, Ballon …); 99 = nichts unterwegs.</summary>
        public double Since = 99;
        public CornerRadius R;
        /// <summary>Mini = Kreis oder kleine Pille. Notch = klebt oben am Bildschirmrand.</summary>
        public bool Mini, Notch;
        public string Corner = "center";
        /// <summary>Links und rechts steht kein Kreis: Dort ist Platz für Ranken und Bänder.</summary>
        public bool LeftOpen = true, RightOpen = true;

        public bool Dark => Look.Dark;
        public Color A => Look.A;
        public Color B => Look.B;
        public bool Circle => Mini && W < H + 10;
        public bool Closed => !Notch;

        public static SkinFrame Of(GameLook look, double w, double h, CornerRadius r, GamePulse p, bool mini, string corner = "center") => new SkinFrame
        {
            Look = look, W = w, H = h, R = r, T = GameArt.T, Act = p.Act, Page = p.Page, Grow = p.Break, Deco = p.Deco, Since = p.At, Mini = mini, Notch = GameLook.Notch && !p.Free, Corner = corner
        };

        /// <summary>
        /// n Punkte im Uhrzeigersinn auf dem Umriss, um inset nach innen gerückt. In der Notch nur die sichtbare Kante: rechts hinunter,
        /// unten entlang, links hinauf (in einer Bildschirmecke ohne die Seite am Rand).
        /// </summary>
        public List<RimPoint> Rim(double inset, int n)
        {
            double x0 = inset, y0 = Notch ? 0 : inset, x1 = W - inset, y1 = H - inset, max = Math.Max(0, Math.Min(W, H) / 2 - inset);
            double C(double v) => Math.Max(0, Math.Min(max, v - inset));
            double tl = Notch ? 0 : C(R.TopLeft), tr = Notch ? 0 : C(R.TopRight), br = C(R.BottomRight), bl = C(R.BottomLeft);
            bool left = !Notch || Corner != "left", right = !Notch || Corner != "right";
            if (Notch && !left) { x0 = 0; bl = 0; }
            if (Notch && !right) { x1 = W; br = 0; }
            // Stücke: Länge und Punkt an der Stelle s
            var parts = new List<(double Len, Func<double, RimPoint> At)>();
            void Side(double ax, double ay, double bx, double by, double nx, double ny)
            {
                double len = Math.Abs(bx - ax) + Math.Abs(by - ay);
                if (len > 0.01) parts.Add((len, s => new RimPoint { X = ax + (bx - ax) * s / len, Y = ay + (by - ay) * s / len, Nx = nx, Ny = ny }));
            }
            void Turn(double cx, double cy, double r, double from)
            {
                if (r > 0.05) parts.Add((Math.PI / 2 * r, s => { double z = from + s / r; return new RimPoint { X = cx + Math.Cos(z) * r, Y = cy + Math.Sin(z) * r, Nx = Math.Cos(z), Ny = Math.Sin(z) }; }));
            }
            if (!Notch) { Side(x0 + tl, y0, x1 - tr, y0, 0, -1); Turn(x1 - tr, y0 + tr, tr, -Math.PI / 2); }
            if (right) Side(x1, y0 + tr, x1, y1 - br, 1, 0);
            Turn(x1 - br, y1 - br, br, 0);
            Side(x1 - br, y1, x0 + bl, y1, 0, 1);
            Turn(x0 + bl, y1 - bl, bl, Math.PI / 2);
            if (left) Side(x0, y1 - bl, x0, y0 + tl, -1, 0);
            if (!Notch) Turn(x0 + tl, y0 + tl, tl, Math.PI);

            if (parts.Count == 0) parts.Add((0.01, s => new RimPoint { X = W / 2, Y = H / 2, Ny = 1 }));   // winzige Form, während sie auf- oder zugeht
            double all = parts.Sum(p => p.Len);
            var o = new List<RimPoint>(n);
            int at = 0; double before = 0;
            for (int i = 0; i < n; i++)
            {
                double s = Closed ? all * i / n : all * i / (n - 1.0);
                while (at < parts.Count - 1 && s > before + parts[at].Len) before += parts[at++].Len;
                var q = parts[at].At(Math.Min(parts[at].Len, s - before));
                q.U = i / (double)n;
                o.Add(q);
            }
            Length = all;
            return o;
        }

        /// <summary>Länge des zuletzt gebauten Umrisses.</summary>
        public double Length;

        /// <summary>Umriss als Form (Notch: oben offen).</summary>
        public Geometry Outline(double inset) => GameArt.Outline(W, H, R, inset, Notch, Corner);
    }

    /// <summary>
    /// Ein Spiel-Stil mit eigener Zeichnung (Effekte/Spiele/…). Die ersten drei Zelda-Stile zeichnet GameArt selbst.
    /// Behind = hinter der Island, Fill = Fläche (wird auf die Form beschnitten), Rim = Rand über dem Inhalt, Gauge = Fortschrittsring,
    /// Scene = Landschaft hinter großen Seiten (568 breit, Boden bei 256, nach oben offen bis top).
    /// </summary>
    public abstract class GameSkin
    {
        static readonly Dictionary<string, GameSkin> all = new Dictionary<string, GameSkin>
        {
            ["hk"] = new HollowKnightSkin(), ["p5"] = new PersonaSkin(), ["okami"] = new OkamiSkin(),
            ["journey"] = new JourneySkin(), ["splat"] = new SplatoonSkin(), ["mc"] = new MinecraftSkin(),
            ["ww"] = new WindWakerSkin(), ["cup"] = new CupheadSkin(), ["cyber"] = new CyberpunkSkin(), ["fallout"] = new FalloutSkin(),
            ["celeste"] = new CelesteSkin(), ["hades"] = new HadesSkin(), ["mv"] = new MonumentSkin(), ["ac"] = new CrossingSkin(),
            ["oot"] = new OcarinaSkin(), ["mm"] = new MajoraSkin(), ["ss"] = new SkywardSkin(),
            ["alttp"] = new LinkToThePastSkin(), ["la"] = new LinksAwakeningSkin(), ["minish"] = new MinishSkin()
        };
        /// <summary>null = der Stil wird von GameArt gezeichnet.</summary>
        public static GameSkin Of(string key) => key != null && all.TryGetValue(key, out var s) ? s : null;

        /// <summary>Schrift; null = die normale.</summary>
        public virtual FontFamily Font => null;
        public virtual FontStyle Slant => FontStyles.Normal;
        /// <summary>Schriftgröße gegenüber der normalen Schrift.</summary>
        public virtual double FontScale => 1;
        /// <summary>Um so viel breiter läuft die Schrift.</summary>
        public virtual double Wider => 1;
        /// <summary>Zeichen für den Akku, von -7 bis 7 und -2 bis 12,6.</summary>
        public abstract string Battery { get; }
        public virtual Ink BatteryLine(GameLook look, bool full) => look.A;
        /// <summary>Der Stil malt auch im Dark Mode seine eigene Fläche und keinen wandernden Lichtpunkt.</summary>
        public virtual bool OwnDark => false;
        /// <summary>Die Form baut sich bei einem Hinweis neu auf (SkinFrame.Grow läuft von 0 bis 1).</summary>
        public virtual bool Grows => false;
        /// <summary>So viele Sekunden dauert dieses Aufbauen.</summary>
        public virtual double GrowTime => 0.75;
        /// <summary>So lange läuft der Effekt hinter der Island nach einem Hinweis (SkinFrame.Since), 0 = keiner.</summary>
        public virtual double HintTime => 0;
        /// <summary>Womit das Akku-Zeichen gefüllt ist und was darauf liegt.</summary>
        public virtual Color BatteryFill(GameLook look) => look.A;
        public virtual void BatteryMark(Pinsel x, GameLook look) { }
        /// <summary>So stark deckt Schwarz die Landschaft ab, damit Text lesbar bleibt (oben, Mitte, unten).</summary>
        public virtual (double Top, double Mid, double Low) Cover => (0.58, 0.54, 0.50);

        /// <summary>Was durch die Luft fliegt; null = steht in SpielTeilchen.cs.</summary>
        public virtual Dust Dust => null;
        /// <summary>Im Dark Mode die Landschaft abdunkeln, damit ihre Umrisse nicht heller leuchten als die Schrift darüber.</summary>
        public virtual bool Quiet => false;

        public virtual void Behind(Pinsel x, SkinFrame g) { }
        public abstract void Fill(Pinsel x, SkinFrame g);
        public abstract void Rim(Pinsel x, SkinFrame g);
        /// <summary>Fortschrittsring um den Nullpunkt: Mitte des Rings bei m, Breite w, Farbe a (0,45 = Pause).</summary>
        public abstract void Gauge(Pinsel x, GameLook look, double m, double w, double p, double t);
        public abstract void Scene(Pinsel x, GameLook look, double top, double t);

        // ---------------- Festes einmal zeichnen ----------------
        static readonly Dictionary<string, Drawing> still = new Dictionary<string, Drawing>();
        /// <summary>Festes je Schlüssel einfrieren und wiederverwenden.</summary>
        protected static void Still(Pinsel x, string key, Action<Pinsel> paint) => Freeze(x, key, paint);
        internal static void Freeze(Pinsel x, string key, Action<Pinsel> paint)
        {
            Drawing d;
            lock (still)
                if (!still.TryGetValue(key, out d))
                {
                    var g = new DrawingGroup();
                    using (var dc = g.Open()) paint(new Pinsel(dc));
                    g.Freeze();
                    if (still.Count > 60) still.Clear();
                    still[key] = d = g;
                }
            if (x.Alpha <= 0.015) return;
            if (x.Alpha < 1) x.Dc.PushOpacity(x.Alpha);
            x.Dc.DrawDrawing(d);
            if (x.Alpha < 1) x.Dc.Pop();
        }

        // ---------------- Kleine Helfer ----------------
        /// <summary>Vieleck aus x, y, x, y …</summary>
        protected static Pinsel Poly(Pinsel x, params double[] v) => Path(x.Begin(), v).Z();
        /// <summary>Offener Linienzug aus x, y, x, y …</summary>
        protected static Pinsel Trace(Pinsel x, params double[] v) => Path(x.Begin(), v);
        static Pinsel Path(Pinsel x, double[] v)
        {
            x.M(v[0], v[1]);
            for (int i = 2; i < v.Length; i += 2) x.L(v[i], v[i + 1]);
            return x;
        }
        /// <summary>Dark Mode: aktuellen Pfad schwarz füllen und leuchtend nachziehen.</summary>
        protected static void Neon(Pinsel x, Ink c, double blur = 10, double w = 1.6) { x.Fill("#030405"); x.Glow(c, blur, () => x.Line(c, w)); }
        /// <summary>Fortschrittsbogen um den Nullpunkt, oben beginnend.</summary>
        protected static Pinsel Bow(Pinsel x, double r, double p, double from = -Math.PI / 2) => x.Begin().Arc(0, 0, r, from, from + Math.Max(.001, p) * Tau);
        protected static Brush Halo(double cx, double cy, double r, params string[] c)
        {
            var b = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = new Point(cx, cy), GradientOrigin = new Point(cx, cy), RadiusX = r, RadiusY = r };
            for (int i = 0; i < c.Length; i++) b.GradientStops.Add(new GradientStop(((Ink)c[i]).C, i / (c.Length - 1.0)));
            b.Freeze();
            return b;
        }
        /// <summary>
        /// Eckige Form über der runden: füllt, was zwischen dem Vieleck (im Uhrzeigersinn) und der runden Island frei bleibt.
        /// Der Inhalt darunter bleibt, wo er ist.
        /// </summary>
        protected static Pinsel Corners(Pinsel x, SkinFrame g, double[] shape)
        {
            Path(x.Begin(), shape).Z();
            var p = g.Rim(1.5, 90);
            for (int i = p.Count - 1; i >= 0; i--) { if (i == p.Count - 1) x.M(p[i].X, p[i].Y); else x.L(p[i].X, p[i].Y); }
            if (g.Notch) x.L(g.W, 0).L(0, 0);
            return x.Z();
        }

        /// <summary>Ganze Fläche der Landschaft füllen.</summary>
        protected static void Sky(Pinsel x, double top, Brush b) => x.Begin().Box(-4, top - 4, 576, 264 - top).Fill(b);
        /// <summary>Hügelkette: f gibt die Höhe an der Stelle 0 bis 1.</summary>
        protected static Pinsel Wave(Pinsel x, Func<double, double> f, int n = 71)
        {
            x.Begin().M(-4, 262);
            for (int i = 0; i <= n; i++) x.L(568.0 * i / n, f(i / (double)n));
            return x.L(572, 262).Z();
        }
        protected static double Rnd(int i, double s = 1) => GameArt.Rnd(i, s);
        protected static double Cl(double v, double a = 0, double b = 1) => GameArt.Cl(v, a, b);
        protected static double Frac(double v) => v - Math.Floor(v);
        protected const double Tau = Pinsel.Tau;
    }

    /// <summary>
    /// Was hinter Island und Kreisen hervorschaut: Zacken, Kleckse, Laternen, Bänder. Liegt ohne eigene Breite in der Reihe der Island
    /// (Fenster/Spielstil.cs), verschiebt also nichts und macht jede Bewegung der Pille mit.
    /// </summary>
    public sealed class GameBehind : FrameworkElement
    {
        readonly GamePulse pulse;
        readonly Func<CornerRadius> corners;
        public Func<(bool Left, bool Right)> Open = () => (true, true);
        public GameBehind(GamePulse pulse, Func<CornerRadius> corners) { this.pulse = pulse; this.corners = corners; IsHitTestVisible = false; }

        protected override void OnRender(DrawingContext dc)
        {
            var look = GameLook.Now;
            double w = ActualWidth * 2, h = ActualHeight * 2;
            if (!(look?.Skin is { } skin) || w < 160 || h < 40 || pulse.Deco <= 0.01) return;
            var r = corners();
            var f = SkinFrame.Of(look, w, h, new CornerRadius(r.TopLeft * 2, r.TopRight * 2, r.BottomRight * 2, r.BottomLeft * 2), pulse, false);
            (f.LeftOpen, f.RightOpen) = Open();
            dc.PushTransform(GameBack.half);
            var x = new Pinsel(dc) { Alpha = pulse.Deco };
            look.Tinted(() => skin.Behind(x, f));
            dc.Pop();
        }
    }
}
