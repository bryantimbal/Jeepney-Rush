using System;
using System.Collections.Generic;
using JeepneyRush.Logic;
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
            foreach (EnvironmentKind env in Enum.GetValues(typeof(EnvironmentKind)))
                if (env != EnvironmentKind.Cebu && env != Dv && env != Sl) Assert.AreEqual(RiderDialect.Tagalog, RiderDialects.For(env), env.ToString());
            CollectionAssert.Contains(RiderDialects.Lines(RiderDialect.Cebuano, Lines.Alight), "LUGAR LANG, NONG!");
            CollectionAssert.Contains(RiderDialects.Lines(RiderDialect.Waray, Lines.Alight), "DIRI LA, MANOY!");
            CollectionAssert.Contains(RiderDialects.Lines(RiderDialect.Waray, Lines.Board), "BAYAD, ALAYON!");
            CollectionAssert.Contains(RiderDialects.Lines(RiderDialect.Cebuano, Lines.Board), "BAYAD, PALIHUG!");
            Assert.IsNull(RiderDialects.Lines(RiderDialect.Tagalog, Lines.Board));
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
                foreach (var d in new[] { RiderDialect.Tagalog, RiderDialect.Waray, RiderDialect.Cebuano, RiderDialect.DavaoBisaya })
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
                Assert.That(local, Is.InRange(220, 340), "about 70% local");
            }
            finally { RiderDialects.Current = before; }
        }
    }
}
