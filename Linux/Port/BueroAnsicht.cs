using System;
using System.Collections.Generic;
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
using Avalonia.Platform;
namespace DynamicIsland
{
    /// <summary>Pixelbild, gestochen scharf: Jeder Kunst-Pixel ist ein ganzes Quadrat aus Bildschirm-Pixeln.</summary>
    sealed class PixImage : Image
    {
        WriteableBitmap bmp;

        public PixImage()
        {
            Stretch = Stretch.Fill;
            RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        }

        /// <summary>unit = Kantenlänge eines Kunst-Pixels in WPF-Einheiten.</summary>
        public void Show(PixBuffer b, double unit)
        {
            if (b == null || b.W < 1 || b.H < 1) { Source = null; bmp = null; return; }
            if (bmp == null || bmp.PixelSize.Width != b.W || bmp.PixelSize.Height != b.H)
                Source = bmp = new WriteableBitmap(new PixelSize(b.W, b.H), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
            using (var f = bmp.Lock())
                for (int y = 0; y < b.H; y++) System.Runtime.InteropServices.Marshal.Copy(b.Px, y * b.W, f.Address + y * f.RowBytes, b.W);
            InvalidateVisual();
            Width = b.W * unit;
            Height = b.H * unit;
        }
    }

    /// <summary>
    /// Das Claude-Büro als Bild mit Bedienung: Maus auf einer Figur sagt, was sie macht, Antippen lässt sie präsentieren
    /// oder öffnet ihren Chat. Steckt auf der Seite „Büro“ und, wer mag, im Fenster am Bildschirmrand (BueroFenster.cs).
    /// Hinweis- und Dialogkasten liegen auf der Fläche <c>over</c>, damit sie über das Bild hinausragen können.
    /// </summary>
    public sealed class OfficeView : Canvas
    {
        /// <summary>Neben welchem Rand das Büro klebt: right, left, bottom oder page (Seite in der Island).</summary>
        public string Side = "right";
        public PixelOffice Office { get; }
        /// <summary>Kantenlänge eines Kunst-Pixels in WPF-Einheiten.</summary>
        public double Unit { get; private set; } = 2;
        /// <summary>Kleinster Schritt, auf den Kästen gesetzt werden (ein Bildschirm-Pixel).</summary>
        public double Snap = 1;
        public event Action Resized;
        /// <summary>Rechtsklick auf das Büro.</summary>
        public event Action Menu;

        readonly IslandWindow host;
        readonly Canvas over;
        readonly PixImage picture = new PixImage(), tip = new PixImage { IsHitTestVisible = false }, card = new PixImage();
        readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Render);
        DateTime last = DateTime.UtcNow, cardLeft, cardSince, wantedUntil;
        Point pictureAt, cardAt;   // Avalonia kennt keine Mausfrage außerhalb von Ereignissen
        string tipKey = "", cardId, wanted;
        double cardUnit = 2;
        int cardButton = -1;
        bool live;

        /// <summary>Figur angetippt: true = schon erledigt (die Seite in der Island wählt damit, wen man anschreibt).</summary>
        public Func<OfficePerson, bool> Picked;

        /// <summary>Test-Route: tut so, als läge die Maus auf dieser Figur.</summary>
        public string TestHover;

        /// <summary>Nach jedem Schritt (die Seite in der Island passt damit ihre Größe an).</summary>
        public event Action Ticked;
        /// <summary>Auf der Seite: Größe eines Kunst-Pixels in Hinweis und Dialogkasten (0 = wie im Bild).</summary>
        public double BoxUnit;
        /// <summary>Höhe des Dialogkastens, 0 = keiner offen.</summary>
        public double CardHeight => cardId != null ? card.Height : 0;

        public OfficeView(IslandWindow host, bool vertical, Canvas over, int depth = 0)
        {
            this.host = host;
            this.over = over;
            Office = new PixelOffice(vertical) { Clock = () => host.OfficeNow, Depth = depth };
            Office.SizeChanged += () => { Fit(); Resized?.Invoke(); };
            Children.Add(picture);
            over.Children.Add(tip);
            over.Children.Add(card);
            tip.ZIndex = 5;
            card.ZIndex = 6;
            tip.IsVisible = card.IsVisible = false;
            picture.PointerMoved += (s, e) => pictureAt = e.GetPosition(picture);
            card.PointerMoved += (s, e) => cardAt = e.GetPosition(card);

            WpfEvents.LeftDown(picture, (s, e) => e.Handled = true);
            WpfEvents.LeftUp(picture, (s, e) =>
            {
                e.Handled = true;
                var p = e.GetPosition(picture);
                int more = More(p);
                if (more != 0) Office.Scroll(more * 14); else Click(At(p));
            });
            WpfEvents.RightUp(picture, (s, e) => { if (Menu == null) return; e.Handled = true; Menu(); });
            picture.PointerWheelChanged += (s, e) => { e.Handled = true; Office.Scroll(-Math.Sign(Wpf.WheelDelta(e)) * 14); };
            WpfEvents.LeftDown(card, (s, e) => e.Handled = true);
            WpfEvents.LeftUp(card, (s, e) => { e.Handled = true; ClickCard(ButtonAt(e.GetPosition(card))); });
            over.SizeChanged += (s, e) => { if (cardId != null) Beside(card, cardId, 14); };   // die Seite wächst mit dem Kasten
            timer.Tick += (s, e) => { try { Tick(); Ticked?.Invoke(); } catch (Exception ex) { Program.Log(ex); } };
        }

        /// <summary>Größe eines Kunst-Pixels und größte Länge (Kunst-Pixel), die auf den Platz passt.</summary>
        public void SetUnit(double unit, int maxLength)
        {
            Unit = unit;
            Office.MaxLength = maxLength;
            Fit();
            Paint(true);
        }

        void Fit()
        {
            Width = Office.Picture.W * Unit;
            Height = Office.Picture.H * Unit;
        }

        /// <summary>Zu sehen: zwölf Bilder pro Sekunde, sechs, solange alle nur tippen. Versteckt: nur die Leute mitlaufen lassen, einmal pro Sekunde, ohne zu zeichnen.</summary>
        public void Run(bool visible)
        {
            live = visible;
            timer.Interval = TimeSpan.FromMilliseconds(visible ? 83 : 1000);
            if (!timer.IsEnabled) { last = DateTime.UtcNow; Feed(); Office.Settle(); timer.Start(); }   // nach einer Pause sitzen alle schon
            if (visible) Paint(true);
            else { tip.IsVisible = false; tipKey = ""; }
        }

        public void Stop()
        {
            // zugeklappt, während jemand präsentiert: Wer schon etwas gezeigt hat, stellt sich nicht noch einmal an
            if (cardId != null && (DateTime.UtcNow - cardSince).TotalSeconds > 2.5) host.OfficeSeen(cardId);
            cardId = null;
            timer.Stop();
            over.Children.Remove(tip);
            over.Children.Remove(card);
        }

        public bool Running => timer.IsEnabled;
        public bool Presenting => cardId != null || Office.Presenting != null;
        public bool MouseHere => picture.IsPointerOver || card.IsPointerOver;

        /// <summary>Diesen Chat präsentieren lassen, sobald er ansteht (gleich nach „Claude ist fertig“ dauert das einen Moment).</summary>
        public void Want(string id) { wanted = id; wantedUntil = DateTime.UtcNow.AddSeconds(6); }

        void Wanted()
        {
            if (wanted == null) return;
            if (DateTime.UtcNow > wantedUntil || Presenting) { wanted = null; return; }
            if (Person(wanted) is not { State: OfficeState.Queued } p) return;
            Click(p);
            if (Office.Presenting == p.Id) wanted = null;
        }

        /// <summary>Die Leute aus Claude Code übernehmen.</summary>
        public void Feed()
        {
            Office.Calm = Ui.ReduceMotion;
            Office.Feast = host.OfficeFeast;
            Office.SetPeople(host.OfficePeople());
        }

        void Tick()
        {
            var now = DateTime.UtcNow;
            double dt = Math.Min(1.2, (now - last).TotalSeconds);
            last = now;
            Feed();
            Office.Step(dt);
            if (!live) { if (Presenting) Card(); return; }
            Wanted();
            Hover();
            Paint(false);
            Card();
            // Alle tippen nur, und keine Maus ist da: halb so viele Bilder genügen
            var pace = TimeSpan.FromMilliseconds(Office.Busy || MouseHere || Presenting ? 83 : 166);
            if (timer.Interval != pace) timer.Interval = pace;
        }

        void Paint(bool force)
        {
            if (Office.Draw(force) || force) picture.Show(Office.Picture, Unit);
        }

        // ---------------- Drüberfahren ----------------
        OfficePerson At(Point p) => Office.Hit((int)Math.Floor(p.X / Unit), (int)Math.Floor(p.Y / Unit));
        /// <summary>Pfeil „hier gibt es mehr Räume“: −1 oben oder links, 1 unten oder rechts, 0 = keiner.</summary>
        int More(Point p) => Office.MoreAt((int)Math.Floor(p.X / Unit), (int)Math.Floor(p.Y / Unit));

        void Hover()
        {
            var a = TestHover != null ? Person(TestHover) : picture.IsPointerOver ? At(pictureAt) : null;
            Office.HoverId = a?.Id;
            picture.Cursor = a != null || picture.IsPointerOver && More(pictureAt) != 0 ? new Cursor(StandardCursorType.Hand) : new Cursor(StandardCursorType.Arrow);
            if (a == null || a.Id == Office.Presenting) { if (tipKey != "") { tipKey = ""; tip.IsVisible = false; } return; }
            int workers = host.OfficePeople().Count(p => p.BossId == a.Id);
            string key = a.Id + a.State + a.Name + a.Act + a.Ask + workers + (int)(DateTime.Now - a.Since).TotalMinutes;
            if (key != tipKey) { tipKey = key; tip.Show(PixelCards.Tip(a, workers, DateTime.Now), BoxUnit > 0 ? BoxUnit : Unit); tip.IsVisible = true; }
            if (a.State == OfficeState.Asking) Beside(tip, a.Id, 6);   // die Figur ist groß und spricht: daneben
            else
            {
                var h = Office.Head(a.Id);
                var p = Where(h.X, h.Y - 26 * h.Big - (h.Sit ? 5 : 0));
                Put(tip, p.X - tip.Width / 2, p.Y - tip.Height - 5);
            }
        }

        OfficePerson Person(string id) => host.OfficePeople().FirstOrDefault(p => p.Id == id);
        Point Where(double artX, double artY) => this.TranslatePoint(new Point(artX * Unit, artY * Unit), over) ?? default;

        /// <summary>Kasten neben das Büro setzen, auf der Seite in der Island mitten hinein.</summary>
        void Beside(Control el, string id, double gap)
        {
            var h = Office.Head(id);
            var p = Where(h.X, h.Y - 12 * h.Big);
            Point a = Where(0, 0), b = Where(Office.Picture.W, Office.Picture.H);
            if (Side == "right") Put(el, a.X - el.Width - gap - 9, p.Y - el.Height / 2);
            else if (Side == "left") Put(el, b.X + gap + 9, p.Y - el.Height / 2);
            else if (Side == "bottom") Put(el, p.X - el.Width / 2, a.Y - el.Height - gap - 9);
            else if (ReferenceEquals(el, card)) Put(el, (over.Bounds.Width - el.Width) / 2, (over.Bounds.Height - el.Height) / 2);
            else Put(el, p.X - 18 * Unit - el.Width, p.Y - el.Height / 2);
        }

        void Put(Control el, double x, double y)
        {
            double Fit(double v, double size, double room) => Math.Round(Math.Max(0, Math.Min(room - size, v)) / Snap) * Snap;
            SetLeft(el, Fit(x, el.Width, over.Bounds.Width));
            SetTop(el, Fit(y, el.Height, over.Bounds.Height));
        }

        // ---------------- Antippen und Präsentieren ----------------
        public void Click(OfficePerson a)
        {
            if (a == null) return;
            if (a.State == OfficeState.Queued)
            {
                if (a.Id == Office.Presenting) return;
                Thanks();
                Office.Present(a.Id);
            }
            else if (Picked?.Invoke(a) != true) host.OfficeOpenChat(a);
        }

        /// <summary>„Danke“: der Chat hat präsentiert und geht zurück an seinen Tisch.</summary>
        public void Thanks()
        {
            var id = Office.Presenting ?? cardId;
            CloseCard();
            if (id == null) return;
            Office.Thanks();
            host.OfficeSeen(id);
        }

        void CloseCard()
        {
            cardId = null;
            cardButton = -1;
            card.IsVisible = false;
        }

        void Card()
        {
            var a = Office.Presenting != null && Office.BoardTime >= 0 ? Person(Office.Presenting) : null;
            if (a == null || !live) { if (cardId != null) CloseCard(); return; }
            bool fresh = cardId != a.Id;
            if (fresh) { cardId = a.Id; cardLeft = cardSince = DateTime.UtcNow; }
            cardButton = card.IsPointerOver ? ButtonAt(cardAt) : -1;
            card.Cursor = cardButton >= 0 ? new Cursor(StandardCursorType.Hand) : new Cursor(StandardCursorType.Arrow);
            if (fresh) cardUnit = BoxUnit > 0 ? BoxUnit : Unit;
            card.Show(PixelCards.Card(a, Office.BoardTime, cardButton), cardUnit);
            card.IsVisible = true;
            if (fresh) Beside(card, a.Id, 14);
            // Niemand liest mehr: nach einer Weile von selbst bedanken
            if (MouseHere) cardLeft = DateTime.UtcNow;
            else if ((DateTime.UtcNow - cardLeft).TotalSeconds > 25) Thanks();
        }

        int ButtonAt(Point p)
        {
            var a = cardId != null ? Person(cardId) : null;
            if (a == null) return -1;
            double x = p.X / cardUnit, y = p.Y / cardUnit;
            var all = PixelCards.CardButtons(a);
            for (int i = 0; i < all.Length; i++)
                if (x >= all[i].X && x < all[i].X + all[i].W && y >= all[i].Y && y < all[i].Y + all[i].H) return i;
            return -1;
        }

        public void ClickCard(int button)
        {
            var a = cardId != null ? Person(cardId) : null;
            if (a == null || button < 0) return;
            Thanks();
            if (button == 0) host.OfficeOpenChat(a);
        }
    }
}
