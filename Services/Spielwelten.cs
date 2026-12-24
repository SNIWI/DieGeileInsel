using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Eine Welt (bei Minecraft: ein Biom) innerhalb eines Spiel-Stils. Die erste Welt eines Stils ist sein normales Aussehen.</summary>
    public sealed class GameWorld
    {
        public string Key, Title;
        /// <summary>Eigene Farben („#RRGGBB“); null = die des Stils.</summary>
        public string A, B;
        /// <summary>Bei diesem Wetter kommt sie, wenn der Wechsel auf „Nach Wetter“ steht: storm, snow, rain, fog, night, evening, hot, cloud, clear.</summary>
        public string When = "";
    }

    /// <summary>
    /// Welten der Spiel-Stile: welche es gibt und welche gerade gilt (fest, jeden Tag eine andere, nach Wetter).
    /// Ohne Oberfläche; gezeichnet werden sie in Effekte/Welten/.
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
                new GameWorld { Key = "hyrule", Title = "Hyrule Field", When = "clear" },
                new GameWorld { Key = "gerudo", Title = "Gerudo Desert", A = "#5AD8FF", B = "#FFB13D", When = "hot" },
                new GameWorld { Key = "hebra", Title = "Hebra", A = "#5AD8FF", B = "#BFD9FF", When = "snow" },
                new GameWorld { Key = "eldin", Title = "Eldin", A = "#5AD8FF", B = "#FF5A2B", When = "night" },
                new GameWorld { Key = "zora", Title = "Zora’s Domain", A = "#5AD8FF", B = "#8FA8FF", When = "rain" },
                new GameWorld { Key = "faron", Title = "Faron", A = "#5AD8FF", B = "#A6E05A", When = "storm" },
                new GameWorld { Key = "korok", Title = "Korok Forest", A = "#8FF0C8", B = "#C9E86A", When = "fog" }
            },
            ["zwie"] = new[]
            {
                new GameWorld { Key = "realm", Title = "Twilight Realm", When = "evening night fog" },
                new GameWorld { Key = "faron", Title = "Faron Woods", A = "#A8E06A", B = "#E9CB86", When = "cloud" },
                new GameWorld { Key = "snowpeak", Title = "Snowpeak", A = "#9FE0FF", B = "#F0D9A0", When = "snow" },
                new GameWorld { Key = "arbiter", Title = "Arbiter’s Grounds", A = "#FFB55A", B = "#B99A6A", When = "hot" },
                new GameWorld { Key = "hylia", Title = "Lake Hylia", A = "#6FC8FF", B = "#F0D28A", When = "clear rain" }
            },
            ["ww"] = new[]
            {
                new GameWorld { Key = "sea", Title = "Great Sea", When = "clear" },
                new GameWorld { Key = "roost", Title = "Dragon Roost Island", A = "#FF8A4A", B = "#FFE36B", When = "hot" },
                new GameWorld { Key = "haven", Title = "Forest Haven", A = "#8BE06A", B = "#FFE9A0", When = "cloud" },
                new GameWorld { Key = "fortress", Title = "Forsaken Fortress", A = "#9AA8E8", B = "#FFC24A", When = "night storm rain" }
            },
            ["mc"] = new[]
            {
                new GameWorld { Key = "plains", Title = "Plains", When = "clear" },
                new GameWorld { Key = "desert", Title = "Desert", A = "#F6D97E", B = "#6FBF4B", When = "hot" },
                new GameWorld { Key = "snowy", Title = "Snowy Plains", A = "#DDF3FF", B = "#6FB2E8", When = "snow" },
                new GameWorld { Key = "cherry", Title = "Cherry Grove", A = "#FFB7DA", B = "#8BD35A", When = "cloud" },
                new GameWorld { Key = "mushroom", Title = "Mushroom Fields", A = "#FF6A5C", B = "#C7B1D6", When = "fog" },
                new GameWorld { Key = "ocean", Title = "Warm Ocean", A = "#4FD0FF", B = "#FF86B4", When = "rain" },
                new GameWorld { Key = "deepdark", Title = "Deep Dark", A = "#35E8E4", B = "#D7DDB8" },
                new GameWorld { Key = "nether", Title = "The Nether", A = "#FF8A3C", B = "#E0454F", When = "storm" },
                new GameWorld { Key = "end", Title = "The End", A = "#E0A8FF", B = "#EDF0A6", When = "night" }
            },
            ["oot"] = new[]
            {
                new GameWorld { Key = "field", Title = "Hyrule Field", When = "clear" },
                new GameWorld { Key = "kokiri", Title = "Kokiri Forest", A = "#9BE86A", B = "#F2CE6B", When = "cloud fog" },
                new GameWorld { Key = "death", Title = "Death Mountain", A = "#FF8A3C", B = "#F2CE6B", When = "hot" },
                new GameWorld { Key = "hylia", Title = "Lake Hylia", A = "#7FE4F2", B = "#F2CE6B", When = "rain" }
            },
            ["mm"] = new[]
            {
                new GameWorld { Key = "clock", Title = "Clock Town", When = "clear cloud" },
                new GameWorld { Key = "woodfall", Title = "Woodfall", A = "#A6E84A", B = "#C86AE0", When = "rain storm" },
                new GameWorld { Key = "snowhead", Title = "Snowhead", A = "#8FE0FF", B = "#B79CFF", When = "snow" },
                new GameWorld { Key = "bay", Title = "Great Bay", A = "#5AD8F0", B = "#FFB35A", When = "hot" },
                new GameWorld { Key = "ikana", Title = "Ikana Canyon", A = "#FFB25A", B = "#9A8CF0", When = "night fog" }
            },
            ["ss"] = new[]
            {
                new GameWorld { Key = "sky", Title = "The Sky", When = "clear" },
                new GameWorld { Key = "faron", Title = "Faron Woods", A = "#9BE86A", B = "#FFF0A8", When = "cloud rain" },
                new GameWorld { Key = "eldin", Title = "Eldin Volcano", A = "#FF7A3C", B = "#FFD36B", When = "evening" },
                new GameWorld { Key = "lanayru", Title = "Lanayru Desert", A = "#C08CFF", B = "#FFD27A", When = "hot" }
            },
            ["alttp"] = new[]
            {
                new GameWorld { Key = "light", Title = "Light World", When = "clear cloud" },
                new GameWorld { Key = "dark", Title = "Dark World", A = "#C77DFF", B = "#5FE08A", When = "night storm rain" }
            },
            ["la"] = new[]
            {
                new GameWorld { Key = "shores", Title = "Toronbo Shores", When = "clear hot" },
                new GameWorld { Key = "mabe", Title = "Mabe Village", A = "#FFE3A0", B = "#E08A4A", When = "evening cloud" },
                new GameWorld { Key = "forest", Title = "Mysterious Forest", A = "#B8F0DC", B = "#3FA08C", When = "night fog" }
            },
            ["minish"] = new[]
            {
                new GameWorld { Key = "woods", Title = "Minish Woods", When = "clear" },
                new GameWorld { Key = "town", Title = "Hyrule Town", A = "#FFC46B", B = "#FF7F6E", When = "cloud" },
                new GameWorld { Key = "crenel", Title = "Mount Crenel", A = "#F0C98A", B = "#8FE36A", When = "hot" },
                new GameWorld { Key = "clouds", Title = "Cloud Tops", A = "#CFEFFF", B = "#FFB7DA", When = "fog snow" }
            }
        };

        static readonly GameWorld[] none = new GameWorld[0];
        /// <summary>Welten eines Stils; leer, wenn er nur ein Aussehen hat.</summary>
        public static GameWorld[] Of(string style) => style != null && all.TryGetValue(style, out var w) ? w : none;
        public static GameWorld Find(string style, string key) => Of(style).FirstOrDefault(w => w.Key == key);

        /// <summary>„7 Welten“ oder „9 Biome“; one = Überschrift für eine davon.</summary>
        public static string Count(string style) => Of(style).Length + (style == "mc" ? " Biome" : " Welten");
        public static string One(string style) => style == "mc" ? "Biom" : "Welt";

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
            "mc" => "Bei Schnee kommt Snowy Plains, bei Hitze Desert, nachts The End.",
            "wild" => "Bei Schnee kommt Hebra, bei Regen Zora’s Domain, nachts Eldin.",
            "himmel" => "Bei Regen und Gewitter kommt Thunderhead Isles, nachts The Depths.",
            "zwie" => "Bei Schnee kommt Snowpeak, abends und nachts Twilight Realm.",
            "ww" => "Bei Sonne kommt Great Sea, nachts Forsaken Fortress.",
            "oot" => "Bei Regen kommt Lake Hylia, bei Hitze Death Mountain.",
            "mm" => "Bei Schnee kommt Snowhead, bei Regen Woodfall, nachts Ikana Canyon.",
            "ss" => "Bei Hitze kommt Lanayru Desert, abends Eldin Volcano.",
            "alttp" => "Bei Regen und nachts kommt Dark World.",
            "la" => "Abends kommt Mabe Village, nachts Mysterious Forest.",
            "minish" => "Bei Wolken kommt Hyrule Town, bei Hitze Mount Crenel.",
            _ => ""
        };
    }
}
