using System;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// How an MRT train on EDSA runs (engine-free, tested): it cruises, brakes smoothly to stop with
    /// its middle at a station's platform, waits there with the doors open, then pulls away again.
    /// Purely scenery: nothing here touches gameplay.
    /// </summary>
    public static class MrtRun
    {
        /// <summary>Acceleration and comfortable braking (m/s²), the wait at a station (s).</summary>
        public const float Accel = 0.9f, Brake = 1.0f, DwellSeconds = 9f;
        /// <summary>A station closer than this hard braking would need (a train that has just come into
        /// view right before one) is passed through without stopping; it stops at the next.</summary>
        public const float MaxBrake = 1.5f;
        /// <summary>Within this of the stop (m) a slow train has arrived; it creeps in no slower than this (m/s).</summary>
        public const float StopWindow = 0.4f, Creep = 0.7f;

        /// <summary>Is this EDSA scenery variant a slice with an MRT station (SceneryProvinces.ChunkVariant)?</summary>
        public static bool StationVariant(int variant) => variant == 2 || variant == 6;

        /// <summary>
        /// The train's speed after <paramref name="dt"/> seconds.
        /// </summary>
        /// <param name="speed">current speed (m/s, ≥ 0)</param>
        /// <param name="cruise">line speed (m/s)</param>
        /// <param name="toStop">distance to the next station stop ahead (m), NaN or ≤ 0 when there is none</param>
        /// <param name="arrived">true when the train has just come to a stand at the station</param>
        public static float Step(float speed, float cruise, float toStop, float dt, out bool arrived)
        {
            arrived = false;
            speed = Math.Max(0f, speed);
            if (float.IsNaN(toStop) || toStop <= 0f) return Math.Min(cruise, speed + Accel * dt);
            if (toStop <= StopWindow && speed <= Creep + 0.2f) { arrived = true; return 0f; }
            float need = speed * speed / (2f * toStop); // deceleration that stops it exactly at the platform
            if (need > MaxBrake && speed > Creep + 0.2f) return Math.Min(cruise, speed + Accel * dt); // too close: runs through
            if (need >= Brake * 0.95f)
                return Math.Max(Math.Min(Creep, speed), speed - need * dt);
            return Math.Max(Math.Min(speed, Creep), Math.Min(cruise, speed + Accel * dt));
        }
    }
}
