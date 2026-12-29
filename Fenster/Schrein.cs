using System;
using System.Collections.Specialized;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Die zwei Schreine: Ende, wenn Claude fertig ist, die Lichter von heute und der Gruß an die Kreise. Gezeichnet in Effekte/Zelda/Schrein.cs.
    public sealed partial class IslandWindow
    {
        /// <summary>Gerade ist ein Schrein an und sein Ende eingeschaltet.</summary>
        bool ShrineEndOn => LayoutOn && layoutLook.Style.Shrine && Settings.ShrineEnd;

        // ---------------- Lichter ----------------
        int? testDone;   // Vorschau: zählt nur zum Anschauen
        bool testWeather;   // Beispiel-Wetter statt des echten
        static string DayOf(DateTime d) => d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        /// <summary>Wie viele Aufgaben Claude heute geschafft hat. Um Mitternacht geht es von vorne los.</summary>
        int DoneToday => testDone ?? DoneOn(Settings, DateTime.Now);
        public static int DoneOn(Settings s, DateTime now) => s.DoneDay == DayOf(now) ? s.DoneCount : 0;
        public static void AddDone(Settings s, DateTime now) { s.DoneCount = DoneOn(s, now) + 1; s.DoneDay = DayOf(now); }
        void CountDone() { testDone = null; if (Demo) return; AddDone(Settings, DateTime.Now); Settings.Save(); }

        /// <summary>Das Licht vom Schrein-Ende ist gelandet: Die Kreise blitzen mit.</summary>
        void ShrineLanded() { foreach (var f in GameFaces) f.Flash(); }

        /// <summary>Test: shrine · &amp;done=3 so viele Lichter · &amp;end=0|1 Schrein-Ende aus oder an · &amp;weather=1 Beispiel-Wetter · &amp;show=0 nur einstellen.</summary>
        bool ShrineTest(string evt, NameValueCollection q)
        {
            if (evt != "shrine") return false;
            if (q["end"] != null) { Settings.ShrineEnd = q["end"] == "1"; ApplyGame(); }
            if (q["weather"] != null) { testWeather = q["weather"] == "1"; layoutSlow = DateTime.MinValue; }
            testDone = int.TryParse(q["done"], out int n) ? Math.Clamp(n, 0, 99) : DoneToday % 5 + 1;
            gamePreview = DateTime.Now.AddSeconds(10);
            if (tucked) SetTucked(false);
            if (q["show"] != "0") PreviewAlert("claude"); else if (LayoutOn) LayoutReload();
            return true;
        }
    }
}
