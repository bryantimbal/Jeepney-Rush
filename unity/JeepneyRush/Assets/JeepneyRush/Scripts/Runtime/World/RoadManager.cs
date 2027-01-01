using System.Collections.Generic;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Endless road: one long road mesh whose textures scroll, plus a ring of
    /// recycled scenery segments spawned ahead and recycled behind the camera.
    /// The player stays at z = 0; the world moves toward -Z.
    /// </summary>
    public sealed class RoadManager : MonoBehaviour
    {
        private const float RoadLength = 320f;
        private const float RoadNear = 30f; // metres behind the player still covered
        private const float RoadTexMetres = 12f;
        private const int CliffSlices = 5;

        private readonly List<RoadSegment> _active = new List<RoadSegment>();
        private readonly List<RoadSegment> _free = new List<RoadSegment>();
        private Material _road, _sidewalk, _curb;
        private const float RowMetres = 5f;
        /// <summary>Sa Aming Nayon: which strips drop away at the river crossings (none; ground: spillway river and bridge ravine; edge: the ravine only).</summary>
        private enum SinkKind { None, Ground, Edge }
        private sealed class Strip
        {
            public Mesh Mesh; public Vector3[] Base; public Vector3[] Work; public Vector3 Origin; public SinkKind Sink; public bool IsGround;
            // texture coordinates, kept in step when rows are moved onto the bridge's deck ends
            public Vector2[] Uv, UvWork; public Vector2 UvPerMetre; public bool Moved;
        }
        private readonly List<Strip> _strips = new List<Strip>();
        // Samar-Leyte: the water of San Juanico Strait under the bridge
        private GameObject _strait;
        private Mesh _straitMesh;
        private Vector3[] _straitBase, _straitWork;
        private bool _bent;
        private float _roadDry = 0.45f;
        private float _scroll;
        private System.Random _rng = new System.Random(42);
        public int ActiveSegments => _active.Count;

        /// <summary>
        /// EDSA: the nearest MRT station slice ahead of <paramref name="z"/> going <paramref name="dir"/>
        /// (+1 with the traffic, −1 against it), other than <paramref name="skip"/> (the one the train
        /// just left); null when none is in sight. Its local z is the middle of the platform.
        /// </summary>
        public Transform NextMrtStation(float z, float dir, Transform skip)
        {
            if (Environment != EnvironmentKind.Edsa) return null;
            Transform best = null;
            float bestD = float.MaxValue;
            foreach (var s in _active)
            {
                if (!MrtRun.StationVariant(s.Variant) || s.transform == skip) continue;
                float d = (s.transform.localPosition.z - z) * dir;
                if (d > MrtRun.StopWindow && d < bestD) { bestD = d; best = s.transform; }
            }
            return best;
        }

        public EnvironmentKind Environment { get; private set; }
        /// <summary>Parent of the scenery segments (bent rigidly by <see cref="RoadBender"/>).</summary>
        public Transform SegmentRoot { get; private set; }

        /// <summary>Destroys the current road and builds the one for <paramref name="env"/> (route change in the menu).</summary>
        public void Rebuild(EnvironmentKind env)
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            _active.Clear();
            _strips.Clear();
            _free.Clear();
            _strait = null;
            Build(env);
        }

        public void Build(EnvironmentKind env = EnvironmentKind.Manila, int segmentVariants = -1)
        {
            if (segmentVariants < 0) segmentVariants = ModelLibrary.VariantsFor(env);
            Environment = env;
            float centre = RoadLength / 2f - RoadNear; // spans z = -RoadNear .. RoadLength - RoadNear
            float roadW = SceneryBuilder.RoadHalfWidth * 2;
            bool paved = Environments.Paved(env);
            _road = MaterialLibrary.Surface(Environments.RoadTexture(env), new Vector2(1, RoadLength / RoadTexMetres));
            if (_road.HasProperty("_Smoothness")) _roadDry = _road.GetFloat("_Smoothness");
            float swW = SceneryBuilder.SidewalkOuter - SceneryBuilder.RoadHalfWidth;
            string ground = env == EnvironmentKind.Provincial || env == EnvironmentKind.Baguio || env == EnvironmentKind.Bicol || env == EnvironmentKind.Nayon ? "grass" : env == EnvironmentKind.Beach ? "sand" : env == EnvironmentKind.Mountain ? "dirt" : "sidewalk";
            _sidewalk = MaterialLibrary.Surface(ground, new Vector2(swW / 2f, RoadLength / 2f));
            _curb = MaterialLibrary.Surface(!paved ? "curb_dirt" : MountainCity.Has(env) || env == EnvironmentKind.Ilocos || env == EnvironmentKind.Intramuros ? "curb_concrete" : "curb", new Vector2(RoadLength / 4f, 1));

            if (env == EnvironmentKind.Nayon)
            {
                // three strips: the outer edges drop into the ravine beside the one-lane wooden bridge's deck
                float dw = RouteSections.DeckHalfWidth, ew = SceneryBuilder.RoadHalfWidth - dw, u = dw / roadW;
                Plane("RoadDeck", _road, new Vector3(0, 0, centre), new Vector2(dw * 2f, RoadLength), 0.5f - u, 0.5f + u); // under the deck it drops away too
                Plane("RoadEdge", _road, new Vector3(-(dw + ew / 2f), 0, centre), new Vector2(ew, RoadLength), 0f, 0.5f - u);
                Plane("RoadEdge", _road, new Vector3(dw + ew / 2f, 0, centre), new Vector2(ew, RoadLength), 0.5f + u, 1f);
            }
            else Plane("Road", _road, new Vector3(0, 0, centre), new Vector2(roadW, RoadLength));
            foreach (float s in new[] { -1f, 1f })
            {
                Plane("Sidewalk", _sidewalk, new Vector3(s * (SceneryBuilder.RoadHalfWidth + swW / 2f), SceneryBuilder.SidewalkHeight, centre), new Vector2(swW, RoadLength));
                // vertical curb face toward the road (texture runs along Z)
                float x = s * SceneryBuilder.RoadHalfWidth, h = SceneryBuilder.SidewalkHeight, hz = RoadLength / 2f;
                var nrm = new Vector3(-s, 0, 0);
                Quad("Curb", _curb, new Vector3(x, 0, centre - hz), new Vector3(x, h, centre - hz), new Vector3(x, h, centre + hz), new Vector3(x, 0, centre + hz), nrm,
                    new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            }
            var groundColor = env == EnvironmentKind.Provincial ? new Color(0.42f, 0.6f, 0.3f) : env == EnvironmentKind.Beach ? new Color(0.91f, 0.85f, 0.65f)
                : env == EnvironmentKind.Mountain ? new Color(0.3f, 0.42f, 0.26f) : env == EnvironmentKind.Baguio ? new Color(0.28f, 0.42f, 0.3f)
                : env == EnvironmentKind.Cebu ? new Color(0.45f, 0.44f, 0.42f) : env == EnvironmentKind.Bicol || env == EnvironmentKind.Nayon || env == EnvironmentKind.SamarLeyte ? new Color(0.4f, 0.58f, 0.3f)
                : env == EnvironmentKind.Ilocos ? new Color(0.78f, 0.7f, 0.52f) : new Color(0.42f, 0.42f, 0.44f);
            var groundMat = MaterialLibrary.Lit(Texture2D.whiteTexture, groundColor, 0, 0.1f);
            if (Environments.CliffRoad(env)) CliffGround(groundMat, centre);
            else if (MountainCity.Has(env)) { } // Baguio: every slice carries its own ground (the highway drops away)
            else Plane("Ground", groundMat, new Vector3(0, -0.05f, centre), new Vector2(240, RoadLength)).GetComponent<MeshRenderer>().receiveShadows = false;
            if (env == EnvironmentKind.SamarLeyte) BuildStrait(centre);

            SegmentRoot = new GameObject("Segments").transform;
            SegmentRoot.SetParent(transform, false);
            for (int i = 0; i < segmentVariants; i++)
            {
                GameObject go;
                if (Environments.SlicedScenery(env))
                {
                    // tight switchbacks: each 8 m slice follows the bend on its own
                    go = new GameObject("Segment" + i);
                    go.transform.SetParent(SegmentRoot, false);
                    go.AddComponent<SlicedSegment>();
                    int k = 0;
                    foreach (var (m, z) in ModelLibrary.ChunkSlices(env, i, CliffSlices))
                        ModelLibrary.Instantiate(m, "Slice" + k++, go.transform, castShadows: false).transform.localPosition = new Vector3(0, 0, z);
                    if (MountainCity.Has(env) && MountainCity.VariantKind(i) != 0)
                    {
                        // passing-zone line breaks, switched on where the road ahead is straight
                        var gaps = new GameObject("PassGaps");
                        gaps.transform.SetParent(go.transform, false);
                        int g = 0;
                        foreach (var (m, z) in ModelLibrary.PassGapSlices(CliffSlices))
                            ModelLibrary.Instantiate(m, "Gap" + g++, gaps.transform, castShadows: false).transform.localPosition = new Vector3(0, 0, z);
                        gaps.SetActive(false);
                    }
                }
                else
                {
                    var chunk = ModelLibrary.Chunk(env, i);
                    go = ModelLibrary.Instantiate(chunk, "Segment" + i, SegmentRoot, castShadows: false);
                    ModelLibrary.AttachMovingParts(chunk, go.transform); // Bangui: the turbines' blades turn
                }
                var seg = go.AddComponent<RoadSegment>();
                seg.Variant = i;
                go.SetActive(false);
                _free.Add(seg);
            }
            Layout();
        }

        /// <summary>
        /// Mountain road: solid ground on the cliff side (right), and on the left a grassy
        /// drop from the guardrail down to a valley floor 60 m below (terraces sit there).
        /// </summary>
        private void CliffGround(Material mat, float centre)
        {
            float z0 = centre - RoadLength / 2f, z1 = centre + RoadLength / 2f;
            float edge = SceneryBuilder.SidewalkOuter;
            var right = Plane("Ground", mat, new Vector3(edge + 60f, -0.05f, centre), new Vector2(120f, RoadLength));
            right.GetComponent<MeshRenderer>().receiveShadows = false;
            var dark = MaterialLibrary.Lit(Texture2D.whiteTexture, new Color(0.25f, 0.36f, 0.22f), 0, 0.1f);
            // the drop: steep near the road, gentler further down, then the valley floor
            var profile = new[] { new Vector2(-edge, 0f), new Vector2(-edge - 11f, -14f), new Vector2(-edge - 36f, -60f) };
            for (int i = 0; i + 1 < profile.Length; i++)
            {
                Vector2 o = profile[i + 1], n = profile[i]; // outer (lower) and inner (upper) edges
                var dir = n - o;
                var nrm = new Vector3(-dir.y, dir.x, 0).normalized;
                if (nrm.y < 0) nrm = -nrm;
                Quad("Drop", i == 0 ? dark : mat, new Vector3(o.x, o.y, z0), new Vector3(n.x, n.y, z0), new Vector3(n.x, n.y, z1), new Vector3(o.x, o.y, z1), nrm,
                    new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0)).GetComponent<MeshRenderer>().receiveShadows = false;
            }
            var valley = Plane("Valley", mat, new Vector3(-edge - 36f - 80f, -60f, centre), new Vector2(160f, RoadLength));
            valley.GetComponent<MeshRenderer>().receiveShadows = false;
        }

        /// <summary>Flat quad lying on XZ (local +Y up), size x by z.</summary>
        private GameObject Plane(string name, Material mat, Vector3 pos, Vector2 size, float u0 = 0f, float u1 = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            float hx = size.x / 2, hz = size.y / 2;
            // subdivided along Z so hills and bends can deform it (see Bend)
            var mesh = Grid(name, new Vector3(-hx, 0, -hz), new Vector3(hx, 0, -hz), size.y, Vector3.up, false, pos, u0, u1);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Arbitrary quad (world-local coordinates) with triangles wound to face <paramref name="normal"/>.</summary>
        private GameObject Quad(string name, Material mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            // a/b: the cross-section at the near end, d: far end of a (texture u runs along Z)
            var mesh = Grid(name, a, b, d.z - a.z, normal, true, Vector3.zero);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>
        /// Two-column grid from cross-section a→b (at the near end) extruded <paramref name="length"/>
        /// metres along +Z in <see cref="RowMetres"/> rows. UV: across = u, along = v
        /// (or swapped when <paramref name="uAlongZ"/>). Registered for bending.
        /// </summary>
        private Mesh Grid(string name, Vector3 a, Vector3 b, float length, Vector3 normal, bool uAlongZ, Vector3 origin, float u0 = 0f, float u1 = 1f)
        {
            int rows = Mathf.Max(1, Mathf.CeilToInt(length / RowMetres));
            var verts = new Vector3[(rows + 1) * 2];
            var nrm = new Vector3[verts.Length];
            var uv = new Vector2[verts.Length];
            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows, dz = length * t;
                verts[r * 2] = a + new Vector3(0, 0, dz);
                verts[r * 2 + 1] = b + new Vector3(0, 0, dz);
                nrm[r * 2] = nrm[r * 2 + 1] = normal;
                uv[r * 2] = uAlongZ ? new Vector2(t, 0) : new Vector2(u0, t);
                uv[r * 2 + 1] = uAlongZ ? new Vector2(t, 1) : new Vector2(u1, t);
            }
            var tris = new List<int>(rows * 6);
            bool flip = Vector3.Dot(Vector3.Cross(b - a, verts[2] - a), normal) < 0;
            for (int r = 0; r < rows; r++)
            {
                int i0 = r * 2, i1 = i0 + 1, i2 = i0 + 3, i3 = i0 + 2; // a, b, b', a'
                if (flip) tris.AddRange(new[] { i0, i2, i1, i0, i3, i2 });
                else tris.AddRange(new[] { i0, i1, i2, i0, i2, i3 });
            }
            var mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.normals = nrm;
            mesh.uv = uv;
            mesh.SetTriangles(tris, 0);
            // generous bounds: bending moves vertices far sideways / up on curves and hills
            mesh.bounds = new Bounds(new Vector3((a.x + b.x) / 2, 0, a.z + length / 2), new Vector3(Mathf.Abs(b.x - a.x) + 300f, 120f, length + 20f));
            var sink = name == "Sidewalk" || name == "Ground" ? SinkKind.Ground : name == "RoadEdge" || name == "RoadDeck" || name == "Curb" ? SinkKind.Edge : SinkKind.None;
            var perMetre = rows > 0 && length > 0.01f ? (uv[2] - uv[0]) / (length / rows) : Vector2.zero;
            _strips.Add(new Strip { Mesh = mesh, Base = verts, Work = (Vector3[])verts.Clone(), Origin = origin, Sink = sink, IsGround = name == "Ground", Uv = uv, UvWork = (Vector2[])uv.Clone(), UvPerMetre = perMetre });
            return mesh;
        }

        /// <summary>Deforms the road, sidewalk, curb and ground strips to the current <see cref="RoadCurve"/>.</summary>
        public void Bend()
        {
            if (!RoadCurve.Enabled)
            {
                if (!_bent) return;
                foreach (var st in _strips) { st.Mesh.vertices = st.Base; if (st.Moved) { st.Mesh.uv = st.Uv; st.Moved = false; } }
                _bent = false;
                return;
            }
            _bent = true;
            bool river = Environment == EnvironmentKind.Nayon, strait = Environment == EnvironmentKind.SamarLeyte;
            if (_strait != null) PlaceStrait();
            foreach (var st in _strips)
            {
                if (strait) { BendStrait(st); continue; }
                var sink = river ? st.Sink : SinkKind.None;
                bool moved = false;
                for (int i = 0; i < st.Base.Length; i++)
                {
                    var v = st.Base[i];
                    if (sink == SinkKind.None) { st.Work[i] = v + RoadCurve.Offset(st.Origin.z + v.z); continue; }
                    // Sa Aming Nayon: the grass shoulders and the ground drop away where the river runs past the
                    // spillway slab; at the wooden bridge they and the road's outer edges drop into the ravine,
                    // with the rows at the deck ends moved onto them so the drop never slides as you drive
                    float w = RoadCurve.Distance + st.Origin.z + v.z;
                    float dz = RouteSections.RavineSnap(w, RowMetres) - w;
                    if (dz != 0f) { v.z += dz; w += dz; moved = true; }
                    st.Work[i] = v + RoadCurve.Offset(st.Origin.z + v.z);
                    st.Work[i].y -= sink == SinkKind.Ground ? Mathf.Max(RouteSections.RiverCut(w), RouteSections.RavineCut(w)) : RouteSections.RavineCut(w);
                    st.UvWork[i] = st.Uv[i] + st.UvPerMetre * dz;
                }
                st.Mesh.vertices = st.Work;
                if (moved || st.Moved)
                {
                    // texture stays put on the moved rows (and goes back once they are no longer moved)
                    st.Mesh.uv = st.UvWork;
                    st.Moved = moved;
                }
            }
        }

        /// <summary>
        /// Samar-Leyte: the ground (not the road or the walkways: the bridge deck carries them) drops below the
        /// water of San Juanico Strait between the abutments, with the rows at the abutments moved onto them.
        /// </summary>
        private void BendStrait(Strip st)
        {
            bool moved = false;
            for (int i = 0; i < st.Base.Length; i++)
            {
                var v = st.Base[i];
                if (!st.IsGround) { st.Work[i] = v + RoadCurve.Offset(st.Origin.z + v.z); continue; }
                float w = RoadCurve.Distance + st.Origin.z + v.z;
                float dz = RouteSections.StraitSnap(w, RowMetres) - w;
                if (dz != 0f) { v.z += dz; w += dz; moved = true; }
                st.Work[i] = v + RoadCurve.Offset(st.Origin.z + v.z);
                st.Work[i].y -= RouteSections.StraitCut(w) + RouteSections.DeckRise(Environment, w); // level under the climbing deck
                st.UvWork[i] = st.Uv[i] + st.UvPerMetre * dz;
            }
            st.Mesh.vertices = st.Work;
            if (moved || st.Moved) { st.Mesh.uv = st.UvWork; st.Moved = moved; }
        }

        private void BuildStrait(float centre)
        {
            const float half = 260f; // wide enough for the big S and the far shores
            int rows = Mathf.CeilToInt(RoadLength / RowMetres);
            var verts = new Vector3[(rows + 1) * 2];
            var nrm = new Vector3[verts.Length];
            var tris = new int[rows * 6];
            for (int r = 0; r <= rows; r++)
            {
                float z = centre - RoadLength / 2f + RoadLength * r / rows;
                verts[r * 2] = new Vector3(-half, 0, z);
                verts[r * 2 + 1] = new Vector3(half, 0, z);
                nrm[r * 2] = nrm[r * 2 + 1] = Vector3.up;
            }
            for (int r = 0; r < rows; r++)
            {
                int i = r * 2, t = r * 6;
                tris[t] = i; tris[t + 1] = i + 2; tris[t + 2] = i + 1;
                tris[t + 3] = i + 1; tris[t + 4] = i + 2; tris[t + 5] = i + 3;
            }
            _straitMesh = new Mesh { name = "Strait" };
            _straitMesh.MarkDynamic();
            _straitMesh.vertices = verts;
            _straitMesh.normals = nrm;
            _straitMesh.triangles = tris;
            _straitBase = verts;
            _straitWork = (Vector3[])verts.Clone();
            _strait = new GameObject("Strait");
            _strait.transform.SetParent(transform, false);
            _strait.AddComponent<MeshFilter>().sharedMesh = _straitMesh;
            var mr = _strait.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialLibrary.Lit(Texture2D.whiteTexture, new Color(0.16f, 0.45f, 0.56f), 0f, 0.82f);
            mr.receiveShadows = false;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _strait.SetActive(false);
        }

        /// <summary>
        /// The strait's water: a flat sheet below the deck, kept level (the hills are flat at the bridge) and
        /// following the bend, shown only while a bridge is in view.
        /// </summary>
        private void PlaceStrait()
        {
            float b = RouteSections.CurrentOrNextSanJuanico(RoadCurve.Distance - RoadNear);
            float near = RoadCurve.Distance - RoadNear, far = RoadCurve.Distance + RoadLength - RoadNear;
            bool show = b < far && b + RouteSections.SjLength > near;
            if (_strait.activeSelf != show) _strait.SetActive(show);
            if (!show) return;
            // the sheet's rows follow the road's bend (they never move along the road)
            for (int i = 0; i < _straitBase.Length; i++)
            {
                var v = _straitBase[i];
                var o = RoadCurve.Offset(v.z);
                float y = o.y - RouteSections.StraitDepth - RouteSections.DeckRise(Environment, RoadCurve.Distance + v.z); // level: the deck climbs, the sea does not
                _straitWork[i] = new Vector3(v.x + o.x, y, v.z + o.z);
            }
            _straitMesh.vertices = _straitWork;
            _straitMesh.RecalculateBounds();
        }

        /// <summary>Rain makes the asphalt darker and glossy (reflections of the sky).</summary>
        /// <param name="ash">Mayon ashfall 0..1: a pale, matt coat of ash on the asphalt (the tint goes above 1 to lighten it)</param>
        public void SetWetness(float wet, float ash = 0f)
        {
            if (_road == null) return;
            float smooth = Mathf.Lerp(Mathf.Lerp(_roadDry, 0.88f, wet), 0.04f, ash * 0.8f);
            if (_road.HasProperty("_Smoothness")) _road.SetFloat("_Smoothness", smooth);
            if (_road.HasProperty("_Glossiness")) _road.SetFloat("_Glossiness", smooth);
            var c = Color.Lerp(Color.white, new Color(0.62f, 0.66f, 0.72f), wet);
            c = Color.Lerp(c, new Color(1.5f, 1.46f, 1.38f, 1f), Mathf.Clamp01(ash) * (1f - 0.5f * wet));
            if (_road.HasProperty("_BaseColor")) _road.SetColor("_BaseColor", c);
            if (_road.HasProperty("_Color")) _road.SetColor("_Color", c);
        }

        /// <summary>Places segments from just behind the camera to the horizon (5–7 active).</summary>
        public void Layout()
        {
            foreach (var s in _active) { s.gameObject.SetActive(false); _free.Add(s); }
            _active.Clear();
            float z = -RoadNear + SceneryBuilder.ChunkLength / 2f;
            // 7 active segments cover the camera to beyond the fog end; one spare for recycling
            while (z - SceneryBuilder.ChunkLength / 2f < 230f && _free.Count > 0)
            {
                Place(z);
                z += SceneryBuilder.ChunkLength;
            }
        }

        private void Place(float z)
        {
            var seg = PickFree(z);
            _free.Remove(seg);
            seg.transform.localPosition = new Vector3(0, 0, z);
            seg.gameObject.SetActive(true);
            _active.Add(seg);
        }

        /// <summary>
        /// A free segment for the slice centred at z. Baguio: the slice must match the stretch
        /// (Session Road town or mountain highway, and which side the drop is on); elsewhere any.
        /// </summary>
        private bool Fits(int v, RouteSection sec, int slot) =>
            RouteSections.VariantSection(Environment, v) == sec && (slot >= 0 ? RouteSections.Design(Environment, v) == slot : !RouteSections.Slotted(Environment, v));

        private RoadSegment PickFree(float z)
        {
            if (RouteSections.Has(Environment))
            {
                // newer routes: the slice must belong to the section of the road under it
                float c = RoadCurve.Distance + z;
                var sec = RouteSections.At(Environment, c);
                // San Juanico's abutments and arch, Davao's zone signs: each in its own place (slot), the
                // other slices from the section's ordinary ones
                int slot = RouteSections.Slot(Environment, c);
                int m = 0;
                foreach (var s in _free) if (Fits(s.Variant, sec, slot)) m++;
                if (m > 0)
                {
                    int k = _rng.Next(m);
                    foreach (var s in _free) if (Fits(s.Variant, sec, slot) && k-- == 0) return s;
                }
                m = 0;
                foreach (var s in _free) if (RouteSections.VariantSection(Environment, s.Variant) == sec) m++;
                if (m > 0)
                {
                    int k = _rng.Next(m);
                    foreach (var s in _free) if (RouteSections.VariantSection(Environment, s.Variant) == sec && k-- == 0) return s;
                }
                return _free[_rng.Next(_free.Count)];
            }
            if (!MountainCity.Has(Environment)) return _free[_rng.Next(_free.Count)];
            float w = RoadCurve.Distance + z;
            int kind = MountainCity.KindAt(w);
            int n = 0;
            foreach (var s in _free) if (MountainCity.VariantKind(s.Variant) == kind) n++;
            RoadSegment pick = null;
            if (n > 0)
            {
                int k = _rng.Next(n);
                foreach (var s in _free) if (MountainCity.VariantKind(s.Variant) == kind && k-- == 0) { pick = s; break; }
            }
            if (pick == null) pick = _free[_rng.Next(_free.Count)];
            var gaps = pick.transform.Find("PassGaps");
            if (gaps != null) gaps.gameObject.SetActive(MountainCity.PassingZone(Environment, RoadCurve.Shape, w));
            return pick;
        }

        public void Scroll(float dz)
        {
            if (dz < 0) { ScrollBack(-dz); return; }
            if (dz == 0) return;
            _scroll += dz;
            Offset(_road, 0, dz / RoadTexMetres);
            Offset(_sidewalk, 0, dz / 2f);
            Offset(_curb, dz / 4f, 0);
            float farthest = float.MinValue;
            foreach (var s in _active) { s.MoveBy(dz); farthest = Mathf.Max(farthest, s.transform.localPosition.z); }
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var s = _active[i];
                if (s.FrontZ < -RoadNear)
                {
                    _active.RemoveAt(i);
                    s.gameObject.SetActive(false);
                    _free.Add(s);
                    farthest += SceneryBuilder.ChunkLength;
                    Place(farthest);
                }
            }
        }

        /// <summary>Reversing: the street moves forward again; recycle the farthest segment to behind.</summary>
        private void ScrollBack(float dz)
        {
            _scroll -= dz;
            Offset(_road, 0, -dz / RoadTexMetres);
            Offset(_sidewalk, 0, -dz / 2f);
            Offset(_curb, -dz / 4f, 0);
            float nearest = float.MaxValue;
            RoadSegment far = null;
            foreach (var s in _active)
            {
                s.MoveBy(-dz);
                float z = s.transform.localPosition.z;
                nearest = Mathf.Min(nearest, z);
                if (far == null || z > far.transform.localPosition.z) far = s;
            }
            if (far != null && nearest - SceneryBuilder.ChunkLength / 2f > -RoadNear)
            {
                var p = far.transform.localPosition;
                p.z = nearest - SceneryBuilder.ChunkLength;
                far.transform.localPosition = p;
            }
        }

        private static void Offset(Material m, float du, float dv)
        {
            if (m == null) return;
            var o = m.mainTextureOffset;
            o.x = Mathf.Repeat(o.x + du, 1f);
            o.y = Mathf.Repeat(o.y + dv, 1f);
            m.mainTextureOffset = o;
        }
    }
}
