using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Inhalt der Kreise neben der Island: klein, breit beim Drüberfahren und Hinweise im Kreis.
    /// Hat ein Hinweis schon einen Kreis (Claude, Timer, Termin …), spielt er dort statt in der Island.
    /// Regeln ohne Oberfläche: Services/Kreishinweise.cs, Reihenfolge und Seiten: Ringe.cs.
    /// </summary>
    public partial class IslandWindow
    {
        /// <summary>Ein Hinweis, der gerade in einem Kreis läuft.</summary>
        internal sealed class RingHint
        {
            public Activity Owner, Source;
            public string Kind, Title, Sub, Glyph, Why;   // Why: Anlass für das Licht
            public FontFamily GlyphFont;
            public Color Color;
            public Color[] Cols;
            public Color? TitleColor;
            public Func<FrameworkElement> Icon;
            public string GlowStyle;
            public bool Light, Hop, Important, Closing, Lit, Tight;   // Tight: kein Platz, leuchtet nur (RingPlatz.cs) · Lit: schon aufgetreten, beim Umzug in einen anderen Kreis nicht noch einmal
            public DateTime Start, OpenAt, Until, CloseEnd;
            public ClaudeState? State;
            public double Wide; public string WideAs;   // gemessene Breite und für welchen Stil
        }

        readonly Dictionary<Activity, RingHint> ringHints = new Dictionary<Activity, RingHint>();
        readonly Dictionary<Activity, DateTime> ringLinger = new Dictionary<Activity, DateTime>();
        readonly HashSet<Activity> ringForced = new HashSet<Activity>();   // Vorschau: immer als Kreis zeigen
        RingFace bubbleFace;
        Activity ringOwner;          // gehört der nächste Hinweis zu einem bestimmten Kreis (Claude-Sitzung)?
        DateTime ringBypass;         // Vorschauen der Hinweis-Designs zeigen immer die Island
        bool lastToRing;             // der letzte Hinweis ging in einen Kreis
        const int RingCloseMs = 460;   // so lange, wie die Größe braucht

        bool RingShown(Activity a) => a != null && expandedAct == null && (ringsRight.Contains(a) || ringsLeft.Contains(a));
        bool RingKindOn(string kind) => kind != null && Settings.RingHints && !Settings.RingHintMain.Contains(kind);
        bool InRing(Activity source) => source != null && ringHints.Values.Any(h => h.Source == source);

        RingFace FaceOf(Activity a) => a == null ? null : a == bubbleAct ? bubbleFace : ringViews.TryGetValue(a, out var v) ? v.Face : null;

        /// <summary>Der Kreis, zu dem ein Hinweis gehört (null = keiner).</summary>
        Activity FindRingOwner(Activity a, string kind)
        {
            if (ringOwner != null) return ringOwner;
            var shown = ringsRight.Concat(ringsLeft).ToList();
            string id = a.Id ?? "", title = (a as GenericActivity)?.Title ?? (a as SpotlightActivity)?.TitleText ?? "";
            if (a is HintAgainActivity again) return shown.OfType<SnoozeRingActivity>().FirstOrDefault(r => r.Hint == again.From);
            switch (kind)
            {
                case "claude": return shown.OfType<ClaudeActivity>().Where(c => !ringHints.ContainsKey(c)).OrderByDescending(c => c.State != ClaudeState.Working).ThenByDescending(c => c.TaskStart).FirstOrDefault();
                case "timer": return shown.OfType<TimerActivity>().LastOrDefault(t => t.Finished && !ringHints.ContainsKey(t) && title.StartsWith(t.Label));
                case "github": return shown.OfType<CiActivity>().FirstOrDefault(c => c.Finished && id.EndsWith("-" + c.Id.Replace("gh-run-", "")));
                case "calendar": return shown.OfType<GenericActivity>().FirstOrDefault(g => g.Id.StartsWith("cal-") && g.Title == title);
                case "download":
                    var loads = shown.OfType<GenericActivity>().Where(g => g.Finished && IsLoadRing(g) && !ringHints.ContainsKey(g)).ToList();
                    return loads.FirstOrDefault(g => g.Title == title) ?? (loads.Count == 1 ? loads[0] : null);
                case "days":
                    if (id == "free-tomorrow") return shown.OfType<FreeRingActivity>().FirstOrDefault();
                    string sub = (a as GenericActivity)?.Subtitle ?? "";
                    return shown.OfType<CountdownPillActivity>().FirstOrDefault(c => id.StartsWith("ownday-") ? id == "ownday-" + c.Item.Name : sub.StartsWith(c.Item.Name));
            }
            return null;
        }

        static bool IsLoadRing(Activity a) => a.Id.StartsWith("dl-") || a.Id.StartsWith("game-");

        /// <summary>Hinweis im passenden Kreis abspielen. false = er gehört in die Island.</summary>
        bool TryRingHint(Activity a)
        {
            if (!a.IsAlert) return false;
            lastToRing = false;
            string kind = RingRules.KindOf(a.Id, CategoryOf(a));
            if (!RingKindOn(kind) || fsHidden || IntroRunning || DateTime.Now < ringBypass) return false;
            var owner = FindRingOwner(a, kind);
            if (!RingShown(owner)) return false;
            if (snoozePick != null && ringHints.TryGetValue(owner, out var open) && open.Source == snoozePick) return false;   // dort wird gerade „10 Min · 1 Std · Morgen“ gewählt
            var look = CopyHint(a);
            if (look == null) return false;

            var now = DateTime.Now;
            var g = a as GenericActivity;
            string evt = kind is "claude" or "timer" or "download" ? kind : null;
            bool waits = a.Category == "claudewait" || a.Id == "claude-wait";
            bool important = RingRules.Important(a.Id, kind, look.Accent == Ui.Red);
            var h = new RingHint
            {
                Owner = owner, Source = a, Kind = kind, Title = look.Title, Sub = RingRules.ShortSub(g?.Subtitle ?? look.Sub),
                Glyph = look.Glyph, GlyphFont = look.GlyphFont ?? Ui.IconFont, Color = look.Accent, Important = important, Start = now,
                State = (owner as ClaudeActivity)?.State,
                // genau das Licht und Hüpfen, das der Hinweis in der Island hätte: nach der Wahl für das Ereignis, Termine und Tage ohne
                Light = evt != null ? AnimParts(evt).Contains("glow") : a.Id == "countdown-today",
                Hop = evt != null && AnimParts(evt).Contains("bounce"),
                GlowStyle = evt != null ? GlowStyleFor(evt) : a.Id == "countdown-today" ? "ring" : null,
                TitleColor = (a as SpotlightActivity)?.TitleColor ?? g?.TitleColor,
                Cols = evt != null ? SchemeFor(evt) : a.Id == "countdown-today" ? Schemes.Colors(Settings, "rainbow") : null,
                Why = ringWhyTest ?? Lights.WhyOf(a.Category == "message" ? "message" : evt, look.Accent == Ui.Red, waits)
            };
            if (kind == "claude")
            {
                h.Color = waits ? Ui.Yellow : ClaudeActivity.DoneColor();
                h.Glyph = waits ? "!" : "✓";   // dieselben Zeichen wie im Claude-Kreis, sonst springt es beim Wechsel
                h.GlyphFont = Ui.TextFont;
            }
            else if (kind == "download") { h.Glyph = "✓"; h.GlyphFont = Ui.TextFont; }
            // Symbol wie in der Island; ohne eigenes das Zeichen des Hinweises
            h.Icon = (a as SpotlightActivity)?.Icon ?? (look.Icon != null ? () => look.Icon(22) : () => Ui.Glyph(look.Glyph, 18, Ui.Br(look.Accent), look.GlyphFont ?? Ui.IconFont));
            if (!RingCanOpen(h)) return false;   // so schmal ist der Bildschirm: dann zeigt ihn die Island
            double secs = RingRules.Seconds(a.ExpiresAt.HasValue ? (a.ExpiresAt.Value - now).TotalSeconds : 5, important);
            if (animTour != null && ringForced.Contains(owner)) secs = Math.Min(secs, 4);   // Vorführung: Wichtiges nicht in voller Länge
            h.OpenAt = now.AddMilliseconds(tucked ? TuckMs : 0);   // Island versteckt: erst herauskommen, dann aufgehen
            h.Until = h.OpenAt.AddSeconds(secs);
            ringHints[owner] = h;
            ringLinger.Remove(owner);
            lastToRing = true;
            lastActive = now;
            CatsNotice(a);
            Relayout();
            if (h.OpenAt > now) RelayoutIn((h.OpenAt - now).TotalMilliseconds + 20);
            return true;
        }

        void RelayoutIn(double ms)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            t.Tick += (s, e) => { t.Stop(); Relayout(); };
            t.Start();
        }

        /// <summary>Abgelaufene Hinweise schließen (am Anfang jedes Neuaufbaus).</summary>
        void UpdateRingHints(DateTime now)
        {
            foreach (var h in ringHints.Values.ToList())
            {
                if (!activities.Contains(h.Owner) || expandedAct != null) { ReleaseRingHint(h); continue; }
                if (h.Closing) { if (now >= h.CloseEnd) ReleaseRingHint(h); continue; }
                bool over = h.Source.Finished || h.Owner is ClaudeActivity c && c.State != h.State;
                if (!over && h.Tight && (now - h.Start).TotalSeconds < 40 && h.Until < now.AddSeconds(1)) { h.Until = now.AddSeconds(1); continue; }   // wartet noch auf Platz
                if (!over && now < h.Until) continue;
                if (!over && (snoozePick == h.Source || now < snoozeHoverTest || FaceOf(h.Owner)?.Over == true)) { h.Until = now.AddSeconds(1); continue; }   // Maus drauf hält ihn
                h.Closing = true;
                h.CloseEnd = now.AddMilliseconds(RingCloseMs);
                if (snoozePick == h.Source) snoozePick = null;
                RelayoutIn(RingCloseMs + 20);
            }
        }

        void ReleaseRingHint(RingHint h)
        {
            ringHints.Remove(h.Owner);
            if (snoozePick == h.Source) snoozePick = null;
            // „Claude ist fertig“ vorbei → der fertige Kreis geht mit weg
            if (h.Owner is ClaudeActivity c && c.State == ClaudeState.Done && c.Id != pinnedId) c.Finished = true;
        }

        /// <summary>
        /// Darf ein beendeter Kreis noch stehen bleiben? Ja, solange sein Hinweis läuft – und einen Wimpernschlag lang,
        /// weil Timer, Downloads und Läufe erst enden und dann ihren Hinweis schicken.
        /// </summary>
        bool RingHolds(Activity a, DateTime now)
        {
            if (ringHints.ContainsKey(a)) return true;
            string kind = a is TimerActivity ? "timer" : a is CiActivity ? "github" : a is GenericActivity && IsLoadRing(a) ? "download" : null;
            if (!a.Finished || !RingKindOn(kind) || !RingShown(a)) { ringLinger.Remove(a); return false; }
            if (!ringLinger.TryGetValue(a, out var since)) { ringLinger[a] = now; RelayoutIn(280); return true; }
            if ((now - since).TotalMilliseconds < 250) return true;
            ringLinger.Remove(a);
            return false;
        }

        /// <summary>Alle Kreise auf den Stand der laufenden Hinweise bringen (am Ende jedes Neuaufbaus).</summary>
        void SyncRingHints()
        {
            var now = DateTime.Now;
            RingHint For(Activity a) => a != null && ringHints.TryGetValue(a, out var h) && !h.Closing && now >= h.OpenAt ? h : null;
            ShareRingRoom();
            if (bubbleAct != null) bubbleFace.SetHint(For(bubbleAct));
            foreach (var v in ringViews.Values.ToList()) v.Face.SetHint(For(v.Face.Act));
            slotsR.Clear(); slotsR.AddRange(ringsRight);
            slotsL.Clear(); slotsL.AddRange(ringsLeft);
        }

        /// <summary>Kreis mit Hinweis angetippt: Aktion des Hinweises, sonst wie beim normalen Kreis.</summary>
        bool TapRingHint(Activity owner)
        {
            if (owner == null || !ringHints.TryGetValue(owner, out var h) || h.Closing) return false;
            bool done = false;
            try { done = h.Source.OnTap(); } catch (Exception ex) { Program.Log(ex); }
            h.Source.Finished = true;
            if (!done && !owner.Finished && !(owner is SnoozeRingActivity)) { ringHints.Remove(owner); RingTapped(owner); return true; }
            if (owner.Id == pinnedId) ringHints.Remove(owner);   // Claude: der Kreis zieht in die Island um
            Relayout();
            return true;
        }

        /// <summary>Claude ist in einem Kreis fertig geworden. false = die Island zeigt es wie bisher.</summary>
        bool RingClaudeDone(ClaudeActivity a, string sub, Func<bool> tap)
        {
            if (!RingKindOn("claude") || !RingShown(a)) return false;
            return AddForRing(a, new SpotlightActivity(ClaudeDoneIcon, ClaudeActivity.DoneColor(), "Claude ist fertig", sub, 5, tap) { Host = this, Category = "claude", Id = "spotlight-claude", TitleColor = ClaudeActivity.DoneColor() });
        }

        /// <summary>Claude wartet: Island zeigen und, wenn es einen Kreis gibt, dort den Hinweis abspielen.</summary>
        public void ClaudeWaits(ClaudeActivity a)
        {
            Nudge();
            if (!RingKindOn("claude") || !RingShown(a)) return;
            if (ringHints.TryGetValue(a, out var old) && !old.Closing && old.State == ClaudeState.Waiting) return;   // meldet sich mehrfach
            string why = a.Action ?? "Wartet auf dich";
            AddForRing(a, new SpotlightActivity(() => Logos.Claude(22, 1, Ui.Yellow), Ui.Yellow, "Claude " + char.ToLower(why[0]) + why.Substring(1), a.Project, 6,
                () => { if (OfficeFor(a)) return true; pinnedId = a.Id; Relayout(); return true; }) { Host = this, Category = "claudewait", Id = "spotlight-claudewait" });
        }

        bool AddForRing(Activity owner, Activity hint)
        {
            ringOwner = owner;
            try { Add(hint); } finally { ringOwner = null; }
            return true;
        }

        // =====================================================================
        /// <summary>
        /// Ein Kreis neben der Island: Inhalt, Größe, Erscheinen und Verschwinden. Bewegt sich nach denselben Regeln wie die Island (Bewegung.cs).
        /// Der kleine Ring steht immer links an derselben Stelle; Breites und Hinweise blenden darüber ein und aus. So springt nichts,
        /// auch wenn die Maus mitten in der Bewegung zurückkommt.
        /// </summary>
        internal sealed class RingFace
        {
            public const double Size = 36, Gap = 8, BigH = 58, MaxW = 330, MoonW = 34;
            /// <summary>Under: kleiner Ring liegt sofort darunter, nur der Text geht. Over: Neues blendet über das Alte. Swap: wie jeder Inhaltswechsel der Island.</summary>
            enum Change { None, Under, Over, Swap }

            readonly IslandWindow host;
            readonly Border body;
            readonly Grid content;
            readonly bool left;
            readonly ScaleTransform zoom = new ScaleTransform(1, 1);
            readonly ScaleTransform grow = new ScaleTransform(1, 1) { CenterY = Size / 2 };
            readonly TranslateTransform drop = new TranslateTransform();
            readonly ShapeMotion motion;
            readonly FxStage stage;
            FrameworkElement layer;      // was gerade gilt; ältere Ebenen blenden nur noch aus
            string mode = "min";
            RingHint lastHint;
            double targetH = Size;
            bool gone = true, shown;

            // Aussehen: Zelda-Layout oder eigene Farben, für jeden Kreis einzeln (Kreisstil.cs, Kreisfarben.cs)
            readonly RingDress dress;
            /// <summary>Zeichnet ein Zelda-Layout diesen Kreis, liegt hier seine Bühne (ZeldaKreis.cs).</summary>
            readonly LayoutRingView lay = new LayoutRingView();
            Color? layInk;
            bool badge, warned, pictured;   // was beim letzten Färben galt
            /// <summary>Zelda-Layout dieses Kreises; null = keins.</summary>
            public GameLook Game { get; private set; }
            /// <summary>Etwas Leben: Teilchen und Pulse laufen, solange die Island es erlaubt.</summary>
            public void Wake() { if (!gone && lay.On) lay.Stage.Wecke(); }
            public bool Awake => lay.On && lay.Stage.Wach;
            /// <summary>Das Schrein-Ende ist gelandet.</summary>
            public void Flash() { if (!gone && lay.On) lay.Flash(); }

            public Activity Act { get; private set; }
            public RingHint Hint { get; private set; }
            public bool Over { get; private set; }
            public double TargetWidth { get; private set; } = Size;

            public RingFace(IslandWindow host, Border body, Grid content, Grid fx, bool left)
            {
                this.host = host; this.body = body; this.content = content; this.left = left;
                fx.IsHitTestVisible = false;
                body.RenderTransformOrigin = new Point(0.5, 0);   // wie die Island: wächst nach unten
                var scale = new ScaleTransform(1, 1);
                body.RenderTransform = new TransformGroup { Children = { zoom, scale, grow, drop } };
                motion = new ShapeMotion(host, body, Place, m => ((left ? m.Left : m.Right) / (Size + Gap) + 1) * Gap);
                stage = new FxStage { Layer = fx, Shape = body, Fx = scale, Ring = true, Look = () => Game, Size = () => new Size(TargetWidth, targetH) };
                body.SizeChanged += (s, e) => Round();
                dress = new RingDress(content, () => body.CornerRadius);
                ((Panel)fx.Parent).Children.Insert(0, lay.Stage);   // unter Grund und Inhalt (RingDress hat den Inhalt schon eingepackt)
                lay.Lebt = () => !gone && !Ui.ReduceMotion && !host.GameResting && (Over || Hint != null || DateTime.Now < host.gameUntil);
            }

            bool Dress(Activity a)
            {
                var w = host.WearOf(a);
                bool own = w.Game != null, changed = lay.Wear(Game = w.Game);
                layInk = own ? w.Symbol : null;
                if (changed) { body.Background = own ? Brushes.Transparent : Brushes.Black; content.Children.Clear(); if (mode != "min") { mode = "min"; Resize(Size, Size, false); } }
                return dress.Change(own ? RingWear.Plain : w) || changed;
            }

            Zelda.KreisDaten LayData() { var d = host.LayoutRing(Act, Hint); d.Symbol = layInk; return d; }
            /// <summary>Aus dem Haupttakt: Zeit, Fortschritt und Texte im Layout-Kreis auffrischen.</summary>
            public void LayTick()
            {
                if (!lay.On || Act == null || gone) return;
                lay.Data(LayData());
                if (mode == "wide") { double w = Math.Min(Math.Max(Size, host.RoomOf(this)), lay.WidthOf(LayData())); if (Math.Abs(w - TargetWidth) > 3) Resize(w, Size, true); }
            }

            /// <summary>Apply für einen Kreis im Zelda-Layout: Der Text fährt im Kreis selbst aus, darüber liegen nur Mond und Schlummer-Auswahl.</summary>
            void LayApply(bool testOver)
            {
                var d = LayData();
                double room = host.RoomOf(this) + 0.5, open = lay.WidthOf(d);
                string want = Over && open <= room ? "wide" : "min", extra = "";
                if (Hint != null)
                {
                    string st = Style == "light" && !Hint.Tight && (Over || testOver) ? "wide" : Style == "light" ? "light" : "wide";
                    extra = st == "light" ? "" : host.snoozePick == Hint.Source ? "pick" : (Over || testOver) && host.CanSnooze(Hint.Source) ? "moon" : "";
                    want = "hint|" + st + "|" + extra + "|" + Hint.Start.Ticks;
                }
                lay.Data(d);
                if (want == mode) return;
                mode = want;
                bool light = want.StartsWith("hint|light"), pick = extra == "pick", wide = want != "min" && !light && !pick;
                content.Children.Clear();
                if (pick) content.Children.Add(new Grid { Width = SnoozePickW, HorizontalAlignment = HorizontalAlignment.Left, Children = { host.SnoozePicker(Hint.Source, Size) } });
                else if (extra == "moon") content.Children.Add(new Grid { Width = open + MoonW, HorizontalAlignment = HorizontalAlignment.Left, Children = { host.MoonButton(Hint.Source, Size) } });
                foreach (FrameworkElement el in content.Children) { el.Opacity = 0; Fade(el, 1, FadeInMs, null, FadeWaitMs); }
                lay.Stage.BeginAnimation(OpacityProperty, new DoubleAnimation(pick ? 0 : 1, TimeSpan.FromMilliseconds(FadeOutMs)));
                lay.Open(wide);
                if (Hint == null) stage.Dim();
                Resize(pick ? SnoozePickW : wide ? open + (extra == "moon" ? MoonW : 0) : Size, Size, true);
                if (Hint == null || Hint.Lit) return;
                Hint.Lit = true;
                Shine(Hint, light);
            }

            // ---- Aussehen ----
            /// <summary>Hat sich das Aussehen geändert (Einstellung, Stil der Island), Inhalt damit neu bauen.</summary>
            public void Rewear()
            {
                if (Act != null && Dress(Act)) Set(Act);
            }

            /// <summary>Grund und Symbol passend zu dem färben, was gerade im Kreis steht.</summary>
            void Paint(bool smooth)
            {
                warned = Act?.RingWarns == true;
                pictured = dress.HasPicture(layer);
                dress.Paint(mode.StartsWith("hint") || badge, warned, mode == "wide", layer, smooth);
            }

            /// <summary>Aus dem Haupttakt: Kam eine Warnung dazu oder ein Bild, gilt sofort die andere Farbe.</summary>
            public void CheckPaint()
            {
                if (Act == null || lay.On || dress.Wear.Symbol == null) return;
                if (Act.RingWarns != warned || dress.HasPicture(layer) != pictured) Paint(true);
            }

            /// <summary>Ein neuer Hinweis bringt den Kreis kurz in Bewegung.</summary>
            void Stir() { if (Hint != null && !Hint.Lit && Game != null) host.GameMove(6); }

            // ---- Form ----
            /// <summary>Eckenradius nach Höhe: klein, „Groß“ und alles dazwischen.</summary>
            public static double Radius(double h, bool notch) => notch ? 14 + 6 * Math.Max(0, Math.Min(1, (h - Size) / (BigH - Size))) : h / 2;

            public void Round()
            {
                double w = body.ActualWidth, h = body.ActualHeight > 0 ? body.ActualHeight : Size, r = Radius(h, host.NotchOn);
                body.CornerRadius = host.NotchOn ? new CornerRadius(0, 0, r, r) : new CornerRadius(r);
                r = Math.Min(r, w / 2);
                content.Clip = w < 1 ? null : host.NotchOn ? new RectangleGeometry(new Rect(0, -r, w, h + r), r, r) : new RectangleGeometry(new Rect(0, 0, w, h), r, r);
            }

            /// <summary>Platz neben der Island: Gap = voll, 0 = keiner. Freigegeben wird er außen, der Kreis selbst bleibt rund und steht still.</summary>
            Thickness Place(double g)
            {
                double outer = (g / Gap - 1) * (Size + Gap);
                return left ? new Thickness(outer, 0, Gap, 0) : new Thickness(Gap, 0, outer, 0);
            }

            void Resize(double w, double h, bool smooth)
            {
                TargetWidth = w;
                targetH = h;
                motion.To(w, h, smooth);
                host.RingWidthChanged();
            }

            // ---- Erscheinen und Verschwinden ----
            /// <summary>
            /// Ein- und Ausblenden auf demselben Weg. Island: Der Kreis gleitet neben ihr hervor und wird dabei groß, wie die Hinweis-Pillen
            /// daneben (AlertStack.cs). Notch: Er fährt aus dem Bildschirmrand, mit Dauer und Kurve vom Verstecken der Island.
            /// </summary>
            public void Show(bool on, Action done = null)
            {
                shown = on;
                bool rim = host.NotchOn && !Ui.ReduceMotion;
                double up = -(Size + 40), aside = left ? 22 : -22, small = 0.8;
                if (on && gone)
                {
                    motion.Jump(Size, Size, 0);
                    foreach (var p in new[] { TranslateTransform.XProperty, TranslateTransform.YProperty }) drop.BeginAnimation(p, null);
                    foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) grow.BeginAnimation(p, null);
                    drop.X = rim ? 0 : aside;
                    drop.Y = rim ? up : 0;
                    grow.ScaleX = grow.ScaleY = rim ? 1 : small;
                    body.BeginAnimation(OpacityProperty, null);
                    body.Opacity = 0;
                    gone = false;
                }
                DoubleAnimation Move(double to, int ms, IEasingFunction ease) => new DoubleAnimation(to, TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 1 : ms)) { EasingFunction = ease };
                if (rim)
                {
                    if (on) motion.To(Size, Size, true, Gap);
                    body.BeginAnimation(OpacityProperty, Move(1, 0, null));
                    var fall = Move(on ? 0 : up, TuckMs, TuckEase(!on));
                    // erst hineinfahren, dann Platz freigeben
                    if (!on) fall.Completed += (s, e) =>
                    {
                        if (shown) return;   // inzwischen wieder gezeigt
                        body.BeginAnimation(OpacityProperty, Move(0, 0, null));
                        motion.To(Size, Size, true, 0);
                        End(done);
                    };
                    drop.BeginAnimation(TranslateTransform.YProperty, fall);
                    return;
                }
                drop.BeginAnimation(TranslateTransform.YProperty, Move(0, 0, null));
                motion.To(Size, Size, true, on ? Gap : 0);
                int way = ShapeMotion.Ms(true);
                drop.BeginAnimation(TranslateTransform.XProperty, Move(on ? 0 : aside, way, ShapeMotion.SmoothEase));
                foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) grow.BeginAnimation(p, Move(on ? 1 : small, way, ShapeMotion.SmoothEase));
                body.BeginAnimation(OpacityProperty, Move(on ? 1 : 0, on ? 220 : 200, null));
                if (!on) End(done);
            }

            void End(Action done)
            {
                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Ui.ReduceMotion ? 20 : 620) };   // bis die Feder ruht
                t.Tick += (s, e) => { t.Stop(); if (shown) return; gone = true; motion.Jump(0, Size, 0); done?.Invoke(); };   // Breite 0: unsichtbar darf er keine Maus mehr fangen
                t.Start();
            }

            /// <summary>„Claude ist fertig“: Die Island übernimmt den Kreis (away) oder gibt ihn zurück; so lange steuert sie Größe und Platz.</summary>
            public void Hand(bool away)
            {
                motion.Stop();
                shown = !away;
                gone = away;
                foreach (var p in new[] { TranslateTransform.XProperty, TranslateTransform.YProperty }) drop.BeginAnimation(p, null);
                foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) grow.BeginAnimation(p, null);
                drop.X = drop.Y = 0;
                grow.ScaleX = grow.ScaleY = 1;
            }

            // ---- Zustand ----
            /// <summary>Aktivität setzen oder ihren Inhalt neu bauen (dann bleibt die Ansicht, wie sie ist).</summary>
            public void Set(Activity a)
            {
                bool same = a == Act;
                Act = a;
                if (!same)
                {
                    Hint = lastHint = null;
                    stage.Dim();
                    bool was = mode != "min";
                    mode = "min";
                    if (was) Resize(Size, Size, true);
                }
                if (a != null) Dress(a);
                if (lay.On && a != null) { if (!same) { content.Children.Clear(); lay.Open(false); } lay.Data(LayData()); if (Hint != null || Over) Apply(); return; }
                if (same && Hint != null) { Paint(false); return; }   // der Hinweis bleibt, wie er ist
                Put(same && mode == "wide" ? Wide() : Small(false), Change.None);
                Paint(false);
            }

            public void SetOver(bool on)
            {
                if (Over == on) return;
                Over = on;
                host.HoverZoom(zoom, on);
                if (on && Game != null) host.GameMove(6);   // kurz etwas los, auch wenn die Island selbst keinen Stil hat
                if (Act == null) return;
                if (Hint != null) host.Relayout(); else Apply();
            }

            public void SetHint(RingHint h) { Hint = h; if (h != null) lastHint = h; if (Act != null) Apply(); }

            /// <summary>Der Kreis verschwindet: Text ausblenden, Breite und Platz steuert Show.</summary>
            public void Leave()
            {
                Hint = null; Over = false; Act = null;
                Stir();
                stage.Dim();
                host.HoverZoom(zoom, false);
                TargetWidth = targetH = Size;
                lay.Open(false);
                if (mode == "min") return;
                mode = "min";
                foreach (FrameworkElement el in content.Children) Fade(el, 0, FadeOutMs);
            }

            string Style => Hint == null ? "" : Hint.Tight ? "light" : Wanted;
            string Wanted => host.Settings.RingHintStyle is "big" or "light" ? host.Settings.RingHintStyle : "wide";

            /// <summary>So breit wird der Kreis mit diesem Hinweis (einmal gemessen).</summary>
            public double OpenWidth(RingHint h, bool over)
            {
                if (host.snoozePick == h.Source) return SnoozePickW;
                if (lay.On)
                {
                    if (Wanted == "light" && !over || Act == null) return Size;
                    if (h.WideAs != "layout") { h.Wide = lay.WidthOf(host.LayoutRing(Act, h)); h.WideAs = "layout"; }
                    return over && host.CanSnooze(h.Source) ? h.Wide + MoonW : h.Wide;
                }
                string st = Wanted == "light" && over ? "wide" : Wanted;
                if (st == "light") return Size;
                if (h.WideAs != st) { HintView(h, st == "big", "", st == "big" ? BigH : Size, false, out h.Wide); h.WideAs = st; }
                return over && host.CanSnooze(h.Source) ? Math.Min(MaxW, h.Wide + MoonW) : h.Wide;   // mit der Maus darauf kommt der Mond dazu
            }

            void Apply()
            {
                Stir();
                bool testOver = DateTime.Now < host.snoozeHoverTest;
                if (lay.On) { LayApply(testOver); return; }
                string want = Act.BubbleHoverWidth > 0 && Over && Act.BubbleHoverWidth <= host.RoomOf(this) + 0.5 ? "wide" : "min";
                if (Hint != null)
                {
                    string st = Style == "light" && !Hint.Tight && (Over || testOver) ? "wide" : Style;
                    string extra = st == "light" ? "" : host.snoozePick == Hint.Source ? "pick" : (Over || testOver) && host.CanSnooze(Hint.Source) ? "moon" : "";
                    want = "hint|" + st + "|" + extra + "|" + Hint.Start.Ticks;
                }
                if (want == mode) return;
                string from = mode;
                mode = want;
                if (want == "min")
                {
                    Put(Small(lastHint != null && Act.Finished), from == "wide" ? Change.Under : Change.Swap);
                    Paint(true);
                    stage.Dim();
                    Resize(Size, Size, true);   // zurück auf Kreisgröße immer ohne Nachfedern
                    return;
                }
                if (want == "wide")
                {
                    Put(Wide(), from == "min" ? Change.Over : Change.Swap);
                    Paint(true);
                    stage.Dim();
                    Resize(Act.BubbleHoverWidth, Size, false);
                    return;
                }

                var part = want.Split('|');
                var was = from.Split('|');
                bool fresh = !Hint.Lit, moved = !fresh && from == "min", light = part[1] == "light";   // moved: läuft schon, ist nur in diesen Kreis umgezogen
                // nur der Mond kommt dazu oder geht: Der Text steht schon da und tritt nicht noch einmal auf
                bool sameText = !fresh && was.Length > 2 && was[1] == part[1] && was[2] != "pick" && part[2] != "pick";
                double h = part[1] == "big" ? BigH : Size, w = Size;
                var el = light ? Lamp() : HintView(Hint, part[1] == "big", part[2], h, !sameText && !moved, out w);
                Put(el, sameText ? Change.Over : Change.Swap);
                Paint(true);
                if (fresh && !light) host.SlideIn(el);
                Resize(w, h, Ui.AlertMotion != "morph");   // wie die Island: „Tropfen“ federt, alles andere gleitet
                if (!fresh) { if (moved && light && Hint.Important) Shine(Hint, true); return; }
                Hint.Lit = true;
                if (!light) host.Morph(stage);
                Shine(Hint, light);
            }

            /// <summary>Licht und Hüpfen, wie in Einstellungen › Animationen für das Ereignis gewählt. Erst streckt sich der Kreis, dann läuft das Licht.</summary>
            void Shine(RingHint h, bool light)
            {
                bool glow = h.Light || light, again = light && h.Important;   // „Nur Licht“: Wichtiges leuchtet bis zum Schluss
                if (!glow && !h.Hop || Ui.ReduceMotion) return;
                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(light ? 30 : 320) };
                t.Tick += (s, e) =>
                {
                    if (Hint != h || h.Closing || again && !mode.StartsWith("hint|light")) { t.Stop(); return; }
                    if (glow && host.mode?.LightOff != true && !host.tucked && !host.fsHidden) host.Glow(stage, h.Color, h.GlowStyle, h.Cols, h.Why);
                    if (h.Hop) host.Bounce(stage);
                    if (again) t.Interval = TimeSpan.FromMilliseconds(2300); else t.Stop();
                };
                t.Start();
            }

            // ---- Ansichten ----
            FrameworkElement Small(bool done)
            {
                FrameworkElement m = null;
                badge = done;
                if (done) m = Badge();   // Timer oder Download ist vorbei: das Zeichen bleibt bis zum Schluss
                else try { m = Act.BuildMinimal(); } catch (Exception ex) { Program.Log(ex); }
                return Slot(m);
            }

            static Grid Slot(FrameworkElement m)
            {
                var slot = new Grid { Width = Size, HorizontalAlignment = HorizontalAlignment.Left, Background = Brushes.Transparent };
                if (m == null) return slot;
                m.HorizontalAlignment = HorizontalAlignment.Center;
                m.VerticalAlignment = VerticalAlignment.Center;
                slot.Children.Add(m);
                return slot;
            }

            FrameworkElement Wide()
            {
                FrameworkElement m = null;
                try { m = Act.BuildBubbleHover(); } catch (Exception ex) { Program.Log(ex); }
                m ??= new Grid();
                m.HorizontalAlignment = HorizontalAlignment.Left;
                m.VerticalAlignment = VerticalAlignment.Center;
                return m;
            }

            /// <summary>Voller Ring in der Farbe des Hinweises mit Zeichen in der Mitte.</summary>
            FrameworkElement Badge()
            {
                var h = lastHint;
                var g = new Grid { Width = 28, Height = 28 };
                g.Children.Add(new System.Windows.Shapes.Ellipse { Stroke = Ui.Br(h.Color), StrokeThickness = 2.4 });
                bool text = h.GlyphFont == Ui.TextFont;
                var t = Ui.Glyph(h.Glyph, text ? 14 : 11.5, Ui.Br(h.Color), h.GlyphFont);
                if (text) t.FontWeight = FontWeights.Bold;
                t.HorizontalAlignment = HorizontalAlignment.Center;
                t.VerticalAlignment = VerticalAlignment.Center;
                g.Children.Add(t);
                return g;
            }

            /// <summary>„Nur Licht“: Das Zeichen springt hinein wie das Symbol eines Hinweises in der Island.</summary>
            FrameworkElement Lamp()
            {
                var badge = Badge();
                if (!Hint.Lit && !Ui.ReduceMotion)
                {
                    var scale = new ScaleTransform(1, 1);
                    var turn = new RotateTransform(0);
                    badge.RenderTransformOrigin = new Point(0.5, 0.5);
                    badge.RenderTransform = new TransformGroup { Children = { scale, turn } };
                    SpotlightActivity.PopIn(scale, turn);
                }
                return Slot(badge);
            }

            /// <summary>Derselbe Hinweis wie in der Island (SpotlightActivity.View): „Breit“ ist eine Zeile, „Groß“ hat zwei.</summary>
            FrameworkElement HintView(RingHint Hint, bool big, string extra, double h, bool enter, out double width)
            {
                if (extra == "pick")
                {
                    width = SnoozePickW;
                    return new Grid { Width = width, HorizontalAlignment = HorizontalAlignment.Left, Children = { host.SnoozePicker(Hint.Source, h) } };
                }
                string d = AlertLook.D;
                if (big && (d == "small" || d == "minimal")) d = "normal";   // die kleinen Designs kennen nur eine Zeile
                double icon = big ? 38 : d == "minimal" ? 22 : 24, moon = extra == "moon" ? MoonW : 0;
                var look = new SpotlightActivity.Shape { Design = d, OneLine = !big, Icon = icon, Pad = new Thickness(big ? (BigH - icon - 2) / 2 : (Size - icon - 2) / 2, 0, 13, 0) };
                var view = SpotlightActivity.View(Hint.Icon, Hint.Color, Hint.Title, Hint.Sub ?? "", Hint.TitleColor, look, enter);
                view.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double text = Math.Min(MaxW - moon, Math.Ceiling(view.DesiredSize.Width) + 1);
                width = text + moon;
                view.VerticalAlignment = VerticalAlignment.Center;
                var box = new Grid { Width = text, Height = h, HorizontalAlignment = HorizontalAlignment.Left };
                box.Children.Add(view);
                var g = new Grid { Width = width, HorizontalAlignment = HorizontalAlignment.Left, Background = AlertLook.Wash(Hint.Color) ?? Brushes.Transparent };
                g.Children.Add(box);
                if (moon > 0) g.Children.Add(host.MoonButton(Hint.Source, h));
                return g;
            }

            // ---- Übergänge ----
            void Put(FrameworkElement el, Change how)
            {
                layer = el;
                var old = content.Children.Cast<FrameworkElement>().ToList();
                if (how == Change.None || Ui.ReduceMotion && old.Count == 0)
                {
                    content.Children.Clear();
                    content.Children.Add(el);
                    return;
                }
                foreach (var o in old) { o.IsHitTestVisible = false; o.HorizontalAlignment = HorizontalAlignment.Left; }
                void Out(FrameworkElement o) => Fade(o, 0, FadeOutMs, () => content.Children.Remove(o));
                if (how == Change.Under)
                {
                    content.Children.Insert(0, el);
                    old.ForEach(Out);
                    return;
                }
                el.Opacity = 0;
                content.Children.Add(el);
                if (how == Change.Swap)
                {
                    old.ForEach(Out);
                    Fade(el, 1, FadeInMs, null, old.Count > 0 ? FadeWaitMs : 60);
                    return;
                }
                Fade(el, 1, FadeInMs, () =>
                {
                    if (layer != el) return;
                    foreach (var o in content.Children.Cast<FrameworkElement>().Where(o => o != el).ToList()) content.Children.Remove(o);
                }, FadeWaitMs);
            }

            /// <summary>Überblenden bleibt auch bei „Animationen aus“ (nichts bewegt sich dabei).</summary>
            static void Fade(FrameworkElement el, double to, int ms, Action done = null, int wait = 0)
            {
                var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { BeginTime = TimeSpan.FromMilliseconds(wait) };
                if (done != null) a.Completed += (s, e) => done();
                el.BeginAnimation(OpacityProperty, a);
            }
        }

        // ---------------- Vorführen ----------------
        /// <summary>
        /// /test?event=ringhint&amp;kind=claude|wait|timer|download|cal|ci|cifail[&amp;style=wide|big|light][&amp;on=0|1][&amp;main=claude,timer]
        /// Der Kreis erscheint, kurz danach kommt sein Hinweis – über denselben Weg wie im Alltag, mit erfundenen Daten.
        /// hover=1|0: Maus auf dem Kreis nachstellen · frames=Pfad&amp;ms=60&amp;n=8: Bilderfolge der Island speichern
        /// tap=1: antippen · info=Datei: Zustand anhängen
        /// </summary>
        string ringWhyTest;   // Vorschau: Licht für diesen Anlass, egal was der Hinweis ist
        bool RingHintTest(string evt, NameValueCollection q)
        {
            ringWhyTest = q["why"];   // ?why=message|ask|done|error: bis zum nächsten Aufruf
            if (evt == "ringtour") { PlayRingTour(); return true; }
            if (evt != "ringhint") return false;
            if (RingRules.Styles.Contains(q["style"])) Settings.RingHintStyle = q["style"];   // gilt bis zum Neustart
            if (q["on"] != null) Settings.RingHints = q["on"] == "1";
            if (q["main"] != null) Settings.RingHintMain = q["main"].Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
            if (q["hover"] == "1") ringHoverTest = DateTime.Now.AddSeconds(20);
            if (q["hover"] != null) (ringHints.Values.Select(h => FaceOf(h.Owner)).FirstOrDefault(f => f != null) ?? (bubbleAct != null ? bubbleFace : ringViews.Values.FirstOrDefault()?.Face))?.SetOver(q["hover"] == "1");
            if (q["frames"] is string into)
            {
                int n = int.TryParse(q["n"], out var c) ? c : 8, i = 0;
                var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(int.TryParse(q["ms"], out var ms) ? ms : 60) };
                var shots = new List<System.Windows.Media.Imaging.BitmapSource>();
                // erst alles aufnehmen, dann speichern: Das Schreiben würde die Bewegung ausbremsen
                tm.Tick += (s, e) =>
                {
                    if (SeasonShot("#505058") is { } shot) shots.Add(shot);
                    if (++i < n) return;
                    tm.Stop();
                    for (int x = 0; x < shots.Count; x++) Shelf.SavePng(shots[x], into + "-" + (x + 1) + ".png");
                };
                tm.Start();
            }
            if (q["tap"] == "1") RingTapped(ringHints.Keys.LastOrDefault() ?? bubbleAct);
            if (q["info"] is string log) System.IO.File.AppendAllText(log, $"Hinweise {ringHints.Count}, Island: {currentAct?.Id ?? "leer"}, Kreise: {string.Join(" ", ringsLeft.Concat(ringsRight).Select(a => a.Id.Split('-')[0]))}, versteckt: {tucked}, offen: {expandedAct?.Id}\r\n");
            if (q["kind"] != null) RingHintDemo(q["kind"], int.TryParse(q["wait"], out var w) ? w : 1500);
            return true;
        }

        // ---- Test-Knopf (Einstellungen › Ringe & Rangfolge › „Alles testen“) und Schritte in „Alle Animationen abspielen“ ----
        bool ringTour;      // läuft der Test der Kreise (sonst: alle Animationen)?
        int ringDemoRun;    // zählt hoch, wenn Vorführungen enden: was noch wartet, startet dann nicht mehr

        public bool RingTourRunning => animTour != null && ringTour;
        public int RingTourCount => RingTourSteps(true).Count;
        /// <summary>Alles rund um die Kreise nacheinander zeigen, mit den aktuellen Einstellungen – erneut aufrufen bricht ab.</summary>
        public void PlayRingTour() => PlayTour(RingTourSteps(true), true);

        /// <summary>Schritte: Name (mit Zusatz, wenn die Art auf „In der Insel“ steht), Mindestdauer, was gezeigt wird. all = alle Arten.</summary>
        List<(string Name, double Secs, Action Run)> RingTourSteps(bool all)
        {
            var list = new List<(string, double, Action)> { ("Kreis: Drüberfahren und wieder einfahren", 5.0, RingHoverDemo) };
            void Kind(string kind, string name, Action run) => list.Add((name + (RingKindOn(kind) ? " · im Kreis" : " · in der Insel"), 4.2, run));
            Kind("claude", "Claude ist fertig", () => RingHintDemo("claude", 1200));
            if (!all) return list;
            Kind("claude", "Claude wartet auf dich", () => RingHintDemo("wait", 1200));
            Kind("timer", "Timer abgelaufen", () => RingHintDemo("timer", 1200));
            Kind("github", "GitHub-Lauf fehlgeschlagen", () => RingHintDemo("cifail", 1200));
            Kind("calendar", "Termin", () => RingHintDemo("cal", 1200));
            Kind("download", "Download fertig", () => RingHintDemo("download", 1200));
            Kind("days", "Morgen frei", () => TestApi("/test?event=free&alert=1&secs=9"));
            return list;
        }

        /// <summary>Beispiel-Kreis breit und wieder schmal machen, als wäre die Maus darauf.</summary>
        void RingHoverDemo()
        {
            var a = DemoClaude();
            int run = ringDemoRun;
            void Over(double at, bool on)
            {
                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(at) };
                t.Tick += (s, e) => { t.Stop(); if (run != ringDemoRun && on) return; ringHoverTest = DateTime.Now.AddSeconds(on ? 4 : 0); FaceOf(a)?.SetOver(on); };
                t.Start();
            }
            Over(0.9, true); Over(2.4, false);
        }

        ClaudeActivity DemoClaude()
        {
            var a = new ClaudeActivity("claude-demo-" + DateTime.Now.Ticks);
            a.SetProject("insel");
            a.ToolStarted("Bearbeitet Ringe.cs");
            a.AdoptStart(DateTime.Now.AddSeconds(-192));
            a.ExpiresAt = DateTime.Now.AddSeconds(40);
            a.Host = this;
            ringForced.Add(a);
            Add(a);
            return a;
        }

        /// <summary>Beispiel-Kreise samt Hinweisen beenden; echte Kreise bleiben.</summary>
        void EndRingDemos()
        {
            ringDemoRun++;
            if (ringForced.Count == 0) return;
            foreach (var a in ringForced)
            {
                if (ringHints.TryGetValue(a, out var h)) ReleaseRingHint(h);
                ringLinger.Remove(a);
                a.Finished = true;
                foreach (var key in dlActs.Where(x => x.Value == a).Select(x => x.Key).ToList()) dlActs.Remove(key);
            }
            foreach (var a in ringForced.ToList()) activities.Remove(a);
            ringForced.Clear();
            Relayout();
        }

        public void RingHintDemo(string kind, int wait = 1500)
        {
            int gen = ringDemoRun;
            void Ring(Activity a) { a.Host = this; ringForced.Add(a); Add(a); }
            void Later(Action go)
            {
                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(wait) };
                t.Tick += (s, e) => { t.Stop(); if (gen != ringDemoRun) return; hintMute = DateTime.Now.AddMilliseconds(300); go(); };   // Vorschauen kommen nicht in den Verlauf
                t.Start();
            }
            ringForced.RemoveWhere(a => !activities.Contains(a));
            switch (kind)
            {
                case "claude":
                case "wait":
                    var ca = DemoClaude();
                    if (kind == "claude") Later(() => { ca.Done(); Relayout(); ClaudeFinished(ca); });
                    else Later(() => { ca.Waiting("Wartet auf deine Antwort", 14); ClaudeWaits(ca); });
                    break;
                case "timer":
                    var ta = new TimerActivity(TimeSpan.FromMilliseconds(wait), "Timer", Ui.Orange);
                    ta.Completed = () => { hintMute = DateTime.Now.AddMilliseconds(300); TimerDone("Timer", "\uE916", Ui.Orange, null); };
                    Ring(ta);
                    break;
                case "download":
                    var it = new DownloadItem { Name = "Beispiel.zip", Size = 25_480_000 };
                    OnDownloadStarted(it);
                    if (dlActs.TryGetValue(it.Key, out var da)) { ringForced.Add(da); Relayout(); }
                    Later(() => OnDownloadCompleted(it));
                    break;
                case "cal":
                    var ev = new CalEvent { Uid = "demo" + DateTime.Now.Ticks, Title = "Zahnarzt", Location = "Praxis am Markt", Start = DateTime.Now.AddMinutes(5), End = DateTime.Now.AddMinutes(50) };
                    ShowCalendarCountdown(ev);
                    var ce = activities.FirstOrDefault(x => x.Id == "cal-" + ev.Key);
                    if (ce != null) { ce.ExpiresAt = DateTime.Now.AddSeconds(20); ringForced.Add(ce); Relayout(); }
                    Later(() => CalendarAlert(ev, "in 5 Min · " + ev.Start.ToString("HH:mm")));
                    break;
                case "ci":
                case "cifail":
                    var run = GitHubService.DemoRun(4, 5);
                    OnRunChanged(run);
                    var ci = activities.OfType<CiActivity>().FirstOrDefault(x => x.Id == "gh-run-" + run.Id);
                    if (ci != null) { ringForced.Add(ci); Relayout(); }
                    Later(() =>
                    {
                        bool bad = kind == "cifail";
                        run.Status = "completed"; run.Conclusion = bad ? "failure" : "success";
                        OnRunChanged(run);
                        OnGitHubEvent(new GhEvent { Kind = "ci", Key = "ci-" + run.Id, Url = "https://github.com", Tone = bad ? "fail" : "ok", Title = (bad ? "CI rot" : "CI grün") + " · insel", Subtitle = "Tests · main" });
                    });
                    break;
            }
        }
    }
}
