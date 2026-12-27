using System;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: laufender Modus, die Liste danach und die Auswahl der Modi
    public sealed partial class FocusActivity
    {
        internal string LayoutZ => ModeArt.LayoutZ(Mode.Icon);

        public override Seite Layout()
        {
            int n = host.FocusMissedCount, cur = Ends.HasValue ? (int)Math.Round(total.TotalMinutes) : 0;
            var s = new Seite("focus", Mode.Name, LayoutZ) { Haupt = { Wert = Ends.HasValue ? Fraction : null, Text = Ends.HasValue ? TimeText : Ui.Fmt(Elapsed), Unter = Ends.HasValue ? "bis " + Ends.Value.ToString("HH:mm") : "seit " + Started.ToString("HH:mm"), Z = LayoutZ } };
            Feld Dauer(int m) => new Feld { Z = m == 0 ? LayoutZ : "uhr", T = m == 0 ? "Ohne Ende" : m + " Min", An = m == cur, Tipp = () => { Pick(m); host.LayoutNeu(); } };
            var l = new Liste(
                new Zeile { Z = "chat", T = n == 0 ? "Noch nichts zurückgehalten" : n == 1 ? "1 Hinweis wartet" : n + " Hinweise warten", U = "Durch kommt: " + ModeRules.Through(Mode), An = n > 0 },
                Mode.AirPods == "" ? null : new Zeile { Z = "kopf", T = PodMode.Name(PodMode.Parse(Mode.AirPods) ?? 0), U = "AirPods" },
                new Zeile { Z = "karte", T = ModeRules.Look(Mode, SetupWindow.PageName), U = "Insel" });
            return s.Dazu(l, Auto ? null : new Raster(4, new[] { 25, 50, 90, 0 }.Select(Dauer).ToArray()),
                new Knoepfe(new Feld { Z = "weg", T = "Beenden", Haupt = true, Tipp = () => host.StopFocus(true) }, new Feld { Z = LayoutZ, T = "Wechseln", Tipp = () => host.ShowModePicker() }));
        }
        public override HinweisDaten Kurz()
        {
            int n = host.FocusMissedCount;
            return new HinweisDaten { Z = LayoutZ, Wer = Mode.Name, Text = Ends.HasValue ? TimeText : n > 0 ? Waiting(n) : "An", Wert = Ends.HasValue ? Fraction : null, Farbe = Tone };
        }
    }

    public sealed partial class FocusSummaryActivity
    {
        public override Seite Layout()
        {
            var s = new Seite("focus", "Das hast du verpasst", ModeArt.LayoutZ(mode.Icon)) { Haupt = { Text = items.Count.ToString(), Unter = "in " + (int)Math.Max(1, duration.TotalMinutes) + " Min", Z = ModeArt.LayoutZ(mode.Icon) } };
            var l = new Liste { Leer = "Nichts verpasst" };
            foreach (var m in items.OrderByDescending(x => x.At))
            {
                var item = m;
                l.Zeilen.Add(new Zeile { Z = LayoutTexte.Kategorie(m.Category) ?? "glocke", T = Ui.OneLine(m.Title) ?? "", U = Ui.OneLine(m.Subtitle) ?? "", R = m.At.ToString("HH:mm"), Farbe = LayoutTexte.Schmuck(CatColor(m.Category)), Tipp = () => Open(item) });
            }
            return s.Dazu(l, items.Count == 0 ? null : new Knoepfe(new Feld { Z = "weg", T = "Leeren", Haupt = true, Tipp = Clear }));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = ModeArt.LayoutZ(mode.Icon), Wer = "Verpasst", Text = items.Count.ToString(), Farbe = Tone };
    }

    public sealed partial class ModesActivity
    {
        public override Seite Layout()
        {
            var now = host.ActiveMode;
            var s = new Seite("modes", "Modi", "mond") { Haupt = { Text = now?.Name ?? "Aus", Unter = now != null ? "ist an" : "kein Modus", Z = now != null ? ModeArt.LayoutZ(now.Icon) : "mond" } };
            var r = new Raster(4);
            foreach (var mode in host.Settings.Modes) { var m = mode; r.Felder.Add(new Feld { Z = ModeArt.LayoutZ(m.Icon), T = m.Name, An = m == now, Tipp = () => Pick(m) }); }
            return s.Dazu(r, host.Settings.Modes.Count < ModeRules.Max ? new Knoepfe(new Feld { Z = "plus", T = "Eigener Modus", Haupt = true, Tipp = host.NewMode }) : null);
        }
    }
}
