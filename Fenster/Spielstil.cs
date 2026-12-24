using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Spiel-Stile (Zelda, Hollow Knight, Minecraft, Fallout …): legt Hintergrund und Rand in Island und Kreise, reagiert auf Hinweise
    /// und sorgt für Ruhe bei Vollbild, Fokus und Akku. Tabelle und Vorrang: Services/Spielstile.cs, Zeichnung: Effekte/SpielZeichnung.cs und Effekte/Spiele/.
    /// </summary>
    public partial class IslandWindow
    {
        GameLook game;               // null = aus
        string gameKey = "";
        GameBack gameBack;
        GameEdge gameEdge;
        GameBehind gameBehind;       // schaut hinter Island und Kreisen hervor
        Canvas gameBehindHost;
        readonly GamePulse gamePulse = new GamePulse();
        DispatcherTimer gameTimer;
        DateTime gameUntil, gameLast, gamePreview;
        double gameSpeed;            // läuft weich an und aus, damit Gras und Zeichen nicht einfrieren
        bool gameDeco;               // die Deko um die Island gehört gerade dem Stil (kein Fest)
        Activity gameHint, gamePage;

        GameLook gameDemo;           // Vorführung: dieser Stil, ohne die Einstellung zu ändern
        GameLook GameWanted => IntroRunning ? null : gameDemo ?? (GameStyles.Find(Settings.GameStyle) is { } g ? GameLookOf(g, GameWorldNow(g.Key)) : null);

        /// <summary>Stil und Welt mit dem, was für die Island eingestellt ist: Dark Mode und eigene Leuchtfarben.</summary>
        internal GameLook GameLookOf(GameStyle g, GameWorld world)
        {
            var (a, b) = RingStyles.Inks(Settings, g.Key);
            return new GameLook(g, Settings.GameDark, world, a, b);
        }

        /// <summary>Welt des Stils: die ausgesuchte, die des Tages oder die zum Wetter (Services/Spielwelten.cs).</summary>
        internal GameWorld GameWorldNow(string style)
        {
            Settings.GameWorld.TryGetValue(style, out var wish);
            Settings.GameChange.TryGetValue(style, out var change);
            return GameWorlds.Pick(style, wish, change, DateTime.Now, gameMoods ?? (GameWeather ? GameWorlds.Moods(Weather.Code, Weather.Temp, Weather.IsDay, DateTime.Now.Hour) : null));
        }
        string[] gameMoods;   // nur Test: Wetter vorgeben
        /// <summary>Gibt es Wetter, nach dem sich die Welt richten kann? Ausgeschaltet wird es nicht mehr geladen, der letzte Stand zählt dann nicht.</summary>
        internal bool GameWeather => Settings.WeatherEnabled && Weather.HasData;

        /// <summary>Stil aus den Einstellungen übernehmen; baut nur neu, wenn sich etwas geändert hat.</summary>
        public void ApplyGame()
        {
            if (pillInner == null || pillStackRef == null) return;
            bool all = IntroRunning || gameDemo != null;   // Vorführung und Einführung zeigen alles
            GameLook.Scene = all || Settings.GameScene; GameLook.Type = all || Settings.GameFont; GameLook.Signs = all || Settings.GameSigns;
            GameLook.Notch = NotchOn;
            var want = GameWanted;
            string key = want == null ? "" : want.Key + (Settings.GameHearts ? "+herz" : "") + (NotchOn ? "+notch" + NotchCornerSide : "") +
                         (GameLook.Scene ? "" : "+leer") + (GameLook.Type ? "" : "+schrift") + (GameLook.Signs ? "" : "+ohne");
            if (key == gameKey) { DressRings(); return; }
            // Neue Welt erst nach dem Tippen: Der Neubau nähme das Eingabefeld weg. Eine offene Antwort holte sich dabei sogar den Fokus zurück
            if ((typing || expandedAct is ReplyActivity) && game != null && want?.Style == game.Style) { DressRings(); return; }
            gameKey = key;
            game = GameLook.Now = want;
            GameLook.Hearts = want != null && Settings.GameHearts;

            if (gameBack != null) pillInner.Children.Remove(gameBack);
            if (gameEdge != null) pillStackRef.Children.Remove(gameEdge);
            if (gameBehindHost != null) islandPart.Children.Remove(gameBehindHost);
            gameBack = null; gameEdge = null; gameBehind = null; gameBehindHost = null;
            System.Windows.Documents.TextElement.SetFontStyle(pillInner, want?.Slant ?? FontStyles.Normal);
            if (want != null)
            {
                pillInner.Children.Insert(0, gameBack = new GameBack(gamePulse) { Own = () => pill.CornerRadius });
                if (want.Skin != null) PutBehind();
                gameEdge = new GameEdge(gamePulse, () => pill.CornerRadius, false) { Corner = () => NotchCornerSide };
                FollowPill(gameEdge);
            }
            ApplyIslandRim();   // eigener Verlaufsrand geht aus und kommt danach zurück
            DressRings();   // Kreisstil.cs: Nur wer der Island folgt, zieht sich um
            currentKey = "";   // Schrift, Herzen und Ringe im Inhalt neu bauen
            Relayout();
        }

        IEnumerable<RingFace> GameFaces => ringViews.Values.Select(v => v.Face).Prepend(bubbleFace).ToList();

        /// <summary>Element genau über die Pille legen, mit jeder ihrer Bewegungen.</summary>
        void FollowPill(FrameworkElement el)
        {
            el.VerticalAlignment = VerticalAlignment.Top;
            el.HorizontalAlignment = HorizontalAlignment.Center;
            el.RenderTransformOrigin = pill.RenderTransformOrigin;
            el.RenderTransform = pill.RenderTransform;
            el.SetBinding(WidthProperty, new System.Windows.Data.Binding("Width") { Source = pill });
            el.SetBinding(HeightProperty, new System.Windows.Data.Binding("Height") { Source = pill });
            int at = pillStackRef.Children.IndexOf(pill);
            pillStackRef.Children.Insert(at >= 0 ? at + 1 : pillStackRef.Children.Count, el);
        }

        /// <summary>
        /// Zeichnung hinter die Island legen: ein Canvas ohne Breite direkt vor der Pille. Er verschiebt nichts, liegt hinter den Kreisen
        /// und fährt mit der Reihe weg.
        /// </summary>
        void PutBehind()
        {
            gameBehind = new GameBehind(gamePulse, () => pill.CornerRadius)
            {
                RenderTransformOrigin = pill.RenderTransformOrigin, RenderTransform = pill.RenderTransform,
                Open = () => (RingsWidth(ringPanelL) < 1, GameRightFree < 1)
            };
            gameBehind.SetBinding(WidthProperty, new System.Windows.Data.Binding("ActualWidth") { Source = pill });
            gameBehind.SetBinding(HeightProperty, new System.Windows.Data.Binding("ActualHeight") { Source = pill });
            gameBehindHost = new Canvas { Width = 0, Height = 0, VerticalAlignment = VerticalAlignment.Top, FlowDirection = FlowDirection.LeftToRight, IsHitTestVisible = false, Children = { gameBehind } };
            var mine = gameBehindHost;
            void Centre(object o, SizeChangedEventArgs e)
            {
                if (mine != gameBehindHost) { pill.SizeChanged -= Centre; pillStackRef.SizeChanged -= Centre; return; }
                Canvas.SetLeft(gameBehind, (pillStackRef.ActualWidth - pill.ActualWidth) / 2);
            }
            pill.SizeChanged += Centre;
            pillStackRef.SizeChanged += Centre;
            Panel.SetZIndex(gameBehindHost, -3);
            islandPart.Children.Insert(islandPart.Children.IndexOf(pillStackRef), gameBehindHost);
            Centre(null, null);
        }

        /// <summary>„using var font = GameFont();“: Solange der Inhalt gebaut wird, gilt die Schrift des Stils (die Einstellungen behalten ihre).</summary>
        StyledFont GameFont() => new StyledFont(game?.Font, game?.FontScale ?? 1);
        readonly struct StyledFont : IDisposable
        {
            readonly System.Windows.Media.FontFamily before;
            readonly double scale;
            public StyledFont(System.Windows.Media.FontFamily f, double k) { before = Ui.StyleFont; scale = Ui.StyleScale; Ui.StyleFont = f; Ui.StyleScale = k; }
            public void Dispose() { Ui.StyleFont = before; Ui.StyleScale = scale; }
        }

        /// <summary>Hinweis-Pillen unter der Island (AlertStack.cs) bekommen denselben Hintergrund und Rand, ohne Bewegung.</summary>
        FrameworkElement GameWrap(FrameworkElement content, CornerRadius r)
        {
            if (game == null) return content;
            var still = new GamePulse { Free = true, Act = 1, ActTo = 1 };
            return new Grid { Children = { new GameBack(still, () => r), content, new GameEdge(still, () => r, true) } };
        }

        /// <summary>Rechts neben der Island steht ein Kreis: Dort wachsen keine Ranken.</summary>
        double GameRightFree => RingsWidth(ringPanelR) + (bubbleShown ? 1 : 0);

        /// <summary>Aus den Einstellungen: sofort übernehmen statt erst zur nächsten Sekunde.</summary>
        public void GameChanged()
        {
            Settings.Save();
            SeasonSecond();
            if (gameDeco) seasonNext = GameStyles.NextMove(seasonNext, DateTime.Now, Settings.GameDeco);
        }

        // ---------------- Bewegung ----------------
        bool GameResting => tucked || SeasonResting;

        /// <summary>Einige Sekunden Bewegung (verlängert eine laufende).</summary>
        void GameMove(double seconds)
        {
            if (GameResting || !GameAny) return;
            var until = DateTime.Now.AddSeconds(seconds);
            if (until > gameUntil) gameUntil = until;
            GameWake();
        }

        void GameWake()
        {
            if (!GameAny) return;
            if (gameTimer == null)
            {
                gameTimer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
                gameTimer.Tick += (s, e) => GameFrame();
            }
            if (gameTimer.IsEnabled) return;
            gameLast = DateTime.Now;
            gameTimer.Start();
        }

        void GameFrame()
        {
            var now = DateTime.Now;
            double dt = Math.Max(0, Math.Min(0.06, (now - gameLast).TotalSeconds));
            gameLast = now;
            bool any = GameAny, on = any && now < gameUntil && !GameResting;
            gameSpeed = Ui.ReduceMotion ? 0 : on ? Math.Min(1, gameSpeed + dt * 2.5) : Math.Max(0, gameSpeed - dt * 1.6);
            GameArt.T += dt * gameSpeed;
            bool moving = gameSpeed > 0, busy = false;
            void Beat(GamePulse p, GameBack back, GameEdge edge)
            {
                bool was = p.Busy;
                if (Ui.ReduceMotion) p.Jump(); else busy |= p.Step(dt);
                if (!moving && !was) return;
                back?.InvalidateVisual(); edge?.InvalidateVisual();
                if (p == gamePulse) gameBehind?.InvalidateVisual();
            }
            Beat(gamePulse, gameBack, gameEdge);
            foreach (var f in GameFaces) f.Beat(Beat);
            if (!moving && !busy || !any) { gameSpeed = 0; gameTimer.Stop(); }
        }

        /// <summary>Am Ende jedes Neuaufbaus: Steht ein Hinweis oder eine große Seite in der Island?</summary>
        void GameLayout(Activity show, bool alertNow, bool expanded)
        {
            if (game == null) return;
            bool scene = expanded && !(show is OfficeActivity) && !(show is BigPlayerActivity);   // diese beiden füllen ihre Seite selbst
            gamePulse.PageTo = scene ? 1 : 0;
            if (scene) { gamePulse.PageW = targetW; gamePulse.PageH = targetH; }
            gamePulse.ActTo = alertNow ? 1 : 0;
            GameDecoNow();
            if (alertNow && show != gameHint && !GameResting)
            {
                gamePulse.Start(game);
                if (gameDeco) seasonWin?.Burst();
                GameMove(6);
            }
            gameHint = alertNow ? show : null;
            if (scene && show != gamePage) GameMove(8);
            gamePage = expanded ? show : null;
            if (gamePulse.Busy) GameWake();
        }

        // ---------------- Deko und Katzen (aus SeasonSecond) ----------------
        /// <summary>Zacken, Laternen, Bänder: weg bei Festen, mehreren Hinweisen und wenn die Notch in einer Bildschirmecke klebt.</summary>
        void GameDecoNow()
        {
            gamePulse.DecoTo = game?.Skin != null && gameDeco && stackViews.Count == 0 && !(NotchOn && NotchCornerSide != "center") ? 1 : 0;
            if (gamePulse.Deco != gamePulse.DecoTo) GameWake();
        }

        /// <summary>Thema für das Effekt-Fenster: Feste gehen vor, sonst gilt der Spiel-Stil.</summary>
        DayTheme GameTheme(DayTheme today)
        {
            ApplyGame();
            gameDeco = game != null && (gameDemo != null || GameStyles.OwnsDeco(today));   // Vorführung: Der Stil geht vor
            GameDecoNow();
            return gameDeco ? new DayTheme { Key = "game|" + game.Key, Look = "game", Rank = 3 } : today;
        }

        // ---------------- Vorschau und Test ----------------
        /// <summary>Schritte in „Alle Animationen abspielen“: Twilight Princess und Breath of the Wild mit Welten und Dark Mode, je mit einem Hinweis.</summary>
        IEnumerable<(string Name, double Secs, Action Run)> GameTourSteps() => IntroActivity.StyleHighlights.Select(s => (IntroActivity.StyleName(s), 6.5, (Action)(() =>
        {
            gameDemo = IntroActivity.StyleLook(s);
            gamePreview = DateTime.Now.AddSeconds(12);   // die Vorschau darf auch im Fokus und im Akkubetrieb
            ApplyGame();
            SeasonSecond();
            GameMove(7);
            PreviewAlert("claude");
        })));

        /// <summary>Nach jedem Schritt der Vorführung: Zeigt er keinen Spiel-Stil, gilt wieder der eigene.</summary>
        void GameTourDone(GameLook was)
        {
            if (was == null || gameDemo != null) return;
            ApplyGame();
            SeasonSecond();
        }

        /// <summary>
        /// Test: game&amp;key=himmel|wild|zwie|hk|p5|okami|journey|splat|mc|ww|cup|cyber|fallout|celeste|hades|mv|ac|off · &amp;world=Welt (desert, hebra …) · &amp;change=fest|tag|wetter · &amp;mood=snow|rain|night … · &amp;dark=0|1 · &amp;hearts=0|1 · &amp;deco=dezent|normal|viel (gilt bis zum Neustart)
        /// · &amp;move=Sekunden Bewegung · &amp;alert=1 Beispiel-Hinweis · &amp;low=35 Beispiel für die Herzen · &amp;t=Zeit fester Moment
        /// costume&amp;key=wolf,waechter zieht den Katzen reihum Kostüme an (leer = aus), &amp;dark=0|1 ihre Farben, &amp;open=1 öffnet die Auswahl
        /// gamesetup öffnet die Einstellungsseite (&amp;sub=mc gleich die Biome) · gameinfo&amp;path=… hängt den Zustand an eine Datei an. Bilder: seasonsnap.
        /// </summary>
        bool GameTest(string evt, NameValueCollection q)
        {
            if (evt == "costume")
            {
                var wear = q["key"]?.Split(',');
                for (int i = 0; i < Settings.Cats.Count; i++)
                {
                    if (wear != null) Settings.Cats[i].Costume = wear[i % wear.Length];
                    if (q["dark"] != null) Settings.Cats[i].CostumeDark = q["dark"] == "1";
                }
                RefreshCatsIfChanged();
                if (q["open"] == "1") { OpenSetup("cats"); setupWin?.ShowCostumes(); }
                return true;
            }
            if (evt == "gamesetup") { OpenSetup("game"); if (q["sub"] != null) setupWin?.ShowGame(q["sub"]); return true; }
            if (evt == "gameinfo")
            {
                System.IO.File.AppendAllText(q["path"], $"{(game?.Key ?? "aus")}, Deko: {gameDeco}, Takt: {gameTimer?.IsEnabled == true}, Tempo: {gameSpeed.ToString("0.00", CultureInfo.InvariantCulture)}, Hinweis: {gamePulse.Act:0.00}, Seite: {gamePulse.Page:0.00}, Pause: {GameResting}, Kostüm: {seasonCostume}, Effekt-Takt: {seasonWin?.Running == true}\r\n");
                return true;
            }
            if (evt != "game") return false;
            if (q["key"] != null) Settings.GameStyle = GameStyles.Find(q["key"])?.Key ?? "";
            if (GameWorlds.Find(Settings.GameStyle, q["world"]) is { } world) Settings.GameWorld[Settings.GameStyle] = world.Key;
            if (GameWorlds.Changes.Contains(q["change"]) && Settings.GameStyle != "") Settings.GameChange[Settings.GameStyle] = q["change"];
            if (q["mood"] != null) gameMoods = q["mood"] == "" ? null : q["mood"].Split(' ');
            if (q["dark"] != null) Settings.GameDark = q["dark"] == "1";
            if (q["hearts"] != null) Settings.GameHearts = q["hearts"] == "1";
            if (GameStyles.Amounts.Contains(q["deco"])) Settings.GameDeco = q["deco"];
            if (double.TryParse(q["t"], NumberStyles.Any, CultureInfo.InvariantCulture, out var at)) GameArt.T = at;
            double.TryParse(q["move"], NumberStyles.Any, CultureInfo.InvariantCulture, out var secs);
            if (secs > 0 || q["alert"] == "1") gamePreview = DateTime.Now.AddSeconds(Math.Max(8, secs));   // die Vorschau darf auch im Fokus und im Akkubetrieb
            lastActive = DateTime.Now;
            if (tucked) SetTucked(false);
            SeasonSecond();
            if (secs > 0)
            {
                GameMove(secs);
                if (gameDeco && seasonWin != null && !SeasonPaused) { SeasonFollow(); seasonWin.Move(Math.Max(1, secs - 3)); seasonWin.Layer.Warm(2.5); }
            }
            if (q["alert"] == "1") PreviewAlert(q["kind"] ?? "claude");
            if (int.TryParse(q["low"], out int low)) ShowChargingAlert(q["ac"] == "1", low);
            gameBack?.InvalidateVisual(); gameEdge?.InvalidateVisual(); gameBehind?.InvalidateVisual();
            foreach (var f in GameFaces) f.Redraw();
            return true;
        }
    }
}
