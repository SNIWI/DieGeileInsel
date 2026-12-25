using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DynamicIsland
{
    /// <summary>Kostüme aus den Spielen: Auswahl pro Katze auf der Seite „Katzen“, unabhängig vom Layout der Island.</summary>
    public partial class SetupWindow
    {
        readonly HashSet<CatConfig> openCostumes = new HashSet<CatConfig>();
        readonly Dictionary<(CatConfig Cat, string Look), CatView> costumeViews = new Dictionary<(CatConfig, string), CatView>();   // fertig gezeichnete Kacheln: ein Klick baut die Liste neu

        /// <summary>Von „Zelda-Layouts“ hierher: Seite „Katzen“ mit offener Auswahl bei der ersten Katze, die ein Kostüm tragen kann.</summary>
        public void ShowCostumes()
        {
            var cat = s.Cats.FirstOrDefault(c => !c.UsePhoto || CatStyle.LoadPhoto(c.PhotoPath) == null);
            if (cat != null) openCostumes.Add(cat);
            ShowPage("cats");
            Dispatcher.BeginInvoke(new Action(() => catList?.BringIntoView()), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        FrameworkElement CostumeButton(CatConfig cfg, bool open) => SmallButton(open ? "Kostüme schließen" : "Kostüm …", () =>
        {
            if (!openCostumes.Remove(cfg)) openCostumes.Add(cfg);
            else foreach (var k in costumeViews.Keys.Where(k => k.Cat == cfg).ToList()) costumeViews.Remove(k);
            Later(BuildCatRows);
        });

        FrameworkElement CostumePicker(CatConfig cfg)
        {
            var p = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            var from = GameStyles.StyleOfCostume(cfg.Costume);

            void Group(string title, IEnumerable<GameStyle> styles, bool none)
            {
                p.Children.Add(SmallLabel(title));
                var tiles = new WrapPanel();
                if (none) tiles.Children.Add(CostumeTile(cfg, "", "Keins", "Ohne Kostüm", from == null));
                foreach (var g in styles)
                    foreach (var (key, name) in g.Costumes)
                        tiles.Children.Add(CostumeTile(cfg, key, name, name + " · " + g.Title, cfg.Costume == key));
                p.Children.Add(tiles);
            }
            Group("Kostüme aus The Legend of Zelda", GameStyles.Wardrobe.Where(g => g.Zelda), true);
            Group("Kostüme aus weiteren Spielen", GameStyles.Wardrobe.Where(g => !g.Zelda), false);

            if (from != null)
            {
                p.Children.Add(SmallLabel("Farben vom Kostüm"));
                p.Children.Add(Chips(new[] { "Normal", "Dark Mode" }, cfg.CostumeDark ? 1 : 0, i => { cfg.CostumeDark = i == 1; Changed(true); }));
            }
            var note = Ui.Text((from == null ? "" : GameStyles.CostumeName(cfg.Costume) + " aus " + from.Title + ". ") +
                               "Das Kostüm bleibt, bis du es änderst, auch ohne Zelda-Layout und an Feiertagen. Das Zubehör ist so lange versteckt.", 12, Secondary, false);
            note.TextWrapping = TextWrapping.Wrap;
            note.Margin = new Thickness(0, 6, 0, 0);
            p.Children.Add(note);
            return p;
        }

        /// <summary>Die eigene Katze in diesem Kostüm; gleiches Aussehen wird wiederverwendet.</summary>
        CatView CostumeView(CatConfig cfg, string key)
        {
            var look = (cfg, string.Join("|", cfg.Breed, cfg.FurColor, cfg.EyeColor, cfg.Pattern, cfg.Fluffy, key, key != "" && cfg.CostumeDark));
            if (costumeViews.TryGetValue(look, out var view)) { if (view.Parent is Border old) old.Child = null; return view; }
            var demo = new CatConfig
            {
                Breed = cfg.Breed, FurColor = cfg.FurColor, EyeColor = cfg.EyeColor, Pattern = cfg.Pattern, Fluffy = cfg.Fluffy,
                Costume = key, CostumeDark = cfg.CostumeDark
            };
            return costumeViews[look] = new CatView(demo, 38) { IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        }

        /// <summary>Kachel mit der eigenen Katze im Kostüm.</summary>
        FrameworkElement CostumeTile(CatConfig cfg, string key, string label, string tip, bool on)
        {
            var box = new Border
            {
                Width = 58, Height = 54, CornerRadius = new CornerRadius(12), Background = FieldBrush,
                BorderThickness = new Thickness(2), BorderBrush = on ? BlueBrush : Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Center,
                Child = CostumeView(cfg, key)
            };
            var name = Ui.Text(label, 10.5, on ? Ui.White : Secondary, on);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.Margin = new Thickness(0, 4, 0, 0);
            var tile = new StackPanel { Width = 84, Margin = new Thickness(0, 0, 0, 6), Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = tip, Children = { box, name } };
            System.Windows.Automation.AutomationProperties.SetName(tile, tip);
            tile.MouseEnter += (o, e) => box.Opacity = 0.8;
            tile.MouseLeave += (o, e) => box.Opacity = 1;
            tile.MouseLeftButtonUp += (o, e) => { cfg.Costume = key; Changed(true); };
            return tile;
        }
    }
}
