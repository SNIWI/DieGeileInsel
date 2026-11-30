using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace DynamicIsland
{
    /// <summary>
    /// Logo einer Webseite als Cover (gleiches Verfahren wie unter Windows: Symbol aus dem HTML,
    /// apple-touch-icon oder favicon.ico, mittig auf ruhiger Fläche in seiner Farbe).
    /// </summary>
    public static class SiteLogo
    {
        static readonly HttpClient http = CreateHttp();
        static readonly ConcurrentDictionary<string, Bitmap> cache = new();

        static HttpClient CreateHttp()
        {
            var h = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            h.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36");
            return h;
        }

        /// <summary>Unter Windows aus der Adresszeile des Browsers. Unter Linux liefert MPRIS die Adresse direkt (xesam:url).</summary>
        public static string FindDomain(string mediaTitle) => null;

        public static string DomainOf(string address)
        {
            if (string.IsNullOrWhiteSpace(address)) return null;
            address = address.Trim();
            if (address.Length < 4 || address.Contains(' ')) return null;
            if (!address.Contains("://")) address = "https://" + address;
            if (!Uri.TryCreate(address, UriKind.Absolute, out var u)) return null;
            if (u.Scheme != "http" && u.Scheme != "https") return null;
            string host = u.Host.ToLowerInvariant();
            if (!host.Contains('.')) return null;
            if (host.StartsWith("www.")) host = host.Substring(4);
            return host;
        }

        /// <summary>Schöner Name aus der Domain: „music.amazon.de“ → „Amazon“, „twitch.tv“ → „Twitch“.</summary>
        public static string NameOf(string domain)
        {
            if (string.IsNullOrEmpty(domain)) return null;
            var parts = domain.Split('.');
            string core = parts.Length >= 2 ? parts[parts.Length - 2] : parts[0];
            if (parts.Length >= 3 && (core == "co" || core == "com" || core == "org")) core = parts[parts.Length - 3];
            return core.Length == 0 ? domain : char.ToUpperInvariant(core[0]) + core.Substring(1);
        }

        public static async Task<Bitmap> GetAsync(string domain)
        {
            if (string.IsNullOrEmpty(domain)) return null;
            if (cache.TryGetValue(domain, out var hit)) return hit;
            Bitmap icon = null;
            try
            {
                string root = "https://" + domain;
                var urls = new System.Collections.Generic.List<string>();
                try
                {
                    string html = await http.GetStringAsync(root + "/");
                    foreach (Match m in Regex.Matches(html, "<link[^>]+>", RegexOptions.IgnoreCase))
                    {
                        string tag = m.Value;
                        var rel = Regex.Match(tag, "rel\\s*=\\s*[\"']([^\"']+)", RegexOptions.IgnoreCase).Groups[1].Value.ToLowerInvariant();
                        if (!rel.Contains("icon")) continue;
                        var href = Regex.Match(tag, "href\\s*=\\s*[\"']([^\"']+)", RegexOptions.IgnoreCase).Groups[1].Value;
                        if (string.IsNullOrEmpty(href) || href.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)) continue;
                        var sz = Regex.Match(tag, "sizes\\s*=\\s*[\"'](\\d+)", RegexOptions.IgnoreCase).Groups[1].Value;
                        int size = int.TryParse(sz, out var n) ? n : rel.Contains("apple") ? 180 : 32;
                        if (Uri.TryCreate(new Uri(root + "/"), System.Net.WebUtility.HtmlDecode(href), out var abs))
                            urls.Add(size.ToString("D5") + "|" + abs);
                    }
                }
                catch { }
                var ordered = urls.OrderByDescending(x => x).Select(x => x.Substring(6)).ToList();
                ordered.Add(root + "/apple-touch-icon.png");
                ordered.Add(root + "/favicon.ico");
                foreach (var u in ordered.Distinct())
                {
                    icon = await LoadAsync(u);
                    if (icon != null && icon.PixelSize.Width >= 16) break;
                    icon = null;
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            var labels = domain.Split('.');
            if (icon == null && labels.Length > 2)
            {
                var parent = await GetAsync(string.Join(".", labels.Skip(labels.Length - 2)));
                cache[domain] = parent;
                return parent;
            }
            Bitmap cover = null;
            if (icon != null) { try { cover = Compose(icon); } catch (Exception ex) { Program.Log(ex); cover = icon; } }
            cache[domain] = cover;
            return cover;
        }

        static async Task<Bitmap> LoadAsync(string url)
        {
            try
            {
                var bytes = await http.GetByteArrayAsync(url);
                if (bytes.Length < 60) return null;
                using var ms = new System.IO.MemoryStream(bytes);
                return new Bitmap(ms);
            }
            catch { return null; }
        }

        static Bitmap Compose(Bitmap icon)
        {
            const int S = 200;
            var accent = MediaService.AccentOf(icon);
            var bg = Color.FromRgb((byte)(accent.R * 0.22 + 18), (byte)(accent.G * 0.22 + 18), (byte)(accent.B * 0.22 + 18));
            double logo = icon.PixelSize.Width >= 96 ? 120 : 96;
            var rtb = new RenderTargetBitmap(new PixelSize(S, S));
            using (var dc = rtb.CreateDrawingContext())
            {
                dc.DrawRectangle(new SolidColorBrush(bg), null, new Rect(0, 0, S, S));
                var r = new Rect((S - logo) / 2, (S - logo) / 2, logo, logo);
                using (dc.PushClip(new RoundedRect(r, logo * 0.22)))
                    dc.DrawImage(icon, new Rect(0, 0, icon.PixelSize.Width, icon.PixelSize.Height), r);
            }
            return rtb;
        }

        /// <summary>Hat das Bild durchsichtige Stellen? Dann ist es ein App-Symbol, kein echtes Cover.</summary>
        public static bool LooksLikeIcon(Bitmap bmp)
        {
            try
            {
                if (bmp == null) return true;
                int w = bmp.PixelSize.Width, h = bmp.PixelSize.Height;
                var px = new byte[w * h * 4];
                var gh = GCHandle.Alloc(px, GCHandleType.Pinned);
                try { bmp.CopyPixels(new PixelRect(0, 0, w, h), gh.AddrOfPinnedObject(), px.Length, w * 4); }
                finally { gh.Free(); }
                int clear = 0, total = 0;
                for (int i = 3; i < px.Length; i += 16) { total++; if (px[i] < 200) clear++; }
                return total > 0 && clear > total * 0.08;
            }
            catch { return false; }
        }
    }
}
