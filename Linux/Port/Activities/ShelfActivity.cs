using System;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
namespace DynamicIsland
{
    /// <summary>
    /// Seite „Ablage“ (Linux): geparkte Dateien, Bilder und Texte als Kacheln. Antippen = öffnen (Text: kopieren),
    /// Kopieren-Knopf = in die Zwischenablage (im Dateimanager einfügen), × = entfernen.
    /// Hinein: „Aus Zwischenablage“, „Datei wählen“ oder die API – Ziehen zwischen Programmen kennt Avalonia unter X11 nicht.
    /// </summary>
    public sealed partial class ShelfActivity : Activity
    {
        public const string Glyph = "";   // Paket
        public static readonly Color Tint = Color.FromRgb(0x5E, 0x5C, 0xE6);   // Indigo
        readonly IslandWindow host;

        public Control ObsidianZone => null;

        public ShelfActivity(IslandWindow h)
        {
            host = h;
            Id = "shelf";
            Priority = 1;
        }

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(440, 252);

        public override Control BuildCompact()
        {
            int n = Shelf.Items.Count;
            return Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Tint)), Ui.Text("Ablage", 13, Ui.White)), null,
                           n > 0 ? Ui.Text(n.ToString(), 13, Ui.Dim, false) : null, new Thickness(13, 0, 15, 0));
        }

        public override Control BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Tint));

        public void BeginDrop(bool obsidian) { }
        public void EndDrop() { }

        public override Control BuildExpanded()
        {
            var items = Shelf.Items;
            var root = new Grid { Margin = Ui.PageMargin };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            root.Children.Add(Ui.PageHead("Ablage", items.Count == 0 ? null : items.Count == 1 ? "1 Eintrag" : items.Count + " Einträge",
                ("", "Aus Zwischenablage einfügen", (Action)FromClipboard),
                ("", "Datei wählen …", (Action)PickFiles),
                ("", "Alle kopieren", items.Count > 0 ? () => Copy(Shelf.Items.ToArray()) : (Action)null),
                ("", "Alles entfernen", items.Count > 0 ? () => { Shelf.Clear(); host.Rebuild(this); } : (Action)null)));

            Control body = items.Count == 0 ? Empty() : Tiles();
            Grid.SetRow(body, 1);
            root.Children.Add(body);
            return root;
        }

        void FromClipboard()
        {
            var what = Shelf.AddFromClipboard();
            if (what == null) host.Alert("shelf-empty", 2, g => { g.Glyph = ""; g.Accent = Ui.Gray; g.LeftText = "Zwischenablage ist leer"; g.CompactW = 250; });
            host.Rebuild(this);
        }

        void PickFiles()
        {
            var dlg = new OpenFileDialog { Title = "In die Ablage legen", Multiselect = true };
            if (dlg.ShowDialog() == true) Shelf.AddFiles(dlg.FileNames);
            host.Rebuild(this);
        }

        void Copy(ShelfItem[] sel)
        {
            host.IgnoreClipboardBriefly();
            Shelf.CopyToClipboard(sel);
            host.Alert("shelf-copy", 1.8, g =>
            {
                g.Glyph = ""; g.Accent = Tint;
                g.LeftText = sel.All(i => i.Kind == "text") ? "Text kopiert" : sel.Length == 1 ? "Kopiert – im Dateimanager einfügen" : sel.Length + " Einträge kopiert";
                g.CompactW = 320;
            });
        }

        Control Empty()
        {
            var sp = Ui.VStack(6,
                Ui.Glyph(Glyph, 30, Ui.Br(Tint)),
                Ui.Text("Dateien, Bilder oder Text ablegen", 13.5, Ui.White, false),
                Ui.Text("oben: aus der Zwischenablage oder Datei wählen", 12, Ui.Dim, false));
            foreach (Control c in sp.Children) c.HorizontalAlignment = HorizontalAlignment.Center;
            sp.VerticalAlignment = VerticalAlignment.Center;
            return new Border { CornerRadius = new CornerRadius(16), Background = Ui.Br(Colors.White, 14), Child = sp };
        }

        Control Tiles()
        {
            var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
            foreach (var it in Shelf.Items) wrap.Children.Add(Tile(it));
            var sv = new ScrollViewer { Content = wrap };
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            return sv;
        }

        Control Tile(ShelfItem it)
        {
            const double W = 86, Pic = 52;
            Control pic;
            if (it.IsPicture)
            {
                var src = Thumb(it.Path, 160);
                pic = src != null
                    ? new Border { Width = Pic + 10, Height = Pic, CornerRadius = new CornerRadius(8), ClipToBounds = true,
                                   Background = new ImageBrush(src) { Stretch = Stretch.UniformToFill } }
                    : (Control)Ui.Glyph("", 30, Ui.Dim);
            }
            else if (it.IsFile)
            {
                var ico = Native.FileIcon(it.Path);
                pic = ico != null ? new Image { Source = ico, Width = 40, Height = 40 } : (Control)Ui.Glyph("", 30, Ui.Dim);
            }
            else
            {
                var t = it.Name.Length > 60 ? it.Name.Substring(0, 60) + "…" : it.Name;
                var tb = Ui.Text(t, 10.5, Ui.White, false);
                tb.TextWrapping = TextWrapping.Wrap;
                tb.TextTrimming = TextTrimming.CharacterEllipsis;
                pic = new Border { Width = Pic + 10, Height = Pic, CornerRadius = new CornerRadius(8), Background = Ui.Br(Colors.White, 26),
                                   Padding = new Thickness(6, 4, 6, 4), Child = tb };
            }
            pic.HorizontalAlignment = HorizontalAlignment.Center;
            var picBox = new Grid { Height = Pic };
            picBox.Children.Add(pic);

            var name = Ui.Text(it.Kind == "text" ? "Text" : it.Name, 11, Ui.Dim, false);
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.MaxWidth = W - 8;
            name.Margin = new Thickness(0, 5, 0, 0);

            var x = Ui.RoundButton("", 8, () => { Shelf.Remove(it); host.Rebuild(this); }, 18, Ui.Br(Color.FromRgb(0x48, 0x48, 0x4A)), Ui.White);
            x.HorizontalAlignment = HorizontalAlignment.Right;
            x.VerticalAlignment = VerticalAlignment.Top;
            x.Margin = new Thickness(0, -4, 2, 0);
            x.Opacity = 0;
            x.SetValue(ToolTip.TipProperty, "Entfernen");
            var cp = Ui.RoundButton("", 8, () => Copy(new[] { it }), 18, Ui.Br(Color.FromRgb(0x48, 0x48, 0x4A)), Ui.White);
            cp.HorizontalAlignment = HorizontalAlignment.Left;
            cp.VerticalAlignment = VerticalAlignment.Top;
            cp.Margin = new Thickness(2, -4, 0, 0);
            cp.Opacity = 0;
            cp.SetValue(ToolTip.TipProperty, "Kopieren");

            var inner = new Grid();
            inner.Children.Add(Ui.VStack(0, picBox, name));
            inner.Children.Add(x);
            inner.Children.Add(cp);
            var tile = new Border
            {
                Width = W, Height = 86, CornerRadius = new CornerRadius(12), Padding = new Thickness(4, 6, 4, 4),
                Margin = new Thickness(0, 0, 6, 6), Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand), Child = inner
            };
            tile.SetValue(ToolTip.TipProperty, it.Kind == "text" ? (it.Text.Length > 300 ? it.Text.Substring(0, 300) + "…" : it.Text) : it.Path);
            tile.PointerEntered += (o, e) => { tile.Background = Ui.Br(Colors.White, 22); x.Opacity = 1; cp.Opacity = 1; };
            tile.PointerExited += (o, e) => { tile.Background = Brushes.Transparent; x.Opacity = 0; cp.Opacity = 0; };
            WpfEvents.LeftDown(tile, (o, e) => e.Handled = true);
            WpfEvents.LeftUp(tile, (o, e) => { e.Handled = true; Open(it); });
            return tile;
        }

        void Open(ShelfItem it)
        {
            if (it.Kind == "text") { Copy(new[] { it }); return; }
            host.OpenFile(it.Path);
        }

        /// <summary>Kleines Vorschaubild.</summary>
        public static Bitmap Thumb(string path, int width)
        {
            try
            {
                using var fs = System.IO.File.OpenRead(path);
                return Bitmap.DecodeToWidth(fs, width);
            }
            catch { return null; }
        }
    }
}
