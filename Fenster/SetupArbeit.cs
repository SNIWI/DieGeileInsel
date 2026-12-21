using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Einstellungsseiten „GitHub“, „Fokus“ und „Systemmonitor“ (Version 2.3).</summary>
    public sealed partial class SetupWindow
    {
        /// <summary>Allgemein › Einführung: ganze Einführung oder ein einzelnes Kapitel abspielen.</summary>
        FrameworkElement IntroChapters()
        {
            var c = new StackPanel();
            c.Children.Add(ButtonRow(SmallButton("Ganze Einführung abspielen", () => host.ShowIntro())));
            var chapters = IntroActivity.Chapters;
            for (int i = 0; i < chapters.Length; i++)
            {
                int n = i;
                var ch = chapters[i];
                c.Children.Add(Divider());
                var g = new Grid { MinHeight = 44, Margin = new Thickness(16, 4, 12, 4) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var num = new Border
                {
                    Width = 20, Height = 20, CornerRadius = new CornerRadius(10), Background = Ui.Br(ch.Tint),
                    VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left,
                    Child = new TextBlock { Text = (n + 1).ToString(), FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                };
                g.Children.Add(num);
                var title = Ui.Text(ch.Title, 14.5, Ui.White, false);
                title.VerticalAlignment = VerticalAlignment.Center;
                title.TextTrimming = TextTrimming.CharacterEllipsis;
                Grid.SetColumn(title, 1);
                g.Children.Add(title);
                var play = SmallButton("Abspielen", () => host.ShowIntro(n, true));
                play.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(play, 2);
                g.Children.Add(play);
                c.Children.Add(g);
            }
            return c;
        }

        void BuildGitHub(StackPanel root)
        {
            var gh = host.GitHub;
            root.Children.Add(Header("Verbindung"));
            var c = new StackPanel();
            c.Children.Add(ToggleRow("GitHub in der Island", s.GitHubEnabled, v => { s.GitHubEnabled = v; s.Save(); gh.ResetToken(); Later(() => ShowPage("github")); }, out _));
            c.Children.Add(Divider());
            string state = !s.GitHubEnabled ? "Aus."
                : gh.Login != null ? $"Verbunden als @{gh.Login} ({(gh.TokenSource == "gh" ? "Token der GitHub CLI" : "eigener Token")})."
                : gh.Error != null ? gh.Error + "."
                : gh.HasToken ? "Verbinde …"
                : "Nicht verbunden. Melde die GitHub CLI an (gh auth login) oder trage unten einen Token ein.";
            if (gh.Login != null && !gh.NotificationsOk) state += " Benachrichtigungen (Issues, Kommentare, Releases) gehen mit diesem Token nicht – dafür braucht es die GitHub CLI oder einen klassischen Token.";
            c.Children.Add(StatusText(state));
            c.Children.Add(Divider());
            var key = new PasswordBox
            {
                Password = s.GitHubToken ?? "",
                FontSize = 14, Foreground = Ui.White, Background = Brushes.Transparent, CaretBrush = Ui.White,
                SelectionBrush = BlueBrush, BorderThickness = new Thickness(0), VerticalAlignment = VerticalAlignment.Center,
            };
            c.Children.Add(PlainField("Eigener Token", key));
            c.Children.Add(Divider());
            c.Children.Add(ButtonRow(
                FilledSmall("Speichern & verbinden", () => { s.GitHubToken = key.Password.Trim(); s.Save(); gh.ResetToken(); Later(() => ShowPage("github")); }),
                SmallButton("Token erstellen", () => IslandWindow.Open("https://github.com/settings/tokens/new?description=Die%20Geile%20Insel&scopes=notifications,repo")),
                SmallButton("Entfernen", () => { s.GitHubToken = ""; s.Save(); gh.ResetToken(); Later(() => ShowPage("github")); }, true),
                SmallButton("Neu laden", () => { gh.Poke(); Later(() => ShowPage("github")); })));
            root.Children.Add(Card(c));
            root.Children.Add(Footer("Am einfachsten: GitHub CLI installieren und einmal „gh auth login“ ausführen – die Island nimmt dann deren Anmeldung, ohne dass du etwas eintragen musst. " +
                                     "Sonst einen klassischen Token mit „notifications“ erstellen (für private Repos zusätzlich „repo“). Fine-grained Tokens gehen für Läufe und PRs, aber nicht für Benachrichtigungen. " +
                                     "Der Token wird verschlüsselt gespeichert; die Island liest nur und fragt jede Minute, solange ein Lauf aktiv ist, sonst alle 5 Minuten."));

            root.Children.Add(Header("Anzeigen"));
            var a = new StackPanel();
            a.Children.Add(ToggleRow("Eigene Seite „GitHub“", s.Pages?.Contains("github") == true, v => SetIslandPage("github", v), out _));
            a.Children.Add(Divider());
            a.Children.Add(ToggleRow("Laufende CI-Läufe als Pille mit Ring", s.GitHubCiPill, v => { s.GitHubCiPill = v; s.Save(); }, out _));
            root.Children.Add(Card(a));

            root.Children.Add(Header("Als Hinweis melden"));
            var n = new StackPanel();
            foreach (var (k, label) in new[]
            {
                ("ci", "CI-Ergebnis (grün / rot)"), ("pr", "Deine PRs: Review, Konflikt, gemergt"), ("review", "Review-Anfragen an dich"),
                ("ownrelease", "Eigene Releases veröffentlicht"), ("comment", "Kommentare in Issues und PRs"), ("issue", "Neue Issues und PRs in beobachteten Repos"),
                ("release", "Releases beobachteter Repos"),
            })
            {
                if (n.Children.Count > 0) n.Children.Add(Divider());
                var kind = k;
                n.Children.Add(ToggleRow(label, s.GitHubAlerts.Contains(kind), v =>
                {
                    s.GitHubAlerts.Remove(kind);
                    if (v) s.GitHubAlerts.Add(kind);
                    s.Save();
                }, out _));
            }
            n.Children.Add(Divider());
            n.Children.Add(ButtonRow(
                SmallButton("Vorschau: CI-Lauf", () => host.TestApi("/test?event=github")),
                SmallButton("Vorschau: Seite", () => host.TestApi("/test?event=github&page=1"))));
            root.Children.Add(Card(n));
            root.Children.Add(Footer("Ausgeschaltete Arten erscheinen nur auf der Seite „GitHub“ (als Zähler). Mehrere Kommentare im selben Thread werden zusammengefasst, " +
                                     "höchstens ein Hinweis alle 5 Minuten pro Thread. Was du auf GitHub stummgeschaltet hast (Watch), bleibt auch hier still."));
        }

        void BuildFocus(StackPanel root)
        {
            root.Children.Add(Header("Fokus"));
            var c = new StackPanel();
            int[] mins = { 25, 50, 90, 0 };
            int sel = Array.IndexOf(mins, s.FocusMinutes);
            c.Children.Add(SegmentRow("Dauer", new[] { "25 min", "50 min", "90 min", "Ohne Ende" }, sel < 0 ? 0 : sel, i => { s.FocusMinutes = mins[i]; s.Save(); }));
            c.Children.Add(Divider());
            c.Children.Add(ToggleRow("Während einer Pomodoro-Fokusrunde automatisch an", s.FocusWithPomodoro, v => { s.FocusWithPomodoro = v; s.Save(); }, out _));
            c.Children.Add(Divider());
            c.Children.Add(ButtonRow(
                FilledSmall(host.FocusOn ? "Fokus beenden" : "Fokus starten", () => { host.ToggleFocus(); Later(() => ShowPage("focus")); }),
                SmallButton("Vorschau", () => host.TestApi("/test?event=focus&min=25&open=1"))));
            root.Children.Add(Card(c));
            root.Children.Add(Footer("Starten über die Kachel „Fokus“ in der Übersicht, ein Tastenkürzel (Einstellungen → Tastenkürzel) oder die lokale API (/focus?on=1&min=50). " +
                                     "Am Ende zeigt die Island, was du verpasst hast – antippen öffnet die Liste."));

            root.Children.Add(Header("Zurückhalten"));
            var h = new StackPanel();
            foreach (var (k, label) in new[]
            {
                ("message", "Nachrichten (auch Discord, Teams-Chat)"), ("download", "Downloads & Spiele"), ("github", "GitHub (außer CI-Ergebnissen)"),
                ("claude", "Claude ist fertig"), ("reminder", "Termine & Erinnerungen"), ("device", "Geräte"), ("copy", "Kopieren"), ("other", "Sonstiges"),
            })
            {
                if (h.Children.Count > 0) h.Children.Add(Divider());
                var kind = k;
                h.Children.Add(ToggleRow(label, s.FocusHold.Contains(kind), v =>
                {
                    s.FocusHold.Remove(kind);
                    if (v) s.FocusHold.Add(kind);
                    s.Save();
                }, out _));
            }
            root.Children.Add(Card(h));
            root.Children.Add(Footer("Immer durch kommen: Anrufe, Timer-Ende, Claude-Erlaubnisanfragen, Akku fast leer und CI-Ergebnisse. Laufende Dinge (Musik, Timer, CI-Pille) bleiben sichtbar."));
        }

        void BuildSystem(StackPanel root)
        {
            root.Children.Add(Header("Systemmonitor"));
            var c = new StackPanel();
            c.Children.Add(ToggleRow("Eigene Seite „System“", s.Pages?.Contains("system") == true, v => SetIslandPage("system", v), out _));
            c.Children.Add(Divider());
            c.Children.Add(ToggleRow("Warnen, wenn CPU oder Arbeitsspeicher eine Minute über 90 % liegen", s.SysWarn, v => { s.SysWarn = v; s.Save(); }, out _));
            c.Children.Add(Divider());
            c.Children.Add(ButtonRow(SmallButton("Seite öffnen", () => host.ShowSystem()), SmallButton("Vorschau: Warnung", () => host.TestApi("/test?event=system&high=1"))));
            root.Children.Add(Card(c));
            root.Children.Add(Footer("Zeigt CPU, Arbeitsspeicher, GPU-Last, Datenträger, Netzwerk und Laufzeit mit dem Verlauf der letzten 90 Sekunden. " +
                                     "Gemessen wird ohne Adminrechte und ohne Treiber – deshalb ohne Temperaturen. GPU, Datenträger und Netzwerk laufen nur, solange die Seite offen war."));
        }

        // ---- Werkzeuge (2.3, zweiter Teil) ----
        string lastFmToken;

        void BuildTools(StackPanel root)
        {
            // Terminal
            root.Children.Add(Header("Terminal"));
            var t = new StackPanel();
            t.Children.Add(ToggleRow("Eigene Seite „Terminal“", s.Pages?.Contains("terminal") == true, v => SetIslandPage("terminal", v), out _));
            t.Children.Add(Divider());
            t.Children.Add(SegmentRow("Shell", new[] { "PowerShell", "Eingabeaufforderung" }, s.TerminalShell == "cmd" ? 1 : 0, i => { s.TerminalShell = i == 1 ? "cmd" : "powershell"; s.Save(); }));
            t.Children.Add(Divider());
            t.Children.Add(ButtonRow(SmallButton("Öffnen", () => host.ShowTerminal(true)), SmallButton("Vorschau", () => host.TestApi("/test?event=terminal"))));
            root.Children.Add(Card(t));
            root.Children.Add(Footer("Startet im Benutzerordner, ohne Adminrechte. Die letzten 200 Zeilen und 20 Befehle bleiben nur im Speicher. Strg+C bricht ab, ↑/↓ blättert durch frühere Befehle, Esc gibt die Tastatur zurück."));

            // Ziehen & Ablegen
            root.Children.Add(Header("Dateien ziehen"));
            var d = new StackPanel();
            d.Children.Add(ToggleRow("Flächen „Teilen“ und „Umwandeln“ beim Ziehen auf die Island", s.DropTools, v => { s.DropTools = v; s.Save(); }, out _));
            d.Children.Add(Divider());
            d.Children.Add(ToggleRow("Schütteln beim Ziehen öffnet die Ablage am Mauszeiger", s.ShakeShelf, v => { s.ShakeShelf = v; s.Save(); }, out _));
            d.Children.Add(Divider());
            d.Children.Add(ToggleRow("Fläche „Aufs Handy“ (QR-Code, Download über das WLAN)", s.PhoneShare, v => { s.PhoneShare = v; s.Save(); }, out _));
            d.Children.Add(Divider());
            d.Children.Add(ButtonRow(SmallButton("Vorschau: Flächen", () => host.TestApi("/test?event=dropzones")),
                                     SmallButton("Vorschau: Umwandeln", () => host.TestApi("/test?event=convert")),
                                     SmallButton("Vorschau: Schütteln", () => host.TestApi("/test?event=shake")),
                                     SmallButton("Vorschau: Aufs Handy", () => host.TestApi("/test?event=phone"))));
            root.Children.Add(Card(d));
            root.Children.Add(Footer("Umwandeln in JPG, PNG, PDF (aus Bildern), ZIP oder „Kleiner“ (halbe Größe, JPG). Das Ergebnis liegt neben dem Original und in der Ablage. " +
                                     "„In der Nähe teilen“ öffnet den Teilen-Dialog von Windows. Schütteln = Datei festhalten und die Maus schnell hin und her bewegen. " +
                                     "„Aufs Handy“ zeigt einen QR-Code: Das Handy lädt die Datei direkt über das eigene WLAN, ohne Cloud. Der Link gilt 10 Minuten; beim ersten Mal fragt die Windows-Firewall."));

            // Spiegel
            root.Children.Add(Header("Spiegel"));
            var m = new StackPanel();
            m.Children.Add(ToggleRow("Eigene Seite „Spiegel“", s.Pages?.Contains("mirror") == true, v => SetIslandPage("mirror", v), out _));
            m.Children.Add(Divider());
            m.Children.Add(ButtonRow(SmallButton("Vorschau", () => host.TestApi("/test?event=mirror"))));
            root.Children.Add(Card(m));
            root.Children.Add(Footer("Gespiegeltes Kamerabild zum kurzen Prüfen vor einem Anruf. Die Kamera läuft nur, solange die Seite offen ist; nichts wird gespeichert. Die Vorschau zeigt ein Beispielbild."));

            // Teleprompter
            root.Children.Add(Header("Teleprompter"));
            var p = new StackPanel();
            var text = new TextBox
            {
                Text = s.PrompterText ?? "", FontSize = 13.5, FontFamily = Ui.TextFont, Foreground = Ui.White, Background = Brushes.Transparent,
                CaretBrush = Ui.White, SelectionBrush = BlueBrush, BorderThickness = new Thickness(0), AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                Height = 120, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(14, 10, 14, 10)
            };
            text.LostFocus += (o, e) => { s.PrompterText = text.Text; s.Save(); };
            p.Children.Add(text);
            p.Children.Add(Divider());
            double[] sizes = { 14, 17, 21, 26 };
            int si = Array.IndexOf(sizes, s.PrompterSize);
            p.Children.Add(SegmentRow("Schrift", new[] { "Klein", "Mittel", "Groß", "Riesig" }, si < 0 ? 1 : si, i => { s.PrompterSize = sizes[i]; s.Save(); }));
            p.Children.Add(Divider());
            p.Children.Add(ToggleRow("Folgt der Stimme (läuft nur, solange du sprichst)", s.PrompterVoice, v => { s.PrompterVoice = v; s.Save(); }, out _));
            p.Children.Add(Divider());
            p.Children.Add(ButtonRow(
                FilledSmall("Starten", () => { s.PrompterText = text.Text; s.Save(); host.ShowPrompter(true); }),
                SmallButton("Textdatei laden", () =>
                {
                    var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Text (*.txt;*.md)|*.txt;*.md|Alle Dateien|*.*" };
                    if (dlg.ShowDialog(this) == true)
                    {
                        try { text.Text = System.IO.File.ReadAllText(dlg.FileName); s.PrompterText = text.Text; s.Save(); }
                        catch (Exception ex) { Program.Log(ex); }
                    }
                }),
                SmallButton("Vorschau", () => host.TestApi("/test?event=prompter"))));
            root.Children.Add(Card(p));
            root.Children.Add(Footer("Die Island wird breit, der Text läuft direkt unter der Kamera nach oben und bleibt auch über Vollbild sichtbar. " +
                                     "+/− ändert das Tempo, ein Klick auf den Text hält an (danach geht auch die Leertaste). Starten auch über die Kachel oder ein Tastenkürzel."));

            CountdownSection(root);   // SetupExtras.cs

            // Mauszeiger
            root.Children.Add(Header("Mauszeiger-Effekt"));
            var f = new StackPanel();
            string[] fx = { "", "radar", "glow", "particles" };
            int fi = Array.IndexOf(fx, s.PointerFx ?? "");
            f.Children.Add(SegmentRow("Effekt", new[] { "Aus", "Radar", "Leuchten", "Partikel" }, fi < 0 ? 0 : fi, i => { s.PointerFx = fx[i]; s.Save(); host.PointerFxChanged(); }));
            f.Children.Add(Divider());
            f.Children.Add(ButtonRow(SmallButton("Vorschau: Radar", () => host.TestApi("/test?event=pointerfx&mode=radar")),
                                     SmallButton("Leuchten", () => host.TestApi("/test?event=pointerfx&mode=glow")),
                                     SmallButton("Partikel", () => host.TestApi("/test?event=pointerfx&mode=particles"))));
            root.Children.Add(Card(f));
            root.Children.Add(Footer("Nur wenn die Maus höchstens 60 px von der Island entfernt ist, nie über Vollbild. Klicks gehen durch den Effekt hindurch."));

            // App-Profile
            root.Children.Add(Header("App-Profile"));
            var pr = new StackPanel();
            pr.Children.Add(ToggleRow("Profile verwenden", s.ProfilesOn, v => { s.ProfilesOn = v; s.Save(); }, out _));
            foreach (var prof in s.Profiles)
            {
                var pf = prof;
                pr.Children.Add(Divider());
                string what = (string.IsNullOrEmpty(pf.FirstPage) ? "" : "Startseite „" + pf.FirstPage + "“") +
                              (pf.Hold?.Count > 0 ? (string.IsNullOrEmpty(pf.FirstPage) ? "" : " · ") + "hält Hinweise zurück" : "");
                pr.Children.Add(ToggleRow(pf.Name + (what.Length > 0 ? "  –  " + what : ""), pf.On, v => { pf.On = v; s.Save(); }, out _));
                var apps = Field(string.Join(", ", pf.Apps ?? new List<string>()), 13, false);
                apps.LostFocus += (o, e) => { pf.Apps = apps.Text.Split(',', ';').Select(x => x.Trim().Replace(".exe", "")).Where(x => x.Length > 0).ToList(); s.Save(); };
                pr.Children.Add(PlainField("Apps", apps));
            }
            pr.Children.Add(Divider());
            pr.Children.Add(ButtonRow(SmallButton("Vorschau: Coding", () => host.TestApi("/test?event=profile&name=Coding")),
                                      SmallButton("Vorschläge zurücksetzen", () => { s.Profiles = AppProfile.Defaults(); s.Save(); Later(() => ShowPage("tools")); })));
            root.Children.Add(Card(pr));
            root.Children.Add(Footer("Ist eine der Apps 3 Sekunden lang vorne, gilt ihr Profil: Die Island öffnet beim Antippen mit dieser Seite und hält Hinweise zurück wie beim Fokus. " +
                                     "Apps als Programmnamen ohne .exe, mit Komma getrennt. Die drei Vorschläge sind vorbereitet, aber aus."));

            // Ruhe-Player
            root.Children.Add(Header("Ruhe-Player"));
            var r = new StackPanel();
            r.Children.Add(ToggleRow("Großes Cover und Uhr, wenn Musik läuft und niemand am PC ist", s.IdlePlayer, v => { s.IdlePlayer = v; s.Save(); }, out _));
            r.Children.Add(Divider());
            int[] mins = { 1, 3, 5, 10 };
            int mi = Array.IndexOf(mins, s.IdlePlayerMinutes);
            r.Children.Add(SegmentRow("Nach", new[] { "1 min", "3 min", "5 min", "10 min" }, mi < 0 ? 1 : mi, i => { s.IdlePlayerMinutes = mins[i]; s.Save(); }));
            r.Children.Add(Divider());
            r.Children.Add(ButtonRow(SmallButton("Vorschau (3 s)", () => host.TestApi("/test?event=idleplayer"))));
            root.Children.Add(Card(r));
            root.Children.Add(Footer("Nie über Spielen oder Videos im Vollbild. Jede Maus- oder Tastatureingabe blendet ihn sofort aus. Windows erlaubt keinen eigenen Sperrbildschirm – das hier ist der Ersatz."));

            // Last.fm
            root.Children.Add(Header("Last.fm"));
            var l = new StackPanel();
            l.Children.Add(ToggleRow("Gehörte Titel scrobbeln", s.LastFmOn, v => { s.LastFmOn = v; s.Save(); }, out _));
            l.Children.Add(Divider());
            l.Children.Add(StatusText(!string.IsNullOrEmpty(s.LastFmSession) ? "Angemeldet als " + s.LastFmUser + "."
                : lastFmToken != null ? "Im Browser bestätigen, dann „Anmeldung abschließen“."
                : "Nicht angemeldet. Erst eigenen API-Schlüssel erstellen und hier eintragen."));
            l.Children.Add(Divider());
            var lk = Field(s.LastFmKey ?? "", 14, false);
            l.Children.Add(PlainField("API-Schlüssel", lk));
            l.Children.Add(Divider());
            var ls = new PasswordBox
            {
                Password = s.LastFmSecret ?? "", FontSize = 14, Foreground = Ui.White, Background = Brushes.Transparent, CaretBrush = Ui.White,
                SelectionBrush = BlueBrush, BorderThickness = new Thickness(0), VerticalAlignment = VerticalAlignment.Center,
            };
            l.Children.Add(PlainField("Geheimnis", ls));
            l.Children.Add(Divider());
            void SaveKeys() { s.LastFmKey = lk.Text.Trim(); s.LastFmSecret = ls.Password.Trim(); s.Save(); }
            l.Children.Add(ButtonRow(
                lastFmToken == null
                    ? FilledSmall("Im Browser anmelden", async () =>
                    {
                        SaveKeys();
                        try
                        {
                            lastFmToken = await LastFm.GetTokenAsync(s.LastFmKey, s.LastFmSecret);
                            IslandWindow.Open(LastFm.AuthUrl(s.LastFmKey, lastFmToken));
                        }
                        catch (Exception ex) { Program.Log(ex); lastFmToken = null; }
                        Later(() => ShowPage("tools"));
                    })
                    : FilledSmall("Anmeldung abschließen", async () =>
                    {
                        try
                        {
                            var (sk, user) = await LastFm.GetSessionAsync(s.LastFmKey, s.LastFmSecret, lastFmToken);
                            s.LastFmSession = sk; s.LastFmUser = user; s.LastFmOn = true; s.Save();
                        }
                        catch (Exception ex) { Program.Log(ex); }
                        lastFmToken = null;
                        Later(() => ShowPage("tools"));
                    }),
                SmallButton("Schlüssel erstellen", () => IslandWindow.Open("https://www.last.fm/api/account/create")),
                SmallButton("Abmelden", () => { s.LastFmSession = ""; s.LastFmUser = ""; lastFmToken = null; s.Save(); Later(() => ShowPage("tools")); }, true),
                SmallButton("Vorschau", () => host.TestApi("/test?event=lastfm"))));
            root.Children.Add(Card(l));
            root.Children.Add(Footer("Den API-Schlüssel legst du selbst bei Last.fm an (Name z. B. „Die Geile Insel“, Rückruf-Adresse leer lassen). Angemeldet wird im eigenen Browser. " +
                                     "Geheimnis und Sitzung werden verschlüsselt gespeichert. Gescrobbelt wird ein Titel über 30 s nach der Hälfte oder nach 4 Minuten; gesendet werden nur Interpret, Titel, Dauer und Zeitpunkt."));

            // Testfunktionen
            root.Children.Add(Header("Testfunktionen"));
            var x = new StackPanel();
            x.Children.Add(ToggleRow("App-Bubbles (Test)", s.AppBubbles, v => { s.AppBubbles = v; s.Save(); host.BubblesChanged(); }, out _));
            x.Children.Add(Divider());
            x.Children.Add(ButtonRow(SmallButton("Vorschau (Demo)", () => host.TestApi("/test?event=bubbles&hover=1"))));
            root.Children.Add(Card(x));
            root.Children.Add(Footer("Nur eine Demo, noch nicht fertig – standardmäßig aus. Offene Fenster erscheinen als kleine Kreise links und rechts neben der kleinen Island " +
                                     "(je höchstens 3); Maus darüber zeigt eine Live-Vorschau, antippen holt das Fenster nach vorne. Aus bei großer Island, Vollbild und im Ecken-Modus."));
        }
    }
}
