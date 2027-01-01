using JeepneyRush.Logic.Geometry;
using UnityEngine;
using UnityEngine.Rendering;

namespace JeepneyRush
{
    /// <summary>
    /// Mayon Volcano on the Bicol horizon: ahead and a little left of the road (in view in portrait
    /// and landscape, the way Mount Apo stands over Davao), it moves with the
    /// camera so it never gets closer (like a real mountain kilometres away). It stands beyond
    /// the fog range, so it uses the backdrop shader (JeepneyRush/Backdrop): its own light haze,
    /// thicker at the foot, instead of distance fog that would wash it out completely. The haze
    /// follows the weather (rain mist, ashfall) and the light follows the time of day. During an
    /// ashfall a dark plume rises from the crater, lava glows down the face towards the road and
    /// volcanic lightning flickers in the plume (with thunder). The plume, lava and bolts use their
    /// own thin-haze materials so they read through the ash.
    /// </summary>
    /// <remarks>
    /// With <see cref="Apo"/> set before the first <see cref="Init"/>, it is Mount Apo on Davao City's horizon
    /// instead: the country's highest peak, a broad green massif with its summit in cloud, ahead and to the
    /// right of the road above the city. No plume, lava or lightning.
    /// </remarks>
    public sealed class MayonBackdrop : MonoBehaviour
    {
        /// <summary>Mount Apo (Davao City) instead of Mayon. Set before the first Init.</summary>
        public bool Apo;
        public static readonly Vector3 ApoOffset = new Vector3(30f, 0f, 248f);
        /// <summary>Mount Apo's size: its back stays inside the same far clip as Mayon's (no longer depth range: no flicker).</summary>
        public const float ApoHeight = 92f, ApoRadius = 70f;
        private Vector3 Off => Apo ? ApoOffset : Offset;
        private float H => Apo ? ApoHeight : Height;
        /// <summary>
        /// Offset from the camera (a little left of the road, well ahead: about 9° off centre, inside the
        /// portrait view like Mount Apo's 7°), and the cone's size. The back of the cone stays inside
        /// <see cref="FarClip"/>.
        /// </summary>
        public static readonly Vector3 Offset = new Vector3(-38f, 0f, 235f);
        public const float Height = 84f, Radius = 66f;
        /// <summary>Far clip while Mayon is up (the default 260 m would cut the back of the cone).</summary>
        public const float FarClip = 330f;

        private Transform _camera, _plume;
        private Camera _cam;
        private float _defaultFar = -1f;
        private bool _ownsFar;
        private GameObject _body, _lava;
        private readonly GameObject[] _bolts = new GameObject[2];
        private Material _mat, _plumeMat, _glowMat, _boltMat;
        private float _ash, _boltT, _boltOnT, _nextBolt, _eruptT;

        public void Init(Transform camera, bool on)
        {
            _camera = camera;
            _cam = camera != null ? camera.GetComponent<Camera>() : null;
            if (_body == null && Apo)
            {
                _body = ModelLibrary.Instantiate(ModelLibrary.Get("apo_v1", () => RouteProps.MountApo(ApoHeight, ApoRadius)), "Apo", transform, castShadows: false);
                _mat = CreateMaterial("JR_Backdrop");
                _glowMat = CreateMaterial("JR_BackdropGlow");
                Assign(_body, _mat, _glowMat);
            }
            if (_body == null)
            {
                _body = ModelLibrary.Instantiate(ModelLibrary.Get("mayon_v3", () => RouteProps.Mayon(Height, Radius)), "Cone", transform, castShadows: false);
                var plume = ModelLibrary.Instantiate(ModelLibrary.Get("mayon_ash_v3", () => RouteProps.AshPlume(Height)), "AshPlume", transform, castShadows: false);
                _plume = plume.transform;
                _lava = ModelLibrary.Instantiate(ModelLibrary.Get("mayon_lava_v3", () => RouteProps.MayonLava(Height, Radius)), "Lava", transform, castShadows: false);
                for (int i = 0; i < _bolts.Length; i++)
                {
                    int v = i;
                    _bolts[i] = ModelLibrary.Instantiate(ModelLibrary.Get("mayon_bolt_v3_" + v, () => RouteProps.MayonBolt(v, Height)), "Bolt", _plume, castShadows: false);
                }
                _mat = CreateMaterial("JR_Backdrop");
                _plumeMat = CreateMaterial("JR_BackdropPlume");
                _glowMat = CreateMaterial("JR_BackdropGlow");
                _boltMat = CreateMaterial("JR_BackdropBolt");
                if (_boltMat != null)
                {
                    _boltMat.SetFloat("_HazeBottom", 0.05f);
                    _boltMat.SetFloat("_HazeTop", 0.05f);
                    _boltMat.SetVector("_LightDir", new Vector3(0.16f, 0f, -0.99f)); // faces the road: fully lit
                    _boltMat.SetColor("_Tint", new Color(0.92f, 0.95f, 1f));
                }
                Assign(_body, _mat, _glowMat);
                Assign(plume, _plumeMat, _glowMat);
                Assign(_lava, _glowMat, _glowMat);
                foreach (var b in _bolts) Assign(b, _boltMat, _boltMat);
            }
            gameObject.SetActive(on);
            if (_cam != null)
            {
                if (on)
                {
                    if (_defaultFar < 0f) _defaultFar = _cam.farClipPlane;
                    _cam.farClipPlane = Mathf.Max(_defaultFar, FarClip);
                    _ownsFar = true;
                }
                else if (_defaultFar > 0f && _ownsFar) { _cam.farClipPlane = _defaultFar; _ownsFar = false; } // only hand back what this one changed
            }
            _ash = _boltT = _boltOnT = _eruptT = 0f;
            _nextBolt = 2f;
            if (_plume != null) _plume.gameObject.SetActive(false);
            if (_lava != null) _lava.SetActive(false);
            foreach (var b in _bolts) if (b != null) b.SetActive(false);
            UpdateLook();
            Follow();
        }

        /// <summary>Backdrop materials on every submesh; the self-lit ("glow") ones get the glow material.</summary>
        private static void Assign(GameObject go, Material body, Material glow)
        {
            var r = go.GetComponent<MeshRenderer>();
            r.receiveShadows = false;
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (body == null) return;
            var src = r.sharedMaterials;
            var glowSrc = MaterialLibrary.ForKey("glow");
            var mats = new Material[src.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = src[i] == glowSrc && glow != null ? glow : body;
            r.sharedMaterials = mats;
        }

        /// <summary>
        /// The eruption at the start of an ash bank: a double flash of lightning, thunder, the
        /// plume swells for a few seconds.
        /// </summary>
        public void Erupt()
        {
            if (!gameObject.activeSelf || Apo) return;
            _eruptT = 3f;
            _nextBolt = 0f;
            Services.Audio.Thunder(0.4f);
        }

        private Material CreateMaterial(string name)
        {
            var sh = Shader.Find("JeepneyRush/Backdrop");
            if (sh == null || !sh.isSupported)
            {
                Debug.LogWarning("[Mayon] Backdrop shader missing or unsupported: Mayon falls back to the fogged lit material.");
                return null;
            }
            var m = new Material(sh) { name = name };
            m.SetTexture("_BaseMap", MaterialLibrary.PaletteTexture);
            m.SetFloat("_Height", H);
            return m;
        }

        /// <param name="ash">ashfall density 0..1 at the jeepney</param>
        public void Tick(float ash)
        {
            if (!gameObject.activeSelf) return;
            if (Apo) { UpdateLook(); Follow(); return; }
            _ash = Mathf.MoveTowards(_ash, ash > 0.02f ? 1f : 0f, Time.deltaTime * 0.5f);
            bool show = _ash > 0.01f;
            if (_plume.gameObject.activeSelf != show) _plume.gameObject.SetActive(show);
            if (_lava.activeSelf != show) _lava.SetActive(show);
            if (_eruptT > 0f) _eruptT -= Time.deltaTime;
            float swell = 1f + 0.18f * Mathf.Clamp01(_eruptT / 3f) * Mathf.Sin(Mathf.Clamp01(_eruptT / 3f) * Mathf.PI);
            if (show) _plume.localScale = new Vector3(swell, Mathf.Lerp(0.3f, 1f, _ash) * swell, swell);
            TickBolts(show && ash > 0.05f);
            UpdateLook();
            Follow();
        }

        /// <summary>Volcanic lightning: a bolt every few seconds (doubled after an eruption), thunder some of the time.</summary>
        private void TickBolts(bool on)
        {
            float dt = Time.deltaTime;
            if (_boltOnT > 0f && (_boltOnT -= dt) <= 0f) foreach (var b in _bolts) b.SetActive(false);
            if (!on) return;
            _boltT += dt;
            if (_boltT < _nextBolt) return;
            _boltT = 0f;
            _nextBolt = _eruptT > 0f ? Random.Range(0.25f, 0.7f) : Random.Range(2.5f, 6f);
            int i = Random.Range(0, _bolts.Length);
            _bolts[i].SetActive(true);
            _boltOnT = Random.Range(0.08f, 0.16f);
            if (_eruptT <= 0f && Random.value < 0.35f) Services.Audio.Thunder(Random.Range(0.6f, 1.4f)); // far away: the rumble comes later
        }

        /// <summary>Haze colour and thickness from the current fog (rain mist, ash), light from the sun and the night.</summary>
        private void UpdateLook()
        {
            if (_mat == null) return;
            float mist = Mathf.Clamp01((200f - RenderSettings.fogEndDistance) / 120f); // fog pulled in by rain / mist / ash
            // in ash the cone darkens and hazes over but keeps its silhouette, so the eruption reads
            float thick = Mathf.Max(mist, _ash * 0.6f);
            float night = MaterialLibrary.Night;
            var sun = RenderSettings.sun;
            var light = sun != null ? -sun.transform.forward : new Vector3(0.4f, 0.8f, -0.45f);
            var tint = Color.Lerp(Color.white, new Color(0.3f, 0.33f, 0.45f), night);
            _mat.SetColor("_HazeColor", RenderSettings.fogColor);
            _mat.SetFloat("_HazeBottom", Mathf.Lerp(0.6f, 0.95f, thick));
            _mat.SetFloat("_HazeTop", Mathf.Lerp(0.22f, 0.85f, thick));
            _mat.SetColor("_Tint", tint);
            _mat.SetVector("_LightDir", light);
            if (_plumeMat != null)
            {
                // the plume is the darkest thing in the sky: a thin haze only
                _plumeMat.SetColor("_HazeColor", RenderSettings.fogColor);
                _plumeMat.SetFloat("_HazeBottom", Mathf.Lerp(0.15f, 0.4f, mist));
                _plumeMat.SetFloat("_HazeTop", Mathf.Lerp(0.15f, 0.4f, mist));
                _plumeMat.SetColor("_Tint", Color.Lerp(Color.white, new Color(0.55f, 0.52f, 0.55f), night));
                _plumeMat.SetVector("_LightDir", light);
            }
            if (_glowMat != null)
            {
                // lava and the crater glow: self-lit, brighter at night, a slow pulse
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 2.3f) + (_eruptT > 0f ? 0.2f : 0f);
                _glowMat.SetColor("_HazeColor", RenderSettings.fogColor);
                _glowMat.SetFloat("_HazeBottom", Mathf.Lerp(0.1f, 0.35f, mist));
                _glowMat.SetFloat("_HazeTop", Mathf.Lerp(0.1f, 0.35f, mist));
                _glowMat.SetColor("_Tint", new Color(1f, 0.9f, 0.8f) * Mathf.Min(1f, pulse));
                _glowMat.SetVector("_LightDir", new Vector3(0.16f, 0.3f, -0.99f));
            }
            if (_boltMat != null) _boltMat.SetColor("_HazeColor", RenderSettings.fogColor);
        }

        private void LateUpdate() => Follow();

        private void Follow()
        {
            if (_camera == null) return;
            var p = _camera.position;
            var o = Off;
            transform.position = new Vector3(p.x + o.x, o.y, p.z + o.z);
        }
    }
}
