using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Gemeinsames für die Zelda-Layouts der Seiten: Symbole und Netzbilder kommen aus einem Zwischenspeicher.
    /// Fehlt eins, wird es nach dem Zeichnen geladen; Layout() selbst fasst weder Dateien noch das Netz an.
    /// </summary>
    static class LayoutHilfe
    {
        static readonly Dictionary<string, ImageSource> bilder = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Bild aus dem Speicher; beim ersten Mal null und Laden im Hintergrund des UI-Threads, danach LayoutNeu().</summary>
        static ImageSource Geladen(string key, IslandWindow host, Func<ImageSource> lade)
        {
            if (bilder.TryGetValue(key, out var b)) return b;
            if (host == null) return null;
            if (bilder.Count > 400) bilder.Clear();
            bilder[key] = null;
            host.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                try { var n = lade(); if (n != null && !n.IsFrozen && n.CanFreeze) n.Freeze(); if (n != null && n.IsFrozen) { bilder[key] = n; host.LayoutNeu(); } }
                catch (Exception ex) { Program.Log(ex); }
            }));
            return null;
        }

        /// <summary>Windows-Symbol einer Datei oder eines Programms.</summary>
        public static ImageSource Symbol(string pfad, IslandWindow host) => string.IsNullOrEmpty(pfad) ? null : Geladen("d:" + pfad, host, () => Native.FileIcon(pfad));

        /// <summary>Symbol zum Ziel eines Kurzbefehls (Webseiten und Windows-Links haben keins).</summary>
        public static ImageSource ZielSymbol(string ziel, IslandWindow host) => string.IsNullOrWhiteSpace(ziel) ? null : Geladen("z:" + ziel, host, () => Shortcuts.Resolve(ziel) is string p ? Native.FileIcon(p) : null);

        /// <summary>Kleines Vorschaubild einer Bilddatei.</summary>
        public static ImageSource Vorschau(string pfad, IslandWindow host) => string.IsNullOrEmpty(pfad) ? null : Geladen("v:" + pfad, host, () => ShelfActivity.Thumb(pfad, 160));

        /// <summary>Cover oder Profilbild aus dem Netz; null, solange es noch lädt oder nicht zu haben ist.</summary>
        public static ImageSource Netzbild(string url, IslandWindow host)
        {
            if (string.IsNullOrEmpty(url)) return null;
            if (bilder.TryGetValue("n:" + url, out var b)) return b;
            if (host == null) return null;
            return Geladen("n:" + url, host, () =>
            {
                var img = WebAvatar.Load(url);
                if (img is BitmapImage bi && bi.IsDownloading)
                {
                    // erst nach dem Laden einfrieren (vorher wäre es ein leeres Bild)
                    bi.DownloadCompleted += (s, e) => host.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { if (!bi.IsFrozen && bi.CanFreeze) bi.Freeze(); if (bi.IsFrozen) { bilder["n:" + url] = bi; host.LayoutNeu(); } }));
                    return null;
                }
                return img is BitmapSource s2 && s2.PixelWidth <= 1 ? null : img;
            });
        }

        /// <summary>Nur ein fertiges, eingefrorenes Bild durchlassen.</summary>
        public static ImageSource Fertig(ImageSource b) => b != null && b.IsFrozen ? b : null;

        /// <summary>Aktion ausführen und die Seite gleich neu zeichnen; ein Fehler landet im Protokoll.</summary>
        public static Action Und(IslandWindow host, Action a) => a == null ? null : () => { try { a(); } catch (Exception ex) { Program.Log(ex); } host?.LayoutNeu(); };
        public static Action<double> Und(IslandWindow host, Action<double> a) => a == null ? null : f => { try { a(f); } catch (Exception ex) { Program.Log(ex); } host?.LayoutNeu(); };

        public static string Prozent(double f) => Math.Round(Math.Max(0, f) * 100) + " %";
        public static double Klemm(double f) => double.IsNaN(f) ? 0 : Math.Max(0, Math.Min(1, f));
        /// <summary>Text auf n Zeichen kürzen (für die runde Karte).</summary>
        public static string Kurz(string s, int n) { s = (s ?? "").Trim(); return s.Length <= n ? s : s.Substring(0, n - 1).TrimEnd() + "…"; }
        public static string Zeit(TimeSpan t) => Ui.Fmt(t);
        /// <summary>„4 Std.“ oder „35 Min.“.</summary>
        public static string Dauer(TimeSpan t) => t.TotalMinutes < 60 ? Math.Max(1, (int)Math.Round(t.TotalMinutes)) + " Min." : (t.Minutes >= 15 && t.TotalHours < 9.75 ? t.TotalHours.ToString("0.0", Ui.De) : Math.Round(t.TotalHours).ToString("0")) + " Std.";
        /// <summary>„jetzt“, „14:10“, „gestern“ oder „22.12.“.</summary>
        public static string Wann(DateTime t)
        {
            var n = DateTime.Now; if ((n - t).TotalSeconds < 60) return "jetzt";
            return t.Date == n.Date ? t.ToString("HH:mm") : t.Date == n.Date.AddDays(-1) ? "gestern" : t.ToString("dd.MM.");
        }

        static readonly string[] bildEndung = { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tif", ".tiff", ".svg", ".heic", ".ico" };
        static readonly string[] tonEndung = { ".mp3", ".wav", ".flac", ".m4a", ".ogg", ".aac" };
        static readonly string[] textEndung = { ".txt", ".md", ".rtf", ".doc", ".docx", ".odt" };
        /// <summary>Zeichen zu einem Dateinamen.</summary>
        public static string DateiZeichen(string name)
        {
            string e = System.IO.Path.GetExtension(name ?? "").ToLowerInvariant();
            return bildEndung.Contains(e) ? "bild" : tonEndung.Contains(e) ? "musik" : textEndung.Contains(e) ? "text" : "datei";
        }

        static readonly (string Teil, string Z)[] appZeichen =
        {
            ("spotify", "musik"), ("vlc", "musik"), ("music", "musik"), ("musik", "musik"), ("itunes", "musik"),
            ("discord", "chat"), ("whatsapp", "chat"), ("telegram", "chat"), ("signal", "chat"), ("slack", "chat"),
            ("teams", "gruppe"), ("zoom", "gruppe"), ("chrome", "welt"), ("msedge", "welt"), ("edge", "welt"), ("firefox", "welt"), ("opera", "welt"), ("brave", "welt"), ("browser", "welt"),
            ("explorer", "ordner"), ("outlook", "brief"), ("mail", "brief"), ("thunderbird", "brief"), ("calc", "rechner"), ("rechner", "rechner"),
            ("terminal", "terminal"), ("cmd", "terminal"), ("powershell", "terminal"), ("notepad", "text"), ("word", "text"), ("code", "text"),
            ("photo", "bild"), ("paint", "bild"), ("gimp", "bild"), ("claude", "claude"), ("setting", "zahnrad"), ("einstellung", "zahnrad"), ("taskmgr", "chip"), ("karte", "karte"), ("maps", "karte"),
        };
        /// <summary>Passendes Zeichen zu einem Programm (Name oder Pfad).</summary>
        public static string AppZeichen(string name, string sonst = "apps")
        {
            string n = (name ?? "").ToLowerInvariant(); if (n.Contains("\\")) n = System.IO.Path.GetFileNameWithoutExtension(n);
            foreach (var (t, z) in appZeichen) if (n.Contains(t)) return z;
            return sonst;
        }

        static string welleZu; static List<double> welle = new List<double>();
        /// <summary>Wellenform im Player: gezeichnet, nicht gemessen. Jeder Titel hat immer dieselbe.</summary>
        public static List<double> Welle(string titel)
        {
            titel ??= ""; if (titel == welleZu) return welle;
            uint h = 2166136261; foreach (char c in titel) h = (h ^ c) * 16777619;
            var l = new List<double>(24); for (int i = 0; i < 24; i++) { h ^= h << 13; h ^= h >> 17; h ^= h << 5; l.Add(3 + h % 8); }
            welleZu = titel; return welle = l;
        }
    }

    public partial class IslandWindow
    {
        /// <summary>Kann auf diese Nachricht aus dem Verlauf geantwortet werden?</summary>
        public bool AntwortGeht(MsgItem m) => m != null && !m.Call && !string.IsNullOrWhiteSpace(m.Title) && CanReply(m.App, m.Aumid);
        /// <summary>Antwort aus der Seite „Nachrichten“: derselbe Weg wie beim Antworten auf einen Hinweis.</summary>
        public void AntworteAuf(MsgItem m, string text)
        {
            if (!AntwortGeht(m) || string.IsNullOrWhiteSpace(text)) return;
            SendReply(new ReplyActivity(this, m.App, m.Title, m.Body, m.IconUrl, null, m.Aumid, m.Accent) { Host = this }, text.Trim());
        }
    }
}
