using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace DynamicIsland
{
    /// <summary>
    /// Einstellungen im Stil der Apple-Systemeinstellungen: Seitenleiste links, gruppierte
    /// Listen rechts, Schalter, Segment-Auswahl, Systemfarben. Änderungen gelten sofort.
    /// </summary>
    public sealed partial class SetupWindow : Window
    {
        static readonly SolidColorBrush BgBrush = Ui.Br(Color.FromRgb(0x1C, 0x1C, 0x1E));
        static readonly SolidColorBrush SideBrush = Ui.Br(Color.FromRgb(0x26, 0x26, 0x28));
        static readonly SolidColorBrush CardBrush = Ui.Br(Color.FromRgb(0x2C, 0x2C, 0x2E));
        static readonly SolidColorBrush FieldBrush = Ui.Br(Color.FromRgb(0x3A, 0x3A, 0x3C));
        static readonly SolidColorBrush SegSelBrush = Ui.Br(Color.FromRgb(0x63, 0x63, 0x66));
        static readonly SolidColorBrush SepBrush = Ui.Br(Color.FromRgb(0x45, 0x45, 0x48));
        static readonly SolidColorBrush Secondary = Ui.Br(Color.FromRgb(0x98, 0x98, 0x9F));
        static readonly SolidColorBrush BlueBrush = Ui.Br(Ui.Blue);
        static readonly SolidColorBrush RedBrush = Ui.Br(Ui.Red);

        sealed class Page
        {
            public string Group, Key, Title, Subtitle, Glyph;
            public Color Tint;
            public bool Emoji;
            /// <summary>Echtes App-Logo statt Glyph (Discord, Claude, Teams).</summary>
            public Func<double, FrameworkElement> Logo;
        }

        /// <summary>Farbiges Quadrat mit Symbol bzw. Logo für die Seitenleiste und die Suche.</summary>
        static Border PageIcon(Page p, double size = 24)
        {
            double k = size / 24;
            FrameworkElement child;
            if (p.Emoji) child = Ui.Glyph(p.Glyph, 16 * k, Ui.White, Ui.EmojiFont);
            else if (p.Logo != null)
            {
                try { child = p.Logo((p.Key == "teams" ? 24 : 15) * k); }
                catch { child = Ui.Glyph(p.Glyph, 13 * k, Ui.White); }
            }
            else child = Ui.Glyph(p.Glyph, 13 * k, Ui.White);
            child.HorizontalAlignment = HorizontalAlignment.Center;
            child.VerticalAlignment = VerticalAlignment.Center;
            var tint = p.Tint;
            return new Border
            {
                Width = size, Height = size, CornerRadius = new CornerRadius(6 * k), ClipToBounds = true,
                // leichter Verlauf von hell nach dunkel wie bei den Symbolen der Systemeinstellungen
                Background = p.Emoji ? Brushes.Transparent
                    : new LinearGradientBrush(CatStyle.Mix(tint, Colors.White, 0.18), CatStyle.Mix(tint, Colors.Black, 0.12), 90),
                Child = child
            };
        }

        // Reihenfolge = Seitenleiste; Group = Überschrift darüber (wie in den Systemeinstellungen am Mac)
        static readonly Page[] Pages =
        {
            new Page { Group = "Island",            Key = "general",   Title = "Allgemein",    Glyph = "\uE713", Tint = Ui.Gray,   Subtitle = "Größe, Position, Aussehen, Ausblenden und Start" },
            new Page { Group = "Island",            Key = "overview",  Title = "Übersicht",    Glyph = "\uE80F", Tint = Ui.Blue,   Subtitle = "Uhr und Kacheln der Startseite" },
            new Page { Group = "Island",            Key = "pages",     Title = "Seiten & Widgets", Glyph = "\uF0E2", Tint = Ui.Teal, Subtitle = "Seiten zum Wischen sortieren, entfernen und mit Widgets bestücken" },
            new Page { Group = "Island",            Key = "rings",     Title = "Ringe & Rangfolge", Glyph = "\uEA3A", Tint = FocusActivity.Tint, Subtitle = "Was in der Island steht und was als kleiner Ring daneben" },
            new Page { Group = "Island",            Key = "keys",      Title = "Tastenkürzel", Glyph = "\uE765", Tint = Ui.Gray,   Subtitle = "Funktionen von überall aufrufen" },
            new Page { Group = "Hinweise & Effekte", Key = "alerts",   Title = "Hinweise",     Glyph = "\uEA8F", Tint = Ui.Red,    Subtitle = "Design, was oben kurz angezeigt wird und in welcher Reihenfolge" },
            new Page { Group = "Hinweise & Effekte", Key = "gradients", Title = "Farbverläufe", Glyph = "\uE790", Tint = Ui.Pink, Subtitle = "Eigene Verläufe, Farbwähler, Rand der Island" },
            new Page { Group = "Hinweise & Effekte", Key = "anim",     Title = "Animationen",  Glyph = "\uE945", Tint = Ui.Orange, Subtitle = "Licht-Effekt und was pro Ereignis passiert" },
            new Page { Group = "Persönlich",        Key = "cats",      Title = "Katzen",       Glyph = "\U0001F431", Emoji = true, Subtitle = "Deine Begleiter neben der Island" },
            new Page { Group = "Persönlich",        Key = "seasons",   Title = "Jahreszeiten & Tage", Glyph = "\uEC92", Tint = Ui.Pink, Subtitle = "Schnee, Feuerwerk, Geburtstage und Feiertage an der Island" },
            new Page { Group = "Persönlich",        Key = "obsidian",  Title = "Obsidian",     Glyph = "", Tint = Obsidian.Purple, Subtitle = "Texte, Links und Dateien auf die Island ziehen – landen in deiner Notiz" },
            new Page { Group = "Persönlich",        Key = "shortcuts", Title = "Kurzbefehle",  Glyph = "\uE8A9", Tint = Ui.Purple, Subtitle = "Programme, Ordner und Webseiten mit einem Klick" },
            new Page { Group = "Medien & Geräte",   Key = "spotify",   Title = "Spotify",      Glyph = "\uE8D6", Tint = Color.FromRgb(0x1D, 0xB9, 0x54), Subtitle = "Eingebauter Player mit deinem Spotify-Konto" },
            new Page { Group = "Medien & Geräte",   Key = "discord",   Title = "Discord",      Glyph = "\uE8F2", Logo = s => Logos.Discord(s, 1, Colors.White), Tint = DiscordVoiceActivity.Blurple, Subtitle = "Nachrichten und Sprach-Overlay" },
            new Page { Group = "Medien & Geräte",   Key = "teams",     Title = "Teams",        Glyph = "\uE716", Logo = s => Logos.Teams(s), Tint = Logos.TeamsPurple, Subtitle = "Besprechungen steuern: Mikro, Kamera, Hand, Reaktionen" },
            new Page { Group = "Medien & Geräte",   Key = "airpods",   Title = "Kopfh\u00F6rer",    Glyph = "\uE7F6", Tint = Color.FromRgb(0x63, 0x63, 0x66), Subtitle = "Akku und Wiedergabeger\u00E4t \u2013 AirPods-Funktionen auf Wunsch" },
            new Page { Group = "Medien & Geräte",   Key = "power",     Title = "Laptop",       Glyph = "", Tint = Ui.Green, Subtitle = "Akku, Restzeit, Energiemodus, Bildschirme, Flugmodus und Bluetooth" },
            new Page { Group = "Planen",            Key = "calendar",  Title = "Kalender",     Glyph = "\uE787", Tint = Ui.Red,    Subtitle = "Termine anzeigen, erinnern und ansagen" },
            new Page { Group = "Planen",            Key = "free",      Title = "Freie Tage",   Glyph = FreeDaysActivity.Glyph, Tint = Ui.Green, Subtitle = "Feiertage, Schulferien und Brückentage in deinem Bundesland" },
            new Page { Group = "Planen",            Key = "todo",      Title = "To Do & Erinnerungen", Glyph = "\uE73A", Tint = Ui.Blue, Subtitle = "Microsoft To Do – und Apple-Erinnerungen über dein Outlook-Konto" },
            new Page { Group = "Planen",            Key = "weather",   Title = "Wetter",       Glyph = WeatherActivity.Glyph, Tint = Ui.Teal, Subtitle = "Wetter jetzt, die nächsten Stunden und Tage" },
            new Page { Group = "Planen",            Key = "worldclock", Title = "Weltuhr",     Glyph = WorldClockActivity.Glyph, Tint = Ui.Orange, Subtitle = "Uhrzeiten in anderen Städten – Uhr in der Übersicht antippen" },
            new Page { Group = "Arbeiten",          Key = "github",    Title = "GitHub",       Glyph = GitHubActivity.Glyph, Logo = s => Logos.GitHub(s), Tint = Color.FromRgb(0x24, 0x29, 0x2F), Subtitle = "CI-Läufe, Pull Requests, Reviews und Benachrichtigungen" },
            new Page { Group = "Arbeiten",          Key = "focus",     Title = "Fokus",        Glyph = FocusActivity.Glyph, Tint = FocusActivity.Tint, Subtitle = "Hinweise zurückhalten, solange du dich konzentrierst" },
            new Page { Group = "Arbeiten",          Key = "system",    Title = "Systemmonitor", Glyph = SystemActivity.Glyph, Tint = SystemActivity.Tint, Subtitle = "CPU, Arbeitsspeicher, GPU, Datenträger und Netzwerk" },
            new Page { Group = "Arbeiten",          Key = "tools",     Title = "Werkzeuge",     Glyph = "\uE90F", Tint = Ui.Orange, Subtitle = "Terminal, Umwandeln, Aufs Handy, Countdown, Spiegel, Teleprompter, Profile, Last.fm" },
            new Page { Group = "KI",                Key = "ai",       Title = "KI",           Glyph = "\uE8BD", Tint = Ui.Purple, Subtitle = "Gemini-Chat, Text-Drop-Zone und Texterkennung" },
            new Page { Group = "KI",                Key = "claude",    Title = "Claude",       Glyph = "\uE945", Logo = s => Logos.Claude(s, 1, Colors.White), Tint = ClaudeTracker.Orange, Subtitle = "Sehen, was Claude Code gerade macht – und wie lange schon" },
            new Page { Group = "Erweitern",         Key = "extensions", Title = "Erweiterungen", Glyph = "", Tint = Ui.Blue, Subtitle = "Eigene Skripte, die Pillen und Hinweise zeigen und auf die Island reagieren" },
        };

        /// <summary>Seiten in der Seitenleiste – „Claude“ nur, wenn Claude Code auf dem PC installiert ist.</summary>
        static System.Collections.Generic.IEnumerable<Page> VisiblePages =>
            Pages.Where(p => p.Key != "claude" || ClaudeTracker.ClaudeInstalled());

        readonly IslandWindow host;
        readonly Settings s;
        readonly StackPanel nav = new StackPanel { Margin = new Thickness(10, 16, 10, 16) };
        readonly ScrollViewer content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        string page;
        StackPanel catList, shortcutList;
        readonly HashSet<CatConfig> openCats = new HashSet<CatConfig>();
        TextBlock discordStatus, notifStatus, spotifyStatus;
        TextBlock teamsStatus;
        /// <summary>Funktion, deren Tastenkürzel gerade aufgenommen wird (null = keine).</summary>
        string recordingKey;
        Func<KeyEventArgs, bool> recordKey;

        /// <summary>Aufnahme abbrechen (Seitenwechsel, Fenster zu) – Kürzel wieder anmelden, sonst blieben sie aus.</summary>
        void CancelHotkeyRecording()
        {
            if (recordingKey == null) return;
            recordingKey = null;
            host.RegisterHotkeys();
        }
        TextBox spotifyIdBox;
        TextBox clientIdBox;
        PasswordBox secretBox;
        AppleSwitch discordSwitch;

        public SetupWindow(IslandWindow h, string startPage = null)
        {
            host = h;
            s = h.Settings;
            Title = "Dynamic Island – Einstellungen";
            Width = 940;
            Height = 720;
            Resources.MergedDictionaries.Add(SlimScrollbars());   // schmale, dunkle Bildlaufleisten statt der grauen Windows-Leisten
            MinWidth = 720;
            MinHeight = 460;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = BgBrush;
            Foreground = Ui.White;
            FontFamily = Ui.TextFont;
            Topmost = true;
            UseLayoutRounding = true;
            SourceInitialized += (o, e) => Native.UseDarkTitleBar(new WindowInteropHelper(this).Handle);
            ContentRendered += (o, e) => { Activate(); Topmost = false; };
            host.Discord.StatusChanged += OnDiscordStatus;
            host.Teams.StatusChanged += OnTeamsStatus;
            host.Spotify.StatusChanged += OnSpotifyStatus;
            host.Todo.StatusChanged += OnTodoStatus;
            Closed += (o, e) =>
            {
                CancelHotkeyRecording();
                host.Discord.StatusChanged -= OnDiscordStatus;
                host.Teams.StatusChanged -= OnTeamsStatus;
                host.Spotify.StatusChanged -= OnSpotifyStatus;
                host.Todo.StatusChanged -= OnTodoStatus;
                SaveSpotifyId();
                SaveDiscordFields();
                s.Save();
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            // Seitenleiste: oben die Suche, darunter die Seiten (bzw. die Treffer)
            var sideGrid = new Grid();
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var searchBar = BuildSearchBox();
            var navScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = nav };
            Grid.SetRow(navScroll, 1);
            sideGrid.Children.Add(searchBar);
            sideGrid.Children.Add(navScroll);
            nav.Margin = new Thickness(10, 6, 10, 16);
            var side = new Border { Background = SideBrush, Child = sideGrid };
            // Strg+F = suchen, Esc = Suche leeren
            PreviewKeyDown += (o, e) =>
            {
                // neues Tastenkürzel wird gerade aufgenommen: Taste gehört dorthin
                if (recordKey != null && recordingKey != null) { if (recordKey(e)) e.Handled = true; return; }
                if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { searchBox.Focus(); searchBox.SelectAll(); e.Handled = true; }
                else if (e.Key == Key.Escape && searchBox.Text.Length > 0) { searchBox.Text = ""; e.Handled = true; }
            };
            Grid.SetColumn(content, 1);
            grid.Children.Add(side);
            grid.Children.Add(content);
            Content = grid;
            ShowPage(startPage ?? "general");
        }

        // =================================================================
        //  Navigation
        // =================================================================
        public void ShowPage(string key)
        {
            if (page == "discord") SaveDiscordFields();
            if (page == "spotify") SaveSpotifyId();
            CancelHotkeyRecording();
            bool same = key == page;
            double offset = same ? content.VerticalOffset : 0;
            page = VisiblePages.Any(p => p.Key == key) ? key : "general";
            BuildNav();

            var pg = Pages.First(p => p.Key == page);
            var root = new StackPanel { Margin = new Thickness(34, 26, 34, 40), MaxWidth = 660, HorizontalAlignment = HorizontalAlignment.Left };
            // Kopf: großes Seitensymbol, Titel und eine Zeile Beschreibung
            var title = Ui.Text(pg.Title, 26, Ui.White);
            title.FontWeight = FontWeights.Bold;
            var sub = Ui.Text(pg.Subtitle, 13, Secondary, false);
            sub.TextWrapping = TextWrapping.Wrap;
            sub.TextTrimming = TextTrimming.None;
            sub.Margin = new Thickness(0, 1, 0, 0);
            var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { title, sub } };
            var bigIcon = PageIcon(pg, 46);
            bigIcon.VerticalAlignment = VerticalAlignment.Center;
            bigIcon.Margin = new Thickness(0, 0, 16, 0);
            var headGrid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(titles, 1);
            headGrid.Children.Add(bigIcon); headGrid.Children.Add(titles);
            root.Children.Add(headGrid);
            var example = ExampleCard(page);
            if (example != null) root.Children.Add(example);

            discordStatus = null;
            teamsStatus = null;
            notifStatus = null;
            spotifyStatus = null;
            spotifyIdBox = null;
            clientIdBox = null;
            secretBox = null;
            FillPage(page, root);
            content.Content = root;
            if (same) Dispatcher.BeginInvoke(new Action(() => content.ScrollToVerticalOffset(offset)), DispatcherPriority.Loaded);
            else content.ScrollToTop();
        }

        /// <summary>Beispiel-GIFs pro Seite (Datei in docs/bilder/, Name für die Auswahl).</summary>
        static readonly Dictionary<string, (string file, string name)[]> Examples = new Dictionary<string, (string, string)[]>
        {
            ["general"] = new[] { ("notch.gif", "Notch"), ("notch-ecke.gif", "Ecke"), ("design-pro.gif", "Pro") },
            ["overview"] = new[] { ("uebersicht.gif", "Übersicht") },
            ["pages"] = new[] { ("seiten.gif", "Seiten wischen") },
            ["alerts"] = new[] { ("ereignisse.gif", "Ereignisse"), ("kopieren.gif", "Kopieren"), ("logitech.gif", "Logitech") },
            ["anim"] = new[] { ("licht-effekte.gif", "Licht-Effekte"), ("lichtring.gif", "Lichtring"), ("clean-modus.gif", "Clean"), ("laden.gif", "Laden") },
            ["power"] = new[] { ("laptop.gif", "Laptop"), ("laden.gif", "Laden") },
            ["teams"] = new[] { ("teams.gif", "Besprechung") },
            ["weather"] = new[] { ("wetter.gif", "Wetter") },
            ["claude"] = new[] { ("claude-fertig.gif", "Fertig"), ("claude-limits.gif", "Limits") },
        };

        static readonly Dictionary<string, int> exampleChoice = new Dictionary<string, int>();

        /// <summary>Kopf-Karte „Beispiel“: animiertes GIF, bei mehreren eine Auswahl darüber.</summary>
        FrameworkElement ExampleCard(string key)
        {
            if (!Examples.TryGetValue(key, out var list) || list.Length == 0) return null;
            int sel = exampleChoice.TryGetValue(key, out var c) ? Math.Min(c, list.Length - 1) : 0;
            var frame = new Border { CornerRadius = new CornerRadius(10), Background = Brushes.Black, ClipToBounds = true };
            var caption = Ui.Text("Beispiel", 12, Secondary, false);
            caption.VerticalAlignment = VerticalAlignment.Center;
            var chips = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            void Show(int i)
            {
                sel = i; exampleChoice[key] = i;
                GifView gif = null;
                try { gif = new GifView(new Uri("pack://application:,,,/docs/bilder/" + list[i].file)); } catch (Exception ex) { Program.Log(ex); }
                frame.Child = gif;
                if (gif != null)
                {
                    // Rahmen rund zuschneiden: Höhe aus dem Seitenverhältnis
                    frame.SizeChanged -= Fit; frame.SizeChanged += Fit;
                    void Fit(object o, SizeChangedEventArgs e) { if (frame.ActualWidth > 0) frame.Height = frame.ActualWidth / gif.Aspect; }
                    if (frame.ActualWidth > 0) frame.Height = frame.ActualWidth / gif.Aspect;
                }
                chips.Children.Clear();
                if (list.Length < 2) return;
                for (int k = 0; k < list.Length; k++)
                {
                    int idx = k;
                    bool on = k == sel;
                    var t = Ui.Text(list[k].name, 12, on ? Ui.White : Secondary, false);
                    var chip = new Border
                    {
                        CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 3, 10, 4), Margin = new Thickness(6, 0, 0, 0),
                        Background = on ? Ui.Br(Colors.White, 34) : Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand, Child = t
                    };
                    chip.MouseLeftButtonUp += (o, e) => { if (idx != sel) Show(idx); };
                    chips.Children.Add(chip);
                }
            }
            var top = new Grid { Margin = new Thickness(2, 0, 0, 8) };
            top.Children.Add(caption);
            top.Children.Add(chips);
            Show(sel);
            // Ecken der Karte sauber abrunden (Bild hat eckige Kanten)
            frame.SizeChanged += (o, e) => frame.Clip = new RectangleGeometry(new Rect(0, 0, frame.ActualWidth, frame.ActualHeight), 10, 10);
            var panel = new StackPanel { Margin = new Thickness(14, 12, 14, 14), Children = { top, frame } };
            var card = Card(panel);
            card.Margin = new Thickness(0, 18, 0, 0);
            return card;
        }

        /// <summary>Schmale Bildlaufleiste wie am Mac: nur ein halbdurchsichtiger, runder Griff, beim Drüberfahren heller.</summary>
        static ResourceDictionary SlimScrollbars()
        {
            const string xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <ControlTemplate x:Key='SlimThumb' TargetType='Thumb'>
    <Border x:Name='b' CornerRadius='3' Background='#40FFFFFF' Margin='2'/>
    <ControlTemplate.Triggers>
      <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#80FFFFFF'/></Trigger>
      <Trigger Property='IsDragging' Value='True'><Setter TargetName='b' Property='Background' Value='#A0FFFFFF'/></Trigger>
    </ControlTemplate.Triggers>
  </ControlTemplate>
  <Style TargetType='ScrollBar'>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Width' Value='10'/>
    <Setter Property='MinWidth' Value='10'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Grid Background='Transparent'>
            <Track x:Name='PART_Track' IsDirectionReversed='True'>
              <Track.Thumb><Thumb Template='{StaticResource SlimThumb}'/></Track.Thumb>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
    <Style.Triggers>
      <Trigger Property='Orientation' Value='Horizontal'>
        <Setter Property='Width' Value='Auto'/>
        <Setter Property='MinWidth' Value='0'/>
        <Setter Property='Height' Value='10'/>
        <Setter Property='MinHeight' Value='10'/>
        <Setter Property='Template'>
          <Setter.Value>
            <ControlTemplate TargetType='ScrollBar'>
              <Grid Background='Transparent'>
                <Track x:Name='PART_Track' IsDirectionReversed='False'>
                  <Track.Thumb><Thumb Template='{StaticResource SlimThumb}'/></Track.Thumb>
                </Track>
              </Grid>
            </ControlTemplate>
          </Setter.Value>
        </Setter>
      </Trigger>
    </Style.Triggers>
  </Style>
</ResourceDictionary>";
            try { return (ResourceDictionary)System.Windows.Markup.XamlReader.Parse(xaml); }
            catch (Exception ex) { Program.Log(ex); return new ResourceDictionary(); }
        }

        /// <summary>Test: aufklappbare Zeilen öffnen (Kennungen mit Komma getrennt, z. B. anim-charge,anim-ev-claude) und die Seite neu bauen.</summary>
        public void OpenSections(string ids)
        {
            foreach (var id in (ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) openSections.Add(id);
            var keep = page; page = null; ShowPage(keep);
        }

        /// <summary>Test: zeichnet Seitenleiste und die ganze aktuelle Seite (auch den Teil unterhalb des Fensters) in eine PNG-Datei.</summary>
        public void Snap(string path)
        {
            try
            {
                if (content.Content is not FrameworkElement root || !(Content is Grid grid) || grid.Children.Count == 0) return;
                var side = (FrameworkElement)grid.Children[0];
                var m = root.Margin;
                double cw = Math.Max(content.ActualWidth, root.ActualWidth + m.Left + m.Right);
                double w = side.ActualWidth + cw, h = Math.Max(ActualHeight, root.ActualHeight + m.Top + m.Bottom);
                var dpi = VisualTreeHelper.GetDpi(this);
                var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)(w * dpi.DpiScaleX), (int)(h * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
                var dv = new DrawingVisual();
                using (var dc = dv.RenderOpen())
                {
                    dc.DrawRectangle(BgBrush, null, new Rect(0, 0, w, h));
                    dc.DrawRectangle(SideBrush, null, new Rect(0, 0, side.ActualWidth, h));
                    dc.DrawRectangle(new VisualBrush(side), null, new Rect(0, 0, side.ActualWidth, side.ActualHeight));
                    dc.DrawRectangle(new VisualBrush(root), null, new Rect(side.ActualWidth + m.Left, m.Top, root.ActualWidth, root.ActualHeight));
                }
                bmp.Render(dv);
                var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
                enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                using var fs = System.IO.File.Create(path);
                enc.Save(fs);
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        void FillPage(string key, StackPanel root)
        {
            switch (key)
            {
                case "general": BuildGeneral(root); break;
                case "anim": BuildAnim(root); break;
                case "gradients": BuildGradients(root); break;   // SetupVerlaeufe.cs
                case "overview": BuildOverview(root); break;
                case "alerts": BuildAlerts(root); break;
                case "rings": BuildRings(root); break;   // SetupRinge.cs
                case "cats": BuildCats(root); break;
                case "seasons": BuildSeasons(root); break;   // SetupJahreszeiten.cs
                case "shortcuts": BuildShortcuts(root); break;
                case "spotify": BuildSpotify(root); break;
                case "discord": BuildDiscord(root); break;
                case "teams": BuildTeams(root); break;
                case "airpods": BuildAirPods(root); break;
                case "pages": BuildPages(root); break;
                case "keys": BuildKeys(root); break;
                case "ai": BuildAi(root); break;
                case "claude": BuildClaude(root); break;
                case "weather": BuildWeather(root); break;
                case "worldclock": BuildWorldClock(root); break;
                case "power": BuildPower(root); break;
                case "calendar": BuildCalendar(root); break;
                case "free": BuildFree(root); break;   // SetupFreieTage.cs
                case "todo": BuildTodo(root); break;
                case "obsidian": BuildObsidian(root); break;
                case "extensions": BuildExtensions(root); break;
                case "github": BuildGitHub(root); break;
                case "focus": BuildFocus(root); break;
                case "system": BuildSystem(root); break;
                case "tools": BuildTools(root); break;
            }
        }

        // =================================================================
        //  Suche (oben in der Seitenleiste)
        // =================================================================
        TextBox searchBox;

        /// <summary>Suche von außen setzen (z. B. lokale API /settings?q=…).</summary>
        public void Search(string q) { searchBox.Text = q ?? ""; searchBox.Focus(); searchBox.CaretIndex = searchBox.Text.Length; }
        Dictionary<string, List<string>> searchIndex;

        FrameworkElement BuildSearchBox()
        {
            searchBox = Field("", 13, false);
            searchBox.Margin = new Thickness(6, 0, 0, 0);
            var hint = Ui.Text("Suchen", 13, Secondary, false);
            hint.IsHitTestVisible = false;
            hint.Margin = new Thickness(8, 0, 0, 0);
            hint.VerticalAlignment = VerticalAlignment.Center;
            var clear = Ui.Glyph("", 10, Secondary);
            clear.Cursor = Cursors.Hand;
            clear.Visibility = Visibility.Collapsed;
            clear.Margin = new Thickness(4, 0, 2, 0);
            clear.MouseLeftButtonUp += (o, e) => { searchBox.Text = ""; searchBox.Focus(); };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var icon = Ui.Glyph("", 12, Secondary);
            Grid.SetColumn(searchBox, 1); Grid.SetColumn(hint, 1); Grid.SetColumn(clear, 2);
            g.Children.Add(icon); g.Children.Add(hint); g.Children.Add(searchBox); g.Children.Add(clear);
            searchBox.TextChanged += (o, e) =>
            {
                bool empty = searchBox.Text.Length == 0;
                hint.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
                clear.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
                BuildNav();
            };
            searchBox.KeyDown += (o, e) =>
            {
                if (e.Key != Key.Enter) return;
                var first = SearchResults(searchBox.Text.Trim()).FirstOrDefault();
                if (first.page != null) OpenResult(first.page.Key, first.hits.FirstOrDefault());
                e.Handled = true;
            };
            return new Border
            {
                Margin = new Thickness(12, 14, 12, 6), Height = 30, CornerRadius = new CornerRadius(8),
                Background = FieldBrush, Padding = new Thickness(9, 0, 6, 0), Child = g
            };
        }

        static string Norm(string t) => (t ?? "").ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");

        /// <summary>Texte aller Seiten einmal sammeln (Seiten werden dafür unsichtbar aufgebaut).</summary>
        void EnsureIndex()
        {
            if (searchIndex != null) return;
            searchIndex = new Dictionary<string, List<string>>();
            foreach (var p in VisiblePages)
            {
                var texts = new List<string>();
                try
                {
                    var tmp = new StackPanel();
                    FillPage(p.Key, tmp);
                    Collect(tmp, texts);
                }
                catch (Exception ex) { Program.Log(ex); }
                searchIndex[p.Key] = texts.Distinct().ToList();
            }
            // die unsichtbar aufgebauten Seiten haben Verweise (Listen, Statusfelder) überschrieben → aktuelle Seite neu
            var keep = page;
            page = null;
            ShowPage(keep);
        }

        static void Collect(DependencyObject d, List<string> into)
        {
            if (d is TextBlock tb && TextOf(tb) is string tx && !string.IsNullOrWhiteSpace(tx)) into.Add(tx.Trim());
            foreach (var c in LogicalTreeHelper.GetChildren(d))
                if (c is DependencyObject dc) Collect(dc, into);
        }

        List<(Page page, List<string> hits)> SearchResults(string q)
        {
            var res = new List<(Page, List<string>)>();
            if (q.Length == 0) return res;
            EnsureIndex();
            var words = Norm(q).Split(new[] { (char)32 }, StringSplitOptions.RemoveEmptyEntries);
            bool All(string t) { var n = Norm(t); return words.All(n.Contains); }
            foreach (var p in VisiblePages)
            {
                bool head = All(p.Title + " " + p.Subtitle + " " + p.Group);
                var hits = (searchIndex.TryGetValue(p.Key, out var l) ? l : new List<string>())
                    .Where(All).OrderBy(t => t.Length).Take(3).ToList();
                if (head || hits.Count > 0) res.Add((p, hits));
            }
            // Treffer im Seitennamen zuerst
            return res.OrderByDescending(r => Norm(r.Item1.Title).Contains(words[0])).ToList();
        }

        static string Snippet(string text, string q)
        {
            text = text.Replace("\n", " ");
            if (text.Length <= 60) return text;
            int i = Norm(text).IndexOf(Norm(q).Split((char)32)[0], StringComparison.Ordinal);
            int start = Math.Max(0, Math.Min(text.Length - 60, i - 20));
            if (start > 0) { int sp = text.IndexOf((char)32, start); if (sp >= 0 && sp < i) start = sp + 1; }   // am Wortanfang beginnen
            return (start > 0 ? "…" : "") + text.Substring(start, Math.Min(60, text.Length - start)).Trim() + (start + 60 < text.Length ? "…" : "");
        }

        /// <summary>Seite öffnen und die Fundstelle kurz hervorheben.</summary>
        void OpenResult(string key, string hit)
        {
            ShowPage(key);
            if (string.IsNullOrEmpty(hit)) return;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                var t = FindText(content.Content as DependencyObject, hit);
                if (t == null) return;
                t.BringIntoView();
                var b = new SolidColorBrush(Color.FromArgb(0, 0x0A, 0x84, 0xFF));
                t.Background = b;
                var a = new ColorAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(1800) };
                a.KeyFrames.Add(new LinearColorKeyFrame(Color.FromArgb(120, 0x0A, 0x84, 0xFF), KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200))));
                a.KeyFrames.Add(new LinearColorKeyFrame(Color.FromArgb(120, 0x0A, 0x84, 0xFF), KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1100))));
                a.KeyFrames.Add(new LinearColorKeyFrame(Color.FromArgb(0, 0x0A, 0x84, 0xFF), KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1800))));
                b.BeginAnimation(SolidColorBrush.ColorProperty, a);
            }), DispatcherPriority.Loaded);
        }

        /// <summary>Ganzer Text eines Textblocks – bei gekürzten Erklärtexten der volle Text aus <c>Tag</c>.</summary>
        static string TextOf(TextBlock tb) => tb.Tag as string ?? tb.Text;

        static TextBlock FindText(DependencyObject d, string text)
        {
            if (d == null) return null;
            if (d is TextBlock tb && (TextOf(tb) ?? "").Trim() == text) return tb;
            foreach (var c in LogicalTreeHelper.GetChildren(d))
                if (c is DependencyObject dc) { var r = FindText(dc, text); if (r != null) return r; }
            return null;
        }

        void BuildSearchResults(string q)
        {
            EnsureIndex();          // baut beim ersten Mal die Seite neu (und damit auch diese Liste) → danach sauber neu füllen
            nav.Children.Clear();
            var res = SearchResults(q);
            if (res.Count == 0)
            {
                var none = Ui.Text("Nichts gefunden", 12.5, Secondary, false);
                none.Margin = new Thickness(10, 8, 0, 0);
                nav.Children.Add(none);
                return;
            }
            foreach (var (p, hits) in res)
            {
                var pg = p;
                var icon = PageIcon(p);
                var lines = new StackPanel();
                lines.Children.Add(Ui.Text(p.Title, 13.5, Ui.White, true));
                foreach (var h in hits)
                {
                    var t = Ui.Text(Snippet(h, q), 11.5, Secondary, false);
                    t.TextTrimming = TextTrimming.CharacterEllipsis;
                    lines.Children.Add(t);
                }
                lines.VerticalAlignment = VerticalAlignment.Center;
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                icon.VerticalAlignment = VerticalAlignment.Top;
                icon.Margin = new Thickness(0, 2, 10, 0);
                Grid.SetColumn(lines, 1);
                g.Children.Add(icon); g.Children.Add(lines);
                var row = new Border
                {
                    CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(0, 0, 0, 2),
                    Cursor = Cursors.Hand, Background = p.Key == page ? Ui.Br(Colors.White, 14) : Brushes.Transparent, Child = g
                };
                var bg = row.Background;
                row.MouseEnter += (o, e) => row.Background = Ui.Br(Colors.White, 20);
                row.MouseLeave += (o, e) => row.Background = bg;
                row.MouseLeftButtonUp += (o, e) => OpenResult(pg.Key, hits.FirstOrDefault());
                nav.Children.Add(row);
            }
        }

        void BuildNav()
        {
            nav.Children.Clear();
            string q = searchBox?.Text.Trim() ?? "";
            if (q.Length > 0) { BuildSearchResults(q); return; }
            string group = null;
            foreach (var p in VisiblePages)
            {
                if (p.Group != group)
                {
                    group = p.Group;
                    var gh = Ui.Text(group, 11.5, Secondary, true);
                    gh.Margin = new Thickness(10, nav.Children.Count == 0 ? 0 : 14, 0, 5);
                    nav.Children.Add(gh);
                }
                var pg = p;
                bool sel = p.Key == page;
                var icon = PageIcon(p);
                var row = new Border
                {
                    Height = 36,
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(8, 0, 8, 0),
                    Margin = new Thickness(0, 0, 0, 2),
                    Cursor = Cursors.Hand,
                    Background = sel ? BlueBrush : Brushes.Transparent,
                    Child = Ui.HStack(10, icon, Ui.Text(p.Title, 13.5, Ui.White, sel))
                };
                row.MouseEnter += (o, e) => { if (pg.Key != page) row.Background = Ui.Br(Colors.White, 20); };
                row.MouseLeave += (o, e) => { if (pg.Key != page) row.Background = Brushes.Transparent; };
                row.MouseLeftButtonUp += (o, e) => ShowPage(pg.Key);
                nav.Children.Add(row);
            }
        }

        void Apply()
        {
            s.Save();
            host.ApplySettings();
        }

        // =================================================================
        //  Allgemein
        // =================================================================
        static readonly double[] Delays = { 2, 3, 5, 10 };
        static readonly double[] Scales = { 0.9, 1, 1.15, 1.3 };
        static readonly double[] PageScales = { 0.7, 0.8, 0.9, 1 };
        static readonly double[] PageWides = { 1.0, 1.15, 1.3, 1.45 };
        static readonly double[] PageFonts = { 1.0, 1.2, 1.4, 1.6 };
        static readonly string[] PageFontNames = { "Normal", "Groß", "Größer", "Sehr groß" };

        static int Nearest(double[] values, double v)
        {
            int best = 0;
            for (int i = 1; i < values.Length; i++)
                if (Math.Abs(values[i] - v) < Math.Abs(values[best] - v)) best = i;
            return best;
        }

        void BuildGeneral(StackPanel root)
        {
            // ---------- Einführung ----------
            root.Children.Add(Header("Einführung"));
            root.Children.Add(Card(IntroChapters()));
            root.Children.Add(Footer($"Stellt die Island in {IntroActivity.Chapters.Length} Kapiteln vor, gut zwei Minuten. Sie läuft von allein; Antippen springt weiter, „Anhalten“ hält sie an. Einzelne Kapitel lassen sich auch für sich abspielen."));

            // ---------- Größe & Position ----------
            root.Children.Add(Header("Größe & Position"));
            var size = new StackPanel();
            size.Children.Add(SegmentRow("Große Island", new[] { "Sehr klein", "Klein", "Etwas kleiner", "Normal" }, Nearest(PageScales, s.PageScale),
                i => { s.PageScale = PageScales[i]; Apply(); }));
            size.Children.Add(Divider());
            size.Children.Add(SegmentRow("Breite", new[] { "Normal", "Breit", "Breiter", "Extra breit" }, Nearest(PageWides, s.PageWide),
                i => { s.PageWide = PageWides[i]; Apply(); }));
            size.Children.Add(Divider());
            size.Children.Add(SegmentRow("Alles skalieren", new[] { "Klein", "Normal", "Groß", "Sehr groß" }, Nearest(Scales, s.Scale),
                i => { s.Scale = Scales[i]; Apply(); }));
            size.Children.Add(Divider());
            int pos = s.PosY > 1 ? -1 : s.PosX < -1 ? 0 : s.PosX > 1 ? 2 : 1;
            size.Children.Add(SegmentRow("Position", new[] { "Links", "Mitte", "Rechts" }, pos, i => host.PlaceTop(i)));
            size.Children.Add(Divider());
            size.Children.Add(ToggleRow("Island bleibt genau in der Mitte", s.IslandFixedCenter, v => { s.IslandFixedCenter = v; Apply(); }, out _));
            root.Children.Add(Card(size));
            root.Children.Add(Footer("Frei verschieben: rechte Maustaste auf der Island gedrückt halten und ziehen – auch auf einen anderen Bildschirm. Rastet nur in der Mitte ein. " +
                                     "„Genau in der Mitte“: Die Island rutscht nicht zur Seite, wenn rechts daneben der kleine Kreis erscheint. Aus: Island und Kreis werden zusammen zentriert."));

            // ---------- Notch: eigener Abschnitt, Einzelheiten nur wenn eingeschaltet ----------
            root.Children.Add(Header("Notch"));
            var notch = new StackPanel();
            var notchMore = new StackPanel { Visibility = s.NotchMode ? Visibility.Visible : Visibility.Collapsed };
            notch.Children.Add(ToggleRow("Notch-Modus (oben am Rand wie beim MacBook)", s.NotchMode, v =>
            {
                s.NotchMode = v; Apply();
                notchMore.Visibility = v ? Visibility.Visible : Visibility.Collapsed;
            }, out _));
            var notchShapes = new[] { "curve", "straight" };
            notchMore.Children.Add(Divider());
            notchMore.Children.Add(SegmentRow("Form", new[] { "Geschwungen (MacBook)", "Gerade" },
                Math.Max(0, Array.IndexOf(notchShapes, s.NotchShape ?? "curve")),
                i => { s.NotchShape = notchShapes[i]; Apply(); host.PreviewNotch(); }));
            var notchCorners = new[] { "center", "left", "right" };
            notchMore.Children.Add(Divider());
            notchMore.Children.Add(SegmentRow("Platz", new[] { "Mitte", "Ecke links", "Ecke rechts" },
                Math.Max(0, Array.IndexOf(notchCorners, s.NotchCorner ?? "center")),
                i => { s.NotchCorner = notchCorners[i]; Apply(); if (!s.NotchMode) host.PreviewNotchCorner(notchCorners[i]); else host.PreviewNotch(); }));
            notchMore.Children.Add(Divider());
            notchMore.Children.Add(ToggleRow("Maus drauf klappt auf", s.NotchHoverOpen, v => { s.NotchHoverOpen = v; Apply(); }, out _));
            notch.Children.Add(notchMore);
            notch.Children.Add(Divider());
            notch.Children.Add(ButtonRow(SmallButton("Beispiel: Notch ansehen", host.PreviewNotch),
                                         SmallButton("Ecke links", () => host.PreviewNotchCorner("left")),
                                         SmallButton("Ecke rechts", () => host.PreviewNotchCorner("right"))));
            root.Children.Add(Card(notch));
            root.Children.Add(Footer("Die Island klebt direkt am oberen Bildschirmrand – oben gerade, nur unten abgerundet – und lässt sich nur noch seitlich verschieben. " +
                                     "Geschwungen: sie geht mit einer nach innen gewölbten Rundung in den Rand über, wie beim MacBook. Gerade: glatte Seiten bis ganz nach oben. " +
                                     "Maus drauf: die Notch klappt nach kurzem Verweilen zur Übersicht auf. Der kleine Kreis daneben wird zur zweiten kleinen Notch. " +
                                     "Ecke: die Notch klebt oben und seitlich am Rand, nur die innere Ecke ist rund; sie wächst von der Ecke aus. Ziehen mit der rechten Maustaste wechselt die Ecke."));

            // ---------- Seiten: Schrift + Stil ----------
            root.Children.Add(Header("Seiten"));
            var pages = new StackPanel();
            pages.Children.Add(SegmentRow("Schrift in den Seiten", PageFontNames, Nearest(PageFonts, s.PageFont),
                i => { s.PageFont = PageFonts[i]; Apply(); host.RefreshPage(); }));
            pages.Children.Add(Divider());
            pages.Children.Add(SegmentRow("Stil der Seiten", new[] { "Aufgeräumt", "Ausführlich" }, s.PageStyle == "full" ? 1 : 0,
                i => { s.PageStyle = i == 1 ? "full" : "clean"; Apply(); host.RefreshPage(); }));
            root.Children.Add(Card(pages));
            root.Children.Add(Footer("Die Schrift wächst, die Island bleibt gleich groß. „Aufgeräumt“ zeigt weniger Einzelheiten, dafür größer (z. B. Wetter ohne Tage, Kalender mit 3 Terminen). " +
                                     "Jede Seite kann unter „Seiten & Widgets“ eigene Werte bekommen (Knopf Aa)."));

            // ---------- Aussehen ----------
            root.Children.Add(Header("Aussehen"));
            var look = new StackPanel();
            // Design „Pro“: flache Icon-Leiste, große Panel-Ecken, Musik-Pille mit Cover-Verlauf, Timer als Verlaufsbalken
            look.Children.Add(SegmentRow("Design", new[] { "Standard", "Pro" }, s.DesignPro ? 1 : 0,
                i => { s.DesignPro = i == 1; Apply(); }));
            Border proBtn = null;
            void ProBtnText() { if (proBtn?.Child is TextBlock pt) pt.Text = host.ProDemoRunning ? "■ Test stoppen" : "▶ Pro testen"; }
            proBtn = SmallButton("▶ Pro testen", () => { host.TestDesignPro(); ProBtnText(); });
            look.Children.Add(ButtonRow(proBtn));
            Action proChanged = () => Dispatcher.BeginInvoke(new Action(ProBtnText));
            host.ProDemoChanged += proChanged;
            look.Unloaded += (o, e) => host.ProDemoChanged -= proChanged;
            ProBtnText();
            look.Children.Add(Divider());
            look.Children.Add(ColorRow("Akzentfarbe", AccentPalette, s.AccentColor ?? "#0A84FF", v => { s.AccentColor = v; Apply(); Later(() => ShowPage("general")); }));
            look.Children.Add(Divider());
            look.Children.Add(ToggleRow("Seitensymbole farbig", s.NavIconsColor, v => { s.NavIconsColor = v; Apply(); }, out _));
            look.Children.Add(Divider());
            look.Children.Add(ToggleRow("Im Leerlauf als Pille zeigen", s.IdlePill, v => { s.IdlePill = v; Apply(); }, out _));
            look.Children.Add(Divider());
            look.Children.Add(SegmentRow("Regler-Knöpfe", new[] { "Liquid Glass", "Flach" }, s.Material == "flat" ? 1 : 0,
                i => { s.Material = i == 1 ? "flat" : "glass"; Apply(); Later(() => ShowPage("general")); }));
            if (s.Material != "flat")
            {
                look.Children.Add(Divider());
                var tints = new[] { "clear", "sapphire", "smoke" };
                look.Children.Add(SegmentRow("Glasfarbe", new[] { "Kristall", "Saphir", "Rauch" }, Math.Max(0, Array.IndexOf(tints, s.GlassTint ?? "clear")),
                    i => { s.GlassTint = tints[i]; Apply(); }));
            }
            root.Children.Add(Card(look));
            root.Children.Add(Footer(string.IsNullOrEmpty(LiquidGlass.Problem)
                ? "Design „Pro“: schlichte graue Seitensymbole mit Punkt unter der aktiven Seite, aufgeklappt große runde Ecken, Musik-Pille mit Verlauf aus der Cover-Farbe und Play/Weiter, Timer als Balken von Dunkelrot nach Gold. „Pro testen“ zeigt es gut 10 Sekunden lang, ohne die Einstellung zu ändern. " +
                  "Seitensymbole: farbig oder alle weiß (bei Pro immer grau). Leerlauf: Pille oder dünner Strich. Animationen findest du links unter „Animationen“."
                : "Liquid Glass: " + LiquidGlass.Problem));

            // ---------- Ausblenden ----------
            root.Children.Add(Header("Ausblenden"));
            var hide = new StackPanel();
            hide.Children.Add(ToggleRow("Automatisch nach oben ausblenden", s.AutoHide, v => { s.AutoHide = v; Apply(); }, out _));
            hide.Children.Add(Divider());
            hide.Children.Add(ToggleRow("Auch bei Musik, Timer und Downloads", s.HideWithActivities, v => { s.HideWithActivities = v; Apply(); }, out _));
            hide.Children.Add(Divider());
            hide.Children.Add(SegmentRow("Ausblenden nach", new[] { "2 s", "3 s", "5 s", "10 s" }, Nearest(Delays, s.HideDelay),
                i => { s.HideDelay = Delays[i]; Apply(); }));
            hide.Children.Add(Divider());
            hide.Children.Add(ToggleRow("Bei Vollbild ausblenden (Spiele, Videos)", s.HideInFullscreen, v => { s.HideInFullscreen = v; Apply(); }, out _));
            root.Children.Add(Card(hide));
            root.Children.Add(Footer("Versteckt? Maus an den oberen Bildschirmrand. Hinweise und Anrufe zeigt die Island immer."));

            root.Children.Add(Header("Player"));
            var pl = new StackPanel();
            pl.Children.Add(ToggleRow("Player dauerhaft erreichbar (auch pausiert)", s.KeepPlayer, v => { s.KeepPlayer = v; Apply(); }, out _));
            root.Children.Add(Card(pl));
            root.Children.Add(Footer("Spielt Spotify, wird es bevorzugt angezeigt. In der Übersicht steht immer ein schlichter Mini-Player."));

            root.Children.Add(Header("Songtexte"));
            var ly = new StackPanel();
            ly.Children.Add(ToggleRow("Songtext im Player mitlaufen lassen", s.Lyrics, v => { s.Lyrics = v; s.Save(); }, out _));
            ly.Children.Add(Divider());
            ly.Children.Add(ToggleRow("Auch auf der Startseite (unter dem kleinen Player)", s.LyricsHome, v => { s.LyricsHome = v; s.Save(); }, out _));
            ly.Children.Add(Divider());
            ly.Children.Add(SegmentRow("Schrift auf der Startseite", new[] { "Klein", "Mittel", "Groß" }, Math.Max(0, Math.Min(2, s.LyricsHomeSize)), i => { s.LyricsHomeSize = i; s.Save(); }));
            ly.Children.Add(Divider());
            ly.Children.Add(ToggleRow("In der kleinen Pille (statt Titel)", s.LyricsPill, v => { s.LyricsPill = v; s.Save(); }, out _));
            ly.Children.Add(Divider());
            ly.Children.Add(ButtonRow(SmallButton("Vorschau: Player", () => host.TestApi("/test?event=lyrics")), SmallButton("Vorschau: Startseite", () => host.TestApi("/test?event=lyrics&open=home")),
                                      SmallButton("Vorschau beenden", () => host.TestApi("/test?event=lyrics&off=1"))));
            root.Children.Add(Card(ly));
            root.Children.Add(Footer("Die Zeile, die gerade gesungen wird – für Spotify, Browser, VLC und alle anderen Player. Die Texte kommen aus der freien Datenbank LRCLIB (lrclib.net); " +
                                     "dafür schickt die Island nur Titel, Interpret und Länge des laufenden Songs, sonst nichts. Ist „Songtext im Player“ aus, fragt sie gar nicht. Nicht jeder Song hat mitlaufenden Text."));

            BackupSection(root);   // SetupSicherung.cs

            root.Children.Add(Header("System"));
            var sys = new StackPanel();
            sys.Children.Add(ToggleRow("Mit Windows starten", Autostart.Enabled, v => Autostart.Set(v), out _));
            sys.Children.Add(Divider());
            sys.Children.Add(ToggleRow("Nach neuen Versionen suchen (GitHub, 1× am Tag)", s.UpdateCheck, v => { s.UpdateCheck = v; s.Save(); }, out _));
            sys.Children.Add(Divider());
            sys.Children.Add(SegmentRow("Neue Version", new[] { "Selbst aktualisieren", "Release-Seite öffnen" }, s.UpdateMode == "page" ? 1 : 0,
                i => { s.UpdateMode = i == 1 ? "page" : "self"; s.Save(); }));
            sys.Children.Add(Divider());
            sys.Children.Add(ButtonRow(SmallButton("Jetzt nachsehen", () => host.CheckUpdateNow()), SmallButton("Release-Seite", () => IslandWindow.Open(AppUpdate.ReleasesPage))));
            if (AppUpdate.CanGoBack)
            {
                sys.Children.Add(Divider());
                sys.Children.Add(ButtonRow(SmallButton(AppUpdate.OtherVersion is Version ov ? $"Zu Version {ov.ToString(3)} wechseln" : "Zur vorigen Version zurück", () => host.GoBackVersion())));
            }
            root.Children.Add(Card(sys));
            root.Children.Add(Footer($"Version {AppUpdate.CurrentText}. " + (AppUpdate.IsDevBuild
                ? "Diese Island ist selbst gebaut (Ordner bin\\…) – sie sucht nicht nach Updates, neue Versionen kommen über Starten.bat."
                : "„Selbst aktualisieren“ lädt die neue DynamicIsland.exe, prüft sie, tauscht sie aus und startet die Island neu – erst nach deinem „Jetzt“. Die vorige Version bleibt zwei Wochen liegen.")));

            var quit = PressBorder(new Border
            {
                Background = CardBrush,
                CornerRadius = new CornerRadius(10),
                Height = 44,
                Margin = new Thickness(0, 26, 0, 0),
                Child = new TextBlock
                {
                    Text = "Dynamic Island beenden",
                    FontSize = 14.5,
                    FontFamily = Ui.TextFont,
                    Foreground = RedBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            }, () => host.Quit());
            root.Children.Add(quit);
        }

        // =================================================================
        //  Übersicht (Kacheln auswählen + sortieren)
        // =================================================================
        void BuildOverview(StackPanel root)
        {
            var selected = DashTiles.Selected(s);

            // ---------- Uhr ----------
            root.Children.Add(Header("Uhr"));
            var clock = new StackPanel();
            clock.Children.Add(SegmentRow("Format", new[] { "24 Std.", "12 Std." }, s.Clock24 ? 0 : 1, i => { s.Clock24 = i == 0; Apply(); }));
            clock.Children.Add(Divider());
            clock.Children.Add(ToggleRow("Sekunden anzeigen", s.ClockSeconds, v => { s.ClockSeconds = v; Apply(); }, out _));
            clock.Children.Add(Divider());
            var dateKeys = new[] { "short", "long", "week", "numeric", "off" };
            clock.Children.Add(ChipRow("Datum", new[] { "Sonntag, 15. Nov.", "Sonntag, 15. November", "Mit Kalenderwoche", "15.11.2026", "Kein Datum" },
                Math.Max(0, Array.IndexOf(dateKeys, s.ClockDate ?? "short")), i => { s.ClockDate = dateKeys[i]; Apply(); Later(() => ShowPage("overview")); }));
            clock.Children.Add(Divider());
            var styles = new[] { "bold", "regular", "light" };
            clock.Children.Add(SegmentRow("Schrift", new[] { "Kräftig", "Normal", "Dünn" }, Math.Max(0, Array.IndexOf(styles, s.ClockStyle ?? "bold")),
                i => { s.ClockStyle = styles[i]; Apply(); }));
            clock.Children.Add(Divider());
            var sizes = new[] { "medium", "large", "xl" };
            clock.Children.Add(SegmentRow("Größe", new[] { "Mittel", "Groß", "Sehr groß" }, Math.Max(0, Array.IndexOf(sizes, s.ClockSize ?? "large")),
                i => { s.ClockSize = sizes[i]; Apply(); }));
            clock.Children.Add(Divider());
            clock.Children.Add(ToggleRow("Akkustand neben dem Datum", s.ClockBattery, v => { s.ClockBattery = v; Apply(); }, out _));
            clock.Children.Add(Divider());
            clock.Children.Add(ToggleRow("Mini-Player neben der Uhr", s.DashPlayer, v => { s.DashPlayer = v; Apply(); }, out _));
            root.Children.Add(Card(clock));
            root.Children.Add(Footer("Gilt für die Startseite, die Uhr beim Drüberfahren und das Uhr-Widget. " +
                                     "Mit Sekunden oder 12 Std. wird die Uhr automatisch etwas kleiner, damit sie neben den Player passt."));

            root.Children.Add(Header("Vorschau"));
            var preview = new WrapPanel { Margin = new Thickness(14, 14, 14, 8) };
            foreach (var t in selected)
            {
                var cell = new StackPanel { Width = 76, Margin = new Thickness(0, 0, 0, 8) };
                var icon = DashTiles.Icon(t, 44, FieldBrush);
                icon.HorizontalAlignment = HorizontalAlignment.Center;
                cell.Children.Add(icon);
                var l = Ui.Text(t.Label, 11, Secondary, false);
                l.HorizontalAlignment = HorizontalAlignment.Center;
                l.Margin = new Thickness(0, 4, 0, 0);
                l.MaxWidth = 74;
                cell.Children.Add(l);
                preview.Children.Add(cell);
            }
            if (selected.Count == 0) preview.Children.Add(Ui.Text("Keine Kacheln ausgewählt", 13, Secondary, false));
            root.Children.Add(Card(preview));

            root.Children.Add(Header("Kacheln"));
            var list = new StackPanel();
            var ordered = selected.Concat(DashTiles.All.Where(t => !selected.Contains(t))).ToList();
            foreach (var t in ordered)
            {
                var tile = t;
                bool on = selected.Contains(t);
                int idx = selected.IndexOf(t);
                if (list.Children.Count > 0) list.Children.Add(Divider());

                var g = new Grid { MinHeight = 48, Margin = new Thickness(16, 0, 12, 0) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var icon = DashTiles.Icon(tile, 30, FieldBrush);
                icon.VerticalAlignment = VerticalAlignment.Center;
                var label = Ui.Text(tile.Label, 14.5, on ? Ui.White : Secondary, false);
                label.Margin = new Thickness(12, 0, 8, 0);
                var arrows = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
                if (on)
                {
                    var up = Ui.RoundButton("", 12, () => MoveTile(tile.Key, -1), 30, FieldBrush);
                    up.ToolTip = "Nach vorne";
                    up.Opacity = idx > 0 ? 1 : 0.3;
                    var down = Ui.RoundButton("", 12, () => MoveTile(tile.Key, 1), 30, FieldBrush);
                    down.ToolTip = "Nach hinten";
                    down.Opacity = idx < selected.Count - 1 ? 1 : 0.3;
                    down.Margin = new Thickness(6, 0, 0, 0);
                    arrows.Children.Add(up);
                    arrows.Children.Add(down);
                }
                var sw = new AppleSwitch(on, v => SetTile(tile.Key, v));
                Grid.SetColumn(icon, 0); Grid.SetColumn(label, 1); Grid.SetColumn(arrows, 2); Grid.SetColumn(sw, 3);
                g.Children.Add(icon); g.Children.Add(label); g.Children.Add(arrows); g.Children.Add(sw);
                list.Children.Add(g);
            }
            root.Children.Add(Card(list));
            root.Children.Add(Footer($"{DashTiles.Max} Kacheln in einer Reihe – dahinter kommt automatisch „Mehr“ mit allen Funktionen. " +
                                     "Verbundene AirPods bekommen von selbst eine Kachel."));

            var reset = SmallButton("Standard wiederherstellen", () =>
            {
                s.DashboardTiles = DashTiles.DefaultKeys();
                s.Save();
                Later(() => ShowPage("overview"));
            });
            reset.Margin = new Thickness(0, 14, 0, 0);
            reset.HorizontalAlignment = HorizontalAlignment.Left;
            root.Children.Add(reset);
        }

        void SetTile(string key, bool on)
        {
            var keys = DashTiles.Selected(s).Select(t => t.Key).ToList();
            if (on && !keys.Contains(key))
            {
                if (keys.Count >= DashTiles.Max)
                {
                    MessageBox.Show(this, $"Es passen höchstens {DashTiles.Max} Kacheln in die Übersicht.", "Übersicht", MessageBoxButton.OK, MessageBoxImage.Information);
                    Later(() => ShowPage("overview"));
                    return;
                }
                keys.Add(key);
            }
            if (!on) keys.Remove(key);
            s.DashboardTiles = keys;
            s.Save();
            Later(() => ShowPage("overview"));
        }

        void MoveTile(string key, int dir)
        {
            var keys = DashTiles.Selected(s).Select(t => t.Key).ToList();
            int i = keys.IndexOf(key), j = i + dir;
            if (i < 0 || j < 0 || j >= keys.Count) return;
            (keys[i], keys[j]) = (keys[j], keys[i]);
            s.DashboardTiles = keys;
            s.Save();
            Later(() => ShowPage("overview"));
        }

        // =================================================================
        //  Hinweise
        // =================================================================
        void BuildAlerts(StackPanel root)
        {
            // Aussehen der Hinweise (Design + Erscheinen)
            root.Children.Add(Header("Aussehen"));
            var sizeCard = new StackPanel();
            var sizeKeys = AlertLook.Designs.Select(d => d.Key).ToArray();
            sizeCard.Children.Add(SegmentRow("Design", AlertLook.Designs.Select(d => d.Name).ToArray(),
                Math.Max(0, Array.IndexOf(sizeKeys, s.AlertSize ?? "small")),
                i => { s.AlertSize = sizeKeys[i]; Apply(); host.PreviewAlert("claude"); }));
            sizeCard.Children.Add(Divider());
            sizeCard.Children.Add(ButtonRow(SmallButton("Vorschau: Claude", () => host.PreviewAlert("claude")),
                                            SmallButton("Vorschau: Gerät", () => host.PreviewAlert("device")),
                                            SmallButton("Vorschau: Nachricht", () => host.PreviewAlert("message"))));
            sizeCard.Children.Add(Divider());
            var motionKeys = new[] { "slide", "morph", "none" };
            sizeCard.Children.Add(SegmentRow("Erscheinen", new[] { "Schieben", "Tropfen (federnd)", "Ohne" },
                Math.Max(0, Array.IndexOf(motionKeys, s.AlertMotion ?? "slide")),
                i => { s.AlertMotion = motionKeys[i]; Apply(); host.PreviewAlert("claude"); }));
            root.Children.Add(Card(sizeCard));
            root.Children.Add(Footer("Klein: flache Pille mit kleinem Symbol und einer Zeile. Groß: großes Symbol mit Leuchten, zwei Zeilen. " +
                                     "Mitteilung: wie beim iPhone – App-Symbol im abgerundeten Quadrat, Titel mit „jetzt“, darunter der Text. " +
                                     "Minimal: nur das farbige Symbol und eine schmale Zeile. Leuchtend: Symbol im leuchtenden Kreis, farbiger Schimmer und Titel in der Ereignisfarbe. " +
                                     "Schieben: die Island wird sanft länger, der Inhalt gleitet hinein. Tropfen: die Island federt wie beim iPhone. Ohne: einfach einblenden." +
                                     (s.CleanAnim ? " Der Clean-Modus (Animationen › Stil) ist an: Hinweise gleiten dann immer ruhig hinein, ohne zu federn." : "")));

            root.Children.Add(Header("Kurz in der Island anzeigen"));
            var a = new StackPanel();
            void Row(string label, bool value, Action<bool> set)
            {
                if (a.Children.Count > 0) a.Children.Add(Divider());
                a.Children.Add(ToggleRow(label, value, v => { set(v); Apply(); }, out _));
            }
            Row("Lautstärke", s.ShowVolume, v => s.ShowVolume = v);
            Row("Kopieren (Zwischenablage)", s.ShowClipboard, v => s.ShowClipboard = v);
            Row("Zwischenablage-Verlauf merken (Strg + Alt + V)", s.ClipHistory, v => { s.ClipHistory = v; if (!v) host.ClearClipHistory(); });
            Row("Nachrichten-Verlauf merken (nur bis zum Beenden)", s.MessageHistory, v => { s.MessageHistory = v; if (!v) host.ClearMsgHistory(); });
            Row("Feststelltaste", s.ShowCapsLock, v => s.ShowCapsLock = v);
            Row("Geräte verbinden (Kopfhörer, Controller, Festplatten) mit Akku", s.ShowBluetooth, v => s.ShowBluetooth = v);
            Row("Logitech-Maus und -Tastatur: nur bei wenig Akku melden", s.LogitechEnabled, v => { s.LogitechEnabled = v; Later(() => ShowPage("alerts")); });
            if (s.LogitechEnabled)
            {
                var warnSteps = new[] { 10, 15, 20, 30 };
                a.Children.Add(Divider());
                a.Children.Add(SegmentRow("Melden unter", warnSteps.Select(x => x + " %").ToArray(), Math.Max(0, Array.IndexOf(warnSteps, s.LogitechWarnAt)), i => { s.LogitechWarnAt = warnSteps[i]; Apply(); }));
            }
            Row("WLAN-Name beim Verbinden", s.ShowWifiName, v => { s.ShowWifiName = v; if (v) host.ShowWifiAlert("Mein WLAN"); });
            Row("Kamera- und Mikrofon-Punkte (antippen zeigt die Apps)", s.ShowPrivacy, v => s.ShowPrivacy = v);
            Row("Vorschau nach einem Bildschirmfoto", s.ShowScreenshots, v => s.ShowScreenshots = v);
            Row("Auf die Island ziehen = in die Ablage", s.ShelfDrop, v => s.ShelfDrop = v);
            Row("Laufende Downloads", s.ShowDownloads, v =>
            {
                s.ShowDownloads = v;
                if (v) host.Downloads.Start();
                else host.Downloads.Stop();
            });
            root.Children.Add(Card(a));
            root.Children.Add(Footer("Downloads aus Chrome, Edge, Firefox und Opera mit Größe und Geschwindigkeit. Ordner: " +
                                     (host.Downloads.Folder ?? Native.DownloadsFolder()) + ". " +
                                     "WLAN-Name: Windows verrät ihn nur, wenn unter Datenschutz › Standort „Desktop-Apps den Zugriff erlauben“ an ist – sonst steht dort nur „Online“."));
            root.Children.Add(ButtonRow(SmallButton("Beispiel: WLAN verbunden", () => host.ShowWifiAlert("Mein WLAN")),
                                        SmallButton("Beispiel: langer Name", () => host.ShowWifiAlert("FRITZ!Box 7590 Gäste-WLAN 5 GHz")),
                                        SmallButton("Standort-Einstellungen öffnen", () => IslandWindow.Open("ms-settings:privacy-location"))));

            // ---------- Beispiele: alle Demos zum Antippen ----------
            root.Children.Add(Header("Beispiele"));
            root.Children.Add(AnimTourCard());
            var demos = new StackPanel();
            demos.Children.Add(ButtonRow(
                SmallButton("Navigation", () => Demos.Navigation(host)),
                SmallButton("Flug", () => Demos.Flight(host)),
                SmallButton("Fahrdienst", () => Demos.Ride(host)),
                SmallButton("Essenslieferung", () => Demos.Food(host)),
                SmallButton("Sport-Ticker", () => Demos.Sports(host)),
                SmallButton("Anruf", () => Demos.Call(host)),
                SmallButton("Bildschirmaufnahme", () => Demos.ScreenRecording(host)),
                SmallButton("Hotspot", () => Demos.Hotspot(host)),
                SmallButton("AirDrop", () => Demos.AirDrop(host))));
            demos.Children.Add(Divider());
            demos.Children.Add(ButtonRow(
                SmallButton("Face ID", () => Demos.FaceId(host)),
                SmallButton("Apple Pay", () => Demos.Pay(host)),
                SmallButton("AirPods", () => Demos.AirPods(host)),
                SmallButton("Laden", () => Demos.Charging(host)),
                SmallButton("Laden am Rand", () => host.ShowChargingAlert(true, 78, "right")),
                SmallButton("WLAN", () => host.ShowWifiAlert("Mein WLAN")),
                SmallButton("Stummmodus", () => Demos.Silent(host)),
                SmallButton("Notch-Modus", host.PreviewNotch)));
                demos.Children.Add(Divider());
                demos.Children.Add(ButtonRow(
                    SmallButton("Akku kritisch", () => host.ShowBatteryCritical(true)),
                    SmallButton("Energiemodus", () => host.ShowPowerModeAlert("performance")),
                    SmallButton("Energiesparen", () => host.ShowEnergySaverAlert(true)),
                    SmallButton("Bildschirm", () => host.ShowMonitorAlert(true)),
                    SmallButton("Flugmodus", () => host.ShowAirplaneAlert(true)),
                    SmallButton("Bluetooth", () => host.ShowBluetoothRadioAlert(false)),
                    SmallButton("Akku-Seite", host.ShowBattery)));
            root.Children.Add(Card(demos));
            root.Children.Add(Footer("Zum Ausprobieren: Jedes Beispiel erscheint sofort in der Island. Laufende Beispiele (Navigation, Flug …) beendest du mit „Alle Test-Animationen stoppen“ " +
                                     "hier oben oder im Menü der Island (Demos)."));

            root.Children.Add(Header("Mitteilungen & Anrufe"));
            var nt = new StackPanel();
            nt.Children.Add(ToggleRow("Windows-Mitteilungen in der Island", s.MirrorNotifications, async v =>
            {
                s.MirrorNotifications = v;
                s.Save();
                if (v) await host.Notifications.InitAsync();
                else host.Notifications.Disable();
                if (notifStatus != null) notifStatus.Text = "Status: " + host.Notifications.Status;
            }, out _));
            nt.Children.Add(Divider());
            nt.Children.Add(ToggleRow("Antworten direkt absenden (WhatsApp, Discord-DMs)", s.ReplyAutoSend, v => { s.ReplyAutoSend = v; s.Save(); }, out _));
            nt.Children.Add(Divider());
            nt.Children.Add(ToggleRow("Im Hintergrund senden, wenn der Chat schon offen ist (Fenster bleibt, wo es ist)", s.ReplyBackground, v => { s.ReplyBackground = v; s.Save(); }, out _));
            nt.Children.Add(Divider());
            nt.Children.Add(ToggleRow("Nach dem Senden zurück zum vorherigen Fenster", s.ReplyReturn, v => { s.ReplyReturn = v; s.Save(); }, out _));
            nt.Children.Add(Divider());
            notifStatus = StatusText("Status: " + host.Notifications.Status);
            nt.Children.Add(notifStatus);
            nt.Children.Add(Divider());
            nt.Children.Add(ButtonRow(SmallButton("Windows-Einstellungen öffnen", () => IslandWindow.Open("ms-settings:privacy-notifications"))));
            root.Children.Add(Card(nt));

            // ---------- Antworten pro App ----------
            root.Children.Add(Header("Antworten-Knopf pro App"));
            s.ReplyApps ??= new Dictionary<string, bool>();
            s.SeenApps ??= new List<string>();
            var ra = new StackPanel();
            var replyNames = s.SeenApps.Concat(s.ReplyApps.Keys).Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();
            if (replyNames.Count == 0) ra.Children.Add(StatusText("Noch keine Nachrichten – Apps erscheinen hier nach ihrer ersten Mitteilung."));
            for (int i = 0; i < replyNames.Count; i++)
            {
                var n = replyNames[i];
                bool cur = s.ReplyApps.Where(kv => string.Equals(kv.Key, n, StringComparison.OrdinalIgnoreCase)).Select(kv => (bool?)kv.Value).FirstOrDefault()
                           ?? IslandWindow.DefaultReply(n);
                if (i > 0) ra.Children.Add(Divider());
                ra.Children.Add(ToggleRow(n, cur, v =>
                {
                    s.ReplyApps.Keys.Where(k => string.Equals(k, n, StringComparison.OrdinalIgnoreCase)).ToList().ForEach(k => s.ReplyApps.Remove(k));
                    if (v != IslandWindow.DefaultReply(n)) s.ReplyApps[n] = v;   // nur Abweichungen vom Standard speichern
                    s.Save();
                }, out _));
            }
            root.Children.Add(Card(ra));
            root.Children.Add(Footer("Zeigt bei Nachrichten dieser App den Knopf „Antworten“. Standard: an bei Chat-Apps (WhatsApp, Discord, Teams, Telegram, Signal …), " +
                                     "aus bei Smartphone-Link und allen anderen Apps."));
            root.Children.Add(Footer("Neue Nachrichten von WhatsApp, Discord, Teams und anderen Apps erscheinen oben, eingehende Anrufe größer mit grünem Hörer. " +
                                     "Mit dem Antworten-Knopf schreibst du direkt in der Island: Die App öffnet den Chat (WhatsApp über die Suche, Discord-DMs per Direktlink) " +
                                     "und sendet – oder fügt nur ein, wenn „direkt absenden“ aus ist. Andere Apps: Text wird eingefügt. " +
                                     "Windows muss den Zugriff auf Mitteilungen erlauben."));

            // Prioritätsliste: kommen mehrere Hinweise gleichzeitig, erscheinen sie nacheinander in dieser Reihenfolge
            root.Children.Add(Header("Mehrere Hinweise gleichzeitig"));
            var stackCard = new StackPanel();
            stackCard.Children.Add(ToggleRow("Gleichzeitig zeigen", s.AlertStack, v => { s.AlertStack = v; Apply(); }, out _));
            stackCard.Children.Add(Divider());
            stackCard.Children.Add(SegmentRow("Anordnung", new[] { "Darunter", "Seitlich" }, s.AlertStackSide ? 1 : 0, i => { s.AlertStackSide = i == 1; Apply(); }));
            root.Children.Add(Card(stackCard));
            root.Children.Add(Footer("An: Der wichtigste Hinweis steht in der Island, bis zu zwei weitere erscheinen sofort als kleine Pillen – darunter oder seitlich daneben (rechts, dann links). " +
                                     "jede mit eigener Anzeigezeit. Antippen holt eine Pille in die Island. Aus: Hinweise erscheinen nacheinander."));

            SnoozeSection(root);   // SetupFreieTage.cs

            root.Children.Add(Header("Reihenfolge bei mehreren Hinweisen"));
            var prioList = new StackPanel();
            s.AlertPriority ??= new List<string>();
            foreach (var (key, _) in IslandWindow.AlertCategories)
                if (!s.AlertPriority.Contains(key)) s.AlertPriority.Add(key);
            for (int i = 0; i < s.AlertPriority.Count; i++)
            {
                int idx = i;
                var key = s.AlertPriority[i];
                var name = IslandWindow.AlertCategories.FirstOrDefault(x => x.Key == key).Name ?? key;
                if (i > 0) prioList.Children.Add(Divider());
                var row = new Grid { MinHeight = 40, Margin = new Thickness(16, 0, 10, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var num = Ui.Text((i + 1).ToString(), 13, Secondary, true);
                num.VerticalAlignment = VerticalAlignment.Center;
                var lbl = Ui.Text(name, 14, Ui.White, false);
                lbl.VerticalAlignment = VerticalAlignment.Center;
                var up = Ui.RoundButton("", 11, () => MovePrio(idx, -1), 28, FieldBrush, Ui.White);
                var down = Ui.RoundButton("", 11, () => MovePrio(idx, 1), 28, FieldBrush, Ui.White);
                if (i == 0) up.Opacity = 0.3;
                if (i == s.AlertPriority.Count - 1) down.Opacity = 0.3;
                var arrows = Ui.HStack(6, up, down);
                arrows.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(lbl, 1); Grid.SetColumn(arrows, 2);
                row.Children.Add(num); row.Children.Add(lbl); row.Children.Add(arrows);
                prioList.Children.Add(row);
            }
            root.Children.Add(Card(prioList));
            root.Children.Add(Footer("Kommen mehrere Hinweise gleichzeitig, steht der oberste in der Island (die anderen darunter oder danach). " +
                                     "Ein wichtigerer Hinweis unterbricht einen weniger wichtigen; der kommt danach mit seiner Restzeit wieder."));
        }

        // =================================================================
        //  Animationen: pro Ereignis wählen + direkt testen
        // =================================================================
        // Teile einer Animation (frei kombinierbar) und Licht-Effekte (mehrere gleichzeitig)
        static readonly (string Key, string Name)[] AnimPartDefs = { ("app", "App"), ("glow", "Licht"), ("bounce", "Hüpfen") };
        static readonly (string Key, string Name)[] GlowDefs = { ("orbit", "Umlauf"), ("halo", "Schein"), ("shine", "Glanz"), ("ring", "Rahmen") };
        static readonly (string Hex, string Name)[] AnimPalette =
        {
            ("#FF453A", "Rot"), ("#FF9F0A", "Orange"), ("#FFD60A", "Gelb"), ("#30D158", "Grün"), ("#64D2FF", "Türkis"),
            ("#0A84FF", "Blau"), ("#5E5CE6", "Indigo"), ("#BF5AF2", "Lila"), ("#FF375F", "Pink"), ("#F5F5F7", "Weiß"),
        };

        static HashSet<string> SplitSet(string v) =>
            new HashSet<string>((v ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        /// <summary>Werte in fester Reihenfolge (wie in der Auswahl) zusammenfügen.</summary>
        static string JoinSet(IEnumerable<(string Key, string Name)> order, HashSet<string> set) =>
            string.Join(",", order.Select(d => d.Key).Where(set.Contains));

        /// <summary>Mehrfachauswahl als Kapseln: an = blau mit Haken. Nach jedem Klick werden alle Kapseln neu gefärbt.</summary>
        sealed class ChipSet
        {
            public WrapPanel Panel = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            public Action Changed;
            readonly List<Action> refresh = new List<Action>();

            public ChipSet((string Key, string Name)[] items, Func<string, bool> isOn, Action<string> click)
            {
                foreach (var (key, name) in items)
                {
                    var k = key;
                    var check = Ui.Glyph("", 10, Ui.White);
                    check.Margin = new Thickness(0, 0, 5, 0);
                    var txt = Ui.Text(name, 12.5, Ui.White, false);
                    var chip = new Border
                    {
                        CornerRadius = new CornerRadius(14), Padding = new Thickness(11, 5, 12, 5), Margin = new Thickness(0, 0, 6, 6),
                        Cursor = Cursors.Hand, Child = Ui.HStack(0, check, txt)
                    };
                    void Paint()
                    {
                        bool on = isOn(k);
                        chip.Background = on ? BlueBrush : FieldBrush;
                        check.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
                        txt.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
                        txt.Foreground = on ? Ui.White : Secondary;
                    }
                    refresh.Add(Paint);
                    chip.MouseEnter += (o, e) => chip.Opacity = 0.85;
                    chip.MouseLeave += (o, e) => chip.Opacity = 1;
                    chip.MouseLeftButtonUp += (o, e) =>
                    {
                        e.Handled = true;
                        try { click(k); } catch (Exception ex) { Program.Log(ex); }
                        foreach (var r in refresh) r();
                        Changed?.Invoke();
                    };
                    Panel.Children.Add(chip);
                    Paint();
                }
            }
        }

        /// <summary>Zeile mit kleiner Beschriftung links und Kapseln rechts daneben.</summary>
        static FrameworkElement ChipLine(string label, ChipSet chips, double indent = 16)
        {
            var g = new Grid { Margin = new Thickness(indent, 0, 12, 4) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(78) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var l = Ui.Text(label, 12.5, Secondary, false);
            l.VerticalAlignment = VerticalAlignment.Top;
            l.Margin = new Thickness(0, 6, 0, 0);
            Grid.SetColumn(chips.Panel, 1);
            g.Children.Add(l); g.Children.Add(chips.Panel);
            return g;
        }

        static string DescribeAnim(HashSet<string> parts) =>
            parts.Count == 0 ? "Aus" : string.Join(" + ", AnimPartDefs.Where(d => parts.Contains(d.Key)).Select(d => d.Name));

        // =================================================================
        //  Animationen – oben der Stil (Standard/Clean), darunter aufklappbare Zeilen statt langer Karten
        // =================================================================
        /// <summary>Welche aufklappbaren Zeilen offen sind (bleibt beim Neuaufbau der Seite erhalten).</summary>
        readonly HashSet<string> openSections = new HashSet<string>();

        /// <summary>Aufklappbare Zeile: links Symbol/Punkt, Titel, rechts eine kurze Zusammenfassung, optional ein Knopf, Pfeil.
        /// Der Inhalt wird erst beim ersten Aufklappen gebaut.</summary>
        FrameworkElement Disclosure(string id, FrameworkElement lead, string title, Func<string> summary, Func<FrameworkElement> body, FrameworkElement trailing = null)
        {
            var panel = new StackPanel();
            var head = new Grid { MinHeight = 50, Background = Brushes.Transparent, Cursor = Cursors.Hand };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var inner = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 0, 12, 0), Child = head, Background = Brushes.Transparent };
            if (lead != null)
            {
                lead.VerticalAlignment = VerticalAlignment.Center;
                lead.Margin = new Thickness(0, 0, 12, 0);
                head.Children.Add(lead);
            }
            var t = Ui.Text(title, 14.5, Ui.White, false);
            t.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(t, 1);
            head.Children.Add(t);
            var sum = Ui.Text("", 12.5, Secondary, false);
            sum.VerticalAlignment = VerticalAlignment.Center;
            sum.Margin = new Thickness(10, 0, 10, 0);
            sum.TextTrimming = TextTrimming.CharacterEllipsis;
            sum.MaxWidth = 230;
            Grid.SetColumn(sum, 2);
            head.Children.Add(sum);
            if (trailing != null)
            {
                trailing.VerticalAlignment = VerticalAlignment.Center;
                trailing.Margin = new Thickness(0, 0, 10, 0);
                Grid.SetColumn(trailing, 3);
                head.Children.Add(trailing);
            }
            var rot = new RotateTransform(0);
            var chev = Ui.Glyph("", 10, Secondary);
            chev.VerticalAlignment = VerticalAlignment.Center;
            chev.RenderTransformOrigin = new Point(0.5, 0.5);
            chev.RenderTransform = rot;
            Grid.SetColumn(chev, 4);
            head.Children.Add(chev);
            var host = new Border { Visibility = Visibility.Collapsed };
            void Set(bool open, bool anim)
            {
                if (open && host.Child == null)
                {
                    FrameworkElement b = null;
                    try { b = body(); } catch (Exception ex) { Program.Log(ex); }
                    host.Child = new StackPanel { Children = { Divider(), b ?? new Border(), new Border { Height = 6 } } };
                }
                host.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
                double to = open ? 90 : 0;
                if (anim && !Ui.ReduceMotion) rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                else { rot.BeginAnimation(RotateTransform.AngleProperty, null); rot.Angle = to; }
                try { sum.Text = summary?.Invoke() ?? ""; } catch { sum.Text = ""; }
            }
            inner.MouseEnter += (o, e) => inner.Background = Ui.Br(Colors.White, 8);
            inner.MouseLeave += (o, e) => inner.Background = Brushes.Transparent;
            inner.MouseLeftButtonUp += (o, e) =>
            {
                if (e.Handled) return;
                bool open = !openSections.Contains(id);
                if (open) openSections.Add(id); else openSections.Remove(id);
                Set(open, true);
            };
            panel.Children.Add(inner);
            panel.Children.Add(host);
            Set(openSections.Contains(id), false);
            return panel;
        }

        /// <summary>Mehrere Zeilen in einer Karte, getrennt durch feine Linien.</summary>
        static Border Rows(params FrameworkElement[] rows)
        {
            var p = new StackPanel();
            for (int i = 0; i < rows.Length; i++)
            {
                if (i > 0) p.Children.Add(Divider());
                p.Children.Add(rows[i]);
            }
            return Card(p);
        }

        /// <summary>Kleines farbiges Symbol-Quadrat für Zeilen (wie in der Seitenleiste).</summary>
        static Border RowIcon(string glyph, Color tint) => new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(7),
            Background = new LinearGradientBrush(CatStyle.Mix(tint, Colors.White, 0.18), CatStyle.Mix(tint, Colors.Black, 0.12), 90),
            Child = new ContentControl { Content = Ui.Glyph(glyph, 13, Ui.White), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Focusable = false }
        };

        /// <summary>Erklärtext innerhalb einer aufgeklappten Zeile.</summary>
        static TextBlock Note(string text)
        {
            var t = Footer(text);
            t.Margin = new Thickness(16, 6, 16, 8);
            return t;
        }

        void BuildAnim(StackPanel root)
        {
            s.AnimModes ??= new Dictionary<string, string>();
            s.GlowStyles ??= new Dictionary<string, string>();

            // ---------- Stil: Standard oder Clean ----------
            root.Children.Add(Header("Stil"));
            root.Children.Add(StyleCard());
            root.Children.Add(Footer("Clean macht alle Animationen ruhig und schlicht: nichts federt oder wackelt, die Island gleitet weich in ihre Größe, " +
                                     "Hüpfen wird zu einem sanften Puls, das Licht ist ein dünner Streifen ohne Schweif, der Rahmen leuchtet nur einmal, " +
                                     "die Katzen bleiben sitzen und Laptop-Symbole zittern nicht. Gilt für alles, auch für die Hinweise. „Testen“ zeigt ein Beispiel, ohne etwas umzustellen."));

            // ---------- Licht ----------
            root.Children.Add(Header("Licht"));
            var stdChips = new ChipSet(GlowDefs, k => SplitSet(s.GlowStyle ?? "orbit").Contains(k), k =>
            {
                var set = SplitSet(s.GlowStyle ?? "orbit");
                if (!set.Remove(k)) set.Add(k);
                if (set.Count == 0) return;                   // mindestens ein Effekt bleibt an
                s.GlowStyle = JoinSet(GlowDefs, set);
                s.Save();
                host.Glow(Ui.Accent);
            });
            var orbitLooks = new[] { "comet", "line" };
            var orbitEnds = new[] { "soft", "close" };
            root.Children.Add(Rows(
                new StackPanel { Margin = new Thickness(0, 12, 0, 6), Children = { ChipLine("Effekt", stdChips) } },
                SegmentRow("Umlauf-Look", new[] { "Komet", "Streifen" }, Math.Max(0, Array.IndexOf(orbitLooks, s.OrbitLook ?? "comet")),
                    i => { s.OrbitLook = orbitLooks[i]; s.Save(); host.Glow(Ui.Accent, "orbit"); }),
                SegmentRow("Umlauf-Ende", new[] { "Weich auslaufen", "Rahmen schließen" }, Math.Max(0, Array.IndexOf(orbitEnds, s.OrbitEnd ?? "soft")),
                    i => { s.OrbitEnd = orbitEnds[i]; s.Save(); host.Glow(Ui.Accent, "orbit"); }),
                ButtonRow(SmallButton("Vorschau", () => host.Glow(Ui.Accent)), SmallButton("Nur Umlauf", () => host.Glow(Ui.Accent, "orbit")))));
            root.Children.Add(Footer("Umlauf: ein Licht läuft einmal um die Island. Schein: weicher Schimmer dahinter. Glanz: ein Reflex zieht darüber. Rahmen: der Rand leuchtet auf. " +
                                     "Mehrere Effekte laufen gleichzeitig, die Farbe kommt vom Ereignis. Im Clean-Modus läuft immer nur der erste Effekt, als schlichter Streifen."));

            // ---------- Ereignisse: eine Zeile je Ereignis ----------
            root.Children.Add(Header("Ereignisse"));
            var evRows = new List<FrameworkElement>();
            foreach (var (key, name, color) in IslandWindow.AnimEvents)
                evRows.Add(EventRow(key, name, color));
            root.Children.Add(Rows(evRows.ToArray()));
            root.Children.Add(Footer("App: die Island wird länger und zeigt das App-Symbol groß. Licht: die Licht-Effekte. Hüpfen: ein kleiner Federhüpfer. " +
                                     "Alles lässt sich kombinieren. Farbpunkt antippen = eigene Farbe, ▶ = testen. Unter „Farben“ läuft das Licht im Farbverlauf eines Farbschemas."));
            root.Children.Add(ButtonRow(
                SmallButton("Alle: App + Licht", () => SetAllAnim("app,glow")),
                SmallButton("Alle: App + Licht + Hüpfen", () => SetAllAnim("app,glow,bounce")),
                SmallButton("Alle: nur Licht", () => SetAllAnim("glow")),
                SmallButton("Alle aus", () => SetAllAnim("off"), true)));
            ((FrameworkElement)root.Children[root.Children.Count - 1]).Margin = new Thickness(0, 10, 0, 0);
            root.Children.Add(SchemeAllButtons());

            // ---------- Warten und eigene Farbschemata (SetupFarben.cs) ----------
            WaitSection(root);
            GradientLink(root);   // SetupVerlaeufe.cs

            // ---------- Laden & Laptop ----------
            root.Children.Add(Header("Laden & Laptop"));
            s.IconMotion ??= new Dictionary<string, string>();
            s.LaptopAnimParts ??= new Dictionary<string, string>();
            s.LaptopPlace ??= new Dictionary<string, string>();
            var lapRows = new List<FrameworkElement>
            {
                Disclosure("anim-charge", RowIcon("", Ui.Green), "Aufladen",
                    () => !s.ChargeAnim ? "Aus" : (s.ChargePlace == "left" ? "Links oben" : s.ChargePlace == "right" ? "Rechts oben" : "In der Island"), ChargeBody,
                    PlayButton(() => host.ShowChargingAlert(true, 78)))
            };
            foreach (var (evKey, evName, evGlyph) in LaptopAnims.Events)
            {
                var k = evKey;
                var fallback = IslandWindow.AnimEvents.FirstOrDefault(e => e.Key == k).Color;
                lapRows.Add(Disclosure("anim-lap-" + k, RowIcon(evGlyph, host.EventColor(k, fallback)), evName,
                    () => LaptopSummary(k), () => LaptopBody(k), PlayButton(() => host.TestEvent(k, fallback))));
            }
            root.Children.Add(Rows(lapRows.ToArray()));
            root.Children.Add(Footer("Bewegte Symbole beim Einstecken, für Akku, Energiemodus, Bildschirme, Flugmodus und Bluetooth. Zeile aufklappen für Ablauf, Tempo, Ort und Farbe."));

            // ---------- Farben ----------
            s.AppColors ??= new Dictionary<string, string>();
            s.DeviceColors ??= new Dictionary<string, string>();
            s.SeenApps ??= new List<string>();
            s.SeenDevices ??= new List<string>();
            root.Children.Add(Header("Farben"));
            root.Children.Add(Rows(
                Disclosure("anim-appcolors", RowIcon("", Ui.Blue), "Farbe pro App", () => CountText(s.AppColors.Count),
                    () => new StackPanel { Children = { NamedColorList(s.SeenApps, s.AppColors, "App-Name, z. B. WhatsApp", "message"),
                        Note("Gilt für Nachrichten dieser App: Licht und Rand der Mitteilung. Apps erscheinen hier, sobald eine Nachricht von ihnen kam, oder du trägst sie selbst ein. Ohne eigene Farbe gilt „Neue Nachricht“.") } }),
                Disclosure("anim-devcolors", RowIcon("", Ui.Purple), "Farbe pro Gerät", () => CountText(s.DeviceColors.Count),
                    () => new StackPanel { Children = { NamedColorList(s.SeenDevices, s.DeviceColors, "Gerätename, z. B. soundcore Q20i", "device"),
                        Note("Gilt, wenn sich das Gerät verbindet: Licht und Symbol – Bluetooth-Geräte, Controller und USB-Sticks (Name des Laufwerks). Ohne eigene Farbe gilt „Gerät verbunden“.") } }),
                Disclosure("anim-batglow", RowIcon("", Ui.Orange), "Licht nach Akkustand", () => s.BatteryGlow ? $"Rot < {s.BatteryLow} %, grün ab {s.BatteryHigh} %" : "Aus", BatteryGlowBody)));

            // ---------- Alle abspielen ----------
            root.Children.Add(Header("Alle abspielen"));
            root.Children.Add(AnimTourCard());

            // ---------- Apple Design Test ----------
            var dh = Header("Apple Design Test");
            designTestAnchor = dh;
            root.Children.Add(dh);
            root.Children.Add(DesignTestCard());
            root.Children.Add(Footer("Prüft die Island gegen Apples Regeln für flüssige Oberflächen: Gesten (1:1 folgen, Schwung vorausberechnen, Schwellen, langer Druck), " +
                                     "Bewegung (Federn, die sich mitten drin übernehmen lassen, Gummiband), Haptik, Vorschläge, Fehlerkosten und die übergeordneten Prinzipien. " +
                                     "Die Federn werden live gemessen – die Island wächst dafür kurz und wird mitten in der Bewegung zurückgelenkt. Das Ergebnis liegt auch als Textdatei „apple-design-test.txt“ im Datenordner."));
        }

        FrameworkElement designTestAnchor;

        /// <summary>Zum Abschnitt „Apple Design Test“ blättern (nach dem Aufbau der Seite).</summary>
        public void ScrollToDesignTest()
        {
            if (page != "anim") ShowPage("anim");
            Dispatcher.BeginInvoke(new Action(() => designTestAnchor?.BringIntoView()), DispatcherPriority.Loaded);
        }

        /// <summary>Knopf „Apple Design Test“ mit Zusammenfassung und Ergebnisliste nach Bereichen.</summary>
        FrameworkElement DesignTestCard()
        {
            var panel = new StackPanel { Margin = new Thickness(16, 14, 16, 12) };
            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var status = Ui.Text("", 12.5, Secondary, false);
            status.TextWrapping = TextWrapping.Wrap;
            status.TextTrimming = TextTrimming.None;
            status.VerticalAlignment = VerticalAlignment.Center;
            status.Margin = new Thickness(12, 0, 0, 0);
            Grid.SetColumn(status, 1);
            var list = new StackPanel();
            void Show()
            {
                list.Children.Clear();
                var res = host.LastDesignTest;
                if (host.DesignTestRunning) { status.Text = "Läuft … die Island bewegt sich kurz."; return; }
                if (res == null) { status.Text = "Noch nicht gelaufen."; return; }
                status.Text = IslandWindow.DesignSummary(res) + " · " + host.LastDesignTestAt.ToString("HH:mm");
                foreach (var g in res.GroupBy(r => r.Area))
                {
                    var gh = Ui.Text(g.Key, 12.5, HeaderBrush, true);
                    gh.Margin = new Thickness(0, 16, 0, 4);
                    list.Children.Add(gh);
                    foreach (var r in g) list.Children.Add(DesignRow(r));
                }
            }
            var btn = FilledSmall("Apple Design Test", () =>
            {
                if (host.DesignTestRunning) return;
                host.RunAppleDesignTest(null);
                Show();
            });
            top.Children.Add(btn);
            top.Children.Add(status);
            panel.Children.Add(top);
            panel.Children.Add(list);
            Action handler = () => Dispatcher.BeginInvoke(new Action(Show));
            host.DesignTestDone += handler;
            panel.Unloaded += (o, e) => host.DesignTestDone -= handler;
            panel.Loaded += (o, e) => { host.DesignTestDone -= handler; host.DesignTestDone += handler; Show(); };
            Show();
            return Card(panel);
        }

        /// <summary>Eine Zeile im Ergebnis: farbiges Zeichen (✓ erfüllt, ≈ teilweise, ✗ fehlt, – trifft nicht zu), Regel, Befund.</summary>
        static FrameworkElement DesignRow(DesignCheck r)
        {
            var (glyph, col) = r.Status switch
            {
                "ok" => ("✓", Ui.Green),
                "part" => ("≈", Ui.Orange),
                "fail" => ("✗", Ui.Red),
                _ => ("–", Color.FromRgb(0x63, 0x63, 0x66))
            };
            var mark = new Border
            {
                Width = 20, Height = 20, CornerRadius = new CornerRadius(10), Background = Ui.Br(col), VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 1, 10, 0), ToolTip = IslandWindow.StatusLabel(r.Status),
                Child = new TextBlock { Text = glyph, FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Ui.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            var rule = Ui.Text(r.Rule, 13.5, r.Status == "na" ? Secondary : Ui.White, false);
            rule.TextWrapping = TextWrapping.Wrap;
            rule.TextTrimming = TextTrimming.None;
            var detail = Ui.Text(r.Detail, 12, Secondary, false);
            detail.TextWrapping = TextWrapping.Wrap;
            detail.TextTrimming = TextTrimming.None;
            detail.LineHeight = 16.5;
            detail.Margin = new Thickness(0, 2, 0, 0);
            var g = new Grid { Margin = new Thickness(0, 5, 0, 5) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var texts = new StackPanel { Children = { rule, detail } };
            Grid.SetColumn(texts, 1);
            g.Children.Add(mark); g.Children.Add(texts);
            return g;
        }

        static string CountText(int n) => n == 0 ? "Standard" : n == 1 ? "1 eigene" : $"{n} eigene";

        /// <summary>Runder ▶-Knopf in einer Zeile (Beispiel abspielen, ohne die Zeile aufzuklappen).</summary>
        static Border PlayButton(Action play)
        {
            var b = Ui.RoundButton("", 11, play, 28, FieldBrush, Ui.White);
            b.ToolTip = "Testen";
            return b;
        }

        /// <summary>Zwei große Kacheln „Standard“ und „Clean“ – antippen wählt den Stil, „Testen“ zeigt ein Beispiel.</summary>
        FrameworkElement StyleCard()
        {
            var grid = new Grid { Margin = new Thickness(12) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var tiles = new List<(Border tile, bool clean, Border check)>();
            void Paint()
            {
                foreach (var (tile, clean, check) in tiles)
                {
                    bool sel = s.CleanAnim == clean;
                    tile.BorderBrush = sel ? BlueBrush : Ui.Br(Colors.White, 16);
                    tile.Background = sel ? Ui.Br(Color.FromArgb(34, 0x0A, 0x84, 0xFF)) : Ui.Br(Colors.White, 6);
                    check.Visibility = sel ? Visibility.Visible : Visibility.Hidden;
                }
            }
            Border Tile(bool clean, string name, string desc)
            {
                // kleine Vorschau: schwarze Pille, Standard mit leuchtendem Kometen, Clean mit dünner Linie
                var c = Ui.Accent;
                var pillPrev = new Grid { Width = 100, Height = 28, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 2, 0, 12) };
                pillPrev.Children.Add(new Border { CornerRadius = new CornerRadius(14), Background = Brushes.Black, BorderBrush = Ui.Br(Colors.White, 30), BorderThickness = new Thickness(1) });
                var light = CatStyle.Mix(c, Colors.White, 0.25);
                // Standard: kräftiger Komet mit Schweif (Verlauf) und Leuchten; Clean: dünne, gleichmäßige Linie
                var stroke = new Rectangle
                {
                    RadiusX = 14, RadiusY = 14, StrokeThickness = clean ? 1.3 : 2.6, Margin = new Thickness(clean ? 0.6 : 1.3),
                    Stroke = clean ? Ui.Br(light, 190)
                        : new LinearGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 0.05), new GradientStop(c, 0.55), new GradientStop(Colors.White, 0.95) }, 0),
                    StrokeDashArray = clean ? null : new DoubleCollection { 22, 100 }, StrokeDashCap = PenLineCap.Round, StrokeDashOffset = clean ? 0 : -14
                };
                if (!clean) stroke.Effect = new DropShadowEffect { Color = c, BlurRadius = 10, ShadowDepth = 0, Opacity = 1 };
                pillPrev.Children.Add(stroke);
                var check = new Border
                {
                    Width = 20, Height = 20, CornerRadius = new CornerRadius(10), Background = BlueBrush,
                    HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                    Child = new ContentControl { Content = Ui.Glyph("", 10, Ui.White), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Focusable = false }
                };
                var title = Ui.Text(name, 15, Ui.White, true);
                var d = Ui.Text(desc, 12, Secondary, false);
                d.TextWrapping = TextWrapping.Wrap;
                d.TextTrimming = TextTrimming.None;
                d.Margin = new Thickness(0, 3, 0, 12);
                var test = SmallButton("▶ Testen", () => host.TestAnimStyle(clean));
                test.HorizontalAlignment = HorizontalAlignment.Left;
                var g = new Grid();
                g.Children.Add(new StackPanel { Children = { pillPrev, title, d, test } });
                g.Children.Add(check);
                var tile = new Border { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1.5), Padding = new Thickness(14, 14, 14, 14), Cursor = Cursors.Hand, Child = g };
                tile.MouseLeftButtonUp += (o, e) =>
                {
                    if (e.Handled || s.CleanAnim == clean) return;
                    s.CleanAnim = clean;
                    Apply();
                    Paint();
                    host.TestAnimStyle(clean);
                };
                tiles.Add((tile, clean, check));
                return tile;
            }
            var std = Tile(false, "Standard", "Federnd und lebendig – Licht mit Schweif, Hüpfer, Tropfen und hüpfende Katzen.");
            var cl = Tile(true, "Clean", "Ruhig und schlicht – weiches Gleiten, sanfter Puls, dünnes Licht, nichts wackelt.");
            Grid.SetColumn(cl, 2);
            grid.Children.Add(std); grid.Children.Add(cl);
            Paint();
            return Card(grid);
        }

        /// <summary>Zeile eines Ereignisses: Farbpunkt, Name, Zusammenfassung, ▶; aufgeklappt App/Licht/Hüpfen und Licht-Effekt.</summary>
        FrameworkElement EventRow(string key, string name, Color color)
        {
            var k = key; var c = color;
            string Mode() => s.AnimModes.TryGetValue(k, out var m) ? m : "off";
            HashSet<string> Over() => s.GlowStyles.TryGetValue(k, out var g) ? SplitSet(g) : new HashSet<string>();
            var dot = new Border
            {
                Width = 18, Height = 18, CornerRadius = new CornerRadius(9),
                Background = EventDotBrush(k, c), BorderBrush = Ui.Br(Colors.White, 90), BorderThickness = new Thickness(1.5),
                Cursor = Cursors.Hand, ToolTip = "Farbe ändern", Margin = new Thickness(4, 0, 0, 0)
            };
            dot.MouseLeftButtonUp += (o, e) =>
            {
                e.Handled = true;   // nicht zugleich auf- oder zuklappen
                void Pick(string hex)
                {
                    s.AnimColors ??= new Dictionary<string, string>();
                    if (hex == null) s.AnimColors.Remove(k); else s.AnimColors[k] = hex;
                    s.Save();
                    dot.Background = EventDotBrush(k, c);
                    host.TestEvent(k, c);
                }
                ColorPicker.Show((FrameworkElement)o, s.AnimColors.TryGetValue(k, out var curHex) ? curHex : ColorPicker.Hex(c), s, Pick, () => Pick(null));
            };
            FrameworkElement row = null;
            FrameworkElement Body()
            {
                var card = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
                var animChips = new ChipSet(AnimPartDefs, p => IslandWindow.ParseAnim(Mode()).Contains(p), p =>
                {
                    var set = IslandWindow.ParseAnim(Mode());
                    if (!set.Remove(p)) set.Add(p);
                    s.AnimModes[k] = set.Count == 0 ? "off" : JoinSet(AnimPartDefs, set);
                    s.Save();
                    if (set.Count > 0) host.TestEvent(k, c);
                });
                card.Children.Add(ChipLine("Animation", animChips));
                var lightDefs = new[] { ("", "Standard") }.Concat(GlowDefs).ToArray();
                var lightChips = new ChipSet(lightDefs, g => g == "" ? Over().Count == 0 : Over().Contains(g), g =>
                {
                    if (g == "") s.GlowStyles.Remove(k);
                    else
                    {
                        var set = Over();
                        if (!set.Remove(g)) set.Add(g);
                        if (set.Count == 0) s.GlowStyles.Remove(k); else s.GlowStyles[k] = JoinSet(GlowDefs, set);
                    }
                    s.Save();
                    host.TestEvent(k, c);
                });
                var lightLine = ChipLine("Licht", lightChips);
                card.Children.Add(lightLine);
                var schemeLine = EventSchemeLine(k, c, dot);   // Farbschema (Farben.cs)
                card.Children.Add(schemeLine);
                if (LaptopAnims.Events.Any(e => e.Key == k))
                    card.Children.Add(Note("Symbol, Ablauf, Tempo, Ort und Farbe stellst du unter „Laden & Laptop“ ein."));
                void Sync()
                {
                    lightLine.Visibility = IslandWindow.ParseAnim(Mode()).Contains("glow") ? Visibility.Visible : Visibility.Collapsed;
                    schemeLine.Visibility = lightLine.Visibility;
                    if (row is StackPanel sp && sp.Children[0] is Border b && b.Child is Grid hg)
                        foreach (var tb in hg.Children.OfType<TextBlock>()) if (Grid.GetColumn(tb) == 2) tb.Text = DescribeAnim(IslandWindow.ParseAnim(Mode()));
                }
                animChips.Changed = Sync;
                Sync();
                return card;
            }
            row = Disclosure("anim-ev-" + k, dot, name, () => DescribeAnim(IslandWindow.ParseAnim(Mode())), Body, PlayButton(() => host.TestEvent(k, c)));
            return row;
        }

        /// <summary>Inhalt der Zeile „Aufladen“: Animation, Ablauf, Tempo, Ort, Farbe, „Akku voll“ und Beispiele.</summary>
        FrameworkElement ChargeBody()
        {
            var charge = new StackPanel();
            void TestCharge() => host.ShowChargingAlert(true, 78);
            FrameworkElement partsRow = null, speedRow = null;
            void SyncCharge()
            {
                var v = s.ChargeAnim ? Visibility.Visible : Visibility.Collapsed;
                foreach (var el in new[] { partsRow, speedRow }) if (el != null) el.Visibility = v;
            }
            charge.Children.Add(ToggleRow("Animation beim Einstecken", s.ChargeAnim,
                v => { s.ChargeAnim = v; s.Save(); SyncCharge(); TestCharge(); }, out _));
            var chargePartDefs = new[] { ("fill", "Füllung läuft hoch"), ("bolt", "Blitz springt auf"), ("shine", "Lichtstreifen") };
            var partChips = new ChipSet(chargePartDefs, p => SplitSet(s.ChargeAnimParts).Contains(p), p =>
            {
                var set = SplitSet(s.ChargeAnimParts);
                if (!set.Remove(p)) set.Add(p);
                if (set.Count == 0) return;
                s.ChargeAnimParts = JoinSet(chargePartDefs, set);
                s.Save();
                TestCharge();
            });
            partsRow = new StackPanel { Margin = new Thickness(0, 0, 0, 2), Children = { Divider(), new Border { Height = 8 }, ChipLine("Ablauf", partChips) } };
            charge.Children.Add(partsRow);
            var speedKeys = new[] { "slow", "normal", "fast" };
            speedRow = new StackPanel { Children = { Divider(), SegmentRow("Tempo", new[] { "Langsam", "Normal", "Schnell" },
                Math.Max(0, Array.IndexOf(speedKeys, s.ChargeAnimSpeed ?? "normal")),
                i => { s.ChargeAnimSpeed = speedKeys[i]; s.Save(); TestCharge(); }) } };
            charge.Children.Add(speedRow);
            var placeKeys = new[] { "island", "left", "right" };
            charge.Children.Add(Divider());
            charge.Children.Add(SegmentRow("Ort", new[] { "In der Island", "Links oben", "Rechts oben" },
                Math.Max(0, Array.IndexOf(placeKeys, s.ChargePlace ?? "island")),
                i => { s.ChargePlace = placeKeys[i]; s.Save(); TestCharge(); }));
            var chargeColorDefs = new[] { ("", "Grün"), ("#FFD60A", "Gelb"), ("#FF9F0A", "Orange"), ("#64D2FF", "Türkis"),
                                          ("#0A84FF", "Blau"), ("#BF5AF2", "Lila"), ("#F5F5F7", "Weiß") };
            var colorChips = new ChipSet(chargeColorDefs, h => (s.ChargeColor ?? "") == h, h =>
            {
                s.ChargeColor = h == "" ? null : h;
                s.Save();
                TestCharge();
            });
            charge.Children.Add(Divider());
            charge.Children.Add(new Border { Height = 8 });
            charge.Children.Add(ChipLine("Farbe", colorChips));
            Border ownCharge = null;
            ownCharge = SmallButton("Eigene Farbe …", () => ColorPicker.Show(ownCharge, s.ChargeColor ?? "#30D158", s, hex => { s.ChargeColor = hex; s.Save(); TestCharge(); string p = page; Later(() => ShowPage(p)); }));
            var ownRow = ButtonRow(ownCharge);
            ownRow.Margin = new Thickness(16, 0, 12, 8);
            charge.Children.Add(ownRow);
            charge.Children.Add(ChipLine("Verlauf", SchemeChips(() => s.ChargeScheme ?? "", v => { s.ChargeScheme = v; host.ApplyIslandRim(); TestCharge(); })));   // SetupFarben.cs
            charge.Children.Add(Divider());
            var fullSteps = new[] { 80, 90, 100 };
            FrameworkElement fullRow = null;
            charge.Children.Add(ToggleRow("„Akku voll“ melden", s.BatteryFullAlert, v =>
            {
                s.BatteryFullAlert = v; s.Save();
                if (fullRow != null) fullRow.Visibility = v ? Visibility.Visible : Visibility.Collapsed;
                if (v) host.ShowBatteryFullAlert(s.BatteryFullAt);
            }, out _));
            fullRow = new StackPanel { Children = { Divider(), SegmentRow("Melden bei", fullSteps.Select(x => x + " %").ToArray(),
                Math.Max(0, Array.IndexOf(fullSteps, s.BatteryFullAt) < 0 ? 2 : Array.IndexOf(fullSteps, s.BatteryFullAt)),
                i => { s.BatteryFullAt = fullSteps[i]; s.Save(); host.ShowBatteryFullAlert(fullSteps[i]); }) } };
            fullRow.Visibility = s.BatteryFullAlert ? Visibility.Visible : Visibility.Collapsed;
            charge.Children.Add(fullRow);
            charge.Children.Add(Divider());
            charge.Children.Add(ButtonRow(SmallButton("Lädt (78 %)", TestCharge),
                                          SmallButton("Akku voll", () => host.ShowBatteryFullAlert(s.BatteryFullAt)),
                                          SmallButton("Fast leer (12 %)", () => host.ShowChargingAlert(true, 12)),
                                          SmallButton("Akkubetrieb", () => host.ShowChargingAlert(false, 78)),
                                          SmallButton("Links oben", () => host.ShowChargingAlert(true, 78, "left")),
                                          SmallButton("Rechts oben", () => host.ShowChargingAlert(true, 78, "right"))));
            charge.Children.Add(Note("Erscheint beim Einstecken – in der Island oder als kleine Pille oben am Rand. Füllung: der Akku füllt sich bis zum aktuellen Stand. " +
                                     "Blitz: das Symbol springt auf. Lichtstreifen: ein Schimmer läuft durch die Füllung. „Akku voll“ kommt einmal pro Ladevorgang – 80 % schont den Akku."));
            SyncCharge();
            return charge;
        }

        string LaptopSummary(string k)
        {
            string m = s.IconMotion.TryGetValue(k, out var v) ? v : "normal";
            if (m == "off") return "Ruhig";
            string place = k == "batcrit" ? "" : host.LaptopPlace(k) switch { "left" => " · links oben", "right" => " · rechts oben", _ => "" };
            return (m == "slow" ? "Langsam" : m == "fast" ? "Schnell" : "Bewegt") + place;
        }

        /// <summary>Inhalt einer Laptop-Zeile: Animation, Ablauf, Tempo, Ort, Farbe und Beispiele.</summary>
        FrameworkElement LaptopBody(string k)
        {
            var fallback = IslandWindow.AnimEvents.FirstOrDefault(e => e.Key == k).Color;
            void Test() => host.TestEvent(k, fallback);
            var box = new StackPanel();
            FrameworkElement partsLine = null, speedLine = null;
            string Motion() => s.IconMotion.TryGetValue(k, out var m) ? m : "normal";
            void SyncLaptop()
            {
                var v = Motion() != "off" ? Visibility.Visible : Visibility.Collapsed;
                foreach (var el in new[] { partsLine, speedLine }) if (el != null) el.Visibility = v;
            }
            box.Children.Add(ToggleRow("Bewegtes Symbol", Motion() != "off", v =>
            {
                if (v) s.IconMotion.Remove(k); else s.IconMotion[k] = "off";
                s.Save(); SyncLaptop(); Test();
            }, out _));
            var defs = LaptopAnims.Parts(k);
            HashSet<string> Cur() => SplitSet(s.LaptopAnimParts.TryGetValue(k, out var p) ? p : LaptopAnims.DefaultParts(k));
            var parts = new ChipSet(defs, p => Cur().Contains(p), p =>
            {
                var set = Cur();
                if (!set.Remove(p)) set.Add(p);
                if (set.Count == 0) return;
                string joined = JoinSet(defs, set);
                if (joined == LaptopAnims.DefaultParts(k)) s.LaptopAnimParts.Remove(k); else s.LaptopAnimParts[k] = joined;
                s.Save(); Test();
            });
            partsLine = new StackPanel { Margin = new Thickness(0, 0, 0, 2), Children = { Divider(), new Border { Height = 8 }, ChipLine("Ablauf", parts) } };
            box.Children.Add(partsLine);
            var speeds = new[] { "slow", "normal", "fast" };
            speedLine = new StackPanel { Children = { Divider(), SegmentRow("Tempo", new[] { "Langsam", "Normal", "Schnell" },
                Math.Max(0, Array.IndexOf(speeds, Motion())),
                i => { if (speeds[i] == "normal") s.IconMotion.Remove(k); else s.IconMotion[k] = speeds[i]; s.Save(); Test(); }) } };
            box.Children.Add(speedLine);
            if (k != "batcrit")   // Warnung mit Countdown bleibt in der Island
            {
                var places = new[] { "island", "left", "right" };
                box.Children.Add(Divider());
                box.Children.Add(SegmentRow("Ort", new[] { "In der Island", "Links oben", "Rechts oben" },
                    Math.Max(0, Array.IndexOf(places, host.LaptopPlace(k))),
                    i => { if (i == 0) s.LaptopPlace.Remove(k); else s.LaptopPlace[k] = places[i]; s.Save(); Test(); }));
            }
            var colorDefs = new[] { ("", "Standard"), ("#FF453A", "Rot"), ("#FF9F0A", "Orange"), ("#FFD60A", "Gelb"), ("#30D158", "Grün"),
                                    ("#64D2FF", "Türkis"), ("#0A84FF", "Blau"), ("#BF5AF2", "Lila"), ("#F5F5F7", "Weiß") };
            string CurColor() => s.AnimColors != null && s.AnimColors.TryGetValue(k, out var h) ? h ?? "" : "";
            var colors = new ChipSet(colorDefs, h => CurColor().Equals(h, StringComparison.OrdinalIgnoreCase), h =>
            {
                s.AnimColors ??= new Dictionary<string, string>();
                if (h == "") s.AnimColors.Remove(k); else s.AnimColors[k] = h;
                s.Save(); Test();
            });
            box.Children.Add(Divider());
            box.Children.Add(new Border { Height = 8 });
            box.Children.Add(ChipLine("Farbe", colors));
            box.Children.Add(Divider());
            switch (k)
            {
                case "batcrit":
                    box.Children.Add(ButtonRow(SmallButton("Beispiel: 5 %", () => host.ShowBatteryCritical(true))));
                    break;
                case "powermode":
                    box.Children.Add(ButtonRow(SmallButton("Effizienz", () => host.ShowPowerModeAlert("efficiency", "balanced")),
                                               SmallButton("Ausbalanciert", () => host.ShowPowerModeAlert("balanced", "performance")),
                                               SmallButton("Beste Leistung", () => host.ShowPowerModeAlert("performance", "balanced")),
                                               SmallButton("Energiesparen an", () => host.ShowEnergySaverAlert(true)),
                                               SmallButton("Energiesparen aus", () => host.ShowEnergySaverAlert(false))));
                    break;
                case "monitor":
                    box.Children.Add(ButtonRow(SmallButton("Verbunden", () => host.ShowMonitorAlert(true)),
                                               SmallButton("Getrennt", () => host.ShowMonitorAlert(false, null, 1))));
                    break;
                default:
                    box.Children.Add(ButtonRow(SmallButton("Flugmodus an", () => host.ShowAirplaneAlert(true)),
                                               SmallButton("Flugmodus aus", () => host.ShowAirplaneAlert(false)),
                                               SmallButton("Bluetooth an", () => host.ShowBluetoothRadioAlert(true)),
                                               SmallButton("Bluetooth aus", () => host.ShowBluetoothRadioAlert(false))));
                    break;
            }
            box.Children.Add(Note(k switch
            {
                "batcrit" => "Pulsieren: der Akku blinkt. Zittern: alle zwei Sekunden ein kurzes Wackeln. Countdown: Zeit bis leer statt nur Prozent. Bleibt immer in der Island.",
                "powermode" => "Nadel schwingt: der Tacho zeigt vom alten zum neuen Modus. Abschnitt leuchtet: der neue Bereich glimmt auf. Blatt wächst: beim Energiesparen wächst ein Blatt.",
                "monitor" => "Hereinrutschen: der Bildschirm federt herein (beim Trennen fällt er hinaus). Aufleuchten: die Fläche blitzt kurz. Zittern beim Trennen: kurzes Wackeln.",
                _ => "Flugzeug fliegt: es steigt auf bzw. landet. Neigen: es richtet sich dabei auf. Funkwellen: Wellen um das Bluetooth-Symbol. Aufspringen: das Symbol federt auf."
            } + " App, Licht und Hüpfen stellst du unter „Ereignisse“ ein."));
            SyncLaptop();
            return box;
        }

        /// <summary>Inhalt der Zeile „Licht nach Akkustand“.</summary>
        FrameworkElement BatteryGlowBody()
        {
            var bat = new StackPanel();
            var lows = new[] { 10, 15, 20, 25, 30, 40 };
            var highs = new[] { 50, 60, 70, 80, 90 };
            FrameworkElement lowRow = null, highRow = null, testRow = null;
            void SyncBat()
            {
                var v = s.BatteryGlow ? Visibility.Visible : Visibility.Collapsed;
                foreach (var el in new[] { lowRow, highRow, testRow }) if (el != null) el.Visibility = v;
            }
            bat.Children.Add(ToggleRow("Licht beim Verbinden nach Akkustand färben", s.BatteryGlow, v => { s.BatteryGlow = v; s.Save(); SyncBat(); if (v) host.PreviewBatteryGlow(50); }, out _));
            lowRow = new StackPanel { Children = { Divider(), SegmentRow("Rot unter", lows.Select(x => x + " %").ToArray(),
                Math.Max(0, Array.IndexOf(lows, s.BatteryLow) < 0 ? 2 : Array.IndexOf(lows, s.BatteryLow)),
                i => { s.BatteryLow = lows[i]; if (s.BatteryHigh <= s.BatteryLow) s.BatteryHigh = highs.First(h => h > s.BatteryLow); s.Save(); host.PreviewBatteryGlow(Math.Max(1, lows[i] - 5)); }) } };
            highRow = new StackPanel { Children = { Divider(), SegmentRow("Grün ab", highs.Select(x => x + " %").ToArray(),
                Math.Max(0, Array.IndexOf(highs, s.BatteryHigh) < 0 ? 3 : Array.IndexOf(highs, s.BatteryHigh)),
                i => { s.BatteryHigh = highs[i]; s.Save(); host.PreviewBatteryGlow(highs[i]); }) } };
            testRow = new StackPanel { Children = { Divider(), ButtonRow(
                SmallButton("Wenig Akku", () => host.PreviewBatteryGlow(Math.Max(1, s.BatteryLow - 5))),
                SmallButton("Mittel", () => host.PreviewBatteryGlow((s.BatteryLow + s.BatteryHigh) / 2)),
                SmallButton("Voll", () => host.PreviewBatteryGlow(Math.Min(100, s.BatteryHigh + 5)))) } };
            bat.Children.Add(lowRow); bat.Children.Add(highRow); bat.Children.Add(testRow);
            bat.Children.Add(Note("Beim Verbinden eines Bluetooth-Geräts oder Controllers mit bekanntem Akku: rot unter dem ersten Wert, gelb dazwischen, grün ab dem zweiten. Geht vor der Gerätefarbe."));
            SyncBat();
            return bat;
        }

        /// <summary>Liste mit Farbpunkt pro App bzw. Gerät, dazu ein Feld zum selbst Eintragen.</summary>
        FrameworkElement NamedColorList(List<string> seen, Dictionary<string, string> map, string hint, string evt)
        {
            var list = new StackPanel();
            // eingetragene Farben auch dann zeigen, wenn der Name (noch) nicht in der Liste steht
            var names = seen.Concat(map.Keys).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();
            var fallback = host.EventColor(evt, evt == "device" ? Ui.Purple : Ui.Blue);
            foreach (var name in names)
            {
                var n = name;
                var custom = IslandWindow.NamedColor(map, n);
                var row = new Grid { MinHeight = 46, Margin = new Thickness(16, 0, 10, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var dot = new Border
                {
                    Width = 18, Height = 18, CornerRadius = new CornerRadius(9),
                    Background = Ui.Br(custom ?? fallback), BorderBrush = Ui.Br(Colors.White, (byte)(custom.HasValue ? 160 : 60)),
                    BorderThickness = new Thickness(1.5), Margin = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand, ToolTip = "Farbe ändern"
                };
                dot.MouseLeftButtonUp += (o, e) =>
                {
                    void Pick(string hex)
                    {
                        map.Keys.Where(k => string.Equals(k, n, StringComparison.OrdinalIgnoreCase)).ToList().ForEach(k => map.Remove(k));
                        if (hex != null) map[n] = hex;
                        s.Save();
                        if (hex != null && CatStyle.TryColor(hex, out var col)) host.Glow(col, host.GlowStyleFor(evt));
                        Later(() => ShowPage("anim"));
                    }
                    ColorPicker.Show((FrameworkElement)o, map.FirstOrDefault(p => string.Equals(p.Key, n, StringComparison.OrdinalIgnoreCase)).Value ?? ColorPicker.Hex(custom ?? fallback), s, Pick, () => Pick(null));
                };
                var label = Ui.HStack(0, dot, Ui.Text(n, 14, Ui.White, false),
                    Ui.Text(custom.HasValue ? "" : "  Standard", 12, Ui.Dim, false));
                label.VerticalAlignment = VerticalAlignment.Center;
                var test = Ui.RoundButton("", 12, () => host.Glow(IslandWindow.NamedColor(map, n) ?? fallback, host.GlowStyleFor(evt)), 30, FieldBrush, Ui.White);
                test.ToolTip = "Testen";
                test.VerticalAlignment = VerticalAlignment.Center;
                var del = Ui.RoundButton("", 11, () =>
                {
                    seen.RemoveAll(x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase));
                    map.Keys.Where(k => string.Equals(k, n, StringComparison.OrdinalIgnoreCase)).ToList().ForEach(k => map.Remove(k));
                    s.Save();
                    Later(() => ShowPage("anim"));
                }, 30, FieldBrush, Ui.Dim);
                del.ToolTip = "Aus der Liste entfernen";
                del.Margin = new Thickness(6, 0, 0, 0);
                del.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(test, 1); Grid.SetColumn(del, 2);
                row.Children.Add(label); row.Children.Add(test); row.Children.Add(del);
                list.Children.Add(row);
                list.Children.Add(Divider());
            }
            // selbst eintragen
            var box = Field("", 14, false);
            box.ToolTip = hint;
            var placeholder = Ui.Text(hint, 14, Ui.Dim, false);
            placeholder.IsHitTestVisible = false;
            placeholder.Margin = new Thickness(2, 0, 0, 0);
            box.TextChanged += (o, e) => placeholder.Visibility = box.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
            var boxGrid = new Grid();
            boxGrid.Children.Add(placeholder);
            boxGrid.Children.Add(box);
            void AddName()
            {
                var t = box.Text.Trim();
                if (t.Length == 0) return;
                if (!seen.Any(x => string.Equals(x, t, StringComparison.OrdinalIgnoreCase))) seen.Add(t);
                s.Save();
                Later(() => ShowPage("anim"));
            }
            box.KeyDown += (o, e) => { if (e.Key == Key.Enter) AddName(); };
            var add = new Grid { Margin = new Thickness(16, 8, 12, 8) };
            add.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            add.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var wrap = FieldWrap(new ContentControl { Content = boxGrid, Focusable = false });
            var btn = SmallButton("Hinzufügen", AddName);
            btn.Margin = new Thickness(8, 0, 0, 0);
            btn.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(btn, 1);
            add.Children.Add(wrap); add.Children.Add(btn);
            list.Children.Add(add);
            return list;
        }

        void MovePrio(int i, int dir)
        {
            var l = s.AlertPriority;
            int j = i + dir;
            if (l == null || j < 0 || j >= l.Count) return;
            (l[i], l[j]) = (l[j], l[i]);
            s.Save();
            Later(() => ShowPage("alerts"));
        }

        void SetAllAnim(string mode)
        {
            s.AnimModes ??= new Dictionary<string, string>();
            foreach (var (key, _, _) in IslandWindow.AnimEvents) s.AnimModes[key] = mode;
            s.Save();
            Later(() => ShowPage("anim"));
        }

        // =================================================================
        //  Wetter
        // =================================================================
        /// <summary>Seite der Island an- oder abschalten (neue Seiten kommen direkt hinter die Übersicht).</summary>
        void SetIslandPage(string key, bool on)
        {
            s.Pages ??= new List<string> { "dashboard" };
            if (on && !s.Pages.Contains(key))
            {
                int i = s.Pages.IndexOf("dashboard");
                s.Pages.Insert(i >= 0 ? i + 1 : 0, key);
            }
            else if (!on) s.Pages.Remove(key);
            s.Save();
            host.ApplySettings();
        }

        void BuildWeather(StackPanel root)
        {
            root.Children.Add(Header("In der Island"));
            var vis = new StackPanel();
            vis.Children.Add(ToggleRow("Eigene Seite „Wetter“", s.Pages?.Contains("weather") == true, v => SetIslandPage("weather", v), out _));
            vis.Children.Add(Divider());
            vis.Children.Add(ToggleRow("In der kleinen Ansicht neben der Uhr", s.WeatherEnabled, v => { s.WeatherEnabled = v; Apply(); }, out _));
            vis.Children.Add(Divider());
            vis.Children.Add(ToggleRow("Warnung vor Regen und Gewitter (bis 30 Minuten vorher)", s.RainAlert, v => { s.RainAlert = v; s.Save(); }, out _));
            vis.Children.Add(Divider());
            vis.Children.Add(ButtonRow(SmallButton("Vorschau: Regen", () => host.TestApi("/test?event=rain&min=10")), SmallButton("Vorschau: Gewitter", () => host.TestApi("/test?event=rain&min=20&thunder=1"))));
            root.Children.Add(Card(vis));
            root.Children.Add(Footer("Die Warnung fragt alle 15 Minuten bei Open-Meteo nach und kommt höchstens alle 2 Stunden, nicht wenn es schon regnet."));

            root.Children.Add(Header("Ort"));
            var g = new StackPanel();
            var city = Field(s.WeatherCity ?? "", 14, false);
            city.MaxLength = 60;
            g.Children.Add(PlainField("Stadt", city));
            g.Children.Add(Divider());
            g.Children.Add(ToggleRow("Ohne Stadt: Windows-Standort benutzen", s.WeatherUseLocation, v => { s.WeatherUseLocation = v; s.Save(); }, out _));
            g.Children.Add(Divider());
            var w = host.Weather;
            var status = StatusText(w.HasData ? $"{w.Place}: {WeatherService.Deg(w.Temp)}, {WeatherService.Text(w.Code)} (Stand {w.LastUpdate:HH:mm})"
                                              : string.IsNullOrEmpty(w.Error) ? "Noch nicht geladen." : w.Error);
            g.Children.Add(status);
            g.Children.Add(Divider());
            g.Children.Add(ButtonRow(FilledSmall("Übernehmen & laden", async () =>
            {
                s.WeatherCity = city.Text.Trim();
                s.Save();
                status.Text = "Lädt …";
                await w.RefreshAsync(true);
                status.Text = w.HasData && string.IsNullOrEmpty(w.Error)
                    ? $"{w.Place}: {WeatherService.Deg(w.Temp)}, {WeatherService.Text(w.Code)}"
                    : w.Error;
            })));
            root.Children.Add(Card(g));
            root.Children.Add(Footer("Stadt leer + Schalter an = Windows-Standort (Windows fragt einmal nach Erlaubnis). Das Wetter kommt kostenlos von Open-Meteo; " +
                                     "dafür wird nur der Ort (bzw. die ungefähren Koordinaten) übertragen. Aktualisiert sich alle 15 Minuten."));
        }

        void BuildPower(StackPanel root)
        {
            // ---------- Akku ----------
            root.Children.Add(Header("Akku"));
            var bat = new StackPanel();
            bat.Children.Add(ToggleRow("Eigene Seite „Akku“ (Zustand, Verlauf, Energiemodus)", s.Pages?.Contains("battery") == true, v => SetIslandPage("battery", v), out _));
            bat.Children.Add(Divider());
            bat.Children.Add(ToggleRow("Restzeit zeigen („noch 3:20 h“, „voll in 45 min“)", s.ShowBatteryTime, v => { s.ShowBatteryTime = v; Apply(); }, out _));
            bat.Children.Add(Divider());
            bat.Children.Add(ToggleRow("Warnung bei 5 % mit Countdown", s.BatteryCritical, v => { s.BatteryCritical = v; Apply(); if (v) host.ShowBatteryCritical(true); }, out _));
            root.Children.Add(Card(bat));
            var p = host.Power;
            string state = !host.HasBattery ? "Kein Akku gefunden – der PC läuft am Netz."
                : (p.Health is double h ? $"Zustand {h * 100:0} %" : "Zustand wird gelesen …")
                  + (p.CycleCount is int c ? $" · {c} Ladezyklen" : "")
                  + (p.FullMwh > 0 && p.DesignMwh > 0 ? $" · {p.FullMwh / 1000.0:0.0} von {p.DesignMwh / 1000.0:0.0} Wh" : "");
            root.Children.Add(Footer(state + ". Der Zustand kommt aus dem Akkubericht von Windows (powercfg) und wird alle 6 Stunden neu gelesen. " +
                                     "Der Verlauf der letzten 12 Stunden bleibt auch nach einem Neustart erhalten."));
            root.Children.Add(ButtonRow(SmallButton("Akku-Seite zeigen", host.ShowBattery),
                                        SmallButton("Beispiel: 5 %", () => host.ShowBatteryCritical(true)),
                                        SmallButton("Zustand neu lesen", async () => { await host.Power.RefreshReportAsync(true); Later(() => ShowPage("power")); })));

            // ---------- Energiemodus ----------
            root.Children.Add(Header("Energiemodus"));
            var pm = new StackPanel();
            pm.Children.Add(ToggleRow("Hinweis beim Wechsel des Energiemodus und beim Energiesparen", s.ShowPowerMode, v => { s.ShowPowerMode = v; Apply(); }, out _));
            string cur = PowerInfo.PowerMode();
            int sel = Math.Max(0, PowerInfo.Modes.ToList().FindIndex(m => m.Key == cur));
            pm.Children.Add(Divider());
            pm.Children.Add(SegmentRow("Jetzt", PowerInfo.Modes.Select(m => m.Name).ToArray(), sel, i => host.SetPowerMode(PowerInfo.Modes[i].Key)));
            root.Children.Add(Card(pm));
            root.Children.Add(Footer((cur == null ? "Windows meldet gerade keinen Energiemodus (eigener Energiesparplan) – Umschalten geht dann nicht. " : "") +
                                     "Umschalten geht auch auf der Akku-Seite der Island. Energiesparen schaltet Windows selbst ein (meist bei 20 %)."));
            root.Children.Add(ButtonRow(SmallButton("Beispiel: Beste Leistung", () => host.ShowPowerModeAlert("performance")),
                                        SmallButton("Beispiel: Energiesparen an", () => host.ShowEnergySaverAlert(true)),
                                        SmallButton("Energie-Einstellungen öffnen", () => IslandWindow.Open("ms-settings:powersleep"))));

            // ---------- Bildschirme ----------
            root.Children.Add(Header("Bildschirme"));
            var mon = new StackPanel();
            mon.Children.Add(ToggleRow("Hinweis beim Anschließen und Trennen", s.ShowMonitors, v => { s.ShowMonitors = v; Apply(); }, out _));
            mon.Children.Add(Divider());
            mon.Children.Add(ToggleRow("Island zieht auf den neuen Bildschirm mit", s.FollowNewMonitor, v => { s.FollowNewMonitor = v; Apply(); }, out _));
            root.Children.Add(Card(mon));
            root.Children.Add(Footer("Praktisch mit Dock: Steckst du einen externen Bildschirm an, wandert die Island dorthin. Ziehst du ihn ab, kommt sie zurück."));
            root.Children.Add(ButtonRow(SmallButton("Beispiel: verbunden", () => host.ShowMonitorAlert(true)),
                                        SmallButton("Beispiel: getrennt", () => host.ShowMonitorAlert(false, null, 1))));

            // ---------- Funk ----------
            root.Children.Add(Header("Flugmodus & Bluetooth"));
            var rad = new StackPanel();
            rad.Children.Add(ToggleRow("Kurzer Hinweis beim An- und Ausschalten", s.ShowRadios, v => { s.ShowRadios = v; Apply(); }, out _));
            root.Children.Add(Card(rad));
            root.Children.Add(Footer("Wie bei der Feststelltaste. Den Flugmodus erkennt die Island daran, dass WLAN und Bluetooth gleichzeitig ausgehen."));
            root.Children.Add(ButtonRow(SmallButton("Beispiel: Flugmodus an", () => host.ShowAirplaneAlert(true)),
                                        SmallButton("Beispiel: Bluetooth aus", () => host.ShowBluetoothRadioAlert(false))));
        }

        void BuildWorldClock(StackPanel root)
        {
            root.Children.Add(Header("In der Island"));
            var vis = new StackPanel();
            vis.Children.Add(ToggleRow("Eigene Seite „Weltuhr“", s.Pages?.Contains("worldclock") == true, v => SetIslandPage("worldclock", v), out _));
            root.Children.Add(Card(vis));
            root.Children.Add(Footer("Auch ohne eigene Seite: in der Übersicht auf die Uhr tippen."));

            root.Children.Add(Header("Städte"));
            var c = new StackPanel();
            var list = s.WorldClocks ??= WorldClockActivity.Defaults();
            for (int i = 0; i < list.Count; i++)
            {
                int at = i;
                var city = list[i];
                var row = new Grid { MinHeight = 48, Margin = new Thickness(16, 0, 12, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var z = WorldClockActivity.Zone(city.Zone);
                string now = z == null ? "Zeitzone unbekannt" : TimeZoneInfo.ConvertTime(DateTime.UtcNow, TimeZoneInfo.Utc, z).ToString("HH:mm") + " Uhr";
                var lbl = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                lbl.Children.Add(Ui.Text(city.Name, 13.5, Ui.White, false));
                lbl.Children.Add(Ui.Text((string.IsNullOrEmpty(city.Country) ? "" : city.Country + " · ") + now, 11.5, Ui.Dim, false));
                var btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                if (at > 0)
                {
                    var up = SmallButton("Nach oben", () =>
                    {
                        list.RemoveAt(at); list.Insert(at - 1, city);
                        s.Save();
                        Later(() => ShowPage("worldclock"));
                    });
                    up.Margin = new Thickness(0, 0, 6, 0);
                    btns.Children.Add(up);
                }
                btns.Children.Add(SmallButton("Entfernen", () =>
                {
                    list.RemoveAt(at);
                    s.Save();
                    Later(() => ShowPage("worldclock"));
                }, true));
                Grid.SetColumn(btns, 1);
                row.Children.Add(lbl);
                row.Children.Add(btns);
                c.Children.Add(row);
                c.Children.Add(Divider());
            }
            var box = Field("", 14, false);
            box.MaxLength = 60;
            c.Children.Add(PlainField("Stadt", box));
            c.Children.Add(Divider());
            var status = StatusText(list.Count >= WorldClockActivity.Max
                ? $"Höchstens {WorldClockActivity.Max} Städte – entferne erst eine."
                : "Stadt eintippen, z. B. „Los Angeles“ oder „Sydney“.");
            c.Children.Add(status);
            c.Children.Add(Divider());
            c.Children.Add(ButtonRow(
                FilledSmall("Hinzufügen", async () =>
                {
                    if (list.Count >= WorldClockActivity.Max) { status.Text = $"Höchstens {WorldClockActivity.Max} Städte – entferne erst eine."; return; }
                    status.Text = "Suche …";
                    WorldCity found = null;
                    try { found = await WorldClockActivity.FindAsync(box.Text); }
                    catch (Exception ex) { Program.Log(ex); status.Text = "Suche fehlgeschlagen – bist du online?"; return; }
                    if (found == null) { status.Text = "„" + box.Text.Trim() + "“ nicht gefunden."; return; }
                    if (list.Any(x => x.Name == found.Name && x.Zone == found.Zone)) { status.Text = found.Name + " ist schon dabei."; return; }
                    list.Add(found);
                    s.Save();
                    Later(() => { if (page == "worldclock") ShowPage("worldclock"); });
                }),
                SmallButton("Weltuhr zeigen", () => host.ShowWorldClock())));
            root.Children.Add(Card(c));
            root.Children.Add(Footer("Die Stadtsuche läuft kostenlos über Open-Meteo (wie beim Wetter) und liefert die Zeitzone gleich mit. " +
                                     "Sommer- und Winterzeit rechnet Windows automatisch. Bis zu " + WorldClockActivity.Max + " Städte."));
        }

        // =================================================================
        //  Claude Code
        // =================================================================
        void BuildClaude(StackPanel root)
        {
            root.Children.Add(Header("Anzeige"));
            var g = new StackPanel();
            g.Children.Add(ToggleRow("Claude in der Island zeigen", s.ClaudeEnabled, v => { s.ClaudeEnabled = v; Apply(); }, out _));
            g.Children.Add(Divider());
            bool installed = ClaudeTracker.HooksInstalled();
            var last = host.Claude.LastEvent;
            var status = StatusText(!installed ? "Noch nicht mit Claude Code verbunden."
                : last == default ? "Verbunden. Sobald Claude arbeitet, erscheint es oben in der Island."
                : "Verbunden – letztes Signal um " + last.ToString("HH:mm:ss") + ".");
            g.Children.Add(status);
            g.Children.Add(Divider());
            g.Children.Add(ButtonRow(
                FilledSmall(installed ? "Neu einrichten" : "Mit Claude Code verbinden", () =>
                {
                    var err = ClaudeTracker.InstallHooks();
                    status.Text = err == null ? "Verbunden ✓ – gilt ab der nächsten Nachricht an Claude." : "Fehler: " + err;
                }),
                SmallButton("Verbindung trennen", () =>
                {
                    var err = ClaudeTracker.RemoveHooks();
                    status.Text = err == null ? "Getrennt." : "Fehler: " + err;
                }, true)));
            root.Children.Add(Card(g));
            root.Children.Add(Footer("„Verbinden“ trägt in Claude Code (Datei .claude\\settings.json in deinem Benutzerordner) kleine Hooks ein. " +
                                     "Bei jedem Schritt schickt Claude damit eine Nachricht an die Island – nur auf deinem PC (localhost), nichts geht ins Internet. " +
                                     "Die Pille zeigt, was Claude gerade tut (z. B. „Bearbeitet Cats.cs“) und wie lange die Aufgabe schon läuft. " +
                                     "Antippen zeigt Details: Dauer des aktuellen Schritts, Anzahl der Aktionen und deine Nachricht. " +
                                     "Gelb = Claude wartet auf dich, grün = fertig."));
            root.Children.Add(Header("Nutzungs-Limits"));
            var lc = new StackPanel();
            lc.Children.Add(ToggleRow("Warnen bei 80 % und 95 %", s.ClaudeLimitWarn, v => { s.ClaudeLimitWarn = v; Apply(); }, out _));
            lc.Children.Add(Divider());
            lc.Children.Add(StatusText(ClaudeTracker.LimitsLine()
                ?? (ClaudeTracker.LimitsInstalled() ? "Eingerichtet – die Werte kommen mit der nächsten Antwort von Claude Code im Terminal. Die Claude-App selbst schickt keine Limits."
                    : ClaudeTracker.ForeignStatusLine() ? "Du hast schon eine eigene Statuszeile in Claude Code. Häng dort an: curl -s -m 1 --data-binary @- http://localhost:7843/claude-limits"
                    : "Die Statuszeile für die Limits fehlt noch – oben „Neu einrichten“ klicken.")));
            lc.Children.Add(Divider());
            lc.Children.Add(ButtonRow(SmallButton("In der Island zeigen", () => host.ShowClaudeLimits())));
            root.Children.Add(Card(lc));
            root.Children.Add(Footer("Die Limits (5 Stunden und Woche, nur mit Pro/Max-Abo) schickt Claude Code über seine Statuszeile – „Verbinden“ trägt sie mit ein, falls du noch keine eigene hast. " +
                                     "Sie stehen auch in den Details der Claude-Pille und auf der Kachel „Claude-Limits“. Mit der Kachel „Claude diktieren“ sprichst du deine Nachricht an Claude (Windows-Spracheingabe, Win+H)."));
            // ---------- Büro ----------
            root.Children.Add(Header("Büro"));
            var of = new StackPanel();
            of.Children.Add(ToggleRow("Eigene Seite „Büro“", s.Pages?.Contains("office") == true, v => SetIslandPage("office", v), out _));
            of.Children.Add(Divider());
            of.Children.Add(ToggleRow("Büro öffnen, wenn ein Agent eine Erlaubnis braucht", s.OfficeOnPermission, v => { s.OfficeOnPermission = v; Apply(); }, out _));
            of.Children.Add(Divider());
            of.Children.Add(ToggleRow("Gesprochenen Text gleich abschicken (Enter)", s.OfficeAutoSend, v => { s.OfficeAutoSend = v; Apply(); }, out _));
            of.Children.Add(Divider());
            of.Children.Add(ButtonRow(SmallButton("Büro zeigen", host.ShowOffice),
                                      SmallButton("Beispiel mit 4 Agenten", host.OfficeDemo),
                                      SmallButton("Spracherkennung (Windows)", () => IslandWindow.Open("ms-settings:privacy-speech"))));
            root.Children.Add(Card(of));
            root.Children.Add(Footer("Im Büro sitzt jede laufende Claude-Code-Sitzung an ihrem Schreibtisch und tippt. Braucht ein Agent deine Erlaubnis, steht er auf, " +
                                     "geht am Tisch vorbei nach vorne und meldet sich mit einer gelben Sprechblase – antippen holt sein Fenster nach vorn. Fertige Agenten lehnen sich mit einem Haken zurück. " +
                                     "Unten sprichst du mit dem gewählten Agenten: Mikro antippen, sprechen, Senden – der Text landet in seinem Fenster. " +
                                     "Dafür braucht Windows die Online-Spracherkennung (Datenschutz › Spracherkennung); ohne sie springt die Windows-Spracheingabe (Win+H) ein. " +
                                     "Welches Fenster zu welcher Sitzung gehört, verrät Windows nicht – die Island sucht den Projektnamen im Fenstertitel, sonst ein Claude-Fenster."));
        }

        // =================================================================
        //  Katzen
        // =================================================================
        void BuildCats(StackPanel root)
        {
            // Eigene Begleiter (Erweiterung) statt der Katzen – Katzen bleiben Standard
            root.Children.Add(Header("Begleiter"));
            var packs = Companions.Scan();
            var who = new StackPanel();
            void Choice(string key, string name, string desc)
            {
                if (who.Children.Count > 0) who.Children.Add(Divider());
                bool sel = (s.CompanionPack ?? "") == key;
                var row = new Grid { MinHeight = 46, Margin = new Thickness(16, 4, 12, 4), Background = Brushes.Transparent, Cursor = Cursors.Hand };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                texts.Children.Add(Ui.Text(name, 14.5, Ui.White, false));
                if (!string.IsNullOrEmpty(desc)) { var d = Ui.Text(desc, 12, Secondary, false); d.TextWrapping = TextWrapping.Wrap; texts.Children.Add(d); }
                var check = Ui.Glyph("", 14, BlueBrush);
                check.VerticalAlignment = VerticalAlignment.Center;
                check.Visibility = sel ? Visibility.Visible : Visibility.Collapsed;
                Grid.SetColumn(check, 1);
                row.Children.Add(texts);
                row.Children.Add(check);
                row.MouseEnter += (o, e) => row.Opacity = 0.75;
                row.MouseLeave += (o, e) => row.Opacity = 1;
                row.MouseLeftButtonUp += (o, e) => { s.CompanionPack = key; Changed(); Later(() => ShowPage("cats")); };
                who.Children.Add(row);
            }
            Choice("", "Katzen (Standard)", "Deine eigenen Katzen von unten");
            foreach (var p in packs)
                Choice(p.Key, p.Name, (p.Description ?? "") + (p.Description != null ? " · " : "") + string.Join(", ", p.Members.Take(4).Select(m => m.Name)));
            if (!string.IsNullOrEmpty(s.CompanionPack) && !packs.Any(p => p.Key == s.CompanionPack))
                Choice(s.CompanionPack, s.CompanionPack + " (nicht gefunden – es werden die Katzen gezeigt)", null);
            who.Children.Add(Divider());
            who.Children.Add(ButtonRow(
                SmallButton("Ordner öffnen", () => { System.IO.Directory.CreateDirectory(Companions.Folder); IslandWindow.Open(Companions.Folder); }),
                SmallButton("Beispiel anlegen (Wüste)", () => { Companions.WriteExample(); Later(() => ShowPage("cats")); }),
                SmallButton("Neu laden", () => ShowPage("cats")),
                SmallButton("Anleitung", () => IslandWindow.Open("https://github.com/SNIWI/DieGeileInsel/blob/main/docs/ERWEITERUNGEN.md#eigene-begleiter"))));
            root.Children.Add(Card(who));
            root.Children.Add(Footer("Eigene Wegbegleiter ersetzen die Katzen: Lege im Ordner „Erweiterungen\\Begleiter“ einen Unterordner mit Bildern an – " +
                                     "jedes Bild wird ein Begleiter. Mit einer „begleiter.json“ bekommen sie Namen und eigene Bilder fürs Sitzen, Schlafen, Laufen und Freuen " +
                                     "(siehe Beispiel). Sie hüpfen, laufen herum, schlafen ein und sitzen auf dem Kratzbaum wie die Katzen. Bilder schauen nach links."));

            root.Children.Add(Header("Anzeigen"));
            var show = new StackPanel();
            var modes = new[] { "expanded", "always", "off" };
            int mode = Math.Max(0, Array.IndexOf(modes, s.CatsMode));
            show.Children.Add(SegmentRow(string.IsNullOrEmpty(s.CompanionPack) ? "Katzen zeigen" : "Begleiter zeigen", new[] { "In der Island", "Daneben", "Aus" }, mode, i => { s.CatsMode = modes[i]; Changed(); }));
            show.Children.Add(Divider());
            show.Children.Add(ToggleRow("Bei „Daneben“: sichtbar bleiben, wenn die Island wegfährt", s.CatsStayVisible, v => { s.CatsStayVisible = v; Changed(); }, out _));
            root.Children.Add(Card(show));
            root.Children.Add(Footer("„In der Island“: Sobald du die Island groß machst, sitzen deine Katzen seitlich in der Island auf ihrem Kratzbaum. " +
                                     "„Daneben“: Sie sitzen immer rechts neben der Island."));

            root.Children.Add(Header("Verhalten"));
            var act = new StackPanel();
            act.Children.Add(ToggleRow("Im Schlaf zusammenrollen", s.CatsCurl, v => { s.CatsCurl = v; Changed(); }, out _));
            act.Children.Add(Divider());
            act.Children.Add(ToggleRow("Herumlaufen", s.CatsWalk, v => { s.CatsWalk = v; Changed(); }, out _));
            act.Children.Add(Divider());
            act.Children.Add(ToggleRow("Zur Musik mitwippen", s.CatsVibe, v => { s.CatsVibe = v; Changed(); }, out _));
            act.Children.Add(Divider());
            var moodNow = Ui.Text("", 12, Ui.Dim, false);
            void ShowMoodNow()
            {
                var now = DateTime.Now;
                var (_, why) = CatView.WeatherEnergy();
                string m = CatView.MoodFor("calm", now);
                moodNow.Text = s.CatsMoodAuto
                    ? "Gerade: " + CatView.TimeName(now) + (why != null ? ", " + why : "") + " → " + (m == "playful" ? "eher verspielt" : m == "sleepy" ? "eher verschlafen" : "ruhig")
                    : "Aus – jede Katze bleibt bei ihrem Charakter";
            }
            act.Children.Add(ToggleRow("Laune nach Tageszeit und Wetter", s.CatsMoodAuto, v => { s.CatsMoodAuto = v; Changed(); ShowMoodNow(); }, out _));
            ShowMoodNow();
            moodNow.Margin = new Thickness(16, 0, 16, 10);
            act.Children.Add(moodNow);
            root.Children.Add(Card(act));
            root.Children.Add(Footer("Eingerollt schlafen sie mit dem Schwanz um den Körper und strecken sich beim Aufwachen. " +
                                     "Beim Herumlaufen trippeln sie ab und zu hin und her (neben der Island oder unten am Kratzbaum) und wechseln am Kratzbaum die Plätze – verspielte öfter, verschlafene seltener. " +
                                     "Mit Laune nach Tageszeit und Wetter sind sie nachts und mittags verschlafen, nachmittags und bei Sonne verspielt, bei Regen, Gewitter oder Hitze eher müde."));

            if (!string.IsNullOrEmpty(s.CompanionPack) && packs.Any(p => p.Key == s.CompanionPack))
                root.Children.Add(Footer("Gerade zeigt die Island deine Begleiter. Die Katzen hier bleiben gespeichert – wähle oben „Katzen (Standard)“, um sie zurückzuholen."));
            root.Children.Add(Header("Deine Katzen"));
            catList = new StackPanel();
            root.Children.Add(Card(catList));
            root.Children.Add(Footer("Bis zu 4 Katzen. Sie blinzeln, wedeln mit dem Schwanz, schlafen ein, wenn nichts los ist, und schnurren, wenn du sie anklickst. " +
                                     "Mit einem Foto wird es deine eigene Katze."));
            BuildCatRows();
        }

        // =================================================================
        //  Kurzbefehle
        // =================================================================
        void BuildShortcuts(StackPanel root)
        {
            root.Children.Add(Header("Deine Kurzbefehle"));
            shortcutList = new StackPanel();
            root.Children.Add(Card(shortcutList));
            root.Children.Add(Footer($"Öffnen: Übersicht → Kurzbefehle oder Strg + Alt + K. Die ersten {Shortcuts.MaxShown} werden angezeigt. " +
                                     "Ziel kann ein Programm, ein Ordner, eine Datei oder eine Webseite (https://…) sein."));
            BuildShortcutRows();
        }

        // =================================================================
        //  Spotify
        // =================================================================
        void BuildSpotify(StackPanel root)
        {
            root.Children.Add(Header("Verbindung"));
            var sp = new StackPanel();
            sp.Children.Add(CopyRow("Redirect URI", SpotifyService.RedirectUri));
            sp.Children.Add(Divider());
            spotifyIdBox = Field(s.SpotifyClientId ?? "", 14, false);
            sp.Children.Add(PlainField("Client-ID", spotifyIdBox));
            sp.Children.Add(Divider());
            spotifyStatus = StatusText(host.Spotify.Connected && host.Spotify.Status == "Nicht verbunden" ? "Verbunden" : host.Spotify.Status);
            sp.Children.Add(spotifyStatus);
            sp.Children.Add(Divider());
            sp.Children.Add(ButtonRow(
                FilledSmall(host.Spotify.Connected ? "Neu verbinden" : "Verbinden", async () =>
                {
                    SaveSpotifyId();
                    if (await host.Spotify.LoginAsync()) Later(() => { if (page == "spotify") ShowPage("spotify"); });
                }),
                SmallButton("Developer Dashboard", () => IslandWindow.Open("https://developer.spotify.com/dashboard")),
                SmallButton("Abmelden", () => { host.Spotify.Logout(); Later(() => ShowPage("spotify")); }, true)));
            root.Children.Add(Card(sp));

            root.Children.Add(Header("Aussehen"));
            root.Children.Add(Card(ColorRow("Farbe des Players", SpotifyPalette, s.SpotifyColor ?? "#1ED760",
                v => { s.SpotifyColor = v; Apply(); Later(() => ShowPage("spotify")); })));
            root.Children.Add(Footer("Färbt Spul- und Lautstärkeregler, Herz, Zufall/Wiederholen und die Geräteliste im Spotify-Player."));

            root.Children.Add(Header("Einrichtung"));
            root.Children.Add(Footer(
                "Einmalig einrichten (ca. 2 Minuten):\n" +
                "1. „Developer Dashboard“ öffnen, mit deinem Spotify-Konto anmelden → „Create app“.\n" +
                "2. „App name“: z. B. Island. „App description“: z. B. Dynamic Island. „Website“: leer lassen.\n" +
                "3. „Redirect URIs“: oben bei „Redirect URI“ auf „Kopieren“ klicken, dort einfügen und auf „Add“ klicken. " +
                "Das ist keine Webseite – nur die Adresse, an die Spotify nach dem Anmelden zurück zur Island schickt.\n" +
                "4. Bei „Which API/SDKs are you planning to use?“ „Web API“ anhaken, Bedingungen bestätigen, „Save“.\n" +
                "5. In der neuen App auf „Settings“ → „Client ID“ kopieren, oben einfügen und „Verbinden“ klicken. Im Browser zustimmen.\n\n" +
                "Danach zeigt die Island den eingebauten Spotify-Player – auch wenn die Musik auf Handy oder Lautsprecher läuft. " +
                "Liken und Anzeigen gehen mit jedem Konto. Steuern (Play/Pause, Geräte, Playlists starten) erlaubt Spotify nur mit Premium. " +
                "Es wird kein Passwort gespeichert, nur eine Anmeldung auf diesem PC."));
        }

        static readonly string[] AccentPalette =
            { "#0A84FF", "#5E5CE6", "#BF5AF2", "#FF375F", "#FF453A", "#FF9F0A", "#FFD60A", "#30D158", "#63E6E2", "#40C8E0", "#8E8E93", "#F5F5F7" };
        static readonly string[] SpotifyPalette =
            { "#1ED760", "#30D158", "#63E6E2", "#0A84FF", "#5E5CE6", "#BF5AF2", "#FF375F", "#FF453A", "#FF9F0A", "#FFD60A", "#F5F5F7" };

        /// <summary>Zeile mit Titel und Auswahl-Kapseln darunter (bricht um).</summary>
        static FrameworkElement ChipRow(string label, string[] options, int selected, Action<int> pick)
        {
            var sp = new StackPanel { Margin = new Thickness(16, 12, 12, 6) };
            sp.Children.Add(Ui.Text(label, 14.5, Ui.White, false));
            var chips = Chips(options, selected, pick);
            ((FrameworkElement)chips).Margin = new Thickness(0, 8, 0, 0);
            sp.Children.Add(chips);
            return sp;
        }

        /// <summary>Zeile mit Titel und runden Farbfeldern darunter.</summary>
        FrameworkElement ColorRow(string label, string[] colors, string current, Action<string> pick)
        {
            var sp = new StackPanel { Margin = new Thickness(16, 12, 12, 6) };
            sp.Children.Add(Ui.Text(label, 14.5, Ui.White, false));
            var sw = Swatches(colors, current, false, pick);
            if (sw is WrapPanel wp) wp.Children.Add(CustomSwatch(current, !colors.Contains(current ?? "", StringComparer.OrdinalIgnoreCase), pick));   // Farbwaehler.cs
            ((FrameworkElement)sw).Margin = new Thickness(-4, 8, 0, 0);
            sp.Children.Add(sw);
            return sp;
        }

        // =================================================================
        //  Seiten & Widgets
        // =================================================================
        static readonly (string Key, string Name, string Glyph)[] BasePages =
        {
            ("player", "Player", "\uE8D6"), ("sound", "Ton", "\uE767"), ("brightness", "Helligkeit", "\uE706"),
            ("clipboard", "Zwischenablage", "\uE77F"), ("apps", "Apps", "\uE7C4"), ("shortcuts", "Kurzbefehle", "\uE8A9"),
            ("downloads", "Downloads", "\uE896"), ("bluetooth", "Bluetooth / AirPods", "\uE702"), ("ai", "Gemini", "\uE8BD"), ("weather", "Wetter", WeatherActivity.Glyph), ("calendar", "Kalender", "\uE787"), ("todo", "To Do", "\uE73A"), ("note", "Notiz", NoteActivity.Glyph), ("shelf", "Ablage", ShelfActivity.Glyph), ("worldclock", "Weltuhr", WorldClockActivity.Glyph), ("battery", "Akku", BatteryActivity.Glyph), ("office", "Büro (Claude-Agenten)", OfficeActivity.Glyph),
        };
        // dazu die Seiten der neuen Werkzeuge (Terminal, Spiegel, Teleprompter – Werkzeuge.cs)
        static readonly (string Key, string Name, string Glyph)[] PageCatalog = BasePages.Concat(IslandWindow.ToolPageList.Select(p => (p.key, p.name, p.glyph))).ToArray();

        (string name, string glyph) PageInfo(string key)
        {
            if (key == "dashboard") return ("Übersicht", "\uE80F");
            if (key.StartsWith("w:"))
            {
                var wp = s.WidgetPages.FirstOrDefault(p => "w:" + p.Id == key);
                return (wp?.Name ?? "Widgets", "\uF0E2");
            }
            foreach (var c in PageCatalog) if (c.Key == key) return (c.Name, c.Glyph);
            return (key, "\uE8A5");
        }

        void PagesChanged()
        {
            s.Save();
            host.ApplySettings();
            Later(() => ShowPage("pages"));
        }

        void BuildPages(StackPanel root)
        {
            s.Pages ??= new List<string> { "dashboard" };
            s.WidgetPages ??= new List<WidgetPageConfig>();

            root.Children.Add(Header("Deine Seiten"));
            var list = new StackPanel();
            for (int i = 0; i < s.Pages.Count; i++)
            {
                if (list.Children.Count > 0) list.Children.Add(Divider());
                list.Children.Add(PageRow(s.Pages[i], i));
            }
            root.Children.Add(Card(list));
            root.Children.Add(Footer("In der großen Island wischst du seitlich durch diese Seiten – in dieser Reihenfolge. Die Übersicht bleibt immer vorne. " +
                                     "Player und AirPods erscheinen nur, wenn etwas läuft bzw. verbunden ist; laufende Timer oder Anrufe kommen automatisch dazu."));

            root.Children.Add(Header("Seite hinzufügen"));
            var add = new WrapPanel { Margin = new Thickness(12, 12, 12, 6) };
            foreach (var c in PageCatalog)
            {
                var key = c.Key;
                if (s.Pages.Contains(key)) continue;
                add.Children.Add(Pill(c.Name, false, () => { s.Pages.Add(key); PagesChanged(); }));
            }
            add.Children.Add(Pill("+ Neue Widget-Seite", true, () =>
            {
                int n = 1;
                while (s.WidgetPages.Any(p => p.Id == n.ToString())) n++;
                var id = n.ToString();
                s.WidgetPages.Add(new WidgetPageConfig { Id = id, Name = "Widgets " + id, Widgets = new List<string> { "clock", "battery" } });
                s.Pages.Add("w:" + id);
                PagesChanged();
            }));
            root.Children.Add(Card(add));

            foreach (var wp in s.WidgetPages.ToList())
            {
                var page = wp;
                root.Children.Add(Header("Widget-Seite · " + page.Name));
                var c = new StackPanel();
                var nameBox = Field(page.Name, 14, false);
                nameBox.MaxLength = 24;
                nameBox.LostFocus += (o, e) =>
                {
                    var t = nameBox.Text.Trim();
                    if (t.Length == 0 || t == page.Name) return;
                    page.Name = t;
                    PagesChanged();
                };
                c.Children.Add(PlainField("Name", nameBox));
                c.Children.Add(Divider());

                var on = new WrapPanel { Margin = new Thickness(12, 12, 12, 6) };
                if (page.Widgets.Count == 0) on.Children.Add(new TextBlock { Text = "Noch keine Widgets", Foreground = Secondary, FontSize = 13, Margin = new Thickness(4, 4, 0, 10) });
                foreach (var key in page.Widgets.ToList())
                {
                    var info = Widgets.Get(key);
                    if (info == null) continue;
                    var k = key;
                    on.Children.Add(Pill(info.Name + "  ✕", true, () => { page.Widgets.Remove(k); PagesChanged(); }));
                }
                c.Children.Add(on);
                c.Children.Add(Divider());

                if (page.Widgets.Count < Widgets.MaxPerPage)
                {
                    var avail = new WrapPanel { Margin = new Thickness(12, 12, 12, 6) };
                    foreach (var info in Widgets.All)
                    {
                        if (page.Widgets.Contains(info.Key)) continue;
                        var k = info.Key;
                        avail.Children.Add(Pill("+ " + info.Name, false, () => { page.Widgets.Add(k); PagesChanged(); }));
                    }
                    c.Children.Add(avail);
                }
                else c.Children.Add(StatusText($"Die Seite ist voll ({Widgets.MaxPerPage} Widgets). Entferne eins, um ein anderes hinzuzufügen."));
                root.Children.Add(Card(c));
            }
            if (s.WidgetPages.Count > 0)
                root.Children.Add(Footer("Bis zu 4 Widgets pro Seite (2 × 2). Oben antippen = Widget entfernen, unten antippen = hinzufügen. " +
                                         "Musik, AirPods, Speicher, Zwischenablage und Katze reagieren auch aufs Antippen in der Island."));
        }

        FrameworkElement PageRow(string key, int index)
        {
            var (name, glyph) = PageInfo(key);
            var g = new Grid { MinHeight = 46, Margin = new Thickness(16, 0, 10, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var icon = Ui.Glyph(glyph, 15, BlueBrush);
            var t = Ui.Text(name, 14.5, Ui.White, false);
            t.Margin = new Thickness(12, 0, 8, 0);
            Grid.SetColumn(t, 1);
            g.Children.Add(icon);
            g.Children.Add(t);
            if (key == "dashboard")
            {
                var fixedT = Ui.Text("immer vorne", 12.5, Secondary, false);
                fixedT.VerticalAlignment = VerticalAlignment.Center;
                var fx = Ui.HStack(8, fixedT, LookButton(key));
                fx.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(fx, 2);
                g.Children.Add(fx);
                return WithLook(key, g);
            }
            var up = Ui.RoundButton("\uE70E", 12, () => Move(index, -1), 30, Brushes.Transparent, index > 1 ? Ui.White : Secondary);
            up.ToolTip = "Nach vorne";
            var down = Ui.RoundButton("\uE70D", 12, () => Move(index, 1), 30, Brushes.Transparent, index < s.Pages.Count - 1 ? Ui.White : Secondary);
            down.ToolTip = "Nach hinten";
            var del = Ui.RoundButton("\uE711", 12, () =>
            {
                s.Pages.RemoveAt(index);
                if (key.StartsWith("w:")) s.WidgetPages.RemoveAll(p => "w:" + p.Id == key);   // komplett entfernen
                PagesChanged();
            }, 30, Ui.Br(Ui.Red, 45), RedBrush);
            del.ToolTip = "Seite entfernen";
            var btns = Ui.HStack(4, LookButton(key), up, down, del);
            btns.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(btns, 2);
            g.Children.Add(btns);
            return WithLook(key, g);
        }

        // ---- eigene Schrift / eigener Stil pro Seite ----
        readonly HashSet<string> openLooks = new HashSet<string>();

        FrameworkElement LookButton(string key)
        {
            bool own = s.PageLooks != null && s.PageLooks.ContainsKey(key);
            var b = Ui.RoundButton("", 12.5, () => { if (!openLooks.Remove(key)) openLooks.Add(key); Later(() => ShowPage("pages")); }, 30,
                                   openLooks.Contains(key) ? Ui.Br(Colors.White, 30) : Brushes.Transparent, own ? BlueBrush : Ui.White);
            b.ToolTip = own ? "Eigene Schrift / eigener Stil (geändert)" : "Schrift und Stil dieser Seite";
            return b;
        }

        FrameworkElement WithLook(string key, FrameworkElement row)
        {
            if (!openLooks.Contains(key)) return row;
            s.PageLooks ??= new Dictionary<string, PageLook>();
            s.PageLooks.TryGetValue(key, out var l);
            var sp = new StackPanel();
            sp.Children.Add(row);
            var box = new StackPanel { Margin = new Thickness(24, 0, 0, 8) };
            int fi = l == null || l.Font <= 0 ? 0 : Nearest(PageFonts, l.Font) + 1;
            box.Children.Add(ChipRow("Schrift", new[] { "Wie alle" }.Concat(PageFontNames).ToArray(), fi, i => SetLook(key, i == 0 ? 0 : PageFonts[i - 1], null)));
            int si = l == null || string.IsNullOrEmpty(l.Style) ? 0 : l.Style == "full" ? 2 : 1;
            box.Children.Add(ChipRow("Stil", new[] { "Wie alle", "Aufgeräumt", "Ausführlich" }, si, i => SetLook(key, null, i == 0 ? "" : i == 1 ? "clean" : "full")));
            sp.Children.Add(box);
            return sp;
        }

        void SetLook(string key, double? font, string style)
        {
            s.PageLooks ??= new Dictionary<string, PageLook>();
            if (!s.PageLooks.TryGetValue(key, out var l)) s.PageLooks[key] = l = new PageLook();
            if (font != null) l.Font = font.Value;
            if (style != null) l.Style = style == "" ? null : style;
            if (l.Font <= 0 && string.IsNullOrEmpty(l.Style)) s.PageLooks.Remove(key);
            Apply();
            host.RefreshPage();
            Later(() => ShowPage("pages"));
        }

        void Move(int index, int dir)
        {
            int j = index + dir;
            if (j < 1 || j >= s.Pages.Count) return;   // die Übersicht (Platz 0) bleibt vorne
            (s.Pages[index], s.Pages[j]) = (s.Pages[j], s.Pages[index]);
            PagesChanged();
        }

        /// <summary>Kleine Kapsel zum Antippen (hinzufügen / entfernen).</summary>
        static FrameworkElement Pill(string text, bool filled, Action click)
        {
            var b = new Border
            {
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(12, 5, 12, 6),
                Margin = new Thickness(0, 0, 6, 6),
                Background = filled ? BlueBrush : FieldBrush,
                Cursor = Cursors.Hand,
                Child = Ui.Text(text, 12.5, Ui.White, false)
            };
            b.MouseEnter += (o, e) => b.Opacity = 0.8;
            b.MouseLeave += (o, e) => b.Opacity = 1;
            b.MouseLeftButtonUp += (o, e) => click();
            return b;
        }

        // =================================================================
        //  AirPods (fest eingebaut, früher „AirPods Companion“)
        // =================================================================
        void BuildAirPods(StackPanel root)
        {
            var eng = host.AirPods;
            // Standard: normale Kopfhörer (auch AirPods) – Akku und Wiedergabegerät über Bluetooth
            root.Children.Add(Header("Kopfhörer"));
            var hp = new StackPanel();
            var phones = host.StandardHeadphones;
            hp.Children.Add(StatusText(phones == null ? "Keine Kopfhörer verbunden."
                : phones.Name + " verbunden" + (phones.Battery.HasValue ? " · Akku " + phones.Battery + " %" : "")));
            hp.Children.Add(Divider());
            hp.Children.Add(ButtonRow(FilledSmall("Kopfhörer-Seite öffnen", () => host.ShowBluetooth())));
            root.Children.Add(Card(hp));
            root.Children.Add(Footer("Verbundene Kopfhörer erscheinen mit Akku in der Island. Beim Verbinden läuft die Animation von „Gerät verbunden“ " +
                                     "(Einstellungen → Animationen) in der Farbe, die du dem Gerät dort gibst."));

            root.Children.Add(Header("AirPods"));
            var c = new StackPanel();
            c.Children.Add(ToggleRow("AirPods-Funktionen (mit WPods)", s.AirPodsEnabled, v => { s.AirPodsEnabled = v; Apply(); Later(() => ShowPage("airpods")); }, out _));
            if (!s.AirPodsEnabled)
            {
                root.Children.Add(Card(c));
                root.Children.Add(Footer("Aus: AirPods zählen als normale Kopfhörer. An: eigene AirPods-Karte mit Akku von links, rechts und Case, " +
                                         "Ohrerkennung, automatisches Umschalten und – mit WPods – Geräuschkontrolle und Konversationserkennung."));
                return;
            }
            c.Children.Add(Divider());
            c.Children.Add(StatusText(AirPodsText()));
            c.Children.Add(Divider());
            c.Children.Add(ButtonRow(
                FilledSmall("Akku anzeigen", () => host.ShowAirPods()),
                SmallButton("Ton auf AirPods", async () => { if (eng != null) await eng.EnsureOutputAsync(); Later(() => { if (page == "airpods") ShowPage("airpods"); }); }),
                SmallButton("Debug-Log", () => new AirPodsDebugWindow(eng) { Owner = this }.Show())));
            root.Children.Add(Card(c));
            root.Children.Add(Footer("Startet automatisch mit der Island – ein eigenes Programm ist nicht mehr nötig. " +
                                     "Öffnest du das Case neben dem PC und verbinden sich die AirPods, zeigt die Island den Akku von links, rechts und Case. " +
                                     "Die AirPods müssen wie gewohnt in den Windows-Bluetooth-Einstellungen gekoppelt sein."));

            // Direkte Steuerung über den WPods-Dienst
            root.Children.Add(Header("Geräuschkontrolle & Konversation (über WPods)"));
            var w = new StackPanel();
            w.Children.Add(ToggleRow("Direkt mit den AirPods sprechen", s.AirPodsAap, v => { s.AirPodsAap = v; Apply(); Later(() => ShowPage("airpods")); }, out _));
            w.Children.Add(Divider());
            w.Children.Add(StatusText("Status: " + (eng?.Aap.StateText ?? "aus")));
            w.Children.Add(Divider());
            w.Children.Add(ButtonRow(
                FilledSmall("WPods herunterladen", () => IslandWindow.Open("https://github.com/FPNDev/wpods/releases/latest")),
                SmallButton("WPods-App schließen & übernehmen", () =>
                {
                    AapLink.CloseWPodsApp();
                    if (eng != null) { eng.Aap.Stop(); if (s.AirPodsEnabled && s.AirPodsAap) eng.Aap.Start(); }
                    Later(() => ShowPage("airpods"));
                }),
                SmallButton("Neu prüfen", () => Later(() => ShowPage("airpods")))));
            root.Children.Add(Card(w));
            root.Children.Add(Footer(
                "Damit schaltet die Island ANC, Transparenz, Adaptiv und Aus um, steuert die Konversationserkennung und zeigt den Akku auf 1 % genau. " +
                "Windows lässt normale Apps nicht an diesen AirPods-Kanal – das übernimmt der Dienst der freien App WPods (Open Source, GPL-3.0).\n\n" +
                "Einrichten: 1. Secure Boot im BIOS ausschalten (BitLocker-Schlüssel bereithalten). 2. WPods-Setup ausführen – es schaltet den Windows-Testmodus ein " +
                "und installiert Dienst und Treiber. 3. Neu starten. 4. In WPods einmal verbinden, danach im Tray-Menü von WPods „Start with Windows“ ausschalten: " +
                "Nur ein Programm kann den Kanal gleichzeitig nutzen, und das soll die Island sein (der WPods-Dienst läuft trotzdem).\n\n" +
                "Hinweis: Im Testmodus lädt Windows auch andere test-signierte Treiber, unten rechts steht „Testmodus“, und manche Spiele mit Anti-Cheat starten nicht. " +
                "Rückgängig: WPods deinstallieren und den Testmodus ausschalten lassen."));

            root.Children.Add(Header("Automatik"));
            var a = new StackPanel();
            a.Children.Add(ToggleRow("Pausieren beim Herausnehmen", s.AirPodsAutoPause, v => { s.AirPodsAutoPause = v; Apply(); }, out _));
            a.Children.Add(Divider());
            a.Children.Add(ToggleRow("Weiterspielen beim Einsetzen", s.AirPodsAutoResume, v => { s.AirPodsAutoResume = v; Apply(); }, out _));
            a.Children.Add(Divider());
            a.Children.Add(ToggleRow("Ton automatisch auf die AirPods legen", s.AirPodsAutoSwitch, v => { s.AirPodsAutoSwitch = v; Apply(); }, out _));
            a.Children.Add(Divider());
            a.Children.Add(ToggleRow("Auch für Anrufe (Teams, Discord)", s.AirPodsSwitchCommunications, v => { s.AirPodsSwitchCommunications = v; Apply(); }, out _));
            a.Children.Add(Divider());
            a.Children.Add(ToggleRow("Akku-Karte beim Öffnen des Case", s.AirPodsPopup, v => { s.AirPodsPopup = v; Apply(); }, out _));
            a.Children.Add(Divider());
            a.Children.Add(ToggleRow("Warnung bei schwachem Akku (20 % / 10 %)", s.AirPodsLowBattery, v => { s.AirPodsLowBattery = v; Apply(); }, out _));
            a.Children.Add(Divider());
            var ranges = new[] { -55, -65, -75 };
            int ri = s.AirPodsRssi >= -58 ? 0 : s.AirPodsRssi <= -70 ? 2 : 1;
            a.Children.Add(SegmentRow("Reichweite", new[] { "Nah", "Normal", "Weit" }, ri, i => { s.AirPodsRssi = ranges[i]; Apply(); }));
            a.Children.Add(Divider());
            var nameBox = Field(s.AirPodsNameFilter ?? "AirPods", 14, false);
            nameBox.LostFocus += (o, e) =>
            {
                var t = nameBox.Text.Trim();
                s.AirPodsNameFilter = t.Length == 0 ? "AirPods" : t;
                Apply();
            };
            a.Children.Add(PlainField("Name in Windows", nameBox));
            root.Children.Add(Card(a));
            root.Children.Add(Footer(
                "„Reichweite“: „Nah“ nimmt nur AirPods direkt am PC – wichtig, wenn andere AirPods in der Nähe sind. " +
                "„Name in Windows“: Teil des Namens, unter dem deine AirPods als Audiogerät heißen (z. B. wenn du sie umbenannt hast).\n\n" +
                "Pausieren passiert erst, wenn ein AirPod 1,5 Sekunden lang sicher draußen ist, und nur, wenn der Ton gerade über die AirPods läuft. " +
                "Pakete von fremden AirPods (anderer Akkustand) werden ignoriert." +
                (eng != null && eng.Aap.Connected ? "" :
                "\n\nOhne WPods-Verbindung (siehe oben) gehen Geräuschkontrolle, Konversationserkennung und genaue Prozente nicht – dann nur 10er-Schritte.")));
        }

        string AirPodsText()
        {
            var eng = host.AirPods;
            if (eng == null || !s.AirPodsEnabled || !eng.Running) return "Status: aus";
            var st = eng.Current;
            static string P(PodInfo p) => (p.Battery.HasValue ? p.Battery + " %" : "–") + (p.Charging ? " ⚡" : "") + (p.InEar ? " (Ohr)" : "");
            string a = st == null
                ? "Status: nicht in Reichweite – öffne das Case neben dem PC"
                : $"{st.Model}: L {P(st.Left)} · R {P(st.Right)}" + (st.CaseBattery.HasValue ? $" · Case {st.CaseBattery} %" : "");
            return a + " · Ton: " + (eng.EndpointName ?? "nicht verbunden");
        }

        void SaveSpotifyId()
        {
            if (spotifyIdBox == null) return;
            var id = spotifyIdBox.Text.Trim();
            if (id != (s.SpotifyClientId ?? ""))
            {
                s.SpotifyClientId = id;
                s.SpotifyAccessToken = "";
                s.SpotifyRefreshToken = "";
            }
            s.Save();
        }

        void OnSpotifyStatus()
        {
            if (spotifyStatus != null) spotifyStatus.Text = host.Spotify.Status;
        }

        // =================================================================
        //  Discord
        // =================================================================
        void BuildDiscord(StackPanel root)
        {
            root.Children.Add(Header("Verbindung"));
            var dc = new StackPanel();
            dc.Children.Add(ToggleRow("Mit Discord verbinden", s.DiscordEnabled, v =>
            {
                SaveDiscordFields();
                s.DiscordEnabled = v;
                s.Save();
                if (v) host.Discord.Restart();
                else host.Discord.Stop();
            }, out discordSwitch));
            dc.Children.Add(Divider());
            dc.Children.Add(CopyRow("Redirect", DiscordService.RedirectUri));
            dc.Children.Add(Divider());
            clientIdBox = Field(s.DiscordClientId ?? "", 14, false);
            dc.Children.Add(PlainField("Client-ID", clientIdBox));
            dc.Children.Add(Divider());
            secretBox = new PasswordBox
            {
                Password = s.DiscordClientSecret ?? "",
                FontSize = 14,
                Foreground = Ui.White,
                Background = Brushes.Transparent,
                CaretBrush = Ui.White,
                SelectionBrush = BlueBrush,
                BorderThickness = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center
            };
            dc.Children.Add(PlainField("Secret", secretBox));
            dc.Children.Add(Divider());
            discordStatus = StatusText(host.Discord.Status);
            dc.Children.Add(discordStatus);
            dc.Children.Add(Divider());
            dc.Children.Add(ButtonRow(
                FilledSmall("Verbinden", () =>
                {
                    SaveDiscordFields();
                    s.DiscordEnabled = true;
                    s.Save();
                    discordSwitch?.Set(true);
                    host.Discord.Restart();
                }),
                SmallButton("Developer Portal", () => IslandWindow.Open("https://discord.com/developers/applications")),
                SmallButton("Status kopieren", () => { try { Clipboard.SetText(host.Discord.Status ?? ""); } catch { } }),
                SmallButton("Abmelden", () =>
                {
                    s.DiscordAccessToken = "";
                    s.DiscordRefreshToken = "";
                    s.DiscordEnabled = false;
                    s.Save();
                    discordSwitch?.Set(false);
                    host.Discord.Stop();
                }, true)));
            root.Children.Add(Card(dc));
            root.Children.Add(Footer(
                "Einmalig einrichten (ca. 2 Minuten):\n" +
                "1. „Developer Portal“ öffnen → „New Application“ (Name z. B. „Island“).\n" +
                "2. Links „OAuth2“ → „Add Redirect“ → oben bei „Redirect“ auf „Kopieren“ klicken, einfügen, „Save Changes“.\n" +
                "3. „Client ID“ kopieren und oben einfügen. „Reset Secret“ → Secret kopieren und einfügen.\n" +
                "4. Discord muss laufen. „Verbinden“ klicken – in Discord erscheint ein Fenster „Autorisieren“, dort bestätigen.\n" +
                "Klappt es nicht, steht der Grund oben im Status. Mit „Status kopieren“ kannst du ihn mir schicken.\n\n" +
                "Danach siehst du neue Nachrichten, und in Sprachkanälen und Anrufen zeigt die Island wie das Discord-Overlay, wer spricht. " +
                "Secret und Anmeldung werden nur auf diesem PC gespeichert."));
        }

        void BuildTeams(StackPanel root)
        {
            root.Children.Add(Header("Verbindung"));
            var tc = new StackPanel();
            tc.Children.Add(ToggleRow("Mit Teams verbinden", s.TeamsEnabled, v =>
            {
                s.TeamsEnabled = v;
                s.Save();
                if (v) host.Teams.Restart();
                else host.Teams.Stop();
            }, out var teamsSwitch));
            tc.Children.Add(Divider());
            teamsStatus = StatusText(host.Teams.Status);
            tc.Children.Add(teamsStatus);
            tc.Children.Add(Divider());
            tc.Children.Add(ButtonRow(
                FilledSmall("Koppeln", () =>
                {
                    if (!s.TeamsEnabled)
                    {
                        s.TeamsEnabled = true;
                        s.Save();
                        teamsSwitch?.Set(true);
                        host.Teams.Restart();
                    }
                    host.Teams.Pair();
                }),
                SmallButton("Kopplung aufheben", () => host.Teams.Unpair(), true)));
            root.Children.Add(Card(tc));
            root.Children.Add(Footer(
                "Einmalig einrichten:\n" +
                "1. In Teams: Einstellungen → Datenschutz → „Drittanbieter-App-API“ → „API verwalten“ → „API aktivieren“.\n" +
                "2. Oben „Mit Teams verbinden“ einschalten.\n" +
                "3. Einer Besprechung beitreten und hier auf „Koppeln“ klicken – in Teams auf „Zulassen“ tippen.\n\n" +
                "Danach erscheint die Teams-Seite nur, solange du in einer Besprechung bist: Mikro, Kamera, Hand heben, Chat, Weichzeichnen, " +
                "Reaktionen und Verlassen. Strg + Alt + M schaltet in Besprechungen das Teams-Mikro. Teams-Teilnehmer gibt die Schnittstelle nicht heraus."));
        }

        // =================================================================
        //  Tastenkürzel
        // =================================================================
        // =================================================================
        //  Microsoft To Do (+ Apple-Erinnerungen)
        // =================================================================
        TextBlock todoStatus;
        bool todoWasConnected;

        void OnTodoStatus(string t)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (todoStatus != null) todoStatus.Text = t;
                // nach erfolgreicher Anmeldung die Seite mit den Listen neu zeigen
                if (page == "todo" && host.Todo.Connected && !todoWasConnected && host.Todo.Lists.Count > 0) ShowPage("todo");
            }));
        }

        // =================================================================
        //  Erweiterungen
        // =================================================================
        void BuildExtensions(StackPanel root)
        {
            var list = Extensions.Scan();
            root.Children.Add(Header("Im Ordner „Erweiterungen“"));
            var c = new StackPanel();
            if (list.Count == 0)
                c.Children.Add(StatusText("Noch keine Erweiterungen. Lege ein Skript in den Ordner oder probier das Beispiel aus."));
            foreach (var e in list)
            {
                var ext = e;
                if (c.Children.Count > 0) c.Children.Add(Divider());
                bool on = s.Extensions.Contains(ext.Key);
                string state = on ? (Extensions.IsRunning(ext.Key) ? " · läuft" : " · beendet, siehe " + ext.Name + ".log") : "";
                c.Children.Add(ToggleRow(ext.Name + state, on, v =>
                {
                    s.Extensions.Remove(ext.Key);
                    if (v) { s.Extensions.Add(ext.Key); Extensions.Start(ext); }
                    else Extensions.Stop(ext.Key);
                    s.Save();
                    Later(() => ShowPage("extensions"));
                }, out _));
                if (!string.IsNullOrEmpty(ext.Description))
                {
                    var d = StatusText(ext.Description);
                    d.Margin = new Thickness(0, -6, 60, 8);
                    c.Children.Add(d);
                }
            }
            c.Children.Add(Divider());
            c.Children.Add(ButtonRow(
                SmallButton("Ordner öffnen", () => { System.IO.Directory.CreateDirectory(Extensions.Folder); IslandWindow.Open(Extensions.Folder); }),
                SmallButton("Beispiel anlegen", () => { Extensions.WriteExample(); Later(() => ShowPage("extensions")); }),
                SmallButton("Neu laden", () => ShowPage("extensions")),
                SmallButton("Anleitung", () => IslandWindow.Open("https://github.com/SNIWI/DieGeileInsel/blob/main/docs/ERWEITERUNGEN.md"))));
            root.Children.Add(Card(c));
            root.Children.Add(Footer("Eine Erweiterung ist ein Skript oder Programm (" +
#if LINUX
                                     ".sh, .py, .js oder ausführbare Datei" +
#else
                                     ".ps1, .py, .js, .bat, .cmd oder .exe" +
#endif
                                     "), das mit der Island startet und sie über die lokale API steuert: " +
                                     "/show zeigt eine Pille (Titel, Symbol oder Bild, Farbe, Fortschritt, bis zu drei Knöpfe), /hide entfernt sie, " +
                                     "/state liefert Musik und offene Seite als JSON, /events meldet Antippen, Knöpfe und Songwechsel. " +
                                     "Neue Erweiterungen laufen erst, wenn du sie hier einschaltest. Ausgaben stehen in „Name.log“ im selben Ordner."));
            root.Children.Add(Header("Lokale API"));
            var a = new StackPanel();
            a.Children.Add(InfoRow("Adresse", host.ApiRunning ? $"http://localhost:{LocalApi.Port}" : "nicht erreichbar (Port belegt?)"));
            a.Children.Add(Divider());
            a.Children.Add(ButtonRow(SmallButton("Testpille zeigen", () => host.ApiTest())));
            root.Children.Add(Card(a));
        }

        void BuildObsidian(StackPanel root)
        {
            var vaults = Obsidian.FindVaults();
            root.Children.Add(Header("Ablegen in Obsidian"));
            var c = new StackPanel();
            c.Children.Add(ToggleRow("Auf die Island ziehen = in Obsidian speichern", s.ObsidianEnabled, v => { s.ObsidianEnabled = v; Apply(); }, out _));
            c.Children.Add(Divider());
            // Vault: aus Obsidians Liste oder selbst gewählt
            var names = new System.Collections.Generic.List<string> { "Zuletzt geöffneter" };
            names.AddRange(vaults.Select(v => v.Name));
            bool custom = !string.IsNullOrWhiteSpace(s.ObsidianVault) && !vaults.Any(v => string.Equals(v.Path, s.ObsidianVault, StringComparison.OrdinalIgnoreCase));
            if (custom) names.Add(System.IO.Path.GetFileName(s.ObsidianVault.TrimEnd('\\', '/')));
            int sel = string.IsNullOrWhiteSpace(s.ObsidianVault) ? 0
                : custom ? names.Count - 1
                : 1 + vaults.FindIndex(v => string.Equals(v.Path, s.ObsidianVault, StringComparison.OrdinalIgnoreCase));
            c.Children.Add(ChipRow("Vault", names.ToArray(), sel, i =>
            {
                s.ObsidianVault = i == 0 ? "" : i - 1 < vaults.Count ? vaults[i - 1].Path : s.ObsidianVault;
                Apply();
                Later(() => ShowPage("obsidian"));
            }));
            c.Children.Add(Divider());
            var tgt = new[] { "folder", "daily", "note" };
            c.Children.Add(SegmentRow("Ziel", new[] { "Inbox-Ordner", "Tagesnotiz", "Feste Notiz" }, Math.Max(0, Array.IndexOf(tgt, s.ObsidianTarget)),
                i => { s.ObsidianTarget = tgt[i]; Apply(); Later(() => ShowPage("obsidian")); }));
            if (s.ObsidianTarget == "folder")
            {
                c.Children.Add(Divider());
                string vpf = Obsidian.VaultPath(s);
                var fb = Field(string.IsNullOrWhiteSpace(s.ObsidianFolder) && vpf != null ? Obsidian.InboxFolder(s, vpf) : s.ObsidianFolder ?? "", 14, false);
                fb.TextChanged += (o, e) => { s.ObsidianFolder = fb.Text.Trim(); s.Save(); };
                c.Children.Add(PlainField("Ordner (Text wird je eine neue Notiz, Dateien landen direkt hier)", fb));
            }
            if (s.ObsidianTarget == "note")
            {
                c.Children.Add(Divider());
                var nb = Field(s.ObsidianNote ?? "Eingang", 14, false);
                nb.TextChanged += (o, e) => { s.ObsidianNote = nb.Text.Trim(); s.Save(); };
                c.Children.Add(PlainField("Notiz (z. B. Eingang oder Ordner/Ideen)", nb));
            }
            c.Children.Add(Divider());
            c.Children.Add(ToggleRow("Uhrzeit vor jeden Eintrag", s.ObsidianTime, v => { s.ObsidianTime = v; Apply(); }, out _));
            c.Children.Add(Divider());
            string vp = Obsidian.VaultPath(s);
            c.Children.Add(StatusText(vp == null
                ? "Kein Vault gefunden – Obsidian einmal öffnen oder unten einen Ordner wählen."
                : "Landet in: " + System.IO.Path.GetFileName(vp.TrimEnd('\\', '/')) + " / " + Obsidian.NoteRelPath(s, vp)));
            c.Children.Add(Divider());
            c.Children.Add(ButtonRow(
                SmallButton("Ordner wählen …", () =>
                {
                    var dlg = new Microsoft.Win32.OpenFolderDialog { Title = "Obsidian-Vault wählen" };
                    if (dlg.ShowDialog(this) == true) { s.ObsidianVault = dlg.FolderName; Apply(); Later(() => ShowPage("obsidian")); }
                }),
                SmallButton("Notiz öffnen", () => Obsidian.OpenNote(s))));
            root.Children.Add(Card(c));
            root.Children.Add(Footer("Zieh markierten Text, einen Link, ein Bild oder eine Datei auf die Island. Text und Links werden als Punkt an die Notiz angehängt, " +
                                     "Dateien in den Anhang-Ordner deines Vaults kopiert und verlinkt (Bilder, PDFs und Audio direkt eingebettet). " +
                                     "Ist die KI-Drop-Zone an, erscheint dort zusätzlich die Karte „In Obsidian“. Die Tagesnotiz nutzt Ordner und Datumsformat aus Obsidian."));
        }

        void BuildTodo(StackPanel root)
        {
            var todo = host.Todo;
            todoWasConnected = todo.Connected && todo.Lists.Count > 0;

            root.Children.Add(Header("Verbindung"));
            var c = new StackPanel();
            var idBox = Field(s.TodoClientId ?? "", 14, false);
            idBox.TextChanged += (o, e) => { s.TodoClientId = idBox.Text.Trim(); s.Save(); };
            c.Children.Add(PlainField("Client-ID", idBox));
            c.Children.Add(Divider());
            var code = Ui.Text("", 26, Ui.White, true, true);
            code.Margin = new Thickness(16, 10, 16, 0);
            code.Visibility = Visibility.Collapsed;
            c.Children.Add(code);
            todoStatus = StatusText(todo.Connected && todo.Status == "Nicht verbunden" ? "Verbunden" : todo.Status);
            c.Children.Add(todoStatus);
            c.Children.Add(Divider());
            c.Children.Add(ButtonRow(
                FilledSmall(todo.Connected ? "Neu anmelden" : "Anmelden", async () =>
                {
                    s.TodoClientId = idBox.Text.Trim();
                    s.Save();
                    try
                    {
                        var dc = await todo.BeginLoginAsync();
                        code.Text = dc.UserCode;
                        code.Visibility = Visibility.Visible;
                        try { Clipboard.SetText(dc.UserCode); } catch { }
                        todoStatus.Text = "Code kopiert – im Browser einfügen und mit deinem Microsoft-Konto anmelden. Warte …";
                        IslandWindow.Open(dc.Url);
                    }
                    catch (Exception ex) { todoStatus.Text = ex.Message; }
                }),
                SmallButton("App registrieren", () => IslandWindow.Open("https://entra.microsoft.com/#view/Microsoft_AAD_RegisteredApps/ApplicationsListBlade")),
                SmallButton("Abmelden", () => { todo.Logout(); Later(() => ShowPage("todo")); }, true)));
            root.Children.Add(Card(c));
            root.Children.Add(Footer(
                "Einmalig einrichten (ca. 3 Minuten):\n" +
                "1. „App registrieren“ → „Neue Registrierung“ → Name z. B. Dynamic Island → Kontotypen: „Konten in einem beliebigen Organisationsverzeichnis und persönliche Microsoft-Konten“ → Registrieren.\n" +
                "2. Die „Anwendungs-ID (Client-ID)“ kopieren und oben eintragen.\n" +
                "3. Links „Authentifizierung“ → ganz unten „Öffentliche Clientflows zulassen“ auf Ja → Speichern.\n" +
                "4. „Anmelden“ klicken, den Code im Browser einfügen, mit deinem Microsoft-Konto anmelden und zustimmen."));

            if (todo.Connected && todo.Lists.Count > 0)
            {
                root.Children.Add(Header("Anzeigen"));
                var l = new StackPanel();
                var lists = todo.Lists;
                int li = Math.Max(0, lists.FindIndex(x => x.Id == todo.MainList?.Id));
                l.Children.Add(ChipRow("Liste (neue Aufgaben landen hier)", lists.Select(x => x.Name).ToArray(), li,
                    i => { s.TodoListId = lists[i].Id; Apply(); _ = todo.RefreshAsync(); }));
                l.Children.Add(Divider());
                l.Children.Add(ToggleRow("Aufgaben aus allen Listen zeigen", s.TodoShowAll, v => { s.TodoShowAll = v; Apply(); _ = todo.RefreshAsync(); }, out _));
                root.Children.Add(Card(l));
            }

            root.Children.Add(Header("Erinnerungen"));
            var r = new StackPanel();
            r.Children.Add(ToggleRow("Erinnerungen in der Island zeigen", s.TodoReminders, v => { s.TodoReminders = v; Apply(); }, out _));
            r.Children.Add(Divider());
            r.Children.Add(ToggleRow("Erinnerungen laut ansagen", s.TodoSpeak, v => { s.TodoSpeak = v; Apply(); }, out _));
            r.Children.Add(Divider());
            r.Children.Add(InfoRow("Neue Aufgabe von überall", "Strg + Alt + N"));
            root.Children.Add(Card(r));

            root.Children.Add(Header("Apple Erinnerungen & Notizen"));
            root.Children.Add(Card(StatusText(
                "Apple bietet für Erinnerungen und Notizen keine Schnittstelle für Windows. Der einfachste Weg:\n\n" +
                "Erinnerungen: Auf dem iPhone unter Einstellungen → Apps → Erinnerungen → Accounts dein Outlook-/Microsoft-Konto hinzufügen " +
                "und „Erinnerungen“ einschalten. Listen in diesem Konto sind dieselben wie in Microsoft To Do – was du am iPhone anlegst, " +
                "zeigt und meldet die Island automatisch.\n\n" +
                "Notizen: Apple Notizen gibt es unter Windows nur im Browser (icloud.com/notes).")));
            root.Children.Add(ButtonRow(SmallButton("iCloud Notizen öffnen", () => IslandWindow.Open("https://www.icloud.com/notes"))));
        }

        // =================================================================
        //  Kalender
        // =================================================================
        static readonly int[] RemindOptions = { 0, 5, 10, 15, 30 };

        void BuildCalendar(StackPanel root)
        {
            var cal = host.Calendar;
            root.Children.Add(Header("Deine Kalender"));
            var c = new StackPanel();
            var urls = cal.Urls;
            for (int i = 0; i < urls.Count; i++)
            {
                int at = i;
                string shown;
                try { var u = new Uri(CalendarService.Normalize(urls[i])); shown = u.Host + (u.AbsolutePath.Length > 24 ? u.AbsolutePath.Substring(0, 24) + "…" : u.AbsolutePath); }
                catch { shown = urls[i].Length > 40 ? urls[i].Substring(0, 40) + "…" : urls[i]; }
                var row = new Grid { MinHeight = 44, Margin = new Thickness(16, 0, 12, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var lbl = Ui.Text(shown, 13.5, Ui.White, false);
                lbl.TextTrimming = TextTrimming.CharacterEllipsis;
                var del = SmallButton("Entfernen", () =>
                {
                    var l = cal.Urls;
                    l.RemoveAt(at);
                    cal.Urls = l;
                    s.Save();
                    _ = cal.RefreshAsync();
                    Later(() => ShowPage("calendar"));
                }, true);
                del.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(del, 1);
                row.Children.Add(lbl);
                row.Children.Add(del);
                c.Children.Add(row);
                c.Children.Add(Divider());
            }
            var box = Field("", 14, false);
            c.Children.Add(PlainField("iCal-Adresse", box));
            c.Children.Add(Divider());
            var status = StatusText(cal.Status);
            c.Children.Add(status);
            c.Children.Add(Divider());
            c.Children.Add(ButtonRow(
                FilledSmall("Hinzufügen", async () =>
                {
                    var u = CalendarService.Normalize(box.Text);
                    if (!Uri.TryCreate(u, UriKind.Absolute, out var uri) || (uri.Scheme != "https" && uri.Scheme != "http"))
                    {
                        status.Text = "Bitte die vollständige iCal-Adresse einfügen (beginnt mit https:// oder webcal://).";
                        return;
                    }
                    var l = cal.Urls;
                    if (!l.Contains(u)) l.Add(u);
                    cal.Urls = l;
                    s.Save();
                    status.Text = "Lade …";
                    await cal.RefreshAsync();
                    Later(() => { if (page == "calendar") ShowPage("calendar"); });
                }),
                SmallButton("Jetzt aktualisieren", async () => { status.Text = "Lade …"; await cal.RefreshAsync(); status.Text = cal.Status; }),
                SmallButton("Termine zeigen", () => host.ShowCalendar())));
            root.Children.Add(Card(c));
            root.Children.Add(Footer(
                "Google Kalender: calendar.google.com → Einstellungen → deinen Kalender wählen → „Geheime Adresse im iCal-Format“ kopieren.\n" +
                "Outlook: outlook.com → Einstellungen → Kalender → Freigegebene Kalender → „Kalender veröffentlichen“ → ICS-Link.\n" +
                "iCloud: Kalender teilen → „Öffentlicher Kalender“ → Link (webcal://…).\n" +
                "Die Adressen werden verschlüsselt gespeichert und alle 10 Minuten neu geladen."));

            root.Children.Add(Header("Erinnerungen"));
            var r = new StackPanel();
            r.Children.Add(ToggleRow("Termine in der Island anzeigen", s.CalendarEnabled, v => { s.CalendarEnabled = v; Apply(); }, out _));
            r.Children.Add(Divider());
            r.Children.Add(ToggleRow("Eigene Seite „Kalender“", s.Pages?.Contains("calendar") == true, v => SetIslandPage("calendar", v), out _));
            r.Children.Add(Divider());
            r.Children.Add(ToggleRow("Wetter links auf der Kalender-Seite", s.CalendarWithWeather, v => { s.CalendarWithWeather = v; Apply(); }, out _));
            r.Children.Add(Divider());
            int ri = Array.IndexOf(RemindOptions, s.CalendarRemind);
            r.Children.Add(ChipRow("Vorher erinnern", new[] { "Aus", "5 Min", "10 Min", "15 Min", "30 Min" }, ri < 0 ? 2 : ri,
                i => { s.CalendarRemind = RemindOptions[i]; Apply(); }));
            r.Children.Add(Divider());
            r.Children.Add(ToggleRow("Bei Beginn nochmal melden", s.CalendarAtStart, v => { s.CalendarAtStart = v; Apply(); }, out _));
            r.Children.Add(Divider());
            r.Children.Add(ToggleRow("Termine laut ansagen", s.CalendarSpeak, v => { s.CalendarSpeak = v; Apply(); }, out _));
            r.Children.Add(Divider());
            r.Children.Add(ButtonRow(SmallButton("Ansage testen", () =>
            {
                var n = cal.Next;
                _ = Speaker.SpeakAsync(n != null
                    ? $"Dein nächster Termin: {n.Title}, {(n.Start.Date == DateTime.Today ? "heute" : n.Start.Date == DateTime.Today.AddDays(1) ? "morgen" : n.Start.ToString("dddd", Ui.De))} um {n.Start:HH:mm} Uhr."
                    : "Das ist eine Test-Ansage der Dynamic Island.");
            })));
            root.Children.Add(Card(r));
            root.Children.Add(Footer("Die Ansage nutzt die Windows-Sprachausgabe. Fehlt eine deutsche Stimme: Windows-Einstellungen → Zeit und Sprache → Sprache → Deutsch → Sprachausgabe."));
        }

        // =================================================================
        //  KI
        // =================================================================
        static readonly string[] AiModels = { GeminiService.FastModel, GeminiService.SmartModel };
        static readonly string[] AiLanguages = { "Deutsch", "Englisch", "Französisch", "Spanisch", "Italienisch", "Türkisch" };

        void BuildAi(StackPanel root)
        {
            var prov = host.Gemini.Current;
            root.Children.Add(Header("Anbieter"));
            var g = new StackPanel();
            g.Children.Add(ToggleRow("KI-Funktionen in der Island", s.AiEnabled, v => { s.AiEnabled = v; Apply(); }, out _));
            g.Children.Add(Divider());
            var provs = GeminiService.Providers;
            g.Children.Add(ChipRow("KI", provs.Select(p => p.Name).ToArray(), Math.Max(0, Array.IndexOf(provs, prov)), i =>
            {
                s.AiProvider = provs[i].Key;
                host.Gemini.History.Clear();   // neuer Anbieter → neuer Chat
                Apply();
                Later(() => ShowPage("ai"));
            }));
            g.Children.Add(Divider());
            var key = new PasswordBox
            {
                Password = host.Gemini.Key ?? "",
                FontSize = 14,
                Foreground = Ui.White,
                Background = Brushes.Transparent,
                CaretBrush = Ui.White,
                SelectionBrush = BlueBrush,
                BorderThickness = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center
            };
            key.PasswordChanged += (o, e) => { host.Gemini.Key = key.Password; s.Save(); };
            g.Children.Add(PlainField(prov.Name + "-API-Schlüssel", key));
            g.Children.Add(Divider());
            var status = StatusText(host.Gemini.HasKey ? "Schlüssel gespeichert (verschlüsselt)." : "Noch kein Schlüssel eingetragen.");
            g.Children.Add(status);
            g.Children.Add(Divider());
            g.Children.Add(ButtonRow(
                FilledSmall("Verbindung testen", async () =>
                {
                    host.Gemini.Key = key.Password;
                    s.Save();
                    status.Text = "Teste …";
                    status.Text = await host.Gemini.TestAsync();
                }),
                SmallButton("Schlüssel holen", () => IslandWindow.Open(prov.KeyPage)),
                SmallButton("Entfernen", () => { host.Gemini.Key = null; s.Save(); Later(() => ShowPage("ai")); }, true)));
            root.Children.Add(Card(g));
            root.Children.Add(Footer((prov.Key == "gemini"
                                         ? "Den Gemini-Schlüssel gibt es kostenlos in Google AI Studio („Create API key“). "
                                         : "Den Schlüssel bekommst du unter „Schlüssel holen“ – " + prov.Name + " rechnet die Nutzung über dein Konto dort ab (meist Guthaben nötig). ") +
                                     "Jeder Schlüssel wird mit Windows verschlüsselt gespeichert und ist nur in deinem Benutzerkonto lesbar. " +
                                     "Deine Fragen und gezogenen Texte gehen zur Beantwortung an " + prov.Name + ". Du kannst mehrere Schlüssel hinterlegen und oben umschalten."));

            root.Children.Add(Header("Antworten"));
            var a = new StackPanel();
            if (prov.Key == "gemini")
            {
                int mi = Array.IndexOf(AiModels, s.GeminiModel);
                a.Children.Add(ChipRow("Modell", new[] { "Schnell (3.5 Flash-Lite)", "Klüger (3.6 Flash)" }, mi < 0 ? 0 : mi,
                    i => { s.GeminiModel = AiModels[i]; Apply(); }));
            }
            else
            {
                var mb = Field(host.Gemini.Model, 14, false);
                mb.TextChanged += (o, e) => { host.Gemini.Model = mb.Text; s.Save(); };
                a.Children.Add(PlainField("Modell (leer = " + prov.Model + ")", mb));
            }
            a.Children.Add(Divider());
            int li = Array.IndexOf(AiLanguages, s.AiTranslateTo);
            a.Children.Add(ChipRow("Übersetzen nach", AiLanguages, li < 0 ? 0 : li,
                i => { s.AiTranslateTo = AiLanguages[i]; Apply(); }));
            root.Children.Add(Card(a));

            root.Children.Add(Header("Bedienung"));
            var b = new StackPanel();
            b.Children.Add(ToggleRow("Mittlere Maustaste auf der Island liest Text", s.AiMiddleClickOcr, v => { s.AiMiddleClickOcr = v; Apply(); }, out _));
            b.Children.Add(Divider());
            b.Children.Add(InfoRow("Mini-Chat", "Strg + Alt + G"));
            b.Children.Add(Divider());
            b.Children.Add(InfoRow("Text vom Bildschirm", "Strg + Alt + T"));
            b.Children.Add(Divider());
            b.Children.Add(InfoRow("Text zusammenfassen / übersetzen", "Markieren und auf die Island ziehen"));
            root.Children.Add(Card(b));
            root.Children.Add(Footer("Die Texterkennung läuft offline mit Windows – erkannter Text landet automatisch in der Zwischenablage. " +
                                     "Einfache Rechnungen wie 23 * 19 rechnet die Island selbst, ohne Gemini."));
        }

        void BuildKeys(StackPanel root)
        {
            root.Children.Add(Header("Überall verfügbar"));
            s.Hotkeys ??= new Dictionary<string, string>();
            var hk = new StackPanel();
            var keyStatus = StatusText("");
            keyStatus.Margin = new Thickness(16, 4, 16, 8);
            var refreshers = new List<Action>();
            void RefreshAll() { foreach (var r in refreshers) r(); }
            void ShowFailures()
            {
                var f = host.HotkeyFailures;
                if (f.Count > 0) { keyStatus.Text = "Schon von einem anderen Programm belegt: " + string.Join(", ", f) + " – bitte ein anderes Kürzel wählen."; keyStatus.Foreground = Ui.Br(Ui.Orange); }
            }
            void Save(string key, string combo)
            {
                var def = IslandWindow.HotkeyActions.First(a => a.Key == key).Default;
                if (combo == def) s.Hotkeys.Remove(key); else s.Hotkeys[key] = combo;   // Standard nicht extra speichern
                s.Save();
                host.RegisterHotkeys();
                keyStatus.Text = ""; keyStatus.Foreground = Secondary;
                ShowFailures();
                RefreshAll();
            }

            foreach (var (_, key, name, def) in IslandWindow.HotkeyActions)
            {
                var k = key; var d = def;
                if (hk.Children.Count > 0) hk.Children.Add(Divider());
                var row = new Grid { MinHeight = 48, Margin = new Thickness(16, 0, 12, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var label = Ui.Text(name, 14.5, Ui.White, false);
                label.VerticalAlignment = VerticalAlignment.Center;

                var keyText = Ui.Text("", 13, Ui.White, true);
                var keyBtn = new Border
                {
                    CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 6, 12, 6), MinWidth = 120,
                    Background = FieldBrush, Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center,
                    Child = keyText, ToolTip = "Klicken und neues Kürzel drücken (Esc = abbrechen, Entf = aus)"
                };
                keyText.HorizontalAlignment = HorizontalAlignment.Center;
                var reset = Ui.RoundButton("", 11, () => Save(k, d), 28, FieldBrush, Ui.White);
                reset.ToolTip = "Standard (" + HotkeyText.Display(d) + ")";
                reset.Margin = new Thickness(8, 0, 0, 0);
                reset.VerticalAlignment = VerticalAlignment.Center;
                var clear = Ui.RoundButton("", 11, () => Save(k, ""), 28, FieldBrush, Ui.White);
                clear.ToolTip = "Kürzel aus";
                clear.Margin = new Thickness(6, 0, 0, 0);
                clear.VerticalAlignment = VerticalAlignment.Center;

                void Paint()
                {
                    bool rec = recordingKey == k;
                    var combo = host.HotkeyFor(k);
                    keyText.Text = rec ? "Tasten drücken …" : HotkeyText.Display(combo);
                    keyText.Foreground = rec ? Ui.White : string.IsNullOrEmpty(combo) ? Secondary : Ui.White;
                    keyBtn.Background = rec ? BlueBrush : FieldBrush;
                    reset.Visibility = combo == d ? Visibility.Hidden : Visibility.Visible;
                    clear.Visibility = string.IsNullOrEmpty(combo) ? Visibility.Hidden : Visibility.Visible;
                }
                refreshers.Add(Paint);
                keyBtn.MouseLeftButtonUp += (o, e) =>
                {
                    e.Handled = true;
                    if (recordingKey == k) { StopRecording(); return; }
                    recordingKey = k;
                    host.UnregisterHotkeys();   // sonst fängt Windows das Kürzel ab, bevor es hier ankommt
                    keyStatus.Text = "„" + name + "“: neues Kürzel drücken – mit Strg, Alt oder Win (oder eine F-Taste). Esc bricht ab, Entf schaltet es aus.";
                    keyStatus.Foreground = Secondary;
                    RefreshAll();
                    Focus();
                };
                Grid.SetColumn(keyBtn, 1); Grid.SetColumn(reset, 2); Grid.SetColumn(clear, 3);
                row.Children.Add(label); row.Children.Add(keyBtn); row.Children.Add(reset); row.Children.Add(clear);
                hk.Children.Add(row);
                Paint();
            }

            void StopRecording()
            {
                recordingKey = null;
                host.RegisterHotkeys();
                keyStatus.Text = "";
                ShowFailures();
                RefreshAll();
            }

            // Tastendruck beim Aufnehmen (wird aus PreviewKeyDown des Fensters aufgerufen)
            recordKey = e =>
            {
                if (recordingKey == null) return false;
                var key = e.Key == Key.System ? e.SystemKey : e.Key;
                var mods = Keyboard.Modifiers;
                if (key == Key.Escape && mods == ModifierKeys.None) { StopRecording(); return true; }
                if ((key == Key.Delete || key == Key.Back) && mods == ModifierKeys.None) { var rk = recordingKey; recordingKey = null; Save(rk, ""); return true; }
                if (HotkeyText.IsModifier(key)) return true;   // auf die eigentliche Taste warten
                var combo = HotkeyText.FromKeys(mods, key);
                if (combo == null)
                {
                    keyStatus.Text = "Bitte mit Strg, Alt oder Win kombinieren (allein gehen nur F-Tasten).";
                    keyStatus.Foreground = Ui.Br(Ui.Orange);
                    return true;
                }
                var other = IslandWindow.HotkeyActions.FirstOrDefault(a => a.Key != recordingKey && string.Equals(host.HotkeyFor(a.Key), combo, StringComparison.OrdinalIgnoreCase));
                if (other.Key != null)
                {
                    keyStatus.Text = HotkeyText.Display(combo) + " ist schon „" + other.Name + "“ zugeordnet.";
                    keyStatus.Foreground = Ui.Br(Ui.Orange);
                    return true;
                }
                var target = recordingKey;
                recordingKey = null;
                Save(target, combo);
                return true;
            };

            root.Children.Add(Card(hk));
            root.Children.Add(keyStatus);
            root.Children.Add(ButtonRow(SmallButton("Alle auf Standard", () =>
            {
                recordingKey = null;
                s.Hotkeys.Clear();
                s.Save();
                host.RegisterHotkeys();
                keyStatus.Text = ""; ShowFailures();
                RefreshAll();
            })));
            root.Children.Add(Footer("Feld anklicken und das neue Kürzel drücken. ↺ setzt den Standard zurück, ✕ schaltet das Kürzel aus. " +
                                     "Die Kürzel wirken überall in Windows – nimm am besten Strg + Alt oder Win mit einer Taste, die andere Programme nicht brauchen."));
            ShowFailures();

            root.Children.Add(Header("Auf der Island"));
            var g = new StackPanel();
            void AddG(string what, string how)
            {
                if (g.Children.Count > 0) g.Children.Add(Divider());
                g.Children.Add(InfoRow(what, how));
            }
            AddG("Entfalten", "Antippen");
            AddG("Alle Funktionen", "Nochmal tippen oder halten");
            AddG("Nächste / vorige Seite", "In der großen Island seitlich wischen");
            AddG("Menü", "Rechtsklick");
            AddG("Verschieben", "Rechte Maustaste ziehen");
            AddG("Seite wechseln (große Island)", "Mausrad");
            AddG("Aktivität ausblenden / zurück", "Wischen ← / →");
            root.Children.Add(Card(g));
        }

        // =================================================================
        //  Segment-Auswahl (wie UISegmentedControl)
        // =================================================================
        static FrameworkElement Segmented(string[] labels, int selected, Action<int> pick)
        {
            var outer = new Border { Background = FieldBrush, CornerRadius = new CornerRadius(8), Padding = new Thickness(2), VerticalAlignment = VerticalAlignment.Center };
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            var segs = new List<Border>();
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                var seg = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(12, 5, 12, 5),
                    Cursor = Cursors.Hand,
                    Background = i == selected ? SegSelBrush : Brushes.Transparent,
                    Child = Ui.Text(labels[i], 12.5, Ui.White, i == selected)
                };
                seg.MouseLeftButtonUp += (o, e) =>
                {
                    for (int j = 0; j < segs.Count; j++)
                    {
                        segs[j].Background = j == idx ? SegSelBrush : Brushes.Transparent;
                        ((TextBlock)segs[j].Child).FontWeight = j == idx ? FontWeights.SemiBold : FontWeights.Normal;
                    }
                    try { pick(idx); } catch (Exception ex) { Program.Log(ex); }
                };
                segs.Add(seg);
                sp.Children.Add(seg);
            }
            outer.Child = sp;
            return outer;
        }

        /// <summary>Zeile mit einem festen Text (z. B. Adresse) und „Kopieren“-Button.</summary>
        static FrameworkElement CopyRow(string label, string value)
        {
            var g = new Grid { MinHeight = 46, Margin = new Thickness(16, 0, 12, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var l = Ui.Text(label, 14.5, Ui.White, false);
            var v = new TextBox
            {
                Text = value,
                IsReadOnly = true,
                FontSize = 13.5,
                FontFamily = new FontFamily("Consolas, Segoe UI"),
                Foreground = Secondary,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center,
                SelectionBrush = BlueBrush
            };
            TextBlock btnText = null;
            var btn = SmallButton("Kopieren", () =>
            {
                try { Clipboard.SetText(value); } catch { }
                if (btnText != null) btnText.Text = "Kopiert ✓";
            });
            btnText = btn.Child as TextBlock;
            btn.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(v, 1);
            Grid.SetColumn(btn, 2);
            g.Children.Add(l);
            g.Children.Add(v);
            g.Children.Add(btn);
            return g;
        }

        static FrameworkElement SegmentRow(string label, string[] labels, int selected, Action<int> pick)
        {
            var g = new Grid { MinHeight = 48, Margin = new Thickness(16, 0, 12, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var t = Ui.Text(label, 14.5, Ui.White, false);
            var seg = Segmented(labels, selected, pick);
            Grid.SetColumn(seg, 1);
            g.Children.Add(t);
            g.Children.Add(seg);
            return g;
        }

        // =================================================================
        //  Katzen-Zeilen + Kurzbefehl-Zeilen
        // =================================================================
        void BuildCatRows()
        {
            catList.Children.Clear();
            if (catList == null) return;
            foreach (var cfg in s.Cats.ToList())
            {
                if (catList.Children.Count > 0) catList.Children.Add(Divider());
                catList.Children.Add(CatRow(cfg));
            }
            if (s.Cats.Count < 4)
            {
                if (catList.Children.Count > 0) catList.Children.Add(Divider());
                var add = new Border { Background = Brushes.Transparent, Cursor = Cursors.Hand, MinHeight = 48, Padding = new Thickness(16, 0, 16, 0) };
                add.Child = Ui.HStack(8, Ui.Glyph("", 14, BlueBrush), Ui.Text("Katze hinzufügen", 14.5, BlueBrush, false));
                add.MouseEnter += (o, e) => add.Opacity = 0.7;
                add.MouseLeave += (o, e) => add.Opacity = 1;
                add.MouseLeftButtonUp += (o, e) => AddCat();
                catList.Children.Add(add);
            }
        }

        void AddCat()
        {
            if (s.Cats.Count >= 4) return;
            var name = CatStyle.Names.FirstOrDefault(n => !s.Cats.Any(c => c.Name == n)) ?? "Katze";
            var breed = CatStyle.Breeds.FirstOrDefault(b => !s.Cats.Any(c => c.Breed == b.Key)) ?? CatStyle.Breeds[0];
            s.Cats.Add(new CatConfig { Name = name, Breed = breed.Key });
            Changed(true);
        }

        FrameworkElement CatRow(CatConfig cfg)
        {
            var root = new StackPanel { Margin = new Thickness(16, 12, 12, 12) };

            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var view = new CatView(cfg, 40) { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var preview = new Border
            {
                Width = 56,
                Height = 56,
                CornerRadius = new CornerRadius(14),
                Background = FieldBrush,
                Child = view,
                Cursor = Cursors.Hand,
                ToolTip = "Anklicken zum Streicheln"
            };
            preview.MouseLeftButtonUp += (o, e) => view.Purr();

            var name = Field(cfg.Name, 16, true);
            name.MaxLength = 20;
            name.TextChanged += (o, e) => cfg.Name = string.IsNullOrWhiteSpace(name.Text) ? "Katze" : name.Text.Trim();
            name.LostFocus += (o, e) => Changed();
            var nameWrap = FieldWrap(name);
            nameWrap.Margin = new Thickness(12, 0, 10, 0);
            nameWrap.VerticalAlignment = VerticalAlignment.Center;

            var del = Ui.RoundButton("", 14, () => { s.Cats.Remove(cfg); Changed(true); }, 36, Ui.Br(Ui.Red, 45), RedBrush);
            del.ToolTip = "Katze entfernen";
            del.VerticalAlignment = VerticalAlignment.Center;

            Grid.SetColumn(preview, 0);
            Grid.SetColumn(nameWrap, 1);
            Grid.SetColumn(del, 2);
            top.Children.Add(preview);
            top.Children.Add(nameWrap);
            top.Children.Add(del);
            root.Children.Add(top);

            bool hasPhoto = CatStyle.LoadPhoto(cfg.PhotoPath) != null;
            bool showsPhoto = hasPhoto && cfg.UsePhoto;

            root.Children.Add(SmallLabel("Aussehen"));
            var gallery = new WrapPanel();
            foreach (var b in CatStyle.Breeds)
            {
                var breed = b;
                bool sel = !showsPhoto && string.Equals(cfg.Breed, b.Key, StringComparison.OrdinalIgnoreCase);
                var tile = new StackPanel { Width = 66, Margin = new Thickness(0, 0, 2, 6), Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = b.Name };
                var box = new Border
                {
                    Width = 50,
                    Height = 50,
                    CornerRadius = new CornerRadius(12),
                    Background = FieldBrush,
                    BorderThickness = new Thickness(2),
                    BorderBrush = sel ? BlueBrush : Brushes.Transparent,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Child = new CatView(new CatConfig { Breed = b.Key, Name = b.Name }, 34)
                    {
                        IsHitTestVisible = false,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                tile.Children.Add(box);
                var lbl = Ui.Text(b.Name, 11, sel ? Ui.White : Secondary, sel);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                lbl.Margin = new Thickness(0, 4, 0, 0);
                lbl.MaxWidth = 66;
                tile.Children.Add(lbl);
                tile.MouseEnter += (o, e) => box.Opacity = 0.8;
                tile.MouseLeave += (o, e) => box.Opacity = 1;
                tile.MouseLeftButtonUp += (o, e) =>
                {
                    cfg.Breed = breed.Key;
                    cfg.UsePhoto = false;
                    // Vorlage = frischer Look: alte eigene Farben/Muster würden die Vorlage sonst überdecken
                    cfg.FurColor = cfg.EyeColor = cfg.Pattern = "";
                    Changed(true);
                };
                gallery.Children.Add(tile);
            }
            root.Children.Add(gallery);

            var photoButtons = new System.Collections.Generic.List<FrameworkElement>
            {
                SmallButton(hasPhoto ? "Anderes Foto …" : "Eigenes Foto …", () => PickPhoto(cfg))
            };
            if (hasPhoto)
            {
                photoButtons.Add(SmallButton(cfg.UsePhoto ? "Zeichnung zeigen" : "Foto zeigen", () => { cfg.UsePhoto = !cfg.UsePhoto; Changed(true); }));
                photoButtons.Add(SmallButton("Foto entfernen", () => { cfg.PhotoPath = ""; cfg.UsePhoto = false; Changed(true); }, true));
            }
            bool open = openCats.Contains(cfg);
            photoButtons.Insert(0, FilledSmall(open ? "Fertig" : "Anpassen …", () =>
            {
                if (!openCats.Remove(cfg)) openCats.Add(cfg);
                Later(BuildCatRows);
            }));
            var pr = ButtonRow(photoButtons.ToArray());
            pr.Margin = new Thickness(0, 2, 0, 0);
            root.Children.Add(pr);
            if (open) root.Children.Add(CatCustomizer(cfg, showsPhoto));
            return root;
        }

        // ---------- Katzen anpassen: Farben, Muster, Zubehör, Größe, Charakter ----------
        FrameworkElement CatCustomizer(CatConfig cfg, bool photo)
        {
            var p = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            if (!photo)
            {
                p.Children.Add(SmallLabel("Fellfarbe"));
                p.Children.Add(Swatches(CatStyle.FurColors, cfg.FurColor, true, v => { cfg.FurColor = v; Changed(true); }));
                p.Children.Add(SmallLabel("Augenfarbe"));
                p.Children.Add(Swatches(CatStyle.EyeColors, cfg.EyeColor, true, v => { cfg.EyeColor = v; Changed(true); }));

                var patKeys = new[] { "", "Plain", "Tabby", "Points", "Tuxedo", "Calico" };
                int pi = Math.Max(0, Array.FindIndex(patKeys, k => string.Equals(k, cfg.Pattern ?? "", StringComparison.OrdinalIgnoreCase)));
                p.Children.Add(SmallLabel("Muster"));
                p.Children.Add(Chips(new[] { "Wie Vorlage", "Einfarbig", "Getigert", "Abzeichen", "Smoking", "Glückskatze" }, pi,
                    i => { cfg.Pattern = patKeys[i]; Changed(true); }));

                p.Children.Add(SmallLabel("Fell"));
                p.Children.Add(Chips(new[] { "Kurzhaar", "Flauschig" }, cfg.Fluffy ? 1 : 0, i => { cfg.Fluffy = i == 1; Changed(true); }));
            }

            p.Children.Add(SmallLabel("Zubehör"));
            var acc = new WrapPanel();
            foreach (var (key, label) in CatStyle.Accessories)
            {
                var k = key;
                bool sel = string.Equals(cfg.Accessory ?? "none", key, StringComparison.OrdinalIgnoreCase);
                var demo = new CatConfig
                {
                    Breed = cfg.Breed, FurColor = cfg.FurColor, EyeColor = cfg.EyeColor, Pattern = cfg.Pattern, Fluffy = cfg.Fluffy,
                    PhotoPath = cfg.PhotoPath, UsePhoto = cfg.UsePhoto, Accessory = key, AccessoryColor = cfg.AccessoryColor
                };
                var tile = new StackPanel { Width = 62, Margin = new Thickness(0, 0, 2, 6), Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = label };
                var box = new Border
                {
                    Width = 48,
                    Height = 48,
                    CornerRadius = new CornerRadius(12),
                    Background = FieldBrush,
                    BorderThickness = new Thickness(2),
                    BorderBrush = sel ? BlueBrush : Brushes.Transparent,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Child = new CatView(demo, 32) { IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                };
                tile.Children.Add(box);
                var lbl = Ui.Text(label, 10.5, sel ? Ui.White : Secondary, sel);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                lbl.Margin = new Thickness(0, 4, 0, 0);
                tile.Children.Add(lbl);
                tile.MouseEnter += (o, e) => box.Opacity = 0.8;
                tile.MouseLeave += (o, e) => box.Opacity = 1;
                tile.MouseLeftButtonUp += (o, e) => { cfg.Accessory = k; Changed(true); };
                acc.Children.Add(tile);
            }
            p.Children.Add(acc);
            if ((cfg.Accessory ?? "none") != "none")
            {
                p.Children.Add(SmallLabel("Farbe vom Zubehör"));
                p.Children.Add(Swatches(CatStyle.AccentColors, cfg.AccessoryColor, false, v => { cfg.AccessoryColor = v; Changed(true); }));
            }

            var sizes = new[] { 0.85, 1.0, 1.15 };
            p.Children.Add(SmallLabel("Größe"));
            p.Children.Add(Chips(new[] { "Klein", "Normal", "Groß" }, Nearest(sizes, cfg.Size <= 0 ? 1 : cfg.Size), i => { cfg.Size = sizes[i]; Changed(true); }));

            var moods = new[] { "playful", "calm", "sleepy" };
            p.Children.Add(SmallLabel("Charakter"));
            p.Children.Add(Chips(new[] { "Verspielt", "Ruhig", "Verschlafen" }, Math.Max(0, Array.IndexOf(moods, cfg.Mood ?? "calm")),
                i => { cfg.Mood = moods[i]; Changed(true); }));

            var br = ButtonRow(
                SmallButton("Zufällig", () => { RandomizeCat(cfg); Changed(true); }),
                SmallButton("Zurücksetzen", () =>
                {
                    cfg.FurColor = cfg.EyeColor = cfg.Pattern = "";
                    cfg.Accessory = "none";
                    cfg.Fluffy = false;
                    cfg.Size = 1;
                    cfg.Mood = "calm";
                    Changed(true);
                }, true));
            br.Margin = new Thickness(0, 8, 0, 0);
            p.Children.Add(br);
            return p;
        }

        static readonly Random CatRnd = new Random();

        static void RandomizeCat(CatConfig c)
        {
            T Pick<T>(T[] a) => a[CatRnd.Next(a.Length)];
            c.Breed = Pick(CatStyle.Breeds).Key;
            c.FurColor = CatRnd.Next(3) == 0 ? "" : Pick(CatStyle.FurColors);
            c.EyeColor = Pick(CatStyle.EyeColors);
            c.Pattern = Pick(new[] { "", "Plain", "Tabby", "Points", "Tuxedo", "Calico" });
            c.Fluffy = CatRnd.Next(3) == 0;
            c.Accessory = Pick(CatStyle.Accessories).Key;
            c.AccessoryColor = Pick(CatStyle.AccentColors);
            c.Mood = Pick(new[] { "playful", "calm", "sleepy" });
        }

        /// <summary>Runde Farbfelder wie in iOS. Mit „auto“ steht vorne ein Feld für „wie die Vorlage“.</summary>
        static FrameworkElement Swatches(string[] colors, string current, bool auto, Action<string> pick)
        {
            var wp = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
            var list = new List<string>();
            if (auto) list.Add("");
            list.AddRange(colors);
            foreach (var hex in list)
            {
                var h = hex;
                bool sel = string.Equals(hex, current ?? "", StringComparison.OrdinalIgnoreCase);
                Brush fill;
                if (hex == "")
                    fill = new LinearGradientBrush(Color.FromRgb(0xFF, 0x9F, 0x0A), Color.FromRgb(0x5E, 0x5C, 0xE6), 45);
                else
                    fill = CatStyle.TryColor(hex, out var c) ? Ui.Br(c) : (Brush)Brushes.Gray;
                var dot = new Border
                {
                    Width = 24,
                    Height = 24,
                    CornerRadius = new CornerRadius(12),
                    Background = fill,
                    BorderBrush = Ui.Br(Colors.White, 60),
                    BorderThickness = new Thickness(0.5)
                };
                var ring = new Border
                {
                    Width = 32,
                    Height = 32,
                    CornerRadius = new CornerRadius(16),
                    BorderThickness = new Thickness(2),
                    BorderBrush = sel ? Ui.White : Brushes.Transparent,
                    Background = Brushes.Transparent,
                    Margin = new Thickness(0, 0, 4, 4),
                    Cursor = Cursors.Hand,
                    ToolTip = hex == "" ? "Wie die Vorlage" : hex,
                    Child = dot
                };
                ring.MouseEnter += (o, e) => dot.Opacity = 0.8;
                ring.MouseLeave += (o, e) => dot.Opacity = 1;
                ring.MouseLeftButtonUp += (o, e) => pick(h);
                wp.Children.Add(ring);
            }
            return wp;
        }

        /// <summary>Auswahl-Kapseln, die bei Platzmangel umbrechen.</summary>
        static FrameworkElement Chips(string[] labels, int selected, Action<int> pick)
        {
            var wp = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                bool sel = i == selected;
                var chip = new Border
                {
                    CornerRadius = new CornerRadius(14),
                    Padding = new Thickness(12, 5, 12, 6),
                    Margin = new Thickness(0, 0, 6, 6),
                    Background = sel ? BlueBrush : FieldBrush,
                    Cursor = Cursors.Hand,
                    Child = Ui.Text(labels[i], 12.5, Ui.White, sel)
                };
                chip.MouseEnter += (o, e) => chip.Opacity = 0.8;
                chip.MouseLeave += (o, e) => chip.Opacity = 1;
                chip.MouseLeftButtonUp += (o, e) => pick(idx);
                wp.Children.Add(chip);
            }
            return wp;
        }

        void PickPhoto(CatConfig cfg)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Foto von " + cfg.Name + " wählen",
                Filter = "Bilder|*.jpg;*.jpeg;*.png;*.bmp;*.gif|Alle Dateien|*.*"
            };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var dir = System.IO.Path.Combine(Program.DataDir, "Katzen");
                System.IO.Directory.CreateDirectory(dir);
                var dest = System.IO.Path.Combine(dir, Guid.NewGuid().ToString("N") + System.IO.Path.GetExtension(dlg.FileName));
                System.IO.File.Copy(dlg.FileName, dest, true);
                if (CatStyle.LoadPhoto(dest) == null)
                {
                    try { System.IO.File.Delete(dest); } catch { }
                    MessageBox.Show(this, "Dieses Bild lässt sich nicht öffnen. Probiere ein JPG oder PNG.", "Foto", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                cfg.PhotoPath = dest;
                cfg.UsePhoto = true;
            }
            catch (Exception ex) { Program.Log(ex); }
            Changed(true);
        }

        void Changed(bool rebuild = false)
        {
            s.Save();
            host.ApplySettings();
            if (rebuild) Later(BuildCatRows);
        }

        // =================================================================
        //  Kurzbefehle
        // =================================================================
        void BuildShortcutRows()
        {
            if (shortcutList == null) return;
            shortcutList.Children.Clear();
            foreach (var sc in s.Shortcuts.ToList())
            {
                var item = sc;
                if (shortcutList.Children.Count > 0) shortcutList.Children.Add(Divider());
                var g = new Grid { Margin = new Thickness(16, 8, 12, 8), MinHeight = 40 };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var icon = Shortcuts.Icon(item, 32);
                icon.VerticalAlignment = VerticalAlignment.Center;
                var texts = Ui.VStack(1, Ui.Text(item.Name, 14.5, Ui.White, false), Ui.Text(item.Target, 12, Secondary, false));
                texts.Margin = new Thickness(12, 0, 8, 0);
                var del = Ui.RoundButton("", 13, () =>
                {
                    s.Shortcuts.Remove(item);
                    s.Save();
                    Later(BuildShortcutRows);
                }, 32, Ui.Br(Ui.Red, 45), RedBrush);
                del.ToolTip = "Entfernen";
                del.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(icon, 0);
                Grid.SetColumn(texts, 1);
                Grid.SetColumn(del, 2);
                g.Children.Add(icon);
                g.Children.Add(texts);
                g.Children.Add(del);
                shortcutList.Children.Add(g);
            }

            if (shortcutList.Children.Count > 0) shortcutList.Children.Add(Divider());
            var form = new StackPanel { Margin = new Thickness(16, 6, 12, 12) };
            form.Children.Add(SmallLabel("Neuer Kurzbefehl"));
            var nameBox = Field("", 14, false);
            var targetBox = Field("", 14, false);
            form.Children.Add(LabeledField("Name", nameBox));
            var tf = LabeledField("Ziel", targetBox);
            tf.Margin = new Thickness(0, 6, 0, 0);
            form.Children.Add(tf);
            var row = ButtonRow(
                SmallButton("Programm wählen …", () =>
                {
                    var dlg = new OpenFileDialog
                    {
                        Title = "Programm oder Datei wählen",
                        Filter = "Programme und Verknüpfungen|*.exe;*.lnk;*.bat;*.url|Alle Dateien|*.*"
                    };
                    if (dlg.ShowDialog(this) != true) return;
                    targetBox.Text = dlg.FileName;
                    if (string.IsNullOrWhiteSpace(nameBox.Text)) nameBox.Text = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName);
                }),
                FilledSmall("Hinzufügen", () =>
                {
                    var n = nameBox.Text.Trim();
                    var t = targetBox.Text.Trim().Trim('"');
                    if (t.Length == 0) return;
                    if (n.Length == 0) n = t;
                    s.Shortcuts.Add(new ShortcutConfig { Name = n, Target = t });
                    s.Save();
                    Later(BuildShortcutRows);
                }));
            row.Margin = new Thickness(0, 8, 0, 0);
            form.Children.Add(row);
            shortcutList.Children.Add(form);
        }

        // =================================================================
        //  Discord
        // =================================================================
        void SaveDiscordFields()
        {
            if (clientIdBox == null || secretBox == null) return;
            var id = clientIdBox.Text.Trim();
            var secret = secretBox.Password.Trim();
            if (id != (s.DiscordClientId ?? "") || secret != (s.DiscordClientSecret ?? ""))
            {
                // neue Anwendung → alte Anmeldung passt nicht mehr
                s.DiscordAccessToken = "";
                s.DiscordRefreshToken = "";
            }
            s.DiscordClientId = id;
            s.DiscordClientSecret = secret;
        }

        void OnTeamsStatus()
        {
            if (teamsStatus != null) teamsStatus.Text = host.Teams.Status;
        }

        void OnDiscordStatus()
        {
            if (discordStatus != null) discordStatus.Text = host.Discord.Status;
        }

        // =================================================================
        //  Bausteine im Apple-Stil
        // =================================================================
        void Later(Action a) => Dispatcher.BeginInvoke(a);

        static TextBlock Header(string text)
        {
            // Abschnittsüberschrift wie in den neuen Systemeinstellungen: normale Schreibweise, halbfett, etwas heller als Fußtext
            var t = Ui.Text(text, 13.5, HeaderBrush, true);
            t.Margin = new Thickness(4, 28, 16, 8);
            return t;
        }

        static readonly SolidColorBrush HeaderBrush = Ui.Br(Color.FromRgb(0xE5, 0xE5, 0xEA));
        static readonly SolidColorBrush CardRim = Ui.Br(Color.FromArgb(18, 255, 255, 255));

        /// <summary>Erklärtext unter einer Karte. Lange Texte zeigen erst den ersten Satz und „Mehr“ – so bleibt die Seite übersichtlich.
        /// Der volle Text steht in <c>Tag</c> (für die Suche).</summary>
        static TextBlock Footer(string text)
        {
            var t = Ui.Text("", 12, Secondary, false);
            t.TextWrapping = TextWrapping.Wrap;
            t.TextTrimming = TextTrimming.None;
            t.Margin = new Thickness(4, 8, 16, 0);
            t.LineHeight = 17;
            t.Tag = text;
            int cut = ShortCut(text ?? "");
            if (cut < 0) { t.Text = text; return t; }
            void Link(string label, Action click)
            {
                var h = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(label))
                {
                    Foreground = BlueBrush, TextDecorations = null, Cursor = Cursors.Hand, FocusVisualStyle = null
                };
                h.Click += (o, e) => click();
                t.Inlines.Add(h);
            }
            void Short()
            {
                t.Inlines.Clear();
                var head = text.Substring(0, cut).TrimEnd();
                t.Inlines.Add(new System.Windows.Documents.Run(head + (head.EndsWith(".") || head.EndsWith(":") ? " " : " … ")));
                Link("Mehr", Long);
            }
            void Long()
            {
                t.Inlines.Clear();
                t.Inlines.Add(new System.Windows.Documents.Run(text + " "));
                Link("Weniger", Short);
            }
            Short();
            return t;
        }

        /// <summary>Wo ein langer Erklärtext gekürzt wird: nach dem ersten Satz (40–170 Zeichen), sonst am Wortende; −1 = nicht kürzen.</summary>
        static int ShortCut(string text)
        {
            if (text.Length <= 170) return -1;
            for (int i = 40; i < Math.Min(170, text.Length - 1); i++)
                if ((text[i] == '.' || text[i] == '!' || text[i] == '?') && text[i + 1] == ' ' && !char.IsDigit(text[i - 1])) return i + 1;
            int sp = text.LastIndexOf(' ', 130);
            return sp > 40 ? sp : -1;
        }

        static TextBlock StatusText(string text)
        {
            var t = Ui.Text(text, 13, Secondary, false);
            t.TextWrapping = TextWrapping.Wrap;
            t.TextTrimming = TextTrimming.None;
            t.Margin = new Thickness(16, 12, 16, 12);
            return t;
        }

        static TextBlock SmallLabel(string text)
        {
            var t = Ui.Text(text, 12, Secondary, false);
            t.Margin = new Thickness(0, 12, 0, 6);
            return t;
        }

        static Border Card(UIElement content) => new Border
        {
            Background = CardBrush,
            CornerRadius = new CornerRadius(12),
            BorderBrush = CardRim,           // hauchdünner heller Rand – Karten heben sich ruhig vom Hintergrund ab
            BorderThickness = new Thickness(1),
            Child = content
        };

        static Border Divider() => new Border
        {
            Height = 1,
            Background = SepBrush,
            Margin = new Thickness(16, 0, 0, 0),
            SnapsToDevicePixels = true
        };

        static FrameworkElement ToggleRow(string label, bool value, Action<bool> changed, out AppleSwitch sw)
        {
            var g = new Grid { MinHeight = 48, Margin = new Thickness(16, 0, 12, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var t = Ui.Text(label, 14.5, Ui.White, false);
            t.Margin = new Thickness(0, 0, 12, 0);
            sw = new AppleSwitch(value, changed);
            Grid.SetColumn(sw, 1);
            g.Children.Add(t);
            g.Children.Add(sw);
            return g;
        }

        static FrameworkElement InfoRow(string left, string right)
        {
            var g = new Grid { MinHeight = 44, Margin = new Thickness(16, 0, 16, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var l = Ui.Text(left, 14.5, Ui.White, false);
            var r = Ui.Text(right, 14, Secondary, false);
            Grid.SetColumn(r, 1);
            g.Children.Add(l);
            g.Children.Add(r);
            return g;
        }

        static TextBox Field(string text, double size, bool bold) => new TextBox
        {
            Text = text ?? "",
            FontSize = size,
            FontFamily = Ui.TextFont,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = Ui.White,
            Background = Brushes.Transparent,
            CaretBrush = Ui.White,
            SelectionBrush = BlueBrush,
            BorderThickness = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };

        static Border FieldWrap(Control box) => new Border
        {
            Background = FieldBrush,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8, 6, 8, 6),
            Child = box
        };

        static FrameworkElement LabeledField(string label, Control box)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var l = Ui.Text(label, 13.5, Secondary, false);
            var w = FieldWrap(box);
            Grid.SetColumn(w, 1);
            g.Children.Add(l);
            g.Children.Add(w);
            return g;
        }

        static FrameworkElement PlainField(string label, Control box)
        {
            var g = new Grid { MinHeight = 46, Margin = new Thickness(16, 0, 12, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var l = Ui.Text(label, 14.5, Ui.White, false);
            Grid.SetColumn(box, 1);
            g.Children.Add(l);
            g.Children.Add(box);
            return g;
        }

        static FrameworkElement ButtonRow(params FrameworkElement[] buttons)
        {
            var wp = new WrapPanel { Margin = new Thickness(16, 10, 16, 10) };
            foreach (var b in buttons)
            {
                b.Margin = new Thickness(0, 0, 8, 4);
                wp.Children.Add(b);
            }
            return wp;
        }

        static Border PressBorder(Border b, Action onClick)
        {
            b.Cursor = Cursors.Hand;
            b.MouseEnter += (o, e) => b.Opacity = 0.8;
            b.MouseLeave += (o, e) => b.Opacity = 1;
            b.MouseLeftButtonDown += (o, e) => { e.Handled = true; b.Opacity = 0.6; };
            b.MouseLeftButtonUp += (o, e) =>
            {
                e.Handled = true;
                b.Opacity = 0.8;
                try { onClick?.Invoke(); } catch (Exception ex) { Program.Log(ex); }
            };
            return b;
        }

        static Border SmallButton(string text, Action onClick, bool destructive = false) => PressBorder(new Border
        {
            Background = FieldBrush,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 7, 12, 7),
            Child = Ui.Text(text, 13, destructive ? RedBrush : BlueBrush, false)
        }, onClick);

        /// <summary>Knopf „Alle Animationen abspielen“ mit Fortschritt darunter (erneut drücken = stoppen).</summary>
        FrameworkElement AnimTourCard()
        {
            var panel = new StackPanel { Margin = new Thickness(16, 14, 16, 14) };
            var status = Ui.Text("", 12, Secondary, false);
            status.Margin = new Thickness(2, 8, 0, 0);
            status.TextWrapping = TextWrapping.Wrap;
            Border btn = null;
            void Show(int step, int count, string name)
            {
                bool running = name != null && host.AnimTourRunning;   // der Test der Kreise zählt hier nicht
                if (btn?.Child is TextBlock t) t.Text = running ? "Stopp" : "▶ Alle Animationen abspielen";
                status.Text = running ? $"{step} von {count}: {name}" : $"{count} Animationen nacheinander – Licht, Hüpfen, Hinweise, Laden und Laptop, in der aktuellen Form (Island oder Notch).";
            }
            btn = FilledSmall("▶ Alle Animationen abspielen", () => host.PlayAllAnimations());
            // stoppt alles, was gerade zum Testen läuft (Vorführung, Beispiele, Licht, Hüpfer, Demos, Notch-Vorschau)
            var stop = PressBorder(new Border
            {
                Background = Ui.Br(Colors.White, 26),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 7, 14, 7),
                Margin = new Thickness(8, 0, 0, 0),
                ToolTip = "Beendet die Vorführung, alle Beispiele, Demos, Licht und Hüpfer sofort",
                Child = Ui.Text("■  Alle Test-Animationen stoppen", 13, RedBrush, true)
            }, () => host.StopAllTestAnimations());
            panel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { btn, stop } });
            panel.Children.Add(status);
            Action<int, int, string> handler = null;
            handler = (step, count, name) => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (!panel.IsLoaded && PresentationSource.FromVisual(panel) == null && name == null) { host.AnimTourProgress -= handler; return; }
                Show(step, count, name);
            }));
            host.AnimTourProgress += handler;
            panel.Unloaded += (s, e) => host.AnimTourProgress -= handler;
            panel.Loaded += (s, e) => { host.AnimTourProgress -= handler; host.AnimTourProgress += handler; };
            Show(0, host.AnimTourCount, null);
            if (host.AnimTourRunning && btn.Child is TextBlock tb) tb.Text = "Stopp";
            return Card(panel);
        }

        static Border FilledSmall(string text, Action onClick) => PressBorder(new Border
        {
            Background = BlueBrush,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 7, 14, 7),
            Child = Ui.Text(text, 13, Ui.White, true)
        }, onClick);

        static Border FilledButton(string text, Action onClick)
        {
            var t = Ui.Text(text, 15, Ui.White, true);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            return PressBorder(new Border
            {
                Background = BlueBrush,
                CornerRadius = new CornerRadius(12),
                Height = 48,
                Child = t
            }, onClick);
        }
    }

    /// <summary>Schalter wie in iOS (51 × 31, grün wenn an).</summary>
    public sealed class AppleSwitch : Border
    {
        static readonly SolidColorBrush OffBrush = Ui.Br(Color.FromRgb(0x39, 0x39, 0x3D));
        static readonly SolidColorBrush OnBrush = Ui.Br(Ui.Green);
        readonly TranslateTransform knobX = new TranslateTransform();
        readonly Action<bool> changed;
        bool on;

        public AppleSwitch(bool value, Action<bool> onChanged)
        {
            changed = onChanged;
            on = value;
            Width = 51;
            Height = 31;
            CornerRadius = new CornerRadius(15.5);
            Cursor = Cursors.Hand;
            Focusable = true;
            VerticalAlignment = VerticalAlignment.Center;
            Child = new Ellipse
            {
                Width = 27,
                Height = 27,
                Fill = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(2, 0, 0, 0),
                RenderTransform = knobX,
                Effect = new DropShadowEffect { BlurRadius = 5, ShadowDepth = 1, Direction = 270, Opacity = 0.35, Color = Colors.Black }
            };
            Apply(false);
            MouseLeftButtonUp += (o, e) => { e.Handled = true; Toggle(); };
            KeyDown += (o, e) =>
            {
                if (e.Key == Key.Space || e.Key == Key.Enter) { e.Handled = true; Toggle(); }
            };
        }

        public bool IsOn => on;

        /// <summary>Setzt den Schalter, ohne die Aktion auszulösen.</summary>
        public void Set(bool value)
        {
            if (on == value) return;
            on = value;
            Apply(true);
        }

        void Toggle()
        {
            on = !on;
            Apply(true);
            try { changed?.Invoke(on); }
            catch (Exception ex) { Program.Log(ex); }
        }

        void Apply(bool animate)
        {
            Background = on ? OnBrush : OffBrush;
            double x = on ? 20 : 0;
            if (animate && !Ui.ReduceMotion)
                knobX.BeginAnimation(TranslateTransform.XProperty,
                    new DoubleAnimation(x, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            else
            {
                knobX.BeginAnimation(TranslateTransform.XProperty, null);
                knobX.X = x;
            }
        }
    }
}
