using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>
    /// Seite „Terminal“: kurze Befehle in PowerShell oder cmd, direkt in der Island. Jeder Befehl läuft als eigener
    /// Prozess ohne Adminrechte im aktuellen Ordner; „cd“ merkt sich die Island selbst. Höchstens 200 Zeilen Ausgabe,
    /// die letzten 20 Befehle mit Pfeil hoch/runter (nur im Arbeitsspeicher), Strg + C bricht ab, Esc beendet das Tippen.
    /// Wichtig: Es gibt keine API-Route, die Befehle ausführt – nur was hier getippt wird, läuft.
    /// </summary>
    public sealed partial class TerminalActivity : Activity, IToolPage
    {
        public const string Glyph = "\uE756";   // Eingabeaufforderung
        public static readonly Color Tint = Color.FromRgb(0x30, 0xD1, 0x58);
        const int MaxLines = 200, MaxHistory = 20;

        readonly IslandWindow host;
        static readonly List<string> lines = new List<string>();
        static readonly List<string> history = new List<string>();
        static string cwd;
        int histPos = -1;
        string draft = "";   // angefangener Befehl: übersteht einen Neubau der Seite
        Process running;
        TextBox input;
        TextBlock output, shellChip, busy;
        ScrollViewer scroll;

        /// <summary>Test-Route: feste Beispielausgabe, es wird nichts ausgeführt.</summary>
        public static void FillDemo()
        {
            lines.Clear();
            lines.Add("PS C:\\Projekte> git status");
            lines.Add("Auf Branch main");
            lines.Add("nichts zu committen, Arbeitsverzeichnis unverändert");
            lines.Add("");
            lines.Add("PS C:\\Projekte> ping 1.1.1.1 -n 1");
            lines.Add("Antwort von 1.1.1.1: Bytes=32 Zeit=12ms TTL=58");
        }

        public TerminalActivity(IslandWindow h)
        {
            host = h;
            Id = "terminal";
            Priority = 1;
            cwd ??= Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        bool Cmd => host.Settings.TerminalShell == "cmd";
        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(420, 240);
        public bool Typing => host.IsTyping && input != null && input.IsKeyboardFocused;

        public override FrameworkElement BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Tint)), Ui.Text(running != null ? "Läuft …" : "Terminal", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override FrameworkElement BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Tint));

        public override FrameworkElement BuildExpanded()
        {
            var root = new Grid { Margin = Ui.PageMargin };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Kopf: Titel, Shell (antippen wechselt), Leeren
            var head = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var title = Ui.HStack(8, Ui.Glyph(Glyph, 15, Ui.Br(Tint)), Ui.Text("Terminal", 17, Ui.White));
            busy = Ui.Text("", 12, Ui.Dim, false);
            busy.VerticalAlignment = VerticalAlignment.Center;
            busy.Margin = new Thickness(10, 2, 0, 0);
            head.Children.Add(Ui.HStack(0, title, busy));
            shellChip = Ui.Text(Cmd ? "cmd" : "PowerShell", 11.5, Ui.White, false);
            var chip = new Border { Child = shellChip, Background = Ui.Card, CornerRadius = new CornerRadius(10), Padding = new Thickness(9, 3, 9, 3), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center, ToolTip = "Zwischen PowerShell und cmd wechseln" };
            chip.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                SwitchShell();
            };
            var clear = Ui.RoundButton("\uE894", 12, Clear, 26);
            clear.ToolTip = "Leeren";
            var btns = Ui.HStack(6, chip, clear);
            Grid.SetColumn(btns, 1);
            head.Children.Add(btns);
            root.Children.Add(head);

            // Ausgabe
            output = new TextBlock { FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 11.5, Foreground = Ui.White, TextWrapping = TextWrapping.Wrap, LineHeight = 15 };
            scroll = new ScrollViewer { Content = output, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
            Grid.SetRow(scroll, 1);
            root.Children.Add(scroll);

            // Eingabe
            input = new TextBox
            {
                Text = draft,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Ui.White,
                CaretBrush = Ui.Br(Tint),
                SelectionBrush = Ui.Br(Tint),
                FontFamily = new FontFamily("Cascadia Mono, Consolas"),
                FontSize = 12,
                Padding = new Thickness(0),
                VerticalContentAlignment = VerticalAlignment.Center,
                FocusVisualStyle = null
            };
            var ph = Ui.Text("Befehl eingeben …", 12, Ui.Dim, false);
            ph.IsHitTestVisible = false;
            ph.VerticalAlignment = VerticalAlignment.Center;
            ph.Visibility = draft.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            input.TextChanged += (s, e) => { draft = input.Text; ph.Visibility = draft.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
            input.PreviewMouseLeftButtonDown += (s, e) => host.BeginTyping(input);
            input.PreviewKeyDown += OnKey;
            input.Loaded += (s, e) =>
            {
                if (!host.IsTyping) return;
                input.Focus();
                Keyboard.Focus(input);
                input.CaretIndex = input.Text.Length;
            };
            var inner = new Grid();
            inner.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var prompt = Ui.Text("›", 13, Ui.Br(Tint), true);
            prompt.Margin = new Thickness(0, 0, 8, 0);
            prompt.VerticalAlignment = VerticalAlignment.Center;
            var field = new Grid();
            field.Children.Add(ph);
            field.Children.Add(input);
            Grid.SetColumn(field, 1);
            inner.Children.Add(prompt);
            inner.Children.Add(field);
            var box = new Border { CornerRadius = new CornerRadius(10), Background = Ui.Card, Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(0, 6, 0, 0), Child = inner, Cursor = Cursors.IBeam };
            box.MouseLeftButtonDown += (s, e) => { e.Handled = true; host.BeginTyping(input); };
            Grid.SetRow(box, 2);
            root.Children.Add(box);

            Render();
            return root;
        }

        public void FocusInput() { if (input != null) host.BeginTyping(input); }

        void OnKey(object sender, KeyEventArgs e)
        {
            bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
            if (e.Key == Key.Escape) { e.Handled = true; host.EndTyping(true); return; }
            if (ctrl && e.Key == Key.C && input.SelectionLength == 0) { e.Handled = true; Cancel(); return; }
            if (ctrl && e.Key == Key.L) { e.Handled = true; lines.Clear(); Render(); return; }
            if (e.Key == Key.Up || e.Key == Key.Down)
            {
                e.Handled = true;
                if (history.Count == 0) return;
                histPos = e.Key == Key.Up ? (histPos < 0 ? history.Count - 1 : Math.Max(0, histPos - 1))
                                          : (histPos < 0 ? -1 : histPos + 1);
                if (histPos >= history.Count) histPos = -1;
                input.Text = histPos >= 0 ? history[histPos] : "";
                input.CaretIndex = input.Text.Length;
                return;
            }
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                var c = input.Text.Trim();
                input.Text = "";
                histPos = -1;
                if (c.Length > 0) Run(c);
            }
        }

        string Prompt => (Cmd ? "" : "PS ") + Short(cwd) + (Cmd ? ">" : "> ");

        static string Short(string dir)
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return dir.StartsWith(home, StringComparison.OrdinalIgnoreCase) ? "~" + dir.Substring(home.Length) : dir;
        }

        void Add(string line)
        {
            foreach (var l in (line ?? "").Replace("\r", "").Split('\n')) lines.Add(l.TrimEnd());
            while (lines.Count > MaxLines) lines.RemoveAt(0);
        }

        void SwitchShell()
        {
            host.Settings.TerminalShell = Cmd ? "powershell" : "cmd";
            host.Settings.Save();
            if (shellChip != null) shellChip.Text = Cmd ? "cmd" : "PowerShell";
        }
        void Clear() { lines.Clear(); Render(); }

        void Render()
        {
            if (output == null) return;
            output.Text = string.Join("\n", lines);
            scroll?.ScrollToEnd();
            if (busy != null) busy.Text = running != null ? "läuft … (Strg + C bricht ab)" : "";
        }

        void Run(string command)
        {
            history.Remove(command);
            history.Add(command);
            while (history.Count > MaxHistory) history.RemoveAt(0);
            Add(Prompt + command);

            // Eingebaut: cd / Set-Location / cls / clear
            var m = Regex.Match(command, @"^(cd|chdir|set-location|sl)(\s+(.+))?$", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                var arg = m.Groups[3].Value.Trim().Trim('"', '\'');
                if (arg.Length == 0) Add(cwd);
                else
                {
                    if (arg == "~") arg = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    else if (arg.StartsWith("~\\") || arg.StartsWith("~/")) arg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), arg.Substring(2));
                    try
                    {
                        var p = Path.GetFullPath(Path.IsPathRooted(arg) ? arg : Path.Combine(cwd, arg));
                        if (Directory.Exists(p)) cwd = p;
                        else Add("Ordner nicht gefunden: " + arg);
                    }
                    catch (Exception ex) { Add(ex.Message); }
                }
                Render();
                return;
            }
            if (Regex.IsMatch(command, @"^(cls|clear|clear-host)$", RegexOptions.IgnoreCase)) { lines.Clear(); Render(); return; }
            if (running != null) { Add("Es läuft noch ein Befehl – Strg + C bricht ab."); Render(); return; }

            var psi = new ProcessStartInfo
            {
                WorkingDirectory = cwd,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            if (Cmd)
            {
                // cmd schreibt ohne Konsole in der OEM-Codepage (Deutsch: 850) – so kommen Umlaute richtig an
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                var oem = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
                psi.StandardOutputEncoding = oem;
                psi.StandardErrorEncoding = oem;
                psi.FileName = "cmd.exe";
                psi.Arguments = "/d /s /c \"" + command + "\"";
            }
            else
            {
                psi.FileName = "powershell.exe";
                var script = "[Console]::OutputEncoding=[Text.Encoding]::UTF8; $ProgressPreference='SilentlyContinue'; & { " + command + " } | Out-String -Width 110 -Stream";
                psi.Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            }
            try
            {
                var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
                p.OutputDataReceived += (s, e) => { if (e.Data != null) host.Dispatcher.BeginInvoke(new Action(() => { Add(e.Data); Render(); })); };
                p.ErrorDataReceived += (s, e) => { if (e.Data != null) host.Dispatcher.BeginInvoke(new Action(() => { Add(e.Data); Render(); })); };
                p.Exited += (s, e) =>
                {
                    try { p.WaitForExit(); } catch { }   // wartet, bis die ganze Ausgabe gelesen ist
                    host.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (running == p) running = null;
                        try { if (p.ExitCode != 0 && p.ExitCode != -1) Add("(Ende mit Code " + p.ExitCode + ")"); } catch { }
                        Add("");
                        Render();
                        p.Dispose();
                    }));
                };
                p.Start();
                p.StandardInput.Close();   // keine Rückfragen: wer Eingaben erwartet, endet sofort
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                running = p;
            }
            catch (Exception ex) { Add("Konnte nicht starten: " + ex.Message); }
            Render();
        }

        void Cancel()
        {
            if (running == null) return;
            try { running.Kill(true); } catch { }
            Add("^C");
            Render();
        }

        public override void OnRemoved() => Cancel();
    }
}
