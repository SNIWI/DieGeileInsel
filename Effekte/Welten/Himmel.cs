using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using static DynamicIsland.Land;
using static DynamicIsland.Grounds;

namespace DynamicIsland
{
    /// <summary>Welten von Tears of the Kingdom (ohne Sky Islands: Das ist das normale Aussehen).</summary>
    static class SkyPlaces
    {
        public static readonly Dictionary<string, GamePlace> All = new Dictionary<string, GamePlace>
        {
            ["surface"] = new GamePlace
            {
                Inner = new[] { "#2c2a24", "#1b1a17", "#100f0e" },
                Rock = new[] { "#5a5a44", "#3a3a2c", "#24241c" },
                Ground = (x, w, h, t) => Grass(x, w, h, t, new[] { "#4f7a3a", "#6f9a48", "#94b85a", "#3a5c2f" }),
                Scene = Surface,
                Dust = new Dust { Way = 'a', Kind = 'g', Colors = new[] { "#FF4F6D", "#8a1f3a", "#94b85a" }, Rate = 5, Size = 1.8 }
            },
            ["depths"] = new GamePlace
            {
                Inner = new[] { "#1b1420", "#100b14", "#08050b" },
                Rock = new[] { "#3a2c3c", "#221828", "#140e18" },
                Gold = new[] { "#C9A06A", "#5a3a34", "#a3784c", "#4a2c2c" },
                Ground = DepthsGround,
                Scene = Depths,
                Dust = new Dust { Way = 'a', Kind = 'g', Colors = new[] { "#FFE6A8", "#E0386A", "#FFD98A" }, Rate = 5, Size = 1.7, Sway = 18 }
            },
            ["thunder"] = new GamePlace
            {
                Inner = new[] { "#1f2840", "#131a2c", "#0a0e1a" },
                Clouds = true,
                Gold = new[] { "#D6D9F0", "#5f668c", "#aab0d8", "#4a5072" },
                Scene = Thunder,
                Dust = new Dust { Way = 'v', Kind = 'r', Colors = new[] { "#BFD9FF", "#8FB4E0" }, Rate = 18, Size = 2.6, Vy = 150, Vx = -26, Sway = 0 }
            }
        };

        /// <summary>Ein Schloss, um das rote Schwaden ziehen, darüber schwebende Inseln.</summary>
        static void Surface(Pinsel x, double top, double t)
        {
            Still(x, $"himmel:surface/0/{top}", x =>
            {
                Heaven(x, top, "#3f7fb0", "#86b8cc", "#d8dcb8", "#f2dca0"); Disc(x, 120, 74, 17, "#FFF6D8", 1, 18);
                Put(x.Begin().M(300, 176).L(306, 110).L(318, 110).L(320, 82).L(330, 58).L(340, 82).L(342, 110).L(356, 110).L(362, 176).Z(), "#5c6f7a", 1);
                if (!x.Dark)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        x.Alpha = .42; x.Begin().Oval(331, 150 - i * 17, 58 - i * 8, 9); x.FillWith = "#a02346"; x.Fill();
                    }
                }
                x.Alpha = 1;
            });
            for (int i = 0; i < 3; i++) Stroke(x.Begin().Oval(331, 152 - i * 20, 60 - i * 10, 8, 0, .2 + t * .3 + i, 3.4 + t * .3 + i), "#FF4F6D", 2.6, 1, 8);
            Still(x, "himmel:surface/1", x =>
            {
                Ridge(x, 186, 30, 70, 11, "#5f8a6a"); Hills(x, 200, 12, 6, 1, "#5a944a");
            });
            foreach (var (a, b, w) in new[] { (470, 92, 34), (520, 132, 20) })
            {
                var y = b + 3 * Math.Sin(t * .7 + a); Floating(x, a, y, w, "#6a6a52", "#6fa04a");
            }
            Still(x, "himmel:surface/2", x =>
            {
                Tree(x, 60, 214, 1.1, "#5a3a20", "#4f8f3f", "#74ae52"); Tree(x, 520, 218, .9, "#5a3a20", "#4f8f3f", "#74ae52");
                Hills(x, 226, 8, 8, 3, "#4a8240", 1); Put(x.Begin().Oval(250, 244, 66, 9), "#1c0a12", 1);
                x.Glow("#FF4F6D", 14, () =>
                {
                    x.Begin().Oval(250, 245, 52, 5); x.LineWith = x.Dark ? x.B1 : (Ink)"#c2264e"; x.Thick = 2.4; x.Line();
                });
            });
            Blades(x, 260, new[] { "#4f7a3a", "#6f9a48", "#94b85a" }, t, h: 17, n: 110);
        }

        static void DepthsGround(Pinsel x, double w, double h, double t)
        {
            foreach (var (u, s) in new[] { (.05, 1.0), (.95, 1.0), (.12, .6), (.88, .66) })
            {
                var a = u * w; var b = h - 8 * s;
                x.Glow("#FFD98A", 10 + 5 * Math.Sin(t * 1.5 + u * 20), () => Dot(x, a, b - 6 * s, 4.4 * s, x.Dark ? x.A1 : (Ink)"#FFE6A8"));
                x.LineWith = x.Dark ? x.B1 : (Ink)"#8a5a34"; x.Thick = 1.8;
                foreach (var d in new[] { -1, 0, 1 }) x.Begin().M(a, b).Q(a + d * 7 * s, b + 3, a + d * 12 * s, h + 3).Line();
            }
        }

        /// <summary>Dunkle Riesenpilze und leuchtende Wurzeln tief unter der Erde.</summary>
        static void Depths(Pinsel x, double top, double t)
        {
            void baum(Pinsel x, int a, int y, double s)
            {
                At(x, a, y, s, () =>
                {
                    Put(x.Begin().M(-9, 4).Q(-3, -30, -5, -74).L(5, -74).Q(3, -30, 10, 4).Z(), "#2c2032", 1);
                    Put(x.Begin().M(-42, -70).B(-40, -104, 40, -104, 42, -70).B(20, -62, -20, -62, -42, -70), "#3d2a44");
                    for (int i = 0; i < 5; i++) Stroke(x.Begin().M(-28 + i * 14, -66).L(-28 + i * 14 + 2 * Math.Sin(t + i), -54 + 5 * (i % 2)), "#5a3f62", 1.6);
                });
            }
            Still(x, $"himmel:depths/0/{top}", x =>
            {
                Heaven(x, top, "#050308", "#0d0812", "#1a1020", "#2a1626"); x.Begin().M(-9, -400);
                for (int i = 0; i <= 26; i++) x.L(i * 22, 14 + 30 * Rnd(i, 5) * (i % 2 != 0 ? 1 : .35));
                x.L(577, -400).Z(); Put(x, "#120c18", 1); Ridge(x, 190, 60, 80, 12, "#1c1326");
            });
            baum(x, 74, 226, 1.1);
            baum(x, 168, 214, .7);
            baum(x, 520, 222, 1.2);
            void wz(Pinsel x, int a, int y, double s)
            {
                if (!x.Dark)
                {
                    var g = new Rays(a, y - 26 * s, a, y - 26 * s, 92 * s); g.Stop(0, "#FFE6A8b0"); g.Stop(1, "#FFE6A800");
                    x.FillWith = g.Brush; x.Rect(a - 100 * s, y - 126 * s, 200 * s, 200 * s);
                }
                for (int i = 0; i < 7; i++)
                {
                    var q = -1.2 + i * .4;
                    Stroke(x.Begin().M(a, y).Q(a + Math.Sin(q) * 22 * s, y - 22 * s, a + Math.Sin(q) * (34 + 4 * Math.Sin(t + i)) * s, y - (26 + 22 * Math.Cos(q)) * s), "#FFE6A8", 3 * s, 0, 10);
                }
                Disc(x, a, y - 14 * s, 8 * s, "#FFF4D0", 0, 18);
            }
            wz(x, 350, 214, 1.15);
            wz(x, 250, 196, .5);
            Still(x, "himmel:depths/1", x =>
            {
                Hills(x, 220, 9, 7, 2, "#20162a", 1);
                foreach (var (a, w) in new[] { (150, 60), (450, 46) })
                {
                    Put(x.Begin().Oval(a, 240, w, 6), "#5a1230", 1);
                    x.Glow("#E0386A", 14, () =>
                    {
                        x.Begin().Oval(a, 240, w * .8, 3.6); x.LineWith = x.Dark ? x.B1 : (Ink)"#E0386A"; x.Thick = 2; x.Line();
                    });
                }
            });
        }

        /// <summary>Inseln im Gewitter, ab und zu zuckt ein Blitz.</summary>
        static void Thunder(Pinsel x, double top, double t)
        {
            Still(x, $"himmel:thunder/0/{top}", x =>
            {
                Heaven(x, top, "#0c1222", "#1f2a48", "#3f4c70", "#6a7698");
            });
            var bl = Rnd((int)Math.Floor(t * 6), 2) > .86;
            if (!x.Dark && bl)
            {
                x.FillWith = "#cfe0ff40"; x.Rect(-4, -4, 576, 264);
            }
            for (int i = 0; i < 9; i++) Puff(x, (i * 80 + t * 7) % 700 - 60, 26 + 16 * Rnd(i, 2), 1.7, Of(i % 3, "#2a3452", "#343f60", "#222b46"), 1);
            foreach (var (a, b, w) in new[] { (90, 168, 46), (300, 140, 66), (486, 176, 50) })
            {
                var y = b + 4 * Math.Sin(t * .6 + a); Floating(x, a, y, w, "#2c3446", "#4f7f78");
                if (w > 60)
                {
                    Pillar(x, a - 24, y - 4, 9, 34, "#6f7a94", true, 1); Pillar(x, a + 2, y - 4, 9, 46, "#6f7a94", false, 1);
                    Pillar(x, a + 28, y - 4, 9, 28, "#6f7a94", true, 1);
                }
                else Tree(x, a, y - 3, .8, "#3a3430", "#4f8a78", "#6fae90");
            }
            if (bl || t % 4 < .3)
            {
                var a = 180 + 260 * Rnd((int)Math.Floor(t), 4);
                Stroke(x.Begin().Go(a, 44, a - 16, 92, a + 6, 96, a - 22, 150, a - 4, 154, a - 26, 214), "#E6F6FF", 3.4, 0, 18);
            }
            foreach (var y in new[] { 226, 246 })
            {
                for (int i = 0; i < 9; i++) Puff(x, (i * 78 + t * (y - 216) * .5) % 690 - 54, y + 5 * Rnd(i, y), 1.35, y > 240 ? "#59658a" : "#465276", 1);
            }
        }
    }
}
