using System;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// Holding BRAKE firms up the brakes: the first third of a second brakes exactly as before (taps and
    /// gentle slowing feel the same), then the stopping power builds up over 0.6 s to
    /// <see cref="Max"/> times normal, so a long press at an intersection stops the jeepney sooner.
    /// Speed only: steering is not touched.
    /// </summary>
    public static class BrakeHold
    {
        public const float Delay = 0.35f, Ramp = 0.6f, Max = 1.5f;

        /// <summary>Brake strength multiplier after holding BRAKE for <paramref name="heldSeconds"/>.</summary>
        public static float Factor(float heldSeconds)
        {
            if (!(heldSeconds > Delay)) return 1f;
            return 1f + (Max - 1f) * Math.Min(1f, (heldSeconds - Delay) / Ramp);
        }
    }
}
