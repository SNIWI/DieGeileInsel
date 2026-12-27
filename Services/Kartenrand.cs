using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Einstellungen der runden Karte in den Zelda-Layouts (Einstellungen › Zelda-Layouts › Karte). Regeln dazu: Rim.</summary>
    public sealed class MapRim
    {
        /// <summary>Rand der Karte als Uhr mit Pins; false = Karte wie im Spiel, ohne Pins.</summary>
        public bool On { get; set; } = true;
        /// <summary>Ausgeschaltete Arten (Schlüssel aus Rim.Kinds). Neue Arten sind so von selbst an.</summary>
        public List<string> Hidden { get; set; } = new List<string>();
        /// <summary>Eigene Farbe je Art („#RRGGBB“); fehlt sie, gilt die vom Spiel.</summary>
        public Dictionary<string, string> Colors { get; set; } = new Dictionary<string, string>();
        /// <summary>So weit schaut der Rand voraus: 6, 12 oder 24 Stunden. Bei 24 ist er eine 24-Stunden-Uhr mit dem Mittag oben.</summary>
        public int Hours { get; set; } = 12;
        /// <summary>Leuchtender Bogen von jetzt bis zum nächsten Pin.</summary>
        public bool Arc { get; set; } = true;
        /// <summary>Stunden am Rand: off, dots, lines oder numbers.</summary>
        public string Ticks { get; set; } = "lines";
        /// <summary>Text unten in der Karte: off, in („in 28 Min.“), time („15:00 Uhr“) oder name.</summary>
        public string Note { get; set; } = "in";
        /// <summary>Größe der Pins: small, normal oder big.</summary>
        public string Size { get; set; } = "normal";
        /// <summary>Pins auch in der kleinen Ansicht, nicht nur auf der Startseite.</summary>
        public bool Small { get; set; } = true;
        /// <summary>Puls vor einem Termin: off, soft oder strong.</summary>
        public string Pulse { get; set; } = "soft";
        /// <summary>So viele Minuten vorher fängt er an.</summary>
        public int PulseFrom { get; set; } = 30;
        /// <summary>Bei allen Pins statt nur bei Terminen und Merkern.</summary>
        public bool PulseAll { get; set; }
        /// <summary>Klick in die Mitte: page = passende Seite, wheel = Schnellrad.</summary>
        public string Click { get; set; } = "page";
        /// <summary>Die acht Felder im Schnellrad (Schlüssel aus DashTiles).</summary>
        public List<string> Wheel { get; set; } = new List<string>(Rim.WheelStart);
        /// <summary>Mausrad über der Karte blättert durch das, was sie zeigt.</summary>
        public bool Scroll { get; set; } = true;
        /// <summary>Was beim Blättern ausgelassen wird (Schlüssel aus Rim.Faces).</summary>
        public List<string> SkipFaces { get; set; } = new List<string> { "welt" };
        /// <summary>Punkte unter der Karte, einer je Inhalt.</summary>
        public bool Dots { get; set; } = true;
        /// <summary>Klick auf eine freie Uhrzeit setzt einen Merker.</summary>
        public bool Marks { get; set; } = true;
        /// <summary>So viele Minuten vorher meldet sich ein Merker (0, 5 oder 10).</summary>
        public int Early { get; set; }

        /// <summary>Kaputte oder unbekannte Werte aus der Datei gelten als Standard.</summary>
        public void Fix()
        {
            Hidden ??= new List<string>(); Colors ??= new Dictionary<string, string>(); SkipFaces ??= new List<string>();
            if (!Rim.Spans.Contains(Hours)) Hours = 12;
            if (!Rim.TickKinds.Contains(Ticks)) Ticks = "lines";
            if (!Rim.Notes.Contains(Note)) Note = "in";
            if (!Rim.Sizes.Contains(Size)) Size = "normal";
            if (!Rim.Pulses.Contains(Pulse)) Pulse = "soft";
            if (!Rim.Froms.Contains(PulseFrom)) PulseFrom = 30;
            if (Click != "wheel") Click = "page";
            if (!Rim.Earlies.Contains(Early)) Early = 0;
            Wheel = Rim.EightOf(Wheel);
        }
    }

    /// <summary>Eigener Merker am Rand der Karte: Zur Uhrzeit meldet sich die Island. Bleibt auf dem PC.</summary>
    public sealed class MapMark
    {
        public DateTime At { get; set; }
        public string Text { get; set; } = "";
    }

    /// <summary>Etwas mit Uhrzeit am Rand der Karte.</summary>
    public sealed class RimPin
    {
        /// <summary>termin, regen, sonne, akku, timer, fokus oder eigen.</summary>
        public string Kind = "termin";
        public DateTime At;
        public string Text = "", Icon = "kalender";
        /// <summary>Seite beim Antippen („s:calendar“); null = keine.</summary>
        public string Go;
        public string Stand => Kind + At.ToString("ddHHmm") + Text;
    }

    /// <summary>
    /// Der Rand der runden Karte als Uhr: was wo sitzt, was als Nächstes kommt und wie der Puls schneller wird.
    /// Ohne Oberfläche, geprüft in Tests/Pruefung. Gezeichnet wird in Effekte/Zelda/Kartenrand.cs.
    /// </summary>
    public static class Rim
    {
        public static readonly (string Key, string Name)[] Kinds =
        {
            ("termin", "Termine"), ("regen", "Regen und Schnee"), ("sonne", "Sonnenaufgang und Sonnenuntergang"), ("akku", "Akku leer oder voll"), ("timer", "Timer"), ("fokus", "Ende eines Modus"), ("eigen", "Eigene Merker")
        };
        public static readonly int[] Spans = { 6, 12, 24 }, Froms = { 10, 30, 60 }, Earlies = { 0, 5, 10 };
        public static readonly string[] TickKinds = { "off", "dots", "lines", "numbers" }, Notes = { "off", "in", "time", "name" }, Sizes = { "small", "normal", "big" }, Pulses = { "off", "soft", "strong" };
        /// <summary>Was die Karte zeigen kann, in der Reihenfolge beim Blättern.</summary>
        public static readonly string[] Faces = { "tag", "wetter", "musik", "timer", "akku", "system", "welt" };
        public static readonly string[] WheelStart = { "timer", "note", "clipboard", "sound", "calendar", "focus", "office", "system" };
        /// <summary>Mehr passen nicht nebeneinander.</summary>
        public const int Most = 8;

        /// <summary>Immer genau acht verschiedene Felder: Fehlende werden aus der Grundauswahl ergänzt.</summary>
        public static List<string> EightOf(IEnumerable<string> keys) => (keys ?? WheelStart).Where(k => !string.IsNullOrEmpty(k)).Concat(WheelStart).Distinct().Take(8).ToList();

        /// <summary>Ist die Karte eine 24-Stunden-Uhr, dauert eine Runde den ganzen Tag, sonst einen halben.</summary>
        public static int Round(int hours) => hours == 24 ? 1440 : 720;
        /// <summary>Winkel einer Uhrzeit (Minuten seit Mitternacht), 0 = oben, im Uhrzeigersinn.</summary>
        public static double Angle(double min, int hours)
        {
            double a = hours == 24 ? (min / 1440 - .5) * 360 : min / 720 * 360;
            return (a % 360 + 360) % 360;
        }
        /// <summary>Uhrzeit an einem Winkel, auf fünf Minuten gerundet: die nächste, die noch kommt (Minuten seit Mitternacht heute, morgen ab 1440).</summary>
        public static int At(double angle, double now, int hours)
        {
            int round = Round(hours), m = (int)Math.Round(angle / 360 * round / 5) * 5 + (hours == 24 ? 720 : 0);
            m = (m % round + round) % round;
            while (m <= now + 3) m += round;
            return m;
        }
        /// <summary>Abstand zweier Uhrzeiten auf dem Rand, in Grad.</summary>
        public static double Apart(double a, double b, int hours) { double d = Math.Abs(Angle(a, hours) - Angle(b, hours)); return Math.Min(d, 360 - d); }

        public static double Minutes(DateTime at, DateTime day) => (at - day.Date).TotalMinutes;

        /// <summary>Was am Rand steht: eingeschaltet, noch nicht vorbei, in der gewählten Zeit, nach Uhrzeit. Eigene Merker gelten eine ganze Runde.</summary>
        public static List<RimPin> Pick(IEnumerable<RimPin> all, MapRim look, DateTime now)
        {
            if (!look.On) return new List<RimPin>();
            return all.Where(p => !look.Hidden.Contains(p.Kind) && p.At > now && p.At < now.AddMinutes(p.Kind == "eigen" ? Round(look.Hours) : look.Hours * 60)).OrderBy(p => p.At).ThenBy(p => Array.FindIndex(Kinds, k => k.Key == p.Kind)).Take(Most).ToList();
        }
        /// <summary>Liegen Pins zu dicht, rückt jeder zweite nach innen.</summary>
        public static bool[] Inner(IReadOnlyList<double> minutes, int hours)
        {
            var r = new bool[minutes.Count];
            for (int i = 1; i < r.Length; i++) r[i] = Apart(minutes[i - 1], minutes[i], hours) < 16.5 && !r[i - 1];
            return r;
        }

        public static string Clock(double min) { int m = (int)Math.Round(min); return m / 60 % 24 + ":" + (m % 60).ToString("00"); }
        /// <summary>„gleich“, „in 28 Min.“, „in 2 Std. 5 Min.“</summary>
        public static string In(double min)
        {
            int m = (int)Math.Ceiling(min - .01);
            if (m < 1) return "gleich";
            if (m < 60) return "in " + m + " Min.";
            return "in " + m / 60 + " Std." + (m % 60 > 0 ? " " + m % 60 + " Min." : "");
        }
        /// <summary>Text unten in der Karte.</summary>
        public static string Note(string kind, RimPin next, DateTime now)
        {
            if (kind == "off") return "";
            if (next == null) return "nichts in Sicht";
            return kind == "time" ? next.At.ToString("H:mm") + " Uhr" : kind == "name" ? next.Text : In((next.At - now).TotalMinutes);
        }

        // ---------------- Puls ----------------
        public static double Power(string pulse) => pulse == "strong" ? 1 : pulse == "soft" ? .6 : 0;
        /// <summary>Der Pin, vor dem die Karte pulsiert; null = Ruhe.</summary>
        public static RimPin Beats(IEnumerable<RimPin> pins, MapRim look, DateTime now) =>
            look.Pulse == "off" ? null : pins.FirstOrDefault(p => (look.PulseAll || p.Kind is "termin" or "eigen") && p.At > now && (p.At - now).TotalMinutes <= look.PulseFrom);
        /// <summary>0 = gerade erst angefangen, 1 = gleich so weit.</summary>
        public static double Near(double minutes, int from) => Math.Max(0, Math.Min(1, (from - minutes) / Math.Max(1, from - 2.0)));
        /// <summary>Dauer eines Schlags in Sekunden: je näher, desto schneller.</summary>
        public static double Beat(double near) => 2.6 + (.55 - 2.6) * near;
        /// <summary>Pause bis zur nächsten Folge in Sekunden. Dazwischen steht die Karte still und kostet nichts.</summary>
        public static double Pause(double near, string pulse) => (60 + (6 - 60) * near) * (pulse == "strong" ? .5 : 1);

        // ---------------- Blättern ----------------
        /// <summary>Was beim Blättern drankommt. empty = hat gerade nichts zu zeigen (kein Wetter, kein Timer …).</summary>
        public static List<string> Turn(MapRim look, string now, params string[] empty) => Faces.Where(f => f == now || !look.SkipFaces.Contains(f) && !empty.Contains(f)).ToList();
        public static string Next(List<string> faces, string now, int step)
        {
            if (faces.Count == 0) return now;
            int i = faces.IndexOf(now);
            return faces[((i < 0 ? 0 : i + step) % faces.Count + faces.Count) % faces.Count];
        }

        // ---------------- Merker ----------------
        /// <summary>Fällige Merker, auch verpasste (der PC war aus).</summary>
        public static List<MapMark> Due(IEnumerable<MapMark> marks, int early, DateTime now) => marks.Where(m => m != null && m.At.AddMinutes(-early) <= now).OrderBy(m => m.At).ToList();
        /// <summary>„15:00 Uhr“, „in 5 Min., um 15:00 Uhr“ oder „war um 9:30 Uhr“.</summary>
        public static string DueText(DateTime at, DateTime now)
        {
            string clock = at.ToString("H:mm") + " Uhr";
            double left = (at - now).TotalMinutes;
            if (left > .5) return In(left) + ", um " + clock;
            if (left > -2) return "Jetzt, " + clock;
            return "Verpasst: " + (at.Date == now.Date ? "" : at.Date == now.Date.AddDays(-1) ? "gestern " : at.ToString("d.M. ")) + clock;
        }
    }
}
