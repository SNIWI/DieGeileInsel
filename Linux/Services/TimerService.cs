using System;
using System.Diagnostics;
using System.IO;

namespace DynamicIsland.Linux
{
    /// <summary>Ein Timer (Countdown) mit Pause.</summary>
    public sealed class TimerService
    {
        public bool Active { get; private set; }
        public bool Paused { get; private set; }
        public TimeSpan Total { get; private set; }
        DateTime end;
        TimeSpan left;
        public event Action Finished;

        public TimeSpan Remaining => !Active ? TimeSpan.Zero : Paused ? left : (end - DateTime.Now) < TimeSpan.Zero ? TimeSpan.Zero : end - DateTime.Now;

        public void Start(TimeSpan t) { Total = t; end = DateTime.Now + t; Active = true; Paused = false; }

        public void Toggle()
        {
            if (!Active) return;
            if (Paused) { end = DateTime.Now + left; Paused = false; }
            else { left = Remaining; Paused = true; }
        }

        public void Stop() { Active = false; Paused = false; }

        public void Tick()
        {
            if (Active && !Paused && DateTime.Now >= end)
            {
                Active = false;
                Finished?.Invoke();
                Chime();
            }
        }

        /// <summary>Systemklang (freedesktop) über PipeWire/PulseAudio, falls vorhanden.</summary>
        static void Chime()
        {
            foreach (var f in new[] { "/usr/share/sounds/freedesktop/stereo/complete.oga", "/usr/share/sounds/freedesktop/stereo/bell.oga" })
            {
                if (!File.Exists(f)) continue;
                foreach (var player in new[] { "pw-play", "paplay" })
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo(player, "\"" + f + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true });
                        return;
                    }
                    catch { }
                }
            }
        }
    }

    /// <summary>Gedämpfte Feder (wie die Animationen der Windows-Version).</summary>
    public sealed class Spring
    {
        public double Value, Velocity, Target;
        public double Stiffness = 300;     // Steifigkeit
        public double Damping = 0.78;      // Dämpfungsgrad (1 = ohne Überschwingen)
        public double Epsilon = 0.05;      // ab hier gilt die Feder als ruhend

        public Spring(double v) { Value = Target = v; }

        public bool Resting => Math.Abs(Value - Target) < Epsilon && Math.Abs(Velocity) < Epsilon * 10;

        public void Step(double dt)
        {
            if (Resting) { Value = Target; Velocity = 0; return; }
            int n = Math.Max(1, (int)Math.Ceiling(dt / 0.004));
            double h = dt / n, c = 2 * Damping * Math.Sqrt(Stiffness);
            for (int i = 0; i < n; i++)
            {
                double a = -Stiffness * (Value - Target) - c * Velocity;
                Velocity += a * h;
                Value += Velocity * h;
            }
        }

        public void Snap(double v) { Value = Target = v; Velocity = 0; }
    }
}
