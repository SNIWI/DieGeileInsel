namespace DynamicIsland
{
    /// <summary>
    /// Sparsam zeichnen wie unter Windows: Endlos-Animationen laufen mit 30 Bildern pro Sekunde, im Akkubetrieb mit 20.
    /// </summary>
    public static class Sparsam
    {
        public static int AmbientFps => Ui.SaveEnergy ? 20 : 30;

        /// <summary>Endlos-Animation drosseln: sie braucht keine 60 Bilder pro Sekunde, jedes Bild kostet Zeichenzeit.</summary>
        public static T Ambient<T>(this T t) where T : AnimationTimeline
        {
            t.MaxFps = AmbientFps;
            return t;
        }
    }
}
