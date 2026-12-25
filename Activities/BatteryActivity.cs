using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>
    /// Seite „Akku“: Stand mit Rest- bzw. Ladezeit, Akku-Zustand (Kapazität, Ladezyklen),
    /// Verlauf der letzten 12 Stunden als Balken wie beim iPhone und Umschalter für den Energiemodus.
    /// </summary>
    public sealed partial class BatteryActivity : Activity
    {
        public const string Glyph = "";
        readonly IslandWindow host;
        TextBlock pctText, stateText, healthText, cyclesText, capText, saverText;
        Bar bar;
        Grid chart;
        readonly List<(string Key, Border Chip, TextBlock Label)> modeChips = new();
        int shownSamples = -1;
        DateTime lastSlow;

        public BatteryActivity(IslandWindow h)
        {
            host = h;
            Id = "battery";
            Priority = 1;
        }

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(420, 250);

        public override FrameworkElement BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Ui.Green)), Ui.Text("Akku", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override FrameworkElement BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Ui.Green));

        public override FrameworkElement BuildExpanded()
        {
            modeChips.Clear();
            shownSamples = -1;
            _ = host.Power.RefreshReportAsync();   // Zustand höchstens alle 6 h neu lesen

            var root = new Grid { Margin = new Thickness(24, 10, 24, 12) };
            for (int i = 0; i < 4; i++) root.RowDefinitions.Add(new RowDefinition { Height = i == 2 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });

            // Kopf: Titel + Einstellungen
            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var title = Ui.Text("Akku", 19, Ui.White);
            title.VerticalAlignment = VerticalAlignment.Center;
            var gear = Ui.CircleButton("", () => host.OpenSetup("power"), 30);
            gear.ToolTip = "Akku & Energie einstellen";
            Grid.SetColumn(gear, 1);
            head.Children.Add(title); head.Children.Add(gear);
            root.Children.Add(head);

            if (!host.HasBattery)
            {
                var msg = Ui.Text("Kein Akku – der PC läuft am Netz.", 14, Ui.Dim, false);
                msg.HorizontalAlignment = HorizontalAlignment.Center;
                msg.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetRow(msg, 2);
                root.Children.Add(msg);
                root.Children.Add(ModesRow(3));
                Update();
                return root;
            }

            // Stand links, Zustand rechts
            var top = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pctText = Ui.Text("", 28, Ui.White, false, true);
            pctText.FontWeight = FontWeights.Light;
            stateText = Ui.Text("", 12.5, Ui.Dim, false);
            bar = new Bar(5, Ui.Br(Ui.Green)) { Margin = new Thickness(0, 6, 18, 0) };
            top.Children.Add(Ui.VStack(0, pctText, stateText, bar));

            healthText = Ui.Text("", 13.5, Ui.White);
            cyclesText = Ui.Text("", 11.5, Ui.Dim, false);
            capText = Ui.Text("", 11.5, Ui.Dim, false);
            var healthCard = new Border
            {
                CornerRadius = new CornerRadius(14), Background = Ui.Br(Colors.White, 14), Padding = new Thickness(12, 8, 14, 8),
                VerticalAlignment = VerticalAlignment.Center, MinWidth = 140,
                Child = Ui.VStack(1, healthText, cyclesText, capText),
                ToolTip = "Kapazität jetzt im Vergleich zu neu (aus dem Akkubericht von Windows)"
            };
            Grid.SetColumn(healthCard, 1);
            top.Children.Add(healthCard);
            Grid.SetRow(top, 1);
            root.Children.Add(top);

            // Verlauf: 24 Balken à 30 min
            chart = new Grid { Margin = new Thickness(0, 8, 0, 4), Height = 52 };
            Grid.SetRow(chart, 2);
            root.Children.Add(chart);

            root.Children.Add(ModesRow(3));
            Update();
            return root;
        }

        /// <summary>Unten: Energiemodus als drei Kapseln, rechts der Energiesparmodus.</summary>
        FrameworkElement ModesRow(int row)
        {
            var g = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var chips = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var (key, name, glyph) in PowerInfo.Modes)
            {
                var k = key;
                var label = Ui.Text(name, 11.5, Ui.White, false);
                var chip = new Border
                {
                    CornerRadius = new CornerRadius(13), Padding = new Thickness(10, 5, 11, 5), Margin = new Thickness(0, 0, 6, 0),
                    Cursor = Cursors.Hand, Child = Ui.HStack(5, Ui.Glyph(glyph, 11, Ui.White), label)
                };
                chip.MouseLeftButtonDown += (o, e) => e.Handled = true;
                chip.MouseLeftButtonUp += (o, e) => { e.Handled = true; host.SetPowerMode(k); lastSlow = DateTime.MinValue; Update(); };
                chips.Children.Add(chip);
                modeChips.Add((k, chip, label));
            }
            saverText = Ui.Text("", 11.5, Ui.Br(Ui.Yellow), false);
            saverText.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(saverText, 1);
            g.Children.Add(chips); g.Children.Add(saverText);
            Grid.SetRow(g, row);
            return g;
        }

        public override void Update()
        {
            var p = host.Power;
            if (pctText != null && host.HasBattery)
            {
                int pct = Math.Max(0, host.BatteryPct);
                pctText.Text = pct + " %";
                stateText.Text = host.OnAc
                    ? (pct >= 100 ? "Voll geladen" : p.TimeToFull is TimeSpan f ? "Lädt · voll in " + PowerInfo.Duration(f) : "Lädt")
                    : (p.TimeLeft is TimeSpan l ? "Noch " + PowerInfo.Duration(l) : "Akkubetrieb");
                if (p.RateMw is int mw && Math.Abs(mw) >= 500) stateText.Text += $" · {Math.Abs(mw) / 1000.0:0.#} W";
                bar.Value = pct / 100.0;
                bar.Fill = Ui.Br(host.OnAc ? host.ChargeColor() : pct <= 20 ? Ui.Red : Ui.WhiteC);
                healthText.Text = p.Health is double hl ? $"Zustand {hl * 100:0} %" : "Zustand –";
                Ui.SetFg(healthText, p.Health is double h2 && h2 < 0.8 ? Ui.Orange : Ui.WhiteC);
                cyclesText.Text = p.CycleCount is int c ? $"{c} Ladezyklen" : "Ladezyklen unbekannt";
                capText.Text = p.FullMwh > 0 && p.DesignMwh > 0 ? $"{p.FullMwh / 1000.0:0.0} von {p.DesignMwh / 1000.0:0.0} Wh" : "";
                if (p.History.Count != shownSamples) DrawChart();
            }

            // langsame Werte (Energiemodus, Energiesparmodus) nur einmal pro Sekunde
            if ((DateTime.Now - lastSlow).TotalSeconds < 1) return;
            lastSlow = DateTime.Now;
            string mode = PowerInfo.PowerMode();
            foreach (var (key, chip, label) in modeChips)
            {
                bool on = key == mode;
                chip.Background = on ? Ui.Br(Ui.Blue) : Ui.Br(Colors.White, 22);
                label.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
                chip.Opacity = mode == null ? 0.45 : 1;
                chip.ToolTip = mode == null ? "Windows meldet keinen Energiemodus (eigener Energiesparplan?)" : "Energiemodus: " + PowerInfo.ModeName(key);
            }
            if (saverText != null) saverText.Text = PowerInfo.EnergySaverOn() ? "Energiesparen an" : "";
        }

        /// <summary>24 Balken für die letzten 12 Stunden (je 30 min): Höhe = Akkustand, grün = am Netz, rot = unter 20 %.</summary>
        void DrawChart()
        {
            if (chart == null) return;
            var hist = host.Power.History;
            shownSamples = hist.Count;
            chart.Children.Clear();
            chart.ColumnDefinitions.Clear();
            const int bars = 24;
            var now = DateTime.Now;
            var start = now.AddHours(-PowerInfo.HistoryHours);
            for (int i = 0; i < bars; i++)
            {
                chart.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var from = start.AddMinutes(i * 30); var to = from.AddMinutes(30);
                var slot = hist.Where(s => s.T >= from && s.T < to).ToList();
                var b = new Border { CornerRadius = new CornerRadius(2.5), Margin = new Thickness(1.5, 0, 1.5, 0), VerticalAlignment = VerticalAlignment.Bottom };
                if (slot.Count == 0)
                {
                    b.Height = 3;
                    b.Background = Ui.Br(Colors.White, 25);
                }
                else
                {
                    double avg = slot.Average(s => s.Pct);
                    b.Height = Math.Max(3, avg / 100.0 * 52);
                    b.Background = slot.Any(s => s.Ac) ? Ui.Br(host.ChargeColor()) : avg <= 20 ? Ui.Br(Ui.Red) : Ui.Br(Colors.White, 200);
                    b.ToolTip = $"{from:HH:mm}–{to:HH:mm}: {avg:0} %" + (slot.Any(s => s.Ac) ? " · am Netz" : "");
                }
                Grid.SetColumn(b, i);
                chart.Children.Add(b);
            }
            // Beschriftung: vor 12 h / jetzt
            var l = Ui.Text("vor 12 h", 9.5, Ui.Dim, false);
            l.VerticalAlignment = VerticalAlignment.Top; l.HorizontalAlignment = HorizontalAlignment.Left;
            Grid.SetColumnSpan(l, 6);
            var r = Ui.Text("jetzt", 9.5, Ui.Dim, false);
            r.VerticalAlignment = VerticalAlignment.Top; r.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(r, bars - 4); Grid.SetColumnSpan(r, 4);
            chart.Children.Add(l); chart.Children.Add(r);
        }
    }
}
