using System;
using System.Collections.Generic;
using System.IO;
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
    /// <summary>Einstellungen › Allgemein: Einstellungen in eine Datei speichern und wieder laden (Services/Sicherung.cs).</summary>
    public partial class SetupWindow
    {
        static string UndoPath => System.IO.Path.Combine(Program.DataDir, "vor-dem-laden.json");
        BackupFile loaded;
        readonly HashSet<string> loadGroups = new HashSet<string>();
        bool backupDays;
        string backupNote;

        void BackupSection(StackPanel root)
        {
            root.Children.Add(Header("Einstellungen sichern"));
            root.Children.Add(Rows(
                TextButtonRow("Einstellungen in eine Datei speichern", "Aussehen, Farben, Seiten, Katzen, Tastenkürzel, Countdowns", "Speichern …", SaveBackup),
                TextToggleRow("Meine Tage mitspeichern", "Geburtstage, Namen anderer Personen und deine Feiertage", backupDays, v => backupDays = v),
                TextButtonRow("Einstellungen aus Datei laden", null, "Laden …", LoadBackup)));

            if (loaded != null)
            {
                var rows = new List<Control> { TextRow("Sicherung vom " + loaded.At.ToString("dd.MM.yyyy") + ", Version " + loaded.Version, "Such dir aus, was übernommen wird", null) };
                foreach (var g in Backup.Groups.Where(g => Backup.Has(loaded, g.Key)))
                {
                    var key = g.Key;
                    rows.Add(ToggleRow(g.Title, loadGroups.Contains(key), v => { if (v) loadGroups.Add(key); else loadGroups.Remove(key); }, out _));
                }
                rows.Add(ButtonRow(SmallButton("Übernehmen", ApplyBackup), SmallButton("Abbrechen", () => { loaded = null; backupNote = null; Refill(); })));
                var card = Rows(rows.ToArray());
                card.Margin = new Thickness(0, 10, 0, 0);
                root.Children.Add(card);
                root.Children.Add(Footer("Der bisherige Stand wird vorher gesichert, „Rückgängig“ holt ihn zurück."));
            }
            else if (File.Exists(UndoPath))
            {
                var card = Rows(TextButtonRow("Letztes Laden", "Stellt die Einstellungen von " + File.GetLastWriteTime(UndoPath).ToString("dd.MM.yyyy, HH:mm") + " wieder her", "Rückgängig", UndoBackup));
                card.Margin = new Thickness(0, 10, 0, 0);
                root.Children.Add(card);
            }
            if (backupNote != null)
            {
                var t = Ui.Text(backupNote, 12.5, Ui.White, false);
                t.TextWrapping = TextWrapping.Wrap;
                t.Margin = new Thickness(6, 8, 6, 0);
                root.Children.Add(t);
            }
            root.Children.Add(Footer("Passwörter, Zugänge, Kalender-Adressen und Verläufe kommen nie in die Datei. Auf dem neuen PC meldest du dich bei Spotify, Discord und GitHub einmal neu an."));
        }

        void Refill() => Later(() => ShowPage("general"));

        void SaveBackup()
        {
            var dlg = new SaveFileDialog { Title = "Einstellungen speichern", Filter = "Sicherung|*.json", FileName = "DieGeileInsel-Einstellungen-" + DateTime.Now.ToString("yyyy-MM-dd") + ".json" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                File.WriteAllText(dlg.FileName, Backup.Export(s, backupDays, UpdateService.CurrentText, DateTime.Now));
                backupNote = "Gespeichert: " + System.IO.Path.GetFileName(dlg.FileName);
            }
            catch (Exception ex) { Program.Log(ex); backupNote = "Speichern hat nicht geklappt. Wähle einen anderen Ordner."; }
            Refill();
        }

        void LoadBackup()
        {
            var dlg = new OpenFileDialog { Title = "Einstellungen laden", Filter = "Sicherung|*.json|Alle Dateien|*.*" };
            if (dlg.ShowDialog(this) == true) OpenBackup(dlg.FileName);
        }

        internal void OpenBackup(string path)
        {
            loaded = null;
            try
            {
                if (new FileInfo(path).Length > 60 * 1024 * 1024) backupNote = "Das ist keine Sicherung der Geilen Insel.";
                else { loaded = Backup.Read(File.ReadAllText(path), out var error); backupNote = error; }
            }
            catch (Exception ex) { Program.Log(ex); backupNote = "Die Datei lässt sich nicht lesen."; }
            loadGroups.Clear();
            if (loaded != null) foreach (var g in Backup.Groups) loadGroups.Add(g.Key);
            Refill();
        }

        internal void ApplyBackup()
        {
            if (loaded == null) return;
            if (loadGroups.Count == 0) { backupNote = "Wähle mindestens einen Bereich aus."; Refill(); return; }
            try { File.WriteAllText(UndoPath, Backup.Snapshot(s, UpdateService.CurrentText, DateTime.Now)); }
            catch (Exception ex) { Program.Log(ex); backupNote = "Der bisherige Stand ließ sich nicht sichern, deshalb wurde nichts geändert."; Refill(); return; }
            Take(loaded, loadGroups);
            loaded = null;
            backupNote = "Übernommen.";
            Refill();
        }

        internal void UndoBackup()
        {
            try
            {
                var f = Backup.Read(File.ReadAllText(UndoPath), out var error);
                if (f == null) backupNote = error;
                else
                {
                    if (f.Exact) { Backup.Restore(f, s); host.SettingsReplaced(); }
                    else Take(f, Backup.Groups.Select(g => g.Key).ToList());   // Datei aus einer Vorabversion von 2.6
                    File.Delete(UndoPath);
                    backupNote = "Der alte Stand ist zurück.";
                }
            }
            catch (Exception ex) { Program.Log(ex); backupNote = "Rückgängig hat nicht geklappt."; }
            Refill();
        }

        void Take(BackupFile f, ICollection<string> groups)
        {
            Backup.Apply(f, s, groups, System.IO.Path.Combine(Program.DataDir, "Katzen"));
            host.SettingsReplaced();
        }

        // ---------------- Zeilen mit kleiner Erklärung ----------------
        static Control TextRow(string title, string sub, Control right)
        {
            var g = new Grid { MinHeight = 48, Margin = new Thickness(16, 6, 12, 6) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var t = Ui.Text(title, 14.5, Ui.White, false);
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(t);
            if (sub != null)
            {
                var u = Ui.Text(sub, 12, Ui.Dim, false);
                u.TextWrapping = TextWrapping.Wrap;
                u.Margin = new Thickness(0, 2, 12, 0);
                texts.Children.Add(u);
            }
            g.Children.Add(texts);
            if (right != null) { right.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(right, 1); g.Children.Add(right); }
            return g;
        }

        static Control TextButtonRow(string title, string sub, string button, Action click) => TextRow(title, sub, SmallButton(button, click));

        static Control TextToggleRow(string title, string sub, bool value, Action<bool> changed)
        {
            return TextRow(title, sub, new AppleSwitch(value, changed));
        }
    }
}
