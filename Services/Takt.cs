namespace DynamicIsland
{
    /// <summary>
    /// Zählt den Haupttakt der Island (alle 50 ms). Im Leerlauf läuft er nur alle 100 ms, dann zählt ein Takt doppelt,
    /// damit „alle n Takte“ dieselbe Zeit bleibt. Er bleibt dabei auf geraden Zahlen: Alle Abstände sind gerade,
    /// auf ungeraden Zahlen träfe keiner mehr, und Nachrichten, Termine, Akku und Wetter blieben stehen.
    /// </summary>
    public static class Takt
    {
        public static int Next(int count, bool idle) => idle && (count & 1) == 0 ? count + 2 : count + 1;
    }
}
