using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>
    /// Update-Hinweis der Windows-Version: fragt einmal am Tag bei GitHub nach einem neueren Release (Tag „v…“
    /// mit DynamicIsland.exe). Selbst gebaute Versionen (Ordner bin\…, z. B. über Starten.bat) fragen nie.
    /// Selbst aktualisieren: neue EXE neben die alte laden, austauschen, neu starten.
    /// </summary>
    public static class AppUpdate
    {
        const string Api = "https://api.github.com/repos/SNIWI/DieGeileInsel/releases?per_page=20";
        public const string ReleasesPage = "https://github.com/SNIWI/DieGeileInsel/releases/latest";
        const string Asset = "DynamicIsland.exe";

        public static readonly Version Current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);
        public static string CurrentText => $"{Current.Major}.{Current.Minor}.{Math.Max(0, Current.Build)}";
        static readonly HttpClient http = CreateClient();

        public static string LatestText { get; private set; }
        public static string LatestPage { get; private set; }
        static string latestExe, latestSums;
        const string Sums = "SHA256SUMS.txt";
        /// <summary>So lange bleibt die vorige Version für den Rückweg liegen.</summary>
        const int KeepOldDays = 14;

        static HttpClient CreateClient()
        {
            var c = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd("DieGeileInsel/" + CurrentText);   // ohne persönliche Daten
            return c;
        }

        static string ExePath => Environment.ProcessPath ?? "";

        /// <summary>Selbst gebaut (bin\Debug, bin\Release, obj …) statt heruntergeladen?</summary>
        public static bool IsDevBuild
        {
            get
            {
                var dir = AppContext.BaseDirectory.Replace('/', '\\');
                return dir.IndexOf(@"\bin\", StringComparison.OrdinalIgnoreCase) >= 0 || dir.IndexOf(@"\obj\", StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        /// <summary>Beim Start: die vorige EXE erst nach zwei Wochen aufräumen (bis dahin gibt es einen Weg zurück).</summary>
        public static void CleanupOld(bool justUpdated)
        {
            // direkt nach dem Update beginnt die Frist (Versionen bis 2.5 setzen das Datum beim Austauschen nicht selbst)
            try { var old = ExePath + ".alt"; if (!File.Exists(old)) return; if (justUpdated) File.SetLastWriteTime(old, DateTime.Now); else if ((DateTime.Now - File.GetLastWriteTime(old)).TotalDays > KeepOldDays) File.Delete(old); } catch { }
        }

        /// <summary>Liegt die vorige Version noch da?</summary>
        public static bool CanGoBack => !IsDevBuild && File.Exists(ExePath + ".alt");

        /// <summary>Nummer der liegen gebliebenen Version; nach dem Zurückgehen ist das die neuere.</summary>
        public static Version OtherVersion
        {
            get
            {
                try { var i = FileVersionInfo.GetVersionInfo(ExePath + ".alt"); return new Version(i.FileMajorPart, i.FileMinorPart, i.FileBuildPart); }
                catch { return null; }
            }
        }

        /// <summary>Zur liegen gebliebenen Version wechseln: beide Dateien tauschen und neu starten. Danach die App beenden.</summary>
        public static bool GoBack(Settings s)
        {
            if (!CanGoBack) return false;
            string skipped = s.UpdateSkipped;
            bool older = OtherVersion is not Version o || o < Current;
            try
            {
                if (older) s.Keep(CurrentText);   // die ältere Version kennt neue Felder nicht und ließe sie beim Speichern weg
                SwapAndStart(ExePath, ExePath + ".alt", exe =>
                {
                    s.UpdateSkipped = older ? CurrentText : "";   // ging es zurück: diese Version nicht gleich wieder anbieten
                    s.Save();
                    Restart(exe);
                });
                return true;
            }
            catch (Exception ex)
            {
                Program.Log(ex);
                if (s.UpdateSkipped != skipped) { s.UpdateSkipped = skipped; s.Save(); }
                // der aufgehobene Stand darf liegen bleiben: Beim nächsten Start fehlt nichts, dann wird er nur weggeräumt
                return false;
            }
        }

        /// <summary>Tauschen und starten; startet die andere Version nicht, liegt danach alles wieder wie vorher.</summary>
        public static void SwapAndStart(string exe, string alt, Action<string> start)
        {
            Swap(exe, alt);
            try { start(exe); }
            catch { Swap(exe, alt); throw; }
        }

        /// <summary>Neue Datei an den Platz der laufenden, die laufende als .alt daneben, neue starten. Klappt etwas nicht, bleibt die laufende an ihrem Platz.</summary>
        public static void Replace(string exe, string neu, string alt, Action<string> start)
        {
            if (File.Exists(alt)) File.Delete(alt);
            File.Move(exe, alt);
            try { File.Move(neu, exe); }
            catch { File.Move(alt, exe); throw; }   // zurück, falls das Austauschen scheitert
            try { File.SetLastWriteTime(alt, DateTime.Now); } catch { }   // ab jetzt zählt die Frist fürs Aufräumen
            try { start(exe); }
            catch
            {
                Swap(exe, alt);
                try { File.Delete(alt); } catch { }   // die neue startet nicht: nicht als „andere Version“ anbieten
                throw;
            }
        }

        /// <summary>Zwei Dateien tauschen; klappt der zweite Schritt nicht, ist alles wie vorher.</summary>
        public static void Swap(string exe, string alt)
        {
            string mid = exe + ".tausch";
            if (File.Exists(mid)) File.Delete(mid);
            File.Move(exe, mid);
            try { File.Move(alt, exe); }
            catch { File.Move(mid, exe); throw; }
            File.Move(mid, alt);
            File.SetLastWriteTime(alt, DateTime.Now);
        }

        static void Restart(string exe) =>
            Process.Start(new ProcessStartInfo(exe, "--nach-update") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) });

        /// <summary>Prüfsumme einer Datei aus dem Text von SHA256SUMS.txt („hash  Name“); null = steht nicht drin.</summary>
        public static string SumFor(string text, string name)
        {
            foreach (var line in (text ?? "").Split('\n'))
            {
                var p = line.Trim().Split((char[])null, 2, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length == 2 && p[0].Length == 64 && string.Equals(p[1].Trim().TrimStart('*'), name, StringComparison.OrdinalIgnoreCase)) return p[0].ToLowerInvariant();
            }
            return null;
        }

        public static string HashOf(string file)
        {
            using var f = File.OpenRead(file);
            using var sha = System.Security.Cryptography.SHA256.Create();
            return Convert.ToHexString(sha.ComputeHash(f)).ToLowerInvariant();
        }

        /// <summary>Neuere Version? Gibt die Versionsnummer zurück (oder null). force = auch bei Entwickler-Version / vor Ablauf des Tages.</summary>
        public static async Task<string> CheckAsync(Settings s, bool force = false)
        {
            if (!force && (!s.UpdateCheck || IsDevBuild || (DateTime.Now - s.UpdateLastCheck).TotalHours < 24)) return null;
            s.UpdateLastCheck = DateTime.Now;
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, Api);
                req.Headers.Accept.ParseAdd("application/vnd.github+json");
                using var res = await http.SendAsync(req);
                if (!res.IsSuccessStatusCode) return null;
                if (!(JsonNode.Parse(await res.Content.ReadAsStringAsync()) is JsonArray list)) return null;
                Version best = null; string page = null, exe = null, sums = null;
                foreach (var r in list)
                {
                    string tag = r?["tag_name"]?.GetValue<string>() ?? "";
                    if (tag.Length < 2 || tag[0] != 'v' || !char.IsDigit(tag[1])) continue;   // nur Windows-Releases (nicht linux-v / mac-v)
                    if ((r["draft"]?.GetValue<bool>() ?? false) || (r["prerelease"]?.GetValue<bool>() ?? false)) continue;
                    if (!Version.TryParse(tag.Substring(1), out var v)) continue;
                    string dl = null, sum = null;
                    if (r["assets"] is JsonArray assets)
                        foreach (var a in assets)
                        {
                            var name = a?["name"]?.GetValue<string>();
                            if (string.Equals(name, Asset, StringComparison.OrdinalIgnoreCase)) dl = a["browser_download_url"]?.GetValue<string>();
                            else if (string.Equals(name, Sums, StringComparison.OrdinalIgnoreCase)) sum = a["browser_download_url"]?.GetValue<string>();
                        }
                    if (dl == null) continue;
                    if (best == null || v > best) { best = v; page = r["html_url"]?.GetValue<string>(); exe = dl; sums = sum; }
                }
                if (best == null) return null;
                var cur = new Version(Current.Major, Current.Minor, Math.Max(0, Current.Build));
                var bestN = new Version(best.Major, best.Minor, Math.Max(0, best.Build));
                if (bestN <= cur) return null;
                LatestText = $"{bestN.Major}.{bestN.Minor}.{bestN.Build}";
                LatestPage = page ?? ReleasesPage;
                latestExe = exe;
                latestSums = sums;
                if (!force && s.UpdateSkipped == LatestText) return null;   // von dieser Version zurückgegangen
                // „Später“ gewählt: dieselbe Version erst morgen wieder
                if (!force && s.UpdateSnoozed == LatestText + "|" + DateTime.Today.ToString("yyyy-MM-dd")) return null;
                return LatestText;
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException) { return null; }
            catch (Exception ex) { Program.Log(ex); return null; }
        }

        /// <summary>
        /// Neue EXE laden, alte umbenennen (geht auch, während sie läuft), neue an ihren Platz, neu starten.
        /// false = ging nicht (z. B. keine Schreibrechte im Ordner) → Release-Seite öffnen.
        /// </summary>
        public static async Task<bool> InstallAsync(Action<double> progress)
        {
            if (latestExe == null || IsDevBuild) return false;
            string exe = ExePath, neu = exe + ".neu", alt = exe + ".alt";
            try
            {
                // Prüfsumme vom Release: ohne sie wird nichts ausgetauscht
                string want = latestSums == null ? null : SumFor(await http.GetStringAsync(latestSums), Asset);
                if (want == null) throw new IOException("Keine Prüfsumme beim Release");
                using (var res = await http.GetAsync(latestExe, HttpCompletionOption.ResponseHeadersRead))
                {
                    res.EnsureSuccessStatusCode();
                    long total = res.Content.Headers.ContentLength ?? -1, done = 0;
                    using var src = await res.Content.ReadAsStreamAsync();
                    using var dst = new FileStream(neu, FileMode.Create, FileAccess.Write, FileShare.None);
                    var buf = new byte[81920];
                    int n;
                    while ((n = await src.ReadAsync(buf, 0, buf.Length)) > 0)
                    {
                        await dst.WriteAsync(buf, 0, n);
                        done += n;
                        if (total > 0) progress?.Invoke((double)done / total);
                    }
                    if (total > 0 && done != total) throw new IOException("Download unvollständig");
                }
                // grobe Prüfung: eine Windows-Programmdatei beginnt mit „MZ“ und ist nicht winzig
                var head = new byte[2];
                using (var f = File.OpenRead(neu)) { if (f.Length < 1_000_000 || f.Read(head, 0, 2) != 2 || head[0] != 'M' || head[1] != 'Z') throw new IOException("Datei ist keine EXE"); }
                if (await Task.Run(() => HashOf(neu)) != want) throw new IOException("Prüfsumme stimmt nicht");
                Replace(exe, neu, alt, Restart);
                return true;
            }
            catch (Exception ex)
            {
                Program.Log(ex);
                try { if (File.Exists(neu)) File.Delete(neu); } catch { }
                return false;
            }
        }
    }
}
