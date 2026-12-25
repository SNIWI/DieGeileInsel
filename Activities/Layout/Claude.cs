using System;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: was Claude gerade tut, die anderen Chats und die Limits
    public sealed partial class ClaudeActivity
    {
        TimeSpan Dauer => State == ClaudeState.Done ? doneAfter : DateTime.Now - taskStart;
        static string DauerText(TimeSpan t) => t.TotalSeconds < 60 ? (int)Math.Max(0, t.TotalSeconds) + " s" : t.TotalMinutes < 60 ? (int)t.TotalMinutes + " Min" : (int)t.TotalHours + ":" + t.Minutes.ToString("00") + " h";

        public override Seite Layout()
        {
            var s = new Seite("claude", "Claude", "claude") { Haupt = { Text = DauerText(Dauer), Unter = State == ClaudeState.Waiting ? "wartet" : State == ClaudeState.Done ? "fertig" : "arbeitet", Z = "claude" } };
            var chats = Host.OfficePeople().Where(p => !p.IsWorker).ToList();
            var ich = Session == "" ? null : chats.FirstOrDefault(p => p.Id == Session);
            string titel = !string.IsNullOrWhiteSpace(ich?.Name) ? ich.Name : !string.IsNullOrWhiteSpace(prompt) ? LayoutTexte.Kurz(prompt, 60) : Title;
            Action chat = ich == null ? () => Host.ShowOffice(Session == "" ? null : Session) : () => Host.OfficeOpenChat(ich);
            var l = new Liste(new Zeile { Z = "claude", T = titel, U = State == ClaudeState.Done ? "fertig nach " + Dur(doneAfter) : action, R = project, An = true, Farbe = State == ClaudeState.Waiting ? Ui.Yellow : null, Tipp = chat });
            string tat = steps == 0 ? "" : steps == 1 ? "1 Aktion" : steps + " Aktionen";
            if (State == ClaudeState.Working) l.Zeilen.Add(new Zeile { Z = "uhr", T = "Dieser Schritt", U = tat, R = Dur(DateTime.Now - stepStart) });
            else if (tat != "") l.Zeilen.Add(new Zeile { Z = "haken", T = tat });
            foreach (var p in chats.Where(p => p != ich).OrderBy(p => p.State == OfficeState.Asking ? 0 : p.State == OfficeState.Working ? 1 : 2).ThenByDescending(p => p.Since))
            {
                var person = p; bool tut = p.State is OfficeState.Working or OfficeState.Asking;
                l.Zeilen.Add(new Zeile
                {
                    Z = "claude", T = string.IsNullOrWhiteSpace(p.Name) ? p.Project : p.Name, U = p.State == OfficeState.Asking ? (p.Ask == "" ? "wartet auf dich" : p.Ask) : tut ? (p.Act == "" ? "arbeitet" : p.Act) : "fertig",
                    R = tut ? DauerText(DateTime.Now - p.Since) : p.Took > TimeSpan.Zero ? DauerText(p.Took) : "", Farbe = p.State == OfficeState.Asking ? Ui.Yellow : null, Tipp = () => Host.OfficeOpenChat(person)
                });
            }
            if (ClaudeTracker.LimitsLine() != null)
            {
                Grenze("Limit 5 Stunden", ClaudeTracker.FivePct, ClaudeTracker.FiveReset);
                Grenze("Limit Woche", ClaudeTracker.WeekPct, ClaudeTracker.WeekReset);
            }
            void Grenze(string t, double? pct, DateTime frei) { if (pct is double v) l.Zeilen.Add(new Zeile { Z = "sanduhr", T = t, U = frei == default ? "" : "frei " + ClaudeTracker.ResetText(frei), R = Math.Round(v) + " %", W = Math.Max(0, Math.Min(1, v / 100)), Fehler = v >= 90 }); }
            return s.Dazu(l, new Knoepfe(new Feld { Z = "link", T = "Chat öffnen", Haupt = true, Tipp = chat }, new Feld { Z = "buero", T = "Büro", Tipp = () => Host.ShowOffice(Session == "" ? null : Session) }));
        }

        public override MehrDaten Mehr(bool knoepfe)
        {
            string tat = steps == 0 ? "" : steps == 1 ? "1 Aktion" : steps + " Aktionen", seit = State == ClaudeState.Done ? "fertig nach " + DauerText(Dauer) : "seit " + DauerText(Dauer);
            var m = new MehrDaten { Titel = State == ClaudeState.Waiting ? "Claude wartet auf dich" : State == ClaudeState.Done ? "Claude ist fertig" : action, Text = tat == "" ? seit : tat + ", " + seit, Fuss = project, Z = "claude", Farbe = State == ClaudeState.Working ? LayoutTexte.Schmuck(Accent) : Accent };
            if (!knoepfe) return m;
            var ich = Session == "" ? null : Host.OfficePeople().FirstOrDefault(p => !p.IsWorker && p.Id == Session);
            m.Knoepfe.Add(ich == null ? new Feld { Z = "buero", T = "Büro", Tipp = () => Host.ShowOffice(Session == "" ? null : Session) } : new Feld { Z = "link", T = "Chat öffnen", Tipp = () => Host.OfficeOpenChat(ich) });
            return m;
        }

        public override HinweisDaten Kurz() => new HinweisDaten { Z = "claude", Wer = LeftText ?? "Claude", Text = RightText ?? "", Farbe = State == ClaudeState.Working ? LayoutTexte.Schmuck(Accent) : Accent, Gut = State == ClaudeState.Done };
    }
}
