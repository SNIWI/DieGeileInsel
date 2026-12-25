using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    /// <summary>
    /// Die Farben eines Layouts unter ihrem Namen. Die Pinsel bleiben dieselben und wechseln nur ihre Farbe,
    /// darum färben sich beim Wechsel von Welt oder Dark Mode alle fertigen Zeichnungen von selbst um.
    /// </summary>
    public sealed class Palette
    {
        readonly Dictionary<string, SolidColorBrush> b = new Dictionary<string, SolidColorBrush>();
        readonly List<(GradientStop Stop, string Name, double Deck)> stops = new List<(GradientStop, string, double)>();
        readonly Dictionary<string, (Color Von, Color Nach)> weg = new Dictionary<string, (Color, Color)>();

        /// <summary>Eigene Leuchtfarben: tauscht Töne aus, bevor sie gesetzt werden; null = nichts tauschen.</summary>
        public Func<Color, Color> Tausch;
        Color Soll(string wert) { var c = Farben.Lies(wert); return Tausch?.Invoke(c) ?? c; }

        static string Rein(string name) => name.StartsWith("--") ? name.Substring(2) : name;

        public SolidColorBrush this[string name]
        {
            get { name = Rein(name); if (!b.TryGetValue(name, out var p)) b[name] = p = new SolidColorBrush(Colors.Magenta); return p; }
        }
        public bool Kennt(string name) => b.ContainsKey(Rein(name));
        public Color Farbe(string name) => this[name].Color;

        /// <summary>Farben setzen; Werte wie "#RRGGBB" oder "rgba(…)".</summary>
        public void Setze(IEnumerable<KeyValuePair<string, string>> werte) { weg.Clear(); foreach (var p in werte) this[p.Key].Color = Soll(p.Value); Nach(); }
        public void Setze(string name, Color c) { weg.Remove(Rein(name)); this[name].Color = c; Nach(Rein(name)); }

        /// <summary>Weicher Wechsel: Ziele merken, dann in jedem Bild Mische(0..1).</summary>
        public void Ziele(IEnumerable<KeyValuePair<string, string>> werte) { weg.Clear(); foreach (var p in werte) { var q = this[p.Key]; var z = Soll(p.Value); if (q.Color != z) weg[Rein(p.Key)] = (q.Color, z); } }
        public void Mische(double v) { if (weg.Count == 0) return; foreach (var p in weg) b[p.Key].Color = Farben.Mische(p.Value.Von, p.Value.Nach, v); if (v >= 1) weg.Clear(); Nach(); }

        void Nach(string nur = null) { foreach (var s in stops) if (nur == null || s.Name == nur) s.Stop.Color = Farben.Deck(this[s.Name].Color, s.Deck); }

        /// <summary>Haltepunkt eines Verlaufs; farbe = Name aus der Palette ("g1", "var(--g1)") oder feste Farbe.</summary>
        public GradientStop Halt(double wo, string farbe, double deck = 1)
        {
            string n = Farben.VarName(farbe) ?? (Kennt(farbe) ? Rein(farbe) : null);
            if (n == null && !farbe.StartsWith("#") && !farbe.StartsWith("rgb") && !Farben.Benannt(farbe)) n = Rein(farbe);
            var s = new GradientStop(n != null ? Farben.Deck(this[n].Color, deck) : Farben.Deck(Farben.Lies(farbe), deck), wo);
            if (n != null) stops.Add((s, n, deck));
            return s;
        }
    }

    /// <summary>Eigene Leuchtfarben im Dark Mode: Was im Ton der alten Farbe leuchtet, bekommt den der neuen. Graues, Schwarzes und fremde Töne bleiben.</summary>
    public static class Farbtausch
    {
        const double Nah = 42;   // so weit (Grad im Farbkreis) gehört ein Ton noch zur alten Farbe

        /// <summary>Paare aus alter und neuer Farbe; ohne neue bleibt der Ton, wie er ist. null = es gibt nichts zu tauschen.</summary>
        public static Func<Color, Color> Aus(params (string Alt, string Neu)[] paare)
        {
            if (paare.All(p => string.IsNullOrEmpty(p.Neu))) return null;
            var t = paare.Select(p => (Alt: Hsv(Farben.Lies(p.Alt)), Neu: string.IsNullOrEmpty(p.Neu) ? ((double, double, double)?)null : Hsv(Farben.Lies(p.Neu)))).ToArray();
            return c =>
            {
                var (h, s, v) = Hsv(c);
                if (s < .12 || v < .1) return c;
                var (alt, neu) = t.OrderBy(p => Fern(p.Alt.H, h)).First();
                if (neu is not { } n || Fern(alt.H, h) > Nah) return c;
                double dh = (h - alt.H + 540) % 360 - 180;
                return Rgb(c.A, (n.Item1 + dh * .5 + 360) % 360, Math.Min(1, s * n.Item2 / Math.Max(.05, alt.S)), Math.Min(1, v * n.Item3 / Math.Max(.05, alt.V)));
            };
        }
        static double Fern(double a, double b) { double d = Math.Abs(a - b) % 360; return d > 180 ? 360 - d : d; }

        public static (double H, double S, double V) Hsv(Color c)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            double h = d == 0 ? 0 : max == r ? 60 * ((g - b) / d) : max == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4);
            return ((h + 360) % 360, max == 0 ? 0 : d / max, max);
        }
        public static Color Rgb(byte a, double h, double s, double v)
        {
            double k = v * s, x = k * (1 - Math.Abs(h / 60 % 2 - 1)), m = v - k;
            var (r, g, b) = (int)(h / 60) switch { 0 => (k, x, 0.0), 1 => (x, k, 0.0), 2 => (0.0, k, x), 3 => (0.0, x, k), 4 => (x, 0.0, k), _ => (k, 0.0, x) };
            byte B(double q) => (byte)Math.Round((q + m) * 255);
            return Color.FromArgb(a, B(r), B(g), B(b));
        }
    }

    public static class Farben
    {
        public static Color Lies(string s)
        {
            s = s.Trim();
            if (s.StartsWith("#"))
            {
                string h = s.Substring(1);
                if (h.Length == 3) h = "" + h[0] + h[0] + h[1] + h[1] + h[2] + h[2];
                if (h.Length == 4) h = "" + h[0] + h[0] + h[1] + h[1] + h[2] + h[2] + h[3] + h[3];
                byte Z(int i) => byte.Parse(h.Substring(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                return Color.FromArgb(h.Length >= 8 ? Z(6) : (byte)255, Z(0), Z(2), Z(4));   // SVG: Deckkraft hinten
            }
            if (s.StartsWith("rgb"))
            {
                var t = s.Substring(s.IndexOf('(') + 1).TrimEnd(')').Split(new[] { ',', ' ', '/' }, StringSplitOptions.RemoveEmptyEntries);
                double W(int i) => double.Parse(t[i].TrimEnd('%'), CultureInfo.InvariantCulture) / (t[i].EndsWith("%") ? 100 : 1);
                return Color.FromArgb((byte)(t.Length > 3 ? Math.Round(255 * Math.Max(0, Math.Min(1, W(3)))) : 255), (byte)W(0), (byte)W(1), (byte)W(2));
            }
            return s switch { "white" => Colors.White, "black" => Colors.Black, "transparent" => Colors.Transparent, _ => (Color)ColorConverter.ConvertFromString(s) };
        }
        public static bool Benannt(string s) => s == "white" || s == "black" || s == "transparent";
        /// <summary>"var(--name)" → "name", sonst null.</summary>
        public static string VarName(string s)
        {
            if (!s.StartsWith("var(")) return null;
            int e = s.IndexOfAny(new[] { ',', ')' }, 4);
            return s.Substring(4, e - 4).Trim().TrimStart('-');
        }
        public static Color Deck(Color c, double a) => Color.FromArgb((byte)Math.Round(c.A * Math.Max(0, Math.Min(1, a))), c.R, c.G, c.B);
        public static Color Mische(Color a, Color b, double t)
        {
            if (t <= 0) return a; if (t >= 1) return b;
            byte M(byte x, byte y) => (byte)Math.Round(x + (y - x) * t);
            return Color.FromArgb(M(a.A, b.A), M(a.R, b.R), M(a.G, b.G), M(a.B, b.B));
        }
        /// <summary>Wie E.mischFarbe: zwei "#RRGGBB" mischen, Ergebnis wieder als Text.</summary>
        public static string Mische(string a, string b, double t) { var c = Mische(Lies(a), Lies(b), t); return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
    }

    /// <summary>Kleine Rechner wie in der Vorschau.</summary>
    public static class R
    {
        public const double PI = Math.PI, GRAD = Math.PI / 180;
        public static double Klemm(double v, double a = 0, double b = 1) => v < a ? a : v > b ? b : v;
        public static double Misch(double a, double b, double t) => a + (b - a) * t;
        public static double Weich(double t) => t * t * (3 - 2 * t);
        public static double Sinus(double t) => (1 - Math.Cos(Math.PI * Klemm(t))) / 2;
        public static double Aus(double t) => 1 - Math.Pow(1 - Klemm(t), 3);
        public static double Ein(double t) => Math.Pow(Klemm(t), 3);
        public static double Stueck(double t, double von, double bis) => Klemm((t - von) / (bis - von));
        /// <summary>Zufall mit fester Saat, gleiche Zahlen wie E.zufall in der Vorschau.</summary>
        public static Func<double> Zufall(int saat)
        {
            uint s = (uint)saat; if (s == 0) s = 1;
            return () => { s = unchecked((uint)((int)(s ^ s >> 15) * unchecked((int)2246822519u)) + 0x9e3779b9u); return s / 4294967296.0; };
        }
    }
}
