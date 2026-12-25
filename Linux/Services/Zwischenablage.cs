using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Kopierte Geheimnisse erkennen, wie unter Windows (Services/SystemTools.cs).</summary>
    public static class ClipGuard
    {
        // Bindestrich, Punkt, Unterstrich, @ und Klammern fehlen hier: Die kommen auch in Namen, Dateien und Adressen vor
        static readonly char[] ClearSigns = "!?#$%&*+=^~".ToCharArray(), PathSigns = { '\\', '/' };

        /// <summary>
        /// Sieht ein kopiertes Wort nach Passwort oder Zugangsschlüssel aus? Mindestens drei von vier Zeichenarten
        /// (klein, groß, Ziffer, Sonderzeichen) mit Ziffer oder Sonderzeichen, oder lang mit Buchstaben und vielen Ziffern gemischt.
        /// Ohne Ziffer zählen nur eindeutige Sonderzeichen: „Max-Mustermann“, „Kreise.cs“ und Pfade bleiben sichtbar.
        /// </summary>
        public static bool LooksSecret(string t)
        {
            t = t?.Trim() ?? "";
            if (t.Length < 8 || t.Length > 128 || t.Any(char.IsWhiteSpace) || t.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return false;
            bool low = t.Any(char.IsLower), up = t.Any(char.IsUpper), digit = t.Any(char.IsDigit), other = t.Any(c => !char.IsLetterOrDigit(c));
            if (!low && !up) return false;                       // Telefonnummern, Datum, Beträge
            if (digit && other) return true;                     // wie bisher
            if (low && up && digit) return true;                 // „Sommer2026“, „aB3dE5fG“
            if (low && up && t.IndexOfAny(ClearSigns) >= 0 && t.IndexOfAny(PathSigns) < 0) return true;   // „Sommer!Regen“
            return digit && t.Length >= 16 && t.Count(char.IsDigit) >= 4;   // lange Schlüssel („sk1a2b3c…“)
        }
    }

    /// <summary>
    /// Leiht sich die Zwischenablage, um Text in eine andere App einzufügen, und legt danach zurück, was vorher darin lag:
    /// Text, Bild oder Dateien. Nur im Oberflächen-Thread benutzen.
    /// </summary>
    public sealed class ClipLoan
    {
        readonly Action mine;
        string text, own;
        Avalonia.Media.Imaging.Bitmap image;
        List<string> files;
        bool saved, changed;

        /// <param name="mine">Wird vor und nach jeder eigenen Änderung gerufen, damit die Island sie nicht als „Kopiert“ meldet.</param>
        public ClipLoan(Action mine = null) => this.mine = mine;

        /// <summary>Text hineinlegen; beim ersten Mal vorher merken, was darin liegt.</summary>
        public bool Put(string s)
        {
            if (!saved)
            {
                saved = true;
                if (Clipboard.ContainsFileDropList()) files = Clipboard.GetFileDropList();
                else if (Clipboard.ContainsImage()) image = Clipboard.GetImage();
                else if (Clipboard.ContainsText()) text = Clipboard.GetText();
            }
            own = s ?? "";
            changed = true;
            return Change(() => Clipboard.SetText(own));
        }

        /// <summary>Den alten Inhalt zurücklegen. Hat inzwischen jemand etwas Neues kopiert, bleibt das.</summary>
        public void GiveBack()
        {
            if (!changed) return;
            changed = false;
            if (Clipboard.GetText() != own) return;
            Change(() =>
            {
                if (files != null) Clipboard.SetFileDropList(files);
                else if (image != null) Clipboard.SetImage(image);
                else Clipboard.SetText(text ?? "");
            });
        }

        bool Change(Action act)
        {
            mine?.Invoke();
            try { act(); mine?.Invoke(); return true; }
            catch (Exception ex) { Program.Log(ex); return false; }
        }
    }
}
