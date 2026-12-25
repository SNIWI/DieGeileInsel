using System;
using System.Collections.Generic;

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
    /// Seite „System“: sechs Kacheln mit Wert und kleinem Verlauf (90 s) – CPU, Arbeitsspeicher, GPU,
    /// Datenträger, Netzwerk und Laufzeit. Ohne Adminrechte, keine Temperaturen.
    /// </summary>
    public sealed partial class SystemActivity : Activity
    {
        public const string Glyph = "";   // Diagramm
        public static readonly Color Tint = Ui.Teal;
        readonly IslandWindow host;
        readonly List<Tile> tiles = new List<Tile>();
        DateTime lastDraw;

        sealed class Tile
        {
            public string Key;
            public TextBlock Value, Detail;
            public Spark Spark, Spark2;
        }

        public SystemActivity(IslandWindow h)
        {
            host = h;
            Id = "system";
            Priority = 1;
        }

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(460, 250);

        public override Control BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Tint)), Ui.Text("System", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override Control BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Tint));

        public override Control BuildExpanded()
        {
            host.SysMon.WantDetails();
            tiles.Clear();
            var root = new Grid { Margin = new Thickness(22, 8, 22, 12) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var head = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var title = Ui.Text("System", 19, Ui.White);
            title.VerticalAlignment = VerticalAlignment.Center;
            head.Children.Add(title);
            var gear = Ui.CircleButton("", () => host.OpenSetup("system"), 30);
            gear.SetValue(ToolTip.TipProperty, "Systemmonitor einstellen");
            var tm = Ui.CircleButton("", () => IslandWindow.Open(TaskManager), 30);
            tm.SetValue(ToolTip.TipProperty, TaskManagerName);
            var btns = Ui.HStack(8, tm, gear);
            Grid.SetColumn(btns, 1);
            head.Children.Add(btns);
            root.Children.Add(head);

            var grid = new UniformGrid3();
            Grid.SetRow(grid.Panel, 1);
            grid.Add(MakeTile("cpu", "CPU", Ui.Blue));
            grid.Add(MakeTile("ram", "Arbeitsspeicher", Ui.Purple));
            grid.Add(MakeTile("gpu", "GPU", Ui.Green));
            grid.Add(MakeTile("disk", "Datenträger", Ui.Orange));
            grid.Add(MakeTile("net", "Netzwerk", Ui.Teal, Ui.Pink));
            grid.Add(MakeTile("up", "Laufzeit", Ui.Gray, null, false));
            root.Children.Add(grid.Panel);
            lastDraw = DateTime.MinValue;
            Update();
            return root;
        }

#if MACOS
        const string TaskManager = "/System/Applications/Utilities/Activity Monitor.app", TaskManagerName = "Aktivitätsanzeige öffnen";
#elif LINUX
        const string TaskManager = "gnome-system-monitor", TaskManagerName = "Systemmonitor öffnen";
#else
        const string TaskManager = "taskmgr.exe", TaskManagerName = "Task-Manager öffnen";
#endif

        Control MakeTile(string key, string label, Color col, Color? col2 = null, bool spark = true)
        {
            var t = new Tile { Key = key };
            t.Value = Ui.Text("–", 19, Ui.White, true, true);
            t.Value.FontWeight = FontWeight.SemiBold;
            t.Detail = Ui.Text("", 10.5, Ui.Dim, false);
            t.Detail.TextTrimming = TextTrimming.CharacterEllipsis;
            var top = Ui.HStack(5, Ui.Dot(col, 6), Ui.Text(label, 11, Ui.Dim, false));
            var texts = Ui.VStack(0, top, t.Value, t.Detail);
            texts.Margin = new Thickness(10, 7, 10, 7);
            // Verlauf als ruhige Fläche unten in der Kachel, Text liegt darüber
            var layer = new Grid();
            if (spark)
            {
                var sparks = new Grid { VerticalAlignment = VerticalAlignment.Bottom, Height = 30, Margin = new Thickness(0, 0, 0, 4), Opacity = 0.85, IsHitTestVisible = false };
                t.Spark = new Spark(col);
                sparks.Children.Add(t.Spark);
                if (col2.HasValue) { t.Spark2 = new Spark(col2.Value); sparks.Children.Add(t.Spark2); }
                layer.Children.Add(sparks);
            }
            layer.Children.Add(texts);
            tiles.Add(t);
            var card = new Border
            {
                CornerRadius = new CornerRadius(14), Background = Ui.Br(Colors.White, 14),
                Margin = new Thickness(3), Child = layer,
            };
            card.ClipToBounds = true;   // Avalonia schneidet an den runden Ecken ab
            return card;
        }

        public override void Update()
        {
            if (tiles.Count == 0 || (DateTime.Now - lastDraw).TotalMilliseconds < 900) return;
            lastDraw = DateTime.Now;
            var m = host.SysMon;
            m.WantDetails();
            foreach (var t in tiles)
            {
                switch (t.Key)
                {
                    case "cpu":
                        t.Value.Text = Pct(m.Cpu);
                        t.Detail.Text = Environment.ProcessorCount + " Threads";
                        t.Spark.Set(m.Snapshot(m.CpuHist), 1);
                        Warn(t, m.Cpu);
                        break;
                    case "ram":
                        t.Value.Text = Pct(m.Ram);
                        t.Detail.Text = m.RamTotalGb > 0 ? $"{m.RamUsedGb:0.0} von {m.RamTotalGb:0} GB" : "";
                        t.Spark.Set(m.Snapshot(m.RamHist), 1);
                        Warn(t, m.Ram);
                        break;
                    case "gpu":
                        t.Value.Text = m.Gpu is double g ? Pct(g) : "–";
                        t.Detail.Text = m.Gpu == null ? (m.DetailsRunning ? "nicht messbar" : "") : "3D-Last";
                        t.Spark.Set(m.Snapshot(m.GpuHist), 1);
                        break;
                    case "disk":
                        t.Value.Text = m.Disk is double d ? Pct(d) : "–";
                        t.Detail.Text = m.Disk == null ? (m.DetailsRunning ? "nicht messbar" : "") : SystemMonitor.Rate(m.DiskBytes);
                        t.Spark.Set(m.Snapshot(m.DiskHist), 1);
                        break;
                    case "net":
                        t.Value.Text = "↓ " + SystemMonitor.Rate(m.Down);
                        t.Value.FontSize = 15.5;
                        t.Detail.Text = "↑ " + SystemMonitor.Rate(m.Up) + " gesendet";
                        var down = m.Snapshot(m.DownHist); var up = m.Snapshot(m.UpHist);
                        double max = 64 * 1024;   // mindestens 64 KB/s als Skala, sonst wirkt Rauschen riesig
                        foreach (var v in down) max = Math.Max(max, v);
                        foreach (var v in up) max = Math.Max(max, v);
                        t.Spark.Set(down, max);
                        t.Spark2?.Set(up, max);
                        break;
                    case "up":
                        var span = TimeSpan.FromMilliseconds(Environment.TickCount64);
                        t.Value.Text = span.TotalDays >= 1 ? $"{(int)span.TotalDays} T {span.Hours} h" : $"{span.Hours} h {span.Minutes:00} min";
                        t.Detail.Text = "seit " + (DateTime.Now - span).ToString("ddd HH:mm");
                        break;
                }
            }
        }

        static string Pct(double v) => Math.Round(Math.Max(0, v) * 100) + " %";

        static void Warn(Tile t, double v) => Ui.SetFg(t.Value, v >= 0.9 ? Ui.Red : v >= 0.75 ? Ui.Orange : Ui.WhiteC);

        /// <summary>3 × 2 Kacheln gleich groß.</summary>
        sealed class UniformGrid3
        {
            public readonly Grid Panel = new Grid();
            int n;
            public UniformGrid3()
            {
                for (int i = 0; i < 3; i++) Panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                for (int i = 0; i < 2; i++) Panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            }
            public void Add(Control e) { Grid.SetColumn(e, n % 3); Grid.SetRow(e, n / 3); Panel.Children.Add(e); n++; }
        }
    }

    /// <summary>Kleiner Verlauf als Linie mit leichter Fläche darunter.</summary>
    public sealed class Spark : Grid
    {
        readonly Polyline line;
        readonly Polygon fill;

        public Spark(Color c)
        {
            line = new Polyline { Stroke = Ui.Br(c), StrokeThickness = 1.4, StrokeJoin = PenLineJoin.Round };
            fill = new Polygon { Fill = Gradient.Linear(Color.FromArgb(70, c.R, c.G, c.B), Color.FromArgb(0, c.R, c.G, c.B), 90) };
            Children.Add(fill);
            Children.Add(line);
            ClipToBounds = true;
        }

        public void Set(double[] values, double max)
        {
            double w = Bounds.Width, h = Bounds.Height;
            if (w <= 0 || h <= 0 || values == null) return;
            var pts = new Points();
            int n = SystemMonitor.HistoryLength;
            int offset = n - values.Length;   // rechts bündig: neuester Wert rechts
            for (int i = 0; i < values.Length; i++)
            {
                double x = (offset + i) * w / (n - 1);
                double y = h - 1 - Math.Max(0, Math.Min(1, values[i] / Math.Max(1e-9, max))) * (h - 2);
                pts.Add(new Point(x, y));
            }
            line.Points = pts;
            if (pts.Count > 1)
            {
                var fp = new Points(pts) { new Point(pts[pts.Count - 1].X, h), new Point(pts[0].X, h) };
                fill.Points = fp;
            }
            else fill.Points = new Points();   // ohne Punkte (null) stürzt Avalonia beim Messen ab
        }
    }
}
