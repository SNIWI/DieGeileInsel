using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DynamicIsland
{
    // Das Claude-Büro als Pixelbild: Pixelpuffer, Schrift, Ablauf und Zeichnung. Ohne Oberfläche (kein WPF),
    // damit Windows, Linux und macOS dieselbe Datei nutzen können. Die Bilddaten stehen in PixelDaten.cs.

    /// <summary>Die Farben der festen Palette als 0xAARRGGBB, dazu je eine Stufe dunkler und heller (immer Farben aus derselben Palette).</summary>
    internal static class PixInk
    {
        static readonly Dictionary<int, int> darker = Darker();

        public static readonly int Tinte = Of("tinte"), Nacht = Of("nacht"), Schiefer = Of("schiefer"), Grau = Of("grau"), Hell = Of("hell"), Weiss = Of("weiss"),
            Wein = Of("wein"), Braun = Of("braun"), Holz = Of("holz"), Eiche = Of("eiche"), Sand = Of("sand"), Gelb = Of("gelb"), Orange = Of("orange"),
            Rot = Of("rot"), Rosa = Of("rosa"), Violett = Of("violett"), Blau = Of("blau"), Himmel = Of("himmel"), Gruen = Of("gruen"), Blatt = Of("blatt");

        public static int Of(string name, int step = 0) =>
            unchecked((int)PixelData.Palette[step < 0 ? PixelData.Dunkel[name] : step > 0 ? PixelData.Hell[name] : name]);

        static Dictionary<int, int> Darker()
        {
            var d = new Dictionary<int, int>();
            foreach (var n in PixelData.Palette.Keys) d[Of(n)] = Of(n, -1);
            return d;
        }

        /// <summary>Palettenwechsel: eine Stufe dunkler (so machten es die alten Spiele statt Durchsichtigkeit).</summary>
        public static int Dark(int argb) => darker.TryGetValue(argb, out int c) ? c : argb;
    }

    /// <summary>Ein Bild, zerlegt in seine sichtbaren Pixel.</summary>
    internal sealed class PixSprite
    {
        public readonly int W, H;
        public readonly byte[] X, Y;
        public readonly char[] Key;

        PixSprite(string name)
        {
            if (!PixelData.Bild.TryGetValue(name, out var rows)) rows = PixelData.FestBild[name];
            if (name == "kopf")
            {
                // nur die linke Hälfte ist gemalt; auf der rechten Wange liegt kein Schatten (das erste S wird s)
                var full = new string[rows.Length];
                for (int i = 0; i < rows.Length; i++)
                {
                    var c = rows[i].ToCharArray();
                    Array.Reverse(c);
                    int s = Array.IndexOf(c, 'S');
                    if (s >= 0) c[s] = 's';
                    full[i] = rows[i] + new string(c);
                }
                rows = full;
            }
            W = rows[0].Length;
            H = rows.Length;
            var xs = new List<byte>();
            var ys = new List<byte>();
            var ks = new List<char>();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (rows[y][x] != '.') { xs.Add((byte)x); ys.Add((byte)y); ks.Add(rows[y][x]); }
            X = xs.ToArray();
            Y = ys.ToArray();
            Key = ks.ToArray();
        }

        static readonly Dictionary<string, PixSprite> all = new Dictionary<string, PixSprite>();
        public static PixSprite Of(string name)
        {
            lock (all) return all.TryGetValue(name, out var s) ? s : all[name] = new PixSprite(name);
        }

        /// <summary>Farbtabelle Buchstabe → Farbe (0 = nicht malen): die festen Farben, dazu eigene.</summary>
        public static int[] Colors(params (char Key, string Name, int Step)[] own)
        {
            var t = new int[128];
            foreach (var f in PixelData.Fest) t[f.Key] = PixInk.Of(f.Value);
            foreach (var (k, n, s) in own) t[k] = PixInk.Of(n, s);
            return t;
        }

        public static readonly int[] Fixed = Colors();
    }

    /// <summary>
    /// Die Pixel-Schrift. Zeichen, die der Vorlage fehlen, stehen in einer eigenen Tabelle; Akzente fallen auf den Grundbuchstaben zurück,
    /// Emojis fallen weg. Texte einmal durch <see cref="Clean"/> schicken, danach kennt die Schrift jedes Zeichen.
    /// </summary>
    internal static class PixFont
    {
        public sealed class Glyph { public int W; public byte[] X, Y; }

        // Ergänzung im selben Stil: 7 hoch, dazu 2 Zeilen Unterlänge. Erstes Zeichen = Taste, dann die Zeilen.
        const string More = @"
\ #.. #.. .#. .#. .#. ..# ..#
@ .###. #...# #.### #.#.# #.### #.... .###.
# .#.#. .#.#. ##### .#.#. ##### .#.#. .#.#.
% ##..# ##..# ...#. ..#.. .#... #..## #..##
& .#.. #.#. #.#. .#.. #.## #.#. .#.#
= ... ... ### ... ### ... ...
< ... ..# .#. #.. .#. ..# ...
> ... #.. .#. ..# .#. #.. ...
[ ## #. #. #. #. #. ##
] ## .# .# .# .# .# ##
{ ..# .#. .#. #.. .#. .#. ..#
} #.. .#. .#. ..# .#. .#. #..
* ... #.# .#. #.# ... ... ...
' # # . . . . .
"" #.# #.# ... ... ... ... ...
; .. .. .# .. .. .. .# #.
| # # # # # # #
$ .#. .## #.. .#. ..# ##. .#.
€ ..## .#.. ###. .#.. ###. .#.. ..##
~ .... .... .#.# #.#. .... .... ....
^ .#. #.# ... ... ... ... ...
` #. .# .. .. .. .. ..
– .... .... .... #### .... .... ....
— ...... ...... ...... ###### ...... ...... ......
§ .## #.. .#. #.# .#. ..# ##.
° .#. #.# .#. ... ... ... ...
× ... ... #.# .#. #.# ... ...
→ ..... ..#.. ...#. ##### ...#. ..#.. .....
← ..... ..#.. .#... ##### .#... ..#.. .....
‹ ... ..# .#. #.. .#. ..# ...
» ..... #.#.. .#.#. ..#.# .#.#. #.#.. .....
« ..... ..#.# .#.#. #.#.. .#.#. ..#.# .....
† .#. ### .#. .#. .#. .#. .#.
² ##. ..# .#. #.. ### ... ...
³ ##. ..# .#. ..# ##. ... ...
µ ... ... #.# #.# #.# #.# ### #.. #..";

        // Verwandte Zeichen: links, was im Text steht, rechts, was gemalt wird
        static readonly Dictionary<char, string> alike = new Dictionary<char, string>
        {
            ['”'] = "“", ['‟'] = "“", ['″'] = "“", ['‚'] = ",", ['‘'] = "'", ['’'] = "'", ['´'] = "'", ['′'] = "'", ['‛'] = "'",
            ['‐'] = "-", ['‑'] = "-", ['‒'] = "–", ['−'] = "-", ['―'] = "—", ['•'] = "·", ['‧'] = "·", ['∙'] = "·", ['●'] = "·", ['‣'] = "›", ['⁄'] = "/",
            ['¿'] = "?", ['¡'] = "!", ['ẞ'] = "ß", ['ø'] = "o", ['Ø'] = "O", ['æ'] = "ae", ['Æ'] = "Ae", ['œ'] = "oe", ['Œ'] = "Oe", ['ł'] = "l", ['Ł'] = "L",
            ['đ'] = "d", ['Đ'] = "D", ['ð'] = "d", ['Ð'] = "D", ['þ'] = "th", ['Þ'] = "Th", ['ı'] = "i", ['ħ'] = "h", ['ŋ'] = "n", ['ſ'] = "s",
            ['½'] = "1/2", ['¼'] = "1/4", ['¾'] = "3/4", ['±'] = "+-", ['¦'] = "|", ['⇒'] = "→", ['➜'] = "→", ['➔'] = "→", ['⟶'] = "→", ['¹'] = "1", ['μ'] = "µ",
            ['£'] = "L", ['¥'] = "Y", ['÷'] = "/", ['≤'] = "<=", ['≥'] = ">=", ['≠'] = "!=", ['≈'] = "~", ['∞'] = "oo"
        };

        static readonly Glyph[] low = new Glyph[256];
        static readonly Dictionary<char, Glyph> high = new Dictionary<char, Glyph>();
        static readonly Glyph unknown;

        static PixFont()
        {
            void Add(char c, string[] rows)
            {
                var g = new Glyph();
                var xs = new List<byte>();
                var ys = new List<byte>();
                for (int y = 0; y < rows.Length; y++)
                {
                    g.W = Math.Max(g.W, rows[y].Length);
                    for (int x = 0; x < rows[y].Length; x++) if (rows[y][x] == '#') { xs.Add((byte)x); ys.Add((byte)y); }
                }
                g.X = xs.ToArray();
                g.Y = ys.ToArray();
                if (c < 256) low[c] = g; else high[c] = g;
            }
            foreach (var z in More.Split('\n'))
            {
                var t = z.Trim('\r', ' ').Split(' ');
                if (t.Length > 1) Add(t[0][0], t.AsSpan(1).ToArray());
            }
            foreach (var f in PixelData.Schrift) Add(f.Key, f.Value);   // die Vorlage hat Vorrang
            unknown = low['?'];
        }

        static Glyph Find(char c) => c < 256 ? low[c] : high.TryGetValue(c, out var g) ? g : null;
        public static Glyph Of(char c) => Find(c) ?? unknown;
        public static bool Knows(char c) => Find(c) != null;

        /// <summary>Breite eines Textes in Kunst-Pixeln.</summary>
        public static int Width(string t, int scale = 1)
        {
            int w = 0;
            foreach (char c in t) w += (Of(c).W + 1) * scale;
            return Math.Max(0, w - scale);
        }

        /// <summary>Text so umschreiben, dass die Schrift jedes Zeichen kennt. Zeilenumbrüche werden zu Leerzeichen. Stürzt nie ab.</summary>
        public static string Clean(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            bool fine = t[0] != ' ' && t[t.Length - 1] != ' ';
            for (int i = 0; i < t.Length && fine; i++) fine = Knows(t[i]) && !(t[i] == ' ' && t[i - 1] == ' ');
            if (fine) return t;

            var b = new StringBuilder(t.Length);
            void Put(char c)
            {
                if (c == ' ' && (b.Length == 0 || b[b.Length - 1] == ' ')) return;
                b.Append(c);
            }
            bool lost = false;   // eine Folge fremder Buchstaben wird zu einem einzigen Fragezeichen
            foreach (char c in t)
            {
                if (Knows(c)) { Put(c); lost = false; continue; }
                if (char.IsWhiteSpace(c) || c == '\u200B') { Put(' '); continue; }
                if (char.IsSurrogate(c)) continue;
                if (alike.TryGetValue(c, out var s)) { foreach (char k in s) Put(k); lost = false; continue; }
                bool found = false;
                if (char.IsLetterOrDigit(c))
                {
                    try
                    {
                        foreach (char k in c.ToString().Normalize(NormalizationForm.FormKD))
                            if (Knows(k)) { Put(k); found = true; }
                    }
                    catch (ArgumentException) { }
                    if (!found && !lost) { Put('?'); lost = true; }
                    if (found) lost = false;
                }
                // alles andere (Emojis, Steuerzeichen, Zierzeichen) fällt weg
            }
            while (b.Length > 0 && b[b.Length - 1] == ' ') b.Length--;
            return b.ToString();
        }

        /// <summary>Auf Zeilen verteilen; Wörter, die allein nicht passen, werden hart getrennt.</summary>
        public static List<string> Wrap(string t, int max, int lines = int.MaxValue)
        {
            var o = new List<string>();
            string z = "";
            foreach (var word in t.Split(' '))
            {
                string w = word, n = z.Length > 0 ? z + " " + w : w;
                if (Width(n) > max && z.Length > 0) { o.Add(z); z = w; }
                else z = n;
                while (z.Length > 1 && Width(z) > max)
                {
                    int k = z.Length;
                    while (k > 1 && Width(z.Substring(0, k)) > max) k--;
                    // lieber hinter einem Trennzeichen brechen: „Services/Settings.cs“
                    for (int i = k - 1; i > k / 2; i--) if ("/\\-._".IndexOf(z[i]) >= 0) { k = i + 1; break; }
                    o.Add(z.Substring(0, k));
                    z = z.Substring(k);
                }
            }
            if (z.Length > 0) o.Add(z);
            if (o.Count > lines)
            {
                o.RemoveRange(lines, o.Count - lines);
                o[lines - 1] = Shorten(o[lines - 1], max);
            }
            return o;
        }

        /// <summary>So viele Zeichen wie passen, sonst mit … am Ende.</summary>
        public static string Fit(string t, int max)
        {
            return Width(t) <= max ? t : Shorten(t, max);
        }

        /// <summary>Auf jeden Fall mit genau einem … am Ende, weil danach noch etwas käme.</summary>
        static string Shorten(string t, int max)
        {
            string s = t.TrimEnd('…');
            while (s.Length > 1 && Width(s + "…") > max) s = s.Substring(0, s.Length - 1);
            return s.TrimEnd(' ', '-', ',', '.', ':', '–', '·', '/', '(') + "…";
        }
    }

    /// <summary>
    /// Pixelpuffer: nur ganze Pixel, keine Kantenglättung, kein Mischen. <see cref="Px"/> passt zu WPF <c>Bgra32</c>
    /// (0xAARRGGBB, Zeilenlänge = W · 4 Byte).
    /// </summary>
    public sealed class PixBuffer
    {
        public int W { get; private set; }
        public int H { get; private set; }
        public int[] Px { get; private set; } = Array.Empty<int>();
        /// <summary>Unter 1 wird nur ein Teil der Pixel gesetzt (Punktmuster statt Durchsichtigkeit).</summary>
        public double Dicht = 1;
        /// <summary>Verschiebt das Punktmuster, wenn der Puffer nur ein Ausschnitt eines größeren Bildes ist.</summary>
        internal int PhaseX, PhaseY;
        int cx0, cy0, cx1, cy1;

        static readonly double[] bayer = Bayer();
        static double[] Bayer()
        {
            int[] b = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            var d = new double[16];
            for (int i = 0; i < 16; i++) d[i] = (b[i] + .5) / 16;
            return d;
        }

        public PixBuffer(int w, int h) => Size(w, h);

        internal void Size(int w, int h)
        {
            W = Math.Max(1, w);
            H = Math.Max(1, h);
            if (Px.Length != W * H) Px = new int[W * H];
            NoClip();
        }

        public void Clear(int c = 0) => Array.Fill(Px, c);

        /// <summary>Nur noch in diesem Ausschnitt malen (rechte und untere Kante gehören nicht mehr dazu).</summary>
        public void Clip(int x0, int y0, int x1, int y1)
        {
            cx0 = Math.Max(0, x0); cy0 = Math.Max(0, y0);
            cx1 = Math.Min(W, x1); cy1 = Math.Min(H, y1);
        }
        public void NoClip() { cx0 = cy0 = 0; cx1 = W; cy1 = H; }
        internal (int X0, int Y0, int X1, int Y1) ClipBox { get => (cx0, cy0, cx1, cy1); set => (cx0, cy0, cx1, cy1) = value; }

        internal double Bay(int x, int y) => bayer[((x + PhaseX) & 3) + ((y + PhaseY) & 3) * 4];

        /// <summary>Zwischen zwei Farben: Punktmuster statt Mischfarbe.</summary>
        internal int Mix(int a, int b, double t, int x, int y) => Math.Max(0, Math.Min(1, t)) > Bay(x, y) ? b : a;

        public void Set(int x, int y, int c)
        {
            if (x < cx0 || y < cy0 || x >= cx1 || y >= cy1) return;
            if (Dicht < 1 && Bay(x, y) > Dicht) return;
            Px[y * W + x] = c;
        }

        public void Rect(int x, int y, int w, int h, int c)
        {
            int x0 = Math.Max(x, cx0), y0 = Math.Max(y, cy0), x1 = Math.Min(x + w, cx1), y1 = Math.Min(y + h, cy1);
            if (x0 >= x1) return;
            if (Dicht < 1) { for (int j = y0; j < y1; j++) for (int i = x0; i < x1; i++) Set(i, j, c); return; }
            for (int j = y0; j < y1; j++) Array.Fill(Px, c, j * W + x0, x1 - x0);
        }

        public void Frame(int x, int y, int w, int h, int c)
        {
            Rect(x, y, w, 1, c);
            Rect(x, y + h - 1, w, 1, c);
            Rect(x, y + 1, 1, h - 2, c);
            Rect(x + w - 1, y + 1, 1, h - 2, c);
        }

        /// <summary>Kasten mit abgeknabberten Ecken.</summary>
        public void Kasten(int x, int y, int w, int h, int rand, int innen)
        {
            Rect(x + 1, y + 1, w - 2, h - 2, innen);
            Rect(x + 1, y, w - 2, 1, rand);
            Rect(x + 1, y + h - 1, w - 2, 1, rand);
            Rect(x, y + 1, 1, h - 2, rand);
            Rect(x + w - 1, y + 1, 1, h - 2, rand);
            Set(x + 1, y + 1, rand);
            Set(x + w - 2, y + 1, rand);
            Set(x + 1, y + h - 2, rand);
            Set(x + w - 2, y + h - 2, rand);
        }

        /// <summary>Bild aus PixelDaten.cs in seinen festen Farben zeichnen.</summary>
        public void Sprite(string name, int x, int y) => Sprite(PixSprite.Of(name), x, y, PixSprite.Fixed);

        /// <summary>colors = Farbe je Buchstabe, flip = gespiegelt, s = ganze Vergrößerung, fromRow = Zeilen darüber weglassen.</summary>
        internal void Sprite(PixSprite p, int x, int y, int[] colors, bool flip = false, int s = 1, int fromRow = 0)
        {
            var xs = p.X; var ys = p.Y; var ks = p.Key;
            for (int i = 0; i < xs.Length; i++)
            {
                int c = colors[ks[i]];
                if (c == 0 || ys[i] < fromRow) continue;
                int px = x + (flip ? p.W - 1 - xs[i] : xs[i]) * s, py = y + ys[i] * s;
                if (s == 1) Set(px, py, c); else Rect(px, py, s, s, c);
            }
        }

        /// <summary>Text zeichnen; count = nur die ersten Zeichen (zum Tippen).</summary>
        public void Text(string t, int x, int y, int c, int count = int.MaxValue)
        {
            for (int k = 0; k < t.Length && k < count; k++)
            {
                var g = PixFont.Of(t[k]);
                for (int i = 0; i < g.X.Length; i++) Set(x + g.X[i], y + g.Y[i], c);
                x += g.W + 1;
            }
        }

        /// <summary>Text mit einem Pixel Schatten nach rechts unten.</summary>
        public void Text(string t, int x, int y, int c, int count, int shadow)
        {
            Text(t, x + 1, y + 1, shadow, count);
            Text(t, x, y, c, count);
        }

        /// <summary>Ausschnitt eine Palettenstufe dunkler machen.</summary>
        public void Dunkel(int x, int y, int w, int h)
        {
            int x0 = Math.Max(x, cx0), y0 = Math.Max(y, cy0), x1 = Math.Min(x + w, cx1), y1 = Math.Min(y + h, cy1);
            for (int j = y0; j < y1; j++)
            {
                int from = 0, to = 0;   // lange Strecken haben dieselbe Farbe
                for (int i = j * W + x0, e = j * W + x1; i < e; i++)
                {
                    int c = Px[i];
                    if (c != from || i == j * W + x0) { from = c; to = PixInk.Dark(c); }
                    Px[i] = to;
                }
            }
        }

        /// <summary>Fertiges Bild deckend hineinkopieren.</summary>
        internal void Blit(PixBuffer b, int x, int y)
        {
            int x0 = Math.Max(x, cx0), y0 = Math.Max(y, cy0), x1 = Math.Min(x + b.W, cx1), y1 = Math.Min(y + b.H, cy1);
            if (x0 >= x1) return;
            for (int j = y0; j < y1; j++) Array.Copy(b.Px, (j - y) * b.W + x0 - x, Px, j * W + x0, x1 - x0);
        }
    }

    /// <summary>
    /// Aussehen einer Figur. Wird aus der Kennung abgeleitet und gemerkt, damit derselbe Chat im Büro am Rand, auf der Seite in der Island
    /// und in den Kästen gleich aussieht.
    /// </summary>
    internal sealed class PixLook
    {
        public int Look;
        public string Shirt, Tie;
        /// <summary>Letzter bekannter Stand aus einem Büro: Name (bereinigt), hat ein eigenes Team, wartet mit einer Frage hinter jemand anderem.</summary>
        public string Name;
        public bool Boss, Behind;
        /// <summary>Festschmuck aus dem Büro (siehe <see cref="PixFest"/>), damit Karten und Köpfe dieselbe Mütze zeigen.</summary>
        public int Fest;
        long used;
        int[] map, bossMap, darkMap, darkBossMap;

        public string Haut => PixelData.Aussehen[Look].Haut;
        public bool DarkSkin => Haut == "holz";
        PixSprite hair;
        public PixSprite Hair => hair ?? (hair = PixSprite.Of(PixelData.Aussehen[Look].Frisur));

        /// <summary>Farbtabelle für Kopf und Körper (boss = Anzug mit Krawatte, dark = eine Palettenstufe dunkler).</summary>
        public int[] Colors(bool boss, bool dark = false)
        {
            if (map == null)
            {
                map = Build(false); bossMap = Build(true);
                darkMap = Darken(map); darkBossMap = Darken(bossMap);
            }
            return dark ? (boss ? darkBossMap : darkMap) : boss ? bossMap : map;
        }

        int[] Build(bool boss)
        {
            var l = PixelData.Aussehen[Look];
            return PixSprite.Colors(('s', l.Haut, 0), ('S', l.Haut, -1), ('h', l.Haar, 0), ('H', l.Haar, 1), ('t', Shirt, 0), ('T', Shirt, -1), ('l', Shirt, 1),
                ('p', boss ? "nacht" : "schiefer", 0), ('P', boss ? "tinte" : "nacht", 0), ('k', Tie ?? "rot", 0), ('g', l.Brille ?? "tinte", 0));
        }

        internal static int[] Darken(int[] m)
        {
            var d = new int[m.Length];
            for (int i = 0; i < m.Length; i++) d[i] = m[i] == 0 ? 0 : PixInk.Dark(m[i]);
            return d;
        }

        // ---- gemerkte Figuren ----
        static readonly string[] shirts = { "blau", "violett", "gruen", "gelb", "rot", "himmel", "orange", "wein", "tuerkis", "schiefer" };
        static readonly Dictionary<string, PixLook> known = new Dictionary<string, PixLook>();
        static long clock;

        static uint Hash(string id)
        {
            uint h = 2166136261;
            foreach (char c in id) h = unchecked((h ^ c) * 16777619);
            return unchecked((h ^ h >> 15) * 2246822519);
        }

        /// <summary>Aussehen zu einer Kennung. near = wer im selben Raum sitzt, all = alle im Haus: Ein Gesicht wiederholt sich erst, wenn alle vergeben sind, und dann nicht im selben Raum.</summary>
        public static PixLook Of(string id, List<PixLook> near = null, List<PixLook> all = null)
        {
            id = id ?? "";
            lock (known)
            {
                if (!known.TryGetValue(id, out var l))
                {
                    if (known.Count > 400) Forget();
                    uint h = Hash(id);
                    int n = PixelData.Aussehen.Length, look = (int)(h % (uint)n), shirt = (int)(h / 97 % (uint)shirts.Length);
                    if (near != null)
                    {
                        var taken = all ?? near;
                        int first = look;
                        for (int i = 0; i < n && taken.Exists(p => p.Look == look); i++) look = (look + 1) % n;
                        if (taken.Exists(p => p.Look == look))
                        {
                            look = first;
                            for (int i = 0; i < n && near.Exists(p => p.Look == look); i++) look = (look + 1) % n;
                        }
                        for (int i = 0; i < shirts.Length && near.Exists(p => p.Shirt == shirts[shirt]); i++) shirt = (shirt + 3) % shirts.Length;
                    }
                    known[id] = l = new PixLook { Look = look, Shirt = shirts[shirt] };
                }
                l.used = ++clock;
                return l;
            }
        }

        public void Touch() { lock (known) used = ++clock; }

        public void SetTie(string tie)
        {
            if (tie == Shirt) tie = tie == "gelb" ? "rot" : "gelb";
            if (Tie == tie) return;
            Tie = tie;
            map = null;
        }

        /// <summary>Aussehen von Hand festlegen (Vergleich mit der Vorlage).</summary>
        public static void Fix(string id, int look, string shirt, string tie)
        {
            lock (known) known[id] = new PixLook { Look = look, Shirt = shirt, Tie = tie, used = ++clock };
        }

        static void Forget()
        {
            var ages = new List<long>();
            foreach (var p in known.Values) ages.Add(p.used);
            ages.Sort();
            long old = ages[ages.Count / 2];
            var gone = new List<string>();
            foreach (var p in known) if (p.Value.used <= old) gone.Add(p.Key);
            foreach (var id in gone) known.Remove(id);
        }
    }

    /// <summary>
    /// Festschmuck am Kopf: Nikolausmütze, Partyhut, Hexenhut, Schal. Passt auf jede Frisur, weil die Haare unter der Krempe weggelassen werden.
    /// Räume und Fenster schmückt <see cref="PixelOffice"/> selbst.
    /// </summary>
    internal static class PixFest
    {
        public const int None = 0, Winter = 1, Xmas = 2, Nye = 3, Halloween = 4;

        /// <summary>Schlüssel aus dem Festkalender → Schmuck. Was hier nicht steht, bleibt ungeschmückt.</summary>
        public static int Of(string key) => key == "winter" ? Winter : key == "xmas" ? Xmas : key == "nye" ? Nye : key == "halloween" ? Halloween : None;

        /// <summary>Trägt etwas auf dem Kopf (dann ist die Figur drei Zeilen höher).</summary>
        public static bool Hat(int fest) => fest >= Xmas;
        /// <summary>Ab welcher Kopfzeile die Haare noch zu sehen sind. Der Partyhut sitzt nur oben auf, darunter bleibt die Frisur ganz.</summary>
        public static int HairFrom(int fest) => fest == Xmas || fest == Halloween ? 2 : -9;

        static readonly PixSprite nikolaus = PixSprite.Of("nikolaus"), partyhut = PixSprite.Of("partyhut"), hexenhut = PixSprite.Of("hexenhut"), schal = PixSprite.Of("schal");
        static readonly string[,] hatInk = { { "gelb", "violett" }, { "rosa", "blau" }, { "himmel", "rot" }, { "gruen", "gelb" } };
        static readonly string[,] scarfInk = { { "rot", "weiss" }, { "himmel", "blau" }, { "gelb", "orange" }, { "gruen", "blatt" } };
        static readonly int[][] hats = Inks(hatInk, false), hatsDark = Inks(hatInk, true), scarfs = Inks(scarfInk, false), scarfsDark = Inks(scarfInk, true);
        static readonly int[] fix = PixSprite.Fixed, fixDark = PixLook.Darken(PixSprite.Fixed);

        static int[][] Inks(string[,] names, bool dark)
        {
            var o = new int[names.GetLength(0)][];
            for (int i = 0; i < o.Length; i++)
            {
                o[i] = PixSprite.Colors(('t', names[i, 0], 0), ('T', names[i, 1], 0));
                if (dark) o[i] = PixLook.Darken(o[i]);
            }
            return o;
        }

        /// <summary>Kopfbedeckung auf den Kopf, dessen Bild bei x/y beginnt (s = Vergrößerung).</summary>
        public static void DrawHat(PixBuffer p, int fest, PixLook look, int x, int y, int s, bool dark)
        {
            if (fest == Xmas) p.Sprite(nikolaus, x - s, y - 3 * s, dark ? fixDark : fix, false, s);
            else if (fest == Nye) p.Sprite(partyhut, x - s, y - 3 * s, (dark ? hatsDark : hats)[look.Look % hats.Length], false, s);
            else if (fest == Halloween) p.Sprite(hexenhut, x - s, y - 3 * s, dark ? fixDark : fix, false, s);
        }

        /// <summary>Schal um den Hals, nie in der Farbe des Hemds. Nach dem Kopf malen: Er liegt über Kinn und langen Haaren.</summary>
        public static void DrawScarf(PixBuffer p, PixLook look, int x, int y, int s, bool dark)
        {
            int k = look.Look % scarfs.Length;
            if (scarfInk[k, 0] == look.Shirt) k = (k + 1) % scarfs.Length;
            p.Sprite(schal, x - s, y + 11 * s, (dark ? scarfsDark : scarfs)[k], false, s);
        }
    }

    /// <summary>Namen, Fragen und Zeiten so kürzen, wie sie ins Büro passen.</summary>
    internal static class PixText
    {
        static bool Empty(string s) => s.Trim('?', ' ', '-', '.', '_', '…').Length == 0;

        /// <summary>Anzeigename: Titel, sonst Ordner, sonst „Chat“ bzw. „Subagent“.</summary>
        public static string Name(OfficePerson p)
        {
            string s = PixFont.Clean(p.Name);
            if (Empty(s)) s = PixFont.Clean(p.Project);
            return Empty(s) ? (p.IsWorker ? "Subagent" : "Chat") : s;
        }

        public static string Ask(string t)
        {
            string s = PixFont.Clean(t);
            if (s.Length > 200) s = s.Substring(0, 199).TrimEnd() + "…";
            return s.Length == 0 ? "Darf ich weitermachen?" : s;
        }

        static readonly HashSet<string> filler = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "der", "die", "das", "den", "dem", "ein", "eine", "einen", "the", "a", "an", "bitte", "zu", "zum", "zur", "im", "in", "am",
            "und", "and", "for", "für", "von", "mit", "of", "to"
        };
        static readonly char[] cuts = { ' ', '-' }, ends = { ' ', '-', ':', ',', ';', '.', '–', '·', '/', '(', '&', '+' };

        /// <summary>
        /// Name fürs Tischschild: ganz, sonst so viele ganze Wörter wie passen (Füllwörter am Anfang zählen nicht), sonst mit … gekürzt.
        /// skip = so viele Wörter am Anfang weglassen.
        /// </summary>
        public static string Short(string name, int max, int skip = 0)
        {
            if (skip == 0 && PixFont.Width(name) <= max) return name;
            int End(int at) { int e = name.IndexOfAny(cuts, at); return e < 0 ? name.Length : e; }
            int from = 0;
            while (End(from) + 1 < name.Length)
            {
                string word = name.Substring(from, End(from) - from);
                if (word.Trim(ends).Length > 0 && !filler.Contains(word) && skip-- <= 0) break;
                from = End(from) + 1;
            }
            string best = null;
            for (int e = End(from); ; e = End(e + 1))
            {
                string s = name.Substring(from, e - from).TrimEnd(ends);
                if (s.Length > 0 && PixFont.Width(s) <= max) best = s;
                if (e + 1 >= name.Length) break;
            }
            return best ?? PixFont.Fit(name.Substring(from), max);
        }

        /// <summary>„seit 6 Min“, ab einer Stunde gröber.</summary>
        public static string Since(TimeSpan d)
        {
            if (d.TotalMinutes < 1) return "gerade eben";
            if (d.TotalHours < 1) return "seit " + (int)d.TotalMinutes + " Min";
            if (d.TotalDays < 1) return "seit " + (int)d.TotalHours + " Std" + (d.TotalHours < 10 && d.Minutes > 0 ? " " + d.Minutes + " Min" : "");
            return "seit " + (int)d.TotalDays + (d.TotalDays < 2 ? " Tag" : " Tagen");
        }

        /// <summary>„6 Min gearbeitet“.</summary>
        public static string Worked(TimeSpan d) =>
            d.TotalMinutes < 1 ? "Kurz gearbeitet" : d.TotalHours < 1 ? (int)d.TotalMinutes + " Min gearbeitet" : (int)Math.Min(99, d.TotalHours) + " Std gearbeitet";
    }

    /// <summary>
    /// Das Büro: Wer sitzt wo, wer läuft wohin (<see cref="Step"/>) und wie sieht das aus (<see cref="Draw"/>).
    /// <para>Der wahre Stand kommt über <see cref="SetPeople"/>. Jede Figur hat genau ein Ziel (Tisch, vorne fragen, anstehen, präsentieren,
    /// nach Hause). Ändert es sich, wird der Weg von der Stelle aus neu geplant, an der die Figur gerade ist – so bleibt niemand hängen,
    /// auch mitten im Aufzug nicht.</para>
    /// <para>Alle Maße in Kunst-Pixeln. Nur von einem Thread aus benutzen.</para>
    /// </summary>
    public sealed class PixelOffice
    {
        const int Fps = 12;                                   // Bilder pro Sekunde wie bei alten Spielen
        const double Walk = 36, LiftSpeed = 88;                    // Kunst-Pixel pro Sekunde
        const int Shaft = 20, Wide = 146, RoomH = 50, YouH = 54, FlatH = 52, YouW = 107, Rim = 3, Gap = 2;   // Rim: nebeneinander bleibt rechts etwas Wand frei, dort endet die Insel
        const double BackDelay = 20, TidyDelay = 20;          // Sekunden, bis ein Chat ohne Helfer sein Büro räumt bzw. leere Tische verschwinden

        enum Goal { Desk, Ask, Queue, Stage, Home }
        enum Do { Go, Lift, Wait, StandUp, Sit, Arrive, ShowAsk, Paper, PaperGone, Join, Point, Leave }
        enum Spot { DeskBack, DeskFloor, Seat, Front, Boss, Stage, Door, Exit }

        /// <summary>Ein Stück Weg.</summary>
        sealed class Leg
        {
            public Do Kind;
            public Spot Where;
            public Room Room;
            public Desk Desk;
            public double Wait;
            public int St;            // Aufzug: 0 hingehen, 1 warten, 2 Kabine kommt, 3 einsteigen, 4 fahren, 5 aussteigen
            public bool Gone, There;  // Aufzug: fährt nach Hause · Kabine ist angekommen
            public long Ticket;       // Aufzug: wer zuerst da war, fährt zuerst
        }

        sealed class Fig
        {
            public OfficePerson P;
            public string Id, RawName, Name, RawAsk, Ask;
            public OfficeState State;
            public bool Worker;
            public string BossId;
            public PixLook Look;
            public Goal Goal;
            public Desk Desk;                  // eigener Tisch
            public Room At;                    // in welchem Raum die Figur gerade ist
            public Desk Behind;                // sitzt an diesem Tisch oder steht dahinter
            public readonly List<Leg> Path = new List<Leg>();
            public double X, Y, Ph, Say, Gz, Fade = 1, Nod;
            public int Dir, Big = 1, Grow = 1;
            public bool Sit, Moving, InCab, Outside, Talk, Pointing, Paper, Delivered, Leaving;
            public bool Seen;                  // „Danke“ gesagt: dieses Ergebnis steht nicht noch einmal an …
            public long SeenTask;              // … Kennzeichen der Aufgabe
            public double AloneFor;            // Boss ohne Helfer: seit wann
            public int Workers, Stamp;
            // Sprechblase
            public List<string> Lines;
            public int LinesMax = -1, LinesPer;
            public string Heading;

            /// <summary>Sitzt oder geht zum Tisch und hat nichts zu tun.</summary>
            public bool Rests => Goal == Goal.Desk && State != OfficeState.Working;
            public bool Works => Goal == Goal.Desk && State == OfficeState.Working;
        }

        sealed class Desk
        {
            public Room Room;
            public Fig Owner;
            public double Rel;                 // Lage im Raum
            public bool Boss;
            public string Label = "";
            public int LabelW, Papers;
            public int X => Room.X + (int)Math.Floor(Rel + .5);
        }

        sealed class Room
        {
            public Group Group;                // null = dein Büro
            public bool Main;                  // Teamraum mit BOSS-Tisch
            public int X, Y, W, H;
            public double Open = 1, WNow;      // 0…1 beim Auf- und Zubauen · Breite beim Umbauen
            public int WWant;
            public bool Closing, Dirty = true;
            public int Edge;                   // rechte Wand
            public int From, To;               // sichtbarer Streifen (samt Fuge) entlang der Baurichtung
            public int Unit;                   // Stockwerk bzw. Seite, von deinem Büro aus gezählt
            public readonly List<Desk> Desks = new List<Desk>();
            public string Sign = "";
            public int SignW;
            public double EmptyFor, SpareFor, MergeFor;
            public readonly List<Fig> Askers = new List<Fig>();
            public Fig Speaker;
            public PixBuffer Back;
            public readonly List<byte> Wire = new List<byte>();   // Höhe der Girlande je Spalte (leer = keine)
            public int Deep;                   // so viel Boden liegt noch vor dem Laufweg
            public int By => Y + H - Deep - 10;       // Tischkante unten
            public int Sy => By - 9;           // Sitzreihe
            public int Fy => Y + H - Deep - 2;        // Laufweg
            public bool You => Group == null;

            public bool Warn { get { foreach (var a in Askers) if (a.Talk) return true; return false; } }
        }

        sealed class Group
        {
            public string Key = "";
            public bool Hall;                  // Großraum
            public int Style;
            public string Tint = "himmel", Name = "Großraum";
            public readonly List<Room> Floors = new List<Room>();
        }

        sealed class Cab
        {
            public double Y, Door;             // Boden der Kabine · Tür 0 zu, 1 auf
            public Fig User;
            public bool Open;
            public Room Dock;                  // steht an diesem Stockwerk (null = fährt)
        }

        // ---------------- Schnittstelle ----------------
        /// <summary>Das aktuelle Bild. Immer dasselbe Objekt; nach <see cref="SizeChanged"/> hat es eine andere Größe.</summary>
        public PixBuffer Picture { get; } = new PixBuffer(1, 1);
        /// <summary>Das Bild hat eine andere Größe (Räume kamen dazu oder fielen weg). Kommt aus SetPeople, Step oder MaxLength, nie aus Draw.</summary>
        public event Action SizeChanged;
        /// <summary>Uhrzeit für Himmel und Wanduhr.</summary>
        public Func<DateTime> Clock = () => DateTime.Now;
        /// <summary>Figur unter der Maus. Solange jemand gezeigt wird, fährt die Kamera nicht von selbst weg.</summary>
        public string HoverId;
        /// <summary>Wer gerade präsentiert (oder auf dem Weg dorthin ist), sonst null.</summary>
        public string Presenting => presenting?.Id;
        /// <summary>Sekunden, seit die Tafel steht; -1, solange niemand davorsteht.</summary>
        public double BoardTime => board;

        /// <summary>Nur waagerecht: so viele Reihen Boden liegen vor dem Laufweg. Die Seite in der Insel zeigt davon so viel, wie sie hoch ist.</summary>
        public int Depth { get => you.Deep; init => you.Deep = value; }
        /// <summary>So viele dieser Reihen sind gerade zu sehen (für den gelben Rahmen um einen Raum).</summary>
        public int Front;
        int Flat => FlatH + you.Deep;

        /// <summary>So breit (Kunst-Pixel) müsste das Bild sein, damit waagerecht alle Räume nebeneinander passen.</summary>
        public int FullLength
        {
            get
            {
                int w = YouW;
                foreach (var r in rooms) if (r != you) w += Natural(r) + Gap;
                return w;
            }
        }

        /// <summary>Höchste Höhe (senkrecht) bzw. Breite (waagerecht), die auf den Bildschirm passt. 0 = egal. Dein Büro und ein Raum sind immer zu sehen.</summary>
        public int MaxLength
        {
            get => maxLength;
            set
            {
                if (maxLength == value) return;
                maxLength = value;
                Arrange(0, true);
                Tell();
            }
        }

        /// <summary>Animationen aus: Figuren springen ohne Laufweg an ihren Platz, nichts blinkt oder tippt.</summary>
        public bool Calm
        {
            get => calm;
            set
            {
                if (calm == value) return;
                calm = value;
                dirty = true;
                if (value) { Settle(); }
            }
        }

        /// <summary>
        /// Festschmuck: „winter“, „xmas“, „nye“ oder „halloween“ (Schlüssel aus dem Festkalender). null oder etwas anderes = kein Schmuck.
        /// Feuerwerk gibt es bei „nye“ erst nach Mitternacht (<see cref="Clock"/>). Der Schmuck zählt nicht zu <see cref="Busy"/>, ihm reichen vier Bilder pro Sekunde.
        /// Mützen ragen bis zu drei Pixel über die Höhe hinaus, die <see cref="Head"/> angibt.
        /// </summary>
        public string Feast
        {
            get => feast;
            set
            {
                if (feast == value) return;
                feast = value;
                party = PixFest.Of(value);
                foreach (var r in rooms) r.Dirty = true;
                foreach (var a in figs) if (a.Look != null) a.Look.Fest = party;
                dirty = true;
            }
        }
        string feast;
        int party;

        /// <summary>Es bewegt sich etwas, das zwölf Bilder pro Sekunde braucht. Sonst reichen vier.</summary>
        public bool Busy
        {
            get
            {
                if (calm) return false;
                if (presenting != null || puff >= 0 || !settled || lift.User != null || lift.Door > 0 || lift.Dock == null || camOff != 0) return true;
                foreach (var a in figs) if (a.Path.Count > 0 || a.Moving || a.Talk || a.Gz > 0 || a.Fade < 1 || a.Nod > 0) return true;
                return false;
            }
        }

        // ---------------- Zustand ----------------
        readonly bool vertical;
        readonly List<Fig> figs = new List<Fig>();
        readonly Dictionary<string, Fig> byId = new Dictionary<string, Fig>();
        readonly List<Group> groups = new List<Group>();      // Großraum (falls es ihn gibt) zuerst
        readonly Dictionary<string, int> styles = new Dictionary<string, int>();
        readonly List<Room> rooms = new List<Room>();         // von oben nach unten bzw. links nach rechts, zuletzt dein Büro
        readonly Room you = new Room { Sign = "Dein Büro" };
        readonly Cab lift = new Cab();
        readonly List<Fig> queue = new List<Fig>();
        Fig presenting;
        double t, board = -1, puff = -1, tidyIn = 1;
        int tick = -1, stamp, maxLength;
        long tickets;
        bool calm, first = true, dirty = true, loose, settled = true, sized, blank = true;
        int world = 1;                                        // Länge des ganzen Gebäudes
        // Kamera: so viele Stockwerke (Seiten) sind unten (rechts) verborgen, dazu der Rest einer laufenden Fahrt
        int below, units, shown = 1;
        double camOff, handUntil, rolledAt = -9;
        int rollDir;
        bool rolling;

        /// <param name="vertical">true = Räume übereinander mit Aufzug, false = nebeneinander mit Türen.</param>
        public PixelOffice(bool vertical)
        {
            this.vertical = vertical;
            you.SignW = PixFont.Width(you.Sign);
            rooms.Add(you);
            Arrange(0, true);
            lift.Dock = you;
            lift.Y = you.Y + you.H;
            sized = false;
        }

        void Tell()
        {
            if (!sized) return;
            sized = false;
            SizeChanged?.Invoke();
        }

        // ---------------- Abgleich mit dem echten Stand ----------------
        /// <summary>
        /// Den echten Stand übernehmen. Billig und beliebig oft aufrufbar; die Objekte dürfen neu sein oder sich verändert haben.
        /// Beim ersten Aufruf mit Leuten sitzen alle schon an ihrem Platz bzw. stehen in der Schlange.
        /// </summary>
        public void SetPeople(IReadOnlyList<OfficePerson> people)
        {
            stamp++;
            int n = people?.Count ?? 0;
            bool start = first && n > 0;
            for (int i = 0; i < n; i++)
            {
                var p = people[i];
                if (p == null || string.IsNullOrEmpty(p.Id)) continue;
                if (!byId.TryGetValue(p.Id, out var a))
                {
                    a = new Fig { Id = p.Id, Outside = true, Fade = 0, At = you, State = p.State, Worker = p.IsWorker, BossId = p.BossId };
                    byId[p.Id] = a;
                    figs.Add(a);
                }
                if (a.Stamp == stamp) continue;   // doppelt in der Liste
                a.Stamp = stamp;
                a.P = p;
                a.Workers = 0;
            }
            foreach (var a in figs)
                if (a.Stamp == stamp && a.P.IsWorker && Boss(a.P.BossId) is Fig b) b.Workers++;

            // Chats zuerst: Subagents brauchen das Büro ihres Bosses
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < figs.Count; i++)
                    if (figs[i].Stamp == stamp && figs[i].P.IsWorker == (pass == 1)) Sync(figs[i], start);
            for (int i = figs.Count - 1; i >= 0; i--)
                if (figs[i].Stamp != stamp && figs[i].Goal != Goal.Home) Aim(figs[i], Goal.Home);

            if (start)
            {
                first = false;
                Settle();
                // Wer zuerst fertig war, steht vorne
                queue.Sort((a, b) => (a.P.Since + a.P.Took).CompareTo(b.P.Since + b.P.Took));
                Stand();
            }
            else if (calm) { if (loose || !settled) Settle(); }
            else Arrange(0, false);
            Tell();
        }

        /// <summary>Der Chat zu einer Kennung, wenn er gerade in der Liste steht.</summary>
        Fig Boss(string id) => id != null && byId.TryGetValue(id, out var b) && b.Stamp == stamp && !b.P.IsWorker ? b : null;

        void Sync(Fig a, bool start)
        {
            var p = a.P;
            bool fresh = a.Look == null;
            if (fresh || a.RawName != p.Name)
            {
                a.RawName = p.Name;
                a.Name = PixText.Name(p);
                a.LinesMax = -1;
                if (a.Desk != null) Relabel(a.Desk.Room);
            }
            if (a.Worker != p.IsWorker || a.BossId != p.BossId)
            {
                a.Worker = p.IsWorker;
                a.BossId = p.BossId;
            }

            // ---- welcher Raum? ----
            Group g;
            if (a.Worker) g = Boss(a.BossId) is Fig boss ? Team(boss) : Hall();
            else
            {
                bool team = a.Workers > 0 || p.Helpers > 0;
                if (team) a.AloneFor = 0;
                // Neue Aufgabe ohne Helfer: erst nach einer Weile zurück in den Großraum, sonst zöge der Chat bei jedem Subagent um
                bool keep = !team && !start && a.Desk != null && a.Desk.Boss && (a.AloneFor < BackDelay || HasWorkers(a.Desk.Room.Group));
                g = team || keep ? Team(a) : Hall();
            }
            if (fresh)
            {
                List<PixLook> near = new List<PixLook>(), all = new List<PixLook>();
                foreach (var b in figs)
                {
                    if (b.Desk == null) continue;
                    all.Add(b.Look);
                    if (b.Desk.Room.Group == g) near.Add(b.Look);
                }
                a.Look = PixLook.Of(a.Id, near, all);
                a.Ph = a.Look.Look * 1.7;
            }
            else a.Look.Touch();
            bool move = a.Desk == null || a.Desk.Room.Group != g || a.Desk.Boss == a.Worker && !g.Hall;
            if (move) Assign(a, FindDesk(a, g));
            if (!a.Worker)
            {
                a.Look.Boss = a.Desk.Boss;
                if (a.Desk.Boss)
                {
                    a.Look.SetTie(g.Tint);
                    if (g.Name != a.Name)
                    {
                        g.Name = a.Name;
                        foreach (var r in g.Floors) Rename(r);
                    }
                }
            }
            a.Look.Name = a.Name;
            a.Look.Fest = party;

            // ---- was tut die Figur? ----
            var was = a.State;
            a.State = p.State;
            if (was != a.State) dirty = true;
            long task = p.Since.Ticks / TimeSpan.TicksPerSecond;
            bool done = p.State == OfficeState.Queued || p.State == OfficeState.Resting;
            if (a.Seen && (p.State != OfficeState.Queued || Math.Abs(task - a.SeenTask) > 2)) a.Seen = false;
            if (a.Desk.Boss && !done && (was == OfficeState.Queued || was == OfficeState.Resting)) a.Desk.Papers = 0;   // neue Aufgabe, neuer Stapel
            if (presenting == a && !done) EndShow();
            if (p.State == OfficeState.Asking && (a.Ask == null || a.RawAsk != p.Ask))
            {
                a.RawAsk = p.Ask;
                a.Ask = PixText.Ask(p.Ask);
                a.LinesMax = -1;
                dirty = true;
                if (a.Talk)
                {
                    // andere Frage: neu tippen; wer gerade hinten wartet, ist jetzt dran
                    if (a.Desk.Room.Speaker != a) Speak(a.Desk.Room, a);
                    a.Say = Math.Min(a.Say, .55);
                }
            }
            var goal = p.State == OfficeState.Asking ? Goal.Ask
                : presenting == a ? Goal.Stage
                : p.State == OfficeState.Queued && !a.Worker && !a.Seen ? Goal.Queue
                : Goal.Desk;
            if (fresh || move || goal != a.Goal) Aim(a, goal);
        }

        static bool HasWorkers(Group g)
        {
            foreach (var r in g.Floors) foreach (var d in r.Desks) if (!d.Boss && d.Owner != null) return true;
            return false;
        }

        // ---------------- Räume und Tische ----------------
        Group Hall()
        {
            if (groups.Count > 0 && groups[0].Hall) return groups[0];
            var g = new Group { Hall = true };
            groups.Insert(0, g);
            return g;
        }

        Group Team(Fig boss)
        {
            foreach (var g in groups) if (!g.Hall && g.Key == boss.Id) return g;
            // Muster reihum, für denselben Chat immer dasselbe
            if (!styles.TryGetValue(boss.Id, out int style))
            {
                var used = new int[tints.Length];
                foreach (var g in groups) if (!g.Hall) used[g.Style]++;
                for (int i = 1; i < used.Length; i++) if (used[i] < used[style]) style = i;
                if (styles.Count > 200) styles.Clear();
                styles[boss.Id] = style;
            }
            var n = new Group { Key = boss.Id, Style = style, Tint = tints[style], Name = boss.Name };
            groups.Add(n);
            return n;
        }

        /// <summary>Muster und Farbe eines Teamraums von Hand festlegen (Vergleich mit der Vorlage).</summary>
        internal void FixStyle(string bossId, int style) => styles[bossId] = style;

        static readonly string[] tints = { "orange", "gruen", "himmel", "violett", "rosa", "tuerkis" };

        // So viele Tische stehen höchstens in einem Raum
        int RowCap => vertical ? 4 : maxLength <= 0 ? 8 : Math.Max(3, Math.Min(8, (maxLength - YouW - Gap) / 31));
        int TeamCap => vertical ? 4 : maxLength <= 0 ? 8 : Math.Max(3, Math.Min(8, 1 + (maxLength - YouW - Gap - 42) / 27));
        const int MinDesks = 3;   // Großraum: drei Tische, Team: Boss und zwei

        /// <summary>Freien Tisch suchen, sonst einen dazustellen, sonst ein neues Stockwerk (waagerecht: einen neuen Raum) bauen.</summary>
        Desk FindDesk(Fig a, Group g, Room not = null)
        {
            if (g.Floors.Count == 0) Build(g);
            if (!a.Worker && !g.Hall) { Reopen(g.Floors[0]); return g.Floors[0].Desks[0]; }
            foreach (var r in g.Floors)
                if (r != not) foreach (var d in r.Desks) if (d.Owner == null && !d.Boss) { Reopen(r); return d; }
            foreach (var r in g.Floors)   // wer schon auf dem Heimweg ist, braucht seinen Tisch nicht mehr
                if (r != not) foreach (var d in r.Desks) if (!d.Boss && d.Owner.Goal == Goal.Home && d.Owner.Behind != d) return d;
            foreach (var r in g.Floors)
                if (r != not && r.Desks.Count < (r.Main ? TeamCap : RowCap))
                {
                    var d = new Desk { Room = r, Rel = r.W - 6 };
                    r.Desks.Add(d);
                    Refit(r);
                    Reopen(r);
                    return d;
                }
            if (not != null) return null;
            var n = Build(g);
            return n.Desks[n.Main ? 1 : 0];
        }

        static void Reopen(Room r) { r.Closing = false; r.EmptyFor = r.MergeFor = 0; }

        Room Build(Group g)
        {
            var r = new Room { Group = g, Main = !g.Hall && g.Floors.Count == 0, Open = 0, H = vertical ? RoomH : Flat, Deep = you.Deep };
            for (int i = 0; i < MinDesks; i++) r.Desks.Add(new Desk { Room = r, Boss = r.Main && i == 0 });
            r.W = vertical ? Wide - Shaft - 1 : Natural(r);
            r.WNow = r.WWant = r.W;
            for (int i = 0; i < r.Desks.Count; i++) r.Desks[i].Rel = SeatAt(r, i);
            g.Floors.Add(r);
            Rename(r);
            // Großraum nach oben, neue Teams direkt über dein Büro, weitere Stockwerke unter das vorige
            int at = rooms.Count - 1;
            if (g.Hall) at = g.Floors.Count - 1;
            else if (!r.Main) at = rooms.IndexOf(g.Floors[g.Floors.Count - 2]) + 1;
            rooms.Insert(at, r);
            if (vertical && rooms.Count - 2 - at < below) below++;   // wer weiter oben schaut, sieht dieselben Räume weiter
            Refit(r);
            return r;
        }

        void Rename(Room r)
        {
            int no = r.Group.Floors.IndexOf(r) + 1;
            string s = r.Group.Hall && no > 1 ? r.Group.Name + " " + no : r.Group.Name;
            s = PixFont.Fit(s, vertical ? 88 : 75);
            if (s == r.Sign) return;
            r.Sign = s;
            r.SignW = PixFont.Width(s);
            r.Dirty = dirty = true;
        }

        /// <summary>Im Raum stehen andere Tische: neu anordnen.</summary>
        void Refit(Room r)
        {
            settled = false;
            r.Dirty = dirty = loose = true;
            Relabel(r);
        }

        static int SeatAt(Room r, int i)
        {
            int n = r.Desks.Count;
            return Round(!r.Main ? r.W * (i + .5) / n : i == 0 ? 20 : 40 + (r.W - 45) * (i - .5) / (n - 1));
        }

        static int Natural(Room r) => r.Main ? 42 + (r.Desks.Count - 1) * 27 : 92 + (r.Desks.Count - 3) * 31;
        /// <summary>So eng dürfen die Tische zusammenrücken, damit noch ein Raum daneben passt.</summary>
        static int Narrow(Room r) => r.Main ? 42 + (r.Desks.Count - 1) * 25 : 84 + (r.Desks.Count - 3) * 28;

        /// <summary>Die Figur gehört jetzt an diesen Tisch.</summary>
        void Assign(Fig a, Desk d)
        {
            if (a.Desk == d) return;
            if (a.Desk != null)
            {
                Unask(a);
                if (a.Desk.Owner == a) { a.Desk.Owner = null; a.Desk.Papers = 0; }
                Relabel(a.Desk.Room);
            }
            a.Desk = d;
            if (d == null) return;
            if (d.Owner != null) d.Owner.Desk = null;   // war schon auf dem Heimweg
            d.Owner = a;
            d.Papers = 0;
            Relabel(d.Room);
            loose = true;
        }

        void Relabel(Room r)
        {
            int w = Math.Max(r.W, r.WWant), n = r.Desks.Count;
            int max = (int)Math.Floor((r.Main ? (w - 45.0) / (n - 1) : (double)w / n) - 1);
            foreach (var d in r.Desks)
            {
                d.Label = d.Boss ? "Boss" : d.Owner == null ? "" : Label(r, d, max);
                d.LabelW = PixFont.Width(d.Label);
            }
            dirty = true;
        }

        /// <summary>Tischschild; fangen zwei im selben Raum gleich an, zeigt es das Wort, das sie unterscheidet.</summary>
        static string Label(Room r, Desk d, int max)
        {
            string s = PixText.Short(d.Owner.Name, max);
            for (int skip = 1; skip < 4 && s != d.Owner.Name; skip++)
            {
                bool twice = false;
                foreach (var o in r.Desks)
                    if (o != d && !o.Boss && o.Owner != null && o.Owner.Name != d.Owner.Name && PixText.Short(o.Owner.Name, max, skip - 1) == s) twice = true;
                if (!twice) break;
                string next = PixText.Short(d.Owner.Name, max, skip);
                if (next == s) break;
                s = next;
            }
            return s;
        }

        /// <summary>Einmal pro Sekunde: leere Tische und Räume wegräumen, halb leere Stockwerke zusammenlegen.</summary>
        void Tidy(double dt)
        {
            for (int gi = groups.Count - 1; gi >= 0; gi--)
            {
                var g = groups[gi];
                var last = g.Floors[g.Floors.Count - 1];
                int people = 0, place = 0;
                foreach (var r in g.Floors)
                {
                    int here = 0;
                    foreach (var d in r.Desks) if (d.Owner != null && !d.Boss) here++;
                    people += here;
                    if (r != last) place += r.Main ? TeamCap - 1 : RowCap;
                    // überzähliger Tisch
                    r.SpareFor = r.Desks.Count > MinDesks && here + (r.Main ? 1 : 0) < r.Desks.Count ? r.SpareFor + dt : 0;
                    if (r.SpareFor < TidyDelay) continue;
                    for (int i = r.Desks.Count - 1; i > 0; i--)
                        if (!r.Desks[i].Boss && !Used(r.Desks[i]))
                        {
                            r.Desks.RemoveAt(i);
                            r.SpareFor = TidyDelay - 2;
                            Refit(r);
                            break;
                        }
                }
                if (last.Closing) continue;
                last.EmptyFor = InUse(last) ? 0 : last.EmptyFor + dt;
                if (last.EmptyFor >= 1.5) { last.Closing = true; settled = false; continue; }
                // letztes Stockwerk auflösen, wenn die Leute woanders Platz haben: einer nach dem anderen zieht um
                last.MergeFor = g.Floors.Count > 1 && people <= place && HasOwner(last) ? last.MergeFor + dt : 0;
                if (last.MergeFor < TidyDelay) continue;
                foreach (var d in last.Desks)
                {
                    var a = d.Owner;
                    if (a == null || a.Goal == Goal.Home) continue;
                    var to = FindDesk(a, g, last);
                    if (to == null) break;
                    Assign(a, to);
                    Aim(a, a.Goal);
                    break;
                }
            }
        }

        static bool HasOwner(Room r) { foreach (var d in r.Desks) if (d.Owner != null) return true; return false; }

        bool Used(Desk d)
        {
            if (d.Owner != null) return true;
            foreach (var a in figs)
            {
                if (a.Behind == d) return true;
                foreach (var s in a.Path) if (s.Desk == d) return true;
            }
            return false;
        }

        bool InUse(Room r)
        {
            if (HasOwner(r)) return true;
            foreach (var a in figs)
            {
                if (a.At == r || a.Behind != null && a.Behind.Room == r) return true;
                foreach (var s in a.Path) if (s.Room == r || s.Desk != null && s.Desk.Room == r) return true;
            }
            return false;
        }

        // ---------------- Lage der Räume ----------------
        /// <summary>
        /// Räume von deinem Büro aus aneinanderreihen. Neue wachsen auf, alte schrumpfen weg, Tische gleiten an ihren Platz;
        /// wer in einem Raum ist, wandert mit ihm mit. snap = alles sofort.
        /// </summary>
        void Arrange(double dt, bool snap)
        {
            if (settled && !snap) return;
            bool moving = false;
            if (snap) for (int i = rooms.Count - 2; i >= 0; i--) if (rooms[i].Closing && !InUse(rooms[i])) Remove(rooms[i]);
            int youLen = vertical ? YouH : YouW, n = rooms.Count - 1, want = 0, view;

            // 1. Wunschbreiten, Stockwerke und Seiten
            if (vertical)
            {
                int full = RoomH + Gap, open = 0;
                for (int i = 0; i < n; i++)
                {
                    rooms[i].Unit = n - 1 - i;
                    if (!rooms[i].Closing) open++;
                }
                units = n;
                shown = Math.Max(1, maxLength <= 0 ? n : (maxLength - YouH) / full);
                want = open * full;
                view = Math.Min(want, shown * full);
            }
            else
            {
                for (int i = 0; i < n; i++)
                {
                    rooms[i].WWant = Natural(rooms[i]);
                    rooms[i].Unit = 0;
                    if (!rooms[i].Closing) want += rooms[i].WWant + Gap;
                }
                units = shown = 1;
                view = want;
                if (maxLength > 0 && want + YouW > maxLength) want = Pages(n, ref view);
            }

            // 2. ein Stück weiter wachsen, schrumpfen, rücken
            int now = 0;
            for (int i = n - 1; i >= 0; i--)
            {
                var r = rooms[i];
                double to = r.Closing ? 0 : 1;
                if (r.Open != to)
                {
                    r.Open = snap ? to : Toward(r.Open, to, dt * 1.7);
                    if (!snap || r.Closing) moving = true;
                    if (r.Closing && r.Open <= 0)
                    {
                        if (!InUse(r)) { Remove(r); n--; continue; }
                        Reopen(r);
                    }
                }
                if (vertical) r.WWant = r.W;
                else if (r.WNow != r.WWant)
                {
                    r.WNow = snap ? r.WWant : Toward(r.WNow, r.WWant, dt * 90);
                    if (r.WNow != r.WWant) moving = true;
                    if (r.W != Round(r.WNow)) { r.W = Round(r.WNow); r.Dirty = true; }
                    Relabel(r);
                }
                for (int k = 0; k < r.Desks.Count; k++)
                {
                    var d = r.Desks[k];
                    int s = SeatAt(r, k);
                    if (d.Rel == s) continue;
                    double was = d.Rel;
                    d.Rel = snap ? s : Toward(d.Rel, s, dt * 45);
                    foreach (var a in figs) if (a.Behind == d && !a.Sit) a.X += d.Rel - was;
                    if (d.Rel != s) moving = true;
                }
                now += Slot(r);
            }
            settled = !moving;

            // 3. Größe: wachsen sofort, schrumpfen erst, wenn alles steht
            int length = settled ? want : Math.Max(world - youLen, Math.Max(want, now));
            int shift = length + youLen - world;
            world += shift;
            int pic = (settled ? view : Math.Max((vertical ? Picture.H : Picture.W) - youLen, view)) + youLen;
            pic = Math.Min(pic, world);
            int pw = vertical ? Wide : pic, ph = vertical ? pic : Flat;
            if (Picture.W != pw || Picture.H != ph) { Picture.Size(pw, ph); sized = blank = true; }
            dirty = true;

            // 4. Lage
            int pos = world;
            Place(you, pos - youLen, youLen, pos);
            pos -= youLen;
            for (int i = n - 1; i >= 0; i--)
            {
                var r = rooms[i];
                int slot = Slot(r);
                Place(r, pos - Gap - (vertical ? r.H : r.W), slot, pos);
                pos -= slot;
            }
            if (lift.Dock != null) lift.Y = lift.Dock.Y + lift.Dock.H;
            else if (vertical) lift.Y += shift;
            foreach (var a in figs)
                if (a.InCab) a.Y = lift.Y - 2;
                else if (a.Sit) { a.X = a.Behind.X; a.Y = a.Behind.Room.Sy; }
                else if (snap && !vertical && a.Behind == null) a.X = Clamp(a.X, a.At.X - 6, a.At.X + a.At.W + 6);

            // 5. Punktmuster erst neu ausrichten, wenn nichts mehr rückt (sonst flimmern die Wände)
            if (settled)
                foreach (var r in rooms)
                    if (r.Back == null || r.Back.PhaseX != (r.X & 3) || r.Back.PhaseY != (r.Y & 3)) r.Dirty = true;

            if (units <= shown) { below = 0; camOff = 0; rolling = false; }
            else if (below > units - shown) Look(units - shown);
        }

        /// <summary>Waagerecht, und nicht alle Räume passen: Seiten, auf denen nur ganze Räume stehen und die den Platz genau ausfüllen.</summary>
        int Pages(int n, ref int view)
        {
            int max = Math.Max(92 + Gap, maxLength - YouW);
            // Der Reihe nach auf Seiten legen; zurück kommt, wie viele es werden
            int Lay(int width, bool narrow)
            {
                int p = 0, sum = 0;
                for (int i = 0; i < n; i++)
                {
                    var r = rooms[i];
                    r.WWant = r.Closing ? r.W : Math.Min(Natural(r), max - Gap);
                    if (!r.Closing)
                    {
                        int w = Math.Min(narrow ? Narrow(r) : Natural(r), max - Gap) + Gap;
                        if (sum > 0 && sum + w > width) { p++; sum = 0; }
                        sum += w;
                        if (sum > width) return int.MaxValue;
                    }
                    r.Unit = p;
                }
                return p + 1;
            }
            // So wenige Seiten wie möglich (notfalls rücken die Tische etwas enger), dann die schmalste Breite dafür: So bleibt kein Raum halb leer
            int pages = Lay(max, true);
            view = 92 + Gap;
            while (view < max && Lay(view, false) > pages) view++;
            if (view == max) Lay(max, true);
            // Jede Seite genau füllen
            for (int p = 0; p < pages; p++)
            {
                int k = 0, rest = view;
                foreach (var r in rooms) if (r != you && !r.Closing && r.Unit == p) { k++; rest -= r.WWant + Gap; }
                for (bool more = k > 0; more && rest != 0;)
                {
                    more = false;
                    foreach (var r in rooms)
                    {
                        if (rest == 0) break;
                        if (r == you || r.Closing || r.Unit != p || rest < 0 && r.WWant <= Narrow(r)) continue;
                        r.WWant += Math.Sign(rest);
                        rest -= Math.Sign(rest);
                        more = true;
                    }
                }
            }
            units = pages;
            for (int i = 0; i < n; i++) rooms[i].Unit = Math.Max(0, units - 1 - rooms[i].Unit);
            return units * view;
        }

        int Slot(Room r) => Round(((vertical ? r.H : r.W) + Gap) * r.Open);

        void Place(Room r, int at, int slot, int to)
        {
            if (r.You) { r.H = vertical ? YouH : Flat; r.W = vertical ? Wide - Shaft - 1 : YouW; }
            int x = vertical ? Shaft + 1 : at, y = vertical ? at : 0;
            int dx = x - r.X, dy = y - r.Y, edge = x + r.W - r.Edge;
            r.X = x;
            r.Y = y;
            r.Edge = x + r.W;
            r.To = to;
            r.From = to - slot;
            if (dx == 0 && dy == 0 && edge == 0) return;
            foreach (var a in figs) if (a.At == r && !a.InCab) { a.X += a.Talk ? edge : dx; a.Y += dy; }   // wer vorne fragt, steht an der rechten Wand
        }

        void Remove(Room r)
        {
            if (vertical && r.Unit < below) below--;
            if (lift.Dock == r) lift.Dock = null;
            rooms.Remove(r);
            r.Group.Floors.Remove(r);
            if (r.Group.Floors.Count == 0) groups.Remove(r.Group);
            settled = false;
        }

        static int Round(double v) => (int)Math.Floor(v + .5);
        static double Toward(double v, double to, double by) => Math.Abs(to - v) <= by ? to : v + Math.Sign(to - v) * by;
        static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
        static int Clamp(int v, int a, int b) => Math.Max(a, Math.Min(b, v));

        // ---------------- Wege ----------------
        static int Side(Desk d) => d.Boss ? 20 : 14;   // so weit neben dem Stuhl kommt man am Tisch vorbei

        void Go(Fig a, Spot where, Desk d = null, Room r = null) => a.Path.Add(new Leg { Kind = Do.Go, Where = where, Desk = d, Room = r });
        void Then(Fig a, Do what, Desk d = null, Room r = null, double wait = 0) => a.Path.Add(new Leg { Kind = what, Desk = d, Room = r, Wait = wait });

        /// <summary>Neues Ziel: alten Weg verwerfen und von der jetzigen Stelle aus einen neuen planen.</summary>
        void Aim(Fig a, Goal goal)
        {
            dirty = loose = true;
            a.Goal = goal;
            if (goal != Goal.Queue) queue.Remove(a);
            if (a.Desk != null) Unask(a);
            if (goal != Goal.Home) a.Delivered = false;
            else if (presenting == a) EndShow();
            if (goal == Goal.Home && a.Outside) { Drop(a); return; }
            a.Pointing = a.Paper = a.Talk = false;

            // Unterwegs im Aufzug? Wer noch draußen steht, kann umkehren; wer schon einsteigt, fährt zu Ende – notfalls woandershin
            Leg ride = null;
            long ticket = 0;
            if (a.Path.Count > 0 && a.Path[0].Kind == Do.Lift)
            {
                var s = a.Path[0];
                ticket = s.Ticket;
                if (s.St >= 3) ride = s;
                else if (lift.User == a) Release();
            }
            a.Path.Clear();
            if (a.Grow == 2) { a.Grow = 1; a.Gz = calm ? 0 : .5; Then(a, Do.Wait, wait: .5); }

            // Subagent fertig: erst das Blatt zum Boss
            Desk boss = null;
            if (goal == Goal.Home && a.Worker && !a.Delivered && a.Desk != null && a.Desk.Room.Group.Floors[0].Main)
            {
                boss = a.Desk.Room.Group.Floors[0].Desks[0];
                if (boss.Owner == null) boss = null;
            }
            var want = goal == Goal.Desk || goal == Goal.Ask ? a.Desk.Room : boss != null ? boss.Room : goal == Goal.Home && !vertical ? a.At : you;
            bool gone = goal == Goal.Home && boss == null;
            var at = a.At;

            if (a.Outside && vertical)
            {
                a.Path.Add(new Leg { Kind = Do.Lift, Room = want, Ticket = ticket });
                at = want;
            }
            else if (a.Outside)
            {
                // waagerecht gibt es keinen Aufzug: durch die Tür am rechten Rand des Raums
                a.Outside = false;
                a.At = at = want;
                a.X = want.You ? want.X + 9 : want.X + want.W - 9;
                a.Y = want.Fy;
                a.Fade = 0;
            }
            else
            {
                if (a.InCab && ride == null) ride = new Leg { Kind = Do.Lift, Room = want, St = 4 };   // war schon fast weg, steht aber noch in der Kabine
                a.Leaving = false;
                if (ride != null)
                {
                    if (ride.St == 5 && ride.Gone) { ride.St = 4; ride.There = false; }   // noch in der Kabine
                    if (ride.St <= 4 && (ride.Room != want || ride.Gone != gone))
                    {
                        ride.Room = want;
                        ride.Gone = gone;
                        if (ride.There) { ride.There = false; lift.Open = false; }
                    }
                    a.Path.Add(ride);
                    at = ride.Room;
                }
            }

            // vom Tisch weg
            if (ride == null && a.Behind is Desk b)
            {
                if (goal == Goal.Desk && b == a.Desk)
                {
                    if (a.Sit) return;
                    if (a.Y > a.At.Sy + .5) Go(a, Spot.DeskBack, b);
                    Go(a, Spot.Seat, b);
                    Then(a, Do.Sit, b);
                    return;
                }
                if (a.Sit) Then(a, Do.StandUp);
                if (a.Sit || a.Y <= a.At.Sy + .5) Go(a, Spot.DeskBack, b);
                Go(a, Spot.DeskFloor, b);
            }
            if (at != want)
            {
                if (vertical) a.Path.Add(new Leg { Kind = Do.Lift, Room = want });
                else { Go(a, Spot.Door, null, want); Then(a, Do.Arrive, null, want); }
            }

            switch (goal)
            {
                case Goal.Desk:
                    Go(a, Spot.DeskFloor, a.Desk);
                    Go(a, Spot.DeskBack, a.Desk);
                    Go(a, Spot.Seat, a.Desk);
                    Then(a, Do.Sit, a.Desk);
                    break;
                case Goal.Ask:
                    a.Desk.Room.Askers.Add(a);
                    Go(a, Spot.Front, null, a.Desk.Room);
                    Then(a, Do.ShowAsk);
                    break;
                case Goal.Queue:
                    Then(a, Do.Join);
                    break;
                case Goal.Stage:
                    Go(a, Spot.Stage);
                    Then(a, Do.Point);
                    break;
                case Goal.Home:
                    if (boss != null)
                    {
                        Go(a, Spot.Boss, boss);
                        Then(a, Do.Paper, boss);
                        Then(a, Do.Wait, wait: 1.1);
                        Then(a, Do.PaperGone, boss);
                    }
                    if (!vertical) Go(a, Spot.Exit);
                    else if (ride == null || !ride.Gone) a.Path.Add(new Leg { Kind = Do.Lift, Room = you, Gone = true });
                    Then(a, Do.Leave);
                    break;
            }
        }

        void Release() { lift.User = null; lift.Open = false; }

        /// <summary>Figur ganz aus dem Büro nehmen.</summary>
        void Drop(Fig a)
        {
            if (presenting == a) EndShow();
            if (lift.User == a) Release();
            queue.Remove(a);
            Assign(a, null);
            figs.Remove(a);
            byId.Remove(a.Id);
            dirty = loose = true;
        }

        void Where(Fig a, Leg s, out double x, out double y)
        {
            var at = a.At;
            y = at.Fy;
            x = a.X;
            switch (s.Where)
            {
                case Spot.DeskBack: x = s.Desk.X + Side(s.Desk); y = s.Desk.Room.Sy; break;
                case Spot.DeskFloor: x = s.Desk.X + Side(s.Desk); break;
                case Spot.Seat: x = s.Desk.X; y = s.Desk.Room.Sy; break;
                case Spot.Front: x = Slot(a); break;
                case Spot.Boss: x = s.Desk.X + 21; break;
                case Spot.Stage: x = DeskX - 30; break;
                case Spot.Door: x = Clamp(a.X, s.Room.X + 9, s.Room.X + s.Room.W - 9); y = s.Room.Fy; break;
                case Spot.Exit: x = at.X + at.W - 6; break;
            }
        }

        int DeskX => you.X + you.W - 23 - (vertical ? 0 : Rim);

        /// <summary>Ein Schritt auf dem Weg. Handlungen kosten keine Zeit und laufen mit dem nächsten Schritt zusammen.</summary>
        void Move(Fig a, double dt)
        {
            while (true)
            {
                if (a.Path.Count == 0) { a.Moving = false; return; }
                var s = a.Path[0];
                switch (s.Kind)
                {
                    case Do.Wait:
                        s.Wait -= dt;
                        a.Moving = false;
                        if (s.Wait <= 0) a.Path.RemoveAt(0);
                        return;
                    case Do.Lift:
                        Take(a, s, dt);
                        return;
                    case Do.Go:
                        if (s.Where == Spot.DeskBack) a.Behind = s.Desk;
                        Where(a, s, out double x, out double y);
                        if (!Stroll(a, x, y, dt)) return;
                        if (s.Where == Spot.DeskFloor) a.Behind = null;
                        a.Path.RemoveAt(0);
                        return;
                }
                a.Path.RemoveAt(0);
                switch (s.Kind)
                {
                    case Do.StandUp: a.Sit = false; break;
                    case Do.Sit: a.Sit = true; a.Dir = 0; a.Behind = s.Desk; a.X = s.Desk.X; a.Y = s.Desk.Room.Sy; break;
                    case Do.Arrive: a.At = s.Room; break;
                    case Do.ShowAsk:
                        a.Grow = 2;
                        a.Gz = .5;
                        a.Dir = 0;
                        a.Talk = true;
                        a.Say = 0;
                        if (a.At.Speaker == null) a.At.Speaker = a;
                        break;
                    case Do.Paper:
                        a.Dir = -1;
                        a.Paper = true;
                        if (s.Desk.Owner != null) s.Desk.Owner.Nod = 1;
                        break;
                    case Do.PaperGone: a.Paper = false; a.Delivered = true; s.Desk.Papers++; break;
                    case Do.Join: if (!queue.Contains(a)) queue.Add(a); break;
                    case Do.Point: a.Dir = -1; a.Pointing = true; board = 0; break;
                    case Do.Leave: a.Leaving = true; break;
                }
            }
        }

        /// <summary>Ein Stück auf einen Punkt zu; true = angekommen.</summary>
        bool Stroll(Fig a, double x, double y, double dt)
        {
            double dx = x - a.X, dy = y - a.Y, d = Math.Sqrt(dx * dx + dy * dy), m = Walk * dt;
            if (camActive && !Shown(a)) m *= 4;   // wo niemand zusieht, geht es schneller
            a.Moving = true;
            a.Dir = Math.Abs(dx) > .5 ? Math.Sign(dx) : a.Dir;
            if (d <= m) { a.X = x; a.Y = y; a.Moving = false; return true; }
            a.X += dx / d * m;
            a.Y += dy / d * m;
            return false;
        }

        /// <summary>Stand aller Figuren in einer Zeile (Test-Route „info“).</summary>
        public string Report()
        {
            var s = new System.Text.StringBuilder($"Aufzug: {lift.User?.Id ?? "frei"} Tür {lift.Door:0.0} {(lift.Dock == null ? "fährt" : "steht")}");
            foreach (var a in figs) s.Append($" | {a.Id} (Gesicht {a.Look?.Look}) {a.Goal} x{a.X:0}{(a.Sit ? " sitzt" : "")}{(a.Outside ? " draußen" : "")}{(a.InCab ? " Kabine" : "")}{(a.Leaving ? " geht" : "")}{(a.Path.Count > 0 ? $" {a.Path[0].Kind}:{a.Path[0].St}#{a.Path[0].Ticket}" : "")}");
            return s.ToString();
        }

        // ---------------- Aufzug ----------------
        /// <summary>Die Kabine gehört immer nur einem. Wer wartet, zieht eine Nummer.</summary>
        void Take(Fig a, Leg s, double dt)
        {
            var from = a.At;
            switch (s.St)
            {
                case 0:   // zur Tür gehen; wer neu ist, wartet draußen, bis die Kabine ihn holt
                    if (!a.Outside && !Stroll(a, 30 + 9 * Ahead(a, long.MaxValue), from.Fy, dt)) return;
                    if (s.Ticket == 0) s.Ticket = ++tickets;
                    s.St = 1;
                    return;
                case 1:
                    a.Moving = false;
                    a.Dir = -1;
                    if (lift.User == null && Next(s.Ticket)) { lift.User = a; s.St = 2; return; }
                    if (a.Outside) return;
                    double x = 30 + 9 * Ahead(a, s.Ticket);
                    if (Math.Abs(a.X - x) > .5) Stroll(a, x, from.Fy, dt);
                    return;
                case 2:
                    if (a.Outside)
                    {
                        if (lift.Door > 0 || !Drive(you, dt)) return;
                        a.Outside = false;
                        a.InCab = true;
                        a.At = you;
                        a.X = 10;
                        a.Y = lift.Y - 2;
                        a.Dir = 0;
                        a.Fade = 0;
                        s.St = 4;
                        return;
                    }
                    if (!Drive(from, dt)) return;
                    lift.Open = true;
                    if (lift.Door >= 1) s.St = 3;
                    return;
                case 3:
                    if (!Stroll(a, 10, from.Fy, dt)) return;
                    a.InCab = true;
                    a.Dir = 0;
                    lift.Open = false;
                    s.St = 4;
                    return;
                case 4:
                    a.Moving = false;
                    if (!s.There)
                    {
                        if (lift.Door > 0) return;
                        s.There = Drive(s.Room, dt);
                        a.Y = lift.Y - 2;
                        if (s.There) { a.At = s.Room; lift.Open = !s.Gone; }
                    }
                    else if (lift.Door >= 1 || s.Gone) { a.InCab = s.Gone; s.St = 5; }
                    return;
                default:
                    if (s.Gone) { a.Path.RemoveAt(0); return; }   // verschwindet in der Kabine und gibt sie dann frei
                    if (!Stroll(a, 30, s.Room.Fy, dt)) return;
                    Release();
                    a.Path.RemoveAt(0);
                    return;
            }
        }

        static bool Waits(Fig b) => b.Path.Count > 0 && b.Path[0].Kind == Do.Lift && b.Path[0].St >= 1 && b.Path[0].St <= 2;

        /// <summary>Wie viele am selben Stockwerk vor einem anstehen.</summary>
        int Ahead(Fig a, long ticket)
        {
            int n = 0;
            foreach (var b in figs) if (b != a && !b.Outside && b.At == a.At && Waits(b) && b.Path[0].Ticket < ticket) n++;
            return n;
        }

        bool Next(long ticket)
        {
            foreach (var b in figs) if (Waits(b) && b.Path[0].Ticket < ticket) return false;
            return true;
        }

        /// <summary>Kabine ein Stück fahren; true = steht am Stockwerk. Wartet eine ganze Gruppe, fährt sie schneller.</summary>
        bool Drive(Room r, double dt)
        {
            double y = r.Y + r.H, d = y - lift.Y, m = LiftSpeed * rush * dt;
            if (Math.Abs(d) <= m) { lift.Y = y; lift.Dock = r; return true; }
            lift.Dock = null;
            lift.Y += Math.Sign(d) * m;
            return false;
        }

        double rush = 1;

        // ---------------- Fragen ----------------
        // Fragen mehrere im selben Raum, spricht immer nur einer: Er steht vorn neben der Sprechblase, die anderen warten dunkel dahinter.
        // Nach einer Weile ist der Nächste dran.
        void Unask(Fig a)
        {
            var r = a.Desk.Room;
            if (!r.Askers.Remove(a)) return;
            a.Talk = false;
            if (r.Speaker == a) { r.Speaker = null; NextSpeaker(r, null); }
        }

        static void Speak(Room r, Fig a) { r.Speaker = a; a.Say = 0; }

        static void NextSpeaker(Room r, Fig after)
        {
            int n = r.Askers.Count, from = after == null ? -1 : r.Askers.IndexOf(after);
            for (int i = 1; i <= n; i++)
            {
                var a = r.Askers[(from + i) % n];
                if (a.Talk && a != after) { Speak(r, a); return; }
            }
        }

        /// <summary>So weit rückt der Sprecher von der Wand weg, damit die Wartenden hinter ihm zu sehen sind.</summary>
        static int Shift(Room r) => r.Askers.Count < 2 ? 0 : r.W > 110 ? 26 : 8;

        /// <summary>Platz vorne im Raum.</summary>
        static int Slot(Fig a)
        {
            var r = a.Desk.Room;
            int right = r.X + r.W - 20, shift = Shift(r);
            if (shift == 0) return right;
            var speaker = r.Speaker ?? r.Askers[0];
            if (a == speaker) return right - shift;
            int k = 0;
            foreach (var b in r.Askers) { if (b == a) break; if (b != speaker) k++; }
            return right + (shift < 26 ? 14 : 0) + Math.Min(k, 3) * 5;
        }

        // ---------------- Präsentieren ----------------
        /// <summary>Der Chat kommt aus der Schlange (oder von seinem Tisch) vor deinen Tisch und stellt sein Ergebnis vor. Wer gerade dort steht, geht vorher zurück.</summary>
        public void Present(string id)
        {
            if (id == null || !byId.TryGetValue(id, out var a) || a.Goal == Goal.Home || a.Worker || a == presenting) return;
            if (a.State != OfficeState.Queued && a.State != OfficeState.Resting) return;
            if (presenting != null) Thanks();
            presenting = a;
            a.Seen = false;
            Aim(a, Goal.Stage);
            if (calm) { Settle(); Tell(); }
        }

        /// <summary>„Danke“: Der Chat geht zurück an seinen Tisch und macht Pause. Er stellt sich mit diesem Ergebnis nicht noch einmal an.</summary>
        public void Thanks()
        {
            var a = presenting;
            if (a == null) return;
            EndShow();
            a.Seen = true;
            a.SeenTask = a.P.Since.Ticks / TimeSpan.TicksPerSecond;
            Aim(a, Goal.Desk);
            if (calm) { Settle(); Tell(); }
        }

        void EndShow()
        {
            if (presenting == null) return;
            if (board >= 0 && !calm) puff = 0;
            presenting.Pointing = false;
            presenting = null;
            board = -1;
            dirty = true;
        }

        // ---------------- Zeit ----------------
        /// <summary>Zeit vergehen lassen (Sekunden). Auch große Schritte sind erlaubt.</summary>
        public void Step(double dt)
        {
            if (!(dt > 0)) return;
            dt = Math.Min(dt, 10);
            if (calm)
            {
                t += dt;
                if (presenting != null && board >= 0) board += dt;
                foreach (var a in figs) if (a.Talk) a.Say += dt;
                Chores(dt);
                if (loose || !settled) Settle();
            }
            else
                while (dt > 1e-9)
                {
                    double d = Math.Min(dt, .1);
                    Tick(d);
                    dt -= d;
                }
            Tell();
        }

        void Tick(double dt)
        {
            t += dt;
            int waiting = 0;
            foreach (var a in figs) if (Waits(a) && lift.User != a) waiting++;
            rush = 1 + Math.Min(3, Math.Max(0, waiting - 1) * .6);

            foreach (var a in figs)
            {
                a.Ph += dt;
                Move(a, dt);
                if (!a.Outside) a.Fade = Clamp(a.Fade + (a.Leaving ? -2 : 2) * dt, 0, 1);
                if (a.Nod > 0) a.Nod = Math.Max(0, a.Nod - dt * .8);
                if (a.Talk) a.Say += dt;
                // Größer werden wie im Spiel: ein paar Mal hin und her springen, dann genau doppelt
                if (a.Gz > 0) { a.Gz = Math.Max(0, a.Gz - dt); a.Big = (int)Math.Floor(a.Gz * 10) % 2 != 0 ? 1 : 2; }
                if (a.Gz == 0) a.Big = a.Grow;
                if (a.Talk && a.Path.Count == 0)
                {
                    int x = Slot(a);   // aufrücken, wenn vorne jemand geht oder dazukommt
                    if (Math.Abs(a.X - x) > .5) Stroll(a, x, a.At.Fy, dt); else if (a.Dir != 0) a.Dir = 0;
                }
            }
            for (int i = figs.Count - 1; i >= 0; i--) if (figs[i].Leaving && figs[i].Fade <= 0) Drop(figs[i]);

            // Aufzug: ohne Fahrgast zu und an ein Stockwerk
            if (vertical)
            {
                if (lift.User != null && (lift.User.Path.Count == 0 || lift.User.Path[0].Kind != Do.Lift) && !lift.User.InCab) Release();
                if (lift.User == null) { lift.Open = false; if (lift.Dock == null && lift.Door <= 0) Drive(you, dt); }
                lift.Door = Clamp(lift.Door + (lift.Open ? 4 : -4) * rush * dt, 0, 1);
            }

            for (int i = 0; i < queue.Count; i++)
            {
                var a = queue[i];
                double x = QueueX(i);
                if (Math.Abs(a.X - x) > .5) Stroll(a, x, you.Fy, dt); else { a.Moving = false; a.Dir = 1; }
            }
            if (presenting != null && presenting.Pointing) board += dt;
            if (puff >= 0 && (puff += dt) >= .45) puff = -1;
            Chores(dt);
            Arrange(dt, false);
            Pan(dt);
        }

        /// <summary>Platz in der Schlange. Wird sie lang, rücken alle zusammen.</summary>
        double QueueX(int i)
        {
            int head = DeskX - (presenting != null ? 75 : 30), step = presenting != null ? 9 : 14, n = queue.Count;
            int end = vertical ? you.X + 9 : camActive ? you.X + 4 : you.X - 40;   // nebeneinander darf sie durch die Tür in den Nachbarraum reichen
            if (n > 1) step = Math.Min(step, Math.Max(9, (head - end) / (n - 1)));   // enger wäre es nur noch ein Knäuel: der Rest steht hinter dem Letzten
            return Math.Max(head - i * step, end);
        }

        /// <summary>Was nur ab und zu nötig ist: aufräumen, Sprecher wechseln.</summary>
        void Chores(double dt)
        {
            foreach (var a in figs)
            {
                a.Look.Behind = a.Talk && a.At.Speaker != a;
                if (!a.Worker && a.Desk != null && a.Desk.Boss && a.Workers == 0 && a.P.Helpers == 0) a.AloneFor += dt;
            }
            foreach (var r in rooms)
                if (r.Askers.Count > 1 && r.Speaker != null && r.Speaker.Say >= SpeechTime(r.Speaker)) { NextSpeaker(r, r.Speaker); if (calm) loose = true; }
            if ((tidyIn -= dt) > 0) return;
            Tidy(1 - tidyIn);
            tidyIn = 1;
        }

        /// <summary>Alles sofort an seinen Platz, ohne Laufwege (erster Aufruf, ausgeschaltete Animationen, nach langem Verstecken).</summary>
        public void Settle()
        {
            for (int i = figs.Count - 1; i >= 0; i--) if (figs[i].Goal == Goal.Home) Drop(figs[i]);
            Release();
            lift.Door = 0;
            foreach (var a in figs)
            {
                a.Path.Clear();
                a.Outside = a.InCab = a.Leaving = a.Paper = a.Moving = false;
                a.Fade = 1;
                a.Gz = a.Nod = 0;
                a.Dir = 0;
                a.Sit = a.Goal == Goal.Desk;
                a.Behind = a.Sit ? a.Desk : null;
                a.At = a.Sit || a.Goal == Goal.Ask ? a.Desk.Room : you;
                a.Grow = a.Big = a.Goal == Goal.Ask ? 2 : 1;
                if (a.Goal == Goal.Ask)
                {
                    if (!a.Talk) { a.Talk = true; a.Say = 0; }
                    if (a.At.Speaker == null) a.At.Speaker = a;
                }
                else if (a.Goal == Goal.Queue) { if (!queue.Contains(a)) queue.Add(a); a.Dir = 1; }
                else if (a.Goal == Goal.Stage) { a.Dir = -1; a.Pointing = true; board = Math.Max(board, 0); }
            }
            Arrange(0, true);
            if (lift.Dock == null || !rooms.Contains(lift.Dock)) lift.Dock = you;
            lift.Y = lift.Dock.Y + lift.Dock.H;
            Stand();
            loose = false;
            dirty = true;
        }

        /// <summary>Alle, die stehen oder sitzen, genau auf ihren Platz setzen.</summary>
        void Stand()
        {
            foreach (var a in figs)
                if (a.Sit) { a.X = a.Desk.X; a.Y = a.Desk.Room.Sy; }
                else if (a.Goal == Goal.Ask) { a.X = Slot(a); a.Y = a.At.Fy; }
                else if (a.Goal == Goal.Stage) { a.X = DeskX - 30; a.Y = you.Fy; }
            for (int i = 0; i < queue.Count; i++) { queue[i].X = QueueX(i); queue[i].Y = you.Fy; }
        }

        // ---------------- Kamera ----------------
        // Passen nicht alle Räume, zeigt das Bild nur ganze Räume. Dein Büro bleibt immer am Rand stehen, die anderen fahren daran vorbei.
        int YouLen => vertical ? YouH : YouW;
        int View => (vertical ? Picture.H : Picture.W) - YouLen;
        bool camActive => world > View + YouLen;

        int Sum(int unit)
        {
            int s = 0;
            for (int i = 0; i < rooms.Count - 1; i++) if (rooms[i].Unit < unit) s += rooms[i].To - rooms[i].From;
            return s;
        }

        /// <summary>So viele Kunst-Pixel des Gebäudes sind zwischen Ausschnitt und deinem Büro verborgen.</summary>
        double Cam => Sum(below) + camOff;
        /// <summary>Anfang des Ausschnitts im ganzen Gebäude.</summary>
        int Top => world - YouLen - View - Round(Cam);

        void Look(int unit)
        {
            unit = Clamp(unit, 0, Math.Max(0, units - shown));
            if (unit == below) return;
            double was = Cam;
            below = unit;
            camOff = calm ? 0 : was - Sum(below);
            dirty = true;
        }

        /// <summary>Mausrad: positiv = nach unten (rechts). Der Ausschnitt rastet danach auf ganze Räume ein.</summary>
        public void Scroll(int artPixels)
        {
            if (!camActive || artPixels == 0) return;
            handUntil = t + 12;
            rolledAt = t;
            rollDir = -Math.Sign(artPixels);
            rolling = true;
            if (calm) { Look(below + rollDir); rolling = false; return; }
            double to = Clamp(Cam - artPixels, 0, Sum(units - shown));
            camOff = to - Sum(below);
            dirty = true;
        }

        void Pan(double dt)
        {
            if (!camActive) return;
            if (rolling)
            {
                if (t - rolledAt < .22) return;
                // in Rollrichtung weiter bis zum nächsten ganzen Raum, eine winzige Drehung fährt zurück
                rolling = false;
                double cam = Cam;
                int to = 0, last = units - shown;
                if (rollDir > 0)
                {
                    while (to < last && Sum(to + 1) <= cam + .5) to++;
                    if (to < last && cam - Sum(to) >= 8) to++;
                }
                else
                {
                    while (to < last && Sum(to) < cam - .5) to++;
                    if (to > 0 && Sum(to) - cam >= 8) to--;
                }
                Look(to);
            }
            else if (t > handUntil && HoverId == null && camOff == 0 && FirstAsker() is Room r)
                Look(r.Unit < below ? r.Unit : r.Unit - shown + 1);
            if (camOff == 0) return;
            camOff = Toward(camOff, 0, Math.Max(30, Math.Abs(camOff) * 5) * dt);
            dirty = true;
        }

        /// <summary>Raum, in dem jemand fragt und den man gerade nicht sieht. null, wenn schon eine Frage zu sehen ist.</summary>
        Room FirstAsker()
        {
            Room hidden = null;
            for (int i = 0; i < rooms.Count - 1; i++)
            {
                var r = rooms[i];
                if (r.Askers.Count == 0) continue;
                if (r.Unit >= below && r.Unit < below + shown) return null;
                hidden = hidden ?? r;
            }
            return hidden;
        }

        bool Shown(Room r) => !camActive || r.You || r.To > Top && r.From < Top + View;

        bool Shown(Fig a)
        {
            double p = vertical ? a.Y : a.X;
            return p >= world - YouLen - 1 || p >= Top - 8 && p <= Top + View + 8;
        }

        /// <summary>
        /// Lage der Figur im Bild: X = Mitte, Y = Füße (am Tisch: Sitzhöhe). Der Kopf reicht bis Y − 24 · Big (am Tisch ragt nichts weiter hinauf).
        /// Big = 1 oder 2; 0 = die Figur gibt es nicht oder sie ist gerade nicht zu sehen (dann zeigt die Lage auf den nächsten Rand).
        /// </summary>
        public (int X, int Y, int Big, bool Sit) Head(string id)
        {
            if (id == null || !byId.TryGetValue(id, out var a) || a.Outside) return (Picture.W / 2, Picture.H / 2, 0, false);
            int x = Round(a.X), y = Round(a.Y), big = a.Big;
            if (camActive)
            {
                int p = vertical ? y : x, start = world - YouLen;
                if (p >= start) p = p - start + View;
                else
                {
                    p -= Top;
                    if (p < 0 || p > View) { big = 0; p = Clamp(p, 0, View); }
                }
                if (vertical) y = p; else x = p;
            }
            return (x, y, big, a.Sit);
        }

        /// <summary>Wer an dieser Stelle im Bild zu sehen ist (Kunst-Pixel), sonst null.</summary>
        public OfficePerson Hit(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Picture.W || y >= Picture.H) return null;
            if (camActive)
            {
                int p = vertical ? y : x;
                p = p >= View ? p - View + world - YouLen : p + Top;
                if (vertical) y = p; else x = p;
            }
            Fig best = null;
            foreach (var a in figs)
            {
                if (a.Outside || a.Leaving || !(Math.Abs(x - a.X) < 8 * a.Big && y > a.Y - 24 * a.Big && y < a.Y + (a.Sit ? 9 : 2))) continue;
                if (best == null || a.Big > best.Big || a.Big == best.Big && (a == a.At.Speaker || best != best.At.Speaker && a.Y > best.Y)) best = a;
            }
            if (best == null)   // auch Tisch und Schild gehören zur Figur, solange sie dort sitzt
                foreach (var a in figs)
                    if (a.Sit && Math.Abs(x - a.X) < (a.Behind.Boss ? 17 : 12) && y >= a.Y && y < a.Y + 19) best = a;
            return best?.P;
        }

        /// <summary>Pfeil „hier gibt es mehr“ getroffen? −1 = oben (links), 1 = unten (rechts), 0 = nein. Zum Weiterblättern <see cref="Scroll"/> aufrufen.</summary>
        public int MoreAt(int x, int y)
        {
            if (!camActive) return 0;
            for (int d = -1; d <= 1; d += 2)
            {
                var (tx, ty, tw, th) = Tab(d);
                if (Hidden(d, out _) > 0 && x >= tx && x < tx + tw && y >= ty && y < ty + th) return d;
            }
            return 0;
        }

        /// <summary>Wie viele Räume in dieser Richtung verborgen sind und ob dort jemand fragt.</summary>
        int Hidden(int dir, out bool asks)
        {
            int n = 0;
            asks = false;
            for (int i = 0; i < rooms.Count - 1; i++)
            {
                var r = rooms[i];
                if (r.Closing || (dir < 0 ? r.Unit < below + shown : r.Unit >= below)) continue;
                n++;
                asks |= r.Askers.Count > 0;
            }
            return n;
        }

        (int X, int Y, int W, int H) Tab(int dir) => vertical ? (2, dir < 0 ? 2 : View - 15, 16, 11) : (dir < 0 ? 0 : View - 12, 16, 10, 17);

        // ===================== Zeichnen =====================
        static PixSprite S(string name) => PixSprite.Of(name);
        static readonly PixSprite tisch = S("tisch"), bossTisch = S("bossTisch"), deinTisch = S("deinTisch"), stuhl = S("stuhl"), sessel = S("sessel"), chefsessel = S("chefsessel"),
            laptop = S("laptop"), laptopZu = S("laptopZu"), tasse = S("tasse"), kaktus = S("kaktus"), pflanze = S("pflanze"), wasser = S("wasser"), regal = S("regal"), bild = S("bild"),
            tafel = S("tafel"), uhr = S("uhr"), flip = S("flip"), lampe = S("lampe"), haken = S("haken"), katze1 = S("katze1"), katze2 = S("katze2"), zz = S("zz"),
            puff1 = S("puff1"), puff2 = S("puff2"), steht = S("steht"), rumpf = S("rumpf"), rumpfBoss = S("rumpfBoss"), arm = S("arm"), tippt = S("tippt"),
            winkt1 = S("winkt1"), winkt2 = S("winkt2"), zeigt = S("zeigt"), zeugnis = S("zeugnis");
        static readonly PixSprite[] schritte = { S("schritt1"), S("schritt2"), S("schritt3"), S("schritt2") };
        static readonly int[] fixedInk = PixSprite.Fixed, laptopOff = PixSprite.Colors(('z', "schiefer", 0)), laptopYou = PixSprite.Colors(('z', "blau", 0)), cupYou = PixSprite.Colors(('r', "gelb", 0));
        static readonly int[][] cups = { PixSprite.Colors(('r', "rot", 0)), PixSprite.Colors(('r', "blau", 0)), PixSprite.Colors(('r', "gruen", 0)), PixSprite.Colors(('r', "violett", 0)) };
        static readonly int[] screen = { PixInk.Himmel, PixInk.Weiss, PixInk.Blau }, flicker = { 0, 1, 0, 2, 1, 0, 1, 1 };

        readonly List<Fig> front = new List<Fig>();
        PixBuffer whole;          // das ganze Gebäude, wenn das Bild nur einen Ausschnitt zeigt
        double clock, show;       // Uhrzeit in Stunden · Zeit für Bewegungen im Bild (steht still bei Calm)
        int frame;                // Bildzähler (steht still bei Calm)
        int drawnMinute = -1;
        string queueText = "";
        int queueCount = -1;

        /// <summary>
        /// Bild auf den neuesten Stand bringen. true = <see cref="Picture"/> hat sich geändert. Höchstens zwölf neue Bilder pro Sekunde;
        /// force zeichnet auf jeden Fall. Nach einer Größenänderung ist das Bild leer, bis hier gezeichnet wurde.
        /// </summary>
        public bool Draw(bool force)
        {
            int n = (int)Math.Floor(t * Fps);
            DateTime now;
            if (calm)
            {
                now = Clock();
                int minute = now.Hour * 60 + now.Minute;
                if (!force && !blank && !dirty && minute == drawnMinute) return false;
                drawnMinute = minute;
            }
            else
            {
                if (n == tick && !force && !blank) return false;
                now = Clock();
            }
            tick = n;
            blank = dirty = false;
            clock = now.Hour + now.Minute / 60.0;
            frame = calm ? 3 : tick;
            show = calm ? 5 : t;

            bool cam = camActive;
            var p = Picture;
            if (cam)
            {
                int w = vertical ? Wide : world, h = vertical ? world : Flat;
                if (whole == null) whole = new PixBuffer(w, h);
                else if (whole.W != w || whole.H != h) whole.Size(w, h);
                p = whole;
            }
            else whole = null;
            Paint(p);
            if (cam) Cut();
            return true;
        }

        /// <summary>Ausschnitt aus dem ganzen Gebäude: die sichtbaren Räume und dein Büro.</summary>
        void Cut()
        {
            int top = Top, view = View, you = world - YouLen;
            if (vertical)
                for (int y = 0; y < Picture.H; y++)
                {
                    int from = y < view ? top + y : you + y - view;
                    if (from < 0) Array.Fill(Picture.Px, PixInk.Tinte, y * Wide, Wide);
                    else Array.Copy(whole.Px, from * Wide, Picture.Px, y * Wide, Wide);
                }
            else
                for (int y = 0; y < Flat; y++)
                {
                    // Fallen gerade Räume weg, kann der Ausschnitt kurz neben dem Gebäude liegen: dort ist es dunkel
                    int gap = Clamp(-top, 0, view);
                    if (gap > 0) Array.Fill(Picture.Px, PixInk.Tinte, y * Picture.W, gap);
                    if (gap < view) Array.Copy(whole.Px, y * world + top + gap, Picture.Px, y * Picture.W + gap, view - gap);
                    Array.Copy(whole.Px, y * world + you, Picture.Px, y * Picture.W + view, YouLen);
                }
            More(-1);
            More(1);
        }

        /// <summary>Kleiner Pfeil mit Zahl: Hier sind noch mehr Räume. Gelb blinkend, wenn dort jemand fragt.</summary>
        void More(int dir)
        {
            int n = Hidden(dir, out bool asks);
            if (n == 0) return;
            var p = Picture;
            p.NoClip();
            var (x, y, w, h) = Tab(dir);
            bool hot = asks && frame % 8 < 5;
            int back = hot ? PixInk.Gelb : PixInk.Nacht, ink = hot ? PixInk.Tinte : asks ? PixInk.Gelb : PixInk.Hell;
            p.Kasten(x, y, w, h, PixInk.Tinte, back);
            p.Rect(x + 2, y + 1, w - 4, 1, back);
            string t = numbers[Math.Min(n, numbers.Length - 1)];
            if (vertical)
            {
                for (int i = 0; i < 3; i++) p.Rect(x + 5 - i, dir < 0 ? y + 4 + i : y + 6 - i, 1 + i * 2, 1, ink);
                p.Text(t, x + w - 3 - PixFont.Width(t), y + 2, ink);
            }
            else
            {
                for (int i = 0; i < 3; i++) p.Rect(dir < 0 ? x + 3 + i : x + 6 - i, y + 4 - i, 1, 1 + i * 2, ink);
                p.Text(t, x + (w - PixFont.Width(t) + 1 >> 1), y + 8, ink);
            }
        }
        static readonly string[] numbers = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "9" };

        void Paint(PixBuffer p)
        {
            p.NoClip();
            p.Dicht = 1;
            p.Clear(PixInk.Tinte);
            if (vertical) DrawShaft(p);
            foreach (var r in rooms) if (Shown(r)) DrawRoom(p, r);
            p.NoClip();
            if (!vertical) DrawDoors(p);

            // Wer im Gang steht, gehört vor die Tische, der Rest dahinter
            front.Clear();
            foreach (var a in figs)
            {
                if (a.Outside || !InFront(a)) continue;
                int i = front.Count;
                while (i > 0 && Later(front[i - 1], a)) i--;
                front.Insert(i, a);
            }
            foreach (var r in rooms)
            {
                if (!Shown(r)) continue;
                ClipTo(p, r);
                foreach (var d in r.Desks) p.Sprite(d.Boss ? sessel : stuhl, d.X - (d.Boss ? 11 : 8), r.By - (d.Boss ? 31 : 21), fixedInk);
                foreach (var a in figs) if (a.At == r && !a.Outside && !InFront(a)) DrawFig(p, a);
                foreach (var d in r.Desks) DrawDesk(p, r, d);
                if (!r.You && PixFest.Hat(party)) DrawSign(p, r, r.X, r.Y);   // Mützen ragen höher: der Name bleibt trotzdem ganz zu lesen
                if (r.You) DrawMyDesk(p, r);
                p.NoClip();
            }
            foreach (var a in front) if (!Close(a)) DrawFig(p, a);
            if (vertical) DrawGrille(p);
            DrawQueue(p);
            if (puff >= 0) p.Sprite(puff < .2 ? puff1 : puff2, DeskX - 65, you.Fy - 18, fixedInk);
            foreach (var r in rooms)
            {
                if (!r.Warn || !Shown(r)) continue;
                ClipTo(p, r);
                p.Dunkel(r.X, r.Y, r.W, r.H);
                if (frame % 6 < 4)
                {
                    int seen = r.H - r.Deep + Math.Min(r.Deep, Front);
                    p.Frame(r.X, r.Y, r.W, seen, PixInk.Gelb);
                    p.Frame(r.X + 1, r.Y + 1, r.W - 2, seen - 2, PixInk.Orange);
                }
                DrawSign(p, r, r.X, r.Y);
                p.NoClip();
            }
            // Wer fragt, steht groß vor allem anderen: erst die Wartenden, dann der Sprecher
            for (int pass = 0; pass < 2; pass++)
                foreach (var a in front)
                {
                    if (!Close(a) || (pass == 1) != (a.Desk == null || a.Desk.Room.Speaker == null || a.Desk.Room.Speaker == a)) continue;
                    if (a.Big > 1) ClipTo(p, a.At);
                    DrawFig(p, a, a.Talk && pass == 0);
                    p.NoClip();
                }
            foreach (var r in rooms) if (r.Speaker != null && r.Speaker.Talk && Shown(r)) DrawBubble(p, r);
        }

        static bool InFront(Fig a) => !a.Sit && (a.InCab || a.Y > a.At.Sy + 5);
        static bool Close(Fig a) => !a.InCab && (a.Goal == Goal.Ask || a.Big > 1 || a.Gz > 0);
        static bool Later(Fig a, Fig b) => a.Big != b.Big ? a.Big > b.Big : a.Y != b.Y ? a.Y > b.Y : a.X > b.X;

        /// <summary>Nur im Raum malen; beim Auf- und Zubauen nur in dem Streifen, der schon da ist.</summary>
        void ClipTo(PixBuffer p, Room r)
        {
            if (vertical) p.Clip(r.X, Math.Max(r.Y, r.From), r.X + r.W, r.Y + r.H);
            else p.Clip(Math.Max(r.X, r.From), r.Y, r.X + r.W, r.Y + r.H);
        }

        // ---------------- Wände, Boden, Licht ----------------
        static readonly string[,] walls = { { "wein", "holz", "holz" }, { "wald", "tuerkis", "blatt" }, { "nacht", "schiefer", "schiefer" } };

        /// <summary>Alles im Raum, was sich nicht bewegt, einmal malen und aufheben.</summary>
        void PaintBack(Room r)
        {
            int w = r.W, h = r.H, floor = h - r.Deep - 17, by = h - r.Deep - 10;
            if (r.Back == null) r.Back = new PixBuffer(w, h); else r.Back.Size(w, h);
            var p = r.Back;
            p.PhaseX = r.X & 3;
            p.PhaseY = r.Y & 3;
            r.Dirty = false;
            int style = r.You ? 3 : r.Group.Hall ? 2 : r.Group.Style % 3;
            string w0 = r.You ? "braun" : walls[style, 0], w1 = r.You ? "holz" : walls[style, 1], strip = r.You ? "holz" : walls[style, 2], ground = r.You ? "holz" : r.Group.Hall ? "schiefer" : "braun";
            int c0 = PixInk.Of(w0), c1 = PixInk.Of(w1), paper = PixInk.Of(w0, -1);

            p.Rect(0, 0, w, floor, c0);
            int lamps = r.You ? 1 : r.Desks.Count - 1;
            for (int j = 7; j < floor; j++)
                for (int i = 0; i < w; i++)
                {
                    double v = 0, t = j - 6, b = 4 + t * .55;
                    for (int l = 0; l < lamps; l++)
                    {
                        int d = Math.Abs(i - LampAt(r, l));
                        if (d < b) v = Math.Max(v, d < b - 3 ? .5 : .25);
                    }
                    if (v > 0) p.Set(i, j, p.Mix(c0, c1, v, i, j));
                }
            // Tapete: je Raum ein eigenes, ganz sparsames Muster
            for (int b = 1; b < floor - 5; b++)
                for (int a = 0; a < w; a++)
                    if (style == 2 ? a % 14 == 6 : style == 0 ? a % 8 == 3 && b % 8 == 3 : style == 1 ? a % 6 == 2 && b % 4 < 2 : a % 10 == 5) p.Set(a, b, paper);
            p.Rect(0, floor - 4, w, 1, paper);
            p.Rect(0, floor - 3, w, 2, PixInk.Of(strip));
            p.Rect(0, floor - 1, w, 1, PixInk.Tinte);
            // Boden: Dielen, im Großraum glatt
            int board = PixInk.Of(ground, -1);
            p.Rect(0, floor, w, h - floor, PixInk.Of(ground));
            if (r.You || !r.Group.Hall)
                for (int j = floor + 3; j < h; j += 4)
                {
                    p.Rect(0, j, w, 1, board);
                    for (int i = (j - floor) % 8 != 0 ? 9 : 21; i < w; i += 24) p.Rect(i, j - 3, 1, 3, board);
                }
            p.Rect(0, floor, w, 1, PixInk.Of(ground, 1));

            // Deko, die stillhält
            int n = r.Desks.Count;
            if (r.You)
            {
                if (w > 101) { p.Sprite(bild, w - Edge(r) - 23 - 24, 14, fixedInk); if (party != PixFest.Xmas) Plant(p, 1, by); }
                if (party == PixFest.Nye)   // Konfetti auf dem Boden
                    for (int i = 0; i < 16; i++) p.Set(15 + Dice(i, 5) % (w - 62), floor + 2 + Dice(i, 9) % (h - floor - 3), flagInk[i % flagInk.Length]);
            }
            else if (r.Main)
            {
                p.Sprite(tafel, SeatAt(r, 0) + 12, 12, fixedInk);
                for (int i = 1; i < n - 1; i++)
                {
                    int m = Between(r, i);
                    if (SeatAt(r, i + 1) - SeatAt(r, i) > 34) Plant(p, m - 6, by);
                    else if (i % 2 == 0) p.Sprite(bild, m - 6, 13, fixedInk);
                }
            }
            else
                for (int i = 0; i < n - 1; i++)
                {
                    int m = Between(r, i), what = Hanging(r, i);
                    if (what == 1) p.Sprite(regal, m - 7, 12, fixedInk);
                    if (what == 2) p.Sprite(bild, m - 6, 13, fixedInk);
                    if (Tight(r) || i == 0 && Cooler(r)) continue;
                    if (i % 2 == 1) p.Sprite(kaktus, m - 4, by - 12, fixedInk); else Plant(p, m - 6, by);
                }
            if (party == PixFest.Halloween) p.Sprite(netz, w - 12, 0, fixedInk);
            for (int l = 0; l < lamps; l++) p.Sprite(lampe, LampAt(r, l) - 4, 0, fixedInk);
            Hang(r, lamps);
            DrawSign(p, r, 0, 0);
        }

        // ---------------- Festschmuck ----------------
        // Alles hängt an party (0 = nichts), show und frame. Bei Calm stehen show und frame still, damit steht auch der Schmuck still.
        static readonly PixSprite tanne = S("tanne"), tanneKlein = S("tanneKlein"), tanneMini = S("tanneMini"), geschenk = S("geschenk"), geschenkKlein = S("geschenkKlein"), sekt = S("sekt"),
            flasche = S("flasche"), kuerbis = S("kuerbis"), fledermaus1 = S("fledermaus1"), fledermaus2 = S("fledermaus2"), netz = S("netz"),
            katzeNikolaus = S("katzeNikolaus"), katzeParty = S("katzeParty"), katzeHexe = S("katzeHexe");
        static readonly int[] lightInk = { PixInk.Rot, PixInk.Gelb, PixInk.Gruen, PixInk.Himmel }, spookInk = { PixInk.Orange, PixInk.Violett },
            flagInk = { PixInk.Gelb, PixInk.Rosa, PixInk.Himmel, PixInk.Gruen, PixInk.Orange }, rocketInk = { PixInk.Gelb, PixInk.Rosa, PixInk.Himmel, PixInk.Gruen, PixInk.Orange };
        // Kugeln am Baum: Lage im Bild
        static readonly int[] ballX = { 9, 12, 6, 10, 14, 5, 9, 3, 14, 8 }, ballY = { 6, 10, 10, 13, 15, 15, 17, 20, 20, 20 }, smallX = { 6, 5, 8, 4, 8, 6 }, smallY = { 4, 6, 7, 9, 9, 8 }, miniX = { 3, 2, 4, 5 }, miniY = { 3, 5, 5, 6 };
        static readonly int[] drift = { 1, 2, 2, 1, 1, 1, 2, 3, 2, 1, 1, 2, 1, 1, 1, 2, 2 };

        /// <summary>Gestreute, aber immer gleiche Zahl.</summary>
        static int Dice(int a, int b)
        {
            uint h = unchecked((uint)(a * 374761393 + b * 668265263));
            h = unchecked((h ^ h >> 13) * 1274126177);
            return (int)((h ^ h >> 16) & 0xFFFF);
        }

        /// <summary>Lichter wechseln ruhig: Alle 0,7 Sekunden ist ein anderes Drittel dunkler.</summary>
        int Lit(int color, int i) => (i + (int)Math.Floor(show / .7)) % 3 != 0 ? color : PixInk.Dark(color);

        /// <summary>Topfpflanze; an Weihnachten ein Bäumchen, an Halloween ein Kürbis.</summary>
        void Plant(PixBuffer p, int x, int bottom)
        {
            if (party == PixFest.Xmas) p.Sprite(tanneKlein, x, bottom - 15, fixedInk);
            else if (party == PixFest.Halloween) p.Sprite(kuerbis, x, bottom - 11, fixedInk);
            else p.Sprite(pflanze, x, bottom - 13, fixedInk);
        }

        /// <summary>Weg der Girlande einmal ausrechnen: unter dem Namensschild entlang, danach in Bögen von Lampe zu Lampe.</summary>
        void Hang(Room r, int lamps)
        {
            r.Wire.Clear();
            if (party < PixFest.Xmas) return;
            int end = Math.Min(r.W, r.SignW + 14);
            void Arc(int a, int b, int y, int sag)
            {
                for (int i = a; i < b; i++)
                {
                    double u = (i - a + .5) / (b - a);
                    r.Wire.Add((byte)(y + Round(4 * sag * u * (1 - u))));
                }
            }
            int n = Math.Max(1, Round(end / 26.0));
            for (int i = 0; i < n; i++) Arc(end * i / n, end * (i + 1) / n, 9, 2);
            int from = end;
            for (int l = 0; l <= lamps; l++)
            {
                int to = l < lamps ? LampAt(r, l) : r.W;
                if (to - from < 7 && l < lamps) continue;
                if (to - from > 38) { int mid = from + to >> 1; Arc(from, mid, 1, 3); from = mid; }
                if (to > from) Arc(from, to, 1, Math.Min(4, (to - from) / 6));
                from = Math.Max(from, to);
            }
        }

        bool NearLamp(Room r, int x)
        {
            int lamps = r.You ? 1 : r.Desks.Count - 1;
            for (int l = 0; l < lamps; l++) if (Math.Abs(LampAt(r, l) - x) < 6) return true;
            return false;
        }

        /// <summary>Lichterkette bzw. Wimpel an die Wand hängen.</summary>
        void DrawGarland(PixBuffer p, Room r)
        {
            int n = r.Wire.Count, sign = r.SignW + 14;
            int wire = party == PixFest.Xmas ? PixInk.Blatt : party == PixFest.Nye ? PixInk.Hell : PixInk.Schiefer;
            for (int i = 0; i < n; i++) if (i < sign || !NearLamp(r, i)) p.Set(r.X + i, r.Y + r.Wire[i], wire);
            for (int i = 3, k = 0; i < n - 3; i += 6, k++)
            {
                if (i >= sign - 2 && (i < sign + 2 || NearLamp(r, i))) continue;
                int x = r.X + i, y = r.Y + r.Wire[i] + 1;
                if (party == PixFest.Nye)
                {
                    int c = flagInk[k % flagInk.Length];
                    p.Rect(x - 1, y, 4, 1, c);
                    p.Rect(x, y + 1, 2, 2, c);
                }
                else p.Rect(x, y, 2, 2, party == PixFest.Xmas ? Lit(lightInk[k % 4], k) : Lit(spookInk[k & 1], k));
            }
        }

        /// <summary>Was an Festen in deinem Büro steht: Baum mit Geschenken bzw. Kürbis, dazu die Mütze der Katze.</summary>
        void DrawMyFeast(PixBuffer p, Room r, bool up)
        {
            int cx = r.X + 18 + (up ? 1 : 0), cy = r.Y + (up ? 17 : 18);
            if (party == PixFest.Xmas) p.Sprite(katzeNikolaus, cx, cy, fixedInk);
            else if (party == PixFest.Nye) p.Sprite(katzeParty, cx, cy, fixedInk);
            else if (party == PixFest.Halloween) p.Sprite(katzeHexe, cx, cy, fixedInk);
            if (party == PixFest.Xmas) DrawTree(p, r.X, r.By + 1);
        }

        void DrawTree(PixBuffer p, int x, int bottom)
        {
            int y = bottom - tanne.H;
            p.Sprite(tanne, x, y, fixedInk);
            for (int i = 0; i < ballX.Length; i++) p.Rect(x + ballX[i], y + ballY[i], 2, 2, Lit(lightInk[(i * 3 + 1) % 4], i));
            p.Sprite(geschenk, x + 15, bottom - 6, fixedInk);
            p.Sprite(geschenkKlein, x + 25, bottom - 4, fixedInk);
        }

        void SmallLights(PixBuffer p, int x, int y, int[] lx, int[] ly)
        {
            for (int i = 0; i < lx.Length; i++) p.Set(x + lx[i], y + ly[i], Lit(lightInk[i % 2 == 0 ? 0 : 1], i));
        }

        /// <summary>Am Tag eine Schneewolke statt Sonne und Schönwetterwolken.</summary>
        void DrawSnowCloud(PixBuffer p, int X, int Y, int B, int nr)
        {
            int way = (int)(show * .5) + nr * 9;
            for (int i = 0; i < B; i++)
            {
                int d = drift[(i + way) % drift.Length];
                p.Rect(X + i, Y, 1, d + 1, PixInk.Hell);
                p.Set(X + i, Y + d, PixInk.Grau);
            }
        }

        /// <summary>Schnee vor dem Fenster: weiße Dächer, eine Schneewehe auf dem Fensterbrett und ruhig fallende Flocken.</summary>
        void DrawSnow(PixBuffer p, int X, int Y, int B, int H, int nr)
        {
            for (int i = 0; i < B; i++)
            {
                int k = skyline[(i + nr * 5) % 27], d = drift[(i + nr * 4) % drift.Length];
                if (i == 0 || i == B - 1) d = Math.Max(d, 2);
                if (k > d + 1) p.Set(X + i, Y + H - k + 1, PixInk.Weiss);
                p.Rect(X + i, Y + H - d, 1, d, PixInk.Weiss);
                if (d > 1) p.Set(X + i, Y + H - 1, PixInk.Hell);
            }
            int n = B / 3 + 1, fall = H + 2;
            for (int i = 0; i < n; i++)
            {
                double way = show * (3.2 + i % 3) + Dice(nr, i) % 97;
                int round = (int)(way / fall), y = (int)way % fall - 1, x = (Dice(nr * 31 + i, round) + ((y + i) % 4 < 2 ? 1 : 0)) % B;
                if (y >= 0 && y < H) p.Set(X + x, Y + y, i % 3 == 1 ? PixInk.Hell : PixInk.Weiss);
            }
        }

        static readonly int[] ringX = { 0, 1, 2, 1, 0, -1, -2, -1 }, ringY = { -2, -1, 0, 1, 2, 1, 0, -1 };
        static readonly int[] wideX = { 0, 2, 3, 4, 3, 2, 0, -2, -3, -4, -3, -2 }, wideY = { -4, -3, -2, 0, 2, 3, 4, 3, 2, 0, -2, -3 };

        /// <summary>Feuerwerk nach Mitternacht: Rakete steigt, platzt, fällt. In großen Fenstern zwei im Wechsel.</summary>
        void DrawRockets(PixBuffer p, int X, int Y, int B, int H, int nr)
        {
            void Dot(int x, int y, int c) { if (x >= 0 && y >= 0 && x < B && y < H) p.Set(X + x, Y + y, c); }
            for (int k = 0; k < (B > 14 ? 2 : 1); k++)
            {
                double time = show / 2.4 + k * .5 + nr * .37;
                int round = (int)Math.Floor(time), dice = Dice(nr * 7 + k, round), left = B > 14 ? k * (B >> 1) : 0, room = B > 14 ? B >> 1 : B;
                int cx = left + 3 + dice % Math.Max(1, room - 5), cy = 3 + (dice >> 5) % 3, c = rocketInk[(dice >> 8) % rocketInk.Length];
                double u = (time - round) * 2.4;
                if (u < .6)
                {
                    int y = H - 2 - (int)((H - 2 - cy) * u / .6);
                    Dot(cx, y, PixInk.Weiss);
                    Dot(cx, y + 1, PixInk.Gelb);
                    Dot(cx, y + 2, PixInk.Orange);
                }
                else if (u < .8) for (int i = -1; i < 2; i++) { Dot(cx + i, cy, PixInk.Weiss); Dot(cx, cy + i, PixInk.Weiss); }
                else if (u < 1.1) { Dot(cx, cy, PixInk.Weiss); for (int i = 0; i < 8; i++) Dot(cx + ringX[i], cy + ringY[i], c); }
                else if (u < 1.75)
                {
                    for (int i = 0; i < 8; i += 2) Dot(cx + ringX[i], cy + ringY[i], PixInk.Weiss);
                    for (int i = 0; i < 12; i++) Dot(cx + wideX[i], cy + wideY[i], c);
                }
                else if (u < 2.15) for (int i = 0; i < 12; i += 2) Dot(cx + wideX[i], cy + wideY[i] + 1, PixInk.Dark(c));
            }
        }

        /// <summary>Eine Fledermaus zieht am Fenster vorbei.</summary>
        void DrawBat(PixBuffer p, int X, int Y, int B, int H, int nr)
        {
            var old = p.ClipBox;
            p.Clip(Math.Max(X, old.X0), Math.Max(Y, old.Y0), Math.Min(X + B, old.X1), Math.Min(Y + H, old.Y1));
            int x = Round(show * 7 + nr * 23) % (B + 30) - 10;
            p.Sprite((int)Math.Floor(show * 4) % 2 != 0 ? fledermaus1 : fledermaus2, X + x, Y + 1 + (x + 20) / 6 % 3, fixedInk);
            p.ClipBox = old;
        }

        static int Edge(Room r) => r.W == YouW ? Rim : 0;
        static int LampAt(Room r, int i) => r.You ? r.W - Edge(r) - 62 : SeatAt(r, i + 1);
        static int Between(Room r, int i) => Round((SeatAt(r, i) + SeatAt(r, i + 1)) / 2.0);
        static bool Tight(Room r) => SeatAt(r, 1) - SeatAt(r, 0) < 32;
        static bool Cooler(Room r) => r.Group.Floors[0] == r;
        /// <summary>Was zwischen zwei Tischen an der Wand hängt: 0 Fenster, 1 Regal, 2 Bild. Jedes Stockwerk etwas anders.</summary>
        static int Hanging(Room r, int i) => hangings[(i + (r.Group.Floors[0] == r ? 0 : 3)) % 4];
        static readonly int[] hangings = { 0, 1, 0, 2 };

        static void DrawSign(PixBuffer p, Room r, int x, int y)
        {
            int w = r.SignW;
            p.Rect(x + 2, y, w + 11, 9, PixInk.Tinte);
            p.Rect(x + 1, y, 1, 8, PixInk.Tinte);
            p.Rect(x + w + 13, y, 1, 8, PixInk.Tinte);
            p.Rect(x + 4, y + 3, 3, 3, r.You ? PixInk.Gelb : PixInk.Of(r.Group.Tint));
            p.Text(r.Sign, x + 9, y + 1, PixInk.Weiss);
        }

        static readonly int[] bars = { 3, 5, 4, 7 };

        void DrawRoom(PixBuffer p, Room r)
        {
            if (r.Dirty) PaintBack(r);
            ClipTo(p, r);
            p.Blit(r.Back, r.X, r.Y);
            int x = r.X, y = r.Y, n = r.Desks.Count;
            if (r.You)
            {
                int fx = x + 5;
                DrawWindow(p, fx, y + 12, 30, 15, 0);
                p.Rect(fx - 1, y + 27, 32, 1, PixInk.Eiche);
                p.Rect(fx - 1, y + 28, 32, 1, PixInk.Tinte);
                bool up = figs.Count > 0 && (int)Math.Floor(show * 1.2) % 2 != 0;
                p.Sprite(up ? katze1 : katze2, fx + 13, y + 19, fixedInk);
                if (party > PixFest.Winter) DrawMyFeast(p, r, up);
                if (figs.Count == 0) { int q = calm ? 10 : frame % 30; if (q < 24) p.Sprite(zz, fx + 25 + (q >> 3), y + 15 - (q >> 2), fixedInk); }
                DrawClock(p, DeskX + 11, y + 11);
            }
            else if (r.Main)
            {
                int c = x + SeatAt(r, 0) + 20;
                for (int i = 0; i < 4; i++)
                {
                    int k = Math.Min(bars[i], (int)Math.Floor((show * 2 + i) % 14));
                    p.Rect(c - 5 + i * 3, y + 22 - k, 2, k, i == 3 ? PixInk.Of(r.Group.Tint) : PixInk.Schiefer);
                }
                for (int i = 1; i < n - 1; i++)
                {
                    int m = x + Between(r, i);
                    if (SeatAt(r, i + 1) - SeatAt(r, i) > 34) DrawWindow(p, m - 11, y + 12, 22, 14, i);
                    else if (i % 2 == 1) DrawWindow(p, m - 7, y + 12, 15, 14, i);
                }
            }
            else
            {
                int w = Tight(r) ? 15 : 22;
                for (int i = 0; i < n - 1; i++) if (Hanging(r, i) == 0) DrawWindow(p, x + Between(r, i) - (w >> 1), y + 12, w, 14, i);
                if (!Tight(r) && Cooler(r)) p.Sprite(wasser, x + Between(r, 0) - 4, r.By - 17, fixedInk);
            }
            if (r.Wire.Count > 0) DrawGarland(p, r);
        }

        static readonly int[] skyline = { 3, 3, 3, 4, 4, 4, 4, 2, 2, 2, 5, 5, 5, 3, 3, 3, 3, 2, 2, 4, 4, 4, 3, 3, 3, 5, 5 };

        /// <summary>Fenster mit echtem Himmel: Mond und Sterne in der Nacht, Sonne und Wolken am Tag.</summary>
        void DrawWindow(PixBuffer p, int x, int y, int w, int h, int nr)
        {
            bool day = clock >= 8 && clock < 16.5, dusk = !day && clock >= 6.5 && clock < 18;
            bool snows = party == PixFest.Winter || party == PixFest.Xmas, rockets = party == PixFest.Nye && clock < 5;
            int glow = party == PixFest.Halloween ? PixInk.Violett : rockets ? PixInk.Schiefer : PixInk.Blau;
            p.Rect(x, y, w, h, PixInk.Tinte);
            p.Rect(x + 1, y + 1, w - 2, h - 2, PixInk.Hell);
            p.Rect(x + 1, y + h - 2, w - 2, 1, PixInk.Grau);
            int X = x + 2, Y = y + 2, B = w - 4, H = h - 4;
            if (day) p.Rect(X, Y, B, H, PixInk.Himmel);
            else
                for (int j = 0; j < H; j++)
                {
                    double v = dusk ? (double)j / H * 1.2 : ((double)j / H - .35) * 2.4;
                    for (int i = 0; i < B; i++) p.Set(X + i, Y + j, dusk ? p.Mix(PixInk.Violett, PixInk.Orange, v, X + i, Y + j) : p.Mix(PixInk.Nacht, glow, v, X + i, Y + j));
                }
            double part = day ? (clock - 8) / 8.5 : (clock + 24 - 18) % 24 / 13;
            int gx = X + Round(part * (B - 5)), gy = Y + 1 + Round(Math.Abs(part - .5) * 4);
            if (day && snows) DrawSnowCloud(p, X, Y, B, nr);
            else if (day)
            {
                p.Rect(gx, gy + 1, 5, 3, PixInk.Gelb);
                p.Rect(gx + 1, gy, 3, 5, PixInk.Gelb);
                int cloud = Round(show * 1.5 + nr * 9) % (B + 8) - 7;
                for (int i = 0; i < 7; i++)
                {
                    if (i < 4 && cloud + 1 + i >= 0 && cloud + 1 + i < B) p.Set(X + cloud + 1 + i, Y + 5, PixInk.Weiss);
                    if (cloud + i >= 0 && cloud + i < B) p.Set(X + cloud + i, Y + 6, PixInk.Weiss);
                }
            }
            else if (!dusk && !rockets && !snows)   // bei Schnee und Feuerwerk bleibt der Himmel frei
            {
                for (int i = 0; i < 5; i++)
                {
                    int a = i == 0 ? 1 : i == 1 ? B - 3 : i == 2 ? B >> 1 : i == 3 ? 3 : B - 7, b = i == 0 ? 1 : i == 1 ? 3 : i == 2 ? 0 : i == 3 ? 4 : 5;
                    if ((frame + i * 7) % 23 > 2 && a >= 0) p.Set(X + a, Y + b, i % 2 != 0 ? PixInk.Hell : PixInk.Weiss);
                }
                p.Rect(gx + 1, gy, 3, 1, PixInk.Sand);
                p.Rect(gx, gy + 1, 5, 3, PixInk.Sand);
                p.Rect(gx + 1, gy + 4, 3, 1, PixInk.Sand);
                p.Set(gx + 1, gy + 2, PixInk.Eiche);
                p.Set(gx + 3, gy + 1, PixInk.Eiche);
            }
            if (rockets) DrawRockets(p, X, Y, B, H, nr);
            // Häuser gegenüber, einzelne Lichter
            for (int i = 0; i < B; i++)
            {
                int k = skyline[(i + nr * 5) % 27];
                p.Rect(X + i, Y + H - k + 1, 1, k - 1, PixInk.Tinte);
                if (!day && (i * 7 + nr) % 5 == 1 && k > 2) p.Set(X + i, Y + H - k + 2, (i + nr) % 3 != 0 ? PixInk.Gelb : PixInk.Eiche);
            }
            if (snows) DrawSnow(p, X, Y, B, H, nr);
            else if (party == PixFest.Halloween) DrawBat(p, X, Y, B, H, nr);
            if (w > 18) p.Rect(x + (w >> 1), y + 1, 1, h - 2, PixInk.Hell);
        }

        static readonly int[] handX = { 0, 1, 1, 1, 0, -1, -1, -1 }, handY = { -1, -1, 0, 1, 1, 1, 0, -1 };

        void DrawClock(PixBuffer p, int x, int y)
        {
            p.Sprite(uhr, x, y, fixedInk);
            int a = Round(clock % 12 / 12 * 8) % 8, b = Round(clock % 1 * 8) % 8;
            for (int i = 1; i < 4; i++) p.Set(x + 5 + handX[b] * i, y + 5 + handY[b] * i, PixInk.Schiefer);
            for (int i = 1; i < 3; i++) p.Set(x + 5 + handX[a] * i, y + 5 + handY[a] * i, PixInk.Rot);
        }

        // ---------------- Aufzug und Türen ----------------
        void DrawShaft(PixBuffer p)
        {
            int y = Round(lift.Y), h = p.H;
            p.Rect(0, 0, Shaft, h, PixInk.Nacht);
            for (int j = 0; j < h; j += 6) { p.Rect(0, j, 2, 1, PixInk.Schiefer); p.Rect(Shaft - 2, j, 2, 1, PixInk.Schiefer); }
            p.Rect(2, 0, 1, h, PixInk.Tinte);
            p.Rect(Shaft - 3, 0, 1, h, PixInk.Tinte);
            for (int j = 0; j < y - 30; j++)
            {
                bool light = (j + y) % 4 < 2;
                p.Set(9, j, light ? PixInk.Grau : PixInk.Schiefer);
                p.Set(11, j, light ? PixInk.Schiefer : PixInk.Grau);
            }
            p.Rect(1, y - 31, 18, 31, PixInk.Tinte);
            p.Rect(2, y - 30, 16, 28, PixInk.Holz);
            for (int i = 4; i < 17; i += 4) p.Rect(i, y - 27, 1, 21, PixInk.Braun);
            p.Rect(2, y - 30, 16, 2, PixInk.Orange);
            p.Rect(5, y - 28, 10, 1, PixInk.Gelb);
            p.Rect(2, y - 7, 16, 1, PixInk.Eiche);
            p.Rect(2, y - 2, 16, 1, PixInk.Grau);
            p.Rect(8, y - 33, 5, 2, PixInk.Grau);
            foreach (var r in rooms)
            {
                p.Clip(0, r.From, Shaft + 1, r.To);
                p.Rect(0, r.Y + r.H, Shaft, 2, PixInk.Tinte);
                p.Rect(Shaft, r.Y, 1, r.H, PixInk.Schiefer);
                p.Rect(Shaft, r.Fy - 26, 1, 27, PixInk.Nacht);
                p.Rect(0, r.Fy - 32, 3, 3, Math.Abs(y - r.Y - r.H) < 2 ? PixInk.Gruen : PixInk.Wein);
            }
            p.NoClip();
        }

        void DrawGrille(PixBuffer p)
        {
            int y = Round(lift.Y);
            for (int k = 0; k < 6; k++)
                p.Rect(k < 3 ? 3 + Round(k * 3 * (1 - lift.Door)) : 16 - Round((5 - k) * 3 * (1 - lift.Door)), y - 27, 1, 25, PixInk.Sand);
            if (lift.Door >= .5) return;
            p.Rect(3, y - 17, 14, 1, PixInk.Eiche);
            p.Rect(3, y - 9, 14, 1, PixInk.Eiche);
        }

        void DrawDoors(PixBuffer p)
        {
            for (int i = 0; i < rooms.Count - 1; i++)
            {
                var r = rooms[i];
                if (r.Open < .3) continue;
                int x = r.X + r.W, y = r.Fy - 27;
                p.Rect(x - 2, y, 6, 30, PixInk.Tinte);
                p.Rect(x - 1, y + 1, 4, 27, PixInk.Nacht);
                p.Rect(x - 3, y - 1, 8, 1, PixInk.Eiche);
                p.Rect(x - 3, y, 1, 30, PixInk.Holz);
                p.Rect(x + 4, y, 1, 30, PixInk.Holz);
                p.Rect(x - 2, r.Fy, 6, 2, PixInk.Schiefer);
            }
        }

        // ---------------- Möbel ----------------
        void DrawDesk(PixBuffer p, Room r, Desk d)
        {
            var a = d.Owner;
            bool b = d.Boss, on = a != null && a.Sit && a.Behind == d && a.Works;
            int x = d.X, y = r.By, t = y - (b ? 13 : 11), look = a?.Look.Look ?? 0, n = frame + look * 5;
            p.Sprite(b ? bossTisch : tisch, x - (b ? 17 : 12), t, fixedInk);
            if (a != null)
            {
                p.Sprite(laptop, x - 5, t - 6, on ? fixedInk : laptopOff);
                if (on)
                {
                    int f = flicker[(n >> 1) % 8];
                    p.Rect(x - 4, t - 6, 8, 1, screen[f]);
                    if (f != 2) { p.Set(x - 6, t - 7, PixInk.Himmel); p.Set(x + 5, t - 7, PixInk.Himmel); }
                }
            }
            else p.Sprite(laptopZu, x - 5, t - 2, fixedInk);
            if (b)
            {
                p.Text("BOSS", x - 10, t + 4, PixInk.Braun);
                for (int i = 0; i < Math.Min(6, d.Papers); i++)
                {
                    p.Rect(x + 7, t - 1 - i * 2, 8, 1, PixInk.Weiss);
                    p.Rect(x + 7, t - 2 - i * 2, 8, 1, PixInk.Grau);
                }
                if (party == PixFest.Xmas) { p.Sprite(tanneMini, x - 16, t - 9, fixedInk); SmallLights(p, x - 16, t - 9, miniX, miniY); }
                return;
            }
            if (a == null) return;
            if (party == PixFest.Nye)
            {
                p.Sprite(sekt, x + 7, t - 7, fixedInk);
                p.Set(x + 8 + (n >> 3 & 1), t - 6 + (n >> 2) % 3, PixInk.Weiss);
            }
            else p.Sprite(tasse, x + 6, t - 4, cups[look % 4]);
            if (on && party != PixFest.Nye)
            {
                int s = n >> 2 & 1;
                p.Set(x + 7 + s, t - 6, PixInk.Hell);
                p.Set(x + 8 - s, t - 8, PixInk.Grau);
            }
            p.Text(d.Label, x - (d.LabelW >> 1), r.Fy - 7, a.Works ? PixInk.Weiss : PixInk.Grau, int.MaxValue, PixInk.Tinte);
        }

        void DrawMyDesk(PixBuffer p, Room r)
        {
            int x = DeskX, t = r.By - 14;
            p.Sprite(chefsessel, x - 11, t - 15, fixedInk);
            if (PixFest.Hat(party)) PixFest.DrawHat(p, party, myLook, x - 8, t - 16, 1, false);   // für dich liegt auch eine bereit
            p.Sprite(deinTisch, x - 20, t, fixedInk);
            p.Sprite(laptop, x - 5, t - 6, laptopYou);
            if (party == PixFest.Nye)
            {
                p.Sprite(flasche, x - 16, t - 11, fixedInk);
                p.Sprite(sekt, x + 10, t - 7, fixedInk);
            }
            else
            {
                p.Sprite(kaktus, x - 18, t - 12, fixedInk);
                p.Sprite(tasse, x + 9, t - 4, cupYou);
            }
            p.Text("DU", x - 4, t + 5, PixInk.Braun);
        }

        static readonly PixLook myLook = new PixLook();
        static readonly int[] boardLine = { 8, 6, 9 };

        /// <summary>Tafel beim Präsentieren, sonst das Schild über der Schlange.</summary>
        void DrawQueue(PixBuffer p)
        {
            var r = you;
            int desk = DeskX, x = desk - 59, n = queue.Count;
            if (board >= 0)
            {
                if (board < .2 && !calm) p.Sprite(puff1, x - 6, r.Fy - 18, fixedInk);
                else
                {
                    int y = r.Fy - 23, k = calm ? 9 : (int)Math.Floor((board - .4) / .5), lines = Clamp(presenting?.P.Done?.Count ?? 0, 1, 3);
                    p.Sprite(flip, x - 12, y, fixedInk);
                    for (int i = 0; i < lines && i <= k; i++)
                    {
                        p.Sprite(haken, x - 8, y + 5 + i * 4, fixedInk, fromRow: 1);
                        p.Rect(x - 1, y + 7 + i * 4, boardLine[i], 1, PixInk.Grau);
                    }
                }
            }
            if (presenting != null || n == 0 && figs.Count > 0) return;
            if (n != queueCount) { queueCount = n; queueText = n == 0 ? "Alles ruhig" : n == 1 ? "1 wartet" : n + " warten"; }
            int w = PixFont.Width(queueText) + 8, top = r.Y + 13, ink = n == 0 ? PixInk.Himmel : PixInk.Gruen;
            int left = Clamp(desk - 30 - (Math.Max(1, n) - 1) * 7 - (w >> 1), r.X + 2, desk - 12 - w);
            for (int k = 0; k < 2; k++)
            {
                int s = k == 0 ? left + 4 : left + w - 5, o = s < r.X + r.SignW + 14 ? r.Y + 9 : r.Y;
                p.Rect(s, o, 1, top - o, PixInk.Grau);
            }
            p.Kasten(left, top, w, 13, PixInk.Tinte, PixInk.Tinte);
            p.Frame(left + 1, top + 1, w - 2, 11, n == 0 ? PixInk.Blau : frame % 10 < 6 ? PixInk.Gruen : PixInk.Blatt);
            p.Text(queueText, left + 4, top + 3, ink);
        }

        // ---------------- Figuren ----------------
        /// <summary>Kopf allein, auch für Leiste und Dialogkasten. dir = Blickrichtung, shut = Augen zu, open = Mund auf, glad = lächelt.</summary>
        internal static void DrawHead(PixBuffer p, PixLook look, int x, int y, int s, int dir = 0, bool shut = false, bool open = false, bool glad = false, bool dark = false, int fest = 0)
        {
            var l = PixelData.Aussehen[look.Look];
            var map = look.Colors(false, dark);
            bool skin = look.DarkSkin;
            int D(int c) => dark ? PixInk.Dark(c) : c;
            void Px(int i, int j, int w, int h, int c) => p.Rect(x + i * s, y + j * s, w * s, h * s, D(c));
            p.Sprite(kopf, x, y, map, false, s);
            if (l.Plus == "brille") p.Sprite(brille, x + dir * s, y, map, false, s);
            if (shut)
            {
                Px(4 + dir, 7, 2, 1, skin ? PixInk.Tinte : PixInk.Braun);
                Px(10 + dir, 7, 2, 1, skin ? PixInk.Tinte : PixInk.Braun);
            }
            else
            {
                Px(5 + dir, 6, 1, 2, PixInk.Tinte);
                Px(10 + dir, 6, 1, 2, PixInk.Tinte);
                if (skin && l.Plus != "brille") { Px(4 + dir, 6, 1, 2, PixInk.Weiss); Px(9 + dir, 6, 1, 2, PixInk.Weiss); }
            }
            int mouth = skin ? PixInk.Braun : PixInk.Holz;
            if (open) Px(7 + dir, 9, 2, 2, skin ? PixInk.Braun : PixInk.Wein);
            else
            {
                Px(7 + dir, 10, 2, 1, mouth);
                if (glad) { Px(6 + dir, 9, 1, 1, mouth); Px(9 + dir, 9, 1, 1, mouth); }
            }
            if (!skin)
            {
                int cheek = look.Haut == "hautA" ? PixInk.Rosa : PixInk.Orange;
                Px(4, 9, 1, 1, cheek);
                Px(11, 9, 1, 1, cheek);
            }
            bool hat = PixFest.Hat(fest);
            if (hat && l.Frisur == "haarKappe") p.Sprite(haarKurz, x, y, map, false, s, PixFest.HairFrom(fest));   // die Kappe nimmt er so lange ab
            else p.Sprite(look.Hair, x, y - l.Hoch * s, map, false, s, hat ? PixFest.HairFrom(fest) + l.Hoch : 0);
            if (l.Plus != null && l.Plus != "brille") p.Sprite(PixSprite.Of(l.Plus), x, y, map, false, s, hat ? PixFest.HairFrom(fest) : 0);
            if (hat) PixFest.DrawHat(p, fest, look, x, y, s, dark);
        }
        static readonly PixSprite kopf = S("kopf"), brille = S("brille"), haarKurz = S("haarKurz");

        void DrawFig(PixBuffer p, Fig a, bool dark = false)
        {
            int s = a.Big, f = (int)Math.Floor(a.Ph * 9), n = calm ? 10 : (int)Math.Floor(a.Ph * Fps), st = f % 4;
            bool walk = a.Moving && !a.Sit, odd = walk && st % 2 != 0, work = a.Sit && a.Works, rest = a.Sit && a.Rests, boss = a.Look.Boss && !a.Worker;
            bool shows = a.Goal == Goal.Queue || a.Goal == Goal.Stage;
            int high = PixelData.Aussehen[a.Look.Look].Hoch, ax = Round(a.X), ay = Round(a.Y);
            int X = ax - 8 * s, Y = ay - 23 * s - (odd ? 1 : 0);
            if (s == 2 && (high > 0 || PixFest.Hat(party))) Y += 3;   // Platz für Dutt, Kappe oder Mütze
            if (a.Sit) Y += rest || a.Nod > 0 && (int)Math.Floor(a.Nod * 8) % 2 != 0 ? 1 : 0;
            var old = p.ClipBox;
            if (a.InCab) { int c = Round(lift.Y); p.Clip(2, c - 30, 18, c - 2); }
            p.Dicht = a.Fade;
            var map = a.Look.Colors(boss, dark);
            void K(PixSprite q, int dx, int dy, bool flip = false) => p.Sprite(q, X + dx * s, Y + dy * s, map, flip, s);
            void Right(PixSprite q, int dx, int dy) => K(q, 16 - dx - q.W, dy, true);

            if (!a.Sit)
                for (int i = -7; i < 7; i++)
                    for (int j = 0; j < 2; j++)
                        if ((i + j) % 2 != 0 && Math.Abs(i) < 7 - j * 2) p.Rect(ax + i * s, ay + j * s, s, s, PixInk.Tinte);
            const int by = 13;   // Rumpf beginnt unter dem Kopf
            if (!a.Sit) K(walk ? schritte[st] : steht, 0, by + 6, a.Dir < 0);
            K(boss ? rumpfBoss : rumpf, 0, by);
            if (work)
            {
                bool q = n % 12 < 9 && n % 2 != 0;
                K(tippt, 0, by + 1 + (q ? 1 : 0));
                Right(tippt, 0, by + 1 + (q ? 0 : 1));
            }
            else if (a.Sit) { K(tippt, 0, by + 2); Right(tippt, 0, by + 2); }
            else if (a.Talk && !dark) K(arm, 1, by);
            else if (a.Talk) { K(arm, 1, by); Right(arm, 1, by); }
            else if (a.Pointing || a.Paper) Right(arm, 1, by);
            else if (shows)
            {
                K(arm, 1, by);
                Right(arm, 1, by);
                K(zeugnis, 4, by + 1);
                int skin = PixInk.Of(a.Look.Haut);
                p.Rect(X + 4 * s, Y + (by + 5) * s, s, 2 * s, skin);
                p.Rect(X + 11 * s, Y + (by + 5) * s, s, 2 * s, skin);
            }
            else
            {
                int v = !walk ? 0 : st == 0 ? 1 : st == 2 ? -1 : 0;
                K(arm, 1 + (v > 0 ? 1 : 0), by - Math.Max(0, v));
                Right(arm, 1 + (v < 0 ? 1 : 0), by - Math.Max(0, -v));
            }
            DrawHead(p, a.Look, X, Y, s, a.Sit ? (work && n % 60 < 8 ? 1 : 0) : a.Dir, rest || n % 44 < 2,
                a.Talk && !dark && !calm && a.Say > .5 && a.Say < 2.4 && n % 4 < 2, shows || a.Rests, dark, party);
            if (party == PixFest.Winter) PixFest.DrawScarf(p, a.Look, X, Y, s, dark);
            if (a.Talk && !dark) K(n % 6 < 3 ? winkt1 : winkt2, 11, by - 8);
            if (a.Pointing) K(zeigt, -5, by + (n % 8 < 4 ? 1 : 0), true);
            if (a.Paper) { K(zeigt, -4, by + 2, true); K(zeugnis, -10, by - 1); }
            if (rest) { int q = n % 24; if (q < 20) p.Sprite(zz, X + 14 + (q >> 3), Y - 1 - (q >> 2), fixedInk); }
            p.Dicht = 1;
            p.ClipBox = old;
        }

        // ---------------- Sprechblase: erst ein „!“, dann tippt sich der Text ----------------
        const double Pop = .55, Speed = 24, Hold = 2.6;   // „!“ zeigen · Zeichen pro Sekunde · stehen lassen, bevor umgeblättert wird

        static void Wrap(Fig a)
        {
            var r = a.Desk.Room;
            int max = r.W - 51 - Shift(r);
            if (a.LinesMax == max) return;
            a.LinesMax = max;
            // Fragen mehrere, steht der Name dabei
            a.Heading = r.Askers.Count > 1 ? PixText.Short(a.Name, max) : null;
            a.LinesPer = (r.H - r.Deep - 11 - (a.Heading != null ? 9 : 0)) / 9;
            a.Lines = PixFont.Wrap(a.Ask, max);
        }

        /// <summary>So lange braucht eine Frage: tippen und lesen, bei langen Texten Seite für Seite.</summary>
        static double SpeechTime(Fig a)
        {
            Wrap(a);
            int chars = 0;
            foreach (var z in a.Lines) chars += z.Length + 1;
            return Math.Max(4.5, Pop + chars / Speed + Hold * ((a.Lines.Count + a.LinesPer - 1) / a.LinesPer));
        }

        void DrawBubble(PixBuffer p, Room r)
        {
            var a = r.Speaker;
            Wrap(a);
            int waiting = 0;
            foreach (var b in r.Askers)
            {
                if (b == a || !b.Talk) continue;
                // Wer noch wartet, bekommt ein kleines „!“
                if (waiting++ < 2) Alarm(p, r.X + r.W - 13 - (waiting - 1) * 12, r.Y + 3 + (frame % 6 < 3 ? 0 : 1), 11, 13);
            }
            if (!calm && a.Say < Pop) { Alarm(p, Round(a.X) - 30, r.Y + 12 + (frame % 6 < 3 ? 0 : 1), 13, 17); return; }

            // Seite suchen
            int per = a.LinesPer, count = a.Lines.Count, pages = (count + per - 1) / per, page = 0;
            double time = a.Say - Pop;
            if (pages > 1)
            {
                double all = 0;
                for (int i = 0; i < pages; i++) all += PageTime(a, i);
                time = calm ? 0 : time % all;
                while (page < pages - 1 && time >= PageTime(a, page)) time -= PageTime(a, page++);
            }
            int shift = Shift(r), right = r.X + r.W - 38 - shift, head = a.Heading != null ? 1 : 0, w = head > 0 ? PixFont.Width(a.Heading) : 0;
            foreach (var z in a.Lines) w = Math.Max(w, PixFont.Width(z));
            int hh = (Math.Min(per, count) + head) * 9 + 7, tall = r.H - r.Deep, free = tall - 13;
            w += 9;
            int x = right - w - 3, y = r.Y + (hh <= free ? 10 + (free - hh >> 1) : Math.Max(2, tall - hh >> 1));
            p.Kasten(x, y, w, hh, PixInk.Tinte, PixInk.Gelb);
            p.Rect(x + 2, y + hh - 2, w - 4, 1, PixInk.Eiche);
            for (int i = 0; i < 4; i++)
            {
                p.Rect(x + w - 1, y + 5 + i, 4 - i, 1, PixInk.Gelb);
                p.Set(x + w + 3 - i, y + 5 + i, PixInk.Tinte);
                if (i == 0) p.Rect(x + w - 1, y + 4, 5, 1, PixInk.Tinte);
            }
            int n = calm ? 9999 : (int)Math.Floor(time * Speed), Y = y + 4;
            if (head > 0) { p.Text(a.Heading, x + 5, Y, PixInk.Holz); Y += 9; }
            for (int i = page * per; i < Math.Min(count, (page + 1) * per); i++, Y += 9)
            {
                p.Text(a.Lines[i], x + 5, Y, PixInk.Tinte, Math.Max(0, n));
                n -= a.Lines[i].Length + 1;
            }
            if (page < pages - 1 && n >= 0 && frame % 8 < 5)   // es geht weiter
                for (int i = 0; i < 2; i++) p.Rect(x + w - 7 + i, y + hh - 5 + i, 3 - i * 2, 1, PixInk.Holz);
        }

        static double PageTime(Fig a, int page)
        {
            int chars = 0;
            for (int i = page * a.LinesPer; i < Math.Min(a.Lines.Count, (page + 1) * a.LinesPer); i++) chars += a.Lines[i].Length + 1;
            return chars / Speed + Hold;
        }

        static void Alarm(PixBuffer p, int x, int y, int w, int h)
        {
            p.Kasten(x, y, w, h, PixInk.Tinte, PixInk.Gelb);
            int rx = x + (w - 3 >> 1), ry = y + (h > 13 ? 4 : 3);
            p.Rect(rx, ry, 3, h > 13 ? 6 : 5, PixInk.Rot);
            p.Rect(rx, ry + (h > 13 ? 7 : 6), 3, h > 13 ? 2 : 1, PixInk.Rot);
        }
    }

    /// <summary>
    /// Die Kästen zum Büro im selben Stil: Hinweis beim Drüberfahren, Dialog beim Präsentieren, Kopf für das eingeklappte Büro.
    /// Aussehen und Namen kommen aus dem Büro, in dem die Figur zuletzt war. Tip und FaceTab liefern jedes Mal ein eigenes Bild,
    /// Card benutzt immer denselben Puffer (er gilt bis zum nächsten Aufruf).
    /// </summary>
    public static class PixelCards
    {
        const int CardW = 124, TipW = 104;

        static bool IsBoss(OfficePerson p, PixLook l, int workers = 0) => !p.IsWorker && (l.Boss || p.Helpers > 0 || workers > 0);

        // ---------------- Hinweis ----------------
        /// <summary>Wer, was, seit wann. workers = Subagents, die gerade für diesen Chat arbeiten.</summary>
        public static PixBuffer Tip(OfficePerson p, int workers, DateTime now)
        {
            var look = PixLook.Of(p.Id);
            bool boss = IsBoss(p, look, workers);
            var lines = new List<(string Text, int Ink)>();
            void Add(string text, int ink, int max) { foreach (var z in PixFont.Wrap(text, TipW, max)) lines.Add((z, ink)); }

            Add((boss ? "Boss · " : p.IsWorker ? "Subagent · " : "") + PixText.Name(p), PixInk.Weiss, 3);
            string act = PixFont.Clean(p.Act);
            bool done = p.State == OfficeState.Queued || p.State == OfficeState.Resting;
            Add(p.State == OfficeState.Asking ? "Braucht deine Erlaubnis"
                : p.State == OfficeState.Queued ? "Fertig, wartet auf dich"
                : p.State == OfficeState.Resting ? "Pause bis zur nächsten Nachricht"
                : act.Length > 0 ? act : "Arbeitet",
                p.State == OfficeState.Asking ? PixInk.Gelb : p.State == OfficeState.Queued ? PixInk.Gruen : PixInk.Orange, 3);
            if (p.State == OfficeState.Asking && look.Behind) Add(PixText.Ask(p.Ask), PixInk.Gelb, 4);   // steht hinten, seine Frage ist gerade nicht zu lesen
            // Fertige: seit wann sie warten, sonst seit wann sie arbeiten
            Add(PixText.Since(now - (done ? p.Since + p.Took : p.Since)), PixInk.Hell, 2);
            if (boss && workers > 0) Add(workers + (workers == 1 ? " Subagent" : " Subagents"), PixInk.Hell, 2);
            else if (boss && p.Helpers > 0) Add(p.Helpers + (p.Helpers == 1 ? " Subagent fertig" : " Subagents fertig"), PixInk.Hell, 2);
            else if (p.IsWorker && PixLook.Of(p.BossId).Name is string to) Add("hilft „" + to + "“", PixInk.Hell, 2);

            int w = 0;
            foreach (var z in lines) w = Math.Max(w, PixFont.Width(z.Text));
            w += 12;
            int h = lines.Count * 10 + 9;
            var b = new PixBuffer(w, h);
            b.Kasten(0, 0, w, h, PixInk.Tinte, PixInk.Tinte);
            b.Kasten(1, 1, w - 2, h - 2, PixInk.Hell, PixInk.Tinte);
            for (int i = 0; i < lines.Count; i++) b.Text(lines[i].Text, 6, 6 + i * 10, lines[i].Ink);
            return b;
        }

        // ---------------- Dialog ----------------
        static readonly PixBuffer card = new PixBuffer(1, 1);
        static readonly PixSprite haken = PixSprite.Of("haken"), weiter = PixSprite.Of("weiter");
        static string cardKey;
        static List<List<string>> points;
        static readonly List<bool> limits = new List<bool>();   // Einschränkungen („noch nicht getestet“) sind keinen Haken wert
        static int lineCount;

        /// <summary>Punkte umbrechen; höchstens acht Zeilen, damit der Kasten neben das Büro passt.</summary>
        static void Measure(OfficePerson p)
        {
            var done = p.Done;
            int n = done == null ? 0 : Math.Min(3, done.Count);
            string key = p.Id;
            for (int i = 0; i < n; i++) key += "\n" + done[i];
            if (key == cardKey) return;
            cardKey = key;
            points = new List<List<string>>();
            limits.Clear();
            lineCount = 0;
            int per = n >= 3 ? 2 : n == 2 ? 4 : 8;
            for (int i = 0; i < n; i++)
            {
                string s = PixFont.Clean(done[i]);
                if (s.Length == 0) continue;
                points.Add(PixFont.Wrap(s, CardW - 24, per));
                limits.Add(OfficeCaveat.In(s));
            }
            // was andere nicht brauchen, bekommt, wer mehr zu sagen hat
            int used = 0;
            foreach (var z in points) used += z.Count;
            for (int i = 0, k = 0; i < n && k < points.Count; i++)
            {
                string s = PixFont.Clean(done[i]);
                if (s.Length == 0) continue;
                int more = points[k].Count + 8 - used;
                if (more > points[k].Count)
                {
                    var z = PixFont.Wrap(s, CardW - 24, more);
                    used += z.Count - points[k].Count;
                    points[k] = z;
                }
                k++;
            }
            if (points.Count == 0) { points.Add(new List<string> { "Ich bin fertig." }); limits.Add(false); }
            foreach (var z in points) lineCount += z.Count;
        }

        static int CardH(OfficePerson p) { Measure(p); return 40 + lineCount * 10 + 23; }

        /// <summary>Wo „Chat öffnen“ und „Danke“ im Dialogkasten liegen (Kunst-Pixel).</summary>
        public static (int X, int Y, int W, int H)[] CardButtons(OfficePerson p)
        {
            int y = CardH(p) - 20;
            return new[] { (6, y, 53, 14), (62, y, 36, 14) };
        }

        /// <summary>
        /// Dialogkasten wie im Rollenspiel: Porträt, Name, getippte Punkte, zwei Knöpfe. t = Sekunden seit dem Erscheinen (<see cref="PixelOffice.BoardTime"/>;
        /// ein großer Wert zeigt alles sofort), hoverButton = Knopf unter der Maus oder −1.
        /// </summary>
        public static PixBuffer Card(OfficePerson p, double t, int hoverButton)
        {
            int h = CardH(p), n = (int)Math.Floor(Math.Min(t, 1e6) * 12);
            var look = PixLook.Of(p.Id);
            bool boss = IsBoss(p, look);
            var b = card;
            if (b.W != CardW || b.H != h) b.Size(CardW, h);
            b.NoClip();
            b.Dicht = 1;
            b.Clear(0);
            b.Kasten(0, 0, CardW, h, PixInk.Tinte, PixInk.Tinte);
            b.Kasten(1, 1, CardW - 2, h - 2, PixInk.Weiss, PixInk.Nacht);
            b.Kasten(6, 6, 32, 29, PixInk.Tinte, PixInk.Blau);
            for (int y = 8; y < 33; y++) for (int x = 8; x < 36; x++) b.Set(x, y, b.Mix(PixInk.Blau, PixInk.Himmel, (y - 8) / 30.0, x, y));
            b.Clip(7, 7, 37, 34);
            b.Rect(9, 31, 26, 5, PixInk.Tinte);
            b.Rect(10, 32, 24, 4, PixInk.Of(look.Shirt));
            if (boss) { b.Rect(18, 32, 8, 4, PixInk.Weiss); b.Rect(20, 32, 4, 4, PixInk.Of(look.Tie ?? "rot")); }
            if (PixFest.Hat(look.Fest)) b.Clip(3, 2, 40, 34);   // die Mütze darf aus dem Rahmen ragen
            PixelOffice.DrawHead(b, look, 6, 8, 2, open: n % 6 < 3 && t < 2.6, shut: n % 40 < 2, glad: true, fest: look.Fest);
            if (look.Fest == PixFest.Winter) PixFest.DrawScarf(b, look, 6, 8, 2, false);
            b.NoClip();

            b.Text(PixFont.Fit(PixText.Name(p), CardW - 43 - 6), 43, 9, PixInk.Gelb);
            b.Text(boss ? "Boss" : "Chat", 43, 18, PixInk.Hell);
            b.Text(PixText.Worked(p.Took), 43, 27, PixInk.Gruen);

            int k = (int)Math.Floor((Math.Min(t, 1e6) - .35) * 26), at = 40;
            for (int i = 0; i < points.Count; i++)
            {
                var lines = points[i];
                if (k > 0) { if (limits[i]) b.Text("!", 9, at, PixInk.Gelb); else b.Sprite(haken, 7, at + 1, PixSprite.Fixed); }
                foreach (var s in lines)
                {
                    b.Text(s, 16, at, PixInk.Weiss, Math.Max(0, k));
                    k -= s.Length + 2;
                    at += 10;
                }
            }
            Button(b, 6, h - 20, 53, "Chat öffnen", PixInk.Tinte, hoverButton == 0 ? PixInk.Sand : PixInk.Orange, PixInk.Sand);
            Button(b, 62, h - 20, 36, "Danke", PixInk.Weiss, hoverButton == 1 ? PixInk.Grau : PixInk.Schiefer, PixInk.Grau);
            if (k >= 0 && n % 8 < 5) b.Sprite(weiter, CardW - 14, h - 11, PixSprite.Fixed);
            return b;
        }

        static void Button(PixBuffer b, int x, int y, int w, string text, int ink, int back, int edge)
        {
            b.Kasten(x, y, w, 14, PixInk.Tinte, back);
            b.Rect(x + 2, y + 1, w - 4, 1, edge);
            b.Text(text, x + (w - PixFont.Width(text) >> 1), y + 4, ink);
        }

        // ---------------- Kopf ----------------
        /// <summary>Kopf mit Statuspunkt für das eingeklappte Büro, 21 × 18.</summary>
        public static PixBuffer FaceTab(OfficePerson p)
        {
            var b = new PixBuffer(21, 18);
            var look = PixLook.Of(p.Id);
            PixelOffice.DrawHead(b, look, 1, 4, 1, shut: p.State == OfficeState.Resting, glad: p.State == OfficeState.Queued, fest: look.Fest);
            if (look.Fest == PixFest.Winter) PixFest.DrawScarf(b, look, 1, 4, 1, false);
            bool ask = p.State == OfficeState.Asking;
            b.Rect(15, 12, 6, 6, PixInk.Tinte);
            b.Rect(16, 13, 4, 4, ask ? PixInk.Gelb : p.State == OfficeState.Working ? PixInk.Orange : PixInk.Gruen);
            if (ask) { b.Rect(17, 13, 2, 2, PixInk.Rot); b.Rect(17, 16, 2, 1, PixInk.Rot); }
            return b;
        }
    }
}
