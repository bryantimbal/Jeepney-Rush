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
            public readonly List<PassengerStop> Stops = new List<PassengerStop>();
            public readonly List<GasStation> Stations = new List<GasStation>();
            public readonly List<PabiliStop> Pabili = new List<PabiliStop>();
            public int Intersections;
            public void CollectBlockers(List<PredictBlocker> output) { }
            public void SpawnHazard(HazardKind kind, int lane, float z, float speed, bool solid) => Hazards.Add((kind, lane, z, speed));
            public void SpawnCoins(CoinFormation formation, int lane, int lane2, float z, int count, float spacing) { }
            public void SpawnStop(PassengerStop stop, float z) { Stops.Add(stop); stop.Resolved = true; } // driven past: the route plans more
            public void SpawnPowerUp(PowerUpKind kind, int lane, float z) { }
            public void SpawnGem(int lane, float z) { }
            public void SpawnParol(int lane, float z) { }
            public void SpawnPostcard(int lane, float z) { }
            public void SpawnPabili(PabiliStop stall, float z) => Pabili.Add(stall);
            public void SpawnStation(GasStation station, float z) => Stations.Add(station);
            public void SpawnIntersection(Intersection intersection, float z) => Intersections++;
        }

        private static (SpawnDirector d, Sink sink, BalanceConfig cfg) Run(EnvironmentKind env, int seed, float km, Func<float, float> wet = null)
        {
            var sink = new Sink();
            var cfg = Environments.ApplyLanes(new BalanceConfig(), env);
            var rng = new GameRandom(seed);
            var route = new PassengerRoute(cfg, rng, StopNames.ForEnvironment(env));
            var d = wet == null ? new SpawnDirector(cfg, rng, sink, route, env) : new SpawnDirector(cfg, rng, sink, route, env, wet);
            for (float dist = 0; dist < km * 1000f; dist += 5f) d.Update(dist, cfg.SpeedAt(dist));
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
            Assert.AreEqual(Career.Shifts.Length - 1, idx, "appended: indexes never move");
            var names = new List<string>();
            foreach (int i in StopNames.ForEnvironment(Nayon)) names.Add(StopNames.All[i]);
            CollectionAssert.Contains(names, s.From);
            CollectionAssert.Contains(names, s.To);
        }

        [Test]
        public void SectionsAndSpillwaysSitOnSceneryEdges()
        {
            Assert.IsTrue(RouteSections.Has(Nayon));
            CollectionAssert.AreEqual(new[] { RouteSection.Barrio, RouteSection.Bukid, RouteSection.Spillway }, RouteSections.Sections(Nayon));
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
    }
}
