using System;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: Uhren der eingestellten Städte
    public sealed partial class WorldClockActivity
    {
        public override Seite Layout()
        {
            var staedte = Cities; var jetzt = DateTime.Now;
            shownKey = Key(staedte);   // sonst baut Update die gewohnte Ansicht in jedem Takt neu
            string ort = LayoutTexte.Kurz(IslandWindow.Demo ? "Musterstadt" : host.Weather?.Place, 12);
            var s = new Seite("worldclock", "Weltuhr", "welt") { Haupt = { Wert = jetzt.TimeOfDay.TotalDays, Text = Zeit(jetzt), Unter = ort == "" ? "hier" : ort, Z = "welt" } };
            if (staedte.Count == 0)
                return s.Dazu(new Liste { Leer = "Noch keine Städte" }, new Knoepfe(new Feld { Z = "plus", T = "Städte hinzufügen", Haupt = true, Tipp = () => host.OpenSetup("worldclock") }));
            var u = new Uhren();
            foreach (var c in staedte) { var t = Now(Zone(c.Zone)); u.Orte.Add(new Uhr { T = c.Name, Zeit = Zeit(t), Tag = t.Hour >= 6 && t.Hour < 18, Wann = t }); }
            s.Alles = host.LayoutKlassisch;
            return s.Dazu(u);
        }
        string Zeit(DateTime t) => host.Settings.Clock24 ? t.ToString("HH:mm", Ui.De) : t.ToString("h:mm", Ui.De) + (t.Hour < 12 ? " AM" : " PM");

        public override HinweisDaten Kurz()
        {
            shownKey = Key(Cities);
            var c = Cities.FirstOrDefault();
            return new HinweisDaten { Z = "welt", Wer = c?.Name ?? "Weltuhr", Text = c == null ? "" : Zeit(Now(Zone(c.Zone))), Farbe = Ui.Orange };
        }
    }
}
