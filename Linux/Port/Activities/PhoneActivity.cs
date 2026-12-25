using System;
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
    /// „Aufs Handy“: QR-Code mit dem Link zur Freigabe im eigenen WLAN (PhoneShare). Handy-Kamera drauf, Datei laden.
    /// Klein: „Aufs Handy · 9:42“ (Restzeit). Endet nach 10 Minuten oder mit „Beenden“.
    /// </summary>
    public sealed partial class PhoneActivity : Activity
    {
        public const string Glyph = "\uE8EA";   // Handy
        public static readonly Color Tint = Color.FromRgb(48, 209, 88);

        readonly IslandWindow host;
        readonly PhoneShare share;
        TextBlock rest, smallRest, info;

        public PhoneActivity(IslandWindow h, PhoneShare s)
        {
            host = h;
            share = s;
            Id = "phone";
            Priority = 6;
        }

        public override double CompactWidth => 220;
        public override Size ExpandedSize => new Size(440, 236);

        string Left => share.Until > DateTime.Now ? (share.Until - DateTime.Now).ToString(@"m\:ss") : "0:00";

        public override Control BuildCompact()
        {
            smallRest = Ui.Text(Left, 13, Ui.Br(Tint), false, true);
            return Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Tint)), Ui.Text("Aufs Handy", 13, Ui.White)), null, smallRest, new Thickness(13, 0, 15, 0));
        }

        public override Control BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Tint));

        public override Control BuildExpanded()
        {
            var g = new Grid { Margin = new Thickness(18, 12, 22, 14) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var qr = new Border
            {
                Width = 196, Height = 196, CornerRadius = new CornerRadius(18), Background = Brushes.White, Padding = new Thickness(12),
                VerticalAlignment = VerticalAlignment.Center, Child = QrView(share.Url ?? "")
            };
            g.Children.Add(qr);

            var title = Ui.Text("Aufs Handy", 19, Ui.White);
            int n = share.Files.Count;
            string what = n == 1 ? System.IO.Path.GetFileName(share.Files[0]) : n + " Dateien";
            var file = Ui.Text(what, 13.5, Ui.White, false);
            file.TextTrimming = TextTrimming.CharacterEllipsis;
            var how = Ui.Text("Mit der Handy-Kamera scannen. Das Handy muss im selben WLAN sein.", 12, Ui.Dim, false);
            how.TextWrapping = TextWrapping.Wrap;
            rest = Ui.Text("", 12, Ui.Br(Tint), false);
            info = Ui.Text("", 12, Ui.Dim, false);
            var stop = Ui.Link("Beenden", () => host.StopPhoneShare(), 13);
            var col = Ui.VStack(5, title, file, how, rest, info, stop);
            col.Margin = new Thickness(18, 4, 0, 0);
            col.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(col, 1);
            g.Children.Add(col);
            Update();
            return g;
        }

        /// <summary>QR-Code als eine Fläche (schnell zu zeichnen, scharf in jeder Größe).</summary>
        public static Control QrView(string text)
        {
            bool[,] m;
            try { m = QrCode.Encode(text); }
            catch (Exception ex) { Program.Log(ex); return Ui.Text("Link zu lang", 12, Brushes.Black, false); }
            int size = m.GetLength(0);
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        if (m[y, x])
                        {
                            ctx.BeginFigure(new Point(x, y), true);
                            ctx.LineTo(new Point(x + 1, y));
                            ctx.LineTo(new Point(x + 1, y + 1));
                            ctx.LineTo(new Point(x, y + 1));
                            ctx.EndFigure(true);
                        }
            var path = new Path { Data = geo, Fill = Brushes.Black, Stretch = Stretch.Uniform, SnapsToDevicePixels = true };
            RenderOptions.SetEdgeMode(path, EdgeMode.Aliased);
            return path;
        }

        public override void Update()
        {
            if (smallRest != null) smallRest.Text = Left;
            if (rest != null) rest.Text = "Gilt noch " + Left + " Minuten";
            if (info != null) info.Text = share.Downloads == 0 ? "" : share.Downloads == 1 ? "1-mal geladen" : share.Downloads + "-mal geladen";
            if (!share.Running && !Finished) host.StopPhoneShare();
        }

        public override void OnRemoved() => share.Stop();
    }
}
