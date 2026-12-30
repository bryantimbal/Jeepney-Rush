using System;
using System.Collections.Generic;
using System.Linq;
using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>LIBRENG GAS · Fuel Subsidy, and no stop or gas station on the San Juanico Bridge.</summary>
    public class FreeGasTests
    {
        private const EnvironmentKind Sl = EnvironmentKind.SamarLeyte;

        private sealed class Sink : ISpawnSink
        {
            public float Distance;
            public IReadOnlyList<int> PlayerLanes { get; } = new[] { 1 };
            public readonly List<(int lane, float w, float litres)> Gas = new List<(int, float, float)>();
            public readonly List<float> Stations = new List<float>();
            public readonly List<float> Stops = new List<float>();
            public void CollectBlockers(List<PredictBlocker> output) { }
            public void SpawnHazard(HazardKind kind, int lane, float z, float speed, bool solid) { }
            public void SpawnCoins(CoinFormation formation, int lane, int lane2, float z, int count, float spacing) { }
            public void SpawnStop(PassengerStop stop, float z) => Stops.Add(stop.At);
            public void SpawnPowerUp(PowerUpKind kind, int lane, float z) { }
            public void SpawnGem(int lane, float z) { }
            public void SpawnParol(int lane, float z) { }
            public void SpawnPostcard(int lane, float z) { }
            public void SpawnFreeGas(int lane, float z, float litres) => Gas.Add((lane, Distance - z, litres));
            public void SpawnPabili(PabiliStop stall, float z) { }
            public void SpawnStation(GasStation station, float z) => Stations.Add(station.At);
            public void SpawnIntersection(Intersection intersection, float z) { }
        }

        private static (SpawnDirector d, Sink sink, BalanceConfig cfg) Drive(EnvironmentKind env, int seed, float km)
        {
            var sink = new Sink();
            var cfg = Environments.ApplyLanes(new BalanceConfig(), env);
            var rng = new GameRandom(seed);
            var d = new SpawnDirector(cfg, rng, sink, new PassengerRoute(cfg, rng, StopNames.ForEnvironment(env)), env);
            for (float dist = 0; dist < km * 1000f; dist += 5f) { sink.Distance = dist; d.Update(dist, cfg.SpeedAt(dist)); }
            return (d, sink, cfg);
        }

        private static readonly int[] Seeds = { 3, 11, 23, 58, 777, 2026 };

        [Test]
        public void TwoFreeGasContainersFloatOverEverySanJuanicoCrossing()
        {
            foreach (int seed in Seeds)
            {
                var (_, sink, cfg) = Drive(Sl, seed, 12f);
                int crossings = 0;
                for (float w = 0; w < 11000f; w += 10f)
                    if (RouteSections.SanJuanicoU(Sl, w) >= 0f && RouteSections.SanJuanicoU(Sl, w - 10f) < 0f)
                    {
                        float start = w - RouteSections.SanJuanicoU(Sl, w), end = start + RouteSections.SjLength;
                        if (end > 11000f) break;
                        crossings++;
                        var onIt = sink.Gas.Where(g => g.w >= start && g.w < end).ToList();
                        Assert.AreEqual(2, onIt.Count, $"seed {seed}: two containers on the bridge at {start:0}");
                        foreach (var g in onIt)
                        {
                            Assert.IsTrue(RouteSections.OnSanJuanico(Sl, g.w), "over the water");
                            Assert.AreEqual(FreeGas.BridgeLitres, g.litres);
                        }
                        Assert.Greater(onIt[1].w - onIt[0].w, 300f, "spread across the bridge, not side by side");
                    }
                Assert.GreaterOrEqual(crossings, 2, "12 km of Samar-Leyte crosses the bridge at least twice");
                foreach (var g in sink.Gas)
                    Assert.AreNotEqual(Environments.OncomingLane, g.lane, "never in the oncoming lane");
            }
        }

        [Test]
        public void NoStopOrGasStationOnTheSanJuanicoBridge()
        {
            foreach (int seed in Seeds.Concat(new[] { 1, 2, 4, 5, 6, 7, 8, 9, 10, 12 }))
            {
                var (_, sink, cfg) = Drive(Sl, seed, 12f);
                Assert.GreaterOrEqual(sink.Stations.Count, 3, "stations still come (spaced out by the bridge)");
                foreach (float at in sink.Stations)
                    Assert.IsFalse(RouteSections.TouchesCrossing(Sl, at - cfg.stationZoneLength / 2, at + cfg.stationZoneLength / 2), $"seed {seed}: gas station at {at:0} on the bridge");
                foreach (float at in sink.Stops)
                    Assert.IsFalse(RouteSections.SanJuanicoU(Sl, at - cfg.stopZoneLength / 2) >= 0f || RouteSections.SanJuanicoU(Sl, at + cfg.stopZoneLength / 2) >= 0f, $"seed {seed}: PARA stop at {at:0} on the bridge");
            }
        }

        /// <summary>Fill up at every station, burn at a steady drive, pick up every container: the tank never runs dry.</summary>
        private static float LowestTank(Sink sink, BalanceConfig cfg, float km, bool withFreeGas, float burnFactor)
        {
            var events = new List<(float w, int kind, float litres)>();
            foreach (float s in sink.Stations) events.Add((s, 0, 0f));
            if (withFreeGas) foreach (var g in sink.Gas) events.Add((g.w, 1, g.litres));
            events.Sort((a, b) => a.w.CompareTo(b.w));
            float fuel = cfg.fuelCapacity, at = 0f, lowest = fuel, perMetre = cfg.fuelPerMetre * burnFactor;
            foreach (var e in events)
            {
                if (e.w > km * 1000f) break;
                fuel -= (e.w - at) * perMetre;
                lowest = Math.Min(lowest, fuel);
                at = e.w;
                fuel = e.kind == 0 ? cfg.fuelCapacity : Math.Min(cfg.fuelCapacity, fuel + e.litres);
            }
            return lowest;
        }

        [Test]
        public void FreeGasGetsYouAcrossSamarLeyteWithoutRunningDry()
        {
            foreach (int seed in Seeds)
            {
                var (_, sink, cfg) = Drive(Sl, seed, 14f);
                // the worst case: GAS held the whole way
                float burn = cfg.fuelGasFactor;
                float low = LowestTank(sink, cfg, 13f, true, burn);
                Console.WriteLine($"seed {seed}: lowest tank {low:0.0} L with free gas, {LowestTank(sink, cfg, 13f, false, burn):0.0} L without");
                Assert.Greater(low, 5f, $"seed {seed}: never runs dry on the long bridge stretch");
            }
        }

        [Test]
        public void SomeFreeGasBetweenStationsOnEveryRoute()
        {
            foreach (EnvironmentKind env in Enum.GetValues(typeof(EnvironmentKind)))
            {
                int gas = 0, gaps = 0;
                foreach (int seed in Seeds.Take(3))
                {
                    var (d, sink, cfg) = Drive(env, seed, 10f);
                    gaps += Math.Max(0, sink.Stations.Count - 1);
                    foreach (var g in sink.Gas)
                    {
                        if (g.litres != FreeGas.RoadLitres) continue;
                        gas++;
                        if (Environments.TwoWay(env)) Assert.AreNotEqual(Environments.OncomingLane, g.lane, $"{env}: never in the oncoming lane");
                        // about halfway between two stations, never at one
                        Assert.IsTrue(sink.Stations.All(s => Math.Abs(s - g.w) > 150f), $"{env}: free gas at {g.w:0} right by a station");
                    }
                    Assert.AreEqual(sink.Gas.Count, d.FreeGasPlaced);
                }
                Assert.Greater(gas, gaps * 0.35f, $"{env}: free gas in many station gaps ({gas} in {gaps})");
                Assert.LessOrEqual(gas, gaps + 3, $"{env}: at most about one per gap ({gas} in {gaps})");
            }
        }

        [Test]
        public void FreeGasIsPartOfTheRoadsSeedSoEveryoneGetsTheSameRoad()
        {
            var a = Drive(Sl, 99, 8f).sink.Gas.Select(g => (g.lane, (int)g.w)).ToList();
            var b = Drive(Sl, 99, 8f).sink.Gas.Select(g => (g.lane, (int)g.w)).ToList();
            CollectionAssert.AreEqual(a, b);
            Assert.Greater(a.Count, 3);
        }

        [Test]
        public void TopUpNeverOverfillsAndAFullTankGetsCoins()
        {
            Assert.AreEqual(25f, FreeGas.Added(40f, 100f, 25f));
            Assert.AreEqual(30f, FreeGas.BridgeLitres);
            Assert.AreEqual(15f, FreeGas.RoadLitres);
            Assert.AreEqual(10f, FreeGas.Added(90f, 100f, 25f), "only what fits");
            Assert.Less(FreeGas.Added(99.5f, 100f, 25f), FreeGas.FullBelow, "a full tank takes nothing: coins instead");
            Assert.Greater(FreeGas.FullTankCoins, 0);
            StringAssert.Contains("LIBRENG GAS", FreeGas.Label);
            StringAssert.Contains("Fuel Subsidy", FreeGas.Label);
        }
    }
}
