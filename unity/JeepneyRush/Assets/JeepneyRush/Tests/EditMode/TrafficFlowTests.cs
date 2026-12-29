using System;
using System.Collections.Generic;
using System.Linq;
using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class TrafficFlowTests
    {
        private static TrafficFlow.Car Car(int lane, float pos, float speed, float half = 2.3f, bool moves = true) =>
            new TrafficFlow.Car { Lane = lane, Lane2 = -1, Pos = pos, HalfLength = half, Speed = speed, Drive = speed, Blocks = true, Moves = moves };

        /// <summary>Moves everything for <paramref name="seconds"/> with the game's per-frame step.</summary>
        private static int Run(TrafficFlow.Car[] cars, float seconds, float holdLine = float.NaN)
        {
            int waiting = -1;
            for (float t = 0; t < seconds; t += 1f / 30f)
            {
                waiting = TrafficFlow.Step(cars, cars.Length, 1f / 30f, holdLine);
                for (int i = 0; i < cars.Length; i++) cars[i].Pos += cars[i].Drive / 30f;
            }
            return waiting;
        }

        private static float Gap(TrafficFlow.Car back, TrafficFlow.Car front) => front.Pos - back.Pos - back.HalfLength - front.HalfLength;

        [Test]
        public void AFasterCarSlowsDownBehindASlowerOneAndKeepsItsGap()
        {
            var cars = new[] { Car(1, 0f, 12f), Car(1, 40f, 5f) };
            Run(cars, 30f);
            Assert.AreEqual(5f, cars[0].Drive, 0.3f, "takes the slower car's pace");
            Assert.Greater(Gap(cars[0], cars[1]), TrafficFlow.MinGap - 0.3f, "never drives into it");
        }

        [Test]
        public void ACarStopsBehindAnObstacleAndOnlyDrivesOnWhenItIsGone()
        {
            var cars = new[] { Car(1, 0f, 10f), Car(1, 50f, 0f, 0.6f, moves: false) };
            Run(cars, 20f);
            Assert.AreEqual(0f, cars[0].Drive, 0.01f, "stopped behind the cone");
            float g = Gap(cars[0], cars[1]);
            Assert.That(g, Is.InRange(TrafficFlow.MinGap - 0.5f, TrafficFlow.MinGap + 1.5f));
            cars[1].Blocks = false; // the obstacle is gone (knocked aside)
            Run(cars, 6f);
            Assert.AreEqual(10f, cars[0].Drive, 0.01f, "drives on at its own speed");
        }

        [Test]
        public void OncomingTrafficQueuesToo_AndOtherLanesDontMatter()
        {
            var cars = new[] { Car(0, 80f, -9f), Car(0, 20f, 0f, 1.6f, moves: false), Car(1, 40f, 0f, 1.6f, moves: false) };
            Run(cars, 20f);
            Assert.AreEqual(0f, cars[0].Drive, 0.01f, "the oncoming car waits behind the obstacle in its lane");
            Assert.Greater(cars[0].Pos - cars[0].HalfLength - (cars[1].Pos + cars[1].HalfLength), TrafficFlow.MinGap - 0.5f);
            var free = new[] { Car(0, 80f, -9f), Car(1, 40f, 0f, 1.6f, moves: false) };
            Run(free, 3f);
            Assert.AreEqual(-9f, free[0].Drive, 0.01f, "an obstacle in the other lane is no reason to slow down");
        }

        [Test]
        public void ACarChangingLanesCountsInBothLanes()
        {
            var lead = Car(2, 30f, 4f); lead.Lane = 1; lead.Lane2 = 2; // moving over from lane 1 to lane 2
            var cars = new[] { Car(2, 0f, 12f), lead };
            Run(cars, 10f);
            Assert.Less(cars[0].Drive, 6f);
            Assert.Greater(Gap(cars[0], cars[1]), TrafficFlow.MinGap - 0.5f);
        }

        [Test]
        public void TheWoodenBridge_WhoeverGetsThereFirstGoesFirst()
        {
            const float line = 10f; // the far end of the deck, ahead of the jeepney
            // the jeepney has the bridge: the oncoming tricycle stops before the line and waits
            var cars = new[] { Car(0, 60f, -6f, 1.5f), Car(0, 75f, -6f, 1.5f) };
            int waiting = Run(cars, 15f, line);
            Assert.AreEqual(0f, cars[0].Drive, 0.01f);
            Assert.GreaterOrEqual(cars[0].Pos - cars[0].HalfLength, line - 0.3f, "stopped before the far end");
            Assert.AreEqual(0, waiting, "it waves you on");
            Assert.AreEqual(0f, cars[1].Drive, 0.01f, "the one behind it queues");
            Run(cars, 15f); // the jeepney has crossed: it goes
            Assert.Less(cars[0].Pos, line - 20f, "crosses once you're over");
            // it got there first (already on the deck): it keeps going, you wait
            var first = new[] { Car(0, line - 3f, -6f, 1.5f) };
            Run(first, 1f, line);
            Assert.AreEqual(-6f, first[0].Drive, 0.01f);
            // too close to stop when the jeepney arrives: it goes first rather than braking on the planks
            var late = new[] { Car(0, line + 1.5f + 0.4f, -6f, 1.5f) };
            Run(late, 0.5f, line);
            Assert.AreEqual(-6f, late[0].Drive, 0.01f);
        }

        [Test]
        public void MeetsAhead()
        {
            Assert.IsTrue(TrafficFlow.MeetsAhead(60f, 2.3f, 8f, 90f, 2.3f, 3f, 10f), "the faster one catches the slower one in front of the player");
            Assert.IsFalse(TrafficFlow.MeetsAhead(60f, 2.3f, 3f, 90f, 2.3f, 8f, 10f), "drifting apart");
            Assert.IsFalse(TrafficFlow.MeetsAhead(30f, 2.3f, 0f, 33f, 0.6f, 0f, 10f), "two things standing still (an event's props)");
            Assert.IsTrue(TrafficFlow.MeetsAhead(40f, 0.6f, 0f, 140f, 2.3f, -9f, 2f), "an oncoming car reaching an obstacle before the player (slow, in a jam) gets there");
            Assert.IsTrue(TrafficFlow.MeetsAhead(100f, 2.3f, 6f, 103f, 2.3f, 9f, 10f), "placed on top of a vehicle");
            Assert.IsFalse(TrafficFlow.MeetsAhead(15f, 0.6f, 0f, 400f, 2.3f, -9f, 12f), "the player passes the obstacle long before the car gets there");
        }

        // ---------------------------------------------------------------- whole runs, every route

        /// <summary>Like the game: everything placed moves with the per-frame step and is reported back to the planner.</summary>
        private sealed class FlowSink : ISpawnSink
        {
            public IReadOnlyList<int> PlayerLanes { get; } = new[] { 1 };
            public readonly List<(HazardKind kind, int lane, float w, float speed)> Placed = new List<(HazardKind, int, float, float)>();
            private readonly List<(HazardKind kind, bool solid)> _what = new List<(HazardKind, bool)>();
            public TrafficFlow.Car[] Cars = new TrafficFlow.Car[0];
            public int Count;
            public float Now;
            public int Overlaps;
            public readonly List<string> Seen = new List<string>();

            public void Advance(float now, float dt)
            {
                Now = now;
                for (float t = 0; t < dt - 1e-4f; t += 1f / 30f)
                {
                    float step = Math.Min(1f / 30f, dt - t);
                    TrafficFlow.Step(Cars, Count, step, float.NaN);
                    for (int i = 0; i < Count; i++) Cars[i].Pos += Cars[i].Drive * step;
                }
                for (int i = Count - 1; i >= 0; i--)
                    if (Cars[i].Pos < now - 30f || Cars[i].Pos > now + 600f) { Cars[i] = Cars[Count - 1]; _what[i] = _what[Count - 1]; _what.RemoveAt(Count - 1); Count--; }
                // anything inside anything else, in front of the jeepney?
                for (int i = 0; i < Count; i++)
                for (int j = i + 1; j < Count; j++)
                {
                    var a = Cars[i]; var b = Cars[j];
                    if (!a.Blocks || !b.Blocks || a.Lane != b.Lane || (!a.Moves && !b.Moves)) continue;
                    if (Math.Abs(a.Speed) < 0.01f && Math.Abs(b.Speed) < 0.01f) continue;
                    if (Math.Min(a.Pos, b.Pos) < now) continue;
                    if (Math.Abs(a.Pos - b.Pos) < a.HalfLength + b.HalfLength - 0.3f)
                    {
                        Overlaps++;
                        if (Seen.Count < 5) Seen.Add($"{_what[i].kind}({a.Speed:0.0}) in {_what[j].kind}({b.Speed:0.0}) lane {a.Lane} at {a.Pos - now:0} m");
                    }
                }
            }

            public void CollectBlockers(List<PredictBlocker> output)
            {
                for (int i = 0; i < Count; i++)
                {
                    var c = Cars[i];
                    var def = HazardCatalog.Get(_what[i].kind);
                    if (HazardCatalog.IsDecor(_what[i].kind)) continue;
                    output.Add(new PredictBlocker(c.Lane, Now - c.Pos, def.HalfLength, c.Drive, def.Soft && !_what[i].solid));
                }
            }

            public void SpawnHazard(HazardKind kind, int lane, float z, float speed, bool solid)
            {
                Placed.Add((kind, lane, Now - z, speed));
                var def = HazardCatalog.Get(kind);
                bool decor = HazardCatalog.IsDecor(kind);
                if (Count == Cars.Length) Array.Resize(ref Cars, Math.Max(16, Count * 2));
                Cars[Count++] = new TrafficFlow.Car
                {
                    Lane = lane, Lane2 = -1, Pos = Now - z, HalfLength = def.HalfLength, Speed = speed, Drive = speed,
                    Blocks = !decor && !(def.Soft && !solid), Moves = !decor,
                };
                _what.Add((kind, solid));
            }
            public void SpawnCoins(CoinFormation formation, int lane, int lane2, float z, int count, float spacing) { }
            public void SpawnStop(PassengerStop stop, float z) => stop.Resolved = true;
            public void SpawnPowerUp(PowerUpKind kind, int lane, float z) { }
            public void SpawnGem(int lane, float z) { }
            public void SpawnParol(int lane, float z) { }
            public void SpawnPostcard(int lane, float z) { }
            public void SpawnPabili(PabiliStop stall, float z) { }
            public void SpawnStation(GasStation station, float z) { }
            public void SpawnIntersection(Intersection intersection, float z) { }
        }

        private static (SpawnDirector d, FlowSink sink) Drive(EnvironmentKind env, int seed, float metres)
        {
            var sink = new FlowSink();
            var cfg = Environments.ApplyLanes(new BalanceConfig(), env);
            var route = new PassengerRoute(cfg, new GameRandom(seed), StopNames.ForEnvironment(env));
            var d = new SpawnDirector(cfg, new GameRandom(seed ^ 0x51F7), sink, route, env, new WeatherSchedule(seed, env).WetnessAt, new JamSchedule(seed, env).At);
            for (float dist = 0; dist < metres; dist += 5f)
            {
                float v = cfg.SpeedAt(dist);
                sink.Advance(dist, 5f / Math.Max(1f, v));
                d.Update(dist, v);
            }
            return (d, sink);
        }

        [Test]
        public void NothingDrivesThroughAnythingOnAnyRoute()
        {
            foreach (EnvironmentKind env in Enum.GetValues(typeof(EnvironmentKind)))
                foreach (int seed in new[] { 3, 42, 77, 1001 })
                {
                    var (_, sink) = Drive(env, seed, 4000f);
                    Assert.AreEqual(0, sink.Overlaps, $"{env} seed {seed}: {string.Join("; ", sink.Seen)}");
                }
        }

        [Test]
        public void TheRoadIsStillBusy()
        {
            // the planner now leaves out what would crash into something: traffic must still be there
            foreach (var env in new[] { EnvironmentKind.Manila, EnvironmentKind.Provincial, EnvironmentKind.SamarLeyte, EnvironmentKind.Nayon })
            {
                int moving = 0;
                foreach (int seed in new[] { 3, 42 }) moving += Drive(env, seed, 3000f).sink.Placed.Count(p => Math.Abs(p.speed) > 0.01f);
                Assert.Greater(moving / 6f, 12f, $"{env}: moving vehicles per km");
            }
        }

        [Test]
        public void OnEveryOtherNayonBridgeTheOncomingVehicleArrivesAfterYou()
        {
            float b0 = RouteSections.BridgeFirst, b1 = b0 + RouteSections.BridgePeriod;
            Assert.AreNotEqual(SpawnDirector.BridgeLate(b0), SpawnDirector.BridgeLate(b1));
            Assert.AreEqual(SpawnDirector.BridgeLate(b0), SpawnDirector.BridgeLate(b0 + 2 * RouteSections.BridgePeriod));
        }
    }
}
