using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland.Pruefung
{
    /// <summary>Prüfungen für das Claude-Büro am Bildschirmrand (Services/BueroKlappe.cs) und die Figuren (Effekte/PixelBuero.cs).</summary>
    static partial class Pruefung
    {
        static void OfficeFold()
        {
            var t = new DateTime(2026, 12, 22, 20, 0, 0);
            string[] none = { }, web = { "web" };
            // Läuft die Zeit in Zehntelsekunden weiter, wie im echten Fenster
            void Go(OfficeFolding f, double secs, bool over, string[] ask, bool presenting = false) { for (double s = 0; s < secs - 0.001; s += 0.1) { t = t.AddSeconds(0.1); f.Step(t, over, ask, presenting); } }

            var a = new OfficeFolding();
            Go(a, 5, false, none);
            Ok("am Anfang eingeklappt", !a.Open);
            Go(a, 0.1, true, none);
            Ok("die Maus streift nur vorbei: bleibt zu", !a.Open);
            Go(a, 0.3, true, none);
            Ok("Maus auf den Köpfen: klappt auf", a.Open);
            Go(a, 60, true, none);
            Ok("bleibt offen, solange die Maus da ist", a.Open);
            Go(a, 0.4, false, none);
            Ok("kurz daneben: noch offen", a.Open);
            Go(a, 0.6, false, none);
            Ok("Maus weg: klappt zu", !a.Open);

            Go(a, 0.1, false, web);
            Ok("neue Frage: klappt sofort auf", a.Open);
            Go(a, 15, false, web);
            Ok("Frage noch offen: bleibt eine Weile stehen", a.Open);
            Go(a, 10, false, web);
            Ok("niemand reagiert: klappt wieder ein", !a.Open);
            Go(a, 30, false, web);
            Ok("dieselbe Frage klappt es nicht noch einmal auf", !a.Open);
            Go(a, 0.1, false, new[] { "web", "api" });
            Ok("eine zweite Frage schon", a.Open);
            Go(a, 0.1, false, none);
            Go(a, 1.5, false, none);
            Ok("beantwortet: man sieht ihn noch zurückgehen", a.Open);
            Go(a, 2, false, none);
            Ok("dann klappt es zu", !a.Open);

            Go(a, 0.5, true, none);
            Go(a, 30, false, none, true);
            Ok("beim Präsentieren bleibt es offen", a.Open);
            Go(a, 1, false, none);
            Ok("danach nicht mehr", !a.Open);

            Go(a, 0.5, true, none);
            a.Set(false, t);
            Go(a, 5, true, none);
            Ok("von Hand zugeklappt: Maus liegt noch drauf, bleibt zu", !a.Open);
            Go(a, 0.5, false, none);
            Go(a, 0.5, true, none);
            Ok("Maus kommt neu: wieder auf", a.Open);
            Go(a, 2, false, none);
            a.Set(true, t);
            Go(a, 3, false, none);
            Ok("von Hand aufgeklappt: bleibt kurz stehen", a.Open);

            var quiet = new OfficeFolding { OpenOnAsk = false };
            Go(quiet, 3, false, web);
            Ok("Ausklappen bei Fragen ist aus: bleibt zu", !quiet.Open);

            var fix = new OfficeFolding { AutoFold = false };
            Go(fix, 1, false, none);
            Ok("Einklappen ist aus: immer offen", fix.Open);
            fix.Set(false, t);
            Go(fix, 5, false, none);
            Ok("lässt sich trotzdem von Hand zuklappen", !fix.Open);
            Go(fix, 0.2, false, web);
            Ok("eine Frage öffnet es wieder", fix.Open);
        }

        /// <summary>Die Figuren im Büro (Effekte/PixelBuero.cs, ohne Oberfläche): kommt jeder an seinen Platz, egal wann etwas dazwischenkommt?</summary>
        static void OfficeFigures()
        {
            const double Frame = 1 / 12.0;
            OfficePerson P(string id, string boss = null, int helpers = 0) => new OfficePerson { Id = id, Name = id, BossId = boss, Helpers = helpers, State = OfficeState.Working, Act = "Arbeitet", Ask = "Darf ich?", Since = DateTime.Now };
            List<OfficePerson> Cast() => new List<OfficePerson> { P("web"), P("note"), P("api"), P("game", helpers: 3), P("g1", "game"), P("g2", "game"), P("g3", "game"), P("app", helpers: 2), P("s1", "app"), P("s2", "app") };
            var nobody = new List<OfficePerson>();
            void Go(PixelOffice o, List<OfficePerson> people, double secs) { for (double t = 0; t < secs; t += Frame) { o.SetPeople(people); o.Step(Frame); } }
            // Wie viele Bilder nach dem Aufbruch es dauert, bis alle wieder da sind, ist egal – ankommen müssen sie
            bool Seated(PixelOffice o, List<OfficePerson> people)
            {
                for (int s = 0; s < 90; s++) { Go(o, people, 1); if (o.Report().Split(" sitzt").Length - 1 == people.Count) return true; }
                return false;
            }

            // Zuerst, denn ein einmal vergebenes Gesicht behält jeder
            var faces = new PixelOffice(true);
            Go(faces, Cast(), 1);
            Same("zehn Leute, zehn verschiedene Gesichter", 10, faces.Report().Split("(Gesicht ").Skip(1).Select(x => x.Split(')')[0]).Distinct().Count());

            string stuck = "";
            for (int frames = 1; frames < 170; frames++)
            {
                var o = new PixelOffice(true);
                var cast = new List<OfficePerson> { P("web"), P("game", helpers: 1), P("g1", "game") };
                Go(o, cast, 0.5);
                for (int i = 0; i < frames; i++) { o.SetPeople(nobody); o.Step(Frame); }
                if (!Seated(o, cast)) stuck += " " + frames;
            }
            Same("alle gehen und kommen wieder, zu jedem Zeitpunkt: niemand bleibt vor dem Aufzug stehen", "", stuck);

            string bad = "";
            foreach (bool vertical in new[] { true, false })
                for (int seed = 0; seed < 4; seed++)
                {
                    var z = new Random(seed);
                    var o = new PixelOffice(vertical) { MaxLength = vertical ? 200 : 340 };
                    var all = Cast();
                    var here = new List<OfficePerson>(all);
                    try
                    {
                        for (int i = 0; i < 400; i++)
                        {
                            var p = all[z.Next(all.Count)];
                            if (z.Next(3) == 0) { if (!here.Remove(p)) here.Add(p); }
                            else p.State = (OfficeState)z.Next(4);
                            if (z.Next(9) == 0) here = z.Next(2) == 0 ? new List<OfficePerson>() : new List<OfficePerson>(all);
                            if (z.Next(6) == 0) o.Scroll(z.Next(2) == 0 ? 14 : -14);
                            for (int k = z.Next(12); k >= 0; k--) { o.SetPeople(here); o.Step(z.Next(9) == 0 ? 0.3 : Frame); o.Draw(false); }
                        }
                        foreach (var p in all) p.State = OfficeState.Working;
                        if (!Seated(o, all)) bad += " hängt:" + seed;
                    }
                    catch (Exception ex) { bad += " " + ex.GetType().Name + ":" + seed; }
                }
            Same("viele Wechsel durcheinander, auch beim Rollen: kein Fehler, am Ende sitzt jeder", "", bad);
        }

        /// <summary>Größe der Seite in der Insel (Services/BueroSeite.cs) und der Umzug alter Einstellungen.</summary>
        static void OfficeSize()
        {
            foreach (double px in new[] { 0.8, 1, 1.25, 1.33, 1.5 })
            {
                string at = " (Pixel " + px + ")";
                double before = 99;
                bool sharp = true, fits = true, shrinks = true, readable = true, round = true, box = true;
                for (int full = 100; full <= 900; full += 7)
                {
                    var (u, len) = OfficePage.Zoom(px, 1100, full);
                    sharp &= Math.Abs(u / px - Math.Round(u / px)) < 0.001;
                    readable &= u >= 1.99;
                    shrinks &= u <= before + 0.001;
                    fits &= len * u <= 1100.01 && (full * u <= 1100 ? len >= full : u < 2 + px);   // passt nicht alles, ist es schon so klein wie erlaubt
                    round &= (OfficePage.High(u, 0, 0) - OfficePage.Rows * u) >= 29.9 && OfficePage.High(u, 0, 0) >= (OfficePage.Rows + OfficePage.Front) * u - 0.01;
                    box &= OfficePage.Box(px, u) <= u + 0.001 && OfficePage.Box(px, u) >= 1.99;
                    before = u;
                }
                Ok("Kunst-Pixel liegen genau auf Bildschirm-Pixeln" + at, sharp);
                Ok("Schrift bleibt lesbar" + at, readable && box);
                Ok("mehr Räume, nie größere Pixel" + at, shrinks);
                Ok("alles passt, sonst wird geblättert" + at, fits);
                Ok("Namen bleiben aus den runden Ecken" + at, round);
            }
            Ok("nur dein Büro: Seite nicht höher als die anderen", OfficePage.High(OfficePage.Zoom(1.25, 1100, 107).Unit, 0, 0) <= 246);
            Same("der Kasten passt auf die Seite", 262.0, OfficePage.High(2.5, 250, 0));
            Same("neben dem Kratzbaum so hoch wie alle Seiten", 240.0, OfficePage.High(2.5, 0, 240));

            // Wer das Büro bisher am Bildschirmrand hatte, bekommt es als Seite in die Insel, einmal und an die richtige Stelle
            void Write(string text) => System.IO.File.WriteAllText(System.IO.Path.Combine(Environment.GetEnvironmentVariable("INSEL_DATEN"), "einstellungen.json"), text);
            string Order(Settings x) => string.Join(",", x.Pages.Where(p => p == "dashboard" || p == "github" || p == "office" || p == "weather"));
            Write("{\"IntroSeen\":true,\"PagesVersion\":11,\"OfficeDock\":\"right\",\"Pages\":[\"dashboard\",\"github\",\"weather\"]}");
            var o = Settings.Load();
            Same("Seite kommt hinter GitHub", "dashboard,github,office,weather", Order(o));
            Same("Fenster am Rand ist aus", "off", o.OfficeDock);
            Ok("Antippen öffnet das Büro", o.OfficeOnTap);
            o.Pages.Remove("office"); o.OfficeDock = "left"; o.Save();
            o = Settings.Load();
            Same("wer die Seite wegnimmt, bekommt sie nicht zurück", "dashboard,github,weather", Order(o));
            Same("wer das Fenster will, behält es", "left", o.OfficeDock);
        }
    }
}
