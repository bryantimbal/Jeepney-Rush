using System;
using System.Collections.Generic;
using System.Linq;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>Samar-Leyte (the San Juanico Bridge) and Davao City, and the Bisaya rider lines.</summary>
    public class VisayasMindanaoTests
    {
        private const EnvironmentKind Sl = EnvironmentKind.SamarLeyte, Dv = EnvironmentKind.Davao;

        [Test]
        public void AppendedAsPremiumRoutesThatNeedAdsOrNoAds()
        {
            Assert.AreEqual(13, (int)Sl, "appended: older saves and the server keep their numbers");
            Assert.AreEqual(14, (int)Dv);
            Assert.AreEqual(8, Environments.DailyRoutes, "the daily challenge stays on the routes every app version has");
            foreach (var env in new[] { Sl, Dv })
            {
                Assert.IsTrue(RoutePass.Premium(env), env.ToString());
                var d = SaveValidation.Sanitize(new SaveData());
                d.bestDistance = 100000f;
                Assert.IsFalse(RoutePass.Playable(d, env), "distance alone is not enough");
                for (int i = 0; i < RoutePass.AdsNeeded; i++) RoutePass.AddLocal(d, env);
                Assert.IsTrue(RoutePass.Playable(d, env), "3 rewarded ads unlock it");
                var paid = SaveValidation.Sanitize(new SaveData());
                paid.bestDistance = 100000f;
                paid.adFree = true;
                Assert.IsTrue(RoutePass.Playable(paid, env), "No Ads unlocks every premium route");
                d.bestDistance = 0f;
                Assert.IsFalse(RoutePass.Playable(d, env), "the distance is still needed");
            }
            Assert.IsFalse(RoutePass.Premium(EnvironmentKind.Nayon), "Sa Aming Nayon stays free");
            Assert.LessOrEqual(Environments.Get(Sl).UnlockDistance, 5600f, "island_hopper: reachable with the old routes' best distance");
            Assert.LessOrEqual(Environments.Get(Dv).UnlockDistance, 5600f);
        }

        [Test]
        public void SavedServerAdCountsOfOlderAppsMergeSafely()
        {
            var d = SaveValidation.Sanitize(new SaveData());
            Assert.AreEqual(Environments.All.Length, d.routeAds.Length);
            RoutePass.Merge(d, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 3, 1, 0, 0 }); // an older server: 12 entries
            Assert.AreEqual(3, RoutePass.Watched(d, EnvironmentKind.Intramuros));
            Assert.AreEqual(0, RoutePass.Watched(d, Sl));
            RoutePass.Merge(d, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 9 });
            Assert.AreEqual(2, RoutePass.Watched(d, Sl));
            Assert.AreEqual(RoutePass.AdsNeeded, RoutePass.Watched(d, Dv), "clamped to 3");
        }

        [Test]
        public void SamarLeyteHasTwoOppositeLanesAndTwelveStopsEach()
        {
            Assert.IsTrue(Environments.TwoWay(Sl), "one lane each way");
            Assert.IsTrue(Environments.TwoLane(Sl));
            Assert.IsFalse(Environments.TwoWay(Dv));
            foreach (var env in new[] { Sl, Dv })
            {
                var stops = StopNames.ForEnvironment(env);
                Assert.AreEqual(12, stops.Count, env.ToString());
                foreach (int i in stops) Assert.IsNotEmpty(StopNames.All[i]);
            }
            CollectionAssert.Contains(Names(Sl), "TACLOBAN");
            CollectionAssert.Contains(Names(Sl), "BASEY");
            CollectionAssert.Contains(Names(Dv), "SAN PEDRO");
            CollectionAssert.Contains(Names(Dv), "BANKEROHAN");
        }

        private static List<string> Names(EnvironmentKind env)
        {
            var l = new List<string>();
            foreach (int i in StopNames.ForEnvironment(env)) l.Add(StopNames.All[i]);
            return l;
        }

        [Test]
        public void TheBridgeIsTwoPointSixteenKilometresLevelAndWithoutStops()
        {
            float b = RouteSections.NextSanJuanico(0f);
            Assert.AreEqual(RouteSection.Tacloban, RouteSections.At(Sl, b - 20f));
            Assert.AreEqual(RouteSection.SanJuanico, RouteSections.At(Sl, b + 20f));
            Assert.AreEqual(RouteSection.SanJuanico, RouteSections.At(Sl, b + RouteSections.SjLength - 20f));
            Assert.AreEqual(RouteSection.Samar, RouteSections.At(Sl, b + RouteSections.SjLength + 20f));
            Assert.AreEqual(2160f, RouteSections.SjLength);
            for (float w = b + RouteSections.SpanFrom + 1f; w < b + RouteSections.SjLength - RouteSections.SpanFrom; w += 37f)
            {
                Assert.IsTrue(RouteSections.OnSanJuanico(Sl, w), "over the water at " + w);
                Assert.AreEqual(0f, RouteSections.HillScale(Sl, w), "level deck at " + w);
                Assert.IsTrue(RouteSections.NoStanding(Sl, w, 0f), "no stops on the bridge at " + w);
                Assert.IsTrue(RouteSections.TouchesCrossing(Sl, w - 1f, w + 1f), "no crossings on the bridge at " + w);
            }
            Assert.AreEqual(1f, RouteSections.HillScale(Sl, b - 400f), 1e-4, "hills come back on land");
            Assert.AreEqual(0f, RouteSections.StraitCut(b - 50f), "land before the bridge");
            Assert.AreEqual(RouteSections.StraitDepth + 3f, RouteSections.StraitCut(b + 500f), 1e-3, "the ground is under the water");
            Assert.IsFalse(RouteSections.OnSanJuanico(EnvironmentKind.Nayon, b + 500f));
            Assert.IsTrue(RouteSections.OnArch(Sl, b + RouteSections.ArchFrom + 10f));
            Assert.IsFalse(RouteSections.OnArch(Sl, b + RouteSections.ArchFrom - 10f));
        }

        [Test]
        public void TheDeckIsLowAtTheEndsAndClimbsToTheArchWhileTheSeaStaysLevel()
        {
            float b = RouteSections.NextSanJuanico(0f);
            // the abutment slices and the land are at the abutments' level (their slices are built for it)
            for (float w = b - 300f; w < b + 40f; w += 5f) Assert.AreEqual(0f, RouteSections.DeckRise(Sl, w), 1e-4, "Leyte end at " + w);
            for (float w = b + RouteSections.SjLength - 40f; w < b + RouteSections.SjLength + 300f; w += 5f) Assert.AreEqual(0f, RouteSections.DeckRise(Sl, w), 1e-4, "Samar end at " + w);
            // the four arch slices are all at the top (the arch and its piers are built for the deepest water)
            for (float w = b + RouteSections.ArchFrom; w <= b + RouteSections.ArchFrom + RouteSections.ArchLength; w += 4f)
                Assert.AreEqual(RouteSections.DeckRiseMax, RouteSections.DeckRise(Sl, w), 1e-4, "over the arch at " + w);
            Assert.AreEqual(0f, RouteSections.DeckRise(EnvironmentKind.Nayon, b + RouteSections.ArchFrom));
            foreach (int seed in new[] { 1, 7, 42, 2026 })
            {
                var shape = new RoadShape(seed, Sl);
                float level = shape.Height(b + 30f) - RouteSections.DeckRise(Sl, b + 30f);
                float maxGrade = 0f;
                for (float w = b + RouteSections.SpanFrom; w < b + RouteSections.SjLength - RouteSections.SpanFrom; w += 3f)
                {
                    Assert.AreEqual(level, shape.Height(w) - RouteSections.DeckRise(Sl, w), 1e-3, "the water under the deck stays level at " + w);
                    maxGrade = Math.Max(maxGrade, Math.Abs(shape.Slope(w)));
                }
                Assert.Less(maxGrade, 0.065f, "a gentle climb, like a real bridge");
                Assert.Greater(maxGrade, 0.01f, "but you see it climb");
            }
        }

        [Test]
        public void TheBridgeSweepsInABigSAndTheRoadNeverDriftsOff()
        {
            float b = RouteSections.NextSanJuanico(0f), p0 = b - RouteSections.SjFrom; // the start of the period
            // periodic: back to the same offset and heading every period, so a long run never drifts off
            Assert.AreEqual(RouteSections.SanJuanicoSweep(Sl, p0), RouteSections.SanJuanicoSweep(Sl, p0 + RouteSections.SjPeriod), 0.05f);
            Assert.AreEqual(RouteSections.SanJuanicoSweep(Sl, p0 + 100f), RouteSections.SanJuanicoSweep(Sl, p0 + 5 * RouteSections.SjPeriod + 100f), 0.2f);
            Assert.Less(Math.Abs(RouteSections.SanJuanicoSweep(Sl, p0 + RouteSections.SjPeriod - 0.01f) - RouteSections.SanJuanicoSweep(Sl, p0 + RouteSections.SjPeriod + 0.01f)), 0.02f, "continuous at the wrap");
            // the offset is the integral of the heading
            for (float w = p0 - 200f; w < p0 + RouteSections.SjPeriod + 200f; w += 13f)
            {
                float d = (RouteSections.SanJuanicoSweep(Sl, w + 0.5f) - RouteSections.SanJuanicoSweep(Sl, w - 0.5f));
                Assert.AreEqual(RouteSections.SanJuanicoHeading(w), d, 2e-3, "heading at " + w);
            }
            // the big curve is on the Leyte approach, over the water; the arch is on the straight
            Assert.Less(RouteSections.SanJuanicoHeading(b - 20f), 0f);
            Assert.Greater(RouteSections.SanJuanicoHeading(b + 1100f), 0f);
            Assert.AreEqual(RouteSections.SanJuanicoHeading(b + RouteSections.ArchFrom), RouteSections.SanJuanicoHeading(b + RouteSections.ArchFrom + RouteSections.ArchLength), 1e-5, "straight through the arch");
            Assert.Greater(RouteSections.ThetaBridge + RouteSections.ThetaLand, 0.6f, "a sweeping curve (about 40°)");
            // gentle enough that the rigid 40 m slices and the lanes stay readable
            var shape = new RoadShape(3, Sl);
            float maxK = 0f;
            for (float w = b + RouteSections.SpanFrom; w < b + RouteSections.SjLength - RouteSections.SpanFrom; w += 5f) maxK = Math.Max(maxK, Math.Abs(shape.Curvature(w)));
            Assert.Less(maxK, 1.25e-3f, "radius over 800 m on the bridge");
            for (float w = b - 1200f; w < b + RouteSections.SjLength + 1200f; w += 5f) Assert.Less(Math.Abs(shape.RelLateral(w, 10f)), RoadShape.NearDrift(Sl), "near field stays straight at " + w);
            Assert.AreEqual(0f, RouteSections.SanJuanicoSweep(EnvironmentKind.Cebu, b + 900f));
        }

        [Test]
        public void TheArchSpringsBelowTheDeckAndArchesHighOverTheRoad()
        {
            Assert.Less(SceneryVisayas.ArchTop(0f), -5f, "the arch springs from its piers below the deck");
            Assert.Less(SceneryVisayas.ArchBottom(0f), SceneryVisayas.ArchTop(0f));
            Assert.Greater(SceneryVisayas.ArchBottom(0f), -RouteSections.StraitDeepest, "its piers stand above the water");
            Assert.Greater(SceneryVisayas.ArchTop(0.5f), 18f, "and rises high above the road");
            Assert.Greater(SceneryVisayas.ArchTop(0.5f) - SceneryVisayas.ArchBottom(0.5f), 5f, "a deep truss band");
            Assert.Greater(SceneryVisayas.ArchBottom(0.5f), SceneryVisayas.ArchClear + 4f, "well clear of the traffic");
        }

        [Test]
        public void TheArchLightsChangeColourAtNight()
        {
            var seen = new HashSet<string>();
            for (double t = 0; t < 120; t += 0.5)
                for (int g = 0; g < SceneryVisayas.ShowGroups; g++)
                {
                    SceneryVisayas.BridgeShow(g, t, out float r, out float gg, out float bl);
                    foreach (float c in new[] { r, gg, bl }) Assert.IsTrue(c >= 0f && c <= 1.0001f, "colour in range");
                    Assert.Greater(Math.Max(r, Math.Max(gg, bl)), 0.6f, "always bright");
                    seen.Add((r > 0.6f ? "R" : "") + (gg > 0.6f ? "G" : "") + (bl > 0.6f ? "B" : ""));
                }
            Assert.GreaterOrEqual(seen.Count, 5, "many colours, not just blue: " + string.Join(",", seen));
            // the colour changes smoothly (no flashing between frames)
            for (double t = 0; t < 120; t += 0.1)
            {
                SceneryVisayas.BridgeShow(1, t, out float r0, out float g0, out float b0);
                SceneryVisayas.BridgeShow(1, t + 1.0 / 30, out float r1, out float g1, out float b1);
                Assert.Less(Math.Abs(r1 - r0) + Math.Abs(g1 - g0) + Math.Abs(b1 - b0), 0.12f, "smooth at " + t);
            }
            // the chase: the groups along the arch show different colours at once
            SceneryVisayas.BridgeShow(0, 25, out float ra, out float ga, out float ba);
            SceneryVisayas.BridgeShow(1, 25, out float rb, out float gb, out float bb);
            Assert.Greater(Math.Abs(ra - rb) + Math.Abs(ga - gb) + Math.Abs(ba - bb), 0.3f);
        }

        [Test]
        public void EverySlottedPieceOfTheBridgeAppearsOnceInItsPlaceAndHasASegment()
        {
            float b = RouteSections.NextSanJuanico(0f);
            var seen = new Dictionary<int, int>();
            for (float c = b + 20f; c < b + RouteSections.SjLength; c += 40f)
            {
                int slot = RouteSections.Slot(Sl, c);
                if (slot >= 0) seen[slot] = seen.TryGetValue(slot, out int n) ? n + 1 : 1;
            }
            for (int d = 0; d < RouteSections.SjSlotted; d++) Assert.AreEqual(1, seen.TryGetValue(d, out int k) ? k : 0, "design " + d + " once per bridge");
            Assert.AreEqual(RouteSections.SjLeyteEnd, RouteSections.Slot(Sl, b + 20f), "the Leyte abutment first");
            Assert.AreEqual(RouteSections.SjSamarEnd, RouteSections.Slot(Sl, b + RouteSections.SjLength - 20f), "the Samar abutment last");
            Assert.AreEqual(-1, RouteSections.Slot(Sl, b - 20f), "Tacloban: any slice");
            // every slot has exactly one segment in the pool, and there are enough ordinary spans to fill the view
            foreach (var (env, from, to) in new[] { (Sl, 0, RouteSections.SjSlotted), (Dv, RouteSections.DvZoneStart, RouteSections.DvZoneEnd + 1) })
                for (int d = from; d < to; d++)
                {
                    int n = 0;
                    for (int v = 0; v < RouteSections.Variants(env); v++) if (RouteSections.Slotted(env, v) && RouteSections.Design(env, v) == d) n++;
                    Assert.AreEqual(1, n, env + " design " + d);
                }
            int spans = 0;
            for (int v = 0; v < RouteSections.Variants(Sl); v++)
                if (RouteSections.VariantSection(Sl, v) == RouteSection.SanJuanico && !RouteSections.Slotted(Sl, v)) spans++;
            Assert.GreaterOrEqual(spans, 8, "8 slices in view");
        }

        [Test]
        public void DavaoHasASpeedLimitZoneBetweenItsSigns()
        {
            float start = -1f, end = -1f;
            for (float c = 20f - 30f + 40f; c < RouteSections.DavaoPeriod; c += 40f)
            {
                int slot = RouteSections.Slot(Dv, c);
                if (slot == RouteSections.DvZoneStart) start = c;
                if (slot == RouteSections.DvZoneEnd) end = c;
            }
            Assert.Greater(start, 0f);
            Assert.Greater(end, start);
            Assert.IsTrue(RouteSections.SpeedZone(Dv, start + 1f), "the zone starts at the SPEED LIMIT sign");
            Assert.IsTrue(RouteSections.SpeedZone(Dv, end - 1f));
            Assert.IsFalse(RouteSections.SpeedZone(Dv, end + 1f), "and ends at the END sign");
            Assert.IsFalse(RouteSections.SpeedZone(Dv, start - 1f));
            Assert.IsFalse(RouteSections.SpeedZone(EnvironmentKind.Cebu, start + 1f));
            Assert.IsTrue(RouteRules.ZoneTooFast(RouteRules.ZoneLimitKmh + RouteRules.ZoneToleranceKmh + 1f));
            Assert.IsFalse(RouteRules.ZoneTooFast(RouteRules.ZoneCruiseKmh));
            float cruise = 20f; // m/s
            Assert.AreEqual(RouteRules.ZoneCruiseKmh, cruise * RouteRules.ZoneSpeedFactor(cruise) * 3.6f, 0.01f, "eases down to just under the limit by itself");
            Assert.AreEqual(1f, RouteRules.ZoneSpeedFactor(5f), "never speeds you up");
        }

        private sealed class Sink : ISpawnSink
        {
            public IReadOnlyList<int> PlayerLanes { get; } = new[] { 1 };
            public readonly List<(HazardKind kind, int lane, float z, float speed)> Hazards = new List<(HazardKind, int, float, float)>();
            public void CollectBlockers(List<PredictBlocker> output) { }
            public void SpawnHazard(HazardKind kind, int lane, float z, float speed, bool solid) => Hazards.Add((kind, lane, z, speed));
            public void SpawnCoins(CoinFormation formation, int lane, int lane2, float z, int count, float spacing) { }
            public void SpawnStop(PassengerStop stop, float z) { }
            public void SpawnPowerUp(PowerUpKind kind, int lane, float z) { }
            public void SpawnGem(int lane, float z) { }
            public void SpawnParol(int lane, float z) { }
            public void SpawnPostcard(int lane, float z) { }
            public void SpawnFreeGas(int lane, float z, float litres) { }
            public void SpawnPabili(PabiliStop stall, float z) { }
            public void SpawnStation(GasStation station, float z) { }
            public void SpawnIntersection(Intersection intersection, float z) { }
        }

        private static (SpawnDirector d, Sink sink) Drive(EnvironmentKind env, int seed, float km, bool kadayawan = false)
        {
            var sink = new Sink();
            var cfg = Environments.ApplyLanes(new BalanceConfig(), env);
            var rng = new GameRandom(seed);
            var d = new SpawnDirector(cfg, rng, sink, new PassengerRoute(cfg, rng, StopNames.ForEnvironment(env)), env) { Kadayawan = kadayawan };
            for (float dist = 0; dist < km * 1000f; dist += 5f) d.Update(dist, cfg.SpeedAt(dist));
            return (d, sink);
        }

        [Test]
        public void SamarLeyteHasABusyOncomingLaneOfTrucksBusesJeepsAndCars()
        {
            int sl = 0, prov = 0;
            var kinds = new HashSet<HazardKind>();
            foreach (int seed in new[] { 11, 23, 777 })
            {
                var (d, sink) = Drive(Sl, seed, 4f);
                sl += d.OncomingPlaced;
                foreach (var h in sink.Hazards) if (h.speed < 0f) { kinds.Add(h.kind); Assert.AreEqual(Environments.OncomingLane, h.lane, "oncoming traffic keeps to its own lane"); }
                prov += Drive(EnvironmentKind.Provincial, seed, 4f).d.OncomingPlaced;
            }
            Assert.Greater(sl, prov * 1.1f, "more oncoming traffic than an ordinary two-way road");
            Assert.Greater(sl / 12f, 25f, "a steady stream: dozens of vehicles per kilometre-and-a-third");
            foreach (var k in new[] { HazardKind.Truck, HazardKind.Bus, HazardKind.ParkedJeepney, HazardKind.Sedan, HazardKind.Suv })
                Assert.Contains(k, kinds.ToList(), "oncoming " + k);
        }

        [Test]
        public void SamarLeyteTrafficIsBalancedBetweenTheTwoLanes()
        {
            int on = 0, mine = 0, provMine = 0, flow = 0;
            var kinds = new HashSet<HazardKind>();
            foreach (int seed in new[] { 11, 23, 777 })
            {
                var (d, sink) = Drive(Sl, seed, 4f);
                flow += d.HighwayFlowPlaced;
                foreach (var h in sink.Hazards)
                {
                    if (h.speed < 0f) on++;
                    else if (h.speed > 0f) { mine++; kinds.Add(h.kind); Assert.AreNotEqual(Environments.OncomingLane, h.lane, "traffic going your way keeps to your lane"); }
                }
                foreach (var h in Drive(EnvironmentKind.Provincial, seed, 4f).sink.Hazards) if (h.speed > 0f) provMine++;
            }
            Assert.Greater(flow, 60, "trucks, buses and cars going your way on the highway");
            Assert.Greater(mine, provMine * 1.25f, "more traffic in your lane than an ordinary provincial road");
            // oncoming vehicles pass by at your speed plus theirs; traffic going your way stays in view far
            // longer, so per kilometre the other lane may carry a few times as many without looking busier
            Assert.Less(on, mine * 4f, "the oncoming lane no longer swamps your own");
            foreach (var k in new[] { HazardKind.Truck, HazardKind.Bus, HazardKind.Sedan, HazardKind.Suv })
                Assert.Contains(k, kinds.ToList(), "going your way: " + k);
        }

        [Test]
        public void KadayawanFloatsComeByAllYearInDavaoAndMostInAugust()
        {
            int off = 0, on = 0;
            foreach (int seed in new[] { 5, 9, 31, 64 })
            {
                off += Drive(Dv, seed, 5f).d.EventLog.Count(e => e == RoadEventKind.ParadeFloat);
                on += Drive(Dv, seed, 5f, kadayawan: true).d.EventLog.Count(e => e == RoadEventKind.ParadeFloat);
            }
            Assert.Greater(off, 0, "a parade float now and then outside August");
            Assert.Greater(on, off, "the festival month has the most");
            Assert.AreEqual(EventBuilder.KadayawanFloat + 0, 3);
            var m = EventBuilder.ParadeFloat(EventBuilder.KadayawanFloat);
            Assert.Greater(m.Positions.Count, 500, "its own model: fruit, orchid and tribal dancers");
        }

        [Test]
        public void KadayawanIsDavaoInAugust()
        {
            Assert.IsTrue(RouteRules.Kadayawan(Dv, new DateTime(2027, 8, 16)));
            Assert.IsFalse(RouteRules.Kadayawan(Dv, new DateTime(2027, 9, 1)));
            Assert.IsFalse(RouteRules.Kadayawan(EnvironmentKind.Cebu, new DateTime(2027, 8, 16)));
        }

        [Test]
        public void NoOvertakingOnTheBridgeOnlyInTheOncomingLane()
        {
            float w = RouteSections.NextSanJuanico(0f) + 500f;
            Assert.IsTrue(RouteRules.OvertakeOnBridge(Sl, w, Environments.OncomingLane, 2, 2f));
            Assert.IsFalse(RouteRules.OvertakeOnBridge(Sl, w, 1 - Environments.OncomingLane, 2, 2f), "own lane");
            Assert.IsFalse(RouteRules.OvertakeOnBridge(Sl, w, Environments.OncomingLane, 2, 0.2f), "a moment over the line is fine");
            Assert.IsFalse(RouteRules.OvertakeOnBridge(Sl, w - 1000f, Environments.OncomingLane, 2, 2f), "on land you may overtake");
        }

        [Test]
        public void PabiliSellsLocalGoods()
        {
            float b = RouteSections.NextSanJuanico(0f);
            Assert.AreEqual("BINAGOL", PabiliRules.Item(Sl, b - 100f));
            Assert.AreEqual("", PabiliRules.Item(Sl, b + 500f), "nothing to buy on the bridge");
            StringAssert.IsMatch("BANIG|TINAPA", PabiliRules.Item(Sl, b + RouteSections.SjLength + 100f));
        }

        [Test]
        public void AlbumCareerAndShiftsAreAppended()
        {
            Assert.AreEqual(15, Album.Routes);
            Assert.AreEqual("San Juanico Bridge", Album.Name(Album.Card(Sl, 0)));
            Assert.AreEqual("Mount Apo", Album.Name(Album.Card(Dv, 0)));
            Assert.AreEqual(25, Career.IndexOf("c4s6"));
            Assert.AreEqual(26, Career.IndexOf("c3s7"));
            Assert.AreEqual(Sl, Career.Shifts[25].Env);
            Assert.AreEqual(Dv, Career.Shifts[26].Env);
            CollectionAssert.Contains(Names(Sl), Career.Shifts[25].From);
            CollectionAssert.Contains(Names(Dv), Career.Shifts[26].From);
        }

        // ------------------------------------------------------------------ Bisaya rider lines
        private static readonly string[] Rude =
        {
            "YAWA", "PISTE", "BUANG", "GAGO", "PUTA", "LETCHE", "LECHE", "BWISIT", "TANGA", "BOBO", "INUTIL", "ANIMAL", "ATAY", "PAKSHET", "PESTE",
            "ULOL", "TARANTADO", "LINTIK", "HAYOP", "IYOT", "BILAT", "OTIN", "UNGO", "KABOANG", "AMAW", "LUDS",
        };

        [Test]
        public void EveryLocalLineIsPoliteAndShort()
        {
            int pools = 0;
            foreach (var (dialect, pool, lines) in RiderDialects.All())
            {
                pools++;
                Assert.IsNotNull(pool);
                Assert.GreaterOrEqual(lines.Length, 2, dialect + ": at least two lines a pool");
                foreach (var l in lines)
                {
                    Assert.IsNotEmpty(l);
                    Assert.AreEqual(l.ToUpperInvariant(), l, "bubbles are upper case: " + l);
                    Assert.LessOrEqual(l.Length, 40, "fits a bubble: " + l);
                    foreach (var w in l.Split(new[] { ' ', ',', '!', '?', '.', '*', '-' }, StringSplitOptions.RemoveEmptyEntries))
                        CollectionAssert.DoesNotContain(Rude, w, dialect + ": polite lines only: " + l);
                }
            }
            Assert.Greater(pools, 80);
        }

        [Test]
        public void EachBisayaRouteSpeaksItsOwnLanguage()
        {
            Assert.AreEqual(RiderDialect.Cebuano, RiderDialects.For(EnvironmentKind.Cebu));
            Assert.AreEqual(RiderDialect.DavaoBisaya, RiderDialects.For(Dv));
            Assert.AreEqual(RiderDialect.Waray, RiderDialects.For(Sl));
            Assert.AreEqual(RiderDialect.Ilocano, RiderDialects.For(EnvironmentKind.Ilocos));
            Assert.AreEqual(RiderDialect.Bicolano, RiderDialects.For(EnvironmentKind.Bicol));
            Assert.AreEqual(RiderDialect.Baguio, RiderDialects.For(EnvironmentKind.Baguio));
            Assert.AreEqual(RiderDialect.Tagalog, RiderDialects.For(EnvironmentKind.Mountain), "Mountain Province stays Tagalog");
            foreach (EnvironmentKind env in Enum.GetValues(typeof(EnvironmentKind)))
                if (env != EnvironmentKind.Cebu && env != Dv && env != Sl && env != EnvironmentKind.Ilocos && env != EnvironmentKind.Bicol && env != EnvironmentKind.Baguio)
                    Assert.AreEqual(RiderDialect.Tagalog, RiderDialects.For(env), env.ToString());
            CollectionAssert.Contains(RiderDialects.Lines(RiderDialect.Cebuano, Lines.Alight), "LUGAR LANG, NONG!");
            CollectionAssert.Contains(RiderDialects.Lines(RiderDialect.Waray, Lines.Alight), "DIRI LA, MANOY!");
            CollectionAssert.Contains(RiderDialects.Lines(RiderDialect.Waray, Lines.Board), "BAYAD, ALAYON!");
            CollectionAssert.Contains(RiderDialects.Lines(RiderDialect.Cebuano, Lines.Board), "BAYAD, PALIHUG!");
            Assert.IsNull(RiderDialects.Lines(RiderDialect.Tagalog, Lines.Board));
        }

        [Test]
        public void EveryOneOffPhraseIsPoliteShortAndLocal()
        {
            int n = 0;
            foreach (var (dialect, tagalog, local) in RiderDialects.AllPhrases())
            {
                n++;
                Assert.AreNotEqual(RiderDialect.Tagalog, dialect);
                Assert.AreNotEqual(tagalog, local, "a real translation: " + local);
                Assert.AreEqual(local.ToUpperInvariant(), local, local);
                Assert.LessOrEqual(local.Length, 40, "fits a bubble: " + local);
                foreach (var w in local.Split(new[] { ' ', ',', '!', '?', '.', '*', '-' }, StringSplitOptions.RemoveEmptyEntries))
                    CollectionAssert.DoesNotContain(Rude, w, dialect + ": polite lines only: " + local);
            }
            Assert.Greater(n, 60);
        }

        [Test]
        public void IlocanoAndBicolanoStayOnTheirOwnRoutes()
        {
            var keep = RiderDialects.Current;
            try
            {
                var ilo = new System.Collections.Generic.HashSet<string>(RiderDialects.Lines(RiderDialect.Ilocano, Lines.Alight));
                var bik = new System.Collections.Generic.HashSet<string>(RiderDialects.Lines(RiderDialect.Bicolano, Lines.Alight));
                Assert.IsTrue(ilo.Contains("PARA, MANONG!"));
                Assert.IsTrue(bik.Contains("DIGDI SANA, MANOY!"));

                // Ilocos: Ilocano or Tagalog, never another local language
                RiderDialects.Current = RiderDialects.For(EnvironmentKind.Ilocos);
                int local = 0;
                for (int i = 0; i < 400; i++)
                {
                    string l = RiderDialects.Localize(Lines.Alight, Lines.Alight[0]);
                    Assert.IsTrue(ilo.Contains(l) || l == Lines.Alight[0], l);
                    if (ilo.Contains(l)) local++;
                }
                Assert.Greater(local, 280, "riders talk mostly in Ilocano (about 85%)");
                Assert.AreEqual("MAYSA NGA VIGAN, MANONG!", Enumerable.Range(0, 50).Select(_ => RiderDialects.Board("VIGAN", "ISANG VIGAN PO!")).First(x => x != "ISANG VIGAN PO!"));

                // Bicol: the Mayon ash bubble in Bicolano
                RiderDialects.Current = RiderDialects.For(EnvironmentKind.Bicol);
                const string ash = "TAKPAN ANG ILONG, KUYA! ABO NG MAYON!";
                Assert.IsTrue(Enumerable.Range(0, 50).Select(_ => RiderDialects.Phrase(ash)).Contains("TAHOBI AN DUNGO, MANOY! ABO KAN MAYON!"));

                // every other route (Manila, Baguio, Nayon …): Tagalog only
                foreach (EnvironmentKind env in Enum.GetValues(typeof(EnvironmentKind)))
                {
                    var d = RiderDialects.For(env);
                    if (d != RiderDialect.Tagalog) continue;
                    RiderDialects.Current = d;
                    for (int i = 0; i < 20; i++)
                    {
                        Assert.AreEqual(Lines.Alight[0], RiderDialects.Localize(Lines.Alight, Lines.Alight[0]), env.ToString());
                        Assert.AreEqual(ash, RiderDialects.Phrase(ash), env.ToString());
                        Assert.AreEqual("ISANG VIGAN PO!", RiderDialects.Board("VIGAN", "ISANG VIGAN PO!"), env.ToString());
                    }
                }
            }
            finally { RiderDialects.Current = keep; }
        }

        [Test]
        public void BaguioMixesIlocanoEnglishAndTagalog()
        {
            var keep = RiderDialects.Current;
            try
            {
                RiderDialects.Current = RiderDialects.For(EnvironmentKind.Baguio);
                var ilo = new System.Collections.Generic.HashSet<string>(RiderDialects.Lines(RiderDialect.Ilocano, Lines.Smooth));
                var eng = new System.Collections.Generic.HashSet<string>(RiderDialects.Lines(RiderDialect.Baguio, Lines.Smooth));
                var tag = new System.Collections.Generic.HashSet<string>(Lines.Smooth);
                int i = 0, e = 0, t = 0;
                for (int k = 0; k < 2000; k++)
                {
                    string tg = Lines.Smooth[k % Lines.Smooth.Length];
                    string l = RiderDialects.Localize(Lines.Smooth, tg);
                    if (ilo.Contains(l)) i++;
                    else if (eng.Contains(l)) e++;
                    else { Assert.IsTrue(tag.Contains(l), "only Ilocano, English or Tagalog in Baguio: " + l); t++; }
                }
                Assert.That(i, Is.InRange(760, 1040), "about 45% Ilocano");
                Assert.That(e, Is.InRange(200, 400), "about 15% English");
                Assert.That(t, Is.InRange(640, 960), "about 40% Tagalog");
                Assert.IsTrue(eng.Contains("GAWIS, MANONG!"), "a Cordilleran word now and then");
                // a pool with no English version: Ilocano or Tagalog, never Cebuano / Bicolano
                var iloBump = new System.Collections.Generic.HashSet<string>(RiderDialects.Lines(RiderDialect.Ilocano, Lines.Panic));
                for (int k = 0; k < 200; k++)
                {
                    string l = RiderDialects.Localize(Lines.Panic, Lines.Panic[0]);
                    Assert.IsTrue(l == Lines.Panic[0] || iloBump.Contains(l), l);
                }
            }
            finally { RiderDialects.Current = keep; }
        }

        [Test]
        public void EveryOneOffPhraseHasATagalogBubbleInTheGame()
        {
            // the keys must match the Tagalog bubbles exactly, or the translation would never show
            var known = new System.Collections.Generic.HashSet<string>
            {
                "PRRRT! TABI, KUYA!", "KUYA NAMAN!", "PRRRT! PULA NA, BOSS!", "KUYA, PULA NA!", "NAKU, NAUBUSAN!",
                "O, SAAN KA PUPUNTA? BAYAD MUNA!", "LATE NA 'KO DAHIL SA'YO, KUYA!", "ABOT AKO! SALAMAT, KUYA!",
                "SORRY PO, ETO NA BAYAD!", "KUYA, HUMINTO KA NAMAN!", "SIGE, WARNING MUNA. AYUSIN MO!", "HULI KA!",
                "SALAMAT SA PASAHERO, BOSS!", "SALAMAT PO, KUYA!", "WAAAH! DUMUDULAS!", "KAWAWA NAMAN ANG MAGSASAKA, KUYA!",
                "TAKPAN ANG ILONG, KUYA! ABO NG MAYON!", "SALAMAT, KUYA! NAKALABAS TAYO!", "*UBO* *UBO* ANG KAPAL NG ABO!",
            };
            foreach (var (dialect, tagalog, _) in RiderDialects.AllPhrases()) Assert.IsTrue(known.Contains(tagalog), dialect + ": " + tagalog);
        }

        private static void ClearPickHistory() =>
            ((System.Collections.IDictionary)typeof(Lines).GetField("Recent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null)).Clear();

        [Test]
        public void LocalLinesNeverChangeTheGamesRandomStreams()
        {
            var before = RiderDialects.Current;
            try
            {
                var seen = new HashSet<string>();
                foreach (var d in new[] { RiderDialect.Tagalog, RiderDialect.Waray, RiderDialect.Cebuano, RiderDialect.DavaoBisaya, RiderDialect.Ilocano, RiderDialect.Bicolano, RiderDialect.Baguio })
                {
                    RiderDialects.Current = d;
                    ClearPickHistory(); // the no-repeat memory of Lines.Pick, so each language starts alike
                    var rng = new GameRandom(77);
                    for (int i = 0; i < 40; i++) { Lines.Pick(Lines.Alight, rng); Lines.BoardFor(Sl, rng); }
                    seen.Add(rng.Next().ToString("R"));
                }
                Assert.AreEqual(1, seen.Count, "the same draws whatever the language");
                RiderDialects.Current = RiderDialect.Tagalog;
                var pool = new HashSet<string>(Lines.Alight);
                var r2 = new GameRandom(5);
                for (int i = 0; i < 30; i++) Assert.IsTrue(pool.Contains(Lines.Pick(Lines.Alight, r2)), "Tagalog routes: unchanged lines");
                RiderDialects.Current = RiderDialect.Waray;
                int local = 0;
                var waray = new HashSet<string>(RiderDialects.Lines(RiderDialect.Waray, Lines.Alight));
                var cebuano = new HashSet<string>(RiderDialects.Lines(RiderDialect.Cebuano, Lines.Alight));
                for (int i = 0; i < 400; i++)
                {
                    string l = Lines.Pick(Lines.Alight, r2);
                    if (waray.Contains(l) || cebuano.Contains(l)) local++;
                    else Assert.IsTrue(pool.Contains(l), "Tagalog fallback: " + l);
                }
                Assert.That(local, Is.InRange(300, 380), "about 85% local");
            }
            finally { RiderDialects.Current = before; }
        }
    }
}
