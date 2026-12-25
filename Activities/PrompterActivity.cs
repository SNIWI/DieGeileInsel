using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>
    /// Teleprompter: Text läuft in der breiten Island (520 px) langsam nach oben, direkt unter der Kamera.
    /// Tempo +/−, Pause (Antippen oder Leertaste nach einem Klick), Kürzel startet/hält an.
    /// „Folgt der Stimme“: läuft nur, solange ins Mikrofon gesprochen wird. Bleibt über Vollbild sichtbar.
    /// </summary>
    public sealed partial class PrompterActivity : Activity
    {
        public const string Glyph = "";   // Lesen
        public static readonly Color Tint = Color.FromRgb(255, 214, 10);

        readonly IslandWindow host;
        ScrollViewer scroll;
        TextBlock text, info, playGlyph;
        TextBox keys;
        double offset;
        DateTime last = DateTime.Now, voiceUntil;
        public bool Running { get; private set; }
        VoiceListener voice;

        /// <summary>Text der Test-Route (sonst der aus den Einstellungen).</summary>
        public static string DemoText;

        public PrompterActivity(IslandWindow h)
        {
            host = h;
            Id = "prompter";
            Priority = 3;
        }

        string Source => DemoText ?? host.Settings.PrompterText ?? "";
        double Speed => Math.Clamp(host.Settings.PrompterSpeed, 0.3, 4);

        public override double CompactWidth => 230;
        public override Size ExpandedSize => new Size(520, 196);

        public override FrameworkElement BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Ui.Glyph(Glyph, 14, Ui.Br(Tint)), Ui.Text(Running ? "Teleprompter läuft" : "Teleprompter", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override FrameworkElement BuildMinimal() => Ui.Glyph(Glyph, 14, Ui.Br(Tint));

        public override FrameworkElement BuildExpanded()
        {
            lAn = false;   // im Zelda-Layout läuft der Text zeilenweise (Layout/Teleprompter.cs)
            var root = new Grid { Margin = new Thickness(26, 8, 26, 10) };
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            bool empty = string.IsNullOrWhiteSpace(Source);
            text = new TextBlock
            {
                Text = empty ? "Noch kein Text.\nIn den Einstellungen unter Werkzeuge › Teleprompter einfügen oder eine Textdatei laden." : Source,
                TextWrapping = TextWrapping.Wrap,
                FontSize = Math.Clamp(host.Settings.PrompterSize, 12, 30),
                LineHeight = Math.Clamp(host.Settings.PrompterSize, 12, 30) * 1.45,
                Foreground = empty ? Ui.Dim : Ui.White,
                FontWeight = FontWeights.SemiBold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 40, 0, 120)   // Anfang etwas unterhalb der Kante, Ende läuft ganz hinaus
            };
            scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = text,
                Cursor = Cursors.Hand,
                // oben und unten weich ausblenden
                OpacityMask = new LinearGradientBrush(new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(0, 0, 0, 0), 0), new GradientStop(Colors.Black, 0.22),
                    new GradientStop(Colors.Black, 0.8), new GradientStop(Color.FromArgb(0, 0, 0, 0), 1)
                }, 90)
            };
            scroll.PreviewMouseWheel += (s, e) => { e.Handled = true; offset = Math.Max(0, offset - e.Delta * 0.4); scroll.ScrollToVerticalOffset(offset); };
            scroll.MouseLeftButtonDown += (s, e) => e.Handled = true;
            scroll.MouseLeftButtonUp += (s, e) => { e.Handled = true; Toggle(); CatchKeys(); };
            scroll.Loaded += (s, e) => scroll.ScrollToVerticalOffset(offset);
            root.Children.Add(scroll);

            // Tasten (Leertaste, ↑/↓, Esc) – nur nach einem Klick, die Island klaut sonst nie den Fokus
            keys = new TextBox { Width = 0, Height = 0, Opacity = 0, IsReadOnly = true, IsTabStop = false };
            keys.PreviewKeyDown += OnKey;
            keys.LostKeyboardFocus += (s, e) => host.EndTyping(false);
            root.Children.Add(keys);

            // Leiste: − Tempo +  ·  Pause  ·  Stimme  ·  ×
            var bar = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            info = Ui.Text("", 11.5, Ui.Dim, false);
            info.VerticalAlignment = VerticalAlignment.Center;
            bar.Children.Add(info);
            var btns = Ui.HStack(6,
                Ui.RoundButton("", 12, () => SetSpeed(-0.2), 28),
                PlayButton(),
                Ui.RoundButton("", 12, () => SetSpeed(+0.2), 28),
                Ui.RoundButton("", 12, ToggleVoice, 28, host.Settings.PrompterVoice ? Ui.Br(Tint, 110) : null),
                Ui.RoundButton("", 12, Close, 28));
            btns.HorizontalAlignment = HorizontalAlignment.Right;
            bar.Children.Add(btns);
            Grid.SetRow(bar, 1);
            root.Children.Add(bar);
            UpdateInfo();
            return root;
        }

        Border PlayButton()
        {
            var b = Ui.RoundButton(Running ? "" : "", 13, Toggle, 34);
            playGlyph = b.Child as TextBlock;
            return b;
        }

        void CatchKeys()
        {
            if (keys == null) return;
            host.BeginTyping(keys);
            keys.Focus();
        }

        void OnKey(object s, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Space: Toggle(); break;
                case Key.Up: SetSpeed(+0.2); break;
                case Key.Down: SetSpeed(-0.2); break;
                case Key.Home: offset = 0; scroll?.ScrollToVerticalOffset(0); break;
                case Key.Escape: host.EndTyping(true); break;
                default: return;
            }
            e.Handled = true;
        }

        public void Toggle()
        {
            Running = !Running;
            last = DateTime.Now;
            if (Running && lAn) LayoutVorn();
            else if (Running && scroll != null && offset >= scroll.ScrollableHeight - 1) offset = 0;   // am Ende: von vorn
            if (Running && host.Settings.PrompterVoice) StartVoice();
            if (!Running) StopVoice();
            if (playGlyph != null) playGlyph.Text = Running ? "" : "";
            UpdateInfo();
        }

        void SetSpeed(double d) => SpeedTo(Speed + d);
        void SpeedTo(double v)
        {
            host.Settings.PrompterSpeed = Math.Round(Math.Clamp(v, 0.3, 4), 1);
            host.Settings.Save();
            UpdateInfo();
        }

        void ToggleVoice()
        {
            host.Settings.PrompterVoice = !host.Settings.PrompterVoice;
            host.Settings.Save();
            if (host.Settings.PrompterVoice && Running) StartVoice(); else StopVoice();
            host.Rebuild(this);
        }

        void UpdateInfo()
        {
            if (info == null) return;
            string v = host.Settings.PrompterVoice ? (voice?.Failed == true ? " · kein Mikrofon" : " · folgt der Stimme") : "";
            info.Text = (Running ? "Läuft" : "Pause") + " · Tempo " + Speed.ToString("0.0", Ui.De) + "×" + v;
        }

        public void Close()
        {
            Running = false;
            StopVoice();
            DemoText = null;
            Finished = true;
            host.EndTyping(false);
            host.Collapse();
        }

        void StartVoice()
        {
            if (voice != null) return;
            voice = new VoiceListener();
            voice.Start(() => host.Dispatcher.BeginInvoke(new Action(UpdateInfo)));
        }

        void StopVoice() { voice?.Dispose(); voice = null; }

        public override void Update()
        {
            var now = DateTime.Now;
            double dt = Math.Min(0.25, (now - last).TotalSeconds);
            last = now;
            if (!Running || scroll == null && !lAn) return;
            host.KeepVisible();

            bool go = true;
            if (host.Settings.PrompterVoice && voice != null && !voice.Failed)
            {
                host.Audio.Poll();
                if (host.Audio.MicPeak > 0.04) voiceUntil = now.AddMilliseconds(700);   // kurze Pausen beim Sprechen überbrücken
                go = now < voiceUntil;
            }
            if (!go) return;
            if (lAn) { LayoutTakt(dt); return; }
            // Grundtempo: etwa eine Zeile alle 1,6 s bei 1,0×
            double lineH = text?.LineHeight ?? 24;
            offset += dt * Speed * lineH / 1.6;
            if (offset >= scroll.ScrollableHeight) { offset = scroll.ScrollableHeight; Running = false; StopVoice(); if (playGlyph != null) playGlyph.Text = ""; UpdateInfo(); }
            scroll.ScrollToVerticalOffset(offset);
        }

        public override void OnRemoved() => StopVoice();
    }

    /// <summary>
    /// Hält das Mikrofon offen, damit Windows den Pegel misst (AudioService.MicPeak). Es wird nichts aufgenommen
    /// oder gespeichert – die Daten laufen ins Leere.
    /// </summary>
    public sealed class VoiceListener : IDisposable
    {
        Windows.Media.Audio.AudioGraph graph;
        public bool Failed { get; private set; }

        public async void Start(Action changed)
        {
            try
            {
                var r = await Windows.Media.Audio.AudioGraph.CreateAsync(new Windows.Media.Audio.AudioGraphSettings(Windows.Media.Render.AudioRenderCategory.Speech));
                if (r.Status != Windows.Media.Audio.AudioGraphCreationStatus.Success) { Failed = true; changed(); return; }
                var g = r.Graph;
                var inp = await g.CreateDeviceInputNodeAsync(Windows.Media.Capture.MediaCategory.Speech);
                if (inp.Status != Windows.Media.Audio.AudioDeviceNodeCreationStatus.Success) { g.Dispose(); Failed = true; changed(); return; }
                var outp = g.CreateFrameOutputNode();
                inp.DeviceInputNode.AddOutgoingConnection(outp);
                g.Start();
                graph = g;
            }
            catch (Exception ex) { Program.Log(ex); Failed = true; }
            changed();
        }

        public void Dispose()
        {
            try { graph?.Stop(); graph?.Dispose(); } catch { }
            graph = null;
        }
    }
}
