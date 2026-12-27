using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DynamicIsland
{
    /// <summary>Eigene Zeichen der Modi (24er-Raster) als Formen – so nehmen sie auch die selbst gewählten Farben der Kreise an.</summary>
    public static class ModeArt
    {
        /// <summary>Fläche, dann Linie (mit Strichstärke).</summary>
        static readonly Dictionary<string, (string Fill, string Line, double Thick)> Art = new Dictionary<string, (string, string, double)>
        {
            ["mond"] = ("M19,14.5A8,8 0 0 1 9.5,5A8,8 0 1 0 19,14.5z", null, 0),
            ["tasche"] = ("M6.5,8H17.5A2.5,2.5 0 0 1 20,10.5V16.5A2.5,2.5 0 0 1 17.5,19H6.5A2.5,2.5 0 0 1 4,16.5V10.5A2.5,2.5 0 0 1 6.5,8z", "M9,8V6.5A1.5,1.5 0 0 1 10.5,5H13.5A1.5,1.5 0 0 1 15,6.5V8", 2),
            ["hut"] = ("M12,5L2.5,9.5L12,14L21.5,9.5z M6.5,12.8V16C8,17.6 9.9,18.3 12,18.3C14.1,18.3 16,17.6 17.5,16V12.8L12,15.5z", null, 0),
            ["pad"] = ("M7.5,7.5H16.5A5,5 0 0 1 21.3,13L20.9,16.3A2.3,2.3 0 0 1 16.7,17.2L15.2,15H8.8L7.3,17.2A2.3,2.3 0 0 1 3.1,16.3L2.7,13A5,5 0 0 1 7.5,7.5z", null, 0),
            ["bett"] = ("M4.7,11.6A1.9,1.9 0 1 1 8.5,11.6A1.9,1.9 0 1 1 4.7,11.6z", "M3,7V18M3,15H21V18M21,15V13.5A3.5,3.5 0 0 0 17.5,10H10V15", 2.2),
            ["buch"] = ("M11.2,7C9,5.6 6,5.4 3.5,6V17.5C6,16.9 9,17.1 11.2,18.5z M12.8,7C15,5.6 18,5.4 20.5,6V17.5C18,16.9 15,17.1 12.8,18.5z", null, 0),
            ["film"] = ("M8,5.5V18.5L19,12z", null, 0),
            ["haus"] = ("M12,4.5L3.5,11.5H6V19H10.5V14.5H13.5V19H18V11.5H20.5z", null, 0),
            ["stern"] = ("M12,3.6L14.6,9L20.6,9.7L16.2,13.8L17.3,19.7L12,16.8L6.7,19.7L7.8,13.8L3.4,9.7L9.4,9z", null, 0),
            ["herz"] = ("M12,19.5C6,15.5 3.5,12.3 3.5,9A4.4,4.4 0 0 1 12,7.2A4.4,4.4 0 0 1 20.5,9C20.5,12.3 18,15.5 12,19.5z", null, 0),
            ["note"] = ("M9.6,17.3A2.6,2.2 0 1 1 4.4,17.3A2.6,2.2 0 1 1 9.6,17.3z M18.6,15.3A2.6,2.2 0 1 1 13.4,15.3A2.6,2.2 0 1 1 18.6,15.3z", "M8.8,17V6.6L17.8,4.6V15", 1.8),
            ["tasse"] = ("M4.5,9H16V14.5A4,4 0 0 1 12,18.5H8.500A4,4 0 0 1 4.5,14.5z", "M16,10.5H17.5A2.4,2.4 0 0 1 17.5,15.3H16M8.3,4V6.3M12.2,4V6.3", 1.8),
        };
        static readonly Dictionary<string, Geometry> cache = new Dictionary<string, Geometry>();

        static Geometry Shape(string data)
        {
            if (!cache.TryGetValue(data, out var g)) { g = Geometry.Parse(data); g.Freeze(); cache[data] = g; }
            return g;
        }

        public static FrameworkElement Icon(string key, double size, Brush b)
        {
            if (key == null || !Art.TryGetValue(key, out var a)) a = Art["stern"];
            var c = new Canvas { Width = 24, Height = 24 };
            c.Children.Add(new Path { Data = Shape(a.Fill), Fill = b });
            if (a.Line != null) c.Children.Add(new Path { Data = Shape(a.Line), Stroke = b, StrokeThickness = a.Thick, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round });
            return new Viewbox { Width = size, Height = size, Child = c, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        }

        /// <summary>Zeichen in einem runden Feld seiner Farbe; an = Feld voll in der Farbe.</summary>
        public static Border Badge(string key, Color tone, double box, bool on = false) => new Border
        {
            Width = box, Height = box, CornerRadius = new CornerRadius(box / 2), VerticalAlignment = VerticalAlignment.Center,
            Background = Ui.Br(tone, (byte)(on ? 255 : 56)),
            Child = Icon(key, box * 0.5, on ? Ui.Br(Luma(tone) > 160 ? Color.FromRgb(0x14, 0x14, 0x14) : Colors.White) : Ui.Br(tone)),
        };
        static double Luma(Color c) => 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;

        public static Color Tone(IslandMode m) => CatStyle.TryColor(m?.Color, out var c) ? c : FocusActivity.Tint;

        /// <summary>Nächstliegendes Zeichen der Zelda-Layouts.</summary>
        public static string LayoutZ(string icon) => icon switch
        {
            "tasche" => "buero", "hut" => "stift", "pad" => "spiel", "bett" => "bett", "buch" => "text", "film" => "bild", "haus" => "sonne", "stern" => "stern", "herz" => "herz", "note" => "musik", "tasse" => "tropfen", _ => "mond",
        };
    }
}
