using System;

namespace DynamicIsland.Zelda
{
    /// <summary>Erfundene Werte für alles, was ein Layout anzeigen kann: Kacheln und Bilder in den Einstellungen und in der Einführung.</summary>
    public static class BeispielDaten
    {
        public static Daten Daten()
        {
            var d = new Daten
            {
                Jetzt = new DateTime(2026, 6, 18, 14, 32, 0), Zeit = "14:32", Datum = "Donnerstag, 18. Juni", Ort = "Musterstadt",
                HatAkku = true, Akku = 80,
                Wetter = new WetterDaten { Grad = 21, Gefuehlt = 22, Wind = 9, Feuchte = 48, Code = 0, Tag = true, Text = "Sonnig", Max = 24, Min = 13 },
                Nachricht = new HinweisDaten { Wer = "Mia", Text = "Bin in 10 Minuten da", App = "Nachricht", Z = "chat" },
                Laden = new HinweisDaten { Wer = "Lädt", Text = "80 %", Z = "akku", Wert = .8, Akku = true },
                Musik = new MusikDaten { Titel = "Nachtflug", Wer = "Die Lampions", Album = "Lichter der Stadt", Pos = .38, Zeit = "1:24", Laenge = "3:41", Spielt = true },
                Timer = new KartenWert { Wert = .62, Text = "4:12" },
                System = new KartenWert { Wert = .23, Text = "23 %" }
            };
            // Die erste Stunde ist gerade vorbei, die zweite ist jetzt
            foreach (var (h, c, g) in new[] { (13, 0, 20), (14, 0, 21), (15, 0, 23), (16, 2, 24), (17, 2, 23), (18, 0, 22), (19, 0, 20), (20, 2, 19), (21, 3, 17), (22, 61, 16), (23, 61, 15), (0, 3, 14), (1, 0, 13) })
                d.Stunden.Add(new StundeDaten { H = h, Code = c, Grad = g, Tag = h >= 6 && h < 22 });
            foreach (var (t, c, a, i) in new[] { ("Heute", 0, 24, 13), ("Fr", 2, 23, 14), ("Sa", 61, 19, 12), ("So", 3, 20, 11), ("Mo", 0, 25, 13), ("Di", 95, 22, 15) })
                d.Tage.Add(new TagDaten { Tag = t, Code = c, Max = a, Min = i });
            d.Termine.Add(new TerminDaten { H = 15, M = 0, Text = "Kaffee mit Mia" });
            d.Heute.AddRange(new[] { new Gipfel(9 * 60 + 30, 60), new Gipfel(15 * 60, 75), new Gipfel(19 * 60, 120) });
            foreach (var (t, z, s) in new[] { ("Notiz", "stift", "note"), ("Timer", "uhr", "timer"), ("Kopieren", "kopieren", "clipboard"), ("Wetter", "sonne", "weather"), ("Büro", "buero", "office"), ("Ton", "ton", "sound"), ("Kalender", "kalender", "calendar"), ("Mehr", "mehr", "apps") })
                d.Kacheln.Add(new Feld { T = t, Z = z, Geh = "s:" + s });
            return d;
        }
    }
}
