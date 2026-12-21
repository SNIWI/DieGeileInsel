using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Das eigentliche Fenster: ein großes, unsichtbares Fenster oben in der Mitte,
    /// in dem die schwarze Pille (und der kleine Kreis) leben. Durchsichtige Bereiche
    /// lassen Klicks durch, man merkt das Fenster also nicht.
    /// </summary>
    public sealed partial class IslandWindow : Window
    {
        public readonly Settings Settings = Settings.Load();
        public readonly AudioService Audio = new AudioService();
        public readonly MediaService Media;
        public readonly GeminiService Gemini;
        public readonly CalendarService Calendar;
        public readonly TodoService Todo;
        public readonly ClaudeTracker Claude;
        public readonly WeatherService Weather;
        readonly GameDownloadWatcher Games = new GameDownloadWatcher();
        readonly Dictionary<string, GenericActivity> gameActs = new Dictionary<string, GenericActivity>();
        AiActivity ai;
        public readonly SysStats Stats = new SysStats();

        public bool HasBattery;
        public int BatteryPct = -1;
        public bool OnAc;
        /// <summary>Restzeit, Akku-Zustand, Verlauf, Energiemodus.</summary>
        public readonly PowerInfo Power = new PowerInfo();

        public static string MemoFolder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Sprachmemos");

        readonly List<Activity> activities = new List<Activity>();
        readonly HashSet<string> hidden = new HashSet<string>();
        readonly Stack<string> hiddenStack = new Stack<string>();
        readonly ClockActivity clock;
        readonly DashboardActivity dashboard;
        readonly LocalApi api = new LocalApi();
        readonly BtScanner bt = new BtScanner();
        MediaActivity mediaAct;
        string pinnedId;

        // Darstellung
        Grid rootGrid, contentHost, bubbleContent;
        Border pill, bubble;
        FrameworkElement camDot, micDot, currentContent;
        readonly ScaleTransform pillScale = new ScaleTransform(1, 1);
        // eigene Ebene für Hüpfen und Tropfen: so überschreiben sie den Hover-Zoom (pillScale) nicht, sondern wirken zusätzlich
        readonly ScaleTransform pillFx = new ScaleTransform(1, 1);
        DateTime fxUntil = DateTime.MinValue;   // bis wann ein Tropfen/Hüpfen läuft (ein weiteres Hüpfen wartet darauf)
        System.Windows.Threading.DispatcherTimer fxWait;
        readonly TranslateTransform pillShift = new TranslateTransform();
        // verschiebt die ganze Reihe: X hält sie am Bildschirmrand sichtbar, Y fährt sie nach oben weg
        readonly TranslateTransform rowMove = new TranslateTransform();
        StackPanel rowPanel;
        Grid pillInner;
        System.Windows.Shapes.Path notchEarL, notchEarR;
        // Ecken-Notch: Ohr unten an der Außenseite – die Unterkante geht weich in den seitlichen Bildschirmrand über
        System.Windows.Shapes.Path notchEarB;
        double notchEarSize = -1;
        string notchEarBSide;

        /// <summary>Ecken der Island: rundum rund – im Notch-Modus oben eckig (klebt am Bildschirmrand), nur unten rund,
        /// bei „Geschwungen“ mit nach innen gewölbten Übergängen oben links und rechts.</summary>
        void UpdatePillCorners()
        {
            if (pill == null || pillInner == null) return;
            double w = pill.ActualWidth, h = pill.ActualHeight;
            if (w <= 0 || h <= 0) return;
            bool notch = NotchOn;
            // Notch: straffere Rundung unten als bei der Island (MacBook-Notch ist eher eckig als pillenförmig),
            // groß aufgeklappt etwas weicher; Island: halbe Höhe, groß wie die iPhone-Island
            // Pro: Pille bleibt ganz rund, aufgeklappt ein Rechteck mit großem Radius
            double r = notch ? NotchRadius(h) : Ui.Pro && h > 60 ? Ui.ProPanelRadius : Math.Min(h / 2, 44);
            string corner = NotchCornerSide;
            if (corner == "left" || corner == "right")
            {
                // Ecken-Notch: klebt oben UND seitlich am Rand – nur die innere untere Ecke ist rund, größer als mittig
                double rc = Math.Min(h * 0.75, Math.Max(14, Math.Min(h * 0.5, 34)));
                bool left = corner == "left";
                pill.CornerRadius = left ? new CornerRadius(0, 0, rc, 0) : new CornerRadius(0, 0, 0, rc);
                // Rundungen oben und an der Außenseite liegen außerhalb der sichtbaren Fläche
                pillInner.Clip = new RectangleGeometry(left ? new Rect(-rc, -rc, w + rc, h + rc) : new Rect(0, -rc, w + rc, h + rc), rc, rc);
                UpdateNotchEars(Settings.NotchShape != "straight", h, left ? "right" : "left");
                return;
            }
            pill.CornerRadius = notch ? new CornerRadius(0, 0, r, r) : new CornerRadius(r);
            // Notch: obere Rundung liegt oberhalb der sichtbaren Fläche → oben gerade Kante
            pillInner.Clip = notch
                ? new RectangleGeometry(new Rect(0, -r, w, h + r), r, r)
                : new RectangleGeometry(new Rect(0, 0, w, h), r, r);
            UpdateNotchEars(notch && Settings.NotchShape != "straight", h);
        }

        /// <summary>Untere Rundung der Notch: straffer als bei der Island (MacBook-Notch), Seiten (groß aufgeklappt) etwas weicher.</summary>
        static double NotchRadius(double h) => Math.Min(h / 2, Math.Max(10, Math.Min(h * 0.38, h > 100 ? 34 : 26)));

        /// <summary>Platz oben auf Seiten im Notch-Modus: die Seitensymbole kleben nicht am Bildschirmrand.</summary>
        double NotchPagePad => NotchOn ? 8 : 0;

        /// <summary>Wo sitzt die Notch: center (Standard), left oder right (Ecke oben links/rechts). Nur im Notch-Modus.</summary>
        string NotchCornerSide => NotchOn ? (notchCornerPreview ?? Settings.NotchCorner ?? "center") : "center";
        /// <summary>Notch in einer Ecke (oben links oder rechts).</summary>
        bool CornerOn => NotchCornerSide != "center";
        string notchCornerPreview;

        /// <summary>Gewölbte Übergänge oben an der Notch: wachsen mit der Höhe mit (klein 7 px, groß bis 12 px).</summary>
        void UpdateNotchEars(bool on, double h, string only = null)
        {
            if (notchEarL == null) return;
            // Ecken-Notch: oben nur das innere Ohr (an der Außenseite liegt der Bildschirmrand),
            // dafür unten an der Außenseite eins, das in den seitlichen Rand übergeht
            notchEarL.Visibility = on && only != "right" ? Visibility.Visible : Visibility.Collapsed;
            notchEarR.Visibility = on && only != "left" ? Visibility.Visible : Visibility.Collapsed;
            string bside = on && only != null ? (only == "right" ? "left" : "right") : null;   // Außenseite der Ecke
            notchEarB.Visibility = bside != null ? Visibility.Visible : Visibility.Collapsed;
            if (!on) return;
            double e = Math.Round(Math.Max(7, Math.Min(12, h * 0.24)), 1);
            if (Math.Abs(e - notchEarSize) < 0.05 && bside == notchEarBSide) return;
            notchEarSize = e;
            notchEarBSide = bside;
            var ci = CultureInfo.InvariantCulture;
            string s = e.ToString(ci);
            // links: oben gerade Kante, rechts an der Notch entlang nach unten, dann Viertelkreis zurück nach oben links
            var dl = Geometry.Parse($"M0,0 L{s},0 L{s},{s} A{s},{s} 0 0 0 0,0 Z");
            // rechts gespiegelt
            var dr = Geometry.Parse($"M0,0 L{s},0 A{s},{s} 0 0 0 0,{s} Z");
            notchEarL.Data = dl;
            notchEarR.Data = dr;
            notchEarL.Width = notchEarL.Height = notchEarR.Width = notchEarR.Height = e;
            // knapp überlappen (0,5 px), damit keine helle Haarlinie zwischen Ohr und Notch bleibt
            notchEarL.Margin = new Thickness(-e + 0.5, 0, 0, 0);
            notchEarR.Margin = new Thickness(0, 0, -e + 0.5, 0);
            // unten an der Außenseite: gleiche Form, unter der Notch am Bildschirmrand (links: gefüllt oben links, wie das rechte obere Ohr)
            if (bside != null)
            {
                bool l = bside == "left";
                notchEarB.Data = l ? dr.Clone() : dl.Clone();
                notchEarB.Width = notchEarB.Height = e;
                notchEarB.HorizontalAlignment = l ? HorizontalAlignment.Left : HorizontalAlignment.Right;
                notchEarB.Margin = new Thickness(0, 0, 0, -e + 0.5);
            }
        }

        bool notchPreview;
        DispatcherTimer notchPreviewTimer, notchHoverTimer;
        System.Windows.Media.Effects.Effect bubbleShadow;

        /// <summary>Notch-Modus: Maus kurz auf der Notch lassen → klappt auf (wie bei Notch-Apps am MacBook). Wegfahren schließt wie gewohnt.</summary>
        void NotchHoverStart()
        {
            if (!NotchOn || !Settings.NotchHoverOpen || expandedAct != null || dragging || rightDown) return;
            notchHoverTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(380) };
            notchHoverTimer.Stop();
            notchHoverTimer.Tick -= NotchHoverTick;
            notchHoverTimer.Tick += NotchHoverTick;
            notchHoverTimer.Start();
        }

        void NotchHoverTick(object sender, EventArgs e)
        {
            notchHoverTimer.Stop();
            // nur wenn die Maus noch drauf ist und nicht gerade gedrückt/gezogen wird
            if (hovering && NotchOn && expandedAct == null && !mouseDown && !dragging && !rightDown) ExpandStart();   // Profil-Startseite (Werkzeuge.cs)
        }

        /// <summary>Notch-Modus an – dauerhaft (Einstellung) oder gerade als Beispiel.</summary>
        bool NotchOn => Settings.NotchMode || notchPreview;

        /// <summary>Beispiel aus den Einstellungen: zeigt die Island ein paar Sekunden als Notch (mit einem Hinweis darin).</summary>
        public void PreviewNotch()
        {
            notchPreviewTimer?.Stop();
            if (!Settings.NotchMode)
            {
                notchPreview = true;
                ApplyNotch();
                notchPreviewTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
                notchPreviewTimer.Tick += (s, e) => { notchPreviewTimer.Stop(); notchPreview = false; ApplyNotch(); };
                notchPreviewTimer.Start();
            }
            lastActive = DateTime.Now;
            SetTucked(false);
            Alert("demo-notch", 5, g =>
            {
                g.Glyph = ""; g.Accent = Ui.Accent;
                g.LeftText = "Notch-Modus"; g.RightText = "Beispiel";
                g.RightColor = Color.FromArgb(170, 255, 255, 255);
                g.CompactW = 260;
            });
        }

        /// <summary>
        /// Ecken-Notch: Reihe an den linken bzw. rechten Rand des Fensters (das Fenster selbst sitzt bündig am Bildschirmrand).
        /// Rechts wird die Reihe gespiegelt (Kreis und Katzen links neben der Notch), der Inhalt bleibt lesbar.
        /// Alle Animationen der Pille (Hüpfen, Tropfen, Licht) wachsen von der Ecke aus statt von der Mitte.
        /// </summary>
        void ApplyCornerLayout()
        {
            if (rowPanel == null || pill == null) return;
            string side = NotchCornerSide;
            rowPanel.HorizontalAlignment = side == "left" ? HorizontalAlignment.Left : side == "right" ? HorizontalAlignment.Right : HorizontalAlignment.Center;
            rowPanel.FlowDirection = side == "right" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            // Inhalte immer links nach rechts (sonst stünden Texte und Symbole gespiegelt)
            foreach (var el in new FrameworkElement[] { pillStackRef, bubble, dotsPanel, catsPanel })
                if (el != null) el.FlowDirection = FlowDirection.LeftToRight;
            var origin = side == "left" ? new Point(0, 0) : side == "right" ? new Point(1, 0) : new Point(0.5, 0);
            pill.RenderTransformOrigin = origin;
            if (pillStackRef != null)
                foreach (var child in pillStackRef.Children.OfType<FrameworkElement>()) child.RenderTransformOrigin = origin;
            if (side != "center") { catsSpacer.Width = 0; bubbleSpacer.Width = 0; }
            else { UpdateBubbleSpacer(); UpdateCatsSpacer(); }
            UpdateNudge(false);
        }

        /// <summary>Linke Kante des Fensters für eine Stelle (cx = Abstand zur Mitte). Ecken-Notch: bündig am Rand.</summary>
        double WantLeft(Rect r, double cx) =>
            NotchCornerSide == "left" ? r.Left : NotchCornerSide == "right" ? r.Right - Width : r.Left + (r.Width - Width) / 2 + cx;

        /// <summary>Beispiel aus den Einstellungen: Notch ein paar Sekunden in einer Ecke zeigen.</summary>
        public void PreviewNotchCorner(string side)
        {
            notchCornerPreview = side;
            PreviewNotch();
            ApplyNotch();
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
            t.Tick += (s, e) => { t.Stop(); notchCornerPreview = null; ApplyNotch(); };
            t.Start();
        }

        /// <summary>Notch-Modus an/aus: Abstand oben, Ecken und Position anpassen.</summary>
        void ApplyNotch()
        {
            if (rowPanel != null) rowPanel.Margin = new Thickness(0, NotchOn ? 0 : 6, 0, 0);
            ApplyCornerLayout();
            UpdatePillCorners();
            pageCache?.Clear();   // gemerkte Seiten haben noch die Höhe des anderen Modus
            Ui.NotchDrop = NotchOn && NotchCornerSide == "center";
            // kleiner Kreis daneben: im Notch-Modus eine zweite kleine Notch (oben gerade, unten rund, ohne Schatten nach oben)
            if (bubble != null)
            {
                bubbleShadow ??= bubble.Effect;
                bubble.CornerRadius = NotchOn ? new CornerRadius(0, 0, 14, 14) : new CornerRadius(18);
                bubble.Effect = NotchOn ? null : bubbleShadow;
                UpdateBubbleNotch();
            }
            if (IsLoaded && !dragging) MoveTo(Settings.PosX, Settings.PosY, false, true);
        }
        Activity currentAct, bubbleAct, expandedAct;
        DateTime expandedSince;
        string currentKey = "";
        double targetW, targetH;
        bool bubbleShown;

        // Eingabe
        IntPtr hwnd;
        bool hovering, mouseDown, longPressed, swiped;
        Point downPos;
        readonly DispatcherTimer tick, holdTimer, collapseTimer;
        int tickCount;
        bool fsHidden;

        // Verschieben (rechte Maustaste ziehen) + automatisches Wegfahren
        double HideAfterSeconds => Math.Max(1, Settings.HideDelay);
        bool rightDown, dragging, menuOpen, tucked;
        Point dragStartCursor;
        double dragStartX, dragStartY, nudgeTarget, rowWidth = 160;
        DateTime lastActive = DateTime.Now;

        // Katzen, Discord, Downloads, Mitteilungen, Kurzbefehle
        public readonly DiscordService Discord;
        public readonly TeamsService Teams;
        /// <summary>AirPods-Funktionen (früher eigene App „AirPods Companion“) – startet mit der Island.</summary>
        public AirPodsEngine AirPods;
        public readonly SpotifyService Spotify;
        SpotifyActivity spotifyAct;
        string lastSpotifyTrack;
        public readonly DownloadWatcher Downloads;
        public readonly NotificationMirror Notifications = new NotificationMirror();
        readonly List<CatView> catViews = new List<CatView>();
        readonly TranslateTransform tuckIsland = new TranslateTransform(), tuckCats = new TranslateTransform();
        readonly Dictionary<string, GenericActivity> dlActs = new Dictionary<string, GenericActivity>();
        StackPanel catsPanel, islandPart;
        Border catsSpacer;
        Border bubbleSpacer;      // links, so breit wie Kreis + Punkte rechts → die Pille bleibt genau in der Mitte
        StackPanel dotsPanel;
        bool catsHover;
        DateTime lastInteraction = DateTime.Now;
        DiscordVoiceActivity voiceAct;
        TeamsActivity teamsAct;
        SetupWindow setupWin;
        static readonly Random Rnd = new Random();

        // Zwischenablage-Verlauf (nur im Arbeitsspeicher)
        public readonly List<ClipItem> ClipHistory = new List<ClipItem>();
        /// <summary>Letzte Nachrichten (nur im Arbeitsspeicher, höchstens 30).</summary>
        public readonly List<MsgItem> MsgHistory = new List<MsgItem>();
        DateTime ignoreClipUntil;
        public IntPtr Handle => hwnd;

        // Katzen in der großen Island (seitlich, mit Kratzbaum)
        const double CatColW = 84;
        // Alle Seiten der großen Island haben dieselbe Größe
        const double PageW = 420, PageH = 248; // alle Seiten gleich groß – mit Luft wie bei iOS (inkl. Platz unter den Seitensymbolen)
        const double NavTop = 24; // oben: kleine Seitensymbole mit feiner Linie darunter; der Inhalt beginnt darunter
        const double PageNat = 240; // Entwurfsgröße der Seiten (ExpandedSize)
        /// <summary>Verkleinerung der großen Island (Einstellungen → Allgemein → Große Island).</summary>
        double PageScale => Math.Max(0.6, Math.Min(1.0, Settings.PageScale <= 0 ? 1 : Settings.PageScale));
        /// <summary>Zusätzliche Breite der Seiten (Einstellungen → Allgemein → Breite). Der Inhalt bekommt mehr Platz, wird nicht verzerrt.</summary>
        double PageWide => Math.Max(1.0, Math.Min(1.5, Settings.PageWide));
        double PageWEff => PageW * PageWide;
        readonly List<CatView> stripCats = new List<CatView>();
        bool CatStrip => Settings.CatsMode == "expanded" && ShownCats.Count > 0 && !IntroRunning && !(expandedAct is BigPlayerActivity);
        /// <summary>Wer neben bzw. in der Island sitzt: eigene Begleiter (Erweiterung) oder die Katzen.</summary>
        List<CatConfig> ShownCats => Companions.Shown(Settings);

        // Controller + Player
        readonly bool[] padConnected = new bool[4];
        bool padsInit;
        DateTime mediaGoneSince = DateTime.MinValue;

        static readonly string[] PetLines =
        {
            "Prrrr …", "mag das sehr", "will mehr Streicheleinheiten", "blinzelt dich zufrieden an",
            "macht den Milchtritt", "reibt den Kopf an deiner Hand"
        };

        public IslandWindow()
        {
            Title = "Dynamic Island";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            ShowActivated = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Width = 1600;   // breit genug für Katzen + breiten Claude-Kreis auch bei großer Skalierung (leere Fläche fängt keine Klicks)
            Height = 580;
            MoveTo(Settings.PosX, Settings.PosY, false); // gespeicherte Position

            Media = new MediaService(Dispatcher);
            Gemini = new GeminiService(Settings);
            Calendar = new CalendarService(Settings);
            Todo = new TodoService(Settings);
            Claude = new ClaudeTracker(this);
            ClaudeActivity.WaitColors = () => WaitColors("claude");   // Farbschema „Claude arbeitet“ (Farben.cs)
            ClaudeActivity.DoneColor = () => EventColor("claude", Logos.ClaudeOrange);   // „fertig“ in der eingestellten Farbe statt Grün
            Weather = new WeatherService(Settings);
            Discord = new DiscordService(Settings);
            Teams = new TeamsService(Settings);
            Spotify = new SpotifyService(Settings);
            Downloads = new DownloadWatcher(Dispatcher);
            clock = new ClockActivity(this) { Host = this };
            dashboard = new DashboardActivity(this) { Host = this };
            LiquidGlass.Configure(Settings.Material != "flat", Settings.GlassTint);
            Ui.Accent = Ui.ParseColor(Settings.AccentColor, Ui.Blue);
            Ui.AlertDesign = Settings.AlertSize ?? "small";      // Design der Hinweise (klein, groß, Mitteilung, minimal, leuchtend)
            Ui.CompactAlerts = Ui.AlertDesign == "small" || Ui.AlertDesign == "minimal";
            CatView.CurlUp = Settings.CatsCurl;   // Katzen: im Schlaf einrollen
            CatView.Walk = Settings.CatsWalk;     // Katzen: neben der Island herumlaufen
            CatView.Vibe = Settings.CatsVibe;     // Katzen: zur Musik mitwippen
            CatView.MoodAuto = Settings.CatsMoodAuto;   // Katzen: Laune nach Tageszeit und Wetter
            Ui.AlertMotion = Settings.AlertMotion ?? "slide";
            if (cleanDemo == null) Ui.Clean = Settings.CleanAnim;
            if (proDemo == null) Ui.Pro = Settings.DesignPro;
            ApplyNotch();
            Ui.SpotifyAccent = Ui.ParseColor(Settings.SpotifyColor, Color.FromRgb(0x1E, 0xD7, 0x60));
            BuildVisuals();

            tick = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(50) };
            tick.Tick += (s, e) => OnTick();
            holdTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(420) };
            holdTimer.Tick += (s, e) =>
            {
                holdTimer.Stop();
                if (mouseDown && !swiped) { longPressed = true; OnLongPress(); }
            };
            collapseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
            collapseTimer.Tick += (s, e) =>
            {
                collapseTimer.Stop();
                if (typing || (expandedAct is AiActivity x && x.Sticky) || expandedAct is PrompterActivity || expandedAct is IntroActivity || expandedAct is BigPlayerActivity) return; // beim Tippen / KI-Ergebnis / Teleprompter offen lassen
                if (!hovering && !catsHover) Collapse();
            };

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
        }

        // =================================================================
        //  Aufbau
        // =================================================================
        void BuildVisuals()
        {
            rootGrid = new Grid();
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, Settings.NotchMode ? 0 : 6, 0, 0),   // Notch-Modus: direkt am oberen Rand
                RenderTransform = rowMove
            };
            rowPanel = row;

            pill = new Border
            {
                Background = Brushes.Black,
                Width = 124,
                Height = 30,
                CornerRadius = new CornerRadius(15),
                VerticalAlignment = VerticalAlignment.Top,
                RenderTransformOrigin = new Point(0.5, 0)
            };
            var tg = new TransformGroup();
            tg.Children.Add(pillStretch);
            tg.Children.Add(pillScale);
            tg.Children.Add(pillFx);
            tg.Children.Add(pillShift);
            pill.RenderTransform = tg;

            // Schatten als eigene Fläche HINTER der Pille: Läge der Effekt auf der Pille selbst, müsste WPF bei jeder
            // Bewegung im Inhalt (Wischen, Animationen) die ganze Seite neu durch den Schatten-Filter rendern → Ruckeln.
            var pillShadow = new Border
            {
                Background = Brushes.Black,
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Left,
                RenderTransformOrigin = new Point(0.5, 0),
                RenderTransform = tg,
                IsHitTestVisible = false,
                Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 3, Direction = 270, Opacity = 0.5, Color = Colors.Black }
            };
            pillShadow.SetBinding(WidthProperty, new System.Windows.Data.Binding("Width") { Source = pill });
            pillShadow.SetBinding(HeightProperty, new System.Windows.Data.Binding("Height") { Source = pill });
            pillShadow.SetBinding(Border.CornerRadiusProperty, new System.Windows.Data.Binding("CornerRadius") { Source = pill });

            var inner = new Grid();
            contentHost = new Grid();
            inner.Children.Add(contentHost);
            // Notch-Ohren: kleine, nach innen gewölbte Ecken links und rechts oben – so geht die Notch weich in den
            // Bildschirmrand über (wie beim MacBook). Liegen außerhalb der Pille und werden nicht mit beschnitten.
            notchEarL = new System.Windows.Shapes.Path { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
            notchEarR = new System.Windows.Shapes.Path { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
            notchEarB = new System.Windows.Shapes.Path { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
            foreach (var ear in new[] { notchEarL, notchEarR, notchEarB })
                ear.SetBinding(System.Windows.Shapes.Shape.FillProperty, new System.Windows.Data.Binding("Background") { Source = pill });
            var frame = new Grid();
            frame.Children.Add(inner);
            frame.Children.Add(notchEarL);
            frame.Children.Add(notchEarR);
            frame.Children.Add(notchEarB);
            pill.Child = frame;
            pillInner = inner;
            pill.SizeChanged += (s, e) => UpdatePillCorners();
            targetW = 124;
            targetH = 30;

            bubble = new Border
            {
                Background = Brushes.Black,
                Width = 0,
                Height = 36,
                CornerRadius = new CornerRadius(18),
                Opacity = 0,
                VerticalAlignment = VerticalAlignment.Top,
                Cursor = Cursors.Hand,
                Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Direction = 270, Opacity = 0.5, Color = Colors.Black }
            };
            bubbleContent = new Grid { ClipToBounds = true };
            // Notch-Modus: der Kreis wird zur zweiten kleinen Notch – mit denselben gewölbten Übergängen oben wie die große
            bubbleEarL = new System.Windows.Shapes.Path { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Visibility = Visibility.Collapsed, Fill = Brushes.Black };
            bubbleEarR = new System.Windows.Shapes.Path { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Visibility = Visibility.Collapsed, Fill = Brushes.Black };
            var bubbleFrame = new Grid();
            bubbleFrame.Children.Add(bubbleContent);
            bubbleFrame.Children.Add(bubbleEarL);
            bubbleFrame.Children.Add(bubbleEarR);
            bubble.Child = bubbleFrame;
            bubble.RenderTransform = bubbleDrop;
            bubble.MouseLeftButtonDown += (s, e) => e.Handled = true;
            bubble.MouseEnter += (s, e) => { lastInteraction = DateTime.Now; SetBubbleWide(true); };
            bubble.MouseLeave += (s, e) => SetBubbleWide(false);
            bubble.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (bubbleAct is CountdownPillActivity) ShowCountdown();   // sonst wohnte er danach in der Hauptpille
                else if (bubbleAct != null) { pinnedId = bubbleAct.Id; expandedAct = null; Relayout(); }
            };

            camDot = Ui.Dot(Ui.Green, 8);
            micDot = Ui.Dot(Ui.Orange, 8);
            camDot.Visibility = Visibility.Collapsed;
            micDot.Visibility = Visibility.Collapsed;
            micDot.Margin = new Thickness(4, 0, 0, 0);
            var dots = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(7, 14, 0, 0) };
            dots.Children.Add(camDot);
            dots.Children.Add(micDot);
            dotsPanel = dots;
            // Punkte antippen: welche Apps gerade Kamera bzw. Mikrofon benutzen
            dots.Background = Brushes.Transparent;
            dots.Cursor = Cursors.Hand;
            dots.MouseLeftButtonDown += (s, e) => e.Handled = true;
            dots.MouseLeftButtonUp += (s, e) => { e.Handled = true; ShowPrivacyApps(); };
            dots.SizeChanged += (s, e) => UpdateBubbleSpacer();
            bubble.SizeChanged += (s, e) => UpdateBubbleSpacer();

            // Pille, Kreis und Punkte fahren zusammen nach oben weg …
            islandPart = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, RenderTransform = tuckIsland };
            var pillStack = new Grid { VerticalAlignment = VerticalAlignment.Top };
            pillStack.Children.Add(pillShadow);
            pillStack.Children.Add(pill);
            islandPart.Children.Add(pillStack);
            pillStackRef = pillStack;
            InitAlertStack(pillStack);
            islandPart.Children.Add(bubble);
            Panel.SetZIndex(bubble, -1);   // hinter der Pille – so kann der Kreis in sie hineingleiten
            islandPart.Children.Add(dots);

            // … die Katzen sitzen rechts daneben. Links hält ein unsichtbarer Platzhalter
            // gleicher Breite die Pille in der Mitte.
            catsSpacer = new Border { Width = 0, IsHitTestVisible = false };
            bubbleSpacer = new Border { Width = 0, IsHitTestVisible = false };
            // Platzhalter nachziehen: bei Größenänderungen sofort, während Kreis-Animationen jedes Bild (SyncSpacerFor) –
            // nicht dauerhaft, sonst rendert WPF ständig mit voller Bildrate
            catsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(10, 4, 0, 0),
                RenderTransform = tuckCats
            };
            catsPanel.MouseEnter += (s, e) => { catsHover = true; lastInteraction = DateTime.Now; };
            catsPanel.MouseLeave += (s, e) =>
            {
                catsHover = false;
                if (expandedAct != null && !hovering) collapseTimer.Start();
            };
            catsPanel.SizeChanged += (s, e) => UpdateCatsSpacer();

            row.Children.Add(catsSpacer);
            row.Children.Add(bubbleSpacer);
            row.Children.Add(islandPart);
            row.Children.Add(catsPanel);
            rootGrid.Children.Add(row);
            Content = rootGrid;
            ApplyScale();

            // Seiten wischen wie bei iOS: Inhalt folgt der Maus 1:1, am Rand mit Gummiband-Widerstand,
            // beim Loslassen entscheidet die Wurfrichtung (Schwung) – nicht nur die Strecke.
            pill.PreviewMouseLeftButtonDown += (s, e) =>
            {
                swipeTracking = expandedAct != null && !TileEditor.Active && !IsInside<DragBar>(e.OriginalSource as DependencyObject)
                                && !IsInside<TextBox>(e.OriginalSource as DependencyObject);
                swipeStart = e.GetPosition(contentHost);
                swiped = false;
                pageDrag = false;
                swipeSamples.Clear();
            };
            pill.PreviewMouseMove += (s, e) =>
            {
                if (!swipeTracking || e.LeftButton != MouseButtonState.Pressed) return;
                var p = e.GetPosition(contentHost);
                double dx = p.X - swipeStart.X, dy = p.Y - swipeStart.Y;
                if (!pageDrag)
                {
                    // ~10 px Schwelle, dann klar waagerecht → Seite greifen
                    if (Math.Abs(dx) < 10 || Math.Abs(dx) < Math.Abs(dy) * 1.3) return;
                    pageDrag = swiped = true;
                    holdTimer.Stop();
                    // von der aktuellen Position weiter (falls die Seite gerade noch zurückfedert)
                    double curX = (currentContent?.RenderTransform as TranslateTransform)?.X ?? 0;
                    swipeStart = new Point(swipeStart.X - curX, swipeStart.Y);
                    pill.CaptureMouse();
                    dx = p.X - swipeStart.X;
                    ShowPeeks();
                }
                swipeSamples.Add((Environment.TickCount64, p.X));
                if (swipeSamples.Count > 8) swipeSamples.RemoveAt(0);
                MovePage(dx);
            };
            pill.PreviewMouseLeftButtonUp += (s, e) =>
            {
                if (swipeTracking && swiped)
                {
                    e.Handled = true; // kein Klick auf eine Kachel auslösen
                    bool wasDrag = pageDrag;
                    pageDrag = false;
                    if (wasDrag) EndPageDrag(e.GetPosition(contentHost).X - swipeStart.X);
                    if (mouseDown) { mouseDown = false; SpringBack(); }   // Pille federt zurück (sonst blieb sie ein paar px verschoben)
                    pill.ReleaseMouseCapture();
                }
                pageDrag = false;
                swipeTracking = false;
            };
            pill.MouseLeftButtonDown += Pill_Down;
            // Mittlere Maustaste auf der Island: Text vom Bildschirm lesen
            pill.MouseDown += (s, e) =>
            {
                if (e.ChangedButton != MouseButton.Middle || !Settings.AiEnabled || !Settings.AiMiddleClickOcr) return;
                e.Handled = true;
                StartOcr();
            };
            HookDragDrop();
            InitTools();   // Werkzeuge.cs: Schüttel-Ablage, Mauszeiger, Profile, Bubbles, Ruhe-Player
            StartScreenshotWatch();
            pill.MouseMove += Pill_Move;
            pill.MouseLeftButtonUp += Pill_Up;
            pill.LostMouseCapture += (s, e) =>
            {
                if (pageDrag) { pageDrag = false; swipeTracking = false; SnapPageBack(0); }
                if (pulling) { pulling = false; sizeW?.SetTarget(pullBaseW); sizeH?.SetTarget(pullBaseH); }
                if (mouseDown) { mouseDown = false; holdTimer.Stop(); SpringBack(); }
                if (rightDown) { rightDown = false; EndDrag(); }
            };
            pill.MouseEnter += (s, e) =>
            {
                hovering = true;
                lastInteraction = DateTime.Now;
                foreach (var c in catViews) c.Wake();
                collapseTimer.Stop();
                UpdateHoverScale();
                Relayout();
                NotchHoverStart();
            };
            pill.MouseLeave += (s, e) =>
            {
                hovering = false;
                notchHoverTimer?.Stop();
                UpdateHoverScale();
                if (expandedAct != null) collapseTimer.Start();
                Relayout();
            };
            // Rechte Maustaste: kurz klicken = Menü, gedrückt ziehen = Island verschieben
            pill.MouseRightButtonDown += (s, e) =>
            {
                e.Handled = true;
                if (mouseDown) return;
                rightDown = true;
                dragging = false;
                dragStartCursor = CursorDip();
                dragStartX = Settings.PosX;
                dragStartY = Settings.PosY;
                var mr = MonRect;
                grabDx = dragStartCursor.X - (mr.Left + mr.Width / 2 + Settings.PosX);
                grabDy = dragStartCursor.Y - (mr.Top + Settings.PosY);
                pill.CaptureMouse();
            };
            pill.MouseRightButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (!rightDown) return;
                rightDown = false;
                bool wasDrag = dragging;
                pill.ReleaseMouseCapture();
                EndDrag();
                if (!wasDrag) ShowMenu();
            };
            // Mausrad: wechselt in der großen Island die Seite (statt Lautstärke).
            // Regler (Lautstärke/Helligkeit) und lange Listen bekommen das Rad weiter, bis die Liste am Ende ist.
            pill.PreviewMouseWheel += (s, e) =>
            {
                if (expandedAct == null) { e.Handled = true; return; }
                var src = e.OriginalSource as DependencyObject;
                if (FindUp<DragBar>(src) is DragBar db && db.WheelStep > 0) return;
                if (FindUp<WheelColumn>(src) != null) return;   // Timer-Drehräder drehen
                if (FindUp<ScrollViewer>(src) is ScrollViewer sv && sv.ScrollableHeight > 0.5)
                {
                    bool canScroll = e.Delta > 0 ? sv.VerticalOffset > 0.5 : sv.VerticalOffset < sv.ScrollableHeight - 0.5;
                    if (canScroll) return;
                }
                e.Handled = true;
                WheelPage(e.Delta);
            };
        }

        void OnSourceInitialized(object sender, EventArgs e)
        {
            hwnd = new WindowInteropHelper(this).Handle;
            Native.MakeToolWindow(hwnd);
            try { Native.AddClipboardFormatListener(hwnd); } catch { }
            HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
            RegisterHotkeys();
            Deactivated += (o, ev) => EndTyping(false);
        }

        IntPtr WndProc(IntPtr h, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == 0x031D) OnClipboard();                                   // WM_CLIPBOARDUPDATE
            else if (msg == 0x007E) OnDisplaysChanged();                        // WM_DISPLAYCHANGE (falls SystemEvents ausbleibt)
            else if (msg == 0x0021) { handled = true; return new IntPtr(typing ? 1 : 3); } // WM_MOUSEACTIVATE → nur beim Tippen aktivieren
            else if (msg == 0x0312) { handled = true; OnHotkey(wParam.ToInt32()); } // WM_HOTKEY
            return IntPtr.Zero;
        }

        async void OnLoaded(object sender, RoutedEventArgs e)
        {
            ApplyNotch();   // Notch-Form auch für Pille und Kreis, die erst nach den Einstellungen gebaut wurden
            _ = Calendar.RefreshAsync();
            _ = Todo.RefreshAsync();
            Stats.Sample();
            PollPower();
            PollUsb();
            PollPrivacy();
            lastCaps = Native.CapsLock;
            RememberMonitors();
            _ = WatchRadiosAsync();
            Media.KeepPlayer = Settings.KeepPlayer;
            RefreshCats();
            HookServices();
            NetworkChange.NetworkAvailabilityChanged += OnNetworkChanged;
            NetworkChange.NetworkAddressChanged += OnNetworkAddressChanged;
            _ = CheckWifi(false, true);   // aktuelles WLAN merken, ohne Hinweis
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (s, e) => OnDisplaysChanged();
            api.Query = OnApiQuery;
            api.Start(OnApi);
            StartExtensions();
            InitWork();
            tick.Start();
            Relayout();

            bool noCats = Settings.Cats.Count == 0;
            if (!MaybeFirstIntro())   // erster Start: Einführung statt Begrüßung (Einfuehrung.cs)
            Alert("hello", noCats ? 8 : 6, g =>
            {
                g.Banner = true;
                g.Glyph = "✨";
                g.GlyphFont = Ui.EmojiFont;
                g.Accent = Ui.Yellow;
                g.Title = "Dynamic Island ist aktiv";
                g.Subtitle = noCats ? "Neu: Tippen und Katzen aussuchen" : "Antippen = entfalten · Halten = alle Funktionen";
                if (noCats) g.TapAction = () => { OpenSetup(); return true; };
            });

            await Media.InitAsync();
        }

        protected override void OnClosed(EventArgs e)
        {
            tick.Stop();
            foreach (var a in activities.ToArray())
            {
                try { a.OnRemoved(); } catch { }
            }
            try { Native.RemoveClipboardFormatListener(hwnd); } catch { }
            NetworkChange.NetworkAvailabilityChanged -= OnNetworkChanged;
            NetworkChange.NetworkAddressChanged -= OnNetworkAddressChanged;
            Extensions.StopAll();
            api.Stop();
            UnregisterHotkeys();   // alle Kürzel (früher nur 1–6, 7–9 blieben hängen)
            try { Power.SaveHistory(); } catch { }
            try { Discord.Stop(); } catch { }
            try { Teams.Stop(); } catch { }
            try { AirPods?.Dispose(); } catch { }
            try { Downloads.Stop(); } catch { }
            try { StopWork(); } catch { }
            Settings.Save();
            base.OnClosed(e);
        }

        // =================================================================
        //  Aktivitäten verwalten
        // =================================================================
        // ---- Hinweise gestaffelt nach Priorität ----
        readonly List<(Activity a, TimeSpan dur, DateTime queued)> alertQueue = new List<(Activity, TimeSpan, DateTime)>();

        public static readonly (string Key, string Name)[] AlertCategories =
        {
            ("call", "Anrufe"), ("message", "Nachrichten"), ("claude", "Claude"), ("reminder", "Termine & Erinnerungen"),
            ("timer", "Timer"), ("download", "Downloads & Spiele"), ("device", "Geräte"), ("copy", "Kopieren"), ("github", "GitHub"), ("other", "Sonstiges"),
        };

        /// <summary>Kurze Systemanzeigen (Lautstärke, Feststelltaste …) laufen außerhalb der Warteschlange.</summary>
        static bool Transient(Activity a) =>
            a.Id == "volume" || a.Id == "caps" || a.Id == "dmute" || a.Id == "pet" || a.Id == "usb-out" || a.Id.StartsWith("bt-off-") || a.Id == "dmute";

        static string CategoryOf(Activity a)
        {
            var id = a.Id ?? "";
            // alle Claude-Meldungen (auch „wartet“ und Mitteilungen der Claude-App) zählen als „Claude“
            if (a.Category == "claudewait" || id == "claude-wait" || id == "claude-toast" || id.StartsWith("spotlight-claude")) return "claude";
            if (!string.IsNullOrEmpty(a.Category)) return a.Category;
            if (id == "call-in") return "call";
            if (id == "msg" || id == "reply") return "message";
            if (id == "timerdone") return "timer";
            if (id == "cal-alert" || id == "todo-alert") return "reminder";
            if (id == "dl-done" || id == "game-done") return "download";
            if (id.StartsWith("bt-") || id.StartsWith("dev-") || id == "usb-in" || id.StartsWith("airpods")) return "device";
            if (id == "clip") return "copy";
            if (id.StartsWith("gh-")) return "github";
            return "other";
        }

        int RankOf(Activity a)
        {
            var list = Settings.AlertPriority ?? new List<string>();
            int i = list.IndexOf(CategoryOf(a));
            return i < 0 ? list.Count : i;
        }

        void Enqueue(Activity a, TimeSpan dur)
        {
            foreach (var k in stackShownAt.Keys.Where(k => k.Id == a.Id).ToList()) stackShownAt.Remove(k);   // neue Zeit zählt neu
            alertQueue.RemoveAll(q => q.a.Id == a.Id);   // gleicher Hinweis nur einmal in der Schlange
            alertQueue.Add((a, dur < TimeSpan.FromSeconds(2) ? TimeSpan.FromSeconds(2) : dur, DateTime.Now));
        }

        /// <summary>Kein Hinweis mehr sichtbar? → den wichtigsten wartenden zeigen.</summary>
        void PumpAlertQueue()
        {
            if (alertQueue.Count == 0) return;
            var now = DateTime.Now;
            alertQueue.RemoveAll(q => (now - q.queued).TotalSeconds > 90);   // zu alt → verwerfen
            bool busy = activities.Any(x => x.IsAlert && !Transient(x) && !x.Finished && (!x.ExpiresAt.HasValue || x.ExpiresAt > now));
            if (busy || alertQueue.Count == 0) return;
            var next = alertQueue.OrderBy(q => RankOf(q.a)).ThenBy(q => q.queued).First();
            var left = StackRemaining(next);   // war schon als Pille zu sehen → nur noch die Restzeit
            alertQueue.Remove(next);
            stackShownAt.Remove(next.a);
            var a = next.a;
            a.Finished = false;
            a.ExpiresAt = now + (left < TimeSpan.FromSeconds(2) ? TimeSpan.FromSeconds(2) : left);
            a.CreatedAt = now;
            if (!activities.Contains(a)) activities.Add(a);
            lastActive = now;
            if (currentKey.Contains(a.Id)) currentKey = "";
            Dispatcher.BeginInvoke(new Action(Morph), DispatcherPriority.Loaded);
        }

        public void Add(Activity a)
        {
            a.Host = this;
            if (FocusHolds(a)) { RememberMissed(a); return; }
            if (IntroHolds(a)) return;   // Einführung: echte Hinweise warten bis danach   // Fokus: Hinweis wartet bis zur Zusammenfassung
            // Mehrere Hinweise gleichzeitig: nacheinander nach Prioritätsliste statt sich gegenseitig zu überdecken
            if (a.IsAlert && !Transient(a))
            {
                var now = DateTime.Now;
                var cur = activities.FirstOrDefault(x => x.IsAlert && !Transient(x) && x.Id != a.Id && !x.Finished
                                                         && (!x.ExpiresAt.HasValue || x.ExpiresAt > now));
                if (cur != null)
                {
                    var dur = a.ExpiresAt.HasValue ? a.ExpiresAt.Value - now : TimeSpan.FromSeconds(4);
                    if (RankOf(a) < RankOf(cur))
                    {
                        // wichtiger → unterbricht; der aktuelle wartet mit seiner Restzeit
                        var rem = cur.ExpiresAt.HasValue ? cur.ExpiresAt.Value - now : TimeSpan.FromSeconds(3);
                        activities.Remove(cur);
                        Enqueue(cur, rem);
                    }
                    else
                    {
                        Enqueue(a, dur);
                        UpdateAlertStack();   // erscheint sofort als Pille unter der Island
                        return;
                    }
                }
            }
            var existing = activities.FirstOrDefault(x => x.Id == a.Id);
            if (existing != null) { var pin = pinnedId; RemoveInternal(existing); pinnedId = pin; }   // Ersatz behält den Pin
            activities.Add(a);
            hidden.Remove(a.Id);
            CatsNotice(a);
            // nur Hinweise (Nachrichten, „fertig“ …) holen die Island hervor – laufende Dinge (Claude, Timer, Musik) nicht
            if (a.IsAlert)
            {
                lastActive = DateTime.Now;
                // Apple-Stil: die Island „tropft“ beim Hinweis kurz in die Länge und federt aus (nicht bei Lautstärke & Co.)
                if (a.Id != "volume" && a.Id != "caps" && a.Id != "clip" && a.Id != "dmute")
                    Dispatcher.BeginInvoke(new Action(Morph), DispatcherPriority.Loaded);
            }
            if (currentKey.Contains(a.Id)) currentKey = "";
            Relayout();
        }

        void RemoveInternal(Activity a)
        {
            activities.Remove(a);
            hidden.Remove(a.Id);
            if (pinnedId == a.Id) pinnedId = null;   // sonst bliebe der Pin für immer (z. B. Claude-Sitzung nach Antippen)
            if (expandedAct == a) expandedAct = null;
            if (a == mediaAct) mediaAct = null;
            try { a.OnRemoved(); } catch (Exception ex) { Program.Log(ex); }
            // „Claude ist fertig“ vorbei → auch der fertige Kreis geht mit weg (Island fährt wieder hoch)
            if (a is SpotlightActivity sp && sp.Category == "claude")
                foreach (var ca in activities.OfType<ClaudeActivity>().Where(x => x.State == ClaudeState.Done && x.Id != pinnedId).ToList())
                    ca.Finished = true;
            // kurz danach antippen holt die Meldung zurück
            if (a is ClaudeActivity done && done.State == ClaudeState.Done) { recentClaude = done; recentClaudeAt = DateTime.Now; }
        }

        ClaudeActivity recentClaude;
        DateTime recentClaudeAt;
        const double ClaudeGraceSeconds = 6;

        /// <summary>Gerade verschwundene „Claude ist fertig“-Meldung zurückholen (Antippen kurz danach).</summary>
        bool ReviveRecentClaude()
        {
            var c = recentClaude;
            if (c == null || (DateTime.Now - recentClaudeAt).TotalSeconds > ClaudeGraceSeconds || activities.Contains(c)) return false;
            recentClaude = null;
            c.Revive(30);
            Add(c);
            pinnedId = c.Id;
            Relayout();
            return true;
        }

        /// <summary>Island kurz zeigen (z. B. Claude ist fertig oder wartet auf dich).</summary>
        public void Nudge()
        {
            lastActive = DateTime.Now;
            Relayout();
        }

        /// <summary>Baut die Ansicht einer Aktivität neu (z. B. wenn sich ihre Buttons ändern).</summary>
        public void Rebuild(Activity a)
        {
            if (a == currentAct) currentKey = "";
            if (a == bubbleAct) bubbleAct = null;
            Relayout();
        }

        /// <summary>Kurzer Hinweis. Gibt es schon einen mit derselben id, wird er aktualisiert.</summary>
        public GenericActivity Alert(string id, double seconds, Action<GenericActivity> setup)
        {
            var g = activities.FirstOrDefault(x => x.Id == id) as GenericActivity;
            bool isNew = g == null || !g.IsAlert;
            if (isNew) g = new GenericActivity { Id = id, IsAlert = true, Expandable = false };
            setup(g);
            g.ExpiresAt = DateTime.Now.AddSeconds(seconds);
            if (isNew) Add(g);
            else { g.Refresh(); Relayout(); }
            return g;
        }

        // =================================================================
        //  Layout + Animation
        // =================================================================
        public void Relayout()
        {
            var now = DateTime.Now;
            FitWindow();   // vor dem Aufklappen wieder volle Fensterhöhe (Sparsam.cs)
            foreach (var a in activities.ToArray())
            {
                bool expired = a.ExpiresAt.HasValue && now >= a.ExpiresAt.Value;
                if (expired && hovering && a == currentAct && !a.Finished)
                {
                    a.ExpiresAt = now.AddSeconds(1); // Hinweis bleibt, solange die Maus drauf ist
                    expired = false;
                }
                if (a.Finished || expired) RemoveInternal(a);
            }
            PumpAlertQueue();   // wartende Hinweise nachrücken lassen

            var visible = activities.Where(a => !hidden.Contains(a.Id)).ToList();
            var alert = visible.Where(a => a.IsAlert).OrderByDescending(a => a.CreatedAt).FirstOrDefault();
            var live = visible.Where(a => !a.IsAlert)
                              .OrderByDescending(a => a.Id == pinnedId ? int.MaxValue : a.Priority)
                              .ThenBy(a => a.CreatedAt)
                              .ToList();
            // Manche Aktivitäten (Claude) wohnen lieber im kleinen Kreis – außer du hast sie angetippt (angepinnt)
            var bubblePref = live.FirstOrDefault(a => a.PreferBubble && a.Id != pinnedId);
            live.RemoveAll(a => a.PreferBubble && a.Id != pinnedId);
            Activity primary = alert ?? live.FirstOrDefault();
            var next = alert != null ? live.FirstOrDefault() : live.Skip(1).FirstOrDefault();
            Activity secondary = bubblePref is CountdownPillActivity ? next ?? bubblePref : bubblePref ?? next;   // der Countdown macht Platz für Laufendes

            if (expandedAct != null && expandedAct != dashboard &&
                (!activities.Contains(expandedAct) || hidden.Contains(expandedAct.Id)))
                expandedAct = null;
            if (expandedAct != null && alert != null && alert.CreatedAt > expandedSince && !(expandedAct is BigPlayerActivity))
                DropExpanded();

            Activity show;
            bool expanded = false;
            double w, h;
            if (expandedAct != null)
            {
                show = expandedAct;
                expanded = true;
                w = (PageWEff + (CatStrip ? CatColW : 0)) * PageScale; // Platz für Katzen + Kratzbaum
                h = (PageH + NotchPagePad) * PageScale;
                if (show is IntroActivity) { w = IntroW * IntroK; h = (IntroH + NotchPagePad) * IntroK; }
                else if (show is BigPlayerActivity) { w = BigW * BigK; h = (BigH + NotchPagePad) * BigK; }   // großer Player: etwa halbe Bildschirmbreite
                  // Einführung: so groß wie möglich   // Notch: oben etwas Luft unter dem Bildschirmrand
                secondary = null;
            }
            else if (primary != null) { show = primary; w = primary.CompactWidth; h = primary.CompactHeight; }
            else if (hovering || Settings.IdlePill) { show = clock;   // Leerlauf-Pille zeigt Uhrzeit + Wetter
                w = clock.CompactWidth; h = clock.CompactHeight; }
            else
            {
                show = null;
                if (Settings.IdlePill) { w = 124; h = 30; }
                else { w = 84; h = 8; }
            }

            // „Claude ist fertig“: der kleine Kreis fließt in die Island hinein statt daneben stehen zu bleiben
            bool mergeBubble = false;
            if (!expanded && show != null && show == alert && alert.Id == "spotlight-claude" && secondary is ClaudeActivity ca && (bubbleMerged || ca.State == ClaudeState.Done))
            {
                secondary = null;
                mergeBubble = true;
            }

            string key = show == null
                ? "idle"
                : (expanded ? "E:" : "C:") + show.Id + ":" + w.ToString(CultureInfo.InvariantCulture) + "x" + h.ToString(CultureInfo.InvariantCulture);
            if (key != currentKey)
            {
                currentKey = key;
                SetContent(show, expanded, w, h);
            }
            bool alertNow = show != null && show.IsAlert && !expanded;
            AnimateSize(w, h, (alertNow || alertShownBefore) && Ui.AlertMotion != "morph");   // Hinweise sanft hinein- und wieder hinausschieben
            alertShownBefore = alertNow;
            rowWidth = ComputeRowWidth(w, secondary != null);
            PlaceCats();
            UpdateNudge(!dragging);

            if (secondary != null)
            {
                if (bubbleAct != secondary)
                {
                    bubbleAct = secondary;
                    if (bubbleWide)
                    {
                        bubbleWide = false;
                        bubble.BeginAnimation(WidthProperty, new DoubleAnimation(36, TimeSpan.FromMilliseconds(300)));
                    }
                    bubbleContent.Children.Clear();
                    FrameworkElement m = null;
                    try { m = secondary.BuildMinimal(); } catch (Exception ex) { Program.Log(ex); }
                    if (m != null)
                    {
                        m.HorizontalAlignment = HorizontalAlignment.Center;
                        m.VerticalAlignment = VerticalAlignment.Center;
                        bubbleContent.Children.Add(m);
                    }
                }
                ShowBubble(true);
            }
            else
            {
                bubbleAct = null;
                ShowBubble(false, mergeBubble);
            }
            UpdateDoneCheck(!expanded && show != null && show.Id == "spotlight-claude");
            mergeAnimating = false;
            // Einfließen endete ohne Herauslösen (Antippen, Übersicht geöffnet, Kreis abgelaufen) → Merk-Flag zurücksetzen,
            // sonst flöge das nächste ✓ aus dem Leeren herein
            if (!mergeBubble && !bubbleShown && bubbleMerged) bubbleMerged = false;
        }

        void SetContent(Activity a, bool expanded, double w, double h)
        {
            // Dieselbe Seite nur neu aufgebaut (z. B. jemand schaltet sich stumm)? Dann ohne Überblenden
            // tauschen – sonst blitzt die Island kurz schwarz auf.
            bool sameView = a != null && a == currentAct && expanded == contentWasExpanded && slideDir == 0 && currentContent != null;
            // mitten im Wischen: andere Seite/Hinweis → Geste beenden; dieselbe Seite neu aufgebaut → Geste mit der Position weiterführen
            bool keepDrag = pageDrag && sameView;
            double dragX = keepDrag ? (currentContent?.RenderTransform as TranslateTransform)?.X ?? 0 : 0;
            if (!keepDrag && slideDir == 0) AbortPageGesture();
            currentAct = a;
            FrameworkElement el = null;
            if (a != null)
            {
                try { if (expanded) Ui.TextBoost = PageFontFor(a); el = expanded ? a.BuildExpanded() : a.BuildCompact(); }
                catch (Exception ex) { Program.Log(ex); }
                finally { Ui.TextBoost = 1; }
            }

            var old = currentContent;
            if (old != null && sameView && el != null)
            {
                contentHost.Children.Remove(old);
                old = null;
            }
            // Wischen: die neue Seite gleitet nahtlos herein (genau von dort, wo die Vorschau gerade war),
            // die alte gleitet ganz hinaus – ohne Ausblenden, also nie ein schwarzes Loch dazwischen.
            bool sliding = slideDir != 0 && expanded && old != null && !Ui.ReduceMotion;
            double pageWLocal = Math.Max(1, (contentHost.ActualWidth > 1 ? contentHost.ActualWidth : w) / PageScale);
            var usedPeek = slideDir > 0 ? peekNext : slideDir < 0 ? peekPrev : null;
            double slideStart = usedPeek?.RenderTransform is TranslateTransform ptr ? ptr.X : slideDir * pageWLocal;
            ClearPeeks();
            if (old != null)
            {
                old.IsHitTestVisible = false;
                var gone = old;
                if (sliding)
                {
                    var otr = old.RenderTransform as TranslateTransform;
                    if (otr == null || otr.IsFrozen) { otr = new TranslateTransform(otr?.X ?? 0, 0); old.RenderTransform = otr; }
                    if (FluidSlide)
                    {
                        // alte Seite fliegt mit dem Schwung der Hand hinaus
                        var ot = otr;
                        double from = ot.X;
                        ot.BeginAnimation(TranslateTransform.XProperty, null);
                        ot.X = from;
                        var os = new FluidSpring(from, v => ot.X = v) { Response = 0.45, Damping = 1.0 };
                        os.Settled += () => { contentHost.Children.Remove(gone); CachePage(gone); };
                        os.SetTarget(-slideDir * pageWLocal, SlideV);
                    }
                    else
                    {
                        var oa = new DoubleAnimation(otr.X, -slideDir * pageWLocal, TimeSpan.FromMilliseconds(420)) { EasingFunction = new SpringEase { Damping = 1.0 } };
                        oa.Completed += (s, e) => { contentHost.Children.Remove(gone); CachePage(gone); };
                        otr.BeginAnimation(TranslateTransform.XProperty, oa);
                    }
                }
                else
                {
                    var fo = new DoubleAnimation(0, TimeSpan.FromMilliseconds(110));
                    fo.Completed += (s, e) => { contentHost.Children.Remove(gone); CachePage(gone); };
                    old.BeginAnimation(OpacityProperty, fo);
                }
            }
            currentContent = null;

            if (el != null)
            {
                double ps = expanded ? (a is IntroActivity ? IntroK : a is BigPlayerActivity ? BigK : PageScale) : 1;
                var wrap = new Grid
                {
                    Width = w / ps,
                    Height = h / ps - (expanded ? NotchPagePad : 0),
                    LayoutTransform = expanded && Math.Abs(ps - 1) > 0.001 ? new ScaleTransform(ps, ps) : null,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    // Notch: Seite unten anlegen, der Platz oben bleibt unter dem Bildschirmrand frei
                    VerticalAlignment = expanded && NotchPagePad > 0 ? VerticalAlignment.Bottom : VerticalAlignment.Center,
                    Opacity = 0
                };
                if (expanded && a != null && !IsStage(a))
                {
                    // Inhalt in die einheitliche Seitengröße einpassen: Seiten oben, kleine Aktivitäten mittig,
                    // zu lange Listen scrollen (Mausrad)
                    var nat = a.ExpandedSize;
                    bool pageLike = a == dashboard || IsPanel(a) || a is MediaActivity || a is SpotifyActivity || a is DiscordVoiceActivity || a is TeamsActivity;
                    // Height zählt ohne Rand – sonst ragte z. B. die Kachelreihe der Startseite unten aus der Island
                    // Seiten bekommen den Platz unter den Seitensymbolen (unten keine Punkte mehr)
                    double room = PageH - NavTop;
                    el.Height = Math.Max(0, Math.Min(nat.Height, room) - el.Margin.Top - el.Margin.Bottom);
                    if (nat.Height > PageNat + 0.5)
                    {
                        el = new ScrollViewer
                        {
                            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                            Content = el
                        };
                    }
                    else
                    {
                        el.VerticalAlignment = pageLike ? VerticalAlignment.Top : VerticalAlignment.Center;
                        if (!pageLike)
                        {
                            el.Width = Math.Min(nat.Width, PageW);
                            el.HorizontalAlignment = HorizontalAlignment.Center;
                        }
                    }
                }

                // Kratzbaum: die Spalte bleibt in jeder Seite frei; der Baum selbst liegt in einer festen Ebene
                // darüber (UpdateCatOverlay) – er wird nicht bei jedem Wischen/Neuaufbau neu gebaut.
                bool side = expanded && CatStrip;
                if (side)
                {
                    wrap.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    wrap.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(CatColW) });
                }
                if (expanded)
                {
                    wrap.RowDefinitions.Add(new RowDefinition { Height = new GridLength(NavTop) });
                    wrap.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                    Grid.SetRow(el, 1);
                    foreach (UIElement c in wrap.Children) Grid.SetRowSpan(c, 2);
                    if (IsStage(a)) { Grid.SetRow(el, 0); Grid.SetRowSpan(el, 2); }   // Einführung ohne Seitensymbole
                }
                wrap.Children.Add(el);
                if (expanded && !IsStage(a)) AddPageDots(wrap, side ? 2 : 1);
                contentHost.Children.Add(wrap);

                if (expanded) wrap.Tag = CurrentPageKey();   // für die Vorschau beim nächsten Wischen merken

                // seitlich wischen: neue Seite gleitet herein (sichtbar ab dem ersten Bild, kein Einblenden)
                if (sliding)
                {
                    var tr = new TranslateTransform(slideStart, 0);
                    wrap.RenderTransform = tr;
                    if (FluidSlide)
                    {
                        // Apple: die Feder übernimmt das Tempo der Hand – ein Schnipser gleitet schnell, langsames Ziehen sanft
                        slideIn?.Stop();
                        var ns = slideIn = new FluidSpring(slideStart, v => tr.X = v) { Response = 0.45, Damping = 0.92 };
                        ns.SetTarget(0, SlideV);
                    }
                    else
                        tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(slideStart, 0, TimeSpan.FromMilliseconds(420))
                        {
                            EasingFunction = new SpringEase { Damping = 1.0 }
                        });
                }
                else if (expanded && !contentWasExpanded && !Ui.ReduceMotion)
                {
                    // Apple-Stil: Inhalt wächst beim Aufklappen leicht aus der Island heraus
                    var sc = new ScaleTransform(0.94, 0.94);
                    wrap.RenderTransformOrigin = GrowOrigin;   // Ecken-Notch: aus der Ecke heraus
                    wrap.RenderTransform = sc;
                    var ga = new DoubleAnimation(1, TimeSpan.FromMilliseconds(420))
                    {
                        BeginTime = TimeSpan.FromMilliseconds(old != null ? 80 : 40),
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                    sc.BeginAnimation(ScaleTransform.ScaleXProperty, ga);
                    sc.BeginAnimation(ScaleTransform.ScaleYProperty, ga);
                }
                // Hinweis „schieben“: Inhalt gleitet sanft von links herein (statt zu hüpfen)
                if (!expanded && a != null && a.IsAlert && Ui.AlertMotion == "slide" && !Ui.ReduceMotion && !sameView)
                {
                    // Notch Mitte: Inhalt kommt von oben aus dem Bildschirmrand; Ecke: von der Ecke her; Island: von links
                    string nside = NotchCornerSide;
                    bool down = NotchOn && nside == "center";
                    double from = down ? -18 : nside == "right" ? 26 : -26;
                    var st = new TranslateTransform(down ? 0 : from, down ? from : 0);
                    wrap.RenderTransform = st;
                    st.BeginAnimation(down ? TranslateTransform.YProperty : TranslateTransform.XProperty, new DoubleAnimation(from, 0, TimeSpan.FromMilliseconds(440))
                    {
                        BeginTime = TimeSpan.FromMilliseconds(60),
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    });
                }
                if (keepDrag)
                {
                    wrap.RenderTransform = new TranslateTransform(dragX, 0);
                    Dispatcher.BeginInvoke(new Action(() => { if (pageDrag) { ShowPeeks(); MovePeeks(dragX); } }), DispatcherPriority.Loaded);
                }
                if (sameView || sliding) wrap.Opacity = 1;
                else wrap.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(240))
                {
                    BeginTime = TimeSpan.FromMilliseconds(old != null ? 110 : 60)
                });
                currentContent = wrap;
            }
            UpdateCatOverlay(expanded && CatStrip && el != null, w, h, !contentWasExpanded);
            contentWasExpanded = expanded && el != null;
        }

        // ---- feste Kratzbaum-Ebene über den Seiten der großen Island ----
        Grid catOverlay;
        string catOverlaySig;
        DateTime stripHiddenAt = DateTime.MinValue;

        void UpdateCatOverlay(bool want, double w, double h, bool growIn)
        {
            double ps = PageScale;
            if (want && catOverlay != null && catOverlaySig != CatsSignature()) RemoveCatOverlay(false);
            if (!want) { RemoveCatOverlay(true); return; }
            if (catOverlay == null)
            {
                catOverlay = new Grid
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Panel.SetZIndex(catOverlay, 10);   // über neuen Seiten (die werden hinten angehängt)
                catOverlay.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                catOverlay.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(CatColW) });
                catOverlay.RowDefinitions.Add(new RowDefinition { Height = new GridLength(NavTop) });
                catOverlay.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                var col = BuildCatStrip();
                Grid.SetColumn(col, 1);
                Grid.SetRowSpan(col, 2);
                catOverlay.Children.Add(col);
                catOverlaySig = CatsSignature();
                contentHost.Children.Add(catOverlay);
                if (!Ui.ReduceMotion)
                {
                    catOverlay.Opacity = 0;
                    catOverlay.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(240)) { BeginTime = TimeSpan.FromMilliseconds(60) });
                    if (growIn)
                    {
                        var sc = new ScaleTransform(0.94, 0.94);
                        catOverlay.RenderTransformOrigin = GrowOrigin;
                        catOverlay.RenderTransform = sc;
                        var ga = new DoubleAnimation(1, TimeSpan.FromMilliseconds(420)) { BeginTime = TimeSpan.FromMilliseconds(40), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                        sc.BeginAnimation(ScaleTransform.ScaleXProperty, ga);
                        sc.BeginAnimation(ScaleTransform.ScaleYProperty, ga);
                    }
                }
            }
            // Größe wie die Seite (Größe/Breite der großen Island kann sich ändern)
            catOverlay.Width = w / ps;
            catOverlay.Height = h / ps;
            catOverlay.LayoutTransform = ps < 0.999 ? new ScaleTransform(ps, ps) : null;
        }

        void RemoveCatOverlay(bool fade)
        {
            if (catOverlay == null) return;
            var gone = catOverlay;
            catOverlay = null;
            if (stripCats.Count > 0) stripHiddenAt = DateTime.Now;
            stripCats.Clear();
            gone.IsHitTestVisible = false;
            if (!fade || Ui.ReduceMotion) { contentHost.Children.Remove(gone); return; }
            var fo = new DoubleAnimation(0, TimeSpan.FromMilliseconds(110));
            fo.Completed += (s, e) => contentHost.Children.Remove(gone);
            gone.BeginAnimation(OpacityProperty, fo);
        }
        bool contentWasExpanded;
        bool alertShownBefore;

        /// <summary>smooth = ohne Federn (Hinweise „schieben“ sanft statt zu hüpfen).</summary>
        void AnimateSize(double w, double h, bool smooth = false)
        {
            if (Math.Abs(w - targetW) < 0.5 && Math.Abs(h - targetH) < 0.5) return;
            targetW = w;
            targetH = h;
            // Normaler Modus (Island, Standard-Design): echte Feder – lässt sich mitten in der Bewegung
            // umlenken und nimmt den Schwung mit (schnell drüber und weg ruckelt nicht mehr)
            if (FluidSize)
            {
                SpringSize(w, h, smooth);
                return;
            }
            sizeW?.Stop(); sizeH?.Stop();
            // Clean: nie federn – weich abbremsen (Quint), etwas ruhiger als „Schieben“
            if (Ui.Clean) smooth = true;
            var d = TimeSpan.FromMilliseconds(Ui.Clean ? 460 : smooth ? 420 : 580);
            IEasingFunction sm = Ui.Clean ? new QuinticEase { EasingMode = EasingMode.EaseOut } : new CubicEase { EasingMode = EasingMode.EaseOut };
            // Notch: wie eine echte Notch erst breiter, dann nach unten aus dem Rand heraus – beim Schrumpfen
            // umgekehrt erst nach oben in den Rand zurück, dann schmaler (Island: beides gleichzeitig)
            TimeSpan wDelay = TimeSpan.Zero, hDelay = TimeSpan.Zero;
            if (NotchOn && !Ui.ReduceMotion)
            {
                bool taller = h > pill.ActualHeight + 0.5, shorter = h < pill.ActualHeight - 0.5;
                if (taller) hDelay = TimeSpan.FromMilliseconds(70);
                else if (shorter) wDelay = TimeSpan.FromMilliseconds(90);
            }
            pill.BeginAnimation(WidthProperty, new DoubleAnimation(w, d) { BeginTime = wDelay, EasingFunction = smooth ? sm : EaseFor(pill.ActualWidth, w) });
            pill.BeginAnimation(HeightProperty, new DoubleAnimation(h, d) { BeginTime = hDelay, EasingFunction = smooth ? sm : EaseFor(pill.ActualHeight, h) });
        }

        FluidSpring sizeW, sizeH;
        /// <summary>Island-Größe per echter Feder? Nur im normalen Modus und nicht als Notch (die hat ihre eigene Abfolge).</summary>
        bool FluidSize => FluidSpring.On && !NotchOn;

        /// <summary>Größe per Feder: übernimmt die aktuelle Größe samt Tempo, auch mitten aus einer alten Animation.</summary>
        void SpringSize(double w, double h, bool smooth)
        {
            if (sizeW == null)
            {
                sizeW = new FluidSpring(pill.ActualWidth, v => pill.Width = Math.Max(1, v));
                sizeH = new FluidSpring(pill.ActualHeight, v => pill.Height = Math.Max(1, v));
            }
            foreach (var (s, prop, cur) in new[] { (sizeW, WidthProperty, pill.ActualWidth), (sizeH, HeightProperty, pill.ActualHeight) })
            {
                if (!s.Running)
                {
                    // lief noch eine alte Animation (z. B. aus Clean): genau dort weitermachen
                    s.Value = cur > 0 ? cur : s.Target;
                    s.Velocity = 0;
                    pill.SetValue(prop, s.Value);
                    pill.BeginAnimation(prop, null);
                }
            }
            // wie bisher: beim starken Schrumpfen nicht unter null schwingen, „smooth“ ohne Nachfedern
            sizeW.Damping = smooth || (sizeW.Value - w) * 0.08 >= w - 1 ? 1.0 : 0.78;
            sizeH.Damping = smooth || (sizeH.Value - h) * 0.08 >= h - 1 ? 1.0 : 0.78;
            sizeW.Response = sizeH.Response = smooth ? 0.38 : 0.42;
            sizeW.SetTarget(w);
            sizeH.SetTarget(h);
        }

        // Feder-Animation, außer sie würde beim Schrumpfen unter 0 schwingen
        static IEasingFunction EaseFor(double from, double to) =>
            (from - to) * 0.08 >= to - 1
                ? (IEasingFunction)new CubicEase { EasingMode = EasingMode.EaseOut }
                : new SpringEase();

        bool bubbleWide;

        /// <summary>Kreis beim Drüberfahren breit machen (z. B. Claude: was gerade passiert + Dauer).</summary>
        void SetBubbleWide(bool wide)
        {
            if (wide && (bubbleAct == null || bubbleAct.BubbleHoverWidth <= 0 || !bubbleShown)) wide = false;
            if (wide == bubbleWide) return;
            bubbleWide = wide;
            FrameworkElement m = null;
            try { m = wide ? bubbleAct.BuildBubbleHover() : bubbleAct?.BuildMinimal(); } catch (Exception ex) { Program.Log(ex); }
            bubbleContent.Children.Clear();
            if (m != null)
            {
                m.HorizontalAlignment = wide ? HorizontalAlignment.Left : HorizontalAlignment.Center;
                m.VerticalAlignment = VerticalAlignment.Center;
                bubbleContent.Children.Add(m);
            }
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            bubble.BeginAnimation(WidthProperty, new DoubleAnimation(wide ? bubbleAct.BubbleHoverWidth : 36, TimeSpan.FromMilliseconds(300)) { EasingFunction = ease });
            SyncSpacerFor(450);
            // breiter Kreis: Reihe neu vermessen und rechtzeitig vom Bildschirmrand wegrücken
            rowWidth = ComputeRowWidth(targetW, bubbleAct != null);
            UpdateNudge(true);
        }

        double ComputeRowWidth(double pillW, bool hasBubble)
        {
            double circle = hasBubble ? (bubbleWide && bubbleAct != null ? bubbleAct.BubbleHoverWidth : 36) + 8 : 0;
            return pillW + (Settings.IslandFixedCenter ? 2 * circle : circle) + 30 + 2 * (catsSpacer?.Width ?? 0);
        }

        // ---- Platzhalter links nur während Kreis-Animationen jedes Bild nachführen ----
        DateTime spacerSyncUntil;
        bool spacerHooked;

        void SyncSpacerFor(int ms)
        {
            var until = DateTime.Now.AddMilliseconds(ms);
            if (until > spacerSyncUntil) spacerSyncUntil = until;
            UpdateBubbleSpacer();
            if (spacerHooked) return;
            spacerHooked = true;
            CompositionTarget.Rendering += SpacerFrame;
        }

        void SpacerFrame(object sender, EventArgs e)
        {
            UpdateBubbleSpacer();
            if (DateTime.Now <= spacerSyncUntil) return;
            CompositionTarget.Rendering -= SpacerFrame;
            spacerHooked = false;
        }

        bool bubbleMerged;   // Kreis steckt gerade in der Island (nach „Claude ist fertig“)
        System.Windows.Shapes.Path bubbleEarL, bubbleEarR;
        readonly TranslateTransform bubbleDrop = new TranslateTransform();   // Notch: Kreis fährt aus dem Bildschirmrand heraus bzw. hinein

        /// <summary>Kleine Notch neben der großen: unten rund, oben gerade, bei „Geschwungen“ mit Ohren links und rechts.</summary>
        void UpdateBubbleNotch()
        {
            if (bubble == null || bubbleEarL == null) return;
            bool ears = NotchOn && Settings.NotchShape != "straight";
            bubbleEarL.Visibility = bubbleEarR.Visibility = ears ? Visibility.Visible : Visibility.Collapsed;
            if (!ears) return;
            const double e = 7;
            bubbleEarL.Data = Geometry.Parse("M0,0 L7,0 L7,7 A7,7 0 0 0 0,0 Z");
            bubbleEarR.Data = Geometry.Parse("M0,0 L7,0 A7,7 0 0 0 0,7 Z");
            bubbleEarL.Width = bubbleEarL.Height = bubbleEarR.Width = bubbleEarR.Height = e;
            bubbleEarL.Margin = new Thickness(-e + 0.5, 0, 0, 0);
            bubbleEarR.Margin = new Thickness(0, 0, -e + 0.5, 0);
        }

        /// <summary>Notch: Kreis kommt oben aus dem Bildschirmrand heraus (gleich in voller Breite) bzw. fährt wieder hinein.</summary>
        void DropBubble(bool show)
        {
            var d = TimeSpan.FromMilliseconds(show ? 460 : 300);
            bubbleContent.BeginAnimation(OpacityProperty, null);
            bubbleContent.Opacity = 1;
            if (show)
            {
                bubble.BeginAnimation(WidthProperty, new DoubleAnimation(36, 36, TimeSpan.Zero));
                bubble.BeginAnimation(MarginProperty, new ThicknessAnimation(new Thickness(8, 0, 0, 0), new Thickness(8, 0, 0, 0), TimeSpan.Zero));
                bubble.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 1, TimeSpan.Zero));
                bubbleDrop.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-44, 0, d) { EasingFunction = new SpringEase { Damping = 0.7 } });
                return;
            }
            // erst hineinfahren, dann Platz freigeben
            var up = new DoubleAnimation(0, -44, d) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
            up.Completed += (s, e) =>
            {
                if (bubbleShown) return;   // inzwischen wieder gezeigt
                var z = TimeSpan.FromMilliseconds(220);
                bubble.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.Zero));
                bubble.BeginAnimation(WidthProperty, new DoubleAnimation(0, z) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                bubble.BeginAnimation(MarginProperty, new ThicknessAnimation(new Thickness(0), z) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                bubbleDrop.BeginAnimation(TranslateTransform.YProperty, null);
                bubbleDrop.Y = 0;
            };
            bubbleDrop.BeginAnimation(TranslateTransform.YProperty, up);
        }

        void ShowBubble(bool show, bool merge = false)
        {
            if (show == bubbleShown) return;
            bubbleShown = show;
            SyncSpacerFor(900);   // Ein-/Ausblenden, Einfließen (bis 590 ms) und Herausfedern (620 ms)
            bubbleWide = false;
            if (!show && merge && !Ui.ReduceMotion) { MergeBubble(); return; }
            if (show && bubbleMerged && !Ui.ReduceMotion) { EmergeBubble(); return; }
            bubbleMerged = false;
            if (NotchOn && !Ui.ReduceMotion) { DropBubble(show); return; }
            bubbleDrop.BeginAnimation(TranslateTransform.YProperty, null);
            bubbleDrop.Y = 0;
            bubbleContent.BeginAnimation(OpacityProperty, null);
            bubbleContent.Opacity = 1;
            var d = TimeSpan.FromMilliseconds(400);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            bubble.BeginAnimation(WidthProperty, new DoubleAnimation(show ? 36 : 0, d) { EasingFunction = ease });
            bubble.BeginAnimation(OpacityProperty, new DoubleAnimation(show ? 1 : 0, d));
            bubble.BeginAnimation(MarginProperty, new ThicknessAnimation(new Thickness(show ? 8 : 0, 0, 0, 0), d) { EasingFunction = ease });
        }

        /// <summary>Kreis gleitet hinter die Pille und verschmilzt mit ihr (wie ein Tropfen, der aufgesogen wird).
        /// Schwarz auf Schwarz: sobald der Kreis die runde Kante erreicht, wirkt beides wie eine Form.</summary>
        void MergeBubble()
        {
            bubbleMerged = true;
            // eine einzige Bewegung, zeitgleich mit dem Wachsen der Island (420 ms) – kein Warten, kein Stocken.
            // War die Island oben versteckt, kurz versetzt, damit man das Hineingleiten noch sieht.
            mergeStartMs = tucked ? 150 : 0;
            mergeAnimating = true;
            var start = TimeSpan.FromMilliseconds(mergeStartMs);
            var slide = TimeSpan.FromMilliseconds(440);
            var end = slide + TimeSpan.FromMilliseconds(1);
            var ease = new CubicEase { EasingMode = EasingMode.EaseInOut };

            var m = new ThicknessAnimationUsingKeyFrames { BeginTime = start };
            m.KeyFrames.Add(new DiscreteThicknessKeyFrame(new Thickness(8, 0, 0, 0), KeyTime.FromTimeSpan(TimeSpan.Zero)));
            m.KeyFrames.Add(new EasingThicknessKeyFrame(new Thickness(-36, 0, 0, 0), KeyTime.FromTimeSpan(slide), ease));
            m.KeyFrames.Add(new DiscreteThicknessKeyFrame(new Thickness(0), KeyTime.FromTimeSpan(end)));

            var w = new DoubleAnimationUsingKeyFrames { BeginTime = start };
            w.KeyFrames.Add(new DiscreteDoubleKeyFrame(36, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            w.KeyFrames.Add(new EasingDoubleKeyFrame(36, KeyTime.FromTimeSpan(slide)));
            w.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(end)));

            var o = new DoubleAnimationUsingKeyFrames { BeginTime = start };
            o.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            o.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(end)));

            bubble.BeginAnimation(MarginProperty, m);
            bubble.BeginAnimation(WidthProperty, w);
            bubble.BeginAnimation(OpacityProperty, o);
            // das Häkchen übernimmt eine eigene Ebene über der Island (UpdateDoneCheck) und gleitet in die rechte Ecke
            var hide = new DoubleAnimationUsingKeyFrames();
            hide.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(start)));
            bubbleContent.BeginAnimation(OpacityProperty, hide);
        }

        /// <summary>Gegenstück: der Kreis löst sich wieder aus der Island und federt an seinen Platz.</summary>
        void EmergeBubble()
        {
            bubbleMerged = false;
            emergedAt = DateTime.Now;
            var d = TimeSpan.FromMilliseconds(620);
            bubble.BeginAnimation(WidthProperty, new DoubleAnimation(36, 36, TimeSpan.Zero));
            bubble.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 1, TimeSpan.Zero));
            bubble.BeginAnimation(MarginProperty, new ThicknessAnimation(new Thickness(-36, 0, 0, 0), new Thickness(8, 0, 0, 0), d)
                { EasingFunction = new SpringEase { Damping = 0.62 } });
            if (doneCheck != null)
            {
                // das schwebende Häkchen fliegt mit zurück und gibt sich am Ende an den Kreis zurück
                bubbleContent.BeginAnimation(OpacityProperty, null);
                bubbleContent.Opacity = 0;
            }
            else bubbleContent.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)) { BeginTime = TimeSpan.FromMilliseconds(200) });
        }

        // ---------------------------------------------------------------
        //  Das ✓ aus dem Claude-Kreis: eigene Ebene über der Pille (nicht abgeschnitten),
        //  gleitet beim Einfließen genau mit dem Kreis in die rechte Ecke und beim Herauslösen wieder zurück.
        //  Lage: Mitte = rechter Pillenrand − 18 + X; der Kreis liegt bei Rand + Abstand + 18 → X = Abstand + 36.
        // ---------------------------------------------------------------
        FrameworkElement doneCheck;
        Grid doneHost;
        bool mergeAnimating;   // MergeBubble lief in diesem Relayout → ✓ gleitet mit dem Kreis
        TranslateTransform doneCheckShift;
        int mergeStartMs;
        DateTime emergedAt = DateTime.MinValue;

        static FrameworkElement BuildDoneCheck()
        {
            var c = ClaudeActivity.DoneColor();
            // nur das Häkchen, ohne Ring – sieht neben dem Symbol links einheitlicher aus
            var g = new Grid { Width = 36, Height = 36, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            g.Children.Add(new TextBlock
            {
                Text = "✓", FontFamily = Ui.TextFont, FontWeight = FontWeights.Bold, FontSize = 17, Foreground = Ui.Br(c),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, -1, 0, 0)
            });
            return g;
        }

        /// <summary>
        /// Endlage des Häkchens: so nah am rechten Rand wie das Symbol links am linken Rand (gleicher Abstand).
        /// X = 0 hieße Mitte 18 px vor dem Rand; das Häkchen ist ~12 px breit.
        /// </summary>
        static double DoneCheckEndX => Math.Max(0, 12 - (AlertLook.SpotPadLeft + 1)) - 8;   // etwas Luft zum Rand, wirkt sonst gedrängt

        void UpdateDoneCheck(bool want)
        {
            if (pillStackRef == null) return;
            if (want && doneCheck == null)
            {
                doneCheck = BuildDoneCheck();
                doneCheckShift = new TranslateTransform();
                var sc = new ScaleTransform(1, 1);
                doneCheck.RenderTransformOrigin = new Point(0.5, 0.5);
                doneCheck.RenderTransform = new TransformGroup { Children = { sc, doneCheckShift } };
                // Hülle so groß wie die Pille, mit deren Verschiebung/Skalierung (Hover, Wischen, Tropfen) – das ✓ bewegt sich mit
                doneHost = new Grid
                {
                    IsHitTestVisible = false,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    RenderTransformOrigin = new Point(0.5, 0),
                    RenderTransform = pill.RenderTransform
                };
                doneHost.SetBinding(WidthProperty, new System.Windows.Data.Binding("Width") { Source = pill });
                doneHost.SetBinding(HeightProperty, new System.Windows.Data.Binding("Height") { Source = pill });
                doneHost.Children.Add(doneCheck);
                pillStackRef.Children.Add(doneHost);
                bool glide = mergeAnimating;   // nur wenn der Kreis gerade wirklich einfließt
                mergeAnimating = false;
                if (Ui.ReduceMotion) { doneCheckShift.X = DoneCheckEndX; return; }
                if (glide)
                {
                    // gleiche Bahn und gleiche Kurve wie der Kreis in MergeBubble
                    var start = TimeSpan.FromMilliseconds(mergeStartMs);
                    var a = new DoubleAnimationUsingKeyFrames();
                    a.KeyFrames.Add(new DiscreteDoubleKeyFrame(44, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                    a.KeyFrames.Add(new DiscreteDoubleKeyFrame(44, KeyTime.FromTimeSpan(start)));
                    a.KeyFrames.Add(new EasingDoubleKeyFrame(DoneCheckEndX, KeyTime.FromTimeSpan(start + TimeSpan.FromMilliseconds(440)),
                        new CubicEase { EasingMode = EasingMode.EaseInOut }));
                    doneCheckShift.BeginAnimation(TranslateTransform.XProperty, a);
                }
                else
                {
                    // kein Kreis zu sehen: das Häkchen springt direkt in der Ecke auf
                    doneCheckShift.X = DoneCheckEndX;
                    doneCheck.Opacity = 0;
                    doneCheck.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { BeginTime = TimeSpan.FromMilliseconds(260) });
                    var pop = new DoubleAnimation(0.4, 1, TimeSpan.FromMilliseconds(560)) { BeginTime = TimeSpan.FromMilliseconds(260), EasingFunction = new SpringEase { Damping = 0.55 } };
                    sc.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
                    sc.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
                }
            }
            else if (!want && doneCheck != null)
            {
                var el = doneCheck;
                var host = doneHost;
                var sh = doneCheckShift;
                doneCheck = null;
                doneHost = null;
                doneCheckShift = null;
                void Remove() => pillStackRef.Children.Remove(host);
                if (Ui.ReduceMotion) { Remove(); bubbleContent.BeginAnimation(OpacityProperty, null); bubbleContent.Opacity = 1; return; }
                if ((DateTime.Now - emergedAt).TotalMilliseconds < 150)
                {
                    // fliegt mit dem Kreis zurück (gleiche Feder wie EmergeBubble) und steckt danach wieder im Kreis
                    var back = new DoubleAnimation(sh.X, 44, TimeSpan.FromMilliseconds(620)) { EasingFunction = new SpringEase { Damping = 0.62 } };
                    back.Completed += (s, e) =>
                    {
                        Remove();
                        bubbleContent.BeginAnimation(OpacityProperty, null);
                        bubbleContent.Opacity = 1;
                    };
                    sh.BeginAnimation(TranslateTransform.XProperty, back);
                }
                else
                {
                    var f = new DoubleAnimation(0, TimeSpan.FromMilliseconds(200));
                    f.Completed += (s, e) => Remove();
                    el.BeginAnimation(OpacityProperty, f);
                    // war der Kreis-Inhalt fürs Häkchen versteckt, wieder einblenden (sonst bliebe ein leerer Kreis)
                    if (bubbleContent.Opacity < 0.99) bubbleContent.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(200)));
                }
            }
        }

        void UpdateHoverScale()
        {
            bool on = hovering && expandedAct == null;
            double s = on ? 1.04 : 1.0;
            var a = new DoubleAnimation(s, TimeSpan.FromMilliseconds(250)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            // Notch: schaut ein Stück weiter aus dem Rand heraus (mehr nach unten als in die Breite)
            var ay = NotchOn ? new DoubleAnimation(on ? 1.08 : 1.0, TimeSpan.FromMilliseconds(250)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } } : a;
            var ax = NotchOn ? new DoubleAnimation(on ? 1.025 : 1.0, TimeSpan.FromMilliseconds(250)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } } : a;
            pillScale.BeginAnimation(ScaleTransform.ScaleXProperty, ax);
            pillScale.BeginAnimation(ScaleTransform.ScaleYProperty, ay);
        }

        /// <summary>Woher Inhalte beim Aufklappen wachsen: oben Mitte, in der Ecken-Notch aus der Ecke.</summary>
        Point GrowOrigin => NotchCornerSide == "left" ? new Point(0, 0) : NotchCornerSide == "right" ? new Point(1, 0) : new Point(0.5, 0);

        /// <summary>Ecken-Notch: beim Wischen dehnt sich die Notch nach innen (Verschieben würde sie vom Bildschirmrand lösen).</summary>
        readonly ScaleTransform pillStretch = new ScaleTransform(1, 1);

        void SpringBack()
        {
            pillShift.BeginAnimation(TranslateTransform.XProperty,
                new DoubleAnimation(0, TimeSpan.FromMilliseconds(450)) { EasingFunction = new SpringEase() });
            pillStretch.BeginAnimation(ScaleTransform.ScaleXProperty,
                new DoubleAnimation(1, TimeSpan.FromMilliseconds(450)) { EasingFunction = new SpringEase() });
        }

        // =================================================================
        //  Gesten: Tippen · Gedrückt halten · Wischen
        // =================================================================
        void Pill_Down(object sender, MouseButtonEventArgs e)
        {
            mouseDown = true;
            longPressed = false;
            swiped = false;
            downPos = e.GetPosition(this);
            holdTimer.Stop();
            holdTimer.Start();
            pill.CaptureMouse();
            e.Handled = true;
        }

        void Pill_Move(object sender, MouseEventArgs e)
        {
            if (rightDown)
            {
                var c = CursorDip();
                double mx = c.X - dragStartCursor.X, my = c.Y - dragStartCursor.Y;
                if (!dragging && (Math.Abs(mx) > 6 || Math.Abs(my) > 6))
                {
                    dragging = true;
                    if (expandedAct != null) Collapse();
                }
                if (dragging) DragTo();
                return;
            }
            if (!mouseDown || swiped) return;
            var mp = e.GetPosition(this);
            double dx = mp.X - downPos.X;
            if (PullMove(mp, dx)) return;
            if (Math.Abs(dx) > 6) holdTimer.Stop();
            pillShift.BeginAnimation(TranslateTransform.XProperty, null);
            if (CornerOn)
            {
                // Ecke: gummiartig nach innen dehnen statt verschieben – bleibt bündig am Rand
                pillStretch.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                pillStretch.ScaleX = 1 + Math.Min(0.1, Math.Abs(dx) * 0.0014);
                pillShift.X = 0;
            }
            else pillShift.X = Math.Max(-40, Math.Min(40, dx * 0.35));
            if (Math.Abs(dx) > 70)
            {
                swiped = true;
                OnSwipe(dx < 0 ? -1 : 1);
                SpringBack();
            }
        }

        void Pill_Up(object sender, MouseButtonEventArgs e)
        {
            if (!mouseDown) return;
            mouseDown = false;
            holdTimer.Stop();
            var p = e.GetPosition(this);
            // erst entscheiden, dann loslassen (sonst federt LostMouseCapture die Dehnung schon zurück)
            if (pulling) { PullEnd(p); pill.ReleaseMouseCapture(); e.Handled = true; return; }
            pill.ReleaseMouseCapture();
            bool moved = Math.Abs(p.X - downPos.X) > 8 || Math.Abs(p.Y - downPos.Y) > 8;
            SpringBack();
            if (!longPressed && !swiped && !moved) OnTap();
            e.Handled = true;
        }

        // ---------- Herunterziehen zum Öffnen (Apple: Gummiband, vorausschauende Schwelle) ----------
        bool pulling;
        double pullBaseW, pullBaseH;
        readonly List<(long t, double y)> pullSamples = new List<(long, double)>();
        const double PullMax = 110;       // höchstens so weit gibt die Island nach (DIP)
        const double PullOpenAt = 0.85;   // ab 85 % der vorausberechneten Strecke geht sie auf

        /// <summary>Kleine Island nach unten ziehen: sie dehnt sich zäh mit (hyperbolisch), statt sich zu verschieben.</summary>
        bool PullMove(Point mp, double dx)
        {
            if (!FluidSize || expandedAct != null || CornerOn) return false;
            double dy = mp.Y - downPos.Y;
            if (!pulling)
            {
                if (dy < 10 || dy < Math.Abs(dx) * 1.3) return false;
                pulling = true;
                holdTimer.Stop();
                pillShift.BeginAnimation(TranslateTransform.XProperty, null);
                pillShift.X = 0;
                pullBaseW = targetW > 0 ? targetW : pill.ActualWidth;
                pullBaseH = targetH > 0 ? targetH : pill.ActualHeight;
                pullSamples.Clear();
                if (sizeW == null) SpringSize(pullBaseW, pullBaseH, true);
            }
            pullSamples.Add((Environment.TickCount64, dy));
            if (pullSamples.Count > 8) pullSamples.RemoveAt(0);
            double y = FluidSpring.Rubber(Math.Max(0, dy), PullMax);
            sizeW.Jump(pullBaseW + y * 0.55);
            sizeH.Jump(pullBaseH + y * 0.2);
            return true;
        }

        /// <summary>Loslassen: wohin wollte die Hand? (Position 0,3 s voraus) – weit genug: öffnen, sonst zurückfedern.</summary>
        void PullEnd(Point p)
        {
            pulling = false;
            double dy = Math.Max(0, p.Y - downPos.Y);
            double v = 0;
            if (pullSamples.Count >= 2)
            {
                var last = pullSamples[^1];
                var first = pullSamples.FirstOrDefault(x => last.t - x.t <= 90);
                if (first.t == 0) first = pullSamples[0];
                v = (last.y - first.y) / Math.Max(8, last.t - first.t) * 1000;
            }
            double projected = dy + Math.Max(0, v) * 0.3;
            if (projected >= PullMax * PullOpenAt)
            {
                // Größe läuft aus der Dehnung weiter zur großen Island (Feder behält den Schwung)
                sizeH.Velocity = Math.Max(0, v) * 0.2;
                targetW = targetH = 0;   // AnimateSize nicht wegen „gleiches Ziel“ überspringen
                OnTap();
            }
            else
            {
                double back = v < 0 ? v * 0.2 : 0;
                sizeW.SetTarget(pullBaseW, back * 2.7);
                sizeH.SetTarget(pullBaseH, back);
            }
        }

        /// <summary>
        /// Antippen: kleine Island → entfalten. Entfaltet → nochmal tippen öffnet die Übersicht
        /// mit allen Funktionen. Übersicht → nochmal tippen schließt.
        /// </summary>
        void OnTap()
        {
            if (expandedAct is BigPlayerActivity) return;   // großer Player: nur seine Knöpfe zählen
            if (expandedAct is IntroActivity intro) { intro.Next(); return; }   // Einführung: Antippen = weiter
            if (expandedAct != null)
            {
                if (expandedAct != dashboard) Expand(dashboard);
                else Collapse();
                return;
            }
            var a = currentAct;
            if ((a == null || a == clock) && ReviveRecentClaude()) return;   // Claude-Meldung gerade weg → zurückholen
            if (a == null || a == clock) { ExpandStart(); return; }   // Profil-Startseite (Werkzeuge.cs)
            if (a.IsAlert)
            {
                try { a.OnTap(); } catch (Exception ex) { Program.Log(ex); }
                a.Finished = true;
                Relayout();
                return;
            }
            if (a.CanExpand) { Expand(a); return; }
            try { a.OnTap(); } catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Gedrückt halten: immer direkt zur Übersicht mit allen Funktionen.</summary>
        void OnLongPress()
        {
            if (expandedAct == dashboard) return;
            Expand(dashboard);
        }

        void OnSwipe(int dir)
        {
            if (expandedAct is BigPlayerActivity) return;   // im großen Player wird nicht zur nächsten Seite gewischt
            if (expandedAct != null) { SwipePage(dir < 0 ? 1 : -1); return; }
            if (dir < 0)
            {
                // nach links: Aktivität ausblenden
                var a = currentAct;
                if (a == null || a == clock) return;
                if (a.IsAlert) a.Finished = true;
                else
                {
                    hidden.Add(a.Id);
                    hiddenStack.Push(a.Id);
                    if (pinnedId == a.Id) pinnedId = null;
                }
            }
            else
            {
                // nach rechts: zuletzt ausgeblendete zurückholen
                while (hiddenStack.Count > 0)
                {
                    var id = hiddenStack.Pop();
                    if (hidden.Remove(id)) { pinnedId = id; break; }
                }
            }
            Relayout();
        }

        /// <summary>Panels (Kurzbefehle, Downloads, Ton, Hilfe) verschwinden, sobald man sie verlässt.</summary>
        static bool IsPanel(Activity a) => a is ShortcutsActivity || a is DownloadsActivity || a is SoundActivity
                                            || a is ClipboardActivity || a is AppSwitcherActivity || a is BrightnessActivity
                                            || a is SpotifyListActivity || a is AirPodsActivity || a is BluetoothActivity || a is HeadphonesActivity || a is AiActivity || a is CalendarActivity || a is WeatherActivity || a is TodoActivity || a is NoteActivity || a is ShelfActivity || a is WorldClockActivity || a is BatteryActivity || a is OfficeActivity || a is GitHubActivity || a is SystemActivity || a is WidgetPageActivity || a is TimerPickerActivity || a is IToolPage || a is BigPlayerActivity || a?.Id == "help";

        void Expand(Activity a)
        {
            if (a != expandedAct) EndTyping(true);
            if (expandedAct != null && expandedAct != a && IsPanel(expandedAct)) expandedAct.Finished = true;
            expandedAct = a;
            expandedSince = DateTime.Now;
            collapseTimer.Stop();
            Relayout();
            UpdateHoverScale();
        }

        /// <summary>Große Ansicht schließen, weil ein Hinweis kommt – mit demselben Aufräumen wie Collapse().</summary>
        void DropExpanded()
        {
            EndTyping(true);
            if (expandedAct != null && expandedAct != dashboard && IsPanel(expandedAct)) expandedAct.Finished = true;
            expandedAct = null;
            Dispatcher.BeginInvoke(new Action(UpdateHoverScale));
        }

        /// <summary>Wischgeste abbrechen (Inhalt wechselt mitten im Ziehen) – der Mausklick zählt dann nicht als Tippen.</summary>
        void AbortPageGesture()
        {
            if (!pageDrag && !swipeTracking) return;
            pageDrag = swipeTracking = false;
            swiped = true;
            swipeSamples.Clear();
            pill.ReleaseMouseCapture();
        }

        public void Collapse()
        {
            EndTyping(true);
            if (expandedAct == null) return;
            if (IsPanel(expandedAct)) expandedAct.Finished = true;
            expandedAct = null;
            Relayout();
            UpdateHoverScale();
        }

        // =================================================================
        //  Position (verschieben) + automatisch nach oben wegfahren
        // =================================================================
        // ---- Bildschirm der Island (auch zweiter Monitor) ----
        Native.Monitor monitor;

        /// <summary>WPF-Einheiten pro Bildschirm-Pixel (Windows-Skalierung).</summary>
        /// Fest aus der DPI des Fensters – nicht aus der Breite des Hauptbildschirms. Die stimmt direkt nach dem
        /// Einschalten der Monitore oft noch nicht (alte Auflösung), dann rutschte die Island zur Seite.
        double DipPerPx
        {
            get
            {
                try
                {
                    var src = PresentationSource.FromVisual(this);
                    double m = src?.CompositionTarget?.TransformFromDevice.M11 ?? 0;
                    if (m > 0.2 && m <= 1.01) return m;
                }
                catch { }
                uint dpi = Native.SystemDpi;
                return dpi >= 96 ? 96.0 / dpi : 1;
            }
        }

        Native.Monitor CurrentMonitor()
        {
            if (monitor != null) return monitor;
            var all = Native.Monitors();
            // Während Windows die Bildschirme umbaut, ist die Liste kurz leer – dann nichts festhalten und gleich nochmal fragen
            if (all.Count == 0) return Native.PrimaryMonitor();
            monitor = PickMonitor(all);
            return monitor;
        }

        /// <summary>Der richtige Bildschirm: der gewählte (erst feste Kennung, dann Name), sonst der Hauptbildschirm,
        /// sonst irgendein angeschlossener – die Island landet nie auf einem Bildschirm, den es nicht mehr gibt.</summary>
        Native.Monitor PickMonitor(List<Native.Monitor> all)
        {
            string id = Settings.MonitorId, name = Settings.MonitorName;
            if (!string.IsNullOrEmpty(id) && all.FirstOrDefault(m => m.Id == id) is Native.Monitor byId) return byId;
            // Name nur, wenn kein anderer Bildschirm die Kennung hat (Windows vergibt die Nummern nach dem Abstecken neu)
            if (!string.IsNullOrEmpty(name) && all.FirstOrDefault(m => m.Name == name) is Native.Monitor byName
                && (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(byName.Id))) return byName;
            return all.FirstOrDefault(m => m.Primary) ?? all[0];
        }

        /// <summary>Bildschirm merken, auf dem die Island jetzt sitzt (leer = Hauptbildschirm).</summary>
        void RememberMonitor(Native.Monitor m)
        {
            Settings.MonitorName = m == null || m.Primary ? "" : m.Name;
            Settings.MonitorId = m == null || m.Primary ? "" : m.Id ?? "";
        }

        /// <summary>Fläche des Bildschirms der Island in WPF-Einheiten.</summary>
        Rect MonRect
        {
            get
            {
                var m = CurrentMonitor();
                double k = DipPerPx;
                double w = m.Bounds.Right - m.Bounds.Left, h = m.Bounds.Bottom - m.Bounds.Top;
                if (w <= 0 || h <= 0) return new Rect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
                return new Rect(m.Bounds.Left * k, m.Bounds.Top * k, w * k, h * k);
            }
        }

        /// <summary>Bildschirme an-/abgesteckt oder umgestellt → Island neu platzieren.</summary>
        void OnDisplaysChanged()
        {
            // Beim Aufwachen melden sich die Monitore nacheinander, Windows schiebt Fenster dabei selbst herum –
            // darum gleich und noch ein paar Mal kurz danach neu platzieren.
            Dispatcher.BeginInvoke(new Action(() =>
            {
                foreach (int ms in new[] { 1, 400, 1500, 4000, 9000 })
                {
                    var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
                    t.Tick += (s, e) => { t.Stop(); RePlace(); };
                    t.Start();
                }
                // Hinweis erst, wenn sich die Bildschirme beruhigt haben (beim Aufwachen kommen sie einzeln)
                monitorCheck ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2500) };
                monitorCheck.Tick -= MonitorCheckTick;
                monitorCheck.Tick += MonitorCheckTick;
                monitorCheck.Stop(); monitorCheck.Start();
            }));
        }

        // ---- Bildschirm angeschlossen / getrennt ----
        DispatcherTimer monitorCheck;
        Dictionary<string, Native.Monitor> knownMonitors;
        string monitorBeforeFollow, monitorBeforeFollowId;   // Bildschirmwahl vor dem Mitziehen – kommt zurück, wenn der externe weg ist

        void RememberMonitors() => knownMonitors = Native.Monitors().GroupBy(m => m.Name).ToDictionary(g => g.Key, g => g.First());

        void MonitorCheckTick(object s, EventArgs e)
        {
            monitorCheck.Stop();
            if (knownMonitors == null) { RememberMonitors(); return; }
            var now = Native.Monitors().GroupBy(m => m.Name).ToDictionary(g => g.Key, g => g.First());
            var added = now.Values.Where(m => !knownMonitors.ContainsKey(m.Name)).ToList();
            var removed = knownMonitors.Values.Where(m => !now.ContainsKey(m.Name)).ToList();
            knownMonitors = now;
            if (added.Count == 0 && removed.Count == 0) return;
            if (DateTime.Now - startedAt < TimeSpan.FromSeconds(20)) return;   // nicht beim Start melden

            bool moved = false;
            if (Settings.FollowNewMonitor && added.FirstOrDefault(m => !m.Primary) is Native.Monitor ext)
            {
                if (monitorBeforeFollow == null) { monitorBeforeFollow = Settings.MonitorName ?? ""; monitorBeforeFollowId = Settings.MonitorId ?? ""; }
                Settings.MonitorName = ext.Name;
                Settings.MonitorId = ext.Id ?? "";
                Settings.Save();
                RePlace();
                moved = true;
            }
            else if (monitorBeforeFollow != null && removed.Any(m => m.Name == Settings.MonitorName))
            {
                Settings.MonitorName = monitorBeforeFollow;
                Settings.MonitorId = monitorBeforeFollowId ?? "";
                monitorBeforeFollow = null; monitorBeforeFollowId = null;
                Settings.Save();
                RePlace();
            }

            if (Settings.ShowMonitors)
            {
                if (added.Count > 0) ShowMonitorAlert(true, added[0], now.Count, moved);
                else ShowMonitorAlert(false, removed[0], now.Count, false);
            }
        }

        static string MonitorLabel(Native.Monitor m)
        {
            var digits = new string((m.Name ?? "").Where(char.IsDigit).ToArray());
            string name = digits.Length > 0 ? "Bildschirm " + digits : "Bildschirm";
            int w = m.Bounds.Right - m.Bounds.Left, h = m.Bounds.Bottom - m.Bounds.Top;
            return w > 0 && h > 0 ? $"{name} · {w}×{h}" : name;
        }

        public void ShowMonitorAlert(bool connected, Native.Monitor m = null, int count = 2, bool moved = false)
        {
            string label = m != null ? MonitorLabel(m) : "Bildschirm 2 · 2560×1440";
            var c = connected ? EventColor("monitor", Ui.Blue) : Ui.Gray;
            double sp = IconSpeed("monitor"); var pp = LaptopParts("monitor");
            string title = connected ? "Bildschirm verbunden" : "Bildschirm getrennt";
            string sub = label + (moved ? " · Island ist mitgezogen" : "");
            LaptopAlert("monitor", "monitor", 3.5, c, s => LaptopAnims.Monitor(s, connected, c, sp, pp), title, sub, g =>
            {
                g.Glyph = "";
                g.LeftText = connected ? "Verbunden" : "Getrennt";
                g.RightText = count + (count == 1 ? " Bildschirm" : " Bildschirme");
                g.Banner = true;
                g.Title = title;
                g.Subtitle = sub;
                g.CompactW = 270;
            }, tap: () => { Open("ms-settings:display"); return true; });
        }

        void RePlace()
        {
            if (dragging) return;
            monitor = null;
            MoveTo(Settings.PosX, Settings.PosY, false, true);
            Relayout();
            PushWindowPx();
        }

        /// <summary>Fenster wirklich an die berechnete Stelle schieben. WPF übergeht „Left = derselbe Wert“ – hat Windows das
        /// Fenster beim Abstecken heimlich ins Nichts geschoben, bliebe die Island sonst unsichtbar.</summary>
        void PushWindowPx()
        {
            if (hwnd == IntPtr.Zero || double.IsNaN(Left) || double.IsNaN(Top)) return;
            double k = DipPerPx;
            if (k <= 0) return;
            int x = (int)Math.Round(Left / k), y = (int)Math.Round(Top / k);
            if (Native.WindowRect(hwnd) is Native.RECT wr && Math.Abs(wr.Left - x) <= 2 && Math.Abs(wr.Top - y) <= 2) return;
            Native.MoveWindowPx(hwnd, x, y);
            Native.KeepTopmost(hwnd);
        }

        /// <summary>Liegt das echte Fenster gerade auf einem angeschlossenen Bildschirm – und auf dem richtigen?</summary>
        bool WindowOnRightMonitor()
        {
            if (!(Native.WindowRect(hwnd) is Native.RECT wr)) return true;
            var on = Native.MonitorAtOrNull((wr.Left + wr.Right) / 2, wr.Top + 4);
            if (on == null) return false;   // im Nichts (Bildschirm abgesteckt)
            var all = Native.Monitors();
            if (all.Count == 0) return true;   // Windows baut gerade um – gleich nochmal schauen
            return on.Name == PickMonitor(all).Name;
        }

        /// <summary>Wächter (alle 2 s): steht die Island nicht mehr da, wo sie hingehört (Monitor weg, von Windows verschoben)?</summary>
        void CheckPlacement()
        {
            if (dragging) return;
            if (!WindowOnRightMonitor()) { RePlace(); return; }
            var m = monitor;
            if (m != null && !Native.Monitors().Any(x => x.Name == m.Name && x.Bounds.Left == m.Bounds.Left && x.Bounds.Top == m.Bounds.Top
                                                         && x.Bounds.Right == m.Bounds.Right && x.Bounds.Bottom == m.Bounds.Bottom))
            { RePlace(); return; }
            var r = MonRect;
            var (cx, cy) = Clamp(r, Settings.PosX, Settings.PosY);
            if (NotchOn) cy = 0;   // Notch klebt immer oben am Rand
            double wantLeft = WantLeft(r, cx), wantTop = r.Top + cy;
            if (Math.Abs(Left - wantLeft) > 1.5 || Math.Abs(Top - wantTop) > 1.5) RePlace();
        }

        /// <summary>Mausposition in WPF-Einheiten (berücksichtigt die Windows-Skalierung).</summary>
        Point CursorDip()
        {
            if (!Native.GetCursorPos(out var p)) return new Point(-1, -1);
            double k = DipPerPx;
            return new Point(p.X * k, p.Y * k);
        }

        /// <summary>Setzt die Island an eine neue Stelle (x = Abstand zur Mitte, y = Abstand von oben) auf ihrem Bildschirm.</summary>
        void MoveTo(double x, double y, bool snap, bool keep = false)
        {
            var r = MonRect;
            var (cx, cy) = Clamp(r, x, y);
            if (snap && Math.Abs(cx) < 18) cx = 0; // rastet nur in der Mitte ein – sonst frei verschiebbar
            if (NotchOn) cy = 0;        // Notch klebt immer oben am Rand – nur seitlich verschiebbar
            // keep: nur neu hinsetzen (Monitor-Wechsel) – die gespeicherte Stelle bleibt, auch wenn der Bildschirm
            // gerade kurz kleiner ist (sonst wanderte die Island nach dem Aufwachen dauerhaft zur Seite)
            if (!keep) { Settings.PosX = cx; Settings.PosY = cy; }
            Left = WantLeft(r, cx);
            Top = r.Top + cy;
            UpdateNudge(false);
        }

        static (double, double) Clamp(Rect r, double x, double y)
        {
            double maxX = Math.Max(0, r.Width / 2 - 70);
            double maxY = Math.Max(0, r.Height - 260);   // große Island soll noch auf den Bildschirm passen
            if (double.IsNaN(x)) x = 0;
            if (double.IsNaN(y)) y = 0;
            return (Math.Max(-maxX, Math.Min(maxX, x)), Math.Max(0, Math.Min(maxY, y)));
        }

        double grabDx, grabDy;

        /// <summary>Beim Ziehen: Island folgt der Maus, auch auf einen anderen Bildschirm.</summary>
        void DragTo()
        {
            if (!Native.GetCursorPos(out var p)) return;
            var m = Native.MonitorAt(p.X, p.Y);
            if (m != null && (monitor == null || m.Name != monitor.Name))
            {
                monitor = m;
                RememberMonitor(m);
            }
            var c = CursorDip();
            var r = MonRect;
            if (CornerOn && notchCornerPreview == null)
            {
                // Ecken-Notch: ziehen wechselt nur die Ecke (linke oder rechte Bildschirmhälfte)
                string side = c.X < r.Left + r.Width / 2 ? "left" : "right";
                if (side != Settings.NotchCorner) { Settings.NotchCorner = side; ApplyNotch(); }
                return;
            }
            MoveTo(c.X - grabDx - (r.Left + r.Width / 2), c.Y - grabDy - r.Top, true);
        }

        void EndDrag()
        {
            if (!dragging) return;
            dragging = false;
            lastActive = DateTime.Now;
            Settings.Save();
        }

        /// <summary>Schiebt die Reihe so weit nach innen, dass sie am Bildschirmrand nicht abgeschnitten wird.</summary>
        /// <summary>Größe der Island (Einstellungen → Allgemein → Größe).</summary>
        public double Scale => Math.Max(0.8, Math.Min(1.5, Settings.Scale <= 0 ? 1 : Settings.Scale));

        public void ApplyScale()
        {
            if (rootGrid == null) return;
            rootGrid.LayoutTransform = Math.Abs(Scale - 1) < 0.01 ? Transform.Identity : new ScaleTransform(Scale, Scale);
            UpdateNudge(false);
        }

        void UpdateNudge(bool animated)
        {
            double sw = MonRect.Width;
            double sc = Scale;
            double lim = CornerOn ? double.MaxValue : Math.Max(0, sw / 2 - rowWidth * sc / 2 - 8);   // Ecke: Reihe sitzt schon am Rand
            double x = CornerOn ? 0 : Settings.PosX;
            double n = Math.Max(-lim, Math.Min(lim, x)) - x; // in Bildschirm-Pixeln
            if (Math.Abs(n - nudgeTarget) < 0.5 && animated) return;
            nudgeTarget = n;
            if (animated)
                rowMove.BeginAnimation(TranslateTransform.XProperty,
                    new DoubleAnimation(n / sc, TimeSpan.FromMilliseconds(420)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            else
            {
                rowMove.BeginAnimation(TranslateTransform.XProperty, null);
                rowMove.X = n / sc;
            }
        }

        /// <summary>Ist die Maus dort, wo die Island sitzt (bzw. am oberen Rand darüber)?</summary>
        bool CursorInZone()
        {
            var c = CursorDip();
            var r = MonRect;
            double cx = r.Left + r.Width / 2 + Settings.PosX + nudgeTarget;
            double half = Math.Max(targetW, 130) * Scale / 2;
            if (NotchCornerSide == "left") cx = r.Left + half;          // Ecken-Notch: Zone beginnt am Rand
            else if (NotchCornerSide == "right") cx = r.Right - half;
            if (Math.Abs(c.X - cx) > half + 16) return false;
            double cy = c.Y - r.Top;
            if (Settings.PosY < 1) return cy >= 0 && cy <= 4; // oben: Maus an den Bildschirmrand
            return cy >= Settings.PosY && cy <= Settings.PosY + targetH * Scale + 14;
        }

        /// <summary>
        /// Was die Island sichtbar hält: Hinweise, Discord-Anrufe und laufende Sprachmemos.
        /// Musik, Timer und Downloads blenden sich nach kurzer Zeit mit aus (abschaltbar).
        /// </summary>
        bool KeepsVisible(Activity a) =>
            !(a is CountdownPillActivity) && (!Settings.HideWithActivities || a.IsAlert || a is VoiceMemoActivity);   // ein Countdown läuft wochenlang

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
        ContextMenu openCm;

        /// <summary>Liegt der Mauszeiger wirklich über diesem Element? (echte Bildschirmkoordinaten)</summary>
        bool CursorOver(FrameworkElement el)
        {
            try
            {
                if (el == null || !el.IsVisible || PresentationSource.FromVisual(el) == null || !Native.GetCursorPos(out var p)) return false;
                var a = el.PointToScreen(new Point(0, 0));
                var b = el.PointToScreen(new Point(el.ActualWidth, el.ActualHeight));
                return p.X >= Math.Min(a.X, b.X) - 2 && p.X <= Math.Max(a.X, b.X) + 2 && p.Y >= Math.Min(a.Y, b.Y) - 2 && p.Y <= Math.Max(a.Y, b.Y) + 2;
            }
            catch { return false; }
        }

        /// <summary>
        /// Hängende Zustände aufräumen – sonst blieb die Island manchmal für immer sichtbar
        /// (z. B. Maus außerhalb losgelassen, MouseLeave verpasst, Menü ohne „Closed“).
        /// </summary>
        void ClearStuckFlags()
        {
            if (mouseDown && (GetAsyncKeyState(0x01) & 0x8000) == 0) mouseDown = false;
            if (rightDown && (GetAsyncKeyState(0x02) & 0x8000) == 0) rightDown = false;
            if (menuOpen && (openCm == null || !openCm.IsOpen)) menuOpen = false;
            if (hovering && !CursorOver(pill) && !CursorOver(bubble))
            {
                hovering = false;
                if (expandedAct != null && !catsHover) collapseTimer.Start();   // große Island klappt dann auch wieder zu
            }
            if (catsHover && !CursorOver(catsPanel)) catsHover = false;
        }

        bool prevLb, prevRb;

        /// <summary>Klick irgendwo neben die große Island: sofort zuklappen und – wenn nichts läuft – wegfahren.</summary>
        void CheckClickOutside()
        {
            short ls = GetAsyncKeyState(0x01), rs = GetAsyncKeyState(0x02);
            bool lb = (ls & 0x8000) != 0, rb = (rs & 0x8000) != 0;
            // auch ganz kurze Klicks zwischen zwei Ticks mitnehmen (Bit 0 = „seit dem letzten Abfragen gedrückt“)
            bool press = (lb && !prevLb) || (rb && !prevRb) || (!lb && (ls & 1) != 0) || (!rb && (rs & 1) != 0);
            prevLb = lb; prevRb = rb;
            if (!press || expandedAct == null || menuOpen || tucked) return;
            if ((DateTime.Now - expandedSince).TotalMilliseconds < 300) return;
            if (CursorOver(pill) || CursorOver(bubble) || CursorOver(catsPanel)) return;
            hovering = false;
            collapseTimer.Stop();
            Collapse();
            lastActive = DateTime.MinValue;   // Auto-Ausblenden greift sofort
        }

        DateTime expandedIdleSince = DateTime.MinValue;

        void UpdateAutoHide()
        {
            CheckClickOutside();
            BigPlayerTick();
            if (fsHidden) { SetTucked(true); return; }
            if (tickCount % 10 == 0) ClearStuckFlags();
            // große Island ohne Maus darauf: nach 6 s von selbst zuklappen (sonst blieb sie z. B. nach einem Kürzel ewig offen)
            if (expandedAct != null && !hovering && !catsHover && !typing && !menuOpen && !mouseDown
                && !(expandedAct is AiActivity ai2 && ai2.Sticky) && !(expandedAct is PrompterActivity) && !(expandedAct is IntroActivity) && !(expandedAct is BigPlayerActivity))
            {
                if (expandedIdleSince == DateTime.MinValue) expandedIdleSince = DateTime.Now;
                else if ((DateTime.Now - expandedIdleSince).TotalSeconds > 6)
                {
                    expandedIdleSince = DateTime.MinValue;
                    Collapse();
                    lastActive = DateTime.MinValue;   // und gleich wegfahren
                }
            }
            else expandedIdleSince = DateTime.MinValue;

            // Notch ohne Inhalt (Leerlauf, keine Leerlauf-Pille): fährt ganz in den Bildschirmrand, statt als Strich stehen zu bleiben
            bool idleNotch = NotchOn && currentKey == "idle";
            bool busy = (!Settings.AutoHide && !idleNotch) || hovering || mouseDown || rightDown || menuOpen || expandedAct != null
                        || catsHover || (setupWin != null && setupWin.IsActive)   // nur solange du in den Einstellungen bist
                        || activities.Any(a => !hidden.Contains(a.Id) && KeepsVisible(a))
                        || CursorInZone();
            if (busy) lastActive = DateTime.Now;
            SetTucked(!busy && (DateTime.Now - lastActive).TotalSeconds >= (idleNotch ? 0.6 : HideAfterSeconds));
        }

        void SetTucked(bool t)
        {
            if (t == tucked) return;
            tucked = t;
            AnimateTuck(islandPart, tuckIsland, t);
            PlaceCats();
        }

        const int TuckMs = 340;
        static IEasingFunction TuckEase(bool hide) =>
            new CubicEase { EasingMode = hide ? EasingMode.EaseIn : EasingMode.EaseOut };

        void AnimateTuck(FrameworkElement el, TranslateTransform tr, bool hide)
        {
            el.IsHitTestVisible = !hide;
            // Auftauchen = exakt rückwärts abgespieltes Wegfahren: gleiche Dauer, gespiegelte Kurve
            var d = TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 1 : TuckMs);
            tr.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(hide ? -(targetH + 40) : 0, d) { EasingFunction = TuckEase(hide) });
            // Notch: fährt sichtbar in den Bildschirmrand hinein (erst ganz am Ende ausgeblendet) statt zu verblassen
            var op = NotchOn && !Ui.ReduceMotion
                ? new DoubleAnimationUsingKeyFrames { Duration = d, KeyFrames = { new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.Zero)), new DiscreteDoubleKeyFrame(hide ? 0 : 1, KeyTime.FromTimeSpan(hide ? d : TimeSpan.Zero)) } }
                : (AnimationTimeline)new DoubleAnimation(hide ? 0 : 1, d) { EasingFunction = TuckEase(hide) };
            el.BeginAnimation(OpacityProperty, op);
        }

        // =================================================================
        //  Katzen
        // =================================================================
        /// <summary>Baut die Katzen neben der Island neu auf (nach Änderungen in den Einstellungen).</summary>
        string catsSig;

        /// <summary>Kennung der Katzen-Einstellungen – ändert sie sich nicht, bleiben die Katzen, wie sie sind (Schlaf, Platz).</summary>
        string CatsSignature()
        {
            try { return Settings.CatsMode + "|" + Settings.CatsStayVisible + "|" + System.Text.Json.JsonSerializer.Serialize(Settings.Cats) + "|" + Companions.Signature(Settings); }
            catch { return Guid.NewGuid().ToString(); }
        }

        void RefreshCatsIfChanged()
        {
            if (CatsSignature() != catsSig) RefreshCats();
        }

        public void RefreshCats()
        {
            catsSig = CatsSignature();
            catViews.Clear();
            catsPanel.Children.Clear();
            if (Settings.CatsMode == "always")
            {
                foreach (var cfg in ShownCats.Take(4))
                {
                    var v = new CatView(cfg, 30) { CanWalk = true };
                    if (catViews.Count > 0) v.Margin = new Thickness(5, 0, 0, 0);
                    // laufen bis zur Island (nicht hinein) und ein Stück nach rechts
                    v.WalkMin = -(catViews.Count * 35) - 4;
                    v.WalkMax = 56;
                    v.MouseLeftButtonDown += (s, e) => e.Handled = true;
                    v.MouseLeftButtonUp += (s, e) => { e.Handled = true; PetCat(v); };
                    v.MouseRightButtonUp += (s, e) => { e.Handled = true; ShowMenu(); };
                    catViews.Add(v);
                    catsPanel.Children.Add(v);
                }
            }
            catsPanel.Visibility = catViews.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            catPlaced = false;
            PlaceCats();
            UpdateCatsSpacer();
        }

        bool catPlaced, catShown;
        double catY;

        /// <summary>
        /// Katzen ein- oder ausblenden. Standard: Sie tauchen auf, wenn die Island groß wird,
        /// und setzen sich unten neben sie. Wählbar: immer / wenn groß / aus.
        /// </summary>
        void PlaceCats()
        {
            if (catsPanel == null) return;
            bool wanted = catViews.Count > 0 && Settings.CatsMode == "always" && !IntroRunning;   // Einführung: Katzen kommen erst im Finale
            bool show = wanted && !fsHidden && !(tucked && !Settings.CatsStayVisible);
            double y = show
                ? (expandedAct != null ? Math.Max(0, targetH - 34) : 0) // groß: unten neben der Island sitzen
                : (tucked ? -(targetH + 40) : 0);
            if (catPlaced && show == catShown && Math.Abs(y - catY) < 0.5) return;
            bool appearing = show && (!catPlaced || !catShown);
            catPlaced = true;
            catShown = show;
            catY = y;
            catsPanel.IsHitTestVisible = show;
            if (!show) catsHover = false;
            var cd = TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 1 : TuckMs);
            tuckCats.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(y, cd) { EasingFunction = TuckEase(!show) });
            catsPanel.BeginAnimation(OpacityProperty,
                new DoubleAnimation(show ? 1 : 0, cd) { EasingFunction = TuckEase(!show) });
            if (appearing)
            {
                foreach (var c in catViews) c.Wake();
                catViews[Rnd.Next(catViews.Count)].Hop();
            }
        }

        // =================================================================
        //  Kratzbaum (seitliche Spalte der großen Island): Die Katzen wechseln ab und zu die Plätze
        //  (springen im Bogen), jede kann einschlafen (rollt sich ein), und manchmal springen zwei
        //  nach oben und schlafen dort zusammen – Köpfe zueinander.
        //  Plätze 0–3 = CatTower.Spots (oben, Boden rechts, Mitte links, Boden links); 4/5 = zusammen oben.
        //  Die Verteilung bleibt beim nächsten Aufklappen erhalten; war die Island länger zu, haben
        //  sich die Katzen inzwischen neu verteilt.
        // =================================================================
        static readonly Point[] CuddleSpots = { new Point(10, -4), new Point(27, -4) };
        int[] towerSpot;
        DateTime[] towerSleepUntil;
        bool[] towerBusy;
        DateTime towerNext, lastCuddleEnd = DateTime.MinValue;

        static Point SpotPos(int s) => s >= 4 ? CuddleSpots[s - 4] : CatTower.Spots[s];
        static bool IsTopSpot(int s) => s == 0 || s >= 4;

        /// <summary>Am Boden dürfen sie über die Bodenplatte laufen, oben und in der Mitte nicht.</summary>
        static void ApplySpotRole(CatView v, int s)
        {
            v.CanWalk = s == 1 || s == 3;
            v.WalkMin = s == 1 ? -36 : 0;
            v.WalkMax = s == 3 ? 36 : 0;
        }

        /// <summary>
        /// Sitzen beide Bodenplätze voll, läuft jede nur ein kleines Stück (sonst stünde sie genau auf der anderen
        /// bzw. eine springende Katze landete auf ihr). Wer schon zu weit drüben ist, geht zurück.
        /// </summary>
        void UpdateFloorRanges()
        {
            if (towerSpot == null) return;
            bool both = towerSpot.Contains(1) && towerSpot.Contains(3);
            for (int k = 0; k < stripCats.Count && k < towerSpot.Length; k++)
            {
                int s = towerSpot[k];
                if (s != 1 && s != 3) continue;
                var v = stripCats[k];
                if (s == 1) v.WalkMin = both ? -8 : -36;
                else v.WalkMax = both ? 8 : 36;
                if (both && !towerBusy[k]) v.GoHome();
            }
        }

        FrameworkElement BuildCatStrip()
        {
            stripCats.Clear();
            var c = new Canvas
            {
                Width = 64,
                Height = 112,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 16)
            };
            c.Children.Add(new CatTower());
            var cats = ShownCats.Take(4).ToList();
            int n = cats.Count;
            var now = DateTime.Now;
            bool fresh = towerSpot == null || towerSpot.Length != n;
            if (fresh)
            {
                towerSpot = Enumerable.Range(0, n).ToArray();
                towerSleepUntil = new DateTime[n];
                if (n > 0) towerSleepUntil[0] = now.AddSeconds(25);   // die oben döst
            }
            towerBusy = new bool[n];

            // länger nicht hingeschaut (Island über 40 s zu) → inzwischen haben sie sich neu verteilt
            if (!fresh && n > 0 && (now - stripHiddenAt).TotalSeconds > 40)
            {
                double r = Rnd.NextDouble();
                if (n >= 2 && r < 0.3)
                {
                    // zwei schlafen oben zusammen
                    var pair = Enumerable.Range(0, n).OrderBy(_ => Rnd.Next()).Take(2).ToArray();
                    var rest = new Queue<int>(new[] { 1, 2, 3 }.OrderBy(_ => Rnd.Next()));
                    var until = now.AddSeconds(20 + Rnd.NextDouble() * 25);
                    for (int i = 0; i < n; i++)
                    {
                        if (i == pair[0]) { towerSpot[i] = 4; towerSleepUntil[i] = until; }
                        else if (i == pair[1]) { towerSpot[i] = 5; towerSleepUntil[i] = until; }
                        else { towerSpot[i] = rest.Dequeue(); towerSleepUntil[i] = DateTime.MinValue; }
                    }
                }
                else if (r < 0.7)
                {
                    var spots = new[] { 0, 1, 2, 3 }.OrderBy(_ => Rnd.Next()).Take(n).ToArray();
                    for (int i = 0; i < n; i++)
                    {
                        towerSpot[i] = spots[i];
                        towerSleepUntil[i] = Rnd.NextDouble() < 0.4 ? now.AddSeconds(10 + Rnd.NextDouble() * 20) : DateTime.MinValue;
                    }
                }
            }
            towerNext = now.AddSeconds(3 + Rnd.NextDouble() * 3);

            for (int i = 0; i < n; i++)
            {
                var v = new CatView(cats[i], 26);
                ApplySpotRole(v, towerSpot[i]);
                v.MouseLeftButtonDown += (s, e) => e.Handled = true;
                v.MouseLeftButtonUp += (s, e) => { e.Handled = true; PetCat(v); };
                var p = SpotPos(towerSpot[i]);
                Canvas.SetLeft(v, p.X);
                Canvas.SetTop(v, p.Y);
                if (towerSpot[i] == 4) v.Face(true);
                c.Children.Add(v);
                stripCats.Add(v);
                if (towerSleepUntil[i] > now) v.SetSleepingInstant(true);
            }
            UpdateFloorRanges();
            // eine wache Katze hüpft zur Begrüßung
            var awake = stripCats.Where(x => !x.Sleeping).ToList();
            if (awake.Count > 0)
            {
                var hopper = awake[Rnd.Next(awake.Count)];
                Dispatcher.BeginInvoke(new Action(hopper.Hop), DispatcherPriority.Background);
            }
            return c;
        }

        bool catsMusic;

        void TowerTick(DateTime now)
        {
            if (towerSpot == null || stripCats.Count != towerSpot.Length || towerBusy == null) return;
            int n = stripCats.Count;
            for (int i = 0; i < n; i++)
            {
                var v = stripCats[i];
                if (v.Sleeping && now >= towerSleepUntil[i]) v.Sleeping = false;
                // anders geweckt (Hüpfer bei einem Ereignis, Streicheln) → Schlafzeit beenden, damit Kuschelnde aufstehen
                if (!v.Sleeping && !towerBusy[i] && towerSleepUntil[i] > now) towerSleepUntil[i] = now;
                // aufgewacht (oder gestreichelt) und liegt noch auf dem Kuschelplatz → steht auf
                if (!v.Sleeping && !towerBusy[i] && towerSpot[i] >= 4 && now >= towerSleepUntil[i]) OnTowerWake(i);
            }
            if (catsMusic && Settings.CatsVibe) return;   // Musik: alle bleiben auf ihrem Platz und wippen mit
            if (now < towerNext || Ui.ReduceMotion) return;
            towerNext = now.AddSeconds(4 + Rnd.NextDouble() * 5);

            var awake = Enumerable.Range(0, n).Where(i => !stripCats[i].Sleeping && !towerBusy[i] && towerSpot[i] < 4).ToList();
            if (awake.Count == 0) return;
            double r = Rnd.NextDouble();
            bool cuddling = towerSpot.Any(s => s >= 4);
            if (!cuddling && awake.Count >= 2 && r < 0.22 && (now - lastCuddleEnd).TotalSeconds > 40) { StartCuddle(awake); return; }
            if (r < 0.6)
            {
                // Platz wechseln (nur mit „Herumlaufen“) – ohne bleibt sie sitzen, statt öfter einzuschlafen
                if (!CatView.Walk) return;
                int i = awake[Rnd.Next(awake.Count)];
                var free = FreeTowerSpots();
                if (free.Count > 0) JumpTo(i, free[Rnd.Next(free.Count)]);
                return;
            }
            if (r < 0.9)
            {
                // einschlafen – auf dem eigenen Platz, nicht dort, wo sie gerade hingelaufen ist
                int i = awake[Rnd.Next(awake.Count)];
                stripCats[i].GoHome();
                towerSleepUntil[i] = now.AddSeconds(12 + Rnd.NextDouble() * 20);
                stripCats[i].Sleeping = true;
            }
        }

        List<int> FreeTowerSpots()
        {
            bool topTaken = towerSpot.Any(IsTopSpot);
            return new[] { 0, 1, 2, 3 }.Where(s => !towerSpot.Contains(s) && !(s == 0 && topTaken)).ToList();
        }

        /// <summary>Zwei Katzen springen nach oben, legen sich nebeneinander (Köpfe zueinander) und schlafen.</summary>
        void StartCuddle(List<int> awake)
        {
            var pick = awake.OrderBy(_ => Rnd.Next()).Take(2).ToArray();
            for (int k = 0; k < towerSpot.Length; k++)
                if (IsTopSpot(towerSpot[k]) && !pick.Contains(k)) return;   // oben liegt schon eine andere
            var until = DateTime.Now.AddSeconds(18 + Rnd.NextDouble() * 18);
            for (int k = 0; k < 2; k++)
            {
                int i = pick[k], target = 4 + k;
                var v = stripCats[i];
                var sleepArr = towerSleepUntil;
                sleepArr[i] = until;
                JumpTo(i, target, k * 450, () =>
                {
                    v.Face(target == 4);
                    sleepArr[i] = until;
                    v.Sleeping = true;
                });
            }
        }

        /// <summary>Vom Kuschelplatz aufstehen: die eine springt weg, die andere rutscht in die Mitte oben.</summary>
        void OnTowerWake(int i)
        {
            lastCuddleEnd = DateTime.Now;
            bool partnerThere = Enumerable.Range(0, towerSpot.Length).Any(k => k != i && towerSpot[k] >= 4);
            if (partnerThere)
            {
                var free = FreeTowerSpots().Where(x => x != 0).ToList();
                if (free.Count > 0) { JumpTo(i, free[Rnd.Next(free.Count)], 500); return; }
            }
            JumpTo(i, 0, 300);
        }

        /// <summary>Sprung im Bogen zu einem anderen Platz (schaut in Sprungrichtung).</summary>
        void JumpTo(int i, int target, int delayMs = 0, Action landed = null)
        {
            var v = stripCats[i];
            var busy = towerBusy;
            towerSpot[i] = target;
            busy[i] = true;
            double off = v.TakeWalkOffset();
            v.CanWalk = false;
            if (target == 1 || target == 3) UpdateFloorRanges();   // die andere Bodenkatze macht Platz, bevor diese landet
            var p0 = new Point(Canvas.GetLeft(v) + off, Canvas.GetTop(v));
            Canvas.SetLeft(v, p0.X);
            var p1 = SpotPos(target);
            if (Math.Abs(p1.X - p0.X) > 1) v.Face(p1.X > p0.X);
            double dist = Math.Abs(p1.X - p0.X) + Math.Abs(p1.Y - p0.Y);
            // „Bewegungen reduzieren“: direkt an den neuen Platz
            var dur = TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 1 : Math.Max(420, Math.Min(900, 360 + dist * 4)));
            var begin = TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 0 : delayMs);
            double peak = Math.Min(p0.Y, p1.Y) - (dist < 25 ? 5 : 16);
            var xa = new DoubleAnimation(p0.X, p1.X, dur) { BeginTime = begin, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
            var ya = new DoubleAnimationUsingKeyFrames { BeginTime = begin, Duration = dur };
            ya.KeyFrames.Add(new DiscreteDoubleKeyFrame(p0.Y, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            ya.KeyFrames.Add(new EasingDoubleKeyFrame(peak, KeyTime.FromPercent(0.45), new CubicEase { EasingMode = EasingMode.EaseOut }));
            ya.KeyFrames.Add(new EasingDoubleKeyFrame(p1.Y, KeyTime.FromPercent(1), new CubicEase { EasingMode = EasingMode.EaseIn }));
            xa.Completed += (s, e) =>
            {
                v.BeginAnimation(Canvas.LeftProperty, null);
                v.BeginAnimation(Canvas.TopProperty, null);
                Canvas.SetLeft(v, p1.X);
                Canvas.SetTop(v, p1.Y);
                if (i < busy.Length) busy[i] = false;
                if (!stripCats.Contains(v)) return;   // Kratzbaum wurde inzwischen neu gebaut
                ApplySpotRole(v, target);
                UpdateFloorRanges();
                landed?.Invoke();
            };
            v.BeginAnimation(Canvas.LeftProperty, xa);
            v.BeginAnimation(Canvas.TopProperty, ya);
        }

        // =================================================================
        //  Seiten der großen Island: seitlich wischen statt Buttons
        // =================================================================
        static readonly string[] PanelKeys = { "shortcuts", "apps", "clipboard", "sound", "brightness", "downloads", "ai", "calendar", "todo", "note", "shelf", "weather", "worldclock", "battery", "office", "github", "system" };
        int slideDir;
        Point swipeStart;
        bool swipeTracking, pageDrag;
        readonly List<(long t, double x)> swipeSamples = new List<(long, double)>();
        double slideFrom;   // Startversatz der neuen Seite (nach einem Wisch näher an der Hand)
        double slideVelocity;   // Tempo der Hand beim Loslassen (DIP/s) – die Feder übernimmt es
        /// <summary>Seitenwechsel per Feder mit Schwung (nur nach einem echten Wisch im normalen Modus).</summary>
        bool FluidSlide => FluidSpring.On && slideVelocity != 0;
        FluidSpring slideIn;   // neue Seite gleitet herein – greift man sie erneut, hält die Feder an
        /// <summary>Tempo für die Feder: Richtung zur Mitte, gedeckelt (sonst schießt ein wilder Schnipser durch).</summary>
        double SlideV => Math.Max(-5000, Math.Min(5000, slideVelocity));

        // Seiten liegen im Kreis: nach der letzten kommt wieder die erste (keine Kante, kein Gummiband).
        bool HasNeighbor(int dir) => PageKeys().Count > 1;

        static int WrapIndex(int i, int n) => n <= 0 ? 0 : ((i % n) + n) % n;

        /// <summary>Gummiband: je weiter über den Rand, desto weniger folgt der Inhalt.</summary>
        static double Rubberband(double over, double dim, double c = 0.55) => over * dim * c / (dim + c * Math.Abs(over));

        // ---- Vorschau der Nachbarseiten beim Wischen (statt Schwarz) ----
        readonly Dictionary<string, FrameworkElement> pageCache = new Dictionary<string, FrameworkElement>();
        FrameworkElement peekPrev, peekNext;
        int peekGen;

        double PageWLocal => Math.Max(1, contentHost.ActualWidth / PageScale);

        /// <summary>Zuletzt angezeigte Fassung einer Seite aufheben – sie dient beim Wischen als Vorschau.</summary>
        void CachePage(FrameworkElement wrap)
        {
            if (wrap?.Tag is string key && !string.IsNullOrEmpty(key)) pageCache[key] = wrap;
        }

        void ClearPeeks()
        {
            foreach (var p in new[] { peekPrev, peekNext })
            {
                if (p == null) continue;
                (p.RenderTransform as TranslateTransform)?.BeginAnimation(TranslateTransform.XProperty, null);
                contentHost.Children.Remove(p);
            }
            peekPrev = peekNext = null;
        }

        /// <summary>Position der aktuellen Seite in der Wischreihe; Seiten, die nicht drin sind (Hilfe, Timer, entfernte Seite), zählen wie die Übersicht.</summary>
        int CurrentPageIndex(List<string> keys)
        {
            int i = keys.IndexOf(CurrentPageKey() ?? "dashboard");
            if (i < 0) i = keys.IndexOf("dashboard");
            return Math.Max(0, i);
        }

        void ShowPeeks()
        {
            ClearPeeks();
            peekGen++;
            var keys = PageKeys();
            if (keys.Count < 2) return;
            int i = CurrentPageIndex(keys);
            double wl = PageWLocal;
            // bei genau 2 Seiten sind „vor“ und „zurück“ dieselbe – nur eine Vorschau, die zur Zugrichtung wandert
            peekNext = MakePeek(keys[WrapIndex(i + 1, keys.Count)], wl);
            peekPrev = keys.Count == 2 ? peekNext : MakePeek(keys[WrapIndex(i - 1, keys.Count)], -wl);
        }

        FrameworkElement MakePeek(string key, double x)
        {
            FrameworkElement el;
            if (pageCache.TryGetValue(key, out var cached) && cached.Parent == null)
            {
                el = cached;
                el.BeginAnimation(OpacityProperty, null);
                el.Opacity = 1;
            }
            else el = PeekPlaceholder(key);
            el.IsHitTestVisible = false;
            el.RenderTransform = new TranslateTransform(x, 0);
            contentHost.Children.Insert(0, el);
            return el;
        }

        /// <summary>Seite noch nie geöffnet: Symbol + Name als Vorschau.</summary>
        FrameworkElement PeekPlaceholder(string key)
        {
            double ps = PageScale;
            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var g = Ui.Glyph(PageGlyph(key) ?? "", 30, Ui.Br(Colors.White, 150));
            g.HorizontalAlignment = HorizontalAlignment.Center;
            stack.Children.Add(g);
            var t = Ui.Text(PageTitle(key), 15, Ui.Br(Colors.White, 170));
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.Margin = new Thickness(0, 8, 0, 0);
            stack.Children.Add(t);
            return new Grid
            {
                Width = contentHost.ActualWidth / ps,
                Height = contentHost.ActualHeight / ps,
                LayoutTransform = ps < 0.999 ? new ScaleTransform(ps, ps) : null,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = Brushes.Black,
                Children = { stack }
            };
        }

        void MovePeeks(double x)
        {
            double wl = PageWLocal;
            if (peekNext != null && ReferenceEquals(peekNext, peekPrev))
            {
                if (peekNext.RenderTransform is TranslateTransform one && x != 0) one.X = x < 0 ? x + wl : x - wl;
                return;
            }
            if (peekNext?.RenderTransform is TranslateTransform n) n.X = x + wl;
            if (peekPrev?.RenderTransform is TranslateTransform p) p.X = x - wl;
        }

        void MovePage(double dx)
        {
            if (currentContent == null) return;
            if (!(currentContent.RenderTransform is TranslateTransform tr) || tr.IsFrozen)
                currentContent.RenderTransform = tr = new TranslateTransform();
            slideIn?.Stop();   // Seite gleitet noch herein → genau dort greifen
            tr.BeginAnimation(TranslateTransform.XProperty, null);
            int dir = dx < 0 ? 1 : -1;                         // nach links ziehen = nächste Seite
            tr.X = HasNeighbor(dir) ? dx : Rubberband(dx, PageW);
            MovePeeks(tr.X);                                   // Nachbarseite schaut schon herein
        }

        /// <summary>Geschwindigkeit der letzten ~90 ms (DIP pro Sekunde).</summary>
        double SwipeVelocity()
        {
            if (swipeSamples.Count < 2) return 0;
            var last = swipeSamples[swipeSamples.Count - 1];
            var first = swipeSamples.FirstOrDefault(x => last.t - x.t <= 90);
            if (first.t == 0 || last.t - first.t < 8) first = swipeSamples[Math.Max(0, swipeSamples.Count - 3)];
            double ms = Math.Max(1, last.t - first.t);
            return (last.x - first.x) / ms * 1000;
        }

        void EndPageDrag(double dx)
        {
            if (expandedAct == null) { SnapPageBack(0); return; }   // Island hat sich inzwischen geschlossen
            double v = SwipeVelocity();
            // Apple: Schwung projizieren (wo würde die Bewegung auslaufen?) und danach entscheiden
            const double d = SwipeDecel;
            double projected = dx + v / 1000 * d / (1 - d);
            int dir = projected < 0 ? 1 : -1;
            if (Math.Abs(projected) > PageW * 0.22 && HasNeighbor(dir))
            {
                double cur = (currentContent?.RenderTransform as TranslateTransform)?.X ?? 0;
                slideFrom = dir * Math.Max(40, Math.Min(140, 120 - Math.Abs(cur) * 0.3));
                slideVelocity = v;   // neue Seite gleitet mit dem Tempo der Hand weiter
                SwipePage(dir);
                slideFrom = 0;
                slideVelocity = 0;
                // Seite hat sich doch nicht gewechselt (z. B. öffnet nur eine App) → zurückfedern
                if (peekNext != null || peekPrev != null) SnapPageBack(v);
            }
            else SnapPageBack(v);
        }

        /// <summary>Zurückfedern von der aktuellen Position – kritisch gedämpft, ohne Nachschwingen.</summary>
        void SnapPageBack(double velocity)
        {
            slideIn?.Stop();
            if (currentContent == null) return;
            var tr = currentContent.RenderTransform as TranslateTransform;
            if (tr == null) return;
            double from = tr.X;
            var dur = TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 120 : 380);
            IEasingFunction ease = new SpringEase { Damping = Math.Abs(velocity) > 600 ? 0.8 : 1.0 };
            tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(from, 0, dur) { EasingFunction = ease });
            // Vorschauseiten gleiten mit zurück und verschwinden danach
            double wl = PageWLocal;
            int gen = peekGen;
            if (peekNext?.RenderTransform is TranslateTransform n) n.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(n.X, wl, dur) { EasingFunction = ease });
            if (peekPrev?.RenderTransform is TranslateTransform p)
            {
                var pa = new DoubleAnimation(p.X, -wl, dur) { EasingFunction = ease };
                p.BeginAnimation(TranslateTransform.XProperty, pa);
            }
            var cleanup = new DispatcherTimer { Interval = dur + TimeSpan.FromMilliseconds(30) };
            cleanup.Tick += (s, e) => { cleanup.Stop(); if (gen == peekGen && !pageDrag) ClearPeeks(); };
            cleanup.Start();
        }

        /// <summary>Hast du im Player-Wechsler eine andere App als Spotify gewählt?</summary>
        bool OtherSourcePinned => Media.PinnedAppId != null && MediaService.NameOf(Media.PinnedAppId) != "Spotify";

        Activity PlayerAct()
        {
            bool sp = spotifyAct != null && activities.Contains(spotifyAct);
            bool md = mediaAct != null && activities.Contains(mediaAct);
            if (md && (OtherSourcePinned || !sp)) return mediaAct;
            return sp ? spotifyAct : null;
        }

        /// <summary>Player-Wechsler: alle Apps, die gerade Medien haben – antippen wechselt den Player.</summary>
        public async void ShowPlayerSources()
        {
            var sources = await Media.SourcesAsync();
            // Spotify über den eingebauten Player auch dann anbieten, wenn Windows es gerade nicht meldet
            if (Spotify.Connected && !sources.Any(x => x.Name == "Spotify"))
                sources.Insert(0, new MediaService.Source { AppId = "Spotify.exe", Name = "Spotify", Title = Spotify.Track?.Title ?? "", Playing = Spotify.Playing });
            var cm = new ContextMenu();
            cm.Items.Add(MHint("Player wechseln"));
            if (sources.Count == 0) cm.Items.Add(MHint("Gerade spielt nichts"));
            var shown = PlayerAct();
            foreach (var src in sources.OrderByDescending(x => x.Playing))
            {
                var s = src;
                bool isSp = s.Name == "Spotify";
                bool current = isSp ? shown == spotifyAct || (shown == mediaAct && Media.AppName == "Spotify") : shown == mediaAct && s.Current;
                string what = string.IsNullOrWhiteSpace(s.Title) ? "" : " – " + Short(s.Title + (string.IsNullOrWhiteSpace(s.Artist) ? "" : " · " + s.Artist), 42);
                var mi = MItem((s.Playing ? "▶  " : "❚❚  ") + s.Name + what, () => PickPlayer(s));
                mi.IsChecked = current;
                cm.Items.Add(mi);
            }
            if (Media.PinnedAppId != null)
            {
                cm.Items.Add(new Separator());
                cm.Items.Add(MItem("Automatisch (was gerade spielt)", () => { Media.Select(null); SyncMedia(); OpenPage("player"); }));
            }
            OpenMenu(cm);
        }

        async void TestSiteLogo(string title)
        {
            try
            {
                var domain = await System.Threading.Tasks.Task.Run(() => SiteLogo.FindDomain(title));
                var logo = await SiteLogo.GetAsync(domain);
                System.IO.File.WriteAllText(System.IO.Path.Combine(Program.DataDir, "site-logo.txt"), (domain ?? "-") + " " + SiteLogo.NameOf(domain));
                if (logo == null) return;
                var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
                enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(logo));
                using var fs = System.IO.File.Create(System.IO.Path.Combine(Program.DataDir, "site-logo.png"));
                enc.Save(fs);
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        async void PickPlayerByName(string name)
        {
            var sources = await Media.SourcesAsync();
            var s = sources.FirstOrDefault(x => (x.Name + " " + x.AppId + " " + x.Title).IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
            if (s != null) PickPlayer(s);
        }

        void PickPlayer(MediaService.Source s)
        {
            bool isSp = s.Name == "Spotify";
            if (isSp && Spotify.Connected)
            {
                Media.Select(null);           // Spotify = eingebauter Player
                SyncSpotify();
                var p = spotifyAct != null && activities.Contains(spotifyAct) ? spotifyAct : null;
                if (p != null) { pinnedId = p.Id; Expand(p); return; }
            }
            Media.Select(s.AppId);
            _ = Media.RefreshPropsAsync();
            SyncMedia();
            if (mediaAct != null && activities.Contains(mediaAct)) { pinnedId = mediaAct.Id; Expand(mediaAct); }
        }

        /// <summary>
        /// Deine Seiten (Einstellungen → Seiten: sortieren, entfernen, Widget-Seiten anlegen).
        /// Laufende Aktivitäten (Timer, Anruf …) kommen automatisch hinter Übersicht/Player.
        /// </summary>
        List<string> PageKeys()
        {
            var keys = new List<string>();
            foreach (var k in Settings.Pages ?? new List<string> { "dashboard" })
            {
                if (string.IsNullOrEmpty(k) || keys.Contains(k)) continue;
                if (k == "player") { if (!Demo && (PlayerAct() != null || Spotify.Connected)) keys.Add(k); }
                else if (k == "airpods" || k == "bluetooth") { if (!keys.Contains("bluetooth")) keys.Add("bluetooth"); }
                else if (k.StartsWith("w:")) { if (Settings.WidgetPages.Any(p => "w:" + p.Id == k)) keys.Add(k); }
                else if (k == "ai") { if (Settings.AiEnabled) keys.Add(k); }
                else if (k == "github") { if (GitHub.HasToken) keys.Add(k); }
                else if (k == "dashboard" || PanelKeys.Contains(k) || ToolPage(k) != null) keys.Add(k);
            }
            if (!keys.Contains("dashboard")) keys.Insert(0, "dashboard");
            var live = activities.Where(x => !x.IsAlert && x.CanExpand && !IsPanel(x) && !hidden.Contains(x.Id)
                                             && !(x is MediaActivity) && !(x is SpotifyActivity) && !(x is SpotifyListActivity))
                                 .Select(a => "live:" + a.Id).ToList();
            int at = keys.Contains("player") ? keys.IndexOf("player") + 1 : keys.IndexOf("dashboard") + 1;
            keys.InsertRange(at, live);
            return keys;
        }

        // =================================================================
        //  Kalender: Termine anzeigen, erinnern und ansagen
        // =================================================================
        DateTime calDay;
        readonly HashSet<string> calDone = new HashSet<string>();

        public void ShowCalendar()
        {
            var a = activities.OfType<CalendarActivity>().FirstOrDefault() ?? new CalendarActivity(this) { Host = this };
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        void CheckCalendar()
        {
            if (!Settings.CalendarEnabled || !Calendar.HasCalendars) return;
            var now = DateTime.Now;
            foreach (var e in Calendar.Events.ToList())
            {
                if (e.AllDay) continue;
                double mins = (e.Start - now).TotalMinutes;
                int remind = Settings.CalendarRemind;
                if (remind > 0 && mins > 0.5 && mins <= remind && calDone.Add("r|" + e.Key))
                {
                    int m = Math.Max(1, (int)Math.Round(mins));
                    CalendarAlert(e, $"in {m} Min · {e.Start:HH:mm}");
                    ShowCalendarCountdown(e);
                    if (Settings.CalendarSpeak) _ = Speaker.SpeakAsync($"Erinnerung: In {m} {(m == 1 ? "Minute" : "Minuten")} beginnt {e.Title}.");
                }
                if (Settings.CalendarAtStart && mins <= 0.5 && mins > -2 && calDone.Add("s|" + e.Key))
                {
                    CalendarAlert(e, "beginnt jetzt" + (e.End > e.Start ? " · bis " + e.End.ToString("HH:mm") : ""));
                    if (Settings.CalendarSpeak) _ = Speaker.SpeakAsync($"Jetzt beginnt {e.Title}.");
                }
            }
        }

        // ---- Wetter ----
        /// <summary>
        /// Spracheingabe für Claude: Claude-Fenster (App) nach vorn holen – sonst bleibt das aktive Fenster, z. B. das Terminal
        /// mit Claude Code – und die Windows-Spracheingabe (Win+H) starten. Gesprochenes landet direkt im Eingabefeld.
        /// </summary>
        public async void ClaudeVoice()
        {
            Collapse();
            var fg = AiNative.GetForegroundWindow();
            bool app = AppActivator.Activate("Claude", null);
            if (!app && fg != IntPtr.Zero) AiNative.SetForegroundWindow(fg);
            await Task.Delay(app ? 650 : 250);
            WindowList.WinKey(0x48);   // Win+H
            Alert("claude-voice", 4, g =>
            {
                g.Glyph = "";
                g.Accent = ClaudeTracker.Orange;
                g.LeftText = "Sprich jetzt";
                g.RightText = app ? "Claude" : "aktives Fenster";
                g.CompactW = 280;
            });
        }

        /// <summary>Nutzungs-Limits von Claude (5 Stunden / Woche) – kommen über die Statuszeile von Claude Code.</summary>
        public void ShowClaudeLimits()
        {
            var a = new GenericActivity
            {
                Id = "claude-limits",
                Glyph = "✻",
                GlyphFont = Ui.SymbolFont,
                IconFactory = s => Logos.Claude(s, 1, ClaudeActivity.DoneColor()),
                Accent = ClaudeTracker.Orange,
                ExpiresAt = DateTime.Now.AddSeconds(30),
                Ticker = g =>
                {
                    double? f = ClaudeTracker.FivePct, w = ClaudeTracker.WeekPct;
                    bool known = (f != null || w != null) && (DateTime.Now - ClaudeTracker.LimitsAt).TotalHours < 12;
                    g.Title = "Claude-Nutzung";
                    g.LeftText = known ? "5 Std " + Math.Round(f ?? 0) + " %" : "Claude-Limits";
                    g.RightText = known && w != null ? "Woche " + Math.Round(w.Value) + " %" : "";
                    g.Subtitle = !known
                        ? (ClaudeTracker.LimitsInstalled() ? "Kommt mit der nächsten Antwort von Claude Code im Terminal" : "Einstellungen → Claude → Neu einrichten")
                        : "5 Stunden: " + Math.Round(f ?? 0) + " %" + (ClaudeTracker.FiveReset != default ? " · frei " + ClaudeTracker.ResetText(ClaudeTracker.FiveReset) : "");
                    g.Detail = known && w != null
                        ? "Woche: " + Math.Round(w.Value) + " %" + (ClaudeTracker.WeekReset != default ? " · frei " + ClaudeTracker.ResetText(ClaudeTracker.WeekReset) : "") +
                          "\nStand: " + ClaudeTracker.LimitsAt.ToString("HH:mm")
                        : null;
                    g.Progress = known ? Math.Min(1, Math.Max(f ?? 0, 0) / 100) : (double?)null;
                    g.Accent = (f ?? 0) >= 95 || (w ?? 0) >= 95 ? Ui.Red : (f ?? 0) >= 80 || (w ?? 0) >= 80 ? Ui.Orange : ClaudeTracker.Orange;
                }
            };
            a.Ticker(a);
            a.TapAction = () => { OpenSetup("claude"); return true; };
            var old = activities.FirstOrDefault(x => x.Id == "claude-limits");
            if (old != null) old.Finished = true;
            Add(a);
            Expand(a);
        }

        public void ShowWeather()
        {
            // eigene Seite „Wetter“ (der Kalender ist getrennt)
            _ = Weather.RefreshAsync();
            var a = activities.OfType<WeatherActivity>().FirstOrDefault() ?? new WeatherActivity(this) { Host = this };
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        // ---- Notiz ----
        public void ShowNote(bool focus = false)
        {
            var a = activities.OfType<NoteActivity>().FirstOrDefault() ?? new NoteActivity(this) { Host = this };
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) { if (!a.Typing) Rebuild(a); }
            else Add(a);
            Expand(a);
            if (focus) Dispatcher.BeginInvoke(new Action(a.FocusInput), DispatcherPriority.Loaded);
        }

        // ---- Ablage ----
        public void ShowShelf()
        {
            var a = ShelfAct();
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        ShelfActivity ShelfAct() => activities.OfType<ShelfActivity>().FirstOrDefault() ?? new ShelfActivity(this) { Host = this };


        /// <summary>Test: zeichnet nur die Island (ohne Bildschirm dahinter) in eine PNG-Datei – auch wenn sie gerade ausgeblendet ist.</summary>
        void SnapIsland(string path, bool clear = false)
        {
            try
            {
                if (rootGrid == null || rootGrid.ActualWidth < 1) return;
                double dpi = 96 / DipPerPx;
                var bmp = new RenderTargetBitmap((int)(rootGrid.ActualWidth * dpi / 96), (int)(rootGrid.ActualHeight * dpi / 96), dpi, dpi, PixelFormats.Pbgra32);
                var dv = new DrawingVisual();
                using (var dc = dv.RenderOpen())
                {
                    if (!clear) dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x50, 0x50, 0x58)), null, new Rect(0, 0, rootGrid.ActualWidth, rootGrid.ActualHeight));   // ?bg=none: durchsichtig (für Doku-Bilder)
                    dc.DrawRectangle(new VisualBrush(rootGrid), null, new Rect(0, 0, rootGrid.ActualWidth, rootGrid.ActualHeight));
                }
                bmp.Render(dv);
                var enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(bmp));
                using var fs = System.IO.File.Create(path);
                enc.Save(fs);
            }
            catch (Exception ex) { Program.Log(ex); }
        }
        // ---- Büro: alle Claude-Agenten ----
        public void ShowOffice()
        {
            var a = activities.OfType<OfficeActivity>().FirstOrDefault() ?? new OfficeActivity(this) { Host = this };
            a.ExpiresAt = DateTime.Now.AddSeconds(90);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        List<OfficeAgent> officeDemo;
        DateTime officeDemoUntil;

        /// <summary>Agenten fürs Büro: laufende Claude-Sitzungen, beim Beispiel ein paar ausgedachte.</summary>
        public List<OfficeAgent> OfficeAgents()
        {
            if (officeDemo != null && DateTime.Now < officeDemoUntil) return officeDemo;
            officeDemo = null;
            return Claude.Sessions.Select(s => new OfficeAgent
            {
                Key = s.Id, Project = s.Project, Action = s.Action, Prompt = s.Prompt ?? "", State = s.State, Since = s.TaskStart, Session = s
            }).ToList();
        }

        /// <summary>Beispiel: vier Agenten arbeiten, nach 2 s braucht einer eine Erlaubnis, später ein zweiter; einer wird fertig.</summary>
        public void OfficeDemo()
        {
            officeDemo = new List<OfficeAgent>
            {
                new OfficeAgent { Key = "demo-1", Project = "DieGeileInsel", Action = "Bearbeitet OfficeActivity.cs", State = ClaudeState.Working },
                new OfficeAgent { Key = "demo-2", Project = "website", Action = "Führt Tests aus", State = ClaudeState.Working },
                new OfficeAgent { Key = "demo-3", Project = "api-server", Action = "Sucht „TODO“", State = ClaudeState.Working },
                new OfficeAgent { Key = "demo-4", Project = "notizen", Action = "Liest README.md", State = ClaudeState.Working },
            };
            officeDemoUntil = DateTime.Now.AddSeconds(40);
            ShowOffice();
            void At(double s, Action act) { var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(s) }; t.Tick += (o, e) => { t.Stop(); if (officeDemo != null) act(); }; t.Start(); }
            At(2.5, () => { officeDemo[1].State = ClaudeState.Waiting; officeDemo[1].Action = "Braucht deine Erlaubnis"; });
            At(5.5, () => { officeDemo[3].State = ClaudeState.Done; officeDemo[3].Action = "Fertig"; });
            At(8, () => { officeDemo[2].State = ClaudeState.Waiting; officeDemo[2].Action = "Braucht deine Erlaubnis"; });
            At(13, () => { officeDemo[1].State = ClaudeState.Working; officeDemo[1].Action = "Führt Tests aus"; });
            At(17, () => { officeDemo[2].State = ClaudeState.Working; officeDemo[2].Action = "Bearbeitet routes.ts"; });
        }

        /// <summary>Fenster eines Agenten nach vorn holen: Fenstertitel mit dem Projektnamen, sonst ein Claude-Fenster,
        /// sonst die Claude-App. (Windows verrät nicht, welches Terminal zu welcher Sitzung gehört – darum geschätzt.)</summary>
        public bool FocusAgent(OfficeAgent a)
        {
            if (a?.Session == null) return false;
            var wins = WindowList.Open(hwnd, 40);
            string p = a.Project ?? "";
            var w = (p.Length > 1 ? wins.FirstOrDefault(x => x.Title.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0) : null)
                    ?? wins.FirstOrDefault(x => x.Title.Contains("✳") || x.Title.Contains("✻") || x.Title.StartsWith("Claude", StringComparison.OrdinalIgnoreCase));
            Collapse();
            if (w != null) { WindowList.Activate(w.Handle); return true; }
            return AppActivator.Activate("Claude", null);
        }

        /// <summary>Gesprochenen oder getippten Text an einen Agenten schicken: Fenster nach vorn, einfügen, Enter.</summary>
        public async void SendToAgent(OfficeAgent a, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (a?.Session == null)
            {
                Alert("office-send", 2.5, g => { g.Glyph = OfficeActivity.Glyph; g.Accent = ClaudeTracker.Orange; g.LeftText = a == null ? "Kein Agent aktiv" : "Beispiel – nichts gesendet"; g.CompactW = 260; });
                return;
            }
            string before = null;
            try { if (Clipboard.ContainsText()) before = Clipboard.GetText(); } catch { }
            if (!FocusAgent(a)) return;
            await Task.Delay(450);
            try { Clipboard.SetText(text); } catch { return; }
            WindowList.SendPaste();
            await Task.Delay(140);
            if (Settings.OfficeAutoSend) WindowList.Key(0x0D);   // Enter
            await Task.Delay(700);
            try { if (before != null) Clipboard.SetText(before); } catch { }
        }

        /// <summary>Spracherkennung ging nicht: Windows-Spracheingabe (Win+H) ins Feld der Island und Hinweis, warum.</summary>
        public async void VoiceFallback(string why)
        {
            await Task.Delay(150);
            WindowList.WinKey(0x48);   // Win+H
            if (why == "privacy")
                Alert("office-voice", 6, g =>
                {
                    g.Banner = true; g.Glyph = ""; g.Accent = Ui.Orange;
                    g.Title = "Online-Spracherkennung ist aus";
                    g.Subtitle = "Windows-Spracheingabe springt ein · Antippen: Einstellungen";
                    g.TapAction = () => { Open("ms-settings:privacy-speech"); return true; };
                });
            else if (why == "mic")
                Alert("office-voice", 4, g => { g.Glyph = ""; g.Accent = Ui.Red; g.LeftText = "Kein Mikrofon gefunden"; g.CompactW = 250; });
        }

        // ---- Akku ----
        public void ShowBattery()
        {
            var a = activities.OfType<BatteryActivity>().FirstOrDefault() ?? new BatteryActivity(this) { Host = this };
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        // ---- Weltuhr ----
        public void ShowWorldClock()
        {
            var a = activities.OfType<WorldClockActivity>().FirstOrDefault() ?? new WorldClockActivity(this) { Host = this };
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        // ---- Microsoft To Do ----
        public void ShowTodo(bool focus = false)
        {
            var a = activities.OfType<TodoActivity>().FirstOrDefault() ?? new TodoActivity(this) { Host = this };
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
            if (focus) Dispatcher.BeginInvoke(new Action(a.FocusInput), DispatcherPriority.Loaded);
        }

        void CheckTodo()
        {
            if (!Todo.Connected || !Settings.TodoReminders) return;
            var now = DateTime.Now;
            foreach (var t in Todo.Tasks.ToList())
            {
                if (!t.Reminder.HasValue) continue;
                var r = t.Reminder.Value;
                if (now < r || (now - r).TotalMinutes > 2) continue;
                if (!calDone.Add("t|" + t.Id + "|" + r.ToString("yyyyMMddHHmm"))) continue;
                var task = t;
                Alert("todo-alert", 12, g =>
                {
                    g.Banner = true;
                    g.Glyph = TodoActivity.Glyph;
                    g.Accent = Ui.Accent;
                    g.Title = task.Title;
                    g.Subtitle = "Erinnerung · Microsoft To Do";
                    g.CompactW = 380;
                    g.TapAction = () => { ShowTodo(); return true; };
                });
                if (Settings.TodoSpeak) _ = Speaker.SpeakAsync("Erinnerung: " + task.Title + ".");
            }
        }

        void CalendarAlert(CalEvent e, string when)
        {
            string loc = string.IsNullOrEmpty(e.Location) || e.Location.Contains("http") ? "" : " · " + e.Location.Split('\n')[0];
            Alert("cal-alert", 10, g =>
            {
                g.Banner = true;
                g.Glyph = CalendarActivity.Glyph;
                g.Accent = Ui.Red;
                g.Title = e.Title;
                g.Subtitle = when + loc;
                g.CompactW = 380;
                g.Buttons.Clear();
                var link = e.Link;
                g.TapAction = link != null ? () => { Open(link); return true; } : (Func<bool>)(() => { ShowCalendar(); return true; });
            });
        }

        /// <summary>Live-Aktivität bis kurz nach Beginn: Countdown in der kleinen Island.</summary>
        void ShowCalendarCountdown(CalEvent e)
        {
            string id = "cal-" + e.Key;
            if (activities.Any(x => x.Id == id)) return;
            var g = new GenericActivity
            {
                Id = id,
                Host = this,
                Priority = 30,
                Glyph = CalendarActivity.Glyph,
                Accent = Ui.Red,
                LeftText = e.Title,
                CompactW = 300,
                Title = e.Title,
                Subtitle = e.Start.ToString("HH:mm") + "–" + e.End.ToString("HH:mm") + (string.IsNullOrEmpty(e.Location) ? "" : " · " + e.Location.Split('\n')[0]),
                RightColor = Ui.Red,
                ExpiresAt = e.Start.AddMinutes(5)
            };
            g.Ticker = x =>
            {
                double m = (e.Start - DateTime.Now).TotalMinutes;
                x.RightText = m > 0 ? "in " + Math.Max(1, (int)Math.Ceiling(m)) + " Min" : "jetzt";
            };
            if (e.Link != null)
            {
                var link = e.Link;
                g.Buttons.Add(new ActionButton("\uE714", Ui.Br(Ui.Green), () => Open(link)));
            }
            g.Buttons.Add(new ActionButton(CalendarActivity.Glyph, Ui.Br(Colors.White, 40), ShowCalendar));
            g.Ticker(g);
            Add(g);
        }

        // =================================================================
        //  KI: Gemini-Chat, Text-Drop-Zone, Texterkennung
        // =================================================================
        AiActivity AiAct => ai ??= new AiActivity(this) { Host = this };

        /// <summary>KI-Seite öffnen (focus = gleich ins Eingabefeld tippen).</summary>
        public void ShowAi(bool focus = false)
        {
            var a = AiAct;
            a.Finished = false;
            a.ExpiresAt = null;
            if (!activities.Contains(a)) Add(a);
            if (expandedAct != a) Expand(a);
            lastActive = DateTime.Now;
            if (focus) Dispatcher.BeginInvoke(new Action(a.FocusInput), DispatcherPriority.Loaded);
        }

        public void CloseAi()
        {
            if (expandedAct is AiActivity) Collapse();
            else EndTyping(true);
        }

        // ---- Tippen: die Island ist sonst ein Fenster, das nie den Fokus bekommt ----
        bool typing;
        IntPtr typingPrev;
        public bool IsTyping => typing;

        public void BeginTyping(TextBox tb)
        {
            if (!typing)
            {
                typingPrev = AiNative.GetForegroundWindow();
                AiNative.SetNoActivate(hwnd, false);
                typing = true;
            }
            AiNative.SetForegroundWindow(hwnd);
            Activate();
            tb.Focus();
            Keyboard.Focus(tb);
        }

        /// <summary>Tippen beenden. restore = vorheriges Fenster wieder nach vorn (nur wenn wir noch vorne sind).</summary>
        public void EndTyping(bool restore)
        {
            if (!typing) return;
            typing = false;
            bool weAreFront = AiNative.GetForegroundWindow() == hwnd;
            AiNative.SetNoActivate(hwnd, true);
            Keyboard.ClearFocus();
            if (restore && weAreFront && typingPrev != IntPtr.Zero && typingPrev != hwnd) AiNative.SetForegroundWindow(typingPrev);
            typingPrev = IntPtr.Zero;
        }

        /// <summary>Bildschirm einfrieren → Bereich wählen → Text erkennen → in der Island zeigen.</summary>
        public async void StartOcr()
        {
            if (ocrRunning) return;
            ocrRunning = true;
            try
            {
                Collapse();
                double op = Opacity;
                Opacity = 0;                      // Island nicht mit aufnehmen
                await Task.Delay(180);
                System.Windows.Media.Imaging.BitmapSource shot;
                try { shot = ScreenOcr.CapturePrimary(); }
                finally { Opacity = op; }
                var region = await ScreenOcr.PickRegionAsync(shot);
                if (region == null) return;
                AiAct.ShowBusy("Text wird erkannt …");
                string text;
                try { text = await ScreenOcr.RecognizeAsync(region); }
                catch (Exception ex) { AiAct.ShowResult("Texterkennung", ex.Message, false); return; }
                if (string.IsNullOrWhiteSpace(text)) AiAct.ShowResult("Texterkennung", "Im Bereich wurde kein Text gefunden.", false);
                else
                {
                    try { Clipboard.SetText(text); } catch { }
                    AiAct.ShowResult("Erkannter Text · kopiert", text, true);
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            finally { ocrRunning = false; }
        }
        bool ocrRunning;

        // ---- Text auf die Island ziehen ----
        DispatcherTimer dragLeaveTimer;
        bool dragOpened;

        void HookDragDrop()
        {
            AllowDrop = true;
            pill.AllowDrop = true;
            dragLeaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
            dragLeaveTimer.Tick += (s, e) =>
            {
                dragLeaveTimer.Stop();
                if (CursorOver(pill)) return;
                EndObsidianHint();
                if (shelfDrag) { shelfDrag = false; ShelfAct().EndDrop(); if (dragOpened && expandedAct is ShelfActivity) Collapse(); }
                ai?.EndDrop();
                if (dragOpened && expandedAct is AiActivity) Collapse();
                dragOpened = false;
            };
            DragEnter += (s, e) =>
            {
                if (Shelf.DraggingOut) { e.Effects = DragDropEffects.None; return; }   // aus der eigenen Ablage herausgezogen
                // Ablage: Dateien und Bilder immer, Text nur ohne KI-Drop-Zone (dort gibt es die Aktionen für Text)
                bool bmp = false;
                try { bmp = e.Data.GetDataPresent(DataFormats.Bitmap); } catch { }
                shelfDrag = Settings.ShelfDrop && (HasFiles(e.Data) || bmp || (!Settings.AiEnabled && AiActivity.HasText(e.Data)));
                if (shelfDrag)
                {
                    e.Effects = DragDropEffects.Copy;
                    dragLeaveTimer.Stop();
                    lastActive = DateTime.Now;
                    if (!(expandedAct is ShelfActivity)) dragOpened = true;
                    ShowShelf();
                    ShelfAct().Tools = Settings.DropTools && HasFiles(e.Data);   // Teilen · Umwandeln (Werkzeuge.cs)
                    ShelfAct().Phone = Settings.PhoneShare && HasFiles(e.Data);   // Aufs Handy (Extras.cs)
                    ShelfAct().BeginDrop(Settings.ObsidianEnabled && Obsidian.VaultPath(Settings) != null);
                    return;
                }
                // Dateien immer, Text nur ohne KI-Drop-Zone → direkt in Obsidian (sonst dort als eigene Karte)
                bool files = HasFiles(e.Data), text = AiActivity.HasText(e.Data);
                obsDrag = (files || (text && !Settings.AiEnabled)) && Settings.ObsidianEnabled && Obsidian.VaultPath(Settings) != null;
                if (obsDrag)
                {
                    e.Effects = DragDropEffects.Copy;
                    dragLeaveTimer.Stop();
                    lastActive = DateTime.Now;
                    ShowObsidianHint();
                    return;
                }
                if (!Settings.AiEnabled || !AiActivity.HasText(e.Data)) { e.Effects = DragDropEffects.None; return; }
                e.Effects = DragDropEffects.Copy;
                dragLeaveTimer.Stop();
                lastActive = DateTime.Now;
                if (!(expandedAct is AiActivity)) dragOpened = true;
                ShowAi();
                AiAct.BeginDrop();
            };
            DragOver += (s, e) =>
            {
                if (shelfDrag) { e.Effects = DragDropEffects.Copy; e.Handled = true; dragLeaveTimer.Stop(); return; }
                if (obsDrag) { e.Effects = DragDropEffects.Copy; e.Handled = true; dragLeaveTimer.Stop(); return; }
                if (!Settings.AiEnabled || !AiActivity.HasText(e.Data)) { e.Effects = DragDropEffects.None; e.Handled = true; return; }
                e.Effects = DragDropEffects.Copy;
                e.Handled = true;
                dragLeaveTimer.Stop();
            };
            DragLeave += (s, e) => dragLeaveTimer.Start();
            Drop += (s, e) =>
            {
                // nicht auf eine der vier Karten fallen gelassen → Text zeigen, Aktion per Chip wählen
                dragLeaveTimer.Stop();
                dragOpened = false;
                if (shelfDrag)
                {
                    shelfDrag = false;
                    var sa = ShelfAct();
                    bool toObs = sa.ObsidianZone != null && CursorOver(sa.ObsidianZone);
                    string tool = sa.ShareZone != null && CursorOver(sa.ShareZone) ? "share" : sa.ConvertZone != null && CursorOver(sa.ConvertZone) ? "convert" : sa.PhoneZone != null && CursorOver(sa.PhoneZone) ? "phone" : null;
                    sa.EndDrop();
                    if (toObs) { SaveToObsidian(e.Data); return; }
                    if (tool != null && DropTool(tool, e.Data)) return;   // Werkzeuge.cs
                    if (Shelf.AddData(e.Data) != null) { Celebrate(ShelfActivity.Tint, "copy"); ShowShelf(); }
                    return;
                }
                if (obsDrag) { obsDrag = false; SaveToObsidian(e.Data); return; }
                var t = AiActivity.DroppedText(e.Data);
                if (string.IsNullOrWhiteSpace(t)) { ai?.EndDrop(); return; }
                AiAct.ShowResult("Text", t, true);
            };
        }

        bool obsDrag, shelfDrag;
        GenericActivity obsHint;

        static bool HasFiles(IDataObject d)
        {
            try { return d.GetDataPresent(DataFormats.FileDrop); } catch { return false; }
        }

        void ShowObsidianHint()
        {
            if (obsHint != null && !obsHint.Finished) return;
            string vault = Obsidian.VaultPath(Settings);
            string note = vault == null ? "" : System.IO.Path.GetFileNameWithoutExtension(Obsidian.NoteRelPath(Settings, vault).TrimEnd('/'));
            obsHint = Alert("obs-drop", 30, g =>
            {
                g.Glyph = "";
                g.Accent = Obsidian.Purple;
                g.LeftText = "Loslassen → Obsidian";
                g.RightText = note;
                g.CompactW = 300;
            });
        }

        void EndObsidianHint()
        {
            if (obsHint == null) return;
            obsHint.Finished = true;
            obsHint = null;
            obsDrag = false;
            Relayout();
        }

        /// <summary>Gezogenen Text / Link / Dateien in die Obsidian-Notiz schreiben und kurz bestätigen.</summary>
        public void SaveToObsidian(IDataObject d)
        {
            EndObsidianHint();
            string note = null, what = "Text";
            try
            {
                if (HasFiles(d) && d.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
                {
                    note = Obsidian.AddFiles(Settings, files);
                    what = files.Length == 1 ? System.IO.Path.GetFileName(files[0]) : files.Length + " Dateien";
                }
                else
                {
                    var t = AiActivity.DroppedText(d);
                    note = Obsidian.AddText(Settings, t);
                    if (t != null && Uri.TryCreate(t.Trim(), UriKind.Absolute, out _)) what = "Link";
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            bool ok = note != null;
            if (ok) Celebrate(Obsidian.Purple, "obsidian");
            Alert("obs-done", ok ? 4 : 5, g =>
            {
                g.Banner = true;
                g.Glyph = ok ? "" : "";
                g.Accent = ok ? Obsidian.Purple : Ui.Orange;
                g.Title = ok ? what + " gespeichert" : "Nicht gespeichert";
                g.Subtitle = ok ? "Obsidian · " + note : "Vault nicht gefunden oder Datei gesperrt";
                g.TapAction = () => { Obsidian.OpenNote(Settings); g.Finished = true; Relayout(); return true; };
            });
        }

        static class AiNative
        {
            [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
            [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
            [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
            [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr pid);
            [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool attach);
            [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
            [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);

            /// <summary>Fenster sicher nach vorn holen, auch wenn gerade eine andere App vorne ist (Eingabe kurz koppeln).</summary>
            public static void ForceForeground(IntPtr h)
            {
                if (h == IntPtr.Zero) return;
                if (IsIconic(h)) ShowWindow(h, 9);
                uint fg = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero), me = GetCurrentThreadId();
                bool att = fg != 0 && fg != me && AttachThreadInput(me, fg, true);
                try { SetForegroundWindow(h); }
                finally { if (att) AttachThreadInput(me, fg, false); }
            }
            [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
            [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);

            public static void SetNoActivate(IntPtr h, bool on)
            {
                if (h == IntPtr.Zero) return;
                const int GWL_EXSTYLE = -20;
                const long WS_EX_NOACTIVATE = 0x08000000;
                long ex = (long)GetWindowLongPtr(h, GWL_EXSTYLE);
                ex = on ? ex | WS_EX_NOACTIVATE : ex & ~WS_EX_NOACTIVATE;
                SetWindowLongPtr(h, GWL_EXSTYLE, new IntPtr(ex));
            }
        }

        /// <summary>Eigene Widget-Seite öffnen.</summary>
        public void ShowWidgetPage(string id)
        {
            var a = activities.OfType<WidgetPageActivity>().FirstOrDefault(x => x.PageId == id) ?? new WidgetPageActivity(this, id);
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        /// <summary>„Mehr“ in der Übersicht: alle Funktionen als Menü.</summary>
        public void ShowAllFunctions()
        {
            var cm = new ContextMenu();
            foreach (var t in DashTiles.All)
            {
                var tile = t;
                cm.Items.Add(MItem(tile.Label, () => tile.Run(this)));
            }
            cm.Items.Add(new Separator());
            cm.Items.Add(MItem("Seiten & Widgets bearbeiten …", () => OpenSetup("pages")));
            OpenMenu(cm);
        }

        /// <summary>Demo-Modus (API /demo): keine Medien-Titel/-Cover, z. B. für Bildschirmaufnahmen.</summary>
        public static bool Demo;

        string CurrentPageKey() => PageKeyOf(expandedAct);

        /// <summary>Offene Seite neu aufbauen (z. B. nach Änderung von Schrift oder Stil).</summary>
        public void RefreshPage() { pageCache.Clear(); if (expandedAct != null) Rebuild(expandedAct); }

        /// <summary>Schrift-Faktor einer Seite: eigene Einstellung der Seite, sonst die allgemeine (Einstellungen → Seiten).</summary>
        public double PageFontFor(Activity a)
        {
            var key = PageKeyOf(a);
            double f = key != null && Settings.PageLooks != null && Settings.PageLooks.TryGetValue(key, out var l) && l.Font > 0 ? l.Font : Settings.PageFont;
            return Math.Max(0.8, Math.Min(1.8, f <= 0 ? 1 : f));
        }

        /// <summary>Seite aufgeräumt zeigen (weniger Einzelheiten, dafür größer)?</summary>
        public bool CleanPage(Activity a)
        {
            var key = PageKeyOf(a);
            string st = key != null && Settings.PageLooks != null && Settings.PageLooks.TryGetValue(key, out var l) && !string.IsNullOrEmpty(l.Style) ? l.Style : Settings.PageStyle;
            return st != "full";
        }

        string PageKeyOf(Activity a)
        {
            if (a == null) return null;
            if (a == dashboard) return "dashboard";
            if (a is MediaActivity || a is SpotifyActivity || a is SpotifyListActivity) return "player";
            if (a is ShortcutsActivity) return "shortcuts";
            if (a is AppSwitcherActivity) return "apps";
            if (a is ClipboardActivity) return "clipboard";
            if (a is SoundActivity) return "sound";
            if (a is BrightnessActivity) return "brightness";
            if (a is DownloadsActivity) return "downloads";
            if (a is AirPodsActivity || a is BluetoothActivity || a is HeadphonesActivity) return "bluetooth";
            if (a is WidgetPageActivity w) return "w:" + w.PageId;
            if (a is AiActivity) return "ai";
            if (a is CalendarActivity) return "calendar";
            if (a is TodoActivity) return "todo";
            if (a is NoteActivity) return "note";
            if (a is ShelfActivity) return "shelf";
            if (a is WorldClockActivity) return "worldclock";
            if (a is BatteryActivity) return "battery";
            if (a is GitHubActivity) return "github";
            if (a is SystemActivity) return "system";
            if (a is OfficeActivity) return "office";
            if (a is WeatherActivity) return "weather";
            if (ToolKeyOf(a) is string tk) return tk;   // Werkzeuge.cs
            return "live:" + a.Id;
        }

        void SwipePage(int dir)
        {
            var keys = PageKeys();
            int i = CurrentPageIndex(keys);
            if (keys.Count < 2)
            {
                // nur eine Seite: kurz federn
                pillShift.BeginAnimation(TranslateTransform.XProperty, null);
                pillShift.X = -dir * 14;
                SpringBack();
                return;
            }
            int j = WrapIndex(i + dir, keys.Count);   // im Kreis: hinter der letzten Seite kommt die erste
            slideDir = dir;
            try { OpenPage(keys[j]); }
            finally { slideDir = 0; }
        }

        void OpenPage(string key)
        {
            switch (key)
            {
                case "dashboard": Expand(dashboard); break;
                case "player": ShowPlayer(); break;
                case "shortcuts": ShowShortcuts(); break;
                case "apps": ShowApps(); break;
                case "clipboard": ShowClipboardHistory(); break;
                case "messages": ShowMessageHistory(); break;
                case "sound": ShowSound(); break;
                case "brightness": ShowBrightness(); break;
                case "downloads": ShowDownloads(); break;
                case "ai": ShowAi(); break;
                case "calendar": ShowCalendar(); break;
                case "todo": ShowTodo(); break;
                case "note": ShowNote(); break;
                case "shelf": ShowShelf(); break;
                case "worldclock": ShowWorldClock(); break;
                case "battery": ShowBattery(); break;
                case "github": ShowGitHub(); break;
                case "system": ShowSystem(); break;
                case "office": ShowOffice(); break;
                case "weather": ShowWeather(); break;
                case "airpods":
                case "bluetooth": ShowBluetooth(); break;
                default:
                    if (OpenToolPage(key)) break;   // Werkzeuge.cs
                    if (key.StartsWith("w:")) { ShowWidgetPage(key.Substring(2)); break; }
                    var a = activities.FirstOrDefault(x => "live:" + x.Id == key);
                    if (a != null) Expand(a);
                    break;
            }
        }

        /// <summary>
        /// Oben in der großen Island: kleine Symbole für jede Seite (die aktuelle hell hinterlegt).
        /// Antippen springt direkt zur Seite.
        /// </summary>
        void AddPageDots(Grid wrap, int columns)
        {
            var keys = PageKeys();
            if (keys.Count < 2) return;
            int idx = keys.IndexOf(CurrentPageKey() ?? "");
            var nav = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 2, 0, 0)
            };
            for (int i = 0; i < keys.Count; i++)
            {
                int at = i;
                string key = keys[i];
                bool cur = i == idx;
                UIElement icon;
                string g = PageGlyph(key);
                var liveAct = key.StartsWith("live:") ? activities.FirstOrDefault(x => "live:" + x.Id == key) : null;
                // entweder alle Symbole farbig oder alle weiß (Einstellungen → Allgemein)
                // Pro: alle Symbole schlicht grau, die aktive Seite weiß mit Punkt darunter (kein Hintergrund)
                bool pro = Ui.Pro;
                bool colored = Settings.NavIconsColor && !pro;
                double op = cur ? 1 : pro ? 1 : colored ? 0.6 : 0.45;
                Color? mono = colored ? (Color?)null : pro && !cur ? Ui.ProIcon : Colors.White;
                Color tint = colored ? PageColor(key, liveAct) : pro && !cur ? Ui.ProIcon : Colors.White;
                var brush = Ui.Br(tint, (byte)(op * 255));
                double gs = pro ? 12 : 13;
                if (liveAct is ClaudeActivity) icon = Logos.Claude(pro ? 14 : 15, op, mono);
                else if (liveAct is DiscordVoiceActivity) icon = Logos.Discord(pro ? 15 : 16, op, mono);
                else if (liveAct is TeamsActivity) icon = Logos.Teams(pro ? 15 : 16, op, mono);
                else if (liveAct is CiActivity || key == "github") icon = Logos.GitHub(pro ? 13 : 14, op, mono);
                else if (liveAct is FocusActivity || liveAct is FocusSummaryActivity) icon = Ui.Glyph(FocusActivity.Glyph, gs, brush);
                else if (g != null) icon = Ui.Glyph(g, gs, brush);
                else icon = new System.Windows.Shapes.Ellipse { Width = 6.5, Height = 6.5, Fill = brush };
                if (pro)
                {
                    // Punkt unter dem aktiven Symbol
                    var stackIcon = new Grid();
                    if (icon is FrameworkElement ife) { ife.HorizontalAlignment = HorizontalAlignment.Center; ife.VerticalAlignment = VerticalAlignment.Center; ife.Margin = new Thickness(0, 0, 0, 6); }
                    stackIcon.Children.Add(icon);
                    if (cur) stackIcon.Children.Add(new System.Windows.Shapes.Ellipse
                    {
                        Width = 3.5, Height = 3.5, Fill = Brushes.White,
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom
                    });
                    icon = stackIcon;
                }
                var cell = new Border
                {
                    Child = icon,
                    Height = pro ? 25 : 21,   // Pro: Platz für den Punkt unter dem Symbol
                    MinWidth = 25,
                    Padding = new Thickness(6, 0, 6, 0),
                    Margin = new Thickness(1, 0, 1, 0),
                    CornerRadius = new CornerRadius(10.5),
                    Background = cur && !pro ? Ui.Br(Colors.White, 38) : Brushes.Transparent,
                    Cursor = cur ? null : Cursors.Hand,
                    ToolTip = PageTitle(key)
                };
                if (icon is FrameworkElement fe) { fe.HorizontalAlignment = HorizontalAlignment.Center; fe.VerticalAlignment = VerticalAlignment.Center; }
                if (!cur)
                {
                    cell.MouseEnter += (s, e) => cell.Background = Ui.Br(Colors.White, (byte)(pro ? 16 : 22));
                    cell.MouseLeave += (s, e) => cell.Background = Brushes.Transparent;
                }
                Ui.Pressable(cell, 0.88);
                cell.MouseLeftButtonDown += (s, e) => e.Handled = true;
                cell.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    if (at == idx) return;
                    slideDir = at > idx ? 1 : -1;
                    try { OpenPage(key); } catch (Exception ex) { Program.Log(ex); }
                    finally { slideDir = 0; }
                };
                nav.Children.Add(cell);
            }
            Grid.SetRowSpan(nav, 2);
            if (columns > 1) Grid.SetColumnSpan(nav, columns);
            // feine Linie unter den Symbolen: trennt die Leiste ruhig vom Inhalt
            var line = new Border
            {
                Height = 1,
                Background = Ui.Br(Colors.White, 20),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(26, 30, 26, 0),
                IsHitTestVisible = false
            };
            Grid.SetRowSpan(line, 2);
            if (columns > 1) Grid.SetColumnSpan(line, columns);
            wrap.Children.Add(line);
            wrap.Children.Add(nav);
        }

        /// <summary>Farbe eines Seitensymbols (wie die Kacheln der Übersicht).</summary>
        static Color PageColor(string key, Activity live)
        {
            switch (key)
            {
                case "dashboard": return Ui.Blue;
                case "player": return Ui.SpotifyAccent;
                case "bluetooth": return Ui.Blue;
                case "sound": return Ui.Pink;
                case "brightness": return Ui.Yellow;
                case "downloads": return Ui.Blue;
                case "clipboard": return Ui.Teal;
                case "messages": return Ui.Blue;
                case "shortcuts": return Ui.Purple;
                case "apps": return Ui.Blue;
                case "ai": return Ui.Purple;
                case "calendar": return Ui.Red;
                case "todo": return Ui.Blue;
                case "note": return Ui.Yellow;
                case "shelf": return ShelfActivity.Tint;
                case "worldclock": return Ui.Orange;
                case "battery": return Ui.Green;
                case "github": return Ui.WhiteC;
                case "system": return SystemActivity.Tint;
                case "office": return ClaudeTracker.Orange;
                case "weather": return Ui.Teal;
            }
            if (ToolPage(key) is { } tpc) return tpc.Color;   // Werkzeuge.cs
            if (key.StartsWith("w:")) return Ui.Teal;
            if (live is ClaudeActivity) return ClaudeActivity.DoneColor();
            if (live is DiscordVoiceActivity) return Logos.DiscordBlurple;
            if (live is TeamsActivity) return Logos.TeamsPurple;
            if (live is GenericActivity ga) return ga.Accent;
            if (live is TimerActivity) return Ui.Orange;
            if (live is FocusActivity) return FocusActivity.Tint;
            if (live is CiActivity) return Color.FromRgb(0xD2, 0x99, 0x22);
            return Ui.WhiteC;
        }

        // =================================================================
        //  „Fertig“-Animation (Claude fertig, Timer abgelaufen, Download fertig)
        // =================================================================
        Grid pillStackRef;

        /// <summary>Ereignisse mit Animation (einzeln an-/abschaltbar unter Einstellungen → Animationen).</summary>
        public static readonly (string Key, string Name, Color Color)[] AnimEvents =
        {
            ("claude",   "Claude ist fertig",       Logos.ClaudeOrange),
            ("timer",    "Timer abgelaufen",        Ui.Orange),
            ("download", "Download / Spiel fertig", Ui.Green),
            ("copy",     "Kopieren",                Ui.Teal),
            ("message",  "Neue Nachricht",          Ui.Blue),
            ("device",   "Gerät verbunden",         Ui.Purple),
            ("batcrit",  "Akku fast leer (5 %)",    Ui.Red),
            ("powermode", "Energiemodus / Energiesparen", Ui.Blue),
            ("monitor",  "Bildschirm verbunden",    Ui.Blue),
            ("radio",    "Flugmodus / Bluetooth",   Ui.Orange),
        };

        /// <summary>Animationsart „App im Vordergrund“ für dieses Ereignis an?</summary>
        bool SpotlightOn(string evt) => AnimParts(evt).Contains("app") && !fsHidden && !Ui.ReduceMotion;

        /// <summary>Teile einer Animation, frei kombinierbar: app, glow (Licht), bounce (Hüpfen).
        /// Alte Einzelwerte werden übersetzt (appglow = App + Licht, both = Licht + Hüpfen).</summary>
        public static HashSet<string> ParseAnim(string m)
        {
            var set = new HashSet<string>();
            switch (m ?? "off")
            {
                case "off": case "": return set;
                case "appglow": set.Add("app"); set.Add("glow"); return set;
                case "both": set.Add("glow"); set.Add("bounce"); return set;
            }
            foreach (var p in m.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                if (p == "app" || p == "glow" || p == "bounce") set.Add(p);
            return set;
        }

        public HashSet<string> AnimParts(string evt) => ParseAnim(AnimMode(evt));

        /// <summary>Gewählte Animation für ein Ereignis (Einstellungen → Animationen).</summary>
        public string AnimMode(string evt) =>
            evt != null && Settings.AnimModes != null && Settings.AnimModes.TryGetValue(evt, out var m) ? m ?? "off" : "off";

        /// <summary>Island wird länger: großes App-Symbol, daneben der Inhalt (springt hinein, gleitet nach).</summary>
        /// <summary>Spotlight für ein Ereignis: nimmt die eigene Farbe aus den Einstellungen (Symbol, Leuchten).</summary>
        public void SpotlightE(string evt, Func<FrameworkElement> icon, Color c, string title, string sub, double seconds = 3.5, Func<bool> tap = null, Color? titleColor = null)
        {
            if (HasEventColor(evt))
            {
                var col = EventColor(evt, c);
                var baseIcon = icon;
                c = col;
                icon = () =>
                {
                    var el = baseIcon();
                    if (el is TextBlock tb && tb.FontFamily != Ui.EmojiFont) tb.Foreground = Ui.Br(col);
                    return el;
                };
            }
            Spotlight(icon, c, title, sub, seconds, tap, evt, titleColor);
            var parts = AnimParts(evt);
            bool glow = parts.Contains("glow"), hop = parts.Contains("bounce");
            if ((glow || hop) && !Ui.ReduceMotion)
            {
                // App + Licht / Hüpfen: erst die Island strecken, dann läuft das Licht bzw. federt sie
                var col = c;
                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(tucked ? TuckMs + 320 : 320) };
                var gs = GlowStyleFor(evt);
                t.Tick += (s2, e2) => { t.Stop(); if (glow) Glow(col, gs); if (hop) Bounce(); };
                t.Start();
            }
        }

        public void Spotlight(Func<FrameworkElement> icon, Color c, string title, string sub, double seconds = 3.5, Func<bool> tap = null, string category = null, Color? titleColor = null)
        {
            // die große Ansicht schließt Relayout, sobald die Meldung wirklich erscheint (DropExpanded) – nicht schon hier,
            // denn sie kann in der Warteschlange landen
            var s = new SpotlightActivity(icon, c, title, sub, seconds, tap) { Host = this, Category = category, TitleColor = titleColor };
            s.Id = "spotlight-" + (category ?? "other");   // eigene Kennung pro Art → stellen sich an statt sich zu ersetzen
            if (category == "claude") s.ReserveRight = 26;  // rechte Ecke für das ✓ aus dem Kreis (mit Luft zum Rand)
            Add(s);
            if (!Ui.Clean) foreach (var cat in catViews.Concat(stripCats)) cat.Hop();   // Clean: Katzen bleiben ruhig
        }

        /// <summary>Claude-Logo in der eingestellten Farbe (das ✓ sitzt rechts in der Ecke, siehe UpdateDoneCheck).</summary>
        static FrameworkElement ClaudeDoneIcon()
        {
            var g = new Grid { Width = 28, Height = 28 };
            var col = ClaudeActivity.DoneColor();   // eingestellte Farbe für „Claude ist fertig“
            var logo = Logos.Claude(22, 1, col);
            logo.HorizontalAlignment = HorizontalAlignment.Center;
            logo.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(logo);
            return g;
        }

        /// <summary>Claude ist fertig: App im Vordergrund oder die gewählte Animation.</summary>
        public void ClaudeFinished(ClaudeActivity a)
        {
            if (SpotlightOn("claude"))
            {
                string sub = (string.IsNullOrEmpty(a.Project) ? "" : a.Project + " · ") + "nach " + ClaudeActivity.Dur(a.DoneAfter);
                SpotlightE("claude", ClaudeDoneIcon, Logos.ClaudeOrange, "Claude ist fertig", sub, 4.5,
                          () => { pinnedId = a.Id; a.ExpiresAt = DateTime.Now.AddSeconds(30); Relayout(); return true; }, ClaudeActivity.DoneColor());
            }
            else Celebrate(Logos.ClaudeOrange, "claude");
        }

        /// <summary>
        /// Vorschau eines Hinweis-Designs (Einstellungen → Hinweise) – unabhängig von der Animation pro Ereignis,
        /// damit man das gewählte Design immer sieht: Claude (Kurz-Meldung), Gerät und Nachricht (Banner).
        /// </summary>
        public void PreviewAlert(string kind)
        {
            switch (kind)
            {
                case "claude":
                    SpotlightE("claude", ClaudeDoneIcon, Logos.ClaudeOrange, "Claude ist fertig", "Dyamicisland+ · nach 3:12", 4.5, null, ClaudeActivity.DoneColor());
                    break;
                case "device":
                    ShowDeviceAlert("bt-preview", "\uE7F6", "soundcore Q20i", "Verbunden · Akku 80 %", 0.8, BatteryColor(80));
                    break;
                default:
                    ShowMessage("Vorschau", "Luca", "Kommst du heute noch online?", null, null);
                    break;
            }
        }

        /// <summary>Vorschau „Licht nach Akkustand“: Kopfhörer verbinden sich mit diesem Akkustand.</summary>
        public void PreviewBatteryGlow(int pct) =>
            ShowDeviceAlert("bt-preview", "", "Kopfhörer", $"Verbunden · Akku {pct} %", pct / 100.0, BatteryColor(pct));

        // ---------------------------------------------------------------
        //  Alle Animationen nacheinander (Einstellungen › Animationen › „Alle abspielen“)
        // ---------------------------------------------------------------
        DispatcherTimer animTour;
        int animTourStep;

        /// <summary>Läuft gerade die Vorführung aller Animationen?</summary>
        public bool AnimTourRunning => animTour != null;
        public int AnimTourCount => AnimTourSteps().Count;
        /// <summary>Fortschritt für die Einstellungen: Schritt (ab 1), Anzahl, Name – (0, n, null) = fertig/abgebrochen.</summary>
        public event Action<int, int, string> AnimTourProgress;

        /// <summary>Die Schritte der Vorführung: Name, Dauer bis zum nächsten Schritt (s), was gezeigt wird.
        /// Läuft in der aktuellen Form (Island, Notch, Ecken-Notch) und mit den aktuellen Einstellungen.</summary>
        List<(string Name, double Secs, Action Run)> AnimTourSteps() => new List<(string, double, Action)>
        {
            ("Licht: Umlauf", 3.4, () => Glow(Ui.Accent, "orbit")),
            ("Licht: Schein", 2.0, () => Glow(Ui.Accent, "halo")),
            ("Licht: Glanz", 1.6, () => Glow(Ui.Accent, "shine")),
            ("Licht: Rahmen", 2.0, () => Glow(Ui.Accent, "ring")),
            ("Hüpfen", 1.4, Bounce),
            ("Licht + Hüpfen", 3.4, () => Celebrate(Ui.Accent, null, true, "glow,bounce")),
            ("Claude ist fertig", 5.5, () => PreviewAlert("claude")),
            ("Gerät verbunden", 4.5, () => PreviewAlert("device")),
            ("Nachricht", 4.5, () => PreviewAlert("message")),
            ("Timer abgelaufen", 4.5, () => TestEvent("timer", EventColor("timer", Ui.Orange))),
            ("Download fertig", 4.5, () => TestEvent("download", EventColor("download", Ui.Green))),
            ("Kopiert", 3.5, () => TestEvent("copy", EventColor("copy", Ui.Teal))),
            ("Aufladen", 5.0, () => ShowChargingAlert(true, 78)),
            ("Akku voll", 4.5, () => ShowBatteryFullAlert(Settings.BatteryFullAt)),
            ("Akkubetrieb", 4.0, () => ShowChargingAlert(false, 78)),
            ("Licht nach Akkustand", 4.5, () => PreviewBatteryGlow(20)),
            ("WLAN verbunden", 4.0, () => ShowWifiAlert("Mein WLAN")),
            ("Akku kritisch", 8.5, () => ShowBatteryCritical(true)),
            ("Energiemodus", 4.5, () => ShowPowerModeAlert("performance", "balanced")),
            ("Energiesparen", 4.5, () => ShowEnergySaverAlert(true)),
            ("Bildschirm verbunden", 4.5, () => ShowMonitorAlert(true)),
            ("Flugmodus", 4.5, () => ShowAirplaneAlert(true)),
            ("Bluetooth aus", 4.5, () => ShowBluetoothRadioAlert(false)),
        };

        // ---- Test für den Clean-Modus (Einstellungen › Animationen › Stil) ----
        DispatcherTimer cleanDemo;

        /// <summary>Beispiel in einem Stil vorführen, ohne die Einstellung zu ändern: clean = Clean-Modus, sonst Standard.
        /// Hinweis mit Licht und Hüpfer, danach eine Laptop-Animation; nach gut 7 s gilt wieder die Einstellung.</summary>
        public void TestAnimStyle(bool clean)
        {
            cleanDemo?.Stop();
            Ui.Clean = clean;
            lastActive = DateTime.Now;
            if (tucked) SetTucked(false);
            int step = 0;
            cleanDemo = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(10) };
            cleanDemo.Tick += (s, e) =>
            {
                var t = cleanDemo;
                if (t == null) return;
                try
                {
                    switch (step++)
                    {
                        case 0:   // großer Hinweis mit Licht und Hüpfer
                            SpotlightE("download", () => Ui.Glyph("", 18, Ui.Br(Ui.Green)), Ui.Green, clean ? "Clean" : "Standard", "So sehen Hinweise in diesem Stil aus", 3.2);
                            Glow(Ui.Accent, "orbit");
                            t.Interval = TimeSpan.FromMilliseconds(380); break;
                        case 1: Bounce(); t.Interval = TimeSpan.FromMilliseconds(3700); break;
                        case 2:   // bewegtes Symbol + Rahmen
                            ShowMonitorAlert(true);
                            t.Interval = TimeSpan.FromMilliseconds(3600); break;
                        default:
                            t.Stop(); cleanDemo = null;
                            Ui.Clean = Settings.CleanAnim;
                            return;
                    }
                }
                catch (Exception ex) { Program.Log(ex); }
            };
            cleanDemo.Start();
        }

        /// <summary>Alle Animationen nacheinander abspielen – erneut aufrufen bricht ab.</summary>
        public void PlayAllAnimations()
        {
            if (animTour != null) { StopAnimationTour(); return; }
            var steps = AnimTourSteps();
            animTourStep = 0;
            lastActive = DateTime.Now;
            animTour = new DispatcherTimer();
            DateTime minUntil = DateTime.MinValue, idleSince = DateTime.MinValue;
            void Next()
            {
                if (animTour == null) return;
                if (animTourStep >= steps.Count) { StopAnimationTour(); return; }
                var (name, secs, run) = steps[animTourStep++];
                lastActive = DateTime.Now;
                if (tucked) SetTucked(false);
                try { run(); } catch (Exception ex) { Program.Log(ex); }
                AnimTourProgress?.Invoke(animTourStep, steps.Count, name);
                // Mindestzeit, danach warten, bis Hinweis, Licht und Hüpfer wirklich fertig sind (höchstens 12 s länger) –
                // sonst schieben sich die Schritte ineinander und brechen sich gegenseitig ab
                minUntil = DateTime.Now.AddSeconds(Math.Max(1.2, secs - 1.5));
                idleSince = DateTime.MinValue;
                animTour.Interval = TimeSpan.FromMilliseconds(200);
                animTour.Start();
            }
            animTour.Tick += (s, e) =>
            {
                var now = DateTime.Now;
                if (now < minUntil) return;
                bool busy = AnimBusy() && now < minUntil.AddSeconds(12);
                if (busy) { idleSince = DateTime.MinValue; return; }
                if (idleSince == DateTime.MinValue) idleSince = now;
                if ((now - idleSince).TotalMilliseconds < 450) return;   // kurze Pause zwischen zwei Schritten
                animTour.Stop();
                Next();
            };
            Next();
        }

        /// <summary>Läuft gerade noch etwas Sichtbares? (Hinweis, wartender Hinweis, Licht, Hüpfer, Größenänderung)</summary>
        bool AnimBusy()
        {
            var now = DateTime.Now;
            if (alertQueue.Count > 0) return true;
            if (activities.Any(x => x.IsAlert && !Transient(x) && !x.Finished && (!x.ExpiresAt.HasValue || x.ExpiresAt > now))) return true;
            if (GlowRunning || fxUntil > now || fxWait != null) return true;
            return false;
        }

        public void StopAnimationTour()
        {
            if (animTour == null) return;
            animTour.Stop();
            animTour = null;
            AnimTourProgress?.Invoke(0, AnimTourSteps().Count, null);
        }

        /// <summary>
        /// „Alle Test-Animationen stoppen“ (Einstellungen › Animationen und Hinweise, Demo-Menü, <c>/test?event=stopall</c>):
        /// beendet die Vorführung, den Stil-Test, wartende und sichtbare Hinweise, Demos, Licht, Hüpfer,
        /// die Pille am Rand und die Notch-Vorschau – Musik, Timer und andere dauerhafte Aktivitäten bleiben.
        /// </summary>
        public void StopAllTestAnimations()
        {
            StopAnimationTour();
            if (cleanDemo != null) { cleanDemo.Stop(); cleanDemo = null; }
            StopProDemo();
            Ui.Clean = Settings.CleanAnim;
            // Hinweise: Warteschlange leeren, sichtbare und Demos beenden
            alertQueue.Clear();
            ClearAlertStack();
            StopFocus(false);
            Media.StopFake();
            foreach (var ci in activities.OfType<CiActivity>().ToList()) ci.Finished = true;
            foreach (var a in activities.Where(x => x.IsAlert || (x.Id ?? "").StartsWith("demo")).ToList()) a.Finished = true;
            // Licht kurz ausblenden
            if (pillStackRef != null)
                foreach (var g in activeGlows.ToList())
                {
                    var gone = g;
                    var f = new DoubleAnimation(0, TimeSpan.FromMilliseconds(160));
                    f.Completed += (s, e) => pillStackRef.Children.Remove(gone);
                    gone.BeginAnimation(OpacityProperty, f);
                }
            activeGlows.Clear();
            // Hüpfen / Tropfen sanft zurück auf normale Größe
            fxWait?.Stop(); fxWait = null;
            fxUntil = DateTime.MinValue;
            var back = new DoubleAnimation(1, TimeSpan.FromMilliseconds(200)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            pillFx.BeginAnimation(ScaleTransform.ScaleXProperty, back);
            pillFx.BeginAnimation(ScaleTransform.ScaleYProperty, back);
            SideToast.DismissCurrent();
            // Notch-Vorschau beenden
            if (notchPreview || notchCornerPreview != null)
            {
                notchPreviewTimer?.Stop();
                notchPreview = false;
                notchCornerPreview = null;
                ApplyNotch();
            }
            Relayout();
            TestAnimationsStopped?.Invoke();
        }

        /// <summary>Alles gestoppt (die Einstellungen setzen dann Fortschrittsanzeigen zurück).</summary>
        public event Action TestAnimationsStopped;

        /// <summary>Vorschau eines Ereignisses aus den Einstellungen (Animations-Tester).</summary>
        public void TestEvent(string key, Color c)
        {
            switch (key)   // Laptop-Hinweise zeigen sich selbst samt bewegtem Symbol
            {
                case "batcrit": ShowBatteryCritical(true); return;
                case "powermode": { string m = PowerInfo.PowerMode() == "performance" ? "efficiency" : "performance"; ShowPowerModeAlert(m, m == "performance" ? "balanced" : "performance"); return; }
                case "monitor": ShowMonitorAlert(true); return;
                case "radio": ShowAirplaneAlert(true); return;
            }
            var parts = AnimParts(key);
            if (parts.Count == 0) { Celebrate(c, key, true, "glow,bounce"); return; }   // „Aus“ testen: trotzdem etwas zeigen
            if (!parts.Contains("app")) { Celebrate(c, key, true, string.Join(",", parts)); return; }
            switch (key)
            {
                case "claude": SpotlightE("claude", ClaudeDoneIcon, Logos.ClaudeOrange, "Claude ist fertig", "Dyamicisland+ · nach 3:12", titleColor: ClaudeActivity.DoneColor()); break;
                case "timer": SpotlightE("timer", () => Ui.Glyph("", 18, Ui.Br(Ui.Orange)), Ui.Orange, "Timer abgelaufen", DateTime.Now.ToString("HH:mm")); break;
                case "download": SpotlightE("download", () => Ui.Glyph("", 18, Ui.Br(Ui.Green)), Ui.Green, "Download fertig", "Beispiel.zip · 24,3 MB"); break;
                case "copy": SpotlightE("copy", () => Ui.Glyph("", 18, Ui.Br(Ui.Teal)), Ui.Teal, "Kopiert", "Beispieltext aus der Zwischenablage", 2.5); break;
                case "message": SpotlightE("message", () => Logos.Discord(22), Logos.DiscordBlurple, "Luca", "Kommst du heute noch online?"); break;
                case "device": SpotlightE("device", () => Ui.Glyph("", 18, Ui.Br(Ui.Purple)), Ui.Purple, "soundcore Q20i", "Verbunden · Akku 80 %"); break;
                default: Celebrate(c, key, true); break;
            }
        }

        /// <summary>Kurz feiern: farbiges Leuchten um die Island und/oder ein kleiner Hüpfer, die Katzen hüpfen mit.
        /// evt = Ereignis (nur wenn eingeschaltet); test = Vorschau aus den Einstellungen (läuft immer).</summary>
        public void Celebrate(Color c, string evt = null, bool test = false, string forceMode = null, Color? exact = null)
        {
            var parts = forceMode != null ? ParseAnim(forceMode) : evt == null ? ParseAnim("glow,bounce") : AnimParts(evt);
            c = exact ?? EventColor(evt, c);   // Farbe pro App/Gerät, sonst eigene Farbe des Ereignisses
            // „App“ ohne eigene Großansicht (z. B. Nachricht-Banner): allein gewählt = kleiner Hüpfer
            if (parts.Remove("app") && parts.Count == 0) parts.Add("bounce");
            bool glow = parts.Contains("glow"), hop = parts.Contains("bounce");
            if ((!glow && !hop) || (Ui.ReduceMotion && !test) || pill == null) return;
            lastActive = DateTime.Now;
            Relayout();
            // erst auftauchen lassen (falls die Island oben versteckt war), dann feiern
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(tucked ? TuckMs + 40 : 30) };
            t.Tick += (s, e) =>
            {
                t.Stop();
                if (glow) Glow(c, GlowStyleFor(evt), exact.HasValue ? null : SchemeFor(evt));   // App-/Gerätefarbe gewinnt vor dem Farbschema
                if (hop) Bounce();
                if (!Ui.Clean) foreach (var cat in catViews.Concat(stripCats)) cat.Hop();   // Clean: Katzen bleiben ruhig
            };
            t.Start();
        }

        /// <summary>Licht-Effekt je nach Einstellung (Einstellungen → Animationen → Licht-Effekt).</summary>
        public void Glow(Color c, string style = null, Color[] cols = null)
        {
            lastActive = DateTime.Now;
            if (tucked) SetTucked(false);   // Vorschau aus den Einstellungen: Island dafür hervorholen
            // mehrere Effekte gleichzeitig möglich, z. B. "orbit,halo"
            var list = (style ?? Settings.GlowStyle ?? "orbit").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct().ToList();
            if (list.Count == 0) list.Add("orbit");
            if (Ui.Clean && list.Count > 1) list = list.Take(1).ToList();   // Clean: nur ein Effekt auf einmal
            if (pillStackRef == null) return;
            // Läuft noch ein Licht von vorher, nicht darüber legen (zwei Lichter, die sich kreuzen), sondern das alte kurz ausblenden
            activeGlows.RemoveAll(g => !pillStackRef.Children.Contains(g));
            foreach (var old in activeGlows)
            {
                var gone = old;
                var f = new DoubleAnimation(0, TimeSpan.FromMilliseconds(180));
                f.Completed += (s, e) => pillStackRef.Children.Remove(gone);
                gone.BeginAnimation(OpacityProperty, f);
            }
            activeGlows.Clear();
            var before = new HashSet<UIElement>(pillStackRef.Children.Cast<UIElement>());
            glowCols = cols != null && cols.Length >= 2 ? cols : null;   // Farbschema: die Effekte laufen im Farbverlauf (Farben.cs)
            foreach (var st in list)
                switch (st)
                {
                    case "orbit": GlowOrbit(c); break;
                    case "halo": GlowHalo(c); break;
                    case "shine": GlowShine(c); break;
                    default: GlowRing(c); break;
                }
            glowCols = null;
            foreach (UIElement el in pillStackRef.Children)
                if (!before.Contains(el)) activeGlows.Add(el);
        }

        /// <summary>Lichter, die gerade laufen (ein neues blendet sie aus; die Vorführung wartet, bis sie fertig sind).</summary>
        readonly List<UIElement> activeGlows = new List<UIElement>();
        bool GlowRunning => pillStackRef != null && activeGlows.Any(g => pillStackRef.Children.Contains(g));

        /// <summary>Ein Licht läuft einmal um die Island herum.
        /// Look (Einstellungen → Animationen): Komet mit weichem Schweif oder gleichmäßiger Streifen.
        /// Ende: läuft weich aus (bremst ab und verglüht dabei) oder schließt sich zum leuchtenden Rahmen.
        /// Größe = Zielgröße der Island (sie wächst beim Hinweis gerade erst) und folgt ihr per Bindung.</summary>
        void GlowOrbit(Color c)
        {
            if (pillStackRef == null) return;
            if (NotchOn) { try { GlowOrbitNotch(c); } catch (Exception ex) { Program.Log(ex); } return; }
            double w = Math.Max(30, targetW > 0 ? targetW : pill.ActualWidth), h = Math.Max(20, targetH > 0 ? targetH : pill.ActualHeight);
            double r = Math.Min(h / 2, 44);
            double perim = 2 * (w + h) - (8 - 2 * Math.PI) * r;
            bool comet = !Ui.Clean && (Settings.OrbitLook ?? "comet") != "line";   // Clean: immer schlichter Streifen
            bool close = Settings.OrbitEnd == "close";
            var light = CatStyle.Mix(c, Colors.White, 0.18);
            var core = CatStyle.Mix(c, Colors.White, 0.55);

            var host = new Grid
            {
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center,
                IsHitTestVisible = false, RenderTransform = pill.RenderTransform, RenderTransformOrigin = pill.RenderTransformOrigin,
                Effect = new DropShadowEffect { Color = GlowC(c), BlurRadius = Ui.Clean ? 10 : 18, ShadowDepth = 0, Opacity = Ui.Clean ? 0.6 : 0.95 }
            };
            host.SetBinding(WidthProperty, new System.Windows.Data.Binding("Width") { Source = pill });
            host.SetBinding(HeightProperty, new System.Windows.Data.Binding("Height") { Source = pill });
            pillStackRef.Children.Add(host);

            // Laufweg des Lichtkopfs (px entlang des Rands). Ein Muster-Durchlauf = genau ein Umfang,
            // so läuft das Licht nahtlos über den Anfangspunkt (kein „Loch“, in dem es verschwindet).
            double start = Math.Max(0, w / 2 - r);           // oben in der Mitte loslaufen
            double end = start + perim * (close ? 1.0 : 1.3);
            int ms = close ? 1600 : 2100;
            // langsam los, zügig herum, am Ende sanft abbremsen (beim Auslaufen schon am Verglühen)
            IEasingFunction ease = new SineEase { EasingMode = EasingMode.EaseInOut };
            double tail = perim * (comet ? 0.42 : 0.3);

            var lights = new Grid();
            void Seg(double len, double th, double op, Color col, PenLineCap cap)
            {
                double period = perim / th, dash = Math.Min(len / th, period * 0.98);
                var s = new System.Windows.Shapes.Rectangle
                {
                    RadiusX = r, RadiusY = r, Stroke = GlowBr(col, col == core ? 0.55 : 0.18), StrokeThickness = th, Opacity = op,
                    StrokeDashArray = new DoubleCollection { dash, period - dash }, StrokeDashCap = cap
                };
                // Kopf aller Teile bleibt deckungsgleich: Anfang = Kopf − Länge
                s.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty,
                    new DoubleAnimation((len - start) / th, (len - end) / th, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease });
                lights.Children.Add(s);
            }
            if (comet)
            {
                // Schweif aus übereinanderliegenden Stücken: zum Kopf hin heller, hinten weich ausgeblendet
                const int n = 12;
                for (int i = n; i >= 1; i--) Seg(tail * i / n, 2.6, 0.15, light, PenLineCap.Flat);
                Seg(tail * 0.07, 3.2, 1, core, PenLineCap.Round);   // heller Kopf
            }
            else Seg(tail, Ui.Clean ? 1.8 : 2.6, Ui.Clean ? 0.9 : 1, light, PenLineCap.Round);

            // Licht: kurz einblenden, beim Auslaufen weich verglühen (läuft dabei weiter, darum kein harter Schluss)
            var fade = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(ms + 150) };
            fade.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(180)), new SineEase { EasingMode = EasingMode.EaseOut }));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(close ? 1250 : 1200))));
            fade.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(close ? 1800 : ms + 150)), new SineEase { EasingMode = EasingMode.EaseInOut }));
            host.Children.Add(lights);
            lights.Opacity = 0;
            lights.BeginAnimation(OpacityProperty, fade);

            int total = ms + 150;
            if (close)
            {
                // der Rahmen „füllt“ sich, wenn das Licht ankommt, leuchtet kurz und verblasst sanft
                var frame = new System.Windows.Shapes.Rectangle { RadiusX = r, RadiusY = r, Stroke = GlowBr(light, 0.18), StrokeThickness = 2.2, Opacity = 0 };
                host.Children.Insert(0, frame);
                total = 2600;
                var ff = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(total) };
                ff.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1050))));
                ff.KeyFrames.Add(new EasingDoubleKeyFrame(0.9, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1650)), new CubicEase { EasingMode = EasingMode.EaseOut }));
                ff.KeyFrames.Add(new LinearDoubleKeyFrame(0.9, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1800))));
                ff.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(total)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                frame.BeginAnimation(OpacityProperty, ff);
            }
            var done = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(total + 50) };
            done.Tick += (s, e) => { done.Stop(); pillStackRef.Children.Remove(host); };
            done.Start();
        }

        /// <summary>Sichtbare Kanten der Notch als offener Weg (oben und an der Außenseite liegt der Bildschirmrand).
        /// Mitte: am oberen Bildschirmrand von links heran, über das Ohr herunter, unten entlang, rechts hoch und am Rand weiter nach rechts.
        /// Ecke: am oberen Rand heran, an der Innenkante herunter, um die runde Ecke, unten entlang und am seitlichen Rand weiter nach unten.
        /// i = Einzug (halbe Strichstärke), run = Strecke am Bildschirmrand davor/danach (0 = nur die Notch),
        /// lead = Länge der Strecke davor, len = Länge an der Notch, trail = Länge der Strecke danach.</summary>
        PathGeometry NotchEdges(double w, double h, double i, double run, out double lead, out double len, out double trail)
        {
            string side = NotchCornerSide;
            // gewölbte Übergänge oben („Geschwungen“): das Licht geht direkt am Bildschirmrand über das Ohr
            bool ears = Settings.NotchShape != "straight";
            double e = Math.Round(Math.Max(7, Math.Min(12, h * 0.24)), 1);
            double ea = e + i, eb = Math.Max(1, e - i);   // Viertel-Ellipse vom Rand (y = i) bis an die Notch-Kante (x = i)
            double earLen = ears ? Math.PI / 2 * Math.Sqrt((ea * ea + eb * eb) / 2) - e : 0;
            double top = ears ? e : i;
            double off = ears ? e : 0;   // wo das Ohr am Bildschirmrand beginnt (seitlich der Notch)
            lead = run;
            var fig = new PathFigure { IsClosed = false, IsFilled = false };
            void L(double x, double y) => fig.Segments.Add(new LineSegment(new Point(x, y), true));
            void A(double x, double y, double rad, SweepDirection dir) => fig.Segments.Add(new ArcSegment(new Point(x, y), new Size(rad, rad), 0, false, dir, true));
            void Ear(double x, double y, SweepDirection dir) => fig.Segments.Add(new ArcSegment(new Point(x, y), new Size(ea, eb), 0, false, dir, true));
            if (side == "left" || side == "right")
            {
                double rc = Math.Min(h * 0.75, Math.Max(14, Math.Min(h * 0.5, 34)));
                rc = Math.Min(rc, Math.Min(w, h) - 1);
                double ri = Math.Max(1, rc - i);
                trail = run * 0.6;
                // unteres Ohr an der Außenseite: Unterkante geht in einem nach innen gewölbten Bogen in den seitlichen Rand über
                double ba = eb, bb = ea;   // Viertel-Ellipse von der Unterkante (y = h − i) bis an den Bildschirmrand (x = i)
                double bLen = ears ? Math.PI / 2 * Math.Sqrt((ba * ba + bb * bb) / 2) - e : 0;
                double bottomEnd = ears ? e : i;   // wo die gerade Unterkante aufhört (Abstand vom Bildschirmrand)
                len = (h - rc) + Math.PI * ri / 2 + (w - rc) + earLen + bLen;
                void BEar(double x, double y, SweepDirection dir) => fig.Segments.Add(new ArcSegment(new Point(x, y), new Size(ba, bb), 0, false, dir, true));
                if (side == "left")
                {
                    // innen = rechts: am oberen Rand von rechts heran, an der Innenkante herunter, um die Ecke,
                    // unten entlang, über das untere Ohr an den linken Bildschirmrand und dort weiter nach unten
                    fig.StartPoint = new Point(w + off + run, i);
                    L(w + off, i);
                    if (ears) Ear(w - i, top, SweepDirection.Counterclockwise); else L(w - i, i);
                    L(w - i, h - rc); A(w - rc, h - i, ri, SweepDirection.Clockwise); L(bottomEnd, h - i);
                    if (ears) BEar(i, h + e, SweepDirection.Counterclockwise);
                    if (trail > 0) L(i, h + (ears ? e : 0) + trail);
                }
                else
                {
                    fig.StartPoint = new Point(-off - run, i);
                    L(-off, i);
                    if (ears) Ear(i, top, SweepDirection.Clockwise); else L(i, i);
                    L(i, h - rc); A(rc, h - i, ri, SweepDirection.Counterclockwise); L(w - bottomEnd, h - i);
                    if (ears) BEar(w - i, h + e, SweepDirection.Clockwise);
                    if (trail > 0) L(w - i, h + (ears ? e : 0) + trail);
                }
            }
            else
            {
                double r = NotchRadius(h);
                r = Math.Min(r, w / 2 - 1);
                double rr = Math.Max(1, r - i);
                trail = run;
                len = 2 * (h - r) + Math.PI * rr + (w - 2 * r) + 2 * earLen;
                fig.StartPoint = new Point(-off - run, i);
                L(-off, i);
                if (ears) Ear(i, top, SweepDirection.Clockwise); else L(i, i);
                L(i, h - r); A(r, h - i, rr, SweepDirection.Counterclockwise);
                L(w - r, h - i); A(w - i, h - r, rr, SweepDirection.Counterclockwise);
                L(w - i, top);
                if (ears) Ear(w + off, i, SweepDirection.Clockwise); else L(w - i, i);
                L(w + off + run, i);
            }
            var pg = new PathGeometry();
            pg.Figures.Add(fig);
            pg.Freeze();
            return pg;
        }

        /// <summary>Lichtumlauf im Notch-Modus: Das Licht kommt am oberen Bildschirmrand heran (blendet dabei ein), geht über die
        /// sichtbaren Kanten der Notch – Mitte: links herunter, unten entlang, rechts hoch; Ecke: an der Innenkante herunter, um die
        /// runde Ecke, unten entlang – und läuft danach am Bildschirmrand weiter, wird langsamer und blendet langsam aus.
        /// Ende „schließen“: das Licht hält am Rand an und die Kante der Notch leuchtet kurz auf.</summary>
        void GlowOrbitNotch(Color c)
        {
            double w = Math.Max(30, targetW > 0 ? targetW : pill.ActualWidth), h = Math.Max(20, targetH > 0 ? targetH : pill.ActualHeight);
            bool comet = !Ui.Clean && (Settings.OrbitLook ?? "comet") != "line";   // Clean: immer schlichter Streifen
            bool close = Settings.OrbitEnd == "close";
            bool corner = CornerOn;
            var light = CatStyle.Mix(c, Colors.White, 0.18);
            var core = CatStyle.Mix(c, Colors.White, 0.55);
            const double inset = 1.4;
            double run = Math.Min(140, Math.Max(60, w * 0.4));   // Strecke am Bildschirmrand vor und nach der Notch
            var way = NotchEdges(w, h, inset, run, out double lead, out double len, out double trail);

            var host = new Grid
            {
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center,
                IsHitTestVisible = false, RenderTransform = pill.RenderTransform, RenderTransformOrigin = pill.RenderTransformOrigin,
                Effect = new DropShadowEffect { Color = GlowC(c), BlurRadius = Ui.Clean ? 10 : 18, ShadowDepth = 0, Opacity = Ui.Clean ? 0.6 : 0.95 }
            };
            host.SetBinding(WidthProperty, new System.Windows.Data.Binding("Width") { Source = pill });
            host.SetBinding(HeightProperty, new System.Windows.Data.Binding("Height") { Source = pill });
            pillStackRef.Children.Add(host);

            // Kopf läuft vom Anfang der Randstrecke bis ans Ende der Randstrecke danach (bei „schließen“ nur bis an den Rand)
            double tail = len * (comet ? 0.4 : 0.3);
            double end = close ? lead + len : lead + len + trail;
            int ms = corner ? (close ? 1800 : 2500) : (close ? 2100 : 2800);
            IEasingFunction ease = new SineEase { EasingMode = EasingMode.EaseInOut };
            // wann der Kopf an einer Stelle des Wegs ist (SineEase umgekehrt)
            double At(double p) => ms * Math.Acos(1 - 2 * Math.Max(0, Math.Min(1, p / end))) / Math.PI;
            double inAt = At(lead * 0.85), outAt = At(lead + len);

            var lights = new Canvas();   // Canvas schneidet nichts ab – das Licht läuft über die Notch hinaus am Bildschirmrand weiter
            var paths = new List<System.Windows.Shapes.Path>();
            void Seg(double segLen, double th, double op, Color col, PenLineCap cap)
            {
                double period = (end + tail) * 2 / th, dash = segLen / th;
                var s = new System.Windows.Shapes.Path
                {
                    Data = way, Stroke = GlowBr(col, col == core ? 0.55 : 0.18), StrokeThickness = th, Opacity = op,
                    StrokeDashArray = new DoubleCollection { dash, period - dash }, StrokeDashCap = cap,
                    StrokeStartLineCap = PenLineCap.Flat, StrokeEndLineCap = PenLineCap.Flat
                };
                s.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty,
                    new DoubleAnimation(segLen / th, (segLen - end) / th, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease });
                lights.Children.Add(s);
                paths.Add(s);
            }
            if (comet)
            {
                const int n = 12;
                for (int k = n; k >= 1; k--) Seg(tail * k / n, 2.6, 0.15, light, PenLineCap.Flat);
                Seg(tail * 0.07, 3.2, 1, core, PenLineCap.Round);
            }
            else Seg(tail, Ui.Clean ? 1.8 : 2.6, Ui.Clean ? 0.9 : 1, light, PenLineCap.Round);

            // am Rand heran einblenden, an der Notch voll, danach am Rand weiterlaufen und langsam verglühen
            int fadeEnd = close ? (int)outAt + 450 : ms + 250;
            var fade = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(fadeEnd) };
            fade.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(Math.Max(120, inAt))), new SineEase { EasingMode = EasingMode.EaseOut }));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(Math.Max(140, outAt - 80)))));
            fade.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(fadeEnd)), new SineEase { EasingMode = EasingMode.EaseOut }));
            lights.Opacity = 0;
            lights.BeginAnimation(OpacityProperty, fade);
            host.Children.Add(lights);

            int total = fadeEnd;
            System.Windows.Shapes.Path frames = null;
            // Weg folgt der echten Größe der Notch: Beim Hinweis wächst sie gerade erst (oder ein nächster Hinweis ändert
            // die Größe mitten im Umlauf) – sonst liefe das Licht neben der Kante. Die Randstrecke (run) bleibt gleich.
            double gw = w, gh = h;
            host.SizeChanged += (s, e) =>
            {
                double nw = host.ActualWidth, nh = host.ActualHeight;
                if (nw < 20 || nh < 10 || (Math.Abs(nw - gw) < 0.5 && Math.Abs(nh - gh) < 0.5)) return;
                gw = nw; gh = nh;
                try
                {
                    var g = NotchEdges(nw, nh, inset, run, out _, out _, out _);
                    foreach (var pth in paths) pth.Data = g;
                    if (frames != null) frames.Data = NotchEdges(nw, nh, inset, 0, out _, out _, out _);
                }
                catch (Exception ex) { Program.Log(ex); }
            };
            if (close)
            {
                // Kante der Notch füllt sich, wenn das Licht am Rand ankommt, leuchtet kurz und verblasst
                frames = new System.Windows.Shapes.Path { Data = NotchEdges(w, h, inset, 0, out _, out _, out _), Stroke = GlowBr(light, 0.18), StrokeThickness = 2.2, Opacity = 0 };
                var frameHost = new Canvas(); frameHost.Children.Add(frames); host.Children.Insert(0, frameHost);   // Canvas: Ohren ragen über die Notch hinaus
                double reach = outAt;
                total = Math.Max(total, (int)reach + 1500);
                var ff = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(reach + 1500) };
                ff.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(Math.Max(0, reach - 250)))));
                ff.KeyFrames.Add(new EasingDoubleKeyFrame(0.9, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(reach + 300)), new CubicEase { EasingMode = EasingMode.EaseOut }));
                ff.KeyFrames.Add(new LinearDoubleKeyFrame(0.9, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(reach + 450))));
                ff.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(reach + 1500)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                frames.BeginAnimation(OpacityProperty, ff);
            }
            var done = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(total + 50) };
            done.Tick += (s, e) => { done.Stop(); pillStackRef.Children.Remove(host); };
            done.Start();
        }

        /// <summary>Weicher farbiger Schein hinter der Island, der einmal aufblüht.</summary>
        void GlowHalo(Color c)
        {
            if (pillStackRef == null) return;
            var sc = new ScaleTransform(0.9, 0.9);
            var halo = new Border
            {
                Background = glowCols != null ? Schemes.Gradient(glowCols, 0, (byte)(Ui.Clean ? 120 : 200)) : Ui.Br(c, (byte)(Ui.Clean ? 120 : 200)), IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center,
                RenderTransformOrigin = NotchOn ? pill.RenderTransformOrigin : new Point(0.5, 0.5), RenderTransform = sc,
                Effect = new BlurEffect { Radius = 26 }, Opacity = 0
            };
            halo.SetBinding(WidthProperty, new System.Windows.Data.Binding("Width") { Source = pill });
            halo.SetBinding(HeightProperty, new System.Windows.Data.Binding("Height") { Source = pill });
            halo.SetBinding(Border.CornerRadiusProperty, new System.Windows.Data.Binding("CornerRadius") { Source = pill });
            pillStackRef.Children.Insert(1, halo);   // hinter der Pille, vor dem Schatten
            var fade = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(1400) };
            fade.KeyFrames.Add(new EasingDoubleKeyFrame(0.9, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(300)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            fade.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1400)), new CubicEase { EasingMode = EasingMode.EaseIn }));
            fade.Completed += (s, e) => pillStackRef.Children.Remove(halo);
            halo.BeginAnimation(OpacityProperty, fade);
            var grow = new DoubleAnimation(0.9, 1.18, TimeSpan.FromMilliseconds(1400)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            sc.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.9, 1.5, TimeSpan.FromMilliseconds(1400)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        }

        /// <summary>Ein Glanzstreifen zieht einmal schräg über die Island.</summary>
        void GlowShine(Color c)
        {
            if (pillStackRef == null) return;
            double w = Math.Max(30, targetW > 0 ? targetW : pill.ActualWidth), h = Math.Max(20, targetH > 0 ? targetH : pill.ActualHeight), r = Math.Min(h / 2, 44);
            var tr = new TranslateTransform(-w * 0.6, 0);
            var streak = new System.Windows.Shapes.Rectangle
            {
                Width = w * 0.35, Height = h * 2,
                Fill = ShineBrush(c),
                RenderTransform = new TransformGroup { Children = { new SkewTransform(-25, 0), tr } },
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center
            };
            var host = new Grid
            {
                Width = w, Height = h, IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center,
                Clip = PillClipAt(w, h),
                RenderTransform = pill.RenderTransform, RenderTransformOrigin = pill.RenderTransformOrigin
            };
            host.Children.Add(streak);
            pillStackRef.Children.Add(host);
            bool rtl = NotchCornerSide == "right";   // Ecke rechts: Glanz zieht von der Ecke nach innen
            if (rtl) streak.RenderTransform = new TransformGroup { Children = { new SkewTransform(25, 0), tr } };
            var run = new DoubleAnimation(rtl ? w * 1.2 : -w * 0.6, rtl ? -w * 0.6 : w * 1.2, TimeSpan.FromMilliseconds(900)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
            run.Completed += (s, e) => pillStackRef.Children.Remove(host);
            tr.BeginAnimation(TranslateTransform.XProperty, run);
        }

        void GlowRing(Color c)
        {
            if (pillStackRef == null) return;
            var sc = new ScaleTransform(1, 1);
            var tg = new TransformGroup();
            tg.Children.Add(sc);
            tg.Children.Add(pillScale);
            tg.Children.Add(pillFx);
            tg.Children.Add(pillShift);
            var ring = new Border
            {
                BorderBrush = GlowBr(c, 0),
                BorderThickness = NotchEdgeThickness(2.5),
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Center,
                IsHitTestVisible = false,
                RenderTransformOrigin = NotchOn ? pill.RenderTransformOrigin : new Point(0.5, 0.5),
                RenderTransform = tg,
                Opacity = 0,
                Effect = new DropShadowEffect { Color = GlowC(c), BlurRadius = 26, ShadowDepth = 0, Opacity = 1 }
            };
            // folgt der Island, auch wenn sie gerade wächst oder schrumpft
            ring.SetBinding(WidthProperty, new System.Windows.Data.Binding("Width") { Source = pill });
            ring.SetBinding(HeightProperty, new System.Windows.Data.Binding("Height") { Source = pill });
            ring.SetBinding(Border.CornerRadiusProperty, new System.Windows.Data.Binding("CornerRadius") { Source = pill });
            pillStackRef.Children.Add(ring);
            // zweimal aufleuchten und dabei leicht nach außen wachsen
            var fade = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(1500) };
            if (Ui.Clean)
            {
                // Clean: nur einmal ruhig aufleuchten und ausblenden
                fade.KeyFrames.Add(new EasingDoubleKeyFrame(0.8, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(320)), new SineEase { EasingMode = EasingMode.EaseOut }));
                fade.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1500)), new SineEase { EasingMode = EasingMode.EaseInOut }));
            }
            else
            {
                fade.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(180))));
                fade.KeyFrames.Add(new EasingDoubleKeyFrame(0.25, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(600))));
                fade.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(820))));
                fade.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1500)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            }
            fade.Completed += (s, e) => pillStackRef.Children.Remove(ring);
            ring.BeginAnimation(OpacityProperty, fade);
            var grow = new DoubleAnimation(1, 1.06, TimeSpan.FromMilliseconds(1500)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            sc.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, 1.12, TimeSpan.FromMilliseconds(1500)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        }

        /// <summary>
        /// Apple-Morph: Die Pille wird beim Auftauchen eines Hinweises erst schmal und hoch (Tropfen),
        /// dann breit und federt mit leichtem Überschwingen in die neue Form.
        /// </summary>
        void Morph()
        {
            if (Ui.ReduceMotion || Ui.Clean || pill == null || Ui.AlertMotion != "morph") return;   // nur bei „Tropfen (Apple)“, nicht im Clean-Modus
            DoubleAnimationUsingKeyFrames K(params (double ms, double v)[] k)
            {
                var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(k[k.Length - 1].ms) };
                foreach (var (ms, v) in k)
                    a.KeyFrames.Add(new EasingDoubleKeyFrame(v, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(ms)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                return a;
            }
            // Hover-Zoom liegt auf eigener Ebene (pillScale) und wirkt zusätzlich – hier nur der Effekt selbst
            fxWait?.Stop(); fxWait = null;          // ein wartendes Hüpfen würde den Tropfen sonst abschneiden
            fxUntil = DateTime.Now.AddMilliseconds(720);
            // Start nicht hart springen lassen: vom aktuellen Wert in 40 ms zum Anfang des Tropfens
            double cx = pillFx.ScaleX, cy = pillFx.ScaleY;
            if (NotchOn)
            {
                // Notch: kein schmal-hoher Tropfen (der hinge in der Luft), sondern aus dem Rand herausfallen –
                // erst flach am Rand, dann nach unten (bzw. aus der Ecke) herausfedern und ausschwingen
                double x0 = CornerOn ? 0.72 : 0.9;
                pillFx.BeginAnimation(ScaleTransform.ScaleXProperty, K((0, cx), (40, x0), (240, 1.03), (420, 0.995), (580, 1.003), (720, 1)));
                pillFx.BeginAnimation(ScaleTransform.ScaleYProperty, K((0, cy), (40, 0.35), (260, 1.08), (440, 0.975), (600, 1.008), (720, 1)));
                return;
            }
            pillFx.BeginAnimation(ScaleTransform.ScaleXProperty, K((0, cx), (40, 0.84), (220, 1.05), (400, 0.985), (570, 1.006), (720, 1)));
            pillFx.BeginAnimation(ScaleTransform.ScaleYProperty, K((0, cy), (40, 1.14), (220, 0.94), (400, 1.02), (570, 0.997), (720, 1)));
        }

        /// <summary>Eigene Farbe für ein Ereignis (Einstellungen → Animationen), sonst die Standardfarbe.</summary>
        public Color EventColor(string evt, Color fallback)
        {
            if (evt != null && Settings.AnimColors != null && Settings.AnimColors.TryGetValue(evt, out var hex)
                && !string.IsNullOrEmpty(hex) && CatStyle.TryColor(hex, out var c)) return c;
            return fallback;
        }

        /// <summary>Licht-Effekt für ein Ereignis (eigene Wahl, sonst der allgemeine).</summary>
        public string GlowStyleFor(string evt) =>
            evt != null && Settings.GlowStyles != null && Settings.GlowStyles.TryGetValue(evt, out var st) && !string.IsNullOrEmpty(st)
                ? st : (Settings.GlowStyle ?? "orbit");

        /// <summary>Eigene Farbe für eine App oder ein Gerät (Einstellungen → Animationen), sonst null.</summary>
        public static Color? NamedColor(Dictionary<string, string> map, string name)
        {
            if (map == null || string.IsNullOrWhiteSpace(name)) return null;
            foreach (var kv in map)
                if (string.Equals(kv.Key, name.Trim(), StringComparison.OrdinalIgnoreCase) && CatStyle.TryColor(kv.Value, out var c)) return c;
            return null;
        }

        /// <summary>App oder Gerät für die Farbliste in den Einstellungen merken (höchstens 40).</summary>
        void RememberName(List<string> list, string name)
        {
            if (list == null || string.IsNullOrWhiteSpace(name)) return;
            name = name.Trim();
            if (list.Any(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase))) return;
            list.Add(name);
            while (list.Count > 40) list.RemoveAt(0);
            Settings.Save();
        }

        bool HasEventColor(string evt) => evt != null && Settings.AnimColors != null && Settings.AnimColors.TryGetValue(evt, out var h) && !string.IsNullOrEmpty(h);

        /// <summary>Rahmen im Notch-Modus nur an den sichtbaren Kanten (oben und außen liegt der Bildschirmrand).</summary>
        Thickness NotchEdgeThickness(double t)
        {
            if (!NotchOn) return new Thickness(t);
            string side = NotchCornerSide;
            return side == "left" ? new Thickness(0, 0, t, t) : side == "right" ? new Thickness(t, 0, 0, t) : new Thickness(t, 0, t, t);
        }

        /// <summary>Umriss der Pille in einer bestimmten Größe (z. B. Zielgröße eines Hinweises) – wie UpdatePillCorners.</summary>
        Geometry PillClipAt(double w, double h)
        {
            if (!NotchOn) { double r0 = Math.Min(h / 2, 44); return new RectangleGeometry(new Rect(0, 0, w, h), r0, r0); }
            string side = NotchCornerSide;
            if (side == "left" || side == "right")
            {
                double rc = Math.Min(h * 0.75, Math.Max(14, Math.Min(h * 0.5, 34)));
                return new RectangleGeometry(side == "left" ? new Rect(-rc, -rc, w + rc, h + rc) : new Rect(0, -rc, w + rc, h + rc), rc, rc);
            }
            double r = NotchRadius(h);
            return new RectangleGeometry(new Rect(0, -r, w, h + r), r, r);
        }

        void Bounce()
        {
            if (pill == null) return;
            // läuft gerade ein Tropfen oder Hüpfer, erst danach hüpfen – sonst bräche er mitten drin ab und die Pille spränge
            var left = fxUntil - DateTime.Now;
            if (left > TimeSpan.FromMilliseconds(30))
            {
                fxWait?.Stop();
                var t = new System.Windows.Threading.DispatcherTimer { Interval = left };
                t.Tick += (s, e) => { t.Stop(); if (fxWait == t) { fxWait = null; Bounce(); } };
                fxWait = t;
                t.Start();
                return;
            }
            if (Ui.Clean)
            {
                // Clean: kein Federn, nur ein ruhiger Puls – kurz etwas größer und weich zurück (Notch: nach unten)
                fxUntil = DateTime.Now.AddMilliseconds(520);
                var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
                DoubleAnimationUsingKeyFrames P(double peak)
                {
                    var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(520) };
                    a.KeyFrames.Add(new EasingDoubleKeyFrame(peak, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200)), ease));
                    a.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(520)), ease));
                    return a;
                }
                pillFx.BeginAnimation(ScaleTransform.ScaleXProperty, P(NotchOn ? 1.015 : 1.03));
                pillFx.BeginAnimation(ScaleTransform.ScaleYProperty, P(NotchOn ? 1.07 : 1.03));
                return;
            }
            fxUntil = DateTime.Now.AddMilliseconds(NotchOn ? 760 : 700);
            var k = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(700) };
            const double baseS = 1.0;   // Hover-Zoom wirkt zusätzlich über pillScale
            if (NotchOn)
            {
                // Notch hängt am Bildschirmrand: kein Aufpumpen in alle Richtungen, sondern wie ein Tropfen nach unten
                // ziehen, zurückfedern und ausschwingen (in der Ecke zusätzlich etwas nach innen)
                DoubleAnimationUsingKeyFrames K(params (double ms, double v)[] f)
                {
                    var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(f[f.Length - 1].ms) };
                    foreach (var (ms, v) in f)
                        a.KeyFrames.Add(new EasingDoubleKeyFrame(baseS * v, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(ms)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                    return a;
                }
                double sx = CornerOn ? 1.08 : 1.04;
                pillFx.BeginAnimation(ScaleTransform.ScaleXProperty, K((150, sx), (330, 0.985), (500, 1.012), (720, 1)));
                pillFx.BeginAnimation(ScaleTransform.ScaleYProperty, K((150, 1.2), (330, 0.93), (500, 1.04), (620, 0.99), (760, 1)));
                return;
            }
            k.KeyFrames.Add(new EasingDoubleKeyFrame(baseS * 1.12, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(140)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            k.KeyFrames.Add(new EasingDoubleKeyFrame(baseS * 0.95, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(320)), new SineEase()));
            k.KeyFrames.Add(new EasingDoubleKeyFrame(baseS * 1.04, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(480)), new SineEase()));
            k.KeyFrames.Add(new EasingDoubleKeyFrame(baseS, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(700)), new SineEase()));
            pillFx.BeginAnimation(ScaleTransform.ScaleXProperty, k);
            pillFx.BeginAnimation(ScaleTransform.ScaleYProperty, k);
        }

        static string PageGlyph(string key)
        {
            switch (key)
            {
                case "dashboard": return "\uE80F";   // Start
                case "player": return "\uE8D6";      // Musik
                case "bluetooth": return "\uE702";
                case "sound": return "\uE767";
                case "brightness": return "\uE706";
                case "downloads": return "\uE896";
                case "clipboard": return "\uE77F";
                case "messages": return "\uE8BD";
                case "shortcuts": return "\uECA5";
                case "apps": return "\uE71D";
                case "ai": return "\uE8BD";
                case "calendar": return CalendarActivity.Glyph;
                case "todo": return TodoActivity.Glyph;
                case "note": return NoteActivity.Glyph;
                case "shelf": return ShelfActivity.Glyph;
                case "worldclock": return WorldClockActivity.Glyph;
                case "battery": return BatteryActivity.Glyph;
                case "github": return GitHubActivity.Glyph;
                case "system": return SystemActivity.Glyph;
                case "office": return OfficeActivity.Glyph;
                case "weather": return WeatherActivity.Glyph;
            }
            if (ToolPage(key) is { } tpg) return tpg.Glyph;   // Werkzeuge.cs
            if (key.StartsWith("w:")) return "\uF0E2"; // Widget-Seite
            return null;                              // laufende Aktivität: kleiner Punkt
        }

        string PageTitle(string key)
        {
            switch (key)
            {
                case "dashboard": return "Übersicht";
                case "player": return "Player";
                case "bluetooth": return "Bluetooth";
                case "sound": return "Ton";
                case "brightness": return "Helligkeit";
                case "downloads": return "Downloads";
                case "clipboard": return "Zwischenablage";
                case "messages": return "Nachrichten";
                case "shortcuts": return "Verknüpfungen";
                case "apps": return "Apps";
                case "ai": return Gemini.Name;
                case "calendar": return "Kalender";
                case "todo": return "To Do";
                case "note": return "Notiz";
                case "shelf": return "Ablage";
                case "worldclock": return "Weltuhr";
                case "battery": return "Akku";
                case "github": return "GitHub";
                case "system": return "System";
                case "office": return "Büro";
                case "weather": return "Wetter";
            }
            if (ToolPage(key) is { } tpt) return tpt.Title;   // Werkzeuge.cs
            if (key.StartsWith("w:")) return Settings.WidgetPages.FirstOrDefault(p => "w:" + p.Id == key)?.Name ?? "Widgets";
            var live = key.StartsWith("live:") ? activities.FirstOrDefault(x => "live:" + x.Id == key) : null;
            if (live is ClaudeActivity) return "Claude";
            if (live is DiscordVoiceActivity) return "Discord";
            if (live is CiActivity) return "GitHub-Lauf";
            if (live is FocusActivity) return "Fokus";
            if (live is FocusSummaryActivity) return "Während Fokus";
            if (live is TeamsActivity) return "Teams";
            return "Aktivität";
        }

        static T FindUp<T>(DependencyObject d) where T : DependencyObject
        {
            while (d != null)
            {
                if (d is T t) return t;
                d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            }
            return null;
        }

        // Mausrad → Seite wechseln. Touchpads liefern viele kleine Schritte: aufsummieren, dann kurz sperren.
        double wheelAcc;
        DateTime wheelLock;

        void WheelPage(int delta)
        {
            var now = DateTime.Now;
            if (now < wheelLock) return;
            wheelAcc += delta;
            if (Math.Abs(wheelAcc) < 100) return;
            int dir = wheelAcc < 0 ? 1 : -1;   // runter = nächste Seite, hoch = vorige
            wheelAcc = 0;
            wheelLock = now.AddMilliseconds(380);
            lastInteraction = now;
            SwipePage(dir);
        }

        static bool IsInside<T>(DependencyObject d) where T : DependencyObject
        {
            while (d != null)
            {
                if (d is T) return true;
                d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            }
            return false;
        }

        /// <summary>
        /// Island fest in der Mitte: links ein unsichtbarer Platzhalter so breit wie rechts Kreis + Kamera-/Mikro-Punkte.
        /// Sonst wird Pille + Kreis zusammen zentriert und die Pille rutscht bei jedem Kreis ~22 px nach links.
        /// </summary>
        void UpdateBubbleSpacer()
        {
            if (bubbleSpacer == null || bubble == null || dotsPanel == null) return;
            double w = 0;
            if (Settings.IslandFixedCenter && !CornerOn)   // Ecken-Notch: nichts mittig halten
            {
                double bw = double.IsNaN(bubble.Width) ? bubble.ActualWidth : bubble.Width;
                w = Math.Max(0, bw + bubble.Margin.Left) + dotsPanel.ActualWidth + dotsPanel.Margin.Left;
            }
            if (Math.Abs(bubbleSpacer.Width - w) > 0.1) bubbleSpacer.Width = w;
        }

        void UpdateCatsSpacer()
        {
            double w = catViews.Count > 0 && !CornerOn ? catsPanel.ActualWidth + catsPanel.Margin.Left : 0;   // Ecken-Notch: kein Platzhalter
            if (Math.Abs(catsSpacer.Width - w) < 0.5) return;
            catsSpacer.Width = w;
            Relayout();
        }

        void PetCat(CatView v)
        {
            lastActive = DateTime.Now;
            lastInteraction = DateTime.Now;
            int ti = stripCats.IndexOf(v);
            if (ti >= 0 && towerSleepUntil != null && ti < towerSleepUntil.Length) towerSleepUntil[ti] = DateTime.Now;   // gestreichelt → bleibt wach
            v.Purr();
            if (expandedAct != null) return;
            var cfg = v.Config;
            var line = PetLines[Rnd.Next(PetLines.Length)];
            var a = Alert("pet", 2.8, g =>
            {
                g.Banner = true;
                g.Glyph = "\u2665";
                g.GlyphFont = Ui.SymbolFont;
                g.Accent = Ui.Pink;
                g.Title = cfg.Name;
                g.Subtitle = line;
                g.RightFactory = () => CatStyle.Avatar(cfg, 40);
            });
            Rebuild(a);
        }

        /// <summary>Neue Aktivität oder Hinweis: Katzen wachen auf, eine hüpft kurz.</summary>
        void CatsNotice(Activity a)
        {
            lastInteraction = DateTime.Now;
            if (catViews.Count == 0 || a.Id == "pet") return;
            foreach (var c in catViews) c.Wake();
            if (a.IsAlert && a.Id != "volume" && !Ui.Clean) catViews[Rnd.Next(catViews.Count)].Hop();
        }

        // =================================================================
        //  Discord, Downloads, Mitteilungen
        // =================================================================
        void HookServices()
        {
            Spotify.Problem += msg => Alert("spotify-err", 3.5, g =>
            {
                g.Glyph = "\uE7BA";
                g.Accent = Ui.Orange;
                g.LeftText = msg;
                g.RightText = null;
                g.CompactW = Math.Min(560, 80 + msg.Length * 7);
            });
            if (Spotify.Connected) _ = Spotify.RefreshAsync();

            Discord.StatusChanged += () =>
            {
                var st = Discord.Status ?? "";
                bool bad = st.StartsWith("Discord hat abgelehnt") || st.StartsWith("Anmeldung") || st.StartsWith("Discord:")
                           || st.StartsWith("Keine") || st.StartsWith("Client-ID");
                if (!bad) return;
                Alert("discord-status", 10, g =>
                {
                    g.Banner = true;
                    g.Glyph = "\uE8BD";
                    g.Accent = Ui.Orange;
                    g.Title = "Discord verbindet nicht";
                    g.Subtitle = st;
                    g.CompactW = 470;
                    g.TapAction = () => { OpenSetup("discord"); return true; };
                });
            };
            Discord.ChannelChanged += OnDiscordChannel;
            // Nur neu aufbauen, wenn jemand kommt oder geht – Stummschalten & Co. ändern nur Abzeichen
            Discord.MembersChanged += () =>
            {
                if (voiceAct == null) return;
                if (voiceAct.NeedsRebuild) Rebuild(voiceAct);
                else voiceAct.Update();
            };
            Discord.SelfVoiceChanged += () => voiceAct?.Update();
            Discord.Notification += (title, body, icon, channel) => ShowMessage("Discord", title, body, icon, channel);
            if (Settings.DiscordEnabled) Discord.Start();
            // Teams: Seite und Pille nur, solange man gekoppelt in einer Besprechung ist
            Teams.ActiveChanged += OnTeamsActive;
            Teams.MeetingChanged += OnTeamsMeeting;
            if (Settings.TeamsEnabled) Teams.Start();
            HookAirPods();

            Downloads.Started += OnDownloadStarted;
            HookGames();
            Downloads.Completed += OnDownloadCompleted;
            Downloads.Cancelled += OnDownloadCancelled;
            if (Settings.ShowDownloads) Downloads.Start();

            Notifications.Received += OnWindowsNotification;
            if (Settings.MirrorNotifications) _ = Notifications.InitAsync();
        }

        bool teamsPairAsked;

        /// <summary>Noch nicht gekoppelt, aber in einer Besprechung: einmal anbieten, die Island mit Teams zu koppeln.</summary>
        void OnTeamsMeeting()
        {
            teamsAct?.Update();
            if (!Teams.Meeting.InMeeting) { teamsPairAsked = false; return; }
            if (Teams.Paired || teamsPairAsked || !Teams.Meeting.CanPair) return;
            teamsPairAsked = true;
            Alert("teams-pair", 12, g =>
            {
                g.Banner = true;
                g.IconFactory = s => Logos.Teams(s * 0.85);
                g.Accent = Logos.TeamsPurple;
                g.Title = "Mit Teams koppeln";
                g.Subtitle = "Antippen und in Teams auf „Zulassen“ klicken";
                g.CompactW = 430;
                g.TapAction = () => { Teams.Pair(); return true; };
            });
        }

        void OnTeamsActive()
        {
            if (Teams.Active)
            {
                if (teamsAct == null || !activities.Contains(teamsAct))
                {
                    teamsAct = new TeamsActivity(Teams);
                    Add(teamsAct);
                }
                else teamsAct.Update();
            }
            else if (teamsAct != null)
            {
                teamsAct.Finished = true;
                teamsAct = null;
                Relayout();
            }
        }

        void OnDiscordChannel()
        {
            if (Discord.Channel != null)
            {
                if (voiceAct == null || !activities.Contains(voiceAct))
                {
                    voiceAct = new DiscordVoiceActivity(Discord) { StopStream = StopDiscordStream };
                    Add(voiceAct);
                }
                else Rebuild(voiceAct);
            }
            else if (voiceAct != null)
            {
                voiceAct.Finished = true;
                voiceAct = null;
                Relayout();
            }
        }

        static readonly string[] CallWords = { "eingehender anruf", "ruft dich an", "ruft an", "incoming call", "is calling", "calling you", "videoanruf", "sprachanruf" };
        static readonly string[] MissedWords = { "verpasst", "missed" };

        /// <summary>Neue Nachricht oder eingehender Anruf (von Discord oder aus Windows-Mitteilungen).</summary>
        void ShowMessage(string app, string title, string body, string iconUrl, string channelId, string aumid = null)
        {
            var text = ((title ?? "") + " " + (body ?? "")).ToLowerInvariant();
            bool call = CallWords.Any(w => text.Contains(w)) && !MissedWords.Any(w => text.Contains(w));
            bool isDiscord = (app ?? "").IndexOf("discord", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isWhatsApp = (app ?? "").IndexOf("whatsapp", StringComparison.OrdinalIgnoreCase) >= 0;
            // andere Apps: die Farbe von „Neue Nachricht“ (Animationen) – nicht die Akzentfarbe, die kann Weiß sein
            Color accent = isDiscord ? DiscordVoiceActivity.Blurple : isWhatsApp ? Ui.Green
                : (app ?? "").IndexOf("teams", StringComparison.OrdinalIgnoreCase) >= 0 ? Color.FromRgb(0x7B, 0x83, 0xEB)   // Teams-Lila
                : EventColor("message", Ui.Blue);
            // eigene Farbe für diese App (Einstellungen → Animationen → Farbe pro App) geht vor
            Settings.SeenApps ??= new List<string>();
            RememberName(Settings.SeenApps, app);
            var appColor = NamedColor(Settings.AppColors, app);
            if (appColor.HasValue) accent = appColor.Value;
            Celebrate(call ? Ui.Green : accent, "message", exact: call ? null : appColor);
            if (Settings.MessageHistory)
            {
                MsgHistory.Insert(0, new MsgItem { App = app, Aumid = aumid, Title = title, Body = body, IconUrl = iconUrl, Call = call, IsDiscord = isDiscord, IsWhatsApp = isWhatsApp, Accent = call ? Ui.Green : accent });
                while (MsgHistory.Count > 30) MsgHistory.RemoveAt(MsgHistory.Count - 1);
                var panel = activities.OfType<MessagesActivity>().FirstOrDefault();
                if (panel != null) Rebuild(panel);
            }

            var a = Alert(call ? "call-in" : "msg", call ? 25 : 7, g =>
            {
                g.Banner = true;
                g.Glyph = call ? "\uE717" : "\uE8BD";
                g.GlyphFont = Ui.IconFont;
                g.Accent = call ? Ui.Green : accent;
                g.Title = string.IsNullOrWhiteSpace(title) ? app : title;
                g.Subtitle = string.IsNullOrWhiteSpace(body) ? (call ? "Eingehender Anruf" : app) : body;
                g.CompactW = 430;
                g.Buttons.Clear();
                g.RightFactory = null;
                // Logo der App, von der die Mitteilung kommt (WhatsApp, Teams, Outlook …)
                var logo = AppIcons.Get(aumid, app);
                if (logo != null) g.IconFactory = s => AppIcons.Element(logo, s);
                else if (isDiscord) g.IconFactory = s => Logos.Discord(s * 0.85);
                else g.IconFactory = null;
                if (!string.IsNullOrEmpty(iconUrl)) g.RightFactory = () => WebAvatar.Circle(iconUrl, 38);
                if (call && isDiscord && channelId != null && Discord.Connected)
                {
                    g.Buttons.Add(new ActionButton("\uE717", Ui.Br(Ui.Green), () => { Discord.Join(channelId); g.Finished = true; Relayout(); }));
                    g.Buttons.Add(new ActionButton("\uE778", Ui.Br(Ui.Red), () => { g.Finished = true; Relayout(); }));
                }
                else if (call)
                {
                    // WhatsApp, Teams, Discord ohne Verbindung \u2026: Knopf im Anruf-Fenster bzw. in der Windows-Mitteilung dr\u00FCcken
                    g.Buttons.Add(new ActionButton("\uE717", Ui.Br(Ui.Green), () => AnswerCall(g, app, aumid, true, isDiscord, isWhatsApp)));
                    g.Buttons.Add(new ActionButton("\uE778", Ui.Br(Ui.Red), () => AnswerCall(g, app, aumid, false, isDiscord, isWhatsApp)));
                }
                else if (!call && !string.IsNullOrWhiteSpace(title) && CanReply(app, aumid))
                {
                    // Antworten direkt aus der Island (nur Chat-Apps – bei Updates, Mails, Systemmeldungen gibt es nichts zu antworten)
                    string sender = title, msg = body, icon = iconUrl, ch = channelId, id = aumid;
                    g.Buttons.Add(new ActionButton("\uE97A", Ui.Br(accent), () =>
                    {
                        g.Finished = true;
                        StartReply(app, sender, msg, icon, ch, id, accent);
                    }));
                }
                // Antippen: zur App, von der die Mitteilung kommt
                g.TapAction = () => { OpenSourceApp(app, aumid, isDiscord, isWhatsApp); g.Finished = true; Relayout(); return true; };
            });
            Rebuild(a);
        }

        /// <summary>Chat-Apps, in denen man auf eine Nachricht antworten kann.</summary>
        static readonly string[] ChatApps = { "whatsapp", "discord", "teams", "telegram", "signal", "messenger", "slack", "instagram", "skype", "threema", "element", "vorschau" };
        // Smartphone-Link: Mitteilungen vom Handy – Antworten klappt dort nicht zuverlässig, darum standardmäßig ohne Knopf
        static readonly string[] PhoneLinkIds = { "smartphone-link", "smartphone link", "phone link", "yourphone", "phoneexperience" };

        /// <summary>Standard ohne eigene Einstellung: Chat-Apps mit Antworten-Knopf, Smartphone-Link und alles andere ohne.</summary>
        public static bool DefaultReply(string app, string aumid = null)
        {
            string s = ((app ?? "") + " " + (aumid ?? "")).ToLowerInvariant();
            if (PhoneLinkIds.Any(c => s.Contains(c))) return false;
            return ChatApps.Any(c => s.Contains(c));
        }

        /// <summary>Antworten-Knopf zeigen? Eigene Wahl pro App (Einstellungen → Hinweise) geht vor dem Standard.</summary>
        bool CanReply(string app, string aumid)
        {
            if (!string.IsNullOrWhiteSpace(app) && Settings.ReplyApps != null)
                foreach (var kv in Settings.ReplyApps)
                    if (string.Equals(kv.Key, app.Trim(), StringComparison.OrdinalIgnoreCase)) return kv.Value;
            return DefaultReply(app, aumid);
        }

        async void AnswerCall(GenericActivity g, string app, string aumid, bool accept, bool isDiscord, bool isWhatsApp)
        {
            g.Finished = true;
            Relayout();
            bool ok = await CallUi.AnswerAsync(app, accept);
            if (ok) return;
            // Knopf nicht gefunden → App öffnen, dort annehmen
            if (accept) OpenSourceApp(app, aumid, isDiscord, isWhatsApp);
            Alert("call-ui", 4, a =>
            {
                a.Glyph = "";
                a.Accent = Ui.Orange;
                a.LeftText = accept ? "In der App annehmen" : "Ablehnen nicht gefunden";
                a.RightText = app;
                a.CompactW = 300;
            });
        }

        /// <summary>Discord-Stream (Go Live) beenden – über den Knopf im Discord-Fenster.</summary>
        async void StopDiscordStream()
        {
            bool ok = await DiscordUi.StopStreamAsync(() => Dispatcher.Invoke(() => Open("discord://")));
            Alert("dc-stream", 3, g =>
            {
                g.Glyph = "";
                g.Accent = ok ? DiscordVoiceActivity.Blurple : Ui.Gray;
                g.LeftText = ok ? "Stream beendet" : "Kein Stream gefunden";
                g.RightText = ok ? "Discord" : "";
                g.CompactW = 260;
            });
        }

        // ---- Antworten aus der Island ----
        void StartReply(string app, string sender, string msg, string icon, string channelId, string aumid, Color accent)
        {
            var r = new ReplyActivity(this, app, sender, msg, icon, channelId, aumid, accent) { Host = this, ExpiresAt = DateTime.Now.AddMinutes(5) };
            Add(r);
            Expand(r);
        }

        static bool IsDiscordApp(string app) => (app ?? "").IndexOf("discord", StringComparison.OrdinalIgnoreCase) >= 0;
        static bool IsWhatsAppApp(string app) => (app ?? "").IndexOf("whatsapp", StringComparison.OrdinalIgnoreCase) >= 0;
        static bool IsDiscordDm(ReplyActivity r) => IsDiscordApp(r.App) && !string.IsNullOrEmpty(r.ChannelId) && !(r.Sender ?? "").Contains("(#");

        /// <summary>Wie wird die Antwort zugestellt? (Hinweis unter dem Eingabefeld)</summary>
        public static string ReplyHint(ReplyActivity r, bool autoSend)
        {
            bool direct = IsWhatsAppApp(r.App) || IsDiscordDm(r);
            if (direct) return autoSend ? "Enter: sendet sofort – unsichtbar, wenn der Chat in " + r.App + " offen ist, sonst kurz über die App." : "Enter: öffnet den Chat und fügt die Antwort ein – du sendest selbst.";
            if (IsDiscordApp(r.App)) return "Enter: springt in den Kanal und fügt die Antwort ein – du sendest selbst.";
            return "Enter: öffnet " + (string.IsNullOrEmpty(r.App) ? "die App" : r.App) + " und fügt die Antwort ein.";
        }

        /// <summary>
        /// Antwort zustellen: App nach vorn, richtigen Chat öffnen (WhatsApp: Suche, Discord: Direktlink bzw. Schnellsuche),
        /// Text einfügen und – bei WhatsApp / Discord-DMs, wenn erlaubt – absenden.
        /// </summary>
        string lastBgProbe = "";

        public async void SendReply(ReplyActivity r, string text)
        {
            r.Finished = true;
            IntPtr prevWin = typingPrev;               // Fenster, in dem du vor dem Antworten warst
            EndTyping(false);
            Collapse();

            // 1. Versuch: unsichtbar senden (Chat ist in der App schon offen) – dein Fenster bleibt vorne
            if (Settings.ReplyAutoSend && Settings.ReplyBackground)
            {
                string app = r.App, aumid = r.Aumid, who = r.Sender;
                BackgroundReply.Probe probe = null;
                bool bg = await Task.Run(() => BackgroundReply.TrySend(app, aumid, who, text, out probe));
                if (bg)
                {
                    if (prevWin != IntPtr.Zero && prevWin != hwnd) AiNative.ForceForeground(prevWin);
                    ReplyDone(r, text, true, true);
                    return;
                }
                lastBgProbe = app + ": " + probe;   // warum nicht (für /test?event=replyprobe)
            }

            var appWinBefore = AppActivator.FindWindow(r.App, r.Aumid);
            bool appWasHidden = appWinBefore == IntPtr.Zero || BackgroundReply.Minimized(appWinBefore);
            string oldClip = null;
            try { if (Clipboard.ContainsText()) oldClip = Clipboard.GetText(); } catch { }
            bool sent = false, pasted = false;
            try
            {
                bool wa = IsWhatsAppApp(r.App), dc = IsDiscordApp(r.App), dm = IsDiscordDm(r);
                bool launched;
                if (dm) { Open("discord://-/channels/@me/" + r.ChannelId); launched = true; }
                else launched = AppActivator.Activate(r.App, r.Aumid);
                if (!launched)
                {
                    if (wa) Open("whatsapp://");
                    else if (dc) Open("discord://");
                    else { Alert("reply", 4, g => { g.Banner = true; g.Glyph = ""; g.Accent = Ui.Orange; g.Title = "App nicht gefunden"; g.Subtitle = r.App; }); return; }
                }
                await Task.Delay(dm ? 1400 : 900);

                if (wa)
                {
                    // Chat über die Suche öffnen
                    ClipSet(r.Sender);
                    WindowList.Key(0x46, true);          // Strg+F
                    await Task.Delay(350);
                    WindowList.Key(0x41, true);          // alles markieren (alte Suche ersetzen)
                    WindowList.SendPaste();
                    await Task.Delay(1100);
                    WindowList.Key(0x0D);                // Enter → erster Treffer
                    await Task.Delay(700);
                }
                else if (dc && !dm)
                {
                    // Server-Kanal: Schnellsuche (Strg+K) mit dem Kanalnamen
                    var s = r.Sender ?? "";
                    int a = s.IndexOf("(#");
                    string chan = a >= 0 ? s.Substring(a + 1).Split(',', ')')[0].Trim() : s;
                    ClipSet(chan);
                    WindowList.Key(0x4B, true);          // Strg+K
                    await Task.Delay(400);
                    WindowList.SendPaste();
                    await Task.Delay(700);
                    WindowList.Key(0x0D);
                    await Task.Delay(600);
                }

                ClipSet(text);
                WindowList.SendPaste();
                pasted = true;
                if ((wa || dm) && Settings.ReplyAutoSend)
                {
                    await Task.Delay(250);
                    WindowList.Key(0x0D);                // absenden
                    sent = true;
                }
                await Task.Delay(400);
            }
            catch (Exception ex) { Program.Log(ex); }
            finally
            {
                if (oldClip != null) ClipSet(oldClip);
            }
            // gesendet → zurück, wo du warst; App wieder minimieren, wenn sie vorher weg war
            if (sent && Settings.ReplyReturn && prevWin != IntPtr.Zero && prevWin != hwnd)
            {
                await Task.Delay(350);
                var appWin = AppActivator.FindWindow(r.App, r.Aumid);
                if (appWasHidden && appWin != IntPtr.Zero && appWin != prevWin) AiNative.ShowWindow(appWin, 6);   // SW_MINIMIZE
                AiNative.ForceForeground(prevWin);
            }
            ReplyDone(r, text, sent, pasted);
        }

        void ReplyDone(ReplyActivity r, string text, bool sent, bool pasted)
        {
            Alert("reply", 3.5, g =>
            {
                g.Banner = true;
                g.Glyph = sent ? "" : "";
                g.Accent = sent ? Ui.Green : Ui.Accent;
                g.Title = sent ? "Gesendet an " + r.Sender : pasted ? "Antwort eingefügt" : "Antwort nicht zugestellt";
                g.Subtitle = sent ? text : pasted ? "Prüfen und mit Enter senden" : r.App;
            });
        }

        static void ClipSet(string s)
        {
            for (int i = 0; i < 3; i++)
            {
                try { Clipboard.SetText(s ?? ""); return; }
                catch { System.Threading.Thread.Sleep(40); }
            }
        }

        /// <summary>Die App öffnen, von der eine Mitteilung kam (offenes Fenster nach vorne, sonst starten).</summary>
        void OpenSourceApp(string app, string aumid, bool isDiscord, bool isWhatsApp)
        {
            if (AppActivator.Activate(app, aumid)) return;
            if (isDiscord) Open("discord://");
            else if (isWhatsApp) Open("whatsapp://");
        }

        void OnWindowsNotification(string app, string title, string body, string aumid)
        {
            if (!Settings.MirrorNotifications || fsHidden) return;
            app ??= "";
            if (app.IndexOf("Dynamic Island", StringComparison.OrdinalIgnoreCase) >= 0) return;
            if (app.IndexOf("discord", StringComparison.OrdinalIgnoreCase) >= 0 && Discord.Connected) return; // kommt direkt von Discord
            if (IsClaudeApp(app, aumid)) { OnClaudeToast(title, body, aumid); return; }
            // Akku und Energie (Energiesparmodus, Akku schwach, Laden …) zeigt die Island mit ihren eigenen Laptop-Animationen –
            // die Windows-Mitteilung dazu nicht noch einmal als Nachricht
            if (IsPowerToast(app, title, body, aumid)) return;
            ShowMessage(app, title, body, null, null, aumid);
        }

        /// <summary>Windows-Mitteilung zu Akku/Energie? (System-Absender + passende Wörter oder eine Akku-/Energie-AppId)</summary>
        static bool IsPowerToast(string app, string title, string body, string aumid)
        {
            string id = aumid ?? "";
            foreach (var k in new[] { "Battery", "EnergySaver", "PowerSettings", "PowerManagement" })   // nicht nur „Power“: PowerToys, PowerShell … sind keine Energie-Meldungen
                if (id.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            // nur Absender von Windows selbst – eine Chat-Nachricht mit „Akku“ im Text bleibt eine Nachricht
            string a = (app ?? "").Trim();
            bool system = id.StartsWith("Windows.SystemToast", StringComparison.OrdinalIgnoreCase)
                || id.StartsWith("windows.immersivecontrolpanel", StringComparison.OrdinalIgnoreCase)
                || a.Length == 0 || a.Equals("Windows", StringComparison.OrdinalIgnoreCase) || a.Equals("System", StringComparison.OrdinalIgnoreCase)
                || a.Equals("Einstellungen", StringComparison.OrdinalIgnoreCase) || a.Equals("Settings", StringComparison.OrdinalIgnoreCase)
                || a.StartsWith("Microsoft Windows", StringComparison.OrdinalIgnoreCase);
            if (!system) return false;
            string t = (title ?? "") + " " + (body ?? "");
            foreach (var k in new[] { "Akku", "Batterie", "Energie", "Strom", "Netzteil", "Ladegerät", "aufladen", "Battery", "Energy", "Power", "charg", "plugged" })
                if (t.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        static bool IsClaudeApp(string app, string aumid) =>
            string.Equals((app ?? "").Trim(), "Claude", StringComparison.OrdinalIgnoreCase)
            || (app ?? "").StartsWith("Claude ", StringComparison.OrdinalIgnoreCase)
            || (aumid ?? "").IndexOf("Anthropic", StringComparison.OrdinalIgnoreCase) >= 0
            || (aumid ?? "").IndexOf("Claude", StringComparison.OrdinalIgnoreCase) >= 0;

        static readonly string[] ClaudeWaitWords = { "permission", "erlaubnis", "input", "waiting", "wartet", "needs", "braucht", "approve", "genehmig", "question", "frage", "antwort" };

        /// <summary>
        /// Mitteilung der Claude-App (fertig / wartet). Kam gerade schon ein Hook-Signal, zeigt die Island das bereits
        /// (Kreis + „Claude ist fertig“) – dann nicht doppelt. Sonst als Claude-Meldung in der eingestellten Farbe
        /// statt als weiße Chat-Nachricht (die Akzentfarbe kann Weiß sein).
        /// </summary>
        void OnClaudeToast(string title, string body, string aumid)
        {
            title = Ui.OneLine(title); body = Ui.OneLine(body);
            if (Settings.ClaudeEnabled && (DateTime.Now - Claude.LastEvent).TotalSeconds < 45) return;
            var text = ((title ?? "") + " " + (body ?? "")).ToLowerInvariant();
            bool waiting = ClaudeWaitWords.Any(w => text.Contains(w));
            var col = waiting ? Ui.Yellow : ClaudeActivity.DoneColor();
            bool genericTitle = string.IsNullOrWhiteSpace(title) || title.Trim().Equals("Claude", StringComparison.OrdinalIgnoreCase);
            string t = genericTitle ? (waiting ? "Claude wartet auf dich" : "Claude ist fertig") : Short(title.Trim(), 40);
            string sub = Short(string.IsNullOrWhiteSpace(body) ? "Claude" : body.Trim(), 70);
            Func<bool> tap = () => { OpenSourceApp("Claude", aumid, false, false); return true; };
            if (SpotlightOn("claude"))
            {
                // „wartet“ ohne Häkchen-Ecke (eigene Kennung), „fertig“ wie die Hook-Meldung
                if (waiting) Spotlight(() => Logos.Claude(22, 1, col), col, t, sub, 6, tap, "claudewait", col);
                else SpotlightE("claude", ClaudeDoneIcon, Logos.ClaudeOrange, t, sub, 5, tap, col);
                return;
            }
            Celebrate(col, "claude");
            Alert(waiting ? "claude-wait" : "claude-toast", 6, g =>
            {
                g.Banner = true;
                g.Glyph = waiting ? "!" : "✻";
                g.GlyphFont = Ui.SymbolFont;
                if (!waiting) g.IconFactory = sz => Logos.Claude(sz, 1, col);
                g.Accent = col;
                g.TitleColor = col;
                g.Title = t;
                g.Subtitle = sub;
                g.CompactW = 380;
                g.Buttons.Clear();
                g.RightFactory = null;
                g.TapAction = tap;
            });
        }

        static string Short(string s, int n) => string.IsNullOrEmpty(s) || s.Length <= n ? s : s.Substring(0, n - 1) + "…";

        // ---- Spiele-Downloads (Steam, Epic) ----
        bool gamesHooked;

        void HookGames()
        {
            if (gamesHooked) return;
            gamesHooked = true;
            Games.Started += d =>
            {
                var g = new GenericActivity
                {
                    Id = "game-" + d.Key,
                    Host = this,
                    Priority = 45,
                    Glyph = "",
                    Accent = Ui.Accent,
                    CompactW = 300,
                    BarInCompact = false
                };
                g.Ticker = a => GameText(a, d);
                GameText(g, d);
                gameActs[d.Key] = g;
                Add(g);
            };
            Games.Progress += d => { if (gameActs.TryGetValue(d.Key, out var g)) { bool had = g.Progress.HasValue; GameText(g, d); if (had != g.Progress.HasValue) Rebuild(g); } };
            Games.Stopped += d => { if (gameActs.TryGetValue(d.Key, out var g)) { g.Finished = true; gameActs.Remove(d.Key); Relayout(); } };
            Games.Completed += d =>
            {
                if (gameActs.TryGetValue(d.Key, out var g)) { g.Finished = true; gameActs.Remove(d.Key); }
                if (SpotlightOn("download"))
                {
                    SpotlightE("download", () => Ui.Glyph("", 18, Ui.Br(Ui.Green)), Ui.Green, d.Name, d.Store + " · bereit zum Spielen", 5);
                    return;
                }
                Celebrate(Ui.Green, "download");
                Alert("game-done", 7, a =>
                {
                    a.Banner = true;
                    a.Glyph = "";
                    a.Accent = Ui.Green;
                    a.Title = d.Name;
                    a.Subtitle = d.Store + " · fertig geladen – bereit zum Spielen";
                    a.CompactW = 410;
                    a.Buttons.Clear();
                    a.RightFactory = () => Ui.Glyph("", 20, Ui.Br(Ui.Green));
                });
            };
        }

        static void GameText(GenericActivity a, GameDownload d)
        {
            var p = d.Progress;
            a.LeftText = Short(d.Name, 20);
            a.RightText = p.HasValue ? Math.Floor(p.Value * 100) + " %" : "lädt";
            a.Title = d.Name;
            string sub = d.Store;
            if (d.Speed > 1024) sub += " · " + DownloadWatcher.FormatSize((long)d.Speed) + "/s";
            if (p.HasValue) sub += " · " + DownloadWatcher.FormatSize(d.Done) + " von " + DownloadWatcher.FormatSize(d.Total);
            if (p.HasValue && d.Speed > 1024 && d.Total > d.Done)
            {
                var left = TimeSpan.FromSeconds((d.Total - d.Done) / d.Speed);
                sub += left.TotalMinutes < 1 ? " · gleich fertig" : left.TotalHours < 1 ? $" · noch {(int)Math.Ceiling(left.TotalMinutes)} Min" : $" · noch {(int)left.TotalHours} Std {left.Minutes} Min";
            }
            if (p.HasValue && (DateTime.Now - d.LastChange).TotalSeconds > 45) sub += " · pausiert?";
            a.Subtitle = sub;
            a.Progress = p;
            a.BarColors = ((IslandWindow)Application.Current.MainWindow)?.WaitColors("work");
        }

        void OnDownloadStarted(DownloadItem it)
        {
            var g = new GenericActivity
            {
                Id = "dl-" + it.Key,
                Priority = 40,
                Glyph = "\uE896",
                Accent = Ui.Accent,
                LeftText = Short(it.Name, 22),
                RightText = DownloadWatcher.FormatSize(it.Size),
                RightColor = Ui.WhiteC,
                Title = it.Name,
                Subtitle = "Wird heruntergeladen …",
                CompactW = 300
            };
            g.Buttons.Add(new ActionButton("\uE8B7", Ui.Br(Ui.WhiteC, 40), OpenDownloadsFolder));
            g.Ticker = a =>
            {
                a.LeftText = Short(it.Name, 22);
                a.Title = it.Name;
                a.RightText = DownloadWatcher.FormatSize(it.Size);
                a.Subtitle = it.Speed > 1024 ? "Lädt · " + DownloadWatcher.FormatSize((long)it.Speed) + "/s" : "Wird heruntergeladen …";
            };
            dlActs[it.Key] = g;
            Add(g);
        }

        void OnDownloadCompleted(DownloadItem it)
        {
            if (dlActs.TryGetValue(it.Key, out var act)) { act.Finished = true; dlActs.Remove(it.Key); }
            var path = it.FinalPath;
            if (SpotlightOn("download"))
            {
                SpotlightE("download", () => Ui.Glyph("", 18, Ui.Br(Ui.Green)), Ui.Green, it.Name,
                          "Download fertig · " + DownloadWatcher.FormatSize(it.Size) + " · Tippen zum Öffnen", 5,
                          () => { OpenFile(path); return true; });
                return;
            }
            Celebrate(Ui.Green, "download");
            var a = Alert("dl-done", 7, g =>
            {
                g.Banner = true;
                g.Glyph = "\uE73E";
                g.Accent = Ui.Green;
                g.Title = it.Name;
                g.Subtitle = "Download fertig · " + DownloadWatcher.FormatSize(it.Size) + " · Tippen zum Öffnen";
                g.CompactW = 430;
                g.Buttons.Clear();
                g.Buttons.Add(new ActionButton("\uE8B7", Ui.Br(Ui.WhiteC, 40), () => ShowInFolder(path)));
                g.TapAction = () => { OpenFile(path); return true; };
            });
            Rebuild(a);
        }

        void OnDownloadCancelled(DownloadItem it)
        {
            if (!dlActs.TryGetValue(it.Key, out var act)) return;
            act.Finished = true;
            dlActs.Remove(it.Key);
            Relayout();
        }

        public void OpenFile(string path) => Open(path);

        public void ShowInFolder(string path)
        {
            try { Process.Start("explorer.exe", "/select,\"" + path + "\""); }
            catch (Exception ex) { Program.Log(ex); }
        }

        public void OpenDownloadsFolder() => Open(Downloads.Folder ?? Native.DownloadsFolder());

        public void ShowDownloads()
        {
            var a = activities.OfType<DownloadsActivity>().FirstOrDefault() ?? new DownloadsActivity(this);
            a.Reload();
            a.ExpiresAt = DateTime.Now.AddSeconds(20);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        public void ShowShortcuts()
        {
            var a = activities.OfType<ShortcutsActivity>().FirstOrDefault() ?? new ShortcutsActivity(this);
            a.ExpiresAt = DateTime.Now.AddSeconds(20);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        public void RunShortcut(ShortcutConfig sc)
        {
            Collapse();
            try { Shortcuts.Launch(sc.Target); }
            catch (Exception ex)
            {
                Program.Log(ex);
                Alert("sc-err", 3, g =>
                {
                    g.Glyph = "\uE783";
                    g.Accent = Ui.Red;
                    g.LeftText = "Nicht gefunden";
                    g.RightText = sc.Name;
                    g.RightColor = Ui.Gray;
                    g.CompactW = 300;
                });
            }
        }

        DateTime playerWanted = DateTime.MinValue;
        /// <summary>Du hast den Player gerade ausdrücklich geöffnet → auch pausiert/ohne Musik zeigen (2 Min.).</summary>
        bool PlayerWanted => (DateTime.Now - playerWanted).TotalMinutes < 2;

        public void ShowPlayer()
        {
            // Früher: lief nichts, öffnete „Zurück zum Player“ wieder die Playlist-Liste (Schleife).
            // Jetzt: Player immer zeigen, auch pausiert oder wenn gerade nichts läuft.
            playerWanted = DateTime.Now;
            if (Spotify.Connected) SyncSpotify();
            SyncMedia();
            var p = PlayerAct();
            if (p != null) { Expand(p); return; }
            if (Spotify.Connected) { ShowSpotifyPlaylists(); return; } // Spotify-Player ließ sich nicht anlegen → Playlists
            Open("spotify:"); // nicht verbunden und nichts läuft → Spotify starten
        }

        void ShowSpotifyList(bool devicesMode)
        {
            var a = activities.OfType<SpotifyListActivity>().FirstOrDefault(x => x.Devices == devicesMode && !x.Queue)
                    ?? new SpotifyListActivity(this, Spotify, devicesMode);
            a.ExpiresAt = DateTime.Now.AddSeconds(30);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
            a.Reload();
        }

        public void ShowSpotifyDevices() => ShowSpotifyList(true);
        public void ShowSpotifyPlaylists() => ShowSpotifyList(false);

        public void ShowApps()
        {
            var a = activities.OfType<AppSwitcherActivity>().FirstOrDefault() ?? new AppSwitcherActivity(this);
            a.Reload();
            a.ExpiresAt = DateTime.Now.AddSeconds(20);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        public void SwitchTo(IntPtr window)
        {
            Collapse();
            WindowList.Activate(window);
        }

        public void ShowBrightness()
        {
            var a = activities.OfType<BrightnessActivity>().FirstOrDefault() ?? new BrightnessActivity(this);
            a.ExpiresAt = DateTime.Now.AddSeconds(30);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
            a.Reload();
        }

        // =================================================================
        //  AirPods
        // =================================================================
        void HookAirPods()
        {
            try
            {
                AirPodsEngine.ImportOldSettings(Settings);
                Settings.Save();
                AirPods = new AirPodsEngine(Settings, Dispatcher);

                // Case neben dem PC geöffnet → Akku-Karte wie am iPhone.
                // Aber nur, wenn eigene AirPods mit diesem PC gekoppelt sind – sonst klappte die Island
                // bei jedem fremden AirPods-Case in der Nähe auf („Bluetooth geht ohne Grund auf“).
                // „Gekoppelt“ reichte nicht: dann klappte jedes fremde Case in der Nähe (oder ein flackerndes eigenes) die
                // Island auf. Jetzt nur, wenn deine AirPods wirklich mit dem PC verbunden sind – nach dem Öffnen
                // verbinden sie sich meist innerhalb weniger Sekunden, darum kurz darauf warten.
                AirPods.CaseOpened += async st =>
                {
                    for (int i = 0; i < 5 && !AirPodsConnected; i++) await Task.Delay(1500);
                    if (AirPodsConnected && expandedAct == null) ShowAirPods(true);
                };
                AirPods.StatusChanged += st =>
                {
                    var a = activities.OfType<AirPodsActivity>().FirstOrDefault();
                    if (a != null && a.Changed()) Rebuild(a);
                    RefreshAirPodsTile();
                };
                AirPods.EndpointChanged += name =>
                {
                    // AirPods verbunden → wie jedes Gerät: Licht/Hüpfen nach „Gerät verbunden“, eigene Gerätefarbe
                    if (name != null && lastAirEndpoint == null && (DateTime.Now - startedAt).TotalSeconds > 15)   // nicht beim Start der Island
                    {
                        Settings.SeenDevices ??= new List<string>();
                        RememberName(Settings.SeenDevices, name);
                        Celebrate(Ui.Purple, "device", exact: NamedColor(Settings.DeviceColors, name));
                    }
                    lastAirEndpoint = name;
                    var a = activities.OfType<AirPodsActivity>().FirstOrDefault();
                    if (a != null) Rebuild(a);
                    RefreshAirPodsTile();
                };
                AirPods.Notify += (title, text) => Alert("airpods-low", 6, g =>
                {
                    g.Banner = true;
                    g.Glyph = "\uE7F6";
                    g.Accent = Ui.Red;
                    g.Title = title;
                    g.Subtitle = text;
                    g.CompactW = 380;
                    g.TapAction = () => { ShowAirPods(); return true; };
                });
                AirPods.EarPause += paused => Alert("airpods-ear", 2.5, g =>
                {
                    g.Glyph = "\uE7F6";
                    g.Accent = Ui.WhiteC;
                    g.LeftText = paused ? "AirPod herausgenommen" : "AirPods eingesetzt";
                    g.RightText = paused ? "Pausiert" : "Weiter";
                    g.RightColor = Ui.Gray;
                    g.CompactW = 310;
                });

                if (Settings.AirPodsEnabled)
                {
                    // Die alte separate App würde doppelt pausieren → beenden, die Island übernimmt.
                    var retired = AirPodsEngine.RetireOldApp();
                    if (!string.IsNullOrEmpty(retired)) Program.Log(new Exception("AirPods: " + retired));
                    AirPods.Start();
                }
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        string lastAirEndpoint;
        readonly DateTime startedAt = DateTime.Now;
        bool? pairedAirPods;
        DateTime pairedAirPodsChecked;

        /// <summary>Sind AirPods mit diesem PC gekoppelt? (alle 10 Minuten neu geprüft)</summary>
        async Task<bool> HasPairedAirPodsAsync()
        {
            if (pairedAirPods.HasValue && (DateTime.Now - pairedAirPodsChecked).TotalMinutes < 10) return pairedAirPods.Value;
            bool found = false;
            try
            {
                var sel = Windows.Devices.Bluetooth.BluetoothDevice.GetDeviceSelectorFromPairingState(true);
                var list = await Windows.Devices.Enumeration.DeviceInformation.FindAllAsync(sel);
                found = list.Any(d => IsAirPodsName(d.Name));
            }
            catch (Exception ex) { Program.Log(ex); }
            pairedAirPods = found;
            pairedAirPodsChecked = DateTime.Now;
            return found;
        }

        string lastAirKey = "";
        bool btHooked;

        /// <summary>Kachel „AirPods“ in der Übersicht: erscheint beim Verbinden, zeigt den Akku.</summary>
        void RefreshAirPodsTile()
        {
            if (!btHooked) { btHooked = true; bt.Changed += RefreshAirPodsTile; }
            var k = dashboard.AirPodsKey;
            if (k == lastAirKey) return;
            lastAirKey = k;
            Rebuild(dashboard);
        }

        /// <summary>Sind deine AirPods gerade mit dem PC verbunden?</summary>
        public bool AirPodsConnected => AirPods != null && AirPods.Running && (AirPods.EndpointName != null || AirPods.Aap.Connected);

        /// <summary>Verbundene normale Kopfhörer (AirPods ausgenommen, die haben ihre eigene Seite).</summary>
        public BtDev StandardHeadphones => bt.Headphones(n => Settings.AirPodsEnabled && IsAirPodsName(n));   // ohne AirPods-Funktionen zählen AirPods als Kopfhörer

        /// <summary>Akkustand eines verbundenen Bluetooth-Geräts (falls Windows ihn kennt).</summary>
        // ---- Logitech: Akku von Maus / Tastatur ----
        List<LogiDevice> logi = new List<LogiDevice>();
        bool logiScanned;
        readonly Dictionary<string, int> logiWarned = new Dictionary<string, int>();
        public IReadOnlyList<LogiDevice> LogiDevices => Settings.LogitechEnabled ? logi : new List<LogiDevice>();

        async void PollLogitech()
        {
            List<LogiDevice> now;
            try { now = await Logitech.ScanAsync(); } catch (Exception ex) { Program.Log(ex); return; }
            if (now == null) return;
            bool first = !logiScanned;
            logiScanned = true;
            var before = logi;
            // schlafende Geräte (Maus in Ruhe antwortet nicht) mit dem letzten Wert behalten – bis 24 Stunden
            foreach (var o in before)
                if (!now.Any(x => x.Name == o.Name) && (DateTime.Now - o.SeenAt).TotalHours < 24) { o.Asleep = true; now.Add(o); }
            logi = now;
            foreach (var d in now)
            {
                if (d.Asleep) continue;   // schläft: alter Wert, keine neue Meldung
                var old = before.FirstOrDefault(x => x.Name == d.Name);
                // eingeschaltet / neu verbunden
                // wenig Akku: bei 15 % und 5 % je einmal (zurückgesetzt, sobald geladen wird)
                if (d.Charging || d.Full) logiWarned.Remove(d.Name);
                else
                {
                    int warnAt = Math.Max(5, Math.Min(50, Settings.LogitechWarnAt));   // nur unter dieser Grenze melden, nochmal bei 5 %
                    int level = d.Percent <= 5 ? 5 : d.Percent <= warnAt ? warnAt : 0;
                    logiWarned.TryGetValue(d.Name, out int warned);
                    if (level > 0 && (warned == 0 || level < warned))
                    {
                        logiWarned[d.Name] = level;
                        LogiAlert(d, d.Name + ": Akku " + d.Percent + " %", level == 5 ? "Fast leer – bitte laden" : "Bald aufladen", level == 5 ? Ui.Red : Ui.Orange);
                    }
                }
            }
            if (expandedAct is BluetoothActivity) Rebuild(expandedAct);
        }

        static Color LogiColor(LogiDevice d) => d.Charging || d.Full ? Ui.Green : d.Percent <= 5 ? Ui.Red : d.Percent <= 15 ? Ui.Orange : Ui.Teal;

        void LogiAlert(LogiDevice d, string title, string sub, Color c)
        {
            Alert("logi-" + d.Key, 6, g =>
            {
                g.Banner = true;
                g.Glyph = d.Glyph;
                g.Accent = c;
                g.Title = title;
                g.Subtitle = sub;
                g.Progress = d.Percent / 100.0;
                g.Category = "device";
                g.TapAction = () => { ShowLogitech(); return true; };
            });
        }

        /// <summary>Alle Logitech-Geräte mit Akku (Kachel „Maus &amp; Tastatur“).</summary>
        public void ShowLogitech()
        {
            var a = new GenericActivity
            {
                Id = "logitech",
                Glyph = "",
                Accent = Ui.Teal,
                ExpiresAt = DateTime.Now.AddSeconds(30),
                Ticker = g =>
                {
                    var list = LogiDevices;
                    g.Title = "Maus & Tastatur";
                    if (list.Count == 0)
                    {
                        g.LeftText = "Logitech";
                        g.Subtitle = !Settings.LogitechEnabled ? "Aus – Einstellungen → Hinweise" : logiScanned ? "Kein kabelloses Logitech-Gerät gefunden" : "Suche …";
                        g.Detail = null; g.Progress = null; g.RightText = "";
                        return;
                    }
                    var low = list.OrderBy(x => x.Percent).First();
                    g.LeftText = low.Name;
                    g.RightText = low.Percent + " %";
                    g.Accent = LogiColor(low);
                    g.Subtitle = string.Join("  ·  ", list.Select(x => x.Name + " " + x.Percent + " %" + (x.Charging ? " ⚡" : "")));
                    g.Detail = string.Join("\n", list.Select(x => x.Name + ": " + (x.Full ? "voll geladen" : x.Charging ? "lädt, " + x.Percent + " %" : x.Percent + " %") + (x.Asleep ? " · Ruhezustand (zuletzt " + x.SeenAt.ToString("HH:mm") + ")" : "")));
                    g.Progress = low.Percent / 100.0;
                }
            };
            a.Ticker(a);
            var old = activities.FirstOrDefault(x => x.Id == "logitech");
            if (old != null) old.Finished = true;
            Add(a);
            Expand(a);
            PollLogitech();
        }

        public int? BtBatteryOf(string name) => bt.Connected.FirstOrDefault(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase))?.Battery;

        bool IsAirPodsName(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            var f = Settings.AirPodsNameFilter;
            return n.IndexOf("AirPods", StringComparison.OrdinalIgnoreCase) >= 0
                   || (!string.IsNullOrWhiteSpace(f) && n.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>Bluetooth-Seite: AirPods verbunden → AirPods-Menü, andere Kopfhörer → Kopfhörer-Seite, sonst Bluetooth.</summary>
        public void ShowBluetooth(bool plain = false)
        {
            if (!plain && AirPodsConnected) { ShowAirPods(); return; }
            if (!plain && StandardHeadphones != null) { ShowHeadphones(); return; }
            var a = activities.OfType<BluetoothActivity>().FirstOrDefault() ?? new BluetoothActivity(this);
            a.ExpiresAt = DateTime.Now.AddSeconds(60);
            if (activities.Contains(a)) { a.Reload(); Rebuild(a); }
            else Add(a);
            Expand(a);
        }

        public void ShowHeadphones()
        {
            var a = activities.OfType<HeadphonesActivity>().FirstOrDefault() ?? new HeadphonesActivity(this);
            a.ExpiresAt = DateTime.Now.AddSeconds(30);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        /// <summary>AirPods-Karte öffnen. auto = vom Öffnen des Case ausgelöst (schließt sich nach ein paar Sekunden).</summary>
        public void ShowAirPods(bool auto = false)
        {
            var a = activities.OfType<AirPodsActivity>().FirstOrDefault() ?? new AirPodsActivity(this);
            a.ExpiresAt = DateTime.Now.AddSeconds(auto ? 8 : 30);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            if (auto && (setupWin != null || menuOpen)) return;
            Expand(a);
        }

        public void ShowSound()
        {
            var a = activities.OfType<SoundActivity>().FirstOrDefault() ?? new SoundActivity(this, Audio);
            a.Reload();
            a.ExpiresAt = DateTime.Now.AddSeconds(30);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        public void SwitchOutput(SoundActivity panel, AudioDevice dev)
        {
            if (dev.IsDefault) return;
            if (Audio.SetDefault(dev.Id))
            {
                panel.Reload();
                panel.ExpiresAt = DateTime.Now.AddSeconds(30);
                Rebuild(panel);
            }
            else
            {
                Alert("snd-err", 3, g =>
                {
                    g.Glyph = "\uE7F5";
                    g.Accent = Ui.Red;
                    g.LeftText = "Wechsel nicht möglich";
                    g.CompactW = 280;
                    g.TapAction = () => { Open("ms-settings:sound"); return true; };
                });
            }
        }

        public void LockPc()
        {
            if (Native.LockDisabledByPolicy)
            {
                Alert("lock", 5, g =>
                {
                    g.Banner = true;
                    g.Glyph = "\uE72E";
                    g.Accent = Ui.Red;
                    g.Title = "Sperren ist in Windows abgeschaltet";
                    g.Subtitle = "Richtlinie „DisableLockWorkstation“ ist gesetzt";
                    g.CompactW = 420;
                });
                return;
            }
            Collapse();
            // kurz warten, bis die Maus losgelassen ist
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            t.Tick += (s, e) =>
            {
                t.Stop();
                if (!Native.Lock())
                    Alert("lock", 3, g =>
                    {
                        g.Glyph = "\uE72E";
                        g.Accent = Ui.Red;
                        g.LeftText = "Sperren fehlgeschlagen";
                        g.CompactW = 270;
                    });
            };
            t.Start();
        }

        public void OpenSetup() => OpenSetup(null);

        /// <summary>Öffnet die Einstellungen, optional direkt auf einer Seite ("cats", "overview", …).</summary>
        public void OpenSetup(string page)
        {
            try
            {
                if (setupWin != null)
                {
                    if (page != null) setupWin.ShowPage(page);
                    setupWin.Activate();
                    return;
                }
                Collapse();
                setupWin = new SetupWindow(this, page);
                setupWin.Closed += (s, e) =>
                {
                    setupWin = null;
                    Settings.Save();
                    RefreshCatsIfChanged();
                };
                setupWin.Show();
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        // ---- Tastenkürzel ----
        /// <summary>Alle Funktionen mit Tastenkürzel: feste Id (für WM_HOTKEY), Schlüssel in den Einstellungen, Name, Standard ("" = aus).</summary>
        public static readonly (int Id, string Key, string Name, string Default)[] HotkeyActions =
        {
            (1,  "overview",  "Übersicht öffnen",                     "Ctrl+Alt+Space"),
            (2,  "shortcuts", "Kurzbefehle",                          "Ctrl+Alt+K"),
            (3,  "downloads", "Downloads",                            "Ctrl+Alt+D"),
            (5,  "clipboard", "Zwischenablage-Verlauf",               "Ctrl+Alt+V"),
            (6,  "apps",      "Offene Apps",                          "Ctrl+Alt+A"),
            (4,  "mic",       "Mikro an / aus (Teams oder Discord)",  "Ctrl+Alt+M"),
            (7,  "ai",        "Gemini fragen",                        "Ctrl+Alt+G"),
            (8,  "ocr",       "Text vom Bildschirm lesen",            "Ctrl+Alt+T"),
            (9,  "todo",      "Neue Aufgabe (To Do)",                 "Ctrl+Alt+N"),
            (10, "timer",     "Timer starten (letzte Dauer)",         ""),
            (11, "settings",  "Einstellungen öffnen",                 ""),
            (12, "notch",     "Notch-Modus an / aus",                 ""),
            (13, "battery",   "Akkustand zeigen",                     ""),
            (14, "focus",     "Fokus an / aus",                       ""),
            (15, "terminal",  "Terminal öffnen",                      ""),
            (16, "prompter",  "Teleprompter starten / anhalten",      ""),
        };

        /// <summary>Kürzel einer Funktion: eigenes aus den Einstellungen, sonst der Standard.</summary>
        public string HotkeyFor(string key)
        {
            if (Settings.Hotkeys != null && Settings.Hotkeys.TryGetValue(key, out var v)) return v ?? "";
            foreach (var a in HotkeyActions) if (a.Key == key) return a.Default;
            return "";
        }

        /// <summary>Funktionen, deren Kürzel beim letzten Registrieren nicht geklappt hat (schon von einem anderen Programm belegt).</summary>
        public List<string> HotkeyFailures { get; private set; } = new List<string>();

        /// <summary>Meldet alle Kürzel ab und mit den aktuellen Einstellungen neu an. Liefert die Namen der Funktionen, deren Kürzel belegt war.</summary>
        public List<string> RegisterHotkeys()
        {
            const uint NoRepeat = 0x4000;
            UnregisterHotkeys();
            var failed = new List<string>();
            try
            {
                foreach (var a in HotkeyActions)
                {
                    if (!HotkeyText.TryParse(HotkeyFor(a.Key), out uint mods, out uint vk)) continue;
                    if (!Native.RegisterHotKey(hwnd, a.Id, mods | NoRepeat, vk)) failed.Add(a.Name);
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            HotkeyFailures = failed;
            return failed;
        }

        /// <summary>Alle Kürzel abmelden – auch beim Aufnehmen eines neuen Kürzels in den Einstellungen, damit der Tastendruck dort ankommt.</summary>
        public void UnregisterHotkeys()
        {
            if (hwnd == IntPtr.Zero) return;
            foreach (var a in HotkeyActions) { try { Native.UnregisterHotKey(hwnd, a.Id); } catch { } }
        }

        void OnHotkey(int id)
        {
            lastActive = DateTime.Now;
            switch (id)
            {
                case 1:
                    if (expandedAct == dashboard) Collapse();
                    else Expand(dashboard);
                    break;
                case 2: ShowShortcuts(); break;
                case 3: ShowDownloads(); break;
                case 5: ShowClipboardHistory(); break;
                case 6: ShowApps(); break;
                case 7:
                    if (!Settings.AiEnabled) break;
                    if (expandedAct is AiActivity && typing) CloseAi();
                    else ShowAi(true);
                    break;
                case 8: if (Settings.AiEnabled) StartOcr(); break;
                case 9: ShowTodo(true); break;
                case 10: StartTimer(TimeSpan.FromSeconds(Math.Max(10, Settings.LastTimerSeconds))); break;
                case 11: OpenSetup(); break;
                case 12:
                    Settings.NotchMode = !Settings.NotchMode;
                    ApplySettings();
                    Alert("notch-toggle", 1.8, g =>
                    {
                        g.Glyph = ""; g.Accent = Ui.Accent;
                        g.LeftText = "Notch-Modus"; g.RightText = Settings.NotchMode ? "An" : "Aus";
                        g.RightColor = Color.FromArgb(170, 255, 255, 255);
                        g.CompactW = 240;
                    });
                    break;
                case 14: ToggleFocus(); break;
                case 15: ShowTerminal(true); break;
                case 16: TogglePrompter(); break;
                case 13:
                    if (HasBattery) ShowChargingAlert(OnAc, BatteryPct);
                    else Alert("nobat", 2, g => { g.Glyph = ""; g.Accent = Ui.Gray; g.LeftText = "Kein Akku"; g.RightText = "Netzbetrieb"; g.RightColor = Ui.Gray; g.CompactW = 230; });
                    break;
                case 4:
                    // in einer Teams-Besprechung (und keinem Discord-Kanal): Teams-Mikro
                    if (Teams.Active && Discord.Channel == null)
                    {
                        bool tm = !Teams.Meeting.Muted;
                        Teams.ToggleMute();
                        Alert("dmute", 1.8, g =>
                        {
                            g.Glyph = "\uE720";
                            g.Accent = tm ? Ui.Red : Logos.TeamsPurple;
                            g.LeftText = tm ? "Teams stumm" : "Teams-Mikro an";
                            g.CompactW = 240;
                        });
                        break;
                    }
                    if (!Discord.Connected)
                    {
                        Alert("dmute", 2, g => { g.Glyph = "\uE720"; g.Accent = Ui.Gray; g.LeftText = "Discord nicht verbunden"; g.CompactW = 270; });
                        break;
                    }
                    Discord.ToggleMute();
                    bool m = Discord.MicOff;
                    Alert("dmute", 1.8, g =>
                    {
                        g.Glyph = "\uE720";
                        g.Accent = m ? Ui.Red : Ui.Green;
                        g.LeftText = m ? "Discord stumm" : "Discord-Mikro an";
                        g.CompactW = 240;
                    });
                    break;
            }
        }

        // =================================================================
        //  Takt: alles regelmäßig aktualisieren
        // =================================================================
        /// <summary>
        /// Nichts los: Island zu, keine Maus, keine Musik, keine Hinweise, Katzen schlafen. Dann reicht ein Takt alle 100 ms
        /// statt alle 50 ms. Sobald sich etwas tut, geht es sofort wieder auf 50 ms.
        /// </summary>
        bool IdleNow() =>
            tickCount > 200 && expandedAct == null && !hovering && !catsHover && !mouseDown && !dragging && !menuOpen && !typing
            && alertQueue.Count == 0 && !activities.Any(a => a.IsAlert)
            && !Media.Playing && !(Spotify.Connected && Spotify.Playing)
            && stripCats.Count == 0 && catViews.All(c => c.Sleeping);

        void OnTick()
        {
            tickCount++;
            // Leerlauf: halb so oft – ein Takt zählt dann doppelt, damit „alle n Takte“ dieselbe Zeit bleibt
            bool idle = IdleNow();
            var interval = TimeSpan.FromMilliseconds(idle ? 100 : 50);
            if (tick.Interval != interval) tick.Interval = interval;
            if (idle) tickCount++;
            if (tickCount % 40 == 0) CheckPlacement();                       // Island noch richtig platziert?
            if (Settings.LogitechEnabled && (tickCount == 160 || tickCount % 2400 == 0)) PollLogitech();   // Logitech-Akku: nach 8 s, dann alle 2 Min
            if (tickCount % 200 == 0)                                         // Wetter für die Laune der Katzen
            {
                CatView.WeatherCode = Weather.HasData ? Weather.Code : -1;
                CatView.WeatherTemp = Weather.Temp;
            }
            if (tickCount % 100 == 0) { CheckCalendar(); CheckTodo(); }      // alle 5 s: steht ein Termin / eine Erinnerung an?
            if (tickCount % 60 == 0 && Settings.ShowDownloads) _ = Games.PollAsync();  // Spiele-Downloads (Steam/Epic) alle 3 s
            if (tickCount == 40 || tickCount % 1200 == 0) _ = Weather.RefreshAsync(); // Wetter: beim Start, dann prüfen (lädt höchstens alle 15 Min)
            if (tickCount % 2400 == 0 && Todo.Connected) _ = Todo.RefreshAsync(); // To Do alle 2 Min
            if (tickCount % 12000 == 0 || calDay != DateTime.Today)          // alle 10 Min und um Mitternacht neu laden
            {
                calDay = DateTime.Today;
                if (tickCount > 1) _ = Calendar.RefreshAsync();
            }
            UpdateAutoHide();
            FitWindow();
            if (alertQueue.Count > 0 && tickCount % 4 == 0) Relayout();   // nächsten Hinweis aus der Warteschlange holen
            if (tickCount % 4 == 0) CheckWaitRim();   // Leuchtrand während Wartezeiten (Farben.cs)
            ExtrasTick();   // Countdown, Regen (Extras.cs)
            if (tickCount % 4 == 0) UpdateAlertStack();   // Hinweise unter der Island (mehrere gleichzeitig)
            // Musik für die Katzen: läuft etwas (Windows-Player oder Spotify), wie laut gerade
            bool music = !Demo && (Media.Playing || (Spotify.Connected && Spotify.Playing));
            if (music && Settings.CatsVibe && tickCount % 10 == 0)
            {
                // Musik läuft: Katzen wachen auf und machen mit (auch die auf dem Kratzbaum, die erst später erscheinen)
                foreach (var c in catViews) c.Wake();
                foreach (var c in stripCats) c.Wake();
            }
            catsMusic = music;
            CatView.MusicOn = music;
            CatView.MusicLevel = Audio.Peak;
            if (catViews.Count > 0)
            {
                var now = DateTime.Now;
                foreach (var c in catViews) c.Tick(now);
                if (tickCount % 20 == 0)
                {
                    // eine Minute nichts los → Katzen schlafen ein
                    // (verschlafene Katzen früher, verspielte später – je nach Charakter)
                    double quietFor = (now - lastInteraction).TotalSeconds;
                    bool calm = !hovering && !catsHover && expandedAct == null && !activities.Any(x => x.IsAlert) && !(catsMusic && Settings.CatsVibe);   // bei Musik bleiben sie wach
                    if (calm) foreach (var c in catViews) if (quietFor > c.SleepAfterSeconds) c.Sleeping = true;
                }
            }
            if (stripCats.Count > 0)
            {
                var nowS = DateTime.Now;
                foreach (var c in stripCats) c.Tick(nowS);
                TowerTick(nowS);
            }
            if (tickCount % 20 == 0) Downloads.Poll();
            if (Spotify.Connected)
            {
                bool active = Spotify.Playing || expandedAct is SpotifyActivity || (DateTime.Now - Spotify.LastPlaying).TotalMinutes < 1;
                if (tickCount % (active ? 40 : 200) == 0) _ = Spotify.RefreshAsync();
                if (tickCount % 5 == 0) SyncSpotify();
            }
            if (tickCount % 40 == 0)
            {
                Media.PickSession();
                if (Settings.ShowBluetooth) PollControllers();
            }
            if (tickCount % 40 == 0 && Settings.MirrorNotifications) _ = Notifications.PollAsync();
            if (tickCount % 100 == 0 && Settings.MirrorNotifications && Notifications.WantsRetry) _ = Notifications.InitAsync();   // nach Fehler neu verbinden
            foreach (var a in activities.ToArray())
            {
                // die offene Seite baut Teile ggf. neu auf – mit ihrer Schriftgröße
                if (a == expandedAct && currentAct == a) Ui.TextBoost = PageFontFor(a);
                try { a.Update(); } catch (Exception ex) { Program.Log(ex); }
                finally { Ui.TextBoost = 1; }
            }
            if (currentAct == clock) clock.Update();
            if (currentAct == dashboard)
            {
                if (expandedAct == dashboard) Ui.TextBoost = PageFontFor(dashboard);
                try { dashboard.Update(); } finally { Ui.TextBoost = 1; }
            }

            if (tickCount % 2 == 0) PollAudio();
            if (tickCount % 5 == 0) { Media.Poll(); SyncMedia(); PollCapsLock(); Relayout(); }
            if (tickCount % 20 == 0) { Stats.Sample(); PollFullscreen(); WorkTick(); }
            if (tickCount % 30 == 0) PollPrivacy();
            if (tickCount % 20 == 10) BroadcastMedia();
            if (tickCount % 40 == 0) { PollPower(); PollUsb(); }
            if (tickCount % 60 == 0) _ = Media.RefreshPropsAsync();
            if (tickCount % 80 == 0)
            {
                Native.KeepTopmost(hwnd);
                // immer abfragen (Kopfhörer-Seite), melden nur wenn eingeschaltet
                _ = bt.PollAsync(Settings.ShowBluetooth ? OnBtConnected : null, Settings.ShowBluetooth ? OnBtDisconnected : (Action<string>)null);
                RefreshAirPodsTile();
            }
        }

        TimeSpan spPrevPos, spPrevDur, mdPrevPos, mdPrevDur;
        DateTime mdNaturalAt = DateTime.MinValue;

        /// <summary>
        /// Wurde übersprungen (oder zurück) – oder lief der vorige Song einfach zu Ende?
        /// Nur beim Überspringen zeigt sich die Island kurz.
        /// </summary>
        static bool WasSkip(TimeSpan prevPos, TimeSpan prevDur) =>
            prevDur <= TimeSpan.Zero || prevPos < prevDur - TimeSpan.FromSeconds(4);

        void SyncSpotify()
        {
            // länger pausiert → Player ausblenden (wie bei anderen Apps)
            bool show = Spotify.Connected && (PlayerWanted && !OtherSourcePinned ||
                        Spotify.HasPlayback && (Spotify.Playing || (DateTime.Now - Spotify.LastPlaying).TotalMinutes < (Settings.KeepPlayer ? 3 : 1)));
            if (show)
            {
                if (spotifyAct == null || !activities.Contains(spotifyAct))
                {
                    spotifyAct = new SpotifyActivity(this, Spotify, Audio);
                    Add(spotifyAct);
                }
                var id = Spotify.Track?.Id ?? Spotify.Track?.Title;
                // Ist die Musik aus, liefert Spotify manchmal kurz keinen Titel – das zählte früher jedes Mal als
                // „übersprungen“ und hielt die Island dauerhaft sichtbar. Jetzt nur echte Titelwechsel bei laufender Musik.
                if (id != null && id != lastSpotifyTrack)
                {
                    // (Songwechsel holt die Island nicht mehr hervor – nur Hinweise tun das)
                    lastSpotifyTrack = id;
                }
                spPrevPos = Spotify.Position;
                spPrevDur = Spotify.Duration;
                // Windows meldet schon einen anderen Titel → Spotify sofort neu abfragen
                if (Media.AppName == "Spotify" && !string.IsNullOrEmpty(Media.Title) && Spotify.Track != null &&
                    Media.Title != Spotify.Track.Title && tickCount % 20 == 0)
                    _ = Spotify.RefreshAsync();
            }
            else if (spotifyAct != null && activities.Contains(spotifyAct))
            {
                RemoveInternal(spotifyAct);
                Relayout();
            }
        }

        bool SpotifyShown => spotifyAct != null && activities.Contains(spotifyAct);

        string lastTrackKey = "";

        void SyncMedia()
        {
            // Spotify läuft schon über den eingebauten Player → nicht doppelt anzeigen
            if (SpotifyShown && Media.AppName == "Spotify")
            {
                if (mediaAct != null && activities.Contains(mediaAct)) { RemoveInternal(mediaAct); Relayout(); }
                return;
            }
            // Song lief bis zum Ende und der nächste startet: Position springt von „fast Ende“ auf 0
            var pos = Media.Position;
            if (pos < mdPrevPos - TimeSpan.FromSeconds(3) && !WasSkip(mdPrevPos, mdPrevDur)) mdNaturalAt = DateTime.Now;

            var trackKey = Media.ShouldShow ? Media.Title + "|" + Media.Artist : "";
            if (trackKey != lastTrackKey)
            {
                // nur beim Überspringen kurz zeigen, nicht wenn ein Song normal zu Ende läuft
                bool natural = (DateTime.Now - mdNaturalAt).TotalSeconds < 6 || !WasSkip(mdPrevPos, mdPrevDur);
                // (Songwechsel holt die Island nicht mehr hervor)
                if (trackKey.Length > 0) lastTrackKey = trackKey;   // kurzes „nichts läuft“ nicht als Titelwechsel werten
            }
            mdPrevPos = pos;
            mdPrevDur = Media.Duration;
            if (Media.ShouldShow || (PlayerWanted && Media.HasSession && !string.IsNullOrWhiteSpace(Media.Title)))
            {
                mediaGoneSince = DateTime.MinValue;
                if (mediaAct == null || !activities.Contains(mediaAct))
                {
                    mediaAct = new MediaActivity(Media, Audio) { OpenSound = ShowSound, SwitchSource = ShowPlayerSources, OpenBig = () => ShowBigPlayer() };
                    Add(mediaAct);
                }
            }
            else if (mediaAct != null && activities.Contains(mediaAct))
            {
                // erst nach 5 s entfernen – beim Songwechsel ist die Wiedergabe kurz „weg“
                if (mediaGoneSince == DateTime.MinValue) mediaGoneSince = DateTime.Now;
                if ((DateTime.Now - mediaGoneSince).TotalSeconds < 5) return;
                var m = mediaAct;
                RemoveInternal(m);
                Relayout();
            }
        }

        // ---- Lautstärke / Stumm ----
        float? lastVol;
        bool? lastMute, lastMicMute;
        bool audioInit;

        string lastOutName = "";

        void PollAudio()
        {
            Audio.Poll();
            if (!audioInit)
            {
                audioInit = true;
                lastVol = Audio.Volume; lastMute = Audio.Muted; lastMicMute = Audio.MicMuted;
                return;
            }
            bool soundOpen = expandedAct is MediaActivity || expandedAct is SoundActivity;
            // Wechselt Windows das Ausgabegerät (z. B. AirPods verbinden/trennen), springt die Lautstärke –
            // das ist keine Änderung durch dich, also keine Anzeige (sonst blieb die Island ständig sichtbar)
            bool deviceChanged = Audio.OutputName != lastOutName;
            lastOutName = Audio.OutputName;
            if (Settings.ShowVolume && !soundOpen && !deviceChanged && Audio.Volume.HasValue && lastVol.HasValue && Math.Abs(Audio.Volume.Value - lastVol.Value) > 0.004)
                ShowVolumeHud();

            if (!soundOpen && Audio.Muted.HasValue && lastMute.HasValue && Audio.Muted != lastMute)
            {
                bool muted = Audio.Muted.Value;
                Alert("mute", 2.2, g =>
                {
                    g.Glyph = muted ? "" : "";
                    g.Accent = muted ? Ui.Red : Ui.WhiteC;
                    g.LeftText = muted ? "Stumm" : "Ton an";
                    g.RightText = null;
                    g.CompactW = 190;
                });
            }
            if (Audio.MicMuted.HasValue && lastMicMute.HasValue && Audio.MicMuted != lastMicMute)
            {
                bool muted = Audio.MicMuted.Value;
                Alert("micmute", 2.2, g =>
                {
                    g.Glyph = "";
                    g.Accent = muted ? Ui.Red : Ui.Green;
                    g.LeftText = muted ? "Mikrofon stumm" : "Mikrofon an";
                    g.CompactW = 230;
                });
            }
            lastVol = Audio.Volume; lastMute = Audio.Muted; lastMicMute = Audio.MicMuted;
        }

        void ShowVolumeHud()
        {
            double v = Audio.Volume ?? 0;
            bool muted = Audio.Muted == true;
            Alert("volume", 1.6, g =>
            {
                g.Glyph = muted || v < 0.005 ? "" : "";
                g.Accent = Ui.WhiteC;
                g.BarInCompact = true;
                g.Progress = muted ? 0 : v;
                g.RightText = Math.Round(v * 100).ToString(CultureInfo.InvariantCulture);
                g.RightColor = Ui.WhiteC;
                g.CompactW = 280;
                g.TapAction = () => { ShowSound(); return true; };
            });
        }

        // ---- Feststelltaste ----
        bool? lastCaps;

        void PollCapsLock()
        {
            bool caps = Native.CapsLock;
            if (lastCaps.HasValue && caps != lastCaps.Value && Settings.ShowCapsLock)
            {
                Alert("caps", 1.6, g =>
                {
                    g.Glyph = "⇪";
                    g.GlyphFont = Ui.SymbolFont;
                    g.Accent = caps ? Ui.Green : Ui.Gray;
                    g.LeftText = caps ? "Feststelltaste an" : "Feststelltaste aus";
                    g.RightText = null;
                    g.CompactW = 230;
                });
            }
            lastCaps = caps;
        }

        // ---- Flugmodus und Bluetooth ----
        // Windows meldet Flugmodus nicht direkt: gehen WLAN und Bluetooth (und Mobilfunk) gemeinsam aus, ist es der Flugmodus.
        readonly List<Windows.Devices.Radios.Radio> radios = new();
        Dictionary<Windows.Devices.Radios.Radio, bool> radioOn = new();
        DispatcherTimer radioDebounce;
        bool? lastAirplane;

        async Task WatchRadiosAsync()
        {
            try
            {
                foreach (var r in await Windows.Devices.Radios.Radio.GetRadiosAsync())
                {
                    if (r.Kind == Windows.Devices.Radios.RadioKind.FM || r.Kind == Windows.Devices.Radios.RadioKind.Other) continue;
                    radios.Add(r);
                    radioOn[r] = r.State == Windows.Devices.Radios.RadioState.On;
                    r.StateChanged += (s, e) => Dispatcher.BeginInvoke(new Action(() => { radioDebounce?.Stop(); radioDebounce?.Start(); }));
                }
                radioDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
                radioDebounce.Tick += (s, e) => { radioDebounce.Stop(); RadiosChanged(); };
                lastAirplane = radios.Count > 0 && radios.All(r => !radioOn[r]);
            }
            catch { }
        }

        void RadiosChanged()
        {
            var before = new Dictionary<Windows.Devices.Radios.Radio, bool>(radioOn);
            foreach (var r in radios) radioOn[r] = r.State == Windows.Devices.Radios.RadioState.On;
            var changed = radios.Where(r => before[r] != radioOn[r]).ToList();
            if (changed.Count == 0 || !Settings.ShowRadios) { lastAirplane = radios.All(r => !radioOn[r]); return; }

            bool allOff = radios.All(r => !radioOn[r]);
            // Flugmodus: mehrere Funkarten auf einmal aus bzw. aus „alles aus“ wieder an
            if (changed.Count >= 2 && (allOff || lastAirplane == true))
            {
                ShowAirplaneAlert(allOff);
                lastAirplane = allOff;
                return;
            }
            lastAirplane = allOff;
            var bt = changed.FirstOrDefault(r => r.Kind == Windows.Devices.Radios.RadioKind.Bluetooth);
            if (bt != null) ShowBluetoothRadioAlert(radioOn[bt]);
        }

        public void ShowAirplaneAlert(bool on)
        {
            var c = on ? EventColor("radio", Ui.Orange) : Ui.Gray;
            double sp = IconSpeed("radio"); var pp = LaptopParts("radio");
            LaptopAlert("radio", "radio", 2.0, c, s => LaptopAnims.Plane(s, on, c, sp, pp), on ? "Flugmodus an" : "Flugmodus aus",
                on ? "WLAN und Bluetooth sind aus" : "Funk wieder an", g =>
                {
                    g.Glyph = "";
                    g.LeftText = on ? "Flugmodus an" : "Flugmodus aus";
                    g.RightText = null;
                    g.CompactW = 220;
                }, tap: () => { Open("ms-settings:network-airplanemode"); return true; });
        }

        public void ShowBluetoothRadioAlert(bool on)
        {
            var c = on ? EventColor("radio", Ui.Blue) : Ui.Gray;
            double sp = IconSpeed("radio"); var pp = LaptopParts("radio");
            LaptopAlert("radio", "radio", 1.8, c, s => LaptopAnims.Bluetooth(s, on, c, sp, pp), on ? "Bluetooth an" : "Bluetooth aus", null, g =>
            {
                g.Glyph = "";
                g.LeftText = on ? "Bluetooth an" : "Bluetooth aus";
                g.RightText = null;
                g.CompactW = 220;
            }, tap: () => { Open("ms-settings:bluetooth"); return true; });
        }

        // ---- Bildschirmfoto-Vorschau ----
        // Nach Snipping Tool, Win + Druck, ShareX … kurz ein Vorschaubild zeigen: herausziehen, in die Ablage, Text lesen.
        static readonly HashSet<string> ShotTools = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "ScreenClippingHost", "SnippingTool", "ScreenSketch", "ShareX", "Greenshot", "Lightshot", "Flameshot", "PicPick", "Snagit32", "SnagitEditor" };
        System.IO.FileSystemWatcher shotWatcher;
        DateTime lastShotAt;
        string lastShotPath;
        BitmapSource lastShot;

        void StartScreenshotWatch()
        {
            try
            {
                string dir = Native.ScreenshotsFolder();
                if (dir == null || !System.IO.Directory.Exists(dir)) return;
                shotWatcher = new System.IO.FileSystemWatcher(dir, "*.png") { IncludeSubdirectories = false };
                shotWatcher.Created += (s, e) => Dispatcher.BeginInvoke(new Action(() => _ = OnShotFile(e.FullPath)));
                shotWatcher.EnableRaisingEvents = true;
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        async Task OnShotFile(string path)
        {
            if (!Settings.ShowScreenshots) return;
            // eben schon aus der Zwischenablage gezeigt? Dann nur die gespeicherte Datei nachtragen
            if ((DateTime.Now - lastShotAt).TotalSeconds < 6 && lastShotPath == null) { lastShotPath = path; return; }
            BitmapSource img = null;
            for (int i = 0; i < 12 && img == null; i++)
            {
                await Task.Delay(250);   // Datei wird evtl. noch geschrieben
                img = LoadShot(path);
            }
            if (img != null) ShowScreenshot(img, path);
        }

        static BitmapSource LoadShot(string path)
        {
            try
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.UriSource = new Uri(path);
                bi.EndInit();
                bi.Freeze();
                return bi;
            }
            catch { return null; }
        }

        /// <summary>Kam das Bild in der Zwischenablage von einem Screenshot-Werkzeug?</summary>
        static bool FromScreenshotTool()
        {
            var src = Native.ClipboardSource();
            return src != null && ShotTools.Contains(src);
        }

        public void ShowScreenshot(BitmapSource img, string path)
        {
            if (img == null) return;
            lastShot = img;
            lastShotPath = path;
            lastShotAt = DateTime.Now;
            Celebrate(Ui.Teal, "copy");
            Alert("shot", 8, g =>
            {
                g.Banner = true;
                g.Accent = Ui.Teal;
                g.Glyph = "\uE722";
                g.Title = "Bildschirmfoto";
                g.Subtitle = $"{img.PixelWidth} × {img.PixelHeight} · zum Teilen herausziehen";
                g.IconFactory = size => ShotThumb(img, size);
                g.CompactW = 380;
                g.Buttons.Clear();
                g.Buttons.Add(new ActionButton(ShelfActivity.Glyph, Ui.Br(ShelfActivity.Tint), () => { ShotToShelf(); g.Finished = true; Relayout(); }));
                if (Settings.AiEnabled) g.Buttons.Add(new ActionButton("\uE722", Ui.Br(Ui.Purple), () => { g.Finished = true; _ = ShotOcr(img); }));
                g.Buttons.Add(new ActionButton("\uE838", Ui.Br(Color.FromRgb(0x48, 0x48, 0x4A)), () => { var f = ShotFile(); if (f != null) ShowInFolder(f); g.Finished = true; Relayout(); }));
                g.TapAction = () => { var f = ShotFile(); if (f != null) OpenFile(f); g.Finished = true; Relayout(); return true; };
            });
        }

        /// <summary>Vorschaubild für den Hinweis; lässt sich als Datei herausziehen.</summary>
        FrameworkElement ShotThumb(BitmapSource img, double size)
        {
            double h = Math.Max(size, 30), w = Math.Min(h * 1.7, Math.Max(h, h * img.PixelWidth / Math.Max(1.0, img.PixelHeight)));
            var b = new Border
            {
                Width = w, Height = h, CornerRadius = new CornerRadius(6), ClipToBounds = true,
                Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill },
                BorderBrush = Ui.Br(Colors.White, 60), BorderThickness = new Thickness(0.8),
                Cursor = Cursors.Hand, ToolTip = "Herausziehen = als Bild in eine App legen"
            };
            Point? start = null;
            b.PreviewMouseLeftButtonDown += (s, e) => { start = e.GetPosition(b); b.CaptureMouse(); e.Handled = true; };
            b.PreviewMouseMove += (s, e) =>
            {
                if (start == null || e.LeftButton != MouseButtonState.Pressed) return;
                var p = e.GetPosition(b);
                if (Math.Abs(p.X - start.Value.X) < 5 && Math.Abs(p.Y - start.Value.Y) < 5) return;
                start = null;
                b.ReleaseMouseCapture();
                var f = ShotFile();
                if (f == null) return;
                var d = new DataObject();
                d.SetFileDropList(new StringCollection { f });
                d.SetImage(img);
                Shelf.DraggingOut = true;
                try { DragDrop.DoDragDrop(b, d, DragDropEffects.Copy); }
                catch (Exception ex) { Program.Log(ex); }
                finally { Shelf.DraggingOut = false; }
            };
            b.PreviewMouseLeftButtonUp += (s, e) =>
            {
                bool tap = start != null;
                start = null;
                b.ReleaseMouseCapture();
                if (!tap) e.Handled = true;   // Antippen läuft weiter an den Hinweis (öffnet das Bild)
            };
            return b;
        }

        /// <summary>Datei zum letzten Bildschirmfoto – die von Windows gespeicherte oder eine eigene Kopie im Temp-Ordner.</summary>
        string ShotFile()
        {
            if (lastShotPath != null && System.IO.File.Exists(lastShotPath)) return lastShotPath;
            if (lastShot == null) return null;
            try
            {
                string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Die Geile Insel");
                System.IO.Directory.CreateDirectory(dir);
                string f = System.IO.Path.Combine(dir, $"Bildschirmfoto {lastShotAt:yyyy-MM-dd HHmmss}.png");
                if (!System.IO.File.Exists(f)) Shelf.SavePng(lastShot, f);
                lastShotPath = f;
                return f;
            }
            catch (Exception ex) { Program.Log(ex); return null; }
        }

        void ShotToShelf()
        {
            bool own = lastShotPath == null || lastShotPath.StartsWith(System.IO.Path.GetTempPath(), StringComparison.OrdinalIgnoreCase);
            if (!own && System.IO.File.Exists(lastShotPath)) Shelf.AddFiles(new[] { lastShotPath });
            else Shelf.AddImage(lastShot, "Bildschirmfoto");
            ShowShelf();
        }

        async Task ShotOcr(BitmapSource img)
        {
            if (ocrRunning) return;
            ocrRunning = true;
            try
            {
                AiAct.ShowBusy("Text wird erkannt …");
                string text;
                try { text = await ScreenOcr.RecognizeAsync(img); }
                catch (Exception ex) { AiAct.ShowResult("Texterkennung", ex.Message, false); return; }
                if (string.IsNullOrWhiteSpace(text)) AiAct.ShowResult("Texterkennung", "Auf dem Bildschirmfoto wurde kein Text gefunden.", false);
                else { CopyText(text); AiAct.ShowResult("Erkannter Text · kopiert", text, true); }
            }
            catch (Exception ex) { Program.Log(ex); }
            finally { ocrRunning = false; }
        }

        // ---- Zwischenablage ----
        void OnClipboard()
        {
            if (DateTime.Now < ignoreClipUntil) return; // das waren wir selbst
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    string title, sub = null;
                    ClipItem item = null;
                    BitmapSource shot = null;
                    if (Clipboard.ContainsText())
                    {
                        var t = Clipboard.GetText().Trim().Replace("\r", " ").Replace("\n", " ");
                        if (t.Length == 0) return;
                        // sieht es nach einem Passwort aus? Dann nicht anzeigen.
                        bool secret = !t.Contains(' ') && !t.StartsWith("http") && t.Length >= 8 && t.Length <= 64 &&
                                      t.Any(char.IsDigit) && t.Any(char.IsLetter) && t.Any(c => !char.IsLetterOrDigit(c));
                        title = "Kopiert";
                        sub = secret ? new string('•', Math.Min(t.Length, 10)) : (t.Length > 40 ? t.Substring(0, 40) + "…" : t);
                        item = new ClipItem { Text = Clipboard.GetText(), Secret = secret };
                    }
                    else if (Clipboard.ContainsImage())
                    {
                        title = "Bild kopiert";
                        var img = Clipboard.GetImage();
                        if (img != null)
                        {
                            if (img.CanFreeze) img.Freeze();
                            item = new ClipItem { Image = img };
                            if (Settings.ShowScreenshots && FromScreenshotTool()) shot = img;
                        }
                    }
                    else if (Clipboard.ContainsFileDropList())
                    {
                        var files = Clipboard.GetFileDropList().Cast<string>().ToArray();
                        int n = files.Length;
                        title = n == 1 ? "1 Datei kopiert" : $"{n} Dateien kopiert";
                        item = new ClipItem { Files = files, Text = string.Join("\n", files) };
                    }
                    else return;

                    if (item != null && Settings.ClipHistory) AddClip(item);
                    if (shot != null) { ShowScreenshot(shot, null); return; }   // Bildschirmfoto: Vorschau statt „Bild kopiert“
                    if (!Settings.ShowClipboard) return;

                    if (SpotlightOn("copy"))
                    {
                        SpotlightE("copy", () => Ui.Glyph("", 18, Ui.Br(Ui.Teal)), Ui.Teal, title, sub ?? "", 2.2,
                                  () => { ShowClipboardHistory(); return true; });
                        return;
                    }
                    Celebrate(Ui.Teal, "copy");
                    Alert("clip", 1.8, g =>
                    {
                        g.Glyph = "";
                        g.Accent = Ui.Teal;
                        g.LeftText = title;
                        g.RightText = sub;
                        g.RightColor = Color.FromArgb(170, 255, 255, 255);
                        g.CompactW = sub == null ? 210 : 330;
                        g.TapAction = () => { ShowClipboardHistory(); return true; };
                    });
                }
                catch { }
            }), DispatcherPriority.Background);
        }

        void AddClip(ClipItem item)
        {
            if (item.Text != null) ClipHistory.RemoveAll(c => c.Image == null && c.Text == item.Text);
            ClipHistory.Insert(0, item);
            int images = 0;
            ClipHistory.RemoveAll(c => c.Image != null && ++images > 3); // Bilder brauchen viel Speicher
            while (ClipHistory.Count > 25) ClipHistory.RemoveAt(ClipHistory.Count - 1);
            var panel = activities.OfType<ClipboardActivity>().FirstOrDefault();
            if (panel != null) Rebuild(panel);
        }

        /// <summary>Text in die Zwischenablage legen, ohne dass die Island „Kopiert“ meldet.</summary>
        public void CopyText(string text)
        {
            try { ignoreClipUntil = DateTime.Now.AddMilliseconds(700); Clipboard.SetText(text ?? ""); } catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Eintrag aus dem Verlauf wieder in die Zwischenablage legen (und einfügen).</summary>
        public void UseClip(ClipItem item, bool paste)
        {
            try
            {
                ignoreClipUntil = DateTime.Now.AddMilliseconds(700);
                if (item.Image != null) Clipboard.SetImage(item.Image);
                else if (item.Files != null)
                {
                    var sc = new StringCollection();
                    sc.AddRange(item.Files);
                    Clipboard.SetFileDropList(sc);
                }
                else Clipboard.SetText(item.Text ?? "");
                ClipHistory.Remove(item);
                ClipHistory.Insert(0, item);
            }
            catch (Exception ex)
            {
                Program.Log(ex);
                return;
            }
            Collapse();
            if (paste)
            {
                // unser Fenster nimmt nie den Fokus → Strg+V landet in der App, in der du gerade warst
                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
                t.Tick += (s, e) => { t.Stop(); WindowList.SendPaste(); };
                t.Start();
            }
            else Alert("clip", 1.4, g =>
            {
                g.Glyph = "\uE8C8";
                g.Accent = Ui.Teal;
                g.LeftText = "Kopiert";
                g.RightText = null;
                g.TapAction = null;
                g.CompactW = 200;
            });
        }

        public void ClearClipHistory()
        {
            ClipHistory.Clear();
            var panel = activities.OfType<ClipboardActivity>().FirstOrDefault();
            if (panel != null) Rebuild(panel);
        }

        public void ClearMsgHistory()
        {
            MsgHistory.Clear();
            var panel = activities.OfType<MessagesActivity>().FirstOrDefault();
            if (panel != null) Rebuild(panel);
        }

        public void ShowMessageHistory()
        {
            var a = activities.OfType<MessagesActivity>().FirstOrDefault() ?? new MessagesActivity(this);
            a.ExpiresAt = DateTime.Now.AddSeconds(30);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        /// <summary>Nachricht aus dem Verlauf antippen: zur App, von der sie kam.</summary>
        public void OpenMessage(MsgItem m)
        {
            var panel = activities.OfType<MessagesActivity>().FirstOrDefault();
            if (panel != null) { panel.Finished = true; Relayout(); }
            OpenSourceApp(m.App, m.Aumid, m.IsDiscord, m.IsWhatsApp);
        }

        public void ShowClipboardHistory()
        {
            var a = activities.OfType<ClipboardActivity>().FirstOrDefault() ?? new ClipboardActivity(this);
            a.ExpiresAt = DateTime.Now.AddSeconds(30);
            if (activities.Contains(a)) Rebuild(a);
            else Add(a);
            Expand(a);
        }

        // ---- Akku ----
        bool powerInit, lastAc;
        int lastPct = -1;

        void PollPower()
        {
            if (!Native.GetSystemPowerStatus(out var ps)) return;
            HasBattery = ps.BatteryFlag != 128 && ps.BatteryFlag != 255 && ps.BatteryLifePercent != 255;
            BatteryPct = ps.BatteryLifePercent == 255 ? -1 : ps.BatteryLifePercent;
            OnAc = ps.ACLineStatus == 1;
            Ui.SaveEnergy = HasBattery && !OnAc;   // Akkubetrieb: Endlos-Animationen sparsamer
            Power.Update(HasBattery, BatteryPct, OnAc, ps.BatteryLifeTime);
            PollPowerMode();
            if (!powerInit)
            {
                powerInit = true; lastAc = OnAc; lastPct = BatteryPct;
                if (HasBattery) _ = Power.RefreshReportAsync();   // Akku-Zustand und Ladezyklen im Hintergrund
                return;
            }

            if (HasBattery && OnAc != lastAc) ShowChargingAlert(OnAc, BatteryPct);
            // Kritisch: ohne Netz auf 5 % – große Warnung mit Countdown; Einstecken nimmt sie weg
            if (HasBattery && !OnAc && Settings.BatteryCritical && BatteryPct >= 0 && lastPct > 5 && BatteryPct <= 5) ShowBatteryCritical();
            if (OnAc && activities.FirstOrDefault(a => a.Id == "batcrit") is Activity crit) { crit.Finished = true; Relayout(); }
            if (HasBattery && !OnAc && BatteryPct >= 0 &&
                ((lastPct > 20 && BatteryPct <= 20) || (lastPct > 10 && BatteryPct <= 10)))
            {
                int pct = BatteryPct;
                Alert("lowbat", 6, g =>
                {
                    g.Banner = true;
                    g.Glyph = "";
                    g.Accent = Ui.Red;
                    g.Title = "Akku schwach";
                    g.Subtitle = $"Noch {pct} % – Ladegerät anschließen";
                    g.RightFactory = () => { var b = new BatteryIcon(); b.Set(pct, false); b.Pulse(Ui.Red); return b; };
                });
            }
            // Akku voll: beim Laden die eingestellte Grenze erreicht (einmal pro Ladevorgang)
            int fullAt = Math.Max(50, Math.Min(100, Settings.BatteryFullAt));
            if (HasBattery && OnAc && Settings.BatteryFullAlert && BatteryPct >= fullAt && lastPct >= 0 && lastPct < fullAt)
                ShowBatteryFullAlert(BatteryPct);
            lastAc = OnAc;
            lastPct = BatteryPct;
        }

        /// <summary>„Akku voll“ (bzw. „Akku bei 80 %“): Banner mit vollem Akku, dazu kurzes Aufleuchten in der Ladefarbe.</summary>
        public void ShowBatteryFullAlert(int pct)
        {
            var color = ChargeColor();
            bool full = pct >= 100;
            Alert("batfull", 5, g =>
            {
                g.Banner = true;
                g.Glyph = "";
                g.Accent = color;
                g.Title = full ? "Akku voll" : $"Akku bei {pct} %";
                g.Subtitle = full ? "Ladegerät kann ab" : "Für einen schonenden Akku jetzt abstecken";
                g.RightFactory = () => { var b = new BatteryIcon(); b.Set(pct, true, Settings.ChargeAnim ? "fill,bolt" : null, ChargeAnimSpeedFactor(Settings.ChargeAnimSpeed), color); return b; };
            });
            Glow(color);
        }

        /// <param name="place">Ort für ein Beispiel (island / left / right) – null = aus den Einstellungen.</param>
        public void ShowChargingAlert(bool charging, int pct, string place = null)
        {
            place ??= Settings.ChargePlace;
            pct = Math.Max(0, pct);
            var color = ChargeColor();
            string anim = Settings.ChargeAnim ? Settings.ChargeAnimParts : null;
            double speed = ChargeAnimSpeedFactor(Settings.ChargeAnimSpeed);
            // Am Bildschirmrand statt in der Island: eigene kleine Pille links oder rechts oben
            if (place == "left" || place == "right")
            {
                var accent = charging ? color : Ui.Gray;
                var b = new BatteryIcon();
                b.Set(pct, charging, anim, speed, color);
                var content = Ui.HStack(7,
                    Ui.Glyph("", 15, Ui.Br(accent)),
                    Ui.Text(ChargeLabel(charging, pct), 13, Ui.White, true, true),
                    new Border { Width = 10 },
                    Ui.Text($"{pct} %", 13.5, charging ? Ui.Br(color) : Ui.White, true, true),
                    b);
                content.VerticalAlignment = VerticalAlignment.Center;
                SideToast.Show(content, place == "right", MonRect);
                return;
            }
            Alert("power", 3.5, g =>
            {
                g.Glyph = "";
                g.Accent = charging ? color : Ui.Gray;
                g.LeftText = ChargeLabel(charging, pct);
                // Lade- bzw. Restzeit kommt von Windows oft erst ein paar Sekunden nach dem Einstecken – live nachtragen
                g.Ticker = a => a.LeftText = ChargeLabel(charging, pct);
                g.TapAction = () => { ShowBattery(); return true; };
                g.CompactW = 280;
                g.RightFactory = () =>
                {
                    var b = new BatteryIcon();
                    b.Set(pct, charging, anim, speed, color);
                    return Ui.HStack(7, Ui.Text($"{pct} %", 13.5, charging ? Ui.Br(color) : Ui.White, true, true), b);
                };
            });
        }

        /// <summary>„Lädt · voll in 45 min“ / „Akku · noch 3:20 h“ – ohne bekannte Zeit nur „Lädt“ bzw. „Akkubetrieb“.</summary>
        public string ChargeLabel(bool charging, int pct)
        {
            if (!Settings.ShowBatteryTime) return charging ? "Lädt" : "Akkubetrieb";
            if (charging)
            {
                if (pct >= 100) return "Voll geladen";
                return Power.TimeToFull is TimeSpan f ? "Lädt · voll in " + PowerInfo.Duration(f) : "Lädt";
            }
            return Power.TimeLeft is TimeSpan l ? "Akku · noch " + PowerInfo.Duration(l) : "Akkubetrieb";
        }

        // ---- Energiemodus und Energiesparmodus ----
        string lastPowerMode;
        bool? lastSaver;

        void PollPowerMode()
        {
            string mode = PowerInfo.PowerMode();
            bool saver = PowerInfo.EnergySaverOn();
            bool first = lastSaver == null;
            if (!first && Settings.ShowPowerMode)
            {
                if (saver != lastSaver) ShowEnergySaverAlert(saver);
                else if (mode != null && lastPowerMode != null && mode != lastPowerMode) ShowPowerModeAlert(mode);
            }
            lastPowerMode = mode ?? lastPowerMode;
            lastSaver = saver;
        }

        public void ShowPowerModeAlert(string mode, string fromMode = null)
        {
            var c = EventColor("powermode", mode == "efficiency" ? Ui.Green : mode == "performance" ? Ui.Orange : Ui.Blue);
            double sp = IconSpeed("powermode"); var pp = LaptopParts("powermode");
            LaptopAlert("powermode", "powermode", 2.8, c, s => LaptopAnims.PowerGauge(s, mode, fromMode, c, sp, pp),
                "Energiemodus", PowerInfo.ModeName(mode), g =>
                {
                    g.Glyph = PowerInfo.ModeGlyph(mode);
                    g.LeftText = "Energiemodus";
                    g.RightText = PowerInfo.ModeName(mode);
                    g.RightColor = Color.FromArgb(200, 255, 255, 255);
                    g.CompactW = 290;
                });
        }

        public void ShowEnergySaverAlert(bool on)
        {
            var c = EventColor("powermode", on ? Ui.Yellow : Ui.Gray);
            double sp = IconSpeed("powermode"); var pp = LaptopParts("powermode");
            LaptopAlert("powermode", "powermode", 2.8, c, s => LaptopAnims.Leaf(s, on, c, sp, pp),
                "Energiesparmodus", on ? "An – Windows spart Akku" : "Aus", g =>
                {
                    g.Glyph = BatteryActivity.Glyph;
                    g.LeftText = "Energiesparmodus";
                    g.RightText = on ? "An" : "Aus";
                    g.RightColor = on ? c : Ui.Gray;
                    g.CompactW = 270;
                });
        }

        /// <summary>Energiemodus aus der Island umschalten (Akku-Seite).</summary>
        public void SetPowerMode(string mode)
        {
            string before = lastPowerMode ?? PowerInfo.PowerMode();
            if (!PowerInfo.SetPowerMode(mode)) return;
            lastPowerMode = mode;   // kein zweiter Hinweis durch die nächste Abfrage
            ShowPowerModeAlert(mode, before);
        }

        // ---- Animationen der Laptop-Hinweise (Einstellungen › Animationen › Pro Ereignis) ----
        /// <summary>Gewählte Teile der Laptop-Animation (Einstellungen › Animationen › Laptop › Ablauf); fehlt = alle.</summary>
        public HashSet<string> LaptopParts(string evt)
        {
            string v = Settings.LaptopAnimParts != null && Settings.LaptopAnimParts.TryGetValue(evt, out var p) && p != null ? p : LaptopAnims.DefaultParts(evt);
            var set = new HashSet<string>(v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            if (Ui.Clean)   // Clean: kein Zittern, Aufspringen oder Blitzen – sofern dann noch etwas übrig bleibt
            {
                var calm = new HashSet<string>(set.Where(x => x != "shake" && x != "pop" && x != "flash"));
                if (calm.Count > 0) set = calm;
            }
            return set;
        }

        /// <summary>Ort des Laptop-Hinweises: island, left, right (die Warnung mit Countdown bleibt immer in der Island).</summary>
        public string LaptopPlace(string evt) =>
            evt != "batcrit" && Settings.LaptopPlace != null && Settings.LaptopPlace.TryGetValue(evt, out var p) && (p == "left" || p == "right") ? p : "island";

        /// <summary>Tempo des bewegten Symbols: 0 = ruhig, sonst Faktor (Langsam 0,6 · Normal 1 · Schnell 1,6).</summary>
        public double IconSpeed(string evt)
        {
            string v = Settings.IconMotion != null && Settings.IconMotion.TryGetValue(evt, out var m) ? m : "normal";
            double f = v switch { "off" => 0, "slow" => 0.6, "fast" => 1.6, _ => 1 };
            return Ui.Clean ? f * 0.8 : f;   // Clean: etwas ruhiger
        }

        /// <summary>Laptop-Hinweis mit bewegtem Symbol. „App“ an → große Ansicht (Island wird länger), sonst kleiner Hinweis;
        /// Licht und Hüpfen nach der Wahl für dieses Ereignis. noSpotlight: immer als Hinweis (z. B. Warnung mit Countdown).
        /// tap: Antippen (Standard: Akku-Seite).</summary>
        GenericActivity LaptopAlert(string evt, string id, double seconds, Color c, Func<double, FrameworkElement> icon,
                                    string title, string sub, Action<GenericActivity> setup, bool banner = false, Func<bool> tap = null, string place = null)
        {
            tap ??= () => { ShowBattery(); return true; };
            // am Bildschirmrand statt in der Island: eigene kleine Pille links oder rechts oben (wie beim Laden)
            place ??= LaptopPlace(evt);
            if (!banner && (place == "left" || place == "right"))
            {
                var texts = Ui.VStack(0, Ui.Text(title, 13, Ui.White, true, true));
                if (!string.IsNullOrEmpty(sub)) texts.Children.Add(Ui.Text(sub, 11, Ui.Dim, false));
                texts.VerticalAlignment = VerticalAlignment.Center;
                var content = Ui.HStack(9, icon(20), texts);
                content.VerticalAlignment = VerticalAlignment.Center;
                SideToast.Show(content, place == "right", MonRect, seconds);
                return null;
            }
            if (!banner && SpotlightOn(evt))
            {
                SpotlightE(evt, () => icon(26), c, title, sub, seconds, tap);
                return null;
            }
            var g = Alert(id, seconds, a =>
            {
                setup(a);
                a.Accent = c;
                a.IconFactory = icon;
                a.TapAction = tap;
            });
            Celebrate(c, evt);
            return g;
        }

        // ---- Akku kritisch ----
        /// <summary>Große rote Warnung mit Countdown bis zum Ruhezustand. Bleibt, bis du einsteckst (höchstens 2 min).</summary>
        public void ShowBatteryCritical(bool demo = false)
        {
            var until = Power.TimeLeft is TimeSpan t && t.TotalMinutes < 60 ? DateTime.Now + t : (DateTime?)null;
            if (demo) until = DateTime.Now.AddMinutes(4);
            int pct = demo ? 5 : Math.Max(0, BatteryPct);
            var c = EventColor("batcrit", Ui.Red);
            double sp = IconSpeed("batcrit"); var pp = LaptopParts("batcrit");
            string Sub()
            {
                if (pp.Contains("count") && until is DateTime u)   // Countdown abschaltbar (Ablauf)
                {
                    var left = u - DateTime.Now;
                    if (left.TotalSeconds > 0) return $"Noch {(int)left.TotalMinutes}:{left.Seconds:00} min – jetzt einstecken";
                }
                return pp.Contains("count") ? $"{pct} % – Windows geht gleich in den Ruhezustand" : $"{pct} % – jetzt einstecken";
            }
            LaptopAlert("batcrit", "batcrit", demo ? 8 : 120, c, s => Ui.Glyph("", s, Ui.Br(c)), "Akku kritisch", Sub(), g =>
            {
                g.Banner = true;
                g.Glyph = "";
                g.Title = "Akku kritisch";
                g.TitleColor = c;
                g.Subtitle = Sub();
                g.Ticker = a => a.Subtitle = Sub();
                g.RightFactory = () => LaptopAnims.CriticalBattery(pct, c, sp, pp);
            }, banner: true);
        }

        /// <summary>Farbe beim Laden aus den Einstellungen (Standard: Grün).</summary>
        public Color ChargeColor() =>
            !string.IsNullOrEmpty(Settings.ChargeColor) && CatStyle.TryColor(Settings.ChargeColor, out var c) ? c : Ui.Green;

        /// <summary>Zeitfaktor der Lade-Animation: langsam / normal / schnell.</summary>
        public static double ChargeAnimSpeedFactor(string speed) => (speed switch
        {
            "slow" => 1.6,
            "fast" => 0.6,
            _ => 1.0
        }) * (Ui.Clean ? 1.25 : 1.0);   // Clean: etwas ruhiger

        // ---- Kamera / Mikrofon ----
        List<string> lastCam = new List<string>(), lastMic = new List<string>();
        bool privacyInit;

        void PollPrivacy()
        {
            if (!Settings.ShowPrivacy)
            {
                camDot.Visibility = Visibility.Collapsed;
                micDot.Visibility = Visibility.Collapsed;
                return;
            }
            var cam = Privacy.AppsUsing("webcam");
            var mic = Privacy.AppsUsing("microphone");
            camDot.Visibility = cam.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            micDot.Visibility = mic.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            var newCam = cam.Except(lastCam).ToList();
            var newMic = mic.Except(lastMic).ToList();
            if (privacyInit && newCam.Count > 0)
                Alert("cam", 3, g =>
                {
                    g.Banner = true; g.Glyph = ""; g.Accent = Ui.Green;
                    g.Title = "Kamera aktiv"; g.Subtitle = string.Join(", ", newCam);
                });
            else if (privacyInit && newMic.Count > 0)
                Alert("mic", 3, g =>
                {
                    g.Banner = true; g.Glyph = ""; g.Accent = Ui.Orange;
                    g.Title = "Mikrofon aktiv"; g.Subtitle = string.Join(", ", newMic);
                });
            lastCam = cam;
            lastMic = mic;
            privacyInit = true;
        }

        /// <summary>Hinweis mit den Apps, die gerade Kamera und Mikrofon benutzen.</summary>
        public void ShowPrivacyApps()
        {
            if (lastCam.Count == 0 && lastMic.Count == 0) return;
            Alert("privacy", 5, g =>
            {
                g.Banner = true;
                g.Glyph = lastCam.Count > 0 ? "" : "";
                g.Accent = lastCam.Count > 0 ? Ui.Green : Ui.Orange;
                g.Title = lastCam.Count > 0 && lastMic.Count > 0 ? "Kamera und Mikrofon aktiv" : lastCam.Count > 0 ? "Kamera aktiv" : "Mikrofon aktiv";
                var parts = new List<string>();
                if (lastCam.Count > 0) parts.Add("Kamera: " + string.Join(", ", lastCam));
                if (lastMic.Count > 0) parts.Add("Mikrofon: " + string.Join(", ", lastMic));
                g.Subtitle = string.Join(" · ", parts);
                g.CompactW = 380;
            });
        }

        // ---- USB-Sticks ----
        HashSet<string> lastDrives;

        void PollUsb()
        {
            HashSet<string> now;
            try
            {
                now = new HashSet<string>(DriveInfo.GetDrives()
                    .Where(d => (d.DriveType == DriveType.Removable || d.DriveType == DriveType.Fixed) && d.IsReady)
                    .Select(d => d.Name));
            }
            catch { return; }

            if (lastDrives != null)
            {
                foreach (var d in now.Except(lastDrives))
                {
                    string label = "USB-Stick", info = d, free = null;
                    double? used = null;
                    bool hdd = false;
                    try
                    {
                        var di = new DriveInfo(d);
                        hdd = di.DriveType == DriveType.Fixed;
                        label = !string.IsNullOrEmpty(di.VolumeLabel) ? di.VolumeLabel : hdd ? "Externe Festplatte" : "USB-Stick";
                        if (di.TotalSize > 0)
                        {
                            used = 1 - (double)di.AvailableFreeSpace / di.TotalSize;
                            free = DownloadWatcher.FormatSize(di.AvailableFreeSpace);
                            info = $"{d.TrimEnd('\\')} · {DownloadWatcher.FormatSize(di.TotalSize - di.AvailableFreeSpace)} von {DownloadWatcher.FormatSize(di.TotalSize)} belegt";
                        }
                    }
                    catch { }
                    var path = d;
                    ShowDeviceAlert("usb-in", hdd ? "\uEDA2" : "\uE88E", label, info, used, Ui.Accent, () => { Open(path); return true; }, battery: false, free: free);   // kein Akku: freier Speicher mit Balken statt Ring
                }
                foreach (var d in lastDrives.Except(now))
                {
                    var path = d;
                    Alert("usb-out", 2.5, g =>
                    {
                        g.Glyph = ""; g.Accent = Ui.Gray;
                        g.LeftText = "Entfernt"; g.RightText = path; g.RightColor = Ui.Gray;
                        g.CompactW = 230;
                    });
                }
            }
            lastDrives = now;
        }

        // ---- Bluetooth ----
        static string DeviceGlyph(string name, out bool controller)
        {
            var n = (name ?? "").ToLowerInvariant();
            controller = new[] { "controller", "gamepad", "dualsense", "dualshock", "joy-con", "8bitdo", "xbox" }.Any(k => n.Contains(k));
            if (controller) return "\uE7FC";
            if (new[] { "pod", "bud", "head", "ear", "wh-", "wf-", "jbl", "bose", "beats", "sony", "kopfh", "headset", "soundcore", "anker", "jabra", "sennheiser", "q20", "q30", "q35", "q45" }.Any(k => n.Contains(k))) return "\uE7F6";
            if (n.Contains("mouse") || n.Contains("maus")) return "\uE962";
            if (n.Contains("keyboard") || n.Contains("tastatur")) return "\uE765";
            if (n.Contains("phone") || n.Contains("galaxy") || n.Contains("pixel")) return "\uE8EA";
            return "\uE702";
        }

        static Color BatteryColor(int pct) => pct <= 20 ? Ui.Red : pct <= 40 ? Ui.Orange : Ui.Green;

        /// <summary>
        /// Gerät verbunden: Banner mit Symbol und einem Ring, der sich füllt und bis zum
        /// exakten Akkustand (bzw. belegten Speicher) hochzählt.
        /// </summary>
        /// <summary>Farbe nach Akkustand mit den eingestellten Bereichen: unter „rot bis“ rot, ab „grün ab“ grün, dazwischen gelb.</summary>
        public Color BatteryBand(int pct)
        {
            int low = Math.Max(5, Math.Min(60, Settings.BatteryLow));
            int high = Math.Max(low + 5, Math.Min(100, Settings.BatteryHigh));
            return pct < low ? Ui.Red : pct < high ? Ui.Yellow : Ui.Green;
        }

        void ShowDeviceAlert(string id, string glyph, string title, string subtitle, double? fraction, Color ring, Func<bool> tap = null, bool battery = true, string free = null)
        {
            // eigene Farbe für dieses Gerät (Einstellungen → Animationen → Farbe pro Gerät): Licht und Symbol
            Color? devColor = null;
            if (id != "bt-preview")
            {
                Settings.SeenDevices ??= new List<string>();
                RememberName(Settings.SeenDevices, title);
                devColor = NamedColor(Settings.DeviceColors, title);
            }
            // Licht nach Akkustand (wenn eingeschaltet und der Akku bekannt ist) – geht vor der Gerätefarbe
            Color? glowColor = devColor;
            if (Settings.BatteryGlow && battery && fraction.HasValue)
            {
                var band = BatteryBand((int)Math.Round(fraction.Value * 100));
                glowColor = band;
                ring = band;
            }
            Celebrate(ring, "device", exact: glowColor);
            var a = Alert(id, 5, g =>
            {
                g.Banner = true;
                g.Glyph = glyph;
                g.GlyphFont = Ui.IconFont;
                g.Accent = devColor ?? Ui.WhiteC;
                g.Title = title;
                g.Subtitle = subtitle;
                g.CompactW = 410;
                g.Buttons.Clear();
                g.TapAction = tap;
                Func<FrameworkElement> ringF = () => new RingGauge(fraction ?? 0, ring, 46, 4);
                Func<FrameworkElement> checkF = () => Ui.Glyph("\uE73E", 20, Ui.Br(Ui.Green));
                // Akku: Ring. Speicher (USB-Stick, Festplatte): freier Platz mit Balken – der Ring sah dort wie ein Akku aus
                Func<FrameworkElement> storeF = () => StorageGauge(fraction ?? 0, free);
                g.RightFactory = !fraction.HasValue ? checkF : battery ? ringF : storeF;
            });
            Rebuild(a);
        }

        /// <summary>Speicheranzeige: „12,4 GB frei“ über einem Balken (belegter Anteil; orange ab 80 %, rot ab 90 %).</summary>
        static FrameworkElement StorageGauge(double used, string free)
        {
            used = Math.Max(0, Math.Min(1, used));
            var c = used >= 0.9 ? Ui.Red : used >= 0.8 ? Ui.Orange : Ui.Blue;
            var txt = Ui.Text((string.IsNullOrEmpty(free) ? Math.Round((1 - used) * 100) + " %" : free) + " frei", 12.5, Ui.White);
            txt.HorizontalAlignment = HorizontalAlignment.Right;
            var bar = new Bar(6, Ui.Br(c)) { Width = 92, Margin = new Thickness(0, 5, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            bar.Value = used;
            var box = Ui.VStack(0, txt, bar);
            box.VerticalAlignment = VerticalAlignment.Center;
            return box;
        }

        // Kopfhörer wie AirPods verbinden/trennen sich in der Ruhephase ständig neu – nicht jedes Mal melden
        readonly Dictionary<string, DateTime> btShown = new Dictionary<string, DateTime>();
        readonly Dictionary<string, DateTime> btGone = new Dictionary<string, DateTime>();

        // Kopfhörer (z. B. soundcore) verbinden sich im Standby alle paar Minuten neu. Darum:
        // pro Gerät höchstens alle 3 Stunden melden, und nur wenn es wirklich länger (≥ 20 Min) weg war.
        const double BtRepeatMinutes = 180, BtAwayMinutes = 20;

        bool BtAlertAllowed(string name)
        {
            var now = DateTime.Now;
            bool everGone = btGone.TryGetValue(name, out var gone);
            if (everGone && (now - gone).TotalMinutes < BtAwayMinutes) return false;                       // nur kurz weg gewesen
            if (btShown.TryGetValue(name, out var shown) && (now - shown).TotalMinutes < BtRepeatMinutes) return false; // schon gemeldet
            btShown[name] = now;
            return true;
        }

        void OnBtConnected(string name, int? battery)
        {
            // AirPods meldet die AirPods-Karte selbst – nicht doppelt
            if (IsAirPodsName(name) && AirPods != null && AirPods.Running) return;
            // Controller meldet XInput schon (PollControllers)
            var glyph = DeviceGlyph(name, out bool controller);
            if (controller && activities.Any(x => x.Id == "dev-controller")) return;
            if (!BtAlertAllowed(name ?? "")) return;
            ShowDeviceAlert(controller ? "dev-controller" : "bt-" + name, glyph, name,
                battery.HasValue ? $"Verbunden · Akku {battery.Value} %" : "Verbunden",
                battery.HasValue ? battery.Value / 100.0 : (double?)null,
                BatteryColor(battery ?? 100)); // Antippen schließt nur die Meldung (öffnete sonst im falschen Moment die Bluetooth-Seite)
        }

        /// <summary>Xbox-Controller (USB, Funk-Adapter oder Bluetooth) über XInput.</summary>
        void PollControllers()
        {
            for (int i = 0; i < 4; i++)
            {
                bool c = XInput.Connected(i);
                if (padsInit && c && !padConnected[i] && !activities.Any(x => x.Id == "dev-controller"))
                {
                    int? bat = XInput.Battery(i);
                    ShowDeviceAlert("dev-controller", "\uE7FC", "Xbox Controller",
                        bat.HasValue ? $"Verbunden · Akku ca. {bat.Value} %" : "Verbunden",
                        bat.HasValue ? bat.Value / 100.0 : (double?)null, BatteryColor(bat ?? 100));
                }
                else if (padsInit && !c && padConnected[i])
                {
                    Alert("dev-controller-off", 2.5, g =>
                    {
                        g.Glyph = "\uE7FC";
                        g.Accent = Ui.Gray;
                        g.LeftText = "Controller";
                        g.RightText = "Getrennt";
                        g.RightColor = Ui.Gray;
                        g.CompactW = 280;
                    });
                }
                padConnected[i] = c;
            }
            padsInit = true;
        }

        void OnBtDisconnected(string name)
        {
            if (IsAirPodsName(name) && AirPods != null && AirPods.Running) return;
            btGone[name ?? ""] = DateTime.Now;
            if (btShown.TryGetValue("off:" + name, out var t) && (DateTime.Now - t).TotalMinutes < BtRepeatMinutes) return;
            btShown["off:" + name] = DateTime.Now;
            ShowBtOff(name);
        }

        void ShowBtOff(string name) => Alert("bt-off-" + name, 2.5, g =>
        {
            g.Glyph = ""; g.Accent = Ui.Gray;
            g.LeftText = name; g.RightText = "Getrennt"; g.RightColor = Ui.Gray;
            g.CompactW = 300;
        });

        // ---- Netzwerk ----
        string lastWifi;
        int wifiCheckId;
        DispatcherTimer wifiDebounce;

        void OnNetworkChanged(object sender, NetworkAvailabilityEventArgs e)
        {
            bool on = e.IsAvailable;
            if (!on) lastWifi = null;
            // online und WLAN-Name an: der WLAN-Hinweis (mit Namen) ersetzt „Online“, falls es ein WLAN ist
            if (on && Settings.ShowWifiName) { _ = CheckWifi(true, false); return; }
            Dispatcher.BeginInvoke(new Action(() => ShowNetAlert(on)));
        }

        /// <summary>Adressen ändern sich auch beim Wechsel von einem WLAN ins andere – dann den neuen Namen zeigen.</summary>
        void OnNetworkAddressChanged(object sender, EventArgs e) => Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!Settings.ShowWifiName) return;
            // Windows meldet beim Verbinden mehrere Änderungen kurz hintereinander → kurz abwarten
            wifiDebounce ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            wifiDebounce.Stop();
            wifiDebounce.Tick -= WifiDebounceTick;
            wifiDebounce.Tick += WifiDebounceTick;
            wifiDebounce.Start();
        }));

        void WifiDebounceTick(object sender, EventArgs e)
        {
            wifiDebounce.Stop();
            _ = CheckWifi(false, false);
        }

        /// <summary>Fragt das aktuelle WLAN ab. onlineAlert: auf jeden Fall etwas zeigen (sonst „Online“), silent: nur merken.</summary>
        async System.Threading.Tasks.Task CheckWifi(bool onlineAlert, bool silent)
        {
            int id = ++wifiCheckId;
            string ssid = await System.Threading.Tasks.Task.Run(Native.CurrentWifiName);
            if (id != wifiCheckId) return;   // eine neuere Abfrage läuft schon
            bool changed = ssid != null && ssid != lastWifi;
            lastWifi = ssid;
            if (silent) return;
            if (ssid != null && (changed || onlineAlert)) ShowWifiAlert(ssid);
            else if (onlineAlert) ShowNetAlert(true);
        }

        public void ShowWifiAlert(string ssid) => Alert("net", 3, g =>
        {
            g.Glyph = "";
            g.Accent = Ui.Blue;
            g.LeftText = ssid;
            g.RightText = "Verbunden";
            g.RightColor = Color.FromArgb(170, 255, 255, 255);
            g.CompactW = Math.Min(340, Math.Max(250, 150 + ssid.Length * 7.5));
        });

        void ShowNetAlert(bool on) => Alert("net", 2.5, g =>
            {
                g.Glyph = "";
                g.Accent = on ? Ui.Green : Ui.Red;
                g.LeftText = on ? "Online" : "Offline";
                g.RightText = on ? "Verbunden" : "Kein Netzwerk";
                g.RightColor = Color.FromArgb(170, 255, 255, 255);
                g.CompactW = 250;
            });

        // ---- Vollbild ----
        void PollFullscreen()
        {
            bool fs = Settings.HideInFullscreen && !PrompterOpen && Native.IsForegroundFullscreen(hwnd);   // Teleprompter bleibt über Vollbild
            if (fs == fsHidden) return;
            fsHidden = fs;
            // gleiche Bewegung wie das automatische Wegfahren (nach oben gleiten statt ausblenden)
            if (fs && expandedAct != null) Collapse();
            if (fs) SetTucked(true);
            else { lastActive = DateTime.Now; SetTucked(false); }
            PlaceCats();
        }

        // =================================================================
        //  Funktionen, die Menü / Dashboard / Demos benutzen
        // =================================================================
        public static void Open(string target)
        {
            try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
            catch (Exception ex) { Program.Log(ex); }
        }

        public void StartTimer(TimeSpan d, string label = "Timer")
        {
            expandedAct = null;
            var t = new TimerActivity(d, label, Ui.Orange);
            t.Completed = () => TimerDone(label, "", Ui.Orange, null);
            Add(t);
            UpdateHoverScale();
        }

        void TimerDone(string label, string glyph, Color c, string emoji)
        {
            Native.Beep();
            if (SpotlightOn("timer"))
            {
                SpotlightE("timer", () => emoji != null ? Ui.Glyph(emoji, 18, Ui.White, Ui.EmojiFont) : Ui.Glyph(glyph, 18, Ui.Br(c)), c,
                          label + " abgelaufen", DateTime.Now.ToString("HH:mm") + " · Tippen zum Schließen", 8);
                return;
            }
            Celebrate(c, "timer");
            Alert("timerdone", 8, g =>
            {
                g.Banner = true;
                g.Glyph = emoji ?? glyph;
                g.GlyphFont = emoji != null ? Ui.EmojiFont : Ui.IconFont;
                g.Accent = c;
                g.Title = label + " abgelaufen";
                g.Subtitle = DateTime.Now.ToString("HH:mm") + " · Tippen zum Schließen";
            });
        }

        public void StartPomodoro(bool focus, int round)
        {
            expandedAct = null;
            foreach (var p in activities.OfType<TimerActivity>().Where(x => x.Pomodoro).ToList()) p.Finished = true;
            string label = focus ? $"Fokus {round}" : "Pause";
            var minutes = focus ? 25 : (round % 4 == 0 ? 15 : 5);
            var color = focus ? Ui.Red : Ui.Green;
            var t = new TimerActivity(TimeSpan.FromMinutes(minutes), label, color, "\U0001F345") { Pomodoro = true };
            t.Completed = () =>
            {
                TimerDone(label, null, color, "\U0001F345");
                StartPomodoro(!focus, focus ? round : round + 1);
            };
            Add(t);
            // Fokus-Modus läuft während der Fokusrunde mit (ohne eigene Pille – die Pomodoro-Pille zeigt die Zeit)
            if (focus && Settings.FocusWithPomodoro) StartFocus(minutes, t);
            else if (!focus && focusPomodoro != null) StopFocus(true);
            UpdateHoverScale();
        }

        public void ToggleStopwatch()
        {
            expandedAct = null;
            var sw = activities.OfType<StopwatchActivity>().FirstOrDefault();
            if (sw != null) { sw.Finished = true; Relayout(); }
            else Add(new StopwatchActivity());
            UpdateHoverScale();
        }

        public void ToggleMemo()
        {
            expandedAct = null;
            var m = activities.OfType<VoiceMemoActivity>().FirstOrDefault();
            if (m != null) { m.Stop(true); return; }
            var memo = new VoiceMemoActivity(Audio);
            if (!memo.Ok)
            {
                Alert("memo-err", 3, g =>
                {
                    g.Banner = true; g.Glyph = ""; g.Accent = Ui.Red;
                    g.Title = "Aufnahme nicht möglich"; g.Subtitle = "Kein Mikrofon gefunden";
                });
                return;
            }
            Add(memo);
            UpdateHoverScale();
        }

        public void MemoSaved(string path)
        {
            Alert("memo-saved", 4, g =>
            {
                g.Banner = true; g.Glyph = ""; g.Accent = Ui.Green;
                g.Title = "Sprachmemo gespeichert";
                g.Subtitle = Path.GetFileName(path) + " · Tippen zum Öffnen";
                g.TapAction = () => { Open(Path.GetDirectoryName(path)); return true; };
            });
        }

        public void ShowHelp()
        {
            var g = new GenericActivity
            {
                Id = "help",
                Priority = 1,
                Glyph = "",
                Accent = Ui.Accent,
                CompactW = 200,
                LeftText = "Hilfe",
                Title = "So bedienst du die Island",
                Subtitle = "Antippen = entfalten · nochmal = alle Funktionen",
                Detail = "Rechte Maustaste halten + ziehen = verschieben\n" +
                         "Gedrückt halten = alle Funktionen · Rechtsklick = Menü\n" +
                         "Katze anklicken = streicheln\n" +
                         "Strg+Alt+Leertaste = Übersicht · Strg+Alt+K = Kurzbefehle\n" +
                         "Strg+Alt+D = Downloads · Strg+Alt+M = Discord-Mikro\n" +
                         "Versteckt? Maus an den oberen Bildschirmrand\n" +
                         "Wischen ← blendet aus · Wischen → holt zurück\n" +
                         "Mausrad = Seite wechseln · Kreis antippen = tauschen\n" +
                         "Beenden: Rechtsklick → Beenden\n" +
                         $"Eigene Aktivitäten: http://localhost:{LocalApi.Port}/show?title=Hallo" +
                         (api.Running ? "" : " (API aus)"),
                ExpiresAt = DateTime.Now.AddSeconds(30)
            };
            Add(g);
            Expand(g);
        }

        // ---- Erweiterungen und Abfragen der lokalen API ----
        string lastMediaKey;

        void StartExtensions()
        {
            Extensions.StartEnabled(Settings);
            var fresh = Extensions.Unseen(Settings);
            if (fresh.Count == 0) return;
            Settings.Save();
            Alert("ext-new", 8, g =>
            {
                g.Banner = true;
                g.Glyph = "\uEA86";
                g.Accent = Ui.Blue;
                g.Title = fresh.Count == 1 ? "Neue Erweiterung: " + fresh[0].Name : fresh.Count + " neue Erweiterungen";
                g.Subtitle = "Antippen zum Einschalten";
                g.TapAction = () => { OpenSetup("extensions"); return true; };
            });
        }

        /// <summary>Songwechsel und Play/Pause an verbundene Ereignis-Ströme melden (nicht im Demo-Modus).</summary>
        void BroadcastMedia()
        {
            if (!api.HasListeners || Demo) return;
            bool has = Media.ShouldShow;
            string key = has ? Media.Title + "\u0001" + Media.Artist + "\u0001" + Media.Playing : "";
            if (key == lastMediaKey) return;
            lastMediaKey = key;
            api.Broadcast("media", new { type = "media", title = has ? Media.Title : null, artist = has ? Media.Artist : null, playing = has && Media.Playing, app = has ? Media.AppId : null });
        }

        public bool ApiRunning => api.Running;

        /// <summary>Testpille wie von einer Erweiterung (Einstellungen → Erweiterungen).</summary>
        public void ApiTest()
        {
            var q = new NameValueCollection { { "id", "test" }, { "title", "Hallo von der API" }, { "right", "Test" }, { "icon", "EA86" }, { "color", "0A84FF" }, { "seconds", "6" } };
            OnApi("/show", q, "");
        }

        /// <summary>Abfragen mit Antwort: /state (JSON). null = kein Abfrage-Pfad.</summary>
        string OnApiQuery(string path, NameValueCollection q)
        {
            if (path.StartsWith("/monitor")) return Dispatcher.Invoke(MonitorState);   // für die Monitor-Tests
            if (path.StartsWith("/phone")) return Dispatcher.Invoke(PhoneState);   // für die Tests von „Aufs Handy“ (Extras.cs)
            if (!path.StartsWith("/state")) return null;
            return Dispatcher.Invoke(() =>
            {
                bool has = Media.ShouldShow && !Demo;
                var ver = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                return System.Text.Json.JsonSerializer.Serialize(new
                {
                    app = "Die Geile Insel",
                    version = ver == null ? null : $"{ver.Major}.{ver.Minor}.{ver.Build}",
                    expanded = expandedAct != null,
                    page = expandedAct != null ? PageKeyOf(expandedAct) : null,
                    media = has ? new { title = Media.Title, artist = Media.Artist, playing = Media.Playing, app = Media.AppId } : null,
                    activities = activities.Where(a => a.Id.StartsWith("api-")).Select(a => a.Id.Substring(4)).ToArray(),
                    shelf = Shelf.Items.Count,
                    claude = ClaudeStateJson(),
                    weather = Weather.HasData ? new { temp = Math.Round(Weather.Temp), code = Weather.Code, day = Weather.IsDay, text = WeatherService.Text(Weather.Code), place = Weather.Place } : null,
                    next = NextEventJson(),
                    tour = AnimTourRunning ? new { step = animTourStep, count = AnimTourCount, busy = AnimBusy() } : null   // „Alle Animationen abspielen“
                });
            });
        }

        /// <summary>Für /state: wichtigste Claude-Sitzung (arbeitet vor wartet vor fertig) und die Nutzungs-Limits.</summary>
        object ClaudeStateJson()
        {
            var c = activities.OfType<ClaudeActivity>().Where(a => !a.Removed)
                .OrderBy(a => a.State == ClaudeState.Working ? 0 : a.State == ClaudeState.Waiting ? 1 : 2).FirstOrDefault();
            if (c == null && ClaudeTracker.FivePct == null && ClaudeTracker.WeekPct == null) return null;
            return new
            {
                page = c == null ? null : "live:" + c.Id,   // für /page?key=…
                state = c == null ? null : c.State == ClaudeState.Working ? "working" : c.State == ClaudeState.Waiting ? "waiting" : "done",
                project = c?.Project,
                action = c?.Action,
                seconds = c == null ? (double?)null : Math.Round((c.State == ClaudeState.Done ? c.DoneAfter : DateTime.Now - c.TaskStart).TotalSeconds),
                five = ClaudeTracker.FivePct,
                week = ClaudeTracker.WeekPct
            };
        }

        /// <summary>Für /state: nächster Termin (ohne ganztägige) in den nächsten 24 Stunden.</summary>
        object NextEventJson()
        {
            var e = Calendar.Next;
            if (e == null || e.Start > DateTime.Now.AddHours(24)) return null;
            return new { title = e.Title, start = e.Start.ToString("yyyy-MM-ddTHH:mm:ss"), end = e.End.ToString("yyyy-MM-ddTHH:mm:ss"), location = e.Location };
        }

        // ---- Lokale API ----
        void OnApi(string path, NameValueCollection q, string body)
        {
            if (path.StartsWith("/claude-limits")) { Claude.HandleLimits(body); return; }   // Statuszeile: Nutzungs-Limits
            if (path.StartsWith("/logitech")) { ShowLogitech(); return; }                       // Akku von Maus & Tastatur zeigen
            if (path.StartsWith("/test") && q["event"] == "snap" && q["path"] is string snapPath) { SnapIsland(snapPath, q["bg"] == "none"); return; }   // nur die Island als Bild speichern (Tests, ohne Bildschirmfoto)
            if (path.StartsWith("/test") && q["event"] == "office") { OfficeDemo(); return; }   // Büro mit Beispiel-Agenten vorführen
            if (path.StartsWith("/test") && q["event"] == "laptop")   // Laptop-Hinweise vorführen: kind=crit|mode|saver|saveroff|monitor|monoff|plane|planeoff|bt|btoff|page
            {
                switch (q["kind"]) { case "crit": ShowBatteryCritical(true); break; case "mode": ShowPowerModeAlert("performance", "efficiency"); break; case "saver": ShowEnergySaverAlert(true); break; case "saveroff": ShowEnergySaverAlert(false); break; case "monitor": ShowMonitorAlert(true); break; case "monoff": ShowMonitorAlert(false, null, 1); break; case "plane": ShowAirplaneAlert(true); break; case "planeoff": ShowAirplaneAlert(false); break; case "bt": ShowBluetoothRadioAlert(true); break; case "btoff": ShowBluetoothRadioAlert(false); break; default: ShowBattery(); break; }
                return;
            }
            if (path.StartsWith("/test") && q["event"] == "battery") { PreviewBatteryGlow(int.TryParse(q["pct"], out var bp) ? Math.Max(0, Math.Min(100, bp)) : 50); return; }   // Licht nach Akkustand vorführen
            if (path.StartsWith("/test") && q["event"] == "tour") { PlayAllAnimations(); return; }   // alle Animationen nacheinander (erneut = stoppen)
            if (path.StartsWith("/test") && q["event"] == "pro") { if (q["on"] == "1") { Settings.DesignPro = true; ApplySettings(); } else if (q["on"] == "0") { Settings.DesignPro = false; ApplySettings(); } else TestDesignPro(); return; }   // Design „Pro“ testen bzw. an/aus
            if (path.StartsWith("/test") && q["event"] == "stopall") { StopAllTestAnimations(); return; }   // alle Test-Animationen stoppen
            if (path.StartsWith("/test") && q["event"] == "companion")   // Begleiter vorführen: ?example=1 legt „Wüste“ an, ?costume=… zieht den Katzen Kostüme an, ?pack=Wueste|& (leer = Katzen), ?mode=always|expanded
            {
                if (q["example"] == "1") Companions.WriteExample();
                if (q["pack"] != null) Settings.CompanionPack = q["pack"];
                if (q["mode"] != null) Settings.CatsMode = q["mode"];
                if (int.TryParse(q["cats"], out var wantCats))   // ?cats=3 legt Beispiel-Katzen an (Test-Instanz ohne Katzen)
                    while (Settings.Cats.Count < Math.Min(4, wantCats))
                    {
                        var br = CatStyle.Breeds[Settings.Cats.Count % CatStyle.Breeds.Length];
                        Settings.Cats.Add(new CatConfig { Name = CatStyle.Names[Settings.Cats.Count], Breed = br.Key });
                    }
                if (q["costume"] != null)   // ?costume=desertcloak,desertsuit,goggles – reihum an die Katzen
                {
                    var cs = q["costume"].Split(',');
                    for (int ci = 0; ci < Settings.Cats.Count; ci++) Settings.Cats[ci].Accessory = cs[ci % cs.Length];
                }
                ApplySettings();
                return;
            }
            if (path.StartsWith("/test") && q["event"] == "stack") { if (q["side"] == "1") Settings.AlertStackSide = true; else if (q["side"] == "0") Settings.AlertStackSide = false; StackDemo(); return; }   // mehrere Hinweise gleichzeitig vorführen
            if (ToolsTest(path, q)) return;   // neue Werkzeuge (Werkzeuge.cs)
            if (path.StartsWith("/test") && q["event"] == "lyrics") { LyricsDemo(q["off"] != "1", q["open"]); return; }   // Songtext vorführen: Beispielsong ohne echte Musik (?open=home Startseite, ?open=none nichts öffnen, ?off=1 beenden)
            if (path.StartsWith("/test") && q["event"] == "github") { if (q["page"] == "1") { GitHub.FillDemo(); ShowGitHub(); } else GitHubDemo(q["fail"] == "1"); return; }   // GitHub: Lauf mit Ring und Ergebnis (?fail=1 rot), ?page=1 Seite mit Beispieldaten
            if (path.StartsWith("/test") && q["event"] == "ghalert")   // einzelner GitHub-Hinweis: kind=pr|review|comment|release
            {
                var k = q["kind"] ?? "pr";
                OnGitHubEvent(new GhEvent
                {
                    Kind = k, Key = "demo-" + k, Url = "https://github.com", Tone = k == "pr" ? "ok" : "info",
                    Title = k == "pr" ? "PR gemergt · #12" : k == "review" ? "Review angefragt · #41" : k == "comment" ? "3 neue Kommentare · insel" : "Release veröffentlicht · insel",
                    Subtitle = k == "pr" ? "insel · Systemmonitor als Seite" : k == "review" ? "tool · Dark Mode · von freund" : k == "comment" ? "Island flackert" : "v2.3.0",
                });
                return;
            }
            if (path.StartsWith("/test") && q["event"] == "system") { if (q["high"] == "1") OnSystemHigh("cpu", 0.94); else ShowSystem(); return; }   // Systemmonitor (?high=1: Warnung)
            if (path.StartsWith("/test") && q["event"] == "focus")   // Fokus: ?min=25 (0 = ohne Ende), ?stop=1 beenden, ?msg=3 Beispiel-Nachrichten schicken
            {
                if (q["stop"] == "1") { StopFocus(true); return; }
                if (int.TryParse(q["msg"], out var nm))
                {
                    for (int i = 0; i < nm; i++)
                    {
                        int n = i;
                        Alert("msg", 5, g => { g.Banner = true; g.Category = "message"; g.Glyph = ""; g.Accent = Ui.Green; g.Title = new[] { "Lena", "Max", "Team" }[n % 3]; g.Subtitle = new[] { "Kommst du später?", "Hab dir was geschickt", "Stand-up in 5 min" }[n % 3]; });
                    }
                    Alert("dl-done", 5, g => { g.Banner = true; g.Glyph = ""; g.Accent = Ui.Green; g.Title = "Download fertig"; g.Subtitle = "bericht.pdf"; });
                    return;
                }
                StartFocus(int.TryParse(q["min"], out var fm) ? fm : Settings.FocusMinutes);
                if (focusAct != null && q["open"] == "1") Expand(focusAct);
                return;
            }
            if (path.StartsWith("/test") && q["event"] == "update") { ShowUpdateAlert(q["v"] ?? "9.9.9", true); return; }   // Update-Hinweis vorführen (ohne Download)
            if (path.StartsWith("/focus")) { if (q["on"] == "0" || (q["on"] == null && FocusOn)) StopFocus(true); else StartFocus(int.TryParse(q["min"], out var am) ? am : Settings.FocusMinutes); return; }   // Fokus an/aus: ?on=1&min=50
            if (path.StartsWith("/test") && q["event"] == "fluid") { FluidDemo(q["what"]); return; }   // Apple-Gesten vorführen: pull, pullsoft, swipe, swipeslow, interrupt, wiggle
            if (path.StartsWith("/test") && q["event"] == "appledesign") { RunAppleDesignTest(null); return; }   // Apple Design Test (Ergebnis in apple-design-test.txt im Datenordner)
            if (path.StartsWith("/test") && q["event"] == "style") { TestAnimStyle(q["clean"] != "0"); return; }   // Beispiel im Clean- (?clean=1) bzw. Standard-Stil (?clean=0)
            if (path.StartsWith("/test") && q["event"] == "play")   // einzelne Animation für Aufnahmen: what=bounce|claude|message|device|charge|full|wifi
            {
                switch (q["what"]) { case "bounce": Bounce(); break; case "claude": PreviewAlert("claude"); break; case "message": PreviewAlert("message"); break; case "device": PreviewAlert("device"); break; case "charge": ShowChargingAlert(true, 78); break; case "full": ShowBatteryFullAlert(Settings.BatteryFullAt); break; case "wifi": ShowWifiAlert("Mein WLAN"); break; }
                return;
            }
            if (path.StartsWith("/test") && q["event"] == "record" && q["file"] != null)   // Island als GIF aufnehmen (?file=…&secs=5&scale=1.25&fps=20&w=860) – fertig, wenn Datei.txt daneben liegt
            {
                double secs = double.TryParse(q["secs"], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rs) ? rs : 5;
                double sc = double.TryParse(q["scale"], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rsc) ? rsc : 1.25;
                int fps = int.TryParse(q["fps"], out var rf) ? rf : 20;
                string file = q["file"];
                // Ausschnitt: 860 px breit um die Island (am Bildschirmrand bündig), Höhe ?h= DIP
                int pxw = int.TryParse(q["w"], out var qw) ? Math.Max(200, Math.Min(1600, qw)) : 860;   // ?w= Breite in Pixeln (seitliche Hinweise)
                double rw = pxw / sc, rh = double.TryParse(q["h"], out var qh) ? qh : 300;
                if (Height < TallH) { Height = TallH; UpdateLayout(); }   // kleines Fenster (Sparsam.cs): erst voll hoch, sonst fehlt unten etwas
                double pcx = pill.TranslatePoint(new Point(pill.ActualWidth / 2, 0), rootGrid).X;
                double rx = Math.Max(0, Math.Min(rootGrid.ActualWidth - rw, pcx - rw / 2));
                var rec = new GifRecorder(rootGrid, sc, new Rect(rx, 0, Math.Min(rw, rootGrid.ActualWidth), rh));
                rec.Start(secs, file, fps, pxw, msg => { try { System.IO.File.WriteAllText(file + ".txt", msg); } catch { } });
                return;
            }
            if (path.StartsWith("/test") && q["event"] == "set")   // Modi für Aufnahmen umschalten (?notch=0|1&corner=center|left|right&clean=0|1&pro=0|1)
            {
                if (q["notch"] != null) Settings.NotchMode = q["notch"] == "1";
                if (q["corner"] != null) Settings.NotchCorner = q["corner"];
                if (q["clean"] != null) Settings.CleanAnim = q["clean"] == "1";
                if (q["pro"] != null) Settings.DesignPro = q["pro"] == "1";
                ApplySettings();
                return;
            }
            if (path.StartsWith("/test") && q["event"] == "islandsnap" && q["snap"] != null)   // Island als Bild (?expand=1 große Island, ?timer=1 Beispiel-Timer, ?at=ms)
            {
                if (q["expand"] == "1") Expand(dashboard);
                if (q["timer"] == "1") Add(new TimerActivity(TimeSpan.FromMinutes(24) + TimeSpan.FromSeconds(40), "Fokus", Ui.Orange) { Host = this, Id = "demo-snap-timer" });
                var it = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(int.TryParse(q["at"], out var iat) ? iat : 1200) };
                it.Tick += (s, e) => { it.Stop(); SnapIsland(q["snap"]); };
                it.Start();
                return;
            }
            if (path.StartsWith("/test") && q["event"] == "setsnap" && q["snap"] != null)   // Einstellungsseite öffnen und als Bild speichern (?page=…&snap=Datei)
            {
                OpenSetup(q["page"]);
                if (q["open"] != null) setupWin?.OpenSections(q["open"]);   // ?open=anim-charge,… klappt Zeilen auf
                var st = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
                st.Tick += (s, e) => { st.Stop(); setupWin?.Snap(q["snap"]); };
                st.Start();
                return;
            }
            if (path.StartsWith("/test") && q["event"] == "glow")   // Licht-Effekt direkt vorführen (?style=orbit|halo|shine|ring, ?hop=1 hüpft dazu, ?snap=Datei&at=ms speichert ein Bild zu diesem Zeitpunkt)
            {
                if (q["alert"] != null) TestEvent(q["alert"], EventColor(q["alert"], Ui.Blue));   // ?alert=claude|message …: Hinweis dazu auslösen
                if (q["style"] != "none") Glow(Ui.Blue, q["style"] ?? "orbit");
                if (q["hop"] == "1") Bounce();
                if (q["snap"] != null) { var st = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(int.TryParse(q["at"], out var at) ? at : 300) }; st.Tick += (s, e) => { st.Stop(); SnapIsland(q["snap"]); }; st.Start(); }   // ein Bild nach ?at= ms (Bild dauert ~1 s, darum nur eins)
                return;
            }
            if (path.StartsWith("/test") && q["event"] == "msg") { ShowMessage(q["app"] ?? "WhatsApp", q["title"] ?? "Luca", q["body"] ?? "Kommst du heute noch?", null, null); return; }   // echte Nachricht vorführen (Verlauf, App-Farbe)
            if (path.StartsWith("/test") && q["event"] == "song") { PlayerUi.TestChange = q["dir"] == "-1" ? -1 : 1; return; }   // Songwechsel-Animation im Player vorführen
            if (path.StartsWith("/test") && q["event"] == "pause") { PlayerUi.TestToggle = true; return; }   // Play/Pause-Animation im offenen Player vorführen (2,5 s)
            if (path.StartsWith("/test") && q["event"] == "usb") { ShowDeviceAlert("usb-in", "", "USB-Stick", "E: · 16,5 GB von 28,9 GB belegt", 0.57, Ui.Accent, null, battery: false, free: "12,4 GB"); return; }   // USB-Stick-Meldung vorführen
            if (path.StartsWith("/test") && q["event"] == "fg")                               // Zurückspringen prüfen: Fenster mit diesem Titel nach vorn holen
            {
                var fh = AppActivator.FindWindow(q["title"] ?? "", null);
                if (fh != IntPtr.Zero) AiNative.ForceForeground(fh);
                return;
            }
            if (path.StartsWith("/test") && q["event"] == "replyprobe")                       // prüfen, ob unsichtbares Antworten ginge (sendet nichts) → replyprobe.txt
            {
                string pa = q["app"] ?? "WhatsApp", ps = q["sender"] ?? "";
                System.Threading.Tasks.Task.Run(() =>
                {
                    var pr = BackgroundReply.Check(pa, null, ps);
                    try { System.IO.File.WriteAllText(System.IO.Path.Combine(Program.DataDir, "replyprobe.txt"), pa + " / " + ps + ": " + pr + "\nletzter Versuch: " + lastBgProbe); } catch { }
                });
                return;
            }
            if (path.StartsWith("/test") && q["event"] == "shot")   // Bildschirmfoto-Vorschau vorführen (?path=Bild, sonst Bildschirm)
            {
                var img = q["path"] != null ? LoadShot(q["path"]) : ScreenOcr.CapturePrimary();
                if (img != null && img.CanFreeze && !img.IsFrozen) img.Freeze();
                ShowScreenshot(img, q["path"]);
                return;
            }
            if (path.StartsWith("/shelf"))   // Ablage: ?add=Pfad (mehrfach), ?text=…, ?clear=1, sonst Seite öffnen
            {
                if (q["clear"] == "1") Shelf.Clear();
                var adds = q.GetValues("add");
                if (adds != null) Shelf.AddFiles(adds);
                if (q["text"] != null) Shelf.AddText(q["text"]);
                if (q["open"] != "0") ShowShelf(); else { var sa = activities.OfType<ShelfActivity>().FirstOrDefault(); if (sa != null) Rebuild(sa); }
                return;
            }
            if (path.StartsWith("/test") && ExtrasTest(q["event"], q)) return;   // countdown, rain, phone (Extras.cs)
            if (path.StartsWith("/test") && SchemeTestRoute(q["event"], q)) return;   // Farbschemata: scheme, aiwait (Farben.cs)
            if (path.StartsWith("/test") && q["event"] == "site") { TestSiteLogo(q["title"] ?? ""); return; }   // Webseiten-Logo für einen Fenstertitel prüfen (speichert site-logo.png)
            if (path.StartsWith("/test")) { var tk = q["event"] ?? "message"; TestEvent(tk, EventColor(tk, Ui.Blue)); return; }   // Ereignis-Animation vorführen (?event=claude|timer|download|copy|message|device)
            if (path.StartsWith("/demo"))                                                       // Demo-Modus für Aufnahmen: Medien (Titel, Cover) ausblenden
            {
                Demo = q["on"] != "0";
                foreach (var mid in new[] { mediaAct?.Id, spotifyAct?.Id }) if (mid != null) { if (Demo) hidden.Add(mid); else hidden.Remove(mid); }
                pageCache.Clear();
                Relayout();
                return;
            }
            if (path.StartsWith("/page"))                                                       // Seite öffnen (?key=weather|calendar|…|close) oder wischen (?dir=1|-1)
            {
                if (q["dir"] != null && int.TryParse(q["dir"], out int dir)) SwipePage(Math.Sign(dir));
                else if (q["key"] == "close") Collapse();
                else OpenPage(q["key"] ?? "dashboard");
                return;
            }
            if (path.StartsWith("/player") && q["app"] != null) { PickPlayerByName(q["app"]); return; }   // Player wechseln (?app=chrome|spotify|…)
            if (path.StartsWith("/settings")) { OpenSetup(q["page"]); if (q["q"] != null) setupWin?.Search(q["q"]); return; }   // Einstellungen öffnen (?page=…&q=Suche)
            if (path.StartsWith("/claude")) { Claude.Handle(body, q); return; }
            string id = "api-" + (q["id"] ?? "1");
            if (path.StartsWith("/hide"))
            {
                var a = activities.FirstOrDefault(x => x.Id == id);
                if (a != null) { a.Finished = true; Relayout(); }
                return;
            }
            if (!path.StartsWith("/show")) return;

            var g = activities.FirstOrDefault(x => x.Id == id) as GenericActivity;
            bool isNew = g == null;
            if (isNew) g = new GenericActivity { Id = id, Priority = 55 };
            g.Title = q["title"];
            g.Subtitle = q["sub"];
            g.LeftText = q["left"] ?? q["title"];
            g.RightText = q["right"];
            g.Detail = q["detail"];
            if (q["icon"] != null)
            {
                try { g.Glyph = char.ConvertFromUtf32(Convert.ToInt32(q["icon"], 16)); g.GlyphFont = Ui.IconFont; } catch { }
            }
            if (q["emoji"] != null) { g.Glyph = q["emoji"]; g.GlyphFont = Ui.EmojiFont; }
            if (q["image"] != null)   // Bild statt Symbol (Pfad zu PNG/JPG auf diesem PC)
            {
                var src = ShelfActivity.Thumb(q["image"], 96);
                g.IconFactory = src == null ? null : (Func<double, FrameworkElement>)(size => new Border
                {
                    Width = size, Height = size, CornerRadius = new CornerRadius(size * 0.24), ClipToBounds = true,
                    Background = new ImageBrush(src) { Stretch = Stretch.UniformToFill }
                });
            }
            // Knöpfe: ?btn=E768&btn=E769 (Symbol als Hex-Code), Druck wird als Ereignis „button“ gemeldet
            string apiId = q["id"] ?? "1";
            g.Buttons.Clear();
            var btns = q.GetValues("btn");
            if (btns != null)
                for (int bi = 0; bi < Math.Min(btns.Length, 3); bi++)
                {
                    int idx = bi;
                    string glyph = "";
                    try { glyph = char.ConvertFromUtf32(Convert.ToInt32(btns[bi].Split(':')[0], 16)); } catch { }
                    g.Buttons.Add(new ActionButton(glyph, Ui.Br(Color.FromArgb(70, 255, 255, 255)), () => api.Broadcast("button", new { type = "button", id = apiId, index = idx })));
                }
            // Antippen: als Ereignis „tap“ melden; mit ?open=https://… zusätzlich die Webseite öffnen (nur http/https)
            string openTarget = q["open"];
            if (openTarget != null && !(Uri.TryCreate(openTarget, UriKind.Absolute, out var ou) && (ou.Scheme == Uri.UriSchemeHttp || ou.Scheme == Uri.UriSchemeHttps))) openTarget = null;
            g.TapAction = () =>
            {
                api.Broadcast("tap", new { type = "tap", id = apiId });
                if (string.IsNullOrWhiteSpace(openTarget)) return false;
                Open(openTarget);
                return true;
            };
            if (q["color"] != null)
            {
                try
                {
                    var c = q["color"].StartsWith("#") ? q["color"] : "#" + q["color"];
                    g.Accent = (Color)ColorConverter.ConvertFromString(c);
                }
                catch { }
            }
            if (q["progress"] != null && double.TryParse(q["progress"], NumberStyles.Float, CultureInfo.InvariantCulture, out var p))
                g.Progress = Math.Max(0, Math.Min(1, p));
            g.Banner = q["banner"] == "1";
            g.CompactW = q["width"] != null && double.TryParse(q["width"], NumberStyles.Float, CultureInfo.InvariantCulture, out var wv) ? wv : 250;
            if (q["seconds"] != null && double.TryParse(q["seconds"], NumberStyles.Float, CultureInfo.InvariantCulture, out var sec) && sec > 0)
            {
                g.IsAlert = true;
                g.Expandable = false;
                g.ExpiresAt = DateTime.Now.AddSeconds(sec);
            }
            if (isNew) Add(g);
            else Rebuild(g);
            if (q["glow"] != null) Glow(g.Accent, q["glow"]);   // ?glow=orbit / halo / shine / ring: Licht-Effekt dazu
        }

        // =================================================================
        //  Menüs (Rechtsklick + Buttons in der Übersicht)
        // =================================================================
        MenuItem MItem(string header, Action act)
        {
            var mi = new MenuItem { Header = header };
            mi.Click += (s, e) => { try { act(); } catch (Exception ex) { Program.Log(ex); } };
            return mi;
        }

        MenuItem MCheck(string header, bool value, Action<bool> set)
        {
            var mi = new MenuItem { Header = header, IsCheckable = true, IsChecked = value, StaysOpenOnClick = true };
            mi.Click += (s, e) => { set(mi.IsChecked); Settings.Save(); Relayout(); };
            return mi;
        }

        static MenuItem MHint(string text) => new MenuItem { Header = text, IsEnabled = false };

        void OpenMenu(ContextMenu cm)
        {
            Ui.StyleMenu(cm);
            cm.PlacementTarget = pill;
            cm.Placement = PlacementMode.Bottom;
            openCm = cm;
            cm.Opened += (s, e) => menuOpen = true;
            cm.Closed += (s, e) => { menuOpen = false; lastActive = DateTime.Now; };
            cm.IsOpen = true;
        }

        void AddTimerItems(ItemCollection items)
        {
            items.Add(MItem("Pomodoro (25 / 5)", () => StartPomodoro(true, 1)));
            items.Add(new Separator());
            foreach (var m in new[] { 1, 3, 5, 10, 15, 30, 60 })
            {
                int min = m;
                items.Add(MItem(min == 60 ? "1 Stunde" : (min == 1 ? "1 Minute" : $"{min} Minuten"), () => StartTimer(TimeSpan.FromMinutes(min))));
            }
        }

        void AddDemoItems(ItemCollection items)
        {
            items.Add(MItem("Navigation", () => Demos.Navigation(this)));
            items.Add(MItem("Flug", () => Demos.Flight(this)));
            items.Add(MItem("Fahrdienst (Uber)", () => Demos.Ride(this)));
            items.Add(MItem("Essenslieferung", () => Demos.Food(this)));
            items.Add(MItem("Sport-Ticker", () => Demos.Sports(this)));
            items.Add(MItem("Eingehender Anruf", () => Demos.Call(this)));
            items.Add(MItem("Bildschirmaufnahme", () => Demos.ScreenRecording(this)));
            items.Add(MItem("Hotspot", () => Demos.Hotspot(this)));
            items.Add(MItem("AirDrop", () => Demos.AirDrop(this)));
            items.Add(new Separator());
            items.Add(MItem("Face ID", () => Demos.FaceId(this)));
            items.Add(MItem("Apple Pay", () => Demos.Pay(this)));
            items.Add(MItem("AirPods verbunden", () => Demos.AirPods(this)));
            items.Add(MItem("Laden", () => Demos.Charging(this)));
            items.Add(MItem("Laden am Rand (rechts oben)", () => ShowChargingAlert(true, 78, "right")));
            items.Add(MItem("WLAN verbunden", () => ShowWifiAlert("Mein WLAN")));
            items.Add(MItem("Notch-Modus", PreviewNotch));
            items.Add(MItem("Stummmodus", () => Demos.Silent(this)));
            items.Add(new Separator());
            items.Add(MItem(AnimTourRunning ? "Animationen-Vorführung stoppen" : "Alle Animationen abspielen", PlayAllAnimations));
            items.Add(MItem("Apple Design Test", OpenAppleDesignTest));
            items.Add(MItem("Design „Pro“ testen", TestDesignPro));
            items.Add(new Separator());
            items.Add(MItem("Alle Test-Animationen stoppen", StopAllTestAnimations));
        }

        void AddSettingsItems(ItemCollection items)
        {
            items.Add(MItem("Alle Einstellungen …", OpenSetup));
            items.Add(new Separator());
            items.Add(MCheck("Automatisch nach oben ausblenden", Settings.AutoHide, v => { Settings.AutoHide = v; lastActive = DateTime.Now; }));
            items.Add(MCheck("… auch bei Musik, Timer und Downloads", Settings.HideWithActivities, v => { Settings.HideWithActivities = v; lastActive = DateTime.Now; }));
            items.Add(MCheck("Im Leerlauf als Pille zeigen", Settings.IdlePill, v => Settings.IdlePill = v));
            items.Add(MCheck("Bei Vollbild ausblenden (Spiele, Videos)", Settings.HideInFullscreen, v => Settings.HideInFullscreen = v));
            items.Add(new Separator());
            items.Add(MCheck("Lautstärke anzeigen", Settings.ShowVolume, v => Settings.ShowVolume = v));
            items.Add(MCheck("Kopieren anzeigen", Settings.ShowClipboard, v => Settings.ShowClipboard = v));
            items.Add(MCheck("Feststelltaste anzeigen", Settings.ShowCapsLock, v => Settings.ShowCapsLock = v));
            items.Add(MCheck("Bluetooth-Geräte anzeigen", Settings.ShowBluetooth, v => Settings.ShowBluetooth = v));
            items.Add(MCheck("Kamera-/Mikrofon-Punkte", Settings.ShowPrivacy, v => { Settings.ShowPrivacy = v; PollPrivacy(); }));
            items.Add(new Separator());
            items.Add(MCheck("Mit Windows starten", Autostart.Enabled, v => Autostart.Set(v)));
        }

        void AddPositionItems(ItemCollection items)
        {
            double side = MonRect.Width / 2;
            void Place(double x) { MoveTo(x, 0, false); Settings.Save(); Relayout(); }
            items.Add(MItem("Oben links", () => Place(-side)));
            items.Add(MItem("Oben Mitte (Standard)", () => Place(0)));
            items.Add(MItem("Oben rechts", () => Place(side)));
            items.Add(new Separator());
            items.Add(MHint("Frei verschieben: rechte Maustaste halten + ziehen"));
        }

        MenuItem SubMenu(string header, Action<ItemCollection> fill)
        {
            var mi = new MenuItem { Header = header };
            fill(mi.Items);
            return mi;
        }

        // Diese Menüs öffnen auch die Buttons in der Übersicht (Island antippen).
        // Timer: Auswahl wie in der Uhr-App (Drehräder) statt Menü
        public void ShowTimerMenu()
        {
            var a = activities.OfType<TimerPickerActivity>().FirstOrDefault() ?? new TimerPickerActivity(this) { Host = this };
            a.Finished = false;
            a.ExpiresAt = DateTime.Now.AddMinutes(2);
            if (activities.Contains(a)) Rebuild(a); else Add(a);
            Expand(a);
        }
        public void ShowDemoMenu() { var cm = new ContextMenu(); AddDemoItems(cm.Items); OpenMenu(cm); }
        public void ShowSettingsMenu() => OpenSetup("general");

        /// <summary>Nach Änderungen im Einstellungsfenster alles neu anwenden.</summary>
        public void ApplySettings()
        {
            Settings.Save();
            PollPrivacy();
            ApplyScale();
            Media.KeepPlayer = Settings.KeepPlayer;
            if (AirPods != null)
            {
                AirPods.SetRssiThreshold(Settings.AirPodsRssi);
                if (Settings.AirPodsEnabled) AirPods.Start(); else AirPods.Stop();
                if (Settings.AirPodsEnabled && Settings.AirPodsAap) AirPods.Aap.Start(); else AirPods.Aap.Stop();
            }
            LiquidGlass.Configure(Settings.Material != "flat", Settings.GlassTint);
            Ui.Accent = Ui.ParseColor(Settings.AccentColor, Ui.Blue);
            Ui.AlertDesign = Settings.AlertSize ?? "small";      // Design der Hinweise (klein, groß, Mitteilung, minimal, leuchtend)
            Ui.CompactAlerts = Ui.AlertDesign == "small" || Ui.AlertDesign == "minimal";
            CatView.CurlUp = Settings.CatsCurl;   // Katzen: im Schlaf einrollen
            CatView.Walk = Settings.CatsWalk;     // Katzen: neben der Island herumlaufen
            CatView.Vibe = Settings.CatsVibe;     // Katzen: zur Musik mitwippen
            CatView.MoodAuto = Settings.CatsMoodAuto;   // Katzen: Laune nach Tageszeit und Wetter
            Ui.AlertMotion = Settings.AlertMotion ?? "slide";
            if (cleanDemo == null) Ui.Clean = Settings.CleanAnim;
            if (proDemo == null) Ui.Pro = Settings.DesignPro;
            ApplyNotch();
            Ui.SpotifyAccent = Ui.ParseColor(Settings.SpotifyColor, Color.FromRgb(0x1E, 0xD7, 0x60));
            RefreshCatsIfChanged();   // nicht bei jeder Einstellung neu aufbauen (weckte die Katzen und ließ eine hüpfen)
            if (!Settings.ClaudeEnabled) Claude.Clear();   // Claude aus: laufende Kreise sofort weg statt einzufrieren
            UpdateBubbleSpacer();
            pageCache.Clear();   // Größe/Seiten können sich geändert haben
            lastActive = DateTime.Now;
            currentKey = "";
            Relayout();
            UpdatePillCorners();   // Design „Pro“ ändert den Radius, auch wenn die Größe gleich bleibt
        }

        /// <summary>0 = oben links, 1 = oben Mitte, 2 = oben rechts.</summary>
        public void PlaceTop(int where)
        {
            double side = MonRect.Width / 2;
            MoveTo(where == 0 ? -side : where == 2 ? side : 0, 0, false);
            Settings.Save();
            Relayout();
        }
        public void ShowPositionMenu() { var cm = new ContextMenu(); AddPositionItems(cm.Items); OpenMenu(cm); }

        /// <summary>Beendet die App.</summary>
        public void Quit() => Close();

        void ShowMenu()
        {
            var cm = new ContextMenu();

            cm.Items.Add(MItem("Alle Funktionen", () => Expand(dashboard)));
            cm.Items.Add(MItem("Kurzbefehle", ShowShortcuts));
            cm.Items.Add(MItem("Downloads", ShowDownloads));
            cm.Items.Add(MItem("Ton & Ausgabegerät", ShowSound));
            cm.Items.Add(MItem("Zwischenablage", ShowClipboardHistory));
            cm.Items.Add(MItem("Ablage", ShowShelf));
            cm.Items.Add(MItem("Nachrichten", ShowMessageHistory));
            cm.Items.Add(MItem("Apps", ShowApps));
            cm.Items.Add(MItem("Helligkeit", ShowBrightness));
            if (Settings.AiEnabled)
            {
                cm.Items.Add(MItem(Gemini.Name + " fragen", () => ShowAi(true)));
                cm.Items.Add(MItem("Text vom Bildschirm lesen", StartOcr));
            }
            cm.Items.Add(new Separator());

            cm.Items.Add(SubMenu("Timer", AddTimerItems));
            bool hasSw = activities.OfType<StopwatchActivity>().Any();
            cm.Items.Add(MItem(hasSw ? "Stoppuhr beenden" : "Stoppuhr", ToggleStopwatch));
            bool hasMemo = activities.OfType<VoiceMemoActivity>().Any();
            cm.Items.Add(MItem(hasMemo ? "Sprachmemo speichern" : "Sprachmemo", ToggleMemo));
            if (Teams.Active)
                cm.Items.Add(MItem(Teams.Meeting.Muted ? "Teams-Mikro einschalten" : "Teams stummschalten", Teams.ToggleMute));
            if (Discord.Connected)
                cm.Items.Add(MItem(Discord.MicOff ? "Discord-Mikro einschalten" : "Discord stummschalten", Discord.ToggleMute));
            cm.Items.Add(new Separator());

            cm.Items.Add(MItem("Einstellungen …", OpenSetup));
            cm.Items.Add(SubMenu("Position", AddPositionItems));
            cm.Items.Add(SubMenu("Demos", AddDemoItems));
            if (hidden.Count > 0)
                cm.Items.Add(MItem($"Ausgeblendete zurückholen ({hidden.Count})", () => { hidden.Clear(); hiddenStack.Clear(); Relayout(); }));
            cm.Items.Add(MItem("Einführung", () => ShowIntro()));
            cm.Items.Add(MItem("Hilfe", ShowHelp));
            cm.Items.Add(new Separator());
            cm.Items.Add(MItem("PC sperren", LockPc));
            cm.Items.Add(MItem("Beenden", Quit));

            OpenMenu(cm);
        }
    }
}
