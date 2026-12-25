using JeepneyRush.Logic.Geometry;
using UnityEngine;
using UnityEngine.Rendering;

namespace JeepneyRush
{
    /// <summary>
    /// Mayon Volcano on the Bicol horizon: ahead and to the left of the road, it moves with the
    /// camera so it never gets closer (like a real mountain kilometres away). It stands beyond
    /// the fog range, so it uses the backdrop shader (JeepneyRush/Backdrop): its own light haze,
    /// thicker at the foot, instead of distance fog that would wash it out completely. The haze
    /// follows the weather (rain mist, ashfall) and the light follows the time of day. During an
    /// ashfall a dark plume rises from the crater.
    /// </summary>
    public sealed class MayonBackdrop : MonoBehaviour
    {
        /// <summary>Offset from the camera (left of the road, well ahead), and the cone's size.</summary>
        public static readonly Vector3 Offset = new Vector3(-85f, 0f, 220f);
        public const float Height = 75f, Radius = 65f;
        /// <summary>Far clip while Mayon is up (the default 260 m would cut the back of the cone).</summary>
        public const float FarClip = 330f;

        private Transform _camera, _plume;
        private Camera _cam;
        private float _defaultFar = -1f;
        private GameObject _body;
        private Material _mat;
        private float _ash;

        public void Init(Transform camera, bool on)
        {
            _camera = camera;
            _cam = camera != null ? camera.GetComponent<Camera>() : null;
            if (_body == null)
            {
                _body = ModelLibrary.Instantiate(ModelLibrary.Get("mayon_v2", () => RouteProps.Mayon(Height, Radius)), "Cone", transform, castShadows: false);
                var plume = ModelLibrary.Instantiate(ModelLibrary.Get("mayon_ash_v2", () => RouteProps.AshPlume(Height)), "AshPlume", transform, castShadows: false);
                _plume = plume.transform;
                _mat = CreateMaterial();
                foreach (var r in new[] { _body.GetComponent<MeshRenderer>(), plume.GetComponent<MeshRenderer>() })
                {
                    r.receiveShadows = false;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    if (_mat == null) continue;
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = _mat;
                    r.sharedMaterials = mats;
                }
            }
            gameObject.SetActive(on);
            if (_cam != null)
            {
                if (on)
                {
                    if (_defaultFar < 0f) _defaultFar = _cam.farClipPlane;
                    _cam.farClipPlane = Mathf.Max(_defaultFar, FarClip);
                }
                else if (_defaultFar > 0f) _cam.farClipPlane = _defaultFar;
            }
            _ash = 0f;
            _plume.gameObject.SetActive(false);
            UpdateLook();
            Follow();
        }

        private static Material CreateMaterial()
        {
            var sh = Shader.Find("JeepneyRush/Backdrop");
            if (sh == null || !sh.isSupported)
            {
                Debug.LogWarning("[Mayon] Backdrop shader missing or unsupported: Mayon falls back to the fogged lit material.");
                return null;
            }
            var m = new Material(sh) { name = "JR_Backdrop" };
            m.SetTexture("_BaseMap", MaterialLibrary.PaletteTexture);
            m.SetFloat("_Height", Height);
            return m;
        }

        /// <param name="ash">ashfall density 0..1 at the jeepney</param>
        public void Tick(float ash)
        {
            if (!gameObject.activeSelf) return;
            _ash = Mathf.MoveTowards(_ash, ash > 0.02f ? 1f : 0f, Time.deltaTime * 0.5f);
            bool show = _ash > 0.01f;
            if (_plume.gameObject.activeSelf != show) _plume.gameObject.SetActive(show);
            if (show) _plume.localScale = new Vector3(1f, Mathf.Lerp(0.3f, 1f, _ash), 1f);
            UpdateLook();
            Follow();
        }

        /// <summary>Haze colour and thickness from the current fog (rain mist, ash), light from the sun and the night.</summary>
        private void UpdateLook()
        {
            if (_mat == null) return;
            float mist = Mathf.Clamp01((200f - RenderSettings.fogEndDistance) / 120f); // fog pulled in by rain / mist / ash
            float thick = Mathf.Max(mist, _ash);
            _mat.SetColor("_HazeColor", RenderSettings.fogColor);
            _mat.SetFloat("_HazeBottom", Mathf.Lerp(0.6f, 0.95f, thick));
            _mat.SetFloat("_HazeTop", Mathf.Lerp(0.22f, 0.85f, thick));
            float night = MaterialLibrary.Night;
            _mat.SetColor("_Tint", Color.Lerp(Color.white, new Color(0.3f, 0.33f, 0.45f), night));
            var sun = RenderSettings.sun;
            _mat.SetVector("_LightDir", sun != null ? -sun.transform.forward : new Vector3(0.4f, 0.8f, -0.45f));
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
