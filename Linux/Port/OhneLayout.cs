using System;
using Avalonia;
using Avalonia.Controls;

namespace DynamicIsland
{
    /// <summary>
    /// Was es nur unter Windows gibt: die Notch am Bildschirmrand und die Zelda-Layouts. Der gemeinsame Code fragt an vielen Stellen danach,
    /// hier lautet die Antwort immer „nein“. So bleibt der Rest nah an der Windows-Version.
    /// </summary>
    public sealed partial class IslandWindow
    {
        // ---- Notch ----
        internal static bool NotchOn => false;
        internal static bool CornerOn => false;
        const string NotchCornerSide = "center";
        const double NotchPagePad = 0;

        /// <summary>Sichtbare Island (die Pille) auf dem Bildschirm; leer, wenn versteckt.</summary>
        public Rect IslandScreenRect()
        {
            if (pill == null || !pill.IsEffectivelyVisible || pill.Bounds.Width < 1 || pill.TransformToVisual(this) is not { } m) return default;
            return new Rect(pill.Bounds.Size).TransformToAABB(m).Translate(new Vector(Left, Top));
        }

        public bool FullscreenNow => fsHidden || Native.IsForegroundFullscreen(hwnd);
        /// <summary>Restzeiten des Akkus (Linux: /sys/class/power_supply).</summary>
        public readonly PowerInfo Power = new PowerInfo();

        // ---- Layouts ----
        const double HintRight = 0;
        internal static bool LayoutOn => false;
        const double LayoutOver = 0;
        internal void LayoutNeu() { }
        static string LayoutTime(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{(int)t.TotalMinutes}:{t.Seconds:00}";

        /// <summary>Kleine Ansicht einer Aktivität als Daten: eigene, sonst aus ihren Texten. Für das Ausfalten beim Drüberfahren.</summary>
        HinweisDaten LayoutHint(Activity a)
        {
            HinweisDaten h = null;
            try { h = a.Kurz(); } catch (Exception ex) { Program.Log(ex); }
            if (h != null) return h;
            if (a is SpotlightActivity s) return new HinweisDaten { Wer = s.TitleText, Text = s.SubText, Farbe = s.TitleColor ?? s.Tint };
            if (a is GenericActivity g)
            {
                string titel = Ui.OneLine(g.Title), links = Ui.OneLine(g.LeftText), unter = Ui.OneLine(g.Subtitle), rechts = Ui.OneLine(g.RightText);
                return new HinweisDaten { Wer = g.Banner ? titel ?? links ?? "" : links ?? titel ?? "", Text = g.Banner ? unter ?? rechts ?? "" : !string.IsNullOrEmpty(rechts) ? rechts : unter ?? "", Farbe = g.Accent, Wert = g.Progress };
            }
            string kind = RingLookKey(a), own = PageKeyOf(a) is string page ? PageTitle(page) : null;
            foreach (var k in LiveKinds) if (own == null && k.Item1 == kind) own = k.Item2;
            return new HinweisDaten { Wer = own ?? "", Z = kind switch { "call" => "anruf", "claude" => "claude", "music" => "musik", "memo" => "mikro", "timer" or "stopwatch" => "uhr", "focus" => "mond", "github" => "zweig", "countdown" => "sanduhr", _ => "glocke" } };
        }
    }
}
