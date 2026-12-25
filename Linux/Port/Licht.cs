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
    /// <summary>Licht am Rand: welche Einstellung an welcher Stelle gilt (Services/Randlichter.cs) und der Lauf um Island, Notch und Kreise (Effekte/Randlicht.cs).</summary>
    public partial class IslandWindow
    {
        string LightPlace(FxStage st) => st.Ring ? Lights.Ring : Lights.Plain;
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
        static double PillRadius(double h) => Math.Min(h / 2, 44);

        /// <summary>Ein Licht läuft um die Form und verlischt von hinten nach vorne (oder so, wie es eingestellt ist).
        /// Notch: Es kommt am Bildschirmrand heran, folgt der sichtbaren Kante und läuft am Rand weiter.</summary>
        void GlowOrbit(FxStage st, Color c, string why = null)
        {
            var look = LightOf(st);
            string end = Lights.EndOf(look), kind = Lights.Pick(look, why, null);
            if (end == Lights.Off) end = Lights.Back;
            if (Lights.IsSpecial(kind) && !Lights.IsFree(kind)) kind = "";   // Licht eines Zelda-Layouts, zum Beispiel aus einer Sicherung von Windows
            if (Lights.IsFree(kind)) { GlowFree(st, kind, look, end == Lights.Once, c); return; }
            double power = Lights.PowerOf(look);
            bool plain = kind is "" or Lights.Round;
            if (plain) kind = Ui.Clean ? "line" : "comet";   // Clean: von selbst nur ein schlichter Streifen
            double thick = (Ui.Clean && plain ? 1.8 : 2.6) * (power < 1 ? 0.75 : power > 1 ? 1.35 : 1);

            var outline = st.Outline ?? ((w, h) => Wegtafel.Pill(w, h, st.Ring ? h / 2 : PillRadius(h), 1.3));

            Randlicht light = null;
            light = new Randlicht(outline, glowCols ?? new[] { c }, kind, end, Lights.SpeedOf(look), thick, () => st.Layer.Children.Remove(light))
            {
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center,
                RenderTransform = st.Move, RenderTransformOrigin = st.Shape.RenderTransformOrigin,
                Effect = new DropShadowDirectionEffect { Color = GlowC(c), BlurRadius = (Ui.Clean && plain ? 10 : 16) * (power < 1 ? 0.7 : power > 1 ? 1.4 : 1), ShadowDepth = 0, Opacity = Ui.Clean && plain || power < 1 ? 0.6 : 0.95 }
            };
            light.Bind(WidthProperty, st.Shape.GetObservable(WidthProperty));
            light.Bind(HeightProperty, st.Shape.GetObservable(HeightProperty));
            st.Layer.Children.Add(light);
        }

        // ---------------- Freie Lichter ----------------
        /// <summary>Ein freies Licht auf zwei eigenen Ebenen vor und hinter der Form.</summary>
        void GlowFree(FxStage st, string kind, LightLook look, bool once, Color c)
        {
            Color a = CatStyle.TryColor(look.A, out var ca) ? ca : c, b = CatStyle.TryColor(look.B, out var cb) ? cb : glowCols != null ? glowCols[^1] : Farben.Mische(c, Colors.White, 0.45);
            var layer = st.Layer;
            Size Now() => new Size(double.IsNaN(st.Shape.Width) ? st.Shape.Bounds.Width : st.Shape.Width, double.IsNaN(st.Shape.Height) ? st.Shape.Bounds.Height : st.Shape.Height);
            double Rad(double h) => st.Ring ? h / 2 : PillRadius(h);
            var front = new Lichtebene(); var back = new Lichtebene();
            foreach (var el in new[] { front, back })
            {
                el.VerticalAlignment = VerticalAlignment.Top; el.HorizontalAlignment = HorizontalAlignment.Center;
                el.RenderTransform = st.Move; el.RenderTransformOrigin = st.Shape.RenderTransformOrigin;
                el.Bind(WidthProperty, st.Shape.GetObservable(WidthProperty));
                el.Bind(HeightProperty, st.Shape.GetObservable(HeightProperty));
            }
            Wegtafel Rand(double w, double h)
            {
                if (st.Ring) back.Clip = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(-300, -80, w + 600, h + 200)), new RectangleGeometry(new Rect(0, 0, w, h)) { RadiusX = Rad(h), RadiusY = Rad(h) });   // der Kreis liegt auf derselben Ebene: nur außerhalb malen
                return st.Outline?.Invoke(w, h) ?? Wegtafel.Pill(w, h, Rad(h), 1);
            }
            var hold = (Panel)(st.Ring ? layer.Parent : layer);
            hold.Children.Insert(st.Ring ? 0 : Math.Max(0, hold.Children.IndexOf(st.Shape)), back);
            layer.Children.Add(front);
            st.Lights.Add(back);   // front kommt in Glow dazu
            Schein.Los(kind, new Scheinort { Vorne = front, Hinten = back, Form = Now, Rand = Rand, Klein = st.Ring }, a, b, Lights.SpeedOf(look), Lights.PowerOf(look), once,
                () => { layer.Children.Remove(front); hold.Children.Remove(back); });
        }
    }
}
