using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>Die vier Kräfte und ihr Schwur an der Island: Vorführung, Anlass „Modus geht an“ und die Bewegung der ganzen Island (Zeichnung: Effekte/Zelda/ScheinKraefte.cs).</summary>
    public partial class IslandWindow
    {
        // Eigene Ebene hinter Hover-Zoom, Hüpfen und Wischen: So kommt keine Bewegung der anderen in die Quere
        readonly RotateTransform flightTurn = new RotateTransform();
        readonly TranslateTransform flightMove = new TranslateTransform();
        TransformGroup pillFlightGroup;
        Transform pillFlight => pillFlightGroup ??= new TransformGroup { Children = { flightTurn, flightMove } };
        int flightNo;   // zählt hoch, wenn eine Bewegung endet: Ein altes Licht kann die Island dann nicht mehr verschieben

        /// <summary>Darf dieses Licht die Island bewegen, und wie weit? Nicht unter der Maus, in großen Seiten, an der Notch, im Clean-Modus oder wenn Hüpfen aus ist.</summary>
        (double Far, Action<double, double, double> Move) Flight(FxStage st, string kind, double speed)
        {
            LandPill();
            bool Blocked() => hovering || mouseDown || expandedAct != null || NotchOn;
            if (st.Ring || !Lights.Special.Any(x => x.Key == kind && x.Game == "wild" && x.Why == "") || Blocked() || Ui.Clean || Ui.ReduceMotion || Settings.HopMode == "off") return (0, null);
            int me = ++flightNo;
            st.Land = LandPill;
            // Sicherheitsnetz: Auch wenn das Licht nicht zu Ende läuft, kommt die Island zurück
            var net = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Zelda.Schein.Sekunden(kind) / Math.Max(0.1, speed) + 0.25) };
            net.Tick += (s, e) => { net.Stop(); if (me == flightNo) LandPill(); };
            net.Start();
            return (Settings.HopMode == "soft" ? 0.35 : 1, (x, y, turn) =>
            {
                if (me != flightNo) return;
                if (Blocked()) { LandPill(); return; }
                flightMove.X = x; flightMove.Y = y; flightTurn.Angle = turn;
            });
        }

        /// <summary>Island weich zurück an ihren Platz.</summary>
        void LandPill()
        {
            flightNo++;
            void Back(Animatable t, System.Windows.DependencyProperty p, double from)
            {
                if (Math.Abs(from) < 0.01) return;
                t.SetValue(p, 0.0);
                t.BeginAnimation(p, new DoubleAnimation(from, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop });
            }
            Back(flightMove, TranslateTransform.XProperty, flightMove.X);
            Back(flightMove, TranslateTransform.YProperty, flightMove.Y);
            Back(flightTurn, RotateTransform.AngleProperty, flightTurn.Angle);
        }

        /// <summary>Licht für „Modus geht an“: nur, wenn man dafür eins ausgesucht hat. „Kein Licht“ gilt für Hinweise im Modus und für Modi, die von selbst angehen; wer ihn selbst einschaltet, sieht es.</summary>
        void ModeLight(IslandMode m)
        {
            if (m.Hide || m.LightOff && !modeByHand || Ui.ReduceMotion || pillStage == null || !Lights.HasOwn(LightOf(pillStage), Lights.Quiet)) return;
            Dispatcher.BeginInvoke(new Action(() => { if (mode == m) Glow(ModeArt.Tone(m), "orbit", null, Lights.Quiet); }), DispatcherPriority.Background);
        }

        List<(string Name, double Secs, Action Run)> ChampionSteps() =>
            Lights.Special.Where(x => x.Game == "wild" && x.Why == "").Select(x => (x.Name, 3.8, (Action)(() => ShowLight(x.Key, Ui.Teal)))).ToList();
        /// <summary>Alle fünf nacheinander, ohne die Einstellung zu ändern.</summary>
        public void PlayChampions() => PlayTour(ChampionSteps(), false);
    }
}
