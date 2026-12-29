using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Farbschemata in der Island: Licht-Effekte im Farbverlauf und der Leuchtrand während Wartezeiten
    /// (KI antwortet, Claude arbeitet, Umwandeln/Download läuft). Einstellungen → Animationen.
    /// </summary>
    public partial class IslandWindow
    {
        /// <summary>Farben des Licht-Effekts, der gerade gebaut wird (null = einfarbig).</summary>
        Color[] glowCols;

        Brush GlowBr(Color mixed, double white) => glowCols != null ? Schemes.Gradient(glowCols, white) : Ui.Br(mixed);
        Color GlowC(Color c) => glowCols != null ? Schemes.Mid(glowCols) : c;

        Brush ShineBrush(Color c)
        {
            var stops = new GradientStopCollection { new GradientStop(Colors.Transparent, 0) };
            var cols = glowCols ?? new[] { c };
            for (int i = 0; i < cols.Length; i++)
            {
                var k = cols[i];
                stops.Add(new GradientStop(Color.FromArgb(150, (byte)Math.Min(255, k.R / 2 + 128), (byte)Math.Min(255, k.G / 2 + 128), (byte)Math.Min(255, k.B / 2 + 128)),
                    cols.Length == 1 ? 0.5 : 0.25 + 0.5 * i / (cols.Length - 1)));
            }
            stops.Add(new GradientStop(Colors.Transparent, 1));
            return new LinearGradientBrush(stops, 0);
        }

        /// <summary>Farbschema des Ereignisses (null = einfarbig wie bisher).</summary>
        public Color[] SchemeFor(string evt) =>
            evt != null && Settings.AnimSchemes != null && Settings.AnimSchemes.TryGetValue(evt, out var k) ? Schemes.Colors(Settings, k) : null;

        public Color[] WaitColors(string key) => Schemes.WaitColors(Settings, key);
        public string WaitStyle(string key) => Schemes.WaitStyle(Settings, key);

        // ================================================================
        //  Leuchtrand während einer Wartezeit
        // ================================================================
        Border waitRim;
        string waitRimKey;
        readonly HashSet<string> waitPreview = new HashSet<string>();

        /// <summary>Welche Wartezeit gerade läuft und einen Leuchtrand will (Reihenfolge: KI, Claude, Umwandeln).</summary>
        string WaitRimWanted()
        {
            bool Rim(string k) => WaitStyle(k) == "rim" || waitPreview.Contains(k);
            if (Rim("ai") && (waitPreview.Contains("ai") || (ai != null && ai.IsBusy))) return "ai";
            if (Rim("claude") && (waitPreview.Contains("claude") || activities.OfType<ClaudeActivity>().Any(a => a.State == ClaudeState.Working))) return "claude";
            if (Rim("work") && (waitPreview.Contains("work") || activities.OfType<ConvertActivity>().Any(a => a.IsBusy)
                || activities.Any(a => a.Id != null && a.Id.StartsWith("game-") && a is GenericActivity g && g.Progress.HasValue))) return "work";
            return null;
        }

        /// <summary>Leuchtrand an/aus (läuft im Takt alle 200 ms).</summary>
        void CheckWaitRim()
        {
            if (pillStackRef == null) return;
            string want = fsHidden ? null : WaitRimWanted();
            bool shown = waitRim != null && pillStackRef.Children.Contains(waitRim);
            if (want == waitRimKey && shown == (want != null)) return;
            if (waitRim != null)
            {
                var old = waitRim;
                waitRim = null;
                var f = new DoubleAnimation(0, TimeSpan.FromMilliseconds(260));
                f.Completed += (s, e) => pillStackRef?.Children.Remove(old);
                old.BeginAnimation(OpacityProperty, f);
            }
            waitRimKey = want;
            if (want == null) return;
            var cols = WaitColors(want) ?? DefaultWaitColors(want);
            waitRim = BuildRim(cols);
            pillStackRef.Children.Add(waitRim);
            waitRim.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300)));
        }

        /// <summary>Einfarbig gewählt: Leuchtrand trotzdem mit zwei Tönen der bisherigen Farbe.</summary>
        static Color[] DefaultWaitColors(string key)
        {
            var c = key == "claude" ? Logos.ClaudeOrange : key == "work" ? Ui.Teal : Ui.Accent;
            return new[] { c, CatStyle.Mix(c, Colors.White, 0.5) };
        }

        /// <summary>Drehender Farbrand um die Island; folgt ihrer Größe und Form.</summary>
        Border BuildRim(Color[] cols)
        {
            var brush = Schemes.Loop(cols);
            var rot = new RotateTransform(0, 0.5, 0.5);
            brush.RelativeTransform = rot;
            var tg = new TransformGroup();
            tg.Children.Add(pillScale);
            tg.Children.Add(pillFx);
            tg.Children.Add(pillShift);
            tg.Children.Add(pillFlight);
            var rim = new Border
            {
                BorderBrush = brush, BorderThickness = NotchEdgeThickness(2.2),
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center,
                IsHitTestVisible = false, Opacity = 0,
                RenderTransformOrigin = pill.RenderTransformOrigin, RenderTransform = tg,
                Effect = Ui.SaveEnergy ? null : new DropShadowEffect { Color = Schemes.Mid(cols), BlurRadius = 14, ShadowDepth = 0, Opacity = 0.8 }
            };
            rim.SetBinding(WidthProperty, new System.Windows.Data.Binding("Width") { Source = pill });
            rim.SetBinding(HeightProperty, new System.Windows.Data.Binding("Height") { Source = pill });
            rim.SetBinding(Border.CornerRadiusProperty, new System.Windows.Data.Binding("CornerRadius") { Source = pill });
            if (!Ui.ReduceMotion)
                rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(2.4)) { RepeatBehavior = RepeatBehavior.Forever }.Ambient());
            return rim;
        }

        /// <summary>Vorschau einer Warte-Animation (Einstellungen und Test-Route): 5 s lang so tun, als würde gewartet.</summary>
        public void PreviewWait(string key)
        {
            if (key == "ai")
            {
                var a = AiAct;
                a.PreviewBusy(5);
            }
            else if (key == "work")
            {
                Alert("wait-preview", 5, g =>
                {
                    g.Glyph = "\uE8AB"; g.Accent = Ui.Teal; g.LeftText = "Wandelt um …"; g.RightText = "42 %";
                    g.Title = "Umwandeln"; g.Subtitle = "Urlaub.png → JPG"; g.Progress = 0.42; g.BarColors = WaitColors("work");
                });
            }
            else if (key == "claude")
            {
                Alert("wait-preview", 5, g =>
                {
                    g.IconFactory = s => Logos.Claude(s, 1, Logos.ClaudeOrange); g.Accent = Logos.ClaudeOrange;
                    g.LeftText = "Arbeitet"; g.RightText = "0:42"; g.Title = "Claude arbeitet"; g.Subtitle = "Vorschau · Farben der Warte-Animation";
                    g.Progress = 0.6; g.BarColors = WaitColors("claude"); g.BarInCompact = true;
                });
            }
            if (WaitStyle(key) == "rim")
            {
                waitPreview.Add(key);
                CheckWaitRim();
                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                t.Tick += (s, e) => { t.Stop(); waitPreview.Remove(key); CheckWaitRim(); };
                t.Start();
            }
        }

        /// <summary>Test-Route: /test?event=scheme&amp;scheme=rainbow&amp;glow=orbit · /test?event=aiwait&amp;style=rim&amp;colors=rainbow&amp;wait=ai</summary>
        bool SchemeTestRoute(string evt, NameValueCollection q)
        {
            switch (evt)
            {
                case "scheme":
                {
                    var cols = Schemes.Colors(Settings, q["scheme"] ?? "rainbow");
                    Glow(cols != null ? cols[0] : Ui.Accent, q["glow"] ?? "orbit", cols);
                    return true;
                }
                case "aiwait":
                {
                    string key = q["wait"] ?? "ai";
                    if (q["style"] != null) Settings.WaitStyles[key] = q["style"];
                    if (q["colors"] != null) Settings.WaitSchemes[key] = q["colors"] == "none" ? "" : q["colors"];
                    PreviewWait(key);
                    return true;
                }
            }
            return false;
        }
    }
}
