using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    // Breath of the Wild aus der Serie „Zelda Pro“: dieselbe Tafel, nur ruhig. Gedeckte Farben, eine haarfeine Kante statt der Leiterbahnen und der Tag als weiche Bergkette.
    public sealed partial class Botw
    {
        bool Pro => Isl.Wahl.Pro;
        /// <summary>Klassisch oder Pro.</summary>
        double Je(double klassisch, double pro) => Pro ? pro : klassisch;

        // ==================== Farben ====================
        /// <summary>Dieselben Töne wie die Welt, aber dunkler und mit weniger Sättigung. Warnungen bleiben kräftiger.</summary>
        void Gedeckt(Dictionary<string, string> q)
        {
            void T(string namen, double s, double v) => ProTon.Ton(q, namen, s, v);
            T("b o", .56, .9); T("warn", .78, .95); T("akku pfeil", .55, .9); T("zeichen", .5, .94);
            if (Isl.Dunkel) return;
            T("s1", .5, .52); T("s2", .5, .56); T("s3", .5, .66); T("tief tief2 rille feld", .5, .8); T("h1 h2 h3 fern fernL mitte mitteL nah gras gras2 wolke", .52, .7); T("kante", .45, .9); T("rand", .45, .72);
            q["t"] = "#EEF0EC"; T("t2", .6, .86); q["gravurA"] = ".035";
        }

        // ==================== Tageslinie ====================
        TagBild tag; Teil tTag; Kn gText;
        /// <summary>Gibt es heute noch einen Termin, nimmt die Linie in der Pille den Platz vom Wetterband; das Wetter steht dann in der Karte.</summary>
        bool HatTag => Pro && tag?.Da == true;
        void TagNeu() { if (!Pro) return; tag ??= new TagBild(Isl, null, "bw-tag", F("t2"), F("o"), F("t"), n => n); tag.Neu(D); }
        void BaueTag(Kn wo) { wo.Dazu(tag.G); gText = Isl.Svg("text", tag.G, "fill", F("t2"), "font-stretch", "87.5%", "text-anchor", "end"); }
        void MaleTag(double w)
        {
            if (gText == null) return; double a = tTag.A.V; tag.G.An = a >= .01 && HatTag; if (!tag.G.An) return; tag.G.Deck = K(a);
            double x = w / 2 + tTag.X.V, y = tTag.Y.V, W = Math.Max(1, tTag.W.V), H = Math.Max(1, tTag.H.V); tag.Male(x, y, W, H); gText.Text = tag.Wann; gText.X = x + W + 38; Mittig(gText, y + H / 2, 12.5);
        }

        // ==================== Karte: ein ruhiges Zifferblatt mit einem Zeiger und den Terminen als Punkten ====================
        Action<double, double, double> TagesGesicht(Kn g)
        {
            var zeiger = Isl.Svg("path", g, "fill", "none", "stroke-linecap", "round", "stroke", F("t")); var nabe = Isl.Svg("circle", g, "cx", 60, "cy", 60, "fill", F("t")); var pk = punkte.ToArray(); int erst = naechster, min = jetzt; bool plus = rand?.An == true;
            var pg = pk.Select((q, i) => { var o = AufKarte(q.Min, 42); return Isl.Svg("circle", g, "cx", o.X, "cy", o.Y, "fill", F(i == erst ? "o" : "t2")); }).ToArray(); var ende = AufKarte(min, 30); zeiger.D = new Weg().M(60, 60).L(ende.X, ende.Y).Geo(); double alt = double.NaN;
            return (t, klein, d) =>
            {
                if (alt != d) { alt = d; zeiger.Dick = Px(M(1.5, 1.2, klein)); nabe.Rund = Px(M(2.4, 1.5, klein)); }
                for (int i = 0; i < pg.Length; i++) { pg[i].An = !plus; pg[i].Rund = Px(M(i == erst ? 3 : 2.2, i == erst ? 1.7 : 1.2, klein)) * (1 + .5 * pk[i].Auf.V); }
            };
        }
    }
}
