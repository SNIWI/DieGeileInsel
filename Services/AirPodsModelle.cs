using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Was ein AirPods-Modell kann. Danach richtet sich, welche Knöpfe die Island zeigt.</summary>
    [Flags]
    public enum PodCan
    {
        None = 0,
        Ear = 1,            // Ohrerkennung
        Mic = 2,            // Mikrofon links / rechts wählen
        Press = 4,          // Tempo beim doppelten Drücken
        Hold = 8,           // Dauer beim Gedrückthalten
        Tone = 16,          // Lautstärke der Hinweistöne
        Personal = 32,      // Lautstärke anpassen
        Modes = 64,         // Geräuschkontrolle
        Adaptive = 128,     // Modus „Adaptiv“
        Talk = 256,         // Konversationserkennung
        OneBud = 512,       // ANC auch mit einem AirPod
        AllowOff = 1024,    // „Aus“ im Wechsel erlaubt
    }

    /// <summary>
    /// Tabelle der Modelle (nach Apples Benutzerhandbuch), gesucht über den Namen oder die Modellnummer.
    /// Kein WPF, keine Windows-Aufrufe – wird in Tests/Pruefung geprüft.
    /// </summary>
    public static class PodModels
    {
        const PodCan Stem = PodCan.Press | PodCan.Hold | PodCan.Tone;
        const PodCan Gen1 = PodCan.Ear | PodCan.Mic;
        const PodCan Gen3 = Gen1 | Stem;
        const PodCan Gen4 = Gen3 | PodCan.Personal;
        const PodCan Gen4Anc = Gen4 | PodCan.Modes | PodCan.Adaptive | PodCan.Talk | PodCan.OneBud;
        const PodCan Pro1 = Gen3 | PodCan.Modes | PodCan.OneBud;
        const PodCan Pro2 = Gen4Anc | PodCan.AllowOff;
        const PodCan Max1 = PodCan.Ear | Stem | PodCan.Modes;
        const PodCan Max2 = Max1 | PodCan.Adaptive | PodCan.Talk | PodCan.Personal;

        /// <summary>Unbekanntes Modell: alles anbieten, was die AirPods selbst melden.</summary>
        public const PodCan Unknown = Pro2;

        static readonly (string Name, PodCan Can, string[] Numbers)[] Table =
        {
            ("AirPods 1", Gen1, new[] { "A1523", "A1722" }),
            ("AirPods 2", Gen1, new[] { "A2032", "A2031" }),
            ("AirPods 3", Gen3, new[] { "A2565", "A2564" }),
            ("AirPods 4 (ANC)", Gen4Anc, new[] { "A3056", "A3055", "A3057" }),
            ("AirPods 4", Gen4, new[] { "A3053", "A3050", "A3054" }),
            ("AirPods 5", Gen4Anc, new[] { "A3531", "A3532", "A3533", "A3439", "A3440", "A3441" }),
            ("AirPods Pro 3", Pro2, new[] { "A3063", "A3064", "A3065" }),
            ("AirPods Pro 2", Pro2, new[] { "A2931", "A2699", "A2698", "A3047", "A3048", "A3049" }),
            ("AirPods Pro 1", Pro1, new[] { "A2084", "A2083" }),
            ("AirPods Max 2", Max2, Array.Empty<string>()),
            ("AirPods Max 1", Max1, new[] { "A2096", "A3184" }),
        };

        /// <summary>Verschiedene Schreibweisen auf einen Namen bringen: „AirPods (3. Gen)“ → „AirPods 3“, „AirPods Pro“ → „AirPods Pro 1“.</summary>
        static string Plain(string model)
        {
            var m = (model ?? "").Trim();
            for (int g = 1; g <= 3; g++) if (m == $"AirPods ({g}. Gen)") return "AirPods " + g;
            m = m.Replace(" (USB-C)", "");
            return m == "AirPods Pro" || m == "AirPods Max" ? m + " 1" : m;
        }

        public static PodCan Of(string model)
        {
            var m = Plain(model);
            foreach (var t in Table) if (string.Equals(t.Name, m, StringComparison.OrdinalIgnoreCase)) return t.Can;
            return Unknown;
        }

        /// <summary>„A3056“ → „AirPods 4 (ANC)“; unbekannt → null.</summary>
        public static string ByNumber(string number) => Table.FirstOrDefault(t => t.Numbers.Contains(number)).Name;

        /// <summary>Die wählbaren Modi in der Reihenfolge der Knöpfe. „Aus“ nur, wo es das am Gerät auch gibt.</summary>
        public static List<(string Label, byte Mode)> Modes(PodCan can)
        {
            var l = new List<(string, byte)>();
            if (!can.HasFlag(PodCan.Modes)) return l;
            if (can.HasFlag(PodCan.AllowOff) || !can.HasFlag(PodCan.Adaptive)) l.Add(("Aus", PodMode.Off));
            l.Add(("Transparenz", PodMode.Transparency));
            if (can.HasFlag(PodCan.Adaptive)) l.Add(("Adaptiv", PodMode.Adaptive));
            l.Add(("ANC", PodMode.Anc));
            return l;
        }

        /// <summary>Der nächste Modus für das Tastenkürzel.</summary>
        public static byte Next(PodCan can, byte? now)
        {
            var l = Modes(can);
            if (l.Count == 0) return 0;
            int i = l.FindIndex(m => m.Mode == now);
            return l[(i + 1) % l.Count].Mode;
        }

        /// <summary>
        /// „Gedrückt halten wechselt zwischen“: einen Modus an- oder abwählen. Zwei müssen übrig bleiben,
        /// sonst nehmen die AirPods die Auswahl nicht an.
        /// </summary>
        public static int ToggleCycle(int cycle, int bit)
        {
            int next = cycle ^ bit, n = 0;
            for (int b = next; b != 0; b >>= 1) n += b & 1;
            return n >= 2 ? next : cycle;
        }
    }

    /// <summary>Die Zahlen der Modi im AirPods-Protokoll, dazu Namen für die Oberfläche und für wair-pods.</summary>
    public static class PodMode
    {
        public const byte Off = 1, Anc = 2, Transparency = 3, Adaptive = 4;

        public static string Name(byte? mode) => mode switch
        {
            Off => "Aus", Anc => "Geräuschunterdrückung", Transparency => "Transparenz", Adaptive => "Adaptiv", _ => "–"
        };

        /// <summary>Wert für „wair-pods.exe --listening-mode“ (so in den Einstellungen der Modi gespeichert).</summary>
        public static string Key(byte? mode) => mode switch
        {
            Off => "off", Anc => "anc", Transparency => "transparency", Adaptive => "adaptive", _ => ""
        };

        public static byte? Parse(string key) => (key ?? "").Trim().ToLowerInvariant() switch
        {
            "off" => Off,
            "anc" or "noisecancellation" or "noise-cancellation" => Anc,
            "transparency" => Transparency,
            "adaptive" => Adaptive,
            _ => null
        };

        /// <summary>Bit in der Auswahl „Gedrückt halten wechselt“ (Einstellung 0x1A).</summary>
        public static int Bit(byte mode) => 1 << (mode == Off ? 0 : mode == Anc ? 1 : mode == Transparency ? 2 : 3);
    }
}
