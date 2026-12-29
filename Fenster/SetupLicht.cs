using System;
using System.Linq;
using System.Windows.Controls;

namespace DynamicIsland
{
    /// <summary>Einstellungen › Animationen › Licht am Rand: wie es ausgeht, Art, Tempo und Farben, überall gleich oder je Stelle.</summary>
    public partial class SetupWindow
    {
        void LightSection(StackPanel root)
        {
            root.Children.Add(Header("Licht am Rand"));
            void Again() => Later(() => { if (page == "anim") { double at = content.VerticalOffset; ShowPage("anim"); ScrollLater(at); } });
            root.Children.Add(Card(SegmentRow("Einstellen", new[] { "Überall gleich", "Jede Stelle einzeln" }, s.LightEach ? 1 : 0, i =>
            {
                s.LightEach = i == 1;
                // Beim ersten Mal fängt jede Stelle so an, wie es überall war
                if (s.LightEach) foreach (var (key, _) in Lights.Places) if (!s.Lights.ContainsKey(key)) s.Lights[key] = s.Light.Copy();
                s.Save();
                Again();
            })));
            if (!s.LightEach) root.Children.Add(Card(LightRows(s.Light, null, Again)));
            else
                foreach (var (key, name) in Lights.Places)
                {
                    root.Children.Add(Header(name));
                    if (!s.Lights.TryGetValue(key, out var own)) s.Lights[key] = own = s.Light.Copy();
                    root.Children.Add(Card(LightRows(own, key, Again)));
                }
            root.Children.Add(Footer("Bei einem Hinweis läuft ein Licht um den Rand. „Von hinten nach vorne“: Das Ende holt den Anfang ein, so verlischt es. „Alles auf einmal“: Es verblasst überall gleichzeitig. " +
                                     "Jeder Anlass kann sein eigenes Licht haben. „Von selbst“ nimmt im Zelda-Layout das passende Licht vom Spiel, sonst einen Komet und im Clean-Modus einen schlichten Streifen. " +
                                     "Eigene Farben gelten für jeden Hinweis an dieser Stelle. " +
                                     "„Kräfte einsetzen“ gibt Akku voll, Fertig, Modus, Fehler und „Claude fragt“ je eine der vier Kräfte oder den Schwur. Alles davon lässt sich oben einzeln ändern."));
        }

        /// <summary>Alle Lichter zur Auswahl, nach Spielen sortiert. first = was der erste Eintrag heißt.</summary>
        static (string, string)[] LightChoices(string first)
        {
            string Of(string game) => GameStyles.Find(game)?.Title ?? game;
            return Lights.Kinds.Skip(1).Prepend(("", first)).Concat(Lights.Special.Where(x => x.Game == "").Select(x => (x.Key, x.Name)))
                .Append((Lights.Round, "Rundlauf vom Spiel")).Concat(Lights.Special.Where(x => x.Game != "").Select(x => (x.Key, x.Name + " · " + (x.Why == "" ? "Kräfte" : Of(x.Game))))).ToArray();
        }

        /// <summary>„Von selbst“ mit dem Namen des Lichts, das dann läuft, wenn ein Zelda-Layout an ist.</summary>
        string LightDefault(LightLook l, string place, string why)
        {
            string game = place is null or Lights.Game && GameStyles.Find(s.GameStyle) != null ? s.GameStyle : null;
            string kind = Lights.Pick(new LightLook { Kind = l.Kind }, why, game);
            return kind == "" ? why == null ? "Von selbst" : "Wie oben" : (Lights.KindOf(l) == "" ? "Von selbst: " : "Wie oben: ") + Lights.NameOf(kind);
        }

        StackPanel LightRows(LightLook l, string place, Action again)
        {
            var c = new StackPanel();
            void Changed(bool rebuild = false) { s.Save(); if (Lights.EndOf(l) != Lights.Off) host.PreviewLight(place); if (rebuild) again(); }
            c.Children.Add(SeasonRow("Ausgehen", "Wie das Licht verlischt", 16, MenuChip(Lights.Ends.Zip(Lights.EndNames, (k, n) => (k, n)).ToArray(), Lights.EndOf(l), v => { l.End = v; Changed(true); })));
            if (Lights.EndOf(l) == Lights.Off) return c;
            c.Children.Add(Divider());
            c.Children.Add(SeasonRow("Licht", "Gilt für alles, was unten kein eigenes hat", 16, MenuChip(LightChoices("Von selbst"), Lights.KindOf(l), v => { l.Kind = v; Changed(true); })));
            foreach (var (why, name, sub) in Lights.Occasions.Concat(place == Lights.Ring ? new (string, string, string)[0] : Lights.More))
            {
                string key = why;
                l.When.TryGetValue(key, out var own);
                c.Children.Add(Divider());
                c.Children.Add(SeasonRow(name, sub, 16, MenuChip(LightChoices(key == Lights.Quiet ? "Kein eigenes" : LightDefault(l, place, key)), Lights.Choices.Any(x => x.Key == own) ? own : "", v =>
                {
                    if (v == "") l.When.Remove(key); else l.When[key] = v;
                    s.Save(); host.PreviewLight(place, key); again();
                })));
            }
            c.Children.Add(Divider());
            c.Children.Add(SegmentRow("Tempo", Lights.SpeedNames, Math.Max(0, Array.IndexOf(Lights.Speeds, l.Speed)), i => { l.Speed = Lights.Speeds[i]; Changed(); }));
            c.Children.Add(Divider());
            c.Children.Add(SegmentRow("Stärke", Lights.PowerNames, Math.Max(0, Array.IndexOf(Lights.Powers, l.Power)), i => { l.Power = Lights.Powers[i]; Changed(); }));
            c.Children.Add(Divider());
            c.Children.Add(PaintRow("Farbe 1", "Von selbst", l.A, false, v => { l.A = v; Changed(true); }, RingColors.Skip(2)));
            c.Children.Add(Divider());
            c.Children.Add(PaintRow("Farbe 2", "Wie Farbe 1", l.B, false, v => { l.B = v; Changed(true); }, RingColors.Skip(2)));
            c.Children.Add(Divider());
            c.Children.Add(ButtonRow(Lights.Occasions.Select(o => SmallButton(o.Name, () => host.PreviewLight(place, o.Key))).ToArray()));
            if (place != Lights.Ring)
                c.Children.Add(ButtonRow(
                    SmallButton("Kräfte ansehen", host.PlayChampions),
                    SmallButton("Kräfte einsetzen", () => { foreach (var (why, kind) in Lights.Champions) l.When[why] = kind; s.Save(); host.PlayChampions(); again(); })));
            c.Children.Add(ButtonRow(
                SmallButton("Vorschau: sonst", () => host.PreviewLight(place)), SmallButton("Freie Lichter ansehen", host.PlayFreeLights),
                SmallButton("Zurücksetzen", () => { var n = new LightLook(); l.End = n.End; l.Kind = n.Kind; l.Speed = n.Speed; l.A = n.A; l.B = n.B; l.Power = n.Power; l.When.Clear(); Changed(true); }, true)));
            return c;
        }
    }
}
