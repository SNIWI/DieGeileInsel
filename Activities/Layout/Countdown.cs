using System;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: Seite „Countdown“ und der kleine Ring
    public sealed partial class CountdownActivity
    {
        public override Seite Layout()
        {
            var liste = Countdowns.ForPage(host.Settings);
            shownKey = Key(liste.Take(4).ToList());   // sonst baut Update die gewohnte Ansicht in jedem Takt neu
            var s = new Seite("countdown", "Countdown", "sanduhr");
            var l = new Liste { Leer = "Noch keine Countdowns" };
            foreach (var c in liste)
            {
                int d = Countdowns.DaysLeft(c);
                l.Zeilen.Add(new Zeile { Z = Zeichen(c.Name), T = c.Name, U = Countdowns.DateOf(c)?.ToString(d < 330 ? "ddd, d. MMMM" : "d. MMMM yyyy", Ui.De) ?? "", R = Countdowns.DaysText(d), W = Countdowns.Ring(c), An = l.Zeilen.Count == 0 });
            }
            if (liste.Count == 0) s.Haupt = new Haupt { Text = "–", Unter = "Tage", Z = "sanduhr" };
            else
            {
                int d = Countdowns.DaysLeft(liste[0]);
                s.Haupt = new Haupt { Wert = Countdowns.Ring(liste[0]), Text = d == 0 ? "Heute" : d.ToString(), Unter = d == 0 ? LayoutTexte.Kurz(liste[0].Name, 12) : d == 1 ? "Tag" : "Tage", Z = "sanduhr" };
            }
            return s.Dazu(l, new Knoepfe(new Feld { Z = "plus", T = "Hinzufügen", Haupt = true, Tipp = () => host.OpenSetup("tools") }));
        }

        static string Zeichen(string name)
        {
            bool Hat(params string[] w) => w.Any(x => name.Contains(x, StringComparison.OrdinalIgnoreCase));
            return Hat("Geburtstag", "Hochzeit") ? "herz" : Hat("Urlaub", "Ferien", "Sommer") ? "sonne" : Hat("Silvester", "Weihnacht", "Neujahr", "Heiligabend") ? "stern" : Hat("Konzert", "Festival") ? "musik" : "kalender";
        }
        public override HinweisDaten Kurz()
        {
            shownKey = Key(Countdowns.ForPage(host.Settings).Take(4).ToList());
            var c = Countdowns.ForPage(host.Settings).FirstOrDefault();
            return new HinweisDaten { Z = "sanduhr", Wer = c?.Name ?? "Countdown", Text = c == null ? "" : Countdowns.DaysText(Countdowns.DaysLeft(c)), Farbe = Countdowns.Tint };
        }
    }

    public sealed partial class CountdownPillActivity
    {
        public override HinweisDaten Kurz()
        {
            shown = Text(Item);   // sonst baut Update den Ring in jedem Takt neu
            int d = Math.Max(0, Countdowns.DaysLeft(Item));
            return new HinweisDaten { Z = "sanduhr", Wer = Item?.Name ?? "Countdown", Text = Countdowns.DaysText(d), Zahl = Countdowns.Number(d), Wert = Countdowns.Ring(Item), Farbe = Countdowns.Tint };
        }
    }
}
