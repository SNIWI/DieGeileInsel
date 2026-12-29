using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Zelda
{
    /// <summary>„Twilight Princess“: was in den Zuständen steht, Kopf und Verteilung der Seiten. Darunter die Bausteine der Seiten.</summary>
    public sealed partial class Tp
    {
        /// <summary>Baut den Inhalt eines Zustands. Bei neuen Daten (Neubau) übernimmt er den Auftritt des alten, nichts fährt noch einmal herein.</summary>
        public override void Inhalt(Box box, string zustand, Seite seite)
        {
            string a = Insel.Art(zustand); var b = new Fach { B = box }; Fach alt = box.Neubau ? faecher.Find(q => q.B == Isl.Box) : null; if (alt != null) { b.V = alt.V; b.Z = alt.Z; b.Sek = alt.Sek; b.Warte = alt.Warte; } else if (box.Neubau) b.V = 1;
            frisch = b; stundeText = null; if (a == "seite") seite ??= new Seite(zustand.Substring(2), "", "kreis");
            switch (a)
            {
                case "hinweis": Hinweis_(b); break; case "warten": Warten_(b); break; case "musik": Musik_(b); break; case "laden": Laden_(b); break; case "start": Start_(b); break; case "wetter": Wetter_(b); break;
                case "seite": SeiteMalen(b, seite, zustand.Substring(2)); GriffNeu(zustand.Substring(2), seite); break;
                case "maus": case "musikm": case "mehr": Mehr_(b, a); break;
                default: Treffer(b, 14, 3, 92, 34, "wetter"); break;
            }
            if (!box.Neubau) return;
            if (alt != null) faecher[faecher.IndexOf(alt)] = b; else faecher.Add(b);
            if (a == "seite") { baustelle = seite; Ziele(zustand, .46, 1); Instrument(zustand, false, true); mehr.Ziel(Math.Max(0, box.M.H - SH)); baustelle = null; }
            LaterneNeu(zustand); Stelle(b, Isl.T);
        }
        /// <summary>Unsichtbare Fläche, die eine Seite öffnet.</summary>
        Kn Treffer(Fach b, double x, double y, double w, double h, string geh) { var e = Kasten(b.K, x, y, w, h); e.Geh = geh; return e; }
        readonly Dictionary<string, string> textStand = new Dictionary<string, string>();
        /// <summary>Text an einem festen Platz: Ändert er sich bei neuen Daten, blendet er weich um.</summary>
        void Wechseltext(Fach b, Kn e, string platz, string neu)
        {
            neu ??= ""; if (b.B.Neubau && textStand.TryGetValue(platz, out var war) && war != neu) { e.Text = war; e.Merk = new Tausch { Neu = war }; Tausche(e, neu, () => e.Text = neu, false); } else e.Text = neu; textStand[platz] = neu;
        }
        static readonly string[] TAG = { "So", "Mo", "Di", "Mi", "Do", "Fr", "Sa" }, MONAT = { "Jan.", "Feb.", "März", "Apr.", "Mai", "Juni", "Juli", "Aug.", "Sep.", "Okt.", "Nov.", "Dez." };
        string KurzDatum => TAG[(int)D.Jetzt.DayOfWeek] + ", " + D.Jetzt.Day + ". " + MONAT[D.Jetzt.Month - 1];
        string AkkuWort => D.Laedt ? "Akku lädt" : "Akku " + D.Akku + " %";

        // ================= Kleine Zustände =================
        /// <summary>Goldfassung mit Zeichen oder Bild; ein Wert läuft als Lichtring außen herum.</summary>
        Kn Siegel(Fach b, double x, double y, double r, HinweisDaten h, double g)
        {
            var k = Gr(Ort(b.K, x, y)); Fassung(k, r, 8, 3); if (h.Bild != null) Rundbild(k, h.Bild, r - 2.4); else Strich(k, h.Z == "chat" ? "Brief" : h.Z, g, h.Fehler ? "var(--fehler)" : h.Gut ? "var(--zw)" : null);
            if (h.Wert is double w) { var ring = Pfad(k, null, "fill", "none", "stroke", h.Fehler ? "var(--fehler)" : "var(--zw)", "stroke-width", 2, "stroke-linecap", "round"); var f = Isl.Feder(R.Klemm(w), .5, 1); b.Heiss.Add(new Heisser { F = f, Fn = v => ring.D = Kreisbogen(0, 0, r, v) }); }
            return k;
        }
        void Hinweis_(Fach b)
        {
            var h = D.Nachricht ?? new HinweisDaten(); double c = b.B.M.W / 2; Teil(b, Siegel(b, c - 124, 25, 15.5, h, 18), .1, .8, 0, 0, .5); bool text = !string.IsNullOrEmpty(h.Text);
            Teil(b, Kurz(Txt(b.K, c - 98, text ? 6 : 15, 190, h.Wer, 15.5, h.Fehler ? "fehler" : "text", true, null, 700)), .2, .9, -8); if (text) Teil(b, Kurz(Txt(b.K, c - 98, 25.5, 190, h.Text, 12.5)), .35, 1, -8); Teil(b, Kurz(Txt(b.K, c + 86, 28, 64, h.App, 10, "text2", false, "center")), .4, 1);
        }
        void Warten_(Fach b)
        {
            var h = D.Warten ?? new HinweisDaten(); double W = b.B.M.W; var g = Gr(Ort(b.K, 26, 25)); Fassung(g, 15.5, 8, 3); var hof = Rund_(g, 0, 0, 14, "fill", "url(#sch_glut)"); var fl = Gr(g); Pfad(Ort(fl, 0, 1.5, 1.14), TRAENE, "fill", "url(#tr_glut)"); Pfad(fl, "M0,-3.4 V2.4 M0,5.6 V5.9", "fill", "none", "stroke", "var(--knopft)", "stroke-width", 2.3, "stroke-linecap", "round"); Teil(b, g, .1, .8, 0, 0, .5);
            // Knöpfe rechts: Ja und Nein. Ohne Knöpfe führt ein Klick auf die Island in den Chat
            var kn = new List<(string T, Action Fn, bool Voll)>(); if (h.Ja != null) kn.Add((h.JaText, h.Ja, true)); if (h.Nein != null) kn.Add((h.NeinText, h.Nein, h.Ja == null));
            double re = W - 14; for (int i = kn.Count - 1; i >= 0; i--)
            {
                var (t, fn, voll) = kn[i]; var e = Kasten(b.K, 0, 9, 100, 32); var gr = Gr(e); var tx = Txt(e, 0, 7.5, 200, t, 13, voll ? "knopft" : "text", false, "center", 700); double bw = kn.Count == 1 ? R.Klemm(tx.Textbreite + 26, 64, 110) : R.Klemm(tx.Textbreite + 22, 54, 92); e.Links = re - bw; e.B = bw; tx.B = bw; Kurz(tx); re -= bw + 8; e.Zeiger = true;
                string d = F($"M8,.8 H{bw - 8} C{bw - 7},5 {bw - 5},7 {bw - .8},8 V24 C{bw - 5},25 {bw - 7},27 {bw - 8},31.2 H8 C7,27 5,25 .8,24 V8 C5,7 7,5 8,.8 Z"); Pfad(gr, d, "fill", voll ? "url(#knopf)" : "url(#mulde)", "stroke", "url(#rand)", "stroke-width", 1.5); var hell = Pfad(gr, d, "fill", "#fff", "opacity", 0); Heiss(b, e, v => hell.Deck = v * .16, fn); Teil(b, e, .5, 1, 0, 5);
            }
            bool text = !string.IsNullOrEmpty(h.Text); double platz = Math.Max(60, re - 52); Teil(b, Kurz(Txt(b.K, 52, text ? 6 : 15, platz, h.Wer, 15.5, "text", true, null, 700)), .2, .9, -8); if (text) Teil(b, Kurz(Txt(b.K, 52, 25.5, platz, h.Text, 12.5)), .35, 1, -8);
            b.Leben.Add(t => { double p = .5 + .5 * Math.Sin(t * 2.3); hof.Deck = .5 + .5 * p; fl.Lage(0, 0, 0, .96 + .06 * p); });
        }
        double tonZeit; double tonAlt = -1;
        void Musik_(Fach b)
        {
            var m = D.Musik ?? new MusikDaten { Titel = "Keine Musik", Wer = "Es läuft gerade nichts" }; double c = b.B.M.W / 2; var g = Gr(Ort(b.K, c - 131, 18)); Fassung(g, 12, 8, 2.6); if (m.Bild != null) Rundbild(g, m.Bild, 10.2); else Strich(g, "Note", 14); Teil(b, g, 0, .8, 0, 0, .6);
            Teil(b, Kurz(Txt(b.K, c - 112, 2, 122, m.Titel, 13.5, "text", true, null, 700)), .1, .9, -6); Teil(b, Kurz(Txt(b.K, c - 112, 18.5, 122, m.Wer, 10.5, "text2")), .2, 1, -6);
            // Verlauf: ein Lichtring um die Fassung
            var ring = Pfad(g, null, "fill", "none", "stroke", "var(--zw)", "stroke-width", 2, "stroke-linecap", "round"); var f = Isl.Feder(R.Klemm(m.Pos), .5, 1); double alt = -1;
            // Heulen: ruhige Tonlinie über drei Linien
            var hg = Gr(b.K); double hx = c + 18; const double hb = 82; foreach (var y in new[] { 11, 18, 25 }) Pfad(hg, F($"M{hx},{y} H{hx + hb}"), "fill", "none", "stroke", "var(--linie)", "stroke-width", .6, "opacity", .28); var well = Pfad(hg, null, "fill", "none", "stroke", "url(#heul)", "stroke-width", 2, "stroke-linecap", "round"); var hof = Rund_(hg, 0, 0, 8, "fill", "url(#sch_zw)"); var kopf = Rund_(hg, 0, 0, 2.7, "fill", "var(--zw)"); Teil(b, hg, .3, 1);
            static double Ton(double q) { double a = Math.Sin(q * .62) * .62 + Math.Sin(q * 1.37 + 1.2) * .38; return 18 - 7 * Math.Tanh(a * 2.1) * (.72 + .28 * Math.Sin(q * .21)); }
            double tonWar = -1; bool spielt = m.Spielt;
            b.Leben.Add(t =>
            {
                double p = f.V * R.Sinus(R.Klemm(b.V)); if (Math.Abs(p - alt) > .0004) { alt = p; ring.D = Kreisbogen(0, 0, 12, p); }
                // Die Linie singt nur, solange Musik läuft
                if (tonAlt >= 0 && spielt && t > tonAlt) tonZeit += Math.Min(.1, t - tonAlt); tonAlt = t; if (tonZeit == tonWar) return; tonWar = tonZeit; double s = (tonZeit + 1.6) * 1.5; var d = new Weg(); for (int i = 0; i <= 30; i++) { double x = hx + i / 30.0 * (hb - 5), y = Ton(s + (i / 30.0 - 1) * 5.4); if (i == 0) d.M(x, y); else d.L(x, y); } well.D = d; double e = Ton(s); kopf.Lage(hx + hb - 5, e); hof.Lage(hx + hb - 5, e);
            });
        }
        void Laden_(Fach b)
        {
            double c = b.B.M.W / 2; var l = D.Laden; bool akku = l == null || l.Akku; if (Pro) LadenZellen(b, c, l); var e = Txt(b.K, c - 104, 2.5, 86, "", 14.5, "text", true, "center"); Teil(b, e, .1, .9, 0, 4); Teil(b, Kurz(Txt(b.K, c - 104, 19, 86, akku ? (string.IsNullOrEmpty(l?.Wer) ? "Lädt" : l.Wer) : l.Wer, 10.5, "text2", false, "center")), .3, 1, 0, 4);
            void Setze(string s) { if (e.Text == s) return; e.Text = s; e.Gr = 14.5; double br = e.Textbreite; if (br > 84) { e.Gr = Math.Max(10.5, 14.5 * 84 / br); e.Oben = 2.5 + (14.5 - e.Gr) * .7; } Kurz(e); }
            if (akku) b.Leben.Add(t => Setze((int)Math.Round(oel.Z > 0 ? Math.Min(D.Akku, oel.V * 100 + .3) : D.Akku) + " %")); else Setze(string.IsNullOrEmpty(l.Text) && l.Wert is double w ? Math.Round(w * 100) + " %" : l.Text);
        }

        // ================= Übersicht =================
        static readonly Dictionary<string, string> LEGENDE = new Dictionary<string, string> { ["stift"] = "schnell notieren", ["uhr"] = "stellen", ["sanduhr"] = "Tage zählen", ["kopieren"] = "Verlauf", ["zweig"] = "Arbeit", ["buero"] = "wer arbeitet", ["ton"] = "Lautstärke", ["kalender"] = "Termine", ["mehr"] = "alles andere", ["apps"] = "Programme", ["musik"] = "Wiedergabe", ["sonne"] = "Bildschirm", ["akku"] = "Ladestand", ["funk"] = "Geräte", ["chip"] = "Auslastung", ["laden"] = "Dateien", ["ordner"] = "Dateien", ["link"] = "Kürzel", ["haken"] = "Aufgaben", ["welt"] = "Uhren", ["stern"] = "Feiertage", ["mond"] = "Ruhe", ["chat"] = "schreiben", ["anruf"] = "Gespräch", ["kopf"] = "Sprachkanal", ["gruppe"] = "Besprechung", ["glocke"] = "Verlauf", ["claude"] = "Aufgaben", ["funke"] = "fragen", ["zahnrad"] = "Läufe", ["terminal"] = "Befehle", ["rechner"] = "umrechnen", ["bild"] = "ansehen", ["text"] = "ablesen", ["wolken"] = "Vorhersage" };
        string Legende(Feld f)
        {
            string z = f.Z ?? ""; if (z == "uhr" && D.Timer != null && !string.IsNullOrEmpty(D.Timer.Text)) return D.Timer.Text + " läuft"; if (z == "kalender" && D.Termine.Count > 0) return D.Termine.Count == 1 ? "1 Termin" : D.Termine.Count + " Termine"; if (z == "akku" && D.HatAkku) return D.Akku + " %"; if (z == "musik" && D.Musik != null) return D.Musik.Titel; if (z == "chip" && D.System != null) return D.System.Text;
            return LEGENDE.TryGetValue(z, out var t) ? t : "öffnen";
        }
        static string KachelZeichen(Feld f) => f.Z == "uhr" ? "Timer" : f.Z == "buero" ? "Büro" : f.Z == "mehr" ? "Mehr" : f.Z;
        static string In(double min) => min < 1 ? "jetzt" : min < 90 ? "in " + Math.Round(min) + " Min." : "in " + (Math.Round(min / 30) / 2).ToString("0.#", De) + " Std.";
        int wahlKachel;
        void Start_(Fach b)
        {
            double c = SW / 2; var k = b.K; if (!b.B.Neubau) wahlKachel = 0; var I = KarteInfo(); bool ak = KarteKey == "akku";
            Teil(b, Schatten(Txt(k, c - 130, 66, 260, D.Datum, 12.5, "text", false, "center")), .4, .8, 0, 5); if (D.HatAkku) { var q = Gr(k); Wechseltext(b, Txt(q, c + 156 + DX / 2, 34, 100, "", 11, "text", false, "center"), "start.akku", ak ? D.Laedt ? "lädt" : "Akku" : D.Akku + " %"); Teil(b, q, .5, .95); }
            var cap = Gr(k); Wechseltext(b, Schatten(Kurz(Txt(cap, c - 80, 81, 160, "", 11, "zw", false, "center"))), "start.cap", ak ? D.Gruss ?? Aussicht() : D.Gruss != null && KarteKey == "tag" ? D.Gruss : I.Cap); Teil(b, cap, .45, .9, 0, 5);
            // Gegenstands-Rad
            double mx = 150 + DX * .3, my = 156 + DY * .55, rx = 115 + DX * .28, ry = 55 + DY * .4; var s = Gr(k); var bahn = Gr(s); Oval(bahn, mx, my, rx, ry, "fill", "none", "stroke", "var(--g5)", "stroke-width", 3); Oval(bahn, mx, my, rx, ry, "fill", "none", "stroke", "url(#ring)", "stroke-width", 1.3, "opacity", .85); Oval(bahn, mx, my, rx - 5, ry - 5, "fill", "none", "stroke", "var(--linie)", "stroke-width", .5, "opacity", .35); Teil(b, bahn, .3, .75);
            var nabe = Gr(Ort(s, mx, my)); Oval(nabe, 0, 0, 74, 36, "fill", "url(#sch_zw)", "opacity", .28); Teil(b, nabe, .45, .9); var name = Kurz(Txt(k, mx - 66, my - 21, 132, "", 20, "text", true, "center")); var sub = Kurz(Txt(k, mx - 62, my + 5, 124, "", 11.5, "text2", false, "center")); Teil(b, name, .55, 1); Teil(b, sub, .6, 1);
            var zq = Fest("nabe", () => new Ranke(Spirale(2, 0, -.5, 34, .05, -.34, 22), 1.4, .7, new[] { new BlattAn(.3, 1, 4.4) }, 1.1).D()); foreach (var y in new[] { 29, -25 }) foreach (var q in new[] { 1, -1 }) PfadG(Ort(nabe, 0, y, q, Math.Sign(y)), zq, "fill", "url(#filigran)", "opacity", .8);
            int n = Math.Min(8, D.Kacheln.Count); if (n > 0) wahlKachel = Math.Min(wahlKachel, n - 1); var dinge = new (Kn G, Kn Hof, Kn Ring, Kn T, Feder F, double A, double X, double Y)[n];
            void Waehle(int i) { wahlKachel = i; for (int j = 0; j < n; j++) dinge[j].F.Ziel(j == i ? 1 : 0); Beschrifte(i); if (s.Letztes != dinge[i].G) s.Dazu(dinge[i].G); }
            void Beschrifte(int i) { name.Text = D.Kacheln[i].T; name.Gr = 20; double br = name.Textbreite; if (br > 130) name.Gr = Math.Max(13, 20 * 130 / br); name.H = 25; name.Oben = my - 21 + (20 - name.Gr) * .5; sub.Text = Legende(D.Kacheln[i]); }
            for (int i0 = 0; i0 < n; i0++)
            {
                int i = i0; var q = D.Kacheln[i]; double a = i / (double)n * 2 * PI - PI / 2, x = mx + Math.Cos(a) * rx, y = my + Math.Sin(a) * ry; var g = Gr(s); var hof = Rund_(g, 0, 0, 25, "fill", "url(#sch_zw)"); Fassung(g, 15, 4, 3); if (q.Bild != null) Rundbild(g, q.Bild, 12.6); var ring = Rund_(g, 0, 0, 15, "fill", "none", "stroke", "var(--zw)", "stroke-width", 1.2); if (q.Bild == null) Strich(g, KachelZeichen(q), 17);
                var t = Kurz(Txt(k, x - 35, y + 16.5, 70, q.T, 10.5, "text", false, "center")); t.Attr("text-shadow", "0 1px 2px var(--seite)"); if (Isl.Seitenschrift > 1.12) t.Seitenschrift = 1.12; g.Griff = new Rect(-19, -19, 38, 38); foreach (var e in new[] { g, t }) { e.Rein = () => Waehle(i); e.Geh = q.Geh; e.Klick = q.Tipp; e.Rechts = q.Rechts; e.Zeiger = true; } dinge[i] = (g, hof, ring, t, Isl.Feder(i == wahlKachel ? 1 : 0, .3, .8), a, x, y);
            }
            if (n > 0) { Beschrifte(wahlKachel); s.Dazu(dinge[wahlKachel].G); } else { name.Text = "Leer"; sub.Text = "keine Kacheln"; }
            // Termine auf dunklem Pergament
            double pw = 222 + DX * (DX < 0 ? .25 : .4), ph = 132 + DY, zz = 30.5 + DY * .3; var pg = Kasten(k, SW - 28 - pw, 100, pw, ph); pg.Geh = "s:calendar"; PfadG(pg, Fest("termine", () => { var r = R.Zufall(5); var li = new List<Point>(); var re = new List<Point>(); for (int i = 0; i <= 14; i++) { double y = 5 + i / 14.0 * (ph - 10); li.Insert(0, new Point(3 + r() * 2.6, y)); re.Add(new Point(pw - 3 - r() * 2.6, y)); } return new Weg().Zug(new[] { new Point(4, 5) }.Concat(re).Concat(li)).Z().Geo(); }), "fill", "url(#perg)", "stroke", "var(--prand)", "stroke-width", .9, "stroke-linejoin", "round");
            if (!Pro) foreach (var y in new[] { 4, ph - 4 }) { Recht(pg, 0, y - 4, pw, 8, 4, "fill", "var(--g5)"); Recht(pg, 1, y - 3, pw - 2, 6, 3, "fill", "url(#perg)", "stroke", "var(--prand)", "stroke-width", .7); foreach (var x in new[] { 2, pw - 2 }) { Rund_(pg, x, y, 4.6, "fill", "var(--g5)"); Rund_(pg, x, y, 3.6, "fill", "url(#ring)"); } }
            var zl = Fest("terminranke", () => new Ranke(Spirale(4, 0, -.28, 62, .016, .3, 30), 1.5, .7, new[] { new BlattAn(.22, -1, 5), new BlattAn(.42, 1, 4.4) }, 1.3).D()); Txt(pg, 14, 8, pw - 28, D.Termine.Count == 0 && D.Statt.Count > 0 ? "Keine Termine" : D.Termine.Count == 1 ? "Nächster Termin" : "Nächste Termine", 14, "text", true, "center", 700); foreach (var q in new[] { 1, -1 }) PfadG(Ort(pg, pw / 2, 29, q, .42), zl, "fill", "url(#filigran)");
            int zahl = Math.Min(3, D.Termine.Count); if (zahl == 0 && D.Statt.Count == 0) { Traene(pg, pw / 2, 56, 1.6, "gold").Setze(1); Txt(pg, 14, 76, pw - 28, "Heute steht", 13, "text", false, "center"); Txt(pg, 14, 93, pw - 28, "nichts mehr an", 13, "text", false, "center"); }
            double tx = Math.Max(80, 43 + Txt(null, 0, 0, 60, "00:00", 15.5, "text", true).Textbreite);   // große Schrift: der Text rückt hinter die Uhrzeit
            for (int i = 0; i < zahl; i++)
            {
                var q = D.Termine[i]; double y = 37 + (zz - 30.5) / 2 + i * zz, min = Math.Round((q.H + q.M / 60.0 - D.Stunde) * 60); Traene(pg, 22, y + 15, 1.18).Setze(R.Klemm(1 - min / 180) * (i > 0 ? .5 : 1)); Txt(pg, 37, y + 4, 60, q.H + ":" + q.M.ToString("00"), 15.5, "text", true); var rest = i == 0 ? Txt(pg, pw - 64, y + 7.5, 52, In(min).Replace("in ", ""), 11, "zw", false, "right") : null; Kurz(Txt(pg, tx, y + 6.5, pw - 12 - tx - (rest == null ? 0 : Math.Max(46, rest.Textbreite + 7)), q.Text, 12.5)); if (i > 0) Pfad(pg, F($"M14,{y - 1.5} H{pw - 14}"), "fill", "none", "stroke", "var(--prand)", "stroke-width", .6, "opacity", .55);
            }
            // Freie Zeilen: was sonst gerade ansteht
            for (int i = zahl; i < 3 && i - zahl < D.Statt.Count; i++)
            {
                var q = D.Statt[i - zahl]; double y = 37 + (zz - 30.5) / 2 + i * zz; var ze = Kasten(pg, 0, y, pw, zz); ze.Griff = new Rect(8, 0, pw - 16, zz); ze.Klick = q.Tipp; ze.Zeiger = true; Strich(Ort(ze, 22, 15), KachelZeichen(new Feld { Z = q.Z }), 16);
                Kn re = string.IsNullOrEmpty(q.R) ? null : Txt(ze, pw - 104, 7.5, 92, q.R, 11, "zw", false, "right"); double breit = re == null ? 0 : Math.Min(92, re.Textbreite) + 8; Kurz(Txt(ze, 37, 6.5, pw - 49 - breit, q.T, 12.5)); if (i > 0) Pfad(pg, F($"M14,{y - 1.5} H{pw - 14}"), "fill", "none", "stroke", "var(--prand)", "stroke-width", .6, "opacity", .55);
            }
            var auf = new RectangleGeometry(); Teil(b, pg, .4, .95, 0, 0, 1, p => { if (p >= 1) pg.Schnitt = null; else { auf.Rect = new Rect(-6, -6, Math.Max(0, pw + 6 - pw * (1 - p) * .6), ph + 12); pg.Schnitt = auf; } });
            double vAlt = -1; var fAlt = new double[n]; b.Leben.Add(_ =>
            {
                double g = R.Klemm(b.V); bool neu = g != vAlt; vAlt = g; for (int i = 0; i < n; i++)
                {
                    ref var q = ref dinge[i]; double v = q.F.V; if (!neu && v == fAlt[i]) continue; fAlt[i] = v; double nah = Math.Abs(Math.Cos(q.A)) * .16 + (i % 2 == 1 ? .06 : 0), p = R.Aus(R.Stueck(g, .28 + nah, .8 + nah)), x = R.Misch(mx, q.X, p) + (mx - q.X) * .07 * v, y = R.Misch(my, q.Y, p) + (my - q.Y) * .07 * v;
                    q.G.Lage(x, y, 0, (.4 + .6 * p) * (1 + .3 * v)); q.G.Deck = p; q.Hof.Deck = R.Klemm(v) * .9; q.Ring.Deck = R.Klemm(v); q.T.Deck = R.Stueck(p, .7, 1) * (1 - R.Klemm(v * 1.3));
                }
            });
        }
        readonly Dictionary<string, Geometry> fest = new Dictionary<string, Geometry>();
        /// <summary>Formen, die sich nie ändern, nur einmal rechnen.</summary>
        Geometry Fest(string key, Func<Geometry> bau) { if (fest.TryGetValue(key, out var g)) return g; if (fest.Count > 400) fest.Clear(); g = bau(); if (g.CanFreeze) g.Freeze(); return fest[key] = g; }

        // ================= Wetter =================
        void Wetter_(Fach b)
        {
            double c = SW / 2; var k = b.K; var W = D.Wetter; Teil(b, Kurz(Txt(k, 23.5, 34, 100, D.Ort, 11)), .5, .9); if (D.HatAkku) Teil(b, Txt(k, c + 156 + DX / 2, 34, 100, D.Akku + " %", 11, "text", false, "center"), .5, .9);
            Kn t1 = Schatten(Kurz(Txt(k, c - 120, 67, 240, "", 15, "text", true, "center", 700))), t2 = Schatten(Kurz(Txt(k, c - 130, 86, 260, "", 11.5, "text", false, "center"))); Teil(b, t1, .45, .85, 0, 5); Teil(b, t2, .5, .9, 0, 5);
            if (W == null) { t1.Text = "Kein Wetter"; t1.Oben = 78; t2.Text = "Noch nichts geladen oder ausgeschaltet"; t2.Oben = 100; LeerBild(b, k, 24, 134, SW - 48, SH - 150, "wolken", "Sobald Wetter da ist, erscheinen hier Stunden und Tage", .5); return; }
            void Melde(StundeDaten s) { t1.Text = s != null ? s.H + " Uhr: " + WetterWort(s.Code) : W.Text; t2.Text = s != null ? "Jetzt " + W.Grad + "°, " + W.Text : "Gefühlt " + W.Gefuehlt + "°, Wind " + W.Wind + " km/h"; } Melde(stundeJetzt); stundeText = s => { if (k.Da) Melde(s); };
            // Ranke mit Lichttränen
            int n = Math.Min(D.Stunden.Count, 15); if (n >= 2)
            {
                double x0 = 31, dx = (SW - 62) / (n - 1), y0 = 124 + DY * .3; double Yy(double x) => y0 + Math.Sin((x - x0) / dx * PI) * 2; var pts = new List<Point>(); for (double x = 16; x <= SW - 16; x += 4) pts.Add(new Point(x, Yy(x))); int mitte = pts.FindIndex(p => p.X >= c); var rr = new[] { pts.Skip(mitte).ToList(), Enumerable.Reverse(pts.Take(mitte + 1)).ToList() }.Select(p => new Ranke(p, 2.1, 1.2, WechselBlatt(13, .03, .97, 6.4, .75))).ToArray(); var re = rr.Select(_ => Pfad(k, null, "fill", "url(#filigran)")).ToArray(); b.Teile.Add(v => { double g = R.Sinus(R.Stueck(v, .2, .9)); for (int i = 0; i < 2; i++) re[i].D = g >= 1 ? Fest("wetterranke" + n + i, () => rr[i].D()) : rr[i].D(g); });
                for (int i0 = 0; i0 < n; i0++)
                {
                    int i = i0; var q = D.Stunden[i]; double x = x0 + i * dx, y = Yy(x), ab = Math.Abs(x - c) / c * .25; bool ist = i == 1; var g = Gr(k); if (ist) Rund_(g, x, y + 11, 15, "fill", "url(#sch_zw)"); Traene(g, x, y + 10.5, ist ? 1.02 : .88).Setze(i == 0 ? 1 : ist ? D.Jetzt.Minute / 60.0 : 0); var e = Kasten(k, x - dx / 2, 107 + DY * .3, dx, 68);
                    Txt(e, -6, 0, dx + 12, ist ? "Jetzt" : q.H.ToString(), 10.5, ist ? "zw" : i > 0 ? "text" : "text2", false, "center", ist ? 700 : 400); WetterEl(g, x, y + 28, 19, q.Code, q.Tag); Txt(e, 1.5, 56, dx, q.Grad + "°", 11.5, i > 0 ? "text" : "text2", false, "center").Oben = 53; e.Rein = () => Stunde_(i > 1 ? q : null); e.Raus = () => Stunde_(null); Teil(b, e, .4 + ab, .75 + ab, 0, 6); Teil(b, g, .4 + ab, .75 + ab, 0, 6);
                }
            }
            // Tage in Goldfassungen
            int z = Math.Min(7, D.Tage.Count); if (z == 0) return; double ta = 6, tw = Math.Min(88, (SW - 52 - (z - 1) * ta) / z), tx = (SW - z * tw - (z - 1) * ta) / 2, en = tw / 69;
            for (int i = 0; i < z; i++)
            {
                var q = D.Tage[i]; var e = Kasten(k, tx + i * (tw + ta), 182 + DY * .7, tw, 52); string d = F($"M9,.8 H{tw - 9} C{tw - 8},5 {tw - 5},8 {tw - .8},9 V20 Q{tw - .4},24.4 {tw + 2},26 Q{tw - .4},27.6 {tw - .8},32 V43 C{tw - 5},44 {tw - 8},47 {tw - 9},51.2 H9 C8,47 5,44 .8,43 V32 Q.4,27.6 -2,26 Q.4,24.4 .8,20 V9 C5,8 8,5 9,.8 Z"); Pfad(e, d, "fill", "url(#mulde)", "stroke", "var(--g5)", "stroke-width", 2.6); Pfad(e, d, "fill", "none", "stroke", "url(#rand)", "stroke-width", i > 0 ? 1.1 : 1.7); WetterEl(e, 20 * en, 31, 25 * en, q.Code, true);
                Txt(e, 0, 4, tw, q.Tag, 11, i > 0 ? "text2" : "text", false, "center", i > 0 ? 400 : 700); Txt(e, 35 * en, 17.5, 32 * en, q.Max + "°", 13, "text", false, "center"); Txt(e, 35 * en, 33, 32 * en, q.Min + "°", 11, "text2", false, "center"); double ab = Math.Abs(i - (z - 1) / 2.0) * .06; Teil(b, e, .5 + ab, .85 + ab, 0, 8);
            }
        }

        // ================= Seiten: Kopf und Verteilung =================
        /// <summary>Alles, was ein Baustein zum Zeichnen braucht.</summary>
        sealed class Bau { public Fach B; public Kn K; public double X, W, Von; public string Key; public Seite S; public int Nr; }
        /// <summary>Seite ohne Zahl (die Island zeigt ihren eigenen Inhalt): kein Bogen, dafür mehr Platz.</summary>
        static bool Schlicht(Seite s) => s != null && s.Haupt.Wert == null && string.IsNullOrEmpty(s.Haupt.Text) && string.IsNullOrEmpty(s.Haupt.Unter) && s.Bloecke.Count > 0 && s.Bloecke[0] is Eigen;
        void SeiteMalen(Fach b, Seite q, string key)
        {
            const double lu = 8, X = 24; double W = SW - 48; bool schlicht = Schlicht(q); double oben = schlicht ? 48 : 88, unten = b.B.M.H - 15; if (schlicht) { Recht(b.K, 0, 40, SW, 30, 0, "fill", "url(#boden)"); Recht(b.K, 0, 69.5, SW, Math.Max(0, unten - 60), 0, "fill", "var(--seite)"); } SeitenKopf(b, q, key); int nr_ = 0;
            void Setze(List<Baustein> bl, double x, double w, double y0, double y1, double von)
            {
                if (bl.Count == 0) return; var m = bl.Select(e => Hoehe(e, w)).ToArray(); double platz = y1 - y0 - lu * (bl.Count - 1), min = m.Sum(v => v.Min), mehr_ = m.Sum(v => v.Max - v.Min), dehn = m.Sum(v => v.Min - v.Sicht), f = R.Klemm((platz - min) / (mehr_ > 0 ? mehr_ : 1)), eng = min > platz && dehn > 0 ? R.Klemm((min - platz) / dehn) : 0;
                var h = m.Select(v => eng > 0 ? v.Min - (v.Min - v.Sicht) * eng : v.Min + (v.Max - v.Min) * f).ToArray(); double summe = h.Sum(); if (summe > platz + 1) { for (int i = 0; i < h.Length; i++) h[i] *= platz / summe; summe = platz; } double rest = Math.Max(0, platz - summe), y = y0 + rest * .42, zw = rest * .16 / Math.Max(1, bl.Count - 1);
                for (int i = 0; i < bl.Count; i++) { Mal(new Bau { B = b, K = b.K, X = x, W = w, Von = von + Math.Min(i, 3) * .1, Key = key, S = q, Nr = nr_++ }, bl[i], y, h[i]); y += h[i] + lu + zw; }
            }
            if (q.Bloecke.Count > 1 && q.Bloecke[0] is Monat) { Setze(q.Bloecke.Take(1).ToList(), X, 208 + DX * .3, oben, unten, .3); Setze(q.Bloecke.Skip(1).ToList(), X + 218 + DX * .3, W - 218 - DX * .3, oben, unten, .4); } else Setze(q.Bloecke, X, W, oben, unten, .3);
        }
        /// <summary>Kopf jeder Seite: Zurück in einer Goldfassung und der Titel; Zahl und Bogen wandern von selbst herbei.</summary>
        void SeitenKopf(Fach b, Seite q, string key)
        {
            string titel = q.Titel ?? ""; bool lang = titel.Length > 11; var g = Gr(Ort(b.K, 34, 27)); var k = Gr(g); Fassung(k, 11, 4, 2.6, 1.7); Strich(k, "Zurueck", 12, "var(--text)"); var tg = Gr(b.K); var t = Schatten(Kurz(Txt(tg, 49, lang ? 18.5 : 18, 118, titel, lang ? 12.5 : 14.5, "text", true, null, 700)), "0 1px 3px rgba(0,0,0,.6)"); var th = Kurz(Txt(tg, 49, lang ? 18.5 : 18, 118, titel, lang ? 12.5 : 14.5, "zw", true, null, 700));
            var fl = Treffer(b, 18, 12, Math.Min(150, 40 + t.Textbreite), 31, "start"); Heiss(b, fl, x => { k.Lage(0, 0, 0, 1 + .12 * x); th.Deck = x; }); Teil(b, g, .25, .7); Teil(b, tg, .3, .75, -8);
            if (!string.IsNullOrEmpty(q.Haupt.Unter)) Teil(b, Schatten(Kurz(Txt(b.K, SW / 2 - 80 + (key == "battery" && D.HatAkku ? 30 : 0), 66, 160, q.Haupt.Unter, 12.5, "text", false, "center"))), .4, .85, 0, 5);
            // „Alles“: führt zur Ansicht mit allen Funktionen
            if (q.Alles != null)
            {
                var e = Kasten(b.K, SW - 73, 42, 56, 21); string d = Plakette(56, 21, 5); Pfad(e, d, "fill", "url(#mulde)", "stroke", "var(--g5)", "stroke-width", 2.2); Pfad(e, d, "fill", "none", "stroke", "url(#rand)", "stroke-width", 1); var hell = Pfad(e, d, "fill", "none", "stroke", "var(--zw)", "stroke-width", 1.3, "opacity", 0); Txt(e, 0, 3.6, 56, "Alles", 11, "text", false, "center", 700); Heiss(b, e, x => hell.Deck = x * .9, q.Alles); Teil(b, e, .4, .85, 0, 4);
            }
        }

        // ================= Bogen als Regler =================
        Schieber bogenZiel;
        /// <summary>Ton und Helligkeit: Gibt es einen Regler mit genau diesem Wert, lässt sich auch der Bogen ziehen.</summary>
        void GriffNeu(string key, Seite s)
        {
            bogenZiel = (key == "sound" || key == "brightness") && s?.Haupt.Wert is double w ? s.Bloecke.OfType<Regler>().SelectMany(r => r.Zeilen).FirstOrDefault(q => q.Setze != null && Math.Abs(q.W - w) < .006) : null; griffB.Runter = griffB.Zieht = bogenZiel != null ? Ziehe : (Action<Point>)null; griffB.Zeiger = true;
        }
        void Ziehe(Point p) { if (bogenZiel == null) return; double x = (p.X - fBogen[0].V) / Math.Max(1, fBogen[2].V), w = R.Klemm((Math.Acos(R.Klemm(-x, -1, 1)) / PI - .015) / .97); posM.Ziel(.015 + .97 * w); wert.Ziel(w); iText.Setze(bogenZiel.Schreibe?.Invoke(w) ?? Math.Round(w * 100) + " %"); bogenZiel.Setze(w); }

        // ================= Werkzeug der Bausteine =================
        /// <summary>Dunkles Pergament mit ausgefransten Seiten, ab 60 Höhe mit Rollstäben.</summary>
        Kn Pergament(Kn wo, double x, double y, double w, double h, int saat = 5, bool stab = true)
        {
            var g = x == 0 && y == 0 ? wo : Ort(wo, x, y); string key = F($"perg|{w:0.0}|{h:0.0}|{saat}"); PfadG(g, Fest(key, () =>
            {
                var r = R.Zufall(saat); int n = Math.Max(3, (int)Math.Round(h / 12)); var li = new List<Point>(); var re = new List<Point>(); for (int i = 0; i <= n; i++) { double q = 2 + i / (double)n * (h - 4); li.Insert(0, new Point(1.4 + r() * 2.6, q)); re.Add(new Point(w - 1.4 - r() * 2.6, q)); }
                return new Weg().Zug(new[] { new Point(3, 2) }.Concat(re).Concat(li)).Z().Geo();
            }), "fill", "url(#perg)", "stroke", "var(--prand)", "stroke-width", .9, "stroke-linejoin", "round");
            PfadG(g, Fest(key + "f", () => { var r = R.Zufall(saat + 9); var d = new Weg(); for (int i = 0; i < w / 26; i++) { double a = 8 + r() * (w - 30), b = 5 + r() * (h - 10), l = 4 + r() * 12; d.M(a, b).h(l); } return d.Geo(); }), "fill", "none", "stroke", "var(--prand)", "stroke-width", .7, "opacity", .16, "stroke-linecap", "round");
            if (stab && !Pro) foreach (var q in new[] { 1.5, h - 1.5 }) { Recht(g, 0, q - 2.6, w, 5.2, 2.6, "fill", "var(--g5)"); Recht(g, 1, q - 1.8, w - 2, 3.6, 1.8, "fill", "url(#perg)", "stroke", "var(--prand)", "stroke-width", .6); foreach (var p in new[] { 1.5, w - 1.5 }) { Rund_(g, p, q, 3.7, "fill", "var(--g5)"); Rund_(g, p, q, 2.8, "fill", "url(#ring)"); } }
            return g;
        }
        /// <summary>Gefasste Plakette mit eingezogenen Ecken.</summary>
        static string Plakette(double w, double h, double k = 7) => F($"M{k},.8 H{Weg.Z2(w - k)} C{Weg.Z2(w - k + 1)},{Weg.Z2(k * .6)} {Weg.Z2(w - k * .6)},{Weg.Z2(k - 1)} {Weg.Z2(w - .8)},{k} V{Weg.Z2(h - k)} C{Weg.Z2(w - k * .6)},{Weg.Z2(h - k + 1)} {Weg.Z2(w - k + 1)},{Weg.Z2(h - k * .6)} {Weg.Z2(w - k)},{Weg.Z2(h - .8)} H{k} C{k - 1},{Weg.Z2(h - k * .6)} {Weg.Z2(k * .6)},{Weg.Z2(h - k + 1)} .8,{Weg.Z2(h - k)} V{k} C{Weg.Z2(k * .6)},{k - 1} {k - 1},{Weg.Z2(k * .6)} {k},.8 Z");
        string TafelFeld(Kn wo, double w, double h, double k = 8, string fuell = "url(#mulde)") { string d = Plakette(w, h, k); Pfad(wo, d, "fill", fuell, "stroke", "var(--g5)", "stroke-width", 2.8); Pfad(wo, d, "fill", "none", "stroke", "url(#rand)", "stroke-width", 1.3); return d; }
        Kn ZeichenEl(Kn wo, double x, double y, string n, double g, string farbe = null) => Strich(Ort(wo, x, y), n, g, farbe);
        sealed class Welle_ { public Geometry Duenn, Ganz; public Ranke R; }
        readonly Dictionary<(double, double, double, double, double), Welle_> wellen = new Dictionary<(double, double, double, double, double), Welle_>();
        /// <summary>Sanft gewellte Ranke von x0 bis x1 um die Höhe 0: dünne Linie und gewachsenes Stück.</summary>
        Welle_ WellenRanke(double x0, double x1, double am = 1.8, double l = .075, double bl = 16)
        {
            var key = (Math.Round(x0, 1), Math.Round(x1, 1), am, l, bl); if (wellen.TryGetValue(key, out var q)) return q; if (wellen.Count > 60) wellen.Clear(); var p = new List<Point>(); for (double x = x0; x < x1; x += 5) p.Add(new Point(x, Math.Sin((x - x0) * l) * am)); p.Add(new Point(x1, Math.Sin((x1 - x0) * l) * am));
            var r = new Ranke(p, 2, 1.8, WechselBlatt(Math.Max(3, (int)Math.Round((x1 - x0) / bl)), .03, .97, 6.4, .85)); return wellen[key] = new Welle_ { R = r, Duenn = new Ranke(p, 1, 1).D(), Ganz = r.D() };
        }
        /// <summary>Kleiner Himmelsbogen mit Sonne oder Mond zur Stunde h.</summary>
        void MiniBogen(Kn wo, double x, double y, double a, double b, double d, double h)
        {
            var g = Gr(wo); double t = TagAnteil(h); var p = BogenPunkt(x, y, a, b, R.Klemm((h - 4 + 24) % 24 / 24)); var w = BogenWeg(x, y, a, b); PfadG(g, w, "fill", "none", "stroke", "var(--g5)", "stroke-width", d + 3); PfadG(g, w, "fill", "none", "stroke", "url(#bandk)", "stroke-width", d);
            foreach (var q in new[] { 1, -1 }) PfadG(g, BogenWeg(x, y, a + q * (d / 2 + .5), b + q * (d / 2 + .5)), "fill", "none", "stroke", "url(#rand)", "stroke-width", 1); foreach (var q in new[] { 1, -1 }) Rund_(g, x + q * a, y + 1, d * .5 + 1, "fill", "url(#gold)", "stroke", "var(--g5)", "stroke-width", .5); Rund_(g, p.X, p.Y, 12, "fill", "url(#sch_" + (t > .5 ? "gold" : "zw") + ")"); WetterEl(g, p.X, p.Y, 17, 0, t > .5);
        }
        /// <summary>Tränen-Gefäß: große Träne in Goldfassung mit wogender Füllung.</summary>
        Action<double, double> Gefaess(Kn wo, double x, double y, double s, string farbe = "zw")
        {
            var g = Ort(wo, x, y, s); double k = 1 / s; Rund_(g, 0, 1.5, 9, "fill", "url(#sch_" + farbe + ")", "opacity", .55); Pfad(g, TRAENE, "fill", "var(--sw)", "fill-opacity", .75); var fg = Gr(g); fg.Schnitt = Weg.Aus(TRAENE); var f = Pfad(fg, null, "fill", "url(#tr_" + farbe + ")");
            Pfad(g, TRAENE, "fill", "none", "stroke", "var(--g5)", "stroke-width", 3.4 * k); Pfad(g, TRAENE, "fill", "none", "stroke", "url(#ring)", "stroke-width", 2 * k); Oval(g, -2.6, 2, .55, 1.7, "fill", "#fff", "opacity", .5, "transform", "rotate(14 -2.6 2)"); Pfad(g, "M-3.4,7.6 C-1.6,8.7 1.6,8.7 3.4,7.6 L2.2,9.4 H-2.2 Z M-1.1,-6 C-1.5,-7.4 -.6,-7.6 0,-9 C.6,-7.6 1.5,-7.4 1.1,-6 Z", "fill", "url(#gold)", "stroke", "var(--g5)", "stroke-width", .5 * k);
            return (v, t) => { double y0 = 7.4 - 14.8 * v, a = .45 * Math.Sin(t * 1.9); f.D = new Weg().M(-6, y0 + a).Q(-3, y0 - a * 1.6, 0, y0).Q(3, y0 + a * 1.6, 6, y0 - a).V(9).H(-6).Z(); };
        }
        /// <summary>Ausschnitt, der mit dem Mausrad rollt, wenn nicht alles hineinpasst; rechts zeigt ein feiner Goldstab die Stelle.</summary>
        (Kn K, Roller R) Rollfeld(Bau c, Kn wo, string key, double x, double y, double w, double h, double ganz, double schritt)
        {
            var f = Kasten(wo, x, y, w, h); var i = Kasten(f, 0, 0, w, Math.Max(ganz, h)); if (ganz <= h + .5) return (i, null); var r = new Roller(Isl, c.B.B, key + c.Nr, f, i, ganz, schritt);
            double bh = Math.Max(14, (h - 6) * r.Teil); Recht(wo, x + w - 5, y + 3, 2.6, h - 6, 1.3, "fill", "var(--sw)", "opacity", .4); var stab = Recht(wo, x + w - 5, 0, 2.6, bh, 1.3, "fill", "url(#goldS)"); stab.Lage(0, y + 3 + (h - 6 - bh) * r.Stand); c.B.Leben.Add(_ => stab.Lage(0, y + 3 + (h - 6 - bh) * r.Stand)); return (i, r);
        }
        /// <summary>Baut nur, was gerade zu sehen ist; der Rest kommt beim Rollen dazu.</summary>
        static void Sichtbar(Fach B, Roller r, double hoehe, double[] oben, double[] h, Action<int> bau)
        {
            if (r == null) { for (int i = 0; i < oben.Length; i++) bau(i); return; } var da = new bool[oben.Length]; double war = double.NaN;
            bool Neu() { double s = r.Weg; if (s == war) return false; war = s; bool n = false; for (int i = 0; i < oben.Length; i++) if (!da[i] && oben[i] < s + hoehe + 40 && oben[i] + h[i] > s - 40) { da[i] = n = true; bau(i); } return n; }
            Neu(); B.Leben.Add(_ => { if (Neu()) B.Alt = -1; });
        }
        /// <summary>Nichts da: graues Zeichen und ein kurzer Satz.</summary>
        void LeerBild(Fach b, Kn wo, double x, double y, double w, double h, string zeichen, string text, double von)
        {
            var g = Gr(wo); bool klein = h < 62; double cy = y + h / 2; double zx = klein ? x + 24 : x + w / 2, zy = klein ? cy : cy - 12; if (zeichen == "wolken") WetterEl(g, zx, zy - 4, 34, 3, true); else ZeichenEl(g, zx, zy, zeichen, klein ? 20 : 26, "var(--text2)").Deck = .75; Kurz(klein ? Txt(g, x + 44, cy - 8, w - 56, text, 12.5, "text2") : Txt(g, x + 10, cy + 8, w - 20, text, 12.5, "text2", false, "center")); Teil(b, g, von, von + .4, 0, 5);
        }
        readonly Dictionary<(string, int), int> zeilenZahl = new Dictionary<(string, int), int>();
        /// <summary>Wie viele Zeilen braucht der Text bei dieser Breite?</summary>
        int Umbruch(Kn e, string text, double breite)
        {
            var key = (text, (int)breite); if (zeilenZahl.TryGetValue(key, out var n)) return n; if (zeilenZahl.Count > 300) zeilenZahl.Clear(); var war = e.Text; double B(string s) { e.Text = s; return e.Textbreite; }
            double leer = B("a b") - B("ab"); foreach (var absatz in text.Split('\n')) { double z = 0; n++; foreach (var wort in absatz.Split(' ')) { double b = B(wort); if (z > 0 && z + leer + b > breite) { n++; z = b; } else z += (z > 0 ? leer : 0) + b; } } e.Text = war; return zeilenZahl[key] = Math.Max(1, n);
        }

        // ================= Bausteine =================
        const double VIEL = 4000;
        /// <summary>Höhe eines Bausteins: mindestens, höchstens und – wenn er rollen kann – das Wenigste, das noch gut aussieht.</summary>
        (double Min, double Max, double Sicht) Hoehe(Baustein e, double w)
        {
            (double, double, double) H(double a, double b, double s = -1) => (a, b, s < 0 ? a : Math.Min(a, s));
            switch (e)
            {
                case Liste l: return l.Zeilen.Count == 0 ? H(56, 110, 40) : H(l.Zeilen.Count * 30 + 6, l.Zeilen.Count * 42 + 8, 72);
                case Regler r: return H(r.Zeilen.Count * 27, r.Zeilen.Count * 38, 81);
                case Raster r: { if (r.Felder.Count == 0) return H(56, 110, 40); int z = (int)Math.Ceiling(r.Felder.Count / (double)Math.Max(1, r.Spalten)); return H(z * 52, z * 84, 58); }
                case Kurve _: return H(66, 112);
                case Ringe r: { int z = (int)Math.Ceiling(r.Teile.Count / 4.0); return H(z * 58, z * 88, 50); }
                case Textfeld t: return t.Eigen != null ? H(110, VIEL) : t.Form == "laufend" ? H(98, 128) : H(110, 176);
                case Chat c: { double s = ChatHoehe(c, w); return s == 0 ? H(56, 110, 40) : H(s, s * 1.3, 84); }
                case Eingabe _: return H(32, 36);
                case Knoepfe _: return H(32, 34);
                case Monat _: return H(172, 176);
                case Uhren u: { int z = (int)Math.Ceiling(u.Orte.Count / 4.0); return u.Orte.Count == 0 ? H(56, 110) : H(z * 130, z * 158, 130); }
                case PlayerTeil p: return p.Zeile != null ? H(130, 168) : H(106, 128);
                case Eigen g: return g.Element != null ? H(100, VIEL) : g.Key == "spiegel" ? H(110, 140) : H(120, 176);
                default: return H(40, 40);
            }
        }
        void Mal(Bau c, Baustein e, double y, double h)
        {
            switch (e)
            {
                case Liste l: ListeMal(c, l, y, h); break; case Regler r: ReglerMal(c, r, y, h); break; case Raster r: RasterMal(c, r, y, h); break; case Kurve k: KurveMal(c, k, y, h); break; case Ringe r: RingeMal(c, r, y, h); break; case Textfeld t: TextMal(c, t, y, h); break; case Chat t: ChatMal(c, t, y, h); break;
                case Eingabe t: EingabeMal(c, t, y, h); break; case Knoepfe k: KnoepfeMal(c, k, y, h); break; case Monat m: MonatMal(c, m, y, h); break; case Uhren u: UhrenMal(c, u, y, h); break; case PlayerTeil p: PlayerMal(c, p, y, h); break; case Eigen g: EigenMal(c, g, y, h); break;
            }
        }

        void ListeMal(Bau c, Liste b, double y, double h)
        {
            var B = c.B; double w = c.W, W = w - 12; int n = b.Zeilen.Count; var bogen = Kasten(c.K, c.X, y, w, h); Pergament(bogen, 0, 0, w, h, Math.Min(n, 12) * 7 + 3, h > 60); Teil(B, bogen, c.Von, c.Von + .4, 0, 7); if (n == 0) { LeerBild(B, bogen, 6, 0, W, h, c.S.Z, b.Leer, c.Von + .1); return; }
            double innen = h - 6, rh = innen / n; if (rh < 29) rh = 33; bool aufgabe = c.Key == "todo", ohne = b.Zeilen.All(p => (p.Z == "kreis" || p.Z == "haken") && p.Bild == null); double tx = ohne ? 34 : 54, m = rh / 2, ts = rh > 36 ? 1.2 : 1.06; var (feld, rolle) = Rollfeld(c, bogen, "liste", 0, 3, w, innen, rh * n, rh * 2);
            var fh = new Feder[n]; var fw = new Feder[n]; for (int i = 0; i < n; i++) { var q = b.Zeilen[i]; fh[i] = Isl.Feder(0, .24, 1); fw[i] = Isl.Feder(q.Fertig ? 1 : q.W is double v ? R.Klemm(v) : q.An && !aufgabe ? 1 : 0, .4, 1); }
            void Reihe(int i)
            {
                var q = b.Zeilen[i]; var e = Kasten(feld, 6, i * rh, W, rh); var hell = Recht(e, 1, 1, W - 2, rh - 2, 5, "fill", "var(--zw)", "opacity", 0); if (q.An) Oval(e, 17, m, 60, rh * .48, "fill", "url(#sch_zw)", "opacity", .34); string farbe = q.Fehler ? "glut" : q.Fertig || q.W.HasValue && !q.An ? "gold" : "zw"; var tg = Ort(e, 17, m); var tr = Traene(tg, 0, 0, ts, farbe);
                if (!ohne)
                {
                    if (q.Bild != null) Rundbild(Ort(e, 39.5, m), q.Bild, 9.5);
                    else if (q.Z == "farbe" && q.Farbe is Color fa) { var k = Recht(e, 33, m - 6.5, 13, 13, 3.5, "stroke", "url(#goldS)", "stroke-width", 1.2); k.Fuell = Isl.Pinsel(fa.ToString().Length == 9 ? "#" + fa.ToString().Substring(3) : fa.ToString()); }
                    else if (q.Z == "mensch" && !string.IsNullOrEmpty(q.T)) { Rund_(e, 39.5, m, 9, "fill", "url(#mulde)", "stroke", "url(#goldS)", "stroke-width", 1.2); Txt(e, 29.5, m - 7.6, 20, q.T.Substring(0, 1).ToUpper(De), 12, "text", true, "center", 700); }
                    else if (q.Z == "kreis") Rund_(e, 39.5, m, 4.6, "fill", "none", "stroke", "var(--linie)", "stroke-width", 1.3); else ZeichenEl(e, 39.5, m, q.Z, 16, q.Fehler ? "var(--fehler)" : null);
                }
                // Rechts: Schalter, Text, beim Drüberfahren das Kreuz zum Löschen
                double re = W - 8; if (q.Schalter is bool an) { re -= 30; SchalterMal(B, e, re, m, an, q.Umlegen ?? q.Tipp); re -= 8; } Kn r = null; if (!string.IsNullOrEmpty(q.R)) { r = Txt(e, 0, m - 8, 120, q.R, 12.5, q.Fehler ? "fehler" : q.An ? "zw" : "text2", true, "right"); double rb = Math.Min(118, r.Textbreite); r.B = rb + 1; r.Links = re - rb - 1; Kurz(r); re -= rb + 10; }
                Kn kreuz = null; if (q.Loeschen != null) { kreuz = Ort(e, W - 18, m); kreuz.Griff = new Rect(-12, -12, 24, 24); Rund_(kreuz, 0, 0, 8.5, "fill", "var(--sw)", "opacity", .5); Pfad(kreuz, "M-3.2,-3.2 L3.2,3.2 M3.2,-3.2 L-3.2,3.2", "fill", "none", "stroke", "var(--text)", "stroke-width", 1.6, "stroke-linecap", "round"); kreuz.Deck = 0; kreuz.Klick = q.Loeschen; if (r == null && !q.Schalter.HasValue) re -= 22; }
                double tw = Math.Max(20, re - tx); var aussen = Gr(e); var inn = Gr(aussen); bool u = !string.IsNullOrEmpty(q.U); var t = Kurz(Txt(inn, tx, u ? m - 15.5 : m - 8.5, tw, q.T, 13, q.Fertig ? "text2" : "text")); if (u) Kurz(Txt(inn, tx, m + 1, tw, q.U, 11, q.Fehler ? "fehler" : "text2"));
                Kn linie = null, balken = null; double lang = 0, da = 0; if (aufgabe) { lang = Math.Min(tw, t.Textbreite) + 5; linie = Pfad(Ort(e, tx - 2, u ? m - 6.5 : m + .5), "M0,0 H1", "fill", "none", "stroke", "var(--linie)", "stroke-width", 1.1, "opacity", .9); linie.Lage(0, 0, 0, 0, 1); }
                if (q.W.HasValue) { Pfad(e, F($"M{tx},{rh - 1} H{W - 8}"), "fill", "none", "stroke", "var(--prand)", "stroke-width", 1.4, "opacity", .5); balken = Pfad(Ort(e, tx, rh - 1), "M0,0 H1", "fill", "none", "stroke", farbe == "gold" ? "var(--g2)" : "var(--" + farbe + ")", "stroke-width", 1.8); B.Teile.Add(a => { da = R.Sinus(R.Stueck(a, .4, 1)); balken.Lage(0, 0, 0, Math.Max(.01, (W - 8 - tx) * fw[i].V * da), 1); }); }
                else if (i < n - 1) Pfad(e, F($"M10,{rh} H{W - 10}"), "fill", "none", "stroke", "var(--prand)", "stroke-width", .6, "opacity", .5);
                B.Heiss.Add(new Heisser { F = fw[i], Fn = x => { x = R.Klemm(x); tr.Setze(x); if (linie != null) { linie.An = x > .02; linie.Lage(0, 0, 0, Math.Max(.01, lang * x), 1); t.Deck = 1 - .3 * x; } balken?.Lage(0, 0, 0, Math.Max(.01, (W - 8 - tx) * x * da), 1); } });
                B.Heiss.Add(new Heisser { F = fh[i], Fn = x => { hell.Deck = x * .09; inn.Lage(x * 3, 0); tg.Lage(17, m, 0, 1 + .16 * x); if (kreuz != null) { kreuz.Deck = x; if (r != null) r.Deck = 1 - x; } } });
                e.Rein = () => fh[i].Ziel(1); e.Raus = () => fh[i].Ziel(0); var tipp = q.Tipp ?? q.Umlegen; if (tipp != null) e.Klick = () => { if (aufgabe) fw[i].Ziel(fw[i].Z > .5 ? 0 : 1); tipp(); }; e.Rechts = q.Rechts; int k0 = Math.Min(i, 6); Teil(B, aussen, c.Von + .1 + k0 * .06, c.Von + .42 + k0 * .06, -8);
            }
            Sichtbar(B, rolle, innen, Enumerable.Range(0, n).Select(i => i * rh).ToArray(), Enumerable.Repeat(rh, n).ToArray(), Reihe);
        }
        /// <summary>Schalter: goldgefasste Rille, darin eine Lichtkugel.</summary>
        void SchalterMal(Fach B, Kn wo, double x, double m, bool an, Action um)
        {
            var g = Ort(wo, x, m - 8); g.Griff = new Rect(-5, -5, 40, 26); Recht(g, 0, 0, 30, 16, 8, "fill", "var(--sw)", "stroke", "var(--g5)", "stroke-width", 2.4); var voll = Recht(g, 1, 1, 28, 14, 7, "fill", "var(--zw)"); Recht(g, 0, 0, 30, 16, 8, "fill", "none", "stroke", "url(#rand)", "stroke-width", 1.2); var k = Gr(g); Rund_(k, 0, 0, 5.6, "fill", "url(#gold)", "stroke", "var(--g5)", "stroke-width", .8);
            var f = Isl.Feder(an ? 1 : 0, .3, .85); B.Heiss.Add(new Heisser { F = f, Fn = v => { voll.Deck = .62 * R.Klemm(v); k.Lage(8 + 14 * v, 8); } }); if (um != null) g.Klick = () => { f.Ziel(f.Z > .5 ? 0 : 1); um(); };
        }

        void ReglerMal(Bau c, Regler b, double y, double h)
        {
            var B = c.B; double w = c.W; int n = b.Zeilen.Count; if (n == 0) { LeerBild(B, c.K, c.X, y, w, Math.Max(h, 40), c.S.Z, "Hier gibt es nichts zu regeln", c.Von); return; } double rh = h / n; if (rh < 26.5) rh = 29; var (feld, rolle) = Rollfeld(c, c.K, "regler", c.X, y, w, h, rh * n, rh * 2); double x0 = 108, x1 = w - 62, m = rh / 2; var wr = WellenRanke(x0, x1);
            for (int i0 = 0; i0 < n; i0++)
            {
                int i = i0; var q = b.Zeilen[i]; var e = Kasten(feld, 0, i * rh, w, rh); var z = Gr(e); Rund_(z, 13, m, 11, "fill", "url(#mulde)", "stroke", "url(#ring)", "stroke-width", 1.2); ZeichenEl(z, 13, m, q.Z, 13); if (q.Tipp != null) { z.Griff = new Rect(0, m - 13, 27, 26); z.Klick = q.Tipp; } Kurz(Txt(e, 31, m - 8.5, 72, q.T, 13)); var wt = Txt(e, w - 56, m - 8.5, 54, q.Text, 13, "text", true, "right");
                var v = Ort(e, 0, m); PfadG(v, wr.Duenn, "fill", "var(--linie)", "opacity", .42); Rund_(v, x0, 0, 2, "fill", "var(--g3)"); Rund_(v, x1, wr.R.Bei(1).Y, 2, "fill", "var(--g3)"); var voll = Pfad(v, null, "fill", "url(#goldS)"); var bl = Bluete(v); var f = Isl.Feder(R.Klemm(q.W), .3, .9); double hx = 0, an = 0, war = -1;
                void Malen() { double a = R.Klemm(f.V) * R.Sinus(R.Stueck(an, .3, 1)); if (a != war) { war = a; voll.D = wr.R.D(Math.Max(.006, a)); } var (bx, by, _) = wr.R.Bei(a); bl.Setze(bx, by, a * 420, 1.05 + .22 * hx, R.Stueck(f.V, 0, .06)); }
                B.Teile.Add(a => { an = a; Malen(); }); B.Heiss.Add(new Heisser { F = f, Fn = _ => Malen() }); Heiss(B, e, x => { hx = x; Malen(); });
                if (q.Setze != null) { var griff = Kasten(e, x0 - 10, 0, x1 - x0 + 20, rh); griff.Zeiger = true; griff.Runter = griff.Zieht = p => { double u = R.Klemm((p.X - 10) / (x1 - x0)); f.Ziel(u); wt.Text = q.Schreibe?.Invoke(u) ?? (u < .01 && c.Key == "sound" ? "stumm" : Math.Round(u * 100) + " %"); q.Setze(u); }; }
                int k0 = Math.Min(i, 5); Teil(B, e, c.Von + k0 * .07, c.Von + .4 + k0 * .07, -10);
            }
        }

        /// <summary>Kacheln als Fassungen auf einer Ranke. Ist die Reihe sehr flach, steht der Name neben der Fassung, sonst wäre er abgeschnitten.</summary>
        void RasterMal(Bau c, Raster b, double y, double h)
        {
            var B = c.B; double w = c.W; int n = b.Felder.Count, sp = Math.Max(1, b.Spalten); if (n == 0) { LeerBild(B, c.K, c.X, y, w, Math.Max(h, 40), c.S.Z, b.Leer, c.Von); return; } int z = (int)Math.Ceiling(n / (double)sp); double rh = h / z; bool flach = z == 1 && rh < 51; if (!flach && rh < 51) { rh = 58; w -= 10; } double cw = w / sp; double r = flach ? R.Klemm(rh / 2 - 3, 11, 15) : R.Klemm((rh - 24) / 2, 13.5, 21), my = flach ? rh / 2 : (rh - (r * 2 + 19)) / 2 + r + 1; var (feld, rolle) = Rollfeld(c, c.K, "raster", c.X, y, c.W, h, rh * z, rh); var wr = WellenRanke(cw * .5, w - cw * .5, 1.6, .06, 26);
            var fa = b.Felder.Select(q => Isl.Feder(q.An || q.Haupt ? 1 : 0, .3, .9)).ToArray(); var fh = b.Felder.Select(_ => Isl.Feder(0, .24, 1)).ToArray();
            void Reihe(int j)
            {
                if (sp > 1 && !flach) { var p = Pfad(Ort(feld, 0, j * rh + my), null, "fill", "url(#filigran)", "opacity", .6); B.Teile.Add(a => { double g = R.Sinus(R.Stueck(a, .2, .95)); p.D = g >= 1 ? wr.Ganz : wr.R.D(g); }); }
                for (int i0 = j * sp; i0 < Math.Min(n, (j + 1) * sp); i0++)
                {
                    int i = i0; var q = b.Felder[i]; double x = cw * (i % sp + .5), yy = j * rh + my; int luft = q.T.IndexOf(' '); string zahl = flach && luft > 0 && int.TryParse(q.T.Substring(0, luft), out _) ? q.T.Substring(0, luft) : null; var ort = Ort(feld, x, yy); var aussen = Gr(ort); var g = Gr(aussen); var hof = Rund_(g, 0, 0, r * 1.75, "fill", "url(#sch_zw)"); Fassung(g, r, 8, 2.6); if (q.Bild != null) Rundbild(g, q.Bild, r - 2.6); var ring = Rund_(g, 0, 0, r, "fill", "none", "stroke", "var(--zw)", "stroke-width", 1.3); if (zahl != null) Txt(g, -r, -8.6, r * 2, zahl, 13, "text", true, "center", 700); else if (q.Bild == null) Strich(g, KachelZeichen(q) == "Büro" ? "Büro" : q.Z, r * 1.12);
                    var e = Kasten(feld, x - cw / 2 + 3, yy - r - 4, cw - 6, r * 2 + (flach ? 8 : 22)); Kn t; if (!flach) t = Kurz(Txt(e, 0, r * 2 + 6, cw - 6, q.T, 11.5, "text", false, "center")); else { double platz = cw - 2 * r - 14; t = Txt(e, 0, r - 4, platz, zahl == null ? q.T : q.T.Substring(luft + 1), 11.5, "text"); double tb = Math.Min(platz, t.Textbreite + 1), links = (cw - 6 - 2 * r - 6 - tb) / 2; t.B = tb; Kurz(t); t.Links = links + 2 * r + 6; ort.Lage(x - cw / 2 + 3 + links + r, yy); } double hx = 0, av = 0; void Malen() { hof.Deck = R.Klemm(av * .95 + hx * .35); ring.Deck = R.Klemm(av + hx * .4); g.Lage(0, 0, 0, 1 + .1 * hx + .05 * av); }
                    B.Heiss.Add(new Heisser { F = fa[i], Fn = v => { av = v; Malen(); } }); B.Heiss.Add(new Heisser { F = fh[i], Fn = v => { hx = v; Malen(); } }); e.Rein = () => fh[i].Ziel(1); e.Raus = () => fh[i].Ziel(0); e.Klick = q.Tipp; e.Geh = q.Geh; e.Rechts = q.Rechts; double ab = Math.Abs(i % sp - (sp - 1) / 2.0) * .05 + Math.Min(j, 4) * .05; Teil(B, aussen, c.Von + ab, c.Von + .4 + ab); Teil(B, t, c.Von + .1 + ab, c.Von + .45 + ab, 0, 4);
                }
            }
            Sichtbar(B, rolle, h, Enumerable.Range(0, z).Select(j => j * rh).ToArray(), Enumerable.Repeat(rh, z).ToArray(), Reihe);
        }

        void KurveMal(Bau c, Kurve b, double y, double h)
        {
            var B = c.B; double w = c.W; var e = Kasten(c.K, c.X, y, w, h); TafelFeld(e, w, h); Teil(B, e, c.Von, c.Von + .4, 0, 7); double x0 = 16, x1 = w - 18, y0 = 25, y1 = h - 21; Kurz(Txt(e, 15, 7, w - 130, b.Text, 12, "text", true, null, 700)); Txt(e, 15, h - 18, 120, b.Von, 10.5, "text2"); Txt(e, w - 135, h - 18, 120, b.Bis, 10.5, "text2", false, "right");
            var gitter = new Weg(); foreach (var v in new[] { 0, .5, 1 }) gitter.M(x0, R.Misch(y0, y1, v)).H(x1); PfadG(e, gitter, "fill", "none", "stroke", "var(--linie)", "stroke-width", .6, "opacity", .22); var W = b.Werte.Count == 1 ? new List<double> { b.Werte[0], b.Werte[0] } : b.Werte; if (W.Count == 0) { Txt(e, 15, (y0 + y1) / 2 - 8, w - 30, "Noch keine Werte", 12, "text2", false, "center"); return; }
            int n = W.Count - 1; double lo = W.Min(), hi = W.Max(), sp = hi - lo > 1e-6 ? hi - lo : 0; var P = W.Select((v, i) => new Point(R.Misch(x0, x1, i / (double)n), sp == 0 ? (y0 + y1) / 2 : R.Misch(y1 - 3, y0 + 2, (v - lo) / sp))).ToArray();
            Weg Linie_() { var d = new Weg().M(P[0].X, P[0].Y); for (int i = 0; i < n; i++) { var a = P[Math.Max(0, i - 1)]; var p = P[i]; var q = P[i + 1]; var z = P[Math.Min(n, i + 2)]; d.C(p.X + (q.X - a.X) / 6, p.Y + (q.Y - a.Y) / 6, q.X - (z.X - p.X) / 6, q.Y - (z.Y - p.Y) / 6, q.X, q.Y); } return d; }
            var cr = new RectangleGeometry(new Rect(0, 0, 0, h)); var g = Gr(e); g.Schnitt = cr; PfadG(g, Linie_().V(y1).H(x0).Z(), "fill", "url(#wiese)", "opacity", .8); PfadG(g, Linie_(), "fill", "none", "stroke", "var(--zw)", "stroke-width", 2, "stroke-linejoin", "round"); var ende = Ort(e, P[n].X, P[n].Y); Rund_(ende, 0, 0, 10, "fill", "url(#sch_zw)"); Rund_(ende, 0, 0, 3, "fill", "var(--zw)", "stroke", "var(--sw)", "stroke-width", 1);
            B.Teile.Add(a => { double p = R.Sinus(R.Stueck(a, c.Von + .05, 1)); cr.Rect = new Rect(0, 0, x0 + (x1 - x0 + 4) * p, h); ende.Deck = R.Stueck(p, .9, 1); });
            // Wert unter der Maus
            var schau = Gr(e); var sl = Pfad(schau, F($"M0,{y0} V{y1}"), "fill", "none", "stroke", "var(--linie)", "stroke-width", .8, "opacity", .6); var sp_ = Rund_(schau, 0, 0, 3.2, "fill", "var(--text)", "stroke", "var(--sw)", "stroke-width", 1); schau.Deck = 0; var st = Txt(e, w - 115, 6.5, 100, "", 12, "zw", true, "right"); st.Deck = 0; Heiss(B, e, v => { schau.Deck = v; st.Deck = v; }); e.Ueber = p => { int i = (int)Math.Round(R.Klemm((p.X - x0) / (x1 - x0)) * n); schau.Lage(P[i].X, 0); sp_.Lage(0, P[i].Y); st.Text = W[i].ToString("0.#", De) + b.Einheit; };
        }

        void RingeMal(Bau c, Ringe b, double y, double h)
        {
            var B = c.B; int n = b.Teile.Count; if (n == 0) return; int z = (int)Math.Ceiling(n / 4.0), sp = (int)Math.Ceiling(n / (double)z); double w = c.W, cw = w / sp, rh = h / z, s = Math.Min(3.5, (rh - 6) / 18);
            for (int i0 = 0; i0 < n; i0++)
            {
                int i = i0; var q = b.Teile[i]; var e = Kasten(c.K, c.X + i % sp * cw, y + i / sp * rh, cw, rh); double bx = 5.2 * s + 5 + Math.Max(0, cw - 10.4 * s - 72) * .3, tx = bx + 5.2 * s + 9; var setze = Gefaess(e, bx, rh / 2 + .4 * s, s, q.Warnt ? "glut" : "zw"); Kurz(Txt(e, tx, rh / 2 - 17, cw - tx, q.Text, 16.5, "text", true)); Kurz(Txt(e, tx, rh / 2 + 4, cw - tx, q.T, 11.5, "text2")); var f = Isl.Feder(R.Klemm(q.W), .6, 1); double hx = 0; Heiss(B, e, v => hx = v, q.Tipp); double ab = Math.Abs(i % sp - (sp - 1) / 2.0) * .05; Teil(B, e, c.Von + ab, c.Von + .4 + ab, 0, 6);
                B.Leben.Add(t => setze(f.V * R.Sinus(R.Stueck(B.V, c.Von, 1)), t * (1 + .3 * hx) + i * 1.3));
            }
        }

        void TextMal(Bau c, Textfeld b, double y, double h)
        {
            var B = c.B; double w = c.W; var e = Kasten(c.K, c.X, y, w, h); Teil(B, e, c.Von, c.Von + .4, 0, 7); int n = b.Zeilen.Count;
            if (b.Form == "terminal")
            {
                TafelFeld(e, w, h, 9, "var(--sw)"); PfadG(e, Fest(F($"term|{w:0}|{h:0}"), () => { var r = R.Zufall(13); var d = new Weg(); for (int i = 0; i < 38; i++) { double q = Math.Pow(r(), 1.6), x = r() < .5 ? 10 + q * 70 : w - 14 - q * 110, k = new[] { 3, 4, 6 }[(int)Math.Floor(r() * 3)]; d.M(x, 9 + r() * (h - 26)).h(k).v(k).h(-k).Z(); } return d.Geo(); }), "fill", "none", "stroke", "var(--zw)", "stroke-width", .7, "opacity", .2);
                if (b.Eigen != null) { Isl.Haenge(Kasten(e, 14, 9, w - 28, h - 18), b.EigenKey ?? c.Key + ":text", b.Eigen); return; } if (n == 0) return; double lh = Math.Min(25, (h - 22) / n); if (lh < 16) lh = 18; double ganz = lh * n, ob = ganz <= h - 18 ? (h - ganz) / 2 : 9; ZumEnde(c, "term", n); var (feld, _) = Rollfeld(c, e, "term", 0, ob, w - 4, Math.Min(ganz, h - 18), ganz, lh * 3);
                for (int i = 0; i < n; i++) { var q = b.Zeilen[i]; bool f = q.StartsWith(">"), leer = q.EndsWith("_"); if (leer) q = q.Substring(0, q.Length - 1); var t = Txt(feld, 20, i * lh, w - 40, q, 13.5, f ? "zw" : "text", false, null, f ? 600 : 400); t.Attr("font-family", "\"Cascadia Mono\",Consolas,monospace"); t.Attr("line-height", lh); t.H = lh; Kurz(t); if (leer) { var k = Recht(feld, 20 + t.Textbreite, i * lh + lh / 2 - 7, 8, 14, 0, "fill", "var(--zw)"); B.Leben.Add(z => k.Deck = Math.Sin(z * 4.4) > -.2 ? .95 : .1); } int k0 = Math.Min(i, 6); Teil(B, t, c.Von + .1 + k0 * .08, c.Von + .3 + k0 * .08, -6); } return;
            }
            if (b.Form == "laufend")
            {
                TafelFeld(e, w, h); if (b.Eigen != null) { Isl.Haenge(Kasten(e, 14, 9, w - 28, h - 18), b.EigenKey ?? c.Key + ":text", b.Eigen); return; } if (n == 0) { LeerBild(B, e, 0, 0, w, h, "text", "Noch kein Text", c.Von); return; } double lh = (h - 14) / n; bool viel = lh < 24; if (viel) lh = 28; var fe = Kasten(e, 0, 7, w, h - 14); fe.Attr("overflow", "hidden"); var inn = Gr(fe); var hell = new Kn[n]; var dunkel = new Kn[n]; for (int i = 0; i < n; i++) { dunkel[i] = Kurz(Txt(inn, 40, i * lh + (lh - 21) / 2, w - 80, b.Zeilen[i], 17, "text2", true, "center")); hell[i] = Kurz(Txt(inn, 40, i * lh + (lh - 21) / 2, w - 80, b.Zeilen[i], 17, "text", true, "center")); }
                var zeiger = new[] { 1, -1 }.Select(q => Pfad(Ort(e, q > 0 ? 20 : w - 20, 0, q, 1), "M0,-6 C1.6,-2.6 4,-1 9,0 C4,1 1.6,2.6 0,6 Z", "fill", "var(--zw)")).ToArray(); var f = Isl.Feder(R.Klemm(Math.Floor(b.Pos * n + 1e-6), 0, n - 1), .6, 1);
                B.Heiss.Add(new Heisser { F = f, Fn = i => { double off = viel ? R.Klemm((i + .5) * lh - (h - 14) / 2, 0, n * lh - (h - 14)) : 0; inn.Lage(0, -off); for (int j = 0; j < n; j++) { double v = R.Klemm(1 - Math.Abs(j - i)); hell[j].Deck = v; dunkel[j].Deck = .42 * (1 - v); } foreach (var q in zeiger) q.Lage(0, 7 + (i + .5) * lh - off); } }); return;
            }
            Pergament(e, 0, 0, w, h, 12); if (b.Eigen != null) { Isl.Haenge(Kasten(e, 16, 10, w - 32, h - 20), b.EigenKey ?? c.Key + ":text", b.Eigen); return; } if (n == 0) { LeerBild(B, e, 0, 0, w, h, "Notiz", "Noch keine Notiz", c.Von); return; }
            {
                double y0 = 36, lh = R.Klemm((h - 40) / Math.Max(1, n - 1), 24, 46), unten = h - 6 - y0; Kurz(Txt(e, 22, 10, w - 90, b.Zeilen[0], 16.5, "text", true, null, 700)); double ganz = lh * (n - 1); int linien = Math.Max(n - 1, (int)Math.Floor(unten / lh)); var (feld, rolle) = Rollfeld(c, e, "notiz", 0, y0, w - 4, unten, ganz > unten + 6 ? ganz : 0, lh); var d = new Weg(); for (int i = 0; i < linien; i++) d.M(20, (i + 1) * lh - 4).H(w - 20); PfadG(feld, d, "fill", "none", "stroke", "var(--prand)", "stroke-width", .7, "opacity", .6); if (rolle == null) ZeichenEl(e, w - 34, h - 34, "Notiz", 42).Deck = .5;
                Kn letzte = null; for (int i = 1; i < n; i++) { letzte = Txt(feld, 22, i * lh - 4 - 19, w - 100, b.Zeilen[i], 14.5, "text", true); letzte.Attr("font-style", "italic"); Kurz(letzte); int k0 = Math.Min(i - 1, 5); Teil(B, letzte, c.Von + .12 + k0 * .1, c.Von + .42 + k0 * .1, -6); } if (letzte != null) { var k = Recht(feld, 22 + Math.Min(w - 100, letzte.Textbreite) + 3, (n - 1) * lh - 4 - 17, 1.6, 15, 0, "fill", "var(--zw)"); B.Leben.Add(t => k.Deck = Math.Sin(t * 4.4) > -.2 ? 1 : 0); }
            }
        }
        readonly Dictionary<string, int> endeStand = new Dictionary<string, int>();
        /// <summary>Kommt etwas Neues dazu, steht der Ausschnitt wieder unten.</summary>
        void ZumEnde(Bau c, string art, int zahl) { string key = "roll:" + c.B.B.Zustand + ":" + art + c.Nr; if (!c.B.B.Neubau || !endeStand.TryGetValue(key, out var war) || war != zahl) Isl.Merk[key] = 1e9; endeStand[key] = zahl; }

        Kn mess; Kn Mess { get { if (mess == null) { mess = Isl.El(null, null, ""); mess.Attr("font-family", LAUF); mess.Gr = 13; } return mess; } }
        (double B, double H, int N) ChatMass(string t, double w) { double max = w * .74 - 32; Mess.Text = t; double b = t.Contains('\n') ? max + 1 : mess.Textbreite; if (b <= max) return (Math.Max(52, b + 34), 34, 1); int n = Umbruch(mess, t, max); return (w * .74, 17 * n + 16, n); }
        double ChatHoehe(Chat c, double w) { double s = 0; foreach (var q in c.Zeilen) s += ChatMass(q.T, w).H + 8; if (c.Denkt) s += 38; return Math.Max(0, s - (s > 0 ? 8 : 0)) + (s > 0 ? 7 : 0); }
        void ChatMal(Bau c, Chat b, double y, double h)
        {
            var B = c.B; double w = c.W; int n = b.Zeilen.Count, alle = n + (b.Denkt ? 1 : 0); if (alle == 0) { LeerBild(B, c.K, c.X, y, w, h, c.S.Z, b.Leer, c.Von); return; } var ms = b.Zeilen.Select(q => ChatMass(q.T, w)).ToList(); if (b.Denkt) ms.Add((66, 30, 0)); double summe = ms.Sum(q => q.H), frei = 8, ganz = summe + 8 * (alle - 1) + 7; bool rollt = ganz > h + .5; if (!rollt) frei = R.Klemm((h - 7 - summe) / Math.Max(1, alle - 1), 4, 26); double anfang = rollt ? 0 : Math.Max(0, h - 7 - summe - frei * (alle - 1)) * .4;
            ZumEnde(c, "chat", alle * 1000 + (n > 0 ? b.Zeilen[n - 1].T.Length % 1000 : 0)); var (feld, rolle) = Rollfeld(c, c.K, "chat", c.X, y, w, h, rollt ? ganz : 0, 50); double breite = rollt ? w - 10 : w; var oben = new double[alle]; double yy = anfang; for (int i = 0; i < alle; i++) { oben[i] = yy; yy += ms[i].H + frei; }
            void Karte_(int i)
            {
                bool denkt = i >= n; var q = denkt ? new Spruch() : b.Zeilen[i]; var (bw, hh, zl) = ms[i]; var e = Kasten(feld, q.Ich ? breite - bw : 0, oben[i], bw, hh); const double k = 11; var d = q.Ich ? new Weg().M(4, 1).H(bw - k).L(bw - 1, k).V(hh - 4).L(bw - 3, hh - 1).H(4).L(1, hh - 4).V(4).Z() : new Weg().M(k, 1).H(bw - 4).L(bw - 1, 4).V(hh - 4).L(bw - 4, hh - 1).H(3).L(1, hh - 4).V(k).Z();
                PfadG(e, d, "fill", q.Ich ? "url(#mulde)" : "url(#perg)", "stroke", q.Ich ? "var(--zw)" : "var(--prand)", "stroke-width", 1.1, "stroke-opacity", q.Ich ? .7 : 1); PfadG(e, q.Ich ? new Weg().M(bw - k, 1).V(k).H(bw - 1).Z() : new Weg().M(k, 1).V(k).H(1).Z(), "fill", q.Ich ? "var(--zw)" : "var(--prand)", "opacity", .55); int k0 = Math.Min(Math.Max(0, i - Math.Max(0, alle - 4)), 3); Teil(B, e, c.Von + k0 * .1, c.Von + .4 + k0 * .1, 0, 8, .97);
                if (denkt) { var tr = Enumerable.Range(0, 3).Select(j => { var t = Traene(e, 19 + j * 14, hh / 2 + .5, .72); t.Setze(1); return t; }).ToArray(); B.Leben.Add(t => { for (int j = 0; j < 3; j++) { double p = .5 + .5 * Math.Sin(t * 4 - j * .9); tr[j].G.Lage(19 + j * 14, hh / 2 + .5 - 2.4 * p, 0, .66 + .12 * p); tr[j].G.Deck = .45 + .55 * p; } }); return; }
                double sx = q.Ich ? 14 : bw - 14; Rund_(e, sx, hh - 2, 7, "fill", q.Ich ? "url(#tr_zw)" : "url(#herz)", "stroke", "var(--g5)", "stroke-width", 1); ZeichenEl(e, sx, hh - 2, q.Ich ? "mensch" : c.Key == "claude" ? "Stern" : "funke", 8, "var(--knopft)"); var tx = Txt(e, 17, (hh - 17 * zl) / 2, bw - 30, q.T, 13); if (zl > 1) { tx.Attr("white-space", "normal"); tx.H = 17 * zl; tx.B = bw - 31; tx.Zeilen = zl; } tx.Attr("line-height", "17px");
            }
            // „Denkt“ lebt in jedem Bild; darum gleich bauen, nicht erst beim Rollen
            if (b.Denkt) Karte_(n); Sichtbar(B, rolle, h, oben.Take(n).ToArray(), ms.Take(n).Select(q => q.H).ToArray(), Karte_);
        }

        void EingabeMal(Bau c, Eingabe b, double y, double h)
        {
            var B = c.B; double w = c.W, m = h / 2; var e = Kasten(c.K, c.X, y, w, h); TafelFeld(e, w, h, 7, "var(--sw)"); var an = Pfad(e, Plakette(w, h, 7), "fill", "none", "stroke", "var(--zw)", "stroke-width", 1.3, "opacity", 0); ZeichenEl(e, 20, m, "Notiz", 15); var leer = Kurz(Txt(e, 40, m - 8.5, w - 90, b.Text, 13, "text2")); var platz = Txt(e, 38, m - 10, w - 86, null, 13); platz.H = 20; Isl.Eingabefeld(platz, b, leer);
            if (!Isl.FesteForm) { var k = Recht(e, 36, m - 8, 1.6, 16, 0, "fill", "var(--zw)"); B.Leben.Add(t => k.Deck = Math.Sin(t * 4.4) > -.2 ? 1 : 0); } var ki = Gr(Ort(e, w - 18, m)); ki.Griff = new Rect(-15, -15, 30, 30); ki.Klick = () => Isl.Sende?.Invoke(b.Key); Rund_(ki, 0, 0, 10, "fill", "url(#goldknopf)", "stroke", "var(--g5)", "stroke-width", 1); Pfad(ki, "M0,4.4 V-4.4 M-3.6,-.8 L0,-4.4 L3.6,-.8", "fill", "none", "stroke", "var(--knopft)", "stroke-width", 1.8, "stroke-linecap", "round", "stroke-linejoin", "round");
            Heiss(B, e, x => { an.Deck = x * .8; ki.Lage(0, 0, 0, 1 + .12 * x); leer.Deck = .85 + .15 * x; }); Teil(B, e, c.Von, c.Von + .4, 0, 6);
        }

        void KnoepfeMal(Bau c, Knoepfe b, double y, double h)
        {
            var B = c.B; double w = c.W; int n = b.Felder.Count; if (n == 0) return; double lu = n > 4 ? 6 : 12, br = Math.Min(150, (w - (n - 1) * lu) / n), x0 = (w - n * br - (n - 1) * lu) / 2;
            for (int i = 0; i < n; i++)
            {
                var q = b.Felder[i]; var e = Kasten(c.K, c.X + x0 + i * (br + lu), y, br, h); bool voll = q.Haupt, rot = voll && q.Z == "anruf"; string d = Plakette(br, h, 8), f = voll ? "knopft" : "text"; var schein_ = Pfad(e, d, "fill", "none", "stroke", "var(--zw)", "stroke-width", 2.4, "opacity", 0, "filter", "drop-shadow(0 0 3px var(--zw))"); Pfad(e, d, "fill", rot ? "url(#knopf)" : voll ? "url(#goldknopf)" : "url(#mulde)", "stroke", "var(--g5)", "stroke-width", 2.8); Pfad(e, d, "fill", "none", "stroke", q.An && !voll ? "var(--zw)" : "url(#rand)", "stroke-width", 1.4); var hell = Pfad(e, d, "fill", "#fff", "opacity", 0);
                var t = Txt(e, 0, h / 2 - 8.5, br, q.T, 13, f, false, null, 700); double tb = t.Textbreite, frei = br - 38; if (tb > frei) { t.Gr = Math.Max(11, 13 * frei / tb); t.Oben += (13 - t.Gr) * .6; tb = Math.Min(frei + 6, t.Textbreite); } double gx = Math.Max(14, (br - tb - 20) / 2 + 6); if (q.Bild != null) Rundbild(Ort(e, gx, h / 2), q.Bild, 8); else ZeichenEl(e, gx, h / 2, q.Z, 14, voll ? "var(--knopft)" : null); t.Links = gx + 12; t.B = Math.Max(10, br - gx - 16); Kurz(t);
                Heiss(B, e, x => { hell.Deck = x * (voll ? .2 : .08); schein_.Deck = x * .7; }, q.Tipp); e.Geh = q.Geh; e.Rechts = q.Rechts; double ab = Math.Abs(i - (n - 1) / 2.0) * .06; Teil(B, e, c.Von + ab, c.Von + .4 + ab, 0, 6);
            }
        }

        void MonatMal(Bau c, Monat b, double y, double h)
        {
            var B = c.B; double w = c.W; var e = Kasten(c.K, c.X, y, w, h); TafelFeld(e, w, h, 9); Teil(B, e, c.Von, c.Von + .4, 0, 7); var na = Kurz(Txt(e, 24, 6, w - 48, b.Name, 15, "text", true, "center", 700)); double ab = Math.Max(42, na.Textbreite / 2 + 9), en = Math.Min(1, (w / 2 - 22 - ab) / 38); if (en > .35) { var zq = Fest("monat", () => new Ranke(Spirale(0, 0, -.3, 40, .02, .34, 22), 1.4, .7, new[] { new BlattAn(.3, -1, 4.4) }, 1.1).D()); foreach (var q in new[] { 1, -1 }) PfadG(Ort(e, w / 2 + q * ab, 17, q * en, .8 * en), zq, "fill", "url(#filigran)"); }
            foreach (var (fn, x, s) in new[] { (b.Zurueck, 15.0, 1), (b.Weiter, w - 15, -1) }) if (fn != null) { var g = Gr(Ort(e, x, 16)); var p = Pfad(g, "M2.4,-4.6 L-2.4,0 L2.4,4.6", "fill", "none", "stroke", "url(#goldS)", "stroke-width", 1.8, "stroke-linecap", "round", "stroke-linejoin", "round"); if (s < 0) p.Lage(0, 0, 180); g.Griff = new Rect(-11, -12, 24, 24); Heiss(B, g, v => g.Lage(0, 0, 0, 1 + .22 * v), fn); }
            int tage = Math.Max(1, b.Tage), z = (int)Math.Ceiling((b.Erster + tage) / 7.0); double cw = (w - 20) / 7, y0 = 41, rh = (h - y0 - 8) / z; var wt = new[] { "Mo", "Di", "Mi", "Do", "Fr", "Sa", "So" }; for (int i = 0; i < 7; i++) Txt(e, 10 + i * cw, 26, cw, wt[i], 10.5, "text2", false, "center");
            var schau = Rund_(e, 0, 0, 10, "fill", "none", "stroke", "url(#ring)", "stroke-width", 1.3, "opacity", 0); Point Ort_(int t) { int p = t - 1 + b.Erster; return new Point(10 + (p % 7 + .5) * cw, y0 + (p / 7 + .5) * rh); } if (b.Wahl > 0 && b.Wahl <= tage && b.Wahl != b.Tag) { var p = Ort_(b.Wahl); Rund_(e, p.X, p.Y, 10, "fill", "var(--zw)", "fill-opacity", .16, "stroke", "var(--zw)", "stroke-width", 1.4); }
            for (int t0 = 1; t0 <= tage; t0++)
            {
                int t = t0; var p = Ort_(t); bool heute = t == b.Tag; if (heute) { Rund_(e, p.X, p.Y, 16, "fill", "url(#sch_zw)"); Rund_(e, p.X, p.Y, 10, "fill", "var(--zw)", "stroke", b.Wahl == t ? "var(--text)" : "url(#ring)", "stroke-width", 1.4); } var q = Kasten(e, p.X - cw / 2, p.Y - rh / 2, cw, rh); Txt(q, 0, rh / 2 - 7.5, cw, t.ToString(), 12, heute ? "knopft" : t < b.Tag ? "text2" : "text", false, "center", heute ? 700 : 400);
                if (b.Punkte.Contains(t) && !heute) Pfad(Ort(e, p.X + 9.6, p.Y - 3.6, .28), TRAENE, "fill", "var(--zw)"); q.Rein = () => { schau.Lage(p.X, p.Y); schau.Deck = heute ? 0 : .9; }; q.Raus = () => schau.Deck = 0; if (b.Waehle != null) q.Klick = () => b.Waehle(t);
            }
        }

        void UhrenMal(Bau c, Uhren b, double y, double h)
        {
            var B = c.B; int n = b.Orte.Count; if (n == 0) { LeerBild(B, c.K, c.X, y, c.W, h, "welt", "Noch keine Orte", c.Von); return; } int z = (int)Math.Ceiling(n / 4.0), sp = Math.Min(4, n); const double lu = 8; double rh = Math.Max(130, (h - lu * (z - 1)) / z), ganz = rh * z + lu * (z - 1); bool rollt = ganz > h + .5; double w = rollt ? c.W - 9 : c.W, cw = Math.Min(170, (w - lu * (sp - 1)) / sp), x0 = (w - cw * sp - lu * (sp - 1)) / 2; var (feld, _) = Rollfeld(c, c.K, "uhren", c.X, y, c.W, h, ganz, rh + lu);
            for (int i = 0; i < n; i++)
            {
                var q = b.Orte[i]; var e = Kasten(feld, x0 + i % sp * (cw + lu), i / sp * (rh + lu), cw, rh); var tz = (q.Zeit ?? "").Split(':'); double st = tz.Length == 2 && int.TryParse(tz[0], out var a) && int.TryParse(tz[1], out var m) ? a + m / 60.0 : q.Wann.TimeOfDay.TotalHours, di = Math.Round(((st - D.Stunde + 36) % 24 - 12) * 4) / 4, by = rh * .52; string d = TafelFeld(e, cw, rh, 9); var hell = Pfad(e, d, "fill", "var(--zw)", "opacity", 0);
                Oval(e, cw / 2, by - 14, 44, 32, "fill", "url(#sch_" + (q.Tag ? "gold" : "zw") + ")", "opacity", .3); MiniBogen(e, cw / 2, by, 37, 43, 6, st); Txt(e, 0, by - 22, cw, q.Zeit, 20, "text", true, "center"); Kurz(Txt(e, 4, by + 12, cw - 8, q.T, 13, "text", false, "center", 700)); Txt(e, 4, by + 30, cw - 8, Math.Abs(di) < .2 ? "wie hier" : (di > 0 ? "+" : "−") + Math.Abs(di).ToString("0.##", De) + " Std.", 11, "text2", false, "center"); Heiss(B, e, x => hell.Deck = x * .07); double ab = Math.Abs(i % sp - (sp - 1) / 2.0) * .07; Teil(B, e, c.Von + ab, c.Von + .4 + ab, 0, 8);
            }
        }

        void EigenMal(Bau c, Eigen b, double y, double h)
        {
            var B = c.B; double w = c.W; if (b.Element != null)
            {
                // Echtes Element der Island: nur Rahmen, an den Seiten Ranken
                if (!b.Rahmen) { var p = Kasten(c.K, c.X, y, w, h); Isl.Haenge(p, b.Key, b.Element); Teil(B, p, c.Von, c.Von + .4); return; }
                var e = Kasten(c.K, c.X, y, w, h); TafelFeld(e, w, h, 10, "var(--sw)"); Pfad(Ort(e, 5, 5), Plakette(w - 10, h - 10, 7), "fill", "none", "stroke", "var(--linie)", "stroke-width", .6, "opacity", .5); Isl.Haenge(Kasten(e, 9, 9, w - 18, h - 18), b.Key, b.Element); Teil(B, e, c.Von, c.Von + .45); return;
            }
            if (b.Key == "spiegel") { SpiegelMal(c, y, h); return; }
            var k = Kasten(c.K, c.X, y, w, h); TafelFeld(k, w, h, 10); LeerBild(B, k, 0, 0, w, h, b.Key == "buero" ? "Büro" : c.S.Z, b.Key == "buero" ? "Hier sitzt das Büro" : c.S.Titel, c.Von + .1); Teil(B, k, c.Von, c.Von + .42, 0, 8);
        }
        /// <summary>Spiegel: ovaler Goldrahmen mit Umriss einer Person, Ranken füllen die Breite.</summary>
        void SpiegelMal(Bau c, double y, double h)
        {
            var B = c.B; double w = c.W, cx = w / 2, cy = h / 2, ry = h / 2 - 7, rx = ry * 1.28; var e = Kasten(c.K, c.X, y, w, h); var re = new Ranke(Spirale(cx + rx + 5, cy + 6, -.12, 128, .001, .11, 34), 3, 1, WechselBlatt(11, .06, .86, 13, .75), 2); var r2 = new Ranke(Spirale(cx + rx + 3, cy - 8, -.75, 74, .012, .16, 28), 2.4, .8, WechselBlatt(6, .12, .84, 10, .75), 1.7); var ra = new[] { 1, -1 }.SelectMany(q => { var o = q > 0 ? Gr(e) : Ort(e, w, 0, -1, 1); return new[] { re, r2 }.Select(k => (k, Pfad(o, null, "fill", "url(#filigran)"))); }).ToArray(); B.Teile.Add(a => { double g_ = R.Sinus(R.Stueck(a, .3, 1)); foreach (var (k, p) in ra) p.D = k.D(g_); });
            var g = Gr(e); Oval(g, cx, cy, rx + 14, ry + 14, "fill", "url(#sch_zw)", "opacity", .35); Oval(g, cx, cy, rx, ry, "fill", "url(#glas)"); var inn = Gr(g); inn.Schnitt = new EllipseGeometry(new Point(cx, cy), rx, ry); var m = Gr(inn); Oval(m, cx, cy + 4, rx * .7, ry * .9, "fill", "url(#sch_gold)", "opacity", .45);
            PfadG(m, new Weg().M(cx - 37, cy + ry + 4).C(cx - 35, cy + 22, cx - 14, cy + 22, cx - 7, cy + 17).V(cy + 9).C(cx - 19, cy, cx - 18, cy - 27, cx, cy - 28).C(cx + 18, cy - 27, cx + 19, cy, cx + 7, cy + 9).V(cy + 17).C(cx + 14, cy + 22, cx + 35, cy + 22, cx + 37, cy + ry + 4).Z(), "fill", "var(--sw)", "fill-opacity", .82, "stroke", "var(--zw)", "stroke-width", 1.3); var gl = Pfad(inn, F($"M-10,{h} L26,0 H40 L4,{h} Z M12,{h} L48,0 H52 L16,{h} Z"), "fill", "#fff", "opacity", .08);
            Oval(g, cx, cy, rx, ry, "fill", "none", "stroke", "var(--g5)", "stroke-width", 7); Oval(g, cx, cy, rx, ry, "fill", "none", "stroke", "url(#ring)", "stroke-width", 4.6); Oval(g, cx, cy, rx - 4.4, ry - 4.4, "fill", "none", "stroke", "var(--linie)", "stroke-width", .6, "opacity", .6); foreach (var q in new[] { -1, 1 }) { Rund_(g, cx + q * rx, cy, 4.2, "fill", "url(#gold)", "stroke", "var(--g5)", "stroke-width", 1); Rund_(g, cx, cy + q * ry, 3.6, "fill", "url(#gold)", "stroke", "var(--g5)", "stroke-width", 1); } Teil(B, g, c.Von, c.Von + .45);
            B.Leben.Add(t => { gl.Lage(cx - 24 + rx * .8 * Math.Sin(t * .4), 0); m.Lage(1.6 * Math.Sin(t * .7), .8 * Math.Sin(t * 1.1)); });
        }

        void PlayerMal(Bau c, PlayerTeil b, double y, double h)
        {
            var B = c.B; var M_ = b.M; double w = c.W, m = 31; var e = Kasten(c.K, c.X, y, w, h); if (M_ == null) { Pergament(e, 0, 0, w, h, 9); LeerBild(B, e, 0, 0, w, h, "Note", "Es läuft gerade nichts", c.Von); return; } bool extra = b.Mischen != null || b.Wiederholen != null; double mitte = extra ? w - 90 : w - 76, tw = extra ? 200 : 236;
            var pg = Gr(Ort(e, 32, m)); Fassung(pg, 27, 8, 3.4, 2.4); Bluete_ bl = null; if (M_.Bild != null) Rundbild(pg, M_.Bild, 24.4); else { foreach (var r in new[] { 20, 15.5 }) Rund_(pg, 0, 0, r, "fill", "none", "stroke", "var(--linie)", "stroke-width", .5, "opacity", .4); bl = Bluete(pg); bl.Setze(0, 0, 0, 1.75); } Teil(B, pg, c.Von, c.Von + .4);
            Teil(B, Kurz(Txt(e, 72, 4, tw, M_.Titel, 20, "text", true, null, 700)), c.Von, c.Von + .4, -8); Teil(B, Kurz(Txt(e, 72, 29, tw, M_.Wer, 13)), c.Von + .06, c.Von + .46, -8); if (!string.IsNullOrEmpty(M_.Album)) Teil(B, Kurz(Txt(e, 72, 46, tw, M_.Album, 11, "text2")), c.Von + .1, c.Von + .5, -8);
            Kn Knopf_(double x, double r, string d, bool fuellung, Action fn, int i, bool an = false) { var a = Gr(Ort(e, x, m)); var k = Gr(a); if (r > 16) Rund_(k, 0, 0, 26, "fill", "url(#sch_zw)", "opacity", .7); if (r > 10) Fassung(k, r, r > 16 ? 8 : 4, 3); var z = Pfad(k, d, "fill", fuellung ? "var(--text)" : "none", "stroke", an ? "var(--zw)" : r > 10 ? "var(--text)" : "var(--text2)", "stroke-width", fuellung ? 1.7 : r > 10 ? 3.2 : 1.6, "stroke-linecap", "round", "stroke-linejoin", "round"); a.Griff = new Rect(-r - 3, -r - 3, 2 * r + 6, 2 * r + 6); Heiss(B, a, v => k.Lage(0, 0, 0, 1 + .1 * v), fn); Teil(B, a, c.Von + .1 + i * .05, c.Von + .5 + i * .05); return z; }
            const string AN = "M-3.4,-6 V6 M3.4,-6 V6", AUS = "M-3.2,-6.4 L6,0 L-3.2,6.4 Z"; bool spielt = M_.Spielt; Kn pz = null; void Zeichne() { pz.Attr("d", spielt ? AN : AUS); pz.Attr("fill", spielt ? "none" : "var(--text)"); pz.Dick = spielt ? 3.2 : 1.7; }
            Knopf_(mitte - 46, 14, "M4.6,-5 L-2.4,0 L4.6,5 Z M-4.8,-5 V5", true, M_.Zurueck, 0); pz = Knopf_(mitte, 18, AN, false, () => { spielt = !spielt; Zeichne(); M_.Pause?.Invoke(); }, 1); Zeichne(); Knopf_(mitte + 46, 14, "M-4.6,-5 L2.4,0 L-4.6,5 Z M4.8,-5 V5", true, M_.Weiter, 2);
            if (b.Mischen != null) Knopf_(mitte - 74, 9, "M-6,-3.4 H-3 L3,3.4 H6 M-6,3.4 H-3 L3,-3.4 H6 M4.2,-5.4 L6.4,-3.4 L4.2,-1.4 M4.2,1.4 L6.4,3.4 L4.2,5.4", false, b.Mischen, 0, b.MischtAn); if (b.Wiederholen != null) Knopf_(mitte + 74, 9, "M-5.6,.6 V-1 A2.6,2.6 0 0 1 -3,-3.6 H5 M3,-5.8 L5.4,-3.6 L3,-1.4 M5.6,-.6 V1 A2.6,2.6 0 0 1 3,3.6 H-5 M-3,5.8 L-5.4,3.6 L-3,1.4", false, b.Wiederholen, 2, b.WiederholtAn);
            // Liedzeile
            double y0 = 74; if (b.Zeile != null) { y0 = 106; var lg = Gr(e); var l1 = Txt(lg, 20, 63, w - 40, "", 15, "text", true, "center"); l1.Attr("font-style", "italic"); Kurz(l1); Wechseltext(B, l1, "lied", b.Zeile); if (!string.IsNullOrEmpty(b.Danach)) Kurz(Txt(lg, 20, 83, w - 40, b.Danach, 11.5, "text2", false, "center")); Teil(B, lg, c.Von + .1, c.Von + .5, 0, 5); }
            // Melodie als Tonlinie, der gespielte Teil leuchtet
            var W = b.Welle.Count >= 2 ? b.Welle : Enumerable.Range(0, 24).Select(i => 4 + 3 * Math.Sin(i * 1.1) + 3 * Rausch(i, (M_.Titel ?? "").Length + 3)).ToList(); double y1 = h - 8, x0 = 40, x1 = w - 42, lo = Math.Min(2, W.Min()), hi = Math.Max(lo + 1, W.Max()); int n = W.Count - 1; var P_ = W.Select((v, i) => new Point(R.Misch(x0, x1, i / (double)n), R.Misch(y1 - 2, y0 + 1, (v - lo) / (hi - lo)))).ToArray(); var d_ = new Weg().M(P_[0].X, P_[0].Y); for (int i = 0; i < n; i++) { double mx = (P_[i].X + P_[i + 1].X) / 2; d_.C(mx, P_[i].Y, mx, P_[i + 1].Y, P_[i + 1].X, P_[i + 1].Y); }
            var lin = d_.Geo(); var g = Gr(e); var gi = new Weg(); foreach (var v in new[] { 0, .5, 1 }) gi.M(x0, R.Misch(y0, y1, v)).H(x1); PfadG(g, gi, "fill", "none", "stroke", "var(--linie)", "stroke-width", .6, "opacity", .26); PfadG(g, lin, "fill", "none", "stroke", "var(--linie)", "stroke-width", 1.3, "opacity", .5); var cr = new RectangleGeometry(); var vg = Gr(g); vg.Schnitt = cr; PfadG(vg, lin, "fill", "none", "stroke", "var(--zw)", "stroke-width", 2.4, "stroke-linecap", "round"); var pkt = Gr(g); Rund_(pkt, 0, 0, 10, "fill", "url(#sch_zw)"); var pt = Rund_(pkt, 0, 0, 3.4, "fill", "var(--zw)", "stroke", "var(--sw)", "stroke-width", 1); var f = Isl.Feder(R.Klemm(M_.Pos), .3, 1); double an = 0;
            void Malen() { double p = R.Klemm(f.V) * R.Sinus(R.Stueck(an, .35, 1)), x = R.Misch(x0, x1, p); int u = Math.Min(n - 1, (int)Math.Floor(p * n)); double z = p * n - u; cr.Rect = new Rect(0, y0 - 8, Math.Max(0, x), y1 - y0 + 16); pkt.Lage(x, R.Misch(P_[u].Y, P_[u + 1].Y, z * z * (3 - 2 * z))); } B.Teile.Add(a => { an = a; Malen(); }); B.Heiss.Add(new Heisser { F = f, Fn = _ => Malen() });
            Txt(e, 0, (y0 + y1) / 2 - 7, 38, M_.Zeit, 11.5, "zw", true); Txt(e, w - 38, (y0 + y1) / 2 - 7, 38, M_.Laenge, 11.5, "text2", true, "right"); var griff = Kasten(e, 0, y0 - 6, w, y1 - y0 + 12); Heiss(B, griff, x => pt.Lage(0, 0, 0, 1 + .35 * x)); if (M_.Springe != null) { griff.Zeiger = true; double ziel = 0; griff.Runter = griff.Zieht = p => { ziel = R.Klemm((p.X - x0) / (x1 - x0)); f.Ziel(ziel); posM.Ziel(.015 + .97 * ziel); }; griff.Hoch = _ => M_.Springe(ziel); } Teil(B, g, c.Von + .1, c.Von + .5); if (bl != null) B.Leben.Add(t => bl.Dreh(spielt ? t * 14 % 360 : 0));
        }
    }
}
