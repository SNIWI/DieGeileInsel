using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: ein echtes Textfeld auf dem Zettel des Spiels
    public sealed partial class NoteActivity
    {
        TextBox lBox; static DateTime savedAt; DateTime lKopiert;

        // Hinweis, solange nichts dasteht: im Feld selbst, damit das Layout auch ihn färbt
        const string FeldBau = "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='TextBox'><Grid Background='Transparent'>"
            + "<TextBlock x:Name='leer' Text='Antippen und lostippen …' Foreground='{TemplateBinding Foreground}' Opacity='.5' IsHitTestVisible='False' Visibility='Collapsed'/><ScrollViewer x:Name='PART_ContentHost' Focusable='False' VerticalScrollBarVisibility='Hidden'/></Grid>"
            + "<ControlTemplate.Triggers><Trigger Property='Text' Value=''><Setter TargetName='leer' Property='Visibility' Value='Visible'/></Trigger></ControlTemplate.Triggers></ControlTemplate>";

        TextBox Feld()
        {
            if (lBox != null) return lBox;
            lBox = new TextBox
            {
                Text = Text, Template = (ControlTemplate)XamlReader.Parse(FeldBau), AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                Foreground = Ui.White, CaretBrush = Ui.White, SelectionBrush = Brushes.White, SelectionOpacity = .25, FontFamily = Ui.FontFor(14), FontSize = 14, Padding = new Thickness(0), FocusVisualStyle = null, Cursor = Cursors.IBeam
            };
            lBox.TextChanged += (s, e) => { if (lBox.Text == Text) return; text = lBox.Text; saver.Stop(); saver.Start(); };
            lBox.PreviewMouseLeftButtonDown += (s, e) => host.BeginTyping(lBox);
            lBox.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) { e.Handled = true; Save(); host.EndTyping(true); host.LayoutNeu(); } };
            lBox.LostKeyboardFocus += (s, e) => { if (saver.IsEnabled) { saver.Stop(); Save(); } host.LayoutNeu(); };
            return lBox;
        }

        public override Seite Layout()
        {
            var feld = Feld();
            bool leer = Text.Length == 0, eben = (DateTime.Now - lKopiert).TotalSeconds < 2;
            var s = new Seite("note", "Notiz", "stift")
            {
                Haupt = leer ? new Haupt { Text = "leer", Unter = "Zettel", Z = "stift" }
                    : new Haupt { Text = savedAt == default ? "–" : savedAt.Date == DateTime.Today ? savedAt.ToString("HH:mm") : savedAt.ToString("d. MMM", Ui.De).TrimEnd('.'), Unter = "geändert", Z = "stift" }
            };
            return s.Dazu(new Textfeld { Form = "notiz", Eigen = feld, EigenKey = "notiz", Zeilen = Text.Replace("\r", "").Split('\n').Take(6).ToList() },
                leer ? null : new Knoepfe(new Feld { Z = eben ? "haken" : "kopieren", T = eben ? "Kopiert" : "Kopieren", Haupt = true, Tipp = () => { if (Copy()) lKopiert = DateTime.Now; host.LayoutNeu(); } }, new Feld { Z = "weg", T = "Leeren", Tipp = () => { Clear(); host.LayoutNeu(); } }));
        }

        public override void LayoutAuf()
        {
            if (savedAt == default) try { if (File.Exists(FilePath)) savedAt = File.GetLastWriteTime(FilePath); } catch (Exception ex) { Program.Log(ex); }
            var f = Feld();
            if (f.Text != Text) f.Text = Text;   // zwischendurch in der gewohnten Ansicht geändert
        }

        public override HinweisDaten Kurz() => new HinweisDaten { Z = "stift", Wer = "Notiz", Text = LayoutTexte.Kurz(Text, 24), Farbe = Ui.Yellow };
    }
}
