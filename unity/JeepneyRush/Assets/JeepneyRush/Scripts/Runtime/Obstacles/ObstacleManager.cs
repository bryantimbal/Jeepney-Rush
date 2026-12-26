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
                // people crossing finish crossing to the far curb
                float curbX = Cfg.LaneX(Cfg.laneCount - 1) + 3f;
                pos.x = Mathf.MoveTowards(pos.x, curbX, dt * 3.2f);
                return;
            }
            if (h.Hit) return;
            if (h.Kind == JeepneyRush.Logic.HazardKind.Chickens)
            {
                // the flock scurries back and forth across its lane, bobbing as it runs
                float s = Mathf.Sin(h.Age * 2.3f + h.Serial);
                h.Body.localPosition = new Vector3(s * 0.75f, Mathf.Abs(Mathf.Sin(h.Age * 15f)) * 0.05f, 0);
                return;
            }
            if (h.Kind == JeepneyRush.Logic.HazardKind.ConstructionSign)
                h.Body.localRotation = Quaternion.Euler(Mathf.Sin(h.Age * 3f) * 1.5f, 0, 0); // flapping in the wind
        }
    }
}
