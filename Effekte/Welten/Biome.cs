using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using static DynamicIsland.Land;
using static DynamicIsland.Grounds;

namespace DynamicIsland
{
    /// <summary>Biome von Minecraft.</summary>
    static class BlockPlaces
    {
        public static readonly Dictionary<string, GamePlace> All = new Dictionary<string, GamePlace>
        {
            ["plains"] = new GamePlace
            {
                Biome = new Biome
                {
                    Top = new[] { "#7ED244", "#6cc038", "#8fe255" },
                    Dirt = new[] { "#5b3f2a", "#6b4a31", "#4e3524" },
                    Inner = new[] { "#26262b", "#2b2b31", "#222226", "#2f2f36" },
                    Rock = new[] { "#4a4a52", "#55555e", "#414149" },
                    Ore = "#FFD25E",
                    Sky = new[] { "#24508f", "#2b5fa8", "#356db8", "#437dc6", "#548dd1", "#689ddb", "#7fb0e4", "#97c2ec" },
                    Sun = new[] { "#FFF6C0", "#FFE98A" },
                    Clouds = "#ffffffb8",
                    Plants = new[]
                    {
                        (-22, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#5fb52e", false), (-1, -4, 3, 2, "#FF6B6B", true), (0, -4, 1, 1, "#fff8d0", false) }),
                        (-13, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#5fb52e", false), (1, -1, 1, 1, "#5fb52e", false), (-1, -1, 1, 1, "#5fb52e", false) }),
                        (-6, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#5fb52e", false), (1, -1, 1, 1, "#5fb52e", false), (-1, -1, 1, 1, "#5fb52e", false) }),
                        (9, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#5fb52e", false), (1, -1, 1, 1, "#5fb52e", false), (-1, -1, 1, 1, "#5fb52e", false) }),
                        (17, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#5fb52e", false), (-1, -4, 3, 2, "#FFE066", true), (0, -4, 1, 1, "#fff8d0", false) }),
                        (24, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#5fb52e", false), (1, -1, 1, 1, "#5fb52e", false), (-1, -1, 1, 1, "#5fb52e", false) })
                    },
                    Front = PlainsFront
                },
                Dust = new Dust { Way = 'v', Kind = 'k', Colors = new[] { "#7ED244", "#6b4a31" }, Rate = 1.6 }
            },
            ["desert"] = new GamePlace
            {
                Biome = new Biome
                {
                    Top = new[] { "#EAD79C", "#E3CE8E", "#F0E0AC" },
                    Dirt = new[] { "#D6C07E", "#CDB574", "#DCC88A" },
                    Inner = new[] { "#2c261a", "#322b1e", "#272216" },
                    Rock = new[] { "#C2A768", "#B99D5E", "#CBB174" },
                    Ore = "#E8873A",
                    Sky = new[] { "#2f77b8", "#4289c6", "#5a9cd2", "#79b2dd", "#9cc8e4", "#c3dcdf", "#e6e3c4" },
                    Sun = new[] { "#FFFBE0", "#FFE98A" },
                    Amp = 1.8,
                    Plants = new[]
                    {
                        (-20, new (double, double, double, double, string, bool)[] { (0, -6, 1, 6, "#4f9a3a", false), (-2, -4, 1, 2, "#4f9a3a", false), (-1, -3, 1, 1, "#4f9a3a", false) }),
                        (-9, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#8a6236", false), (-1, -3, 1, 1, "#8a6236", false), (1, -3, 1, 1, "#8a6236", false) }),
                        (12, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#8a6236", false), (1, -3, 1, 1, "#8a6236", false) }),
                        (21, new (double, double, double, double, string, bool)[] { (0, -5, 1, 5, "#4f9a3a", false), (1, -3, 1, 1, "#4f9a3a", false), (2, -4, 1, 2, "#4f9a3a", false) })
                    },
                    Back = DesertBack,
                    Front = DesertFront
                },
                Dust = new Dust { Way = 'w', Kind = 'k', Colors = new[] { "#EAD79C", "#D6C07E" }, Rate = 4, Size = 1.4 }
            },
            ["snowy"] = new GamePlace
            {
                Biome = new Biome
                {
                    Top = new[] { "#F7FCFF", "#EAF5FC", "#FFFFFF" },
                    Dirt = new[] { "#5b3f2a", "#6b4a31", "#4e3524" },
                    Inner = new[] { "#26262b", "#2b2b31", "#222226", "#2f2f36" },
                    Rock = new[] { "#4a4a52", "#55555e", "#414149" },
                    Ore = "#7FE3FF",
                    Sky = new[] { "#5f7a99", "#6d89a8", "#7f9ab6", "#93abc4", "#a9bed2", "#c0d0df", "#d8e3ec" },
                    Clouds = "#ffffff90",
                    Plants = new[]
                    {
                        (-21, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#6b4323", false), (-1, -4, 3, 2, "#2f5f45", false), (0, -6, 1, 2, "#F7FCFF", false) }),
                        (-4, new (double, double, double, double, string, bool)[] { (-1, -1, 4, 1, "#F7FCFF", false) }),
                        (8, new (double, double, double, double, string, bool)[] { (-1, -1, 3, 1, "#F7FCFF", false) }),
                        (20, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#6b4323", false), (-1, -4, 3, 2, "#2f5f45", false), (0, -6, 1, 2, "#F7FCFF", false) })
                    },
                    Front = SnowyFront
                },
                Dust = new Dust { Way = 'v', Kind = 'k', Colors = new[] { "#FFFFFF", "#DDF3FF" }, Rate = 6, Size = 1.5, Vy = 22 }
            },
            ["cherry"] = new GamePlace
            {
                Biome = new Biome
                {
                    Top = new[] { "#93D867", "#84CB59", "#A2E276" },
                    Dirt = new[] { "#5b3f2a", "#6b4a31", "#4e3524" },
                    Inner = new[] { "#26262b", "#2b2b31", "#222226", "#2f2f36" },
                    Rock = new[] { "#4a4a52", "#55555e", "#414149" },
                    Ore = "#FF9CCB",
                    Sky = new[] { "#5a86c9", "#7397d4", "#8fa8dd", "#aeb9e4", "#ccc8e8", "#e6d3e6", "#f6dde6" },
                    Sun = new[] { "#FFFDF0", "#FFE9C8" },
                    Clouds = "#ffffffc0",
                    Plants = new[]
                    {
                        (-24, new (double, double, double, double, string, bool)[] { (-2, -1, 5, 1, "#FFB7DA", true), (0, -2, 2, 1, "#FFD3E8", false) }),
                        (-15, new (double, double, double, double, string, bool)[] { (0, -1, 2, 1, "#FFB7DA", true) }),
                        (-4, new (double, double, double, double, string, bool)[] { (0, -1, 3, 1, "#FFD3E8", false) }),
                        (10, new (double, double, double, double, string, bool)[] { (0, -1, 2, 1, "#FFB7DA", true) }),
                        (19, new (double, double, double, double, string, bool)[] { (-2, -1, 6, 1, "#FFB7DA", true), (-1, -2, 3, 1, "#FFD3E8", false) })
                    },
                    Front = CherryFront
                },
                Dust = new Dust { Way = 'v', Kind = 'k', Colors = new[] { "#FFB7DA", "#FFD3E8", "#F48FC0" }, Rate = 6, Size = 1.5, Vy = 18, Vx = 14, Sway = 22 }
            },
            ["mushroom"] = new GamePlace
            {
                Biome = new Biome
                {
                    Top = new[] { "#8f7f92", "#827186", "#9c8c9f" },
                    Dirt = new[] { "#5b3f2a", "#6b4a31", "#4e3524" },
                    Inner = new[] { "#26262b", "#2b2b31", "#222226", "#2f2f36" },
                    Rock = new[] { "#4a4a52", "#55555e", "#414149" },
                    Ore = "#FF6A5C",
                    Sky = new[] { "#38507e", "#485f8e", "#5b709d", "#7383ad", "#8f99bd", "#aeb0ca", "#cbc6d4" },
                    Sun = new[] { "#FFF6C0", "#FFE98A" },
                    Clouds = "#ffffff90",
                    Plants = new[]
                    {
                        (-21, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#E9DCC8", false), (-2, -5, 5, 3, "#D8433A", false), (-1, -5, 1, 1, "#ffffff", false), (1, -4, 1, 1, "#ffffff", false) }),
                        (-7, new (double, double, double, double, string, bool)[] { (0, -1, 1, 1, "#E9DCC8", false), (-1, -3, 3, 2, "#A9774F", false) }),
                        (11, new (double, double, double, double, string, bool)[] { (0, -1, 1, 1, "#E9DCC8", false), (-1, -3, 3, 2, "#D8433A", false) }),
                        (20, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#E9DCC8", false), (-2, -4, 5, 2, "#A9774F", false) })
                    },
                    Front = MushroomFront
                },
                Dust = new Dust { Way = 'a', Kind = 'k', Colors = new[] { "#C7B1D6", "#ffffff" }, Rate = 3, Size = 1.2 }
            },
            ["ocean"] = new GamePlace
            {
                Biome = new Biome
                {
                    Top = new[] { "#4C97F2", "#3F86E6", "#62A8F7" },
                    Dirt = new[] { "#2F6BCB", "#2A61BC", "#3676D8" },
                    Inner = new[] { "#10264c", "#122b55", "#0e2143" },
                    Rock = new[] { "#D9CB95", "#CFC088", "#E2D5A3" },
                    Ore = "#FF86B4",
                    Sky = new[] { "#7fd0f2", "#4fb6ea", "#3a9fe0", "#2f8ad2", "#2877c2", "#2267b0", "#1e5a9e" },
                    High = 26,
                    Amp = 1.6,
                    Plants = new[]
                    {
                        (-22, new (double, double, double, double, string, bool)[] { (-1, -1, 4, 1, "#BFEBFF", false) }),
                        (-10, new (double, double, double, double, string, bool)[] { (0, -1, 3, 1, "#BFEBFF", false) }),
                        (6, new (double, double, double, double, string, bool)[] { (0, -1, 5, 1, "#BFEBFF", false) }),
                        (20, new (double, double, double, double, string, bool)[] { (-1, -1, 3, 1, "#BFEBFF", false) })
                    },
                    Back = OceanBack,
                    Front = OceanFront
                },
                Dust = new Dust { Way = 'a', Kind = 'e', Colors = new[] { "#D6F4FF", "#9FE2FF" }, Rate = 5, Size = 2.6 }
            },
            ["deepdark"] = new GamePlace
            {
                Biome = new Biome
                {
                    Top = new[] { "#0d2f3a", "#0a2730", "#124150" },
                    Dirt = new[] { "#2f2f36", "#292930", "#35353c" },
                    Inner = new[] { "#17171b", "#1b1b20", "#141418" },
                    Rock = new[] { "#26262c", "#2b2b32", "#212127" },
                    Ore = "#35E8E4",
                    Sky = new[] { "#08090c", "#0a0c10", "#0c0f14", "#0e1319", "#10171e" },
                    Amp = 2.2,
                    Rise = .1,
                    Plants = new[]
                    {
                        (-20, new (double, double, double, double, string, bool)[] { (-2, -1, 5, 1, "#0d2f3a", false), (-2, -3, 1, 2, "#35E8E4", true), (2, -3, 1, 2, "#35E8E4", true) }),
                        (-8, new (double, double, double, double, string, bool)[] { (0, -1, 2, 1, "#35E8E4", true) }),
                        (9, new (double, double, double, double, string, bool)[] { (0, -1, 2, 1, "#35E8E4", true) }),
                        (19, new (double, double, double, double, string, bool)[] { (-2, -1, 5, 1, "#0d2f3a", false), (-2, -2, 1, 1, "#D7DDB8", false), (0, -3, 1, 2, "#35E8E4", true), (2, -2, 1, 1, "#D7DDB8", false) })
                    },
                    Back = DeepDarkBack,
                    Front = DeepDarkFront
                },
                Dust = new Dust { Way = 'a', Kind = 'k', Colors = new[] { "#35E8E4", "#9FF7F4" }, Rate = 3, Size = 1.3, Sway = 20 }
            },
            ["nether"] = new GamePlace
            {
                Biome = new Biome
                {
                    Top = new[] { "#A83239", "#94272E", "#BC3D45" },
                    Dirt = new[] { "#6E2A2A", "#612323", "#7B3232" },
                    Inner = new[] { "#231012", "#291315", "#1f0e10" },
                    Rock = new[] { "#5a2222", "#662828", "#4f1d1d" },
                    Ore = "#FFB03A",
                    Sky = new[] { "#1c0708", "#260a0b", "#320e0e", "#421412", "#561b15", "#6e2518" },
                    Amp = 3,
                    Plants = new[]
                    {
                        (-21, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#8a2a30", false), (-1, -4, 3, 2, "#E0454F", true), (0, -5, 1, 1, "#FFB03A", false) }),
                        (-10, new (double, double, double, double, string, bool)[] { (0, -1, 1, 1, "#E0454F", true) }),
                        (7, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#FF8A3C", false), (-1, -1, 3, 1, "#FFB03A", false) }),
                        (20, new (double, double, double, double, string, bool)[] { (0, -2, 1, 2, "#8a2a30", false), (-1, -4, 3, 2, "#E0454F", true) })
                    },
                    Back = NetherBack,
                    Front = NetherFront
                },
                Dust = new Dust { Way = 'a', Kind = 'k', Colors = new[] { "#FFB03A", "#FF6A2B", "#8a8a8a" }, Rate = 7, Size = 1.3, Sway = 16 }
            },
            ["end"] = new GamePlace
            {
                Biome = new Biome
                {
                    Top = new[] { "#E8EBAF", "#DEE2A2", "#F0F3BD" },
                    Dirt = new[] { "#D2D693", "#C8CC88", "#DBDF9E" },
                    Inner = new[] { "#17121f", "#1b1524", "#130f1a" },
                    Rock = new[] { "#D6DA98", "#CCD08C", "#E0E4A6" },
                    Ore = "#C77DFF",
                    Sky = new[] { "#07050b", "#09070e", "#0c0912", "#100c17", "#14101d" },
                    High = 25.4,
                    Amp = 1.6,
                    Rise = .06,
                    Plants = new[]
                    {
                        (-21, new (double, double, double, double, string, bool)[] { (0, -3, 1, 3, "#7b4f86", false), (1, -4, 1, 2, "#7b4f86", false), (1, -5, 1, 1, "#E8D3F2", false), (-1, -3, 1, 1, "#7b4f86", false) }),
                        (-7, new (double, double, double, double, string, bool)[] { (0, -1, 2, 1, "#EDF0A6", true) }),
                        (10, new (double, double, double, double, string, bool)[] { (0, -1, 1, 1, "#EDF0A6", true) }),
                        (20, new (double, double, double, double, string, bool)[] { (0, -4, 1, 4, "#7b4f86", false), (-1, -3, 1, 1, "#7b4f86", false), (0, -5, 1, 1, "#E8D3F2", false) })
                    },
                    Back = EndBack,
                    Front = EndFront
                },
                Dust = new Dust { Way = 'a', Kind = 'k', Colors = new[] { "#C77DFF", "#E0A8FF", "#8a3fd0" }, Rate = 5, Size = 1.3, Sway = 20 }
            }
        };

        /// <summary>Bäume auf der Wiese.</summary>
        static void PlainsFront(Pinsel x, Func<int, int> H, double t)
        {
            Still(x, "mc:plains/f/0", x =>
            {
                foreach (var (i, h) in new[] { (6, 5), (57, 6), (65, 5) }) BlockTree(x, i, H(i), h, Wood, Leaves);
            });
        }

        static void DesertBack(Pinsel x, Func<int, int> H, double t)
        {
            var o = new List<(int I, int J, string C)>();
            Still(x, "mc:desert/b/0", x =>
            {
                for (int b = 0; b < 9; b++) o.AddRange(Blocks(38 - b, 14 + b, 2 * b + 1, 1, (a, q) => Pick(new[] { "#D9BE78", "#CFB36C", "#E2C986" }, Rnd(a + b * 3, b))));
                Stamp(x, o);
            });
        }

        /// <summary>Kakteen, dahinter eine Pyramide.</summary>
        static void DesertFront(Pinsel x, Func<int, int> H, double t)
        {
            Still(x, "mc:desert/f/0", x =>
            {
                foreach (var (i, h, l, r) in new[] { (7, 6, 3, 2), (22, 4, 0, 2), (60, 7, 2, 4) })
                {
                    var g = H(i); var o = Blocks(i, g - h, 1, h, (a, b) => b % 2 != 0 ? "#4f9a3a" : "#5bab43");
                    if (l != 0)
                    {
                        o.Add((i - 1, g - l, "#4f9a3a")); o.Add((i - 2, g - l, "#4f9a3a")); o.Add((i - 2, g - l - 1, "#5bab43"));
                    }
                    if (r != 0)
                    {
                        o.Add((i + 1, g - r, "#4f9a3a")); o.Add((i + 2, g - r, "#4f9a3a")); o.Add((i + 2, g - r - 1, "#5bab43"));
                    }
                    Stamp(x, o, 1);
                }
            });
        }

        /// <summary>Verschneite Fichten und ein Hügel aus Schnee.</summary>
        static void SnowyFront(Pinsel x, Func<int, int> H, double t)
        {
            Still(x, "mc:snowy/f/0", x =>
            {
                foreach (var (i, h) in new[] { (5, 10), (13, 8), (62, 11) }) BlockFir(x, i, H(i), h, Wood, new[] { "#2f5f45", "#28523b", "#376b4f" }, "#F7FCFF");
            });
            var g = H(44);
            var o = new List<(int I, int J, string C)>();
            Still(x, "mc:snowy/f/1", x =>
            {
                for (int b = 0; b < 4; b++)
                {
                    var w = Of(b, 1, 2, 3, 3);
                    for (int a = -w; a <= w; a++)
                    {
                        if (!(b > 1 && Math.Abs(a) < 1)) o.Add((44 + a, g - 4 + b, (a + b) % 2 != 0 ? "#DDEAF4" : "#F2F8FC"));
                    }
                }
                Stamp(x, o, 1);
            });
        }

        /// <summary>Kirschbäume in voller Blüte.</summary>
        static void CherryFront(Pinsel x, Func<int, int> H, double t)
        {
            void b(Pinsel x, int i, int h)
            {
                var g = H(i);
                Stamp(x, Join(Blocks(i, g - h, 1, h, (a, b) => b % 2 != 0 ? "#3a2230" : "#4a2c3c"), new[] { (i - 1, g - h + 1, "#3a2230"), (i + 1, g - h, "#3a2230"), (i + 2, g - h - 1, "#3a2230") }));
                var o = new List<(int I, int J, string C)>();
                for (int a = -5; a <= 5; a++)
                {
                    for (int q = 0; q < 5; q++)
                    {
                        var e = Math.Pow(a / 5.4, 2) + Math.Pow((q - 2) / 2.6, 2);
                        if (e < 1.02 && !(q == 4 && Math.Abs(a) % 3 == 1)) o.Add((i + a, g - h - 5 + q, Pick(new[] { "#FFB7DA", "#F9A3CE", "#FFC9E3" }, Rnd(i + a, q))));
                    }
                }
                foreach (var a in new[] { -4, -1, 3 }) o.Add((i + a, g - h, "#F9A3CE"));
                Stamp(x, o);
            }
            Still(x, "mc:cherry/f/0", x =>
            {
                b(x, 9, 6); b(x, 59, 7);
            });
        }

        /// <summary>Riesige Pilze.</summary>
        static void MushroomFront(Pinsel x, Func<int, int> H, double t)
        {
            void rot(Pinsel x, int i, int h)
            {
                var g = H(i); Stamp(x, Blocks(i, g - h, 1, h, (a, b) => b % 2 != 0 ? "#E9DCC8" : "#DCCDB6"), 1);
                var o = new List<(int I, int J, string C)>();
                for (int b = 0; b < 4; b++)
                {
                    var w = b == 0 ? 2 : 3;
                    for (int a = -w; a <= w; a++) o.Add((i + a, g - h - 4 + b, Rnd(i + a, b + 2) > .76 ? "#F6EEE4" : (b % 2 != 0 ? "#CF3B33" : "#DB453B")));
                }
                Stamp(x, o);
            }
            void br(Pinsel x, int i, int h)
            {
                var g = H(i); Stamp(x, Blocks(i, g - h, 1, h, "#E9DCC8"), 1);
                Stamp(x, Blocks(i - 4, g - h - 1, 9, 1, (a, _) => a % 2 != 0 ? "#9B6B45" : "#A9774F"));
            }
            Still(x, "mc:mushroom/f/0", x =>
            {
                rot(x, 8, 7); br(x, 21, 5); rot(x, 60, 8); br(x, 48, 4);
            });
        }

        static void OceanBack(Pinsel x, Func<int, int> H, double t)
        {
            if (x.Dark)
            {
                x.Begin().M(-9, 262);
                for (int i = 0; i <= 71; i++)
                {
                    var y = (9 + (Rnd(i >> 2, (int)Math.Floor(t)) > .5 ? 0 : 1)) * 8; x.L(i * 8, y).L(i * 8 + 8, y);
                }
                x.Glow(x.A1, 8, () =>
                {
                    x.LineWith = x.A1; x.Thick = 1.6; x.Line();
                });
                return;
            }
            x.FillWith = "#ffffff50";
            for (int i = 0; i < 71; i++)
            {
                if (Rnd(i >> 2, (int)Math.Floor(t)) > .5) x.Rect(i * 8, 64, 8.2, 8);
            }
            Still(x, "mc:ocean/b/0", x =>
            {
                x.FillWith = "#ffffff10";
                foreach (var a in new[] { 90, 250, 430 }) x.Begin().M(a, 64).L(a + 34, 64).L(a - 30, 250).L(a - 90, 250).Fill();
            });
        }

        /// <summary>Korallen, Seegras und Fische.</summary>
        static void OceanFront(Pinsel x, Func<int, int> H, double t)
        {
            var R = new[] { "#FF6F9F", "#F55A8C", "#FF8AB2" };
            var G = new[] { "#F7D13D", "#E9BF2B" };
            var V = new[] { "#A45CE0", "#9348D4" };
            var B = new[] { "#3F6CF0", "#5580F5" };
            void ko(Pinsel x, int i, (int, int)[] L, string[] f, int n = 0) => Stamp(x, L.Select(q => (i + q.Item1, H(i) - 1 - q.Item2, Pick(f, Rnd(i + q.Item1, q.Item2)))), n);
            Still(x, "mc:ocean/f/0", x =>
            {
                ko(x, 7, new[] { (0, 0), (0, 1), (0, 2), (-1, 2), (-2, 3), (-1, 3), (1, 2), (2, 3), (2, 4), (0, 3), (0, 4) }, R, 1);
                ko(x, 16, new[] { (0, 0), (1, 0), (-1, 1), (0, 1), (1, 1), (2, 1), (0, 2), (1, 2) }, G);
                ko(x, 54, new[] { (0, 0), (0, 1), (-1, 1), (-1, 2), (1, 1), (1, 2), (1, 3), (0, 2) }, V, 1);
                ko(x, 63, new[] { (0, 0), (0, 1), (0, 2), (1, 2), (2, 2), (2, 3), (-1, 1), (-2, 1), (-2, 2), (-2, 3) }, R, 1);
                ko(x, 46, new[] { (0, 0), (1, 0), (0, 1) }, B);
                foreach (var i in new[] { 2, 26, 39, 69 })
                {
                    var g = H(i); var h = 4 + (int)Math.Floor(3 * Rnd(i));
                    Stamp(x, Blocks(i, g - h, 1, h, (a, b) => b % 2 != 0 ? "#4f9a3a" : "#3f8430"));
                }
            });
            foreach (var (o, j, f, r) in new[] { (.0, 17, "#FF9A2B", 1), (.45, 13, "#FFD94A", -1), (.7, 20, "#FF9A2B", 1) })
            {
                var u = (t * .035 + o) % 1; var i = (int)Math.Round((r > 0 ? u : 1 - u) * 78 - 4);
                Stamp(x, new[] { (i, j, f), (i + 1, j, "#ffffff"), (i + 2, j, f), (i + (r > 0 ? -1 : 3), j - 1, f), (i + (r > 0 ? -1 : 3), j + 1, f) }, 1);
            }
        }

        static void DeepDarkBack(Pinsel x, Func<int, int> H, double t)
        {
            var o = new List<(int I, int J, string C)>();
            Still(x, "mc:deepdark/b/0", x =>
            {
                for (int i = 0; i < 71; i++)
                {
                    var d = (int)Math.Round(6 + 3 * Math.Sin(i * .4) + 3 * Rnd(i, 3));
                    for (int j = -22; j < d; j++) o.Add((i, j, Pick(new[] { "#1c1c21", "#212127", "#18181c" }, Rnd(i, j + 40))));
                }
                if (!x.Dark) Stamp(x, o);
            });
            var s = Blocks(40, 9, 3, 15, (a, b) => Pick(new[] { "#2b3036", "#333941" }, Rnd(a, b)));
            var q = Join(Blocks(36, 8, 11, 2, "#333941"), Blocks(35, 10, 2, 5, "#2b3036"), Blocks(46, 10, 2, 5, "#2b3036"), s.Where(q => q.I != 41).ToList());
            Still(x, "mc:deepdark/b/1", x =>
            {
                Stamp(x, q, 1);
            });
            if (!x.Dark)
            {
                var g = .55 + .35 * Math.Sin(t * 1.4); x.Alpha = g;
                x.Glow("#35E8E4", 14, () =>
                {
                    x.FillWith = "#35E8E4"; x.Rect(37 * 8, 11 * 8, 8 * 8.0, 3);
                });
                x.Alpha = 1;
            }
        }

        /// <summary>Ein Tor tief unter der Erde, am Boden glimmt es.</summary>
        static void DeepDarkFront(Pinsel x, Func<int, int> H, double t)
        {
            for (int i = 0; i < 71; i++)
            {
                var z = Rnd(i, 77);
                if (z > .72)
                {
                    var a = .35 + .65 * Math.Abs(Math.Sin(t * 1.3 + i));
                    x.Glow(x.A1, 8, () =>
                    {
                        x.Alpha = a; x.FillWith = "#35E8E4"; x.Rect(i * 8 + 2, H(i) * 8 + 2, 4, 3); x.Alpha = 1;
                    });
                }
            }
            Still(x, "mc:deepdark/f/0", x =>
            {
                foreach (var i in new[] { 9, 24, 60 })
                {
                    var g = H(i);
                    Stamp(x, new[] { (i - 2, g - 1, "#0d2f3a"), (i - 1, g - 1, "#124150"), (i, g - 1, "#0d2f3a"), (i + 1, g - 1, "#124150"), (i + 2, g - 1, "#0d2f3a") }, 0);
                    Stamp(x, new[] { (i - 2, g - 2, "#D7DDB8"), (i - 2, g - 3, "#C9CFA8"), (i + 2, g - 2, "#D7DDB8"), (i + 2, g - 3, "#C9CFA8") }, 1);
                }
            });
        }

        static void NetherBack(Pinsel x, Func<int, int> H, double t)
        {
            var o = new List<(int I, int J, string C)>();
            Still(x, "mc:nether/b/0", x =>
            {
                for (int i = 0; i < 71; i++)
                {
                    var d = (int)Math.Round(4 + 3 * Math.Sin(i * .33 + 1) + 3 * Rnd(i, 3));
                    for (int j = -22; j < d; j++) o.Add((i, j, Pick(new[] { "#4f1d1d", "#5a2222", "#431818" }, Rnd(i, j + 40))));
                }
                if (!x.Dark) Stamp(x, o);
            });
            var f = new[] { "#3a161a", "#431b20" };
            var b = Join(Blocks(28, 14, 34, 2, (a, q) => f[(a + q) % 2]), Blocks(30, 16, 2, 9, (a, q) => f[(a + q) % 2]), Blocks(40, 16, 2, 9, (a, q) => f[(a + q) % 2]), Blocks(50, 16, 2, 9, (a, q) => f[(a + q) % 2]), Blocks(52, 8, 8, 6, (a, q) => f[(a + q) % 2])).Where(q => !(q.J == 10 && (q.I == 54 || q.I == 57))).ToList();
            Still(x, "mc:nether/b/1", x =>
            {
                for (int i = 28; i < 62; i += 2) b.Add((i, 13, f[0]));
                Stamp(x, b, 1);
            });
            foreach (var (i, w) in new[] { (16, 2), (65, 3) })
            {
                var y0 = 4 * 8;
                if (x.Dark)
                {
                    x.Glow(x.A1, 8, () =>
                    {
                        x.LineWith = x.A1; x.Thick = 1.6; x.Begin().Box(i * 8, -10, w * 8, 240).Line();
                    });
                }
                else
                {
                    x.Glow("#FF8A3C", 18, () =>
                    {
                        x.FillWith = "#F26A1B"; x.Rect(i * 8, y0, w * 8, 210);
                    });
                }
                for (int j = 0; j < 26; j++)
                {
                    for (int a = 0; a < w; a++)
                    {
                        if (Rnd(a + i, j - (int)Math.Floor(t * 4)) > .62)
                        {
                            x.FillWith = x.Dark ? x.A1.With("90") : (Ink)"#FFC24A"; x.Rect((i + a) * 8, j * 8 + 32, 8, 8);
                        }
                    }
                }
            }
        }

        /// <summary>Eine Festung über der Lava.</summary>
        static void NetherFront(Pinsel x, Func<int, int> H, double t)
        {
            var see = 27 * 8;
            if (x.Dark)
            {
                x.Begin().M(-9, see).L(577, see);
                x.Glow(x.A1, 9, () =>
                {
                    x.LineWith = x.A1; x.Thick = 2; x.Line();
                });
            }
            else
            {
                x.FillWith = "#E85D17"; x.Rect(-4, see, 576, 44);
                for (int i = 0; i < 71; i++)
                {
                    for (int j = 0; j < 5; j++)
                    {
                        if (Rnd(i + (int)Math.Floor(t * 1.2), j + 9) > .72)
                        {
                            x.FillWith = j != 0 ? "#F98B2B" : "#FFC24A"; x.Rect(i * 8, see + j * 8, 8.2, 8.2);
                        }
                    }
                }
            }
            Still(x, "mc:nether/f/0", x =>
            {
                foreach (var (i, h) in new[] { (8, 6), (58, 7) })
                {
                    var g = H(i); Stamp(x, Blocks(i, g - h, 1, h, (a, b) => b % 2 != 0 ? "#6b1f2a" : "#7c2733"), 1);
                    var o = new List<(int I, int J, string C)>();
                    for (int b = 0; b < 4; b++)
                    {
                        var w = b == 0 ? 2 : 3;
                        for (int a = -w; a <= w; a++) o.Add((i + a, g - h - 4 + b, Rnd(i + a, b + 2) > .86 ? "#FFB03A" : (b % 2 != 0 ? "#8f1420" : "#a31a27")));
                    }
                    Stamp(x, o);
                }
            });
        }

        static void EndBack(Pinsel x, Func<int, int> H, double t)
        {
            Still(x, "mc:end/b/0", x =>
            {
                if (!x.Dark)
                {
                    for (int i = 0; i < 90; i++)
                    {
                        x.FillWith = Of(i % 3, "#2b2140", "#3a2d55", "#1f1830");
                        x.Rect((int)Math.Floor(Rnd(i, 1) * 142) * 4, (int)Math.Floor(Rnd(i, 2) * 50) * 4, 4, 4);
                    }
                }
            });
            foreach (var (i, w, h) in new[] { (10, 3, 15), (24, 2, 11), (44, 3, 18), (57, 3, 13) })
            {
                var g = 27;
                Stamp(x, Blocks(i, g - h, w, h, (a, b) => Pick(new[] { "#1a1426", "#221a31", "#150f1f" }, Rnd(a + i, b))), 1);
                var cx = (i + w / 2.0) * 8; var cy = (g - h) * 8 - 13 + Math.Sin(t * 1.6 + i) * 2.5;
                x.Save().Move(cx, cy).Turn(t * .8 + i);
                x.Glow(x.A1, 14, () =>
                {
                    x.LineWith = x.A1; x.Thick = 2; x.Begin().Box(-6, -6, 12, 12).Line(); x.FillWith = x.Dark ? x.A1 : (Ink)"#F7E4FF";
                    x.Rect(-3, -3, 6, 6);
                });
                x.Restore();
            }
        }

        /// <summary>Dunkle Türme mit schwebenden Kristallen.</summary>
        static void EndFront(Pinsel x, Func<int, int> H, double t)
        {
            Still(x, "mc:end/f/0", x =>
            {
                foreach (var i in new[] { 5, 34, 66 })
                {
                    var g = H(i);
                    var o = Join(Blocks(i, g - 5, 1, 5, "#7b4f86"), new[] { (i + 1, g - 3, "#7b4f86"), (i + 2, g - 3, "#8c5d98"), (i + 2, g - 4, "#8c5d98"), (i - 1, g - 4, "#7b4f86"), (i - 1, g - 5, "#7b4f86") });
                    Stamp(x, o); Stamp(x, new[] { (i, g - 6, "#E8D3F2"), (i + 2, g - 5, "#E8D3F2"), (i - 1, g - 6, "#E8D3F2") }, 1);
                }
            });
        }
    }
}
