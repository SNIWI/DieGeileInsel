using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>
    /// Regeln für das Licht, das bei einem Hinweis um den Rand läuft, ohne Oberfläche: welche Einstellung wo gilt und wo Kopf und Ende
    /// des Lichts zu jeder Zeit sind. Gezeichnet wird es in Effekte/Randlicht.cs.
    /// </summary>
    public static class Lights
    {
        public const string Back = "back", Once = "once", Close = "close", Off = "off";
        public static readonly string[] Ends = { Back, Once, Close, Off };
        public static readonly string[] EndNames = { "Von hinten nach vorne", "Alles auf einmal", "Rahmen schließen", "Kein Licht" };

        /// <summary>Wo ein Licht laufen kann: im Zelda-Layout, an der schwarzen Island und an den kleinen Kreisen.</summary>
        public const string Game = "game", Plain = "plain", Ring = "ring";
        public static readonly (string Key, string Name)[] Places = { (Game, "Zelda-Layouts"), (Plain, "Schwarze Island"), (Ring, "Kleine Kreise") };

        public static readonly (string Key, string Name)[] Kinds =
        {
            ("", "Von selbst"), ("comet", "Komet"), ("line", "Streifen"), ("thread", "Faden"), ("trace", "Leiterbahn"),
            ("squares", "Quadrate"), ("sparks", "Funkenflug"), ("double", "Doppelt")
        };
        public static readonly string[] Speeds = { "slow", "normal", "fast" };
        public static readonly string[] SpeedNames = { "Langsam", "Normal", "Schnell" };
        static readonly LightLook plain = new LightLook();

        // ---------------- Anlässe ----------------
        /// <summary>Wozu ein Licht läuft. Jeder Anlass kann sein eigenes haben (LightLook.When); alles andere nimmt die allgemeine Art.</summary>
        public const string Message = "message", Ask = "ask", Done = "done", Error = "error";
        public static readonly (string Key, string Name, string Sub)[] Occasions =
        {
            (Message, "Nachricht", "Jemand schreibt oder ruft an"), (Ask, "Claude fragt", "Claude wartet auf deine Antwort"),
            (Done, "Fertig", "Claude, Timer oder Download ist fertig"), (Error, "Fehler", "Etwas ist schiefgegangen oder dringend")
        };

        /// <summary>Weitere Anlässe, nur unter Windows. Sie haben von selbst kein eigenes Licht: „Akku voll“ leuchtet wie bisher, ein Modus nur, wenn man ihm eins gibt.</summary>
        public const string Full = "full", Quiet = "quiet";
        public static readonly (string Key, string Name, string Sub)[] More =
        {
            (Full, "Akku voll", "Der Akku hat die eingestellte Grenze erreicht"), (Quiet, "Modus geht an", "„Nicht stören“, „Arbeiten“ und die anderen Modi")
        };
        /// <summary>Hat dieser Anlass ein ausgesuchtes Licht?</summary>
        public static bool HasOwn(LightLook l, string why) => l.When != null && l.When.TryGetValue(why, out var own) && own != "" && Choices.Any(c => c.Key == own);

        /// <summary>Vorschlag „Kräfte einsetzen“: welche Kraft zu welchem Anlass passt.</summary>
        public static readonly (string Why, string Kind)[] Champions = { (Full, "quellteich"), (Done, "steilflug"), (Quiet, "felshuelle"), (Error, "donnerschlag"), (Ask, "schwur") };

        /// <summary>Lichter der Zelda-Layouts: für welches Spiel und welchen Anlass sie gedacht sind. Gezeichnet werden sie in Effekte/Zelda/Schein.cs.</summary>
        public static readonly (string Key, string Name, string Game, string Why)[] Special =
        {
            ("erwacht", "Schrein erwacht", "wild", Message), ("sternbild", "Sternbild", "wild", Ask), ("huelle", "Lichtschluss", "wild", Done), ("zielstrahl", "Zielstrahl", "wild", Error),
            ("spirale", "Lichtspirale", "himmel", Message), ("bodenringe", "Bodenringe", "himmel", Ask), ("vierlichter", "Vier Lichter", "himmel", Done), ("dunst", "Roter Dunst", "himmel", Error),
            ("faeden", "Goldene Fäden", "zwie", Message), ("schattenlinien", "Schattenlinien", "zwie", Ask), ("traenen", "Lichttränen", "zwie", Done), ("schattentor", "Schattentor", "zwie", Error),
            // die vier Kräfte und ihr Schwur: laufen nur, wenn man sie aussucht (Effekte/Zelda/ScheinKraefte.cs)
            ("quellteich", "Quellteich", "wild", ""), ("steilflug", "Steilflug", "wild", ""), ("felshuelle", "Felshülle", "wild", ""), ("donnerschlag", "Donnerschlag", "wild", ""), ("schwur", "Vierer-Schwur", "wild", ""),
            // frei: gehören zu keinem Spiel und keinem Anlass, laufen nur, wenn man sie aussucht
            ("lichtstoss", "Lichtstoß", "", ""), ("bluetenfest", "Blütenfest", "", ""), ("windstoss", "Windstoß", "", ""), ("sternschnuppe", "Sternschnuppe", "", ""), ("wellenschlag", "Wellenschlag", "", "")
        };
        /// <summary>„Rundlauf vom Spiel“: das eigene Licht des Layouts, das einmal um den Rand läuft.</summary>
        public const string Round = "round";
        /// <summary>Alles, was sich als Art aussuchen lässt.</summary>
        public static readonly (string Key, string Name)[] Choices = Kinds.Concat(new[] { (Round, "Rundlauf vom Spiel") }).Concat(Special.Select(x => (x.Key, x.Name))).ToArray();
        public static bool IsSpecial(string kind) => Special.Any(x => x.Key == kind);
        /// <summary>Freies Licht: nimmt die Farben des Layouts, das gerade an ist, sonst die Farbe des Hinweises.</summary>
        public static bool IsFree(string kind) => Special.Any(x => x.Key == kind && x.Game == "");

        /// <summary>Anlass eines Ereignisses. red = in der Fehlerfarbe, waits = Claude wartet auf dich. null = kein besonderer Anlass.</summary>
        public static string WhyOf(string evt, bool red, bool waits) =>
            red || evt == "batcrit" ? Error : waits || evt == "claudewait" ? Ask : evt switch { "message" or "call" => Message, "claude" or "timer" or "download" => Done, _ => null };

        /// <summary>
        /// Welches Licht läuft: erst die Wahl für den Anlass, dann die allgemeine Art, sonst von selbst. Von selbst heißt im Zelda-Layout (game) das Licht
        /// des Spiels für diesen Anlass, bei allem anderen der Rundlauf, und ohne Layout „“ (Komet oder schlichter Streifen).
        /// </summary>
        public static string Pick(LightLook l, string why, string game)
        {
            string kind = why != null && l.When != null && l.When.TryGetValue(why, out var own) && Choices.Any(c => c.Key == own) ? own : "";
            if (kind == "") kind = KindOf(l);
            if (kind == "") kind = game == null ? "" : why == null ? Round : Special.FirstOrDefault(x => x.Game == game && x.Why == why).Key ?? Round;
            return kind == Round && game == null ? "" : kind;
        }
        public static string NameOf(string kind) => Choices.FirstOrDefault(c => c.Key == kind).Name ?? Choices[0].Name;

        /// <summary>Stärke: Leuchten und Menge.</summary>
        public static readonly string[] Powers = { "soft", "normal", "strong" };
        public static readonly string[] PowerNames = { "Dezent", "Normal", "Kräftig" };
        public static double PowerOf(LightLook l) => l.Power == "soft" ? 0.6 : l.Power == "strong" ? 1.5 : 1;

        /// <summary>Was an dieser Stelle gilt: überall dasselbe, außer „Jede Stelle einzeln“ ist an.</summary>
        public static LightLook For(Settings s, string place) =>
            s.LightEach && s.Lights != null && place != null && s.Lights.TryGetValue(place, out var own) && own != null ? own : s.Light ?? plain;

        public static string EndOf(LightLook l) => Ends.Contains(l.End) ? l.End : Back;
        /// <summary>Unbekanntes zählt als „Von selbst“.</summary>
        public static string KindOf(LightLook l) => Choices.Any(k => k.Key == l.Kind) ? l.Kind : "";
        public static double SpeedOf(LightLook l) => l.Speed == "slow" ? 0.6 : l.Speed == "fast" ? 1.7 : 1;

        // ---------------- Lauf ----------------
        /// <summary>Sekunden, die der Kopf unterwegs ist, und wie viel später das Ende folgt.</summary>
        public const double Run = 1.75, After = 0.62;

        /// <summary>Weich los, zügig herum, weich an (wie SineEase), 0 bis 1.</summary>
        public static double Ease(double k) => (1 - Math.Cos(Math.PI * Math.Max(0, Math.Min(1, k)))) / 2;

        /// <summary>Wie lange das Licht zu sehen ist.</summary>
        public static double Length(string end, double speed) => (end == Back ? Run + After : end == Close ? Run + 1.0 : Run + 0.25) / speed;

        /// <summary>Wie viele Runden: Auf einem geschlossenen Rand ein Stück weiter als einmal herum, der Rahmen schließt sich genau nach einer.</summary>
        public static double Rounds(string end, bool closed, string kind) => !closed || end == Close ? 1 : kind == "double" ? 0.75 : 1.25;

        /// <summary>
        /// Kopf und Ende des Lichts nach t Sekunden, als Strecke auf einem Rand der Länge u, dazu die Deckkraft.
        /// „back“: Das Ende startet später und holt den Kopf ein. „once“: fester Schweif, alles verblasst zusammen. „close“: Das Ende bleibt stehen, bis der Rahmen zu ist.
        /// </summary>
        public static (double Head, double Tail, double Alpha) At(double t, double u, string end, bool closed, double speed, string kind = "")
        {
            t *= speed;
            double way = u * Rounds(end, closed, kind), head = way * Ease(t / Run), tail, all = Length(end, 1);
            double alpha = Math.Min(1, Math.Max(0, t / 0.16));
            double Out(double from) { double k = Math.Max(0, Math.Min(1, (t - from) / (all - from))); return 1 - k * k * (3 - 2 * k); }
            if (end == Close) { tail = 0; alpha *= Out(Run + 0.25); }
            else if (end == Once) { tail = Math.Max(0, head - u * 0.42); alpha *= Out(1.0); }
            else tail = Math.Max(way * Ease((t - After) / Run), head - u * 0.5);
            return (head, Math.Min(head, tail), alpha);
        }
    }
}
