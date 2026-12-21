using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>
    /// „Aufs Handy“: stellt Dateien kurz im eigenen WLAN bereit. Ein Link mit zufälligem Schlüssel, gültig 10 Minuten,
    /// nur die freigegebenen Dateien, nur lesen. Kein Cloud-Dienst, kein Konto, kein Adminrecht
    /// (beim ersten Mal fragt die Windows-Firewall, ob die Island im Netz erreichbar sein darf).
    /// </summary>
    public sealed class PhoneShare
    {
        public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

        TcpListener listener;
        CancellationTokenSource cts;
        List<string> files = new List<string>();
        string token = "";
        public string Url { get; private set; }
        public DateTime Until { get; private set; }
        int downloads;
        public int Downloads => downloads;
        bool demoMode;
        public bool Running => (listener != null || demoMode) && DateTime.Now < Until;
        public IReadOnlyList<string> Files => files;
        /// <summary>Wird bei jedem fertigen Download gemeldet (Hintergrund-Thread!).</summary>
        public event Action<string> Downloaded;

        /// <summary>Startet die Freigabe. Liefert den Link oder null, wenn kein WLAN/Netz gefunden wurde.</summary>
        public string Start(IEnumerable<string> paths, bool demo = false)
        {
            Stop();
            files = paths.Where(p => demo || File.Exists(p)).Distinct().Take(20).ToList();
            if (files.Count == 0) return null;
            var ip = LocalAddress();
            if (ip == null) return null;
            var b = new byte[12];
            RandomNumberGenerator.Fill(b);
            token = Convert.ToBase64String(b).Replace('+', '-').Replace('/', '_').TrimEnd('=');
            Until = DateTime.Now + Lifetime;
            downloads = 0;
            if (demo) { demoMode = true; Url = $"http://{ip}:51234/{token}/"; return Url; }
            try
            {
                listener = new TcpListener(ip, 0);
                listener.Start();
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                Url = $"http://{ip}:{port}/{token}/";
                cts = new CancellationTokenSource();
                _ = Loop(listener, cts.Token);
                _ = Task.Delay(Lifetime).ContinueWith(_ => { if (DateTime.Now >= Until) Stop(); });
                return Url;
            }
            catch (Exception ex) { Program.Log(ex); Stop(); return null; }
        }

        public void Stop()
        {
            try { cts?.Cancel(); } catch { }
            try { listener?.Stop(); } catch { }
            listener = null; cts = null; demoMode = false;
            Url = null;
        }

        /// <summary>IPv4-Adresse im eigenen Netz: Adapter mit Gateway, privater Bereich (192.168…, 10…, 172.16–31…).</summary>
        public static IPAddress LocalAddress()
        {
            try
            {
                var cands = new List<(IPAddress Ip, int Score)>();
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    var props = ni.GetIPProperties();
                    bool gw = props.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any));
                    foreach (var ua in props.UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        var a = ua.Address.GetAddressBytes();
                        bool priv = a[0] == 192 && a[1] == 168 || a[0] == 10 || a[0] == 172 && a[1] >= 16 && a[1] <= 31;
                        if (!priv) continue;
                        int score = (gw ? 10 : 0) + (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 || ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet ? 2 : 0)
                                    - (ni.Description.IndexOf("virtual", StringComparison.OrdinalIgnoreCase) >= 0 || ni.Description.IndexOf("hyper-v", StringComparison.OrdinalIgnoreCase) >= 0 ? 8 : 0);
                        cands.Add((ua.Address, score));
                    }
                }
                return cands.OrderByDescending(c => c.Score).Select(c => c.Ip).FirstOrDefault();
            }
            catch (Exception ex) { Program.Log(ex); return null; }
        }

        async Task Loop(TcpListener l, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient c;
                try { c = await l.AcceptTcpClientAsync(ct); }
                catch { return; }
                _ = Task.Run(() => Serve(c));
            }
        }

        void Serve(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 10000;
                    client.SendTimeout = 60000;
                    var s = client.GetStream();
                    string line = ReadLine(s);
                    while (ReadLine(s) is string h && h.Length > 0) { }   // Kopfzeilen überspringen
                    var parts = (line ?? "").Split(' ');
                    if (parts.Length < 2 || parts[0] != "GET" || DateTime.Now >= Until) { Send(s, 404, "text/plain", Encoding.UTF8.GetBytes("Nicht gefunden")); return; }
                    var path = Uri.UnescapeDataString(parts[1]);
                    var prefix = "/" + token + "/";
                    if (!path.StartsWith(prefix, StringComparison.Ordinal)) { Send(s, 404, "text/plain", Encoding.UTF8.GetBytes("Nicht gefunden")); return; }
                    var rest = path.Substring(prefix.Length);
                    if (rest.Length == 0) { Send(s, 200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(Page())); return; }
                    if (!int.TryParse(rest.Split('/')[0], out int idx) || idx < 0 || idx >= files.Count) { Send(s, 404, "text/plain", Encoding.UTF8.GetBytes("Nicht gefunden")); return; }
                    var file = files[idx];
                    using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    string name = Path.GetFileName(file);
                    var head = "HTTP/1.1 200 OK\r\nContent-Type: application/octet-stream\r\nContent-Length: " + fs.Length +
                               "\r\nContent-Disposition: attachment; filename*=UTF-8''" + Uri.EscapeDataString(name) +
                               "\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n";
                    var hb = Encoding.ASCII.GetBytes(head);
                    s.Write(hb, 0, hb.Length);
                    fs.CopyTo(s);
                    Interlocked.Increment(ref downloads);
                    Downloaded?.Invoke(name);
                }
                catch (Exception ex) when (ex is IOException || ex is SocketException || ex is ObjectDisposedException) { }
                catch (Exception ex) { Program.Log(ex); }
            }
        }

        string Page()
        {
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html lang=\"de\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>Die Geile Insel</title>");
            sb.Append("<style>body{background:#000;color:#fff;font:16px -apple-system,system-ui,sans-serif;margin:0;padding:28px}h1{font-size:22px;margin:0 0 4px}p{color:#8e8e93;margin:0 0 22px}");
            sb.Append("a{display:block;background:#1c1c1e;color:#fff;text-decoration:none;border-radius:16px;padding:16px 18px;margin:10px 0}a span{float:right;color:#0a84ff}</style></head><body>");
            sb.Append("<h1>Von der Insel</h1><p>Antippen zum Herunterladen. Der Link gilt bis ").Append(Until.ToString("HH:mm")).Append(" Uhr.</p>");
            for (int i = 0; i < files.Count; i++)
            {
                string n = WebUtility.HtmlEncode(Path.GetFileName(files[i]));
                long len = 0;
                try { len = new FileInfo(files[i]).Length; } catch { }
                sb.Append("<a href=\"").Append(i).Append("/").Append(Uri.EscapeDataString(Path.GetFileName(files[i]))).Append("\">").Append(n)
                  .Append("<span>").Append(SizeText(len)).Append("</span></a>");
            }
            sb.Append("</body></html>");
            return sb.ToString();
        }

        public static string SizeText(long b) => b >= 1 << 20 ? (b / 1048576.0).ToString("0.#") + " MB" : Math.Max(1, b / 1024) + " KB";

        static string ReadLine(Stream s)
        {
            var sb = new StringBuilder();
            int c;
            while ((c = s.ReadByte()) >= 0 && sb.Length < 4096)
            {
                if (c == '\n') return sb.ToString().TrimEnd('\r');
                sb.Append((char)c);
            }
            return sb.Length > 0 ? sb.ToString() : null;
        }

        static void Send(Stream s, int code, string type, byte[] body)
        {
            var head = $"HTTP/1.1 {code} {(code == 200 ? "OK" : "Not Found")}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n";
            var hb = Encoding.ASCII.GetBytes(head);
            s.Write(hb, 0, hb.Length);
            s.Write(body, 0, body.Length);
        }
    }
}
