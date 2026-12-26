using System;
using System.Linq;

namespace DynamicIsland
{
    // Drüberfahren: was Claude und der Timer zeigen, wenn sich die kleine Island etwas auffaltet
    public sealed partial class ClaudeActivity
    {
        static string DauerText(TimeSpan t) => t.TotalSeconds < 60 ? (int)Math.Max(0, t.TotalSeconds) + " s" : t.TotalMinutes < 60 ? (int)t.TotalMinutes + " Min" : (int)t.TotalHours + ":" + t.Minutes.ToString("00") + " h";

        public override MehrDaten Mehr(bool knoepfe)
        {
            bool fertig = State == ClaudeState.Done, wartet = State == ClaudeState.Waiting;
            string tat = steps == 0 ? "" : steps == 1 ? "1 Aktion" : steps + " Aktionen";
            string seit = fertig ? "fertig nach " + DauerText(doneAfter) : "seit " + DauerText(DateTime.Now - taskStart);
            var m = new MehrDaten
            {
                Titel = wartet ? "Claude wartet auf dich" : fertig ? "Claude ist fertig" : action, Text = tat == "" ? seit : tat + ", " + seit, Fuss = project,
                Z = "claude", Farbe = State == ClaudeState.Working ? LayoutTexte.Schmuck(Accent) : Accent
            };
            if (!knoepfe) return m;
            var ich = Session == "" ? null : Host.OfficePeople().FirstOrDefault(p => !p.IsWorker && p.Id == Session);
            m.Knoepfe.Add(ich == null
                ? new Feld { Z = "buero", T = "Büro", Tipp = () => Host.ShowOffice(Session == "" ? null : Session) }
                : new Feld { Z = "link", T = "Chat öffnen", Tipp = () => Host.OfficeOpenChat(ich) });
            return m;
        }
    }

    public sealed partial class TimerActivity
    {
        public override MehrDaten Mehr(bool knoepfe)
        {
            var m = new MehrDaten
            {
                Zahl = Ui.Fmt(Remaining + TimeSpan.FromMilliseconds(999)), Titel = Label, Text = "von " + Ui.Fmt(total),
                Fuss = paused ? "angehalten" : "bis " + (DateTime.Now + Remaining).ToString("H:mm") + " Uhr", Wert = Fraction, Z = "uhr", Farbe = LayoutTexte.Schmuck(Color)
            };
            if (knoepfe)
                m.Knoepfe.AddRange(new[]
                {
                    new Feld { Z = "plus", T = "1 Min", Tipp = AddMinute },
                    new Feld { Z = paused ? "spiel" : "pause", T = paused ? "Weiter" : "Pause", Tipp = TogglePause },
                    new Feld { Z = "weg", Tipp = Cancel }
                });
            return m;
        }
    }
}
