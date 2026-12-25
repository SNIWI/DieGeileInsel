using System;
using System.Collections.Generic;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>Stoppuhr mit Runden.</summary>
    public sealed partial class StopwatchActivity
    {
        static string Grob(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00} h" : $"{t.Minutes}:{t.Seconds:00}";

        public override Seite Layout()
        {
            var e = sw.Elapsed; bool an = sw.IsRunning;
            var l = new Liste { Leer = an ? "Noch keine Runde" : "Bereit" };
            if (!an && e > TimeSpan.Zero) l.Zeilen.Add(new Zeile { Z = "uhr", T = "Gestoppt bei", R = F(e), An = true });
            for (int i = laps.Count - 1; i >= 0; i--) l.Zeilen.Add(new Zeile { Z = "haken", T = "Runde " + (i + 1), U = "bei " + F(laps[i]), R = F(i == 0 ? laps[0] : laps[i] - laps[i - 1]), An = an && i == laps.Count - 1 });
            return new Seite("stopwatch", "Stoppuhr", "uhr") { Haupt = new Haupt { Z = "uhr", Wert = e.TotalSeconds % 60 / 60, Text = Grob(e), Unter = an ? "läuft" : "pausiert" } }
                .Dazu(l, new Knoepfe(new Feld { Z = an ? "pause" : "uhr", T = an ? "Stopp" : "Start", Haupt = true, Tipp = LayoutHilfe.Und(Host, StartStopp) }, new Feld { Z = "plus", T = "Runde", Tipp = an ? LayoutHilfe.Und(Host, Runde) : null },
                    new Feld { Z = "zurueck", T = "Auf null", Tipp = LayoutHilfe.Und(Host, AufNull) }, new Feld { Z = "weg", T = "Schließen", Tipp = Schliesse }));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "uhr", Wer = "Stoppuhr", Text = Grob(sw.Elapsed), Wert = sw.Elapsed.TotalSeconds % 60 / 60, Farbe = Ui.Orange };
    }

    /// <summary>Sprachmemo: Zeit, Pegel, speichern oder verwerfen.</summary>
    public sealed partial class VoiceMemoActivity
    {
        readonly List<double> pegel = new List<double>(); DateTime pegelAt;

        public override Seite Layout()
        {
            if ((DateTime.Now - pegelAt).TotalMilliseconds >= 150) { pegelAt = DateTime.Now; pegel.Add(Math.Round(Math.Min(1, audio.MicPeak * 2.5) * 100)); if (pegel.Count > 40) pegel.RemoveAt(0); }
            var t = DateTime.Now - started;
            return new Seite("memo", "Sprachmemo", "mikro") { Haupt = new Haupt { Z = "mikro", Text = Ui.Fmt(t), Unter = "nimmt auf" } }
                .Dazu(new Kurve { Werte = pegel.Count > 1 ? pegel.ToList() : new List<double> { 0, 0 }, Bis = "jetzt", Text = "Mikrofon" }, new Knoepfe(new Feld { Z = "haken", T = "Speichern", Haupt = true, Tipp = () => Stop(true) }, new Feld { Z = "weg", T = "Verwerfen", Tipp = () => Stop(false) }));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "mikro", Wer = "Sprachmemo", Text = Ui.Fmt(DateTime.Now - started), Farbe = Ui.Red };
    }
}
