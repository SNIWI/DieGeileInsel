using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia.Media.Imaging;

namespace DynamicIsland
{
    /// <summary>Ein Eintrag der Ablage: Datei (Verweis auf das Original), Bild (Kopie im Ablage-Ordner) oder Text.</summary>
    public sealed class ShelfItem
    {
        public string Kind { get; set; }      // "file", "image", "text"
        public string Path { get; set; }
        public string Text { get; set; }
        public DateTime Added { get; set; }

        public bool IsFile => Kind == "file" || Kind == "image";
        public string Name => Kind == "text" ? (Text ?? "").Trim().Replace("\r", " ").Replace("\n", " ") : System.IO.Path.GetFileName(Path ?? "");
        public bool IsPicture => IsFile && Shelf.PictureExt.Contains(System.IO.Path.GetExtension(Path ?? "").ToLowerInvariant());
    }

    /// <summary>
    /// Ablage (Linux): wie unter Windows, aber ohne Ziehen zwischen Programmen – Avalonia kennt unter X11 kein XDND.
    /// Hinein über „Aus Zwischenablage“, „Datei wählen“ oder die API (/shelf), heraus über „Kopieren“ (Dateiliste
    /// bzw. Text in der Zwischenablage, danach im Dateimanager oder in der App einfügen).
    /// </summary>
    public static class Shelf
    {
        public const int Max = 40;
        public static readonly HashSet<string> PictureExt = new HashSet<string> { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tif", ".tiff" };

        static List<ShelfItem> items;
        public static event Action Changed;
        public static bool DraggingOut;

        public static string Folder => System.IO.Path.Combine(Program.DataDir, "ablage");
        static string FilePath => System.IO.Path.Combine(Program.DataDir, "ablage.json");

        public static IReadOnlyList<ShelfItem> Items
        {
            get
            {
                Load();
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

        public static int AddFiles(IEnumerable<string> paths)
        {
            Load();
            int n = 0;
            foreach (var p in paths.Where(p => !string.IsNullOrWhiteSpace(p)).Reverse())
            {
                items.RemoveAll(i => i.IsFile && i.Path == p);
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

        public static string AddImage(Bitmap img, string name = "Bild")
        {
            if (img == null) return null;
            try
            {
                Directory.CreateDirectory(Folder);
                string path = System.IO.Path.Combine(Folder, $"{name} {DateTime.Now:yyyy-MM-dd HHmmss}.png");
                img.Save(path);
                Push(new ShelfItem { Kind = "image", Path = path });
                Done();
                return path;
            }
            catch (Exception ex) { Program.Log(ex); return null; }
        }

        public static void SavePng(Bitmap img, string path) => img.Save(path);

        public static void Remove(ShelfItem it) => Drop(it, true);

        static void Drop(ShelfItem it, bool save)
        {
            Load();
            items.Remove(it);
            if (it.Kind == "image" && it.Path != null && it.Path.StartsWith(Folder, StringComparison.Ordinal))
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
            if (Clipboard.ContainsFileDropList())
            {
                var files = Clipboard.GetFileDropList();
                AddFiles(files);
                return files.Count == 1 ? System.IO.Path.GetFileName(files[0]) : files.Count + " Dateien";
            }
            if (Clipboard.ContainsImage()) return AddImage(Clipboard.GetImage()) != null ? "Bild" : null;
            if (Clipboard.ContainsText() && AddText(Clipboard.GetText())) return "Text";
            return null;
        }

        /// <summary>Einträge in die Zwischenablage legen: Dateien als Dateiliste, sonst der Text.</summary>
        public static void CopyToClipboard(IEnumerable<ShelfItem> sel)
        {
            var list = sel.ToList();
            var files = list.Where(i => i.IsFile).Select(i => i.Path).ToList();
            if (files.Count > 0) Clipboard.SetFileDropList(files);
            else Clipboard.SetText(string.Join(Environment.NewLine + Environment.NewLine, list.Select(i => i.Text)));
        }
    }
}
