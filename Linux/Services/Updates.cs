using System;
using System.Net.Http;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>
    /// Fragt GitHub nach einer neueren Linux-Version (Releases mit Tag „linux-v…“).
    /// Beim Start und danach alle 12 Stunden; meldet jede neue Version nur einmal.
    /// </summary>
    public sealed class UpdateService
    {
        const string Api = "https://api.github.com/repos/SNIWI/DieGeileInsel/releases?per_page=20";
#if MACOS
        const string TagPrefix = "mac-v", Agent = "DieGeileInsel-macOS";
#else
        const string TagPrefix = "linux-v", Agent = "DieGeileInsel-Linux";
#endif
        public static readonly Version Current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);
        public static string CurrentText => $"{Current.Major}.{Current.Minor}.{Current.Build}";
        // erst nach Current anlegen (CreateClient braucht die Versionsnummer)
        static readonly HttpClient http = CreateClient();

        public Version Latest { get; private set; }
        public string Url { get; private set; }
        public DateTime LastCheck { get; private set; }
        public event Action<string, string> Found;     // Version, Adresse

        static HttpClient CreateClient()
        {
            var c = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd(Agent + "/" + CurrentText);   // GitHub verlangt einen Namen, ohne persönliche Daten
            c.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return c;
        }

        public async Task CheckAsync(Settings s, bool force = false)
        {
            if (!s.UpdateCheck && !force) return;
            if (!force && (DateTime.Now - LastCheck).TotalHours < 12) return;
            LastCheck = DateTime.Now;
            try
            {
                var list = JsonNode.Parse(await http.GetStringAsync(Api)) as JsonArray;
                if (list == null) return;
                Version best = null; string url = null;
                foreach (var r in list)
                {
                    string tag = r?["tag_name"]?.GetValue<string>() ?? "";
                    if (!tag.StartsWith(TagPrefix) || (r["draft"]?.GetValue<bool>() ?? false)) continue;
                    if (!Version.TryParse(tag.Substring(TagPrefix.Length), out var v)) continue;
                    if (best == null || v > best) { best = v; url = r["html_url"]?.GetValue<string>(); }
                }
                if (best == null) return;
                Latest = best; Url = url;
                var cur = new Version(Current.Major, Current.Minor, Math.Max(0, Current.Build));
                if (best > cur && s.UpdateSeen != best.ToString())
                {
                    s.UpdateSeen = best.ToString();
                    s.Save();
                    Found?.Invoke(best.ToString(), url);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException) { }
            catch (Exception ex) { Program.Log(ex); }
        }
    }
}
