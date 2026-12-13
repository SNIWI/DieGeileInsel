using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>
    /// Mini-Webserver nur für deinen eigenen PC (localhost). Damit können eigene Skripte und Erweiterungen
    /// Live-Aktivitäten anzeigen und auf die Island reagieren, z. B.:
    ///   http://localhost:7843/show?id=fussball&amp;title=FCB%202:1%20BVB&amp;right=67'&amp;emoji=⚽
    ///   http://localhost:7843/hide?id=fussball
    ///   http://localhost:7843/state    → JSON: Version, Musik, offene Seite
    ///   http://localhost:7843/events   → Ereignis-Strom (Server-Sent Events): Antippen, Knöpfe, Songwechsel
    /// Beschreibung aller Befehle: docs/ERWEITERUNGEN.md
    /// </summary>
    public sealed class LocalApi
    {
        /// <summary>Port der API; für Test-Instanzen über INSEL_API_PORT änderbar.</summary>
        public static readonly int Port = int.TryParse(Environment.GetEnvironmentVariable("INSEL_API_PORT"), out var p) && p > 0 ? p : 7843;
        HttpListener listener;
        readonly List<HttpListenerResponse> streams = new List<HttpListenerResponse>();
        readonly object sendLock = new object();

        public bool Running => listener != null && listener.IsListening;

        /// <summary>Abfragen mit Antwort (z. B. /state). Gibt JSON zurück oder null (dann normaler Befehl).</summary>
        public Func<string, NameValueCollection, string> Query;

        /// <summary>Ist gerade mindestens ein Ereignis-Strom verbunden?</summary>
        public bool HasListeners { get { lock (streams) return streams.Count > 0; } }

        public void Start(Action<string, NameValueCollection, string> handler)
        {
            try
            {
                listener = new HttpListener();
                listener.Prefixes.Add($"http://localhost:{Port}/");
                listener.Start();
                GeilerPlayer.Api = this;
                GeilerPlayer.Ui = System.Threading.SynchronizationContext.Current;
                _ = Loop(handler);
            }
            catch (Exception ex)
            {
                Program.Log(ex);
                listener = null;
            }
        }

        async Task Loop(Action<string, NameValueCollection, string> handler)
        {
            while (listener != null && listener.IsListening)
            {
                HttpListenerContext ctx;
                try { ctx = await listener.GetContextAsync(); }
                catch { return; }

                // Aufrufe aus Webseiten im Browser ablehnen (sonst könnte jede Seite Pillen setzen oder mitlesen);
                // Skripte, curl und PowerShell schicken diesen Kopf nicht
                string site = ctx.Request.Headers["Sec-Fetch-Site"];
                string path = ctx.Request.Url.AbsolutePath.ToLowerInvariant();
                // Ausnahme: die gepatchte Spotify-App (Der Geile Player) darf nur /player aufrufen
                bool fromSpotify = path == "/player" && ctx.Request.Headers["Origin"] == GeilerPlayer.SpotifyOrigin;
                if (fromSpotify)
                {
                    ctx.Response.AddHeader("Access-Control-Allow-Origin", GeilerPlayer.SpotifyOrigin);
                    ctx.Response.AddHeader("Access-Control-Allow-Private-Network", "true");
                    if (ctx.Request.HttpMethod == "OPTIONS")
                    {
                        ctx.Response.AddHeader("Access-Control-Allow-Methods", "GET");
                        try { ctx.Response.StatusCode = 204; ctx.Response.Close(); } catch { }
                        continue;
                    }
                }
                else if (!string.IsNullOrEmpty(site) && site != "none")
                {
                    try { ctx.Response.StatusCode = 403; ctx.Response.Close(); } catch { }
                    continue;
                }
                if (path.StartsWith("/events")) { OpenStream(ctx.Response); continue; }

                string reply = "ok", type = "text/plain; charset=utf-8";
                try
                {
                    // POST-Inhalt (z. B. JSON von den Claude-Code-Hooks) mitgeben
                    string body = "";
                    if (ctx.Request.HasEntityBody)
                        using (var r = new System.IO.StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                            body = await r.ReadToEndAsync();
                    if (path == "/player") GeilerPlayer.Handle(ctx.Request.QueryString);
                    else if (path.StartsWith("/test") && ctx.Request.QueryString["event"] == "geilerplayer") GeilerPlayer.Demo(ctx.Request.QueryString["off"] == null);   // Lyrics-Zeile im Spotify-Player vorführen (off=1 beendet)
                    else
                    {
                        string json = Query?.Invoke(path, ctx.Request.QueryString);
                        if (json != null) { reply = json; type = "application/json; charset=utf-8"; }
                        else handler(path, ctx.Request.QueryString, body);
                    }
                }
                catch (Exception ex) { reply = "Fehler: " + ex.Message; }

                try
                {
                    var bytes = Encoding.UTF8.GetBytes(reply);
                    ctx.Response.ContentType = type;
                    ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
                    ctx.Response.Close();
                }
                catch { }
            }
        }

        void OpenStream(HttpListenerResponse res)
        {
            try
            {
                res.ContentType = "text/event-stream; charset=utf-8";
                res.AddHeader("Cache-Control", "no-cache");
                res.SendChunked = true;
                var hello = Encoding.UTF8.GetBytes(": verbunden\n\n");
                res.OutputStream.Write(hello, 0, hello.Length);
                res.OutputStream.Flush();
                lock (streams) streams.Add(res);
            }
            catch { try { res.Abort(); } catch { } }
        }

        /// <summary>Ereignis an alle verbundenen Ströme senden: „event: typ“ und die Daten als JSON.</summary>
        public void Broadcast(string type, object data)
        {
            HttpListenerResponse[] targets;
            lock (streams) { if (streams.Count == 0) return; targets = streams.ToArray(); }
            byte[] bytes;
            try { bytes = Encoding.UTF8.GetBytes("event: " + type + "\ndata: " + JsonSerializer.Serialize(data) + "\n\n"); }
            catch (Exception ex) { Program.Log(ex); return; }
            _ = Task.Run(() =>
            {
                lock (sendLock)   // Ereignisse nicht ineinander schreiben
                foreach (var r in targets)
                {
                    try { r.OutputStream.Write(bytes, 0, bytes.Length); r.OutputStream.Flush(); }
                    catch
                    {
                        lock (streams) streams.Remove(r);
                        try { r.Abort(); } catch { }
                    }
                }
            });
        }

        public void Stop()
        {
            if (GeilerPlayer.Api == this) GeilerPlayer.Api = null;
            lock (streams)
            {
                foreach (var r in streams) { try { r.Abort(); } catch { } }
                streams.Clear();
            }
            try { listener?.Stop(); listener?.Close(); } catch { }
            listener = null;
        }
    }

    /// <summary>
    /// „Der Geile Player“ (die große Spotify-App) meldet sich über /player bei der Insel:
    /// Lebenszeichen, aktuelle Lyrics-Zeile zum laufenden Song. Der Spotify-Player der Insel zeigt die Zeile
    /// und öffnet beim Klick aufs Cover den Geilen Player (Ereignis „player-open“ im Ereignis-Strom).
    ///   /player?hello=1                          Lebenszeichen (alle paar Sekunden)
    ///   /player?track=ID&amp;lyric=…&amp;next=…  aktuelle und nächste Zeile zum Song mit dieser Spotify-ID
    ///   /player?bye=1                            Player wurde beendet
    /// </summary>
    public static class GeilerPlayer
    {
        internal static LocalApi Api;
        internal static System.Threading.SynchronizationContext Ui;
        static DateTime seen = DateTime.MinValue;
        static readonly object gate = new object();
        static string track = "", line = "", next = "";
        static bool demo;
        static volatile bool viaSpotify;

        /// <summary>Herkunft der gepatchten Spotify-App (Der Geile Player als Spotify-Design).</summary>
        public const string SpotifyOrigin = "https://xpui.app.spotify.com";

        /// <summary>Läuft der Geile Player (eigene App mit Ereignis-Strom oder gepatchte Spotify-App)? Im Vorführmodus immer.</summary>
        public static bool Connected => demo || (DateTime.UtcNow - seen).TotalSeconds < 25 && (viaSpotify || (Api?.HasListeners ?? false));

        /// <summary>Spotify-ID des Beispielsongs im Vorführmodus.</summary>
        public const string DemoTrackId = "demo-geiler-player";

        /// <summary>Vorführmodus an/aus: der Spotify-Dienst zeigt dann einen Beispielsong (siehe SpotifyService).</summary>
        public static event Action<bool> DemoChanged;

        /// <summary>Test-Route /test?event=geilerplayer: Beispielsong mit Lyrics-Zeile, ohne Spotify-Konto und ohne laufenden Player.</summary>
        internal static void Demo(bool on)
        {
            void Apply()
            {
                demo = on;
                lock (gate)
                {
                    track = on ? DemoTrackId : "";
                    line = on ? "Halt mich fest, lass mich nicht" : "";
                    next = on ? "Farben fallen wie Regen" : "";
                }
                DemoChanged?.Invoke(on);
            }
            if (Ui != null) Ui.Post(_ => Apply(), null); else Apply();
        }

        /// <summary>Aktuelle Lyrics-Zeile, falls sie zum Song mit dieser Spotify-ID gehört, sonst null.</summary>
        public static string LyricFor(string trackId)
        {
            if (!Connected || string.IsNullOrEmpty(trackId)) return null;
            lock (gate) return track == trackId && line.Length > 0 ? line : null;
        }

        public static string NextFor(string trackId)
        {
            if (!Connected || string.IsNullOrEmpty(trackId)) return null;
            lock (gate) return track == trackId && next.Length > 0 ? next : null;
        }

        internal static void Handle(NameValueCollection q)
        {
            if (q["bye"] != null) { seen = DateTime.MinValue; viaSpotify = false; lock (gate) track = line = next = ""; return; }
            seen = DateTime.UtcNow;
            viaSpotify = q["src"] == "spotify";
            if (q["track"] != null)
                lock (gate)
                {
                    track = Clip(q["track"], 64);
                    line = Clip(q["lyric"], 200);
                    next = Clip(q["next"], 200);
                }
        }

        static string Clip(string s, int max) => string.IsNullOrEmpty(s) ? "" : (s.Length > max ? s.Substring(0, max) : s);

        /// <summary>Den Geilen Player in den Vordergrund holen.</summary>
        public static void Open()
        {
            // Gepatchte Spotify-App: einfach Spotify in den Vordergrund holen
            if (viaSpotify)
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("spotify:") { UseShellExecute = true }); } catch { }
                return;
            }
            Api?.Broadcast("player-open", new { type = "player-open" });
        }
    }
}
