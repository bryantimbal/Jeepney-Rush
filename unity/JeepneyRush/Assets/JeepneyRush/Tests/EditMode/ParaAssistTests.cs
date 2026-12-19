using System;
using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>PARA assist: holding BRAKE on a stop box (or the gas pad) always stops inside it.</summary>
    public class ParaAssistTests
    {
        private static readonly BalanceConfig Cfg = new BalanceConfig();

        /// <summary>Brakes from the moment the jeepney first touches the box; returns where the box ends up and the peak decel.</summary>
        private static (float zoneZ, float peak) BrakeFrom(float speed, float zoneZ, float length, float dt = 1f / 60f)
        {
            float peak = 0f;
            for (int i = 0; i < 100000 && speed > 0f; i++)
            {
                float decel = StopRules.InZone(zoneZ, 0, 0, Cfg, length) ? StopRules.AssistDecel(speed, zoneZ, length, Cfg) : Cfg.brakeDecel;
                peak = Math.Max(peak, decel);
                speed = float.IsPositiveInfinity(decel) ? 0f : Math.Max(0f, speed - decel * dt);
                zoneZ -= speed * dt; // the world moves toward the jeepney
            }
            return (zoneZ, peak);
        }

        [Test]
        public void NeverPassesTheFarLine([Values(4f, 10f, 16f, 24f, 30f)] float speed, [Values(16f, 14f)] float length)
        {
            float touch = length / 2f + Cfg.playerHalfLength + Cfg.zoneSlack; // first frame the box counts
            foreach (float z in new[] { touch, touch * 0.6f, 2f, 0f, -length / 2f + Cfg.playerHalfLength + 0.5f })
            {
                var (end, _) = BrakeFrom(speed, z, length);
                float gap = StopRules.FarLineDistance(end, length, Cfg);
                Assert.GreaterOrEqual(gap, -0.45f, $"v={speed} from z={z}: front bumper went {-gap:0.00} m past the far line");
                Assert.IsTrue(StopRules.InZone(end, 0, 0, Cfg, length), $"v={speed} from z={z}: stopped outside the box");
            }
        }

        [Test]
        public void AlreadyOverTheLineStopsAtOnce()
        {
            float z = -Cfg.stopZoneLength / 2f + 1f; // front bumper already 1.4 m past, still touching the box
            var (end, _) = BrakeFrom(12f, z, Cfg.stopZoneLength);
            Assert.AreEqual(z, end, 1e-4, "no further roll");
        }

        [Test]
        public void NormalBrakesWhenThereIsRoom()
        {
            // slow and early: the normal brakes already stop well inside, the assist adds nothing
            Assert.AreEqual(Cfg.brakeDecel, StopRules.AssistDecel(5f, 10f, Cfg.stopZoneLength, Cfg));
            var (_, peak) = BrakeFrom(5f, 11f, Cfg.stopZoneLength);
            Assert.AreEqual(Cfg.brakeDecel, peak, 1e-4);
            Assert.IsFalse(StopRules.IsHardStop(peak, Cfg));
        }

        [Test]
        public void TopSpeedLateIsAHardStop()
        {
            var (_, peak) = BrakeFrom(Cfg.maxSpeed, 2f, Cfg.stopZoneLength);
            Assert.IsTrue(StopRules.IsHardStop(peak, Cfg));
            Assert.AreEqual(float.PositiveInfinity, StopRules.AssistDecel(10f, -Cfg.stopZoneLength / 2f + Cfg.playerHalfLength, Cfg.stopZoneLength, Cfg), "at the line: stop now");
            Assert.AreEqual(Cfg.brakeDecel, StopRules.AssistDecel(0f, 0f, Cfg.stopZoneLength, Cfg), "standing still: nothing to do");
        }

        [Test]
        public void MarkingsCanFollowTheRoad()
        {
            // long flat paint is cut into ~1 m rows so RoadDecal can bend it onto hills and curves
            var zone = JeepneyRush.Logic.Geometry.PropBuilder.ParaZone(2.7f, 16f);
            int paintVerts = 0;
            foreach (var p in zone.Positions) if (Math.Abs(p.Y) < 0.001f && Math.Abs(p.Z) <= 8.001f) paintVerts++;
            Assert.GreaterOrEqual(paintVerts, 17 * 2, "a row of vertices at least every metre");
            CollectionAssert.Contains(zone.SubmeshKeys, "glow", "self-lit studs and chevrons");
            var pad = JeepneyRush.Logic.Geometry.PropBuilder.GasPad(3.2f, 2.7f, 14f);
            CollectionAssert.IsSupersetOf(pad.SubmeshKeys, new[] { "bubble", "glow", "utexa:gas_label" });
            CollectionAssert.DoesNotContain(JeepneyRush.Logic.Geometry.PropBuilder.GasStation(3.2f, 2.7f, 14f).SubmeshKeys, "bubble", "the pad is its own mesh now");
        }

        [Test]
        public void HardStopCostsLittle()
        {
            Assert.Less(DriverRating.Delta(RatingEvent.HardStop), 0f);
            Assert.Greater(DriverRating.Delta(RatingEvent.HardStop), DriverRating.Delta(RatingEvent.HumpFast), "smaller than flying over a hump");
        }
    
        [Test]
        public void CountdownShowsTheNextStop()
        {
            Assert.AreEqual("SAKAYAN 180 m", StopRules.Countdown(173.2f, false));
            Assert.AreEqual("SAKAYAN 42 m", StopRules.Countdown(41.1f, false));
            Assert.AreEqual("", StopRules.Countdown(120f, true), "hidden inside the zone");
            Assert.AreEqual("", StopRules.Countdown(-5f, false), "hidden once passed");
            Assert.AreEqual("", StopRules.Countdown(1500f, false), "hidden when far");
        }

        [Test]
        public void StopsAreFartherApartButReachable()
        {
            var c = new BalanceConfig();
            Assert.GreaterOrEqual(c.stopSpacingMin, 300f);
            Assert.LessOrEqual(c.stopSpacingMax * Environments.StopSpacingScale(EnvironmentKind.Mountain), 650f, "not too far");
            Assert.Less(Walkthrough.StopSpacingMax, c.stopSpacingMax, "first ride keeps stops close");
            Assert.Less(Walkthrough.StopSpacingMin, c.stopSpacingMin);
            Assert.Less(c.stopSpacingMax * Environments.StopSpacingScale(EnvironmentKind.Mountain), StopRules.CountdownMax, "countdown covers the widest gap");
        }
    }
}
