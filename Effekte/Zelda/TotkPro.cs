using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using static System.Math;
using static DynamicIsland.Zelda.R;

namespace DynamicIsland.Zelda
{
    // Tears of the Kingdom aus der Serie „Zelda Pro“: dunkle Jade mit feiner Goldkante, schmale Energiezellen, der Tag als weiche Bergkette.
    // Die Übersicht hat drei Ebenen: Nach oben gezogen kommt morgen, nach unten der Verlauf von heute.
    public sealed partial class Totk
    {
        bool Pro => Isl.Wahl.Pro;
        /// <summary>Klassisch oder Pro.</summary>
        double Je(double klassisch, double pro) => Pro ? pro : klassisch;

        // ================= Farben =================
        void Gedeckt(Dictionary<string, string> z)
        {
            void T(string n, double s, double v) => ProTon.Ton(z, n, s, v);
            if (Isl.Dunkel) { T("g g2 o t2 w blau rot heiss knopfText ra", .6, .9); return; }
            T("g knopf", .5, .84); T("g2 heiss", .55, .78); T("g3", .5, .8); T("o", .58, .86); T("ra", .52, .74); T("ra2 fein", .5, .72); T("rot", .74, .94); T("blau", .5, .86);
            T("s1 s2 s3", .62, .84); T("k1 k2 him him2", .55, .76); T("insel insel2", .45, .66); z["w"] = "#EEF1EC"; T("t2", .8, .82);
        }

        // ================= Tageslinie =================
        TagBild tag; Kn tagText; Feder tagDa;
        bool HatTag => Pro && tag?.Da == true;
        const double TAGW = 248;
        /// <summary>Pille mit Tageslinie: Uhrzeit, Zellen, der Tag, rechts die Karte mit dem Wetter.</summary>
        Lagen TagLagen(bool ak) => new Lagen { W = TAGW, H = 36, R = 18, Karte = A(TAGW - 18, 18, 15), Zeit = A(12, 9.5, 16.5), Zellen = ak ? A(60, 11.5, .47) : null };
        void BaueTag(Kn wo)
        {
            tag = new TagBild(Isl, wo, "t-tag", "t2", "o", "w", n => "var(--" + n + ")"); tagText = Tx(tag.G, 0, 22.2, "", 12, "t2", ZAHL, 600, "end"); tagDa = Isl.Feder(0, .4, 1); TagNeu();
        }
        void TagNeu() { if (tag == null) return; tag.Neu(D); tagText.Text = tag.Wann; }
        void MaleTag()
        {
            double a = Klemm(tagDa.V); tag.G.An = a > .01 && HatTag; if (!tag.G.An) return; double x0 = (D.HatAkku ? 103 : 62) - TAGW / 2, x1 = TAGW / 2 - 76; tag.G.Deck = a; tag.G.Lage(0, 4 * (1 - a)); tag.Male(x0, 7, x1 - x0, 21); tagText.X = TAGW / 2 - 39;
        }

        // ================= Laden und Timer: feine Zellen =================
        void LadenPro(Bx b, HinweisDaten l)
        {
            var wert = Text(b, 190, 9, l.Text, 15, l.Fehler ? "rot" : "w", ZAHL + FETT, .16, 5, 96, true); double breit = 164 - Min(96, wert.Textbreite); Text(b, 16, 4, l.Wer, 12.5, l.Fehler ? "rot" : "w", FETT, .12, 5, breit);
            const double x = 16; int n = (int)Round(breit / 7.2); double schritt = breit / n; var g = Isl.G(b.K); var e = Enumerable.Range(0, n).Select(i => Re(g, x + i * schritt, 23.5, schritt - 2.4, 4.5, .8, l.Fehler ? "rot" : "g")).ToArray(); Stueck_(b, .14, p => g.Deck = p);
            var f = Isl.Feder(Klemm(l.Wert ?? 0), .3, 1); bool ohne = l.Wert == null; b.Immer.Add(t => { double v = f.V * n; for (int i = 0; i < n; i++) e[i].Deck = ohne ? .2 + .6 * Pow(.5 + .5 * Sin(t * 2.6 - i * .42), 3) : .2 + .8 * Klemm(v - i); });
        }

        // ================= Drei Ebenen =================
        /// <summary>Welche Ebene ein Zustand zeigt: 1 = morgen, 0 = heute (Übersicht), −1 = Verlauf, null = gehört nicht dazu.</summary>
        public static int? Ebene(string zustand) => zustand switch { "s:morgen" => 1, "start" => 0, "s:verlauf" => -1, _ => null };
        /// <summary>So hell steht der Himmel hinter der Seite: morgen offen, im Verlauf dunkel wie unter der Erde.</summary>
        double Himmel(string z, double sonst) => !Pro ? sonst : Ebene(z) switch { 1 => .95, -1 => .16, _ => sonst };

        /// <summary>Drei kurze Striche am rechten Rand: oben der Verlauf, in der Mitte heute, unten morgen. Antippen geht auch.</summary>
        void EbenenMarke(Bx b)
        {
            if (!(Ebene(b.B.Zustand) is int hier)) return; var g = Isl.G(b.K);
            foreach (int n in new[] { -1, 0, 1 })
            {
                double y = 147 + n * 9; bool an = n == hier; var e = Isl.G(g); e.Lage(BB - 13, y); e.Griff = new Rect(-10, -4.5, 24, 9); if (!an) e.Geh = "ebene:" + n;
                var s = Re(e, an ? -1 : 0, -.8, an ? 8 : 6, 1.6, .8, an ? "o" : "t2"); if (an) continue; s.Deck = .5; e.Rein = () => s.Deck = 1; e.Raus = () => s.Deck = .5;
            }
            Stueck_(b, .2, p => g.Deck = p);
        }
        /// <summary>Zwischen den Ebenen fährt der Inhalt senkrecht, in die Richtung, in die gezogen wurde.</summary>
        bool EbenenWechsel(Box alt, Box neu, string von, string nach)
        {
            if (!Pro || Isl.Ruhig || !(Ebene(von) is int a) || !(Ebene(nach) is int z) || a == z) return false; int s = Sign(z - a); var kA = alt.K; var kN = neu.K; kN.Lage(0, 54 * s);
            Isl.Lauf(.2, p => { kA.Lage(0, -40 * s * Sinus(p)); kA.Deck = 1 - p; }, null, 0, () => Isl.Entferne(alt)); Isl.Lauf(.44, p => { kN.Lage(0, F2(54 * s * (1 - Aus(p)))); kN.Deck = Klemm(p * 2.2); }); if (boxen.TryGetValue(alt, out var v)) v.Geht = true; return true;
        }
    }
}
