using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;

namespace DynamicIsland
{
    /// <summary>
    /// Tastenkürzel als Text: gespeichert wird „Ctrl+Alt+Space“ (Namen der WPF-Tasten), angezeigt „Strg + Alt + Leertaste“.
    /// Leerer Text = Kürzel aus.
    /// </summary>
    public static class HotkeyText
    {
        public const uint ModAlt = 0x1, ModCtrl = 0x2, ModShift = 0x4, ModWin = 0x8;

        /// <summary>Text → Windows-Modifizierer und virtueller Tastencode (für RegisterHotKey).</summary>
        public static bool TryParse(string combo, out uint mods, out uint vk)
        {
            mods = 0; vk = 0;
            if (string.IsNullOrWhiteSpace(combo)) return false;
            Key key = Key.None;
            foreach (var raw in combo.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                switch (raw.ToLowerInvariant())
                {
                    case "ctrl": mods |= ModCtrl; break;
                    case "alt": mods |= ModAlt; break;
                    case "shift": mods |= ModShift; break;
                    case "win": mods |= ModWin; break;
                    default:
                        if (!Enum.TryParse(raw, true, out key)) return false;
                        break;
                }
            }
            if (key == Key.None) return false;
            vk = (uint)KeyInterop.VirtualKeyFromKey(key);
            return vk != 0;
        }

        /// <summary>Aus einem Tastendruck einen Kürzel-Text machen. null = (noch) kein gültiges Kürzel
        /// (nur Modifizierer gedrückt, oder eine normale Taste ohne Strg/Alt/Win).</summary>
        public static string FromKeys(ModifierKeys mods, Key key)
        {
            if (IsModifier(key) || key == Key.None) return null;
            bool win = Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin) || mods.HasFlag(ModifierKeys.Windows);
            bool fKey = key >= Key.F1 && key <= Key.F24;
            // ohne Strg, Alt oder Win nur Funktionstasten – sonst würde z. B. „A“ allein überall abgefangen
            if (!fKey && !mods.HasFlag(ModifierKeys.Control) && !mods.HasFlag(ModifierKeys.Alt) && !win) return null;
            var parts = new List<string>();
            if (mods.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
            if (mods.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
            if (mods.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
            if (win) parts.Add("Win");
            parts.Add(key.ToString());
            return string.Join("+", parts);
        }

        public static bool IsModifier(Key k) =>
            k == Key.LeftCtrl || k == Key.RightCtrl || k == Key.LeftAlt || k == Key.RightAlt ||
            k == Key.LeftShift || k == Key.RightShift || k == Key.LWin || k == Key.RWin || k == Key.System;

        /// <summary>Für die Anzeige: „Strg + Alt + Leertaste“. Leer → „Aus“.</summary>
        public static string Display(string combo)
        {
            if (string.IsNullOrWhiteSpace(combo)) return "Aus";
            return string.Join(" + ", combo.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Name));
        }

        static string Name(string part)
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl": return "Strg";
                case "alt": return "Alt";
                case "shift": return "Umschalt";
                case "win": return "Win";
            }
            if (!Enum.TryParse(part, true, out Key k)) return part;
            if (k >= Key.D0 && k <= Key.D9) return ((int)(k - Key.D0)).ToString();
            if (k >= Key.NumPad0 && k <= Key.NumPad9) return "Num " + (int)(k - Key.NumPad0);
            return k switch
            {
                Key.Space => "Leertaste",
                Key.Enter => "Eingabe",
                Key.Back => "Rücktaste",
                Key.Tab => "Tab",
                Key.Escape => "Esc",
                Key.Delete => "Entf",
                Key.Insert => "Einfg",
                Key.Home => "Pos1",
                Key.End => "Ende",
                Key.PageUp => "Bild ↑",
                Key.PageDown => "Bild ↓",
                Key.Left => "←",
                Key.Right => "→",
                Key.Up => "↑",
                Key.Down => "↓",
                Key.OemPlus => "+",
                Key.OemMinus => "-",
                Key.OemComma => ",",
                Key.OemPeriod => ".",
                Key.Add => "Num +",
                Key.Subtract => "Num -",
                Key.Multiply => "Num *",
                Key.Divide => "Num /",
                Key.PrintScreen => "Druck",
                Key.Pause => "Pause",
                _ => k.ToString()
            };
        }
    }
}
