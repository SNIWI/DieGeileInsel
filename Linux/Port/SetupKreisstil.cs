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
using Avalonia.Automation;
namespace DynamicIsland
{
    /// <summary>Unterseite „Aussehen der Kreise“ von „Ringe &amp; Rangfolge“: Stil und Farben für alle Kreise und für einzelne.</summary>
    public partial class SetupWindow
    {
        bool ringSub;        // Unterseite offen
        string ringOne;      // dieser Kreis wird gerade einzeln angepasst
        double ringOffset;   // dorthin geht es mit „‹ Ringe & Rangfolge“ zurück

        static readonly string[] RingModeNames = { "Schwarz", "Eigene Farben" };
        static readonly string[] RingColors = { "#000000", "#2C2C2E", "#FF453A", "#FF9F0A", "#FFD60A", "#30D158", "#40C8E0", "#0A84FF", "#5E5CE6", "#BF5AF2", "#FF2D95", "#FFFFFF" };

        static int RingMode(RingLook l) => RingStyles.ModeOf(l) == RingStyles.Normal ? 1 : 0;

        static string RingName(string kind) => kind switch
        {
            "call" => "Anruf", "claude" => "Claude", "music" => "Musik", "memo" => "Memo", "timer" => "Timer", "stopwatch" => "Stoppuhr",
            "focus" => "Fokus", "github" => "GitHub", "countdown" => "Countdown", _ => "Sonstiges"
        };

        /// <summary>Unterseite öffnen; one = diesen Kreis gleich zum Anpassen aufklappen.</summary>
        public void ShowRingLooks(string one = null)
        {
            if (!ringSub) ringOffset = page == "rings" ? content.VerticalOffset : 0;
            if (page != "rings") ShowPage("rings");
            ringSub = true;
            ringOne = one;
            ShowPage("rings");
            ScrollLater(0);
        }

        void LeaveRingLooks()
        {
            ringSub = false;
            ringOne = null;
            ShowPage("rings");
            ScrollLater(ringOffset);
        }

        void ScrollLater(double to) => Dispatcher.UIThread.BeginInvoke(new Action(() => content.ScrollToVerticalOffset(to)), DispatcherPriority.Loaded);

        /// <summary>Abschnitt auf „Ringe &amp; Rangfolge“: Beispiele und der Weg zur Unterseite.</summary>
        void RingLookSection(StackPanel root)
        {
            root.Children.Add(Header("Aussehen der Kreise"));
            var c = new StackPanel { Children = { RingStage(null) } };
            c.Children.Add(Divider());
            int own = s.RingLooks.Count(x => x.Value != null);
            string all = RingModeNames[RingMode(s.RingLook)];
            c.Children.Add(SeasonRow("Stil und Farben", all + (own == 0 ? "" : own == 1 ? ", ein Kreis weicht ab" : $", {own} Kreise weichen ab"), 16,
                SmallButton("Anpassen ›", () => ShowRingLooks())));
            root.Children.Add(Card(c));
        }

        /// <summary>Alle zehn Kreise in ihrem jetzigen Aussehen. pick = beim Antippen.</summary>
        Control RingStage(Action<string> pick)
        {
            var row = new UniformGrid { Rows = 1, Margin = new Thickness(10, 14, 10, 12) };
            foreach (var (key, _, _) in IslandWindow.LiveKinds)
            {
                var ring = host.RingSample(key, RingStyles.For(s, key));
                ring.HorizontalAlignment = HorizontalAlignment.Center;
                var name = Ui.Text(RingName(key), 10.5, key == ringOne ? Ui.White : Secondary, key == ringOne);
                name.HorizontalAlignment = HorizontalAlignment.Center;
                name.Margin = new Thickness(0, 7, 0, 0);
                var item = new StackPanel { Background = Brushes.Transparent, Children = { ring, name } };
                if (pick != null)
                {
                    item.Cursor = new Cursor(StandardCursorType.Hand);
                    WpfEvents.LeftUp(item, (o, e) => pick(key));
                    AutomationProperties.SetName(item, RingName(key) + " anpassen");
                }
                row.Children.Add(item);
            }
            return row;
        }

        void BuildRingLooks(StackPanel root)
        {
            void Again() => Later(() => { if (page == "rings" && ringSub) ShowPage("rings"); });
            void Changed() { host.RingsChanged(); Again(); }

            var back = Ui.Text("‹ Ringe & Rangfolge", 14.5, BlueBrush, true);
            var title = Ui.Text("Aussehen der Kreise", 17, Ui.White, true);
            title.Margin = new Thickness(14, 0, 0, 0);
            back.VerticalAlignment = title.VerticalAlignment = VerticalAlignment.Center;
            var link = new Border { Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand), Child = back, Padding = new Thickness(4, 6, 6, 6) };
            WpfEvents.LeftUp(link, (o, e) => LeaveRingLooks());
            AutomationProperties.SetName(link, "Zurück zu Ringe & Rangfolge");
            root.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 12), Children = { link, title } });

            // Antippen: diesen Kreis einzeln anpassen
            var top = new StackPanel();
            top.Children.Add(RingStage(k =>
            {
                if (!s.RingLooks.ContainsKey(k)) s.RingLooks[k] = OwnCopy();
                ringOne = k;
                Changed();
            }));
            top.Children.Add(Divider());
            top.Children.Add(ButtonRow(
                SmallButton("Vorschau", () => host.TestApi("/test?event=rings&kinds=claude,music,timer,github,focus,countdown")),
                SmallButton("Vorschau: Hinweis", () => host.TestApi("/test?event=ringhint&kind=claude")),
                SmallButton("Alles zurücksetzen", () => { s.RingLook = new RingLook(); s.RingLooks.Clear(); ringOne = null; Changed(); }, true)));
            root.Children.Add(Card(top));
            root.Children.Add(Footer("Tippe auf einen Kreis, um nur ihn anzupassen."));

            root.Children.Add(Header("Alle Kreise"));
            var all = new StackPanel();
            all.Children.Add(SegmentRow("Stil", RingModeNames, RingMode(s.RingLook), i => { RingStyles.SetMode(s, s.RingLook, i == 1 ? RingStyles.Normal : RingStyles.Isle); Changed(); }));
            RingOptions(all, s.RingLook, "music", Changed);
            root.Children.Add(Card(all));
            root.Children.Add(Footer("„Eigene Farben“: Grund, Rand und Symbol färbst du selbst, Grund und Rand auch mit Verlauf. " +
                                     "Wird der Grund hell, wird das Symbol von selbst dunkel. Geht ein Kreis auf, nimmt er einen dunklen Ton der Farbe, damit du den Text lesen kannst."));

            root.Children.Add(Header("Einzelne Kreise"));
            var list = new StackPanel();
            foreach (var (kind, name, _) in IslandWindow.LiveKinds)
            {
                var key = kind;
                if (list.Children.Count > 0) list.Children.Add(Divider());
                s.RingLooks.TryGetValue(key, out var own);
                var row = new Grid { MinHeight = 56, Margin = new Thickness(14, 0, 12, 0) };
                foreach (var w in new[] { new GridLength(48), new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto }) row.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
                var ring = host.RingSample(key, RingStyles.For(s, key));
                ring.HorizontalAlignment = HorizontalAlignment.Left;
                var label = Ui.Text(name, 14, Ui.White, false);
                label.TextTrimming = TextTrimming.CharacterEllipsis;
                var mode = MenuChip(new[] { ("", "Wie alle") }.Concat(new[] { (RingStyles.Isle, RingModeNames[0]), (RingStyles.Normal, RingModeNames[1]) }).ToArray(), own == null ? "" : RingStyles.ModeOf(own), v =>
                {
                    if (v == "") { s.RingLooks.Remove(key); if (ringOne == key) ringOne = null; }
                    else
                    {
                        if (own == null) s.RingLooks[key] = own = OwnCopy();
                        RingStyles.SetMode(s, own, v);
                        ringOne = v == RingStyles.Isle ? null : key;
                    }
                    Changed();
                });
                row.Children.Add(ring); row.Children.Add(label); row.Children.Add(mode);
                Grid.SetColumn(label, 1); Grid.SetColumn(mode, 2);
                bool open = ringOne == key && own != null;
                if (own != null && RingStyles.ModeOf(own) != RingStyles.Isle)
                {
                    var edit = SmallButton(open ? "Schließen" : "Anpassen …", () => { ringOne = open ? null : key; Again(); });
                    edit.Margin = new Thickness(8, 0, 0, 0);
                    Grid.SetColumn(edit, 3);
                    row.Children.Add(edit);
                }
                foreach (Control el in row.Children) el.VerticalAlignment = VerticalAlignment.Center;
                list.Children.Add(row);
                if (!open) continue;
                if (RingStyles.ModeOf(own) == RingStyles.Isle)
                {
                    // gerade angetippt, aber noch schwarz: erst aussuchen, wie er aussehen soll
                    list.Children.Add(SegmentRow("Stil", RingModeNames, 0, i => { RingStyles.SetMode(s, own, i == 1 ? RingStyles.Normal : RingStyles.Isle); Changed(); }));
                    continue;
                }
                RingOptions(list, own, key, Changed);
            }
            root.Children.Add(Card(list));
            root.Children.Add(Footer("Gelb für „Claude wartet“ und Rot für Fehler bleiben immer, egal welche Farben du aussuchst. Bilder wie das Logo einer App werden nicht umgefärbt."));
        }

        /// <summary>Ein Kreis, der ab jetzt abweicht, fängt mit dem Aussehen aller Kreise an.</summary>
        RingLook OwnCopy() => s.RingLook.Copy();

        /// <summary>Alles, was es zum gewählten Stil einzustellen gibt.</summary>
        void RingOptions(StackPanel to, RingLook look, string kind, Action changed)
        {
            if (RingStyles.ModeOf(look) != RingStyles.Normal) return;
            void Add(Control el) { to.Children.Add(Divider()); to.Children.Add(el); }
            Add(PaintRow("Grund", "Schwarz", look.Ground, true, v => { look.Ground = v; changed(); }, RingColors.Skip(1)));
            Add(PaintRow("Rand", "Ohne", look.Rim, true, v => { look.Rim = v; changed(); }, RingColors.Skip(1)));
            Add(PaintRow("Symbol", "Von selbst", look.Symbol, false, v => { look.Symbol = v; changed(); }, RingColors));
        }

        /// <summary>Farbreihe: „nichts ausgesucht“ als Wort, fertige Farben, eigene Farbe und auf Wunsch Verläufe (auch die selbst gebauten).</summary>
        Control PaintRow(string label, string none, string current, bool gradients, Action<string> pick, IEnumerable<string> colors)
        {
            var sp = new StackPanel { Margin = new Thickness(16, 12, 12, 6) };
            sp.Children.Add(Ui.Text(label, 14.5, Ui.White, false));
            var row = new WrapPanel { Margin = new Thickness(-4, 8, 0, 0) };
            bool off = string.IsNullOrEmpty(current);
            var word = Ui.Text(none, 12.5, off ? Ui.White : Secondary, off);
            var chip = new Border
            {
                Height = 28, CornerRadius = new CornerRadius(14), Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(4, 2, 8, 6), Cursor = new Cursor(StandardCursorType.Hand),
                Background = FieldBrush, BorderThickness = new Thickness(2), BorderBrush = off ? Ui.White : Brushes.Transparent, Child = word
            };
            word.VerticalAlignment = VerticalAlignment.Center;
            WpfEvents.LeftUp(chip, (o, e) => pick(""));
            AutomationProperties.SetName(chip, label + ": " + none);
            row.Children.Add(chip);

            Control Dot(IBrush fill, string value, string tip)
            {
                bool dim = fill is SolidColorBrush { Color: var f } && new RingStyles.Rgb(f.R, f.G, f.B).Light < 0.25;   // Schwarz und Dunkelgrau wären auf der Karte sonst unsichtbar
                var dot = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Background = fill, BorderBrush = Ui.Br(Colors.White, dim ? (byte)120 : (byte)60), BorderThickness = new Thickness(dim ? 1.2 : 0.5) };
                var ring = new Border
                {
                    Width = 32, Height = 32, CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(2), Background = Brushes.Transparent, Margin = new Thickness(0, 0, 4, 4),
                    BorderBrush = string.Equals(value, current, StringComparison.OrdinalIgnoreCase) ? Ui.White : Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand), [ToolTip.TipProperty] = tip, Child = dot
                };
                ring.PointerEntered += (o, e) => dot.Opacity = 0.8;
                ring.PointerExited += (o, e) => dot.Opacity = 1;
                WpfEvents.LeftUp(ring, (o, e) => pick(value));
                AutomationProperties.SetName(ring, label + ": " + tip);
                return ring;
            }
            var list = colors.ToList();
            foreach (var hex in list) if (CatStyle.TryColor(hex, out var c)) row.Children.Add(Dot(Ui.Br(c), hex, hex));
            row.Children.Add(CustomSwatch(current != null && current.StartsWith("#") ? current : null, !off && current[0] == '#' && !list.Contains(current, StringComparer.OrdinalIgnoreCase), pick));   // SetupVerlaeufe.cs
            sp.Children.Add(row);
            if (!gradients) return sp;
            var more = new WrapPanel { Margin = new Thickness(-4, 2, 0, 0) };
            foreach (var (key, name) in Schemes.All(s))
                if (Schemes.Colors(s, key) is { } cols) more.Children.Add(Dot(Schemes.Gradient(cols, 0, 255, 45), key, name));
            sp.Children.Add(more);
            return sp;
        }
    }
}
