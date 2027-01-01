using JeepneyRush.Logic;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Agawan ng pasahero: a rival jeepney races you to a PARA stop (multi-lane city routes).
    /// It drives at a steady pace in the curb lane and never brakes in front of you. Get to the
    /// stop and pick up the riders first: "NAUNA KA!" (bonus coins, fever). If its front rolls into
    /// the stop zone first, the riders hop into it: "INAGAW!". Bumping into it ends the race.
    /// </summary>
    public sealed partial class GameplaySession
    {
        private PassengerStop _raceStop;
        private Hazard _rival;
        private float _raceFrom;
        private int _raceLastId = -1, _raceWins;
        private float _raceTauntT;

        private void SetupAgawan()
        {
            _raceStop = null; _rival = null; _raceLastId = -1; _raceWins = 0;
            if (_director != null) _director.RivalsEnabled = !_walkOn;
            Services.UI.HideRace();
        }

        private string RivalName => _raceStop != null && _raceStop.Rival >= 0 ? RivalRules.Names[_raceStop.Rival % RivalRules.Names.Length] : "RIVAL";
        private float RivalFront => _score.Distance - _rival.LogicZ + _rival.Def.HalfLength;
        private Vector3 RivalHead() => _rival != null ? _rival.transform.position + new Vector3(0, _rival.Def.Height + 0.9f, 0) : Vector3.zero;

        private void TickAgawan(float dt)
        {
            if (_raceStop == null) { FindRace(); if (_raceStop == null) return; }
            if (_rival == null || !_rival.gameObject.activeInHierarchy || _rival.Kind != HazardKind.RivalJeepney) { EndRace(); return; }
            var stop = _raceStop;
            float zoneStart = stop.At - _cfg.stopZoneLength / 2f;
            float me = _score.Distance + _cfg.playerHalfLength, them = RivalFront;
            var view = FindStopView(stop);
            if (_rival.Hit) // bumped: it limps off, the riders are still there for you
            {
                Services.UI.Float($"TALSIK SI {RivalName}!", UIManager.FloatKind.Info);
                EndRace();
                return;
            }
            if (view != null && view.Done) { EndRace(); return; } // served (the win is handled in ServeStop)
            if (stop.Resolved && view == null) { EndRace(); return; }
            // the rival's front reaches the stop zone first, and you're not sitting in it
            bool meInZone = me > zoneStart && _score.Distance - _cfg.playerHalfLength < stop.At + _cfg.stopZoneLength / 2f && _player.Lanes.Lane == stop.Lane;
            if (them >= zoneStart + 1f && !meInZone && view != null)
            {
                RaceLost(view);
                return;
            }
            _raceTauntT -= dt;
            if (_raceTauntT <= 0f && them - me > 4f && them - me < 40f)
            {
                _raceTauntT = 6f;
                Services.UI.Say(Lines.Pick(RivalRules.Taunts, _rng), RivalHead, false, 1.8f);
            }
            float span = Mathf.Max(1f, zoneStart - _raceFrom);
            Services.UI.SetRace(RivalName, stop.Name, Mathf.Max(0, stop.Waiting), zoneStart - me, (me - _raceFrom) / span, (them - _raceFrom) / span, me > them, RivalHead);
        }

        private void FindRace()
        {
            Hazard rival = null;
            foreach (var h in _traffic.Active) if (h.Kind == HazardKind.RivalJeepney && !h.Hit && h.LogicZ < 0f) { rival = h; break; }
            if (rival == null) return;
            foreach (var s in _passengers.Route.Stops)
            {
                if (s.Id <= _raceLastId || s.Rival < 0 || !s.RivalDone || s.Resolved) continue;
                _raceStop = s;
                _raceLastId = s.Id;
                break;
            }
            if (_raceStop == null) return;
            _rival = rival;
            _raceFrom = _score.Distance + _cfg.playerHalfLength;
            _raceTauntT = 2.5f;
            Services.UI.Float("AGAWAN NG PASAHERO!", UIManager.FloatKind.Big);
            Services.UI.Float("UNAHAN MO SA PARA! · GAS + SINGIT", UIManager.FloatKind.Info);
            Services.UI.Say(Lines.Pick(RivalRules.Taunts, _rng), RivalHead, false, 2f);
            Services.Audio.Play(Logic.Audio.Sfx.HornAir, 0.7f, 0.9f);
            Haptics.Pulse(15);
        }

        private PassengerStopView FindStopView(PassengerStop s)
        {
            foreach (var v in _passengers.Stops) if (v.Stop == s) return v;
            return null;
        }

        private void RaceLost(PassengerStopView view)
        {
            var name = RivalName;
            int n = _passengers.StealRiders(view, _rival.transform);
            if (n > 0)
            {
                Services.UI.Float($"INAGAW! NAUNA SI {name}", UIManager.FloatKind.Bad);
                Services.UI.Say(Logic.RiderDialects.Phrase("SALAMAT SA PASAHERO, BOSS!"), RivalHead, false, 2f);
                _passengers.ShoutAt(view, Lines.Pick(RivalRules.Barker, _rng), true);
                Services.Audio.Play(Logic.Audio.Sfx.HornAir, 0.8f, 1.1f);
                Haptics.Pulse(25);
            }
            EndRace();
        }

        /// <summary>From ServeStop: riders picked up at the race stop before the rival got there.</summary>
        private void RaceServed(PassengerStopView view, PickupResult r)
        {
            if (_raceStop == null || view.Stop != _raceStop) return;
            if (r.Boarded > 0)
            {
                _raceWins++;
                int coins = r.Boarded * RivalRules.CoinsPerRider;
                _score.AddCoins(coins);
                _score.AddScore(RivalRules.ScoreBonus);
                Services.UI.Float("NAUNA KA!", UIManager.FloatKind.Big);
                Services.UI.Float($"+{r.Boarded} PASAHERO · +{coins} COINS", UIManager.FloatKind.Good);
                Services.UI.Float($"TALO SI {RivalName}!" + (_raceWins > 1 ? $" (x{_raceWins})" : ""), UIManager.FloatKind.Info);
                if (_rival != null && !_rival.Hit) Services.UI.Say(Lines.Pick(RivalRules.Lost, _rng), RivalHead, true, 2.2f);
                _fx.Confetti(_player.transform.position + new Vector3(0, 3f, 0), 40);
                _camera.Kick(2.5f);
                Haptics.Pulse(20);
                Fever(FeverSource.RaceWon);
            }
            EndRace();
        }

        private void EndRace()
        {
            // still ahead of you: it guns it and is gone (behind you it keeps following)
            if (_rival != null && !_rival.Hit && _rival.gameObject.activeInHierarchy && _rival.LogicZ < -(_rival.Def.HalfLength + _cfg.playerHalfLength))
                _rival.Speed = RivalRules.LeaveSpeed;
            _raceStop = null;
            _rival = null;
            Services.UI.HideRace();
        }
    }
}
