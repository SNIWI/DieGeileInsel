using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DynamicIsland
{
    // Was eine Aktivität beim Drüberfahren über sich verrät, ohne Oberfläche. Unter Windows liegt das bei den Layouts (Effekte/Zelda/Daten.cs und Mehr.cs).

    public sealed class MusikDaten { public string Titel = "", Wer = "", Album = "", Zeit = "", Laenge = "", Rest = ""; public double Pos; public bool Spielt; public IImage Bild; public Action Zurueck, Weiter, Pause; public Action<double> Springe; }
    public sealed class HinweisDaten { public string Wer = "", Text = "", Z = "glocke"; public IImage Bild; public Color? Farbe; public double? Wert; public bool Fehler, Gut; }
    /// <summary>Ein Knopf: Z = Zeichen aus <see cref="Zeichen"/>, T = Aufschrift, Tipp = was er tut.</summary>
    public sealed class Feld { public string Z = "kreis", T = ""; public Action Tipp; }

    /// <summary>Eine Zeile mit Zeichen: A steht vorn (Uhrzeit, Prozent), B dahinter, C leise am Ende. Geh = Seite beim Antippen.</summary>
    public sealed class MehrZeile { public string A = "", B = "", C = "", Z = "kalender", Geh; }

    /// <summary>Was beim Drüberfahren dazukommt.</summary>
    public sealed class MehrDaten
    {
        /// <summary>1 = etwas mehr, 2 = mehr mit Knöpfen.</summary>
        public int Stufe = 1;
        /// <summary>Nur bei der Uhr: eine Zeile, bei Stufe 2 eine zweite.</summary>
        public MehrZeile Zeile, Zweite;
        /// <summary>Große Zahl vorn (Restzeit); leer = Titel steht vorn.</summary>
        public string Zahl = "";
        public string Titel = "", Text = "", Fuss = "";
        public string Z = "kreis"; public IImage Bild; public Color? Farbe;
        public double? Wert;
        /// <summary>Knöpfe der Stufe 2; ohne T nur das Zeichen.</summary>
        public List<Feld> Knoepfe = new List<Feld>();
        /// <summary>So groß ist die Island ausgefaltet.</summary>
        public static (double W, double H) Mass(bool musik, int stufe) => stufe == 2 ? (musik ? (320, 98) : (300, 94)) : (musik ? 300 : 264, 64);
    }

    /// <summary>Kleine Rechenhilfen für Bewegungen.</summary>
    static class R
    {
        public static double Klemm(double v, double a = 0, double b = 1) => v < a ? a : v > b ? b : v;
        public static double Weich(double t) => t * t * (3 - 2 * t);
        public static double Sinus(double t) => (1 - Math.Cos(Math.PI * Klemm(t))) / 2;
        public static double Aus(double t) => 1 - Math.Pow(1 - Klemm(t), 3);
        public static double Ein(double t) => Math.Pow(Klemm(t), 3);
        public static double Stueck(double t, double von, double bis) => Klemm((t - von) / (bis - von));
        /// <summary>Zufall mit fester Saat: jedes Mal dieselben Zahlen.</summary>
        public static Func<double> Zufall(int saat)
        {
            uint s = (uint)saat; if (s == 0) s = 1;
            return () => { s = unchecked((uint)((int)(s ^ s >> 15) * unchecked((int)2246822519u)) + 0x9e3779b9u); return s / 4294967296.0; };
        }
    }

    static class LayoutTexte
    {
        /// <summary>Farbe zum Weitergeben, wo Rot und Grün nur Schmuck wären.</summary>
        public static Color? Schmuck(Color c) => c == Ui.Red || c == Ui.Green || c == Ui.WhiteC || c == Ui.Gray ? null : c;
        /// <summary>„in 28 Min.“, „in 3 Std.“, „morgen“, „Mo“.</summary>
        public static string Bis(DateTime t, DateTime jetzt)
        {
            double min = (t - jetzt).TotalMinutes;
            if (min < 60) return "in " + Math.Max(1, (int)Math.Ceiling(min)) + " Min.";
            if (t.Date == jetzt.Date) return "in " + (int)Math.Round(min / 60) + " Std.";
            return t.Date == jetzt.Date.AddDays(1) ? "morgen" : (t.Date - jetzt.Date).TotalDays < 7 ? t.ToString("ddd", Ui.De) : t.ToString("d. MMM", Ui.De).TrimEnd('.');
        }
    }

    /// <summary>Selbst gezeichnete Linien-Zeichen, 24 × 24 groß.</summary>
    static class Zeichen
    {
        public static readonly Dictionary<string, string> Linien = new Dictionary<string, string>
        {
            ["spulvor"] = "M5,5 L14,12 L5,19 Z M18,5 V19", ["spulrueck"] = "M19,5 L10,12 L19,19 Z M6,5 V19", ["spiel"] = "M7,4.5 L19,12 L7,19.5 Z",
            ["musik"] = "M9,18 V5 L19,3 V16 M9,18 A3,3 0 1 1 3,18 A3,3 0 0 1 9,18 M19,16 A3,3 0 1 1 13,16 A3,3 0 0 1 19,16",
            ["ton"] = "M4,9.5 H8 L13,5 V19 L8,14.5 H4 Z M16.5,9 Q18.5,12 16.5,15 M19,6.5 Q22.5,12 19,17.5",
            ["kopf"] = "M4,14 V12 A8,8 0 0 1 20,12 V14 M4,14 H7 V20 H5.5 A1.5,1.5 0 0 1 4,18.5 Z M20,14 H17 V20 H18.5 A1.5,1.5 0 0 0 20,18.5 Z",
            ["sonne"] = "M16,12 A4,4 0 1 1 8,12 A4,4 0 0 1 16,12 M12,2 V4.5 M12,19.5 V22 M2,12 H4.5 M19.5,12 H22 M5,5 L6.8,6.8 M17.2,17.2 L19,19 M5,19 L6.8,17.2 M17.2,6.8 L19,5",
            ["mond"] = "M14.5,4 A8.5,8.5 0 1 0 20.5,14.5 A7,7 0 0 1 14.5,4 Z",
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
    }
}
