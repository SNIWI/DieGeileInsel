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
                if (!string.IsNullOrEmpty(site) && site != "none")
                {
                    try { ctx.Response.StatusCode = 403; ctx.Response.Close(); } catch { }
                    continue;
                }
                string path = ctx.Request.Url.AbsolutePath.ToLowerInvariant();
                if (path.StartsWith("/events")) { OpenStream(ctx.Response); continue; }

                string reply = "ok", type = "text/plain; charset=utf-8";
                try
                {
                    // POST-Inhalt (z. B. JSON von den Claude-Code-Hooks) mitgeben
                    string body = "";
                    if (ctx.Request.HasEntityBody)
                        using (var r = new System.IO.StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                            body = await r.ReadToEndAsync();
                    string json = Query?.Invoke(path, ctx.Request.QueryString);
                    if (json != null) { reply = json; type = "application/json; charset=utf-8"; }
                    else handler(path, ctx.Request.QueryString, body);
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
            lock (streams)
            {
                foreach (var r in streams) { try { r.Abort(); } catch { } }
                streams.Clear();
            }
            try { listener?.Stop(); listener?.Close(); } catch { }
            listener = null;
        }
    }
}
