using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>
    /// Die gewohnte Island mit den Farben („Nur Farben“) oder den Animationen eines Spiels. Form, Größe und Aufbau bleiben gleich.
    /// Farben und Regeln: Services/Stilfarben.cs. Läuft ein Zelda-Layout, gilt nichts davon: Es bringt beides selbst mit.
    /// </summary>
    public partial class IslandWindow
    {
        // ---------------- Nur Farben ----------------
        PlainPalette plainPaint;
        string plainKey = "";

        /// <summary>Farben übernehmen; baut nur neu, wenn sich etwas geändert hat.</summary>
        void ApplyPlain()
        {
            var want = LayoutOn || IntroRunning ? null : PlainStyles.Of(Settings.PlainColors);
            string key = want == null ? "" : want.Key + (NotchOn ? "n" : "");
            Ui.Accent = want != null ? PlainC(want.A) : Ui.ParseColor(Settings.AccentColor, Ui.Blue);
            if (key == plainKey) return;
            bool other = plainPaint?.Key != want?.Key;
            plainKey = key; plainPaint = want;
            if (want == null) Ui.SetCards(Ui.CardColor, Ui.CardHoverColor); else Ui.SetCards(PlainC(want.Card), PlainC(want.CardHover));
            LayoutShape(); islandRimKey = null; ApplyIslandRim(); DressRings();
            if (!other || !IsLoaded) return;
            pageCache?.Clear(); RefreshCatsIfChanged(); currentKey = ""; Relayout();   // Akzent und Karten stecken in fertigen Seiten
        }
        static Color PlainC(string hex) => (Color)ColorConverter.ConvertFromString(hex);

        /// <summary>Fläche der gewohnten Island: schwarz oder der dunkle Verlauf. In der Notch beginnt sie schwarz, denn dort liegt der Bildschirmrand.</summary>
        Brush PlainGround(bool? notch = null)
        {
            if (plainPaint == null) return Brushes.Black;
            Color a = PlainC(plainPaint.Ground), b = PlainC(plainPaint.Ground2);
            LinearGradientBrush g;
            if (notch ?? NotchOn)
                g = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Colors.Black, 0), new GradientStop(Colors.Black, .012), new GradientStop(a, .075), new GradientStop(b, 1) }, new Point(0, 0), new Point(0, 380)) { MappingMode = BrushMappingMode.Absolute };
            else g = new LinearGradientBrush(a, b, new Point(.32, 0), new Point(.68, 1));
            g.Freeze();
            return g;
        }

        /// <summary>Kreise, die der Island folgen: ihr Grund und ihr Rand. Die Symbole behalten ihre Farben, sie bedeuten etwas.</summary>
        RingWear PlainWear()
        {
            if (plainPaint == null) return RingWear.Plain;
            var p = plainPaint;
            return Worn("plain|" + p.Key + RingDress.Notch, key =>
            {
                var ground = new LinearGradientBrush(PlainC(p.Ground), PlainC(p.Ground2), new Point(.32, 0), new Point(.68, 1)); ground.Freeze();
                var rim = new SolidColorBrush(PlainC(p.Rim)); rim.Freeze();
                return new RingWear(key) { Ground = ground, Shade = ground, Rim = rim };
            });
        }

        // ---------------- Animationen eines Spiels ----------------
        /// <summary>Spiel, dessen Animationen auf der gewohnten Island laufen; null = ihre eigenen.</summary>
        string PlainAnims => LayoutOn || IntroRunning ? null : PlainStyles.AnimsOf(Settings.PlainAnims);
        bool PlainMoves => !Ui.ReduceMotion && !Ui.Clean && PlainAnims != null;

        /// <summary>Wie weit eine Seite schon aufgedeckt ist, 0 bis 1. Läuft als Animation: So lässt sie sich mittendrin umkehren.</summary>
        static readonly DependencyProperty RevealProperty = DependencyProperty.RegisterAttached("Reveal", typeof(double), typeof(IslandWindow), new PropertyMetadata(1.0, (d, e) =>
        {
            var el = (FrameworkElement)d;
            double w = el.ActualWidth > 1 ? el.ActualWidth : el.Width, h = el.ActualHeight > 1 ? el.ActualHeight : el.Height;
            el.Clip = double.IsNaN(w) || double.IsNaN(h) ? null : Baukasten.Maske((string)el.GetValue(RevealKindProperty), (double)e.NewValue, w, h);
        }));
        static readonly DependencyProperty RevealKindProperty = DependencyProperty.RegisterAttached("RevealKind", typeof(string), typeof(IslandWindow), new PropertyMetadata("kreis"));
        const int RevealMs = 550, HideMs = 240;
        static string RevealOf(string game) => game switch { "wild" or "s-wild" => "streifen", "zwie" => "bloecke", _ => "kreis" };

        /// <summary>Seite aufdecken wie im Spiel: Streifen, Kreis oder Blöcke.</summary>
        void PlainOpen(FrameworkElement page)
        {
            page.SetValue(RevealKindProperty, RevealOf(PlainAnims));
            page.BeginAnimation(RevealProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(RevealMs)) { BeginTime = TimeSpan.FromMilliseconds(40) });
            page.SetValue(RevealProperty, 0.0);
        }

        /// <summary>Und auf demselben Weg wieder zu, von da, wo sie gerade ist.</summary>
        void PlainClose(FrameworkElement page, Action done)
        {
            page.SetValue(RevealKindProperty, RevealOf(PlainAnims));
            var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(HideMs));
            a.Completed += (s, e) => done();
            page.BeginAnimation(RevealProperty, a);
        }

        /// <summary>Hinweis erscheint wie im Spiel: Die Wörter werden getippt, gleiten von rechts herein oder setzen sich aus Blöcken zusammen.</summary>
        void PlainHint(FrameworkElement el)
        {
            string game = PlainAnims;
            if (game == "zwie") { PlainOpen(el); return; }
            Dispatcher.BeginInvoke(new Action(() =>
            {
                int i = 0;
                foreach (var t in PlainTexts(el))
                {
                    var wait = TimeSpan.FromMilliseconds(90 + 110 * i++);
                    if (game is "wild" or "s-wild")
                    {
                        int n = Math.Max(1, Math.Min(26, (t.Text ?? "").Length));
                        double w = t.ActualWidth + 2, h = t.ActualHeight + 4;
                        var clip = new RectangleGeometry(new Rect(-1, -2, 0, h));
                        var type = new RectAnimationUsingKeyFrames { BeginTime = wait };
                        for (int k = 1; k <= n; k++) type.KeyFrames.Add(new DiscreteRectKeyFrame(new Rect(-1, -2, w * k / n, h), TimeSpan.FromMilliseconds(26 * k)));
                        type.Completed += (s, e) => { if (t.Clip == clip) t.Clip = null; };
                        t.Clip = clip;
                        clip.BeginAnimation(RectangleGeometry.RectProperty, type);
                    }
                    else
                    {
                        if (t.RenderTransform != null && t.RenderTransform != Transform.Identity && !t.RenderTransform.Value.IsIdentity) continue;
                        var glide = new TranslateTransform(14, 0);
                        t.RenderTransform = glide;
                        glide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(440)) { BeginTime = wait, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                    }
                }
            }), DispatcherPriority.Loaded);
        }

        /// <summary>Texte eines Hinweises von links nach rechts, ohne Symbole und ohne leere.</summary>
        static IEnumerable<TextBlock> PlainTexts(FrameworkElement root)
        {
            var all = new List<TextBlock>();
            void Walk(DependencyObject at)
            {
                if (at is TextBlock t) { if ((t.Text ?? "").Any(c => c < '\uE000' || c > '\uF8FF') && t.ActualWidth > 0) all.Add(t); return; }
                for (int i = 0, n = VisualTreeHelper.GetChildrenCount(at); i < n; i++) Walk(VisualTreeHelper.GetChild(at, i));
            }
            Walk(root);
            return all.Take(4);
        }

        // ---------------- Kratzbaum ----------------
        /// <summary>Welcher Baum gerade steht (PlainStyles.TreeOf).</summary>
        string CatTreeNow => PlainStyles.TreeOf(Settings.CatTree, LayoutOn ? layoutLook.Style.Key : null, plainPaint?.Key);

        // ---------------- Einstellungen und Test ----------------
        /// <summary>Aus den Einstellungen: sofort übernehmen.</summary>
        public void PlainChanged()
        {
            Settings.Save();
            ApplyPlain();
            RefreshCatsIfChanged();
            if (catOverlay != null && catOverlaySig != CatsSignature()) { currentKey = ""; Relayout(); }   // Seite ist gerade offen: anderer Kratzbaum
        }

        /// <summary>
        /// Test: plain&amp;colors=wild|himmel|zwie|wild:gerudo|off · &amp;anims=wild|himmel|zwie|off · &amp;tree=match|wood · &amp;alert=1 Beispiel-Hinweis
        /// (&amp;why=message) · &amp;light=message|ask|done|error nur das Licht · &amp;open=1 Startseite öffnen.
        /// </summary>
        bool PlainTest(string evt, NameValueCollection q)
        {
            if (evt != "plain") return false;
            if (q["colors"] != null) Settings.PlainColors = PlainStyles.Of(q["colors"])?.Key ?? "";
            if (q["anims"] != null) Settings.PlainAnims = PlainStyles.AnimsOf(q["anims"]) ?? "";
            if (q["tree"] is PlainStyles.Match or PlainStyles.Wood) Settings.CatTree = q["tree"];
            PlainChanged();
            lastActive = DateTime.Now;
            if (tucked) SetTucked(false);
            if (q["open"] == "1") Expand(dashboard);
            if (q["alert"] == "1") PreviewAlert(q["why"] == Lights.Message ? "message" : "claude");
            if (q["light"] != null) PreviewLight("plain", q["light"]);
            return true;
        }
    }
}
