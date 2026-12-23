using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using static DynamicIsland.Land;
using static DynamicIsland.Grounds;
using static DynamicIsland.HeroParts;

namespace DynamicIsland
{
    /// <summary>Welten von Skyward Sword (ohne The Sky: Das ist das normale Aussehen).</summary>
    static class CloudPlaces
    {
        public static readonly Dictionary<string, GamePlace> All = new Dictionary<string, GamePlace>
        {
            ["faron"] = new GamePlace
            {
                Tint = Swap(
                    "#2f5f92 #3f7a48", "#234a78 #275634", "#16304f #12301e", "#8fd8ff #C8F0A0", "#ffffff #6fae52", "#e2f0fa #8cc866",
                    "#f2e8ea #5a9a4a", "#fffdf4 #E8F4C8", "#e3eef6 #B8D890", "#ff5f63 #9BE86A", "#8a1f28 #2f6a2c"),
                Ground = (x, w, h, t) => Grass(x, w, h, t, new[] { "#4a8a42", "#66a852", "#8cc866", "#3a7038" }),
                Scene = Faron,
                Dust = new Dust { Way = 'v', Kind = 'l', Colors = new[] { "#9BE86A", "#FFF0A8", "#5a9a4a" }, Rate = 4, Size = 2.7, Sway = 30 }
            },
            ["eldin"] = new GamePlace
            {
                Tint = Swap(
                    "#2f5f92 #9a4430", "#234a78 #64281f", "#16304f #2e110e", "#8fd8ff #FFB070", "#ffffff #7a6464", "#e2f0fa #927a76",
                    "#f2e8ea #665454", "#e3eef6 #FFD8B0", "#ff5f63 #FF7A3C"),
                Ground = (x, w, h, t) => Lava(x, w, h, t, "#4a201a", "#FF6A2B", "#FFD98A"),
                Scene = Eldin,
                Dust = new Dust { Way = 'a', Kind = 'g', Colors = new[] { "#FFB03A", "#FF7A3C", "#FFE08A" }, Rate = 6, Size = 2 }
            },
            ["lanayru"] = new GamePlace
            {
                Tint = Swap(
                    "#2f5f92 #8a6a44", "#234a78 #5e4430", "#16304f #2c1e16", "#8fd8ff #FFE0A0", "#ffffff #e0bc84", "#e2f0fa #ecd0a0",
                    "#f2e8ea #caa06a", "#e3eef6 #F0DCB8", "#ff5f63 #B98AFF", "#8a1f28 #5a3a9a", "#dbe6ee #e8dcc4"),
                Ground = (x, w, h, t) => Sand(x, w, h, t, "#8a6440", "#c09a60", "#FFE8B8"),
                Scene = Lanayru,
                Dust = new Dust { Way = 'w', Kind = 'j', Colors = new[] { "#F2D49A", "#C08CFF", "#FFF0C8" }, Rate = 5, Size = 2, Sway = 6 }
            }
        };

        /// <summary>Ein Riesenbaum mit Pilzbrettern im hellen Wald.</summary>
        static void Faron(Pinsel x, double top, double t)
        {
            Still(x, $"ss:faron/0/{top}", x => Heaven(x, top, "#6fb8c8", "#a8dcc0", "#dcefb8", "#f8f0c0"));
            Still(x, "ss:faron/1", x =>
            {
                Wash(x, new[] { "#ffffff", "#7fc060" }); Beam(x, 420, 40, 150, "#FFFBE0c0");
                foreach (var (a, w, f) in new[] { (54, 26, "#8ab48a"), (130, 18, "#9ac29a"), (210, 20, "#90ba90"), (470, 20, "#94be94"), (532, 26, "#86b086") }) Trunk(x, a, w, f, 1);
                foreach (var (a, b, r) in new[] { (40, 24, 50), (120, 10, 44), (200, 20, 46), (470, 12, 46), (540, 24, 50) }) Put(x.Begin().Arc(a, b, r), "#7fb87a", 0, 1.3);
                Put(x.Begin().M(236, 240).B(282, 206, 286, 150, 288, 96).L(384, 96).B(386, 150, 392, 206, 440, 240).Z(), "#8a6a4a", 1);
                if (!x.Dark)
                {
                    x.LineWith = "#6e5236"; x.Thick = 3; x.Begin();
                    foreach (var a in new[] { 304, 328, 350, 370 }) x.M(a, 100).Q(a + 5 * Math.Sin(a), 160, a + (a - 336) * .5, 232);
                    x.Line();
                }
                Put(x.Begin().M(318, 236).Q(314, 192, 338, 188).Q(362, 192, 358, 236).Z(), "#3a2a1c", 0, 1.5);
                foreach (var (a, b, r, f) in new[] { (262, 74, 40, "#5fa04c"), (410, 74, 42, "#5fa04c"), (300, 40, 46, "#72b45a"), (372, 36, 48, "#72b45a"), (336, 66, 44, "#86c668") })
                {
                    Put(x.Begin().Arc(a, b, r), f, 0, 1.4);
                }
                foreach (var (a, b, w, d) in new[] { (286, 140, 44, -1), (392, 164, 40, 1) })
                {
                    Put(x.Begin().Oval(a, b, w, 8, 0, 0, Math.PI).Z(), "#d8a85a", 1, 1.3);
                    Put(x.Begin().Oval(a, b, w, 6, 0, Math.PI, Tau), "#f0c87a", 0, 1.2);
                }
                Hills(x, 226, 8, 6, 1, "#7fb85a");
                Put(x.Begin().M(60, 226).B(140, 236, 96, 250, 170, 262).L(30, 262).B(40, 248, 50, 240, 44, 226).Z(), "#8fd0e0", 1, 1.4);
                Shroom(x, 480, 238, 1.7, "#fff4e0", "#e88a6a", "#fff", 1); Shroom(x, 524, 244, 1.1, "#fff4e0", "#e8b05a", "#fff", 1);
            });
            At(x, 214, 236, 1, () =>
            {
                Put(x.Begin().Oval(0, -9, 12, 13), "#f0e4c0", 1, 1.4);
                Put(x.Begin().M(-7, -20).Q(-3, -36, 2, -22).Q(9, -36, 8, -19).Z(), "#6fae52", 0, 1.3);
                Dot(x, -4, -10, 1.8, x.Dark ? x.A1 : (Ink)"#2a2018"); Dot(x, 5, -10, 1.8, x.Dark ? x.A1 : (Ink)"#2a2018");
            }, .05 * Math.Sin(t * 2));
            Still(x, "ss:faron/2", x =>
            {
                Hills(x, 246, 5, 8, 2.6, "#6aa84c");
            });
            Blades(x, 260, new[] { "#6aa84c", "#86c668", "#a4d880" }, t, h: 14, n: 100);
        }

        /// <summary>Lavaströme und Säulen am Vulkan.</summary>
        static void Eldin(Pinsel x, double top, double t)
        {
            Still(x, $"ss:eldin/0/{top}", x => Heaven(x, top, "#8a4a4a", "#d8785a", "#f4b070", "#ffe0a8"));
            Still(x, "ss:eldin/1", x =>
            {
                Wash(x, new[] { "#ffffff", "#b03a2a" }); Disc(x, 120, 70, 18, "#FFF0C8", 1, 24); Ridge(x, 176, 44, 70, 12, "#a86a5a");
                Put(x.Begin().Go(160, 262, 262, 120, 286, 112, 306, 62, 326, 68, 346, 58, 368, 66, 384, 112, 412, 124, 520, 262).Z(), "#7a4038", 1);
                if (!x.Dark)
                {
                    x.FillWith = "#ffffff18"; x.Begin().M(262, 120).L(306, 62).L(320, 68).L(270, 170).L(200, 230).Fill();
                }
                foreach (var (P, l) in new[] { (new[] { (334, 64), (330, 96), (344, 124), (326, 158), (338, 196), (322, 240) }, 9.0), (new[] { (344, 124), (378, 152), (384, 186), (410, 232) }, 5.6) })
                {
                    x.Begin();
                    foreach (var q in P) x.L(q.Item1, q.Item2);
                    Stroke(x, "#FF7A3C", l, 0, 12);
                    if (!x.Dark)
                    {
                        x.LineWith = "#FFE08A"; x.Thick = l * .4; x.Line();
                    }
                }
            });
            for (int i = 0; i < 5; i++)
            {
                var u = (t * .05 + i * .2) % 1;
                if (x.Dark)
                {
                    x.Alpha = (1 - u) * .8; Puff(x, 338 + 80 * u, 50 - 46 * u, .5 + 1.2 * u, "", 1); x.Alpha = 1;
                }
                else
                {
                    x.Alpha = (1 - u) * .75; Puff(x, 338 + 80 * u, 50 - 46 * u, .6 + 1.4 * u, i % 2 != 0 ? "#8a5a58" : "#a87a70");
                    x.Alpha = 1;
                }
            }
            Still(x, "ss:eldin/2", x =>
            {
                foreach (var (a, h, br) in new[] { (64, 86, true), (100, 60, true), (136, 98, false) }) Pillar(x, a, 222, 20, h, "#c89a70", br, 1);
                Put(x.Begin().Box(116, 112, 40, 9), "#d8aa80", 1, 1.2);
                Put(x.Begin().M(-9, 262).Go(0, 206, 60, 214, 170, 220, 210, 236, 240, 262), "#5a2c26", 0);
            });
            Flood(x, 238, "#f0642c", t, a: 2, k: .5, shine: "#FFE08A", v: .8);
            Still(x, "ss:eldin/3", x =>
            {
                foreach (var (a, s) in new[] { (430, 1.2), (500, .9) })
                {
                    At(x, a, 246, s, () =>
                    {
                        Put(x, G("M -22,8 L -17,-8 L 0,-15 L 17,-9 L 24,8 Z"), "#5a2c26", 1, 1.4);
                    });
                }
            });
            At(x, 464, 232, 1.1, () =>
            {
                Put(x, G("M -8,6 L -6,-16 Q 0,-24 6,-16 L 8,6 Z"), "#a87a5a", 0, 1.3);
                Put(x.Begin().M(-6, -16).L(-15, -20).L(-6, -9).M(6, -16).L(15, -20).L(6, -9), "#a87a5a", 0, 1.2);
                Dot(x, -2.6, -13, 1.6, x.Dark ? x.B1 : (Ink)"#2a1410"); Dot(x, 2.6, -13, 1.6, x.Dark ? x.B1 : (Ink)"#2a1410");
            }, .06 * Math.Sin(t * 3));
        }

        /// <summary>Wüste; in der Blase um den violetten Stein ist es wieder grün.</summary>
        static void Lanayru(Pinsel x, double top, double t)
        {
            Still(x, $"ss:lanayru/0/{top}", x => Heaven(x, top, "#c89a6a", "#ecc88a", "#f8e4b0", "#fff4d0"));
            Still(x, "ss:lanayru/1", x =>
            {
                Wash(x, new[] { "#ffffff", "#c88a4a" });
            });
            var cx = 356;
            var cy = 196;
            var R = 108 + 4 * Math.Sin(t * .8);
            void szenerie(Pinsel x, bool alt)
            {
                Ridge(x, 176, 34, 78, 9, alt ? "#6a9ab8" : "#c89a70");
                if (alt) Hills(x, 196, 8, 6, 1, "#7fc06a");
                else Dune(x, 300, 186, 300, 36, "#e4bc80", "#c89a5c");
                foreach (var (a, h, br) in new[] { (290, 78, !alt), (330, 98, !alt), (430, 86, !alt) }) Pillar(x, a, 214, 20, h, alt ? "#d8e4ec" : "#c8a47a", br, 1);
                if (alt)
                {
                    Put(x.Begin().Box(276, 108, 68, 10), "#c0d4e0", 1, 1.2); Tree(x, 392, 214, 1.3, "#6a4a2c", "#4a9a4a", "#7cc862");
                    At(x, 262, 220, 1, () =>
                    {
                        Put(x.Begin().Round(-9, -24, 18, 22, 6), "#e8eef2", 0, 1.4);
                        x.Glow("#6FE0FF", 8, () =>
                        {
                            Dot(x, -3.4, -15, 2, x.Dark ? x.B1 : (Ink)"#4ad0ff"); Dot(x, 3.4, -15, 2, x.Dark ? x.B1 : (Ink)"#4ad0ff");
                        });
                        Put(x.Begin().Arc(-5, 1, 3.4).Arc(6, 1, 3.4), "#8a9aa8", 1, 1.1);
                    }, .05 * Math.Sin(t * 3));
                }
            }
            Still(x, "ss:lanayru/2", x =>
            {
                Ridge(x, 170, 30, 90, 2, "#d8ac78");
            });
            szenerie(x, false);
            Still(x, "ss:lanayru/3", x =>
            {
                Dune(x, 90, 190, 210, 44, "#ecc890", "#d0a468", 1);
            });
            x.Save().Begin().Arc(cx, cy, R).Clip();
            if (x.Dark)
            {
                x.FillWith = "#030405"; x.Rect(200, 60, 320, 200);
            }
            else
            {
                x.FillWith = Lg(0, cy - R, 0, cy + 30, "#5aa8e0", "#c8ecf4"); x.Rect(220, 60, 280, 200);
            }
            szenerie(x, true); Hills(x, 220, 4, 9, 2, "#5aa84c");
            Blades(x, 226, new[] { "#5aa84c", "#7cc862" }, t, h: 12, n: 110); x.Restore();
            TimeRing(x, cx, cy, R, t);
            Still(x, "ss:lanayru/4", x =>
            {
                x.Glow("#8A5AFF", 18, () =>
                {
                    x.Begin().M(cx, 196).L(cx + 13, 211).L(cx + 8, 229).L(cx - 8, 229).L(cx - 13, 211).Z();
                    x.FillWith = x.Dark ? "#030405" : "#8a5aff"; x.Fill(); x.LineWith = x.Dark ? x.A1 : (Ink)"#e0ccff"; x.Thick = 2;
                    x.Line();
                });
                Dune(x, 120, 226, 220, 24, "#f0d09a", "#d8ae72"); Dune(x, 520, 232, 180, 20, "#f0d09a", "#d8ae72");
            });
        }
    }
}
