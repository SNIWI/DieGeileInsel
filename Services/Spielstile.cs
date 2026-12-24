using System;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Ein Spiel-Stil: zwei Leuchtfarben, eigene Schriftzeichen und Katzenkostüme.</summary>
    public sealed class GameStyle
    {
        public string Key, Title, Short, Text;
        /// <summary>Die beiden Farben des Stils („#RRGGBB“). A leuchtet, B ist Rand und Herzen.</summary>
        public string A, B;
        /// <summary>Kostüme: Schlüssel und Name.</summary>
        public (string Key, string Name)[] Costumes;
        /// <summary>Schriftzeichen auf einem Feld von 10 × 10, als Linien. Selbst entworfen, keine Zeichen aus einem Spiel.</summary>
        public string[] Glyphs;
        /// <summary>Womit der Akku gezählt wird („Akku als Herzen“).</summary>
        public string Battery = "Herzen";
        /// <summary>Gehört zu „The Legend of Zelda“ (eigene Gruppe in den Einstellungen).</summary>
        public bool Zelda => Key is "himmel" or "wild" or "zwie" or "ww" or "oot" or "mm" or "ss" or "alttp" or "la" or "minish";
    }

    /// <summary>
    /// Spiel-Stile für Island, Kreise, Hinweise, Seiten und Katzen: Namen, Farben, Zeichen und die Regeln, wer Vorrang hat.
    /// Ohne Oberfläche; gezeichnet wird in Effekte/SpielZeichnung.cs (Zelda), Effekte/Spiele/ und Activities/Kostueme.cs.
    /// </summary>
    public static class GameStyles
    {
        public static readonly GameStyle[] All =
        {
            new GameStyle
            {
                Key = "himmel", Title = "Tears of the Kingdom", Short = "TotK", Text = "Schwebender Fels, Goldrand und grünes Licht", A = "#6BFFCF", B = "#F0C766",
                Costumes = new[] { ("priester", "Zonai"), ("stein", "Construct"), ("himmel", "Link") },
                Glyphs = new[]
                {
                    "M 5,5 C 5,3.6 7.2,3.8 7,5.6 C 6.8,8 3,8 2.6,5.4 C 2.2,2 6,1 8.6,2.6", "M 7.6,1.4 C 2,1.4 1,8.6 7.6,8.6 M 6.6,5 L 6.62,5",
                    "M 1.4,7.4 C 1.4,3 5,3 5,6 C 5,9 8.6,9 8.6,4.6 M 5,1.4 L 5.02,1.4", "M 5,1.2 C 8.4,4.6 8,8.8 5,8.8 C 2,8.8 1.6,4.6 5,1.2 M 5,5.4 L 5,6.8",
                    "M 1.4,3 C 3,1 4,5 5.4,3 C 6.8,1 7.4,4.4 8.8,2.6 M 1.4,7.4 C 3,5.4 4,9.4 5.4,7.4 C 6.8,5.4 7.4,8.8 8.8,7",
                    "M 5,1.2 L 5,4.2 M 5,4.2 A 2.4,2.4 0 1 1 4.9,4.2 M 1.6,1.8 C 2.4,3.4 3,3.8 3.4,4.4 M 8.4,1.8 C 7.6,3.4 7,3.8 6.6,4.4"
                }
            },
            new GameStyle
            {
                Key = "wild", Title = "Breath of the Wild", Short = "BotW", Text = "Gras im Wind, ein orangefarbener Rand wird bei Hinweisen blau", A = "#5AD8FF", B = "#FF9A3C",
                Costumes = new[] { ("waechter", "Guardian"), ("wander", "Champion"), ("wald", "Korok"), ("reise", "Hylian Hood") },
                Glyphs = new[]
                {
                    "M 2,2 H 8 V 5 H 5 V 8 H 2 Z", "M 2,8 V 2 H 8 M 5,5 H 8 V 8 H 5 Z", "M 5,1.6 L 8.4,5 L 5,8.4 L 1.6,5 Z M 5,5 L 5.02,5",
                    "M 2,2 V 8 M 8,2 V 8 M 2,5 H 8 M 5,2 L 5.02,2 M 5,8 L 5.02,8", "M 2,2 H 8 M 5,2 V 8 M 2,8 H 3.4 M 6.6,8 H 8 M 2,5 L 2.02,5 M 8,5 L 8.02,5",
                    "M 8,2 H 2 V 8 H 8 V 5 H 5"
                }
            },
            new GameStyle
            {
                Key = "zwie", Title = "Twilight Princess", Short = "TP", Text = "Goldene Ranken, bei Hinweisen zerfällt die Island kurz in Quadrate", A = "#4BF0D4", B = "#FF8A4A",
                Costumes = new[] { ("wolf", "Wolf Link"), ("schatten", "Midna"), ("daemmer", "Link") },
                Glyphs = new[]
                {
                    "M 2,9 V 5 L 5,2 L 8,5 V 9 M 5,5.6 V 9", "M 1.6,2 H 5.6 L 8.4,4.8 V 9 M 1.6,5 H 3.6 L 5.6,7 V 9",
                    "M 5,1 V 3.4 M 5,6.6 V 9 M 5,3.4 L 6.6,5 L 5,6.6 L 3.4,5 Z M 1,5 H 2.4 M 7.6,5 H 9", "M 2,1.4 L 5,4.4 L 8,1.4 M 2,5 L 5,8 L 8,5",
                    "M 8,1.4 H 4.6 L 2,4 V 6 L 4.6,8.6 H 8 M 5.2,5 H 8", "M 1.6,8.6 L 4,6.2 V 1.4 M 8.4,1.4 L 6,3.8 V 8.6 M 4,5 H 6"
                }
            },
            new GameStyle
            {
                Key = "hk", Title = "Hollow Knight", Short = "HK", Text = "Blasses Licht unter der Erde. Bei Hinweisen gehen die Laternen an.", A = "#D6E6FF", B = "#6F8CFF", Battery = "Laternen",
                Costumes = new[] { ("lumafly", "Lumafly") },
                Glyphs = new[]
                {
                    "M 5,9.4 C 2.8,8 2.8,5.8 5,4.4 C 7.2,5.8 7.2,8 5,9.4 M 5,4.4 C 4.8,1.6 2.4,.6 1,2.2 M 5,4.4 C 5.2,1.6 7.6,.6 9,2.2",
                    "M 1.8,8.8 C 1.8,1.4 8.2,1.4 8.2,8.8 M 5,5.4 L 5,8.8",
                    "M 5,.8 C 6,3 8,3.6 8,5.4 C 8,7.4 6,7.6 5,9.4 C 4,7.6 2,7.4 2,5.4 C 2,3.6 4,3 5,.8 M 5,4.6 L 5,6",
                    "M 1,5 C 3,1.8 7,1.8 9,5 C 7,8.2 3,8.2 1,5 M 5,4.4 L 5,5.6",
                    "M 3,1 C 9.6,2.6 9.6,7.4 3,9 C 5.8,6.6 5.8,3.4 3,1 Z M 1.4,5 L 2.6,5",
                    "M 5,.8 L 5,9.2 M 5,3.6 C 3,3.6 2,2.8 1.4,1.2 M 5,5.8 C 7,5.8 8,5 8.6,3.4 M 5,8 C 3,8 2,7.2 1.4,5.6"
                }
            },
            new GameStyle
            {
                Key = "p5", Title = "Persona 5", Short = "P5", Text = "Rot, Schwarz und Weiß. Bei Hinweisen schießen Zacken hervor.", A = "#FF2F42", B = "#FFFFFF", Battery = "Sterne",
                Costumes = new[] { ("phantom", "Phantom Thief") },
                Glyphs = new[]
                {
                    "M .8,3 L 5,4.2 L 9.2,2.4 L 8,6.8 L 6,7 L 5,5.8 L 4,7.2 L 2,6.8 Z",
                    "M 5,.6 L 6.2,3.6 L 9.4,3.8 L 7,5.8 L 8,9.2 L 5,7.2 L 1.8,9 L 3,6 L .6,3.6 L 3.8,3.6 Z",
                    "M 3.6,.8 L 6.8,1.2 L 5.6,6 L 4.2,6 Z M 4.2,7.4 L 5.8,7.6 L 5.4,9.2 L 3.8,9 Z",
                    "M 6.4,.6 L 2.4,5.6 L 4.8,5.4 L 3.6,9.4 L 7.8,4.2 L 5.4,4.4 Z",
                    "M .8,6 L 4,2.2 L 9.2,3.4 L 6,7.6 Z M 4.8,3.8 L 5.2,6",
                    "M 1.2,1.6 L 8.6,1 L 7.6,4 L 8.8,8.6 L 1.6,9 L 2.8,5 Z"
                }
            },
            new GameStyle
            {
                Key = "okami", Title = "Ōkami", Short = "Ōkami", Text = "Wie mit Tusche gemalt. Bei Hinweisen zieht ein Pinsel den Rand neu.", A = "#FF93B8", B = "#F2E2BC", Battery = "Blüten",
                Costumes = new[] { ("pinsel", "Celestial Brush") },
                Glyphs = new[]
                {
                    "M 1,8 C 2.4,3 4,2.4 5,5.4 C 6,1.4 7.6,2.6 9,8",
                    "M 7.8,2.6 C 5.6,.6 1.4,1.6 1.4,5.2 C 1.4,9 6.8,9.8 8.4,6.2",
                    "M 1,3.4 C 2.6,1.4 3.6,1.6 5,3.4 C 6.4,5 7.6,5 9,3.2 M 1,7 C 2.6,5 3.6,5.2 5,7 C 6.4,8.6 7.6,8.6 9,6.8",
                    "M 2,9.2 C 4.6,6.8 6.4,4.2 8,.8 M 4.4,6.6 C 2.4,6.2 1.6,4.8 1.8,3 M 6.2,4 C 8.2,4.4 9,5.8 8.8,7.4",
                    "M 5,.8 C 9.6,5.4 8,9.2 5,9.2 C 2,9.2 .4,5.4 5,.8 M 5,5.6 C 6,6.6 5.8,7.4 5,7.6",
                    "M 5,5 C 3.6,2.6 4,1 5,1 C 6,1 6.4,2.6 5,5 M 5,5 C 7.4,3.6 9,4.6 8.6,5.6 C 8.2,6.6 6.4,6.4 5,5 M 5,5 C 6,7.6 4.8,9 3.8,8.6 C 2.8,8.2 3.4,6.4 5,5 M 5,5 C 2.4,5.8 1,4.8 1.4,3.8"
                }
            },
            new GameStyle
            {
                Key = "journey", Title = "Journey", Short = "Journey", Text = "Warme Dünen und rote Stoffbänder, die bei Hinweisen leuchten.", A = "#FFC65C", B = "#F0573E", Battery = "Rauten",
                Costumes = new[] { ("traveler", "Traveler") },
                Glyphs = new[]
                {
                    "M 5,.8 L 8.4,5 L 5,9.2 L 1.6,5 Z M 5,3.6 L 6.2,5 L 5,6.4 L 3.8,5 Z",
                    "M 1,8.6 L 3,8.6 L 3,6 L 5,6 L 5,3.4 L 7,3.4 L 7,1 L 9,1",
                    "M 5,3 L 7,5 L 5,7 L 3,5 Z M 5,.6 L 5,1.4 M 5,8.6 L 5,9.4 M .6,5 L 1.4,5 M 8.6,5 L 9.4,5 M 1.8,1.8 L 2.4,2.4 M 8.2,1.8 L 7.6,2.4 M 1.8,8.2 L 2.4,7.6 M 8.2,8.2 L 7.6,7.6",
                    "M 1,2 L 5,4.4 L 9,2 M 5,4.4 L 5,9 M 2.6,5.6 L 5,7 L 7.4,5.6",
                    "M 1.8,9 L 1.8,3.6 L 5,1 L 8.2,3.6 L 8.2,9 M 4,9 L 4,5.6 L 6,5.6 L 6,9",
                    "M .8,7.6 L 3.4,4.4 L 5,6.4 L 7.2,2.6 L 9.2,7.6 M 2,9.2 L 8,9.2"
                }
            },
            new GameStyle
            {
                Key = "splat", Title = "Splatoon", Short = "Splatoon", Text = "Neonfarben, die bei Hinweisen hinter die Island klatschen.", A = "#D8FF2E", B = "#9B5CFF", Battery = "Tropfen",
                Costumes = new[] { ("roller", "Splat Roller") },
                Glyphs = new[]
                {
                    "M 5,1 C 6,3 6.8,2 8,2.4 C 9,3.2 7.4,4.2 9.2,5.2 C 9.4,6.6 7.6,6.2 7.4,7.4 C 7,9 5.8,7.6 5,9 C 3.8,9.4 4,7.6 2.6,7.6 C 1,7.4 2.4,6 .8,5 C .8,3.8 2.6,4.2 2.6,3 C 3,1.6 4.2,3 5,1 Z",
                    "M 1,8.6 L 4,1.6 L 5.4,5.6 L 9,1.4 M 9,1.4 L 6.2,1.6 M 9,1.4 L 8.8,4.2",
                    "M 1,8.4 L 1,3 L 3.4,5.6 L 5,1.6 L 6.6,5.6 L 9,3 L 9,8.4 Z",
                    "M 5,.8 C 5.6,3.6 8.2,4.6 8.2,6.6 C 8.2,8.4 6.8,9.4 5,9.4 C 3.2,9.4 1.8,8.4 1.8,6.6 C 1.8,4.6 4.4,3.6 5,.8 M 3.6,6.8 C 3.8,7.6 4.4,8 5,8",
                    "M .8,5 L 2.6,2.2 L 4.2,7.8 L 6,2.2 L 7.6,7.8 L 9.2,5",
                    "M 2,2 L 8,8 M 8,2 L 2,8 M 5,.8 L 5,1.6 M 5,8.4 L 5,9.2"
                }
            },
            new GameStyle
            {
                Key = "mc", Title = "Minecraft", Short = "MC", Text = "Alles aus Blöcken. Bei Hinweisen wächst die Island Block für Block.", A = "#86E04A", B = "#D8935A", Battery = "Blöcke",
                Costumes = new[] { ("miner", "Miner") },
                Glyphs = new[]
                {
                    "M 1,1 H 9 V 9 H 1 Z M 1,3.6 H 3.6 V 5 H 6.2 V 3.6 H 9",
                    "M 5,1 V 3 H 7 V 5 H 9 M 5,1 H 3 V 3 H 1 V 5 M 5,5 V 9",
                    "M 1,1 H 4 V 4 H 1 Z M 6,1 H 9 V 4 H 6 Z M 1,6 H 4 V 9 H 1 Z M 7,7 H 8 V 8 H 7 Z",
                    "M 1,9 V 7 H 3 V 5 H 5 V 3 H 7 V 1 H 9",
                    "M 3,1 H 7 V 3 H 9 V 7 H 7 V 9 H 3 V 7 H 1 V 3 H 3 Z M 4.4,4.4 H 5.6 V 5.6 H 4.4 Z",
                    "M 4,9 V 5 M 6,9 V 5 M 2,5 V 3 H 4 V 1 H 6 V 3 H 8 V 5 Z"
                }
            },
            new GameStyle
            {
                Key = "ww", Title = "The Wind Waker", Short = "WW", Text = "Helles Meer wie im Zeichentrick. Bei Hinweisen rollt eine große Welle durch.", A = "#35A7FF", B = "#FFE36B", Battery = "Muscheln",
                Costumes = new[] { ("windwaker", "Wind Waker") },
                Glyphs = new[]
                {
                    "M 1,6 C 1,1.6 8,.6 8.6,5 C 9,8.4 4,8.8 3.8,6 C 3.8,4.2 6.4,4.2 6.4,5.8",
                    "M .8,7 C 2.4,7 2.4,2.6 5.4,2.6 C 7.6,2.6 8.2,5.4 6.2,5.6 M 5.4,7.4 C 6.6,8.6 8,8.4 9.2,7.4",
                    "M 4.4,1 L 4.4,7 M 4.4,1.2 C 8,2.6 8.4,5 8.2,6.2 L 4.4,6.2 M 1.4,7.4 C 2.4,9.4 7.6,9.4 8.8,7.4 L 1.4,7.4",
                    "M .8,3.4 C 2.6,2 4.2,3 5,5 C 5.8,3 7.4,2 9.2,3.4 M 3.4,7.6 L 6.6,7.6",
                    "M 5,8.8 C 1,7.4 .4,3.4 2,1.8 C 4,.4 6,.4 8,1.8 C 9.6,3.4 9,7.4 5,8.8 M 5,8.6 L 5,2.6 M 5,8.6 L 2.8,3.2 M 5,8.6 L 7.2,3.2",
                    "M 5,.6 L 6.2,3.8 L 9.4,5 L 6.2,6.2 L 5,9.4 L 3.8,6.2 L .6,5 L 3.8,3.8 L 5,.6 M 5,5 L 5.02,5"
                }
            },
            new GameStyle
            {
                Key = "cup", Title = "Cuphead", Short = "Cuphead", Text = "Trickfilm aus den 1930ern. Bei Hinweisen öffnet sich eine Kreisblende.", A = "#F8E9C2", B = "#F2553D", Battery = "Spielkarten",
                Costumes = new[] { ("inkwell", "Inkwell") },
                Glyphs = new[]
                {
                    "M 5,5 L 1,2.4 L 1,7.6 L 5,5 L 9,2.4 L 9,7.6 L 5,5",
                    "M 5,1 C 7.6,1 8.4,3 8.4,5 C 8.4,7 7.6,9 5,9 C 2.4,9 1.6,7 1.6,5 C 1.6,3 2.4,1 5,1 M 8,3.2 L 5,5.2 L 7.8,7.4",
                    "M 1,4 L 9,4 L 9,9 L 1,9 L 1,4 M 1,3 L 8.6,.8 M 3,3.8 L 4.4,2 M 5.6,3.8 L 7,1.4",
                    "M 5,5 C 5,3.8 6.8,4 6.6,5.6 C 6.4,7.8 3,7.6 2.8,5 C 2.6,1.6 8,1 8.8,5",
                    "M 4,7.6 A 1.5,1.2 0 1 1 1,7.6 A 1.5,1.2 0 1 1 4,7.6 M 4,7.4 L 4,1.8 L 8.6,1 L 8.6,6.4 M 8.6,6.6 A 1.4,1.1 0 1 1 5.8,6.6 A 1.4,1.1 0 1 1 8.6,6.6",
                    "M 6,1 L 7,3.6 L 9.6,3.8 L 7.6,5.4 L 8.2,8 L 6,6.6 L 3.8,8 L 4.4,5.4 L 2.4,3.8 L 5,3.6 L 6,1 M .6,6 L 2,5.6 M 1,8.6 L 2.6,7.6"
                }
            },
            new GameStyle
            {
                Key = "cyber", Title = "Cyberpunk 2077", Short = "Cyberpunk", Text = "Nacht in der Großstadt. Bei Hinweisen springt das Bild kurz in Streifen.", A = "#FCEE0A", B = "#22E3FF", Battery = "Zellen",
                Costumes = new[] { ("netrunner", "Netrunner") },
                Glyphs = new[]
                {
                    "M 1,2 L 6,2 L 9,5 L 9,8 M 1,5 L 4,5 L 6,7 L 6,9 M 1,8 L 3,8",
                    "M 2,1 L 8,1 L 9,2 L 9,8 L 8,9 L 2,9 L 1,8 L 1,2 L 2,1 M 3.2,4 L 4.6,4 M 5.4,4 L 6.8,4 M 3.2,6.4 L 6.8,6.4",
                    "M 3,3 L 7,3 L 7,7 L 3,7 L 3,3 M 4,.8 L 4,3 M 6,.8 L 6,3 M 4,7 L 4,9.2 M 6,7 L 6,9.2 M .8,5 L 3,5 M 7,5 L 9.2,5",
                    "M 4,1 L 1,1 L 1,4 M 9,6 L 9,9 L 6,9 M 2.6,5 L 4.4,5 M 5.6,5 L 7.4,5 M 5,2.6 L 5,4.4 M 5,5.6 L 5,7.4",
                    "M 1,9 L 4.4,1 L 6,1 L 3.6,6.4 L 9,3.6 L 5.4,9",
                    "M 1,2.4 L 9,2.4 M 1,5 L 3,5 M 4.4,5 L 9,5 M 1,7.6 L 6,7.6 M 7.6,7.6 L 9,7.6"
                }
            },
            new GameStyle
            {
                Key = "fallout", Title = "Fallout", Short = "Fallout", Text = "Grüner Röhrenbildschirm. Bei Hinweisen wird der Text getippt.", A = "#3DFF7C", B = "#C4FFD6", Battery = "Kronkorken",
                Costumes = new[] { ("wasteland", "Wastelander") },
                Glyphs = new[]
                {
                    "M .8,5 A 4.2,1.7 0 1 1 9.2,5 A 4.2,1.7 0 1 1 .8,5 M 2.9,1.36 A 4.2,1.7 60 1 1 7.1,8.64 A 4.2,1.7 60 1 1 2.9,1.36 M 5,5 L 5.02,5",
                    "M 7.6,5 A 2.6,2.6 0 1 1 2.4,5 A 2.6,2.6 0 1 1 7.6,5 M 5,2.4 L 5,.8 M 5,7.6 L 5,9.2 M 2.4,5 L .8,5 M 7.6,5 L 9.2,5 M 3.2,3.2 L 2,2 M 6.8,3.2 L 8,2 M 3.2,6.8 L 2,8 M 6.8,6.8 L 8,8",
                    "M 5,4 L 2.6,9.2 M 5,4 L 7.4,9.2 M 3.6,7 L 6.4,7 M 3,5 C 1.8,3.8 1.8,2.2 3,1 M 7,5 C 8.2,3.8 8.2,2.2 7,1 M 5,3 L 5.02,3",
                    "M 1,7.4 A 4,4 0 1 1 9,7.4 M 5,7.4 L 7.2,4 M 2.6,7.4 L 1,7.4 M 9,7.4 L 7.4,7.4",
                    "M 1.4,2.6 L 4.4,5 L 1.4,7.4 M 5.6,8 L 9,8",
                    "M 8,5 A 3,3 0 1 1 2,5 A 3,3 0 1 1 8,5 M 6.2,5 A 1.2,1.2 0 1 1 3.8,5 A 1.2,1.2 0 1 1 6.2,5 M 5,1.6 L 5,.6 M 5,8.4 L 5,9.4 M 1.6,5 L .6,5 M 8.4,5 L 9.4,5"
                }
            },
            new GameStyle
            {
                Key = "celeste", Title = "Celeste", Short = "Celeste", Text = "Schnee, Eis und Kristalle. Bei Hinweisen zischt ein Dash vorbei.", A = "#FF5C93", B = "#A5E8FF", Battery = "Erdbeeren",
                Costumes = new[] { ("strawberry", "Strawberry") },
                Glyphs = new[]
                {
                    "M .8,8.6 L 4,2 L 5.6,5 L 6.8,3.4 L 9.2,8.6 L .8,8.6 M 3,4.2 L 4,5 L 5,4",
                    "M 5,.8 L 7.6,3.4 L 5,9.2 L 2.4,3.4 L 5,.8 M 2.4,3.4 L 7.6,3.4 M 5,3.4 L 5,9",
                    "M 5,.8 L 5,9.2 M 1.4,2.9 L 8.6,7.1 M 1.4,7.1 L 8.6,2.9 M 3.8,1.6 L 5,2.8 L 6.2,1.6 M 3.8,8.4 L 5,7.2 L 6.2,8.4",
                    "M 4.4,1.4 L 8.8,1.2 L 8.6,5.6 M 8.6,1.4 L 5,5 M 3.8,6.2 L 2.8,7.2 M 1.8,8.2 L 1,9",
                    "M 5,3 C 8.4,1.4 9,5 7.6,6.8 C 6.6,8.2 5.6,9 5,9.2 C 4.4,9 3.4,8.2 2.4,6.8 C 1,5 1.6,1.4 5,3 M 3.2,1 L 5,2.8 L 6.8,1 M 4,5.4 L 4.02,5.4 M 6,6.4 L 6.02,6.4",
                    "M 1,8.8 L 5,2.8 L 9,8.8 M 5,2.8 L 5,.8 L 7,1.4 L 5,2 M 4,8.8 L 5,6.4 L 6,8.8"
                }
            },
            new GameStyle
            {
                Key = "hades", Title = "Hades", Short = "Hades", Text = "Glut, Gold und Lorbeer. Bei Hinweisen schlagen Flammen hoch.", A = "#FF6A2B", B = "#C27BFF", Battery = "Amphoren",
                Costumes = new[] { ("underworld", "Underworld") },
                Glyphs = new[]
                {
                    "M 1,9 L 1,1 L 9,1 L 9,9 L 4,9 L 4,4 L 6.4,4 L 6.4,6.6",
                    "M 5,.8 C 6,3.6 8.6,4.6 8.2,7 C 7.8,9 6.2,9.4 5,9.4 C 3.2,9.4 1.8,8.4 1.8,6.6 C 1.8,5 3,4.6 3.2,3 C 4,3.6 4.4,4.4 4.2,5.4 C 5.2,4.4 5.4,2.6 5,.8",
                    "M 3.6,1 L 6.4,1 M 4,1 L 4,2.6 C 1.6,3.8 2,7 4.2,9 L 5.8,9 C 8,7 8.4,3.8 6,2.6 L 6,1 M 4,2 C 2,1.6 1.2,2.6 1.8,4 M 6,2 C 8,1.6 8.8,2.6 8.2,4",
                    "M 1.8,1 L 8.2,1 M 2.4,2.2 L 7.6,2.2 M 3.2,2.4 L 3.2,8 M 5,2.4 L 5,8 M 6.8,2.4 L 6.8,8 M 2,9 L 8,9",
                    "M 5,9.2 C 2.6,7.6 2,4 3.4,1 M 3,6.4 C 1.4,6.6 .8,5.6 .8,4.8 M 2.6,4 C 1.4,3.6 1.2,2.4 1.6,1.8 M 5,9.2 C 7.4,7.6 8,4 6.6,1 M 7,6.4 C 8.6,6.6 9.2,5.6 9.2,4.8 M 7.4,4 C 8.6,3.6 8.8,2.4 8.4,1.8",
                    "M 8.8,5 A 3.8,3.8 0 1 1 1.2,5 A 3.8,3.8 0 1 1 8.8,5 M 5,1.2 L 5,8.8 M 2.4,2.6 C 4,4 4,6 2.4,7.4 M 7.6,2.6 C 6,4 6,6 7.6,7.4"
                }
            },
            new GameStyle
            {
                Key = "mv", Title = "Monument Valley", Short = "MV", Text = "Wie aus Papier gefaltet. Bei Hinweisen wachsen Bögen und Treppen.", A = "#FF8F80", B = "#5AD1C4", Battery = "Türme",
                Costumes = new[] { ("geometry", "Sacred Geometry") },
                Glyphs = new[]
                {
                    "M 5,1 L 8.6,3 L 8.6,7 L 5,9 L 1.4,7 L 1.4,3 L 5,1 M 1.4,3 L 5,5 L 8.6,3 M 5,5 L 5,9",
                    "M 1,9 L 1,7 L 3.6,5.7 L 3.6,3.7 L 6.2,2.4 L 6.2,1 L 9,2.4 L 9,9",
                    "M 1.4,9 L 1.4,1.4 L 8.6,1.4 L 8.6,9 M 3.4,9 L 3.4,5.4 A 1.6,1.6 0 0 1 6.6,5.4 L 6.6,9",
                    "M 5,1.2 L 9,8.6 L 1.6,8.6 L 3.5,5.2 L 6,5.2 M 5,1.2 L 3.6,3.6 L 6.2,8.4",
                    "M 2,9 L 2,5.6 C 2,3.4 4,3 5,1 C 6,3 8,3.4 8,5.6 L 8,9 L 2,9 M 2,5.8 L 8,5.8",
                    "M 5,1 L 9,5 L 5,9 L 1,5 L 5,1 M 6.4,5 A 1.4,1.4 0 1 1 3.6,5 A 1.4,1.4 0 1 1 6.4,5"
                }
            },
            new GameStyle
            {
                Key = "ac", Title = "Animal Crossing", Short = "AC", Text = "Weich und gemütlich. Bei Hinweisen bringt ein Ballon ein Paket.", A = "#FFF1CF", B = "#7FDB8E", Battery = "Fische",
                Costumes = new[] { ("resident", "Resident") },
                Glyphs = new[]
                {
                    "M 1.6,8.8 C .8,4 3.6,1 8.8,1.2 C 9,6 6,9 2.8,7.6 M 1.6,8.8 L 6,4.2",
                    "M 1,5 C 3,2 6,2 7.2,4.6 L 9,3 L 9,7 L 7.2,5.4 C 6,8 3,8 1,5 M 3.2,4.6 L 3.22,4.6",
                    "M 5,3 L 5,8 M 5,4.6 C 3.6,1 .8,1.4 1.2,3.6 C 1.4,5 3.4,5.4 5,5 M 5,4.6 C 6.4,1 9.2,1.4 8.8,3.6 C 8.6,5 6.6,5.4 5,5 M 5,5.4 C 3,5.6 2.2,7 3,8.2 M 5,5.4 C 7,5.6 7.8,7 7,8.2",
                    "M 1,5 L 5,1.4 L 9,5 M 2.2,4.4 L 2.2,9 L 7.8,9 L 7.8,4.4 M 4.2,9 L 4.2,6.6 L 5.8,6.6 L 5.8,9",
                    "M 5,.8 C 7.8,.8 8.2,4.4 5,6 C 1.8,4.4 2.2,.8 5,.8 M 5,6 C 5.8,6.8 4.2,7.4 5,8 M 3.6,8 L 6.4,8 L 6.4,9.6 L 3.6,9.6 L 3.6,8",
                    "M 2.6,1.6 L 4,3 L 5,1 L 6,3 L 7.4,1.6 L 7.4,4 C 7.4,6 2.6,6 2.6,4 L 2.6,1.6 M 5,5.6 L 5,9.2 M 5,8.8 C 3.4,8.8 2.4,8 2.2,6.8"
                }
            },
            new GameStyle
            {
                Key = "oot", Title = "Ocarina of Time", Short = "OoT", Text = "Blaue Keramik mit goldenem Band. Bei Hinweisen laufen Töne über Notenlinien.", A = "#6FA8FF", B = "#F2CE6B",
                Costumes = new[] { ("sheik", "Sheik") },
                Glyphs = new[]
                {
                    "M 3.4,7.6 A 1.6,1.2 0 1 1 3.39,7.5 M 5,7.4 L 5,1.4 C 6.4,3 8.4,3 8,5.6",
                    "M 1.4,6 C 1.4,3.4 4,2.6 6,3 L 7.6,1.4 L 8.8,2.4 L 7.8,4.2 C 8.4,6.6 6.6,8.4 4.4,8.4 C 2.6,8.4 1.4,7.4 1.4,6 M 3.6,5.4 L 3.62,5.4 M 5.4,5 L 5.42,5 M 4.6,6.8 L 4.62,6.8",
                    "M 5,1 L 5,9 M 2,3 L 8,3 M 2,3 C 2,5 3.4,5.6 5,5.6 C 6.6,5.6 8,5 8,3",
                    "M 1,5 C 3,2 7,2 9,5 C 7,8 3,8 1,5 M 5,3.4 L 5,6.6",
                    "M 5,1 C 7,3 9,3.4 9,5 C 9,7.6 6.6,9 5,9 C 3.4,9 1,7.6 1,5 C 1,3.4 3,3 5,1 M 3.4,5.4 L 5,7 L 6.6,5.4",
                    "M 1,8.6 L 3.6,3.4 L 5,5.6 L 6.4,1.6 L 9,8.6 M 4.8,8.6 L 5,6.8"
                }
            },
            new GameStyle
            {
                Key = "mm", Title = "Majora’s Mask", Short = "MM", Text = "Violettes Holz mit bunten Stacheln. Bei Hinweisen schiebt sich der Mond hervor.", A = "#FF8A2B", B = "#B565FF",
                Costumes = new[] { ("skullkid", "Skull Kid") },
                Glyphs = new[]
                {
                    "M 9,5 A 4,4 0 1 1 1,5 A 4,4 0 1 1 9,5 M 3,4 L 4.2,4.6 M 7,4 L 5.8,4.6 M 3,6.6 C 4,8 6,8 7,6.6 L 3,6.6",
                    "M 5,1.6 C 3,-.4 0,2 1.6,5 C 2.6,7 4,8 5,9.4 C 6,8 7.4,7 8.4,5 C 10,2 7,-.4 5,1.6 M 3.2,4 L 4.4,4.8 M 6.8,4 L 5.6,4.8",
                    "M 9,5 A 4,4 0 1 1 1,5 A 4,4 0 1 1 9,5 M 5,2.4 L 5,5 L 7,6.2",
                    "M 1,8 C 3,8 2,3 5,3 C 8,3 7,8 9,8 M 5,3 L 5,1",
                    "M 2,1.4 L 8,1.4 L 5,5 L 8,8.6 L 2,8.6 L 5,5 L 2,1.4",
                    "M 1,5 L 3,3 L 5,5 L 7,3 L 9,5 M 1,8 L 3,6 L 5,8 L 7,6 L 9,8"
                }
            },
            new GameStyle
            {
                Key = "ss", Title = "Skyward Sword", Short = "SS", Text = "Wolken und Flügel aus hellen Federn. Bei Hinweisen fliegt ein großer roter Vogel vorbei.", A = "#FF5F63", B = "#8FD8FF",
                Costumes = new[] { ("loftwing", "Loftwing") },
                Glyphs = new[]
                {
                    "M 1,5.4 C 3,2 5,2.6 5,5 C 5,2.6 7,2 9,5.4 M 5,5 L 5,7.4",
                    "M 2,9 C 2,5 4,1.6 8.4,1 C 8.6,5 6.4,8 3.4,7.4 M 2,9 L 6,4.4",
                    "M 1.4,7.4 C .4,5.4 2.4,4.2 3.4,5 C 3.6,2.8 7,2.8 7,5 C 8.6,4.4 9.6,6.6 8.4,7.4 L 1.4,7.4",
                    "M 5,1 L 6,4 L 9,5 L 6,6 L 5,9 L 4,6 L 1,5 L 4,4 L 5,1",
                    "M 5,.8 L 5,6.4 M 3.2,6.4 L 6.8,6.4 M 5,6.4 L 5,9 M 4,2.4 L 5,.8 L 6,2.4",
                    "M 9,5 A 4,4 0 1 1 1,5 A 4,4 0 1 1 9,5 M 5,5 L 7.4,2.6"
                }
            },
            new GameStyle
            {
                Key = "alttp", Title = "A Link to the Past", Short = "ALttP", Text = "Grobe 16-Bit-Pixel im Goldrahmen. Bei Hinweisen wird aus der Light World die Dark World.", A = "#5FE08A", B = "#C77DFF",
                Costumes = new[] { ("bunny", "Bunny Link") },
                Glyphs = new[]
                {
                    "M 2,8 L 2,4 L 3,4 L 3,2 L 7,2 L 7,4 L 8,4 L 8,8 L 2,8 M 4,8 L 4,6 L 6,6 L 6,8",
                    "M 5,1 L 5,9 M 3,3 L 7,3 M 4,9 L 6,9",
                    "M 2,2 L 8,2 L 8,8 L 2,8 L 2,2 M 2,5 L 8,5 M 5,2 L 5,5 M 4,5 L 4,8",
                    "M 3,1 L 3,5 L 2,5 L 2,8 L 8,8 L 8,5 L 7,5 L 7,1 M 4,6 L 4.02,6 M 6,6 L 6.02,6",
                    "M 1,5 L 3,5 L 3,3 L 5,3 L 5,1 M 5,3 L 7,3 L 7,5 L 9,5 M 5,5 L 5,9",
                    "M 5,1 L 8,4 L 8,6 L 5,9 L 2,6 L 2,4 L 5,1 M 5,1 L 5,9"
                }
            },
            new GameStyle
            {
                Key = "la", Title = "Link’s Awakening", Short = "LA", Text = "Vier Grüntöne wie auf einem alten Handheld. Bei Hinweisen hüpfen Noten heraus.", A = "#DDF08C", B = "#74B23C",
                Costumes = new[] { ("marin", "Marin") },
                Glyphs = new[]
                {
                    "M 5,1 C 7,1 8.4,4.4 8.4,6.4 C 8.4,8.4 7,9.2 5,9.2 C 3,9.2 1.6,8.4 1.6,6.4 C 1.6,4.4 3,1 5,1 M 3.4,4.4 L 4.4,4.4 M 5.8,6.4 L 7,6.4",
                    "M 1,6 L 2.4,4.6 L 4,6 L 5.6,4.6 L 7.2,6 L 8.8,4.6 M 1,8.6 L 2.4,7.2 L 4,8.6 L 5.6,7.2 L 7.2,8.6 L 8.8,7.2",
                    "M 5,9 L 5,4 M 5,4 L 1.6,3 M 5,4 L 8.4,3 M 5,4 L 3,1.4 M 5,4 L 7,1.4",
                    "M 2,2 L 8,2 L 8,8 L 2,8 L 2,2 M 3.4,3.4 L 6.6,3.4 L 6.6,5.4 L 3.4,5.4 L 3.4,3.4",
                    "M 1,3 L 3,5 L 5,3.4 L 7,5 L 9,3",
                    "M 4,8 L 4,2 L 8,2 L 8,7 M 4,8 L 2.4,8 M 8,7 L 6.4,7"
                }
            },
            new GameStyle
            {
                Key = "minish", Title = "The Minish Cap", Short = "TMC", Text = "Winzig klein zwischen riesigen Blättern. Bei Hinweisen wachsen die Halme hoch.", A = "#8FE36A", B = "#FF6F5E",
                Costumes = new[] { ("ezlo", "Ezlo") },
                Glyphs = new[]
                {
                    "M 1.4,8.6 C 1,3.6 4,1 8.8,1.2 C 9,6 6,9.2 1.4,8.6 M 1.4,8.6 L 6.4,3.8",
                    "M 1.6,4 C 1.6,1.6 8.4,1.6 8.4,4 L 1.6,4 M 2.4,4 C 2.4,7 4,8.4 5,9.2 C 6,8.4 7.6,7 7.6,4 M 5,2.2 L 5,.8",
                    "M 1,5 C 1,2 3,1 5,1 C 7,1 9,2 9,5 L 1,5 M 3.8,5 L 3.8,9 L 6.2,9 L 6.2,5",
                    "M 9,5 A 4,4 0 1 1 1,5 A 4,4 0 1 1 9,5 M 5,1 L 4,3.4 L 6,5 L 4,6.6 L 5,9",
                    "M 5,9 C 4,6 4,4 5,1 M 5,6 C 3,6 1.4,5 1,3 C 3,3 4.6,4 5,6 M 5,5 C 7,5 8.6,4 9,2 C 7,2 5.4,3 5,5",
                    "M 5,2 L 6,4 L 8.4,4.2 L 6.6,5.8 L 7.2,8.2 L 5,7 L 2.8,8.2 L 3.4,5.8 L 1.6,4.2 L 4,4 L 5,2"
                }
            }
        };

        public static GameStyle Find(string key) => string.IsNullOrEmpty(key) ? null : All.FirstOrDefault(g => g.Key == key);

        // ---------------- Vorrang ----------------
        static readonly string[] plainSeasons = { "winter", "spring", "summer", "autumn" };

        /// <summary>
        /// Zeigt gerade der Spiel-Stil seine Deko? Feste und eigene Tage gehen vor (auch Silvester und Halloween),
        /// gegen eine normale Jahreszeit gewinnt der Stil. Der Rand der Island bleibt immer im Stil.
        /// </summary>
        public static bool OwnsDeco(DayTheme today) => today == null || plainSeasons.Contains(today.Key);

        /// <summary>
        /// Kostüm einer Katze: „“ = ihr eigenes Zubehör. wish = Wahl pro Katze („“ von selbst, „0“ keins, „1“, „2“ … ein bestimmtes),
        /// index = wievielte Katze: so tragen nicht alle dasselbe.
        /// </summary>
        public static string CostumeFor(GameStyle g, string wish, int index)
        {
            if (g == null || wish == "0") return "";
            int i = int.TryParse(wish, out var n) && n >= 1 && n <= g.Costumes.Length ? n - 1 : Math.Abs(index) % g.Costumes.Length;
            return g.Costumes[i].Key;
        }

        /// <summary>Gehört das Kostüm zu diesem Stil?</summary>
        public static GameStyle StyleOfCostume(string costume) => All.FirstOrDefault(g => g.Costumes.Any(c => c.Key == costume));

        // ---------------- Akku als Herzen ----------------
        public const int HeartCount = 5;

        /// <summary>
        /// Füllung der fünf Herzen in Vierteln (0 bis 4 je Herz). Es bleibt immer mindestens ein Viertel stehen, solange der Akku nicht leer ist,
        /// und voll sind sie erst bei 100 %.
        /// </summary>
        public static int[] Hearts(int pct)
        {
            pct = Math.Max(0, Math.Min(100, pct));
            int all = HeartCount * 4, q = (int)Math.Round(pct / 100.0 * all);
            if (pct > 0) q = Math.Max(1, q);
            if (pct < 100) q = Math.Min(all - 1, q);
            return Enumerable.Range(0, HeartCount).Select(i => Math.Max(0, Math.Min(4, q - i * 4))).ToArray();
        }

        // ---------------- Wie viel sich bewegt ----------------
        public static readonly string[] Amounts = { "dezent", "normal", "viel" };
        /// <summary>Menge der Teilchen.</summary>
        public static double Strength(string amount) => amount switch { "viel" => 1.8, "normal" => 1.0, _ => 0.5 };
        /// <summary>So viele Minuten ist Ruhe, dann bewegt sich 20 Sekunden lang etwas.</summary>
        public static int RestMinutes(string amount) => amount switch { "viel" => 2, "normal" => 5, _ => 10 };
        /// <summary>Menge umgestellt: Die geplante nächste Bewegung kommt höchstens eine neue Pause später, nicht erst nach der alten.</summary>
        public static DateTime NextMove(DateTime planned, DateTime now, string amount)
        {
            var soon = now.AddMinutes(RestMinutes(amount));
            return planned < soon ? planned : soon;
        }
    }
}
