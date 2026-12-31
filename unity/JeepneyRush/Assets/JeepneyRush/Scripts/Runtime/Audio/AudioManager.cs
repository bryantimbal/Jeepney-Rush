using JeepneyRush.Logic;
using System;
using System.Collections;
using System.Collections.Generic;
using JeepneyRush.Logic.Audio;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Music (menu/run loops with crossfade), pooled SFX voices and the speed-following
    /// diesel engine. All clips are synthesised from code at load (original audio).
    /// Music and SFX have independent toggles persisted in the save.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        /// <summary>The horn fitted in the talyer (set when a run starts / in the garage preview).</summary>
        public Sfx HornSfx = Sfx.Horn;

        private readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        private AudioClip _menuMusic, _engine, _rain, _soundTrip;
        private bool _soundTripOn;
        private float _speed, _musicLevel = 0.55f;
        private bool _fading;
        private readonly AudioClip[] _runMusicByRoute = new AudioClip[JeepneyRush.Logic.Environments.All.Length];
        private AudioClip _runMusic => _radio == JeepneyRush.Logic.Radio.Folk ? FolkClip()
            : _radio > 0 && _radioClips[_radio] != null ? _radioClips[_radio]
            : _soundTripOn && _soundTrip != null ? _soundTrip : _runMusicByRoute[Mathf.Clamp(_route, 0, _runMusicByRoute.Length - 1)];
        private readonly AudioClip[] _radioClips = new AudioClip[JeepneyRush.Logic.Radio.Stations];
        private int _radio;

        /// <summary>Jeepney radio: switch station (0 = the route's music); crossfades during a run.</summary>
        public void SetRadio(int station, bool playNow)
        {
            _radio = Mathf.Clamp(station, 0, JeepneyRush.Logic.Radio.Stations - 1);
            if (playNow) PlayMusic(_wantRunMusic ?? true);
        }
        public int RadioStation => _radio;

        /// <summary>"Sariling tugtog": the game plays no music so the player's own music app keeps playing.</summary>
        public bool OwnMusic => JeepneyRush.Logic.Radio.Silent(_radio);

        // ---- folk remix playlist (Resources/Music, streamed; procedural OPM station if the clips are missing)
        private AudioClip[] _folkClips;
        private int _folkTrack, _folkVersion;

        /// <summary>"NOW PLAYING" text of the folk track that just started (empty when none).</summary>
        public string FolkNowPlaying { get; private set; } = "";
        /// <summary>Changes every time a new folk track starts (the HUD shows <see cref="FolkNowPlaying"/>).</summary>
        public int FolkVersion => _folkVersion;

        private void LoadFolk()
        {
            var tracks = JeepneyRush.Logic.Radio.FolkTracks;
            _folkClips = new AudioClip[tracks.Length];
            for (int i = 0; i < tracks.Length; i++) _folkClips[i] = Resources.Load<AudioClip>("Music/" + tracks[i].Resource);
        }

        private bool IsFolk(AudioClip c)
        {
            if (c == null || _folkClips == null) return false;
            foreach (var f in _folkClips) if (f == c) return true;
            return false;
        }

        private AudioClip FolkClip()
        {
            if (_folkClips == null) return _radioClips[1];
            for (int k = 0; k < _folkClips.Length; k++)
            {
                int i = (_folkTrack + k) % _folkClips.Length;
                if (_folkClips[i] != null) { _folkTrack = i; return _folkClips[i]; }
            }
            return _radioClips[1]; // no remix clips in the build: the OPM station's original music instead
        }

        private void AnnounceFolk(AudioClip clip)
        {
            if (!IsFolk(clip)) return;
            FolkNowPlaying = JeepneyRush.Logic.Radio.NowPlaying(JeepneyRush.Logic.Radio.FolkTracks[_folkTrack]);
            _folkVersion++;
        }
        private int _route;
        private AudioSource _musicA, _musicB, _engineSrc, _rainSrc;
        private EngineAudio _engineAudio;
        private float _rainTarget;
        private Coroutine _fade;
        private readonly List<AudioSource> _voices = new List<AudioSource>();
        private int _nextVoice;
        private bool _musicOn = true, _sfxOn = true;
        private bool? _wantRunMusic;
        public bool Loaded { get; private set; }

        private void Awake()
        {
            _musicA = NewSource("MusicA", true);
            _musicB = NewSource("MusicB", true);
            _engineSrc = NewSource("EngineLegacy", true); // unused: kept so old references stay valid
            var engGo = new GameObject("Engine");
            engGo.transform.SetParent(transform, false);
            engGo.AddComponent<AudioSource>();
            _engineAudio = engGo.AddComponent<EngineAudio>();
            _rainSrc = NewSource("Rain", true);
            for (int i = 0; i < 10; i++) _voices.Add(NewSource("Voice" + i, false));
            // coin sounds are played by the session with the combo pitch (PlayCoin)
            GameEvents.Landed += () => Play(Sfx.Land, 0.8f);
            GameEvents.LaneChanged += _ => Play(Sfx.Lane, 0.6f);
            GameEvents.Braked += () => { Play(Sfx.Brake, 0.7f); CutPullAway(); };
            GameEvents.Honked += () => Play(HornSfx);
            GameEvents.Hit += (_, __) => Play(Sfx.Crash);
            GameEvents.PassengersServed += r =>
            {
                if (r.Alighted > 0) Play(Sfx.Deliver);
                if (r.Boarded > 0) Play(Sfx.Pickup);
                else if (r.Full) Play(Sfx.Full);
            };
            GameEvents.RunEnded += r => Play(r.NewBestScore ? Sfx.NewBest : Sfx.GameOver);
            GameEvents.PowerUpCollected += k => Play(k == JeepneyRush.Logic.PowerUpKind.Turbo ? Sfx.Turbo : Sfx.PowerUp);
            GameEvents.PassengersMissed += _ => Play(Sfx.Miss);
            GameEvents.ShieldBlocked += () => Play(Sfx.Shield);
            GameEvents.StateChanged += OnState;
        }

        private AudioSource NewSource(string n, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.ignoreListenerPause = false;
            return s;
        }

        private static AudioClip Clip(string name, float[] data, bool loop = false)
        {
            var c = AudioClip.Create(name, data.Length, 1, Synth.Rate, false);
            c.SetData(data, 0);
            return c;
        }

        /// <summary>Synthesises every clip, yielding between items (drives the splash progress bar).</summary>
        public IEnumerator LoadRoutine(Action<float> progress)
        {
            if (Loaded) { progress?.Invoke(1); yield break; }
            var all = new List<Sfx>(SoundBank.AllSfx);
            int total = all.Count + 9, done = 0;
            foreach (var s in all)
            {
                _clips[s] = Clip(s.ToString(), SoundBank.Make(s));
                string rec = SoundBank.RecordingFor(s);
                var recorded = rec != null ? Resources.Load<AudioClip>(rec) : null;
                if (recorded != null) _recClips[s] = recorded; // used by the classic (recorded) jeepneys only
                progress?.Invoke(++done / (float)total);
                yield return null;
            }
            _engine = Clip("Engine", SoundBank.EngineLoop(), true);
            _rain = Clip("Rain", SoundBank.RainLoop(), true);
            progress?.Invoke(++done / (float)total);
            yield return null;
            _menuMusic = Clip("MenuMusic", MusicComposer.RenderMenu(), true);
            progress?.Invoke(++done / (float)total);
            yield return null;
            _soundTrip = Clip("PatokSoundTrip", MusicComposer.RenderSoundTrip(), true);
            progress?.Invoke(++done / (float)total);
            yield return null;
            // radio stations (original music)
            _radioClips[1] = Clip("RadioOpm", MusicComposer.RenderOpm(), true);
            progress?.Invoke(++done / (float)total);
            yield return null;
            _radioClips[2] = Clip("RadioJams", MusicComposer.RenderJams(), true);
            progress?.Invoke(++done / (float)total);
            yield return null;
            _radioClips[3] = Clip("RadioNews", MusicComposer.RenderNewsBed(), true);
            LoadFolk();
            progress?.Invoke(++done / (float)total);
            yield return null;
            for (int e = 0; e < _runMusicByRoute.Length; e++)
            {
                _runMusicByRoute[e] = Clip("RunMusic" + e, MusicComposer.RenderRun((JeepneyRush.Logic.EnvironmentKind)e), true);
                progress?.Invoke(++done / (float)total);
                yield return null;
            }
            progress?.Invoke(1);
            Loaded = true;
            if (Services.Save != null && Services.Save.Data != null)
                _radio = Mathf.Clamp(Services.Save.Data.radioStation, 0, JeepneyRush.Logic.Radio.Stations - 1);
            ApplySettings();
            if (_wantRunMusic.HasValue) PlayMusic(_wantRunMusic.Value);
        }

        /// <summary>Synchronous load used when the game starts directly in a gameplay scene (editor).</summary>
        public void EnsureLoaded()
        {
            if (Loaded) return;
            var it = LoadRoutine(null);
            while (it.MoveNext()) { }
        }

        public void ApplySettings()
        {
            var d = Services.Save != null ? Services.Save.Data : null;
            _musicOn = d == null || d.music;
            _sfxOn = d == null || d.sfx;
            _musicA.mute = _musicB.mute = !_musicOn;
            _engineSrc.mute = !_sfxOn;
            if (_engineAudio != null) _engineAudio.Mute(!_sfxOn);
            _rainSrc.mute = !_sfxOn;
            foreach (var v in _voices) v.mute = !_sfxOn;
        }

        private void OnState(GameState from, GameState to)
        {
            switch (to)
            {
                case GameState.MainMenu: PlayMusic(false); StopEngine(); SetRain(0); break;
                case GameState.Intro: PlayMusic(true); StopEngine(); SilenceRevs(); SetRain(0); break; // terminal scene: no engine or revs (the honk and roof slap still play)
                case GameState.Starting:
                case GameState.Playing:
                    PlayMusic(true);
                    StartEngine();
                    break;
                case GameState.Paused: _engineAudio.Pause(true); SilenceRevs(); _rainSrc.Pause(); break;
                case GameState.GameOver: StopEngine(); SetRain(0); break;
            }
            if (from == GameState.Paused) { if (to == GameState.Playing || to == GameState.Starting) _engineAudio.Pause(false); _rainSrc.UnPause(); } // (other screens stop the engine; starting it again clears the pause)
        }

        // ------------------------------------------------------------------ music
        /// <summary>Selects the run music for a route (each route has its own arrangement).</summary>
        public void SetRoute(JeepneyRush.Logic.EnvironmentKind env) => _route = (int)env;

        /// <summary>
        /// Patok jeepneys: the run music becomes the loud "sound trip" coming from the jeepney's
        /// own speakers. It gets louder as you speed up and drops back when you stop at a PARA.
        /// </summary>
        public void SetSoundTrip(bool on) => _soundTripOn = on;

        /// <summary>True while the sound trip is what's playing.</summary>
        public bool SoundTripPlaying => _soundTrip != null && _musicA != null && _musicA.clip == _soundTrip && _musicA.isPlaying && _musicOn;

        /// <summary>Kick-drum pulse of the sound trip (1 on the beat, decaying to 0): drives the bass bounce.</summary>
        public float SoundTripPulse
        {
            get
            {
                if (!SoundTripPlaying) return 0f;
                float beats = _musicA.time * MusicComposer.SoundTripBpm / 60f;
                return Mathf.Exp(-(beats - Mathf.Floor(beats)) * 7f);
            }
        }

        /// <summary>Beat counter of the sound trip (for the disco lights), -1 when it isn't playing.</summary>
        public int SoundTripBeat => SoundTripPlaying ? Mathf.FloorToInt(_musicA.time * MusicComposer.SoundTripBpm / 60f) : -1;

        public void PlayMusic(bool run)
        {
            _wantRunMusic = run; // remembered so music starts as soon as loading finishes
            if (OwnMusic) { FadeOutMusic(); return; } // sariling tugtog: leave the air to the player's own music app
            var clip = run ? _runMusic : _menuMusic;
            if (clip == null) return;
            if (_musicA.clip == clip && _musicA.isPlaying) return;
            // crossfade: B becomes the new A
            (_musicA, _musicB) = (_musicB, _musicA);
            _musicA.clip = clip;
            _musicA.loop = !IsFolk(clip); // folk remixes play as a playlist, one after another
            _musicA.volume = 0f;
            _musicA.Play();
            AnnounceFolk(clip);
            if (_fade != null) StopCoroutine(_fade);
            _musicLevel = clip == _soundTrip ? 0.7f : 0.55f;
            _fade = StartCoroutine(Fade());
        }

        private void FadeOutMusic()
        {
            if (!_musicA.isPlaying && !_musicB.isPlaying) return;
            (_musicA, _musicB) = (_musicB, _musicA);
            _musicA.Stop();
            _musicA.clip = null;
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(Fade());
        }

        private IEnumerator Fade()
        {
            float t = 0;
            _fading = true;
            float startB = _musicB.volume;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.8f;
                _musicA.volume = Mathf.Lerp(0, _musicLevel, t);
                _musicB.volume = Mathf.Lerp(startB, 0, t);
                yield return null;
            }
            _musicB.Stop();
            _fading = false;
        }

        // ------------------------------------------------------------------ engine
        /// <summary>Starts the live jeepney engine (diesel synth, or your recording if provided).</summary>
        /// <summary>Engine loudness for the current jeepney (1 = old diesel; modern PUVs are quieter, electric nearly silent).</summary>
        /// <summary>Classic: recordings; modern PUV: the original synthesised sounds; E-Jeepney: silent motor.</summary>
        public void SetEngineSound(EngineSound mode) { if (_engineAudio != null) _engineAudio.SetMode(mode); }

        public void SetEngineLoudness(float factor) { if (_engineAudio != null) _engineAudio.Volume = 0.9f * Mathf.Clamp01(factor); }

        public void StartEngine() { if (_engineAudio != null && !_engineAudio.Running) _engineAudio.Run(true); }

        public void StopEngine() { if (_engineAudio != null) _engineAudio.Run(false); if (_pullSrc != null) _pullSrc.Stop(); if (_revSrc != null) _revSrc.Stop(); }

        /// <summary>
        /// Feeds the engine: road speed (m/s) and pedals. Revs follow a 5-speed manual
        /// gearbox, so pulling away gives the rising "rrRRAA" with a drop at every gear change.
        /// </summary>
        /// <summary>0..1: the engine labours up a steep climb (lower revs, heavier throttle).</summary>
        public void SetEngineLoad(float load) { if (_engineAudio != null) _engineAudio.Load = Mathf.Clamp01(load); }

        /// <summary>Manual transmission: the gear the engine sound uses (-1 automatic, 0 neutral, 1..5).</summary>
        /// <summary>The gearbox the engine sound runs (the cockpit gear stick follows its shifts with the automatic).</summary>
        public Logic.Audio.JeepneyDrivetrain Drivetrain => _engineAudio != null ? _engineAudio.Drivetrain : null;

        public void SetManualGear(int gear) { if (_engineAudio != null) _engineAudio.Drivetrain.ManualGear = gear; }

        public void UpdateEngine(float speed, bool gas, bool braking)
        {
            _speed = speed;
            if (_engineAudio == null || !_engineAudio.Running || !Driving) return; // frozen on the pause screen
            _engineAudio.Drive(Time.deltaTime, speed, gas, braking);
        }

        private AudioSource _pullSrc;
        private Coroutine _pullFade;

        /// <summary>GAS from a standstill: the recorded pull-away (falls back to the rev).</summary>
        public void PullAway()
        {
            if (!Driving) return;
            var clip = _engineAudio != null ? _engineAudio.RecordedStart : null;
            if (clip == null || !_sfxOn || !_engineAudio.UsingRecording) { Rev(); return; } // modern: the synth revs by itself; electric: the motor surges
            if (_pullSrc == null) _pullSrc = NewSource("PullAway", false);
            if (_pullFade != null) { StopCoroutine(_pullFade); _pullFade = null; }
            _pullSrc.clip = clip;
            _pullSrc.volume = 0.85f * Mathf.Clamp01(_engineAudio.Volume / 0.9f); // modern / electric jeeps are quieter
            _pullSrc.Play();
            _engineAudio.Duck(clip.length);
        }

        /// <summary>BRAKE during the pull-away: it fades out quickly and the engine loop comes back.</summary>
        private void CutPullAway()
        {
            if (_pullSrc == null || !_pullSrc.isPlaying || _pullFade != null) return;
            _engineAudio?.Duck(0f);
            _pullFade = StartCoroutine(FadePullAway());
        }

        private IEnumerator FadePullAway()
        {
            float v0 = _pullSrc.volume;
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                _pullSrc.volume = Mathf.Lerp(v0, 0f, t / 0.3f);
                yield return null;
            }
            _pullSrc.Stop();
            _pullFade = null;
        }

        /// <summary>The revs' own source (not a shared SFX voice), so pausing can cut just them.</summary>
        private AudioSource _revSrc;

        /// <summary>Revs only while actually driving (never on the pause screen or in the terminal scene).</summary>
        private static bool Driving => Services.Game == null || Services.Game.State == GameState.Playing || Services.Game.State == GameState.Starting;

        /// <summary>Cuts a rev or pull-away that is still sounding (pause, terminal scene).</summary>
        private void SilenceRevs()
        {
            if (_revSrc != null) _revSrc.Stop();
            if (_pullFade != null) { StopCoroutine(_pullFade); _pullFade = null; }
            if (_pullSrc != null) _pullSrc.Stop();
            _engineAudio?.Duck(0f);
        }

        /// <summary>Stepping on the accelerator: the engine itself revs; a recorded rev is layered on top if provided.</summary>
        public void Rev()
        {
            if (!Driving) return;
            if (_engineAudio != null && _engineAudio.Mode == EngineSound.Electric) { _engineAudio.Surge(); return; } // e-jeepneys: the motor whine surges
            if (_engineAudio != null && _engineAudio.UsingRecording && _engineAudio.RecordedRev != null && _sfxOn)
            {
                if (_revSrc == null) _revSrc = NewSource("Rev", false);
                var v = _revSrc;
                v.pitch = 1f;
                v.PlayOneShot(_engineAudio.RecordedRev, 0.6f * Mathf.Clamp01(_engineAudio.Volume / 0.9f)); // modern / electric jeeps are quieter
            }
        }

        // ------------------------------------------------------------------ weather
        /// <summary>Rain loop volume 0..1 (faded smoothly).</summary>
        public void SetRain(float volume)
        {
            _rainTarget = Mathf.Clamp01(volume);
            if (_rainTarget > 0 && _rain != null && !_rainSrc.isPlaying) { _rainSrc.clip = _rain; _rainSrc.volume = 0; _rainSrc.Play(); }
        }

        private void Update()
        {
            if (_rainSrc == null) return;
            // sound trip: louder at speed, quieter while stopped at a PARA stop
            if (!_fading && _musicA != null && _musicA.clip == _soundTrip && _soundTrip != null)
            {
                float target = Mathf.Lerp(0.5f, 0.95f, Mathf.Clamp01(_speed / 14f));
                _musicA.volume = Mathf.MoveTowards(_musicA.volume, target, Time.unscaledDeltaTime * 0.6f);
            }
            // folk playlist: when a remix ends, the next one starts
            if (!_fading && _musicA != null && !_musicA.loop && _musicA.clip != null && !_musicA.isPlaying && !AudioListener.pause
                && _wantRunMusic == true && _radio == JeepneyRush.Logic.Radio.Folk && IsFolk(_musicA.clip))
            {
                _folkTrack = JeepneyRush.Logic.Radio.NextTrack(_folkTrack, _folkClips.Length);
                _musicA.clip = null; // so PlayMusic doesn't think it is already playing
                PlayMusic(true);
            }
            _rainSrc.volume = Mathf.MoveTowards(_rainSrc.volume, _rainTarget * 0.55f, Time.unscaledDeltaTime * 0.4f);
            if (_rainTarget <= 0 && _rainSrc.isPlaying && _rainSrc.volume <= 0.001f) _rainSrc.Stop();
        }

        /// <summary>Thunder a moment after the lightning flash (sound is slower than light).</summary>
        public void Thunder(float delay) => StartCoroutine(PlayLater(Sfx.Thunder, delay, UnityEngine.Random.Range(0.8f, 1f)));

        private IEnumerator PlayLater(Sfx s, float delay, float volume)
        {
            yield return new WaitForSeconds(delay);
            Play(s, volume, UnityEngine.Random.Range(0.85f, 1.1f));
        }

        // ------------------------------------------------------------------ sfx
        private readonly Dictionary<Sfx, AudioClip> _recClips = new Dictionary<Sfx, AudioClip>();

        public void Play(Sfx s, float volume = 1f, float pitch = 1f)
        {
            if (!_sfxOn || !_clips.TryGetValue(s, out var clip)) return;
            if (s == Sfx.Sputter && _engineAudio != null && (_engineAudio.Mode == EngineSound.Silent || _engineAudio.Mode == EngineSound.Electric)) return; // an electric motor doesn't cough
            if (_engineAudio != null && _engineAudio.UsingRecording && _recClips.TryGetValue(s, out var rec)) clip = rec;
            var v = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Count;
            v.pitch = pitch;
            v.PlayOneShot(clip, volume);
        }

        /// <summary>Coin blip whose pitch rises with the coin combo – satisfying on long trails.</summary>
        public void PlayCoin(float pitch) => Play(Sfx.Coin, 0.7f, Mathf.Clamp(pitch, 0.5f, 2.2f));

        public void Click() => Play(Sfx.Click, 0.6f);

        private void OnApplicationPause(bool paused) => AudioListener.pause = paused;
    }
}
