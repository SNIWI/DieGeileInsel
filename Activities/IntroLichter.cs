using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>Freie Lichter im Kapitel „Hinweise und Animationen“ der Einführung: dieselbe Zeichnung wie am Bildschirm (Effekte/Zelda/ScheinFrei.cs), nur an der kleinen Insel.</summary>
    public sealed partial class IntroActivity
    {
        void DeskLight(Desk d, string kind, Color c)
        {
            d.Label.Text = "Licht am Rand – " + Lights.NameOf(kind);
            if (Calm) return;
            var draw = new Insel(IslandWindow.LayoutGame("wild"), new Daten(), new Wahl(), false, "ruhe", true);
            var back = new IslandWindow.Lichtebene(draw);
            var front = new Buehne
            {
                IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                Pille = () => new Size(d.Box.ActualWidth, d.Box.ActualHeight), Fehler = Program.Log
            };
            front.Insel = draw;
            d.Box.Children.Insert(0, back);
            d.Box.Children.Add(front);
            Schein.Los(draw, kind, new Scheinort
            {
                Vorne = draw.G(draw.Wurzel), Hinten = back.Blatt, W = () => draw.W.V, H = () => draw.H.V,
                Rand = () => { double w = Math.Max(8, draw.W.V), h = Math.Max(4, draw.H.V); return Wegtafel.Pill(w, h, h / 2, 1); }
            }, "botw", null, c, Farben.Mische(c, Colors.White, 0.45), 1, 1, false, () => { d.Box.Children.Remove(front); d.Box.Children.Remove(back); });
        }
    }
}
