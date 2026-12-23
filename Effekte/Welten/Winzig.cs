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
    /// <summary>Welten von The Minish Cap (ohne Minish Woods: Das ist das normale Aussehen).</summary>
    static class TinyPlaces
    {
        public static readonly Dictionary<string, GamePlace> All = new Dictionary<string, GamePlace>
        {
            ["town"] = new GamePlace
            {
                Tint = Swap(
                    "#2f5a34 #8a5238", "#1f4025 #5a3224", "#122916 #2c1610", "#8fe36a #FFC46B", "#b8e07a #F2CE8A", "#4f8a34 #a86a38",
                    "#9ad05e #e0a860", "#3c6e2a #8a5228", "#4fa040 #d8803a", "#6cbc50 #e8a84a", "#5aae46 #c86a34", "#2c6a28 #7a3a1c",
                    "#79c85a #e8b85a", "#3f8a36 #b85a30", "#1c3a20 #4a2a1c", "#0c1f10 #24120c"),
                Below = TownBelow,
                Scene = Town,
                Dust = new Dust { Way = 'v', Kind = 'l', Colors = new[] { "#FFC46B", "#FF7F6E", "#9BD8F0" }, Rate = 4, Size = 2.4, Sway = 24 }
            },
            ["crenel"] = new GamePlace
            {
                Tint = Swap(
                    "#2f5a34 #6e5a4a", "#1f4025 #453830", "#122916 #201a18", "#8fe36a #F0C98A", "#b8e07a #E8D0A8", "#4f8a34 #8a7258",
                    "#9ad05e #c8ae88", "#3c6e2a #6a5642", "#1c3a20 #3a302a", "#0c1f10 #1a1412", "#2c6a28 #5a4a34"),
                Scene = Crenel,
                Dust = new Dust { Way = 'w', Kind = 'j', Colors = new[] { "#F6E8D0", "#8FE36A", "#FFFFFF" }, Rate = 5, Size = 2.2, Sway = 8 }
            },
            ["clouds"] = new GamePlace
            {
                Tint = Swap(
                    "#2f5a34 #5a8ec0", "#1f4025 #3c6a9c", "#122916 #1e3e66", "#8fe36a #FFFFFF", "#b8e07a #FFFFFF", "#4f8a34 #a8c8e4",
                    "#9ad05e #FFE4F0", "#3c6e2a #94b4d4", "#4fa040 #f4f8ff", "#6cbc50 #ffd8ea", "#5aae46 #e4f0fc", "#2c6a28 #9cb8d4",
                    "#79c85a #ffd8ea", "#3f8a36 #d8e8f8", "#1c3a20 #2c5480", "#0c1f10 #1c3a5c"),
                Below = CloudsBelow,
                Scene = Clouds,
                Dust = new Dust { Way = 'w', Kind = 'g', Colors = new[] { "#FFFFFF", "#FFD8EA", "#CFEFFF" }, Rate = 5, Size = 2.4, Sway = 18 }
            }
        };

        /// <summary>Bunte Wimpel unter der Island, bei einem Hinweis werden sie länger.</summary>
        static void TownBelow(Pinsel x, SkinFrame g)
        {
            const int n = 17;
            for (int i = 0; i < n; i++)
            {
                double px = 30 + (i + .5) / n * (g.W - 60), s = (9 + 5 * (i % 2)) * (1 + .7 * g.Act);
                Put(x.Begin().M(px - 10, g.H - 3).L(px + 10, g.H - 3).L(px + 2.4 * Math.Sin(g.T * 2 + i), g.H + s).Z(), Of(i % 4, "#FF7F6E", "#FFC46B", "#6fc0e0", "#9BD86A"), i % 2, 1.3, "#5a2c1c");
            }
        }

        /// <summary>Weiche Wolken unter der Island, bei einem Hinweis hüpfen sie.</summary>
        static void CloudsBelow(Pinsel x, SkinFrame g)
        {
            for (int i = 0; i < 10; i++)
                Puff(x, g.W * (.07 + .86 * (i + .5) / 10) + 3 * Math.Sin(g.T * .6 + i), g.H + 7 + 5 * Rnd(i, 2) + 5 * g.Act * Math.Abs(Math.Sin(g.T * 1.6 + i)), 1 + .35 * Rnd(i, 3) + .2 * g.Act, Of(i % 3, "#ffffff", "#ffe0ee", "#e4f0fc"), i % 2);
        }

        /// <summary>Fachwerkhäuser, Wimpel und ein Marktstand.</summary>
        static void Town(Pinsel x, double top, double t)
        {
            Still(x, $"minish:town/0/{top}", x =>
            {
                Heaven(x, top, "#5fb4e4", "#a4dcf0", "#fbe8c0", "#ffd8a0");
            });
            Puff(x, 110 + t * 3 % 80, 50, 1.5, "#ffffffd0");
            Still(x, "minish:town/1", x =>
            {
                Puff(x, 420, 36, 1.2, "#ffffffb0"); x.Begin();
                x.Go(250, 150, 250, 86, 242, 86, 262, 52, 282, 86, 274, 86, 274, 104, 300, 104, 300, 66, 290, 66, 314, 26, 338, 66, 328, 66, 328, 104, 354, 104, 354, 86, 346, 86, 366, 52, 386, 86, 378, 86, 378, 150).Z();
                Put(x, "#8fb0cc", 1);
            });
            House(x, 26, 214, 96, 78, "#f6e6c4", "#c85a42", t, beam: "#8a5a34", roof: 46);
            House(x, 134, 214, 84, 62, "#f0dcb4", "#4a8ab0", t, beam: "#8a5a34", roof: 40);
            House(x, 358, 214, 90, 70, "#f6e6c4", "#5a9a5a", t, beam: "#8a5a34", roof: 42);
            House(x, 460, 214, 98, 84, "#f0dcb4", "#c8843a", t, beam: "#8a5a34", roof: 48);
            Still(x, "minish:town/2", x =>
            {
                Stroke(x.Begin().M(0, 96).Q(142, 150, 284, 104).Q(430, 150, 568, 92), "#8a5a34", 1.8, 1);
            });
            for (int i = 0; i < 20; i++)
            {
                var l = i < 10; var v = ((l ? i : i - 10) + .5) / 10; var a = l ? 284 * v : 284 + 284 * v;
                var b = l ? 96 * Math.Pow(1 - v, 2) + 300 * v * (1 - v) + 104 * v * v : 104 * Math.Pow(1 - v, 2) + 300 * v * (1 - v) + 92 * v * v;
                Put(x.Begin().M(a - 6, b).L(a + 6, b).L(a + 2 * Math.Sin(t * 2 + i), b + 13).Z(), Of(i % 4, "#FF7F6E", "#FFC46B", "#6fc0e0", "#9BD86A"), i % 2, 1.2);
            }
            Still(x, "minish:town/3", x =>
            {
                At(x, 288, 214, 1, () =>
                {
                    Put(x, G("M -48,0 L -48,-28 L 48,-28 L 48,0 Z"), "#a8703c", 1, 1.4);
                    for (int i = 0; i < 6; i++)
                    {
                        Put(x.Begin().M(-54 + i * 18, -64).L(-36 + i * 18, -64).L(-36 + i * 18, -44).Q(-45 + i * 18, -35, -54 + i * 18, -44).Z(), i % 2 != 0 ? "#fff4e0" : "#e8604e", i % 2, 1.2);
                    }
                    Put(x.Begin().Box(-50, -46, 4, 46).Box(46, -46, 4, 46), "#8a5a34", 1, 1.1);
                    foreach (var (a, f) in new[] { (-32, "#e8483a"), (-18, "#f2a83a"), (-4, "#e8483a"), (10, "#8fc84a"), (24, "#f2a83a"), (36, "#8fc84a") }) Put(x.Begin().Arc(a, -33, 6.6), f, 0, 1.2);
                });
                if (!x.Dark)
                {
                    x.FillWith = "#c8a884"; x.Rect(-4, 212, 576, 50);
                }
                for (int r = 0; r < 3; r++)
                {
                    for (int i = 0; i < 13; i++)
                    {
                        var w = Of(r, 34, 46, 62); var a = (i - .5) * w + (r % 2 != 0 ? w * .5 : 0) - 20; var b = Of(r, 213, 226, 242);
                        var h = Of(r, 11, 14, 20);
                        if (a > 572) continue;
                        Put(x.Begin().Round(a + 1.5, b, w - 3, h, 5 + r * 2), Of((int)Math.Floor(Rnd(i, r) * 3), "#d8bc98", "#ccae88", "#e0c8a4"), r % 2, 1.1);
                    }
                }
            });
            var u = t * .06 % 1.2;
            At(x, -30 + u * 620, 238, 1.5, () =>
            {
                Put(x.Begin().Oval(0, -7, 9, 8), "#6fb8e0", 1, 1.3); Put(x.Begin().Arc(0, -19, 7), "#f8dcb8", 0, 1.3);
                Put(x, G("M -8,-20 Q 0,-34 12,-32 Q 7,-27 8,-20 Q 0,-24 -8,-20 Z"), "#e8604e", 0, 1.3);
                Dot(x, 3, -19, 1.2, x.Dark ? x.A1 : (Ink)"#2a1a10");
            }, .08 * Math.Sin(t * 9));
            Still(x, "minish:town/4", x =>
            {
                At(x, 512, 250, 1.5, () =>
                {
                    Put(x.Begin().Round(-13, -34, 26, 38, 6), "#a8703c", 0, 1.4);
                    Stroke(x.Begin().M(-14, -25).L(14, -25).M(-14, -6).L(14, -6), "#5a4a44", 3, 1);
                });
            });
        }

        /// <summary>Ein Berg mit Wasserfall und einer Ranke bis in die Wolken.</summary>
        static void Crenel(Pinsel x, double top, double t)
        {
            Still(x, $"minish:crenel/0/{top}", x => Heaven(x, top, "#5a8ab8", "#9cc0d8", "#e4dcc4", "#f8e4b8"));
            Still(x, "minish:crenel/1", x =>
            {
                Ridge(x, 150, 70, 92, 4, "#a8a0a8", snow: "#f6f4f0");
            });
            Puff(x, 90 + 6 * Math.Sin(t * .3), 74, 1.5, "#ffffffc0");
            Puff(x, 470 + 6 * Math.Sin(t * .25), 58, 1.7, "#ffffffb0");
            Still(x, "minish:crenel/2", x =>
            {
                Cliff(x, "#a07a5c", "#8a684e", 1, 120, 262, 136, 180, 160, 172, 170, 112, 204, 104, 214, 58, 238, 44, 262, 52, 272, 40, 300, 46, 312, 90, 344, 98, 352, 150, 384, 158, 404, 262);
                if (!x.Dark)
                {
                    x.FillWith = "#c09a74";
                    foreach (var (a, b, w) in new[] { (160, 170, 54), (170, 110, 40), (214, 56, 34), (312, 90, 34), (344, 150, 40) }) x.Rect(a, b, w, 5);
                    x.LineWith = "#7a5a4470"; x.Thick = 2; x.Begin();
                    foreach (var (a, b) in new[] { (190, 128), (238, 84), (282, 72), (330, 120), (366, 180), (176, 200), (290, 140) }) x.M(a, b).L(a + 7, b + 22).L(a + 2, b + 38);
                    x.Line();
                }
            });
            Falls(x, 262, 54, 206, 20, "#c8ecf6", t);
            Still(x, "minish:crenel/3", x =>
            {
                Put(x.Begin().Oval(262, 210, 54, 9), "#8fd0e4", 0, 1.5); x.Alpha = .65; Mist(x, 184, 36, "#ffffff"); x.Alpha = 1;
                Stroke(x.Begin().M(330, 236).B(372, 190, 306, 150, 344, 104).B(366, 70, 330, 40, 352, -6).B(366, -40, 336, -80, 350, -120).B(360, -150, 340, -180, 350, -400), "#4f9a40", 8, 1);
            });
            for (int i = 0; i < 7; i++)
            {
                var u = i / 7.0; var b = 226 - u * 216; var a = 338 + 15 * Math.Sin(u * 9 + 1.2);
                BigLeaf(x, a, b, 34, i % 2 != 0 ? -.4 : 3.5, i % 2 != 0 ? "#6cbc50" : "#5aae46", "#2c6a28", t, 1);
            }
            Still(x, "minish:crenel/4", x =>
            {
                Cliff(x, "#7a5c48", "#6a4e3c", 0, -9, 262, -9, 150, 24, 146, 34, 160, 66, 164, 78, 206, 116, 214, 132, 262);
                Cliff(x, "#7a5c48", "#6a4e3c", 0, 430, 262, 444, 204, 480, 198, 490, 156, 530, 150, 544, 132, 577, 130, 577, 262);
                Stroke(x.Begin().M(74, 168).Q(100, 196, 140, 184), "#8a6a44", 4, 1); Hills(x, 238, 6, 8, 1.4, "#6a8a48", 1);
            });
            Blades(x, 256, new[] { "#5a7a3c", "#7aa050", "#98bc68" }, t, h: 20, n: 90);
            Still(x, "minish:crenel/5", x =>
            {
                foreach (var (a, s) in new[] { (196, 1.3), (404, 1.0) }) At(x, a, 246, s, () => Put(x, G("M -20,8 L -16,-10 L -2,-20 L 14,-12 L 20,8 Z"), "#8a7060", 0, 1.4));
            });
        }

        /// <summary>Windräder und ein Häuschen über den Wolken.</summary>
        static void Clouds(Pinsel x, double top, double t)
        {
            Still(x, $"minish:clouds/0/{top}", x => Heaven(x, top, "#3f9ae0", "#84c8f4", "#cdeafc", "#ffe8f4"));
            Still(x, "minish:clouds/1", x =>
            {
                Disc(x, 96, 64, 20, "#FFFBE4", 1, 26);
                if (!x.Dark)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        x.Begin().Arc(300, 250, Of(i, 206, 198, 190, 182), Math.PI, Tau);
                        x.LineWith = Of(i, "#ff9a9a70", "#ffe08a70", "#9ae0a070", "#9ac0ff70"); x.Thick = 8; x.Line();
                    }
                }
            });
            foreach (var (a, b, s) in new[] { (180, 54, 1.1), (360, 40, 1.5), (520, 86, 1.2), (30, 130, 1.3) }) Puff(x, a + 8 * Math.Sin(t * .3 + a), b, s, "#ffffffd8", 1);
            void Mill(Pinsel x, int a, int b, double s, string c1, string c2, double v)
            {
                At(x, a, b, s, () =>
                {
                    Put(x.Begin().Box(-2.4, 0, 4.8, 96), "#c89a6a", 1, 1.1); x.Save().Turn(t * v);
                    for (int i = 0; i < 4; i++)
                    {
                        x.Save().Turn(i * Math.PI / 2).Begin().M(0, 0).Q(6, -34, 34, -32).Q(26, -10, 0, 0);
                        Put(x, i % 2 != 0 ? c1 : c2, i % 2, 1.4); x.Restore();
                    }
                    x.Restore(); Disc(x, 0, 0, 5, "#F6C43A", 0);
                });
            }
            Mill(x, 214, 104, 1, "#ff8ab8", "#fff4fa", 1.3);
            Mill(x, 446, 120, .86, "#6fc0f0", "#f4faff", -1.7);
            Mill(x, 320, 140, .6, "#ffc46b", "#fffaf0", 2.2);
            void B(Pinsel x, double a, double b, double s, string f, int n)
            {
                x.Begin();
                foreach (var (p, q, r) in new[] { (-34, 0, 17), (-14, -9, 21), (12, -8, 20), (34, 0, 16) }) x.M(a + (p + r) * s, b + q * s).Arc(a + p * s, b + q * s, r * s);
                if (x.Dark)
                {
                    x.FillWith = "#030405"; x.Fill(); x.Begin().M(a - 51 * s, b);
                    foreach (var (p, q, r) in new[] { (-34, 0, 17), (-14, -9, 21), (12, -8, 20), (34, 0, 16) })
                    {
                        x.Arc(a + p * s, b + q * s, r * s, p < -20 ? Math.PI : Math.PI * 1.12, p > 20 ? Tau : Math.PI * 1.86);
                    }
                    Stroke(x, "", 1.6, n);
                }
                else
                {
                    x.FillWith = f; x.Fill();
                }
            }
            for (int i = 0; i < 8; i++) B(x, i * 82, 204 + 6 * Math.Sin(t * .5 + i), 1.3, i % 2 != 0 ? "#ffe4f0" : "#eaf4ff", 1);
            At(x, 110, 178 + 3 * Math.Sin(t * .8), 1, () =>
            {
                Put(x.Begin().Round(-20, -30, 40, 34, 8), "#fff0dc", 1, 1.4);
                Put(x, G("M -27,-27 Q 0,-66 27,-27 Q 0,-36 -27,-27 Z"), "#ff9ac0", 0, 1.5);
                Put(x.Begin().Gate(-6, -16, 12, 20, 6), "#a8704a", 0, 1.2);
            });
            for (int i = 0; i < 8; i++) B(x, i * 84 - 26, 238 + 4 * Math.Sin(t * .6 + i * 2), 1.5, i % 2 != 0 ? "#ffffff" : "#fff2f8", i % 2);
            x.LineWith = x.Dark ? x.A1 : (Ink)"#ffffffd8"; x.Thick = 2.4;
            for (int i = 0; i < 4; i++)
            {
                var u = (t * .22 + i * .27) % 1; var a = u * 700 - 80; var b = 94 + i * 30; x.Alpha = Math.Sin(u * Math.PI);
                x.Begin().M(a, b).B(a + 34, b - 9, a + 52, b + 7, a + 78, b - 2).Arc(a + 78, b - 9, 7, 1.5, -2.2).Line();
            }
            x.Alpha = 1;
        }
    }
}
