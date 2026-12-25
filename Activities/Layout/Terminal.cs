using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: Ausgabe und Eingabezeile als echtes Element im Fenster des Spiels
    public sealed partial class TerminalActivity
    {
        ContentControl lPlatz; TextBox lEingabe; TextBlock lAusgabe; ScrollViewer lRollt;

        /// <summary>Beim ersten Mal bauen, danach dieselben Elemente. Die Befehle selbst laufen über die gewohnten Methoden.</summary>
        FrameworkElement Platz()
        {
            if (lPlatz == null)
            {
                var schrift = new FontFamily("Cascadia Mono, Consolas");
                lPlatz = new ContentControl { Foreground = Ui.White, Focusable = false, IsTabStop = false, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
                lAusgabe = new TextBlock { FontFamily = schrift, FontSize = 12, LineHeight = 16, TextWrapping = TextWrapping.Wrap };   // ohne Farbe: erbt sie vom Layout
                lRollt = new ScrollViewer { Content = lAusgabe, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
                lEingabe = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), FontFamily = schrift, FontSize = 12.5, VerticalContentAlignment = VerticalAlignment.Center, FocusVisualStyle = null, SelectionBrush = Brushes.White, SelectionOpacity = .25 };
                lEingabe.SetBinding(Control.ForegroundProperty, new Binding("Foreground") { Source = lPlatz });
                lEingabe.SetBinding(TextBox.CaretBrushProperty, new Binding("Foreground") { Source = lPlatz });
                var leer = new TextBlock { Text = "Befehl eingeben …", FontFamily = schrift, FontSize = 12.5, Opacity = .5, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center };
                lEingabe.TextChanged += (s, e) => { draft = lEingabe.Text; leer.Visibility = draft.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
                lEingabe.PreviewMouseLeftButtonDown += (s, e) => host.BeginTyping(lEingabe);
                lEingabe.PreviewKeyDown += OnKey;
                var zeichen = new TextBlock { Text = "›", FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 8, 1), VerticalAlignment = VerticalAlignment.Center };
                var zeile = new DockPanel { Margin = new Thickness(0, 5, 0, 0), Background = Brushes.Transparent, Cursor = Cursors.IBeam, Children = { zeichen, new Grid { Children = { leer, lEingabe } } } };
                zeile.MouseLeftButtonDown += (s, e) => { e.Handled = true; host.BeginTyping(lEingabe); };
                var alles = new DockPanel { Children = { zeile, lRollt } };
                DockPanel.SetDock(zeichen, Dock.Left); DockPanel.SetDock(zeile, Dock.Bottom);
                lPlatz.Content = alles;
            }
            if (input != lEingabe) { input = lEingabe; output = lAusgabe; scroll = lRollt; busy = shellChip = null; lEingabe.Text = draft; Render(); }   // vorher war die gewohnte Ansicht dran
            return lPlatz;
        }

        public override Seite Layout()
        {
            bool laeuft = running != null;
            var s = new Seite("terminal", "Terminal", "terminal") { Haupt = { Text = ">_", Unter = laeuft ? "läuft" : "bereit", Z = "terminal" } };
            Feld F(string z, string t, Action a, bool haupt = false) => new Feld { Z = z, T = t, Haupt = haupt, Tipp = () => { a(); host.LayoutNeu(); } };
            return s.Dazu(new Textfeld { Form = "terminal", Eigen = Platz(), EigenKey = "terminal", Zeilen = lines.Skip(Math.Max(0, lines.Count - 6)).ToList() },
                new Knoepfe(laeuft ? F("weg", "Abbrechen", Cancel, true) : null, F("weg", "Leeren", Clear, !laeuft), F("terminal", Cmd ? "cmd" : "PowerShell", SwitchShell)));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "terminal", Wer = "Terminal", Text = running != null ? "läuft" : "" };
    }
}
