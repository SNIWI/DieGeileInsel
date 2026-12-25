using System;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: laufender Fokus und die Liste danach
    public sealed partial class FocusActivity
    {
        string ZeitText => Ends.HasValue ? Ui.Fmt(Remaining + TimeSpan.FromMilliseconds(999)) : Ui.Fmt(Elapsed);

        public override Seite Layout()
        {
            int n = host.FocusMissedCount, cur = Ends.HasValue ? (int)Math.Round(total.TotalMinutes) : 0;
            var s = new Seite("focus", "Fokus", "mond") { Haupt = { Wert = Ends.HasValue ? Fraction : null, Text = ZeitText, Unter = Ends.HasValue ? "noch" : "seit Beginn", Z = "mond" } };
            Feld Dauer(int m) => new Feld { Z = m == 0 ? "mond" : "uhr", T = m == 0 ? "Ohne Ende" : m + " Min", An = m == cur, Tipp = () => { Pick(m); host.LayoutNeu(); } };
            return s.Dazu(
                new Liste(
                    new Zeile { Z = "chat", T = n == 0 ? "Noch nichts zurückgehalten" : n == 1 ? "1 Hinweis wartet" : n + " Hinweise warten", U = Ends.HasValue ? "bis " + Ends.Value.ToString("HH:mm") + " Uhr" : "seit " + Started.ToString("HH:mm") + " Uhr" },
                    new Zeile { Z = "anruf", T = "Anrufe und Timer kommen durch", An = true }),
                new Raster(4, new[] { 25, 50, 90, 0 }.Select(Dauer).ToArray()),
                new Knoepfe(new Feld { Z = "weg", T = "Beenden", Haupt = true, Tipp = () => host.StopFocus(true) }, Ends.HasValue ? new Feld { Z = "plus", T = "+ 5 Min", Tipp = () => { AddFive(); host.LayoutNeu(); } } : null));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "mond", Wer = "Fokus", Text = ZeitText, Wert = Ends.HasValue ? Fraction : null, Farbe = Tint };
    }

    public sealed partial class FocusSummaryActivity
    {
        public override Seite Layout()
        {
            var s = new Seite("focus", "Während Fokus", "mond") { Haupt = { Text = items.Count.ToString(), Unter = "in " + (int)Math.Max(1, duration.TotalMinutes) + " Min", Z = "mond" } };
            var l = new Liste { Leer = "Nichts verpasst" };
            foreach (var m in items.OrderByDescending(x => x.At))
            {
                var item = m;
                l.Zeilen.Add(new Zeile { Z = LayoutTexte.Kategorie(m.Category) ?? "glocke", T = Ui.OneLine(m.Title) ?? "", U = Ui.OneLine(m.Subtitle) ?? "", R = m.At.ToString("HH:mm"), Farbe = LayoutTexte.Schmuck(CatColor(m.Category)), Tipp = () => Open(item) });
            }
            return s.Dazu(l, items.Count == 0 ? null : new Knoepfe(new Feld { Z = "weg", T = "Leeren", Haupt = true, Tipp = Clear }));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "mond", Wer = "Während Fokus", Text = items.Count.ToString(), Farbe = FocusActivity.Tint };
    }
}
