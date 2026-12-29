using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: Monat zum Blättern, darunter die nächsten Termine oder die des gewählten Tages
    public sealed partial class CalendarActivity
    {
        DateTime lMonat = DateTime.Today; DateTime? lTag;

        public override Seite Layout()
        {
            var cal = host.Calendar; var jetzt = DateTime.Now;
            var alle = cal.HasCalendars ? cal.Events.ToList() : new List<CalEvent>();
            var naechste = cal.HasCalendars ? cal.Upcoming(12) : new List<CalEvent>();
            var s = new Seite("calendar", "Kalender", "kalender");
            Kopf(s.Haupt, naechste, jetzt);

            var erster = new DateTime(lMonat.Year, lMonat.Month, 1);
            bool hier = erster.Year == jetzt.Year && erster.Month == jetzt.Month;
            var monat = new Monat
            {
                Name = erster.ToString(erster.Year == jetzt.Year ? "MMMM" : "MMMM yyyy", Ui.De), Tag = hier ? jetzt.Day : 0, Erster = ((int)erster.DayOfWeek + 6) % 7, Tage = DateTime.DaysInMonth(erster.Year, erster.Month),
                Wahl = lTag is DateTime w && w.Year == erster.Year && w.Month == erster.Month ? w.Day : 0,
                Punkte = Enumerable.Range(1, DateTime.DaysInMonth(erster.Year, erster.Month)).Where(d => alle.Any(e => Am(e, erster.AddDays(d - 1)))).ToList(),
                Waehle = d => { var t = erster.AddDays(d - 1); lTag = lTag == t ? null : t; host.LayoutNeu(); },
                Zurueck = () => Blaettern(-1), Weiter = () => Blaettern(1)
            };

            var l = new Liste();
            if (!cal.HasCalendars)
            {
                l.Leer = "Noch kein Kalender verknüpft";
                return s.Dazu(monat, l, new Knoepfe(new Feld { Z = "kalender", T = "Verknüpfen", Haupt = true, Tipp = () => host.OpenSetup("calendar") }));
            }
            var zeigt = lTag is DateTime tag ? alle.Where(e => Am(e, tag)).OrderBy(e => e.AllDay ? 0 : 1).ThenBy(e => e.Start).ToList() : naechste;
            l.Leer = lTag is DateTime x ? "Nichts am " + x.ToString("d. MMMM", Ui.De)
                : cal.LastSync != default ? "Keine Termine heute und morgen" : cal.Status == "Noch nicht geladen" ? "Wird geladen …" : "Laden ging nicht. Adresse in den Einstellungen prüfen";
            var erste = zeigt.FirstOrDefault(e => !e.AllDay && e.End > jetzt);
            foreach (var e in zeigt) l.Zeilen.Add(Eintrag(e, jetzt, e == erste));
            s.Alles = host.LayoutKlassisch;
            return s.Dazu(monat, l);
        }

        static bool Am(CalEvent e, DateTime tag) => e.Start.Date == tag || e.Start < tag.AddDays(1) && e.End > tag;
        void Blaettern(int m) { lMonat = new DateTime(lMonat.Year, lMonat.Month, 1).AddMonths(m); host.LayoutNeu(); }

        /// <summary>In der runden Karte steht der nächste Termin; ohne Termin das Datum.</summary>
        static void Kopf(Haupt h, List<CalEvent> naechste, DateTime jetzt)
        {
            h.Z = "kalender";
            var e = naechste.FirstOrDefault(x => !x.AllDay);
            if (e == null) { h.Text = jetzt.Day + "."; h.Unter = jetzt.ToString("MMMM", Ui.De); return; }
            if (e.Start <= jetzt)
            {
                h.Text = e.End.ToString("HH:mm"); h.Unter = "läuft bis";
                h.Wert = Math.Max(0, Math.Min(1, (jetzt - e.Start).TotalMinutes / Math.Max(1, (e.End - e.Start).TotalMinutes)));
                return;
            }
            h.Text = e.Start.ToString("HH:mm"); h.Unter = LayoutTexte.Bis(e.Start, jetzt);
            h.Wert = Math.Max(0, 1 - (e.Start - jetzt).TotalHours / 12);   // füllt sich in den letzten zwölf Stunden
        }

        internal static Zeile Eintrag(CalEvent e, DateTime jetzt, bool an)
        {
            bool laeuft = !e.AllDay && e.Start <= jetzt && e.End > jetzt;
            string wann = e.End <= jetzt ? "vorbei" : laeuft ? "läuft" : !e.AllDay ? LayoutTexte.Bis(e.Start, jetzt) : e.Start <= jetzt ? "heute" : LayoutTexte.Tag(e.Start, jetzt);
            string zeit = e.AllDay ? "ganztägig" : e.Start.ToString("HH:mm") + " bis " + e.End.ToString("HH:mm");
            string ort = string.IsNullOrEmpty(e.Location) || e.Link != null && e.Location.Contains("http") ? "" : " · " + e.Location.Split('\n')[0].Trim();
            var z = new Zeile { Z = e.AllDay ? "kalender" : "uhr", T = Ui.OneLine(e.Title) ?? "", U = zeit + ort, R = wann, An = an };
            if (e.Link != null) { var link = e.Link; z.Z = "anruf"; z.U = wann + " · " + zeit; z.R = "Beitreten"; z.Tipp = () => IslandWindow.Open(link); }
            return z;
        }

        public override void LayoutAuf()
        {
            lMonat = DateTime.Today; lTag = null;
            if (host.Calendar.HasCalendars && (DateTime.Now - host.Calendar.LastSync).TotalMinutes > 5) _ = Nachladen();
        }
        async Task Nachladen() { await host.Calendar.RefreshAsync(); host.LayoutNeu(); }

        public override HinweisDaten Kurz()
        {
            var e = host.Calendar.HasCalendars ? host.Calendar.Upcoming(6).FirstOrDefault(x => !x.AllDay) : null;
            return new HinweisDaten { Z = "kalender", Wer = e == null ? "Kalender" : Ui.OneLine(e.Title), Text = e == null ? DateTime.Now.ToString("d. MMM", Ui.De) : e.Start <= DateTime.Now ? "läuft" : LayoutTexte.Bis(e.Start, DateTime.Now) };
        }
    }
}
