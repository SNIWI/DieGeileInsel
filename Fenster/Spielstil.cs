using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>
    /// Zelda-Layouts: welches Spiel und welche Welt gerade gelten, wann sich etwas bewegen darf und wie sie sich vorführen lassen.
    /// Tabellen und Vorrang: Services/Spielstile.cs und Spielwelten.cs, Verbindung zur Island: ZeldaLayout.cs, Zeichnung: Effekte/Zelda/.
    /// </summary>
    public partial class IslandWindow
    {
        DateTime gameUntil, gamePreview, gameNext;
        GameLook gameDemo;           // Vorführung: dieses Layout, ohne die Einstellung zu ändern
        GameLook GameWanted => IntroRunning ? null : gameDemo ?? (GameStyles.Find(Settings.GameStyle) is { } g ? GameLookOf(g, GameWorldNow(g.Key)) : null);

        /// <summary>Spiel und Welt mit dem, was für die Island eingestellt ist: Dark Mode und eigene Leuchtfarben.</summary>
        internal GameLook GameLookOf(GameStyle g, GameWorld world)
        {
            var (a, b) = RingStyles.Inks(Settings, g.Key);
            return new GameLook(g, Settings.GameDark, world, a, b, Settings.GamePro);
        }

        /// <summary>Welt des Spiels: die ausgesuchte, die des Tages oder die zum Wetter (Services/Spielwelten.cs).</summary>
        internal GameWorld GameWorldNow(string style)
        {
            Settings.GameWorld.TryGetValue(style, out var wish);
            Settings.GameChange.TryGetValue(style, out var change);
            return GameWorlds.Pick(style, wish, change, DateTime.Now, gameMoods ?? (GameWeather ? GameWorlds.Moods(Weather.Code, Weather.Temp, Weather.IsDay, DateTime.Now.Hour) : null));
        }
        string[] gameMoods;   // nur Test: Wetter vorgeben
        /// <summary>Gibt es Wetter, nach dem sich die Welt richten kann? Ausgeschaltet wird es nicht mehr geladen, der letzte Stand zählt dann nicht.</summary>
        internal bool GameWeather => Settings.WeatherEnabled && Weather.HasData;

        /// <summary>Layout aus den Einstellungen übernehmen; baut nur neu, wenn sich etwas geändert hat.</summary>
        public void ApplyGame()
        {
            if (pillInner == null || pillStackRef == null) return;
            var want = GameWanted;
            // Anderes Spiel oder Dark Mode erst nach dem Tippen: Der Neubau nähme das Eingabefeld weg
            if ((typing || expandedAct is ReplyActivity) && LayoutOn && want != null && LayoutKeyOf(want) != layoutKey) { DressRings(); return; }
            bool was = LayoutOn;
            ApplyLayout(want);   // ZeldaLayout.cs
            ApplyPlain();        // Stilfarben.cs: Farben und Animationen ohne Layout
            if (was != LayoutOn) ApplyIslandRim();   // der eigene Rand geht aus und kommt danach zurück
            DressRings();   // Kreisstil.cs: Nur wer der Island folgt, zieht sich um
        }

        IEnumerable<RingFace> GameFaces => ringViews.Values.Select(v => v.Face).Prepend(bubbleFace).ToList();

        static readonly FontFamily gameSerif = new FontFamily("Sitka Text, Georgia, Segoe UI");
        /// <summary>„using var font = GameFont(a);“: Solange eine gewohnte Ansicht für den Rahmen des Spiels gebaut wird, gilt dessen Schrift.</summary>
        StyledFont GameFont(Activity a) => new StyledFont(layoutLook != null && LayoutOn && !LayoutSkips(a) && layoutLook.Style.Key == "zwie" ? gameSerif : null, 1);
        readonly struct StyledFont : IDisposable
        {
            readonly FontFamily before;
            readonly double scale;
            public StyledFont(FontFamily f, double k) { before = Ui.StyleFont; scale = Ui.StyleScale; Ui.StyleFont = f; Ui.StyleScale = k; }
            public void Dispose() { Ui.StyleFont = before; Ui.StyleScale = scale; }
        }

        /// <summary>Aus den Einstellungen: sofort übernehmen statt erst zur nächsten Sekunde.</summary>
        public void GameChanged()
        {
            layoutLast = null;
            Settings.Save();
            SeasonSecond();
            gameNext = GameStyles.NextMove(gameNext, DateTime.Now, Settings.GameDeco);
        }

        // ---------------- Bewegung ----------------
        bool GameResting => tucked || SeasonResting;

        /// <summary>Einige Sekunden Bewegung (verlängert eine laufende). Danach schlafen die Bühnen von selbst ein.</summary>
        void GameMove(double seconds)
        {
            if (GameResting || !GameAny) return;
            var until = DateTime.Now.AddSeconds(seconds);
            if (until > gameUntil) gameUntil = until;
            if (LayoutOn) layoutStage.Wecke();
            foreach (var f in GameFaces) f.Wake();
        }

        /// <summary>
        /// Jede Sekunde, vor der Deko der Jahreszeiten: Layout übernehmen und ab und zu etwas Leben hineinbringen.
        /// Feste behalten ihre Deko, eine normale Jahreszeit macht dem Layout Platz.
        /// </summary>
        DayTheme GameTheme(DayTheme today)
        {
            ApplyGame();
            if (GameAny && !GameResting && DateTime.Now >= gameNext) { gameNext = DateTime.Now.AddMinutes(GameStyles.RestMinutes(Settings.GameDeco)); GameMove(20); }
            return LayoutOn && (gameDemo != null || GameStyles.OwnsDeco(today)) ? null : today;
        }

        // ---------------- Vorschau und Test ----------------
        /// <summary>Schritte in „Alle Animationen abspielen“: die drei Spiele mit Welten und Dark Mode, je mit einem Hinweis.</summary>
        IEnumerable<(string Name, double Secs, Action Run)> GameTourSteps() => IntroActivity.StyleHighlights.Select(s => (IntroActivity.StyleName(s), 6.5, (Action)(() =>
        {
            gameDemo = IntroActivity.StyleLook(s);
            gamePreview = DateTime.Now.AddSeconds(12);   // die Vorschau darf auch im Fokus und im Akkubetrieb
            ApplyGame();
            SeasonSecond();
            GameMove(7);
            PreviewAlert("claude");
        })));

        /// <summary>Nach jedem Schritt der Vorführung: Zeigt er kein Layout, gilt wieder das eigene.</summary>
        void GameTourDone(GameLook was)
        {
            if (was == null || gameDemo != null) return;
            ApplyGame();
            SeasonSecond();
        }

        /// <summary>Vorgetäuschter Akkustand für Tests, null = der echte.</summary>
        (int Pct, bool Ac)? testLevel;

        /// <summary>
        /// Test: game&amp;key=wild|himmel|zwie|off · &amp;world=Welt (hebra, snowpeak …) · &amp;change=fest|tag|wetter · &amp;mood=snow|rain|night … · &amp;dark=0|1 · &amp;pro=0|1 · &amp;deco=dezent|normal|viel
        /// · &amp;map=tag|wetter|akku|musik|timer|system|welt · &amp;anim=hinweis|auf|teilchen&amp;art=wellen …&amp;a=FF2D95&amp;b=7A5CFF&amp;speed=1&amp;amount=1 (ohne art = zurücksetzen)
        /// · &amp;move=Sekunden Bewegung · &amp;alert=1 Beispiel-Hinweis (&amp;kind=…) · &amp;low=35 Beispiel für den Akku
        /// costume&amp;key=wolf,waechter zieht den Katzen reihum Kostüme an (leer = aus), &amp;dark=0|1 ihre Farben, &amp;open=1 öffnet die Auswahl
        /// gamesetup öffnet die Einstellungsseite (&amp;sub=wild gleich die Welten) · gameinfo&amp;path=… hängt den Zustand an eine Datei an.
        /// </summary>
        bool GameTest(string evt, NameValueCollection q)
        {
            double Num(string v, double or) => double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var x) ? x : or;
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
                System.IO.File.AppendAllText(q["path"], $"{(LayoutOn ? layoutLook.Key : "aus")}, Zustand: {layoutState}, Karte: {layoutMap}, Größe: {targetW:0}×{targetH:0} (Layout {layoutW:0}×{layoutH:0}, Soll {(LayoutOn ? layout.Spiel.Mass(layout, layoutState).W : 0):0}), Wetter: {layout?.D.Wetter?.Grad}/{layout?.D.Stunden.Count}, wach: {layoutStage?.Wach == true}, Bilder: {layoutStage?.Bilder}, Rechenzeit: {layoutStage?.Zeit:0} ms, {layout?.Wovon}, Kreise wach: {GameFaces.Count(f => f.Awake)}" + Environment.NewLine);
                return true;
            }
            if (evt == "level") { LevelTest(int.TryParse(q["to"], out int to) ? to : 0, Num(q["drag"], 0)); return true; }   // Ebenen.cs
            if (PeekTestRoute(evt, q)) return true;   // Drueberfahren.cs
            if (RimTestRoute(evt, q)) return true;    // Karte.cs
            if (ShrineTest(evt, q)) return true;      // Schrein.cs
            if (evt != "game") return false;
            if (q["key"] != null) Settings.GameStyle = GameStyles.Find(q["key"])?.Key ?? "";
            if (GameWorlds.Find(Settings.GameStyle, q["world"]) is { } world) Settings.GameWorld[Settings.GameStyle] = world.Key;
            if (GameWorlds.Changes.Contains(q["change"]) && Settings.GameStyle != "") Settings.GameChange[Settings.GameStyle] = q["change"];
            if (q["mood"] != null) gameMoods = q["mood"] == "" ? null : q["mood"].Split(' ');
            if (q["dark"] != null) Settings.GameDark = q["dark"] == "1";
            if (q["pro"] != null) Settings.GamePro = q["pro"] == "1";
            if (q["waiting"] != null) levelWaiting = int.TryParse(q["waiting"], out int held) && held >= 0 ? held : null;   // Fokus mit so vielen zurückgehaltenen Hinweisen nachstellen, −1 = echt
            if (GameStyles.Amounts.Contains(q["deco"])) Settings.GameDeco = q["deco"];
            if (Zelda.Wahl.Karten.Any(k => k.Key == q["map"])) Settings.LayoutMap = q["map"];
            if (q["anim"] is string was && Zelda.Wahl.Arten.ContainsKey(was))
            {
                if (q["art"] == null) Settings.LayoutAnims.Remove(was);
                else Settings.LayoutAnims[was] = new LayoutAnim { Kind = q["art"], A = q["a"] == null ? "" : "#" + q["a"], B = q["b"] == null ? "" : "#" + q["b"], Speed = Num(q["speed"], 1), Amount = Num(q["amount"], 1) };
            }
            // wie ein Mausklick ins Layout, Stelle in Anteilen von Breite und Höhe: tap=0.9,0.3
            if (q["tap"]?.Split(',') is { Length: 2 } at && LayoutOn) LayoutTapAt(new System.Windows.Point(Num(at[0], 0) * layout.W.V, Num(at[1], 0) * layout.H.V));
            if (q["akku"] != null) { testLevel = int.TryParse(q["akku"], out int level) ? (Math.Clamp(level, 0, 100), q["ac"] == "1") : null; if (LayoutOn) LayoutReload(); }   // Stand im Layout vortäuschen, ohne Zahl = wieder der echte
            double secs = Num(q["move"], 0);
            if (secs > 0 || q["alert"] == "1") gamePreview = DateTime.Now.AddSeconds(Math.Max(8, secs));   // die Vorschau darf auch im Fokus und im Akkubetrieb
            lastActive = DateTime.Now;
            if (tucked) SetTucked(false);
            SeasonSecond();
            if (secs > 0) GameMove(secs);
            if (q["alert"] == "1") PreviewAlert(q["kind"] ?? "claude");
            if (int.TryParse(q["low"], out int low)) ShowChargingAlert(q["ac"] == "1", low);
            return true;
        }
    }
}
