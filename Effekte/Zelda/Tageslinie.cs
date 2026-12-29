using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland.Zelda
{
    /// <summary>Ein Termin auf der Tageslinie: Beginn und Dauer in Minuten.</summary>
    public readonly struct Gipfel { public readonly int Ab, Dauer; public Gipfel(int ab, int dauer) { Ab = ab; Dauer = Math.Max(15, dauer); } public int Bis => Ab + Dauer; public double Mitte => Ab + Dauer / 2.0; }

    /// <summary>
    /// Der Tag als weiche Bergkette (Serie „Zelda Pro“): Jeder Termin ist ein Gipfel, lange Termine sind breiter. Nur Rechnen, keine Zeichnung.
    /// </summary>
    public sealed class Tageslinie
    {
        public readonly IReadOnlyList<Gipfel> Alle; public readonly int Von, Bis;
        /// <summary>Der laufende oder nächste Termin, −1 = heute kommt nichts mehr.</summary>
        public readonly int Naechster;
        /// <summary>Ohne Termin, der noch kommt, gibt es keine Linie.</summary>
        public bool Da => Naechster >= 0;

        public Tageslinie(IEnumerable<Gipfel> termine, int jetzt)
        {
            var l = termine.OrderBy(q => q.Ab).ToList(); Alle = l; Naechster = l.FindIndex(q => q.Bis > jetzt);
            // Meist 7 bis 22 Uhr; frühe und späte Termine machen den Tag länger
            Von = Math.Max(0, Math.Min(7 * 60, Math.Min(jetzt, l.Count == 0 ? jetzt : l[0].Ab) - 30)); Bis = Math.Min(24 * 60, Math.Max(22 * 60, Math.Max(jetzt, l.Count == 0 ? jetzt : l.Max(q => q.Bis)) + 30));
        }

        /// <summary>Stelle im Tag, 0 = Anfang der Linie, 1 = Ende.</summary>
        public double Ort(double minute) => Math.Max(0, Math.Min(1, (minute - Von) / Math.Max(1.0, Bis - Von)));
        public double Minute(double ort) => Von + (Bis - Von) * ort;
        /// <summary>Höhe eines einzelnen Gipfels, 0 bis 1: steigt sanft an und fällt sanft ab.</summary>
        public static double Hoehe(Gipfel g, double minute) { double q = (minute - g.Mitte) / Math.Max(52, g.Dauer * .72); return Math.Exp(-q * q); }
        /// <summary>Höhe der ganzen Kette: Der nächste Termin ragt heraus, die anderen bleiben niedriger.</summary>
        public double Hoehe(double minute) { double h = 0; for (int i = 0; i < Alle.Count; i++) h = Math.Max(h, Hoehe(Alle[i], minute) * (i == Naechster ? 1 : i < Naechster ? .42 : .64)); return h; }
    }
}
