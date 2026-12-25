using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>
    /// Ablage als Raster, ab sieben Einträgen als Liste (die rollt). Während etwas hineingezogen wird, liefert Layout() null:
    /// dann zeigt die Island die gewohnten Ablageflächen, denn nur dort lässt sich loslassen.
    /// </summary>
    public sealed partial class ShelfActivity
    {
        List<ShelfItem> eintraege; bool hoertZu;   // Shelf.Items schaut nach, ob es die Dateien noch gibt: nur beim Öffnen und bei Änderungen lesen

        void LayoutLesen() { eintraege = Shelf.Items.ToList(); host.LayoutNeu(); }
        void AblageNeu() => host.Dispatcher.BeginInvoke(new Action(LayoutLesen));
        public override void LayoutAuf() { if (!hoertZu) { hoertZu = true; Shelf.Changed += AblageNeu; } LayoutLesen(); }
        public override void OnRemoved() { if (hoertZu) { hoertZu = false; Shelf.Changed -= AblageNeu; } }

        void Entferne(ShelfItem it) { Shelf.Remove(it); host.Rebuild(this); LayoutLesen(); }

        public override Seite Layout()
        {
            if (dropMode) return null;
            if (eintraege == null) LayoutAuf();
            var items = eintraege; int n = items.Count; var dateien = items.Where(i => i.IsFile).Select(i => i.Path).ToList();
            var s = new Seite("shelf", "Ablage", "ordner") { Haupt = new Haupt { Z = "ordner", Text = n.ToString(), Unter = n == 1 ? "Eintrag" : "Einträge" }, Alles = n > 0 ? () => host.LayoutKlassisch() : null };
            string Z(ShelfItem i) => i.Kind == "text" ? "text" : LayoutHilfe.DateiZeichen(i.Path);
            System.Windows.Media.ImageSource B(ShelfItem i) => i.IsPicture ? LayoutHilfe.Vorschau(i.Path, host) : i.IsFile ? LayoutHilfe.Symbol(i.Path, host) : null;
            if (n == 0) s.Dazu(new Liste { Leer = "Zieh Dateien, Bilder oder Text hierher und später wieder heraus" });
            else if (n <= 6) s.Dazu(new Raster(3, items.Select(i => new Feld { Z = Z(i), T = LayoutHilfe.Kurz(i.Name, 40), Bild = B(i), Tipp = () => Open(i), Rechts = () => Entferne(i) }).ToArray()));
            else s.Dazu(new Liste(items.Select(i => new Zeile { Z = Z(i), T = LayoutHilfe.Kurz(i.Name, 60), U = i.Kind == "text" ? "Text" : i.IsPicture ? "Bild" : "Datei", R = LayoutHilfe.Wann(i.Added), Bild = B(i), Tipp = () => Open(i), Rechts = () => Entferne(i), Loeschen = () => Entferne(i) }).ToArray()));
            var k = new Knoepfe();
            if (dateien.Count > 0) k.Felder.Add(new Feld { Z = "teilen", T = "Teilen", Tipp = () => host.ShareFiles(dateien) });
            k.Felder.Add(new Feld { Z = "kopieren", T = "Einfügen", Tipp = AusZwischenablage }); k.Felder.Add(new Feld { Z = "ordner", T = "Ordner", Tipp = OeffneOrdner });
            if (n > 0) k.Felder.Add(new Feld { Z = "weg", T = "Leeren", Tipp = Leere });
            k.Felder[0].Haupt = true;
            return s.Dazu(k);
        }
        public override HinweisDaten Kurz() { int n = eintraege?.Count ?? 0; return new HinweisDaten { Z = "ordner", Wer = "Ablage", Text = n > 0 ? n.ToString() : "" }; }
    }

    /// <summary>Eigene Widget-Seite: die echten Widgets, passend verkleinert.</summary>
    public sealed partial class WidgetPageActivity
    {
        readonly List<Widget> imLayout = new List<Widget>(); FrameworkElement kacheln; string kachelnZu;

        /// <summary>Die Kacheln einmal bauen und behalten, bis sich die Auswahl ändert.</summary>
        FrameworkElement Bau(List<string> keys)
        {
            string k = string.Join("|", keys); if (kacheln != null && k == kachelnZu) return kacheln;
            kachelnZu = k; imLayout.Clear(); return kacheln = new Viewbox { Stretch = System.Windows.Media.Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, Child = Kacheln(keys, imLayout) };
        }

        public override void LayoutAuf() => Bau(Cfg?.Widgets ?? new List<string>());

        public override Seite Layout()
        {
            var cfg = Cfg; var keys = cfg?.Widgets ?? new List<string>(); int n = Math.Min(keys.Count(k => Widgets.Get(k) != null), Widgets.MaxPerPage);
            var s = new Seite("widgets", cfg?.Name ?? "Widgets", "apps") { Haupt = new Haupt { Z = "apps", Text = ClockFormat.Time(host.Settings, DateTime.Now), Unter = n == 1 ? "1 Widget" : n + " Widgets" } };
            void Bearbeiten() => host.OpenSetup("pages");
            if (n == 0) return s.Dazu(new Liste { Leer = "Noch keine Widgets auf dieser Seite" }, new Knoepfe(new Feld { Z = "plus", T = "Hinzufügen", Haupt = true, Tipp = Bearbeiten }));
            return s.Dazu(new Eigen { Key = "widgets-" + PageId, Element = Bau(keys), Rahmen = false }, new Knoepfe(new Feld { Z = "stift", T = "Bearbeiten", Haupt = true, Tipp = Bearbeiten }));
        }
        public override HinweisDaten Kurz() => new HinweisDaten { Z = "apps", Wer = Cfg?.Name ?? "Widgets" };
    }
}
