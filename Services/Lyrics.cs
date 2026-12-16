using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>Songtext zu einem Song: mit Zeitangaben (Zeile für Zeile mitlaufend), nur als Text, instrumental oder keiner.</summary>
    public sealed class LyricsResult
    {
        public enum Kind { Loading, None, Instrumental, Plain, Synced }
        public Kind State;
        /// <summary>Zeilen mit Startzeit (nur bei Synced), sortiert.</summary>
        public List<(TimeSpan At, string Text)> Lines = new List<(TimeSpan, string)>();
        public string Plain;
        public DateTime Fetched = DateTime.Now;

        public bool HasSynced => State == Kind.Synced && Lines.Count > 0;

        /// <summary>Stimme je Zeile (so lang wie Lines): 0 = erster Sänger (links), 1 = zweiter (rechts), 2 = gemeinsam (Mitte).
        /// Nur gesetzt, wenn der Text Sänger kennzeichnet („Lena: …“) – sonst null.</summary>
        public List<byte> Voices;

        /// <summary>Zeile zur Abspielzeit (leer zwischen zwei Strophen), dazu die nächste Zeile.</summary>
        public string LineAt(TimeSpan pos, out string next, out int index)
        {
            next = null; index = -1;
            if (!HasSynced) return null;
            // etwas früher zeigen, damit man mitlesen kann
            pos += TimeSpan.FromMilliseconds(250);
            int lo = 0, hi = Lines.Count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                if (Lines[mid].At <= pos) { index = mid; lo = mid + 1; } else hi = mid - 1;
            }
            for (int i = index + 1; i < Lines.Count; i++) if (Lines[i].Text.Length > 0) { next = Lines[i].Text; break; }
            return index >= 0 ? Lines[index].Text : "";
        }
    }

    /// <summary>
    /// Songtexte aus der freien Datenbank LRCLIB (lrclib.net, ohne Konto und ohne Schlüssel).
    /// Gefragt wird nur, wenn Songtexte eingeschaltet sind und ein Song läuft –
    /// mit Titel, Interpret und Länge des Songs, sonst nichts. Ergebnisse bleiben im Speicher (letzte 100 Songs).
    /// </summary>
    public sealed class LyricsService
    {
        const string Api = "https://lrclib.net/api/search";
        static readonly HttpClient http = CreateClient();
        readonly Dictionary<string, LyricsResult> cache = new Dictionary<string, LyricsResult>();
        readonly LinkedList<string> order = new LinkedList<string>();
        readonly HashSet<string> running = new HashSet<string>();

        /// <summary>Ein Songtext ist fertig geladen (läuft im Hintergrund-Thread).</summary>
        public event Action Changed;

        static HttpClient CreateClient()
        {
            var c = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
            // LRCLIB bittet um einen Namen mit Projektseite – ohne persönliche Daten
            c.DefaultRequestHeaders.UserAgent.ParseAdd("DieGeileInsel (https://github.com/SNIWI/DieGeileInsel)");
            return c;
        }

        static string Key(string title, string artist) => (Simplify(title) + "|" + MainArtist(artist)).ToLowerInvariant();

        /// <summary>Songtext aus dem Speicher; fehlt er, wird er im Hintergrund geholt (Ergebnis: State = Loading).</summary>
        public LyricsResult For(string title, string artist, TimeSpan duration)
        {
            if (string.IsNullOrWhiteSpace(title)) return null;
            string key = Key(title, artist ?? "");
            lock (cache)
            {
                if (cache.TryGetValue(key, out var r))
                {
                    // Netzfehler: nach 10 Minuten nochmal versuchen
                    if (r.State != LyricsResult.Kind.None || r.Plain != "neterror" || (DateTime.Now - r.Fetched).TotalMinutes < 10) return r;
                    cache.Remove(key);
                }
                if (running.Add(key)) _ = FetchAsync(key, title, artist ?? "", duration);
            }
            return new LyricsResult { State = LyricsResult.Kind.Loading };
        }

        /// <summary>Für Vorführungen: Songtext fest hinterlegen (LRC-Format).</summary>
        public void Put(string title, string artist, string lrc)
        {
            var r = new LyricsResult { State = LyricsResult.Kind.Synced, Lines = ParseLrc(lrc) };
            r.Voices = SplitVoices(r.Lines);
            Store(Key(title, artist), r);
            Changed?.Invoke();
        }

        void Store(string key, LyricsResult r)
        {
            lock (cache)
            {
                running.Remove(key);
                if (!cache.ContainsKey(key)) order.AddLast(key);
                cache[key] = r;
                while (order.Count > 100) { cache.Remove(order.First.Value); order.RemoveFirst(); }
            }
        }

        async Task FetchAsync(string key, string title, string artist, TimeSpan duration)
        {
            var result = new LyricsResult { State = LyricsResult.Kind.None };
            try
            {
                var hit = await SearchAsync(title, artist, duration);
                // zweiter Versuch mit bereinigtem Titel („- Remastered 2011“, „(feat. …)“) und nur dem ersten Interpreten
                if (hit == null && (Simplify(title) != title.Trim() || MainArtist(artist) != artist.Trim()))
                    hit = await SearchAsync(Simplify(title), MainArtist(artist), duration);
                if (hit != null)
                {
                    string synced = hit["syncedLyrics"]?.GetValue<string>();
                    string plain = hit["plainLyrics"]?.GetValue<string>();
                    bool instrumental = hit["instrumental"]?.GetValue<bool>() ?? false;
                    if (!string.IsNullOrWhiteSpace(synced))
                    {
                        result.Lines = ParseLrc(synced);
                        result.Voices = SplitVoices(result.Lines);
                        result.State = result.Lines.Count > 0 ? LyricsResult.Kind.Synced : LyricsResult.Kind.None;
                    }
                    if (result.State != LyricsResult.Kind.Synced)
                    {
                        if (!string.IsNullOrWhiteSpace(plain)) { result.State = LyricsResult.Kind.Plain; result.Plain = plain.Trim(); }
                        else if (instrumental) result.State = LyricsResult.Kind.Instrumental;
                    }
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException) { result.Plain = "neterror"; }
            catch (Exception ex) { Program.Log(ex); }
            Store(key, result);
            Changed?.Invoke();
        }

        /// <summary>Sucht bei LRCLIB und nimmt den Treffer, dessen Länge am besten passt (mit Zeitangaben bevorzugt).</summary>
        static async Task<JsonNode> SearchAsync(string title, string artist, TimeSpan duration)
        {
            string url = Api + "?track_name=" + Uri.EscapeDataString(title.Trim());
            if (!string.IsNullOrWhiteSpace(artist)) url += "&artist_name=" + Uri.EscapeDataString(artist.Trim());
            using var resp = await http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;
            if (JsonNode.Parse(await resp.Content.ReadAsStringAsync()) is not JsonArray list || list.Count == 0) return null;
            double want = duration.TotalSeconds;
            JsonNode best = null; double bestScore = double.MaxValue;
            foreach (var n in list)
            {
                if (n == null) continue;
                double d = n["duration"]?.GetValue<double>() ?? 0;
                double diff = want > 0 && d > 0 ? Math.Abs(d - want) : 0;
                if (want > 0 && d > 0 && diff > 8) continue;   // andere Fassung (Live, Edit …)
                bool synced = !string.IsNullOrWhiteSpace(n["syncedLyrics"]?.GetValue<string>());
                bool plain = !string.IsNullOrWhiteSpace(n["plainLyrics"]?.GetValue<string>());
                double score = diff + (synced ? 0 : plain ? 20 : 40);
                if (score < bestScore) { bestScore = score; best = n; }
            }
            return best;
        }

        static readonly Regex Tag = new Regex(@"^\[(\d{1,3}):(\d{1,2}(?:[.:]\d{1,3})?)\]", RegexOptions.Compiled);

        /// <summary>LRC-Text („[01:23.45] Zeile“, auch mehrere Zeitmarken pro Zeile) in sortierte Zeilen.</summary>
        public static List<(TimeSpan At, string Text)> ParseLrc(string lrc)
        {
            var lines = new List<(TimeSpan, string)>();
            foreach (var raw in (lrc ?? "").Replace("\r", "").Split('\n'))
            {
                string rest = raw.Trim();
                var times = new List<TimeSpan>();
                Match m;
                while ((m = Tag.Match(rest)).Success)
                {
                    double sec = double.Parse(m.Groups[2].Value.Replace(':', '.'), CultureInfo.InvariantCulture);
                    times.Add(TimeSpan.FromMinutes(int.Parse(m.Groups[1].Value)) + TimeSpan.FromSeconds(sec));
                    rest = rest.Substring(m.Length);
                }
                foreach (var t in times) lines.Add((t, rest.Trim()));
            }
            lines.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            return lines;
        }

        static readonly Regex Singer = new Regex(@"^([\p{Lu}][\p{L}\d .&'\-]{0,23}):\s+(\S.*)$", RegexOptions.Compiled);
        static readonly string[] Together = { "beide", "both", "alle", "all", "zusammen", "together", "chor", "chorus" };

        /// <summary>Sänger aus „Name: Zeile“ herauslösen. Die Zeilen bekommen den Text ohne Namen; zurück kommt die Stimme je Zeile
        /// (der Name gilt, bis ein neuer kommt). Weniger als zwei Sänger → null, die Zeilen bleiben unverändert.</summary>
        public static List<byte> SplitVoices(List<(TimeSpan At, string Text)> lines)
        {
            if (lines == null || lines.Count == 0) return null;
            var names = new List<string>();
            int marked = 0;
            foreach (var l in lines)
            {
                var m = Singer.Match(l.Text);
                if (!m.Success) continue;
                marked++;
                var n = m.Groups[1].Value.Trim().ToLowerInvariant();
                if (!Together.Contains(n) && !names.Contains(n)) names.Add(n);
            }
            if (names.Count < 2 || marked < 2) return null;
            var voices = new List<byte>(lines.Count);
            byte cur = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                var m = Singer.Match(lines[i].Text);
                if (m.Success)
                {
                    var n = m.Groups[1].Value.Trim().ToLowerInvariant();
                    cur = Together.Contains(n) ? (byte)2 : (byte)(names.IndexOf(n) % 2);
                    lines[i] = (lines[i].At, m.Groups[2].Value.Trim());
                }
                voices.Add(cur);
            }
            return voices;
        }

        static readonly Regex Noise = new Regex(
            @"\s*[\(\[][^\)\]]*(remaster|live|version|edit|mix|feat\.|ft\.|mono|stereo|deluxe|bonus|explicit|official|video|audio|lyrics?)[^\)\]]*[\)\]]" +
            @"|\s+-\s+[^-]*(remaster|live|version|edit|mix|mono|stereo|deluxe|bonus)[^-]*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>„Song - Remastered 2011 (feat. X)“ → „Song“.</summary>
        public static string Simplify(string title)
        {
            var t = Noise.Replace(title ?? "", "").Trim();
            return t.Length > 0 ? t : (title ?? "").Trim();
        }

        /// <summary>„A, B & C feat. D“ → „A“.</summary>
        public static string MainArtist(string artist)
        {
            var a = artist ?? "";
            foreach (var sep in new[] { ", ", " & ", " feat. ", " ft. ", " x ", " und ", "; " })
            {
                int i = a.IndexOf(sep, StringComparison.OrdinalIgnoreCase);
                if (i > 0) a = a.Substring(0, i);
            }
            return a.Trim();
        }
    }
}
