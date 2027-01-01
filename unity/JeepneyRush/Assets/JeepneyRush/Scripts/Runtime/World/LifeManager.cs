using System.Collections.Generic;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Makes the world feel alive (purely visual – nothing here touches gameplay): people walking along
    /// the sidewalks (umbrellas up when it rains, fewer at night), stray dogs and – in the provinces –
    /// chickens on the roadside, and flocks of birds flapping across the sky by day (pigeons in the city,
    /// gulls by the sea, white egrets over the fields, a hawk in the mountains). On EDSA the MRT trains
    /// run both ways on the viaduct and the digital billboards change ad every few seconds.
    /// </summary>
    public sealed class LifeManager : MonoBehaviour
    {
        private sealed class Walker { public Transform T, Umbrella; public float X, ShownX, Z, Dir, Speed, Phase; public bool Umbrellas, Visible = true; public bool Animal; }
        private sealed class Bird { public Transform T, WingL, WingR; public Vector3 Offset; public float Phase, Rate; }
        private sealed class Flock { public Transform T; public Vector3 Vel; public readonly List<Bird> Birds = new List<Bird>(); }

        /// <summary>An MRT train: V is its current velocity along z, Cruise its signed line speed; it stops at the stations.</summary>
        private sealed class Train { public Transform T; public float X, Z, V, Cruise, Wait, Dwell, Doors; public Transform Target, Left;
            public readonly List<(Transform t, Vector3 shut, float dir)> Leaves = new List<(Transform, Vector3, float)>(); }
        /// <summary>EDSA: where the MRT stations are (the train stops at each one).</summary>
        public RoadManager Road;
        private readonly List<Train> _trains = new List<Train>();
        /// <summary>How long each ad stays on EDSA's digital billboards (seconds).</summary>
        public const float AdSeconds = 6f;
        private float _adT;
        private int _adFrame;
        private readonly List<Walker> _walkers = new List<Walker>();
        private readonly List<Flock> _flocks = new List<Flock>();
        private Transform _ground, _sky;
        private EnvironmentKind _env;
        private float _time;
        /// <summary>Walkers and animals – bent along the road curve by the RoadBender.</summary>
        public Transform GroundRoot => _ground;
        /// <summary>Intersections, so walkers squeeze past the tricycle terminals along the curb.</summary>
        public IntersectionManager Crossings;

        private static readonly string[] UmbrellaColors = { "#E63946", "#1D3557", "#2A9D8F", "#F4A261", "#8338EC", "#111111" };

        public void Init(EnvironmentKind env)
        {
            _env = env;
            foreach (Transform c in transform) Destroy(c.gameObject);
            _walkers.Clear();
            _flocks.Clear();
            _trains.Clear();
            _adT = 0f; _adFrame = 0;
            if (env == EnvironmentKind.Edsa) MaterialLibrary.SetOffset(SceneryCities.EdsaAds, Vector2.zero); // every board on its first ad
            _ground = new GameObject("Walkers").transform; _ground.SetParent(transform, false);
            _sky = new GameObject("Birds").transform; _sky.SetParent(transform, false);

            int people = env == EnvironmentKind.Fiesta || env == EnvironmentKind.Quiapo ? 18 : env == EnvironmentKind.Manila ? 14 : env == EnvironmentKind.Edsa ? 12 : env == EnvironmentKind.Cebu ? 12
                : env == EnvironmentKind.Intramuros || env == EnvironmentKind.Davao ? 12 : env == EnvironmentKind.SamarLeyte ? 8 : env == EnvironmentKind.Baguio ? 9 : env == EnvironmentKind.Ilocos ? 8 : env == EnvironmentKind.Beach ? 7
                : env == EnvironmentKind.Provincial || env == EnvironmentKind.Bicol || env == EnvironmentKind.Nayon ? 6 : 4;
            for (int i = 0; i < people; i++) AddWalker(false, i);
            if (env == EnvironmentKind.Edsa)
            {
                // one train each way: northbound on the inner track (with the traffic), southbound on the outer one
                for (int i = 0; i < 2; i++)
                {
                    int livery = i % LifeBuilder.MrtLiveries;
                    var t = new Train { X = SceneryCities.MrtX + (i == 0 ? SceneryCities.MrtTrack : -SceneryCities.MrtTrack), Cruise = (i == 0 ? 1f : -1f) * Random.Range(14f, 18f) };
                    t.V = t.Cruise;
                    t.T = ModelLibrary.Instantiate(ModelLibrary.Get("mrt_train_" + livery, () => LifeBuilder.MrtTrain(livery)), "MrtTrain" + i, _ground, castShadows: false).transform;
                    t.T.localRotation = Quaternion.Euler(0, t.Cruise > 0 ? 0f : 180f, 0);
                    var leaf = ModelLibrary.Get("mrt_door_" + livery, () => LifeBuilder.MrtDoorLeaf(livery)); // one train in each livery
                    foreach (var (pos, dir) in LifeBuilder.MrtDoorLeaves())
                    {
                        var d = ModelLibrary.Instantiate(leaf, "Door", t.T, castShadows: false).transform;
                        var shut = new Vector3(pos.X, pos.Y, pos.Z);
                        d.localPosition = shut;
                        t.Leaves.Add((d, shut, dir));
                    }
                    t.Z = Random.Range(20f, 200f);
                    _trains.Add(t);
                }
            }
            int dogs = env == EnvironmentKind.Edsa ? 0 : env == EnvironmentKind.Baguio ? 1 : 2;
            for (int i = 0; i < dogs; i++) AddWalker(true, i);
            bool farm = env == EnvironmentKind.Provincial || env == EnvironmentKind.Mountain || env == EnvironmentKind.Beach || env == EnvironmentKind.Bicol || env == EnvironmentKind.Nayon || env == EnvironmentKind.SamarLeyte;
            if (farm) for (int i = 0; i < 3; i++) AddChicken(i);

            // birds: what flies depends on the route
            string color = env == EnvironmentKind.Beach || env == EnvironmentKind.Cebu || env == EnvironmentKind.Ilocos || env == EnvironmentKind.SamarLeyte ? "#F2F2F2" // gulls
                : env == EnvironmentKind.Provincial || env == EnvironmentKind.Bicol || env == EnvironmentKind.Nayon ? "#FAFAFA" // egrets (tagak)
                : env == EnvironmentKind.Mountain ? "#4A3B2E"                                             // hawk
                : "#5E636E";                                                                              // pigeons / maya
            int flocks = env == EnvironmentKind.Edsa ? 1 : env == EnvironmentKind.Mountain ? 2 : env == EnvironmentKind.Beach || env == EnvironmentKind.Provincial ? 3 : 2;
            int perFlock = env == EnvironmentKind.Mountain ? 1 : env == EnvironmentKind.Provincial ? 6 : 7;
            float size = env == EnvironmentKind.Mountain ? 2.2f : env == EnvironmentKind.Provincial ? 1.4f : env == EnvironmentKind.Beach || env == EnvironmentKind.Cebu ? 1.3f : 1f;
            for (int f = 0; f < flocks; f++) AddFlock(color, size, perFlock, f);
        }

        private void AddWalker(bool dog, int i)
        {
            var w = new Walker { Animal = dog };
            if (dog)
            {
                string c = new[] { "#B08455", "#3B2F2A", "#D9C3A0", "#7A5A3E" }[i % 4];
                w.T = ModelLibrary.Instantiate(ModelLibrary.Get("dog_" + c, () => LifeBuilder.Dog(c)), "Dog" + i, _ground, castShadows: false).transform;
                w.Speed = Random.Range(0.6f, 1.2f);
            }
            else
            {
                w.T = ModelLibrary.Instantiate(ModelLibrary.Person(i % PropBuilder.PersonVariants), "Walker" + i, _ground, castShadows: false).transform;
                string c = UmbrellaColors[i % UmbrellaColors.Length];
                w.Umbrella = ModelLibrary.Instantiate(ModelLibrary.Get("umbrella_" + c, () => LifeBuilder.Umbrella(c)), "Umbrella", w.T, castShadows: false).transform;
                w.Umbrella.localPosition = new Vector3(0.18f, 1.15f, 0.05f);
                w.Umbrella.gameObject.SetActive(false);
                w.Umbrellas = Random.value < 0.85f;
                w.Speed = Random.Range(1.0f, 1.6f);
            }
            Respawn(w, Random.Range(-10f, 140f));
            _walkers.Add(w);
        }

        private void AddChicken(int i)
        {
            string c = new[] { "#8B3A1E", "#F2E6D0", "#3B2F2A" }[i % 3];
            var w = new Walker { Animal = true, Speed = Random.Range(0.2f, 0.6f) };
            w.T = ModelLibrary.Instantiate(ModelLibrary.Get("chicken_" + c, () => LifeBuilder.Chicken(c)), "Chicken" + i, _ground, castShadows: false).transform;
            Respawn(w, Random.Range(0f, 140f));
            _walkers.Add(w);
        }

        private float SidewalkX(bool animal)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            float r = SceneryBuilder.RoadHalfWidth;
            bool city = _env == EnvironmentKind.Manila || _env == EnvironmentKind.Edsa || _env == EnvironmentKind.Cebu;
            if (_env == EnvironmentKind.Edsa && side < 0) side = 1f; // the left side of EDSA is the busway and the MRT
            // stay in front of the vendors at the building line
            float far = city ? SceneryBuilder.SidewalkOuter - 1.6f : r + 1.8f;
            return side * Random.Range(r + (animal ? 0.7f : 0.9f), animal ? r + 1.8f : far);
        }

        /// <summary>The jeepney's distance along the route, so walkers keep off the river crossings.</summary>
        private float _distance;
        /// <summary>Nobody walks where the ground falls away to a spillway's river or the bridge's ravine.</summary>
        private bool Off(float z) => RouteSections.NoStanding(_env, _distance + z, 1.5f);

        private void Respawn(Walker w, float z)
        {
            w.X = w.ShownX = SidewalkX(w.Animal);
            // step past a river crossing (spillway, wooden bridge) to solid ground beyond it
            for (int g = 0; g < 40 && Off(z); g++) z += 5f;
            w.Z = z;
            w.Dir = Random.value < 0.5f ? 1f : -1f;
            w.Phase = Random.Range(0f, 10f);
            w.T.localRotation = Quaternion.Euler(0, w.Dir > 0 ? 0f : 180f, 0);
        }

        private void AddFlock(string color, float size, int count, int index)
        {
            var f = new Flock { T = new GameObject("Flock" + index).transform };
            f.T.SetParent(_sky, false);
            for (int i = 0; i < count; i++)
            {
                var bird = new Bird { T = new GameObject("Bird").transform };
                bird.T.SetParent(f.T, false);
                ModelLibrary.Instantiate(ModelLibrary.Get($"bird_body_{color}_{size}", () => LifeBuilder.BirdBody(color, size)), "Body", bird.T, castShadows: false);
                var wingModel = ModelLibrary.Get($"bird_wing_{color}_{size}", () => LifeBuilder.BirdWing(color, size));
                bird.WingR = ModelLibrary.Instantiate(wingModel, "WingR", bird.T, castShadows: false).transform;
                bird.WingL = ModelLibrary.Instantiate(wingModel, "WingL", bird.T, castShadows: false).transform;
                bird.WingL.localScale = new Vector3(-1, 1, 1);
                // loose V formation
                int row = (i + 1) / 2;
                float sideOff = i == 0 ? 0 : (i % 2 == 0 ? 1 : -1) * row * 1.3f * size;
                bird.Offset = new Vector3(sideOff + Random.Range(-0.3f, 0.3f), Random.Range(-0.4f, 0.4f), -row * 1.1f * size);
                bird.Phase = Random.Range(0f, 6.28f);
                bird.Rate = Random.Range(7f, 9.5f) / Mathf.Sqrt(size);
                f.Birds.Add(bird);
            }
            ResetFlock(f, true);
            _flocks.Add(f);
        }

        private void ResetFlock(Flock f, bool anywhere)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            float z = anywhere ? Random.Range(30f, 120f) : Random.Range(90f, 150f);
            f.T.localPosition = new Vector3(side * Random.Range(10f, 45f), Random.Range(14f, 30f), z);
            // fly across the road, a bit forward or backward
            f.Vel = new Vector3(-side * Random.Range(3f, 7f), Random.Range(-0.2f, 0.2f), Random.Range(4f, 12f));
            f.T.localRotation = Quaternion.LookRotation(f.Vel.normalized);
        }

        /// <summary>
        /// Horn: dogs and chickens between <paramref name="zFrom"/> and <paramref name="zTo"/> metres
        /// ahead scurry off. Returns how many were scared and the position of one (for a bubble).
        /// </summary>
        public int Scare(float zFrom, float zTo, out Vector3 where)
        {
            int n = 0; where = Vector3.zero;
            foreach (var w in _walkers)
            {
                if (!w.Animal || w.T == null || !w.T.gameObject.activeSelf || w.Z < zFrom || w.Z > zTo) continue;
                w.Speed = Random.Range(3.5f, 5f);
                w.Dir = 1f;
                w.X += Mathf.Sign(w.X) * 0.8f;
                if (n++ == 0) where = w.T.position;
            }
            return n;
        }

        /// <summary>Is (x, z) next to a corner tricycle terminal (with a little run-up)?</summary>
        private bool TerminalAt(float x, float z)
        {
            if (Crossings == null || !Environments.Tricycles(_env)) return false;
            foreach (var v in Crossings.Items)
            {
                float lz = z - v.transform.localPosition.z;
                foreach (var t in PropBuilder.TodaZones)
                    if (t.Side * x > 0 && lz > t.Z0 - 2f && lz < t.Z0 + t.Length + 1.5f) return true;
            }
            return false;
        }

        /// <param name="speed">Jeepney speed (m/s): the world slides back toward the jeepney.</param>
        /// <param name="distance">The jeepney's distance along the route (m).</param>
        public void Tick(float dt, float speed, float night, float wet, float distance)
        {
            _time += dt;
            _distance = distance;
            // ---- walkers, dogs, chickens
            for (int i = 0; i < _walkers.Count; i++)
            {
                var w = _walkers[i];
                if (w.T == null) continue;
                // walking toward a river crossing: turn round at its bank (the world still slides past)
                if (!Off(w.Z) && Off(w.Z + w.Dir * 2f)) w.Dir = -w.Dir;
                w.Z += (w.Dir * w.Speed - speed) * dt;
                if (w.Z < -30f) Respawn(w, Random.Range(90f, 150f));
                else if (w.Z > 170f) Respawn(w, Random.Range(-20f, 10f));
                // fewer people out late at night; animals wander regardless
                bool show = w.Animal || (i % 3 != 0) || night < 0.6f;
                if (w.T.gameObject.activeSelf != show) w.T.gameObject.SetActive(show);
                if (!show) continue;
                float step = _time * w.Speed * (w.Animal ? 7f : 5.5f) + w.Phase;
                float bob = Mathf.Abs(Mathf.Sin(step)) * (w.Animal ? 0.03f : 0.05f);
                float tx = TerminalAt(w.X, w.Z) ? Mathf.Sign(w.X) * VendorBuilder.CurbWalkX : w.X;
                w.ShownX = Mathf.MoveTowards(w.ShownX, tx, 2.5f * dt);
                w.T.localPosition = new Vector3(w.ShownX, SceneryBuilder.SidewalkHeight + bob, w.Z);
                w.T.localRotation = Quaternion.Euler(0, w.Dir > 0 ? 0f : 180f, Mathf.Sin(step) * (w.Animal ? 4f : 2.5f));
                if (w.Umbrella != null)
                {
                    bool up = w.Umbrellas && wet > 0.2f;
                    if (w.Umbrella.gameObject.activeSelf != up) w.Umbrella.gameObject.SetActive(up);
                }
            }
            TickTrains(dt, speed);
            TickAds(dt);
            // ---- birds by day (they shelter at night and in heavy rain)
            bool birds = night < 0.55f && wet < 0.6f;
            if (_sky.gameObject.activeSelf != birds) _sky.gameObject.SetActive(birds);
            if (!birds) return;
            foreach (var f in _flocks)
            {
                var p = f.T.localPosition + (f.Vel - new Vector3(0, 0, speed)) * dt;
                f.T.localPosition = p;
                if (p.z < -20f || p.z > 190f || Mathf.Abs(p.x) > 70f) ResetFlock(f, false);
                foreach (var b in f.Birds)
                {
                    // flap, with short glides
                    float cycle = Mathf.Sin(_time * 0.6f + b.Phase);
                    float flap = cycle > 0.7f ? 0.15f : Mathf.Sin(_time * b.Rate + b.Phase);
                    float a = 10f + flap * 38f;
                    b.WingR.localRotation = Quaternion.Euler(0, 0, a);
                    b.WingL.localRotation = Quaternion.Euler(0, 0, -a);
                    b.T.localPosition = b.Offset + new Vector3(0, Mathf.Sin(_time * 1.3f + b.Phase) * 0.25f, 0);
                }
            }
        }

        /// <summary>
        /// The MRT trains: each runs at its own line speed along its track, brakes to a stop at every
        /// station (the middle of the train at the middle of the platform), waits, and pulls away again
        /// (<see cref="MrtRun"/>). Once it is out of sight (behind the jeepney or past the far end of the
        /// road) it waits a little and comes round again.
        /// </summary>
        private void TickTrains(float dt, float speed)
        {
            foreach (var t in _trains)
            {
                if (t.Wait > 0f)
                {
                    if ((t.Wait -= dt) > 0f) continue;
                    // the next one: oncoming trains come from far ahead; one with the traffic comes up from
                    // behind, unless the jeepney is faster (then it is caught up with from ahead)
                    t.Z = t.Cruise < 0f || speed > t.Cruise ? 270f : -70f;
                    t.V = t.Cruise;
                    t.Dwell = 0f;
                    t.Target = t.Left = null;
                    t.T.gameObject.SetActive(true);
                }
                StepTrain(t, dt);
                SetDoors(t, MrtRun.DoorOpen(t.Dwell));
                t.Z += (t.V - speed) * dt;
                if (t.Z < -80f || t.Z > 290f)
                {
                    t.T.gameObject.SetActive(false);
                    t.Wait = Random.Range(3f, 10f);
                    continue;
                }
                t.T.localPosition = new Vector3(t.X, SceneryCities.MrtRailY, t.Z);
            }
        }

        /// <summary>Slides the door leaves (only when they move).</summary>
        private static void SetDoors(Train t, float open)
        {
            if (Mathf.Abs(open - t.Doors) < 0.001f) return;
            t.Doors = open;
            foreach (var (leaf, shut, dir) in t.Leaves)
                leaf.localPosition = shut + new Vector3(0f, 0f, dir * LifeBuilder.MrtDoorSlide * open);
        }

        /// <summary>One train's speed: stopping at the next station, waiting there, pulling away.</summary>
        private void StepTrain(Train t, float dt)
        {
            float dir = Mathf.Sign(t.Cruise);
            if (t.Dwell > 0f)
            {
                t.V = 0f;
                if ((t.Dwell -= dt) <= 0f) { t.Left = t.Target; t.Target = null; } // doors closed: away to the next one
                return;
            }
            if (t.Target != null && !t.Target.gameObject.activeInHierarchy) t.Target = null; // the slice was recycled
            if (t.Target == null && Road != null) t.Target = Road.NextMrtStation(t.Z, dir, t.Left);
            float toStop = t.Target != null ? (t.Target.localPosition.z - t.Z) * dir : float.NaN;
            if (toStop < -MrtRun.StopWindow) { t.Left = t.Target; t.Target = null; toStop = float.NaN; } // (passed it: never turns back)
            float s = MrtRun.Step(Mathf.Abs(t.V), Mathf.Abs(t.Cruise), toStop, dt, out bool arrived);
            if (arrived)
            {
                t.Z = t.Target.localPosition.z; // exactly at the platform
                t.Dwell = MrtRun.DwellSeconds;
                s = 0f;
            }
            t.V = dir * s;
        }

        /// <summary>EDSA's digital billboards: every board moves on to its next ad together.</summary>
        private void TickAds(float dt)
        {
            if (_env != EnvironmentKind.Edsa || (_adT += dt) < AdSeconds) return;
            _adT = 0f;
            _adFrame = (_adFrame + 1) % SceneryCities.EdsaAdFrames;
            MaterialLibrary.SetOffset(SceneryCities.EdsaAds, new Vector2(0f, -_adFrame / (float)SceneryCities.EdsaAdFrames));
        }
    }
}
