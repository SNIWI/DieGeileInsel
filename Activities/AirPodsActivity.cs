using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>
    /// AirPods in der Island: Akku links / rechts / Case als Ringe (wie die Karte am iPhone),
    /// Ohrstatus, Geräuschkontrolle und Bedienung am Stiel. Das Case neben dem PC zu öffnen zeigt eine kleine Karte mit „Verbinden“.
    /// </summary>
    public sealed partial class AirPodsActivity : Activity
    {
        const string Glyph = ""; // Kopfhörer
        readonly IslandWindow host;
        string shownKey = "";

        public AirPodsActivity(IslandWindow h)
        {
            host = h;
            Id = "airpods";
            Priority = 2;
        }

        AirPodsStatus St => host.AirPods?.Current;

        /// <summary>Hat sich etwas Sichtbares geändert (Akku, Laden, Ohr)? Nur dann neu aufbauen.</summary>
        public bool Changed()
        {
            var k = Key();
            if (k == shownKey) return false;
            return true;
        }

        string Key()
        {
            var st = St;
            var aap = host.AirPods?.Aap;
            string a = aap == null ? "" : $"|{aap.State}|{aap.ListeningMode}|{aap.Conversation}|{aap.Value(AapLink.PressId)}|{aap.Value(AapLink.HoldId)}|{aap.Value(AapLink.CycleId)}|{aap.Value(AapLink.OneBudId)}|{aap.Value(AapLink.PersonalId)}|{Here}";
            if (st == null) return "none|" + host.AirPods?.EndpointName + a;
            return $"{st.Model}|{P(st.Left)}|{P(st.Right)}|{st.CaseBattery}{st.CaseCharging}|{host.AirPods?.EndpointName}{a}";
        }

        static string P(PodInfo p) => $"{p.Battery}{(p.Charging ? "c" : "")}{(p.InEar ? "e" : "")}";

        public override double CompactWidth => 250;
        public override Size ExpandedSize => new Size(420, 224);   // genau der Platz unter den Seitensymbolen

        public override FrameworkElement BuildCompact()
        {
            shownKey = Key();
            var st = St;
            string right = st == null ? "–"
                : st.IsHeadphones ? Pct(st.Left.Battery ?? st.Right.Battery)
                : $"L {Pct(st.Left.Battery)} · R {Pct(st.Right.Battery)}";
            var name = Ui.Text(st?.Model ?? "AirPods", 13, Ui.White);
            name.MaxWidth = 110;
            return Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.White), name), null,
                Ui.Text(right, 12.5, Ui.Dim, true, true), new Thickness(13, 0, 15, 0));
        }

        public override FrameworkElement BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.White);

        /// <summary>Karte beim Öffnen des Case (wie am iPhone): kleiner, mit „Verbinden“, solange die AirPods woanders hängen.</summary>
        public bool Card;
        /// <summary>Offener Reiter: Übersicht oder Bedienung.</summary>
        public bool Controls;
        bool connecting;
        string cardNote;

        bool Live => host.Settings.AirPodsEnabled && host.AirPods?.Aap.Connected == true;
        /// <summary>Vorschau: so tun, als wären sie noch am Handy.</summary>
        public bool Away;
        bool Here => !Away && host.AirPodsConnected;

        public override FrameworkElement BuildExpanded()
        {
            shownKey = Key();
            return Card ? BuildCard() : BuildPage();
        }

        // ---------------- Karte beim Öffnen des Case ----------------
        FrameworkElement BuildCard()
        {
            var st = St;
            var root = new Grid { Margin = new Thickness(20, 8, 20, 12) };
            foreach (var h in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto }) root.RowDefinitions.Add(new RowDefinition { Height = h });
            var title = Ui.Text(st?.Model ?? "AirPods", 16.5, Ui.White);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            var sub = Ui.Text(connecting ? "Verbinde …" : cardNote ?? (Here ? "Mit diesem PC verbunden" : "Nicht mit diesem PC verbunden"), 12, Ui.Dim, false);
            sub.HorizontalAlignment = HorizontalAlignment.Center;
            var x = Ui.RoundButton("\uE711", 11, Dismiss, 32, Ui.Faint);
            x.ToolTip = "Schließen";
            x.HorizontalAlignment = HorizontalAlignment.Right;
            var head = new Grid { MinHeight = 36 };
            var texts = Ui.VStack(1, title, sub);
            texts.VerticalAlignment = VerticalAlignment.Center;
            head.Children.Add(texts);
            head.Children.Add(x);
            root.Children.Add(head);
            var rings = Rings(st, true, Here ? 84 : 64);
            rings.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(rings, 1);
            root.Children.Add(rings);
            if (!Here)
            {
                var row = new UniformGrid { Columns = 2, Margin = new Thickness(-4, 0, -4, 0) };
                Grid.SetRow(row, 2);
                row.Children.Add(Wide(connecting ? "Einen Moment …" : "Verbinden", true, Connect));
                row.Children.Add(Wide("Nicht jetzt", false, Dismiss));
                root.Children.Add(row);
            }
            return root;
        }

        void Dismiss() { Finished = true; host.Collapse(); }

        static FrameworkElement Wide(string label, bool main, Action click)
        {
            var t = Ui.Text(label, 13.5, main ? Ui.OnAccent : Ui.White);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            var b = new Border { Height = 38, CornerRadius = new CornerRadius(19), Margin = new Thickness(4, 0, 4, 0), Background = main ? (Brush)Ui.AccentBrush : Ui.GlassFill, Cursor = System.Windows.Input.Cursors.Hand, Child = t };
            Ui.Pressable(b, 0.95);
            b.MouseLeftButtonDown += (o, e) => e.Handled = true;
            b.MouseLeftButtonUp += (o, e) => { e.Handled = true; click(); };
            return b;
        }

        /// <summary>Verbinden, warten und das Ergebnis zeigen.</summary>
        async void Connect()
        {
            if (connecting) return;
            connecting = true; cardNote = null;
            ExpiresAt = DateTime.Now.AddSeconds(20);
            host.Rebuild(this);
            await BluetoothAudioConnect.ConnectAsync(host.Settings.AirPodsNameFilter);
            for (int i = 0; i < 24 && !Here; i++) await System.Threading.Tasks.Task.Delay(500);
            connecting = false;
            if (!Here)
            {
                cardNote = "Hat nicht geklappt. Liegen sie am iPhone im Ohr?";
                ExpiresAt = DateTime.Now.AddSeconds(8);
                if (!Finished) host.Rebuild(this);
                return;
            }
            Finished = true;
            bool ton = host.AirPods != null && await host.AirPods.EnsureOutputAsync();
            host.AirPodsHint("Verbunden", ton ? "Ton auf den AirPods" : null, Ui.Green);
        }

        // ---------------- Seite ----------------
        FrameworkElement BuildPage()
        {
            var st = St;
            var eng = host.AirPods;
            var aap = eng?.Aap;
            var s = host.Settings;
            var can = aap?.Model != null ? aap.Can : PodModels.Of(st?.Model);
            var root = new StackPanel { Margin = new Thickness(20, 8, 20, 10) };

            var title = Ui.Text(st?.Model ?? "AirPods", 16.5, Ui.White);
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            var sub = Ui.Text(StateText(st, eng), 12, Ui.Dim, false);
            sub.TextTrimming = TextTrimming.CharacterEllipsis;
            var texts = Ui.VStack(1, title, sub);
            texts.VerticalAlignment = VerticalAlignment.Center;
            var more = Ui.RoundButton("\uE712", 13, () => host.AirPodsMenu(TonHierher), 30, Ui.Faint);
            more.ToolTip = "Mehr";
            var tabs = Segments(30, 11.5, ("Übersicht", !Controls, () => Controls = false), ("Bedienung", Controls, () => Controls = true));
            tabs.Width = 176;
            var right = Ui.HStack(8, tabs, more);
            right.VerticalAlignment = VerticalAlignment.Center;
            var head = new Grid { MinHeight = 34 };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(right, 1);
            head.Children.Add(texts);
            head.Children.Add(right);
            root.Children.Add(head);

            if (Controls) { root.Children.Add(BuildControls(aap, can)); return root; }

            if (st == null)
            {
                bool off = eng == null || !eng.Running;
                var hint = Ui.Text(off ? "Die AirPods-Funktionen sind aus." : "Öffne das Case neben dem PC, dann erscheint hier der Akku.", 13, Ui.Dim, false);
                hint.TextWrapping = TextWrapping.Wrap; hint.TextTrimming = TextTrimming.None; hint.TextAlignment = TextAlignment.Center;
                hint.HorizontalAlignment = HorizontalAlignment.Center; hint.VerticalAlignment = VerticalAlignment.Center;
                root.Children.Add(new Border { Height = 84, Child = hint });
                var one = new UniformGrid { Columns = off ? 1 : 2, Margin = new Thickness(-4, 8, -4, 0) };
                if (off) one.Children.Add(Wide("Einschalten", true, () => Uebernimm(() => s.AirPodsEnabled = true)));
                else { one.Children.Add(Wide("Verbinden", true, () => { Card = true; Connect(); host.Relayout(); })); one.Children.Add(Wide("Andere Geräte", false, () => host.ShowBluetooth(true))); }
                root.Children.Add(one);
                return root;
            }

            // größere Schrift braucht Höhe, dann werden die Ringe etwas kleiner
            var rings = Rings(st, st.CaseBattery != null, Math.Max(40, Math.Min(54, 116 - 53 * Ui.TextBoost)));
            rings.Margin = new Thickness(0, 6, 0, 0);
            root.Children.Add(rings);

            bool live = Live;
            var modes = PodModels.Modes(can);
            if (live && modes.Count > 0)
            {
                var seg = Segments(32, 12.5, modes.Select(m => (m.Label, aap.ListeningMode == m.Mode, (Action)(() => _ = aap.SetListeningModeAsync(m.Mode)))).ToArray());
                seg.Margin = new Thickness(0, 8, 0, 0);
                root.Children.Add(seg);
            }

            var chips = new UniformGrid { Rows = 1, Margin = new Thickness(-4, 8, -4, 0) };
            if (live && aap.Full && (can & (PodCan.Talk | PodCan.Personal)) != 0)
            {
                if (can.HasFlag(PodCan.Talk)) chips.Children.Add(Chip("\uE8F2", "Konversation", aap.Conversation == true, () => _ = aap.SetConversationAsync(aap.Conversation != true)));
                if (can.HasFlag(PodCan.Personal)) chips.Children.Add(Chip("\uE767", "Lautstärke anpassen", aap.IsOn(AapLink.PersonalId) == true, () => _ = aap.SetOnAsync(AapLink.PersonalId, aap.IsOn(AapLink.PersonalId) != true)));
            }
            else
            {
                if (aap?.State == AapLink.LinkState.Busy) chips.Children.Add(Chip("\uE8AB", "Insel übernimmt", false, () => aap.SetTakeOver(true)));
                chips.Children.Add(Chip("\uE767", "Ton hierher", false, TonHierher));
                if (aap?.Shared == true) chips.Children.Add(Chip("\uE8A7", "wair-pods öffnen", false, () => WairPods.Show()));
                else chips.Children.Add(Chip("\uE702", "Andere Geräte", false, () => host.ShowBluetooth(true)));
            }
            root.Children.Add(chips);
            return root;
        }

        /// <summary>Bedienung am Stiel. Geht nur über den eigenen Kanal – sonst steht hier, wer gerade steuert.</summary>
        FrameworkElement BuildControls(AapLink aap, PodCan can)
        {
            var root = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            if (aap?.Full != true || !Live)
            {
                bool shared = aap?.Shared == true, busy = aap?.State == AapLink.LinkState.Busy;
                var t = Ui.Text(shared || busy
                        ? "Die Bedienung stellt gerade wair-pods ein – das kann immer nur ein Programm. Übernimmt die Insel, sind Mikrofon-Modi und Mixer von wair-pods so lange aus."
                        : !WairPods.Installed ? "Dafür braucht Windows den Dienst der freien App wair-pods."
                        : "Verbinde deine AirPods mit dem PC, dann kannst du hier die Bedienung einstellen.", 13, Ui.Dim, false);
                t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; t.TextAlignment = TextAlignment.Center;
                t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center;
                root.Children.Add(new Border { Height = 100, Padding = new Thickness(14, 0, 14, 0), Child = t });
                var row = new UniformGrid { Rows = 1, Margin = new Thickness(-4, 4, -4, 0) };
                if (shared || busy)
                {
                    row.Children.Add(Wide("Insel übernimmt", true, () => aap.SetTakeOver(true)));
                    row.Children.Add(Wide("wair-pods öffnen", false, () => WairPods.Show()));
                }
                else if (!WairPods.Installed) row.Children.Add(Wide("Einrichten", true, () => host.OpenSetup("airpods")));
                if (row.Children.Count > 0) root.Children.Add(row);
                return root;
            }
            if (can.HasFlag(PodCan.Press)) root.Children.Add(Row("Doppelt drücken", Steps(aap, AapLink.PressId, "Normal", "Langsam", "Sehr langsam")));
            if (can.HasFlag(PodCan.Hold)) root.Children.Add(Row("Gedrückt halten", Steps(aap, AapLink.HoldId, "Normal", "Kurz", "Sehr kurz")));
            if (can.HasFlag(PodCan.Hold) && can.HasFlag(PodCan.Modes))
            {
                int now = aap.Value(AapLink.CycleId) ?? 0;
                root.Children.Add(Row("Halten wechselt", Segments(30, 11.5, PodModels.Modes(can).Select(m =>
                    (m.Label, (now & PodMode.Bit(m.Mode)) != 0, (Action)(() =>
                    {
                        int next = PodModels.ToggleCycle(now, PodMode.Bit(m.Mode));
                        if (next != now) _ = aap.SetValueAsync(AapLink.CycleId, (byte)next);
                    }))).ToArray())));
            }
            if (can.HasFlag(PodCan.OneBud)) root.Children.Add(Row("ANC auch mit einem AirPod", new AppleSwitch(aap.IsOn(AapLink.OneBudId) == true, v => _ = aap.SetOnAsync(AapLink.OneBudId, v)) { HorizontalAlignment = HorizontalAlignment.Right }));
            if (root.Children.Count == 0) root.Children.Add(Ui.EmptyState("\uE7F6", "Dieses Modell hat hier nichts einzustellen"));
            return root;
        }

        FrameworkElement Steps(AapLink aap, byte id, params string[] names) =>
            Segments(30, 11.5, names.Select((n, i) => (n, aap.Value(id) == i, (Action)(() => _ = aap.SetValueAsync(id, (byte)i)))).ToArray());

        static FrameworkElement Row(string label, FrameworkElement control)
        {
            var g = new Grid { Height = 38 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var t = Ui.Text(label, 13, Ui.White, false);
            t.VerticalAlignment = VerticalAlignment.Center;
            if (control is Border && !(control is AppleSwitch)) control.Width = 240;
            control.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(control, 1);
            g.Children.Add(t);
            g.Children.Add(control);
            return g;
        }

        // ---------------- Akku-Ringe ----------------
        static FrameworkElement Rings(AirPodsStatus st, bool withCase, double size)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            void Add(string label, string art, int? pct, bool charging)
            {
                var color = !charging && pct <= 20 ? Ui.Red : Ui.Green;
                var ring = new TimerRing(size, size > 70 ? 5 : 4, color);
                ring.Set((pct ?? 0) / 100.0, false);
                ring.Children.Add(new Viewbox { Width = size, Height = size, Child = PodArt(art) });
                var text = Ui.HStack(3, Ui.Text(label + " " + Pct(pct), 12, Ui.White));
                if (charging) text.Children.Add(Ui.Glyph("\uE945", 10, Ui.Br(Ui.Green)));
                text.HorizontalAlignment = HorizontalAlignment.Center;
                text.Margin = new Thickness(0, 3, 0, 0);
                var one = new StackPanel { Width = size + 26, Margin = new Thickness(4, 0, 4, 0) };
                one.Children.Add(ring);
                one.Children.Add(text);
                row.Children.Add(one);
            }
            if (st?.IsHeadphones == true) Add("Akku", "max", st.Left.Battery ?? st.Right.Battery, st.Left.Charging || st.Right.Charging);
            else
            {
                Add("L", "left", st?.Left.Battery, st?.Left.Charging == true);
                Add("R", "right", st?.Right.Battery, st?.Right.Charging == true);
                if (withCase) Add("Case", "case", st?.CaseBattery, st?.CaseCharging == true);
            }
            return row;
        }

        static readonly Geometry BudShape = Geometry.Parse("M-9,-11C-14,-9 -14,1 -7,4C-5.5,4.6 -4,4.4 -3.2,3.8L-3.2,14C-3.2,15.5 -2.2,16.5 -0.7,16.5C1,16.5 2,15.5 2,14L2,-6C2,-10.5 -3,-13.5 -9,-11z");

        /// <summary>Eigene, schlichte Zeichnung: Ohrhörer, Ladecase oder Kopfhörer.</summary>
        static FrameworkElement PodArt(string what)
        {
            var white = Ui.Br(Color.FromRgb(0xF2, 0xF2, 0xF4));
            var gray = Ui.Br(Color.FromRgb(0x9A, 0x9A, 0xA0));
            if (what == "max") { var g = Ui.Glyph("\uE7F6", 24, white); g.HorizontalAlignment = HorizontalAlignment.Center; g.VerticalAlignment = VerticalAlignment.Center; return g; }
            var d = new DrawingGroup();
            using (var dc = d.Open())
            {
                dc.DrawRectangle(Brushes.Transparent, null, new Rect(-29, -29, 58, 58));
                if (what == "case")
                {
                    dc.DrawRoundedRectangle(white, null, new Rect(-14, -10, 28, 21), 8, 8);
                    dc.DrawLine(new Pen(Ui.Br(Color.FromRgb(0xC3, 0xC3, 0xC8)), 1), new Point(-14, -3), new Point(14, -3));
                    dc.DrawEllipse(Ui.Br(Ui.Green), null, new Point(0, 2), 1.3, 1.3);
                }
                else
                {
                    dc.PushTransform(new MatrixTransform(what == "left" ? 1 : -1, 0, 0, 1, what == "left" ? 5 : -5, -1));
                    dc.DrawGeometry(white, null, BudShape);
                    dc.DrawEllipse(gray, null, new Point(-9, -4), 2, 3.4);
                    dc.Pop();
                }
            }
            d.Freeze();
            return new Image { Width = 58, Height = 58, Stretch = Stretch.None, Source = new DrawingImage(d) };
        }

        /// <summary>Segment-Schalter wie in iOS. Mehrere Felder dürfen gleichzeitig an sein („Halten wechselt“).</summary>
        Border Segments(double height, double size, params (string Label, bool On, Action Pick)[] items)
        {
            var g = new Grid();
            for (int i = 0; i < items.Length; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var it = items[i];
                var cell = Segment(it.Label, it.On, it.Pick, (height - 6) / 2, size);
                Grid.SetColumn(cell, i);
                g.Children.Add(cell);
            }
            return new Border { Height = height, CornerRadius = new CornerRadius(height / 2), Background = Ui.Br(Colors.White, 20), Padding = new Thickness(3), Child = g };
        }

        FrameworkElement Segment(string label, bool on, Action pick, double radius, double size)
        {
            var b = new Border
            {
                CornerRadius = new CornerRadius(radius),
                Background = on ? Ui.Br(Colors.White, 64) : Brushes.Transparent,
                Cursor = System.Windows.Input.Cursors.Hand,
                Child = new TextBlock
                {
                    Text = label,
                    FontFamily = Ui.TextFont,
                    FontSize = size,
                    FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = on ? Ui.White : Ui.Dim,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            b.MouseEnter += (o, e) => { if (!on) b.Background = Ui.Br(Colors.White, 20); };
            b.MouseLeave += (o, e) => { if (!on) b.Background = Brushes.Transparent; };
            Ui.Pressable(b, 0.95);
            b.MouseLeftButtonDown += (o, e) => e.Handled = true;
            b.MouseLeftButtonUp += (o, e) => { e.Handled = true; pick(); host.Rebuild(this); };
            return b;
        }

        /// <summary>Schalter-Kapsel (an = Akzentfarbe, wie im Kontrollzentrum). Speichert sofort.</summary>
        FrameworkElement Chip(string glyph, string label, bool on, Action change)
        {
            var scale = new ScaleTransform(1, 1);
            var b = new Border
            {
                Height = 32,
                CornerRadius = new CornerRadius(16),
                Margin = new Thickness(4, 0, 4, 0),
                Padding = new Thickness(11, 0, 9, 0),
                Background = on ? (Brush)Ui.AccentBrush : Ui.GlassFill,
                BorderBrush = on ? null : Ui.GlassRim,
                BorderThickness = new Thickness(on ? 0 : 0.8),
                Cursor = System.Windows.Input.Cursors.Hand,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = scale
            };
            var text = Ui.Text(label, 12.5, on ? Ui.OnAccent : Ui.White, true);
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            text.Margin = new Thickness(7, 0, 0, 0);
            var row = new Grid { VerticalAlignment = VerticalAlignment.Center };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(text, 1);
            row.Children.Add(Ui.Glyph(glyph, 12.5, on ? Ui.OnAccent : Ui.White));
            row.Children.Add(text);
            b.Child = row;
            b.MouseEnter += (o, e) => b.Opacity = 0.85;
            b.MouseLeave += (o, e) => { b.Opacity = 1; Ui.Press(scale, 1, 250, new SpringEase()); };
            b.MouseLeftButtonDown += (o, e) => { e.Handled = true; Ui.Press(scale, 0.94, 90, new System.Windows.Media.Animation.CubicEase()); };
            b.MouseLeftButtonUp += (o, e) =>
            {
                e.Handled = true;
                Ui.Press(scale, 1, 300, new SpringEase());
                Uebernimm(change);
            };
            return b;
        }

        /// <summary>Ton auf die AirPods holen und das Ergebnis kurz melden.</summary>
        async void TonHierher()
        {
            var eng = host.AirPods;
            bool ok = eng != null && await eng.EnsureOutputAsync();
            host.Alert("airpods-out", 2.5, g =>
            {
                g.Glyph = Glyph;
                g.Accent = ok ? Ui.WhiteC : Ui.Orange;
                g.LeftText = ok ? "Ton auf den AirPods" : "AirPods nicht verbunden";
                g.RightText = null;
                g.CompactW = 280;
            });
        }

        /// <summary>Schalter umlegen, sofort speichern und anwenden.</summary>
        void Uebernimm(Action change) { change(); host.Settings.Save(); host.ApplySettings(); host.LayoutNeu(); }

        static string Pct(int? v) => v.HasValue ? v.Value + " %" : "–";

        static string StateText(AirPodsStatus st, AirPodsEngine eng)
        {
            string output = eng?.EndpointName != null ? "Ton: verbunden" : "Ton: nicht verbunden";
            if (st == null) return eng != null && eng.Running ? "Nicht in Reichweite · " + output : "Aus";
            string ear = st.InEarCount == 2 ? "Beide im Ohr"
                : st.InEarCount == 1 ? "Einer im Ohr"
                : st.AnyPodInCase ? (st.LidOpen ? "Im Case · Deckel offen" : "Im Case")
                : "Nicht im Ohr";
            return ear + " · " + output;
        }

    }

    /// <summary>Zeigt die empfangenen AirPods-Pakete – hilfreich, falls etwas nicht erkannt wird.</summary>
    public sealed class AirPodsDebugWindow : Window
    {
        readonly TextBox box;
        readonly AirPodsEngine engine;

        public AirPodsDebugWindow(AirPodsEngine e)
        {
            engine = e;
            Title = "AirPods – Debug-Log";
            Width = 900;
            Height = 480;
            Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E));
            box = new TextBox
            {
                IsReadOnly = true,
                FontFamily = new FontFamily("Cascadia Mono, Consolas"),
                FontSize = 12,
                TextWrapping = TextWrapping.NoWrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E)),
                Foreground = new SolidColorBrush(Color.FromRgb(0xDD, 0xDD, 0xDD)),
                BorderThickness = new Thickness(0),
                Padding = new Thickness(8)
            };
            Content = box;
            if (e != null)
            {
                foreach (var line in e.History) box.AppendText(line + "\n");
                e.Log += Append;
                Closed += (s, a) => e.Log -= Append;
            }
            else box.Text = "AirPods-Funktionen sind ausgeschaltet.";
            box.ScrollToEnd();
        }

        void Append(string line)
        {
            box.AppendText(line + "\n");
            if (box.LineCount > 1000) box.Text = box.Text.Substring(box.Text.Length / 2);
            box.ScrollToEnd();
        }
    }
}
