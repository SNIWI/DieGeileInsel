using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DynamicIsland
{
    /// <summary>Was jemand im Claude-Büro gerade tut.</summary>
    public enum OfficeState
    {
        /// <summary>Arbeitet am Tisch.</summary>
        Working,
        /// <summary>Braucht eine Erlaubnis oder Antwort: kommt nach vorne.</summary>
        Asking,
        /// <summary>Fertig und noch nicht angesehen: steht vor deinem Büro an (nur Chats).</summary>
        Queued,
        /// <summary>Fertig und angesehen: Pause am Tisch bis zur nächsten Nachricht (nur Chats).</summary>
        Resting
    }

    /// <summary>
    /// Eine Figur im Claude-Büro: ein Chat von Claude Code oder ein Subagent, der für einen Chat arbeitet.
    /// Ohne Oberfläche und ohne Dateien, damit Daten (Buero.cs) und Zeichnung (PixelBuero.cs) sich nur hierauf verlassen.
    /// </summary>
    public sealed class OfficePerson
    {
        /// <summary>Sitzung des Chats bzw. agent_id des Subagents.</summary>
        public string Id = "";
        /// <summary>null = Chat. Sonst die Id des Chats, für den dieser Subagent arbeitet.</summary>
        public string BossId;
        /// <summary>Titel des Chats bzw. Auftrag des Subagents.</summary>
        public string Name = "";
        /// <summary>Name des Ordners, in dem der Chat arbeitet.</summary>
        public string Project = "";
        /// <summary>Was gerade passiert, z. B. „Bearbeitet preise.html“.</summary>
        public string Act = "";
        /// <summary>Wofür eine Erlaubnis gebraucht wird, z. B. „Darf ich „npm test“ ausführen?“ (nur bei Asking).</summary>
        public string Ask = "";
        public OfficeState State;
        /// <summary>Beginn der laufenden Aufgabe.</summary>
        public DateTime Since = DateTime.Now;
        /// <summary>Dauer der letzten Aufgabe (bei Queued und Resting).</summary>
        public TimeSpan Took;
        /// <summary>Ein bis drei kurze Punkte aus der letzten Antwort (bei Queued und Resting).</summary>
        public List<string> Done = new List<string>();
        /// <summary>Wie viele Subagents bei der laufenden Aufgabe schon geholfen haben. Ab 1 bekommt der Chat ein eigenes Büro.</summary>
        public int Helpers;
        /// <summary>Deine letzte Nachricht an den Chat.</summary>
        public string Prompt = "";
        public string Cwd = "";
        /// <summary>Beispiel-Figur (Vorschau, Einführung, Demo-Modus).</summary>
        public bool Demo;

        public bool IsWorker => BossId != null;
    }

    /// <summary>Erkennt Einschränkungen, die man vor dem nächsten Schritt kennen muss: „noch nicht getestet“, „Der Test schlägt fehl“.</summary>
    public static class OfficeCaveat
    {
        static readonly Regex Words = new Regex(@"noch (nicht|nichts|kein)|nicht (getestet|geprüft|ausprobiert|committet|veröffentlicht)|(ist|sind) nichts?$|ungeprüft|ungetestet|fehlgeschlagen|schlägt fehl|schlagen fehl|achtung|not yet|untested|not tested|haven't|(?<!\w)fail(s|ed|ing)?(?!\w)", RegexOptions.IgnoreCase);
        /// <summary>„Kein Test ist fehlgeschlagen“, „0 failed“ sind gute Nachrichten.</summary>
        static readonly Regex Good = new Regex(@"(?<!\w)(kein\w*|nichts|0|no|none|nothing)(?!\w).*(fehlgeschlagen|schlägt fehl|schlagen fehl|fail)", RegexOptions.IgnoreCase);

        public static bool In(string point) => Words.IsMatch(point ?? "") && !Good.IsMatch(point);
    }
}
