using System.Collections.Generic;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>The live rear-view mirror: its camera must see down the cabin and out of the rear doorway.</summary>
    public class RearMirrorTests
    {
        private static bool Hits(V3 o, V3 d, V3 a, V3 b, V3 c, out float t)
        {
            t = 0f;
            V3 e1 = b - a, e2 = c - a, p = V3.Cross(d, e2);
            float det = V3.Dot(e1, p);
            if (System.Math.Abs(det) < 1e-9f) return false;
            float inv = 1f / det;
            V3 s = o - a;
            float u = V3.Dot(s, p) * inv;
            if (u < 0f || u > 1f) return false;
            V3 q = V3.Cross(s, e1);
            float v = V3.Dot(d, q) * inv;
            if (v < 0f || u + v > 1f) return false;
            t = V3.Dot(e2, q) * inv;
            return true;
        }

        /// <summary>What blocks the sight line from the mirror camera to a point (submesh keys), ignoring glass.</summary>
        private static List<string> Blockers(MeshData m, V3 from, V3 to)
        {
            var hit = new List<string>();
            V3 d = to - from;
            for (int s = 0; s < m.SubmeshKeys.Count; s++)
            {
                string key = m.SubmeshKeys[s];
                if (key == "glass" || key.StartsWith("glass")) continue;
                var idx = m.SubmeshIndices[s];
                for (int i = 0; i + 2 < idx.Count; i += 3)
                    if (Hits(from, d, m.Positions[idx[i]], m.Positions[idx[i + 1]], m.Positions[idx[i + 2]], out float t) && t > 0.001f && t < 1f)
                    { hit.Add(key); break; }
            }
            return hit;
        }

        [Test]
        public void EveryJeepneyShowsItsCabinAndTheRoadBehindInTheMirror()
        {
            foreach (var j in JeepneyCatalog.All)
            {
                var body = JeepneyBuilder.Build(j);
                var mp = CockpitBuilder.Layout(j).MirrorPos;
                var cam = new V3(mp.X, mp.Y, mp.Z - 0.03f);
                // through the open partition to the middle of the rear doorway, and on to the road 6 m behind
                var door = new V3(0f, 1.25f, JeepneyBuilder.BodyRearZ - 0.2f);
                var road = new V3(0f, 0.3f, JeepneyBuilder.BodyRearZ - 6f);
                CollectionAssert.IsEmpty(Blockers(body, cam, door), j.Id + ": the rear doorway is hidden from the mirror");
                CollectionAssert.IsEmpty(Blockers(body, cam, road), j.Id + ": the road behind is hidden from the mirror");
                // and the riders' benches (head height) on both sides
                foreach (float x in new[] { -0.6f, 0.6f })
                    CollectionAssert.IsEmpty(Blockers(body, cam, new V3(x, 1.5f, -1.2f)), j.Id + ": a rider's seat is hidden from the mirror");
            }
        }

        [Test]
        public void MirrorSettingsAreSane()
        {
            Assert.IsFalse(MirrorView.Live(0), "Low graphics keeps the painted mirror: no extra camera");
            Assert.IsTrue(MirrorView.Live(1) && MirrorView.Live(2));
            Assert.Greater(MirrorView.Width(2), MirrorView.Width(1));
            Assert.AreEqual(80, MirrorView.Height(1));
            Assert.AreEqual(2, MirrorView.Every(1), "Medium: every other frame");
            Assert.AreEqual(1, MirrorView.Every(2));
            Assert.Less(MirrorView.FogEnd, MirrorView.FarClip);
            Assert.Less(MirrorView.FarClip, 30f, "the road is only kept ~30 m behind the jeepney");
            Assert.AreNotEqual(MirrorView.MirrorOnlyLayer, MirrorView.CockpitLayer);
        }
    }
}
