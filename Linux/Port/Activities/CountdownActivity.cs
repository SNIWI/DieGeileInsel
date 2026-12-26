using System;
using System.Collections.Generic;
using System.Globalization;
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
namespace DynamicIsland
{
    /// <summary>Gemeinsame Rechnung für Countdowns: Datum lesen, Tage zählen, Text „in 3 Tagen“.</summary>
    public static class Countdowns
    {
        public const string Glyph = "\uE823";   // Uhr mit Pfeil
        public static readonly Color Tint = Color.FromRgb(255, 55, 95);
        static readonly CultureInfo De = new CultureInfo("de-DE");

        static DateTime? Day(string t) => DateTime.TryParseExact(t ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.Date : null;
        public static DateTime? DateOf(CountdownItem c) => Day(c?.Date);
        /// <summary>Ab wann der Ring zählt; ohne Angabe ab heute.</summary>
        public static DateTime StartOf(CountdownItem c) => Day(c?.Start) ?? DateTime.Today;

        /// <summary>So viel ist schon rum: 0 zu Beginn des Starttags, 1 am Tag selbst. Zählt laufend, nicht nur um Mitternacht.</summary>
        public static double Elapsed(CountdownItem c, DateTime? at = null)
        {
            if (DateOf(c) is not DateTime to) return 0;
            DateTime now = at ?? DateTime.Now, from = StartOf(c);
            if (now >= to) return 1;
            return from >= to ? 0 : Math.Max(0, (now - from).TotalDays / (to - from).TotalDays);
        }

        const double FirstBit = .04;
        /// <summary>So weit ist der Ring geschlossen. Ab dem Starttag ist immer ein Stück zu sehen, sonst sieht er am Anfang kaputt aus.</summary>
        public static double Ring(CountdownItem c, DateTime? at = null)
        {
            double v = Elapsed(c, at);
            return DateOf(c) is DateTime to && StartOf(c) < to && StartOf(c) <= (at ?? DateTime.Now) ? Math.Max(FirstBit, v) : v;
        }

        /// <summary>Tage in der Mitte des kleinen Rings.</summary>
        public static string Number(int d) => d > 999 ? "…" : Math.Max(0, d).ToString();

        /// <summary>Countdowns ohne Starttag (aus älteren Versionen) zählen ab heute; true = etwas eingetragen.</summary>
        public static bool FillStarts(Settings s)
        {
            bool any = false;
            foreach (var c in s.Countdowns.Where(c => Day(c.Start) == null)) { c.Start = DateTime.Today.ToString("yyyy-MM-dd"); any = true; }
            return any;
        }

        public static int DaysLeft(CountdownItem c) => DateOf(c) is DateTime d ? (int)(d - DateTime.Today).TotalDays : int.MinValue;

        /// <summary>Beispiele der Vorschau (nur im Speicher, nie gespeichert); null = echte Liste.</summary>
        public static List<CountdownItem> Demo;
        public static DateTime DemoUntil;

        /// <summary>Kommende (und heutige) Countdowns, der nächste zuerst.</summary>
        public static List<CountdownItem> Upcoming(Settings s) =>
            ((Demo != null && DateTime.Now < DemoUntil ? Demo : null) ?? s?.Countdowns ?? new List<CountdownItem>()).Where(c => DaysLeft(c) >= 0).OrderBy(DaysLeft).ToList();

        /// <summary>Schlüssel eines Eintrags (Name und Tag).</summary>
        public static string KeyOf(CountdownItem c) => c.Name + "|" + c.Date;

        /// <summary>Countdowns mit eigenem Ring: der nächste immer, weitere mit Stern oder wenn höchstens CountdownSoonDays Tage fehlen.</summary>
        public static List<CountdownItem> WithRing(Settings s) =>
            Upcoming(s).Where((c, i) => i == 0 || c.Important || DaysLeft(c) <= s.CountdownSoonDays).GroupBy(KeyOf).Select(g => g.First()).ToList();

        /// <summary>Eigene Tage (Geburtstage …) als Einträge: von „from“ bis „to“ Tage im Voraus.</summary>
        static List<CountdownItem> Own(Settings s, int from, int to) =>
            s == null || Demo != null && DateTime.Now < DemoUntil ? new List<CountdownItem>()
            : Feste.OwnList(s).Select(o => (o, d: Feste.NextDay(o, DateTime.Today))).Where(x => (x.d - DateTime.Today).TotalDays is double n && n >= from && n <= to)
                .Select(x => new CountdownItem { Name = x.o.Me ? "Geburtstag" : Feste.NameOf(x.o), Date = x.d.ToString("yyyy-MM-dd"), Start = Feste.InYear(x.o, x.d.Year - 1).ToString("yyyy-MM-dd") }).ToList();   // zählt ab dem letzten Mal

        /// <summary>Eigene Tage, die bald da sind: Ring neben der Island (am Tag selbst übernimmt die Deko).</summary>
        public static List<CountdownItem> OwnSoon(Settings s) => Own(s, 1, s?.OwnDaySoon ?? 0);

        /// <summary>Für die Seite: Countdowns und eigene Tage der nächsten 30 Tage.</summary>
        public static List<CountdownItem> ForPage(Settings s) => Upcoming(s).Concat(Own(s, 0, 30)).OrderBy(DaysLeft).ToList();

        public static string DaysText(int d) => d switch { 0 => "Heute", 1 => "Morgen", _ => d + " Tage" };

        public static string DateText(CountdownItem c) => DateOf(c) is DateTime d ? d.ToString("ddd, d. MMMM yyyy", De) : "";
    }

    /// <summary>
    /// Seite „Countdown“: die nächsten Tage, auf die man wartet (Urlaub, Geburtstag …), als Karten mit großer Zahl.
    /// Eintragen unter Einstellungen › Werkzeuge › Countdown.
    /// </summary>
    public sealed partial class CountdownActivity : Activity, IToolPage
    {
        readonly IslandWindow host;
        string shownKey;

        public CountdownActivity(IslandWindow h)
        {
            host = h;
            Id = "countdown";
            Priority = 1;
        }

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(420, 240);

        public override Control BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Countdowns.Glyph, 14, Ui.Br(Countdowns.Tint)), Ui.Text("Countdown", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override Control BuildMinimal() => Ui.Glyph(Countdowns.Glyph, 14, Ui.Br(Countdowns.Tint));

        static string Key(List<CountdownItem> l) => DateTime.Today.ToString("yyyyMMdd") + string.Join("|", l.Select(c => c.Name + "@" + c.Date + "@" + c.Start));

        readonly List<(TimerRing Ring, CountdownItem Item)> rings = new List<(TimerRing, CountdownItem)>();

        public override Control BuildExpanded()
        {
            var list = Countdowns.ForPage(host.Settings).Take(4).ToList();
            shownKey = Key(list);
            rings.Clear();
            var root = new Grid { Margin = new Thickness(24, 10, 24, 12) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var title = Ui.Text("Countdown", 19, Ui.White);
            title.VerticalAlignment = VerticalAlignment.Center;
            var gear = Ui.CircleButton("\uE710", () => host.OpenSetup("tools"), 30);   // Plus
            gear.SetValue(ToolTip.TipProperty, "Countdown hinzufügen");
            Grid.SetColumn(gear, 1);
            head.Children.Add(title);
            head.Children.Add(gear);
            root.Children.Add(head);

            if (list.Count == 0)
            {
                var empty = Ui.EmptyState(Countdowns.Glyph, "Noch keine Countdowns", "Hinzufügen", () => host.OpenSetup("tools"));
                Grid.SetRow(empty, 1);
                root.Children.Add(empty);
                return root;
            }

            bool two = list.Count > 2;
            var grid = new UniformGrid { Columns = two ? 2 : 1, Rows = two ? (list.Count + 1) / 2 : list.Count, Margin = new Thickness(-4, 8, -4, 0) };
            Grid.SetRow(grid, 1);
            foreach (var c in list) grid.Children.Add(Card(c, two));
            root.Children.Add(grid);
            return root;
        }

        Control Card(CountdownItem c, bool small)
        {
            int d = Countdowns.DaysLeft(c);
            bool today = d == 0;
            var num = Ui.Text(today ? "🎉" : d.ToString(), today ? 17 : d > 999 ? 12.5 : d > 99 ? 16 : small ? 19 : 21, Ui.White, false, true);
            num.FontWeight = FontWeight.SemiBold;
            num.HorizontalAlignment = HorizontalAlignment.Center;
            var unit = Ui.Text(today ? "Heute" : d == 1 ? "Tag" : "Tage", 9, Ui.Br(Colors.White, 200), false);
            unit.HorizontalAlignment = HorizontalAlignment.Center;
            // Der Ring zeigt, wie viel seit dem Anlegen schon rum ist
            double size = small ? 56 : 62;
            var badge = new TimerRing(size, 4, Countdowns.Tint) { Margin = new Thickness(0, 5, 0, 5), VerticalAlignment = VerticalAlignment.Center }.Shine(Color.FromRgb(255, 159, 10));
            badge.Set(Countdowns.Ring(c), false);
            rings.Add((badge, c));
            badge.SetValue(ToolTip.TipProperty, "Zählt ab " + Countdowns.StartOf(c).ToString("d. MMMM yyyy", new CultureInfo("de-DE")));
            badge.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Children = { num, unit } });
            var name = Ui.Text(c.Name, small ? 13.5 : 15, Ui.White);
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            var date = Ui.Text(Countdowns.DateText(c), small ? 11 : 12, Ui.Dim, false);
            date.TextTrimming = TextTrimming.CharacterEllipsis;
            var texts = Ui.VStack(1, name, date);
            texts.Margin = new Thickness(11, 0, 4, 0);
            texts.VerticalAlignment = VerticalAlignment.Center;
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(texts, 1);
            g.Children.Add(badge);
            g.Children.Add(texts);
            return new Border { CornerRadius = new CornerRadius(16), Background = Ui.Br(Colors.White, 14), Padding = new Thickness(10, 0, 10, 0), Margin = new Thickness(4, 3, 4, 3), Child = g };
        }

        public override void Update()
        {
            // um Mitternacht oder nach Änderungen in den Einstellungen neu aufbauen
            if (host.IsShown(this) && Key(Countdowns.ForPage(host.Settings).Take(4).ToList()) != shownKey) host.Rebuild(this);
            else foreach (var (ring, item) in rings) ring.Set(Countdowns.Ring(item), false);
        }
    }

    /// <summary>
    /// Ein Countdown als kleiner Ring neben der Island: Tage in der Mitte, der Ring füllt sich vom Starttag bis zum Tag selbst.
    /// Drüberfahren zeigt „Urlaub · 3 Tage“, Antippen öffnet die Seite. Welche einen Ring bekommen: Countdowns.WithRing.
    /// </summary>
    public sealed partial class CountdownPillActivity : Activity
    {
        readonly IslandWindow host;
        string shown;
        TimerRing live;   // schließt sich laufend weiter

        public readonly CountdownItem Item;

        public CountdownPillActivity(IslandWindow h, CountdownItem item)
        {
            host = h;
            Item = item;
            Id = "countdown-pill|" + Countdowns.KeyOf(item);
            Priority = -Math.Max(0, Countdowns.DaysLeft(item));   // der nächste zuerst
        }

        public override bool CanExpand => false;
        public override bool PreferBubble => true;
        public override double CompactWidth => 230;
        public override double BubbleHoverWidth => 200;

        CountdownItem Next => Item;

        string Text(CountdownItem c) => c == null ? "" : c.Name + "|" + Countdowns.DaysText(Countdowns.DaysLeft(c)) + "|" + c.Start;

        public override Control BuildCompact()
        {
            var c = Next;
            shown = Text(c);
            var name = Ui.Text(c?.Name ?? "Countdown", 13, Ui.White);
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            var right = Ui.Text(c == null ? "" : Countdowns.DaysText(Countdowns.DaysLeft(c)), 13, Ui.Br(Countdowns.Tint), false, true);
            return Ui.Row3(Ui.HStack(7, Ui.Glyph(Countdowns.Glyph, 14, Ui.Br(Countdowns.Tint)), name), null, right, new Thickness(13, 0, 15, 0));
        }

        public override Control BuildMinimal()
        {
            var c = Next;
            shown = Text(c);   // sonst baut Update den Ring in jedem Takt neu
            int d = c == null ? 0 : Countdowns.DaysLeft(c);
            var ring = new TimerRing(28, 2.6, Countdowns.Tint).Shine(Color.FromRgb(255, 159, 10));
            ring.Set(Countdowns.Ring(c), false);
            live = ring;
            var num = Ui.Text(Countdowns.Number(d), d > 99 ? 8.5 : 11, Ui.White, true, true);
            num.HorizontalAlignment = HorizontalAlignment.Center;
            num.VerticalAlignment = VerticalAlignment.Center;
            ring.Children.Add(num);
            return ring;
        }

        public override Control BuildBubbleHover()
        {
            var c = Next;
            var ring = BuildMinimal();
            var name = Ui.Text(c?.Name ?? "Countdown", 12.5, Ui.White, true, true);
            name.MaxWidth = 88;
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            var days = Ui.Text(c == null ? "" : Countdowns.DaysText(Countdowns.DaysLeft(c)), 12.5, Ui.Br(Countdowns.Tint), true, true);
            var row = Ui.HStack(7, ring, name, days);
            row.Margin = new Thickness(4, 0, 0, 0);
            return row;
        }

        public override void Update()
        {
            if (Text(Next) != shown) host.Rebuild(this);
            else live?.Set(Countdowns.Ring(Next), false);
        }

        public override bool OnTap() { host.ShowCountdown(); return true; }
    }
}
