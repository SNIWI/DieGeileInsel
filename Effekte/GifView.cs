using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Spielt ein animiertes GIF ab (WPF zeigt sonst nur das erste Bild). Setzt die Einzelbilder mit Versatz,
    /// Transparenz und Entsorgungsart selbst zu einem Bild zusammen – immer nur ein Bild im Speicher,
    /// läuft nur, solange es angezeigt wird.
    /// </summary>
    public sealed class GifView : Image
    {
        sealed class Frame
        {
            public BitmapSource Src;
            public int X, Y, W, H, Disposal;
            public TimeSpan Delay;
        }

        readonly List<Frame> frames = new List<Frame>();
        WriteableBitmap canvas;
        int[] buf, saved;
        int cw, ch, index = -1;
        System.IO.Stream stream;   // bleibt offen: die Bilder werden erst beim Zeigen daraus gelesen
        readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Render);

        public GifView(Uri uri)
        {
            Stretch = Stretch.Uniform;
            SnapsToDevicePixels = true;
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
            try { Load(uri); }
            catch (Exception ex) { Program.Log(ex); }
            timer.Tick += (s, e) => Next();
            Loaded += (s, e) => { if (frames.Count > 1) { index = -1; Next(); } };
            Unloaded += (s, e) => timer.Stop();
            IsVisibleChanged += (s, e) => { if (!IsVisible) timer.Stop(); else if (IsLoaded && frames.Count > 1 && !timer.IsEnabled) Next(); };
        }

        /// <summary>Seitenverhältnis (Breite/Höhe) des GIFs.</summary>
        public double Aspect => ch > 0 ? (double)cw / ch : 2.5;

        void Load(Uri uri)
        {
            var info = Application.GetResourceStream(uri);
            if (info == null) return;
            stream = info.Stream;
            var dec = new GifBitmapDecoder(info.Stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.Default);   // Bilder erst beim Zeigen entpacken (spart Speicher)
            cw = Meta(dec.Metadata, "/logscrdesc/Width", 0);
            ch = Meta(dec.Metadata, "/logscrdesc/Height", 0);
            foreach (var f in dec.Frames)
            {
                var m = f.Metadata as BitmapMetadata;
                BitmapSource src = f;
                int delay = Meta(m, "/grctlext/Delay", 10);
                frames.Add(new Frame
                {
                    Src = src,
                    X = Meta(m, "/imgdesc/Left", 0),
                    Y = Meta(m, "/imgdesc/Top", 0),
                    W = src.PixelWidth,
                    H = src.PixelHeight,
                    Disposal = Meta(m, "/grctlext/Disposal", 0),
                    Delay = TimeSpan.FromMilliseconds(delay <= 1 ? 100 : delay * 10)
                });
            }
            if (frames.Count == 0) return;
            if (cw <= 0 || ch <= 0) { cw = frames[0].W; ch = frames[0].H; }
            canvas = new WriteableBitmap(cw, ch, 96, 96, PixelFormats.Bgra32, null);
            buf = new int[cw * ch];
            Source = canvas;
            index = -1;
            Next();      // erstes Bild sofort (auch für Bildschirmfotos der Einstellungen)
            timer.Stop();
        }

        static int Meta(BitmapMetadata m, string q, int def)
        {
            try
            {
                var v = m?.GetQuery(q);
                return v == null ? def : Convert.ToInt32(v);
            }
            catch { return def; }
        }

        void Next()
        {
            if (frames.Count == 0 || canvas == null) return;
            // vorheriges Bild entsorgen
            if (index >= 0)
            {
                var p = frames[index];
                if (p.Disposal == 2) Clear(p.X, p.Y, p.W, p.H);
                else if (p.Disposal == 3 && saved != null) Array.Copy(saved, buf, buf.Length);
            }
            index = (index + 1) % frames.Count;
            if (index == 0) Array.Clear(buf, 0, buf.Length);
            var f = frames[index];
            if (f.Disposal == 3) { saved ??= new int[buf.Length]; Array.Copy(buf, saved, buf.Length); }
            Draw(f);
            canvas.WritePixels(new Int32Rect(0, 0, cw, ch), buf, cw * 4, 0);
            if (frames.Count > 1 && IsLoaded && IsVisible)
            {
                timer.Interval = f.Delay < TimeSpan.FromMilliseconds(20) ? TimeSpan.FromMilliseconds(20) : f.Delay;
                timer.Start();
            }
        }

        void Clear(int x, int y, int w, int h)
        {
            for (int r = Math.Max(0, y); r < Math.Min(ch, y + h); r++)
                Array.Clear(buf, r * cw + Math.Max(0, x), Math.Max(0, Math.Min(cw, x + w) - Math.Max(0, x)));
        }

        void Draw(Frame f)
        {
            var px = new int[f.W * f.H];
            new FormatConvertedBitmap(f.Src, PixelFormats.Bgra32, null, 0).CopyPixels(px, f.W * 4, 0);
            for (int r = 0; r < f.H; r++)
            {
                int ty = f.Y + r;
                if (ty < 0 || ty >= ch) continue;
                for (int c = 0; c < f.W; c++)
                {
                    int tx = f.X + c;
                    if (tx < 0 || tx >= cw) continue;
                    int v = px[r * f.W + c];
                    if ((v >> 24) != 0) buf[ty * cw + tx] = v;   // GIF: Pixel ist ganz da oder ganz durchsichtig
                }
            }
        }
    }
}
