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
    /// <summary>Einstellungsseite „Jahreszeiten & Tage“: Jahreszeiten, eigene Tage (Geburtstage) und Feiertage.</summary>
    public partial class SetupWindow
    {
        static readonly CultureInfo SeasonDe = new CultureInfo("de-DE");
        static readonly (string Key, string Name)[] OwnKinds = { ("birthday", "Geburtstag"), ("me", "Mein Geburtstag"), ("other", "Anderer Tag") };
        static readonly (string Key, string Name)[] OwnLooks = { ("hearts", "Herzen"), ("confetti", "Konfetti"), ("stars", "Sterne"), ("candle", "Kerze (still)") };
        static readonly (string Key, string Name, string Text)[] FeastGroups =
        {
            ("christian", "Christlich", "Advent, Nikolaus, Weihnachten, Ostern, Pfingsten …"),
            ("muslim", "Muslimisch", "Ramadan, Zuckerfest, Opferfest, Aschura …"),
            ("jewish", "Jüdisch", "Chanukka, Pessach, Rosch ha-Schana, Jom Kippur …"),
        };
        readonly HashSet<string> openFeasts = new HashSet<string>();
        string newDayKind = "birthday";

        void BuildSeasons(StackPanel root)
        {
            void Again() => Later(() => { if (page == "seasons") ShowPage("seasons"); });

            // ---- Allgemein ----
            var top = new StackPanel();
            top.Children.Add(ToggleRow("Jahreszeiten und Feiertage zeigen", s.SeasonsOn, v => { s.SeasonsOn = v; s.Save(); }, out _));
            top.Children.Add(Divider());
            var strength = new[] { "dezent", "normal", "viel" };
            top.Children.Add(SegmentRow("Stärke", new[] { "Dezent", "Normal", "Viel" }, Math.Max(0, Array.IndexOf(strength, s.SeasonStrength)), i => { s.SeasonStrength = strength[i]; s.Save(); }));
            top.Children.Add(Divider());
            top.Children.Add(ToggleRow("Katzen verkleiden sich mit", s.SeasonCats, v => { s.SeasonCats = v; s.Save(); }, out _));
            top.Children.Add(Divider());
            top.Children.Add(ToggleRow("Claude-Büro schmückt sich mit", s.SeasonOffice, v => { s.SeasonOffice = v; s.Save(); }, out _));
            root.Children.Add(Card(top));
            root.Children.Add(Footer("Alle 10 Minuten bewegt sich etwa 20 Sekunden lang etwas, und wenn du mit der Maus auf die Island gehst. " +
                                     "Pause bei Vollbild, im Fokus und im Akkubetrieb. Das eigene Zubehör deiner Katzen kommt danach zurück. " +
                                     "Das Claude-Büro ist im Winter, an Weihnachten, Silvester und Halloween geschmückt."));

            // ---- Eigene Tage ----
            root.Children.Add(Header("Meine Tage"));
            var own = new StackPanel();
            foreach (var item in s.OwnDays.OrderBy(o => Feste.Valid(o) ? Feste.NextDay(o, DateTime.Today) : DateTime.MaxValue).ToList()) { own.Children.Add(OwnDayRow(item, Again)); own.Children.Add(Divider()); }
            AddOwnDayForm(own, Again);
            own.Children.Add(Divider());
            var soon = new[] { 0, 1, 3, 7 };
            own.Children.Add(SegmentRow("Vorher als Ring zeigen", new[] { "Nie", "1 Tag", "3 Tage", "1 Woche" }, Math.Max(0, Array.IndexOf(soon, s.OwnDaySoon)), i => { s.OwnDaySoon = soon[i]; s.Save(); }));
            own.Children.Add(Divider());
            own.Children.Add(ButtonRow(
                SmallButton("Vorschau: ich", () => host.TestApi("/test?event=season&own=me&alert=1")),
                SmallButton("Vorschau: andere", () => host.TestApi("/test?event=season&own=other&alert=1"))));
            root.Children.Add(Rows(own));
            root.Children.Add(Footer("Kommt jedes Jahr wieder, am Tag selbst mit einem Hinweis. Das Jahr ist freiwillig: Mit Jahr steht dabei, wie alt jemand wird. " +
                                     "Die Liste bleibt auf diesem PC."));

            // ---- Jahreszeiten ----
            root.Children.Add(Header("Jahreszeiten"));
            var list = new StackPanel();
            foreach (var key in new[] { "winter", "nye", "spring", "summer", "autumn", "halloween" })
            {
                if (list.Children.Count > 0) list.Children.Add(Divider());
                var d = Feste.Find(key);
                list.Children.Add(FeastRow(d, d.When, 16));
            }
            root.Children.Add(Card(list));
            root.Children.Add(Footer("Silvester zählt die Island die letzte Minute herunter, um Mitternacht gibt es 30 Sekunden Feuerwerk ohne Ton."));

            // ---- Feiertage ----
            root.Children.Add(Header("Feiertage"));
            var feasts = new StackPanel();
            foreach (var g in FeastGroups)
            {
                if (feasts.Children.Count > 0) feasts.Children.Add(Divider());
                bool open = openFeasts.Contains(g.Key);
                var pick = SmallButton(open ? "Zuklappen" : "Auswählen", () => { if (!openFeasts.Remove(g.Key)) openFeasts.Add(g.Key); Again(); });
                var sw = new AppleSwitch(Feste.GroupOn(g.Key, s), v =>
                {
                    if (g.Key == "christian") s.FeastsChristian = v; else if (g.Key == "muslim") s.FeastsMuslim = v; else s.FeastsJewish = v;
                    s.Save();
                });
                feasts.Children.Add(SeasonRow(g.Name, g.Text, 16, pick, sw));
                if (!open) continue;
                foreach (var d in Feste.All.Where(x => x.Group == g.Key).OrderBy(x => Feste.Next(x, DateTime.Now, s)?.From ?? DateTime.MaxValue))
                {
                    feasts.Children.Add(Divider());
                    feasts.Children.Add(FeastRow(d, FeastDate(d), 32));
                }
                if (g.Key != "muslim") continue;
                feasts.Children.Add(Divider());
                feasts.Children.Add(SegmentRow("Termine verschieben", new[] { "−1 Tag", "0", "+1 Tag" }, s.MuslimShift + 1, i => { s.MuslimShift = i - 1; s.Save(); Again(); }));
            }
            root.Children.Add(Card(feasts));
            root.Children.Add(Footer("Du kannst mehrere gleichzeitig einschalten. An stillen Tagen wie Karfreitag, Aschura oder Jom Kippur brennt nur eine Kerze. " +
                                     "Muslimische und jüdische Tage beginnen am Vorabend um 18 Uhr. Muslimische Termine sind nach dem Kalender von Mekka berechnet; " +
                                     "je nach Land und Gemeinde beginnt ein Fest einen Tag früher oder später. Alles wird auf diesem PC berechnet, ohne Internet."));
        }

        /// <summary>Test-Route: eine Feiertagsgruppe aufklappen und erfundene Tage zeigen (nichts davon wird gespeichert).</summary>
        public void OpenFeasts(string group, bool demo)
        {
            openFeasts.Clear();
            if (!string.IsNullOrEmpty(group)) openFeasts.Add(group);
            var keep = s.OwnDays;
            if (demo) s.OwnDays = new List<OwnDay>
            {
                new OwnDay { Me = true, Day = 14, Month = 5 }, new OwnDay { Name = "Mama", Day = 3, Month = 3, Year = DateTime.Today.Year - 49 },
                new OwnDay { Name = "Jahrestag", Birthday = false, Day = 12, Month = 8, Year = DateTime.Today.Year - 4 }
            };
            try { ShowPage("seasons"); } finally { s.OwnDays = keep; }
        }

        /// <summary>„ab 8. Februar 2027“, „9. bis 11. März 2027“.</summary>
        string FeastDate(FeastDef d)
        {
            if (!(Feste.Next(d, DateTime.Now, s) is (DateTime from, DateTime to))) return "";
            var a = Feste.FirstDay(d, from);
            var b = Feste.FirstDay(d, to).AddDays(-1);
            string text = a == b ? a.ToString("d. MMMM yyyy", SeasonDe)
                : a.Year != b.Year ? a.ToString("d. MMMM yyyy", SeasonDe) + " bis " + b.ToString("d. MMMM yyyy", SeasonDe)
                : a.ToString(a.Month == b.Month ? "d." : "d. MMMM", SeasonDe) + " bis " + b.ToString("d. MMMM yyyy", SeasonDe);
            return d.Look == "candle" ? text + ", stiller Tag" : text;
        }

        Control FeastRow(FeastDef d, string when, double left) => SeasonRow(d.Title, when, left,
            SmallButton("Vorschau", () => host.TestApi("/test?event=season&key=" + d.Key)),
            new AppleSwitch(!s.SeasonsOff.Contains(d.Key), v => { s.SeasonsOff.Remove(d.Key); if (!v) s.SeasonsOff.Add(d.Key); s.Save(); }));

        /// <summary>Zeile mit Titel, Untertitel und Bedienelementen rechts.</summary>
        static Grid SeasonRow(string title, string sub, double left, params Control[] right)
        {
            var g = new Grid { MinHeight = 52, Margin = new Thickness(left, 0, 12, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var name = Ui.Text(title, 14.5, Ui.White, false);
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            var line = Ui.Text(sub, 12, Ui.Dim, false);
            line.TextTrimming = TextTrimming.CharacterEllipsis;
            var texts = string.IsNullOrEmpty(sub) ? Ui.VStack(0, name) : Ui.VStack(1, name, line);
            texts.VerticalAlignment = VerticalAlignment.Center;
            texts.Margin = new Thickness(0, 6, 8, 6);
            g.Children.Add(texts);
            for (int i = 0; i < right.Length; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                right[i].VerticalAlignment = VerticalAlignment.Center;
                right[i].Margin = new Thickness(8, 0, 0, 0);
                Grid.SetColumn(right[i], i + 1);
                g.Children.Add(right[i]);
            }
            return g;
        }

        Control OwnDayRow(OwnDay o, Action again)
        {
            bool ok = Feste.Valid(o);
            var next = ok ? Feste.NextDay(o, DateTime.Today) : DateTime.Today;
            string age = ok ? Feste.AgeText(o, next) : "";
            string sub = ok ? (o.Birthday && !o.Me ? "Geburtstag, " : "") + next.ToString("d. MMMM", SeasonDe) + (age == "" ? "" : ", " + age) : "Datum ungültig";
            var days = Ui.Text(ok ? Countdowns.DaysText((int)(next - DateTime.Today).TotalDays) : "", 13, Ui.Br(Countdowns.Tint), false, true);
            var del = Ui.RoundButton("\uE74D", 11, () => { s.OwnDays.Remove(o); s.Save(); again(); }, 30, FieldBrush, Ui.Dim);
            del.SetValue(ToolTip.TipProperty, "Löschen");
            var right = new List<Control>();
            if (!o.Birthday) right.Add(MenuChip(OwnLooks, o.Look, v => { o.Look = v; s.Save(); again(); }));
            right.Add(days);
            right.Add(del);
            return SeasonRow(Feste.NameOf(o), sub, 16, right.ToArray());
        }

        /// <summary>Neuer Eintrag: Art, Name, Datum (TT.MM. oder TT.MM.JJJJ).</summary>
        void AddOwnDayForm(StackPanel list, Action again)
        {
            bool me = newDayKind == "me";
            var nameBox = Field("", 14, false);
            var dateBox = Field("", 14, false);
            Control Hint(TextBox box, string hint)
            {
                var ph = Ui.Text(hint, 14, Ui.Dim, false);
                ph.IsHitTestVisible = false;
                ph.Margin = new Thickness(2, 0, 0, 0);
                box.TextChanged += (o, e) => ph.IsVisible = !(box.Text.Length > 0);
                var g = new Grid();
                g.Children.Add(ph);
                g.Children.Add(box);
                return FieldWrap(new ContentControl { Content = g, Focusable = false });
            }
            var error = Ui.Text("", 12, Ui.Br(Ui.Red), false);
            error.Margin = new Thickness(16, 0, 12, 6);
            error.IsVisible = false;
            void Create()
            {
                string n = me ? "" : nameBox.Text.Trim();
                var day = ParseOwnDay(dateBox.Text.Trim());
                if (!me && n.Length == 0 || day == null)
                {
                    error.Text = day == null ? "Datum bitte als TT.MM. oder TT.MM.JJJJ, z. B. 14.05.1990." : "Bitte einen Namen eintragen.";
                    error.IsVisible = true;
                    return;
                }
                day.Name = n;
                day.Me = me;
                day.Birthday = newDayKind != "other";
                if (me) s.OwnDays.RemoveAll(o => o.Me);   // nur ein eigener Geburtstag
                s.OwnDays.Add(day);
                s.OwnDayShown = "";   // ist es heute, kommt der Hinweis noch
                newDayKind = "birthday";
                s.Save();
                again();
            }
            nameBox.KeyDown += (o, e) => { if (e.Key == Key.Enter) dateBox.Focus(); };
            dateBox.KeyDown += (o, e) => { if (e.Key == Key.Enter) Create(); };

            var row = new Grid { Margin = new Thickness(16, 9, 12, 9) };
            foreach (var w in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), new GridLength(128), GridLength.Auto }) row.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
            var kind = MenuChip(OwnKinds, newDayKind, v => { newDayKind = v; again(); });
            kind.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(kind);
            if (!me)
            {
                var name = Hint(nameBox, newDayKind == "birthday" ? "Name, z. B. Mama" : "Name, z. B. Jahrestag");
                name.Margin = new Thickness(8, 0, 0, 0);
                Grid.SetColumn(name, 1);
                row.Children.Add(name);
            }
            var date = Hint(dateBox, "TT.MM.JJJJ");
            date.Margin = new Thickness(8, 0, 0, 0);
            var add = SmallButton("Anlegen", Create);
            add.Margin = new Thickness(8, 0, 0, 0);
            add.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(date, 2); Grid.SetColumn(add, 3);
            row.Children.Add(date);
            row.Children.Add(add);
            list.Children.Add(row);
            list.Children.Add(error);
        }

        /// <summary>„14.05.“ (ohne Jahr), „14.05.1990“ oder „14.5.90“; null = kein gültiges, vergangenes Datum.</summary>
        public static OwnDay ParseOwnDay(string t)
        {
            var p = (t ?? "").Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (p.Length < 2 || p.Length > 3 || !int.TryParse(p[0], out int d) || !int.TryParse(p[1], out int m)) return null;
            int y = 0;
            if (p.Length == 3)
            {
                if (!int.TryParse(p[2], out y) || y < 0) return null;
                if (p[2].Length <= 2) y += y > DateTime.Today.Year % 100 ? 1900 : 2000;   // 90 → 1990, 05 → 2005
                if (y < 1800 || y > DateTime.Today.Year) return null;
                if (m is < 1 or > 12 || d < 1 || d > DateTime.DaysInMonth(y, m)) return null;   // 29.02. nur in Schaltjahren
            }
            var o = new OwnDay { Day = d, Month = m, Year = y };
            return Feste.Valid(o) ? o : null;
        }
    }
}
