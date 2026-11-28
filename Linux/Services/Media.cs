using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace DynamicIsland.Linux
{
    /// <summary>
    /// Musik über MPRIS (Spotify, Firefox, Chrome, VLC, Rhythmbox …). Liest und steuert die Player mit „playerctl“,
    /// das bei allen gängigen Distributionen als Paket dabei ist.
    /// </summary>
    public sealed class MediaService
    {
        static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        const char Sep = '\u001f';

        public bool Available { get; private set; } = true;
        public bool HasMedia { get; private set; }
        public string Player { get; private set; } = "";
        public string Title { get; private set; } = "";
        public string Artist { get; private set; } = "";
        public string Album { get; private set; } = "";
        public bool Playing { get; private set; }
        public TimeSpan Duration { get; private set; }
        TimeSpan position;
        DateTime positionAt;
        public Bitmap Cover { get; private set; }
        public event Action Changed;
        /// <summary>Neuer Titel (für den kurzen Hinweis).</summary>
        public event Action TrackChanged;

        public bool Demo;
        string artUrl, lastKey, preferred;
        bool busy;
        readonly Dictionary<string, Bitmap> covers = new Dictionary<string, Bitmap>();

        /// <summary>Position hochgerechnet seit der letzten Abfrage (fließender Balken).</summary>
        public TimeSpan Position
        {
            get
            {
                var p = Playing ? position + (DateTime.Now - positionAt) : position;
                if (Duration > TimeSpan.Zero && p > Duration) p = Duration;
                return p < TimeSpan.Zero ? TimeSpan.Zero : p;
            }
        }

        public string AppName => NiceName(Player);

        public async Task RefreshAsync()
        {
            if (busy) return;
            busy = true;
            try
            {
                if (Demo) { DemoTick(); return; }
                string fmt = string.Join(Sep, "{{playerName}}", "{{status}}", "{{xesam:title}}", "{{xesam:artist}}",
                                         "{{xesam:album}}", "{{mpris:artUrl}}", "{{mpris:length}}", "{{position}}");
                var (ok, output) = await RunAsync("-a", "metadata", "--format", fmt);
                if (!ok) { Clear(); return; }
                var rows = output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                                 .Select(l => l.Split(Sep)).Where(p => p.Length >= 8 && p[2].Trim().Length > 0).ToList();
                // spielender Player zuerst, sonst der zuletzt benutzte
                var row = rows.FirstOrDefault(r => r[1] == "Playing" && r[0] == preferred)
                       ?? rows.FirstOrDefault(r => r[1] == "Playing")
                       ?? rows.FirstOrDefault(r => r[0] == preferred)
                       ?? rows.FirstOrDefault();
                if (row == null) { Clear(); return; }
                preferred = row[0];
                Player = row[0];
                Playing = row[1] == "Playing";
                Title = CleanTitle(row[2], out string host);
                Artist = row[3].Trim();
                if (Artist.Length == 0 && host != null) Artist = host;
                Album = row[4].Trim();
                Duration = Micro(row[6]);
                position = Micro(row[7]);
                positionAt = DateTime.Now;
                HasMedia = true;
                string key = Player + "|" + row[2] + "|" + Artist;
                if (key != lastKey)
                {
                    bool first = lastKey == null;
                    lastKey = key;
                    if (!first && Playing) TrackChanged?.Invoke();
                }
                if (row[5] != artUrl) { artUrl = row[5]; await LoadCoverAsync(artUrl); }
            }
            catch (Exception ex) { Program.Log(ex); }
            finally { busy = false; Changed?.Invoke(); }
        }

        void Clear()
        {
            HasMedia = false; Playing = false; Title = Artist = Album = ""; Cover = null; artUrl = null; lastKey = null;
        }

        static TimeSpan Micro(string s) =>
            long.TryParse(s?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long us) && us > 0
                ? TimeSpan.FromTicks(us * 10) : TimeSpan.Zero;

        async Task LoadCoverAsync(string url)
        {
            Cover = null;
            if (string.IsNullOrWhiteSpace(url)) return;
            if (covers.TryGetValue(url, out var c)) { Cover = c; return; }
            try
            {
                Bitmap bmp;
                if (url.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                {
                    string path = new Uri(url).LocalPath;
                    if (!File.Exists(path)) return;
                    using var fs = File.OpenRead(path);
                    bmp = Bitmap.DecodeToWidth(fs, 160);
                }
                else if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    var bytes = await http.GetByteArrayAsync(url);
                    using var ms = new MemoryStream(bytes);
                    bmp = Bitmap.DecodeToWidth(ms, 160);
                }
                else return;
                if (covers.Count > 30) covers.Clear();
                covers[url] = bmp;
                if (url == artUrl) Cover = bmp;
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        // ---- Steuerung ----
        public void PlayPause()
        {
            if (Demo) { Playing = !Playing; position = Position; positionAt = DateTime.Now; Changed?.Invoke(); return; }
            Playing = !Playing;                  // sofort zeigen, die nächste Abfrage bestätigt
            position = Position; positionAt = DateTime.Now;
            Changed?.Invoke();
            Command("play-pause");
        }

        public void Next() { if (Demo) { DemoNext(1); return; } Command("next"); }
        public void Previous() { if (Demo) { DemoNext(-1); return; } Command("previous"); }

        public void Seek(TimeSpan to)
        {
            position = to; positionAt = DateTime.Now; Changed?.Invoke();
            if (Demo) return;
            Command("position", to.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture));
        }

        async void Command(params string[] args)
        {
            if (string.IsNullOrEmpty(Player)) return;
            var all = new List<string> { "-p", Player };
            all.AddRange(args);
            await RunAsync(all.ToArray());
            await Task.Delay(250);
            await RefreshAsync();
        }

        async Task<(bool ok, string output)> RunAsync(params string[] args)
        {
            try
            {
                var psi = new ProcessStartInfo("playerctl") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
                foreach (var a in args) psi.ArgumentList.Add(a);
                using var p = Process.Start(psi);
                var outTask = p.StandardOutput.ReadToEndAsync();
                var errTask = p.StandardError.ReadToEndAsync();
                var done = Task.Run(() => p.WaitForExit(4000));
                if (!await done) { try { p.Kill(); } catch { } return (false, ""); }
                Available = true;
                return (p.ExitCode == 0, await outTask);
            }
            catch (System.ComponentModel.Win32Exception)
            {
                Available = false;             // playerctl nicht installiert
                return (false, "");
            }
        }

        static string NiceName(string player)
        {
            if (string.IsNullOrEmpty(player)) return "";
            string p = player.Split('.')[0].ToLowerInvariant();
            switch (p)
            {
                case "spotify": return "Spotify";
                case "firefox": return "Firefox";
                case "chromium": return "Chromium";
                case "chrome": return "Chrome";
                case "brave": return "Brave";
                case "vlc": return "VLC";
                case "rhythmbox": return "Rhythmbox";
                case "mpv": return "mpv";
                case "elisa": return "Elisa";
                case "amarok": return "Amarok";
                case "strawberry": return "Strawberry";
                case "lollypop": return "Lollypop";
                case "kdeconnect": return "KDE Connect";
            }
            return char.ToUpperInvariant(p[0]) + p.Substring(1);
        }

        // ---- Titel, der nur eine Adresse ist, lesbar machen (wie in der Windows-Version) ----
        static readonly Regex UrlLike = new Regex(@"^(?:[a-z][a-z0-9+.-]*://)?(?<host>[\w-]+(?:\.[\w-]+)+)(?::\d+)?/\S*$", RegexOptions.IgnoreCase);
        static readonly string[] MediaExt = { ".mp3", ".aac", ".m4a", ".ogg", ".opus", ".flac", ".wav", ".mp4", ".webm", ".mkv", ".m3u8", ".pls" };
        static readonly string[] Generic = { "stream", "live", "listen", "index", "play", "playlist", "radio", "audio", "master", "chunklist", "high", "low", "mid" };

        public static string CleanTitle(string title, out string host)
        {
            host = null;
            var t = (title ?? "").Trim();
            var m = UrlLike.Match(t);
            if (!m.Success) return t;
            host = m.Groups["host"].Value.ToLowerInvariant();
            if (host.StartsWith("www.")) host = host.Substring(4);
            string path = t.Substring(m.Groups["host"].Index + m.Groups["host"].Length);
            int q = path.IndexOfAny(new[] { '?', '#' });
            if (q >= 0) path = path.Substring(0, q);
            string file = Uri.UnescapeDataString(path.TrimEnd('/').Split('/').LastOrDefault() ?? "");
            string ext = Path.GetExtension(file).ToLowerInvariant();
            string name = MediaExt.Contains(ext) ? Path.GetFileNameWithoutExtension(file) : "";
            name = name.Replace('_', ' ').Replace('-', ' ').Trim();
            bool useful = name.Length >= 3 && name.Count(char.IsLetter) >= 3 && !Generic.Contains(name.ToLowerInvariant());
            return useful ? name : "Livestream";
        }

        // ---- Demo (für Aufnahmen ohne echte Wiedergabe) ----
        static readonly (string t, string a, int s, uint c1, uint c2)[] DemoTracks =
        {
            ("Midnight Drive", "Neon Coast", 214, 0xFFFF375F, 0xFF5E2BFF),
            ("Golden Hour", "Paper Lanterns", 187, 0xFFFF9F0A, 0xFFFF375F),
            ("Blue Static", "The Low Tides", 243, 0xFF0A84FF, 0xFF30D158),
        };
        int demoIndex;

        void DemoTick()
        {
            if (!HasMedia) DemoNext(0);
            if (Playing && Position >= Duration) DemoNext(1);
        }

        void DemoNext(int step)
        {
            demoIndex = ((demoIndex + step) % DemoTracks.Length + DemoTracks.Length) % DemoTracks.Length;
            var d = DemoTracks[demoIndex];
            HasMedia = true; Player = "spotify"; Title = d.t; Artist = d.a; Album = "";
            Duration = TimeSpan.FromSeconds(d.s);
            position = step == 0 ? TimeSpan.FromSeconds(62) : TimeSpan.Zero;
            positionAt = DateTime.Now;
            Playing = true;
            Cover = DemoCover.Create(d.c1, d.c2);
            if (step != 0) TrackChanged?.Invoke();
            Changed?.Invoke();
        }
    }
}
