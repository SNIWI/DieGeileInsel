using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SkiaSharp;

namespace DynamicIsland
{
    /// <summary>
    /// Umwandeln im Port (Linux/macOS): JPG, PNG, „Kleiner“, PDF aus Bildern und ZIP. Bilder laufen über SkiaSharp,
    /// das Avalonia ohnehin mitbringt – kein zusätzlicher Download. HEIC kann SkiaSharp nicht lesen.
    /// </summary>
    public static class FileTools
    {
        public static readonly string[] ImageExt = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp", ".ico" };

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
        static SKBitmap Load(string path)
        {
            using var codec = SKCodec.Create(path) ?? throw new InvalidDataException("Bild nicht lesbar: " + Path.GetFileName(path));
            var bmp = SKBitmap.Decode(codec);
            if (bmp == null) throw new InvalidDataException("Bild nicht lesbar: " + Path.GetFileName(path));
            // Drehung aus den Kameradaten übernehmen
            var o = codec.EncodedOrigin;
            if (o == SKEncodedOrigin.TopLeft || o == SKEncodedOrigin.Default) return bmp;
            bool swap = o == SKEncodedOrigin.LeftTop || o == SKEncodedOrigin.RightTop || o == SKEncodedOrigin.RightBottom || o == SKEncodedOrigin.LeftBottom;
            var rot = new SKBitmap(swap ? bmp.Height : bmp.Width, swap ? bmp.Width : bmp.Height);
            using (var c = new SKCanvas(rot))
            {
                c.SetMatrix(o switch
                {
                    SKEncodedOrigin.BottomRight => SKMatrix.CreateRotationDegrees(180, bmp.Width / 2f, bmp.Height / 2f),
                    SKEncodedOrigin.RightTop => SKMatrix.CreateRotationDegrees(90).PostConcat(SKMatrix.CreateTranslation(bmp.Height, 0)),
                    SKEncodedOrigin.LeftBottom => SKMatrix.CreateRotationDegrees(270).PostConcat(SKMatrix.CreateTranslation(0, bmp.Width)),
                    _ => SKMatrix.Identity
                });
                c.DrawBitmap(bmp, 0, 0);
            }
            bmp.Dispose();
            return rot;
        }

        /// <summary>Durchsichtige Bereiche auf Weiß legen (JPG und PDF kennen keine Transparenz), optional verkleinern.</summary>
        static SKBitmap Flatten(SKBitmap src, double scale = 1)
        {
            int w = Math.Max(1, (int)Math.Round(src.Width * scale)), h = Math.Max(1, (int)Math.Round(src.Height * scale));
            var dst = new SKBitmap(w, h, SKColorType.Rgba8888, SKAlphaType.Opaque);
            using var c = new SKCanvas(dst);
            c.Clear(SKColors.White);
            using var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
            c.DrawBitmap(src, new SKRect(0, 0, w, h), paint);
            return dst;
        }

        static byte[] Encode(SKBitmap img, SKEncodedImageFormat fmt, int quality)
        {
            using var image = SKImage.FromBitmap(img);
            using var data = image.Encode(fmt, quality);
            return data.ToArray();
        }

        static string ConvertImage(string path, string target)
        {
            using var src = Load(path);
            string ext, suffix = "";
            byte[] bytes;
            if (target == "png") { bytes = Encode(src, SKEncodedImageFormat.Png, 100); ext = ".png"; }
            else
            {
                // jpg / small: JPG mit 92 bzw. 85 % Qualität, „Kleiner“ zusätzlich auf halbe Kantenlänge
                bool small = target == "small";
                using var img = Flatten(src, small ? 0.5 : 1);
                bytes = Encode(img, SKEncodedImageFormat.Jpeg, small ? 85 : 92);
                ext = ".jpg";
                if (small) suffix = "-klein";
            }
            var outPath = FreeName(OutDir(path), Path.GetFileNameWithoutExtension(path) + suffix, ext);
            File.WriteAllBytes(outPath, bytes);
            return outPath;
        }

        /// <summary>Ein PDF mit einer Seite pro Bild (JPEG eingebettet, Seite so groß wie das Bild).</summary>
        static string Pdf(IReadOnlyList<string> files, Action<double> progress)
        {
            var pages = new List<(byte[] jpg, int w, int h)>();
            for (int i = 0; i < files.Count; i++)
            {
                using var src = Load(files[i]);
                using var img = Flatten(src);
                pages.Add((Encode(img, SKEncodedImageFormat.Jpeg, 90), img.Width, img.Height));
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
            var name = files.Count == 1 ? Path.GetFileNameWithoutExtension(files[0].TrimEnd(Path.DirectorySeparatorChar)) : "Archiv";
            var outPath = FreeName(OutDir(files[0]), name, ".zip");
            using var zip = ZipFile.Open(outPath, ZipArchiveMode.Create);
            for (int i = 0; i < files.Count; i++)
            {
                var f = files[i];
                if (Directory.Exists(f))
                {
                    var root = Path.GetDirectoryName(f.TrimEnd(Path.DirectorySeparatorChar)) ?? f;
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
            var dir = Directory.Exists(path) ? Path.GetDirectoryName(path.TrimEnd(Path.DirectorySeparatorChar)) : Path.GetDirectoryName(path);
            try
            {
                if (!string.IsNullOrEmpty(dir) && !dir.StartsWith(Shelf.Folder, StringComparison.Ordinal))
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
    }
}
