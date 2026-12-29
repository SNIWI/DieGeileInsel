using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Effects;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>Licht am Rand: welche Einstellung an welcher Stelle gilt (Services/Randlichter.cs) und der Lauf um Island, Notch und Kreise (Effekte/Randlicht.cs).</summary>
    public partial class IslandWindow
    {
        string LightPlace(FxStage st) => st.Ring ? Lights.Ring : LayoutOn ? Lights.Game : Lights.Plain;
        LightLook lightDemo;   // Vorführung: dieses Licht statt des eingestellten, nur für einen Aufruf
        LightLook LightOf(FxStage st) => lightDemo != null && !st.Ring ? lightDemo : Lights.For(Settings, LightPlace(st));

        /// <summary>Ein bestimmtes Licht vorführen, ohne die Einstellung zu ändern.</summary>
        public void ShowLight(string kind, Color c)
        {
            lightDemo = new LightLook { Kind = kind };
            try { Glow(c, "orbit"); } finally { lightDemo = null; }
        }

        /// <summary>Die freien Lichter nacheinander, jedes in einer anderen Farbe: Teil von „Alle Animationen abspielen“ und eigener Knopf in den Einstellungen.</summary>
        List<(string Name, double Secs, Action Run)> FreeLightSteps()
        {
            var cols = new[] { Ui.Blue, Ui.Pink, Ui.Teal, Ui.Yellow, Ui.Accent };
            return Lights.Special.Where(x => x.Game == "").Select((x, i) => ("Licht: " + x.Name, 3.6, (Action)(() => ShowLight(x.Key, cols[i % cols.Length])))).ToList();
        }
        public void PlayFreeLights() => PlayTour(FreeLightSteps(), false);

        /// <summary>Wunsch aus den Einstellungen anwenden: eigene Farben statt der vom Hinweis. false = hier läuft kein Licht.</summary>
        bool LightWish(FxStage st, ref Color c, ref Color[] cols)
        {
            var l = LightOf(st);
            // „Nur Licht“ im Kreis lebt vom Licht: Dort bleibt es, sonst käme der Hinweis gar nicht an
            if (Lights.EndOf(l) == Lights.Off && !(st.Ring && Settings.RingHintStyle == "light")) return false;
            if (CatStyle.TryColor(l.A, out var a)) { c = a; cols = null; }
            if (CatStyle.TryColor(l.B, out var b)) cols = new[] { c, b };
            return true;
        }

        /// <summary>Vorschau aus den Einstellungen: Licht an der Island (place = null oder „game“/„plain“) oder an einem Beispiel-Kreis.</summary>
        public void PreviewLight(string place, string why = null)
        {
            if (place == Lights.Ring) { TestApi("/test?event=ringhint&kind=timer" + (why == null ? "" : "&why=" + why)); return; }
            Glow(Ui.Accent, "orbit", null, why);
        }

        /// <summary>Radius der Island-Form bei dieser Höhe, wie UpdatePillCorners.</summary>
        static double PillRadius(double h) => Ui.Pro && h > 60 ? Ui.ProPanelRadius : Math.Min(h / 2, 44);

        /// <summary>Ein Licht läuft um die Form und verlischt von hinten nach vorne (oder so, wie es eingestellt ist).
        /// Notch: Es kommt am Bildschirmrand heran, folgt der sichtbaren Kante und läuft am Rand weiter.</summary>
        void GlowOrbit(FxStage st, Color c, string why = null)
        {
            var look = LightOf(st);
            var game = st.Ring ? st.Look?.Invoke() : LayoutOn ? layoutLook : null;
            string end = Lights.EndOf(look), kind = Lights.Pick(look, why, game?.Style.Key ?? PlainAnims);
            if (game == null && kind == Lights.Round) kind = "";   // Animationen eines Spiels auf der gewohnten Island: ohne Anlass bleibt der Komet
            if (end == Lights.Off) end = Lights.Back;
            if (Lights.IsSpecial(kind)) { GlowSpecial(st, kind, look, game, end == Lights.Once, c); return; }
            bool own = !st.Ring && LayoutOn;
            double power = Lights.PowerOf(look);
            if (own && kind == Lights.Round && LayoutLight(glowCols?[0] ?? c, glowCols != null ? glowCols[^1] : c, Lights.SpeedOf(look), power, end == Lights.Once)) return;
            bool plain = kind is "" or Lights.Round;
            if (plain) kind = Ui.Clean ? "line" : "comet";   // Clean: von selbst nur ein schlichter Streifen
            double thick = (Ui.Clean && plain ? 1.8 : 2.6) * (power < 1 ? 0.75 : power > 1 ? 1.35 : 1);

            Func<double, double, Wegtafel> outline;
            if (own) outline = LayoutOutline;
            else if (NotchOn)
            {
                double run = st.Ring || end == Lights.Close ? 0 : Math.Min(140, Math.Max(60, st.Size().Width * 0.4));
                outline = (w, h) => new Wegtafel(NotchEdges(st, w, h, 1.4, run, out _, out _, out _), false);
            }
            else outline = st.Outline ?? ((w, h) => Wegtafel.Pill(w, h, st.Ring ? h / 2 : PillRadius(h), 1.3));

            Randlicht light = null;
            light = new Randlicht(outline, glowCols ?? new[] { c }, kind, end, Lights.SpeedOf(look), thick, () => st.Layer.Children.Remove(light))
            {
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center,
                RenderTransform = st.Move, RenderTransformOrigin = st.Shape.RenderTransformOrigin,
                Effect = new DropShadowEffect { Color = GlowC(c), BlurRadius = (Ui.Clean && plain ? 10 : 16) * (power < 1 ? 0.7 : power > 1 ? 1.4 : 1), ShadowDepth = 0, Opacity = Ui.Clean && plain || power < 1 ? 0.6 : 0.95 }
            };
            light.SetBinding(WidthProperty, new Binding("Width") { Source = st.Shape });
            light.SetBinding(HeightProperty, new Binding("Height") { Source = st.Shape });
            st.Layer.Children.Add(light);
        }

        // ---------------- Lichter der Zelda-Layouts ----------------
        /// <summary>Ein Anlass-Licht oder ein freies: im Layout direkt in dessen Zeichnung, sonst auf zwei eigenen Ebenen vor und hinter der Form.</summary>
        void GlowSpecial(FxStage st, string kind, LightLook look, GameLook game, bool once, Color c)
        {
            bool free = Lights.IsFree(kind);
            string of = free ? game?.Style.Key : Lights.Special.First(x => x.Key == kind).Game, spiel = of switch { "himmel" or "s-himmel" => "totk", "zwie" => "tp", _ => "botw" };
            Color? a = CatStyle.TryColor(look.A, out var ca) ? ca : null, b = CatStyle.TryColor(look.B, out var cb) ? cb : null;
            if (free && game == null) { a ??= c; b ??= glowCols != null ? glowCols[^1] : Farben.Mische(c, Colors.White, 0.45); }   // ohne Layout: die Farbe des Hinweises
            double tempo = Lights.SpeedOf(look), power = Lights.PowerOf(look);
            var layer = st.Layer;
            var (flug, bewege) = Flight(st, kind, tempo);   // Kraefte.cs
            if (!st.Ring && LayoutOn && layoutState != "strich")
            {
                var isl = layout;
                var vorne = isl.G(isl.LichtBlatt); var hinten = isl.G(isl.EffektBlatt);
                var ort = new Scheinort { Vorne = vorne, Hinten = hinten, W = () => isl.W.V, H = () => isl.H.V, Rand = () => new Wegtafel(isl.Spiel.Lichtweg(isl.W.V, isl.H.V, Math.Min(isl.R_.V, isl.H.V / 2)), true), Flug = flug, Bewege = bewege == null ? null : (x, y, g) => { double k = Math.Max(0.05, layoutStage.K.V); bewege(x * k, y * k, g); } };
                var lauf = Schein.Los(isl, kind, ort, spiel, of == game?.Style.Key ? isl.Welt : null, a, b, tempo, power, once, () => { vorne.Fort(); hinten.Fort(); });
                if (lauf == null) return;
                st.Hush = () => { if (lauf.Aus || !vorne.Da) return; lauf.Stopp(); isl.Lauf(0.18, p => vorne.Deck = hinten.Deck = 1 - p, null, 0, () => { vorne.Fort(); hinten.Fort(); }); };
                layoutStage.Wecke();
                return;
            }
            // eigene kleine Zeichnung, nur für dieses Licht
            var draw = new Insel(LayoutGame(of), new Daten(), game != null && of == game.Style.Key ? LayoutPlain(game) : new Wahl(), false, "ruhe", true);
            Size Now() => new Size(double.IsNaN(st.Shape.Width) ? st.Shape.ActualWidth : st.Shape.Width, double.IsNaN(st.Shape.Height) ? st.Shape.ActualHeight : st.Shape.Height);
            var back = new Lichtebene(draw);
            var front = new Buehne { IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Pille = Now, Fehler = Program.Log };
            FrameworkElement At(FrameworkElement el)
            {
                var g = new Grid { IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, RenderTransform = st.Move, RenderTransformOrigin = st.Shape.RenderTransformOrigin, Children = { el } };
                g.SetBinding(WidthProperty, new Binding("Width") { Source = st.Shape });
                g.SetBinding(HeightProperty, new Binding("Height") { Source = st.Shape });
                return g;
            }
            Geometry Form(double w, double h) => NotchOn ? PillClipAt(st, w, h) : new RectangleGeometry(new Rect(0, 0, w, h), st.Ring ? h / 2 : PillRadius(h), st.Ring ? h / 2 : PillRadius(h));
            Wegtafel Rand()
            {
                double w = Math.Max(8, draw.W.V), h = Math.Max(4, draw.H.V);
                if (st.Ring) back.Clip = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(-300, -80, w + 600, h + 200)), Form(w, h));   // der Kreis liegt auf derselben Ebene: nur außerhalb zeichnen
                return NotchOn ? new Wegtafel(Form(w, h), true) : st.Outline?.Invoke(w, h) ?? Wegtafel.Pill(w, h, st.Ring ? h / 2 : PillRadius(h), 1);
            }
            var hold = (Panel)(st.Ring ? layer.Parent : layer);
            FrameworkElement fg = At(front), bg = At(back);
            front.Insel = draw;
            Schein.Los(draw, kind, new Scheinort { Vorne = draw.G(draw.Wurzel), Hinten = back.Blatt, W = () => draw.W.V, H = () => draw.H.V, Rand = Rand, Klein = st.Ring, Flug = flug, Bewege = bewege }, spiel,
                game != null && of == game.Style.Key ? draw.Welt : null, a, b, tempo, power, once, () => { layer.Children.Remove(fg); hold.Children.Remove(bg); });
            hold.Children.Insert(st.Ring ? 0 : Math.Max(0, hold.Children.IndexOf(st.Shape)), bg);
            layer.Children.Add(fg);
            st.Lights.Add(bg);   // fg kommt in Glow dazu
        }

        /// <summary>Trägt die hintere Ebene eines Lichts; gezeichnet und getaktet wird sie zusammen mit der vorderen.</summary>
        internal sealed class Lichtebene : FrameworkElement
        {
            public readonly Kn Blatt;
            public Lichtebene(Insel isl) { Blatt = isl.Neu("g", null); AddVisualChild(Blatt); IsHitTestVisible = false; HorizontalAlignment = HorizontalAlignment.Left; VerticalAlignment = VerticalAlignment.Top; }
            protected override int VisualChildrenCount => 1;
            protected override Visual GetVisualChild(int index) => Blatt;
            protected override Size MeasureOverride(Size s) => new Size(0, 0);
        }
    }
}
