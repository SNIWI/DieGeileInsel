using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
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
    /// Unter Windows lässt ein durchsichtiges Fenster Klicks auf leeren Stellen durch (pro Pixel).
    /// Unter X11 (auch XWayland) übernimmt das die Eingabeform (XShape): Sie wird laufend auf die
    /// sichtbaren Flächen der Insel gesetzt – Pille, Kreise, Katzen, Hinweise.
    /// </summary>
    public static class InputShape
    {
        [StructLayout(LayoutKind.Sequential)]
        struct XRectangle { public short x, y; public ushort width, height; }

        [DllImport("libX11.so.6")] static extern IntPtr XOpenDisplay(IntPtr name);
        [DllImport("libX11.so.6")] static extern int XFlush(IntPtr d);
        [DllImport("libXext.so.6")] static extern void XShapeCombineRectangles(IntPtr d, IntPtr w, int destKind, int x, int y, XRectangle[] rects, int n, int op, int ordering);

        const int ShapeInput = 2, ShapeSet = 0, Unsorted = 0;

        static IntPtr display;
        static Window win;
        static IntPtr xid;
        static DispatcherTimer timer;
        static string last = "";
        static bool failed;

        public static void Attach(Window w)
        {
            if (failed || w == null) return;
            try
            {
                var h = w.TryGetPlatformHandle();
                if (h == null || h.HandleDescriptor != "XID") return;     // nur X11
                display = XOpenDisplay(IntPtr.Zero);
                if (display == IntPtr.Zero) { failed = true; return; }
                win = w;
                xid = h.Handle;
                timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(90) };
                timer.Tick += (s, e) => Update();
                timer.Start();
                Update();
            }
            catch (Exception ex) { failed = true; Program.Log(ex); }
        }

        /// <summary>Gesamtes Fenster annehmen (z. B. während des Ziehens), danach wieder Form berechnen.</summary>
        public static bool FullWindow;

        static void Update()
        {
            if (win == null || display == IntPtr.Zero) return;
            try
            {
                double sc = win.RenderScaling;
                var rects = new List<Rect>();
                bool full = FullWindow || Wpf.LastPointer?.Captured is Visual cv && cv.GetVisualRoot() == win;
                if (full) rects.Add(new Rect(0, 0, win.Bounds.Width, win.Bounds.Height));
                else if (win.Content is Visual root) Collect(root, rects, 0);

                var xr = Merge(rects).Select(r => new XRectangle
                {
                    x = (short)Math.Floor(r.X * sc), y = (short)Math.Floor(r.Y * sc),
                    width = (ushort)Math.Max(1, Math.Ceiling(r.Width * sc) + 1), height = (ushort)Math.Max(1, Math.Ceiling(r.Height * sc) + 1),
                }).Take(200).ToArray();
                string key = string.Join(";", xr.Select(r => $"{r.x},{r.y},{r.width},{r.height}"));
                if (key == last) return;
                last = key;
                XShapeCombineRectangles(display, xid, ShapeInput, 0, 0, xr, xr.Length, ShapeSet, Unsorted);
                XFlush(display);
            }
            catch (DllNotFoundException) { failed = true; timer?.Stop(); }
            catch (EntryPointNotFoundException) { failed = true; timer?.Stop(); }
            catch (Exception ex) { Program.Log(ex); }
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

        /// <summary>Überlappende bzw. enthaltene Rechtecke zusammenfassen (weniger Arbeit für den X-Server).</summary>
        static List<Rect> Merge(List<Rect> rs)
        {
            var list = rs.Where(r => r.Width >= 1 && r.Height >= 1).OrderByDescending(r => r.Width * r.Height).ToList();
            var outList = new List<Rect>();
            foreach (var r in list)
                if (!outList.Any(o => o.Contains(r))) outList.Add(r);
            return outList;
        }
    }
}
