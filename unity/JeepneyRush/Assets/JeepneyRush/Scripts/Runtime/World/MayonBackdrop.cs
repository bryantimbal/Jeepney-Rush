using JeepneyRush.Logic.Geometry;
using UnityEngine;
using UnityEngine.Rendering;

namespace JeepneyRush
{
    /// <summary>
    /// Mayon Volcano on the Bicol horizon: ahead and to the left, it moves with the camera so it
    /// never gets closer (like a real mountain 12 km away). It stands inside the fog range, so it
    /// picks up a light blue haze, and off the road so it never hides traffic. During an ashfall a
    /// dark plume rises from the crater.
    /// </summary>
    public sealed class MayonBackdrop : MonoBehaviour
    {
        /// <summary>Offset from the camera (left of the road, well ahead), and the cone's size.</summary>
        public static readonly Vector3 Offset = new Vector3(-70f, 0f, 135f);
        public const float Height = 30f, Radius = 40f;

        private Transform _camera, _plume;
        private GameObject _body;
        private float _ash;

        public void Init(Transform camera, bool on)
        {
            _camera = camera;
            if (_body == null)
            {
                _body = ModelLibrary.Instantiate(ModelLibrary.Get("mayon", () => RouteProps.Mayon(Height, Radius)), "Cone", transform, castShadows: false);
                var r = _body.GetComponent<MeshRenderer>();
                r.receiveShadows = false;
                r.shadowCastingMode = ShadowCastingMode.Off;
                var plume = ModelLibrary.Instantiate(ModelLibrary.Get("mayon_ash", () => RouteProps.AshPlume(Height)), "AshPlume", transform, castShadows: false);
                plume.GetComponent<MeshRenderer>().receiveShadows = false;
                _plume = plume.transform;
            }
            gameObject.SetActive(on);
            _ash = 0f;
            _plume.gameObject.SetActive(false);
            Follow();
        }

        /// <param name="ash">ashfall density 0..1 at the jeepney</param>
        public void Tick(float ash)
        {
            if (!gameObject.activeSelf) return;
            _ash = Mathf.MoveTowards(_ash, ash > 0.02f ? 1f : 0f, Time.deltaTime * 0.5f);
            bool show = _ash > 0.01f;
            if (_plume.gameObject.activeSelf != show) _plume.gameObject.SetActive(show);
            if (show) _plume.localScale = new Vector3(1f, Mathf.Lerp(0.3f, 1f, _ash), 1f);
            Follow();
        }

        private void LateUpdate() => Follow();

        private void Follow()
        {
            if (_camera == null) return;
            var p = _camera.position;
            transform.position = new Vector3(p.x + Offset.x, Offset.y, p.z + Offset.z);
        }
    }
}
