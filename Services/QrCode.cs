using System;
using System.Collections.Generic;
using System.Text;

namespace DynamicIsland
{
    /// <summary>
    /// Kleiner QR-Code-Erzeuger ohne fremdes Paket: Byte-Modus, Fehlerkorrektur M, Versionen 1–10
    /// (bis 213 Bytes, reicht für einen Link). Liefert die Module als bool[y, x] (true = dunkel), ohne Ruhezone.
    /// Nach der Norm ISO/IEC 18004; Aufbau wie bei der bekannten Referenz von Project Nayuki.
    /// </summary>
    public static class QrCode
    {
        // Fehlerkorrektur M, Index = Version (0 unbenutzt)
        static readonly int[] EccPerBlock = { -1, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26 };
        static readonly int[] Blocks      = { -1, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5 };
        const int FormatBitsM = 0;

        public static bool[,] Encode(string text) => Encode(Encoding.UTF8.GetBytes(text ?? ""));

        public static bool[,] Encode(byte[] data)
        {
            int ver = 1;
            for (; ver <= 10; ver++)
                if (4 + CountBits(ver) + data.Length * 8 <= DataCodewords(ver) * 8) break;
            if (ver > 10) throw new ArgumentException("Text zu lang für den QR-Code");

            // Bitstrom: Modus 0100, Länge, Daten, Abschluss, Füllbytes
            var bits = new List<bool>();
            void Add(int v, int n) { for (int i = n - 1; i >= 0; i--) bits.Add(((v >> i) & 1) != 0); }
            Add(4, 4);
            Add(data.Length, CountBits(ver));
            foreach (var b in data) Add(b, 8);
            int cap = DataCodewords(ver) * 8;
            Add(0, Math.Min(4, cap - bits.Count));
            Add(0, (8 - bits.Count % 8) % 8);
            for (int pad = 0xEC; bits.Count < cap; pad ^= 0xEC ^ 0x11) Add(pad, 8);
            var codewords = new byte[bits.Count / 8];
            for (int i = 0; i < bits.Count; i++) if (bits[i]) codewords[i >> 3] |= (byte)(1 << (7 - (i & 7)));

            var all = AddEcc(codewords, ver);
            var q = new Grid(ver);
            q.DrawFunctionPatterns();
            q.DrawCodewords(all);
            int best = 0; long bestPenalty = long.MaxValue;
            for (int m = 0; m < 8; m++)
            {
                q.ApplyMask(m); q.DrawFormat(m);
                long p = q.Penalty();
                if (p < bestPenalty) { bestPenalty = p; best = m; }
                q.ApplyMask(m);   // wieder zurück (XOR)
            }
            q.ApplyMask(best); q.DrawFormat(best);
            return q.Modules;
        }

        static int CountBits(int ver) => ver < 10 ? 8 : 16;

        static int RawModules(int ver)
        {
            int r = (16 * ver + 128) * ver + 64;
            if (ver >= 2) { int na = ver / 7 + 2; r -= (25 * na - 10) * na - 55; if (ver >= 7) r -= 36; }
            return r;
        }

        static int DataCodewords(int ver) => RawModules(ver) / 8 - EccPerBlock[ver] * Blocks[ver];

        static byte[] AddEcc(byte[] data, int ver)
        {
            int nb = Blocks[ver], ecc = EccPerBlock[ver], raw = RawModules(ver) / 8;
            int shortBlocks = nb - raw % nb, shortLen = raw / nb;
            var div = Divisor(ecc);
            var blocks = new List<byte[]>();
            for (int i = 0, k = 0; i < nb; i++)
            {
                int len = shortLen - ecc + (i < shortBlocks ? 0 : 1);
                var dat = new byte[len];
                Array.Copy(data, k, dat, 0, len); k += len;
                var rem = Remainder(dat, div);
                var block = new byte[shortLen + 1];
                Array.Copy(dat, block, len);
                Array.Copy(rem, 0, block, block.Length - ecc, ecc);
                blocks.Add(block);
            }
            var result = new List<byte>(raw);
            for (int i = 0; i < blocks[0].Length; i++)
                for (int j = 0; j < blocks.Count; j++)
                    if (i != shortLen - ecc || j >= shortBlocks) result.Add(blocks[j][i]);
            return result.ToArray();
        }

        static byte[] Divisor(int degree)
        {
            var r = new byte[degree];
            r[degree - 1] = 1;
            int root = 1;
            for (int i = 0; i < degree; i++)
            {
                for (int j = 0; j < degree; j++)
                {
                    r[j] = Mul(r[j], root);
                    if (j + 1 < degree) r[j] ^= r[j + 1];
                }
                root = Mul(root, 2);
            }
            return r;
        }

        static byte[] Remainder(byte[] data, byte[] div)
        {
            var r = new byte[div.Length];
            foreach (var b in data)
            {
                int f = b ^ r[0];
                Array.Copy(r, 1, r, 0, r.Length - 1);
                r[r.Length - 1] = 0;
                for (int i = 0; i < r.Length; i++) r[i] ^= Mul(div[i], f);
            }
            return r;
        }

        static byte Mul(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((y >> i) & 1) * x;
            }
            return (byte)z;
        }

        sealed class Grid
        {
            public readonly int Ver, Size;
            public readonly bool[,] Modules;
            readonly bool[,] fn;

            public Grid(int ver) { Ver = ver; Size = ver * 4 + 17; Modules = new bool[Size, Size]; fn = new bool[Size, Size]; }

            void Set(int x, int y, bool dark) { Modules[y, x] = dark; fn[y, x] = true; }

            public void DrawFunctionPatterns()
            {
                for (int i = 0; i < Size; i++) { Set(6, i, i % 2 == 0); Set(i, 6, i % 2 == 0); }
                Finder(3, 3); Finder(Size - 4, 3); Finder(3, Size - 4);
                var pos = AlignPositions();
                int n = pos.Length;
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                        if (!(i == 0 && j == 0 || i == 0 && j == n - 1 || i == n - 1 && j == 0)) Align(pos[i], pos[j]);
                DrawFormat(0);
                DrawVersion();
            }

            void Finder(int x, int y)
            {
                for (int dy = -4; dy <= 4; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int d = Math.Max(Math.Abs(dx), Math.Abs(dy)), xx = x + dx, yy = y + dy;
                        if (xx >= 0 && xx < Size && yy >= 0 && yy < Size) Set(xx, yy, d != 2 && d != 4);
                    }
            }

            void Align(int x, int y)
            {
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++) Set(x + dx, y + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
            }

            int[] AlignPositions()
            {
                if (Ver == 1) return Array.Empty<int>();
                int n = Ver / 7 + 2;
                int step = (Ver * 4 + n * 2 + 1) / (n * 2 - 2) * 2;
                var r = new int[n];
                r[0] = 6;
                for (int i = n - 1, p = Ver * 4 + 10; i >= 1; i--, p -= step) r[i] = p;
                return r;
            }

            public void DrawFormat(int mask)
            {
                int data = FormatBitsM << 3 | mask, rem = data;
                for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
                int bits = (data << 10 | rem) ^ 0x5412;
                bool B(int i) => ((bits >> i) & 1) != 0;
                for (int i = 0; i <= 5; i++) Set(8, i, B(i));
                Set(8, 7, B(6)); Set(8, 8, B(7)); Set(7, 8, B(8));
                for (int i = 9; i < 15; i++) Set(14 - i, 8, B(i));
                for (int i = 0; i < 8; i++) Set(Size - 1 - i, 8, B(i));
                for (int i = 8; i < 15; i++) Set(8, Size - 15 + i, B(i));
                Set(8, Size - 8, true);
            }

            void DrawVersion()
            {
                if (Ver < 7) return;
                int rem = Ver;
                for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
                long bits = (long)Ver << 12 | (long)rem;
                for (int i = 0; i < 18; i++)
                {
                    bool b = ((bits >> i) & 1) != 0;
                    int a = Size - 11 + i % 3, c = i / 3;
                    Set(a, c, b); Set(c, a, b);
                }
            }

            public void DrawCodewords(byte[] data)
            {
                int i = 0;
                for (int right = Size - 1; right >= 1; right -= 2)
                {
                    if (right == 6) right = 5;
                    for (int vert = 0; vert < Size; vert++)
                        for (int j = 0; j < 2; j++)
                        {
                            int x = right - j;
                            bool up = ((right + 1) & 2) == 0;
                            int y = up ? Size - 1 - vert : vert;
                            if (!fn[y, x] && i < data.Length * 8)
                            {
                                Modules[y, x] = ((data[i >> 3] >> (7 - (i & 7))) & 1) != 0;
                                i++;
                            }
                        }
                }
            }

            public void ApplyMask(int m)
            {
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        if (fn[y, x]) continue;
                        bool inv = m switch
                        {
                            0 => (x + y) % 2 == 0,
                            1 => y % 2 == 0,
                            2 => x % 3 == 0,
                            3 => (x + y) % 3 == 0,
                            4 => (x / 3 + y / 2) % 2 == 0,
                            5 => x * y % 2 + x * y % 3 == 0,
                            6 => (x * y % 2 + x * y % 3) % 2 == 0,
                            _ => ((x + y) % 2 + x * y % 3) % 2 == 0,
                        };
                        if (inv) Modules[y, x] = !Modules[y, x];
                    }
            }

            /// <summary>Vereinfachte Bewertung (Reihen, 2×2-Blöcke, Hell/Dunkel-Verhältnis) zur Wahl der Maske.</summary>
            public long Penalty()
            {
                long p = 0;
                for (int pass = 0; pass < 2; pass++)
                    for (int a = 0; a < Size; a++)
                    {
                        int run = 1;
                        for (int b = 1; b < Size; b++)
                        {
                            bool cur = pass == 0 ? Modules[a, b] : Modules[b, a], prev = pass == 0 ? Modules[a, b - 1] : Modules[b - 1, a];
                            if (cur == prev) { run++; if (run == 5) p += 3; else if (run > 5) p++; }
                            else run = 1;
                        }
                    }
                int dark = 0;
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        if (Modules[y, x]) dark++;
                        if (x < Size - 1 && y < Size - 1)
                        {
                            bool c = Modules[y, x];
                            if (c == Modules[y, x + 1] && c == Modules[y + 1, x] && c == Modules[y + 1, x + 1]) p += 3;
                        }
                    }
                int total = Size * Size;
                p += (Math.Abs(dark * 20 - total * 10) + total - 1) / total * 10;
                return p;
            }
        }
    }
}
