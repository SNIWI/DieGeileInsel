using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using static DynamicIsland.Land;
using static DynamicIsland.Grounds;

namespace DynamicIsland
{
    /// <summary>Welten von Breath of the Wild (ohne Hyrule Field: Das ist das normale Aussehen).</summary>
    static class WildPlaces
    {
        public static readonly Dictionary<string, GamePlace> All = new Dictionary<string, GamePlace>
        {
            ["gerudo"] = new GamePlace
            {
                Inner = new[] { "#3a2a1c", "#251a12", "#150e0a" },
                Stone = "#8a6a44",
                Ground = (x, w, h, t) => Sand(x, w, h, t, "#8a5f34", "#b98546", "#F2CE8A"),
                Scene = Gerudo,
                Dust = new Dust { Way = 'w', Kind = 'j', Colors = new[] { "#F2CE8A", "#D9A95E" }, Rate = 6, Size = 2.2, Sway = 5 }
            },
            ["hebra"] = new GamePlace
            {
                Inner = new[] { "#2b3b52", "#1a2536", "#0f1622" },
                Stone = "#8fa6bd",
                Wheel = "#8FE0FF",
                Ground = (x, w, h, t) => Snow(x, w, h, t, "#a9c6e2", "#eef7ff"),
                Scene = Hebra,
                Dust = new Dust { Way = 'v', Kind = 'x', Colors = new[] { "#ffffff", "#DDEEFF" }, Rate = 8, Size = 2.6, Vy = 24, Vx = -10, Sway = 18 }
            },
            ["eldin"] = new GamePlace
            {
                Inner = new[] { "#3a1d18", "#231110", "#120908" },
                Stone = "#7a4438",
                Wheel = "#FFB03A",
                Ground = (x, w, h, t) => Lava(x, w, h, t, "#4a201a", "#FF6A2B", "#FFD27A"),
                Scene = Eldin,
                Dust = new Dust { Way = 'a', Kind = 'g', Colors = new[] { "#FFB03A", "#FF6A2B", "#FFD27A" }, Rate = 8, Size = 2 }
            },
            ["zora"] = new GamePlace
            {
                Inner = new[] { "#173a4e", "#0e2535", "#081622" },
                Stone = "#6fa9bf",
                Wheel = "#5AF0E0",
                Ground = (x, w, h, t) => Water(x, w, h, t, "#1f6f8f", "#39a7c4", "#BFF4FF"),
                Scene = Zora,
                Dust = new Dust { Way = 'v', Kind = 'r', Colors = new[] { "#BFF4FF", "#7FD8F0" }, Rate = 14, Size = 2.4, Vy = 120, Sway = 0 }
            },
            ["faron"] = new GamePlace
            {
                Inner = new[] { "#1d3524", "#122217", "#0a140e" },
                Stone = "#5f8a5a",
                Ground = (x, w, h, t) => Fern(x, w, h, t, "#2c5a30", "#4f9a48", "#7cc05a"),
                Scene = Faron,
                Dust = new Dust { Way = 'v', Kind = 'l', Colors = new[] { "#8fd36a", "#5fae4a", "#c9e07a" }, Rate = 6, Size = 2.6, Sway = 26 }
            },
            ["korok"] = new GamePlace
            {
                Inner = new[] { "#22382c", "#15251d", "#0c1611" },
                Stone = "#6f8f68",
                Ground = (x, w, h, t) => Moss(x, w, h, t, "#2c5233", "#4a7f45", "#9FF0C0"),
                Scene = Korok,
                Dust = new Dust { Way = 'a', Kind = 'g', Colors = new[] { "#C9F5B0", "#9FF0C0", "#F2F4C0" }, Rate = 6, Size = 1.9, Sway = 18 }
            }
        };

        /// <summary>Dünen, eine alte Stadt und Palmen in der Abendsonne.</summary>
        static void Gerudo(Pinsel x, double top, double t)
        {
            Still(x, $"wild:gerudo/0/{top}", x =>
            {
                Heaven(x, top, "#c06a3a", "#e39a52", "#f5c777", "#fbe0a0"); Disc(x, 410, 96, 24, "#FFF2C4", 1, 26);
                Ridge(x, 168, 40, 70, 9, "#b06a43");
                Put(x.Begin().M(40, 200).L(52, 112).L(112, 106).L(124, 150).L(150, 152).L(160, 200).Z(), "#a0573a", 1);
                Pillar(x, 300, 196, 15, 58, "#c98d55", true); Pillar(x, 336, 198, 15, 40, "#c98d55", true);
                Pillar(x, 372, 197, 15, 66, "#c98d55", false); Dune(x, 150, 176, 250, 50, "#e0a95c", "#c08645");
                Dune(x, 470, 180, 220, 46, "#e8b468", "#c98f4c", 1);
            });
            Palm(x, 508, 226, 1.15, "#8a5a30", "#4f8a45", t);
            Palm(x, 536, 232, .85, "#8a5a30", "#5a964c", t);
            Still(x, "wild:gerudo/1", x =>
            {
                Dune(x, 300, 214, 320, 34, "#f0c27a", "#d39c55");
            });
        }

        /// <summary>Verschneite Gipfel, Tannen und ein Nordlicht.</summary>
        static void Hebra(Pinsel x, double top, double t)
        {
            Still(x, $"wild:hebra/0/{top}", x =>
            {
                Heaven(x, top, "#0f1c38", "#24406a", "#5d86ac", "#a8c8dc");
            });
            Stars(x, 40, "#fff", t, 110);
            if (!x.Dark)
            {
                for (int j = 0; j < 3; j++)
                {
                    x.Alpha = .28; x.Begin();
                    for (int i = 0; i <= 40; i++) x.L(i / 40.0 * 568, 50 + j * 20 + 16 * Math.Sin(i * .2 + t * .3 + j));
                    for (int i = 40; i >= 0; i--) x.L(i / 40.0 * 568, 22 + j * 20 + 14 * Math.Sin(i * .2 + t * .3 + j + .4));
                    x.FillWith = Of(j, "#5AF0C0", "#5AD8FF", "#A08CFF"); x.Fill();
                }
            }
            x.Alpha = 1;
            Still(x, "wild:hebra/1", x =>
            {
                Ridge(x, 176, 104, 74, 3, "#4a6788", snow: "#f2f9ff");
                Ridge(x, 206, 62, 58, 8, "#33506f", snow: "#e2eefa", second: 1); Hills(x, 218, 10, 6, 1, "#dcebf7");
                foreach (var (a, s) in new[] { (36, 1.0), (70, .76), (438, .8), (474, 1.15), (520, .9) }) Fir(x, a, 222 + 6 * Rnd(a), s, "#24485a", "#3a2a22", "#eef7ff");
                Hills(x, 240, 7, 8, 2.4, "#f4faff", 1);
            });
        }

        /// <summary>Ein Vulkan mit Lavaströmen, unten ein glühender See.</summary>
        static void Eldin(Pinsel x, double top, double t)
        {
            Still(x, $"wild:eldin/0/{top}", x =>
            {
                Heaven(x, top, "#2a0f12", "#6a2018", "#c2481f", "#f08a3a"); Ridge(x, 170, 46, 64, 6, "#4a1a18");
                Put(x.Begin().M(170, 232).L(276, 92).L(302, 99).L(330, 90).L(456, 232).Z(), "#33120f", 1);
                foreach (var (P, l) in new[] { (new[] { (290, 96), (284, 124), (300, 150), (286, 182), (298, 232) }, 6.0), (new[] { (316, 94), (330, 126), (322, 152), (352, 186), (350, 232) }, 5.0), (new[] { (300, 150), (318, 176), (312, 232) }, 3.4) })
                {
                    x.Begin();
                    foreach (var q in P) x.L(q.Item1, q.Item2);
                    Stroke(x, "#FF6A2B", l, 0, 14);
                    if (!x.Dark)
                    {
                        x.LineWith = "#FFD27A"; x.Thick = l * .35; x.Line();
                    }
                }
                x.Glow("#FF9A3C", 22, () =>
                {
                    x.FillWith = x.Dark ? x.A1 : (Ink)"#FFC15A"; x.Begin().Oval(303, 95, 25, 4.4).Fill();
                });
            });
            for (int i = 0; i < 5; i++)
            {
                var u = (t * .05 + i * .2) % 1; x.Alpha = (1 - u) * .5;
                if (!x.Dark)
                {
                    x.FillWith = "#2a1416"; x.Begin().Arc(303 + 70 * u + 10 * Math.Sin(i), 84 - 70 * u, 10 + 24 * u).Fill();
                }
            }
            x.Alpha = 1;
            Still(x, "wild:eldin/1", x =>
            {
                Put(x.Begin().M(-9, 262).Go(0, 190, 34, 176, 60, 206, 96, 212, 120, 236, 150, 262), "#1f0c0b", 1);
                Put(x.Begin().M(577, 262).Go(568, 170, 530, 184, 508, 214, 470, 222, 440, 262), "#1f0c0b", 1);
            });
            Flood(x, 234, "#E85D17", t, shine: "#FFD27A", a: 2, k: .5, v: .8);
        }

        /// <summary>Ein Palast aus hellem Stein über dem Wasser, ringsum Wasserfälle.</summary>
        static void Zora(Pinsel x, double top, double t)
        {
            Still(x, $"wild:zora/0/{top}", x =>
            {
                Heaven(x, top, "#0c2740", "#1d5870", "#3f97a4", "#8fd6cf"); Ridge(x, 150, 80, 80, 4, "#17455a");
            });
            foreach (var (a, w) in new[] { (84, 30), (190, 18), (470, 34), (540, 22) }) Falls(x, a, 96 + 20 * Rnd(a), 222, w, "#7fd6e6", t);
            void bo(Pinsel x, int r, int y, int l, string c, int n = 0) => Stroke(x.Begin().Oval(330, y, r, r * .62, 0, Math.PI, Tau), c, l, n, 8);
            Still(x, "wild:zora/1", x =>
            {
                bo(x, 112, 200, 9, "#bfeef2"); bo(x, 84, 200, 4, "#5AD8FF", 1);
                Put(x.Begin().M(330, 54).B(360, 70, 366, 100, 344, 128).B(352, 104, 340, 88, 316, 96).B(306, 78, 316, 62, 330, 54), "#d6f7f6", 1);
                foreach (var a in new[] { 218, 274, 386, 442 })
                {
                    Put(x.Begin().M(a - 4, 206).L(a - 2.4, 150).Q(a, 138, a + 2.4, 150).L(a + 4, 206), "#a8dfe4");
                    x.Glow("#5AF0E0", 10, () => Dot(x, a, 146, 3, x.Dark ? x.B1 : (Ink)"#BFFFF6"));
                }
                Put(x.Begin().Box(170, 200, 320, 7), "#c9eef0");
            });
            Flood(x, 214, "#1c7f98", t, shine: "#BFF4FF", a: 1.6);
        }

        /// <summary>Dschungel mit Wasserfall, Lianen und Palmen.</summary>
        static void Faron(Pinsel x, double top, double t)
        {
            Still(x, $"wild:faron/0/{top}", x =>
            {
                Heaven(x, top, "#1a4a4a", "#3f8a6a", "#9ccf8a", "#dfe8a8"); Ridge(x, 150, 50, 90, 7, "#2f6f58");
            });
            Falls(x, 404, 92, 206, 40, "#a8e6e0", t);
            Still(x, "wild:faron/1", x =>
            {
                Put(x.Begin().M(352, 206).L(362, 92).L(384, 88).L(384, 206).M(424, 206).L(424, 88).L(452, 96).L(470, 206), "#2a5a46", 1);
                Hills(x, 204, 10, 7, 1, "#2a6a40");
            });
            Palm(x, 236, 214, 1.3, "#5a4a2c", "#3f8f45", t);
            Palm(x, 282, 218, 1, "#5a4a2c", "#4fa050", t);
            Palm(x, 500, 216, 1.5, "#5a4a2c", "#3f8f45", t);
            foreach (var (a, w) in new[] { (22, 34), (540, 28) })
            {
                Put(x.Begin().M(a - w * .9, 262).Q(a - w * .4, 200, a - w * .45, -6).L(a - w * .45, -400).L(a + w * .45, -400).L(a + w * .45, -6).Q(a + w * .4, 200, a + w * 1.1, 262), "#16301f", 1);
                for (int i = 0; i < 4; i++)
                {
                    Stroke(x.Begin().M(a - w * .3 + i * w * .2, -400).L(a - w * .3 + i * w * .2, -6).Q(a - w * .3 + i * w * .2 + 7 * Math.Sin(t * .8 + i), 40, a - w * .3 + i * w * .2, 70 + 34 * Rnd(i, a)), "#3f7a3a", 2.4);
                }
            }
            Still(x, "wild:faron/2", x =>
            {
                Hills(x, 232, 8, 9, 2, "#1d4f2c");
            });
            Blades(x, 258, new[] { "#2f7a3a", "#4f9a48", "#7cc05a" }, t, h: 30, n: 80, l: 3.4);
        }

        /// <summary>Ein uralter Baum im Nebel, davor leuchtende Pilze.</summary>
        static void Korok(Pinsel x, double top, double t)
        {
            Still(x, $"wild:korok/0/{top}", x =>
            {
                Heaven(x, top, "#173a36", "#2f6a58", "#7fb88a", "#cfe0a0");
            });
            if (!x.Dark)
            {
                foreach (var a in new[] { 210, 330, 440 })
                {
                    x.FillWith = "#f6ffd016";
                    x.Begin().M(a + 104, -212).L(a - 40 + 12 * Math.Sin(t * .3 + a), 256).L(a - 130, 256).Fill();
                }
            }
            Still(x, "wild:korok/1", x =>
            {
                foreach (var a in new[] { 60, 130, 500, 552 }) Put(x.Begin().M(a - 9, 240).L(a - 6, -6).L(a - 6, -400).L(a + 6, -400).L(a + 6, -6).L(a + 10, 240), "#2a5a4a", 1);
                x.Begin().M(256, 232).B(300, 204, 312, 170, 306, 120).B(276, 112, 262, 92, 250, 84).L(256, 78).B(284, 92, 300, 92, 316, 80).L(330, 40).L(346, 40).L(350, 78).B(376, 90, 398, 84, 420, 66).L(426, 72);
                x.B(410, 98, 384, 112, 366, 118).B(362, 168, 378, 204, 424, 232).Z(); Put(x, "#3a3a2c", 1);
                foreach (var (i, (a, b, r)) in Nr(new[] { (258, 66, 34), (300, 40, 42), (350, 26, 46), (400, 42, 40), (436, 62, 30), (340, 58, 34) }))
                {
                    Put(x.Begin().Arc(a, b, r), Of(i % 3, "#3f7a4a", "#4a8a54", "#57985e"));
                }
                Mist(x, 150, 70, "#d8f0c8"); Hills(x, 226, 8, 8, 1, "#2f6a42");
                foreach (var (a, s) in new[] { (90, .8), (116, .55), (214, .5), (450, .7), (482, .95), (528, .6) })
                {
                    if (!x.Dark) x.Glow("#9FF0C0", 14, () => Shroom(x, a, 236, s, "#e6e2cc", "#8FE8BC", "#ffffffa0"));
                    else Shroom(x, a, 236, s, "", "");
                }
            });
            Blades(x, 258, new[] { "#3f7a4a", "#5a9a54", "#7fb85e" }, t, h: 18, n: 110);
        }
    }
}
