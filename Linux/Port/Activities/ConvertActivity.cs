using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
namespace DynamicIsland
{
    /// <summary>
    /// „Umwandeln“: gezogene Dateien in JPG / PNG / PDF / ZIP oder kleiner. Format antippen → Fortschritt →
    /// Ergebnis neben der Originaldatei und in der Ablage. Zählt zur Ablage-Seite.
    /// </summary>
    public sealed partial class ConvertActivity : Activity, IToolPage
    {
        public const string Glyph = "";   // Umwandeln
        public static readonly Color Tint = Ui.Orange;

        readonly IslandWindow host;
        List<string> files = new List<string>();
        string busyTarget;
        public bool IsBusy => busyTarget != null;
        double progress;
        List<string> results;
        string error;
        Bar bar;
        TextBlock status;

        public ConvertActivity(IslandWindow h)
        {
            host = h;
            Id = "convert";
            Priority = 1;
        }

        public void SetFiles(IEnumerable<string> paths)
        {
            files = paths.Where(p => File.Exists(p) || Directory.Exists(p)).Take(40).ToList();
            busyTarget = null;
            results = null;
            error = null;
            progress = 0;
        }

        public override double CompactWidth => 220;
        public override Size ExpandedSize => new Size(420, 240);

        public override Control BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Tint)), Ui.Text(busyTarget != null ? "Wandelt um …" : "Umwandeln", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override Control BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Tint));

        public override Control BuildExpanded()
        {
            var root = new StackPanel { Margin = Ui.PageMargin };
            root.Children.Add(Ui.PageHead("Umwandeln", files.Count == 1 ? null : files.Count + " Dateien",
                (PhoneActivity.Glyph, "Aufs Handy", files.Count > 0 && host.Settings.PhoneShare ? () => host.ShowPhoneShare(files) : (Action)null),   // statt Windows-Teilen
                ("", "Schließen", () => host.ShowShelf())));

            // Datei(en): Vorschau + Name + Größe
            var first = files.FirstOrDefault();
            if (first != null)
            {
                Control pic = Preview(first);
                var name = Ui.Text(files.Count == 1 ? System.IO.Path.GetFileName(first.TrimEnd('\\', '/')) : System.IO.Path.GetFileName(first.TrimEnd('\\', '/')) + " + " + (files.Count - 1) + " weitere", 13.5, Ui.White);
                name.TextTrimming = TextTrimming.CharacterEllipsis;
                var info = Ui.Text(Info(), 11.5, Ui.Dim, false);
                var texts = Ui.VStack(2, name, info);
                texts.Margin = new Thickness(10, 0, 0, 0);
                texts.VerticalAlignment = VerticalAlignment.Center;
                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                Grid.SetColumn(texts, 1);
                row.Children.Add(pic);
                row.Children.Add(texts);
                root.Children.Add(row);
            }

            // Ziele
            var lbl = Ui.Text(results != null ? "Fertig" : "Umwandeln in", 11.5, Ui.Dim, false);
            lbl.Margin = new Thickness(0, 12, 0, 6);
            root.Children.Add(lbl);
            if (results != null)
            {
                foreach (var r in results.Take(2))
                {
                    var rr = r;
                    var l = Ui.Link("✓  " + System.IO.Path.GetFileName(r), () => host.ShowInFolder(rr), 13);
                    l.Foreground = Ui.Br(Ui.Green);
                    root.Children.Add(l);
                }
                if (results.Count > 2) root.Children.Add(Ui.Text("+ " + (results.Count - 2) + " weitere", 12, Ui.Dim, false));
            }
            else
            {
                var chips = new WrapPanel();
                foreach (var t in FileTools.Targets(files)) chips.Children.Add(Chip(t));
                root.Children.Add(chips);
            }

            var wc = host.WaitColors("work");
            bar = new Bar(4, wc != null ? Schemes.Gradient(wc) : Ui.Br(Tint)) { Margin = new Thickness(0, 12, 0, 0), IsVisible = busyTarget != null };
            status = Ui.Text(error ?? "", 11.5, error != null ? Ui.Br(Ui.Red) : Ui.Dim, false);
            status.Margin = new Thickness(0, 6, 0, 0);
            root.Children.Add(bar);
            root.Children.Add(status);
            Update();
            return root;
        }

        string Info()
        {
            try
            {
                long size = files.Where(File.Exists).Sum(f => new FileInfo(f).Length);
                return files.All(FileTools.IsImage) ? (files.Count == 1 ? "Bild · " : "Bilder · ") + DownloadWatcher.FormatSize(size) : DownloadWatcher.FormatSize(size);
            }
            catch { return ""; }
        }

        static Control Preview(string path)
        {
            if (FileTools.IsImage(path))
            {
                try
                {
                    Bitmap bi;
                    using (var fs = System.IO.File.OpenRead(path)) bi = Bitmap.DecodeToWidth(fs, 80);
                    return new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(8), Background = new ImageBrush(bi) { Stretch = Stretch.UniformToFill } };
                }
                catch { }
            }
            var icon = Native.FileIcon(path);
            return icon != null ? new Image { Source = icon, Width = 32, Height = 32, Margin = new Thickness(4) } : (Control)Ui.Glyph("", 26, Ui.Dim);
        }

        Border Chip(string target)
        {
            var b = new Border
            {
                CornerRadius = new CornerRadius(11),
                Background = busyTarget == target ? Ui.Br(Colors.White) : Ui.Card,
                Padding = new Thickness(12, 5, 12, 5),
                Margin = new Thickness(0, 0, 7, 7),
                Cursor = new Cursor(StandardCursorType.Hand),
                Child = Ui.Text(FileTools.Label(target), 12.5, busyTarget == target ? Brushes.Black : Ui.White, false)
            };
            WpfEvents.LeftDown(b, (s, e) => e.Handled = true);
            WpfEvents.LeftUp(b, (s, e) => { e.Handled = true; Start(target); });
            return b;
        }

        public void Run(string target) => Start(target);

        async void Start(string target)
        {
            if (busyTarget != null || files.Count == 0) return;
            busyTarget = target;
            progress = 0;
            error = null;
            host.Rebuild(this);
            try
            {
                results = await FileTools.RunAsync(files, target, p => Dispatcher.UIThread.Post(() => progress = p));
                Shelf.AddFiles(results);
                host.Alert("convert-done", 3, g =>
                {
                    g.Glyph = Glyph;
                    g.Accent = Tint;
                    g.LeftText = "Umgewandelt";
                    g.RightText = results.Count == 1 ? System.IO.Path.GetFileName(results[0]) : results.Count + " Dateien";
                    g.CompactW = 320;
                    var first = results[0];
                    g.TapAction = () => { host.ShowInFolder(first); return true; };
                });
            }
            catch (Exception ex)
            {
                Program.Log(ex);
                error = "Ging nicht: " + ex.Message;
            }
            busyTarget = null;
            host.Rebuild(this);
        }

        public override void Update()
        {
            if (bar != null) bar.Value = progress;
            if (status != null && busyTarget != null) status.Text = FileTools.Label(busyTarget) + " · " + Math.Round(progress * 100) + " %";
        }
    }
}
