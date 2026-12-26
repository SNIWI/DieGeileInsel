using System;
using System.Collections.Generic;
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
    /// <summary>Zurückgehaltener Hinweis während Fokus.</summary>
    public sealed class FocusMissed
    {
        public DateTime At;
        public string Category, Title, Subtitle;
        public Activity Source;
    }

    /// <summary>
    /// Fokus-Sitzung als Live-Aktivität: Mond-Symbol, Ring mit der Restzeit (oder ohne Ende: die vergangene Zeit),
    /// Zähler der zurückgehaltenen Hinweise. Groß: Dauer wählen (25/50/90/∞), +5 min, Beenden.
    /// </summary>
    public sealed partial class FocusActivity : Activity
    {
        public const string Glyph = "";   // Mond
        public static readonly Color Tint = Color.FromRgb(0x7D, 0x7A, 0xFF);   // Indigo
        readonly IslandWindow host;
        public DateTime Started = DateTime.Now;
        /// <summary>null = ohne Ende.</summary>
        public DateTime? Ends;
        TimeSpan total;
        TimerRing cRing, mRing, eRing;
        TextBlock cTime, eTime, eSub, eHeld;
        Control mText;
        readonly List<(int min, Border chip)> chips = new List<(int, Border)>();

        public FocusActivity(IslandWindow h, int minutes)
        {
            host = h;
            Id = "focus";
            Priority = 35;
            SetMinutes(minutes);
        }

        public void SetMinutes(int minutes)
        {
            Started = DateTime.Now;
            if (minutes > 0) { total = TimeSpan.FromMinutes(minutes); Ends = Started + total; }
            else { total = TimeSpan.Zero; Ends = null; }
            Refresh();
        }

        public TimeSpan Remaining => Ends.HasValue ? (Ends.Value - DateTime.Now < TimeSpan.Zero ? TimeSpan.Zero : Ends.Value - DateTime.Now) : TimeSpan.Zero;
        public TimeSpan Elapsed => DateTime.Now - Started;
        double Fraction => Ends.HasValue && total.TotalSeconds > 0 ? Math.Max(0, Math.Min(1, Remaining.TotalSeconds / total.TotalSeconds)) : 1;

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(420, 200);

        static TextBlock Digits(double size, IBrush b)
        {
            var t = Ui.Text("", size, b, true, true);
            t.FontFamily = Ui.TextFont;
            Typography.SetNumeralAlignment(t, NumeralAlignment.Tabular);
            return t;
        }

        public override Control BuildCompact()
        {
            cRing = new TimerRing(20, 2.6, Tint) { VerticalAlignment = VerticalAlignment.Center };
            var moon = Ui.Glyph(Glyph, 9.5, Ui.Br(Tint));
            moon.HorizontalAlignment = HorizontalAlignment.Center; moon.VerticalAlignment = VerticalAlignment.Center;
            cRing.Children.Add(moon);
            var label = Ui.Text("Fokus", 12.5, Ui.Dim, false, true);
            label.Margin = new Thickness(8, 0, 0, 0);
            label.VerticalAlignment = VerticalAlignment.Center;
            cTime = Digits(15, Ui.Br(Tint));
            var g = Ui.Row3(Ui.HStack(0, cRing, label), null, cTime, new Thickness(10, 0, 15, 0));
            Refresh();
            return g;
        }

        public override Control BuildMinimal()
        {
            mRing = new TimerRing(28, 2.6, Tint);
            mText = Ui.Glyph(Glyph, 12, Ui.Br(Tint));
            mText.HorizontalAlignment = HorizontalAlignment.Center;
            mText.VerticalAlignment = VerticalAlignment.Center;
            mRing.Children.Add(mText);
            Refresh();
            return mRing;
        }

        public override Control BuildExpanded()
        {
            chips.Clear();
            eRing = new TimerRing(124, 7, Tint) { VerticalAlignment = VerticalAlignment.Center };
            eTime = Digits(27, Ui.White);
            eTime.HorizontalAlignment = HorizontalAlignment.Center;
            eTime.VerticalAlignment = VerticalAlignment.Center;
            eRing.Children.Add(eTime);

            var icon = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = Ui.Br(Tint, 55), Child = Ui.Glyph(Glyph, 14, Ui.Br(Tint)) };
            icon.Child.HorizontalAlignment = HorizontalAlignment.Center;
            icon.Child.VerticalAlignment = VerticalAlignment.Center;
            var title = Ui.Text("Fokus", 18, Ui.White, true, true);
            title.Margin = new Thickness(10, 0, 0, 0);
            title.VerticalAlignment = VerticalAlignment.Center;
            eSub = Ui.Text("", 12.5, Ui.Dim, false);
            eSub.Margin = new Thickness(0, 6, 0, 0);
            eHeld = Ui.Text("", 12, Ui.Br(Tint), false);
            eHeld.Margin = new Thickness(0, 2, 0, 0);

            var chipRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            foreach (var min in new[] { 25, 50, 90, 0 })
            {
                int m = min;
                var b = new Border
                {
                    CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 0), Cursor = new Cursor(StandardCursorType.Hand),
                    Child = Ui.Text(m == 0 ? "∞" : m + " min", 11.5, Ui.White, false),
                    [ToolTip.TipProperty] = m == 0 ? "Ohne Ende – bis du Fokus beendest" : $"Fokus für {m} Minuten (ab jetzt)",
                };
                WpfEvents.LeftDown(b, (s, e) => e.Handled = true);
                WpfEvents.LeftUp(b, (s, e) => { e.Handled = true; Pick(m); });
                chipRow.Children.Add(Ui.Pressable(b, 0.94));
                chips.Add((m, b));
            }
            var plus5 = Ui.RoundButton("+5", 12, AddFive, 36, Ui.Faint, Ui.White, Ui.TextFont);
            plus5.SetValue(ToolTip.TipProperty, "5 Minuten mehr");
            var stop = Ui.RoundButton("", 13, () => host.StopFocus(true), 36, Ui.Br(Ui.Red, 60), Ui.Br(Ui.Red));
            stop.SetValue(ToolTip.TipProperty, "Fokus beenden");
            var btns = Ui.HStack(10, plus5, stop);
            btns.Margin = new Thickness(0, 10, 0, 0);

            var right = Ui.VStack(0, Ui.HStack(0, icon, title), eSub, eHeld, chipRow, btns);
            right.VerticalAlignment = VerticalAlignment.Center;
            right.Margin = new Thickness(22, 0, 0, 0);
            var g = new Grid { Margin = new Thickness(24, 10, 20, 10) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(right, 1);
            g.Children.Add(eRing);
            g.Children.Add(right);
            Refresh();
            return g;
        }

        void Pick(int minutes) { host.Settings.FocusMinutes = minutes; host.Settings.Save(); SetMinutes(minutes); }
        void AddFive() { if (Ends.HasValue) { Ends = Ends.Value.AddMinutes(5); total += TimeSpan.FromMinutes(5); Refresh(); } }

        public override void Update()
        {
            if (Ends.HasValue && DateTime.Now >= Ends.Value && !Finished)
            {
                host.StopFocus(true);
                return;
            }
            Refresh();
        }

        void Refresh()
        {
            double f = Fraction;
            string txt = Ends.HasValue ? Ui.Fmt(Remaining + TimeSpan.FromMilliseconds(999)) : Ui.Fmt(Elapsed);
            if (cTime != null) cTime.Text = txt;
            if (eTime != null) eTime.Text = txt;
            cRing?.Set(f, false); mRing?.Set(f, false); eRing?.Set(f, false);
            if (eSub != null) eSub.Text = Ends.HasValue ? "Endet um " + Ends.Value.ToString("HH:mm") + " Uhr" : "Ohne Ende · seit " + Started.ToString("HH:mm");
            if (eHeld != null)
            {
                int n = host.FocusMissedCount;
                eHeld.Text = n == 0 ? "Noch nichts zurückgehalten" : n == 1 ? "1 Hinweis wartet" : n + " Hinweise warten";
            }
            int cur = Ends.HasValue ? (int)Math.Round(total.TotalMinutes) : 0;
            foreach (var (m, chip) in chips)
                chip.Background = m == cur ? Ui.Br(Tint) : Ui.Br(Colors.White, 22);
        }
    }

    /// <summary>Nach dem Fokus: Liste der zurückgehaltenen Hinweise; antippen führt die ursprüngliche Aktion aus.</summary>
    public sealed partial class FocusSummaryActivity : Activity
    {
        readonly IslandWindow host;
        readonly List<FocusMissed> items;
        readonly TimeSpan duration;

        public FocusSummaryActivity(IslandWindow h, List<FocusMissed> missed, TimeSpan dur)
        {
            host = h; items = missed; duration = dur;
            Id = "focus-summary";
            Priority = 2;
        }

        public override double CompactWidth => 220;
        public override Size ExpandedSize => new Size(420, Math.Min(250, 96 + 30 * Math.Max(1, Math.Min(5, items.Count))));

        public override Control BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(FocusActivity.Glyph, 14, Ui.Br(FocusActivity.Tint)), Ui.Text("Während Fokus", 13, Ui.White)), null,
                    Ui.Text(items.Count.ToString(), 13, Ui.Br(FocusActivity.Tint), true, true), new Thickness(13, 0, 15, 0));

        public override Control BuildMinimal() => Ui.Glyph(FocusActivity.Glyph, 14, Ui.Br(FocusActivity.Tint));

        public override Control BuildExpanded()
        {
            var root = new StackPanel { Margin = new Thickness(22, 12, 22, 12) };
            root.Children.Add(Ui.PageHead("Während Fokus", $"{(int)Math.Max(1, duration.TotalMinutes)} min · {Summary(items)}",
                ("", "Liste leeren", Clear)));
            if (items.Count == 0) root.Children.Add(Ui.EmptyState("", "Nichts verpasst"));
            foreach (var m in items.OrderByDescending(x => x.At).Take(5))
            {
                var g = new Grid { Margin = new Thickness(0, 1, 0, 1) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var icon = Ui.Glyph(CatGlyph(m.Category), 12, Ui.Br(CatColor(m.Category)));
                icon.Width = 18; icon.VerticalAlignment = VerticalAlignment.Center;
                var t = Ui.Text(m.Title + (string.IsNullOrEmpty(m.Subtitle) ? "" : " · " + m.Subtitle), 12.5, Ui.White, false);
                t.TextTrimming = TextTrimming.CharacterEllipsis;
                t.VerticalAlignment = VerticalAlignment.Center;
                var time = Ui.Text(m.At.ToString("HH:mm"), 11.5, Ui.Dim, false, true);
                time.Margin = new Thickness(8, 0, 0, 0);
                time.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(t, 1); Grid.SetColumn(time, 2);
                g.Children.Add(icon); g.Children.Add(t); g.Children.Add(time);
                var b = new Border { Child = g, Padding = new Thickness(4, 4, 4, 4), CornerRadius = new CornerRadius(8), Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand) };
                b.PointerEntered += (s, e) => b.Background = Ui.Br(Colors.White, 18);
                b.PointerExited += (s, e) => b.Background = Brushes.Transparent;
                WpfEvents.LeftDown(b, (s, e) => e.Handled = true);
                var item = m;
                WpfEvents.LeftUp(b, (s, e) =>
                {
                    e.Handled = true;
                    Open(item);
                });
                root.Children.Add(b);
            }
            if (items.Count > 5) root.Children.Add(Ui.Text($"+ {items.Count - 5} ältere", 11.5, Ui.Dim, false));
            return root;
        }

        void Clear() { items.Clear(); Finished = true; host.Relayout(); }
        void Open(FocusMissed item)
        {
            try { if (item.Source != null && item.Source.OnTap()) return; } catch (Exception ex) { Program.Log(ex); }
            host.ReplayMissed(item);
        }

        /// <summary>„4 Nachrichten, 1 Download“.</summary>
        public static string Summary(List<FocusMissed> items)
        {
            if (items.Count == 0) return "nichts verpasst";
            var parts = items.GroupBy(i => i.Category).OrderByDescending(g => g.Count())
                             .Select(g => g.Count() + " " + CatName(g.Key, g.Count())).ToList();
            return string.Join(", ", parts);
        }

        static string CatName(string c, int n) => c switch
        {
            "message" => n == 1 ? "Nachricht" : "Nachrichten",
            "download" => n == 1 ? "Download" : "Downloads",
            "github" => "× GitHub",
            "claude" => "× Claude",
            "reminder" => n == 1 ? "Erinnerung" : "Erinnerungen",
            "device" => n == 1 ? "Gerät" : "Geräte",
            "copy" => "× Kopiert",
            _ => n == 1 ? "Hinweis" : "Hinweise",
        };

        public static string CatGlyph(string c) => c switch
        {
            "message" => "", "download" => "", "github" => "", "claude" => "",
            "reminder" => "", "device" => "", "copy" => "", _ => "",
        };

        public static Color CatColor(string c) => c switch
        {
            "message" => Ui.Blue, "download" => Ui.Green, "github" => Ui.WhiteC, "claude" => Logos.ClaudeOrange,
            "reminder" => Ui.Red, "device" => Ui.Purple, "copy" => Ui.Teal, _ => Ui.Gray,
        };
    }
}
