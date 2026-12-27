using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Media;

namespace DynamicIsland
{
    // AirPods in der Island: Case-Karte, Hinweis beim Umschalten, Tastenkürzel, Menü und Test-Routen
    public partial class IslandWindow
    {
        AirPodsStatus ownPods;      // so sahen deine AirPods zuletzt aus, als sie verbunden waren
        DateTime ownPodsAt;
        bool airHotkeyWas;

        /// <summary>Merkt sich Modell und Akku der verbundenen AirPods – daran erkennt die Island später dein Case wieder.</summary>
        void AirPodsSeen(AirPodsStatus st)
        {
            if (st != null && st.ModelId != 0 && AirPodsConnected)
            {
                ownPods = st;
                ownPodsAt = DateTime.Now;
                if (Settings.AirPodsOwnModel != st.ModelId) { Settings.AirPodsOwnModel = st.ModelId; Settings.Save(); }
            }
            if (AirPodsHotkeyWanted != airHotkeyWas) { airHotkeyWas = AirPodsHotkeyWanted; if (IsLoaded) RegisterHotkeys(); }
        }

        /// <summary>
        /// Gehört dieses Case dir? Verbunden: ja. Sonst muss das Modell stimmen und – wenn wir den Akku von heute kennen –
        /// auch der ungefähre Stand. Fremde AirPods mit gleichem Modell öffnen die Karte so nur selten.
        /// </summary>
        bool OwnCase(AirPodsStatus st)
        {
            if (AirPodsConnected) return true;
            if (st == null || st.ModelId == 0 || st.ModelId != Settings.AirPodsOwnModel) return false;
            if (ownPods == null || (DateTime.Now - ownPodsAt).TotalHours > 12) return true;
            static bool Near(int? a, int? b) => a == null || b == null || Math.Abs(a.Value - b.Value) <= 30;
            return Near(st.Left.Battery, ownPods.Left.Battery) && Near(st.Right.Battery, ownPods.Right.Battery);
        }

        async void OnAirPodsCase(AirPodsStatus st)
        {
            // nach dem Öffnen verbinden sie sich oft von selbst – kurz abwarten, bevor die Karte „Verbinden“ anbietet
            for (int i = 0; i < 4 && !AirPodsConnected; i++) await Task.Delay(700);
            if (OwnCase(st) && expandedAct == null && !fsHidden) ShowAirPods(true);
        }

        /// <summary>Umgeschaltet, aber nicht hier in der Island: kurz zeigen, was jetzt gilt.</summary>
        void OnAirPodsMode(byte mode)
        {
            if (!Settings.AirPodsModeHint || expandedAct is AirPodsActivity) return;
            AirPodsHint(PodMode.Name(mode), null, Ui.WhiteC);
        }

        public void AirPodsHint(string text, string right, Color color) => Alert("airpods-mode", 2.4, g =>
        {
            g.Glyph = "\uE7F6";
            g.Accent = color;
            g.LeftText = text;
            g.RightText = right;
            g.RightColor = Color.FromArgb(170, 255, 255, 255);
            g.CompactW = right == null ? 250 : 300;
        });

        /// <summary>Eigenes Kürzel nur, wenn wair-pods es nicht schon benutzt (dort ist Win+Alt+N auch Standard).</summary>
        bool AirPodsHotkeyWanted => Settings.AirPodsEnabled && AirPods?.Aap.Full == true;

        void NextAirPodsMode()
        {
            var aap = AirPods?.Aap;
            if (aap == null || !aap.Connected) { AirPodsHint("AirPods nicht verbunden", null, Ui.Gray); return; }
            byte next = PodModels.Next(aap.Can, aap.ListeningMode);
            if (next == 0) { AirPodsHint("Ohne Geräuschkontrolle", null, Ui.Gray); return; }
            _ = aap.SetListeningModeAsync(next);
            AirPodsHint(PodMode.Name(next), HotkeyFor("airpods").Replace("+", " "), Ui.WhiteC);
        }

        /// <summary>Menü hinter „…“ auf der AirPods-Seite.</summary>
        public void AirPodsMenu(Action soundHere)
        {
            var cm = new ContextMenu();
            cm.Items.Add(MItem("Ton auf die AirPods", soundHere));
            cm.Items.Add(MItem("Andere Bluetooth-Geräte", () => ShowBluetooth(true)));
            if (WairPods.Installed) cm.Items.Add(MItem("wair-pods öffnen", () => WairPods.Show()));
            cm.Items.Add(new Separator());
            cm.Items.Add(MItem("Alle AirPods-Einstellungen …", () => OpenSetup("airpods")));
            OpenMenu(cm);
        }

        /// <summary>wair-pods läuft, die AirPods-Funktionen der Island sind aber aus: genau einmal anbieten.</summary>
        async void OfferAirPods()
        {
            if (Settings.AirPodsOffered) return;
            await Task.Delay(TimeSpan.FromSeconds(25));
            if (Settings.AirPodsOffered || Settings.AirPodsEnabled || IntroRunning || !WairPods.Running) return;
            Settings.AirPodsOffered = true;
            Settings.Save();
            AirPodsOffer();
        }

        void AirPodsOffer() => Alert("airpods-offer", 12, g =>
        {
            g.Banner = true; g.Glyph = "\uE7F6"; g.Accent = Ui.Blue;
            g.Title = "AirPods hier zeigen?";   // kurz, damit es auch in die Zelda-Layouts passt
            g.Subtitle = "Antippen zum Einschalten";
            g.TapAction = () => { Settings.AirPodsEnabled = true; Settings.Save(); ApplySettings(); g.Finished = true; ShowAirPods(); return true; };
        });

        /// <summary>
        /// Vorführen ohne echte AirPods: ?event=airpods&amp;mode=page|controls|card|switch|next|offer, away=1 zeigt die Karte mit „Verbinden“. Mit der Umgebungsvariable INSEL_WAIR
        /// (nur Test-Instanz) schreibt state=… zusätzlich eine erfundene state.json.
        /// </summary>
        bool AirPodsTest(string evt, System.Collections.Specialized.NameValueCollection q)
        {
            if (evt != "airpods") return false;
            if (q["state"] != null && WairPods.Faked && WairPods.StateFile is string f)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                if (q["state"] == "gone") File.Delete(f);
                else File.WriteAllText(f, q["state"] == "off" ? "{\"version\":1,\"connected\":false}"
                    : "{\"version\":1,\"connected\":true,\"name\":\"AirPods\",\"model\":\"" + (q["model"] ?? "AirPods 4 (ANC)") + "\",\"listeningMode\":\"" + q["state"] + "\"," +
                      "\"battery\":{\"left\":" + (q["l"] ?? "85") + ",\"right\":" + (q["r"] ?? "87") + ",\"case\":" + (q["c"] ?? "null") + ",\"headphone\":null}," +
                      "\"charging\":{\"left\":false,\"right\":false,\"case\":false,\"headphone\":false},\"inEar\":{\"left\":" + (q["ear"] == "0" ? "false" : "true") + ",\"right\":true},\"heartRate\":null}");
                return true;
            }
            switch (q["mode"])
            {
                case "card":
                    ShowAirPods(true);
                    if (q["away"] == "1" && expandedAct is AirPodsActivity far) { far.Away = true; Rebuild(far); }
                    break;
                case "switch": OnAirPodsMode(PodMode.Parse(q["to"] ?? "anc") ?? PodMode.Anc); break;
                case "next": NextAirPodsMode(); break;
                case "offer": AirPodsOffer(); break;
                default:
                    ShowAirPods();
                    if (expandedAct is AirPodsActivity a) { a.Controls = q["mode"] == "controls"; Rebuild(a); }
                    break;
            }
            return true;
        }
    }
}
