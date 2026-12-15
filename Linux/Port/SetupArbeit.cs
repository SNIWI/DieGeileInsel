using System;
using System.Collections.Generic;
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
    /// <summary>Einstellungsseiten „GitHub“, „Fokus“ und „Systemmonitor“ (Version 2.3).</summary>
    public sealed partial class SetupWindow
    {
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
    }
}
