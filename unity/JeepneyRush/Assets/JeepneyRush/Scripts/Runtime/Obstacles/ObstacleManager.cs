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
    }
}
