using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Nimmt die Island als animiertes GIF auf (für README und Einstellungen; Test-Route
    /// <c>/test?event=record&amp;file=…&amp;secs=5</c>). Hintergrund #39395A wie bei den bisherigen GIFs,
    /// eigene 255-Farben-Palette (Median-Cut), nur geänderte Pixel pro Bild, Dauer pro Bild aus der echten Zeit.
    /// </summary>
    public sealed class GifRecorder
    {
        public static readonly Color Background = Color.FromRgb(0x39, 0x39, 0x5A);
        const int Transparent = 255;

        readonly FrameworkElement target;
        readonly double scale;
        readonly List<(byte[] px, long ms)> frames = new List<(byte[], long)>();
        int w, h;
        readonly Stopwatch sw = new Stopwatch();

        public bool Running => running;
        /// <summary>Läuft gerade irgendeine Aufnahme? Dann bleibt das Fenster voll hoch (Sparsam.cs).</summary>
        public static bool AnyRunning;

        readonly Rect region;
        readonly Action<DrawingContext> over;   // zeichnet Zusatzfenster darüber (Schnee, Feuerwerk), Ursprung = Ausschnitt

        /// <summary>region = aufzunehmender Ausschnitt in Einheiten von <paramref name="target"/> (DIP).</summary>
        public GifRecorder(FrameworkElement target, double scale, Rect region, Action<DrawingContext> over = null) { this.target = target; this.scale = scale; this.region = region; this.over = over; }

        /// <summary>Aufnahme starten; nach <paramref name="secs"/> Sekunden wird <paramref name="file"/> geschrieben.</summary>
        public void Start(double secs, string file, int fps = 20, int width = 860, Action<string> done = null)
        {
            frames.Clear();
            sw.Restart();
            // im Bildtakt aufnehmen, sobald seit dem letzten Bild genug Zeit vergangen ist (ein Timer käme nur auf ~10 Bilder/s)
            double step = 1000.0 / fps;
            long last = -100000;
            running = true;
            AnyRunning = true;
            EventHandler onFrame = null;
            onFrame = (s, e) =>
            {
                renders++;
                if (sw.ElapsedMilliseconds - last >= step - 4) { last = sw.ElapsedMilliseconds; Capture(); }
                if (sw.Elapsed.TotalSeconds < secs) return;
                CompositionTarget.Rendering -= onFrame;
                running = false;
                AnyRunning = false;
                string msg;
                try { msg = Write(file, width); }
                catch (Exception ex) { Program.Log(ex); msg = "Fehler: " + ex.Message; }
                frames.Clear();
                done?.Invoke(msg);
            };
            CompositionTarget.Rendering += onFrame;
        }

        bool running;
        int renders;

        long capMs;
        void Capture()
        {
            if (target.ActualWidth < 1) return;
            var t0 = sw.ElapsedMilliseconds;
            // feste Bildgröße: nur der Ausschnitt um die Island (schneller als das ganze Fenster)
            if (frames.Count == 0) { w = (int)(region.Width * scale); h = (int)(region.Height * scale); }
            var bmp = new RenderTargetBitmap(w, h, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                var r = new Rect(0, 0, region.Width, region.Height);
                dc.DrawRectangle(new SolidColorBrush(Background), null, r);
                var vb = new VisualBrush(target)
                {
                    ViewboxUnits = BrushMappingMode.Absolute, Viewbox = region,
                    ViewportUnits = BrushMappingMode.Absolute, Viewport = r, Stretch = Stretch.Fill
                };
                dc.DrawRectangle(vb, null, r);
                over?.Invoke(dc);
            }
            bmp.Render(dv);
            var px = new byte[w * h * 4];
            bmp.CopyPixels(px, w * 4, 0);
            frames.Add((px, t0));
            capMs += sw.ElapsedMilliseconds - t0;
        }

        // ------------------------------------------------------------------
        string Write(string file, int targetW)
        {
            if (frames.Count < 2) return "zu wenige Bilder";
            // 1) Ausschnitt: alles, was sich irgendwann vom Hintergrund unterscheidet, plus Rand
            int bgB = Background.B, bgG = Background.G, bgR = Background.R;
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            foreach (var (px, _) in frames)
                for (int y = 0; y < h; y += 1)
                {
                    int row = y * w * 4;
                    for (int x = 0; x < w; x += 2)
                    {
                        int i = row + x * 4;
                        if (Math.Abs(px[i] - bgB) + Math.Abs(px[i + 1] - bgG) + Math.Abs(px[i + 2] - bgR) > 12)
                        {
                            if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                        }
                    }
                }
            if (x1 < 0) return "nichts zu sehen";
            const int pad = 16;
            y0 = Math.Max(0, y0 - pad); y1 = Math.Min(h - 1, y1 + pad);
            int cw = Math.Max(targetW, x1 - x0 + 1 + 2 * pad);
            // Ausschnitt schon so breit wie gewünscht → so lassen (Island bleibt, wo sie ist, z. B. in der Ecke);
            // sonst mittig um den Inhalt, außerhalb = Hintergrund
            int cx = w <= cw ? (w - cw) / 2 : Math.Max(0, Math.Min(w - cw, (x0 + x1) / 2 - cw / 2));
            int ch = y1 - y0 + 1;

            // 2) Palette (Median-Cut über ein 15-Bit-Histogramm aller Bilder)
            var hist = new int[32768];
            foreach (var (px, _) in frames)
                for (int y = y0; y <= y1; y += 2)
                    for (int x = Math.Max(0, cx); x < Math.Min(w, cx + cw); x += 2)
                    {
                        int i = (y * w + x) * 4;
                        hist[(px[i + 2] >> 3) << 10 | (px[i + 1] >> 3) << 5 | (px[i] >> 3)]++;
                    }
            hist[(bgR >> 3) << 10 | (bgG >> 3) << 5 | (bgB >> 3)] += 1000;
            // Hintergrund und Schwarz füllen fast das ganze Bild: gedämpft zählen, sonst bekommen Text, Ringe und Katzen zu wenige Farben ab
            for (int i = 0; i < hist.Length; i++) if (hist[i] > 0) hist[i] = 1 + (int)Math.Pow(hist[i], 0.4);
            var palette = MedianCut(hist, 254);
            palette.Insert(0, Background);          // Index 0 = Hintergrund
            while (palette.Count < 256) palette.Add(Colors.Black);
            var lut = new short[32768];
            for (int i = 0; i < lut.Length; i++) lut[i] = -1;

            byte Map(int r, int g, int b)
            {
                int key = (r >> 3) << 10 | (g >> 3) << 5 | (b >> 3);
                if (lut[key] >= 0) return (byte)lut[key];
                int best = 0, bd = int.MaxValue;
                for (int p = 0; p < 255; p++)
                {
                    var c = palette[p];
                    int dr = c.R - r, dg = c.G - g, db = c.B - b;
                    int d = 3 * dr * dr + 4 * dg * dg + 2 * db * db;
                    if (d < bd) { bd = d; best = p; }
                }
                lut[key] = (short)best;
                return (byte)best;
            }

            // 3) Bilder auf die Palette abbilden, nur Änderungen schreiben
            using var fs = File.Create(file);
            using var bw = new BinaryWriter(fs);
            bw.Write(new[] { (byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a' });
            bw.Write((ushort)cw); bw.Write((ushort)ch);
            bw.Write((byte)0xF7); bw.Write((byte)0); bw.Write((byte)0);
            foreach (var c in palette) { bw.Write(c.R); bw.Write(c.G); bw.Write(c.B); }
            bw.Write(new byte[] { 0x21, 0xFF, 0x0B });
            bw.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
            bw.Write(new byte[] { 0x03, 0x01, 0x00, 0x00, 0x00 });   // endlos wiederholen

            byte[] prev = null;
            var cur = new byte[cw * ch];
            int written = 0;
            long carry = 0;                 // Restzeit in ms (GIF zählt in 1/100 s)
            for (int f = 0; f < frames.Count; f++)
            {
                var (px, ms) = frames[f];
                for (int y = 0; y < ch; y++)
                    for (int x = 0; x < cw; x++)
                    {
                        int sx = cx + x, sy = y0 + y;
                        if (sx < 0 || sx >= w) { cur[y * cw + x] = 0; continue; }
                        int i = (sy * w + sx) * 4;
                        cur[y * cw + x] = Map(px[i + 2], px[i + 1], px[i]);
                    }
                long next = f + 1 < frames.Count ? frames[f + 1].ms : ms + 50;
                long dur = next - ms + carry;
                int cs = (int)Math.Max(2, dur / 10);
                carry = dur - cs * 10;
                // geänderter Bereich
                int fx0 = 0, fy0 = 0, fx1 = cw - 1, fy1 = ch - 1;
                if (prev != null)
                {
                    fx0 = cw; fy0 = ch; fx1 = -1; fy1 = -1;
                    for (int y = 0; y < ch; y++)
                        for (int x = 0; x < cw; x++)
                            if (cur[y * cw + x] != prev[y * cw + x]) { if (x < fx0) fx0 = x; if (x > fx1) fx1 = x; if (y < fy0) fy0 = y; if (y > fy1) fy1 = y; }
                    if (fx1 < 0) { fx0 = fy0 = 0; fx1 = fy1 = 0; }   // nichts geändert: 1 Pixel, nur Zeit
                }
                int fw = fx1 - fx0 + 1, fh = fy1 - fy0 + 1;
                var idx = new byte[fw * fh];
                for (int y = 0; y < fh; y++)
                    for (int x = 0; x < fw; x++)
                    {
                        int k = (fy0 + y) * cw + fx0 + x;
                        idx[y * fw + x] = prev != null && cur[k] == prev[k] ? (byte)Transparent : cur[k];
                    }
                bw.Write(new byte[] { 0x21, 0xF9, 0x04, (byte)(prev != null ? 0x05 : 0x04) });   // nicht entsorgen (+ durchsichtig)
                bw.Write((ushort)cs); bw.Write((byte)Transparent); bw.Write((byte)0);
                bw.Write((byte)0x2C); bw.Write((ushort)fx0); bw.Write((ushort)fy0); bw.Write((ushort)fw); bw.Write((ushort)fh); bw.Write((byte)0);
                Lzw(bw, idx);
                prev ??= new byte[cw * ch];
                Array.Copy(cur, prev, cur.Length);
                written++;
            }
            bw.Write((byte)0x3B);
            return $"{written} Bilder, {cw}x{ch}, Aufnahme {capMs / Math.Max(1, frames.Count)} ms/Bild, {renders} Render-Takte";
        }

        static List<Color> MedianCut(int[] hist, int count)
        {
            var boxes = new List<List<int>> { Enumerable.Range(0, hist.Length).Where(i => hist[i] > 0).ToList() };
            while (boxes.Count < count)
            {
                // größte Box (nach Anzahl Pixel × Spannweite) teilen
                List<int> pick = null; double score = -1; int axis = 0;
                foreach (var b in boxes)
                {
                    if (b.Count < 2) continue;
                    int[] mn = { 31, 31, 31 }, mx = { 0, 0, 0 };
                    long n = 0;
                    foreach (var k in b)
                    {
                        int[] c = { k >> 10, (k >> 5) & 31, k & 31 };
                        for (int a = 0; a < 3; a++) { mn[a] = Math.Min(mn[a], c[a]); mx[a] = Math.Max(mx[a], c[a]); }
                        n += hist[k];
                    }
                    int ax = 0; for (int a = 1; a < 3; a++) if (mx[a] - mn[a] > mx[ax] - mn[ax]) ax = a;
                    double sc = (mx[ax] - mn[ax]) * Math.Sqrt(n);
                    if (sc > score) { score = sc; pick = b; axis = ax; }
                }
                if (pick == null || score <= 0) break;
                int sh = axis == 0 ? 10 : axis == 1 ? 5 : 0;
                pick.Sort((p, q) => ((p >> sh) & 31).CompareTo((q >> sh) & 31));
                long total = pick.Sum(k => (long)hist[k]), acc = 0;
                int cut = 1;
                for (int i = 0; i < pick.Count - 1; i++) { acc += hist[pick[i]]; if (acc >= total / 2) { cut = i + 1; break; } }
                boxes.Remove(pick);
                boxes.Add(pick.GetRange(0, cut));
                boxes.Add(pick.GetRange(cut, pick.Count - cut));
            }
            var res = new List<Color>();
            foreach (var b in boxes)
            {
                double r = 0, g = 0, bl = 0, n = 0;
                foreach (var k in b) { double c = hist[k]; r += (k >> 10) * c; g += ((k >> 5) & 31) * c; bl += (k & 31) * c; n += c; }
                if (n == 0) continue;
                res.Add(Color.FromRgb((byte)Math.Min(255, r / n * 8.226), (byte)Math.Min(255, g / n * 8.226), (byte)Math.Min(255, bl / n * 8.226)));
            }
            return res;
        }

        /// <summary>GIF-LZW mit 8 Bit Startgröße, in Blöcken zu 255 Byte.</summary>
        static void Lzw(BinaryWriter bw, byte[] data)
        {
            const int minCode = 8, clear = 256, eoi = 257;
            bw.Write((byte)minCode);
            var block = new List<byte>(255);
            int bitBuf = 0, bitCount = 0;
            void Out(int code, int size)
            {
                bitBuf |= code << bitCount; bitCount += size;
                while (bitCount >= 8)
                {
                    block.Add((byte)(bitBuf & 0xFF)); bitBuf >>= 8; bitCount -= 8;
                    if (block.Count == 255) { bw.Write((byte)255); bw.Write(block.ToArray()); block.Clear(); }
                }
            }
            var dict = new Dictionary<int, int>();
            int codeSize = minCode + 1, next = eoi + 1;
            Out(clear, codeSize);
            int prefix = data.Length > 0 ? data[0] : 0;
            for (int i = 1; i < data.Length; i++)
            {
                int k = data[i];
                int key = (prefix << 8) | k;
                if (dict.TryGetValue(key, out int code)) { prefix = code; continue; }
                Out(prefix, codeSize);
                if (next < 4096)
                {
                    dict[key] = next++;
                    if (next > (1 << codeSize) && codeSize < 12) codeSize++;
                }
                else { Out(clear, codeSize); dict.Clear(); codeSize = minCode + 1; next = eoi + 1; }
                prefix = k;
            }
            Out(prefix, codeSize);
            Out(eoi, codeSize);
            if (bitCount > 0) Out(0, 8 - bitCount);
            if (block.Count > 0) { bw.Write((byte)block.Count); bw.Write(block.ToArray()); }
            bw.Write((byte)0);
        }
    }
}
