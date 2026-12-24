using System;
using System.Collections.Generic;
using System.Windows.Media;
using static DynamicIsland.Land;

namespace DynamicIsland
{
    /// <summary>Landschaften und große Figuren der weiteren Zelda-Stile: Ocarina of Time, Majora’s Mask, Skyward Sword, A Link to the Past, Link’s Awakening und The Minish Cap.</summary>
    static class HeroScenes
    {
        // ---------------- Figuren ----------------
        /// <summary>Grimmiges Mondgesicht mit glühenden Augen; glow = wie stark sie leuchten.</summary>
        public static void Moon(Pinsel x, double cx, double cy, double r, double t, double glow = 1) => At(x, cx, cy, r / 50, () =>
        {
            x.Begin().Arc(0, 0, 50);
            if (x.Dark) Put(x, "", 1, 2);
            else
            {
                var skin = new Rays(0, 0, -10, -13, 64);
                skin.Stop(0, "#D8C6A8"); skin.Stop(.7, "#9A7F78"); skin.Stop(1, "#5a3f5a");
                x.Fill(skin.Brush);
                foreach (var (a, b, q) in new[] { (-30, -22, 7), (28, -30, 5), (34, 14, 6), (-34, 18, 5), (4, -38, 6) }) Dot(x, a, b, q, "#00000022");
            }
            void Stroke(string d, double w, bool first = false) => x.Use(G(d)).Line(x.Dark ? first ? x.A1 : x.B1 : (Ink)"#3a2238", w);
            Stroke("M -34,-16 L -9,-6 M 34,-16 L 9,-6", 5);
            Stroke("M 0,-6 L -6,14 L 6,14", 3);
            foreach (int s in new[] { -1, 1 })
            {
                x.Glow("#FF8A2B", 10 + 8 * glow, () => x.Begin().Oval(s * 20, 1, 8, 5.4, s * .3, 0, Tau).Fill(x.Dark ? x.A1 : (Ink)"#FFB03A"));
                Dot(x, s * 19 + 2 * Math.Sin(t), 1.4, 2.4, "#3a1208");
            }
            const string mouth = "M -22,24 Q 0,34 22,24 L 18,36 Q 0,42 -18,36 Z";
            x.Use(G(mouth)).Fill(x.Dark ? "#000000" : "#2c1428");
            Stroke(mouth, 2, true);
            foreach (int a in new[] { -14, -6, 2, 10 }) x.Rect(a, a == -14 || a == 10 ? 27 : 29, 5.4, 5, x.Dark ? x.A1.With("b0") : (Ink)"#EADFC4");
        });

        /// <summary>Flügel aus n langen Federn; side = -1 zeigt nach links.</summary>
        public static void Wing(Pinsel x, double cx, double cy, double s, int side, double t, string c1, string c2, int n = 6)
        {
            x.Save().Move(cx, cy).Scale(s * side, s);
            for (int i = n - 1; i >= 0; i--)
            {
                double l = 34 - i * 3.4;
                x.Save().Turn(-.62 + i * .24 + .05 * Math.Sin(t * 2 + i * .4));
                Put(x.Begin().M(-4, -4).Q(l * .6, -8, l, 1).Q(l * .5, 6, -4, 4).Z(), i % 2 != 0 ? c2 : c1, i % 2, 1.3, "#b8a888");
                x.Restore();
            }
            x.Restore();
        }

        /// <summary>Großer Vogel im Flug nach rechts.</summary>
        public static void Bird(Pinsel x, double cx, double cy, double s, double t, string body, string wing, string beak) => At(x, cx, cy, s, () =>
        {
            double q = Math.Sin(t * 5) * 13;
            Put(x.Begin().M(-4, -2).Q(-14, -16 - q * .5, -34, -10 - q).Q(-26, -4 - q * .7, -22, -3 - q * .4).Q(-14, 2, -2, 5).Z(), wing, 1, 1.4, "#5e0f14");
            Put(x.Begin().M(-26, 3).L(-13, 1).Q(2, -7, 15, -4).Q(22, -8, 26, -4).L(20, 2).Q(8, 9, -12, 5).L(-28, 9).Z(), body, 0, 1.5, "#5e0f14");
            Put(x.Begin().M(24.6, -5.4).Q(33, -5, 34.6, 1).Q(28, .6, 24, -.6).Z(), beak, 1, 1.1);
            Put(x.Begin().M(2, -2).Q(-4, -18 - q, -20, -26 - q * 1.3).Q(-14, -14 - q, -12, -10 - q * .6).Q(-8, 0, 2, 5).Z(), body, 0, 1.4, "#5e0f14");
            x.Rect(20, -4.4, 2.2, 2.2, x.Dark ? x.A1 : (Ink)"#2a1410");
        });

        public static void Acorn(Pinsel x, double cx, double cy, double s, double turn = 0) => At(x, cx, cy, s, () =>
        {
            Put(x, G("M -8,0 C -8,9 -3,13 0,16 C 3,13 8,9 8,0 Z"), "#C98A45", 1, 1.4, "#5a3414");
            Put(x, G("M -10,1 C -11,-9 11,-9 10,1 Q 0,4 -10,1 Z M -1.4,-6 L -1,-11 L 2,-11 L 1.4,-6 Z"), "#7a4e24", 0, 1.4, "#3c2410");
        }, turn);

        /// <summary>Riesiges Blatt mit Adern, das sich leicht bewegt.</summary>
        public static void BigLeaf(Pinsel x, double cx, double cy, double l, double turn, string c, string vein, double t, int second)
        {
            x.Save().Move(cx, cy).Turn(turn + .03 * Math.Sin(t * 1.3 + cx));
            Put(x.Begin().M(0, 0).B(l * .2, -l * .34, l * .7, -l * .3, l, 0).B(l * .7, l * .26, l * .2, l * .3, 0, 0).Z(), c, second, 1.5, "#1c4a1a");
            x.Begin().M(0, 0).L(l * .92, 0);
            for (int i = 1; i < 5; i++)
            {
                double u = i / 5.4;
                x.M(l * u, 0).L(l * (u + .13), -l * .16 * (1 - u * .4)).M(l * u, 0).L(l * (u + .13), l * .14 * (1 - u * .4));
            }
            x.Line(x.Dark ? (second != 0 ? x.B1 : x.A1).With("90") : (Ink)vein, 1.4).Restore();
        }

        /// <summary>Marienkäfer, läuft nach rechts.</summary>
        public static void Ladybird(Pinsel x, double cx, double cy, double s) => At(x, cx, cy, s, () =>
        {
            Ink dark = x.Dark ? x.A1 : (Ink)"#2a0f0c";
            Put(x.Begin().Arc(0, 0, 8, Math.PI, Tau).Z(), "#E8483A", 1, 1.3, "#3c0f0a");
            Dot(x, 8, -2, 3, dark);
            foreach (var (a, b) in new[] { (-4, -3), (1, -5), (4, -2) }) Dot(x, a, b, 1.3, dark);
        });

        // ---------------- Pixel-Bilder ----------------
        public static readonly string[] Bush = { "..xxxx..", ".xhhggx.", "xhhggggx", "xhgggdgx", "xggdgggx", "xgggggdx", ".xddddx.", "..xxxx.." };
        public static readonly string[] Oak = { "...xxxxxx...", "..xhhhgggx..", ".xhhggggggx.", "xhhgghgggggx", "xhggggggdggx", "xgggdgggggdx", "xggggggdgggx", ".xgdgggggdx.", "..xddddddx..", "...xsbbsx...", "...xsbbsx...", "..xssbbssx.." };
        static readonly string[] Palms = { "..xxx.xxx..", ".xhhhxhhhx.", "xhxxhhhxxhx", "xx..xhx..xx", "....xsx....", "....xsx....", "...xsx.....", "...xsx.....", "...xsx....." };
        static readonly string[] Hut = { ".xxxxxx.", "xhhhhhhx", "xhhhhhhx", "xxxxxxxx", "xhxhhxhx", "xhxhhhhx" }, Sail = { "..x.", ".xhx", "xhhx", "xxxx" };
        /// <summary>Farben von Busch und Baum in der Light World und in der Dark World (Umriss, hell, Grün, dunkel, Stamm, Stamm hell).</summary>
        public static readonly string[] Bright = { "#123018", "#A6E86A", "#4FA83E", "#2f7a2c", "#5a3a1c", "#8a5a2c" }, Gloom = { "#1c0a26", "#C98AE8", "#8A4AB0", "#5a2a7a", "#3a2038", "#5a3450" };
        /// <summary>Die vier Töne von Link’s Awakening, dunkel bis hell.</summary>
        public static readonly string[] Greens = { "#10220F", "#33632E", "#74B23C", "#DDF08C" };

        /// <summary>Kleiner Busch für die Enden der Island.</summary>
        public static void Shrub(Pinsel x, double cx, double cy, double c, bool dark) => Pixel.Picture(x, "busch" + (dark ? "2" : "1"), Bush, cx, cy, c, "xhgdsb", dark ? Gloom : Bright, dark ? 1 : 0);

        /// <summary>Links die Light World, rechts die Dark World; die Grenze wandert langsam hin und her.</summary>
        public static void Past(Pinsel x, double top, double t)
        {
            const int c = 8;
            double m = 35.5 + 1.5 * Math.Sin(t * .4);
            int edge = (int)Math.Floor(m);
            bool D(double i) => i > edge;
            double mid = (edge + 1) * c;
            if (!x.Dark)
            {
                for (int i = 0; i < 4; i++)
                {
                    double y = i == 0 ? Math.Min(0, top) - 4 : Of(i, 0, 5, 9, 14) * c, low = 264 - y;
                    x.Rect(-4, y, mid + 4, low, Of(i, "#4f9ae0", "#6fb2ea", "#94caf0", "#c0e2f4"));
                    x.Rect(mid, y, 572 - mid, low, Of(i, "#2a1440", "#3a1c56", "#54286e", "#7a3a80"));
                }
            }
            Still(x, $"alttp/{edge}", x =>
            {
                if (!x.Dark)
                {
                    x.Rect(-4, 18 * c, mid + 4, 264 - 18 * c, "#62b442");
                    x.Rect(mid, 18 * c, 572 - mid, 264 - 18 * c, "#603a76");
                    var ground = new List<(int, int, string)>();
                    for (int i = 0; i < 71; i++) for (int j = 18; j < 33; j++)
                        if (Rnd(i, j) is var z && z > .5) ground.Add((i, j, D(i) ? z > .86 ? "#8a5aa0" : "#6a4280" : z > .86 ? "#9ade62" : "#6cc04a"));
                    Pixel.Paint(x, ground, c);
                }
                var walls = new List<(int, int, string)>();
                for (int i = 33; i < 51; i++) for (int j = 9; j < 20; j++)   // Schloss mit zwei Türmen und offenem Tor
                {
                    bool tower = i < 37 || i > 46;
                    if (!tower && j < 11 || j == (tower ? 9 : 11) && i % 2 != 0 || i >= 41 && i <= 42 && j > 16) continue;
                    double z = Rnd(i, j);
                    walls.Add((i, j, j == 13 && (i == 35 || i == 48 || i == 39 || i == 44) ? "#1a1420" : D(i) ? z > .5 ? "#54404e" : "#46343f" : z > .5 ? "#c9c2a8" : "#b8b094"));
                }
                for (int q = 0; q < 3; q++) for (int a = 0; a <= q * 2; a++) walls.Add((41 - q + a, 8 + q, "#b8443a"));
                Stamp(x, walls, 1, c);
                if (x.Dark) Stroke(x.Begin().M(0, 160).L(568, 160), "", 1.6);
                void Plant(string[] rows, string name, double a, double b, double s, double at) { bool d = D(a / c + at); Pixel.Picture(x, null, rows, a, b, s, "xhgdsb", d ? Gloom : Bright, d ? 1 : 0); }
                foreach (var (a, b, s) in new[] { (60, 110, 5), (130, 96, 4.4), (204, 118, 5), (440, 104, 5), (506, 118, 5.4), (14, 150, 5.6), (110, 168, 5.6), (470, 172, 5.8), (532, 186, 5.2) }) Plant(Oak, "baum", a, b, s, 3);
                foreach (var (a, b) in new[] { (186, 196), (222, 212), (250, 190), (336, 196), (368, 214), (400, 198) }) Plant(Bush, "busch", a, b, 3.6, 1);
            });
            if (x.Dark) { Stroke(x.Begin().M(m * c, top).L(m * c, 256), "", 1.6, 1); return; }
            x.Save(); x.Alpha *= .75;
            for (int j = (int)Math.Floor(top / c); j < 33; j++) x.Rect(edge * c + 3, j * c, 3, c, j % 2 != 0 ? "#FFF6D0" : "#F2CE6B");
            x.Restore();
        }

        static readonly int[] surf = { 0, 0, 1, 1, 1, 0, 0, 0 };

        /// <summary>Strand mit Palmen und Hütte, dahinter der Berg mit dem großen Ei. Alles in vier Grüntönen.</summary>
        public static void Awakening(Pinsel x, double top, double t)
        {
            const int c = 8;
            string[] g = Greens;
            int s = (int)Math.Floor(t * 2);
            if (!x.Dark) x.Rect(-4, Math.Min(0, top) - 4, 576, 60 - Math.Min(0, top), g[1]);
            Still(x, "la/0", x =>
            {
                if (x.Dark) return;
                x.Rect(-4, 6 * c, 576, 216, g[2]);
                x.Rect(-4, 16 * c, 576, 136, g[3]);
                var o = new List<(int, int, string)>();
                for (int i = 0; i < 71; i++) for (int j = 6; j < 33; j++)
                {
                    if (j < 12 && (i + j) % 2 != 0) o.Add((i, j, g[1]));
                    else if (j >= 16 && (j < 21 ? (i + j) % 2 != 0 : (i * 7 + j * 5) % 11 == 0)) o.Add((i, j, g[2]));
                }
                Pixel.Paint(x, o, c);
            });
            if (!x.Dark)
                foreach (var (a, b, n) in new[] { (6, 5, 7), (8, 4, 3), (24, 8, 8), (27, 7, 3), (58, 5, 8), (60, 4, 4) }) x.Rect((a * 8 + s * 4) % 640 - 40, b * c, n * c, c, g[3]);
            Still(x, "la/1", x =>
            {
                var hill = new List<(int, int, string)>(); var egg = new List<(int, int, string)>();
                for (int j = 10; j < 21; j++)
                {
                    int w = (int)Math.Round((j - 8) * 1.55 + 1.5 * Rnd(j));
                    for (int i = -w; i <= w; i++) hill.Add((42 + i, j, g[i < -w * .2 || Mod(i + j, 2) != 0 && i < w * .3 ? 1 : 0]));
                }
                Stamp(x, hill, 1, c);
                for (int j = 0; j < 8; j++)
                {
                    int w = Of(j, 1, 2, 3, 3, 4, 4, 3, 2);
                    for (int i = -w; i <= w; i++) egg.Add((42 + i, 3 + j, g[j == 2 && (i == -1 || i == 2) || j == 4 && (i == -3 || i == 1) || j == 5 && i == 3 ? 1 : i > w * .5 ? 2 : 3]));
                }
                Stamp(x, egg, 0, c);
                foreach (var (a, b, q) in new[] { (16, 104, 6), (86, 118, 5), (500, 100, 6), (452, 124, 5) }) Pixel.Picture(x, null, Palms, a, b, q, "xhs", new[] { g[0], g[2], g[1] }, 1);
                Pixel.Picture(x, null, Hut, 196, 136, 6, "xh", new[] { g[0], g[3] }, 0);
                });
            void Boat() => Pixel.Picture(x, "segel", Sail, 260, 196, 5, "xh", new[] { g[0], g[2] }, 0);
            if (x.Dark)
            {
                x.Begin();
                for (int i = 0; i <= 71; i++) { double y = (25 + surf[Mod(i + s, 8)]) * c; x.L(i * c, y).L(i * c + c, y); }
                Stroke(x, "", 1.8);
                Boat();
                return;
            }
            var sea = new List<(int, int, string)>();
            for (int i = 0; i < 71; i++)
                for (int j = 25 + surf[Mod(i + s, 8)], first = j; j < 33; j++) sea.Add((i, j, g[j == first || (i + j * 3 + s) % 7 == 0 ? 3 : (i + j) % 2 != 0 ? 2 : 1]));
            Pixel.Paint(x, sea, c);
            Boat();
        }

        // ---------------- Landschaften ----------------

        /// <summary>Abendhimmel über einem Schloss, dahinter ein Vulkan.</summary>
        public static void Ocarina(Pinsel x, double top, double t)
        {
            Still(x, $"oot/0/{top}", x =>
            {
                Heaven(x, top, "#1c2f6a", "#4a5fa8", "#d98a7a", "#f8cf8a");
            });
            Stars(x, 24, "#fff", t, 70);
            Still(x, "oot/1", x =>
            {
                Ridge(x, 164, 46, 90, 3, "#4a4a80"); Put(x.Begin().M(396, 190).L(452, 86).L(486, 90).L(560, 190), "#5a3f62");
                x.Glow("#FFB070", 16, () =>
                {
                    x.Begin().Oval(468, 70, 42, 9);
                    if (x.Dark) Stroke(x, "", 2, 1);
                    else
                    {
                        x.FillWith = "#f3b48ac0"; x.Fill();
                    }
                });
                x.Begin();
                x.Go(196, 196, 196, 132, 190, 132, 200, 112, 210, 132, 210, 146, 230, 146, 230, 98, 224, 98, 238, 70, 252, 98, 246, 98, 246, 120, 272, 120, 272, 76, 264, 76, 282, 40, 300, 76, 292, 76, 292, 146, 314, 146, 314, 120, 308, 120, 319, 98, 330, 120, 324, 120, 324, 196);
                x.Z(); Put(x, "#2c2f5c", 1);
                foreach (var (a, b) in new[] { (238, 108), (282, 92), (282, 112), (258, 140), (203, 146), (319, 136), (240, 168), (282, 168) })
                {
                    x.Glow("#FFD98A", 7, () =>
                    {
                        x.FillWith = x.Dark ? x.A1 : (Ink)"#FFD98A"; x.Rect(a - 2, b - 5, 4, 9);
                    });
                }
                Hills(x, 196, 12, 6, 1, "#3a6a48");
                Put(x.Begin().M(330, 200).B(280, 214, 420, 226, 370, 262).L(460, 262).B(470, 226, 330, 214, 346, 200).Z(), "#5f86c8");
                Tree(x, 60, 218, 1.2, "#4a3020", "#2f6a3c", "#4a8a4c"); Tree(x, 520, 222, 1.4, "#4a3020", "#2f6a3c", "#4a8a4c");
                Hills(x, 240, 7, 8, 3, "#2c5a38", 1); Stroke(x.Begin().M(96, 232).Q(160, 218, 232, 232), "#8a6238", 3.4, 1);
                x.Begin();
                for (int i = 0; i < 8; i++) x.M(100 + i * 18, 222).L(100 + i * 18, 240);
                Stroke(x, "#8a6238", 3.4, 1);
            });
            Blades(x, 260, new[] { "#2c5a38", "#3f7a48", "#5a9a58" }, t, h: 14, n: 110);
        }

        /// <summary>Eine Stadt mit Uhrturm und Wimpeln, über ihr hängt der Mond.</summary>
        public static void Majora(Pinsel x, double top, double t)
        {
            Still(x, $"mm/0/{top}", x =>
            {
                Heaven(x, top, "#160a2a", "#3c1a56", "#8a3a6a", "#e07a4a");
            });
            Stars(x, 40, "#fff", t, 120);
            Moon(x, 484, 128 + 3 * Math.Sin(t * .5), 50, t, .6 + .4 * Math.Sin(t * 1.6));
            Still(x, "mm/1", x =>
            {
                Ridge(x, 190, 26, 64, 5, "#2c1442");
                Put(x.Begin().Go(268, 212, 268, 120, 260, 120, 260, 106, 266, 106, 290, 70, 314, 106, 320, 106, 320, 120, 312, 120, 312, 212).Z(), "#4a2a48", 1);
                Disc(x, 290, 140, 17, "#F2DFA8", 0, 10);
                for (int i = 0; i < 12; i++)
                {
                    var a = i * Tau / 12; x.FillWith = x.Dark ? x.B1 : (Ink)"#6a3a2a";
                    x.Rect(290 + Math.Cos(a) * 13 - 1, 140 + Math.Sin(a) * 13 - 1, 2, 2);
                }
            });
            Stroke(x.Begin().M(290, 140).L(290 + Math.Cos(t * .4 - 1.57) * 11, 140 + Math.Sin(t * .4 - 1.57) * 11).M(290, 140).L(290 + Math.Cos(t * .04) * 7, 140 + Math.Sin(t * .04) * 7), "#4a1f2a", 2.2, 1);
            void H(Pinsel x, int a, int w, int h, string f, string d)
            {
                Put(x.Begin().Box(a, 214 - h, w, h + 4), f, 1, 1.3);
                Put(x.Begin().M(a - 5, 214 - h).L(a + w / 2.0, 214 - h - w * .5).L(a + w + 5, 214 - h).Z(), d, 0, 1.3);
                x.Glow("#FFC24A", 7, () =>
                {
                    x.FillWith = x.Dark ? x.A1 : (Ink)"#FFC24A"; x.Rect(a + w * .3, 214 - h * .64, w * .18, h * .24);
                    x.Rect(a + w * .6, 214 - h * .64, w * .18, h * .24);
                });
            }
            Still(x, "mm/2", x =>
            {
                H(x, 126, 46, 42, "#5a3450", "#a8433a"); H(x, 184, 38, 58, "#4a3a5c", "#3f7a7a");
                H(x, 228, 30, 36, "#5a3450", "#c98a2e"); H(x, 330, 40, 46, "#4a3a5c", "#a8433a");
                H(x, 382, 50, 36, "#5a3450", "#3f7a7a"); H(x, 446, 38, 56, "#4a3a5c", "#c98a2e");
                H(x, 500, 48, 40, "#5a3450", "#a8433a");
                Stroke(x.Begin().M(60, 150).Q(160, 186, 262, 126).M(320, 126).Q(430, 186, 560, 142), "#3a2238", 1.6, 1);
                for (int i = 0; i < 14; i++)
                {
                    var l = i < 7; var u = (l ? i : i - 7) / 6.6 + .05; var a = l ? 60 + 202 * u : 320 + 240 * u;
                    var b = l ? 150 * Math.Pow(1 - u, 2) + 2 * 186 * u * (1 - u) + 126 * u * u : 126 * Math.Pow(1 - u, 2) + 2 * 186 * u * (1 - u) + 142 * u * u;
                    Put(x.Begin().M(a - 5, b).L(a + 5, b).L(a, b + 11).Z(), Of(i % 4, "#E8B23A", "#C2324A", "#3FA88A", "#B565FF"), i % 2, 1.2);
                }
                Hills(x, 216, 4, 7, 1, "#241036", 1);
            });
        }

        /// <summary>Inseln über den Wolken, dazwischen fliegt ein großer Vogel.</summary>
        public static void Skyward(Pinsel x, double top, double t)
        {
            Still(x, $"ss/0/{top}", x =>
            {
                Heaven(x, top, "#3f86c8", "#7fb8e0", "#c8e2ee", "#fbe6c8");
                if (!x.Dark)
                {
                    for (int i = 0; i < 14; i++)
                    {
                        x.FillWith = i % 2 != 0 ? "#ffffff14" : "#ffe0c014";
                        x.Begin().Oval(Rnd(i, 3) * 568, Rnd(i, 5) * 150, 60 + 60 * Rnd(i, 7), 16 + 16 * Rnd(i, 8)).Fill();
                    }
                }
                Disc(x, 110, 66, 18, "#FFF8E0", 1, 22); Puff(x, 250, 60, 1.3, "#ffffffc0"); Puff(x, 520, 44, 1.1, "#ffffffb0");
            });
            var y = 150 + 4 * Math.Sin(t * .6);
            Floating(x, 390, y, 96, "#a88a6a", "#7fb85a", 0);
            Put(x.Begin().M(374, y - 4).L(378, y - 52).B(362, y - 60, 364, y - 88, 384, y - 94).L(382, y - 104).L(392, y - 96).B(414, y - 90, 416, y - 62, 402, y - 52).L(406, y - 4).Z(), "#d8cbb0", 1);
            Put(x.Begin().M(376, y - 34).Q(348, y - 52, 342, y - 22).Q(360, y - 22, 377, y - 14).M(404, y - 34).Q(432, y - 52, 438, y - 22).Q(420, y - 22, 403, y - 14), "#c6b698", 1);
            foreach (var (a, s) in new[] { (312, .7), (462, .8) }) Tree(x, a, y - 3, s, "#7a5a3a", "#5fa04a", "#82be62");
            foreach (var (a, b, w) in new[] { (214, 184, 34), (526, 176, 30) })
            {
                var z = b + 4 * Math.Sin(t * .7 + a); Floating(x, a, z, w, "#a88a6a", "#7fb85a", 0);
                Fir(x, a, z - 3, .6, "#5a9a5a", "#6b4a24");
            }
            Falls(x, 452, y + 2, 232, 7, "#d8f0fa", t);
            foreach (var q in new[] { 226, 244 })
            {
                for (int i = 0; i < 9; i++) Puff(x, (i * 78 + t * (q - 214) * .6) % 690 - 54, q + 6 * Rnd(i, q), 1.45, q > 240 ? "#ffffff" : "#dcebf4", i % 2);
            }
            var u = t * .09 % 1.3;
            Bird(x, -40 + u * 650, 96 - 34 * Math.Sin(u * 2.4), 1.5, t, "#E2464C", "#B52E38", "#F2B84A");
        }

        /// <summary>Pilzhäuser und Gänseblümchen, von ganz unten gesehen.</summary>
        public static void Minish(Pinsel x, double top, double t)
        {
            Still(x, $"minish/0/{top}", x =>
            {
                Heaven(x, top, "#6fc4e8", "#a6dcec", "#d8efc8", "#f2edb0"); Disc(x, 424, 92, 20, "#FFF9DC", 1, 24);
                Hills(x, 150, 16, 5, 2, "#a8d88a"); Hills(x, 176, 12, 7, .6, "#82c468");
                foreach (var (a, s, f) in new[] { (388, 2.5, "#E8564A"), (494, 3.1, "#D8433A"), (254, 1.5, "#E8954A") })
                {
                    Shroom(x, a, 218, s, "#F6EBD2", f, "#FFF6E4", 1); var q = s;
                    Put(x.Begin().Gate(a - 2.6 * q, 218 - 9 * q, 5.2 * q, 10 * q, 2.6 * q), "#7a4e24", 0, 1.3);
                    x.Glow("#FFE08A", 8, () =>
                    {
                        x.Begin().Arc(a, 218 - 13.4 * q, 1.7 * q); x.FillWith = x.Dark ? x.A1 : (Ink)"#FFD96A"; x.Fill();
                    });
                }
            });
            foreach (var (a, h, c) in new[] { (70, 120, "#FFFFFF"), (146, 84, "#FFD9E6"), (446, 96, "#FFFFFF") })
            {
                var s = 5 * Math.Sin(t * .9 + a); var hy = 238 - h;
                Stroke(x.Begin().M(a, 244).Q(a - 6, 238 - h * .5, a + s, hy), "#4a9a3c", 5);
                BigLeaf(x, a - 2, 206, 30, -.5, "#5aae46", "#2c6a28", t, 0);
                for (int i = 0; i < 9; i++)
                {
                    var q = i * Tau / 9 + .1 * Math.Sin(t * .6);
                    Put(x.Begin().Oval(a + s + Math.Cos(q) * 14, hy + Math.Sin(q) * 12, 9, 5.4, q, 0, 7), c, 1, 1.2, "#c8b8a8");
                }
                Disc(x, a + s, hy, 7, "#F6C43A", 0);
            }
            Still(x, "minish/1", x =>
            {
                Hills(x, 230, 6, 8, 1, "#5aae46");
            });
            for (int i = 0; i < 26; i++)
            {
                var a = i * 23 + 8 * Rnd(i); var H = 46 + 50 * Rnd(i, 3) * (i < 7 || i > 19 ? 1 : .35);
                var s = 7 * Math.Sin(t * 1.1 + i * .8);
                Put(x.Begin().M(a - 7, 262).Q(a - 4, 262 - H * .6, a + s, 262 - H).Q(a + 7, 262 - H * .5, a + 8, 262), Of(i % 3, "#3f8a36", "#4f9a40", "#6cb84e"), i % 4 == 1 ? 1 : 0, 1.3);
            }
            Still(x, "minish/2", x =>
            {
                Acorn(x, 212, 232, 1.7, .5);
            });
            var u = t * .05 % 1;
            At(x, 120 + u * 330, 232 - 6 * Math.Sin(u * 9), 1.5, () =>
            {
                Put(x.Begin().Arc(0, 0, 8, Math.PI, Tau).Z(), "#E8483A", 1, 1.3, "#3c0f0a");
                Dot(x, 8, -2, 3, x.Dark ? x.A1 : (Ink)"#2a0f0c");
                foreach (var (a, b) in new[] { (-4, -3), (1, -5), (4, -2) }) Dot(x, a, b, 1.3, x.Dark ? x.A1 : (Ink)"#2a0f0c");
            });
        }
    }
}
