using System;
using System.Collections.Generic;
using System.Linq;
using JeepneyRush.Logic.Geometry;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>EDSA's digital billboards and the running MRT trains.</summary>
    public class EdsaLifeTests
    {
        private const float R = SceneryBuilder.RoadHalfWidth, SY = SceneryBuilder.SidewalkHeight;

        private static IEnumerable<V3> Tris(MeshData m, string key, Func<V3, bool> where = null)
        {
            int s = m.SubmeshKeys.IndexOf(key);
            if (s < 0) yield break;
            foreach (int i in m.SubmeshIndices[s]) if (where == null || where(m.Positions[i])) yield return m.Positions[i];
        }

        [Test]
        public void EdsaHasDigitalBillboardsAndAdvertiseHereBoards()
        {
            int boards = 0, advertise = 0, giants = 0;
            for (int seed = 1; seed <= 120; seed++)
            {
                var m = SceneryCities.Edsa(seed, seed % 9 == 0, seed % 13 == 0);
                Assert.IsFalse(m.SubmeshKeys.Contains("utex:shop_signs"), "EDSA's billboards are the LED ads");
                int s = m.SubmeshKeys.IndexOf(SceneryCities.EdsaAds);
                if (s < 0) continue;
                var idx = m.SubmeshIndices[s];
                for (int q = 0; q < idx.Count; q += 6)
                {
                    boards++;
                    var uv = Enumerable.Range(q, 6).Select(k => m.Uvs[idx[k]]).ToList();
                    int col = (int)Math.Floor(uv.Min(u => u.X) * SceneryCities.EdsaAdBoards);
                    foreach (var u in uv)
                    {
                        Assert.AreEqual(col, (int)Math.Floor(u.X * SceneryCities.EdsaAdBoards), "one board column per screen");
                        Assert.GreaterOrEqual(u.Y, 1f - 1f / SceneryCities.EdsaAdFrames, "starts on the first frame (the top row)");
                    }
                    if (col == SceneryCities.EdsaAdvertiseHere) advertise++;
                    var p = Enumerable.Range(q, 6).Select(k => m.Positions[idx[k]]).ToList();
                    if (p.Max(v => v.X) < 0f) // the left side: only the giant boards over the busway
                    {
                        giants++;
                        Assert.Greater(p.Min(v => v.Y), SY + 15f, "above the MRT trains and station roofs");
                        Assert.Less(p.Max(v => v.X), -R + 1.6f, "over the busway, at most just over the kerb lane");
                    }
                }
            }
            Assert.Greater(boards, 150);
            Assert.That(advertise, Is.InRange(boards / 8, boards / 2), "some boards are plain ADVERTISE HERE boards");
            Assert.Greater(giants, 15, "giant LED boards over the busway");
        }

        [Test]
        public void NothingNewStandsOnTheLanes()
        {
            for (int seed = 1; seed <= 120; seed++)
            {
                var m = SceneryCities.Edsa(seed, false, false);
                foreach (var key in m.SubmeshKeys.Where(k => k != "haze" && k != "lightpool")) // (lamp light in the air and on the road)
                    foreach (var v in Tris(m, key, p => p.X > -R + 0.5f && p.X < R - 0.5f && p.Y > SY + 0.1f && p.Y < SY + 5f))
                        Assert.Fail($"seed {seed}: {key} at ({v.X:0.0}, {v.Y:0.0}, {v.Z:0.0}) is over the lanes, low enough to hit");
            }
        }

        [Test]
        public void TrainsRunUnderTheWiresAndTheFlyovers()
        {
            for (int livery = 0; livery < LifeBuilder.MrtLiveries; livery++) TrainFits(LifeBuilder.MrtTrain(livery));
        }

        private static void TrainFits(MeshData t)
        {
            float top = t.Positions.Max(p => p.Y), len = t.Positions.Max(p => p.Z) - t.Positions.Min(p => p.Z);
            Assert.LessOrEqual(top, LifeBuilder.MrtTrainHeight + 0.001f);
            Assert.That(len, Is.InRange(36f, 40f), "three cars");
            const float rail = SceneryCities.MrtRailY;
            Assert.Less(rail + top, SceneryCities.MrtWireY - 0.03f, "under the catenary wires");
            Assert.Less(rail + top, SY + SceneryCities.FlyoverDeckY - 1.0f, "under a flyover's girder");
            float half = t.Positions.Max(p => Math.Abs(p.X));
            Assert.Less(half * 2f, SceneryCities.MrtTrack * 2f - 0.3f, "two trains pass each other with room to spare");
            Assert.Less(SceneryCities.MrtTrack + half, 3.5f - 0.1f, "inside the viaduct's parapets and wire posts");
        }

        [Test]
        public void TrainsStopAtTheStationPlatformSmoothly()
        {
            foreach (float cruise in new[] { 14f, 16f, 18f })
                foreach (float start in new[] { 150f, 190f, 240f })
                {
                    float z = 0f, v = cruise, stop = start, worst = 0f, t = 0f;
                    bool arrived = false;
                    const float dt = 1f / 30f;
                    while (!arrived && t < 120f)
                    {
                        float nv = JeepneyRush.Logic.MrtRun.Step(v, cruise, stop - z, dt, out arrived);
                        if (!arrived) worst = Math.Max(worst, (v - nv) / dt);
                        v = nv;
                        z += v * dt;
                        t += dt;
                        Assert.LessOrEqual(z, stop + 0.05f, $"never overshoots the platform (cruise {cruise}, {start} m)");
                    }
                    Assert.IsTrue(arrived, $"stops (cruise {cruise}, {start} m)");
                    Assert.AreEqual(stop, z, JeepneyRush.Logic.MrtRun.StopWindow + 0.05f, "the middle of the train at the middle of the platform");
                    Assert.LessOrEqual(worst, JeepneyRush.Logic.MrtRun.Brake * 1.6f, "no emergency braking");
                    // and pulls away again after the wait
                    float after = JeepneyRush.Logic.MrtRun.Step(0f, cruise, float.NaN, 1f, out _);
                    Assert.Greater(after, 0f);
                    Assert.LessOrEqual(JeepneyRush.Logic.MrtRun.Step(cruise, cruise, float.NaN, 5f, out _), cruise, "never faster than the line speed");
                }
        }

        [Test]
        public void ATrainTooCloseToAStationRunsThrough()
        {
            float z = 0f, v = 16f;
            const float dt = 1f / 30f;
            for (int i = 0; i < 120 && z < 40f; i++)
            {
                v = JeepneyRush.Logic.MrtRun.Step(v, 16f, 30f - z, dt, out bool arrived);
                Assert.IsFalse(arrived);
                Assert.GreaterOrEqual(v, 15.9f, "no emergency stop");
                z += v * dt;
            }
            Assert.Greater(z, 30f, "passed the station");
        }

        [Test]
        public void StationVariantsAreTheSlicesWithAStation()
        {
            for (int v = 0; v < 8; v++)
            {
                if (v == 4) continue; // the flyover slice
                var m = SceneryProvinces.ChunkVariant(JeepneyRush.Logic.EnvironmentKind.Edsa, v);
                bool canopy = m.Positions.Any(p => Math.Abs(p.Y - (SY + 14.45f)) < 0.01f && Math.Abs(p.X - SceneryCities.MrtX) < 6.01f);
                Assert.AreEqual(JeepneyRush.Logic.MrtRun.StationVariant(v), canopy, "variant " + v);
            }
        }

        [Test]
        public void DoorsOpenOnlyWhileTheTrainStandsAtAStation()
        {
            const float dwell = JeepneyRush.Logic.MrtRun.DwellSeconds;
            Assert.AreEqual(0f, JeepneyRush.Logic.MrtRun.DoorOpen(0f), "running: shut");
            Assert.AreEqual(0f, JeepneyRush.Logic.MrtRun.DoorOpen(dwell), "just stopped: still shut");
            Assert.AreEqual(1f, JeepneyRush.Logic.MrtRun.DoorOpen(dwell / 2f), "open in the middle of the wait");
            Assert.AreEqual(0f, JeepneyRush.Logic.MrtRun.DoorOpen(0.5f), "shut again before it leaves");
            float last = 0f;
            for (float left = dwell; left > dwell / 2f; left -= 0.05f)
            {
                float k = JeepneyRush.Logic.MrtRun.DoorOpen(left);
                Assert.GreaterOrEqual(k, last - 1e-4f, "opens smoothly");
                last = k;
            }
        }

        [Test]
        public void DoorLeavesSitOnTheTrainsSides()
        {
            var leaves = LifeBuilder.MrtDoorLeaves().ToList();
            Assert.AreEqual(24, leaves.Count, "3 cars x 2 doorways x 2 sides x 2 leaves");
            var leaf = LifeBuilder.MrtDoorLeaf(1);
            float half = leaves.Max(l => Math.Abs(l.pos.X)) + leaf.Positions.Max(p => Math.Abs(p.X));
            Assert.Less(half * 2f, SceneryCities.MrtTrack * 2f - 0.2f, "two trains still pass with doors on");
            var doorways = new List<float>();
            for (int c = -1; c <= 1; c++) foreach (float dz in new[] { -3.1f, 3.1f }) doorways.Add(c * 12.8f + dz);
            foreach (var (pos, dir) in leaves)
            {
                float mid = doorways.OrderBy(d => Math.Abs(d - pos.Z)).First();
                Assert.AreEqual(Math.Sign(dir), Math.Sign(pos.Z - mid), "each leaf slides away from the middle of its doorway");
            }
        }
    }
}
