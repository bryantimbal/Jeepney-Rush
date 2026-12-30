using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    public enum CoinFormation { Line, Arc, Zigzag }

    /// <summary>What the director needs from the world. Implemented by Unity managers and by test mocks.</summary>
    public interface ISpawnSink
    {
        void CollectBlockers(List<PredictBlocker> output);
        /// <summary>Lanes the player currently occupies (two while changing lanes).</summary>
        IReadOnlyList<int> PlayerLanes { get; }
        /// <param name="solid">Soft hazard that should still be planned as lane-blocking (unused for now).</param>
        void SpawnHazard(HazardKind kind, int lane, float z, float speed, bool solid);
        /// <param name="lane">Start lane; Zigzag alternates toward <paramref name="lane2"/>.</param>
        void SpawnCoins(CoinFormation formation, int lane, int lane2, float z, int count, float spacing);
        void SpawnStop(PassengerStop stop, float z);
        void SpawnPowerUp(PowerUpKind kind, int lane, float z);
        /// <summary>A gem pickup (premium currency) floating over a lane.</summary>
        void SpawnGem(int lane, float z);
        /// <summary>A parol token (Christmas event).</summary>
        void SpawnParol(int lane, float z);
        /// <summary>A sticker-album postcard (at most one a run).</summary>
        void SpawnPostcard(int lane, float z);
        void SpawnStation(GasStation station, float z);
        void SpawnIntersection(Intersection intersection, float z);
        /// <summary>A PABILI stall on the right curb (newer routes): stop there for a rider's errand.</summary>
        void SpawnPabili(PabiliStop stall, float z);
        /// <summary>LIBRENG GAS: a floating gas container worth <paramref name="litres"/> (see <see cref="FreeGas"/>).</summary>
        void SpawnFreeGas(int lane, float z, float litres);
    }

    /// <summary>
    /// Procedural level generation in "world distance" (metres since the run
    /// started). Every candidate row is validated with LaneOccupancy so the road is
    /// never impossible, and passenger stops reserve their curb lane.
    /// </summary>
    public sealed class SpawnDirector
    {
        private enum Pattern { Breather, Single, Vehicle, Double, HumpRow, Convoy, Roadwork, Parked, Weaver, Flood, Mud, Jam }

        private struct Candidate
        {
            public HazardKind Kind;
            public int Lane;
            public float Dz; // offset from the row (negative = further ahead)
            public float Speed;
            public bool Solid;
            /// <summary>Standing at a red light now (pulls away at <see cref="Speed"/> later).</summary>
            public bool Waiting;
        }

        private enum ZoneKind { Crossing, Stop, Station, Race, Pabili }
        private struct Reservation { public int Lane; public float From, To; public ZoneKind Kind; }
        /// <summary>A gas station never stands in front of (or right after) a PARA stop on either side of the road.</summary>
        public const float StationStopGap = 60f;

        private readonly BalanceConfig _cfg;
        private readonly GameRandom _rng;
        private readonly ISpawnSink _sink;
        private readonly PassengerRoute _route;
        private readonly List<Reservation> _reservations = new List<Reservation>();
        private readonly List<PassengerStop> _pendingStops = new List<PassengerStop>();
        private readonly List<PredictBlocker> _blockers = new List<PredictBlocker>();
        private readonly List<LaneInterval> _intervals = new List<LaneInterval>();
        private readonly List<Candidate> _cands = new List<Candidate>();
        private float _nextStopAt = 120f;
        private readonly List<GasStation> _pendingStations = new List<GasStation>();
        private int _stationIds;
        /// <summary>World distance of the next gas station that has not been spawned or is still ahead.</summary>
        public float NextStationAt { get; private set; }
        /// <summary>Run distance of the next passenger stop not yet planned on the road.</summary>
        public float NextStopAt => _nextStopAt;
        public int StationsPlaced { get; private set; }
        private readonly List<Intersection> _pendingCrossings = new List<Intersection>();
        /// <summary>World positions of the stop lines of the crossings ahead (planned or placed).</summary>
        private readonly List<float> _lightLines = new List<float>();
        private readonly bool _redLights;
        private float _nextCrossingAt;
        private int _crossingIds;
        public int IntersectionsPlaced { get; private set; }
        private float _nextPowerUpAt;
        // road gems use their own random stream so adding them didn't change any existing layout
        private readonly GameRandom _gemRng;
        private float _nextGemAt, _nextBoostAt;
        /// <summary>Extra TURBO booster pickups (stored, used on demand) – own schedule on the same side stream.</summary>
        public const float BoostSpacingMin = 380f, BoostSpacingMax = 650f;
        public int BoostsPlaced { get; private set; }
        // road events: extra validated rows between normal rows, on their own random stream
        private readonly GameRandom _eventRng;
        /// <summary>Side stream for the extra oncoming traffic on two-way roads (keeps the main sequence unchanged).</summary>
        private readonly GameRandom _oncomingRng;
        /// <summary>Side stream for the extra city traffic (Manila streets, EDSA).</summary>
        private readonly GameRandom _cityRng;
        public int ExtraTrafficPlaced { get; private set; }
        public int OncomingPlaced { get; private set; }
        /// <summary>True if it is (or is about to be) night where events are being placed. Null = daytime.</summary>
        public Func<bool> IsNight;
        public const float OncomingChance = 0.6f;
        private int _lastViewpointStretch = -1;
        /// <summary>Is there a blind hairpin around this world distance? No oncoming traffic is added there.</summary>
        public Func<float, bool> BlindBend;
        private float _nextEventAt;
        private readonly List<RoadEvents.Piece> _pieces = new List<RoadEvents.Piece>();
        public int EventsPlaced { get; private set; }
        public readonly List<RoadEventKind> EventLog = new List<RoadEventKind>();
        // Sa Aming Nayon: village events met this run (boosted until met), and one that did not fit its
        // gap (kept and tried again at the next gaps instead of re-rolled, so the big ones still happen)
        private readonly HashSet<RoadEventKind> _villageMet = new HashSet<RoadEventKind>();
        private RoadEventKind? _villageRetry;
        private int _villageRetries;
        private const int VillageMaxRetries = 6;

        /// <summary>
        /// Daylight is short (the run's first ~2.5 minutes, then again after the night), so the village
        /// events that only happen by day and not yet met this run go first while it is light: palay
        /// drying first (it also needs dry weather, its window is the rarest), then the bayanihan and
        /// street basketball in either order. The videoke goes on into the night.
        /// </summary>
        private RoadEventKind? FirstDaylightVillage(bool dry, RouteSection section)
        {
            if (!_villageMet.Contains(RoadEventKind.Palay) && RoadEvents.Fits(RoadEventKind.Palay, false, dry, section)) return RoadEventKind.Palay;
            bool a = !_villageMet.Contains(RoadEventKind.Bayanihan) && RoadEvents.Fits(RoadEventKind.Bayanihan, false, dry, section);
            bool c = !_villageMet.Contains(RoadEventKind.StreetBasketball) && RoadEvents.Fits(RoadEventKind.StreetBasketball, false, dry, section);
            if (a && c) return _eventRng.Chance(0.5) ? RoadEventKind.Bayanihan : RoadEventKind.StreetBasketball;
            if (a) return RoadEventKind.Bayanihan;
            if (c) return RoadEventKind.StreetBasketball;
            return null;
        }
        /// <summary>Gems this run may still place (per-run and daily caps; set by the session).</summary>
        public int GemBudget = RoadGems.MaxPerRun;
        public int GemsPlaced { get; private set; }
        /// <summary>Christmas event: parol tokens this run may place (0 = no event).</summary>
        public int ParolBudget;
        public int ParolsPlaced { get; private set; }
        /// <summary>Sticker album: place a postcard once the road passes <see cref="PostcardAt"/> (budget 0 or 1).</summary>
        public int PostcardBudget;
        public float PostcardAt = Album.MinDistance + 200f;
        public int PostcardsPlaced { get; private set; }
        private float _nextParolAt = ChristmasEvent.FirstParolAt;
        private GameRandom _parolRng;
        private readonly float[] _traffic;
        private readonly Func<float, float> _wetness;
        private readonly Func<float, float> _jam;
        private float _rowJam, _trafficRef;
        private readonly bool _jamAware;
        private readonly EnvironmentKind _env;
        private readonly bool _twoWay;
        private readonly float _density;
        /// <summary>Game mode tuning: traffic density multiplier and extra people per stop (Rush Hour / Night Shift).</summary>
        public float DensityScale = 1f;
        public int ExtraWaiting;
        private float _planWet;
        /// <summary>Slow traffic can take a long time to reach the player; plan that far ahead.</summary>
        public const float MaxHorizon = 30f;

        public float Cursor = 50f;
        public int Rejected { get; private set; }
        public int RowsPlaced { get; private set; }

        public int PowerUpsPlaced { get; private set; }

        /// <param name="wetness">Weather wetness (0..1) at a world distance; floods only appear on wet roads.</param>
        /// <param name="jam">Traffic-jam strength (0..1) at a world distance (EDSA rush hour).</param>
        public SpawnDirector(BalanceConfig cfg, GameRandom rng, ISpawnSink sink, PassengerRoute route, EnvironmentKind environment = EnvironmentKind.Manila, Func<float, float> wetness = null, Func<float, float> jam = null)
        {
            _cfg = cfg; _rng = rng; _sink = sink; _route = route;
            _gemRng = rng.Fork(0x6E3D5A11u);
            _parolRng = rng.Fork(0x9A801C25u); // own stream: parols never change the normal layout
            _nextGemAt = RoadGems.FirstAt + _gemRng.Range(0, 250);
            _nextBoostAt = 300f + _gemRng.Range(0, 200);
            _eventRng = rng.Fork(0x3E7A1C55u);
            _oncomingRng = rng.Fork(0x0C0A1B2Du);
            _cityRng = rng.Fork(0x7AF1C0DEu);
            _lightRng = rng.Fork(0x11E7A5EDu);
            _nextEventAt = RoadEvents.FirstAt + _eventRng.Range(0, 120);
            _wetness = wetness ?? (_ => 0f);
            _jam = jam ?? (_ => 0f);
            _jamAware = jam != null && Environments.JamIntensity(environment) > 0;
            _traffic = Environments.TrafficWeights(environment);
            _env = environment;
            _redLights = Environments.RedLightTraffic(environment) && Environments.Intersections(environment);
            _twoWay = Environments.TwoWay(environment);
            _density = Environments.TrafficDensity(environment);
            _nextPowerUpAt = 200f + _rng.Range(0, 150);
            NextStationAt = cfg.firstStationAt + _rng.Range(0, 150);
            _nextCrossingAt = cfg.firstIntersectionAt + _rng.Range(0, 120);
            _rivalRng = rng.Fork(0x4A6A3B17u); // own stream: rivals never change the normal layout
            _rivalsOn = RivalRules.Allowed(environment, cfg.laneCount);
            // newer routes and typhoon hazards: their own stream, so older routes keep their layouts
            _routeRng = rng.Fork(0x80B7E5A1u);
            _pabiliOn = PabiliRules.Has(environment);
            _nextPabiliAt = PabiliRules.FirstAt + _routeRng.Range(0, 200);
            _gasRng = rng.Fork(0x6A5F12EEu); // own stream: free gas never changes the rest of the road
            PlanStops();
            PlanStation(NextStationAt);
            PlanCrossings(0);
        }

        // ---- LIBRENG GAS · Fuel Subsidy
        private struct FreeGasSpot { public float At, Litres; public bool Bridge; }
        private readonly GameRandom _gasRng;
        private readonly List<FreeGasSpot> _freeGas = new List<FreeGasSpot>();
        private float _bridgeScan;
        public int FreeGasPlaced { get; private set; }
        /// <summary>World positions of the free gas containers placed so far (tests).</summary>
        public readonly List<float> FreeGasLog = new List<float>();

        /// <summary>Between two stations: maybe one container about halfway (not on the San Juanico Bridge, which has its own).</summary>
        private void PlanRoadGas(float from, float to)
        {
            bool roll = _gasRng.Chance(FreeGas.RoadChance);
            float at = from + (to - from) * _gasRng.Range(0.45f, 0.6f);
            // a gap that takes in the San Juanico Bridge is the longest drive in the game: always one
            // container, just past the far end of the bridge (which has its own two)
            float bridgeEnd = -1f;
            for (float w = from; w < to; w += 20f)
            {
                float u = RouteSections.SanJuanicoU(_env, w);
                if (u >= 0f) { bridgeEnd = w - u + RouteSections.SjLength; break; }
            }
            if (bridgeEnd > 0f) { roll = true; at = bridgeEnd + 150f; }
            if (!roll || to - from < 600f || at > to - 200f) return;
            AddGasSpot(new FreeGasSpot { At = at, Litres = FreeGas.RoadLitres });
        }

        /// <summary>Samar-Leyte: two containers over every crossing of the San Juanico Bridge (a third and two thirds across).</summary>
        private void PlanBridgeGas(float until)
        {
            if (_env != EnvironmentKind.SamarLeyte) return;
            for (; _bridgeScan < until; _bridgeScan += 10f)
            {
                if (RouteSections.SanJuanicoU(_env, _bridgeScan) < 0f || RouteSections.SanJuanicoU(_env, _bridgeScan - 10f) >= 0f && _bridgeScan > 0f) continue;
                float start = _bridgeScan - RouteSections.SanJuanicoU(_env, _bridgeScan); // where this crossing begins
                AddGasSpot(new FreeGasSpot { At = start + RouteSections.SjLength / 3f, Litres = FreeGas.BridgeLitres, Bridge = true });
                AddGasSpot(new FreeGasSpot { At = start + RouteSections.SjLength * 2f / 3f, Litres = FreeGas.BridgeLitres, Bridge = true });
            }
        }

        private void AddGasSpot(FreeGasSpot g)
        {
            int i = 0;
            while (i < _freeGas.Count && _freeGas[i].At <= g.At) i++;
            _freeGas.Insert(i, g);
        }

        /// <summary>
        /// The road has reached the next container: put it in the middle of this row's gap, in a lane you can
        /// reach safely (your own lane on two-way roads). True if one was placed (the row then skips its
        /// power-up, gem and booster, so pickups never pile up).
        /// </summary>
        private bool TryPlaceFreeGas(float rowZ, float distance, float speed, float gap)
        {
            PlanBridgeGas(Cursor + 400f);
            if (_freeGas.Count == 0) return false;
            var g = _freeGas[0];
            float z = rowZ - gap * 0.65f, w = distance - z;
            if (w < g.At - gap) return false; // not there yet
            bool tooLate = g.Bridge ? !RouteSections.OnSanJuanico(_env, w + 30f) : w > g.At + FreeGas.GiveUpAfter;
            if (tooLate) { _freeGas.RemoveAt(0); return false; }
            if (g.Bridge && !RouteSections.OnSanJuanico(_env, w)) return false;
            _blockers.Clear();
            _sink.CollectBlockers(_blockers);
            MarkLights(_blockers, _distance, speed);
            LaneOccupancy.BlockedIntervals(_blockers, speed, MaxHorizon, _cfg.playerHalfLength, _intervals);
            foreach (var b in _blockers)
                if (b.Soft)
                {
                    float tj = -b.Z / Math.Max(1f, speed);
                    _intervals.Add(new LaneInterval { Lane = b.Lane, T0 = tj - 0.4f, T1 = tj + 0.4f });
                }
            float t = -z / Math.Max(1f, speed);
            int start = _gasRng.Int(0, _cfg.laneCount - 1);
            for (int i = 0; i < _cfg.laneCount; i++)
            {
                int l = (start + i) % _cfg.laneCount;
                if (Environments.TwoWay(_env) && l == Environments.OncomingLane) continue; // never in the oncoming lane
                if (!LaneOccupancy.LaneClear(_intervals, l, t - 0.5f, t + 0.5f) || Reserved(l, w, 3)) continue;
                _sink.SpawnFreeGas(l, z, g.Litres);
                _freeGas.RemoveAt(0);
                FreeGasPlaced++;
                FreeGasLog.Add(w);
                return true;
            }
            return false; // blocked here: the next row tries again
        }

        // ---- agawan ng pasahero
        private readonly GameRandom _rivalRng;
        private bool _rivalsOn;
        private float _lastRivalAt = -1e6f;
        public int RivalsPlaced { get; private set; }
        /// <summary>Off for the walkthrough (and on two-lane roads, where it is never on).</summary>
        public bool RivalsEnabled { get => _rivalsOn; set => _rivalsOn = value && RivalRules.Allowed(_env, _cfg.laneCount); }

        private void MarkRival(PassengerStop stop)
        {
            if (!_rivalsOn || stop.Viewpoint || stop.At < RivalRules.FirstAt || stop.At - _lastRivalAt < RivalRules.MinGap || stop.Waiting < RivalRules.MinWaiting) return;
            if (!_rivalRng.Chance(RivalRules.Chance)) return;
            // the rival's road: from where it appears to the stop, in the stop's lane
            float from = stop.At - RivalRules.LaneAhead, to = stop.At + _cfg.stopZoneLength / 2 + 6;
            foreach (var r in _reservations) if (r.Lane == stop.Lane && r.To > from && r.From < to) return; // a crossroads / gas station on the way
            stop.Rival = _rivalRng.Int(0, RivalRules.Names.Length - 1);
            _lastRivalAt = stop.At;
            // keep that lane free of new traffic and obstacles, so the race can start
            _reservations.Add(new Reservation { Lane = stop.Lane, From = from, To = to, Kind = ZoneKind.Race });
        }

        /// <summary>
        /// Sends the rival out once its stop is <see cref="RivalRules.StopAhead"/> m ahead: in the stop's
        /// curb lane, <see cref="RivalRules.SpawnAhead"/> m ahead of the jeepney, at a steady speed. Only
        /// when that lane is clear all the way to the stop and the road stays passable (at cruise and on
        /// GAS); otherwise it tries again next frame, and gives up when the window has passed.
        /// </summary>
        private void TryRival(float distance, float speed)
        {
            if (!_rivalsOn) return;
            foreach (var s in _route.Stops)
            {
                if (s.Rival < 0 || s.RivalDone || s.Resolved) continue;
                float ahead = s.At - distance;
                if (ahead > RivalRules.StopAhead + RivalRules.Window) continue;
                if (ahead < RivalRules.StopAhead - RivalRules.Window || s.Waiting < RivalRules.MinWaiting) { s.RivalDone = true; s.Rival = -1; continue; }
                var def = HazardCatalog.Get(HazardKind.RivalJeepney);
                float w = distance + RivalRules.SpawnFront(ahead, _cfg.stopZoneLength, _cfg.playerHalfLength) - def.HalfLength, v = speed * RivalRules.SpeedFactor;
                // it never drives through a crossroads, a gas station or another stop on the way
                foreach (var r in _reservations)
                    if (r.Lane == s.Lane && r.To > w - def.HalfLength && r.From < s.At && !((r.Kind == ZoneKind.Stop || r.Kind == ZoneKind.Race) && r.From <= s.At && r.To >= s.At)) return;
                _blockers.Clear();
                _sink.CollectBlockers(_blockers);
                foreach (var b in _blockers)
                {
                    if (b.Soft || (b.Lane != s.Lane && b.Lane2 != s.Lane)) continue;
                    float bw = distance - b.Z;
                    if (bw > w - def.HalfLength - b.HalfLength - 12f && bw < s.At + _cfg.stopZoneLength) return; // something in the race lane
                }
                _blockers.Add(new PredictBlocker(s.Lane, distance - w, def.HalfLength, v, false));
                if (!PassableAt(speed) || !PassableAt(speed * _cfg.gasMultiplier)) return;
                _sink.SpawnHazard(HazardKind.RivalJeepney, s.Lane, distance - w, v, true);
                s.RivalDone = true;
                RivalsPlaced++;
                // keep the race lane free of new traffic and obstacles until the stop
                _reservations.Add(new Reservation { Lane = s.Lane, From = w - def.HalfLength - 6f, To = s.At + _cfg.stopZoneLength / 2 + 6, Kind = ZoneKind.Race });
                return;
            }
        }

        private float _distance, _speed;

        public void Update(float distance, float speed)
        {
            _distance = distance;
            _speed = speed;
            _lightLines.RemoveAll(w => w < distance - 60f);
            // wet roads make steering slower: plan with the worst wetness in the look-ahead window
            _planWet = Math.Max(_wetness(distance), Math.Max(_wetness(distance + 150), _wetness(distance + 400)));
            PlanStops();
            for (int i = _pendingStops.Count - 1; i >= 0; i--)
            {
                var s = _pendingStops[i];
                if (s.At - _cfg.stopZoneLength / 2 - 10 < distance + _cfg.spawnAhead)
                {
                    _sink.SpawnStop(s, -(s.At - distance));
                    _pendingStops.RemoveAt(i);
                }
            }
            for (int i = _pendingStations.Count - 1; i >= 0; i--)
            {
                var st = _pendingStations[i];
                if (st.At - _cfg.stationZoneLength / 2 - 10 < distance + _cfg.spawnAhead)
                {
                    _sink.SpawnStation(st, -(st.At - distance));
                    _pendingStations.RemoveAt(i);
                    StationsPlaced++;
                }
            }
            TryRival(distance, speed);
            TryBridgeOncoming(distance, speed);
            PlanPabili(distance);
            for (int i = _pendingPabili.Count - 1; i >= 0; i--)
            {
                var p = _pendingPabili[i];
                if (p.At - PabiliRules.ZoneLength / 2 - 10 < distance + _cfg.spawnAhead)
                {
                    _sink.SpawnPabili(p, -(p.At - distance));
                    _pendingPabili.RemoveAt(i);
                    PabiliPlaced++;
                }
            }
            PlanCrossings(distance);
            for (int i = _pendingCrossings.Count - 1; i >= 0; i--)
            {
                var x = _pendingCrossings[i];
                if (x.At - 20 < distance + _cfg.spawnAhead)
                {
                    PlanLightQueue(x, distance, speed);
                    _sink.SpawnIntersection(x, -(x.At - distance));
                    _pendingCrossings.RemoveAt(i);
                    IntersectionsPlaced++;
                }
            }
            // once the jeepney is past the current station, plan the next one
            if (distance > NextStationAt + 20f)
            {
                float prev = NextStationAt;
                NextStationAt += _rng.Range(_cfg.stationSpacingMin, _cfg.stationSpacingMax) * Environments.StationSpacingScale(_env);
                PlanStation(NextStationAt);
                PlanRoadGas(prev, NextStationAt);
            }
            int guard = 0;
            while (Cursor < distance + _cfg.spawnAhead && guard++ < 8) GenerateRow(distance, speed);
            _reservations.RemoveAll(r => r.To < distance - 20);
        }

        private bool Overlaps(int lane, float from, float to)
        {
            // a race lane doesn't push stops, stations or crossroads around: the race is skipped instead
            foreach (var r in _reservations) if (r.Lane == lane && r.Kind != ZoneKind.Race && from < r.To && to > r.From) return true;
            return false;
        }

        private bool NearKind(ZoneKind kind, float from, float to)
        {
            foreach (var r in _reservations) if (r.Kind == kind && from < r.To && to > r.From) return true;
            return false;
        }

        /// <summary>
        /// Big-city routes: no PARA stop or gas station this far (m) past a crossing, where the traffic let go by a
        /// green light would drive through it ahead of you.
        /// </summary>
        public const float LightClearance = 150f;

        private readonly List<PredictBlocker> _onRoad = new List<PredictBlocker>();

        /// <summary>
        /// A zone planned where traffic is already on the road: would any of it drive into [from, to] (world) in
        /// <paramref name="lane"/> before you catch up with it (allowing for red lights on the way)?
        /// </summary>
        private bool TrafficDrivesThrough(int lane, float from, float to)
        {
            if (from > _distance + _cfg.spawnAhead + 400f) return false; // nothing placed that far ahead yet
            _onRoad.Clear();
            _sink.CollectBlockers(_onRoad);
            float v = Math.Max(1f, _speed);
            foreach (var b in _onRoad)
            {
                float s = Math.Max(b.Free, b.Speed);
                if (b.Soft || b.Lane != lane && b.Lane2 != lane || s <= 0.01f || b.Z > 0f) continue;
                float t = -b.Z / Math.Max(0.5f, v - s), meetAt = _distance + v * t;
                foreach (float line in _lightLines) if (line > _distance && line < meetAt) t += _cfg.lightRed + _cfg.lightYellow;
                float w0 = _distance - b.Z;
                float ta = (from - b.HalfLength - w0) / s, tb = (to + b.HalfLength - w0) / s;
                if (ta < t + ZoneMargin && tb > 0f) return true;
            }
            return false;
        }

        private bool AfterLight(float start) => _redLights && NearKind(ZoneKind.Crossing, start - LightClearance, start);

        private bool OverlapsAny(float from, float to)
        {
            for (int l = 0; l < _cfg.laneCount; l++) if (Overlaps(l, from, to)) return true;
            return false;
        }

        /// <summary>Signalised intersections: every lane is kept clear from the approach to the far side.</summary>
        private void PlanCrossings(float distance)
        {
            if (!Environments.Intersections(_env)) return;
            while (_nextCrossingAt < distance + _cfg.spawnAhead + 600f)
            {
                float at = _nextCrossingAt;
                int guard = 0;
                while ((OverlapsAny(at - TrafficLightRules.StopLineOffset - 40, at + TrafficLightRules.HalfBox + 15 + (_redLights ? LightClearance : 0f))
                        || RouteSections.TouchesCrossing(_env, at - TrafficLightRules.StopLineOffset - 60, at + TrafficLightRules.HalfBox + 30)) && guard++ < 60) at += 40f; // no crossroads on a bridge
                // Baguio: crossroads only in town (Session Road), never out on the mountain highway
                if (!MountainCity.TownSpan(_env, at - TrafficLightRules.StopLineOffset - 40, at + TrafficLightRules.HalfBox + 20))
                {
                    _nextCrossingAt = MountainCity.NextTownStart(at) + 90f + _rng.Range(0, 120);
                    continue;
                }
                var x = new Intersection { Id = ++_crossingIds, At = at, Phase = _rng.Range(0, 30f) };
                _pendingCrossings.Add(x);
                _lightLines.Add(at - TrafficLightRules.StopLineOffset);
                for (int l = 0; l < _cfg.laneCount; l++)
                    _reservations.Add(new Reservation { Lane = l, From = at - TrafficLightRules.StopLineOffset - 22, To = at + TrafficLightRules.HalfBox + 6, Kind = ZoneKind.Crossing });
                _nextCrossingAt = MountainCity.Has(_env)
                    ? at + _rng.Range(170f, 230f) // Session Road: short city blocks, two crossings per town stretch
                    : at + _rng.Range(_cfg.intersectionSpacingMin, _cfg.intersectionSpacingMax) * Environments.IntersectionSpacingScale(_env);
            }
        }

        /// <summary>Gas station in the right curb lane, shifted forward if a PARA stop is there.</summary>
        /// <summary>
        /// How many 40 m steps a stop or station may move forward to find a clear spot: enough to get past
        /// the whole 2.16 km San Juanico Bridge (it used to give up after 800 m and land on the bridge).
        /// </summary>
        private const int MaxPush = 70;
        /// <summary>Two stations are never closer than this (when one moves back before the bridge).</summary>
        private const float MinStationGap = 700f;
        private float _lastStationAt = -1000f;

        private void PlanStation(float at)
        {
            int lane = _cfg.laneCount - 1;
            float half = _cfg.stationZoneLength / 2;
            bool Bad(float a) => Overlaps(lane, a - half - 30, a + half + 12) || NearKind(ZoneKind.Stop, a - half - StationStopGap, a + half + StationStopGap) || AfterLight(a - half)
                    || TrafficDrivesThrough(lane, a - half - 22, a + half + 6)
                    || RouteSections.TouchesCrossing(_env, a - half - 20, a + half + 10);
            // Samar-Leyte: a station that would fall on the San Juanico Bridge moves back to just before it
            // (the last gas station before the 2.16 km crossing) rather than past it, which left 3.8 km without one
            float u = Math.Max(RouteSections.SanJuanicoU(_env, at - half - 20), RouteSections.SanJuanicoU(_env, at + half + 10));
            if (u >= 0f)
            {
                float back = at + half + 10 - u - half - 60f; // clear of the bridge's approach
                for (int g = 0; g < 15 && back > _lastStationAt + MinStationGap; g++, back -= 40f)
                    if (!Bad(back)) { at = back; break; }
            }
            int guard = 0;
            while (Bad(at) && guard++ < MaxPush) at += 40f;
            _lastStationAt = at;
            NextStationAt = at;
            var st = new GasStation { Id = ++_stationIds, At = at, Lane = lane };
            _pendingStations.Add(st);
            _reservations.Add(new Reservation { Lane = lane, From = at - half - 22, To = at + half + 6, Kind = ZoneKind.Station });
        }

        private void PlanStops()
        {
            while (_route.UpcomingCount() < 4) // passengers need future stops as destinations
            {
                int side = _rng.Chance(0.5) ? -1 : 1;
                if (Environments.TwoWay(_env)) side = 1; // the left lane is oncoming traffic: stops are on the right
                int lane = side < 0 ? 0 : _cfg.laneCount - 1;
                int g = 0;
                while ((Overlaps(lane, _nextStopAt - _cfg.stopZoneLength / 2 - 30, _nextStopAt + _cfg.stopZoneLength / 2 + 12)
                        || AfterLight(_nextStopAt - _cfg.stopZoneLength / 2)
                        || NearKind(ZoneKind.Station, _nextStopAt - _cfg.stopZoneLength / 2 - StationStopGap, _nextStopAt + _cfg.stopZoneLength / 2 + StationStopGap)
                        || RouteSections.TouchesCrossing(_env, _nextStopAt - _cfg.stopZoneLength / 2 - 20, _nextStopAt + _cfg.stopZoneLength / 2 + 10)) && g++ < MaxPush) _nextStopAt += 40f;
                var stop = _route.Plan(_nextStopAt, side, lane, Math.Max(1, _rng.Int(1, 4) + ExtraWaiting));
                // Baguio: the first stop on each highway stretch with the drop on your side is a
                // viewpoint lay-by (MINES VIEW): tourists wait there, stopping is optional
                int stretch = (int)Math.Floor(stop.At / MountainCity.Period);
                if (MountainCity.IsHighway(_env, stop.At) && MountainCity.DropSide(stop.At) > 0 && stretch != _lastViewpointStretch
                    && MountainCity.IsHighway(_env, stop.At - _cfg.stopZoneLength) && MountainCity.IsHighway(_env, stop.At + _cfg.stopZoneLength))
                {
                    _lastViewpointStretch = stretch;
                    _route.MakeViewpoint(stop);
                }
                MarkRival(stop);
                _pendingStops.Add(stop);
                _reservations.Add(new Reservation { Lane = lane, From = stop.At - _cfg.stopZoneLength / 2 - 22, To = stop.At + _cfg.stopZoneLength / 2 + 6, Kind = ZoneKind.Stop });
                _nextStopAt += _rng.Range(_cfg.stopSpacingMin, _cfg.stopSpacingMax) * Environments.StopSpacingScale(_env);
            }
        }

        /// <summary>
        /// True if a vehicle starting at world position <paramref name="w0"/> with forward speed
        /// <paramref name="s"/> occupies a stop zone in <paramref name="lane"/> at any moment before
        /// the jeepney catches up with it (time <paramref name="tMeet"/>).
        /// </summary>
        /// <summary>Seconds of slack in that check: the jeepney may get there a little later than planned (slowing for a stop, braking).</summary>
        public const float ZoneMargin = 1.5f;

        public bool CrossesReservation(int lane, float w0, float s, float halfLength, float tMeet)
        {
            foreach (var r in _reservations)
            {
                if (r.Lane != lane) continue;
                if (Math.Abs(s) < 0.01f) continue;
                if (_redLights && r.Kind == ZoneKind.Crossing) continue; // big-city routes: traffic drives up to the lights and waits there (MarkLights)
                // oncoming traffic (s < 0) enters at the far end of the zone
                float ta = (r.From - halfLength - w0) / s;
                float tb = (r.To + halfLength - w0) / s;
                if (Math.Min(ta, tb) < tMeet + ZoneMargin && Math.Max(ta, tb) > 0) return true;
            }
            return false;
        }

        /// <summary>For traffic lane changes: is a stop zone in this lane near world position w?</summary>
        public bool ZoneNear(int lane, float w, float margin)
        {
            foreach (var r in _reservations) if (r.Lane == lane && w + margin > r.From && w - margin < r.To) return true;
            return false;
        }

        private bool Reserved(int lane, float at, float halfLength, bool crossingsOk = false)
        {
            foreach (var r in _reservations) if (r.Lane == lane && !(crossingsOk && r.Kind == ZoneKind.Crossing) && at + halfLength > r.From && at - halfLength < r.To) return true;
            return false;
        }

        private void GenerateRow(float distance, float speed)
        {
            float d = _cfg.DifficultyAt(Cursor);
            float rowAt = Cursor;
            float z = -(rowAt - distance);
            _rowJam = _jam(rowAt);
            // traffic must stay clearly slower than the jeepney even after it slows for a jam
            _trafficRef = speed;
            if (_jamAware)
                for (float w = distance; w <= rowAt + 700f; w += 25f)
                    _trafficRef = Math.Min(_trafficRef, _cfg.SpeedAt(w) * JamRules.SpeedCap(_jam(w)));
            float gap = Math.Max(speed * _cfg.minReactionTime + _cfg.playerHalfLength * 2,
                (_cfg.maxRowGap + (_cfg.minRowGap - _cfg.maxRowGap) * d) * _rng.Range(0.85f, 1.2f) * JamRules.RowGapScale(_rowJam) * Environments.RowGapScale(_env));
            Cursor += gap;

            bool placed = false;
            Pattern lastPattern = Pattern.Breather;
            // the San Juanico Bridge: no overtaking and no stopping, so no obstacles or slow movers in your lane;
            // the bridge carries a moving queue in your lane and a steady stream the other way instead
            bool sanJuanico = _env == EnvironmentKind.SamarLeyte && RouteSections.NearSanJuanico(_env, rowAt, BridgeTrafficMargin);
            if (sanJuanico) { TryBridgeQueue(z, distance, speed); _cands.Clear(); }
            for (int attempt = 0; attempt < 4 && !placed && !sanJuanico; attempt++)
            {
                var pattern = attempt == 3 ? Pattern.Single : PickPattern(d, rowAt);
                lastPattern = pattern;
                BuildPattern(pattern, d, speed);
                if (_cands.Count == 0) break;
                if (Validate(z, distance, speed)) placed = true;
                else Rejected++;
            }
            if (placed)
            {
                RowsPlaced++;
                foreach (var c in _cands) _sink.SpawnHazard(c.Kind, c.Lane, z + c.Dz, c.Speed, c.Solid);
            }
            else _cands.Clear();
            if (Cursor >= _nextEventAt && rowAt > RoadEvents.FirstAt && !sanJuanico)
            {
                // halfway between this row and the next; a failed attempt simply waits for the next gap
                if (TryEventRow(z - gap * 0.5f, distance, speed)) _nextEventAt = Cursor + _eventRng.Range(RoadEvents.SpacingMin, RoadEvents.SpacingMax) * RoadEvents.SpacingScale(_env);
            }
            if (_env == EnvironmentKind.SamarLeyte)
            {
                // the highway's (and the bridge's) traffic, balanced between the two lanes
                if (!sanJuanico) foreach (float at in HighwayFlowAt) TryHighwayFlow(z - gap * at, distance, speed); // the bridge has its own queue
                foreach (float at in SamarLeyteOncomingAt) TryOncoming(z - gap * at, distance, speed);
            }
            else if (_twoWay) TryOncoming(z - gap * (_oncomingRng.Chance(0.5) ? 0.25f : 0.75f), distance, speed);
            if (_extraChance > 0 && _rowJam < 0.15f) TryExtraTraffic(z - gap * (_cityRng.Chance(0.5) ? 0.3f : 0.7f), distance, speed);
            TryRouteExtra(z - gap * (_routeRng.Chance(0.5) ? 0.4f : 0.6f), distance, speed);
            PlaceCoins(z, distance, speed, gap, placed && lastPattern == Pattern.HumpRow);
        }

        // ---- newer routes (kalesas, crowds, market stalls, sand, boulders) and typhoon hazards
        private readonly GameRandom _routeRng;
        private readonly List<PabiliStop> _pendingPabili = new List<PabiliStop>();
        private readonly bool _pabiliOn;
        private float _nextPabiliAt;
        private int _pabiliIds;
        public int PabiliPlaced { get; private set; }
        public int RouteExtrasPlaced { get; private set; }
        public int TyphoonHazardsPlaced { get; private set; }
        /// <summary>Quiapo crowds: multiplier for crossings (Friday devotion crowds). Set by the session.</summary>
        public float CrowdScale = 1f;
        /// <summary>Chinese New Year in Binondo (dragon dances join the road events). Set by the session.</summary>
        public bool ChineseNewYear;
        /// <summary>Kadayawan festival in Davao City (August): floats and street dancers join the road events. Set by the session.</summary>
        public bool Kadayawan;
        /// <summary>
        /// Mayon ashfall (Bicol): the same banks the session shows (a separate instance with the
        /// run's seed). Ash drifts lie on the road inside them and one face-mask stall stands in each.
        /// </summary>
        public AshfallBanks Ash;
        private int _maskBanks;
        public int MaskStallsPlaced { get; private set; }
        /// <summary>Count of each kind placed by <see cref="TryRouteExtra"/> (tests and tuning).</summary>
        public readonly Dictionary<HazardKind, int> RouteExtraLog = new Dictionary<HazardKind, int>();

        /// <summary>PABILI stalls: on the right curb, never on a stop, station, crossroads or another stall.</summary>
        private void PlanPabili(float distance)
        {
            if (!_pabiliOn) return;
            PlanMaskStalls(distance);
            while (_nextPabiliAt < distance + _cfg.spawnAhead + 400f)
            {
                float at = _nextPabiliAt;
                int lane = _cfg.laneCount - 1, guard = 0;
                float half = PabiliRules.ZoneLength / 2;
                while ((OverlapsAny(at - half - 30, at + half + 12) || PabiliRules.Item(_env, at - half - 20) != PabiliRules.Item(_env, at + half + 20)
                        || PabiliRules.Item(_env, at) == "") && guard++ < 40) at += 40f;
                _nextPabiliAt = at + _routeRng.Range(PabiliRules.SpacingMin, PabiliRules.SpacingMax);
                if (guard > 40) continue;
                var p = new PabiliStop { Id = ++_pabiliIds, At = at, Lane = lane, Item = PabiliRules.Item(_env, at) };
                _pendingPabili.Add(p);
                _reservations.Add(new Reservation { Lane = lane, From = at - half - 18, To = at + half + 6, Kind = ZoneKind.Pabili });
            }
        }

        /// <summary>One FACE MASK stall a little way into every ash bank (skipped if it can't fit inside the bank).</summary>
        private void PlanMaskStalls(float distance)
        {
            if (Ash == null) return;
            float horizon = distance + _cfg.spawnAhead + 400f;
            var banks = Ash.BanksTo(horizon);
            while (_maskBanks < banks.Count && banks[_maskBanks].from < horizon)
            {
                var (from, to) = banks[_maskBanks++];
                float half = PabiliRules.ZoneLength / 2, at = from + PabiliRules.MaskInto;
                int lane = _cfg.laneCount - 1, guard = 0;
                // never in the lahar channel (no stopping there) or on another stop, station or stall
                while ((OverlapsAny(at - half - 30, at + half + 12) || RouteSections.InChannel(_env, at - half - 20) || RouteSections.InChannel(_env, at + half + 20))
                       && guard++ < 6) at += 30f;
                if (guard > 6 || at + half + 20f > to) continue;
                _pendingPabili.Add(new PabiliStop { Id = ++_pabiliIds, At = at, Lane = lane, Item = PabiliRules.Mask });
                _reservations.Add(new Reservation { Lane = lane, From = at - half - 18, To = at + half + 6, Kind = ZoneKind.Pabili });
                MaskStallsPlaced++;
            }
        }

        /// <summary>
        /// One extra hazard between two rows, picked by the route section (kalesa, crowd, market
        /// stall, kariton, sand, boulders) or by a typhoon (fallen tree, yero, storm waves). Only
        /// placed if the road stays passable (same validation as every row).
        /// </summary>
        private void TryRouteExtra(float z, float distance, float speed)
        {
            float w = distance - z;
            if (w < 220f || _rowJam > 0.15f) return;
            var sec = RouteSections.At(_env, w);
            bool typhoon = TyphoonRules.On(_wetness(w)) && w >= WeatherSchedule.TyphoonFrom;
            HazardKind kind;
            int lane = _routeRng.Int(0, _cfg.laneCount - 1);
            int lane2 = -1;
            float roll = (float)_routeRng.Next();
            if (typhoon && roll < 0.42f)
            {
                float r2 = (float)_routeRng.Next();
                if (TyphoonRules.Waves(_env, w) && r2 < 0.3f) { kind = HazardKind.FloodPuddle; lane = TyphoonRules.SeaLane(_env, _cfg.laneCount); }
                else kind = r2 < 0.62f ? HazardKind.Yero : HazardKind.FallenTree;
                if (_twoWay && kind == HazardKind.FallenTree && lane == Environments.OncomingLane) lane = _cfg.laneCount - 1;
            }
            else if (Ash != null && Ash.DensityAt(w) >= AshfallBanks.DriftFrom)
            {
                // Mayon ashfall: drifts of ash across a lane (soft: they slow you and burst into a cloud)
                if (roll > 0.5f) return;
                kind = HazardKind.AshDrift;
            }
            else switch (sec)
            {
                case RouteSection.Intramuros: case RouteSection.Vigan:
                    if (roll > 0.42f) return;
                    kind = HazardKind.Kalesa;
                    if (_twoWay) lane = _cfg.laneCount - 1; // Vigan: kalesas go your way
                    break;
                case RouteSection.Paoay:
                    if (roll > 0.55f) return;
                    kind = HazardKind.SandPatch;
                    break;
                case RouteSection.Quiapo:
                    if (roll > 0.3f * CrowdScale) return;
                    kind = HazardKind.Crowd;
                    break;
                case RouteSection.Divisoria:
                    if (roll > 0.62f) return;
                    if (roll < 0.36f) { kind = HazardKind.MarketStall; lane = _routeRng.Chance(0.5) ? 0 : _cfg.laneCount - 1; }
                    else kind = HazardKind.Kariton;
                    break;
                case RouteSection.Lahar:
                    if (!RouteSections.InChannel(_env, w)) return;
                    if (_wetness(w) > 0.25f && roll < 0.35f) { kind = HazardKind.FloodWide; lane = (_cfg.laneCount - 1) / 2; break; } // rain: the stream runs deeper
                    if (roll > 0.8f) return;
                    kind = HazardKind.Rocks;
                    if (_routeRng.Chance(0.3)) lane2 = (lane + 1) % _cfg.laneCount;
                    break;
                case RouteSection.Bukid:
                    // farm road: a carabao cart bringing produce to the bayan, mud holes (more after
                    // rain), the odd rockfall from the cut bank
                    if (roll > 0.5f + 0.3f * _wetness(w)) return;
                    kind = roll < 0.14f ? HazardKind.CarabaoCart : roll < 0.22f ? HazardKind.Rocks : HazardKind.MudPatch;
                    if (kind == HazardKind.MudPatch && _routeRng.Chance(0.35)) lane2 = (lane + 1) % _cfg.laneCount;
                    break;
                case RouteSection.Barrio:
                    // the barrio: carts, the odd chickens crossing, lubak
                    if (roll > 0.4f) return;
                    kind = roll < 0.08f ? HazardKind.CarabaoCart : roll < 0.12f ? HazardKind.Chickens : HazardKind.Pothole;
                    break;
                default: return;
            }
            var def = HazardCatalog.Get(kind);
            float v = 0f;
            if (def.IsMoving) v = Math.Max(0.8f, Math.Min(_routeRng.Range(def.MinSpeed, def.MaxSpeed), speed * 0.5f));
            if (_twoWay && def.IsMoving && lane == Environments.OncomingLane) lane = _cfg.laneCount - 1; // slow movers keep to your side
            _cands.Clear();
            _cands.Add(new Candidate { Kind = kind, Lane = lane, Speed = v });
            if (lane2 >= 0 && lane2 != lane) _cands.Add(new Candidate { Kind = kind, Lane = lane2, Dz = -_routeRng.Range(4, 9) });
            if (Validate(z, distance, speed))
            {
                foreach (var c in _cands)
                {
                    _sink.SpawnHazard(c.Kind, c.Lane, z + c.Dz, c.Speed, c.Solid);
                    RouteExtraLog.TryGetValue(c.Kind, out int n);
                    RouteExtraLog[c.Kind] = n + 1;
                }
                if (typhoon && (kind == HazardKind.Yero || kind == HazardKind.FallenTree || kind == HazardKind.FloodPuddle)) TyphoonHazardsPlaced++;
                else RouteExtrasPlaced++;
            }
            _cands.Clear();
        }

        private static readonly HazardKind[] OncomingKinds =
            { HazardKind.Motorcycle, HazardKind.Motorcycle, HazardKind.Sedan, HazardKind.Truck, HazardKind.Bus, HazardKind.Tricycle, HazardKind.Suv };
        /// <summary>
        /// Samar-Leyte (the Maharlika Highway and the bridge): cargo trucks and provincial buses, cars and vans,
        /// jeepneys going the other way, tricycles and motorbikes.
        /// </summary>
        private static readonly HazardKind[] HighwayOncoming =
            { HazardKind.Truck, HazardKind.Truck, HazardKind.Truck, HazardKind.Bus, HazardKind.Bus, HazardKind.Sedan, HazardKind.Sedan, HazardKind.Suv, HazardKind.Suv,
              HazardKind.ParkedJeepney, HazardKind.ParkedJeepney, HazardKind.Tricycle, HazardKind.Motorcycle, HazardKind.Motorcycle };
        /// <summary>Samar-Leyte is a busy highway: up to two vehicles the other way between two rows (0.6 elsewhere, one), balanced by the traffic going your way (HighwayFlow).</summary>
        public const float SamarLeyteOncomingChance = 0.5f;
        /// <summary>Where between two rows (share of the gap) Samar-Leyte's oncoming vehicles are tried.</summary>
        private static readonly float[] SamarLeyteOncomingAt = { 0.25f, 0.75f };
        /// <summary>
        /// Samar-Leyte off the bridge: how often a vehicle going your way is tried between two rows, and how
        /// fast it goes (× your speed): cruising a little slower than you, so you close in on it slowly and can
        /// follow it or overtake when the other lane is clear.
        /// </summary>
        public const float HighwayFlowChance = 0.95f, HighwayFlowMin = 0.45f, HighwayFlowMax = 0.6f;
        private static readonly (HazardKind, float)[] HighwayFlowKinds =
            { (HazardKind.Truck, 2.5f), (HazardKind.Bus, 2f), (HazardKind.Sedan, 2f), (HazardKind.Suv, 2f), (HazardKind.Tricycle, 1f), (HazardKind.Motorcycle, 1.5f) };
        private static readonly float[] HighwayFlowAt = { 0.35f, 0.65f };
        public int HighwayFlowPlaced { get; private set; }

        /// <summary>Samar-Leyte: a truck, bus, car, van, tricycle or motorbike ahead in your lane, going your way. Validated like any traffic.</summary>
        private void TryHighwayFlow(float z, float distance, float speed)
        {
            if (!_oncomingRng.Chance(HighwayFlowChance)) return;
            var k = _oncomingRng.Weighted(HighwayFlowKinds);
            float v = Math.Max(3f, speed * _oncomingRng.Range(HighwayFlowMin, HighwayFlowMax));
            int lane = _cfg.laneCount - 1; // your side of the road
            _cands.Clear();
            _cands.Add(new Candidate { Kind = k, Lane = lane, Speed = v });
            if (Validate(z, distance, speed))
            {
                _sink.SpawnHazard(k, lane, z, _cands[0].Speed, false);
                HighwayFlowPlaced++;
            }
            _cands.Clear();
        }
        /// <summary>The bridge's own traffic starts this far before the deck and ends this far after it.</summary>
        public const float BridgeTrafficMargin = 30f;
        /// <summary>How often a row on the bridge carries a vehicle ahead in your lane, and how fast it goes (× your speed).</summary>
        public const float BridgeQueueChance = 0.7f, BridgeQueueMin = 0.92f, BridgeQueueMax = 1f;
        private static readonly (HazardKind, float)[] BridgeQueueKinds =
            { (HazardKind.Sedan, 3f), (HazardKind.Suv, 2.5f), (HazardKind.Bus, 1.5f), (HazardKind.Truck, 1.5f), (HazardKind.Motorcycle, 1f) };
        public int BridgeQueuePlaced { get; private set; }

        /// <summary>
        /// San Juanico: a car, van, bus or truck ahead in your lane that keeps pace with you (92–100% of your
        /// speed), so you follow it across instead of overtaking; if you catch up you ease off, never stop.
        /// Validated like any traffic; skipped if it can't be placed fairly.
        /// </summary>
        private void TryBridgeQueue(float z, float distance, float speed)
        {
            if (!_routeRng.Chance(BridgeQueueChance)) return;
            var k = _routeRng.Weighted(BridgeQueueKinds);
            float v = Math.Max(4f, speed * _routeRng.Range(BridgeQueueMin, BridgeQueueMax));
            int lane = _cfg.laneCount - 1; // your side of the road
            _cands.Clear();
            _cands.Add(new Candidate { Kind = k, Lane = lane, Speed = v });
            if (Validate(z, distance, speed))
            {
                _sink.SpawnHazard(k, lane, z, _cands[0].Speed, false);
                BridgeQueuePlaced++;
            }
            _cands.Clear();
        }

        /// <summary>Sa Aming Nayon: motorbikes, tricycles and the odd cargo truck; never a bus or a car.</summary>
        private static readonly HazardKind[] NayonOncoming =
            { HazardKind.Motorcycle, HazardKind.Motorcycle, HazardKind.Motorcycle, HazardKind.Tricycle, HazardKind.Tricycle, HazardKind.Truck };

        private float _extraChance => Environments.ExtraTrafficChance(_env);

        // ---- Sa Aming Nayon: the one-lane wooden bridge
        /// <summary>Share of bridges with an oncoming vehicle: whoever gets there first crosses first (see BridgeLate).</summary>
        public const float BridgeOncomingChance = 0.7f;
        private static readonly HazardKind[] BridgeOncoming = { HazardKind.Tricycle, HazardKind.Tricycle, HazardKind.Motorcycle, HazardKind.Truck };
        private float _bridgeHandled = -1f, _bridgeRolled = -1f;
        private bool _bridgeWanted;
        private HazardKind _bridgeKind;
        public int BridgeOncomingPlaced { get; private set; }
        /// <summary>On these bridges the oncoming vehicle arrives after you (every other bridge; no random draw, so the rest of the road is unchanged).</summary>
        public static bool BridgeLate(float bridgeStart) => ((int)Math.Round((bridgeStart - RouteSections.BridgeFirst) / RouteSections.BridgePeriod)) % 2 == 1;
        /// <summary>How much later than the jeepney the oncoming vehicle reaches the bridge on those (s).</summary>
        public const float BridgeLateBy = 2.5f;

        /// <summary>
        /// No rain anywhere near <paramref name="w"/> (and so no typhoon): sunny-day events can happen there.
        /// The weather is planned along the road, so it is the weather the jeepney will meet.
        /// </summary>
        private bool DryAround(float w)
        {
            for (float x = w - DryMargin; x <= w + DryMargin; x += 20f) if (_wetness(x) > 0f) return false;
            return true;
        }
        /// <summary>Palay, the videoke party and the bayanihan need this many metres of dry road either side.</summary>
        public const float DryMargin = 160f;

        /// <summary>
        /// Once per bridge, maybe an oncoming vehicle (a tricycle, a motorbike or a farm truck). Whoever reaches
        /// the bridge first crosses first: on every other bridge it is timed to reach the far end as the jeepney
        /// is about to reach the near end (it is on the bridge as you arrive, so you wait your turn); on the
        /// others it gets there <see cref="BridgeLateBy"/> s after you, so it stops at the far end and waits for
        /// you (runtime: TrafficFlow hold). Placed at the spawn horizon (never popping up in view) and validated
        /// like any oncoming vehicle; if it can't be placed fairly it is simply skipped.
        /// </summary>
        private void TryBridgeOncoming(float distance, float speed)
        {
            if (_env != EnvironmentKind.Nayon) return;
            float b = RouteSections.CurrentOrNextBridge(distance);
            if (b <= _bridgeHandled) return;
            if (b != _bridgeRolled)
            {
                _bridgeRolled = b;
                _bridgeWanted = _routeRng.Chance(BridgeOncomingChance);
                _bridgeKind = BridgeOncoming[_routeRng.Int(0, BridgeOncoming.Length - 1)];
            }
            if (!_bridgeWanted) { _bridgeHandled = b; return; }
            float v = OncomingSpeed(_bridgeKind);
            float near = b + RouteSections.DeckFrom, far = b + RouteSections.DeckTo;
            float t = (near - 8f - distance - _cfg.playerHalfLength) / Math.Max(4f, speed);
            if (t < 3f) { _bridgeHandled = b; return; } // too late for this one
            if (BridgeLate(b)) t += BridgeLateBy; // you get there first this time: it will wait for you
            float w0 = far + HazardCatalog.Get(_bridgeKind).HalfLength + v * t;
            if (w0 - distance > _cfg.spawnAhead) return; // not yet: it appears at the spawn horizon
            _cands.Clear();
            _cands.Add(new Candidate { Kind = _bridgeKind, Lane = Environments.OncomingLane, Speed = -v });
            float z = -(w0 - distance);
            if (Validate(z, distance, speed))
            {
                _sink.SpawnHazard(_bridgeKind, Environments.OncomingLane, z, _cands[0].Speed, false);
                BridgeOncomingPlaced++;
                OncomingPlaced++;
                _bridgeHandled = b;
            }
            else if (w0 - distance < _cfg.spawnAhead - 30f) _bridgeHandled = b; // the window has passed
            _cands.Clear();
        }

        /// <summary>Busy city road: one more vehicle between two rows (same direction), only if the road stays passable.</summary>
        private void TryExtraTraffic(float z, float distance, float speed)
        {
            if (!_cityRng.Chance(_extraChance)) return;
            var k = _cityRng.Weighted(new (HazardKind, float)[]
            {
                (HazardKind.Sedan, _traffic[0]), (HazardKind.Suv, _traffic[1]), (HazardKind.Tricycle, _traffic[2]), (HazardKind.Motorcycle, _traffic[3]),
                (HazardKind.Bus, _traffic[4]), (HazardKind.Truck, _traffic[5] * 0.6f),
            });
            var def = HazardCatalog.Get(k);
            float v = Math.Max(1.5f, Math.Min(_cityRng.Range(def.MinSpeed, def.MaxSpeed), (_jamAware ? _trafficRef : speed) * 0.55f));
            int lane = _cityRng.Int(0, _cfg.laneCount - 1);
            _cands.Clear();
            _cands.Add(new Candidate { Kind = k, Lane = lane, Speed = v });
            if (Validate(z, distance, speed))
            {
                _sink.SpawnHazard(k, lane, z, _cands[0].Speed, false);
                ExtraTrafficPlaced++;
            }
            _cands.Clear();
        }

        /// <summary>Two-way road: an oncoming vehicle in the left lane between two rows, only if it stays fair.</summary>
        private void TryOncoming(float z, float distance, float speed)
        {
            bool sl = _env == EnvironmentKind.SamarLeyte;
            if (!_oncomingRng.Chance(sl ? SamarLeyteOncomingChance : OncomingChance)) return;
            var kinds = _env == EnvironmentKind.Nayon ? NayonOncoming : sl ? HighwayOncoming : OncomingKinds;
            var k = kinds[_oncomingRng.Int(0, kinds.Length - 1)];
            if (BlindBend != null)
            {
                // never pops out right around a blind hairpin: not placed there, and not meeting the jeepney there
                float w = distance - z, v = OncomingSpeed(k);
                float meet = distance + (w - distance) * speed / Math.Max(1f, speed + v);
                if (BlindBend(w) || BlindBend(meet)) return;
            }
            _cands.Clear();
            _cands.Add(new Candidate { Kind = k, Lane = Environments.OncomingLane, Speed = -OncomingSpeed(k) });
            if (Validate(z, distance, speed))
            {
                _sink.SpawnHazard(k, Environments.OncomingLane, z, _cands[0].Speed, false);
                OncomingPlaced++;
            }
            _cands.Clear();
        }

        private Pattern PickPattern(float d, float at)
        {
            bool early = at < 300;
            bool humps = at >= _cfg.humpMinDistance && Environments.Humps(_env) && MountainCity.IsTown(_env, at); // no humps on the zigzag mountain road or Baguio's highway
            bool mountain = _env == EnvironmentKind.Mountain, nayon = _env == EnvironmentKind.Nayon;
            float k = _density * DensityScale;
            float wet = _wetness(at);
            float jam = _rowJam;
            if (jam > 0.15f) k *= 1f - 0.5f * jam; // the jam pattern takes over
            // two-lane road (one lane each way): rows that fill both lanes are rarer, single
            // obstacles and lone vehicles carry the road instead
            float two = _cfg.laneCount <= 2 ? 0.35f : 1f;
            return _rng.Weighted(new (Pattern, float)[]
            {
                (Pattern.Jam, jam > 0.15f ? 9f * jam * two : 0f),
                (Pattern.Breather, (0.9f - d * 0.6f) * (mountain ? 1.8f : 1f)),
                (Pattern.Single, mountain ? 2.6f : 2.2f),
                (Pattern.Vehicle, 2.6f * k),
                (Pattern.Double, (early ? 0.2f : 0.6f + 2.2f * d) * k * two),
                (Pattern.HumpRow, humps ? 0.45f + 0.5f * d : 0f),
                (Pattern.Flood, wet > 0.25f ? 1.0f + 2.0f * wet : 0f),
                (Pattern.Mud, mountain ? 1.6f + 1.4f * wet : nayon ? 0.9f + 1.8f * wet : 0f),
                (Pattern.Convoy, (early ? 0.3f : 0.9f + 0.5f * d) * k),
                (Pattern.Roadwork, mountain ? 0.35f : nayon ? 0.15f : 0.7f),
                (Pattern.Parked, 0.8f * k),
                (Pattern.Weaver, (early ? 0f : 0.4f + 0.9f * d) * k * two),
            });
        }

        /// <summary>Oncoming traffic speed (m/s) – a fixed table so the main random stream is unchanged.</summary>
        public static float OncomingSpeed(HazardKind k) =>
            k == HazardKind.Motorcycle ? 8f : k == HazardKind.Bus || k == HazardKind.Truck ? 5.5f : k == HazardKind.Tricycle ? 4.5f : 7f;

        private float TrafficSpeed(HazardKind k, float playerSpeed)
        {
            var def = HazardCatalog.Get(k);
            // in a jam everything crawls
            if (_rowJam > 0.15f && k != HazardKind.Motorcycle)
                return Math.Min(_rng.Range(JamRules.CrawlMin, JamRules.CrawlMax), Math.Max(1.2f, playerSpeed * 0.55f));
            // traffic is always clearly slower than the jeepney so it can be overtaken
            return Math.Max(1.5f, Math.Min(_rng.Range(def.MinSpeed, def.MaxSpeed), playerSpeed * 0.55f));
        }

        private HazardKind RandomVehicle(float d) => _rng.Weighted(new (HazardKind, float)[]
        {
            (HazardKind.Sedan, _traffic[0]), (HazardKind.Suv, _traffic[1]), (HazardKind.Tricycle, _traffic[2]), (HazardKind.Motorcycle, _traffic[3]),
            (HazardKind.Bus, _traffic[4] * (0.6f + d)), (HazardKind.Truck, _traffic[5] * (0.6f + d * 0.8f)),
        });

        private HazardKind RandomStatic() => _env == EnvironmentKind.Nayon
            ? _rng.Weighted(new (HazardKind, float)[]
            {
                // rocks and lubak on the dirt road; road works are rare out here
                (HazardKind.Rocks, 2.0f), (HazardKind.Pothole, 2.8f), (HazardKind.ConstructionSign, 0.3f),
            })
            : _env == EnvironmentKind.Mountain
            ? _rng.Weighted(new (HazardKind, float)[]
            {
                // landslide rocks and deep potholes; the odd road-works sign
                (HazardKind.Rocks, 2.2f), (HazardKind.Pothole, 2.4f), (HazardKind.ConstructionSign, 0.6f), (HazardKind.Barrier, 0.4f),
            })
            : _rng.Weighted(new (HazardKind, float)[]
            {
                (HazardKind.Cone, 1.6f), (HazardKind.Barrier, 1.6f), (HazardKind.Pothole, 1.4f), (HazardKind.ConstructionSign, 0.9f), (HazardKind.Roadblock, 0.9f),
            });

        private void BuildPattern(Pattern p, float d, float speed)
        {
            _cands.Clear();
            int lanes = _cfg.laneCount;
            int lane = _rng.Int(0, lanes - 1);
            int Other(int l) => (l + _rng.Int(1, lanes - 1)) % lanes;
            void Veh(HazardKind k, int l, float dz = 0)
            {
                float v = TrafficSpeed(k, _jamAware ? _trafficRef : speed);
                // two-way road: vehicles in the left lane come toward the jeepney
                if (_twoWay && l == Environments.OncomingLane) v = -OncomingSpeed(k);
                _cands.Add(new Candidate { Kind = k, Lane = l, Dz = dz, Speed = v });
            }
            void Stat(HazardKind k, int l, float dz = 0, bool solid = false) => _cands.Add(new Candidate { Kind = k, Lane = l, Dz = dz, Solid = solid });
            switch (p)
            {
                case Pattern.Breather: break;
                case Pattern.Single: Stat(RandomStatic(), lane); break;
                case Pattern.Vehicle: Veh(RandomVehicle(d), lane); break;
                case Pattern.Double:
                {
                    int l2 = Other(lane);
                    Veh(RandomVehicle(d), lane);
                    if (_rng.Chance(0.5)) Veh(RandomVehicle(d), l2, -_rng.Range(0, 8)); else Stat(RandomStatic(), l2);
                    break;
                }
                case Pattern.HumpRow:
                    // one speed hump across the whole road (centre lane holds the object)
                    Stat(HazardKind.SpeedHump, (lanes - 1) / 2);
                    break;
                case Pattern.Flood:
                    if (_wetness(Cursor) > 0.8f && _rng.Chance(0.35)) Stat(HazardKind.FloodWide, (lanes - 1) / 2);
                    else
                    {
                        Stat(HazardKind.FloodPuddle, lane);
                        if (_rng.Chance(0.4)) Stat(HazardKind.FloodPuddle, Other(lane), -_rng.Range(4, 12));
                    }
                    break;
                case Pattern.Mud:
                    // muddy patches across one or two lanes (soft: they slow you down)
                    Stat(HazardKind.MudPatch, lane);
                    if (_rng.Chance(0.45)) Stat(HazardKind.MudPatch, Other(lane), -_rng.Range(3, 10));
                    break;
                case Pattern.Convoy: Veh(_env == EnvironmentKind.Mountain || _env == EnvironmentKind.Nayon || !_rng.Chance(0.55) ? HazardKind.Truck : HazardKind.Bus, lane); break; // no buses on the barrio road
                case Pattern.Roadwork:
                    // a cone line leading to a road block
                    Stat(HazardKind.Roadblock, lane, -6f);
                    Stat(HazardKind.Cone, lane, 0f);
                    Stat(HazardKind.Cone, lane, 3.2f);
                    Stat(HazardKind.Cone, lane, 6.4f);
                    break;
                case Pattern.Parked:
                    Stat(_rng.Chance(0.5) && _env != EnvironmentKind.Nayon ? HazardKind.ParkedSedan : HazardKind.ParkedJeepney, _rng.Chance(0.5) ? 0 : lanes - 1);
                    break;
                case Pattern.Jam:
                {
                    // bumper-to-bumper: two lanes packed, the third sometimes filled a little further on
                    int l2 = Other(lane);
                    Veh(RandomVehicle(d), lane);
                    Veh(RandomVehicle(d), l2, -_rng.Range(0, 4));
                    if (_rng.Chance(0.5)) Veh(RandomVehicle(d), lane, -_rng.Range(9, 13));
                    if (_rng.Chance(0.2))
                    {
                        int l3 = 3 - lane - l2; // the remaining lane (3-lane road)
                        if (l3 >= 0 && l3 < lanes) Veh(RandomVehicle(d), l3, -_rng.Range(14, 22));
                    }
                    if (_rng.Chance(0.25)) Veh(HazardKind.Motorcycle, _rng.Int(0, lanes - 1), -_rng.Range(5, 18)); // motorbikes squeezing through
                    break;
                }
                case Pattern.Weaver:
                    Veh(HazardKind.Motorcycle, lane);
                    Veh(HazardKind.Motorcycle, Other(lane), -_rng.Range(6, 14));
                    break;
            }
        }

        private readonly List<PredictBlocker> _flowBlockers = new List<PredictBlocker>();
        public int FlowRejected { get; private set; }

        private static bool SameLane(int a, int a2, int b, int b2) => a == b || (b2 >= 0 && a == b2) || (a2 >= 0 && (a2 == b || a2 == b2));

        /// <summary>
        /// No vehicle drives into another or into an obstacle where the player can see it (TrafficFlow): a
        /// vehicle that would catch a slower one going its way takes that one's pace; anything else that would
        /// meet in a lane ahead of the player is not placed.
        /// </summary>
        private readonly List<PredictBlocker> _queued = new List<PredictBlocker>();

        /// <summary>
        /// Slower than this (m/s: a taho vendor, a parade float, a carabao cart) and nothing is placed to catch up with it
        /// in front of you: traffic doesn't overtake yet, so it would build a crawling train behind it.
        /// </summary>
        public const float SlowMover = 3.2f;

        private bool FlowClear(float rowZ, float speed)
        {
            _queued.Clear();
            _flowBlockers.Clear();
            _sink.CollectBlockers(_flowBlockers);
            for (int i = 0; i < _cands.Count; i++)
            {
                var c = _cands[i];
                var def = HazardCatalog.Get(c.Kind);
                if ((def.Soft && !c.Solid) || HazardCatalog.IsDecor(c.Kind)) continue;
                float x = -(rowZ + c.Dz);
                if (Math.Abs(c.Speed) > 0.01f && !c.Waiting)
                {
                    // take the pace of a slower vehicle going the same way ahead of it
                    float dir = Math.Sign(c.Speed);
                    for (int pass = 0; pass < 2; pass++)
                    {
                        for (int j = 0; j < _cands.Count; j++)
                        {
                            if (j == i) continue;
                            var o = _cands[j];
                            if (o.Lane != c.Lane || Math.Sign(o.Speed) != dir || Math.Abs(o.Speed) < 0.01f) continue;
                            if ((-(rowZ + o.Dz) - x) * dir > 0 && Math.Abs(o.Speed) < Math.Abs(c.Speed))
                            {
                                if (Math.Abs(o.Speed) < SlowMover) { FlowRejected++; return false; } // no trains crawling behind a vendor or a float
                                c.Speed = o.Speed;
                            }
                        }
                        foreach (var b in _flowBlockers)
                        {
                            if (b.Soft || !SameLane(c.Lane, -1, b.Lane, b.Lane2) || Math.Sign(b.Speed) != dir || Math.Abs(b.Speed) < 0.01f) continue;
                            bool ahead = (-b.Z - x) * dir > 0;
                            if (ahead && Math.Abs(b.Speed) < Math.Abs(c.Speed))
                            {
                                if (Math.Abs(b.Free) < SlowMover && (-b.Z - x) * dir < 250f) { FlowRejected++; return false; } // (Free: not just waiting at a light)
                                c.Speed = b.Speed;
                            }
                            // a faster one already behind it: it keeps that pace (if it can go that fast) instead of being caught
                            else if (!ahead && Math.Abs(b.Speed) > Math.Abs(c.Speed) && Math.Abs(b.Speed) <= def.MaxSpeed) c.Speed = b.Speed;
                        }
                    }
                    _cands[i] = c;
                }
            }
            for (int i = 0; i < _cands.Count; i++)
            {
                var c = _cands[i];
                var def = HazardCatalog.Get(c.Kind);
                if ((def.Soft && !c.Solid) || HazardCatalog.IsDecor(c.Kind)) continue;
                float x = -(rowZ + c.Dz);
                for (int j = i + 1; j < _cands.Count; j++)
                {
                    var o = _cands[j];
                    var od = HazardCatalog.Get(o.Kind);
                    if (o.Lane != c.Lane || (od.Soft && !o.Solid) || HazardCatalog.IsDecor(o.Kind)) continue;
                    if (TrafficFlow.MeetsAhead(x, def.HalfLength, c.Waiting ? 0f : c.Speed, -(rowZ + o.Dz), od.HalfLength, o.Waiting ? 0f : o.Speed, speed)
                        && !(c.Waiting && o.Waiting)) { FlowRejected++; return false; } // (a queue at a light stands still together)
                }
                foreach (var b in _flowBlockers)
                {
                    if (b.Soft || !SameLane(c.Lane, -1, b.Lane, b.Lane2)) continue;
                    float cs = c.Waiting ? 0f : c.Speed; // standing at the light now: others must stop behind it
                    if (!TrafficFlow.MeetsAhead(x, def.HalfLength, cs, -b.Z, b.HalfLength, b.Speed, speed)) continue;
                    bool cMoves = Math.Abs(cs) > 0.01f, bMoves = Math.Abs(b.Speed) > 0.01f;
                    if (!cMoves && !bMoves) continue; // (never: two obstacles don't move)
                    if (cMoves && bMoves)
                    {
                        // a slower new vehicle ahead of a faster one going the same way: that one catches up and
                        // follows at its pace (the fairness check also sees it there), if it has room to slow down
                        float xb2 = -b.Z, dir2 = Math.Sign(c.Speed);
                        bool bBehind = Math.Sign(b.Speed) == dir2 && (xb2 - x) * dir2 < 0 && Math.Abs(b.Speed) > Math.Abs(c.Speed);
                        float room = Math.Abs(xb2 - x) - def.HalfLength - b.HalfLength - TrafficFlow.MinGap;
                        if (!bBehind || Math.Abs(c.Speed) < SlowMover || room < (b.Speed * b.Speed - c.Speed * c.Speed) / (2f * TrafficFlow.Brake) + 1f) { FlowRejected++; return false; }
                        float slot = x - dir2 * (def.HalfLength + TrafficFlow.MinGap + TrafficFlow.Headway * Math.Abs(c.Speed) + b.HalfLength);
                        _queued.Add(new PredictBlocker(c.Lane, -slot, b.HalfLength, c.Speed, false));
                        continue;
                    }
                    // one vehicle and one obstacle (an event, road works, a parked car): the vehicle stops behind
                    // the obstacle and waits, so the fairness check sees it standing there, provided it has room to
                    // stop (nothing is put down on top of a vehicle, or closer in front of it than it can stop)
                    float xs = cMoves ? -b.Z : x, hs = cMoves ? b.HalfLength : def.HalfLength;   // the obstacle
                    float xm = cMoves ? x : -b.Z, hm = cMoves ? def.HalfLength : b.HalfLength;   // the vehicle
                    float vm = cMoves ? c.Speed : b.Speed;
                    // it queues behind every vehicle already between it and the obstacle
                    float side = xm < xs ? -1f : 1f, queue = 0f;
                    foreach (var q in _flowBlockers)
                    {
                        if (q.Soft || Math.Abs(q.Speed) < 0.01f && Math.Abs(q.Free) < 0.01f || !SameLane(c.Lane, -1, q.Lane, q.Lane2)) continue;
                        float xqq = -q.Z;
                        if ((xqq - xs) * side > 0f && (xm - xqq) * side > 0f) queue += 2f * q.HalfLength + TrafficFlow.MinGap;
                    }
                    for (int j = 0; j < _cands.Count; j++)
                    {
                        if (j == i) continue;
                        var o = _cands[j];
                        float xo = -(rowZ + o.Dz);
                        if (o.Lane == c.Lane && Math.Abs(o.Speed) > 0.01f && (xo - xs) * side > 0f && (xm - xo) * side > 0f) queue += 2f * HazardCatalog.Get(o.Kind).HalfLength + TrafficFlow.MinGap;
                    }
                    float xq = xs + side * (hs + TrafficFlow.MinGap + hm + queue);
                    if ((xm - xq) * side < vm * vm / (2f * TrafficFlow.Brake) + 1f) { FlowRejected++; return false; }
                    _queued.Add(new PredictBlocker(c.Lane, -xq, hm, 0f, false));
                }
            }
            return true;
        }

        private readonly List<float> _lightZ = new List<float>();
        private readonly GameRandom _lightRng;
        private readonly List<Candidate> _lightKept = new List<Candidate>();
        /// <summary>Chance that traffic is already standing at a crossing's line when it comes into view (big-city routes).</summary>
        public const float LightQueueChance = 0.8f;

        /// <summary>
        /// Big-city routes: one to (lanes - 1) lanes of traffic already standing at the stop line, one to three vehicles
        /// each, checked like any other placement (fewer if the full queue wouldn't leave you a way through).
        /// </summary>
        private void PlanLightQueue(Intersection x, float distance, float speed)
        {
            x.Queue.Clear();
            if (!_redLights || _cfg.laneCount < 2 || !_lightRng.Chance(LightQueueChance)) return;
            float line = x.At - TrafficLightRules.StopLineOffset, rowZ = -(line - distance);
            int lanes = _lightRng.Int(1, _cfg.laneCount - 1), first = _lightRng.Int(0, _cfg.laneCount - 1);
            _cands.Clear();
            _lightKept.Clear();
            for (int k = 0; k < lanes; k++)
            {
                int lane = (first + k) % _cfg.laneCount;
                float back = TrafficFlow.LineGap;
                for (int n = _lightRng.Int(1, 3); n > 0; n--)
                {
                    var kind = _lightRng.Weighted(new (HazardKind, float)[]
                    {
                        (HazardKind.Sedan, _traffic[0]), (HazardKind.Suv, _traffic[1]), (HazardKind.Tricycle, _traffic[2]), (HazardKind.Motorcycle, _traffic[3]),
                        (HazardKind.Bus, _traffic[4]), (HazardKind.Truck, _traffic[5] * 0.6f),
                    });
                    var def = HazardCatalog.Get(kind);
                    float v = Math.Max(1.5f, Math.Min(_lightRng.Range(def.MinSpeed, def.MaxSpeed), (_jamAware ? _trafficRef : speed) * 0.55f));
                    // one at a time, from the line back: each must still leave you a way through with the rest
                    _cands.Clear();
                    _cands.AddRange(_lightKept);
                    _cands.Add(new Candidate { Kind = kind, Lane = lane, Dz = back + def.HalfLength, Speed = v, Waiting = true });
                    if (!Validate(rowZ, distance, speed)) break; // (this lane's queue ends here)
                    _lightKept.Clear();
                    _lightKept.AddRange(_cands);
                    back += 2f * def.HalfLength + TrafficFlow.MinGap;
                }
            }
            _cands.Clear();
            _cands.AddRange(_lightKept);
            foreach (var c in _cands) x.Queue.Add(new QueuedCar { Kind = c.Kind, Lane = c.Lane, Back = c.Dz, Speed = c.Speed });
            LightQueued += _cands.Count;
            _cands.Clear();
        }

        /// <summary>Vehicles placed waiting at red lights (tests).</summary>
        public int LightQueued;

        /// <summary>
        /// Where traffic will queue (TrafficFlow.PredictQueues): behind obstacles, where it stops and stays, and on the
        /// red-light routes at every stop line ahead, where it may wait for any length of time. Light colours never
        /// enter it: the road stays fair whatever they show.
        /// </summary>
        private void MarkLights(List<PredictBlocker> blockers, float distance, float speed)
        {
            _lightZ.Clear();
            if (_redLights) foreach (float w in _lightLines) _lightZ.Add(distance - w);
            TrafficFlow.PredictQueues(blockers, speed, _cfg.playerHalfLength, _lightZ);
        }

        private bool Validate(float rowZ, float distance, float speed)
        {
            if (!FlowClear(rowZ, speed)) return false;
            // slowest speed the jeepney will have before it reaches this row (jams): traffic then
            // has longer to drive on, so zone checks must also hold at that speed
            float slow = speed;
            if (_jamAware)
                for (int i = 1; i <= 8; i++) { float w = distance + (-rowZ + 300f) * i / 8f; slow = Math.Min(slow, _cfg.SpeedAt(w) * JamRules.SpeedCap(_jam(w))); }
            foreach (var c in _cands)
            {
                var def = HazardCatalog.Get(c.Kind);
                // Sa Aming Nayon: nothing stands on the wooden bridge or on its approach (where you may wait)
                if (Math.Abs(c.Speed) < 0.01f && RouteSections.NearBridge(_env, distance - (rowZ + c.Dz), def.HalfLength + _cfg.playerHalfLength)) return false;
                // ...and no people, animals, carts or obstacles on a spillway or the bridge, where they start or where they'll be when you get there
                if (!HazardCatalog.IsVehicle(c.Kind))
                {
                    float start = distance - (rowZ + c.Dz), t = -(rowZ + c.Dz) / Math.Max(0.5f, speed - c.Speed);
                    if (RouteSections.NoStandingSpan(_env, start, start + c.Speed * Math.Max(0f, t), def.HalfLength + 2f)) return false;
                }
                bool fullWidth = def.HalfWidth >= HazardCatalog.FullRoadHalfWidth - 0.01f;
                foreach (float v in slow < speed - 0.25f ? new[] { speed, slow } : new[] { speed })
                {
                    float closing = Math.Max(0.5f, v - (c.Waiting ? 0f : c.Speed)); // (standing at a light: you meet it there)
                    float t = -(rowZ + c.Dz) / closing;
                    float meetAt = distance + v * t;
                    // you may have to wait at a red light on the way: traffic going on ahead meets you later
                    float wait = 0f;
                    if (Math.Abs(c.Speed) > 0.01f && !c.Waiting)
                        foreach (float line in _lightLines) if (line > distance && line < meetAt) wait += _cfg.lightRed + _cfg.lightYellow;
                    for (int l = 0; l < _cfg.laneCount; l++)
                    {
                        if (!fullWidth && l != c.Lane) continue;
                        if (Reserved(l, meetAt, def.HalfLength + _cfg.playerHalfLength, _redLights && Math.Abs(c.Speed) > 0.01f)) return false; // (big-city traffic may wait at a light)
                        // moving traffic must not even drive THROUGH a PARA zone before the jeepney passes it
                        if (Math.Abs(c.Speed) > 0.01f && CrossesReservation(l, distance - (rowZ + c.Dz), c.Speed, def.HalfLength, t + wait)) return false;
                    }
                }
            }
            _strict = false;
            foreach (var c in _cands) if (c.Speed < 0) _strict = true;
            _blockers.Clear();
            _sink.CollectBlockers(_blockers);
            foreach (var c in _cands)
            {
                var def = HazardCatalog.Get(c.Kind);
                var nb = new PredictBlocker(c.Lane, rowZ + c.Dz, def.HalfLength, c.Waiting ? 0f : c.Speed, def.Soft && !c.Solid);
                nb.Free = c.Speed;
                _blockers.Add(nb);
            }
            _blockers.AddRange(_queued); // vehicles that will stop and wait behind a new obstacle (FlowClear)
            MarkLights(_blockers, distance, speed);
            // The player keeps accelerating, which changes when slow traffic arrives relative to
            // static obstacles. Validate at the current speed and at the speed reached by the
            // time the row arrives; both must be survivable.
            float arriveAt = distance - rowZ;
            float later = Math.Max(speed, _cfg.SpeedAt(arriveAt + _cfg.spawnAhead * 0.5f) * JamRules.SpeedCap(_jam(arriveAt + _cfg.spawnAhead * 0.5f)));
            if (!PassableAt(speed) || (later - speed >= 0.25f && !PassableAt(later))) return false;
            // steep descents (Baguio): the jeepney may roll up to 20 % faster on its own
            if (Environments.DownhillBoost(_env) > 0 && !PassableAt(Math.Max(speed, later) * (1f + HillRules.MaxDownhillBoost))) return false;
            // entering or leaving a jam changes the jeepney's speed a lot: the row must also be
            // survivable at the speeds it will have on the way there
            if (_jamAware)
            {
                float lo = speed, hi = speed;
                for (int i = 0; i <= 4; i++)
                {
                    float w = distance + (arriveAt - distance + _cfg.spawnAhead * 0.5f) * i / 4f;
                    float v = _cfg.SpeedAt(w) * JamRules.SpeedCap(_jam(w));
                    lo = Math.Min(lo, v); hi = Math.Max(hi, v);
                }
                if (speed - lo >= 0.25f && !PassableAt(lo)) return false;
                if (hi - Math.Max(speed, later) >= 0.25f && !PassableAt(hi)) return false;
                float mid = (lo + hi) / 2;
                if (hi - lo >= 1f && !PassableAt(mid)) return false;
            }
            return true;
        }

        private bool TryPlacePowerUp(float z, float distance, float speed)
        {
            _blockers.Clear();
            _sink.CollectBlockers(_blockers);
            MarkLights(_blockers, _distance, speed);
            LaneOccupancy.BlockedIntervals(_blockers, speed, MaxHorizon, _cfg.playerHalfLength, _intervals);
            foreach (var b in _blockers)
                if (b.Soft)
                {
                    float tj = -b.Z / Math.Max(1f, speed);
                    _intervals.Add(new LaneInterval { Lane = b.Lane, T0 = tj - 0.4f, T1 = tj + 0.4f });
                }
            float t = -z / Math.Max(1f, speed);
            int start = _rng.Int(0, _cfg.laneCount - 1);
            for (int i = 0; i < _cfg.laneCount; i++)
            {
                int l = (start + i) % _cfg.laneCount;
                if (!LaneOccupancy.LaneClear(_intervals, l, t - 0.5f, t + 0.5f) || Reserved(l, distance - z, 3)) continue;
                var kind = PowerUpState.RandomKind(_rng);
                // no speed boost right before a PARA stop, gas station or intersection: you'd fly past it
                if (kind == PowerUpKind.Turbo && TurboUnsafe(distance - z)) kind = l % 2 == 0 ? PowerUpKind.Magnet : PowerUpKind.DoubleCoins;
                _sink.SpawnPowerUp(kind, l, z);
                PowerUpsPlaced++;
                return true;
            }
            return false;
        }

        private bool TryEventRow(float z, float distance, float speed)
        {
            if (_rowJam > 0.15f) return false; // the jam is event enough
            // never close a lane just before a jam: slow traffic would fill the other lanes
            if (_jamAware) for (float w = distance - z; w <= distance - z + 500f; w += 50f) if (_jam(w) > 0.05f) return false;
            // the time of day when the jeepney gets there decides which events fit (no taho at night)
            bool night = IsNight != null && IsNight();
            float at = distance - z;
            bool dry = _env != EnvironmentKind.Nayon || DryAround(at);
            var section = RouteSections.At(_env, at);
            RoadEventKind kind;
            if (_villageRetry is RoadEventKind again && RoadEvents.Fits(again, night, dry, section)) kind = again;
            else if (_env == EnvironmentKind.Nayon && !night && FirstDaylightVillage(dry, section) is RoadEventKind first) kind = first;
            else
            {
                _villageRetry = null;
                kind = _eventRng.Weighted(_env == EnvironmentKind.Nayon ? RoadEvents.For(_env, night, dry, section, _villageMet, EventLog.Count > 0 ? EventLog[EventLog.Count - 1] : (RoadEventKind?)null) : RoadEvents.For(_env, night));
            }
            // Chinese New Year in Binondo: dragon dances come down the street (decided on the route stream)
            if (ChineseNewYear && RouteSections.At(_env, distance - z) == RouteSection.Binondo && _routeRng.Chance(RoadEvents.DragonDanceShare)) kind = RoadEventKind.DragonDance;
            // Kadayawan in Davao (August): the festival floats and street dancers come down the road
            // (the festival is all of August; the rest of the year a parade float still comes by now and then)
            if (_env == EnvironmentKind.Davao && !night && _routeRng.Chance(Kadayawan ? RoadEvents.KadayawanShare : RoadEvents.KadayawanOffSeasonShare)) kind = RoadEventKind.ParadeFloat;
            RoadEvents.Build(kind, _eventRng.Int(0, _cfg.laneCount - 1), _cfg.laneCount, _pieces);
            _cands.Clear();
            foreach (var p in _pieces)
            {
                var def = HazardCatalog.Get(p.Kind);
                float v = def.IsMoving ? Math.Max(0.8f, Math.Min(_eventRng.Range(def.MinSpeed, def.MaxSpeed), speed * 0.5f)) : 0f;
                _cands.Add(new Candidate { Kind = p.Kind, Lane = p.Lane, Dz = p.Dz, Speed = v, Solid = p.Solid });
            }
            if (!Validate(z, distance, speed))
            {
                _cands.Clear();
                if (RoadEvents.Village(kind))
                {
                    // no room this time (oncoming traffic, a stop): try the same event again at the next gaps
                    if (_villageRetry == kind) _villageRetries++; else { _villageRetry = kind; _villageRetries = 0; }
                    if (_villageRetries >= VillageMaxRetries) _villageRetry = null;
                }
                return false;
            }
            foreach (var c in _cands) _sink.SpawnHazard(c.Kind, c.Lane, z + c.Dz, c.Speed, c.Solid);
            _cands.Clear();
            if (RoadEvents.Village(kind)) _villageMet.Add(kind);
            _villageRetry = null;
            EventsPlaced++;
            EventLog.Add(kind);
            return true;
        }

        /// <summary>A gem or a TURBO booster in a clear lane (like power-ups: never behind a blocker or in a stop's lane).</summary>
        private bool TryPlaceExtra(float z, float distance, float speed, bool gem, bool parol = false, bool postcard = false)
        {
            _blockers.Clear();
            _sink.CollectBlockers(_blockers);
            MarkLights(_blockers, _distance, speed);
            LaneOccupancy.BlockedIntervals(_blockers, speed, MaxHorizon, _cfg.playerHalfLength, _intervals);
            float t = -z / Math.Max(1f, speed);
            int start = (parol ? _parolRng : _gemRng).Int(0, _cfg.laneCount - 1);
            for (int i = 0; i < _cfg.laneCount; i++)
            {
                int l = (start + i) % _cfg.laneCount;
                if (!LaneOccupancy.LaneClear(_intervals, l, t - 0.5f, t + 0.5f) || Reserved(l, distance - z, 3)) continue;
                if (postcard) { _sink.SpawnPostcard(l, z); PostcardsPlaced++; }
                else if (parol) { _sink.SpawnParol(l, z); ParolsPlaced++; }
                else if (gem) { _sink.SpawnGem(l, z); GemsPlaced++; }
                else { _sink.SpawnPowerUp(PowerUpKind.Turbo, l, z); BoostsPlaced++; }
                return true;
            }
            return false;
        }

        /// <summary>Distance a Turbo must stay away from any stop, gas station or intersection (it lasts several seconds at high speed).</summary>
        public const float TurboClearance = 220f; // ~5 s of Turbo at top speed, plus room to brake

        /// <summary>True if a reserved zone (PARA stop, gas station, intersection) starts within reach of a Turbo picked up at <paramref name="w"/>.</summary>
        public bool TurboUnsafe(float w)
        {
            foreach (var r in _reservations) if (r.To > w - 10f && r.From < w + TurboClearance) return true;
            foreach (var st in _pendingStops) if (st.At > w - 10f && st.At < w + TurboClearance) return true;
            foreach (var x in _pendingCrossings) if (x.At > w - 10f && x.At < w + TurboClearance) return true;
            return false;
        }

        public const float OncomingSteerFactor = 1.25f;
        private bool _strict;
        private readonly int[] _oneLane = new int[1];

        private bool PassableAt(float speed)
        {
            // horizon covers every known blocker: a new row can push the player into a lane an older row closes later
            float horizon = 1;
            foreach (var b in _blockers)
            {
                if (b.Soft) continue;
                float closing = Math.Max(0.5f, speed - b.Speed);
                horizon = Math.Max(horizon, (b.HalfLength + _cfg.playerHalfLength - b.Z) / closing + 0.6f);
            }
            horizon = Math.Min(horizon, MaxHorizon);
            float move = _cfg.laneChangeDuration * WeatherSchedule.LaneChangeFactor(_cfg, _planWet) + _cfg.laneChangeSlack;
            if (!_strict) return LaneOccupancy.IsPassable(_blockers, speed, horizon, _cfg.playerHalfLength, _cfg.laneCount, move, _sink.PlayerLanes);
            // oncoming traffic closes very fast and can shut the only escape lane: the row must be survivable
            // from EACH lane the player may be in (mid lane change) and with slower steering
            var lanes = _sink.PlayerLanes;
            if (lanes == null || lanes.Count == 0) return LaneOccupancy.IsPassable(_blockers, speed, horizon, _cfg.playerHalfLength, _cfg.laneCount, move * OncomingSteerFactor);
            for (int i = 0; i < lanes.Count; i++)
            {
                _oneLane[0] = lanes[i];
                if (!LaneOccupancy.IsPassable(_blockers, speed, horizon, _cfg.playerHalfLength, _cfg.laneCount, move * OncomingSteerFactor, _oneLane)) return false;
            }
            return true;
        }

        private void PlaceCoins(float rowZ, float distance, float speed, float gap, bool hump)
        {
            if (TryPlaceFreeGas(rowZ, distance, speed, gap)) { PlaceCoinTrail(rowZ, distance, speed, gap, hump); return; }
            // sticker album: one postcard, past the minimum distance
            if (PostcardsPlaced < PostcardBudget && Cursor - gap >= PostcardAt) TryPlaceExtra(rowZ - gap * 0.4f, distance, speed, false, true, true);
            // Christmas event: parol tokens a third of a gap ahead (their own random stream)
            if (ParolsPlaced < ParolBudget && Cursor - gap >= _nextParolAt && TryPlaceExtra(rowZ - gap * 0.35f, distance, speed, false, true))
                _nextParolAt = Cursor + _parolRng.Range(ChristmasEvent.ParolSpacingMin, ChristmasEvent.ParolSpacingMax);
            // gems and extra boosters sit a quarter-gap ahead of the row; they never change what the row itself gets
            if (GemsPlaced < GemBudget && Cursor - gap >= _nextGemAt)
            {
                if (TryPlaceExtra(rowZ - gap * 0.25f, distance, speed, true)) _nextGemAt = Cursor + _gemRng.Range(RoadGems.SpacingMin, RoadGems.SpacingMax);
            }
            else if (Cursor - gap >= _nextBoostAt && TryPlaceExtra(rowZ - gap * 0.25f, distance, speed, false))
                _nextBoostAt = Cursor + _gemRng.Range(BoostSpacingMin, BoostSpacingMax);
            if (Cursor - gap >= _nextPowerUpAt && TryPlacePowerUp(rowZ - gap * 0.5f, distance, speed))
            {
                _nextPowerUpAt = Cursor + _rng.Range(_cfg.powerUpSpacingMin, _cfg.powerUpSpacingMax);
                return;
            }
            PlaceCoinTrail(rowZ, distance, speed, gap, hump);
        }

        /// <summary>The row's coins: a short line after a hump, or (usually) a trail in a clear lane.</summary>
        private void PlaceCoinTrail(float rowZ, float distance, float speed, float gap, bool hump)
        {
            if (hump && _rng.Chance(0.6))
            {
                // reward for slowing down: a short coin line just after the hump
                int l = _rng.Int(0, _cfg.laneCount - 1);
                if (!Reserved(l, distance - rowZ + 10, 10)) _sink.SpawnCoins(CoinFormation.Line, l, l, rowZ - 4f, 5, 2.5f);
                return;
            }
            if (!_rng.Chance(0.75)) return;
            _blockers.Clear();
            _sink.CollectBlockers(_blockers);
            MarkLights(_blockers, _distance, speed);
            float horizon = Math.Min(MaxHorizon, (-rowZ + gap + 20) / Math.Max(1f, speed));
            LaneOccupancy.BlockedIntervals(_blockers, speed, horizon, _cfg.playerHalfLength, _intervals);
            // jumpables are not in the intervals; treat them as blocking for coin placement
            foreach (var b in _blockers)
                if (b.Soft)
                {
                    float t = -b.Z / Math.Max(1f, speed);
                    _intervals.Add(new LaneInterval { Lane = b.Lane, T0 = t - 0.4f, T1 = t + 0.4f });
                }
            float startZ = rowZ - gap * 0.25f;
            bool big = _rng.Chance(0.25f + 0.2f * _cfg.DifficultyAt(distance));
            int count = big ? _rng.Int(8, 10) : _rng.Int(5, 7);
            const float spacing = 3f;
            float t0 = -startZ / Math.Max(1f, speed) - 0.3f;
            float dur = count * spacing / Math.Max(1f, speed) + 0.6f;
            var order = new List<int>();
            for (int l = 0; l < _cfg.laneCount; l++) order.Insert(_rng.Int(0, order.Count), l);
            foreach (int l in order)
            {
                if (!LaneOccupancy.LaneClear(_intervals, l, t0, t0 + dur)) continue;
                if (Reserved(l, distance - startZ + count * spacing / 2, count * spacing / 2 + 2)) continue;
                int l2 = l;
                if (big)
                {
                    // zigzag into a neighbouring clear lane for the bigger formation
                    int n = l == 0 ? 1 : l == _cfg.laneCount - 1 ? l - 1 : (_rng.Chance(0.5) ? l - 1 : l + 1);
                    if (LaneOccupancy.LaneClear(_intervals, n, t0, t0 + dur) && !Reserved(n, distance - startZ + count * spacing / 2, count * spacing / 2 + 2)) l2 = n;
                }
                _sink.SpawnCoins(l2 != l ? CoinFormation.Zigzag : CoinFormation.Line, l, l2, startZ, count, spacing);
                return;
            }
        }
    }
}
