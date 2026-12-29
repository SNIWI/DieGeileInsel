using System.Collections.Generic;

namespace DynamicIsland.Zelda
{
    /// <summary>Gemeinsame Zeichen aller Layouts, 24 × 24 groß und selbst gezeichnet. Aus der Vorschau übernommen (Linien: fill none, stroke currentColor).</summary>
    public static class Zeichen
    {
        public static readonly Dictionary<string, string> Linien = new Dictionary<string, string>
        {
            ["spulvor"] = "M5,5 L14,12 L5,19 Z M18,5 V19", ["spulrueck"] = "M19,5 L10,12 L19,19 Z M6,5 V19", ["spiel"] = "M7,4.5 L19,12 L7,19.5 Z",
            ["musik"] = "M9,18 V5 L19,3 V16 M9,18 A3,3 0 1 1 3,18 A3,3 0 0 1 9,18 M19,16 A3,3 0 1 1 13,16 A3,3 0 0 1 19,16",
            ["ton"] = "M4,9.5 H8 L13,5 V19 L8,14.5 H4 Z M16.5,9 Q18.5,12 16.5,15 M19,6.5 Q22.5,12 19,17.5",
            ["kopf"] = "M4,14 V12 A8,8 0 0 1 20,12 V14 M4,14 H7 V20 H5.5 A1.5,1.5 0 0 1 4,18.5 Z M20,14 H17 V20 H18.5 A1.5,1.5 0 0 0 20,18.5 Z",
            ["sonne"] = "M16,12 A4,4 0 1 1 8,12 A4,4 0 0 1 16,12 M12,2 V4.5 M12,19.5 V22 M2,12 H4.5 M19.5,12 H22 M5,5 L6.8,6.8 M17.2,17.2 L19,19 M5,19 L6.8,17.2 M17.2,6.8 L19,5",
            ["mond"] = "M14.5,4 A8.5,8.5 0 1 0 20.5,14.5 A7,7 0 0 1 14.5,4 Z",
            ["bett"] = "M3.5,5.5 V19 M3.5,16 H20.5 V19 M20.5,16 V13.5 A3,3 0 0 0 17.5,10.5 H11 V16 M9.3,12.2 A2,2 0 1 0 5.3,12.2 A2,2 0 1 0 9.3,12.2 Z",
            ["akku"] = "M3,8 H19 V16 H3 Z M21.5,10.5 V13.5 M6,11 V13 M9.5,11 V13 M13,11 V13",
            ["funk"] = "M7,7.5 L17,16.5 L12,21 V3 L17,7.5 L7,16.5",
            ["maus"] = "M12,3 A5.5,5.5 0 0 1 17.5,8.5 V15.5 A5.5,5.5 0 0 1 6.5,15.5 V8.5 A5.5,5.5 0 0 1 12,3 M12,7 V10",
            ["tasten"] = "M3,7 H21 V17 H3 Z M7,10.5 H7.1 M11,10.5 H11.1 M15,10.5 H15.1 M8,14 H16",
            ["chip"] = "M7,7 H17 V17 H7 Z M10,3.5 V7 M14,3.5 V7 M10,17 V20.5 M14,17 V20.5 M3.5,10 H7 M3.5,14 H7 M17,10 H20.5 M17,14 H20.5",
            ["laden"] = "M12,4 V15 M7.5,11 L12,15.5 L16.5,11 M5,20 H19",
            ["datei"] = "M6,3 H14 L18,7 V21 H6 Z M14,3 V7 H18",
            ["ordner"] = "M3,6 H9.5 L11.5,8.5 H21 V19 H3 Z",
            ["bild"] = "M3,5 H21 V19 H3 Z M3,16 L8.5,11 L13,15.5 L15.5,13 L21,17.5 M16.5,9 H16.6",
            ["text"] = "M5,6 H19 M5,10.5 H19 M5,15 H15 M5,19.5 H11",
            ["link"] = "M10,14 A4,4 0 0 0 15.7,14 L19,10.7 A4,4 0 0 0 13.3,5 L12,6.3 M14,10 A4,4 0 0 0 8.3,10 L5,13.3 A4,4 0 0 0 10.7,19 L12,17.7",
            ["farbe"] = "M12,3 Q18,10 18,14.5 A6,6 0 0 1 6,14.5 Q6,10 12,3 Z",
            ["kopieren"] = "M9,9 H20 V20 H9 Z M5,15 H4 V4 H15 V5",
            ["teilen"] = "M12,15 V4 M8,7.5 L12,3.5 L16,7.5 M6,11 H4.5 V20 H19.5 V11 H18",
            ["weg"] = "M6,6 L18,18 M18,6 L6,18",
            ["apps"] = "M4,4 H10 V10 H4 Z M14,4 H20 V10 H14 Z M4,14 H10 V20 H4 Z M14,14 H20 V20 H14 Z",
            ["welt"] = "M21,12 A9,9 0 1 1 3,12 A9,9 0 0 1 21,12 M3,12 H21 M12,3 Q7,12 12,21 M12,3 Q17,12 12,21",
            ["brief"] = "M3,6 H21 V18 H3 Z M3,7 L12,13.5 L21,7",
            ["rechner"] = "M5,3 H19 V21 H5 Z M8,7 H16 M8.5,12 H8.6 M12,12 H12.1 M15.5,12 H15.6 M8.5,16.5 H8.6 M12,16.5 H12.1 M15.5,16.5 H15.6",
            ["karte"] = "M3,6 L9,4 L15,6 L21,4 V18 L15,20 L9,18 L3,20 Z M9,4 V18 M15,6 V20",
            ["schloss"] = "M6,11 H18 V20 H6 Z M8.5,11 V8 A3.5,3.5 0 0 1 15.5,8 V11",
            ["stern"] = "M12,3 L14.6,9 L21,9.6 L16.2,13.9 L17.6,20.2 L12,16.9 L6.4,20.2 L7.8,13.9 L3,9.6 L9.4,9 Z",
            ["terminal"] = "M3,5 H21 V19 H3 Z M7,10 L10,12.5 L7,15 M12.5,15 H16.5",
            ["kalender"] = "M4,6 H20 V20 H4 Z M4,10.5 H20 M8.5,3.5 V7.5 M15.5,3.5 V7.5",
            ["uhr"] = "M20.5,12 A8.5,8.5 0 1 1 3.5,12 A8.5,8.5 0 0 1 20.5,12 M12,7 V12 L15.5,14",
            ["haken"] = "M20.5,12 A8.5,8.5 0 1 1 3.5,12 A8.5,8.5 0 0 1 20.5,12 M8,12.2 L11,15 L16,9.5",
            ["kreis"] = "M20.5,12 A8.5,8.5 0 1 1 3.5,12 A8.5,8.5 0 0 1 20.5,12",
            ["stift"] = "M4,20 L5,15.5 L16,4.5 L19.5,8 L8.5,19 Z M13.5,7 L17,10.5",
            ["sanduhr"] = "M6,3 H18 M6,21 H18 M7.5,3 V7 L12,12 L16.5,7 V3 M7.5,21 V17 L12,12 L16.5,17 V21",
            ["herz"] = "M12,20 Q3,14 3,8.5 A4.5,4.5 0 0 1 12,7 A4.5,4.5 0 0 1 21,8.5 Q21,14 12,20 Z",
            ["pause"] = "M8.5,5 V19 M15.5,5 V19",
            ["chat"] = "M4,5 H20 V16 H11 L7,20 V16 H4 Z",
            ["anruf"] = "M6,3.5 L9.5,4 L10.5,8.5 L8,10.5 Q10,14.5 13.5,16 L15.5,13.5 L20,14.5 L20.5,18 Q20.5,20.5 18,20.5 Q4,19.5 3.5,6 Q3.5,3.5 6,3.5 Z",
            ["mensch"] = "M16,8 A4,4 0 1 1 8,8 A4,4 0 0 1 16,8 M4.5,20.5 Q5,14.5 12,14.5 Q19,14.5 19.5,20.5",
            ["gruppe"] = "M12,8.5 A3.2,3.2 0 1 1 5.6,8.5 A3.2,3.2 0 0 1 12,8.5 M2.5,19 Q3,13.8 8.8,13.8 Q14.6,13.8 15.1,19 M15,5.5 A3.2,3.2 0 0 1 15.5,11.6 M17,14 Q21,14.8 21.5,19",
            ["mikro"] = "M12,3 A3,3 0 0 1 15,6 V11 A3,3 0 0 1 9,11 V6 A3,3 0 0 1 12,3 M5.5,11 A6.5,6.5 0 0 0 18.5,11 M12,17.5 V21",
            ["glocke"] = "M5,17 H19 Q17,15 17,10 A5,5 0 0 0 7,10 Q7,15 5,17 Z M10,20 H14",
            ["claude"] = "M12,3 V8 M12,16 V21 M3,12 H8 M16,12 H21 M5.6,5.6 L9.2,9.2 M14.8,14.8 L18.4,18.4 M5.6,18.4 L9.2,14.8 M14.8,9.2 L18.4,5.6",
            ["buero"] = "M4,20.5 V8 L12,3.5 L20,8 V20.5 Z M9.5,20.5 V15 H14.5 V20.5 M8.5,11 H8.6 M12,11 H12.1 M15.5,11 H15.6",
            ["funke"] = "M12,3 Q13,11 21,12 Q13,13 12,21 Q11,13 3,12 Q11,11 12,3 Z",
            ["zweig"] = "M8.5,5.5 A2.5,2.5 0 1 1 3.5,5.5 A2.5,2.5 0 0 1 8.5,5.5 M8.5,18.5 A2.5,2.5 0 1 1 3.5,18.5 A2.5,2.5 0 0 1 8.5,18.5 M20.5,8.5 A2.5,2.5 0 1 1 15.5,8.5 A2.5,2.5 0 0 1 20.5,8.5 M6,8 V16 M18,11 Q18,14.5 6,14.5",
            ["zahnrad"] = "M15,12 A3,3 0 1 1 9,12 A3,3 0 0 1 15,12 M12,3 V6 M12,18 V21 M3,12 H6 M18,12 H21 M5.6,5.6 L7.8,7.8 M16.2,16.2 L18.4,18.4 M5.6,18.4 L7.8,16.2 M16.2,7.8 L18.4,5.6 M18,12 A6,6 0 1 1 6,12 A6,6 0 0 1 18,12",
            ["plus"] = "M12,5 V19 M5,12 H19",
            ["mehr"] = "M5.5,12 H5.6 M12,12 H12.1 M18.4,12 H18.5",
            ["zurueck"] = "M14.5,5 L7.5,12 L14.5,19",
        };
        public static string Linie(string z) => Linien.TryGetValue(z ?? "", out var d) ? d : Linien["kreis"];

        // Wetter: gefüllte Zeichen in einer Farbe; Sonne und Mond je Spiel
        static readonly Dictionary<string, string> teile = new Dictionary<string, string>
        {
            ["sonne-totk"] = "<circle cx=\"12\" cy=\"12\" r=\"4.5\"/><circle cx=\"12.00\" cy=\"3.60\" r=\"1.55\"/><circle cx=\"17.94\" cy=\"6.06\" r=\"1.55\"/><circle cx=\"20.40\" cy=\"12.00\" r=\"1.55\"/><circle cx=\"17.94\" cy=\"17.94\" r=\"1.55\"/><circle cx=\"12.00\" cy=\"20.40\" r=\"1.55\"/><circle cx=\"6.06\" cy=\"17.94\" r=\"1.55\"/><circle cx=\"3.60\" cy=\"12.00\" r=\"1.55\"/><circle cx=\"6.06\" cy=\"6.06\" r=\"1.55\"/>",
            ["sonne-botw"] = "<circle cx=\"12\" cy=\"12\" r=\"4.7\"/><circle cx=\"12.00\" cy=\"3.40\" r=\"1.9\"/><circle cx=\"19.45\" cy=\"7.70\" r=\"1.9\"/><circle cx=\"19.45\" cy=\"16.30\" r=\"1.9\"/><circle cx=\"12.00\" cy=\"20.60\" r=\"1.9\"/><circle cx=\"4.55\" cy=\"16.30\" r=\"1.9\"/><circle cx=\"4.55\" cy=\"7.70\" r=\"1.9\"/>",
            ["sonne-tp"] = "<circle cx=\"12\" cy=\"12\" r=\"4.2\"/><path d=\"M12,.8 L13.4,6 L12,7 L10.6,6 Z M12,23.2 L13.4,18 L12,17 L10.6,18 Z M.8,12 L6,10.6 L7,12 L6,13.4 Z M23.2,12 L18,10.6 L17,12 L18,13.4 Z M4.6,4.6 L7.9,6.9 L6.9,7.9 Z M19.4,4.6 L16.1,6.9 L17.1,7.9 Z M4.6,19.4 L7.9,17.1 L6.9,16.1 Z M19.4,19.4 L16.1,17.1 L17.1,16.1 Z\"/>",
            ["mond-totk"] = "<path d=\"M14.6,3.6 A8.6,8.6 0 1 0 20.6,14.6 A7,7 0 0 1 14.6,3.6 Z\"/><circle cx=\"18.2\" cy=\"6.4\" r=\"1.4\"/>",
            ["mond-botw"] = "<path d=\"M14.6,3.4 A8.8,8.8 0 1 0 20.8,14.8 A7.2,7.2 0 0 1 14.6,3.4 Z\"/>",
            ["mond-tp"] = "<path d=\"M14.2,3 A9.2,9.2 0 1 0 21,15 C15.6,16.6 11.4,10 14.2,3 Z\"/><path d=\"M18.6,4 L19.4,6.4 L21.6,7.2 L19.4,8 L18.6,10.4 L17.8,8 L15.6,7.2 L17.8,6.4 Z\"/>",
            ["wolken"] = "<path transform=\"translate(6.2,-3.4) scale(.74)\" d=\"M6.2,18 C2.6,18 2.2,13.4 5.6,12.8 C5.6,9 10,7.8 11.9,10.4 C13.8,7.6 18.6,8.6 18.4,12.6 C22,12.9 21.8,18 18.3,18 Z\"/><path transform=\"translate(-1.6,3.6) scale(.92)\" d=\"M6.2,18 C2.6,18 2.2,13.4 5.6,12.8 C5.6,9 10,7.8 11.9,10.4 C13.8,7.6 18.6,8.6 18.4,12.6 C22,12.9 21.8,18 18.3,18 Z\"/>",
            ["tropfen"] = "<path d=\"M8,4.768 C9.104,7.343999999999999 10.76,8.632 10.76,10.472 A2.7600000000000002,2.7600000000000002 0 0 1 5.24,10.472 C5.24,8.632 6.896,7.343999999999999 8,4.768 Z\"/><path d=\"M15.4,8.620000000000001 C16.96,12.26 19.3,14.08 19.3,16.68 A3.9000000000000004,3.9000000000000004 0 0 1 11.5,16.68 C11.5,14.08 13.84,12.26 15.4,8.620000000000001 Z\"/>",
            ["schauer"] = "<path d=\"M8.6,6.32 C9.559999999999999,8.56 11,9.68 11,11.280000000000001 A2.4000000000000004,2.4000000000000004 0 0 1 6.199999999999999,11.280000000000001 C6.199999999999999,9.68 7.64,8.56 8.6,6.32 Z\"/><path d=\"M15.6,10.030000000000001 C16.74,12.690000000000001 18.45,14.02 18.45,15.92 A2.8499999999999996,2.8499999999999996 0 0 1 12.75,15.92 C12.75,14.02 14.459999999999999,12.690000000000001 15.6,10.030000000000001 Z\"/>",
            ["schnee"] = "<circle cx=\"12.00\" cy=\"4.40\" r=\"1.7\"/><circle cx=\"18.58\" cy=\"8.20\" r=\"1.7\"/><circle cx=\"18.58\" cy=\"15.80\" r=\"1.7\"/><circle cx=\"12.00\" cy=\"19.60\" r=\"1.7\"/><circle cx=\"5.42\" cy=\"15.80\" r=\"1.7\"/><circle cx=\"5.42\" cy=\"8.20\" r=\"1.7\"/><path d=\"M11.2,6 h1.6 v12 h-1.6 Z\"/><path transform=\"rotate(60 12 12)\" d=\"M11.2,6 h1.6 v12 h-1.6 Z\"/><path transform=\"rotate(120 12 12)\" d=\"M11.2,6 h1.6 v12 h-1.6 Z\"/>",
            ["blitz"] = "<path d=\"M14.6,1.8 L5,13.2 L10.6,13.2 L8.6,22.2 L19,9.8 L13,9.8 Z\"/>",
            ["nebel"] = "<rect x=\"3\" y=\"6\" width=\"13\" height=\"2.4\" rx=\"1.2\"/><rect x=\"7\" y=\"10.8\" width=\"14\" height=\"2.4\" rx=\"1.2\"/><rect x=\"3\" y=\"15.6\" width=\"15\" height=\"2.4\" rx=\"1.2\"/>",
        };
        const string Wolke = "M6.2,18 C2.6,18 2.2,13.4 5.6,12.8 C5.6,9 10,7.8 11.9,10.4 C13.8,7.6 18.6,8.6 18.4,12.6 C22,12.9 21.8,18 18.3,18 Z";
        /// <summary>Inneres eines Wetter-Symbols als SVG-Text (für Kn.Innen); stil = totk, botw oder tp. Die Lücke um die Wolke nimmt var(--luecke).</summary>
        public static string Wetter(string stil, int code, bool tag = true)
        {
            string licht = teile[(tag ? "sonne-" : "mond-") + stil];
            if (code <= 1) return licht;
            if (code == 2) return "<g transform=\"translate(6.6,-2.6) scale(.74)\">" + licht + "</g><path transform=\"translate(-1.4,4.4) scale(.94)\" stroke=\"var(--luecke,#000)\" stroke-width=\"2\" paint-order=\"stroke\" d=\"" + Wolke + "\"/>";
            if (code == 3) return teile["wolken"];
            if (code == 45 || code == 48) return teile["nebel"];
            if (code >= 95) return teile["blitz"];
            if (code >= 71 && code <= 77 || code == 85 || code == 86) return teile["schnee"];
            return teile[code == 61 || code == 63 || code == 65 ? "tropfen" : "schauer"];
        }
    }

    /// <summary>Die Welten der drei Spiele; A und B sind ihre zwei Leuchtfarben.</summary>
    public sealed class WeltFarben
    {
        public string Key, Name, A, B;
        WeltFarben(string k, string n, string a, string b) { Key = k; Name = n; A = a; B = b; }
        internal WeltFarben Mit(string a, string b) => new WeltFarben(Key, Name, a ?? A, b ?? B);
        public static readonly Dictionary<string, WeltFarben[]> Alle = new Dictionary<string, WeltFarben[]>
        {
            ["himmel"] = new[] { new WeltFarben("sky", "Sky Islands", "#6BFFCF", "#F0C766"), new WeltFarben("surface", "Hyrule", "#6BFFCF", "#FF4F6D"), new WeltFarben("depths", "The Depths", "#FFD98A", "#E0386A"), new WeltFarben("thunder", "Thunderhead Isles", "#8FE8FF", "#B7A6FF") },
            ["s-wild"] = new[] { new WeltFarben("stufen", "Stufentor", "#36B2FF", "#FF9540") },
            ["s-himmel"] = new[] { new WeltFarben("bogen", "Bogentor", "#4DF3A0", "#C9FFE2") },
            ["wild"] = new[] { new WeltFarben("hyrule", "Hyrule Field", "#4FC47E", "#FF9A3C"), new WeltFarben("gerudo", "Gerudo Desert", "#FFD040", "#45D6C4"), new WeltFarben("hebra", "Hebra", "#CBEBFF", "#6FB4FF"), new WeltFarben("eldin", "Eldin", "#FF5A3C", "#FFC23D"), new WeltFarben("zora", "Zora’s Domain", "#45C4FF", "#B49CFF"), new WeltFarben("faron", "Faron", "#8EE63C", "#FFE14D"), new WeltFarben("korok", "Korok Forest", "#70F0E0", "#E6C66A") },
            ["zwie"] = new[] { new WeltFarben("realm", "Twilight Realm", "#4BF0D4", "#FF8A4A"), new WeltFarben("faron", "Faron Woods", "#A8E06A", "#E9CB86"), new WeltFarben("snowpeak", "Snowpeak", "#9FE0FF", "#F0D9A0"), new WeltFarben("arbiter", "Arbiter’s Grounds", "#FFB55A", "#B99A6A"), new WeltFarben("hylia", "Lake Hylia", "#6FC8FF", "#F0D28A") },
        };
        /// <summary>Die gewählte Welt, sonst die erste.</summary>
        public static WeltFarben Von(string spiel, string welt) { var l = Alle[spiel]; foreach (var w in l) if (w.Key == welt) return w; return l[0]; }
    }
}
