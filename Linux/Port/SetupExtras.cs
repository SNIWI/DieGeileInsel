using System;
using System.Globalization;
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
    /// <summary>Einstellungen für Version 2.5: Countdowns (Werkzeuge). Regen und „Aufs Handy“ sind kurze Zeilen auf ihren Seiten.</summary>
    public partial class SetupWindow
    {
        void CountdownSection(StackPanel root)
        {
            root.Children.Add(Header("Countdown"));
            var list = new StackPanel();
            list.Children.Add(ToggleRow("Eigene Seite „Countdown“", s.Pages?.Contains("countdown") == true, v => SetIslandPage("countdown", v), out _));
            list.Children.Add(Divider());
            list.Children.Add(ToggleRow("Countdown als kleinen Ring zeigen", s.CountdownPill, v => { s.CountdownPill = v; s.Save(); }, out _));
            list.Children.Add(Divider());
            var soon = new[] { -1, 1, 3, 7, 14 };
            list.Children.Add(SegmentRow("Weitere Ringe ab (Tage vorher)", new[] { "Nie", "1", "3", "7", "14" }, Math.Max(0, Array.IndexOf(soon, s.CountdownSoonDays)),
                i => { s.CountdownSoonDays = soon[i]; s.Save(); }));
            list.Children.Add(Divider());

            foreach (var item in s.Countdowns.OrderBy(c => Countdowns.DateOf(c) ?? DateTime.MaxValue).ToList())
            {
                var it = item;
                int d = Countdowns.DaysLeft(it);
                var row = new Grid { MinHeight = 46, Margin = new Thickness(16, 0, 10, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var name = Ui.Text(it.Name, 14, Ui.White, false);
                var date = Ui.Text(Countdowns.DateText(it) + (d >= 0 ? " · zählt ab " + Countdowns.StartOf(it).ToString("d.M.yyyy") : ""), 12, Ui.Dim, false);
                date.TextTrimming = TextTrimming.CharacterEllipsis;
                var texts = Ui.VStack(1, name, date);
                texts.VerticalAlignment = VerticalAlignment.Center;
                var left = Ui.Text(d < 0 ? "vorbei" : Countdowns.DaysText(d), 13, d < 0 ? Ui.Dim : Ui.Br(Countdowns.Tint), false, true);
                left.VerticalAlignment = VerticalAlignment.Center;
                var del = Ui.RoundButton("\uE74D", 11, () => { s.Countdowns.Remove(it); s.Save(); Later(() => ShowPage("tools")); }, 30, FieldBrush, Ui.Dim);
                del.SetValue(ToolTip.TipProperty, "Countdown löschen");
                del.Margin = new Thickness(12, 0, 0, 0);
                del.VerticalAlignment = VerticalAlignment.Center;
                var star = Ui.RoundButton(it.Important ? "\uE735" : "\uE734", 12, () => { it.Important = !it.Important; s.Save(); Later(() => ShowPage("tools")); }, 30, FieldBrush, it.Important ? Ui.Br(Ui.Yellow) : Ui.Dim);
                star.SetValue(ToolTip.TipProperty, it.Important ? "Wichtig: hat immer einen eigenen Ring" : "Als wichtig markieren (eigener Ring)");
                star.Margin = new Thickness(12, 0, 0, 0);
                star.VerticalAlignment = VerticalAlignment.Center;
                del.Margin = new Thickness(6, 0, 0, 0);
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var edit = StartRow(it);
                var pen = Ui.RoundButton("\uE70F", 11, () => edit.Visibility = edit.IsVisible ? Visibility.Collapsed : Visibility.Visible, 30, FieldBrush, Ui.Dim);
                pen.SetValue(ToolTip.TipProperty, "Starttag ändern: Ab dann schließt sich der Ring");
                pen.Margin = new Thickness(12, 0, 0, 0);
                pen.VerticalAlignment = VerticalAlignment.Center;
                pen.IsVisible = d >= 0;
                if (d >= 0) star.Margin = new Thickness(6, 0, 0, 0);
                Grid.SetColumn(left, 1); Grid.SetColumn(pen, 2); Grid.SetColumn(star, 3); Grid.SetColumn(del, 4);
                row.Children.Add(texts); row.Children.Add(left); row.Children.Add(pen); row.Children.Add(star); row.Children.Add(del);
                list.Children.Add(row);
                list.Children.Add(edit);
                list.Children.Add(Divider());
            }

            // neuen Countdown anlegen: Name + Datum (TT.MM.JJJJ, auch TT.MM. = nächstes Vorkommen)
            var nameBox = Field("", 14, false);
            var dateBox = Field("", 14, false);
            Control WithHint(TextBox box, string hint)
            {
                var ph = Ui.Text(hint, 14, Ui.Dim, false);
                ph.IsHitTestVisible = false;
                ph.Margin = new Thickness(2, 0, 0, 0);
                box.TextChanged += (o, e) => ph.IsVisible = !(box.Text.Length > 0);
                var g = new Grid();
                g.Children.Add(ph);
                g.Children.Add(box);
                return FieldWrap(new ContentControl { Content = g, Focusable = false });
            }
            var error = Ui.Text("", 12, Ui.Br(Ui.Red), false);
            error.Margin = new Thickness(16, 0, 12, 6);
            error.IsVisible = false;
            void Create()
            {
                var n = nameBox.Text.Trim();
                var day = ParseDay(dateBox.Text.Trim());
                if (n.Length == 0 || day == null)
                {
                    error.Text = n.Length == 0 ? "Bitte einen Namen eintragen." : "Datum bitte als TT.MM.JJJJ, z. B. 14.02.2027.";
                    error.IsVisible = true;
                    return;
                }
                s.Countdowns.Add(new CountdownItem { Name = n, Date = day.Value.ToString("yyyy-MM-dd"), Start = DateTime.Today.ToString("yyyy-MM-dd") });
                s.Save();
                Later(() => ShowPage("tools"));
            }
            nameBox.KeyDown += (o, e) => { if (e.Key == Key.Enter) dateBox.Focus(); };
            dateBox.KeyDown += (o, e) => { if (e.Key == Key.Enter) Create(); };
            var addRow = new Grid { Margin = new Thickness(16, 8, 12, 8) };
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var nameWrap = WithHint(nameBox, "Name, z. B. Urlaub");
            var dateWrap = WithHint(dateBox, "TT.MM.JJJJ");
            dateWrap.Margin = new Thickness(8, 0, 0, 0);
            var btn = SmallButton("Anlegen", Create);
            btn.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(dateWrap, 1); Grid.SetColumn(btn, 2);
            addRow.Children.Add(nameWrap); addRow.Children.Add(dateWrap); addRow.Children.Add(btn);
            list.Children.Add(addRow);
            list.Children.Add(error);
            list.Children.Add(Divider());
            list.Children.Add(ButtonRow(SmallButton("Öffnen", () => host.ShowCountdown()),
                                        SmallButton("Vorschau", () => host.TestApi("/test?event=countdown&demo=1")),
                                        SmallButton("Vorschau: Heute", () => host.TestApi("/test?event=countdown&today=1"))));
            root.Children.Add(Rows(list));
            root.Children.Add(Footer("Der Ring schließt sich vom Starttag bis zum Tag selbst. Der Start ist der Tag, an dem du den Countdown anlegst, mit dem Stift kannst du ihn ändern. " +
                                     "Am Tag selbst kommt einmal ein Hinweis mit buntem Lichtring. Vergangene Countdowns bleiben in der Liste, bis du sie löschst. " +
                                     "Die Vorschau zeigt Beispiele und ändert deine Liste nicht dauerhaft."));
        }

        /// <summary>Aufklappbare Zeile unter einem Countdown: ab wann der Ring zählt.</summary>
        Control StartRow(CountdownItem it)
        {
            var box = Field(Countdowns.StartOf(it).ToString("dd.MM.yyyy"), 14, false);
            var error = Ui.Text("", 12, Ui.Br(Ui.Red), false);
            error.Margin = new Thickness(0, 6, 0, 0);
            error.IsVisible = false;
            void Take()
            {
                var day = ParseDay(box.Text.Trim(), true);
                bool late = day != null && Countdowns.DateOf(it) is DateTime to && day.Value >= to;
                if (day == null || late)
                {
                    error.Text = late ? "Der Start muss vor dem Tag selbst liegen." : "Datum bitte als TT.MM.JJJJ, z. B. 01.12.2026.";
                    error.IsVisible = true;
                    return;
                }
                it.Start = day.Value.ToString("yyyy-MM-dd");
                s.Save();
                Later(() => ShowPage("tools"));
            }
            box.KeyDown += (o, e) => { if (e.Key == Key.Enter) Take(); };
            var label = Ui.Text("Der Ring zählt ab", 13, Ui.Dim, false);
            label.VerticalAlignment = VerticalAlignment.Center;
            var wrap = FieldWrap(box);
            var ok = SmallButton("Speichern", Take);
            ok.Margin = new Thickness(8, 0, 0, 0);
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(wrap, 1); Grid.SetColumn(ok, 2);
            g.Children.Add(label); g.Children.Add(wrap); g.Children.Add(ok);
            return new StackPanel { Margin = new Thickness(16, 0, 12, 10), IsVisible = false, Children = { g, error } };
        }

        /// <summary>„14.02.2027“, „14.2.27“ oder „14.02.“ (= nächstes Mal, an dem dieser Tag kommt; past = letztes Mal).</summary>
        static DateTime? ParseDay(string t, bool past = false)
        {
            var de = new CultureInfo("de-DE");
            string[] full = { "d.M.yyyy", "dd.MM.yyyy", "d.M.yy", "dd.MM.yy" };
            if (DateTime.TryParseExact(t, full, de, DateTimeStyles.None, out var d)) return d.Date;
            if (DateTime.TryParseExact(t.TrimEnd('.'), new[] { "d.M", "dd.MM" }, de, DateTimeStyles.None, out d))
            {
                var next = new DateTime(DateTime.Today.Year, d.Month, d.Day);
                if (past) return next > DateTime.Today ? next.AddYears(-1) : next;
                return next < DateTime.Today ? next.AddYears(1) : next;
            }
            return null;
        }
    }
}
