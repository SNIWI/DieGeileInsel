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
    public partial class SetupWindow
    {
        /// <summary>Werkzeuge › App-Profile und Ruhe-Player (Port).</summary>
        void ProfileAndIdleSections(StackPanel root)
        {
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
                apps.LostFocus += (o, e) => { pf.Apps = apps.Text.Split(',', ';').Select(x => x.Trim()).Where(x => x.Length > 0).ToList(); s.Save(); };
                pr.Children.Add(PlainField("Apps", apps));
            }
            pr.Children.Add(Divider());
            pr.Children.Add(ButtonRow(SmallButton("Vorschau: Coding", () => host.TestApi("/test?event=profile&name=Coding")),
                                      SmallButton("Vorschläge zurücksetzen", () => { s.Profiles = AppProfile.Defaults(); s.Save(); Later(() => ShowPage("tools")); })));
            root.Children.Add(Card(pr));
            root.Children.Add(Footer("Ist eine der Apps 3 Sekunden lang vorne, gilt ihr Profil: Die Island öffnet beim Antippen mit dieser Seite und hält Hinweise zurück wie beim Fokus. " +
                                     "Apps mit Komma getrennt: unter macOS der App-Name (z. B. „Safari“), unter Linux der Programmname (z. B. „firefox“, nur X11). Die drei Vorschläge sind vorbereitet, aber aus."));

            // Ruhe-Player
            root.Children.Add(Header("Ruhe-Player"));
            var r = new StackPanel();
            r.Children.Add(ToggleRow("Großes Cover und Uhr, wenn Musik läuft und niemand am Rechner ist", s.IdlePlayer, v => { s.IdlePlayer = v; s.Save(); }, out _));
            r.Children.Add(Divider());
            int[] mins = { 1, 3, 5, 10 };
            int mi = Array.IndexOf(mins, s.IdlePlayerMinutes);
            r.Children.Add(SegmentRow("Nach", new[] { "1 min", "3 min", "5 min", "10 min" }, mi < 0 ? 1 : mi, i => { s.IdlePlayerMinutes = mins[i]; s.Save(); }));
            r.Children.Add(Divider());
            r.Children.Add(ButtonRow(SmallButton("Vorschau (3 s)", () => host.TestApi("/test?event=idleplayer"))));
            root.Children.Add(Card(r));
            root.Children.Add(Footer("Nie über Spielen oder Videos im Vollbild. Jede Maus- oder Tastatureingabe blendet ihn sofort aus. Unter Linux nur mit X11."));

        }
    }
}
