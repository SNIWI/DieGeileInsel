using System;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Ein Stil mit zwei Leuchtfarben. Die Spiel-Layouts und ihre Kostüme gibt es nur unter Windows, hier bleibt die Tabelle leer.</summary>
    public sealed class GameStyle
    {
        public string Key, Title, Text, A, B;
        public (string Key, string Name)[] Costumes = Array.Empty<(string, string)>();
    }

    public sealed class GameWorld { public string Key, Title, A, B; }

    public static class GameWorlds
    {
        public static GameWorld[] Of(string style) => Array.Empty<GameWorld>();
        public static GameWorld Find(string style, string world) => null;
    }

    public static class GameStyles
    {
        public static readonly GameStyle[] All = Array.Empty<GameStyle>();
        public static readonly GameStyle[] Wardrobe = All;
        public static GameStyle Find(string key) => null;
        public static bool OwnsDeco(DayTheme today) => false;
        public static GameStyle StyleOfCostume(string costume) => null;
        public static string CostumeName(string costume) => "";
    }

    /// <summary>Aussehen eines Spiel-Layouts; auf dieser Plattform nie gesetzt.</summary>
    public sealed class GameLook
    {
        public GameStyle Style;
        public bool Dark;
        public GameWorld World;
        public GameLook(GameStyle style, bool dark, GameWorld world = null) { Style = style; Dark = dark; World = world; }
    }
}
