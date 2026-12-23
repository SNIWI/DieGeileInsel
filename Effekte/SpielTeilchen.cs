using System;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>
    /// Spiel-Stile rund um die Island: der Fels unter der Island (Tears of the Kingdom), die Ranken (Twilight Princess) und was ab und zu fliegt.
    /// Nutzt Fenster, Takt und Regeln der Jahreszeiten (Jahreszeiten.cs).
    /// </summary>
    public sealed partial class SeasonLayer
    {
        /// <summary>Gilt, solange das Thema „game“ ist.</summary>
        public GameLook Game;
        /// <summary>Platz der Kreise rechts: Dort wachsen keine Ranken.</summary>
        public double RightFree;

        double GameRate => Game?.Dust is { } own ? own.PerSecond : Game?.Is switch { "himmel" => 7, "wild" => 4.5, "zwie" => 9, "hk" => 5, "p5" => 3, "okami" => 4.5, "journey" => 15, "splat" => 2.6, "mc" => 2,
            "ww" => 4, "cup" => 2.2, "cyber" => 4, "fallout" => 4, "celeste" => 9, "hades" => 9, "mv" => 3, "ac" => 2.6, _ => 0 };

        void GameSpawn(ref Part p)
        {
            double u = U, x0 = Pill.X / u, x1 = Pill.Right / u, bottom = Pill.Bottom / u, life = R(0.7, 1.3);
            if (Game?.Dust is { } dust)   // Staub der Welt
            {
                double full = dust.Size > 0 ? dust.Size : dust.Way == 'v' ? 3 : dust.Way == 'a' ? 2.4 : 2;
                p.Kind = dust.Kind;
                p.Size = full * R(0.6, 1.4);
                p.C = Game.Dark ? (rnd.NextDouble() < 0.5 ? Game.A : Game.B) : ((Ink)dust.Colors[rnd.Next(dust.Colors.Length)]).C;
                p.Swing = dust.Sway >= 0 ? Math.Max(0.01, dust.Sway) : dust.Way == 'v' ? 14 : 12;
                switch (dust.Way)
                {
                    case 'a': p.X = R(x0 - 20, x1 + 20); p.Y = bottom + R(30, 90); p.Vy = -R(20, 36); p.Life = 3 * life; break;
                    case 'w': p.X = x0 - R(60, 190); p.Y = R(bottom + 10, bottom + 95); p.Vx = R(80, 150); p.Vy = R(-6, 6) + dust.Vy; p.Life = 4.6 * life; break;
                    case 'j': p.X = R(x0, x1 + 160); p.Y = bottom + R(8, 90); p.Vx = -R(70, 150); p.Vy = R(-4, 8); p.Life = 2.4 * life; break;
                    default: p.X = R(x0 - 40, x1 + 60); p.Y = bottom + R(2, 26); p.Vx = dust.Vx + R(-7, 7); p.Vy = (dust.Vy > 0 ? dust.Vy : 26) + R(0, 18); p.Life = (dust.Vy > 90 ? 1.1 : 3.4) * life; break;
                }
                if (dust.Kind == 'k') p.Size *= 2;
                else if (dust.Kind == 'l') p.Size *= 1.9;
                else if (dust.Kind == 'x') p.Size *= 1.5;
                else if (dust.Kind == 'q') p.Size = 4 + p.Size * 3;
                else if (dust.Kind == 'j') { p.Size *= 7; p.Swing = 0.01; }
                else if (dust.Kind == 'y') p.Size *= 1.8;
                return;
            }
            switch (Game?.Is)
            {
                case "himmel":   // grüne Funken steigen zur Insel auf, dazwischen ein Blatt
                    p.X = R(x0 - 50, x1 + 50); p.Y = bottom + R(60, 135); p.Vy = -R(26, 46); p.Vx = R(-6, 6); p.Life = 3.2 * life;
                    if (!Game.Dark && rnd.NextDouble() < 0.25) { p.Kind = 'p'; p.Size = R(4, 6); p.C = C("#9ED86A"); }
                    else { p.Kind = 'g'; p.Size = R(1.6, 2.8); p.C = Game.Dark && rnd.NextDouble() < 0.4 ? Game.B : Game.A; }
                    break;
                case "wild":     // Pusteblumen im Wind
                    p.X = x0 - R(70, 200); p.Y = R(bottom + 14, bottom + 120); p.Vx = R(55, 115); p.Vy = R(-6, 10); p.Life = 6 * life;
                    p.Kind = 'w'; p.Size = R(4, 7.5); p.C = !Game.Dark ? C("#E9EDE4") : rnd.NextDouble() < 0.5 ? Game.A : Game.B;
                    break;
                case "zwie":     // Quadrate lösen sich und steigen auf
                    p.X = R(x0, x1); p.Y = bottom + R(12, 95); p.Vy = -R(12, 36); p.Life = 2.4 * life;
                    p.Kind = 'q'; p.Size = R(4, 11); p.C = rnd.NextDouble() < 0.65 ? Game.A : Game.B;
                    break;
                case "hk":       // Lumaflies steigen unter der Island auf
                    p.X = R(x0 - 40, x1 + 40); p.Y = bottom + R(30, 120); p.Vy = -R(10, 26); p.Vx = R(-10, 10); p.Life = 3.6 * life;
                    p.Kind = 'g'; p.Size = R(1.5, 2.6); p.C = rnd.NextDouble() < 0.7 ? Game.A : Game.B;
                    break;
                case "p5":       // Splitter
                    p.X = R(x0 - 20, x1 + 20); p.Y = bottom + R(6, 30); p.Vy = R(26, 60); p.Vx = R(-24, 24); p.Life = 1.6 * life;
                    p.Kind = 'z'; p.Size = R(4, 9); p.C = rnd.NextDouble() < 0.6 ? Game.A : Game.B;
                    break;
                case "okami":    // Blütenblätter
                    p.X = R(x0 - 40, x1 + 60); p.Y = bottom + R(2, 40); p.Vy = R(20, 38); p.Vx = -R(10, 34); p.Life = 4 * life;
                    p.Kind = 'p'; p.Size = R(4, 7); p.C = Game.Dark ? Game.A : rnd.NextDouble() < 0.5 ? C("#FF9DBF") : C("#FFC4D8");
                    break;
                case "journey":  // Sand im Wind nach links
                    p.X = R(x0, x1 + 160); p.Y = bottom + R(8, 90); p.Vx = -R(90, 190); p.Vy = R(-4, 8); p.Life = 1.9 * life;
                    p.Kind = 'j'; p.Size = R(8, 20); p.C = rnd.NextDouble() < 0.7 ? Game.A : Game.B;
                    break;
                case "splat":    // Farbtropfen
                    p.X = R(x0 + 14, x1 - 14); p.Y = bottom + R(8, 26); p.Vy = R(10, 40); p.Grav = 420; p.Life = 0.9 * life;
                    p.Kind = 'd'; p.Size = R(2.4, 5); p.C = rnd.NextDouble() < 0.6 ? Game.A : Game.B;
                    break;
                case "mc":       // Blöcke bröckeln ab
                    p.X = R(x0 + 14, x1 - 14); p.Y = bottom + 4; p.Vy = -R(10, 60); p.Vx = R(-30, 30); p.Grav = 460; p.Life = 0.9 * life;
                    p.Kind = 'k'; p.Size = R(4, 7);
                    p.C = Game.Dark ? (rnd.NextDouble() < 0.5 ? Game.A : Game.B) : C(new[] { "#7ED244", "#6b4a31", "#5b3f2a", "#8a8a92" }[rnd.Next(4)]);
                    break;
                case "ww":       // Gischt
                    p.X = R(x0, x1); p.Y = bottom + R(6, 14); p.Vx = R(-28, 42); p.Vy = -R(8, 30); p.Grav = 150; p.Life = 1.1 * life;
                    p.Kind = 'd'; p.Size = R(1.2, 2.8); p.C = Game.Dark || rnd.NextDouble() < 0.4 ? Game.A : C("#FFFFFF");
                    break;
                case "cup":      // Papiersterne und Punkte mit Tuscherand
                    p.X = R(x0, x1); p.Y = bottom + R(12, 24); p.Vx = R(-20, 20); p.Vy = R(16, 32); p.Life = 2.2 * life;
                    p.Kind = rnd.NextDouble() < 0.6 ? 'y' : 'i'; p.Size = p.Kind == 'y' ? R(4, 7) : R(2.4, 4); p.C = rnd.NextDouble() < 0.5 ? Game.A : Game.B;
                    break;
                case "cyber":    // Bildstörungen
                    p.X = R(x0, x1); p.Y = bottom + R(8, 44); p.Vx = R(-60, 60); p.Vy = R(-5, 5); p.Life = 0.7 * life;
                    p.Kind = 'v'; p.Size = R(3, 14); p.C = rnd.NextDouble() < 0.55 ? Game.A : Game.B;
                    break;
                case "fallout":  // Leuchtstaub sinkt
                    p.X = R(x0, x1); p.Y = bottom + R(10, 30); p.Vx = R(-12, 12); p.Vy = R(12, 34); p.Life = 1.9 * life;
                    p.Kind = 'g'; p.Size = R(1.1, 2); p.C = rnd.NextDouble() < 0.7 ? Game.A : Game.B;
                    break;
                case "celeste":  // Schnee treibt nach links
                    p.X = R(x0 - 60, x1 + 130); p.Y = R(2, bottom + 30); p.Vx = -R(14, 26); p.Vy = R(20, 40); p.Life = 4.5 * life;
                    p.Kind = rnd.NextDouble() < 0.5 ? 'x' : 'o'; p.Size = p.Kind == 'x' ? R(2.6, 5) : R(1.2, 2.6); p.C = Game.Dark ? Game.B : C("#F4FBFF");
                    break;
                case "hades":    // Glut steigt auf
                    p.X = R(x0 - 20, x1 + 20); p.Y = bottom + R(16, 80); p.Vx = R(-14, 14); p.Vy = -R(24, 58); p.Life = 1.6 * life;
                    p.Kind = 'g'; p.Size = R(1.2, 2.6); p.C = rnd.NextDouble() is var h && h < 0.66 ? Game.A : h < 0.86 ? C("#FFC46B") : Game.B;
                    break;
                case "mv":       // gefaltete Dreiecke schweben
                    p.X = R(x0, x1); p.Y = bottom + R(16, 60); p.Vx = R(-8, 8); p.Vy = -R(8, 22); p.Life = 2.4 * life;
                    p.Kind = 'u'; p.Size = R(3, 6.4); p.C = rnd.Next(3) is var f && f == 0 ? Game.A : f == 1 ? Game.B : Game.Dark ? Game.A : C("#FFE3C4");
                    break;
                case "ac":       // Blätter
                    p.X = R(x0 - 20, x1 + 40); p.Y = bottom + R(4, 30); p.Vx = R(-24, 8); p.Vy = R(18, 34); p.Life = 3 * life;
                    p.Kind = 'l'; p.Size = R(4, 6.5); p.C = Game.Dark ? Game.B : rnd.NextDouble() < 0.65 ? Game.B : C("#FFC65C");
                    break;
            }
        }

        /// <summary>Ein Hinweis ist gekommen: ein kurzer Schwung Teilchen von der Insel weg.</summary>
        public void GameBurst()
        {
            if (Look != "game" || Game == null) return;
            double u = U;
            for (int i = 0, n = Math.Max(8, (int)((Game.Is == "zwie" ? 34 : 22) * Math.Min(1.4, 0.6 + Strength * 0.5))); i < n; i++)
            {
                var p = new Part { Sway = R(0, 6), Rot = R(0, 360), Kind = 'o' };
                GameSpawn(ref p);
                p.X = R(Pill.X, Pill.Right) / u;
                p.Y = Pill.Bottom / u + R(2, 16);
                p.Life = R(0.7, 1.6);
                if (Game.Dust is { } dust)
                {
                    (p.Vx, p.Vy) = dust.Way switch { 'a' => (R(-60, 60), -R(6, 40)), 'w' => (R(70, 210), R(-4, 34)), 'j' => (-R(120, 280), R(-6, 30)), _ => dust.Vy > 90 ? (dust.Vx, R(110, 190)) : (R(-70, 70), R(18, 80)) };
                    parts.Add(p);
                    continue;
                }
                (p.Vx, p.Vy) = Game.Is switch
                {
                    "wild" => (R(70, 190), R(-4, 34)),
                    "journey" => (-R(120, 300), R(-6, 30)),
                    "p5" => (R(-180, 180), R(60, 190)),
                    "splat" => (R(-170, 170), R(-60, 90)),
                    "mc" => (R(-110, 110), R(-150, 20)),
                    "hk" => (R(-50, 50), R(6, 40)),
                    "ww" => (R(-80, 130), -R(60, 130)),
                    "cyber" => (R(-160, 160), R(-20, 60)),
                    "hades" => (R(-65, 65), -R(10, 60)),
                    "celeste" => (R(-95, 95), R(-20, 80)),
                    _ => (R(-60, 60), R(20, 80))
                };
                parts.Add(p);
            }
        }

        /// <summary>Teilchen, die es nur in den Spiel-Stilen gibt (Ursprung liegt schon auf dem Teilchen).</summary>
        void GameDraw(DrawingContext dc, Part p, double a)
        {
            if (p.Kind == 'q')
            {
                double s = p.Size * (0.5 + 0.5 * Math.Min(1, p.Life));   // schrumpft, bevor es verschwindet
                dc.DrawRectangle(B(A(C("#0A0610"), 235 * a)), GameArt.P(GameArt.Al(p.C, a), 1.3, PenLineCap.Flat), new Rect(-s / 2, -s / 2, s, s));
                return;
            }
            if (p.Kind != 'w') { Bit(dc, p, a); return; }
            dc.PushTransform(new RotateTransform(Math.Sin(t * 1.2 + p.Sway) * 23));
            var pen = GameArt.P(GameArt.Al(p.C, a * 0.85), 1);
            dc.DrawLine(pen, default, new Point(0, p.Size * 1.8));
            for (int i = -3; i <= 3; i++) dc.DrawLine(pen, default, new Point(Math.Sin(i * 0.42) * p.Size * 1.35, -Math.Cos(i * 0.42) * p.Size * 1.35));
            dc.DrawEllipse(B(A(C("#B59A66"), 255 * a)), null, new Point(0, p.Size * 1.9), 1.5, 1.5);
            dc.Pop();
        }

        /// <summary>Splitter, Sandstrich, Farbtropfen, Block, Stern, Punkt, Störstreifen, Flocke und Dreieck.</summary>
        void Bit(DrawingContext dc, Part p, double a)
        {
            var c = GameArt.Al(p.C, a);
            double s = p.Size;
            switch (p.Kind)
            {
                case 'e':   // Blase
                    dc.DrawEllipse(null, GameArt.P(c, 1.3), default, s * 1.3, s * 1.3);
                    dc.DrawEllipse(B(c), null, new Point(-s * .5, -s * .55), s * .28, s * .28);
                    break;
                case 'r': dc.DrawLine(GameArt.P(c, 1.4), new Point(1.4 - Math.Sign(p.Vx), -s * 3), new Point(-1.4 + Math.Sign(p.Vx) * -1, s * 3)); break;   // Regen
                case 'n':   // Note
                    dc.DrawEllipse(B(c), null, new Point(-2.4, 5), 3.2, 2.4);
                    dc.DrawGeometry(null, GameArt.P(c, 1.7), G("M 0.6,4.6 L 0.6,-7 Q 2,-3 5.6,-3.4"));
                    break;
                case 'f':   // Feder
                    dc.PushTransform(new RotateTransform(p.Rot * 0.6));
                    dc.PushTransform(new ScaleTransform(s, s));
                    dc.DrawGeometry(B(c), null, G("M -3,0 Q 0,-1.6 3,0 Q 0,0.9 -3,0 Z"));
                    dc.DrawLine(GameArt.P(GameArt.Al(Colors.White, a * 0.55), 0.8 / Math.Max(1, Math.Round(s))), new Point(-4, 0), new Point(2.4, 0));
                    dc.Pop(); dc.Pop();
                    break;
                case 'v': dc.DrawRectangle(B(c), null, new Rect(-s, -0.9, s * 2, p.Sway < 1.8 ? 3.4 : 1.8)); break;
                case 'x':
                    for (int i = 0; i < 3; i++) { double z = p.Rot * 0.01 + i * Math.PI / 3; dc.DrawLine(GameArt.P(c, 1), new Point(Math.Cos(z) * s, Math.Sin(z) * s), new Point(-Math.Cos(z) * s, -Math.Sin(z) * s)); }
                    break;
                case 'y': case 'i': case 'u':
                    var form = G(p.Kind == 'y' ? "M 0,-1 L 0.26,-0.36 0.95,-0.31 0.43,0.14 0.59,0.81 0,0.45 -0.59,0.81 -0.43,0.14 -0.95,-0.31 -0.26,-0.36 Z" : p.Kind == 'i' ? "M -1,0 A 1,1 0 0 1 1,0 A 1,1 0 0 1 -1,0 Z" : "M 0,-1 L 0.87,0.5 -0.87,0.5 Z");
                    dc.PushTransform(new RotateTransform(p.Rot));
                    dc.PushTransform(new ScaleTransform(s, s));
                    if (Game?.Dark == true) dc.DrawGeometry(null, GameArt.P(c, 1.3 / Math.Round(s)), form);
                    else dc.DrawGeometry(B(c), p.Kind == 'u' ? null : GameArt.P(GameArt.Al(C("#1D1510"), a), 1.3 / Math.Round(s)), form);
                    dc.Pop(); dc.Pop();
                    break;
                case 'j': dc.DrawLine(GameArt.P(GameArt.Al(p.C, a * 0.6), 1.2), default, new Point(s, -s * 0.1)); break;
                case 'd':
                    double long_ = Math.Min(2.4, 1 + Math.Max(0, p.Vy) / 180);
                    if (Game?.Dark == true) dc.DrawEllipse(B(A(C("#000000"), 235 * a)), GameArt.P(c, 1.3), default, s, s * long_);
                    else dc.DrawEllipse(B(c), null, default, s, s * long_);
                    break;
                case 'z':
                    dc.PushTransform(new RotateTransform(p.Rot * 2.4));
                    dc.PushTransform(new ScaleTransform(s, s));
                    if (Game?.Dark == true) dc.DrawGeometry(B(A(C("#000000"), 235 * a)), GameArt.P(c, 0.2), G("M -1,-0.5 L 1.2,-0.2 -0.2,0.9 Z"));
                    else dc.DrawGeometry(B(c), null, G("M -1,-0.5 L 1.2,-0.2 -0.2,0.9 Z"));
                    dc.Pop(); dc.Pop();
                    break;
                case 'k':
                    dc.DrawRectangle(Game?.Dark == true ? B(A(C("#000000"), 235 * a)) : B(c), Game?.Dark == true ? GameArt.P(c, 1.2, PenLineCap.Flat) : GameArt.P(GameArt.Al(C("#101012"), a * 0.7), 1, PenLineCap.Flat), new Rect(-s / 2, -s / 2, s, s));
                    break;
            }
        }

        /// <summary>Feste Deko: Fels mit Kristallen (Tears of the Kingdom), Ranken an freien Enden (Twilight Princess).</summary>
        void GameUnder(DrawingContext dc, Rect r)
        {
            if (Game?.Is == "himmel") { if (Game.Place?.Clouds == true) Storm(dc, r); else Rock(dc, r); }
            if (Game?.Is == "zwie" && !Notch)
            {
                if (LeftFree < 1) Curls(dc, r.X + 2, r.Y + r.Height / 2, -1);
                if (RightFree < 1) Curls(dc, r.Right - 2, r.Y + r.Height / 2, 1);
            }
        }

        void Rock(DrawingContext dc, Rect r)
        {
            const int n = 22;
            double left = r.X + r.Height * 0.32, wide = r.Width - r.Height * 0.64, y = r.Bottom;
            if (wide < 40) return;
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(left, y - 1), true, true);
                for (int i = 0; i <= n; i++)
                    c.LineTo(new Point(left + wide * i / n, y - 1 + Math.Pow(Math.Sin(Math.PI * i / n), 0.7) * (13 + 17 * GameArt.Rnd(i, 3)) + (i % 2 == 1 || i == 0 || i == n ? 0 : 5)), true, true);
            }
            g.Freeze();
            if (Game.Dark)
            {
                dc.DrawGeometry(B("#050807"), null, g);
                GameArt.Glow(dc, g, Game.B, 1.2, 0.6, 0.5);
                for (int i = 0; i < 3; i++) GameArt.Glyph(dc, Game.Style, i * 2 + 1, r.X + r.Width * new[] { 0.27, 0.5, 0.71 }[i] - 7, y + 4, 14, Game.A, 0.62 + 0.38 * Math.Sin(t * 1.8 + i * 2));
                return;
            }
            var rock = Game.Place?.Rock ?? new[] { "#4D6258", "#26352F", "#16201C" };
            dc.DrawGeometry(GameArt.Lg(0, y - 1, 0, y + 34, C(rock[0]), C(rock[1]), C(rock[2])), P("#0C1512", 1.5), g);
            for (int i = 2; i < n - 1; i += 3)
            {
                double x = left + wide * i / n;
                dc.DrawLine(P("#1AFFFFFF", 1.2), new Point(x, y + 3), new Point(x + 4, y + 12 + 8 * GameArt.Rnd(i, 3)));
            }
            for (int i = 0; i < 3; i++)   // Kristalle
            {
                dc.PushTransform(new TranslateTransform(r.X + r.Width * new[] { 0.27, 0.5, 0.71 }[i], y + 5));
                double a = 0.65 + 0.35 * Math.Sin(t * 1.8 + i * 2);
                dc.DrawGeometry(B(A(Game.A, 50 * a)), null, G("M 0,-4 L 9,6 0,19 -9,6 Z"));
                dc.DrawGeometry(B(A(Game.A, 255 * a)), null, G("M 0,0 L 4,6 0,13 -4,6 Z"));
                dc.Pop();
            }
            for (int i = 0; i < 7; i++)   // Brocken, die darunter schweben
            {
                double s = 3 + 5 * GameArt.Rnd(i, 8);
                dc.PushTransform(new MatrixTransform(s, 0, 0, s, r.X + r.Width * (0.12 + 0.13 * i) + 6 * GameArt.Rnd(i), y + 36 + 16 * GameArt.Rnd(i, 5) + Math.Sin(t * 0.9 + i * 1.7) * 4));
                dc.DrawGeometry(B(Game.Place?.Rock == null ? "#33463D" : rock[1]), P("#0C1512", 0.25), G("M -1,-0.4 L 1,-0.5 0.5,0.6 -0.3,1 Z"));
                dc.Pop();
            }
        }

        /// <summary>Thunderhead Isles: Die Island liegt auf einer Gewitterwolke, ab und zu zuckt ein Blitz heraus.</summary>
        void Storm(DrawingContext dc, Rect r)
        {
            const int n = 9;
            var x = new Pinsel(dc) { Dark = Game.Dark, A1 = Game.A, B1 = Game.B };
            for (int i = 0; i < n; i++)
                Land.Puff(x, r.X + r.Width * (.06 + .88 * (i + .5) / n), r.Bottom + 8 + 4 * Math.Sin(t * .6 + i * 1.7), 1 + .3 * GameArt.Rnd(i, 3), new[] { "#4a5474", "#5c6788", "#3f4866" }[i % 3], i % 2);
            if (t % 5 >= .24 || GameArt.Rnd((int)(t * 9), 3) < .4) return;
            double a = r.X + r.Width * (.2 + .6 * GameArt.Rnd((int)(t / 5), 8)), y = r.Bottom;
            x.Begin().Go(a, y + 8, a - 9, y + 28, a + 3, y + 30, a - 8, y + 56).Glow(Game.A, 14, () => x.Line(Game.A, 2.2));
        }

        void Curls(DrawingContext dc, double x, double y, int side)
        {
            var metal = Game.Place?.Gold ?? new[] { "#F3DDA2", "#8F6A2E", "#D8B46A", "#6E4E1E", "#E9CB86" };
            const string big = "M 0,0 C 9,-1 17,-7 15,-15 C 13,-21 4,-20 5,-13.5 C 5.6,-10 10.4,-10.4 10,-13.6", small = "M 3,-1 Q 13,3 21,-1";
            foreach (int v in new[] { 1, -1 })
            {
                dc.PushTransform(new MatrixTransform(side * 1.05, 0, 0, v * 1.05, x, y));
                if (Game.Dark) GameArt.Glow(dc, G(big), Game.B, 1.8, 1, 0.5);
                else
                {
                    dc.DrawGeometry(null, P(metal[3], 3.4), G(big));
                    dc.DrawGeometry(null, P(metal[4], 2.1), G(big));
                    if (v > 0) dc.DrawGeometry(null, P(metal[2], 1.8), G(small));
                }
                dc.Pop();
            }
        }
    }
}
