using JeepneyRush.Logic;
using JeepneyRush.Logic.Audio;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// The jeepney's engine sound, generated live on the audio thread by
    /// <see cref="DieselEngineSynth"/> and driven by a 5-speed <see cref="JeepneyDrivetrain"/>
    /// (revs climb, drop at each gear change, roar on GAS, idle when stopped).
    ///
    /// A recording wins: a seamless loop of a real jeepney at Resources/Audio/jeepney_engine
    /// (heard as recorded when driving fast, see SoundBank.RecordedEnginePitch) follows the rpm instead of the
    /// synthesiser. Resources/Audio/jeepney_rev (optional) is played when GAS is pressed.
    /// No recordings ship at the moment, so every jeepney uses the synthesiser (see docs/MUSIC_LICENSES.md).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class EngineAudio : MonoBehaviour
    {
        /// <summary>Engine speed the loop was recorded at (~50.5 Hz firing, 4-cylinder diesel).</summary>
        public const float RecordedRpm = 1515f;
        private AudioSource _src;
        private DieselEngineSynth _synth;
        /// <summary>E-jeepneys: electric motor whine instead of the diesel.</summary>
        private ElectricMotorSynth _motor;
        private volatile bool _electric;
        private readonly JeepneyDrivetrain _drive = new JeepneyDrivetrain();
        private float[] _mono = new float[16384];
        private AudioClip _recorded;
        public AudioClip RecordedRev { get; private set; }
        /// <summary>Pulling away from a stop (Resources/Audio/jeepney_start), optional.</summary>
        public AudioClip RecordedStart { get; private set; }
        private float _duckT, _duck = 1f;

        // written by the main thread, read by the audio thread
        private volatile float _rpm = JeepneyDrivetrain.IdleRpm, _throttle, _volume;
        private volatile bool _running;
        /// <summary>Pause screen: the synthesiser writes silence even if the audio thread keeps calling it.</summary>
        private volatile bool _paused;
        private float _gain;
        private float _lastSpeed;

        public float Volume = 0.9f;
        public JeepneyDrivetrain Drivetrain => _drive;

        private AudioClip _carrier;
        private volatile bool _synthOn;
        public EngineSound Mode { get; private set; } = EngineSound.Recorded;

        private void Awake()
        {
            _src = GetComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.loop = true;
            _src.spatialBlend = 0f;
            _recorded = Resources.Load<AudioClip>("Audio/jeepney_engine");
            RecordedRev = Resources.Load<AudioClip>("Audio/jeepney_rev");
            RecordedStart = Resources.Load<AudioClip>("Audio/jeepney_start");
            int rate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            _synth = new DieselEngineSynth(rate);
            _motor = new ElectricMotorSynth(rate);
            // a silent looping clip keeps the source (and OnAudioFilterRead) running for the synthesiser
            _carrier = AudioClip.Create("EngineCarrier", rate, 1, rate, false);
            SetMode(_recorded != null ? EngineSound.Recorded : EngineSound.Synth);
        }

        /// <summary>
        /// Classic jeepneys: the recording; modern PUVs: the synthesised diesel; e-jeepneys: the electric motor.
        /// Without the recording in Resources the classic ones fall back to the synthesiser.
        /// </summary>
        public void SetMode(EngineSound mode)
        {
            if (mode == EngineSound.Recorded && _recorded == null) mode = EngineSound.Synth;
            bool wasPlaying = _src.isPlaying;
            Mode = mode;
            _electric = mode == EngineSound.Electric;
            _synthOn = mode == EngineSound.Synth || mode == EngineSound.Electric;
            var clip = mode == EngineSound.Recorded ? _recorded : _carrier;
            if (_src.clip != clip)
            {
                _src.Stop();
                _src.clip = clip;
                if (wasPlaying && _running) _src.Play();
            }
            _src.pitch = 1f;
            _src.volume = _synthOn ? 1f : 0f;
        }

        /// <summary>The recorded pull-away / rev / brake belong to the recorded (classic) engine only.</summary>
        public bool UsingRecording => Mode == EngineSound.Recorded;

        public bool Running => _running;

        public void Run(bool on)
        {
            _running = on;
            if (on) _paused = false;
            if (on)
            {
                _drive.Reset();
                _motor?.Reset();
                if (!_src.isPlaying) _src.Play();
            }
            else if (Mode == EngineSound.Recorded) _src.Stop();
        }

        /// <summary>The loop gets quiet for a while (the pull-away recording is playing over it).</summary>
        public void Duck(float seconds) { _duckT = seconds; }

        public void Pause(bool paused)
        {
            _paused = paused;
            if (paused)
            {
                _src.Pause();
                _duckT = 0f;
                _motor?.CancelSurge(); // no surge left to finish when the game comes back
            }
            else
            {
                // back from the pause screen: settle at idle-ish revs instead of resuming a held roar
                _throttle = 0f;
                _src.UnPause();
            }
        }
        public void Mute(bool mute) => _src.mute = mute;

        /// <summary>E-jeepney GAS tap: a short rise of the motor whine (the electric "rev").</summary>
        public void Surge()
        {
            if (_electric && _running && !_paused) _motor.Surge();
        }

        /// <summary>Called every frame with the jeepney's state.</summary>
        /// <summary>0..1: how hard the engine is working up a hill (Baguio climbs).</summary>
        public float Load;

        public void Drive(float dt, float speed, bool gas, bool brake)
        {
            bool accelerating = Mathf.Abs(speed) > Mathf.Abs(_lastSpeed) + 0.02f;
            _lastSpeed = speed;
            _drive.Tick(dt, speed, gas, brake, accelerating);
            _rpm = _drive.Rpm;
            _throttle = _drive.Throttle;
            if (Load > 0f && Mathf.Abs(speed) > 1f)
            {
                // labouring up a steep hill: heavy throttle, the revs sag
                _throttle = Mathf.Max(_throttle, 0.55f + 0.45f * Load);
                _rpm *= 1f - 0.14f * Load;
            }
            _volume = Mode == EngineSound.Silent ? 0f : Volume * (0.7f + 0.3f * _drive.Throttle);
            if (_electric)
            {
                // no gears: the whine follows road speed; GAS pulls harder, BRAKE while moving regenerates
                float v = Mathf.Abs(speed);
                _motor.TargetSpeed = ElectricMotorSynth.SpeedFraction(speed);
                _motor.TargetLoad = Mathf.Clamp01((gas ? (accelerating ? 1f : 0.55f) : 0.08f) + 0.5f * Load);
                _motor.TargetRegen = brake && v > 1f ? 1f : 0f;
                _volume = Volume * (0.8f + 0.2f * _motor.TargetLoad);
            }
            if (Mode == EngineSound.Recorded)
            {
                _src.pitch = SoundBank.RecordedEnginePitch(_drive.Rpm);
                // while the pull-away recording plays, the loop steps back so the engine isn't doubled
                _duckT -= dt;
                _duck = Mathf.MoveTowards(_duck, _duckT > 0.3f ? 0.15f : 1f, dt * (_duckT > 0.3f ? 8f : 2.5f));
                _src.volume = _running && !_paused ? _volume * _duck : 0f;
            }
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (_synth == null || !_synthOn) return; // recording (passes through) or silent
            if (_paused) { System.Array.Clear(data, 0, data.Length); _gain = 0f; return; } // fades back in on resume
            int frames = data.Length / channels;
            if (frames > _mono.Length) return; // never allocate on the audio thread
            if (_electric) _motor.Render(_mono, 0, frames);
            else
            {
                _synth.TargetRpm = _rpm;
                _synth.TargetThrottle = _throttle;
                _synth.Render(_mono, 0, frames);
            }
            float target = _running ? _volume : 0f;
            for (int i = 0; i < frames; i++)
            {
                _gain += (target - _gain) * 0.0008f; // ~25 ms fade in/out
                float v = _mono[i] * _gain;
                for (int c = 0; c < channels; c++) data[i * channels + c] = v;
            }
        }
    }
}
