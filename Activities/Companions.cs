using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DynamicIsland
{
    /// <summary>
    /// Eigene Wegbegleiter statt der Katzen – als Erweiterung im Ordner <c>Erweiterungen\Begleiter\&lt;Paket&gt;</c>.
    /// Ein Paket enthält bis zu 4 Begleiter mit Bildern je Zustand (sitzen, schlafen, laufen, freuen).
    /// Sie verhalten sich wie die Katzen (hüpfen, herumlaufen, einschlafen, Herz beim Streicheln, Kratzbaum).
    /// Beschreibung des Formats: docs/ERWEITERUNGEN.md, Abschnitt „Eigene Begleiter“.
    /// </summary>
    public sealed class Companion
    {
        public string Name = "Begleiter";
        public List<ImageSource> Idle = new List<ImageSource>(), Sleep = new List<ImageSource>(),
                                 Walk = new List<ImageSource>(), Happy = new List<ImageSource>();
        public double Fps = 3;
        public double Size = 1;
        public bool Pixel;   // Pixelbilder scharf vergrößern statt weichzeichnen
    }

    public sealed class CompanionPack
    {
        public string Key, Name, Description, Dir;
        public List<Companion> Members = new List<Companion>();
    }

    public static class Companions
    {
        public static string Folder => Path.Combine(Extensions.Folder, "Begleiter");

        static string cacheKey;
        static CompanionPack cache;
        static string cachePack;
        static DateTime cacheAt;

        /// <summary>Alle Pakete im Ordner (Unterordner mit begleiter.json oder einfach mit Bildern).</summary>
        public static List<CompanionPack> Scan()
        {
            var list = new List<CompanionPack>();
            try
            {
                if (!Directory.Exists(Folder)) return list;
                foreach (var d in Directory.GetDirectories(Folder).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
                {
                    var p = Load(d, false);
                    if (p != null) list.Add(p);
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return list;
        }

        /// <summary>Das gewählte Paket (null = Katzen). Wird zwischengespeichert, bis sich Ordner oder Wahl ändern.</summary>
        public static CompanionPack Active(Settings s)
        {
            var key = s?.CompanionPack;
            if (string.IsNullOrEmpty(key)) return null;
            // höchstens alle 2 s auf der Platte nachsehen (wird oft abgefragt)
            if (key == cachePack && (DateTime.UtcNow - cacheAt).TotalSeconds < 2) return cache;
            cachePack = key; cacheAt = DateTime.UtcNow;
            var dir = Path.Combine(Folder, key);
            string stamp;
            try { stamp = key + "|" + Directory.GetLastWriteTimeUtc(dir).Ticks + "|" + (File.Exists(Path.Combine(dir, "begleiter.json")) ? File.GetLastWriteTimeUtc(Path.Combine(dir, "begleiter.json")).Ticks : 0); }
            catch { return null; }
            if (stamp == cacheKey) return cache;
            cacheKey = stamp;
            cache = Directory.Exists(dir) ? Load(dir, true) : null;
            return cache;
        }

        /// <summary>Wer gerade gezeigt wird: Begleiter des Pakets (als Katzen-Einträge) oder die eigenen Katzen.</summary>
        public static List<CatConfig> Shown(Settings s)
        {
            var p = Active(s);
            if (p == null || p.Members.Count == 0) return s.Cats ?? new List<CatConfig>();
            return p.Members.Take(4).Select(m => new CatConfig { Name = m.Name, Size = m.Size, Mood = "calm", Companion = m }).ToList();
        }

        /// <summary>Kennung für „hat sich etwas geändert?“ (Island baut die Begleiter dann neu).</summary>
        public static string Signature(Settings s)
        {
            var p = Active(s);
            return p == null ? "" : p.Key + "|" + cacheKey;
        }

        // ---------------------------------------------------------------
        //  Laden
        // ---------------------------------------------------------------
        static readonly string[] ImageExt = { ".png", ".gif", ".jpg", ".jpeg", ".bmp", ".webp" };

        static CompanionPack Load(string dir, bool images)
        {
            var pack = new CompanionPack { Key = Path.GetFileName(dir), Name = Path.GetFileName(dir), Dir = dir };
            var json = Path.Combine(dir, "begleiter.json");
            if (File.Exists(json))
            {
                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(json), new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                    var r = doc.RootElement;
                    pack.Name = Str(r, "name") ?? pack.Name;
                    pack.Description = Str(r, "beschreibung") ?? Str(r, "description");
                    bool pixel = Bool(r, "pixel");
                    if (r.TryGetProperty("begleiter", out var arr) && arr.ValueKind == JsonValueKind.Array)
                        foreach (var m in arr.EnumerateArray())
                        {
                            var c = new Companion
                            {
                                Name = Str(m, "name") ?? "Begleiter",
                                Fps = Num(m, "fps", 3),
                                Size = Math.Max(0.7, Math.Min(1.3, Num(m, "groesse", 1))),
                                Pixel = m.TryGetProperty("pixel", out _) ? Bool(m, "pixel") : pixel
                            };
                            if (images && m.TryGetProperty("bilder", out var b) && b.ValueKind == JsonValueKind.Object)
                            {
                                c.Idle = Frames(dir, b, "sitzen");
                                c.Sleep = Frames(dir, b, "schlafen");
                                c.Walk = Frames(dir, b, "laufen");
                                c.Happy = Frames(dir, b, "freuen");
                            }
                            pack.Members.Add(c);
                        }
                }
                catch (Exception ex) { Program.Log(ex); return null; }
            }
            else
            {
                // ohne begleiter.json: jedes Bild im Ordner ist ein Begleiter (nur „sitzen“)
                try
                {
                    foreach (var f in Directory.GetFiles(dir).Where(f => ImageExt.Contains(Path.GetExtension(f).ToLowerInvariant()))
                                                            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).Take(4))
                    {
                        var c = new Companion { Name = Path.GetFileNameWithoutExtension(f) };
                        if (images) { var img = LoadImage(f); if (img != null) c.Idle.Add(img); }
                        pack.Members.Add(c);
                    }
                }
                catch (Exception ex) { Program.Log(ex); }
            }
            if (pack.Members.Count == 0) return null;
            if (images) pack.Members.RemoveAll(m => m.Idle.Count == 0);   // ohne Bild zum Sitzen nicht zeigbar
            return pack;
        }

        static List<ImageSource> Frames(string dir, JsonElement b, string key)
        {
            var list = new List<ImageSource>();
            if (!b.TryGetProperty(key, out var v)) return list;
            IEnumerable<string> files = v.ValueKind == JsonValueKind.Array
                ? v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString())
                : v.ValueKind == JsonValueKind.String ? new[] { v.GetString() } : Array.Empty<string>();
            foreach (var f in files.Take(12))
            {
                var img = LoadImage(Path.Combine(dir, f));
                if (img != null) list.Add(img);
            }
            return list;
        }

        static ImageSource LoadImage(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;   // Datei bleibt nicht gesperrt
                bi.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                bi.UriSource = new Uri(Path.GetFullPath(path));
                bi.DecodePixelWidth = 128;
                bi.EndInit();
                bi.Freeze();
                return bi;
            }
            catch (Exception ex) { Program.Log(ex); return null; }
        }

        static string Str(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        static double Num(JsonElement e, string k, double d) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : d;
        static bool Bool(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;

        // ---------------------------------------------------------------
        //  Beispiel-Paket „Wüste“ (Pixelbilder, werden hier erzeugt)
        // ---------------------------------------------------------------
        // Raster: . leer · Buchstaben = Farbe aus der Palette · e = Auge (beim Blinzeln/Schlafen geschlossen).
        // Große Figuren werden als linke Hälfte gezeichnet und gespiegelt (gleich breit, symmetrisch).

        sealed class PixelFrame
        {
            public string State; public string[] Grid; public bool EyesClosed;
            public PixelFrame(string state, string[] grid, bool closed = false) { State = state; Grid = grid; EyesClosed = closed; }
        }

        sealed class PixelDef
        {
            public string Key, Name; public double Fps; public Dictionary<char, string> Pal; public List<PixelFrame> Frames = new List<PixelFrame>();
        }

        /// <summary>Linke Hälfte spiegeln; <paramref name="swap"/> tauscht Zeichen auf der rechten Seite (Licht links, Schatten rechts).</summary>
        static string[] Mirror(string[] left, string swap = "")
        {
            var map = new Dictionary<char, char>();
            for (int i = 0; i + 1 < swap.Length; i += 2) map[swap[i]] = swap[i + 1];
            return left.Select(r =>
            {
                var right = new string(r.Reverse().Select(ch => map.TryGetValue(ch, out var m) ? m : ch).ToArray());
                return r + right;
            }).ToArray();
        }

        static string[] Swap(string[] g, char from, char to) => g.Select(r => r.Replace(from, to)).ToArray();

        /// <summary>Ganze Figur verschieben: dy &gt; 0 nach unten. Nur die Zeilen bis <paramref name="lastRow"/> (Boden bleibt).</summary>
        static string[] Move(string[] g, int dx, int dy, int lastRow)
        {
            int w = g[0].Length, h = g.Length;
            var o = g.Select(r => r.ToCharArray()).ToArray();
            for (int y = 0; y <= lastRow; y++) for (int x = 0; x < w; x++) o[y][x] = '.';
            for (int y = 0; y <= lastRow; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = g[y][x];
                    if (ch == '.') continue;
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                    if (ny > lastRow && g[ny][nx] != '.') continue;   // nicht in den Boden malen
                    o[ny][nx] = ch;
                }
            return o.Select(r => new string(r)).ToArray();
        }

        /// <summary>Beine im Schritt: linke und rechte Hälfte der Zeilen ab <paramref name="fromRow"/> seitlich versetzen.</summary>
        static string[] Step(string[] g, int fromRow, int toRow, int leftDx, int rightDx)
        {
            var o = g.ToArray();
            int w = g[0].Length, half = w / 2;
            for (int y = fromRow; y <= toRow; y++)
            {
                var row = new string('.', w).ToCharArray();
                for (int x = 0; x < w; x++)
                {
                    char ch = g[y][x];
                    if (ch == '.') continue;
                    int nx = x + (x < half ? leftDx : rightDx);
                    if (nx >= 0 && nx < w) row[nx] = ch;
                }
                o[y] = new string(row);
            }
            return o;
        }

        static string[] Dots(string[] g, char ch, params (int x, int y)[] pts)
        {
            var o = g.Select(r => r.ToCharArray()).ToArray();
            foreach (var (x, y) in pts) if (y >= 0 && y < o.Length && x >= 0 && x < o[y].Length && o[y][x] == '.') o[y][x] = ch;
            return o.Select(r => new string(r)).ToArray();
        }

        static List<PixelDef> DesertDefs()
        {
            var defs = new List<PixelDef>();

            // ---- Sandwurm: steigt mit offenem Maul (Zahnkranz, glühender Schlund) aus der Düne ----
            var worm = Mirror(new[]
            {
                "............",
                "........kkkk",
                "......kkllww",
                ".....klltwtt",
                "....klttmmmm",
                "....ktmmqqqg",
                "...kltmqgggg",
                "...kltmqgggg",
                "....ktmmqqqg",
                "....klttmmmm",
                ".....klltwtt",
                "......kkllww",
                "......knnnnn",
                "......kllwww",
                "......kllwww",
                "......knnnnn",
                ".......kllww",
                ".......kllww",
                ".......knnnn",
                "....ppdkllww",
                "..pdddsskllw",
                ".pdsssssssss",
                "dsssssssssss",
                "dddddddddddd",
            }, "lr");
            var wormSleep = Mirror(new[]
            {
                "............", "............", "............", "............", "............", "............",
                "............", "............", "............", "............", "............", "............",
                "............", "............",
                "........kkkk",
                "......kkwwww",
                ".....kllwwww",
                ".....knnnnnn",
                "....kllwwwww",
                "...pkllwwwww",
                "..pdknnnnnnn",
                ".pdsssssssss",
                "dsssssssssss",
                "dddddddddddd",
            }, "lr");
            var wormDim = Swap(Swap(worm, 'q', 'm'), 'g', 'q');   // Glühen pulsiert
            var wormSway = Move(worm, 1, 0, 18);                       // schwankt beim Kriechen
            var wormSway2 = Dots(Move(worm, -1, 1, 18), 'p', (2, 17), (21, 16), (4, 13), (19, 12));   // taucht kurz ab, Sand spritzt
            var wormHappy = Dots(Move(Swap(Swap(worm, 'g', 'G'), 'q', 'g'), 0, -1, 18), 'p', (3, 2), (20, 1), (2, 7), (21, 6), (5, 11), (18, 10));
            defs.Add(new PixelDef
            {
                Key = "sandwurm", Name = "Sandwurm", Fps = 2,
                Pal = new Dictionary<char, string>
                {
                    ['k'] = "#3A2616", ['t'] = "#F4E6C8", ['m'] = "#2A160C", ['g'] = "#C46A2A", ['q'] = "#8E4A1C", ['G'] = "#FFB04A",
                    ['w'] = "#8A6A4C", ['l'] = "#A8876A", ['r'] = "#5E4630", ['n'] = "#4A3828",
                    ['s'] = "#E9C88E", ['d'] = "#C99A5B", ['p'] = "#F3DDAE"
                },
                Frames =
                {
                    new PixelFrame("sitzen", worm), new PixelFrame("sitzen", worm), new PixelFrame("sitzen", wormDim),
                    new PixelFrame("schlafen", wormSleep),
                    new PixelFrame("laufen", wormSway), new PixelFrame("laufen", wormSway2),
                    new PixelFrame("freuen", wormHappy),
                }
            });

            // ---- Springmaus (wie bisher, 16 × 16) ----
            var mouse = new[]
            {
                "................",
                "..kk.......kk...",
                ".kppk.....kppk..",
                ".kppk.....kppk..",
                ".kppk.....kppk..",
                "..kook...kook...",
                "...koooooook....",
                "..kooeoooeook...",
                "..koooonooook...",
                "...kooolloook...",
                "....kolllok.....",
                "....kolllokk....",
                "...kkollokk.kk..",
                "...kook.kok...k.",
                "..kkkk..kkk...k.",
                "..............k.",
            };
            defs.Add(new PixelDef
            {
                Key = "springmaus", Name = "Springmaus", Fps = 4,
                Pal = new Dictionary<char, string> { ['o'] = "#D9A86C", ['l'] = "#F3DDB8", ['p'] = "#E59A9A", ['k'] = "#6B4524", ['e'] = "#1E140C", ['n'] = "#7A3E3E" },
                Frames =
                {
                    new PixelFrame("sitzen", mouse), new PixelFrame("sitzen", mouse), new PixelFrame("sitzen", mouse),
                    new PixelFrame("sitzen", mouse), new PixelFrame("sitzen", mouse), new PixelFrame("sitzen", mouse, true),
                    new PixelFrame("schlafen", Move(mouse, 0, 1, 15), true),
                    new PixelFrame("laufen", mouse), new PixelFrame("laufen", Move(mouse, 0, -1, 15)),
                    new PixelFrame("freuen", Move(mouse, 0, -1, 15), true),
                }
            });

            // ---- Wüstenkrieger: Kapuzenmantel, dunkler Anzug mit Rippen, Gesichtstuch ----
            var body = Mirror(new[]
            {
                "............",
                "..........kk",
                "........kkhh",
                ".......khhhh",
                "......khhccc",
                "......khcfff",
                "......khfeff",
                "......khffff",
                "......khmmmm",
                "......khmmmo",
                ".....khhhmmm",
                "....khhhksss",
                "....khHHksrs",
                "...khhHHksss",
                "...khhHHkSSS",
                "...khhHHksss",
                "...khhHHksrs",
                "...khhhHksss",
                "....khhhksss",
                ".....kkhkssk",
                "......kkkssk",
                "........kbbk",
                ".......kbbbk",
                "....dddddddd",
            });
            var warSleep = Move(Swap(body, 'f', 'f'), 0, 1, 22);
            defs.Add(new PixelDef
            {
                Key = "krieger", Name = "Wüstenkrieger", Fps = 3,
                Pal = new Dictionary<char, string>
                {
                    ['k'] = "#241A12", ['h'] = "#8C6A4A", ['H'] = "#6F5238", ['c'] = "#B08A62", ['f'] = "#D6A27A", ['e'] = "#1B2A3A",
                    ['m'] = "#4F453C", ['o'] = "#3A322B", ['s'] = "#3E3833", ['r'] = "#5A524A", ['S'] = "#2A2622", ['b'] = "#2E241B", ['d'] = "#C99A5B"
                },
                Frames =
                {
                    new PixelFrame("sitzen", body), new PixelFrame("sitzen", body), new PixelFrame("sitzen", body),
                    new PixelFrame("sitzen", body), new PixelFrame("sitzen", body), new PixelFrame("sitzen", body, true),
                    new PixelFrame("schlafen", warSleep, true),
                    new PixelFrame("laufen", Step(body, 19, 22, -1, 0)), new PixelFrame("laufen", body),
                    new PixelFrame("laufen", Step(body, 19, 22, 0, 1)), new PixelFrame("laufen", body),
                    new PixelFrame("freuen", Move(body, 0, -1, 22), true),
                }
            });
            return defs;
        }

        /// <summary>Legt das Beispiel-Paket „Wüste“ an (Pixelbilder + begleiter.json) und gibt den Ordner zurück.</summary>
        public static string WriteExample()
        {
            var dir = Path.Combine(Folder, "Wueste");
            Directory.CreateDirectory(dir);
            // ältere Bilder des Beispiels entfernen (andere Dateien bleiben)
            foreach (var old in Directory.GetFiles(dir, "*.png").Where(p => new[] { "sandwurm-", "springmaus-", "nomade-", "krieger-" }.Any(x => Path.GetFileName(p).StartsWith(x))))
                try { File.Delete(old); } catch { }
            var members = new List<object>();
            foreach (var d in DesertDefs())
            {
                var bilder = new Dictionary<string, object>();
                var saved = new Dictionary<PixelFrame, string>();
                foreach (var grp in d.Frames.GroupBy(x => x.State))
                {
                    var names = new List<string>();
                    int i = 0;
                    foreach (var fr in grp)
                    {
                        // gleiches Bild mehrfach = bleibt länger stehen, wird nur einmal gespeichert
                        var same = saved.Keys.FirstOrDefault(k => k.State == fr.State && ReferenceEquals(k.Grid, fr.Grid) && k.EyesClosed == fr.EyesClosed);
                        if (same != null) { names.Add(saved[same]); continue; }
                        var name = d.Key + "-" + fr.State + "-" + (++i) + ".png";
                        Save(Path.Combine(dir, name), fr.Grid, d.Pal, fr.EyesClosed);
                        saved[fr] = name;
                        names.Add(name);
                    }
                    bilder[grp.Key] = names;
                }
                members.Add(new Dictionary<string, object> { ["name"] = d.Name, ["fps"] = d.Fps, ["bilder"] = bilder });
            }
            var root = new Dictionary<string, object>
            {
                ["name"] = "Wüste",
                ["beschreibung"] = "Beispiel: Sandwurm, Springmaus und Wüstenkrieger als Pixel-Begleiter. Bilder austauschen oder eigene Pakete daneben anlegen.",
                ["pixel"] = true,
                ["begleiter"] = members
            };
            File.WriteAllText(Path.Combine(dir, "begleiter.json"),
                JsonSerializer.Serialize(root, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
            cacheKey = null; cachePack = null;
            return dir;
        }

        /// <summary>Pixelraster als PNG, vergrößert auf etwa 64–72 px (sieht auch im Bildbetrachter gut aus).</summary>
        static void Save(string file, string[] grid, Dictionary<char, string> pal, bool eyesClosed)
        {
            int h = grid.Length, w = grid.Max(r => r.Length), k = Math.Max(2, (int)Math.Round(68.0 / Math.Max(w, h)));
            int W = w * k, H = h * k;
            var px = new byte[W * H * 4];
            for (int y = 0; y < h; y++)
            {
                var row = grid[y];
                for (int x = 0; x < row.Length; x++)
                {
                    char ch = row[x];
                    if (ch == '.') continue;
                    bool lid = ch == 'e' && eyesClosed;
                    if (lid) ch = LidFor(row, x, pal);
                    if (!pal.TryGetValue(ch, out var hex)) continue;
                    var c = (Color)ColorConverter.ConvertFromString(hex);
                    for (int dy = 0; dy < k; dy++)
                        for (int dx = 0; dx < k; dx++)
                        {
                            int i = ((y * k + dy) * W + (x * k + dx)) * 4;
                            // geschlossenes Auge: nur ein dunkler Strich unten
                            if (lid && dy == k - 1) { px[i] = 0x10; px[i + 1] = 0x18; px[i + 2] = 0x22; px[i + 3] = 255; continue; }
                            px[i] = c.B; px[i + 1] = c.G; px[i + 2] = c.R; px[i + 3] = 255;
                        }
                }
            }
            var bmp = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgra32, null, px, W * 4);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using var fs = File.Create(file);
            enc.Save(fs);
        }

        /// <summary>Farbe des Lids: die Hautfarbe links oder rechts neben dem Auge.</summary>
        static char LidFor(string row, int x, Dictionary<char, string> pal)
        {
            foreach (int dx in new[] { -1, 1, -2, 2 })
            {
                int i = x + dx;
                if (i >= 0 && i < row.Length && row[i] != 'e' && row[i] != '.' && row[i] != 'k' && pal.ContainsKey(row[i])) return row[i];
            }
            return 'e';
        }
    }
}
