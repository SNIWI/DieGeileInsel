using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Seite „Modi“: antippen schaltet einen Modus ein, „+“ legt einen eigenen an.</summary>
    public sealed partial class ModesActivity : Activity, IToolPage
    {
        public const string Glyph = FocusActivity.Glyph;
        public static readonly Color Tint = FocusActivity.Tint;
        readonly IslandWindow host;
        string shown;

        public ModesActivity(IslandWindow h) { host = h; Id = "modes"; Priority = 1; }

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(420, 240);
        public override FrameworkElement BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Tint)), Ui.Text("Modi", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));
        public override FrameworkElement BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Tint));

        string State => host.ActiveMode?.Key + "|" + string.Join("|", host.Settings.Modes.Select(m => m.Name + m.Icon + m.Color));

        public override FrameworkElement BuildExpanded()
        {
            shown = State;
            var modes = host.Settings.Modes;
            var root = new DockPanel { Margin = new Thickness(22, 10, 22, 10) };
            var now = host.ActiveMode;
            var head = Ui.PageHead("Modi", now != null ? now.Name + " ist an" : "Antippen zum Einschalten", ("\uE710", "Eigener Modus", modes.Count < ModeRules.Max ? host.NewMode : null));
            head.Margin = new Thickness(0, 0, 0, 6);
            DockPanel.SetDock(head, Dock.Top);
            root.Children.Add(head);
            var grid = new UniformGrid { Rows = 2 };
            grid.Columns = Math.Max(4, (modes.Count + 1) / 2);
            foreach (var mode in modes)
            {
                var m = mode;
                bool on = now == m;
                var name = Ui.Text(m.Name, modes.Count > 8 ? 11 : 12, Ui.White, on);
                name.HorizontalAlignment = HorizontalAlignment.Center;
                name.TextTrimming = TextTrimming.CharacterEllipsis;
                name.Margin = new Thickness(1, 4, 1, 0);
                var badge = ModeArt.Badge(m.Icon, ModeArt.Tone(m), 44, on);
                badge.HorizontalAlignment = HorizontalAlignment.Center;
                var cell = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                cell.Children.Add(badge);
                cell.Children.Add(name);
                var b = new Border { Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = cell, ToolTip = on ? "Läuft gerade" : "Durch kommt: " + ModeRules.Through(m) };
                b.MouseLeftButtonDown += (s, e) => e.Handled = true;
                b.MouseLeftButtonUp += (s, e) => { e.Handled = true; Pick(m); };
                grid.Children.Add(Ui.Pressable(b, 0.94));
            }
            root.Children.Add(grid);
            return root;
        }

        void Pick(IslandMode m)
        {
            if (host.ActiveMode != m) host.StartMode(m.Key);
            host.ShowModes();
        }

        public override void Update()
        {
            if (shown != null && shown != State && host.IsShown(this)) host.Rebuild(this);
        }
    }
}
