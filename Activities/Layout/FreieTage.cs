using System;
using System.Collections.Generic;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: Feiertage, Ferien und Brückentage; Ring am Tag davor
    public sealed partial class FreeDaysActivity
    {
        List<FreeEntry> lListe = new List<FreeEntry>(); string lStand;

        public override Seite Layout()
        {
            shown = host.FreeState;   // sonst baut Update die gewohnte Ansicht in jedem Takt neu
            string land = host.FreeLand; var heute = host.FreeToday;
            var s = new Seite("freedays", "Freie Tage", "stern");
            if (land == "")
            {
                s.Haupt = new Haupt { Text = "–", Unter = "Bundesland", Z = "stern" };
                return s.Dazu(new Liste { Leer = "Wähle zuerst dein Bundesland" }, new Knoepfe(new Feld { Z = "karte", T = "Auswählen", Haupt = true, Tipp = () => host.OpenSetup("free") }));
            }
            if (lStand != shown) { lStand = shown; lListe = host.FreeList; }   // zwölf Monate rechnen: nur, wenn sich etwas geändert hat
            var l = new Liste { Leer = "Kein freier Tag in Sicht" };
            if (host.Settings.FreeSchool && host.School.Failed(land)) l.Zeilen.Add(new Zeile { Z = "weg", T = "Schulferien fehlen", U = "ließen sich gerade nicht laden", Fehler = true });
            foreach (var e in lListe)
            {
                int d = (e.From - heute).Days; bool eins = e.From == e.To;
                string wann = d <= 0 ? (eins ? "heute" : "läuft") : d == 1 ? "morgen" : d < 60 ? "in " + d + " Tagen" : "";
                string tag = eins ? e.From.ToString("ddd, d. MMMM", Ui.De) : e.From.ToString("d. MMM", Ui.De).TrimEnd('.') + " bis " + e.To.ToString("d. MMM", Ui.De).TrimEnd('.');
                l.Zeilen.Add(new Zeile
                {
                    Z = e.Kind == FreeKind.Holiday ? "stern" : e.Kind == FreeKind.School ? "sonne" : "link", Farbe = e.Kind == FreeKind.School ? Ui.Blue : e.Kind == FreeKind.Bridge ? Ui.Orange : Ui.Green,
                    T = e.Name, U = tag + (string.IsNullOrEmpty(e.Note) ? "" : " · " + e.Note), R = wann, An = d <= 1
                });
            }
            var erster = lListe.FirstOrDefault(e => e.Kind == FreeKind.Holiday) ?? lListe.FirstOrDefault();
            if (erster == null) s.Haupt = new Haupt { Text = "–", Unter = "Tage", Z = "stern" };
            else
            {
                int d = (erster.From - heute).Days;
                s.Haupt = d <= 1 ? new Haupt { Wert = 1, Text = d <= 0 ? "Heute" : "Morgen", Unter = "frei", Z = "stern" } : new Haupt { Wert = Math.Max(0, 1 - d / 60.0), Text = d.ToString(), Unter = "Tage noch", Z = "stern" };
            }
            s.Alles = host.LayoutKlassisch;
            return s.Dazu(l);
        }
        public override HinweisDaten Kurz() { shown = host.FreeState; return new HinweisDaten { Z = "stern", Wer = "Freie Tage", Farbe = LayoutTexte.Schmuck(Tint) }; }
    }

    public sealed partial class FreeRingActivity
    {
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "stern", Wer = News.Title, Text = News.Sub, Wert = 1, Farbe = FreeDaysActivity.Tint };
    }
}
