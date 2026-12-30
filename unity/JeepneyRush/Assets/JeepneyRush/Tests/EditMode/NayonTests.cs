using System;
using System.Collections.Generic;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>Sa Aming Nayon: the farm-to-market road in the far provinces (an ordinary, free route).</summary>
    public class NayonTests
    {
        private const EnvironmentKind Nayon = EnvironmentKind.Nayon;

        private sealed class Sink : ISpawnSink
        {
            public IReadOnlyList<int> PlayerLanes { get; } = new[] { 1 };
            public readonly List<(HazardKind kind, int lane, float z, float speed)> Hazards = new List<(HazardKind, int, float, float)>();
            /// <summary>Where each hazard was placed, as world distance (set <see cref="Now"/> before each update).</summary>
            public readonly List<(HazardKind kind, int lane, float w, float speed)> Placed = new List<(HazardKind, int, float, float)>();
            public float Now;
            public readonly List<PassengerStop> Stops = new List<PassengerStop>();
            public readonly List<GasStation> Stations = new List<GasStation>();
            public readonly List<PabiliStop> Pabili = new List<PabiliStop>();
            public int Intersections;
            public void CollectBlockers(List<PredictBlocker> output) { }
            public void SpawnHazard(HazardKind kind, int lane, float z, float speed, bool solid) { Hazards.Add((kind, lane, z, speed)); Placed.Add((kind, lane, Now - z, speed)); }
            public void SpawnCoins(CoinFormation formation, int lane, int lane2, float z, int count, float spacing) { }
            public void SpawnStop(PassengerStop stop, float z) { Stops.Add(stop); stop.Resolved = true; } // driven past: the route plans more
            public void SpawnPowerUp(PowerUpKind kind, int lane, float z) { }
            public void SpawnGem(int lane, float z) { }
            public void SpawnParol(int lane, float z) { }
            public void SpawnPostcard(int lane, float z) { }
            public void SpawnFreeGas(int lane, float z, float litres) { }
            public void SpawnPabili(PabiliStop stall, float z) => Pabili.Add(stall);
            public void SpawnStation(GasStation station, float z) => Stations.Add(station);
            public void SpawnIntersection(Intersection intersection, float z) => Intersections++;
        }

        /// <summary>
        /// Like the game: everything placed stays on the road (moving at its own speed) and is reported
        /// back to the planner as a blocker until the jeepney has passed it.
        /// </summary>
        private sealed class LiveSink : ISpawnSink
        {
            public IReadOnlyList<int> PlayerLanes { get; } = new[] { 1 };
            public readonly List<(HazardKind kind, int lane, float w, float speed)> Placed = new List<(HazardKind, int, float, float)>();
            private readonly List<(HazardKind kind, int lane, float w, float speed, bool solid)> _live = new List<(HazardKind, int, float, float, bool)>();
            public float Now;
            public void Advance(float now, float dt)
            {
                Now = now;
                for (int i = _live.Count - 1; i >= 0; i--)
                {
                    var h = _live[i];
                    h.w += h.speed * dt;
                    if (h.w < now - 30f) _live.RemoveAt(i); else _live[i] = h;
                }
            }
            public void CollectBlockers(List<PredictBlocker> output)
            {
                foreach (var h in _live)
                {
                    if (HazardCatalog.IsDecor(h.kind)) continue;
                    var def = HazardCatalog.Get(h.kind);
                    output.Add(new PredictBlocker(h.lane, Now - h.w, def.HalfLength, h.speed, def.Soft && !h.solid));
                }
            }
            public void SpawnHazard(HazardKind kind, int lane, float z, float speed, bool solid) { Placed.Add((kind, lane, Now - z, speed)); _live.Add((kind, lane, Now - z, speed, solid)); }
            public void SpawnCoins(CoinFormation formation, int lane, int lane2, float z, int count, float spacing) { }
            public void SpawnStop(PassengerStop stop, float z) => stop.Resolved = true;
            public void SpawnPowerUp(PowerUpKind kind, int lane, float z) { }
            public void SpawnGem(int lane, float z) { }
            public void SpawnParol(int lane, float z) { }
            public void SpawnPostcard(int lane, float z) { }
            public void SpawnFreeGas(int lane, float z, float litres) { }
            public void SpawnPabili(PabiliStop stall, float z) { }
            public void SpawnStation(GasStation station, float z) { }
            public void SpawnIntersection(Intersection intersection, float z) { }
        }

        /// <summary>A run planned the way the game plans it: its weather and jam plans, live traffic reported back.</summary>
        private static (SpawnDirector d, LiveSink sink) GameRun(int seed, float metres)
        {
            var sink = new LiveSink();
            var cfg = Environments.ApplyLanes(new BalanceConfig(), Nayon);
            var route = new PassengerRoute(cfg, new GameRandom(seed), StopNames.ForEnvironment(Nayon));
            var d = new SpawnDirector(cfg, new GameRandom(seed ^ 0x2D1E), sink, route, Nayon, new WeatherSchedule(seed, Nayon).WetnessAt, new JamSchedule(seed, Nayon).At);
            // the game's clock: day from 11:00, night after ~2.5 minutes (events fit now and ~12 s ahead)
            float t = 0f;
            d.IsNight = () => DayNight.IsNightFor(t) || DayNight.IsNightFor(t + 12f);
            for (float dist = 0; dist < metres; dist += 5f)
            {
                float v = cfg.SpeedAt(dist), dt = 5f / Math.Max(1f, v);
                sink.Advance(dist, dt);
                d.Update(dist, v);
                t += dt;
            }
            return (d, sink);
        }

        private static (SpawnDirector d, Sink sink, BalanceConfig cfg) Run(EnvironmentKind env, int seed, float km, Func<float, float> wet = null, Func<bool> night = null)
        {
            var sink = new Sink();
            var cfg = Environments.ApplyLanes(new BalanceConfig(), env);
            var rng = new GameRandom(seed);
            var route = new PassengerRoute(cfg, rng, StopNames.ForEnvironment(env));
            var d = wet == null ? new SpawnDirector(cfg, rng, sink, route, env) : new SpawnDirector(cfg, rng, sink, route, env, wet);
            d.IsNight = night;
            for (float dist = 0; dist < km * 1000f; dist += 5f) { sink.Now = dist; d.Update(dist, cfg.SpeedAt(dist)); }
            return (d, sink, cfg);
        }

        [Test]
        public void AnOrdinaryTwoLaneDirtRouteWithItsOwnStops()
        {
            Assert.AreEqual(12, (int)Nayon, "appended after Bicol: saves and the server store the number");
            var def = Environments.Get(Nayon);
            Assert.AreEqual("Sa Aming Nayon", def.Name);
            Assert.Greater(def.UnlockDistance, 0f);
            Assert.IsFalse(RoutePass.Premium(Nayon), "an ordinary route: unlocked by distance alone, no ads");
            Assert.IsTrue(RoutePass.HasPass(new SaveData(), Nayon));
            Assert.IsTrue(RoutePass.Playable(new SaveData { bestDistance = def.UnlockDistance }, Nayon));
            Assert.IsFalse(RoutePass.Playable(new SaveData { bestDistance = def.UnlockDistance - 1 }, Nayon));
            foreach (var env in new[] { EnvironmentKind.Intramuros, EnvironmentKind.Ilocos, EnvironmentKind.Quiapo, EnvironmentKind.Bicol })
                Assert.IsTrue(RoutePass.Premium(env), env + " stays premium");
            Assert.AreEqual(2, Environments.LaneCount(Nayon));
            Assert.IsTrue(Environments.TwoWay(Nayon));
            Assert.IsFalse(Environments.Paved(Nayon));
            Assert.AreEqual("road_nayon", Environments.RoadTexture(Nayon));
            Assert.IsFalse(Environments.Intersections(Nayon), "no traffic lights in the barrio");
            Assert.IsFalse(Environments.Humps(Nayon));
            Assert.Greater(Environments.Roughness(Nayon), 0f, "gravel jolts");
            var stops = StopNames.ForEnvironment(Nayon);
            Assert.AreEqual(12, stops.Count);
            foreach (int i in stops)
            {
                Assert.LessOrEqual(StopNames.All[i].Length, 14, "fits the sign and the barker's bubble");
                StringAssert.StartsWith("stop_nayon_", StopNames.SignTexture(i));
            }
            Assert.AreEqual(StopNames.AtlasColumns * StopNames.AtlasRows, StopNames.All.Length);
            Assert.AreEqual(4, Album.PerRoute);
            Assert.AreEqual("Daang Baryo", Album.Name(Album.Card(Nayon, 0)));
            Assert.IsTrue(Album.Valid(Album.Card(Nayon, 3), (int)Nayon, Album.MinDistance));
            Assert.IsTrue(Sabit.Allowed(Nayon), "riders hang on the back on the barrio road");
        }

        [Test]
        public void ACareerShiftOnTheBarrioRoad()
        {
            int idx = Career.IndexOf("c3s6");
            Assert.GreaterOrEqual(idx, 0);
            var s = Career.Shifts[idx];
            Assert.AreEqual(Nayon, s.Env);
            Assert.AreEqual(24, idx, "appended: indexes never move");
            var names = new List<string>();
            foreach (int i in StopNames.ForEnvironment(Nayon)) names.Add(StopNames.All[i]);
            CollectionAssert.Contains(names, s.From);
            CollectionAssert.Contains(names, s.To);
        }

        [Test]
        public void SectionsAndSpillwaysSitOnSceneryEdges()
        {
            Assert.IsTrue(RouteSections.Has(Nayon));
            CollectionAssert.AreEqual(new[] { RouteSection.Barrio, RouteSection.Bukid, RouteSection.Spillway, RouteSection.Bridge }, RouteSections.Sections(Nayon));
            float w = 0f;
            int spillways = 0;
            for (int k = 0; k < 60; k++)
            {
                float b = RouteSections.NextBorder(Nayon, w);
                if (b <= w || b > 100000f) break;
                Assert.AreEqual(0f, ((b + RouteSections.GridShift) % SceneryBuilder.ChunkLength + SceneryBuilder.ChunkLength) % SceneryBuilder.ChunkLength, 1e-3f, $"border at {b}");
                if (RouteSections.At(Nayon, b + 1f) == RouteSection.Spillway) spillways++;
                w = b + 0.5f;
            }
            Assert.Greater(spillways, 2);
            Assert.AreEqual(RouteSection.Spillway, RouteSections.At(Nayon, RouteSections.SpillwayFirst + 1f));
            Assert.IsTrue(RouteSections.OnSpillway(Nayon, RouteSections.SpillwayFirst + RouteSections.SpillwayLength / 2));
            Assert.IsFalse(RouteSections.OnSpillway(Nayon, RouteSections.SpillwayFirst + 2f), "the slab starts a little way into the river");
            Assert.AreEqual(RouteSections.SpillwayFirst + RouteSections.SpillwayPeriod, RouteSections.NextSpillway(RouteSections.SpillwayFirst + 1f), 1e-3f);
            Assert.IsFalse(RouteSections.IsSpillway(EnvironmentKind.Provincial, RouteSections.SpillwayFirst + 1f));
            Assert.IsFalse(RouteSections.IsLahar(Nayon, RouteSections.LaharFirst + 1f));
            // every pool entry builds scenery
            for (int v = 0; v < RouteSections.Variants(Nayon); v++)
                Assert.Greater(SceneryProvinces.ChunkVariant(Nayon, v).SubmeshKeys.Count, 0, "variant " + v);
        }

        [Test]
        public void NoBusesOrCarsOnlyMotorbikesTricyclesTrucksAndCarabaos()
        {
            var w = Environments.TrafficWeights(Nayon);
            Assert.AreEqual(0f, w[0], "no sedans");
            Assert.AreEqual(0f, w[4], "no buses");
            Assert.Greater(w[3], w[1]);
            Assert.Less(Environments.TrafficDensity(Nayon), Environments.TrafficDensity(EnvironmentKind.Provincial), "less traffic than the provincial highway");
            for (int seed = 1; seed <= 6; seed++)
            {
                var (_, sink, _) = Run(Nayon, seed, 6f, x => seed % 2 == 0 ? 0.7f : 0f);
                foreach (var h in sink.Hazards)
                {
                    Assert.AreNotEqual(HazardKind.Bus, h.kind, "seed " + seed);
                    Assert.AreNotEqual(HazardKind.Sedan, h.kind, "seed " + seed);
                    Assert.AreNotEqual(HazardKind.ParkedSedan, h.kind, "seed " + seed);
                    Assert.AreNotEqual(HazardKind.SpeedHump, h.kind, "seed " + seed);
                    Assert.AreNotEqual(HazardKind.FloodWide, h.kind, "the spillway never spawns a flood hazard (speed only)");
                }
                Assert.AreEqual(0, sink.Intersections);
            }
            var (_, wet, _) = Run(Nayon, 3, 8f, x => 0.8f);
            Assert.IsTrue(wet.Hazards.Exists(h => h.kind == HazardKind.MudPatch), "mud after rain");
            int carabaos = 0;
            for (int seed = 1; seed <= 6; seed++) carabaos += Run(Nayon, seed, 6f).sink.Hazards.FindAll(h => h.kind == HazardKind.Carabao).Count;
            Assert.Greater(carabaos, 0, "carabaos on the road");
        }

        [Test]
        public void StopsAndFuelStopsNeverLandOnARiverCrossing()
        {
            foreach (var env in new[] { Nayon, EnvironmentKind.Bicol })
                for (int seed = 1; seed <= 6; seed++)
                {
                    var (_, sink, cfg) = Run(env, seed, 9f);
                    Assert.Greater(sink.Stops.Count, 5);
                    foreach (var s in sink.Stops)
                        Assert.IsFalse(RouteSections.TouchesCrossing(env, s.At - cfg.stopZoneLength / 2, s.At + cfg.stopZoneLength / 2), $"{env} seed {seed}: stop at {s.At}");
                    foreach (var st in sink.Stations)
                        Assert.IsFalse(RouteSections.TouchesCrossing(env, st.At - cfg.stationZoneLength / 2, st.At + cfg.stationZoneLength / 2), $"{env} seed {seed}: fuel stop at {st.At}");
                    foreach (var p in sink.Pabili)
                        Assert.IsFalse(RouteSections.TouchesCrossing(env, p.At - PabiliRules.ZoneLength / 2, p.At + PabiliRules.ZoneLength / 2), $"{env} seed {seed}: PABILI at {p.At}");
                }
        }

        [Test]
        public void BarrioStallsSellSumanAndBuko()
        {
            Assert.IsTrue(PabiliRules.Has(Nayon));
            float barrio = 10f, bukid = 700f;
            Assert.AreEqual(RouteSection.Barrio, RouteSections.At(Nayon, barrio));
            Assert.AreEqual(RouteSection.Bukid, RouteSections.At(Nayon, bukid));
            Assert.AreEqual("SUMAN", PabiliRules.Item(Nayon, barrio));
            Assert.AreEqual("BUKO", PabiliRules.Item(Nayon, bukid));
            Assert.AreEqual("", PabiliRules.Item(Nayon, RouteSections.SpillwayFirst + 40f), "no stall in the river");
            var (_, sink, _) = Run(Nayon, 5, 8f);
            Assert.Greater(sink.Pabili.Count, 0);
            foreach (var p in sink.Pabili) Assert.That(p.Item, Is.EqualTo("SUMAN").Or.EqualTo("BUKO"));
        }

        [Test]
        public void SpillwayIsSpeedOnlyAndMudOnlyWeakensBrakes()
        {
            float cruise = 14f;
            Assert.IsFalse(RouteRules.SpillwayTooFast(cruise * 0.5f, cruise));
            Assert.IsTrue(RouteRules.SpillwayTooFast(cruise * 0.8f, cruise));
            Assert.IsTrue(RouteRules.SpillwayTooFast(cruise * 0.5f, cruise, flooded: true), "slower still after heavy rain");
            Assert.IsFalse(RouteRules.SpillwayTooFast(2.5f, cruise, true), "a crawl is always fine");
            Assert.IsFalse(RouteRules.SpillwayFlooded(0.2f));
            Assert.IsTrue(RouteRules.SpillwayFlooded(0.9f));
            Assert.Less(RouteRules.SpillwayFloodKeep, RouteRules.SpillwaySplashKeep);
            Assert.AreEqual(1f, RouteRules.MudBrakeGrip(Nayon, 0f));
            Assert.AreEqual(1f - RouteRules.MudBrakeLoss, RouteRules.MudBrakeGrip(Nayon, 1f), 1e-4f);
            Assert.AreEqual(1f, RouteRules.MudBrakeGrip(EnvironmentKind.Provincial, 1f), "only the dirt road turns to mud");
        }

        [Test]
        public void StopAndFuelPropsBuild()
        {
            Assert.Greater(SceneryNayon.BambooShed().SubmeshKeys.Count, 0);
            Assert.Greater(SceneryNayon.StopSpot(3.1f, 10f).SubmeshKeys.Count, 0);
            Assert.Greater(SceneryNayon.BottleGasStore(1.8f, 14f).SubmeshKeys.Count, 0);
            Assert.Greater(SceneryNayon.BottleGasSpot(1.8f, 3.1f, 14f).SubmeshKeys.Count, 0);
            Assert.Greater(RouteProps.PabiliStall("SUMAN").SubmeshKeys.Count, 0);
            Assert.Greater(RouteProps.PabiliStall("BUKO").SubmeshKeys.Count, 0);
        }

        [Test]
        public void BarangayTanodsRunTheCheckpointsNotThePolice()
        {
            Assert.AreEqual(EnforcerKind.Tanod, Enforcers.For(Nayon));
            Assert.AreEqual("BARANGAY CHECKPOINT", Enforcers.Checkpoint(Enforcers.For(Nayon)));
            Assert.AreEqual(EnforcerKind.Police, Enforcers.For(EnvironmentKind.Provincial), "the highway keeps its police checkpoint");
        }

        [Test]
        public void TheRoadDipsDownToTheRiverAndTheShouldersOpenOverTheWater()
        {
            float s0 = RouteSections.SpillwayFirst + RouteSections.SpillwayPeriod * 2, s1 = s0 + RouteSections.SpillwayLength;
            for (float w = s0; w <= s1; w += 5f)
            {
                Assert.AreEqual(RouteSections.SpillwayDepth, RouteSections.SpillwayDip(Nayon, w), 1e-4f, "flat bottom across the crossing (level river) at " + w);
                Assert.AreEqual(RouteSections.RiverCutDepth, RouteSections.RiverCut(w), 1e-4f);
            }
            Assert.AreEqual(0f, RouteSections.SpillwayDip(Nayon, s0 - RouteSections.SpillwayRamp - 1f));
            Assert.AreEqual(0f, RouteSections.SpillwayDip(Nayon, s1 + RouteSections.SpillwayRamp + 1f));
            Assert.AreEqual(0f, RouteSections.RiverCut(s0 - 4f), "the ground is only cut beside the river");
            Assert.AreEqual(0f, RouteSections.SpillwayDip(EnvironmentKind.Provincial, s0 + 30f), "other routes never dip");
            // the dip is in the road shape: the crossing sits below the road just before it
            for (int seed = 1; seed <= 200; seed++)
            {
                var shape = new RoadShape(seed, Nayon);
                for (float w = s0 - 80f; w < s1 + 80f; w += 0.5f) Assert.Less(Math.Abs(shape.Slope(w)), RoadShape.MaxGrade(Nayon), "grade at " + w + ", seed " + seed);
            }
        }

        [Test]
        public void TheSlabIsRockyAndTheRiverRuns()
        {
            Assert.Greater(RouteRules.SpillwayBump(10f, 10f), RouteRules.SpillwayBump(2f, 10f), "slower = gentler jolts");
            Assert.LessOrEqual(RouteRules.SpillwayBump(30f, 10f), 0.1f);
            Assert.Greater(RouteRules.RiverFlowSpeed, 0f);
            var keys = new HashSet<string>();
            for (int v = 0; v < RouteSections.Variants(Nayon); v++)
                if (RouteSections.Canonical(Nayon, v) == v) keys.UnionWith(SceneryProvinces.ChunkVariant(Nayon, v).SubmeshKeys);
            Assert.IsTrue(keys.Contains("tex:river_flow") && keys.Contains("tex:spillway_flow"), "running water on the spillway: " + string.Join(",", keys));
        }

        [Test]
        public void CarabaoCartsChickensAndDogsOnTheBarrioRoad()
        {
            Assert.IsTrue(HazardCatalog.IsMoving(HazardKind.CarabaoCart), "the cart rolls slowly");
            Assert.Less(HazardCatalog.Get(HazardKind.CarabaoCart).MaxSpeed, HazardCatalog.Get(HazardKind.Kalesa).MaxSpeed, "slower than a kalesa");
            Assert.IsTrue(HazardCatalog.StepsAsideOnHorn(HazardKind.CarabaoCart));
            Assert.IsTrue(HazardCatalog.IsSoft(HazardKind.Chickens), "chickens flap clear: a scare, not a crash");
            Assert.AreEqual(RoadEventKind.Chickens, RoadEvents.EventOf(HazardKind.Chickens));
            Assert.AreEqual(RoadEventKind.CarabaoCart, RoadEvents.EventOf(HazardKind.CarabaoCart));
            Assert.IsNotEmpty(RoadEvents.Warning(RoadEventKind.Chickens));
            Assert.IsNotEmpty(RoadEvents.Warning(RoadEventKind.CarabaoCart));
            int carts = 0, chickens = 0, dogs = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var (_, sink, cfg) = Run(Nayon, seed, 6f);
                foreach (var h in sink.Hazards)
                {
                    if (h.kind == HazardKind.CarabaoCart) { carts++; Assert.Greater(h.speed, 0f, "carts move"); Assert.AreEqual(cfg.laneCount - 1, h.lane, "carts keep to the jeepney's side"); }
                    if (h.kind == HazardKind.Chickens) chickens++;
                    if (h.kind == HazardKind.StrayDog) dogs++;
                }
            }
            Assert.Greater(carts, 3, "carabao carts bringing produce to the bayan");
            Assert.Greater(chickens, 3, "chickens crossing the road");
            Assert.Greater(dogs, 0, "dogs on the road");
            for (int v = 0; v < 3; v++)
            {
                Assert.Greater(NayonTraffic.CarabaoCart(v).Positions.Count, 0);
                Assert.Greater(NayonTraffic.Chickens(v).Positions.Count, 0);
            }
        }

        [Test]
        public void FarmTrucksFitTheTruckFootprint()
        {
            var def = HazardCatalog.Get(HazardKind.Truck);
            for (int v = 0; v < NayonTraffic.FarmTruckVariants; v++)
            {
                var (min, max) = NayonTraffic.FarmTruck(v).Bounds();
                Assert.LessOrEqual(Math.Max(-min.X, max.X), def.HalfWidth + 0.1f, "width, variant " + v);
                Assert.LessOrEqual(Math.Max(-min.Z, max.Z), def.HalfLength + 0.1f, "length, variant " + v);
            }
        }

        [Test]
        public void KitesFlyOverTheFieldsNotTheRoad()
        {
            var b = new MeshBuilder();
            var rng = new GameRandom(3);
            for (int i = 0; i < 20; i++) NayonTraffic.KiteKids(b, rng, (i % 2 == 0 ? -1 : 1) * 10.5f, 0, i % 2 == 0 ? -1 : 1, 0.2f);
            foreach (var p in b.Data.Positions) Assert.Greater(Math.Abs(p.X), SceneryBuilder.RoadHalfWidth, "nothing over the lanes");
        }

        [Test]
        public void BrakingInAPabiliBoxAlwaysStopsInsideIt()
        {
            // same rule as a PARA box: from any speed, holding BRAKE from the moment the jeepney touches
            // the stall's box stops it before the box's far line
            var cfg = new BalanceConfig();
            float len = PabiliRules.ZoneLength;
            foreach (float v0 in new[] { 4f, 8f, 12f, 18f, 24f })
            {
                float zoneZ = len / 2f + cfg.playerHalfLength + cfg.zoneSlack - 0.01f; // just touching the near edge
                Assert.IsTrue(StopRules.InZone(zoneZ, 0f, 0f, cfg, len));
                float v = v0;
                for (int i = 0; i < 2000 && v > 0f; i++)
                {
                    float dt = 1f / 60f;
                    float decel = StopRules.AssistDecel(v, zoneZ, len, cfg);
                    float nv = float.IsPositiveInfinity(decel) ? 0f : Math.Max(0f, v - decel * dt);
                    zoneZ -= (v + nv) / 2f * dt;
                    v = nv;
                }
                Assert.AreEqual(0f, v, "stopped from " + v0);
                Assert.GreaterOrEqual(StopRules.FarLineDistance(zoneZ, len, cfg), -0.05f, "front bumper stays inside the PABILI box from " + v0 + " m/s");
                Assert.IsTrue(StopRules.InZone(zoneZ, 0f, 0f, cfg, len), "and the stall counts it");
            }
        }
            // ------------------------------------------------------------------ the five Sa Aming Nayon obstacles

        [Test]
        public void TheWoodenBridgeSitsBetweenTheSpillwaysOnSceneryEdges()
        {
            float b = RouteSections.BridgeFirst;
            for (int k = 0; k < 20; k++, b += RouteSections.BridgePeriod)
            {
                Assert.AreEqual(0f, ((b + RouteSections.GridShift) % SceneryBuilder.ChunkLength + SceneryBuilder.ChunkLength) % SceneryBuilder.ChunkLength, 1e-3f, $"bridge at {b} starts on a slice edge");
                Assert.AreEqual(RouteSection.Bridge, RouteSections.At(Nayon, b + 1f));
                Assert.AreEqual(RouteSection.Bridge, RouteSections.At(Nayon, b + RouteSections.BridgeLength - 1f));
                Assert.AreNotEqual(RouteSection.Bridge, RouteSections.At(Nayon, b + RouteSections.BridgeLength + 1f));
                Assert.AreNotEqual(RouteSection.Bridge, RouteSections.At(Nayon, b - 1f));
                // never on, or near, a spillway (its slab, its ramps, its river) and never touches the river cut
                for (float w = b - 60f; w < b + RouteSections.BridgeLength + 60f; w += 1f)
                {
                    Assert.IsFalse(RouteSections.IsSpillway(Nayon, w), $"spillway at {w} next to the bridge at {b}");
                    Assert.AreEqual(0f, RouteSections.RiverCut(w), 1e-4f, $"river cut at {w}");
                }
                Assert.IsTrue(RouteSections.OnDeck(Nayon, b + 20f));
                Assert.IsFalse(RouteSections.OnDeck(Nayon, b + RouteSections.DeckFrom - 0.5f));
                Assert.IsTrue(RouteSections.TouchesCrossing(Nayon, b + 15f, b + 25f), "no stop or stall on the bridge");
                Assert.AreEqual(b, RouteSections.NextBridge(b - 100f), 1e-3f);
                Assert.AreEqual(b, RouteSections.CurrentOrNextBridge(b + 20f), 1e-3f);
                // the ravine: flat road at the deck ends, full depth under the deck
                Assert.AreEqual(0f, RouteSections.RavineCut(b + RouteSections.DeckFrom - 0.1f), 1e-4f);
                Assert.AreEqual(0f, RouteSections.RavineCut(b + RouteSections.DeckTo + 0.1f), 1e-4f);
                Assert.AreEqual(RouteSections.RavineDepth, RouteSections.RavineCut(b + 20f), 1e-3f);
            }
            Assert.IsFalse(RouteSections.IsBridge(EnvironmentKind.Provincial, RouteSections.BridgeFirst + 1f), "Sa Aming Nayon only");
            Assert.AreEqual(2, RouteSections.Pool(RouteSection.Bridge), "timber rails and rusty steel rails");
            Assert.Less(RouteSections.DeckHalfWidth, SceneryBuilder.RoadHalfWidth);
            Assert.Greater(RouteSections.DeckHalfWidth, 1.8f + 0.85f + 0.4f, "both lanes fit on the deck");
        }

        [Test]
        public void BothBridgeDesignsBuildTheirRailsAndDeck()
        {
            var timber = new MeshBuilder();
            SceneryNayon.Bridge(timber, new GameRandom(3), false);
            var steel = new MeshBuilder();
            SceneryNayon.Bridge(steel, new GameRandom(3), true);
            Assert.Greater(timber.Data.Positions.Count, 2000);
            Assert.Greater(steel.Data.Positions.Count, 2000);
            Assert.AreNotEqual(timber.Data.Positions.Count, steel.Data.Positions.Count, "two different rail designs");
            CollectionAssert.Contains(timber.Data.SubmeshKeys, "tex:bridge_sign");
            CollectionAssert.Contains(timber.Data.SubmeshKeys, "tex:river_flow");
            // nothing but the flat deck stands on the lanes (|x| < 3.3, above the road)
            foreach (var m in new[] { timber.Data, steel.Data })
            {
                for (int i = 0; i < m.Positions.Count; i++)
                {
                    var p = m.Positions[i];
                    if (Math.Abs(p.X) < 3.0f && p.Z > -14f && p.Z < 14f) Assert.Less(p.Y, 0.25f, $"something tall on the deck at {p}");
                }
            }
        }

        [Test]
        public void BridgeRulesAreSpeedAndBrakingOnly()
        {
            Assert.IsFalse(RouteRules.BridgeTooFast(20f));
            Assert.IsFalse(RouteRules.BridgeTooFast(RouteRules.BridgeLimitKmh + RouteRules.BridgeToleranceKmh));
            Assert.IsTrue(RouteRules.BridgeTooFast(30f));
            float cruise = 60f / 3.6f;
            Assert.Less(Speedometer.Kmh(cruise * RouteRules.BridgeSpeedFactor(cruise)), RouteRules.BridgeLimitKmh, "the jeepney eases under the limit by itself");
            Assert.AreEqual(1f, RouteRules.BridgeSpeedFactor(2f), 1e-4f, "never speeds you up");
            Assert.AreEqual(1f, RouteRules.BridgeBrakeGrip(0f), 1e-4f);
            Assert.Less(RouteRules.BridgeBrakeGrip(1f), 1f, "wet planks are slippery");
            Assert.Greater(RouteRules.BridgeBrakeGrip(1f), 0.5f, "but the brakes still work");
            Assert.Greater(RouteRules.BridgeClatter(40f), RouteRules.BridgeClatter(10f));
            Assert.Less(RouteRules.BridgeClatter(80f), 0.1f, "a rattle, not a crash");
        }

        [Test]
        public void NothingParkedNearTheBridgeAndOncomingTrafficMeetsYouThere()
        {
            int oncoming = 0, bridges = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var (d, sink, cfg) = Run(Nayon, seed, 8f);
                foreach (var h in sink.Placed)
                {
                    if (Math.Abs(h.speed) > 0.01f || HazardCatalog.IsDecor(h.kind)) continue;
                    var def = HazardCatalog.Get(h.kind);
                    Assert.IsFalse(RouteSections.NearBridge(Nayon, h.w, def.HalfLength), $"{h.kind} parked at {h.w}, near a bridge");
                }
                oncoming += d.BridgeOncomingPlaced;
                for (float b = RouteSections.BridgeFirst; b < 8000f - 200f; b += RouteSections.BridgePeriod) bridges++;
            }
            Assert.Greater(oncoming, bridges / 3, "something oncoming usually meets you at the bridge, so you wait your turn");
        }

        [Test]
        public void NobodyStandsOnTheSpillwaysOrTheBridge()
        {
            // the zones: each spillway with its banks, each bridge with its ravine and the approach where you wait
            for (float s0 = RouteSections.SpillwayFirst; s0 < 9000f; s0 += RouteSections.SpillwayPeriod)
                for (float w = s0 - 5f; w <= s0 + RouteSections.SpillwayLength + 5f; w += 1f) Assert.That(RouteSections.NoStanding(Nayon, w, 0f), $"spillway at {w}");
            for (float b = RouteSections.BridgeFirst; b < 9000f; b += RouteSections.BridgePeriod)
                for (float w = b + RouteSections.DeckFrom - RouteSections.BridgeWaitZone; w <= b + RouteSections.BridgeLength; w += 1f) Assert.That(RouteSections.NoStanding(Nayon, w, 0f), $"bridge at {w}");
            Assert.IsFalse(RouteSections.NoStanding(Nayon, 600f, 0f), "plain barrio road");
            Assert.IsFalse(RouteSections.NoStanding(Nayon, RouteSections.SpillwayFirst + 250f, 0f), "between a spillway and the bridge");
            Assert.IsFalse(RouteSections.NoStanding(EnvironmentKind.Provincial, RouteSections.SpillwayFirst + 40f, 0f), "only Sa Aming Nayon has them");
            // only motor traffic is ever placed there: no chickens, dogs, people, carts, palay or events
            int placed = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                var (_, sink, _) = Run(Nayon, seed, 8f);
                foreach (var h in sink.Placed)
                {
                    if (HazardCatalog.IsVehicle(h.kind)) continue;
                    placed++;
                    var def = HazardCatalog.Get(h.kind);
                    Assert.IsFalse(RouteSections.NoStanding(Nayon, h.w, def.HalfLength), $"seed {seed}: {h.kind} at {h.w}, on a river crossing");
                }
            }
            Assert.Greater(placed, 50, "the barrio still has its chickens, dogs, carts and events");
        }

        [Test]
        public void PalayDriesOnlyOnSunnyDaysAndNeverInTheRain()
        {
            int sunny = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                var (_, sink, _) = Run(Nayon, seed, 8f);
                foreach (var h in sink.Placed) if (h.kind == HazardKind.Palay) sunny++;
            }
            Assert.Greater(sunny, 2, "palay drying on the road on a sunny day");
            for (int seed = 1; seed <= 8; seed++)
            {
                var (_, wet, _) = Run(Nayon, seed, 8f, _ => 0.6f);
                foreach (var h in wet.Placed)
                {
                    Assert.AreNotEqual(HazardKind.Palay, h.kind, "never in the rain");
                    Assert.AreNotEqual(HazardKind.Videoke, h.kind, "the videoke party moves inside in the rain");
                    Assert.AreNotEqual(HazardKind.Bayanihan, h.kind, "nobody carries a house in the rain");
                }
                var (_, night, _) = Run(Nayon, seed, 8f, null, () => true);
                foreach (var h in night.Placed)
                {
                    Assert.AreNotEqual(HazardKind.Palay, h.kind, "never at night");
                    Assert.AreNotEqual(HazardKind.Bayanihan, h.kind);
                    Assert.AreNotEqual(HazardKind.BallKid, h.kind);
                }
            }
            // rain anywhere near: patchy weather a little way off still rules it out
            for (int seed = 1; seed <= 8; seed++)
            {
                var (_, sink, _) = Run(Nayon, seed, 8f, w => (int)(w / 400f) % 2 == 0 ? 0f : 0.5f);
                foreach (var h in sink.Placed)
                    if (h.kind == HazardKind.Palay)
                        for (float o = -150f; o <= 150f; o += 10f) Assert.AreEqual(0f, (int)((h.w + o) / 400f) % 2 == 0 ? 0f : 0.5f, $"palay at {h.w} with rain at {h.w + o}");
            }
        }

        [Test]
        public void TheVillageEventsHappenInTheBarrioAndByTheFields()
        {
            var seen = new HashSet<HazardKind>();
            for (int seed = 1; seed <= 8; seed++)
            {
                var (_, sink, cfg) = Run(Nayon, seed, 8f);
                foreach (var h in sink.Placed)
                {
                    seen.Add(h.kind);
                    var at = RouteSections.At(Nayon, h.w);
                    if (h.kind == HazardKind.Videoke || h.kind == HazardKind.Bayanihan || h.kind == HazardKind.BallKid || h.kind == HazardKind.Palay)
                        Assert.That(at == RouteSection.Barrio || at == RouteSection.Bukid, $"{h.kind} at {h.w} on the {at}");
                    if (h.kind == HazardKind.Videoke || h.kind == HazardKind.Bayanihan || h.kind == HazardKind.BallKid || h.kind == HazardKind.Palay)
                        Assert.AreEqual(cfg.laneCount - 1, h.lane, $"{h.kind} in the jeepney's own lane, never oncoming");
                }
            }
            foreach (var k in new[] { HazardKind.Videoke, HazardKind.VideokeTent, HazardKind.Bayanihan, HazardKind.BallKid, HazardKind.StreetHoop, HazardKind.Palay })
                Assert.IsTrue(seen.Contains(k), k + " shows up");
            // more videoke at night
            int day = 0, night = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                foreach (var h in Run(Nayon, seed, 8f).sink.Placed) if (h.kind == HazardKind.Videoke) day++;
                foreach (var h in Run(Nayon, seed, 8f, null, () => true).sink.Placed) if (h.kind == HazardKind.Videoke) night++;
            }
            Assert.Greater(night, day, "the videoke goes on into the night");
        }

        [Test]
        public void YouMeetTheVillageEventsInAnOrdinaryRun()
        {
            // planned the way the game plans it: weather and jam plans, the day/night clock, live traffic
            var village = new[] { HazardKind.Videoke, HazardKind.Bayanihan, HazardKind.BallKid, HazardKind.Palay };
            int allFour = 0, palayEarly = 0, chickens = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                var (d, sink) = GameRun(seed, 5000f);
                var seen = new HashSet<HazardKind>();
                float firstPalay = float.MaxValue;
                foreach (var h in sink.Placed)
                {
                    if (Array.IndexOf(village, h.kind) >= 0) seen.Add(h.kind);
                    if (h.kind == HazardKind.Palay) firstPalay = Math.Min(firstPalay, h.w);
                    if (h.kind == HazardKind.Chickens) chickens++;
                }
                Assert.GreaterOrEqual(seen.Count, 3, $"seed {seed}: only met {string.Join(", ", seen)} in 5 km");
                if (seen.Count == 4) allFour++;
                if (firstPalay < 2500f) palayEarly++;
                for (int i = 1; i < d.EventLog.Count; i++)
                    Assert.AreNotEqual(d.EventLog[i - 1], d.EventLog[i], $"seed {seed}: {d.EventLog[i]} twice running");
            }
            Assert.GreaterOrEqual(allFour, 10, "nearly every run shows all four within 5 km");
            Assert.GreaterOrEqual(palayEarly, 10, "palay drying shows up in the first daylight of nearly every run");
            Assert.LessOrEqual(chickens / 12f, 6f, "chickens now and then, not all over the road");
        }

        [Test]
        public void PeopleOnTheRoadAreNeverACrash()
        {
            foreach (var k in new[] { HazardKind.Videoke, HazardKind.Bayanihan, HazardKind.BallKid })
            {
                Assert.IsTrue(HazardCatalog.IsPeople(k));
                var r = RouteRules.People(k);
                Assert.Greater(r.Far, r.Near);
                Assert.Greater(r.ThanksScore, 0);
                Assert.IsNotEmpty(RoadEvents.Warning(RoadEvents.EventOf(k).Value));
            }
            Assert.IsTrue(RouteRules.People(HazardKind.Bayanihan).HornRude, "never honk at the bayanihan");
            Assert.IsFalse(RouteRules.People(HazardKind.Bayanihan).HornClears);
            Assert.IsTrue(RouteRules.People(HazardKind.Videoke).HornClears, "a toot and the dancers step back");
            Assert.IsTrue(RouteRules.People(HazardKind.BallKid).HornClears);
            Assert.IsTrue(RouteRules.People(HazardKind.Bayanihan).SlowEnough(0.5f, 15f), "stopped");
            Assert.IsFalse(RouteRules.People(HazardKind.Bayanihan).SlowEnough(6f, 15f), "slowing down is not enough: stop");
            Assert.IsTrue(RouteRules.People(HazardKind.Videoke).SlowEnough(6f, 15f), "slowing down is enough");
            Assert.IsTrue(HazardCatalog.IsSoft(HazardKind.Palay), "palay is driven over, never a crash");
            Assert.IsTrue(HazardCatalog.IsDecor(HazardKind.VideokeTent));
            Assert.IsTrue(HazardCatalog.IsDecor(HazardKind.StreetHoop));
        }

        [Test]
        public void TheVillageEventModelsBuild()
        {
            for (int v = 0; v < NayonEvents.VideokeVariants; v++) { Assert.Greater(NayonEvents.Videoke(v).Positions.Count, 0); Assert.Greater(NayonEvents.VideokeTent(v).Positions.Count, 0); }
            for (int v = 0; v < NayonEvents.BayanihanVariants; v++) Assert.Greater(NayonEvents.Bayanihan(v).Positions.Count, 0);
            for (int v = 0; v < NayonEvents.BallKidVariants; v++) Assert.Greater(NayonEvents.BallKid(v).Positions.Count, 0);
            for (int v = 0; v < NayonEvents.PalayVariants; v++) Assert.Greater(NayonEvents.Palay(v).Positions.Count, 0);
            Assert.Greater(NayonEvents.StreetHoop(0).Positions.Count, 0);
            // the decor stays off the lanes (tent and hoop on the roadside; the banderitas high overhead)
            foreach (var m in new[] { NayonEvents.VideokeTent(0), NayonEvents.VideokeTent(1), NayonEvents.StreetHoop(0), NayonEvents.StreetHoop(1) })
                for (int i = 0; i < m.Positions.Count; i++)
                {
                    var p = m.Positions[i];
                    // curb lane centre at local 0; lanes from -5.4 (far edge of the oncoming lane) to +1.8
                    if (p.X > -5.4f && p.X < 1.8f) Assert.Greater(p.Y, 4.2f, $"decor in the lanes at {p}");
                }
            // the palay spans the curb lane and the shoulder, but leaves the oncoming lane clear
            var (pmin, pmax) = NayonEvents.Palay(0).Bounds();
            Assert.Greater(pmin.X, -1.8f, "oncoming lane clear");
            Assert.Less(pmax.Y, 2.0f);
        }
    }
}
