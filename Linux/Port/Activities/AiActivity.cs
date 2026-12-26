using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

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
    /// <summary>
    /// KI-Seite der Island: Mini-Chat mit Gemini, Text-Drop-Zone (Zusammenfassen/Übersetzen/Korrigieren)
    /// und Texterkennung vom Bildschirm.
    /// </summary>
    public sealed partial class AiActivity : Activity
    {
        public const string Spark = "✦";
        enum Mode { Home, Drop, Busy, Result }

        readonly IslandWindow host;
        Mode mode = Mode.Home;
        string resultTitle = "", resultText = "", sourceText, busyLabel = "";
        bool resultIsText;   // Ergebnis ist ein Text, mit dem man weiterarbeiten kann (Chips)
        bool contextSent;
        string draft = "";
        TextBox input;
        CancellationTokenSource cts;

        public AiActivity(IslandWindow h)
        {
            host = h;
            Id = "ai";
            Priority = 1;
        }

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(420, 240);

        /// <summary>Island bleibt offen (nicht beim Wegfahren mit der Maus zuklappen).</summary>
        public bool Sticky => mode != Mode.Home || host.IsTyping || !string.IsNullOrWhiteSpace(draft);
        public bool InDrop => mode == Mode.Drop;
        Mode beforeDrop = Mode.Home;

        public override Control BuildCompact() =>
            Ui.Row3(Ui.HStack(7, SparkGlyph(14), Ui.Text(mode == Mode.Busy ? busyLabel : host.Gemini.Name, 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override Control BuildMinimal() => SparkGlyph(14);

        /// <summary>Farben der Warte-Animation (Einstellungen → Animationen → Warten); einfarbig = Akzentfarbe.</summary>
        Color[] WaitCols => host.WaitColors("ai") ?? new[] { Ui.Accent };

        TextBlock SparkGlyph(double size)
        {
            var t = new TextBlock
            {
                Text = Spark,
                FontSize = size,
                FontFamily = Ui.SymbolFont,
                Foreground = Schemes.Gradient(WaitCols, 0, 255, 45),
                VerticalAlignment = VerticalAlignment.Center
            };
            return t;
        }

        // =================================================================
        //  Aufbau
        // =================================================================
        public override Control BuildExpanded()
        {
            var root = new Grid { Margin = Ui.PageMargin };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });                       // Kopf
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });  // Inhalt
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });                       // Eingabe

            Control head, body;
            switch (mode)
            {
                case Mode.Drop: head = Head("Loslassen zum …", null); body = DropBody(); break;
                case Mode.Busy: head = Head(host.WaitStyle("ai") == "text" ? host.Gemini.Name : busyLabel, Ui.Link("Abbrechen", Cancel, 12.5)); body = BusyBody(); break;   // „Farbiger Text“: der Text läuft unten im Farbverlauf
                case Mode.Result: head = Head(resultTitle, ResultButtons()); body = ResultBody(); break;
                default: head = Head(host.Gemini.Name, HomeButtons()); body = HomeBody(); break;
            }
            Grid.SetRow(body, 1);
            root.Children.Add(head);
            root.Children.Add(body);
            if (mode != Mode.Drop)
            {
                var box = InputBox();
                Grid.SetRow(box, 2);
                root.Children.Add(box);
            }
            return root;
        }

        Control Head(string title, Control right)
        {
            var t = Ui.Text(title, 18, Ui.White);
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.Margin = new Thickness(8, 0, 10, 0);
            var g = new Grid { Height = 32, Margin = new Thickness(0, 0, 0, 4) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var spark = SparkGlyph(17);
            Grid.SetColumn(t, 1);
            g.Children.Add(spark);
            g.Children.Add(t);
            if (right != null)
            {
                right.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(right, 2);
                g.Children.Add(right);
            }
            return g;
        }

        static Border Icon(string glyph, string tip, Action click)
        {
            var b = Ui.CircleButton(glyph, click, 30);   // runde Knöpfe wie auf der Übersicht
            b.Margin = new Thickness(6, 0, 0, 0);
            b.SetValue(ToolTip.TipProperty, tip);
            return b;
        }

        Control HomeButtons()
        {
            var sp = Ui.HStack(2,
                host.Gemini.History.Count > 0 ? Icon("", "Neuer Chat", () => { host.Gemini.History.Clear(); host.Rebuild(this); }) : null,
                Icon("", "KI-Einstellungen", () => host.OpenSetup("ai")));
            return sp;
        }

        Control ResultButtons()
        {
            Border copy = null;
            copy = Icon("", "Kopieren", () =>
            {
                try { DynamicIsland.Clipboard.SetText(resultText ?? ""); } catch { }
                if (copy?.Child is TextBlock tb)
                {
                    tb.Text = "";
                    tb.Foreground = Ui.Br(Ui.Green);
                    var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
                    t.Tick += (s, e) => { t.Stop(); tb.Text = ""; tb.Foreground = Ui.Dim; };
                    t.Start();
                }
            });
            var close = Icon("", "Schließen", Schliessen);
            return Ui.HStack(2, copy, close);
        }

        // ---------- Start ----------
        Control HomeBody()
        {
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            bool noKey = !host.Gemini.HasKey;
            if (noKey)
            {
                var row = Ui.HStack(6, Ui.Text(host.Gemini.Name + "-Schlüssel fehlt.", 12.5, Ui.Dim, false),
                                       Ui.Link("Jetzt einrichten", () => host.OpenSetup("ai"), 12.5));
                row.Margin = new Thickness(2, 0, 0, 8);
                sp.Children.Add(row);
            }

            var cards = new UniformGrid { Columns = 3, Margin = new Thickness(-3, 0, -3, 0) };
            cards.Children.Add(ActionCard("", "Bildschirm\nlesen", () => host.StartOcr()));
            cards.Children.Add(ActionCard("", "Kopierten Text\nzusammenfassen", () => FromClipboard("sum")));
            cards.Children.Add(ActionCard("", "Kopierten Text\nübersetzen", () => FromClipboard("tr")));
            sp.Children.Add(cards);
            if (noKey) return sp;
            var hint = Ui.Text("Tipp: Markierten Text auf die Island ziehen", 11.5, Ui.Dim, false);
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            hint.Margin = new Thickness(0, 9, 0, 0);
            sp.Children.Add(hint);
            return sp;
        }

        static Border ActionCard(string glyph, string label, Action click)
        {
            var lbl = Ui.Text(label, 11.5, Ui.White, false);
            lbl.TextAlignment = TextAlignment.Left;
            lbl.TextTrimming = TextTrimming.None;
            // Linux: natürliche Zeilenhöhe (Inter ≈ 14 px bei 11,5 pt) – Avalonia verschiebt Zeilen bei kleinerer LineHeight
            var sp = new StackPanel();
            var g = Ui.Glyph(glyph, 14, Ui.AccentBrush);
            g.HorizontalAlignment = HorizontalAlignment.Left;
            g.Margin = new Thickness(0, 0, 0, 6);
            sp.Children.Add(g);
            sp.Children.Add(lbl);
            var b = new Border
            {
                Height = 72,
                Margin = new Thickness(3, 0, 3, 0),
                CornerRadius = new CornerRadius(14),
                Background = Ui.Card,
                Padding = new Thickness(11, 10, 8, 8),
                Cursor = new Cursor(StandardCursorType.Hand),
                Child = sp
            };
            b.PointerEntered += (s, e) => b.Background = Ui.CardHover;
            b.PointerExited += (s, e) => b.Background = Ui.Card;
            Ui.Pressable(b, 0.95);
            WpfEvents.LeftDown(b, (s, e) => e.Handled = true);
            WpfEvents.LeftUp(b, (s, e) => { e.Handled = true; try { click(); } catch (Exception ex) { Program.Log(ex); } });
            return b;
        }

        void FromClipboard(string kind)
        {
            string t = null;
            try { if (DynamicIsland.Clipboard.ContainsText()) t = DynamicIsland.Clipboard.GetText(); } catch { }
            if (string.IsNullOrWhiteSpace(t)) { ShowResult("Zwischenablage", "In der Zwischenablage ist kein Text.", false); return; }
            RunTask(kind, t);
        }

        // ---------- Ergebnis ----------
        Control ResultBody()
        {
            var g = new Grid { Margin = new Thickness(0, 6, 0, 8) };
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.Children.Add(ReadOnlyText(resultText));
            if (resultIsText && !string.IsNullOrWhiteSpace(resultText))
            {
                var chips = Ui.HStack(6,
                    Chip("Zusammenfassen", () => RunTask("sum", resultText)),
                    Chip("Übersetzen", () => RunTask("tr", resultText)),
                    Chip("Korrigieren", () => RunTask("fix", resultText)),
                    Chip("Erklären", () => RunTask("explain", resultText)));
                chips.Margin = new Thickness(0, 7, 0, 0);
                Grid.SetRow(chips, 1);
                g.Children.Add(chips);
            }
            return g;
        }

        static Control ReadOnlyText(string text)
        {
            var tb = new TextBox
            {
                Text = text ?? "",
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Ui.White,
                FontFamily = Ui.FontFor(13.5),
                FontSize = 13.5,
                Padding = new Thickness(0),
                SelectionBrush = Ui.AccentBrush,
                CaretBrush = Brushes.Transparent,
                Cursor = new Cursor(StandardCursorType.Ibeam),
                [ScrollViewer.VerticalScrollBarVisibilityProperty] = ScrollBarVisibility.Hidden,
                FocusVisualStyle = null
            };
            WpfEvents.PreviewWheel(tb, (s, e) =>
            {
                e.Handled = true;
                tb.ScrollToVerticalOffset(tb.VerticalOffset - Wpf.WheelDelta(e) / 3.0);
            });
            return tb;
        }

        static Border Chip(string text, Action click)
        {
            var b = new Border
            {
                Height = 26,
                CornerRadius = new CornerRadius(13),
                Background = Ui.Card,
                Padding = new Thickness(11, 0, 11, 0),
                Cursor = new Cursor(StandardCursorType.Hand),
                Child = Ui.Text(text, 12, Ui.White, false)
            };
            ((TextBlock)b.Child).VerticalAlignment = VerticalAlignment.Center;
            b.PointerEntered += (s, e) => b.Background = Ui.CardHover;
            b.PointerExited += (s, e) => b.Background = Ui.Card;
            Ui.Pressable(b, 0.94);
            WpfEvents.LeftDown(b, (s, e) => e.Handled = true);
            WpfEvents.LeftUp(b, (s, e) => { e.Handled = true; click(); });
            return b;
        }

        // ---------- Warten ----------
        Control BusyBody()
        {
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var cols = WaitCols;
            string style = host.WaitStyle("ai");
            Control anim = style switch
            {
                "dots" => Schemes.Dots(cols),
                "text" => Schemes.ShimmerText(string.IsNullOrWhiteSpace(busyLabel) ? "Denkt nach …" : busyLabel, cols, 20),
                _ => Schemes.SweepBar(cols)
            };
            anim.Margin = new Thickness(2, 0, 2, 12);
            sp.Children.Add(anim);
            if (!string.IsNullOrWhiteSpace(sourceText))
            {
                var prev = Ui.Text(sourceText.Replace("\r", " ").Replace("\n", " "), 12, Ui.Dim, false);
                prev.TextWrapping = TextWrapping.Wrap;
                prev.TextTrimming = TextTrimming.CharacterEllipsis;
                prev.MaxHeight = 50;
                prev.Margin = new Thickness(2, 0, 2, 0);
                sp.Children.Add(prev);
            }
            if (style != "aurora") return sp;
            // Polarlicht: Farbwolken ziehen hinter dem Inhalt (über die ganze Seite)
            var g = new Grid();
            var aur = Schemes.Aurora(cols, 460, 240);
            aur.Margin = new Thickness(-40, -80, -40, -60);
            aur.HorizontalAlignment = HorizontalAlignment.Center;
            aur.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(aur);
            g.Children.Add(sp);
            return g;
        }

        // ---------- Drop-Zone ----------
        Control DropBody()
        {
            bool obs = host.Settings.ObsidianEnabled;
            var grid = new UniformGrid { Columns = 2, Rows = obs ? 3 : 2, Margin = new Thickness(-3, 8, -3, 0) };
            grid.Children.Add(DropCard("", "Zusammenfassen", "sum"));
            grid.Children.Add(DropCard("", "Übersetzen", "tr"));
            grid.Children.Add(DropCard("", "Korrigieren", "fix"));
            grid.Children.Add(DropCard("", "Erklären", "explain"));
            if (obs) grid.Children.Add(DropCard("", "In Obsidian", "obsidian"));   // Text direkt in die Obsidian-Notiz
            return grid;
        }

        Border DropCard(string glyph, string label, string kind)
        {
            var b = new Border
            {
                Margin = new Thickness(3),
                CornerRadius = new CornerRadius(16),
                Background = Ui.Card,
                BorderThickness = new Thickness(1.5),
                BorderBrush = Brushes.Transparent,
                AllowDrop = true,
                Child = Ui.HStack(9, Ui.Glyph(glyph, 16, Ui.AccentBrush), Ui.Text(label, 13.5, Ui.White))
            };
            ((StackPanel)b.Child).HorizontalAlignment = HorizontalAlignment.Center;
            WpfEvents.DragEnter(b, (s, e) => { b.Background = Ui.CardHover; b.BorderBrush = Ui.AccentBrush; e.Effects = DragDropEffects.Copy; e.Handled = true; });
            WpfEvents.DragOver(b, (s, e) => { e.Effects = DragDropEffects.Copy; e.Handled = true; });
            WpfEvents.DragLeave(b, (s, e) => { b.Background = Ui.Card; b.BorderBrush = Brushes.Transparent; });
            WpfEvents.Drop(b, (s, e) =>
            {
                e.Handled = true;
                var t = DroppedText(e.Data);
                if (string.IsNullOrWhiteSpace(t)) { EndDrop(); return; }
                if (kind == "obsidian") { EndDrop(); host.Collapse(); host.SaveToObsidian(e.Data); return; }
                RunTask(kind, t);
            });
            return b;
        }

        public static string DroppedText(IDataObject d)
        {
            try
            {
                if (d.GetDataPresent(DataFormats.Text)) return d.GetData(DataFormats.Text) as string;
                if (d.GetDataPresent(DataFormats.Text)) return d.GetData(DataFormats.Text) as string;
            }
            catch { }
            return null;
        }

        public static bool HasText(IDataObject d)
        {
            try { return d.GetDataPresent(DataFormats.Text) || d.GetDataPresent(DataFormats.Text); }
            catch { return false; }
        }

        public void BeginDrop()
        {
            if (mode == Mode.Drop) return;
            beforeDrop = mode == Mode.Busy ? Mode.Home : mode;
            mode = Mode.Drop;
            host.Rebuild(this);
        }

        public void EndDrop()
        {
            if (mode != Mode.Drop) return;
            mode = beforeDrop;
            host.Rebuild(this);
        }

        // ---------- Eingabe ----------
        Control InputBox()
        {
            input = new TextBox
            {
                Text = draft,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Ui.White,
                CaretBrush = Ui.White,
                SelectionBrush = Ui.AccentBrush,
                FontFamily = Ui.FontFor(13.5),
                FontSize = 13.5,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(0),
                FocusVisualStyle = null
            };
            string ph = mode == Mode.Result && resultIsText ? "Frage zu diesem Text …" : "Frag " + host.Gemini.Name + " oder rechne, z. B. 23 * 19";
            var placeholder = Ui.Text(ph, 13.5, Ui.Dim, false);
            placeholder.IsHitTestVisible = false;
            placeholder.VerticalAlignment = VerticalAlignment.Center;
            placeholder.IsVisible = string.IsNullOrEmpty(draft);
            input.TextChanged += (s, e) =>
            {
                draft = input.Text;
                placeholder.IsVisible = string.IsNullOrEmpty(draft);
            };
            WpfEvents.PreviewLeftDown(input, (s, e) => host.BeginTyping(input));
            WpfEvents.PreviewKeyDown(input, (s, e) =>
            {
                if (e.Key == Key.Enter) { e.Handled = true; Send(); }
                else if (e.Key == Key.Escape) { e.Handled = true; draft = ""; host.CloseAi(); }
            });
            input.Loaded += (s, e) =>
            {
                if (!host.IsTyping) return;
                input.Focus();
                Keyboard.Focus(input);
                input.CaretIndex = input.Text.Length;
            };

            var send = Ui.RoundButton("", 13, Send, 30, Ui.AccentBrush, Ui.OnAccent);
            send.SetValue(ToolTip.TipProperty, "Senden (Enter)");
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(placeholder);
            g.Children.Add(input);
            Grid.SetColumn(send, 1);
            g.Children.Add(send);
            var box = new Border
            {
                Height = 40,
                CornerRadius = new CornerRadius(20),
                Background = Ui.Card,
                Padding = new Thickness(16, 0, 5, 0),
                Child = g,
                Cursor = new Cursor(StandardCursorType.Ibeam)
            };
            WpfEvents.LeftDown(box, (s, e) => { e.Handled = true; host.BeginTyping(input); });
            return box;
        }

        /// <summary>Tastenkürzel: Chat öffnen und direkt tippen.</summary>
        public void FocusInput()
        {
            if (input == null) return;
            host.BeginTyping(input);
        }

        // =================================================================
        //  Aktionen
        // =================================================================
        static readonly Regex MathOnly = new Regex(@"^[\d\s\.,+\-*/()%]+$");

        async void Send()
        {
            string q = (draft ?? "").Trim();
            if (q.Length == 0) return;
            draft = "";

            // einfache Rechnung sofort lokal
            if (MathOnly.IsMatch(q) && q.IndexOfAny(new[] { '+', '-', '*', '/', '%' }) > 0)
            {
                try
                {
                    string expr = q.Replace(",", ".").Replace("%", "/100");
                    var v = Convert.ToDouble(new DataTable().Compute(expr, null), CultureInfo.InvariantCulture);
                    if (!double.IsNaN(v) && !double.IsInfinity(v))
                    {
                        ShowResult(q, "= " + Math.Round(v, 10).ToString("#,0.##########", Ui.De), false);
                        return;
                    }
                }
                catch { }
            }

            string prompt = q;
            if (mode == Mode.Result && resultIsText && !contextSent && !string.IsNullOrWhiteSpace(resultText))
            {
                prompt = q + "\n\nBezogen auf diesen Text:\n\"\"\"\n" + Trim(resultText, 12000) + "\n\"\"\"";
                contextSent = true;
            }
            await Run(Trim(q, 60), async ct =>
            {
                string a = await host.Gemini.ChatAsync(prompt, ct);
                return (Trim(q, 60), a, false);
            });
        }

        /// <summary>Aufgabe auf einem Text: sum, tr, fix, explain.</summary>
        public async void RunTask(string kind, string text)
        {
            string target = string.IsNullOrWhiteSpace(host.Settings.AiTranslateTo) ? "Deutsch" : host.Settings.AiTranslateTo;
            (string title, string instr) = kind switch
            {
                "tr" => ("Übersetzung", $"Übersetze den Text ins {target}. Ist er bereits auf {target}, übersetze ihn ins Englische. Gib nur die Übersetzung aus."),
                "fix" => ("Korrigiert", "Korrigiere Rechtschreibung, Grammatik und Zeichensetzung. Behalte Sprache, Bedeutung und Stil bei. Gib nur den korrigierten Text aus."),
                "explain" => ("Erklärung", "Erkläre kurz und verständlich auf Deutsch (höchstens 4 Sätze), worum es in dem Text geht."),
                _ => ("Zusammenfassung", "Fasse den Text in 2 bis 4 kurzen Sätzen auf Deutsch zusammen."),
            };
            sourceText = text;
            contextSent = false;
            await Run(title + " …", async ct =>
            {
                string a = await host.Gemini.TaskAsync(instr, text, ct);
                return (title, a, true);
            });
        }

        /// <summary>Erkannter Text (OCR) oder eigener Inhalt anzeigen.</summary>
        public void ShowResult(string title, string text, bool isText)
        {
            cts?.Cancel();
            resultTitle = title;
            resultText = text ?? "";
            resultIsText = isText;
            contextSent = false;
            mode = Mode.Result;
            host.ShowAi();
            host.Rebuild(this);
        }

        public bool IsBusy => mode == Mode.Busy;
        bool previewing;

        /// <summary>Vorschau der Warte-Animation (Einstellungen → Animationen → Warten): ein paar Sekunden „denkt nach“.</summary>
        public void PreviewBusy(double seconds)
        {
            if (mode == Mode.Busy && !previewing) return;   // echte Anfrage läuft: nicht stören
            previewing = true;
            busyLabel = "Denkt nach …";
            sourceText = "Fasse diesen Text in drei Sätzen zusammen …";
            mode = Mode.Busy;
            host.ShowAi();
            host.Rebuild(this);
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
            t.Tick += (s, e) => { t.Stop(); if (!previewing) return; previewing = false; if (mode == Mode.Busy) { mode = Mode.Home; sourceText = null; host.Rebuild(this); } };
            t.Start();
        }

        public void ShowBusy(string label)
        {
            previewing = false;
            busyLabel = label;
            sourceText = null;
            mode = Mode.Busy;
            host.ShowAi();
            host.Rebuild(this);
        }

        async Task Run(string label, Func<CancellationToken, Task<(string title, string text, bool isText)>> work)
        {
            cts?.Cancel();
            var my = cts = new CancellationTokenSource();
            previewing = false;
            busyLabel = label;
            mode = Mode.Busy;
            host.ShowAi();
            host.Rebuild(this);
            (string title, string text, bool isText) r;
            try { r = await work(my.Token); }
            catch (OperationCanceledException) { return; }
            catch (Exception ex) { r = ("Hat nicht geklappt", ex.Message, false); }
            if (my.IsCancellationRequested || my != cts) return;
            resultTitle = r.title;
            resultText = r.text;
            resultIsText = r.isText;
            mode = Mode.Result;
            host.ShowAi();
            host.Rebuild(this);
        }

        void Cancel()
        {
            cts?.Cancel();
            mode = Mode.Home;
            host.Rebuild(this);
        }

        void Schliessen() { mode = Mode.Home; sourceText = null; host.Rebuild(this); }

        static string Trim(string s, int max) => s.Length <= max ? s : s.Substring(0, max) + "…";

        /// <summary>Beim Zuklappen: Ergebnis vergessen, Chat bleibt.</summary>
        public void Reset()
        {
            if (mode == Mode.Busy) return;
            mode = Mode.Home;
            sourceText = null;
        }
    }
}
