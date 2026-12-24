using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using static DynamicIsland.Land;
using static DynamicIsland.Grounds;

namespace DynamicIsland
{
    /// <summary>Welten von Twilight Princess (ohne Twilight Realm: Das ist das normale Aussehen).</summary>
    static class DuskPlaces
    {
        public static readonly Dictionary<string, GamePlace> All = new Dictionary<string, GamePlace>
        {
            ["faron"] = new GamePlace
            {
                Inner = new[] { "#1d2a1c", "#111a11", "#080d08" },
                Ground = FaronGround,
                Scene = Faron,
                Dust = new Dust { Way = 'a', Kind = 'g', Colors = new[] { "#D6F58A", "#A8E06A", "#FFE9A0" }, Rate = 5, Size = 1.9, Sway = 22 }
            },
            ["snowpeak"] = new GamePlace
            {
                Inner = new[] { "#27303f", "#161d29", "#0a0f16" },
                Gold = new[] { "#F3F0DA", "#7f8a9a", "#cfd8e2", "#5f6a7a", "#E4E9F0" },
                Ground = (x, w, h, t) => Snow(x, w, h, t, "#8fa9c4", "#e6f0fa"),
                Scene = Snowpeak,
                Dust = new Dust { Way = 'v', Kind = 'x', Colors = new[] { "#ffffff", "#CFE6F8" }, Rate = 9, Size = 2.5, Vy = 26, Vx = -16, Sway = 16 }
            },
            ["arbiter"] = new GamePlace
            {
                Inner = new[] { "#33261c", "#1f1610", "#100b08" },
                Ground = (x, w, h, t) => Sand(x, w, h, t, "#6b4a2c", "#96703f", "#d9b076"),
                Scene = Arbiter,
                Dust = new Dust { Way = 'w', Kind = 'j', Colors = new[] { "#E0B878", "#C0925A" }, Rate = 6, Size = 2, Sway = 5 }
            },
            ["hylia"] = new GamePlace
            {
                Inner = new[] { "#1c2c40", "#111c2b", "#080e17" },
                Ground = (x, w, h, t) => Water(x, w, h, t, "#1f5f8a", "#3f94bf", "#CDEBFF"),
                Scene = Hylia,
                Dust = new Dust { Way = 'a', Kind = 'g', Colors = new[] { "#BFE6FF", "#6FC8FF", "#F0D28A" }, Rate = 5, Size = 1.8, Sway = 16 }
            }
        };

        static void FaronGround(Pinsel x, double w, double h, double t)
        {
            var c = new[] { "#2f4a2a", "#4a6b38", "#6f8f4a" };
            for (int i = 0; i < w / 4.4; i++)
            {
                var u = i * 4.4 / w; var H = 4 + 5 * Rnd(i, 2) + 18 * Math.Pow(Ends(u), 5);
                var s = Math.Sin(t * 1.5 + u * 9) * H * .18;
                x.LineWith = x.Dark ? (i % 3 != 0 ? x.A1 : x.B1).With("90") : (Ink)c[i % 3]; x.Thick = 2;
                x.Begin().M(u * w, h + 1).Q(u * w + s * .3, h - H * .6, u * w + s, h - H).Line();
            }
        }

        /// <summary>Laternen zwischen riesigen Stämmen, am Boden Nebel.</summary>
        static void Faron(Pinsel x, double top, double t)
        {
            Still(x, $"zwie:faron/0/{top}", x =>
            {
                Heaven(x, top, "#12231c", "#2c4a34", "#6f8f58", "#c9c47e");
                foreach (var (a, w, c) in new[] { (180, 30, "#2f4a38"), (268, 20, "#355440"), (388, 26, "#2f4a38"), (452, 18, "#355440") })
                {
                    Put(x.Begin().M(a - w, 262).Q(a - w * .4, 180, a - w * .45, -6).L(a - w * .45, -400).L(a + w * .45, -400).L(a + w * .45, -6).Q(a + w * .4, 180, a + w, 262), c, 1);
                }
                Mist(x, 110, 110, "#e6e2a8");
            });
            foreach (var (a, w, d) in new[] { (52, 58, 1), (536, 66, -1) })
            {
                Put(x.Begin().M(a - w * 1.2, 262).B(a - w * .5, 220, a - w * .55, 120, a - w * .6, -6).L(a - w * .6, -400).L(a + w * .6, -400).L(a + w * .6, -6).B(a + w * .5, 120, a + w * .6, 220, a + w * 1.5, 262), "#16241a", 1);
                Put(x.Begin().M(a + d * w * .5, 120).Q(a + d * w * 1.4, 96, a + d * w * 1.9, 112).L(a + d * w * 1.9, 118).Q(a + d * w * 1.3, 108, a + d * w * .5, 142), "#16241a", 1);
                var lx = a + d * w * 1.86; var ly = 134 + 2 * Math.Sin(t * 1.4 + a);
                Stroke(x.Begin().M(lx, 114).L(lx, ly - 6), "#6b5230", 2, 1);
                if (!x.Dark)
                {
                    var g = new Rays(lx, ly + 4, lx, ly + 4, 54); g.Stop(0, "#FFD98Ab0"); g.Stop(1, "#FFD98A00"); x.FillWith = g.Brush;
                    x.Rect(lx - 60, ly - 60, 120, 120);
                }
                Put(x.Begin().Round(lx - 6, ly - 6, 12, 17, 3), "#FFE6A0", 1);
            }
            Still(x, "zwie:faron/1", x =>
            {
                Hills(x, 222, 9, 7, 1, "#2a4228"); Put(x.Begin().Oval(318, 240, 96, 10), "#5f9a8a");
            });
            Blades(x, 258, new[] { "#2f4a2a", "#4a6b38", "#7a9a50" }, t, h: 22, n: 110);
        }

        /// <summary>Eine Ruine im Schneetreiben, hinter den Fenstern brennt Licht.</summary>
        static void Snowpeak(Pinsel x, double top, double t)
        {
            Still(x, $"zwie:snowpeak/0/{top}", x =>
            {
                Heaven(x, top, "#2a3648", "#54687f", "#93a8ba", "#d3dde4"); Ridge(x, 166, 96, 86, 5, "#5a6f86", snow: "#eef4fa");
                x.Begin();
                x.Go(206, 216, 206, 158, 222, 140, 238, 158, 238, 150, 262, 150, 262, 118, 284, 86, 306, 118, 306, 136, 366, 136, 366, 104, 392, 66, 418, 104, 418, 150, 452, 150, 452, 164, 468, 146, 484, 164, 484, 216).Z();
                Put(x, "#33404f", 1);
                if (!x.Dark)
                {
                    x.FillWith = "#eef4fa";
                    foreach (var P in new[] { new[] { (218, 143), (222, 138), (240, 160), (230, 157) }, new[] { (272, 103), (284, 84), (308, 120), (294, 112), (284, 106) }, new[] { (378, 86), (392, 64), (420, 106), (404, 96), (392, 88) }, new[] { (306, 134), (366, 134), (366, 141), (336, 139), (306, 142) }, new[] { (418, 148), (452, 148), (452, 154), (418, 155) } })
                    {
                        Poly(x, P); x.Fill();
                    }
                }
            });
            var f = .75 + .25 * Math.Sin(t * 2.3);
            foreach (var (a, b) in new[] { (278, 134), (290, 134), (386, 118), (398, 118), (386, 148), (398, 148), (326, 166), (346, 166), (222, 176), (466, 182) })
            {
                x.Glow("#FFC879", 8, () =>
                {
                    x.Alpha = f; x.FillWith = x.Dark ? x.B1 : (Ink)"#FFD28A"; x.Begin().Gate(a - 3.4, b - 8, 6.8, 15, 3.4).Fill();
                    x.Alpha = 1;
                });
            }
            Still(x, "zwie:snowpeak/1", x =>
            {
                Hills(x, 216, 8, 7, 1, "#dbe6f0");
                foreach (var (a, s) in new[] { (60, 1.1), (104, .8), (146, .66), (520, 1.0), (554, .8) }) Fir(x, a, 224, s, "#2f4a52", "#3a2a22", "#f4f9ff");
                Hills(x, 240, 6, 9, 2, "#f6faff", 1); Mist(x, 176, 60, "#ffffff");
            });
        }

        /// <summary>Ein Wüstengefängnis, darüber schwebt ein leuchtender Spiegel.</summary>
        static void Arbiter(Pinsel x, double top, double t)
        {
            Still(x, $"zwie:arbiter/0/{top}", x =>
            {
                Heaven(x, top, "#3a2030", "#8a4a3a", "#d98a4a", "#f3c878"); Disc(x, 150, 150, 32, "#FFE2B0", 0, 26);
                Ridge(x, 186, 34, 80, 8, "#7a4a38");
                Put(x.Begin().Go(256, 206, 256, 150, 270, 150, 270, 122, 292, 122, 292, 96, 318, 96, 318, 122, 410, 122, 410, 92, 438, 92, 438, 122, 462, 122, 462, 150, 478, 150, 478, 206).Z(), "#5a3a2c", 1);
                if (!x.Dark)
                {
                    x.FillWith = "#2c1a16";
                    for (int i = 0; i < 6; i++) x.Begin().Gate(276 + i * 32, 160, 18, 46, 9).Fill();
                }
                else
                {
                    for (int i = 0; i < 6; i++) Stroke(x.Begin().Gate(276 + i * 32, 160, 18, 46, 9), "", 1.4);
                }
            });
            var r = 26;
            var cy = 70 + 2 * Math.Sin(t * .8);
            x.Save().Move(364, cy);
            x.Glow("#FFB55A", 18, () =>
            {
                x.Begin().Oval(0, 0, r * .86, r); x.FillWith = x.Dark ? "#030405" : "#FFE0A0"; x.Fill();
                x.LineWith = x.Dark ? x.A1 : (Ink)"#FFB55A"; x.Thick = 2.4; x.Line();
            });
            x.LineWith = x.Dark ? x.B1 : (Ink)"#a8662a"; x.Thick = 1.6;
            x.Begin().Oval(0, 0, r * .55, r * .64).M(0, -r * .64).L(0, r * .64).M(-r * .55, 0).L(r * .55, 0).Line(); x.Restore();
            Still(x, "zwie:arbiter/1", x =>
            {
                foreach (var (a, h) in new[] { (212, 54), (236, 30), (506, 60), (534, 38) }) Pillar(x, a, 212, 13, h, "#8a6244", h < 50);
                Dune(x, 120, 196, 230, 40, "#c08a50", "#94643a"); Dune(x, 480, 204, 240, 36, "#cf9a5e", "#a37043", 1);
                Dune(x, 280, 222, 320, 28, "#dcab6c", "#b5814e");
            });
        }

        /// <summary>Eine lange Steinbrücke über dem See.</summary>
        static void Hylia(Pinsel x, double top, double t)
        {
            Still(x, $"zwie:hylia/0/{top}", x =>
            {
                Heaven(x, top, "#24446e", "#5f86a8", "#e0b88a", "#f6dca0"); Disc(x, 456, 120, 19, "#FFF2CE", 1, 22);
                Puff(x, 130, 58, 1.1, "#ffffff70"); Puff(x, 300, 44, .8, "#ffffff58"); Ridge(x, 166, 48, 92, 4, "#4a6a7c");
                Put(x.Begin().M(-9, 170).L(-9, 60).L(60, 72).L(84, 120).L(96, 200).L(-9, 200), "#5a5a4c", 1);
                Put(x.Begin().M(577, 170).L(577, 66).L(520, 80).L(500, 130).L(488, 200).L(577, 200), "#5a5a4c", 1);
                x.Begin().Box(56, 102, 466, 9);
                for (int i = 0; i < 17; i++) x.Box(62 + i * 28, 96, 5, 6);
                Put(x, "#d9c79a", 1, 1.3);
                foreach (var a in new[] { 160, 284, 408 })
                {
                    Put(x.Begin().M(a - 11, 111).L(a - 14, 206).L(a + 14, 206).L(a + 11, 111).Z(), "#c4b084", 1, 1.3);
                    Put(x.Begin().Box(a - 15, 78, 30, 24).M(a - 18, 78).L(a, 60).L(a + 18, 78).Z(), "#d9c79a", 1, 1.3);
                }
                foreach (var a in new[] { 98, 222, 346, 468 }) Stroke(x.Begin().Oval(a, 150, 50, 40, 0, Math.PI * 1.04, Tau + -Math.PI * .04), "#b8a478", 5, 1);
            });
            Falls(x, 42, 118, 206, 18, "#bfe6f4", t);
            Flood(x, 200, "#2f7fae", t, shine: "#E6F6FF", a: 1.4);
            Still(x, "zwie:hylia/1", x =>
            {
                Put(x.Begin().M(-9, 262).Q(80, 224, 190, 262), "#4a7a48", 1);
            });
            Blades(x, 262, new[] { "#4a7a48", "#6a9a58", "#8fb868" }, t, h: 16, n: 44);
        }
    }
}
