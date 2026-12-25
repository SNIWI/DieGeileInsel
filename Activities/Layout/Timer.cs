using System;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: laufender Timer und die Auswahl der Dauer
    public sealed partial class TimerActivity
    {
        string RestText => Ui.Fmt(Remaining + TimeSpan.FromMilliseconds(999));

        public override Seite Layout()
        {
            var s = new Seite("timer", Label, "uhr") { Haupt = { Wert = Fraction, Text = RestText, Unter = paused ? "Pause" : "läuft", Z = "uhr" } };
            return s.Dazu(
                new Liste(new Zeile { Z = paused ? "pause" : "uhr", T = paused ? "Angehalten" : "Endet um " + (DateTime.Now + Remaining).ToString("HH:mm") + " Uhr", U = "von " + Ui.Fmt(total), An = !paused }),
                new Raster(2, new Feld { Z = "plus", T = "1 Min", Tipp = Dann(AddMinute) }, new Feld { Z = "plus", T = "5 Min", Tipp = Dann(() => { for (int i = 0; i < 5; i++) AddMinute(); }) }),
                new Knoepfe(new Feld { Z = paused ? "uhr" : "pause", T = paused ? "Weiter" : "Pause", Haupt = true, Tipp = Dann(TogglePause) }, new Feld { Z = "weg", T = "Stopp", Tipp = Cancel }));
        }
        Action Dann(Action a) => () => { a(); Host?.LayoutNeu(); };

        public override MehrDaten Mehr(bool knoepfe)
        {
            var m = new MehrDaten { Zahl = RestText, Titel = Label, Text = "von " + Ui.Fmt(total), Fuss = paused ? "angehalten" : "bis " + (DateTime.Now + Remaining).ToString("H:mm") + " Uhr", Wert = Fraction, Z = "uhr", Farbe = LayoutTexte.Schmuck(Color) };
            if (knoepfe) m.Knoepfe.AddRange(new[] { new Feld { Z = "plus", T = "1 Min", Tipp = Dann(AddMinute) }, new Feld { Z = paused ? "spiel" : "pause", T = paused ? "Weiter" : "Pause", Tipp = Dann(TogglePause) }, new Feld { Z = "weg", Tipp = Cancel } });
            return m;
        }

        public override HinweisDaten Kurz() => new HinweisDaten { Z = "uhr", Wer = Label, Text = RestText, Wert = Fraction, Farbe = LayoutTexte.Schmuck(Color) };
    }

    public sealed partial class TimerPickerActivity
    {
        TimeSpan? wahl;   // Auswahl im Layout; die Drehräder gibt es dort nicht
        TimeSpan Wahl => wahl ??= TimeSpan.FromSeconds(Math.Max(1, host.Settings.LastTimerSeconds));

        public override Seite Layout()
        {
            var w = Wahl;
            var s = new Seite("timer", "Timer", "uhr") { Haupt = { Wert = Math.Min(1, w.TotalMinutes / 60), Text = Ui.Fmt(w), Unter = "wählen", Z = "uhr" } };
            void Neu(TimeSpan t) { wahl = t; host.LayoutNeu(); }
            Feld Vorwahl(int min) => new Feld { Z = "uhr", T = min + " Min", An = w == TimeSpan.FromMinutes(min), Tipp = () => Neu(TimeSpan.FromMinutes(min)) };
            Schieber Rad(string titel, string z, int max, int wert, string einheit, Func<int, TimeSpan> mit) => new Schieber
            {
                Z = z, T = titel, W = wert / (double)max, Text = wert + einheit, Schreibe = v => (int)Math.Round(v * max) + einheit,
                Setze = v => { wahl = mit((int)Math.Round(Math.Max(0, Math.Min(1, v)) * max)); host.LayoutNeu(); }
            };
            return s.Dazu(
                new Raster(6, new[] { 1, 3, 5, 10, 15, 30 }.Select(Vorwahl).ToArray()),
                // beim Ziehen zählt immer die aktuelle Auswahl, nicht die vom Aufbau
                new Regler(
                    Rad("Minuten", "uhr", 59, w.Minutes, " Min.", v => new TimeSpan(Wahl.Hours, v, Wahl.Seconds)),
                    Rad("Sekunden", "sanduhr", 59, w.Seconds, " Sek.", v => new TimeSpan(Wahl.Hours, Wahl.Minutes, v)),
                    Rad("Stunden", "uhr", 23, w.Hours, " Std.", v => new TimeSpan(v, Wahl.Minutes, Wahl.Seconds))),
                new Knoepfe(new Feld { Z = "uhr", T = "Start", Haupt = true, Tipp = () => Start(Wahl) }, new Feld { Z = "stern", T = "Pomodoro", Tipp = Pomodoro }, new Feld { Z = "weg", T = "Abbrechen", Tipp = Cancel }));
        }
        public override void LayoutAuf() { wahl = null; }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "uhr", Wer = "Timer", Text = Ui.Fmt(Wahl), Farbe = Ui.Orange };
    }
}
