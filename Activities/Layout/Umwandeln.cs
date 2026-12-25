using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    // Zelda-Layouts: Dateien umwandeln
    public sealed partial class ConvertActivity
    {
        List<string> lFuer, lZiele = new List<string>(); string lInfo = ""; ImageSource lBild;

        /// <summary>Größe und Vorschaubild einmal je Auswahl im Hintergrund lesen.</summary>
        void Lies()
        {
            if (lFuer == files) return;
            var liste = lFuer = files; lZiele = FileTools.Targets(liste); lInfo = ""; lBild = null;
            Task.Run(() =>
            {
                string info = Info(); BitmapImage bild = null; var erste = liste.FirstOrDefault();
                if (erste != null && FileTools.IsImage(erste))
                    try { bild = new BitmapImage(); bild.BeginInit(); bild.CacheOption = BitmapCacheOption.OnLoad; bild.DecodePixelWidth = 80; bild.UriSource = new Uri(erste); bild.EndInit(); bild.Freeze(); } catch { bild = null; }
                host.Dispatcher.BeginInvoke(new Action(() => { if (lFuer != liste) return; lInfo = info; lBild = bild; host.LayoutNeu(); }));
            });
        }
        public override void LayoutAuf() => Lies();

        static string Name(string pfad) => Path.GetFileName(pfad.TrimEnd('\\'));

        public override Seite Layout()
        {
            Lies();
            var s = new Seite("convert", "Umwandeln", "datei");
            var ablage = new Feld { Z = "ordner", T = "Ablage", Tipp = () => host.ShowShelf() };
            if (files.Count == 0)
            {
                s.Haupt = new Haupt { Text = "0", Unter = "Dateien", Z = "datei" }; ablage.Haupt = true;
                return s.Dazu(new Liste { Leer = "Zieh Dateien auf die Island" }, new Knoepfe(ablage));
            }
            s.Haupt = busyTarget != null ? new Haupt { Wert = progress, Text = Math.Round(progress * 100) + " %", Unter = FileTools.Label(busyTarget), Z = "datei" }
                : results != null ? new Haupt { Wert = 1, Text = "Fertig", Unter = results.Count == 1 ? "1 Datei" : results.Count + " Dateien", Z = "haken" }
                : new Haupt { Text = files.Count.ToString(), Unter = files.Count == 1 ? "Datei" : "Dateien", Z = "datei" };
            var l = new Liste(new Zeile { Z = FileTools.IsImage(files[0]) ? "bild" : "datei", Bild = lBild, T = Name(files[0]) + (files.Count > 1 ? " + " + (files.Count - 1) + " weitere" : ""), U = lInfo, W = busyTarget != null ? progress : null, An = true });
            if (error != null) l.Zeilen.Add(new Zeile { Z = "weg", T = "Ging nicht", U = error.Replace("Ging nicht: ", ""), Fehler = true });
            foreach (var r in results ?? new List<string>()) { var pfad = r; l.Zeilen.Add(new Zeile { Z = "haken", T = Name(r), U = "im Ordner zeigen", Tipp = () => host.ShowInFolder(pfad) }); }
            Raster ziele = null;
            if (results == null) ziele = new Raster(Math.Clamp(lZiele.Count, 1, 5), lZiele.Select(t => new Feld { Z = t == "zip" ? "ordner" : t == "pdf" ? "text" : t == "small" ? "laden" : "bild", T = FileTools.Label(t), An = busyTarget == t, Tipp = () => { Start(t); host.LayoutNeu(); } }).ToArray());
            return s.Dazu(l, ziele, new Knoepfe(new Feld { Z = "teilen", T = "Teilen", Haupt = true, Tipp = () => host.ShareFiles(files) }, ablage));
        }

        public override HinweisDaten Kurz() => new HinweisDaten { Z = "datei", Wer = busyTarget != null ? "Wandelt um" : "Umwandeln", Text = busyTarget != null ? Math.Round(progress * 100) + " %" : "", Wert = busyTarget != null ? progress : null, Farbe = Tint };
    }
}
