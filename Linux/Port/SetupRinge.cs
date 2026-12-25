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
    /// <summary>Einstellungsseite „Ringe & Rangfolge“: Anzahl und Seite der Ringe, Reihenfolge und Platz pro Eintrag.</summary>
    public partial class SetupWindow
    {
        static readonly (string Key, string Name)[] RingSides = { ("right", "Rechts"), ("left", "Links"), ("alternate", "Abwechselnd") };
        static readonly (string Key, string Name)[] LivePlaces = { ("auto", "Automatisch"), ("ring", "Immer Ring"), ("off", "Aus") };
        static readonly (string Key, string Name)[] LiveSides = { ("", "Seite: wie oben"), ("right", "Seite: rechts"), ("left", "Seite: links") };

        void BuildRings(StackPanel root)
        {
            void Again() => Later(() => ShowPage("rings"));
            if (ringSub) { BuildRingLooks(root); return; }   // SetupKreisstil.cs

            root.Children.Add(Header("Ringe neben der Island"));
            var top = new StackPanel();
            top.Children.Add(SegmentRow("Höchstens", Enumerable.Range(1, 8).Select(i => i.ToString()).ToArray(), Math.Max(1, Math.Min(8, s.RingMax)) - 1, i => { s.RingMax = i + 1; Apply(); }));
            top.Children.Add(Divider());
            top.Children.Add(SegmentRow("Seite", RingSides.Select(x => x.Name).ToArray(), Math.Max(0, Array.FindIndex(RingSides, x => x.Key == s.RingSide)), i => { s.RingSide = RingSides[i].Key; Apply(); }));
            top.Children.Add(Divider());
            top.Children.Add(ButtonRow(SmallButton("Vorschau", () => host.TestApi("/test?event=rings&n=5")), SmallButton("Vorschau: zu viele", () => host.TestApi("/test?event=rings&n=10"))));
            root.Children.Add(Card(top));
            root.Children.Add(Footer("Läuft mehreres gleichzeitig, steht das Wichtigste in der Island, der Rest als kleine Ringe daneben. " +
                                     "Passt nicht alles, zeigt der letzte Ring zum Beispiel „+2“. Sitzt die Island in einer Ecke, stehen alle Ringe auf der freien Seite."));

            RingLookSection(root);
            RingHintSection(root, Again);

            root.Children.Add(Header("Rangfolge"));
            var list = new StackPanel();
            for (int i = 0; i < s.LiveRank.Count; i++)
            {
                int idx = i;
                var key = s.LiveRank[i];
                var kind = IslandWindow.LiveKinds.FirstOrDefault(k => k.Key == key);
                if (kind.Key == null) continue;
                if (list.Children.Count > 0) list.Children.Add(Divider());

                var row = new Grid { MinHeight = 44, Margin = new Thickness(16, 0, 10, 0) };
                foreach (var w in new[] { new GridLength(28), new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto })
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
                var num = Ui.Text((i + 1).ToString(), 13, Secondary, true);
                num.VerticalAlignment = VerticalAlignment.Center;
                var name = Ui.Text(kind.Name, 14, Ui.White, false);
                name.TextTrimming = TextTrimming.CharacterEllipsis;
                name.VerticalAlignment = VerticalAlignment.Center;

                string place = s.LivePlace.TryGetValue(key, out var p) ? p : Settings.StartsInRing(key) ? "ring" : "auto";
                string side = s.LiveSide.TryGetValue(key, out var sd) ? sd : "";
                var chips = Ui.HStack(6,
                    MenuChip(LivePlaces, place, v => { s.LivePlace[key] = v; Apply(); Again(); }),
                    MenuChip(LiveSides, side, v => { if (v == "") s.LiveSide.Remove(key); else s.LiveSide[key] = v; Apply(); Again(); }));
                chips.VerticalAlignment = VerticalAlignment.Center;

                void Move(int dir)
                {
                    int j = idx + dir;
                    if (j < 0 || j >= s.LiveRank.Count) return;
                    (s.LiveRank[idx], s.LiveRank[j]) = (s.LiveRank[j], s.LiveRank[idx]);
                    Apply();
                    Again();
                }
                var up = Ui.RoundButton("\uE70E", 11, () => Move(-1), 28, FieldBrush, Ui.White);
                var down = Ui.RoundButton("\uE70D", 11, () => Move(1), 28, FieldBrush, Ui.White);
                if (i == 0) up.Opacity = 0.3;
                if (i == s.LiveRank.Count - 1) down.Opacity = 0.3;
                var arrows = Ui.HStack(6, up, down);
                arrows.VerticalAlignment = VerticalAlignment.Center;
                arrows.Margin = new Thickness(10, 0, 0, 0);

                Grid.SetColumn(name, 1); Grid.SetColumn(chips, 2); Grid.SetColumn(arrows, 3);
                row.Children.Add(num); row.Children.Add(name); row.Children.Add(chips); row.Children.Add(arrows);
                list.Children.Add(row);
            }
            list.Children.Add(Divider());
            list.Children.Add(ButtonRow(SmallButton("Standard wiederherstellen", () =>
            {
                var d = new Settings();
                s.LiveRank = d.LiveRank; s.LivePlace.Clear(); s.LiveSide.Clear();
                Apply();
                Again();
            })));
            root.Children.Add(Card(list));
            root.Children.Add(Footer("Oben ist am wichtigsten. „Automatisch“: der oberste kommt in die Island, die nächsten werden Ringe. " +
                                     "„Immer Ring“: nie in der Island, außer du tippst den Ring an. So starten Claude, Musik und Countdown. „Aus“: läuft weiter, wird aber nicht gezeigt. " +
                                     "Kurze Hinweise haben ihre eigene Reihenfolge auf der Seite „Hinweise“."));
        }

        static readonly (string Key, string Name)[] RingHintPlaces = { ("ring", "Im Kreis"), ("main", "In der Insel") };

        /// <summary>„Hinweise im Kreis“: Schalter, Stil und Platz pro Art (Fenster/Kreise.cs).</summary>
        void RingHintSection(StackPanel root, Action again)
        {
            root.Children.Add(Header("Hinweise im Kreis"));
            var box = new StackPanel();
            box.Children.Add(ToggleRow("Hinweise im Kreis zeigen", s.RingHints, v => { s.RingHints = v; Apply(); again(); }, out _));
            if (s.RingHints)
            {
                box.Children.Add(Divider());
                box.Children.Add(SegmentRow("Stil", new[] { "Breit", "Groß", "Nur Licht" }, Math.Max(0, Array.IndexOf(RingRules.Styles, s.RingHintStyle)), i => { s.RingHintStyle = RingRules.Styles[i]; Apply(); }));
                foreach (var (key, title) in RingRules.Kinds)
                {
                    box.Children.Add(Divider());
                    var row = new Grid { MinHeight = 44, Margin = new Thickness(16, 0, 10, 0) };
                    var name = Ui.Text(title, 14, Ui.White, false);
                    name.VerticalAlignment = VerticalAlignment.Center;
                    var chip = MenuChip(RingHintPlaces, s.RingHintMain.Contains(key) ? "main" : "ring", v =>
                    {
                        s.RingHintMain.Remove(key);
                        if (v == "main") s.RingHintMain.Add(key);
                        Apply();
                        again();
                    });
                    chip.HorizontalAlignment = HorizontalAlignment.Right;
                    chip.VerticalAlignment = VerticalAlignment.Center;
                    row.Children.Add(name);
                    row.Children.Add(chip);
                    box.Children.Add(row);
                }
                box.Children.Add(Divider());
                box.Children.Add(ButtonRow(SmallButton("Vorschau", () => host.TestApi("/test?event=ringhint&kind=claude")), SmallButton("Vorschau: wichtig", () => host.TestApi("/test?event=ringhint&kind=timer"))));
            }
            box.Children.Add(Divider());
            box.Children.Add(RingTourRow());
            root.Children.Add(Card(box));
            root.Children.Add(Footer("Hat ein Hinweis schon einen Kreis neben der Island, erscheint er dort und die Island bleibt ruhig, sonst kommt er wie gewohnt in die Island. " +
                                     "Wichtiges bleibt etwa doppelt so lange offen: Claude wartet auf dich, Timer abgelaufen, GitHub-Lauf fehlgeschlagen. " +
                                     "Nachrichten und Anrufe kommen immer in die Island. Bei „Nur Licht“ liest du den Text, wenn du mit der Maus draufgehst."));
        }

        /// <summary>Test-Knopf: spielt alles rund um die Kreise nacheinander ab, darunter steht, was gerade läuft.</summary>
        Control RingTourRow()
        {
            var panel = new StackPanel { Margin = new Thickness(16, 12, 16, 14) };
            var status = Ui.Text("", 12, Secondary, false);
            status.Margin = new Thickness(2, 8, 0, 0);
            status.TextWrapping = TextWrapping.Wrap;
            var btn = FilledSmall("", () => host.PlayRingTour());
            btn.HorizontalAlignment = HorizontalAlignment.Left;
            void Show(int step, int count, string name)
            {
                bool on = host.RingTourRunning;
                if (btn.Child is TextBlock t) t.Text = on ? "■ Stopp" : "▶ Alles testen";
                status.Text = on && name != null ? $"{step} von {count}: {name}" : $"{host.RingTourCount} Beispiele nacheinander, mit deinen Einstellungen: Drüberfahren, dann jede Art von Hinweis.";
            }
            Action<int, int, string> handler = (step, count, name) => Dispatcher.UIThread.BeginInvoke(new Action(() => Show(step, count, name)));
            panel.Loaded += (o, e) => { host.AnimTourProgress -= handler; host.AnimTourProgress += handler; Show(0, 0, null); };
            panel.Unloaded += (o, e) => host.AnimTourProgress -= handler;
            panel.Children.Add(btn);
            panel.Children.Add(status);
            Show(0, 0, null);
            return panel;
        }

        /// <summary>Knopf mit Auswahlmenü: zeigt die aktuelle Wahl.</summary>
        static Control MenuChip((string Key, string Name)[] options, string selected, Action<string> pick)
        {
            Border b = null;
            b = SmallButton(options.FirstOrDefault(o => o.Key == selected).Name ?? options[0].Name, () =>
            {
                var cm = new ContextMenu();
                foreach (var (key, name) in options)
                {
                    var mi = new MenuItem { Header = name, IsChecked = key == selected };
                    mi.Click += (o, e) => pick(key);
                    cm.Items.Add(mi);
                }
                cm.PlacementTarget = b;
                cm.Open(cm.PlacementTarget);
            });
            return b;
        }
    }
}
