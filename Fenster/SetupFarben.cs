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
    /// Einstellungen → Animationen: Farbschema pro Ereignis, Warte-Animationen (Stil + Farben) und eigene Farbschemata.
    /// </summary>
    public partial class SetupWindow
    {
        /// <summary>Kapseln „Einfarbig“ + alle Farbschemata (Einzelauswahl).</summary>
        ChipSet SchemeChips(Func<string> get, Action<string> set)
        {
            var items = new[] { ("", "Einfarbig") }.Concat(Schemes.All(s)).ToArray();
            return new ChipSet(items, k => (Schemes.Colors(s, get()) == null ? "" : get()) == k, k => { set(k); s.Save(); });
        }

        /// <summary>Hintergrund des Farbpunkts eines Ereignisses: Verlauf des Schemas oder die eigene Farbe.</summary>
        Brush EventDotBrush(string k, Color c)
        {
            var cols = host.SchemeFor(k);
            return cols != null ? Schemes.Gradient(cols, 0, 255, 45) : Ui.Br(host.EventColor(k, c));
        }

        /// <summary>Zeile „Farben“ im aufgeklappten Ereignis.</summary>
        FrameworkElement EventSchemeLine(string k, Color c, Border dot)
        {
            var chips = SchemeChips(() => s.AnimSchemes.TryGetValue(k, out var v) ? v : "", v =>
            {
                if (string.IsNullOrEmpty(v)) s.AnimSchemes.Remove(k); else s.AnimSchemes[k] = v;
                dot.Background = EventDotBrush(k, c);
                host.TestEvent(k, c);
            });
            return ChipLine("Farben", chips);
        }

        static void SetSummary(FrameworkElement row, string text)
        {
            if (row is StackPanel sp && sp.Children.Count > 0 && sp.Children[0] is Border b && b.Child is Grid hg)
                foreach (var tb in hg.Children.OfType<TextBlock>()) if (Grid.GetColumn(tb) == 2) tb.Text = text;
        }

        /// <summary>Knöpfe unter den Ereignissen: ein Farbschema für alle, oder alle wieder einfarbig.</summary>
        FrameworkElement SchemeAllButtons()
        {
            Border pick = null;
            pick = SmallButton("Alle: Farbschema …", () =>
            {
                var cm = new ContextMenu();
                foreach (var (key, name) in Schemes.All(s))
                {
                    var k = key;
                    var mi = new MenuItem { Header = name, Icon = Schemes.Swatch(Schemes.Colors(s, k), Ui.Accent, 22, 10) };
                    mi.Click += (o, e) =>
                    {
                        foreach (var (ev, _, _) in IslandWindow.AnimEvents) s.AnimSchemes[ev] = k;
                        s.Save();
                        host.Glow(Ui.Accent, null, Schemes.Colors(s, k));
                        Later(() => ShowPage("anim"));
                    };
                    cm.Items.Add(mi);
                }
                cm.PlacementTarget = pick;
                cm.IsOpen = true;
            });
            var row = ButtonRow(pick, SmallButton("Alle einfarbig", () => { s.AnimSchemes.Clear(); s.Save(); Later(() => ShowPage("anim")); }));
            row.Margin = new Thickness(0, 6, 0, 0);
            return row;
        }

        /// <summary>Abschnitt „Warten“: Stil und Farben für KI, Claude und Umwandeln/Download.</summary>
        void WaitSection(StackPanel root)
        {
            root.Children.Add(Header("Warten"));
            var rows = new List<FrameworkElement>();
            foreach (var w in Schemes.Waits)
            {
                var key = w.Key;
                string Summary() => Schemes.StyleName(Schemes.WaitStyle(s, key)) + " · " + Schemes.Name(s, Schemes.WaitSchemeKey(s, key));
                Color tint = key == "ai" ? Color.FromRgb(0x4F, 0x9C, 0xFF) : key == "claude" ? Logos.ClaudeOrange : Ui.Teal;
                string glyph = key == "ai" ? "\uE945" : key == "claude" ? "\uE943" : "\uE8AB";
                FrameworkElement row = null;
                row = Disclosure("anim-wait-" + key, RowIcon(glyph, tint), w.Name, Summary, () =>
                {
                    var card = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
                    var styles = w.Styles.Select(st => (st, Schemes.StyleName(st))).ToArray();
                    var styleChips = new ChipSet(styles, st => Schemes.WaitStyle(s, key) == st, st =>
                    {
                        s.WaitStyles[key] = st; s.Save();
                        host.PreviewWait(key);
                    });
                    styleChips.Changed = () => SetSummary(row, Summary());
                    card.Children.Add(ChipLine("Stil", styleChips));
                    var colChips = SchemeChips(() => Schemes.WaitSchemeKey(s, key), v => { s.WaitSchemes[key] = v ?? ""; host.PreviewWait(key); });
                    colChips.Changed = () => SetSummary(row, Summary());
                    card.Children.Add(ChipLine("Farben", colChips));
                    var prev = ButtonRow(SmallButton("Vorschau", () => host.PreviewWait(key)));
                    prev.Margin = new Thickness(16, 4, 12, 10);
                    card.Children.Add(prev);
                    return card;
                });
                rows.Add(row);
            }
            root.Children.Add(Rows(rows.ToArray()));
            root.Children.Add(Footer("Was die Island beim Warten zeigt. Leuchtrand: ein farbiger Rand dreht sich um die Island, solange gewartet wird. " +
                                     "Polarlicht: weiche Farbwolken hinter der KI-Seite (im Akkubetrieb still). Einfarbig nimmt die bisherige Farbe."));
        }

        /// <summary>Abschnitt „Eigene Farbschemata“: anlegen, Farben wählen (2–5), löschen.</summary>
        void CustomSchemeSection(StackPanel root)
        {
            root.Children.Add(Header("Eigene Farbschemata"));
            var list = new StackPanel();
            foreach (var scheme in s.CustomSchemes.ToList())
            {
                var sc = scheme;
                var row = new Grid { MinHeight = 46, Margin = new Thickness(16, 0, 10, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var name = Ui.Text(sc.Name, 14, Ui.White, false);
                name.VerticalAlignment = VerticalAlignment.Center;
                var dots = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                for (int i = 0; i < sc.Colors.Count; i++)
                {
                    int idx = i;
                    CatStyle.TryColor(sc.Colors[i], out var col);
                    Border dot = null;
                    dot = new Border
                    {
                        Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = Ui.Br(col), Margin = new Thickness(0, 0, 5, 0),
                        BorderBrush = Ui.Br(Colors.White, 90), BorderThickness = new Thickness(1.5), Cursor = Cursors.Hand, ToolTip = "Farbe ändern"
                    };
                    dot.MouseLeftButtonUp += (o, e) =>
                    {
                        e.Handled = true;
                        ColorMenu(dot, hex => { sc.Colors[idx] = hex; }, sc.Colors.Count > 2 ? () => sc.Colors.RemoveAt(idx) : null);
                    };
                    dots.Children.Add(dot);
                }
                if (sc.Colors.Count < 5)
                {
                    Border add = null;
                    add = Ui.RoundButton("\uE710", 10, () => ColorMenu(add, hex => sc.Colors.Add(hex), null), 22, FieldBrush, Ui.White);
                    add.ToolTip = "Farbe hinzufügen";
                    add.VerticalAlignment = VerticalAlignment.Center;
                    dots.Children.Add(add);
                }
                var test = Ui.RoundButton("\uE768", 12, () => { var c = Schemes.Parse(sc.Colors); if (c.Length >= 2) host.Glow(c[0], null, c); }, 30, FieldBrush, Ui.White);
                test.ToolTip = "Testen";
                test.VerticalAlignment = VerticalAlignment.Center;
                test.Margin = new Thickness(10, 0, 0, 0);
                var del = Ui.RoundButton("\uE74D", 11, () =>
                {
                    s.CustomSchemes.Remove(sc);
                    string gone = "c:" + sc.Name;
                    foreach (var d in new[] { s.AnimSchemes, s.WaitSchemes })
                        foreach (var k in d.Where(p => p.Value == gone).Select(p => p.Key).ToList()) d.Remove(k);
                    s.Save();
                    Later(() => ShowPage("anim"));
                }, 30, FieldBrush, Ui.Dim);
                del.ToolTip = "Schema löschen";
                del.Margin = new Thickness(6, 0, 0, 0);
                del.VerticalAlignment = VerticalAlignment.Center;
                var left = Ui.HStack(12, name, dots);
                left.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(test, 1); Grid.SetColumn(del, 2);
                row.Children.Add(left); row.Children.Add(test); row.Children.Add(del);
                list.Children.Add(row);
                list.Children.Add(Divider());
            }
            // neues Schema anlegen
            var box = Field("", 14, false);
            var placeholder = Ui.Text("Name, z. B. Mein Schema", 14, Ui.Dim, false);
            placeholder.IsHitTestVisible = false;
            placeholder.Margin = new Thickness(2, 0, 0, 0);
            box.TextChanged += (o, e) => placeholder.Visibility = box.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
            var boxGrid = new Grid();
            boxGrid.Children.Add(placeholder);
            boxGrid.Children.Add(box);
            void Create()
            {
                var t = box.Text.Trim();
                if (t.Length == 0) return;
                if (s.CustomSchemes.Any(x => string.Equals(x.Name, t, StringComparison.OrdinalIgnoreCase))) return;
                s.CustomSchemes.Add(new ColorScheme { Name = t, Colors = new List<string> { "#FF375F", "#64D2FF" } });
                s.Save();
                Later(() => ShowPage("anim"));
            }
            box.KeyDown += (o, e) => { if (e.Key == Key.Enter) Create(); };
            var addRow = new Grid { Margin = new Thickness(16, 8, 12, 8) };
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var wrap = FieldWrap(new ContentControl { Content = boxGrid, Focusable = false });
            var btn = SmallButton("Anlegen", Create);
            btn.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(btn, 1);
            addRow.Children.Add(wrap); addRow.Children.Add(btn);
            list.Children.Add(addRow);
            root.Children.Add(Rows(list));
            root.Children.Add(Footer("Eigene Farbschemata stehen danach bei jedem Ereignis und jeder Wartezeit zur Auswahl. Farbpunkt antippen = Farbe ändern oder entfernen, + = Farbe dazu (2 bis 5 Farben)."));
        }

        /// <summary>Kleines Farbmenü (Palette, optional „Entfernen“); speichert und baut die Seite neu auf.</summary>
        void ColorMenu(FrameworkElement target, Action<string> pick, Action remove)
        {
            var cm = new ContextMenu();
            foreach (var (hex, label) in AnimPalette)
            {
                var h = hex;
                CatStyle.TryColor(h, out var col);
                var mi = new MenuItem { Header = label, Icon = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Background = Ui.Br(col) } };
                mi.Click += (o, e) => { pick(h); s.Save(); Later(() => ShowPage("anim")); };
                cm.Items.Add(mi);
            }
            if (remove != null)
            {
                cm.Items.Add(new Separator());
                var rm = new MenuItem { Header = "Farbe entfernen" };
                rm.Click += (o, e) => { remove(); s.Save(); Later(() => ShowPage("anim")); };
                cm.Items.Add(rm);
            }
            cm.PlacementTarget = target;
            cm.IsOpen = true;
        }
    }
}
