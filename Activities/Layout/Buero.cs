using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: das vorhandene Büro im Rahmen des Spiels. Es passt sich dem Platz an, den die Zeichnung ihm gibt.
    public sealed partial class OfficeActivity
    {
        const int Boden = 120;   // Kunst-Pixel vor dem Laufweg: Bei vielen Räumen ist das Bild klein, der Boden muss die Fläche trotzdem füllen
        Grid lPlatz; OfficeView lView; double lKasten, lMehr;

        public override Seite Layout()
        {
            var leute = host.OfficePeople().Where(p => !p.IsWorker).ToList();
            int fragt = leute.Count(p => p.State == OfficeState.Asking), tut = leute.Count(p => p.State == OfficeState.Working);
            var platz = Platz();
            // Jemand präsentiert: Der Kasten muss hineinpassen
            double kasten = View.CardHeight;
            if (kasten != lKasten) { lKasten = kasten; double frei = platz.ActualHeight - lMehr; lMehr = kasten > 0 && frei > 10 ? Math.Max(0, Math.Min(220, Math.Ceiling(kasten + 12 - frei))) : 0; }
            return new Seite("office", "Büro", "buero")
            {
                Haupt = fragt > 0 ? new Haupt { Text = fragt.ToString(), Unter = fragt == 1 ? "fragt dich" : "fragen dich", Z = "buero" } : new Haupt { Text = tut.ToString(), Unter = tut == 1 ? "arbeitet" : "arbeiten", Z = "buero" },
                Mehr = lMehr
            }.Dazu(new Eigen { Key = "buero", Element = platz });
        }

        /// <summary>Das Büro, solange die Seite offen ist immer dasselbe. Neu gebaut wird es, wenn die Seite zu war oder die gewohnte Ansicht dran war.</summary>
        Grid Platz()
        {
            if (lPlatz != null && lView != null && View == lView) return lPlatz;
            View?.Stop();
            root = null; lKasten = lMehr = 0;   // root gehört zur gewohnten Ansicht
            var platz = lPlatz = new Grid { ClipToBounds = true };
            var over = new Canvas { ClipToBounds = true };
            var view = View = lView = new OfficeView(host, false, over, Boden) { Side = "page" };
            view.Feed();
            platz.Children.Add(new Canvas { Children = { view } });
            emptyText = Ui.Text("Noch keine Chats – starte Claude Code", 12.5, Ui.White, false);
            platz.Children.Add(new Border
            {
                Background = Ui.Br(Colors.Black, 170), CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 4, 12, 5), Child = emptyText,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 14), IsHitTestVisible = false
            });
            platz.Children.Add(over);
            view.Ticked += () => { if (View == view) Einpassen(platz, view); };
            platz.SizeChanged += (s, e) => { if (View == view) Einpassen(platz, view); };
            platz.IsVisibleChanged += (s, e) => { if (View == view) view.Run(platz.IsVisible); };
            platz.Loaded += (s, e) => { if (View == view) view.Run(platz.IsVisible); };
            platz.Unloaded += (s, e) => { if (View == view) view.Run(false); };
            if (wanted != null && DateTime.UtcNow < wantedUntil) view.Want(wanted);
            wanted = null;
            Update();
            return platz;
        }

        /// <summary>Größte ganze Pixelgröße, bei der alle Räume auf den Platz passen, mittig; passt es nicht, blättert das Büro selbst.</summary>
        void Einpassen(Grid platz, OfficeView view)
        {
            double w = platz.ActualWidth, h = platz.ActualHeight, px = host.OfficePagePx;
            if (w < 20 || h < 20 || px <= 0) return;
            if (!view.Presenting)
            {
                int kleinste = Math.Max(1, (int)Math.Ceiling(2 / px - .01)), groesste = Math.Max(kleinste, (int)Math.Floor(h / (OfficePage.Rows + OfficePage.Front) / px + .001));
                double unit = Math.Clamp((int)Math.Floor(w / view.Office.FullLength / px + .001), kleinste, groesste) * px;
                int laenge = (int)Math.Floor(w / unit + .001);
                if (Math.Abs(view.Unit - unit) > .001 || view.Office.MaxLength != laenge) { view.Snap = px; view.BoxUnit = OfficePage.Box(px, unit); view.SetUnit(unit, laenge); }
            }
            double links = Math.Max(0, Math.Round((w - view.Office.Picture.W * view.Unit) / 2 / px) * px);
            if (double.IsNaN(Canvas.GetLeft(view)) || Math.Abs(Canvas.GetLeft(view) - links) > .01) Canvas.SetLeft(view, links);
            view.Office.Front = Math.Min(Boden, (int)Math.Floor(h / view.Unit) - OfficePage.Rows);
        }

        public override HinweisDaten Kurz()
        {
            var leute = host.OfficePeople().Where(p => !p.IsWorker).ToList(); int tut = leute.Count(p => p.State == OfficeState.Working);
            return new HinweisDaten { Z = "buero", Wer = "Büro", Text = tut == 0 ? "" : tut == 1 ? "1 arbeitet" : tut + " arbeiten", Farbe = ClaudeTracker.Orange };
        }
    }
}
