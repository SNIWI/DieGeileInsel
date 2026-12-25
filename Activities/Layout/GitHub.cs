using System;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: GitHub-Seite und ein laufender GitHub-Lauf
    public sealed partial class GitHubActivity
    {
        public override void LayoutAuf() => host.GitHub.Poke();

        public override Seite Layout()
        {
            var gh = host.GitHub;
            var s = new Seite("github", "GitHub", "zweig");
            if (!gh.HasToken || gh.Error != null && gh.Login == null)
            {
                s.Haupt = new Haupt { Text = "–", Unter = "verbinden", Z = "zweig" };
                return s.Dazu(new Liste { Leer = gh.Error ?? "Noch nicht mit GitHub verbunden" }, new Knoepfe(new Feld { Z = "link", T = "Einrichten", Haupt = true, Tipp = () => host.OpenSetup("github") }));
            }
            var laeufe = gh.Runs.ToList(); var aktiv = laeufe.FirstOrDefault(r => r.Active); int prs = gh.MyPrs.Count;
            s.Haupt = aktiv != null ? new Haupt { Wert = aktiv.JobsTotal > 0 ? aktiv.JobsDone / (double)aktiv.JobsTotal : null, Text = aktiv.JobsTotal > 0 ? aktiv.JobsDone + "/" + aktiv.JobsTotal : "…", Unter = "läuft", Z = "zahnrad" }
                : new Haupt { Text = prs.ToString(), Unter = "offen", Z = "zweig" };

            var l = new Liste { Leer = gh.Login == null ? "Verbindet …" : "Hier ist gerade nichts los" };
            void Zu(Zeile z, string url) { if (url != null) z.Tipp = () => IslandWindow.Open(url); l.Zeilen.Add(z); }
            foreach (var r in laeufe.Where(r => r.Active)) Zu(Lauf(r), r.Url);
            foreach (var p in gh.ReviewRequests.ToList()) Zu(new Zeile { Z = "mensch", T = p.Title ?? "", U = p.RepoShort + " · wartet auf dein Review", R = "#" + p.Number, An = true }, p.Url);
            foreach (var p in gh.MyPrs.ToList())
            {
                var (stand, farbe) = PrLook(p);
                Zu(new Zeile { Z = "zweig", T = p.Title ?? "", U = "Pull Request " + p.Number + " · " + stand, R = p.Review == "approved" && !p.Conflict ? "✓" : Kurz(p.Updated), Farbe = LayoutTexte.Schmuck(farbe), Fehler = p.Conflict }, p.Url);
            }
            if (gh.NotificationsOk)
                foreach (var (art, eins, viele, z) in new[] { ("comment", "Kommentar", "Kommentare", "chat"), ("issue", "Issue", "Issues", "kreis"), ("release", "Release", "Releases", "stern"), ("ownrelease", "eigenes Release", "eigene Releases", "stern") })
                {
                    var n = gh.Notes.Where(x => x.Kind == art).OrderByDescending(x => x.Updated).ToList();
                    if (n.Count == 0) continue;
                    Zu(new Zeile { Z = z, T = n.Count == 1 ? n[0].Title ?? eins : n.Count + " " + viele, U = n.Count == 1 ? eins + (string.IsNullOrEmpty(n[0].Repo) ? "" : " · " + n[0].Repo.Substring(n[0].Repo.IndexOf('/') + 1)) : "ungelesen", R = Kurz(n[0].Updated) }, n.Count == 1 ? n[0].Url : "https://github.com/notifications");
                }
            else if (gh.Login != null) l.Zeilen.Add(new Zeile { Z = "glocke", T = "Benachrichtigungen fehlen", U = "klassischer Token nötig", Tipp = () => host.OpenSetup("github") });
            foreach (var r in laeufe.Where(r => !r.Active).Take(6)) Zu(Lauf(r), r.Url);
            s.Alles = host.LayoutKlassisch;
            return s.Dazu(l);
        }

        static string Kurz(DateTime t) => t == default ? "" : Ago(t);
        static Zeile Lauf(GhRun r) => new Zeile
        {
            Z = r.Active ? "zahnrad" : r.Conclusion == "success" ? "haken" : r.Failed ? "weg" : "kreis", T = r.RepoShort ?? "", U = (r.Workflow ?? "Lauf") + " · " + (r.Active ? "läuft" : GitHubService.ConclusionText(r.Conclusion)),
            R = r.Active ? (r.JobsTotal > 0 ? r.JobsDone + "/" + r.JobsTotal : "") : Ago(r.Created), W = r.Active && r.JobsTotal > 0 ? r.JobsDone / (double)r.JobsTotal : null, An = r.Active, Fehler = r.Failed
        };

        public override HinweisDaten Kurz() => new HinweisDaten { Z = "zweig", Wer = "GitHub", Text = host.GitHub.MyPrs.Count == 0 ? "" : host.GitHub.MyPrs.Count + " offen" };
    }

    public sealed partial class CiActivity
    {
        double? Anteil => Run.JobsTotal > 0 ? (double)Run.JobsDone / Run.JobsTotal : null;
        string AnteilText => Run.JobsTotal > 0 ? Math.Round(100.0 * Run.JobsDone / Run.JobsTotal) + " %" : "…";

        public override Seite Layout()
        {
            string stand = Run.Status == "queued" ? "wartet" : Run.Active ? "läuft" : GitHubService.ConclusionText(Run.Conclusion);
            var s = new Seite("ci", "GitHub-Lauf", "zahnrad") { Haupt = { Wert = Anteil, Text = AnteilText, Unter = LayoutTexte.Kurz(stand, 14), Z = "zahnrad" } };
            int seit = Math.Max(1, (int)(DateTime.Now - Run.Created).TotalMinutes);
            var l = new Liste(new Zeile { Z = "zweig", T = (Run.Workflow ?? "Lauf") + " · " + Run.RepoShort, U = (Run.Branch ?? "") + (string.IsNullOrEmpty(Run.Title) ? "" : " · " + Ui.OneLine(Run.Title)), R = "seit " + seit + " Min.", An = true, Fehler = Run.Failed, Tipp = Oeffnen });
            foreach (var j in Run.Jobs.ToList())
            {
                bool fertig = j.Status == "completed", gut = fertig && j.Conclusion == "success", schlecht = fertig && j.Conclusion is "failure" or "timed_out";
                l.Zeilen.Add(new Zeile { Z = gut ? "haken" : schlecht ? "weg" : j.Status == "in_progress" ? "zahnrad" : "kreis", T = j.Name ?? "", R = gut ? "✓" : fertig ? GitHubService.ConclusionText(j.Conclusion) : j.Status == "in_progress" ? "läuft" : "wartet", An = j.Status == "in_progress", Fertig = gut, Fehler = schlecht });
            }
            return s.Dazu(l, new Knoepfe(new Feld { Z = "link", T = "Auf GitHub öffnen", Haupt = true, Tipp = Oeffnen }));
        }
        void Oeffnen() => IslandWindow.Open(Run.Url);

        public override HinweisDaten Kurz() => new HinweisDaten { Z = "zweig", Wer = Run.RepoShort + " · " + (Run.Workflow ?? "Lauf"), Text = Run.JobsTotal > 0 ? Run.JobsDone + "/" + Run.JobsTotal : "…", Wert = Anteil, Fehler = Run.Failed };
    }
}
