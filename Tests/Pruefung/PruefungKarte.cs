using System;
using System.Collections.Generic;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland.Pruefung
{
    /// <summary>Karte als Uhr (Services/Kartenrand.cs), Ausfalten beim Drüberfahren (Services/Drueberfahren.cs) und Lichter je Anlass (Services/Randlichter.cs).</summary>
    static partial class Pruefung
    {
        static RimPin Pin(string kind, DateTime at, string text = "") => new RimPin { Kind = kind, At = at, Text = text };

        static void RimRulesTest()
        {
            // ---- Uhr: Winkel und zurück ----
            Near("3 Uhr sitzt rechts", 90, Rim.Angle(180, 12), .001);
            Near("15 Uhr auch", 90, Rim.Angle(900, 12), .001);
            Near("24 Stunden: Mittag oben", 0, Rim.Angle(720, 24), .001);
            Near("24 Stunden: Mitternacht unten", 180, Rim.Angle(0, 24), .001);
            var wrong = new List<string>();
            foreach (int hours in Rim.Spans)
                for (int now = 0; now < 1440; now += 37)
                    for (int a = 0; a < 360; a += 5)
                    {
                        int m = Rim.At(a, now, hours);
                        double off = Math.Abs(Rim.Angle(m, hours) - a); off = Math.Min(off, 360 - off);
                        if (m <= now || m > now + Rim.Round(hours) + 5 || m % 5 != 0 || off > 1.3) wrong.Add($"{hours} h, {now}, {a}° → {m}");
                    }
            Same("Klick auf den Rand trifft die nächste Uhrzeit dort", "", string.Join("; ", wrong.Take(3)));
            Near("Abstand über die Zwölf hinweg", 10, Rim.Apart(715, 735, 12), .001);

            // ---- Auswahl ----
            var t = new DateTime(2026, 3, 4, 14, 0, 0);
            var all = new[] { Pin("sonne", t.AddHours(4)), Pin("termin", t.AddMinutes(28), "Zahnarzt"), Pin("regen", t.AddHours(7)), Pin("termin", t.AddMinutes(-5)), Pin("eigen", t.AddHours(8)), Pin("akku", t.AddMinutes(28)) };
            var look = new MapRim();
            Same("Nach Uhrzeit, Termin vor Akku, Vergangenes fehlt", "termin akku sonne regen eigen", string.Join(" ", Rim.Pick(all, look, t).Select(p => p.Kind)));
            look.Hours = 6;
            Same("6 Stunden: eigene Merker bleiben trotzdem", "termin akku sonne eigen", string.Join(" ", Rim.Pick(all, look, t).Select(p => p.Kind)));
            look.Hidden.Add("akku");
            Ok("Ausgeschaltete Art fehlt", Rim.Pick(all, look, t).All(p => p.Kind != "akku"));
            look.On = false;
            Same("Rand aus: keine Pins", 0, Rim.Pick(all, look, t).Count);
            Same("Nie mehr als acht", Rim.Most, Rim.Pick(Enumerable.Range(1, 20).Select(i => Pin("termin", t.AddMinutes(i * 9))), new MapRim(), t).Count);
            Same("Dichte Pins rücken abwechselnd nach innen", "False True False True False", string.Join(" ", Rim.Inner(new double[] { 600, 610, 620, 630, 720 }, 12)));

            // ---- Texte ----
            Same("Text: gleich", "gleich", Rim.In(0));
            Same("Text: Minuten", "in 28 Min.", Rim.In(27.4));
            Same("Text: volle Stunden", "in 2 Std.", Rim.In(120));
            Same("Text: Stunden und Minuten", "in 2 Std. 5 Min.", Rim.In(125));
            Same("Uhrzeit nach Mitternacht", "0:05", Rim.Clock(1445));
            var next = all[1];
            Same("Karte: Dauer", "in 28 Min.", Rim.Note("in", next, t));
            Same("Karte: Uhrzeit", "14:28 Uhr", Rim.Note("time", next, t));
            Same("Karte: Name", "Zahnarzt", Rim.Note("name", next, t));
            Same("Karte: aus", "", Rim.Note("off", next, t));
            Same("Karte: nichts da", "nichts in Sicht", Rim.Note("in", null, t));

            // ---- Puls ----
            look = new MapRim();
            Same("Puls vor dem Termin", "Zahnarzt", Rim.Beats(Rim.Pick(all, look, t), look, t)?.Text);
            Ok("Zu früh: Ruhe", Rim.Beats(new[] { Pin("termin", t.AddMinutes(31)) }, look, t) == null);
            Ok("Akku allein pulsiert nicht", Rim.Beats(new[] { Pin("akku", t.AddMinutes(5)) }, look, t) == null);
            look.PulseAll = true;
            Ok("… außer bei „Allen Pins“", Rim.Beats(new[] { Pin("akku", t.AddMinutes(5)) }, look, t) != null);
            look.Pulse = "off";
            Ok("Puls aus", Rim.Beats(all, look, t) == null);
            bool faster = true; double lastBeat = 99, lastPause = 999;
            foreach (double left in new[] { 30, 20, 10, 5, 2.0 }) { double n = Rim.Near(left, 30), b = Rim.Beat(n), p = Rim.Pause(n, "soft"); faster &= n >= 0 && n <= 1 && b < lastBeat && p < lastPause && p >= b * 2; lastBeat = b; lastPause = p; }
            Ok("Je näher, desto schneller, und dazwischen bleibt Ruhe", faster);

            // ---- Blättern ----
            look = new MapRim();
            var turn = Rim.Turn(look, "tag", "wetter", "musik", "timer");
            Same("Leeres und Abgewähltes wird übersprungen", "tag akku system", string.Join(" ", turn));
            Same("Vorwärts über das Ende", "tag", Rim.Next(turn, "system", 1));
            Same("Rückwärts über den Anfang", "system", Rim.Next(turn, "tag", -1));
            Ok("Was gerade zu sehen ist, bleibt immer dabei", Rim.Turn(look, "welt").Contains("welt"));

            // ---- Merker ----
            var marks = new[] { new MapMark { At = t.AddMinutes(4) }, new MapMark { At = t.AddHours(-9) }, null, new MapMark { At = t } };
            Same("Fällig: verpasste zuerst", 2, Rim.Due(marks, 0, t).Count);
            Same("5 Minuten vorher: auch der nächste", 3, Rim.Due(marks, 5, t).Count);
            Same("Merker: jetzt", "Jetzt, 14:00 Uhr", Rim.DueText(t, t));
            Same("Merker: gleich", "in 5 Min., um 14:05 Uhr", Rim.DueText(t.AddMinutes(5), t));
            Same("Merker: gestern verpasst", "Verpasst: gestern 5:00 Uhr", Rim.DueText(t.AddHours(-33), t));

            // ---- Kaputte Datei ----
            var broken = new MapRim { Hours = 7, Ticks = "x", Note = null, Size = "riesig", Pulse = "?", PulseFrom = -1, Click = null, Early = 99, Hidden = null, Colors = null, SkipFaces = null, Wheel = new List<string> { "timer", "timer", null, "lock" } };
            broken.Fix();
            Ok("Kaputte Werte gelten als Standard", broken.Hours == 12 && broken.Ticks == "lines" && broken.Note == "in" && broken.Size == "normal" && broken.Pulse == "soft" && broken.PulseFrom == 30 && broken.Click == "page" && broken.Early == 0 && broken.Hidden != null && broken.Colors != null && broken.SkipFaces != null);
            Ok("Schnellrad hat immer acht verschiedene Felder", broken.Wheel.Count == 8 && broken.Wheel.Distinct().Count() == 8 && broken.Wheel[0] == "timer" && broken.Wheel[1] == "lock");
            Ok("Jedes Feld der Grundauswahl gibt es als Kachel", Rim.WheelStart.All(k => DashTiles.All.Any(x => x.Key == k)));
            Ok("Jeder Inhalt beim Blättern ist einer der Karte", Rim.Faces.All(f => Wahl.Karten.Any(k => k.Key == f)));
        }

        /// <summary>Pins, Mitte, Merker und Schnellrad auf der gezeichneten Startseite, mit der Maus durchgespielt.</summary>
        static void RimMouseTest()
        {
            var faults = new List<string>();
            var bad = OnUi(() =>
            {
                foreach (var (key, neu) in new (string, Func<Spiel>)[] { ("wild", () => new Botw()), ("himmel", () => new Totk()) })
                    foreach (int hours in Rim.Spans)
                    {
                        var day = new DateTime(2026, 3, 4); var d = Daten.Beispiel(); d.Jetzt = day.AddHours(14); d.Pins.Clear();
                        d.Pins.Add(new RimPin { Kind = "termin", At = day.AddHours(16), Text = "Zahnarzt", Go = "s:calendar" });
                        d.Pins.Add(new RimPin { Kind = "eigen", At = day.AddHours(18.5), Text = "Pizza", Icon = "stern" });
                        int wheel = 0; d.Rad.Clear(); for (int i = 0; i < 8; i++) d.Rad.Add(new Feld { T = "Feld " + i, Z = "uhr", Tipp = () => wheel++ });
                        var look = new MapRim { Hours = hours };
                        DateTime? set = null, gone = null; string face = null;
                        var isl = new Insel(neu(), d, new Wahl { Welt = GameWorlds.Of(key)[0].Key, Karte = "tag", Rand = look }, true) { MerkerNeu = at => set = at, MerkerWeg = at => gone = at, KarteZeigt = f => face = f };
                        void Steps(double sec) { for (double s = 0; s < sec; s += .1) { isl.Schritt(.1); isl.Bild(); } }
                        isl.Gehe("start", false, null); Steps(2);
                        var rim = isl.Spiel.Rand;
                        string where = key + "/" + hours + ": ";
                        if (rim == null || !rim.An) { faults.Add(where + "kein Rand"); continue; }
                        var (cx, cy, r) = rim.Mitte;
                        System.Windows.Point At(double min) { double a = Rim.Angle(min, hours) * Math.PI / 180; return new System.Windows.Point(cx + Math.Sin(a) * r * .92, cy - Math.Cos(a) * r * .92); }
                        string Tap(System.Windows.Point p) { isl.Bewege(p); isl.Klicke(p, out var go); Steps(.1); return go; }
                        if (Tap(At(16 * 60)) != "s:calendar") faults.Add(where + "Pin öffnet seine Seite nicht");
                        if (set != null) faults.Add(where + "Pin setzt einen Merker");
                        int free = 20 * 60 + 15; Tap(At(free));
                        if (set is not DateTime s1 || Math.Abs((s1 - day).TotalMinutes % Rim.Round(hours) - free % Rim.Round(hours)) > 5) faults.Add(where + "Merker bei " + set);
                        isl.Bewege(At(18.5 * 60)); isl.Rechtsklick(At(18.5 * 60));
                        if (gone != day.AddHours(18.5)) faults.Add(where + "Rechtsklick löscht nicht: " + gone);
                        if (Tap(new System.Windows.Point(cx, cy)) != "s:calendar") faults.Add(where + "Mitte öffnet die Seite nicht");
                        isl.Bewege(new System.Windows.Point(cx, cy)); isl.Rolle(new System.Windows.Point(cx, cy), -120);
                        if (face == null || face == "tag") faults.Add(where + "Mausrad blättert nicht");
                        look.Marks = false; set = null; Tap(At(free)); if (set != null) faults.Add(where + "Merker trotz Schalter");
                        look.Click = "wheel"; Tap(new System.Windows.Point(cx, cy)); Steps(.6);
                        if (!rim.RadOffen) { faults.Add(where + "Schnellrad geht nicht auf"); continue; }
                        Tap(new System.Windows.Point(cx, cy)); Steps(.6);
                        if (wheel != 0 || rim.RadOffen) faults.Add(where + "Doppelklick wählt ein Feld aus");
                        Tap(new System.Windows.Point(cx, cy)); Steps(.6);
                        double w = isl.W.V / 2, h = isl.H.V / 2; Tap(new System.Windows.Point(w + 70, h)); Steps(.6);
                        if (wheel != 1 || rim.RadOffen) faults.Add(where + "Schnellrad: " + wheel + " Treffer, offen " + rim.RadOffen);
                    }
            });
            Ok("Karte mit der Maus", bad == null, bad?.ToString());
            Same("Pins, Merker, Mausrad und Schnellrad", "", string.Join("; ", faults));
        }

        static void PeekTest()
        {
            Same("Ausfalten: Standard", 1, Peek.LevelOf(new Settings().PeekLevel));
            Same("Ausfalten: aus", 0, Peek.LevelOf("off"));
            Same("Ausfalten: Unbekanntes", 1, Peek.LevelOf("quatsch"));
            Ok("Wartezeiten werden länger", Peek.Wait("now") == 0 && Peek.Wait("short") > 0 && Peek.Wait("long") > Peek.Wait("short"));
            Same("Zeile: Standard ist der Termin", "termin", Peek.LineOf(null));
            Same("Akku: entlädt", "noch 4 Std.", Peek.Battery(false, TimeSpan.FromHours(4.2), null));
            Same("Akku: lädt", "voll in 50 Min.", Peek.Battery(true, null, TimeSpan.FromMinutes(50)));
            Same("Akku: lädt, Dauer unbekannt", "lädt", Peek.Battery(true, null, null));
            Same("Akku: nichts bekannt", "", Peek.Battery(false, null, null));
            var t = new DateTime(2026, 3, 4, 14, 10, 0);
            (DateTime, int)[] Hours(params int[] codes) => codes.Select((c, i) => (t.Date.AddHours(14 + i), c)).ToArray();
            Same("Wetter: Regen kommt", "Regen ab 16 Uhr", Peek.Change(1, Hours(1, 2, 61, 61), t));
            Same("Wetter: wird trocken", "trocken ab 17 Uhr", Peek.Change(61, Hours(61, 63, 80, 3), t));
            Same("Wetter: bleibt so", "", Peek.Change(1, Hours(1, 2, 3, 1), t));
        }

        static void LightWhyTest()
        {
            Same("Nachricht", "message", Lights.WhyOf("message", false, false));
            Same("Claude fertig", "done", Lights.WhyOf("claude", false, false));
            Same("Claude wartet", "ask", Lights.WhyOf("claude", false, true));
            Same("Rot geht vor", "error", Lights.WhyOf("message", true, true));
            Same("Anderes ohne Anlass", null, Lights.WhyOf("bluetooth", false, false));
            var l = new LightLook();
            foreach (var g in GameStyles.All.Where(x => x.Shrine))
                Ok(g.Title + ": überall das eigene Umlauflicht", Lights.Occasions.All(o => Lights.Pick(l, o.Key, g.Key) == Lights.Round));
            foreach (var g in GameStyles.All.Where(x => !x.Shrine))
                Same(g.Title + ": jeder Anlass hat sein Licht", 4, Lights.Occasions.Select(o => Lights.Pick(l, o.Key, g.Key)).Where(Lights.IsSpecial).Distinct().Count());
            Same("Ohne Anlass: Rundlauf", Lights.Round, Lights.Pick(l, null, "wild"));
            Same("Schwarze Island: von selbst", "", Lights.Pick(l, "message", null));
            l.Kind = "sparks";
            Same("Allgemeine Art gilt überall", "sparks", Lights.Pick(l, "message", "wild"));
            l.When = new Dictionary<string, string> { ["message"] = "spirale", ["ask"] = "gibtsnicht" };
            Same("Eigene Wahl für einen Anlass geht vor", "spirale", Lights.Pick(l, "message", "wild"));
            Same("Unbekannte Wahl zählt nicht", "sparks", Lights.Pick(l, "ask", "wild"));
            Ok("Stärke wächst", Lights.PowerOf(new LightLook { Power = "soft" }) < Lights.PowerOf(new LightLook()) && Lights.PowerOf(new LightLook()) < Lights.PowerOf(new LightLook { Power = "strong" }));
            Same("Jede Art nur einmal", Lights.Choices.Length, Lights.Choices.Select(c => c.Key).Distinct().Count());

            // Freie Lichter: laufen nur, wenn man sie aussucht, dann überall
            var free = Lights.Special.Where(x => x.Game == "").Select(x => x.Key).ToArray();
            Same("Fünf freie Lichter", 5, free.Length);
            Ok("Kein freies Licht von selbst", GameStyles.All.Select(g => g.Key).Append(null).All(g => Lights.Occasions.Select(o => o.Key).Append(null).All(o => !Lights.IsFree(Lights.Pick(new LightLook(), o, g)))));
            foreach (var key in free)
            {
                var own = new LightLook { When = new Dictionary<string, string> { ["done"] = key } };
                Ok("Freies Licht wählbar: " + key, Lights.Pick(own, "done", "wild") == key && Lights.Pick(own, "done", null) == key && Lights.Pick(own, "message", null) == "");
            }

            // Die vier Kräfte und ihr Schwur: laufen nur auf Wunsch
            var five = Lights.Special.Where(x => x.Game == "wild" && x.Why == "").Select(x => x.Key).ToArray();
            Same("Vier Kräfte und der Schwur", "quellteich steilflug felshuelle donnerschlag schwur", string.Join(" ", five));
            var whys = Lights.Occasions.Concat(Lights.More).Select(o => o.Key).ToArray();
            Ok("Keine Kraft von selbst", GameStyles.All.Select(g => g.Key).Append(null).All(g => whys.Append(null).All(o => !five.Contains(Lights.Pick(new LightLook(), o, g)))));
            Same("Kräfte einsetzen: jede genau einmal", five.Length, Lights.Champions.Select(x => x.Kind).Distinct().Count(five.Contains));
            Ok("Kräfte einsetzen: nur bekannte Anlässe, keiner doppelt", Lights.Champions.All(x => whys.Contains(x.Why)) && Lights.Champions.Select(x => x.Why).Distinct().Count() == Lights.Champions.Length);
            Same("Akku voll ohne Wahl: wie bisher", "", Lights.Pick(new LightLook(), Lights.Full, null));
            var mine = new LightLook(); Ok("Modus: ohne Wahl kein Licht", !Lights.HasOwn(mine, Lights.Quiet));
            mine.When[Lights.Quiet] = "felshuelle"; Ok("Modus: mit Wahl Felshülle, auch ohne Layout", Lights.HasOwn(mine, Lights.Quiet) && Lights.Pick(mine, Lights.Quiet, null) == "felshuelle");
            mine.When[Lights.Quiet] = "gibtsnicht"; Ok("Modus: Unbekanntes zählt nicht", !Lights.HasOwn(mine, Lights.Quiet));
            LightRunTest();
        }

        /// <summary>Jedes Licht läuft einmal ganz durch, an der Island und am kleinen Kreis, und räumt danach auf.</summary>
        static void LightRunTest()
        {
            var bad = OnUi(LightRuns);
            Ok("Lichter: kein Fehler beim Zeichnen", bad == null, bad?.Message);
        }
        static void LightRuns()
        {
            foreach (var x in Lights.Special)
                foreach (bool ring in new[] { false, true })
                {
                    string what = x.Name + (ring ? " am Kreis" : " an der Island");
                    var isl = new Zelda.Insel(new Zelda.Botw(), Zelda.Daten.Beispiel(), new Zelda.Wahl(), false, "ruhe", ring);
                    var front = isl.G(isl.Wurzel); var back = isl.G(isl.Wurzel);
                    double w = ring ? 34 : 210, h = ring ? 34 : 38; bool ended = false; string fault = "";
                    double mx = 0, my = 0, turn = 0, far = 0;
                    var at = new Zelda.Scheinort { Vorne = front, Hinten = back, W = () => w, H = () => h, Rand = () => Wegtafel.Pill(w, h, h / 2, 1), Klein = ring };
                    if (!ring) { at.Flug = 1; at.Bewege = (x1, y1, g1) => { mx = x1; my = y1; turn = g1; far = Math.Max(far, Math.Abs(y1)); }; }
                    try
                    {
                        Ok("Bekannt: " + what, Zelda.Schein.Los(isl, x.Key, at, "botw", null, null, null, 1, 1, false, () => ended = true) != null);
                        for (int i = 0; i < 260 && !ended; i++) { if (i == 40) w += ring ? 0 : 60; isl.Schritt(1 / 60.0); isl.Bild(); Zelda.Kn.Fertig(); }
                    }
                    catch (Exception ex) { fault = ex.GetType().Name + " " + ex.Message; }
                    Ok("Läuft durch und endet: " + what, fault == "" && ended, fault);
                    Ok("Am Ende wieder am Platz: " + what, Math.Abs(mx) + Math.Abs(my) + Math.Abs(turn) < 0.6, $"{mx} {my} {turn}");
                    if (x.Key == "steilflug" && !ring) Ok("Steilflug: verlässt den Bildschirm nach oben", far > h + 20, far);
                }
        }
    }
}
