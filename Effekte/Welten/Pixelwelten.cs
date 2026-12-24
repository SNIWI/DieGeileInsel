using System;
using System.Collections.Generic;
using static DynamicIsland.Land;
using static DynamicIsland.HeroParts;

namespace DynamicIsland
{
    /// <summary>Welten der beiden Pixel-Stile: A Link to the Past (ohne Light World) und Link’s Awakening (ohne Toronbo Shores).</summary>
    static class PixelPlaces
    {
        const int c = 8;
        /// <summary>So viele Reihen reicht der Himmel über das Bild hinaus, falls die Seite höher ist.</summary>
        const int Above = -40;
        static readonly string[] village = { "#2a1410", "#7a3a28", "#D8894A", "#FFE9B0" }, mist = { "#0c1c20", "#1f4a4c", "#4a9a8a", "#CFF5E0" };

        public static readonly Dictionary<string, GamePlace> Past = new Dictionary<string, GamePlace>
        {
            ["dark"] = new GamePlace
            {
                Flip = true,
                Scene = Gloom,
                Dust = new Dust { Way = 'v', Kind = 'k', Colors = new[] { "#C77DFF", "#E8783A", "#8A4AB0" }, Rate = 3.4, Size = 1.6 }
            }
        };

        public static readonly Dictionary<string, GamePlace> Island = new Dictionary<string, GamePlace>
        {
            ["mabe"] = new GamePlace
            {
                Tint = Tones(village, "#4a2418", "#3a1c14"),
                Near = new[] { 0, 0, 1, 2, 1, 0, 0, 0 }, Far = new[] { 0, 0, 0, 1, 0, 0, 0, 0 },
                Scene = Mabe,
                Dust = new Dust { Way = 'v', Kind = 'k', Colors = new[] { "#FFE9B0", "#D8894A" }, Rate = 3, Size = 1.5 }
            },
            ["forest"] = new GamePlace
            {
                Tint = Tones(mist, "#14302f", "#102726"),
                Near = new[] { 1, 2, 3, 1, 0, 2, 1, 0 }, Far = new[] { 0, 1, 1, 0, 0, 1, 0, 0 },
                Scene = Forest,
                Dust = new Dust { Way = 'a', Kind = 'k', Colors = new[] { "#CFF5E0", "#4a9a8a" }, Rate = 3, Size = 1.4, Sway = 24 }
            }
        };

        /// <summary>Statt der vier Grüntöne vier andere, dazu Muster und Grund der Fläche.</summary>
        static Dictionary<string, string> Tones(string[] to, string dots, string ground)
        {
            var g = HeroScenes.Greens;
            return Swap($"{g[0]} {to[0]}", $"{g[1]} {to[1]}", $"{g[2]} {to[2]}", $"{g[3]} {to[3]}", $"#1b3a1b {dots}", $"#152d15 {ground}");
        }

        // ---------------- A Link to the Past ----------------
        static readonly string[] skull = { ".xxxxxx.", "xhhhhhhx", "xhddhddx", "xhddhddx", "xhhhdhhx", ".xhhhhx.", ".xhdhdx.", "..xxxx.." };

        /// <summary>Eine goldene Pyramide im violetten Zwielicht, ab und zu blitzt es.</summary>
        static void Gloom(Pinsel x, double top, double t)
        {
            bool flash = t * .37 % 1 < .05;
            if (!x.Dark)
                for (int i = 0; i < 4; i++)
                {
                    double y = i == 0 ? Math.Min(0, top) - 4 : Of(i, 0, 5, 9, 14) * c;
                    x.Rect(-4, y, 576, 264 - y, flash && i < 2 ? "#6a4a8a" : Of(i, "#1c0e30", "#2e1646", "#4a2262", "#7a3a70"));
                }
            Still(x, "alttp:dark/0", x =>
            {
                if (x.Dark) return;
                x.Rect(-4, 18 * c, 576, 264 - 18 * c, "#603a76");
                var ground = new List<(int, int, string)>();
                for (int i = 0; i < 71; i++) for (int j = 18; j < 33; j++)
                    if (Rnd(i, j) is var z && z > .5) ground.Add((i, j, z > .86 ? "#8a5aa0" : "#6a4280"));
                Pixel.Paint(x, ground, c);
            });
            Clouds(x, t, "#3a1c56", 1, (4, 3, 9), (7, 2, 4), (26, 5, 8), (52, 3, 10), (56, 2, 4));
            if (flash) Stroke(x.Begin().Go(476, -4, 464, 30, 482, 34, 462, 74, 478, 78, 458, 132), "#FFF6D0", 4, 1, 12);
            Still(x, "alttp:dark/1", x =>
            {
                var stone = new List<(int, int, string)>();
                for (int q = 0; q < 7; q++)
                    for (int w = (int)(16 - q * 2.1), i = -w; i <= w; i++)
                        for (int j = 0; j < 2; j++)
                            if (Rnd(i + 40, q * 2 + j) is var z) stone.Add((35 + i, 18 - q * 2 + j, j == 0 ? z > .6 ? "#e8c070" : "#d8a850" : Math.Abs(i) < 2 ? "#4a2c18" : i > w * .3 ? "#8a5a2c" : z > .5 ? "#b8843c" : "#a87434"));
                Stamp(x, stone, 0, c);
                Stamp(x, new[] { (33, 5, "#5fe08a"), (35, 5, "#5fe08a"), (37, 5, "#5fe08a") }, 1, c);
                if (x.Dark) Stroke(x.Begin().M(0, 160).L(150, 160).M(418, 160).L(568, 160), "", 1.6);
                foreach (var (a, b, s) in new[] { (36, 108, 5.4), (96, 122, 4.6), (478, 108, 5.4), (530, 120, 5), (8, 156, 5.8), (70, 172, 5.4), (506, 166, 5.8) }) Pixel.Picture(x, null, HeroScenes.Oak, a, b, s, "xhgdsb", HeroScenes.Gloom, 0);
                foreach (var (a, b, s) in new[] { (168, 196, 4), (396, 206, 3.4) }) Pixel.Picture(x, null, skull, a, b, s, "xhd", new[] { "#1c0a26", "#e8dcc0", "#3a2038" }, 1);
                foreach (var (a, b) in new[] { (214, 218), (250, 206), (322, 212), (356, 224), (448, 214) }) Pixel.Picture(x, null, HeroScenes.Bush, a, b, 3.6, "xhgdsb", HeroScenes.Gloom, 0);
            });
        }

        /// <summary>Wolken aus Kästchen, die langsam nach rechts ziehen: Spalte, Reihe, Länge.</summary>
        static void Clouds(Pinsel x, double t, string color, int second, params (int A, int B, int N)[] all)
        {
            var o = new List<(int, int, string)>();
            int m = (int)Math.Floor(t * .8);
            foreach (var (a, b, n) in all) for (int i = 0; i < n; i++) o.Add((Mod(a + i + m, 78) - 4, b, color));
            Stamp(x, o, second, c);
        }

        // ---------------- Link’s Awakening ----------------
        /// <summary>Kästchen der ganzen Fläche: tone gibt den Farbton 0 bis 3.</summary>
        static void Tiles(Pinsel x, string key, string[] tones, Func<int, int, int> tone) => Still(x, key, x =>
        {
            if (x.Dark) return;
            var o = new List<(int, int, string)>();
            for (int i = 0; i < 71; i++) for (int j = Above; j < 33; j++) o.Add((i, j, tones[tone(i, j)]));
            Pixel.Paint(x, o, c);
        });

        static readonly string[] house =
        {
            "....xxxxxxxxxx....", "..xxhhhhhhhhhhxx..", ".xhhghhghhghhghhx.", "xhhghhghhghhghhghx", "xxxxxxxxxxxxxxxxxx", ".xwwwwwwwwwwwwwwx.",
            ".xwxxxwwwwwwxxxwx.", ".xwxlxwxxxxwxlxwx.", ".xwxxxwxddxwxxxwx.", ".xwwwwwxddxwwwwwx.", ".xxxxxxxxxxxxxxxx."
        };
        static readonly string[] cock1 = { "..xx..x", ".xlx.xx", "xxxxxxx", ".xxxxx.", "..xxx..", "...x...", "..xxx.." }, cock2 = { "x..xx..", "xx.xlx.", "xxxxxxx", ".xxxxx.", "..xxx..", "...x...", "..xxx.." };
        static readonly string[] bloom1 = { ".h.", "hxh", ".h.", ".s." }, bloom2 = { "h.h", ".x.", "h.h", ".s." };
        static readonly string[] pet = { ".xxx..", "xhhhx.", "xhlhxx", "xhhhx.", ".xxx..", ".x.x.." };

        /// <summary>Ein kleines Dorf am Abend, auf dem Dach dreht sich ein Hahn.</summary>
        static void Mabe(Pinsel x, double top, double t)
        {
            var g = village;
            int s = (int)Math.Floor(t * 2);
            Tiles(x, "la:mabe/0", g, (i, j) => j < 7 ? Mod(i + j, 2) != 0 ? 2 : 3 : j < 11 ? 3
                : j < 17 ? (i * 3 + j) % 9 == 0 ? 3 : j - 14 + 2 * Math.Sin(i * .22) > 0 ? (i + j) % 2 != 0 ? 2 : 1 : 3
                : j < 21 ? (i + j) % 2 != 0 ? 2 : 3 : (i * 7 + j * 5) % 13 == 0 ? 1 : (i * 5 + j * 3) % 11 == 0 ? 3 : 2);
            Clouds(x, t, g[3], 0, (8, 3, 8), (11, 2, 4), (40, 4, 9), (44, 3, 4));
            Still(x, "la:mabe/1", x =>
            {
                var tones = new[] { g[0], g[1], g[2], g[3], g[2], g[1] };
                Pixel.Picture(x, null, house, 60, 104, 7, "xhgwld", tones, 1);
                Pixel.Picture(x, null, house, 384, 96, 7.4, "xhgwld", tones, 1);
            });
            bool turned = Math.Sin(t * 1.2) > 0;
            Pixel.Picture(x, turned ? "hahn1" : "hahn2", turned ? cock1 : cock2, 430, 62, 5, "xl", new[] { g[0], g[3] }, 0);
            Still(x, "la:mabe/2", x =>
            {
                var tones = new[] { g[0], g[3], g[2], g[1], g[0], g[1] };
                Pixel.Picture(x, null, HeroScenes.Oak, 220, 112, 6, "xhgdsb", tones, 0);
                Pixel.Picture(x, null, HeroScenes.Oak, 300, 124, 5, "xhgdsb", tones, 0);
                var fence = new List<(int, int, string)>();
                for (int i = 0; i < 71; i++)
                {
                    if (i > 25 && i < 31 || i > 42 && i < 47) continue;   // Durchgänge
                    if (i % 3 == 0) for (int j = 24; j < 27; j++) fence.Add((i, j, g[0])); else fence.Add((i, 25, g[3]));
                }
                Stamp(x, fence, 1, c);
            });
            for (int i = 0; i < 11; i++)
            {
                bool one = Mod(s + i, 2) != 0;
                Pixel.Picture(x, (one ? "blume1" : "blume2") + i % 2 + "m", one ? bloom1 : bloom2, 20 + i * 52, 222 + 10 * Rnd(i, 3), 4.4, "hxs", new[] { g[3], g[1], g[0] }, i % 2);
            }
            Pixel.Picture(x, "tier-m", pet, 204 + Math.Round(16 * Math.Sin(t * .5)) * 4, 216, 4.4, "xhl", new[] { g[0], g[3], g[0] }, 0);
        }

        static readonly string[] cap = { "..xxxx..", ".xhhghx.", "xhghhhgx", "xxxxxxxx", "..xwwx..", "..xwwx..", "..xxxx.." }, eyes = { "xx.xx" };
        static readonly string[] raccoon = { ".xx....", "xhhx.xx", "xhlxxhx", "xhhhhhx", ".xhhhx.", ".x.x.x." };

        /// <summary>Dichter Wald im Nebel mit Mond, Pilzen und Augenpaaren im Dunkeln.</summary>
        static void Forest(Pinsel x, double top, double t)
        {
            var g = mist;
            int s = (int)Math.Floor(t * 2);
            void Trunk(Pinsel x, int i, int w, int high, int light)
            {
                var o = new List<(int, int, string)>();
                for (int a = 0; a < w; a++) for (int j = 0; j < high; j++) o.Add((i + a, j, g[a == 0 ? 0 : a == 1 ? light : (a + j) % 5 == 0 ? light : 0]));
                foreach (int a in new[] { -1, w }) { o.Add((i + a, high - 1, g[0])); o.Add((i + a, high - 2, g[0])); }
                Stamp(x, o, 1, c);
            }
            Tiles(x, "la:forest/0", g, (i, j) =>
            {
                double d = Math.Sqrt((i - 55) * (i - 55) + (j - 8) * (j - 8));
                if (d < 4) return 3;
                if (d < 7 && (i + j) % 2 != 0) return 2;
                return j < 9 ? 0 : j < 16 ? (i + j) % 2 != 0 ? 0 : 1 : j < 22 ? 1 : (i * 7 + j * 5) % 9 == 0 ? 2 : (i + j) % 2 != 0 ? 1 : 0;
            });
            Still(x, "la:forest/1", x =>
            {
                foreach (var (i, w) in new[] { (6, 3), (18, 2), (29, 3), (40, 2), (63, 2) }) Trunk(x, i, w, 21, 1);
                var crown = new List<(int, int, string)>();
                for (int i = 0; i < 71; i++)
                {
                    int h = 3 + (int)Math.Round(2.2 * Rnd(i / 3, 7) + 1.4 * Math.Sin(i * .8));
                    for (int j = Above; j < h; j++) crown.Add((i, j, g[j == h - 1 && i % 2 != 0 ? 1 : 0]));
                }
                Stamp(x, crown, 0, c);
                if (x.Dark) Stroke(x.Begin().Arc(444, 68, 30), "", 1.8);
            });
            if (!x.Dark)   // Nebelstreifen
            {
                x.Save(); x.Alpha *= .75;
                foreach (var (a, b, n) in new[] { (0, 17, 26), (22, 19, 30), (44, 16, 24) })
                    for (int i = 0; i < n; i++) if ((i + s) % 3 != 0) x.Rect(((a + i) * 8 + (int)Math.Floor(t * 4) * 2) % 600 - 20, b * c, 8, 4, g[2]);
                x.Restore();
            }
            Still(x, "la:forest/2", x =>
            {
                Trunk(x, -1, 5, 27, 1); Trunk(x, 66, 5, 27, 1); Trunk(x, 45, 4, 25, 1);
                foreach (var (a, b, q) in new[] { (96, 186, 6), (196, 204, 5), (300, 190, 6.4), (356, 214, 4.6), (456, 208, 5) }) Pixel.Picture(x, null, cap, a, b, q, "xhgw", new[] { g[0], g[2], g[3], g[3] }, 0);
            });
            foreach (var (a, b) in new[] { (150, 150), (270, 132), (350, 156) }) if ((s + a) % 5 != 0) Pixel.Picture(x, "augen", eyes, a, b, 5, "x", new[] { g[3] }, 0);
            Pixel.Picture(x, "tier-f", raccoon, 232 + Math.Round(12 * Math.Sin(t * .6)) * 4, 214, 4.6, "xhl", new[] { g[0], g[3], g[0] }, 1);
        }
    }
}
