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
    /// <summary>
    /// Einstellungen → Animationen: Farbschema pro Ereignis, Warte-Animationen (Stil + Farben) und eigene Farbschemata.
    /// </summary>
    public partial class SetupWindow
    {
        /// <summary>Kapseln „Einfarbig“ + alle Farbschemata (Einzelauswahl).</summary>
        ChipSet SchemeChips(Func<string> get, Action<string> set, string none = "Einfarbig")
        {
            var items = new[] { ("", none) }.Concat(Schemes.All(s)).ToArray();
            return new ChipSet(items, k => (Schemes.Colors(s, get()) == null ? "" : get()) == k, k => { set(k); s.Save(); });
        }

        /// <summary>Hintergrund des Farbpunkts eines Ereignisses: Verlauf des Schemas oder die eigene Farbe.</summary>
        IBrush EventDotBrush(string k, Color c)
        {
            var cols = host.SchemeFor(k);
            return cols != null ? Schemes.Gradient(cols, 0, 255, 45) : Ui.Br(host.EventColor(k, c));
        }

        /// <summary>Zeile „Farben“ im aufgeklappten Ereignis.</summary>
        Control EventSchemeLine(string k, Color c, Border dot)
        {
            var chips = SchemeChips(() => s.AnimSchemes.TryGetValue(k, out var v) ? v : "", v =>
            {
                if (string.IsNullOrEmpty(v)) s.AnimSchemes.Remove(k); else s.AnimSchemes[k] = v;
                dot.Background = EventDotBrush(k, c);
                host.TestEvent(k, c);
            });
            return ChipLine("Farben", chips);
        }

        static void SetSummary(Control row, string text)
        {
            if (row is StackPanel sp && sp.Children.Count > 0 && sp.Children[0] is Border b && b.Child is Grid hg)
                foreach (var tb in hg.Children.OfType<TextBlock>()) if (Grid.GetColumn(tb) == 2) tb.Text = text;
        }

        /// <summary>Knöpfe unter den Ereignissen: ein Farbschema für alle, oder alle wieder einfarbig.</summary>
        Control SchemeAllButtons()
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
                cm.Open(cm.PlacementTarget);
            });
            var row = ButtonRow(pick, SmallButton("Alle einfarbig", () => { s.AnimSchemes.Clear(); s.Save(); Later(() => ShowPage("anim")); }));
            row.Margin = new Thickness(0, 6, 0, 0);
            return row;
        }

        /// <summary>Abschnitt „Warten“: Stil und Farben für KI, Claude und Umwandeln/Download.</summary>
        void WaitSection(StackPanel root)
        {
            root.Children.Add(Header("Warten"));
            var rows = new List<Control>();
            foreach (var w in Schemes.Waits)
            {
                var key = w.Key;
                string Summary() => Schemes.StyleName(Schemes.WaitStyle(s, key)) + " · " + Schemes.Name(s, Schemes.WaitSchemeKey(s, key));
                Color tint = key == "ai" ? Color.FromRgb(0x4F, 0x9C, 0xFF) : key == "claude" ? Logos.ClaudeOrange : Ui.Teal;
                string glyph = key == "ai" ? "\uE945" : key == "claude" ? "\uE943" : "\uE8AB";
                Control row = null;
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


    }
}
