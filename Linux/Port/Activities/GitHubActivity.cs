using System;
using System.Collections.Generic;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
namespace DynamicIsland
{
    /// <summary>
    /// Seite „GitHub“: letzte Läufe, eigene Pull Requests, Review-Anfragen und ungelesene Benachrichtigungen.
    /// Zeilen antippen öffnet sie im Browser.
    /// </summary>
    public sealed partial class GitHubActivity : Activity
    {
        public const string Glyph = "";   // Code
        readonly IslandWindow host;
        Grid body;
        TextBlock sub;
        int shownVersion = -1;

        public GitHubActivity(IslandWindow h)
        {
            host = h;
            Id = "github";
            Priority = 1;
        }

        public override double CompactWidth => 200;
        public override Size ExpandedSize => new Size(460, 250);

        public override Control BuildCompact() =>
            Ui.Row3(Ui.HStack(7, Logos.GitHub(14), Ui.Text("GitHub", 13, Ui.White)), null, null, new Thickness(13, 0, 15, 0));

        public override Control BuildMinimal() => Logos.GitHub(15);

        public override Control BuildExpanded()
        {
            shownVersion = -1;
            host.GitHub.Poke();
            var root = new Grid { Margin = new Thickness(22, 8, 22, 10) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var head = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var title = Ui.Text("GitHub", 19, Ui.White);
            sub = Ui.Text("", 12, Ui.Dim, false);
            sub.Margin = new Thickness(10, 4, 0, 0);
            var left = Ui.HStack(8, Logos.GitHub(20), title, sub);
            left.VerticalAlignment = VerticalAlignment.Center;
            head.Children.Add(left);
            var btns = Ui.HStack(8,
                Tip(Ui.CircleButton("", () => { host.GitHub.Poke(); }, 30), "Jetzt neu laden"),
                Tip(Ui.CircleButton("", () => host.OpenSetup("github"), 30), "GitHub einstellen"));
            Grid.SetColumn(btns, 1);
            head.Children.Add(btns);
            root.Children.Add(head);

            body = new Grid();
            Grid.SetRow(body, 1);
            root.Children.Add(body);
            Update();
            return root;
        }

        static T Tip<T>(T el, string tip) where T : Control { el.SetValue(ToolTip.TipProperty, tip); return el; }

        public override void Update()
        {
            if (body == null) return;
            var gh = host.GitHub;
            if (gh.Version == shownVersion) return;
            shownVersion = gh.Version;
            body.Children.Clear();
            body.RowDefinitions.Clear();
            body.ColumnDefinitions.Clear();

            if (!gh.HasToken)
            {
                sub.Text = "";
                body.Children.Add(Center(Ui.EmptyState("", gh.Error ?? "Nicht verbunden – GitHub CLI anmelden oder Token eintragen", "Einrichten", () => host.OpenSetup("github"))));
                return;
            }
            sub.Text = gh.Login != null ? "@" + gh.Login : gh.Error ?? "verbinde …";
            if (gh.Error != null && gh.Login == null)
            {
                body.Children.Add(Center(Ui.EmptyState("", gh.Error, "Einrichten", () => host.OpenSetup("github"))));
                return;
            }

            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // links: Läufe
            var runs = new StackPanel();
            runs.Children.Add(Section("Läufe"));
            var shownRuns = gh.Runs.Take(4).ToList();
            if (shownRuns.Count == 0) runs.Children.Add(Ui.Text("Keine Läufe in den letzten 24 h", 12, Ui.Dim, false));
            foreach (var r in shownRuns)
            {
                var (glyph, col) = RunLook(r);
                string right = r.Active ? (r.JobsTotal > 0 ? $"{r.JobsDone}/{r.JobsTotal}" : "läuft") : Ago(r.Created);
                runs.Children.Add(Row(glyph, col, r.RepoShort + " · " + (r.Workflow ?? ""), right, r.Url,
                    $"{r.Workflow} · {r.Branch}\n{r.Title}\n{(r.Active ? "läuft" : GitHubService.ConclusionText(r.Conclusion))}"));
            }
            body.Children.Add(runs);

            // rechts: eigene PRs
            var prs = new StackPanel();
            prs.Children.Add(Section("Deine Pull Requests"));
            if (gh.MyPrs.Count == 0) prs.Children.Add(Ui.Text("Keine offenen PRs", 12, Ui.Dim, false));
            foreach (var p in gh.MyPrs.Take(4))
            {
                var (label, col) = PrLook(p);
                prs.Children.Add(Row(null, col, $"#{p.Number} {p.Title}", label, p.Url, p.Repo + "\n" + p.Title, col));
            }
            Grid.SetColumn(prs, 2);
            body.Children.Add(prs);

            // unten: Zähler als Kapseln
            var chips = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            int rr = gh.ReviewRequests.Count;
            if (rr > 0) chips.Children.Add(Chip("", rr == 1 ? "1 Review für dich" : rr + " Reviews für dich", Ui.Blue,
                rr == 1 ? gh.ReviewRequests[0].Url : "https://github.com/pulls/review-requested"));
            if (gh.NotificationsOk)
            {
                foreach (var (kind, one, many, col) in new[]
                {
                    ("comment", "Kommentar", "Kommentare", Ui.Teal), ("issue", "Issue", "Issues", Ui.Green),
                    ("release", "Release", "Releases", Ui.Purple), ("ownrelease", "eigenes Release", "eigene Releases", Ui.Purple),
                })
                {
                    var list = gh.Notes.Where(n => n.Kind == kind).ToList();
                    if (list.Count == 0) continue;
                    chips.Children.Add(Chip(kind == "comment" ? "" : kind == "issue" ? "" : "", list.Count + " " + (list.Count == 1 ? one : many), col,
                        list.Count == 1 ? list[0].Url : "https://github.com/notifications"));
                }
            }
            else chips.Children.Add(Chip("", "Benachrichtigungen: klassischer Token nötig", Ui.Gray, null, () => host.OpenSetup("github")));
            if (chips.Children.Count == 0) chips.Children.Add(Ui.Text("Keine neuen Benachrichtigungen", 11.5, Ui.Dim, false));
            Grid.SetRow(chips, 1);
            Grid.SetColumnSpan(chips, 3);
            body.Children.Add(chips);
        }

        static Control Center(Control e) { e.HorizontalAlignment = HorizontalAlignment.Center; e.VerticalAlignment = VerticalAlignment.Center; return e; }

        static TextBlock Section(string t)
        {
            var s = Ui.Text(t.ToUpperInvariant(), 10.5, Ui.Dim);
            s.Margin = new Thickness(2, 0, 0, 4);
            return s;
        }

        /// <summary>Zeile: Symbol (oder Punkt), Text, rechts Status – antippen öffnet die Adresse.</summary>
        static Control Row(string glyph, Color col, string text, string right, string url, string tip, Color? rightCol = null)
        {
            var g = new Grid { Margin = new Thickness(0, 1, 0, 1) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Control icon = glyph != null ? (Control)Ui.Glyph(glyph, 11.5, Ui.Br(col)) : Ui.Dot(col, 7);
            if (icon is Control fe) { fe.VerticalAlignment = VerticalAlignment.Center; fe.Margin = new Thickness(2, 0, 7, 0); fe.Width = 13; }
            var t = Ui.Text(text, 12.5, Ui.White, false);
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.VerticalAlignment = VerticalAlignment.Center;
            var r = Ui.Text(right ?? "", 11.5, rightCol.HasValue ? Ui.Br(rightCol.Value) : Ui.Dim, false, true);
            r.Margin = new Thickness(8, 0, 2, 0);
            r.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(t, 1); Grid.SetColumn(r, 2);
            g.Children.Add(icon); g.Children.Add(t); g.Children.Add(r);
            var b = new Border { Child = g, Padding = new Thickness(4, 3, 4, 3), CornerRadius = new CornerRadius(8), Background = Brushes.Transparent, [ToolTip.TipProperty] = tip };
            if (url != null)
            {
                b.Cursor = new Cursor(StandardCursorType.Hand);
                b.PointerEntered += (s, e) => b.Background = Ui.Br(Colors.White, 18);
                b.PointerExited += (s, e) => b.Background = Brushes.Transparent;
                WpfEvents.LeftDown(b, (s, e) => e.Handled = true);
                WpfEvents.LeftUp(b, (s, e) => { e.Handled = true; IslandWindow.Open(url); });
            }
            return b;
        }

        static Control Chip(string glyph, string text, Color col, string url, Action act = null)
        {
            var b = new Border
            {
                CornerRadius = new CornerRadius(12), Padding = new Thickness(9, 4, 11, 4), Margin = new Thickness(0, 4, 6, 0),
                Background = Ui.Br(col, 40), Cursor = new Cursor(StandardCursorType.Hand),
                Child = Ui.HStack(5, Ui.Glyph(glyph, 11, Ui.Br(col)), Ui.Text(text, 11.5, Ui.White, false)),
            };
            WpfEvents.LeftDown(b, (s, e) => e.Handled = true);
            WpfEvents.LeftUp(b, (s, e) => { e.Handled = true; if (act != null) act(); else if (url != null) IslandWindow.Open(url); });
            return Ui.Pressable(b, 0.94);
        }

        public static (string glyph, Color col) RunLook(GhRun r)
        {
            if (r.Active) return ("", Ui.Orange);                       // Uhr
            if (r.Conclusion == "success") return ("", Ui.Green);      // Häkchen
            if (r.Failed) return ("", Ui.Red);                         // Kreuz
            return ("", Ui.Gray);                                     // Strich (abgebrochen, übersprungen)
        }

        static (string label, Color col) PrLook(GhPr p)
        {
            if (p.Conflict) return ("Konflikt", Ui.Red);
            if (p.Review == "changes") return ("Änderungen", Ui.Orange);
            if (p.Review == "approved") return ("Freigegeben", Ui.Green);
            if (p.Draft) return ("Entwurf", Ui.Gray);
            if (p.Review == "commented") return ("Kommentiert", Ui.Teal);
            return ("Offen", Ui.Blue);
        }

        public static string Ago(DateTime t)
        {
            var d = DateTime.Now - t;
            if (d.TotalMinutes < 1) return "gerade";
            if (d.TotalMinutes < 60) return $"vor {(int)d.TotalMinutes} min";
            if (d.TotalHours < 24) return $"vor {(int)d.TotalHours} h";
            return $"vor {(int)d.TotalDays} T";
        }
    }

    /// <summary>
    /// Laufender CI-Lauf als Live-Aktivität: Ring füllt sich mit den erledigten Jobs.
    /// Groß: alle Jobs mit Status, Knopf „Auf GitHub öffnen“.
    /// </summary>
    public sealed partial class CiActivity : Activity
    {
        public GhRun Run { get; private set; }
        TimerRing cRing, mRing;
        TextBlock cCount, eStatus;
        StackPanel eJobs;
        static readonly Color Amber = Color.FromRgb(0xD2, 0x99, 0x22);

        public CiActivity(GhRun run)
        {
            Run = run;
            Id = "gh-run-" + run.Id;
            Priority = 30;
        }

        public void Set(GhRun run) { Run = run; Refresh(); if (eJobs != null) FillJobs(); }

        public override double CompactWidth => 230;
        public override Size ExpandedSize => new Size(420, Math.Min(250, 120 + 22 * Math.Min(6, Math.Max(1, Run.Jobs.Count))));

        double Fraction => Run.JobsTotal > 0 ? (double)Run.JobsDone / Run.JobsTotal : 0.08;

        public override Control BuildCompact()
        {
            cRing = new TimerRing(20, 2.6, Amber) { VerticalAlignment = VerticalAlignment.Center };
            var label = Ui.Text(Run.RepoShort + " · " + (Run.Workflow ?? "CI"), 12.5, Ui.White, false, true);
            label.TextTrimming = TextTrimming.CharacterEllipsis;
            label.MaxWidth = CompactWidth - 110;
            label.VerticalAlignment = VerticalAlignment.Center;
            var logo = Logos.GitHub(15);
            logo.VerticalAlignment = VerticalAlignment.Center;
            cCount = Ui.Text("", 13, Ui.Br(Amber), true, true);
            cCount.VerticalAlignment = VerticalAlignment.Center;
            cCount.Margin = new Thickness(7, 0, 0, 0);
            var g = Ui.Row3(Ui.HStack(8, logo, label), null, Ui.HStack(0, cRing, cCount), new Thickness(12, 0, 14, 0));
            Refresh();
            return g;
        }

        public override Control BuildMinimal()
        {
            mRing = new TimerRing(28, 2.6, Amber);
            var logo = Logos.GitHub(13);
            logo.HorizontalAlignment = HorizontalAlignment.Center;
            logo.VerticalAlignment = VerticalAlignment.Center;
            mRing.Children.Add(logo);
            Refresh();
            return mRing;
        }

        public override Control BuildExpanded()
        {
            var root = new StackPanel { Margin = new Thickness(22, 14, 22, 12) };
            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var logo = Logos.GitHub(30);
            logo.VerticalAlignment = VerticalAlignment.Center;
            var t1 = Ui.Text((Run.Workflow ?? "CI") + " · " + Run.RepoShort, 16, Ui.White);
            t1.TextTrimming = TextTrimming.CharacterEllipsis;
            var t2 = Ui.Text((Run.Branch ?? "") + (string.IsNullOrEmpty(Run.Title) ? "" : " · " + Run.Title), 12, Ui.Dim, false);
            t2.TextTrimming = TextTrimming.CharacterEllipsis;
            var texts = Ui.VStack(1, t1, t2);
            texts.Margin = new Thickness(12, 0, 10, 0);
            texts.VerticalAlignment = VerticalAlignment.Center;
            var open = Ui.CircleButton("", () => IslandWindow.Open(Run.Url), 32);
            open.SetValue(ToolTip.TipProperty, "Auf GitHub öffnen");
            Grid.SetColumn(texts, 1); Grid.SetColumn(open, 2);
            head.Children.Add(logo); head.Children.Add(texts); head.Children.Add(open);
            root.Children.Add(head);
            eStatus = Ui.Text("", 12, Ui.Br(Amber), false);
            eStatus.Margin = new Thickness(0, 8, 0, 4);
            root.Children.Add(eStatus);
            eJobs = new StackPanel();
            root.Children.Add(eJobs);
            FillJobs();
            Refresh();
            return root;
        }

        void FillJobs()
        {
            eJobs.Children.Clear();
            foreach (var j in Run.Jobs.Take(6))
            {
                string glyph; Color col;
                if (j.Status != "completed") { glyph = j.Status == "in_progress" ? "" : ""; col = j.Status == "in_progress" ? Amber : Ui.Gray; }
                else if (j.Conclusion == "success") { glyph = ""; col = Ui.Green; }
                else if (j.Conclusion == "failure" || j.Conclusion == "timed_out") { glyph = ""; col = Ui.Red; }
                else { glyph = ""; col = Ui.Gray; }
                var name = Ui.Text(j.Name ?? "", 12.5, j.Status == "completed" ? Ui.White : Ui.Dim, false);
                name.TextTrimming = TextTrimming.CharacterEllipsis;
                var icon = Ui.Glyph(glyph, 11.5, Ui.Br(col));
                icon.Width = 14;
                icon.VerticalAlignment = VerticalAlignment.Center;
                var row = Ui.HStack(8, icon, name);
                row.Margin = new Thickness(0, 2, 0, 2);
                eJobs.Children.Add(row);
            }
            if (Run.Jobs.Count > 6) eJobs.Children.Add(Ui.Text($"+ {Run.Jobs.Count - 6} weitere", 11.5, Ui.Dim, false));
        }

        void Refresh()
        {
            double f = Fraction;
            cRing?.Set(f, false); mRing?.Set(f, false);
            if (cCount != null) cCount.Text = Run.JobsTotal > 0 ? $"{Run.JobsDone}/{Run.JobsTotal}" : "…";
            if (eStatus != null)
                eStatus.Text = Run.Status == "queued" ? "Wartet auf einen Runner" :
                               Run.JobsTotal > 0 ? $"{Run.JobsDone} von {Run.JobsTotal} Jobs fertig · seit {Math.Max(1, (int)(DateTime.Now - Run.Created).TotalMinutes)} min" : "Läuft";
        }

        public override void Update() => Refresh();
    }
}
