using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>Auf eine Nachricht antworten.</summary>
    public sealed partial class ReplyActivity
    {
        public override Seite Layout()
        {
            // „Enter: sendet sofort – unsichtbar …“ → nur der erste Teil passt in die Zeile
            string wie = IslandWindow.ReplyHint(this, host.Settings.ReplyAutoSend).Split(new[] { " – " }, StringSplitOptions.None)[0]; if (wie.StartsWith("Enter: ")) wie = wie.Substring(7);
            string text = string.IsNullOrWhiteSpace(Message) ? App ?? "" : Message.Replace("\r", "").Replace('\n', ' ');
            return new Seite("messages", "Antworten", "chat") { Haupt = new Haupt { Z = "chat", Text = LayoutHilfe.Wann(CreatedAt), Unter = LayoutHilfe.Kurz(string.IsNullOrEmpty(App) ? "Nachricht" : App, 12) } }
                .Dazu(new Liste(new Zeile { Z = "mensch", T = Sender ?? "", U = text, An = true, Farbe = Accent, Bild = LayoutHilfe.Netzbild(IconUrl, host) }, new Zeile { Z = "teilen", T = "Mit Enter", U = wie.TrimEnd('.') }),
                    new Eingabe { Key = "antwort", Text = "Antwort schreiben …", Tippt = t => draft = t, Sende = t => { draft = t; Send(); } },
                    new Knoepfe(new Feld { Z = "weg", T = "Abbrechen", Haupt = true, Tipp = Cancel }));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "chat", Wer = "Antwort an " + Sender, Text = "", Farbe = Accent, Bild = LayoutHilfe.Netzbild(IconUrl, host), App = App ?? "" };
    }

    /// <summary>„Aufs Handy“: QR-Code auf weißem Grund, damit die Kamera ihn liest.</summary>
    public sealed partial class PhoneActivity
    {
        FrameworkElement code; string codeZu;
        FrameworkElement Code()
        {
            string u = share.Url ?? ""; if (code != null && codeZu == u) return code;
            codeZu = u; return code = new Viewbox { Stretch = Stretch.Uniform, Child = new Border { Width = 196, Height = 196, CornerRadius = new CornerRadius(18), Background = Brushes.White, Padding = new Thickness(12), Child = QrView(u) } };
        }

        public override Seite Layout()
        {
            int n = share.Files.Count; double rest = Math.Max(0, (share.Until - DateTime.Now).TotalSeconds / PhoneShare.Lifetime.TotalSeconds);
            string was = n == 1 ? System.IO.Path.GetFileName(share.Files[0]) : n + " Dateien";
            return new Seite("call", "Aufs Handy", "teilen") { Haupt = new Haupt { Z = "teilen", Wert = LayoutHilfe.Klemm(rest), Text = Left, Unter = "gilt noch" } }
                .Dazu(new Eigen { Key = "qr", Element = Code(), Rahmen = false },
                    new Liste(new Zeile { Z = n == 1 ? LayoutHilfe.DateiZeichen(was) : "ordner", T = was, U = "Mit der Handy-Kamera scannen, im selben WLAN", R = share.Downloads == 0 ? "" : share.Downloads + "-mal geladen", An = share.Downloads > 0 }),
                    new Knoepfe(new Feld { Z = "weg", T = "Beenden", Haupt = true, Tipp = () => host.StopPhoneShare() }));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "teilen", Wer = "Aufs Handy", Text = Left, Wert = LayoutHilfe.Klemm((share.Until - DateTime.Now).TotalSeconds / PhoneShare.Lifetime.TotalSeconds), Farbe = Tint };
    }

    /// <summary>Discord-Sprachkanal: wer da ist und wer spricht.</summary>
    public sealed partial class DiscordVoiceActivity
    {
        public override Seite Layout()
        {
            var ch = Ch; var alle = ch?.Members.ToList() ?? new System.Collections.Generic.List<VoiceMember>(); bool anruf = ch != null && ch.IsCall;
            var l = new Liste { Leer = "Noch niemand im Kanal" };
            if (alle.Count > 0) l.Zeilen.Add(new Zeile { Z = anruf ? "anruf" : "kopf", T = ch.Name ?? "Discord", U = anruf ? "Anruf verbunden" : "verbunden", R = LayoutHilfe.Zeit(DateTime.Now - ch.JoinedAt) });
            foreach (var m in alle) l.Zeilen.Add(new Zeile { Z = "mensch", T = m.Id == d.SelfId ? "Du" : m.Name, U = m.Speaking ? "spricht" : m.Deafened ? "Ton aus" : m.Muted ? "stumm" : "hört zu", An = m.Speaking, Bild = LayoutHilfe.Netzbild(m.AvatarUrl, Host) });
            var k = new Knoepfe(new Feld { Z = "mikro", T = d.MicOff ? "Stumm" : "Mikro an", An = d.MicOff, Haupt = true, Tipp = LayoutHilfe.Und(Host, d.ToggleMute) }, new Feld { Z = "kopf", T = d.SelfDeaf ? "Ton aus" : "Ton an", An = d.SelfDeaf, Tipp = LayoutHilfe.Und(Host, d.ToggleDeaf) },
                StopStream == null ? null : new Feld { Z = "bild", T = "Stream aus", Tipp = LayoutHilfe.Und(Host, StopStream) }, new Feld { Z = "anruf", T = "Auflegen", Tipp = LayoutHilfe.Und(Host, d.Leave) });
            return new Seite("discord", "Discord", "kopf") { Haupt = new Haupt { Z = "kopf", Text = alle.Count.ToString(), Unter = anruf ? "im Anruf" : "im Kanal" } }.Dazu(l, k);
        }
        public override HinweisDaten Kurz()
        {
            var ch = Ch; var s = ch?.Members.FirstOrDefault(m => m.Speaking);
            return new HinweisDaten { Z = "kopf", Wer = s?.Name ?? ch?.Name ?? "Discord", Text = s != null ? "spricht" : ch != null ? LayoutHilfe.Zeit(DateTime.Now - ch.JoinedAt) : "", Bild = s == null ? null : LayoutHilfe.Netzbild(s.AvatarUrl, Host), Farbe = Blurple, App = "Discord" };
        }
    }

    /// <summary>Laufende Teams-Besprechung.</summary>
    public sealed partial class TeamsActivity
    {
        static string Dauer(TimeSpan d) => d.TotalHours >= 1 ? (int)d.TotalHours + ":" + d.Minutes.ToString("00") + " h" : Ui.Fmt(d);

        public override Seite Layout()
        {
            var m = M; var dauer = DateTime.Now - t.JoinedAt;
            var info = string.Join(" · ", new[] { m.Recording ? "wird aufgenommen" : null, m.Sharing ? "du teilst" : null, m.Muted ? "du bist stumm" : null }.Where(q => q != null));
            var l = new Liste(new Zeile { Z = "gruppe", T = "Besprechung", U = info, R = Ui.Fmt(dauer), An = !m.Muted, Fehler = m.Recording },
                new Zeile { Z = "chat", T = "Chat", U = m.UnreadMessages ? "neue Nachrichten" : "", An = m.UnreadMessages, Tipp = m.CanToggleChat || m.UnreadMessages ? LayoutHilfe.Und(Host, () => t.ToggleChat()) : null },
                new Zeile { Z = "stern", T = "Hand heben", Schalter = m.HandRaised, An = m.HandRaised, Umlegen = m.CanToggleHand ? LayoutHilfe.Und(Host, () => t.ToggleHand()) : null },
                new Zeile { Z = "bild", T = "Unschärfe", Schalter = m.Blurred, Umlegen = m.CanToggleBlur ? LayoutHilfe.Und(Host, () => t.ToggleBlur()) : null });
            if (m.CanReact) foreach (var (name, z, art) in new[] { ("Gefällt mir", "haken", "like"), ("Herz", "herz", "love"), ("Lachen", "sonne", "laugh") }) { var a = art; l.Zeilen.Add(new Zeile { Z = z, T = name, R = "schicken", Tipp = () => t.React(a) }); }
            var k = new Knoepfe(new Feld { Z = "mikro", T = m.Muted ? "Stumm" : "Mikro an", An = m.Muted, Haupt = true, Tipp = m.CanToggleMute ? LayoutHilfe.Und(Host, () => t.ToggleMute()) : null }, new Feld { Z = "bild", T = "Kamera", An = m.VideoOn, Tipp = m.CanToggleVideo ? LayoutHilfe.Und(Host, () => t.ToggleVideo()) : null }, new Feld { Z = "anruf", T = "Verlassen", Tipp = () => t.Leave() });
            return new Seite("teams", "Teams", "gruppe") { Haupt = new Haupt { Z = "gruppe", Text = Dauer(dauer), Unter = m.Muted ? "stumm" : "läuft" } }.Dazu(l, k);
        }
        public override HinweisDaten Kurz() { var m = M; return new HinweisDaten { Z = m.Muted ? "mikro" : "gruppe", Wer = m.HandRaised ? "Hand gehoben" : m.Sharing ? "Du teilst" : "Besprechung", Text = m.Muted ? "stumm" : Dauer(DateTime.Now - t.JoinedAt), Fehler = m.Recording, App = "Teams" }; }
    }
}
