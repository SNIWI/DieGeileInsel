using System;

namespace DynamicIsland
{
    /// <summary>
    /// Wie groß das Büro in der Insel gezeigt wird (Einheiten der Seite). Ein Kunst-Pixel ist immer ein Vielfaches eines Bildschirm-Pixels,
    /// sonst wären die Figuren unscharf.
    /// </summary>
    public static class OfficePage
    {
        /// <summary>Kunst-Pixel: Räume samt Laufweg · Boden davor, der immer zu sehen ist · Boden insgesamt (kommt zum Vorschein, wenn die Insel höher wird).</summary>
        public const int Rows = 52, Front = 8, Depth = 72;
        /// <summary>Bis zu dieser Größe wird das Bild so groß wie möglich.</summary>
        const double RoomyW = 900, RoomyH = 245;
        /// <summary>Kleiner als zwei Einheiten wird ein Kunst-Pixel nicht, sonst ist die Schrift nicht mehr zu lesen; dann blättert das Büro.</summary>
        const double MinUnit = 2;
        /// <summary>So groß sind Kunst-Pixel in Hinweis und Dialogkasten höchstens.</summary>
        const double BoxUnit = 2.7;
        /// <summary>So hoch schneiden die runden Ecken der Insel in die Namen an den Tischen.</summary>
        const double Corner = 30;

        static int Least(double px) => Math.Max(1, (int)Math.Ceiling(MinUnit / px - 0.01));

        /// <summary>Größte Pixelgröße, bei der alle Räume (full Kunst-Pixel) nebeneinander passen, und so viele Kunst-Pixel, wie auf max Platz haben.</summary>
        public static (double Unit, int Length) Zoom(double px, double max, int full)
        {
            int least = Least(px), most = Math.Max(least, (int)Math.Floor(RoomyH / (Rows + Front) / px + 0.001));
            double unit = Math.Clamp((int)Math.Floor(Math.Min(RoomyW, max) / full / px + 0.001), least, most) * px;
            return (unit, (int)Math.Floor(max / unit + 0.001));
        }

        public static double Box(double px, double unit) => Math.Min(unit, Math.Max(Least(px), Math.Floor(BoxUnit / px + 0.001)) * px);

        /// <summary>Höhe der Seite: Räume, genug Boden für die runden Ecken, und der Dialogkasten muss hineinpassen.</summary>
        public static double High(double unit, double card, double min) =>
            Math.Max(min, Math.Max((Rows + Math.Max(Front, (int)Math.Ceiling(Corner / unit - 0.001))) * unit, card > 0 ? card + 12 : 0));
    }
}
