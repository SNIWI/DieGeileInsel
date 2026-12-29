using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    // Twilight Princess aus der Serie „Zelda Pro“: dunkles Metall mit einer haarfeinen Altgold-Kante. Keine Ranken, keine Herzen, keine Quadrate.
    // Der Tag ist eine weiche Bergkette, Laden und Timer sind feine Zellen, und im Fokus liegt eine Hälfte im Schatten.
    public sealed partial class Tp
    {
        bool Pro => Isl.Wahl.Pro;
        /// <summary>Klassisch oder Pro.</summary>
        double Je(double klassisch, double pro) => Pro ? pro : klassisch;

        // ==================== Farben ====================
        Dictionary<string, string> Tafel()
        {
            var q = TafelVoll(); if (!Pro) return q; void T(string n, double s, double v) => ProTon.Ton(q, n, s, v);
            T("zw regen", .5, .84); T("glut", .62, .92); T("fehler", .72, .94); T("h1 h2 h3 s1 s2 s3", .56, .88); T("knopf1 knopf2", .6, .86);
            if (Isl.Dunkel) { T("g1 g2 g3 g4 linie text zw prand landl", .62, .92); return q; }
            T("g1", .84, .86); T("g2 linie", .78, .82); T("g3", .74, .82); T("g4", .6, .8); T("g5", .4, .42); T("b1 b2 b3 seite luecke f1 f2", .42, .92); T("p1 p2 p3", .45, .62); T("prand", .5, .7); T("land landl berg1 berg2 brand", .5, .72); T("fh1 fh2 fenster", .5, .7);
            q["text"] = "#F0EBDF"; T("text2", .55, .84); return q;
        }
        /// <summary>Himmel und Bogen haben eigene Farben, die nicht in der Tafel stehen.</summary>
        Color Ruhe(Color c) => Pro ? ProTon.Leise(c, .62, .78) : c;

        // ==================== Bogen: weniger Arten, alle fein ====================
        /// <summary>Herzen, Tränen und Ranke gibt es hier nicht; an ihre Stelle treten eine Linie und Zellen.</summary>
        string ProArt(string art) => !Pro ? art : art == "herzen" || art == "ranke" ? "linie" : art == "traenen" || art == "licht" ? "zellen" : art;

        // ==================== Plätze ====================
        TagBild tag; Kn tagText; Feder tagDa;
        bool HatTag => Pro && tag?.Da == true;
        /// <summary>Im Fokus wartet mindestens ein Hinweis.</summary>
        static bool WartetIn(Insel isl) => isl.Wahl.Pro && isl.D.Fokus && isl.D.Wartend > 0;
        static double RuheBreit(Insel isl) => (TagBild.DaIn(isl) ? 256 : 200) + (WartetIn(isl) ? 30 : 0);
        void ProLagen(Lagen o, string a, string art)
        {
            static double[] K(double[] l) => (double[])l.Clone(); o.Zeit = K(o.Zeit); o.Herz = K(o.Herz); o.Bogen = K(o.Bogen); o.Zeichen = K(o.Zeichen); o.Grad = K(o.Grad); o.IText = K(o.IText); o.IZ = K(o.IZ);   // die festen Plätze gehören allen
            if (art == "linie" && a != "musikm") o.Herz[3] = 0;                 // der Bogen zeigt den Akku schon
            if (a == "laden") { o.Herz[3] = 0; o.Zeit[3] = 0; }     // hier stehen die Zellen
            if (a != "ruhe") return; double v = WartetIn(Isl) ? -15 : 0;
            if (HatTag)
            {
                o.Bogen[0] = o.Zeichen[0] = o.IZ[0] = -103; o.Grad[0] = -77; o.IText[0] = -75; o.IText[2] = 13.5; o.Zeit[0] = -33;
                if (D.HatAkku && o.Herz[3] > 0) { o.Zeit[1] = 16; o.Herz[0] = -33; o.Herz[1] = 28.5; o.Herz[2] = .56; }
            }
            foreach (var l in o.Alle) l[0] += v;
        }

        // ==================== Akku: eine feine Linie statt der Herzen ====================
        Kn akSpur, akVoll; int akStand = -1;
        void AkkuLinie()
        {
            int v = D.HatAkku ? D.Akku : 0; if (akSpur != null && v == akStand) return; akStand = v; hk.Weg();
            if (akSpur == null) { herzG.Leeren(); akSpur = Pfad(herzG, "M-29,0 H29", "fill", "none", "stroke", "var(--linie)", "stroke-width", 2.2, "stroke-linecap", "round", "opacity", .26); akVoll = Pfad(herzG, null, "fill", "none", "stroke-width", 2.2, "stroke-linecap", "round"); }
            akVoll.Strich = Isl.Palette[v <= 20 ? "glut" : "g2"]; akVoll.An = v > 0; akVoll.D = new Weg().M(-29, 0).H(-29 + 58 * R.Klemm(v / 100.0)).Geo();
        }
        void AkkuBild()
        {
            double x = fHerz[0].V, y = fHerz[1].V, s = fHerz[2].V, o = fHerz[3].V; if (!hk.Neu(x, y, s, o)) return; herzG.An = o > .01; herzG.Deck = R.Klemm(o); herzG.Lage(x, y, 0, s);
        }

        // ==================== Schattenseite im Fokus ====================
        Kn seiteG, seiteD, seiteL, warteG, warteT; Feder fokus, warte; readonly Merker seiteM = new Merker();
        void BauePro()
        {
            tag = new TagBild(Isl, dauerM, "tp-tag", "text2", "zw", "text", n => "var(--" + n + ")"); tagText = Txt(tag.G, 0, 10, 40, "", 12.5, "text2", false, "right"); tagDa = Isl.Feder(0, .4, 1);
            seiteG = Gr(Isl.Grund); seiteD = Recht(seiteG, 0, 0, 1, 1, 0); seiteD.Fuell = Isl.Linear("tp-seite", 0, 0, 1, 0, false, (0, "sw", 0), (.34, "sw", .78), (1, "sw", .96)); seiteL = Recht(seiteG, 0, 0, 1, 1, 0); seiteL.Fuell = Isl.Linear("tp-seite2", 0, 0, 1, 0, false, (0, "zw", 0), (.24, "zw", .2), (.62, "zw", .05), (1, "zw", .12));
            warteG = Gr(dauerM); Pfad(warteG, "M0,-3 L2.2,0 L0,3 L-2.2,0 Z", "fill", "var(--zw)"); warteT = Txt(warteG, 5, -8.4, 20, "", 13, "text"); fokus = Isl.Feder(0, .6, 1); warte = Isl.Feder(0, .4, 1);
            merkBlatt.An = reifBlatt.An = laterne.An = glutL.An = rankenBlatt.An = false; r1.An = r3.An = r4.An = krone.An = fuss.An = false; foreach (var e in enden) e.G.An = false;
            r2.Dick = 1; glueh.Dick = glueh2.Dick = 1.2; bRaus.An = bRin.An = bDunkel.An = false; foreach (var e in bKugeln) e.An = false; TagNeu();
        }
        void TagNeu() { if (tag == null) return; tag.Neu(D); tagText.Text = tag.Wann; warteT.Text = D.Wartend > 9 ? "9+" : D.Wartend.ToString(); }
        void ProZiele(string z, bool sofort)
        {
            void S(Feder f, double v) { if (sofort) f.Setze(v); else f.Ziel(v); } bool klein = !Gross(z) && !Hart(z); S(tagDa, z == "ruhe" && HatTag ? 1 : 0); S(fokus, klein && D.Fokus ? 1 : 0); S(warte, (z == "ruhe" || z == "laden") && WartetIn(Isl) ? 1 : 0);
        }
        void ProBild(double w, double h)
        {
            double a = R.Klemm(tagDa.V), f = R.Klemm(fokus.V), q = R.Klemm(warte.V); tag.G.An = a > .01 && HatTag;
            if (tag.G.An) { tag.G.Deck = a; tag.G.Lage(WartetIn(Isl) ? -15 : 0, 4 * (1 - a)); tag.Male(4, 7, 72, 21); tagText.Links = 78; }
            seiteG.An = f > .01; if (f > .01) { seiteG.Deck = f; if (seiteM.Neu(w, h)) foreach (var e in new[] { seiteD, seiteL }) { e.X = w * .42; e.Y = -2; e.B = w * .58 + 12; e.H = h + 4; } }
            warteG.An = q > .01; if (q > .01) { warteG.Deck = q; warteG.Lage(w / 2 - 25, h / 2); }
        }

        // ==================== Laden und Timer: feine Zellen ====================
        /// <summary>Zellen von x bis x + b; ohne festen Wert läuft ein sanftes Licht durch.</summary>
        void ZellenReihe(Fach b, double x, double y, double breit, double hoch, bool ohneWert, Func<double> wert)
        {
            int n = (int)Math.Round(breit / 5.4); double schritt = breit / n; var g = Gr(b.K); var e = Enumerable.Range(0, n).Select(i => Recht(g, x + i * schritt, y, schritt - 2.2, hoch, .8, "fill", "var(--zw)")).ToArray(); Teil(b, g, .3, 1);
            b.Leben.Add(t => { double v = wert() * n; for (int i = 0; i < n; i++) e[i].Deck = ohneWert ? .2 + .6 * Math.Pow(.5 + .5 * Math.Sin(t * 2.6 - i * .42), 3) : .2 + .8 * R.Klemm(v - i); });
        }
        void LadenZellen(Fach b, double c, HinweisDaten l) => ZellenReihe(b, c + 2, 15, WartetIn(Isl) ? 76 : 101, 6, l != null && !l.Akku && l.Wert == null, () => oel.V);
    }
}
