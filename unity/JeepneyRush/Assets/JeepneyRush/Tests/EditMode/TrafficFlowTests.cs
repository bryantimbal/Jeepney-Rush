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

        // ---------------------------------------------------------------- red lights (Manila, EDSA, Cebu, Quiapo)

        private static TrafficFlow.Car Forward(int lane, float pos, float speed, float hl = 2.3f) =>
            new TrafficFlow.Car { Lane = lane, Lane2 = -1, Pos = pos, HalfLength = hl, Speed = speed, Drive = speed, Blocks = true, Moves = true };

        private static void Run(TrafficFlow.Car[] cars, TrafficFlow.Light[] lights, float seconds)
        {
            const float dt = 1f / 30f;
            for (float t = 0; t < seconds; t += dt)
            {
                TrafficFlow.Step(cars, cars.Length, dt, float.NaN, lights, lights.Length);
                for (int i = 0; i < cars.Length; i++) cars[i].Pos += cars[i].Drive * dt;
            }
        }

        [Test]
        public void TrafficStopsAtRedAndPullsAwayOnGreen()
        {
            var cars = new[] { Forward(1, 0f, 10f) };
            var lights = new[] { new TrafficFlow.Light { Line = 80f, Stop = true } };
            Run(cars, lights, 15f);
            float front = cars[0].Pos + cars[0].HalfLength;
            Assert.LessOrEqual(front, 80f - TrafficFlow.LineGap + 0.3f, "stops before the line, clear of the zebra crossing");
            Assert.Greater(front, 80f - 4f, "...right at it");
            Assert.Less(cars[0].Drive, 0.05f);
            Assert.IsTrue(cars[0].AtLight);
            lights[0].Stop = false;
            Run(cars, lights, 10f);
            Assert.Greater(cars[0].Pos, 100f, "goes on green");
            Assert.IsFalse(cars[0].AtLight);
        }

        [Test]
        public void AQueueFormsAtTheLineWithoutTouching()
        {
            var cars = new[] { Forward(0, 30f, 9f), Forward(0, 10f, 11f, 1f), Forward(0, -15f, 12f, 3.5f), Forward(0, -40f, 12f) };
            var lights = new[] { new TrafficFlow.Light { Line = 100f, Stop = true } };
            const float dt = 1f / 30f;
            for (float t = 0; t < 20f; t += dt)
            {
                TrafficFlow.Step(cars, cars.Length, dt, float.NaN, lights, 1);
                for (int i = 0; i < cars.Length; i++) cars[i].Pos += cars[i].Drive * dt;
                for (int i = 0; i + 1 < cars.Length; i++)
                    Assert.Greater(cars[i].Pos - cars[i].HalfLength - (cars[i + 1].Pos + cars[i + 1].HalfLength), 0.3f, $"car {i + 1} ran into car {i} at {t:0.0}s");
            }
            Assert.LessOrEqual(cars[0].Pos + cars[0].HalfLength, 100f - TrafficFlow.LineGap + 0.3f);
            foreach (var c in cars) Assert.Less(c.Drive, 0.05f, "everyone waits");
            lights[0].Stop = false;
            Run(cars, lights, 25f);
            foreach (var c in cars) Assert.Greater(c.Pos, 110f, "and everyone goes on green");
        }

        [Test]
        public void TooCloseToStopOnYellowDrivesThrough()
        {
            var cars = new[] { Forward(2, 0f, 12f) };
            var lights = new[] { new TrafficFlow.Light { Line = 2.3f + 4f, Stop = true } }; // its front 4 m from the line
            Run(cars, lights, 3f);
            Assert.Greater(cars[0].Pos, 20f, "can't stop in 4 m at 12 m/s: it clears the line");
        }

        [Test]
        public void OnlyTrafficGoingYourWayStopsAndOnlyBeforeTheLine()
        {
            var cars = new[] { Forward(1, 50f, 10f), Forward(0, 200f, -9f) }; // the first is already over the line
            var lights = new[] { new TrafficFlow.Light { Line = 49f, Stop = true } };
            Run(cars, lights, 3f);
            Assert.Greater(cars[0].Pos, 70f, "past the line: drives on");
            Assert.Less(cars[1].Pos, 180f, "oncoming traffic isn't stopped by your light");
        }

        [Test]
        public void ThePlannerKnowsWhereTrafficQueues()
        {
            // behind road works: drives on, then stays
            var bl = new List<PredictBlocker>
            {
                new PredictBlocker(1, -80f, 0.6f, 0f, false),  // a barrier 80 m ahead
                new PredictBlocker(1, -40f, 2.3f, 6f, false),  // a car going your way, between you and it
            };
            TrafficFlow.PredictQueues(bl, 15f, 2.5f, null);
            Assert.IsTrue(bl[1].Stops && bl[1].ForGood);
            Assert.AreEqual(-80f + 0.6f + TrafficFlow.MinGap + 2.3f, bl[1].StopZ, 1e-3f);
            // the lane is blocked from when you reach the back of the queue, not only where the car would have been
            var iv = LaneOccupancy.BlockedIntervals(bl, 15f, 30f, 2.5f);
            float t0 = float.MaxValue, t1 = 0f;
            foreach (var i in iv) if (i.Lane == 1) { t0 = Math.Min(t0, i.T0); t1 = Math.Max(t1, i.T1); }
            Assert.Less(t0, (80f - 0.6f - TrafficFlow.MinGap - 4.6f - 2.5f) / 15f, "the queue's back");
            Assert.Greater(t1, (80f + 0.6f + 2.5f) / 15f - 0.2f);

            // at a red light: anywhere between its place in the queue and where it would be driving freely
            var lights = new List<float> { -100f };
            var b2 = new List<PredictBlocker> { new PredictBlocker(2, -60f, 2.3f, 8f, false), new PredictBlocker(2, -45f, 2.3f, 8f, false) };
            TrafficFlow.PredictQueues(b2, 15f, 2.5f, lights);
            Assert.IsTrue(b2[0].Stops && !b2[0].ForGood && b2[1].Stops);
            Assert.AreEqual(-100f + TrafficFlow.LineGap + 2.3f, b2[0].StopZ, 1e-3f, "the nearest one stops at the line");
            Assert.AreEqual(b2[0].StopZ + 4.6f + TrafficFlow.MinGap, b2[1].StopZ, 1e-3f, "the next one behind it");
            // never less blocked than if it just drove on
            var plain = LaneOccupancy.BlockedIntervals(new List<PredictBlocker> { new PredictBlocker(2, -60f, 2.3f, 8f, false) }, 15f, 30f, 2.5f);
            var band = LaneOccupancy.BlockedIntervals(new List<PredictBlocker> { b2[0] }, 15f, 30f, 2.5f);
            Assert.LessOrEqual(band[0].T0, plain[0].T0 + 1e-4f);
            Assert.GreaterOrEqual(band[0].T1, plain[0].T1 - 1e-4f);
            // traffic you pass before it gets to the line doesn't stop for it
            var b3 = new List<PredictBlocker> { new PredictBlocker(2, -20f, 2.3f, 2f, false) };
            TrafficFlow.PredictQueues(b3, 15f, 2.5f, new List<float> { -300f });
            Assert.IsFalse(b3[0].Stops);
        }

        [Test]
        public void RedLightsOnlyOnTheBigCityRoutes()
        {
            foreach (EnvironmentKind env in Enum.GetValues(typeof(EnvironmentKind)))
            {
                bool expected = env == EnvironmentKind.Manila || env == EnvironmentKind.Edsa || env == EnvironmentKind.Cebu || env == EnvironmentKind.Quiapo;
                Assert.AreEqual(expected, Environments.RedLightTraffic(env), env.ToString());
                if (expected) { Assert.IsTrue(Environments.Intersections(env)); Assert.IsFalse(Environments.TwoWay(env), "one-way traffic: everyone faces the same lights"); }
            }
        }

        // ---------------------------------------------------------------- whole runs, every route

        /// <summary>Like the game: everything placed moves with the per-frame step and is reported back to the planner.</summary>
        private sealed class FlowSink : ISpawnSink
        {
            public IReadOnlyList<int> PlayerLanes { get; } = new[] { 1 };
            public readonly List<(HazardKind kind, int lane, float w, float speed)> Placed = new List<(HazardKind, int, float, float)>();
            private readonly List<(HazardKind kind, bool solid)> _what = new List<(HazardKind, bool)>();
            private readonly List<int> _ids = new List<int>();
            private int _nextId;
            public TrafficFlow.Car[] Cars = new TrafficFlow.Car[0];
            public int Count;
            public float Now;
            public int Overlaps;
            public EnvironmentKind Env;
            public readonly List<(float line, TrafficLightCycle cycle)> Crossings = new List<(float, TrafficLightCycle)>();
            private TrafficFlow.Light[] _lights = new TrafficFlow.Light[8];
            /// <summary>Times a vehicle was seen waiting at a red light (one per vehicle per light).</summary>
            public int WaitedAtRed;
            private readonly HashSet<(int, int)> _waited = new HashSet<(int, int)>();
            public readonly List<string> Seen = new List<string>();

            public void Advance(float now, float dt)
            {
                Now = now;
                for (float t = 0; t < dt - 1e-4f; t += 1f / 30f)
                {
                    float step = Math.Min(1f / 30f, dt - t);
                    int nl = 0;
                    if (Environments.RedLightTraffic(Env))
                    {
                        if (_lights.Length < Crossings.Count) _lights = new TrafficFlow.Light[Crossings.Count * 2];
                        foreach (var (line, cycle) in Crossings) { cycle.Tick(step); _lights[nl++] = new TrafficFlow.Light { Line = line, Stop = cycle.Color != LightColor.Green }; }
                    }
                    TrafficFlow.Step(Cars, Count, step, float.NaN, _lights, nl);
                    for (int i = 0; i < Count; i++) Cars[i].Pos += Cars[i].Drive * step;
                    for (int i = 0; i < Count; i++)
                        if (Cars[i].AtLight && Math.Abs(Cars[i].Drive) < 0.1f)
                            for (int k = 0; k < nl; k++)
                                if (Math.Abs(_lights[k].Line - Cars[i].Pos) < 60f && _waited.Add((_ids[i], k))) { WaitedAtRed++; Assert.LessOrEqual(Cars[i].Pos + Cars[i].HalfLength, _lights[k].Line + 0.3f, "waits before the line"); }
                }
                for (int i = Count - 1; i >= 0; i--)
                    if (Cars[i].Pos < now - 30f || Cars[i].Pos > now + 600f) { Cars[i] = Cars[Count - 1]; _what[i] = _what[Count - 1]; _what.RemoveAt(Count - 1); _ids[i] = _ids[Count - 1]; _ids.RemoveAt(Count - 1); Count--; }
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
                    var b = new PredictBlocker(c.Lane, Now - c.Pos, def.HalfLength, c.Drive, def.Soft && !_what[i].solid);
                    if (c.Speed > 0f && c.Drive >= 0f) b.Free = Math.Max(c.Drive, c.Speed); // like the game
                    output.Add(b);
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
                _ids.Add(++_nextId);
            }
            public void SpawnCoins(CoinFormation formation, int lane, int lane2, float z, int count, float spacing) { }
            public void SpawnStop(PassengerStop stop, float z) => stop.Resolved = true;
            public void SpawnPowerUp(PowerUpKind kind, int lane, float z) { }
            public void SpawnGem(int lane, float z) { }
            public void SpawnParol(int lane, float z) { }
            public void SpawnPostcard(int lane, float z) { }
            public void SpawnFreeGas(int lane, float z, float litres) { }
            public void SpawnPabili(PabiliStop stall, float z) { }
            public void SpawnStation(GasStation station, float z) { }
            public void SpawnIntersection(Intersection intersection, float z)
            {
                float line = Now - z - TrafficLightRules.StopLineOffset;
                Crossings.Add((line, new TrafficLightCycle(new BalanceConfig(), intersection.Phase)));
                foreach (var q in intersection.Queue) // like the game: traffic already waiting at the line
                {
                    SpawnHazard(q.Kind, q.Lane, z + TrafficLightRules.StopLineOffset + q.Back, q.Speed, false);
                    Cars[Count - 1].Drive = 0f;
                    Cars[Count - 1].AtLight = true;
                }
            }
        }

        private static (SpawnDirector d, FlowSink sink) Drive(EnvironmentKind env, int seed, float metres)
        {
            var sink = new FlowSink { Env = env };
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
        public void TrafficWaitsAtRedLightsOnTheBigCityRoutes()
        {
            foreach (var env in new[] { EnvironmentKind.Manila, EnvironmentKind.Edsa, EnvironmentKind.Cebu, EnvironmentKind.Quiapo })
            {
                int waited = 0;
                foreach (int seed in new[] { 3, 42 })
                {
                    var (_, sink) = Drive(env, seed, 4000f);
                    waited += sink.WaitedAtRed;
                    Assert.AreEqual(0, sink.Overlaps, $"{env} seed {seed}: " + string.Join("; ", sink.Seen));
                }
                Console.WriteLine($"{env}: {waited} vehicles waited at a red light in 8 km");
                Assert.GreaterOrEqual(waited, 2, $"{env}: you see traffic waiting at the lights");
            }
            var (_, prov) = Drive(EnvironmentKind.Provincial, 3, 4000f);
            Assert.AreEqual(0, prov.WaitedAtRed, "elsewhere the crossings stay clear as before");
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
