using JeepneyRush.Logic;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Pasada Fever: good driving fills the meter; full = 8 s of double fares and coins with the
    /// sound trip blasting, a glowing screen edge, speed lines, confetti and coin bursts. Steering
    /// and speed are never touched.
    /// </summary>
    public sealed partial class GameplaySession
    {
        private readonly FeverMeter _fever = new FeverMeter();
        private bool _feverSoundTrip;
        private float _feverFxT;

        private void SetupFever()
        {
            _fever.Reset();
            _feverFxT = 0f;
            _feverSoundTrip = JeepneyCatalog.Get(RunJeepney).SoundSystem && Services.Save.Data.soundTrip;
            Services.UI.HideFever();
        }

        private void Fever(FeverSource s)
        {
            if (_dying) return;
            if (!_fever.Add(s)) return;
            // full meter: PASADA FEVER!
            Services.UI.Float("PASADA FEVER!", UIManager.FloatKind.Big);
            Services.UI.Float("x2 PAMASAHE · x2 COINS", UIManager.FloatKind.Info);
            Services.Audio.SetSoundTrip(true);
            Services.Audio.Play(Logic.Audio.Sfx.ComboUp, 1f, 1.2f);
            Services.Audio.Play(Logic.Audio.Sfx.CoinRush, 0.8f);
            _fx.Confetti(_player.transform.position + new Vector3(0, 3f, 2f), 60);
            _fx.CoinRush(_player.transform.position + Vector3.up * 2f);
            _camera.Kick(3f);
            Haptics.Pulse(30);
            if (_rng.Chance(0.6)) Services.UI.Say(Lines.Pick(Lines.Fever, _rng), _passengers.RiderHead(), false, 2f);
        }

        private void TickFever(float dt)
        {
            if (_fever.Active)
            {
                _feverFxT -= dt;
                if (_feverFxT <= 0f)
                {
                    _feverFxT = 0.45f;
                    var p = _player.transform.position;
                    // along the road edges and over the jeepney, never in the road ahead
                    float side = _rng.Chance(0.5) ? -1f : 1f;
                    _fx.Confetti(p + new Vector3(side * Random.Range(4.5f, 6.5f), 3.5f, Random.Range(2f, 10f)), 14);
                    if (_rng.Chance(0.4)) _fx.CoinRush(p + new Vector3(0f, 3.2f, -1.5f));
                }
                _fx.FeverLines(_player.transform.position, Mathf.Max(6f, _speed), dt);
            }
            if (_fever.Tick(dt))
            {
                Services.Audio.SetSoundTrip(_feverSoundTrip);
                Services.UI.Float("TAPOS ANG FEVER · ULIT TAYO!", UIManager.FloatKind.Info);
            }
            Services.UI.SetFever(_fever.Value, _fever.Active, _fever.TimeLeft);
        }

        /// <summary>The run ends (or restarts): the sound trip goes back to the jeepney's own setting.</summary>
        private void EndFever()
        {
            if (_fever.Active) Services.Audio.SetSoundTrip(_feverSoundTrip);
            _fever.Reset();
            Services.UI.HideFever();
        }
    }
}
