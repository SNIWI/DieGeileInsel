using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>
    /// Regeln für das Aussehen der Kreise neben der Island (Einstellungen › Ringe &amp; Rangfolge › Aussehen der Kreise), ohne Oberfläche:
    /// Welcher Kreis bekommt welches Aussehen, wann wird das Symbol dunkel, welche Farbe hat der breite Kreis.
    /// </summary>
    public static class RingStyles
    {
        public const string Isle = "isle", Normal = "normal", Game = "game";
        public static readonly string[] Modes = { Isle, Normal, Game };
        static readonly RingLook plain = new RingLook();

        /// <summary>Aussehen eines Kreises: sein eigenes, sonst das von „Alle Kreise“. kind = null: Kreise ohne eigenen Eintrag („+2“).</summary>
        public static RingLook For(Settings s, string kind) =>
            kind != null && s.RingLooks != null && s.RingLooks.TryGetValue(kind, out var own) && own != null ? own : s.RingLook ?? plain;

        /// <summary>Was wirklich gilt: Ein Layout, das es nicht (mehr) gibt, zählt wie „Wie die Island“.</summary>
        public static string ModeOf(RingLook l) => l.Mode == Normal ? Normal : l.Mode == Game && GameStyles.Find(l.Style) != null ? Game : Isle;

        /// <summary>Beim ersten „Eigener Stil“: der Stil der Island, sonst der erste.</summary>
        public static string FirstStyle(Settings s) => GameStyles.Find(s.GameStyle)?.Key ?? GameStyles.All[0].Key;

        /// <summary>„Eigener Stil“, „Normal“ oder „Wie die Island“ einstellen; Stil und Farben bleiben für später gespeichert.</summary>
        public static void SetMode(Settings s, RingLook l, string mode)
        {
            l.Mode = Modes.Contains(mode) ? mode : Isle;
            if (l.Mode == Game && GameStyles.Find(l.Style) == null) l.Style = FirstStyle(s);
        }

        // ---------------- Farben ----------------
        public readonly struct Rgb
        {
            public readonly byte R, G, B;
            public Rgb(byte r, byte g, byte b) { R = r; G = g; B = b; }
            /// <summary>Helligkeit von 0 bis 1, wie das Auge sie sieht.</summary>
            public double Light => (0.3 * R + 0.59 * G + 0.11 * B) / 255;
            public override string ToString() => $"#{R:X2}{G:X2}{B:X2}";
        }

        /// <summary>Ist der Grund hell (Verlauf: im Mittel), wird das Symbol dunkel.</summary>
        public static bool Bright(IReadOnlyCollection<Rgb> ground) => ground != null && ground.Count > 0 && ground.Average(c => c.Light) > 0.55;

        /// <summary>Farbe des Symbols auf einem farbigen Grund, solange keine ausgesucht ist.</summary>
        public static Rgb OnGround(IReadOnlyCollection<Rgb> ground) => Bright(ground) ? new Rgb(0x14, 0x14, 0x14) : new Rgb(0xFF, 0xFF, 0xFF);

        /// <summary>So hell darf der breite Kreis höchstens sein: Weiße und graue Schrift bleibt darauf lesbar.</summary>
        public const double ShadeLight = 0.17;

        /// <summary>Dunkler Ton derselben Farbe für den aufgegangenen Kreis.</summary>
        public static Rgb Shade(Rgb c)
        {
            double k = c.Light <= ShadeLight ? 1 : ShadeLight / c.Light;
            return new Rgb((byte)Math.Round(c.R * k), (byte)Math.Round(c.G * k), (byte)Math.Round(c.B * k));
        }

        // ---------------- Leuchtfarben der Island im Dark Mode ----------------
        /// <summary>Eigene Leuchtfarben je Stil („#RRGGBB #RRGGBB“, leer = die vom Spiel).</summary>
        public static (string A, string B) Inks(Settings s, string style)
        {
            if (style == null || s.GameInk == null || !s.GameInk.TryGetValue(style, out var both) || both == null) return ("", "");
            var part = both.Split(' ');
            string One(int i) => part.Length > i && part[i] != "-" ? part[i] : "";
            return (One(0), One(1));
        }

        public static void SetInk(Settings s, string style, int which, string hex)
        {
            var (a, b) = Inks(s, style);
            if (which == 0) a = hex ?? ""; else b = hex ?? "";
            if (a == "" && b == "") s.GameInk.Remove(style);
            else s.GameInk[style] = (a == "" ? "-" : a) + " " + (b == "" ? "-" : b);
        }
    }
}
