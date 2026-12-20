using System;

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
    public partial class SetupWindow
    {
        /// <summary>Allgemein › Einführung: ganze Einführung oder ein einzelnes Kapitel abspielen.</summary>
        Control IntroChapters()
        {
            var c = new StackPanel();
            c.Children.Add(ButtonRow(SmallButton("Ganze Einführung abspielen", () => host.ShowIntro())));
            var chapters = IntroActivity.Chapters;
            for (int i = 0; i < chapters.Length; i++)
            {
                int n = i;
                var ch = chapters[i];
                c.Children.Add(Divider());
                var g = new Grid { MinHeight = 44, Margin = new Thickness(16, 4, 12, 4) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var num = new Border
                {
                    Width = 20, Height = 20, CornerRadius = new CornerRadius(10), Background = Ui.Br(ch.Tint),
                    VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left,
                    Child = new TextBlock { Text = (n + 1).ToString(), FontSize = 11, FontWeight = FontWeight.SemiBold, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                };
                g.Children.Add(num);
                var title = Ui.Text(ch.Title, 14.5, Ui.White, false);
                title.VerticalAlignment = VerticalAlignment.Center;
                title.TextTrimming = TextTrimming.CharacterEllipsis;
                Grid.SetColumn(title, 1);
                g.Children.Add(title);
                var play = SmallButton("Abspielen", () => host.ShowIntro(n, true));
                play.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(play, 2);
                g.Children.Add(play);
                c.Children.Add(g);
            }
            return c;
        }
    }
}
