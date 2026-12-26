using System;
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
                foreach (var (key, name) in Lights.Places.Where(p => p.Key != Lights.Game))
                {
                    root.Children.Add(Header(name));
                    if (!s.Lights.TryGetValue(key, out var own)) s.Lights[key] = own = s.Light.Copy();
                    root.Children.Add(Card(LightRows(own, key, Again)));
                }
            root.Children.Add(Footer("Bei einem Hinweis läuft ein Licht um den Rand. „Von hinten nach vorne“: Das Ende holt den Anfang ein, so verlischt es. „Alles auf einmal“: Es verblasst überall gleichzeitig. " +
                                     "Jeder Anlass kann sein eigenes Licht haben. „Von selbst“ ist ein Komet, im Clean-Modus ein schlichter Streifen. " +
                                     "Eigene Farben gelten für jeden Hinweis an dieser Stelle."));
        }

        /// <summary>Alle Lichter zur Auswahl. first = was der erste Eintrag heißt.</summary>
        static (string, string)[] LightChoices(string first) =>
            Lights.Kinds.Skip(1).Prepend(("", first)).Concat(Lights.Special.Where(x => x.Game == "").Select(x => (x.Key, x.Name))).ToArray();

        string LightDefault(LightLook l, string place, string why) => Lights.KindOf(l) == "" ? "Von selbst" : "Wie oben: " + Lights.NameOf(Lights.KindOf(l));

        StackPanel LightRows(LightLook l, string place, Action again)
        {
            var c = new StackPanel();
            void Changed(bool rebuild = false) { s.Save(); if (Lights.EndOf(l) != Lights.Off) host.PreviewLight(place); if (rebuild) again(); }
            c.Children.Add(SeasonRow("Ausgehen", "Wie das Licht verlischt", 16, MenuChip(Lights.Ends.Zip(Lights.EndNames, (k, n) => (k, n)).ToArray(), Lights.EndOf(l), v => { l.End = v; Changed(true); })));
            if (Lights.EndOf(l) == Lights.Off) return c;
            c.Children.Add(Divider());
            c.Children.Add(SeasonRow("Licht", "Gilt für alles, was unten kein eigenes hat", 16, MenuChip(LightChoices("Von selbst"), Lights.KindOf(l), v => { l.Kind = v; Changed(true); })));
            foreach (var (why, name, sub) in Lights.Occasions)
            {
                string key = why;
                l.When.TryGetValue(key, out var own);
                c.Children.Add(Divider());
                c.Children.Add(SeasonRow(name, sub, 16, MenuChip(LightChoices(LightDefault(l, place, key)), Lights.Choices.Any(x => x.Key == own) ? own : "", v =>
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
            c.Children.Add(ButtonRow(
                SmallButton("Vorschau: sonst", () => host.PreviewLight(place)), SmallButton("Freie Lichter ansehen", host.PlayFreeLights),
                SmallButton("Zurücksetzen", () => { var n = new LightLook(); l.End = n.End; l.Kind = n.Kind; l.Speed = n.Speed; l.A = n.A; l.B = n.B; l.Power = n.Power; l.When.Clear(); Changed(true); }, true)));
            return c;
        }

        /// <summary>„Alle Animationen abspielen“ mit Fortschritt; noch einmal drücken stoppt.</summary>
        Control AnimTourRow()
        {
            var panel = new StackPanel { Margin = new Thickness(16, 12, 16, 14) };
            var status = Ui.Text("", 12, Secondary, false);
            status.Margin = new Thickness(2, 8, 0, 0);
            status.TextWrapping = TextWrapping.Wrap;
            var btn = FilledSmall("", () => host.PlayAllAnimations());
            btn.HorizontalAlignment = HorizontalAlignment.Left;
            void Show(int step, int count, string name)
            {
                bool on = host.AnimTourRunning;
                if (btn.Child is TextBlock t) t.Text = on ? "■ Stopp" : "▶ Alle Animationen abspielen";
                status.Text = on && name != null ? $"{step} von {count}: {name}" : $"{host.AnimTourCount} Animationen nacheinander: Lichter, Hüpfen, Hinweise, Laden und die kleinen Kreise.";
            }
            Action<int, int, string> handler = (step, count, name) => Dispatcher.UIThread.BeginInvoke(new Action(() => Show(step, count, name)));
            panel.Loaded += (o, e) => { host.AnimTourProgress -= handler; host.AnimTourProgress += handler; Show(0, 0, null); };
            panel.Unloaded += (o, e) => host.AnimTourProgress -= handler;
            panel.Children.Add(btn);
            panel.Children.Add(status);
            Show(0, 0, null);
            return panel;
        }
    }
}
