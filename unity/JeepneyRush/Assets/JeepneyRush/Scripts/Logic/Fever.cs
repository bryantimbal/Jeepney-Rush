using System;

namespace JeepneyRush.Logic
{
    /// <summary>What filled (or drained) the Pasada Fever meter.</summary>
    public enum FeverSource { NearMiss, Overtake, Smooth, Served, Coin, PowerUp, RaceWon, Crash }

    /// <summary>
    /// Pasada Fever: good driving fills the meter (near misses, overtakes, smooth stops and bends,
    /// serving stops, coins, power-ups, winning an agawan). Full meter = <see cref="Duration"/> seconds
    /// of double fares and coins. Crashes drain it (and cut a running fever short). Steering and
    /// speed are never changed.
    /// </summary>
    public sealed class FeverMeter
    {
        public const float Duration = 8f;
        /// <summary>A crash during the fever takes this many seconds off it.</summary>
        public const float CrashCut = 3f;

        /// <summary>0..1: the meter (while the fever runs: the time left).</summary>
        public float Value { get; private set; }
        public bool Active { get; private set; }
        public float TimeLeft { get; private set; }
        public int Activations { get; private set; }
        public int Multiplier => Active ? 2 : 1;

        /// <summary>
        /// Tuned so a good 3-minute run fills it once or twice: ~10 near misses, ~60 overtakes,
        /// ~10 stops served (8 smoothly), ~150 coins and ~5 power-ups ≈ 2.2 meters, minus crashes.
        /// </summary>
        public static float Gain(FeverSource s)
        {
            switch (s)
            {
                case FeverSource.NearMiss: return 0.06f;
                case FeverSource.Overtake: return 0.008f;
                case FeverSource.Smooth: return 0.04f;
                case FeverSource.Served: return 0.05f;
                case FeverSource.Coin: return 0.002f;
                case FeverSource.PowerUp: return 0.04f;
                case FeverSource.RaceWon: return 0.2f;
                case FeverSource.Crash: return -0.3f;
                default: return 0f;
            }
        }

        public void Reset() { Value = 0f; Active = false; TimeLeft = 0f; Activations = 0; }

        /// <summary>Adds to the meter. Returns true when this filled it and the fever starts.</summary>
        public bool Add(FeverSource s)
        {
            float g = Gain(s);
            if (Active)
            {
                if (g < 0f) { TimeLeft = Math.Max(0.01f, TimeLeft - CrashCut); Value = TimeLeft / Duration; }
                return false; // gains don't stack while it runs
            }
            Value = Math.Max(0f, Math.Min(1f, Value + g));
            if (Value < 1f) return false;
            Active = true;
            TimeLeft = Duration;
            Activations++;
            return true;
        }

        /// <summary>Runs the fever clock. Returns true on the frame the fever ends.</summary>
        public bool Tick(float dt)
        {
            if (!Active) return false;
            TimeLeft -= Math.Max(0f, dt);
            Value = Math.Max(0f, TimeLeft / Duration);
            if (TimeLeft > 0f) return false;
            Active = false;
            TimeLeft = 0f;
            Value = 0f;
            return true;
        }
    }
}
