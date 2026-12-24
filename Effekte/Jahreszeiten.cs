using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Jahreszeiten und Feste rund um die Island: Schneedecke, Lichterkette, Laternen, Kerzen … und ab und zu Flocken,
    /// Blätter oder Feuerwerk. Gezeichnet wird in einem durchsichtigen Fenster, durch das alle Klicks hindurchgehen.
    /// Sparsam: Die Deko steht still und kostet nichts; der Takt läuft nur, solange sich etwas bewegt.
    /// </summary>
    public sealed class SeasonFxWindow : Window
    {
        readonly SeasonLayer layer = new SeasonLayer();
        readonly DispatcherTimer timer;
        DateTime last, followUntil;
        IslandLook seen;

        /// <summary>Lage und Zustand der Pille, wie ihn die Island meldet (WPF-Einheiten auf dem Bildschirm).</summary>
        public struct IslandLook
        {
            public Rect Pill;
            public double Radius, LeftFree, RightFree;
            public bool Notch, Deco;
            /// <summary>Bildschirm der Island: Was darüber hinausragt, wird abgeschnitten (sonst schneit es auf dem Nachbarn).</summary>
            public Rect Screen;
            /// <summary>Große Island oder mehrere Hinweise: Flocken und Konfetti weg, damit nichts vor dem Text fliegt.</summary>
            public bool Busy;
        }

        /// <summary>Im schnellen Takt neu nach der Pille fragen (setzt die Island).</summary>
        public Action AskIsland;

        public SeasonFxWindow(Window island)
        {
            Owner = island;   // liegt immer direkt über der Island (Schneedecke), ohne eigenes Nachziehen
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Focusable = false;
            Topmost = true;
            Content = layer;
            Width = 560; Height = 250;
            SourceInitialized += (s, e) =>
            {
                var h = new WindowInteropHelper(this).Handle;
                Native.MakeToolWindow(h);
                Native.MakeClickThrough(h);
            };
            timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
            timer.Tick += (s, e) => Tick();
        }

        public void Stop() { timer.Stop(); Close(); }

        public SeasonLayer Layer => layer;
        public bool Moving => layer.Emitting || layer.HasParts;
        /// <summary>Läuft der Zeichentakt gerade? (für die Messung)</summary>
        public bool Running => timer.IsEnabled;

        /// <summary>Thema wechseln (null = nichts).</summary>
        public void SetTheme(DayTheme t, double strength)
        {
            layer.Strength = strength;
            if (layer.Theme?.Key == t?.Key && layer.Theme?.Count == t?.Count && layer.Theme?.Look == t?.Look) return;
            layer.Theme = t;
            layer.ClearParts();
            layer.InvalidateVisual();
        }

        /// <summary>Spiel-Stil: Schwung Teilchen bei einem Hinweis.</summary>
        public void Burst() { layer.GameBurst(); Run(); }

        /// <summary>Bewegung für einige Sekunden starten (verlängert eine laufende).</summary>
        public void Move(double seconds)
        {
            var until = DateTime.Now.AddSeconds(seconds);
            if (until > layer.EmitUntil) layer.EmitUntil = until;
            Run();
        }

        /// <summary>Bewegung sofort beenden (Fokus, Vollbild, Akku).</summary>
        public void Calm()
        {
            if (!Moving) return;
            layer.EmitUntil = DateTime.MinValue;
            Fireworks(false);
            layer.ClearParts();
            layer.InvalidateVisual();
        }

        public void Fireworks(bool on)
        {
            if (layer.Fireworks == on) return;
            layer.Fireworks = on;
            if (on) Resize(Math.Max(740, room), 420);   // Raketen brauchen Platz; zurück geht es, wenn die letzten Funken weg sind (Tick)
            layer.InvalidateVisual();
            Run();
        }

        const double BaseW = 560;
        double room = BaseW;   // breite Seiten (Büro, großer Player) brauchen mehr, sonst endet die Schneedecke vor den Ecken

        void Resize(double w, double h)
        {
            if (Width == w && Height == h) return;
            double c = Left + Width / 2;
            Width = w; Height = h;
            if (!double.IsNaN(c)) { Left = c - Width / 2; seen = default; }
        }

        /// <summary>Fährt die Island gerade weg oder kommt sie zurück?</summary>
        public bool Tucking => layer.Tucking;
        /// <summary>Ganz weggefahren und nichts fällt mehr: Das Fenster kann weg.</summary>
        public bool TuckedAway => layer.TuckTo < 0 && !layer.Tucking && !layer.HasParts;

        /// <summary>
        /// Die Island verschwindet nach oben (oder kommt zurück): Die Deko fährt mit derselben Kurve mit.
        /// shake = dabei fallen ein paar Flocken, Blätter … von der Island herunter.
        /// </summary>
        public void Tuck(bool hide, double distance, int ms, IEasingFunction ease, bool shake)
        {
            layer.TuckDist = distance;
            layer.TuckTo = hide ? -distance : 0;
            if (!hide && !IsVisible)
            {
                layer.Tuck.BeginAnimation(TranslateTransform.YProperty, null);
                layer.Tuck.Y = -distance;   // erst oben hinstellen, dann zeigen: sonst blitzt die Deko kurz unten auf
            }
            AskIsland?.Invoke();
            layer.Tuck.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(layer.TuckTo, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease });
            if (hide)
            {
                layer.EmitUntil = DateTime.MinValue;
                Fireworks(false);
                layer.Settle(1.1);
                if (shake) layer.Shake();
            }
            followUntil = DateTime.Now.AddMilliseconds(ms + 250);
            Run();
        }

        void Run() { if (!timer.IsEnabled) { last = DateTime.Now; timer.Start(); } }

        /// <summary>Aus dem Haupttakt der Island: Fenster an die Pille setzen. Bewegt sie sich, folgt es kurz mit 30 Bildern/s.</summary>
        public void Follow(IslandLook l)
        {
            bool same = Same(l.Pill, seen.Pill) && l.Notch == seen.Notch && l.Deco == seen.Deco && l.Busy == seen.Busy && Math.Abs(l.LeftFree - seen.LeftFree) < 0.5 && Math.Abs(l.RightFree - seen.RightFree) < 0.5;
            if (same && IsVisible && l.Screen == seen.Screen) return;
            room = l.Pill.Width + 24 <= BaseW ? BaseW : Math.Ceiling((l.Pill.Width + 24) / 200) * 200;   // in Stufen, nicht bei jedem Bild der Bewegung
            Resize(Height > 300 ? Math.Max(740, room) : room, Height);
            seen = l;
            double x = l.Pill.Left + l.Pill.Width / 2 - Width / 2, y = l.Pill.Top - 14;
            if (double.IsNaN(Left) || Math.Abs(Left - x) > 0.3) Left = x;
            if (double.IsNaN(Top) || Math.Abs(Top - y) > 0.3) Top = y;
            var full = new Rect(0, 0, Width, Height);
            var on = l.Screen.IsEmpty ? full : Rect.Intersect(full, new Rect(l.Screen.X - x, l.Screen.Y - y, l.Screen.Width, l.Screen.Height));
            layer.Clip = on.IsEmpty || on == full ? null : Frozen(new RectangleGeometry(on));
            layer.Pill = new Rect(l.Pill.Left - x, 14, l.Pill.Width, l.Pill.Height);
            layer.Radius = l.Radius;
            layer.Notch = l.Notch;
            layer.LeftFree = l.LeftFree;
            layer.RightFree = l.RightFree;
            layer.DecoTarget = l.Deco ? 1 : 0;
            layer.PartsTarget = l.Busy ? 0 : 1;
            layer.InvalidateVisual();
            if (!IsVisible) { layer.Deco = layer.DecoTarget; layer.PartsShown = layer.PartsTarget; Show(); }
            followUntil = DateTime.Now.AddMilliseconds(500);
            Run();
        }

        static Geometry Frozen(Geometry g) { g.Freeze(); return g; }
        static bool Same(Rect a, Rect b) => Math.Abs(a.X - b.X) < 0.3 && Math.Abs(a.Y - b.Y) < 0.3 && Math.Abs(a.Width - b.Width) < 0.3 && Math.Abs(a.Height - b.Height) < 0.3;

        void Tick()
        {
            var now = DateTime.Now;
            double dt = Math.Min(0.06, Math.Max(0, (now - last).TotalSeconds));
            last = now;
            if (!layer.Fireworks && !layer.HasParts) Resize(room, 250);
            AskIsland?.Invoke();
            bool fading = layer.StepDeco(dt);
            bool moving = Moving;
            if (moving) layer.Step(dt);
            else if (!fading && now > followUntil) { timer.Stop(); layer.InvalidateVisual(); return; }
            if (moving || fading || layer.Tucking) layer.InvalidateVisual();
        }
    }

    /// <summary>
    /// Die Zeichenfläche. Gerechnet wird in „Vorschau-Einheiten“ (Pille 66 hoch), der Maßstab ergibt sich aus der echten Pille.
    /// </summary>
    public sealed partial class SeasonLayer : FrameworkElement
    {
        public DayTheme Theme;
        public double Strength = 0.5;
        public Rect Pill = new Rect(180, 14, 200, 36);
        public double Radius = 18, LeftFree, Deco = 1, DecoTarget = 1, PartsShown = 1, PartsTarget = 1;
        public bool Notch, Fireworks;
        public DateTime EmitUntil;
        /// <summary>Verschiebung beim Wegfahren; läuft im selben Bildtakt wie die Island, unabhängig vom Zeichentakt.</summary>
        public readonly TranslateTransform Tuck = new TranslateTransform();
        public double TuckTo, TuckDist;
        public bool Tucking => Math.Abs(Tuck.Y - TuckTo) > 0.01;

        struct Part { public double X, Y, Vx, Vy, Life, Size, Sway, Rot, Grav, Swing; public Color C; public char Kind; }
        readonly List<Part> parts = new List<Part>();
        readonly Random rnd = new Random();
        double t, owed, nextRocket;

        public SeasonLayer() { IsHitTestVisible = false; }

        /// <summary>Stille Tage bewegen sich nie.</summary>
        public bool Emitting => Fireworks || Theme != null && !Theme.Quiet && DateTime.Now < EmitUntil;
        public bool HasParts => parts.Count > 0;
        public void ClearParts() { parts.Clear(); owed = 0; }

        string Look => Theme?.Look ?? "";
        double U => Math.Max(0.45, Math.Min(0.8, 0.55 * Math.Max(1, Math.Min(Pill.Height, 54) / 36)));   // Maßstab
        double R(double a, double b) => a + rnd.NextDouble() * (b - a);
        T Pick<T>(params T[] a) => a[rnd.Next(a.Length)];

        /// <summary>Deko weich ein- und ausblenden (große Island, Hinweise darunter). true = noch unterwegs.</summary>
        public bool StepDeco(double dt)
        {
            bool Fade(ref double v, double to)
            {
                if (Math.Abs(v - to) < 0.01) { v = to; return false; }
                v += Math.Sign(to - v) * Math.Min(Math.Abs(to - v), dt * 5);
                return true;
            }
            return Fade(ref Deco, DecoTarget) | Fade(ref PartsShown, PartsTarget);
        }

        // ---------------- Bewegung ----------------
        static readonly Color[] Party = { C("#FF375F"), C("#FFD60A"), C("#30D158"), C("#4DA3FF"), C("#BF5AF2") };

        /// <summary>Teilchen pro Sekunde bei Stärke „Normal“.</summary>
        double Rate => Look switch
        {
            "winter" => 9, "xmas" or "advent" or "nikolaus" or "epiphany" => 6, "spring" => 7, "summer" => 5, "autumn" => 6, "halloween" => 1.5,
            "nye" => 4, "me" => 12, "confetti" or "purim" => 9, "eid" or "stars" => 5, "hearts" => 2.2, "pentecost" or "schawuot" => 5, "game" => GameRate, _ => 0
        };

        public void Step(double dt)
        {
            t += dt;
            double u = U, W = ActualWidth / u, H = ActualHeight / u;
            if (Emitting && !Fireworks)
            {
                owed += Rate * Strength * dt;
                while (owed >= 1) { owed--; if (parts.Count < 160) Spawn(W, H); }
            }
            if (Fireworks && (nextRocket -= dt) <= 0) { nextRocket = R(0.25, 0.75); Burst(R(W * 0.12, W * 0.88), R(170, H - 160)); }
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i];
                p.Life -= dt;
                if (p.Life <= 0) { parts.RemoveAt(i); continue; }
                bool falls = p.Kind != 'b' && p.Kind != 'g' && p.Kind != 'q' && p.Kind != 'j' && p.Kind != 'z' && p.Kind != 'v' && p.Kind != 'u' && p.Grav == 0;
                p.X += (p.Vx + (p.Swing != 0 ? Math.Sin(t * 1.6 + p.Sway) * p.Swing : falls ? Math.Sin(t * 1.6 + p.Sway) * 14 : 0)) * dt;
                p.Y += p.Vy * dt;
                if (p.Grav > 0) { p.Vy += p.Grav * dt; p.Vx *= 0.985; }
                p.Rot += dt * 75;
                if (falls && p.Vy > 0 && p.Y > H - 70) p.Life = Math.Min(p.Life, 0.6);   // unten weich verschwinden
                parts[i] = p;
            }
        }

        void Spawn(double W, double H)
        {
            var p = new Part { X = R(20, W - 20), Y = -6, Life = 11, Sway = R(0, 6), Rot = R(0, 360), Kind = 'o' };
            switch (Look)
            {
                case "winter": case "xmas": case "advent": case "nikolaus": case "epiphany":
                    p.Vx = R(-10, 10); p.Vy = R(32, 62); p.Size = R(2, 4.6); p.C = Colors.White; break;
                case "nye":
                    p.Vx = R(-8, 8); p.Vy = R(40, 70); p.Size = R(2, 3.5); p.C = Pick(C("#FFD60A"), C("#FFE98A")); break;
                case "spring":
                    p.Vx = R(5, 26); p.Vy = R(32, 54); p.Size = R(6, 9); p.Kind = 'p'; p.C = Pick(C("#FFB7D0"), C("#FFD3E2"), C("#FF9EC0")); break;
                case "pentecost":
                    p.Vx = R(-10, 16); p.Vy = R(30, 50); p.Size = R(5, 8); p.Kind = 'p'; p.C = Pick(Colors.White, C("#FFB4A0"), C("#FF7A5C")); break;
                case "schawuot":
                    p.Vx = R(-10, 16); p.Vy = R(30, 50); p.Size = R(5, 8); p.Kind = 'p'; p.C = Pick(Colors.White, C("#FFC4DA")); break;
                case "autumn":
                    p.Vx = R(-26, 10); p.Vy = R(36, 60); p.Size = R(9, 13); p.Kind = 'l'; p.C = Pick(C("#E8842A"), C("#C8501E"), C("#E0B030"), C("#A83A1A")); break;
                case "summer":
                    p.X = R(60, W - 60); p.Y = R(130, H - 40); p.Vx = R(-14, 14); p.Vy = R(-10, 6); p.Life = 5; p.Size = R(3, 4.5); p.Kind = 'g'; p.C = C("#FFE46B"); break;
                case "halloween":
                    p.X = -30; p.Y = R(130, H - 80); p.Vx = R(95, 140); p.Vy = R(-10, 6); p.Life = 12; p.Size = R(14, 22); p.Kind = 'b'; p.C = C("#140B1D"); break;
                case "me": case "confetti": case "purim":
                    p.Vx = R(-20, 20); p.Vy = R(55, 95); p.Size = R(4, 6); p.Kind = 'c'; p.C = Pick(Party); break;
                case "eid":
                    p.Vx = R(-8, 8); p.Vy = R(30, 52); p.Size = R(5, 8); p.Kind = 's'; p.C = Pick(C("#FFD66B"), C("#FFE9A8")); break;
                case "stars":
                    p.Vx = R(-8, 8); p.Vy = R(30, 52); p.Size = R(5, 8); p.Kind = 's'; p.C = Pick(C("#FFD66B"), C("#8CC4FF"), Colors.White); break;
                case "hearts":
                    p.X = R(Pill.X / U - 60, Pill.Right / U + 60); p.Y = H - 60; p.Vx = R(-6, 6); p.Vy = R(-52, -34); p.Life = 6; p.Size = R(6, 10); p.Kind = 'h'; p.C = Pick(C("#FF5C8A"), C("#FF8FB0")); break;
                case "game": GameSpawn(ref p); break;   // SpielTeilchen.cs
                default: return;
            }
            parts.Add(p);
        }

        /// <summary>Was noch fliegt, verschwindet weich.</summary>
        public void Settle(double seconds)
        {
            for (int i = 0; i < parts.Count; i++) { var p = parts[i]; p.Life = Math.Min(p.Life, seconds); parts[i] = p; }
        }

        /// <summary>Die Island fährt weg und lässt ein paar Teilchen zurück, die herunterfallen und vergehen.</summary>
        public void Shake()
        {
            if (Theme == null || Theme.Quiet || Rate <= 0) return;
            double u = U;
            int n = Look == "halloween" ? 2 : Math.Max(4, (int)(14 * Strength));
            for (int i = 0; i < n; i++)
            {
                int before = parts.Count;
                Spawn(ActualWidth / u, ActualHeight / u);
                if (parts.Count == before) return;
                var p = parts[before];
                p.X = R(Pill.X, Pill.Right) / u;
                p.Y = R(Pill.Y + 4, Pill.Bottom + 6) / u;
                if (p.Kind == 'b') { p.Vx = R(95, 140) * (i % 2 == 0 ? 1 : -1); p.Life = 1.8; }
                else { p.Vx = R(-45, 45); p.Vy = R(18, 75); p.Life = R(0.9, 1.7); }
                parts[before] = p;
            }
        }

        void Burst(double x, double y)
        {
            var c = Party[rnd.Next(Party.Length)];
            for (int i = 0; i < 54; i++)
            {
                bool core = i >= 36;   // außen farbig, innen ein heller Kranz
                double a = (core ? i / 18.0 : i / 36.0) * Math.PI * 2 + R(-0.08, 0.08), v = core ? R(35, 70) : R(95, 150);
                parts.Add(new Part { X = x, Y = y, Vx = Math.Cos(a) * v, Vy = Math.Sin(a) * v, Life = R(1.1, 1.8), Size = core ? R(1.6, 2.6) : R(2.4, 4), C = core ? C("#FFF1C8") : c, Grav = 70, Kind = 'o' });
            }
        }

        /// <summary>Vorschau und Test: einige Sekunden im Voraus rechnen, damit sofort etwas zu sehen ist.</summary>
        public void Warm(double seconds) { for (double x = 0; x < seconds; x += 0.05) Step(0.05); InvalidateVisual(); }

        // ---------------- Farben und Formen (einmal anlegen, dann wiederverwenden) ----------------
        static readonly Dictionary<Color, Brush> brushes = new Dictionary<Color, Brush>();
        static readonly Dictionary<string, Pen> pens = new Dictionary<string, Pen>();
        static readonly Dictionary<string, Geometry> shapes = new Dictionary<string, Geometry>();

        static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);
        static Color A(Color c, double alpha) => Color.FromArgb((byte)Math.Max(0, Math.Min(255, alpha)), c.R, c.G, c.B);

        static Brush B(Color c)
        {
            if (!brushes.TryGetValue(c, out var b)) { b = new SolidColorBrush(c); b.Freeze(); brushes[c] = b; }
            return b;
        }
        static Brush B(string hex) => B(C(hex));

        static Pen P(string hex, double w)
        {
            string k = hex + w.ToString(CultureInfo.InvariantCulture);
            if (!pens.TryGetValue(k, out var p)) { p = new Pen(B(hex), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; p.Freeze(); pens[k] = p; }
            return p;
        }

        static Geometry G(string data)
        {
            if (!shapes.TryGetValue(data, out var g)) { g = Geometry.Parse(data); g.Freeze(); shapes[data] = g; }
            return g;
        }

        // ---------------- Zeichnen ----------------
        protected override void OnRender(DrawingContext dc)
        {
            if (Theme == null && !Fireworks) return;
            double u = U;
            dc.PushTransform(new ScaleTransform(u, u));
            var r = new Rect(Pill.X / u, Pill.Y / u, Pill.Width / u, Pill.Height / u);
            double rad = Math.Min(Radius / u, r.Height / 2);

            // Bewegtes fährt nicht mit weg, es fällt weiter. Es liegt hinter der Pille: was sie berührt, wird nicht gezeichnet (eine ausgeschnittene Fläche kostet viel GPU)
            if (parts.Count > 0 && (PartsShown > 0.01 || Fireworks))
            {
                double shown = Fireworks ? 1 : PartsShown;
                var at = Rect.Offset(r, 0, Tuck.Y / u);
                foreach (var p in parts)
                    if (!Rect.Inflate(at, p.Size, p.Size).Contains(p.X, p.Y)) Draw(dc, p, shown);
            }
            dc.Pop();

            // Deko: fährt mit der Island nach oben weg und verblasst dabei wie sie
            double here = TuckDist > 0 ? Math.Max(0, Math.Min(1, 1 + Tuck.Y / TuckDist)) : 1;
            if (here <= 0.01 && !Tucking) return;
            dc.PushTransform(Tuck);
            dc.PushOpacity(here);
            dc.PushTransform(new ScaleTransform(u, u));

            if (Look == "me" && Emitting || Fireworks) Ring(dc, r, rad);
            if (Look is "winter" or "xmas" or "advent" or "nikolaus" or "epiphany" or "nye") Snow(dc, r, rad);
            if (Deco > 0.01)
            {
                dc.PushOpacity(Deco);
                Under(dc, r);
                dc.Pop();
            }
            dc.Pop(); dc.Pop(); dc.Pop();
        }

        void Draw(DrawingContext dc, Part p, double shown)
        {
            double a = Math.Min(1, p.Life / 0.7) * shown;
            if (p.Kind == 'g') a *= 0.45 + 0.55 * Math.Abs(Math.Sin(t * 2 + p.Sway));
            a = Math.Round(a * 16) / 16;   // Deckkraft steckt in der Farbe (16 Stufen, wiederverwendet) – PushOpacity pro Teilchen ist teuer
            if (a <= 0) return;
            var b = B(A(p.C, 255 * a));
            if (p.Kind == 'o') { dc.DrawEllipse(b, null, new Point(p.X, p.Y), p.Size, p.Size); return; }
            dc.PushTransform(new TranslateTransform(p.X, p.Y));
            switch (p.Kind)
            {
                case 'g':
                    dc.DrawEllipse(B(A(p.C, 56 * a)), null, default, p.Size * 3, p.Size * 3);
                    dc.DrawEllipse(b, null, default, p.Size, p.Size);
                    break;
                case 'h': Heart(dc, 0, 0, p.Size, b); break;
                case 'b': Bat(dc, p, b); break;
                case 'q': case 'w': case 'z': case 'j': case 'd': case 'k': case 'v': case 'x': case 'y': case 'i': case 'u': case 'e': case 'r': case 'n': case 'f': GameDraw(dc, p, a); break;
                default:
                    dc.PushTransform(new RotateTransform(p.Rot));
                    if (p.Kind == 'p') dc.DrawEllipse(b, null, default, p.Size, p.Size * 0.55);
                    else if (p.Kind == 'c') dc.DrawRectangle(b, null, new Rect(-p.Size, -p.Size * 0.4, p.Size * 2, p.Size * 0.8));
                    else if (p.Kind == 's') Star(dc, 0, 0, p.Size, b);
                    else if (p.Kind == 'l')
                    {
                        dc.PushTransform(new ScaleTransform(p.Size / 10, p.Size / 10));
                        dc.DrawGeometry(b, null, G("M -10,0 Q 0,-10 10,0 Q 0,10 -10,0 Z"));
                        if (a > 0.5) dc.DrawLine(P("#5A2A10", 1.2), new Point(-12, 0), new Point(8, 0));
                        dc.Pop();
                    }
                    dc.Pop();
                    break;
            }
            dc.Pop();
        }

        void Bat(DrawingContext dc, Part p, Brush b)
        {
            double s = p.Size, f = Math.Sin(t * 13 + p.Sway) * s * 0.5;   // Flügelschlag
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(0, -4), true, true);
                c.QuadraticBezierTo(new Point(-s * 0.6, -s * 0.6 - f), new Point(-s * 1.3, -f), true, false);
                c.QuadraticBezierTo(new Point(-s * 0.6, 0), new Point(0, s * 0.35), true, false);
                c.QuadraticBezierTo(new Point(s * 0.6, 0), new Point(s * 1.3, -f), true, false);
                c.QuadraticBezierTo(new Point(s * 0.6, -s * 0.6 - f), new Point(0, -4), true, false);
            }
            dc.DrawGeometry(b, P("#6A4C8A", 1), g);   // heller Rand: auch auf dunklen Fenstern zu sehen
            dc.DrawRectangle(B("#FF9F0A"), null, new Rect(-4, -1, 2.5, 2.5));
            dc.DrawRectangle(B("#FF9F0A"), null, new Rect(2, -1, 2.5, 2.5));
        }

        static void At(DrawingContext dc, double x, double y, double s, Brush b, string data)
        {
            dc.PushTransform(new MatrixTransform(s, 0, 0, s, x, y));
            dc.DrawGeometry(b, null, G(data));
            dc.Pop();
        }

        static void Star(DrawingContext dc, double x, double y, double s, Brush b) =>
            At(dc, x, y, s / 10, b, "M 0,-10 L 2.65,-3.64 9.51,-3.09 4.28,1.39 5.88,8.09 0,4.5 -5.88,8.09 -4.28,1.39 -9.51,-3.09 -2.65,-3.64 Z");

        static void Heart(DrawingContext dc, double x, double y, double s, Brush b) =>
            At(dc, x, y, s / 10, b, "M 0,10 C -17,-2 -7,-14 0,-4 C 7,-14 17,-2 0,10 Z");

        void Ring(DrawingContext dc, Rect r, double rad)
        {
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0), SpreadMethod = GradientSpreadMethod.Repeat, RelativeTransform = new TranslateTransform(t * 0.25 % 1, 0) };
            for (int i = 0; i <= Party.Length; i++) g.GradientStops.Add(new GradientStop(Party[i % Party.Length], i / (double)Party.Length));
            dc.DrawRoundedRectangle(null, new Pen(g, 5), Rect.Inflate(r, 6, 6), rad + 6, rad + 6);
        }

        void Snow(DrawingContext dc, Rect r, double rad)
        {
            const int n = 60;
            double a = r.X + 9, b = r.Right - 9;
            if (b - a < 30) return;
            double topR = Notch ? 0 : rad;   // Notch: oben eckig und bündig mit dem Bildschirm, der Schnee liegt darin
            double Edge(double x)
            {
                double q = Math.Min(x - r.X, r.Right - x);
                return q < topR ? topR - Math.Sqrt(Math.Max(0, topR * topR - (topR - q) * (topR - q))) : 0;
            }
            double Thick(int i) => Math.Pow(Math.Max(0, Math.Sin(Math.PI * i / n)), 0.35);
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                for (int i = 0; i <= n; i++)
                {
                    double x = a + (b - a) * i / n;
                    double y = Notch ? r.Y - 2 : r.Y + Edge(x) - (7 + Math.Sin(i * 0.55) * 1.5 + Math.Sin(i * 0.23) * 1.2) * Thick(i);
                    if (i == 0) c.BeginFigure(new Point(x, y), true, true); else c.LineTo(new Point(x, y), true, true);
                }
                for (int i = n; i >= 0; i--)
                {
                    double x = a + (b - a) * i / n;
                    c.LineTo(new Point(x, r.Y + Edge(x) + ((Notch ? 7 : 3) + Math.Sin(i * 0.8) * 2.4) * Thick(i)), true, true);
                }
            }
            g.Freeze();
            dc.DrawGeometry(Brushes.White, null, g);
        }

        // ---------------- Bausteine der Deko ----------------
        void Flame(DrawingContext dc, double x, double y, double s, int i)
        {
            double f = 1 + Math.Sin(t * 9 + i * 2) * 0.08;
            dc.DrawEllipse(B("#30FFBE46"), null, new Point(x, y - s * 0.6), s * 2, s * 2);
            dc.PushTransform(new MatrixTransform(s, 0, 0, s * f, x, y));
            dc.DrawGeometry(B("#FFB02E"), null, G("M 0,-1.7 Q 0.9,-0.3 0,0 Q -0.9,-0.3 0,-1.7 Z"));
            dc.DrawEllipse(B("#FFF1B8"), null, new Point(0, -0.45), 0.24, 0.42);
            dc.Pop();
        }

        void Candle(DrawingContext dc, double x, double top, double w, double h, string c, bool lit, int i)
        {
            dc.DrawRoundedRectangle(B(c), null, new Rect(x - w / 2, top, w, h), 2, 2);
            if (lit) Flame(dc, x, top - 2, w < 9 ? 9 : 12, i);
        }

        void Lantern(DrawingContext dc, double x, double top, double len, string c)
        {
            dc.PushTransform(new TranslateTransform(x, top));
            dc.PushTransform(new RotateTransform(Math.Sin(t * 1.3 + x) * 2.9));
            dc.DrawLine(P("#C9A24A", 2), new Point(0, 0), new Point(0, len));
            dc.DrawEllipse(B(A(C("#FFD66B"), 38 + 16 * Math.Sin(t * 2 + x))), null, new Point(0, len + 24), 34, 34);
            dc.PushTransform(new TranslateTransform(0, len));
            dc.DrawGeometry(B("#C9A24A"), null, G("M -12,10 Q 0,-8 12,10 Z"));
            dc.DrawGeometry(B(c), null, G("M -12,10 L 12,10 15,25 9,40 -9,40 -15,25 Z"));
            dc.DrawEllipse(B("#FFE9A8"), null, new Point(0, 25), 5, 9);
            dc.DrawRectangle(B("#C9A24A"), null, new Rect(-10, 40, 20, 4));
            dc.Pop(); dc.Pop(); dc.Pop();
        }

        void Moon(DrawingContext dc, double x, double y, double s)
        {
            dc.PushTransform(new MatrixTransform(s / 26, 0, 0, s / 26, x, y));
            dc.PushTransform(new RotateTransform(-23));
            dc.DrawGeometry(B("#FFE08A"), null, G("M 19,17.7 A 26,26 0 1 1 19,-17.7 A 20,20 0 1 0 19,17.7 Z"));
            dc.Pop(); dc.Pop();
            Star(dc, x + s * 0.72, y - 2, 7, B("#FFE08A"));
        }

        void Balloon(DrawingContext dc, double x, double y, string c, int i)
        {
            dc.PushTransform(new TranslateTransform(x, y + Math.Sin(t * 1.4 + i) * 4));
            dc.DrawGeometry(null, P("#B0FFFFFF", 1.5), G("M 0,22 Q 8,42 -2,64"));
            dc.DrawEllipse(B(c), null, default, 18, 22);
            dc.DrawEllipse(B("#59FFFFFF"), null, new Point(-6, -8), 4, 7);
            dc.Pop();
        }

        /// <summary>Hängende Schnur in Bögen; an jedem Bogen drei Stellen für Lämpchen, Blüten oder Früchte.</summary>
        void Garland(DrawingContext dc, Rect r, string rope, double sag, Action<double, double, int> at)
        {
            int n = Math.Max(3, (int)Math.Round((r.Width - 40) / 57));
            double w = (r.Width - 40) / n, y = r.Bottom - 2;
            for (int i = 0; i < n; i++)
            {
                double a = r.X + 20 + i * w;
                var g = new StreamGeometry();
                using (var c = g.Open()) { c.BeginFigure(new Point(a, y), false, false); c.QuadraticBezierTo(new Point(a + w / 2, y + sag), new Point(a + w, y), true, true); }
                dc.DrawGeometry(null, P(rope, 2.5), g);
                for (int j = 0; j < 3; j++) { double q = 0.25 + j * 0.25; at(a + w * q, y + sag * 2 * q * (1 - q) + 4, i * 3 + j); }
            }
        }

        void Hang(DrawingContext dc, double x, double top, double len, int i, Action<double, double> thing)
        {
            double sway = Math.Sin(t * 1.4 + i) * 2;
            dc.DrawLine(P("#B0FFFFFF", 1.4), new Point(x, top), new Point(x + sway, top + len));
            thing(x + sway, top + len + 8);
        }

        void Flower(DrawingContext dc, double x, double y, double s, Brush b)
        {
            for (int k = 0; k < 5; k++) dc.DrawEllipse(b, null, new Point(x + Math.Cos(k * 1.257) * s, y + Math.Sin(k * 1.257) * s), s * 0.75, s * 0.75);
            dc.DrawEllipse(B("#FFD60A"), null, new Point(x, y), s * 0.6, s * 0.6);
        }

        // ---------------- Deko unter (und neben) der Pille ----------------
        void Under(DrawingContext dc, Rect r)
        {
            double X = r.X + r.Width / 2, Y = r.Bottom;
            switch (Look)
            {
                case "game": GameUnder(dc, r); break;
                case "xmas":
                    Garland(dc, r, "#3E8F5E", 28, (x, y, i) =>
                    {
                        var c = C(new[] { "#FF453A", "#FFD60A", "#30D158", "#4DA3FF" }[i % 4]);
                        double g = Emitting ? 0.35 + 0.65 * Math.Abs(Math.Sin(t * 1.8 + i)) : 0.95;   // in Ruhe leuchten alle
                        dc.DrawEllipse(B(A(c, 56 * g)), null, new Point(x, y), 11, 11);
                        dc.PushOpacity(g);
                        dc.DrawEllipse(B(c), null, new Point(x, y), 4.6, 4.6);
                        dc.Pop();
                    });
                    break;

                case "nikolaus":
                    dc.PushTransform(new TranslateTransform(X - 6, Y + 16));
                    dc.DrawEllipse(B("#FF9F0A"), null, new Point(-9, 0), 8, 8);
                    dc.DrawEllipse(B("#8A5A2B"), null, new Point(6, 1), 7, 7);
                    dc.DrawGeometry(B("#D0303A"), null, G("M -17,8 L 13,8 13,38 Q 32,40 34,54 L 34,60 -17,60 Z"));
                    dc.DrawRoundedRectangle(Brushes.White, null, new Rect(-21, 3, 38, 12), 6, 6);
                    dc.Pop();
                    break;

                case "epiphany":
                    dc.PushTransform(new TranslateTransform(X + 30, Y + 38));
                    dc.DrawGeometry(B("#59FFE08A"), null, G("M -4,-9 L -112,30 4,9 Z"));
                    dc.DrawEllipse(B("#33FFD66B"), null, default, 32, 32);
                    Star(dc, 0, 0, 21, B("#FFD66B"));
                    dc.Pop();
                    break;

                case "advent":
                    for (int i = 0; i < 24; i++)
                    {
                        dc.PushTransform(new TranslateTransform(X - 100 + i * 8.7, Y + 76 + Math.Sin(i * 2.1) * 3));
                        dc.PushTransform(new RotateTransform(i % 2 == 0 ? -29 : 29));
                        dc.DrawEllipse(B(i % 2 == 0 ? "#1F6A3C" : "#27804A"), null, default, 13, 7);
                        dc.Pop(); dc.Pop();
                    }
                    foreach (var o in new[] { -82, -40, 0, 40, 82 }) dc.DrawEllipse(B("#E0303A"), null, new Point(X + o, Y + 82), 4.5, 4.5);
                    for (int i = 0; i < 4; i++) Candle(dc, X - 60 + i * 40, Y + 36, 13, 38, "#C9242F", i < Theme.Count, i);
                    break;

                case "easter":
                    for (int i = 0; i < 4; i++)
                    {
                        double hop = Emitting ? Math.Abs(Math.Sin(t * 2.2 + i * 1.3)) * 10 : 0;
                        dc.PushTransform(new TranslateTransform(r.X + r.Width * new[] { 0.16, 0.29, 0.71, 0.84 }[i], Y + 28 - hop));
                        dc.DrawEllipse(B(new[] { "#FF9EC0", "#7CC8FF", "#FFD66B", "#A8E08A" }[i]), null, default, 12, 16);
                        dc.DrawGeometry(null, P("#FFFFFF", 2.6), G("M -10,3 L -6,-4 -2,4 2,-4 6,4 10,-3"));
                        dc.Pop();
                    }
                    break;

                case "halloween":
                    dc.PushTransform(new TranslateTransform(r.Right - 46, Y + 20));
                    dc.DrawRectangle(B("#3F7A2C"), null, new Rect(-3, -22, 6, 11));
                    foreach (var o in new[] { -13, 13, 0 }) dc.DrawEllipse(B(o == 0 ? "#F0832A" : "#E8761E"), null, new Point(o, 6), 14, 19);
                    dc.DrawGeometry(B(Math.Sin(t * 7) > -0.4 ? "#FFD60A" : "#E8A800"), null, G("M -15,5 L -9,-5 -3,5 Z M 3,5 L 9,-5 15,5 Z M -14,11 L 14,11 Q 0,24 -14,11 Z"));
                    dc.Pop();
                    break;

                case "me": case "confetti":
                {
                    double left = r.X - LeftFree / U;   // links von der Pille und den Ringen dort
                    if (left < 160)   // kein Platz (viele Ringe): unter die Pille
                    {
                        Balloon(dc, X - 40, Y + 32, "#FF375F", 0); Balloon(dc, X, Y + 44, "#FFD60A", 1); Balloon(dc, X + 40, Y + 32, "#4DA3FF", 2);
                        break;
                    }
                    Balloon(dc, left - 136, r.Y + 30, "#FF375F", 0);
                    Balloon(dc, left - 98, r.Y + 46, "#FFD60A", 1);
                    Balloon(dc, left - 60, r.Y + 30, "#4DA3FF", 2);
                    break;
                }

                case "cake":
                    dc.PushTransform(new TranslateTransform(X, Y));
                    dc.DrawEllipse(Brushes.White, null, new Point(0, 84), 64, 7);
                    dc.DrawRoundedRectangle(B("#F7C6D8"), null, new Rect(-48, 46, 96, 37), 6, 6);
                    dc.DrawRoundedRectangle(Brushes.White, null, new Rect(-48, 42, 96, 13), 6, 6);
                    for (int i = 0; i < 6; i++) dc.DrawEllipse(Brushes.White, null, new Point(-40 + i * 16, 55), 7, 6 + i % 2 * 4);
                    for (int i = 0; i < 3; i++) Candle(dc, -28 + i * 28, 26, 5, 17, new[] { "#4DA3FF", "#FF9F0A", "#30D158" }[i], true, i);
                    dc.Pop();
                    break;

                case "hearts":
                    for (int i = 0; i < 3; i++)
                    {
                        bool mid = i == 1;
                        Hang(dc, X + (i - 1) * 44, Y, mid ? 26 : 12, i, (x, y) => Heart(dc, x, y, mid ? 13 : 10, B(mid ? "#FF5C8A" : "#FF8FB0")));
                    }
                    break;

                case "stars":
                    for (int i = 0; i < 5; i++)
                    {
                        var b = B(new[] { "#FFD66B", "#8CC4FF", "#FFFFFF" }[i % 3]);
                        Hang(dc, X + (i - 2) * 42, Y, i % 2 == 0 ? 12 : 26, i, (x, y) => Star(dc, x, y, 12, b));
                    }
                    break;

                case "ramadan": case "eid":
                    Lantern(dc, r.X + r.Width * 0.16, Y, 10, "#1F8A7A");
                    Lantern(dc, r.X + r.Width * 0.29, Y, 28, "#7A4FC0");
                    Lantern(dc, r.X + r.Width * 0.71, Y, 28, "#7A4FC0");
                    Lantern(dc, r.X + r.Width * 0.84, Y, 10, "#1F8A7A");
                    if (Look == "ramadan") Moon(dc, X, Y + 52, 26);
                    break;

                case "moon":
                    Moon(dc, X, Y + 46, 28);
                    for (int i = 0; i < 6; i++)
                    {
                        dc.PushOpacity(0.55 + 0.4 * Math.Sin(t * 1.5 + i));
                        Star(dc, X + new[] { -120, -78, -50, 62, 92, 130 }[i], Y + new[] { 26, 58, 24, 60, 26, 48 }[i], 5, B("#FFE08A"));
                        dc.Pop();
                    }
                    break;

                case "hanukkah":
                {
                    var arm = P("#D9B24A", 4.5);
                    for (int i = 1; i <= 4; i++)
                    {
                        var g = new StreamGeometry();
                        using (var c = g.Open()) { c.BeginFigure(new Point(X - i * 24, Y + 44), false, false); c.BezierTo(new Point(X - i * 24, Y + 56 + i * 9), new Point(X + i * 24, Y + 56 + i * 9), new Point(X + i * 24, Y + 44), true, true); }
                        dc.DrawGeometry(null, arm, g);
                    }
                    dc.DrawLine(arm, new Point(X, Y + 34), new Point(X, Y + 100));
                    dc.DrawLine(arm, new Point(X - 28, Y + 100), new Point(X + 28, Y + 100));
                    // Schamasch in der Mitte; die Lichter kommen von rechts nach links dazu
                    for (int i = -4; i <= 4; i++)
                    {
                        int fromRight = i > 0 ? 5 - i : 4 - i;   // rechts außen = 1 … links außen = 8
                        Candle(dc, X + i * 24, i == 0 ? Y + 18 : Y + 28, 6, 17, i == 0 ? "#FFFFFF" : "#7CB7F5", i == 0 || fromRight <= Theme.Count, i + 5);
                    }
                    break;
                }

                case "rosh":
                    dc.PushTransform(new TranslateTransform(X, Y));
                    dc.DrawEllipse(B("#D93A3A"), null, new Point(-59, 62), 19, 23);
                    dc.DrawEllipse(B("#D93A3A"), null, new Point(-41, 62), 19, 23);
                    dc.DrawGeometry(null, P("#6B4226", 4), G("M -50,44 Q -48,34 -42,30"));
                    dc.DrawGeometry(B("#58A83E"), null, G("M -44,36 Q -36,24 -24,30 Q -30,40 -44,36 Z"));
                    dc.DrawRoundedRectangle(B("#F2A71B"), null, new Rect(18, 42, 58, 44), 12, 12);
                    dc.DrawRoundedRectangle(B("#FFD98A"), null, new Rect(22, 34, 50, 11), 4, 4);
                    dc.DrawLine(P("#8A5A22", 4), new Point(50, 36), new Point(70, 10));
                    dc.Pop();
                    break;

                case "sukkot":
                    Garland(dc, r, "#2F7A3C", 30, (x, y, i) =>
                    {
                        if (i % 3 == 1) { dc.DrawEllipse(B(new[] { "#F2D21B", "#E8761E", "#C93A3A", "#8A4FB0" }[i / 3 % 4]), null, new Point(x, y + 5), 7, 8); return; }
                        dc.PushTransform(new TranslateTransform(x, y));
                        dc.PushTransform(new RotateTransform(i % 3 == 0 ? 50 : 130));
                        dc.DrawEllipse(B("#3F9A4C"), null, new Point(5, 0), 9, 4);
                        dc.Pop(); dc.Pop();
                    });
                    break;

                case "schawuot": case "pentecost":
                    Garland(dc, r, "#2F7A3C", 26, (x, y, i) =>
                        Flower(dc, x, y + 2, i % 3 == 1 ? 6 : 4.4, B(i % 2 == 0 ? "#FFFFFF" : Look == "pentecost" ? "#FF7A5C" : "#FF9EC0")));
                    break;

                case "purim":
                    dc.PushTransform(new TranslateTransform(X, Y + 40));
                    dc.DrawGeometry(B("#8A3FC0"), null, G("M -44,-14 Q -22,-22 0,-10 Q 22,-22 44,-14 Q 46,12 22,18 Q 8,18 0,6 Q -8,18 -22,18 Q -46,12 -44,-14 Z"));
                    dc.DrawGeometry(B("#1A1024"), null, G("M -32,-2 Q -20,-12 -9,0 Q -20,8 -32,-2 Z M 32,-2 Q 20,-12 9,0 Q 20,8 32,-2 Z"));
                    dc.DrawGeometry(null, P("#FFD60A", 2), G("M -44,-14 Q -22,-22 0,-10 Q 22,-22 44,-14"));
                    dc.Pop();
                    break;

                case "pessach":
                    dc.PushTransform(new TranslateTransform(X, Y));
                    dc.DrawRoundedRectangle(B("#E8C98A"), P("#B98F4A", 2), new Rect(-66, 20, 56, 56), 3, 3);
                    for (int a = 0; a < 5; a++) for (int b = 0; b < 5; b++) dc.DrawEllipse(B("#A87A38"), null, new Point(-58 + a * 10, 28 + b * 10), 1.8, 1.8);
                    dc.DrawGeometry(B("#D8DCE4"), null, G("M 18,20 L 58,20 Q 58,48 41,51 L 41,68 52,74 52,77 24,77 24,74 35,68 35,51 Q 18,48 18,20 Z"));
                    dc.DrawGeometry(B("#8A1F3A"), null, G("M 21,28 L 55,28 Q 53,45 38,47 Q 23,45 21,28 Z"));
                    dc.Pop();
                    break;

                case "clouds":
                    for (int i = 0; i < 3; i++)
                    {
                        double x = X + (i - 1) * 96 + Math.Sin(t * 0.6 + i * 2) * 6, y = Y + (i == 1 ? 44 : 28);
                        dc.DrawEllipse(Brushes.White, null, new Point(x - 16, y + 3), 15, 10);
                        dc.DrawEllipse(Brushes.White, null, new Point(x + 16, y + 3), 17, 10);
                        dc.DrawEllipse(Brushes.White, null, new Point(x, y - 4), 17, 14);
                    }
                    break;

                case "candle":
                    Candle(dc, X, Y + 44, 18, 42, "#EDE6D8", true, 0);
                    break;
            }
        }
    }
}
