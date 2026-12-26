using System;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class MountainRoadTests
    {
        [Test]
        public void MountainIsAConcreteZigzagWithoutHumps()
        {
            Assert.IsTrue(Environments.Concrete(EnvironmentKind.Mountain));
            Assert.IsTrue(Environments.CliffRoad(EnvironmentKind.Mountain));
            Assert.IsFalse(Environments.Humps(EnvironmentKind.Mountain), "no speed humps on a cliff road");
            Assert.IsTrue(Environments.Paved(EnvironmentKind.Mountain));
            Assert.IsFalse(Environments.Intersections(EnvironmentKind.Mountain), "no crossroads on the cliff");
            foreach (EnvironmentKind env in Enum.GetValues(typeof(EnvironmentKind)))
                if (env != EnvironmentKind.Mountain)
                {
                    Assert.IsFalse(Environments.CliffRoad(env), env.ToString());
                    // Sa Aming Nayon's dirt road has no humps and no traffic lights either (NayonTests)
                    Assert.AreEqual(env != EnvironmentKind.Nayon, Environments.Humps(env), env.ToString());
                    if (env != EnvironmentKind.Baguio) Assert.AreEqual(0f, Environments.UphillDrag(env), env.ToString()); // Baguio climbs too
                    Assert.AreEqual(env != EnvironmentKind.Nayon, Environments.Intersections(env), env.ToString());
                }
        }

        [Test]
        public void MountainBendsAndClimbsHarderThanAnyRoute()
        {
            float Bend(EnvironmentKind env) { var r = new RoadShape(3, env); float m = 0; for (float d = 400; d < 3000; d += 10) m = Math.Max(m, Math.Abs(r.RelLateral(d, 60))); return m; }
            float Climb(EnvironmentKind env) { var r = new RoadShape(3, env); float m = 0; for (float d = 400; d < 3000; d += 5) m = Math.Max(m, Math.Abs(r.Slope(d))); return m; }
            // Baguio's town stretches are straight, but its highway hairpins are as tight as the cliff road's
            foreach (EnvironmentKind env in Enum.GetValues(typeof(EnvironmentKind)))
                if (env != EnvironmentKind.Mountain && env != EnvironmentKind.Baguio) Assert.Greater(Bend(EnvironmentKind.Mountain), Bend(env), env.ToString());
            Assert.Greater(Climb(EnvironmentKind.Mountain), 0.1f, "proper switchback climbs");
            Assert.Less(Climb(EnvironmentKind.Mountain), RoadShape.MaxGrade(EnvironmentKind.Mountain));
        }

        [Test]
        public void UphillSlowsDownhillDoesNot()
        {
            float drag = Environments.UphillDrag(EnvironmentKind.Mountain);
            Assert.AreEqual(1f, HillRules.SpeedFactor(-0.12f, drag));
            Assert.AreEqual(1f, HillRules.SpeedFactor(0f, drag));
            Assert.AreEqual(1f, HillRules.SpeedFactor(0.12f, 0f), "flat routes ignore grade");
            float gentle = HillRules.SpeedFactor(0.04f, drag), steep = HillRules.SpeedFactor(0.12f, drag);
            Assert.Less(gentle, 1f);
            Assert.Less(steep, gentle);
            Assert.GreaterOrEqual(steep, HillRules.MinFactor, "never crawls");
            Assert.AreEqual(HillRules.MinFactor, HillRules.SpeedFactor(1f, drag));
        }

        [Test]
        public void SlicerKeepsEveryTriangleAndRecentresSlices()
        {
            var b = new MeshBuilder();
            for (float z = -19; z < 20; z += 2) b.Box("paint", "#888888", 1, 1, 1, 0, 0, z);
            var whole = b.Data;
            var slices = MeshSlicer.SliceZ(whole, SceneryBuilder.ChunkLength, 5);
            Assert.AreEqual(5, slices.Count);
            int tris = 0;
            foreach (var s in slices)
            {
                tris += s.Mesh.TriangleCount;
                foreach (var p in s.Mesh.Positions) Assert.LessOrEqual(Math.Abs(p.Z), SceneryBuilder.ChunkLength / 10f + 0.6f, "slice is centred on its own middle");
            }
            Assert.AreEqual(whole.TriangleCount, tris);
            Assert.AreEqual(-16f, slices[0].CentreZ, 1e-4);
            Assert.AreEqual(16f, slices[4].CentreZ, 1e-4);
        }

        [Test]
        public void MountainSceneryHasTheDropOnTheLeftAndTheWallOnTheRight()
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                var d = SceneryProvinces.MountainProvince(seed * 31, seed % 2 == 0);
                float minLeftY = 0, maxRightY = 0;
                foreach (var p in d.Positions)
                {
                    if (p.X < -SceneryBuilder.SidewalkOuter) minLeftY = Math.Min(minLeftY, p.Y);
                    if (p.X > SceneryBuilder.RoadHalfWidth + 4 && p.X < 20) maxRightY = Math.Max(maxRightY, p.Y);
                    // nothing on the road itself
                    if (Math.Abs(p.X) < SceneryBuilder.RoadHalfWidth - 0.01f) Assert.Fail($"vertex on the road at {p}");
                }
                Assert.Less(minLeftY, -40f, "valley below the guardrail");
                Assert.Greater(maxRightY, 7f, "rock wall rises on the right");
            }
            Assert.AreEqual(-60f, SceneryProvinces.CliffDropY(-100f));
            Assert.Less(SceneryProvinces.CliffDropY(-15f), 0f);
        }
    
        [Test]
        public void MountainCareerShiftsAreDoable()
        {
            foreach (var sh in Career.Shifts)
                if (sh.Env == EnvironmentKind.Mountain)
                    Assert.AreNotEqual(ShiftGoal.SmoothHumps, sh.Goal, sh.Id + ": no speed humps on the mountain");
        }
    }
}
