using System.Collections.Generic;
using JeepneyRush.Logic;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>Shared pooled-hazard behaviour for TrafficManager and ObstacleManager.</summary>
    public abstract class HazardManagerBase : MonoBehaviour
    {
        protected readonly List<Hazard> Items = new List<Hazard>();
        protected BalanceConfig Cfg;
        public BalanceConfig Config => Cfg;
        protected GameRandom Rng;
        public IReadOnlyList<Hazard> Active => Items;

        public virtual void Init(BalanceConfig cfg, GameRandom rng)
        {
            Cfg = cfg;
            Rng = rng;
        }

        public void SetRandom(GameRandom rng) => Rng = rng;
        /// <summary>Sa Aming Nayon: trucks are drawn as farm trucks (same size and behaviour).</summary>
        public bool FarmTrucks;
        /// <summary>Davao City: parade floats are Kadayawan floats (fruit, orchids and tribal dancers).</summary>
        public bool KadayawanFloats;
        /// <summary>The jeepney's sideways position (set every frame by the session).</summary>
        public float PlayerX;

        public Hazard Spawn(HazardKind kind, int lane, float unityZ, float speed, bool solid)
        {
            bool farm = FarmTrucks && kind == HazardKind.Truck;
            int variant = Rng.Int(0, (farm ? Logic.Geometry.NayonTraffic.FarmTruckVariants : kind == HazardKind.ParadeFloat ? Logic.Geometry.EventBuilder.KadayawanFloat : ModelLibrary.VariantCount(kind)) - 1);
            if (kind == HazardKind.ParadeFloat && KadayawanFloats) variant = Logic.Geometry.EventBuilder.KadayawanFloat; // (the same draw either way)
            string key = farm ? $"hz:FarmTruck:{variant}" : $"hz:{kind}:{variant}";
            var pools = Services.Pools;
            if (!pools.Has(key)) pools.Register(key, () => Hazard.Create(kind, variant, key, farm));
            var h = pools.Get(key, transform).GetComponent<Hazard>();
            h.ResetState(lane, speed, solid);
            float x = Cfg.LaneX(lane);
            if (kind == HazardKind.ParkedSedan || kind == HazardKind.ParkedJeepney) x += lane == 0 ? -0.4f : 0.4f; // hug the curb
            h.transform.localPosition = new Vector3(x, 0, unityZ);
            // two-way roads: oncoming traffic faces the jeepney
            h.transform.localRotation = speed < 0 ? Quaternion.Euler(0, 180f, 0) : Quaternion.identity;
            if (kind == HazardKind.Pothole) h.Body.localRotation = Quaternion.Euler(0, Rng.Range(0, 180), 0);
            if (HazardCatalog.IsDecor(kind))
            {
                // an event's roadside scenery (videoke tent, street hoop): never touched, never in the way
                h.Hit = true;
                h.Warned = true;
                h.GetComponent<BoxCollider>().enabled = false;
            }
            Items.Add(h);
            return h;
        }

        /// <summary>Removes (back to the pool) every hazard matching <paramref name="match"/>. Returns how many.</summary>
        public int RemoveWhere(System.Predicate<Hazard> match)
        {
            int n = 0;
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                if (!match(Items[i])) continue;
                Services.Pools.Release(Items[i].gameObject);
                Items.RemoveAt(i);
                n++;
            }
            return n;
        }

        public void Clear()
        {
            foreach (var h in Items) Services.Pools.Release(h.gameObject);
            Items.Clear();
        }

        public void CollectBlockers(List<PredictBlocker> output)
        {
            foreach (var h in Items)
            {
                if (h.Hit) continue;
                int lane = h.TargetLane >= 0 ? h.Lane : h.Lane;
                var b = new PredictBlocker(lane, h.LogicZ, h.Def.HalfLength, h.Drive, h.Def.Soft && !h.Solid, h.TargetLane);
                if (h.Speed > 0f && h.Drive >= 0f) b.Free = Mathf.Max(h.Drive, h.Speed); // waiting at a light (or behind one that is): it pulls away later
                output.Add(b);
            }
        }

        public virtual void Tick(float dt, float playerSpeed)
        {
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                var h = Items[i];
                h.Age += dt;
                var p = h.transform.localPosition;
                // traffic directly behind the jeepney never drives into it (it waits when the jeepney
                // stops); vehicles in the other lanes keep their own speed and drive past
                // (parked cars and road works stay put – the reversing sensor stops the jeepney before them)
                bool behind = p.z < 0 && FollowRules.BlockedBehind(p.x, h.Def.HalfWidth, PlayerX, Cfg.playerHalfWidth);
                float vs = FollowRules.EffectiveSpeed(h.Hit ? h.Speed : h.Drive, p.z, playerSpeed, behind);
                p.z -= (playerSpeed - vs) * dt;
                if (h.KnockVelocity != Vector3.zero || h.KnockSpin != 0)
                {
                    h.KnockVelocity.y -= 25f * dt;
                    var b = h.Body.localPosition + h.KnockVelocity * dt;
                    if (b.y < 0)
                    {
                        b.y = 0;
                        h.KnockVelocity = new Vector3(h.KnockVelocity.x * 0.85f, Mathf.Abs(h.KnockVelocity.y) > 2 ? -h.KnockVelocity.y * 0.3f : 0, h.KnockVelocity.z * 0.85f);
                    }
                    h.Body.localPosition = b;
                    h.Body.Rotate(0, h.KnockSpin * dt * Mathf.Rad2Deg, 0, Space.Self);
                }
                Animate(h, dt, ref p);
                h.transform.localPosition = p;
                if (p.z < -Cfg.despawnBehind - h.Def.HalfLength || p.z > Cfg.spawnAhead + 150f)
                {
                    Services.Pools.Release(h.gameObject);
                    Items.RemoveAt(i);
                }
            }
        }

        protected virtual void Animate(Hazard h, float dt, ref Vector3 pos) { }

        private static readonly List<Hazard> FlowItems = new List<Hazard>();
        private static TrafficFlow.Car[] FlowCars = new TrafficFlow.Car[64];

        /// <summary>
        /// Every frame, before the managers move their items: each moving vehicle keeps its gap to whatever is
        /// ahead of it in its lane (vehicle or obstacle, from both managers), slowing to its pace or stopping
        /// behind it (TrafficFlow), so nothing drives through anything. <paramref name="holdLineZ"/> (Unity z, or
        /// NaN): Sa Aming Nayon's wooden bridge is the jeepney's: oncoming vehicles that haven't reached the
        /// far end yet stop before this line and wait. Returns a vehicle that is waiting there, or null.
        /// </summary>
        public static Hazard Flow(HazardManagerBase a, HazardManagerBase b, float dt, float holdLineZ) => Flow(a, b, dt, holdLineZ, null, 0);

        /// <summary>True if a moving road user (not knocked aside) is anywhere between Unity z <paramref name="z0"/> and <paramref name="z1"/>.</summary>
        public static bool AnyMovingIn(HazardManagerBase a, HazardManagerBase b, float z0, float z1)
        {
            foreach (var m in new[] { a, b })
                foreach (var h in m.Items)
                {
                    if (h.Hit || h.SteppedAside || Mathf.Abs(h.Speed) < 0.01f) continue;
                    float z = h.transform.localPosition.z;
                    if (z + h.Def.HalfLength > z0 && z - h.Def.HalfLength < z1) return true;
                }
            return false;
        }

        /// <summary>As above, with traffic lights for traffic going the jeepney's way (red-light routes).</summary>
        public static Hazard Flow(HazardManagerBase a, HazardManagerBase b, float dt, float holdLineZ, TrafficFlow.Light[] lights, int lightCount)
        {
            FlowItems.Clear();
            FlowItems.AddRange(a.Items);
            FlowItems.AddRange(b.Items);
            int n = FlowItems.Count;
            if (FlowCars.Length < n) FlowCars = new TrafficFlow.Car[n * 2];
            for (int i = 0; i < n; i++)
            {
                var h = FlowItems[i];
                bool off = h.Hit || h.SteppedAside;
                FlowCars[i] = new TrafficFlow.Car
                {
                    Lane = h.Lane, Lane2 = h.TargetLane, Pos = h.transform.localPosition.z, HalfLength = h.Def.HalfLength,
                    Speed = h.Speed, Drive = h.Drive, Hold = h.HoldAtBridge, AtLight = h.AtLight,
                    Blocks = !off && !(h.Def.Soft && !h.Solid), Moves = !off,
                };
            }
            int w = TrafficFlow.Step(FlowCars, n, dt, holdLineZ, lights, lightCount);
            for (int i = 0; i < n; i++) { FlowItems[i].Drive = FlowCars[i].Drive; FlowItems[i].HoldAtBridge = FlowCars[i].Hold; FlowItems[i].AtLight = FlowCars[i].AtLight; }
            return w >= 0 ? FlowItems[w] : null;
        }

        /// <summary>Knock a hit hazard aside so the jeepney never gets stuck inside it.</summary>
        public void Knock(Hazard h, float fromX)
        {
            h.Hit = true;
            h.GetComponent<BoxCollider>().enabled = false;
            float away = Mathf.Sign(h.transform.localPosition.x - fromX);
            if (away == 0) away = 1;
            if (h.Def.Soft) { h.KnockVelocity = Vector3.zero; h.KnockSpin = 0; }
            else if (h.Def.HalfWidth < 1.5f && h.Def.Height < 1.5f) { h.KnockVelocity = new Vector3(away * Rng.Range(3, 7), Rng.Range(6, 10), Rng.Range(8, 16)); h.KnockSpin = Rng.Range(-10, 10); }
            else { h.KnockVelocity = new Vector3(away * 3f, 1.5f, 8f); h.KnockSpin = away * 1.2f; }
        }
    }
}
