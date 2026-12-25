using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>Einstellungen › Zelda-Layouts › Karte: Pins, Uhr am Rand, Puls, Klick, Mausrad, Schnellrad und Merker (Regeln: Services/Kartenrand.cs).</summary>
    public partial class SetupWindow
    {
        const string RimSub = "karte";   // gameSub: statt der Welten ist die Karte offen
        string rimKind = "termin";       // Art, deren Farbe gerade geändert wird

        static readonly string[] rimTickNames = { "Aus", "Punkte", "Striche", "Zahlen" }, rimSizeNames = { "Klein", "Normal", "Groß" }, rimPulseNames = { "Aus", "Sanft", "Deutlich" };
        static readonly (string, string)[] rimNotes = { ("off", "Nichts"), ("in", "„in 28 Min.“"), ("time", "Uhrzeit"), ("name", "Name") };

        void BuildRim(StackPanel root, Action again)
        {
            var r = s.MapRim;
            void Set(Action change, bool rebuild = false, bool show = true) { change(); s.Save(); host.GameChanged(); if (show) host.RimPreview(); if (rebuild) again(); }
            FrameworkElement Toggle(string title, string sub, bool on, Action<bool> to, bool rebuild = false) => SeasonRow(title, sub, 16, new AppleSwitch(on, v => Set(() => to(v), rebuild)));
            FrameworkElement Pick<T>(string title, string[] names, T[] values, T now, Action<T> to, bool rebuild = false, bool show = true) => SegmentRow(title, names, Math.Max(0, Array.IndexOf(values, now)), i => Set(() => to(values[i]), rebuild, show));

            var back = Ui.Text("‹ Zelda-Layouts", 14.5, BlueBrush, true);
            var name = Ui.Text("Karte", 17, Ui.White, true);
            name.Margin = new Thickness(14, 0, 0, 0);
            back.VerticalAlignment = name.VerticalAlignment = VerticalAlignment.Center;
            var link = new Border { Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = back, Padding = new Thickness(4, 6, 6, 6) };
            link.MouseLeftButtonUp += (o, e) => ShowGame(null);
            AutomationProperties.SetName(link, "Zurück zu Zelda-Layouts");
            root.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 0), Children = { link, name } });
            root.Children.Add(FullWidth());

            // ---- Inhalt ----
            root.Children.Add(Header("Karte"));
            string map = Wahl.Karten.Any(k => k.Key == s.LayoutMap) ? s.LayoutMap : "tag";
            var first = Rows(
                SeasonRow("Was die Karte zeigt", "Die Uhr am Rand gibt es bei „Mein Tag“", 16, MenuChip(Wahl.Karten, map, v => Set(() => s.LayoutMap = v, true))),
                Toggle("Uhr mit Pins am Rand", "Aus: die Karte wie vorher", r.On, v => r.On = v, true),
                ButtonRow(SmallButton("Vorschau", () => host.RimPreview()), SmallButton("Vorschau: Puls", () => { host.RimPreview(); host.TestApi("/test?event=maprim&beat=1"); }),
                          SmallButton("Vorschau: Schnellrad", () => { host.RimPreview(); AfterMs(700, () => host.TestApi("/test?event=maprim&wheel=1")); })));
            root.Children.Add(first);
            root.Children.Add(Footer("Für Breath of the Wild und Tears of the Kingdom. Der Rand der Karte ist eine Uhr: Jeder Pin sitzt bei seiner Uhrzeit, der helle Bogen reicht von jetzt bis zum nächsten. " +
                                     "Fahr mit der Maus über einen Pin, um zu sehen, was es ist, ein Klick öffnet die Seite. Die Vorschau zeigt Beispiele."));

            if (r.On)
            {
                // ---- Pins ----
                root.Children.Add(Header("Pins"));
                var pins = new StackPanel();
                foreach (var (key, title) in Rim.Kinds)
                {
                    if (pins.Children.Count > 0) pins.Children.Add(Divider());
                    pins.Children.Add(ToggleRow(title, !r.Hidden.Contains(key), v => Set(() => { r.Hidden.Remove(key); if (!v) r.Hidden.Add(key); }), out _));
                }
                root.Children.Add(Card(pins));
                r.Colors.TryGetValue(rimKind, out var hex);
                var look = Rows(
                    SeasonRow("Farbe ändern von", null, 16, MenuChip(Rim.Kinds, rimKind, v => { rimKind = v; again(); })),
                    PaintRow("Farbe", "Vom Spiel", hex, false, v => Set(() => { if (string.IsNullOrEmpty(v)) r.Colors.Remove(rimKind); else r.Colors[rimKind] = v; }, true), RingColors.Skip(2)),
                    Pick("Größe", rimSizeNames, Rim.Sizes, r.Size, v => r.Size = v),
                    Pick("So weit voraus", new[] { "6 Std.", "12 Std.", "24 Std." }, Rim.Spans, r.Hours, v => r.Hours = v),
                    Toggle("Auch in der kleinen Ansicht", "Dort als farbige Punkte", r.Small, v => r.Small = v));
                look.Margin = new Thickness(0, 10, 0, 0);
                root.Children.Add(look);
                root.Children.Add(Footer("Bei 24 Stunden ist der Rand eine Uhr für den ganzen Tag, mit dem Mittag oben. Sonnenuntergang und Regen brauchen das Wetter, „Akku leer“ schätzt Windows."));

                // ---- Uhr ----
                root.Children.Add(Header("Uhr"));
                root.Children.Add(Rows(
                    Pick("Stunden am Rand", rimTickNames, Rim.TickKinds, r.Ticks, v => r.Ticks = v),
                    Toggle("Bogen bis zum nächsten Pin", null, r.Arc, v => r.Arc = v),
                    SeasonRow("Text in der Karte", "Zum nächsten Pin", 16, MenuChip(rimNotes, r.Note, v => Set(() => r.Note = v, true)))));

                // ---- Puls ----
                root.Children.Add(Header("Puls"));
                var pulse = new List<FrameworkElement> { Pick("Vor einem Termin pulsieren", rimPulseNames, Rim.Pulses, r.Pulse, v => r.Pulse = v, true) };
                if (r.Pulse != "off")
                {
                    pulse.Add(Pick("Ab", new[] { "10 Min. vorher", "30 Min.", "1 Std." }, Rim.Froms, r.PulseFrom, v => r.PulseFrom = v));
                    pulse.Add(Pick("Bei", new[] { "Terminen und Merkern", "Allen Pins" }, new[] { false, true }, r.PulseAll, v => r.PulseAll = v));
                }
                root.Children.Add(Rows(pulse.ToArray()));
                root.Children.Add(Footer("Je näher der Termin, desto schneller und öfter. Dazwischen steht die Karte still und braucht keine Leistung."));
            }

            // ---- Bedienung ----
            root.Children.Add(Header("Bedienung"));
            var use = new List<FrameworkElement> { Pick("Klick in die Mitte", new[] { "Passende Seite", "Schnellrad" }, new[] { "page", "wheel" }, r.Click, v => r.Click = v, true) };
            if (r.Click == "wheel")
            {
                var tiles = DashTiles.All.Where(t => !t.Emoji).Select(t => (t.Key, t.Short ?? t.Label)).ToArray();
                var wheel = Rim.EightOf(r.Wheel);
                string[] places = { "Oben", "Oben rechts", "Rechts", "Unten rechts", "Unten", "Unten links", "Links", "Oben links" };
                for (int i = 0; i < 8; i++)
                {
                    int n = i;
                    use.Add(SeasonRow(places[i], null, 32, MenuChip(tiles, wheel[i], v => Set(() =>
                    {
                        int old = wheel.IndexOf(v);   // schon im Rad: Plätze tauschen
                        if (old >= 0) wheel[old] = wheel[n];
                        wheel[n] = v; r.Wheel = wheel;
                    }, true, false))));
                }
            }
            use.Add(Toggle("Mausrad blättert", "Über der Karte: Wetter, Musik, Timer …", r.Scroll, v => r.Scroll = v, true));
            use.Add(Toggle("Punkte unter der Karte", "Einer für jeden Inhalt, zum Anklicken", r.Dots, v => r.Dots = v, true));
            root.Children.Add(Rows(use.ToArray()));
            if (r.Scroll || r.Dots)
            {
                var faces = new StackPanel();
                foreach (var key in Rim.Faces)
                {
                    if (faces.Children.Count > 0) faces.Children.Add(Divider());
                    faces.Children.Add(ToggleRow("„" + Wahl.Karten.First(k => k.Key == key).Name + "“ beim Blättern", !r.SkipFaces.Contains(key), v => Set(() => { r.SkipFaces.Remove(key); if (!v) r.SkipFaces.Add(key); }), out _));
                }
                var card = Card(faces);
                card.Margin = new Thickness(0, 10, 0, 0);
                root.Children.Add(card);
                root.Children.Add(Footer("Was gerade nichts zu zeigen hat, wird übersprungen, zum Beispiel Musik ohne Musik."));
            }

            // ---- Merker ----
            root.Children.Add(Header("Merker"));
            var marks = new List<FrameworkElement>
            {
                Toggle("Klick auf eine Uhrzeit setzt einen Merker", "Am Rand der Karte, ein Rechtsklick löscht ihn", r.Marks, v => r.Marks = v),
                Pick("Meldet sich", new[] { "Pünktlich", "5 Min. vorher", "10 Min. vorher" }, Rim.Earlies, r.Early, v => r.Early = v, false, false)
            };
            foreach (var m in s.MapMarks.OrderBy(m => m.At).ToList()) marks.Add(MarkRow(m, again));
            root.Children.Add(Rows(marks.ToArray()));
            root.Children.Add(Footer("Zur Uhrzeit kommt ein Hinweis, auch wenn du das Layout inzwischen ausgeschaltet hast. War der PC aus, kommt er beim nächsten Start. Merker bleiben auf diesem PC."));
        }

        static void AfterMs(double ms, Action a)
        {
            var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            t.Tick += (o, e) => { t.Stop(); a(); };
            t.Start();
        }

        /// <summary>Ein gesetzter Merker: Uhrzeit, Name zum Ändern und Löschen.</summary>
        FrameworkElement MarkRow(MapMark m, Action again)
        {
            var box = Field(m.Text ?? "", 14, false);
            var hint = Ui.Text("Name", 14, Ui.Dim, false);
            hint.IsHitTestVisible = false; hint.Margin = new Thickness(2, 0, 0, 0);
            hint.Visibility = box.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
            box.TextChanged += (o, e) => { m.Text = box.Text.Trim(); hint.Visibility = box.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible; };
            box.LostKeyboardFocus += (o, e) => host.MarksChanged();
            var g = new Grid { Width = 230 };
            g.Children.Add(hint); g.Children.Add(box);
            var del = Ui.RoundButton("\uE74D", 11, () => { s.MapMarks.Remove(m); host.MarksChanged(); again(); }, 30, FieldBrush, Ui.Dim);
            del.ToolTip = "Löschen";
            string day = m.At.Date == DateTime.Today ? "Heute" : m.At.Date == DateTime.Today.AddDays(1) ? "Morgen" : m.At.ToString("d. MMMM", SeasonDe);
            return SeasonRow(m.At.ToString("H:mm") + " Uhr", day, 16, FieldWrap(new ContentControl { Content = g, Focusable = false }), del);
        }
    }
}
