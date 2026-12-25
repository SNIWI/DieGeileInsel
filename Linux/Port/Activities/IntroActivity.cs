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
    /// <summary>
    /// Große Einführung: 17 Kapitel nach Wichtigkeit, die Island so groß wie der Bildschirm erlaubt.
    /// Bühnen-Kapitel zeigen echte Seiten mit Beispieldaten (links) und die Erklärung (rechts);
    /// Live-Kapitel lassen die Island zusammenschnurren und spielen echte Hinweise und Animationen ab.
    /// Spannungsbogen: ruhiger Auftakt, Wechsel von Aufklappen, Schrumpfen, Fallen, Teilen – vor dem Finale Stille,
    /// dann der Höhepunkt mit Lichtring, Konfetti und den Katzen.
    /// </summary>
    public sealed partial class IntroActivity : Activity
    {
        public const string Glyph = "";   // Stern

        public sealed class Chapter
        {
            public string Key, Title, Sub;
            public string[] Points = Array.Empty<string>();
            public Color Tint;
            public double Seconds = 7;
            /// <summary>Übergang in der großen Ansicht: slide, zoom, drop, flip, climax (Stille, dann Höhepunkt).</summary>
            public string Enter = "slide";
            public Func<IntroActivity, Control> Visual;
        }

        // ------------------------------------------------------------------ Kapitel (nach Wichtigkeit)

        public static readonly Chapter[] Chapters =
        {
            new Chapter { Key = "welcome", Title = "Die Geile Insel", Sub = "Deine Insel oben am Bildschirmrand – Musik, Hinweise, Werkzeuge und Katzen an einem Ort.",
                Tint = Ui.Yellow, Seconds = 6, Enter = "zoom", Visual = i => i.Welcome() },
            new Chapter { Key = "gestures", Title = "Bedienung", Sub = "Vier Gesten reichen für alles.",
                Points = new[] { "Antippen klappt die Insel auf", "Gedrückt halten zeigt alle Funktionen", "Wischen oder Mausrad wechselt die Seite", "Rechte Maustaste ziehen verschiebt sie – auch auf einen anderen Bildschirm" },
                Tint = Ui.Blue, Seconds = 8, Enter = "slide", Visual = i => i.Gestures() },
            new Chapter { Key = "player", Title = "Musik", Sub = "Spotify mit Cover, Songtexten im Takt und Warteschlange – jeder Windows-Player geht auch.",
                Points = new[] { "Songtext-Zeile läuft mit", "Als Nächstes: die nächsten Titel antippen", "Großer Player: Songtext über die ganze Breite, Playlists, Suche", "Ruhe-Player mit großem Cover, wenn du weg bist" },
                Tint = Ui.Pink, Seconds = 8, Enter = "drop", Visual = i => i.RealPage("player", Ui.Pink) },
            new Chapter { Key = "alerts", Title = "Hinweise und Animationen", Sub = "Jeder Hinweis bekommt seine eigene Bewegung.",
                Points = new[] { "Nachricht mit App-Logo", "Laden mit Akkufüllung und Blitz", "Mehrere Hinweise gleichzeitig", "Lichter am Rand, die du selbst aussuchst" },
                Tint = Ui.Orange, Seconds = 22, Enter = "flip", Visual = i => i.AlertsLive() },
            new Chapter { Key = "rings", Title = "Ringe und Rangfolge", Sub = "Läuft mehreres gleichzeitig, bekommt alles seinen Platz.",
                Points = new[] { "Das Wichtigste in der Insel, bis zu 8 kleine Ringe daneben", "Drüberfahren zeigt mehr, Antippen holt es nach vorn", "Hinweise gehen im passenden Ring auf", "Rangfolge, Seite, Stil und Farben stellst du selbst ein" },
                Tint = FocusActivity.Tint, Seconds = 21, Enter = "drop", Visual = i => i.RingsLive() },
            new Chapter { Key = "claude", Title = "Claude Code", Sub = "Sieh, woran Claude gerade arbeitet – und wann es dich braucht.",
                Points = new[] { "Laufzeit und aktuelles Werkzeug", "„Fertig“-Meldung mit Lichteffekt", "Nutzungs-Limits im Blick", "Büro in Pixel-Art: jeder Chat ein Mitarbeiter, direkt in der Insel" },
                Tint = Logos.ClaudeOrange, Seconds = 8, Enter = "zoom", Visual = i => i.RealPage("office", Logos.ClaudeOrange) },
            new Chapter { Key = "messages", Title = "Nachrichten und Anrufe", Sub = "Windows-Mitteilungen mit App-Logo – antworten und annehmen direkt in der Insel.",
                Points = new[] { "WhatsApp, Teams, Discord, Telegram …", "Antworten ohne die App zu öffnen", "Anrufe annehmen oder ablehnen" },
                Tint = Ui.Green, Seconds = 12, Enter = "slide", Visual = i => i.MessagesLive() },
            new Chapter { Key = "voice", Title = "Discord und Teams", Sub = "Sprachkanal und Besprechung steuern, ohne das Fenster zu suchen.",
                Points = new[] { "Wer gerade spricht", "Stummschalten mit einem Tipp", "Melden und Verlassen bei Teams" },
                Tint = Logos.DiscordBlurple, Seconds = 7, Enter = "flip", Visual = i => i.VoiceArt() },
            new Chapter { Key = "calendar", Title = "Kalender und Wetter", Sub = "Was heute ansteht und wie das Wetter wird.",
                Points = new[] { "Termine mit Erinnerung und „Beitreten“", "Wetter für die ganze Woche", "Weltuhr für bis zu 6 Städte" },
                Tint = Ui.Red, Seconds = 7, Enter = "drop", Visual = i => i.CalendarWeather() },
            new Chapter { Key = "apps", Title = "Apps und Kurzbefehle", Sub = "Die Startseite: Uhr, Wetter und deine wichtigsten Knöpfe.",
                Points = new[] { "Kacheln frei sortieren (gedrückt halten)", "Apps und Kurzbefehle starten", "Tastenkürzel für alles" },
                Tint = Ui.Teal, Seconds = 7, Enter = "slide", Visual = i => i.RealPage("dashboard", Ui.Teal, 520, 320, 470) },
            new Chapter { Key = "ai", Title = "KI-Chat", Sub = "Fragen stellen, rechnen, Text vom Bildschirm lesen.",
                Points = new[] { "Gemini, OpenAI, Claude, Mistral …", "Text auf die Insel ziehen", "Text vom Bildschirm erkennen" },
                Tint = Ui.Purple, Seconds = 7, Enter = "zoom", Visual = i => i.RealPage("ai", Ui.Purple) },
            new Chapter { Key = "notes", Title = "Notizen, Ablage, Zwischenablage", Sub = "Schnell etwas parken und später wiederfinden.",
                Points = new[] { "Notiz speichert beim Tippen", "Dateien auf die Insel ziehen und wieder herausziehen", "Verlauf der Zwischenablage" },
                Tint = Ui.Yellow, Seconds = 7, Enter = "flip", Visual = i => i.NotesArt() },
            new Chapter { Key = "github", Title = "GitHub und System", Sub = "Läufe, Pull Requests und wie dein PC gerade arbeitet.",
                Points = new[] { "CI-Lauf als Pille mit Ring", "Reviews und Benachrichtigungen", "CPU, Speicher, GPU, Netzwerk" },
                Tint = SystemActivity.Tint, Seconds = 8, Enter = "drop", Visual = i => i.GitHubSystem() },
            new Chapter { Key = "tools", Title = "Werkzeuge", Sub = "Kleine Helfer für jeden Tag.",
                Points = new[] { "Terminal, Teleprompter, Spiegel", "Fokus hält Hinweise zurück", "Dateien umwandeln beim Ziehen" },
                Tint = Ui.Orange, Seconds = 7, Enter = "slide", Visual = i => i.ToolsArt() },
            new Chapter { Key = "cats", Title = "Und dann … die Katzen", Sub = "Sie sitzen neben der Insel, schlafen ein, spielen und wippen zur Musik.",
                Points = new[] { "Fell, Augen, Muster oder ein eigenes Foto", "Kostüme: Krone, Kopfhörer, Wüstenmantel …", "Wippen im Takt der Musik", "Eigene Begleiter als Erweiterung" },
                Tint = Ui.Yellow, Seconds = 10, Enter = "climax", Visual = i => i.CatsArt() },
            new Chapter { Key = "done", Title = "Los geht’s", Sub = "Diese Einführung – auch einzelne Kapitel – findest du unter Einstellungen › Allgemein und im Halte-Menü.",
                Tint = Ui.Green, Seconds = 7, Enter = "zoom", Visual = i => i.Done() },
        };

        public static int IndexOf(string key) => Array.FindIndex(Chapters, c => c.Key == key);

        // ------------------------------------------------------------------ Zustand

        readonly IslandWindow host;
        readonly bool single;
        readonly int first;
        int index = -1, gen;
        DateTime chapterStart, lastTick = DateTime.Now;
        bool closing, paused;
        Activity pageAct;
        Grid root, stage, overlay;
        Control bottomBar;
        UniformGrid progress;
        TextBlock chapterLabel, pauseBadge;
        string compactText = "Einführung", pendingEnter;
        double compactW = 230;

        public IntroActivity(IslandWindow h, int start = 0, bool onlyThis = false)
        {
            host = h;
            Id = "intro";
            Priority = 9;
            first = Math.Clamp(start, 0, Chapters.Length - 1);
            single = onlyThis;
        }

        bool Calm => Ui.ReduceMotion;
        static TimeSpan S(double s) => TimeSpan.FromSeconds(s);
        TimeSpan Ms(double ms) => TimeSpan.FromMilliseconds(Calm ? 1 : ms);
        Chapter Cur => Chapters[Math.Max(0, index)];

        public override double CompactWidth => compactW;
        public override Size ExpandedSize => new Size(IslandWindow.IntroW, IslandWindow.IntroH);

        public override Control BuildCompact()
        {
            if (compactW < 60) return Center(Ui.Glyph(Glyph, compactW < 30 ? 10 : 14, Ui.Br(Cur.Tint)));
            return Ui.Row3(Ui.HStack(8, Ui.Glyph(Glyph, 14, Ui.Br(Cur.Tint)), Ui.Text(compactText, 13, Ui.White)), null, null, new Thickness(14, 0, 16, 0));
        }

        public override Control BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Ui.Yellow));

        public override bool OnTap() { Next(); return true; }

        /// <summary>Startet die Einführung (nach dem Hinzufügen).</summary>
        public void Begin() => Go(first);

        // ------------------------------------------------------------------ Gerüst

        public override Control BuildExpanded()
        {
            root = new Grid { Width = IslandWindow.IntroW, Height = IslandWindow.IntroH, Background = Brushes.Transparent };
            var col = new Grid { Margin = new Thickness(40, 22, 40, 20) };
            col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            col.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // oben: Fortschritt, ein Strich pro Kapitel, + Kapitel
            var top = new StackPanel();
            int n = single ? 1 : Chapters.Length;
            progress = new UniformGrid { Rows = 1, Columns = n, Height = 4 };
            for (int i = 0; i < n; i++)
            {
                var seg = new Grid { Margin = new Thickness(2, 0, 2, 0) };
                seg.Children.Add(new Border { CornerRadius = new CornerRadius(2), Background = Ui.Br(Colors.White, 40) });
                seg.Children.Add(new Border { CornerRadius = new CornerRadius(2), Background = Ui.White, HorizontalAlignment = HorizontalAlignment.Left, Width = 0 });
                progress.Children.Add(seg);
            }
            top.Children.Add(progress);
            var labels = new Grid { Margin = new Thickness(2, 8, 2, 0) };
            chapterLabel = Ui.Text(LabelFor(Math.Max(0, index)), 13, Ui.Dim, false);
            labels.Children.Add(chapterLabel);
            pauseBadge = Ui.Text("Angehalten", 12, Ui.Dim, false);
            pauseBadge.HorizontalAlignment = HorizontalAlignment.Right;
            pauseBadge.Opacity = 0;
            labels.Children.Add(pauseBadge);
            top.Children.Add(labels);
            col.Children.Add(top);

            stage = new Grid { ClipToBounds = false };
            Grid.SetRow(stage, 1);
            col.Children.Add(stage);

            var bottom = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
            if (!single) bottom.Children.Add(Pill("Anhalten", TogglePause, false));
            if (!single) bottom.Children.Add(Pill("Zurück", () => Go(Math.Max(0, index - 1)), false));
            bottom.Children.Add(Pill(single ? "Fertig" : "Weiter", Next, true));
            if (!single) bottom.Children.Add(Pill("Überspringen", Close, false, true));
            Grid.SetRow(bottom, 2);
            col.Children.Add(bottom);
            bottomBar = bottom;
            UpdateBottom();
            root.Children.Add(col);

            overlay = new Grid { IsHitTestVisible = false, ClipToBounds = false };
            root.Children.Add(overlay);

            if (index >= 0) ShowStage(Cur, pendingEnter ?? "zoom");
            pendingEnter = null;
            return root;
        }

        void UpdateBottom() { if (bottomBar != null) bottomBar.IsVisible = !(Cur.Key == "done"); }

        string LabelFor(int n) => single ? Chapters[n].Title : $"Kapitel {n + 1} von {Chapters.Length} · {Chapters[n].Title}";

        Control Pill(string text, Action click, bool primary, bool quiet = false)
        {
            var b = new Border
            {
                CornerRadius = new CornerRadius(15), Padding = new Thickness(16, 6, 16, 7), Margin = new Thickness(8, 0, 0, 0),
                Background = primary ? Ui.Br(Colors.White, 34) : Brushes.Transparent,
                BorderBrush = quiet ? Brushes.Transparent : Ui.Br(Colors.White, 50), BorderThickness = new Thickness(1),
                Cursor = new Cursor(StandardCursorType.Hand),
                Child = Ui.Text(text, 13, quiet ? Ui.Dim : Ui.White, primary)
            };
            b.PointerEntered += (s, e) => b.Opacity = 0.75;
            b.PointerExited += (s, e) => b.Opacity = 1;
            WpfEvents.LeftDown(b, (s, e) => e.Handled = true);
            WpfEvents.LeftUp(b, (s, e) => { e.Handled = true; try { click(); } catch (Exception ex) { Program.Log(ex); } });
            return b;
        }

        // ------------------------------------------------------------------ Ablauf

        public override void Update()
        {
            var now = DateTime.Now;
            double dt = (now - lastTick).TotalSeconds;
            lastTick = now;
            if (closing || index < 0) return;
            try { pageAct?.Update(); } catch { }

            bool open = host.IntroExpanded(this);
            if (paused) chapterStart = chapterStart.AddSeconds(dt);   // angehalten (Leertaste): Zeit steht
            if (pauseBadge != null) pauseBadge.Opacity = paused ? 1 : 0;

            double len = Cur.Seconds;
            SetProgress(Math.Clamp((now - chapterStart).TotalSeconds / len, 0, 1));
            if (open && (now - chapterStart).TotalSeconds >= Cur.Seconds) Next();
        }

        void SetProgress(double frac)
        {
            if (progress == null) return;
            int pos = single ? 0 : index;
            for (int i = 0; i < progress.Children.Count; i++)
            {
                var seg = (Grid)progress.Children[i];
                var fill = (Border)seg.Children[1];
                double w = seg.Bounds.Width;
                fill.Width = i < pos ? w : i == pos ? w * frac : 0;
            }
        }

        public void Next()
        {
            if (closing) return;
            if (single || index >= Chapters.Length - 1) { Close(); return; }
            Go(index + 1);
        }

        /// <summary>Anhalten und weiterlaufen lassen (Knopf unten).</summary>
        public void TogglePause() => paused = !paused;

        /// <summary>Ersetzt durch eine neue Einführung: Zeitgeber verfallen, ohne aufzuräumen.</summary>
        public void Abort() { closing = true; gen++; }

        public void Close()
        {
            if (closing) return;
            closing = true;
            gen++;
            host.EndIntro(this);
        }

        /// <summary>Nach s Sekunden etwas tun – verfällt, wenn inzwischen ein anderes Kapitel läuft.</summary>
        void At(double s, Action act)
        {
            int g = gen;
            var t = new DispatcherTimer { Interval = S(Math.Max(0.01, s)) };
            t.Tick += (o, e) => { t.Stop(); if (g == gen && !closing) { try { act(); } catch (Exception ex) { Program.Log(ex); } } };
            t.Start();
        }

        public void Go(int n)
        {
            if (closing) return;
            n = Math.Clamp(n, 0, Chapters.Length - 1);
            gen++;
            index = n;
            paused = false;
            chapterStart = DateTime.Now;
            var ch = Cur;
            if (chapterLabel != null) chapterLabel.Text = LabelFor(n);
            UpdateBottom();

            string enter = Calm ? "fade" : ch.Enter;
            bool open = host.IntroExpanded(this);
            if (enter == "climax" && open)
            {
                // Stille in der großen Ansicht: alles dunkel, nur ein Punkt atmet – dann der Höhepunkt
                ShowStage(ch, "zoom", Hush(ch.Tint));
                At(1.7, () => { chapterStart = DateTime.Now; ShowStage(ch, "zoom"); Climax(); });
            }
            else if (open) ShowStage(ch, enter == "climax" ? "zoom" : enter);
            else { Burst(ch, enter == "climax" ? "zoom" : enter); if (enter == "climax") At(0.3, Climax); }
        }

        void Burst(Chapter ch, string enter)
        {
            chapterStart = DateTime.Now;
            if (host.IntroExpanded(this)) { ShowStage(ch, enter); return; }
            pendingEnter = enter;
            host.IntroExpand(this);   // baut BuildExpanded → ShowStage
        }

        // ------------------------------------------------------------------ Bühne

        void Climax()
        {
            host.Glow(Ui.Yellow, "orbit");
            At(0.35, Confetti);
            At(1.4, () => host.Glow(Ui.Pink, "halo"));
            At(3.2, Confetti);
        }

        void ShowStage(Chapter ch, string enter, Control given = null)
        {
            if (stage == null) return;
            pageAct = null;
            Control view;
            try { view = given ?? BuildChapter(ch); }
            catch (Exception ex) { Program.Log(ex); view = Ui.Text(ch.Title, 30, Ui.White); }

            foreach (Control old in stage.Children.Cast<Control>().ToList())
            {
                var o = old;
                o.IsHitTestVisible = false;
                var tg = new TransformGroup();
                var sc = new ScaleTransform(1, 1); var tr = new TranslateTransform();
                tg.Children.Add(sc); tg.Children.Add(tr);
                o.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
                o.RenderTransform = tg;
                var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
                switch (enter)
                {
                    case "slide": tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-260, Ms(380)) { EasingFunction = ease }); break;
                    case "drop": tr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(220, Ms(380)) { EasingFunction = ease }); break;
                    case "flip": sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0, Ms(240)) { EasingFunction = ease }); break;
                    default:
                        sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.85, Ms(320)));
                        sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.85, Ms(320)));
                        break;
                }
                var fade = new DoubleAnimation(0, Ms(enter == "flip" ? 240 : 360));
                fade.Completed += (s, e) => stage.Children.Remove(o);
                o.BeginAnimation(Control.OpacityProperty, fade);
            }

            stage.Children.Add(view);
            if (Calm) return;
            var tgN = new TransformGroup();
            var scN = new ScaleTransform(1, 1); var trN = new TranslateTransform();
            tgN.Children.Add(scN); tgN.Children.Add(trN);
            view.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
            view.RenderTransform = tgN;
            var begin = TimeSpan.FromMilliseconds(enter == "flip" ? 240 : 120);
            view.Opacity = 0;
            view.BeginAnimation(Control.OpacityProperty, new DoubleAnimation(0, 1, Ms(420)) { BeginTime = begin });
            var spring = new ElasticEase { Oscillations = 1, Springiness = 6, EasingMode = EasingMode.EaseOut };
            switch (enter)
            {
                case "slide": trN.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(300, 0, Ms(700)) { BeginTime = begin, EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut } }); break;
                case "drop": trN.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-260, 0, Ms(900)) { BeginTime = begin, EasingFunction = new BounceEase { Bounces = 2, Bounciness = 3, EasingMode = EasingMode.EaseOut } }); break;
                case "flip": scN.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0, 1, Ms(520)) { BeginTime = begin, EasingFunction = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseOut } }); break;
                default:
                    scN.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.7, 1, Ms(800)) { BeginTime = begin, EasingFunction = spring });
                    scN.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.7, 1, Ms(800)) { BeginTime = begin, EasingFunction = spring });
                    break;
            }
        }

        /// <summary>Kapitel-Ansicht: Bild links (echte Seite oder Zeichnung), Erklärung rechts; ohne Punkte volle Breite.</summary>
        Control BuildChapter(Chapter ch)
        {
            var visual = ch.Visual?.Invoke(this);
            if (ch.Points.Length == 0) return visual ?? new Grid();
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(540) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            if (visual != null)
            {
                visual.VerticalAlignment = VerticalAlignment.Center;
                visual.HorizontalAlignment = HorizontalAlignment.Left;
                g.Children.Add(visual);
            }
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(26, 0, 0, 0) };
            var t = Ui.Text(ch.Title, 32, Ui.White);
            t.TextWrapping = TextWrapping.Wrap;
            text.Children.Add(t);
            var sub = Ui.Text(ch.Sub, 15, Ui.Dim, false);
            sub.TextWrapping = TextWrapping.Wrap;
            sub.Margin = new Thickness(0, 6, 0, 14);
            text.Children.Add(sub);
            Rise(t, 250, 18);
            Rise(sub, 380, 14);
            for (int i = 0; i < ch.Points.Length; i++)
            {
                var dot = new Ellipse { Width = 8, Height = 8, Fill = Ui.Br(ch.Tint), Margin = new Thickness(0, 7, 10, 0), VerticalAlignment = VerticalAlignment.Top };
                var line = Ui.Text(ch.Points[i], 14.5, Ui.White, false);
                line.TextWrapping = TextWrapping.Wrap;
                var row = new DockPanel { Margin = new Thickness(0, 0, 0, 9) };
                DockPanel.SetDock(dot, Dock.Left);
                row.Children.Add(dot);
                row.Children.Add(line);
                text.Children.Add(row);
                Rise(row, 600 + i * 260, 16);
            }
            Grid.SetColumn(text, 1);
            g.Children.Add(text);
            return g;
        }

        /// <summary>Karte mit farbigem Schein, in die eine echte Seite oder eine Zeichnung kommt.</summary>
        Border Card(Control child, Color tint, double w = 520, double h = 320)
        {
            var glow = new DropShadowDirectionEffect { Color = tint, BlurRadius = 60, ShadowDepth = 0, Opacity = 0.35 };
            if (!Calm) glow.BeginAnimation(DropShadowDirectionEffect.OpacityProperty, new DoubleAnimation(0.2, 0.55, S(1.6)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() });
            return new Border
            {
                Width = w, Height = h, CornerRadius = new CornerRadius(28),
                Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x0B, 0x0D)),
                BorderBrush = Ui.Br(tint, 90), BorderThickness = new Thickness(1.5),
                Effect = glow, Child = child, Padding = new Thickness(12)
            };
        }

        /// <summary>Echte Seite der Island (mit Beispieldaten), vergrößert in einer Karte.</summary>
        Control RealPage(string key, Color tint, double w = 520, double h = 320, double boxW = 420)
        {
            var (el, act) = host.IntroPage(key);
            if (el == null) return Card(Ui.EmptyState(Glyph, "Diese Seite ist gerade nicht verfügbar"), tint, w, h);
            pageAct = act;
            var size = act is OfficeActivity ? act.ExpandedSize : new Size(boxW, 236);   // das Büro ist so groß wie seine Räume
            var box = new Grid { Width = size.Width, Height = size.Height, IsHitTestVisible = false, ClipToBounds = true };
            el.VerticalAlignment = VerticalAlignment.Top;
            box.Children.Add(el);
            return Card(new Viewbox { Stretch = Stretch.Uniform, Child = box }, tint, w, h);
        }

        // ------------------------------------------------------------------ Bilder der Kapitel

        Control Welcome()
        {
            var g = new Grid();
            for (int i = 0; i < 4; i++) g.Children.Add(Ripple(i % 2 == 0 ? Ui.Yellow : Ui.Pink, 0.8 * i, 3.2, 120));
            var title = new TextBlock
            {
                Text = "Die Geile Insel", FontSize = 78, FontWeight = FontWeight.Bold, FontFamily = Ui.FontFor(40),
                HorizontalAlignment = HorizontalAlignment.Center, Foreground = Shimmer()
            };
            var sub = Ui.Text(Chapters[0].Sub, 18, Ui.Dim, false);
            sub.HorizontalAlignment = HorizontalAlignment.Center;
            sub.TextAlignment = TextAlignment.Center;
            sub.TextWrapping = TextWrapping.Wrap;
            sub.MaxWidth = 640;
            var go = Ui.Text("Lehn dich zurück – das hier dauert knapp drei Minuten.", 14, Ui.Br(Ui.Yellow), false);
            go.HorizontalAlignment = HorizontalAlignment.Center;
            var col = Ui.VStack(10, title, sub, go);
            col.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(col);
            Rise(title, 150, 40, true);
            Rise(sub, 700, 18);
            Rise(go, 1400, 12);
            return g;
        }

        Control Gestures()
        {
            var grid = new UniformGrid { Columns = 2, Rows = 2, Width = 520, Height = 320 };
            grid.Children.Add(GestureCell("Antippen", TapDemo()));
            grid.Children.Add(GestureCell("Gedrückt halten", HoldDemo()));
            grid.Children.Add(GestureCell("Wischen", SwipeDemo()));
            grid.Children.Add(GestureCell("Verschieben", MoveDemo()));
            int k = 0;
            foreach (Control c in grid.Children) Pop(c, 150 + 180 * k++);
            return grid;
        }

        Control GestureCell(string label, Control demo)
        {
            var b = new Border { Margin = new Thickness(6), CornerRadius = new CornerRadius(20), Background = Ui.Br(Colors.White, 14), ClipToBounds = true };
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.Children.Add(demo);
            var t = Ui.Text(label, 14, Ui.White);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.Margin = new Thickness(0, 0, 0, 10);
            Grid.SetRow(t, 1);
            g.Children.Add(t);
            b.Child = g;
            return b;
        }

        Control TapDemo()
        {
            var g = new Grid();
            var mini = MiniIsland(70, 22);
            g.Children.Add(mini);
            g.Children.Add(Ripple(Colors.White, 0.1, 2.6, 34, false));
            if (!Calm)
            {
                var ease = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseOut };
                Loop(mini, Control.WidthProperty, 70, 190, 0.5, 2.6, ease);
                Loop(mini, Control.HeightProperty, 22, 76, 0.5, 2.6, ease);
            }
            return g;
        }

        Control HoldDemo()
        {
            const double d = 56, t = 4;
            double len = Math.PI * (d - t) / t;
            var ring = new Ellipse
            {
                Width = d, Height = d, Stroke = Ui.Br(Ui.Blue), StrokeThickness = t, StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { len, len },
                StrokeDashOffset = len, StrokeLineCap = PenLineCap.Round, RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative), RenderTransform = new RotateTransform(-90)
            };
            var knob = new Grid { Width = d, Height = d, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            knob.Children.Add(new Ellipse { Stroke = Ui.Faint, StrokeThickness = t });
            knob.Children.Add(ring);
            knob.Children.Add(Center(Ui.Glyph(DashTiles.More.Glyph, 18, Ui.White)));
            if (!Calm)
            {
                var fill = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = S(2.4) };
                fill.KeyFrames.Add(new DiscreteDoubleKeyFrame(len, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                fill.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(S(1.3)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                fill.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(S(2.0))));
                fill.KeyFrames.Add(new EasingDoubleKeyFrame(len, KeyTime.FromTimeSpan(S(2.4)), new QuadraticEase()));
                ring.BeginAnimation(Shape.StrokeDashOffsetProperty, fill);
            }
            return knob;
        }

        Control SwipeDemo()
        {
            var c = new Grid { Width = 170, Height = 70, ClipToBounds = true, VerticalAlignment = VerticalAlignment.Center };
            var a = new Border { Width = 150, Height = 60, CornerRadius = new CornerRadius(16), Background = Ui.Br(Ui.Pink, 90) };
            var b = new Border { Width = 150, Height = 60, CornerRadius = new CornerRadius(16), Background = Ui.Br(Ui.Teal, 90) };
            var ta = new TranslateTransform(); var tb = new TranslateTransform(170, 0);
            a.RenderTransform = ta; b.RenderTransform = tb;
            c.Children.Add(a); c.Children.Add(b);
            if (!Calm)
            {
                Loop(ta, TranslateTransform.XProperty, 0, -170, 0.7, 2.8, new CubicEase { EasingMode = EasingMode.EaseInOut });
                Loop(tb, TranslateTransform.XProperty, 170, 0, 0.7, 2.8, new CubicEase { EasingMode = EasingMode.EaseInOut });
            }
            return c;
        }

        Control MoveDemo()
        {
            var c = new Grid { Width = 190, Height = 70, VerticalAlignment = VerticalAlignment.Center };
            var mini = MiniIsland(64, 20);
            var tr = new TranslateTransform();
            mini.RenderTransform = tr;
            c.Children.Add(mini);
            if (!Calm)
            {
                var k = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = S(3) };
                k.KeyFrames.Add(new EasingDoubleKeyFrame(-55, KeyTime.FromTimeSpan(S(0.8)), new CubicEase()));
                k.KeyFrames.Add(new EasingDoubleKeyFrame(55, KeyTime.FromTimeSpan(S(1.9)), new CubicEase()));
                k.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(S(2.7)), new BackEase { Amplitude = 0.5 }));
                tr.BeginAnimation(TranslateTransform.XProperty, k);
            }
            return c;
        }

        Control VoiceArt()
        {
            var g = new Grid { Width = 520, Height = 320 };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition());
            // Discord: Sprachkanal mit Leuten, die gerade sprechen
            var dc = new StackPanel { Margin = new Thickness(4) };
            dc.Children.Add(Ui.HStack(8, Logos.Discord(22), Ui.Text("Zocken", 16, Ui.White)));
            var people = new WrapPanel { Margin = new Thickness(0, 16, 0, 0) };
            string[] names = { "Luca", "Mia", "Ben", "Ali" };
            Color[] cols = { Ui.Pink, Ui.Teal, Ui.Orange, Ui.Purple };
            for (int i = 0; i < names.Length; i++)
            {
                var face = new Grid { Width = 58, Height = 58, Margin = new Thickness(0, 0, 10, 10) };
                if (i % 2 == 0) face.Children.Add(Ripple(Ui.Green, 0.4 * i, 1.6, 52, false));
                face.Children.Add(new Border
                {
                    Width = 48, Height = 48, CornerRadius = new CornerRadius(24), Background = Ui.Br(cols[i]),
                    BorderBrush = i % 2 == 0 ? Ui.Br(Ui.Green) : Brushes.Transparent, BorderThickness = new Thickness(3),
                    Child = Center(Ui.Text(names[i].Substring(0, 1), 18, Ui.White))
                });
                people.Children.Add(face);
            }
            dc.Children.Add(people);
            dc.Children.Add(Ui.Text("Luca und Ben sprechen", 13, Ui.Dim, false));
            var dcCard = Card(dc, Logos.DiscordBlurple, 250, 300);
            dcCard.HorizontalAlignment = HorizontalAlignment.Left;
            g.Children.Add(dcCard);
            Rise(dcCard, 100, 30);

            var tm = new StackPanel { Margin = new Thickness(4) };
            tm.Children.Add(Ui.HStack(8, Logos.Teams(22), Ui.Text("Wochenplanung", 16, Ui.White)));
            var clock = Ui.Text("12:47", 42, Ui.White);
            clock.Margin = new Thickness(0, 22, 0, 4);
            tm.Children.Add(clock);
            tm.Children.Add(Ui.Text("6 Teilnehmer", 13, Ui.Dim, false));
            var btns = Ui.HStack(10, Round("", Ui.Br(Colors.White, 40)), Round("", Ui.Br(Colors.White, 40)), Round("", Ui.Br(Ui.Red)));
            btns.Margin = new Thickness(0, 26, 0, 0);
            tm.Children.Add(btns);
            var tmCard = Card(tm, Color.FromRgb(0x7B, 0x83, 0xEB), 250, 300);
            tmCard.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(tmCard, 1);
            g.Children.Add(tmCard);
            Rise(tmCard, 420, 30);
            return g;
        }

        Control CalendarWeather()
        {
            var g = new Grid { Width = 520, Height = 320 };
            var weather = RealPage("weather", Ui.Teal, 520, 206);
            weather.VerticalAlignment = VerticalAlignment.Top;
            g.Children.Add(weather);
            var cal = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };
            cal.Children.Add(Ui.HStack(10, Ui.Glyph("", 16, Ui.Br(Ui.Red)), Ui.Text("Gleich: Team-Treffen · 14:00", 15, Ui.White)));
            cal.Children.Add(Ui.Text("in 12 Minuten · Beitreten", 13, Ui.Br(Ui.Red), false));
            var calCard = Card(cal, Ui.Red, 520, 96);
            calCard.VerticalAlignment = VerticalAlignment.Bottom;
            g.Children.Add(calCard);
            Rise(calCard, 700, 30);
            return g;
        }

        Control NotesArt()
        {
            var g = new Grid { Width = 520, Height = 320 };
            var note = new Border
            {
                Width = 210, Height = 220, CornerRadius = new CornerRadius(18), Background = Ui.Br(Ui.Yellow, 235),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0),
                Padding = new Thickness(18),
                Child = new TextBlock { Text = "Einkaufen:\n• Katzenfutter\n• Kaffee\n• Akku für die Maus", FontSize = 17, Foreground = new SolidColorBrush(Color.FromRgb(0x3A, 0x2E, 0x00)), FontWeight = FontWeight.SemiBold }
            };
            g.Children.Add(note);
            Pop(note, 100);
            var shelf = Card(Ui.HStack(12, FileTile("Urlaub.jpg", Ui.Teal), FileTile("Rechnung.pdf", Ui.Red), FileTile("Notizen.txt", Ui.Blue)), ShelfActivity.Tint, 280, 130);
            shelf.HorizontalAlignment = HorizontalAlignment.Right; shelf.VerticalAlignment = VerticalAlignment.Top; shelf.Margin = new Thickness(0, 20, 0, 0);
            g.Children.Add(shelf);
            Rise(shelf, 450, 30);
            var clip = new StackPanel();
            foreach (var s in new[] { "„Bis morgen um 9!“", "Link zur Präsentation", "Bildschirmfoto 14:02" })
                clip.Children.Add(Ui.HStack(8, Ui.Glyph("", 13, Ui.Br(Ui.Teal)), Ui.Text(s, 13.5, Ui.White, false)));
            var clipCard = Card(clip, Ui.Teal, 280, 120);
            clipCard.HorizontalAlignment = HorizontalAlignment.Right; clipCard.VerticalAlignment = VerticalAlignment.Bottom; clipCard.Margin = new Thickness(0, 0, 0, 20);
            g.Children.Add(clipCard);
            Rise(clipCard, 800, 30);
            return g;
        }

        static Control FileTile(string name, Color c)
        {
            var icon = new Border { Width = 46, Height = 46, CornerRadius = new CornerRadius(12), Background = Ui.Br(c, 70), Child = Center(Ui.Glyph("", 20, Ui.Br(c))) };
            var l = Ui.Text(name, 11, Ui.Dim, false);
            l.HorizontalAlignment = HorizontalAlignment.Center;
            return Ui.VStack(4, icon, l);
        }

        Control GitHubSystem()
        {
            var g = new Grid();
            var gh = RealPage("github", Ui.WhiteC);
            g.Children.Add(gh);
            if (Calm) return g;
            // nach der Hälfte dreht die Karte sich zum Systemmonitor
            At(Cur.Seconds * 0.5, () =>
            {
                var sc = new ScaleTransform(1, 1);
                gh.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
                gh.RenderTransform = sc;
                var a = new DoubleAnimation(0, Ms(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
                a.Completed += (s, e) =>
                {
                    g.Children.Remove(gh);
                    var sys = RealPage("system", SystemActivity.Tint);
                    var sc2 = new ScaleTransform(0, 1);
                    sys.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
                    sys.RenderTransform = sc2;
                    g.Children.Add(sys);
                    sc2.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, Ms(420)) { EasingFunction = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseOut } });
                };
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, a);
            });
            return g;
        }

        Control ToolsArt()
        {
            var keys = new[] { "terminal", "prompter", "mirror", "focus", "pomodoro", "screenshot", "ocr", "worldclock" };
            var grid = new UniformGrid { Columns = 4, Width = 520, Height = 300 };
            int k = 0;
            foreach (var key in keys)
            {
                var t = DashTiles.Get(key);
                if (t == null) continue;
                var c = t.Tint.R + t.Tint.G + t.Tint.B < 150 ? Ui.Gray : t.Tint;
                var box = new Border { Width = 70, Height = 70, CornerRadius = new CornerRadius(20), Background = Ui.Br(c, 45), Child = Center(Ui.Glyph(t.Glyph, 26, Ui.Br(c))) };
                var l = Ui.Text(t.Label, 12.5, Ui.Dim, false);
                l.HorizontalAlignment = HorizontalAlignment.Center;
                var cell = Ui.VStack(6, box, l);
                cell.HorizontalAlignment = HorizontalAlignment.Center; cell.VerticalAlignment = VerticalAlignment.Center;
                grid.Children.Add(cell);
                Pop(cell, 80 + 90 * k++);
            }
            return grid;
        }

        Control CatsArt()
        {
            var g = new Grid { Width = 540, Height = 330 };
            var floor = new Border { Height = 10, CornerRadius = new CornerRadius(5), Background = new SolidColorBrush(Color.FromRgb(0xB8, 0x8A, 0x5A)), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 10, 40) };
            g.Children.Add(floor);
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 48) };
            var cats = new List<CatView>();
            foreach (var cfg in ShowCats())
            {
                CatView v;
                try { v = new CatView(cfg, 92); } catch (Exception ex) { Program.Log(ex); continue; }
                v.Margin = new Thickness(6, 0, 6, 0);
                v.VerticalAlignment = VerticalAlignment.Bottom;
                row.Children.Add(v);
                cats.Add(v);
            }
            g.Children.Add(row);
            var names = Ui.Text(ownCats ? string.Join(" · ", ShowCats().Select(c => string.IsNullOrWhiteSpace(c.Name) ? "Katze" : c.Name)) : "Krone · Kopfhörer · Wüstenmantel · Brille · Partyhut", 13, Ui.Dim, false);
            names.HorizontalAlignment = HorizontalAlignment.Center; names.VerticalAlignment = VerticalAlignment.Bottom; names.Margin = new Thickness(0, 0, 0, 12);
            g.Children.Add(names);
            // hereinlaufen von der Seite, dann hüpfen, schauen, schnurren – reihum
            for (int i = 0; i < cats.Count; i++)
            {
                var v = cats[i];
                if (!Calm)
                {
                    var tr = new TranslateTransform(-700, 0);
                    v.RenderTransform = tr;
                    tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-700, 0, Ms(900)) { BeginTime = TimeSpan.FromMilliseconds(500 + i * 220), EasingFunction = new BackEase { Amplitude = 0.25, EasingMode = EasingMode.EaseOut } });
                }
                int k = i;
                At(1.8 + k * 0.35, () => { try { v.Wake(); v.Hop(); } catch { } });
                At(3.6 + k * 0.3, () => { try { v.Look(); } catch { } });
                At(5.2 + k * 0.25, () => { try { v.Hop(); } catch { } });
                At(6.6 + k * 0.2, () => { try { v.Purr(); } catch { } });
                At(8.0 + k * 0.15, () => { try { v.Swish(); v.Hop(); } catch { } });
            }
            return g;
        }

        bool ownCats => (host.Settings.Cats?.Count(c => c != null) ?? 0) >= 3;

        /// <summary>Deine Katzen – oder fünf Beispielkatzen mit Kostümen.</summary>
        IEnumerable<CatConfig> ShowCats()
        {
            var mine = host.Settings.Cats?.Where(c => c != null).Take(5).ToList() ?? new List<CatConfig>();
            if (ownCats) return mine;
            return new[]
            {
                new CatConfig { Name = "Mimi", Breed = "black", Accessory = "crown", AccessoryColor = "#FFD60A", Mood = "playful" },
                new CatConfig { Name = "Simba", Breed = "orange", Accessory = "headphones", AccessoryColor = "#FF375F", Mood = "playful" },
                new CatConfig { Name = "Luna", Breed = "siam", Accessory = "desertcloak", Mood = "calm" },
                new CatConfig { Name = "Felix", Breed = "tuxedo", Accessory = "glasses", Mood = "playful" },
                new CatConfig { Name = "Nala", Breed = "calico", Accessory = "hat", AccessoryColor = "#0A84FF", Mood = "playful" },
            };
        }

        Control Done()
        {
            var g = new Grid();
            var check = new Grid { Width = 110, Height = 110 };
            check.Children.Add(Ripple(Ui.Green, 0.2, 2.4, 110));
            check.Children.Add(new Ellipse { Fill = Ui.Br(Ui.Green) });
            check.Children.Add(Center(Ui.Glyph("", 50, Ui.White)));
            Pop(check, 100, 0.3);
            var t = Ui.Text(Chapters[^1].Title, 44, Ui.White);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            var s = Ui.Text(Chapters[^1].Sub, 16, Ui.Dim, false);
            s.HorizontalAlignment = HorizontalAlignment.Center; s.TextAlignment = TextAlignment.Center; s.TextWrapping = TextWrapping.Wrap; s.MaxWidth = 620;
            var btn = new Border
            {
                Background = Ui.Br(Ui.Green), CornerRadius = new CornerRadius(20), Padding = new Thickness(34, 8, 34, 9), HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 10, 0, 0), Cursor = new Cursor(StandardCursorType.Hand), Child = Ui.Text("Fertig", 17, Ui.White)
            };
            WpfEvents.LeftDown(btn, (o, e) => e.Handled = true);
            WpfEvents.LeftUp(btn, (o, e) => { e.Handled = true; Close(); });
            var col = Ui.VStack(12, check, t, s, btn);
            col.HorizontalAlignment = HorizontalAlignment.Center; col.VerticalAlignment = VerticalAlignment.Center;
            Rise(t, 350, 20); Rise(s, 550, 14); Rise(btn, 800, 14);
            g.Children.Add(col);
            return g;
        }

        // ------------------------------------------------------------------ Hinweise in der Bühne (echte Hinweis-Pillen)

        /// <summary>Kleiner Bildschirm mit Insel oben: zeigt echte Hinweis-Pillen nacheinander, die Pille verwandelt sich federnd.</summary>
        /// <summary>Freies Licht an der kleinen Insel im Kapitel „Hinweise und Animationen“: dieselbe Zeichnung wie am Bildschirm (FreieLichter.cs).</summary>
        void DeskLight(Desk d, string kind, Color c)
        {
            d.Label.Text = "Licht am Rand – " + Lights.NameOf(kind);
            if (Calm) return;
            var back = new Lichtebene(); var front = new Lichtebene();
            d.Box.Children.Insert(0, back);
            d.Box.Children.Add(front);
            Schein.Los(kind, new Scheinort { Vorne = front, Hinten = back, Form = () => d.Box.Bounds.Size, Rand = (w, h) => Wegtafel.Pill(w, h, h / 2, 1) },
                c, Farben.Mische(c, Colors.White, 0.45), 1, 1, false, () => { d.Box.Children.Remove(front); d.Box.Children.Remove(back); });
        }

        sealed class Desk
        {
            public Control Root;
            public Grid Box;          // Größe der Pille (wird animiert)
            public Border Pill, Ring;
            public StackPanel Below;  // gestapelte Hinweise darunter
            public TextBlock Label;
        }

        Desk MakeDesk(Color tint)
        {
            var d = new Desk();
            var wall = Gradient.Linear(Color.FromRgb(0x2A, 0x2F, 0x5A), Color.FromRgb(0x5A, 0x2A, 0x4E), 45);
            var g = new Grid { ClipToBounds = true };
            d.Ring = new Border
            {
                CornerRadius = new CornerRadius(999), BorderThickness = new Thickness(3), Margin = new Thickness(-6), Opacity = 0, IsHitTestVisible = false,
                BorderBrush = Gradient.Linear(new GradientStopCollection { new GradientStop(Ui.Yellow, 0), new GradientStop(Ui.Pink, 0.5), new GradientStop(Ui.Blue, 1) }, new Point(0, 0), new Point(1, 1))
            };
            d.Pill = new Border { Background = Brushes.Black, CornerRadius = new CornerRadius(999), ClipToBounds = true, RenderTransformOrigin = new RelativePoint(0.5, 0, RelativeUnit.Relative) };
            d.Box = new Grid { Width = 110, Height = 32, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 14, 0, 0) };
            d.Box.Children.Add(d.Ring);
            d.Box.Children.Add(d.Pill);
            var col = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, LayoutTransform = new ScaleTransform(1.2, 1.2) };
            col.Children.Add(d.Box);
            d.Below = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
            col.Children.Add(d.Below);
            g.Children.Add(col);
            d.Label = Ui.Text("", 15, Ui.White);
            d.Label.HorizontalAlignment = HorizontalAlignment.Center;
            d.Label.VerticalAlignment = VerticalAlignment.Bottom;
            d.Label.Margin = new Thickness(0, 0, 0, 18);
            g.Children.Add(d.Label);
            var card = Card(g, tint);
            card.Background = wall;
            card.Padding = new Thickness(0);
            d.Root = card;
            return d;
        }

        /// <summary>Pille auf diesen Hinweis umstellen: Inhalt blendet über, Größe federt, kurzer „Tropfen“.</summary>
        void DeskShow(Desk d, GenericActivity g, string label)
        {
            g.Host = host;
            Control el = null;
            try { el = g.BuildCompact(); } catch (Exception ex) { Program.Log(ex); }
            double w = g.CompactWidth, h = g.CompactHeight;
            var old = d.Pill.Child as Control;
            if (el != null) { el.Opacity = 0; el.Width = Math.Max(0, w - el.Margin.Left - el.Margin.Right); el.Height = Math.Max(0, h - el.Margin.Top - el.Margin.Bottom); el.HorizontalAlignment = HorizontalAlignment.Left; el.VerticalAlignment = VerticalAlignment.Top; }
            var host2 = new Grid();
            if (old != null) { d.Pill.Child = null; host2.Children.Add(old); old.BeginAnimation(Control.OpacityProperty, new DoubleAnimation(0, Ms(140))); }
            if (el != null) { host2.Children.Add(el); el.BeginAnimation(Control.OpacityProperty, new DoubleAnimation(0, 1, Ms(260)) { BeginTime = TimeSpan.FromMilliseconds(Calm ? 0 : 160) }); }
            d.Pill.Child = host2;
            var spring = new ElasticEase { Oscillations = 1, Springiness = 7, EasingMode = EasingMode.EaseOut };
            d.Pill.CornerRadius = new CornerRadius(h / 2);   // runde Enden wie bei der echten Insel (kein Oval)
            d.Ring.CornerRadius = new CornerRadius(h / 2 + 6);
            d.Box.BeginAnimation(Control.WidthProperty, new DoubleAnimation(w, Ms(650)) { EasingFunction = spring });
            d.Box.BeginAnimation(Control.HeightProperty, new DoubleAnimation(h, Ms(650)) { EasingFunction = spring });
            if (!Calm)
            {
                var sc = new ScaleTransform(1, 1);
                d.Pill.RenderTransform = sc;
                var drip = new DoubleAnimationUsingKeyFrames { Duration = S(0.5) };
                drip.KeyFrames.Add(new EasingDoubleKeyFrame(1.12, KeyTime.FromPercent(0.3), new QuadraticEase()));
                drip.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromPercent(1), new ElasticEase { Oscillations = 1, Springiness = 4 }));
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, drip);
            }
            d.Label.Text = label;
            Rise(d.Label, 0, 10);
        }

        void DeskRing(Desk d, bool on)
        {
            if (!on) { d.Ring.BeginAnimation(Control.OpacityProperty, new DoubleAnimation(0, Ms(300))); return; }
            var pulse = new DoubleAnimation(0.35, 1, S(0.7)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() };
            d.Ring.BeginAnimation(Control.OpacityProperty, Calm ? new DoubleAnimation(1, Ms(1)) : pulse);
            if (!Calm && d.Ring.BorderBrush is LinearGradientBrush lg)
            {
                var rot = new RotateTransform(0);
                lg.Transform = rot;
                lg.TransformOrigin = RelativePoint.Center;
                rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, S(1.6)) { RepeatBehavior = RepeatBehavior.Forever });
            }
        }

        void DeskStack(Desk d, GenericActivity g)
        {
            g.Host = host;
            Control el = null;
            try { el = g.BuildCompact(); } catch (Exception ex) { Program.Log(ex); }
            if (el == null) return;
            el.Width = Math.Max(0, g.CompactWidth - el.Margin.Left - el.Margin.Right); el.Height = Math.Max(0, g.CompactHeight - el.Margin.Top - el.Margin.Bottom);
            var b = new Border { Background = Brushes.Black, CornerRadius = new CornerRadius(g.CompactHeight / 2), ClipToBounds = true, Child = el, Margin = new Thickness(0, 0, 0, 6), HorizontalAlignment = HorizontalAlignment.Center };
            d.Below.Children.Add(b);
            Rise(b, 0, -24);
        }

        void DeskClear(Desk d)
        {
            foreach (Control c in d.Below.Children.Cast<Control>().ToList())
            {
                var x = c;
                var a = new DoubleAnimation(0, Ms(250));
                a.Completed += (s, e) => d.Below.Children.Remove(x);
                x.BeginAnimation(Control.OpacityProperty, a);
            }
        }

        static string G(string key, string fallback) => DashTiles.Get(key)?.Glyph ?? fallback;

        Control AlertsLive()
        {
            var d = MakeDesk(Ui.Orange);
            At(0.6, () => DeskShow(d, new GenericActivity { Banner = true, Glyph = G("messages", ""), Accent = Ui.Green, Title = "Lena", Subtitle = "Bist du heute Abend dabei?" }, "Nachricht – mit App-Logo"));
            At(3.6, () => DeskShow(d, new GenericActivity { Glyph = "", Accent = Ui.Green, LeftText = "Lädt", RightFactory = () => Ui.Text("78 %", 13.5, Ui.Br(Ui.Green), true, true), CompactW = 250 }, "Laden – Akku mit Blitz"));
            At(6.6, () => { DeskShow(d, new GenericActivity { Banner = true, Glyph = "", Accent = Ui.Teal, Title = "Urlaubsfotos.zip", Subtitle = "Download fertig · 248 MB" }, "Lichtring um die Insel"); DeskRing(d, true); });
            At(9.6, () =>
            {
                DeskRing(d, false);
                DeskShow(d, new GenericActivity { Banner = true, Glyph = G("timer", ""), Accent = Ui.Orange, Title = "Pizza ist fertig", Subtitle = "Timer abgelaufen" }, "Mehrere Hinweise gleichzeitig");
                At(0.5, () => DeskStack(d, new GenericActivity { Glyph = "", Accent = Ui.Blue, LeftText = "Lautstärke", RightFactory = () => Ui.Text("60 %", 13.5, Ui.Br(Ui.Blue), true, true), CompactW = 230 }));
                At(1.0, () => DeskStack(d, new GenericActivity { Glyph = G("clipboard", ""), Accent = Ui.Teal, LeftText = "Kopiert", RightFactory = () => Ui.Text("Link", 13.5, Ui.Br(Ui.Teal), true, true), CompactW = 210 }));
            });
            At(14.2, () => DeskLight(d, "lichtstoss", Ui.Blue));
            At(16.4, () => DeskLight(d, "bluetenfest", Ui.Pink));
            At(19.2, () => DeskLight(d, "wellenschlag", Ui.Teal));
            At(13.4, () => { DeskClear(d); DeskShow(d, new GenericActivity { Glyph = "", LeftText = "", CompactW = 110 }, ""); });
            return d.Root;
        }

        Control MessagesLive()
        {
            var d = MakeDesk(Ui.Green);
            At(0.6, () => DeskShow(d, new GenericActivity { Banner = true, Glyph = G("messages", ""), Accent = Ui.Green, Title = "Lena · WhatsApp", Subtitle = "Bist du heute Abend dabei?" }, "Nachricht kommt an"));
            At(3.4, () => DeskShow(d, new GenericActivity { Banner = true, Glyph = "", Accent = Ui.Green, Title = "Antwort gesendet", Subtitle = "„Bin um 8 da!“" }, "Antworten direkt in der Insel"));
            At(6.0, () => DeskShow(d, new GenericActivity { Banner = true, IconFactory = s => Logos.Discord(s), Accent = Logos.DiscordBlurple, Title = "Luca · Discord", Subtitle = "Kommst du heute noch online?" }, "Jede App mit eigenem Logo"));
            At(8.6, () => { DeskShow(d, new GenericActivity { Banner = true, Glyph = "", Accent = Ui.Green, Title = "Mama", Subtitle = "Eingehender Anruf", RightFactory = CallButtons, CompactW = 380 }, "Anruf annehmen oder ablehnen"); DeskRing(d, true); });
            return d.Root;
        }

        // ------------------------------------------------------------------ Ringe neben der Insel

        /// <summary>Nachgebauter Ring auf dem kleinen Bildschirm (Aussehen wie RingView in Fenster/Ringe.cs).</summary>
        sealed class MiniRing
        {
            public Border Box;
            public Grid Content;
            public Func<Control> Small;
            public Control Icon, Text;   // der kleine Ring steht immer links, der Text blendet daneben ein und aus
        }

        MiniRing NewRing(Color color, double fill, Func<Control> inner)
        {
            var r = new MiniRing
            {
                Content = new Grid { ClipToBounds = true },
                Small = () =>
                {
                    if (fill <= 0) return Center(inner());   // „+3“ ohne Bogen
                    var t = new TimerRing(28, 2.6, color);
                    t.Set(fill, false);
                    t.Children.Add(Center(inner()));
                    return Center(t);
                }
            };
            RingIcon(r, r.Small());
            r.Box = new Border { Background = Brushes.Black, CornerRadius = new CornerRadius(18), Width = 0, Height = 36, Opacity = 0, Child = r.Content };
            return r;
        }

        void RingSize(MiniRing r, double w, double op, Thickness margin, Action done = null)
        {
            // dieselben Regeln wie beim echten Kreis (Fenster/Bewegung.cs)
            bool smooth = Ui.Clean || w <= 36;
            IEasingFunction soft = IslandWindow.ShapeMotion.SmoothEase;
            var a = new DoubleAnimation(w, Ms(IslandWindow.ShapeMotion.Ms(smooth))) { EasingFunction = smooth ? soft : new SpringEase() };
            if (done != null) a.Completed += (s, e) => done();
            r.Box.BeginAnimation(Control.WidthProperty, a);
            r.Box.BeginAnimation(Control.MarginProperty, new ThicknessAnimation(margin, Ms(IslandWindow.ShapeMotion.Ms(true))) { EasingFunction = soft });
            r.Box.BeginAnimation(Control.OpacityProperty, new DoubleAnimation(op, Ms(220)));
        }

        /// <summary>Ring erscheint auf einer Seite; at = Platz von links in dieser Gruppe (-1 = außen rechts).</summary>
        void RingIn(StackPanel side, MiniRing r, bool left, int at = -1)
        {
            if (r.Box.Parent is Panel p) p.Children.Remove(r.Box);
            r.Box.BeginAnimation(Control.WidthProperty, null);
            if (at < 0) side.Children.Add(r.Box); else side.Children.Insert(at, r.Box);
            RingSize(r, 36, 1, left ? new Thickness(0, 0, 6, 0) : new Thickness(6, 0, 0, 0));
        }

        void RingOut(MiniRing r, Action done = null) => RingSize(r, 0, 0, new Thickness(0), () =>
        {
            if (r.Box.Parent is Panel p) p.Children.Remove(r.Box);
            done?.Invoke();
        });

        void FadeAway(MiniRing r, Control el, double ms)
        {
            if (el == null) return;
            var a = new DoubleAnimation(0, Ms(ms));
            a.Completed += (s, e) => r.Content.Children.Remove(el);
            el.BeginAnimation(Control.OpacityProperty, a);
        }

        /// <summary>Zeichen des Rings tauschen (steht links an fester Stelle).</summary>
        void RingIcon(MiniRing r, Control el)
        {
            var slot = new Grid { Width = 36, HorizontalAlignment = HorizontalAlignment.Left };
            slot.Children.Add(el);
            FadeAway(r, r.Icon, 200);
            r.Content.Children.Add(slot);
            if (r.Icon != null) slot.BeginAnimation(Control.OpacityProperty, new DoubleAnimation(0, 1, Ms(280)));
            r.Icon = slot;
        }

        /// <summary>Ring wird breit und zeigt seinen Text.</summary>
        void RingOpen(MiniRing r, double w, string title, string sub)
        {
            var text = Ui.HStack(7, Ui.Text(title, 12.5, Ui.White), Ui.Text(sub, 12.5, Ui.Dim, false));
            text.Margin = new Thickness(39, 0, 0, 0);
            text.HorizontalAlignment = HorizontalAlignment.Left;
            text.VerticalAlignment = VerticalAlignment.Center;
            r.Text = text;
            r.Content.Children.Add(text);
            text.BeginAnimation(Control.OpacityProperty, new DoubleAnimation(0, 1, Ms(280)));
            RingSize(r, w, 1, new Thickness(6, 0, 0, 0));
        }

        /// <summary>Wie beim echten Kreis: Der Text blendet aus, der Ring bleibt stehen und die Pille wird schmal.</summary>
        void RingClose(MiniRing r)
        {
            FadeAway(r, r.Text, 110);
            r.Text = null;
            r.Box.BeginAnimation(Control.WidthProperty, new DoubleAnimation(36, Ms(IslandWindow.ShapeMotion.Ms(true))) { EasingFunction = IslandWindow.ShapeMotion.SmoothEase });
        }

        /// <summary>Licht um einen Ring, wenn ein Hinweis darin aufgeht.</summary>
        void RingShine(MiniRing r, Color c)
        {
            var turn = new RotateTransform(0);
            var shine = Gradient.Linear(new GradientStops { new GradientStop(c, 0), new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 0.6) }, new Point(0, 0), new Point(1, 1));
            shine.Transform = turn; shine.TransformOrigin = RelativePoint.Center;
            var light = new Border
            {
                CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1.6), IsHitTestVisible = false,
                BorderBrush = shine
            };
            r.Content.Children.Add(light);
            if (!Calm) turn.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 720, S(2.2)));
            var a = new DoubleAnimationUsingKeyFrames { Duration = S(2.2) };
            a.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0)));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(0.15)));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(0.75)));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
            a.Completed += (s, e) => r.Content.Children.Remove(light);
            light.BeginAnimation(Control.OpacityProperty, a);
        }

        /// <summary>Kapitel „Ringe“: auftauchen, breit werden, Hinweis im Ring, Seite wechseln, Rangfolge tauschen, „+3“.</summary>
        Control RingsLive()
        {
            var d = MakeDesk(FocusActivity.Tint);
            // Insel in eine Reihe setzen: links Ringe, Insel, rechts Ringe
            var col = (StackPanel)d.Box.Parent;
            col.Children.Remove(d.Box);
            d.Box.Margin = new Thickness(0);
            StackPanel Side() => new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
            var left = Side();
            var right = Side();
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 0) };
            row.Children.Add(left); row.Children.Add(d.Box); row.Children.Add(right);
            col.Children.Insert(0, row);

            const string music = "\uE8D6";
            string timer = G("timer", "\uE916");
            MiniRing GlyphRing(string glyph, Color c, double fill) => NewRing(c, fill, () => Ui.Glyph(glyph, 12, Ui.Br(c)));
            MiniRing TextRing(string text, Color c, double fill) => NewRing(c, fill, () => Ui.Text(text, 11, Ui.White, true, true));
            var claude = TextRing("4m", Logos.ClaudeOrange, 0.35);
            var pizza = GlyphRing(timer, Ui.Orange, 0.6);
            var focus = GlyphRing(FocusActivity.Glyph, FocusActivity.Tint, 0.8);
            var holiday = TextRing("3", Countdowns.Tint, 0.88);
            var song = GlyphRing(music, Ui.Pink, 0.45);
            var more = TextRing("+3", Colors.White, 0);
            void Say(string text) { d.Label.Text = text; Rise(d.Label, 0, 10); }

            At(0.6, () => DeskShow(d, new GenericActivity { Glyph = music, Accent = Ui.Pink, LeftText = "Musik", RightFactory = () => Ui.Text("1:31", 13.5, Ui.Br(Ui.Pink), true, true), CompactW = 140 }, "Das Wichtigste steht in der Insel"));
            At(2.6, () => { Say("Der Rest wird zu kleinen Ringen"); RingIn(right, claude, false); });
            At(3.0, () => RingIn(right, pizza, false));
            At(3.4, () => RingIn(right, focus, false));
            At(3.8, () => RingIn(right, holiday, false));

            At(6.0, () =>
            {
                Say("Drüberfahren zeigt mehr");
                RingOpen(holiday, 138, "Urlaub", "3 Tage");
            });
            At(8.2, () => RingClose(holiday));

            At(9.0, () =>
            {
                // Claude ist fertig: der Hinweis geht in seinem Ring auf, die Insel bleibt ruhig
                Say("Hinweise gehen im passenden Ring auf");
                var done = new TimerRing(28, 2.6, Logos.ClaudeOrange);
                done.Set(1, false);
                done.Children.Add(Center(Ui.Text("✓", 12, Ui.Br(Logos.ClaudeOrange))));
                RingIcon(claude, Center(done));
                RingOpen(claude, 146, "Claude ist fertig", "");
                RingShine(claude, Logos.ClaudeOrange);
            });
            At(12.0, () => RingClose(claude));

            At(12.8, () =>
            {
                Say("Rechts, links oder abwechselnd");
                RingOut(pizza, () => RingIn(left, pizza, true));
                At(0.35, () => RingOut(holiday, () => RingIn(left, holiday, true, 0)));
            });

            At(15.6, () =>
            {
                // Timer rückt in die Insel, die Musik wird zum Ring
                DeskShow(d, new GenericActivity { Glyph = timer, Accent = Ui.Orange, LeftText = "Pizza", RightFactory = () => Ui.Text("4:12", 13.5, Ui.Br(Ui.Orange), true, true), CompactW = 140 }, "Du bestimmst die Rangfolge");
                RingOut(pizza, () => RingIn(left, song, true));
            });

            At(18.0, () => { Say("Zu viel auf einmal? Der letzte Ring zählt den Rest"); RingIn(right, more, false); });
            return d.Root;
        }

        static Control CallButtons()
        {
            var no = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = Ui.Br(Ui.Red), Child = Center(Ui.Glyph("", 12, Ui.White)) };
            var yes = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = Ui.Br(Ui.Green), Child = Center(Ui.Glyph("", 12, Ui.White)) };
            var row = Ui.HStack(6, no, yes);
            row.Margin = new Thickness(0, 0, 10, 0);
            return row;
        }

        /// <summary>Stille vor dem Finale: dunkle Bühne, ein kleiner Punkt atmet.</summary>
        Control Hush(Color c)
        {
            var g = new Grid();
            var dot = new Ellipse { Width = 14, Height = 14, Fill = Ui.Br(c), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative) };
            var sc = new ScaleTransform(1, 1);
            dot.RenderTransform = sc;
            if (!Calm)
            {
                var a = new DoubleAnimation(0.6, 1.6, S(0.8)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, a);
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, a);
            }
            g.Children.Add(dot);
            g.Children.Add(Ripple(c, 0.2, 1.6, 40));
            return g;
        }

        // ------------------------------------------------------------------ Effekte

        /// <summary>Konfetti über die ganze Insel.</summary>
        void Confetti()
        {
            if (overlay == null || Calm) return;
            var canvas = new Canvas { IsHitTestVisible = false };
            overlay.Children.Add(canvas);
            var rnd = new Random();
            Color[] cols = { Ui.Yellow, Ui.Pink, Ui.Blue, Ui.Green, Ui.Purple, Ui.Orange, Ui.Teal };
            double cx = IslandWindow.IntroW / 2, cy = IslandWindow.IntroH * 0.45;
            for (int i = 0; i < 110; i++)
            {
                var r = new Rectangle { Width = 6 + rnd.Next(7), Height = 4 + rnd.Next(6), RadiusX = 1.5, RadiusY = 1.5, Fill = Ui.Br(cols[i % cols.Length]) };
                var tg = new TransformGroup();
                var rot = new RotateTransform(rnd.Next(360));
                var tr = new TranslateTransform();
                tg.Children.Add(rot); tg.Children.Add(tr);
                r.RenderTransform = tg;
                Canvas.SetLeft(r, cx); Canvas.SetTop(r, cy);
                canvas.Children.Add(r);
                double ang = rnd.NextDouble() * Math.PI * 2, sp = 180 + rnd.NextDouble() * 420;
                double dx = Math.Cos(ang) * sp, dy = Math.Sin(ang) * sp * 0.6 - 120;
                var dur = S(1.6 + rnd.NextDouble() * 1.2);
                tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, dx, dur) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                var fall = new DoubleAnimationUsingKeyFrames { Duration = dur };
                fall.KeyFrames.Add(new EasingDoubleKeyFrame(dy, KeyTime.FromPercent(0.35), new CubicEase { EasingMode = EasingMode.EaseOut }));
                fall.KeyFrames.Add(new EasingDoubleKeyFrame(dy + 320, KeyTime.FromPercent(1), new QuadraticEase { EasingMode = EasingMode.EaseIn }));
                tr.BeginAnimation(TranslateTransform.YProperty, fall);
                rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(rot.Angle, rot.Angle + 360 + rnd.Next(540), dur));
                r.BeginAnimation(Control.OpacityProperty, new DoubleAnimation(1, 0, dur) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } });
            }
            var t = new DispatcherTimer { Interval = S(3.2) };
            t.Tick += (s, e) => { t.Stop(); overlay?.Children.Remove(canvas); };
            t.Start();
        }

        static Control Center(Control e) { e.HorizontalAlignment = HorizontalAlignment.Center; e.VerticalAlignment = VerticalAlignment.Center; return e; }

        static Border Round(string glyph, IBrush bg) => new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), Background = bg, Child = Center(Ui.Glyph(glyph, 16, Ui.White)) };

        static Border MiniIsland(double w, double h) => new Border
        {
            Width = w, Height = h, CornerRadius = new CornerRadius(30), Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x1E)),
            BorderBrush = Ui.Faint, BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };

        /// <summary>Lichtring, der sich ausdehnt und verblasst (Endlosschleife).</summary>
        Control Ripple(Color c, double delay, double period, double size = 70, bool big = true)
        {
            var e = new Ellipse
            {
                Width = size, Height = size, Stroke = Ui.Br(c), StrokeThickness = 2, Opacity = 0, IsHitTestVisible = false,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative)
            };
            var sc = new ScaleTransform(0.3, 0.3);
            e.RenderTransform = sc;
            if (Calm) return e;
            var dur = S(period * 0.8);
            var grow = new DoubleAnimation(0.3, big ? 4.2 : 1.6, dur) { BeginTime = S(delay), RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var fade = new DoubleAnimationUsingKeyFrames { BeginTime = S(delay), RepeatBehavior = RepeatBehavior.Forever, Duration = dur };
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(big ? 0.35 : 0.6, KeyTime.FromPercent(0.1)));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
            sc.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            sc.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
            e.BeginAnimation(Control.OpacityProperty, fade);
            return e;
        }

        IBrush Shimmer()
        {
            var b = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative), SpreadMethod = GradientSpreadMethod.Reflect,
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Ui.Yellow, 0), new GradientStop(Ui.Orange, 0.3), new GradientStop(Colors.White, 0.5),
                    new GradientStop(Ui.Pink, 0.7), new GradientStop(Ui.Purple, 1)
                }
            };
            var tr = new TranslateTransform();
            b.Transform = tr;   // Avalonia: Verschiebung in Pixeln statt relativ
            if (!Calm)
                tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-160, 160, S(2.6)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
            return b;
        }

        void Rise(Control e, double delayMs, double dy, bool zoom = false)
        {
            if (Calm) return;
            var tg = new TransformGroup();
            var sc = new ScaleTransform(zoom ? 0.8 : 1, zoom ? 0.8 : 1);
            var tr = new TranslateTransform(0, dy);
            tg.Children.Add(sc); tg.Children.Add(tr);
            e.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
            e.RenderTransform = tg;
            e.Opacity = 0;
            var begin = TimeSpan.FromMilliseconds(delayMs);
            e.BeginAnimation(Control.OpacityProperty, new DoubleAnimation(0, 1, Ms(450)) { BeginTime = begin });
            tr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(dy, 0, Ms(620)) { BeginTime = begin, EasingFunction = new BackEase { Amplitude = 0.3, EasingMode = EasingMode.EaseOut } });
            if (zoom)
            {
                var z = new DoubleAnimation(0.8, 1, Ms(900)) { BeginTime = begin, EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 5, EasingMode = EasingMode.EaseOut } };
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, z);
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, z);
            }
        }

        void Pop(Control e, double delayMs, double from = 0.4)
        {
            if (Calm) return;
            var sc = new ScaleTransform(from, from);
            e.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
            e.RenderTransform = sc;
            e.Opacity = 0;
            var begin = TimeSpan.FromMilliseconds(delayMs);
            var spring = new DoubleAnimation(from, 1, Ms(650)) { BeginTime = begin, EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 5, EasingMode = EasingMode.EaseOut } };
            sc.BeginAnimation(ScaleTransform.ScaleXProperty, spring);
            sc.BeginAnimation(ScaleTransform.ScaleYProperty, spring);
            e.BeginAnimation(Control.OpacityProperty, new DoubleAnimation(0, 1, Ms(280)) { BeginTime = begin });
        }

        static DoubleAnimationUsingKeyFrames LoopFrames(double a, double b, double startAt, double period, IEasingFunction ease)
        {
            var k = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = S(period) };
            k.KeyFrames.Add(new DiscreteDoubleKeyFrame(a, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            k.KeyFrames.Add(new DiscreteDoubleKeyFrame(a, KeyTime.FromTimeSpan(S(startAt))));
            k.KeyFrames.Add(new EasingDoubleKeyFrame(b, KeyTime.FromTimeSpan(S(startAt + 0.55)), ease));
            k.KeyFrames.Add(new DiscreteDoubleKeyFrame(b, KeyTime.FromTimeSpan(S(period - 0.5))));
            k.KeyFrames.Add(new EasingDoubleKeyFrame(a, KeyTime.FromTimeSpan(S(period - 0.1)), new QuadraticEase()));
            return k;
        }

        static void Loop(AvaloniaObject e, AvaloniaProperty p, double a, double b, double startAt, double period, IEasingFunction ease) =>
            e.BeginAnimation(p, LoopFrames(a, b, startAt, period, ease));
    }
}
