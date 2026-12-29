using JeepneyRush.Logic;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Philippine weather during a run: sunny ("maaraw"), rain ("umuulan") and typhoon
    /// ("bagyo") from a deterministic <see cref="WeatherSchedule"/>. Drives rain particles
    /// (attached to the camera), darker sky / thicker fog, lightning + thunder in typhoons,
    /// a wet glossy road, the rain loop volume and the HUD label. Gameplay effects
    /// (slippery steering, floods) read <see cref="Wetness"/>.
    /// </summary>
    public sealed class WeatherManager : MonoBehaviour
    {
        private WeatherSchedule _schedule;
        private FogBanks _fogBanks;
        private bool _inFogBank;
        public float FogDensity { get; private set; }
        private static readonly Color MistFog = new Color(0.86f, 0.88f, 0.9f);
        private ParticleSystem _rain, _splash, _ashFall;
        private Camera _cam;
        private RoadManager _road;
        private Light _sun;
        private Material _sky;
        private float _baseSun, _baseShadow, _baseFogStart, _baseFogEnd, _baseExposure = 1f;
        private Color _baseFog, _baseAmbSky, _baseAmbEq, _baseAmbGround, _baseSkyTint;
        private float _lightningTimer, _flashT;
        private float _night, _dusk, _sunHeight = 1f;
        private Color _baseSunColor = Color.white;
        private Quaternion _baseSunRot = Quaternion.Euler(52f, -35f, 0f);

        public float Night => _night;

        private static readonly Color NightFog = new Color(0.07f, 0.09f, 0.16f);
        private static readonly Color DuskFog = new Color(0.98f, 0.64f, 0.45f);
        private static readonly Color NightSky = new Color(0.05f, 0.07f, 0.16f);
        private static readonly Color DuskSky = new Color(1f, 0.55f, 0.35f);
        private static readonly Color MoonLight = new Color(0.62f, 0.72f, 1f);
        private static readonly Color DuskLight = new Color(1f, 0.62f, 0.4f);

        /// <summary>Time of day for the lighting (hour 0..24, see <see cref="DayNight"/>).</summary>
        public void SetTimeOfDay(float hour)
        {
            _night = DayNight.Night(hour);
            _dusk = DayNight.Dusk(hour);
            _sunHeight = DayNight.SunHeight(hour);
        }
        private WeatherKind _shownKind = (WeatherKind)(-1);

        public float Wetness { get; private set; }
        /// <summary>Mayon ashfall density 0..1 (Bicol), set by the session: grey haze, visibility down to ~90 m.</summary>
        public float Ash;
        private static readonly Color AshFog = new Color(0.62f, 0.6f, 0.57f);
        /// <summary>Under the ash cloud: a brown-grey sky and a dim, coppery sun.</summary>
        private static readonly Color AshSky = new Color(0.45f, 0.4f, 0.36f), AshSun = new Color(1f, 0.72f, 0.5f);
        /// <summary>How much an ashfall turns the lights on (headlights, lamps, signs): like dusk.</summary>
        public const float AshLights = 0.6f;
        public WeatherKind Kind { get; private set; }
        public WeatherSchedule Schedule => _schedule;

        private static readonly Color StormFog = new Color(0.46f, 0.5f, 0.56f);
        private static readonly Color StormSky = new Color(0.32f, 0.35f, 0.4f);

        public void Init(Camera cam, RoadManager road)
        {
            _cam = cam;
            _road = road;
            if (_rain == null) BuildRain();
        }

        /// <summary>Call after EnvironmentSetup.Apply so the dry look is captured as the base.</summary>
        public void ResetRun(int seed, EnvironmentKind env)
        {
            // Back to the plain daytime look BEFORE capturing it as this run's base. Everything the
            // last run left behind must be neutral first: night, golden hour, low sun, mist and a
            // lightning flash. (Retrying after a run that ended at night used to bake the night
            // lighting into the new "daytime" base, and every retry made noon darker.)
            _night = _dusk = 0; _sunHeight = 1f;
            FogDensity = 0; _inFogBank = false;
            _flashT = 0;
            if (_schedule != null)
            {
                Apply(0, 0);
                if (_sun != null) { _sun.color = _baseSunColor; _sun.transform.rotation = _baseSunRot; }
                MaterialLibrary.SetNight(0);
                MaterialLibrary.SetHaze(0);
            }
            _schedule = new WeatherSchedule(seed, env);
            _fogBanks = new FogBanks(seed, env);
            FogDensity = 0; _inFogBank = false;
            _sun = RenderSettings.sun;
            _baseSun = _sun != null ? _sun.intensity : 1.6f;
            _baseShadow = _sun != null ? _sun.shadowStrength : 0.75f;
            if (_sun != null) { _baseSunColor = _sun.color; _baseSunRot = _sun.transform.rotation; }
            _night = _dusk = 0; _sunHeight = 1f;
            _baseFog = RenderSettings.fogColor;
            _baseFogStart = RenderSettings.fogStartDistance;
            _baseFogEnd = RenderSettings.fogEndDistance;
            _baseAmbSky = RenderSettings.ambientSkyColor;
            _baseAmbEq = RenderSettings.ambientEquatorColor;
            _baseAmbGround = RenderSettings.ambientGroundColor;
            // own copy of the skybox so the stormy tint never touches the shared asset
            if (RenderSettings.skybox != null)
            {
                if (_sky == null || RenderSettings.skybox != _sky)
                    _sky = new Material(RenderSettings.skybox) { name = "JR_Skybox_Weather" };
                RenderSettings.skybox = _sky;
                _baseSkyTint = _sky.HasProperty("_SkyTint") ? _sky.GetColor("_SkyTint") : Color.white;
                _baseExposure = _sky.HasProperty("_Exposure") ? _sky.GetFloat("_Exposure") : 1f;
            }
            Wetness = 0;
            Kind = WeatherKind.Clear;
            _shownKind = (WeatherKind)(-1);
            _lightningTimer = Random.Range(3f, 6f);
            _flashT = 0;
            if (_rain != null) _rain.Clear();
            Ash = 0f;
            if (_ashFall != null) _ashFall.Clear();
            Apply(0, 0);
        }

        /// <summary>Restores the dry look (back to the menu).</summary>
        public void Stop()
        {
            if (_schedule == null) return;
            _night = _dusk = 0; _sunHeight = 1f;
            Apply(0, 0);
            if (_sun != null) { _sun.color = _baseSunColor; _sun.transform.rotation = _baseSunRot; }
            MaterialLibrary.SetNight(0);
            MaterialLibrary.SetHaze(0);
            _schedule = null;
            if (_rain != null) { var em = _rain.emission; em.rateOverTime = 0; _rain.Clear(); }
            if (_splash != null) { var se = _splash.emission; se.rateOverTime = 0; _splash.Clear(); }
            Ash = 0f;
            if (_ashFall != null) { var ae = _ashFall.emission; ae.rateOverTime = 0; _ashFall.Clear(); }
            Services.Audio?.SetRain(0);
            _road?.SetWetness(0);
        }

        private void OnDestroy() => Stop();

        private void BuildRain()
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(_cam != null ? _cam.transform : transform, false);
            go.transform.localPosition = new Vector3(0, 7f, 18f);
            _rain = go.AddComponent<ParticleSystem>();
            _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _rain.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = 2500;
            main.startLifetime = 0.9f;
            main.startSpeed = 0f;
            // thin, varied streaks (some brighter, some barely visible) read much more like real rain
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.78f, 0.85f, 0.95f, 0.18f), new Color(0.9f, 0.94f, 1f, 0.6f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var shape = _rain.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 1f, 40f);
            var vel = _rain.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            // all three axes must use the same curve mode (here: random between two constants)
            vel.x = new ParticleSystem.MinMaxCurve(-1f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(-26f, -22f);
            vel.z = new ParticleSystem.MinMaxCurve(-6.5f, -5.5f);
            var em = _rain.emission;
            em.enabled = true;
            em.rateOverTime = 0;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.045f;
            r.lengthScale = 1.4f;
            r.sharedMaterial = MaterialLibrary.Particle();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _rain.Play();
            BuildSplashes();
            BuildAshFall();
        }

        /// <summary>Mayon ashfall: slow grey flakes drifting down around the camera (emission from <see cref="Ash"/>).</summary>
        private void BuildAshFall()
        {
            var go = new GameObject("AshFall");
            go.transform.SetParent(_cam != null ? _cam.transform : transform, false);
            go.transform.localPosition = new Vector3(0, 8f, 16f);
            _ashFall = go.AddComponent<ParticleSystem>();
            _ashFall.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ashFall.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = 1600;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.6f, 3.6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.13f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.42f, 0.4f, 0.38f, 0.7f), new Color(0.78f, 0.76f, 0.72f, 0.9f));
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var shape = _ashFall.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 2f, 34f);
            var vel = _ashFall.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            // flakes, not streaks: slow fall, a lazy sideways drift, rushing past as the jeepney drives
            vel.x = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            vel.y = new ParticleSystem.MinMaxCurve(-3.2f, -1.6f);
            vel.z = new ParticleSystem.MinMaxCurve(-5f, -3f);
            var noise = _ashFall.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.4f;
            noise.scrollSpeed = 0.3f;
            var em = _ashFall.emission;
            em.enabled = true;
            em.rateOverTime = 0;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = MaterialLibrary.Particle();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _ashFall.Play();
        }

        /// <summary>Little rings splashing up on the road and sidewalk around the jeepney while it rains.</summary>
        private void BuildSplashes()
        {
            var go = new GameObject("RainSplashes");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0, 0.06f, 14f);
            _splash = go.AddComponent<ParticleSystem>();
            _splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _splash.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = 900;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startColor = new Color(0.85f, 0.9f, 1f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = _splash.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(20f, 0.01f, 44f);
            var size = _splash.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.2f, 1, 1f)); // ring grows
            var col = _splash.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                         new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0f, 1) });
            col.color = grad;
            var em = _splash.emission;
            em.enabled = true;
            em.rateOverTime = 0;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; // lying flat on the road
            r.sharedMaterial = MaterialLibrary.Particle();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _splash.Play();
        }

        public void Tick(float distance, float dt)
        {
            if (_schedule == null) return;
            Wetness = _schedule.WetnessAt(distance);
            Kind = _schedule.KindAt(distance);
            FogDensity = _fogBanks != null ? _fogBanks.DensityAt(distance) : 0f;
            if (!_inFogBank && FogDensity > 0.2f) { _inFogBank = true; Services.UI?.Float("MAKAPAL ANG HAMOG! DAHAN-DAHAN", UIManager.FloatKind.Info); }
            else if (_inFogBank && FogDensity < 0.05f) _inFogBank = false;
            // lightning in typhoons (and the odd strike in heavy rain)
            if (Wetness > 0.7f)
            {
                _lightningTimer -= dt;
                if (_lightningTimer <= 0)
                {
                    _lightningTimer = Random.Range(4f, 10f) / Mathf.Max(0.5f, Wetness);
                    _flashT = 0.35f;
                    Services.UI?.LightningFlash();
                    Services.Audio?.Thunder(Random.Range(0.25f, 1.2f));
                    Haptics.Pulse(20);
                }
            }
            if (_flashT > 0) _flashT -= dt;
            Apply(Wetness, _flashT > 0 ? Mathf.Clamp01(_flashT / 0.35f) : 0);

            if (Kind != _shownKind && (Wetness > 0.3f || Kind == WeatherKind.Clear))
            {
                bool first = _shownKind == (WeatherKind)(-1);
                _shownKind = Kind;
                var ui = Services.UI;
                if (ui != null)
                {
                    switch (Kind)
                    {
                        case WeatherKind.Rain:
                            ui.SetWeather("UMUULAN · MADULAS", new Color(0.6f, 0.82f, 1f));
                            ui.Float("UMUULAN! MADULAS ANG DAAN", UIManager.FloatKind.Info);
                            break;
                        case WeatherKind.Typhoon:
                            ui.SetWeather("BAGYO! · BAHA", new Color(1f, 0.55f, 0.45f));
                            ui.Float("SIGNAL NO. 2! MAG-INGAT!", UIManager.FloatKind.Bad);
                            break;
                        default:
                            ui.SetWeather("MAARAW", new Color(1f, 0.85f, 0.35f));
                            if (!first) ui.Float("TUMILA NA ANG ULAN!", UIManager.FloatKind.Good);
                            break;
                    }
                }
            }
        }

        private void Apply(float wet, float flash)
        {
            if (_rain != null)
            {
                var em = _rain.emission;
                em.rateOverTime = wet < 0.05f ? 0f : 300f + 2000f * wet;
                if (_splash != null) { var se = _splash.emission; se.rateOverTime = wet < 0.05f ? 0f : 120f + 700f * wet; }
                var vel = _rain.velocityOverLifetime;
                float wind = Mathf.Clamp01((wet - 0.6f) / 0.4f);
                vel.x = new ParticleSystem.MinMaxCurve(-9f * wind - 1f, -4f * wind);
            }
            float ash = Mathf.Clamp01(Ash);
            if (_ashFall != null) { var ae = _ashFall.emission; ae.rateOverTime = ash < 0.03f ? 0f : 90f + 460f * ash; }
            float k = wet; // 0 dry .. 1 typhoon
            float n = _night, du = _dusk * (1f - k * 0.8f); // no golden hour under storm clouds
            var fog = Color.Lerp(_baseFog, StormFog, Mathf.Clamp01(k * 1.1f));
            fog = Color.Lerp(fog, DuskFog, du * 0.5f);
            float mist = FogDensity;
            fog = Color.Lerp(fog, MistFog, mist * (1f - k * 0.5f));
            fog = Color.Lerp(fog, AshFog, Mathf.Clamp01(Ash) * 0.85f);
            RenderSettings.fogColor = Color.Lerp(fog, NightFog, n * (1f - mist * 0.35f)); // mist glows a little in the headlights
            float start = Mathf.Lerp(Mathf.Lerp(_baseFogStart, 35f, k), 30f, n * 0.6f);
            float end = Mathf.Lerp(Mathf.Lerp(_baseFogEnd, 150f, k), 150f, n);
            RenderSettings.fogStartDistance = Mathf.Lerp(start, 8f, mist);
            RenderSettings.fogEndDistance = Mathf.Min(Mathf.Min(end, FogBanks.FogEnd(end, mist)), AshfallBanks.FogEnd(end, Ash));
            if (Ash > 0.01f) RenderSettings.fogStartDistance = Mathf.Min(RenderSettings.fogStartDistance, Mathf.Lerp(start, 12f, Ash));
            float dark = Mathf.Lerp(1f, 0.55f, k) * Mathf.Lerp(1f, 0.3f, n) * Mathf.Lerp(1f, 0.62f, ash); // the ash cloud shades the road
            var nightTint = Color.Lerp(Color.white, new Color(0.62f, 0.72f, 1f), n);
            RenderSettings.ambientSkyColor = Color.Lerp(_baseAmbSky * dark * nightTint, Color.white, flash);
            RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(_baseAmbEq, DuskLight, du * 0.35f) * dark * nightTint, Color.white, flash);
            RenderSettings.ambientGroundColor = _baseAmbGround * dark;
            if (_sun != null)
            {
                // sun sinks for long evening shadows, then becomes soft blue moonlight
                _sun.intensity = Mathf.Lerp(_baseSun, _baseSun * 0.35f, k) * Mathf.Lerp(1f, 0.16f, n) * Mathf.Lerp(1f, 0.45f, ash) + flash * 2.5f;
                _sun.shadowStrength = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(_baseShadow, 0.2f, k), 0.25f, n), 0.2f, ash);
                _sun.color = Color.Lerp(Color.Lerp(Color.Lerp(_baseSunColor, DuskLight, du), AshSun, ash * 0.6f), MoonLight, n);
                var e = _baseSunRot.eulerAngles;
                var day = Quaternion.Euler(Mathf.Lerp(14f, e.x, Mathf.Clamp01(_sunHeight * 1.6f)), e.y, 0);
                _sun.transform.rotation = Quaternion.Slerp(day, Quaternion.Euler(48f, e.y + 140f, 0), n);
            }
            if (_sky != null)
            {
                var tint = Color.Lerp(Color.Lerp(Color.Lerp(_baseSkyTint, StormSky, k), DuskSky, du * 0.8f), AshSky, ash * 0.9f);
                if (_sky.HasProperty("_SkyTint")) _sky.SetColor("_SkyTint", Color.Lerp(tint, NightSky, n));
                if (_sky.HasProperty("_Exposure")) _sky.SetFloat("_Exposure", Mathf.Lerp(_baseExposure, _baseExposure * 0.45f, k) * Mathf.Lerp(1f, 0.14f, n) * Mathf.Lerp(1f, 0.55f, ash) + flash * 1.5f);
            }
            MaterialLibrary.SetNight(Mathf.Max(n, ash * AshLights)); // ashfall: headlights and lamps come on
            MaterialLibrary.TickBridgeShow(Time.time); // San Juanico's arch lights change colour at night
            MaterialLibrary.SetHaze(wet); // light hangs in the rainy air around headlights and lamps
            if (_cam != null && _cam.clearFlags == CameraClearFlags.SolidColor)
                _cam.backgroundColor = RenderSettings.fogColor;
            _road?.SetWetness(Mathf.Clamp01(wet * 1.4f), ash);
            Services.Audio?.SetRain(wet < 0.05f ? 0 : 0.35f + 0.65f * wet);
        }
    }
}
