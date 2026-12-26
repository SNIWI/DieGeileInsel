using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace DynamicIsland.Zelda
{
    /// <summary>
    /// Bringt eine Insel ins Fenster: trägt die Zeichnung, gibt den Takt (nur solange sich etwas bewegt),
    /// folgt der Größe der Pille und legt echte Textfelder an ihre Plätze.
    /// </summary>
    public sealed class Buehne : FrameworkElement
    {
        readonly ContainerVisual halt = new ContainerVisual(); readonly ScaleTransform mass = new ScaleTransform(1, 1);
        Insel isl; bool takt; double letzte = -1, rest;
        /// <summary>Vergrößerung der Zeichnung (große Seiten); läuft weich mit.</summary>
        public readonly Feder K = new Feder { V = 1, Z = 1, Antwort = .42, Daempf = 1 };
        /// <summary>Größe der Pille jetzt, in Pixeln der Island. Fehlt sie, federt die Zeichnung selbst.</summary>
        public Func<Size> Pille;
        /// <summary>Halbmesser der Ecken in Maßen der Zeichnung.</summary>
        public readonly Feder Ecke = new Feder { V = 20, Z = 20, Antwort = .42, Daempf = 1 };
        /// <summary>Soll sich Schmuck bewegen (Pulse, Teilchen)? Sonst schläft die Bühne, sobald alles angekommen ist.</summary>
        public Func<bool> Lebt = () => false;
        /// <summary>Hierhin kommen echte Felder; liegt über der Zeichnung.</summary>
        public Canvas Felder; public Action<TextBox> TippenAn; public Action TippenAus;
        /// <summary>Nach jedem Bild (Licht, Kreise …).</summary>
        public event Action<double> Bild;
        /// <summary>Zahl der gemalten Bilder und Rechenzeit in Millisekunden – für Messungen.</summary>
        public int Bilder; public double Zeit;

        public Buehne() { AddVisualChild(halt); halt.Transform = mass; Focusable = false; Unloaded += (s, e) => Schlafe(); Loaded += (s, e) => Wecke(); }
        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => halt;
        protected override Size MeasureOverride(Size s) => new Size(0, 0);

        public Insel Insel
        {
            get => isl;
            set
            {
                if (isl == value) return; halt.Children.Clear(); Raeume(null); isl = value; if (isl == null) { Schlafe(); return; }
                isl.Sende = Sende; isl.FesteForm = Pille != null; isl.Dichte = VisualTreeHelper.GetDpi(this).PixelsPerDip; halt.Children.Add(isl.Wurzel); Schritt(0); Wecke();
            }
        }

        // ---------------- Takt ----------------
        // Schnell: im Bildtakt von Windows, solange Größe oder Inhalt fahren. Sanft: ein eigener Zeitgeber, wenn sich nur noch Schmuck bewegt –
        // wer am Bildtakt hängt, lässt Windows sonst 60-mal in der Sekunde alles neu zusammensetzen, auch ohne Änderung.
        const double SanftSek = 1 / 25.0;
        bool sanft; DispatcherTimer zeitgeber; readonly System.Diagnostics.Stopwatch uhr = new System.Diagnostics.Stopwatch();
        public void Wecke() { if (isl == null || !IsLoaded || takt && !sanft) return; if (sanft) Halte(); takt = true; letzte = -1; CompositionTarget.Rendering += Tick; }
        void Schlafe() { if (!takt) return; takt = false; if (sanft) Halte(); else CompositionTarget.Rendering -= Tick; }
        void Halte() { sanft = false; zeitgeber.Stop(); }
        void Sanft()
        {
            CompositionTarget.Rendering -= Tick; sanft = true;
            if (zeitgeber == null) { zeitgeber = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromSeconds(SanftSek) }; zeitgeber.Tick += SanftTick; }
            uhr.Restart(); zeitgeber.Start();
        }
        void SanftTick(object s, EventArgs e)
        {
            if (!sanft || isl == null) return; double dt = uhr.Elapsed.TotalSeconds; if (dt < SanftSek * .6) return; uhr.Restart();
            if (Muss) { Wecke(); return; }
            Schritt(Math.Min(.08, dt)); if (Lebendig) rest = .15; else if ((rest -= dt) <= 0) Schlafe();
        }
        /// <summary>Nur wecken, wenn sich wirklich etwas bewegt: für Aufrufe, die regelmäßig vorbeikommen.</summary>
        public void Schau() { if (isl != null && !takt && Muss) Wecke(); }
        public bool Wach => takt;
        void Tick(object s, EventArgs e)
        {
            double t = ((RenderingEventArgs)e).RenderingTime.TotalSeconds; if (letzte < 0) { letzte = t; return; }
            double dt = t - letzte; if (dt <= 0) return;
            bool muss = Muss; if (dt < (muss ? 1 / 75.0 : 1 / 32.0)) return;
            letzte = t; bool erstes = isl.T == isl.Seit; Schritt(Math.Min(.05, dt));
            if (erstes) { CompositionTarget.Rendering -= Tick; CompositionTarget.Rendering += Tick; }   // ab jetzt nach der Feder der Island rechnen, sonst hinkt die Form ein Bild hinterher
            if (muss) { rest = .15; return; } if (Lebendig) { rest = .15; Sanft(); } else if ((rest -= dt) <= 0) Schlafe();
        }
        bool Lebendig => Lebt() || isl.Pendelt;
        bool Muss => isl.Laeuft || !K.Ruht || !Ecke.Ruht || Pille != null && Pille() is var p && (Math.Abs(p.Width - war.Width) > .02 || Math.Abs(p.Height - war.Height) > .02);
        Size war;
        /// <summary>Ein Bild rechnen und malen.</summary>
        public void Schritt(double dt)
        {
            if (isl == null) return; long an = System.Diagnostics.Stopwatch.GetTimestamp();
            if (isl.T == isl.Seit) dt = Math.Min(dt, 1 / 60.0);   // Neue Ansicht: Die Form der Island beginnt mit einem kleinen Schritt, der Inhalt darf ihr nicht vorauslaufen
            K.Schritt(dt, true); Ecke.Schritt(dt, true);
            if (Pille != null) { var p = war = Pille(); double k = Math.Max(.05, K.V); isl.W.Setze(p.Width / k); isl.H.Setze(p.Height / k); isl.R_.Setze(Math.Min(Ecke.V, p.Height / k / 2)); }
            isl.Zoom = K.Z; if (mass.ScaleX != K.V) mass.ScaleX = mass.ScaleY = K.V;
            isl.Faehrt = Pille != null && Muss;
            try { isl.Schritt(dt); Bild?.Invoke(dt); isl.Bild(); } catch (Exception ex) { Fehler?.Invoke(ex); }
            LegeFelder(); Bilder++; Zeit += (System.Diagnostics.Stopwatch.GetTimestamp() - an) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        }
        public Action<Exception> Fehler;

        // ---------------- Maus ----------------
        /// <summary>Punkt im Fensterteil → Maße der Zeichnung.</summary>
        public Point Zu(Point p) => new Point(p.X / Math.Max(.05, K.V), p.Y / Math.Max(.05, K.V));
        protected override HitTestResult HitTestCore(PointHitTestParameters h) { if (isl == null) return null; var p = Zu(h.HitPoint); return p.X >= 0 && p.Y >= 0 && p.X <= isl.W.V && p.Y <= isl.H.V || isl.Spiel.Trifft(p) ? new PointHitTestResult(this, h.HitPoint) : null; }

        // ---------------- Echte Felder ----------------
        readonly Dictionary<string, FrameworkElement> da = new Dictionary<string, FrameworkElement>();
        void Raeume(HashSet<string> bleibt) { if (Felder == null) return; foreach (var k in da.Keys.ToArray()) if (bleibt == null || !bleibt.Contains(k)) { if (da[k] is TextBox t && t.IsKeyboardFocused) TippenAus?.Invoke(); Felder.Children.Remove(da[k]); da.Remove(k); } }
        readonly RectangleGeometry form = new RectangleGeometry();
        void LegeFelder()
        {
            if (Felder == null || isl == null || isl.Haengt.Count == 0 && da.Count == 0) return;
            if (Felder.Clip != form) Felder.Clip = form;   // Beim Zuklappen ragt sonst das Büro oder ein Textfeld unten heraus
            var feld = new Rect(0, 0, isl.W.V * K.V, isl.H.V * K.V); if (form.Rect != feld) { form.Rect = feld; form.RadiusX = form.RadiusY = Math.Min(isl.R_.V * K.V, feld.Height / 2); }
            Raeume(new HashSet<string>(isl.Haengt.Select(h => h.Key)));
            foreach (var h in isl.Haengt.ToArray())
            {
                if (!da.TryGetValue(h.Key, out var el) || h.Element != null && el != h.Element)
                {
                    if (el != null) Felder.Children.Remove(el); el = h.Element ?? NeuesFeld(h);
                    if (el.Parent is Panel alt) alt.Children.Remove(el); else if (el.Parent is Decorator d) d.Child = null; else if (el.Parent is ContentControl c) c.Content = null;
                    el.RenderTransformOrigin = new Point(0, 0); Felder.Children.Add(el); da[h.Key] = el;
                }
                // Lage des Platzes in der Zeichnung, samt Verschiebung und Deckkraft aller Ebenen darüber
                var m = Matrix.Identity; double o = 1; for (var k = h.Platz; k != null; k = k.Eltern) { var e = k.Hinein(); if (e.HasInverse) e.Invert(); m.Append(e); o *= k.Opacity; }
                if (h.Box != null && h.Box != isl.Box) o *= R.Klemm(1 - (isl.T - isl.Seit) / .12);
                m.Scale(K.V, K.V); double w = h.Platz.B, hh = h.Platz.H; if (el.Width != w) el.Width = w; if (el.Height != hh) el.Height = hh;
                if (el.RenderTransform is MatrixTransform mt && !mt.IsFrozen) { if (mt.Matrix != m) mt.Matrix = m; } else el.RenderTransform = new MatrixTransform(m);
                if (Math.Abs(el.Opacity - o) > .004) el.Opacity = o; el.IsHitTestVisible = o > .5;
                if (h.Leer != null && el is TextBox tb) { h.Leer.An = tb.Text.Length == 0; if (tb.Tag != h.Eingabe) tb.Tag = h.Eingabe; }
                if (el is TextBox || el is Control) Faerbe(el, h.Platz);
            }
        }
        static void Faerbe(FrameworkElement el, Kn platz) { Brush f = null; for (var k = platz; k != null && f == null; k = k.Eltern) f = k.Farbe; if (f != null && el is Control c && c.Foreground != f) { c.Foreground = f; if (el is TextBox t) t.CaretBrush = f; } }
        TextBox NeuesFeld(Insel.Haenger h)
        {
            var t = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), VerticalContentAlignment = VerticalAlignment.Center, FontSize = h.Platz.GrEcht, FocusVisualStyle = null, Tag = h.Eingabe, SelectionBrush = Brushes.White, SelectionOpacity = .25 };
            var ff = h.Platz.Schriftart; if (ff != null) t.FontFamily = ff;
            t.PreviewMouseLeftButtonDown += (s, e) => TippenAn?.Invoke(t);
            t.TextChanged += (s, e) => { (t.Tag as Eingabe)?.Tippt?.Invoke(t.Text); Wecke(); };
            t.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Return) { e.Handled = true; var w = t.Text.Trim(); if (w.Length == 0) return; t.Text = ""; (t.Tag as Eingabe)?.Sende?.Invoke(w); }
                else if (e.Key == Key.Escape) { e.Handled = true; TippenAus?.Invoke(); }
            };
            return t;
        }
        /// <summary>Text eines Feldes (Knopf „Senden“ neben der Zeile).</summary>
        public void Sende(string key) { if (da.TryGetValue(key, out var el) && el is TextBox t) { var w = t.Text.Trim(); if (w.Length == 0) return; t.Text = ""; (t.Tag as Eingabe)?.Sende?.Invoke(w); } }
        public bool Tippt => da.Values.Any(e => e.IsKeyboardFocusWithin);
    }
}
