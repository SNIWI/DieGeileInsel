using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Windows;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>
    /// Die runde Karte der Zelda-Layouts mit Daten füttern: Pins für die nächsten Stunden, eigene Merker, Schnellrad und Puls vor Terminen.
    /// Regeln: Services/Kartenrand.cs, Zeichnung: Effekte/Zelda/Kartenrand.cs, Einstellungen: Fenster/SetupKarte.cs.
    /// </summary>
    public partial class IslandWindow
    {
        DateTime rimBeat = DateTime.MinValue, rimDemo = DateTime.MinValue; double rimDemoFirst = 28;

        /// <summary>Neues Layout: Was auf der Karte angetippt wird, landet hier.</summary>
        void HookRim(Insel isl)
        {
            isl.KarteZeigt = f => { if (Settings.LayoutMap == f) return; Settings.LayoutMap = f; Settings.Save(); GameChanged(); };
            isl.MerkerNeu = at => AddMark(at, "");
            isl.MerkerWeg = at => RemoveMark(at);
        }

        // ---------------- Pins ----------------
        void FillRim(Daten d, DateTime now)
        {
            var look = Settings.MapRim;
            d.Pins = look.On && layoutLook?.Key != "zwie" && layoutLook?.Style.Shrine != true ? Rim.Pick(RimPins(now), look, now) : new List<RimPin>();
            d.Rad.Clear();
            foreach (var t in Rim.EightOf(look.Wheel).Select(DashTiles.Get).Where(t => t != null))
            {
                var tile = t;
                d.Rad.Add(new Feld { T = t.Short ?? t.Label, Z = LayoutIcon(t.Key), Tipp = () => { try { tile.Run(this); } catch (Exception ex) { Program.Log(ex); } } });
            }
        }

        IEnumerable<RimPin> RimPins(DateTime now)
        {
            foreach (var m in Settings.MapMarks) yield return new RimPin { Kind = "eigen", At = m.At, Text = string.IsNullOrWhiteSpace(m.Text) ? "Merker" : m.Text, Icon = "stern" };
            if (Demo || now < rimDemo)
            {
                RimPin P(string kind, double min, string text, string icon, string go) => new RimPin { Kind = kind, At = Minute(now).AddMinutes(min), Text = text, Icon = icon, Go = go };
                yield return P("termin", rimDemoFirst, "Team-Runde", "kalender", "s:calendar");
                yield return P("sonne", 90, "Sonnenuntergang", "mond", "wetter");
                yield return P("regen", 138, "Regen beginnt", "farbe", "wetter");
                yield return P("termin", 178, "Zahnarzt", "kalender", "s:calendar");
                yield return P("akku", 248, "Akku leer", "akku", "s:battery");
                yield return P("termin", 328, "Kino mit Mia", "kalender", "s:calendar");
                yield break;
            }
            if (Calendar != null) foreach (var e in Calendar.Upcoming(12, 24).Where(e => !e.AllDay && e.Start > now)) yield return new RimPin { Kind = "termin", At = e.Start, Text = Ui.OneLine(e.Title) ?? "Termin", Icon = "kalender", Go = "s:calendar" };
            if (PeekHasWeather)
            {
                var (at, what) = Peek.Turn(Weather.Code, (Weather.AllHours.Count > 0 ? Weather.AllHours : Weather.Hours).Select(x => (x.Time, x.Code)), now, 24);
                if (at is DateTime t) yield return new RimPin { Kind = "regen", At = t, Text = what == "" ? "Trocken" : what + " beginnt", Icon = what == "Gewitter" ? "blitz" : what == "Schnee" ? "schnee" : what == "" ? "sonne" : "farbe", Go = "wetter" };
                var sun = Weather.Days.SelectMany(x => new[] { (At: x.Sunrise, Up: true), (At: x.Sunset, Up: false) }).Where(x => x.At > now).OrderBy(x => x.At).FirstOrDefault();
                if (sun.At is DateTime s) yield return new RimPin { Kind = "sonne", At = s, Text = sun.Up ? "Sonnenaufgang" : "Sonnenuntergang", Icon = sun.Up ? "sonne" : "mond", Go = "wetter" };
            }
            if (HasBattery && BatteryPct >= 0 && (OnAc ? Power.TimeToFull : Power.TimeLeft) is TimeSpan left && left.TotalMinutes >= 5)
                yield return new RimPin { Kind = "akku", At = Five(now + left), Text = OnAc ? "Akku voll" : "Akku leer", Icon = "akku", Go = "s:battery" };
            foreach (var t in activities.OfType<TimerActivity>().Where(t => !t.Finished && !t.Paused)) yield return new RimPin { Kind = "timer", At = Minute(now + t.Remaining).AddMinutes(1), Text = t.Label, Icon = "uhr", Go = "s:timer" };
            if (focusAct?.Ends is DateTime end) yield return new RimPin { Kind = "fokus", At = Minute(end), Text = focusAct.Mode.Name + " endet", Icon = focusAct.LayoutZ, Go = "s:focus" };
        }
        static DateTime Minute(DateTime t) => new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0);
        /// <summary>Auf fünf Minuten gerundet: Die Schätzung vom Akku schwankt, der Pin soll nicht zappeln.</summary>
        static DateTime Five(DateTime t) => Minute(t).AddMinutes(-(t.Minute % 5));

        // ---------------- Merker ----------------
        void AddMark(DateTime at, string text)
        {
            if (at <= DateTime.Now || Settings.MapMarks.Any(m => m.At == at)) return;
            Settings.MapMarks.Add(new MapMark { At = at, Text = text }); MarksChanged();
        }
        void RemoveMark(DateTime at) { if (Settings.MapMarks.RemoveAll(m => m.At == at) > 0) MarksChanged(); }
        /// <summary>Merker geändert, hier oder in den Einstellungen: speichern und die Karte gleich nachziehen.</summary>
        public void MarksChanged() { Settings.Save(); layoutSlow = layoutData = DateTime.MinValue; LayoutTick(); }

        /// <summary>Jede Sekunde: fällige Merker melden und vor einem Termin den Puls anstoßen.</summary>
        void RimTick()
        {
            var now = DateTime.Now;
            if (Settings.MapMarks.Count > 0 && !IntroRunning)
                foreach (var m in Rim.Due(Settings.MapMarks, Settings.MapRim.Early, now))
                {
                    Settings.MapMarks.Remove(m); MarksChanged();
                    Alert("mark-" + m.At.Ticks, 12, g =>
                    {
                        g.Banner = true; g.Glyph = HintsActivity.Glyph; g.Accent = Ui.Orange; g.Category = "reminder"; g.CompactW = 340;
                        g.Title = string.IsNullOrWhiteSpace(m.Text) ? "Merker" : m.Text; g.Subtitle = Rim.DueText(m.At, now);
                    });
                }
            if (!LayoutOn || layout.Spiel.Rand is not { An: true } rim || Ui.ReduceMotion || seasonFull || tucked || now < rimBeat) return;
            var next = Rim.Beats(layout.D.Pins, Settings.MapRim, now);
            if (next == null) return;
            rimBeat = now.AddSeconds(Rim.Pause(Rim.Near((next.At - now).TotalMinutes, Settings.MapRim.PulseFrom), Settings.MapRim.Pulse));
            RimPulse(rim);
        }
        void RimPulse(Kartenrand rim) { layout.D.Jetzt = DateTime.Now; rim.Schlage(); layoutStage.Wecke(); }

        /// <summary>Einstellung geändert: Startseite mit Beispiel-Pins zeigen, damit man sieht, was sich ändert.</summary>
        public void RimPreview(bool open = true)
        {
            rimDemo = DateTime.Now.AddSeconds(30); rimDemoFirst = Math.Min(28, Math.Max(3, Settings.MapRim.PulseFrom - 2)); layoutSlow = layoutData = DateTime.MinValue; rimBeat = DateTime.Now.AddSeconds(1.2);
            if (open && LayoutOn && layoutLook.Key != "zwie" && !layoutLook.Style.Shrine) OpenPage("dashboard");
            LayoutTick();
        }

        /// <summary>
        /// Prüfhilfe: test?event=maprim · &amp;demo=1&amp;near=20 Beispiel-Pins, der erste in 20 Minuten · &amp;mark=3&amp;text=… Merker in 3 Minuten · &amp;clear=1 alle weg
        /// &amp;hours= &amp;ticks= &amp;note= &amp;size= &amp;pulse= &amp;click= &amp;on=0|1 &amp;small=0|1 stellen um · &amp;at=Grad,Halbmesser bewegt die Maus dorthin, &amp;tap=1 klickt, &amp;right=1 rechts, &amp;roll=1|-1 dreht das Mausrad
        /// &amp;beat=1 lässt die Karte pulsieren · &amp;wheel=1 öffnet das Schnellrad.
        /// </summary>
        bool RimTestRoute(string evt, NameValueCollection q)
        {
            if (evt != "maprim") return false;
            double Num(string v, double or) => double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var x) ? x : or;
            var l = Settings.MapRim;
            if (q["on"] != null) l.On = q["on"] == "1"; if (q["small"] != null) l.Small = q["small"] == "1";
            if (int.TryParse(q["hours"], out int h)) l.Hours = h; l.Ticks = q["ticks"] ?? l.Ticks; l.Note = q["note"] ?? l.Note; l.Size = q["size"] ?? l.Size; l.Pulse = q["pulse"] ?? l.Pulse; l.Click = q["click"] ?? l.Click; l.Fix();
            if (q["demo"] != null) { rimDemo = q["demo"] == "1" ? DateTime.Now.AddMinutes(5) : DateTime.MinValue; rimDemoFirst = Num(q["near"], 28); }
            if (q["clear"] == "1") { Settings.MapMarks.Clear(); MarksChanged(); }
            if (q["mark"] != null) AddMark(DateTime.Now.AddMinutes(Num(q["mark"], 5)), q["text"] ?? "");
            layoutSlow = layoutData = DateTime.MinValue; GameChanged(); LayoutTick();
            if (!LayoutOn || layout.Spiel.Rand is not { } rim) return true;
            if (q["beat"] == "1") RimPulse(rim);
            if (q["wheel"] == "1") rim.OeffneRad();
            if (q["at"]?.Split(',') is { Length: 2 } at)
            {
                var (x, y, r) = rim.Mitte; double a = (Num(at[0], 0) - 90) * Math.PI / 180, d = Num(at[1], 0) * r / 100; var p = new Point(x + Math.Cos(a) * d, y + Math.Sin(a) * d);
                layout.Bewege(p); if (q["tap"] == "1") LayoutTapAt(p); if (q["right"] == "1") layout.Rechtsklick(p); if (q["roll"] != null) layout.Rolle(p, -120 * Num(q["roll"], 1));
            }
            layoutStage.Wecke(); return true;
        }
    }
}
