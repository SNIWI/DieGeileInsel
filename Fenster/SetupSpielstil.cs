using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>Einstellungsseite „Zelda-Layouts“: Auswahl mit echten kleinen Islands, Aussehen, Animationen und das Untermenü mit den Welten.</summary>
    public partial class SetupWindow
    {
        void BuildGame(StackPanel root)
        {
            void Again() => Later(() => { if (page == "game") ShowPage("game"); });
            if (gameSub == RimSub) { BuildRim(root, Again); return; }   // SetupKarte.cs
            if (GameStyles.Find(gameSub) is { } sub && GameWorlds.Of(sub.Key).Length > 0) { BuildWorlds(root, sub, Again); return; }
            var now = GameStyles.Find(s.GameStyle);
            void Choose(string key) { s.GameStyle = key; host.GameChanged(); if (key != "") host.TestApi("/test?event=game&move=12"); }

            // ---- Layout ----
            root.Children.Add(FullWidth());
            root.Children.Add(Header("The Legend of Zelda"));
            var pick = new UniformGrid { Columns = 2, Margin = new Thickness(8) };
            pick.Children.Add(GameTile(null, now == null, () => { Choose(""); Again(); }, null));
            foreach (var g in GameStyles.All)
            {
                var key = g.Key;
                pick.Children.Add(GameTile(g, now == g, () => { Choose(key); Again(); }, () => { if (s.GameStyle != key) Choose(key); ShowGame(key); }));
            }
            KeepSamples();
            WhenIdle(samples.Values.Where(x => x.Open).Select(x => (Action)x.Fill));
            root.Children.Add(Card(pick));
            root.Children.Add(Footer((now == null ? "" : now.Title + ": " + now.Text.TrimEnd('.') + ". ") +
                                     "Das Layout zeichnet die ganze Island neu: Pille, Hinweise und alle Seiten. Deine eigenen Farben kommen zurück, sobald es aus ist."));
            if (now == null) { BuildPlain(root, Again); BuildGameMore(root); return; }

            // ---- Aussehen ----
            root.Children.Add(Header("Aussehen"));
            var look = new StackPanel();
            void Add(FrameworkElement el) { if (look.Children.Count > 0) look.Children.Add(Divider()); look.Children.Add(el); }
            if (host.GameWorldNow(now.Key) is { } world)
            {
                string change = GameChangeOf(now.Key);
                Add(SeasonRow("Welt", world.Title + (change == "tag" ? ", jeden Tag eine andere" : change == "wetter" ? ", nach Wetter" : ""), 16,
                    SmallButton(GameWorlds.Count(now.Key) + " ›", () => ShowGame(now.Key))));
            }
            if (now.Pro) Add(SegmentRow("Stil", new[] { "Klassisch", "Pro" }, s.GamePro ? 1 : 0, i => { s.GamePro = i == 1; host.GameChanged(); host.TestApi("/test?event=game&move=8"); Again(); }));
            Add(SegmentRow("Farben", new[] { "Normal", "Dark Mode" }, s.GameDark ? 1 : 0, i => { s.GameDark = i == 1; host.GameChanged(); Again(); }));
            if (s.GameDark)
            {
                var (a, b) = RingStyles.Inks(s, now.Key);
                void Ink(int which, string hex) { RingStyles.SetInk(s, now.Key, which, hex); host.GameChanged(); Again(); }
                Add(PaintRow("Leuchtfarbe 1", "Von der Welt", a, false, v => Ink(0, v), RingColors.Skip(2)));   // SetupKreisstil.cs
                Add(PaintRow("Leuchtfarbe 2", "Von der Welt", b, false, v => Ink(1, v), RingColors.Skip(2)));
            }
            string map = Wahl.Karten.Any(k => k.Key == s.LayoutMap) ? s.LayoutMap : "tag";
            if (now.Shrine) Add(TextToggleRow("Schrein-Ende, wenn Claude fertig ist", "Läuft über die ganze Island und kommt immer dort an, nicht im Kreis. Jede Aufgabe zündet ein Licht. Aus: normaler Hinweis", s.ShrineEnd, v => { s.ShrineEnd = v; host.GameChanged(); if (v) host.TestApi("/test?event=shrine&move=8"); }));
            else Add(SeasonRow(now.Key == "zwie" ? "Was der Himmelsbogen zeigt" : "Was die Karte zeigt", now.Key == "zwie" ? "Der Bogen links an der Island" : "Die runde Karte rechts an der Island", 16,
                MenuChip(Wahl.Karten, map, v => { s.LayoutMap = v; host.GameChanged(); host.TestApi("/test?event=game&move=8"); })));
            if (now.Key != "zwie" && !now.Shrine) Add(SeasonRow("Uhr und Pins am Rand der Karte", "Termine, Regen, Merker, Schnellrad und Mausrad", 16, SmallButton("Anpassen ›", () => ShowGame(RimSub))));
            Add(TextToggleRow("Freie Zeilen der Startseite füllen", "Ohne Termine stehen dort Musik, Aufgaben und was morgen ansteht", s.LayoutFill, v => { s.LayoutFill = v; host.GameChanged(); host.LayoutReload(); }));
            if (now.Key == "s-himmel" || now.Key == "himmel" && !s.GamePro) Add(TextToggleRow("Akku als Batterien", now.Shrine ? "Leuchtende Röhren rechts auf der Startseite, im Player, im Timer und auf der Akku-Seite" : "Eine Reihe auf der Startseite, leuchtende Röhren auf der Akku-Seite. Aus: fünf kleine Zellen", s.LayoutCell, v => { s.LayoutCell = v; host.GameChanged(); host.LayoutReload(); }));
            Add(TextToggleRow("Großer Player in den Farben des Layouts", "Knöpfe, Balken und Hintergrund. Das Cover bleibt, wie es ist", s.LayoutPlayer, v => { s.LayoutPlayer = v; host.GameChanged(); }));
            Add(SegmentRow("Wie oft sich etwas bewegt", new[] { "Selten", "Normal", "Oft" }, Math.Max(0, Array.IndexOf(GameStyles.Amounts, s.GameDeco)), i => { s.GameDeco = GameStyles.Amounts[i]; host.GameChanged(); }));
            Add(GamePreviews());
            root.Children.Add(Card(look));
            root.Children.Add(Footer((now.Pro ? "„Pro“ ist ruhiger: gedeckte Farben, feine Linien und dein Tag als Bergkette. Jeder Termin ist ein Gipfel, der Punkt ist jetzt. " + (now.Key == "himmel" ? "Zieh die Übersicht nach oben für morgen, nach unten für den Verlauf. " : now.Key == "zwie" ? "Im Fokus zeigt die Schattenseite, wie viele Hinweise warten. " : "") : "") + $"Bei „Selten“ bewegt sich alle {GameStyles.RestMinutes("dezent")} Minuten etwas, bei „Normal“ alle {GameStyles.RestMinutes("normal")}, bei „Oft“ alle {GameStyles.RestMinutes("viel")}, " +
                                     "dazu bei Hinweisen und mit der Maus auf der Island. Pause ist bei Vollbild, in ruhigen Modi und im Akkubetrieb. " +
                                     "An Feiertagen kommt deren Deko dazu. Das Layout hat seine eigene Form, die Notch gilt nur ohne Layout."));

            // ---- Animationen ----
            root.Children.Add(Header("Animationen"));
            var plain = new AnimPart("hinweis", "Hinweis", "Wenn eine Nachricht kommt", "/test?event=game&move=8&alert=1");
            foreach (var part in new[]
            {
                plain,
                new AnimPart("auf", "Öffnen und Schließen", "Wenn eine Seite aufgeht", "/page?key=dashboard"),
                new AnimPart("teilchen", "Teilchen", "Was um die Island fliegt", "/test?event=game&move=8")
            })
            {
                var card = Card(AnimRows(part, Again));
                if (part != plain) card.Margin = new Thickness(0, 10, 0, 0);
                root.Children.Add(card);
            }
            var light = Rows(SeasonRow("Licht am Rand", "Das Licht, das bei Hinweisen um den Rand läuft", 16, SmallButton("Anpassen ›", ShowLight)));
            light.Margin = new Thickness(0, 10, 0, 0);
            root.Children.Add(light);
            root.Children.Add(Footer("„Vom Spiel“ nimmt die eigene Animation des Layouts. Alles andere kannst du in Farbe, Tempo und Menge ändern."));
            BuildGameMore(root);
        }

        /// <summary>Ohne Layout: die gewohnte Island nur in den Farben oder nur mit den Animationen eines Spiels (Fenster/Stilfarben.cs).</summary>
        void BuildPlain(StackPanel root, Action again)
        {
            root.Children.Add(Header("Gewohnte Island"));
            var games = new[] { ("", "Aus") }.Concat(GameStyles.All.Select(g => (g.Key, g.Title))).ToArray();
            string colors = PlainStyles.Of(s.PlainColors)?.Key ?? "", game = colors.Split(':')[0], anims = PlainStyles.AnimsOf(s.PlainAnims) ?? "";
            var c = new StackPanel();
            void Add(FrameworkElement el) { if (c.Children.Count > 0) c.Children.Add(Divider()); c.Children.Add(el); }
            void Colors(string key) { s.PlainColors = key; host.PlainChanged(); host.TestApi("/page?key=dashboard"); again(); }
            Add(SeasonRow("Nur Farben", "Hintergrund, Karten, Rand und Kreise. Form und Aufbau bleiben gleich", 16, MenuChip(games, game, Colors)));
            if (game != "" && GameWorlds.Of(game).Length > 0)
                Add(SeasonRow("Welt", "Färbt alles in ihrer Hauptfarbe", 16, MenuChip(PlainStyles.KeysOf(game).Select(k => (k, k == game ? "Grundfarben" : PlainStyles.Of(k).Title)).ToArray(), colors, Colors)));
            Add(SeasonRow("Animationen", anims == "" ? "Licht am Rand, Hinweise, Öffnen und Schließen wie im Spiel" : PlainMotion(anims), 16, MenuChip(games, anims, v => { s.PlainAnims = v; host.PlainChanged(); if (v != "") host.TestApi("/test?event=plain&alert=1"); again(); })));
            if (anims != "") Add(ButtonRow(SmallButton("Vorschau: Hinweis", () => host.TestApi("/test?event=plain&alert=1")), SmallButton("Vorschau: Öffnen", () => host.TestApi("/page?key=dashboard"))));
            root.Children.Add(Card(c));
            root.Children.Add(Footer("Beides geht auch zusammen, etwa die Farben von einem Spiel und die Animationen von einem anderen. Ein eigenes Licht unter Animationen › Licht am Rand geht vor. " +
                                     "Deine eigenen Farben und Verläufe kommen zurück, sobald „Nur Farben“ aus ist. Der Kratzbaum färbt sich mit, das kannst du unter Katzen abschalten."));
        }
        static string PlainMotion(string game) => game switch
        {
            "wild" or "s-wild" => "Hinweise tippen sich ein, Seiten öffnen sich in Streifen",
            "himmel" or "s-himmel" => "Hinweise gleiten herein, Seiten öffnen sich im Kreis",
            _ => "Hinweise und Seiten setzen sich aus Schattenblöcken zusammen"
        };

        /// <summary>Unsichtbar, hält die Karten auf voller Breite, egal wie lang die Texte sind.</summary>
        static FrameworkElement FullWidth() => new Border { Width = 660, Height = 0 };

        FrameworkElement GamePreviews() => ButtonRow(
            SmallButton("Vorschau", () => host.TestApi("/test?event=game&move=20")),
            SmallButton("Vorschau: Hinweis", () => host.TestApi("/test?event=game&move=8&alert=1")),
            GameStyles.Find(s.GameStyle)?.Shrine == true ? SmallButton("Vorschau: Schrein-Ende", () => host.TestApi("/test?event=shrine")) : null);

        /// <summary>Kreise und Katzen haben eigene Seiten: hier nur der Weg dorthin (SetupKreisstil.cs, SetupKostuem.cs).</summary>
        void BuildGameMore(StackPanel root)
        {
            root.Children.Add(Header("Kreise"));
            root.Children.Add(Rows(SeasonRow("Stil und Farben der Kreise", "Wie die Island oder ganz eigene, auch pro Kreis", 16, SmallButton("Anpassen ›", () => ShowRingLooks()))));
            root.Children.Add(Header("Katzen"));
            root.Children.Add(Rows(SeasonRow("Kostüme aus den Spielen", "Pro Katze, unabhängig vom Layout", 16, SmallButton("Aussuchen ›", ShowCostumes))));
            root.Children.Add(Footer("Das Layout lässt deine Katzen, wie sie sind. Inoffizielle Fan-Layouts, alles selbst gezeichnet, nicht von Nintendo."));
        }

        // ---------------- Animationen ----------------
        sealed class AnimPart
        {
            public readonly string Key, Title, Sub, Show;
            public AnimPart(string key, string title, string sub, string show) { Key = key; Title = title; Sub = sub; Show = show; }
        }

        static readonly double[] animSpeeds = { .6, 1, 1.6 }, animAmounts = { .5, 1, 2 };

        /// <summary>Eine Animation: Art, dazu Farben, Tempo und Menge, soweit sie bei dieser Art etwas ändern.</summary>
        StackPanel AnimRows(AnimPart part, Action again)
        {
            if (!s.LayoutAnims.TryGetValue(part.Key, out var a) || a == null) a = new LayoutAnim();
            void Changed(bool rebuild = false)
            {
                if (a.ToString() == new LayoutAnim().ToString()) s.LayoutAnims.Remove(part.Key); else s.LayoutAnims[part.Key] = a;
                host.GameChanged();
                host.TestApi(part.Show);
                if (rebuild) again();
            }
            var c = new StackPanel();
            void Add(FrameworkElement el) { if (c.Children.Count > 0) c.Children.Add(Divider()); c.Children.Add(el); }
            var kinds = Wahl.Arten[part.Key];
            string kind = kinds.Any(k => k.Key == a.Kind) ? a.Kind : "spiel";
            Add(SeasonRow(part.Title, part.Sub, 16, MenuChip(kinds, kind, v => { a.Kind = v; Changed(true); })));
            if (kind is "spiel" or "ruhig" or "aus") return c;
            bool free = part.Key != "auf";   // beim Öffnen gibt es nichts zu färben und nichts zu zählen
            if (free)
            {
                Add(PaintRow("Farbe 1", "Von der Welt", a.A, false, v => { a.A = v; Changed(true); }, RingColors.Skip(2)));
                Add(PaintRow("Farbe 2", "Von der Welt", a.B, false, v => { a.B = v; Changed(true); }, RingColors.Skip(2)));
            }
            Add(SegmentRow("Tempo", new[] { "Langsam", "Normal", "Schnell" }, Nearest(animSpeeds, a.Speed), i => { a.Speed = animSpeeds[i]; Changed(); }));
            if (free) Add(SegmentRow("Menge", new[] { "Wenig", "Normal", "Viel" }, Nearest(animAmounts, a.Amount), i => { a.Amount = animAmounts[i]; Changed(); }));
            return c;
        }

        /// <summary>Zur Seite „Animationen“, gleich zum Abschnitt „Licht am Rand“ (SetupLicht.cs).</summary>
        void ShowLight()
        {
            ShowPage("anim");
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (content.Content is not StackPanel root || root.Children.OfType<TextBlock>().FirstOrDefault(t => t.Text == "Licht am Rand") is not { } head) return;
                content.ScrollToVerticalOffset(head.TranslatePoint(new Point(), root).Y + root.Margin.Top - 12);
            }), DispatcherPriority.Loaded);
        }

        // ---------------- Untermenü: Welten eines Layouts ----------------
        string gameSub;      // Layout, dessen Welten gerade offen sind
        double gameOffset;   // dorthin geht es mit „‹ Zelda-Layouts“ zurück

        string GameChangeOf(string style) => s.GameChange.TryGetValue(style, out var c) ? c : "fest";

        /// <summary>Welten eines Layouts oder die Karte öffnen; null oder ein Layout ohne Welten = zurück zur Übersicht.</summary>
        public void ShowGame(string style)
        {
            if (gameSub == null) gameOffset = page == "game" ? content.VerticalOffset : 0;
            gameSub = style == RimSub || GameWorlds.Of(style).Length > 0 ? style : null;
            double to = gameSub == null ? gameOffset : 0;
            ShowPage("game");
            ScrollLater(to);
        }

        /// <summary>Klick in der Seitenleiste: Aus den Welten eines Layouts geht es zurück zur Übersicht.</summary>
        void NavTo(string key)
        {
            if (key == "game" && page == key && gameSub != null) ShowGame(null);
            else if (key == "rings" && page == key && ringSub) LeaveRingLooks();
            else ShowPage(key);
        }

        void BuildWorlds(StackPanel root, GameStyle g, Action again)
        {
            var back = Ui.Text("‹ Zelda-Layouts", 14.5, BlueBrush, true);
            var name = Ui.Text(g.Title, 17, Ui.White, true);
            name.Margin = new Thickness(14, 0, 0, 0);
            back.VerticalAlignment = name.VerticalAlignment = VerticalAlignment.Center;
            var link = new Border { Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = back, Padding = new Thickness(4, 6, 6, 6) };
            link.MouseLeftButtonUp += (o, e) => ShowGame(null);
            AutomationProperties.SetName(link, "Zurück zu Zelda-Layouts");
            root.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 0), Children = { link, name } });

            string mode = GameChangeOf(g.Key);
            var now = host.GameWorldNow(g.Key);
            root.Children.Add(FullWidth());
            root.Children.Add(Header("Welt"));
            int columns = GameWorlds.Of(g.Key).Length == 4 ? 2 : 3;   // vier Welten: 2 × 2 statt einer einzelnen in der zweiten Reihe
            var pick = new UniformGrid { Columns = columns, Margin = new Thickness(8) };
            var shots = new List<WorldShot>();
            foreach (var w in GameWorlds.Of(g.Key))
            {
                var key = w.Key;
                var shot = new WorldShot(host.GameLookOf(g, w)) { Height = columns == 2 ? 172 : 118 };
                shots.Add(shot);
                pick.Children.Add(TileOf(shot, w.Title, null, now == w, () =>
                {
                    s.GameWorld[g.Key] = key;
                    s.GameChange[g.Key] = "fest";   // selbst ausgesucht, also bleibt sie
                    s.GameStyle = g.Key;
                    host.GameChanged();
                    host.TestApi("/test?event=game&move=12");
                    again();
                }, null));
            }
            root.Children.Add(Card(pick));
            WhenIdle(shots.Where(x => x.Open).Select(x => (Action)x.Fill));

            var change = new StackPanel();
            change.Children.Add(SegmentRow("Wechsel", new[] { "Fest", "Jeden Tag", "Nach Wetter" }, Math.Max(0, Array.IndexOf(GameWorlds.Changes, mode)), i =>
            {
                s.GameChange[g.Key] = GameWorlds.Changes[i];
                host.GameChanged();
                again();
            }));
            change.Children.Add(Divider());
            change.Children.Add(GamePreviews());
            var changes = Card(change);
            changes.Margin = new Thickness(0, 10, 0, 0);
            root.Children.Add(changes);
            root.Children.Add(Footer((mode == "tag" ? "Jeden Tag eine andere Welt, der Reihe nach."
                                     : mode == "wetter" ? GameWorlds.Hint(g.Key) + (host.GameWeather ? "" : " Dafür muss das Wetter an sein.") : "Die gewählte Welt bleibt.") +
                                     " Zur Welt gehören Landschaft, Farben und die beiden Leuchtfarben im Dark Mode."));
        }

        /// <summary>Kachel zum Auswählen: oben das Bild, darunter der Name und auf Wunsch ein Link.</summary>
        FrameworkElement TileOf(FrameworkElement view, string title, string more, bool on, Action pick, Action open, Action<bool> over = null)
        {
            var name = Ui.Text(title, 12.5, on ? Ui.White : Secondary, on);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            name.Margin = new Thickness(4, 6, 4, more == null ? 9 : 0);
            var stack = new StackPanel { Children = { view, name } };
            if (more != null)
            {
                var count = Ui.Text(more, 11.5, BlueBrush, false);
                var link = new Border { Background = Brushes.Transparent, Child = count, HorizontalAlignment = HorizontalAlignment.Center, Padding = new Thickness(10, 2, 10, 8) };
                if (open != null) link.MouseLeftButtonUp += (o, e) => { e.Handled = true; open(); };
                AutomationProperties.SetName(link, title + ": " + more.TrimEnd(' ', '›'));
                stack.Children.Add(link);
            }
            Brush Back(byte a) => new SolidColorBrush(Color.FromArgb(a, 255, 255, 255));
            var tile = new Border
            {
                CornerRadius = new CornerRadius(12), Margin = new Thickness(4), Cursor = Cursors.Hand, Background = Back(on ? (byte)30 : (byte)14),
                BorderThickness = new Thickness(2), BorderBrush = on ? BlueBrush : Brushes.Transparent, Child = stack
            };
            AutomationProperties.SetName(tile, title);
            tile.MouseEnter += (o, e) => { if (!on) tile.Background = Back(24); over?.Invoke(true); };
            tile.MouseLeave += (o, e) => { if (!on) tile.Background = Back(14); over?.Invoke(false); };
            tile.MouseLeftButtonUp += (o, e) => pick();
            return tile;
        }

        // ---------------- Im Leerlauf ----------------
        int idleRun;   // eine neue Seite bricht die alte Reihe ab
        /// <summary>Eins nach dem anderen, sobald sonst nichts zu tun ist: So geht die Seite sofort auf.</summary>
        void WhenIdle(IEnumerable<Action> jobs)
        {
            int mine = ++idleRun;
            var open = new Queue<Action>(jobs.ToList());
            void Next()
            {
                if (mine != idleRun || page != "game" || open.Count == 0) return;
                try { open.Dequeue()(); } catch (Exception ex) { Program.Log(ex); }
                if (open.Count > 0) Dispatcher.BeginInvoke(new Action(Next), DispatcherPriority.Background);
            }
            if (open.Count > 0) Dispatcher.BeginInvoke(new Action(Next), DispatcherPriority.Background);
        }
        static void FadeIn(UIElement el)
        {
            if (!Ui.Clean && !Ui.ReduceMotion) el.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
        }

        // ---------------- Kachel mit echter kleiner Island ----------------
        readonly Dictionary<string, IslandSample> samples = new Dictionary<string, IslandSample>();   // fertige Islands: ein Klick baut die Seite neu
        readonly HashSet<string> samplesUsed = new HashSet<string>();

        /// <summary>Kachel zum Auswählen: kleine Island in ihrer Welt und der Name. Mit der Maus drauf zeigt sie einen Hinweis.</summary>
        FrameworkElement GameTile(GameStyle g, bool on, Action pick, Action worlds)
        {
            if (g == null) return TileOf(PlainPill(), "Aus", null, on, pick, null);
            var look = host.GameLookOf(g, host.GameWorldNow(g.Key));
            if (!samples.TryGetValue(look.Key, out var view)) samples[look.Key] = view = new IslandSample(look);
            else if (view.Parent is Panel old) old.Children.Remove(view);
            samplesUsed.Add(look.Key);
            return TileOf(view, g.Title, GameWorlds.Of(g.Key).Length > 0 ? GameWorlds.Count(g.Key) + " ›" : null, on, pick, worlds, view.Show);
        }

        /// <summary>Was die Seite nicht mehr zeigt (andere Welt, andere Farben), vergessen.</summary>
        void KeepSamples()
        {
            foreach (var k in samples.Keys.Where(k => !samplesUsed.Contains(k)).ToList()) samples.Remove(k);
            samplesUsed.Clear();
        }

        /// <summary>Ohne Layout: die schlichte schwarze Pille.</summary>
        static FrameworkElement PlainPill()
        {
            var time = Ui.Text("14:32", 12, Ui.White, true);
            time.HorizontalAlignment = HorizontalAlignment.Center;
            time.VerticalAlignment = VerticalAlignment.Center;
            return new Grid
            {
                Height = IslandSample.High, IsHitTestVisible = false,
                Children = { new Border { Width = 132, Height = 28, CornerRadius = new CornerRadius(14), Background = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, IslandSample.Line - 14, 0, 0), Child = time } }
            };
        }

        /// <summary>Eine echte Insel, verkleinert. Sie schläft, solange die Maus nicht drauf ist.</summary>
        sealed class IslandSample : Canvas
        {
            /// <summary>Höhe der Kachel und Mittellinie der Form.</summary>
            public const double High = 92, Line = 40;
            readonly GameLook look; readonly TranslateTransform at = new TranslateTransform();
            Buehne stage; Insel isl;
            bool over;

            public IslandSample(GameLook look)
            {
                this.look = look; Height = High; IsHitTestVisible = false; ClipToBounds = true;
                SizeChanged += (o, e) => Fit();
            }

            /// <summary>Noch leer: Der erste Aufbau kostet Zeit, deshalb steht die Seite schon vorher.</summary>
            public bool Open => isl == null;
            public void Fill()
            {
                if (!Open) return;
                isl = new Insel(IslandWindow.LayoutGame(look.Style.Key), BeispielDaten.Daten(), IslandWindow.LayoutPlain(look), look.Dark) { Ruhig = Ui.Clean || Ui.ReduceMotion };
                stage = new Buehne { RenderTransform = at, Fehler = Program.Log, Lebt = () => over && !Ui.ReduceMotion };
                stage.Bild += _ => Place();
                stage.Insel = isl;
                Children.Add(stage);
                Fit();
                if (over) Show(true);
                FadeIn(stage);
            }

            /// <summary>So groß, dass auch der breitere Hinweis samt Karte und Ranken hineinpasst.</summary>
            void Fit()
            {
                if (isl == null || ActualWidth < 40) return;
                var o = isl.Spiel.Ueberstand; double wide = 0, high = 0;
                foreach (var z in new[] { "ruhe", "hinweis" }) { var m = isl.Spiel.Mass(isl, z); wide = Math.Max(wide, m.W); high = Math.Max(high, m.H); }
                stage.K.Setze(Math.Max(.2, Math.Min(.72, Math.Min((ActualWidth - 12) / (wide + o.Left + o.Right), (High - 4) / (high + o.Top + o.Bottom)))));
                stage.Schritt(0);
                stage.Wecke();
            }

            void Place()
            {
                at.X = (ActualWidth - isl.W.V * stage.K.V) / 2;
                at.Y = Line - isl.H.V * stage.K.V / 2;
            }

            public void Show(bool hint)
            {
                over = hint;
                if (isl == null) return;
                isl.Gehe(hint ? "hinweis" : "ruhe");
                stage.Wecke();
            }
        }

        // ---------------- Bild einer Welt ----------------
        /// <summary>Die Übersicht des Layouts in dieser Welt als Bild. Gemalt wird nacheinander im Leerlauf und nur einmal je Aussehen.</summary>
        sealed class WorldShot : Border
        {
            static readonly Dictionary<string, ImageSource> done = new Dictionary<string, ImageSource>();
            readonly GameLook look;
            readonly Image img = new Image { Stretch = Stretch.Uniform };

            public WorldShot(GameLook look)
            {
                this.look = look; IsHitTestVisible = false; Margin = new Thickness(4, 6, 4, 0); Child = img;
                if (done.TryGetValue(look.Key, out var ready)) img.Source = ready;
            }

            public bool Open => img.Source == null;
            public void Fill()
            {
                if (!Open || !IsLoaded) return;
                if (done.Count > 48) done.Clear();   // viele eigene Farben durchprobiert
                img.Source = done[look.Key] = Paint(look, Height, VisualTreeHelper.GetDpi(this).DpiScaleX);
                FadeIn(img);
            }

            static ImageSource Paint(GameLook look, double height, double dpi)
            {
                var isl = new Insel(IslandWindow.LayoutGame(look.Style.Key), BeispielDaten.Daten(), IslandWindow.LayoutPlain(look), look.Dark, "start") { Ruhig = true };
                for (int i = 0; i < 80 && (i < 4 || isl.Laeuft); i++) isl.Schritt(.05);
                isl.Bild();
                var o = isl.Spiel.Ueberstand;
                double k = height / (isl.H.V + o.Top + o.Bottom), w = (isl.W.V + o.Left + o.Right) * k;
                var small = new ContainerVisual { Transform = new MatrixTransform(k, 0, 0, k, o.Left * k, o.Top * k) };
                small.Children.Add(isl.Wurzel);
                var all = new ContainerVisual { Children = { small } };
                var rt = new RenderTargetBitmap((int)Math.Ceiling(w * dpi), (int)Math.Ceiling(height * dpi), 96 * dpi, 96 * dpi, PixelFormats.Pbgra32);
                rt.Render(all);
                rt.Freeze();
                return rt;
            }
        }
    }
}
