using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace DynamicIsland
{
    public enum MessageBoxButton { OK, OKCancel, YesNoCancel, YesNo }
    public enum MessageBoxImage { None, Information, Warning, Error, Question }
    public enum MessageBoxResult { None, OK, Cancel, Yes, No }

    /// <summary>Hilfen, um asynchrone Avalonia-Dialoge wie die WPF-Dialoge synchron zu benutzen (eigene Nachrichtenschleife).</summary>
    static class SyncWait
    {
        public static T Run<T>(Task<T> task)
        {
            if (task.IsCompleted) return task.Result;
            var frame = new DispatcherFrame();
            task.ContinueWith(_ => Dispatcher.UIThread.Post(() => frame.Continue = false));
            Dispatcher.UIThread.PushFrame(frame);
            return task.IsCompletedSuccessfully ? task.Result : default;
        }

        public static TopLevel Top(Visual owner)
        {
            if (owner != null) { var t = TopLevel.GetTopLevel(owner); if (t != null) return t; }
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
                return d.Windows.FirstOrDefault(w => w.IsActive) ?? d.MainWindow;
            return null;
        }

        /// <summary>WPF-Filter „Bilder|*.jpg;*.png|Alle Dateien|*.*“ → Avalonia-Dateitypen.</summary>
        public static List<FilePickerFileType> Filters(string filter)
        {
            var list = new List<FilePickerFileType>();
            if (string.IsNullOrWhiteSpace(filter)) return list;
            var parts = filter.Split('|');
            for (int i = 0; i + 1 < parts.Length; i += 2)
                list.Add(new FilePickerFileType(parts[i]) { Patterns = parts[i + 1].Split(';').Select(p => p.Trim()).ToList() });
            return list;
        }
    }

    public class OpenFileDialog
    {
        public string Title { get; set; } = "Datei öffnen";
        public string Filter { get; set; }
        public bool Multiselect { get; set; }
        public string FileName { get; set; } = "";
        public string[] FileNames { get; private set; } = Array.Empty<string>();
        public string InitialDirectory { get; set; }

        public bool? ShowDialog(Visual owner = null)
        {
            var top = SyncWait.Top(owner);
            if (top == null) return false;
            var files = SyncWait.Run(top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = Title, AllowMultiple = Multiselect, FileTypeFilter = SyncWait.Filters(Filter),
            }));
            var paths = files?.Select(f => f.TryGetLocalPath()).Where(p => p != null).ToArray() ?? Array.Empty<string>();
            if (paths.Length == 0) return false;
            FileNames = paths;
            FileName = paths[0];
            return true;
        }
    }

    public class SaveFileDialog
    {
        public string Title { get; set; } = "Speichern";
        public string Filter { get; set; }
        public string FileName { get; set; } = "";
        public string DefaultExt { get; set; }

        public bool? ShowDialog(Visual owner = null)
        {
            var top = SyncWait.Top(owner);
            if (top == null) return false;
            var f = SyncWait.Run(top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = Title, SuggestedFileName = System.IO.Path.GetFileName(FileName), DefaultExtension = DefaultExt, FileTypeChoices = SyncWait.Filters(Filter),
            }));
            var p = f?.TryGetLocalPath();
            if (p == null) return false;
            FileName = p;
            return true;
        }
    }

    public class OpenFolderDialog
    {
        public string Title { get; set; } = "Ordner wählen";
        public string FolderName { get; set; } = "";

        public bool? ShowDialog(Visual owner = null)
        {
            var top = SyncWait.Top(owner);
            if (top == null) return false;
            var dirs = SyncWait.Run(top.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = Title }));
            var p = dirs?.FirstOrDefault()?.TryGetLocalPath();
            if (p == null) return false;
            FolderName = p;
            return true;
        }
    }

    /// <summary>Kleines Meldungsfenster im Stil der Einstellungen (gleiche Schnittstelle wie WPF).</summary>
    public static class MessageBox
    {
        public static MessageBoxResult Show(string text) => Show(null, text, "Die Geile Insel", MessageBoxButton.OK, MessageBoxImage.None);
        public static MessageBoxResult Show(string text, string caption) => Show(null, text, caption, MessageBoxButton.OK, MessageBoxImage.None);
        public static MessageBoxResult Show(string text, string caption, MessageBoxButton b) => Show(null, text, caption, b, MessageBoxImage.None);
        public static MessageBoxResult Show(string text, string caption, MessageBoxButton b, MessageBoxImage i) => Show(null, text, caption, b, i);
        public static MessageBoxResult Show(Window owner, string text, string caption, MessageBoxButton b, MessageBoxImage i)
        {
            var result = MessageBoxResult.None;
            var w = new Window
            {
                Title = caption ?? "", Width = 400, SizeToContent = SizeToContent.Height, CanResize = false,
                WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x1E)),
            };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Margin = new Thickness(0, 16, 0, 0) };
            void Add(string label, MessageBoxResult r, bool primary)
            {
                var btn = new Button { Content = label, MinWidth = 84, HorizontalContentAlignment = HorizontalAlignment.Center };
                if (primary) btn.Classes.Add("accent");
                btn.Click += (s, e) => { result = r; w.Close(); };
                buttons.Children.Add(btn);
            }
            switch (b)
            {
                case MessageBoxButton.OK: Add("OK", MessageBoxResult.OK, true); break;
                case MessageBoxButton.OKCancel: Add("Abbrechen", MessageBoxResult.Cancel, false); Add("OK", MessageBoxResult.OK, true); break;
                case MessageBoxButton.YesNo: Add("Nein", MessageBoxResult.No, false); Add("Ja", MessageBoxResult.Yes, true); break;
                case MessageBoxButton.YesNoCancel: Add("Abbrechen", MessageBoxResult.Cancel, false); Add("Nein", MessageBoxResult.No, false); Add("Ja", MessageBoxResult.Yes, true); break;
            }
            w.Content = new StackPanel
            {
                Margin = new Thickness(22, 20, 22, 18),
                Children =
                {
                    new TextBlock { Text = text ?? "", TextWrapping = TextWrapping.Wrap, FontSize = 14, Foreground = Brushes.White },
                    buttons,
                },
            };
            var frame = new DispatcherFrame();
            w.Closed += (s, e) => frame.Continue = false;
            if (owner != null) w.Show(owner); else w.Show();
            Dispatcher.UIThread.PushFrame(frame);
            if (result == MessageBoxResult.None) result = b == MessageBoxButton.YesNo ? MessageBoxResult.No : MessageBoxResult.Cancel;
            return result;
        }
    }
}
