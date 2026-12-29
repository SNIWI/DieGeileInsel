using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>
    /// Zelda-Layouts (Effekte/Zelda): Ist eins gewählt, zeichnet das Spiel die ganze Island selbst – Pille, Hinweise und Seiten.
    /// Hier steht nur die Verbindung: welcher Zustand gerade gilt, welche echten Daten hineinkommen und wohin Maus und Tastatur gehen.
    /// </summary>
    public partial class IslandWindow
    {
        Buehne layoutStage; Grid layoutHost; Canvas layoutFields;
        Insel layout;                      // null = die gewohnte Island
        string layoutState = "", layoutStand = "", layoutPage;   // Zustand und was gerade zu sehen ist
        Activity layoutAct, layoutClassic; // „Alles“: diese Seite steht in der gewohnten Ansicht im Rahmen
        Seite layoutFrame; Activity layoutFrameOf;
        DateTime layoutData, layoutSlow, layoutRingData;
        bool layoutGrab, layoutSwipe; double layoutSwipeX;

        internal bool LayoutOn => layout != null;
        /// <summary>Einführung und großer Player bleiben, wie sie sind.</summary>
        static bool LayoutSkips(Activity a) => a == null || a is IntroActivity || a is BigPlayerActivity;

        /// <summary>Statt SetContent: Der gewohnte Inhalt wird gar nicht erst gebaut. false = hier gilt die gewohnte Ansicht.</summary>
        bool LayoutContent(Activity a, bool expanded)
        {
            if (layout == null || LayoutSkips(a)) return false;
            ClearPeeks();
            contentHost.Children.Clear(); currentContent = null; pageCache?.Clear(); layoutFrame = null;
            UpdateCatOverlay(false, 0, 0, false);
            contentWasExpanded = expanded;
            return true;
        }

        // ---------------- An und aus ----------------
        public static Spiel LayoutGame(string key) => key switch { "himmel" => new Totk(), "zwie" => new Tp(), "s-wild" => new Totk.Stufentor(), "s-himmel" => new Totk.Bogentor(), _ => new Botw() };

        /// <summary>Was sich nur mit einem Neubau ändern lässt: Spiel, Dark Mode, Leuchtfarben und die Größe der Seiten.</summary>
        string LayoutKeyOf(GameLook look) => look.Build + FormattableString.Invariant($"/{LayoutPageW:0}x{LayoutPageH:0}");
        string layoutKey = "", layoutWorld = "", layoutMap = "", layoutAnims = "";
        GameLook layoutLook;
        /// <summary>Einstellungen übernehmen. Welt, Karte und Animationen wechseln weich, Spiel und Dark Mode bauen neu. true = ein Layout ist an.</summary>
        bool ApplyLayout(GameLook want)
        {
            if (want == null) { SetLayout(null, false, null); return false; }
            layoutLook = want;
            string style = want.Style.Key, key = LayoutKeyOf(want), world = want.World?.Key ?? "", map = Settings.LayoutMap + Settings.MapRim.On + Settings.MapRim.Hours + Settings.LayoutCell + Settings.ShrineEnd;
            string anims = string.Join("|", Settings.LayoutAnims.OrderBy(x => x.Key).Select(x => FormattableString.Invariant($"{x.Key}:{x.Value.Kind},{x.Value.A},{x.Value.B},{x.Value.Speed},{x.Value.Amount}")));
            if (layout == null || key != layoutKey) { layoutKey = key; layoutWorld = world; layoutMap = map; layoutAnims = anims; SetLayout(style, want.Dark, LayoutChoice(new Wahl(), world)); return true; }
            LayoutChoice(layout.Wahl, world); layout.Ruhig = Ui.Clean || Ui.ReduceMotion;
            if (anims != layoutAnims) { layoutAnims = anims; layout.Waehle("teilchen"); }
            if (map != layoutMap) { layoutMap = map; layout.Waehle("karte"); }
            if (world != layoutWorld) { layoutWorld = world; layout.Waehle("welt"); }
            string look = $"{key}|{world}|{map}|{anims}|{layoutLook.InkA}|{layoutLook.InkB}|{layout.Ruhig}";
            if (look != layoutLast) { layoutLast = look; layoutStage.Wecke(); } else layoutStage.Schau();   // kommt jede Sekunde vorbei
            return true;
        }
        string layoutLast;   // womit zuletzt gezeichnet wurde; null = nach einer Einstellung auf jeden Fall neu zeichnen

        Wahl LayoutChoice(Wahl w, string world)
        {
            w.Karte = Wahl.Karten.Any(k => k.Key == Settings.LayoutMap) ? Settings.LayoutMap : "tag"; w.Rand = Settings.MapRim; w.Pro = layoutLook?.Pro == true; w.Zelle = Settings.LayoutCell && !w.Pro; w.SchreinEnde = Settings.ShrineEnd; w.Welt = world; w.LeuchtA = layoutLook?.InkA; w.LeuchtB = layoutLook?.InkB;
            foreach (var was in new[] { "hinweis", "auf", "teilchen" })
            {
                var a = w.Von(was); Settings.LayoutAnims.TryGetValue(was, out var s); s ??= new LayoutAnim();
                a.Art = Wahl.Arten[was].Any(x => x.Key == s.Kind) ? s.Kind : "spiel"; a.A = LayoutInk(s.A); a.B = LayoutInk(s.B); a.Tempo = s.Speed; a.Menge = s.Amount;
            }
            return w;
        }
        /// <summary>Nur Welt und Leuchtfarben, ohne eigene Animationen: für Kreise, Katzenhaus und Beispiele.</summary>
        internal static Wahl LayoutPlain(GameLook look) => new Wahl { Pro = look.Pro, Welt = look.World?.Key, LeuchtA = look.InkA, LeuchtB = look.InkB };
        static string LayoutInk(string hex) => CatStyle.TryColor(hex, out var c) ? $"#{c.R:X2}{c.G:X2}{c.B:X2}" : null;

        void SetLayout(string key, bool dark, Wahl wahl)
        {
            if (pill == null) return;
            if (key == null)
            {
                layoutKey = "";
                if (layout == null) return;
                LayoutCatHouse(false);
                layout = null; layoutStage.Insel = null; layoutHost.Visibility = Visibility.Collapsed; layoutState = layoutStand = "";
                if (Settings.NotchMode) ApplyNotch();
                LayoutShape(); currentKey = ""; Relayout(); return;
            }
            BuildLayoutHost();
            layout = new Insel(LayoutGame(key), LayoutDaten(), wahl, dark, seiteB: LayoutPageW, seiteH: LayoutPageH) { Ruhig = Ui.Clean || Ui.ReduceMotion, Gelandet = ShrineLanded };
            layout.SchriftFaktor = () => LayoutPages.FontFactor(PageFontFor(layoutAct));
            HookRim(layout);   // Karte.cs
            layoutState = layoutStand = layoutFixed = ""; layoutAct = null;
            layoutStage.Insel = layout; layoutHost.Visibility = Visibility.Visible;
            if (Settings.NotchMode) ApplyNotch();
            LayoutShape(); currentKey = ""; Relayout();
        }

        void BuildLayoutHost()
        {
            if (layoutHost != null) return;
            layoutFields = new Canvas { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            layoutStage = new Buehne
            {
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Felder = layoutFields, Fehler = Program.Log,
                Pille = () => new Size(double.IsNaN(pill.Width) ? pill.ActualWidth : pill.Width, double.IsNaN(pill.Height) ? pill.ActualHeight : pill.Height),
                Lebt = () => layout != null && !GameResting && !Ui.ReduceMotion && (DateTime.Now < gameUntil || (hovering || expandedAct != null) && (DateTime.Now < layoutCalm || LayoutPlays)),
                TippenAn = t => BeginTyping(t), TippenAus = () => EndTyping(true)
            };
            layoutHost = new Grid { Children = { layoutStage, layoutFields } };
            ((Panel)pillInner.Parent).Children.Insert(((Panel)pillInner.Parent).Children.IndexOf(pillInner), layoutHost);   // unter dem gewohnten Inhalt, nicht zugeschnitten: Die Karte ragt heraus
        }

        /// <summary>Die zwei Farben des Layouts für den großen Player, null = ohne.</summary>
        internal (Color A, Color B)? PlayerInk => LayoutOn && Settings.LayoutPlayer ? (layoutLook.A, layoutLook.B) : null;

        DateTime layoutCalm;
        /// <summary>Hier ist gerade jemand: Der Schmuck bewegt sich noch eine Weile, danach steht die Zeichnung still, bis sich etwas ändert oder die Maus wiederkommt.</summary>
        void LayoutBusy() => layoutCalm = DateTime.Now.AddSeconds(GameStyles.OpenSeconds(Settings.GameDeco));
        /// <summary>Auf der Player-Seite läuft Musik: Dort bleibt die Bewegung an.</summary>
        bool LayoutPlays => layoutState == "s:player" && layout?.D.Musik?.Spielt == true;

        /// <summary>Schwarze Fläche, Schatten und Notch-Ohren gehören zur gewohnten Island; das Layout hat seine eigene Form.</summary>
        void LayoutShape()
        {
            bool on = LayoutOn && layoutState != "strich";
            pill.Background = on ? Brushes.Transparent : PlainGround();   // Stilfarben.cs
            LayoutRoom();
            if (pillShadowRef != null) pillShadowRef.Visibility = on ? Visibility.Hidden : Visibility.Visible;
            if (layoutHost != null) layoutHost.Opacity = on ? 1 : 0;
            UpdatePillCorners();
        }

        // ---------------- Zustand und Größe ----------------
        /// <summary>
        /// Seiten sind auf den Pixel so groß wie die der gewohnten Island (Einstellungen: Große Island und Breite). Gezeichnet werden sie mindestens
        /// 484 breit; ist die Island schmaler, verkleinert sich die Zeichnung und bekommt dafür mehr Höhe.
        /// </summary>
        const double LayoutMinW = 484;
        /// <summary>Vergrößerung und Maße der Zeichnung für eine Seite mit pageW × pageH, verkleinert um scale.</summary>
        public static (double K, double W, double H) LayoutFit(double pageW, double pageH, double scale)
        {
            double fit = Math.Min(1, pageW / LayoutMinW);
            return (scale * fit, Math.Max(LayoutMinW, pageW), pageH / fit);
        }
        double LayoutK => LayoutFit(PageWEff, PageH, PageScale).K;
        double LayoutPageW => LayoutFit(PageWEff, PageH, PageScale).W;
        double LayoutPageH => LayoutFit(PageWEff, PageH, PageScale).H;

        string LayoutState(Activity a, bool expanded)
        {
            if (a == null) return "strich";
            if (expanded) return a == dashboard ? LevelState : a is WeatherActivity && a != layoutClassic ? "wetter" : "s:" + LayoutPage(a).Key;
            if (a == clock) return PeekUp(a) ? "maus" : "ruhe";
            if (a.IsAlert) return LayoutWaits(a) ? "warten" : "hinweis";
            if (a is PeekDemoActivity { Music: true }) return PeekUp(a) ? "musikm" : "musik";
            if (a is MediaActivity || a is SpotifyActivity) return Demo ? "ruhe" : PeekUp(a) ? "musikm" : "musik";   // Demo zeigt keine echte Musik
            return PeekUp(a) ? "mehr" : "laden";
        }
        static bool LayoutWaits(Activity a) => a.Category == "claudewait" || a.Id == "claude-wait";

        /// <summary>Breite der kleinen Ansicht, mit der die Kreise verteilt werden.</summary>
        double LayoutPillW(Activity a) => layout == null ? a?.CompactWidth ?? 124 : a == null ? 84 : layout.Spiel.Mass(layout, LayoutState(a, false)).W;

        /// <summary>Größe für Relayout; gewohnte Seiten behalten ihre eigene und bekommen Platz für den Rahmen.</summary>
        void LayoutSize(Activity show, bool expanded, ref double w, ref double h)
        {
            if (layout == null || LayoutSkips(show)) return;
            string z = LayoutState(show, expanded);
            if (MehrDaten.Ist(z)) layout.D.Mehr = PeekOf(show);
            var m = layout.Spiel.Mass(layout, z, expanded ? LayoutPage(show) : null);
            double k = expanded ? LayoutK : 1;
            w = layoutW = m.W * k; h = layoutH = m.H * k;
        }

        /// <summary>Platz, den die Karte in einem Hinweis rechts braucht: Die Auswahl vom Schlummern steht links davon.</summary>
        double HintRight => layout == null ? 0 : layoutLook.Style.Key is "himmel" or "wild" ? 68 : 6;

        string layoutFixed = ""; double layoutW, layoutH;
        /// <summary>Uhrzeit, Akku und Wetter stehen dauerhaft in der Zeichnung. Haben sie sich geändert, übernehmen, auch wenn gleichzeitig die Ansicht wechselt.</summary>
        bool LayoutFresh()
        {
            var d = layout.D;
            string now = $"{(layout.Wahl.Pro ? string.Join(",", d.Heute.Select(g => g.Ab + "+" + g.Dauer)) + d.Fokus + d.Wartend : "")}|{d.Zeit}|{d.HatAkku}{d.Akku}{d.Laedt}|{d.Gruss}|{d.Geschafft}|{d.Wetter?.Code}.{d.Wetter?.Grad}.{d.Wetter?.Tag}|" + string.Join(",", d.Stunden.Select(s => s.H + ":" + s.Code + s.Tag));
            if (now == layoutFixed) return false;
            layoutFixed = now; layout.Frisch(); return true;
        }

        /// <summary>Am Ende von Relayout: Zustand, Daten und Ecken an das Layout geben.</summary>
        void LayoutShow(Activity show, bool expanded)
        {
            if (layout == null) return;
            if (!expanded) { layoutClassic = null; layoutPage = null; }
            if (!expanded || show != dashboard || !LayoutLevels) layoutLevel = 0;
            string z = LayoutSkips(show) ? "strich" : LayoutState(show, expanded);
            bool other = show != layoutAct, was = layoutState != z, neu = was || other;
            bool strip = z == "strich", stripWas = layoutState is "strich" or "";
            layoutState = z;
            if (strip != stripWas) LayoutShape();
            layoutAct = show;
            LayoutCatHouse(!strip && expanded && Settings.CatsMode == "expanded" && ShownCats.Any());
            if (strip) return;
            FillLayout(show, expanded);
            var page = z.StartsWith("s:") ? LayoutPage(show) : null;
            var m = layout.Spiel.Mass(layout, z, page);
            layoutStage.K.Ziel(!expanded ? 1 : LayoutK, .42, 1);
            layoutStage.Ecke.Ziel(m.R, .42, 1);
            if (was || other || page != null && page.Key != layoutPage)
            {
                neu = true; LayoutBusy();
                if (expanded && other) { try { show.LayoutAuf(); } catch (Exception ex) { Program.Log(ex); } if (page != null) page = LayoutPage(show) ?? page; }
                layoutStand = LayoutStand(page);
                layoutPage = page?.Key;
                LayoutFresh();
                layout.Gehe(z, stripWas, page, true);
            }
            if (!expanded && show != null && show.IsAlert && other) GameMove(6);
            if (neu) layoutStage.Wecke(); else layoutStage.Schau();   // Relayout kommt auch ohne Änderung ein paar Mal pro Sekunde vorbei
        }

        /// <summary>Seite als Daten. Gibt es keine (oder wurde „Alles“ gewählt), steht die gewohnte Ansicht im Rahmen des Spiels.</summary>
        Seite LayoutPage(Activity a)
        {
            if (LayoutSkips(a)) return null;
            if (a == dashboard) return LevelPage();   // Ebenen.cs
            if (a != layoutClassic)
                try { if (a.Layout() is { } s) return s; } catch (Exception ex) { Program.Log(ex); }
            return LayoutFrame(a);
        }

        Seite LayoutFrame(Activity a)
        {
            if (layoutFrame != null && layoutFrameOf == a) return layoutFrame;
            string key = PageKeyOf(a) ?? "seite";
            var nat = a.ExpandedSize; FrameworkElement el = null;
            using (GameFont(a)) try { el = a.BuildExpanded(); } catch (Exception ex) { Program.Log(ex); }
            if (el == null) return layoutFrameOf == a && layoutFrame != null ? layoutFrame : new Seite(key, PageTitle(key) ?? "", LayoutIcon(key));
            var box = new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.Both, Child = new Grid { Width = nat.Width, Height = nat.Height, Children = { el } } };
            layoutFrameOf = a;
            return layoutFrame = new Seite("gewohnt-" + key, PageTitle(key) ?? "", LayoutIcon(key)) .Dazu(new Eigen { Key = "gewohnt-" + key, Element = box, Rahmen = false });
        }

        /// <summary>Die offene Seite gleich neu zeichnen (nach einem Klick, wenn neue Daten da sind).</summary>
        /// <summary>Auch Termine, Kacheln und freie Zeilen sofort neu holen, nicht erst nach fünf Sekunden.</summary>
        public void LayoutReload() { layoutSlow = DateTime.MinValue; LayoutNeu(); }
        public void LayoutNeu() { if (layout == null) return; layoutData = DateTime.MinValue; Dispatcher.BeginInvoke(new Action(LayoutTick), DispatcherPriority.Background); }
        /// <summary>Die offene Seite in der gewohnten Ansicht zeigen, vom Spiel nur eingerahmt (Knopf „Alles“).</summary>
        public void LayoutKlassisch() { if (layout == null || expandedAct == null) return; layoutClassic = expandedAct; currentKey = ""; Relayout(); }

        /// <summary>Cursor in das erste Eingabefeld der offenen Seite setzen. false = hier gibt es keins.</summary>
        bool LayoutFocus()
        {
            if (layout == null || expandedAct == null || layoutFields == null) return false;
            var box = Find(layoutFields); if (box == null) return false;
            BeginTyping(box); box.CaretIndex = box.Text.Length; return true;
            static TextBox Find(DependencyObject at)
            {
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(at); i++)
                {
                    var c = VisualTreeHelper.GetChild(at, i);
                    if ((c as TextBox ?? Find(c)) is { IsEnabled: true, IsReadOnly: false, IsVisible: true } t) return t;
                }
                return null;
            }
        }

        // ---------------- Wischen ----------------
        /// <summary>Beim Wischen hängt der Inhalt der Seite an der Maus und verblasst zum Rand hin; Rahmen und Karte bleiben stehen.</summary>
        void LayoutDrag(double dx)
        {
            layoutSwipe = true;
            layout.Zug.Setze((HasNeighbor(dx < 0 ? 1 : -1) ? dx : Rubberband(dx, PageW)) / Math.Max(.05, layoutStage.K.V));
            layoutStage.Wecke();
        }
        /// <summary>Losgelassen: Mit dem Tempo der Hand zurück in die Mitte. Kommt eine neue Seite, blendet sie auf diesem Weg ein.</summary>
        void LayoutDrop(double velocity)
        {
            layoutSwipe = false;
            if (layout == null || layout.Zug.Ruht && layout.Zug.V == 0) return;
            layout.Zug.G = velocity / Math.Max(.05, layoutStage.K.V);
            layout.Zug.Ziel(0, .38, 1);
            layoutStage.Wecke();
        }

        // ---------------- Licht ----------------
        /// <summary>Umriss des Layouts für das Licht am Rand, in der Größe der Island.</summary>
        internal Wegtafel LayoutOutline(double w, double h)
        {
            double k = Math.Max(.05, layoutStage.K.V);
            var g = layout.Spiel.Lichtweg(w / k, h / k, Math.Min(layoutStage.Ecke.V, h / k / 2)).Clone();
            g.Transform = new ScaleTransform(k, k);
            return new Wegtafel(Wegtafel.Flat(g), true);
        }
        /// <summary>„Von selbst“: das Licht vom Spiel. false = dieses Spiel hat keins.</summary>
        bool LayoutLight(Color a, Color b, double speed, double power, bool once)
        {
            if (layout.Leuchte(new LichtWunsch { A = a, B = b, Tempo = speed, Menge = power, Alt = once }) == null) return false;
            layoutStage.Wecke();
            return true;
        }

        // ---------------- Katzen ----------------
        Border layoutCats; Buehne layoutCatStage;
        /// <summary>Haus der Katzen links von der Seite? In der Ecken-Notch immer zur Bildschirmmitte hin.</summary>
        bool CatHouseLeft => CornerOn ? NotchCornerSide == "right" : CatsLeft;
        /// <summary>Die Katzen wohnen in großen Seiten auf einem eigenen kleinen Stück unten neben der Seite: Im Layout ist jeder Platz vergeben, und die Karte bleibt frei.</summary>
        void LayoutCatHouse(bool want)
        {
            if (!want || CatsSignature() != layoutCatSig && layoutCats != null)
            {
                if (layoutCats != null)
                {
                    var gone = layoutCats; layoutCats = null; layoutCatStage = null; stripHiddenAt = DateTime.Now; stripCats.Clear(); gone.IsHitTestVisible = false;
                    var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 1 : 110)); fade.Completed += (s, e) => layoutHost.Children.Remove(gone);
                    gone.BeginAnimation(OpacityProperty, fade);
                }
                if (!want) return;
            }
            if (layoutCats != null) return;
            layoutCatSig = CatsSignature();
            const double w = 80, h = 132; bool left = CatHouseLeft;
            var isl = new Insel(LayoutGame(layoutLook.Style.Key), new Daten(), LayoutPlain(layoutLook), layoutLook.Dark, "ruhe", true) { Ruhig = true };
            isl.Spiel.Nebenform(isl.G(isl.Wurzel), w, h, 20);
            layoutCatStage = new Buehne { IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Insel = isl };
            var tower = BuildCatStrip(); tower.HorizontalAlignment = HorizontalAlignment.Center; tower.Margin = new Thickness(0, 0, 0, 10);
            layoutCats = new Border
            {
                Width = w, Height = h, Background = Brushes.Transparent, HorizontalAlignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(left ? -w - 8 : 0, 0, left ? 0 : -w - 8, 0),
                Child = new Grid { Children = { layoutCatStage, tower } }
            };
            layoutHost.Children.Add(layoutCats);
            CatsRide(layoutCats);
            if (Ui.ReduceMotion) return;
            // wie die Kreise: gleitet neben der Island hervor (Bewegung.cs, 8.14)
            var move = new TranslateTransform(left ? 22 : -22, 0); layoutCats.RenderTransform = move; layoutCats.Opacity = 0;
            var ease = new QuinticEase { EasingMode = EasingMode.EaseOut };
            move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(420)) { BeginTime = TimeSpan.FromMilliseconds(180), EasingFunction = ease });
            layoutCats.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(240)) { BeginTime = TimeSpan.FromMilliseconds(180) });
        }
        string layoutCatSig = "";

        // ---------------- Takt ----------------
        /// <summary>Aus dem Haupttakt: Haben sich Daten geändert, neu zeichnen. Offene Seiten viermal, die Pille zweimal pro Sekunde.</summary>
        void LayoutTick()
        {
            if (!IsLoaded) return;
            var now = DateTime.Now;
            if ((now - layoutRingData).TotalMilliseconds >= 480) { layoutRingData = now; foreach (var f in GameFaces) f.LayTick(); }   // auch ohne Layout der Island: Kreise mit eigenem Spiel
            if (layout == null || layoutState is "strich" or "") return; bool page = layoutState.StartsWith("s:");
            if ((now - layoutData).TotalMilliseconds < (page || layoutState is "musik" or "musikm" ? 240 : 480)) return;
            layoutData = now;
            if (layout.Zieht || layoutSwipe) return;
            var s = page ? LayoutPage(layoutAct) : null;
            if (page && s == null) { currentKey = ""; Relayout(); return; }
            if (page && s.Key != layoutPage) { Relayout(); return; }
            FillLayout(layoutAct, expandedAct != null);
            string stand = LayoutStand(s);
            if (stand == layoutStand) return;
            layoutStand = stand;
            bool fresh = LayoutFresh();
            var m = layout.Spiel.Mass(layout, layoutState, s); double k = expandedAct != null ? LayoutK : 1;
            if (Math.Abs(m.W * k - layoutW) > .5 || Math.Abs(m.H * k - layoutH) > .5) Relayout();   // z. B. ist das Wetter jetzt da und braucht Platz
            if (page) layout.Gehe(layoutState, false, s); else if (!fresh) layout.Frisch();
            layoutStage.Wecke();
        }

        // ---------------- Daten ----------------
        Daten LayoutDaten() { var d = new Daten(); FillLayout(d, null, false); return d; }
        void FillLayout(Activity show, bool expanded) => FillLayout(layout.D, show, expanded);

        void FillLayout(Daten d, Activity show, bool expanded)
        {
            var now = DateTime.Now;
            d.Jetzt = now; d.Zeit = ClockFormat.Time(Settings, now); d.Datum = now.ToString("dddd, d. MMMM", Ui.De); d.Ort = Demo ? "Musterstadt" : Weather?.Place ?? "";
            d.HatAkku = HasBattery && BatteryPct >= 0; d.Akku = Math.Max(0, BatteryPct); d.Laedt = OnAc;
            if (testLevel is { } fake) { d.HatAkku = true; d.Akku = fake.Pct; d.Laedt = fake.Ac; }
            d.Gruss = SeasonGreeting; d.Fokus = FocusOn || levelWaiting != null; d.Wartend = levelWaiting ?? FocusMissedCount;
            d.Arbeitet = activities.OfType<ClaudeActivity>().Any(c => c.State == ClaudeState.Working); d.Geschafft = DoneToday;   // Schrein.cs
            d.Musik = PeekPlayer(show); d.AkkuRest = PeekBattery;   // Drueberfahren.cs
            if (show != null && !expanded && MehrDaten.Ist(LayoutState(show, false))) d.Mehr = PeekOf(show);
            var timer = activities.OfType<TimerActivity>().FirstOrDefault(t => !t.Finished);
            d.Timer = timer == null ? null : new KartenWert { Wert = timer.Fraction, Text = LayoutTime(timer.Remaining), Z = "uhr" };
            d.System = new KartenWert { Wert = R.Klemm(SysMon.Cpu / 100), Text = Math.Round(SysMon.Cpu) + " %", Z = "chip" };
            if (show != null && !expanded && show != clock)
            {
                var h = LayoutHint(show);
                if (show.IsAlert) { if (LayoutWaits(show)) d.Warten = h; else d.Nachricht = h; } else d.Laden = h;
            }
            if ((now - layoutSlow).TotalSeconds < 5 && d.Kacheln.Count > 0 && !(expanded && show == dashboard && (now - layoutSlow).TotalSeconds >= 1)) return;   // Wetter, Termine und Kacheln ändern sich selten
            layoutSlow = now;
            FillWeather(d, now);
            d.Heute = Demo ? Zelda.Daten.Beispiel().Heute : Calendar.Events.Where(e => !e.AllDay && e.Start.Date == now.Date).Select(e => new Gipfel((int)e.Start.TimeOfDay.TotalMinutes, (int)Math.Min(24 * 60 - e.Start.TimeOfDay.TotalMinutes, (e.End - e.Start).TotalMinutes))).ToList();
            d.Termine.Clear();
            if (!Demo) foreach (var e in Calendar.Upcoming(12, 24).Where(e => !e.AllDay && e.Start.Date == now.Date && e.Start > now).Take(3)) d.Termine.Add(new TerminDaten { H = e.Start.Hour, M = e.Start.Minute, Text = e.Title });
            FillRim(d, now);   // Karte.cs
            FillFree(d, now);
            d.Kacheln.Clear();
            foreach (var t in DashTiles.Selected(Settings).Concat(DashTiles.All.Where(x => LayoutTiles.Contains(x.Key))).Distinct().Take(7).Append(DashTiles.More))
            {
                var tile = t;
                d.Kacheln.Add(new Feld { T = t.Short ?? t.Label, Z = LayoutIcon(t.Key), Geh = null, Tipp = () => { try { tile.Run(this); } catch (Exception ex) { Program.Log(ex); } } });
            }
        }
        /// <summary>Womit die Übersicht auf sieben Kacheln aufgefüllt wird, wenn weniger ausgesucht sind.</summary>
        static readonly string[] LayoutTiles = { "note", "timer", "clipboard", "sound", "calendar", "todo", "settings" };

        void FillWeather(Daten d, DateTime now)
        {
            var w = Weather;
            bool has = w != null && w.HasData && Settings.WeatherEnabled;
            d.Stunden.Clear(); d.Tage.Clear();
            if (testWeather) { var b = Daten.Beispiel(); d.Wetter = b.Wetter; d.Stunden.AddRange(b.Stunden); d.Tage.AddRange(b.Tage); d.Ort = b.Ort; return; }   // Schrein.cs
            if (!has) { d.Wetter = null; return; }
            var today = w.Days.FirstOrDefault();
            d.Wetter = new WetterDaten { Grad = (int)Math.Round(w.Temp), Gefuehlt = (int)Math.Round(w.Feels), Wind = (int)Math.Round(w.Wind), Feuchte = w.Humidity, Code = w.Code, Tag = w.IsDay, Text = WeatherService.Text(w.Code), Max = (int)Math.Round(today?.Max ?? w.Temp), Min = (int)Math.Round(today?.Min ?? w.Temp) };
            var hour = now.Date.AddHours(now.Hour);
            var all = w.AllHours.Count > 0 ? w.AllHours : w.Hours;
            foreach (var x in all.Where(x => x.Time >= hour.AddHours(-1)).Take(13)) d.Stunden.Add(new StundeDaten { H = x.Time.Hour, Code = x.Code, Grad = (int)Math.Round(x.Temp), Tag = x.Day });
            if (d.Stunden.Count > 0 && d.Stunden[0].H == now.Hour) d.Stunden.Insert(0, new StundeDaten { H = hour.AddHours(-1).Hour, Code = d.Stunden[0].Code, Grad = d.Stunden[0].Grad, Tag = d.Stunden[0].Tag });   // die Vorschau beginnt erst jetzt: Die letzte Stunde war wie diese
            foreach (var x in w.Days.Take(6)) d.Tage.Add(new TagDaten { Tag = x.Date.Date == now.Date ? "Heute" : x.Date.ToString("ddd", Ui.De), Code = x.Code, Max = (int)Math.Round(x.Max), Min = (int)Math.Round(x.Min) });
        }

        /// <summary>Freie Zeilen der Startseite: Timer, Musik, Aufgaben, der erste Termin von morgen, Regen. Im Demo-Modus erfundene.</summary>
        void FillFree(Daten d, DateTime now)
        {
            d.Statt.Clear();
            int free = 3 - d.Termine.Count;
            if (!Settings.LayoutFill || free <= 0) return;
            List<LayoutPages.Line> lines;
            if (Demo) lines = LayoutPages.Fill(free, "Nachtflug · Die Lampions", true, null, new[] { ("Geschenke einpacken", (DateTime?)now) }, (now.Date.AddDays(1).AddHours(9), "Frühstück bei Mia"), null, now);
            else
            {
                var m = d.Musik; var next = Calendar.Upcoming(30, 48).FirstOrDefault(e => !e.AllDay && e.Start.Date == now.Date.AddDays(1));
                lines = LayoutPages.Fill(free, m == null || string.IsNullOrEmpty(m.Titel) ? null : m.Titel + (string.IsNullOrEmpty(m.Wer) ? "" : " · " + m.Wer), m?.Spielt == true, activities.OfType<TimerActivity>().FirstOrDefault(t => !t.Finished) is { } run ? LayoutPages.Left(run.Remaining) : null,
                    Todo.Connected ? Todo.Open(2).Select(t => (t.Title, t.Due)) : null, next == null ? null : (next.Start, next.Title), LayoutPages.Rain(d.Stunden.Skip(1).Select(s => (s.H, s.Code)).ToList()), now);
            }
            foreach (var l in lines) { var page = l.Page; d.Statt.Add(new Zeile { Z = l.Icon, T = l.Text, R = l.Right, Tipp = () => OpenPage(page) }); }
        }

        static string LayoutTime(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{(int)t.TotalMinutes}:{t.Seconds:00}";

        /// <summary>Alles, was in Pille, Übersicht oder Seite zu sehen ist, als Text: Gleicher Text = nichts zu tun.</summary>
        string LayoutStand(Seite s)
        {
            var d = layout.D; var b = new System.Text.StringBuilder();
            b.Append(d.Zeit).Append('|').Append(d.HatAkku ? d.Akku + (d.Laedt ? "+" : "") : "").Append('|').Append(d.Gruss).Append('|').Append(d.Wetter == null ? "" : d.Wetter.Code + "." + d.Wetter.Grad + d.Wetter.Tag + (d.Stunden.Count > 0 ? d.Stunden[0].H : 0));
            string k = layout.Wahl.Karte;   // die Karte zeigt etwas, das sich ständig ändert
            if (k == "musik" || layoutState is "musik" or "musikm" or "start") b.Append('|').Append(d.Musik?.Titel).Append(d.Musik?.Zeit).Append(d.Musik?.Spielt).Append(d.Musik?.Bild?.GetHashCode());
            if (k == "timer") b.Append('|').Append(d.Timer?.Text);
            if (k == "system") b.Append('|').Append(d.System?.Text);
            foreach (var p in d.Pins) b.Append('|').Append(p.Stand);
            if (layout.Wahl.Pro) b.Append(d.Fokus).Append(d.Wartend); if (layout.Wahl.Pro) foreach (var g in d.Heute) b.Append('|').Append(g.Ab).Append('+').Append(g.Dauer);
            HinweisDaten h = layoutState switch { "hinweis" => d.Nachricht, "warten" => d.Warten, "laden" => d.Laden, _ => null };
            if (h != null) b.Append('|').Append(h.Wer).Append('·').Append(h.Text).Append('·').Append(h.Z).Append('·').Append(h.Wert?.ToString("0.00")).Append(h.Fehler).Append(h.Gut).Append(h.Farbe).Append(h.Bild?.GetHashCode());
            if (layoutState == "start") { foreach (var t in d.Termine) b.Append('|').Append(t.Zeit).Append(t.Text); foreach (var z in d.Statt) b.Append('|').Append(z.T).Append(z.R); foreach (var f in d.Kacheln) b.Append('|').Append(f.T); }
            if (layout.Seitenschrift != null) b.Append('|').Append(PageFontFor(layoutAct));
            if (s != null) b.Append('|').Append(s.Stand);
            if (MehrDaten.Ist(layoutState)) b.Append('|').Append(d.Mehr?.Stand).Append(d.AkkuRest);
            return b.ToString();
        }

        // ---------------- Hinweise und kleine Ansichten ----------------
        /// <summary>Kleine Ansicht einer Aktivität als Daten: eigene (Activities/Layout), sonst aus ihren Texten.</summary>
        internal HinweisDaten LayoutHint(Activity a)
        {
            HinweisDaten h = null;
            try { h = a.Kurz(); } catch (Exception ex) { Program.Log(ex); }
            if (h == null)
                switch (a)
                {
                    case SpotlightActivity s: h = new HinweisDaten { Wer = s.TitleText, Text = s.SubText, Farbe = s.TitleColor ?? s.Tint, Bild = LayoutPicture(s, () => s.Icon?.Invoke()) }; break;
                    case RingDemoActivity r: h = new HinweisDaten { Wer = r.Name, Text = "Beispiel", Z = LayoutRingIcon(r.Kind) }; break;
                    case GenericActivity g:
                        string titel = Ui.OneLine(g.Title), links = Ui.OneLine(g.LeftText), unter = Ui.OneLine(g.Subtitle), rechts = Ui.OneLine(g.RightText);
                        h = new HinweisDaten { Wer = g.Banner ? titel ?? links ?? "" : links ?? titel ?? "", Text = g.Banner ? unter ?? rechts ?? "" : !string.IsNullOrEmpty(rechts) ? rechts : unter ?? "", Farbe = g.Accent, Wert = g.Progress, Bild = g.IconFactory == null ? null : LayoutPicture(g, () => g.IconFactory(28)) };
                        break;
                    default:
                        string kind = RingLookKey(a);
                        string own = PageKeyOf(a) is string page ? PageTitle(page) : null;
                        h = new HinweisDaten { Wer = own ?? LiveKinds.FirstOrDefault(k => k.Item1 == kind).Item2 ?? "", Z = LayoutRingIcon(kind) ?? "glocke" };
                        break;
                }
            h.Fertig = a is SpotlightActivity { Id: "spotlight-claude" };
            if (a is GenericActivity b && h.Ja == null && h.Nein == null) b.Antworten(h);   // Annehmen, Antworten, Auflegen …
            string cat = CategoryOf(a);
            if (h.Z == "glocke" || string.IsNullOrEmpty(h.Z)) h.Z = LayoutCatIcon(a, cat);
            if (a is GenericActivity { LayoutZ: { } zeichen }) { h.Z = zeichen; h.Bild = null; }
            if (cat is "claude" or "claudewait") { h.Z = "claude"; h.Bild = null; }   // das Zeichen vom Layout statt des Logos
            if (h.Farbe is Color c) { if (c == Ui.Red) h.Fehler = true; else if (c == Ui.Green) h.Gut = true; }
            return h;
        }

        static string LayoutRingIcon(string kind) => kind switch
        {
            "call" => "anruf", "claude" => "claude", "music" => "musik", "memo" => "mikro", "timer" or "stopwatch" => "uhr", "focus" => "mond", "github" => "zweig", "countdown" => "sanduhr", _ => null
        };

        /// <summary>Zeichen des Layouts zu einem Hinweis.</summary>
        static string LayoutCatIcon(Activity a, string cat)
        {
            string id = a.Id ?? "";
            if (id.StartsWith("mark-")) return "stern";   // eigener Merker am Rand der Karte
            string z = cat switch { "message" => "chat", "call" => "anruf", "claude" or "claudewait" => "claude", "timer" => "uhr", "reminder" => "kalender", "download" => "laden", "device" => "funk", "copy" => "kopieren", "github" => "zweig", _ => null };
            if (z != null) return z;
            foreach (var (key, icon) in new[] { ("airpods", "kopf"), ("volume", "ton"), ("mute", "ton"), ("mic", "mikro"), ("dmute", "mikro"), ("memo", "mikro"), ("bat", "akku"), ("lowbat", "akku"), ("power", "akku"), ("nobat", "akku"), ("usb", "chip"), ("dev", "maus"), ("logi", "maus"), ("net", "welt"), ("lock", "schloss"), ("caps", "tasten"),
                ("shot", "bild"), ("cam", "bild"), ("privacy", "schloss"), ("snd", "ton"), ("rain", "farbe"), ("season", "stern"), ("own", "herz"), ("countdown", "sanduhr"), ("free", "sonne"), ("focus", "mond"), ("update", "laden"), ("radio", "musik"), ("spotify", "musik"), ("pet", "herz"), ("performance", "chip"), ("dc-", "gruppe"), ("discord", "gruppe"), ("teams", "gruppe"), ("ext", "plus"), ("office", "buero"), ("share", "teilen"), ("shelf", "ordner"), ("game", "stern") })
                if (id.StartsWith(key)) return icon;
            return "glocke";
        }

        /// <summary>Zeichen des Layouts zu einer Kachel oder Seite.</summary>
        internal static string LayoutIcon(string key) => key switch
        {
            "player" => "musik", "sound" => "ton", "brightness" => "sonne", "battery" => "akku", "airpods" or "bluetooth" => "kopf", "system" => "chip", "downloads" => "laden", "clipboard" => "kopieren", "shelf" => "ordner",
            "apps" => "apps", "shortcuts" => "link", "weather" => "sonne", "calendar" => "kalender", "todo" => "haken", "note" => "stift", "worldclock" => "welt", "countdown" => "sanduhr", "freedays" => "stern", "timer" or "stopwatch" or "pomodoro" => "uhr",
            "focus" or "modes" => "mond", "messages" => "chat", "call" => "anruf", "hints" => "glocke", "claude" or "claudevoice" or "claudelimits" => "claude", "office" => "buero", "ai" => "funke", "github" or "ci" => "zweig", "terminal" => "terminal", "convert" => "rechner",
            "mirror" => "mensch", "prompter" => "text", "memo" => "mikro", "lock" => "schloss", "screenshot" => "bild", "ocr" => "text", "logitech" => "maus", "cats" => "herz", "settings" => "zahnrad", "help" => "glocke", "quit" => "weg", "demos" => "stern", "more" => "mehr", "dashboard" => "karte", _ => "kreis"
        };

        readonly Dictionary<Activity, ImageSource> layoutPics = new Dictionary<Activity, ImageSource>();
        /// <summary>Symbol eines Hinweises (Logo der App, Profilbild) einmal als Bild.</summary>
        ImageSource LayoutPicture(Activity a, Func<FrameworkElement> make)
        {
            if (layoutPics.TryGetValue(a, out var have)) return have;
            foreach (var old in layoutPics.Keys.Where(k => !activities.Contains(k)).ToList()) layoutPics.Remove(old);
            ImageSource pic = null;
            try
            {
                var el = make();
                if (el != null && !(el is TextBlock))   // ein Segoe-Zeichen ersetzt das Layout durch sein eigenes
                {
                    el.Measure(new Size(64, 64)); var s = el.DesiredSize;
                    if (s.Width >= 1 && s.Height >= 1)
                    {
                        el.Arrange(new Rect(s)); el.UpdateLayout();
                        double k = 84 / Math.Max(s.Width, s.Height);
                        var bmp = new RenderTargetBitmap((int)Math.Ceiling(s.Width * k), (int)Math.Ceiling(s.Height * k), 96 * k, 96 * k, PixelFormats.Pbgra32);
                        bmp.Render(el); bmp.Freeze(); pic = bmp;
                    }
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return layoutPics[a] = pic;
        }

        // ---------------- Maus ----------------
        bool LayoutMouse => layout != null && !(layoutState is "strich" or "");
        Point LayoutPoint(MouseEventArgs e) => layoutStage.Zu(e.GetPosition(layoutStage));

        void HookLayoutMouse()
        {
            pill.MouseMove += (s, e) =>
            {
                if (!LayoutMouse || mouseDown && !layoutGrab) return;
                LayoutBusy(); layout.Bewege(LayoutPoint(e)); pill.Cursor = layout.Hand ? Cursors.Hand : null; layoutStage.Wecke();
            };
            pill.MouseLeave += (s, e) => { if (LayoutMouse && !layoutGrab) { layout.Verlasse(); layoutStage.Wecke(); } };
        }
        /// <summary>Maustaste gedrückt: Ein Regler nimmt sie, dann gibt es weder Wischen noch Antippen.</summary>
        bool LayoutDown(MouseButtonEventArgs e)
        {
            if (!LayoutMouse || IsInside<TextBox>(e.OriginalSource as DependencyObject)) return false;
            if (!layout.Druecke(LayoutPoint(e))) return false;
            layoutGrab = true; pill.CaptureMouse(); layoutStage.Wecke(); e.Handled = true; return true;
        }
        bool LayoutUp(MouseButtonEventArgs e)
        {
            if (!layoutGrab) return false;
            layoutGrab = false; layout?.Lasse(LayoutPoint(e)); pill.ReleaseMouseCapture(); layoutStage.Wecke(); layoutData = DateTime.MinValue; e.Handled = true; return true;
        }
        /// <summary>Angetippt: Hat etwas im Layout reagiert? Sonst gilt das Antippen der Island.</summary>
        bool LayoutTap(MouseButtonEventArgs e)
        {
            return LayoutMouse && LayoutTapAt(LayoutPoint(e));
        }
        bool LayoutTapAt(Point p)
        {
            if (!layout.Klicke(p, out var go)) return false;
            if (go != null && go.StartsWith("ebene:")) ShowLevel(int.Parse(go.Substring(6)));
            else if (go == "start" && LevelNow != 0) ShowLevel(0);
            else if (go != null) OpenPage(go == "start" ? "dashboard" : go == "wetter" ? "weather" : go.StartsWith("s:") ? go.Substring(2) : go);
            layoutData = DateTime.MinValue; layoutStage.Wecke(); return true;
        }
        bool LayoutRight(MouseButtonEventArgs e) => LayoutMouse && layout.Rechtsklick(LayoutPoint(e));
        bool LayoutWheel(MouseWheelEventArgs e) { if (!LayoutMouse || expandedAct == null || !layout.Rolle(LayoutPoint(e), e.Delta)) return false; layoutStage.Wecke(); return true; }

        // ---------------- Prüfen ----------------
        /// <summary>Prüfhilfe: Seite öffnen, optional einen Eintrag nach seinem Text antippen, dann die Daten als Text speichern.</summary>
        void LayoutDump(string page, string tipp, string path)
        {
            if (page != null && page != CurrentPageKey()) { OpenPage(page); expandedAct?.LayoutAuf(); }
            void Nach(double ms, Action a) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += (s, e) => { t.Stop(); try { a(); } catch (Exception ex) { Program.Log(ex); } }; t.Start(); }
            Nach(900, () =>
            {
                var s = expandedAct?.Layout();
                if (tipp != null && s != null)
                {
                    foreach (var b in s.Bloecke)
                    {
                        Action a = b switch { Liste l => l.Zeilen.Where(z => z.T == tipp).Select(z => z.Tipp ?? z.Umlegen).FirstOrDefault(), Raster r => r.Felder.Where(f => f.T == tipp).Select(f => f.Tipp).FirstOrDefault(), Knoepfe k => k.Felder.Where(f => f.T == tipp).Select(f => f.Tipp).FirstOrDefault(), _ => null };
                        if (a != null) { a(); break; }
                    }
                }
                Nach(700, () => { var n = expandedAct?.Layout(); System.IO.File.WriteAllText(path, n?.Stand ?? "keine Layout-Daten: " + expandedAct?.GetType().Name); });
            });
        }
    }
}
