using System;
using System.Collections.Generic;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: Hinweise und kleine Aktivitäten ohne eigene Seite, dazu „+2“ hinter den Kreisen
    public partial class GenericActivity
    {
        string Zeichenname => (Id ?? "").StartsWith("mark-") ? "stern" : LayoutTexte.Kategorie(Category) ?? LayoutTexte.Zeichen(Glyph) ?? "glocke";

        public override Seite Layout()
        {
            string titel = Ui.OneLine(Title ?? LeftText) ?? "", rechts = Ui.OneLine(RightText) ?? "";
            var s = new Seite("hinweis", titel == "" ? "Hinweis" : titel, Zeichenname)
            {
                Haupt = { Wert = Progress is double p ? Math.Clamp(p, 0, 1) : null, Text = rechts != "" && rechts.Length <= 7 ? rechts : Progress is double q ? Math.Round(q * 100) + " %" : CreatedAt.ToString("HH:mm"), Z = Zeichenname }
            };
            if (s.Haupt.Text == CreatedAt.ToString("HH:mm")) s.Haupt.Unter = "Uhr";
            Action tipp = TapAction == null ? null : () => { TapAction(); Host?.LayoutNeu(); };
            var l = new Liste(new Zeile { Z = Zeichenname, T = titel, U = Ui.OneLine(Subtitle) ?? (rechts.Length > 7 ? rechts : ""), W = Progress is double w ? Math.Clamp(w, 0, 1) : null, An = true, Farbe = LayoutTexte.Schmuck(Accent), Fehler = Accent == Ui.Red && Buttons.Count == 0, Tipp = tipp });
            foreach (var z in LayoutTexte.Umbruch(Detail, 40).Take(12)) l.Zeilen.Add(new Zeile { Z = "text", T = z });
            var ja = JaKnopf();
            var knoepfe = Buttons.Take(4).Select(b => new Feld { Z = LayoutTexte.Zeichen(b.Glyph) ?? "kreis", T = LayoutTexte.Aufschrift(b.Glyph), Haupt = b == ja, Tipp = () => { b.Click?.Invoke(); Host?.LayoutNeu(); } }).ToArray();
            if (knoepfe.Length > 0 && ja == null) knoepfe[0].Haupt = true;
            return s.Dazu(l, knoepfe.Length == 0 ? null : new Knoepfe(knoepfe));
        }

        static bool Ablehnen(ActionButton b) => b.Glyph is "\uE711" or "\uE778" or "\uE71A";
        ActionButton JaKnopf() => Buttons.FirstOrDefault(b => !Ablehnen(b));

        /// <summary>Knöpfe des Hinweises (Annehmen, Antworten, Auflegen …) als Ja und Nein eintragen; bei mehr als zweien zählen der erste und der ablehnende.</summary>
        internal void Antworten(HinweisDaten h)
        {
            var ja = JaKnopf(); var nein = Buttons.FirstOrDefault(Ablehnen);
            if (ja != null) { h.Ja = ja.Click; h.JaText = LayoutTexte.Aufschrift(ja.Glyph); }
            if (nein != null) { h.Nein = nein.Click; h.NeinText = LayoutTexte.Aufschrift(nein.Glyph); }
        }

        /// <summary>null bei einem eigenen Symbol (App, Profilbild): Das macht das Fenster einmal zum Bild, siehe LayoutHint.</summary>
        public override HinweisDaten Kurz()
        {
            if (IconFactory != null) return null;
            string titel = Ui.OneLine(Title), links = Ui.OneLine(LeftText), unter = Ui.OneLine(Subtitle), rechts = Ui.OneLine(RightText);
            var h = new HinweisDaten { Z = Zeichenname, Wer = (Banner ? titel ?? links : links ?? titel) ?? "", Text = (Banner ? unter ?? rechts : !string.IsNullOrEmpty(rechts) ? rechts : unter) ?? "", Wert = Progress, Farbe = Accent, Fehler = Accent == Ui.Red, Gut = Accent == Ui.Green };
            Antworten(h);
            return h;
        }
    }

    public sealed partial class RingOverflowActivity
    {
        List<Activity> lRest; Action<Activity> lTap;

        public override Seite Layout()
        {
            var l = new Liste { Leer = "Nichts weiter" };
            for (int i = 0; i < names.Count; i++)
            {
                var a = lRest != null && i < lRest.Count ? lRest[i] : null; var k = a?.Kurz();
                l.Zeilen.Add(new Zeile { Z = k?.Z ?? "kreis", T = names[i], U = k != null && k.Wer != names[i] ? k.Wer : "", R = k?.Text ?? "", W = k?.Wert, Farbe = k?.Farbe, Fehler = k?.Fehler ?? false, Tipp = a == null || lTap == null ? null : () => lTap(a) });
            }
            return new Seite("more", "Läuft außerdem", "mehr") { Haupt = { Text = "+" + names.Count, Unter = "weitere", Z = "mehr" } }.Dazu(l);
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "mehr", Wer = string.Join(", ", names), Text = "+" + names.Count };
    }
}
