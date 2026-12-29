using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static System.Math;
using static DynamicIsland.Zelda.R;

namespace DynamicIsland.Zelda
{
    /// <summary>
    /// Tears of the Kingdom: der Akku als Batterien. Auf der Startseite eine Reihe flacher Batterien mit je drei Zellen,
    /// auf der Akku-Seite ein Bündel aus acht dicken Röhren an einer Steinsäule. Beides sind eigene Zeichnungen mit eigener Verzierung.
    /// </summary>
    public partial class Totk
    {
        /// <summary>Ab hier wird es knapp: Die Batterien leuchten orange.</summary>
        const double ZELLE_KNAPP = .2;
        const string STROM = "#0BD3FF", STROM_KNAPP = "#FF9A2B";

        // ---------- Bündel aus Röhren ----------
        /// <summary>Bilder in 520 × 630. Eine Einheit der Zeichnung ist der Radius einer Röhre, das Bild ist 10,4 × 12,6 Einheiten groß.</summary>
        const double BUENDEL_B = 10.4, BUENDEL_H = 12.6, GLAS_VON = .62, GLAS_BIS = 2.95, GLAS_RUND = .27;
        const int ROEHREN = 8;
        static readonly double[] SAEULE = { -.42, -.06, .22, .4 };
        /// <summary>Röhre i: Fuß an der Säule und Richtung, in Einheiten von der linken oberen Ecke. Gerade Nummern stehen links, ungerade rechts.</summary>
        static (double X, double Y, double Seite, double Winkel) Roehre(int i) { int reihe = i / 2; bool re = i % 2 == 1; return (BUENDEL_B / 2 + SAEULE[reihe] + (re ? .92 : -.92), 3.65 + reihe * 2.4 + (re ? -.3 : .1), re ? 1 : -1, re ? -.5 : .12); }
        /// <summary>Stelle v längs und q quer auf der Röhre, im Bild der Höhe h.</summary>
        static Point Rohrpunkt(int i, double v, double q, double h) { var (x, y, s, w) = Roehre(i); double m = h / BUENDEL_H; return new Point(m * (x + s * (v * Cos(w) - q * Sin(w))), m * (y + v * Sin(w) + q * Cos(w))); }
        /// <summary>Alles, was bei diesem Stand (0 bis 1) leuchtet: Die Röhren füllen sich nacheinander von oben nach unten, jede von der Säule nach außen.</summary>
        public static Geometry Buendelstand(double stand, double h)
        {
            var g = new StreamGeometry { FillRule = FillRule.Nonzero };
            using (var c = g.Open())
                for (int i = 0; i < ROEHREN; i++)
                {
                    double f = Klemm(stand * ROEHREN - i); if (f <= .004) break;
                    double bis = f >= .996 ? GLAS_BIS + .25 : GLAS_VON + (GLAS_BIS - GLAS_VON) * f; const double r = 1.03;
                    // Das Ende der Füllung ist rund wie der Mantel der Röhre
                    var p = new List<Point> { Rohrpunkt(i, GLAS_VON - .25, r, h) }; for (int k = 0; k <= 8; k++) { double u = PI * (.5 - k / 8.0); p.Add(Rohrpunkt(i, bis - GLAS_RUND * Cos(u), r * Sin(u), h)); }
                    c.BeginFigure(Rohrpunkt(i, GLAS_VON - .25, -r, h), true, true); c.PolyLineTo(p, false, false);
                }
            g.Freeze(); return g;
        }

        static readonly Dictionary<string, ImageSource> zellenbilder = new Dictionary<string, ImageSource>();
        static ImageSource Zellenbild(string name, double hoch)
        {
            int px = (int)Clamp(hoch * 1.5, 60, 630); string merk = name + px; if (zellenbilder.TryGetValue(merk, out var da)) return da;   // gleich beim Laden verkleinert: scharf und beim Zeichnen billig
            using var datei = typeof(Totk).Assembly.GetManifestResourceStream("bilder/batterie-" + name); if (datei == null) return zellenbilder[merk] = null;
            var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelHeight = px; b.StreamSource = datei; b.EndInit(); b.Freeze(); return zellenbilder[merk] = b;
        }

        internal virtual bool MitZelle => Isl.Wahl.Zelle && D.HatAkku;
        /// <summary>Akku-Seite: wo der Inhalt neben der Batterie beginnt.</summary>
        internal virtual double Akkuplatz(Ct c) => MitZelle ? Buendelplatz(c) : c.Links;

        /// <summary>Stellt das Bündel links auf die Akku-Seite und gibt den Rand zurück, an dem der übrige Inhalt beginnt.</summary>
        double Buendelplatz(Ct c)
        {
            double platz = c.Unten - OBEN, h = Min(platz, 172 + DX * .2), w = h * BUENDEL_B / BUENDEL_H; Buendel(c.X, LINKS - 4, OBEN - 4 + (platz - h) / 2, h, .12); return Round(LINKS + w + 4);
        }
        /// <summary>Bündel der Höhe h mit der linken oberen Ecke bei x/y.</summary>
        void Buendel(Bx b, double x, double y, double h, double warte, Kn wo = null)
        {
            double w = h * BUENDEL_B / BUENDEL_H, m = h / BUENDEL_H; string mass = I($"width:{F2(w)}px;height:{F2(h)}px");
            var e = Isl.El(I($"left:{F2(x)}px;top:{F2(y)}px;") + mass, wo ?? b.K); if (wo != null) { b.Extra.Add(e); e.Geh = "s:battery"; }
            var hof = Isl.El("left:0;top:0;" + mass, e); Isl.El("left:0;top:0;" + mass, e).Bild = Zellenbild("leer", h);
            var satt = Isl.El("left:0;top:0;" + mass, e); satt.Bild = Zellenbild("voll", h); var knapp = Isl.El("left:0;top:0;" + mass, e); knapp.Bild = Zellenbild("wenig", h);
            Brush Schimmer(string farbe) { var c = (Color)ColorConverter.ConvertFromString(farbe); var p = new RadialGradientBrush(Color.FromArgb(80, c.R, c.G, c.B), Color.FromArgb(0, c.R, c.G, c.B)); p.Freeze(); return p; }
            Brush blau = Schimmer(STROM), orange = Schimmer(STROM_KNAPP);
            // Beim Laden zieht ein heller Streifen von oben durch die vollen Röhren
            var zug = Isl.El(I($"left:0;top:0;width:{F2(w)}px;height:{F2(h * .12)}px"), satt);
            var hell = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(0, 255, 255, 255), 0), new GradientStop(Color.FromArgb(140, 235, 250, 255), .8), new GradientStop(Color.FromArgb(0, 255, 255, 255), 1) }, 90); hell.Freeze(); zug.Grund = hell; zug.An = false;
            var rund = new Weg(); for (int k = 0; k <= 8; k++) { double u = PI * (k / 8.0 - .5), px = -GLAS_RUND * Cos(u) * m, py = .94 * Sin(u) * m; if (k == 0) rund.M(px, py); else rund.L(px, py); }
            var spiegel = Li(Isl.G(e), rund, "#E2FCFF", Max(.8, .1 * m), .95);
            double auf = 0, war = -1; Stueck_(b, warte, p => auf = Weich(Klemm(p)), .7);
            b.Immer.Add(t =>
            {
                double v = Klemm(voll.V / 5) * auf, zu = auf < 1 ? Klemm(auf * 2) : 1; e.Deck = zu; e.Lage(0, F2((1 - zu) * 8));
                if (Abs(v - war) > .0008)
                {
                    war = v; bool wenig = voll.V / 5 < ZELLE_KNAPP; satt.An = !wenig; knapp.An = wenig; hof.Grund = wenig ? orange : blau; hof.Deck = F2(.35 + .65 * v);
                    satt.Schnitt = knapp.Schnitt = Buendelstand(v, h);
                    double an = v * ROEHREN; int i = Min(ROEHREN - 1, (int)an); double f = an - i; spiegel.An = f > .06 && f < .96;
                    if (spiegel.An) { var o = Rohrpunkt(i, GLAS_VON + (GLAS_BIS - GLAS_VON) * f, 0, h); var (_, _, s, wi) = Roehre(i); double grad = wi * 180 / PI; spiegel.Lage(F2(o.X), F2(o.Y), F2(s > 0 ? grad : 180 - grad)); }
                }
                double l = Klemm(ladung.V); zug.An = l > .02 && !Isl.Ruhig; if (zug.An) { zug.Deck = Round(l * 20) / 20; zug.Lage(0, F2(h * (.06 + (.14 + .8 * v) * (Floor(t * 20) / 20 * .45 % 1)))); }
            });
        }

        // ---------- Reihe flacher Batterien ----------
        const int REIHE = 4, JE = 3;
        /// <summary>Vier Batterien mit je drei Zellen, Mitte bei x/y. geh = Seite, die ein Klick öffnet.</summary>
        void Batteriereihe(Bx b, double x, double y, string geh, double warte)
        {
            // Dicker dunkler Rahmen mit scharfen Ecken, Nase rechts, große Zellen in reinem Türkisblau
            const double W = 23.4, H = 15.6, NASE = 2.2, L = 2, RAHMEN = 2.6, zl = 1; const double zb = (W - 2 * RAHMEN - (JE - 1) * zl) / JE, zh = H - 2 * RAHMEN; double breit = REIHE * (W + NASE) + (REIHE - 1) * L;
            var e = Isl.El(I($"left:{F2(x - breit / 2)}px;top:{F2(y - H / 2)}px;width:{F2(breit)}px;height:{H}px"), b.K); e.Geh = geh; var g = Isl.G(e); var zellen_ = new Kn[REIHE * JE]; var platz = new double[REIHE * JE];
            for (int i = 0; i < REIHE; i++)
            {
                double bx = i * (W + NASE + L); const double o = .4, n0 = H * .31;
                Rand_(Fl(g, new Weg().M(bx + o, o).L(bx + W, o).L(bx + W, n0).L(bx + W + NASE - o, n0).L(bx + W + NASE - o, H - n0).L(bx + W, H - n0).L(bx + W, H - o).L(bx + o, H - o).Z(), "#16291F"), "#54806F", .8);
                for (int j = 0; j < JE; j++) { int n = i * JE + j; platz[n] = bx + RAHMEN + j * (zb + zl); Re(g, platz[n], RAHMEN, zb, zh, 0, "#0A1410"); zellen_[n] = Re(g, platz[n], RAHMEN, zb, zh, 0, STROM); }
                Re(g, bx + RAHMEN, RAHMEN, W - 2 * RAHMEN, zh * .22, 0, "#FFFFFF").Deck = .16;
            }
            var f = Dauer(b, "zelle", 0, .24, .8); if (f != null) { e.Rein = () => f.Ziel(1); e.Raus = () => f.Ziel(0); }
            double auf = 0, war = -1; int atmet = -1; bool? knapp = null; Stueck_(b, warte, p => auf = Weich(Klemm(p)), .6);
            b.Immer.Add(t =>
            {
                double v = Klemm(voll.V / 5) * auf, zu = auf < 1 ? Klemm(auf * 2) : 1; e.Deck = zu; e.Lage(0, F2((1 - zu) * 6 - 1.2 * (f?.V ?? 0)));
                bool wenig = voll.V / 5 < ZELLE_KNAPP; if (wenig != knapp) { knapp = wenig; foreach (var z in zellen_) z.Fuell = Pi(wenig ? STROM_KNAPP : STROM); }
                if (Abs(v - war) > .0008) { war = v; for (int n = 0; n < zellen_.Length; n++) { double q = Klemm(v * zellen_.Length - n); zellen_[n].An = q > .06; if (q > .06) zellen_[n].B = F2(zb * q); } }
                // Beim Laden atmet nur die Zelle, die sich gerade füllt; in 12 Stufen, damit nicht jedes Bild neu gezeichnet wird
                double l = Isl.Ruhig ? 0 : Klemm(ladung.V); int dran = Min(zellen_.Length - 1, (int)(v * zellen_.Length)); if (!zellen_[dran].An && dran > 0) dran--;
                if (dran != atmet && atmet >= 0) zellen_[atmet].Deck = 1; atmet = dran; zellen_[dran].Deck = l > .02 ? Round((1 - .6 * l * (.5 + .5 * Cos(t * 3.4))) * 12) / 12 : 1;
            });
        }
    }
}
