using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Zurückgehaltener Hinweis, während ein Modus läuft.</summary>
    public sealed class FocusMissed
    {
        public DateTime At;
        public string Category, Title, Subtitle;
        public Activity Source;
    }

    /// <summary>
    /// Ein laufender Modus als Live-Aktivität: Zeichen, Name, Restzeit und wie viele Hinweise warten.
    /// Groß: was durchkommt, AirPods, Insel, Dauer, Wechseln und Beenden. Ohne Ende wohnt er im kleinen Kreis.
    /// </summary>
    public sealed partial class FocusActivity : Activity
    {
        public const string Glyph = "\uE708";   // Mond
        public static readonly Color Tint = Color.FromRgb(0x7D, 0x7A, 0xFF);   // Indigo
        readonly IslandWindow host;
        public readonly IslandMode Mode;
        /// <summary>Von selbst gestartet: Ende und Dauer bestimmt der Auslöser.</summary>
        public readonly bool Auto;
        public DateTime Started = DateTime.Now;
        /// <summary>null = ohne Ende.</summary>
        public DateTime? Ends;
        TimeSpan total;
        TimerRing cRing, mRing, eRing;
        TextBlock cTime, cWait, eTime, eSub, eHeld;
        Border cWaitBox;
        int shownMissed = -1;
        readonly List<(int min, Border chip)> chips = new List<(int, Border)>();

        public FocusActivity(IslandWindow h, IslandMode mode, int minutes, bool auto = false)
        {
            host = h;
            Mode = mode;
            Auto = auto;
            Id = "focus";
            Priority = 35;
            SetMinutes(minutes);
        }

        Color Tone => ModeArt.Tone(Mode);

        public void SetMinutes(int minutes)
        {
            Started = DateTime.Now;
            if (minutes > 0) { total = TimeSpan.FromMinutes(minutes); Ends = Started + total; }
            else { total = TimeSpan.Zero; Ends = null; }
            Refresh();
        }

        /// <summary>Ende aus dem Zeitfenster eines Modus, der von selbst läuft.</summary>
        public void SetEnd(DateTime? end)
        {
            if (Ends == end) return;
            Ends = end;
            total = end.HasValue ? end.Value - Started : TimeSpan.Zero;
            Refresh();
        }

        public TimeSpan Remaining => Ends.HasValue ? (Ends.Value - DateTime.Now < TimeSpan.Zero ? TimeSpan.Zero : Ends.Value - DateTime.Now) : TimeSpan.Zero;
        public TimeSpan Elapsed => DateTime.Now - Started;
        double Fraction => Ends.HasValue && total.TotalSeconds > 0 ? Math.Max(0, Math.Min(1, Remaining.TotalSeconds / total.TotalSeconds)) : 1;
        static string Waiting(int n) => n + (n == 1 ? " wartet" : " warten");

        public override bool PreferBubble => !Ends.HasValue || Auto;
        public override double CompactWidth
        {
            get
            {
                var f = new FormattedText(Mode.Name, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Ui.TextFont, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 13, Brushes.White, 1);
                return Math.Min(360, Math.Max(180, f.Width + (Ends.HasValue ? 134 : 96) + (host.FocusMissedCount > 0 ? Ends.HasValue ? 72 : 36 : 0)));
            }
        }
        public override Size ExpandedSize => new Size(420, 240);

        static TextBlock Digits(double size, Brush b)
        {
            var t = Ui.Text("", size, b, true, true);
            t.FontFamily = Ui.TextFont;
            System.Windows.Documents.Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular);
            return t;
        }

        public override FrameworkElement BuildCompact()
        {
            cRing = null;
            FrameworkElement icon = ModeArt.Icon(Mode.Icon, 17, Ui.Br(Tone));
            if (Ends.HasValue)
            {
                cRing = new TimerRing(22, 2.4, Tone) { VerticalAlignment = VerticalAlignment.Center };
                cRing.Children.Add(ModeArt.Icon(Mode.Icon, 12, Ui.Br(Tone)));
                icon = cRing;
            }
            var label = Ui.Text(Mode.Name, 13, Ui.White);
            label.VerticalAlignment = VerticalAlignment.Center;
            cWait = Ui.Text("", 11.5, Ui.White);
            cWaitBox = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(7, 1, 7, 2), Background = Ui.Br(Tone, 70), Child = cWait, VerticalAlignment = VerticalAlignment.Center };
            cTime = Digits(14, Ui.Br(Tone));
            cTime.VerticalAlignment = VerticalAlignment.Center;
            var g = Ui.Row3(Ui.HStack(8, icon, label), null, Ui.HStack(8, cWaitBox, cTime), new Thickness(Ends.HasValue ? 9 : 13, 0, 13, 0));
            Refresh();
            return g;
        }

        public override FrameworkElement BuildMinimal()
        {
            mRing = new TimerRing(28, 2.6, Tone);
            mRing.Children.Add(ModeArt.Icon(Mode.Icon, 15, Ui.Br(Tone)));
            Refresh();
            return mRing;
        }

        public override FrameworkElement BuildExpanded()
        {
            chips.Clear();
            eRing = new TimerRing(112, 7, Tone) { VerticalAlignment = VerticalAlignment.Center };
            eTime = Digits(23, Ui.White);
            eTime.HorizontalAlignment = HorizontalAlignment.Center;
            eSub = Ui.Text("", 11, Ui.Dim, false);
            eSub.HorizontalAlignment = HorizontalAlignment.Center;
            var inner = Ui.VStack(0, eTime, eSub);
            inner.VerticalAlignment = VerticalAlignment.Center;
            inner.HorizontalAlignment = HorizontalAlignment.Center;
            eRing.Children.Add(inner);

            var title = Ui.Text(Mode.Name, 18, Ui.White, true, true);
            title.VerticalAlignment = VerticalAlignment.Center;
            var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(22, 0, 0, 0) };
            right.Children.Add(Ui.HStack(9, ModeArt.Icon(Mode.Icon, 22, Ui.Br(Tone)), title));
            eHeld = Ui.Text("", 12, Ui.Br(Tone));
            eHeld.Margin = new Thickness(0, 4, 0, 0);
            right.Children.Add(eHeld);
            void Line(string label, string text, int lines)
            {
                var t = new TextBlock { FontFamily = Ui.TextFont, FontSize = 12, TextWrapping = lines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = lines * 16.5, Margin = new Thickness(0, 3, 0, 0) };
                t.Inlines.Add(new System.Windows.Documents.Run(label + " ") { Foreground = Ui.Dim });
                t.Inlines.Add(new System.Windows.Documents.Run(text) { Foreground = Ui.White });
                right.Children.Add(t);
            }
            Line("Durch kommt", ModeRules.Through(Mode), 2);
            if (Mode.AirPods != "") Line("AirPods", PodMode.Name(PodMode.Parse(Mode.AirPods) ?? 0), 1);
            Line("Insel", ModeRules.Look(Mode, SetupWindow.PageName), 1);

            if (!Auto)
            {
                var row = new Grid { Margin = new Thickness(0, 8, 0, 0) };
                foreach (var min in new[] { 25, 50, 90, 0 })
                {
                    int m = min;
                    var text = Ui.Text(m == 0 ? "∞" : m + " min", 11, Ui.White, false);
                    text.HorizontalAlignment = HorizontalAlignment.Center;
                    text.VerticalAlignment = VerticalAlignment.Center;
                    var b = new Border { Height = 24, CornerRadius = new CornerRadius(12), Margin = new Thickness(row.Children.Count == 0 ? 0 : 5, 0, 0, 0), Cursor = Cursors.Hand, Child = text,
                        ToolTip = m == 0 ? "Bis du ihn beendest" : $"{m} Minuten ab jetzt" };
                    b.MouseLeftButtonDown += (s, e) => e.Handled = true;
                    b.MouseLeftButtonUp += (s, e) => { e.Handled = true; Pick(m); };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    Grid.SetColumn(b, row.Children.Count);
                    row.Children.Add(Ui.Pressable(b, 0.94));
                    chips.Add((m, b));
                }
                right.Children.Add(row);
            }
            var btns = new UniformGrid { Columns = 2, Margin = new Thickness(-4, 8, -4, 0) };
            btns.Children.Add(Pill("Wechseln", Ui.GlassFill, Ui.White, () => host.ShowModePicker()));
            btns.Children.Add(Pill("Beenden", Ui.Br(Ui.Red, 62), Ui.Br(Color.FromRgb(0xFF, 0x8A, 0x80)), () => host.StopFocus(true)));
            right.Children.Add(btns);

            var g = new Grid { Margin = new Thickness(22, 10, 20, 10) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(right, 1);
            g.Children.Add(eRing);
            g.Children.Add(right);
            Refresh();
            return g;
        }

        static FrameworkElement Pill(string label, Brush back, Brush fore, Action click)
        {
            var t = Ui.Text(label, 12.5, fore);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            var b = new Border { Height = 32, CornerRadius = new CornerRadius(16), Margin = new Thickness(4, 0, 4, 0), Background = back, Cursor = Cursors.Hand, Child = t };
            b.MouseLeftButtonDown += (s, e) => e.Handled = true;
            b.MouseLeftButtonUp += (s, e) => { e.Handled = true; click(); };
            return Ui.Pressable(b, 0.95);
        }

        void Pick(int minutes)
        {
            Mode.Minutes = minutes;
            host.Settings.Save();
            SetMinutes(minutes);
            host.Relayout();
        }

        public override void Update()
        {
            if (Ends.HasValue && DateTime.Now >= Ends.Value && !Finished) { host.StopFocus(true); return; }
            if (shownMissed != host.FocusMissedCount) { shownMissed = host.FocusMissedCount; host.Relayout(); }   // die Pille braucht Platz für „2 warten“
            Refresh();
        }

        string TimeText => Ends.HasValue ? Ui.Fmt(Remaining + TimeSpan.FromMilliseconds(999)) : "An";

        void Refresh()
        {
            double f = Fraction;
            int n = host.FocusMissedCount;
            if (cTime != null) { cTime.Text = TimeText; cTime.Visibility = Ends.HasValue || n == 0 ? Visibility.Visible : Visibility.Collapsed; }
            if (cWait != null) { cWait.Text = Waiting(n); cWaitBox.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed; }
            if (eTime != null) eTime.Text = Ends.HasValue ? TimeText : Ui.Fmt(Elapsed);
            cRing?.Set(f, false); mRing?.Set(f, false); eRing?.Set(f, false);
            if (eSub != null) eSub.Text = Ends.HasValue ? "bis " + Ends.Value.ToString("HH:mm") : "seit " + Started.ToString("HH:mm");
            if (eHeld != null) { eHeld.Text = n == 1 ? "1 Hinweis wartet" : n + " Hinweise warten"; eHeld.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed; }
            int cur = Ends.HasValue ? (int)Math.Round(total.TotalMinutes) : 0;
            foreach (var (m, chip) in chips)
                chip.Background = m == cur ? Ui.Br(Tone, 150) : Ui.Br(Colors.White, 22);
        }
    }

    /// <summary>Nach einem Modus: Liste der zurückgehaltenen Hinweise; antippen führt die ursprüngliche Aktion aus.</summary>
    public sealed partial class FocusSummaryActivity : Activity
    {
        readonly IslandWindow host;
        readonly List<FocusMissed> items;
        readonly TimeSpan duration;
        readonly IslandMode mode;
        Color Tone => ModeArt.Tone(mode);

        public FocusSummaryActivity(IslandWindow h, IslandMode m, List<FocusMissed> missed, TimeSpan dur)
        {
            host = h; mode = m; items = missed; duration = dur;
            Id = "focus-summary";
            Priority = 2;
        }

        public override double CompactWidth => 220;
        public override Size ExpandedSize => new Size(420, Math.Min(250, 96 + 30 * Math.Max(1, Math.Min(5, items.Count))));

        public override FrameworkElement BuildCompact() =>
            Ui.Row3(Ui.HStack(7, ModeArt.Icon(mode.Icon, 17, Ui.Br(Tone)), Ui.Text("Verpasst", 13, Ui.White)), null,
                    Ui.Text(items.Count.ToString(), 13, Ui.Br(Tone), true, true), new Thickness(13, 0, 15, 0));

        public override FrameworkElement BuildMinimal() => ModeArt.Icon(mode.Icon, 17, Ui.Br(Tone));

        public override FrameworkElement BuildExpanded()
        {
            var root = new StackPanel { Margin = new Thickness(22, 12, 22, 12) };
            root.Children.Add(Ui.PageHead("Das hast du verpasst", $"{mode.Name} · {(int)Math.Max(1, duration.TotalMinutes)} min · {Summary(items)}",
                ("", "Liste leeren", Clear)));
            if (items.Count == 0) root.Children.Add(Ui.EmptyState("", "Nichts verpasst"));
            foreach (var m in items.OrderByDescending(x => x.At).Take(5))
            {
                var g = new Grid { Margin = new Thickness(0, 1, 0, 1) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var icon = Ui.Glyph(CatGlyph(m.Category), 12, Ui.Br(CatColor(m.Category)));
                icon.Width = 18; icon.VerticalAlignment = VerticalAlignment.Center;
                var t = Ui.Text(m.Title + (string.IsNullOrEmpty(m.Subtitle) ? "" : " · " + m.Subtitle), 12.5, Ui.White, false);
                t.TextTrimming = TextTrimming.CharacterEllipsis;
                t.VerticalAlignment = VerticalAlignment.Center;
                var time = Ui.Text(m.At.ToString("HH:mm"), 11.5, Ui.Dim, false, true);
                time.Margin = new Thickness(8, 0, 0, 0);
                time.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(t, 1); Grid.SetColumn(time, 2);
                g.Children.Add(icon); g.Children.Add(t); g.Children.Add(time);
                var b = new Border { Child = g, Padding = new Thickness(4, 4, 4, 4), CornerRadius = new CornerRadius(8), Background = Brushes.Transparent, Cursor = Cursors.Hand };
                b.MouseEnter += (s, e) => b.Background = Ui.Br(Colors.White, 18);
                b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
                b.MouseLeftButtonDown += (s, e) => e.Handled = true;
                var item = m;
                b.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    Open(item);
                };
                root.Children.Add(b);
            }
            if (items.Count > 5) root.Children.Add(Ui.Text($"+ {items.Count - 5} ältere", 11.5, Ui.Dim, false));
            return root;
        }

        void Clear() { items.Clear(); Finished = true; host.Relayout(); }
        void Open(FocusMissed item)
        {
            try { if (item.Source != null && item.Source.OnTap()) return; } catch (Exception ex) { Program.Log(ex); }
            host.ReplayMissed(item);
        }

        /// <summary>„4 Nachrichten, 1 Download“.</summary>
        public static string Summary(List<FocusMissed> items)
        {
            if (items.Count == 0) return "nichts verpasst";
            var parts = items.GroupBy(i => i.Category).OrderByDescending(g => g.Count())
                             .Select(g => g.Count() + " " + CatName(g.Key, g.Count())).ToList();
            return string.Join(", ", parts);
        }

        static string CatName(string c, int n) => c switch
        {
            "message" => n == 1 ? "Nachricht" : "Nachrichten",
            "call" => n == 1 ? "Anruf" : "Anrufe",
            "download" => n == 1 ? "Download" : "Downloads",
            "github" => "× GitHub",
            "claude" => "× Claude",
            "reminder" => n == 1 ? "Erinnerung" : "Erinnerungen",
            "device" => n == 1 ? "Gerät" : "Geräte",
            "copy" => "× Kopiert",
            _ => n == 1 ? "Hinweis" : "Hinweise",
        };

        public static string CatGlyph(string c) => c switch
        {
            "call" => "\uE717",
            "message" => "", "download" => "", "github" => "", "claude" => "",
            "reminder" => "", "device" => "", "copy" => "", _ => "",
        };

        public static Color CatColor(string c) => c switch
        {
            "message" => Ui.Blue, "call" => Ui.Green, "download" => Ui.Green, "github" => Ui.WhiteC, "claude" => Logos.ClaudeOrange,
            "reminder" => Ui.Red, "device" => Ui.Purple, "copy" => Ui.Teal, _ => Ui.Gray,
        };
    }
}
