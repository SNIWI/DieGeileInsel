using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Kacheln der Startseite bearbeiten wie auf dem iPhone: 1/3 s gedrückt halten → alle wackeln, dann per Ziehen umsortieren.
    /// Wackeln nach Apple: drei unabhängige Bewegungen (seitlich, hoch/runter, Kippen), jede mit eigenem Takt um 1/4 s
    /// und leicht anderer Länge – kein Gleichtakt, das Muster wiederholt sich praktisch nie. Ein Klick daneben beendet es.
    /// </summary>
    public sealed class TileEditor
    {
        /// <summary>Gerade im Bearbeiten-Modus? (Die Island wischt dann keine Seiten.)</summary>
        public static bool Active { get; private set; }

        const double HoldSeconds = 1 / 3.0;   // Apple: langer Druck ab etwa 1/3 Sekunde
        const double Wiggle = 1.1;            // DIP seitlich / hoch-runter
        const double Tilt = 2.2;              // Grad Kippen

        sealed class Cell
        {
            public FrameworkElement El;
            public DashTile Tile;
            public bool Movable;
            public TranslateTransform Wig = new TranslateTransform();
            public RotateTransform Rot = new RotateTransform();
            public TranslateTransform Off = new TranslateTransform();
            public FluidSpring OffX, OffY;
            public double Px, Py, Pr, Tx, Ty, Tr;
        }

        readonly UniformGrid grid;
        readonly Action<List<string>> save;
        readonly List<Cell> cells = new List<Cell>();
        readonly Random rnd = new Random();
        readonly DispatcherTimer hold = new DispatcherTimer { Interval = TimeSpan.FromSeconds(HoldSeconds) };
        Cell holdCell, dragCell;
        Point holdPt, dragStart;
        bool swallowUp, hooked;

        public bool Editing { get; private set; }

        public TileEditor(UniformGrid grid, Action<List<string>> save)
        {
            this.grid = grid;
            this.save = save;
            hold.Tick += (s, e) =>
            {
                hold.Stop();
                if (holdCell == null) return;
                swallowUp = true;     // dieses Loslassen startet die Kachel nicht
                Start();
            };
            grid.Unloaded += (s, e) => Stop();
        }

        /// <summary>Kachel anmelden; <paramref name="movable"/> = darf verschoben werden (nicht „Mehr“, nicht automatische Kacheln).</summary>
        public void Attach(FrameworkElement el, DashTile tile, bool movable)
        {
            var c = new Cell { El = el, Tile = tile, Movable = movable };
            c.OffX = new FluidSpring(0, v => c.Off.X = v) { Response = 0.36, Damping = 0.86 };
            c.OffY = new FluidSpring(0, v => c.Off.Y = v) { Response = 0.36, Damping = 0.86 };
            var g = new TransformGroup();
            g.Children.Add(c.Rot);
            g.Children.Add(c.Wig);
            g.Children.Add(c.Off);
            el.RenderTransformOrigin = new Point(0.5, 0.4);
            el.RenderTransform = g;
            el.MouseMove += (s, e) => Move(c, e);
            cells.Add(c);
        }

        Cell Of(object el) => cells.FirstOrDefault(x => ReferenceEquals(x.El, el));

        /// <summary>Maus gedrückt. true = gehört dem Bearbeiten (kein normales Antippen).</summary>
        public bool Down(object el, MouseButtonEventArgs e)
        {
            var c = Of(el);
            if (c == null) return false;
            if (Editing)
            {
                if (c.Movable)
                {
                    dragCell = c;
                    dragStart = e.GetPosition(grid);
                    c.OffX.Stop(); c.OffY.Stop();
                    dragStart = new Point(dragStart.X - c.Off.X, dragStart.Y - c.Off.Y);
                    Panel.SetZIndex(c.El, 10);
                    c.El.CaptureMouse();
                }
                return true;
            }
            if (!FluidSpring.On || !c.Movable) return false;
            holdCell = c;
            holdPt = e.GetPosition(grid);
            hold.Stop();
            hold.Start();
            return false;
        }

        void Move(Cell c, MouseEventArgs e)
        {
            var p = e.GetPosition(grid);
            if (holdCell == c && hold.IsEnabled && (Math.Abs(p.X - holdPt.X) > 6 || Math.Abs(p.Y - holdPt.Y) > 6))
            {
                hold.Stop();
                holdCell = null;
            }
            if (dragCell != c || e.LeftButton != MouseButtonState.Pressed) return;
            DragTo(c, p);
        }

        void DragTo(Cell c, Point p)
        {
            c.Off.X = p.X - dragStart.X;
            c.Off.Y = Math.Max(-30, Math.Min(30, p.Y - dragStart.Y));
            // über welchem Platz steht die Kachel? Dort einsortieren, die anderen weichen federnd aus
            int cols = Math.Max(1, grid.Columns);
            double slot = grid.ActualWidth / cols;
            if (slot <= 0) return;
            int cur = grid.Children.IndexOf(c.El);
            int want = (int)Math.Floor((c.Off.X + (cur + 0.5) * slot) / slot);
            want = Math.Max(0, Math.Min(grid.Children.Count - 1, want));
            if (want == cur) return;
            if (!(grid.Children[want] is FrameworkElement other) || Of(other)?.Movable != true) return;
            grid.Children.RemoveAt(cur);
            grid.Children.Insert(want, c.El);
            int step = want > cur ? 1 : -1;
            for (int i = cur; i != want; i += step)
            {
                // Kacheln zwischen alt und neu rücken einen Platz – sichtbar per Feder statt Sprung
                var moved = Of(grid.Children[i]);
                if (moved == null) continue;
                moved.OffX.Value = moved.Off.X + step * slot;
                moved.OffX.SetTarget(0);
            }
            dragStart = new Point(dragStart.X + (want - cur) * slot, dragStart.Y);
            c.Off.X = p.X - dragStart.X;
        }

        /// <summary>Maus losgelassen. true = gehört dem Bearbeiten (Kachel nicht starten).</summary>
        public bool Up(object el)
        {
            hold.Stop();
            holdCell = null;
            if (dragCell != null)
            {
                var c = dragCell;
                dragCell = null;
                c.El.ReleaseMouseCapture();
                Panel.SetZIndex(c.El, 0);
                c.OffX.Value = c.Off.X; c.OffY.Value = c.Off.Y;
                c.OffX.SetTarget(0);
                c.OffY.SetTarget(0);
                Save();
                return true;
            }
            if (swallowUp) { swallowUp = false; return true; }
            return Editing;
        }

        /// <summary>Klick irgendwo anders auf der Seite: Bearbeiten beenden. true = Klick verbraucht.</summary>
        public bool ClickOutside(DependencyObject src)
        {
            if (!Editing) return false;
            for (var d = src; d != null; d = d is Visual || d is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : null)
                if (cells.Any(c => ReferenceEquals(c.El, d))) return false;
            Stop();
            return true;
        }

        public void Start()
        {
            if (Editing) return;
            Editing = Active = true;
            foreach (var c in cells)
            {
                // jede Kachel startet an einem anderen Punkt, mit leicht anderem Takt je Achse
                c.Px = rnd.NextDouble() * Math.PI * 2;
                c.Py = rnd.NextDouble() * Math.PI * 2;
                c.Pr = rnd.NextDouble() * Math.PI * 2;
                c.Tx = 0.25 * (0.97 + rnd.NextDouble() * 0.06);
                c.Ty = 0.25 * (0.97 + rnd.NextDouble() * 0.06);
                c.Tr = 0.25 * (0.97 + rnd.NextDouble() * 0.06);
            }
            if (!hooked) { CompositionTarget.Rendering += Frame; hooked = true; }
        }

        public void Stop()
        {
            hold.Stop();
            holdCell = null;
            if (dragCell != null) { dragCell.El.ReleaseMouseCapture(); dragCell = null; Save(); }
            if (hooked) { CompositionTarget.Rendering -= Frame; hooked = false; }
            if (!Editing) return;
            Editing = Active = false;
            foreach (var c in cells)
            {
                c.Wig.X = c.Wig.Y = 0;
                c.Rot.Angle = 0;
                c.OffX.Value = c.Off.X; c.OffX.SetTarget(0);
                c.OffY.Value = c.Off.Y; c.OffY.SetTarget(0);
            }
        }

        void Frame(object sender, EventArgs e)
        {
            double t = e is RenderingEventArgs r ? r.RenderingTime.TotalSeconds : Environment.TickCount64 / 1000.0;
            const double k = Math.PI * 2;
            foreach (var c in cells)
            {
                if (c == dragCell) { c.Wig.X = c.Wig.Y = 0; c.Rot.Angle = 0; continue; }   // gezogene Kachel hält still
                // große Kacheln kippen weniger (Apple: Kippen nach Größe skalieren)
                double size = Math.Max(48, c.El.ActualWidth);
                c.Wig.X = Math.Sin(k * t / c.Tx + c.Px) * Wiggle;
                c.Wig.Y = Math.Sin(k * t / c.Ty + c.Py) * Wiggle;
                c.Rot.Angle = Math.Sin(k * t / c.Tr + c.Pr) * Tilt * 64 / Math.Max(64, size);
            }
        }

        /// <summary>VorfÃ¼hrung (Test-Route): wackeln, dann die erste Kachel zwei PlÃ¤tze weiter ziehen und loslassen.</summary>
        public void Demo()
        {
            Start();
            var c = cells.FirstOrDefault(x => x.Movable);
            if (c == null) return;
            double slot = grid.ActualWidth / Math.Max(1, grid.Columns);
            int i0 = grid.Children.IndexOf(c.El);
            var start = new Point((i0 + 0.5) * slot, grid.ActualHeight / 2);
            var t0 = DateTime.Now;
            var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            tm.Tick += (s, e) =>
            {
                double ms = (DateTime.Now - t0).TotalMilliseconds;
                if (!Editing) { tm.Stop(); return; }
                if (ms < 1200) return;                         // erst nur wackeln
                if (dragCell == null && ms < 1300) { dragCell = c; dragStart = start; Panel.SetZIndex(c.El, 10); }
                double k = Math.Min(1, (ms - 1300) / 1100);
                k = k * k * (3 - 2 * k);
                if (dragCell == c) DragTo(c, new Point(start.X + k * 2.1 * slot, start.Y - Math.Sin(k * Math.PI) * 6));
                if (ms > 2600 && dragCell == c) Up(c.El);
                if (ms > 4600) { tm.Stop(); Stop(); }
            };
            tm.Start();
        }

        void Save()
        {
            var order = grid.Children.OfType<FrameworkElement>().Select(Of).Where(c => c != null && c.Movable).Select(c => c.Tile.Key).ToList();
            try { save(order); } catch (Exception ex) { Program.Log(ex); }
        }
    }
}
