using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>
    /// Wann das Büro am Bildschirmrand auf- und zuklappt. Ohne Oberfläche, damit es sich prüfen lässt.
    /// Auf: Maus auf den Köpfen, eine neue Frage, jemand präsentiert. Zu: kurz nachdem die Maus weg ist.
    /// Eine Frage hält das Büro nur eine Weile offen, danach blinkt ihr Kopf in der schmalen Leiste weiter.
    /// </summary>
    public sealed class OfficeFolding
    {
        public const double OpenAfter = 0.15, CloseAfter = 0.7, AskHold = 20, AnsweredHold = 2.5;

        /// <summary>Einklappen, wenn die Maus weg ist (aus: bleibt offen).</summary>
        public bool AutoFold = true;
        /// <summary>Ausklappen, wenn jemand eine Erlaubnis braucht.</summary>
        public bool OpenOnAsk = true;

        public bool Open { get; private set; }

        DateTime overSince = DateTime.MinValue, holdUntil = DateTime.MinValue;
        bool shutByHand;     // von Hand zugeklappt: erst wieder auf, wenn die Maus neu kommt
        HashSet<string> asked = new HashSet<string>();

        /// <summary>Regelmäßig aufrufen. asking = wer gerade eine Erlaubnis braucht. true = hat sich geändert.</summary>
        public bool Step(DateTime now, bool over, IEnumerable<string> asking, bool presenting)
        {
            bool was = Open;
            var ask = new HashSet<string>(asking ?? Enumerable.Empty<string>());
            bool news = ask.Any(a => !asked.Contains(a)), answered = asked.Any(a => !ask.Contains(a));
            asked = ask;
            if (news && OpenOnAsk) { Open = true; shutByHand = false; holdUntil = Later(holdUntil, now.AddSeconds(AskHold)); }
            else if (answered && ask.Count == 0 && Open && AutoFold) holdUntil = now.AddSeconds(AnsweredHold);   // noch sehen, wie er zurückgeht

            if (over)
            {
                if (overSince == DateTime.MinValue) overSince = now;
                if (!shutByHand && (now - overSince).TotalSeconds >= OpenAfter) Open = true;
                if (Open) holdUntil = Later(holdUntil, now.AddSeconds(CloseAfter));
            }
            else { overSince = DateTime.MinValue; shutByHand = shutByHand && !AutoFold; }

            if (!AutoFold) { if (!shutByHand) Open = true; }
            else if (Open && !over && !presenting && now >= holdUntil) Open = false;
            return Open != was;
        }

        static DateTime Later(DateTime a, DateTime b) => a > b ? a : b;

        /// <summary>Von Hand auf- oder zuklappen (Antippen, Rechtsklick-Menü).</summary>
        public void Set(bool open, DateTime now)
        {
            Open = open;
            shutByHand = !open;
            holdUntil = open ? now.AddSeconds(4) : DateTime.MinValue;
        }
    }
}
