using System;
using System.Collections.Generic;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
namespace DynamicIsland
{
    /// <summary>
    /// Kein Kreis wird abgeschnitten – und die Island bleibt dabei fest an ihrer Stelle, wegen der Kreise rückt sie nie zur Seite.
    /// Jede Seite bekommt genau den Platz von der Island bis zum Bildschirmrand: Was rechts nicht mehr passt, steht links, der Rest steckt in „+2“.
    /// Hinweise öffnen nur, solange auf ihrer Seite Platz ist; die übrigen leuchten klein und gehen auf, sobald einer schließt.
    /// Gerechnet wird in Services/Kreishinweise.cs (RingFit).
    /// </summary>
    public partial class IslandWindow
    {
        const double RingPitch = RingFace.Size + RingFace.Gap;
        const double RingReserve = RingFace.MaxW - RingFace.Size;   // ein offener Kreis soll auf jeder Seite immer Platz haben
        double ringPillW = 160;       // Breite der Island, mit der die Kreise verteilt werden
        bool ringFitting;             // gerade beim Verteilen, keine neue Runde anstoßen

        double CatsWidth => catViews.Count > 0 && catsPanel != null ? catsPanel.Bounds.Width + catsPanel.Margin.Left + catsPanel.Margin.Right : 0;
        /// <summary>Die gewählte Seite der Katzen (Einstellungen › Katzen). Ohne Wahl: im Zelda-Layout links, sonst rechts.</summary>
        internal bool CatsLeft => Settings.CatsSide == "left" || Settings.CatsSide != "right" && LayoutOn;
        /// <summary>Katzen neben der Island: Sitzt sie als Notch in der Ecke, ist nur zur Bildschirmmitte hin Platz.</summary>
        bool CatsRowLeft => Settings.CatsSide == "left" && !CornerOn;
        double DotsWidth => dotsPanel == null ? 0 : dotsPanel.Bounds.Width + dotsPanel.Margin.Left;

        /// <summary>Was auf dieser Seite außer den Kreisen noch steht: rechts die Punkte, dazu die Katzen auf ihrer Seite.</summary>
        double SideExtras(bool left) => (left ? 0 : DotsWidth) + (left == CatsRowLeft ? CatsWidth : 0);

        // ---------------- Reihe ----------------
        /// <summary>
        /// Die Reihe aus Kreisen, Island und Katzen. Sie stellt die Island in demselben Schritt an ihren Platz, in dem die Kreise ihre
        /// neue Breite bekommen. (Früher hielten unsichtbare Platzhalter dagegen – die kamen ein Bild zu spät, und die Island zuckte.)
        /// </summary>
        sealed class SteadyRow : StackPanel
        {
            public Control Island, RingsLeft, Pill, Cats;
            public Func<bool> CatsLeft = () => false;
            /// <summary>Was in der Mitte steht: „pill“ = die Island selbst, „row“ = Island mit ihren Kreisen, „edge“ = alles beginnt am Rand (Notch in der Ecke).</summary>
            public Func<string> Center = () => "pill";

            protected override Size MeasureOverride(Size room)
            {
                var need = base.MeasureOverride(new Size(double.PositiveInfinity, room.Height));
                return new Size(double.IsInfinity(room.Width) ? need.Width : room.Width, need.Height);
            }

            protected override Size ArrangeOverride(Size size)
            {
                string c = Center();
                double x = c == "edge" ? 0
                         : c == "row" ? (size.Width - Island.DesiredSize.Width) / 2
                         : (size.Width - Pill.DesiredSize.Width) / 2 - RingsLeft.DesiredSize.Width;
                foreach (Control el in Children)
                {
                    if (el == Cats && CatsLeft())   // links vor den Kreisen – die Island bleibt, wo sie ist
                    {
                        el.Arrange(new Rect(x - Island.DesiredSize.Width - el.DesiredSize.Width, 0, el.DesiredSize.Width, size.Height));
                        continue;
                    }
                    el.Arrange(new Rect(x, 0, el.DesiredSize.Width, size.Height));
                    x += el.DesiredSize.Width;
                }
                return size;
            }
        }

        string RowCenter() => CornerOn ? "edge" : Settings.IslandFixedCenter ? "pill" : "row";

        /// <summary>Breite des Fensters: der ganze Bildschirm, höchstens Full HD (große durchsichtige Fenster kosten bei jedem Bild).</summary>
        static double WantedW(double screen) => Math.Max(1600, Math.Min(1920, Math.Ceiling(screen)));

        /// <summary>Anderer Bildschirm, andere Breite. Sonst ändert sie sich nie, damit nichts ruckelt.</summary>
        void FitWidth()
        {
            if (dragging) return;
            var r = MonRect;
            double w = WantedW(r.Width);
            if (Math.Abs(w - Width) < 1) return;
            Width = w;
            Left = r.Left + (r.Width - w) / 2 + Clamp(r, Settings.PosX, Settings.PosY).Item1;
        }

        /// <summary>
        /// Nur wenn die Island selbst (mit ihren Katzen) über den Rand ragen würde, rückt sie herein – Kreise zählen dabei nicht mit.
        /// </summary>
        double NudgeFor(double pillW)
        {
            if (CornerOn) return 0;   // Ecke: Reihe sitzt schon am Rand
            double need = Settings.IslandFixedCenter ? pillW + 30 + 2 * CatsWidth : rowWidth;
            double lim = Math.Max(0, MonRect.Width / 2 - need * Scale / 2 - RingFit.Margin);
            return Math.Max(-lim, Math.Min(lim, Settings.PosX)) - Settings.PosX;
        }

        /// <summary>Platz neben der Island bis zum Rand von Bildschirm und Fenster, in Maßen der Island (vor „Größe“).</summary>
        double SideRoom(bool left, double pillW)
        {
            var r = MonRect;
            pillW += (CornerOn ? 1 : 2) * LayoutOver;   // Zelda-Layout: die Karte ragt heraus (ZeldaKreis.cs)
            if (CornerOn) return left ? 0 : Math.Min(r.Width, Width) / Scale - pillW - RingFit.Margin;
            // „Island bleibt genau in der Mitte“ ist aus: Die ganze Reihe steht mittig, beide Seiten teilen sich den Platz
            if (!Settings.IslandFixedCenter) return Math.Min(r.Width, Width) / Scale - 2 * RingFit.Margin - pillW - SideUsed(!left);
            double nudge = NudgeFor(pillW), off = Settings.PosX + nudge, dir = left ? 1 : -1;
            return Math.Min(r.Width / 2 + dir * off, Width / 2 + dir * nudge) / Scale - pillW / 2 - RingFit.Margin;
        }

        /// <summary>Belegte Breite einer Seite am Ende aller Bewegungen.</summary>
        double SideUsed(bool left) => (left || bubbleAct == null ? 0 : bubbleFace.TargetWidth + RingFace.Gap) + RingsTarget(left) + SideExtras(left);

        /// <summary>So viele Kreise passen rechts, links und zusammen (nie mehr als eingestellt).</summary>
        (int Right, int Left, int All) RingCaps()
        {
            int want = Math.Max(1, Math.Min(8, Settings.RingMax));
            double calm = Math.Min(ringPillW, 320);   // ein breiter Hinweis in der Island soll die Kreise nicht umsortieren
            if (!CornerOn && !Settings.IslandFixedCenter)
            {
                double Room(double pillW) => Math.Min(MonRect.Width, Width) / Scale - 2 * RingFit.Margin - pillW - SideExtras(true) - SideExtras(false);
                int both = Math.Max(1, RingFit.Cap(Room(ringPillW), Room(calm), RingPitch, RingReserve));
                return (both, both, Math.Min(want, both));
            }
            int Side(bool left) => RingFit.Cap(SideRoom(left, ringPillW) - SideExtras(left), SideRoom(left, calm) - SideExtras(left), RingPitch, RingReserve);
            int r = Side(false), l = Side(true);
            return (r, l, Math.Max(1, Math.Min(want, r + l)));
        }

        /// <summary>Eine Seite ist voll: Die unwichtigsten Kreise stehen auf der anderen. Kreise mit Hinweis bleiben, wo sie sind.</summary>
        void BalanceRings(int capRight, int capLeft)
        {
            Move(ringsRight, ringsLeft, capRight, capLeft);
            Move(ringsLeft, ringsRight, capLeft, capRight);
            foreach (var side in new[] { ringsRight, ringsLeft })   // „+2“ steht immer ganz außen
                if (side.Remove(ringMore)) side.Add(ringMore);

            void Move(List<Activity> from, List<Activity> to, int cap, int room)
            {
                while (from.Count > cap && to.Count < room)
                {
                    var a = from.LastOrDefault(x => !ringHints.ContainsKey(x)) ?? from[from.Count - 1];
                    from.Remove(a);
                    to.Add(a);
                }
            }
        }

        /// <summary>So breit darf dieser Kreis werden, wenn alle anderen auf seiner Seite klein sind.</summary>
        double RoomOf(RingFace f)
        {
            bool left = ringViews.Values.Any(v => v.Face == f && v.Left);
            int rings = ringViews.Values.Count(v => v.Left == left) + (left || bubbleAct == null ? 0 : 1);
            return SideRoom(left, targetW) - SideExtras(left) - rings * RingPitch + RingFace.Size;
        }

        /// <summary>Hat dieser Hinweis in seinem Kreis überhaupt Platz? Sonst kommt er in die Island.</summary>
        bool RingCanOpen(RingHint h)
        {
            var f = FaceOf(h.Owner);
            return f == null || f.OpenWidth(h, true) <= RoomOf(f) + 0.5;
        }

        /// <summary>Welche Hinweise dürfen aufgehen? Jede Seite für sich. Vorrang: Maus darauf, Wichtiges, schon offene, dann der Reihe nach.</summary>
        void ShareRingRoom()
        {
            if (ringHints.Count == 0) return;
            var now = DateTime.Now;
            foreach (bool left in new[] { false, true })
            {
                var faces = ringViews.Values.Where(v => v.Left == left).Select(v => v.Face).ToList();
                if (!left && bubbleAct != null) faces.Insert(0, bubbleFace);
                double free = SideRoom(left, targetW) - SideExtras(left) - faces.Count * RingPitch;
                var all = new List<(RingFace Face, RingHint Hint)>();
                foreach (var f in faces)
                    if (f.Act != null && ringHints.TryGetValue(f.Act, out var h) && !h.Closing && now >= h.OpenAt) all.Add((f, h));
                    else if (f.Act != null && f.Over) free -= f.TargetWidth - RingFace.Size;   // unter der Maus breit, ohne Hinweis
                if (all.Count == 0) continue;
                var open = RingFit.Open(free, all.Select(x => new RingFit.Need(x.Face.OpenWidth(x.Hint, x.Face.Over) - RingFace.Size,
                    x.Face.Over || snoozePick == x.Hint.Source, x.Hint.Important, x.Face.TargetWidth > RingFace.Size + 1, x.Hint.Start)).ToList());
                for (int i = 0; i < all.Count; i++)
                {
                    var h = all[i].Hint;
                    double read = h.Important ? 8 : 4;
                    if (h.Tight && open[i] && h.Until < now.AddSeconds(read)) h.Until = now.AddSeconds(read);   // hat gewartet: jetzt lange genug zum Lesen
                    h.Tight = !open[i];
                }
            }
        }

        /// <summary>Ein Kreis ist breiter oder schmaler geworden: Reicht der Platz nicht mehr oder wartet noch ein Hinweis, wird neu verteilt.</summary>
        void ShareAgain()
        {
            if (ringFitting || ringHints.Count == 0) return;
            bool full = SideUsed(false) > SideRoom(false, targetW) + 0.5 || SideUsed(true) > SideRoom(true, targetW) + 0.5;
            if (!full && !ringHints.Values.Any(h => h.Tight)) return;
            ringFitting = true;
            Dispatcher.UIThread.BeginInvoke(new Action(() => { ringFitting = false; Relayout(); }), DispatcherPriority.Background);
        }
    }
}
