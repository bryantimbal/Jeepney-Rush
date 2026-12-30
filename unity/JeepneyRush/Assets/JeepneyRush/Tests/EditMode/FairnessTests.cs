using System;
using System.Collections.Generic;
using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>
    /// A bot with perfect information but real constraints (lane change takes
    /// laneChangeDuration, longer on wet roads) drives through generated traffic. If the
    /// generator ever produces an unavoidable situation, the bot crashes and the test fails.
    /// </summary>
    public class FairnessTests
    {
        private sealed class Obj { public float W; public HazardKind Kind; public int Lane; public float Z; public float Speed; public float Drive; public bool Solid; public bool Hit; public bool AtLight; }

        private static TrafficFlow.Car[] _flow = new TrafficFlow.Car[64];

        /// <summary>Like the game (HazardManagerBase.Flow): every vehicle keeps its gap to what's ahead in its lane.</summary>
        private static TrafficFlow.Light[] _lights = new TrafficFlow.Light[8];

        /// <summary>Like the game on the red-light routes: the crossings' stop lines (Pos = -z) and colours.</summary>
        private static int Lights(MockWorld world, EnvironmentKind env)
        {
            if (!Environments.RedLightTraffic(env)) return 0;
            if (_lights.Length < world.Crossings.Count) _lights = new TrafficFlow.Light[world.Crossings.Count * 2];
            for (int i = 0; i < world.Crossings.Count; i++)
                _lights[i] = new TrafficFlow.Light { Line = -world.Crossings[i].z - TrafficLightRules.StopLineOffset, Stop = world.Cycles[i].Color != LightColor.Green };
            return world.Crossings.Count;
        }

        /// <summary>
        /// A vehicle going your way inside a zone (centre at logic z <paramref name="zoneZ"/>) that will have driven out of
        /// its far end before your front bumper reaches its near end (at your current speed).
        /// </summary>
        private static bool GoneBefore(Obj o, float zoneZ, float half, float speed, BalanceConfig cfg)
        {
            if (o.Drive <= 0.5f || o.Z > 0f) return false;
            float exit = (o.Z + HazardCatalog.Get(o.Kind).HalfLength - (zoneZ - half)) / o.Drive;
            float arrive = (-(zoneZ + half) - cfg.playerHalfLength) / Math.Max(1f, speed);
            return exit < arrive;
        }

        /// <summary>Is there a stop line within 70 m ahead of logic z <paramref name="z"/> (red-light routes)?</summary>
        private static bool NearLight(MockWorld world, EnvironmentKind env, float z)
        {
            if (!Environments.RedLightTraffic(env)) return false;
            foreach (var (_, cz) in world.Crossings) { float line = cz + TrafficLightRules.StopLineOffset; if (line < z && line > z - 70f) return true; }
            return false;
        }

        private static void Follow(List<Obj> objs, float dt, TrafficFlow.Light[] lights = null, int lightCount = 0)
        {
            if (_flow.Length < objs.Count) _flow = new TrafficFlow.Car[objs.Count * 2];
            for (int i = 0; i < objs.Count; i++)
            {
                var o = objs[i];
                var d = HazardCatalog.Get(o.Kind);
                bool decor = HazardCatalog.IsDecor(o.Kind);
                _flow[i] = new TrafficFlow.Car { Lane = o.Lane, Lane2 = -1, Pos = -o.Z, HalfLength = d.HalfLength, Speed = o.Speed, Drive = o.Drive, AtLight = o.AtLight,
                    Blocks = !o.Hit && !decor && !(d.Soft && !o.Solid), Moves = !o.Hit && !decor };
            }
            TrafficFlow.Step(_flow, objs.Count, dt, float.NaN, lights, lightCount);
            for (int i = 0; i < objs.Count; i++) { objs[i].Drive = _flow[i].Drive; objs[i].AtLight = _flow[i].AtLight; }
        }

        private sealed class MockWorld : ISpawnSink
        {
            public readonly List<Obj> Objs = new List<Obj>();
            public readonly List<(PassengerStop stop, float z)> Stops = new List<(PassengerStop, float)>();
            public int CoinFormations;
            public float Distance;
            public int[] Lanes = { 1 };
            public IReadOnlyList<int> PlayerLanes => Lanes;

            public void CollectBlockers(List<PredictBlocker> output)
            {
                foreach (var o in Objs)
                {
                    if (o.Hit) continue;
                    var d = HazardCatalog.Get(o.Kind);
                    var b = new PredictBlocker(o.Lane, o.Z, d.HalfLength, o.Drive, d.Soft && !o.Solid);
                    if (o.Speed > 0f && o.Drive >= 0f) b.Free = Math.Max(o.Drive, o.Speed); // like the game: it pulls away from a light later
                    output.Add(b);
                }
            }

            public readonly List<(HazardKind kind, int lane)> Oncoming = new List<(HazardKind, int)>();
            public int MaxLane = -1, SameWayInLeftLane;
            public readonly Dictionary<HazardKind, int> Spawned = new Dictionary<HazardKind, int>();
            public void SpawnHazard(HazardKind kind, int lane, float z, float speed, bool solid)
            {
                Objs.Add(new Obj { W = Distance - z, Kind = kind, Lane = lane, Z = z, Speed = speed, Drive = speed, Solid = solid });
                if (Environment.GetEnvironmentVariable("DEBUG_SPAWN") is string ds && Distance > float.Parse(ds) && Distance < float.Parse(ds) + 40) Console.WriteLine($"SPAWN @{Distance:0.0} {kind} L{lane} z={z:0.0} v={speed:0.0} lanes={string.Join("/", Lanes)}");
                Spawned[kind] = Spawned.TryGetValue(kind, out var n) ? n + 1 : 1;
                if (speed < 0) Oncoming.Add((kind, lane));
                MaxLane = Math.Max(MaxLane, lane);
                if (speed > 0 && lane == Environments.OncomingLane) SameWayInLeftLane++;
            }
            public void SpawnCoins(CoinFormation f, int lane, int lane2, float z, int count, float spacing) => CoinFormations++;
            public void SpawnStop(PassengerStop stop, float z) => Stops.Add((stop, z));
            public int PowerUps;
            public readonly List<(PowerUpKind kind, float w)> PowerUpList = new List<(PowerUpKind, float)>();
            public void SpawnPowerUp(PowerUpKind kind, int lane, float z) { PowerUps++; PowerUpList.Add((kind, Distance - z)); }
            public int Gems;
            public int Brakes;
            public void SpawnGem(int lane, float z) { Gems++; }
            public void SpawnParol(int lane, float z) { }
            public void SpawnPostcard(int lane, float z) { }
            /// <summary>LIBRENG GAS containers: (world position, litres).</summary>
            public readonly List<(float w, float litres)> FreeGas = new List<(float, float)>();
            public void SpawnFreeGas(int lane, float z, float litres) => FreeGas.Add((Distance - z, litres));
            public void SpawnPabili(PabiliStop stall, float z) { Pabili.Add(stall); }
            public readonly List<PabiliStop> Pabili = new List<PabiliStop>();
            public readonly List<(GasStation station, float z)> Stations = new List<(GasStation, float)>();
            public void SpawnStation(GasStation station, float z) => Stations.Add((station, z));
            public readonly List<(Intersection x, float z)> Crossings = new List<(Intersection, float)>();
            public readonly List<TrafficLightCycle> Cycles = new List<TrafficLightCycle>();
            public BalanceConfig Cfg;
            /// <summary>Riders waiting at the stops served (how crowded they were).</summary>
            public int Offered;
            public void SpawnIntersection(Intersection x, float z)
            {
                Crossings.Add((x, z));
                Cycles.Add(new TrafficLightCycle(Cfg ?? new BalanceConfig(), x.Phase));
                // like the game: traffic already waiting at the line
                foreach (var q in x.Queue)
                {
                    float oz = z + TrafficLightRules.StopLineOffset + q.Back;
                    Objs.Add(new Obj { W = Distance - oz, Kind = q.Kind, Lane = q.Lane, Z = oz, Speed = q.Speed, Drive = 0f, AtLight = true });
                    Spawned[q.Kind] = Spawned.TryGetValue(q.Kind, out var n) ? n + 1 : 1;
                }
            }
        }

        private static (List<string> hits, int stops, int coins, int passengers, int powerUps, List<string> zoneIntrusions, MockWorld world) Simulate(int seed, float metres, EnvironmentKind env = EnvironmentKind.Manila, GameMode mode = GameMode.FreeRide)
        {
            var cfg = Environments.ApplyLanes(new BalanceConfig(), env); // the mountain is a two-lane road
            var rng = new GameRandom(seed);
            var world = new MockWorld { Cfg = cfg };
            var route = new PassengerRoute(cfg, rng, StopNames.ForEnvironment(env));
            var weather = new WeatherSchedule(seed, env);
            var jams = new JamSchedule(seed, env);
            var director = new SpawnDirector(cfg, rng, world, route, env, weather.WetnessAt, jams.At)
            {
                DensityScale = GameModes.Density(mode),
                ExtraWaiting = GameModes.ExtraWaiting(mode),
            };
            const float dt = 1f / 30f;
            float distance = 0, speed = -1, brakeHold = 0, simTime = 0;
            int lane = Environments.StartLane(cfg.laneCount), from = lane, all = (1 << cfg.laneCount) - 1;
            float laneT = 1, x = cfg.LaneX(lane), laneDur = cfg.laneChangeDuration;
            var hits = new List<string>();
            var intrusions = new List<string>();
            var blockers = new List<PredictBlocker>();
            var ivs = new List<LaneInterval>();
            var simLines = new List<float>();
            const float step = 0.05f;
            int maxMove = (int)Math.Ceiling((cfg.laneChangeDuration * WeatherSchedule.LaneChangeFactor(cfg, 1) + cfg.laneChangeSlack) / step) + 1;
            const int horizonSteps = 600; // 30 s, same as the generator

            while (distance < metres)
            {
                float target = cfg.SpeedAt(distance) * JamRules.SpeedCap(jams.At(distance)); // the jeepney crawls in a jam
                speed = speed < 0 ? target : speed > target ? Math.Max(target, speed - JamRules.CapDecel * dt) : Math.Min(target, speed + JamRules.CapAccel * dt);
                // a real driver brakes when no lane is safe (the game's guarantee: braking always avoids a crash)
                if (brakeHold > 0) { speed = Math.Max(Math.Min(speed, 1.5f), speed - cfg.brakeDecel * dt); brakeHold -= dt; world.Brakes++; }
                // like a real driver (and the game's BRAKE, which stops fully): slow down behind traffic going your
                // way in your lane – a slow car, or a queue at a red light or behind road works – and wait if it waits
                foreach (var o in world.Objs)
                {
                    if (o.Hit || o.Speed <= 0f || o.Z >= 0f || (o.Lane != lane && !(laneT < 1 && o.Lane == from))) continue;
                    if (!o.AtLight && !(o.Drive < o.Speed - 0.3f && NearLight(world, env, o.Z))) continue; // only a red-light queue: everything else is steered around (the planner sees road-works queues coming)
                    float lead = Math.Max(0f, o.Drive);
                    float gap = -o.Z - HazardCatalog.Get(o.Kind).HalfLength - cfg.playerHalfLength;
                    if (speed > lead && gap < (speed * speed - lead * lead) / (2f * cfg.brakeDecel) + 2.5f + 0.6f * speed) { speed = Math.Max(lead, speed - cfg.brakeDecel * dt); world.Brakes++; }
                }
                simTime += dt;
                if (simTime > 60f + metres / 2f) { hits.Add($"stuck@{distance:0}m"); if (Environment.GetEnvironmentVariable("DEBUG_SIM") == "1") { Console.WriteLine($"STUCK lane={lane} v={speed:0.0}"); foreach (var q in world.Objs) if (q.Z > -60 && q.Z < 40) Console.WriteLine($"   {q.Kind} L{q.Lane} z={q.Z:0.0} v={q.Speed:0.0} d={q.Drive:0.0} atl={q.AtLight} solid={q.Solid}"); for (int ci = 0; ci < world.Crossings.Count; ci++) if (world.Crossings[ci].z > -200 && world.Crossings[ci].z < 60) Console.WriteLine($"   CROSS z={world.Crossings[ci].z:0.0} {world.Cycles[ci].Color}"); } break; } // never waits forever
                world.Lanes = laneT < 1 ? new[] { from, lane } : new[] { lane };
                world.Distance = distance;
                // like the game (GameplaySession → LevelSpawner.SetPlayerLanes): the director plans from the player's real lane(s)
                world.Lanes = laneT < 1 && from != lane ? new[] { lane, from } : new[] { lane };
                director.Update(distance, speed);
                // like the game (GameplaySession.Agawan): a rival that wins its stop while still ahead floors it and leaves
                foreach (var o in world.Objs)
                {
                    if (o.Kind != HazardKind.RivalJeepney || o.Speed >= RivalRules.LeaveSpeed || o.Z >= 0) continue;
                    float front = distance - o.Z + HazardCatalog.Get(o.Kind).HalfLength;
                    foreach (var rs in route.Stops)
                        if (rs.Rival >= 0 && front >= rs.At - cfg.stopZoneLength / 2f + 1f && front < rs.At + cfg.stopZoneLength) o.Speed = RivalRules.LeaveSpeed;
                }
                // like the game (TrafficFlow): nothing drives through anything; (FollowRules) only traffic directly
                // behind the jeepney waits, other lanes drive on
                foreach (var cy in world.Cycles) cy.Tick(dt);
                Follow(world.Objs, dt, _lights, Lights(world, env));
                foreach (var o in world.Objs) o.Z += (speed - (o.Z > 0 && o.Drive > 0 && FollowRules.BlockedBehind(cfg.LaneX(o.Lane), HazardCatalog.Get(o.Kind).HalfWidth, x, cfg.playerHalfWidth) ? Math.Min(o.Drive, speed) : o.Drive)) * dt;
                world.Objs.RemoveAll(o => o.Z > cfg.despawnBehind + 6);
                for (int i = 0; i < world.Stops.Count; i++)
                {
                    var (s, z) = world.Stops[i];
                    z += speed * dt;
                    world.Stops[i] = (s, z);
                    if (!s.Resolved && z > 10) { world.Offered += s.Waiting; route.Serve(s); }
                    // nothing may stand or drive in the PARA zone lane while the jeepney approaches it
                    if (s.Resolved || z < -110 || z > cfg.stopZoneLength / 2) continue;
                    foreach (var o in world.Objs)
                    {
                        if (o.Kind == HazardKind.RivalJeepney && (s.Rival >= 0 || o.Speed >= RivalRules.LeaveSpeed)) continue; // agawan: racing you to this stop is its whole point
                        if (o.Z > cfg.playerHalfLength) continue; // behind the jeepney: it waits behind you (FollowRules), it can't be in your way
                        if (GoneBefore(o, z, cfg.stopZoneLength / 2, speed, cfg)) continue; // driving through it, but out of it before you get there (you waited at a light)
                        var d = HazardCatalog.Get(o.Kind);
                        bool fullWidth = d.HalfWidth >= HazardCatalog.FullRoadHalfWidth - 0.01f;
                        if ((o.Lane == s.Lane || fullWidth) && Math.Abs(o.Z - z) < cfg.stopZoneLength / 2 + d.HalfLength)
                        {
                            string tag = $"{o.Kind}@stop{s.Id}";
                            if (!intrusions.Contains(tag)) intrusions.Add(tag);
                        }
                    }
                }
                for (int i = 0; i < world.Stations.Count; i++)
                {
                    var (st, z) = world.Stations[i];
                    z += speed * dt;
                    world.Stations[i] = (st, z);
                    if (z < -110 || z > cfg.stationZoneLength / 2) continue;
                    foreach (var o in world.Objs)
                    {
                        if (o.Kind == HazardKind.RivalJeepney && o.Speed >= RivalRules.LeaveSpeed) continue; // gone at 38 m/s, away from you
                        if (GoneBefore(o, z, cfg.stationZoneLength / 2, speed, cfg)) continue; // driving through it, but out of it before you get there
                        var d = HazardCatalog.Get(o.Kind);
                        bool fullWidth = d.HalfWidth >= HazardCatalog.FullRoadHalfWidth - 0.01f;
                        if ((o.Lane == st.Lane || fullWidth) && Math.Abs(o.Z - z) < cfg.stationZoneLength / 2 + d.HalfLength)
                        {
                            string tag = $"{o.Kind}@station{st.Id}";
                            if (!intrusions.Contains(tag)) intrusions.Add(tag);
                        }
                    }
                }
                for (int i = 0; i < world.Crossings.Count; i++)
                {
                    var (xs, z) = world.Crossings[i];
                    z += speed * dt;
                    world.Crossings[i] = (xs, z);
                    if (z < -110 || z > TrafficLightRules.HalfBox + 2) continue;
                    // nothing may stand or drive inside the intersection or on its approach while the jeepney comes
                    // (big-city routes: except traffic going your way, which waits at the light like you)
                    foreach (var o in world.Objs)
                        if (!(o.Kind == HazardKind.RivalJeepney && o.Speed >= RivalRules.LeaveSpeed) && !(Environments.RedLightTraffic(env) && o.Speed > 0f) && o.Z > z - TrafficLightRules.HalfBox - HazardCatalog.Get(o.Kind).HalfLength && o.Z < z + TrafficLightRules.StopLineOffset + HazardCatalog.Get(o.Kind).HalfLength)
                        {
                            string tag = $"{o.Kind}@crossing{xs.Id}";
                            if (!intrusions.Contains(tag)) intrusions.Add(tag);
                        }
                }
                distance += speed * dt;

                // ---- plan: backward DP over a fine grid with real steering time
                if (laneT >= 1)
                {
                    // slippery road: steering takes longer when wet
                    laneDur = cfg.laneChangeDuration * WeatherSchedule.LaneChangeFactor(cfg, Math.Max(weather.WetnessAt(distance), weather.WetnessAt(distance + 60))); // plan for the rain that's coming
                    // a careful driver steers early: plan with the generator's slower lane change first
                    int quick = (int)Math.Ceiling(laneDur / step), careful = (int)Math.Ceiling((laneDur + cfg.laneChangeSlack) / step);
                    int best = -1;
                    foreach (int move in new[] { careful, quick }) {
                    // speeding up after a jam: a sensible driver plans for the speed it's about to have
                    var plans = target > speed + 0.5f ? new[] { (true, Math.Min(target, speed + 3f)), (true, speed), (false, Math.Min(target, speed + 3f)), (false, speed) } : new[] { (true, speed), (false, speed) };
                    foreach (var (cautious, pv) in plans)
                    {
                        blockers.Clear();
                        world.CollectBlockers(blockers);
                        // like a driver who sees traffic braking behind road works or for a red light ahead
                        simLines.Clear();
                        if (Environments.RedLightTraffic(env)) foreach (var (xs, cz) in world.Crossings) if (cz + TrafficLightRules.StopLineOffset > -120f) simLines.Add(cz + TrafficLightRules.StopLineOffset); // the lights you can see
                        TrafficFlow.PredictQueues(blockers, pv, cfg.playerHalfLength, simLines);
                        if (cautious) for (int i = 0; i < blockers.Count; i++) { var b = blockers[i]; b.Soft = false; blockers[i] = b; }
                        LaneOccupancy.BlockedIntervals(blockers, pv, 30.5f, cfg.playerHalfLength, ivs);
                        var free = new int[horizonSteps + maxMove + 1];
                        for (int k = 0; k < free.Length; k++) free[k] = all;
                        foreach (var iv in ivs)
                        {
                            int k0 = Math.Max(0, (int)Math.Floor(iv.T0 / step));
                            int k1 = Math.Min(free.Length - 1, (int)Math.Ceiling(iv.T1 / step) - 1);
                            for (int k = k0; k <= k1; k++) free[k] &= ~(1 << iv.Lane);
                        }
                        bool Clear(int l, int k0, int n) { for (int k = k0; k < k0 + n; k++) if ((free[k] & (1 << l)) == 0) return false; return true; }
                        var alive = new int[horizonSteps + maxMove + 1];
                        for (int k = horizonSteps; k < alive.Length; k++) alive[k] = all;
                        for (int k = horizonSteps - 1; k >= 0; k--)
                        {
                            int m = 0;
                            for (int l = 0; l < cfg.laneCount; l++)
                            {
                                if (Clear(l, k, 1) && (alive[k + 1] & (1 << l)) != 0) { m |= 1 << l; continue; }
                                foreach (int n in new[] { l - 1, l + 1 })
                                    if (n >= 0 && n < cfg.laneCount && Clear(l, k, move) && Clear(n, k, move) && (alive[k + move] & (1 << n)) != 0) m |= 1 << l;
                            }
                            alive[k] = m;
                        }
                        if (Clear(lane, 0, 1) && (alive[1] & (1 << lane)) != 0) best = lane;
                        else foreach (int n in new[] { lane - 1, lane + 1 })
                                if (n >= 0 && n < cfg.laneCount && Clear(lane, 0, move) && Clear(n, 0, move) && (alive[move] & (1 << n)) != 0) { best = n; break; }
                        if (best >= 0) break;
                    }
                    if (best >= 0) break; }
                    if (Environment.GetEnvironmentVariable("DEBUG_FROM") is string df && Environment.GetEnvironmentVariable("DEBUG_SEED") == seed.ToString() && distance > float.Parse(df) && distance < float.Parse(df) + 40)
                    {
                        var dbg = new List<PredictBlocker>(); world.CollectBlockers(dbg);
                        Console.WriteLine($"@{distance:0.0} v={speed:0.0} lane={lane} best={best} passable={LaneOccupancy.IsPassable(dbg, speed, 12f, cfg.playerHalfLength, cfg.laneCount, cfg.laneChangeDuration + cfg.laneChangeSlack, new[] { lane })} bot-dur={laneDur:0.00} dir-dur={cfg.laneChangeDuration + cfg.laneChangeSlack:0.00}");
                        foreach (var q in world.Objs) if (q.Z > -400 && q.Z < 15) Console.WriteLine($"     {q.Kind} L{q.Lane} z={q.Z:0.0} v={q.Speed:0.0}");
                    }
                    if (best < 0) brakeHold = 0.35f;
                    if (best >= 0 && best != lane) { from = lane; lane = best; laneT = 0; }
                }
                if (laneT < 1) laneT = Math.Min(1, laneT + dt / laneDur);
                float e = laneT * laneT * (3 - 2 * laneT); // same smooth ease as the game
                x = cfg.LaneX(from) + (cfg.LaneX(lane) - cfg.LaneX(from)) * e;

                const float y = 0; // jeepneys don't jump: humps/potholes/floods are driven over

                foreach (var o in world.Objs)
                {
                    if (o.Hit || HazardCatalog.Get(o.Kind).Soft) continue;
                    if (CollisionMath.Overlaps(cfg, x, y, cfg.LaneX(o.Lane), o.Z, HazardCatalog.Get(o.Kind)))
                    {
                        o.Hit = true;
                        hits.Add($"{o.Kind}@{distance:0}m");
                        if (Environment.GetEnvironmentVariable("DEBUG_SIM") == "1")
                        {
                            Console.WriteLine($"HIT {o.Kind} L{o.Lane} z={o.Z:0.0} | bot lane={lane} from={from} laneT={laneT:0.00} y={y:0.00} v={speed:0.0} target={target:0.0} jam={jams.At(distance):0.00} at={distance:0}");
                            foreach (var q in world.Objs) if (q.Z > -60 && q.Z < 40) Console.WriteLine($"   {q.Kind} L{q.Lane} z={q.Z:0.0} v={q.Speed:0.0} d={q.Drive:0.0} atl={q.AtLight} w={q.W:0} solid={q.Solid}");
                            for (int ci = 0; ci < world.Crossings.Count; ci++) if (world.Crossings[ci].z > -200 && world.Crossings[ci].z < 60) Console.WriteLine($"   CROSS z={world.Crossings[ci].z:0.0} {world.Cycles[ci].Color} rem={world.Cycles[ci].Remaining:0.0}");
                        }
                    }
                }
            }
            return (hits, world.Stops.Count, world.CoinFormations, route.PickedUp, world.PowerUps, intrusions, world);
        }

        [TestCase(EnvironmentKind.Edsa, 21)] [TestCase(EnvironmentKind.Manila, 22)] [TestCase(EnvironmentKind.Cebu, 23)]
        [TestCase(EnvironmentKind.Fiesta, 24)] [TestCase(EnvironmentKind.Provincial, 25)]
        public void RushHourIsBusyButFair(EnvironmentKind env, int seed)
        {
            var (hits, stops, coins, passengers, powerUps, intrusions, world) = Simulate(seed, 2500, env, GameMode.RushHour);
            CollectionAssert.IsEmpty(hits, string.Join(", ", hits));
            CollectionAssert.IsEmpty(intrusions, "vehicles/obstacles in PARA zones: " + string.Join(", ", intrusions));
            var (_, _, _, freePassengers, _, _, free) = Simulate(seed, 2500, env);
            // riders board up to the seats free (and get off at random stops), so compare how crowded the stops were
            Assert.Greater(world.Offered, free.Offered, "crowded stops: more riders waiting than on a free ride on the same road");
            Assert.GreaterOrEqual(passengers, freePassengers * 3 / 4, "and you still pick plenty of them up");
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)]
        [TestCase(11)] [TestCase(12)] [TestCase(13)] [TestCase(14)] [TestCase(18)] [TestCase(19)] [TestCase(20)]
        public void SkilledBotSurvivesFourKilometres(int seed)
        {
            var env = (EnvironmentKind)(seed % Environments.All.Length);
            var (hits, stops, coins, passengers, powerUps, intrusions, world) = Simulate(seed, 4000, env);
            CollectionAssert.IsEmpty(hits, string.Join(", ", hits));
            Assert.Greater(powerUps, 4);
            // mountain stops are far apart; barrio stops too (8-10 in 4 km), and palay drying in the curb lane can push one along;
            // Samar-Leyte: no stops on the 2.16 km San Juanico Bridge
            Assert.Greater(stops, env == EnvironmentKind.Mountain || env == EnvironmentKind.SamarLeyte ? 5 : env == EnvironmentKind.Nayon ? 7 : 8);
            Assert.Greater(coins, 40);
            Assert.Greater(passengers, env == EnvironmentKind.Mountain ? 6 : 10);
            CollectionAssert.IsEmpty(intrusions, "vehicles/obstacles in PARA zones: " + string.Join(", ", intrusions));
            int Count(HazardKind k) => world.Spawned.TryGetValue(k, out var n) ? n : 0;
            if (Environments.Humps(env)) Assert.Greater(Count(HazardKind.SpeedHump), 0, "no speed humps in 4 km");
            else
            {
                // concrete mountain zigzag / the barrio dirt road: mud and fallen rocks, no humps
                Assert.AreEqual(0, Count(HazardKind.SpeedHump));
                Assert.Greater(Count(HazardKind.MudPatch), env == EnvironmentKind.Nayon ? 0 : 3, "mud patches on the mountain road");
                Assert.Greater(Count(HazardKind.Rocks), 0, "fallen rocks");
            }
            // Turbo pickups are stored (BoostBank) and can't be USED near a stop, station or intersection,
            // so they may lie anywhere; check a run still offers some boosters and a few gems
            Assert.Greater(world.PowerUpList.FindAll(p => p.kind == PowerUpKind.Turbo).Count, 2, "too few TURBO boosters in 4 km");
            Assert.That(world.Gems, Is.InRange(1, RoadGems.MaxPerRun), "road gems in 4 km");
            // gas stations: regular, never closer than the tank allows, never on top of a PARA stop
            Assert.GreaterOrEqual(world.Stations.Count, 2, "too few gas stations in 4 km"); // first ~0.7 km, then every 1.4–1.9 km
            if (Environments.Intersections(env)) Assert.GreaterOrEqual(world.Crossings.Count, env == EnvironmentKind.Edsa || env == EnvironmentKind.Baguio || env == EnvironmentKind.SamarLeyte ? 2 : 4, "too few intersections in 4 km"); // Baguio: town crossroads only, none on the highway stretches; none on the San Juanico Bridge
            else Assert.AreEqual(0, world.Crossings.Count, "no crossroads on the mountain cliff road");
            var cfg = new BalanceConfig();
            for (int i = 0; i < world.Stations.Count; i++)
            {
                float prev = i == 0 ? 0 : world.Stations[i - 1].station.At, at = world.Stations[i].station.At;
                // LIBRENG GAS on the way stretches the range (the San Juanico Bridge has no station, but free gas)
                float free = 0f;
                foreach (var g in world.FreeGas) if (g.w > prev && g.w < at) free += g.litres;
                Assert.Less(at - prev, FuelTank.RangeOnGas(cfg) * (1f + free / cfg.fuelCapacity) - 100f, "stations too far apart for a full tank");
            }
        }

        [TestCase(EnvironmentKind.Provincial, 3)]
        [TestCase(EnvironmentKind.Beach, 5)]
        [TestCase(EnvironmentKind.Manila, 7)]
        [TestCase(EnvironmentKind.Edsa, 9)]
        public void TwoWayRoadsHaveOncomingTrafficInTheLeftLaneOnly(EnvironmentKind env, int seed)
        {
            var (hits, _, _, _, _, intrusions, world) = Simulate(seed, 3000, env);
            CollectionAssert.IsEmpty(hits, string.Join(", ", hits));
            CollectionAssert.IsEmpty(intrusions);
            int oncoming = world.Oncoming.Count;
            foreach (var (kind, lane) in world.Oncoming)
            {
                Assert.AreEqual(Environments.OncomingLane, lane, $"{kind} drives against traffic outside the oncoming lane");
                Assert.IsTrue(HazardCatalog.IsMoving(kind));
            }
            if (Environments.TwoWay(env))
            {
                int lanes = Environments.ApplyLanes(new BalanceConfig(), env).laneCount;
                Assert.Greater(oncoming, lanes == 2 ? 18 : 25, "two-way road without oncoming traffic"); // two lanes: fewer gaps to pass in
                foreach (var (stop, _) in world.Stops) Assert.AreEqual(lanes - 1, stop.Lane, "PARA stops are on the right on a two-way road");
            }
            else Assert.AreEqual(0, oncoming);
        }

        [Test]
        public void GasStationsAreNeverInFrontOfAPassengerStop()
        {
            var cfg = new BalanceConfig();
            foreach (EnvironmentKind env in Enum.GetValues(typeof(EnvironmentKind)))
                for (int seed = 11; seed <= 13; seed++)
                {
                    var (_, _, _, _, _, _, world) = Simulate(seed, 4000, env);
                    Assert.GreaterOrEqual(world.Stations.Count, 2);
                    foreach (var (st, _) in world.Stations)
                        foreach (var (stop, _) in world.Stops)
                        {
                            float gap = Math.Abs(st.At - stop.At) - cfg.stationZoneLength / 2 - cfg.stopZoneLength / 2;
                            Assert.Greater(gap, SpawnDirector.StationStopGap - cfg.stopZoneLength / 2 - 1f,
                                $"{env} seed {seed}: gas station {st.Id} at {st.At:0} m is {gap:0} m from PARA stop at {stop.At:0} m");
                        }
                }
        }

        /// <summary>Long sweep over many seeds and every route (run explicitly: JR_SWEEP=1).</summary>
        [Test]
        public void SweepManySeeds()
        {
            if (Environment.GetEnvironmentVariable("JR_SWEEP") != "1") Assert.Ignore("set JR_SWEEP=1 to run the long sweep");
            var bad = new List<string>();
            var only = Environment.GetEnvironmentVariable("JR_SWEEP_SEED");
            for (int seed = 21; seed <= 160; seed++)
            {
                if (only != null && only != seed.ToString()) continue;
                var env = (EnvironmentKind)(seed % Environments.All.Length);
                var r = Simulate(seed, 4000, env);
                if (r.hits.Count > 0 || r.zoneIntrusions.Count > 0) bad.Add($"{seed}/{env}: {string.Join(",", r.hits)} {string.Join(",", r.zoneIntrusions)}");
            }
            Console.WriteLine("SWEEPBAD " + bad.Count + " :: " + string.Join(" | ", bad));
            CollectionAssert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void FloodsOnlyOnWetRoadsAndAppearInRain()
        {
            int floods = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var (_, _, _, _, _, _, world) = Simulate(seed, 4000, (EnvironmentKind)(seed % Environments.All.Length));
                floods += (world.Spawned.TryGetValue(HazardKind.FloodPuddle, out var a) ? a : 0) + (world.Spawned.TryGetValue(HazardKind.FloodWide, out var b) ? b : 0);
            }
            Assert.Greater(floods, 0);
        }

        [Test]
        public void MountainIsATrueTwoLaneRoad()
        {
            var cfg = Environments.ApplyLanes(new BalanceConfig(), EnvironmentKind.Mountain);
            Assert.AreEqual(2, cfg.laneCount);
            Assert.IsTrue(Environments.TwoWay(EnvironmentKind.Mountain));
            Assert.AreEqual(1, Environments.StartLane(cfg.laneCount), "the jeepney starts in its own (right) lane");
            Assert.AreEqual(1, Environments.StartLane(3), "middle lane on three-lane roads");
            Assert.AreEqual(1.8f, cfg.LaneX(1), 0.001f);
            Assert.AreEqual(3, Environments.ApplyLanes(new BalanceConfig(), EnvironmentKind.Manila).laneCount);
            int oncoming = 0;
            for (int seed = 1; seed <= 3; seed++)
            {
                var (hits, _, _, _, _, _, w) = Simulate(seed, 3000, EnvironmentKind.Mountain);
                Assert.LessOrEqual(w.MaxLane, 1, "nothing spawns outside the two lanes");
                Assert.AreEqual(0, w.SameWayInLeftLane, "the left lane only carries oncoming traffic");
                foreach (var (_, lane) in w.Oncoming) Assert.AreEqual(Environments.OncomingLane, lane);
                foreach (var (stop, _) in w.Stops) Assert.AreEqual(1, stop.Lane, "stops are on the right");
                foreach (var (st, _) in w.Stations) Assert.AreEqual(1, st.Lane, "gas stations are on the right");
                Assert.IsEmpty(hits, "a careful driver gets through the two-lane road");
                oncoming += w.Oncoming.Count;
            }
            Assert.Greater(oncoming, 3, "oncoming traffic to overtake around");
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void BaguioCrossingsAndHumpsStayInTown(int seed)
        {
            var (hits, _, _, _, _, _, w) = Simulate(seed, 4000, EnvironmentKind.Baguio);
            Assert.LessOrEqual(w.MaxLane, 1);
            Assert.AreEqual(0, w.SameWayInLeftLane);
            foreach (var (x, _) in w.Crossings) Assert.IsTrue(MountainCity.IsTown(EnvironmentKind.Baguio, x.At), $"crossroads at {x.At:0} out on the highway");
            foreach (var o in w.Objs) if (o.Kind == HazardKind.SpeedHump) Assert.IsTrue(MountainCity.IsTown(EnvironmentKind.Baguio, o.W), $"hump at {o.W:0} on the highway");
            int viewpoints = 0;
            foreach (var (stop, _) in w.Stops)
            {
                Assert.AreEqual(1, stop.Lane, "stops are on the right");
                if (!stop.Viewpoint) continue;
                viewpoints++;
                Assert.IsTrue(MountainCity.IsHighway(EnvironmentKind.Baguio, stop.At));
                Assert.AreEqual(1, MountainCity.DropSide(stop.At), "the view is over the drop on the right");
                Assert.AreEqual(PassengerRoute.ViewpointName, stop.Name);
            }
            Assert.That(viewpoints, Is.InRange(1, 2), "a MINES VIEW lay-by on the right-drop highway");
            Assert.IsEmpty(hits, "a careful driver gets through Baguio");
        }

        [Test]
        public void RivalJeepneysOnlyRaceOnCityRoads()
        {
            int Rivals(EnvironmentKind env, out List<string> hits)
            {
                int n = 0;
                hits = new List<string>();
                for (int seed = 1; seed <= 3; seed++)
                {
                    var (h, _, _, _, _, _, w) = Simulate(seed, 5000, env);
                    hits.AddRange(h);
                    if (w.Spawned.TryGetValue(HazardKind.RivalJeepney, out var c)) n += c;
                    foreach (var o in w.Objs) if (o.Kind == HazardKind.RivalJeepney) Assert.Greater(o.Speed, 0f, "a rival drives your way");
                }
                return n;
            }
            foreach (var env in new[] { EnvironmentKind.Manila, EnvironmentKind.Edsa })
            {
                Assert.Greater(Rivals(env, out var hits), 0, $"{env}: agawan races happen");
                Assert.IsEmpty(hits, $"{env}: a careful driver still gets through");
            }
            foreach (var env in new[] { EnvironmentKind.Provincial, EnvironmentKind.Mountain, EnvironmentKind.Baguio, EnvironmentKind.Beach })
                Assert.AreEqual(0, Rivals(env, out _), $"{env}: no races on two-lane roads");
        }

        [Test]
        public void MountainHasMuchLessTraffic()
        {
            int Vehicles(EnvironmentKind env)
            {
                int n = 0;
                for (int seed = 1; seed <= 3; seed++)
                {
                    var (_, _, _, _, _, _, w) = Simulate(seed, 3000, env);
                    foreach (var kv in w.Spawned) if (HazardCatalog.IsMoving(kv.Key)) n += kv.Value;
                }
                return n;
            }
            int manila = Vehicles(EnvironmentKind.Manila), mountain = Vehicles(EnvironmentKind.Mountain);
            Assert.Less(mountain, manila * 0.6f, $"mountain {mountain} vs manila {manila} vehicles");
            Assert.Greater(mountain, 0);
        }

        [Test]
        public void NoRowOfConesAcrossAllLanes()
        {
            var cfg = new BalanceConfig();
            var world = new MockWorld();
            var rng = new GameRandom(42);
            var director = new SpawnDirector(cfg, rng, world, new PassengerRoute(cfg, rng));
            for (float d = 0; d < 5000; d += 0.5f) { world.Distance = d; director.Update(d, cfg.SpeedAt(d)); }
            var byZ = new Dictionary<int, HashSet<int>>();
            foreach (var o in world.Objs)
            {
                if (HazardCatalog.Get(o.Kind).Soft || o.Speed > 0) continue;
                int key = (int)Math.Round(o.W / 2f);
                if (!byZ.TryGetValue(key, out var set)) byZ[key] = set = new HashSet<int>();
                set.Add(o.Lane);
            }
            foreach (var kv in byZ) Assert.Less(kv.Value.Count, cfg.laneCount, $"solid wall at z={kv.Key}");
        }
    }
}
