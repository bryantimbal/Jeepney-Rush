using JeepneyRush.Logic;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Static obstacles: cones, barriers, potholes, construction signs, road blocks and
    /// parked vehicles (with blinking hazard lights via a gentle pulse).
    /// </summary>
    public sealed class ObstacleManager : HazardManagerBase
    {
        protected override void Animate(Hazard h, float dt, ref Vector3 pos)
        {
            if (h.SteppedAside)
            {
                // people crossing finish crossing to the far curb (the bayanihan, with its load, a little further and slower)
                bool load = h.Kind == HazardKind.Bayanihan;
                float curbX = Cfg.LaneX(Cfg.laneCount - 1) + (load ? 4.6f : 3f);
                pos.x = Mathf.MoveTowards(pos.x, curbX, dt * (load ? 1.6f : 3.2f));
                if (h.Kind == HazardKind.BallKid || h.Kind == HazardKind.Videoke) h.Body.localPosition = Vector3.MoveTowards(h.Body.localPosition, Vector3.zero, dt * 2f);
                return;
            }
            if (h.Kind == HazardKind.Palay) { AnimatePalay(h); return; } // the farmers keep working even if you drove over the edge
            if (h.Hit) return;
            switch (h.Kind)
            {
                case HazardKind.BallKid:
                {
                    // the kid sprints in from the roadside after the ball as the jeepney comes
                    float run = Mathf.Clamp01((55f - pos.z) / 35f);
                    h.Body.localPosition = new Vector3((1f - run) * 2.4f, Mathf.Abs(Mathf.Sin(h.Age * 11f)) * 0.06f, 0);
                    return;
                }
                case HazardKind.Bayanihan:
                {
                    // the neighbours walk their load in from the middle of the road, step by step (never into oncoming traffic)
                    float walk = Mathf.Clamp01((60f - pos.z) / 35f);
                    h.Body.localPosition = new Vector3(-(1f - walk) * 0.9f, Mathf.Abs(Mathf.Sin(h.Age * 4f)) * 0.04f, 0);
                    h.Body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(h.Age * 2f) * 1.2f);
                    return;
                }
                case HazardKind.Videoke:
                    // dancing: a bounce and a sway to the beat (budots, ~128 bpm)
                    h.Body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(h.Age * 6.7f)) * 0.07f, 0);
                    h.Body.localRotation = Quaternion.Euler(0, Mathf.Sin(h.Age * 3.35f) * 6f, 0);
                    return;
            }
            if (h.Kind == HazardKind.Chickens)
            {
                // the flock scurries back and forth across its lane, bobbing as it runs
                float s = Mathf.Sin(h.Age * 2.3f + h.Serial);
                h.Body.localPosition = new Vector3(s * 0.75f, Mathf.Abs(Mathf.Sin(h.Age * 15f)) * 0.05f, 0);
                return;
            }
            if (h.Kind == HazardKind.ConstructionSign)
                h.Body.localRotation = Quaternion.Euler(Mathf.Sin(h.Age * 3f) * 1.5f, 0, 0); // flapping in the wind
        }

        /// <summary>
        /// The palay's farmers: the two with a kalaykay push and pull it through the grain, leaning into
        /// each stroke and working slowly along the nets; the third carries a sack up and down the shoulder.
        /// </summary>
        private static void AnimatePalay(Hazard h)
        {
            if (h.Parts == null) return;
            for (int i = 0; i < h.Parts.Length; i++)
            {
                var f = Logic.Geometry.NayonEvents.PalayFarmers[i];
                var p = h.Parts[i];
                float t = h.Age + i * 1.7f;
                if (f.Rake)
                {
                    // a stroke every ~1.6 s: reach out, pull back; drift a metre and a half along the furrows and back
                    float stroke = Mathf.Sin(t * 3.9f);
                    var fwd = new Vector3(Mathf.Sin(f.Yaw), 0, Mathf.Cos(f.Yaw));
                    var along = new Vector3(0, 0, Mathf.Sin(t * 0.22f) * 1.5f);
                    p.localPosition = new Vector3(f.X, 0, f.Z) + fwd * (stroke * 0.22f) + along;
                    p.localRotation = Quaternion.Euler(4f + stroke * 7f, f.Yaw * Mathf.Rad2Deg, 0);
                }
                else
                {
                    // walks 3 m one way along the shoulder, turns, walks back, bobbing under the sack
                    float cycle = Mathf.Repeat(t * 0.12f, 1f);
                    float u = cycle < 0.5f ? cycle * 2f : 2f - cycle * 2f;      // 0 → 1 → 0
                    float dir = cycle < 0.5f ? -1f : 1f;                          // walking toward -z, then back toward +z
                    float bob = Mathf.Abs(Mathf.Sin(t * 6.5f)) * 0.05f;
                    p.localPosition = new Vector3(f.X, bob, f.Z + 3f - u * 6f);
                    p.localRotation = Quaternion.Euler(0, dir < 0 ? 180f : 0f, Mathf.Sin(t * 6.5f) * 2.5f);
                }
            }
        }
    }
}
