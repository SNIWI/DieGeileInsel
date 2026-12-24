using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using static DynamicIsland.Land;
using static DynamicIsland.Grounds;
using static DynamicIsland.HeroParts;
using static DynamicIsland.HeroScenes;

namespace DynamicIsland
{
    /// <summary>Welten von Majora’s Mask (ohne Clock Town: Das ist das normale Aussehen).</summary>
    static class MaskPlaces
    {
        public static readonly Dictionary<string, GamePlace> All = new Dictionary<string, GamePlace>
        {
            ["woodfall"] = new GamePlace
            {
                Tint = Swap(
                    "#4a1f66 #3a5a24", "#2c1040 #223a18", "#150722 #0e1c0a", "#8a4ab8 #8a6a3a", "#4a1f6a #4a3618", "#a85ad0 #a8884a",
                    "#3c1658 #3a2a12", "#3c1a56 #2c4a1c", "#e8b23a #C8E85A", "#ff8a2b #A6E84A", "#ffb03a #C8F06A", "#e8752b #8a4ab8"),
                Ground = (x, w, h, t) => Moss(x, w, h, t, "#2c4a1e", "#46702a", "#B06AD0"),
                Scene = Woodfall,
                Dust = new Dust { Way = 'a', Kind = 'e', Colors = new[] { "#A6E84A", "#C86AE0", "#6FBF4B" }, Rate = 4.4, Size = 2.8, Sway = 16 }
            },
            ["snowhead"] = new GamePlace
            {
                Tint = Swap(
                    "#4a1f66 #3a5a8a", "#2c1040 #22385e", "#150722 #0e1a30", "#8a4ab8 #cfe4f4", "#4a1f6a #7a9cc0", "#a85ad0 #e8f4ff",
                    "#3c1658 #6a8cb0", "#3c1a56 #2c4a76", "#e8b23a #CFEFFF", "#ff8a2b #8FE0FF", "#ffb03a #BFEFFF", "#c2324a #7a8ae0",
                    "#e8752b #B79CFF", "#3fa88a #5ab8d8"),
                Ground = (x, w, h, t) => Snow(x, w, h, t, "#a9c6e2", "#eef7ff"),
                Scene = Snowhead,
                Dust = new Dust { Way = 'v', Kind = 'x', Colors = new[] { "#ffffff", "#CFE8FF" }, Rate = 8, Size = 2.7, Vy = 26, Vx = 14, Sway = 20 }
            },
            ["bay"] = new GamePlace
            {
                Tint = Swap(
                    "#4a1f66 #1f6a7a", "#2c1040 #124452", "#150722 #07222c", "#8a4ab8 #d8a45a", "#4a1f6a #7a5228", "#a85ad0 #f0c87a",
                    "#3c1658 #6a4420", "#3c1a56 #1a5a6a", "#e8b23a #FFD98A", "#ff8a2b #FFB35A", "#ffb03a #FFD07A", "#c2324a #FF8A6A",
                    "#e8752b #5AD8F0"),
                Ground = (x, w, h, t) => Water(x, w, h, t, "#1a7088", "#35a0b4", "#C8F6FF"),
                Scene = Bay,
                Dust = new Dust { Way = 'a', Kind = 'e', Colors = new[] { "#C8F6FF", "#5AD8F0", "#FFE0B0" }, Rate = 5, Size = 2.8 }
            },
            ["ikana"] = new GamePlace
            {
                Tint = Swap(
                    "#4a1f66 #7a4a34", "#2c1040 #4a2a20", "#150722 #22120e", "#8a4ab8 #b8875a", "#4a1f6a #6a4428", "#a85ad0 #d8a870",
                    "#3c1658 #54341e", "#3c1a56 #5a3426", "#3fa88a #9A8CF0"),
                Ground = (x, w, h, t) => Sand(x, w, h, t, "#6a3f2a", "#a06a40", "#F2CE9A"),
                Scene = Ikana,
                Dust = new Dust { Way = 'w', Kind = 'j', Colors = new[] { "#E8C08A", "#9A8CF0", "#FFE0B0" }, Rate = 5, Size = 1.9, Sway = 6 }
            }
        };

        /// <summary>Ein alter Tempel im giftigen Sumpf.</summary>
        static void Woodfall(Pinsel x, double top, double t)
        {
            Still(x, $"mm:woodfall/0/{top}", x => Heaven(x, top, "#141f1c", "#2f4a34", "#6a7a44", "#b8a85a"));
            Still(x, "mm:woodfall/1", x =>
            {
                Beam(x, 300, 150, 200, "#D8E07A50");
                foreach (var (a, w, f) in new[] { (52, 40, "#1c3024"), (150, 24, "#26402c"), (448, 28, "#223a28"), (530, 44, "#1a2c20") }) Trunk(x, a, w, f, 1);
                Put(x.Begin().Go(196, 214, 204, 176, 222, 176, 228, 146, 246, 146, 252, 112, 262, 112, 268, 84, 332, 84, 338, 112, 348, 112, 354, 146, 372, 146, 378, 176, 396, 176, 404, 214).Z(), "#5a4a34", 1);
                if (!x.Dark)
                {
                    x.FillWith = "#46382688";
                    foreach (var (a, b, w) in new[] { (228, 146, 144), (204, 176, 192), (252, 112, 96) }) x.Rect(a, b, w, 5);
                }
                foreach (var s in new[] { -1, 1 })
                {
                    x.Glow("#C86AE0", 9, () =>
                    {
                        x.Begin().M(300 + s * 8, 104).L(300 + s * 24, 97).L(300 + s * 21, 109).Z();
                        x.FillWith = x.Dark ? x.B1 : (Ink)"#D88AF0"; x.Fill();
                    });
                }
                Put(x.Begin().M(280, 176).L(284, 128).Q(300, 116, 316, 128).L(320, 176), "#1a1410", 0, 1.5);
                for (int i = 0; i < 5; i++) Put(x.Begin().M(286 + i * 7, 124).L(289 + i * 7, 134).L(292 + i * 7, 124), "#d8c89a", 1, 1);
                foreach (var (a, b, r) in new[] { (10, 0, 60), (104, -14, 56), (204, -26, 48), (372, -26, 50), (470, -12, 54), (556, 4, 58) }) Put(x.Begin().Arc(a, b, r), "#14281c", 0, 1.3);
            });
            x.Begin();
            for (int i = 0; i < 11; i++)
            {
                var a = 20 + i * 54; var l = 30 + 34 * Rnd(i, 3);
                x.M(a, -4).Q(a + 6 * Math.Sin(t * .7 + i), l * .6, a + 4 * Math.Sin(t * .7 + i), 30 + l);
            }
            Stroke(x, "#2f5030", 2.4, 1);
            Flood(x, 206, "#6a3a7a", t, shine: "#e8b0ff", a: 1.4, v: .8);
            Still(x, "mm:woodfall/2", x =>
            {
                x.Alpha = .6; Mist(x, 176, 56, "#b090c8"); x.Alpha = 1;
            });
            foreach (var (a, b, s) in new[] { (80, 224, 1.0), (176, 236, 1.3), (318, 228, 1.1), (424, 238, 1.4), (504, 222, .9) })
            {
                At(x, a, b + 1.4 * Math.Sin(t + a), s, () =>
                {
                    Put(x.Begin().Oval(0, 0, 25, 7, 0, .3, 6).L(0, 0).Z(), "#5a9a3a", 0, 1.4);
                    if (a % 4 == 0)
                    {
                        x.Begin();
                        for (int i = 0; i < 5; i++) x.Oval(-5 + i * 3, -6 - i % 2 * 3, 4, 6, (i - 2) * .4, 0, 7);
                        Put(x, "#f0a0d8", 1, 1);
                    }
                });
            }
            for (int i = 0; i < 6; i++)
            {
                var u = (t * .3 + i * .19) % 1; x.Alpha = 1 - u; x.Begin().Arc(60 + i * 90, 250 - u * 26, 3 + 3 * u);
                x.LineWith = x.Dark ? x.B1 : (Ink)"#e8b0ff"; x.Thick = 1.4; x.Line();
            }
            x.Alpha = 1;
        }

        /// <summary>Eine Wendeltreppe aus Schnee führt um den Berg nach oben.</summary>
        static void Snowhead(Pinsel x, double top, double t)
        {
            Still(x, $"mm:snowhead/0/{top}", x =>
            {
                Heaven(x, top, "#0f1c3a", "#2f4c7e", "#7a9cc8", "#cfe0f0");
            });
            Stars(x, 30, "#fff", t, 90);
            Still(x, "mm:snowhead/1", x =>
            {
                Ridge(x, 170, 80, 84, 7, "#4a6a98", snow: "#f2f9ff");
                Put(x.Begin().M(150, 236).B(200, 206, 218, 130, 240, 92).L(256, 76).L(330, 72).L(346, 92).B(372, 140, 392, 206, 440, 236).Z(), "#6f8fb8", 1);
                if (!x.Dark)
                {
                    x.FillWith = "#f4faff";
                    x.Begin().M(240, 92).L(256, 76).L(330, 72).L(346, 92).Q(336, 112, 326, 98).Q(314, 122, 300, 100).Q(284, 128, 272, 98).Q(256, 116, 240, 92).Fill();
                }
                foreach (var (a, b, c, d) in new[] { (214, 140, 376, 154), (196, 172, 398, 188), (172, 206, 420, 222) })
                {
                    Stroke(x.Begin().M(a, b).Q((a + c) / 2.0, (b + d) / 2.0 + 16, c, d), "#e8f3fc", 6, 0);
                }
                Put(x.Begin().Box(268, 30, 50, 46).M(262, 30).L(272, 14).L(280, 24).L(293, 4).L(306, 24).L(314, 14).L(324, 30).Z(), "#58749c", 0);
                x.Glow("#9FE8FF", 10, () =>
                {
                    x.FillWith = x.Dark ? x.B1 : (Ink)"#9FE8FF"; x.Begin().Arc(293, 50, 7, Math.PI, Tau).Box(286, 50, 14, 24).Fill();
                });
                foreach (var (a, s) in new[] { (34, 1.2), (84, .9), (474, .9), (520, 1.3), (556, 1.0) }) Fir(x, a, 230, s, "#2c5060", "#3a2a22", "#f2f8ff");
                Hills(x, 232, 8, 7, .5, "#e2eefa");
                foreach (var (a, s) in new[] { (126, 1.0), (452, 1.2) })
                {
                    At(x, a, 246, s, () =>
                    {
                        Put(x.Begin().Arc(0, -6, 13), "#f6fbff", 0, 1.4); Put(x.Begin().Arc(0, -25, 9), "#f6fbff", 0, 1.4);
                        Dot(x, -3, -26, 1.4, x.Dark ? x.B1 : (Ink)"#223"); Dot(x, 3, -26, 1.4, x.Dark ? x.B1 : (Ink)"#223");
                    });
                }
                Hills(x, 246, 5, 9, 2, "#f6fbff", 1);
            });
            for (int i = 0; i < 46; i++)
            {
                var u = (t * (.06 + .05 * Rnd(i)) + Rnd(i, 4)) % 1;
                Dot(x, (Rnd(i, 2) * 620 + u * 70) % 580, u * 262, 1.1 + 1.5 * Rnd(i, 6), x.Dark ? (i % 2 != 0 ? x.A1 : x.B1).With("b0") : (Ink)"#ffffffd0");
            }
        }

        /// <summary>Eine riesige Schildkröte vor dem Sonnenuntergang.</summary>
        static void Bay(Pinsel x, double top, double t)
        {
            Still(x, $"mm:bay/0/{top}", x => Heaven(x, top, "#2a3f7a", "#a86a8a", "#f49a6a", "#ffd89a"));
            Still(x, "mm:bay/1", x =>
            {
                Disc(x, 430, 136, 32, "#FFF0C0", 1, 30); Puff(x, 120, 54, 1.6, "#ffc8a8b0"); Puff(x, 300, 38, 1.1, "#ffc8a880");
                Ridge(x, 166, 26, 90, 8, "#6a5a8a");
            });
            Flood(x, 164, "#2f7a9a", t, shine: "#ffe8c8", a: 1.2);
            if (!x.Dark)
            {
                x.FillWith = "#ffe0a870";
                for (int i = 0; i < 8; i++) x.Rect(430 - 30 + 7 * Math.Sin(t * 1.1 + i * 1.7) + i, 170 + i * 7, 60 - i * 5, 3);
            }
            var y = 196 + 2 * Math.Sin(t * .7);
            Put(x.Begin().M(176, y + 8).B(186, y - 48, 330, y - 52, 346, y + 4).L(352, y + 12).Z(), "#5a7a4a", 1);
            if (!x.Dark)
            {
                x.LineWith = "#46623a"; x.Thick = 2.4; x.Begin();
                foreach (var a in new[] { 210, 246, 282, 316 }) x.M(a, y + 6).Q(a + 4, y - 20, a - 2, y - 34);
                x.M(192, y - 12).Q(262, y - 26, 338, y - 12).Line();
            }
            Put(x.Begin().M(342, y - 2).Q(366, y - 34, 388, y - 26).Q(404, y - 18, 396, y - 6).Q(376, y, 356, y + 12).Z(), "#8aa85a", 0, 1.5);
            Dot(x, 384, y - 18, 2.4, x.Dark ? x.B1 : (Ink)"#1c2a14");
            Palm(x, 238, y - 34, 1.1, "#8a5a30", "#4f9a55", t);
            Palm(x, 272, y - 36, .86, "#8a5a30", "#5aa85c", t + 1);
            Flood(x, 204, "#256a88", t, a: 2.2, k: .55, v: -1.1, second: 1, shine: "#c8f0ff");
            Still(x, "mm:bay/2", x =>
            {
                x.Begin();
                foreach (var a in new[] { 42, 66, 96, 120 }) x.Box(a, 184, 5, 60);
                Put(x, "#6a4428", 1, 1.2);
            });
            House(x, 38, 188, 92, 42, "#a8774a", "#c85a3a", t, roof: 34, door: 0, lights: new[] { (.16, .7), (.44, .7), (.7, .7) });
            Still(x, "mm:bay/3", x =>
            {
                Put(x.Begin().Box(24, 186, 122, 7), "#8a5a34", 0, 1.3);
            });
            foreach (var (a, s) in new[] { (470, 1.2), (506, .8) })
            {
                At(x, a, 226, s, () =>
                {
                    Put(x.Begin().M(-26, -6).Q(0, 12, 26, -6).L(20, 8).L(-20, 8).Z(), "#8a5230", 0, 1.3);
                    Put(x, G("M -1,-6 L -1,-44 L 2,-44 L 2,-6 Z M 4,-42 Q 26,-28 5,-12 Z"), "#f6ead0", 1, 1.3);
                }, .05 * Math.Sin(t + a));
            }
            Flood(x, 234, "#1c5670", t, a: 2.6, k: .6);
        }

        /// <summary>Eine verlassene Burg in der Schlucht, Geister schweben vorbei.</summary>
        static void Ikana(Pinsel x, double top, double t)
        {
            Still(x, $"mm:ikana/0/{top}", x =>
            {
                Heaven(x, top, "#2a1c44", "#7a4a6a", "#d88a5a", "#f4c88a");
            });
            Moon(x, 90, 60, 24, t, .4);
            Still(x, "mm:ikana/1", x =>
            {
                Cliff(x, "#8a5038", "#7a4430", 0, -9, 262, -9, 60, 60, 54, 70, 92, 118, 96, 126, 140, 170, 146, 180, 262);
                Cliff(x, "#8a5038", "#7a4430", 0, 390, 262, 398, 132, 440, 126, 448, 82, 500, 76, 510, 44, 577, 40, 577, 262);
                if (!x.Dark)
                {
                    x.FillWith = "#a8684a";
                    foreach (var (a, b, w) in new[] { (-9, 86, 78), (-9, 120, 126), (-9, 168, 178), (398, 150, 180), (448, 104, 130), (396, 190, 184) }) x.Rect(a, b, w, 5);
                }
                Cliff(x, "#5f4c58", "#524050", 1, 214, 214, 214, 130, 208, 130, 208, 112, 220, 112, 220, 118, 230, 118, 230, 112, 244, 112, 244, 120, 256, 118, 256, 74, 250, 74, 250, 58, 262, 58, 262, 64, 272, 64, 272, 56, 288, 56, 288, 64, 300, 62, 300, 58, 312, 58, 312, 74, 306, 74, 306, 122, 330, 124, 330, 96, 322, 90, 334, 84, 348, 92, 356, 86, 362, 98, 356, 102, 356, 214);
                foreach (var (a, b) in new[] { (281, 86), (226, 144), (342, 120), (270, 86), (292, 86) })
                {
                    x.Glow("#9A8CF0", 8, () =>
                    {
                        x.FillWith = x.Dark ? x.B1 : (Ink)"#B8A8FF"; x.Begin().Arc(a, b, 3.4, Math.PI, Tau).Box(a - 3.4, b, 6.8, 8).Fill();
                    });
                }
                Put(x.Begin().Arc(281, 176, 15, Math.PI, Tau).L(296, 214).L(266, 214).Z(), "#1c1420", 0, 1.5);
                Dune(x, 150, 206, 240, 30, "#b87a4c", "#a06840"); Dune(x, 440, 210, 220, 28, "#c08452", "#a86e44", 1);
            });
            var u = t * 1.6;
            At(x, 470, 206, 1, () =>
            {
                Put(x, G("M -20,6 L -17,-28 L 17,-28 L 20,6 Z"), "#a87a5a", 1, 1.4);
                Put(x, G("M -24,-26 L 0,-50 L 24,-26 Z"), "#6a4a7a", 0, 1.4); x.Save().Move(-26, -8).Turn(u).Begin();
                for (int i = 0; i < 4; i++)
                {
                    var a = i * Math.PI / 2; x.M(0, 0).L(Math.Cos(a) * 17, Math.Sin(a) * 17);
                }
                Stroke(x, "#d8b080", 4, 0); Stroke(x.Begin().Arc(0, 0, 17), "#d8b080", 2.4, 0); x.Restore();
            });
            foreach (var (a, b, i) in new[] { (176, 160, 0), (380, 146, 1), (330, 196, 2) })
            {
                var z = b + 8 * Math.Sin(t * .9 + i * 2); var q = a + 14 * Math.Sin(t * .4 + i);
                x.Alpha = .55 + .3 * Math.Sin(t * 1.3 + i);
                At(x, q, z, .8, () =>
                {
                    Put(x.Begin().M(-10, 10).B(-12, -18, 12, -18, 10, 10).L(5, 5).L(0, 11).L(-5, 5).Z(), "#dcd4ff", 1, 1.5);
                    Dot(x, -3.4, -4, 1.8, x.Dark ? x.A1 : (Ink)"#4a3a80"); Dot(x, 3.4, -4, 1.8, x.Dark ? x.A1 : (Ink)"#4a3a80");
                });
                x.Alpha = 1;
            }
            Still(x, "mm:ikana/2", x =>
            {
                Hills(x, 240, 6, 8, 2, "#7a4a32");
            });
        }
    }
}
