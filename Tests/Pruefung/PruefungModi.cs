using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland.Pruefung
{
    static partial class Pruefung
    {
        static ModeHint Msg(string app, string who) => new ModeHint { Category = "message", App = app, Sender = who };
        static IslandMode ModeOf(Settings s, string key) => ModeRules.Find(s, key);

        /// <summary>Modi: was durchkommt, Zeitfenster, Auswahl, von selbst starten.</summary>
        static void ModesTest()
        {
            var s = Settings.Fix(new Settings());
            Same("Acht Modi zum Start", 8, s.Modes.Count);
            Ok("Am Anfang startet keiner von selbst", s.Modes.All(m => !m.AutoTime && !m.AutoApps && !m.AutoCalendar && m.Full == ""));
            Ok("Alle Zeichen und Farben gültig", s.Modes.All(m => ModeRules.Icons.Contains(m.Icon) && m.Color.Length == 7));

            // Was kommt durch?
            var work = ModeOf(s, "arbeit");
            Ok("Kein Modus hält nichts zurück", !ModeRules.Holds(null, Msg("WhatsApp", "Mia")));
            Ok("Arbeiten: WhatsApp wartet", ModeRules.Holds(work, Msg("WhatsApp", "Mia")));
            Ok("Arbeiten: Teams kommt durch", !ModeRules.Holds(work, Msg("Microsoft Teams", "Paul")));
            work.People.Add("Mia");
            Ok("Eingetragene Person kommt durch", !ModeRules.Holds(work, Msg("WhatsApp", "Mia Beispiel")));
            Ok("Gruppe: Name vor dem Doppelpunkt zählt", !ModeRules.Holds(work, Msg("WhatsApp", "Klasse\nmia")));
            Ok("„Miami“ ist nicht Mia", ModeRules.Holds(work, Msg("WhatsApp", "Miami Beach")));
            foreach (var m in s.Modes)
            {
                Ok(m.Name + ": eigene Meldungen, Akku fast leer kommen immer", !ModeRules.Holds(m, new ModeHint { Category = "other", Always = true }));
                Ok(m.Name + ": Timer-Ende kommt immer", !ModeRules.Holds(m, new ModeHint { Category = "timer" }));
                Ok(m.Name + ": Text zu „Durch kommt“", ModeRules.Through(m).Length > 3 && ModeRules.Look(m).Length > 3);
            }
            var call = new ModeHint { Category = "call", Call = true, App = "WhatsApp", Sender = "Paul" };
            Ok("Nicht stören: Anrufe klingeln", !ModeRules.Holds(ModeOf(s, "still"), call));
            Ok("Film: auch Anrufe warten", ModeRules.Holds(ModeOf(s, "film"), call));
            var sleep = ModeOf(s, "schlaf");
            Ok("Schlafen ohne Personen: lieber jeder Anruf als keiner", !ModeRules.Holds(sleep, call));
            sleep.People.Add("Papa");
            Ok("Schlafen mit Personen: fremder Anruf wartet", ModeRules.Holds(sleep, call));
            Ok("Schlafen: Papa klingelt", !ModeRules.Holds(sleep, new ModeHint { Category = "call", Call = true, Sender = "Papa" }));
            Ok("Claude-Frage: Arbeiten ja, Schlafen nein", !ModeRules.Holds(work, new ModeHint { Category = "claude", Urgent = true }) && ModeRules.Holds(sleep, new ModeHint { Category = "claude", Urgent = true }));
            var free = ModeOf(s, "frei");
            Ok("Freizeit: Freunde ja, Arbeit nein", !ModeRules.Holds(free, Msg("WhatsApp", "Lena")) && ModeRules.Holds(free, Msg("Microsoft Teams", "Chef")) && ModeRules.Holds(free, new ModeHint { Category = "github" }));
            Same("Text: Film", "nur Timer und Akku fast leer", ModeRules.Through(ModeOf(s, "film")));
            Same("Text: Nicht stören", "nur Anrufe", ModeRules.Through(ModeOf(s, "still")));
            Same("Text: Arbeiten nennt Apps und Personen", true, ModeRules.Through(work).Contains("Teams") && ModeRules.Through(work).Contains("Mia"));

            // Zeitfenster (28.12.2026 ist ein Montag)
            var mo = new DateTime(2026, 12, 28);
            work.AutoTime = true;
            Same("Arbeiten Montag 9:00 bis 17:00", mo.AddHours(17), ModeRules.WindowEnd(work, mo.AddHours(9)) ?? DateTime.MinValue);
            Ok("… um 8:59 und 17:00 nicht", ModeRules.WindowEnd(work, mo.AddHours(9).AddMinutes(-1)) == null && ModeRules.WindowEnd(work, mo.AddHours(17)) == null);
            Ok("… am Samstag nicht", ModeRules.WindowEnd(work, mo.AddDays(5).AddHours(10)) == null);
            sleep.AutoTime = true; sleep.Days = new List<int> { 5 };   // nur Freitag auf Samstag
            Same("Über Mitternacht: Samstag 2 Uhr gehört zu Freitag", mo.AddDays(5).AddHours(7), ModeRules.WindowEnd(sleep, mo.AddDays(5).AddHours(2)) ?? DateTime.MinValue);
            Ok("… Freitag 2 Uhr noch nicht, Samstag 23:30 nicht mehr", ModeRules.WindowEnd(sleep, mo.AddDays(4).AddHours(2)) == null && ModeRules.WindowEnd(sleep, mo.AddDays(5).AddHours(23.5)) == null);
            free.AutoTime = true;
            Same("Freizeit: Sonntag den ganzen Tag", mo.AddDays(7), ModeRules.WindowEnd(free, mo.AddDays(6).AddHours(11)) ?? DateTime.MinValue);
            Ok("Uhrzeit lesen", ModeRules.Clock("9:05") == new TimeSpan(9, 5, 0) && ModeRules.Clock(" 23:00 ") == new TimeSpan(23, 0, 0) && ModeRules.Clock("25:00") == null && ModeRules.Clock("abc") == null && ModeRules.Clock(null) == null);

            // Auswahl
            var play = ModeOf(s, "spiel"); play.Full = "game";
            var film = ModeOf(s, "film"); film.Full = "video";
            var learn = ModeOf(s, "lernen"); learn.AutoCalendar = true;
            (string, string) Fit(ModeContext c) { var (m, w) = ModeRules.Pick(s.Modes, c); return (m?.Key, w); }
            var noon = mo.AddHours(12);
            Same("Uhrzeit allein", ("arbeit", "time"), Fit(new ModeContext { Now = noon }));
            Same("Termin geht vor Uhrzeit", ("lernen", "calendar"), Fit(new ModeContext { Now = noon, Events = { "Mathe-Klausur vorbereiten" } }));
            Same("Spiel im Vollbild geht vor allem", ("spiel", "full"), Fit(new ModeContext { Now = noon, Exe = "eldenring", Fullscreen = true, Events = { "Lernen" } }));
            Same("Video im Browser ist ein Film", ("film", "full"), Fit(new ModeContext { Now = noon, Exe = "chrome", Fullscreen = true }));
            Same("Präsentation ist kein Spiel", ("arbeit", "time"), Fit(new ModeContext { Now = noon, Exe = "POWERPNT", Fullscreen = true }));
            play.AutoApps = true; play.StartApps = new List<string> { "steam.exe" };
            Same("App vorne, mit oder ohne .exe", ("spiel", "app"), Fit(new ModeContext { Now = noon, Exe = "Steam" }));
            Ok("Nachts passt nichts", Fit(new ModeContext { Now = mo.AddHours(3) }).Item1 == null);

            // Von selbst starten und beenden
            var auto = new ModeAuto();
            var t = noon;
            string Go(string fit, string why, double sec, bool hand = false) { string got = null; for (double i = 0; i < sec; i++) { t = t.AddSeconds(1); got = auto.Step(fit, why, hand, t) ?? got; } return got; }
            Ok("Ein kurzer Blick startet nichts", Go("spiel", "app", 2) == null);
            Same("Nach drei Sekunden startet er", "spiel", Go("spiel", "app", 3));
            Ok("Kurz woanders: läuft weiter", Go(null, null, 15) == null && Go("spiel", "app", 2) == null);
            Same("Lange weg: endet", "", Go(null, null, 22));
            Same("Uhrzeit: startet", "arbeit", Go("arbeit", "time", 5));
            auto.Stopped("arbeit");
            Ok("Von Hand beendet: bleibt aus", Go("arbeit", "time", 600) == null);
            Go(null, null, 5);
            Same("Beim nächsten Mal startet er wieder", "arbeit", Go("arbeit", "time", 5));
            Ok("Von Hand gewählt geht vor", Go("spiel", "app", 60, true) == null && auto.Running == null);
            Same("Wechsel ohne Lücke", "lernen", Go("lernen", "calendar", 5));

            // Eigene Modi
            var own = ModeRules.Add(s);
            Ok("Eigener Modus mit Schlüssel und Personenliste", own != null && own.Key == "eigen1" && own.People != null && !ModeRules.Standard(own.Key));
            Ok("Zweiter heißt anders", ModeRules.Add(s).Name != own.Name);
            while (ModeRules.Add(s) != null) { }
            Same("Höchstens zwölf", ModeRules.Max, s.Modes.Count);
            ModeRules.Remove(s, own); ModeRules.Remove(s, work);
            Ok("Eigene lassen sich löschen, die acht nicht", !s.Modes.Contains(own) && s.Modes.Contains(work));
            work.Hold.Clear(); work = ModeRules.Reset(s, work);
            Ok("Zurücksetzen: Regeln neu, Personen bleiben", work.Hold.Count == 3 && work.People.Contains("Mia"));
        }

        /// <summary>Fokus und App-Profile werden übernommen, kaputte Dateien stürzen nicht ab, Namen bleiben aus Sicherungen.</summary>
        static void ModesMoveTest()
        {
            var old = new Settings { FocusHold = new List<string> { "message", "device", "quatsch" }, FocusMinutes = 90, ProfilesOn = true };
            old.Profiles = AppProfile.Defaults();
            old.Profiles.First(p => p.Name == "Spielen").On = true;
            old.Profiles.Add(new AppProfile { Name = "Schneiden", On = true, Apps = { "resolve" }, FirstPage = "player", Hold = { "message" } });
            Settings.Fix(old);
            var work = ModeOf(old, "arbeit");
            Ok("Fokus wird zu „Arbeiten“", work.Minutes == 90 && work.Hold.SequenceEqual(new[] { "message", "device" }));
            var play = ModeOf(old, "spiel");
            Ok("Profil „Spielen“ startet weiter von selbst", play.AutoApps && play.StartApps.Contains("steam"));
            var cut = old.Modes.FirstOrDefault(m => m.Name == "Schneiden");
            Ok("Eigenes Profil wird ein eigener Modus", cut != null && cut.AutoApps && cut.FirstPage == "player" && cut.Hold.SequenceEqual(new[] { "message" }));
            Ok("Nie benutzte Vorschläge fallen weg", old.Modes.Count == 9);
            old.Modes.Remove(cut); work.Minutes = 10;
            Settings.Fix(old);
            Ok("Nur einmal: eigene Änderungen bleiben", old.Modes.Count == 8 && ModeOf(old, "arbeit").Minutes == 10);

            var off = new Settings { ProfilesOn = false };
            off.Profiles.First(p => p.Name == "Coding").On = true;
            Settings.Fix(off);
            Ok("Ausgeschaltetes Profil startet nichts", off.Modes.All(m => !m.AutoApps) && off.Modes.Any(m => m.Name == "Coding"));

            var bad = System.Text.Json.JsonSerializer.Deserialize<Settings>("{\"ModesVersion\":1,\"ModePeople\":null,\"LastMode\":null,\"Modes\":[null,{\"Key\":\"\"},{\"Key\":\"arbeit\",\"Name\":null,\"Icon\":\"x\",\"Color\":\"rot\",\"Hold\":null,\"Apps\":null,\"Days\":[0,3,9],\"From\":\"99\",\"Calls\":\"?\",\"Minutes\":-5}]}");
            Settings.Fix(bad);
            var w = ModeOf(bad, "arbeit");
            Ok("Kaputte Modi werden repariert", bad.Modes.Count == 8 && w.Name == "Arbeiten" && w.Color.StartsWith("#") && w.Hold != null && w.Days.SequenceEqual(new[] { 3 }) && w.From == "09:00" && w.Calls == "all" && w.Minutes == 0 && w.People != null && bad.LastMode == "arbeit");

            w.People.Add("Geheimname");
            var json = System.Text.Json.JsonSerializer.Serialize(bad.Modes);
            Ok("Personen stehen nicht bei den Modi", !json.Contains("Geheimname") && bad.ModePeople["arbeit"].Contains("Geheimname"));
            var again = Settings.Fix(System.Text.Json.JsonSerializer.Deserialize<Settings>(System.Text.Json.JsonSerializer.Serialize(bad)));
            Ok("… kommen nach dem Laden aber zurück", ModeOf(again, "arbeit").People.Contains("Geheimname"));
        }

        /// <summary>AirPods: Zustand von wair-pods, Fähigkeiten je Modell, Umschalten.</summary>
        static void PodsTest()
        {
            var st = WairState.Parse("{\"version\":1,\"connected\":true,\"name\":\"AirPods\",\"model\":\"AirPods 4 (ANC)\",\"listeningMode\":\"noiseCancellation\",\"battery\":{\"left\":85,\"right\":87,\"case\":null,\"headphone\":null},\"charging\":{\"left\":false,\"right\":true,\"case\":false,\"headphone\":false},\"inEar\":{\"left\":true,\"right\":false},\"heartRate\":null}");
            Ok("Zustand von wair-pods lesen", st != null && st.Connected && st.Left == 85 && st.Right == 87 && st.Case == null && st.LeftInEar == true && st.RightInEar == false && st.Mode == PodMode.Anc);
            foreach (var bad in new[] { null, "", "{", "[]", "{\"connected\":\"ja\"}", "{\"connected\":true,\"battery\":5,\"inEar\":null}" })
            {
                bool fine; try { WairState.Parse(bad); fine = true; } catch { fine = false; }
                Ok("Kaputter Zustand stürzt nicht ab: " + (bad ?? "null"), fine);
            }
            var can = PodModels.Of("AirPods 4 (ANC)");
            Same("AirPods 4 mit ANC: drei Modi, kein „Aus“", "Transparenz,Adaptiv,ANC", string.Join(",", PodModels.Modes(can).Select(m => m.Label)));
            byte now = PodMode.Anc; var seen = new HashSet<byte>();
            for (int i = 0; i < 6; i++) { now = PodModels.Next(can, now); seen.Add(now); }
            Same("Kürzel geht reihum durch alle Modi", 3, seen.Count);
            Ok("Unbekannter Stand: erster Modus", PodModels.Next(can, null) != 0);
            int cycle = PodMode.Bit(PodMode.Anc) | PodMode.Bit(PodMode.Transparency);
            Same("„Halten wechselt“: zwei bleiben mindestens", cycle, PodModels.ToggleCycle(cycle, PodMode.Bit(PodMode.Anc)));
            Same("… ein dritter geht dazu", cycle | PodMode.Bit(PodMode.Adaptive), PodModels.ToggleCycle(cycle, PodMode.Bit(PodMode.Adaptive)));
            foreach (byte m in new[] { PodMode.Off, PodMode.Anc, PodMode.Transparency, PodMode.Adaptive })
                Ok("Schlüssel hin und zurück: " + PodMode.Key(m), PodMode.Parse(PodMode.Key(m)) == m && PodMode.Name(m).Length > 2);
        }
    }
}
