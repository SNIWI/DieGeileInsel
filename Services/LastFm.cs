using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>
    /// Last.fm-Scrobbling mit dem eigenen API-Schlüssel des Nutzers (kein WPF-Code).
    /// Anmeldung: Token holen → Nutzer bestätigt im eigenen Browser → Sitzung abholen.
    /// Gesendet werden nur Interpret, Titel, Album-loses Scrobble, Dauer und Zeitpunkt.
    /// </summary>
    public static class LastFm
    {
        const string Api = "https://ws.audioscrobbler.com/2.0/";
        static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        static LastFm() => http.DefaultRequestHeaders.UserAgent.ParseAdd("DieGeileInsel");

        /// <summary>Signatur: alle Parameter (ohne format) alphabetisch als Name+Wert, dann das Secret – MD5.</summary>
        static string Sign(IDictionary<string, string> p, string secret)
        {
            var sb = new StringBuilder();
            foreach (var kv in p.Where(k => k.Key != "format").OrderBy(k => k.Key, StringComparer.Ordinal)) sb.Append(kv.Key).Append(kv.Value);
            sb.Append(secret);
            return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(sb.ToString()))).ToLowerInvariant();
        }

        static async Task<JsonElement> Call(Dictionary<string, string> p, string secret, bool post)
        {
            p["api_sig"] = Sign(p, secret);
            p["format"] = "json";
            HttpResponseMessage res;
            if (post) res = await http.PostAsync(Api, new FormUrlEncodedContent(p));
            else res = await http.GetAsync(Api + "?" + string.Join("&", p.Select(k => Uri.EscapeDataString(k.Key) + "=" + Uri.EscapeDataString(k.Value))));
            var json = await res.Content.ReadAsStringAsync();
            var doc = JsonDocument.Parse(json).RootElement.Clone();
            if (doc.TryGetProperty("error", out var err))
                throw new InvalidOperationException("Last.fm " + err.GetRawText() + ": " + (doc.TryGetProperty("message", out var m) ? m.GetString() : ""));
            return doc;
        }

        /// <summary>Schritt 1: Token holen (gilt 60 min). Danach AuthUrl im Browser öffnen.</summary>
        public static async Task<string> GetTokenAsync(string key, string secret)
        {
            var r = await Call(new Dictionary<string, string> { ["method"] = "auth.getToken", ["api_key"] = key }, secret, false);
            return r.GetProperty("token").GetString();
        }

        public static string AuthUrl(string key, string token) =>
            "https://www.last.fm/api/auth/?api_key=" + Uri.EscapeDataString(key) + "&token=" + Uri.EscapeDataString(token);

        /// <summary>Schritt 2 (nach der Bestätigung im Browser): Sitzung und Nutzername.</summary>
        public static async Task<(string session, string user)> GetSessionAsync(string key, string secret, string token)
        {
            var r = await Call(new Dictionary<string, string> { ["method"] = "auth.getSession", ["api_key"] = key, ["token"] = token }, secret, false);
            var s = r.GetProperty("session");
            return (s.GetProperty("key").GetString(), s.GetProperty("name").GetString());
        }

        public static Task NowPlayingAsync(string key, string secret, string sk, string artist, string track, int seconds)
        {
            var p = new Dictionary<string, string> { ["method"] = "track.updateNowPlaying", ["api_key"] = key, ["sk"] = sk, ["artist"] = artist, ["track"] = track };
            if (seconds > 0) p["duration"] = seconds.ToString();
            return Call(p, secret, true);
        }

        public static Task ScrobbleAsync(string key, string secret, string sk, string artist, string track, DateTime started, int seconds)
        {
            var p = new Dictionary<string, string>
            {
                ["method"] = "track.scrobble", ["api_key"] = key, ["sk"] = sk,
                ["artist[0]"] = artist, ["track[0]"] = track,
                ["timestamp[0]"] = new DateTimeOffset(started).ToUnixTimeSeconds().ToString()
            };
            if (seconds > 0) p["duration[0]"] = seconds.ToString();
            return Call(p, secret, true);
        }

        /// <summary>
        /// Regel von Last.fm: Titel länger als 30 s, gescrobbelt nach der Hälfte oder nach 4 Minuten (was zuerst kommt).
        /// Ohne bekannte Dauer: nach 4 Minuten.
        /// </summary>
        public static bool Due(double playedSeconds, double durationSeconds)
        {
            if (durationSeconds > 0 && durationSeconds <= 30) return false;
            double need = durationSeconds > 0 ? Math.Min(durationSeconds / 2, 240) : 240;
            return playedSeconds >= need;
        }
    }
}
