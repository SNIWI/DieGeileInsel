using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>
    /// Medien unter macOS: Spotify und Musik direkt über AppleScript (mit Steuerung, Zufall und Wiederholen),
    /// alle anderen Player (Browser, Podcasts, VLC …) über „media-control“, falls installiert
    /// (brew install media-control – macOS gibt die systemweite Wiedergabe sonst nicht heraus).
    /// </summary>
    public sealed partial class MediaService
    {
        const string US = "\u001f";
        static readonly string CoverDir = Path.Combine(Path.GetTempPath(), "insel-cover");
        string musicCoverKey;

        async Task ReadAsync()
        {
            lastRead = DateTime.Now;
            var list = new List<Row>();
            var sp = await ReadSpotifyAsync();
            if (sp != null) list.Add(sp);
            var mu = await ReadMusicAsync();
            if (mu != null) list.Add(mu);
            var mc = await ReadMediaControlAsync();
            if (mc != null && !list.Any(r => r.Title == mc.Title)) list.Add(mc);
            Backend = list.Count > 0 ? "macos" : "";
            rows = list;
        }

        static double Num(string s) => double.TryParse((s ?? "").Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0;

        async Task<Row> ReadSpotifyAsync()
        {
            string script =
                "if application \"Spotify\" is running then\n" +
                " tell application \"Spotify\"\n" +
                "  if player state is stopped then return \"\"\n" +
                "  set t to current track\n" +
                $"  return (player state as string) & \"{US}\" & (name of t) & \"{US}\" & (artist of t) & \"{US}\" & (album of t) & \"{US}\" & (artwork url of t) & \"{US}\" & ((duration of t) as string) & \"{US}\" & ((player position) as string) & \"{US}\" & (shuffling as string) & \"{US}\" & (repeating as string) & \"{US}\" & (id of t)\n" +
                " end tell\n" +
                "end if\nreturn \"\"";
            var (ok, o) = await MacScript.RunAsync(script);
            var p = (o ?? "").TrimEnd('\n').Split(US);
            if (!ok || p.Length < 10) return null;
            return new Row
            {
                Bus = "spotify", Player = "spotify", Identity = "Spotify",
                Status = p[0] == "playing" ? "Playing" : "Paused",
                Title = p[1], Artist = p[2], Album = p[3], Art = p[4],
                Length = TimeSpan.FromMilliseconds(Num(p[5])), Pos = TimeSpan.FromSeconds(Num(p[6])),
                Shuffle = p[7] == "true", CanShuffle = true, CanLoop = true, Loop = p[8] == "true" ? "Playlist" : "None",
                TrackId = p[9], Url = p[9],
            };
        }

        async Task<Row> ReadMusicAsync()
        {
            string script =
                "if application \"Music\" is running then\n" +
                " tell application \"Music\"\n" +
                "  if player state is stopped then return \"\"\n" +
                "  set t to current track\n" +
                $"  return (player state as string) & \"{US}\" & (name of t) & \"{US}\" & (artist of t) & \"{US}\" & (album of t) & \"{US}\" & ((duration of t) as string) & \"{US}\" & ((player position) as string) & \"{US}\" & (shuffle enabled as string) & \"{US}\" & (song repeat as string) & \"{US}\" & ((database ID of t) as string)\n" +
                " end tell\n" +
                "end if\nreturn \"\"";
            var (ok, o) = await MacScript.RunAsync(script);
            var p = (o ?? "").TrimEnd('\n').Split(US);
            if (!ok || p.Length < 9) return null;
            var row = new Row
            {
                Bus = "music", Player = "applemusic", Identity = "Musik",
                Status = p[0] == "playing" ? "Playing" : "Paused",
                Title = p[1], Artist = p[2], Album = p[3],
                Length = TimeSpan.FromSeconds(Num(p[4])), Pos = TimeSpan.FromSeconds(Num(p[5])),
                Shuffle = p[6] == "true", CanShuffle = true, CanLoop = true,
                Loop = p[7] == "one" ? "Track" : p[7] == "all" ? "Playlist" : "None",
                TrackId = p[8],
            };
            row.Art = await MusicCoverAsync(row.TrackId);
            return row;
        }

        /// <summary>Cover aus Musik als Datei ablegen (nur beim Titelwechsel).</summary>
        async Task<string> MusicCoverAsync(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string file = Path.Combine(CoverDir, "musik-" + id + ".jpg");
            if (File.Exists(file)) return new Uri(file).AbsoluteUri;
            if (musicCoverKey == id) return null;    // schon versucht, kein Cover
            musicCoverKey = id;
            Directory.CreateDirectory(CoverDir);
            string script =
                "tell application \"Music\"\n" +
                " if (count of artworks of current track) is 0 then return \"\"\n" +
                " set d to raw data of artwork 1 of current track\n" +
                "end tell\n" +
                $"set f to open for access (POSIX file \"{file}\") with write permission\n" +
                "set eof f to 0\nwrite d to f\nclose access f\nreturn \"ok\"";
            var (ok, o) = await MacScript.RunAsync(script);
            return ok && o?.Trim() == "ok" && File.Exists(file) ? new Uri(file).AbsoluteUri : null;
        }

        /// <summary>Andere Player über media-control (JSON der systemweiten Wiedergabe).</summary>
        async Task<Row> ReadMediaControlAsync()
        {
            if (!Proc.Exists("media-control")) return null;
            var (ok, json) = await Proc.RunAsync("media-control", "get");
            if (!ok || string.IsNullOrWhiteSpace(json) || json.Trim() == "null") return null;
            try
            {
                var j = JsonNode.Parse(json);
                string bundle = j?["bundleIdentifier"]?.ToString() ?? "";
                if (bundle == "com.spotify.client" || bundle == "com.apple.Music") return null;   // schon direkt angebunden
                string title = j?["title"]?.ToString();
                if (string.IsNullOrWhiteSpace(title)) return null;
                bool playing = j?["playing"]?.GetValue<bool>() ?? false;
                double elapsed = j?["elapsedTime"]?.GetValue<double>() ?? 0;
                if (playing && j?["timestamp"] != null && DateTime.TryParse(j["timestamp"].ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var ts))
                    elapsed += Math.Max(0, (DateTime.UtcNow - ts).TotalSeconds) * (j?["playbackRate"]?.GetValue<double>() ?? 1);
                var row = new Row
                {
                    Bus = "mc", Player = bundle.Length > 0 ? bundle : "player",
                    Identity = MacApps.NameOfBundle(bundle) ?? NameOf(bundle),
                    Status = playing ? "Playing" : "Paused",
                    Title = title, Artist = j?["artist"]?.ToString() ?? "", Album = j?["album"]?.ToString() ?? "",
                    Length = TimeSpan.FromSeconds(j?["duration"]?.GetValue<double>() ?? 0), Pos = TimeSpan.FromSeconds(elapsed),
                };
                string art = j?["artworkData"]?.ToString();
                if (!string.IsNullOrEmpty(art))
                {
                    Directory.CreateDirectory(CoverDir);
                    string f = Path.Combine(CoverDir, "mc-" + Math.Abs((title + row.Artist).GetHashCode()) + ".img");
                    if (!File.Exists(f)) File.WriteAllBytes(f, Convert.FromBase64String(art));
                    row.Art = new Uri(f).AbsoluteUri;
                }
                return row;
            }
            catch (Exception ex) { Program.Log(ex); return null; }
        }

        static string AppOf(Row r) => r?.Bus == "spotify" ? "Spotify" : r?.Bus == "music" ? "Music" : null;

        async void Run(string spotify, string music, params string[] mediaControl)
        {
            var r = current;
            if (r == null) return;
            string app = AppOf(r);
            if (app == "Spotify" && spotify != null) await MacScript.RunAsync("tell application \"Spotify\" to " + spotify);
            else if (app == "Music" && music != null) await MacScript.RunAsync("tell application \"Music\" to " + music);
            else if (r.Bus == "mc" && mediaControl.Length > 0) await Proc.RunAsync("media-control", mediaControl);
            await Task.Delay(250);
            await RefreshPropsAsync();
        }

        void Command(string busMethod, string playerctlCmd)
        {
            switch (busMethod)
            {
                case "PlayPause": Run("playpause", "playpause", "toggle-play-pause"); break;
                case "Next": Run("next track", "next track", "next-track"); break;
                case "Previous": Run("previous track", "previous track", "previous-track"); break;
            }
        }

        public void ToggleShuffle()
        {
            if (current == null || !current.CanShuffle) return;
            Shuffle = !Shuffle;
            string v = Shuffle ? "true" : "false";
            Run("set shuffling to " + v, "set shuffle enabled to " + v);
        }

        public void CycleRepeat()
        {
            if (current == null || !current.CanLoop) return;
            if (AppOf(current) == "Spotify")
            {
                Repeat = Repeat == 0 ? 2 : 0;          // Spotify kennt nur an/aus
                Run("set repeating to " + (Repeat == 2 ? "true" : "false"), null);
                return;
            }
            Repeat = Repeat == 0 ? 2 : Repeat == 2 ? 1 : 0;
            Run(null, "set song repeat to " + (Repeat == 1 ? "one" : Repeat == 2 ? "all" : "off"));
        }

        public void Seek(double fraction)
        {
            fraction = Math.Max(0, Math.Min(1, fraction));
            if (Duration <= TimeSpan.Zero) return;
            var to = TimeSpan.FromTicks((long)(Duration.Ticks * fraction));
            pos = to; posAt = DateTime.Now; Position = to;
            if (Program.Demo || current == null) return;
            string sec = to.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture);
            Run("set player position to " + sec, "set player position to " + sec, "seek", sec);
        }

        /// <summary>Öffnet bzw. holt die App nach vorn, aus der die Musik kommt.</summary>
        public void OpenApp()
        {
            var r = current;
            if (r == null) return;
            string app = AppOf(r);
            if (app != null) { _ = Proc.RunAsync("/usr/bin/open", "-a", app); return; }
            if (r.Player.Contains('.')) _ = Proc.RunAsync("/usr/bin/open", "-b", r.Player);
        }
    }
}
