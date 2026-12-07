using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace DynamicIsland
{
    /// <summary>
    /// macOS: Das Insel-Fenster liegt über der Menüleiste und auf allen Schreibtischen (auch neben Vollbild-Apps),
    /// erscheint nicht im Dock und nicht im App-Wechsler. Klicks auf leere Stellen gehen an die Fenster darunter:
    /// Die Insel prüft laufend, ob die Maus über einer sichtbaren Fläche steht, und schaltet
    /// „ignoresMouseEvents“ des NSWindow entsprechend um (Gegenstück zur Eingabeform unter X11).
    /// </summary>
    public static class InputShape
    {
        static Window win;
        static IntPtr nswin;
        static DispatcherTimer timer;
        static bool? ignoring;
        static List<Rect> rects = new List<Rect>();
        static int tick;

        /// <summary>Gesamtes Fenster annehmen (z. B. während des Ziehens).</summary>
        public static bool FullWindow;

        public static IntPtr NSWindow(Window w)
        {
            var h = w?.TryGetPlatformHandle();
            if (h == null || h.Handle == IntPtr.Zero) return IntPtr.Zero;
            if (h.HandleDescriptor == "NSWindow") return h.Handle;
            var viaView = ObjC.Call(h.Handle, "window");     // NSView → NSWindow
            return viaView != IntPtr.Zero ? viaView : IntPtr.Zero;
        }

        public static void Attach(Window w)
        {
            if (w == null || !OperatingSystem.IsMacOS()) return;
            try
            {
                win = w;
                nswin = NSWindow(w);
                if (nswin == IntPtr.Zero) return;
                Float(nswin, 25);   // NSStatusWindowLevel: über der Menüleiste
                ObjC.SendB(nswin, ObjC.Sel("setHasShadow:"), false);
                timer = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(40) };
                timer.Tick += (s, e) => Update();
                timer.Start();
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Fenster schwebend auf allen Schreibtischen, ohne Eintrag im Fenster-Menü (auch für Hilfsfenster).</summary>
        public static void Float(IntPtr nsw, long level)
        {
            if (nsw == IntPtr.Zero) return;
            ObjC.SendL(nsw, ObjC.Sel("setLevel:"), level);
            // CanJoinAllSpaces | Stationary | IgnoresCycle | FullScreenAuxiliary
            ObjC.SendL(nsw, ObjC.Sel("setCollectionBehavior:"), 1 | 16 | 64 | 256);
            ObjC.SendB(nsw, ObjC.Sel("setHidesOnDeactivate:"), false);
        }

        static void Update()
        {
            if (win == null || nswin == IntPtr.Zero) return;
            try
            {
                // sichtbare Flächen nur alle 120 ms neu sammeln, Maus alle 40 ms prüfen
                // Avalonia setzt die Ebene beim Umschalten von Topmost zurück: alle 2 s wieder über die Menüleiste
                if (tick % 50 == 0) Float(nswin, 25);
                if (tick++ % 3 == 0)
                {
                    var list = new List<Rect>();
                    if (win.Content is Visual root) Collect(root, list, 0);
                    rects = list;
                }
                var p = ObjC.SendRetPt(nswin, ObjC.Sel("mouseLocationOutsideOfEventStream"));
                var local = new Point(p.X, win.Bounds.Height - p.Y);     // Cocoa zählt von unten
                bool captured = Wpf.LastPointer?.Captured is Visual cv && cv.GetVisualRoot() == win;
                bool over = FullWindow || captured || rects.Any(r => r.Inflate(2).Contains(local));
                bool ignore = !over;
                if (ignoring == ignore) return;
                ignoring = ignore;
                ObjC.SendB(nswin, ObjC.Sel("setIgnoresMouseEvents:"), ignore);
            }
            catch (Exception ex) { Program.Log(ex); timer?.Stop(); }
        }

        static bool Paints(IBrush b) => b switch
        {
            null => false,
            ISolidColorBrush s => s.Color.A > 8 && s.Opacity > 0.03,
            _ => b.Opacity > 0.03,
        };

        static void Collect(Visual v, List<Rect> into, int depth)
        {
            if (!v.IsVisible || v.Opacity < 0.03 || depth > 40) return;
            if (v is InputElement ie && !ie.IsHitTestVisible) return;
            bool paints = v switch
            {
                Border b => Paints(b.Background) || (Paints(b.BorderBrush) && b.BorderThickness != default),
                Panel p => Paints(p.Background),
                Shape s => Paints(s.Fill) || Paints(s.Stroke),
                TextBlock t => !string.IsNullOrEmpty(t.Text) || t.Inlines?.Count > 0,
                Image i => i.Source != null,
                TemplatedControl tc => Paints(tc.Background),
                _ => false,
            };
            if (paints && v.Bounds.Width > 0 && v.Bounds.Height > 0)
            {
                var m = v.TransformToVisual(win);
                if (m.HasValue) into.Add(new Rect(v.Bounds.Size).TransformToAABB(m.Value));
            }
            foreach (var c in v.GetVisualChildren()) Collect(c, into, depth + 1);
        }
    }
}
