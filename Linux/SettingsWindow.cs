using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace DynamicIsland.Linux
{
    /// <summary>Einstellungen: Allgemein, Wetter, Weltuhr, Kalender, Seiten.</summary>
    public sealed class SettingsWindow : Window
    {
        static SettingsWindow open;
        static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        readonly IslandWindow island;
        readonly Settings s;
        StackPanel cityList;
        TextBlock cityStatus;

        public static void ShowFor(IslandWindow island)
        {
            if (open != null) { open.Activate(); return; }
            open = new SettingsWindow(island);
            open.Closed += (a, b) => open = null;
            open.Show();
        }

        SettingsWindow(IslandWindow island)
        {
            this.island = island;
            s = island.Settings;
            Title = "Die Geile Insel – Einstellungen";
            Width = 560; Height = 700;
            MinWidth = 440; MinHeight = 400;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = new SolidColorBrush(Color.FromRgb(0x12, 0x12, 0x14));
            FontFamily = Ui.Font;

            var root = new StackPanel { Margin = new Thickness(24, 20, 24, 28), Spacing = 6 };
            root.Children.Add(new TextBlock { Text = "Einstellungen", FontSize = 26, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 0, 0, 6) });

            // ---- Allgemein ----
            var general = Section(root, "Allgemein");
            general.Children.Add(Check("Mit dem Rechner starten", Settings.Autostart, v => Settings.Autostart = v));
            general.Children.Add(Check("Sekunden auf der Startseite", s.ShowSeconds, v => s.ShowSeconds = v));
            general.Children.Add(Check("Hinweis bei neuem Titel", s.TrackAlerts, v => s.TrackAlerts = v));
            general.Children.Add(Check("Hinweise zu Akku und Ladekabel", s.BatteryAlerts, v => s.BatteryAlerts = v));
            var offset = new NumericUpDown { Minimum = 0, Maximum = 200, Increment = 2, Value = s.TopOffset, Width = 140, FormatString = "0" };
            offset.ValueChanged += (a, e) => { s.TopOffset = (int)(offset.Value ?? 0); Apply(); };
            general.Children.Add(Labeled("Abstand vom oberen Rand (Pixel) – z. B. unter der GNOME-Leiste", offset));
            int screens = island.Screens?.All?.Count ?? 1;
            if (screens > 1)
            {
                var sc = new ComboBox { Width = 200, ItemsSource = Enumerable.Range(0, screens).Select(i => i == 0 ? "Hauptbildschirm" : "Bildschirm " + (i + 1)).ToList(), SelectedIndex = Math.Clamp(s.Screen, 0, screens - 1) };
                sc.SelectionChanged += (a, e) => { s.Screen = sc.SelectedIndex; Apply(); };
                general.Children.Add(Labeled("Bildschirm", sc));
            }
            var colors = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            foreach (var c in new[] { Ui.Blue, Ui.Green, Ui.Orange, Ui.Pink, Ui.Purple, Ui.Teal, Ui.Yellow, Colors.White })
            {
                var cc = c;
                var dot = new Border
                {
                    Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = new SolidColorBrush(c),
                    BorderBrush = Brushes.White, BorderThickness = new Thickness(Ui.ParseColor(s.Accent, Ui.Blue) == c ? 2.5 : 0),
                };
                Ui.Press(dot, () =>
                {
                    s.Accent = $"#{cc.R:X2}{cc.G:X2}{cc.B:X2}";
                    foreach (var d in colors.Children.OfType<Border>()) d.BorderThickness = new Thickness(0);
                    dot.BorderThickness = new Thickness(2.5);
                    Apply();
                });
                colors.Children.Add(dot);
            }
            general.Children.Add(Labeled("Akzentfarbe", colors));

            // ---- Wetter ----
            var weather = Section(root, "Wetter");
            var city = new TextBox { Text = s.WeatherCity, Watermark = "Stadt, z. B. Berlin", Width = 260 };
            city.LostFocus += (a, e) => { if ((city.Text ?? "").Trim() != s.WeatherCity) { s.WeatherCity = (city.Text ?? "").Trim(); Apply(); } };
            weather.Children.Add(Labeled("Ort (Daten: Open-Meteo, ohne Konto)", city));

            // ---- Weltuhr ----
            var world = Section(root, "Weltuhr");
            world.Children.Add(Hint("Öffnet sich auch durch Antippen der Uhr auf der Startseite. Bis zu 6 Städte."));
            cityList = new StackPanel { Spacing = 4 };
            world.Children.Add(cityList);
            var add = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 4, 0, 0) };
            var q = new TextBox { Watermark = "Stadt suchen …", Width = 220 };
            var addBtn = new Button { Content = "Hinzufügen" };
            cityStatus = Hint("");
            async Task AddCity()
            {
                if (s.WorldClocks.Count >= 6) { cityStatus.Text = "Höchstens 6 Städte."; return; }
                addBtn.IsEnabled = false; cityStatus.Text = "Suche …";
                try
                {
                    var c = await FindCityAsync(q.Text);
                    if (c == null) cityStatus.Text = "Nicht gefunden.";
                    else { s.WorldClocks.Add(c); q.Text = ""; cityStatus.Text = c.Name + " hinzugefügt."; FillCities(); Apply(); }
                }
                catch (Exception ex) { Program.Log(ex); cityStatus.Text = "Suche fehlgeschlagen (keine Verbindung?)."; }
                finally { addBtn.IsEnabled = true; }
            }
            addBtn.Click += async (a, e) => await AddCity();
            q.KeyDown += async (a, e) => { if (e.Key == Avalonia.Input.Key.Enter) await AddCity(); };
            add.Children.Add(q); add.Children.Add(addBtn);
            world.Children.Add(add);
            world.Children.Add(cityStatus);
            FillCities();

            // ---- Kalender ----
            var cal = Section(root, "Kalender");
            cal.Children.Add(Hint("iCal-Adressen, eine pro Zeile (Google: „Geheime Adresse im iCal-Format“, Outlook: „Kalender veröffentlichen“, iCloud, Nextcloud). Die Datei ist nur für deinen Benutzer lesbar."));
            var urls = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, Height = 90, Text = string.Join("\n", s.CalendarUrls), Watermark = "https://…/basic.ics" };
            urls.LostFocus += (a, e) =>
            {
                var list = (urls.Text ?? "").Split('\n').Select(x => CalendarService.Normalize(x)).Where(x => x.Length > 0).ToList();
                if (!list.SequenceEqual(s.CalendarUrls)) { s.CalendarUrls = list; Apply(); }
            };
            cal.Children.Add(urls);
            var calStatus = Hint(island.Calendar.Status);
            island.Calendar.Changed += () => Avalonia.Threading.Dispatcher.UIThread.Post(() => calStatus.Text = island.Calendar.Status);
            cal.Children.Add(calStatus);

            // ---- Seiten ----
            var pages = Section(root, "Seiten der großen Insel");
            var names = new (string key, string name)[] { ("home", "Start"), ("media", "Musik"), ("weather", "Wetter"), ("worldclock", "Weltuhr"), ("timer", "Timer"), ("calendar", "Kalender") };
            foreach (var (key, name) in names)
            {
                var k = key;
                pages.Children.Add(Check(name, s.Pages.Contains(k), v =>
                {
                    if (v && !s.Pages.Contains(k)) s.Pages = Settings.AllPages.Where(p => p == k || s.Pages.Contains(p)).ToList();
                    if (!v) s.Pages.Remove(k);
                }));
            }

            // ---- Info ----
            var info = Section(root, "Info");
            info.Children.Add(Hint("Musik kommt über MPRIS (playerctl). " + (island.Media.Available ? "playerctl gefunden." : "playerctl fehlt – bitte über die Paketverwaltung installieren.")));
            info.Children.Add(Hint("Einstellungen: " + Settings.Dir));

            Content = new ScrollViewer { Content = root };
            Closing += (a, e) => { city.Focus(); s.WeatherCity = (city.Text ?? "").Trim(); Apply(); };
        }

        void Apply()
        {
            s.Save();
            island.SettingsChanged();
        }

        void FillCities()
        {
            cityList.Children.Clear();
            for (int i = 0; i < s.WorldClocks.Count; i++)
            {
                int idx = i;
                var c = s.WorldClocks[i];
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
                var t = new StackPanel();
                t.Children.Add(new TextBlock { Text = c.Name, FontWeight = FontWeight.SemiBold });
                t.Children.Add(new TextBlock { Text = (string.IsNullOrEmpty(c.Country) ? "" : c.Country + " · ") + c.Zone, FontSize = 12, Foreground = Ui.Dim });
                g.Children.Add(t);
                var up = new Button { Content = "Nach oben", IsEnabled = i > 0, Margin = new Thickness(6, 0) };
                up.Click += (a, e) => { var x = s.WorldClocks[idx]; s.WorldClocks.RemoveAt(idx); s.WorldClocks.Insert(idx - 1, x); FillCities(); Apply(); };
                Grid.SetColumn(up, 1); g.Children.Add(up);
                var rm = new Button { Content = "Entfernen" };
                rm.Click += (a, e) => { s.WorldClocks.RemoveAt(idx); FillCities(); Apply(); };
                Grid.SetColumn(rm, 2); g.Children.Add(rm);
                cityList.Children.Add(new Border { Background = Ui.Card, CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 8), Child = g });
            }
        }

        static async Task<WorldCity> FindCityAsync(string query)
        {
            query = (query ?? "").Trim();
            if (query.Length < 2) return null;
            var j = JsonNode.Parse(await http.GetStringAsync("https://geocoding-api.open-meteo.com/v1/search?count=1&language=de&name=" + Uri.EscapeDataString(query)));
            var r = j["results"]?.AsArray();
            if (r == null || r.Count == 0) return null;
            string zone = r[0]["timezone"]?.GetValue<string>();
            if (string.IsNullOrEmpty(zone) || WorldClockPage.Zone(zone) == null) return null;
            return new WorldCity { Name = r[0]["name"]?.GetValue<string>() ?? query, Country = r[0]["country"]?.GetValue<string>() ?? "", Zone = zone };
        }

        static StackPanel Section(StackPanel root, string title)
        {
            root.Children.Add(new TextBlock { Text = title.ToUpperInvariant(), FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = Ui.Dim, Margin = new Thickness(4, 18, 0, 4), LetterSpacing = 0.6 });
            var p = new StackPanel { Spacing = 10 };
            root.Children.Add(new Border { Background = Ui.Card, CornerRadius = new CornerRadius(14), Padding = new Thickness(16, 14), Child = p });
            return p;
        }

        CheckBox Check(string text, bool value, Action<bool> set)
        {
            var c = new CheckBox { Content = text, IsChecked = value };
            c.IsCheckedChanged += (a, e) => { set(c.IsChecked == true); Apply(); };
            return c;
        }

        static Control Labeled(string label, Control c)
        {
            var p = new StackPanel { Spacing = 6 };
            p.Children.Add(new TextBlock { Text = label, FontSize = 13, Foreground = Ui.Dim, TextWrapping = TextWrapping.Wrap });
            c.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(c);
            return p;
        }

        static TextBlock Hint(string t) => new TextBlock { Text = t, FontSize = 12.5, Foreground = Ui.Dim, TextWrapping = TextWrapping.Wrap };
    }
}
