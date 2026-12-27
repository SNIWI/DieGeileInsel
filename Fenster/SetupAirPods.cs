using System;
using System.Linq;
using System.Windows.Controls;

namespace DynamicIsland
{
    // Einstellungen › AirPods: Zusammenspiel mit wair-pods und die Bedienung der AirPods selbst
    public sealed partial class SetupWindow
    {
        void BuildWair(StackPanel root, AirPodsEngine eng)
        {
            void Again() => Later(() => { if (page == "airpods") ShowPage("airpods"); });
            var aap = eng?.Aap;
            root.Children.Add(Header("Geräuschkontrolle und Bedienung"));
            var w = new StackPanel();
            w.Children.Add(ToggleRow("Über wair-pods mit den AirPods sprechen", s.AirPodsAap, v => { s.AirPodsAap = v; Apply(); Again(); }, out _));
            if (s.AirPodsAap)
            {
                w.Children.Add(Divider());
                w.Children.Add(StatusText("Status: " + (aap?.StateText ?? "aus")));
                w.Children.Add(Divider());
                if (WairPods.Installed || WairPods.ServiceRunning)
                {
                    w.Children.Add(ToggleRow("Insel übernimmt (wair-pods wird beendet)", s.AirPodsTakeOver, v => { aap?.SetTakeOver(v); Again(); }, out _));
                    w.Children.Add(Divider());
                }
                w.Children.Add(ToggleRow("Zeigen, wenn die Geräuschkontrolle wechselt", s.AirPodsModeHint, v => { s.AirPodsModeHint = v; s.Save(); }, out _));
                w.Children.Add(Divider());
                w.Children.Add(ButtonRow(
                    WairPods.Installed ? FilledSmall("wair-pods öffnen", () => WairPods.Show()) : FilledSmall("wair-pods ansehen", () => IslandWindow.Open("https://github.com/Yurcek/wair-pods")),
                    SmallButton("Vorschau", () => host.TestApi("/test?event=airpods&mode=switch")),
                    SmallButton("Neu prüfen", Again)));
            }
            root.Children.Add(Card(w));
            root.Children.Add(Footer(
                "Windows lässt normale Apps nicht an die Geräuschkontrolle der AirPods. Das übernimmt der Dienst der freien App wair-pods (Open Source, GPL-3.0). " +
                "Läuft wair-pods, liest die Insel dort mit und schaltet den Modus darüber um.\n\n" +
                "„Insel übernimmt“: Dann stellt die Insel auch Konversation, Lautstärke und die Bedienung am Stiel ein. Diesen Kanal kann immer nur ein Programm halten, " +
                "deshalb sind die Mikrofon-Modi und der Mixer von wair-pods so lange aus. Ausschalten startet wair-pods wieder.\n\n" +
                "Lass Secure Boot an und den Windows-Testmodus aus: Beides ist für wair-pods nicht nötig. " +
                "Öffnet sich beim Case auch die Karte von wair-pods, schalte sie dort in den Einstellungen aus."));

            if (aap?.Full != true) return;
            var can = aap.Can;
            var c = new StackPanel();
            void Add(System.Windows.UIElement row) { if (c.Children.Count > 0) c.Children.Add(Divider()); c.Children.Add(row); }
            void Flag(string label, byte id) => Add(ToggleRow(label, aap.IsOn(id) == true, v => _ = aap.SetOnAsync(id, v), out _));
            void Pick(string label, byte id, params string[] names) => Add(SegmentRow(label, names, Math.Min(names.Length - 1, aap.Value(id) ?? 0), i => _ = aap.SetValueAsync(id, (byte)i)));
            if (can.HasFlag(PodCan.Press)) Pick("Doppelt drücken", AapLink.PressId, "Normal", "Langsam", "Sehr langsam");
            if (can.HasFlag(PodCan.Hold)) Pick("Gedrückt halten", AapLink.HoldId, "Normal", "Kurz", "Sehr kurz");
            if (can.HasFlag(PodCan.Mic)) Pick("Mikrofon", AapLink.MicId, "Automatisch", "Rechts", "Links");
            if (can.HasFlag(PodCan.Ear)) Flag("Automatische Ohrerkennung", AapLink.EarId);
            if (can.HasFlag(PodCan.OneBud)) Flag("Geräuschunterdrückung auch mit einem AirPod", AapLink.OneBudId);
            if (can.HasFlag(PodCan.Personal)) Flag("Lautstärke an die Umgebung anpassen", AapLink.PersonalId);
            if (can.HasFlag(PodCan.Talk)) Add(ToggleRow("Konversationserkennung", aap.Conversation == true, v => _ = aap.SetConversationAsync(v), out _));
            if (can.HasFlag(PodCan.Tone))
            {
                int[] tones = { 25, 50, 75, 100 };
                int now = aap.Value(AapLink.ToneId) ?? 75;
                Add(SegmentRow("Hinweistöne", tones.Select(x => x + " %").ToArray(), Array.IndexOf(tones, tones.OrderBy(x => Math.Abs(x - now)).First()), i => _ = aap.SetValueAsync(AapLink.ToneId, (byte)tones[i])));
            }
            if (can.HasFlag(PodCan.Adaptive))
            {
                int[] steps = { 0, 50, 100 };
                int now = aap.Value(AapLink.StrengthId) ?? 50;
                Add(SegmentRow("Adaptiv lässt durch", new[] { "Mehr", "Mittel", "Weniger" }, Array.IndexOf(steps, steps.OrderBy(x => Math.Abs(x - now)).First()), i => _ = aap.SetValueAsync(AapLink.StrengthId, (byte)steps[i])));
            }
            if (c.Children.Count == 0) return;
            root.Children.Add(Header("Bedienung deiner AirPods"));
            root.Children.Add(Card(c));
            root.Children.Add(Footer("Steht danach in den AirPods selbst und gilt auch am iPhone. „Gedrückt halten wechselt zwischen“ findest du auf der AirPods-Seite unter „Bedienung“."));
        }
    }
}
