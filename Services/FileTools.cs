using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DynamicIsland
{
    /// <summary>
    /// Umwandeln und Packen von Dateien, die auf die Island gezogen werden – alles lokal:
    /// Bilder in JPG / PNG / „Kleiner“, Bilder zu einem PDF, beliebige Dateien als ZIP.
    /// Das Ergebnis landet neben der ersten Datei (bei schreibgeschützten Ordnern im Ordner „Downloads“).
    /// WebP fehlt bewusst: Windows bringt dafür keinen Encoder mit.
    /// </summary>
    public static class FileTools
    {
        public static readonly string[] ImageExt = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".heic", ".ico" };

        public static bool IsImage(string path) => ImageExt.Contains(Path.GetExtension(path ?? "").ToLowerInvariant());

        /// <summary>Welche Ziele für diese Dateien passen: jpg, png, small, pdf, zip.</summary>
        public static List<string> Targets(IReadOnlyList<string> files)
        {
            var t = new List<string>();
            if (files.Count == 0) return t;
            bool allImages = files.All(IsImage);
            if (allImages)
            {
                if (files.Any(f => !Path.GetExtension(f).Equals(".jpg", StringComparison.OrdinalIgnoreCase) && !Path.GetExtension(f).Equals(".jpeg", StringComparison.OrdinalIgnoreCase))) t.Add("jpg");
                if (files.Any(f => !Path.GetExtension(f).Equals(".png", StringComparison.OrdinalIgnoreCase))) t.Add("png");
                t.Add("pdf");
                t.Add("small");
            }
            t.Add("zip");
            return t;
        }

        public static string Label(string target) => target switch
        {
            "jpg" => "JPG",
            "png" => "PNG",
            "pdf" => "PDF",
            "zip" => "ZIP",
            "small" => "Kleiner",
            _ => target
        };

        /// <summary>Wandelt um und meldet den Fortschritt (0–1). Gibt die erzeugten Dateien zurück.</summary>
        public static Task<List<string>> RunAsync(IReadOnlyList<string> files, string target, Action<double> progress) => Task.Run(() =>
        {
            var outFiles = new List<string>();
            switch (target)
            {
                case "zip":
                    outFiles.Add(Zip(files, progress));
                    break;
                case "pdf":
                    outFiles.Add(Pdf(files, progress));
                    break;
                default:
                    for (int i = 0; i < files.Count; i++)
                    {
                        outFiles.Add(ConvertImage(files[i], target));
                        progress?.Invoke((i + 1.0) / files.Count);
                    }
                    break;
            }
            return outFiles;
        });

        // ---- Bilder ----
        static BitmapSource Load(string path)
        {
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            bi.UriSource = new Uri(path);
            bi.EndInit();
            bi.Freeze();
            return bi;
        }

        /// <summary>Durchsichtige Bereiche auf Weiß legen (JPG und PDF kennen keine Transparenz).</summary>
        static BitmapSource Flatten(BitmapSource src, double scale = 1)
        {
            int w = Math.Max(1, (int)Math.Round(src.PixelWidth * scale)), h = Math.Max(1, (int)Math.Round(src.PixelHeight * scale));
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(Brushes.White, null, new System.Windows.Rect(0, 0, w, h));
                dc.DrawImage(src, new System.Windows.Rect(0, 0, w, h));
            }
            var rt = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rt.Render(dv);
            rt.Freeze();
            return rt;
        }

        static string ConvertImage(string path, string target)
        {
            var src = Load(path);
            BitmapEncoder enc;
            string ext;
            string suffix = "";
            BitmapSource img = src;
            if (target == "png") { enc = new PngBitmapEncoder(); ext = ".png"; }
            else
            {
                // jpg / small: JPG mit 92 bzw. 85 % Qualität, „Kleiner“ zusätzlich auf halbe Kantenlänge
                bool small = target == "small";
                img = Flatten(src, small ? 0.5 : 1);
                enc = new JpegBitmapEncoder { QualityLevel = small ? 85 : 92 };
                ext = ".jpg";
                if (small) suffix = "-klein";
            }
            enc.Frames.Add(BitmapFrame.Create(img));
            var outPath = FreeName(OutDir(path), Path.GetFileNameWithoutExtension(path) + suffix, ext);
            using (var fs = File.Create(outPath)) enc.Save(fs);
            return outPath;
        }

        /// <summary>Ein PDF mit einer Seite pro Bild (JPEG eingebettet, Seite so groß wie das Bild).</summary>
        static string Pdf(IReadOnlyList<string> files, Action<double> progress)
        {
            var pages = new List<(byte[] jpg, int w, int h)>();
            for (int i = 0; i < files.Count; i++)
            {
                var img = Flatten(Load(files[i]));
                var enc = new JpegBitmapEncoder { QualityLevel = 90 };
                enc.Frames.Add(BitmapFrame.Create(img));
                using var ms = new MemoryStream();
                enc.Save(ms);
                pages.Add((ms.ToArray(), img.PixelWidth, img.PixelHeight));
                progress?.Invoke((i + 1.0) / (files.Count + 1));
            }
            var name = files.Count == 1 ? Path.GetFileNameWithoutExtension(files[0]) : "Bilder";
            var outPath = FreeName(OutDir(files[0]), name, ".pdf");
            WritePdf(outPath, pages);
            progress?.Invoke(1);
            return outPath;
        }

        static void WritePdf(string path, List<(byte[] jpg, int w, int h)> pages)
        {
            using var fs = File.Create(path);
            var offsets = new List<long>();
            void W(string s) { var b = Encoding.ASCII.GetBytes(s); fs.Write(b, 0, b.Length); }
            void Obj(Action body) { offsets.Add(fs.Position); W(offsets.Count + " 0 obj\n"); body(); W("\nendobj\n"); }

            W("%PDF-1.4\n%âãÏÓ\n");
            int n = pages.Count;
            // 1 = Katalog, 2 = Seitenbaum, dann je Seite: Seite, Inhalt, Bild
            Obj(() => W("<< /Type /Catalog /Pages 2 0 R >>"));
            var kids = string.Join(" ", Enumerable.Range(0, n).Select(i => (3 + i * 3) + " 0 R"));
            Obj(() => W("<< /Type /Pages /Kids [" + kids + "] /Count " + n + " >>"));
            for (int i = 0; i < n; i++)
            {
                var (jpg, w, h) = pages[i];
                double pw = w * 72.0 / 96, ph = h * 72.0 / 96;
                string sw = pw.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture), sh = ph.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
                int page = 3 + i * 3, content = page + 1, image = page + 2;
                Obj(() => W("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + sw + " " + sh + "] /Resources << /XObject << /Im0 " + image + " 0 R >> >> /Contents " + content + " 0 R >>"));
                var draw = "q " + sw + " 0 0 " + sh + " 0 0 cm /Im0 Do Q";
                Obj(() => W("<< /Length " + draw.Length + " >>\nstream\n" + draw + "\nendstream"));
                Obj(() =>
                {
                    W("<< /Type /XObject /Subtype /Image /Width " + w + " /Height " + h + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length " + jpg.Length + " >>\nstream\n");
                    fs.Write(jpg, 0, jpg.Length);
                    W("\nendstream");
                });
            }
            long xref = fs.Position;
            W("xref\n0 " + (offsets.Count + 1) + "\n0000000000 65535 f \n");
            foreach (var o in offsets) W(o.ToString("D10") + " 00000 n \n");
            W("trailer\n<< /Size " + (offsets.Count + 1) + " /Root 1 0 R >>\nstartxref\n" + xref + "\n%%EOF\n");
        }

        // ---- ZIP ----
        static string Zip(IReadOnlyList<string> files, Action<double> progress)
        {
            var name = files.Count == 1 ? Path.GetFileNameWithoutExtension(files[0].TrimEnd('\\')) : "Archiv";
            var outPath = FreeName(OutDir(files[0]), name, ".zip");
            using var zip = ZipFile.Open(outPath, ZipArchiveMode.Create);
            for (int i = 0; i < files.Count; i++)
            {
                var f = files[i];
                if (Directory.Exists(f))
                {
                    var root = Path.GetDirectoryName(f.TrimEnd('\\')) ?? f;
                    foreach (var file in Directory.EnumerateFiles(f, "*", SearchOption.AllDirectories))
                        zip.CreateEntryFromFile(file, Path.GetRelativePath(root, file), CompressionLevel.Optimal);
                }
                else if (File.Exists(f)) zip.CreateEntryFromFile(f, Path.GetFileName(f), CompressionLevel.Optimal);
                progress?.Invoke((i + 1.0) / files.Count);
            }
            return outPath;
        }

        // ---- Helfer ----
        /// <summary>Ordner der Datei, wenn er beschreibbar ist – sonst Downloads.</summary>
        static string OutDir(string path)
        {
            var dir = Directory.Exists(path) ? Path.GetDirectoryName(path.TrimEnd('\\')) : Path.GetDirectoryName(path);
            try
            {
                if (!string.IsNullOrEmpty(dir) && !dir.StartsWith(Shelf.Folder, StringComparison.OrdinalIgnoreCase))
                {
                    var probe = Path.Combine(dir, ".insel-" + Guid.NewGuid().ToString("N").Substring(0, 6));
                    File.WriteAllText(probe, "");
                    File.Delete(probe);
                    return dir;
                }
            }
            catch { }
            return Native.DownloadsFolder();
        }

        static string FreeName(string dir, string name, string ext)
        {
            var p = Path.Combine(dir, name + ext);
            for (int i = 2; File.Exists(p); i++) p = Path.Combine(dir, name + " (" + i + ")" + ext);
            return p;
        }

        // ---- Teilen (Windows-Teilen-Dialog: In der Nähe teilen, Phone Link, Mail …) ----
        static List<string> sharePaths;
        static bool shareHooked;

        public static void Share(IntPtr hwnd, IReadOnlyList<string> paths)
        {
            sharePaths = paths.ToList();
            var dtm = Windows.ApplicationModel.DataTransfer.DataTransferManagerInterop.GetForWindow(hwnd);
            if (!shareHooked)
            {
                shareHooked = true;
                dtm.DataRequested += async (s, e) =>
                {
                    var def = e.Request.GetDeferral();
                    try
                    {
                        var list = sharePaths ?? new List<string>();
                        e.Request.Data.Properties.Title = list.Count == 1 ? Path.GetFileName(list[0]) : list.Count + " Dateien";
                        e.Request.Data.Properties.Description = "Aus der Geilen Insel";
                        var items = new List<Windows.Storage.IStorageItem>();
                        foreach (var p in list)
                        {
                            if (File.Exists(p)) items.Add(await Windows.Storage.StorageFile.GetFileFromPathAsync(p));
                            else if (Directory.Exists(p)) items.Add(await Windows.Storage.StorageFolder.GetFolderFromPathAsync(p));
                        }
                        e.Request.Data.SetStorageItems(items);
                    }
                    catch (Exception ex) { Program.Log(ex); e.Request.FailWithDisplayText("Konnte nicht teilen"); }
                    finally { def.Complete(); }
                };
            }
            Windows.ApplicationModel.DataTransfer.DataTransferManagerInterop.ShowShareUIForWindow(hwnd);
        }
    }
}
