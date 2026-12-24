using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Einstellungsseite „Spiel-Stile“.</summary>
    public partial class SetupWindow
    {
        void BuildGame(StackPanel root)
        {
            void Again() => Later(() => { if (page == "game") ShowPage("game"); });
            if (GameStyles.Find(gameSub) is { } sub && GameWorlds.Of(sub.Key).Length > 0) { BuildWorlds(root, sub, Again); return; }
            var now = GameStyles.Find(s.GameStyle);
            void Choose(string key) { s.GameStyle = key; host.GameChanged(); if (key != "") host.TestApi("/test?event=game&move=12"); }

            // ---- Stil ----
            void Group(string title, System.Collections.Generic.IEnumerable<GameStyle> styles, bool off)
            {
                root.Children.Add(Header(title));
                var pick = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new Thickness(8) };
                if (off) pick.Children.Add(GameTile(null, now == null, () => { Choose(""); Again(); }));
                foreach (var g in styles)
                {
                    var key = g.Key;
                    pick.Children.Add(GameTile(g, now == g, () => { Choose(key); Again(); }, GameWorlds.Of(key).Length == 0 ? null : (Action)(() => { if (s.GameStyle != key) Choose(key); ShowGame(key); })));
                }
                root.Children.Add(Card(pick));
            }
            Group("The Legend of Zelda", GameStyles.All.Where(g => g.Zelda), true);
            Group("Weitere Spiele", GameStyles.All.Where(g => !g.Zelda), false);
            root.Children.Add(Footer((now == null ? "" : now.Title + ": " + now.Text + " ") +
                                     "Island, Kreise, Hinweise und die großen Seiten bekommen das Aussehen des Spiels. " +
                                     "Deine eigenen Farben kommen zurück, sobald der Stil aus ist."));
            if (now == null) { BuildGameCats(root); return; }

            // ---- Aussehen ----
            root.Children.Add(Header("Aussehen"));
            var look = new StackPanel();
            if (host.GameWorldNow(now.Key) is { } world)
            {
                var row = SeasonRow(GameWorlds.One(now.Key), world.Title + (GameChangeOf(now.Key) == "tag" ? ", jeden Tag eine andere" : GameChangeOf(now.Key) == "wetter" ? ", nach Wetter" : ""), 16,
                    SmallButton(GameWorlds.Count(now.Key), () => ShowGame(now.Key)));
                look.Children.Add(row);
                look.Children.Add(Divider());
            }
            look.Children.Add(SegmentRow("Farben", new[] { "Normal", "Dark Mode" }, s.GameDark ? 1 : 0, i => { s.GameDark = i == 1; host.GameChanged(); Again(); }));
            if (s.GameDark)
            {
                var (a, b) = RingStyles.Inks(s, now.Key);
                void Ink(int which, string hex) { RingStyles.SetInk(s, now.Key, which, hex); host.GameChanged(); Again(); }
                look.Children.Add(Divider());
                look.Children.Add(PaintRow("Leuchtfarbe 1", "Vom Spiel", a, false, v => Ink(0, v), RingColors.Skip(2)));   // SetupKreisstil.cs
                look.Children.Add(Divider());
                look.Children.Add(PaintRow("Leuchtfarbe 2", "Vom Spiel", b, false, v => Ink(1, v), RingColors.Skip(2)));
            }
            look.Children.Add(Divider());
            look.Children.Add(SegmentRow("Deko", new[] { "Dezent", "Normal", "Viel" }, Math.Max(0, Array.IndexOf(GameStyles.Amounts, s.GameDeco)), i => { s.GameDeco = GameStyles.Amounts[i]; host.GameChanged(); }));
            look.Children.Add(Divider());
            look.Children.Add(ToggleRow("Akku als " + now.Battery, s.GameHearts, v => { s.GameHearts = v; host.GameChanged(); }, out _));
            look.Children.Add(Divider());
            look.Children.Add(ToggleRow("Landschaft auf den großen Seiten", s.GameScene, v => { s.GameScene = v; host.GameChanged(); }, out _));
            look.Children.Add(Divider());
            look.Children.Add(ToggleRow("Schrift des Spiels", s.GameFont, v => { s.GameFont = v; host.GameChanged(); }, out _));
            look.Children.Add(Divider());
            look.Children.Add(ToggleRow("Zeichen im Hintergrund", s.GameSigns, v => { s.GameSigns = v; host.GameChanged(); }, out _));
            look.Children.Add(Divider());
            look.Children.Add(ButtonRow(
                SmallButton("Vorschau", () => host.TestApi("/test?event=game&move=20")),
                SmallButton("Vorschau: Hinweis", () => host.TestApi("/test?event=game&move=8&alert=1"))));
            root.Children.Add(Rows(look));
            root.Children.Add(Footer($"Der Dark Mode ist schwarz und nimmt nur die beiden Farben des Spiels, dazu Schriftzeichen im Hintergrund. Beide Leuchtfarben kannst du ändern. " +
                                     $"Bei „Dezent“ bewegt sich alle {GameStyles.RestMinutes("dezent")} Minuten etwas, bei „Normal“ alle {GameStyles.RestMinutes("normal")}, bei „Viel“ alle {GameStyles.RestMinutes("viel")}, " +
                                     "dazu bei Hinweisen und wenn du mit der Maus auf die Island gehst. Pause bei Vollbild, im Fokus und im Akkubetrieb. " +
                                     "An Feiertagen und eigenen Tagen geht deren Deko vor."));
            BuildGameCats(root);
        }

        /// <summary>Der Stil ändert die Katzen nicht: nur der Weg zu ihren Kostümen (SetupKostuem.cs).</summary>
        void BuildGameCats(StackPanel root)
        {
            root.Children.Add(Header("Kreise"));
            root.Children.Add(Rows(SeasonRow("Stil und Farben der Kreise", "Wie die Island oder ganz eigene, auch pro Kreis", 16, SmallButton("Anpassen ›", () => ShowRingLooks()))));
            root.Children.Add(Header("Katzen"));
            root.Children.Add(Rows(SeasonRow("Kostüme aus den Spielen", "Pro Katze, unabhängig vom Stil", 16, SmallButton("Aussuchen ›", ShowCostumes))));
            root.Children.Add(Footer("Der Stil lässt deine Katzen, wie sie sind. Inoffizielle Fan-Stile, alles selbst gezeichnet, nicht von den Herstellern der Spiele."));
        }

        // ---------------- Untermenü: Welten eines Stils ----------------
        string gameSub;      // Stil, dessen Welten gerade offen sind
        double gameOffset;   // dorthin geht es mit „‹ Spiel-Stile“ zurück

        string GameChangeOf(string style) => s.GameChange.TryGetValue(style, out var c) ? c : "fest";

        /// <summary>Welten eines Stils öffnen; null oder ein Stil ohne Welten = zurück zur Übersicht.</summary>
        public void ShowGame(string style)
        {
            if (gameSub == null) gameOffset = page == "game" ? content.VerticalOffset : 0;
            gameSub = GameWorlds.Of(style).Length > 0 ? style : null;
            double to = gameSub == null ? gameOffset : 0;
            ShowPage("game");
            Dispatcher.BeginInvoke(new Action(() => content.ScrollToVerticalOffset(to)), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        /// <summary>Klick in der Seitenleiste: Aus den Welten eines Stils geht es zurück zur Übersicht.</summary>
        void NavTo(string key)
        {
            if (key == "game" && page == key && gameSub != null) ShowGame(null);
            else if (key == "rings" && page == key && ringSub) LeaveRingLooks();
            else ShowPage(key);
        }

        void BuildWorlds(StackPanel root, GameStyle g, Action again)
        {
            var back = Ui.Text("‹ Spiel-Stile", 14.5, BlueBrush, true);
            var name = Ui.Text(g.Title, 17, Ui.White, true);
            name.Margin = new Thickness(14, 0, 0, 0);
            back.VerticalAlignment = name.VerticalAlignment = VerticalAlignment.Center;
            var link = new Border { Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand, Child = back, Padding = new Thickness(4, 6, 6, 6) };
            link.MouseLeftButtonUp += (o, e) => ShowGame(null);
            System.Windows.Automation.AutomationProperties.SetName(link, "Zurück zu Spiel-Stile");
            root.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 0), Children = { link, name } });

            string mode = GameChangeOf(g.Key);
            var now = host.GameWorldNow(g.Key);
            root.Children.Add(Header(GameWorlds.One(g.Key)));
            var pick = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new Thickness(8) };
            foreach (var w in GameWorlds.Of(g.Key))
            {
                var key = w.Key;
                pick.Children.Add(WorldTile(g, w, now == w, () =>
                {
                    s.GameWorld[g.Key] = key;
                    s.GameChange[g.Key] = "fest";   // selbst ausgesucht, also bleibt sie
                    s.GameStyle = g.Key;
                    host.GameChanged();
                    host.TestApi("/test?event=game&move=12");
                    again();
                }));
            }
            root.Children.Add(Card(pick));

            var change = new StackPanel();
            change.Children.Add(SegmentRow("Wechsel", new[] { "Fest", "Jeden Tag", "Nach Wetter" }, Math.Max(0, Array.IndexOf(GameWorlds.Changes, mode)), i =>
            {
                s.GameChange[g.Key] = GameWorlds.Changes[i];
                host.GameChanged();
                again();
            }));
            change.Children.Add(Divider());
            change.Children.Add(ButtonRow(
                SmallButton("Vorschau", () => host.TestApi("/test?event=game&move=20")),
                SmallButton("Vorschau: Hinweis", () => host.TestApi("/test?event=game&move=8&alert=1"))));
            root.Children.Add(Rows(change));
            string one = g.Key == "mc" ? "Das gewählte Biom bleibt." : "Die gewählte Welt bleibt.";
            root.Children.Add(Footer((mode == "tag" ? "Jeden Tag " + (g.Key == "mc" ? "ein anderes Biom" : "eine andere Welt") + ", der Reihe nach."
                                     : mode == "wetter" ? GameWorlds.Hint(g.Key) + (host.GameWeather ? "" : " Dafür muss das Wetter an sein.") : one) +
                                     " Farben, Deko, Landschaft und die beiden Farben im Dark Mode gehören zur Welt, die Zeichen bleiben die des Spiels."));
        }

        /// <summary>Kachel einer Welt: Landschaft, davor eine kleine Island in ihren Farben.</summary>
        FrameworkElement WorldTile(GameStyle g, GameWorld w, bool on, Action pick)
        {
            var view = new GameSample(host.GameLookOf(g, w), true) { Height = 96 };
            return TileOf(view, w.Title, null, on, pick, null);
        }

        /// <summary>Kachel zum Auswählen eines Stils: kleine Island in seinem Aussehen und der Name. Mit der Maus drauf zeigt sie, wie ein Hinweis aussieht.</summary>
        FrameworkElement GameTile(GameStyle g, bool on, Action pick, Action worlds = null)
        {
            var view = new GameSample(g == null ? null : host.GameLookOf(g, host.GameWorldNow(g.Key))) { Width = 128, Height = 58, HorizontalAlignment = HorizontalAlignment.Center };
            return TileOf(view, g?.Title ?? "Aus", worlds == null ? null : GameWorlds.Count(g.Key) + " ›", on, pick, worlds);
        }

        FrameworkElement TileOf(GameSample view, string title, string more, bool on, Action pick, Action open)
        {
            var name = Ui.Text(title, 12.5, on ? Ui.White : Secondary, on);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            name.Margin = new Thickness(4, view.Scenic ? 7 : 0, 4, more == null ? 9 : 0);
            var stack = new StackPanel { Children = { view, name } };
            if (more != null)
            {
                var count = Ui.Text(more, 11.5, BlueBrush, false);
                var link = new Border { Background = Brushes.Transparent, Child = count, HorizontalAlignment = HorizontalAlignment.Center, Padding = new Thickness(10, 2, 10, 8) };
                link.MouseLeftButtonUp += (o, e) => { e.Handled = true; open(); };
                System.Windows.Automation.AutomationProperties.SetName(link, title + ": " + more.TrimEnd(' ', '›'));
                stack.Children.Add(link);
            }
            var tile = new Border
            {
                CornerRadius = new CornerRadius(12), Margin = new Thickness(4), Cursor = System.Windows.Input.Cursors.Hand,
                Background = new SolidColorBrush(Color.FromArgb(on ? (byte)30 : (byte)14, 255, 255, 255)),
                BorderThickness = new Thickness(2), BorderBrush = on ? BlueBrush : Brushes.Transparent,
                Child = stack
            };
            System.Windows.Automation.AutomationProperties.SetName(tile, title);
            tile.MouseEnter += (o, e) => view.Show(1);
            tile.MouseLeave += (o, e) => view.Show(0);
            tile.MouseLeftButtonUp += (o, e) => pick();
            return tile;
        }

        /// <summary>Kleine Island im Stil, gezeichnet wie die echte (GameArt). look = null: die normale schwarze.</summary>
        sealed class GameSample : FrameworkElement
        {
            readonly GameLook look;
            readonly GamePulse pulse = new GamePulse { Free = true, Deco = 1, DecoTo = 1 };
            System.Windows.Threading.DispatcherTimer timer;
            /// <summary>Mit der Landschaft der Welt dahinter.</summary>
            public readonly bool Scenic;
            Drawing land; Size landSize;
            public GameSample(GameLook look, bool scenic = false) { this.look = look; Scenic = scenic; IsHitTestVisible = false; ClipToBounds = true; }

            Drawing Land()
            {
                if (land != null && landSize == RenderSize) return land;
                var g = new DrawingGroup();
                using (var dc = g.Open())
                {
                    var clip = new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight + 12), 10, 10);
                    clip.Freeze();
                    dc.PushClip(clip);
                    GameScenes.Draw(dc, ActualWidth, ActualHeight, look, 6.6, false);
                    dc.Pop();
                }
                g.Freeze();
                landSize = RenderSize;
                return land = g;
            }

            public void Show(double act)
            {
                if (look == null) return;
                pulse.ActTo = act;
                if (act > 0) pulse.Start(look); else pulse.At = 99;
                if (Ui.ReduceMotion) { pulse.Jump(); InvalidateVisual(); return; }
                if (timer == null)
                {
                    timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
                    timer.Tick += (s, e) => { if (!pulse.Step(0.05)) timer.Stop(); InvalidateVisual(); };
                    Unloaded += (s, e) => timer.Stop();
                }
                timer.Start();
            }

            protected override void OnRender(DrawingContext dc)
            {
                const double w = 200, h = 56;   // in halben Pixeln, wie überall in GameArt
                var r = new CornerRadius(h / 2);
                var shape = GameArt.Outline(w, h, r, 0);
                if (Scenic && ActualWidth > 20) dc.DrawDrawing(Land());
                dc.PushTransform(new MatrixTransform(0.5, 0, 0, 0.5, (ActualWidth - w / 2) / 2, Scenic ? 14 : 11));
                if (look == null) dc.DrawGeometry(Brushes.Black, null, shape);
                else
                {
                    look.Tinted(() => look.Skin?.Behind(new Pinsel(dc), SkinFrame.Of(look, w, h, r, pulse, false)));
                    GameArt.Body(dc, look, w, h, r, pulse, false, shape);
                    GameArt.Edge(dc, look, w, h, r, pulse, false, "center");
                }
                dc.Pop();
            }
        }
    }
}
