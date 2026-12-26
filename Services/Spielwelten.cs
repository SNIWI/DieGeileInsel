using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Eine Welt innerhalb eines Zelda-Layouts. Die erste ist sein normales Aussehen.</summary>
    public sealed class GameWorld
    {
        public string Key, Title;
        /// <summary>Eigene Farben („#RRGGBB“); null = die des Stils.</summary>
        public string A, B;
        /// <summary>Bei diesem Wetter kommt sie, wenn der Wechsel auf „Nach Wetter“ steht: storm, snow, rain, fog, night, evening, hot, cloud, clear.</summary>
        public string When = "";
    }

    /// <summary>
    /// Welten der Zelda-Layouts: welche es gibt und welche gerade gilt (fest, jeden Tag eine andere, nach Wetter).
    /// Ohne Oberfläche; gezeichnet werden sie in Effekte/Zelda/.
    /// </summary>
    public static class GameWorlds
    {
        static readonly Dictionary<string, GameWorld[]> all = new Dictionary<string, GameWorld[]>
        {
            ["himmel"] = new[]
            {
                new GameWorld { Key = "sky", Title = "Sky Islands", When = "clear" },
                new GameWorld { Key = "surface", Title = "Hyrule", A = "#6BFFCF", B = "#FF4F6D", When = "cloud" },
                new GameWorld { Key = "depths", Title = "The Depths", A = "#FFD98A", B = "#E0386A", When = "night" },
                new GameWorld { Key = "thunder", Title = "Thunderhead Isles", A = "#8FE8FF", B = "#B7A6FF", When = "storm rain" }
            },
            ["wild"] = new[]
            {
                new GameWorld { Key = "hyrule", Title = "Hyrule Field", A = "#4FC47E", B = "#FF9A3C", When = "clear" },
                new GameWorld { Key = "gerudo", Title = "Gerudo Desert", A = "#FFD040", B = "#45D6C4", When = "hot" },
                new GameWorld { Key = "hebra", Title = "Hebra", A = "#CBEBFF", B = "#6FB4FF", When = "snow" },
                new GameWorld { Key = "eldin", Title = "Eldin", A = "#FF5A3C", B = "#FFC23D", When = "night" },
                new GameWorld { Key = "zora", Title = "Zora’s Domain", A = "#45C4FF", B = "#B49CFF", When = "rain" },
                new GameWorld { Key = "faron", Title = "Faron", A = "#8EE63C", B = "#FFE14D", When = "storm" },
                new GameWorld { Key = "korok", Title = "Korok Forest", A = "#70F0E0", B = "#E6C66A", When = "fog" }
            },
            ["zwie"] = new[]
            {
                new GameWorld { Key = "realm", Title = "Twilight Realm", When = "evening night fog" },
                new GameWorld { Key = "faron", Title = "Faron Woods", A = "#A8E06A", B = "#E9CB86", When = "cloud" },
                new GameWorld { Key = "snowpeak", Title = "Snowpeak", A = "#9FE0FF", B = "#F0D9A0", When = "snow" },
                new GameWorld { Key = "arbiter", Title = "Arbiter’s Grounds", A = "#FFB55A", B = "#B99A6A", When = "hot" },
                new GameWorld { Key = "hylia", Title = "Lake Hylia", A = "#6FC8FF", B = "#F0D28A", When = "clear rain" }
            }
        };

        static readonly GameWorld[] none = new GameWorld[0];
        /// <summary>Welten eines Stils; leer, wenn er nur ein Aussehen hat.</summary>
        public static GameWorld[] Of(string style) => style != null && all.TryGetValue(style, out var w) ? w : none;
        public static GameWorld Find(string style, string key) => Of(style).FirstOrDefault(w => w.Key == key);

        /// <summary>„7 Welten“.</summary>
        public static string Count(string style) => Of(style).Length + " Welten";

        // ---------------- Wechsel ----------------
        public static readonly string[] Changes = { "fest", "tag", "wetter" };

        /// <summary>
        /// Welche Welt gilt? wish = ausgesuchte Welt, change = „fest“, „tag“ oder „wetter“, moods = Stimmungen des Wetters (Moods), die wichtigste zuerst.
        /// Passt nichts, bleibt es bei der ausgesuchten. null = der Stil hat keine Welten.
        /// </summary>
        public static GameWorld Pick(string style, string wish, string change, DateTime day, string[] moods)
        {
            var w = Of(style);
            if (w.Length == 0) return null;
            var mine = Find(style, wish) ?? w[0];
            if (change == "tag") return w[(int)((day.Date - new DateTime(2024, 1, 1)).Days % w.Length + w.Length) % w.Length];
            if (change != "wetter" || moods == null) return mine;
            foreach (var m in moods)
                if (w.FirstOrDefault(x => x.When.Split(' ').Contains(m)) is { } hit) return hit;
            return mine;
        }

        /// <summary>Stimmungen aus Wettercode (WMO), Temperatur und Tageszeit. Erst Niederschlag, dann Nacht und Abend, dann Hitze und Wolken.</summary>
        public static string[] Moods(int code, double temp, bool day, int hour)
        {
            var o = new List<string>();
            if (code >= 95) { o.Add("storm"); o.Add("rain"); }
            else if (code >= 71 && code <= 77 || code == 85 || code == 86) o.Add("snow");
            else if (code >= 51) o.Add("rain");
            else if (code == 45 || code == 48) o.Add("fog");
            // Abend: ab 18 Uhr, solange es hell ist, und im Winter von der Dämmerung bis 20 Uhr (hat ein Stil keine Abendwelt, gilt dann schon die Nacht)
            if (day ? hour >= 18 : hour >= 15 && hour < 20) o.Add("evening");
            if (!day) o.Add("night");
            if (day && temp >= 27 && code < 51) o.Add("hot");
            o.Add(code >= 3 ? "cloud" : "clear");
            return o.ToArray();
        }

        /// <summary>Erklärung unter „Nach Wetter“.</summary>
        public static string Hint(string style) => style switch
        {
            "wild" => "Bei Schnee kommt Hebra, bei Regen Zora’s Domain, nachts Eldin.",
            "himmel" => "Bei Regen und Gewitter kommt Thunderhead Isles, nachts The Depths.",
            "zwie" => "Bei Schnee kommt Snowpeak, abends und nachts Twilight Realm.",
            _ => ""
        };
    }
}
