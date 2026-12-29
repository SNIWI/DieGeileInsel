using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using static System.Math;
using static DynamicIsland.Zelda.R;

namespace DynamicIsland.Zelda
{
    // Seiten: links Platten, die sich um die runde Karte schmiegen, die wichtigste Zahl steht in der Karte.
    // Passt etwas nicht hinein, rollt nur dieser Baustein; seine Platten folgen dabei weiter der Rundung.
    public partial class Totk
    {
        const double KY = 72, KR = 68, LINKS = 18, OBEN = 48;
        // Gezeichnet für 546 × 248; DX und DY sagen, wie viel Platz mehr oder weniger da ist
        double BB => Isl.SeiteB; double DX => Isl.SeiteB - 546; double DY => Isl.SeiteH - 248; double KX => 474 + DX; internal virtual double RECHTS => 528 + DX;
        /// <summary>Rechter Rand, der zwischen y0 und y1 frei von der Karte ist.</summary>
        internal virtual double Kante(double y0, double y1) { double d = y0 > KY ? y0 - KY : y1 < KY ? KY - y1 : 0; return d >= KR ? RECHTS : Min(RECHTS, KX - Sqrt(KR * KR - d * d)); }
        /// <summary>Dasselbe beim Rollen: Unter der Karte wird die Platte nach und nach breit statt auf einmal.</summary>
        internal virtual double KanteWeich(double y0, double y1) { double d = y0 > KY ? y0 - KY : y1 < KY ? KY - y1 : 0; return d < KR ? KX - Sqrt(KR * KR - d * d) : Misch(KX, RECHTS, Weich(Klemm((d - KR) / 12))); }
        double KreisX(double y) => KX - Sqrt(Max(0, KR * KR - (y - KY) * (y - KY)));
        /// <summary>Platte mit runden Ecken; wo sie an die Karte stößt, folgt ihr Rand der Rundung.</summary>
        internal virtual Weg Platte(double y0, double y1, double r, double li = LINKS)
        {
            double x0 = li, x1 = RECHTS; if (y0 >= KY + KR - 1) return Rechteck(x0, y0, x1, y1, r); if (y1 > 126 && y0 > 98) return Rechteck(x0, y0, Kante(y0, y1), y1, r);
            var d = new Weg().M(x0 + r, y0).L(KreisX(y0), y0);
            if (y1 <= 126) d.A(KR, false, false, KreisX(y1), y1); else { double yb = KY + Sqrt(KR * KR - (x1 - KX) * (x1 - KX)); d.A(KR, false, false, x1, yb).L(x1, Max(yb, y1 - r)).A(r, false, true, x1 - r, y1); }
            return d.L(x0 + r, y1).A(r, false, true, x0, y1 - r).L(x0, y0 + r).A(r, false, true, x0 + r, y0).Z();
        }
        /// <summary>Hohe Platte neben der Karte: schmiegt sich an und endet unten gerade.</summary>
        internal virtual Weg Hugplatte(double y0, double y1, double r, double li = LINKS)
        {
            if (y1 <= 126) return Platte(y0, y1, r, li); double k = Min(KreisX(Min(y1, 124)), 432 + DX);
            return new Weg().M(li + r, y0).L(KreisX(y0), y0).A(KR, false, false, k, KY + Sqrt(KR * KR - (KX - k) * (KX - k))).L(k, y1 - r).A(r, false, true, k - r, y1).L(li + r, y1).A(r, false, true, li, y1 - r).L(li, y0 + r).A(r, false, true, li + r, y0).Z();
        }
        /// <summary>Größte freie Fläche in der Platte: neben der Karte oder darunter.</summary>
        internal virtual Rect Frei(double y0, double y1, double luft, double li = LINKS)
        {
            double a = Max(1, Kante(y0, y1) - li - 2 * luft), ah = Max(1, y1 - y0 - 2 * luft), b0 = Max(y0 + luft, KY + KR + 2), b = RECHTS - li - 2 * luft, bh_ = y1 - luft - b0; return bh_ > 0 && b * bh_ > a * ah ? new Rect(li + luft, b0, b, bh_) : new Rect(li + luft, y0 + luft, a, ah);
        }

        // ================= Auftritt, Rollen, Umbruch =================
        internal sealed class Ct { public Bx X; public Seite S; public int N; public double Unten = 279, Links = LINKS; }
        sealed class Auft { public double P; public Feder F; public Action Lege; }
        /// <summary>Tritt auf und wieder ab: unter der Karte hervor oder von unten wie eine Insel. Mit name reagiert es auf die Maus.</summary>
        Auft Auftritt_(Ct c, Kn e, string name = null, bool unten = false, double weit = 26, List<Action<double>> immer = null)
        {
            var b = c.X; var st = new Auft { F = name == null ? null : Dauer(b, name, 0, .24, .85) };
            st.Lege = () => { double d = 1 - st.P, h = st.F?.V ?? 0; if (unten) e.Lage(0, F2(d * weit * 2.4 - 3 * h)); else e.Lage(F2(d * weit), F2(-d * 5)); };
            Stueck_(b, .1 + Min(.3, c.N++ * .035), p => { st.P = p; e.Deck = p * 1.6; st.Lege(); }, .24, unten ? t => Federweg(t, .48, .7) : t => Federweg(t, .36, .9));
            if (st.F != null) { e.Rein = () => st.F.Ziel(1); e.Raus = () => st.F.Ziel(0); if (unten) (immer ?? b.Immer).Add(_ => st.Lege()); }
            return st;
        }
        /// <summary>Lichthof, der erst gezeichnet wird, wenn er zu sehen ist (weiche Höfe sind beim Aufbau teuer). Gibt fn(Stärke) zurück.</summary>
        Action<double> Hofbei(Kn wo, Func<Kn, Kn> bau) { var g = Isl.G(wo); g.An = false; bool da = false; return v => { v = Klemm(v); if (v < .004) { g.An = false; return; } if (!da) { da = true; bau(g); } g.An = true; g.Deck = v; }; }
        /// <summary>Behälter auf der Seite samt Zeichenfläche in Seiten-Maßen.</summary>
        (Kn E, Kn G) Behaelter(Kn wo, double x, double y, double w, double h) { var e = Isl.El(I($"left:{F2(x)}px;top:{F2(y)}px;width:{F2(w)}px;height:{F2(h)}px"), wo); var g = Isl.G(e); g.Lage(-x, -y); return (e, g); }

        internal virtual double RollX => 8;
        sealed class Rolle { public Kn F, I; public Roller R; public double Y0, H; public bool An; public double Weg => R?.Weg ?? 0; }
        /// <summary>Fläche von y0 bis y0+h über die ganze Breite. Ist der Inhalt höher, rollt sie mit dem Mausrad und läuft oben und unten weich aus.</summary>
        Rolle Rollen(Ct c, string key, double y0, double h, double ganz, bool vonUnten = false)
        {
            var b = c.X; var r = new Rolle { Y0 = y0, H = h, An = ganz > h + .5 }; r.F = Isl.El(I($"left:0;top:{F2(y0)}px;width:{BB}px;height:{F2(h)}px"), b.K); r.I = Isl.El(I($"left:0;top:0;width:{BB}px;height:{F2(Max(h, ganz))}px"), r.F); if (!r.An) return r;
            string mk = "roll:" + b.B.Zustand + ":" + key; double max = ganz - h; bool war = Isl.Merk.TryGetValue(mk, out var stand); Isl.Merk.TryGetValue(mk + ":max", out var warMax);
            if (!b.B.Neubau) Isl.Merk[mk] = vonUnten ? max : 0; else if (vonUnten && (!war || stand >= warMax - 2)) Isl.Merk[mk] = max; Isl.Merk[mk + ":max"] = max;   // neue Zeilen im Chat: unten bleiben
            r.R = new Roller(Isl, b.B, key, r.F, r.I, ganz, 44);
            var maske = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, 0), EndPoint = new Point(0, h) }; double s = Min(.4, 13 / h); GradientStop St(double wo) { var g = new GradientStop(Colors.Black, wo); maske.GradientStops.Add(g); return g; } var o = St(0); St(s); St(1 - s); var u = St(1); r.F.OpacityMask = maske;
            var leiste = Isl.G(b.K); double lang = h - 8, griff = Max(18, lang * r.R.Teil); Re(leiste, RollX, y0 + 4, 2.6, lang, 1.3, "fein"); var g = Re(leiste, RollX, y0 + 4, 2.6, griff, 1.3, "ra"); g.Deck = .75; Stueck_(b, .2, p => leiste.Deck = p); double alt = -1;
            b.Immer.Add(t => { double w = r.Weg; if (w == alt) return; alt = w; byte A_(double v) => (byte)Round(255 * (1 - Klemm(v / 14))); o.Color = Color.FromArgb(A_(w), 0, 0, 0); u.Color = Color.FromArgb(A_(max - w), 0, 0, 0); g.Lage(0, F2((lang - griff) * r.R.Stand)); }); return r;
        }
        /// <summary>Eine Zeile eines rollenden Bausteins. Lege(y) bekommt ihre Lage auf der Seite, damit sie der Karte ausweicht.</summary>
        sealed class Reihe { public Kn E; public Action<double> Lege; public readonly List<Action<double>> Immer = new List<Action<double>>(); public List<Teil> Teile; }
        /// <summary>Baut nur, was zu sehen ist; beim Rollen kommen Zeilen dazu, weit entfernte verschwinden wieder.</summary>
        void Reihen(Ct c, Rolle r, double[] oben, double[] hoch, Func<int, Reihe> bau)
        {
            var b = c.X; var da = new Dictionary<int, Reihe>(); double war = double.NaN;
            void Sicht(bool spaet)
            {
                double w = r.Weg; if (w == war) return; war = w;
                for (int i = 0; i < oben.Length; i++)
                {
                    double y = r.Y0 + oben[i] - w; da.TryGetValue(i, out var q);
                    if (!r.An || y + hoch[i] > r.Y0 - 4 && y < r.Y0 + r.H + 4)
                    {
                        if (q == null) { int n = b.Teile.Count; da[i] = q = bau(i); q.Teile = b.Teile.Skip(n).ToList(); if (spaet) foreach (var s in q.Teile) { s.P = 1; s.Setz(1); } }
                        q.Lege(y);
                    }
                    else if (q != null && (y + hoch[i] < r.Y0 - r.H || y > r.Y0 + 2 * r.H)) { q.E.Fort(); foreach (var s in q.Teile) b.Teile.Remove(s); da.Remove(i); }
                }
            }
            Sicht(false); b.Immer.Add(t => { Sicht(t > .9); foreach (var q in da.Values) foreach (var f in q.Immer) f(t); });
        }

        static readonly Dictionary<(string, double, string, double, int), string[]> umbrueche = new Dictionary<(string, double, string, double, int), string[]>();
        /// <summary>Text in Zeilen teilen, auch überlange Wörter. hoechstens = so viele Zeilen, dann „…“.</summary>
        string[] Umbruch(string s, double px, string stil, double max, int hoechstens = 0)
        {
            var key = (s ??= "", px, stil, max, hoechstens); if (umbrueche.TryGetValue(key, out var fertig)) return fertig; if (umbrueche.Count > 300) umbrueche.Clear();
            var m = Isl.El(I($"font-size:{px}px;") + TEXT + stil, null); double B(string x) { m.Text = x; return m.Textbreite; } double leer = B("n n") - B("nn"); var l = new List<string>();
            foreach (var absatz in s.Replace("\r", "").Replace('\t', ' ').Split('\n'))
            {
                var z = new StringBuilder(); double b = 0;
                foreach (var wort in absatz.Split(' '))
                {
                    string w = wort; double bw = B(w); if (z.Length > 0 && b + leer + bw > max) { l.Add(z.ToString()); z.Clear(); b = 0; }
                    while (bw > max && w.Length > 1) { int n = Max(1, Min(w.Length - 1, (int)(w.Length * max / bw))); while (n > 1 && B(w.Substring(0, n)) > max) n--; l.Add(w.Substring(0, n)); w = w.Substring(n); bw = B(w); }
                    if (z.Length > 0) { z.Append(' '); b += leer; } z.Append(w); b += bw;
                }
                l.Add(z.ToString()); if (hoechstens > 0 && l.Count > hoechstens) break;
            }
            if (hoechstens > 0 && l.Count > hoechstens) { l.RemoveRange(hoechstens, l.Count - hoechstens); l[hoechstens - 1] = l[hoechstens - 1].TrimEnd('.', ' ', ',') + "…"; }
            return umbrueche[key] = l.ToArray();
        }

        // ================= Aufbau einer Seite =================
        /// <summary>Die gewohnte Ansicht im Rahmen: braucht die ganze Breite, die Karte macht sich klein.</summary>
        static bool Gewohnt(Seite s) => s != null && s.Bloecke.Any(b => b is Eigen e && !e.Rahmen);
        static bool Leer(string s) => string.IsNullOrEmpty(s);

        /// <summary>Höhe eines Bausteins: mindestens, höchstens und so klein darf er werden, wenn er dafür rollt.</summary>
        (double Min, double Max, double Boden) Hoch(Baustein b, double frei)
        {
            (double, double, double) R_(double a, double z, double boden) => (a, z, Min(a, boden)); double Z(int n, double je, double l) => n * je + (n - 1) * l;
            switch (b)
            {
                case Liste l: { int n = l.Zeilen.Count; return n == 0 ? (78, 150, 26) : R_(Z(n, 32, 5), Z(n, l.Zeilen.Any(q => !Leer(q.U) || q.W.HasValue) ? 45 : 36, 7), n == 1 ? 32 : 92); }
                case Regler r: return R_(r.Zeilen.Count * 33, r.Zeilen.Count * 40, 74);
                case Raster r: { int n = (r.Felder.Count + r.Spalten - 1) / Max(1, r.Spalten); return n == 0 ? (78, 150, 60) : R_(n * 66, n * 98, 70); }
                case Kurve _: return (66, 100, 58);
                case Ringe _: return (78, 98, 70);
                case Textfeld t: return t.Eigen != null ? (110, frei, 80) : t.Form == "laufend" ? (118, 156, 90) : R_(t.Zeilen.Count * 25 + 24, t.Zeilen.Count * 29 + 30, 92);
                case Chat q: { double h = ChatLage(q, OBEN, 1e9).Ganz; return (130, Klemm(h, 160, Max(160, frei)), 90); }
                case Eingabe _: return (32, 34, 32);
                case Knoepfe _: return (31, 36, 31);
                case Monat m: { double k = MonatKopf(m); return k > 0 ? (136, 156, 130) : (126, 140, 118); }
                case Uhren u: { int n = Max(1, (u.Orte.Count + 1) / 2); return R_(n * 90, n * 112.5, 90); }
                case PlayerTeil p: { double z = Leer(p.Zeile) && Leer(p.Danach) ? 0 : 34; return (152 + z, 164 + z, 146 + z); }
                case Eigen e: return e.Key == "spiegel" ? (150, Max(180, frei - 60), 100) : (150, frei, 100);
                default: return (30, 30, 30);
            }
        }

        // Platz für Kopf und Inhalt; ein Schrein hat keine Karte und deshalb andere Maße
        internal virtual double SeitenLinks => LINKS;
        internal virtual double KopfX => 55;
        internal virtual double KopfEnde => 340 + DX;
        internal virtual (double X, double B) GewohntOrt => (20, 442 + DX);
        /// <summary>Ab hier ist die volle Breite frei.</summary>
        internal virtual double Sprung => KY + KR + 1;
        /// <summary>Die wichtigste Zahl der Seite: hier steht sie in der Karte.</summary>
        internal virtual void Kopfzahl(Bx x, Seite s) { if (x.B.Neubau) SetzeInstrument(InstrumentVon(x.B.Zustand, s)); }

        /// <summary>Eine Seite: Kopf mit Zurück und Titel, dann die Bausteine von oben nach unten. Die Hauptzahl steht in der Karte.</summary>
        internal virtual void SeiteBauen(Bx x, Seite s)
        {
            Kopfzahl(x, s);
            var c = new Ct { X = x, S = s, Unten = x.B.M.H - 13, Links = SeitenLinks }; ZurueckKnopf(x); double re = KopfEnde; if (s.Alles != null) re = AllesKnopf(c, s.Alles) - 8; Text(x, KopfX, 15.5, s.Titel ?? "", 18, "w", FETT, .1, 6, re - KopfX);
            if (Gewohnt(s)) { var g = s.Bloecke.OfType<Eigen>().First(e => !e.Rahmen); var (platz, _) = Behaelter(x.K, GewohntOrt.X, 47, GewohntOrt.B, Max(20, c.Unten + 4 - 47)); Auftritt_(c, platz, null, true, 20); if (g.Element != null) Isl.Haenge(platz, g.Key, g.Element); return; }
            var B = s.Bloecke; if (s.Key == "battery") c.Links = Akkuplatz(c); int n = B.Count; if (n == 0) { LeerBau(c, "Hier ist noch nichts", OBEN, 150); return; }
            const double l = 9; double frei = c.Unten - OBEN - l * (n - 1); var m = B.Select(b => Hoch(b, frei)).ToArray();
            int kn = B.FindIndex(b => b is Knoepfe k && k.Felder.Count > 1); double rest = frei - m.Sum(q => q.Min);
            if (kn >= 0 && rest > 58 && !B.Any(b => b is Textfeld || b is Eigen)) { m[kn] = (82, 82, 82); rest -= 51; }
            double[] hoch; if (rest >= 0) { double lust = m.Sum(q => q.Max - q.Min), v = Klemm(rest / Max(1, lust)); hoch = m.Select(q => q.Min + (q.Max - q.Min) * v).ToArray(); }
            else { double spiel = m.Sum(q => q.Min - q.Boden), v = Klemm(-rest / Max(1, spiel)); hoch = m.Select(q => q.Min - (q.Min - q.Boden) * v).ToArray(); double zu = frei / Max(1, hoch.Sum()); if (zu < 1) hoch = hoch.Select(h => h * zu).ToArray(); }
            rest = Max(0, frei - hoch.Sum()); double y = OBEN, breit = Sprung;
            for (int i = 0; i < n; i++)
            {
                var b = B[i]; if (i > 0 && y > 96 && y < breit && (b is Raster || b is Kurve || b is Knoepfe || b is Ringe || b is Eingabe || b is Liste e && e.Zeilen.Count == 1) && breit - y <= rest) { rest -= breit - y; y = breit; }
                double h = hoch[i]; string name = "b" + i + "_";
                switch (b)
                {
                    case Liste q: ListeBau(c, q, y, h, name); break;
                    case Regler q: ReglerBau(c, q, y, h, name); break;
                    case Raster q: RasterBau(c, q, y, h, name); break;
                    case Kurve q: KurveBau(c, q, y, h, name); break;
                    case Ringe q: RingeBau(c, q, y, h, name); break;
                    case Textfeld q: TextBau(c, q, y, h, name); break;
                    case Chat q: ChatBau(c, q, y, h, name); break;
                    case Eingabe q: EingabeBau(c, q, y, h, name); break;
                    case Knoepfe q: KnoepfeBau(c, q, y, h, name); break;
                    case Monat q: MonatBau(c, q, y, h, name); break;
                    case Uhren q: UhrenBau(c, q, y, h, name); break;
                    case PlayerTeil q: PlayerBau(c, q, y, h, name); break;
                    case Eigen q: EigenBau(c, q, y, h); break;
                }
                y += h + l;
            }
        }
        /// <summary>Kleine Kapsel im Kopf, öffnet die Ansicht mit allen Funktionen. Gibt ihren linken Rand zurück.</summary>
        internal virtual double AllesX => 292 + DX;
        double AllesKnopf(Ct c, Action tipp)
        {
            const double w = 48; double x = AllesX; var e = Isl.El(I($"left:{x}px;top:17px;width:{w}px;height:22px"), c.X.K); e.Klick = tipp; var st = Auftritt_(c, e, "alles"); Geometry d = Flaechenform(.5, .5, w - .5, 21.5, 11); var hof = Hofbei(e, q => Hof(Fl(q, d, "g"), 5)); Rand_(Fl(e, d, "kapsel"), "ra", 1);
            Wort(e, 0, 3.6, "Alles", 11.5, "w", FETT + "text-align:center;", w); c.X.Immer.Add(t => hof(.8 * st.F.V)); return x;
        }
        /// <summary>Nichts da: blasse Spirale mit dem Zeichen der Seite, darunter ein kurzer Satz.</summary>
        void LeerBau(Ct c, string s, double y0, double h)
        {
            double y1 = y0 + h, k = Kante(y0, y1), w = k - c.Links; var (e, g) = Behaelter(c.X.K, c.Links, y0, w, h); Auftritt_(c, e); if (h < 58) { var z = Umbruch(s, 12.5, "", w - 34, h > 34 ? 2 : 1); Zeichne(e, c.S.Z ?? "kreis", 13, h / 2, 16, "ra", 1.5).Deck = .8; Wort(e, 32, h / 2 - z.Length * 8, string.Join("\n", z), 12.5, "t2", "line-height:16px;"); return; } var zl = Umbruch(s, 13, "", w - 24, h > 110 ? 4 : 2); double ganz = 44 + zl.Length * 17, o = Max(0, (h - ganz) / 2), mx = c.Links + w / 2, my = y0 + o + 18;
            LeerZier(g, mx, my); Zeichne(g, c.S.Z ?? "kreis", mx, my, 18, "ra", 1.5).Deck = .8; Wort(e, 0, o + 42, string.Join("\n", zl), 13, "t2", "line-height:17px;text-align:center;", w);
        }

        internal virtual void LeerZier(Kn g, double mx, double my) { Li(g, Spirale(1.6, 20, 34, 2.4), "ra", 1.2, .22).Lage(mx, my); Kr(g, mx, my, 17, "kapsel", "ra2", 1.2); }

        // ================= Liste =================
        /// <summary>Folgt eine Platte bis y1 der runden Karte?</summary>
        internal virtual bool Schmiegt(double y1) => y1 <= 126;
        /// <summary>Zarte Linie oben in jeder Zeile und die Fassung ihres Zeichens.</summary>
        internal virtual Kn Zeilenlinie(Kn e) => Li(e, null, "ra", .7, .22, false);
        internal virtual Weg Zeilengravur(double w, double hz) => new Weg().M(40, 3.5).L(w - 22, 3.5);
        internal virtual Kn Fassung(Kn wo, double x, double y, double r, string fuell) => Kr(wo, x, y, r, fuell);
        static readonly Geometry KREUZ = Weg.Aus("M5,5 L13,13 M13,5 L5,13"), HAKEN = Weg.Aus("M2.5,8.4 L6.4,12 L13.5,4.2");
        void ListeBau(Ct c, Liste b, double y0, double h, string name)
        {
            int n = b.Zeilen.Count; if (n == 0) { LeerBau(c, b.Leer, y0, h); return; } bool zwei = b.Zeilen.Any(q => !Leer(q.U) || q.W.HasValue); double l = Klemm(h * .03, 4, 7), hz = (h - (n - 1) * l) / n; bool drei = b.Zeilen.Any(q => !Leer(q.U) && q.W.HasValue); if (hz < (drei ? 41 : 31)) { l = 5; hz = drei ? 42 : zwei ? 40 : 34; if (n == 1) hz = h; }
            var r = Rollen(c, name, y0, h, n * hz + (n - 1) * l); Reihen(c, r, Enumerable.Range(0, n).Select(i => i * (hz + l)).ToArray(), Enumerable.Repeat(hz, n).ToArray(), i => Zeile_(c, r, b.Zeilen[i], i * (hz + l), hz, name + i));
        }
        /// <summary>Platte mit Gravur, links die Fassung mit dem Zeichen; aktive Zeilen haben eine leuchtende Marke.</summary>
        Reihe Zeile_(Ct c, Rolle ro, Zeile q, double oben, double hz, string name)
        {
            var b = c.X; var rh = new Reihe(); bool an = q.An, fertig = q.Fertig; string t = q.T ?? "", u = q.U ?? "", re = q.R ?? "", gut = q.Fehler ? "rot" : "g"; var tipp = q.Tipp ?? q.Umlegen; bool hub = tipp != null || q.Rechts != null || q.Loeschen != null;
            var e = rh.E = Isl.El(I($"left:{c.Links}px;top:{F2(oben)}px;width:300px;height:{F2(hz)}px"), ro.I); e.Klick = tipp; e.Rechts = q.Rechts; var st = Auftritt_(c, e, hub ? name : null);
            var g = Isl.G(e); var platte = Fl(g, null, "platte", .9); var rand = Rand_(Fl(g, null, an ? "url(#t-zeile)" : null), q.Fehler ? "rot" : an ? "ra" : "ra2", an ? 1.2 : 1, an ? .9 : .75); var hell = Fl(g, null, "g"); hell.Deck = 0; var gravur_ = Zeilenlinie(e); var marke = Hof(Re(e, 3, 0, 3, 0, 1.5, gut), 3, gut);
            // Fassung mit Zeichen, Farbfeld, Bild oder Haken
            double r = Min(13.5, hz * .38), m = hz / 2, x = 11 + r, tl = 2 * r + 20; var fass = Rand_(Fassung(e, x, m, r, "kapsel"), q.Fehler ? "rot" : an || fertig ? "g" : "ra", 1.2);
            if (q.Z == "farbe" && q.Farbe is Color fc) fass.FuellFarbe(fc);
            else if (q.Bild != null) Rundbild(e, q.Bild, x, m, r - 1.6);
            else if (fertig) Li(e, new Weg().M(x - r * .42, m + .5).L(x - r * .1, m + r * .34).L(x + r * .46, m - r * .36), "g", 2.2).Attr("stroke-linejoin", "round");
            else if (q.Z == "kreis") Kr(e, x, m, r * .38, null, "t2", 1.5);
            else { var z = Zeichne(e, q.Z ?? "kreis", x, m, r * 1.24, q.Fehler ? "rot" : an ? "g" : "w", 1.4); if (q.Farbe is Color zc && !Isl.Dunkel && !q.Fehler) z.StrichFarbe(zc); }
            // Texte
            bool balken = q.W.HasValue, zwei = u != ""; double th = balken ? hz - 5 : hz, ty = zwei ? th / 2 - 15 : th / 2 - 8;
            var tt = Wort(e, tl, ty, t, 13, q.Fehler ? "rot" : fertig ? "t2" : "w", FETT + "line-height:16px;" + (fertig ? "text-decoration:line-through;opacity:.8;" : ""), 100); var uu = zwei ? Wort(e, tl, ty + 16, u, 11.5, "t2", "line-height:14px;", 100) : null;
            // Rechts: Schalter, daneben Wert oder ✕ (beim Drüberfahren)
            var rechts = new List<(Kn E, double Ab)>(); double ab = 12; Kn wert = null, weg = null;
            if (q.Schalter is bool ein)
            {
                var s = Isl.El(I($"top:{F2((th - 19) / 2)}px;width:34px;height:19px"), e); s.Klick = q.Umlegen; Geometry d = Flaechenform(.6, .6, 33.4, 18.4, 9); Rand_(Fl(s, d, "nut"), "ra2", 1.2); var voll_ = Hof(Rand_(Fl(s, d, "g3"), "g", 1.2), 3); var knopf = Kr(s, 0, 9.5, 5.6, "t2"); var hk = Kr(s, 0, 9.5, 5.6, "heiss"); var f = Dauer(b, name + "s" + t, ein ? 1 : 0, .3, .8); f.Ziel(ein ? 1 : 0);
                rh.Immer.Add(_ => { double v = f.V, kx_ = F2(9.5 + 15 * v); voll_.Deck = hk.Deck = Klemm(v); knopf.Lage(kx_, 0); hk.Lage(kx_, 0); }); rechts.Add((s, ab + 34)); ab += 44;
            }
            if (re != "" || q.Loeschen != null)
            {
                double rb = 0; if (re == "✓") { wert = Isl.El(I($"top:{F2((th - 16) / 2)}px;width:16px;height:16px"), e); Li(wert, HAKEN, "g", 2.2).Attr("stroke-linejoin", "round"); rb = 16; } else if (re != "") { wert = Wort(e, 0, (th - 16) / 2, re, 12.5, q.Fehler ? "rot" : an ? "g" : "t2", ZAHL + FETT + "line-height:16px;"); rb = wert.Textbreite; if (rb > 120) { wert.Attr("text-overflow", "ellipsis"); wert.B = rb = 120; } }
                if (wert != null) rechts.Add((wert, ab + rb));
                if (q.Loeschen != null) { weg = Isl.El(I($"top:{F2((th - 22) / 2)}px;width:22px;height:22px"), e); weg.Klick = q.Loeschen; var fw_ = Dauer(b, name + "x", 0, .2, 1); weg.Rein = () => fw_.Ziel(1); weg.Raus = () => fw_.Ziel(0); var kr_ = Kr(weg, 11, 11, 9, "kapsel", "ra2", 1); var rot = Kr(weg, 11, 11, 9, null, "rot", 1.2); Li(weg, KREUZ, "t2", 1.8).Lage(2, 2); rh.Immer.Add(_ => rot.Deck = Klemm(fw_.V)); rechts.Add((weg, ab + 20)); rb = Max(rb, 16); }
                ab += rb + 10;
            }
            Kn bahn = null, voll = null, kopf = null; Feder fw = null; double x0 = tl, x1 = 0, yb = hz - 6.5, warV = -1; if (balken) { bahn = Li(e, null, "ra2", 2.6, .6); voll = Li(e, null, gut, 2.6); kopf = Hof(Kr(e, 0, yb, 2.8, "heiss"), 3, gut); fw = Dauer(b, name + "w" + t, Klemm(q.W.Value), .4, 1); fw.Ziel(Klemm(q.W.Value)); }
            double breit = -1; object form = null;
            rh.Lege = y =>
            {
                double k = ro.An ? KanteWeich(y, y + hz) : Kante(y, y + hz), w = F2(k - c.Links); bool rund = Schmiegt(y + hz); object neu = rund ? (object)y : (w, 0);
                if (!neu.Equals(form)) { form = neu; Geometry d = rund ? Platte(y, y + hz, 11, c.Links) : Flaechenform(0, 0, w, hz, 11); g.Lage(rund ? -c.Links : 0, rund ? -y : 0); platte.D = rand.D = hell.D = d; }
                if (w == breit) return; breit = w; e.B = w; foreach (var (z, a) in rechts) z.Links = w - a; tt.B = Max(10, w - tl - ab); if (uu != null) uu.B = tt.B; gravur_.D = Zeilengravur(w, hz); if (balken) { x1 = w - 14; warV = -1; bahn.D = new Weg().M(x0, yb).L(x1, yb); }
            };
            rh.Immer.Add(zeit =>
            {
                double hv = Klemm(st.F?.V ?? 0), v = Max(an ? .72 : 0, hv) * hz * .62; marke.An = v > .5; if (v > .5) { marke.H = F2(v); marke.Y = F2(m - v / 2); } hell.Deck = .09 * hv; if (weg != null) { weg.Deck = hv; if (wert != null) wert.Deck = 1 - hv; }
                if (balken) { double p = F2(Misch(x0, x1, Klemm(fw.V) * Sinus(R.Stueck(zeit, .2, .75)))); if (p != warV) { warV = p; voll.D = new Weg().M(x0, yb).L(Max(p, x0 + .01), yb); kopf.Cx = p; } }
            });
            return rh;
        }

        // ================= Regler =================
        void ReglerBau(Ct c, Regler b, double y0, double h, string name)
        {
            int n = b.Zeilen.Count; if (n == 0) { LeerBau(c, "Hier ist noch nichts", y0, h); return; } double hz = h / n; if (hz < 32.5 && n > 1) hz = 36; var r = Rollen(c, name, y0, h, n * hz);
            Reihen(c, r, Enumerable.Range(0, n).Select(i => i * hz).ToArray(), Enumerable.Repeat(hz, n).ToArray(), i => Regler_(c, r, b.Zeilen[i], i * hz, hz, name + i, i == 0 && c.S.Haupt.Wert == b.Zeilen[i].W));
        }
        internal virtual void GriffBau(Kn g) { Kr(g, 0, 0, 9, "s2", "ra", 1.6); Kr(g, 0, 0, 3.6, "g"); }
        /// <summary>So breit ist eine Zelle im Regler.</summary>
        internal virtual double Reglerzelle => 13;
        /// <summary>Energieleitung aus Zellen mit einer Scheibe als Griff.</summary>
        Reihe Regler_(Ct c, Rolle ro, Schieber q, double oben, double hz, string name, bool haupt)
        {
            var b = c.X; var rh = new Reihe(); var e = rh.E = Isl.El(I($"left:{c.Links}px;top:{F2(oben)}px;width:300px;height:{F2(hz)}px"), ro.I); var st = Auftritt_(c, e, q.Setze != null ? name : null); var zug = Isl.El(I($"left:0;top:0;width:300px;height:{F2(hz)}px"), e); double yy = hz * .5 + 10, x0 = 4, x1 = 290, bz_ = 13, w0 = Klemm(q.W); int zahl = 0;
            var zeichen = Zeichne(e, q.Z ?? "kreis", 11, hz * .5 - 8, 14, "ra", 1.4); var tt = Wort(e, 25, hz * .5 - 16.5, q.T, 13, "w", FETT, 100); var zz = Wort(e, 0, hz * .5 - 16, q.Text, 13, w0 > 0 ? "g" : "t2", ZAHL + FETT + "text-align:right;", 84);
            if (q.Tipp != null) { var knopf = Isl.El(I($"left:0;top:{F2(Max(0, hz * .5 - 19))}px;width:23px;height:22px"), e); knopf.Klick = q.Tipp; var f = Dauer(b, name + "t", 0, .2, 1); knopf.Rein = () => f.Ziel(1); knopf.Raus = () => f.Ziel(0); var hell = Zeichne(e, q.Z ?? "kreis", 11, hz * .5 - 8, 14, "g", 1.4); rh.Immer.Add(_ => { hell.Deck = Klemm(f.V); hell.An = f.V > .01; }); }
            var hinten = Rand_(Fl(e, null, "nut"), "ra2", .8); var vorn = Hof(Isl.G(e), 2.6); var ganz = Fl(vorn, null, "g"); var teil = Re(vorn, 0, yy - 3.8, 0, 7.6, 1.8, "g"); var griff = Isl.G(e); var hof = Kr(griff, 0, 0, 13, "g"); hof.Deck = 0; GriffBau(griff); var wert = Dauer(b, name + "w" + q.T, w0, .2, 1); wert.Ziel(w0); double war = -1;
            if (q.Setze != null)
            {
                double zuletzt = double.NaN; void Zieh(Point p) { double v = Klemm((p.X - x0) / (x1 - x0)); if (v == zuletzt) return; zuletzt = v; wert.Ziel(v); zz.Text = q.Schreibe?.Invoke(v) ?? Round(v * 100) + " %"; zz.Farbe = Pi(v > 0 ? "g" : "t2"); if (haupt) instrumente.LastOrDefault(i => i.Key == b.B.Zustand)?.Wert.Ziel(v); q.Setze(v); }
                zug.Runter = zug.Zieht = Zieh; zug.Zeiger = true;
            }
            rh.Lege = y =>
            {
                double k = ro.An ? KanteWeich(y, y + hz) : Kante(y, y + hz), w = F2(k - c.Links); if (w == e.B && zahl > 0) return; e.B = zug.B = w; x1 = w - 6; zahl = Max(1, (int)Floor((x1 - x0) / Reglerzelle)); bz_ = (x1 - x0) / zahl; war = -1; zz.Links = w - 6 - 84; tt.B = Max(20, w - 25 - 12 - Max(34, zz.Textbreite));
                var d = new Weg(); for (int j = 0; j < zahl; j++) Flaechenform(x0 + j * bz_, yy - 5.5, x0 + (j + 1) * bz_ - 2.4, yy + 5.5, 3, d); hinten.D = d;
            };
            rh.Immer.Add(t =>
            {
                double v = F2(Klemm(wert.V * Sinus(R.Stueck(t, .16, .6))) * zahl), hv = Klemm(st.F?.V ?? 0); hof.Deck = .28 * hv; griff.Lage(F2(Klemm(x0 + v * bz_ - 1.2, x0 + 8, x1 - 8)), yy, 0, F2(1 + .14 * (st.F?.V ?? 0))); if (v == war) return; int alt = war < 0 ? -1 : (int)Floor(war), n = (int)Floor(v); war = v;
                if (n != alt) { ganz.An = n > 0; if (n > 0) { var d = new Weg(); for (int j = 0; j < n; j++) Rechteck(x0 + j * bz_ + 1.7, yy - 3.8, x0 + (j + 1) * bz_ - 4.1, yy + 3.8, 1.8, d); ganz.D = d; } }
                double tb = (bz_ - 5.8) * (v - n); teil.An = n < zahl && tb > .6; if (teil.An) { teil.X = x0 + n * bz_ + 1.7; teil.B = tb; }
            });
            return rh;
        }

        // ================= Raster und Kacheln: schwebende Inseln =================
        internal sealed class Ei { public Kn K, Name; public double X, Y; public Action Lege_; public void Lege(double x, double y) { X = x; Y = y; Lege_(); } public void Breit(double b) { b = Max(20, F2(b)); if (Name.B == b) return; Name.B = b; Name.Links = 28 - b / 2; } }
        void RasterBau(Ct c, Raster b, double y0, double h, string name)
        {
            int sp = Max(1, b.Spalten), n = (b.Felder.Count + sp - 1) / sp; if (n == 0) { LeerBau(c, b.Leer, y0, h); return; } double hz = h / n; if (hz < 65 && n > 1) hz = 72; var r = Rollen(c, name, y0, h, n * hz);
            Reihen(c, r, Enumerable.Range(0, n).Select(i => i * hz).ToArray(), Enumerable.Repeat(hz, n).ToArray(), j =>
            {
                var teil = b.Felder.Skip(j * sp).Take(sp).ToList(); var rh = new Reihe(); var e = rh.E = Isl.El(I($"left:0;top:{F2(j * hz)}px;width:{BB}px;height:{F2(hz)}px"), r.I); double yy = Max(20, hz / 2 - 10); Kn weg = null;
                if (teil.Count > 1) { weg = Li(e, null, "ra", 1.2, 1, false); weg.StrichDeck = .45; Stueck_(c.X, .1, p => weg.Deck = p); }
                var inseln = teil.Select((f, i) => Eiland(c, e, f, 0, yy, name + j + "_" + i, 60, j * 5 + i + 2, -1, false, rh.Immer)).ToArray(); double war = -1;
                rh.Lege = y => { double k = r.An ? KanteWeich(y, y + hz) : Kante(y, y + hz), bw = (k - c.Links) / sp; if (bw == war) return; war = bw; for (int i = 0; i < inseln.Length; i++) { inseln[i].Breit(bw - 4); inseln[i].Lege(c.Links + bw * (i + .5), yy); } if (weg != null) weg.D = new Weg().M(c.Links + bw * .5, yy).L(c.Links + bw * (inseln.Length - .5), yy); }; return rh;
            });
        }
        /// <summary>Schwebende Insel mit Scheibe: Kachel der Übersicht und Baustein „Raster“. x,y = Mitte der Scheibe.</summary>
        internal virtual Ei Eiland(Ct c, Kn wo, Feld f, double x, double y, string key, double breit, int seed, double warte, bool kachel, List<Action<double>> immer = null)
        {
            var b = c.X; var z = Zufall(seed * 7 + 3); double r() => z(); bool an = f.An; var k = Isl.El("width:56px;height:62px", wo); k.Klick = f.Tipp; k.Rechts = f.Rechts; if (f.Tipp == null) k.Geh = f.Geh; bool hub = k.Klick != null || k.Geh != null || k.Rechts != null; Feder fe = hub ? Dauer(b, key, 0, .26, .8) : null; if (hub) { k.Rein = () => fe.Ziel(1); k.Raus = () => fe.Ziel(0); }
            var fels = new Weg().M(10, 27 + r() * 2); fels.L(15 + r() * 3, 38 + r() * 4); fels.L(20 + r() * 2, 37 + r() * 2); fels.L(26 + r() * 4, 45 + r() * 2); fels.L(34 + r() * 2, 37 + r() * 3); fels.L(39 + r() * 3, 38 + r() * 3); fels.L(46, 27 + r() * 2).Z();
            if (!Pro) Rand_(Fl(k, fels, "s2"), "ra2", 1).Attr("stroke-linejoin", "round"); var schein = Hofbei(k, q => Hof(Kr(q, 28, 21, 20, "g"), 6)); Kr(k, 28, 21, 19.2, "s2", an ? "g" : "ra", an ? Je(1.8, 1.2) : Je(1.4, .9)); if (!Pro) Kr(k, 28, 21, 16.2, "kapsel", "ra2", .8); string t = f.T ?? "", zf = an ? "g" : "w";
            int ziffern = 0; while (ziffern < t.Length && char.IsDigit(t[ziffern])) ziffern++;
            if (f.Bild != null) Rundbild(k, f.Bild, 28, 21, 14.4);
            else if (kachel && f.Z == "mehr") foreach (int d in new[] { -1, 0, 1 }) Kr(k, 28 + d * 5.4, 21, 1.7, "w");
            else if (kachel && KACHEL.TryGetValue(f.Z ?? "", out var linien)) { var q = Li(k, Weg.Aus(linien), "w", 1.9); q.Attr("stroke-linejoin", "round"); q.Lage(17.2, 10.2, 0, .9); }
            else if (f.Z == "uhr" && ziffern > 0 && ziffern < 4 && t.Substring(ziffern).StartsWith(" Min")) Tx(k, 28, 26.6, t.Substring(0, ziffern), ziffern > 2 ? 13 : 16, zf);
            else Zeichne(k, f.Z ?? "kreis", 28, 21, 19, zf, 1.6);
            var name = Wort(k, 28 - breit / 2, 47, t, 11.5, zf, FETT + "line-height:14px;text-align:center;", breit); double sy = 0, ph = r() * 6; var ei = new Ei { K = k, Name = name };
            ei.Lege_ = () => { k.Links = F2(ei.X - 28); k.Oben = F2(ei.Y - 21); }; ei.Lege(x, y); void Schweb() => k.Lage(0, F2(sy - 3 * (fe?.V ?? 0) + .7 * Sin(Isl.T * .9 + ph)));
            Stueck_(b, warte >= 0 ? warte : .1 + Min(.3, c.N++ * .035), p => { k.Deck = p * 2.4; sy = (1 - p) * 96; Schweb(); }, .24, q => Federweg(q, .5, .68)); (immer ?? b.Immer).Add(_ => { Schweb(); schein((fe?.V ?? 0) + (an ? .22 + .08 * Sin(Isl.T * 1.6) : 0)); }); return ei;
        }

        // ================= Knöpfe =================
        /// <summary>Wenig Platz: Kapseln. Viel Platz: große Scheiben wie Geräte.</summary>
        internal virtual void KnoepfeBau(Ct c, Knoepfe b, double y0, double h, string name)
        {
            int n = b.Felder.Count; if (n == 0) return; double k = Kante(y0, y0 + h);
            if (h > 60)
            {
                double bw = Min(118, (k - c.Links) / n), x0 = (c.Links + k) / 2 - bw * n / 2; Weg kerben = new Weg(); for (int j = 0; j < 8; j++) Speiche(22.4, 24.4, j * 45, kerben); Geometry ker = kerben;
                for (int i = 0; i < n; i++)
                {
                    var q = b.Felder[i]; bool voll = q.Haupt; var e = Isl.El(I($"left:{F2(x0 + i * bw)}px;top:{F2(y0)}px;width:{F2(bw)}px;height:{F2(h)}px"), c.X.K); e.Klick = q.Tipp; e.Rechts = q.Rechts; if (q.Tipp == null) e.Geh = q.Geh; double mx = bw / 2; const double my = 28; var st = Auftritt_(c, e, q.Tipp != null || q.Geh != null ? name + i : null, true, 34); string farbe = voll ? "knopfText" : q.An ? "g" : "w";
                    var hof = Hofbei(e, z => Hof(Kr(z, mx, my, 26, "g"), 7)); Kr(e, mx, my, 25.5, "s2", "ra", 1.6); Li(e, ker, "ra2", 2, 1, false).Lage(mx, my); Kr(e, mx, my, 20, voll ? "knopf" : "kapsel", voll || q.An ? "g" : "ra2", 1.2); if (q.Bild != null) Rundbild(e, q.Bild, mx, my, 18); else Zeichne(e, q.Z ?? "kreis", mx, my, 21, farbe, 1.9);
                    Wort(e, 0, 59, q.T, 12.5, voll || q.An ? "g" : "w", FETT + "line-height:16px;text-align:center;", bw); c.X.Immer.Add(t => hof((st.F?.V ?? 0) * .8 + (voll ? .16 + .06 * Sin(Isl.T * 1.8) : 0)));
                }
                return;
            }
            const double l = 8; double w = Min(164, (k - c.Links - l * (n - 1)) / n);
            for (int i = 0; i < n; i++)
            {
                var q = b.Felder[i]; bool voll = q.Haupt; var e = Isl.El(I($"left:{F2(c.Links + i * (w + l))}px;top:{F2(y0)}px;width:{F2(w)}px;height:{F2(h)}px"), c.X.K); e.Klick = q.Tipp; e.Rechts = q.Rechts; if (q.Tipp == null) e.Geh = q.Geh; var st = Auftritt_(c, e, q.Tipp != null || q.Geh != null ? name + i : null, true, 18); Geometry d = Knopfform(w, h);
                var hof = Hofbei(e, z => Hof(Fl(z, d, "g"), 7)); Rand_(Fl(e, d, voll ? Knopffarben.Voll : Knopffarben.Leer), voll || q.An ? "g" : "ra", 1.2); string farbe = voll ? Knopffarben.Text : q.An ? "g" : "w"; var s = Wort(e, 0, h / 2 - 8, q.T, 13, farbe, FETT + "line-height:16px;"); double bt = s.Textbreite, max = w - 23 - 18; if (bt > max) { s.Attr("text-overflow", "ellipsis"); s.B = bt = Max(8, max); } double x = (w - bt - 23) / 2; s.Links = x + 23;
                if (q.Bild != null) Rundbild(e, q.Bild, x + 8, h / 2, 8); else Zeichne(e, q.Z ?? "kreis", x + 8, h / 2, 16, voll ? Knopffarben.Text : "g", 1.7); c.X.Immer.Add(t => hof((st.F?.V ?? 0) * .8));
            }
        }
        internal virtual Geometry Knopfform(double w, double h) => Rechteck(0, 0, w, h, h / 2);
        /// <summary>Flache Knöpfe: Füllung vom Hauptknopf, seine Schrift, Füllung der übrigen.</summary>
        internal virtual (string Voll, string Text, string Leer) Knopffarben => ("knopf", "knopfText", "kapsel");

        // ================= Kurve und Ringe =================
        void KurveBau(Ct c, Kurve b, double y0, double h, string name)
        {
            var X_ = c.X; double y1 = y0 + h, k = Kante(y0, y1), w = k - c.Links; var (e, g) = Behaelter(X_.K, c.Links, y0, w, h); Auftritt_(c, e); Rand_(Fl(g, y1 > 126 && y0 < KY + KR ? Flaechenform(c.Links, y0, k, y1, 14) : Platte(y0, y1, 14, c.Links), "kapsel"), "ra2", 1).FuellDeck = .92;
            Wort(e, 13, 6, b.Text, 11.5, "t2", FETT, w - 80); Wort(e, 13, h - 18, b.Von, 10.5, "t2"); WortR(e, w - 13, h - 18, b.Bis, 10.5, "w"); var W = b.Werte; int n = W.Count; if (n < 2) { Wort(e, 0, h / 2 - 8, "Noch keine Werte", 12, "t2", "text-align:center;", w); return; }
            double hi = W.Max(), lo = W.Min(); double X(double i) => Misch(c.Links + 14, k - 16, i / (n - 1)); double Y(double v) => Misch(y1 - 26, y0 + 27, hi > lo ? (v - lo) / (hi - lo) : .5);
            var d = new Weg().M(X(0), Y(W[0])); for (int i = 1; i < n; i++) { double m = (X(i - 1) + X(i)) / 2; d.C(m, Y(W[i - 1]), m, Y(W[i]), X(i), Y(W[i])); } Geometry bahn = d; int sprung = Max(1, (int)Ceiling(n / 16.0)); var st = new Weg(); for (int i = 0; i < n; i += sprung) Rechteck(X(i) - .6, y1 - 24, X(i) + .6, y1 - 20, .6, st); Fl(g, st, "w", .4);
            var fl = Fl(g, d.L(X(n - 1), y1 - 25).L(X(0), y1 - 25).Z(), "url(#t-kurve)"); double L = new Wegtafel(bahn, false).Length; var li = Hof(Li(g, bahn, "g", 2.2), 3); var p = Kr(g, X(n - 1), Y(W[n - 1]), 0, "heiss", "g", 1.6);
            // Drüberfahren zeigt den Wert an dieser Stelle
            var fz = Dauer(X_, name, 0, .2, 1); var zeig = Isl.G(g); var lot = Li(zeig, new Weg().M(0, y0 + 24).L(0, y1 - 26), "ra", 1, .6); var pkt = Kr(zeig, 0, 0, 3.4, "heiss", "g", 1.6); var zahl = Wort(e, w - 90, 5, "", 12.5, "g", ZAHL + FETT + "text-align:right;", 77); int war = -1;
            e.Rein = () => fz.Ziel(1); e.Raus = () => fz.Ziel(0); e.Ueber = q => { int i = (int)Klemm(Round((q.X - 14) / Max(1, w - 30) * (n - 1)), 0, n - 1); if (i == war) return; war = i; lot.Lage(X(i), 0); pkt.Lage(X(i), Y(W[i])); zahl.Text = W[i].ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + b.Einheit; };
            X_.Immer.Add(t => { double q = Sinus(R.Stueck(t, .18, .75)), a = Klemm(q * 5 - 4); li.An = q > .01; if (q >= 1) li.Muster(null); else li.Muster(F2(L * q), L * 2); fl.Deck = q * 1.6 - .6; p.Rund = F2(3.2 * a + .4 * Sin(Isl.T * 2.4) * a); zeig.An = fz.V > .01 && war >= 0; zeig.Deck = fz.V; zahl.Deck = zeig.An ? fz.V : 0; });
        }
        internal virtual void RingeBau(Ct c, Ringe b, double y0, double h, string name)
        {
            int n = b.Teile.Count; if (n == 0) return; double k = Kante(y0, y0 + h), bw = (k - c.Links) / n, R0 = Max(9, Min(31, Min(h / 2 - 11, bw / 2 - 5))); const int m = 12;
            for (int i0 = 0; i0 < n; i0++)
            {
                int i = i0; var q = b.Teile[i]; string farbe = q.Warnt ? "rot" : "g"; var e = Isl.El(I($"left:{F2(c.Links + i * bw)}px;top:{F2(y0)}px;width:{F2(bw)}px;height:{F2(h)}px"), c.X.K); e.Klick = q.Tipp; double mx = bw / 2, my = R0 + 3; var st = Auftritt_(c, e, q.Tipp != null ? name + i : null, true, 18); Kr(e, mx, my, R0 + 2.5, "kapsel", q.Warnt ? "rot" : "ra", 1.1);
                var z = Isl.G(e); z.Lage(mx, my); Action<Weg, int> seg = (w, j) => Bogen(R0 - 2.6, j * 30 + 3, (j + 1) * 30 - 3, w); Li(z, Alle(m, seg), "ra2", 4.6, .45, false); var an = new Leuchten(Li(z, null, farbe, 4.6, 1, false), Li(z, null, farbe, 4.6, 1, false), m, seg);
                double px = Leer(q.Text) ? 13 : Min(q.Text.Length > 5 ? 11.5 : 13, (2 * R0 - 13) / (q.Text.Length * .52)); Wort(e, 0, R0 - 5, q.Text, F2(px), q.Warnt ? "rot" : "w", ZAHL + FETT + "line-height:16px;text-align:center;", bw); Wort(e, 0, 2 * R0 + 8, q.T, 11.5, "t2", "line-height:15px;text-align:center;", bw);
                var f = Dauer(c.X, name + "w" + i + q.T, Klemm(q.W), .5, 1); f.Ziel(Klemm(q.W)); c.X.Immer.Add(t => an.Setze(F2(f.V * m * Sinus(R.Stueck(t, .2 + i * .05, .8 + i * .05)))));
            }
        }

        // ================= Text, Notiz, Terminal, Teleprompter =================
        void TextBau(Ct c, Textfeld b, double y0, double h, string name)
        {
            double y1 = y0 + h, k = Kante(y0, y1); var (e, g) = Behaelter(c.X.K, c.Links, y0, RECHTS - c.Links, h); Auftritt_(c, e); Rand_(Fl(g, Platte(y0, y1, 16, c.Links), b.Form == "notiz" ? "platte" : "kapsel"), "ra2", 1.1).FuellDeck = .93; int n = b.Zeilen.Count; const string MONO = "font-family:Consolas,'Cascadia Mono',monospace;";
            if (b.Eigen != null)
            {
                var r = Frei(y0, y1, 12, c.Links); if (b.Form == "notiz") Li(g, Linien(r), "ra", .8, .2, false); var platz = Isl.El(I($"left:{F2(r.X - c.Links)}px;top:{F2(r.Y - y0)}px;width:{F2(r.Width)}px;height:{F2(r.Height)}px;font-size:14px;") + (b.Form == "terminal" ? MONO : TEXT), e); platz.Farbe = Pi("w"); Isl.Haenge(platz, b.EigenKey ?? "eigen:" + c.S.Key, b.Eigen); return;
            }
            if (n == 0) return; if (b.Form == "laufend") { Laufend(c, b, e, g, y0, h, k, name); return; }
            double hz = (h - 22) / n; bool roll = hz < 24.5 && n > 1; if (roll) hz = 25; var ro = Rollen(c, name, y0 + 11, h - 22, n * hz, b.Form == "terminal"); double rk = Kante(y0, y1);
            Reihen(c, ro, Enumerable.Range(0, n).Select(i => i * hz).ToArray(), Enumerable.Repeat(hz, n).ToArray(), i =>
            {
                string s = b.Zeilen[i] ?? ""; var rh = new Reihe(); var z = rh.E = Isl.El(I($"left:{c.Links}px;top:{F2(i * hz)}px;width:300px;height:{F2(hz)}px"), ro.I); Stueck_(c.X, .14 + Min(.3, i * .03), Sanft(z)); Kn linie = null, wort;
                if (b.Form == "terminal")
                {
                    bool befehl = s.StartsWith(">"); string rest = befehl ? s.Substring(1).TrimStart() : s; if (befehl) Wort(z, 18, hz / 2 - 9, ">", 14, "g", MONO + FETT); wort = Wort(z, befehl ? 33 : 18, hz / 2 - 9, befehl && rest == "_" ? "" : rest, 13.5, befehl ? "w" : "t2", MONO, 100);
                    if (befehl && rest == "_") { var q = Re(z, 33, hz / 2 - 7, 8, 14, 1, "g"); rh.Immer.Add(t => q.Deck = Isl.T * 1.7 % 1 < .55 ? 1 : .15); }
                }
                else { linie = Li(z, null, "ra", .8, .28, false); wort = Wort(z, 18, hz / 2 - 9, s, i > 0 ? 13.5 : 15, i > 0 ? "w" : "o", i > 0 ? "" : FETT, 100); }
                rh.Lege = y => { double w = (ro.An ? rk : Kante(y, y + hz)) - c.Links; wort.B = Max(10, w - wort.Links - 14); if (linie != null) linie.D = new Weg().M(16, hz - 2).L(w - 16, hz - 2); }; return rh;
            });
        }
        /// <summary>Zarte Schreiblinien hinter einer echten Notiz.</summary>
        static Weg Linien(Rect r) { var w = new Weg(); for (double y = r.Y + 24; y < r.Bottom; y += 24) w.M(r.X, y).L(r.Right, y); return w; }
        /// <summary>Teleprompter: Die Zeile, die gerade dran ist, leuchtet; lange Texte schieben sich mit.</summary>
        void Laufend(Ct c, Textfeld b, Kn e, Kn g, double y0, double h, double k, string name)
        {
            int n = b.Zeilen.Count; double hz = Max(29, (h - 8) / n), sicht = h - 8, ganz = n * hz, max = Max(0, ganz - sicht); var fenster = Isl.El(I($"left:0;top:4px;width:{F2(k - c.Links)}px;height:{F2(sicht)}px;overflow:hidden"), e); var innen = Isl.El(I($"left:0;top:0;width:{F2(k - c.Links)}px;height:{F2(ganz)}px"), fenster);
            var ort = Dauer(c.X, name, Klemm(b.Pos) * n, .6, 1); ort.Ziel(Klemm(b.Pos) * n); var m = Hof(Fl(g, Weg.Aus("M0,-6 L9,0 L0,6 Z"), "g"), 3); var zeilen = new Kn[n]; double war = -1; double Gleit(double v) { double j = Floor(v), f = Klemm((v - j) * 5); return j == 0 ? 0 : Misch(j - 1, j, Weich(f)); }
            c.X.Immer.Add(t =>
            {
                double v = Klemm(ort.V, 0, n - .001); if (v == war) return; war = v; double z = Gleit(v), roll = Klemm(z * hz - sicht * .3, 0, max); innen.Oben = F2(-roll); m.Lage(c.Links + 14, F2(y0 + 4 + hz * (z + .5) - roll)); int jetzt = (int)Floor(v); double f = Klemm((v - jetzt) * 5);
                for (int i = 0; i < n; i++) { bool da = (i + 1) * hz > roll - hz && i * hz < roll + sicht + hz; if (!da) { if (zeilen[i] != null) zeilen[i].An = false; continue; } var q = zeilen[i] ??= Wort(innen, 34, i * hz + hz / 2 - 11, b.Zeilen[i], 17, "w", FETT, k - c.Links - 44); q.An = true; q.Deck = i == jetzt ? jetzt == 0 ? 1 : Misch(.45, 1, f) : i < jetzt ? .38 : .62; }
            });
        }

        // ================= Chat und Eingabe =================
        sealed class Blase_ { public Spruch S; public string[] Zeilen; public double Y, W, H; }
        (List<Blase_> L, double Ganz, bool Roll) ChatLage(Chat b, double y0, double h)
        {
            List<Blase_> Lauf(bool eng) { var l = new List<Blase_>(); double y = 0; foreach (var q in b.Zeilen) { double max = q.Ich ? 236 : Min(300, (eng ? Kante(Min(y0, KY), KY) : Kante(y0 + y, y0 + y + 48)) - LINKS - 38); string fett = q.Ich ? FETT : ""; var z = Umbruch(q.T, 13, fett, max - 26); double w = z.Length > 1 ? max : Isl.El("font-size:13px;" + TEXT + fett, null, z[0]).Textbreite + 28; l.Add(new Blase_ { S = q, Zeilen = z, Y = y, W = w, H = z.Length * 17 + 14 }); y += z.Length * 17 + 24; } if (b.Denkt) l.Add(new Blase_ { Y = y, W = 54, H = 31 }); return l; }
            var a = Lauf(false); double ganz = a.Count == 0 ? 0 : a[a.Count - 1].Y + a[a.Count - 1].H; if (ganz <= h + .5) return (a, ganz, false); a = Lauf(true); return (a, a[a.Count - 1].Y + a[a.Count - 1].H + 2, true);
        }
        /// <summary>Energie-Kapseln: eigene leuchten, Antworten sind aus Stein mit Gravur.</summary>
        void ChatBau(Ct c, Chat b, double y0, double h, string name)
        {
            var (l, ganz, _) = ChatLage(b, y0, h); if (l.Count == 0) { LeerBau(c, b.Leer, y0, h); return; } var ro = Rollen(c, name, y0, h, ganz, true);
            Reihen(c, ro, l.Select(q => q.Y).ToArray(), l.Select(q => q.H).ToArray(), i =>
            {
                var q = l[i]; bool ich = q.S?.Ich == true; var rh = new Reihe(); var e = rh.E = Isl.El(I($"left:{c.Links + 30}px;top:{F2(q.Y)}px;width:{F2(q.W)}px;height:{F2(q.H)}px"), ro.I); Auftritt_(c, e, null, !ich, 20); var p = Rand_(Fl(e, Flaechenform(0, 0, q.W, q.H, Min(16, q.H / 2)), ich ? "knopf" : "platte"), ich ? "g" : "ra", 1.1);
                if (ich) Hof(p, 4); else { Kr(e, -18, 13, 11.5, "kapsel", "ra", 1.1); Zeichne(e, c.S.Z ?? "kreis", -18, 13, 14, "g", 1.4); }
                if (q.S != null) Wort(e, 14, 7, string.Join("\n", q.Zeilen), 13, ich ? "knopfText" : "w", "line-height:17px;" + (ich ? FETT : "")); else for (int j = 0; j < 3; j++) { int n = j; var pu = Kr(e, 15 + j * 12, 15.5, 3, "g"); rh.Immer.Add(t => { double v = .5 + .5 * Sin(Isl.T * 5 - n * .9); pu.Deck = .3 + .7 * v; pu.Lage(0, F2(-2.4 * v)); }); }
                rh.Lege = y => { if (ich) e.Links = F2((ro.An ? KanteWeich(y, y + q.H) : Kante(y, y + q.H)) - 8 - q.W); }; return rh;
            });
        }
        readonly Dictionary<string, string> getippt = new Dictionary<string, string>();
        void EingabeBau(Ct c, Eingabe b, double y0, double h, string name)
        {
            double k = Min(Kante(y0, y0 + h), RECHTS), w = k - c.Links, r = h / 2 - 4.5, x = w - r - 4.5, y = h / 2; var e = Isl.El(I($"left:{c.Links}px;top:{F2(y0)}px;width:{F2(w)}px;height:{F2(h)}px"), c.X.K); var st = Auftritt_(c, e, name); Geometry d = Flaechenform(0, 0, w, h, h / 2); Rand_(Fl(e, d, "kapsel"), "ra", 1.1); var hell = Li(e, d, "g", 1.6); hell.Deck = 0;
            // Beispieltext und Strich stehen nur da, solange nichts getippt ist; das Feld selbst ist echt
            var leer = Isl.El(I($"left:0;top:0;width:{F2(x - r - 8)}px;height:{F2(h)}px"), e); var strich = Re(leer, 15, h / 2 - 7.5, 1.8, 15, .9, "g"); Wort(leer, 23, h / 2 - 8.5, b.Text, 13, "t2", "", x - r - 34);
            string nr = "sende:" + b.Key; Isl.Merk.TryGetValue(nr, out var mal); string key = mal > 0 ? b.Key + "#" + mal : b.Key; var platz = Isl.El(I($"left:14px;top:0;width:{F2(x - r - 24)}px;height:{F2(h)}px;font-size:13px;") + TEXT, e); platz.Farbe = Pi("w"); var feld = new Eingabe { Key = key, Text = b.Text, Z = b.Z, Sende = b.Sende, Tippt = s => { getippt[b.Key] = s; b.Tippt?.Invoke(s); } }; Isl.Eingabefeld(platz, feld, leer); var haengt = Isl.Haengt[Isl.Haengt.Count - 1];
            var knopf = Isl.El(I($"left:{F2(x - r - 4)}px;top:0;width:{F2(2 * r + 8)}px;height:{F2(h)}px"), e); var f = Dauer(c.X, name + "k", 0, .2, .8); knopf.Rein = () => f.Ziel(1); knopf.Raus = () => f.Ziel(0); var hof = Hofbei(knopf, z => Hof(Kr(z, r + 4, y, r, "g"), 5)); Kr(knopf, r + 4, y, r, "knopf", "g", 1); Li(knopf, Weg.Aus("M0,5 V-4.6 M-4.2,-.8 L0,-5 L4.2,-.8"), "knopfText", 1.9).Lage(r + 4, y);
            knopf.Klick = () => { if (!getippt.TryGetValue(b.Key, out var s) || Leer(s = s?.Trim())) return; getippt[b.Key] = ""; Isl.Merk[nr] = ++mal; feld.Key = haengt.Key = b.Key + "#" + mal; b.Sende?.Invoke(s); };   // neuer Name = frisches, leeres Feld
            c.X.Immer.Add(t => { strich.Deck = Isl.T * 1.5 % 1 < .55 ? 1 : 0; hell.Deck = Klemm(st.F.V); hof(f.V); });
        }

        // ================= Kalender und Uhren =================
        static double MonatKopf(Monat m) => m.Zurueck != null || m.Weiter != null ? 18 : 0;
        void MonatBau(Ct c, Monat b, double y0, double h, string name)
        {
            double y1 = y0 + h, k = Kante(y0, y1), w = k - c.Links, kopf = MonatKopf(b), bw = (w - 14) / 7; int erster = ((b.Erster % 7) + 7) % 7, wochen = Max(4, (int)Ceiling((erster + b.Tage) / 7.0)); double hz = (h - 22 - kopf) / wochen; var (e, g) = Behaelter(c.X.K, c.Links, y0, w, h); Auftritt_(c, e); double X(int i) => 7 + bw * (i + .5);
            Rand_(Fl(g, y0 < 118 && y1 <= 200 ? Hugplatte(y0, y1, 14, c.Links) : Flaechenform(c.Links, y0, k, y1, 14), "kapsel"), "ra2", 1).FuellDeck = .9;
            if (kopf > 0)
            {
                Wort(e, 30, 5, b.Name, 13, "w", FETT + "text-align:center;", w - 60); void Pfeil(double x, string d, Action tipp, string n) { if (tipp == null) return; var p = Isl.El(I($"left:{F2(x)}px;top:3px;width:26px;height:21px"), e); p.Klick = tipp; var f = Dauer(c.X, name + n, 0, .2, 1); p.Rein = () => f.Ziel(1); p.Raus = () => f.Ziel(0); Li(p, Weg.Aus(d), "ra", 2); var hell = Li(p, Weg.Aus(d), "g", 2.2); c.X.Immer.Add(t => hell.Deck = Klemm(f.V)); }
                Pfeil(5, "M15,5.5 L9.5,10.5 L15,15.5", b.Zurueck, "z"); Pfeil(w - 31, "M11,5.5 L16.5,10.5 L11,15.5", b.Weiter, "v");
            }
            var tage = new[] { "Mo", "Di", "Mi", "Do", "Fr", "Sa", "So" }; for (int i = 0; i < 7; i++) Wort(e, X(i) - bw / 2, 5 + kopf, tage[i], 10.5, i > 4 ? "ra" : "t2", FETT + "text-align:center;", bw); Point Ort(int tag) { int p = erster + tag - 1; return new Point(X(p % 7), 19 + kopf + p / 7 * hz + hz / 2); }
            if (b.Wahl > 0 && b.Wahl <= b.Tage) { var o = Ort(b.Wahl); Kr(e, o.X, o.Y, hz / 2 + 1.6, null, "o", 1.5); } Kn schweb = null; if (b.Waehle != null) { schweb = Kr(e, 0, 0, hz / 2 + .6, "g"); schweb.Deck = 0; }
            for (int j = 1; j <= b.Tage; j++)
            {
                var o = Ort(j); int sp = (erster + j - 1) % 7; bool heute = j == b.Tag; if (heute) { var q = Hof(Kr(e, o.X, o.Y, 0, "g"), 4); c.X.Immer.Add(t => q.Rund = F2((hz / 2 + .4) * Klemm(Federweg(t - .25, .4, .6), 0, 1.2))); }
                var z = Wort(e, o.X - bw / 2, o.Y - 7.5, j.ToString(), 12, heute ? "stift" : sp > 4 ? "ra" : "w", ZAHL + "text-align:center;line-height:15px;" + (heute ? "font-weight:700;" : ""), bw); if (j < b.Tag) z.Deck = .55; if (b.Punkte.Contains(j) && !heute) Kr(e, o.X + 10.5, o.Y - 4, 2, "o");
            }
            if (b.Waehle == null) return; int drauf = 0; var fs = Dauer(c.X, name + "s", 0, .2, 1); var netz = Isl.El(I($"left:7px;top:{F2(19 + kopf)}px;width:{F2(w - 14)}px;height:{F2(hz * wochen)}px"), e); netz.Raus = () => { drauf = 0; fs.Ziel(0); };
            netz.Ueber = p => { int j = (int)Floor(p.Y / hz) * 7 + (int)Klemm(Floor(p.X / bw), 0, 6) - erster + 1; if (j == drauf) return; drauf = j >= 1 && j <= b.Tage ? j : 0; fs.Ziel(drauf > 0 ? 1 : 0); if (drauf > 0) { var o = Ort(drauf); schweb.Lage(o.X, o.Y); } }; netz.Klick = () => { if (drauf > 0) b.Waehle(drauf); }; c.X.Immer.Add(t => schweb.Deck = .28 * Klemm(fs.V));
        }
        void UhrenBau(Ct c, Uhren b, double y0, double h, string name)
        {
            int n = b.Orte.Count, rz = (n + 1) / 2; if (n == 0) { LeerBau(c, "Noch keine Orte", y0, h); return; } double hz = h / rz; if (hz < 84 && rz > 1) hz = Max(84, h / 2); var ro = Rollen(c, name, y0, h, rz * hz);
            Reihen(c, ro, Enumerable.Range(0, rz).Select(i => i * hz).ToArray(), Enumerable.Repeat(hz, rz).ToArray(), j =>
            {
                var rh = new Reihe(); var z = rh.E = Isl.El(I($"left:0;top:{F2(j * hz)}px;width:{BB}px;height:{F2(hz)}px"), ro.I); var karten = Enumerable.Range(j * 2, Min(2, n - j * 2)).Select(i => Uhr_(c, z, b.Orte[i], i, hz - 7, rh)).ToArray(); double war = -1;
                rh.Lege = y => { double k = ro.An ? KanteWeich(y, y + hz - 6) : Kante(y, y + hz - 6), bw = (k - c.Links - 8) / 2; if (bw == war) return; war = bw; for (int i = 0; i < karten.Length; i++) karten[i](c.Links + i * (bw + 8), bw); }; return rh;
            });
        }
        Action<double, double> Uhr_(Ct c, Kn wo, Uhr q, int i, double hh, Reihe rh)
        {
            var e = Isl.El(I($"width:150px;height:{F2(hh)}px"), wo); Auftritt_(c, e, null, true, 20); var platte = Rand_(Fl(e, null, q.Tag ? "platte" : "kapsel"), "ra2", 1); platte.FuellDeck = .92; double R0 = Min(32, hh / 2 - 9), mx = R0 + 9, my = hh / 2, tx = 2 * R0 + 19; var teile = (q.Zeit ?? "").Split(':'); int st = teile.Length > 1 && int.TryParse(teile[0], out int a) ? a : q.Wann.Hour, mi = teile.Length > 1 && int.TryParse(teile[1], out int m) ? m : q.Wann.Minute;
            Kr(e, mx, my, R0, q.Tag ? "k1" : "nut", "ra", 1.4); var u = Isl.G(e); u.Lage(mx, my); Li(u, Alle(12, (w, j) => { if (j % 3 != 0) Speiche(R0 - 4.6, R0 - 2.6, j * 30, w); }), "t2", 1, .6); Li(u, Alle(12, (w, j) => { if (j % 3 == 0) Speiche(R0 - 7, R0 - 2.6, j * 30, w); }), "ra", 1.8);
            var sz = Li(u, new Weg().M(0, 3).L(0, -R0 * .48), "w", 3); var mz = Li(u, new Weg().M(0, 4).L(0, -R0 * .72), "g", 2); Kr(u, 0, 0, 2.6, "o"); rh.Immer.Add(t => { double p = 1 - Federweg(t - .2 - i * .04, .6, .7); sz.Lage(0, 0, F2((st % 12 + mi / 60.0) * 30 - 60 * p)); mz.Lage(0, 0, F2(mi * 6 - 200 * p)); });
            var name = Wort(e, tx, hh / 2 - 27, q.T, 12.5, "t2", FETT, 70); var zeit = Wort(e, tx, hh / 2 - 10, q.Zeit, 19, "w", ZAHL + FETT); var l = Isl.G(e); l.Lage(tx, my + 14, 0, .62); l.Fuell = Pi(q.Tag ? "ra" : "g"); l.Deck = .95; l.Innen(Zeichen.Wetter("totk", 0, q.Tag)); Wort(e, tx + 19, hh / 2 + 14, q.Tag ? "Tag" : "Nacht", 11, "t2");
            return (x, bw) => { e.Links = x; e.B = bw; platte.D = Flaechenform(0, 0, bw, hh, 18); name.B = Max(10, bw - tx - 6); double zb = zeit.Textbreite; if (zb > bw - tx - 4) zeit.Gr = Max(12, F2(19 * (bw - tx - 4) / zb)); };
        }

        // ================= Player =================
        static readonly Geometry P_ZURUECK = Weg.Aus("M7,6 V18 M18,6 L9.5,12 L18,18 Z"), P_PAUSE = Weg.Aus("M8.8,6 V18 M15.2,6 V18"), P_LOS = Weg.Aus("M9,6 L17.5,12 L9,18 Z"), P_VOR = Weg.Aus("M17,6 V18 M6,6 L14.5,12 L6,18 Z"), P_MISCHEN = Weg.Aus("M4,7.5 H7.4 L15.6,16.5 H19.6 M4,16.5 H7.4 L9.6,14 M13.4,10 L15.6,7.5 H19.6 M17.4,5.2 L19.7,7.5 L17.4,9.8 M17.4,14.2 L19.7,16.5 L17.4,18.8"), P_WIEDER = Weg.Aus("M5,11 V10 A2.6,2.6 0 0 1 7.6,7.4 H18.4 M16,5 L18.5,7.4 L16,9.8 M19,13 V14 A2.6,2.6 0 0 1 16.4,16.6 H5.6 M8,14.2 L5.5,16.6 L8,19");
        void PlayerBau(Ct c, PlayerTeil b, double y0, double h, string name)
        {
            var X_ = c.X; var m = b.M; if (m == null) { LeerBau(c, "Gerade läuft keine Musik", y0, h); return; } double k = Kante(y0, y0 + h - 40), w = k - c.Links; var (e, g) = Behaelter(X_.K, c.Links, y0, w, h); Auftritt_(c, e); double tx = 2; if (m.Bild != null) { var bild = Re(e, 1, 1, 42, 42, 9, null, "ra", 1.2); bild.Bild = m.Bild; tx = 53; }
            Wort(e, tx, 0, m.Titel, 20, "w", FETT, w - tx - 2); Wort(e, tx, 26, m.Wer + (Leer(m.Album) ? "" : (Leer(m.Wer) ? "" : " · ") + m.Album), 12.5, "t2", "", w - tx - 2);
            // Welle: Gespieltes leuchtet, der Zeiger lässt sich ziehen
            var welle = Welle_(b.Welle, m.Titel); int n = welle.Length; double bw = (w - 4) / n, yy = 70; var ort = Dauer(X_, name + "p" + m.Titel, Klemm(m.Pos), .5, 1); ort.Ziel(Klemm(m.Pos)); var rest = Rand_(Fl(e, null, "platte"), "ra2", 1); var voll_ = Fl(e, null, "g"); var kopf = Fl(e, Weg.Aus("M-4.6,46 h9.2 l-4.6,6 Z M-.8,50 h1.6 V91 h-1.6 Z"), "o"); double warT = -1, warP = -1; var schlag = Dauer(X_, name + "s", m.Spielt ? 1 : 0, .5, 1); schlag.Ziel(m.Spielt ? 1 : 0);
            X_.Immer.Add(t =>
            {
                double pos = Klemm(ort.V), zt = Min(t, 2); kopf.Lage(F2(2 + (w - 4) * pos * Sinus(R.Stueck(t, .15, .6))), 0); bool ruhe = schlag.V < .004; if (ruhe && zt == warT && pos == warP) return; bool nurVoll = zt == warT && pos == warP; warT = zt; warP = pos; Weg an = new Weg(), aus = new Weg(); int na = 0, nb = 0;
                for (int i = 0; i < n; i++) { bool da = i / (double)n < pos; if (!da && nurVoll) { nb++; continue; } double p = Klemm(Federweg(t - .14 - i * .012, .4, .7), 0, 1.2), v = (6 + welle[i] * 2.9) * p * (da ? 1 + .1 * schlag.V * Sin(Isl.T * 5 + i * 1.3) : 1), x = 2 + i * bw; if (v < .2) continue; Rechteck(x, yy - v / 2, x + Max(1.4, bw - 3.6), yy + v / 2, 3, da ? an : aus); if (da) na++; else nb++; }
                voll_.An = na > 0; if (na > 0) voll_.D = an; rest.An = nb > 0; if (nb > 0 && !nurVoll) rest.D = aus;
            });
            var zeit = Wort(e, 2, 93, m.Zeit, 11.5, "g", ZAHL + FETT); WortR(e, w - 2, 93, m.Laenge, 11.5, "t2", ZAHL);
            if (m.Springe != null) { var zug = Isl.El(I($"left:0;top:44px;width:{F2(w)}px;height:48px"), e); zug.Zeiger = true; double ziel = m.Pos; zug.Runter = zug.Zieht = p => { ziel = Klemm((p.X - 2) / (w - 4)); ort.Setze(ziel); }; zug.Hoch = p => m.Springe(ziel); }
            if (!Leer(b.Zeile)) Wort(e, 0, 110, b.Zeile, 13.5, "w", FETT + "text-align:center;", w); if (!Leer(b.Danach)) Wort(e, 0, 127, b.Danach, 12, "t2", "text-align:center;opacity:.75;", w);
            double my = y0 + h - 27, mx = (c.Links + k) / 2;
            void Knopf(string nr, Geometry zeichen, double dx, double r, bool haupt, bool gefuellt, Action tipp, bool an, double skala, double dick)
            {
                var q = Isl.El(I($"left:{F2(mx + dx - r - 3)}px;top:{F2(my - r - 3)}px;width:{F2(2 * r + 6)}px;height:{F2(2 * r + 6)}px"), X_.K); q.Klick = tipp; var st = Auftritt_(c, q, tipp != null ? name + nr : null, true, 16); double mi = r + 3; var hof = Hofbei(q, z => Hof(Kr(z, mi, mi, r, "g"), 6)); Kr(q, mi, mi, r - .5, haupt ? "knopf" : "kapsel", haupt || an ? "g" : "ra", 1.4); string f = haupt ? "knopfText" : an ? "g" : "w";
                var s = Li(q, zeichen, f, dick); if (gefuellt) s.Fuell = Pi(f); s.Attr("stroke-linejoin", "round"); s.Lage(mi - 12 * skala, mi - 12 * skala, 0, skala); X_.Immer.Add(t => hof((st.F?.V ?? 0) * .8 + (haupt ? .2 : 0)));
            }
            Knopf("z", P_ZURUECK, -58, 17, false, true, m.Zurueck, false, 17 / 19.0, 2); Knopf("p", m.Spielt ? P_PAUSE : P_LOS, 0, 23, true, !m.Spielt, m.Pause, false, 23 / 19.0, m.Spielt ? 3.4 : 2); Knopf("v", P_VOR, 58, 17, false, true, m.Weiter, false, 17 / 19.0, 2);
            if (b.Mischen != null) Knopf("m", P_MISCHEN, -105, 14, false, false, b.Mischen, b.MischtAn, .72, 2); if (b.Wiederholen != null) Knopf("w", P_WIEDER, 105, 14, false, false, b.Wiederholen, b.WiederholtAn, .72, 2);
        }
        /// <summary>Höchstens 28 Balken von 0 bis 10; ohne Daten eine ruhige, erfundene Form, die beim selben Titel gleich bleibt.</summary>
        static double[] Welle_(List<double> w, string titel)
        {
            if (w == null || w.Count < 4) { int saat = 7; foreach (char ch in titel ?? "") saat = (saat * 31 + ch) % 9973; var z = Zufall(saat); return Enumerable.Range(0, 24).Select(i => 3 + 3 * Abs(Sin(i * .55 + saat)) + 3 * z()).ToArray(); }
            if (w.Count <= 28) return w.Select(v => Klemm(v, 0, 10)).ToArray(); return Enumerable.Range(0, 28).Select(i => { int a = i * w.Count / 28, z = Max(a + 1, (i + 1) * w.Count / 28); return Klemm(w.Skip(a).Take(z - a).Average(), 0, 10); }).ToArray();
        }

        // ================= Was die Island selbst zeichnet =================
        /// <summary>Rahmen um Büro, Spiegel oder Widgets; das echte Element liegt in der größten freien Fläche.</summary>
        void EigenBau(Ct c, Eigen b, double y0, double h)
        {
            bool ganz = b.Key == "buero";   // die Karte steht klein in der Kopfzeile, siehe LagenVon
            double y1 = y0 + h; var (e, g) = Behaelter(c.X.K, c.Links, y0, RECHTS - c.Links, h); Auftritt_(c, e); Geometry d = ganz ? Flaechenform(c.Links, y0, RECHTS, y1, 18) : Platte(y0, y1, 18, c.Links); Rand_(Fl(g, d, "url(#t-spiegel)"), "ra", 1.4); const double w = 14; foreach (var (x, y, a, z) in new[] { (c.Links + 12, y0 + 12, 1, 1), (c.Links + 12, y1 - 12, 1, -1), (RECHTS - 12, y1 - 12, -1, -1) }) Li(g, new Weg().M(x, y + w * z).L(x, y).L(x + w * a, y), "g", 2, .9).Attr("stroke-linejoin", "round");
            if (b.Element == null) return; var r = ganz ? new Rect(c.Links + 8, y0 + 8, RECHTS - c.Links - 16, h - 16) : Frei(y0, y1, 8, c.Links); var platz = Isl.El(I($"left:{F2(r.X - c.Links)}px;top:{F2(r.Y - y0)}px;width:{F2(r.Width)}px;height:{F2(r.Height)}px"), e); Isl.Haenge(platz, b.Key, b.Element);
        }
    }
}
