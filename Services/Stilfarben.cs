using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Farben eines Spiels für die gewohnte Island („Nur Farben“), alle als „#RRGGBB“: dunkler Verlauf, Karten, Rand und die zwei Leuchtfarben.</summary>
    public sealed class PlainPalette
    {
        /// <summary>„wild“ oder mit Welt „wild:gerudo“.</summary>
        public string Key, Style, Title;
        public string Ground, Ground2, Card, CardHover, Rim, A, B;
    }

    /// <summary>
    /// Was die gewohnte Island von einem Spiel übernimmt, ohne ihr Aussehen zu ändern: seine Farben, seine Animationen und der passende Kratzbaum.
    /// Ohne Oberfläche; angewendet in Fenster/Stilfarben.cs, der Kratzbaum in Activities/Kratzbaum.cs.
    /// </summary>
    public static class PlainStyles
    {
        /// <summary>Grundfarben der drei Spiele. Der Verlauf bleibt so dunkel, dass jeder Text auf allen Seiten lesbar ist.</summary>
        static readonly PlainPalette[] own =
        {
            new PlainPalette { Key = "wild", Ground = "#0B151C", Ground2 = "#143242", Card = "#1B3442", CardHover = "#24485A", Rim = "#4F7C92", A = "#5AD8FF", B = "#FF9A3C" },
            new PlainPalette { Key = "himmel", Ground = "#07130F", Ground2 = "#123A2A", Card = "#153A2D", CardHover = "#1D503E", Rim = "#8A6B30", A = "#6BFFCF", B = "#F0C766" },
            new PlainPalette { Key = "zwie", Ground = "#15100A", Ground2 = "#382A14", Card = "#362A17", CardHover = "#4C3B20", Rim = "#8B6C36", A = "#FFD98A", B = "#4BF0D4" },
            new PlainPalette { Key = "s-wild", Ground = "#05080B", Ground2 = "#0C2236", Card = "#10283C", CardHover = "#173A55", Rim = "#3F5A6E", A = "#36B2FF", B = "#FF9540" },
            new PlainPalette { Key = "s-himmel", Ground = "#121614", Ground2 = "#2C3330", Card = "#2F3834", CardHover = "#3F4A45", Rim = "#8A948E", A = "#4DF3A0", B = "#C9FFE2" }
        };
        static readonly Dictionary<string, PlainPalette> made = new Dictionary<string, PlainPalette>();

        /// <summary>„wild“ → Grundfarben, „wild:gerudo“ → Farben dieser Welt; Unbekanntes und leer → null (schwarze Island).</summary>
        public static PlainPalette Of(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            lock (made)
            {
                if (made.TryGetValue(key, out var had)) return had;
                var part = key.Split(':');
                var style = GameStyles.Find(part[0]);
                var root = own.FirstOrDefault(p => p.Key == part[0]);
                if (style == null || root == null || part.Length > 2) return null;
                if (part.Length == 1) { root.Style = style.Key; root.Title = style.Title; return made[key] = root; }
                var world = GameWorlds.Find(style.Key, part[1]);
                return world == null ? null : made[key] = Derive(key, style, world, root);
            }
        }

        /// <summary>Farben einer Welt: ihre Hauptfarbe, so weit abgedunkelt wie bei den Grundfarben. Das Gold am Rand gehört zum Spiel und bleibt.</summary>
        static PlainPalette Derive(string key, GameStyle style, GameWorld world, PlainPalette root)
        {
            string a = world.A ?? root.A, b = world.B ?? root.B;
            // In Twilight Princess ist die Hauptfarbe das Gold, die Welt färbt die zweite. Die Sky Islands sind golden, die Depths dunkelrot, sonst wären sie kaum zu unterscheiden
            string lead = key switch { "himmel:sky" => root.B, "himmel:depths" => b, _ => style.Key == "zwie" ? world.A ?? root.B : a };
            return new PlainPalette
            {
                Key = key, Style = style.Key, Title = world.Title,
                Ground = Dark(lead, 0.0065), Ground2 = Dark(lead, 0.0245), Card = Dark(lead, 0.031), CardHover = Dark(lead, 0.06),
                Rim = style.Key == "wild" ? Dark(lead, 0.18) : root.Rim,
                A = style.Key == "zwie" ? root.A : a, B = style.Key == "zwie" ? lead : b
            };
        }

        /// <summary>Alle Möglichkeiten eines Spiels: erst die Grundfarben, dann seine Welten.</summary>
        public static string[] KeysOf(string style) => GameStyles.Find(style) == null ? new string[0] : new[] { style }.Concat(GameWorlds.Of(style).Select(w => style + ":" + w.Key)).ToArray();

        // ---------------- Animationen und Kratzbaum ----------------
        /// <summary>Spiel, dessen Animationen auf der gewohnten Island laufen; null = ihre eigenen.</summary>
        public static string AnimsOf(string key) => GameStyles.Find(key)?.Key;

        public const string Match = "match", Wood = "wood";
        /// <summary>
        /// Welcher Kratzbaum passt: im Layout der des Spiels, mit „Nur Farben“ der gewohnte in diesen Farben, sonst Holz.
        /// Ergebnis: „“ = Holz, „wild“ = Baum des Spiels, „color:wild:gerudo“ = umgefärbt.
        /// </summary>
        public static string TreeOf(string wish, string layout, string colors) =>
            wish == Wood ? "" : GameStyles.Find(layout) != null ? layout : Of(colors) != null ? "color:" + colors : "";

        // ---------------- Farben rechnen ----------------
        static double Lin(double v) => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        static double Gam(double v) => v <= 0.0031308 ? v * 12.92 : 1.055 * Math.Pow(v, 1 / 2.4) - 0.055;
        static double[] Read(string hex) => new[] { 1, 3, 5 }.Select(i => Lin(Convert.ToInt32(hex.Substring(i, 2), 16) / 255.0)).ToArray();
        /// <summary>Helligkeit nach WCAG, 0 bis 1.</summary>
        public static double Luminance(string hex) { var c = Read(hex); return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]; }
        /// <summary>Kontrast zweier Farben, 1 bis 21.</summary>
        public static double Contrast(string x, string y) { double a = Luminance(x), b = Luminance(y); return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05); }

        /// <summary>Dieselbe Farbe mit dieser Helligkeit. Ein wenig Grau kommt dazu, sonst wirken dunkle Töne grell.</summary>
        static string Dark(string hex, double light)
        {
            var c = Read(hex);
            double grey = 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2];
            for (int i = 0; i < 3; i++) c[i] = (c[i] * 0.86 + grey * 0.14) * light / Math.Max(grey, 1e-6);
            for (int i = 0; i < 3; i++) c[i] = Math.Min(1, c[i]);
            return "#" + string.Concat(c.Select(v => ((int)Math.Round(Gam(v) * 255)).ToString("X2")));
        }
    }
}
