using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using static DynamicIsland.Land;
using static DynamicIsland.Grounds;

namespace DynamicIsland
{
    /// <summary>Welten von The Wind Waker (ohne Great Sea: Das ist das normale Aussehen).</summary>
    static class SeaPlaces
    {
        public static readonly Dictionary<string, GamePlace> All = new Dictionary<string, GamePlace>
        {
            ["roost"] = new GamePlace
            {
                Inner = new[] { "#6a2f1c", "#532314", "#3c180d" },
                Sea = new[] { "#1f7fc0", "#46B0E8", "#bfe9ff" },
                Rope = new[] { "#5a2a10", "#F2C05A", "#a8701c" },
                Scene = Roost,
                Dust = new Dust { Way = 'a', Kind = 'l', Colors = new[] { "#FF8A4A", "#FFE36B", "#FFC27A" }, Rate = 6, Size = 2.2 }
            },
            ["haven"] = new GamePlace
            {
                Inner = new[] { "#1f5a34", "#184828", "#11371e" },
                Sea = new[] { "#2a8a7a", "#5cc9a0", "#d6ffe0" },
                Rope = new[] { "#3c5a1c", "#C8E07A", "#7a9a3a" },
                Scene = Haven,
                Dust = new Dust { Way = 'v', Kind = 'l', Colors = new[] { "#8BE06A", "#5fb84a", "#FFE9A0" }, Rate = 6, Size = 2.8, Sway = 28 }
            },
            ["fortress"] = new GamePlace
            {
                Inner = new[] { "#2a2c4a", "#20223c", "#17182e" },
                Sea = new[] { "#22305e", "#34457e", "#8fa4d8" },
                Rope = new[] { "#1c1c30", "#8a8fb8", "#4a4f7a" },
                Scene = Fortress,
                Dust = new Dust { Way = 'v', Kind = 'r', Colors = new[] { "#9AA8E8", "#c6cef4" }, Rate = 10, Size = 2.2, Vy = 110, Sway = 0 }
            }
        };

        /// <summary>Ein roter Felsturm mit Ringen aus Wind, daneben eine Hängebrücke.</summary>
        static void Roost(Pinsel x, double top, double t)
        {
            Still(x, $"ww:roost/0/{top}", x =>
            {
                Bands(x, top, "#ffb46a", "#ffca82", "#ffe0a6"); Curl(x, 180, 64, 22, "#fff6e2", "#ffc58a");
                Cliff(x, "#c9643a", "#a84c2b", 0, 272, 176, 284, 140, 308, 132, 316, 84, 336, 70, 342, 24, 356, 8, 392, 10, 404, 40, 404, 80, 424, 92, 430, 134, 458, 142, 474, 176);
                if (!x.Dark)
                {
                    x.LineWith = "#8a3c22"; x.Thick = 3;
                    foreach (var P in new[] { ((318, 96), (352, 102)), ((346, 40), (374, 44)), ((298, 146), (340, 150)), ((408, 104), (428, 108)) })
                    {
                        x.Begin().M(P.Item1.Item1, P.Item1.Item2).L(P.Item2.Item1, P.Item2.Item2).Line();
                    }
                }
            });
            foreach (var (y, r, q) in new[] { (56, 58, 0), (108, 86, 2) }) Stroke(x.Begin().Oval(372, y, r, r * .2, -.06, .3 + t * .2 + q, 4.4 + t * .2 + q), "#ffffffe0", 6, 1);
            Still(x, "ww:roost/1", x =>
            {
                Cliff(x, "#d9834a", "#b9663a", 0, 96, 176, 108, 138, 128, 130, 160, 132, 174, 150, 182, 176);
                Stroke(x.Begin().M(170, 144).Q(230, 172, 290, 142), "#7a4a24", 3, 1);
                if (!x.Dark)
                {
                    for (int i = 1; i < 9; i++)
                    {
                        var u = i / 9.0; var a = 170 + 120 * u; var b = 144 + u * (1 - u) * 56 - 2 * u; x.LineWith = "#7a4a24"; x.Thick = 1.6;
                        x.Begin().M(a, b).L(a, b - 9).Line();
                    }
                }
            });
            for (int i = 0; i < 3; i++)
            {
                var a = (t * 24 + i * 90) % 420 + 160; var b = 56 + i * 22 + 6 * Math.Sin(t * 2 + i);
                Stroke(x.Begin().M(a - 11, b - 5).Q(a - 4, b - 7 - 3 * Math.Sin(t * 6 + i), a, b).Q(a + 4, b - 7 - 3 * Math.Sin(t * 6 + i), a + 11, b - 5), "#a83a24", 3, 1);
            }
            Sea(x, t, new[] { "#1f7fc0", "#3aa0dc", "#5cc0f0" }, .66);
        }

        /// <summary>Ein freundlicher Riesenbaum auf seiner Insel, Blätter segeln vorbei.</summary>
        static void Haven(Pinsel x, double top, double t)
        {
            Still(x, $"ww:haven/0/{top}", x =>
            {
                Bands(x, top, "#6fcf9a", "#96e0a6", "#c6f0b8");
            });
            if (!x.Dark)
            {
                foreach (var a in new[] { 220, 360, 470 })
                {
                    x.FillWith = "#ffffff30";
                    x.Begin().M(a, -4).L(a + 50, -4).L(a - 30 + 14 * Math.Sin(t * .3 + a), 256).L(a - 130, 256).Fill();
                }
            }
            Still(x, "ww:haven/1", x =>
            {
                Cliff(x, "#8a6a44", "#74562f", 1, 250, 186, 262, 140, 290, 128, 470, 126, 500, 144, 512, 186);
                Cliff(x, "#7a5230", "#623e20", 1, 316, 142, 344, 116, 348, 74, 334, 52, 344, 48, 364, 62, 372, 40, 382, 40, 388, 64, 412, 46, 420, 52, 406, 76, 412, 116, 440, 142);
                foreach (var (i, (a, b, r)) in Nr(new[] { (330, 40, 30), (372, 20, 40), (420, 34, 32), (300, 62, 20), (452, 60, 22) }))
                {
                    Put(x.Begin().Arc(a, b, r), Of(i % 3, "#4fae4a", "#63c25a", "#57b650"));
                }
                if (!x.Dark)
                {
                    x.FillWith = "#3c2412"; x.Begin().Oval(366, 88, 4.4, 6).Oval(390, 88, 4.4, 6).Fill(); x.LineWith = "#3c2412";
                    x.Thick = 3; x.Begin().M(364, 106).Q(378, 114, 392, 106).Line(); x.Begin().Oval(380, 132, 120, 12);
                    x.FillWith = "#63c25a"; x.Fill();
                }
                else Stroke(x.Begin().Arc(366, 88, 4).Arc(390, 88, 4), "", 1.4);
            });
            for (int i = 0; i < 4; i++)
            {
                var a = 140 + i * 110 + 20 * Math.Sin(t * .5 + i); var b = 70 + 30 * Rnd(i, 4) + 8 * Math.Sin(t * .8 + i * 2);
                At(x, a, b, 1, () =>
                {
                    Put(x.Begin().M(-15, 0).Q(0, -12, 15, 0).Q(0, 7, -15, 0), "#3f9a35", 1, 1.4);
                    Stroke(x.Begin().M(-13, 0).L(13, 0), "#2c7a28", 1.4, 1);
                }, .3 * Math.Sin(t * .9 + i));
            }
            Sea(x, t, new[] { "#2a9a8a", "#46b89a", "#6fd6ae" }, .68);
        }

        /// <summary>Eine dunkle Festung im Regen, zwei Suchscheinwerfer kreisen.</summary>
        static void Fortress(Pinsel x, double top, double t)
        {
            Still(x, $"ww:fortress/0/{top}", x =>
            {
                Bands(x, top, "#1c1f3e", "#272b52", "#343a68");
            });
            Stars(x, 26, "#dfe4ff", t, 70);
            Still(x, "ww:fortress/1", x =>
            {
                Disc(x, 214, 34, 17, "#F4F0D0", 1, 20);
            });
            foreach (var (a, b, s) in new[] { (206, 84, 26), (520, 52, 28), (470, 92, 18) }) Curl(x, a + 4 * Math.Sin(t * .2 + a), b, s, "#4a5288", "#343a68");
            void licht(Pinsel x, int a, int b, double q)
            {
                if (x.Dark)
                {
                    Stroke(x.Begin().M(a, b).L(a + Math.Cos(q) * 260, b + Math.Sin(q) * 260).M(a, b).L(a + Math.Cos(q + .2) * 260, b + Math.Sin(q + .2) * 260), "", 1.2, 1);
                    return;
                }
                var g = new Rays(a, b, a, b, 280); g.Stop(0, "#FFE9A0c0"); g.Stop(1, "#FFE9A000"); x.FillWith = g.Brush;
                x.Begin().M(a, b).Arc(a, b, 280, q, q + .22).Z().Fill();
            }
            licht(x, 302, 76, 2.7 + .35 * Math.Sin(t * .5));
            licht(x, 466, 86, -.5 + .4 * Math.Sin(t * .42 + 2));
            Still(x, "ww:fortress/2", x =>
            {
                Cliff(x, "#1d2040", "#171a34", 0, 240, 186, 250, 140, 280, 132, 288, 86, 284, 78, 322, 78, 318, 88, 322, 116, 352, 112, 352, 54, 346, 44, 356, 38, 366, 46, 376, 28, 388, 46, 400, 38, 412, 46, 404, 56, 406, 112, 448, 116, 452, 96, 446, 88, 486, 88, 480, 98, 486, 134, 520, 142, 532, 186);
                foreach (var (a, b) in new[] { (372, 66), (386, 66), (372, 92), (386, 92), (302, 100), (466, 110), (330, 136), (420, 138) })
                {
                    x.Glow("#FFC24A", 7, () =>
                    {
                        x.FillWith = x.Dark ? x.B1 : (Ink)"#FFC24A"; x.Rect(a - 2.6, b - 5, 5.2, 10);
                    });
                }
                foreach (var (a, b) in new[] { (302, 76), (466, 86) }) Disc(x, a, b, 5, "#FFF3C0", 1, 14);
            });
            Sea(x, t, new[] { "#22305e", "#2c3c70", "#3a4c88" }, .68);
        }
    }
}
