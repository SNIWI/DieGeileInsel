using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DynamicIsland
{
    /// <summary>
    /// Seite „Ablage“: geparkte Dateien, Bilder und Texte als Kacheln. Kachel herausziehen = in eine App oder
    /// einen Ordner legen, antippen = öffnen (Text: kopieren), × = entfernen. Beim Hineinziehen zeigt die Seite
    /// eine Ablagefläche, bei eingeschaltetem Obsidian daneben die Fläche „In Obsidian“.
    /// </summary>
    public sealed partial class ShelfActivity : Activity
    {
        public const string Glyph = "";   // Paket
        public static readonly Color Tint = Color.FromRgb(0x5E, 0x5C, 0xE6);   // Indigo
        readonly IslandWindow host;
        bool dropMode, dropObsidian;

        /// <summary>Fläche „In Obsidian“ während des Hineinziehens (sonst null).</summary>
        public FrameworkElement ObsidianZone { get; private set; }
        /// <summary>Werkzeug-Flächen beim Ziehen von Dateien: Teilen und Umwandeln (Werkzeuge.cs).</summary>
        public bool Tools;
        public bool Phone;   // Fläche „Aufs Handy“ (Extras.cs)
        public FrameworkElement ShareZone { get; private set; }
        public FrameworkElement ConvertZone { get; private set; }
        public FrameworkElement PhoneZone { get; private set; }

        public ShelfActivity(IslandWindow h)
        {
            host = h;
            Id = "shelf";
            Priority = 1;
        }

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(440, 252);

        public override FrameworkElement BuildCompact()
        {
            int n = Shelf.Items.Count;
            return Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Tint)), Ui.Text("Ablage", 13, Ui.White)), null,
                           n > 0 ? Ui.Text(n.ToString(), 13, Ui.Dim, false) : null, new Thickness(13, 0, 15, 0));
        }

        public override FrameworkElement BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Tint));

        /// <summary>Etwas wird auf die Island gezogen: Ablagefläche zeigen.</summary>
        public void BeginDrop(bool obsidian)
        {
            if (dropMode && dropObsidian == obsidian) return;
            dropMode = true;
            dropObsidian = obsidian;
            host.Rebuild(this);
        }

        public void EndDrop()
        {
            if (!dropMode) return;
            dropMode = false;
            ObsidianZone = null;
            ShareZone = ConvertZone = PhoneZone = null;
            host.Rebuild(this);
        }

        public override FrameworkElement BuildExpanded()
        {
            var items = Shelf.Items;
            var root = new Grid { Margin = Ui.PageMargin };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var head = Ui.PageHead("Ablage", items.Count == 0 ? null : items.Count == 1 ? "1 Eintrag" : items.Count + " Einträge",
                ("", "Aus Zwischenablage einfügen", AusZwischenablage),
                ("", "Ordner der Ablage öffnen", OeffneOrdner),
                ("", "Alles entfernen", items.Count > 0 ? Leere : (Action)null));
            if (items.Count > 1 && !dropMode)
            {
                // „Alle“ zum Herausziehen links neben den Knöpfen
                var all = DragHandle(() => Shelf.DataFor(Shelf.Items));
                all.HorizontalAlignment = HorizontalAlignment.Right;
                all.Margin = new Thickness(0, 0, 130, 0);
                Grid.SetColumnSpan(all, 2);
                head.Children.Add(all);
            }
            root.Children.Add(head);

            FrameworkElement body = dropMode ? DropZones() : items.Count == 0 ? Empty() : Tiles();
            Grid.SetRow(body, 1);
            root.Children.Add(body);
            return root;
        }

        void AusZwischenablage()
        {
            if (Shelf.AddFromClipboard() == null)
                host.Alert("shelf-empty", 2, g => { g.Glyph = ""; g.Accent = Ui.Gray; g.LeftText = "Zwischenablage ist leer"; g.CompactW = 250; });
            host.Rebuild(this); host.LayoutNeu();
        }
        void OeffneOrdner() { System.IO.Directory.CreateDirectory(Shelf.Folder); host.OpenFile(Shelf.Folder); }
        void Leere() { Shelf.Clear(); host.Rebuild(this); host.LayoutNeu(); }

        FrameworkElement Empty()
        {
            var sp = Ui.VStack(6,
                Ui.Glyph(Glyph, 30, Ui.Br(Tint)),
                Ui.Text("Dateien, Bilder oder Text hierher ziehen", 13.5, Ui.White, false),
                Ui.Text("und später wieder herausziehen", 12, Ui.Dim, false));
            foreach (FrameworkElement c in sp.Children) c.HorizontalAlignment = HorizontalAlignment.Center;
            sp.VerticalAlignment = VerticalAlignment.Center;
            return new Border { CornerRadius = new CornerRadius(16), Background = Ui.Br(Colors.White, 14), Child = sp };
        }

        FrameworkElement DropZones()
        {
            int count = 1 + (dropObsidian ? 1 : 0) + (Tools ? 2 : 0) + (Phone ? 1 : 0);
            bool small = count > 2 || Phone;
            Border Zone(string glyph, string text, Color c) => new Border
            {
                CornerRadius = new CornerRadius(small ? 14 : 16),
                Background = Ui.Br(c, 40),
                BorderBrush = Ui.Br(c, 200),
                BorderThickness = new Thickness(1.5),
                Margin = small ? new Thickness(3) : new Thickness(0),
                Child = Center(Ui.VStack(small ? 4 : 6, Ui.Glyph(glyph, small ? 20 : 28, Ui.Br(c)), Ui.Text(text, small ? 12.5 : 13.5, Ui.White)))
            };
            ShareZone = ConvertZone = PhoneZone = null;
            if (small)
            {
                // drei oder vier Flächen: Ablage · (Obsidian) · Teilen · Umwandeln
                var zones = new List<Border> { Zone(Glyph, "Ablage", Tint) };
                ObsidianZone = null;
                if (dropObsidian) { var o = Zone("", "In Obsidian", Obsidian.Purple); ObsidianZone = o; zones.Add(o); }
                if (Tools)
                {
                    var sh = Zone("", "In der Nähe teilen", Ui.Green); ShareZone = sh; zones.Add(sh);
                    var cv = Zone(ConvertActivity.Glyph, "Umwandeln", ConvertActivity.Tint); ConvertZone = cv; zones.Add(cv);
                }
                if (Phone) { var ph = Zone(PhoneActivity.Glyph, "Aufs Handy", PhoneActivity.Tint); PhoneZone = ph; zones.Add(ph); }
                int cols = zones.Count <= 2 ? zones.Count : zones.Count == 4 ? 2 : 3;
                var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = cols, Rows = (zones.Count + cols - 1) / cols, Margin = new Thickness(-3) };
                foreach (var z in zones) grid.Children.Add(z);
                return grid;
            }
            var main = Zone(Glyph, "Loslassen = in die Ablage", Tint);
            if (!dropObsidian) { ObsidianZone = null; return main; }
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var obs = Zone("", "In Obsidian", Obsidian.Purple);
            Grid.SetColumn(obs, 2);
            g.Children.Add(main);
            g.Children.Add(obs);
            ObsidianZone = obs;
            return g;
        }

        static FrameworkElement Center(StackPanel sp)
        {
            foreach (FrameworkElement c in sp.Children) c.HorizontalAlignment = HorizontalAlignment.Center;
            sp.VerticalAlignment = VerticalAlignment.Center;
            sp.HorizontalAlignment = HorizontalAlignment.Center;
            return sp;
        }

        FrameworkElement Tiles()
        {
            var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
            foreach (var it in Shelf.Items) wrap.Children.Add(Tile(it));
            return new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = wrap
            };
        }

        FrameworkElement Tile(ShelfItem it)
        {
            const double W = 86, Pic = 52;
            FrameworkElement pic;
            if (it.IsPicture)
            {
                var src = Thumb(it.Path, 160);
                pic = src != null
                    ? new Border { Width = Pic + 10, Height = Pic, CornerRadius = new CornerRadius(8), ClipToBounds = true,
                                   Background = new ImageBrush(src) { Stretch = Stretch.UniformToFill } }
                    : (FrameworkElement)Ui.Glyph("", 30, Ui.Dim);
            }
            else if (it.IsFile)
            {
                var ico = Native.FileIcon(it.Path);
                pic = ico != null ? new Image { Source = ico, Width = 40, Height = 40 } : (FrameworkElement)Ui.Glyph("", 30, Ui.Dim);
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
            x.Visibility = Visibility.Hidden;
            x.ToolTip = "Entfernen";

            var inner = new Grid();
            inner.Children.Add(Ui.VStack(0, picBox, name));
            inner.Children.Add(x);
            var tile = new Border
            {
                Width = W, Height = 86, CornerRadius = new CornerRadius(12), Padding = new Thickness(4, 6, 4, 4),
                Margin = new Thickness(0, 0, 6, 6), Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = inner,
                ToolTip = it.Kind == "text" ? (it.Text.Length > 300 ? it.Text.Substring(0, 300) + "…" : it.Text) : it.Path
            };
            tile.MouseEnter += (o, e) => { tile.Background = Ui.Br(Colors.White, 22); x.Visibility = Visibility.Visible; };
            tile.MouseLeave += (o, e) => { tile.Background = Brushes.Transparent; x.Visibility = Visibility.Hidden; };
            HookDrag(tile, () => Shelf.DataFor(new[] { it }), () => Open(it));
            return tile;
        }

        void Open(ShelfItem it)
        {
            if (it.Kind == "text")
            {
                host.CopyText(it.Text);
                host.Alert("shelf-copy", 1.6, g => { g.Glyph = ""; g.Accent = Tint; g.LeftText = "Text kopiert"; g.CompactW = 200; });
                return;
            }
            host.OpenFile(it.Path);
        }

        /// <summary>Runder Griff „alle herausziehen“.</summary>
        Border DragHandle(Func<DataObject> data)
        {
            var b = Ui.CircleButton("", () => { }, 32);
            b.ToolTip = "Alle herausziehen";
            HookDrag(b, data, null);
            return b;
        }

        /// <summary>Ziehen startet ein echtes Drag &amp; Drop nach draußen; kurzes Antippen ruft tap auf.</summary>
        static void HookDrag(FrameworkElement el, Func<DataObject> data, Action tap)
        {
            Point? start = null;
            el.PreviewMouseLeftButtonDown += (o, e) => { start = e.GetPosition(el); e.Handled = true; el.CaptureMouse(); };
            el.PreviewMouseMove += (o, e) =>
            {
                if (start == null || e.LeftButton != MouseButtonState.Pressed) return;
                var p = e.GetPosition(el);
                if (Math.Abs(p.X - start.Value.X) < 6 && Math.Abs(p.Y - start.Value.Y) < 6) return;
                start = null;
                el.ReleaseMouseCapture();
                Shelf.DraggingOut = true;
                try { DragDrop.DoDragDrop(el, data(), DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link); }
                catch (Exception ex) { Program.Log(ex); }
                finally { Shelf.DraggingOut = false; }
            };
            el.PreviewMouseLeftButtonUp += (o, e) =>
            {
                bool wasTap = start != null;
                start = null;
                el.ReleaseMouseCapture();
                e.Handled = true;
                if (wasTap) tap?.Invoke();
            };
        }

        /// <summary>Kleines Vorschaubild, ohne die Datei zu sperren.</summary>
        public static BitmapSource Thumb(string path, int width)
        {
            try
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                bi.DecodePixelWidth = width;
                bi.UriSource = new Uri(path);
                bi.EndInit();
                bi.Freeze();
                return bi;
            }
            catch { return null; }
        }
    }
}
