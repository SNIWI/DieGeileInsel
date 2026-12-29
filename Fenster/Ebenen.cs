using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>
    /// Drei Ebenen der Übersicht in „Tears of the Kingdom Pro“: Nach oben gezogen kommt morgen, nach unten der Verlauf von heute.
    /// Beide sind normale Seiten des Layouts, die Übersicht bleibt dabei die offene Aktivität.
    /// </summary>
    public partial class IslandWindow
    {
        int layoutLevel; bool levelDrag; double levelFrom;

        /// <summary>Hat das gewählte Layout Ebenen?</summary>
        bool LayoutLevels => layout != null && layout.Wahl.Pro && layoutLook.Style.Key == "himmel";
        /// <summary>1 = morgen, 0 = heute, −1 = Verlauf.</summary>
        int LevelNow => LayoutLevels ? layoutLevel : 0;
        string LevelState => LevelNow switch { 1 => "s:morgen", -1 => "s:verlauf", _ => "start" };
        Seite LevelPage() => LevelNow switch { 1 => Tomorrow(), -1 => Today(), _ => null };

        void ShowLevel(int n)
        {
            n = Math.Max(-1, Math.Min(1, n));
            if (!LayoutLevels || expandedAct == null || expandedAct != dashboard || n == layoutLevel) return;
            layoutLevel = n; lastInteraction = DateTime.Now; currentKey = ""; Relayout(); layoutStage.Wecke();
        }

        /// <summary>Aus der Maus: klar senkrecht gezogen? Dann hängt der Inhalt an der Hand. true = die Bewegung gehört den Ebenen.</summary>
        bool LevelMove(double dx, double dy)
        {
            if (!levelDrag)
            {
                if (pageDrag || !LayoutLevels || expandedAct == null || expandedAct != dashboard || Math.Abs(dy) < 10 || Math.Abs(dy) < Math.Abs(dx) * 1.3) return false;
                levelDrag = swiped = true; holdTimer.Stop(); levelFrom = layout.Hub.V * Math.Max(.05, layoutStage.K.V); pill.CaptureMouse();
            }
            double y = levelFrom + dy; swipeSamples.Add((Environment.TickCount64, y)); if (swipeSamples.Count > 8) swipeSamples.RemoveAt(0);
            bool goes = Math.Abs(layoutLevel - Math.Sign(y)) <= 1;   // am Ende der drei Ebenen zieht es sich wie ein Gummiband
            layoutSwipe = true; layout.Hub.Setze(goes ? y * .6 : Rubberband(y, PageH) * .6); layoutStage.Wecke(); lastInteraction = DateTime.Now;
            return true;
        }
        /// <summary>Losgelassen: Weit genug oder mit Schwung gezogen kommt die nächste Ebene, sonst federt der Inhalt zurück.</summary>
        void LevelDrop(double y)
        {
            levelDrag = layoutSwipe = false; if (layout == null) return;
            const double d = SwipeDecel; double v = SwipeVelocity(), projected = y + v / 1000 * d / (1 - d);
            layout.Hub.Ziel(0, .38, 1); layoutStage.Wecke();
            if (Math.Abs(projected) > PageH * .22) ShowLevel(layoutLevel - Math.Sign(projected));
        }

        int? levelWaiting;
        /// <summary>Prüfhilfe: Übersicht öffnen und auf eine Ebene gehen, mit drag so, als zöge die Maus so viele Pixel (nach oben negativ).</summary>
        void LevelTest(int to, double drag)
        {
            if (expandedAct == null || expandedAct != dashboard) OpenPage("dashboard");
            if (drag == 0) { Dispatcher.BeginInvoke(new Action(() => ShowLevel(to)), System.Windows.Threading.DispatcherPriority.Background); return; }
            int i = 0; swipeSamples.Clear(); var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            t.Tick += (s, e) => { if (++i <= 15) { LevelMove(0, drag * i / 15); return; } t.Stop(); if (levelDrag) LevelDrop(levelFrom + drag); swiped = false; pill.ReleaseMouseCapture(); };
            t.Start();
        }

        // ---------------- Inhalte ----------------
        Seite Tomorrow()
        {
            var day = DateTime.Today.AddDays(1); var l = new Liste { Leer = "Morgen ist noch nichts geplant" };
            if (Demo) l.Zeilen.AddRange(LevelDemo.Tomorrow());
            else if (Calendar.HasCalendars) l.Zeilen.AddRange(Calendar.Events.Where(e => e.Start < day.AddDays(1) && e.End > day).OrderBy(e => e.AllDay ? 0 : 1).ThenBy(e => e.Start).Select(e => { var z = CalendarActivity.Eintrag(e, day, false); if (e.Link != null) z.U = e.AllDay ? "ganztägig" : e.Start.ToString("HH:mm") + " bis " + e.End.ToString("HH:mm"); return z; }));
            else l.Leer = "Noch kein Kalender verknüpft";
            foreach (var z in l.Zeilen.Where(z => z.Tipp == null)) { z.R = ""; z.Tipp = () => OpenPage("calendar"); }
            int n = l.Zeilen.Count; bool known = Demo || Calendar.HasCalendars;
            var s = new Seite("morgen", "Morgen", "kalender") { Haupt = new Haupt { Z = "kalender", Text = known ? n.ToString() : "–", Unter = n == 1 ? "Termin" : "Termine" } };
            return s.Dazu(l, !known ? new Knoepfe(new Feld { Z = "kalender", T = "Verknüpfen", Haupt = true, Tipp = () => OpenSetup("calendar") }) : null);
        }

        Seite Today()
        {
            var l = new Liste { Leer = Settings.HintLog ? "Heute noch keine Hinweise" : "Der Verlauf ist ausgeschaltet" };
            if (Demo) l.Zeilen.AddRange(LevelDemo.Today()); else l.Zeilen.AddRange(HintList.Select(c => HintsActivity.Eintrag(this, c)));
            return new Seite("verlauf", "Verlauf", "glocke") { Haupt = new Haupt { Z = "glocke", Text = l.Zeilen.Count.ToString(), Unter = "heute" } }.Dazu(l);
        }
    }

    /// <summary>Erfundene Einträge der beiden Ebenen: für den Demo-Modus, Bilder und Prüfungen.</summary>
    public static class LevelDemo
    {
        public static List<Zeile> Tomorrow() => new List<Zeile> { new Zeile { Z = "uhr", T = "Frühstück bei Mia", U = "09:00 bis 10:30" }, new Zeile { Z = "uhr", T = "Bibliothek", U = "13:00 bis 14:00" }, new Zeile { Z = "uhr", T = "Spieleabend", U = "19:30 bis 22:00 · bei Ben" } };
        public static List<Zeile> Today() => new List<Zeile> { new Zeile { Z = "chat", T = "Mia", U = "Bin in 10 Minuten da", R = "14:20" }, new Zeile { Z = "claude", T = "Claude ist fertig", U = "Alle Tests bestanden", R = "13:48" }, new Zeile { Z = "laden", T = "Download fertig", U = "Urlaubsfotos.zip", R = "11:05" }, new Zeile { Z = "uhr", T = "Timer abgelaufen", U = "10 Minuten", R = "09:32" } };
        public static Seite Page(bool tomorrow) { var z = tomorrow ? Tomorrow() : Today(); return new Seite(tomorrow ? "morgen" : "verlauf", tomorrow ? "Morgen" : "Verlauf", tomorrow ? "kalender" : "glocke") { Haupt = new Haupt { Z = tomorrow ? "kalender" : "glocke", Text = z.Count.ToString(), Unter = tomorrow ? "Termine" : "heute" } }.Dazu(new Liste(z.ToArray())); }
    }
}
