using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    public partial class IslandWindow
    {
        /// <summary>So weit ragt das Layout seitlich über seine Form (Karte, Spitzen): So viel Platz bleibt links und rechts frei, die Island selbst steht still.</summary>
        double LayoutOver => layout == null || layoutState is "strich" or "" ? 0 : Math.Max(0, Math.Max(layout.Spiel.Ueberstand.Left, layout.Spiel.Ueberstand.Right) - 4);
        void LayoutRoom()
        {
            if (pillStackRef == null) return;
            double o = LayoutOver;
            string side = NotchCornerSide;
            var m = new Thickness(side == "left" ? 0 : o, 0, side == "right" ? 0 : o, 0);
            if (pillStackRef.Margin != m) pillStackRef.Margin = m;
        }

        /// <summary>Eine Aktivität als kleiner Kreis: Zeichen, Fortschritt und der Text, der beim Drüberfahren daneben steht.</summary>
        KreisDaten LayoutRing(Activity a, RingHint hint)
        {
            var h = LayoutHint(a);
            var k = new KreisDaten { Art = RingLookKey(a) ?? "", Z = h.Z, Name = h.Wer, Text = h.Text, Zahl = h.Zahl, Wert = h.Wert, Bild = h.Bild, Farbe = h.Farbe, Warnt = a.RingWarns };
            if (hint != null) k.Hinweis = hint.Source != null && activities.Contains(hint.Source) ? LayoutHint(hint.Source) : new HinweisDaten { Wer = hint.Title, Text = hint.Sub ?? "", Z = h.Z, Farbe = hint.Color, Fehler = hint.Color == Ui.Red };
            return k;
        }

        /// <summary>Wartender Hinweis neben oder unter der Island: ein offener Kreis des Spiels mit Zeichen und Text.</summary>
        StackPill LayoutStackPill(Activity a)
        {
            var d = LayoutRing(a, null); d.Platz = 260;
            d.Hinweis = new HinweisDaten { Wer = d.Name, Text = d.Text, Z = d.Z, Farbe = d.Farbe, Bild = d.Bild, Wert = d.Wert };   // erst der Titel, dann der Text
            var view = new LayoutRingView();
            view.Wear(layoutLook);
            double w = Math.Max(120, view.WidthOf(d));
            view.Data(d); view.Opened();
            const double h = RingFace.Size;
            return StackView(a, new StackPill { W = w * StackScale, H = h * StackScale }, new Grid { Width = w, Height = h, Background = Brushes.Transparent, Children = { view.Stage } }, w);
        }

        /// <summary>Ein Kreis, den ein Zelda-Layout zeichnet: liegt im Kreis der Island und folgt dessen Zustand (klein, breit, Hinweis).</summary>
        internal sealed class LayoutRingView
        {
            public readonly Buehne Stage = new Buehne { IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Fehler = Program.Log };
            Insel isl; Kreis ring; string key = "", stand = "";
            public Func<bool> Lebt { set => Stage.Lebt = value; }
            public bool On => isl != null;

            /// <summary>Spiel, Welt und Dark Mode dieses Kreises; null = kein Layout. true = es hat sich etwas geändert.</summary>
            public bool Wear(GameLook look)
            {
                string want = look?.Key ?? "";
                if (want == key) return false;
                key = want; stand = ""; ring = null; Stage.Insel = isl = null;
                if (look != null) Stage.Insel = isl = new Insel(LayoutGame(look.Style.Key), new Daten(), LayoutPlain(look), look.Dark, "ruhe", true) { Ruhig = Ui.Clean || Ui.ReduceMotion };
                Stage.Visibility = isl == null ? Visibility.Collapsed : Visibility.Visible;
                return true;
            }

            static string StandOf(KreisDaten d) => FormattableString.Invariant($"{d.Art}|{d.Z}|{d.Name}|{d.Text}|{d.Zahl}|{d.Wert:0.000}|{d.Farbe}|{d.Symbol}|{d.Warnt}|{d.Bild?.GetHashCode()}|{d.Hinweis?.Wer}|{d.Hinweis?.Text}|{d.Hinweis?.Z}|{d.Hinweis?.Fehler}");
            /// <summary>Neue Werte zeichnen; ob er gerade auf ist, bleibt.</summary>
            public void Data(KreisDaten d)
            {
                string s = StandOf(d); if (isl == null || s == stand && ring != null) return; stand = s;
                var old = ring; ring = isl.NeuerKreis(d);
                if (old != null) { ring.Auf.V = old.Auf.V; ring.Auf.Z = old.Auf.Z; ring.Auf.G = old.Auf.G; isl.Kreise.Remove(old); old.El.Fort(); }
                Stage.Schritt(0); Stage.Wecke();
            }
            /// <summary>So breit ist er offen.</summary>
            public double WidthOf(KreisDaten d) { if (isl == null) return RingFace.Size; var k = isl.NeuerKreis(d); double w = RingFace.Size + k.Weit; isl.Kreise.Remove(k); k.El.Fort(); return w; }
            /// <summary>Gleich offen, ohne Bewegung (Hinweise unter der Island, Beispiele).</summary>
            public void Opened() { if (ring == null) return; ring.Auf.Setze(1); Stage.Schritt(0); }
            public void Flash() { ring?.Blitz?.Invoke(); Stage.Wecke(); }
            public void Open(bool on) { if (ring == null) return; ring.Auf.Ziel(on ? 1 : 0); Stage.Wecke(); }
        }
    }
}
