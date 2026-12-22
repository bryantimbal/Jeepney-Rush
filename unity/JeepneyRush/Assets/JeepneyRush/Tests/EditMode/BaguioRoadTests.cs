using System;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>Baguio: Session Road town stretches between winding two-lane mountain highway.</summary>
    public class BaguioRoadTests
    {
        private const EnvironmentKind B = EnvironmentKind.Baguio;

        [Test]
        public void TownAndHighwayStretchesAlternate()
        {
            Assert.IsTrue(MountainCity.IsTown(B, 0f) && MountainCity.IsTown(B, MountainCity.TownLength - 1f));
            Assert.IsTrue(MountainCity.IsHighway(B, MountainCity.TownLength + 10f));
            Assert.IsTrue(MountainCity.IsTown(B, MountainCity.Period + 20f), "the next town comes back");
            Assert.AreEqual(1, MountainCity.DropSide(600f));
            Assert.AreEqual(-1, MountainCity.DropSide(MountainCity.Period + 600f), "the drop changes side each stretch");
            Assert.AreEqual(0, MountainCity.KindAt(100f));
            for (int v = 0; v < MountainCity.Variants; v++)
                Assert.That(MountainCity.VariantKind(v), Is.InRange(-1, 1));
            // other routes are all "town": nothing changes for them
            Assert.IsTrue(MountainCity.IsTown(EnvironmentKind.Manila, 900f));
            Assert.IsFalse(MountainCity.IsHighway(EnvironmentKind.Mountain, 900f));
        }

        [Test]
        public void BaguioIsATwoWayTwoLaneClimb()
        {
            Assert.IsTrue(Environments.TwoWay(B));
            Assert.AreEqual(2, Environments.ApplyLanes(new BalanceConfig(), B).laneCount);
            Assert.Greater(Environments.UphillDrag(B), 0f);
            Assert.Greater(Environments.DownhillBoost(B), 0f);
            Assert.IsTrue(Environments.SlicedScenery(B));
            Assert.AreEqual(0f, Environments.DownhillBoost(EnvironmentKind.Mountain), "the concrete cliff road keeps its old feel");
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void HighwayHasHairpinsTownIsStraight(int seed)
        {
            var shape = new RoadShape(seed, B);
            var bends = HairpinRules.Find(B, shape, 0f, 6000f);
            Assert.That(bends.Count, Is.InRange(8, 30), "hairpins in 6 km");
            for (int i = 0; i < bends.Count; i++)
            {
                var h = bends[i];
                Assert.IsTrue(MountainCity.IsHighway(B, h.At), $"hairpin at {h.At:0} is out on the highway");
                Assert.That(h.SafeFactor, Is.InRange(0.45f, 0.8f));
                Assert.That(Math.Abs(h.Dir), Is.EqualTo(1));
                if (i > 0) Assert.GreaterOrEqual(h.At - bends[i - 1].At, HairpinRules.MinGap, "one sign per bend");
            }
            // Session Road itself is straight
            for (float w = 20f; w < MountainCity.TownLength - MountainCity.Blend; w += 10f)
                Assert.Less(Math.Abs(shape.Curvature(w)), HairpinRules.MinCurvature * 0.5f, $"town bend at {w}");
            Assert.LessOrEqual(MaxGrade(shape), RoadShape.MaxGrade(B) + 1e-4f);
        }

        private static float MaxGrade(RoadShape s) { float m = 0; for (float d = 0; d < 6000; d += 5) m = Math.Max(m, Math.Abs(s.Slope(d))); return m; }

        [Test]
        public void HighwayHasSomeButNotManyPassingZones()
        {
            int hw = 0, pass = 0;
            for (int seed = 1; seed <= 3; seed++)
            {
                var shape = new RoadShape(seed, B);
                for (float w = 0; w < 6000; w += 20)
                    if (MountainCity.IsHighway(B, w)) { hw++; if (MountainCity.PassingZone(B, shape, w)) pass++; }
            }
            float share = pass / (float)hw;
            Assert.That(share, Is.InRange(0.12f, 0.5f), "limited overtaking space");
        }

        [Test]
        public void TooFastIsJudgedAgainstTheSafeSpeed()
        {
            var h = new Hairpin { At = 100, Dir = 1, Curvature = 0.02f, SafeFactor = HairpinRules.SafeFactor(0.02f) };
            Assert.Less(HairpinRules.SafeFactor(0.03f), HairpinRules.SafeFactor(0.012f), "tighter bend, lower safe speed");
            Assert.IsFalse(HairpinRules.TooFast(10f * h.SafeFactor, 10f, h), "at the posted speed is fine");
            Assert.IsTrue(HairpinRules.TooFast(10f, 10f, h), "full speed into a hairpin is too fast");
            Assert.Less(DriverRating.Delta(RatingEvent.BendFast), 0f);
        }

        [Test]
        public void DownhillPushesUphillDragsAndBurns()
        {
            float drag = Environments.UphillDrag(B), push = Environments.DownhillBoost(B);
            Assert.Greater(HillRules.SpeedFactor(-0.12f, drag, push), 1f);
            Assert.LessOrEqual(HillRules.SpeedFactor(-0.5f, drag, push), 1f + HillRules.MaxDownhillBoost + 1e-5f, "at most +20%");
            Assert.AreEqual(HillRules.SpeedFactor(0.1f, drag), HillRules.SpeedFactor(0.1f, drag, push), "uphill is unchanged");
            Assert.Greater(HillRules.FuelFactor(0.1f, drag), 1f);
            Assert.AreEqual(1f, HillRules.FuelFactor(-0.1f, drag), "free-wheeling down");
            Assert.AreEqual(1f, HillRules.FuelFactor(0.1f, 0f), "flat routes burn as before");
            Assert.LessOrEqual(HillRules.FuelFactor(1f, drag), 1.35f + 1e-5f);
        }
    }
}
