using System.Collections.Generic;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using UnityEngine;
using UnityEngine.Rendering;

namespace JeepneyRush
{
    /// <summary>
    /// Converts the engine-free procedural models into Unity meshes once and caches
    /// them for the whole session (meshes outlive scene changes).
    /// </summary>
    public static class ModelLibrary
    {
        public readonly struct Model
        {
            public readonly Mesh Mesh;
            public readonly Material[] Materials;
            /// <summary>Moving parts to attach (see <see cref="AttachMovingParts"/>); null when there are none.</summary>
            public readonly List<MeshAnchor> Anchors;
            public Model(Mesh mesh, Material[] mats, List<MeshAnchor> anchors = null) { Mesh = mesh; Materials = mats; Anchors = anchors != null && anchors.Count > 0 ? anchors : null; }
        }

        /// <summary>Adds a model's moving parts (wind turbine rotors) as children of its instance.</summary>
        public static void AttachMovingParts(Model model, Transform parent)
        {
            if (model.Anchors == null || parent == null) return;
            foreach (var a in model.Anchors)
            {
                if (a.Name != RouteProps.RotorAnchor) continue;
                var go = Instantiate(Get("windmill_rotor", RouteProps.WindmillRotor), "Rotor", parent, castShadows: false);
                go.transform.localPosition = new Vector3(a.Pos.X, a.Pos.Y, a.Pos.Z);
                go.transform.localScale = Vector3.one * a.Size;
                go.AddComponent<WindmillSpinner>().Init(a.Phase);
            }
        }

        private static readonly Dictionary<string, Model> Models = new Dictionary<string, Model>();

        public static Mesh ToMesh(MeshData d, string name)
        {
            var mesh = new Mesh { name = name };
            mesh.indexFormat = d.Positions.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            var v = new List<Vector3>(d.Positions.Count);
            var n = new List<Vector3>(d.Normals.Count);
            var uv = new List<Vector2>(d.Uvs.Count);
            foreach (var p in d.Positions) v.Add(new Vector3(p.X, p.Y, p.Z));
            foreach (var p in d.Normals) n.Add(new Vector3(p.X, p.Y, p.Z));
            foreach (var p in d.Uvs) uv.Add(new Vector2(p.X, p.Y));
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = d.SubmeshKeys.Count;
            for (int s = 0; s < d.SubmeshKeys.Count; s++) mesh.SetTriangles(d.SubmeshIndices[s], s, false);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }

        public static Model Get(string key, System.Func<MeshData> build)
        {
            if (Models.TryGetValue(key, out var m) && m.Mesh != null) return m;
            var data = build();
            var mats = new Material[data.SubmeshKeys.Count];
            for (int i = 0; i < mats.Length; i++) mats[i] = MaterialLibrary.ForKey(data.SubmeshKeys[i]);
            MaterialLibrary.RefreshPalette();
            m = new Model(ToMesh(data, key), mats, data.Anchors);
            Models[key] = m;
            return m;
        }

        /// <summary>Creates a GameObject rendering the model.</summary>
        public static GameObject Instantiate(Model model, string name, Transform parent = null, bool castShadows = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = model.Mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = model.Materials;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        // ------------------------------------------------------------------ catalog
        public static Model Jeepney(string liveryId) => Get("jeepney_" + liveryId, () => JeepneyBuilder.Build(JeepneyCatalog.Get(liveryId)));
        /// <summary>A jeepney with its talyer setup (paint, stickers, sign, mudflaps, ornament, lights).</summary>
        public static Model Jeepney(string liveryId, JeepneyLook look) =>
            look == null || look.IsStockModel ? Jeepney(liveryId)
            : Get("jeepney_" + liveryId + "#" + look.ModelKey, () => JeepneyBuilder.Build(Customization.Apply(JeepneyCatalog.Get(liveryId), look)));
        public static Model Wheel() => Get("wheel", () => JeepneyBuilder.BuildWheel());
        /// <summary>Agawan rivals: loud patok jeepneys (body + its four wheels in one mesh).</summary>
        public static readonly string[] RivalLiveries = { "cogeo", "antipolo", "sanjuan" };
        private static MeshData RivalJeepney(string id)
        {
            var l = JeepneyCatalog.Get(id);
            var full = JeepneyBuilder.Build(l);
            var wheel = JeepneyBuilder.BuildWheel(null, l.Chrome);
            foreach (var wp in JeepneyBuilder.WheelPositions) MeshOps.Append(full, wheel, wp);
            return full;
        }
        public static Model Coin() => Get("coin", PropBuilder.Coin);
        public static Model Person(int i) => Get("person" + i, () => PropBuilder.Person(i));
        public static Model SeatedPerson(int i) => Get("seated" + i, () => PropBuilder.Person(i, true));
        /// <summary>Passenger personality (lola, estudyante, tindera…), standing or seated.</summary>
        public static Model Rider(RiderKind k, bool seated) => Get("rider_" + k + (seated ? "_seated" : ""), () => RiderBuilder.Rider(k, seated));
        public static Model Shed() => Get("shed", PropBuilder.WaitingShed);
        /// <summary>Sa Aming Nayon: the bamboo waiting shed.</summary>
        public static Model BambooShed() => Get("shed_bamboo", SceneryNayon.BambooShed);
        /// <summary>Sa Aming Nayon: the pickup spot on the dirt road (instead of the painted box).</summary>
        public static Model StopSpot(float w, float l) => Get($"stopspot{w}x{l}", () => SceneryNayon.StopSpot(w, l));
        public static Model StopSign(int nameIndex) => Get("stopsign" + nameIndex, () => PropBuilder.StopSign(nameIndex));
        public static Model StopArrow(bool drop) => Get(drop ? "arrow_drop" : "arrow_pick", () => PropBuilder.StopArrow(drop ? Accessibility.Drop : Accessibility.Pickup));
        public static Model StopArrowCb(bool drop) => Get(drop ? "arrow_drop_cb" : "arrow_pick_cb", () => PropBuilder.StopArrowCb(drop));
        public static Model Zone(float w, float l) => Get($"zone{w}x{l}", () => PropBuilder.ParaZone(w, l));
        /// <summary>The PABILI stall's stop box (teal, a bayong): never the same as the PARA box.</summary>
        public static Model PabiliZone(float w, float l) => Get($"pabili_zone{w}x{l}", () => RouteProps.PabiliZone(w, l));
        public static Model Chunk(int i) => Chunk(EnvironmentKind.Manila, i);
        public static Model Chunk(EnvironmentKind env, int i)
        {
            // newer routes keep several segments per design (see RouteSections.Pool): they share one mesh
            if (RouteSections.Has(env)) i = RouteSections.Canonical(env, i);
            return Get($"chunk_{env}_{i}", () => SceneryProvinces.ChunkVariant(env, i));
        }
        /// <summary>
        /// A chunk cut into <paramref name="count"/> pieces along Z (for roads with tight
        /// bends, see <see cref="SlicedSegment"/>). Each piece is centred on its own middle.
        /// </summary>
        public static List<(Model Model, float Z)> ChunkSlices(EnvironmentKind env, int i, int count)
        {
            string key = $"chunk_{env}_{i}_s{count}";
            if (Slices.TryGetValue(key, out var cached) && cached.Count > 0 && cached[0].Model.Mesh != null) return cached;
            var whole = SceneryProvinces.ChunkVariant(env, i);
            var list = new List<(Model, float)>();
            int k = 0;
            foreach (var sl in MeshSlicer.SliceZ(whole, SceneryBuilder.ChunkLength, count))
            {
                if (sl.Mesh.SubmeshKeys.Count == 0) { k++; continue; }
                var data = sl.Mesh;
                list.Add((Get(key + "_" + k++, () => data), sl.CentreZ));
            }
            Slices[key] = list;
            return list;
        }
        private static readonly Dictionary<string, List<(Model Model, float Z)>> Slices = new Dictionary<string, List<(Model Model, float Z)>>();
        /// <summary>The variant used for the route's landmark slice (EDSA flyover, coastal bridge).</summary>
        public const int FeatureChunk = 4;
        public static Model PowerUp(PowerUpKind k) => Get("pu_" + k, () => PropBuilder.PowerUp(k));
        public static Model Bubble() => Get("bubble", PropBuilder.Bubble);
        public static Model WheelFor(string liveryId)
        {
            var chrome = JeepneyCatalog.Get(liveryId).Chrome;
            return Get("wheel_" + chrome, () => JeepneyBuilder.BuildWheel(null, chrome));
        }
        public const int ChunkVariants = 8;
        /// <summary>Scenery variants a route builds (Baguio: town slices plus highway slices, see MountainCity).</summary>
        public static int VariantsFor(EnvironmentKind env) => MountainCity.Has(env) ? MountainCity.Variants : RouteSections.Has(env) ? RouteSections.Variants(env) : ChunkVariants;
        /// <summary>
        /// Baguio passing zone: asphalt-coloured patches over the right-hand yellow line every 6 m,
        /// so the solid double yellow reads as "broken on your side" (sliced like the scenery).
        /// </summary>
        public static List<(Model Model, float Z)> PassGapSlices(int count)
        {
            string key = "passgaps_s" + count;
            if (Slices.TryGetValue(key, out var cached) && cached.Count > 0 && cached[0].Model.Mesh != null) return cached;
            var b = new MeshBuilder();
            for (float z = -SceneryBuilder.ChunkLength / 2 + 1.5f; z < SceneryBuilder.ChunkLength / 2; z += 6f)
                b.Box("paint", PropBuilder.AsphaltBaguio, 0.2f, 0.006f, 3f, 0.16f, 0.004f, z + 1.5f);
            var list = new List<(Model, float)>();
            int k = 0;
            foreach (var sl in MeshSlicer.SliceZ(b.Data, SceneryBuilder.ChunkLength, count))
            {
                if (sl.Mesh.SubmeshKeys.Count == 0) { k++; continue; }
                var data = sl.Mesh;
                list.Add((Get(key + "_" + k++, () => data), sl.CentreZ));
            }
            Slices[key] = list;
            return list;
        }

        public static int VariantCount(HazardKind k)
        {
            switch (k)
            {
                case HazardKind.Sedan: return VehicleBuilder.CarColors.Length + 1; // + taxi
                case HazardKind.Suv: return 4;
                case HazardKind.Motorcycle: return 5;
                case HazardKind.Tricycle: return 5;
                case HazardKind.Bus: return 4;
                case HazardKind.Truck: return 4;
                case HazardKind.FloodPuddle: return 3;
                case HazardKind.MudPatch: return 3;
                case HazardKind.Rocks: return 3;
                case HazardKind.FloodWide: return 2;
                case HazardKind.ParkedSedan: return VehicleBuilder.CarColors.Length;
                case HazardKind.ParkedJeepney: return JeepColors.Length;
                case HazardKind.TahoVendor: return 3;
                case HazardKind.BalutVendor: return 3;
                case HazardKind.Pedicab: return 5;
                case HazardKind.ParadeFloat: return EventBuilder.KadayawanFloat + 1; // 0..2 fiesta floats, 3 Davao's Kadayawan float
                case HazardKind.Carabao: return 2;
                case HazardKind.StalledJeepney: return 3;
                case HazardKind.StrayDog: return 4;
                case HazardKind.RivalJeepney: return RivalLiveries.Length;
                case HazardKind.Kalesa: return 3;
                case HazardKind.Kariton: return 3;
                case HazardKind.Crowd: return 3;
                case HazardKind.MarketStall: return 3;
                case HazardKind.SandPatch: return 2;
                case HazardKind.AshDrift: return 2;
                case HazardKind.FallenTree: return 2;
                case HazardKind.Yero: return 2;
                case HazardKind.CarabaoCart: return 3;
                case HazardKind.Chickens: return 3;
                case HazardKind.Videoke: return NayonEvents.VideokeVariants;
                case HazardKind.VideokeTent: return NayonEvents.VideokeVariants;
                case HazardKind.Bayanihan: return NayonEvents.BayanihanVariants;
                case HazardKind.BallKid: return NayonEvents.BallKidVariants;
                case HazardKind.StreetHoop: return 2;
                case HazardKind.Palay: return NayonEvents.PalayVariants;
                default: return 1;
            }
        }

        private static readonly string[][] JeepColors =
        {
            new[] { "#E63946", "#FFD166", "#1D3557" }, new[] { "#06D6A0", "#EF476F", "#073B4C" },
            new[] { "#FFB703", "#219EBC", "#023047" }, new[] { "#9B5DE5", "#F15BB5", "#FEE440" },
        };
        private static readonly string[] SuvColors = { "#2A9D8F", "#212529", "#ADB5BD", "#9D0208" };
        private static readonly string[][] BusColors = { new[] { "#F8F9FA", "#E63946" }, new[] { "#1D3557", "#FFD166" }, new[] { "#2A9D8F", "#F8F9FA" }, new[] { "#FFB703", "#023047" } };
        private static readonly string[] TruckColors = { "#E63946", "#1D4ED8", "#2A9D8F", "#F4A261" };
        private static readonly string[] TrikeColors = { "#E63946", "#1D4ED8", "#06D6A0", "#FFB703", "#9B5DE5" };

        public static Model Hazard(HazardKind k, int variant)
        {
            int v = Mathf.Abs(variant) % VariantCount(k);
            var cars = VehicleBuilder.CarColors;
            var shirts = VehicleBuilder.Shirts;
            switch (k)
            {
                case HazardKind.Sedan:
                    return v == cars.Length ? Get("taxi", () => VehicleBuilder.Sedan("#F8F9FA", true)) : Get("sedan" + v, () => VehicleBuilder.Sedan(cars[v]));
                case HazardKind.ParkedSedan: return Get("sedan" + v, () => VehicleBuilder.Sedan(cars[v]));
                case HazardKind.Suv: return Get("suv" + v, () => VehicleBuilder.Suv(SuvColors[v]));
                case HazardKind.Motorcycle: return Get("moto" + v, () => VehicleBuilder.Motorcycle(cars[v], shirts[v]));
                case HazardKind.Tricycle: return Get("trike" + v, () => VehicleBuilder.Tricycle(TrikeColors[v], shirts[(v + 2) % shirts.Length], "#FFD166"));
                case HazardKind.Bus: return Get("bus" + v, () => VehicleBuilder.Bus(BusColors[v][0], BusColors[v][1]));
                case HazardKind.Truck: return Get("truck" + v, () => VehicleBuilder.Truck(TruckColors[v]));
                case HazardKind.RivalJeepney: return Get("rival_" + RivalLiveries[v], () => RivalJeepney(RivalLiveries[v]));
                case HazardKind.ParkedJeepney: return Get("pjeep" + v, () => VehicleBuilder.SimpleJeepney(JeepColors[v][0], JeepColors[v][1], JeepColors[v][2]));
                case HazardKind.Cone: return Get("cone", VehicleBuilder.Cone);
                case HazardKind.Barrier: return Get("barrier", VehicleBuilder.Barrier);
                case HazardKind.Pothole: return Get("pothole", VehicleBuilder.Pothole);
                case HazardKind.ConstructionSign: return Get("csign", VehicleBuilder.ConstructionSign);
                case HazardKind.Roadblock: return Get("roadblock", VehicleBuilder.Roadblock);
                case HazardKind.SpeedHump: return Get("hump", VehicleBuilder.SpeedHump);
                case HazardKind.MudPatch: return Get("mud" + v, () => VehicleBuilder.MudPatch(30 + v));
                case HazardKind.Rocks: return Get("rocks" + v, () => VehicleBuilder.Rocks(40 + v));
                case HazardKind.FloodPuddle: return Get("flood" + v, () => VehicleBuilder.Flood(1.35f, 3.2f, 10 + v));
                case HazardKind.FloodWide: return Get("floodw" + v, () => VehicleBuilder.Flood(5.3f, 5.5f, 20 + v));
                case HazardKind.TahoVendor: return Get("ev_taho" + v, () => EventBuilder.TahoVendor(v));
                case HazardKind.BalutVendor: return Get("ev_balut" + v, () => EventBuilder.BalutVendor(v));
                case HazardKind.Pedicab: return Get("ev_pedicab" + v, () => EventBuilder.Pedicab(v));
                case HazardKind.ParadeFloat: return Get("ev_float" + v, () => EventBuilder.ParadeFloat(v));
                case HazardKind.Carabao: return Get("ev_carabao" + v, () => EventBuilder.Carabao(v));
                case HazardKind.Flagman: return Get("ev_flagman", EventBuilder.Flagman);
                case HazardKind.StalledJeepney: return Get("ev_stalled" + v, () => EventBuilder.StalledJeepney(v));
                case HazardKind.StrayDog: return Get("ev_dog" + v, () => EventBuilder.StrayDog(v));
                case HazardKind.Basketball: return Get("ev_ball", EventBuilder.Basketball);
                case HazardKind.Kalesa: return Get("ev_kalesa" + v, () => RouteProps.Kalesa(v));
                case HazardKind.Kariton: return Get("ev_kariton" + v, () => RouteProps.Kariton(v));
                case HazardKind.Crowd: return Get("ev_crowd" + v, () => RouteProps.Crowd(v));
                case HazardKind.MarketStall: return Get("ev_stall" + v, () => RouteProps.MarketStall(v));
                case HazardKind.SandPatch: return Get("ev_sand" + v, () => RouteProps.SandPatch(v));
                case HazardKind.AshDrift: return Get("ev_ash" + v, () => RouteProps.AshDrift(v));
                case HazardKind.FallenTree: return Get("ev_tree" + v, () => RouteProps.FallenTree(v));
                case HazardKind.Yero: return Get("ev_yero" + v, () => RouteProps.Yero(v));
                case HazardKind.DragonDance: return Get("ev_dragon", RouteProps.DragonDance);
                case HazardKind.CarabaoCart: return Get("ev_carabaocart" + v, () => NayonTraffic.CarabaoCart(v));
                case HazardKind.Chickens: return Get("ev_chickens" + v, () => NayonTraffic.Chickens(v));
                case HazardKind.Videoke: return Get("ev_videoke" + v, () => NayonEvents.Videoke(v));
                case HazardKind.VideokeTent: return Get("ev_videoketent" + v, () => NayonEvents.VideokeTent(v));
                case HazardKind.Bayanihan: return Get("ev_bayanihan" + v, () => NayonEvents.Bayanihan(v));
                case HazardKind.BallKid: return Get("ev_ballkid" + v, () => NayonEvents.BallKid(v));
                case HazardKind.StreetHoop: return Get("ev_streethoop" + v, () => NayonEvents.StreetHoop(v));
                case HazardKind.Palay: return Get("ev_palay" + v, () => NayonEvents.Palay(v));
            }
            return Get("cone", VehicleBuilder.Cone);
        }

        /// <summary>Sa Aming Nayon's farm trucks (fruit and vegetables, cattle, pigs, coconuts) drawn in place of the box trucks.</summary>
        public static Model FarmTruck(int variant)
        {
            int v = Mathf.Abs(variant) % NayonTraffic.FarmTruckVariants;
            return Get("farmtruck" + v, () => NayonTraffic.FarmTruck(v));
        }

        public static void WarmUpTraffic(bool farmTrucks = false)
        {
            foreach (HazardKind k in System.Enum.GetValues(typeof(HazardKind)))
                for (int v = 0; v < VariantCount(k); v++) Hazard(k, v);
            if (farmTrucks) for (int v = 0; v < NayonTraffic.FarmTruckVariants; v++) FarmTruck(v);
            Coin();
            Wheel();
            for (int i = 0; i < PropBuilder.PersonVariants; i++) { Person(i); SeatedPerson(i); }
            foreach (RiderKind k in System.Enum.GetValues(typeof(RiderKind))) if (k != RiderKind.Regular) { Rider(k, true); Rider(k, false); }
        }

        public static void WarmUpScenery(EnvironmentKind env = EnvironmentKind.Manila)
        {
            if (!Environments.SlicedScenery(env)) for (int i = 0; i < VariantsFor(env); i++) Chunk(env, i);
            foreach (PowerUpKind k in System.Enum.GetValues(typeof(PowerUpKind))) PowerUp(k);
            Shed();
            StopArrow(true);
            StopArrow(false);
            StopArrowCb(true);
            StopArrowCb(false);
        }
    }
}
