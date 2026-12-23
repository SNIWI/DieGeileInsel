using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Das Claude-Büro am linken, rechten oder unteren Bildschirmrand, unabhängig von der Island. Eingeklappt schauen nur
    /// die Köpfe der Chats heraus, mit Statuspunkt. Erscheint nur, solange Chats laufen, und nie über Vollbild.
    /// Das Fenster ist durchsichtig: Klicks neben dem Büro gehen durch. Klaut nie den Fokus.
    /// </summary>
    public sealed class OfficeWindow : Window
    {
        const double Pad = 6, CardGap = 23, MaxHeads = 8;
        static readonly Color Ink = Color.FromRgb(0x15, 0x10, 0x1E);

        readonly IslandWindow host;
        readonly Canvas root = new Canvas();
        readonly Grid dock = new Grid();
        readonly TranslateTransform slide = new TranslateTransform();
        readonly Border tab;
        readonly StackPanel heads = new StackPanel();
        readonly SolidColorBrush tabEdge = new SolidColorBrush(Ink);
        readonly DispatcherTimer timer;
        public readonly OfficeFolding Fold = new OfficeFolding();
        OfficeView view;
        string placed = "", headKey = "", side = "right";
        bool open, here;
        DateTime seenAt, topAt;

        /// <summary>Test-Route: Maus liegt auf dem Büro (true/false), null = echte Maus.</summary>
        public bool? TestOver;
        public OfficeView View => view;
        public bool IsOpen => open;

        public OfficeWindow(IslandWindow host)
        {
            this.host = host;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Focusable = false;
            Topmost = true;
            Title = "Claude-Büro";
            Content = root;
            Width = 10; Height = 10; Left = -10000; Top = -10000;
            UseLayoutRounding = true;

            // Schatten liegt als eigene, unbewegte Fläche darunter: so muss er nicht mit jedem Bild neu gerechnet werden
            dock.Children.Add(new Border { Background = new SolidColorBrush(Ink), Effect = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 5, Direction = 270, Opacity = 0.55 }, CacheMode = new BitmapCache() });
            dock.RenderTransform = slide;
            dock.Visibility = Visibility.Hidden;
            tab = new Border
            {
                Background = new SolidColorBrush(Ink), BorderBrush = tabEdge, BorderThickness = new Thickness(2),
                Child = heads, Cursor = Cursors.Hand, Opacity = 0, IsHitTestVisible = false
            };
            tab.MouseLeftButtonUp += (s, e) => { e.Handled = true; Fold.Set(true, DateTime.Now); Step(); };
            tab.MouseRightButtonUp += (s, e) => { e.Handled = true; Menu(); };
            root.Children.Add(tab);
            root.Children.Add(dock);

            SourceInitialized += (s, e) => Native.MakeToolWindow(new WindowInteropHelper(this).Handle);
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            timer.Tick += (s, e) => { try { Step(); } catch (Exception ex) { Program.Log(ex); } };
            timer.Start();
        }

        public void Stop()
        {
            timer.Stop();
            view?.Stop();
            Close();
        }

        /// <summary>Seite, Größe oder Bildschirm haben sich geändert.</summary>
        public void Replace() { placed = ""; Step(); }

        // ---------------- Takt ----------------
        void Step()
        {
            var people = host.OfficePeople();
            var now = DateTime.Now;
            bool away = host.OfficeAway;
            if (people.Count > 0 && !away) seenAt = now;
            // Geht der letzte nach Hause, bleibt das Büro noch kurz stehen
            bool show = !away && (people.Count > 0 || (now - seenAt).TotalSeconds < 5);
            timer.Interval = TimeSpan.FromMilliseconds(show ? 120 : 600);
            if (!show) { if (here) Away(); return; }
            Place();
            if (!here) { here = true; Show(); Raise(); view.Run(open); }

            Fold.AutoFold = host.Settings.OfficeFold;
            Fold.OpenOnAsk = host.Settings.OfficeOpenOnAsk;
            bool over = TestOver ?? (dock.IsMouseOver || tab.IsMouseOver || view.MouseHere || menuOpen);
            Fold.Step(now, over, people.Where(p => p.State == OfficeState.Asking).Select(p => p.Id + p.Ask), view.Presenting);
            if (Fold.Open != open) Swing(Fold.Open);
            Heads(people);
            bool asking = people.Any(p => p.State == OfficeState.Asking);
            tabEdge.Color = asking && (Ui.ReduceMotion || now.Millisecond < 500) ? Ui.Yellow : Ink;
            if ((now - topAt).TotalSeconds > 3) Raise();
        }

        void Raise()
        {
            topAt = DateTime.Now;
            Native.KeepTopmost(new WindowInteropHelper(this).Handle);
        }

        void Away()
        {
            here = false;
            view?.Run(false);
            Hide();
        }

        /// <summary>Auf- oder zuklappen: gleitet in den Rand wie die Island beim Verstecken, die Köpfe blenden gegenläufig.</summary>
        void Swing(bool show)
        {
            open = show;
            view.Run(true);
            dock.Visibility = Visibility.Visible;
            var along = side == "bottom" ? TranslateTransform.YProperty : TranslateTransform.XProperty;
            double far = side == "bottom" ? dock.Height + 40 : side == "left" ? -(dock.Width + 40) : dock.Width + 40;
            if (show) Raise();
            IslandWindow.EdgeSlide(slide, along, show ? 0 : far, !show, () =>
            {
                if (open) return;
                dock.Visibility = Visibility.Hidden;
                view.Run(false);
            });
            tab.IsHitTestVisible = !show;
            tab.BeginAnimation(OpacityProperty, new DoubleAnimation(show ? 0 : 1, TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 1 : 240)));
        }

        // ---------------- Köpfe ----------------
        void Heads(List<OfficePerson> people)
        {
            // Wer etwas braucht oder fertig ist, steht vorn; Subagents zeigen sich über ihren Boss
            bool Asks(OfficePerson p) => p.State == OfficeState.Asking || people.Any(w => w.BossId == p.Id && w.State == OfficeState.Asking);
            var chats = people.Where(p => !p.IsWorker).ToList();
            if (chats.Count > MaxHeads) chats = chats.OrderBy(p => Asks(p) ? 0 : p.State == OfficeState.Queued ? 1 : 2).ToList();
            string key = side + placed + string.Join("|", chats.Select(p => p.Id + p.State + Asks(p)));
            if (key == headKey) return;
            headKey = key;
            heads.Children.Clear();
            heads.Orientation = side == "bottom" ? Orientation.Horizontal : Orientation.Vertical;
            double unit = Math.Max(1, Math.Round(2 / host.OfficePx)) * host.OfficePx;
            for (int i = 0; i < chats.Count && i < MaxHeads; i++)
            {
                var p = chats[i];
                if (Asks(p) && p.State != OfficeState.Asking) p = new OfficePerson { Id = p.Id, Name = p.Name, State = OfficeState.Asking };
                var im = new PixImage();
                im.Show(PixelCards.FaceTab(p), unit);
                im.Margin = i == 0 ? default : side == "bottom" ? new Thickness(6, 0, 0, 0) : new Thickness(0, 6, 0, 0);
                heads.Children.Add(im);
            }
            if (chats.Count > MaxHeads)
            {
                var more = Ui.Text("+" + (chats.Count - (int)MaxHeads), 12, Ui.White);
                more.HorizontalAlignment = HorizontalAlignment.Center;
                more.Margin = new Thickness(4, 4, 4, 0);
                heads.Children.Add(more);
            }
            tab.Padding = side == "bottom" ? new Thickness(7, 4, 7, 4) : new Thickness(4, 7, 4, 7);
            tab.InvalidateMeasure();   // sonst zählt noch die Größe ohne die neuen Köpfe
            tab.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var s = tab.DesiredSize;
            Canvas.SetLeft(tab, side == "left" ? 0 : side == "right" ? Width - s.Width : Math.Round((Width - s.Width) / 2));
            Canvas.SetTop(tab, side == "bottom" ? Height - s.Height : Math.Round((Height - s.Height) / 2));
        }

        // ---------------- Lage ----------------
        void Place()
        {
            var work = host.OfficeArea;
            double px = host.OfficePx;
            string key = host.Settings.OfficeDock + host.Settings.OfficeSize + work + px;
            if (key == placed && view != null) return;
            bool rebuilt = view == null || side != host.Settings.OfficeDock;
            placed = key;
            side = host.Settings.OfficeDock;
            bool vertical = side != "bottom";
            double room = (vertical ? work.Height * 0.86 : work.Width * 0.92) - 2 * Pad;
            // größte ganze Pixelgröße, mit der noch genug Räume zu sehen sind
            int n = Math.Max(1, (int)Math.Round(Math.Max(1, Math.Min(5, host.Settings.OfficeSize)) / px));
            while (n > 1 && room / (n * px) < (vertical ? 158 : 260)) n--;
            double unit = n * px;

            if (rebuilt)
            {
                view?.Stop();
                if (view != null) dock.Children.Remove(view);
                view = new OfficeView(host, vertical, root) { Side = side, Margin = new Thickness(Pad), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
                view.Resized += Arrange;
                view.Menu += Menu;
                dock.Children.Add(view);
                view.Feed();
            }
            view.Snap = px;
            view.SetUnit(unit, (int)(room / unit));
            view.Run(open);
            headKey = "";
            Arrange();
            // Startlage: hinter dem Rand (ohne Fahrt), das Büro klappt danach von selbst auf
            slide.BeginAnimation(TranslateTransform.XProperty, null);
            slide.BeginAnimation(TranslateTransform.YProperty, null);
            slide.X = open || side == "bottom" ? 0 : side == "left" ? -(dock.Width + 40) : dock.Width + 40;
            slide.Y = open || side != "bottom" ? 0 : dock.Height + 40;
            tab.BeginAnimation(OpacityProperty, null);
            tab.Opacity = open ? 0 : 1;
            tab.IsHitTestVisible = !open;
        }

        /// <summary>Fenster und Rahmen an die Größe des Bildes anpassen (Räume kommen dazu oder fallen weg).</summary>
        void Arrange()
        {
            var work = host.OfficeArea;
            double px = host.OfficePx;
            double Whole(double v) => Math.Round(v / px) * px;
            double w = view.Width + 2 * Pad, h = view.Height + 2 * Pad, cardW = 124 * view.Unit, cardH = 150 * view.Unit;
            dock.Width = w; dock.Height = h;
            if (side == "bottom")
            {
                Width = Whole(Math.Min(work.Width, Math.Max(w, cardW) + 80));
                Height = Whole(Math.Min(work.Height - 60, h + cardH + CardGap));
                Left = Whole(work.Left + (work.Width - Width) / 2);
                Top = Whole(work.Bottom - Height);
                Canvas.SetLeft(dock, Whole((Width - w) / 2));
                Canvas.SetTop(dock, Whole(Height - h));
            }
            else
            {
                Width = Whole(Math.Min(work.Width, w + cardW + CardGap + 20));
                Height = Whole(Math.Min(work.Height, Math.Max(h + 120, cardH)));
                Left = Whole(side == "left" ? work.Left : work.Right - Width);
                Top = Whole(work.Top + (work.Height - Height) / 2);
                Canvas.SetLeft(dock, side == "left" ? 0 : Whole(Width - w));
                Canvas.SetTop(dock, Whole((Height - h) / 2));
            }
            root.Width = Width; root.Height = Height;
            headKey = "";
        }

        // ---------------- Rechtsklick ----------------
        bool menuOpen;

        void Menu()
        {
            var cm = new ContextMenu();
            void Item(string text, Action act, bool on = false) { var m = new MenuItem { Header = text, IsChecked = on }; m.Click += (s, e) => act(); cm.Items.Add(m); }
            void Go(string where) { host.Settings.OfficeDock = where; host.Settings.Save(); host.OfficeChanged(); }
            Item(open ? "Einklappen" : "Ausklappen", () => { Fold.Set(!open, DateTime.Now); Step(); });
            cm.Items.Add(new Separator());
            Item("Links", () => Go("left"), side == "left");
            Item("Rechts", () => Go("right"), side == "right");
            Item("Unten", () => Go("bottom"), side == "bottom");
            cm.Items.Add(new Separator());
            Item("Einstellungen", () => host.OpenSetup("claude"));
            Item("Büro am Rand ausschalten", () => Go("off"));
            Ui.StyleMenu(cm);
            cm.Opened += (s, e) => menuOpen = true;
            cm.Closed += (s, e) => menuOpen = false;
            cm.IsOpen = true;
        }

        // ---------------- Bild zum Prüfen ----------------
        /// <summary>Nur dieses Fenster als Bild speichern (kein Bildschirmfoto).</summary>
        public void Snapshot(string path, string bg)
        {
            if (string.IsNullOrEmpty(path) || Width < 20) return;
            double k = 1 / host.OfficePx;
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                var all = new Rect(0, 0, Width, Height);
                if (bg != "none") dc.DrawRectangle(new SolidColorBrush(string.IsNullOrEmpty(bg) ? Color.FromRgb(0x3A, 0x46, 0x66) : (Color)ColorConverter.ConvertFromString(bg)), null, all);
                dc.DrawRectangle(new VisualBrush(root) { Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = all, ViewportUnits = BrushMappingMode.Absolute, Viewport = all }, null, all);
            }
            RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.NearestNeighbor);
            var rt = new RenderTargetBitmap((int)Math.Round(Width * k), (int)Math.Round(Height * k), 96 * k, 96 * k, PixelFormats.Pbgra32);
            rt.Render(dv);
            Shelf.SavePng(rt, path);
        }
    }
}
