using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Xml.Linq;

namespace DynamicIsland.Zelda
{
    /// <summary>
    /// Ein Teil der Zeichnung. Nimmt dieselben Angaben wie ein SVG- oder div-Element der Vorschau,
    /// malt aber direkt in WPF. Was sich je Bild ändert, über die festen Eigenschaften setzen (D, Lage, Deck, Strich …):
    /// Gleiche Werte kosten nichts, geänderte werden am Ende des Bildes einmal neu gemalt.
    /// </summary>
    public sealed class Kn : DrawingVisual
    {
        public readonly Insel Isl;
        public Kn Eltern { get; private set; }
        /// <summary>path, g, circle, rect, ellipse, text, svg, div oder bild.</summary>
        public readonly string Art;
        public string Klasse, Id;
        /// <summary>Zum Ablegen eigener Werte (wie e.neu in der Vorschau).</summary>
        public object Merk;

        internal Kn(Insel isl, string art, Kn wohin) { Isl = isl; Art = art; wohin?.Dazu(this); Dirty(); }

        // ================= Baum =================
        public Kn Dazu(Kn k, int stelle = -1)
        {
            k.Weg_();
            k.Eltern = this;
            if (stelle < 0 || stelle >= Children.Count) Children.Add(k); else Children.Insert(stelle, k);
            k.DirtyAlle(); return k;
        }
        void Weg_() { if (Eltern != null) { Eltern.Children.Remove(this); Eltern = null; } }
        /// <summary>Aus der Zeichnung nehmen.</summary>
        public void Fort() { Weg_(); Isl?.Entfernt(this); }
        public void Leeren() { foreach (var k in Kinder.ToArray()) k.Fort(); }
        public IEnumerable<Kn> Kinder { get { for (int i = 0; i < Children.Count; i++) if (Children[i] is Kn k) yield return k; } }
        public Kn Kind(int i) => Children[i] as Kn;
        public Kn Erstes => Children.Count > 0 ? Children[0] as Kn : null;
        public Kn Letztes => Children.Count > 0 ? Children[Children.Count - 1] as Kn : null;
        /// <summary>Hängt noch in der Zeichnung.</summary>
        public bool Da { get { for (var k = this; k != null; k = k.Eltern) if (k == Isl?.Wurzel) return true; return false; } }
        /// <summary>Erstes Teil darunter mit dieser Klasse oder Id.</summary>
        public Kn Finde(string name) { foreach (var k in Kinder) { if (k.Klasse == name || k.Id == name) return k; var f = k.Finde(name); if (f != null) return f; } return null; }
        public IEnumerable<Kn> FindeAlle(string name) { foreach (var k in Kinder) { if (k.Klasse == name) yield return k; foreach (var f in k.FindeAlle(name)) yield return f; } }

        // ================= Neu malen =================
        bool dirty;
        static readonly List<Kn> offen = new List<Kn>();
        int geregt = -9; static int bildNr;
        /// <summary>Hier hat sich etwas geändert (Aussehen oder Lage): Dieses Teil und alles darüber muss neu gezeichnet werden.</summary>
        void Regt() { for (var k = this; k != null; k = k.Eltern) k.geregt = bildNr; }
        bool riesig, mitSchrift;
        /// <summary>
        /// Was sich seit zwei Bildern nicht geändert hat, bleibt als fertiges Bild liegen. Beim Öffnen und Schließen schiebt WPF es dann nur noch,
        /// statt Landschaft, Rahmen und Schein sechzig Mal in der Sekunde neu zu zeichnen. Solange sich die Island bewegt (faehrt), darf das Bild etwas
        /// zu grob oder zu fein sein; steht sie, wird es einmal in genau der richtigen Größe gemacht, Schrift dazu auf ganze Bildpunkte gesetzt: So bleibt sie scharf.
        /// </summary>
        internal void Merke(double mass, bool faehrt, int tiefe = 0)
        {
            if (zu || deck < .002) return;
            bool ruht = tiefe > 0 && !riesig && bildNr - geregt >= 2;
            if (ruht && VisualCacheMode == null)
            {
                var (teile, schrift, hoefe) = Umfang();
                mitSchrift = schrift;
                if (!schrift && teile < 2 && hoefe == 0) ruht = false;
                else { var q = DescendantBounds; q.Union(ContentBounds); if (q.IsEmpty) ruht = false; else if (q.Width * q.Height * mass * mass > 2600000) { riesig = true; ruht = false; } }
            }
            if (ruht)
            {
                // Wächst ein Teil weiter oben noch, wäre das Bild bald zu grob: dann in der neuen Größe noch einmal
                if (VisualCacheMode is BitmapCache c && (faehrt ? mass < c.RenderAtScale * 1.2 && mass > c.RenderAtScale * .5 : Math.Abs(mass - c.RenderAtScale) < 1e-4 && c.SnapsToDevicePixels == mitSchrift)) return;
                foreach (var k in Kinder) k.Vergiss();
                VisualCacheMode = new BitmapCache(mass) { SnapsToDevicePixels = mitSchrift && !faehrt }; return;
            }
            if (VisualCacheMode != null) VisualCacheMode = null;
            foreach (var k in Kinder) k.Merke(mass * Math.Max(Math.Max(Math.Abs(k.sx), Math.Abs(k.sy)) * k.VorMass, .2), faehrt, tiefe + 1);
        }
        /// <summary>Kein Bild im Bild: Sonst bliebe innen das alte, grobe stehen.</summary>
        internal void Vergiss() { if (VisualCacheMode != null) VisualCacheMode = null; foreach (var k in Kinder) k.Vergiss(); }
        double VorMass => vorDa ? Math.Max(Math.Sqrt(vor.M11 * vor.M11 + vor.M12 * vor.M12), Math.Sqrt(vor.M21 * vor.M21 + vor.M22 * vor.M22)) : 1;
        internal static void NaechstesBild() => bildNr++;
        (int Teile, bool Schrift, int Hoefe) Umfang()
        {
            int t = Art == "g" || Art == "svg" ? 0 : Art == "malen" ? 9 : 1, f = hof?.Count ?? 0; bool s = !string.IsNullOrEmpty(text);
            foreach (var k in Kinder) { if (k.zu) continue; var u = k.Umfang(); t += u.Teile; s |= u.Schrift; f += u.Hoefe; }
            return (t, s, f);
        }
        void Dirty() { Regt(); if (dirty) return; dirty = true; offen.Add(this); }
        void DirtyAlle() { Dirty(); foreach (var k in Kinder) k.DirtyAlle(); }
        /// <summary>Alles Geänderte malen – einmal je Bild.</summary>
        public static void Fertig() { for (int i = 0; i < offen.Count; i++) { offen[i].dirty = false; offen[i].Male(); } offen.Clear(); }
        bool Satz<T>(ref T feld, T wert, bool erben = false) { if (EqualityComparer<T>.Default.Equals(feld, wert)) return false; feld = wert; if (erben) DirtyAlle(); else Dirty(); return true; }

        // ================= Lage =================
        double tx, ty, rot, sx = 1, sy = 1, px, py, links, oben; Matrix vor = Matrix.Identity; bool vorDa;
        /// <summary>Verschieben, dann um den eigenen Nullpunkt drehen (Grad) und vergrößern – wie translate(x y) rotate(d) scale(s).</summary>
        public Kn Lage(double x, double y, double dreh = 0, double sX = 1, double sY = double.NaN)
        {
            if (double.IsNaN(sY)) sY = sX;
            if (tx == x && ty == y && rot == dreh && sx == sX && sy == sY) return this;
            tx = x; ty = y; rot = dreh; sx = sX; sy = sY; Platz(); return this;
        }
        /// <summary>div: linke obere Ecke.</summary>
        public double Links { get => links; set { if (links != value) { links = value; Platz(); } } }
        public double Oben { get => oben; set { if (oben != value) { oben = value; Platz(); } } }
        /// <summary>Punkt, um den gedreht und vergrößert wird (div: sonst die Mitte, SVG: sonst 0,0).</summary>
        public Kn Drehpunkt(double x, double y) { px = x; py = y; drehFest = true; Platz(); return this; }
        bool drehFest;
        void Platz()
        {
            Eltern?.Regt();
            double ax = px, ay = py;
            if (!drehFest && Art == "div") { ax = b / 2; ay = h / 2; }
            if (rot == 0 && sx == 1 && sy == 1 && !vorDa) { if (Transform != null) Transform = null; Offset = new Vector(links + tx, oben + ty); return; }
            var m = Matrix.Identity;
            if (vorDa) m = vor;
            var e = Matrix.Identity; e.Translate(-ax, -ay); e.Scale(sx, sy); if (rot != 0) e.Rotate(rot); e.Translate(ax + tx, ay + ty);
            m.Append(e);
            Offset = new Vector(links, oben);
            if (Transform is MatrixTransform t && !t.IsFrozen) t.Matrix = m; else Transform = new MatrixTransform(m);
        }
        /// <summary>SVG-Text wie "translate(3 4) scale(.5) rotate(60 12 12)".</summary>
        void LageText(string s)
        {
            var m = Matrix.Identity; int i = 0;
            while (i < s.Length)
            {
                int a = s.IndexOf('(', i); if (a < 0) break; int e = s.IndexOf(')', a); string n = s.Substring(i, a - i).Trim().Trim(',').Trim();
                var z = s.Substring(a + 1, e - a - 1).Replace("px", "").Replace("deg", "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(Zahl).ToArray();
                var t = Matrix.Identity;
                switch (n)
                {
                    case "translate": t.Translate(z[0], z.Length > 1 ? z[1] : 0); break;
                    case "translateX": t.Translate(z[0], 0); break;
                    case "translateY": t.Translate(0, z[0]); break;
                    case "scale": t.Scale(z[0], z.Length > 1 ? z[1] : z[0]); break;
                    case "scaleX": t.Scale(z[0], 1); break;
                    case "scaleY": t.Scale(1, z[0]); break;
                    case "rotate": if (z.Length > 2) t.RotateAt(z[0], z[1], z[2]); else t.Rotate(z[0]); break;
                    case "skewX": t.Skew(z[0], 0); break;
                    case "matrix": t = new Matrix(z[0], z[1], z[2], z[3], z[4], z[5]); break;
                }
                m.Prepend(t); i = e + 1;
            }
            if (Art == "div") { var q = Matrix.Identity; double ax = drehFest ? px : b / 2, ay = drehFest ? py : h / 2; q.Translate(-ax, -ay); q.Append(m); q.Translate(ax, ay); m = q; }
            tx = ty = rot = 0; sx = sy = 1; vor = m; vorDa = !m.IsIdentity; Platz();
        }
        internal Matrix Hinein() { var m = Transform != null ? Transform.Value : Matrix.Identity; m.Translate(Offset.X, Offset.Y); if (m.HasInverse) m.Invert(); return m; }

        // ================= Aussehen =================
        double deck = 1; bool zu;
        /// <summary>Deckkraft 0..1 (opacity).</summary>
        public double Deck { get => deck; set { value = R.Klemm(value); if (Math.Abs(deck - value) < .002 && value != 0 && value != 1) return; if (deck == value) return; deck = value; Eltern?.Regt(); if (!zu) Opacity = value; } }
        /// <summary>false = display:none.</summary>
        public bool An { get => !zu; set { if (zu == !value) return; zu = !value; Eltern?.Regt(); Opacity = zu ? 0 : deck; } }
        /// <summary>Schneidet dieses Teil samt Inhalt zu. Eine nicht eingefrorene Form (z. B. RectangleGeometry) darf man danach weiter ändern.</summary>
        public Geometry Schnitt { get => Clip; set { if (Clip != value) { Clip = value; Eltern?.Regt(); } } }

        Geometry d; public Geometry D { get => d; set { d = value; Dirty(); } }
        double cx, cy, r, rx, ry, x, y, b, h;
        public double Cx { get => cx; set => Satz(ref cx, value); }
        public double Cy { get => cy; set => Satz(ref cy, value); }
        /// <summary>Halbmesser: Kreis, sonst die runden Ecken.</summary>
        public double Rund { get => r; set => Satz(ref r, value); }
        public double Rx { get => rx; set => Satz(ref rx, value); }
        public double Ry { get => ry; set => Satz(ref ry, value); }
        public double X { get => x; set => Satz(ref x, value); }
        public double Y { get => y; set => Satz(ref y, value); }
        public double B { get => b; set { if (Satz(ref b, value) && Art == "div") Platz(); } }
        public double H { get => h; set { if (Satz(ref h, value) && Art == "div") Platz(); } }

        // Pinsel: null = nicht gesetzt (vom Eltern-Teil geerbt), Nichts = none
        static readonly Brush Nichts = Fest(Colors.Transparent), Aktuell = Fest(Color.FromRgb(1, 2, 3));
        static Brush Fest(Color c) { var q = new SolidColorBrush(c); q.Freeze(); return q; }
        Brush fuell, strich, farbe; SolidColorBrush eigenF, eigenS, eigenC;
        /// <summary>Füllung; null = none.</summary>
        public Brush Fuell { get => fuell; set => Satz(ref fuell, value ?? Nichts, true); }
        public Brush Strich { get => strich; set => Satz(ref strich, value ?? Nichts, true); }
        /// <summary>Schriftfarbe und currentColor.</summary>
        public Brush Farbe { get => farbe; set => Satz(ref farbe, value ?? Nichts, true); }
        /// <summary>Farbe, die sich oft ändert: der Pinsel bleibt, nur seine Farbe wechselt (kein Neumalen).</summary>
        public void FuellFarbe(Color c) { if (eigenF == null || fuell != eigenF) Fuell = eigenF = new SolidColorBrush(c); else if (eigenF.Color != c) { eigenF.Color = c; Regt(); } }
        public void StrichFarbe(Color c) { if (eigenS == null || strich != eigenS) Strich = eigenS = new SolidColorBrush(c); else if (eigenS.Color != c) { eigenS.Color = c; Regt(); } }
        public void SchriftFarbe(Color c) { if (eigenC == null || farbe != eigenC) Farbe = eigenC = new SolidColorBrush(c); else if (eigenC.Color != c) { eigenC.Color = c; Regt(); } }

        double? dick, fuellDeck, strichDeck, strichVersatz; double[] muster; PenLineCap? ende; PenLineJoin? ecke; bool? gerade, strichHinten;
        public double Dick { get => dick ?? 1; set => Satz(ref dick, value, true); }
        public double FuellDeck { get => fuellDeck ?? 1; set => Satz(ref fuellDeck, value, true); }
        public double StrichDeck { get => strichDeck ?? 1; set => Satz(ref strichDeck, value, true); }
        /// <summary>stroke-dashoffset in Pixeln.</summary>
        public double Versatz { get => strichVersatz ?? 0; set => Satz(ref strichVersatz, value, true); }
        /// <summary>stroke-dasharray in Pixeln; null = durchgezogen. pathLength wird NICHT umgerechnet.</summary>
        public void Muster(params double[] m) { if (muster != null && m != null && muster.SequenceEqual(m)) return; if (m != null && m.Length == 0) m = null; if (muster == null && m == null) return; muster = m; DirtyAlle(); }

        /// <summary>Schein und Schatten (filter: drop-shadow, text-shadow, box-shadow): weicher Rand aus breiteren Strichen, ohne teuren WPF-Effekt.</summary>
        public struct Hof { public double Dx, Dy, Weich; public Brush Pinsel; }
        List<Hof> hof;
        public Kn Schein(Brush p, double weich, double dx = 0, double dy = 0) { (hof ??= new List<Hof>()).Add(new Hof { Pinsel = p, Weich = weich, Dx = dx, Dy = dy }); DirtyAlle(); return this; }
        public void OhneSchein() { if (hof == null) return; hof = null; DirtyAlle(); }

        // Bild
        ImageSource bild; double bildRund;
        /// <summary>Füllt das Teil (div, rect, circle) mit einem Bild, passend zugeschnitten.</summary>
        public ImageSource Bild { get => bild; set => Satz(ref bild, value); }

        // Kasten (div)
        Brush grund, rand; double randDick; List<(double Dx, double Dy, double Weich, double Breit, Brush P)> innen;
        public Brush Grund { get => grund; set => Satz(ref grund, value); }
        public void GrundFarbe(Color c) { if (eigenF == null || grund != eigenF) Grund = eigenF = new SolidColorBrush(c); else if (eigenF.Color != c) { eigenF.Color = c; Regt(); } }
        public Brush Rand { get => rand; set => Satz(ref rand, value); }
        public double RandDick { get => randDick; set => Satz(ref randDick, value); }

        // Schrift
        string text; double? gr; string familie; FontWeight? fett; FontStretch? streck; FontStyle? kursiv; double? zeile; string buendig; bool? umbruch, punkte; double? sperr; string anker; string linie; int zeilen;
        public string Text { get => text; set => Satz(ref text, value); }
        public double Gr { get => Erb(k => k.gr) ?? 13; set => Satz(ref gr, value, true); }
        /// <summary>Schrift-Faktor der Seite, gilt für alles darunter. Beschriftungen in SVG (Karte, Ringe) sind eingepasst und bleiben.</summary>
        public double? Seitenschrift { get => seitenschrift; set => Satz(ref seitenschrift, value, true); }
        double? seitenschrift;
        /// <summary>Größe, in der wirklich geschrieben wird. Teile ohne Eltern messen nur: Für sie gilt der Faktor der Seite, die gerade gebaut wird.</summary>
        public double GrEcht
        {
            get
            {
                double g = Gr; if (Art == "text") return g;
                double? f = null; Kn k = this; for (; ; k = k.Eltern) { if (k.seitenschrift.HasValue) { f = k.seitenschrift; break; } if (k.Eltern == null) break; }
                if (f == null && k != Isl.Wurzel) f = Isl.Seitenschrift;
                return f.HasValue ? LayoutPages.FontSize(g, f.Value, Erb(q => q.zeile) ?? 0) : g;
            }
        }
        /// <summary>Höchstens so viele Zeilen (0 = beliebig viele, wenn der Text umbricht).</summary>
        public int Zeilen { get => zeilen; set => Satz(ref zeilen, value); }

        T? Erb<T>(Func<Kn, T?> f) where T : struct { for (var k = this; k != null; k = k.Eltern) { var v = f(k); if (v.HasValue) return v; } return null; }
        T ErbO<T>(Func<Kn, T> f) where T : class { for (var k = this; k != null; k = k.Eltern) { var v = f(k); if (v != null) return v; } return null; }
        Brush Pinsel(Brush q) { if (q == Aktuell) q = ErbO(k => k.farbe == Aktuell ? null : k.farbe) ?? Brushes.Black; return q == Nichts ? null : q; }

        // ================= Angaben als Text (setAttribute, style) =================
        static double Zahl(string s) { s = s.Trim(); if (s.EndsWith("px")) s = s.Substring(0, s.Length - 2); return double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }
        static double Prozent(string s) => s.EndsWith("%") ? Zahl(s.TrimEnd('%')) / 100 : Zahl(s);
        public Kn Attr(string name, double v) { return Attr(name, v.ToString("R", CultureInfo.InvariantCulture)); }
        public Kn Attr(string name, string v)
        {
            v = v?.Trim() ?? "";
            switch (name)
            {
                case "id": Id = v; break;
                case "class": Klasse = v; break;
                case "style": Css(v); break;
                case "d": D = Weg.Aus(v, gerade == true); break;
                case "cx": Cx = Zahl(v); break;
                case "cy": Cy = Zahl(v); break;
                case "r": Rund = Zahl(v); break;
                case "rx": if (Art == "rect") Rund = Zahl(v); else Rx = Zahl(v); break;
                case "ry": Ry = Zahl(v); break;
                case "x": X = Zahl(v); break;
                case "y": Y = Zahl(v); break;
                case "width": if (v.EndsWith("%")) B = Prozent(v) * (Eltern?.b ?? 0); else B = Zahl(v); break;
                case "height": if (v.EndsWith("%")) H = Prozent(v) * (Eltern?.h ?? 0); else H = Zahl(v); break;
                case "viewBox": blick = v.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(Zahl).ToArray(); break;
                case "fill": Fuell = Isl.Pinsel(v, Aktuell); break;
                case "stroke": Strich = Isl.Pinsel(v, Aktuell); break;
                case "color": Farbe = Isl.Pinsel(v, Aktuell); break;
                case "opacity": Deck = Prozent(v); break;
                case "fill-opacity": FuellDeck = Prozent(v); break;
                case "stroke-opacity": StrichDeck = Prozent(v); break;
                case "stroke-width": Dick = Zahl(v); break;
                case "stroke-linecap": Satz(ref ende, v == "round" ? PenLineCap.Round : v == "square" ? PenLineCap.Square : PenLineCap.Flat, true); break;
                case "stroke-linejoin": Satz(ref ecke, v == "round" ? PenLineJoin.Round : v == "bevel" ? PenLineJoin.Bevel : PenLineJoin.Miter, true); break;
                case "stroke-dasharray": if (v == "none" || v == "") Muster(null); else Muster(v.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(Zahl).ToArray()); break;
                case "stroke-dashoffset": Versatz = Zahl(v); break;
                case "stroke-miterlimit": break;
                case "paint-order": Satz(ref strichHinten, v.StartsWith("stroke"), true); break;
                case "fill-rule": gerade = v == "evenodd"; if (d is StreamGeometry) { var c = d.Clone(); ((StreamGeometry)c).FillRule = gerade == true ? FillRule.EvenOdd : FillRule.Nonzero; D = c; } break;
                case "transform": LageText(v == "none" ? "" : v); break;
                case "transform-origin": { var t = v.Split(' '); double W(string q, double g) => q.EndsWith("%") ? Prozent(q) * g : q == "left" || q == "top" ? 0 : q == "center" ? g / 2 : q == "right" || q == "bottom" ? g : Zahl(q); Drehpunkt(W(t[0], b), W(t.Length > 1 ? t[1] : "50%", h)); break; }
                case "clip-path": Schnitt = v == "none" || v == "" ? null : v.StartsWith("url(") ? Isl.SchnittVon(v) : Beschnitt(v); break;
                case "filter": case "text-shadow": case "box-shadow": ScheinText(name, v); break;
                case "text-anchor": Satz(ref anker, v, true); break;
                case "font-size": Gr = Zahl(v); break;
                case "font-family": Satz(ref familie, v, true); break;
                case "font-weight": Satz(ref fett, FontWeight.FromOpenTypeWeight(v == "bold" ? 700 : v == "normal" ? 400 : (int)Zahl(v)), true); break;
                case "font-stretch": Satz(ref streck, Strecke(v), true); break;
                case "font-style": Satz(ref kursiv, v == "italic" ? FontStyles.Italic : FontStyles.Normal, true); break;
                case "font": { var z = v.Substring(v.IndexOf(' ') + 1); var g = v.Substring(0, v.IndexOf(' ')).Split('/'); Gr = Zahl(g[0]); if (g.Length > 1) Attr("line-height", g[1]); Satz(ref familie, z, true); break; }
                case "line-height": Satz(ref zeile, v.EndsWith("px") || !double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var lh) ? Zahl(v) : lh < 5 ? lh * Gr : lh, true); break;
                case "letter-spacing": Satz(ref sperr, v == "normal" ? 0 : v.EndsWith("em") ? Zahl(v.Replace("em", "")) * Gr : Zahl(v), true); break;
                case "text-align": Satz(ref buendig, v, true); break;
                case "white-space": Satz(ref umbruch, v != "nowrap" && v != "pre", true); break;
                case "text-overflow": Satz(ref punkte, v == "ellipsis", true); break;
                case "text-decoration": Satz(ref linie, v); break;
                case "left": Links = Seite(v, true) + 0; break;
                case "top": Oben = Seite(v, false); break;
                case "right": rechts_ = v; break;
                case "bottom": unten_ = v; break;
                case "inset": Links = 0; Oben = 0; B = Eltern?.b ?? 0; H = Eltern?.h ?? 0; break;
                case "margin-left": Links += Zahl(v); break;
                case "margin-top": Oben += Zahl(v); break;
                case "border-radius": Rund = v.EndsWith("%") ? Prozent(v) * Math.Min(b, h) : Zahl(v.Split(' ')[0]); break;
                case "background": case "background-color": Grund = v == "none" ? null : Isl.Pinsel(v, Aktuell) is var q && q == Nichts ? null : q; break;
                case "border": if (v == "none" || v == "0") { Rand = null; RandDick = 0; break; } { int s1 = v.IndexOf(' '), s2 = v.IndexOf(' ', s1 + 1); RandDick = Zahl(v.Substring(0, s1)); Rand = Isl.Pinsel(v.Substring(s2 + 1), Aktuell); break; }
                case "border-color": Rand = Isl.Pinsel(v, Aktuell); break;
                case "border-width": RandDick = Zahl(v); break;
                case "display": An = v != "none"; break;
                case "visibility": An = v != "hidden"; break;
                case "overflow": if (v == "hidden") versteckt = true; else if (versteckt) { versteckt = false; Schnitt = null; } Dirty(); break;
                case "pointer-events": Faengt = v != "none"; break;
                case "cursor": Zeiger = v == "pointer" || v == "grab" || v == "ew-resize"; break;
                case "position": case "will-change": case "touch-action": case "user-select": case "dominant-baseline": case "vertical-align": case "font-variant-numeric": case "z-index": case "box-sizing": case "xmlns": case "pathLength": break;
                default: Isl.Unbekannt(name + "=" + v); break;
            }
            return this;
        }
        string rechts_, unten_; double[] blick; bool versteckt;
        double Seite(string v, bool quer) => v.EndsWith("%") ? Prozent(v) * (quer ? Eltern?.b ?? 0 : Eltern?.h ?? 0) : Zahl(v);
        static FontStretch Strecke(string v) { double p = v.EndsWith("%") ? Zahl(v.TrimEnd('%')) : v == "condensed" ? 75 : v == "semi-condensed" ? 87.5 : 100; return FontStretch.FromOpenTypeStretch(p <= 56 ? 2 : p <= 68 ? 3 : p <= 80 ? 3 : p <= 93 ? 4 : p <= 106 ? 5 : 6); }

        /// <summary>Wie style.cssText: "left:3px;top:4px;width:20px;…". Größe zuerst, damit right, bottom und Prozente stimmen.</summary>
        public Kn Css(string s)
        {
            var l = new List<(string N, string V)>(); int tief = 0, von = 0;
            for (int i = 0; i <= s.Length; i++)
            {
                if (i < s.Length && s[i] == '(') tief++; else if (i < s.Length && s[i] == ')') tief--;
                if (i < s.Length && (s[i] != ';' || tief > 0)) continue;
                var t = s.Substring(von, i - von); von = i + 1; int c = t.IndexOf(':'); if (c > 0) l.Add((t.Substring(0, c).Trim(), t.Substring(c + 1).Trim()));
            }
            static int Rang(string n) => n == "inset" ? 0 : n == "width" || n == "height" ? 1 : n == "font" ? 2 : n == "font-size" ? 3 : n == "line-height" || n == "letter-spacing" ? 4 : n == "border-width" ? 6 : n == "transform-origin" ? 7 : n == "transform" ? 9 : n.StartsWith("margin") ? 8 : 5;
            foreach (var (n, v) in l.OrderBy(q => Rang(q.N))) Attr(n, v);
            if (rechts_ != null) { Links = (Eltern?.b ?? 0) - Seite(rechts_, true) - b; rechts_ = null; }
            if (unten_ != null) { Oben = (Eltern?.h ?? 0) - Seite(unten_, false) - h; unten_ = null; }
            return this;
        }
        Geometry Beschnitt(string v)
        {
            string z = v.Substring(v.IndexOf('(') + 1); z = z.Substring(0, z.LastIndexOf(')'));
            if (v.StartsWith("path")) return Weg.Aus(z.Trim('"', '\''));
            double G(string q, double g) => q.EndsWith("%") ? Prozent(q) * g : Zahl(q);
            var t = z.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (v.StartsWith("circle")) return new EllipseGeometry(new Point(t.Length > 2 ? G(t[2], b) : b / 2, t.Length > 3 ? G(t[3], h) : h / 2), G(t[0], Math.Min(b, h)), G(t[0], Math.Min(b, h)));
            if (v.StartsWith("inset")) { double o = G(t[0], h), re = t.Length > 1 ? G(t[1], b) : o, u = t.Length > 2 ? G(t[2], h) : o, li = t.Length > 3 ? G(t[3], b) : re; return new RectangleGeometry(new Rect(li, o, Math.Max(0, b - li - re), Math.Max(0, h - o - u))); }
            Isl.Unbekannt("clip-path " + v); return null;
        }
        void ScheinText(string art, string v)
        {
            if (art == "box-shadow") innen = null; hof = null; if (v == "none" || v == "") { DirtyAlle(); return; }
            var teile = new List<string>();
            if (art == "filter") { int i = 0; while ((i = v.IndexOf("drop-shadow(", i, StringComparison.Ordinal)) >= 0) { int a = i + 12, t = 1, e = a; while (t > 0) { if (v[e] == '(') t++; if (v[e] == ')') t--; e++; } teile.Add(v.Substring(a, e - a - 1)); i = e; } if (teile.Count == 0 && !v.StartsWith("url")) Isl.Unbekannt("filter " + v); }
            else { int t = 0, von = 0; for (int i = 0; i <= v.Length; i++) { if (i < v.Length && v[i] == '(') t++; if (i < v.Length && v[i] == ')') t--; if (i == v.Length || v[i] == ',' && t == 0) { teile.Add(v.Substring(von, i - von).Trim()); von = i + 1; } } }
            foreach (var q0 in teile)
            {
                string q = q0; bool inset = q.StartsWith("inset "); if (inset) q = q.Substring(6);
                var w = new List<double>(); int i = 0; while (i < q.Length) { int e = q.IndexOf(' ', i); if (e < 0) e = q.Length; var s = q.Substring(i, e - i); if (!double.TryParse(s.Replace("px", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var z)) break; w.Add(z); i = e + 1; }
                var p = i < q.Length ? Isl.Pinsel(q.Substring(i), Aktuell) : Brushes.Black; double weich = w.Count > 2 ? w[2] : 0; if (art != "filter") weich /= 2;   // CSS: Schatten geben die doppelte Streuung an, der Filter die einfache
                if (inset) (innen ??= new List<(double, double, double, double, Brush)>()).Add((w[0], w[1], weich, w.Count > 3 ? w[3] : 0, p)); else (hof ??= new List<Hof>()).Add(new Hof { Dx = w[0], Dy = w[1], Weich = weich, Pinsel = p });
            }
            DirtyAlle();
        }

        // ================= SVG-Text hineinschreiben =================
        /// <summary>Wie innerHTML bei einem SVG-Element.</summary>
        public Kn Innen(string s) { Leeren(); foreach (var e in XElement.Parse("<g>" + s + "</g>").Elements()) Lies(e); return this; }
        void Lies(XElement e)
        {
            string n = e.Name.LocalName;
            if (n == "defs") { foreach (var q in e.Elements()) Lies(q); return; }
            string A(string a, string sonst = null) => (string)e.Attribute(a) ?? sonst;
            if (n == "linearGradient" || n == "radialGradient")
            {
                var st = e.Elements().Select(q => { string stil = (string)q.Attribute("style") ?? ""; string S(string a) { var w = (string)q.Attribute(a); if (w != null) return w; foreach (var t in stil.Split(';')) { int c = t.IndexOf(':'); if (c > 0 && t.Substring(0, c).Trim() == a) return t.Substring(c + 1).Trim(); } return null; } return (Prozent(S("offset") ?? "0"), S("stop-color") ?? "#000", Prozent(S("stop-opacity") ?? "1")); }).ToArray();
                bool user = A("gradientUnits") == "userSpaceOnUse"; double Z(string a, double s) => A(a) is string w ? Prozent(w) : s;
                GradientBrush g = n[0] == 'l' ? Isl.Linear(A("id"), Z("x1", 0), Z("y1", 0), Z("x2", 1), Z("y2", 0), user, st) : Isl.Radial(A("id"), Z("cx", .5), Z("cy", .5), Z("r", .5), user, st, Z("fx", Z("cx", .5)), Z("fy", Z("cy", .5)));
                if (A("spreadMethod") is string sp) g.SpreadMethod = sp == "reflect" ? GradientSpreadMethod.Reflect : sp == "repeat" ? GradientSpreadMethod.Repeat : GradientSpreadMethod.Pad;
                if (A("gradientTransform") is string gt) { var hilf = new Kn(Isl, "g", null); hilf.LageText(gt); if (user) g.Transform = new MatrixTransform(hilf.vor); else g.RelativeTransform = new MatrixTransform(hilf.vor); }
                return;
            }
            if (n == "clipPath") { var g = new GeometryGroup { FillRule = FillRule.Nonzero }; foreach (var q in e.Elements()) { var k = Isl.Neu(q.Name.LocalName, null); foreach (var a in q.Attributes()) k.Attr(a.Name.LocalName, a.Value); var f = k.Form(); if (f == null) continue; if (k.vorDa) { f = f.Clone(); f.Transform = new MatrixTransform(k.vor); } g.Children.Add(f); } Isl.SchnittMerken(A("id"), g); return; }
            if (n == "stop" || n == "title") return;
            var z = Isl.Neu(n, this);
            foreach (var a in e.Attributes().OrderBy(q => q.Name.LocalName == "fill-rule" ? 0 : 1)) z.Attr(a.Name.LocalName, a.Value);
            if (n == "text" || n == "tspan") z.Text = e.Value; else foreach (var q in e.Elements()) z.Lies(q);
        }

        // ================= Malen =================
        /// <summary>Die Form als Geometrie (für Schnitte, Treffer und Schein).</summary>
        public Geometry Form()
        {
            switch (Art)
            {
                case "path": return d;
                case "circle": return new EllipseGeometry(new Point(cx, cy), Math.Max(0, r), Math.Max(0, r));
                case "ellipse": return new EllipseGeometry(new Point(cx, cy), Math.Max(0, rx), Math.Max(0, ry));
                case "rect": return b <= 0 || h <= 0 ? null : new RectangleGeometry(new Rect(x, y, b, h), Math.Min(r, b / 2), Math.Min(r, h / 2));
                case "div": case "bild": return b <= 0 || h <= 0 ? null : new RectangleGeometry(new Rect(0, 0, b, h), Math.Min(r, b / 2), Math.Min(r, h / 2));
                default: return null;
            }
        }
        // Streuung → breitere, blasse Striche übereinander; zusammen etwa eine Glocke. Kleine Höfe kommen mit weniger aus.
        static readonly (double Breit, double Deck)[] Stufen = { (2.4, .02), (1.9, .035), (1.45, .06), (1.05, .085), (.7, .11), (.35, .13) };
        static readonly (double Breit, double Deck)[] StufenKlein = { (2.0, .05), (1.3, .10), (.75, .13), (.35, .15) };

        /// <summary>Art „malen“: freie Zeichnung für alles, was aus vielen Teilen auf einmal besteht (Halle, Tor, Gitter).</summary>
        public Action<Stift> Zeichner; double[] stand;
        /// <summary>Nur neu malen, wenn sich einer der Werte sichtbar geändert hat.</summary>
        public void Wenn(params double[] w) { for (int i = 0; i < w.Length; i++) w[i] = Math.Round(w[i], 2); if (stand != null && stand.AsSpan().SequenceEqual(w)) return; stand = w; Dirty(); }
        public void Nochmal() { stand = null; Dirty(); }
        void Male()
        {
            using var dc = RenderOpen();
            if (Art == "g") return;
            if (Art == "malen") { if (stand != null) Zeichner?.Invoke(new Stift(dc)); return; }
            if (Art == "svg")
            {
                if (blick != null && b > 0) { double s = Math.Min(b / blick[2], h / blick[3]); if (!vorDa) { vor = new Matrix(s, 0, 0, s, x - blick[0] * s + (b - blick[2] * s) / 2, y - blick[1] * s + (h - blick[3] * s) / 2); vorDa = !vor.IsIdentity; blick = null; Platz(); } }
                return;
            }
            if (Art == "text") { MaleText(dc, true); return; }
            var g = Form();
            if (Art == "div" || Art == "bild")
            {
                if (versteckt && g != null) Clip = g;
                if (g != null)
                {
                    if (hof != null && (grund != null || rand != null)) foreach (var q in hof) MaleHof(dc, g, q, grund != null, 0, null);
                    if (grund != null) dc.DrawGeometry(Pinsel(grund), null, g);
                    if (bild != null) { double s = Math.Max(b / bild.Width, h / bild.Height); var pb = new ImageBrush(bild) { Stretch = Stretch.UniformToFill }; pb.Freeze(); dc.DrawGeometry(pb, null, g); }
                    if (innen != null) foreach (var (dx, dy, weich, breit, p) in innen) { dc.PushClip(g); if (weich <= 0) dc.DrawGeometry(null, new Pen(Pinsel(p), 2 * Math.Max(1, breit)), g); else foreach (var (f, a) in Stufen) { dc.PushTransform(new TranslateTransform(dx, dy)); Zart(dc, Pinsel(p), a, q => dc.DrawGeometry(null, new Pen(q, 2 * f * weich + 2 * breit), g)); dc.Pop(); } dc.Pop(); }
                    if (rand != null && randDick > 0 && b > randDick && h > randDick) dc.DrawRoundedRectangle(null, new Pen(Pinsel(rand), randDick), new Rect(randDick / 2, randDick / 2, b - randDick, h - randDick), Math.Max(0, Math.Min(r, b / 2) - randDick / 2), Math.Max(0, Math.Min(r, h / 2) - randDick / 2));
                }
                if (!string.IsNullOrEmpty(text)) MaleText(dc, false);
                return;
            }
            if (g == null || g.IsEmpty()) return;
            var f0 = Pinsel(ErbO(k => k.fuell) ?? Brushes.Black); var s0 = Pinsel(ErbO(k => k.strich) ?? Nichts);
            double w = Erb(k => k.dick) ?? 1, fd = Erb(k => k.fuellDeck) ?? 1, sd = Erb(k => k.strichDeck) ?? 1; if (w <= 0) s0 = null;
            var pen = s0 == null ? null : Stift(s0, w);
            for (var k = this; k != null; k = k.Eltern) if (k.hof != null && k.Art != "div") foreach (var q in k.hof) MaleHof(dc, g, q, f0 != null && fd > 0, s0 != null ? w : 0, s0 != null ? pen : null, f0 != null ? fd : sd);
            if (bild != null) { var pb = new ImageBrush(bild) { Stretch = Stretch.UniformToFill }; pb.Freeze(); dc.DrawGeometry(pb, null, g); f0 = null; }
            bool hinten = Erb(k => k.strichHinten) == true;
            void S() { if (pen == null) return; if (sd >= 1) dc.DrawGeometry(null, pen, g); else Zart(dc, s0, sd, q => dc.DrawGeometry(null, q == s0 ? pen : Stift(q, w), g)); }
            void F() { if (f0 != null) Zart(dc, f0, fd, q => dc.DrawGeometry(q, null, g)); }
            if (hinten) { S(); F(); } else if (sd == 1 && fd == 1 && f0 != null && pen != null) dc.DrawGeometry(f0, pen, g); else { F(); S(); }
        }
        Pen Stift(Brush p, double w)
        {
            var c = Erb(k => k.ende) ?? PenLineCap.Flat;
            var pen = new Pen(p, w) { StartLineCap = c, EndLineCap = c, DashCap = c, LineJoin = Erb(k => k.ecke) ?? PenLineJoin.Miter, MiterLimit = 4 };
            var m = ErbO(k => k.muster); if (m != null && w > 0) { double v = (Erb(k => k.strichVersatz) ?? 0) / w; pen.DashStyle = new DashStyle((m.Length % 2 == 1 ? m.Concat(m) : m).Select(q => q / w), v); }
            return pen;
        }
        // PushOpacity legt für jede Form eine eigene Fläche an, das bremst jedes Bild. Feste Pinsel werden deshalb selbst durchsichtig;
        // nur Pinsel, deren Farbe sich noch ändert, brauchen den langen Weg.
        static readonly Dictionary<Color, SolidColorBrush> zart = new Dictionary<Color, SolidColorBrush>();
        static void Zart(DrawingContext dc, Brush p, double deck, Action<Brush> male)
        {
            if (deck <= 0) return; if (deck >= 1 || p == null) { male(p); return; }
            if (!p.IsFrozen) { dc.PushOpacity(deck); male(p); dc.Pop(); return; }
            if (p is SolidColorBrush s)
            {
                var c = s.Color; c.A = (byte)Math.Round(c.A * s.Opacity * deck);
                if (!zart.TryGetValue(c, out var b)) { if (zart.Count > 2000) zart.Clear(); b = new SolidColorBrush(c); b.Freeze(); zart[c] = b; } male(b); return;
            }
            var v = p.Clone(); v.Opacity *= deck; v.Freeze(); male(v);
        }
        void MaleHof(DrawingContext dc, Geometry g, Hof q, bool gefuellt, double w, Pen pen, double deckung = 1)
        {
            var p = Pinsel(q.Pinsel); if (p == null) return;
            bool weg = q.Dx != 0 || q.Dy != 0; if (weg) dc.PushTransform(new TranslateTransform(q.Dx, q.Dy));
            if (q.Weich <= .05) Zart(dc, p, deckung, f => dc.DrawGeometry(gefuellt ? f : null, w > 0 ? new Pen(f, w) : null, g));
            else foreach (var (breit, a) in q.Weich < 3.5 ? StufenKlein : Stufen)
            {
                if (pen != null && !gefuellt && (ErbO(k => k.muster) is double[] m0) && m0[0] < .3 && (Erb(k => k.ende) ?? PenLineCap.Flat) == PenLineCap.Flat) break;   // leeres Muster: nichts zu sehen, also auch kein Hof
                double extra = 2 * breit * q.Weich; Zart(dc, p, deckung * (gefuellt ? a : a * R.Klemm(.95 * w / q.Weich + .12, 0, 1)), f => {
                Pen s; if (pen != null && ErbO(k => k.muster) is double[] m) { double n = w + extra; s = new Pen(f, n) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round, DashCap = PenLineCap.Round, DashStyle = new DashStyle((m.Length % 2 == 1 ? m.Concat(m) : m).Select(z => z / n), (Erb(k => k.strichVersatz) ?? 0) / n) }; }
                else s = new Pen(f, w + extra) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
                dc.DrawGeometry(gefuellt ? f : null, s, g); });
            }
            if (weg) dc.Pop();
        }

        // ================= Schrift =================
        static readonly Dictionary<string, FontFamily> familien = new Dictionary<string, FontFamily>();
        FormattedText Satz_(string t, Brush p, double max)
        {
            string f = ErbO(k => k.familie) ?? "Segoe UI Variable Text,Segoe UI,sans-serif";
            if (!familien.TryGetValue(f, out var ff)) familien[f] = ff = new FontFamily(string.Join(", ", f.Split(',').Select(q => q.Trim(' ', '"', '\'')).Select(q => q == "sans-serif" ? "Segoe UI" : q == "serif" ? "Georgia" : q == "monospace" ? "Consolas" : q)));
            var x = new FormattedText(t, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(ff, Erb(k => k.kursiv) ?? FontStyles.Normal, Erb(k => k.fett) ?? FontWeights.Normal, Erb(k => k.streck) ?? FontStretches.Normal), Math.Max(.5, GrEcht), p, Isl.Dichte);
            if (max > 0) { x.MaxTextWidth = max; x.MaxLineCount = 1; x.Trimming = TextTrimming.CharacterEllipsis; }
            if (linie == "line-through") x.SetTextDecorations(TextDecorations.Strikethrough); else if (linie == "underline") x.SetTextDecorations(TextDecorations.Underline);
            return x;
        }
        internal FontFamily Schriftart { get { var f = ErbO(k => k.familie); if (f == null) return null; Satz_("x", Brushes.Black, 0); return familien[f]; } }
        /// <summary>Breite des Textes in Pixeln, ohne Kürzung (wie offsetWidth eines span).</summary>
        public double Textbreite => string.IsNullOrEmpty(text) ? 0 : Satz_(text, Brushes.Black, 0).WidthIncludingTrailingWhitespace + (Erb(k => k.sperr) ?? 0) * text.Length;
        List<string> Umbrechen(double max)
        {
            var l = new List<string>();
            foreach (var absatz in text.Split('\n'))
            {
                string z = ""; foreach (var w in absatz.Split(' ')) { string n = z == "" ? w : z + " " + w; if (z != "" && Satz_(n, Brushes.Black, 0).WidthIncludingTrailingWhitespace > max) { l.Add(z); z = w; } else z = n; } l.Add(z);
            }
            return l;
        }
        void MaleText(DrawingContext dc, bool svg)
        {
            if (string.IsNullOrEmpty(text)) return;
            var p = Pinsel(svg ? ErbO(k => k.fuell) ?? Brushes.Black : ErbO(k => k.farbe) ?? Brushes.White); if (p == null && !svg) return;
            double sp = Erb(k => k.sperr) ?? 0, lh = Erb(k => k.zeile) ?? 0;
            if (svg)
            {
                double fd = Erb(k => k.fuellDeck) ?? 1; var t = Satz_(text, p ?? Brushes.Transparent, 0); double br = t.WidthIncludingTrailingWhitespace + sp * Math.Max(0, text.Length - 1); string an = ErbO(k => k.anker) ?? "start"; double x0 = an == "middle" ? x - br / 2 : an == "end" ? x - br : x;
                var s0 = Pinsel(ErbO(k => k.strich) ?? Nichts); if (fd < 1) dc.PushOpacity(fd); Zeile(dc, text, t, new Point(x0, y - t.Baseline), sp, p, s0); if (fd < 1) dc.Pop(); return;
            }
            bool um = (Erb(k => k.umbruch) ?? true) && b > 0; string al = ErbO(k => k.buendig) ?? "left"; bool kurz = Erb(k => k.punkte) == true || versteckt; double max = b > 0 ? b - 2 * 0 : 0;
            var zl = um ? Umbrechen(max) : text.Split('\n').ToList(); int n = zeilen > 0 ? Math.Min(zeilen, zl.Count) : zl.Count; if (n < zl.Count) { zl[n - 1] = string.Join(" ", zl.Skip(n - 1)); }
            for (int i = 0; i < n; i++)
            {
                var t = Satz_(zl[i], p, sp == 0 && max > 0 && (kurz || i == n - 1 && n < zl.Count) ? max : 0); double L = lh > 0 ? lh : 1.25 * Gr, br = Math.Min(max > 0 ? Math.Max(max, 0) : double.MaxValue, t.WidthIncludingTrailingWhitespace) + sp * Math.Max(0, zl[i].Length - 1);
                double x0 = al == "center" ? (b - br) / 2 : al == "right" ? b - br : 0; Zeile(dc, zl[i], t, new Point(x0, L * i + (L - t.Height) / 2), sp, p, null);
            }
        }
        void Zeile(DrawingContext dc, string s, FormattedText t, Point o, double sp, Brush p, Brush strich0)
        {
            bool h = false; for (var k = this; k != null && !h; k = k.Eltern) h = k.hof != null && (k == this || k.Art != "div");
            if (h || strich0 != null)
            {
                var g = t.BuildGeometry(o); if (h) for (var k = this; k != null; k = k.Eltern) if (k.hof != null && (k == this || k.Art != "div")) foreach (var q in k.hof) MaleHof(dc, g, q, true, 0, null);
                if (strich0 != null) { bool hinten = Erb(k => k.strichHinten) == true; var pen = Stift(strich0, Erb(k => k.dick) ?? 1); if (hinten) dc.DrawGeometry(null, pen, g); if (p != null) dc.DrawText(t, o); if (!hinten) dc.DrawGeometry(null, pen, g); return; }
            }
            if (sp == 0) { dc.DrawText(t, o); return; }
            foreach (char c in s) { var q = Satz_(c.ToString(), p, 0); dc.DrawText(q, new Point(o.X, o.Y)); o.X += q.WidthIncludingTrailingWhitespace + sp; }
        }

        // ================= Maus =================
        /// <summary>false = pointer-events:none, gilt auch für alles darunter.</summary>
        public bool Faengt = true;
        /// <summary>Handzeiger zeigen.</summary>
        public bool Zeiger;
        public Action Rein, Raus, Klick;
        /// <summary>Drücken, Ziehen, Loslassen – der Punkt zählt ab der linken oberen Ecke dieses Teils. Wer Runter hat, bekommt die Maus, bis sie losgelassen wird.</summary>
        public Action<Point> Runter, Zieht, Hoch, Ueber;
        /// <summary>Mausrad: true = verbraucht.</summary>
        public Func<double, bool> Rad;
        /// <summary>Rechtsklick.</summary>
        public Action Rechts;
        /// <summary>Klick öffnet diese Seite (data-geh): start, wetter, ruhe oder "s:calendar".</summary>
        public string Geh;
        public bool Heiss => Klick != null || Rein != null || Raus != null || Runter != null || Ueber != null || Rad != null || Rechts != null || Geh != null;

        internal Kn Treffer(Point p)
        {
            if (zu || deck < .02 || !Faengt) return null;
            p = Hinein().Transform(p);
            if (Clip != null && !Clip.FillContains(p)) return null;
            for (int i = Children.Count - 1; i >= 0; i--) if (Children[i] is Kn k) { var t = k.Treffer(p); if (t != null) return t; }
            return Heiss && Drin(p) ? this : null;
        }
        /// <summary>Fläche für die Maus, wenn sie größer oder anders sein soll als die Form.</summary>
        public Rect? Griff;
        bool Drin(Point p)
        {
            if (Griff.HasValue) return Griff.Value.Contains(p);
            if (Art == "div" || Art == "bild") return p.X >= 0 && p.Y >= 0 && p.X < b && p.Y < h;
            if (Art == "g" || Art == "svg") { foreach (var k in Kinder) { var q = k.Hinein().Transform(p); if (k.Drin(q)) return true; } return false; }
            var g = Form(); return g != null && !g.IsEmpty() && g.Bounds.Contains(p);
        }
        /// <summary>Punkt der ganzen Zeichnung in die Maße dieses Teils umrechnen.</summary>
        public Point ZuMir(Point p) => (Eltern != null ? Eltern.ZuMir(p) : p) is var q && this == Isl.Wurzel ? q : Hinein().Transform(q);
    }
}
