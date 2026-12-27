using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DynamicIsland
{
    // Einstellungen › Modi: oben auswählen, darunter genau dieser Modus
    public sealed partial class SetupWindow
    {
        /// <summary>Modus, der gerade bearbeitet wird (auch „+“ in der Insel setzt ihn).</summary>
        public static string ModeKey = "arbeit";

        /// <summary>Name einer Seite für kurze Texte („Kalender zuerst“).</summary>
        public static string PageName(string key) => PageCatalog.FirstOrDefault(p => p.Key == key).Name ?? key;

        static readonly (string Key, string Label)[] ModeKinds =
        {
            ("message", "Nachrichten"), ("reminder", "Termine und Erinnerungen"), ("download", "Downloads und Spiele"), ("github", "GitHub"),
            ("claude", "Claude ist fertig"), ("device", "Geräte"), ("copy", "Kopieren"), ("other", "Sonstiges"),
        };

        void BuildModes(StackPanel root)
        {
            void Again() => Later(() => { if (page == "focus") ShowPage("focus"); });
            var m = ModeRules.Find(s, ModeKey) ?? s.Modes[0];
            ModeKey = m.Key;
            var tone = ModeArt.Tone(m);

            // ---- Auswahl ----
            root.Children.Add(Header("Modi"));
            var pick = new WrapPanel { Margin = new Thickness(10, 10, 10, 8) };
            foreach (var mode in s.Modes)
            {
                var x = mode;
                bool sel = x == m;
                var name = Ui.Text(x.Name, 12, sel ? Ui.White : Secondary, sel);
                name.HorizontalAlignment = HorizontalAlignment.Center;
                name.TextTrimming = TextTrimming.CharacterEllipsis;
                name.Margin = new Thickness(2, 5, 2, 0);
                var badge = ModeArt.Badge(x.Icon, ModeArt.Tone(x), 40, sel);
                badge.HorizontalAlignment = HorizontalAlignment.Center;
                var cell = new Border { Width = 92, Padding = new Thickness(0, 6, 0, 6), CornerRadius = new CornerRadius(10), Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = Ui.VStack(0, badge, name) };
                cell.MouseLeftButtonUp += (o, e) => { ModeKey = x.Key; Again(); };
                pick.Children.Add(cell);
            }
            if (s.Modes.Count < ModeRules.Max)
            {
                var plus = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), Background = FieldBrush, HorizontalAlignment = HorizontalAlignment.Center, Child = Ui.Glyph("\uE710", 15) };
                var name = Ui.Text("Eigener", 12, Secondary, false);
                name.HorizontalAlignment = HorizontalAlignment.Center;
                name.Margin = new Thickness(2, 5, 2, 0);
                var cell = new Border { Width = 92, Padding = new Thickness(0, 6, 0, 6), Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = Ui.VStack(0, plus, name) };
                cell.MouseLeftButtonUp += (o, e) => { if (ModeRules.Add(s) is { } fresh) { ModeKey = fresh.Key; s.Save(); Again(); } };
                pick.Children.Add(cell);
            }
            root.Children.Add(Card(pick));
            root.Children.Add(Footer("Einschalten über die Kachel „Modi“, ein Tastenkürzel (Einstellungen › Tastenkürzel) oder von selbst. Am Ende zeigt die Insel, was du verpasst hast. " +
                                     "Ein Modus gilt für die Insel. Die Banner von Windows selbst kommen weiter, dafür gibt es in Windows „Nicht stören“."));

            // ---- Dieser Modus ----
            root.Children.Add(Header(m.Name));
            var c = new StackPanel();
            if (!ModeRules.Standard(m.Key))
            {
                c.Children.Add(TextRow("Name", "Mein Modus", m.Name, v => { if (v.Length > 0) { m.Name = v.Length > 20 ? v.Substring(0, 20) : v; s.Save(); } Again(); }));
                c.Children.Add(Divider());
                var icons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
                foreach (var key in ModeRules.Icons)
                {
                    var k = key;
                    var b = ModeArt.Badge(k, tone, 30, k == m.Icon);
                    b.Margin = new Thickness(3); b.Cursor = Cursors.Hand;
                    b.MouseLeftButtonUp += (o, e) => { m.Icon = k; s.Save(); Again(); };
                    icons.Children.Add(b);
                }
                c.Children.Add(SideRow("Symbol", icons));
                c.Children.Add(Divider());
                c.Children.Add(ColorRow("Farbe", ModeRules.Colors, m.Color, v => { m.Color = v ?? ModeRules.Colors[0]; s.Save(); Again(); }));
                c.Children.Add(Divider());
            }
            int[] mins = { 25, 50, 90, 0 };
            int mi = Array.IndexOf(mins, m.Minutes);
            c.Children.Add(SegmentRow("Dauer von Hand", new[] { "25 min", "50 min", "90 min", "Ohne Ende" }, mi, i => { m.Minutes = mins[i]; s.Save(); }));
            c.Children.Add(Divider());
            bool on = host.ActiveMode == m;
            c.Children.Add(ButtonRow(
                FilledSmall(on ? "Beenden" : "Einschalten", () => { if (host.ActiveMode == m) host.StopFocus(true); else host.StartMode(m.Key); Again(); }),
                ModeRules.Standard(m.Key) ? SmallButton("Zurücksetzen", () => { ModeRules.Reset(s, m); s.Save(); Again(); })
                                          : SmallButton("Löschen", () => { if (host.ActiveMode == m) host.StopFocus(false); ModeRules.Remove(s, m); ModeKey = "arbeit"; s.Save(); Again(); }, true)));
            root.Children.Add(Card(c));

            // ---- Was kommt durch? ----
            root.Children.Add(Header("Das kommt durch"));
            var h = new StackPanel();
            string[] calls = { "all", "people", "none" };
            h.Children.Add(SegmentRow("Anrufe", new[] { "Alle", "Nur Personen", "Keine" }, Array.IndexOf(calls, m.Calls), i => { m.Calls = calls[i]; s.Save(); }));
            h.Children.Add(Divider());
            h.Children.Add(TextRow("Personen", "z. B. Mia, Papa", string.Join(", ", m.People), v => { m.People.Clear(); m.People.AddRange(Parts(v)); s.Save(); }));
            h.Children.Add(Divider());
            h.Children.Add(TextRow("Apps", "z. B. Teams, Discord", string.Join(", ", m.Apps), v => { m.Apps = Parts(v); s.Save(); }));
            foreach (var (k, label) in ModeKinds)
            {
                var kind = k;
                h.Children.Add(Divider());
                h.Children.Add(ToggleRow(label, !m.Hold.Contains(kind), v => { m.Hold.Remove(kind); if (!v) m.Hold.Add(kind); s.Save(); }, out _));
            }
            h.Children.Add(Divider());
            h.Children.Add(ToggleRow("Claude wartet auf dich, CI-Ergebnisse", m.Urgent, v => { m.Urgent = v; s.Save(); }, out _));
            h.Children.Add(Divider());
            h.Children.Add(TextRow("Diese Apps warten", "z. B. Outlook", string.Join(", ", m.HoldApps), v => { m.HoldApps = Parts(v); s.Save(); }));
            root.Children.Add(Card(h));
            root.Children.Add(Footer("Personen und Apps mit Komma trennen. Der Name muss so im Titel der Nachricht stehen. Personen kommen immer durch, auch aus Apps, die sonst warten. " +
                                     "Timer-Ende und „Akku fast leer“ kommen in jedem Modus. „Nur Personen“ ohne eingetragene Personen lässt alle Anrufe durch. " +
                                     "Die Namen bleiben auf diesem PC und stehen in keiner Sicherung."));

            // ---- AirPods ----
            root.Children.Add(Header("AirPods"));
            var a = new StackPanel();
            string[] pods = { "", "transparency", "adaptive", "anc" };
            a.Children.Add(SegmentRow("Beim Start", new[] { "Nichts ändern", "Transparenz", "Adaptiv", "ANC" }, Array.IndexOf(pods, m.AirPods), i => { m.AirPods = pods[i]; s.Save(); }));
            root.Children.Add(Card(a));
            root.Children.Add(Footer(s.AirPodsEnabled ? "Am Ende gilt wieder, was vorher eingestellt war – außer du hast inzwischen selbst umgeschaltet."
                                                      : "Dafür müssen die AirPods-Funktionen an sein (Einstellungen › Kopfhörer)."));

            // ---- Insel ----
            root.Children.Add(Header("So sieht die Insel aus"));
            var l = new StackPanel();
            var pages = new[] { ("", "Wie sonst") }.Concat(PageCatalog.Select(p => (p.Key, p.Name))).ToArray();
            l.Children.Add(SideRow("Seite beim Antippen", MenuChip(pages, m.FirstPage, v => { m.FirstPage = v; s.Save(); Again(); })));
            void Look(string label, bool value, Action<bool> set) { l.Children.Add(Divider()); l.Children.Add(ToggleRow(label, value, v => { set(v); s.Save(); }, out _)); }
            Look("Kein Licht am Rand", m.LightOff, v => m.LightOff = v);
            Look("Keine Kreise (außer Anruf und Timer)", m.RingsOff, v => m.RingsOff = v);
            Look("Katzen schlafen", m.CatsSleep, v => m.CatsSleep = v);
            Look("Gedimmt, solange die Maus weg ist", m.Dim, v => m.Dim = v);
            Look("Versteckt sich nach oben", m.Hide, v => m.Hide = v);
            root.Children.Add(Card(l));

            // ---- Von selbst ----
            root.Children.Add(Header("Von selbst einschalten"));
            var t = new StackPanel();
            t.Children.Add(ToggleRow("Nach Uhrzeit", m.AutoTime, v => { m.AutoTime = v; s.Save(); Again(); }, out _));
            if (m.AutoTime)
            {
                t.Children.Add(Divider());
                t.Children.Add(TextRow("Von", "09:00", m.From, v => { if (ModeRules.Clock(v) != null) { m.From = v; s.Save(); } Again(); }));
                t.Children.Add(Divider());
                t.Children.Add(TextRow("Bis", "17:00", m.To, v => { if (ModeRules.Clock(v) != null) { m.To = v; s.Save(); } Again(); }));
                t.Children.Add(Divider());
                t.Children.Add(SideRow("Tage", DayChips(m, tone)));
                t.Children.Add(Divider());
                t.Children.Add(ToggleRow("Am Wochenende den ganzen Tag", m.Weekend, v => { m.Weekend = v; s.Save(); }, out _));
            }
            t.Children.Add(Divider());
            t.Children.Add(ToggleRow("Wenn eine App vorne ist", m.AutoApps, v => { m.AutoApps = v; s.Save(); Again(); }, out _));
            if (m.AutoApps)
            {
                t.Children.Add(Divider());
                t.Children.Add(TextRow("Programme", "z. B. code, steam", string.Join(", ", m.StartApps), v => { m.StartApps = Parts(v).Select(x => x.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? x.Substring(0, x.Length - 4) : x).ToList(); s.Save(); }));
            }
            t.Children.Add(Divider());
            t.Children.Add(ToggleRow("Während eines Termins", m.AutoCalendar, v => { m.AutoCalendar = v; s.Save(); Again(); }, out _));
            if (m.AutoCalendar)
            {
                t.Children.Add(Divider());
                t.Children.Add(TextRow("Wort im Titel", "z. B. Lernen, Prüfung", m.Words, v => { m.Words = v; s.Save(); }));
            }
            t.Children.Add(Divider());
            string[] full = { "", "game", "video" };
            t.Children.Add(SegmentRow("Bei Vollbild", new[] { "Aus", "Spiel", "Video" }, Array.IndexOf(full, m.Full), i => { m.Full = full[i]; s.Save(); }));
            root.Children.Add(Card(t));
            root.Children.Add(Footer("Am Anfang ist alles aus. Von Hand geht vor: Hast du selbst einen Modus eingeschaltet, wechselt nichts von allein. Beendest du ihn, bleibt er aus, bis sein Auslöser einmal vorbei war. " +
                                     "Passen mehrere, gewinnt App oder Vollbild vor dem Termin und der Termin vor der Uhrzeit. Zeiten über Mitternacht gehen auch (23:00 bis 07:00)."));

            // ---- Pomodoro ----
            root.Children.Add(Header("Pomodoro"));
            var pm = new StackPanel();
            pm.Children.Add(ToggleRow("„Arbeiten“ läuft in jeder Fokusrunde mit", s.FocusWithPomodoro, v => { s.FocusWithPomodoro = v; s.Save(); }, out _));
            root.Children.Add(Card(pm));
        }

        static List<string> Parts(string text) => (text ?? "").Split(',', ';').Select(x => x.Trim()).Where(x => x.Length > 0).Distinct(StringComparer.CurrentCultureIgnoreCase).ToList();

        FrameworkElement DayChips(IslandMode m, Color tone)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            string[] names = { "Mo", "Di", "Mi", "Do", "Fr", "Sa", "So" };
            for (int i = 0; i < 7; i++)
            {
                int day = i + 1;
                var text = Ui.Text(names[i], 12, Ui.White, false);
                text.HorizontalAlignment = HorizontalAlignment.Center;
                text.VerticalAlignment = VerticalAlignment.Center;
                var b = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Margin = new Thickness(4, 0, 0, 0), Cursor = Cursors.Hand, Child = text };
                void Paint() => b.Background = m.Days.Contains(day) ? Ui.Br(tone, 170) : FieldBrush;
                Paint();
                b.MouseLeftButtonUp += (o, e) => { if (!m.Days.Remove(day)) m.Days.Add(day); m.Days.Sort(); s.Save(); Paint(); };
                row.Children.Add(b);
            }
            return row;
        }

        /// <summary>Zeile mit Text links und einem Bedienelement rechts.</summary>
        static Grid SideRow(string label, FrameworkElement right)
        {
            var g = new Grid { MinHeight = 48, Margin = new Thickness(16, 4, 12, 4) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var t = Ui.Text(label, 14.5, Ui.White, false);
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Margin = new Thickness(0, 0, 16, 0);
            right.HorizontalAlignment = HorizontalAlignment.Right;
            right.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(right, 1);
            g.Children.Add(t);
            g.Children.Add(right);
            return g;
        }

        /// <summary>Textzeile mit Beispiel im leeren Feld; gespeichert wird beim Verlassen oder mit Enter.</summary>
        static FrameworkElement TextRow(string label, string hint, string value, Action<string> commit)
        {
            var box = Field(value, 14, false);
            var ph = Ui.Text(hint, 14, Ui.Dim, false);
            ph.IsHitTestVisible = false;
            ph.VerticalAlignment = VerticalAlignment.Center;
            ph.Margin = new Thickness(2, 0, 0, 0);
            void Show() => ph.Visibility = box.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
            Show();
            box.TextChanged += (o, e) => Show();
            string saved = value ?? "";
            void Done() { var v = box.Text.Trim(); if (v == saved) return; saved = v; commit(v); }
            box.LostFocus += (o, e) => Done();
            box.KeyDown += (o, e) => { if (e.Key == Key.Enter) { e.Handled = true; Done(); } };
            var inner = new Grid();
            inner.Children.Add(ph);
            inner.Children.Add(box);
            var wrap = FieldWrap(new ContentControl { Content = inner, Focusable = false });
            wrap.Width = 280;
            return SideRow(label, wrap);
        }
    }
}
