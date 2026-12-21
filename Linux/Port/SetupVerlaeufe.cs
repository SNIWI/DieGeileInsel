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
    /// Einstellungsseite „Farbverläufe“: eigene Verläufe bauen (Farbwähler, 2–5 Farben, Vorschau), fertige als Vorlage nehmen,
    /// und Verläufe für die Island selbst (Rand, Laden, Akzent-Balken).
    /// </summary>
    public partial class SetupWindow
    {
        /// <summary>Hinweis auf der Seite „Animationen“: eigene Verläufe stehen jetzt auf ihrer eigenen Seite.</summary>
        void GradientLink(StackPanel root)
        {
            root.Children.Add(Header("Eigene Farbverläufe"));
            var c = new StackPanel();
            c.Children.Add(ButtonRow(SmallButton("Farbverläufe öffnen", () => Later(() => ShowPage("gradients")))));
            root.Children.Add(Card(c));
            root.Children.Add(Footer("Eigene Verläufe mit freiem Farbwähler, fertige als Vorlage und Verläufe für den Rand der Island findest du unter „Farbverläufe“."));
        }

        /// <summary>Rundes Feld „eigene Farbe“ am Ende einer Farbreihe: zeigt die eigene Farbe oder ein Plus; öffnet den Farbwähler.</summary>
        Control CustomSwatch(string current, bool isCustom, Action<string> pick)
        {
            bool has = isCustom && CatStyle.TryColor(current ?? "", out var cc);
            CatStyle.TryColor(current ?? "", out var col);
            var dot = new Border
            {
                Width = 24, Height = 24, CornerRadius = new CornerRadius(12),
                Background = has ? Ui.Br(col) : Gradient.Linear(Color.FromRgb(0xFF, 0x37, 0x5F), Color.FromRgb(0x64, 0xD2, 0xFF), 45),
                Child = has ? null : Ui.Glyph("\uE710", 11, Ui.White)
            };
            var ring = new Border
            {
                Width = 32, Height = 32, CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(2),
                BorderBrush = has ? Ui.White : Brushes.Transparent, Background = Brushes.Transparent, Margin = new Thickness(0, 0, 4, 4),
                Cursor = new Cursor(StandardCursorType.Hand), [ToolTip.TipProperty] = "Eigene Farbe wählen", Child = dot
            };
            WpfEvents.LeftUp(ring, (o, e) => { e.Handled = true; ColorPicker.Show(ring, current, s, pick); });
            return ring;
        }

        void BuildGradients(StackPanel root)
        {
            // ---- eigene Verläufe ----
            root.Children.Add(Header("Eigene Farbverläufe"));
            var list = new StackPanel();
            foreach (var scheme in s.CustomSchemes.ToList())
            {
                list.Children.Add(Editor(scheme));
                list.Children.Add(Divider());
            }
            var box = Field("", 14, false);
            var ph = Ui.Text("Name, z. B. Mein Verlauf", 14, Ui.Dim, false);
            ph.IsHitTestVisible = false;
            ph.Margin = new Thickness(2, 0, 0, 0);
            box.TextChanged += (o, e) => ph.IsVisible = !(box.Text.Length > 0);
            var boxGrid = new Grid();
            boxGrid.Children.Add(ph);
            boxGrid.Children.Add(box);
            void Create()
            {
                var t = box.Text.Trim();
                if (t.Length == 0) return;
                Add(t, new List<string> { "#FF375F", "#FF9F0A", "#BF5AF2" });
            }
            box.KeyDown += (o, e) => { if (e.Key == Key.Enter) Create(); };
            var addRow = new Grid { Margin = new Thickness(16, 10, 12, 10) };
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var wrap = FieldWrap(new ContentControl { Content = boxGrid, Focusable = false });
            var btn = SmallButton("Neuer Verlauf", Create);
            btn.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(btn, 1);
            addRow.Children.Add(wrap); addRow.Children.Add(btn);
            list.Children.Add(addRow);
            root.Children.Add(Rows(list));
            root.Children.Add(Footer("Farbpunkt antippen = Farbe frei wählen (Farbfeld, Regenbogen-Regler oder Hex-Wert) oder entfernen, + = Farbe dazu (2 bis 5). " +
                                     "Eigene Verläufe stehen danach bei jedem Ereignis, jeder Wartezeit und unten für die Island zur Auswahl."));

            // ---- fertige Verläufe ----
            root.Children.Add(Header("Fertige Farbverläufe"));
            var built = new StackPanel();
            foreach (var b in Schemes.BuiltIn)
            {
                var bb = b;
                var row = new Grid { MinHeight = 44, Margin = new Thickness(16, 0, 10, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var bar = new Border { Height = 14, CornerRadius = new CornerRadius(7), Background = Schemes.Gradient(bb.Colors), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
                var name = Ui.Text(bb.Name, 14, Ui.White, false);
                name.VerticalAlignment = VerticalAlignment.Center;
                var take = SmallButton("Als Vorlage nehmen", () => Add(FreeName(bb.Name + " (eigen)"), bb.Colors.Select(ColorPicker.Hex).ToList()));
                take.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(name, 1); Grid.SetColumn(take, 2);
                row.Children.Add(bar); row.Children.Add(name); row.Children.Add(take);
                WpfEvents.LeftUp(row, (o, e) => host.Glow(bb.Colors[0], "ring", bb.Colors));
                built.Children.Add(row);
                built.Children.Add(Divider());
            }
            if (built.Children.Count > 0) built.Children.RemoveAt(built.Children.Count - 1);
            root.Children.Add(Rows(built));
            root.Children.Add(Footer("Zeile antippen = als Lichtring in der Island ansehen. „Als Vorlage nehmen“ kopiert den Verlauf zu den eigenen, dort kannst du ihn anpassen."));

            // ---- Verläufe in der Island ----
            root.Children.Add(Header("In der Island"));
            var isl = new StackPanel { Margin = new Thickness(0, 8, 0, 4) };
            isl.Children.Add(ChipLine("Rand", SchemeChips(() => s.IslandRim ?? "", v => { s.IslandRim = v; host.ApplyIslandRim(); }, "Aus")));
            isl.Children.Add(Divider());
            isl.Children.Add(new Border { Height = 8 });
            isl.Children.Add(ChipLine("Laden", SchemeChips(() => s.ChargeScheme ?? "", v => { s.ChargeScheme = v; host.ApplyIslandRim(); host.TestApi("/test?event=play&what=charge"); })));
            isl.Children.Add(Divider());
            isl.Children.Add(new Border { Height = 8 });
            isl.Children.Add(ChipLine("Balken", SchemeChips(() => s.AccentScheme ?? "", v => { s.AccentScheme = v; host.ApplyIslandRim(); host.TestApi("/test?event=accentbar"); })));
            root.Children.Add(Rows(isl));
            root.Children.Add(Footer("Rand: ein feiner Rand im Verlauf um die ganze Island. Laden: Akku-Füllung beim Laden. " +
                                     "Balken: Fortschrittsbalken in der Akzentfarbe, z. B. Downloads und Timer. Aus bzw. einfarbig = wie bisher."));
        }

        /// <summary>Ein eigener Verlauf: Name, Farbpunkte, Vorschau (Balken und Pille mit drehendem Rand), Umdrehen, Testen, Löschen.</summary>
        Control Editor(ColorScheme sc)
        {
            var card = new StackPanel { Margin = new Thickness(16, 12, 12, 12) };
            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.Children.Add(Ui.Text(sc.Name, 15, Ui.White));
            var del = Ui.RoundButton("\uE74D", 11, () =>
            {
                s.CustomSchemes.Remove(sc);
                string gone = "c:" + sc.Name;
                foreach (var d in new[] { s.AnimSchemes, s.WaitSchemes })
                    foreach (var k in d.Where(p => p.Value == gone).Select(p => p.Key).ToList()) d.Remove(k);
                if (s.IslandRim == gone) { s.IslandRim = ""; host.ApplyIslandRim(); }
                if (s.ChargeScheme == gone) s.ChargeScheme = "";
                if (s.AccentScheme == gone) s.AccentScheme = "";
                s.Save();
                Later(() => ShowPage("gradients"));
            }, 30, FieldBrush, Ui.Dim);
            del.SetValue(ToolTip.TipProperty, "Verlauf löschen");
            Grid.SetColumn(del, 1);
            head.Children.Add(del);
            card.Children.Add(head);

            var dots = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            void Changed() { s.Save(); Later(() => ShowPage("gradients")); }
            for (int i = 0; i < sc.Colors.Count; i++)
            {
                int idx = i;
                CatStyle.TryColor(sc.Colors[i], out var col);
                var dot = new Border
                {
                    Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = Ui.Br(col), Margin = new Thickness(0, 0, 8, 0),
                    BorderBrush = Ui.Br(Colors.White, 90), BorderThickness = new Thickness(2), Cursor = new Cursor(StandardCursorType.Hand), [ToolTip.TipProperty] = "Farbe ändern"
                };
                WpfEvents.LeftUp(dot, (o, e) =>
                {
                    e.Handled = true;
                    ColorPicker.Show(dot, sc.Colors[idx], s, hex => { sc.Colors[idx] = hex; Changed(); },
                        onRemove: sc.Colors.Count > 2 ? () => { sc.Colors.RemoveAt(idx); Changed(); } : null);
                });
                dots.Children.Add(dot);
            }
            if (sc.Colors.Count < 5)
            {
                Border add = null;
                add = Ui.RoundButton("\uE710", 12, () => ColorPicker.Show(add, sc.Colors.LastOrDefault(), s, hex => { sc.Colors.Add(hex); Changed(); }), 30, FieldBrush, Ui.White);
                add.SetValue(ToolTip.TipProperty, "Farbe hinzufügen");
                dots.Children.Add(add);
            }
            card.Children.Add(dots);

            var cols = Schemes.Parse(sc.Colors);
            if (cols.Length >= 2)
            {
                var bar = new Border { Height = 16, CornerRadius = new CornerRadius(8), Background = Schemes.Gradient(cols), Margin = new Thickness(0, 12, 0, 0) };
                card.Children.Add(bar);
                card.Children.Add(PreviewPill(cols));
            }
            card.Children.Add(ButtonRow(
                SmallButton("Umdrehen", () => { sc.Colors.Reverse(); Changed(); }),
                SmallButton("Testen", () => { if (cols.Length >= 2) host.Glow(cols[0], "ring", cols); })));
            return card;
        }

        /// <summary>Kleine Pille mit drehendem Rand im Verlauf – so sieht der Verlauf in der Island aus.</summary>
        static Control PreviewPill(Color[] cols)
        {
            var brush = Schemes.Loop(cols);
            var rot = new RotateTransform(0);
            brush.Transform = rot;
            brush.TransformOrigin = RelativePoint.Center;
            var pill = new Border
            {
                Height = 38, Width = 260, CornerRadius = new CornerRadius(19), BorderThickness = new Thickness(2.5), BorderBrush = brush,
                Background = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 10, 0, 0),
                Child = Ui.Text("Denkt nach …", 13, Ui.White)
            };
            ((Control)pill.Child).VerticalAlignment = VerticalAlignment.Center;
            ((Control)pill.Child).Margin = new Thickness(16, 0, 0, 0);
            if (!Ui.ReduceMotion)
                rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(3)) { RepeatBehavior = RepeatBehavior.Forever }.Ambient());
            return pill;
        }

        void Add(string name, List<string> colors)
        {
            if (s.CustomSchemes.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))) name = FreeName(name);
            s.CustomSchemes.Add(new ColorScheme { Name = name, Colors = colors });
            s.Save();
            Later(() => ShowPage("gradients"));
        }

        string FreeName(string name)
        {
            string n = name;
            for (int i = 2; s.CustomSchemes.Any(x => string.Equals(x.Name, n, StringComparison.OrdinalIgnoreCase)); i++) n = name + " " + i;
            return n;
        }
    }
}
