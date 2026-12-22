using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// Baguio, the mountain city: a two-lane road (one lane each way) that alternates between
    /// TOWN stretches (Session Road shops, Burnham Park, PARA stops, crossings, humps) and
    /// HIGHWAY stretches that wrap around the mountain (Kennon / Marcos Highway style: retaining
    /// walls, a guardrail over the drop, hairpins, viewpoints). The run starts in town.
    /// </summary>
    public static class MountainCity
    {
        public static bool Has(EnvironmentKind k) => k == EnvironmentKind.Baguio;

        /// <summary>One town stretch plus one highway stretch (m).</summary>
        public const float Period = 1500f;
        /// <summary>Length of each town stretch (m) at the start of a period.</summary>
        public const float TownLength = 450f;
        /// <summary>Bends fade in and out over this distance (m) at the town / highway borders.</summary>
        public const float Blend = 160f;

        private static float Mod(float w) { float m = w % Period; return m < 0 ? m + Period : m; }

        /// <summary>True on a town stretch (always true on other routes).</summary>
        public static bool IsTown(EnvironmentKind env, float w) => !Has(env) || Mod(w) < TownLength;
        public static bool IsHighway(EnvironmentKind env, float w) => Has(env) && !IsTown(env, w);

        /// <summary>Start (m) of the town stretch after <paramref name="w"/>.</summary>
        public static float NextTownStart(float w) => ((float)Math.Floor(w / Period) + 1) * Period;

        /// <summary>True if [from, to] lies inside one town stretch.</summary>
        public static bool TownSpan(EnvironmentKind env, float from, float to)
        {
            if (!Has(env)) return true;
            if (to - from > TownLength) return false;
            return IsTown(env, from) && IsTown(env, to) && Math.Floor(from / Period) == Math.Floor(to / Period);
        }

        /// <summary>0 on a town stretch, 1 out on the highway, smooth in between.</summary>
        public static float HighwayBlend(float w)
        {
            if (w < 0) return 0f;
            float m = Mod(w);
            float t;
            if (m < TownLength) t = 0f;
            else if (m < TownLength + Blend) t = (m - TownLength) / Blend;          // leaving town
            else if (m > Period - Blend) t = (Period - m) / Blend;                  // coming into the next town
            else t = 1f;
            return t * t * (3 - 2 * t);
        }

        /// <summary>Which side the drop is on during a highway stretch: it changes from one stretch to the next.</summary>
        public static int DropSide(float w) => ((int)Math.Floor(Math.Max(0, w) / Period)) % 2 == 0 ? 1 : -1;

        // ---- scenery variants: town slices, then highway slices with the drop on the left / right
        public const int TownVariants = 8, HighwayVariants = 5;
        public const int Variants = TownVariants + 2 * HighwayVariants;
        /// <summary>0 = town, -1 = highway with the drop on the left, +1 = drop on the right.</summary>
        public static int VariantKind(int v) => v < TownVariants ? 0 : v < TownVariants + HighwayVariants ? -1 : 1;
        /// <summary>The scenery kind a slice centred at <paramref name="w"/> should use.</summary>
        public static int KindAt(float w) => Mod(w) < TownLength ? 0 : DropSide(w);

        // ---- the centre line: broken on your side where you may pass (straight, clear road ahead)
        /// <summary>
        /// Passing zone on the highway: the road ahead is nearly straight, so the centre line is
        /// broken on the jeepney's side. Everywhere else it is a solid double yellow.
        /// </summary>
        public static bool PassingZone(EnvironmentKind env, RoadShape shape, float w)
        {
            if (!IsHighway(env, w) || shape == null) return false;
            for (float d = -10; d <= 50; d += 10)
                if (Math.Abs(shape.Curvature(w + d)) > PassingCurvature) return false;
            return true;
        }
        public const float PassingCurvature = 0.0075f;
    }

    /// <summary>A sharp bend on the mountain city highway (sign, safe speed, judged at the apex).</summary>
    public struct Hairpin
    {
        /// <summary>World distance of the apex (sharpest point).</summary>
        public float At;
        /// <summary>+1 = the road turns right, -1 = left.</summary>
        public int Dir;
        /// <summary>Curvature at the apex (1/m).</summary>
        public float Curvature;
        /// <summary>Safe speed as a fraction of the base speed.</summary>
        public float SafeFactor;
    }

    /// <summary>
    /// Hairpins and how to take them: a warning sign (and the safe speed) <see cref="WarnAhead"/> m
    /// before each apex; at the apex the jeepney's speed is judged. Over the safe speed (plus
    /// <see cref="Tolerance"/>) it slides wide and the riders complain; at or under it the bend is smooth.
    /// </summary>
    public static class HairpinRules
    {
        public const float MinGap = 70f;
        public const float MinCurvature = 0.0115f, WarnAhead = 90f, Tolerance = 1.12f;
        public const int SmoothScore = 50, TipCoins = 5;
        public const float TipChance = 0.35f;
        /// <summary>Riders who get a tip-worthy chain of smooth bends.</summary>
        public const int ComboEvery = 3;

        /// <summary>Safe speed fraction for a curvature: the sharper, the slower (45–80 % of the base speed).</summary>
        public static float SafeFactor(float curvature) => Math.Max(0.45f, Math.Min(0.8f, 0.8f * (float)Math.Sqrt(MinCurvature / Math.Max(1e-5f, Math.Abs(curvature)))));

        public static bool TooFast(float speed, float baseSpeed, Hairpin h) => speed > baseSpeed * h.SafeFactor * Tolerance;

        /// <summary>Hairpins with an apex in [from, to) on the highway stretches of the route.</summary>
        public static List<Hairpin> Find(EnvironmentKind env, RoadShape shape, float from, float to)
        {
            var list = new List<Hairpin>();
            if (!MountainCity.Has(env) || shape == null) return list;
            const float step = 2f;
            float prev = Math.Abs(shape.Curvature(from - step)), cur = Math.Abs(shape.Curvature(from));
            for (float w = from; w < to; w += step)
            {
                float next = Math.Abs(shape.Curvature(w + step));
                if (cur >= MinCurvature && cur >= prev && cur > next && MountainCity.IsHighway(env, w))
                {
                    float k = shape.Curvature(w);
                    var h = new Hairpin { At = w, Dir = k > 0 ? 1 : -1, Curvature = Math.Abs(k), SafeFactor = SafeFactor(k) };
                    // one bend, one sign: a second peak close by belongs to the same bend (keep the sharper)
                    if (list.Count > 0 && w - list[list.Count - 1].At < MinGap)
                    { if (h.Curvature > list[list.Count - 1].Curvature) list[list.Count - 1] = h; }
                    else list.Add(h);
                }
                prev = cur; cur = next;
            }
            return list;
        }
    }
}
