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
    /// <summary>Kopie eines Hinweises für Verlauf und Schlummern (die Hinweise selbst werden wiederverwendet).</summary>
    public sealed class HintCopy
    {
        public DateTime At;
        public string Id, Category, Title, Sub, Glyph;
        public FontFamily GlyphFont;
        public Color Accent;
        public Func<double, Control> Icon;
        public Func<bool> Tap;
        public List<ActionButton> Buttons;
        public DateTime? EventAt;
        public WeakReference Source;
    }

    /// <summary>Ein Hinweis, der noch einmal gezeigt wird (nach dem Schlummern oder aus dem Verlauf).</summary>
    public sealed class HintAgainActivity : GenericActivity
    {
        public HintCopy Copy;
        /// <summary>Der geschlummerte Hinweis, aus dessen Ring er kommt.</summary>
        public SnoozedHint From;
        /// <summary>Selbst angetippt: kommt dann auch im Fokus.</summary>
        public bool Asked;
    }

    /// <summary>Seite „Hinweise“: oben, was noch schlummert, darunter der Verlauf von heute (nur im Arbeitsspeicher).</summary>
    public sealed partial class HintsActivity : Activity, IToolPage
    {
        public const string Glyph = "\uEA8F";
        public static readonly Color Tint = Ui.Orange;
        readonly IslandWindow host;
        string shown;

        public HintsActivity(IslandWindow h) { host = h; Id = "hints"; Priority = 1; }

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(420, 240);
        public override Control BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Tint)), Ui.Text("Hinweise", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));
        public override Control BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Tint));

        public override Control BuildExpanded()
        {
            shown = host.HintsState;
            var later = host.SnoozedList;
            var log = host.HintList;
            var root = new DockPanel { Margin = Ui.PageMargin };
            var head = Ui.PageHead("Hinweise", later.Count > 0 ? later.Count + (later.Count == 1 ? " kommt" : " kommen") + " später wieder" : null,
                log.Count == 0 ? Array.Empty<(string, string, Action)>() : new (string, string, Action)[] { ("\uE74D", "Verlauf leeren", host.ClearHints) });
            DockPanel.SetDock(head, Dock.Top);
            root.Children.Add(head);
            if (later.Count == 0 && log.Count == 0)
            {
                bool on = host.Settings.HintLog;
                root.Children.Add(Ui.EmptyState(Glyph, on ? "Heute noch keine Hinweise" : "Der Verlauf ist ausgeschaltet", on ? null : "Einschalten", () => host.SetHintLog(true)));
                return root;
            }
            var list = new StackPanel();
            if (later.Count > 0)
            {
                var rows = new StackPanel();
                foreach (var h in later)
                {
                    var item = h;
                    var away = Ui.RoundButton("\uE711", 9, () => host.DropSnoozed(item), 24);
                    away.SetValue(ToolTip.TipProperty, "Nicht mehr erinnern");
                    rows.Children.Add(Row(host.CopyOf(h), Snooze.DueText(h.Due, DateTime.Now), away, () => host.WakeSnoozed(item)));
                }
                list.Children.Add(Label("Geschlummert"));
                list.Children.Add(Ui.Group(rows, new Thickness(4)));
            }
            if (log.Count > 0)
            {
                var rows = new StackPanel();
                foreach (var c in log) { var copy = c; rows.Children.Add(Row(c, c.At.ToString("HH:mm"), null, () => host.ShowHintAgain(copy))); }
                if (later.Count > 0) list.Children.Add(Label("Heute"));
                list.Children.Add(Ui.Group(rows, new Thickness(4)));
            }
            root.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false });
            return root;
        }

        static TextBlock Label(string text)
        {
            var t = Ui.Text(text, 11.5, Ui.Dim, true);
            t.Margin = new Thickness(6, 4, 0, 4);
            return t;
        }

        static Control Row(HintCopy c, string time, Control extra, Action tap)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Control icon = null;
            try { icon = c.Icon?.Invoke(17); } catch (Exception ex) { Program.Log(ex); }
            icon ??= Ui.Glyph(c.Glyph, 13, Ui.Br(c.Accent), c.GlyphFont);
            icon.HorizontalAlignment = HorizontalAlignment.Left;
            icon.VerticalAlignment = VerticalAlignment.Center;
            var t = Ui.Text("", 12.5, Ui.White, false, true);
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Inlines.Clear();
            t.Inlines.Add(new Run(c.Title) { FontWeight = FontWeight.SemiBold });
            if (!string.IsNullOrWhiteSpace(c.Sub)) t.Inlines.Add(new Run("  " + c.Sub) { Foreground = Ui.Dim });
            var at = Ui.Text(time, 11.5, Ui.Dim, false, true);
            at.Margin = new Thickness(8, 0, 2, 0);
            at.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(t, 1); Grid.SetColumn(at, 2);
            g.Children.Add(icon); g.Children.Add(t); g.Children.Add(at);
            if (extra != null) { extra.Margin = new Thickness(6, 0, 0, 0); Grid.SetColumn(extra, 3); g.Children.Add(extra); }
            var b = new Border { Child = g, MinHeight = 32, Padding = new Thickness(7, 3, 7, 3), CornerRadius = new CornerRadius(10), Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand), [ToolTip.TipProperty] = "Noch einmal zeigen" };
            b.PointerEntered += (s, e) => b.Background = Ui.Br(Colors.White, 18);
            b.PointerExited += (s, e) => b.Background = Brushes.Transparent;
            WpfEvents.LeftDown(b, (s, e) => e.Handled = true);
            Ui.Pressable(b, 0.98);
            WpfEvents.LeftUp(b, (s, e) => { e.Handled = true; tap(); });
            return b;
        }

        public override void Update()
        {
            if (host.IsShown(this) && host.HintsState != shown) host.Rebuild(this);
        }
    }

    /// <summary>Kleiner Ring in den letzten zehn Minuten, bevor ein geschlummerter Hinweis wiederkommt.</summary>
    public sealed partial class SnoozeRingActivity : Activity
    {
        readonly IslandWindow host;
        public readonly SnoozedHint Hint;
        int shown = -1;

        public SnoozeRingActivity(IslandWindow h, SnoozedHint hint) { host = h; Hint = hint; Id = "snooze-ring|" + hint.Id; Priority = 0; }

        int Minutes => Math.Max(1, (int)Math.Ceiling((Hint.Due - DateTime.Now).TotalMinutes));
        public override bool CanExpand => false;
        public override bool PreferBubble => true;
        public override double CompactWidth => 230;
        public override double BubbleHoverWidth => 200;

        public override Control BuildCompact()
        {
            shown = Minutes;
            var name = Ui.Text(Ui.OneLine(Hint.Title), 13, Ui.White);
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            name.MaxWidth = 130;
            return Ui.Row3(Ui.HStack(7, Ui.Glyph("\uE708", 14, Ui.Br(HintsActivity.Tint)), name), null, Ui.Text(shown + " Min", 13, Ui.Br(HintsActivity.Tint), false, true), new Thickness(13, 0, 15, 0));
        }

        public override Control BuildMinimal()
        {
            shown = Minutes;
            var ring = new TimerRing(28, 2.6, HintsActivity.Tint);
            ring.Set(Math.Min(1, shown / (double)Snooze.RingMinutes), false);
            var num = Ui.Text(shown.ToString(), 11, Ui.White, true, true);
            num.HorizontalAlignment = HorizontalAlignment.Center;
            num.VerticalAlignment = VerticalAlignment.Center;
            ring.Children.Add(num);
            return ring;
        }

        public override Control BuildBubbleHover()
        {
            var ring = BuildMinimal();
            var name = Ui.Text(Ui.OneLine(Hint.Title), 12.5, Ui.White, true, true);
            name.MaxWidth = 95;
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            var row = Ui.HStack(7, ring, name, Ui.Text(shown + " Min", 12.5, Ui.Br(HintsActivity.Tint), true, true));
            row.Margin = new Thickness(4, 0, 0, 0);
            return row;
        }

        public override void Update() { if (Minutes != shown) host.Rebuild(this); }
        public override bool OnTap() { host.WakeSnoozed(Hint); return true; }
    }
}
