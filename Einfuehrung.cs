using System;
using System.Linq;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>Einführung: beim ersten Start von selbst, sonst über Einstellungen › Allgemein oder das Halte-Menü.</summary>
    public partial class IslandWindow
    {
        IntroActivity Intro => activities.OfType<IntroActivity>().FirstOrDefault();

        /// <summary>Einführung von vorn abspielen.</summary>
        public void ShowIntro()
        {
            var old = Intro;
            if (old != null) { old.Finished = true; activities.Remove(old); }
            var a = new IntroActivity(this) { Host = this };
            Add(a);
            Expand(a);
        }

        /// <summary>Einführung beenden (Überspringen, Fertig oder Zeit um).</summary>
        public void EndIntro(IntroActivity a)
        {
            a.Finished = true;
            if (expandedAct == a) Collapse();
            else Relayout();
        }

        /// <summary>Beim allerersten Start: kurz warten, bis die Island steht, dann vorstellen. true = läuft.</summary>
        bool MaybeFirstIntro()
        {
            if (Settings.IntroSeen) return false;
            Settings.IntroSeen = true;
            Settings.Save();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
            t.Tick += (s, e) => { t.Stop(); ShowIntro(); };
            t.Start();
            return true;
        }
    }
}
