using System;
using System.Collections.Generic;
using JeepneyRush.Logic.Geometry;

namespace JeepneyRush.Tests
{
    /// <summary>
    /// Finds z-fighting in a mesh: two faces looking the same way, overlapping, closer than a few
    /// millimetres apart and drawn differently (another colour or material). On a phone's depth
    /// buffer those flicker as the camera moves.
    /// </summary>
    public static class ZFight
    {
        public struct Hit
        {
            public V3 At, Normal;
            public float Gap;
            public string KeyA, KeyB;
            public override string ToString() => $"({At.X:F2},{At.Y:F2},{At.Z:F2}) n=({Normal.X:F1},{Normal.Y:F1},{Normal.Z:F1}) gap={Gap * 1000f:F1}mm {KeyA}/{KeyB}";
        }

        private struct T
        {
            public int A, B, C, Sub;
            public V3 N, Min, Max, Cen;
            public float D;
            public V2 Uv;
        }

        public static List<Hit> Find(MeshData m, float maxGap = 0.003f, float minOverlap = 0.003f, float minDot = 0.995f)
        {
            var tris = new List<T>();
            for (int s = 0; s < m.SubmeshIndices.Count; s++)
            {
                var idx = m.SubmeshIndices[s];
                for (int i = 0; i + 2 < idx.Count; i += 3)
                {
                    V3 a = m.Positions[idx[i]], b = m.Positions[idx[i + 1]], c = m.Positions[idx[i + 2]];
                    var n = V3.Cross(b - a, c - a);
                    float len = (float)Math.Sqrt(V3.Dot(n, n));
                    if (len < 1e-7f) continue;
                    n = n * (1f / len);
                    tris.Add(new T
                    {
                        A = idx[i], B = idx[i + 1], C = idx[i + 2], Sub = s, N = n, D = V3.Dot(n, a),
                        Min = new V3(Math.Min(a.X, Math.Min(b.X, c.X)), Math.Min(a.Y, Math.Min(b.Y, c.Y)), Math.Min(a.Z, Math.Min(b.Z, c.Z))),
                        Max = new V3(Math.Max(a.X, Math.Max(b.X, c.X)), Math.Max(a.Y, Math.Max(b.Y, c.Y)), Math.Max(a.Z, Math.Max(b.Z, c.Z))),
                        Cen = (a + b + c) * (1f / 3f), Uv = m.Uvs[idx[i]],
                    });
                }
            }
            var order = new List<int>();
            for (int i = 0; i < tris.Count; i++) order.Add(i);
            order.Sort((x, y) => tris[x].Min.X.CompareTo(tris[y].Min.X));
            var hits = new List<Hit>();
            var seen = new HashSet<(int, int, int)>();
            for (int oi = 0; oi < order.Count; oi++)
            {
                var p = tris[order[oi]];
                for (int oj = oi + 1; oj < order.Count && tris[order[oj]].Min.X <= p.Max.X + maxGap; oj++)
                {
                    var q = tris[order[oj]];
                    if (V3.Dot(p.N, q.N) < minDot) continue;
                    if (p.Max.Y + maxGap < q.Min.Y || q.Max.Y + maxGap < p.Min.Y || p.Max.Z + maxGap < q.Min.Z || q.Max.Z + maxGap < p.Min.Z) continue;
                    if (p.A == q.A || p.A == q.B || p.A == q.C || p.B == q.A || p.B == q.B || p.B == q.C || p.C == q.A || p.C == q.B || p.C == q.C) continue;
                    if (p.Sub == q.Sub && Math.Abs(p.Uv.X - q.Uv.X) < 1e-5f && Math.Abs(p.Uv.Y - q.Uv.Y) < 1e-5f && !m.SubmeshKeys[p.Sub].StartsWith("tex:")) continue; // same look: no visible flicker
                    // closest approach of q's corners to p's plane (tilted pairs meet along a line)
                    float g0 = V3.Dot(p.N, m.Positions[q.A]) - p.D, g1 = V3.Dot(p.N, m.Positions[q.B]) - p.D, g2 = V3.Dot(p.N, m.Positions[q.C]) - p.D;
                    float gmin = Math.Min(Math.Abs(g0), Math.Min(Math.Abs(g1), Math.Abs(g2)));
                    bool crosses = Math.Sign(g0) != Math.Sign(g1) || Math.Sign(g1) != Math.Sign(g2);
                    if (gmin > maxGap && !(crosses && Math.Max(Math.Abs(g0), Math.Max(Math.Abs(g1), Math.Abs(g2))) < 0.05f)) continue;
                    if (!Overlap(m, p, q, minOverlap)) continue;
                    var cell = ((int)Math.Floor(p.Cen.X * 20), (int)Math.Floor(p.Cen.Y * 20), (int)Math.Floor(p.Cen.Z * 20));
                    if (!seen.Add(cell)) continue;
                    hits.Add(new Hit { At = p.Cen, Normal = p.N, Gap = gmin, KeyA = m.SubmeshKeys[p.Sub], KeyB = m.SubmeshKeys[q.Sub] });
                }
            }
            return hits;
        }

        /// <summary>Do the two (parallel) triangles overlap by more than <paramref name="min"/> metres, seen along their normal?</summary>
        private static bool Overlap(MeshData m, T p, T q, float min)
        {
            var n = p.N;
            var u = Math.Abs(n.X) < 0.9f ? V3.Cross(n, new V3(1, 0, 0)) : V3.Cross(n, new V3(0, 1, 0));
            u = u * (1f / (float)Math.Sqrt(V3.Dot(u, u)));
            var v = V3.Cross(n, u);
            V2 P(int i) { var x = m.Positions[i]; return new V2(V3.Dot(x, u), V3.Dot(x, v)); }
            var a = new[] { P(p.A), P(p.B), P(p.C) };
            var b = new[] { P(q.A), P(q.B), P(q.C) };
            foreach (var tri in new[] { a, b })
                for (int e = 0; e < 3; e++)
                {
                    var d = new V2(tri[(e + 1) % 3].X - tri[e].X, tri[(e + 1) % 3].Y - tri[e].Y);
                    float l = (float)Math.Sqrt(d.X * d.X + d.Y * d.Y);
                    if (l < 1e-6f) return false;
                    var ax = new V2(-d.Y / l, d.X / l);
                    float a0 = float.MaxValue, a1 = float.MinValue, b0 = float.MaxValue, b1 = float.MinValue;
                    foreach (var x in a) { float s = x.X * ax.X + x.Y * ax.Y; a0 = Math.Min(a0, s); a1 = Math.Max(a1, s); }
                    foreach (var x in b) { float s = x.X * ax.X + x.Y * ax.Y; b0 = Math.Min(b0, s); b1 = Math.Max(b1, s); }
                    if (Math.Min(a1, b1) - Math.Max(a0, b0) < min) return false;
                }
            return true;
        }
    }
}
