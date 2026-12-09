using System;
using System.Linq;
using System.Windows.Media;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Design „Pro“ (Einstellungen › Allgemein › Aussehen, Demo-Menü, <c>/test?event=pro&amp;on=1|0</c>):
    /// flache Icon-Leiste (graue Symbole, aktive Seite weiß mit Punkt), aufgeklappt Radius 26,
    /// Musik-Pille mit Verlauf aus der Cover-Farbe und Play/Weiter, Timer-Pille mit Verlaufsbalken.
    /// </summary>
    public sealed partial class IslandWindow
    {
        DispatcherTimer proDemo;
        TimerActivity proDemoTimer;

        /// <summary>Look neu aufbauen (nach dem Umschalten von Ui.Pro).</summary>
        void RebuildLook()
        {
            pageCache.Clear();
            currentKey = "";
            Relayout();
            UpdatePillCorners();
            if (expandedAct != null) Rebuild(expandedAct);
        }

        public bool ProDemoRunning => proDemo != null;

        /// <summary>Test-Knopf: Pro für gut 10 s vorführen, ohne die Einstellung zu ändern –
        /// große Island mit Icon-Leiste, danach ein Beispiel-Timer als kleine Pille. Erneut drücken bricht ab.</summary>
        public void TestDesignPro()
        {
            if (proDemo != null) { EndProDemo(); return; }
            Ui.Pro = true;
            lastActive = DateTime.Now;
            if (tucked) SetTucked(false);
            RebuildLook();
            int step = 0;
            proDemo = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
            proDemo.Tick += (s, e) =>
            {
                var t = proDemo;
                if (t == null) return;
                lastActive = DateTime.Now;
                try
                {
                    switch (step++)
                    {
                        case 0:   // große Island: Icon-Leiste und runde Panel-Ecken
                            Expand(dashboard);
                            t.Interval = TimeSpan.FromMilliseconds(4200); break;
                        case 1:   // kleine Pille: Beispiel-Timer mit Verlaufsbalken
                            Collapse();
                            proDemoTimer = new TimerActivity(TimeSpan.FromMinutes(24) + TimeSpan.FromSeconds(40), "Fokus", Ui.Orange) { Host = this };
                            proDemoTimer.Id = "demo-pro-timer";
                            Add(proDemoTimer);
                            t.Interval = TimeSpan.FromMilliseconds(5000); break;
                        default:
                            EndProDemo();
                            return;
                    }
                }
                catch (Exception ex) { Program.Log(ex); }
            };
            proDemo.Start();
            ProDemoChanged?.Invoke();
        }

        void EndProDemo()
        {
            proDemo?.Stop();
            proDemo = null;
            if (proDemoTimer != null) { proDemoTimer.Finished = true; proDemoTimer = null; }
            Ui.Pro = Settings.DesignPro;
            RebuildLook();
            ProDemoChanged?.Invoke();
        }

        /// <summary>Vorführung gestartet/beendet (Einstellungen ändern dann den Knopf).</summary>
        public event Action ProDemoChanged;

        /// <summary>Für „Alle Test-Animationen stoppen“.</summary>
        void StopProDemo() { if (proDemo != null) EndProDemo(); }
    }
}
