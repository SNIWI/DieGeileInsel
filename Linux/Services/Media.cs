using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Medien wie unter Windows (gleiche Schnittstelle wie MediaService.cs der Windows-Version), aber über MPRIS:
    /// alle Player am Sitzungsbus (Spotify, Firefox, Chrome, VLC …) direkt per busctl, ersatzweise playerctl.
    /// Mit D-Bus-Signalen kommen Titelwechsel sofort an.
    /// </summary>
    public sealed partial class MediaService
    {
        static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        const char Sep = '\u001f';
        readonly Dispatcher ui;

        public string Title = "", Artist = "", AppId = "";
        public Bitmap Art;
        public Color Accent = Colors.White;
        public bool Playing;
        public bool CanShuffle, CanRepeat, Shuffle;
        public int Repeat; // 0 = aus, 1 = Titel, 2 = Liste
        public TimeSpan Position, Duration;
        public DateTime LastPlayingAt = DateTime.MinValue;

        public bool HasSession => current != null || Fake;

        // ---- Vorführen ohne echte Wiedergabe (Test-Route „lyrics“): fester Beispielsong, Zeit läuft ----
        public bool Fake { get; private set; }

        public void StartFake(string title, string artist, TimeSpan duration)
        {
            Fake = true;
            Title = title; Artist = artist; AppId = "Die Geile Insel";
            Provider = null; Site = null; current = null;
            Art = null; Accent = Color.FromRgb(0xBF, 0x5A, 0xF2);
            Duration = duration; Position = TimeSpan.Zero;
            pos = TimeSpan.Zero; posAt = DateTime.Now;
            Playing = true; LastPlayingAt = DateTime.Now;
            CanShuffle = CanRepeat = false;
        }

        public void StopFake()
        {
            if (!Fake) return;
            Fake = false;
            Title = Artist = ""; Playing = false; artKey = "";
            _ = RefreshPropsAsync();
        }
        public bool KeepPlayer = true;
        public bool ShouldShow => HasSession && !string.IsNullOrWhiteSpace(Title) &&
                                  (Playing || PinnedAppId != null || (DateTime.Now - LastPlayingAt).TotalMinutes < (KeepPlayer ? 3 : 1));

        /// <summary>Weg zu den Playern: „dbus“ oder „playerctl“; leer = keiner.</summary>
        public string Backend { get; private set; } = "";
        public bool Live => monitor != null && !monitor.HasExited;

        sealed class Row
        {
            public string Bus, Player, Status, Title, Artist, Album, Art, TrackId, Url, Identity, Desktop, Loop;
            public TimeSpan Length, Pos;
            public bool CanShuffle, CanLoop, Shuffle;
        }

        Row current;
        List<Row> rows = new List<Row>();
        TimeSpan pos; DateTime posAt;
        string artKey = "";
        bool refreshing, kickQueued;
        Process monitor;
        DateTime monitorFailed = DateTime.MinValue;
        int busFails;
        readonly Dictionary<string, Bitmap> covers = new Dictionary<string, Bitmap>();

        public MediaService(Dispatcher d) { ui = d; }

        public async Task InitAsync()
        {
            if (Program.Demo) { DemoNext(0); return; }
            await RefreshPropsAsync();
        }

        public string PinnedAppId { get; private set; }

        public sealed class Source { public string AppId, Name, Title, Artist; public bool Playing, Current; }

        public async Task<List<Source>> SourcesAsync()
        {
            if (Program.Demo) return new List<Source> { new Source { AppId = "spotify", Name = "Spotify", Title = Title, Artist = Artist, Playing = Playing, Current = true } };
            await ReadAsync();
            return rows.Where(r => !string.IsNullOrWhiteSpace(r.Title)).GroupBy(r => r.Player).Select(g => g.First()).Select(r => new Source
            {
                AppId = r.Player, Name = NameOfRow(r), Title = CleanTitle(r.Title, out _), Artist = r.Artist ?? "",
                Playing = r.Status == "Playing", Current = current != null && current.Player == r.Player,
            }).ToList();
        }

        public void Select(string appId)
        {
            PinnedAppId = string.IsNullOrEmpty(appId) ? null : appId;
            PickSession();
            _ = RefreshPropsAsync();
        }

        /// <summary>Wählt wie unter Windows: fest gewählt › spielt (Spotify zuerst) › bisheriger pausiert › Spotify › irgendeiner.</summary>
        public void PickSession()
        {
            var all = rows.Where(r => !string.IsNullOrWhiteSpace(r.Title)).ToList();
            Row best = null;
            if (PinnedAppId != null)
            {
                best = all.FirstOrDefault(r => r.Player == PinnedAppId);
                if (best == null) PinnedAppId = null;
            }
            best ??= all.FirstOrDefault(r => r.Status == "Playing" && IsSpotify(r.Player))
                  ?? all.FirstOrDefault(r => r.Status == "Playing")
                  ?? (current != null ? all.FirstOrDefault(r => r.Player == current.Player) : null)
                  ?? all.FirstOrDefault(r => IsSpotify(r.Player))
                  ?? all.FirstOrDefault();
            current = best;
            AppId = best?.Player ?? "";
        }

        static bool IsSpotify(string p) => (p ?? "").IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0;

        public async Task RefreshPropsAsync()
        {
            if (Fake) return;
            if (Program.Demo) { DemoTick(); return; }
            if (refreshing) return;
            refreshing = true;
            try
            {
                await ReadAsync();
                PickSession();
                Apply();
                var r = current;
                if (r == null) { Title = Artist = ""; Art = null; artKey = ""; return; }
                string key = r.Title + "|" + r.Artist + "|" + r.Player + "|" + r.Art;
                if (key != artKey)
                {
                    artKey = key;
                    Provider = DetectProvider(r);
                    Site = SiteOf(r.Url);
                    var bmp = await LoadCoverAsync(r.Art);
                    if (key != artKey) return;
                    Art = bmp;
                    Accent = bmp != null ? AccentOf(bmp) : Colors.White;
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            finally { refreshing = false; }
        }

        /// <summary>Werte des gewählten Players übernehmen; Position wird zwischen Abfragen hochgerechnet.</summary>
        void Apply()
        {
            var r = current;
            if (r == null) { Playing = false; return; }
            Playing = r.Status == "Playing";
            if (Playing) LastPlayingAt = DateTime.Now;
            Title = CleanTitle(r.Title, out string host);
            Artist = (r.Artist ?? "").Trim();
            if (Artist.Length == 0 && host != null) Artist = host;
            Duration = r.Length;
            pos = r.Pos; posAt = DateTime.Now;
            CanShuffle = r.CanShuffle; CanRepeat = r.CanLoop; Shuffle = r.Shuffle;
            Repeat = r.Loop == "Track" ? 1 : r.Loop == "Playlist" ? 2 : 0;
            Poll();
        }

        public void Poll()
        {
            if (Fake)
            {
                var fp = Playing ? pos + (DateTime.Now - posAt) : pos;
                if (fp >= Duration) { pos = fp = TimeSpan.Zero; posAt = DateTime.Now; }
                Position = fp;
                if (Playing) LastPlayingAt = DateTime.Now;
                return;
            }
            if (Program.Demo) { DemoTick(); }
            var p = Playing ? pos + (DateTime.Now - posAt) : pos;

            if (Duration > TimeSpan.Zero && p > Duration) p = Duration;
            Position = p < TimeSpan.Zero ? TimeSpan.Zero : p;
            if (Playing) LastPlayingAt = DateTime.Now;
            // ohne Signale gelegentlich nachfragen (neue Player, Spulen in der App)
            if (!Program.Demo && !Live && (DateTime.Now - lastRead).TotalSeconds > 1.5) _ = RefreshPropsAsync();
            else if (!Program.Demo && Live && (DateTime.Now - lastRead).TotalSeconds > 4) _ = RefreshPropsAsync();
        }

        DateTime lastRead = DateTime.MinValue;

#if !MACOS
        async Task ReadAsync()
        {
            lastRead = DateTime.Now;
            List<Row> list = null;
            if (Bus.Available && busFails < 3)
            {
                list = await ReadBusAsync();
                if (list != null) { busFails = 0; Backend = "dbus"; EnsureMonitor(); }
                else busFails++;
            }
            if (list == null) { list = await ReadPlayerctlAsync(); if (list != null) Backend = "playerctl"; }
            if (list == null) Backend = "";
            rows = list ?? new List<Row>();
        }

        async Task<List<Row>> ReadBusAsync()
        {
            var names = await Bus.CallAsync(false, "org.freedesktop.DBus", "/org/freedesktop/DBus", "org.freedesktop.DBus", "ListNames");
            var list = (names as JsonArray)?.FirstOrDefault() as JsonArray;
            if (list == null) return null;
            var result = new List<Row>();
            foreach (var n in list.Select(Bus.Str).Where(s => s.StartsWith("org.mpris.MediaPlayer2.")))
            {
                var res = await Bus.CallAsync(false, n, "/org/mpris/MediaPlayer2", "org.freedesktop.DBus.Properties", "GetAll", "s", "org.mpris.MediaPlayer2.Player");
                if ((res as JsonArray)?.FirstOrDefault() is not JsonObject p) continue;
                var md = p["Metadata"] as JsonObject ?? new JsonObject();
                var row = new Row
                {
                    Bus = n,
                    Player = n.Substring("org.mpris.MediaPlayer2.".Length),
                    Status = Bus.Str(p["PlaybackStatus"]),
                    Title = Bus.Str(md["xesam:title"]),
                    Artist = Bus.Str(md["xesam:artist"]),
                    Album = Bus.Str(md["xesam:album"]),
                    Art = Bus.Str(md["mpris:artUrl"]),
                    Url = Bus.Str(md["xesam:url"]),
                    TrackId = Bus.Str(md["mpris:trackid"]),
                    Length = Us(Bus.Long(md["mpris:length"])),
                    Pos = Us(Bus.Long(p["Position"])),
                    Shuffle = Bus.Bool(p["Shuffle"]),
                    CanShuffle = p["Shuffle"] != null,
                    CanLoop = p["LoopStatus"] != null,
                    Loop = Bus.Str(p["LoopStatus"]),
                };
                // Name der App (Identity) für schöne Anzeige
                var root = await Bus.CallAsync(false, n, "/org/mpris/MediaPlayer2", "org.freedesktop.DBus.Properties", "GetAll", "s", "org.mpris.MediaPlayer2");
                if ((root as JsonArray)?.FirstOrDefault() is JsonObject ro) { row.Identity = Bus.Str(ro["Identity"]); row.Desktop = Bus.Str(ro["DesktopEntry"]); }
                result.Add(row);
            }
            return result;
        }

        void EnsureMonitor()
        {
            if (Live || (DateTime.Now - monitorFailed).TotalSeconds < 60) return;
            monitor = Proc.Watch("busctl", _ => Kick(), () => monitorFailed = DateTime.Now,
                "--user", "--json=short", "monitor", "--match=type='signal',path='/org/mpris/MediaPlayer2'");
            if (monitor == null) monitorFailed = DateTime.Now;
        }

        void Kick()
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (kickQueued) return;
                kickQueued = true;
                DispatcherTimer.RunOnce(() => { kickQueued = false; _ = RefreshPropsAsync(); }, TimeSpan.FromMilliseconds(80));
            });
        }

        static TimeSpan Us(long us) => us > 0 ? TimeSpan.FromTicks(us * 10) : TimeSpan.Zero;

        async Task<List<Row>> ReadPlayerctlAsync()
        {
            string fmt = string.Join(Sep, "{{playerName}}", "{{status}}", "{{xesam:title}}", "{{xesam:artist}}",
                                     "{{xesam:album}}", "{{mpris:artUrl}}", "{{mpris:length}}", "{{position}}", "{{xesam:url}}", "{{shuffle}}", "{{loop}}");
            var (ok, output) = await Proc.RunAsync("playerctl", "-a", "metadata", "--format", fmt);
            if (output == null) return null;
            if (!ok) return new List<Row>();
            return output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Split(Sep)).Where(p => p.Length >= 8)
                .Select(p => new Row
                {
                    Player = p[0], Status = p[1], Title = p[2], Artist = p[3], Album = p[4], Art = p[5], Length = Micro(p[6]), Pos = Micro(p[7]),
                    Url = p.Length > 8 ? p[8] : null, Shuffle = p.Length > 9 && p[9] == "true", CanShuffle = p.Length > 9 && p[9] != "",
                    Loop = p.Length > 10 ? p[10] : null, CanLoop = p.Length > 10 && p[10] != "",
                })
                .ToList();
        }

        static TimeSpan Micro(string s) =>
            long.TryParse(s?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long us) && us > 0 ? TimeSpan.FromTicks(us * 10) : TimeSpan.Zero;
#endif

        async Task<Bitmap> LoadCoverAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            if (covers.TryGetValue(url, out var c)) return c;
            try
            {
                Bitmap bmp;
                if (url.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                {
                    string path = new Uri(url).LocalPath;
                    if (!File.Exists(path)) return null;
                    using var fs = File.OpenRead(path);
                    bmp = Bitmap.DecodeToWidth(fs, 200);
                }
                else if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    var bytes = await http.GetByteArrayAsync(url);
                    using var ms = new MemoryStream(bytes);
                    bmp = Bitmap.DecodeToWidth(ms, 200);
                }
                else return null;
                if (covers.Count > 30) covers.Clear();
                covers[url] = bmp;
                return bmp;
            }
            catch (Exception ex) { Program.Log(ex); return null; }
        }

        // ---- Steuerung ----
        public void PlayPause()
        {
            if (Program.Demo || Fake) { Playing = !Playing; pos = Position; posAt = DateTime.Now; return; }
            Playing = !Playing; pos = Position; posAt = DateTime.Now;
            Command("PlayPause", "play-pause");
        }
        public void Next() { if (Program.Demo) { DemoNext(1); return; } Command("Next", "next"); }
        public void Previous() { if (Program.Demo) { DemoNext(-1); return; } Command("Previous", "previous"); }

#if !MACOS
        public void ToggleShuffle()
        {
            if (current == null) return;
            Shuffle = !Shuffle;
            if (Backend == "dbus") SetProp("Shuffle", "b", Shuffle ? "true" : "false");
            else Playerctl("shuffle", Shuffle ? "On" : "Off");
        }

        public void CycleRepeat()
        {
            if (current == null) return;
            Repeat = Repeat == 0 ? 2 : Repeat == 2 ? 1 : 0;
            string mode = Repeat == 1 ? "Track" : Repeat == 2 ? "Playlist" : "None";
            if (Backend == "dbus") SetProp("LoopStatus", "s", mode);
            else Playerctl("loop", mode);
        }

        public void Seek(double fraction)
        {
            fraction = Math.Max(0, Math.Min(1, fraction));
            if (Duration <= TimeSpan.Zero) return;
            var to = TimeSpan.FromTicks((long)(Duration.Ticks * fraction));
            var from = Position;
            pos = to; posAt = DateTime.Now; Position = to;
            if (Program.Demo || current == null) return;
            if (Backend == "dbus")
            {
                long us = (long)(to.TotalMilliseconds * 1000);
                if (!string.IsNullOrEmpty(current.TrackId)) Send("SetPosition", "ox", current.TrackId, us.ToString(CultureInfo.InvariantCulture));
                else Send("Seek", "x", ((long)((to - from).TotalMilliseconds * 1000)).ToString(CultureInfo.InvariantCulture));
            }
            else Playerctl("position", to.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture));
        }

        void Command(string busMethod, string playerctlCmd)
        {
            if (Backend == "dbus") Send(busMethod); else Playerctl(playerctlCmd);
        }

        async void Send(string method, params string[] args)
        {
            var b = current?.Bus;
            if (string.IsNullOrEmpty(b)) return;
            await Bus.SendAsync(false, b, "/org/mpris/MediaPlayer2", "org.mpris.MediaPlayer2.Player", method, args);
            if (!Live) { await Task.Delay(250); await RefreshPropsAsync(); }
        }

        async void SetProp(string prop, string sig, string value)
        {
            var b = current?.Bus;
            if (string.IsNullOrEmpty(b)) return;
            await Proc.RunAsync("busctl", "--user", "set-property", b, "/org/mpris/MediaPlayer2", "org.mpris.MediaPlayer2.Player", prop, sig, value);
        }

        async void Playerctl(params string[] args)
        {
            var p = current?.Player;
            if (string.IsNullOrEmpty(p)) return;
            var all = new List<string> { "-p", p };
            all.AddRange(args);
            await Proc.RunAsync("playerctl", all.ToArray());
            await Task.Delay(250);
            await RefreshPropsAsync();
        }
#endif

        // ---- Titel, Dienste, Namen (wie Windows) ----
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

        public string Provider { get; private set; }
        public bool SoundCloud => Provider == "SoundCloud";
        public static readonly Color SoundCloudOrange = Color.FromRgb(0xFF, 0x55, 0x00);
        public Color? ProviderColor => Providers.Where(p => p.Name == Provider).Select(p => (Color?)p.Color).FirstOrDefault();
        public string Site { get; private set; }
        public string AppName => Provider ?? SiteName ?? (current != null ? NameOfRow(current) : NameOf(AppId));

        string SiteName
        {
            get
            {
                var n = SiteLogo.NameOf(Site);
                if (n == null) return null;
                var known = Providers.Select(p => p.Name).FirstOrDefault(p => p.Replace(" ", "").Equals(n, StringComparison.OrdinalIgnoreCase));
                return known ?? n;
            }
        }

        static readonly string[] Browsers = { "chrome", "chromium", "firefox", "opera", "brave", "vivaldi", "zen", "edge", "librewolf", "floorp", "plasma-browser-integration" };
        static bool IsBrowser(string id) { id = (id ?? "").ToLowerInvariant(); return Browsers.Any(b => id.Contains(b)); }

        static readonly (string Name, string[] Ids, string[] Titles, Color Color)[] Providers =
        {
            ("YouTube Music", new[] { "youtubemusic", "youtube music", "ytmdesktop", "youtube-music" }, new[] { "music.youtube.com" }, Color.FromRgb(0xFF, 0x00, 0x33)),
            ("SoundCloud",    new[] { "soundcloud" },                     new[] { "soundcloud.com" },    Color.FromRgb(0xFF, 0x55, 0x00)),
            ("Apple Music",   new[] { "applemusic", "itunes", "cider" },  new[] { "music.apple.com" },   Color.FromRgb(0xFA, 0x2D, 0x48)),
            ("Deezer",        new[] { "deezer" },                         new[] { "deezer.com" },        Color.FromRgb(0xA2, 0x38, 0xFF)),
            ("TIDAL",         new[] { "tidal" },                          new[] { "tidal.com" },         Color.FromRgb(0xF2, 0xF2, 0xF2)),
            ("Amazon Music",  new[] { "amazonmusic", "amazon music" },    new[] { "music.amazon" },      Color.FromRgb(0x25, 0xD1, 0xDA)),
            ("Qobuz",         new[] { "qobuz" },                          new[] { "qobuz.com" },         Color.FromRgb(0x2E, 0x8B, 0xFF)),
            ("Bandcamp",      new[] { "bandcamp" },                       new[] { "bandcamp.com" },      Color.FromRgb(0x1D, 0xA0, 0xC3)),
            ("Mixcloud",      new[] { "mixcloud" },                       new[] { "mixcloud.com" },      Color.FromRgb(0x5A, 0x6E, 0xF5)),
            ("Audiomack",     new[] { "audiomack" },                      new[] { "audiomack.com" },     Color.FromRgb(0xFF, 0xA2, 0x00)),
            ("Pandora",       new[] { "pandora" },                        new[] { "pandora.com" },       Color.FromRgb(0x36, 0x68, 0xFF)),
            ("Napster",       new[] { "napster" },                        new[] { "napster.com" },       Color.FromRgb(0x2D, 0x9C, 0xF0)),
            ("TuneIn",        new[] { "tunein" },                         new[] { "tunein.com" },        Color.FromRgb(0x14, 0xD8, 0xCC)),
            ("Plexamp",       new[] { "plexamp" },                        new string[0],                 Color.FromRgb(0xE5, 0xA0, 0x0D)),
            ("VLC",           new[] { "vlc" },                            new string[0],                 Color.FromRgb(0xFF, 0x88, 0x00)),
            ("Rhythmbox",     new[] { "rhythmbox" },                      new string[0],                 Color.FromRgb(0xE0, 0x1B, 0x24)),
            ("Strawberry",    new[] { "strawberry" },                     new string[0],                 Color.FromRgb(0xE5, 0x3E, 0x4F)),
            ("Elisa",         new[] { "elisa" },                          new string[0],                 Color.FromRgb(0x3D, 0xAE, 0xE9)),
            ("YouTube",       new string[0],                              new[] { "youtube.com", "youtu.be" }, Color.FromRgb(0xFF, 0x00, 0x00)),
        };

        static string DetectProvider(Row r)
        {
            var id = (r.Player ?? "").ToLowerInvariant();
            if (id.Contains("spotify")) return null;
            foreach (var p in Providers)
                if (p.Ids.Any(x => id.Contains(x) || (r.Identity ?? "").ToLowerInvariant().Contains(x))) return p.Name;
            if (!IsBrowser(id)) return null;
            string url = (r.Url ?? "").ToLowerInvariant();
            foreach (var p in Providers)
                if (p.Titles.Any(t => url.Contains(t))) return p.Name;
            return null;
        }

        static string SiteOf(string url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return null;
            try { var h = new Uri(url).Host.ToLowerInvariant(); return h.StartsWith("www.") ? h.Substring(4) : h; } catch { return null; }
        }

        string NameOfRow(Row r)
        {
            if (!string.IsNullOrWhiteSpace(r.Identity)) return Nice(r.Identity);
            return NameOf(r.Player);
        }

        static string Nice(string identity) => identity switch
        {
            "Mozilla Firefox" => "Firefox",
            "Google Chrome" => "Google Chrome",
            _ => identity,
        };

        public static string NameOf(string appId)
        {
            var id = (appId ?? "").Split('.')[0];
            if (id.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0) return "Spotify";
            if (id.IndexOf("chromium", StringComparison.OrdinalIgnoreCase) >= 0) return "Chromium";
            if (id.IndexOf("chrome", StringComparison.OrdinalIgnoreCase) >= 0) return "Google Chrome";
            if (id.IndexOf("firefox", StringComparison.OrdinalIgnoreCase) >= 0) return "Firefox";
            if (id.IndexOf("edge", StringComparison.OrdinalIgnoreCase) >= 0) return "Microsoft Edge";
            foreach (var p in Providers)
                if (p.Ids.Any(x => id.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0)) return p.Name;
            if (id.IndexOf("opera", StringComparison.OrdinalIgnoreCase) >= 0) return "Opera";
            if (id.IndexOf("brave", StringComparison.OrdinalIgnoreCase) >= 0) return "Brave";
            if (id.IndexOf("kdeconnect", StringComparison.OrdinalIgnoreCase) >= 0) return "KDE Connect";
            return id.Length == 0 ? "" : char.ToUpperInvariant(id[0]) + id.Substring(1);
        }

#if !MACOS
        /// <summary>Öffnet bzw. holt die App nach vorn, aus der die Musik kommt (MPRIS „Raise“).</summary>
        public void OpenApp()
        {
            var b = current?.Bus;
            if (!string.IsNullOrEmpty(b)) _ = Bus.SendAsync(false, b, "/org/mpris/MediaPlayer2", "org.mpris.MediaPlayer2", "Raise");
            else if (!string.IsNullOrEmpty(current?.Desktop)) Proc.Open(current.Desktop);
        }
#endif

        /// <summary>Kräftigste Farbe des Covers (wie unter Windows).</summary>
        /// <summary>Verkleinert jedes Bild (auch gerenderte Demo-Cover) auf 16 × 16 Pixel.</summary>
        static Bitmap Shrink16(Bitmap src)
        {
            if (src is not Avalonia.Media.Imaging.RenderTargetBitmap)
                try { return src.CreateScaledBitmap(new PixelSize(16, 16), BitmapInterpolationMode.LowQuality); } catch { }
            // gerenderte Bilder (Demo-Cover) lassen sich nicht direkt verkleinern: neu zeichnen
            {
                var rt = new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize(16, 16));
                using (var dc = rt.CreateDrawingContext())
                    dc.DrawImage(src, new Rect(src.Size), new Rect(0, 0, 16, 16));
                return rt;
            }
        }

        public static Color AccentOf(Bitmap src)
        {
            try
            {
                using var small = Shrink16(src);
                var px = new byte[16 * 16 * 4];
                var h = GCHandle.Alloc(px, GCHandleType.Pinned);
                try { small.CopyPixels(new PixelRect(0, 0, 16, 16), h.AddrOfPinnedObject(), px.Length, 16 * 4); }
                finally { h.Free(); }
                bool rgba = small.Format?.Equals(PixelFormat.Rgba8888) == true;
                double r = 0, g = 0, b = 0, sum = 0;
                for (int i = 0; i + 3 < px.Length; i += 4)
                {
                    double c0 = px[i] / 255.0, c1 = px[i + 1] / 255.0, c2 = px[i + 2] / 255.0;
                    double pr = rgba ? c0 : c2, pg = c1, pb = rgba ? c2 : c0;
                    double max = Math.Max(pr, Math.Max(pg, pb)), min = Math.Min(pr, Math.Min(pg, pb));
                    double sat = max <= 0 ? 0 : (max - min) / max;
                    double weight = 0.03 + sat * sat * max;
                    r += pr * weight; g += pg * weight; b += pb * weight; sum += weight;
                }
                if (sum <= 0) return Colors.White;
                r /= sum; g /= sum; b /= sum;
                double mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
                if (mx < 0.02 || (mx - mn) / mx < 0.15) return Colors.White;
                double k = 0.95 / mx;
                return Color.FromRgb((byte)(Math.Min(1, r * k) * 255), (byte)(Math.Min(1, g * k) * 255), (byte)(Math.Min(1, b * k) * 255));
            }
            catch { return Colors.White; }
        }

        // ---- Demo (Aufnahmen ohne private Titel) ----
        static readonly (string t, string a, int s, uint c1, uint c2)[] DemoTracks =
        {
            ("Midnight Drive", "Neon Coast", 214, 0xFFFF375F, 0xFF5E2BFF),
            ("Golden Hour", "Paper Lanterns", 187, 0xFFFF9F0A, 0xFFFF375F),
            ("Blue Static", "The Low Tides", 243, 0xFF0A84FF, 0xFF30D158),
        };
        int demoIndex;

        void DemoTick()
        {
            if (current == null) DemoNext(0);
            var p = Playing ? pos + (DateTime.Now - posAt) : pos;
            if (Playing && p >= Duration) DemoNext(1);
        }

        void DemoNext(int step)
        {
            demoIndex = ((demoIndex + step) % DemoTracks.Length + DemoTracks.Length) % DemoTracks.Length;
            var d = DemoTracks[demoIndex];
            current = new Row { Player = "spotify", Bus = "", Status = "Playing", Title = d.t, Artist = d.a };
            AppId = "spotify";
            Title = d.t; Artist = d.a;
            Duration = TimeSpan.FromSeconds(d.s);
            pos = step == 0 ? TimeSpan.FromSeconds(62) : TimeSpan.Zero;
            posAt = DateTime.Now;
            Position = pos;
            Playing = true; LastPlayingAt = DateTime.Now;
            CanShuffle = CanRepeat = true;
            Art = DemoCover.Create(d.c1, d.c2);
            Accent = AccentOf(Art);
            Provider = null; Site = null;
        }
    }
}
