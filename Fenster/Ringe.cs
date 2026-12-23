using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace DynamicIsland
{
    /// <summary>
    /// Rangfolge und Ringe: Was läuft, wird nach der Liste in den Einstellungen sortiert. Der oberste Eintrag auf „Automatisch“
    /// bekommt die Island, alle weiteren werden kleine Ringe rechts oder links daneben (höchstens RingMax, der letzte zeigt sonst „+2“).
    /// Der erste Ring rechts ist der bisherige Kreis (bubble, mit Einfließen bei „Claude ist fertig“), die übrigen sind RingViews.
    /// </summary>
    public partial class IslandWindow
    {
        /// <summary>Einträge der Rangfolge in Standard-Reihenfolge.</summary>
        public static readonly (string Key, string Name, string Glyph)[] LiveKinds =
        {
            ("call", "Anrufe & Besprechungen", "\uE717"), ("claude", "Claude", "\uE945"), ("music", "Musik", "\uE8D6"),
            ("memo", "Sprachmemo", "\uE720"), ("timer", "Timer", "\uE916"), ("stopwatch", "Stoppuhr", "\uE916"),
            ("focus", "Fokus", FocusActivity.Glyph), ("github", "GitHub", GitHubActivity.Glyph),
            ("other", "Termine, Downloads & Erweiterungen", "\uE896"), ("countdown", "Countdown", Countdowns.Glyph),
        };

        static string LiveKey(Activity a) => a switch
        {
            DiscordVoiceActivity or TeamsActivity => "call",
            ClaudeActivity => "claude",
            MediaActivity or SpotifyActivity => "music",
            VoiceMemoActivity => "memo",
            TimerActivity => "timer",
            StopwatchActivity => "stopwatch",
            FocusActivity or FocusSummaryActivity => "focus",
            CiActivity => "github",
            CountdownPillActivity => "countdown",
            _ => "other",
        };

        /// <summary>"auto" (Island oder Ring), "ring" (nie in der Hauptpille) oder "off".</summary>
        string LivePlaceOf(Activity a)
        {
            if (ringForced.Contains(a)) return "ring";   // Vorschau aus den Einstellungen
            if (IsPanel(a) || a.Priority >= 70) return "auto";   // Seiten, Antworten und große Auftritte sind nicht einstellbar
            return Settings.LivePlace != null && Settings.LivePlace.TryGetValue(LiveKey(a), out var p) ? p : a.PreferBubble ? "ring" : "auto";
        }

        /// <summary>Kleiner = wichtiger. Angetipptes zuerst, dann Antworten, dann die Liste, geöffnete Seiten zuletzt.</summary>
        int LiveRankOf(Activity a)
        {
            if (a.Id == pinnedId) return -2;
            if (a.Priority >= 70) return -1;
            if (IsPanel(a)) return 1000;
            int i = Settings.LiveRank?.IndexOf(LiveKey(a)) ?? -1;
            return i < 0 ? 900 : i;
        }

        // ---------------- Verteilung ----------------
        readonly List<Activity> ringsRight = new List<Activity>(), ringsLeft = new List<Activity>();
        readonly List<Activity> slotsR = new List<Activity>(), slotsL = new List<Activity>();   // so standen sie beim letzten Aufbau
        readonly RingOverflowActivity ringMore = new RingOverflowActivity();

        /// <summary>Verteilt die Ringe auf beide Seiten; Reihenfolge = Rang, der wichtigste direkt an der Island.</summary>
        void SplitRings(List<Activity> rings)
        {
            ringsRight.Clear(); ringsLeft.Clear();
            int max = Math.Max(1, Math.Min(8, Settings.RingMax));
            if (rings.Count > max)
            {
                // ein laufender Hinweis verschwindet nicht hinter „+2“
                int seen = max > 1 ? max - 1 : 1;
                var late = rings.Skip(seen).Where(ringHints.ContainsKey).Take(seen).ToList();
                if (late.Count > 0)
                {
                    var rest = rings.Where(a => !late.Contains(a)).ToList();
                    rings = rest.Take(seen - late.Count).Concat(late).Concat(rest.Skip(seen - late.Count)).ToList();
                }
                if (max > 1)
                {
                    ringMore.SetItems(rings.Skip(max - 1).Select(RingName).ToList());
                    rings = rings.Take(max - 1).Append(ringMore).ToList();
                }
                else rings = rings.Take(1).ToList();
            }
            int n = 0;
            foreach (var a in rings)
            {
                string side = "";
                if (a != ringMore) Settings.LiveSide?.TryGetValue(LiveKey(a), out side);
                if (string.IsNullOrEmpty(side)) side = Settings.RingSide;
                if (side == "alternate") side = n++ % 2 == 0 ? "right" : "left";
                // Notch in der Ecke: nur auf der Seite, auf der Platz ist (die Reihe ist rechts gespiegelt)
                (side == "left" && !CornerOn ? ringsLeft : ringsRight).Add(a);
            }
            // Kreise mit laufendem Hinweis behalten ihren Platz, auch wenn die Island gerade etwas anderes zeigt und sich alles verschiebt
            Keep(ringsRight, slotsR);
            Keep(ringsLeft, slotsL);

            void Keep(List<Activity> now, List<Activity> before)
            {
                foreach (var a in before.Where(a => ringHints.ContainsKey(a) && rings.Contains(a)).ToList())
                {
                    ringsRight.Remove(a); ringsLeft.Remove(a);
                    now.Insert(Math.Min(before.IndexOf(a), now.Count), a);
                }
            }
        }

        static string RingName(Activity a)
        {
            if (a is CountdownPillActivity c) return c.Item.Name;
            if (a is SnoozeRingActivity z) return z.Hint.Title;
            if (a is FreeRingActivity fr) return fr.News.Title;
            if (a is RingDemoActivity d) return d.Name;
            var key = LiveKey(a);
            if (key == "other" && a is GenericActivity g && !string.IsNullOrWhiteSpace(g.LeftText)) return g.LeftText;
            return LiveKinds.First(k => k.Key == key).Name;
        }

        // ---------------- Zeichnen ----------------
        StackPanel ringPanelR, ringPanelL;
        Border ringEndSpacer;   // Gegenstück zum Platzhalter links, wenn links mehr Ringe stehen als rechts
        readonly Dictionary<Activity, RingView> ringViews = new Dictionary<Activity, RingView>();

        void InitRings()
        {
            ringPanelR = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
            ringPanelL = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
            ringEndSpacer = new Border { Width = 0, IsHitTestVisible = false };
            Panel.SetZIndex(ringPanelR, -2);
            Panel.SetZIndex(ringPanelL, -2);
        }

        /// <summary>Alle Ringe außer dem ersten rechten (der wohnt im bisherigen Kreis).</summary>
        void SyncRings(IEnumerable<Activity> right, IEnumerable<Activity> left)
        {
            if (ringPanelR == null) return;
            var r = right.ToList(); var l = left.ToList();
            bool changed = false;
            foreach (var kv in ringViews.ToList())
            {
                bool stay = kv.Value.Left ? l.Contains(kv.Key) : r.Contains(kv.Key);
                if (stay) continue;
                ringViews.Remove(kv.Key);
                var v = kv.Value;
                v.Hide(() => (v.Parent as Panel)?.Children.Remove(v));
                changed = true;
            }
            changed |= Fill(ringPanelR, r, false);
            changed |= Fill(ringPanelL, l, true);
            if (changed) SyncSpacerFor(900);

            bool Fill(StackPanel panel, List<Activity> want, bool leftSide)
            {
                bool added = false;
                foreach (var a in want)
                    if (!ringViews.ContainsKey(a))
                    {
                        var v = new RingView(this, a, leftSide);
                        ringViews[a] = v;
                        panel.Children.Add(v);
                        v.Show();
                        added = true;
                    }
                // Reihenfolge: links steht der wichtigste ganz rechts, also an der Island. Ausblendende Ringe bleiben, wo sie sind.
                var order = want.Select(a => ringViews[a]).ToList();
                if (leftSide) order.Reverse();
                var now = panel.Children.OfType<RingView>().Where(v => !v.Leaving).ToList();
                if (!now.SequenceEqual(order))
                {
                    foreach (var v in order) panel.Children.Remove(v);
                    foreach (var v in order) panel.Children.Add(v);
                }
                return added;
            }
        }

        static double RingsWidth(StackPanel p)
        {
            double w = 0;
            if (p != null)
                foreach (var v in p.Children.OfType<RingView>())
                    w += (double.IsNaN(v.Width) ? v.ActualWidth : v.Width) + v.Margin.Left + v.Margin.Right;
            return Math.Max(0, w);
        }

        /// <summary>Endbreite der zusätzlichen Ringe auf einer Seite (ohne laufende Animation).</summary>
        double RingsTarget(bool left) => ringViews.Values.Where(v => v.Left == left).Sum(v => v.TargetWidth + 8);

        bool OverRings() => ringViews.Values.Any(v => CursorOver(v));

        DateTime ringHoverTest;   // Vorführung: Maus auf einem Kreis nur gespielt

        /// <summary>Liegt die Maus auf einem Kreis? Dann bleibt die Island da.</summary>
        bool RingHovered => bubbleShown && bubbleFace.Over || ringViews.Values.Any(v => v.Face.Over);

        /// <summary>Verpasstes „Maus weg“ (Kreis unter dem Zeiger verschwunden, Fenster gewechselt): Kreis wieder klein machen.</summary>
        void ClearStuckRings()
        {
            if (DateTime.Now < ringHoverTest) return;
            if (bubbleFace.Over && !CursorOver(bubble)) bubbleFace.SetOver(false);
            foreach (var v in ringViews.Values.Where(v => v.Face.Over && !CursorOver(v)).ToList()) v.Face.SetOver(false);
        }

        void RingTapped(Activity a)
        {
            if (a == null || TapRingHint(a)) return;   // Hinweis im Kreis (Kreise.cs)
            if (a == ringMore) { ExpandStart(); return; }
            if (a is CountdownPillActivity) { ShowCountdown(); return; }   // sonst wohnte er danach in der Hauptpille
            if (a is SnoozeRingActivity z) { WakeSnoozed(z.Hint); return; }
            if (a is FreeRingActivity) { ShowFreeDays(); return; }
            if (a is ClaudeActivity chat && OfficeFor(chat)) return;   // Buero.cs
            pinnedId = a.Id;
            expandedAct = null;
            Relayout();
        }

        void RingWidthChanged()
        {
            lastInteraction = DateTime.Now;
            SyncSpacerFor(900);   // bis die Feder ruht
            rowWidth = ComputeRowWidth(targetW, bubbleAct != null);
            UpdateNudge(true);
        }

        // ---------------- Vorführen ----------------
        readonly List<Activity> ringDemo = new List<Activity>();

        /// <summary>Erfundene Einträge für /test?event=rings (verschwinden von selbst).</summary>
        sealed class RingDemoActivity : Activity
        {
            readonly string glyph; readonly Color color;
            public RingDemoActivity(string name, string glyph, Color color, int secs)
            {
                this.glyph = glyph; this.color = color; Name = name;
                Id = "demo-ring-" + name;
                ExpiresAt = DateTime.Now.AddSeconds(secs);
            }
            public string Name { get; }
            public override bool CanExpand => false;
            public override double CompactWidth => 210;
            public override FrameworkElement BuildCompact() =>
                Ui.Row3(Ui.HStack(7, Ui.Glyph(glyph, 14, Ui.Br(color)), Ui.Text(Name, 13, Ui.White)), null, Ui.Text("Beispiel", 13, Ui.Dim), new Thickness(13, 0, 15, 0));
            public override FrameworkElement BuildMinimal()
            {
                var ring = new TimerRing(28, 2.6, color);
                ring.Set(0.7, false);
                var g = Ui.Glyph(glyph, 12, Ui.Br(color));
                g.HorizontalAlignment = HorizontalAlignment.Center;
                g.VerticalAlignment = VerticalAlignment.Center;
                ring.Children.Add(g);
                return ring;
            }
        }

        /// <summary>/test?event=rings&amp;n=5[&amp;side=right|left|alternate][&amp;max=1–8][&amp;hover=1][&amp;corner=left|right|center] · &amp;off=1 räumt auf. Seite und Anzahl gelten nur bis zum Neustart.</summary>
        bool RingsTest(string evt, NameValueCollection q)
        {
            if (evt != "rings") return false;
            if (!string.IsNullOrEmpty(q["side"])) Settings.RingSide = q["side"];
            if (int.TryParse(q["max"], out int max)) Settings.RingMax = max;
            if (!string.IsNullOrEmpty(q["corner"])) PreviewNotchCorner(q["corner"]);   // 6 s als Notch in der Ecke (oder center)
            foreach (var a in ringDemo) a.Finished = true;
            ringDemo.Clear();
            if (q["off"] != "1")
            {
                var kinds = new (string Name, string Glyph, Color Color)[]
                {
                    ("Anruf", "\uE717", Ui.Green), ("Sprachmemo", "\uE720", Ui.Red), ("Timer", "\uE916", Ui.Orange), ("Fokus", FocusActivity.Glyph, FocusActivity.Tint),
                    ("Download", "\uE896", Ui.Blue), ("Termin", "\uE787", Ui.Red), ("Paket", "\uE7B8", Ui.Yellow), ("Backup", "\uE753", Ui.Teal),
                    ("Rendern", "\uE714", Ui.Purple), ("Upload", "\uE898", Ui.Pink),
                };
                int n = int.TryParse(q["n"], out int cnt) ? Math.Max(1, Math.Min(kinds.Length, cnt)) : 5;
                foreach (var k in kinds.Take(n))
                {
                    var a = new RingDemoActivity(k.Name, k.Glyph, k.Color, 25) { Host = this };
                    ringDemo.Add(a);
                    Add(a);
                }
            }
            Relayout();
            if (q["hover"] == "1") ringHoverTest = DateTime.Now.AddSeconds(20);
            if (q["hover"] == "1") ringViews.Values.LastOrDefault()?.Face.SetOver(true);
            return true;
        }

        // =====================================================================
        /// <summary>Ein zusätzlicher Ring neben der Island (gleiches Aussehen wie der bisherige Kreis).</summary>
        sealed class RingView : Border
        {
            const double Size = RingFace.Size;
            public readonly RingFace Face;

            public readonly bool Left;
            public bool Leaving { get; private set; }
            public double TargetWidth => Face.TargetWidth;

            public RingView(IslandWindow host, Activity act, bool left)
            {
                Left = left;
                bool notch = host.NotchOn;
                Background = Brushes.Black;
                Width = 0; Height = Size; Opacity = 0;
                VerticalAlignment = VerticalAlignment.Top;
                FlowDirection = FlowDirection.LeftToRight;   // Ecke rechts: die Reihe ist gespiegelt, der Inhalt nicht
                Cursor = Cursors.Hand;
                if (!notch) Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Direction = 270, Opacity = 0.5, Color = Colors.Black };
                var frame = new Grid();
                var content = new Grid { ClipToBounds = true };
                var fx = new Grid();
                frame.Children.Add(content);
                if (notch && host.Settings.NotchShape != "straight")   // gewölbte Übergänge wie beim ersten Kreis (UpdateBubbleNotch)
                {
                    frame.Children.Add(Ear("M0,0 L7,0 L7,7 A7,7 0 0 0 0,0 Z", HorizontalAlignment.Left, new Thickness(-6.5, 0, 0, 0)));
                    frame.Children.Add(Ear("M0,0 L7,0 A7,7 0 0 0 0,7 Z", HorizontalAlignment.Right, new Thickness(0, 0, -6.5, 0)));
                }
                frame.Children.Add(fx);
                Child = frame;
                Face = new RingFace(host, this, content, fx, left);
                Face.Round();
                MouseLeftButtonDown += (s, e) => e.Handled = true;
                MouseLeftButtonUp += (s, e) => { e.Handled = true; host.RingTapped(act); };
                MouseEnter += (s, e) => { if (!Leaving) Face.SetOver(true); };
                MouseLeave += (s, e) => Face.SetOver(false);
                Face.Set(act);
            }

            static System.Windows.Shapes.Path Ear(string data, HorizontalAlignment side, Thickness margin) => new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(data), Fill = Brushes.Black, Width = 7, Height = 7, Margin = margin,
                HorizontalAlignment = side, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false
            };

            /// <summary>Inhalt neu bauen (die Aktivität hat sich geändert).</summary>
            public void Refresh() => Face.Set(Face.Act);

            public void Show() => Face.Show(true);

            public void Hide(Action removed)
            {
                Leaving = true;
                IsHitTestVisible = false;
                Face.Leave();
                Face.Show(false, removed);
            }
        }
    }

    /// <summary>Letzter Ring, wenn mehr läuft als Ringe erlaubt sind: „+2“, beim Drüberfahren die Namen.</summary>
    public sealed class RingOverflowActivity : Activity
    {
        List<string> names = new List<string>();
        TextBlock count, list;

        public RingOverflowActivity() { Id = "ring-more"; }

        public void SetItems(List<string> items)
        {
            names = items;
            if (count != null) count.Text = "+" + names.Count;
            if (list != null) list.Text = string.Join(", ", names);
        }

        public override double BubbleHoverWidth => 240;
        public override FrameworkElement BuildCompact() => BuildMinimal();
        public override FrameworkElement BuildMinimal()
        {
            list = null;
            return count = Ui.Text("+" + names.Count, 12.5, Ui.White, true, true);
        }

        public override FrameworkElement BuildBubbleHover()
        {
            count = Ui.Text("+" + names.Count, 12.5, Ui.White, true, true);
            list = Ui.Text(string.Join(", ", names), 12.5, Ui.Dim, false, true);
            list.MaxWidth = 185;
            list.TextTrimming = TextTrimming.CharacterEllipsis;
            var row = Ui.HStack(8, count, list);
            row.Margin = new Thickness(11, 0, 0, 0);
            return row;
        }
    }
}
