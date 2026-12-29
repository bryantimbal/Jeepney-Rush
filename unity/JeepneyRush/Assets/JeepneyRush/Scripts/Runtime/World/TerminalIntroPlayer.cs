using System;
using System.Collections.Generic;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Plays the terminal intro (<see cref="TerminalIntro"/>) before a run: builds the route's
    /// terminal far from the road, puts the player's jeepney in bay 1 with the waiting line, the
    /// barker and the other jeepneys, and drives the camera through the shots. Everything it builds
    /// is thrown away when the intro ends (or is skipped). The run itself does not move meanwhile.
    /// </summary>
    public sealed class TerminalIntroPlayer
    {
        /// <summary>The set stands this far from the road, well past the fog, so the two never meet.</summary>
        private static readonly Vector3 Origin = new Vector3(3000f, 0f, 0f);

        private static readonly RiderKind[] LineKinds =
        {
            RiderKind.Student, RiderKind.Lola, RiderKind.Regular, RiderKind.Chismosa, RiderKind.Hurry, RiderKind.Vendor, RiderKind.Balikbayan,
            RiderKind.Dodger, RiderKind.Regular, RiderKind.Student, RiderKind.Chismosa, RiderKind.Regular, RiderKind.Hurry, RiderKind.Lola,
            RiderKind.Vendor, RiderKind.Regular, RiderKind.Student, RiderKind.Regular, RiderKind.Chismosa, RiderKind.Regular,
        };

        private readonly Camera _cam;
        private readonly TerminalSpec _spec;
        private readonly int _seats;
        private GameObject _root;
        private Transform _jeep, _barker, _barkerArm;
        private readonly List<Transform> _wheels = new List<Transform>();
        private readonly List<GameObject> _seated = new List<GameObject>();
        private readonly List<Transform> _line = new List<Transform>();
        private float _t, _skipT = -1f, _far;
        /// <summary>
        /// The set needs no more than this: a short far plane keeps the depth buffer precise
        /// (a long one, e.g. left over from the Mayon backdrop, makes far surfaces flicker).
        /// </summary>
        private const float FarClip = 320f;
        private bool _called, _full, _tapik, _horn, _done;
        private int _boarded;

        public bool Done => _done;
        /// <summary>Seconds since the intro started.</summary>
        public float Time => _t;
        /// <summary>True once the horn was blown in the intro (the run start doesn't honk again).</summary>
        public bool Honked => _horn;
        public TerminalSpec Spec => _spec;

        public TerminalIntroPlayer(Camera cam, EnvironmentKind env, string liveryId, JeepneyLook look, int seats)
        {
            _cam = cam;
            _far = cam != null ? cam.farClipPlane : 0f;
            _spec = TerminalIntro.For(env);
            _seats = Mathf.Max(1, seats);
            Build(env, liveryId, look);
            Tick(0f);
        }

        // ------------------------------------------------------------------ the set
        private void Build(EnvironmentKind env, string liveryId, JeepneyLook look)
        {
            _root = new GameObject("TerminalIntro");
            _root.transform.position = Origin;
            var key = "terminal_" + env.ToString().ToLowerInvariant();
            ModelLibrary.Instantiate(ModelLibrary.Get(key, () => TerminalBuilder.Build(env)), "Terminal", _root.transform);
            ModelLibrary.Instantiate(ModelLibrary.Get("terminal_stalls_" + env.ToString().ToLowerInvariant(), () => TerminalBuilder.BuildStalls(env)), "Stalls", _root.transform);
            // a vendor behind every counter, and a customer at some of them
            var stalls = TerminalIntro.StallsFor(_spec);
            for (int i = 0; i < stalls.Length; i++)
            {
                var st = stalls[i];
                Place(ModelLibrary.Person((i * 3 + 1) % PropBuilder.PersonVariants), "Vendor" + i, TerminalIntro.StallPoint(st, (i % 3 - 1) * 0.5f, 0.05f), st.Yaw);
                if (i % 3 == 1) Place(ModelLibrary.Person((i * 5 + 2) % PropBuilder.PersonVariants), "Customer" + i, TerminalIntro.StallPoint(st, 0.35f, TerminalIntro.StallDepth / 2f + 0.5f), st.Yaw + 180f);
            }

            // the player's jeepney, in its talyer setup, with its wheels
            _jeep = new GameObject("YourJeepney").transform;
            _jeep.SetParent(_root.transform, false);
            ModelLibrary.Instantiate(ModelLibrary.Jeepney(liveryId, look), "Body", _jeep);
            foreach (var wp in JeepneyBuilder.WheelPositions)
            {
                var w = ModelLibrary.Instantiate(ModelLibrary.WheelFor(liveryId), "Wheel", _jeep);
                w.transform.localPosition = new Vector3(wp.X, wp.Y, wp.Z);
                _wheels.Add(w.transform);
            }
            // riders who board take the seats (for show: the run starts empty)
            int shown = Mathf.Min(_seats, JeepneyBuilder.Seats.Length);
            for (int i = 0; i < shown; i++)
            {
                var s = JeepneyBuilder.Seats[i];
                var go = ModelLibrary.Instantiate(ModelLibrary.SeatedPerson(i % PropBuilder.PersonVariants), "Seated" + i, _jeep, castShadows: false);
                go.transform.localPosition = new Vector3(s.X, s.Y, s.Z);
                go.transform.localRotation = Quaternion.Euler(0, s.X < 0 ? 90 : -90, 0);
                go.SetActive(false);
                _seated.Add(go);
            }

            // the jeepneys waiting their turn in the next bays
            for (int i = 0; i < TerminalIntro.OtherBaysX.Length; i++)
            {
                string other = ModelLibrary.RivalLiveries[i % ModelLibrary.RivalLiveries.Length];
                if (other == liveryId) other = "pilipinas";
                var j = new GameObject("Waiting" + i).transform;
                j.SetParent(_root.transform, false);
                j.localPosition = new Vector3(TerminalIntro.OtherBaysX[i], 0, i == 1 ? 0.8f : -0.4f);
                ModelLibrary.Instantiate(ModelLibrary.Jeepney(other), "Body", j);
                foreach (var wp in JeepneyBuilder.WheelPositions)
                    ModelLibrary.Instantiate(ModelLibrary.WheelFor(other), "Wheel", j).transform.localPosition = new Vector3(wp.X, wp.Y, wp.Z);
            }

            // the waiting line under the shed
            int n = TerminalIntro.QueueLength(_seats);
            for (int i = 0; i < n; i++)
            {
                var kind = LineKinds[i % LineKinds.Length];
                var go = kind == RiderKind.Regular
                    ? ModelLibrary.Instantiate(ModelLibrary.Person(i % PropBuilder.PersonVariants), "Line" + i, _root.transform)
                    : ModelLibrary.Instantiate(ModelLibrary.Rider(kind, false), "Line" + i, _root.transform);
                var p = TerminalIntro.QueueSlot(i);
                go.transform.localPosition = new Vector3(p.X, 0, p.Z);
                go.transform.localRotation = Quaternion.Euler(0, Mathf.Sin(i * 1.7f) * 18f, 0); // facing the jeepney, chatting a little
                _line.Add(go.transform);
            }

            // the barker, calling down the line
            int bv = 1;
            _barker = ModelLibrary.Instantiate(ModelLibrary.Get("barker" + bv, () => PropBuilder.Barker(bv)), "Barker", _root.transform).transform;
            _barkerArm = ModelLibrary.Instantiate(ModelLibrary.Get("barker_arm" + bv, () => PropBuilder.BarkerArm(bv)), "Arm", _barker, castShadows: false).transform;
            var sh = PropBuilder.BarkerShoulder;
            _barkerArm.localPosition = new Vector3(sh.X, sh.Y, sh.Z);
            var bs = TerminalIntro.BarkerSpot;
            _barker.localPosition = new Vector3(bs.X, 0, bs.Z);
            _barker.localRotation = Quaternion.Euler(0, 125f, 0); // half toward the line, half toward the barker shot
        }

        /// <summary>World position of the barker's head (speech bubbles).</summary>
        public Vector3 BarkerHead => _barker != null ? _barker.position + new Vector3(0, 2.1f, 0) : Origin + Vector3.up * 2f;
        /// <summary>Above the jeepney's roof (the "PUNO NA!" bubble in the front shot).</summary>
        public Vector3 RoofTop => _jeep != null ? _jeep.position + new Vector3(0, 3.2f, -1.5f) : Origin + Vector3.up * 3f;

        // ------------------------------------------------------------------ playback
        /// <summary>LAKTAW: dip to black now and start the run.</summary>
        public void Skip() { if (_skipT < 0f && !_done) _skipT = 0f; }

        /// <summary>Fade 0..1 to draw over the screen (the dip to black at the end, or after LAKTAW).</summary>
        public float Fade
        {
            get
            {
                if (_skipT >= 0f) return Mathf.Clamp01(_skipT / 0.25f);
                return Mathf.Clamp01((_t - (TerminalIntro.Duration - TerminalIntro.FadeOut)) / TerminalIntro.FadeOut);
            }
        }

        public void Tick(float dt)
        {
            if (_done || _root == null) return;
            _t += dt;
            if (_skipT >= 0f) { _skipT += dt; if (_skipT >= 0.25f) { _done = true; return; } }
            if (_t >= TerminalIntro.Duration) { _done = true; return; }
            float t = _t;

            // the jeepney: parked, then out through the gate (wheels turning)
            var (jp, yaw) = TerminalIntro.JeepneyAt(t);
            _jeep.localPosition = new Vector3(jp.X, jp.Y, jp.Z);
            _jeep.localRotation = Quaternion.Euler(0, yaw, 0);
            float spin = TerminalIntro.ExitDistance(t) / 0.44f * Mathf.Rad2Deg;
            foreach (var w in _wheels) w.localRotation = Quaternion.Euler(spin, 0, 0);
            if (t >= TerminalIntro.FrontEnd) Services.Audio?.SetEngineLoad(0.6f);

            // boarding: the head of the line walks to the rear step and climbs on; the rest shuffle up
            int seated = TerminalIntro.SeatedAt(t, _seats);
            for (int i = 0; i < _seated.Count; i++) _seated[i].SetActive(i < seated && t < TerminalIntro.FrontEnd + 4f);
            if (seated > _boarded) { _boarded = seated; Services.Audio?.Play(Logic.Audio.Sfx.Fare, 0.35f, UnityEngine.Random.Range(0.95f, 1.1f)); }
            int ahead = 0;
            for (int i = 0; i < _line.Count; i++)
            {
                var r = _line[i];
                bool boards = i < _seats;
                float bt = boards ? TerminalIntro.BoardTime(i, _seats) : float.MaxValue;
                if (boards && t >= bt + TerminalIntro.ClimbTime) { if (r.gameObject.activeSelf) r.gameObject.SetActive(false); ahead++; continue; }
                if (boards && t >= bt)
                {
                    // walking over and up the step
                    float k = (t - bt) / TerminalIntro.ClimbTime;
                    var a = TerminalIntro.QueueHead; var b = TerminalIntro.RearStep;
                    r.localPosition = new Vector3(Mathf.Lerp(a.X, b.X, k), Mathf.Lerp(a.Y, b.Y, k * k) + Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * 0.05f, Mathf.Lerp(a.Z, b.Z, k));
                    r.localRotation = Quaternion.Euler(0, Mathf.Atan2(b.X - a.X, b.Z - a.Z) * Mathf.Rad2Deg, 0);
                    ahead++;
                    continue;
                }
                var target = TerminalIntro.QueueSlot(i - ahead);
                var p = r.localPosition;
                var to = new Vector3(target.X, 0, target.Z);
                bool moving = (to - p).sqrMagnitude > 0.004f;
                p = Vector3.MoveTowards(new Vector3(p.x, 0, p.z), to, 1.3f * dt);
                p.y = moving ? Mathf.Abs(Mathf.Sin(t * 14f + i)) * 0.05f : 0f;
                r.localPosition = p;
            }

            // the barker: beckoning while the line boards, a slap on the roof when it's full
            float wave = t < TerminalIntro.FullAt ? -25f + Mathf.Sin(t * 9f) * 25f : Mathf.Lerp(-25f, -150f, Mathf.Clamp01((t - TerminalIntro.FullAt) * 2f));
            _barkerArm.localRotation = Quaternion.Euler(Mathf.Sin(t * 4.5f) * 20f, 0, wave);
            var bp = _barker.localPosition; bp.y = t < TerminalIntro.FullAt ? Mathf.Max(0, Mathf.Sin(t * 7f)) * 0.05f : 0f; _barker.localPosition = bp;
            var ui = Services.UI;
            if (!_called && t >= TerminalIntro.CallAt) { _called = true; ui?.Say(TerminalIntro.BarkerCall(_spec), () => BarkerHead, false, 2.8f); Services.Audio?.Play(Logic.Audio.Sfx.Whistle, 0.6f); }
            if (!_full && t >= TerminalIntro.FullAt) { _full = true; ui?.Say(TerminalIntro.FullCall, () => RoofTop, false, 1.7f); }
            if (!_tapik && t >= TerminalIntro.TapikAt) { _tapik = true; Services.Audio?.Play(Logic.Audio.Sfx.Tapik, 1f); }
            if (!_horn && t >= TerminalIntro.HornAt) { _horn = true; GameEvents.RaiseHonk(); }

            // the camera
            var c = TerminalIntro.CameraAt(t);
            var pos = Origin + new Vector3(c.Pos.X, c.Pos.Y, c.Pos.Z);
            var look = Origin + new Vector3(c.Look.X, c.Look.Y, c.Look.Z);
            _cam.transform.position = pos;
            _cam.transform.rotation = Quaternion.LookRotation(look - pos);
            _cam.nearClipPlane = 0.3f; // as in the game: a closer near plane costs depth precision (flicker far away)
            _cam.farClipPlane = FarClip;
            // shots are framed for a portrait phone; on a wide screen keep the same width of view
            float aspect = Mathf.Max(0.3f, (float)_cam.pixelWidth / Mathf.Max(1, _cam.pixelHeight));
            _cam.fieldOfView = Logic.ScreenLayout.IntroFov(c.Fov, aspect);
        }

        private void Place(ModelLibrary.Model model, string name, V3 at, float yaw)
        {
            var go = ModelLibrary.Instantiate(model, name, _root.transform);
            go.transform.localPosition = new Vector3(at.X, at.Y, at.Z);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        /// <summary>Removes the set.</summary>
        public void Dispose()
        {
            _done = true;
            if (_cam != null && _far > 0f) _cam.farClipPlane = _far;
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
        }
    }
}
