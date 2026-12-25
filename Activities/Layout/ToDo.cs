using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: offene Aufgaben, die heute abgehakten darunter, Eingabe für neue
    public sealed partial class TodoActivity
    {
        readonly List<TodoTask> lWird = new List<TodoTask>(), lFertig = new List<TodoTask>();   // gerade abgehakt; seit dem Start abgehakt (nur im Speicher)
        DateTime lFertigAm = DateTime.Today; string lNeu, lFehler;   // wird gerade angelegt; ließ sich nicht speichern

        public override Seite Layout()
        {
            var todo = host.Todo;
            var s = new Seite("todo", "To Do", "haken");
            if (!todo.Connected)
            {
                s.Haupt = new Haupt { Text = "–", Unter = "verbinden", Z = "haken" };
                return s.Dazu(new Liste { Leer = "Microsoft To Do ist noch nicht verbunden" }, new Knoepfe(new Feld { Z = "link", T = "Jetzt verbinden", Haupt = true, Tipp = () => host.OpenSetup("todo") }));
            }
            if (lFertigAm != DateTime.Today) { lFertigAm = DateTime.Today; lFertig.Clear(); }
            var offen = todo.Open(100);
            int da = lFertig.Count + lWird.Count, alle = todo.Tasks.Count(t => !lWird.Contains(t)) + da;
            s.Haupt = da == 0 && alle > 0 ? new Haupt { Text = alle.ToString(), Unter = "offen", Z = "haken" }
                : new Haupt { Wert = alle == 0 ? 1 : da / (double)alle, Text = alle == 0 ? "0" : da + " / " + alle, Unter = alle == 0 ? "offen" : "erledigt", Z = "haken" };
            var l = new Liste { Leer = todo.LastSync == default ? "Wird geladen …" : "Alles erledigt" };
            if (lFehler != null) l.Zeilen.Add(new Zeile { Z = "weg", T = "Nicht gespeichert", U = lFehler + " · Antippen: noch einmal", Fehler = true, Tipp = () => _ = Anlegen(lFehler), Loeschen = () => { lFehler = null; host.LayoutNeu(); } });
            foreach (var t in offen)
            {
                var task = t; bool ab = lWird.Contains(t); string wann = DueText(t, out bool spaet);
                l.Zeilen.Add(new Zeile
                {
                    Z = ab ? "haken" : t.Important ? "stern" : "kreis", T = Ui.OneLine(t.Title) ?? "", Fertig = ab, Fehler = spaet && !ab,
                    U = (wann ?? "") + (wann != null && t.Reminder.HasValue ? " · " + t.Reminder.Value.ToString("HH:mm") : ""), Tipp = ab ? null : () => _ = Abhaken(task)
                });
            }
            if (lNeu != null) l.Zeilen.Add(new Zeile { Z = "plus", T = lNeu, U = "wird gespeichert" });
            foreach (var t in Enumerable.Reverse(lFertig)) l.Zeilen.Add(new Zeile { Z = "haken", T = Ui.OneLine(t.Title) ?? "", Fertig = true });
            s.Alles = host.LayoutKlassisch;
            return s.Dazu(l, new Eingabe { Key = "todo", Text = "Neue Aufgabe …", Z = "plus", Tippt = t => draft = t, Sende = t => _ = Anlegen(t) });
        }

        /// <summary>Abhaken: Der Haken steht sofort da, gespeichert wird kurz danach (wie in der gewohnten Ansicht).</summary>
        async Task Abhaken(TodoTask t)
        {
            if (lWird.Contains(t)) return;
            lWird.Add(t); host.LayoutNeu();
            await Task.Delay(700);
            bool ok = false;
            try { var speichern = host.Todo.CompleteAsync(t); lWird.Remove(t); lFertig.Add(t); ok = await speichern; } catch (Exception ex) { Program.Log(ex); }
            if (!ok) { lFertig.Remove(t); lFehler = null; }
            host.LayoutNeu();
        }

        async Task Anlegen(string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0) return;
            lFehler = null; lNeu = text; draft = text; host.LayoutNeu();
            try { await AddAsync(); } catch (Exception ex) { Program.Log(ex); draft = text; }
            lNeu = null;
            if (draft == text) { lFehler = text; draft = ""; }   // AddAsync gibt den Text zurück, wenn es nicht ging
            host.LayoutNeu();
        }

        public override void LayoutAuf()
        {
            if (host.Todo.Connected && (DateTime.Now - host.Todo.LastSync).TotalMinutes > 2) _ = Nachladen();
        }
        async Task Nachladen() { await host.Todo.RefreshAsync(); host.LayoutNeu(); }

        public override HinweisDaten Kurz() => new HinweisDaten { Z = "haken", Wer = "To Do", Text = !host.Todo.Connected ? "" : host.Todo.Tasks.Count == 0 ? "erledigt" : host.Todo.Tasks.Count + " offen" };
    }
}
