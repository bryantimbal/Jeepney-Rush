using System;

namespace JeepneyRush.Logic.Audio
{
    /// <summary>
    /// Live electric-motor sound for the e-jeepneys (engine-free, runs on the audio thread):
    ///  • motor whine that rises smoothly with speed (no gears), brighter while pulling
    ///  • a low motor body hum and the reduction-gear tone under it
    ///  • an inverter shimmer on GAS, and a short surge when GAS is tapped (<see cref="Surge"/>)
    ///  • regen braking: the whine falls with a soft high hiss
    ///  • the low-speed warning hum real EVs play for people on the road (fades out by ~20 km/h)
    /// Same recipe as the approved sample sounds. Inputs are smoothed per sample, so the main
    /// thread can set them once a frame. Never allocates while rendering.
    /// </summary>
    public sealed class ElectricMotorSynth
    {
        /// <summary>Road speed that gives the top whine (m/s).</summary>
        public const float TopSpeed = 28f;
        /// <summary>The warning hum fades out at this fraction of <see cref="TopSpeed"/> (~20 km/h).</summary>
        public const float WarningUntil = 0.2f;
        public const float SurgeSeconds = 1.1f, SurgeRise = 0.18f;

        private readonly int _rate;
        private readonly float _dt;
        private double _phWhine, _phHum, _phInv, _phGear, _phRegen, _phWarn1, _phWarn2, _phWobble;
        private float _speed, _load, _regen, _noise, _surge;
        private uint _seed = 0x9E3779B9u;

        /// <summary>0..1: road speed / <see cref="TopSpeed"/>.</summary>
        public float TargetSpeed;
        /// <summary>0..1: how hard the motor pulls (GAS, hills).</summary>
        public float TargetLoad;
        /// <summary>0..1: braking while moving (regen).</summary>
        public float TargetRegen;

        private volatile int _surgeRequests;
        private int _surgeSeen;

        public ElectricMotorSynth(int sampleRate)
        {
            _rate = Math.Max(8000, sampleRate);
            _dt = 1f / _rate;
        }

        public static float SpeedFraction(float roadSpeed) => Math.Min(1f, Math.Abs(roadSpeed) / TopSpeed);

        /// <summary>GAS tapped: a quick rise of the whine that settles back (safe to call from the main thread).</summary>
        public void Surge() => _surgeRequests++;

        /// <summary>Drops a surge in progress (pause screen).</summary>
        public void CancelSurge() { _surgeSeen = _surgeRequests; _surge = 0f; }

        /// <summary>Clears the surge and smoothing (a new run).</summary>
        public void Reset()
        {
            _speed = _load = _regen = _surge = 0f;
            _surgeSeen = _surgeRequests;
        }

        public void Render(float[] buffer, int offset, int count)
        {
            if (_surgeSeen != _surgeRequests) { _surgeSeen = _surgeRequests; _surge = SurgeSeconds; } // seconds left
            const double Tau = Math.PI * 2;
            float ks = 1f - (float)Math.Exp(-_dt / 0.25f), kl = 1f - (float)Math.Exp(-_dt / 0.12f), kr = 1f - (float)Math.Exp(-_dt / 0.08f);
            float tSpeed = Clamp01(TargetSpeed), tLoad = Clamp01(TargetLoad), tRegen = Clamp01(TargetRegen);
            for (int i = 0; i < count; i++)
            {
                _speed += (tSpeed - _speed) * ks;
                _load += (tLoad - _load) * kl;
                _regen += (tRegen - _regen) * kr;
                // surge: shaped like a GAS tap (quick smooth rise, slower settle)
                float sg = 0f;
                if (_surge > 0f)
                {
                    float age = SurgeSeconds - _surge;
                    float e = age < SurgeRise ? age / SurgeRise : 1f - (age - SurgeRise) / (SurgeSeconds - SurgeRise);
                    sg = e * e * (3f - 2f * e);
                    _surge = Math.Max(0f, _surge - _dt);
                }
                float s = Math.Min(1f, _speed + 0.22f * sg);
                float load = Math.Min(1f, _load + 0.6f * sg);

                double f = 120.0 + 1700.0 * s;
                _phWhine += Tau * f * _dt; if (_phWhine > Tau * 1000) _phWhine -= Tau * 1000;
                _phHum += Tau * (55.0 + 40.0 * s) * _dt; if (_phHum > Tau) _phHum -= Tau;
                _phInv += Tau * (2600.0 + 900.0 * s) * _dt; if (_phInv > Tau) _phInv -= Tau;
                _phGear += Tau * f * 0.37 * _dt; if (_phGear > Tau) _phGear -= Tau;
                _phRegen += Tau * (1400.0 + 1800.0 * s) * _dt; if (_phRegen > Tau) _phRegen -= Tau;

                double whine = Math.Sin(_phWhine) * 0.55 + Math.Sin(2 * _phWhine) * 0.25 * load + Math.Sin(3.01 * _phWhine) * 0.12;
                double hum = Math.Sin(_phHum) * 0.35;
                double inv = Math.Sin(_phInv) * 0.06 * load;
                double gear = Math.Sin(_phGear) * 0.18;
                // low-passed road noise, more with speed
                _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
                float white = (_seed / 4294967295f) * 2f - 1f;
                _noise += (white - _noise) * 0.05f;
                double noise = _noise * 0.9 * (0.2 + s);
                double regen = Math.Sin(_phRegen) * 0.05 * _regen * s;
                // whine level: quiet when stopped, full when moving or pulling
                double motorLevel = Math.Min(1.0, 0.25 + s * 2.5 + load * 0.5);
                double v = (whine * 0.6 * motorLevel + hum * (0.4 + 0.6 * motorLevel) + inv + gear * motorLevel + regen) + noise;

                // pedestrian warning hum below ~20 km/h (two soft tones, gently pulsing)
                float warn = s < WarningUntil ? 1f - s / WarningUntil : 0f;
                if (warn > 0f)
                {
                    double rise = s / WarningUntil;
                    _phWarn1 += Tau * (220.0 + 30.0 * rise) * _dt; if (_phWarn1 > Tau * 100) _phWarn1 -= Tau * 100;
                    _phWarn2 += Tau * (330.0 + 45.0 * rise) * _dt; if (_phWarn2 > Tau) _phWarn2 -= Tau;
                    _phWobble += Tau * 3.0 * _dt; if (_phWobble > Tau) _phWobble -= Tau;
                    double tone = (Math.Sin(_phWarn1) * 0.5 + Math.Sin(_phWarn2) * 0.35 + Math.Sin(2 * _phWarn1) * 0.1) * (0.75 + 0.25 * Math.Sin(_phWobble));
                    v += tone * 0.22 * warn;
                }
                buffer[offset + i] = (float)Math.Max(-1.0, Math.Min(1.0, v * 0.55));
            }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : float.IsNaN(v) ? 0f : v;
    }
}
