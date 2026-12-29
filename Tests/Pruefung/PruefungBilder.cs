using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Zelda;

namespace DynamicIsland.Pruefung
{
    static partial class Pruefung
    {
        /// <summary>„Pruefung bilder ORDNER“: die Serie „Zelda Pro“ neben der klassischen als Bilder, mit erfundenen Daten und ohne laufende Island.</summary>
        static int Pictures(string folder)
        {
            Directory.CreateDirectory(folder);
            var bad = OnUi(() =>
            {
                string only = Environment.GetEnvironmentVariable("INSEL_NUR"); foreach (var g in GameStyles.All.Where(g => g.Pro && (string.IsNullOrEmpty(only) || g.Key == only)))
                {
                    var worlds = GameWorlds.Of(g.Key);
                    void Sheet(string name, string[] states, GameWorld world, bool dark, double zoom)
                    {
                        const double gap = 18; var all = new DrawingVisual(); double y = gap, wide = 0;
                        using (var dc = all.RenderOpen())
                        {
                            foreach (var z in states)
                            {
                                double x = gap, high = 0;
                                foreach (var pro in new[] { false, true })
                                {
                                    var d = Daten.Beispiel();
                                    if (z == "laden") d.Laden = new HinweisDaten { Wer = "Timer", Text = "4:12", Z = "uhr", Wert = .62 };
                                    d.Mehr = new MehrDaten { Zeile = new MehrZeile { A = "15:00", B = "Team-Runde" } };
                                    if (z is "fokus" or "laden+") { d.Fokus = true; d.Wartend = 3; if (z == "laden+") d.Laden = new HinweisDaten { Wer = "Arbeiten", Text = "24:10", Z = "mond", Wert = .4 }; }
                                    if (z == "leer") d.Heute.Clear();
                                    var isl = new Insel(IslandWindowGame(g.Key), d, new Wahl { Welt = world.Key, Pro = pro }, dark);
                                    isl.Gehe(z is "fokus" or "leer" ? "ruhe" : z == "laden+" ? "laden" : z, true, z is "s:morgen" or "s:verlauf" ? LevelDemo.Page(z == "s:morgen") : z.StartsWith("s:") ? Beispiele.Seite(z.Substring(2)) : null);
                                    for (int i = 0; i < 60; i++) { isl.Schritt(.05); isl.Bild(); }
                                    Kn.Fertig();
                                    double w = isl.W.V, h = isl.H.V; var rt = new RenderTargetBitmap((int)Math.Ceiling((w + 40) * zoom), (int)Math.Ceiling((h + 40) * zoom), 96 * zoom, 96 * zoom, PixelFormats.Pbgra32);
                                    var hold = new ContainerVisual { Offset = new Vector(20, 20) }; hold.Children.Add(isl.Wurzel); rt.Render(hold);
                                    dc.DrawImage(rt, new Rect(x, y, w + 40, h + 40)); x += (z.StartsWith("s:") || z is "start" or "wetter" ? 546 : 360) + 40 + gap; high = Math.Max(high, h + 40);
                                }
                                wide = Math.Max(wide, x); y += high;
                            }
                        }
                        var back = new DrawingVisual(); using (var dc = back.RenderOpen()) { dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x7d, 0x86, 0x92)), null, new Rect(0, 0, wide, y + gap)); }
                        var page = new RenderTargetBitmap((int)(wide * zoom), (int)((y + gap) * zoom), 96 * zoom, 96 * zoom, PixelFormats.Pbgra32); page.Render(back); page.Render(all);
                        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(page)); using var f = File.Create(Path.Combine(folder, name + ".png")); png.Save(f);
                    }
                    Sheet(g.Key + "-klein", new[] { "ruhe", "leer", "fokus", "maus", "hinweis", "warten", "musik", "laden", "laden+" }, worlds[0], false, 2);
                    Sheet(g.Key + "-klein-dunkel", new[] { "ruhe", "maus", "hinweis", "warten", "musik", "laden" }, worlds[0], true, 2);
                    Sheet(g.Key + "-gross", new[] { "start", "wetter", "s:calendar" }, worlds[0], false, 1.3);
                    Sheet(g.Key + "-seiten", new[] { "s:player", "s:timer", "s:todo" }, worlds[1 % worlds.Length], false, 1.3);
                    if (g.Key == "himmel") Sheet("himmel-ebenen", new[] { "s:verlauf", "start", "s:morgen" }, worlds[0], false, 1.3);
                    foreach (var w in worlds) Sheet(g.Key + "-welt-" + w.Key, new[] { "ruhe", "start" }, w, false, 1);
                }
            });
            Console.WriteLine(bad == null ? "Bilder liegen in " + folder : bad.ToString());
            return bad == null ? 0 : 1;
        }
        static Spiel IslandWindowGame(string key) => key switch { "wild" => new Botw(), "himmel" => new Totk(), _ => new Tp() };
    }
}
