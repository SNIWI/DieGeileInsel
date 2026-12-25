using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>
    /// Kleines Ausfalten beim Drüberfahren: Nach kurzem Warten wird aus der Pille eine etwas größere Ansicht mit mehr Angaben,
    /// auf Wunsch mit Knöpfen. Die Daten sind für alle Designs dieselben; die Zelda-Layouts zeichnen sie selbst (Effekte/Zelda/Mehr.cs),
    /// die schwarze Island nimmt PeekView. Die Kreise rechnen von Anfang an mit der größeren Breite, deshalb sortiert sich nichts um.
    /// </summary>
    public partial class IslandWindow
    {
        DispatcherTimer peekTimer;
        bool peekOn, peekTest, contentWasPeek;
        int peekLevelTest;
        PeekView peekView;

        /// <summary>In der Notch öffnet „Maus drauf klappt auf“ gleich die Übersicht, da wäre ein Zwischenschritt nur Zappeln.</summary>
        bool PeekAllowed => PeekLevel > 0 && !(NotchOn && Settings.NotchHoverOpen);
        int PeekLevel => peekLevelTest > 0 ? peekLevelTest : Peek.LevelOf(Settings.PeekLevel);
        bool PeekUp(Activity a) => a != null && !a.IsAlert && expandedAct == null && (peekTest || peekOn && hovering && PeekAllowed);
        static bool PeekMusic(Activity a) => a is MediaActivity || a is SpotifyActivity || a is PeekDemoActivity { Music: true };
        /// <summary>So breit kann die kleine Ansicht werden; die Kreise bekommen ihren Platz danach.</summary>
        double PeekReserve(Activity a) => !peekTest && !PeekAllowed || a != null && a.IsAlert ? 0 : MehrDaten.Mass(PeekMusic(a), PeekLevel).W;

        /// <summary>Maus auf der Island oder wieder weg. Relayout folgt danach.</summary>
        void PeekHover(bool over)
        {
            peekTimer?.Stop();
            if (!over) { peekOn = false; return; }
            if (!PeekAllowed || expandedAct != null) return;
            double wait = Peek.Wait(Settings.PeekDelay);
            if (wait <= 0) { peekOn = true; return; }
            if (peekTimer == null) { peekTimer = new DispatcherTimer(); peekTimer.Tick += (s, e) => PeekStart(); }
            peekTimer.Interval = TimeSpan.FromSeconds(wait);
            peekTimer.Start();
        }
        void PeekStart()
        {
            peekTimer.Stop();
            if (!hovering || mouseDown || rightDown || dragging || expandedAct != null || !PeekAllowed) return;
            peekOn = true;
            UpdateHoverScale();   // statt des Zooms geht sie jetzt auf
            Relayout();
        }

        /// <summary>Größe für Relayout in der schwarzen Island. false = es bleibt bei der gewohnten kleinen Ansicht.</summary>
        bool PeekSize(Activity show, ref double w, ref double h)
        {
            if (!PeekUp(show) || LayoutOn && !LayoutSkips(show)) return false;
            var m = PeekOf(show);
            if (m == null) return false;
            var (pw, ph) = MehrDaten.Mass(PeekMusic(show), m.Stufe);
            w = Math.Max(w, pw); h = ph;
            return true;
        }
        FrameworkElement BuildPeek(Activity a)
        {
            var (pw, ph) = MehrDaten.Mass(PeekMusic(a), PeekLevel);
            peekView = new PeekView(this) { Width = Math.Max(pw, a.CompactWidth), Height = ph };
            peekView.Set(PeekOf(a), PeekMusic(a) ? PeekPlayer(a) : null, a == clock);
            return peekView;
        }
        /// <summary>Aus dem Haupttakt: Zeiten und Werte nachziehen.</summary>
        void PeekTick()
        {
            if (!contentWasPeek || peekView == null || currentAct == null) return;
            try { if (PeekOf(currentAct) is { } m) peekView.Set(m, PeekMusic(currentAct) ? PeekPlayer(currentAct) : null, currentAct == clock); }
            catch (Exception ex) { Program.Log(ex); }
        }

        // ---------------- Daten ----------------
        MehrDaten PeekOf(Activity a)
        {
            if (a == null) return null;
            int level = PeekLevel; bool knobs = level == 2;
            MehrDaten m;
            if (a == clock) { m = PeekClock(level); m.Stufe = level; return m; }
            if (PeekMusic(a))
            {
                var p = PeekPlayer(a);
                m = new MehrDaten { Z = "musik", Wert = p?.Pos, Titel = p?.Titel ?? "", Text = p?.Wer ?? "" };
                if (knobs && p != null) m.Knoepfe.AddRange(new[] { new Feld { Z = "spulrueck", Tipp = p.Zurueck }, new Feld { Z = p.Spielt ? "pause" : "spiel", Tipp = p.Pause }, new Feld { Z = "spulvor", Tipp = p.Weiter } });
            }
            else
            {
                m = null;
                try { m = a.Mehr(knobs); } catch (Exception ex) { Program.Log(ex); }
                if (m == null)
                {
                    var h = LayoutHint(a);
                    m = new MehrDaten { Titel = h.Wer ?? "", Text = h.Text ?? "", Wert = h.Wert, Z = h.Z, Bild = h.Bild, Farbe = h.Farbe };
                    if (knobs) try { if (a.Layout()?.Bloecke.OfType<Knoepfe>().FirstOrDefault() is { } k) m.Knoepfe.AddRange(k.Felder.Where(f => f.Tipp != null).Take(3)); } catch (Exception ex) { Program.Log(ex); }
                }
            }
            m.Knoepfe.RemoveAll(f => f?.Tipp == null);
            m.Stufe = knobs && m.Knoepfe.Count > 0 ? 2 : 1;
            return m;
        }

        MusikDaten PeekPlayer(Activity a) => a is PeekDemoActivity d ? d.Sample : LayoutPlayer();
        MusikDaten LayoutPlayer()
        {
            var m = Media;
            if (m == null || !m.ShouldShow || Demo) return null;
            bool len = m.Duration > TimeSpan.Zero;
            return new MusikDaten
            {
                Titel = m.Title, Wer = m.Artist, Spielt = m.Playing, Bild = m.Art, Zeit = LayoutTime(m.Position), Laenge = len ? LayoutTime(m.Duration) : "",
                Rest = len && m.Duration > m.Position ? "−" + LayoutTime(m.Duration - m.Position) : "", Pos = len ? R.Klemm(m.Position.TotalSeconds / m.Duration.TotalSeconds) : 0,
                Zurueck = m.Previous, Weiter = m.Next, Pause = m.PlayPause, Springe = m.Seek
            };
        }

        string PeekBattery => !HasBattery || BatteryPct < 0 ? "" : Peek.Battery(OnAc, Power.TimeLeft, Power.TimeToFull);
        bool PeekHasWeather => Weather != null && Weather.HasData && Settings.WeatherEnabled;
        /// <summary>„Regen ab 17 Uhr“, sonst wie es gerade ist („bewölkt“).</summary>
        internal string PeekWeather()
        {
            if (!PeekHasWeather) return "";
            var w = Weather; string s = Peek.Change(w.Code, (w.AllHours.Count > 0 ? w.AllHours : w.Hours).Select(x => (x.Time, x.Code)), DateTime.Now);
            return s != "" ? s : WeatherService.Text(w.Code) ?? "";
        }

        MehrDaten PeekClock(int level)
        {
            var now = DateTime.Now; bool akku = HasBattery && BatteryPct >= 0;
            MehrZeile Akku() => akku ? new MehrZeile { A = BatteryPct + " %", B = PeekBattery, Z = "akku", Geh = "s:battery" } : null;
            MehrZeile Datum() => new MehrZeile { A = now.ToString("dddd", Ui.De), B = now.ToString("d. MMMM", Ui.De), C = "KW " + ISOWeek.GetWeekOfYear(now), Z = "kalender", Geh = "s:calendar" };
            MehrZeile Wetter()
            {
                if (!PeekHasWeather) return null;
                var t = Weather.Days.FirstOrDefault();
                return new MehrZeile { A = WeatherService.Deg(Weather.Temp), B = PeekWeather(), C = t == null ? "" : WeatherService.Deg(t.Min) + " bis " + WeatherService.Deg(t.Max), Z = PeekWeather().StartsWith("Regen") ? "farbe" : "sonne", Geh = "wetter" };
            }
            MehrZeile Termin()
            {
                if (Demo) return new MehrZeile { A = "15:30", B = "Zahnarzt", C = "in 28 Min.", Z = "kalender", Geh = "s:calendar" };
                var e = Calendar?.Upcoming(12, 36).FirstOrDefault(x => !x.AllDay && x.Start > now);
                return e == null ? null : new MehrZeile { A = (e.Start.Date == now.Date ? "" : "morgen ") + e.Start.ToString("H:mm"), B = Ui.OneLine(e.Title) ?? "", C = LayoutTexte.Bis(e.Start, now), Z = "kalender", Geh = "s:calendar" };
            }
            MehrZeile Gruss() => SeasonGreeting is string g ? new MehrZeile { A = g, Z = "stern", Geh = "s:calendar" } : null;
            string line = Peek.LineOf(Settings.PeekLine);
            var first = (line == "wetter" ? Wetter() : line == "akku" ? Akku() : line == "datum" ? Datum() : Termin()) ?? Gruss() ?? Datum();
            var second = level == 2 ? line == "akku" && akku ? Termin() ?? Datum() : Akku() ?? Wetter() ?? Datum() : null;
            return new MehrDaten { Zeile = first, Zweite = second };
        }

        /// <summary>Seite zu einer Zeile öffnen („s:calendar“, „wetter“).</summary>
        internal void PeekGo(string go) { if (go != null) OpenPage(go == "wetter" ? "weather" : go.StartsWith("s:") ? go.Substring(2) : go); }

        /// <summary>Knopf gedrückt: gleich nachziehen, nicht erst beim nächsten Takt.</summary>
        internal void PeekNow() { PeekTick(); LayoutNeu(); }

        DispatcherTimer peekShow;
        /// <summary>Einstellung geändert: ein paar Sekunden vormachen, ohne dass die Maus auf der Island steht.</summary>
        public void PeekPreview()
        {
            peekShow?.Stop();
            peekTest = Peek.LevelOf(Settings.PeekLevel) > 0; lastActive = DateTime.Now; if (tucked) SetTucked(false);
            currentKey = ""; Relayout();
            if (!peekTest) return;
            peekShow = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            peekShow.Tick += (s, e) => { peekShow.Stop(); peekTest = false; Relayout(); };
            peekShow.Start();
        }

        // ---------------- Prüfen ----------------
        /// <summary>
        /// /test?event=peek[&amp;on=0|1][&amp;level=some|more][&amp;kind=uhr|musik|timer|claude][&amp;line=…] faltet die Island aus, ohne dass eine Maus darauf steht.
        /// </summary>
        bool PeekTestRoute(string evt, System.Collections.Specialized.NameValueCollection q)
        {
            if (evt != "peek") return false;
            foreach (var d in activities.OfType<PeekDemoActivity>().ToList()) if (q["kind"] != null || q["on"] == "0") RemoveInternal(d);
            peekLevelTest = q["on"] == "0" ? 0 : q["level"] == null ? peekLevelTest : Peek.LevelOf(q["level"]);
            if (Peek.Lines.Any(l => l.Key == q["line"])) Settings.PeekLine = q["line"];
            peekTest = q["on"] != "0" && q["on"] != "small";
            if (q["kind"] is "musik" or "timer" or "claude") Add(new PeekDemoActivity(q["kind"]) { Host = this });
            lastActive = DateTime.Now; if (tucked) SetTucked(false);
            Relayout();
            return true;
        }
    }

    /// <summary>Beispiel für das Ausfalten: erfundene Musik, Timer oder Claude (Test-Route „peek“ und Vorschau in den Einstellungen).</summary>
    public sealed class PeekDemoActivity : Activity
    {
        readonly string kind; readonly DateTime at = DateTime.Now;
        public bool Music => kind == "musik";
        public readonly MusikDaten Sample;
        public PeekDemoActivity(string kind)
        {
            this.kind = kind; Id = "demo-peek"; Priority = 90; ExpiresAt = DateTime.Now.AddSeconds(40);
            Action no = () => { };
            Sample = new MusikDaten { Titel = "Nachtflug", Wer = "Die Lampions", Zeit = "1:24", Laenge = "3:41", Rest = "−2:17", Pos = .38, Spielt = true, Zurueck = no, Weiter = no, Pause = no, Springe = _ => { } };
        }
        public override double CompactWidth => 230;
        public override FrameworkElement BuildCompact() => Ui.Row3(Ui.Glyph("\uE916", 14, Ui.Br(Ui.Orange)), Ui.Text(kind == "claude" ? "Claude" : Music ? Sample.Titel : "Timer", 13.5, Ui.White, true, true), Ui.Text(Music ? "1:24" : "7:35", 12.5, Ui.Dim, false, true), new Thickness(14, 0, 16, 0));
        public override HinweisDaten Kurz() => new HinweisDaten { Z = kind == "claude" ? "claude" : "uhr", Wer = kind == "claude" ? "Claude" : "Timer", Text = kind == "claude" ? "4:10" : "7:35", Wert = kind == "claude" ? null : .62, Farbe = kind == "claude" ? ClaudeActivity.DoneColor() : Ui.Orange };
        public override MehrDaten Mehr(bool knoepfe)
        {
            Action no = () => { };
            if (kind == "claude")
            {
                var m = new MehrDaten { Titel = "Schreibt die Antwort", Text = "12 Aktionen, seit 4:10", Fuss = "Meine Webseite", Z = "claude", Farbe = ClaudeActivity.DoneColor() };
                if (knoepfe) m.Knoepfe.Add(new Feld { Z = "link", T = "Chat öffnen", Tipp = no });
                return m;
            }
            var t = new MehrDaten { Zahl = "7:35", Titel = "Timer", Text = "von 20 Min.", Fuss = "bis 15:09 Uhr", Wert = .62, Z = "uhr", Farbe = Ui.Orange };
            if (knoepfe) t.Knoepfe.AddRange(new[] { new Feld { Z = "plus", T = "1 Min", Tipp = no }, new Feld { Z = "pause", T = "Pause", Tipp = no }, new Feld { Z = "weg", Tipp = no } });
            return t;
        }
    }

    /// <summary>Die ausgefaltete Ansicht der schwarzen Island. Bleibt der Aufbau gleich, ändern sich nur Texte und Werte.</summary>
    sealed class PeekView : Grid
    {
        readonly IslandWindow host; string plan; readonly List<Action<MehrDaten, MusikDaten>> live = new List<Action<MehrDaten, MusikDaten>>();
        public PeekView(IslandWindow host) { this.host = host; }

        public void Set(MehrDaten m, MusikDaten p, bool clock)
        {
            if (m == null) return;
            string now = string.Join("|", m.Stufe, clock, p != null, p?.Laenge != "", p?.Bild?.GetHashCode(), m.Zahl != "", m.Wert != null, m.Bild?.GetHashCode(), m.Z, m.Farbe, m.Zeile?.Geh, m.Zweite?.Geh, m.Zeile?.Z, m.Fuss != "", string.Join(",", m.Knoepfe.Select(k => k.Z + k.T)));
            if (now != plan) { plan = now; Children.Clear(); live.Clear(); if (clock) Clock(m); else if (p != null) Music(m, p); else if (m.Zahl != "") Number(m); else Plain(m); }
            knobs = m.Knoepfe;
            foreach (var f in live) f(m, p);
        }
        List<Feld> knobs = new List<Feld>();   // immer die frischen Aktionen, auch wenn der Aufbau bleibt

        static readonly Brush Track = Ui.Br(Color.FromRgb(0x3a, 0x3a, 0x3c));
        /// <summary>Text mit linker Kante bei x (oder rechter bei -x) und Oberkante y.</summary>
        TextBlock T(double x, double y, double px, Brush b, bool bold, Func<MehrDaten, MusikDaten, string> text, double max = 0)
        {
            var t = Ui.Text("", px, b, bold, true);
            t.LineHeight = px * 1.25; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; t.TextTrimming = TextTrimming.CharacterEllipsis; t.TextWrapping = TextWrapping.NoWrap;
            t.HorizontalAlignment = x < 0 ? HorizontalAlignment.Right : HorizontalAlignment.Left; t.VerticalAlignment = VerticalAlignment.Top; t.Margin = x < 0 ? new Thickness(0, y, -x, 0) : new Thickness(x, y, 0, 0);
            if (max > 0) t.MaxWidth = max;
            live.Add((m, p) => { string s = text(m, p) ?? ""; if (t.Text != s) t.Text = s; });
            Children.Add(t); return t;
        }
        /// <summary>Fetter und leiser Teil in einer Zeile, auf Wunsch zum Antippen.</summary>
        void Line(double x, double y, double px, double max, Func<MehrDaten, MehrZeile> of, bool allBold)
        {
            var t = Ui.Text("", px, Ui.White, true, true); t.LineHeight = px * 1.3; t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxWidth = max; t.HorizontalAlignment = HorizontalAlignment.Left; t.VerticalAlignment = VerticalAlignment.Top; t.Margin = new Thickness(x, y, 0, 0);
            Run a = new Run(), b = new Run(); if (!allBold) { b.Foreground = Ui.Dim; b.FontWeight = FontWeights.Normal; } t.Inlines.Clear(); t.Inlines.Add(a); t.Inlines.Add(b);
            string go = null;
            live.Add((m, p) => { var z = of(m); string s = z?.A ?? "", u = string.IsNullOrEmpty(z?.B) ? "" : "  " + z.B; if (a.Text != s) a.Text = s; if (b.Text != u) b.Text = u; go = z?.Geh; });
            Children.Add(t);
            var hit = new Border { Background = Brushes.Transparent, Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(x - 24, y - 3, 0, 0), Height = px * 1.3 + 6, Width = max + 24 };
            hit.MouseEnter += (s, e) => { Ui.Fade(t, .75, 120); }; hit.MouseLeave += (s, e) => { Ui.Fade(t, 1, 160); };
            hit.MouseLeftButtonDown += (s, e) => e.Handled = true;
            hit.MouseLeftButtonUp += (s, e) => { e.Handled = true; host.PeekGo(go); };
            Children.Add(hit);
        }
        static System.Windows.Shapes.Path Draw(string name, double size, Brush b, double thick = 2)
        {
            bool full = name is "spiel" or "spulvor" or "spulrueck";
            return new System.Windows.Shapes.Path { Data = Geometry.Parse(Zeichen.Linie(name)), Stroke = b, Fill = full ? b : null, StrokeThickness = thick, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Width = 24, Height = 24, LayoutTransform = new ScaleTransform(size / 24, size / 24), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        }
        void Icon(string name, double x, double y, double size, Brush b) { var p = Draw(name, size, b); p.Margin = new Thickness(x, y, 0, 0); Children.Add(p); }
        void Picture(ImageSource src, double x, double y, double size)
        {
            var r = new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size * .24), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(x, y, 0, 0) };
            r.Background = src != null ? new ImageBrush(src) { Stretch = Stretch.UniformToFill } : new LinearGradientBrush(new GradientStopCollection { new GradientStop(Ui.Orange, 0), new GradientStop(Color.FromRgb(0xbf, 0x5a, 0xf2), .6), new GradientStop(Color.FromRgb(0x0a, 0x84, 0xff), 1) }, 50);
            Children.Add(r);
        }
        void Bar(double x, double y, double w, Brush b, Func<MehrDaten, MusikDaten, double> value)
        {
            var fill = new Border { Background = b, CornerRadius = new CornerRadius(2.5), HorizontalAlignment = HorizontalAlignment.Left, Height = 5 };
            Children.Add(new Border { Width = w, Height = 5, CornerRadius = new CornerRadius(2.5), Background = Track, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(x, y, 0, 0), Child = fill });
            live.Add((m, p) => fill.Width = Math.Max(5, w * R.Klemm(value(m, p))));
        }
        double Knobs(MehrDaten m, double x, double y, double end)
        {
            for (int i = 0; i < m.Knoepfe.Count; i++)
            {
                int n = i; var f = m.Knoepfe[i]; bool word = !string.IsNullOrEmpty(f.T);
                var inner = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; var icon = Draw(f.Z, 13, Ui.White, 2.2); icon.VerticalAlignment = VerticalAlignment.Center; inner.Children.Add(icon);
                if (word) { var t = Ui.Text(f.T, 12, Ui.White, true); t.Margin = new Thickness(5, 0, 0, 0); t.VerticalAlignment = VerticalAlignment.Center; inner.Children.Add(t); }
                inner.Measure(new Size(double.PositiveInfinity, 26)); double w = word ? Math.Ceiling(inner.DesiredSize.Width) + 22 : 38;
                if (x + w > end) break;
                var scale = new ScaleTransform(1, 1); var b = new Border { Width = w, Height = 26, CornerRadius = new CornerRadius(13), Background = Ui.GlassFill, BorderBrush = Ui.GlassRim, BorderThickness = new Thickness(.8), Cursor = Cursors.Hand, Child = inner, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(x, y, 0, 0), RenderTransform = scale, RenderTransformOrigin = new Point(.5, .5) };
                b.MouseEnter += (s, e) => Ui.Fade(b, .8, 120); b.MouseLeave += (s, e) => { Ui.Fade(b, 1, 160); Ui.Press(scale, 1, 300, new SpringEase()); };
                b.MouseLeftButtonDown += (s, e) => { e.Handled = true; Ui.Press(scale, .92, 90, null); };
                b.MouseLeftButtonUp += (s, e) => { e.Handled = true; Ui.Press(scale, 1, 300, new SpringEase()); if (n < knobs.Count) { try { knobs[n].Tipp?.Invoke(); } catch (Exception ex) { Program.Log(ex); } host.Dispatcher.BeginInvoke(new Action(host.PeekNow), DispatcherPriority.Background); } };
                Children.Add(b); x += w + 6;
            }
            return x;
        }

        void Clock(MehrDaten m)
        {
            bool two = m.Stufe == 2; double w = Width; var orange = Ui.Br(Ui.Orange);
            T(18, two ? 9 : 7, two ? 24 : 20, Ui.White, true, (d, p) => ClockFormat.Time(host.Settings, DateTime.Now));
            T(-18, two ? 9 : 7, 12.5, Ui.White, true, (d, p) => host.SeasonGreeting ?? DateTime.Now.ToString("ddd, d. MMM", Ui.De), w - 118);
            T(-18, two ? 26 : 23, 11.5, Ui.Dim, false, (d, p) => { string q = host.PeekWeather(); return q != "" ? WeatherService.Deg(host.Weather.Temp) + ", " + q : host.HasBattery && host.BatteryPct >= 0 && !two ? host.BatteryPct + " %" : ""; }, w - 118);
            if (m.Zeile == null) return;
            Icon(m.Zeile.Z, 18, two ? 48 : 38.5, 15, orange);
            Line(38, two ? 47 : 37.5, 13, w - 38 - (two ? 92 : 16), d => d.Zeile, true);
            if (!two) return;
            T(-18, 47.5, 12, Ui.Dim, false, (d, p) => d.Zeile?.C, 78);
            if (m.Zweite == null) return;
            Icon(m.Zweite.Z, 18, 69, 15, m.Zweite.Z == "akku" ? Ui.Br(Ui.Green) : orange);
            Line(38, 68, 13, w - 54, d => d.Zweite, false);
        }
        void Music(MehrDaten m, MusikDaten p)
        {
            bool two = m.Stufe == 2; double g = two ? 48 : 44, x = g + 20, w = Width; Picture(p.Bild, 10, 10, g);
            T(x, 8, 14, Ui.White, true, (d, q) => q?.Titel, w - x - 16); T(x, 25, 12, Ui.Dim, false, (d, q) => q?.Wer, w - x - 16);
            if (p.Laenge != "") { Bar(x, two ? 50 : 48, w - g - 74, Ui.White, (d, q) => q?.Pos ?? 0); T(-16, two ? 45 : 43, 11.5, Ui.Dim, false, (d, q) => q?.Rest); }
            if (two) Knobs(m, x, 64, w - 10);
        }
        void Number(MehrDaten m)
        {
            var b = Ui.Br(m.Farbe ?? Ui.Orange); bool two = m.Stufe == 2; double w = Width;
            if (m.Wert != null) { var ring = new TimerRing(42, 4, m.Farbe ?? Ui.Orange) { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(11, 11, 0, 0) }; Children.Add(ring); live.Add((d, p) => ring.Set(d.Wert ?? 0, false)); }
            T(66, 7, 23, b, true, (d, p) => d.Zahl); T(66, 37, 12.5, Ui.Dim, false, (d, p) => d.Fuss, w - 82);
            T(-18, 9, 14, Ui.White, true, (d, p) => d.Titel, 100); T(-18, 27, 11.5, Ui.Dim, false, (d, p) => d.Text, 100);
            if (two) Knobs(m, 66, 60, w - 10);
        }
        void Plain(MehrDaten m)
        {
            bool two = m.Stufe == 2, third = m.Wert != null || m.Fuss != "" && !two; double w = Width, y = third || two ? 8 : 14; var b = Ui.Br(m.Farbe ?? Ui.Orange);
            if (m.Bild != null) Picture(m.Bild, 12, 12, 34); else Icon(m.Z, 14, third || two ? 14 : 18, 28, b);
            T(56, y, 14, Ui.White, true, (d, p) => d.Titel, w - 72); T(56, y + 18, 12, Ui.Dim, false, (d, p) => d.Text, w - 72);
            if (m.Wert != null) Bar(56, two ? 47 : 48, w - 74, b, (d, p) => d.Wert ?? 0); else if (third) T(56, 43, 11.5, Ui.Dim, false, (d, p) => d.Fuss, w - 72);
            if (two) { double x = Knobs(m, 56, m.Wert != null ? 61 : 55, w - 10); if (m.Fuss != "" && w - x > 40) T(-18, m.Wert != null ? 66 : 60, 12, Ui.Dim, false, (d, p) => d.Fuss, w - x - 22); }
        }
    }
}
