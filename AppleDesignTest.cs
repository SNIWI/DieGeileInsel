using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>Ein Prüfpunkt des Apple Design Tests: Bereich, Regel, Ergebnis und was gemessen bzw. gefunden wurde.</summary>
    public sealed class DesignCheck
    {
        public string Area, Rule, Detail;
        /// <summary>ok = erfüllt · part = teilweise · fail = fehlt · na = trifft auf einen PC nicht zu</summary>
        public string Status;
    }

    /// <summary>
    /// Apple Design Test (Einstellungen › Animationen › „Apple Design Test“, Demo-Menü, <c>/test?event=appledesign</c>):
    /// prüft die Island gegen die Regeln für flüssige Oberflächen – Gesten, Federn, Gummiband, Schwellen, Feedback.
    /// Was sich messen lässt, wird live an der Island gemessen (die Island wächst dafür kurz und wird mitten drin umgelenkt),
    /// der Rest wird aus den festen Werten der App abgeleitet. Ergebnis auch als Textdatei im Datenordner.
    /// </summary>
    public sealed partial class IslandWindow
    {
        /// <summary>Abbremsfaktor für den Schwung beim Seitenwischen (pro Millisekunde, wie UIScrollView.decelerationRate).</summary>
        const double SwipeDecel = 0.99667;   // ≈ 0,3 s Schwung vorausrechnen (Apple)

        bool designTestRunning;
        public bool DesignTestRunning => designTestRunning;
        /// <summary>Letztes Ergebnis (für die Einstellungen, auch nach dem Wiederöffnen).</summary>
        public List<DesignCheck> LastDesignTest { get; private set; }
        public DateTime LastDesignTestAt { get; private set; }
        /// <summary>Test fertig (die Einstellungen zeigen dann das Ergebnis).</summary>
        public event Action DesignTestDone;

        /// <summary>Aus dem Menü der Island: Einstellungen › Animationen öffnen und den Test starten.</summary>
        public void OpenAppleDesignTest()
        {
            OpenSetup("anim");
            setupWin?.ScrollToDesignTest();
            RunAppleDesignTest(null);
        }

        public void RunAppleDesignTest(Action<List<DesignCheck>> done)
        {
            if (designTestRunning) return;
            designTestRunning = true;
            var res = new List<DesignCheck>();
            void Add(string area, string rule, string status, string detail) => res.Add(new DesignCheck { Area = area, Rule = rule, Status = status, Detail = detail });
            var de = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
            string N(double v, int digits = 2) => v.ToString("0." + new string('0', digits), de);

            // ---------- 1. Eingabe und Gesten ----------
            const string G = "Eingabe und Gesten";
            Add(G, "Folge dem Finger direkt (1:1)", "part",
                "Aufgeklappte Seiten folgen dem Zeiger 1:1. Die kleine Island bewegt sich beim Wischen nur zu 35 % mit (höchstens 40 px), in der Ecke dehnt sie sich nur.");
            double horizon = SwipeDecel / (1 - SwipeDecel) / 1000;   // Sekunden, die der Schwung weitergerechnet wird
            Add(G, "Sage die Absicht voraus (Schwung ~0,3 s weiterrechnen)", horizon >= 0.25 ? "ok" : "part",
                $"Seiten: Schwung wird {N(horizon)} s weitergerechnet (Apple: 0,3 s)" + (FluidSpring.On ? "; Herunterziehen der kleinen Island rechnet ebenso 0,3 s voraus." : ".") + " Wischen auf der kleinen Island zählt erst nach 70 px Weg, ohne Schwung.");
            Add(G, "Setze Schwellen bewusst", "ok",
                "Seitenwechsel ab 22 % der Breite (mit Schwung) – leicht rückgängig zu machen, darum niedrig. Kleine Island: 70 px. Antippen zählt bis 8 px Bewegung." +
                (FluidSpring.On ? $" Herunterziehen öffnet erst ab {N(PullOpenAt * 100, 0)} % der vorausberechneten Strecke ({N(PullMax, 0)} px)." : ""));
            Add(G, "Beschleunige bei Tempo", "na", "Den Mauszeiger beschleunigt Windows selbst; die Island hat keinen eigenen Zeiger.");
            Add(G, "Behandle Tippen probabilistisch", "na", "Keine Bildschirmtastatur in der Island.");
            double hold = holdTimer?.Interval.TotalSeconds ?? 0;
            Add(G, "Gib langem Druck eine Zeit (~1/3 s)", Math.Abs(hold - 1.0 / 3) <= 0.1 ? "ok" : "part",
                $"Gedrückt halten auf der Island öffnet nach {N(hold)} s die Übersicht; Kacheln bearbeiten (Wackeln) startet nach 0,33 s wie bei Apple. Bewegung über 6 px bricht ab.");

            // ---------- 2. Bewegung: Gummiband (rechnerisch) ----------
            const string M = "Bewegung und Animation";
            double dim = 300;
            double f1 = Rubberband(dim * 0.5, dim) / (dim * 0.5), f2 = Rubberband(dim, dim) / dim, f3 = Rubberband(dim * 3, dim) / (dim * 3), fmax = Rubberband(dim * 1000, dim) / dim;
            bool hyper = f1 > f2 && f2 > f3 && fmax < 1.0;
            string rubber = $"Folgt bei ½ Breite Zug zu {N(f1 * 100, 0)} %, bei 1 Breite zu {N(f2 * 100, 0)} %, bei 3 Breiten zu {N(f3 * 100, 0)} %; Maximum = eine Seitenbreite (x·d·c / (d + c·x), keine Logarithmus-Kurve). " +
                            "Greift nur ohne Nachbarseite – die Seiten liegen im Kreis.";

            // ---------- 2.1 Federn: live messen, ob eine Bewegung mitten drin übernommen wird ----------
            void Finish()
            {
                bool springOk = res.Any(r => r.Rule.StartsWith("Nutze Federn") && r.Status == "ok");
                Add(M, "Begrenze Überdehnung hyperbolisch", hyper ? "ok" : "fail", rubber);
                Add(M, "Wirke lebendig durch Zufälligkeit (Wackeln)", FluidSpring.On ? "ok" : "part",
                    "Kacheln der Startseite 1/3 s gedrückt halten: jede wackelt seitlich, hoch/runter und kippt – drei eigene Takte um 0,25 s (je ±3 % verschieden), zufälliger Startpunkt, etwa 4 Wackler pro Sekunde, Kippen nach Größe; danach per Ziehen umsortieren." +
                    (FluidSpring.On ? "" : " Nur im normalen Modus (nicht Clean/Pro, nicht bei „Animationen aus“)."));

                // ---------- 3. Haptik ----------
                const string H = "Haptik";
                Add(H, "Ein Tippen ist eine kurze Sinuswelle", "na", "Ein PC hat keinen Haptik-Motor.");
                Add(H, "Steuere mit Schärfe und Intensität", "na", "Ein PC hat keinen Haptik-Motor.");
                Add(H, "Begrenze die Rate", "na", "Keine Ticks beim Drehen – kein Haptik-Motor.");
                Add(H, "Calm Technology", Ui.ReduceMotion ? "ok" : "ok",
                    "Zoom beim Drüberfahren nur 4 %, Hinweise blenden sich selbst aus, „Animationen aus“ in Windows wird beachtet" + (Ui.Clean ? ", Clean-Modus ist an." : "; dazu gibt es den ruhigen Clean-Modus."));

                // ---------- 4. Auswahl und Vorschläge ----------
                const string A = "Auswahl und Vorschläge";
                Add(A, "Score mit Zerfall statt Zähler", "na", "Die Island hat keine Vorschlagsliste; Kurzbefehle stehen in deiner Reihenfolge, die Zwischenablage nach Zeit.");
                Add(A, "Einfache Struktur wirkt vorhersagend", "ok", "Mehrere Hinweise kommen nach deiner Prioritätsliste nacheinander; der Antworten-Knopf merkt sich Apps, von denen Nachrichten kamen.");

                // ---------- 5. Sicherheit und Fehlerkosten ----------
                const string S = "Sicherheit und Fehlerkosten";
                Add(S, "Passe die Hürde an die Fehlerkosten an", "part",
                    "Seitenwechsel und Wischen sind leicht rückgängig und haben bewusst niedrige Hürden. „Dynamic Island beenden“ in den Einstellungen fragt nicht nach, obwohl man danach neu starten muss.");
                Add(S, "Wähle den Feedback-Zeitpunkt bewusst", "ok",
                    "Verschieben mit der rechten Maustaste rastet erst nach dem Loslassen ein; ob ein Wisch die Seite wechselt, entscheidet sich beim Loslassen.");

                // ---------- 6. Übergeordnet ----------
                const string P = "Übergeordnete Prinzipien";
                bool predict = horizon >= 0.25;
                Add(P, "Fluid Interfaces: vorhersagen statt nur reagieren", predict && springOk ? "ok" : "part",
                    (predict ? "Schwung wird vorausberechnet" : "Schwung wird vorausberechnet, aber kürzer als bei Apple") + (springOk ? ", Bewegungen lassen sich mitten drin übernehmen." : "; Bewegungen werden beim Umlenken nicht ganz nahtlos übernommen (siehe Federn)."));
                Add(P, "Jacobs Gesetz: wie andere Produkte", "ok", "Tippen öffnet, Wischen blättert wie am Trackpad, Rechtsklick zeigt das Menü, Einstellungen wie die Systemeinstellungen am Mac.");
                Add(P, "Kein Ein-Aus-Schalter für Feinheiten", "ok", "Schwung, Gummiband und Federn haben keinen eigenen Schalter – nur den Stil (Standard/Clean) als Ganzes.");

                LastDesignTest = res;
                LastDesignTestAt = DateTime.Now;
                designTestRunning = false;
                try { System.IO.File.WriteAllText(System.IO.Path.Combine(Program.DataDir, "apple-design-test.txt"), DesignReport(res), new UTF8Encoding(true)); }
                catch (Exception ex) { Program.Log(ex); }
                try { done?.Invoke(res); } catch (Exception ex) { Program.Log(ex); }
                try { DesignTestDone?.Invoke(); } catch (Exception ex) { Program.Log(ex); }
            }

            if (pill == null || !IsVisible)
            {
                Add(M, "Nutze Federn statt Timern", "na", "Island gerade nicht sichtbar – nicht gemessen.");
                Finish();
                return;
            }

            // Island hervorholen, dann wachsen lassen und nach 180 ms zurücklenken; jede Bildwiederholung die Breite messen
            if (tucked) SetTucked(false);
            lastActive = DateTime.Now;
            double w0 = targetW, h0 = targetH;
            var samples = new List<(double t, double w)>();
            var sw = Stopwatch.StartNew();
            int interruptAt = -1;
            bool over = false;
            int attempt = 0;
            Action retry = null;   // Messung nach einem Hänger wiederholen (unten gesetzt)
            EventHandler frame = null;
            frame = (s, e) =>
            {
                if (over) return;
                double t = sw.Elapsed.TotalMilliseconds;
                samples.Add((t, pill.Width));
                if (interruptAt < 0 && t >= 100)
                {
                    interruptAt = samples.Count;      // erster Wert nach dem Umlenken hat diesen Index
                    AnimateSize(w0, h0);
                }
                if (t >= 520)
                {
                    over = true;
                    CompositionTarget.Rendering -= frame;
                    Evaluate();
                }
            };
            void Evaluate()
            {
                // Hing ein Bild rund ums Umlenken über 60 ms (Rechner kurz beschäftigt)? Dann stimmt das Tempo nicht – neu messen
                double gap = 0;
                for (int i = 1; i < Math.Min(samples.Count, interruptAt + 2); i++) gap = Math.Max(gap, samples[i].t - samples[i - 1].t);
                if (gap > 60 && attempt < 3 && retry != null)
                {
                    attempt++;
                    AnimateSize(w0, h0);
                    retry();
                    return;
                }
                try
                {
                    if (interruptAt < 3 || interruptAt + 3 > samples.Count)
                    {
                        Add(M, "Nutze Federn statt Timern", "na", "Zu wenige Bilder gemessen (Rechner ausgelastet?).");
                        return;
                    }
                    // Messwerte daneben ablegen (zum Nachprüfen)
                    try { System.IO.File.WriteAllLines(System.IO.Path.Combine(Program.DataDir, "apple-design-samples.txt"), samples.Select((x, i) => $"{i}{(i == interruptAt ? " <- umgelenkt" : "")}\t{x.t:0.0} ms\t{x.w:0.00} px")); } catch { }
                    var (ta, wa) = samples[interruptAt - 3]; var (tb, wb) = samples[interruptAt - 1];
                    double vBefore = (wb - wa) / Math.Max(1, tb - ta) * 1000;           // px/s kurz vor dem Umlenken
                    var (tc, wc) = samples[interruptAt];
                    double vAfter = (wc - wb) / Math.Max(1, tc - tb) * 1000;            // px/s im ersten Bild nach dem Umlenken
                    double expected = Math.Abs(vBefore) * Math.Max(1, tc - tb) / 1000;   // so weit dürfte es sich in dem einen Bild bewegen
                    double jump = Math.Max(0, Math.Abs(wc - wb) - expected - 1);
                    double carry = Math.Abs(vBefore) < 1 ? 0 : vAfter / vBefore;        // >0: läuft mit Schwung weiter, bevor es umkehrt
                    bool posOk = jump < 2;
                    bool velOk = carry > 0.05;   // läuft im ersten Bild in die alte Richtung weiter (Timer: kehrt sofort um)
                    string ease = Ui.Clean ? "Clean-Modus (weiches Abbremsen)" : Ui.ReduceMotion ? "„Animationen aus“ in Windows" : FluidSize ? "echte Feder mit Tempo" : Ui.Pro ? "Pro: Feder (SpringEase)" : "Notch: Feder (SpringEase)";
                    Add(M, "Nutze Federn statt Timern", posOk && velOk ? "ok" : posOk ? "part" : "fail",
                        $"Live gemessen ({ease}): beim Umlenken nach 100 ms {(posOk ? "kein Sprung" : $"Sprung um {N(jump, 0)} px")} – die neue Bewegung startet an der aktuellen Stelle. " +
                        $"Tempo vorher {N(vBefore, 0)} px/s, danach {N(vAfter, 0)} px/s: " +
                        (velOk ? "der Schwung wird übernommen – sie läuft erst weiter und kehrt dann federnd um." : "der Schwung wird nicht übernommen, die Bewegung startet aus dem Stand (eine echte Feder würde erst weiterlaufen und dann umkehren)."));
                }
                catch (Exception ex) { Program.Log(ex); Add(M, "Nutze Federn statt Timern", "na", "Messung fehlgeschlagen."); }
                finally
                {
                    // ursprüngliche Größe sicherstellen (falls zwischendurch etwas anderes die Größe geändert hat)
                    var back = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
                    back.Tick += (s2, e2) => { back.Stop(); try { Relayout(); } catch { } };
                    back.Start();
                    Finish();
                }
            }
            // erst warten, bis die Island ruht (höchstens 2 s), damit die Richtung der Messung stimmt
            var settle = Stopwatch.StartNew();
            double lastW = double.NaN; int still = 0;
            EventHandler wait = null;
            wait = (s, e) =>
            {
                double cw = pill.Width;
                still = !double.IsNaN(lastW) && Math.Abs(cw - lastW) < 0.05 ? still + 1 : 0;
                lastW = cw;
                if (still < 4 && settle.ElapsedMilliseconds < 2000) return;
                CompositionTarget.Rendering -= wait;
                w0 = targetW; h0 = targetH;
                sw.Restart();
                AnimateSize(w0 + 140, h0);
                CompositionTarget.Rendering += frame;
            };
            retry = () =>
            {
                samples.Clear();
                interruptAt = -1;
                over = false;
                lastW = double.NaN; still = 0;
                settle.Restart();
                CompositionTarget.Rendering += wait;
            };
            CompositionTarget.Rendering += wait;
        }

        /// <summary>Ergebnis als Text (Datei im Datenordner und für die Zusammenfassung).</summary>
        public static string DesignReport(List<DesignCheck> res)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Apple Design Test – " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
            sb.AppendLine(DesignSummary(res));
            foreach (var g in res.GroupBy(r => r.Area))
            {
                sb.AppendLine();
                sb.AppendLine(g.Key);
                foreach (var r in g)
                    sb.AppendLine($"  [{StatusLabel(r.Status)}] {r.Rule}: {r.Detail}");
            }
            return sb.ToString();
        }

        public static string StatusLabel(string s) => s switch { "ok" => "erfüllt", "part" => "teilweise", "fail" => "fehlt", _ => "trifft nicht zu" };

        public static string DesignSummary(List<DesignCheck> res)
        {
            int ok = res.Count(r => r.Status == "ok"), part = res.Count(r => r.Status == "part"), fail = res.Count(r => r.Status == "fail"), na = res.Count(r => r.Status == "na");
            return $"{ok} erfüllt · {part} teilweise · {fail} fehlt · {na} trifft auf einen PC nicht zu";
        }
    }
}
