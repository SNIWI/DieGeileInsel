using System;
using System.Collections.Generic;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: Der Text läuft zeilenweise. Tempo und Stimme sind dieselben wie in der gewohnten Ansicht.
    public sealed partial class PrompterActivity
    {
        const int Breit = 32, Fenster = 4;   // Zeichen je Zeile, Zeilen auf einmal
        bool lAn; double lZeile; string lText; List<string> lZeilen = new List<string>();   // lZeile = gelesene Zeilen mit Bruchteil

        List<string> Zeilen { get { if (lText != Source) { lText = Source; lZeilen = LayoutTexte.Umbruch(lText, Breit); lZeile = Math.Min(lZeile, lZeilen.Count); } return lZeilen; } }
        /// <summary>Sekunden je Zeile bei 1,0×: Die gewohnte Ansicht schafft 1,6 s für eine Zeile von 468 px, hier sind die Zeilen kürzer.</summary>
        double ProZeile => 1.6 * Breit * .55 * Math.Clamp(host.Settings.PrompterSize, 12, 30) / 468;

        void LayoutVorn() { if (lZeile >= Zeilen.Count - .01) lZeile = 0; }   // am Ende: von vorn
        void LayoutTakt(double dt)
        {
            lZeile += dt * Speed / ProZeile;
            if (lZeile < Zeilen.Count) return;
            lZeile = Zeilen.Count; Running = false; StopVoice();
        }

        public override Seite Layout()
        {
            lAn = true;
            var z = Zeilen; int n = z.Count;
            var s = new Seite("prompter", "Teleprompter", "text");
            if (n == 0)
            {
                s.Haupt = new Haupt { Text = "–", Unter = "kein Text", Z = "text" };
                return s.Dazu(new Liste { Leer = "Noch kein Text. Füg ihn in den Einstellungen ein" }, new Knoepfe(new Feld { Z = "text", T = "Text einfügen", Haupt = true, Tipp = () => host.OpenSetup("tools") }, new Feld { Z = "weg", T = "Schließen", Tipp = Close }));
            }
            int an = Math.Clamp((int)lZeile - 1, 0, Math.Max(0, n - Fenster)); var sicht = z.Skip(an).Take(Fenster).ToList();
            s.Haupt = new Haupt { Wert = lZeile / n, Text = Ui.Fmt(TimeSpan.FromSeconds((n - lZeile) * ProZeile / Speed)), Unter = Running ? "noch" : "Pause", Z = "text" };
            Feld F(string b, string t, Action a, bool haupt = false, bool ein = false) => new Feld { Z = b, T = t, Haupt = haupt, An = ein, Tipp = () => { a(); host.LayoutNeu(); } };
            bool stimme = host.Settings.PrompterVoice;
            s.Alles = host.LayoutKlassisch;
            return s.Dazu(
                new Textfeld { Form = "laufend", Zeilen = sicht, Pos = Math.Clamp((lZeile - an) / sicht.Count, 0, 1) },
                new Regler(
                    new Schieber { Z = "uhr", T = "Tempo", W = (Speed - .3) / 3.7, Text = TempoText(Speed), Schreibe = w => TempoText(.3 + w * 3.7), Setze = w => { SpeedTo(.3 + w * 3.7); host.LayoutNeu(); } },
                    new Schieber { Z = "text", T = "Stelle", W = lZeile / n, Text = Math.Round(100 * lZeile / n) + " %", Schreibe = w => Math.Round(100 * w) + " %", Setze = w => { lZeile = Math.Clamp(w, 0, 1) * n; host.LayoutNeu(); } }),
                new Knoepfe(F(Running ? "pause" : "text", Running ? "Pause" : "Start", Toggle, true), F("mikro", stimme && voice?.Failed == true ? "Kein Mikro" : "Stimme", ToggleVoice, false, stimme), F("weg", "Schließen", Close)));
        }
        static string TempoText(double v) => Math.Clamp(v, .3, 4).ToString("0.0", Ui.De) + "×";

        public override HinweisDaten Kurz() => new HinweisDaten { Z = "text", Wer = "Teleprompter", Text = Running ? "läuft" : "", Wert = lAn && lZeilen.Count > 0 ? lZeile / lZeilen.Count : null, Farbe = Tint };
    }
}
