using System.Collections.Generic;
using JeepneyRush.Logic;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Baguio mountain driving: hairpin warnings and judging, the downhill push (brake!), the
    /// engine labouring uphill, E-Jeepney regen on the way down, riders reacting to sudden
    /// braking, and the optional MINES VIEW viewpoint. Steering is untouched.
    /// </summary>
    public sealed partial class GameplaySession
    {
        private readonly List<Hairpin> _bends = new List<Hairpin>();
        private float _bendsUntil, _bendPeak, _climbSmokeT, _brakeReactT, _prevSpeedB, _climbSayT;
        private int _bendCombo;
        private bool _bendJudged = true, _downWarned, _regenShown, _viewpointDone;

        /// <summary>A hairpin around world distance w (blind: no oncoming traffic is added there).</summary>
        private bool BlindBendAt(float w)
        {
            if (RoadCurve.Shape == null) return false;
            foreach (var h in HairpinRules.Find(_env, RoadCurve.Shape, w - 35f, w + 35f)) return true;
            return false;
        }

        private void SetupBaguio()
        {
            _bends.Clear();
            _bendsUntil = 0f;
            _bendPeak = 0f;
            _bendCombo = 0;
            _bendJudged = true;
            _downWarned = _regenShown = _viewpointDone = false;
            _climbSmokeT = _brakeReactT = _climbSayT = 0f;
            _prevSpeedB = 0f;
            Services.UI.HideBendSign();
            Services.Audio.SetEngineLoad(0f);
            if (MountainCity.Has(_env)) _director.BlindBend = BlindBendAt;
        }

        /// <summary>Hill speed factor: the climb drags, the descent pushes unless you brake.</summary>
        private float HillTarget(float grade, float drag)
        {
            float boost = Environments.DownhillBoost(_env);
            if (boost <= 0f || _player.Braking) return HillRules.SpeedFactor(grade, drag);
            return HillRules.SpeedFactor(grade, drag, boost);
        }

        /// <summary>Extra diesel / battery used on a climb (on top of the normal burn).</summary>
        private void BurnHill(float dz)
        {
            float f = HillRules.FuelFactor(RoadCurve.PlayerGrade, Environments.UphillDrag(_env));
            if (f > 1f && dz > 0f) _fuel.Burn(dz * (f - 1f), _player.GasHeld, 0f);
        }

        private void TickBaguio(float dt, float grade)
        {
            if (!MountainCity.Has(_env) || _dying || RoadCurve.Shape == null) { _prevSpeedB = _speed; return; }
            float dist = _score.Distance, v = Mathf.Max(0f, _speed);
            float baseV = _difficulty.BaseSpeed * _jamCap;

            // ---- engine strain + smoke on the climbs
            float load = Mathf.Clamp01((grade - 0.03f) / 0.1f) * (v > 1f ? 1f : 0f);
            Services.Audio.SetEngineLoad(load);
            if (load > 0.3f && (_climbSmokeT -= dt) <= 0f)
            {
                _climbSmokeT = Mathf.Lerp(0.6f, 0.25f, load);
                _fx.ClimbPuff(_player.transform.position, v, load);
            }
            if (load > 0.8f && _passengers.Route.Count > 0 && (_climbSayT -= dt) <= 0f)
            {
                _climbSayT = 25f;
                if (_rng.Chance(0.5)) Services.UI.Say(Lines.Pick(Lines.Climb, _rng), _passengers.RiderHead());
            }
            if (_climbSayT > 0f && load <= 0.8f) _climbSayT -= dt;

            // ---- downhill: the jeepney runs away unless you brake; the E-Jeepney charges while braking
            if (grade < HillRules.DownWarnGrade && !_downWarned && v > 2f)
            {
                _downWarned = true;
                Services.UI.Float("PABABA · PRENO!", UIManager.FloatKind.Info);
                if (_passengers.Route.Count > 0 && _rng.Chance(0.4)) Services.UI.Say(Lines.Pick(Lines.Downhill, _rng), _passengers.RiderHead());
            }
            else if (grade > -0.02f) { _downWarned = false; _regenShown = false; }
            if (_energy.Battery && _player.Braking && grade < -0.02f && v > 1f)
            {
                _fuel.Add(v * dt * _cfg.fuelPerMetre * HillRules.RegenShare);
                if (!_regenShown) { _regenShown = true; Services.UI.Float("REGEN · NAG-CHA-CHARGE", UIManager.FloatKind.Good); }
            }

            // ---- riders feel a sudden hard brake from speed (not easing into a PARA stop)
            float decel = (_prevSpeedB - _speed) / Mathf.Max(1e-3f, dt);
            if (_brakeReactT > 0f) _brakeReactT -= dt;
            if (decel > _cfg.brakeDecel * 0.8f && _prevSpeedB > baseV * 0.6f && _inZone == null && _stationZone == null
                && _passengers.Route.Count > 0 && _brakeReactT <= 0f)
            {
                _brakeReactT = 14f;
                Services.UI.Say(Lines.Pick(Lines.LateBrake, _rng), _passengers.RiderHead(), true);
                _camera.AddShake(0.05f);
            }
            _prevSpeedB = _speed;

            // ---- hairpins: warn ahead, judge at the apex
            if (dist + HairpinRules.WarnAhead + 60f > _bendsUntil)
            {
                float from = Mathf.Max(dist, _bendsUntil);
                _bendsUntil = from + 600f;
                foreach (var h in HairpinRules.Find(_env, RoadCurve.Shape, from, _bendsUntil))
                    if (_bends.Count == 0 || h.At > _bends[_bends.Count - 1].At + 1f) _bends.Add(h);
            }
            while (_bends.Count > 0 && _bends[0].At < dist - 5f && _bendJudged) _bends.RemoveAt(0);
            if (_bends.Count == 0) { Services.UI.HideBendSign(); return; }
            var next = _bends[0];
            float ahead = next.At - dist;
            if (ahead > HairpinRules.WarnAhead) { Services.UI.HideBendSign(); return; }
            if (_bendJudged) { _bendJudged = false; _bendPeak = 0f; }
            bool tooFast = HairpinRules.TooFast(v, baseV, next);
            int safeKmh = Mathf.Max(10, Mathf.RoundToInt(Speedometer.Kmh(baseV * next.SafeFactor) / 5f) * 5);
            Services.UI.SetBendSign(next.Dir, safeKmh, tooFast);
            if (ahead < 20f) _bendPeak = Mathf.Max(_bendPeak, v); // the speed you carry into the corner
            if (ahead <= 0f)
            {
                _bendJudged = true;
                _bends.RemoveAt(0);
                Services.UI.HideBendSign();
                JudgeBend(next, HairpinRules.TooFast(_bendPeak, baseV, next));
            }
        }

        private void JudgeBend(Hairpin h, bool tooFast)
        {
            if (tooFast)
            {
                // swung wide: scrape along the rail, riders thrown about. Never a crash.
                _bendCombo = 0;
                _player.Slide(-h.Dir);
                _player.Bump(0.18f);
                _camera.AddShake(0.22f);
                Haptics.Pulse(30);
                Services.Audio.Play(Logic.Audio.Sfx.BrakeSqueal, 0.9f);
                Services.Audio.Play(Logic.Audio.Sfx.Bump, 0.6f, 0.8f);
                _fx.Scrape(_player.transform.position, -h.Dir);
                Rate(RatingEvent.BendFast);
                Services.UI.Float("SOBRANG BILIS SA LIKO!", UIManager.FloatKind.Bad);
                if (_passengers.Route.Count > 0) Services.UI.Say(Lines.Pick(Lines.BendFast, _rng), _passengers.RiderHead(), true);
                return;
            }
            _bendCombo++;
            _score.AddScore(HairpinRules.SmoothScore);
            Rate(RatingEvent.Smooth);
            Services.UI.Float($"SMOOTH NA LIKO +{HairpinRules.SmoothScore}", UIManager.FloatKind.Good);
            if (_bendCombo % HairpinRules.ComboEvery == 0)
            {
                int bonus = HairpinRules.SmoothScore * _bendCombo / HairpinRules.ComboEvery;
                _score.AddScore(bonus);
                Services.UI.Float($"LIKO COMBO x{_bendCombo}! +{bonus}", UIManager.FloatKind.Big);
                Services.Audio.Play(Logic.Audio.Sfx.ComboUp, 0.8f);
            }
            if (_passengers.Route.Count > 0 && _rng.Chance(HairpinRules.TipChance))
            {
                _score.AddCoins(HairpinRules.TipCoins);
                Services.UI.Float($"TIP +{HairpinRules.TipCoins} PISO", UIManager.FloatKind.Good);
                Services.Audio.PlayCoin(1.1f);
                Services.UI.Say(Lines.Pick(Lines.BendSmooth, _rng), _passengers.RiderHead());
            }
        }

        /// <summary>Stopped at the MINES VIEW lay-by: tourists board, and the run may earn its postcard.</summary>
        private void ViewpointServed(PassengerStopView stop, PickupResult r)
        {
            if (_viewpointDone || r.Boarded <= 0) return;
            _viewpointDone = true;
            Services.UI.Say(Lines.Pick(Lines.Viewpoint, _rng), _passengers.RiderHead());
            if (_runPostcard < 0)
            {
                _runPostcard = Album.Card(EnvironmentKind.Baguio, MinesViewCard);
                _director.PostcardBudget = 0; // one postcard per run
                _fx.Confetti(_player.transform.position + new Vector3(0, 2.5f, -2f), 30);
                Services.Audio.Play(Logic.Audio.Sfx.CoinRush, 0.9f, 1.1f);
                Services.UI.Float($"POSTCARD: {Album.Name(_runPostcard).ToUpperInvariant()}!", UIManager.FloatKind.Big);
            }
            else
            {
                _score.AddCoins(ViewpointBonus);
                Services.UI.Float($"TURISTA BONUS +{ViewpointBonus}", UIManager.FloatKind.Good);
            }
        }

        /// <summary>The Mines View card in the Baguio album page.</summary>
        public const int MinesViewCard = 2;
        public const int ViewpointBonus = 10;
    }
}
