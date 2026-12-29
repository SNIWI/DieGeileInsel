using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Die Regeln, nach denen sich Island UND Kreise bewegen – nur hier, damit beides gleich aussieht (SPEZIFIKATION 8.14).
    /// Größe: ShapeMotion · Inhalt wechseln: FadeOutMs/FadeInMs/FadeWaitMs · Hinweis gleitet herein: SlideIn ·
    /// Verstecken: TuckMs/TuckEase · Zoom beim Drüberfahren: HoverZoom · Licht und Hüpfen: FxStage.
    /// </summary>
    public partial class IslandWindow
    {
        /// <summary>Inhalt wechseln: der alte ist schnell weg, der neue kommt gleich danach.</summary>
        const int FadeOutMs = 110, FadeInMs = 240, FadeWaitMs = 110;

        // ---------------- Größe ----------------
        /// <summary>
        /// Breite und Höhe einer schwarzen Form (Island oder Kreis). Normal: echte Feder, die Position und Schwung behält.
        /// Clean: 460 ms weich abbremsen. Notch: erst breiter, dann tiefer – zurück umgekehrt.
        /// smooth = ohne Nachfedern (Hinweise und alles, was auf Kreisgröße zurückgeht).
        /// </summary>
        internal sealed class ShapeMotion
        {
            readonly IslandWindow host;
            readonly Border el;
            readonly Func<double, Thickness> place;   // Kreise: der Platz neben der Island wächst im selben Takt mit
            readonly Func<Thickness, double> placed;
            public FluidSpring W, H;
            FluidSpring g;

            public ShapeMotion(IslandWindow host, Border el, Func<double, Thickness> place = null, Func<Thickness, double> placed = null)
            {
                this.host = host; this.el = el; this.place = place; this.placed = placed;
            }

            /// <summary>Dauer außerhalb der Feder.</summary>
            public static int Ms(bool smooth) => Ui.Clean ? 460 : smooth ? 420 : 580;
            public static IEasingFunction SmoothEase => Ui.Clean ? new QuinticEase { EasingMode = EasingMode.EaseOut } : new CubicEase { EasingMode = EasingMode.EaseOut };

            double NowW { get { double v = el.Width; return double.IsNaN(v) ? el.ActualWidth : v; } }
            double NowH { get { double v = el.Height; return double.IsNaN(v) ? el.ActualHeight : v; } }
            double NowGap => placed(el.Margin);

            public void To(double w, double h, bool smooth, double? gap = null)
            {
                if (host.FluidSize) { Spring(w, h, smooth, gap); return; }
                Stop();
                if (Ui.Clean) smooth = true;   // Clean: nie federn
                // Kreise folgen „Animationen aus“ in Windows ganz, die Island blendet dann nur ohne Schwung um
                var d = TimeSpan.FromMilliseconds(Ui.ReduceMotion && place != null ? 1 : Ms(smooth));
                // Notch: wie eine echte Notch erst breiter, dann nach unten aus dem Rand heraus – beim Schrumpfen
                // umgekehrt erst nach oben in den Rand zurück, dann schmaler (Island: beides gleichzeitig)
                TimeSpan wDelay = TimeSpan.Zero, hDelay = TimeSpan.Zero;
                if (host.NotchOn && !Ui.ReduceMotion)
                {
                    if (h > NowH + 0.5) hDelay = TimeSpan.FromMilliseconds(70);
                    else if (h < NowH - 0.5) wDelay = TimeSpan.FromMilliseconds(90);
                }
                el.BeginAnimation(WidthProperty, new DoubleAnimation(w, d) { BeginTime = wDelay, EasingFunction = smooth ? SmoothEase : EaseFor(NowW, w) });
                el.BeginAnimation(HeightProperty, new DoubleAnimation(h, d) { BeginTime = hDelay, EasingFunction = smooth ? SmoothEase : EaseFor(NowH, h) });
                if (gap.HasValue) el.BeginAnimation(MarginProperty, new ThicknessAnimation(place(gap.Value), d) { BeginTime = wDelay, EasingFunction = SmoothEase });
            }

            /// <summary>Per Feder: übernimmt die aktuelle Größe samt Tempo, auch mitten aus einer alten Animation.</summary>
            public void Spring(double w, double h, bool smooth, double? gap = null)
            {
                W ??= new FluidSpring(NowW, v => el.Width = Math.Max(place != null ? 0 : 1, v));
                H ??= new FluidSpring(NowH, v => el.Height = Math.Max(1, v));
                Free(W, WidthProperty, NowW);
                Free(H, HeightProperty, NowH);
                // beim starken Schrumpfen nicht unter null schwingen, „smooth“ ohne Nachfedern
                W.Damping = smooth || (W.Value - w) * 0.08 >= w - 1 ? 1.0 : 0.78;
                H.Damping = smooth || (H.Value - h) * 0.08 >= h - 1 ? 1.0 : 0.78;
                W.Response = H.Response = smooth ? 0.38 : 0.42;
                W.SetTarget(w);
                H.SetTarget(h);
                if (!gap.HasValue) return;
                g ??= new FluidSpring(NowGap, v => el.Margin = place(v));
                if (!g.Running) { g.Value = NowGap; g.Velocity = 0; el.Margin = place(g.Value); el.BeginAnimation(MarginProperty, null); }
                g.Damping = 1.0;
                g.Response = W.Response;
                g.SetTarget(gap.Value);
            }

            /// <summary>Lief noch eine alte Animation (z. B. aus Clean)? Genau dort weitermachen.</summary>
            void Free(FluidSpring s, DependencyProperty prop, double now)
            {
                if (s.Running) return;
                s.Value = now > 0 || place != null ? now : s.Target;
                s.Velocity = 0;
                el.SetValue(prop, s.Value);
                el.BeginAnimation(prop, null);
            }

            public void Stop() { W?.Stop(); H?.Stop(); g?.Stop(); }

            /// <summary>Sofort an eine Stelle setzen (Startpunkt beim Erscheinen).</summary>
            public void Jump(double w, double h, double gap)
            {
                Stop();
                foreach (var p in new[] { WidthProperty, HeightProperty, MarginProperty }) el.BeginAnimation(p, null);
                el.Width = w; el.Height = h; el.Margin = place(gap);
            }
        }

        ShapeMotion pillMotion;
        FluidSpring sizeW => pillMotion?.W;
        FluidSpring sizeH => pillMotion?.H;

        // ---------------- Hinweise gleiten herein ----------------
        /// <summary>Hinweis „Schieben“: Der Inhalt gleitet sanft herein. Notch Mitte: von oben aus dem Bildschirmrand; Ecke: von der Ecke her; Island: von links.</summary>
        void SlideIn(FrameworkElement el)
        {
            if (Ui.AlertMotion != "slide" || Ui.ReduceMotion) return;
            string side = NotchCornerSide;
            bool down = NotchOn && side == "center";
            double from = down ? -18 : side == "right" ? 26 : -26;
            var st = new TranslateTransform(down ? 0 : from, down ? from : 0);
            el.RenderTransform = st;
            st.BeginAnimation(down ? TranslateTransform.YProperty : TranslateTransform.XProperty, new DoubleAnimation(from, 0, TimeSpan.FromMilliseconds(440))
            {
                BeginTime = TimeSpan.FromMilliseconds(60),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        }

        // ---------------- Zoom beim Drüberfahren ----------------
        void HoverZoom(ScaleTransform t, bool on)
        {
            DoubleAnimation To(double v) => new DoubleAnimation(v, TimeSpan.FromMilliseconds(250)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            // Notch: schaut ein Stück weiter aus dem Rand heraus (mehr nach unten als in die Breite)
            t.BeginAnimation(ScaleTransform.ScaleXProperty, To(!on ? 1 : NotchOn ? 1.025 : 1.04));
            t.BeginAnimation(ScaleTransform.ScaleYProperty, To(!on ? 1 : NotchOn ? 1.08 : 1.04));
        }

        // ---------------- Licht und Hüpfen ----------------
        /// <summary>Worauf Licht, Tropfen und Hüpfen gerade spielen: die Island oder ein Kreis.</summary>
        internal sealed class FxStage
        {
            /// <summary>Hier liegen die Lichter. Island: neben der Pille (sie folgen ihr per RenderTransform). Kreis: in ihm selbst.</summary>
            public Panel Layer;
            public Border Shape;
            public ScaleTransform Fx;
            /// <summary>Zielgröße: beim Hinweis wächst die Form gerade erst.</summary>
            public Func<Size> Size;
            /// <summary>Rand der Form, wenn er vom runden Rechteck abweicht (Zelda-Layouts); null = rund.</summary>
            public Func<double, double, Wegtafel> Outline;
            public bool Ring;
            /// <summary>Zelda-Layout eines Kreises (null = keins); die Island fragt ihr eigenes.</summary>
            public Func<GameLook> Look;
            public DateTime Until;             // bis wann ein Tropfen/Hüpfen läuft (ein weiteres Hüpfen wartet darauf)
            public DispatcherTimer Wait;
            public readonly List<UIElement> Lights = new List<UIElement>();

            public Transform Move => Ring ? Transform.Identity : Shape.RenderTransform;
            public bool Lit { get { foreach (var l in Lights) if (VisualTreeHelper.GetParent(l) != null) return true; return false; } }
            /// <summary>Läuft ein Licht in der Zeichnung des Layouts, blendet das hier es aus.</summary>
            public Action Hush;
            /// <summary>Bewegt ein Licht die Island (Kraefte.cs), kommt sie hiermit zurück an ihren Platz.</summary>
            public Action Land;

            /// <summary>Laufende Lichter kurz ausblenden (zwei Lichter, die sich kreuzen, sehen unruhig aus).</summary>
            public void Dim(int ms = 180)
            {
                Hush?.Invoke(); Hush = null;
                Land?.Invoke();
                foreach (var l in Lights)
                {
                    if (!(VisualTreeHelper.GetParent(l) is Panel at)) continue;   // manche Lichter liegen hinter der Form, also nicht in Layer
                    var gone = l;
                    var f = new DoubleAnimation(0, TimeSpan.FromMilliseconds(ms));
                    f.Completed += (s, e) => at.Children.Remove(gone);
                    gone.BeginAnimation(OpacityProperty, f);
                }
                Lights.Clear();
            }

            /// <summary>Hüpfen und Tropfen sanft beenden.</summary>
            public void Settle()
            {
                Wait?.Stop(); Wait = null;
                Until = DateTime.MinValue;
                var back = new DoubleAnimation(1, TimeSpan.FromMilliseconds(200)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                Fx.BeginAnimation(ScaleTransform.ScaleXProperty, back);
                Fx.BeginAnimation(ScaleTransform.ScaleYProperty, back);
            }
        }

        FxStage pillStage;
    }
}
