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
    /// <summary>Einstellungen › Freie Tage und der Abschnitt „Später erinnern“ auf der Seite Hinweise.</summary>
    public partial class SetupWindow
    {
        void BuildFree(StackPanel root)
        {
            void Again() => Later(() => ShowPage("free"));
            bool known = FreeDays.Known(s.FreeLand);

            root.Children.Add(Header("Freie Tage"));
            Border pick = null;
            pick = SmallButton((known ? FreeDays.LandName(s.FreeLand) : "Auswählen") + " ▾", () =>
            {
                var cm = new ContextMenu { PlacementTarget = pick, Placement = PlacementMode.Bottom };
                void Item(string name, string key)
                {
                    var mi = new MenuItem { Header = name, IsCheckable = true, IsChecked = key == s.FreeLand };
                    mi.Click += (o, e) => { s.FreeLand = key; s.Save(); Again(); };
                    cm.Items.Add(mi);
                }
                foreach (var (key, name) in FreeDays.Lands) Item(name, key);
                cm.Items.Add(new Separator());
                Item("Nichts anzeigen", "");
                cm.Open(cm.PlacementTarget);
            });
            root.Children.Add(Rows(
                TextRow("Bundesland", known ? null : "Vorher zeigt die Island hier nichts an", pick),
                ToggleRow("„Morgen frei“ zeigen", s.FreeRing, v => { s.FreeRing = v; s.Save(); }, out _),
                TextToggleRow("Schulferien", "Lädt die Termine einmal im Monat aus dem Internet", s.FreeSchool, v => { s.FreeSchool = v; s.Save(); }),
                ToggleRow("Brückentage vorschlagen", s.FreeBridge, v => { s.FreeBridge = v; s.Save(); }, out _),
                ToggleRow("Eigene Seite „Freie Tage“", s.Pages?.Contains("freedays") == true, v => SetIslandPage("freedays", v), out _),
                ButtonRow(SmallButton("Vorschau: Hinweis", () => host.TestApi("/test?event=free&alert=1")),
                          SmallButton("Seite öffnen", () => host.ShowFreeDays()))));
            root.Children.Add(Footer("Feiertage berechnet die Insel selbst, ohne Internet, und am Tag davor steht ab 15 Uhr ein grüner Ring neben der Island, um 18 Uhr kommt einmal ein Hinweis. " +
                                     "Schulferien liefert der freie Dienst OpenHolidays (openholidaysapi.org), er erfährt nur dein Bundesland. " +
                                     "Feiertage, die nur in einzelnen Gemeinden gelten, fehlen. Mariä Himmelfahrt gilt in Bayern nur in den meisten Gemeinden."));
        }

        void SnoozeSection(StackPanel root)
        {
            root.Children.Add(Header("Später erinnern"));
            root.Children.Add(Rows(
                ToggleRow("Hinweise von heute merken", s.HintLog, v => host.SetHintLog(v), out _),
                ToggleRow("Eigene Seite „Hinweise“", s.Pages?.Contains("hints") == true, v => SetIslandPage("hints", v), out _),
                ButtonRow(SmallButton("Vorschau", () => host.TestApi("/test?event=snooze&kind=cal&hover=1&mute=1")), SmallButton("Seite öffnen", () => host.ShowHints()))));
            root.Children.Add(Footer("Geh mit der Maus auf einen Hinweis und tippe auf den Mond: Er kommt in 10 Minuten, in einer Stunde oder morgen um 9 Uhr wieder. " +
                                     "Das geht bei Terminen, Nachrichten, Downloads, GitHub, Claude und deinen Tagen. " +
                                     "Geschlummertes liegt verschlüsselt auf diesem PC. Die Liste von heute steht nur im Arbeitsspeicher und ist nach dem Beenden weg; Nachrichten stehen nur darin, wenn der Nachrichten-Verlauf an ist."));
        }
    }
}
