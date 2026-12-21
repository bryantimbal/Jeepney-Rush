using System.Collections.Generic;

namespace JeepneyRush.Logic.Geometry
{
    /// <summary>
    /// Cuts a scenery chunk into short pieces along Z so each piece can follow a tight
    /// bend on its own (a rigid 40 m chunk would stick out of an S-bend). Triangles are
    /// assigned whole, by centroid, so nothing is split; each piece is re-centred on its
    /// own middle (returned in <see cref="Slice.CentreZ"/>).
    /// </summary>
    public static class MeshSlicer
    {
        public struct Slice { public float CentreZ; public MeshData Mesh; }

        public static List<Slice> SliceZ(MeshData src, float length, int count)
        {
            var result = new List<Slice>(count);
            float step = length / count, start = -length / 2f;
            var maps = new Dictionary<int, int>[count];
            for (int i = 0; i < count; i++)
            {
                result.Add(new Slice { CentreZ = start + step * (i + 0.5f), Mesh = new MeshData() });
                maps[i] = new Dictionary<int, int>();
            }
            for (int s = 0; s < src.SubmeshKeys.Count; s++)
            {
                var idx = src.SubmeshIndices[s];
                for (int t = 0; t + 2 < idx.Count; t += 3)
                {
                    float cz = (src.Positions[idx[t]].Z + src.Positions[idx[t + 1]].Z + src.Positions[idx[t + 2]].Z) / 3f;
                    int k = (int)System.Math.Floor((cz - start) / step);
                    if (k < 0) k = 0; else if (k >= count) k = count - 1;
                    var dst = result[k].Mesh;
                    var map = maps[k];
                    var list = dst.Submesh(src.SubmeshKeys[s]);
                    float shift = result[k].CentreZ;
                    for (int j = 0; j < 3; j++)
                    {
                        int v = idx[t + j];
                        if (!map.TryGetValue(v, out int nv))
                        {
                            nv = dst.Positions.Count;
                            var p = src.Positions[v];
                            dst.Positions.Add(new V3(p.X, p.Y, p.Z - shift));
                            dst.Normals.Add(src.Normals[v]);
                            dst.Uvs.Add(src.Uvs[v]);
                            map[v] = nv;
                        }
                        list.Add(nv);
                    }
                }
            }
            return result;
        }
    }
}
