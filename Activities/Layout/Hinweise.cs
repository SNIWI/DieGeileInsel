using System;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: oben, was schlummert, darunter der Verlauf von heute; Ring kurz vor dem Wiederkommen
    public sealed partial class HintsActivity
    {
        public override Seite Layout()
        {
            shown = host.HintsState;   // sonst baut Update die gewohnte Ansicht in jedem Takt neu
            var spaeter = host.SnoozedList; var heute = host.HintList;
            var s = new Seite("hints", "Hinweise", "glocke") { Haupt = heute.Count == 0 && spaeter.Count > 0 ? new Haupt { Text = spaeter.Count.ToString(), Unter = "später", Z = "mond" } : new Haupt { Text = heute.Count.ToString(), Unter = "heute", Z = "glocke" } };
            bool an = host.Settings.HintLog;
            var l = new Liste { Leer = an ? "Heute noch keine Hinweise" : "Der Verlauf ist ausgeschaltet" };
            foreach (var h in spaeter)
            {
                var item = h; string sub = Ui.OneLine(h.Sub);
                string bis = Snooze.DueText(h.Due, DateTime.Now);
                l.Zeilen.Add(new Zeile
                {
                    Z = "mond", T = Ui.OneLine(h.Title) ?? "", U = string.IsNullOrWhiteSpace(sub) ? "schlummert" : "schlummert · " + sub, R = bis == "gleich" ? bis : "bis " + bis, An = true,
                    Tipp = () => { host.WakeSnoozed(item); host.LayoutNeu(); }, Loeschen = () => { host.DropSnoozed(item); host.LayoutNeu(); }
                });
            }
            foreach (var c in heute) l.Zeilen.Add(Eintrag(host, c));
            return s.Dazu(l,
                !an && l.Zeilen.Count == 0 ? new Knoepfe(new Feld { Z = "glocke", T = "Einschalten", Haupt = true, Tipp = () => { host.SetHintLog(true); host.LayoutNeu(); } })
                : heute.Count > 0 ? new Knoepfe(new Feld { Z = "weg", T = "Verlauf leeren", Haupt = true, Tipp = () => { host.ClearHints(); host.LayoutNeu(); } }) : null);
        }
        internal static Zeile Eintrag(IslandWindow host, HintCopy c) => new Zeile { Z = LayoutTexte.Kategorie(c.Category) ?? LayoutTexte.Zeichen(c.Glyph) ?? "glocke", T = c.Title ?? "", U = c.Sub ?? "", R = c.At.ToString("HH:mm"), Farbe = LayoutTexte.Schmuck(c.Accent), Tipp = () => host.ShowHintAgain(c) };
        public override HinweisDaten Kurz() { shown = host.HintsState; int n = host.HintList.Count; return new HinweisDaten { Z = "glocke", Wer = "Hinweise", Text = n == 0 ? "" : n + " heute", Farbe = Tint }; }
    }

    public sealed partial class SnoozeRingActivity
    {
        public override HinweisDaten Kurz()
        {
            shown = Minutes;   // sonst baut Update den Ring in jedem Takt neu
            return new HinweisDaten { Z = "mond", Wer = Ui.OneLine(Hint.Title) ?? "", Text = shown + " Min", Wert = Math.Min(1, shown / (double)Snooze.RingMinutes), Farbe = HintsActivity.Tint };
        }
    }
}
