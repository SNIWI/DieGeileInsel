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
    /// <summary>
    /// Seite „Büro“: das Claude-Büro (BueroAnsicht.cs) füllt die ganze Seite unter den Seitensymbolen, die Räume stehen nebeneinander.
    /// Die Insel richtet sich nach dem Büro: Mit jedem Raum wird sie breiter, zum Präsentieren höher.
    /// </summary>
    public sealed partial class OfficeActivity : Activity
    {
        public const string Glyph = "";   // Gebäude/Büro

        readonly IslandWindow host;
        Grid root;
        TextBlock emptyText;
        string wanted;
        DateTime wantedUntil;

        /// <summary>Das gezeigte Büro (null, solange die Seite zu ist).</summary>
        public OfficeView View { get; private set; }
        /// <summary>Größe der Seite ohne die Zeile mit den Seitensymbolen (Einheiten der Seite).</summary>
        public double Wide { get; private set; } = 555;
        public double High { get; private set; } = 225;

        public OfficeActivity(IslandWindow h)
        {
            host = h;
            Id = "office";
            Priority = 1;
        }

        public override double CompactWidth => 220;
        public override Size ExpandedSize => new Size(Wide, High);

        public override Control BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(ClaudeTracker.Orange)), Ui.Text("Büro", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override Control BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(ClaudeTracker.Orange));

        public override void OnRemoved() { View?.Stop(); View = null; }

        public override Control BuildExpanded()
        {
            View?.Stop();
            var page = root = new Grid { Height = High, VerticalAlignment = VerticalAlignment.Top };
            // Hinweis- und Dialogkasten dürfen über die ganze Seite ragen
            var over = new Canvas { ClipToBounds = true };
            var view = View = new OfficeView(host, false, over, OfficePage.Depth) { Side = "page" };
            view.Feed();
            Zoom(view);
            // Das Bild hat mehr Boden, als zu sehen ist: Wächst die Insel, kommt er zum Vorschein (ein Canvas schneidet nichts ab)
            page.Children.Add(new Canvas { Children = { view } });
            emptyText = Ui.Text("Noch keine Chats – starte Claude Code", 12.5, Ui.White, false);
            var note = new Border
            {
                Background = Ui.Br(Colors.Black, 170), CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 4, 12, 5), Child = emptyText,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 14), IsHitTestVisible = false
            };
            page.Children.Add(note);
            page.Children.Add(over);
            view.Ticked += () => { if (View == view) Follow(); };
            page.PropertyChanged += (s, e) => { if (e.Property == Visual.IsVisibleProperty && View == view) view.Run(page.IsVisible); };
            page.Loaded += (s, e) => { if (View == view) view.Run(page.IsVisible); };
            page.Unloaded += (s, e) => { if (View == view) view.Run(false); };
            if (wanted != null && DateTime.UtcNow < wantedUntil) view.Want(wanted);
            wanted = null;
            Update();
            Fill();
            return page;
        }

        /// <summary>Zu diesem Chat: Ist er fertig und wartet, präsentiert er gleich.</summary>
        public void Choose(string id)
        {
            // War die Seite eben schon einmal offen, gibt es die alte Ansicht noch, gezeigt wird aber eine neue: beiden sagen
            wanted = id;
            wantedUntil = DateTime.UtcNow.AddSeconds(3);
            View?.Want(id);
        }

        /// <summary>Vor dem Öffnen: gleich in der richtigen Größe aufgehen.</summary>
        public void Measure()
        {
            var probe = new OfficeView(host, false, new Canvas(), OfficePage.Depth);
            probe.Feed();
            probe.Office.Settle();
            Zoom(probe);
            (Wide, High) = Size(probe);
        }

        /// <summary>Größte ganze Pixelgröße, bei der alle Räume nebeneinander passen: Bei einem Chat ist das Bild groß, bei vielen Räumen kleiner.</summary>
        void Zoom(OfficeView view)
        {
            double px = host.OfficePagePx;
            var (unit, length) = OfficePage.Zoom(px, host.OfficePageMax, view.Office.FullLength);
            if (Math.Abs(view.Unit - unit) < 0.001 && view.Office.MaxLength == length) return;
            view.Snap = px;
            view.BoxUnit = OfficePage.Box(px, unit);
            view.SetUnit(unit, length);
        }

        (double, double) Size(OfficeView view) => (view.Office.Picture.W * view.Unit, OfficePage.High(view.Unit, view.CardHeight, host.OfficePageMin));

        /// <summary>Räume kommen und gehen, jemand präsentiert: Die Insel wächst und schrumpft mit.</summary>
        void Follow()
        {
            if (!View.Presenting) Zoom(View);
            var (w, h) = Size(View);
            if (Math.Abs(w - Wide) < 0.5 && Math.Abs(h - High) < 0.5) return;
            Wide = w;
            High = h;
            host.OfficeResize(this);
        }

        /// <summary>Die Insel hat die neue Größe: Seite ausfüllen.</summary>
        public void Fill()
        {
            if (root == null || View == null) return;
            root.Height = High;
            View.Office.Front = (int)Math.Floor(High / View.Unit) - OfficePage.Rows;
        }

        public override void Update()
        {
            if (emptyText?.Parent is Border note) note.IsVisible = host.OfficePeople().Count == 0;
        }
    }
}
