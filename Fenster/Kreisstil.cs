using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>
    /// Aussehen der Kreise neben der Island: Jeder Kreis kann ein eigenes Zelda-Layout oder eigene Farben haben, unabhängig vom Layout der Island.
    /// Regeln: Services/Kreisstile.cs, Zeichnung: Effekte/Kreisfarben.cs, Einstellungen: Fenster/SetupKreisstil.cs.
    /// </summary>
    public partial class IslandWindow
    {
        readonly Dictionary<string, RingWear> wears = new Dictionary<string, RingWear>();

        /// <summary>Welcher Eintrag aus „Einzelne Kreise“ gilt; null = nur „Alle Kreise“.</summary>
        static string RingLookKey(Activity a) => a is RingOverflowActivity ? null : a is RingDemoActivity demo ? demo.Kind : LiveKey(a);

        internal RingWear WearOf(Activity a) =>
            a == null || IntroRunning ? RingWear.Plain : gameDemo != null ? IsleWear : WearFor(RingStyles.For(Settings, RingLookKey(a)));   // die Vorführung zeigt ihren Stil überall

        RingWear IsleWear => !LayoutOn ? RingWear.Plain : Worn("isle|" + layoutLook.Key, key => new RingWear(key) { Game = layoutLook });

        /// <summary>Einstellung auflösen. Gleiches Aussehen ergibt dasselbe Objekt, deshalb darf jede Sekunde gefragt werden.</summary>
        internal RingWear WearFor(RingLook l)
        {
            switch (RingStyles.ModeOf(l))
            {
                case RingStyles.Isle: return IsleWear;
                case RingStyles.Game:
                    return Worn($"game|{l.Style}|{l.World}|{l.Dark}|{l.InkA}|{l.InkB}|{l.Symbol}", key => new RingWear(key)
                    {
                        Game = new GameLook(GameStyles.Find(l.Style), l.Dark, GameWorlds.Find(l.Style, l.World) ?? GameWorlds.Of(l.Style).FirstOrDefault(), l.InkA, l.InkB),
                        Symbol = OneColor(l.Symbol)
                    });
                default:
                    if (l.Ground == "" && l.Rim == "" && l.Symbol == "") return RingWear.Plain;
                    Color[] ground = RingPaint(l.Ground), rim = RingPaint(l.Rim);
                    return Worn($"own|{string.Concat(ground ?? new Color[0])}|{string.Concat(rim ?? new Color[0])}|{l.Symbol}|{RingDress.Notch}", key => RingWear.Of(key, ground, rim, OneColor(l.Symbol)));
            }
        }

        RingWear Worn(string key, Func<string, RingWear> make)
        {
            if (wears.TryGetValue(key, out var w)) return w;
            if (wears.Count > 60) wears.Clear();   // beim Aussuchen in den Einstellungen sammeln sich viele
            return wears[key] = make(key);
        }

        static Color? OneColor(string hex) => !string.IsNullOrEmpty(hex) && CatStyle.TryColor(hex, out var c) ? c : (Color?)null;

        /// <summary>„#RRGGBB“ oder Farbverlauf (auch eigene); null = nichts ausgesucht oder der Verlauf ist gelöscht.</summary>
        internal Color[] RingPaint(string paint) => string.IsNullOrEmpty(paint) ? null : paint[0] == '#' ? (OneColor(paint) is { } c ? new[] { c } : null) : Schemes.Colors(Settings, paint);

        /// <summary>Alle Kreise prüfen; neu gebaut wird nur, wessen Aussehen sich geändert hat.</summary>
        void DressRings() { RingDress.Notch = NotchOn; foreach (var f in GameFaces) f.Rewear(); }

        /// <summary>Trägt die Island oder ein Kreis ein Zelda-Layout?</summary>
        bool GameAny => LayoutOn || GameFaces.Any(f => f.Game != null);

        // ---------------- Beispiele ----------------
        /// <summary>Farben der Beispiel-Kreise, wie sie im Alltag sind.</summary>
        static Color RingTint(string kind) => kind switch
        {
            "call" => Ui.Green, "claude" => ClaudeActivity.DoneColor(), "music" => Ui.Pink, "memo" => Ui.Red, "timer" => Ui.Orange, "stopwatch" => Ui.Orange,
            "focus" => FocusActivity.Tint, "github" => Color.FromRgb(0xD2, 0x99, 0x22), "countdown" => Countdowns.Tint, _ => Ui.Blue
        };

        internal static Activity RingExample(string kind)
        {
            var k = LiveKinds.FirstOrDefault(x => x.Key == kind);
            return new RingDemoActivity(k.Name ?? "Beispiel", k.Glyph ?? "\uE896", RingTint(kind), 25) { Kind = kind };
        }

        /// <summary>Beispiel für die Einstellungen: ein Kreis dieser Art in diesem Aussehen, gezeichnet wie der echte.</summary>
        internal FrameworkElement RingSample(string kind, RingLook look)
        {
            const double size = RingFace.Size;
            var wear = WearFor(look);
            if (wear.Game != null)
            {
                var view = new LayoutRingView();
                view.Wear(wear.Game);
                var d = LayoutRing(RingExample(kind), null);
                if (kind is "timer" or "focus" or "github" or "countdown") d.Wert = 0.68;
                d.Symbol = wear.Symbol;
                view.Data(d);
                return new Grid { Width = size, Height = size, IsHitTestVisible = false, Children = { view.Stage } };
            }
            var content = new Grid();
            var frame = new Grid { Children = { content } };
            var dress = new RingDress(content, () => new CornerRadius(size / 2));
            dress.Change(wear);
            var m = RingExample(kind).BuildMinimal();
            m.HorizontalAlignment = HorizontalAlignment.Center;
            m.VerticalAlignment = VerticalAlignment.Center;
            content.Children.Add(m);
            dress.Paint(false, false, false, m, false);
            return new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size / 2), Background = Brushes.Black, Child = frame, IsHitTestVisible = false };
        }

        /// <summary>
        /// Test (gilt bis zum Neustart): ringlook[&amp;kind=claude|timer|…, ohne = alle Kreise]&amp;mode=isle|normal|game|like (like = wie alle) · &amp;style=wild&amp;world=hebra&amp;dark=1&amp;a=FF2D95&amp;b=7A5CFF
        /// · &amp;ground=, &amp;rim=, &amp;symbol= (Farbe ohne # oder Verlauf wie gemini; leer = nichts) · &amp;clear=1 alles zurück · &amp;open=1 öffnet die Einstellungsseite
        /// </summary>
        bool RingLookTest(string evt, NameValueCollection q)
        {
            if (evt != "ringlook") return false;
            if (q["clear"] == "1") { Settings.RingLook = new RingLook(); Settings.RingLooks.Clear(); }
            var kind = q["kind"];
            if (q["mode"] == "like") Settings.RingLooks.Remove(kind ?? "");
            else
            {
                var l = string.IsNullOrEmpty(kind) ? Settings.RingLook : Settings.RingLooks.TryGetValue(kind, out var had) ? had : Settings.RingLooks[kind] = new RingLook();
                string Paint(string v) => v.Length == 6 && v.All(Uri.IsHexDigit) ? "#" + v : v;
                if (q["mode"] != null) RingStyles.SetMode(Settings, l, q["mode"]);
                if (q["style"] != null) { l.Style = q["style"]; l.Mode = RingStyles.Game; l.World = ""; }
                if (q["world"] != null) l.World = q["world"];
                if (q["dark"] != null) l.Dark = q["dark"] == "1";
                if (q["a"] != null) l.InkA = Paint(q["a"]);
                if (q["b"] != null) l.InkB = Paint(q["b"]);
                if (q["ground"] != null) l.Ground = Paint(q["ground"]);
                if (q["rim"] != null) l.Rim = Paint(q["rim"]);
                if (q["symbol"] != null) l.Symbol = Paint(q["symbol"]);
            }
            ApplyGame();
            if (q["open"] == "1") { OpenSetup("rings"); setupWin?.ShowRingLooks(q["one"]); }
            return true;
        }
    }
}
