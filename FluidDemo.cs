using System;
using System.Windows;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Vorführung der Apple-Gesten für Aufnahmen und Tests (<c>/test?event=fluid&amp;what=…</c>), ohne Maus:
    /// pull (herunterziehen, geht auf), pullsoft (zu kurz, federt zurück), swipe / swipeslow (Wischen mit Schwung),
    /// interrupt (Auf- und Zuklappen mitten in der Bewegung umlenken), wiggle (Kacheln wackeln, eine wird verschoben).
    /// </summary>
    public sealed partial class IslandWindow
    {
        void FluidDemo(string what)
        {
            switch (what)
            {
                case "pull": DemoPull(150, 380, 0); break;
                case "pullsoft": DemoPull(60, 650, 250); break;
                case "swipe": DemoSwipe(-2600); break;
                case "swipeslow": DemoSwipe(-450); break;
                case "interrupt":
                    Expand(dashboard);
                    After(200, Collapse);
                    After(380, () => Expand(dashboard));
                    After(560, Collapse);
                    break;
                case "wiggle":
                    if (expandedAct != dashboard) Expand(dashboard);
                    After(700, () => dashboard.DemoEdit());
                    break;
            }
        }

        static void After(int ms, Action a)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            t.Tick += (s, e) => { t.Stop(); try { a(); } catch (Exception ex) { Program.Log(ex); } };
            t.Start();
        }

        /// <summary>Herunterziehen nachspielen: bis <paramref name="dist"/> DIP in <paramref name="ms"/>, dann <paramref name="holdMs"/> halten und loslassen.</summary>
        void DemoPull(double dist, double ms, double holdMs)
        {
            if (expandedAct != null) Collapse();
            downPos = new Point(0, 0);
            var t0 = DateTime.Now;
            var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
            tm.Tick += (s, e) =>
            {
                double el = (DateTime.Now - t0).TotalMilliseconds;
                double k = Math.Min(1, el / ms);
                double y = dist * (1 - Math.Pow(1 - k, 2));
                if (el <= ms + holdMs) { PullMove(new Point(0, Math.Max(11, y)), 0); return; }
                tm.Stop();
                if (pulling) PullEnd(new Point(0, dist));
            };
            tm.Start();
        }

        /// <summary>Wischen nachspielen: Seite wechseln, als hätte die Hand mit diesem Tempo losgelassen.</summary>
        void DemoSwipe(double v)
        {
            if (expandedAct == null) { Expand(dashboard); After(700, () => DemoSwipe(v)); return; }
            slideVelocity = v;
            SwipePage(v < 0 ? 1 : -1);
            slideVelocity = 0;
        }
    }
}
