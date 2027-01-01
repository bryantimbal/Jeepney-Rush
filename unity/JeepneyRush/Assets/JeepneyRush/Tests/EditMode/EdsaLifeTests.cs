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
            var t = LifeBuilder.MrtTrain();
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
    }
}
