using System;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
namespace DynamicIsland
{
    /// <summary>
    /// Echte Feder (gedämpfte harmonische Schwingung) mit Wert UND Tempo – nach Apples „Fluid Interfaces“.
    /// Anders als eine DoubleAnimation lässt sie sich mitten in der Bewegung umlenken: ein neues Ziel
    /// übernimmt Position und Schwung, nichts startet bei null. Läuft im Bildtakt (CompositionTarget.Rendering)
    /// und meldet sich ab, sobald sie ruht – kein Dauer-Rendern.
    /// </summary>
    public sealed class FluidSpring
    {
        /// <summary>Normaler Modus (Standard-Design): Federn mit Schwung. Clean und „Bewegung reduzieren“ behalten ihre Animationen.</summary>
        public static bool On => !Ui.Clean && !Ui.ReduceMotion;

        readonly Action<double> apply;
        double lastT = -1;
        bool running;

        public double Value, Velocity, Target;
        /// <summary>Antwortzeit in Sekunden (eine Schwingung ohne Dämpfung).</summary>
        public double Response = 0.42;
        /// <summary>Dämpfungsgrad: 1 = kein Nachschwingen, kleiner = federt leicht nach.</summary>
        public double Damping = 0.8;
        /// <summary>Ruht die Feder (Ziel erreicht), wird das einmal gemeldet.</summary>
        public event Action Settled;

        public FluidSpring(double value, Action<double> apply)
        {
            Value = Target = value;
            this.apply = apply;
        }

        public bool Running => running;

        /// <summary>Neues Ziel – Position und Tempo bleiben erhalten (optional neues Tempo, z. B. vom Wischen).</summary>
        public void SetTarget(double target, double? velocity = null)
        {
            Target = target;
            if (velocity.HasValue) Velocity = velocity.Value;
            if (!running && Math.Abs(Value - Target) < 0.01 && Math.Abs(Velocity) < 0.5) { Value = Target; apply(Value); return; }
            Start();
        }

        /// <summary>Sofort auf einen Wert setzen (z. B. während die Hand zieht), Tempo null.</summary>
        public void Jump(double value)
        {
            Stop();
            Value = Target = value;
            Velocity = 0;
            apply(value);
        }

        void Start()
        {
            if (running) return;
            running = true;
            lastT = -1;
            CompositionTarget.Rendering += Tick;
        }

        public void Stop()
        {
            if (!running) return;
            running = false;
            CompositionTarget.Rendering -= Tick;
        }

        void Tick(object sender, EventArgs e)
        {
            double t = e is RenderingEventArgs r ? r.RenderingTime.TotalSeconds : Environment.TickCount64 / 1000.0;
            if (lastT < 0) { lastT = t; Step(1 / 60.0); return; }
            double dt = t - lastT;
            if (dt <= 0) return;           // gleiches Bild zweimal gemeldet
            lastT = t;
            Step(Math.Min(dt, 0.05));      // nach einer Pause nicht durch die Decke schießen
        }

        void Step(double dt)
        {
            double resp = Math.Max(0.05, Response);
            double k = Math.Pow(2 * Math.PI / resp, 2);
            double c = 4 * Math.PI * Math.Max(0.05, Damping) / resp;
            int n = (int)Math.Ceiling(dt / 0.004);
            double h = dt / n;
            for (int i = 0; i < n; i++)
            {
                double a = -k * (Value - Target) - c * Velocity;
                Velocity += a * h;
                Value += Velocity * h;
            }
            if (Math.Abs(Value - Target) < 0.05 && Math.Abs(Velocity) < 2)
            {
                Value = Target;
                Velocity = 0;
                apply(Value);
                Stop();
                Settled?.Invoke();
                return;
            }
            apply(Value);
        }

        /// <summary>Apple-Gummiband (hyperbolisch): je weiter man zieht, desto weniger folgt es – höchstens <paramref name="max"/>.</summary>
        public static double Rubber(double pull, double max, double c = 0.9) =>
            pull <= 0 ? 0 : max * (1 - 1 / (pull / max * c + 1));
    }
}
