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
    /// <summary>Bausteine der Einstellungen aus der Windows-Version (aufklappbare Zeilen, Zeilen-Karten, Symbol-Quadrate).</summary>
    public partial class SetupWindow
    {
        /// <summary>Welche aufklappbaren Zeilen offen sind (bleibt beim Neuaufbau der Seite erhalten).</summary>
        readonly HashSet<string> openSections = new HashSet<string>();

        /// <summary>Aufklappbare Zeile: links Symbol/Punkt, Titel, rechts eine kurze Zusammenfassung, optional ein Knopf, Pfeil.
        /// Der Inhalt wird erst beim ersten Aufklappen gebaut.</summary>
        Control Disclosure(string id, Control lead, string title, Func<string> summary, Func<Control> body, Control trailing = null)
        {
            var panel = new StackPanel();
            var head = new Grid { MinHeight = 50, Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var inner = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 0, 12, 0), Child = head, Background = Brushes.Transparent };
            if (lead != null)
            {
                lead.VerticalAlignment = VerticalAlignment.Center;
                lead.Margin = new Thickness(0, 0, 12, 0);
                head.Children.Add(lead);
            }
            var t = Ui.Text(title, 14.5, Ui.White, false);
            t.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(t, 1);
            head.Children.Add(t);
            var sum = Ui.Text("", 12.5, Secondary, false);
            sum.VerticalAlignment = VerticalAlignment.Center;
            sum.Margin = new Thickness(10, 0, 10, 0);
            sum.TextTrimming = TextTrimming.CharacterEllipsis;
            sum.MaxWidth = 230;
            Grid.SetColumn(sum, 2);
            head.Children.Add(sum);
            if (trailing != null)
            {
                trailing.VerticalAlignment = VerticalAlignment.Center;
                trailing.Margin = new Thickness(0, 0, 10, 0);
                Grid.SetColumn(trailing, 3);
                head.Children.Add(trailing);
            }
            var rot = new RotateTransform(0);
            var chev = Ui.Glyph("", 10, Secondary);
            chev.VerticalAlignment = VerticalAlignment.Center;
            chev.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
            chev.RenderTransform = rot;
            Grid.SetColumn(chev, 4);
            head.Children.Add(chev);
            var host = new Border { IsVisible = false };
            void Set(bool open, bool anim)
            {
                if (open && host.Child == null)
                {
                    Control b = null;
                    try { b = body(); } catch (Exception ex) { Program.Log(ex); }
                    host.Child = new StackPanel { Children = { Divider(), b ?? new Border(), new Border { Height = 6 } } };
                }
                host.IsVisible = open;
                double to = open ? 90 : 0;
                if (anim && !Ui.ReduceMotion) rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                else { rot.BeginAnimation(RotateTransform.AngleProperty, null); rot.Angle = to; }
                try { sum.Text = summary?.Invoke() ?? ""; } catch { sum.Text = ""; }
            }
            inner.PointerEntered += (o, e) => inner.Background = Ui.Br(Colors.White, 8);
            inner.PointerExited += (o, e) => inner.Background = Brushes.Transparent;
            WpfEvents.LeftUp(inner, (o, e) =>
            {
                if (e.Handled) return;
                bool open = !openSections.Contains(id);
                if (open) openSections.Add(id); else openSections.Remove(id);
                Set(open, true);
            });
            panel.Children.Add(inner);
            panel.Children.Add(host);
            Set(openSections.Contains(id), false);
            return panel;
        }

        /// <summary>Mehrere Zeilen in einer Karte, getrennt durch feine Linien.</summary>
        static Border Rows(params Control[] rows)
        {
            var p = new StackPanel();
            for (int i = 0; i < rows.Length; i++)
            {
                if (i > 0) p.Children.Add(Divider());
                p.Children.Add(rows[i]);
            }
            return Card(p);
        }

        /// <summary>Kleines farbiges Symbol-Quadrat für Zeilen (wie in der Seitenleiste).</summary>
        static Border RowIcon(string glyph, Color tint) => new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(7),
            Background = Gradient.Linear(CatStyle.Mix(tint, Colors.White, 0.18), CatStyle.Mix(tint, Colors.Black, 0.12), 90),
            Child = new ContentControl { Content = Ui.Glyph(glyph, 13, Ui.White), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Focusable = false }
        };


        static string CountText(int n) => n == 0 ? "Standard" : n == 1 ? "1 eigene" : $"{n} eigene";
    }
}
