using System;
using System.Collections.Generic;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>Intramuros &amp; Binondo, Ilocos, Quiapo &amp; Divisoria, Bicol and the Signal #3 typhoon.</summary>
    public class NewRoutesTests
    {
        private static readonly EnvironmentKind[] Routes = { EnvironmentKind.Intramuros, EnvironmentKind.Ilocos, EnvironmentKind.Quiapo, EnvironmentKind.Bicol };

        private sealed class Sink : ISpawnSink
        {
            public IReadOnlyList<int> PlayerLanes { get; } = new[] { 1 };
            public readonly List<(HazardKind kind, int lane, float z)> Hazards = new List<(HazardKind, int, float)>();
            public readonly List<(PabiliStop stall, float z)> Pabili = new List<(PabiliStop, float)>();
            public void CollectBlockers(List<PredictBlocker> output) { }
            public void SpawnHazard(HazardKind kind, int lane, float z, float speed, bool solid) => Hazards.Add((kind, lane, z));
            public void SpawnCoins(CoinFormation formation, int lane, int lane2, float z, int count, float spacing) { }
            public void SpawnStop(PassengerStop stop, float z) { }
            public void SpawnPowerUp(PowerUpKind kind, int lane, float z) { }
            public void SpawnGem(int lane, float z) { }
            public void SpawnParol(int lane, float z) { }
            public void SpawnPostcard(int lane, float z) { }
            public void SpawnFreeGas(int lane, float z, float litres) { }
            public void SpawnPabili(PabiliStop stall, float z) => Pabili.Add((stall, z));
            public void SpawnStation(GasStation station, float z) { }
            public void SpawnIntersection(Intersection intersection, float z) { }
        }

        private static (SpawnDirector d, Sink sink, BalanceConfig cfg) Run(EnvironmentKind env, int seed, float km, Func<float, float> wet = null, Action<SpawnDirector> setup = null)
        {
            var sink = new Sink();
            var cfg = Environments.ApplyLanes(new BalanceConfig(), env);
            var rng = new GameRandom(seed);
            var d = wet == null
                ? new SpawnDirector(cfg, rng, sink, new PassengerRoute(cfg, rng, StopNames.ForEnvironment(env)), env)
                : new SpawnDirector(cfg, rng, sink, new PassengerRoute(cfg, rng, StopNames.ForEnvironment(env)), env, wet);
            setup?.Invoke(d);
            for (float dist = 0; dist < km * 1000f; dist += 5f) d.Update(dist, cfg.SpeedAt(dist));
            return (d, sink, cfg);
        }

        [Test]
        public void FourNewRoutesWithTwelveStopsEach()
        {
            Assert.AreEqual(15, Environments.All.Length); // + Sa Aming Nayon (NayonTests), Samar-Leyte and Davao City (VisayasMindanaoTests)
            Assert.AreEqual(8, Environments.DailyRoutes, "the daily challenge keeps to the routes every app version has");
            foreach (var env in Routes)
            {
                Assert.AreEqual(12, StopNames.ForEnvironment(env).Count, env.ToString());
                foreach (int i in StopNames.ForEnvironment(env)) Assert.LessOrEqual(StopNames.All[i].Length, 14, "fits the sign and the barker's bubble");
                Assert.IsTrue(RouteSections.Has(env));
                Assert.Greater(Environments.Get(env).UnlockDistance, 0);
            }
            for (int day = 20260101; day < 20260131; day++) Assert.Less((int)DailyChallenge.For(day).Environment, 8);
        }

        [Test]
        public void SectionBordersSitOnSceneryEdges()
        {
            // scenery slices are centred at w = -10 + 40k: their edges are at 40k - 30
            foreach (var env in Routes)
            {
                float w = 0f;
                for (int k = 0; k < 40; k++)
                {
                    float b = RouteSections.NextBorder(env, w);
                    if (b <= w || b > 100000f) break;
                    Assert.AreEqual(0f, ((b + RouteSections.GridShift) % SceneryBuilder.ChunkLength + SceneryBuilder.ChunkLength) % SceneryBuilder.ChunkLength, 1e-3f, $"{env} border at {b}");
                    Assert.AreNotEqual(RouteSections.At(env, b - 1f), RouteSections.At(env, b + 1f), $"{env}: the section changes at {b}");
                    w = b + 0.5f;
                }
            }
            Assert.AreEqual(0f, (RouteSections.LaharFirst + RouteSections.GridShift) % SceneryBuilder.ChunkLength, 1e-3f);
            Assert.AreEqual(0f, RouteSections.LaharPeriod % SceneryBuilder.ChunkLength, 1e-3f);
            Assert.AreEqual(0f, RouteSections.LaharLength % SceneryBuilder.ChunkLength, 1e-3f);
            Assert.IsTrue(RouteSections.IsLahar(EnvironmentKind.Bicol, RouteSections.LaharFirst + 1f));
            Assert.IsFalse(RouteSections.IsLahar(EnvironmentKind.Manila, RouteSections.LaharFirst + 1f));
        }

        [Test]
        public void EverySceneryVariantBuildsAndKeepsTheLanesClear()
        {
            foreach (var env in Routes)
            {
                int n = RouteSections.Variants(env);
                var seen = new HashSet<RouteSection>();
                for (int v = 0; v < n; v++)
                {
                    seen.Add(RouteSections.VariantSection(env, v));
                    Assert.AreEqual(RouteSections.Design(env, v), RouteSections.Design(env, RouteSections.Canonical(env, v)));
                    var m = SceneryProvinces.ChunkVariant(env, v);
                    Assert.Greater(m.TriangleCount, 100, $"{env} variant {v}");
                    // nothing low on the road itself: only lamp arms, lanterns, wires and arches above every vehicle
                    for (int sm = 0; sm < m.SubmeshKeys.Count; sm++)
                    {
                        string key = m.SubmeshKeys[sm];
                        if (key.Contains("haze") || key.Contains("pool")) continue; // light cones / pools: visual only
                        foreach (int i in m.SubmeshIndices[sm])
                        {
                            var p = m.Positions[i];
                            if (Math.Abs(p.X) < SceneryBuilder.RoadHalfWidth - 0.3f && p.Y > 0.3f)
                                Assert.Greater(p.Y, 5.5f, $"{env} variant {v}: {key} on the lanes at {p}");
                        }
                    }
                }
                CollectionAssert.AreEquivalent(RouteSections.Sections(env), seen, env.ToString());
            }
        }

        [Test]
        public void NewHazardModelsMatchTheirSize()
        {
            foreach (var (kind, model) in new (HazardKind, MeshData)[] {
                (HazardKind.Kalesa, RouteProps.Kalesa(0)), (HazardKind.Kariton, RouteProps.Kariton(1)), (HazardKind.Crowd, RouteProps.Crowd(2)),
                (HazardKind.MarketStall, RouteProps.MarketStall(0)), (HazardKind.FallenTree, RouteProps.FallenTree(0)), (HazardKind.DragonDance, RouteProps.DragonDance()) })
            {
                var def = HazardCatalog.Get(kind);
                var (min, max) = model.Bounds();
                Assert.LessOrEqual(Math.Max(-min.X, max.X), def.HalfWidth + 1.0f, kind + " width");
                Assert.LessOrEqual(Math.Max(-min.Z, max.Z), def.HalfLength + 1.0f, kind + " length");
                Assert.Greater(model.TriangleCount, 20);
            }
            Assert.IsTrue(HazardCatalog.StepsAsideOnHorn(HazardKind.Kalesa));
            Assert.IsTrue(HazardCatalog.IsMoving(HazardKind.Kalesa));
            Assert.IsFalse(HazardCatalog.IsMoving(HazardKind.Crowd));
        }

        [Test]
        public void RouteHazardsAppearOnTheirSectionsAndNowhereElse()
        {
            var log = new Dictionary<EnvironmentKind, HashSet<HazardKind>>();
            foreach (EnvironmentKind env in Enum.GetValues(typeof(EnvironmentKind)))
            {
                var set = new HashSet<HazardKind>();
                for (int seed = 1; seed <= 3; seed++)
                {
                    var (d, sink, cfg) = Run(env, seed * 77, 4f);
                    foreach (var h in sink.Hazards)
                    {
                        set.Add(h.kind);
                        Assert.That(h.lane, Is.InRange(0, cfg.laneCount - 1));
                        if (Environments.TwoWay(env) && HazardCatalog.IsMoving(h.kind) && (h.kind == HazardKind.Kalesa || h.kind == HazardKind.Kariton))
                            Assert.AreNotEqual(Environments.OncomingLane, h.lane, $"{env}: {h.kind} never in the oncoming lane");
                    }
                }
                log[env] = set;
            }
            Assert.Contains(HazardKind.Kalesa, new List<HazardKind>(log[EnvironmentKind.Intramuros]));
            Assert.Contains(HazardKind.Crowd, new List<HazardKind>(log[EnvironmentKind.Quiapo]));
            Assert.IsTrue(log[EnvironmentKind.Quiapo].Contains(HazardKind.MarketStall) || log[EnvironmentKind.Quiapo].Contains(HazardKind.Kariton), "Divisoria stalls or karitons");
            Assert.Contains(HazardKind.SandPatch, new List<HazardKind>(log[EnvironmentKind.Ilocos]));
            Assert.Contains(HazardKind.Kalesa, new List<HazardKind>(log[EnvironmentKind.Ilocos]), "Vigan kalesas");
            foreach (var env in new[] { EnvironmentKind.Manila, EnvironmentKind.Provincial, EnvironmentKind.Beach, EnvironmentKind.Mountain, EnvironmentKind.Edsa, EnvironmentKind.Cebu, EnvironmentKind.Baguio, EnvironmentKind.Fiesta })
                foreach (var k in new[] { HazardKind.Kalesa, HazardKind.Crowd, HazardKind.MarketStall, HazardKind.SandPatch, HazardKind.Kariton, HazardKind.DragonDance })
                    Assert.IsFalse(log[env].Contains(k), $"{env} must not get {k}");
        }

        [Test]
        public void OlderRoutesKeepTheirExactLayout()
        {
            // the new route code draws from its own stream: a dry run of an old route places nothing new
            foreach (var env in new[] { EnvironmentKind.Manila, EnvironmentKind.Provincial, EnvironmentKind.Baguio })
            {
                var (d, sink, _) = Run(env, 4242, 3f);
                Assert.AreEqual(0, d.PabiliPlaced, env.ToString());
                Assert.AreEqual(0, d.RouteExtrasPlaced, env.ToString());
                Assert.AreEqual(0, sink.Pabili.Count);
            }
        }

        [Test]
        public void AshDriftsLieOnlyInsideAshBanksAndAMaskStallStandsInThem()
        {
            int drifts = 0, masks = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var banks = new AshfallBanks(seed * 13, EnvironmentKind.Bicol);
                var (d, sink, cfg) = Run(EnvironmentKind.Bicol, seed, 9f, null, x => x.Ash = new AshfallBanks(seed * 13, EnvironmentKind.Bicol));
                foreach (var h in sink.Hazards)
                {
                    if (h.kind != HazardKind.AshDrift) continue;
                    drifts++; // where they lie: AshDriftsOnlyInDenseAsh
                }
                foreach (var (stall, _) in sink.Pabili)
                {
                    Assert.AreEqual(cfg.laneCount - 1, stall.Lane, "curb lane");
                    Assert.IsFalse(RouteSections.InChannel(EnvironmentKind.Bicol, stall.At), "never in the lahar channel");
                    if (stall.Item != PabiliRules.Mask) continue;
                    masks++;
                    Assert.Greater(banks.DensityAt(stall.At), 0.9f, $"mask stall inside an ash bank (seed {seed}, {stall.At} m)");
                }
                int spawned = sink.Pabili.FindAll(p => p.stall.Item == PabiliRules.Mask).Count;
                Assert.That(d.MaskStallsPlaced - spawned, Is.InRange(0, 1), "planned stalls spawn (the last may still be ahead)");
                Assert.IsTrue(d.RouteExtraLog.ContainsKey(HazardKind.AshDrift) || banks.Count == 0, $"seed {seed}: drifts in the ash");
            }
            Assert.Greater(drifts, 10, "ash drifts appear on the road");
            Assert.Greater(masks, 3, "face-mask stalls appear in the ash");
            // without ash (other routes, or the director not told) there are none
            var (_, plain, _) = Run(EnvironmentKind.Bicol, 2, 9f);
            Assert.IsFalse(plain.Hazards.Exists(h => h.kind == HazardKind.AshDrift));
            Assert.IsFalse(plain.Pabili.Exists(p => p.stall.Item == PabiliRules.Mask));
            Assert.IsTrue(HazardCatalog.Get(HazardKind.AshDrift).Soft, "a drift slows you, never crashes");
            Assert.AreEqual(RoadEventKind.AshDrift, RoadEvents.EventOf(HazardKind.AshDrift));
        }

        [Test]
        public void AshDriftsOnlyInDenseAsh()
        {
            var banks = new AshfallBanks(99, EnvironmentKind.Bicol);
            var sink = new Sink();
            var cfg = Environments.ApplyLanes(new BalanceConfig(), EnvironmentKind.Bicol);
            var rng = new GameRandom(5);
            var dir = new SpawnDirector(cfg, rng, sink, new PassengerRoute(cfg, rng, StopNames.ForEnvironment(EnvironmentKind.Bicol)), EnvironmentKind.Bicol) { Ash = banks };
            int checkedDrifts = 0;
            for (float dist = 0; dist < 9000f; dist += 5f)
            {
                int before = sink.Hazards.Count;
                dir.Update(dist, cfg.SpeedAt(dist));
                for (int i = before; i < sink.Hazards.Count; i++)
                {
                    if (sink.Hazards[i].kind != HazardKind.AshDrift) continue;
                    float w = dist - sink.Hazards[i].z; // spawn z is negative ahead of the player
                    Assert.GreaterOrEqual(banks.DensityAt(w), AshfallBanks.DriftFrom - 0.01f, $"drift at {w} m");
                    checkedDrifts++;
                }
            }
            Assert.Greater(checkedDrifts, 3);
        }

        [Test]
        public void AboSurvivorFitsTheServerScoreBound()
        {
            Assert.AreEqual(0, AshfallBanks.MaxSurvivals(1600f));
            Assert.AreEqual(1, AshfallBanks.MaxSurvivals(3000f));
            // the bound can never be beaten by real play: banks end after 1,960 m and are 1,760 m apart at least
            for (int seed = 1; seed < 40; seed++)
            {
                var banks = new AshfallBanks(seed, EnvironmentKind.Bicol);
                var list = banks.BanksTo(30000f);
                for (int i = 0; i < list.Count; i++)
                {
                    float clearedAt = list[i].to + AshfallBanks.Ramp;
                    Assert.LessOrEqual(i + 1, AshfallBanks.MaxSurvivals(clearedAt), $"seed {seed} bank {i}");
                }
            }
            var r = new RunReport { run_id = "a", duration = 300, distance = 3000, score = 99999999, ash_survived = 9 };
            int without = RunBounds.MaxScore(3000, 0, 0, 0, 0, 0, 0);
            RunBounds.Clamp(r);
            Assert.AreEqual(1, r.ash_survived, "capped by distance");
            Assert.AreEqual(without + AshfallBanks.SurvivorScore, r.score);
            Assert.AreEqual("negative", RunBounds.HardViolation(new RunReport { run_id = "b", duration = 300, distance = 100, ash_survived = -1 }));
        }

        [Test]
        public void PabiliStallsSitOnTheCurbWithTheSectionsItem()
        {
            foreach (var env in Routes)
            {
                var (d, sink, cfg) = Run(env, 31, 5f);
                Assert.GreaterOrEqual(sink.Pabili.Count, 3, env.ToString());
                float prev = -1e9f;
                foreach (var (stall, _) in sink.Pabili)
                {
                    Assert.AreEqual(cfg.laneCount - 1, stall.Lane, "curb lane");
                    Assert.IsNotEmpty(stall.Item);
                    Assert.AreEqual(PabiliRules.Item(env, stall.At), stall.Item, $"{env}: {stall.Item} at {stall.At}");
                    Assert.GreaterOrEqual(stall.At - prev, PabiliRules.SpacingMin - 1f);
                    Assert.IsFalse(RouteSections.InChannel(env, stall.At), "never in the lahar channel");
                    prev = stall.At;
                }
            }
            Assert.AreEqual("HOPIA", PabiliRules.Item(EnvironmentKind.Intramuros, 900f));
            Assert.AreEqual("", PabiliRules.Item(EnvironmentKind.Manila, 900f));
        }

        [Test]
        public void RouteRulesBehave()
        {
            var cfg = new BalanceConfig();
            float baseV = 15f;
            // cobbles: rushing fills the meter, gentle driving drains it
            float m = 0f;
            for (int i = 0; i < 100; i++) m = RouteRules.CobbleMeter(m, baseV, baseV, 0.05f);
            Assert.Greater(m, 0.9f);
            for (int i = 0; i < 100; i++) m = RouteRules.CobbleMeter(m, baseV * 0.5f, baseV, 0.05f);
            Assert.Less(m, 0.1f);
            // sand: braking at speed slides, braking slowly or coasting doesn't
            Assert.IsTrue(RouteRules.SandSlide(true, baseV, baseV));
            Assert.IsFalse(RouteRules.SandSlide(false, baseV, baseV));
            Assert.IsFalse(RouteRules.SandSlide(true, baseV * 0.3f, baseV));
            // wind changes speed by at most a few per cent, both ways
            Assert.That(RouteRules.WindSpeedFactor(1f), Is.InRange(1.0f, 1.1f));
            Assert.That(RouteRules.WindSpeedFactor(-1f), Is.InRange(0.9f, 1.0f));
            Assert.AreEqual(0f, RouteRules.WindAt(EnvironmentKind.Manila, 3000f));
            // the lahar channel: a moment's stop counts, a slow roll doesn't
            Assert.IsTrue(RouteRules.LaharStopped(0f, RouteRules.LaharStopSeconds, cfg));
            Assert.IsFalse(RouteRules.LaharStopped(3f, 5f, cfg));
            Assert.Greater(RouteRules.CrowdScale(DayOfWeek.Friday), RouteRules.CrowdScale(DayOfWeek.Monday), "Quiapo Fridays");
            Assert.IsTrue(RouteRules.HornBanned(EnvironmentKind.Ilocos, 100f), "Vigan is first");
            Assert.IsFalse(RouteRules.HornBanned(EnvironmentKind.Manila, 100f));
        }

        [Test]
        public void AshfallOnlyOnBicolAndNeverBlindsCompletely()
        {
            Assert.IsFalse(AshfallBanks.Has(EnvironmentKind.Manila));
            var a = new AshfallBanks(9, EnvironmentKind.Bicol);
            Assert.AreEqual(0f, a.DensityAt(100f), "clear at the start");
            float peak = 0f;
            for (float w = 0; w < 20000f; w += 10f) peak = Math.Max(peak, a.DensityAt(w));
            Assert.Greater(a.Count, 2);
            Assert.Greater(peak, 0.9f);
            Assert.AreEqual(0f, new AshfallBanks(9, EnvironmentKind.Ilocos).DensityAt(5000f));
            Assert.AreEqual(AshfallBanks.MinVisibility, AshfallBanks.FogEnd(210f, 1f), 1e-3f);
            Assert.AreEqual(210f, AshfallBanks.FogEnd(210f, 0f), 1e-3f);
        }

        [Test]
        public void ChineseNewYearWindowAndDates()
        {
            for (int y = 2026; y <= 2036; y++)
            {
                var cny = ChineseNewYear.DateFor(new DateTime(y, 2, 1));
                Assert.AreEqual(y, cny.Year);
                Assert.That(cny.Month, Is.InRange(1, 2));
                Assert.IsTrue(ChineseNewYear.Active(cny));
                Assert.IsTrue(ChineseNewYear.On(EnvironmentKind.Intramuros, cny));
                Assert.IsFalse(ChineseNewYear.On(EnvironmentKind.Manila, cny));
                Assert.IsFalse(ChineseNewYear.Active(cny.AddDays(40)));
            }
            Assert.AreEqual(new DateTime(2026, 2, 17), ChineseNewYear.DateFor(new DateTime(2026, 2, 1)));
            // dragon dances in Binondo only while it's on
            var (on, _, _) = Run(EnvironmentKind.Intramuros, 12, 6f, null, d => d.ChineseNewYear = true);
            var (off, _, _) = Run(EnvironmentKind.Intramuros, 12, 6f);
            Assert.Contains(RoadEventKind.DragonDance, on.EventLog);
            CollectionAssert.DoesNotContain(off.EventLog, RoadEventKind.DragonDance);
        }

        [Test]
        public void TyphoonSlowsByGustsAndPaysBayaniCoinsWithinBounds()
        {
            Assert.IsFalse(TyphoonRules.On(0.6f));
            Assert.IsTrue(TyphoonRules.On(1f));
            for (float w = 0; w < 3000f; w += 7f)
            {
                float f = TyphoonRules.SpeedFactor(TyphoonRules.Gust(w), 1f);
                Assert.That(f, Is.InRange(1f - TyphoonRules.GustSpeedShare - 1e-4f, 1f));
            }
            Assert.AreEqual(TyphoonRules.BayaniMaxEvacuees * TyphoonRules.BayaniCoinsPerEvacuee, TyphoonRules.BayaniCoins(999));
            Assert.LessOrEqual(TyphoonRules.BayaniCoins(999) + PabiliRules.TipCoins * 10, RunBounds.MaxCoins(6000f, 10), "server coin bound holds");
            // debris only in a typhoon
            var (wet, sinkW, _) = Run(EnvironmentKind.Provincial, 3, 4f, _ => 1f);
            var (dry, sinkD, _) = Run(EnvironmentKind.Provincial, 3, 4f, _ => 0f);
            Assert.Greater(wet.TyphoonHazardsPlaced, 2);
            Assert.AreEqual(0, dry.TyphoonHazardsPlaced);
            Assert.IsFalse(sinkD.Hazards.Exists(h => h.kind == HazardKind.Yero || h.kind == HazardKind.FallenTree));
        }

        [Test]
        public void AlbumHasFortyEightCardsAndTheWholeAlbumMovedToSet100()
        {
            Assert.AreEqual(15, Album.Routes);
            Assert.AreEqual(60, Album.Count);
            Assert.AreEqual(100, Album.WholeAlbumSet);
            Assert.Greater(Album.WholeAlbumSet, Album.Routes);
            var d = new SaveData();
            d.albumSets.Add(0);
            d.albumSets.Add(Album.LegacyWholeAlbumSet);
            SaveValidation.Sanitize(d);
            CollectionAssert.AreEquivalent(new[] { 0, Album.WholeAlbumSet }, d.albumSets, "an old whole-album claim becomes set 100");
            d.albumSets.Add(8); // the Intramuros set, claimed later
            SaveValidation.Sanitize(d);
            CollectionAssert.AreEquivalent(new[] { 0, 8, Album.WholeAlbumSet }, d.albumSets, "migrated once only");
        }
    
        [Test]
        public void PremiumRoutesNeedDistanceAndThenNoAdsOrThreeAds()
        {
            foreach (EnvironmentKind env in Enum.GetValues(typeof(EnvironmentKind)))
                Assert.AreEqual(Array.IndexOf(Routes, env) >= 0 || env == EnvironmentKind.SamarLeyte || env == EnvironmentKind.Davao, RoutePass.Premium(env), env.ToString());
            var d = SaveValidation.Sanitize(new SaveData());
            var env9 = EnvironmentKind.Ilocos;
            d.bestDistance = 100000f;
            Assert.IsTrue(RoutePass.Playable(d, EnvironmentKind.Fiesta), "the original routes stay free");
            Assert.IsFalse(RoutePass.Playable(d, env9), "distance alone is not enough");
            Assert.AreEqual(RoutePass.AdsNeeded, RoutePass.AdsLeft(d, env9));
            RoutePass.AddLocal(d, env9); RoutePass.AddLocal(d, env9);
            Assert.IsFalse(RoutePass.Playable(d, env9));
            RoutePass.AddLocal(d, env9);
            Assert.IsTrue(RoutePass.Playable(d, env9), "three ads unlock it for good");
            Assert.IsFalse(RoutePass.Playable(d, EnvironmentKind.Bicol), "per route");
            RoutePass.AddLocal(d, env9);
            Assert.AreEqual(RoutePass.AdsNeeded, RoutePass.Watched(d, env9), "capped");
            // No Ads opens all of them, but the distance still counts
            var p = SaveValidation.Sanitize(new SaveData { adFree = true });
            Assert.IsFalse(RoutePass.Playable(p, EnvironmentKind.Ilocos), "Ilocos still needs its distance");
            p.bestDistance = 100000f;
            foreach (var e in Routes) Assert.IsTrue(RoutePass.Playable(p, e), e.ToString());
            // the server's count never lowers the local one; a locked selection falls back to Manila
            RoutePass.Merge(d, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0, 9 });
            Assert.AreEqual(2, RoutePass.Watched(d, EnvironmentKind.Intramuros));
            Assert.AreEqual(3, RoutePass.Watched(d, env9));
            Assert.AreEqual(RoutePass.AdsNeeded, RoutePass.Watched(d, EnvironmentKind.Bicol));
            var s = new SaveData { bestDistance = 100000f, selectedEnvironment = (int)EnvironmentKind.Quiapo };
            SaveValidation.Sanitize(s);
            Assert.AreEqual(0, s.selectedEnvironment);
            Assert.AreEqual("routeunlock:10", AdPolicy.RewardData(RewardedKind.RouteUnlock, "10"));
        }
    
        [Test]
        public void ProvincialAndBicolAreTwoLaneTwoWayRoads()
        {
            foreach (var env in new[] { EnvironmentKind.Provincial, EnvironmentKind.Bicol })
            {
                var cfg = Environments.ApplyLanes(new BalanceConfig(), env);
                Assert.AreEqual(2, cfg.laneCount, env.ToString());
                Assert.AreEqual(3.6f, cfg.laneSpacing, 1e-4f, env.ToString());
                Assert.IsTrue(Environments.TwoWay(env), env.ToString());
                Assert.AreEqual("road_highway", Environments.RoadTexture(env));
                // oncoming traffic only in the left lane, your side stays passable
                var (d, sink, _) = Run(env, 777, 3f);
                Assert.Greater(d.OncomingPlaced, 0, env.ToString());
                foreach (var h in sink.Hazards) Assert.Less(h.lane, 2, env.ToString());
            }
            Assert.AreEqual(3, Environments.ApplyLanes(new BalanceConfig(), EnvironmentKind.Beach).laneCount, "the beach highway keeps three lanes");
        }

        [Test]
        public void BanguiTurbinesHaveTurningRotorsOffTheRoad()
        {
            int rotors = 0;
            for (int v = 0; v < RouteSections.Variants(EnvironmentKind.Ilocos); v++)
            {
                var m = SceneryProvinces.ChunkVariant(EnvironmentKind.Ilocos, v);
                bool bangui = RouteSections.VariantSection(EnvironmentKind.Ilocos, v) == RouteSection.Bangui;
                int here = 0;
                foreach (var a in m.Anchors)
                {
                    Assert.AreEqual(RouteProps.RotorAnchor, a.Name);
                    Assert.Less(a.Pos.X + a.Size, -SceneryBuilder.RoadHalfWidth, "blade tips never sweep over the road");
                    Assert.Greater(a.Pos.Y - a.Size, 5.5f, "blades clear the ground and everything on it");
                    here++;
                }
                Assert.AreEqual(bangui, here > 0, $"variant {v}");
                rotors += here;
            }
            Assert.Greater(rotors, 0);
            var rotor = RouteProps.WindmillRotor();
            Assert.Greater(rotor.TriangleCount, 20);
            var (min, max) = rotor.Bounds();
            Assert.LessOrEqual(Math.Max(max.Y, -min.Y), 1.01f, "blade length 1 around the hub");
            // the anchor survives being copied into another model
            var b = new MeshBuilder();
            var src = new MeshBuilder();
            RouteProps.Windmill(src, -20f, 0f, 0f, 22f, 0.5f);
            b.Append(src.Data, new V3(0, 0, 10f), default);
            Assert.AreEqual(1, b.Data.Anchors.Count);
            Assert.AreEqual(10f - 1.45f, b.Data.Anchors[0].Pos.Z, 1e-4f);
        }
    }
}
