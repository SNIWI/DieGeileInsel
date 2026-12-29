using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    /// <summary>Eine Animation nach Wunsch: Art ("spiel" = die eigene des Layouts), zwei Farben ("#RRGGBB" oder null), Tempo und Menge (0,5 bis 2).</summary>
    public sealed class AnimWahl { public string Art = "spiel", A, B; public double Tempo = 1, Menge = 1; }
    public sealed class LichtWunsch { public Color A, B; public double Tempo = 1, Menge = 1; /// <summary>Alles auf einmal ausblenden statt von hinten nach vorne.</summary>
        public bool Alt; }

    /// <summary>Was der Nutzer am Layout eingestellt hat.</summary>
    public sealed class Wahl
    {
        /// <summary>Inhalt der runden Karte: tag, wetter, akku, musik, timer, system, welt.</summary>
        public string Karte = "tag"; public string Welt;
        /// <summary>Serie „Zelda Pro“: dasselbe Layout ruhig und gedeckt, mit Tageslinie.</summary>
        public bool Pro;
        /// <summary>Einstellungen vom Rand der Karte.</summary>
        public MapRim Rand = new MapRim();
        /// <summary>Tears of the Kingdom: der Akku als Batterien statt fünf kleiner Zellen (Energiezelle.cs).</summary>
        public bool Zelle = true;
        /// <summary>Schreine: das große Ende, wenn Claude fertig ist. Aus = normaler Hinweis.</summary>
        public bool SchreinEnde = true;
        /// <summary>Eigene Leuchtfarben im Dark Mode („#RRGGBB“, null = die der Welt).</summary>
        public string LeuchtA, LeuchtB;
        public AnimWahl Licht = new AnimWahl(), Hinweis = new AnimWahl(), Auf = new AnimWahl(), Teilchen = new AnimWahl();
        /// <summary>Seite zum Inhalt der runden Karte: Auf der Startseite öffnet ein Klick auf die Karte sie, in allen drei Spielen gleich.</summary>
        public string KartenSeite(Daten d) => Karte switch
        {
            "wetter" => d.Wetter != null && d.Stunden.Count > 0 ? "wetter" : "s:calendar", "akku" => d.HatAkku ? "s:battery" : "s:calendar",
            "musik" => d.Musik != null ? "s:player" : "s:calendar", "timer" => "s:timer", "system" => "s:system", "welt" => "s:worldclock", _ => "s:calendar"
        };
        public AnimWahl Von(string was) => was switch { "licht" => Licht, "hinweis" => Hinweis, "auf" => Auf, _ => Teilchen };
        public static readonly (string Key, string Name)[] Karten = { ("tag", "Mein Tag"), ("wetter", "Wetter"), ("akku", "Akku"), ("musik", "Musik"), ("timer", "Timer"), ("system", "System"), ("welt", "Landkarte") };
        public static readonly Dictionary<string, (string Key, string Name)[]> Arten = new Dictionary<string, (string, string)[]>
        {
            ["hinweis"] = new[] { ("spiel", "Vom Spiel"), ("wellen", "Wellen"), ("funken", "Funken"), ("quadrate", "Quadrate"), ("blaetter", "Blätter"), ("spirale", "Spirale"), ("ruhig", "Ruhig") },
            ["auf"] = new[] { ("spiel", "Vom Spiel"), ("kreis", "Kreis"), ("vorhang", "Vorhang"), ("bloecke", "Blöcke"), ("streifen", "Streifen"), ("ruhig", "Ruhig") },
            ["teilchen"] = new[] { ("spiel", "Vom Spiel"), ("funken", "Glühwürmchen"), ("blaetter", "Blätter"), ("schnee", "Schnee"), ("quadrate", "Quadrate"), ("tropfen", "Lichttropfen"), ("aus", "Aus") }
        };
    }

    /// <summary>Animationen, die auf jedem Layout laufen: Hinweis, Öffnen und Schließen. Das Licht am Rand macht Effekte/Randlicht.cs.</summary>
    public static class Baukasten
    {
        const string Blatt = "M0,-5 Q4.2,-1.5 0,5 Q-4.2,-1.5 0,-5 Z";
        /// <summary>Die zwei Farben einer Animation: eigene, sonst die der Welt.</summary>
        public static (string A, string B) FarbenVon(Insel isl, string was) { var w = isl.Wahl.Von(was); var q = isl.Welt; return (w.A ?? q.A, w.B ?? q.B); }
        /// <summary>true = das Layout macht es selbst.</summary>
        public static bool Eigen(Insel isl, string was) => isl.Wahl.Von(was).Art == "spiel";

        internal static Lauf Licht(Insel isl, LichtWunsch w) => null;   // läuft über Randlicht

        public static void Hinweis(Insel isl, AnimWahl wahl)
        {
            string art = wahl.Art; if (art == "ruhig" || art == "spiel") return;
            var (a, b) = FarbenVon(isl, "hinweis"); double tempo = wahl.Tempo, menge = wahl.Menge; var g = isl.G(isl.EffektBlatt); var r = R.Zufall(77); g.Schein(isl.Pinsel(a), 3);
            double W() => isl.W.V; double H() => isl.H.V;
            if (art == "wellen")
            {
                int n = (int)Math.Round(R.Klemm(3 * menge, 1, 5)); var e = Enumerable.Range(0, n).Select(i => isl.Svg("path", g, "fill", "none", "stroke", i % 2 == 1 ? b : a)).ToArray(); double lang = (.9 + .16 * n) / tempo;
                isl.Lauf(lang, p => { for (int i = 0; i < n; i++) { double s = R.Stueck(p * lang * tempo, i * .16, i * .16 + .9), d = 26 * R.Aus(s); var q = e[i]; q.D = Weg.Rund(W() + 2 * d, H() + d + Math.Min(d, 6), isl.R_.V + d).Geo(); q.Lage(-d, -Math.Min(d, 6)); q.Dick = Math.Max(.05, 3 * (1 - s)); q.Deck = s > 0 ? 1 - s : 0; } }, null, 0, g.Fort);
                return;
            }
            if (art == "spirale")
            {
                var e = new Kn[3]; var l = new double[3];
                for (int i = 0; i < 3; i++) { var w = new Weg(); double lx = 0, ly = 0; for (int j = 0; j < 40; j++) { double v = j / 39.0 * 3.4 * Math.PI + i * 2 * Math.PI / 3, q = 6 + j * 1.5, x = Math.Cos(v) * q * 1.9, y = Math.Sin(v) * q * .62; if (j == 0) w.M(x, y); else { w.L(x, y); l[i] += Math.Sqrt((x - lx) * (x - lx) + (y - ly) * (y - ly)); } lx = x; ly = y; } e[i] = isl.Svg("path", g, "fill", "none", "stroke", i == 1 ? b : a, "stroke-width", 2.2, "stroke-linecap", "round", "d", w); }
                isl.Lauf(1.1 / tempo, p => { double k = R.Aus(R.Stueck(p, 0, .55)), h = R.Weich(R.Stueck(p, .4, 1)); g.Deck = 1 - R.Stueck(p, .5, .85); g.Lage(W() / 2, H() / 2, -90 * R.Aus(p), R.Misch(.7, 1.25, R.Aus(p))); for (int i = 0; i < 3; i++) { bool an = k - h > .01; e[i].An = an; if (an) { e[i].Muster(l[i] * (k - h), l[i] * 2); e[i].Versatz = -l[i] * h; } } }, null, 0, g.Fort);
                return;
            }
            int m = (int)Math.Round(30 * menge); var t = new (double x, bool rechts, bool unten, double los, double sek, double vx, double vy, double g, double dr, Kn e)[m];
            for (int i = 0; i < m; i++)
            {
                bool rechts = i % 2 == 1; double x = r(); bool unten = r() < .5; double los = r() * .25, sek = .6 + r() * .6, vx = (rechts ? 1 : -1) * (14 + r() * 46), vy = 10 + r() * 34, gr = 1.2 + r() * 2.4, dr = (r() - .5) * 500; string f = r() < .35 ? b : a;
                var e = art == "blaetter" ? isl.Svg("path", g, "d", Blatt, "fill", f) : art == "quadrate" ? isl.Svg("rect", g, "x", -2, "y", -2, "width", 4, "height", 4, "fill", f) : isl.Svg("circle", g, "r", 1, "fill", f); t[i] = (x, rechts, unten, los, sek, vx, vy, gr, dr, e);
            }
            isl.Lauf(1.5 / tempo, p =>
            {
                double z = p * 1.5, w = W(), h = H();
                foreach (var k in t)
                {
                    double s = R.Stueck(z, k.los, k.los + k.sek); if (s <= 0 || s >= 1) { k.e.Deck = 0; continue; }
                    double x0 = k.unten ? w * R.Misch(.06, .94, k.x) : k.rechts ? w : 0, y0 = k.unten ? h : h * k.x, x = x0 + k.vx * R.Aus(s) * (k.unten ? .4 : 1) + (art == "blaetter" ? 6 * Math.Sin(s * 9 + k.dr) : 0), y = Math.Max(-6, y0 + (k.unten ? k.vy * s : (k.x - .3) * 16 * s) + (art == "funken" ? 16 * s * s : 0));
                    k.e.Deck = Math.Min(1, s * 8) * (1 - s * s); k.e.Lage(x, y, k.dr * s, k.g * (art == "blaetter" ? .5 : art == "quadrate" ? .6 : .8) * (1 - .4 * s));
                }
            }, null, 0, g.Fort);
        }

        // ---------- Öffnen und Schließen: der Inhalt wird freigelegt, beim Schließen läuft es rückwärts ----------
        internal static Geometry Maske(string art, double p, double w, double h)
        {
            if (p >= 1) return null;
            if (art == "kreis") { double q = Math.Sqrt(w * w / 4 + h * h) * R.Weich(p); return new EllipseGeometry(new Point(w / 2, 0), q, q); }
            if (art == "vorhang") { double q = w / 2 * R.Weich(p); return new RectangleGeometry(new Rect(w / 2 - q, 0, 2 * q, h)); }
            var g = new Weg(); void K(double x, double y, double a, double b) => g.M(x, y).h(a).v(b).h(-a).Z();
            if (art == "streifen") { const int n = 9; for (int i = 0; i < n; i++) { double s = R.Weich(R.Stueck(p, i / (double)n * .5, i / (double)n * .5 + .5)); if (s > 0) K(i * w / n, 0, w / n * s + (s >= 1 ? .6 : 0), h); } }
            else { var r = R.Zufall(5); for (int y = 0; y < 6; y++) for (int x = 0; x < 10; x++) { double v = Math.Abs(x - 4.5) / 4.5 * .3 + y / 6.0 * .3 + r() * .12, s = R.Weich(R.Stueck(p, v, v + .28)), bw = w / 10, bh = h / 6; if (s > 0) K(x * bw + bw / 2 * (1 - s), y * bh + bh / 2 * (1 - s), bw * s + (s >= 1 ? .6 : 0), bh * s + (s >= 1 ? .6 : 0)); } }
            return g.Geo();
        }
        public static void Oeffne(Insel isl, Box box, AnimWahl wahl, bool zu)
        {
            double sek = (zu ? .26 : .5) / wahl.Tempo; Action ende = zu ? () => isl.Entferne(box) : (Action)null;
            if (wahl.Art == "ruhig") { isl.Lauf(sek * .6, p => (isl.Box == box || zu ? box : isl.Box).K.Deck = zu ? 1 - p : p, null, 0, ende); return; }
            isl.Lauf(sek, p => { var b = !zu && isl.Box != null && isl.Box.Zustand == box.Zustand ? isl.Box : box; b.K.Schnitt = Maske(wahl.Art, zu ? 1 - p : p, b.M.W, b.M.H); }, null, 0, ende);
        }
    }

    /// <summary>Ein paar Teilchen neben und unter der Form, nur wenn eine eigene Art gewählt ist (sonst macht es das Layout).</summary>
    sealed class Teilchen
    {
        readonly Insel isl; Kn g; string key = ""; (double x, double los, double sek, double weit, double g, double ph, Kn e)[] q = Array.Empty<(double, double, double, double, double, double, Kn)>();
        public Teilchen(Insel i) { isl = i; g = i.G(i.TeilchenBlatt); }
        public void Bild()
        {
            var o = isl.Wahl.Teilchen; if (o.Art == "spiel" || o.Art == "aus") { if (q.Length > 0) { g.Leeren(); q = Array.Empty<(double, double, double, double, double, double, Kn)>(); key = ""; } return; }
            var (a, b) = Baukasten.FarbenVon(isl, "teilchen"); int n = (int)Math.Round(9 * o.Menge); string neu = o.Art + a + b + n;
            if (neu != key)
            {
                key = neu; g.Leeren(); g.OhneSchein(); var r = R.Zufall(19); q = new (double, double, double, double, double, double, Kn)[n]; if (o.Art != "schnee") g.Schein(isl.Pinsel(a), 2);
                for (int i = 0; i < n; i++)
                {
                    double x = r(), los = r() * 6, sek = 3.4 + r() * 3, weit = 20 + r() * 34, gr = .7 + r() * .7, ph = r() * 6.3; string f = r() < .3 ? b : a; if (o.Art == "schnee") f = Farben.Mische(f, "#ffffff", .7);
                    var e = o.Art == "blaetter" ? isl.Svg("path", g, "d", "M0,-5 Q4.2,-1.5 0,5 Q-4.2,-1.5 0,-5 Z") : o.Art == "quadrate" ? isl.Svg("rect", g, "x", -2, "y", -2, "width", 4, "height", 4) : o.Art == "tropfen" ? isl.Svg("path", g, "d", "M0,-5 Q3.4,0 0,3 Q-3.4,0 0,-5 Z") : isl.Svg("circle", g, "r", o.Art == "schnee" ? 1.7 : 1.5);
                    e.Attr("fill", f); q[i] = (x, los, sek, weit, gr, ph, e);
                }
            }
            double t = isl.T; bool hoch = o.Art == "funken", dreh = o.Art == "blaetter" || o.Art == "quadrate";
            foreach (var z in q) { double s = ((t * o.Tempo + z.los) % z.sek) / z.sek, y = isl.H.V + (hoch ? z.weit * (1 - s) : z.weit * s), x = isl.W.V * R.Misch(.04, .96, z.x) + 7 * Math.Sin(t * .9 + z.ph); z.e.Lage(x, y, dreh ? 160 * s + z.ph * 50 : 0, z.g); z.e.Deck = Math.Sin(Math.PI * s) * (hoch ? .6 + .4 * Math.Sin(t * 5 + z.ph) : .9); }
        }
    }
}
