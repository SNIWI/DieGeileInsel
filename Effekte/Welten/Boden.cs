using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using static DynamicIsland.Land;
using static DynamicIsland.Grounds;

namespace DynamicIsland
{
    /// <summary>Boden in der Pille, unter dem Inhalt: in der Mitte flach, zu den Enden höher. w und h in Vorschau-Einheiten.</summary>
    static class Grounds
    {
        /// <summary>Unterer Rand als Welle: f gibt die Höhe an der Stelle 0 bis 1.</summary>
        static void Hem(Pinsel x, double w, double h, Func<double, double> f, string c, int second = 0)
        {
            x.Begin().M(-3, h + 3);
            for (int i = 0; i <= 60; i++) x.L(i / 60.0 * w, f(i / 60.0));
            Put(x.L(w + 3, h + 3).Z(), c, second, 1.2);
        }

        /// <summary>Gras im Wind, je Farbe ein Pfad.</summary>
        public static void Grass(Pinsel x, double w, double h, double t, params string[] c)
        {
            int n = Math.Min(260, (int)(w / 3.6)), kinds = x.Dark ? 2 : c.Length;
            for (int k = 0; k < kinds; k++)
            {
                x.Begin();
                for (int i = 0; i < n; i++)
                {
                    if ((x.Dark ? i % 3 != 0 ? 0 : 1 : i % kinds) != k) continue;
                    double u = i / (double)n, a = u * w, H = 4 + 5 * Rnd(i, 2) + 22 * Math.Pow(Ends(u), 4), s = (Math.Sin(t * 1.7 + u * 7) + .5 * Math.Sin(t * 3.1 + u * 13)) * (1.5 + H * .17);
                    x.M(a, h + 1).Q(a + s * .3, h - H * .6, a + s, h - H);
                }
                x.Line(x.Dark ? (k == 0 ? x.A1 : x.B1).With("a0") : (Ink)c[k], x.Dark ? 1.4 : 2.1);
            }
        }


        /// <summary>Sandwellen, über die der Wind Striche zieht.</summary>
        public static void Sand(Pinsel x, double w, double h, double t, string c1, string c2, string c3)
        {
            Hem(x, w, h, (u) => h - 6 - 20 * Math.Pow(Ends(u), 4) - 3 * Math.Sin(u * 9 + 1), c1, 1);
            Hem(x, w, h, (u) => h - 3 - 13 * Math.Pow(Ends(u), 4) - 3 * Math.Sin(u * 13 + 3), c2);
            if (x.Dark) return;
            x.LineWith = c3; x.Thick = 1.3;
            for (int i = 0; i < 9; i++)
            {
                var a = (i * .13 + t * .05 * (1 + Rnd(i))) % 1.1 * w - 20;
                var b = h - 5 - 22 * Math.Pow(Ends(Cl(a / w)), 4) - 4 * Rnd(i, 4); x.Alpha = .6;
                x.Begin().M(a, b).L(a + 14 + 10 * Rnd(i, 2), b).Line();
            }
            x.Alpha = 1;
        }

        /// <summary>Schneewehen, die glitzern.</summary>
        public static void Snow(Pinsel x, double w, double h, double t, string c1, string c2)
        {
            Hem(x, w, h, (u) => h - 7 - 18 * Math.Pow(Ends(u), 3) - 3 * Math.Sin(u * 11), c1, 1);
            Hem(x, w, h, (u) => h - 3 - 10 * Math.Pow(Ends(u), 3) - 2.4 * Math.Sin(u * 17 + 2), c2);
            for (int i = 0; i < 8; i++)
            {
                x.Alpha = Math.Max(0, Math.Sin(t * 1.5 + i * 1.9));
                Dot(x, Rnd(i, 3) * w, h - 4 - 10 * Rnd(i, 5) * Ends(Rnd(i, 3)), 1.3, x.Dark ? x.A1 : (Ink)"#fff");
            }
            x.Alpha = 1;
        }

        /// <summary>Glühende Kante, an den Enden steigen Funken auf.</summary>
        public static void Lava(Pinsel x, double w, double h, double t, string c1, string c2, string c3)
        {
            Hem(x, w, h, (u) => h - 9 - 17 * Math.Pow(Ends(u), 4) - 3 * Math.Abs(Math.Sin(u * 31)), c1, 1);
            void L(Pinsel x)
            {
                x.Begin();
                for (int i = 0; i <= 60; i++)
                {
                    var u = i / 60.0; x.L(u * w, h - 4 - 9 * Math.Pow(Ends(u), 4) + 2 * Math.Sin(u * 40 + t * 1.6));
                }
            }
            x.Glow(c2, 10, () =>
            {
                L(x); x.LineWith = x.Dark ? x.A1 : (Ink)c2; x.Thick = x.Dark ? 1.8 : 4; x.Line();
            });
            if (!x.Dark)
            {
                L(x); x.LineWith = c3; x.Thick = 1.4; x.Line();
            }
            foreach (var u in new[] { .08, .93, .2 })
            {
                var q = (t * .5 + u * 7) % 1; x.Alpha = 1 - q;
                Dot(x, u * w, h - 10 - q * 26, 2.2 * (1 - q) + .6, x.Dark ? x.A1 : (Ink)c3);
            }
            x.Alpha = 1;
        }

        /// <summary>Zwei Wasserreihen, die gegeneinander laufen.</summary>
        public static void Water(Pinsel x, double w, double h, double t, string c1, string c2, string c3)
        {
            Hem(x, w, h, (u) => h - 9 - 12 * Math.Pow(Ends(u), 4) + 2.4 * Math.Sin(u * 19 + t * 1.5), c1, 1);
            Hem(x, w, h, (u) => h - 4 - 8 * Math.Pow(Ends(u), 4) + 2 * Math.Sin(u * 25 - t * 1.8), c2);
            if (x.Dark) return;
            x.LineWith = c3; x.Thick = 1.6; x.Begin();
            for (int i = 0; i <= 60; i++)
            {
                var u = i / 60.0; x.L(u * w, h - 9 - 12 * Math.Pow(Ends(u), 4) + 2.4 * Math.Sin(u * 19 + t * 1.5));
            }
            x.Line();
        }

        /// <summary>Farnwedel an beiden Enden.</summary>
        public static void Fern(Pinsel x, double w, double h, double t, string c1, string c2, string c3)
        {
            Hem(x, w, h, (u) => h - 4 - 10 * Math.Pow(Ends(u), 5), c1, 1);
            void fe(Pinsel x, double a, double b, double L, double r, double s = 0)
            {
                x.Save().Move(a, b).Turn(r + .06 * Math.Sin(t * 1.3 + a)); x.LineWith = x.Dark ? x.A1 : (Ink)c2; x.Thick = 1.6;
                x.Begin().M(0, 0).Q(L * .5, -L * .24, L, 0).Line();
                for (int i = 1; i < 8; i++)
                {
                    var u = i / 8.0; var q = (1 - u) * L * .36 + 3; var yy = -L * .24 * 2 * u * (1 - u);
                    foreach (var v in new[] { -1, 1 }) Leaf(x, u * L, yy, v * (.95 - u * .3), q, x.Dark ? "#030405" : (v > 0 ? c3 : c2), x.Dark ? x.B1.With("b0") : null, .22);
                }
                x.Restore();
            }
            foreach (var (a, L, r) in new[] { (4, 46, -.95), (2, 40, -.45), (14, 32, -1.35) })
            {
                fe(x, a, h + 2, L, r); x.Save().Move(w, 0).Scale(-1, 1); fe(x, a, h + 2, L, r); x.Restore();
            }
        }

        /// <summary>Moos mit leuchtenden Pilzen.</summary>
        public static void Moss(Pinsel x, double w, double h, double t, string c1, string c2, string li)
        {
            Hem(x, w, h, (u) => h - 5 - 15 * Math.Pow(Ends(u), 4) - 2 * Math.Sin(u * 23), c1, 1);
            Hem(x, w, h, (u) => h - 2 - 9 * Math.Pow(Ends(u), 4) - 2 * Math.Sin(u * 31 + 1), c2);
            foreach (var (u, s) in new[] { (.05, .55), (.1, .4), (.14, .3), (.9, .36), (.95, .6), (.85, .26) })
            {
                var y = h - 3 - 14 * Math.Pow(Ends(u), 4);
                At(x, u * w, y, s, () =>
                {
                    x.FillWith = x.Dark ? "#030405" : "#E9E2CC"; x.Rect(-2.6, -16, 5.2, 18);
                    x.Glow(x.Dark ? x.A1 : (Ink)li, 8 + 4 * Math.Sin(t * 1.7 + u * 30), () =>
                    {
                        x.Begin().M(-13, -14).B(-13, -30, 13, -30, 13, -14).Z(); x.FillWith = x.Dark ? "#030405" : li; x.Fill();
                        if (x.Dark)
                        {
                            x.LineWith = x.A1; x.Thick = 2.6; x.Line();
                        }
                    });
                });
            }
        }
    }
}
