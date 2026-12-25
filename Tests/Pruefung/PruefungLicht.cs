using System;
using System.Windows;
using System.Windows.Media;

namespace DynamicIsland.Pruefung
{
    static partial class Pruefung
    {
        /// <summary>Licht am Rand: welche Einstellung gilt, wie Kopf und Ende laufen, und die Wegtafel darunter.</summary>
        static void LightTest()
        {
            var s = new Settings();
            Same("Anfangs überall: von hinten nach vorne", "back", Lights.EndOf(Lights.For(s, Lights.Ring)));
            s.Light.End = "once"; s.Lights["ring"] = new LightLook { End = "off" };
            Same("„Überall gleich“ gilt vor einzelnen Stellen", "once", Lights.EndOf(Lights.For(s, "ring")));
            s.LightEach = true;
            Ok("Einzeln: Kreise aus, Island nicht", Lights.EndOf(Lights.For(s, "ring")) == "off" && Lights.EndOf(Lights.For(s, "plain")) == "once");
            Same("Unbekanntes Ende", "back", Lights.EndOf(new LightLook { End = "quatsch" }));
            Same("Unbekannte Art", "", Lights.KindOf(new LightLook { Kind = "quatsch" }));
            s = new Settings { OrbitLook = "line", OrbitEnd = "close", FeatureVersion = 1, Light = null, Lights = null };
            Settings.Fix(s);
            Ok("Alte Einstellung übernommen", s.Light.Kind == "line" && s.Light.End == "close" && s.FeatureVersion == 3 && s.Lights != null);
            s.Light = new LightLook { End = "once" }; Settings.Fix(s);
            Same("Danach bleibt die eigene Wahl", "once", s.Light.End);
            s = new Settings { FeatureVersion = 1 }; Settings.Fix(s);
            Same("Weich auslaufen wird von hinten nach vorne", "back", s.Light.End);

            const double u = 700;
            foreach (var end in new[] { "back", "once", "close" })
                foreach (var speed in new[] { 0.6, 1, 1.7 })
                    foreach (var kind in new[] { "comet", "double" })
                    {
                        double lastHead = -1, lastTail = -1, all = Lights.Length(end, speed);
                        bool fine = true;
                        for (double t = 0; t <= all + 1e-9; t += all / 200)
                        {
                            var (head, tail, a) = Lights.At(t, u, end, true, speed, kind);
                            if (tail > head + 1e-9 || head < lastHead - 1e-6 || tail < lastTail - 1e-6 || a < 0 || a > 1 || head - tail > u + 1e-6) fine = false;
                            lastHead = head; lastTail = tail;
                        }
                        Ok($"Licht {end}/{kind} ×{speed}: Kopf und Ende laufen nur vorwärts", fine);
                        var last = Lights.At(all, u, end, true, speed, kind);
                        Ok($"Licht {end}/{kind} ×{speed}: am Schluss ist nichts mehr da", end == "back" ? last.Head - last.Tail < 0.5 && last.Alpha > 0.99 : last.Alpha < 0.01, last);
                    }
            var mid = Lights.At(2.0, u, "back", true, 1);
            Ok("Kopf steht, das Ende läuft noch nach", Math.Abs(mid.Head - u * 1.25) < 0.5 && mid.Head - mid.Tail > 20, mid);

            var pill = Wegtafel.Pill(272, 40, 20, 1.3);
            Ok("Länge des Rands", Math.Abs(pill.Length - (2 * (272 - 40) + 2 * Math.PI * 18.7)) < 0.6, pill.Length);
            var top = pill.At(0); var right = pill.At(pill.Length / 4);
            Ok("Start oben in der Mitte, dann rechts herum", Math.Abs(top.X - 136) < 0.01 && Math.Abs(top.Y - 1.3) < 0.01 && top.Dx > 0.99 && right.X > 260, right);
            Ok("Eine Runde weiter ist derselbe Punkt", Math.Abs(pill.At(30).X - pill.At(30 + pill.Length).X) < 1e-6);
            double Long(Geometry g) { double n = 0; foreach (var f in Wegtafel.Flat(g).Figures) { var a = f.StartPoint; foreach (var seg in f.Segments) { if (seg is LineSegment l) { n += (l.Point - a).Length; a = l.Point; } else foreach (var q in ((PolyLineSegment)seg).Points) { n += (q - a).Length; a = q; } } } return n; }
            Ok("Stück über den Anfang hinweg", Math.Abs(Long(pill.Part(pill.Length - 20, pill.Length + 30)) - 50) < 0.2, Long(pill.Part(pill.Length - 20, pill.Length + 30)));
            Ok("Nie länger als eine Runde", Long(pill.Part(5, 5 + pill.Length * 3)) <= pill.Length + 0.1);
            var open = new Wegtafel(Geometry.Parse("M0,0 L100,0 L100,50"), false);
            Ok("Offener Weg endet am Rand", Math.Abs(Long(open.Part(120, 400)) - 30) < 0.01 && open.At(999).Y == 50);
        }
    }
}
