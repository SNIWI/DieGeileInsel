using System;
using System.Collections.Generic;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
namespace DynamicIsland
{
    /// <summary>
    /// Farbschemata für Licht-Effekte und Warte-Animationen: fertige (Gemini, Regenbogen …), Akzentfarbe und eigene.
    /// Schlüssel: gemini, rainbow, sunset, ocean, forest, accent oder c:Name (eigenes Schema); leer = einfarbig.
    /// </summary>
    public static class Schemes
    {
        static Color H(string hex) => (Color)ColorConverter.ConvertFromString(hex);

        public static readonly (string Key, string Name, Color[] Colors)[] BuiltIn =
        {
            ("gemini",  "Gemini",          new[] { H("#4F9CFF"), H("#C07BFF") }),
            ("rainbow", "Regenbogen",      new[] { H("#FF453A"), H("#FF9F0A"), H("#FFD60A"), H("#30D158"), H("#64D2FF"), H("#5E5CE6"), H("#BF5AF2") }),
            ("sunset",  "Sonnenuntergang", new[] { H("#FF9F0A"), H("#FF375F"), H("#BF5AF2") }),
            ("ocean",   "Ozean",           new[] { H("#30D5C8"), H("#0A84FF"), H("#5E5CE6") }),
            ("forest",  "Wald",            new[] { H("#A8E063"), H("#30D158"), H("#00C7BE") }),
            ("aurora",   "Polarlicht",  new[] { H("#00FFA3"), H("#00C2FF"), H("#7B61FF") }),
            ("neon",     "Neon",        new[] { H("#FF2D95"), H("#7A5CFF"), H("#00E5FF") }),
            ("fire",     "Feuer",       new[] { H("#FFD60A"), H("#FF9F0A"), H("#FF453A") }),
            ("ice",      "Eis",         new[] { H("#E0F7FF"), H("#64D2FF"), H("#0A84FF") }),
            ("pastel",   "Pastell",     new[] { H("#FFB3C7"), H("#C9B6FF"), H("#A6E3FF"), H("#B8F2C8") }),
            ("galaxy",   "Galaxie",     new[] { H("#5B3CC4"), H("#9B59F5"), H("#FF6AC1") }),
            ("sakura",   "Kirschblüte", new[] { H("#FFD1E3"), H("#FF8FB8"), H("#E85D9F") }),
            ("gold",     "Gold",        new[] { H("#FFE29A"), H("#FFC23D"), H("#D4920F") }),
            ("mint",     "Minze",       new[] { H("#B6F5D8"), H("#4BE3AC"), H("#00B894") }),
            ("lava",     "Lava",        new[] { H("#FF6B00"), H("#FF2E2E"), H("#B3001B") }),
            ("autumn",   "Herbst",      new[] { H("#FFB347"), H("#E8743B"), H("#A0522D") }),
            ("midnight", "Mitternacht", new[] { H("#4361EE"), H("#3A0CA3"), H("#7209B7") }),
            ("candy",    "Bonbon",      new[] { H("#FF7EB3"), H("#FFD86F"), H("#7AF0FF") }),
            ("synth",    "Synthwave",   new[] { H("#F72585"), H("#FF9E00"), H("#4CC9F0") }),
        };

        /// <summary>Alle wählbaren Schemata (fertige, Akzentfarbe, eigene) – ohne „einfarbig“.</summary>
        public static List<(string Key, string Name)> All(Settings s)
        {
            var list = BuiltIn.Select(b => (b.Key, b.Name)).ToList();
            list.Add(("accent", "Akzentfarbe"));
            foreach (var c in s?.CustomSchemes ?? new List<ColorScheme>())
                if (Parse(c.Colors).Length >= 2) list.Add(("c:" + c.Name, c.Name));
            return list;
        }

        /// <summary>Farben eines Schemas; null = einfarbig (leer, unbekannt oder gelöscht).</summary>
        public static Color[] Colors(Settings s, string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (key == "accent") return new[] { Ui.Accent, CatStyle.Mix(Ui.Accent, Avalonia.Media.Colors.White, 0.45) };
            if (key.StartsWith("c:"))
            {
                var c = s?.CustomSchemes?.FirstOrDefault(x => x.Name == key.Substring(2));
                var cols = c == null ? Array.Empty<Color>() : Parse(c.Colors);
                return cols.Length >= 2 ? cols : null;
            }
            foreach (var b in BuiltIn) if (b.Key == key) return b.Colors;
            return null;
        }

        public static string Name(Settings s, string key)
        {
            if (string.IsNullOrEmpty(key) || Colors(s, key) == null) return "Einfarbig";
            return All(s).FirstOrDefault(x => x.Key == key).Name ?? "Einfarbig";
        }

        public static Color[] Parse(IEnumerable<string> hex)
        {
            var list = new List<Color>();
            foreach (var h in hex ?? Enumerable.Empty<string>())
                try { list.Add(H(h.StartsWith("#") ? h : "#" + h)); } catch { }
            return list.ToArray();
        }

        public static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        /// <summary>Waagrechter Farbverlauf über alle Farben; white = Anteil Weiß (heller), alpha = Deckkraft.</summary>
        public static LinearGradientBrush Gradient(Color[] cols, double white = 0, byte alpha = 255, double angle = 0)
        {
            var stops = new GradientStopCollection();
            for (int i = 0; i < cols.Length; i++)
            {
                var c = white > 0 ? CatStyle.Mix(cols[i], Avalonia.Media.Colors.White, white) : cols[i];
                stops.Add(new GradientStop(Color.FromArgb(alpha, c.R, c.G, c.B), cols.Length == 1 ? 0 : (double)i / (cols.Length - 1)));
            }
            var b = global::DynamicIsland.Gradient.Linear(stops, angle);
            return b;
        }

        /// <summary>Kreisförmig geschlossener Verlauf (erste Farbe am Ende wiederholt) – für drehende Ränder.</summary>
        public static LinearGradientBrush Loop(Color[] cols, double white = 0)
        {
            var c = cols.Concat(new[] { cols[0] }).ToArray();
            var b = Gradient(c, white);   // nicht eingefroren: die Drehung wird animiert
            return b;
        }

        /// <summary>Eine Farbe für den Schatten (WPF kann nur einfarbig leuchten): die mittlere Farbe.</summary>
        public static Color Mid(Color[] cols) => cols[cols.Length / 2];

        // ================================================================
        //  Warte-Animationen
        // ================================================================
        public static readonly (string Key, string Name, string[] Styles, string Style, string Scheme)[] Waits =
        {
            ("ai",     "KI antwortet",               new[] { "bar", "rim", "aurora", "dots", "text" }, "bar",    "gemini"),
            ("claude", "Claude arbeitet",            new[] { "circle", "rim" },                         "circle", ""),
            ("work",   "Umwandeln / Download läuft", new[] { "bar", "rim" },                            "bar",    ""),
        };

        public static string StyleName(string st) => st switch
        {
            "rim" => "Leuchtrand", "aurora" => "Polarlicht", "dots" => "Hüpfende Punkte", "text" => "Farbiger Text", "circle" => "Kreis", _ => "Balken"
        };

        public static string WaitStyle(Settings s, string key)
        {
            var w = Waits.FirstOrDefault(x => x.Key == key);
            if (w.Key == null) return "bar";
            return s?.WaitStyles != null && s.WaitStyles.TryGetValue(key, out var st) && w.Styles.Contains(st) ? st : w.Style;
        }

        /// <summary>Farben einer Wartezeit; null = einfarbig (jede Stelle nimmt dann ihre bisherige Farbe).</summary>
        public static Color[] WaitColors(Settings s, string key)
        {
            var w = Waits.FirstOrDefault(x => x.Key == key);
            string k = s?.WaitSchemes != null && s.WaitSchemes.TryGetValue(key, out var v) ? v : w.Scheme;
            return Colors(s, k);
        }

        public static string WaitSchemeKey(Settings s, string key)
        {
            var w = Waits.FirstOrDefault(x => x.Key == key);
            return s?.WaitSchemes != null && s.WaitSchemes.TryGetValue(key, out var v) ? v : w.Scheme;
        }

        /// <summary>Ruhe statt Bewegung (Windows „Animationen anzeigen“ aus).</summary>
        static bool Still => Ui.ReduceMotion;

        /// <summary>Lauf-Balken: ein farbiger Lichtstreifen zieht immer wieder über eine graue Spur.</summary>
        public static Control SweepBar(Color[] cols, double height = 4)
        {
            var track = new Grid { Height = height, ClipToBounds = true };
            track.Children.Add(new Border { CornerRadius = new CornerRadius(height / 2), Background = Ui.Br(Avalonia.Media.Colors.White, 26) });
            var stops = new GradientStopCollection { new GradientStop(Color.FromArgb(0, cols[0].R, cols[0].G, cols[0].B), 0) };
            for (int i = 0; i < cols.Length; i++) stops.Add(new GradientStop(cols[i], 0.3 + 0.45 * (cols.Length == 1 ? 0.5 : (double)i / (cols.Length - 1))));
            var last = cols[cols.Length - 1];
            stops.Add(new GradientStop(Color.FromArgb(0, last.R, last.G, last.B), 1));
            double gw = cols.Length > 3 ? 150 : 110;
            var glow = new Border
            {
                Width = gw, CornerRadius = new CornerRadius(height / 2), HorizontalAlignment = HorizontalAlignment.Left,
                Background = global::DynamicIsland.Gradient.Linear(stops, 0), RenderTransform = new TranslateTransform(-gw, 0)
            };
            track.Children.Add(glow);
            glow.Loaded += (s, e) =>
            {
                if (Still) { glow.RenderTransform = new TranslateTransform(track.Bounds.Width / 2 - gw / 2, 0); return; }
                var anim = new DoubleAnimation(-gw, track.Bounds.Width, TimeSpan.FromSeconds(1.3)) { RepeatBehavior = RepeatBehavior.Forever }.Ambient();
                ((TranslateTransform)glow.RenderTransform).BeginAnimation(TranslateTransform.XProperty, anim);
            };
            return track;
        }

        /// <summary>Fünf Punkte in den Farben des Schemas, die nacheinander hüpfen.</summary>
        public static Control Dots(Color[] cols, double size = 10)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Height = size + 10 };
            for (int i = 0; i < 5; i++)
            {
                var c = cols[(int)Math.Round(i * (cols.Length - 1) / 4.0)];
                var tr = new TranslateTransform(0, 0);
                var dot = new Ellipse { Width = size, Height = size, Fill = Ui.Br(c), Margin = new Thickness(5, 0, 5, 0), VerticalAlignment = VerticalAlignment.Bottom, RenderTransform = tr, Opacity = 0.6 };
                sp.Children.Add(dot);
                if (Still) continue;
                var begin = TimeSpan.FromMilliseconds(i * 120);
                var hop = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(1000), RepeatBehavior = RepeatBehavior.Forever, BeginTime = begin }.Ambient();
                hop.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(0)));
                hop.KeyFrames.Add(new EasingDoubleKeyFrame(-8, KeyTime.FromPercent(0.5), new SineEase { EasingMode = EasingMode.EaseOut }));
                hop.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(1), new SineEase { EasingMode = EasingMode.EaseIn }));
                tr.BeginAnimation(TranslateTransform.YProperty, hop);
                var op = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(1000), RepeatBehavior = RepeatBehavior.Forever, BeginTime = begin }.Ambient();
                op.KeyFrames.Add(new LinearDoubleKeyFrame(0.55, KeyTime.FromPercent(0)));
                op.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(0.5)));
                op.KeyFrames.Add(new LinearDoubleKeyFrame(0.55, KeyTime.FromPercent(1)));
                dot.BeginAnimation(Control.OpacityProperty, op);
            }
            return sp;
        }

        /// <summary>Text im Farbverlauf, der langsam durchläuft.</summary>
        public static Control ShimmerText(string text, Color[] cols, double size = 20)
        {
            var b = Loop(cols);
            b.SpreadMethod = GradientSpreadMethod.Repeat;
            var tr = new TranslateTransform(0, 0);
            b.Transform = tr;
            var t = new TextBlock { Text = text, FontSize = size, FontWeight = FontWeight.SemiBold, Foreground = b, FontFamily = Ui.TextFont };
            // Avalonia verschiebt Pinsel in Pixeln: eine Textbreite pro Runde (WPF: 0..1 relativ)
            if (!Still) t.Loaded += (s, e) => tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, Math.Max(1, t.Bounds.Width), TimeSpan.FromSeconds(2.5)) { RepeatBehavior = RepeatBehavior.Forever }.Ambient());
            return t;
        }

        /// <summary>Polarlicht: weiche Farbwolken, die langsam hinter dem Inhalt ziehen (im Akkubetrieb still).</summary>
        public static Control Aurora(Color[] cols, double w, double h)
        {
            // weich zum Rand hin ausblenden (keine harten Kanten)
            var mask = global::DynamicIsland.Gradient.Radial(Avalonia.Media.Colors.White, Avalonia.Media.Colors.Transparent);
            mask.GradientStops[0].Offset = 0.35;
            var canvas = new Canvas { Width = w, Height = h, IsHitTestVisible = false, Opacity = 0.6, OpacityMask = mask };
            var picks = new[] { cols[0], cols[cols.Length - 1], cols[cols.Length / 2] };
            for (int i = 0; i < (cols.Length > 2 ? 3 : 2); i++)
            {
                double d = Math.Max(w, h) * 0.7;
                var blob = new Ellipse
                {
                    Width = d, Height = d * 0.7,
                    Fill = global::DynamicIsland.Gradient.Radial(Color.FromArgb(200, picks[i].R, picks[i].G, picks[i].B), Color.FromArgb(0, picks[i].R, picks[i].G, picks[i].B))
                };
                var tr = new TranslateTransform(i == 0 ? -d * 0.2 : i == 1 ? w - d * 0.8 : w / 2 - d / 2, i == 2 ? h * 0.4 : h * 0.05);
                blob.RenderTransform = tr;
                canvas.Children.Add(blob);
                if (Still || Ui.SaveEnergy) continue;
                double dx = (i == 1 ? -1 : 1) * w * 0.22;
                tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(tr.X, tr.X + dx, TimeSpan.FromSeconds(3 + i)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() }.Ambient());
                tr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(tr.Y, tr.Y + h * 0.15, TimeSpan.FromSeconds(4 + i)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() }.Ambient());
            }
            return canvas;
        }

        /// <summary>Kleines Farbmuster für die Einstellungen: Pille mit dem Verlauf (oder einer Farbe).</summary>
        public static Control Swatch(Color[] cols, Color single, double w = 46, double h = 12) =>
            new Border { Width = w, Height = h, CornerRadius = new CornerRadius(h / 2), Background = cols != null ? Gradient(cols) : Ui.Br(single), VerticalAlignment = VerticalAlignment.Center };
    }
}
