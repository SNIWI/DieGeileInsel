using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Zwischenablage mit der WPF-Schnittstelle (synchron). Avalonia arbeitet asynchron: der Inhalt wird
    /// deshalb alle 0,8 s im Hintergrund gelesen (für den Verlauf), Schreiben geht sofort.
    /// </summary>
    public static class Clipboard
    {
        static string text;
        static Bitmap image;
        static List<string> files;
        static string sig;
        static bool busy, first = true;
        static DispatcherTimer timer;

        /// <summary>Inhalt hat sich geändert (Gegenstück zu WM_CLIPBOARDUPDATE).</summary>
        public static event Action Changed;

        static IClipboard Cb
        {
            get
            {
                try
                {
                    if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
                        return (d.MainWindow ?? d.Windows.FirstOrDefault())?.Clipboard;
                }
                catch { }
                return null;
            }
        }

        public static void Start()
        {
            if (timer != null) return;
            timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(800) };
            timer.Tick += async (s, e) => await PollAsync();
            timer.Start();
            _ = PollAsync();
        }

        static async Task PollAsync()
        {
            var cb = Cb;
            if (busy || cb == null) return;
            busy = true;
            try
            {
                var formats = await cb.GetFormatsAsync() ?? Array.Empty<string>();
                List<string> f = null;
                Bitmap img = null;
                string t = null;
                if (formats.Contains(DataFormats.Files) || formats.Contains("text/uri-list"))
                {
                    var raw = await cb.GetDataAsync("text/uri-list");
                    string s = raw as string ?? (raw is byte[] b ? System.Text.Encoding.UTF8.GetString(b) : null);
                    f = s?.Split('\n').Select(x => x.Trim()).Where(x => x.StartsWith("file://"))
                          .Select(x => Uri.UnescapeDataString(new Uri(x).LocalPath)).ToList();
                    if (f != null && f.Count == 0) f = null;
                }
                if (f == null && formats.Any(x => x == "image/png" || x == "PNG"))
                {
                    var raw = await cb.GetDataAsync(formats.Contains("image/png") ? "image/png" : "PNG");
                    if (raw is byte[] png && png.Length > 0) { try { using var ms = new MemoryStream(png); img = new Bitmap(ms); } catch { } }
                }
                if (f == null && img == null) t = await cb.GetTextAsync();
                string ns = f != null ? "F" + string.Join("|", f) : img != null ? "I" + img.PixelSize : "T" + (t ?? "");
                if (ns != sig)
                {
                    sig = ns; text = t; files = f; image = img;
                    if (!first) Changed?.Invoke();
                }
                first = false;
            }
            catch { }
            finally { busy = false; }
        }

        public static bool ContainsText() => !string.IsNullOrEmpty(text);
        public static string GetText() => text ?? "";
        public static bool ContainsImage() => image != null;
        public static Bitmap GetImage() => image;
        public static bool ContainsFileDropList() => files != null && files.Count > 0;
        public static List<string> GetFileDropList() => files?.ToList() ?? new List<string>();

        public static void SetText(string s)
        {
            text = s ?? ""; image = null; files = null;
            var cb = Cb;
            if (cb != null) _ = cb.SetTextAsync(text);
        }

        public static void SetImage(Bitmap bmp)
        {
            if (bmp == null) return;
            image = bmp; text = null; files = null;
            var cb = Cb;
            if (cb == null) return;
            try
            {
                using var ms = new MemoryStream();
                bmp.Save(ms);
                var data = new DataObject();
                data.Set("image/png", ms.ToArray());
                _ = cb.SetDataObjectAsync(data);
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        public static void SetFileDropList(IEnumerable list)
        {
            var paths = list?.Cast<object>().Select(o => o?.ToString()).Where(p => !string.IsNullOrEmpty(p)).ToList() ?? new List<string>();
            files = paths; text = null; image = null;
            var cb = Cb;
            if (cb == null || paths.Count == 0) return;
            try
            {
                string uris = string.Join("\r\n", paths.Select(p => new Uri(p).AbsoluteUri));
                var data = new DataObject();
                data.Set("text/uri-list", uris);
                data.Set("x-special/gnome-copied-files", "copy\n" + string.Join("\n", paths.Select(p => new Uri(p).AbsoluteUri)));
                data.Set(DataFormats.Text, string.Join("\n", paths));
                _ = cb.SetDataObjectAsync(data);
            }
            catch (Exception ex) { Program.Log(ex); }
        }
    }

    public static class ColorConverter
    {
        public static object ConvertFromString(string s) => Color.Parse(s);
    }

    public class GradientStopCollection : GradientStops { }

    /// <summary>Verläufe mit den WPF-Konstruktoren (Winkel in Grad, wie in WPF).</summary>
    public static class Gradient
    {
        /// <summary>Radialer Verlauf von innen (a) nach außen (b), wie new RadialGradientBrush(a, b) in WPF.</summary>
        public static RadialGradientBrush Radial(Color a, Color b) => new RadialGradientBrush { GradientStops = { new GradientStop(a, 0), new GradientStop(b, 1) } };

        static (RelativePoint s, RelativePoint e) Ends(double angle)
        {
            double r = angle * Math.PI / 180;
            return (new RelativePoint(0, 0, RelativeUnit.Relative), new RelativePoint(Math.Cos(r), Math.Sin(r), RelativeUnit.Relative));
        }

        public static LinearGradientBrush Linear(Color a, Color b, double angle)
        {
            var (s, e) = Ends(angle);
            return new LinearGradientBrush { StartPoint = s, EndPoint = e, GradientStops = { new GradientStop(a, 0), new GradientStop(b, 1) } };
        }

        public static LinearGradientBrush Linear(Color a, Color b, Point start, Point end) => new LinearGradientBrush
        {
            StartPoint = new RelativePoint(start, RelativeUnit.Relative), EndPoint = new RelativePoint(end, RelativeUnit.Relative),
            GradientStops = { new GradientStop(a, 0), new GradientStop(b, 1) },
        };

        public static LinearGradientBrush Linear(GradientStops stops, double angle)
        {
            var (s, e) = Ends(angle);
            var g = new LinearGradientBrush { StartPoint = s, EndPoint = e };
            foreach (var st in stops) g.GradientStops.Add(new GradientStop(st.Color, st.Offset));
            return g;
        }

        public static LinearGradientBrush Linear(GradientStops stops, Point start, Point end)
        {
            var g = new LinearGradientBrush { StartPoint = new RelativePoint(start, RelativeUnit.Relative), EndPoint = new RelativePoint(end, RelativeUnit.Relative) };
            foreach (var st in stops) g.GradientStops.Add(new GradientStop(st.Color, st.Offset));
            return g;
        }
    }

    /// <summary>Bilder laden (Gegenstück zu BitmapImage mit DecodePixelWidth).</summary>
    public static class Img
    {
        public static Bitmap Load(string pathOrUri, int decodeWidth = 0)
        {
            try
            {
                string p = pathOrUri;
                if (Uri.TryCreate(pathOrUri, UriKind.Absolute, out var u) && u.IsFile) p = u.LocalPath;
                if (!File.Exists(p)) return null;
                using var fs = File.OpenRead(p);
                return decodeWidth > 0 ? Bitmap.DecodeToWidth(fs, decodeWidth) : new Bitmap(fs);
            }
            catch { return null; }
        }

        public static Bitmap Load(Stream s, int decodeWidth = 0)
        {
            try { return decodeWidth > 0 ? Bitmap.DecodeToWidth(s, decodeWidth) : new Bitmap(s); }
            catch { return null; }
        }

        public static Bitmap Load(byte[] data, int decodeWidth = 0)
        {
            if (data == null || data.Length == 0) return null;
            using var ms = new MemoryStream(data);
            return Load(ms, decodeWidth);
        }
    }
}
