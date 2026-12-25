using System.Collections.Generic;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>One roadside PABILI stall (hopia, empanada, pili…) with its stop box.</summary>
    public sealed class PabiliView : MonoBehaviour
    {
        public PabiliStop Stop;
        public Transform Marker;
        public bool Asked;
        public float Dwell;
    }

    /// <summary>
    /// Spawns and scrolls PABILI stalls on the newer routes. Whether the jeepney stopped at one
    /// (and what that pays) is decided by the session.
    /// </summary>
    public sealed class PabiliManager : MonoBehaviour
    {
        private BalanceConfig _cfg;
        private readonly List<PabiliView> _stalls = new List<PabiliView>();
        private float _time;
        public IReadOnlyList<PabiliView> Stalls => _stalls;

        public void Init(BalanceConfig cfg) => _cfg = cfg;

        private string Pool(string item)
        {
            float laneX = _cfg.LaneX(_cfg.laneCount - 1);
            string key = "pabili_" + item + "@" + laneX.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            if (!Services.Pools.Has(key))
            {
                var cfg = _cfg;
                Services.Pools.Register(key, () =>
                {
                    var go = ModelLibrary.Instantiate(ModelLibrary.Get("pabili_stall_" + item, () => RouteProps.PabiliStall(item)), "Pabili");
                    var v = go.AddComponent<PabiliView>();
                    var zone = ModelLibrary.Instantiate(ModelLibrary.PabiliZone(cfg.laneSpacing - 0.4f, PabiliRules.ZoneLength), "Box", go.transform, castShadows: false);
                    zone.transform.localPosition = new Vector3(laneX, 0.012f, 0);
                    zone.AddComponent<RoadDecal>().Root = go.transform;
                    var marker = ModelLibrary.Instantiate(ModelLibrary.Get("pabili_marker_v2", RouteProps.PabiliMarker), "Marker", go.transform, castShadows: false);
                    marker.transform.localPosition = new Vector3(laneX, 6.2f, 0);
                    v.Marker = marker.transform;
                    return go;
                }, 1);
            }
            return key;
        }

        public void Spawn(PabiliStop stop, float unityZ)
        {
            if (_cfg == null) return;
            var go = Services.Pools.Get(Pool(RouteProps.StallKey(stop.Item)), transform);
            var v = go.GetComponent<PabiliView>();
            v.Stop = stop;
            v.Asked = false;
            v.Dwell = 0f;
            v.transform.localPosition = new Vector3(0, 0, unityZ);
            v.transform.localRotation = Quaternion.identity;
            v.Marker.gameObject.SetActive(true);
            _stalls.Add(v);
        }

        public void Clear()
        {
            foreach (var s in _stalls) Services.Pools.Release(s.gameObject);
            _stalls.Clear();
        }

        /// <summary>The nearest stall not yet served or passed.</summary>
        public PabiliView Next()
        {
            PabiliView best = null;
            foreach (var s in _stalls)
                if (!s.Stop.Served && !s.Stop.Missed && (best == null || s.transform.localPosition.z < best.transform.localPosition.z)) best = s;
            return best;
        }

        public void Tick(float dt, float speed)
        {
            _time += dt;
            for (int i = _stalls.Count - 1; i >= 0; i--)
            {
                var s = _stalls[i];
                var p = s.transform.localPosition;
                p.z -= speed * dt;
                s.transform.localPosition = p;
                if (!s.Stop.Served && !s.Stop.Missed && StopRules.OutOfReach(p.z, _cfg)) s.Stop.Missed = true;
                bool show = !s.Stop.Served && !s.Stop.Missed;
                if (s.Marker.gameObject.activeSelf != show) s.Marker.gameObject.SetActive(show);
                if (show)
                {
                    var m = s.Marker.localPosition;
                    s.Marker.localPosition = new Vector3(m.x, 6.2f + Mathf.Sin(_time * 2.6f) * 0.3f, m.z);
                    s.Marker.localRotation = Quaternion.Euler(0, Mathf.Sin(_time * 0.9f) * 18f, 0);
                }
                if (p.z < -60f)
                {
                    Services.Pools.Release(s.gameObject);
                    _stalls.RemoveAt(i);
                }
            }
        }
    }
}
