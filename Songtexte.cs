using System;
using System.Linq;
using System.Text;

namespace DynamicIsland
{
    /// <summary>
    /// Songtexte in der Island: die gerade gesungene Zeile im Player, auf der Startseite und (wenn gewünscht) in der Pille.
    /// Quelle ist LRCLIB (siehe LyricsService); für Spotify hat „Der Geile Player“ Vorrang, wenn er läuft.
    /// </summary>
    public partial class IslandWindow
    {
        public readonly LyricsService Lyrics = new LyricsService();

        /// <summary>Aktuelle Zeile zum Song (null = kein mitlaufender Text, "" = gerade Pause zwischen zwei Zeilen).</summary>
        public string LyricLine(string title, string artist, TimeSpan duration, TimeSpan position)
        {
            if (!Settings.Lyrics || Demo || string.IsNullOrWhiteSpace(title)) return null;
            var r = Lyrics.For(title, artist, duration);
            if (r == null || !r.HasSynced) return null;
            return r.LineAt(position, out _, out _);
        }

        /// <summary>Zeile zum Windows-Player (Spotify-App, Browser, VLC …).</summary>
        public string MediaLyric() => Media.HasSession ? LyricLine(Media.Title, Media.Artist, Media.Duration, Media.Position) : null;

        /// <summary>Test-Route: Beispielsong mit eigenem Songtext abspielen (ohne echte Musik), Player oder Startseite öffnen.</summary>
        void LyricsDemo(bool on, string open)
        {
            if (!on) { Media.StopFake(); Relayout(); return; }
            const string title = "Lichter über der Insel", artist = "Die Geile Insel";
            var lrc = new StringBuilder();
            string[] text =
            {
                // âLena:â / âBen:â / âBeide:â kennzeichnen die SÃ¤nger â der groÃe Player stellt sie links, rechts und in der Mitte dar
                "Lena: Die Stadt schläft, nur die Insel wacht",
                "Ein kleiner Lichtpunkt mitten in der Nacht",
                "Ben: Sie zeigt mir leise, was gerade läuft",
                "Und welche Zeile man jetzt am besten singt",
                "",
                "Beide: Lichter über der Insel",
                "Lena: Jede Zeile kommt genau im Takt",
                "(genau im Takt)",
                "Beide: Lichter über der Insel",
                "Ben: Bis der letzte Ton verklingt",
            };
            for (int round = 0; round < 6; round++)
                for (int i = 0; i < text.Length; i++)
                {
                    var t = TimeSpan.FromSeconds(1 + round * 30 + i * 2.9);
                    lrc.Append($"[{(int)t.TotalMinutes:00}:{t.Seconds:00}.{t.Milliseconds / 10:00}] {text[i]}\n");
                }
            Lyrics.Put(title, artist, lrc.ToString());
            Media.StartFake(title, artist, TimeSpan.FromMinutes(3));
            SyncMedia();
            if (open == "home") OpenPage("dashboard");
            else if (open != "none") ShowPlayer();
            Relayout();
        }
    }
}
