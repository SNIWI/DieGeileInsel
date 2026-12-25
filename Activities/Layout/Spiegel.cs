using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: Kamerabild im Rahmen des Spiels. Die Kamera startet und stoppt wie gewohnt in Update.
    public sealed partial class MirrorActivity
    {
        ContentControl lPlatz; Image lBild; TextBlock lStatus; readonly ScaleTransform lSeite = new ScaleTransform(-1, 1);

        FrameworkElement Platz()
        {
            if (lPlatz == null)
            {
                lBild = new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(.5, .5), RenderTransform = lSeite };
                lStatus = new TextBlock { FontFamily = Ui.TextFont, FontSize = 13, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };   // ohne Farbe: erbt sie vom Layout
                lPlatz = new ContentControl { Foreground = Ui.White, Focusable = false, IsTabStop = false, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, Content = new Grid { ClipToBounds = true, Children = { lBild, lStatus } } };
            }
            if (image != lBild) { image = lBild; status = lStatus; image.Source = wb; ShowState(); }   // vorher war die gewohnte Ansicht dran
            return lPlatz;
        }

        public override Seite Layout()
        {
            var s = new Seite("mirror", "Spiegel", "bild")
            {
                Haupt = state switch
                {
                    "on" => new Haupt { Text = "Live", Unter = "Kamera", Z = "bild" }, "busy" => new Haupt { Text = "Belegt", Unter = "Kamera", Z = "bild" }, "none" => new Haupt { Text = "Keine", Unter = "Kamera", Z = "bild" },
                    "denied" => new Haupt { Text = "Aus", Unter = "Kamera", Z = "schloss" }, _ => new Haupt { Text = "…", Unter = "startet", Z = "bild" }
                }
            };
            return s.Dazu(new Eigen { Key = "spiegel", Element = Platz() }, new Knoepfe(
                new Feld { Z = "teilen", T = "Spiegeln", Haupt = true, An = lSeite.ScaleX < 0, Tipp = () => { lSeite.ScaleX = -lSeite.ScaleX; host.LayoutNeu(); } }));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "bild", Wer = "Spiegel", Text = state == "on" ? "live" : "", Farbe = Tint };
    }
}
