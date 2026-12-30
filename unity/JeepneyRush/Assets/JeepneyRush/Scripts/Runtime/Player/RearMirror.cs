using System;
using JeepneyRush.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JeepneyRush
{
    /// <summary>
    /// Driver's view: a live rear-view mirror. A small camera at the mirror looks back down the cabin
    /// (riders on the benches) and out of the rear doorway at the road and traffic behind; its picture
    /// is shown flipped on the mirror glass. On Low graphics the painted mirror picture stays.
    /// </summary>
    public sealed class RearMirror : MonoBehaviour
    {
        public const string MirrorKey = "utex:mirror_view_0";

        private Camera _cam;
        private RenderTexture _rt;
        private int _level = -1, _frame;
        private float _fogStart, _fogEnd;
        private Color _fogColor;
        private bool _hooked;

        /// <summary>True while the live picture is on the mirror (false: the painted one is).</summary>
        public bool Live => _cam != null && _rt != null;

        /// <summary>Puts the camera at the mirror (body-local position of the mirror glass).</summary>
        public void Place(Vector3 mirrorLocal)
        {
            transform.localPosition = mirrorLocal + new Vector3(0f, 0f, -0.03f); // just behind the glass
            transform.localRotation = Quaternion.Euler(MirrorView.PitchDeg, 180f, 0f);
        }

        private void OnEnable()
        {
            if (!_hooked) { RenderPipelineManager.beginCameraRendering += Begin; RenderPipelineManager.endCameraRendering += End; _hooked = true; }
            _level = -1; // re-check the graphics level now
        }

        private void OnDisable()
        {
            if (_hooked) { RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.endCameraRendering -= End; _hooked = false; }
            Release();
        }

        private void OnDestroy() => Release();

        private void LateUpdate()
        {
            int level = GraphicsQuality.Level;
            if (level != _level) Rebuild(level);
            if (_cam == null) return;
            // Medium: a new picture every other frame
            _frame++;
            _cam.enabled = _frame % MirrorView.Every(_level) == 0;
            _cam.backgroundColor = RenderSettings.fogColor;
        }

        private void Rebuild(int level)
        {
            _level = level;
            Release();
            if (!MirrorView.Live(level)) return; // the painted picture (PlayerController.SetMirrorRiders) stays
            try
            {
                _rt = new RenderTexture(MirrorView.Width(level), MirrorView.Height(level), 16, RenderTextureFormat.Default)
                {
                    name = "JR_RearMirror", antiAliasing = 1, useMipMap = false, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                };
                _rt.Create();
                _cam = gameObject.GetComponent<Camera>() ?? gameObject.AddComponent<Camera>();
                _cam.enabled = true;
                _cam.targetTexture = _rt;
                _cam.fieldOfView = MirrorView.VerticalFov;
                _cam.aspect = MirrorView.Aspect;
                _cam.nearClipPlane = MirrorView.NearClip;
                _cam.farClipPlane = MirrorView.FarClip;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = RenderSettings.fogColor;
                _cam.cullingMask = ~((1 << MirrorView.CockpitLayer) | (1 << 5)); // not the cockpit (nor the mirror itself), not UI
                _cam.depth = -10f; // before the main camera
                _cam.allowMSAA = false;
                _cam.allowHDR = false;
                _cam.useOcclusionCulling = false;
                ConfigureUrp(_cam);
                // the main camera never draws what only the mirror should see (the body around the driver)
                foreach (var c in Camera.allCameras) if (c != _cam) c.cullingMask &= ~(1 << MirrorView.MirrorOnlyLayer);
                if (Camera.main != null) Camera.main.cullingMask &= ~(1 << MirrorView.MirrorOnlyLayer);
                MaterialLibrary.SetTexture(MirrorKey, _rt, true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Mirror] live mirror unavailable, keeping the painted one: " + e.Message);
                Release();
            }
        }

        /// <summary>The mirror needs no shadows, post-processing or depth copies (reflection: no URP reference here).</summary>
        private static void ConfigureUrp(Camera cam)
        {
            var type = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (type == null) return;
            var data = cam.GetComponent(type) ?? cam.gameObject.AddComponent(type);
            foreach (var (name, value) in new (string, bool)[] { ("renderShadows", false), ("renderPostProcessing", false), ("requiresDepthTexture", false), ("requiresColorTexture", false), ("dithering", false), ("stopNaN", false) })
            {
                var p = type.GetProperty(name);
                if (p != null && p.CanWrite) try { p.SetValue(data, value); } catch { /* not in this URP version */ }
            }
        }

        // The road is kept only ~30 m behind the jeepney: the mirror gets its own close haze so the end never shows
        private void Begin(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam != _cam || _cam == null) return;
            _fogStart = RenderSettings.fogStartDistance;
            _fogEnd = RenderSettings.fogEndDistance;
            _fogColor = RenderSettings.fogColor;
            RenderSettings.fogStartDistance = Mathf.Min(_fogStart, MirrorView.FogStart);
            RenderSettings.fogEndDistance = Mathf.Min(_fogEnd, MirrorView.FogEnd);
        }

        private void End(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam != _cam || _cam == null) return;
            RenderSettings.fogStartDistance = _fogStart;
            RenderSettings.fogEndDistance = _fogEnd;
            RenderSettings.fogColor = _fogColor;
        }

        private void Release()
        {
            if (_cam != null) { _cam.targetTexture = null; _cam.enabled = false; }
            if (_rt != null) { _rt.Release(); Destroy(_rt); _rt = null; }
            _cam = null;
        }
    }
}
