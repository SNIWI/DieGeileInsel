using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using static DynamicIsland.Land;
using static DynamicIsland.Grounds;
using static DynamicIsland.HeroParts;

namespace DynamicIsland
{
    /// <summary>Welten von Ocarina of Time (ohne Hyrule Field: Das ist das normale Aussehen).</summary>
    static class TimePlaces
    {
        public static readonly Dictionary<string, GamePlace> All = new Dictionary<string, GamePlace>
        {
            ["kokiri"] = new GamePlace
            {
                Tint = Swap(
                    "#3f78d8 #3f8f52", "#1f4a9c #22603a", "#0f2a62 #103420", "#071636 #05180d", "#2f64bc #3a8a4c", "#bfd9ff #C9F2B0",
                    "#6fa8ff #9BE86A", "#081a40 #0a2412"),
                Ground = (x, w, h, t) => Moss(x, w, h, t, "#2f6a34", "#4a9a48", "#F2A35A"),
                Scene = Kokiri,
                Dust = new Dust { Way = 'a', Kind = 'g', Colors = new[] { "#E8FFF0", "#BFE8FF", "#D8F79A" }, Rate = 3, Size = 2.2, Sway = 26 }
            },
            ["death"] = new GamePlace
            {
                Tint = Swap(
                    "#3f78d8 #a8452c", "#1f4a9c #6e2a1e", "#0f2a62 #2f100c", "#071636 #1c0806", "#2f64bc #a04228", "#bfd9ff #FFC49A",
                    "#6fa8ff #FF8A3C", "#081a40 #2a0e0a"),
                Ground = (x, w, h, t) => Lava(x, w, h, t, "#3a1a14", "#FF6A2B", "#FFD27A"),
                Scene = Death,
                Dust = new Dust { Way = 'a', Kind = 'g', Colors = new[] { "#FFB03A", "#FF6A2B", "#FFE08A" }, Rate = 6, Size = 1.9 }
            },
            ["hylia"] = new GamePlace
            {
                Tint = Swap(
                    "#3f78d8 #3aa6b8", "#1f4a9c #1f6e84", "#0f2a62 #0c3646", "#071636 #041c26", "#2f64bc #35a0b2", "#bfd9ff #C8F6FF",
                    "#6fa8ff #7FE4F2", "#081a40 #08262f"),
                Ground = (x, w, h, t) => Water(x, w, h, t, "#1f7f94", "#3fb0c2", "#C8F6FF"),
                Scene = Hylia,
                Dust = new Dust { Way = 'a', Kind = 'e', Colors = new[] { "#C8F6FF", "#7FE4F2", "#F2E6B8" }, Rate = 4, Size = 2.6 }
            }
        };

        /// <summary>Der große Baum mit Gesicht, davor Baumhäuser und Feen.</summary>
        static void Kokiri(Pinsel x, double top, double t)
        {
            Still(x, $"oot:kokiri/0/{top}", x => Heaven(x, top, "#123a2c", "#2c6a40", "#7fb85a", "#d8e69a"));
            Still(x, "oot:kokiri/1", x =>
            {
                Beam(x, 300, 120, 220, "#F4FFB890");
                foreach (var (a, w, f) in new[] { (60, 34, "#2a5a3c"), (164, 26, "#356a44"), (420, 30, "#2f6240"), (520, 38, "#28563a") }) Trunk(x, a, w, f, 1);
                Put(x.Begin().M(214, 232).B(236, 190, 226, 120, 238, 70).L(352, 70).B(364, 124, 352, 190, 378, 232).Z(), "#5a4028", 1);
                if (!x.Dark)
                {
                    x.FillWith = "#46301c";
                    foreach (var a in new[] { 252, 276, 318, 338 }) x.Begin().M(a, 78).Q(a + 5, 150, a - 4, 226).Q(a + 12, 150, a + 7, 78).Fill();
                }
                foreach (var s in new[] { -1, 1 })
                {
                    Put(x.Begin().Oval(295 + s * 22, 118, 9, 5.4, s * .24, 0, 7), "#2a1a0e", 0, 1.4);
                    Stroke(x.Begin().M(295 + s * 34, 104).L(295 + s * 9, 109), "#3a2614", 5, 0);
                }
                Put(x.Begin().M(290, 118).Q(283, 146, 295, 150).Q(307, 146, 300, 118), "#6e5034", 0, 1.3);
                Put(x.Begin().M(295, 152).Q(262, 146, 252, 166).Q(274, 164, 295, 164).Q(316, 164, 338, 166).Q(328, 146, 295, 152), "#7fa84a", 1, 1.3);
                Put(x.Begin().Oval(295, 186, 17, 13, 0, Math.PI, Tau).L(312, 226).L(278, 226).Z(), "#1c1008", 0, 1.5);
                foreach (var (a, b, r) in new[] { (210, 52, 46), (262, 36, 50), (330, 34, 52), (386, 54, 44), (296, 60, 40) }) Put(x.Begin().Arc(a, b, r), r % 4 != 0 ? "#3f8a42" : "#4f9e4a", 0, 1.4);
                foreach (var (a, b, r) in new[] { (20, 10, 54), (96, 2, 46), (166, -6, 44), (450, -4, 50), (528, 10, 56) }) Put(x.Begin().Arc(a, b, r), "#1f5232", 1, 1.3);
                Hills(x, 222, 6, 7, 1, "#3f7a3a");
                foreach (var (a, s, d) in new[] { (94, 1.0, "#5aa04a"), (474, 1.16, "#4a9044") })
                {
                    At(x, a, 232, s, () =>
                    {
                        Put(x, G("M -30,4 Q -26,-20 -25,-40 L 25,-40 Q 26,-20 30,4 Z"), "#8a6238", 1, 1.4);
                        Put(x, G("M -36,-36 Q -22,-66 4,-74 Q 26,-62 36,-36 Q 0,-46 -36,-36 Z"), d, 0, 1.5);
                        Put(x.Begin().Gate(-8, -20, 16, 24, 8), "#3a2212", 0, 1.3);
                        x.Glow("#FFE08A", 8, () =>
                        {
                            x.FillWith = x.Dark ? x.A1 : (Ink)"#FFE08A"; x.Begin().Arc(17, -24, 4).Arc(-17, -24, 4).Fill();
                        });
                    });
                }
                Hills(x, 244, 5, 8, 3, "#4f9444", 1);
            });
            Blades(x, 260, new[] { "#3f7a3a", "#5aa84e", "#7cc25e" }, t, h: 15, n: 110);
            Fairies(x, new[] { (150, 150), (214, 196), (392, 170), (430, 124), (330, 206), (52, 176) }, t, "#CFF7FF");
        }

        /// <summary>Ein Vulkan mit Rauchring, Felsbrocken rollen herunter.</summary>
        static void Death(Pinsel x, double top, double t)
        {
            Still(x, $"oot:death/0/{top}", x => Heaven(x, top, "#2f1220", "#7a2a26", "#d8622f", "#f6b45a"));
            Still(x, "oot:death/1", x =>
            {
                Ridge(x, 176, 54, 70, 4, "#6a2c26");
                Put(x.Begin().Go(96, 262, 176, 176, 206, 164, 246, 92, 262, 88, 270, 96, 296, 92, 306, 98, 322, 90, 336, 94, 388, 170, 420, 182, 492, 262).Z(), "#5a3a34", 1);
                if (!x.Dark)
                {
                    x.FillWith = "#00000026"; x.Begin().Go(322, 90, 336, 94, 388, 170, 420, 182, 492, 262, 350, 262, 330, 180).Fill();
                }
                x.Glow("#FF8A2B", 20, () =>
                {
                    x.Begin().M(250, 92).Q(292, 104, 332, 93).L(322, 90).L(306, 98).L(296, 92).L(270, 96).L(262, 88).Z();
                    x.FillWith = x.Dark ? x.A1 : (Ink)"#FFB84A"; x.Fill();
                });
                foreach (var (P, l) in new[] { (new[] { (272, 96), (266, 122), (278, 146), (262, 176), (270, 214), (256, 240) }, 5.4), (new[] { (312, 95), (322, 124), (312, 150), (338, 182), (336, 232) }, 4.6) })
                {
                    x.Begin();
                    foreach (var q in P) x.L(q.Item1, q.Item2);
                    Stroke(x, "#FF6A2B", l, 0, 13);
                    if (!x.Dark)
                    {
                        x.LineWith = "#FFD98A"; x.Thick = l * .36; x.Line();
                    }
                }
                x.Save().Move(292, 66).Begin().Oval(0, 0, 76, 13);
                if (x.Dark) Stroke(x, "", 2, 1);
                else
                {
                    x.Glow("#FFB070", 14, () =>
                    {
                        x.LineWith = "#ffd6aad0"; x.Thick = 11; x.Line();
                    });
                }
                x.Restore();
            });
            for (int i = 0; i < 4; i++)
            {
                var u = (t * .09 + i * .25) % 1;
                if (x.Dark) continue;
                x.Alpha = (1 - u) * .5; x.FillWith = "#3a1a1c";
                x.Begin().Arc(290 + 40 * u + 8 * Math.Sin(i * 2), 82 - 80 * u, 9 + 22 * u).Fill(); x.Alpha = 1;
            }
            for (int i = 0; i < 3; i++)
            {
                var u = (t * .12 + i * .34) % 1; var a = 404 + u * 150;
                var b = 182 + u * 60 - Math.Abs(Math.Sin(u * 14)) * 13 * (1 - u * .4);
                At(x, a, b, 1, () =>
                {
                    x.Begin();
                    for (int q = 0; q < 8; q++) x.L(Math.Cos(q * Tau / 8) * (9 + 3 * Rnd(q, i)), Math.Sin(q * Tau / 8) * (9 + 3 * Rnd(q, i + 4)));
                    x.Z(); Put(x, "#8a6a58", 0, 1.4);
                }, u * 13);
            }
            Still(x, "oot:death/2", x =>
            {
                Cliff(x, "#3c211e", "#31191688", 0, -9, 262, -9, 184, 40, 178, 52, 192, 92, 196, 110, 222, 150, 230, 176, 262);
                Put(x.Begin().Box(22, 150, 5, 32).Box(62, 160, 5, 34), "#8a6238", 1, 1.2);
                Stroke(x.Begin().M(12, 152).L(78, 162), "#8a6238", 5, 1); Hills(x, 240, 6, 9, 2, "#2a1412", 1);
                foreach (var (a, s) in new[] { (440, 1.1), (500, .8), (210, .7) }) At(x, a, 246, s, () => Put(x, G("M -18,6 L -13,-10 L 2,-17 L 15,-8 L 20,6 Z"), "#4a2a26", 0, 1.3));
            });
        }

        /// <summary>Ein See im Abendlicht, Brücken führen zur Insel mit dem Baum.</summary>
        static void Hylia(Pinsel x, double top, double t)
        {
            Still(x, $"oot:hylia/0/{top}", x => Heaven(x, top, "#2a5fa0", "#79b4d8", "#f4c79a", "#ffe8b8"));
            Still(x, "oot:hylia/1", x =>
            {
                Disc(x, 150, 112, 24, "#FFF4CC", 1, 28); Puff(x, 330, 48, 1.4, "#fff2e0c0"); Puff(x, 478, 76, 1, "#fff2e0a0");
                Ridge(x, 156, 40, 80, 6, "#7a86a8");
                Cliff(x, "#5a6a5c", "#4c5a4e", 0, -9, 262, -9, 96, 28, 92, 40, 110, 74, 114, 84, 150, 96, 154, 104, 262);
                Cliff(x, "#5a6a5c", "#4c5a4e", 0, 470, 262, 476, 140, 500, 134, 508, 104, 540, 98, 577, 104, 577, 262);
                Put(x.Begin().Box(-9, 90, 42, 7).Box(504, 97, 80, 7), "#6fae5a", 1, 1.2);
            });
            Falls(x, 528, 102, 188, 18, "#c8f0fa", t);
            Flood(x, 176, "#3a93b4", t, shine: "#e8fbff", a: 1.2);
            if (!x.Dark)
            {
                x.FillWith = "#ffe6b060";
                for (int i = 0; i < 9; i++) x.Rect(150 - 26 + 6 * Math.Sin(t + i * 1.4) + i * 1.5, 182 + i * 8, 52 - i * 4, 3);
            }
            Still(x, "oot:hylia/2", x =>
            {
                Put(x.Begin().Oval(330, 196, 64, 11), "#c8a86a", 1, 1.4);
                Put(x.Begin().Oval(330, 191, 56, 11, 0, Math.PI, Tau).Z(), "#6fae5a", 0, 1.4);
                Tree(x, 330, 186, 1.9, "#6a4a2c", "#4a8a44", "#74b45c"); x.Begin();
                foreach (var a in new[] { 112, 164, 216, 262 }) x.Box(a - 3, 178 - 6 * Math.Sin((a - 90) / 180.0 * Math.PI) + 6, 6, 46);
                Put(x, "#8a6238", 1, 1.2); Stroke(x.Begin().M(84, 172).Q(180, 196, 282, 186), "#a87a48", 5, 0);
                Stroke(x.Begin().M(84, 158).Q(180, 182, 282, 173), "#c8a070", 1.8, 1);
            });
            Flood(x, 218, "#2f7f9f", t, shine: "#d0f4ff", a: 2, v: -1, k: .5, second: 1);
            Flood(x, 242, "#256a88", t, a: 2.2, k: .6);
            foreach (var (a, s) in new[] { (430, 1.0), (456, .8) })
            {
                At(x, a + 3 * Math.Sin(t * .7), 232, s, () =>
                {
                    Put(x.Begin().M(-3, 8).Q(-5, -26, 4 * Math.Sin(t + a), -44).Q(3, -22, 4, 8), "#5a8a4a", 0, 1.2);
                });
            }
        }
    }
}
