using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace DynamicIsland
{
    /// <summary>
    /// Mehrere Hinweise gleichzeitig: Der wichtigste steht in der Island, weitere (höchstens <see cref="StackMax"/>) erscheinen
    /// sofort als kleine Pillen darunter – jede mit eigener Anzeigezeit. Wird die Island frei, rückt der wichtigste wartende
    /// mit seiner Restzeit hinein. Antippen einer Pille holt sie in die Island (der bisherige wartet darunter weiter).
    /// Einstellung: Hinweise › „Mehrere gleichzeitig zeigen“ (<c>AlertStack</c>).
    /// </summary>
    public sealed partial class IslandWindow
    {
        const int StackMax = 2;          // so viele Pillen unter der Island
        const double StackScale = 0.86;  // etwas kleiner als die Island
        const double StackGap = 7;
        const double SideGap = 10;

        Canvas alertCanvas;
        readonly Dictionary<Activity, StackPill> stackViews = new Dictionary<Activity, StackPill>();
        readonly Dictionary<Activity, DateTime> stackShownAt = new Dictionary<Activity, DateTime>();

        sealed class StackPill
        {
            public Border View;
            public TranslateTransform Move = new TranslateTransform();
            public ScaleTransform Size = new ScaleTransform(1, 1);
            public FluidSpring X, Y;
            public double W, H;
            public int Dir;   // seitlich: 1 = rechts, -1 = links; 0 = unter der Island
        }

        bool StackOn => Settings.AlertStack;
        bool StackSide => Settings.AlertStackSide;

        /// <summary>Fläche an der Oberkante der Pille (ohne eigene Größe – verschiebt nichts am Layout).</summary>
        void InitAlertStack(Grid pillStack)
        {
            alertCanvas = new Canvas
            {
                Width = 0,
                Height = 0,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                ClipToBounds = false
            };
            pillStack.Children.Add(alertCanvas);
            pill.SizeChanged += (s, e) => { if (stackViews.Count > 0) UpdateAlertStack(); };   // Island ändert die Größe → Pillen rücken mit
        }

        /// <summary>Restzeit eines wartenden Hinweises: läuft nur, solange er als Pille zu sehen ist.</summary>
        TimeSpan StackRemaining((Activity a, TimeSpan dur, DateTime queued) q) =>
            stackShownAt.TryGetValue(q.a, out var at) ? q.dur - (DateTime.Now - at) : q.dur;

        /// <summary>Pillen mit der Warteschlange abgleichen (alle 200 ms und nach jeder Änderung).</summary>
        void UpdateAlertStack()
        {
            if (alertCanvas == null) return;
            var now = DateTime.Now;
            bool show = StackOn && expandedAct == null && !tucked && !fsHidden && IsVisible
                        && activities.Any(x => x.IsAlert && !Transient(x) && !x.Finished && (!x.ExpiresAt.HasValue || x.ExpiresAt > now));

            // gesehene Pillen, deren Zeit abgelaufen ist, verschwinden ganz
            foreach (var q in alertQueue.Where(q => stackShownAt.ContainsKey(q.a) && StackRemaining(q) <= TimeSpan.Zero
                                                  && !(stackViews.TryGetValue(q.a, out var pv) && pv.View.IsMouseOver)).ToList())   // Maus drauf → bleibt
            {
                alertQueue.Remove(q);
                stackShownAt.Remove(q.a);
            }

            var want = show
                ? alertQueue.OrderBy(q => RankOf(q.a)).ThenBy(q => q.queued).Take(StackMax).Select(q => q.a).ToList()
                : new List<Activity>();

            foreach (var a in stackViews.Keys.Where(a => !want.Contains(a)).ToList()) HideStackPill(a);

            // Plätze: untereinander unter der Island oder seitlich daneben (abwechselnd rechts, links; in der Ecke nur zur freien Seite)
            bool side = StackSide;
            double pw = pill.ActualWidth > 0 ? pill.ActualWidth : 200, ph = pill.ActualHeight > 0 ? pill.ActualHeight : 36;
            double startR = pw / 2 + SideGap + (bubbleShown && bubble.ActualWidth > 0 ? bubble.ActualWidth + 6 : 0) + RingsTarget(false), startL = pw / 2 + SideGap + RingsTarget(true);
            double accR = 0, accL = 0, y = 0;
            int idx = 0;
            foreach (var a in want)
            {
                bool isNew = !stackViews.TryGetValue(a, out var p);
                if (isNew)
                {
                    p = BuildStackPill(a);
                    if (p == null) continue;
                }
                double tx, ty;
                int dir = NotchCornerSide == "left" ? 1 : NotchCornerSide == "right" ? -1 : idx % 2 == 0 ? 1 : -1;
                // daneben nur, solange es dort bis zum Bildschirmrand passt – sonst auf der anderen Seite, sonst darunter
                bool Fits(int d) => (d > 0 ? startR + accR : startL + accL) + p.W <= pw / 2 + SideRoom(CornerOn ? false : d < 0, pw);
                bool beside = side && (Fits(dir) || !CornerOn && Fits(dir = -dir));
                if (beside)
                {
                    if (dir > 0) { tx = startR + accR + p.W / 2; accR += p.W + SideGap; }
                    else { tx = -(startL + accL + p.W / 2); accL += p.W + SideGap; }
                    ty = (ph - p.H) / 2;
                    p.Dir = dir;
                }
                else
                {
                    tx = 0;
                    ty = ph + 8 + y;
                    y += p.H + StackGap;
                    p.Dir = 0;
                }
                idx++;
                if (isNew)
                {
                    stackViews[a] = p;
                    if (!stackShownAt.ContainsKey(a)) stackShownAt[a] = now;
                    alertCanvas.Children.Add(p.View);
                    // kommt aus der Island hervor: unten von oben, seitlich von der Island weg – klein und durchsichtig
                    double fx = beside ? tx - p.Dir * 22 : tx, fy = beside ? ty : ty - 14;
                    p.X = new FluidSpring(fx, v => p.Move.X = v) { Response = 0.42, Damping = 0.78 };
                    p.Y = new FluidSpring(fy, v => p.Move.Y = v) { Response = 0.42, Damping = 0.78 };
                    p.Move.X = fx; p.Move.Y = fy;
                    p.View.RenderTransformOrigin = beside ? new Point(p.Dir > 0 ? 0 : 1, 0.5) : new Point(0.5, 0);
                    if (Ui.ReduceMotion) { p.X.Jump(tx); p.Y.Jump(ty); p.View.Opacity = 1; }
                    else
                    {
                        p.View.Opacity = 0;
                        p.View.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(220)));
                        p.Size.ScaleX = p.Size.ScaleY = 0.8;
                        var grow = new DoubleAnimation(1, TimeSpan.FromMilliseconds(480)) { EasingFunction = new SpringEase { Damping = Ui.Clean ? 1.0 : 0.7 } };
                        p.Size.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
                        p.Size.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
                    }
                }
                // nachrücken: federnd an den neuen Platz (auch wenn die Island ihre Größe ändert)
                if (Math.Abs(p.X.Target - tx) > 0.5) p.X.SetTarget(tx);
                if (Math.Abs(p.Y.Target - ty) > 0.5) p.Y.SetTarget(ty);
            }
            // nichts zu sehen (aufgeklappt, versteckt) → Zeit anhalten: Restzeit merken
            if (!show) PauseStack();
        }

        StackPill BuildStackPill(Activity a)
        {
            FrameworkElement content;
            if (LayoutOn) return LayoutStackPill(a);   // ZeldaKreis.cs
            try { content = a.BuildCompact(); }
            catch (Exception ex) { Program.Log(ex); return null; }
            if (content == null) return null;
            double w = Math.Max(120, a.CompactWidth), h = Math.Max(30, a.CompactHeight);
            var p = new StackPill { W = w * StackScale, H = h * StackScale };
            var inner = new Border
            {
                Width = w,
                Height = h,
                Background = PlainGround(false),   // Stilfarben.cs
                CornerRadius = new CornerRadius(Ui.Pro && h > 60 ? Ui.ProPanelRadius : Math.Min(h / 2, 30)),
                ClipToBounds = true,
                Child = content,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 14, ShadowDepth = 3, Opacity = 0.35, Color = Colors.Black }
            };
            return StackView(a, p, inner, w);
        }

        /// <summary>Bewegung, Lage und Antippen einer Pille unter oder neben der Island; w = Breite ohne Verkleinerung.</summary>
        StackPill StackView(Activity a, StackPill p, FrameworkElement inner, double w)
        {
            var view = new Border
            {
                Child = inner,
                LayoutTransform = new ScaleTransform(StackScale, StackScale),
                Cursor = Cursors.Hand,
                ToolTip = "Antippen: in der Island zeigen"
            };
            var g = new TransformGroup();
            g.Children.Add(p.Size);
            g.Children.Add(p.Move);
            view.RenderTransform = g;
            Canvas.SetLeft(view, -w * StackScale / 2);
            Canvas.SetTop(view, 0);
            Ui.Pressable(view, 0.95);
            view.MouseLeftButtonDown += (s, e) => e.Handled = true;
            view.MouseLeftButtonUp += (s, e) => { e.Handled = true; PromoteStacked(a); };
            p.View = view;
            return p;
        }

        void HideStackPill(Activity a)
        {
            if (!stackViews.TryGetValue(a, out var p)) return;
            stackViews.Remove(a);
            p.X?.Stop(); p.Y?.Stop();
            p.View.IsHitTestVisible = false;
            var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 1 : 200));
            fade.Completed += (s, e) => alertCanvas.Children.Remove(p.View);
            p.View.BeginAnimation(OpacityProperty, fade);
            if (!Ui.ReduceMotion)
            {
                var shrink = new DoubleAnimation(0.85, TimeSpan.FromMilliseconds(200));
                p.Size.BeginAnimation(ScaleTransform.ScaleXProperty, shrink);
                p.Size.BeginAnimation(ScaleTransform.ScaleYProperty, shrink);
            }
        }

        /// <summary>Pille antippen: dieser Hinweis kommt in die Island, der bisherige wartet als Pille weiter.</summary>
        void PromoteStacked(Activity a)
        {
            var now = DateTime.Now;
            int i = alertQueue.FindIndex(q => q.a == a);
            if (i < 0) return;
            var q = alertQueue[i];
            var rem = StackRemaining(q);
            alertQueue.RemoveAt(i);
            stackShownAt.Remove(a);
            HideStackPill(a);
            var cur = activities.FirstOrDefault(x => x.IsAlert && !Transient(x) && !x.Finished && (!x.ExpiresAt.HasValue || x.ExpiresAt > now));
            if (cur != null)
            {
                activities.Remove(cur);
                Enqueue(cur, cur.ExpiresAt.HasValue ? cur.ExpiresAt.Value - now : TimeSpan.FromSeconds(3));
            }
            a.Finished = false;
            a.ExpiresAt = now + (rem < TimeSpan.FromSeconds(3) ? TimeSpan.FromSeconds(3) : rem);
            a.CreatedAt = now;
            if (!activities.Contains(a)) activities.Add(a);
            lastActive = now;
            currentKey = "";
            Dispatcher.BeginInvoke(new Action(Morph), System.Windows.Threading.DispatcherPriority.Loaded);
            Relayout();
            UpdateAlertStack();
        }

        void PauseStack()
        {
            if (stackShownAt.Count == 0) return;
            for (int i = 0; i < alertQueue.Count; i++)
            {
                var q = alertQueue[i];
                if (!stackShownAt.ContainsKey(q.a)) continue;
                alertQueue[i] = (q.a, StackRemaining(q), q.queued);
            }
            stackShownAt.Clear();
        }

        /// <summary>Vorführung: drei Hinweise fast gleichzeitig (<c>/test?event=stack</c>).</summary>
        void StackDemo()
        {
            ShowMessage("WhatsApp", "Luca", "Kommst du heute noch?", null, null);
            After(450, () => Alert("dl-done", 9, g =>
            {
                g.Banner = true; g.Glyph = "\uE73E"; g.Accent = Ui.Green;
                g.Title = "Urlaubsfotos.zip"; g.Subtitle = "Download fertig · 248 MB · Tippen zum Öffnen"; g.CompactW = 360;
            }));
            After(900, () => Alert("timerdone", 9, g =>
            {
                g.Banner = true; g.Glyph = "\uE916"; g.Accent = Ui.Orange;
                g.Title = "Pizza abgelaufen"; g.Subtitle = DateTime.Now.ToString("HH:mm") + " · Tippen zum Schließen"; g.CompactW = 330;
            }));
        }

        /// <summary>Alle Pillen sofort weg (z. B. „Alle Test-Animationen stoppen“).</summary>
        void ClearAlertStack()
        {
            foreach (var a in stackViews.Keys.ToList()) HideStackPill(a);
            stackShownAt.Clear();
        }
    }
}
