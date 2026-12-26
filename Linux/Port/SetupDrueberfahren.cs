using System;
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
    /// <summary>Einstellungen › Aussehen: kleines Ausfalten beim Drüberfahren (Fenster/Drueberfahren.cs).</summary>
    public partial class SetupWindow
    {
        void PeekRows(StackPanel to)
        {
            void Show(bool again) { Apply(); host.PeekPreview(); if (again) Later(() => { if (page == "general") { double at = content.VerticalOffset; ShowPage("general"); ScrollLater(at); } }); }
            int level = Peek.LevelOf(s.PeekLevel);
            to.Children.Add(Divider());
            to.Children.Add(SegmentRow("Beim Drüberfahren aufgehen", Peek.LevelNames, level, i => { s.PeekLevel = Peek.Levels[i]; Show(true); }));
            if (level == 0) return;
            to.Children.Add(Divider());
            to.Children.Add(SegmentRow("Wartezeit", Peek.DelayNames, Math.Max(0, Array.IndexOf(Peek.Delays, s.PeekDelay)), i => { s.PeekDelay = Peek.Delays[i]; Apply(); }));
            to.Children.Add(Divider());
            to.Children.Add(SeasonRow("Wenn nichts läuft", "Diese Zeile steht dann unter der Uhrzeit", 16, MenuChip(Peek.Lines, Peek.LineOf(s.PeekLine), v => { s.PeekLine = v; Show(false); })));
        }
    }
}
