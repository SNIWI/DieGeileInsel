using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace DynamicIsland
{
    /// <summary>Ein Agent im Büro: eine Claude-Code-Sitzung (oder ein Beispiel-Agent).</summary>
    public sealed class OfficeAgent
    {
        public string Key = "", Project = "", Action = "", Prompt = "";
        public ClaudeState State;
        public DateTime Since = DateTime.Now;
        /// <summary>Echte Sitzung (null = Beispiel).</summary>
        public ClaudeActivity Session;
        public bool NeedsYou => State == ClaudeState.Waiting;
    }

    /// <summary>
    /// Seite „Büro“: ein kleines Büro mit allen laufenden Claude-Agenten. Jeder sitzt an seinem Schreibtisch und tippt,
    /// solange er arbeitet. Braucht einer deine Erlaubnis, steht er auf, geht am Tisch vorbei nach vorne und meldet sich
    /// mit einer Sprechblase. Fertige Agenten lehnen sich mit einem Haken zurück. Unten: mit dem gewählten Agenten sprechen
    /// (Windows-Spracherkennung) – der Text landet in seinem Fenster.
    /// </summary>
    public sealed class OfficeActivity : Activity
    {
        public const string Glyph = "";   // Gebäude/Büro
        const double W = 412, H = 150;           // Szene
        readonly IslandWindow host;
        Canvas scene, deskLayer;
        TextBlock subtitle, emptyText, targetText;
        TextBox input;
        TextBlock placeholder, micGlyph;
        Border micButton;
        readonly Dictionary<string, AgentView> views = new();
        string selected;
        VoiceInput voice;

        public OfficeActivity(IslandWindow h)
        {
            host = h;
            Id = "office";
            Priority = 1;
        }

        public override double CompactWidth => 220;
        public override Size ExpandedSize => new Size(460, 330);

        public override FrameworkElement BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(ClaudeTracker.Orange)), Ui.Text("Büro", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override FrameworkElement BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(ClaudeTracker.Orange));

        public override void OnRemoved() { _ = voice?.StopAsync(); }

        public override FrameworkElement BuildExpanded()
        {
            views.Clear();
            var root = new Grid { Margin = new Thickness(24, 10, 24, 12) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Kopf
            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var title = Ui.Text("Büro", 19, Ui.White);
            subtitle = Ui.Text("", 11.5, Ui.Dim, false);
            subtitle.Margin = new Thickness(10, 0, 0, 2);
            subtitle.VerticalAlignment = VerticalAlignment.Bottom;
            var titles = Ui.HStack(0, title, subtitle);
            titles.VerticalAlignment = VerticalAlignment.Center;
            var gear = Ui.CircleButton("", () => host.OpenSetup("claude"), 30);
            gear.ToolTip = "Claude & Büro einstellen";
            Grid.SetColumn(gear, 1);
            head.Children.Add(titles); head.Children.Add(gear);
            root.Children.Add(head);

            // Szene
            scene = new Canvas { Width = W, Height = H, ClipToBounds = true, Margin = new Thickness(0, 6, 0, 6), HorizontalAlignment = HorizontalAlignment.Center };
            DrawRoom();
            deskLayer = new Canvas { Width = W, Height = H };
            scene.Children.Add(deskLayer);
            emptyText = Ui.Text("Keine Agenten aktiv – starte Claude Code", 12, Ui.Dim, false);
            emptyText.Width = W; emptyText.TextAlignment = TextAlignment.Center;
            Canvas.SetTop(emptyText, 108);
            scene.Children.Add(emptyText);
            var sceneBox = new Border { CornerRadius = new CornerRadius(14), ClipToBounds = true, Child = scene, HorizontalAlignment = HorizontalAlignment.Center };
            sceneBox.Clip = new RectangleGeometry(new Rect(0, 6, W, H), 14, 14);
            Grid.SetRow(sceneBox, 1);
            root.Children.Add(sceneBox);

            // Sprechen
            var vb = BuildVoiceBar();
            Grid.SetRow(vb, 2);
            root.Children.Add(vb);
            Update();
            return root;
        }

        // ------------------------------------------------------------------
        //  Raum: Wand mit Fenster und Uhr, Boden, Pflanze
        // ------------------------------------------------------------------
        void DrawRoom()
        {
            var wall = new Rectangle { Width = W, Height = 64, Fill = new LinearGradientBrush(Color.FromRgb(0x2A, 0x2A, 0x31), Color.FromRgb(0x20, 0x20, 0x26), 90) };
            var floor = new Rectangle { Width = W, Height = H - 64, Fill = new LinearGradientBrush(Color.FromRgb(0x2E, 0x2B, 0x29), Color.FromRgb(0x24, 0x22, 0x21), 90) };
            Canvas.SetTop(floor, 64);
            var skirting = new Rectangle { Width = W, Height = 2, Fill = Ui.Br(Color.FromRgb(0x3A, 0x38, 0x36)) };
            Canvas.SetTop(skirting, 63);
            scene.Children.Add(wall); scene.Children.Add(floor); scene.Children.Add(skirting);
            // Dielen
            for (int i = 1; i < 6; i++)
            {
                var l = new Line { X1 = 0, X2 = W, Y1 = 64 + i * 15, Y2 = 64 + i * 15, Stroke = Ui.Br(Colors.Black, 40), StrokeThickness = 1 };
                scene.Children.Add(l);
            }
            // Fenster mit Himmel (Tag hell, Nacht dunkel mit Mond)
            bool day = DateTime.Now.Hour is >= 7 and < 19;
            var sky = new Border
            {
                Width = 64, Height = 34, CornerRadius = new CornerRadius(3), BorderBrush = Ui.Br(Color.FromRgb(0x45, 0x45, 0x4D)), BorderThickness = new Thickness(2.5),
                Background = day ? new LinearGradientBrush(Color.FromRgb(0x5A, 0xB4, 0xF0), Color.FromRgb(0xA6, 0xD8, 0xF7), 90)
                                 : new LinearGradientBrush(Color.FromRgb(0x10, 0x18, 0x34), Color.FromRgb(0x24, 0x30, 0x58), 90)
            };
            var cross = new Canvas();
            cross.Children.Add(new Line { X1 = 29.5, X2 = 29.5, Y1 = 0, Y2 = 30, Stroke = Ui.Br(Color.FromRgb(0x45, 0x45, 0x4D)), StrokeThickness = 2 });
            if (!day) { var moon = new Ellipse { Width = 7, Height = 7, Fill = Ui.Br(Color.FromRgb(0xF5, 0xF0, 0xD0)) }; Canvas.SetLeft(moon, 44); Canvas.SetTop(moon, 6); cross.Children.Add(moon); }
            else { var cloud = new Ellipse { Width = 16, Height = 6, Fill = Ui.Br(Colors.White, 200) }; Canvas.SetLeft(cloud, 8); Canvas.SetTop(cloud, 8); cross.Children.Add(cloud); }
            sky.Child = cross;
            Canvas.SetLeft(sky, W - 92); Canvas.SetTop(sky, 12);
            scene.Children.Add(sky);
            // Uhr
            var clock = new Grid { Width = 18, Height = 18 };
            clock.Children.Add(new Ellipse { Fill = Ui.Br(Color.FromRgb(0xE8, 0xE8, 0xEC)), Stroke = Ui.Br(Color.FromRgb(0x45, 0x45, 0x4D)), StrokeThickness = 1.5 });
            var n = DateTime.Now;
            var hands = new Canvas();
            hands.Children.Add(new Line { X1 = 9, Y1 = 9, X2 = 9, Y2 = 4.5, Stroke = Brushes.Black, StrokeThickness = 1.4, RenderTransform = new RotateTransform((n.Hour % 12 + n.Minute / 60.0) * 30, 9, 9) });
            hands.Children.Add(new Line { X1 = 9, Y1 = 9, X2 = 9, Y2 = 3, Stroke = Brushes.Black, StrokeThickness = 1, RenderTransform = new RotateTransform(n.Minute * 6, 9, 9) });
            clock.Children.Add(hands);
            Canvas.SetLeft(clock, 40); Canvas.SetTop(clock, 18);
            scene.Children.Add(clock);
            // Pflanze
            var plant = new Canvas();
            var pot = new Path { Data = Geometry.Parse("M0,0 L14,0 L12,13 L2,13 Z"), Fill = Ui.Br(Color.FromRgb(0xB8, 0x6B, 0x4A)) };
            Canvas.SetTop(pot, 22);
            foreach (var (d, rot) in new[] { ("M7,22 C2,14 0,8 3,2 C6,8 8,14 7,22 Z", -18.0), ("M7,22 C9,12 12,6 16,4 C14,10 11,16 7,22 Z", 6.0), ("M7,22 C6,14 7,6 9,0 C11,8 9,15 7,22 Z", 0.0) })
                plant.Children.Add(new Path { Data = Geometry.Parse(d), Fill = Ui.Br(Color.FromRgb(0x3C, 0xA0, 0x5A)) });
            plant.Children.Add(pot);
            Canvas.SetLeft(plant, 12); Canvas.SetTop(plant, 40);
            scene.Children.Add(plant);
        }

        // ------------------------------------------------------------------
        //  Sprechleiste: Mikro · Text (auch tippen) · Senden
        // ------------------------------------------------------------------
        FrameworkElement voiceBar;
        FrameworkElement BuildVoiceBar()
        {
            micGlyph = Ui.Glyph("", 14, Ui.White);
            micGlyph.HorizontalAlignment = HorizontalAlignment.Center; micGlyph.VerticalAlignment = VerticalAlignment.Center;
            micButton = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(17), Background = Ui.Br(Colors.White, 30), Child = micGlyph, Cursor = Cursors.Hand, ToolTip = "Sprechen" };
            micButton.MouseLeftButtonDown += (s, e) => e.Handled = true;
            micButton.MouseLeftButtonUp += (s, e) => { e.Handled = true; ToggleMic(); };

            input = new TextBox
            {
                Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Ui.White, CaretBrush = Ui.White,
                FontFamily = Ui.TextFont, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, FocusVisualStyle = null,
                TextWrapping = TextWrapping.NoWrap
            };
            placeholder = Ui.Text("Sprich oder tippe …", 13, Ui.Dim, false);
            placeholder.IsHitTestVisible = false; placeholder.VerticalAlignment = VerticalAlignment.Center;
            input.TextChanged += (s, e) => placeholder.Visibility = input.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            input.PreviewMouseLeftButtonDown += (s, e) => host.BeginTyping(input);
            input.PreviewKeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; Send(); } };
            targetText = Ui.Text("", 10.5, Ui.Br(ClaudeTracker.Orange), true);
            targetText.Margin = new Thickness(0, 0, 8, 0);
            targetText.VerticalAlignment = VerticalAlignment.Center;

            var send = Ui.RoundButton("", 13, Send, 30, Ui.AccentBrush, Ui.OnAccent);
            send.ToolTip = "An den Agenten senden (Enter)";
            var field = new Grid();
            field.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            field.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            field.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var typing = new Grid(); typing.Children.Add(placeholder); typing.Children.Add(input);
            Grid.SetColumn(typing, 1); Grid.SetColumn(send, 2);
            field.Children.Add(targetText); field.Children.Add(typing); field.Children.Add(send);
            var box = new Border { Height = 38, CornerRadius = new CornerRadius(19), Background = Ui.Card, Padding = new Thickness(14, 0, 4, 0), Child = field, Margin = new Thickness(8, 0, 0, 0), Cursor = Cursors.IBeam };
            box.MouseLeftButtonDown += (s, e) => { e.Handled = true; host.BeginTyping(input); };

            var bar = new Grid();
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(box, 1);
            bar.Children.Add(micButton); bar.Children.Add(box);
            voiceBar = bar;
            return bar;
        }

        async void ToggleMic()
        {
            voice ??= CreateVoice();
            if (voice.Listening) { await voice.StopAsync(); SetMic(false); return; }
            SetMic(true);
            if (!await voice.StartAsync(input.Text)) SetMic(false);
        }

        VoiceInput CreateVoice()
        {
            var v = new VoiceInput();
            v.Changed += t => host.Dispatcher.BeginInvoke(new Action(() => { if (input != null) { input.Text = t; input.CaretIndex = t.Length; } }));
            v.Stopped += () => host.Dispatcher.BeginInvoke(new Action(() => SetMic(false)));
            v.Failed += why => host.Dispatcher.BeginInvoke(new Action(() =>
            {
                SetMic(false);
                // Ohne Online-Spracherkennung: Windows-Spracheingabe (Win+H) tippt direkt ins Feld
                host.BeginTyping(input);
                host.VoiceFallback(why);
            }));
            return v;
        }

        void SetMic(bool on)
        {
            if (micButton == null) return;
            micButton.Background = on ? Ui.Br(Ui.Red) : Ui.Br(Colors.White, 30);
            micButton.ToolTip = on ? "Zuhören beenden" : "Sprechen";
            if (on && !Ui.ReduceMotion)
                micButton.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0.55, TimeSpan.FromMilliseconds(650)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever }.Ambient());
            else micButton.BeginAnimation(UIElement.OpacityProperty, null);
            placeholder.Text = on ? "Ich höre zu …" : "Sprich oder tippe …";
        }

        async void Send()
        {
            if (voice?.Listening == true) { await voice.StopAsync(); SetMic(false); }
            var text = input?.Text?.Trim();
            var target = Target();
            if (string.IsNullOrEmpty(text)) { if (target != null) host.FocusAgent(target); return; }
            input.Text = "";
            host.SendToAgent(target, text);
        }

        /// <summary>Angesprochener Agent: angetippt, sonst der, der wartet, sonst der zuletzt aktive.</summary>
        OfficeAgent Target()
        {
            var list = host.OfficeAgents();
            return list.FirstOrDefault(a => a.Key == selected) ?? list.FirstOrDefault(a => a.NeedsYou) ?? list.LastOrDefault();
        }

        // ------------------------------------------------------------------
        //  Laufend: Agenten abgleichen, Schreibtische verteilen, Zustände animieren
        // ------------------------------------------------------------------
        public override void Update()
        {
            if (deskLayer == null) return;
            var list = host.OfficeAgents();
            foreach (var key in views.Keys.ToList())
                if (!list.Any(a => a.Key == key)) { views[key].Leave(deskLayer); views.Remove(key); }
            foreach (var a in list)
                if (!views.ContainsKey(a.Key))
                {
                    var v = new AgentView(a, host, k => { selected = k; Update(); });
                    views[a.Key] = v;
                    deskLayer.Children.Add(v.Root);
                }

            // Schreibtische nebeneinander, bei vielen enger und kleiner
            int n = list.Count;
            double spacing = n <= 1 ? 0 : Math.Min(78, (W - 70) / (n - 1));
            double scale = n <= 5 ? 1 : Math.Max(0.62, 5.0 / n);
            var waiting = list.Where(a => a.NeedsYou).ToList();
            for (int i = 0; i < n; i++)
            {
                var a = list[i];
                var v = views[a.Key];
                double x = W / 2 + (i - (n - 1) / 2.0) * spacing;
                int wi = waiting.IndexOf(a);
                double fx = W / 2 + (wi - (waiting.Count - 1) / 2.0) * Math.Min(92, (W - 80) / Math.Max(1, waiting.Count - 1));   // Platz vorne
                v.Place(x, scale, a, wi >= 0 ? fx : (double?)null, a.Key == selected || (selected == null && a == Target()));
            }
            emptyText.Visibility = n == 0 ? Visibility.Visible : Visibility.Collapsed;

            int work = list.Count(a => a.State == ClaudeState.Working), wait = waiting.Count, done = list.Count(a => a.State == ClaudeState.Done);
            var parts = new List<string>();
            if (work > 0) parts.Add(work + " arbeiten");
            if (wait > 0) parts.Add(wait + (wait == 1 ? " braucht dich" : " brauchen dich"));
            if (done > 0) parts.Add(done + " fertig");
            subtitle.Text = n == 0 ? "" : string.Join(" · ", parts);
            Ui.SetFg(subtitle, wait > 0 ? Ui.Yellow : Ui.Dim.Color);
            var t = Target();
            if (targetText != null) targetText.Text = t != null ? "An " + Short(t.Project, 14) + ":" : "";
        }

        static string Short(string s, int max) => string.IsNullOrEmpty(s) ? "Claude" : s.Length <= max ? s : s.Substring(0, max - 1) + "…";

        // ==================================================================
        //  Eine Figur mit Schreibtisch
        // ==================================================================
        sealed class AgentView
        {
            public readonly Canvas Root = new Canvas { Width = 0, Height = 0 };
            readonly TranslateTransform rootMove = new TranslateTransform();
            readonly ScaleTransform rootScale = new ScaleTransform(1, 1, 0, 0);
            readonly Canvas figure = new Canvas();
            readonly TranslateTransform walk = new TranslateTransform(), bob = new TranslateTransform(), headBob = new TranslateTransform();
            readonly ScaleTransform near = new ScaleTransform(1, 1, 0, 82);
            readonly RotateTransform lean = new RotateTransform(0, 0, 72);
            readonly Ellipse handL, handR, glow;
            readonly Border bubble, check, screenLight;
            readonly TextBlock nameTag;
            readonly Canvas head;
            readonly Rectangle desk, deskFront;
            Color tint;
            ClaudeState shown = (ClaudeState)(-1);
            bool atFront, typing, walkingIn;
            double frontAt = double.NaN;
            double lastX = double.NaN;
            readonly string key;
            readonly IslandWindow host;
            OfficeAgent agent;

            static readonly Color[] Shirts = { Color.FromRgb(0xD9, 0x77, 0x57), Color.FromRgb(0x0A, 0x84, 0xFF), Color.FromRgb(0x30, 0xD1, 0x58), Color.FromRgb(0xBF, 0x5A, 0xF2),
                                               Color.FromRgb(0x64, 0xD2, 0xFF), Color.FromRgb(0xFF, 0x37, 0x5F), Color.FromRgb(0xFF, 0x9F, 0x0A) };
            static readonly Color[] Skins = { Color.FromRgb(0xFF, 0xDB, 0xAC), Color.FromRgb(0xF1, 0xC2, 0x7D), Color.FromRgb(0xE0, 0xAC, 0x69), Color.FromRgb(0xC6, 0x86, 0x42), Color.FromRgb(0x8D, 0x55, 0x24) };
            static readonly Color[] Hairs = { Color.FromRgb(0x2B, 0x1E, 0x16), Color.FromRgb(0x5A, 0x3A, 0x22), Color.FromRgb(0xC9, 0x9A, 0x4E), Color.FromRgb(0x1A, 0x1A, 0x1A), Color.FromRgb(0xA0, 0x4A, 0x2A) };

            static int Hash(string s) { unchecked { int h = 17; foreach (char c in s ?? "") h = h * 31 + c; return Math.Abs(h); } }

            public AgentView(OfficeAgent a, IslandWindow host, Action<string> select)
            {
                key = a.Key; this.host = host; agent = a;
                int hsh = Hash(a.Project + a.Key);
                tint = Shirts[hsh % Shirts.Length];
                var skin = Skins[(hsh / 7) % Skins.Length];
                var hair = Hairs[(hsh / 13) % Hairs.Length];
                Root.RenderTransform = new TransformGroup { Children = { rootScale, rootMove } };

                // Bodenschein (gewählt)
                glow = new Ellipse { Width = 54, Height = 12, Fill = new RadialGradientBrush(Color.FromArgb(120, tint.R, tint.G, tint.B), Color.FromArgb(0, tint.R, tint.G, tint.B)), Opacity = 0 };
                Canvas.SetLeft(glow, -27); Canvas.SetTop(glow, 84);
                Root.Children.Add(glow);

                // Stuhllehne
                var chair = new Rectangle { Width = 26, Height = 28, RadiusX = 6, RadiusY = 6, Fill = Ui.Br(Color.FromRgb(0x18, 0x18, 0x1C)) };
                Canvas.SetLeft(chair, -13); Canvas.SetTop(chair, 44);
                Root.Children.Add(chair);

                // Figur: Beine, Körper, Arme, Kopf (Ursprung = Mitte über dem Stuhl)
                var legs = new Path { Data = Geometry.Parse("M-7,70 L-7,82 L-2,82 L-2,70 Z M2,70 L2,82 L7,82 L7,70 Z"), Fill = Ui.Br(Color.FromRgb(0x2C, 0x34, 0x4A)) };
                var shoes = new Path { Data = Geometry.Parse("M-8,81 L-1,81 L-1,84 L-8,84 Z M1,81 L8,81 L8,84 L1,84 Z"), Fill = Ui.Br(Color.FromRgb(0x14, 0x14, 0x16)) };
                var body = new Rectangle { Width = 22, Height = 22, RadiusX = 7, RadiusY = 7, Fill = Ui.Br(tint) };
                Canvas.SetLeft(body, -11); Canvas.SetTop(body, 50);
                head = new Canvas { RenderTransform = headBob };
                var face = new Ellipse { Width = 16, Height = 16, Fill = Ui.Br(skin) };
                Canvas.SetLeft(face, -8); Canvas.SetTop(face, 34);
                var hairCap = new Path { Data = Geometry.Parse("M-8.5,42 A8.5,8.5 0 0 1 8.5,42 L8.5,40 C4,37 -4,37 -8.5,41 Z"), Fill = Ui.Br(hair) };
                var eyeL = new Ellipse { Width = 2.2, Height = 2.2, Fill = Brushes.Black }; Canvas.SetLeft(eyeL, -4); Canvas.SetTop(eyeL, 41.5);
                var eyeR = new Ellipse { Width = 2.2, Height = 2.2, Fill = Brushes.Black }; Canvas.SetLeft(eyeR, 1.8); Canvas.SetTop(eyeR, 41.5);
                head.Children.Add(face); head.Children.Add(hairCap); head.Children.Add(eyeL); head.Children.Add(eyeR);
                handL = new Ellipse { Width = 5, Height = 5, Fill = Ui.Br(skin), RenderTransform = new TranslateTransform() };
                handR = new Ellipse { Width = 5, Height = 5, Fill = Ui.Br(skin), RenderTransform = new TranslateTransform() };
                Canvas.SetLeft(handL, -10); Canvas.SetTop(handL, 64);
                Canvas.SetLeft(handR, 5); Canvas.SetTop(handR, 64);
                figure.Children.Add(legs); figure.Children.Add(shoes); figure.Children.Add(body); figure.Children.Add(head);
                figure.Children.Add(handL); figure.Children.Add(handR);

                // Sprechblase „!“ und Haken
                bubble = new Border
                {
                    CornerRadius = new CornerRadius(7), Background = Ui.Br(Ui.Yellow), Padding = new Thickness(5, 0, 6, 1), Opacity = 0,
                    Child = Ui.HStack(2, Ui.Text("!", 9.5, Brushes.Black, true), Ui.Text("Erlaubnis", 8, Brushes.Black, true)),
                    RenderTransformOrigin = new Point(0.5, 1), RenderTransform = new ScaleTransform(0.3, 0.3)
                };
                bubble.Loaded += (s, e) => { Canvas.SetLeft(bubble, -bubble.ActualWidth / 2); };
                Canvas.SetLeft(bubble, -30); Canvas.SetTop(bubble, 14);
                check = new Border
                {
                    Width = 15, Height = 15, CornerRadius = new CornerRadius(7.5), Background = Ui.Br(Ui.Green), Opacity = 0,
                    Child = new TextBlock { Text = "✓", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                    RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new ScaleTransform(0.3, 0.3)
                };
                Canvas.SetLeft(check, 6); Canvas.SetTop(check, 24);
                figure.Children.Add(bubble); figure.Children.Add(check);
                figure.RenderTransform = new TransformGroup { Children = { lean, near, bob, walk } };
                Root.Children.Add(figure);

                // Schreibtisch und Laptop (vor der sitzenden Figur)
                desk = new Rectangle { Width = 54, Height = 6, RadiusX = 2, RadiusY = 2, Fill = Ui.Br(Color.FromRgb(0x8A, 0x6A, 0x4C)) };
                Canvas.SetLeft(desk, -27); Canvas.SetTop(desk, 67);
                deskFront = new Rectangle { Width = 50, Height = 17, Fill = Ui.Br(Color.FromRgb(0x6A, 0x50, 0x3A)) };
                Canvas.SetLeft(deskFront, -25); Canvas.SetTop(deskFront, 73);
                var lid = new Rectangle { Width = 22, Height = 14, RadiusX = 2, RadiusY = 2, Fill = Ui.Br(Color.FromRgb(0x9A, 0x9A, 0xA2)) };
                Canvas.SetLeft(lid, -11); Canvas.SetTop(lid, 53);
                screenLight = new Border { Width = 5, Height = 5, CornerRadius = new CornerRadius(2.5), Background = Ui.Br(ClaudeTracker.Orange) };
                Canvas.SetLeft(screenLight, -2.5); Canvas.SetTop(screenLight, 57.5);
                Root.Children.Add(desk); Root.Children.Add(deskFront); Root.Children.Add(lid); Root.Children.Add(screenLight);

                nameTag = new TextBlock { FontFamily = Ui.TextFont, FontSize = 9.5, Foreground = Ui.Dim, Width = 76, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
                Canvas.SetLeft(nameTag, -38); Canvas.SetTop(nameTag, 92);
                Root.Children.Add(nameTag);

                // Antippen: wählen; wer wartet, holt sein Fenster nach vorn
                var hit = new Rectangle { Width = 60, Height = 64, Fill = Brushes.Transparent, Cursor = Cursors.Hand };
                Canvas.SetLeft(hit, -30); Canvas.SetTop(hit, 30);
                hit.MouseLeftButtonDown += (s, e) => e.Handled = true;
                hit.MouseLeftButtonUp += (s, e) => { e.Handled = true; select(key); if (agent.NeedsYou) host.FocusAgent(agent); };
                Root.Children.Add(hit);
                hitArea = hit;
                Root.Opacity = 0;
                Root.Loaded += (s, e) => Root.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(400)));
            }

            readonly Rectangle hitArea;

            public void Place(double x, double scale, OfficeAgent a, double? frontX, bool chosen)
            {
                agent = a;
                nameTag.Text = string.IsNullOrEmpty(a.Project) ? "Claude" : a.Project;
                Root.ToolTip = (string.IsNullOrEmpty(a.Project) ? "Claude" : a.Project) + "\n" + a.Action + (a.Prompt != "" ? "\n„" + (a.Prompt.Length > 60 ? a.Prompt.Substring(0, 59) + "…" : a.Prompt) + "“" : "");
                glow.BeginAnimation(UIElement.OpacityProperty, null);
                glow.Opacity = chosen ? 1 : 0;
                rootScale.ScaleX = rootScale.ScaleY = scale;
                // Schreibtisch an seinen Platz (federnd, wenn jemand dazukommt oder geht)
                if (double.IsNaN(lastX)) { rootMove.X = x; rootMove.Y = 4; }
                else if (Math.Abs(lastX - x) > 0.5)
                    rootMove.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(x, TimeSpan.FromMilliseconds(600)) { EasingFunction = new SpringEase { Damping = 0.7 } });
                lastX = x;
                if (a.State != shown) { SetState(a.State, frontX, x, scale); shown = a.State; }
                else if (atFront && !walkingIn && frontX is double f && Math.Abs(f - frontAt) > 0.5) { frontAt = f; WalkTo((f - x) / scale, 34, 1.12, 500); }   // Reihe vorne neu ordnen (nur wenn sich der Platz ändert)
            }

            void SetState(ClaudeState s, double? frontX, double x, double scale)
            {
                bool motion = !Ui.ReduceMotion;
                // Laptop-Licht: arbeitet = Claude-Farbe flackernd, wartet = gelb, fertig = grün
                var lightCol = s == ClaudeState.Working ? ClaudeActivity.DoneColor() : s == ClaudeState.Waiting ? Ui.Yellow : Ui.Green;
                screenLight.Background = Ui.Br(lightCol);
                screenLight.BeginAnimation(UIElement.OpacityProperty, s == ClaudeState.Working && motion
                    ? new DoubleAnimation(1, 0.35, TimeSpan.FromMilliseconds(420)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever }.Ambient() : null);
                Typing(s == ClaudeState.Working && motion);
                Pop(check, s == ClaudeState.Done);
                lean.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(s == ClaudeState.Done ? -9 : 0, TimeSpan.FromMilliseconds(motion ? 700 : 1)) { EasingFunction = new SpringEase { Damping = 0.6 } });

                if (s == ClaudeState.Waiting && frontX is double fx) { frontAt = fx; GoFront((fx - x) / scale); }
                else if (atFront) GoBack();
                Pop(bubble, s == ClaudeState.Waiting);
            }

            void Typing(bool on)
            {
                if (on == typing) return;
                typing = on;
                foreach (var (hand, delay) in new[] { (handL, 0.0), (handR, 140.0) })
                {
                    var t = (TranslateTransform)hand.RenderTransform;
                    if (on) t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -2.2, TimeSpan.FromMilliseconds(140)) { BeginTime = TimeSpan.FromMilliseconds(delay), AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever }.Ambient());
                    else t.BeginAnimation(TranslateTransform.YProperty, null);
                }
                if (on) headBob.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, 0.8, TimeSpan.FromMilliseconds(900)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() }.Ambient());
                else headBob.BeginAnimation(TranslateTransform.YProperty, null);
            }

            static void Pop(Border b, bool show)
            {
                var sc = (ScaleTransform)b.RenderTransform;
                var d = TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 1 : show ? 520 : 220);
                IEasingFunction ease = show ? new SpringEase { Damping = 0.45 } : new CubicEase();
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(show ? 1 : 0.3, d) { EasingFunction = ease, BeginTime = TimeSpan.FromMilliseconds(show ? 900 : 0) });
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(show ? 1 : 0.3, d) { EasingFunction = ease, BeginTime = TimeSpan.FromMilliseconds(show ? 900 : 0) });
                b.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(show ? 1 : 0, TimeSpan.FromMilliseconds(show ? 200 : 180)) { BeginTime = TimeSpan.FromMilliseconds(show ? 900 : 0) });
            }

            /// <summary>Aufstehen, seitlich am Tisch vorbei, dann nach vorne (wird dabei größer – kommt näher).</summary>
            void GoFront(double dx)
            {
                atFront = true;
                walkingIn = !Ui.ReduceMotion;
                if (Ui.ReduceMotion) { Panel.SetZIndex(Root, 50); figure.SetValue(Panel.ZIndexProperty, 20); walk.X = dx; walk.Y = 34; near.ScaleX = near.ScaleY = 1.12; return; }
                Panel.SetZIndex(Root, 50);
                Typing(false);
                // 1. aufstehen
                walk.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-7, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                // 2. seitlich neben den Tisch
                double side = dx >= 0 ? 34 : -34;
                var step = new DoubleAnimation(side, TimeSpan.FromMilliseconds(380)) { BeginTime = TimeSpan.FromMilliseconds(260), EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
                step.Completed += (s, e) =>
                {
                    if (!atFront) return;
                    Panel.SetZIndex(figure, 20);   // jetzt vor dem Tisch
                    WalkTo(dx, 34, 1.12, 820, () => walkingIn = false);
                };
                walk.BeginAnimation(TranslateTransform.XProperty, step);
                Bob(1200);
            }

            void GoBack()
            {
                atFront = false;
                walkingIn = false;
                if (Ui.ReduceMotion) { Panel.SetZIndex(Root, 0); Panel.SetZIndex(figure, 0); walk.X = 0; walk.Y = 0; near.ScaleX = near.ScaleY = 1; return; }
                double side = walk.X >= 0 ? 34 : -34;
                WalkTo(side, -7, 1, 700, () =>
                {
                    if (atFront) return;
                    Panel.SetZIndex(figure, 0);   // wieder hinter dem Tisch
                    Panel.SetZIndex(Root, 0);
                    walk.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(360)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
                    var sit = new DoubleAnimation(0, TimeSpan.FromMilliseconds(300)) { BeginTime = TimeSpan.FromMilliseconds(360), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
                    sit.Completed += (s, e) => { if (!atFront && agent.State == ClaudeState.Working) Typing(true); };
                    walk.BeginAnimation(TranslateTransform.YProperty, sit);
                });
                Bob(1100);
            }

            void WalkTo(double x, double y, double scale, int ms, Action done = null)
            {
                var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
                var ax = new DoubleAnimation(x, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease };
                if (done != null) ax.Completed += (s, e) => done();
                walk.BeginAnimation(TranslateTransform.XProperty, ax);
                walk.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(y, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease });
                near.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(scale, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease });
                near.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(scale, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease });
            }

            /// <summary>Wippen beim Gehen.</summary>
            void Bob(int ms)
            {
                int steps = Math.Max(2, ms / 180);
                bob.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -2.2, TimeSpan.FromMilliseconds(90)) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(steps) });
            }

            public void Leave(Canvas layer)
            {
                var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(400));
                fade.Completed += (s, e) => layer.Children.Remove(Root);
                Root.BeginAnimation(UIElement.OpacityProperty, fade);
            }
        }
    }
}
