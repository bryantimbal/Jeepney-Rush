using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// A pooled traffic vehicle or obstacle. Its trigger collider is sized from the
    /// HazardCatalog numbers minus the same forgiveness margin the fairness tests use.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Hazard : MonoBehaviour
    {
        public HazardKind Kind { get; private set; }
        public HazardDef Def { get; private set; }
        public string PoolKey { get; private set; }
        public int Lane;
        /// <summary>Second lane while changing lanes, else -1.</summary>
        public int TargetLane = -1;
        public float LaneT;
        public float SignalTime;
        public float Speed;
        /// <summary>The speed it actually drives at: <see cref="Speed"/>, or less while following what's ahead (TrafficFlow).</summary>
        public float Drive;
        /// <summary>Sa Aming Nayon: stopped at the far end of the wooden bridge, waiting for the jeepney to cross first.</summary>
        public bool HoldAtBridge;
        /// <summary>Stopping (or stopped) at a red or yellow light (TrafficFlow).</summary>
        public bool AtLight;
        public bool Solid;
        public bool Hit;
        /// <summary>Unique per spawn (pooled objects get a new one each time) – used to track near misses / overtakes.</summary>
        public int Serial { get; private set; }
        private static int _serials;
        /// <summary>Taho vendor / pedicab that stepped onto the sidewalk after a honk (no longer blocks).</summary>
        public bool SteppedAside;
        /// <summary>Tricycle pulling out from the sidewalk: visual sideways offset still to cover (m).</summary>
        public float PullOut;
        /// <summary>The HUD already announced this road event.</summary>
        public bool Warned;
        public float Age;
        public Vector3 KnockVelocity;
        public float KnockSpin;
        private Transform _body;

        /// <summary>Distance ahead in "logic" convention (negative = ahead). Unity +Z is ahead.</summary>
        public float LogicZ => -transform.localPosition.z;

        public static GameObject Create(HazardKind kind, int variant, string poolKey, bool farmTruck = false)
        {
            var model = farmTruck ? ModelLibrary.FarmTruck(variant) : ModelLibrary.Hazard(kind, variant);
            var root = new GameObject(poolKey);
            var body = ModelLibrary.Instantiate(model, "Body", root.transform, castShadows: !HazardCatalog.IsSoft(kind));
            var def = HazardCatalog.Get(kind);
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            float f = CollisionMath.Forgive;
            col.size = new Vector3(Mathf.Max(0.1f, (def.HalfWidth - f) * 2), def.Height, Mathf.Max(0.1f, (def.HalfLength - f) * 2));
            col.center = new Vector3(0, def.Height / 2f, 0);
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var h = root.AddComponent<Hazard>();
            h.Kind = kind;
            h.Def = def;
            h.PoolKey = poolKey;
            h._body = body.transform;
            if (kind == HazardKind.Palay)
            {
                // the farmers move on their own: they rake the grain and carry the sacks
                h.Parts = new Transform[NayonEvents.PalayFarmers.Length];
                for (int i = 0; i < h.Parts.Length; i++)
                {
                    var spot = NayonEvents.PalayFarmers[i];
                    int v = variant, k = i;
                    var go = ModelLibrary.Instantiate(ModelLibrary.Get($"ev_palayfarmer{v}_{k}", () => NayonEvents.PalayFarmer(v, k)), "Farmer" + i, body.transform);
                    go.transform.localPosition = new Vector3(spot.X, 0, spot.Z);
                    go.transform.localRotation = Quaternion.Euler(0, spot.Yaw * Mathf.Rad2Deg, 0);
                    h.Parts[i] = go.transform;
                }
            }
            return root;
        }

        public void ResetState(int lane, float speed, bool solid)
        {
            Serial = ++_serials;
            Lane = lane;
            TargetLane = -1;
            LaneT = 0;
            SignalTime = 0;
            Speed = speed;
            Drive = speed;
            HoldAtBridge = false;
            AtLight = false;
            Solid = solid;
            Hit = false;
            SteppedAside = false;
            PullOut = 0;
            Warned = false;
            Age = Random.value * 10f;
            KnockVelocity = Vector3.zero;
            KnockSpin = 0;
            transform.localRotation = Quaternion.identity;
            _body.localPosition = Vector3.zero;
            _body.localRotation = Quaternion.identity;
            GetComponent<BoxCollider>().enabled = true;
        }

        public Transform Body => _body;
        /// <summary>Moving parts of the model (the palay's farmers), animated by its manager; null for most hazards.</summary>
        public Transform[] Parts { get; private set; }
    }
}
