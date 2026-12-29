using System;
using System.Linq;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class TerminalIntroTests
    {
        private static readonly EnvironmentKind[] Routes = (EnvironmentKind[])Enum.GetValues(typeof(EnvironmentKind));

        [Test]
        public void ShotsRunInOrderWithoutGaps()
        {
            float prev = 0f;
            foreach (var s in TerminalIntro.Shots)
            {
                Assert.AreEqual(prev, TerminalIntro.ShotStart(s), 1e-4, s.ToString());
                Assert.Greater(TerminalIntro.ShotEnd(s), TerminalIntro.ShotStart(s) + 1.5f, "every shot lasts long enough to read");
                prev = TerminalIntro.ShotEnd(s);
            }
            Assert.AreEqual(TerminalIntro.Duration, prev, 1e-4);
            for (float t = 0; t < TerminalIntro.Duration; t += 0.05f)
            {
                var s = TerminalIntro.ShotAt(t);
                Assert.That(t >= TerminalIntro.ShotStart(s) && t < TerminalIntro.ShotEnd(s), $"t={t}");
            }
            Assert.Less(TerminalIntro.CallAt, TerminalIntro.BarkerEnd);
            Assert.Greater(TerminalIntro.CallAt, TerminalIntro.FlybyEnd);
            Assert.That(TerminalIntro.TapikAt > TerminalIntro.BarkerEnd && TerminalIntro.HornAt < TerminalIntro.FrontEnd);
        }

        [Test]
        public void EveryRouteHasItsOwnTerminalNamedAfterItsStops()
        {
            foreach (var env in Routes)
            {
                var s = TerminalIntro.For(env);
                Assert.AreEqual(env, s.Env);
                var stops = StopNames.ForEnvironment(env).Select(i => StopNames.All[i]).ToList();
                Assert.Contains(s.Destination, stops, $"{env}: the destination is a stop of the route");
                Assert.AreNotEqual(s.Name, s.Destination);
                foreach (var text in new[] { TerminalIntro.ArchText(s), s.Name, s.Destination, "- " + s.Destination })
                    foreach (char c in text) Assert.That(StrokeFont.CanDraw(c), $"{env}: '{c}' in \"{text}\" can be painted");
                foreach (var col in new[] { s.Lot, s.Road, s.RoadLine, s.Roof, s.Wall, s.Arch, s.ArchText }) Assert.IsFalse(string.IsNullOrEmpty(col), env.ToString());
            }
            Assert.AreEqual(TerminalStyle.Barrio, TerminalIntro.StyleOf(EnvironmentKind.Nayon));
            Assert.AreEqual(TerminalStyle.Mountain, TerminalIntro.StyleOf(EnvironmentKind.Baguio));
            Assert.AreEqual(TerminalStyle.City, TerminalIntro.StyleOf(EnvironmentKind.Manila));
            Assert.IsTrue(TerminalIntro.For(EnvironmentKind.Bicol).Volcano);
            Assert.IsTrue(TerminalIntro.For(EnvironmentKind.Beach).Sea);
            Assert.AreEqual(Routes.Length, Routes.Select(e => TerminalIntro.For(e).Name).Distinct().Count(), "each route's terminal has its own name");
        }

        [Test]
        public void TerminalsBuildForEveryRouteWithinBudget()
        {
            foreach (var env in Routes)
            {
                var m = TerminalBuilder.Build(env);
                Assert.Greater(m.Positions.Count, 1000, env.ToString());
                Assert.Less(m.Positions.Count, 65000, $"{env}: one 16-bit mesh");
            }
            Assert.Less(Palette.Shared.Colors.Count, Palette.Size * Palette.Size, "palette not full");
        }

        [Test]
        public void TheCameraStaysClearOfTheJeepneyAndUnderTheGateArch()
        {
            for (float t = 0; t < TerminalIntro.Duration; t += 0.02f)
            {
                var c = TerminalIntro.CameraAt(t);
                Assert.Greater(c.Pos.Y, 0.8f, $"t={t}: above the ground");
                Assert.That(c.Fov > 30f && c.Fov < 70f);
                var (j, yaw) = TerminalIntro.JeepneyAt(t);
                // never inside the jeepney's body (2.4 m wide, 6.8 m long around its centre)
                double r = yaw * Math.PI / 180.0, dx = c.Pos.X - j.X, dz = c.Pos.Z - j.Z;
                double side = dx * Math.Cos(r) - dz * Math.Sin(r), along = dx * Math.Sin(r) + dz * Math.Cos(r);
                Assert.IsFalse(Math.Abs(side) < 1.6 && along > -3.8 && along < 4.1 && c.Pos.Y < 3.2, $"t={t}: camera inside the jeepney");
                // passing the gate at street level: between the pillars and under the arch (the aerial flies high above it)
                if (Math.Abs(c.Pos.Z - TerminalIntro.GateZ) < 0.8f && c.Pos.Y < TerminalIntro.ArchBottom + 3f)
                {
                    Assert.Less(Math.Abs(c.Pos.X), TerminalIntro.GateHalfWidth - 0.6f, $"t={t}: clear of the pillars");
                    Assert.Less(c.Pos.Y, TerminalIntro.ArchBottom - 0.3f, $"t={t}: under the arch");
                }
                // inside the walls (or out on the main road)
                Assert.Less(Math.Abs(c.Pos.X), TerminalIntro.WallHalfWidth - 0.5f, $"t={t}");
                Assert.Greater(c.Pos.Z, TerminalIntro.WallBackZ + 0.5f, $"t={t}");
            }
        }

        [Test]
        public void TheJeepneyPullsOutThroughTheGateIntoTheRightLane()
        {
            var (p0, y0) = TerminalIntro.JeepneyAt(0f);
            Assert.AreEqual(0f, p0.X); Assert.AreEqual(0f, p0.Z); Assert.AreEqual(0f, y0);
            var last = TerminalIntro.ExitPose(0f).Pos;
            for (float s = 0.1f; s < 40f; s += 0.1f)
            {
                var (p, yaw) = TerminalIntro.ExitPose(s);
                float step = (float)Math.Sqrt((p.X - last.X) * (p.X - last.X) + (p.Z - last.Z) * (p.Z - last.Z));
                Assert.AreEqual(0.1f, step, 0.02f, $"s={s}: smooth path");
                Assert.That(yaw >= 0f && yaw <= 90.001f);
                if (Math.Abs(p.Z - TerminalIntro.GateZ) < 1.5f) Assert.Less(Math.Abs(p.X) + 1.2f, TerminalIntro.GateHalfWidth - 0.4f, "through the gate, not the pillars");
                last = p;
            }
            var (end, endYaw) = TerminalIntro.JeepneyAt(TerminalIntro.Duration);
            Assert.AreEqual(90f, endYaw, 1e-3, "heading along the main road");
            Assert.AreEqual(TerminalIntro.ExitLaneZ, end.Z, 1e-3);
            Assert.Less(Math.Abs(TerminalIntro.ExitLaneZ - TerminalIntro.MainRoadZ), TerminalIntro.MainRoadWidth / 2f - 1.2f, "in a lane of the road");
            Assert.Less(TerminalIntro.ExitLaneZ, TerminalIntro.MainRoadZ, "driving on the right (heading +x, the right lane is the near one)");
            Assert.Greater(end.X, TerminalIntro.TurnRadius);
        }

        [Test]
        public void TheLineBoardsUntilTheSeatsAreFull()
        {
            foreach (int seats in new[] { 5, 8, 10, 15 })
            {
                Assert.AreEqual(0, TerminalIntro.SeatedAt(0f, seats));
                Assert.AreEqual(0, TerminalIntro.SeatedAt(TerminalIntro.BoardingStart, seats));
                Assert.AreEqual(seats, TerminalIntro.SeatedAt(TerminalIntro.BoardingEnd, seats), "PUNO NA when the barker says so");
                Assert.LessOrEqual(TerminalIntro.BoardingEnd, TerminalIntro.FullAt);
                int prev = 0;
                for (float t = 0; t < TerminalIntro.Duration; t += 0.05f) { int n = TerminalIntro.SeatedAt(t, seats); Assert.GreaterOrEqual(n, prev); prev = n; }
                Assert.Greater(TerminalIntro.QueueLength(seats), seats, "some wait for the next jeepney");
                for (int i = 1; i < seats; i++) Assert.Greater(TerminalIntro.BoardTime(i, seats) - TerminalIntro.BoardTime(i - 1, seats), 0.3f, "one at a time");
            }
            // the line stands between its railings, under the shed
            for (int k = 0; k < TerminalIntro.QueueLength(15); k++)
            {
                var p = TerminalIntro.QueueSlot(k);
                Assert.Less(Math.Abs(p.X - TerminalIntro.QueueHead.X), 0.6f);
                Assert.Greater(p.Z, TerminalIntro.ShedZ1, "under the shed");
            }
        }

        [Test]
        public void IntroFovKeepsThePortraitFraming()
        {
            Assert.AreEqual(50f, ScreenLayout.IntroFov(50f, 9f / 16f), 0.01f);
            Assert.Greater(ScreenLayout.IntroFov(50f, 0.45f), 50f, "taller phone: wider vertical so the sides stay in");
            Assert.LessOrEqual(ScreenLayout.IntroFov(50f, 0.3f), 62.5f);
            Assert.GreaterOrEqual(ScreenLayout.IntroFov(50f, 16f / 9f), 35f);
        }

        [Test]
        public void NameCardShowsTheTalyerNameAndPlate()
        {
            var look = new JeepneyLook { jeepney = "pilipinas", name = "Mang Kanor & Co", plate = "jrp 2026" };
            Assert.AreEqual("MANG KANOR & CO", TerminalIntro.CardTitle(look, "Pilipinas"));
            var d = TerminalIntro.CardDetails(look, "Pilipinas", "Chrome Kabayo", 12);
            StringAssert.Contains("PILIPINAS", d);
            StringAssert.Contains("CHROME KABAYO", d);
            StringAssert.Contains("PLAKA: JRP 2026", d);
            StringAssert.Contains("12 UPUAN", d);
            // no custom name: the jeepney's own name is the title
            Assert.AreEqual("PILIPINAS", TerminalIntro.CardTitle(new JeepneyLook { jeepney = "pilipinas" }, "Pilipinas"));
            Assert.AreEqual("PILIPINAS", TerminalIntro.CardTitle(null, "Pilipinas"));
            Assert.AreEqual("5 UPUAN", TerminalIntro.CardDetails(null, "Pilipinas", null, 5));
            StringAssert.Contains(TerminalIntro.For(EnvironmentKind.Manila).Destination + "!", TerminalIntro.BarkerCall(TerminalIntro.For(EnvironmentKind.Manila)));
        }
    }
}
