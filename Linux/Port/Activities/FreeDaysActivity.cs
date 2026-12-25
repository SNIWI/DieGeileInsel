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
    /// <summary>Seite „Freie Tage“: Feiertage (grün), Schulferien (blau) und mögliche Brückentage (orange) der nächsten zwölf Monate.</summary>
    public sealed partial class FreeDaysActivity : Activity, IToolPage
    {
        public const string Glyph = "\uE80F";
        public static readonly Color Tint = Ui.Green;
        readonly IslandWindow host;
        string shown;

        public FreeDaysActivity(IslandWindow h) { host = h; Id = "freedays"; Priority = 1; }

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(420, 240);
        public override Control BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Tint)), Ui.Text("Freie Tage", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));
        public override Control BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Tint));

        public override Control BuildExpanded()
        {
            shown = host.FreeState;
            var root = new DockPanel { Margin = Ui.PageMargin };
            string land = host.FreeLand;
            var head = Ui.PageHead(land == "" ? "Freie Tage" : "Freie Tage · " + FreeDays.LandName(land), null, ("\uE713", "Bundesland und Ferien", () => host.OpenSetup("free")));
            DockPanel.SetDock(head, Dock.Top);
            root.Children.Add(head);
            if (land == "")
            {
                root.Children.Add(Ui.EmptyState(Glyph, "Wähle zuerst dein Bundesland", "Auswählen", () => host.OpenSetup("free")));
                return root;
            }
            var rows = new StackPanel();
            foreach (var e in host.FreeList) rows.Children.Add(Row(e, host.FreeToday));
            var list = new StackPanel();
            list.Children.Add(Ui.Group(rows, new Thickness(4)));
            if (host.Settings.FreeSchool && host.School.Failed(land))
            {
                var t = Ui.Text("Die Schulferien ließen sich gerade nicht laden.", 11.5, Ui.Dim, false);
                t.Margin = new Thickness(6, 6, 0, 0);
                list.Children.Insert(0, t);
                t.Margin = new Thickness(6, 0, 0, 6);
            }
            root.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false });
            return root;
        }

        static Control Row(FreeEntry e, DateTime today)
        {
            var g = new Grid { MinHeight = 32, Margin = new Thickness(9, 0, 9, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(19) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var dot = Ui.Dot(e.Kind == FreeKind.Holiday ? Ui.Green : e.Kind == FreeKind.School ? Ui.Blue : Ui.Orange, 8);
            dot.HorizontalAlignment = HorizontalAlignment.Left;
            dot.VerticalAlignment = VerticalAlignment.Center;
            var t = Ui.Text("", 12.5, Ui.White, false, true);
            t.Inlines.Clear();
            t.Inlines.Add(new Run(e.Name) { FontWeight = FontWeight.SemiBold });
            if (e.Note != "") t.Inlines.Add(new Run("  " + e.Note) { Foreground = Ui.Dim });
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.VerticalAlignment = VerticalAlignment.Center;
            int d = (e.From - today).Days;
            string when = d <= 0 ? (e.To > e.From ? "läuft" : "heute") : d == 1 ? "morgen" : d <= 14 ? "in " + d + " Tagen" : null;
            var at = Ui.Text(FreeDays.DateText(e) + (when == null ? "" : " · " + when), 11.5, Ui.Dim, false, true);
            at.Margin = new Thickness(8, 0, 0, 0);
            at.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(t, 1); Grid.SetColumn(at, 2);
            g.Children.Add(dot); g.Children.Add(t); g.Children.Add(at);
            return g;
        }

        public override void Update()
        {
            if (host.IsShown(this) && host.FreeState != shown) host.Rebuild(this);
        }
    }

    /// <summary>Grüner Ring am Tag vor einem freien Tag; beim Drüberfahren steht „Morgen frei“ daneben.</summary>
    public sealed partial class FreeRingActivity : Activity
    {
        readonly IslandWindow host;
        public readonly FreeNews News;

        public FreeRingActivity(IslandWindow h, FreeNews news) { host = h; News = news; Id = "free-ring"; Priority = 0; }

        public override bool CanExpand => false;
        public override bool PreferBubble => true;
        public override double CompactWidth => 230;
        public override double BubbleHoverWidth => News.Title.Length > 12 ? 180 : 130;

        public override Control BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(FreeDaysActivity.Glyph, 14, Ui.Br(FreeDaysActivity.Tint)), Ui.Text(News.Title, 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override Control BuildMinimal()
        {
            var ring = new TimerRing(28, 2.6, FreeDaysActivity.Tint);
            ring.Set(1, false);
            var icon = Ui.Glyph(FreeDaysActivity.Glyph, 11, Ui.Br(FreeDaysActivity.Tint));
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.VerticalAlignment = VerticalAlignment.Center;
            ring.Children.Add(icon);
            return ring;
        }

        public override Control BuildBubbleHover()
        {
            var row = Ui.HStack(7, BuildMinimal(), Ui.Text(News.Title, 12.5, Ui.White, true, true));
            row.Margin = new Thickness(4, 0, 0, 0);
            return row;
        }

        public override bool OnTap() { host.ShowFreeDays(); return true; }
    }
}
