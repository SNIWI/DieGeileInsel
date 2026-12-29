using System;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Ein Spiel: sein Name, seine zwei Leuchtfarben und die Katzenkostüme daraus.</summary>
    public sealed class GameStyle
    {
        public string Key, Title, Text;
        /// <summary>Die zwei Leuchtfarben („#RRGGBB“).</summary>
        public string A, B;
        public (string Key, string Name)[] Costumes = new (string, string)[0];
        /// <summary>Gibt es das Layout auch in der ruhigen Serie „Zelda Pro“?</summary>
        public bool Pro;
        /// <summary>Schrein: Die Insel ist selbst das Bauwerk, ohne Karte und ohne Welten (Effekte/Zelda/Schrein.cs).</summary>
        public bool Shrine => Key != null && Key.StartsWith("s-");
        public bool Zelda => Key is "himmel" or "wild" or "zwie" or "ww" or "oot" or "mm" or "ss" or "alttp" or "la" or "minish";
    }

    /// <summary>
    /// Die Zelda-Layouts der Island und die Kostüme aus allen Spielen, ohne Oberfläche.
    /// Gezeichnet werden die Layouts in Effekte/Zelda/, die Kostüme in Activities/Kostueme.cs.
    /// </summary>
    public static class GameStyles
    {
        /// <summary>Layouts zur Auswahl.</summary>
        public static readonly GameStyle[] All =
        {
            new GameStyle { Key = "wild", Pro = true, Title = "Breath of the Wild", Text = "Steintafel mit leuchtenden Linien. Bei Hinweisen wird Orange zu Blau.", A = "#5AD8FF", B = "#FF9A3C", Costumes = new[] { ("waechter", "Guardian"), ("wander", "Champion"), ("wald", "Korok"), ("reise", "Hylian Hood") } },
            new GameStyle { Key = "himmel", Pro = true, Title = "Tears of the Kingdom", Text = "Purah Pad mit runder Karte, Wetter-Kapsel und Energiezellen", A = "#6BFFCF", B = "#F0C766", Costumes = new[] { ("priester", "Zonai"), ("stein", "Construct"), ("himmel", "Link") } },
            new GameStyle { Key = "zwie", Pro = true, Title = "Twilight Princess", Text = "Goldranken, Herzen und ein Himmelsbogen. Bei Hinweisen zerfällt die Island in Quadrate.", A = "#4BF0D4", B = "#FF8A4A", Costumes = new[] { ("wolf", "Wolf Link"), ("schatten", "Midna"), ("daemmer", "Link") } },
            new GameStyle { Key = "s-wild", Title = "Stufentor · Breath of the Wild", Text = "Schrein aus schwarzem Stein mit blauem Licht. Vor jedem Wechsel fällt ein Gitter aus Licht", A = "#36B2FF", B = "#FF9540" },
            new GameStyle { Key = "s-himmel", Title = "Bogentor · Tears of the Kingdom", Text = "Schrein aus grauem Stein mit grünem Licht. Zwei Steinhälften schließen und öffnen sich", A = "#4DF3A0", B = "#C9FFE2" }
        };

        /// <summary>Alle Spiele, aus denen es Katzenkostüme gibt. Eigene Layouts hatten die übrigen nur in Version 2.7.</summary>
        public static readonly GameStyle[] Wardrobe = All.Where(g => g.Costumes.Length > 0).Concat(new[]
        {
            new GameStyle { Key = "hk", Title = "Hollow Knight", A = "#D6E6FF", B = "#6F8CFF", Costumes = new[] { ("lumafly", "Lumafly") } },
            new GameStyle { Key = "p5", Title = "Persona 5", A = "#FF2F42", B = "#FFFFFF", Costumes = new[] { ("phantom", "Phantom Thief") } },
            new GameStyle { Key = "okami", Title = "Ōkami", A = "#FF93B8", B = "#F2E2BC", Costumes = new[] { ("pinsel", "Celestial Brush") } },
            new GameStyle { Key = "journey", Title = "Journey", A = "#FFC65C", B = "#F0573E", Costumes = new[] { ("traveler", "Traveler") } },
            new GameStyle { Key = "splat", Title = "Splatoon", A = "#D8FF2E", B = "#9B5CFF", Costumes = new[] { ("roller", "Splat Roller") } },
            new GameStyle { Key = "mc", Title = "Minecraft", A = "#86E04A", B = "#D8935A", Costumes = new[] { ("miner", "Miner") } },
            new GameStyle { Key = "ww", Title = "The Wind Waker", A = "#35A7FF", B = "#FFE36B", Costumes = new[] { ("windwaker", "Wind Waker") } },
            new GameStyle { Key = "cup", Title = "Cuphead", A = "#F8E9C2", B = "#F2553D", Costumes = new[] { ("inkwell", "Inkwell") } },
            new GameStyle { Key = "cyber", Title = "Cyberpunk 2077", A = "#FCEE0A", B = "#22E3FF", Costumes = new[] { ("netrunner", "Netrunner") } },
            new GameStyle { Key = "fallout", Title = "Fallout", A = "#3DFF7C", B = "#C4FFD6", Costumes = new[] { ("wasteland", "Wastelander") } },
            new GameStyle { Key = "celeste", Title = "Celeste", A = "#FF5C93", B = "#A5E8FF", Costumes = new[] { ("strawberry", "Strawberry") } },
            new GameStyle { Key = "hades", Title = "Hades", A = "#FF6A2B", B = "#C27BFF", Costumes = new[] { ("underworld", "Underworld") } },
            new GameStyle { Key = "mv", Title = "Monument Valley", A = "#FF8F80", B = "#5AD1C4", Costumes = new[] { ("geometry", "Sacred Geometry") } },
            new GameStyle { Key = "ac", Title = "Animal Crossing", A = "#FFF1CF", B = "#7FDB8E", Costumes = new[] { ("resident", "Resident") } },
            new GameStyle { Key = "oot", Title = "Ocarina of Time", A = "#6FA8FF", B = "#F2CE6B", Costumes = new[] { ("sheik", "Sheik") } },
            new GameStyle { Key = "mm", Title = "Majora’s Mask", A = "#FF8A2B", B = "#B565FF", Costumes = new[] { ("skullkid", "Skull Kid") } },
            new GameStyle { Key = "ss", Title = "Skyward Sword", A = "#FF5F63", B = "#8FD8FF", Costumes = new[] { ("loftwing", "Loftwing") } },
            new GameStyle { Key = "alttp", Title = "A Link to the Past", A = "#5FE08A", B = "#C77DFF", Costumes = new[] { ("bunny", "Bunny Link") } },
            new GameStyle { Key = "la", Title = "Link’s Awakening", A = "#DDF08C", B = "#74B23C", Costumes = new[] { ("marin", "Marin") } },
            new GameStyle { Key = "minish", Title = "The Minish Cap", A = "#8FE36A", B = "#FF6F5E", Costumes = new[] { ("ezlo", "Ezlo") } }
        }).ToArray();

        public static GameStyle Find(string key) => string.IsNullOrEmpty(key) ? null : All.FirstOrDefault(g => g.Key == key);

        // ---------------- Vorrang ----------------
        static readonly string[] plainSeasons = { "winter", "spring", "summer", "autumn" };

        /// <summary>
        /// Hat das Zelda-Layout die Umgebung der Island für sich? Feste und eigene Tage gehen vor (auch Silvester und Halloween),
        /// gegen eine normale Jahreszeit gewinnt das Layout: Es bringt Schnee, Blätter und Funken selbst mit.
        /// </summary>
        public static bool OwnsDeco(DayTheme today) => today == null || plainSeasons.Contains(today.Key);

        /// <summary>Aus welchem Spiel das Kostüm kommt; null = leer oder unbekannt.</summary>
        public static GameStyle StyleOfCostume(string costume) => string.IsNullOrEmpty(costume) ? null : Wardrobe.FirstOrDefault(g => g.Costumes.Any(c => c.Key == costume));
        /// <summary>„Wolf Link“, leer bei einem unbekannten Kostüm.</summary>
        public static string CostumeName(string costume) => StyleOfCostume(costume)?.Costumes.First(c => c.Key == costume).Name ?? "";

        // ---------------- Wie viel sich bewegt ----------------
        public static readonly string[] Amounts = { "dezent", "normal", "viel" };
        /// <summary>So viele Minuten ist Ruhe, dann bewegt sich 20 Sekunden lang etwas.</summary>
        public static int RestMinutes(string amount) => amount switch { "viel" => 2, "normal" => 5, _ => 10 };
        /// <summary>So viele Sekunden bewegt sich der Schmuck einer offenen Seite noch, wenn niemand die Maus rührt.</summary>
        public static int OpenSeconds(string amount) => amount switch { "viel" => 30, "normal" => 14, _ => 7 };
        /// <summary>Menge umgestellt: Die geplante nächste Bewegung kommt höchstens eine neue Pause später, nicht erst nach der alten.</summary>
        public static DateTime NextMove(DateTime planned, DateTime now, string amount)
        {
            var soon = now.AddMinutes(RestMinutes(amount));
            return planned < soon ? planned : soon;
        }
    }
}
