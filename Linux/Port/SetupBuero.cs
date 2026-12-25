using System;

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
    /// <summary>Gruppe „Büro“ auf der Einstellungsseite Claude: Seite in der Insel, Verhalten, Fenster am Bildschirmrand, Signale.</summary>
    public partial class SetupWindow
    {
        void BuildOffice(StackPanel root)
        {
            void Changed() { s.Save(); host.OfficeChanged(); }

            root.Children.Add(Header("Büro"));
            var of = new StackPanel();
            of.Children.Add(ToggleRow("Büro als Seite in der Insel", s.Pages?.Contains("office") == true, v => SetIslandPage("office", v), out _));
            of.Children.Add(Divider());
            of.Children.Add(ToggleRow("Claude antippen öffnet das Büro", s.OfficeOnTap, v => { s.OfficeOnTap = v; Apply(); }, out _));
            of.Children.Add(Divider());
            of.Children.Add(ToggleRow("Von selbst öffnen, wenn jemand deine Erlaubnis braucht", s.OfficeOnPermission, v => { s.OfficeOnPermission = v; Apply(); }, out _));
            of.Children.Add(Divider());
            of.Children.Add(ToggleRow("Fertige Chats stellen sich an", s.OfficeQueue, v => { s.OfficeQueue = v; Changed(); }, out _));
            of.Children.Add(Divider());
            of.Children.Add(ButtonRow(SmallButton("Beispiel ansehen", host.OfficeDemo),
                                      SmallButton("Büro öffnen", host.ShowOffice)));
            root.Children.Add(Card(of));
            root.Children.Add(Footer("Jeder Chat von Claude Code ist ein Mitarbeiter. Holt er sich Subagents dazu, bekommt er ein eigenes Büro und ist dort der Boss. " +
                                     "Braucht jemand deine Erlaubnis, kommt er nach vorne und fragt, antippen öffnet den Chat. " +
                                     "Fertige Chats stellen sich vor deinem Büro an, antippen lässt sie zeigen, was sie gemacht haben. " +
                                     "Geh mit der Maus über eine Figur, dann steht da, was sie gerade macht. Alles bleibt auf deinem PC."));

            // Die drei Signale für Subagents und genaue Fragen kamen mit 2.6 dazu; wer schon verbunden war, hat sie noch nicht
            if (!ClaudeTracker.HooksInstalled() || ClaudeTracker.HooksComplete()) return;
            var sg = new StackPanel();
            var info = StatusText("Für Subagents und genaue Fragen fehlen noch drei Signale von Claude Code.");
            sg.Children.Add(info);
            sg.Children.Add(Divider());
            sg.Children.Add(ButtonRow(FilledSmall("Signale eintragen", () =>
            {
                var err = ClaudeTracker.InstallHooks();
                info.Text = err == null ? "Eingetragen ✓ – gilt für Chats, die du ab jetzt startest." : "Fehler: " + err;
            })));
            root.Children.Add(Card(sg));
            root.Children.Add(Footer("Der Knopf ergänzt die Datei .claude\\settings.json in deinem Benutzerordner. Damit meldet Claude Code, wann ein Subagent startet, " +
                                     "wann er fertig ist und wofür eine Erlaubnis gebraucht wird. Deine eigenen Einträge bleiben, wie sie sind."));
        }
    }
}
