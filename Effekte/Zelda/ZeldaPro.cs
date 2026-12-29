using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    // Was die drei Layouts der Serie „Zelda Pro“ gemeinsam haben: gedeckte Farben und der Tag als weiche Bergkette.

    static class ProTon
    {
        /// <summary>Derselbe Farbton, nur mit weniger Sättigung und Helligkeit.</summary>
        public static Color Leise(Color c, double s, double v) { var (h, sa, va) = Farbtausch.Hsv(c); return Farbtausch.Rgb(c.A, h, sa * s, va * v); }
        /// <summary>Mehrere Farben einer Tafel auf einmal; Namen mit Leerzeichen getrennt, unbekannte werden übergangen.</summary>
        public static void Ton(Dictionary<string, string> q, string namen, double s, double v)
        {
            foreach (var n in namen.Split(' ')) if (q.TryGetValue(n, out var alt)) { var f = Leise(Farben.Lies(alt), s, v); q[n] = $"#{f.R:X2}{f.G:X2}{f.B:X2}"; }
        }
    }

    /// <summary>
    /// Die Tageslinie als Zeichnung: hinten die ganze Kette, vorn farbig der nächste Termin, der helle Punkt ist jetzt.
    /// Die Uhrzeit daneben setzt das Layout selbst, in seiner eigenen Schrift.
    /// </summary>
    sealed class TagBild
    {
        public readonly Kn G; readonly Kn flaeche, hinten, vorn, vornF, punkt; readonly double[] alt = new double[4]; string sig;
        Tageslinie linie; int jetzt;

        /// <summary>Farben: so, wie sie die Palette (Verläufe) und css (Striche) verstehen.</summary>
        public TagBild(Insel isl, Kn wo, string id, string leise, string akzent, string hell, Func<string, string> css)
        {
            G = isl.G(wo); flaeche = isl.Svg("path", G); flaeche.Fuell = isl.Linear(id, 0, 0, 0, 1, false, (0, leise, .2), (1, leise, 0));
            hinten = isl.Svg("path", G, "fill", "none", "stroke", css(leise), "stroke-width", 1, "stroke-linejoin", "round", "opacity", .62);
            vornF = isl.Svg("path", G); vornF.Fuell = isl.Linear(id + "2", 0, 0, 0, 1, false, (0, akzent, .34), (1, akzent, 0));
            vorn = isl.Svg("path", G, "fill", "none", "stroke", css(akzent), "stroke-width", 1.2, "stroke-linejoin", "round");
            punkt = isl.Svg("circle", G, "r", 1.9, "fill", css(hell)); punkt.Schein(isl.Pinsel(css(hell)), 3);
        }

        /// <summary>Kommt heute noch ein Termin?</summary>
        public bool Da => linie?.Da == true;
        /// <summary>„15:00“ oder „jetzt“, wenn der Termin schon läuft.</summary>
        public string Wann { get { if (!Da) return ""; var g = linie.Alle[linie.Naechster]; return g.Ab <= jetzt ? "jetzt" : g.Ab / 60 + ":" + (g.Ab % 60).ToString("00"); } }

        static Tageslinie Von(Daten d) => new Tageslinie(d.Heute, d.Jetzt.Hour * 60 + d.Jetzt.Minute);
        /// <summary>Hat die Pille eine Tageslinie? Geht auch, bevor das Layout gebaut ist: Davon hängt ihre Breite ab.</summary>
        public static bool DaIn(Insel isl) => isl.Wahl.Pro && Von(isl.D).Da;

        public void Neu(Daten d)
        {
            linie = Von(d); jetzt = d.Jetzt.Hour * 60 + d.Jetzt.Minute; string s = string.Join(",", linie.Alle.Select(q => q.Ab + "+" + q.Dauer)) + "|" + jetzt; if (s == sig) return; sig = s; alt[2] = -1;
        }

        /// <summary>Kette in das Feld x, y, w, h zeichnen; gerechnet wird nur, wenn sich etwas geändert hat.</summary>
        public void Male(double x, double y, double w, double h)
        {
            if (!Da || Math.Abs(alt[0] - x) < .03 && Math.Abs(alt[1] - y) < .03 && Math.Abs(alt[2] - w) < .03 && Math.Abs(alt[3] - h) < .03) return; alt[0] = x; alt[1] = y; alt[2] = w; alt[3] = h;
            var erst = linie.Alle[linie.Naechster]; const int n = 48; double fuss = y + h - 2, hub = h - 5; Point P(double u, double hoch) => new Point(x + w * u, fuss - hub * hoch);
            var kette = new Weg(); var grund = new Weg().M(x, fuss + 2); Weg v = new Weg(), vf = new Weg(); bool an = false; double letzt = x;
            for (int i = 0; i <= n; i++)
            {
                double u = (double)i / n, m = linie.Minute(u), einzeln = Tageslinie.Hoehe(erst, m); var p = P(u, linie.Hoehe(m)); if (i == 0) kette.M(p.X, p.Y); else kette.L(p.X, p.Y); grund.L(p.X, p.Y);
                if (einzeln < .035) continue; var e = P(u, einzeln); if (!an) { an = true; v.M(e.X, e.Y); vf.M(e.X, fuss + 2).L(e.X, e.Y); } else { v.L(e.X, e.Y); vf.L(e.X, e.Y); } letzt = e.X;
            }
            hinten.D = kette.Geo(); flaeche.D = grund.L(x + w, fuss + 2).Z().Geo(); vorn.An = vornF.An = an; if (an) { vorn.D = v.Geo(); vornF.D = vf.L(letzt, fuss + 2).Z().Geo(); }
            double o = linie.Ort(jetzt); var jp = P(o, linie.Hoehe(linie.Minute(o))); punkt.Cx = jp.X; punkt.Cy = jp.Y;
        }
    }
}
