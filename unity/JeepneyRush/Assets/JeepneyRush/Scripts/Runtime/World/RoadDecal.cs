using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Road paint that follows the road surface point by point (Sakayan boxes, the gas pad).
    /// <see cref="RoadBender"/> bends each roadside object rigidly around its centre, which is fine
    /// for a shed or a sign but makes a 16 m flat box sink under the road on hills and drift on
    /// bends: the "fading" markings. After the bender runs, this moves every vertex onto the road
    /// at its own distance ahead. The mesh is built with ~1 m rows so it can follow the curve.
    /// Runs after RoadBender (order -500) and allocates nothing per frame.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(MeshFilter))]
    public sealed class RoadDecal : MonoBehaviour
    {
        /// <summary>The roadside object that RoadBender bends (the stop / station root).</summary>
        public Transform Root;

        private Mesh _mesh;
        private Vector3[] _base, _work;
        private bool _bent;

        private void Awake()
        {
            var mf = GetComponent<MeshFilter>();
            _mesh = Instantiate(mf.sharedMesh);
            _mesh.name = mf.sharedMesh.name + "_decal";
            _mesh.MarkDynamic();
            mf.sharedMesh = _mesh;
            _base = _mesh.vertices;
            _work = new Vector3[_base.Length];
            if (Root == null) Root = transform.parent;
        }

        private void LateUpdate()
        {
            if (Root == null || Root.parent == null) return;
            if (!RoadCurve.Enabled)
            {
                if (_bent) { _mesh.vertices = _base; _mesh.RecalculateBounds(); _bent = false; }
                return;
            }
            var container = Root.parent;
            // where the root sits on the straight road (the bender only shifts x/y, never z)
            Vector3 rootBent = Root.localPosition;
            Vector3 rootStraight = rootBent - RoadCurve.Offset(rootBent.z);
            if (rootStraight.z > 320f || rootStraight.z < -60f) return; // too far to matter
            Vector3 local = transform.localPosition; // straight offset of this decal inside the root (no rotation)
            for (int i = 0; i < _base.Length; i++)
            {
                Vector3 q = rootStraight + local + _base[i];         // the vertex on the straight road
                q += RoadCurve.Offset(q.z);                         // ...and on the real, bent road
                _work[i] = transform.InverseTransformPoint(container.TransformPoint(q));
            }
            _mesh.vertices = _work;
            _mesh.RecalculateBounds();
            _bent = true;
        }

        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
    }
}
