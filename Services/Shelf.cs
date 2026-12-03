using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Media.Imaging;

namespace DynamicIsland
{
    /// <summary>Ein Eintrag der Ablage: Datei (Verweis auf das Original), Bild (Kopie im Ablage-Ordner) oder Text.</summary>
    public sealed class ShelfItem
    {
        public string Kind { get; set; }      // "file", "image", "text"
        public string Path { get; set; }      // Datei bzw. gespeichertes Bild
        public string Text { get; set; }      // nur bei "text"
        public DateTime Added { get; set; }

        public bool IsFile => Kind == "file" || Kind == "image";
        public string Name => Kind == "text" ? (Text ?? "").Trim().Replace("\r", " ").Replace("\n", " ") : System.IO.Path.GetFileName(Path ?? "");
        public bool IsPicture => IsFile && Shelf.PictureExt.Contains(System.IO.Path.GetExtension(Path ?? "").ToLowerInvariant());
    }

    /// <summary>
    /// Ablage: Dateien, Bilder und Text auf die Island ziehen, dort parken und später wieder herausziehen.
    /// Dateien bleiben, wo sie sind (nur ein Verweis), gezogene Bilder und Screenshots landen als PNG in „ablage“
    /// im Datenordner. Die Liste übersteht einen Neustart (ablage.json).
    /// </summary>
    public static class Shelf
    {
        public const int Max = 40;
        public static readonly HashSet<string> PictureExt = new HashSet<string> { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tif", ".tiff" };

        static List<ShelfItem> items;
        public static event Action Changed;

        /// <summary>true, solange ein Eintrag aus der Island herausgezogen wird (eigener Drop wird dann ignoriert).</summary>
        public static bool DraggingOut;

        public static string Folder => System.IO.Path.Combine(Program.DataDir, "ablage");
        static string FilePath => System.IO.Path.Combine(Program.DataDir, "ablage.json");

        public static IReadOnlyList<ShelfItem> Items
        {
            get
            {
                Load();
                // verschobene oder gelöschte Originale stillschweigend entfernen
                if (items.RemoveAll(i => i.IsFile && !File.Exists(i.Path) && !Directory.Exists(i.Path)) > 0) Save();
                return items;
            }
        }

        static void Load()
        {
            if (items != null) return;
            try
            {
                items = File.Exists(FilePath)
                    ? JsonSerializer.Deserialize<List<ShelfItem>>(File.ReadAllText(FilePath)) ?? new List<ShelfItem>()
                    : new List<ShelfItem>();
            }
            catch (Exception ex) { Program.Log(ex); items = new List<ShelfItem>(); }
        }

        static void Save()
        {
            try
            {
                Directory.CreateDirectory(Program.DataDir);
                File.WriteAllText(FilePath, JsonSerializer.Serialize(items));
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        static void Push(ShelfItem it)
        {
            Load();
            it.Added = DateTime.Now;
            items.Insert(0, it);
            while (items.Count > Max) Drop(items[items.Count - 1], false);
        }

        static void Done() { Save(); Changed?.Invoke(); }

        /// <summary>Dateien oder Ordner ablegen (nur Verweise). Gibt die Zahl der neuen Einträge zurück.</summary>
        public static int AddFiles(IEnumerable<string> paths)
        {
            Load();
            int n = 0;
            foreach (var p in paths.Where(p => !string.IsNullOrWhiteSpace(p)).Reverse())
            {
                items.RemoveAll(i => i.IsFile && string.Equals(i.Path, p, StringComparison.OrdinalIgnoreCase));
                Push(new ShelfItem { Kind = "file", Path = p });
                n++;
            }
            if (n > 0) Done();
            return n;
        }

        public static bool AddText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            Load();
            items.RemoveAll(i => i.Kind == "text" && i.Text == text);
            Push(new ShelfItem { Kind = "text", Text = text });
            Done();
            return true;
        }

        /// <summary>Bild als PNG in den Ablage-Ordner speichern und ablegen.</summary>
        public static string AddImage(BitmapSource img, string name = "Bild")
        {
            if (img == null) return null;
            try
            {
                Directory.CreateDirectory(Folder);
                string path = System.IO.Path.Combine(Folder, $"{name} {DateTime.Now:yyyy-MM-dd HHmmss}.png");
                SavePng(img, path);
                Push(new ShelfItem { Kind = "image", Path = path });
                Done();
                return path;
            }
            catch (Exception ex) { Program.Log(ex); return null; }
        }

        public static void SavePng(BitmapSource img, string path)
        {
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(img));
            using var fs = File.Create(path);
            enc.Save(fs);
        }

        public static void Remove(ShelfItem it) { Drop(it, true); }

        static void Drop(ShelfItem it, bool save)
        {
            Load();
            items.Remove(it);
            // eigene Kopien (Bilder im Ablage-Ordner) mit aufräumen, Originale nie anfassen
            if (it.Kind == "image" && it.Path != null && it.Path.StartsWith(Folder, StringComparison.OrdinalIgnoreCase))
                try { File.Delete(it.Path); } catch { }
            if (save) Done();
        }

        public static void Clear()
        {
            Load();
            foreach (var it in items.ToList()) Drop(it, false);
            Done();
        }

        /// <summary>Was gerade in der Zwischenablage liegt, ablegen: Dateien, sonst Bild, sonst Text.</summary>
        public static string AddFromClipboard()
        {
            try
            {
                if (Clipboard.ContainsFileDropList())
                {
                    var files = Clipboard.GetFileDropList().Cast<string>().ToArray();
                    AddFiles(files);
                    return files.Length == 1 ? System.IO.Path.GetFileName(files[0]) : files.Length + " Dateien";
                }
                if (Clipboard.ContainsImage()) return AddImage(Clipboard.GetImage()) != null ? "Bild" : null;
                if (Clipboard.ContainsText() && AddText(Clipboard.GetText())) return "Text";
            }
            catch (Exception ex) { Program.Log(ex); }
            return null;
        }

        /// <summary>Daten zum Herausziehen: Dateien als Dateiliste, Text als Text (beides, wenn gemischt).</summary>
        public static DataObject DataFor(IEnumerable<ShelfItem> sel)
        {
            var list = sel.ToList();
            var d = new DataObject();
            var files = new StringCollection();
            foreach (var f in list.Where(i => i.IsFile)) files.Add(f.Path);
            if (files.Count > 0) d.SetFileDropList(files);
            var texts = list.Where(i => i.Kind == "text").Select(i => i.Text).ToList();
            if (texts.Count > 0) d.SetText(string.Join(Environment.NewLine + Environment.NewLine, texts));
            else if (files.Count == 1) d.SetText(files[0]);
            return d;
        }

        /// <summary>Gezogene Daten ablegen: Dateien, sonst ein Bild, sonst Text. Gibt eine kurze Beschreibung zurück (null = nichts).</summary>
        public static string AddData(IDataObject d)
        {
            try
            {
                if (d.GetDataPresent(DataFormats.FileDrop) && d.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
                {
                    AddFiles(files);
                    return files.Length == 1 ? System.IO.Path.GetFileName(files[0]) : files.Length + " Dateien";
                }
                if (d.GetDataPresent(DataFormats.Bitmap) && d.GetData(DataFormats.Bitmap) is BitmapSource bmp)
                    return AddImage(bmp) != null ? "Bild" : null;
                string t = d.GetDataPresent(DataFormats.UnicodeText) ? d.GetData(DataFormats.UnicodeText) as string
                         : d.GetDataPresent(DataFormats.Text) ? d.GetData(DataFormats.Text) as string : null;
                if (AddText(t)) return Uri.TryCreate(t.Trim(), UriKind.Absolute, out _) ? "Link" : "Text";
            }
            catch (Exception ex) { Program.Log(ex); }
            return null;
        }

        public static bool CanTake(IDataObject d)
        {
            try
            {
                return d.GetDataPresent(DataFormats.FileDrop) || d.GetDataPresent(DataFormats.Bitmap)
                    || d.GetDataPresent(DataFormats.UnicodeText) || d.GetDataPresent(DataFormats.Text);
            }
            catch { return false; }
        }
    }
}
