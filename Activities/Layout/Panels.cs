using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>Kurzbefehle als Raster.</summary>
    public sealed partial class ShortcutsActivity
    {
        static string Zeichen(ShortcutConfig s)
        {
            string z = (s.Target ?? "").ToLowerInvariant();
            if (z.StartsWith("http")) return "welt";
            if (z.StartsWith("ms-screenclip")) return "bild";
            if (z.StartsWith("shell:")) return "ordner";
            return LayoutHilfe.AppZeichen(z, LayoutHilfe.AppZeichen(s.Name, z.Contains("\\") && Path.GetExtension(z) == "" ? "ordner" : "link"));
        }

        public override Seite Layout()
        {
            var items = Items.Take(Shortcuts.MaxShown).ToList();
            var s = new Seite("shortcuts", "Kurzbefehle", "link") { Haupt = new Haupt { Z = "link", Text = items.Count.ToString(), Unter = items.Count == 1 ? "Kurzbefehl" : "Kurzbefehle" } };
            var r = new Raster(items.Count <= 6 ? 3 : 4) { Leer = "Noch keine Kurzbefehle" };
            foreach (var i in items) { var sc = i; r.Felder.Add(new Feld { Z = Zeichen(sc), T = sc.Name ?? "", Bild = LayoutHilfe.ZielSymbol(sc.Target, host), Tipp = () => host.RunShortcut(sc) }); }
            return s.Dazu(r, new Knoepfe(new Feld { Z = items.Count == 0 ? "plus" : "stift", T = items.Count == 0 ? "Anlegen" : "Bearbeiten", Haupt = true, Tipp = () => host.OpenSetup() }));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "link", Wer = "Kurzbefehle", Text = Items.Count > 0 ? Math.Min(Items.Count, Shortcuts.MaxShown).ToString() : "" };
    }

    /// <summary>Laufende und neueste Downloads.</summary>
    public sealed partial class DownloadsActivity
    {
        // Größe und Alter beim Laden festhalten, damit Layout() die Dateien nicht anfasst
        List<(string Pfad, string Name, string Groesse, DateTime Wann)> fertige = new List<(string, string, string, DateTime)>();
        List<FileInfo> fertigeAus; string aktivWar;

        void LayoutLaden() { Reload(); fertigeAus = null; host.LayoutNeu(); }
        public override void LayoutAuf() { aktivWar = null; if (files.Count == 0) LayoutLaden(); }

        public override Seite Layout()
        {
            var aktiv = host.Downloads.Active.Values.Where(d => !d.Done).OrderByDescending(d => d.Started).ToList();
            // ein Download ist dazugekommen oder fertig: Ordner einmal neu lesen, nach dem Zeichnen
            string jetzt = string.Join("|", aktiv.Select(d => d.Key)); if (aktivWar != null && aktivWar != jetzt) host.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(LayoutLaden)); aktivWar = jetzt;
            if (fertigeAus != files)
            {
                fertigeAus = files; fertige.Clear();
                foreach (var f in files) try { fertige.Add((f.FullName, f.Name, DownloadWatcher.FormatSize(f.Length), DownloadWatcher.Latest(f))); } catch (IOException) { }
            }
            var l = new Liste { Leer = "Noch keine Dateien im Downloads-Ordner" };
            foreach (var d in aktiv) l.Zeilen.Add(new Zeile { Z = LayoutHilfe.DateiZeichen(d.Name), T = d.Name ?? "", U = DownloadWatcher.FormatSize(d.Size) + (d.Speed > 1 ? " · " + SystemMonitor.Rate(d.Speed) : ""), R = "lädt", An = true });
            foreach (var f in fertige)
            {
                string p = f.Pfad;
                l.Zeilen.Add(new Zeile { Z = LayoutHilfe.DateiZeichen(f.Name), T = f.Name, U = DownloadWatcher.Ago(f.Wann), R = f.Groesse, Bild = LayoutHilfe.Symbol(p, host), Tipp = () => host.OpenFile(p), Rechts = () => host.ShowInFolder(p) });
            }
            var h = aktiv.Count > 0 ? new Haupt { Z = "laden", Text = Kompakt(aktiv.Sum(d => d.Size)), Unter = aktiv.Count == 1 ? "lädt" : aktiv.Count + " laden" } : new Haupt { Z = "laden", Text = fertige.Count.ToString(), Unter = fertige.Count == 1 ? "neue Datei" : "neueste" };
            return new Seite("downloads", "Downloads", "laden") { Haupt = h }.Dazu(l, new Knoepfe(new Feld { Z = "ordner", T = "Ordner öffnen", Haupt = true, Tipp = host.OpenDownloadsFolder }));
        }
        static string Kompakt(long b) => b < 1 << 20 ? Math.Max(1, b / 1024) + " KB" : b < 1L << 30 ? Math.Round(b / 1048576.0) + " MB" : (b / 1073741824.0).ToString("0.0", Ui.De) + " GB";

        public override HinweisDaten Kurz()
        {
            var a = host.Downloads.Active.Values.Where(d => !d.Done).OrderByDescending(d => d.Started).FirstOrDefault();
            return new HinweisDaten { Z = "laden", Wer = a?.Name ?? "Downloads", Text = a != null ? Kompakt(a.Size) : "" };
        }
    }

    /// <summary>Ton: Gesamt, Mikrofon, Apps und Ausgabegeräte.</summary>
    public sealed partial class SoundActivity
    {
        const int LayoutApps = 4;   // mehr passt nicht auf die Seite; der Rest steht unter „Alles“
        string ausgabeWar;

        /// <summary>Werte der Apps übernehmen, für die es keine gebaute Zeile gibt.</summary>
        void LayoutWerte(List<AppAudio> next)
        {
            foreach (var a in apps)
            {
                if (appRows.Any(r => r.app == a)) continue;
                var f = next.FirstOrDefault(x => string.Equals(x.Key, a.Key, StringComparison.OrdinalIgnoreCase)); if (f == null || f == a) continue;
                a.Vols.Clear(); a.Vols.AddRange(f.Vols); a.Volume = f.Volume; a.Muted = f.Muted;
            }
        }

        static string GeraetKurz(string name) { name = System.Text.RegularExpressions.Regex.Replace((name ?? "").Trim(), "^\\d+ ?- ?", ""); int i = name.IndexOf(" (", StringComparison.Ordinal); return i > 0 ? name.Substring(0, i) : name; }
        static string GeraetInnen(string name) { int i = (name ?? "").IndexOf(" (", StringComparison.Ordinal); return i > 0 ? name.Substring(i + 2).TrimEnd(')', ' ') : name; }
        static string GeraetZeichen(string name)
        {
            string n = (name ?? "").ToLowerInvariant();
            return n.Contains("kopf") || n.Contains("head") || n.Contains("airpods") || n.Contains("buds") ? "kopf" : n.Contains("monitor") || n.Contains("display") || n.Contains("hdmi") || n.Contains("nvidia") || System.Text.RegularExpressions.Regex.IsMatch(n, "^\\d+ ?- ?") ? "bild" : "ton";
        }

        public override void LayoutAuf() { if (outs.Count == 0) Reload(); ausgabeWar = audio.OutputName; }

        public override Seite Layout()
        {
            // Apps einmal pro Sekunde neu lesen (sonst macht das nur die gebaute Ansicht), Geräte beim Wechsel der Ausgabe
            if ((DateTime.Now - appsAt).TotalSeconds >= 1) { appsAt = DateTime.Now; RefreshApps(); }
            if (ausgabeWar != audio.OutputName) { ausgabeWar = audio.OutputName; outs = audio.OutputDevices(); }

            double v = audio.Volume ?? 0; bool stumm = audio.Muted == true, micStumm = audio.MicMuted == true;
            var r = new Regler(new Schieber { Z = "ton", T = "Gesamt", W = stumm ? 0 : v, Text = stumm ? "stumm" : LayoutHilfe.Prozent(v), Schreibe = LayoutHilfe.Prozent, Setze = f => audio.SetVolume((float)f), Tipp = LayoutHilfe.Und(host, audio.ToggleMute) });
            if (audio.MicVolume is float mv) r.Zeilen.Add(new Schieber { Z = "mikro", T = "Mikrofon", W = micStumm ? 0 : mv, Text = micStumm ? "stumm" : LayoutHilfe.Prozent(mv), Schreibe = LayoutHilfe.Prozent, Setze = f => audio.SetMicVolume((float)f), Tipp = LayoutHilfe.Und(host, audio.ToggleMicMute) });
            foreach (var x in apps.Take(LayoutApps)) { var a = x; r.Zeilen.Add(new Schieber { Z = LayoutHilfe.AppZeichen(a.Exe ?? a.Name, "musik"), T = a.Name, W = a.Muted ? 0 : a.Volume, Text = a.Muted ? "stumm" : LayoutHilfe.Prozent(a.Volume), Schreibe = LayoutHilfe.Prozent, Setze = f => AppVolume.SetVolume(a, (float)f), Tipp = LayoutHilfe.Und(host, () => AppVolume.ToggleMute(a)) }); }

            Raster g = null; var wahl = outs.Take(6).ToList();
            if (wahl.Count > 0)
            {
                g = new Raster(3); var doppelt = wahl.GroupBy(o => GeraetKurz(o.Name)).Where(q => q.Count() > 1).Select(q => q.Key).ToHashSet();
                foreach (var o in wahl) { var dev = o; string k = GeraetKurz(dev.Name); g.Felder.Add(new Feld { Z = GeraetZeichen(dev.Name), T = doppelt.Contains(k) ? GeraetInnen(dev.Name) : k, An = dev.IsDefault, Tipp = LayoutHilfe.Und(host, () => host.SwitchOutput(this, dev)) }); }
            }
            var s = new Seite("sound", "Ton", "ton")
            {
                Haupt = new Haupt { Z = "ton", Wert = stumm ? 0 : v, Text = stumm ? "stumm" : LayoutHilfe.Prozent(v), Unter = LayoutHilfe.Kurz(GeraetKurz(audio.OutputName), 12) },
                Alles = apps.Count > LayoutApps ? () => host.LayoutKlassisch() : null
            };
            return s.Dazu(r, g, new Knoepfe(new Feld { Z = "ton", T = "Mixer", Haupt = true, Tipp = () => IslandWindow.Open("ms-settings:apps-volume") }, new Feld { Z = "zahnrad", T = "Einstellungen", Tipp = () => IslandWindow.Open("ms-settings:sound") }));
        }
        public override HinweisDaten Kurz() { bool stumm = audio.Muted == true; double v = audio.Volume ?? 0; return new HinweisDaten { Z = "ton", Wer = "Ton", Text = stumm ? "stumm" : LayoutHilfe.Prozent(v), Wert = stumm ? 0 : v }; }
    }

    /// <summary>Zwischenablage-Verlauf.</summary>
    public sealed partial class ClipboardActivity
    {
        sealed class Karte { public string Z, T, Art; public Color? Farbe; }
        // Die Vorschau eines langen Textes nur einmal rechnen
        static readonly ConditionalWeakTable<ClipItem, Karte> karten = new ConditionalWeakTable<ClipItem, Karte>();

        static Karte KarteZu(ClipItem c) => karten.GetValue(c, i =>
        {
            var k = new Karte { T = i.Preview, Z = "text", Art = "Text" };
            if (i.Image != null) { k.Z = "bild"; k.Art = "Bild"; k.T = "Bild"; k.Art = i.Image.PixelWidth + " × " + i.Image.PixelHeight; }
            else if (i.Files != null) { k.Z = i.Files.Length == 1 ? LayoutHilfe.DateiZeichen(i.Files[0]) : "ordner"; k.Art = i.Files.Length == 1 ? "Datei" : "Dateien"; }
            else if (i.Secret) { k.Z = "schloss"; k.Art = "verdeckt"; }
            else
            {
                string t = (i.Text ?? "").Length > 400 ? "" : i.Text.Trim();
                if (System.Text.RegularExpressions.Regex.IsMatch(t, "^#([0-9a-fA-F]{6}|[0-9a-fA-F]{3})$")) { if (t.Length == 4) t = "#" + t[1] + t[1] + t[2] + t[2] + t[3] + t[3]; k.Z = "farbe"; k.Art = "Farbe"; k.Farbe = Farben.Lies(t.ToUpperInvariant()); }
                else if (t.Length > 0 && !t.Contains(' ') && !t.Contains('\n') && (t.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || t.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || t.StartsWith("www.", StringComparison.OrdinalIgnoreCase))) { k.Z = "link"; k.Art = "Link"; k.T = System.Text.RegularExpressions.Regex.Replace(k.T, "^https?://(www\\.)?", ""); }
            }
            return k;
        });

        public override Seite Layout()
        {
            var alle = host.ClipHistory; int n = alle.Count;
            var l = new Liste { Leer = "Noch nichts kopiert" };
            for (int i = 0; i < n; i++)
            {
                var item = alle[i]; var k = KarteZu(item);
                l.Zeilen.Add(new Zeile { Z = k.Z, T = k.T, U = k.Art, R = LayoutHilfe.Wann(item.At), Farbe = k.Farbe, An = i == 0, Bild = LayoutHilfe.Fertig(item.Image), Tipp = LayoutHilfe.Und(host, () => host.UseClip(item, true)), Rechts = LayoutHilfe.Und(host, () => host.UseClip(item, false)) });
            }
            return new Seite("clipboard", "Zwischenablage", "kopieren") { Haupt = new Haupt { Z = "kopieren", Text = n.ToString(), Unter = n == 1 ? "Eintrag" : "Einträge" } }
                .Dazu(l, n == 0 ? null : new Knoepfe(new Feld { Z = "weg", T = "Leeren", Haupt = true, Tipp = LayoutHilfe.Und(host, host.ClearClipHistory) }));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "kopieren", Wer = "Zwischenablage", Text = host.ClipHistory.Count > 0 ? host.ClipHistory.Count.ToString() : "" };
    }

    /// <summary>Nachrichten-Verlauf mit Antwortzeile.</summary>
    public sealed partial class MessagesActivity
    {
        /// <summary>Alles danach gilt als neu: seit dem letzten Öffnen der Seite.</summary>
        static DateTime gesehen = DateTime.MinValue, neuAb = DateTime.MinValue;
        MsgItem ziel;   // an wen gerade getippt wird; bleibt, auch wenn inzwischen jemand anderes schreibt

        public override void LayoutAuf() { neuAb = gesehen; gesehen = DateTime.Now; ziel = null; }

        public override Seite Layout()
        {
            var alle = host.MsgHistory; int n = Math.Min(MaxRows, alle.Count), neu = 0;
            var l = new Liste { Leer = "Noch keine Nachrichten" }; MsgItem an = ziel;
            for (int i = 0; i < n; i++)
            {
                var item = alle[i]; bool frisch = item.At > neuAb; if (frisch) neu++;
                if (an == null && host.AntwortGeht(item)) an = item;
                l.Zeilen.Add(new Zeile
                {
                    Z = item.Call ? "anruf" : (item.Title ?? "").Contains("(#") ? "gruppe" : "mensch", T = string.IsNullOrWhiteSpace(item.Title) ? item.App ?? "" : item.Title,
                    U = string.IsNullOrWhiteSpace(item.Body) ? item.Call ? "Anruf" : item.App ?? "" : LayoutHilfe.Kurz(item.Body.Replace("\r", "").Replace('\n', ' '), 90),
                    R = item.At.ToString("HH:mm"), An = frisch, Farbe = item.Accent, Bild = LayoutHilfe.Fertig(AppIcons.Get(item.Aumid, item.App)), Tipp = () => host.OpenMessage(item)
                });
            }
            Eingabe e = null;
            if (an != null)
            {
                var wer = an;
                e = new Eingabe { Key = "antwort", Text = "Antwort an " + LayoutHilfe.Kurz(wer.Title, 18) + " …", Tippt = t => ziel = string.IsNullOrEmpty(t) ? null : wer, Sende = t => { ziel = null; host.AntworteAuf(wer, t); host.LayoutNeu(); } };
            }
            return new Seite("messages", "Nachrichten", "chat") { Haupt = new Haupt { Z = "chat", Text = (neu > 0 ? neu : n).ToString(), Unter = neu > 0 ? "neu" : n == 1 ? "Nachricht" : "Nachrichten" } }
                .Dazu(l, e, n == 0 ? null : new Knoepfe(new Feld { Z = "weg", T = "Leeren", Haupt = true, Tipp = LayoutHilfe.Und(host, host.ClearMsgHistory) }));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "chat", Wer = "Nachrichten", Text = host.MsgHistory.Count > 0 ? host.MsgHistory.Count.ToString() : "" };
    }

    /// <summary>Offene Fenster.</summary>
    public sealed partial class AppSwitcherActivity
    {
        public override void LayoutAuf() { if (windows.Count == 0) Reload(); }

        public override Seite Layout()
        {
            var r = new Raster(4) { Leer = "Keine offenen Fenster" };
            foreach (var w in windows) { var win = w; r.Felder.Add(new Feld { Z = LayoutHilfe.AppZeichen(win.ExePath ?? win.Title), T = win.Title, Bild = LayoutHilfe.Symbol(win.ExePath, host), Tipp = () => host.SwitchTo(win.Handle) }); }
            return new Seite("apps", "Offene Apps", "apps") { Haupt = new Haupt { Z = "apps", Text = windows.Count.ToString(), Unter = "Fenster" } }.Dazu(r);
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "apps", Wer = "Apps", Text = windows.Count > 0 ? windows.Count.ToString() : "" };
    }

    /// <summary>Helligkeit je Bildschirm.</summary>
    public sealed partial class BrightnessActivity
    {
        public override void LayoutAuf() { if (displays == null) Reload(); }

        public override Seite Layout()
        {
            var d = displays; bool leer = d == null || d.Count == 0; double v = leer ? 0 : d[0].Fraction;
            var s = new Seite("brightness", "Helligkeit", "sonne") { Haupt = new Haupt { Z = "sonne", Wert = leer ? null : v, Text = leer ? d == null ? "…" : "–" : LayoutHilfe.Prozent(v), Unter = leer ? "Bildschirm" : LayoutHilfe.Kurz(d[0].Name, 12) } };
            if (leer) s.Dazu(new Liste { Leer = d == null ? "Bildschirme werden gesucht …" : "Kein Bildschirm lässt sich regeln. Am Monitor muss „DDC/CI“ an sein." });
            else
            {
                var r = new Regler();
                foreach (var x in d) { var disp = x; r.Zeilen.Add(new Schieber { Z = "bild", T = disp.Name, W = disp.Fraction, Text = LayoutHilfe.Prozent(disp.Fraction), Schreibe = LayoutHilfe.Prozent, Setze = f => Brightness.Set(disp, f) }); }
                s.Dazu(r);
            }
            return s.Dazu(new Knoepfe(new Feld { Z = "mond", T = "Nachtmodus", Haupt = !leer || d == null, Tipp = () => IslandWindow.Open("ms-settings:nightlight") }, new Feld { Z = "bild", T = "Anzeige", Haupt = leer && d != null, Tipp = () => IslandWindow.Open("ms-settings:display") }));
        }
        public override HinweisDaten Kurz() { bool da = displays != null && displays.Count > 0; return new HinweisDaten { Z = "sonne", Wer = "Helligkeit", Text = da ? LayoutHilfe.Prozent(displays[0].Fraction) : "", Wert = da ? displays[0].Fraction : null }; }
    }
}
