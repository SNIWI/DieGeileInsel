using System;
using System.Linq;
using System.Windows;

namespace DynamicIsland
{
    /// <summary>
    /// Sparsam zeichnen: Das Fenster der Island ist durchsichtig. Windows setzt bei jeder Änderung die ganze Fläche
    /// neu zusammen – je größer das Fenster, desto teurer jedes Bild. Eingeklappt und ohne Hinweise reicht darum ein
    /// niedriges Fenster; vor dem Aufklappen, bei Hinweisen, Maus oder Ziehen ist es sofort wieder voll hoch.
    /// </summary>
    public partial class IslandWindow
    {
        const double TallH = 580;
        DateTime smallSince = DateTime.MinValue;

        /// <summary>Fensterhöhe anpassen (jeder Takt und vor jedem Neuaufbau).</summary>
        void FitWindow()
        {
            if (bigWindow || IntroRunning || !IsLoaded) { smallSince = DateTime.MinValue; return; }
            FitWidth();   // RingPlatz.cs
            // Unterkante der Pille im Fenster (mit Skalierung und Verschiebung) – plus Platz für Schatten und Kreis
            double bottom = 0;
            try { bottom = pill.TranslatePoint(new Point(0, pill.ActualHeight), this).Y; } catch { }
            double small = Math.Ceiling(Math.Max(160, bottom + 70));
            bool tall = expandedAct != null || hovering || mouseDown || dragging || menuOpen || catsHover || typing
                        || stackViews.Count > 0 || alertQueue.Count > 0 || activities.Any(a => a.IsAlert) || ringHints.Count > 0
                        || small > TallH - 20 || GifRecorder.AnyRunning;
            if (tall)
            {
                smallSince = DateTime.MinValue;
                if (Height < TallH) Height = TallH;
                return;
            }
            if (Height < small) { Height = small; smallSince = DateTime.MinValue; return; }   // Pille ist gewachsen: sofort mit
            if (Height - small < 12) return;
            // erst verkleinern, wenn alles eine Weile ruhig ist (Zuklapp-Animation fertig)
            if (smallSince == DateTime.MinValue) { smallSince = DateTime.Now; return; }
            if ((DateTime.Now - smallSince).TotalMilliseconds < 1200) return;
            Height = small;
        }
    }
}
