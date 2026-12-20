using System;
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
    /// <summary>Einstellungsseite „Werkzeuge“ im Port: Terminal, Aufs Handy, Teleprompter, Countdown, Last.fm.
    /// Unter Windows zusätzlich Umwandeln, Schütteln, Spiegel, Mauszeiger, Profile, Ruhe-Player.</summary>
    public partial class SetupWindow
    {
        string lastFmToken;

        void BuildTools(StackPanel root)
        {
            // Terminal
            root.Children.Add(Header("Terminal"));
            var t = new StackPanel();
            t.Children.Add(ToggleRow("Eigene Seite „Terminal“", s.Pages?.Contains("terminal") == true, v => SetIslandPage("terminal", v), out _));
            t.Children.Add(Divider());
            t.Children.Add(ButtonRow(SmallButton("Öffnen", () => host.ShowTerminal(true)), SmallButton("Vorschau", () => host.TestApi("/test?event=terminal"))));
            root.Children.Add(Card(t));
            root.Children.Add(Footer("Startet im Benutzerordner mit der Shell des Systems (macOS zsh, Linux bash), ohne Adminrechte. Die letzten 200 Zeilen und 20 Befehle bleiben nur im Speicher. Strg+C bricht ab, ↑/↓ blättert durch frühere Befehle, Esc gibt die Tastatur zurück."));


            // Dateien ziehen
            root.Children.Add(Header("Dateien ziehen"));
            var d = new StackPanel();
            d.Children.Add(ToggleRow("Dateien auf die Island ziehen öffnet „Umwandeln“ (JPG, PNG, PDF, ZIP, Kleiner)", s.DropTools, v => { s.DropTools = v; s.Save(); }, out _));
            d.Children.Add(Divider());
            d.Children.Add(ToggleRow("„Aufs Handy“ (QR-Code, Download über das WLAN)", s.PhoneShare, v => { s.PhoneShare = v; s.Save(); }, out _));
            d.Children.Add(Divider());
            // Unter Linux (X11) nimmt Avalonia keine Dateien aus anderen Programmen an – darum auch per Dateiauswahl
            string[] PickFiles()
            {
                var dlg = new OpenFileDialog { Title = "Dateien wählen", Multiselect = true };
                return dlg.ShowDialog(this) == true ? dlg.FileNames : Array.Empty<string>();
            }
            d.Children.Add(ButtonRow(
                SmallButton("Umwandeln: Datei wählen …", () => { var f = PickFiles(); if (f.Length > 0) host.ShowConvert(f); }),
                SmallButton("Aufs Handy: Datei wählen …", () => { var f = PickFiles(); if (f.Length > 0) host.ShowPhoneShare(f); })));
            d.Children.Add(Divider());
            d.Children.Add(ButtonRow(SmallButton("Vorschau: Umwandeln", () => host.TestApi("/test?event=convert")), SmallButton("Vorschau: Aufs Handy", () => host.TestApi("/test?event=phone"))));
            root.Children.Add(Card(d));
            root.Children.Add(Footer("Gilt, wenn Obsidian die Datei nicht übernimmt. Das Ergebnis liegt neben dem Original und in der Ablage; HEIC kann der Port nicht lesen. Das Handy muss im selben WLAN sein; der Link gilt 10 Minuten und nur für diese Dateien. Die Firewall kann beim ersten Mal nachfragen."));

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
            p.Children.Add(ButtonRow(
                FilledSmall("Starten", () => { s.PrompterText = text.Text; s.Save(); host.ShowPrompter(true); }),
                SmallButton("Textdatei laden", () =>
                {
                    var dlg = new OpenFileDialog { Filter = "Text (*.txt;*.md)|*.txt;*.md|Alle Dateien|*.*" };
                    if (dlg.ShowDialog(this) == true)
                    {
                        try { text.Text = System.IO.File.ReadAllText(dlg.FileName); s.PrompterText = text.Text; s.Save(); }
                        catch (Exception ex) { Program.Log(ex); }
                    }
                }),
                SmallButton("Vorschau", () => host.TestApi("/test?event=prompter"))));
            root.Children.Add(Card(p));
            root.Children.Add(Footer("Die Island wird breit, der Text läuft direkt unter der Kamera nach oben . " +
                                     "+/− ändert das Tempo, ein Klick auf den Text hält an (danach geht auch die Leertaste). Starten auch über die Kachel oder ein Tastenkürzel."));
            CountdownSection(root);   // SetupExtras.cs
            ProfileAndIdleSections(root);   // SetupProfile.cs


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

        }
    }
}
