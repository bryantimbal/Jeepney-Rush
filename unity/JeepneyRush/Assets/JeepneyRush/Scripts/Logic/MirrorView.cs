using System;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// The driver's-view rear-view mirror: a small camera at the mirror looks back down the cabin
    /// and out of the rear doorway, and its picture is shown flipped (a mirror) on the mirror glass.
    /// The jeepney's own body is drawn only for that camera (the driver's view shows the clean cab).
    /// </summary>
    public static class MirrorView
    {
        /// <summary>Layer only the mirror camera draws: the jeepney's full body while in driver view.</summary>
        public const int MirrorOnlyLayer = 29;
        /// <summary>Layer only the main camera draws: the cockpit (cab shell, dash, wheel, the mirror itself).</summary>
        public const int CockpitLayer = 28;

        /// <summary>Looking back and a little down: the cabin, the rear doorway and the road behind.</summary>
        public const float PitchDeg = 9f, VerticalFov = 24f;
        public const float NearClip = 0.05f;
        /// <summary>The road is kept only ~30 m behind the jeepney: the mirror's own haze hides where it ends.</summary>
        public const float FarClip = 26f, FogStart = 6f, FogEnd = 18f;

        /// <summary>Mirror glass aspect (0.192 m × 0.06 m).</summary>
        public const float Aspect = 3.2f;

        /// <summary>
        /// Picture size and how often it refreshes for a graphics level (0 Low, 1 Medium, 2 High).
        /// Low keeps the painted mirror picture (no extra camera at all).
        /// </summary>
        public static bool Live(int level) => level >= 1;
        public static int Width(int level) => level >= 2 ? 384 : 256;
        public static int Height(int level) => (int)Math.Round(Width(level) / Aspect);
        /// <summary>Render every Nth frame (Medium: 30 pictures a second at 60 fps).</summary>
        public static int Every(int level) => level >= 2 ? 1 : 2;
    }
}
