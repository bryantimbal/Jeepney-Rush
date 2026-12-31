using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// The player's jeepney: lane movement, brake ("special maneuver" on swipe down),
    /// speed modifiers and all the juicy body motion (lean, pitch on slopes and humps,
    /// diesel shake, wet-road fishtail, spinning wheels, damage blink).
    /// Physics: kinematic Rigidbody + box collider.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class PlayerController : MonoBehaviour
    {
        private BalanceConfig _cfg;
        public LaneController Lanes { get; private set; }
        public CollisionHandler Collisions { get; private set; }
        public Transform Body { get; private set; }
        private Transform[] _wheels = new Transform[0];
        private GameObject _bodyModel;
        private float _lean, _pitch, _wheelSpin, _time, _brakeT, _brakeCooldown, _crashSlow = 1f;
        private float _bumpY, _bumpV, _floodSlowT, _slip;
        // turn signals: [0,1] = left front/rear, [2,3] = right front/rear
        private readonly GameObject[] _blinkers = new GameObject[4];
        private readonly GameObject[] _brakeLights = new GameObject[2];
        private bool _brakeLit;
        private int _signalDir;
        private float _signalT, _signalHold;
        private bool _signalOn;
        /// <summary>Plays the relay "tik" (only the gameplay jeepney, not menu previews).</summary>
        public bool SignalSound = true;
        /// <summary>Road slope under the jeepney (radians, + = uphill), set by the session.</summary>
        public float SlopePitch;
        private string _livery;   // livery id + talyer look (rebuild key)
        private string _liveryId;
        private bool _soundSystem;
        private readonly System.Collections.Generic.List<GameObject> _disco = new System.Collections.Generic.List<GameObject>();
        private int _discoBeat = int.MinValue;
        // headlights: a soft beam on the road (all phones) + a real spot light on medium/high quality
        private GameObject _beam;
        // driver's-seat view: cockpit extras, steering wheel, dash speedometer, rosary
        private GameObject _cockpit;
        private Transform _wheelT, _needleT, _rosaryT;
        private readonly System.Collections.Generic.List<(Renderer r, Material[] mats)> _glassSwap = new System.Collections.Generic.List<(Renderer, Material[])>();
        private float _gaugeKmh, _gaugeShown;
        // digital dashboards (e-jeepneys, modern PUVs): what each slot material shows now
        private DashKind _dashKind = DashKind.Needle;
        private DashReadout _dash;
        private readonly System.Collections.Generic.List<DashCluster.Cell> _dashCells = new System.Collections.Generic.List<DashCluster.Cell>();
        private readonly System.Collections.Generic.Dictionary<string, (float u, float v, string tint)> _dashShown = new System.Collections.Generic.Dictionary<string, (float, float, string)>();
        private readonly Logic.Audio.JeepneyDrivetrain _dashDrive = new Logic.Audio.JeepneyDrivetrain();
        private float _dashT, _dashKw, _dashLastSpeed;
        // rain on the windshield + wipers (driver view)
        private Transform _wiperL, _wiperR;
        private float _wet, _wipePhase, _dropSlide, _lastAngle;
        // drop alpha per windshield half × wiper sector (the last one is the glass no blade reaches)
        private readonly float[,] _drops = new float[2, CockpitBuilder.WipeSectors + 1];
        private GameObject _rainGlass;
        private bool _wipersOn;
        public bool DriverView { get; private set; }
        private CockpitLayout _layout;
        private int _mirrorRiders = -1;
        // classic jeepneys: the long gear stick (follows the manual gear, or the automatic's shifts)
        private Transform _stickT;
        private int _stickGear = int.MinValue;
        private Vector2 _stickTilt;
        // live rear-view mirror (Medium/High graphics): the full body is drawn for its camera only
        private RearMirror _mirror;
        private int _bodyLayer = -1;
        /// <summary>The driver's eye for this jeepney (body coordinates) – the camera sits here in driver view.</summary>
        public Vector3 DriverEye => new Vector3(_layout.Eye.X, _layout.Eye.Y, _layout.Eye.Z);
        private Light _headlight;

        public bool Braking => _brakeT > 0 || BrakeHeld;
        /// <summary>Set every frame by the session from the GAS / BRAKE hold controls.</summary>
        public bool GasHeld, BrakeHeld;
        /// <summary>Multiplier applied to the difficulty speed: brake pulse / hold, gas, crash slow-down.</summary>
        public float SpeedMultiplier
        {
            get
            {
                float m = _crashSlow;
                // holding BRAKE is real deceleration to a full stop (handled by the session)
                if (BrakeHeld) { }
                else if (_brakeT > 0) m *= _cfg.brakeMultiplier;
                else if (GasHeld) m *= _cfg.gasMultiplier;
                if (_floodSlowT > 0) m *= _cfg.floodSlowdown;
                return m;
            }
        }

        public void Init(BalanceConfig cfg, string liveryId)
        {
            Configure(cfg);
            if (Body == null)
            {
                Body = new GameObject("Body").transform;
                Body.SetParent(transform, false);
            }
            SetLivery(liveryId);
        }

        /// <summary>Applies a run's effective balance (jeepney stats + garage upgrades).</summary>
        public void Configure(BalanceConfig cfg)
        {
            _cfg = cfg;
            Lanes = new LaneController(cfg);
            var rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;
            var box = GetComponent<BoxCollider>();
            box.isTrigger = false;
            box.size = new Vector3(cfg.playerHalfWidth * 2, 2.2f, cfg.playerHalfLength * 2);
            box.center = new Vector3(0, 1.1f, 0);
            Collisions = GetComponent<CollisionHandler>();
            if (Collisions == null) Collisions = gameObject.AddComponent<CollisionHandler>();
            Collisions.Init(cfg);
        }

        /// <summary>Swap the paint job (garage) without rebuilding gameplay state.</summary>
        public void SetLivery(string liveryId)
        {
            // the jeepney wears its talyer setup (paint, stickers, sign, mudflaps, ornament, lights)
            var look = Services.Save != null ? Customization.Effective(Services.Save.Data, liveryId) : null;
            string key = liveryId + "#" + (look?.ModelKey ?? "");
            if (_livery == key && _bodyModel != null) return;
            _livery = key;
            _liveryId = liveryId;
            if (_bodyModel != null) Destroy(_bodyModel);
            foreach (var w in _wheels) if (w != null) Destroy(w.gameObject);
            _bodyModel = ModelLibrary.Instantiate(ModelLibrary.Jeepney(liveryId, look), "Jeepney_" + liveryId, Body);
            BuildBlinkers();
            BuildBrakeLights();
            BuildDisco();
            BuildHeadlights();
            BuildCockpit();
            var wp = JeepneyBuilder.WheelPositions;
            _wheels = new Transform[wp.Length];
            for (int i = 0; i < wp.Length; i++)
            {
                var w = ModelLibrary.Instantiate(ModelLibrary.WheelFor(liveryId), "Wheel" + i, transform);
                w.transform.localPosition = new Vector3(wp[i].X, wp[i].Y, wp[i].Z);
                _wheels[i] = w.transform;
            }
        }

        private void BuildCockpit()
        {
            if (_cockpit != null) Destroy(_cockpit);
            _glassSwap.Clear();
            var livery = JeepneyCatalog.Get(_liveryId);
            _layout = CockpitBuilder.Layout(livery);
            _mirrorRiders = -1;
            _cockpit = ModelLibrary.Instantiate(ModelLibrary.Get("cockpit_" + _liveryId, () => CockpitBuilder.Extras(livery)), "Cockpit", Body, castShadows: false);
            // the clean open cab (hood, thin pillars, low dash) replaces the full body in this view
            ModelLibrary.Instantiate(ModelLibrary.Get("cockpit_shell_" + _liveryId, () => CockpitBuilder.Shell(livery)), "CabShell", _cockpit.transform, castShadows: false);
            var wheelPivot = new GameObject("WheelPivot").transform;
            wheelPivot.SetParent(_cockpit.transform, false);
            var wp = _layout.WheelPos;
            wheelPivot.localPosition = new Vector3(wp.X, wp.Y, wp.Z);
            wheelPivot.localRotation = Quaternion.Euler(CockpitBuilder.WheelTiltDeg, 0, 0);
            _wheelT = ModelLibrary.Instantiate(ModelLibrary.Get("steering_wheel", CockpitBuilder.SteeringWheel), "SteeringWheel", wheelPivot, castShadows: false).transform;
            var gp = _layout.GaugePos;
            var gauge = ModelLibrary.Instantiate(ModelLibrary.Get("dash_gauge", CockpitBuilder.GaugeFace), "DashGauge", _cockpit.transform, castShadows: false).transform;
            gauge.localPosition = new Vector3(gp.X, gp.Y, gp.Z);
            gauge.localRotation = Quaternion.Euler(CockpitBuilder.GaugeTiltDeg, 0, 0);
            _needleT = ModelLibrary.Instantiate(ModelLibrary.Get("dash_needle", CockpitBuilder.GaugeNeedle), "Needle", gauge, castShadows: false).transform;
            // e-jeepneys and modern PUVs: a digital cluster and an info screen instead of the round gauge
            var dashKind = _dashKind = DashCluster.For(livery);
            _dashShown.Clear();
            _dashDrive.Reset();
            _dashKw = 0f;
            if (dashKind != DashKind.Needle)
            {
                gauge.gameObject.SetActive(false);
                var cp = _layout.ClusterPos;
                var cluster = ModelLibrary.Instantiate(ModelLibrary.Get("dash_cluster_" + dashKind, () => CockpitBuilder.DigitalCluster(dashKind)), "DashCluster", _cockpit.transform, castShadows: false).transform;
                cluster.localPosition = new Vector3(cp.X, cp.Y, cp.Z);
                cluster.localRotation = Quaternion.Euler(CockpitBuilder.ClusterTiltDeg, 0, 0);
                var sp = _layout.ScreenPos;
                var screen = ModelLibrary.Instantiate(ModelLibrary.Get("dash_screen_" + dashKind, () => CockpitBuilder.CentreScreen(dashKind)), "DashScreen", _cockpit.transform, castShadows: false).transform;
                screen.localPosition = new Vector3(sp.X, sp.Y, sp.Z);
                screen.localRotation = Quaternion.Euler(CockpitBuilder.ScreenTiltDeg, CockpitBuilder.ScreenYawDeg, 0);
                _dashT = 0f;
            }
            _rainGlass = ModelLibrary.Instantiate(ModelLibrary.Get("windshield_drops_" + (_layout.Modern ? "modern" : "classic"), () => CockpitBuilder.WindshieldDrops(livery)), "WindshieldRain", _cockpit.transform, castShadows: false);
            _wiperL = AddWiper(true);
            _wiperR = AddWiper(false);
            var mp = _layout.MirrorPos;
            _stickT = null;
            if (ManualRules.Available(livery))
            {
                var sb = CockpitBuilder.StickBase(_layout);
                _stickT = ModelLibrary.Instantiate(ModelLibrary.Get("gear_stick", CockpitBuilder.GearStick), "GearStick", _cockpit.transform, castShadows: false).transform;
                _stickT.localPosition = new Vector3(sb.X, sb.Y, sb.Z);
                _stickTilt = Vector2.zero;
            }
            _rosaryT = ModelLibrary.Instantiate(ModelLibrary.Get("rosary", CockpitBuilder.Rosary), "Rosary", _cockpit.transform, castShadows: false).transform;
            _rosaryT.localPosition = new Vector3(mp.X - 0.05f, mp.Y - 0.035f, mp.Z - 0.01f);
            // remember the windshield materials so the glass can turn see-through from inside
            foreach (var r in _bodyModel.GetComponentsInChildren<Renderer>()) _glassSwap.Add((r, r.sharedMaterials));
            // live mirror: a camera at the mirror glass (it lives in the cockpit, so it is off outside driver view)
            var mirrorGo = new GameObject("RearMirrorCamera");
            mirrorGo.transform.SetParent(_cockpit.transform, false);
            _mirror = mirrorGo.AddComponent<RearMirror>();
            _mirror.Place(new Vector3(mp.X, mp.Y, mp.Z));
            // the cockpit (cab shell, dash, the mirror glass itself) is for the driver's eyes only
            SetLayer(_cockpit, MirrorView.CockpitLayer);
            _bodyLayer = -1;
            ApplyDriverView();
        }

        private static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
        }

        /// <summary>
        /// The full body: shown outside driver view; in driver view it is drawn only by the live mirror's
        /// camera (the riders' cabin and the rear doorway), or hidden when the mirror is the painted one.
        /// </summary>
        private void SyncBody()
        {
            if (_bodyModel == null) return;
            bool forMirror = DriverView && _mirror != null && _mirror.Live;
            bool visible = !DriverView || forMirror;
            if (_bodyModel.activeSelf != visible) _bodyModel.SetActive(visible);
            int layer = forMirror ? MirrorView.MirrorOnlyLayer : 0;
            if (visible && layer != _bodyLayer) { SetLayer(_bodyModel, layer); _bodyLayer = layer; }
        }

        private Transform AddWiper(bool left)
        {
            var p = CockpitBuilder.WiperPivot(_layout, left);
            var w = ModelLibrary.Instantiate(ModelLibrary.Get("wiper", CockpitBuilder.Wiper), left ? "WiperL" : "WiperR", _cockpit.transform, castShadows: false).transform;
            w.localPosition = new Vector3(p.X, p.Y, p.Z);
            return w;
        }

        /// <summary>Rain on the windshield (0 dry .. 1 typhoon): drops build up and the wipers run.</summary>
        public void SetRain(float wetness) => _wet = Mathf.Clamp01(wetness);

        private void UpdateRainAndWipers(float dt)
        {
            // drops gather on the glass (faster in a storm) and dry off when the rain stops
            float rate = _wet < 0.05f ? -0.6f : 0.25f + 1.1f * _wet;
            // wipers: on in rain, faster in a typhoon, park at rest when it stops
            _wipersOn = _wet > 0.08f || (_wipersOn && _wipePhase % 1f > 0.02f && _wipePhase % 1f < 0.98f);
            float period = _wet > 0.7f ? 0.95f : 1.7f;
            float before = _wipePhase % 1f;
            if (_wipersOn) _wipePhase += dt / period;
            else _wipePhase = 0f;
            float k = _wipePhase % 1f;
            float sweep = 0.5f - 0.5f * Mathf.Cos(k * Mathf.PI * 2f);      // 0 → 1 → 0 over one cycle
            float angle = CockpitBuilder.WiperSweepDeg * sweep;
            // seen from the driver's seat a positive Z rotation is counter-clockwise: up and over to the left
            if (_wiperL != null) _wiperL.localRotation = Quaternion.Euler(0, 0, angle);
            if (_wiperR != null) _wiperR.localRotation = Quaternion.Euler(0, 0, angle);
            // the blade clears each slice of glass as it sweeps over it (both ways); drops gather again behind it
            float lo = Mathf.Min(_lastAngle, angle) - 1f, hi = Mathf.Max(_lastAngle, angle) + 1f;
            float peak = 0f;
            for (int h = 0; h < 2; h++)
            {
                float hr = rate * (h == 0 ? 1f : 0.93f);
                for (int i = 0; i <= CockpitBuilder.WipeSectors; i++)
                {
                    float a = Mathf.Clamp(_drops[h, i] + hr * dt * (i < CockpitBuilder.WipeSectors ? 0.8f : 1f), 0f, 0.95f);
                    if (i < CockpitBuilder.WipeSectors && _wipersOn)
                    {
                        float c = CockpitBuilder.SectorAngle(i);
                        if (c >= lo && c <= hi) a = 0f;
                    }
                    _drops[h, i] = a;
                    peak = Mathf.Max(peak, a);
                }
            }
            _lastAngle = angle;
            if (_wipersOn && (before < 0.5f && k >= 0.5f || k < before) && DriverView && SignalSound && Services.Audio != null)
                Services.Audio.Play(Logic.Audio.Sfx.Wiper, 0.35f, Random.Range(0.95f, 1.05f)); // thunk at each end of the stroke
            _dropSlide += dt * (0.015f + 0.03f * _wet);
            // nothing on the glass (or not in the driver's seat): skip the drop draw calls entirely
            bool show = peak > 0.004f && DriverView;
            if (_rainGlass != null && _rainGlass.activeSelf != show) _rainGlass.SetActive(show);
            if (!show) return;
            // unlit drops would glow at night: dim them with the darkness
            float light = Mathf.Lerp(1f, 0.38f, MaterialLibrary.Night);
            for (int h = 0; h < 2; h++)
            {
                var off = h == 0 ? new Vector2(0, _dropSlide) : new Vector2(0.37f, _dropSlide * 1.13f);
                for (int i = 0; i <= CockpitBuilder.WipeSectors; i++)
                {
                    string key = CockpitBuilder.DropKey(h, i);
                    MaterialLibrary.SetTint(key, new Color(light, light, light, _drops[h, i]));
                    MaterialLibrary.SetOffset(key, off);
                }
            }
        }

        /// <summary>Driver's-seat view on/off: cockpit visible, windshield see-through from inside.</summary>
        public void SetDriverView(bool on)
        {
            DriverView = on;
            ApplyDriverView();
        }

        private void ApplyDriverView()
        {
            if (_cockpit != null && _cockpit.activeSelf != DriverView) _cockpit.SetActive(DriverView);
            SyncBody(); // the full body would crowd the driver's view: only the live mirror sees it
            var clear = MaterialLibrary.ForKey("glass_clear");
            foreach (var (r, mats) in _glassSwap)
            {
                if (r == null) continue;
                if (!DriverView) { r.sharedMaterials = mats; continue; }
                var swapped = (Material[])mats.Clone();
                for (int i = 0; i < swapped.Length; i++) if (swapped[i] != null && swapped[i].name == "JR_glass") swapped[i] = clear;
                r.sharedMaterials = swapped;
            }
        }

        /// <summary>The rear-view mirror shows as many riders as are aboard (0–10).</summary>
        public void SetMirrorRiders(int n)
        {
            n = Mathf.Clamp(n, 0, 10);
            if (_mirror != null && _mirror.Live) { _mirrorRiders = -1; return; } // the live mirror shows the real riders
            if (n == _mirrorRiders || !DriverView) return;
            _mirrorRiders = n;
            MaterialLibrary.SetTexture("utex:mirror_view_0", "mirror_view_" + n);
        }

        /// <summary>
        /// Manual transmission: the gear the stick shows (1..5, 0 neutral, -1 R). int.MinValue: the
        /// automatic (the stick follows the gearbox's own shifts, R while reversing).
        /// </summary>
        public void SetStickGear(int gear) => _stickGear = gear;

        private void UpdateStick(float dt)
        {
            if (_stickT == null) return;
            int g = _stickGear;
            if (g == int.MinValue)
            {
                // automatic: the stick moves with the gearbox the engine sound uses
                var d = Services.Audio != null ? Services.Audio.Drivetrain : null;
                g = d != null ? d.Gear : 1;
            }
            var t = CockpitBuilder.StickTilt(g);
            // a quick hand on the stick: fast through neutral, settles into the slot
            _stickTilt = Vector2.Lerp(_stickTilt, new Vector2(t.x, t.z), 1f - Mathf.Exp(-dt * 14f));
            _stickT.localRotation = Quaternion.Euler(CockpitBuilder.StickLeanX + _stickTilt.x, 0f, CockpitBuilder.StickLeanZ + _stickTilt.y);
        }

        /// <summary>Speed for the dashboard speedometer (km/h).</summary>
        public void SetGauge(float kmh) => _gaugeKmh = kmh;

        /// <summary>Digital dashboards: everything the cluster and the info screen show (set every frame).</summary>
        public void SetDash(DashReadout r) => _dash = r;

        /// <summary>Digital cluster: power / rpm follow the pedals; the digits refresh ten times a second.</summary>
        private void UpdateDash(float dt)
        {
            float speed = Mathf.Abs(_dash.Speed);
            bool accelerating = speed > _dashLastSpeed + 0.02f;
            _dashLastSpeed = speed;
            _dashDrive.Tick(dt, speed, GasHeld, Braking, accelerating);
            float kw = DashCluster.PowerKw(speed, GasHeld, Braking, accelerating);
            _dashKw = Mathf.Lerp(_dashKw, kw, 1f - Mathf.Exp(-dt * 6f));
            if ((_dashT -= dt) > 0f) return;
            _dashT = 0.1f;
            var r = _dash;
            r.PowerKw = _dashKw;
            r.Rpm = _dashDrive.Rpm;
            r.Gear = _dashDrive.Gear;
            r.Parked = speed < 0.05f && !GasHeld;
            DashCluster.Compute(_dashKind, r, _dashCells);
            foreach (var c in _dashCells)
            {
                if (_dashShown.TryGetValue(c.Key, out var was) && was.u == c.U && was.v == c.V && was.tint == c.Tint) continue;
                if (!_dashShown.TryGetValue(c.Key, out was) || was.u != c.U || was.v != c.V) MaterialLibrary.SetOffset(c.Key, new Vector2(c.U, c.V));
                if ((was.tint != c.Tint || !_dashShown.ContainsKey(c.Key)) && ColorUtility.TryParseHtmlString(c.Tint, out var col)) MaterialLibrary.SetTint(c.Key, col);
                _dashShown[c.Key] = (c.U, c.V, c.Tint);
            }
        }

        private void UpdateCockpit(float dt)
        {
            if (!DriverView || _cockpit == null) return;
            UpdateRainAndWipers(dt);
            // steering wheel follows the lane change. Seen from the driver's seat (looking +Z), a positive
            // Z rotation turns counter-clockwise, so steering right (+X) needs a negative angle.
            float steer = -Lanes.Wheel * 110f; // the cockpit wheel shows the real steering input
            _wheelT.localRotation = Quaternion.Euler(0, 0, steer);
            // old gauges lag and shake a little
            _gaugeShown = Mathf.Lerp(_gaugeShown, _gaugeKmh, 1f - Mathf.Exp(-dt * 4f));
            float wobble = _gaugeShown > 2f ? Mathf.Sin(_time * 23f) * 0.9f + Mathf.Sin(_time * 7.3f) * 0.6f : 0f;
            // NeedleAngle is clockwise-positive (as on the HUD); the 3D needle needs the opposite sign
            _needleT.localRotation = Quaternion.Euler(0, 0, -Logic.Speedometer.NeedleAngle(_gaugeShown + wobble));
            if (_dashKind != DashKind.Needle) UpdateDash(dt);
            UpdateStick(dt);
            // rosary swings with turns, braking and bumps
            float swayZ = Mathf.Clamp(Lanes.VelocityX * 3.5f, -25f, 25f) + Mathf.Sin(_time * 2.1f) * 3f;
            float swayX = Mathf.Clamp(_pitch * 4f + _bumpV * 20f, -30f, 30f);
            _rosaryT.localRotation = Quaternion.Slerp(_rosaryT.localRotation, Quaternion.Euler(swayX, 0, swayZ), 1f - Mathf.Exp(-dt * 5f));
        }

        private void BuildHeadlights()
        {
            if (_beam == null)
            {
                var model = ModelLibrary.Get("headlight_beam", () =>
                {
                    var b = new MeshBuilder();
                    // 9 m wide, from 3.5 m to 27 m ahead of the jeepney, just above the road
                    b.Quad("beam", new V3(-4.5f, 0.06f, 3.5f), new V3(-4.5f, 0.06f, 27f), new V3(4.5f, 0.06f, 27f), new V3(4.5f, 0.06f, 3.5f), V3.Up,
                        new V2(0, 0), new V2(0, 1), new V2(1, 1), new V2(1, 0));
                    return b.Data;
                });
                _beam = ModelLibrary.Instantiate(model, "HeadlightBeam", transform, castShadows: false);
                // misty light cones in front of the headlights (only visible on rainy nights)
                ModelLibrary.Instantiate(ModelLibrary.Get("headlight_haze", LifeBuilder.HeadlightHaze), "HeadlightHaze", _beam.transform, castShadows: false);
            }
            if (_headlight == null && GraphicsQuality.Level >= 1)
            {
                var go = new GameObject("Headlight");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0, 1.3f, 3.2f);
                go.transform.localRotation = Quaternion.Euler(14f, 0, 0);
                _headlight = go.AddComponent<Light>();
                _headlight.type = LightType.Spot;
                _headlight.spotAngle = 70f;
                _headlight.range = 34f;
                _headlight.color = new Color(1f, 0.95f, 0.82f);
                _headlight.shadows = LightShadows.None;
                _headlight.intensity = 0;
                _headlight.enabled = false;
            }
        }

        private void UpdateHeadlights()
        {
            float n = MaterialLibrary.Night;
            if (_beam != null && _beam.activeSelf != n > 0.02f) _beam.SetActive(n > 0.02f);
            if (_headlight != null)
            {
                bool on = n > 0.05f;
                if (_headlight.enabled != on) _headlight.enabled = on;
                _headlight.intensity = n * 3.2f;
            }
        }

        /// <summary>Patok jeepneys: coloured disco lights under the roof that flash to the sound trip.</summary>
        private void BuildDisco()
        {
            foreach (var g in _disco) if (g != null) Destroy(g);
            _disco.Clear();
            _soundSystem = JeepneyCatalog.Get(_liveryId).SoundSystem;
            if (!_soundSystem) return;
            string[] cols = { "#FF2E4D", "#00E5FF", "#FFC300", "#7B2FF7", "#18FF6D", "#FF4FD8" };
            float[] zs = { 0.3f, -0.6f, -1.5f, -2.4f };
            int k = 0;
            foreach (float z in zs)
                foreach (float x in new[] { -0.45f, 0.45f })
                {
                    string col = cols[k % cols.Length];
                    var model = ModelLibrary.Get("disco_" + col, () =>
                    {
                        var b = new MeshBuilder();
                        b.Sphere("glow", col, 0.07f, 0, 0, 0, 8);
                        b.Sphere("bubble", col, 0.16f, 0, 0, 0, 8);
                        return b.Data;
                    });
                    var g = ModelLibrary.Instantiate(model, "Disco" + k, Body, castShadows: false);
                    g.transform.localPosition = new Vector3(x, JeepneyBuilder.RoofY - 0.12f, z);
                    _disco.Add(g);
                    k++;
                }
        }

        private void UpdateDisco()
        {
            if (_disco.Count == 0) return;
            int beat = Services.Audio != null ? Services.Audio.SoundTripBeat : -1;
            // no music (menu preview, sound trip off): slow colour chase
            if (beat < 0) beat = Mathf.FloorToInt(_time * 2f);
            if (beat == _discoBeat) return;
            _discoBeat = beat;
            for (int i = 0; i < _disco.Count; i++)
            {
                bool on = ((i + beat) % 3) != 0;
                if (_disco[i].activeSelf != on) _disco[i].SetActive(on);
            }
        }

        /// <summary>Amber turn-signal lamps at the four corners of the current body model.</summary>
        private void BuildBlinkers()
        {
            foreach (var bl in _blinkers) if (bl != null) Destroy(bl);
            var bounds = new Bounds();
            bool any = false;
            foreach (var mf in _bodyModel.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var bb = mf.sharedMesh.bounds;
                if (!any) { bounds = bb; any = true; } else bounds.Encapsulate(bb);
            }
            if (!any) bounds = new Bounds(new Vector3(0, 1, 0.2f), new Vector3(2.1f, 2.2f, 6.8f));
            var model = ModelLibrary.Get("blinker", () =>
            {
                var b = new MeshBuilder();
                b.Box("glow", "#FFA000", 0.2f, 0.14f, 0.12f, 0, 0, 0);
                b.Sphere("bubble", "#FFC040", 0.22f, 0, 0, 0, 8); // soft glow halo
                return b.Data;
            });
            float hx = Mathf.Min(bounds.extents.x, 1.15f) - 0.05f;
            var spots = new[]
            {
                new Vector3(-hx, 0.95f, bounds.max.z - 0.35f), new Vector3(-hx, 0.9f, bounds.min.z + 0.25f),
                new Vector3(hx, 0.95f, bounds.max.z - 0.35f), new Vector3(hx, 0.9f, bounds.min.z + 0.25f),
            };
            for (int i = 0; i < 4; i++)
            {
                _blinkers[i] = ModelLibrary.Instantiate(model, "TurnSignal" + i, Body, castShadows: false);
                _blinkers[i].transform.localPosition = spots[i];
                _blinkers[i].SetActive(false);
            }
        }

        /// <summary>Bright red brake lamps (with a soft glow) over the tail lights, lit while braking.</summary>
        private void BuildBrakeLights()
        {
            foreach (var bl in _brakeLights) if (bl != null) Destroy(bl);
            var model = ModelLibrary.Get("brakelight", () =>
            {
                var b = new MeshBuilder();
                b.Box("glow", "#FF1A1A", 0.14f, 0.48f, 0.04f, 0, 0, 0); // the lit lamp
                b.Box("glow", "#FF6A5A", 0.06f, 0.36f, 0.045f, 0, 0, -0.003f); // hot centre
                return b.Data;
            });
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -1f : 1f;
                _brakeLights[i] = ModelLibrary.Instantiate(model, "BrakeLight" + i, Body, castShadows: false);
                _brakeLights[i].transform.localPosition = new Vector3(sx * 0.92f, 1.2f, JeepneyBuilder.BodyRearZ - 0.06f);
                _brakeLights[i].SetActive(false);
            }
            _brakeLit = false;
        }

        private void UpdateBrakeLights()
        {
            bool on = Braking;
            if (on == _brakeLit) return;
            _brakeLit = on;
            foreach (var bl in _brakeLights) if (bl != null) bl.SetActive(on);
        }

        /// <summary>Left/right turn signal while changing lanes (and briefly after): the classic relay, ~85 blinks a minute.</summary>
        private void UpdateSignals(float dt)
        {
            int dir = Lanes.TurnDirection;
            if (dir != 0)
            {
                if (dir != _signalDir) { _signalDir = dir; _signalT = 0; }
                _signalHold = Logic.Audio.TurnSignal.Hold;
            }
            else if (_signalHold > 0) _signalHold -= dt;
            else _signalDir = 0;
            bool on = false;
            if (_signalDir != 0)
            {
                _signalT += dt;
                on = Logic.Audio.TurnSignal.LampOn(_signalT);
            }
            if (on != _signalOn)
            {
                _signalOn = on;
                // relay "tik" as the lamp lights, "tak" as it goes out
                if (SignalSound && Services.Audio != null) Services.Audio.Play(on ? Logic.Audio.Sfx.Blinker : Logic.Audio.Sfx.BlinkerOff, 0.4f); // the tak is mixed 80% of the tik
            }
            for (int i = 0; i < 4; i++)
            {
                if (_blinkers[i] == null) continue;
                bool side = _signalDir < 0 ? i < 2 : _signalDir > 0 && i >= 2;
                bool show = on && side;
                if (_blinkers[i].activeSelf != show) _blinkers[i].SetActive(show);
            }
        }

        public void ResetRun()
        {
            SetBlinkHidden(false); // a run that ended mid-blink starts fully visible
            _signalDir = 0; _signalHold = 0;
            Lanes.Reset();
            _bumpY = _bumpV = _floodSlowT = _slip = SlopePitch = 0;
            _slide = _slideV = 0;
            Collisions.ResetRun();
            _brakeT = _brakeCooldown = 0;
            _crashSlow = 1f;
            transform.localPosition = new Vector3(Lanes.X, 0, 0);
            transform.localRotation = Quaternion.identity;
            Body.localRotation = Quaternion.identity;
            Body.gameObject.SetActive(true);
        }

        /// <summary>Speed hump / pothole: kick the suspension (0.1 = gentle, 0.4 = hard).</summary>
        public void Bump(float strength)
        {
            _bumpV = Mathf.Max(_bumpV, strength * 9f);
            _pitch -= strength * 10f;
        }

        private float _slide, _slideV;
        /// <summary>
        /// Took a hairpin too fast: the body swings wide toward the outside of the bend (+1 = to the
        /// right) and settles back. Visual only: lanes, steering and collisions are untouched.
        /// </summary>
        public void Slide(int dir) { _slideV = dir * 5.5f; }

        /// <summary>Driving into flood water: drag slows the jeepney down for a moment.</summary>
        public void Flooded() => _floodSlowT = _cfg.floodSlowTime;
        public bool InFlood => _floodSlowT > 0;

        /// <summary>Road wetness 0..1: slower, slidier lane changes.</summary>
        public void SetWetness(float wetness)
        {
            _slip = wetness;
            Lanes.DurationScale = Logic.WeatherSchedule.LaneChangeFactor(_cfg, wetness) * (_floodSlowT > 0 ? 1.15f : 1f);
        }

        /// <summary>Swipe down: emergency brake.</summary>
        public bool Down()
        {
            if (_brakeCooldown > 0) return false;
            _brakeT = _cfg.brakeDuration;
            _brakeCooldown = _cfg.brakeCooldown;
            return true;
        }

        public void OnCrash(bool sideSwipe)
        {
            if (sideSwipe) Lanes.BounceBack();
            _crashSlow = _cfg.crashSlowdown;
        }

        private float _yaw;
        /// <summary>Front wheel angle (degrees) at full steering lock.</summary>
        public const float MaxFrontWheelAngle = 28f;

        public void Tick(float dt, float speed)
        {
            _time += dt;
            if (_brakeT > 0) _brakeT -= dt;
            if (_brakeCooldown > 0) _brakeCooldown -= dt;
            _crashSlow = Mathf.MoveTowards(_crashSlow, 1f, dt * 0.6f);
            if (_floodSlowT > 0) _floodSlowT -= dt;
            Lanes.Tick(dt);
            Collisions.Tick(dt);

            transform.localPosition = new Vector3(Lanes.X, 0, 0);
            // whole jeepney follows the slope of the road (nose up uphill)
            transform.localRotation = Quaternion.Euler(-SlopePitch * Mathf.Rad2Deg, 0, 0);
            // visuals ---------------------------------------------------------------
            // suspension spring for humps / potholes
            _bumpV -= (_bumpY * 140f + _bumpV * 9f) * dt;
            _bumpY += _bumpV * dt;
            float targetLean = Mathf.Clamp(-Lanes.VelocityX * 0.35f, -6f, 6f);
            _lean = Mathf.Lerp(_lean, targetLean, 1f - Mathf.Exp(-dt * 14f));
            float targetPitch = Braking && speed > 0.5f ? 2.5f : GasHeld ? -1.5f : 0f; // nose dips while braking, settles when stopped
            _pitch = Mathf.Lerp(_pitch, targetPitch, 1f - Mathf.Exp(-dt * 8f));
            float shake = Mathf.Sin(_time * 9f) * 0.008f + Mathf.Max(0, Mathf.Sin(_time * 3.1f)) * 0.015f;
            // wet road: the rear steps out a little during lane changes (fishtail)
            float fishtail = _slip * Mathf.Clamp(Lanes.VelocityX, -12f, 12f) * 0.55f;
            // patok sound trip: the whole body thumps with the bass
            float bass = _soundSystem && Services.Audio != null ? Services.Audio.SoundTripPulse * 0.035f : 0f;
            float bodyY = shake + bass + Mathf.Max(-0.05f, _bumpY);
            UpdateDisco();
            UpdateHeadlights();
            UpdateBrakeLights();
            UpdateCockpit(dt);
            // the nose points into the turn (steering), the body leans gently outward
            // heading = the real direction of travel (sideways speed vs forward speed), smoothed
            float targetYaw = Mathf.Clamp(Lanes.Heading(speed) * Mathf.Rad2Deg, -14f, 14f);
            _yaw = Mathf.Lerp(_yaw, targetYaw, 1f - Mathf.Exp(-dt * 10f));
            // like a real car the jeepney turns about its REAR axle: the rear wheels follow, the nose
            // swings into the turn and the FRONT wheels steer (by the real steering input)
            // hairpin slide: a spring that throws the body out and brings it back
            _slideV += (-_slide * 38f - _slideV * 7f) * dt;
            _slide += _slideV * dt;
            float yaw = _yaw + fishtail - _slide * 9f;
            var turn = Quaternion.Euler(0, yaw, 0);
            var pivot = new Vector3(0, 0, JeepneyBuilder.RearAxleZ);
            Body.localRotation = turn * Quaternion.Euler(_pitch, 0, _lean);
            Body.localPosition = pivot - turn * pivot + new Vector3(_slide * 0.45f, bodyY, 0);
            UpdateSignals(dt);
            _wheelSpin += speed * dt / JeepneyBuilder.WheelRadius * Mathf.Rad2Deg;
            float steerDeg = Mathf.Clamp(Lanes.Wheel * MaxFrontWheelAngle, -MaxFrontWheelAngle, MaxFrontWheelAngle);
            var wp = JeepneyBuilder.WheelPositions;
            for (int i = 0; i < _wheels.Length && i < wp.Length; i++)
            {
                var w = _wheels[i];
                if (w == null) continue;
                var p0 = new Vector3(wp[i].X, wp[i].Y, wp[i].Z);
                w.localPosition = pivot + turn * (p0 - pivot);
                bool front = wp[i].Z > 0f;
                w.localRotation = turn * Quaternion.Euler(0, front ? steerDeg : 0f, 0) * Quaternion.Euler(_wheelSpin, 0, 0);
            }
            SyncBody(); // in the driver's seat the body is replaced by the cab shell (the live mirror still sees it)
            // invulnerability blink: mostly visible, short off-beats at 5 Hz (no strobe look). The WHOLE
            // jeepney blinks (body, wheels, driver, riders, lamps); hiding only the body left the
            // wheels and the driver floating on the road during each off-beat.
            bool off = Collisions.Invulnerable && !DriverView && (Collisions.InvulnerableTime * 5f) % 1f <= 0.3f;
            SetBlinkHidden(off);
        }
    
        private readonly System.Collections.Generic.List<Renderer> _blinkOff = new System.Collections.Generic.List<Renderer>();

        /// <summary>
        /// Hides / shows every renderer on the jeepney for the hit blink. Uses forceRenderingOff, a
        /// flag nothing else touches, so riders and lamps that other code switches on or off
        /// (Renderer.enabled / SetActive) keep exactly the state that code gave them.
        /// </summary>
        private void SetBlinkHidden(bool hide)
        {
            if (hide == _blinkHidden) return;
            _blinkHidden = hide;
            if (hide)
            {
                _blinkOff.Clear();
                GetComponentsInChildren(true, _blinkOff);
                foreach (var r in _blinkOff) r.forceRenderingOff = true;
            }
            else
            {
                foreach (var r in _blinkOff) if (r != null) r.forceRenderingOff = false;
                _blinkOff.Clear();
            }
        }
        private bool _blinkHidden;
}
}
