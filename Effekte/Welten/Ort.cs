using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Was in einer Welt durch die Luft fliegt.</summary>
    public sealed class Dust
    {
        /// <summary>v = fällt, a = steigt auf, w = weht vorbei, j = treibt mit dem Wind zurück.</summary>
        public char Way = 'v';
        /// <summary>Form wie in SpielTeilchen.cs: k Block, g Lichtpunkt, x Flocke, l Blatt, e Blase, j Strich, r Regen, n Note, y Stern, f Feder, q Quadrat.</summary>
        public char Kind = 'g';
        public string[] Colors;
        /// <summary>Teilchen je Sekunde bei Stärke „Normal“; 0 = üblich für die Richtung.</summary>
        public double Rate;
        public double Size, Vx, Vy;
        /// <summary>Wie weit es seitlich pendelt; negativ = üblich.</summary>
        public double Sway = -1;
        public double PerSecond => Rate > 0 ? Rate : Way == 'v' ? 3.2 : Way == 'a' ? 4 : 5;
    }

    /// <summary>
    /// Zeichnung einer Welt (Effekte/Welten/): Farben der Island, Boden in der Pille, Landschaft hinter großen Seiten, Teilchen.
    /// Was fehlt, bleibt wie im Stil. Namen und Wechsel: Services/Spielwelten.cs.
    /// </summary>
    public sealed class GamePlace
    {
        /// <summary>Verlauf der Island von oben nach unten.</summary>
        public string[] Inner;
        public string Stone, Wheel;
        /// <summary>Fels unter der Island, Goldrand, Wasser und Seil (The Wind Waker).</summary>
        public string[] Rock, Gold, Sea, Rope;
        /// <summary>Statt des Felsens trägt eine Gewitterwolke die Island.</summary>
        public bool Clouds;
        /// <summary>Boden in der Pille: Breite, Höhe, Zeit.</summary>
        public Action<Pinsel, double, double, double> Ground;
        /// <summary>Landschaft: Oberkante, Zeit. Der Boden liegt bei 256.</summary>
        public Action<Pinsel, double, double> Scene;
        public Dust Dust;
        /// <summary>Andere Farben für Rand, Fläche, Ring und Deko des Stils (alt → neu, sechsstellig).</summary>
        public Dictionary<string, string> Tint;
        /// <summary>Deko unter der Island statt der Halme (The Minish Cap).</summary>
        public Action<Pinsel, SkinFrame> Below;
        /// <summary>Hell und dunkel vertauscht: Die Dark World ist der Normalfall, beim Hinweis wird es hell (A Link to the Past).</summary>
        public bool Flip;
        /// <summary>Höhen am unteren Rand statt der Wellen, sie stehen still (Link’s Awakening).</summary>
        public int[] Near, Far;
        /// <summary>Nur Minecraft: woraus die Blöcke sind.</summary>
        public Biome Biome;
    }

    /// <summary>Ein Biom von Minecraft: Farben der Schichten, Form des Geländes und was davor und dahinter steht.</summary>
    public sealed class Biome
    {
        public string[] Top, Dirt, Inner, Rock, Sky, Sun;
        public string Ore, Clouds;
        public double High = 24.5, Amp = 2.6, Rise = 0.22;
        /// <summary>Kleines Zeug auf der Island: Spalte, dann Rechtecke in halben Blöcken; Second = zweite Farbe im Dark Mode.</summary>
        public (int I, (double X, double Y, double W, double H, string C, bool Second)[] Parts)[] Plants;
        public Action<Pinsel, Func<int, int>, double> Back, Front;
        /// <summary>Oberkante des Geländes in Spalte i (in Blöcken).</summary>
        public int At(int i) => (int)Math.Round(High - Amp * Math.Sin(i * .13 + .6) - 1.7 * (Amp / 2.6) * Math.Sin(i * .31 + 2) - (i > 50 ? (i - 50) * Rise : 0));
    }

    public static class GamePlaces
    {
        /// <summary>Zeichnung zu Stil und Welt; null = das normale Aussehen des Stils.</summary>
        public static GamePlace Of(string style, string world)
        {
            var all = style switch
            {
                "wild" => WildPlaces.All, "himmel" => SkyPlaces.All, "zwie" => DuskPlaces.All, "ww" => SeaPlaces.All, "mc" => BlockPlaces.All,
                "oot" => TimePlaces.All, "mm" => MaskPlaces.All, "ss" => CloudPlaces.All, "alttp" => PixelPlaces.Past, "la" => PixelPlaces.Island, "minish" => TinyPlaces.All, _ => null
            };
            return all != null && world != null && all.TryGetValue(world, out var p) ? p : null;
        }
    }

    /// <summary>Lichtkreis mit Stufen, für Zeichnungen aus der Vorlage.</summary>
    sealed class Rays
    {
        readonly double cx, cy, r;
        readonly GradientStopCollection stops = new GradientStopCollection();
        public Rays(double x0, double y0, double x1, double y1, double r) { cx = x1; cy = y1; this.r = r; }
        public void Stop(double at, Ink c) => stops.Add(new GradientStop(c.C, at));
        public Brush Brush
        {
            get
            {
                var b = new RadialGradientBrush(stops) { MappingMode = BrushMappingMode.Absolute, Center = new Point(cx, cy), GradientOrigin = new Point(cx, cy), RadiusX = r, RadiusY = r };
                b.Freeze();
                return b;
            }
        }
    }
}
