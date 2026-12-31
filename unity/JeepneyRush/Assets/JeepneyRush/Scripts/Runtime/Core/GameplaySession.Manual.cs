using JeepneyRush.Logic;
using JeepneyRush.Logic.Audio;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Manual transmission (Settings ▸ Controls, classic diesel jeepneys only): the driver picks the
    /// gear with SHIFT UP / SHIFT DOWN or the H-pattern gate. The gear caps the speed and sets the
    /// pulling power; pulling away in 3rd or higher stalls the engine (START). Speed only: steering
    /// is exactly the same as with the automatic.
    /// </summary>
    public partial class GameplaySession
    {
        private readonly ManualGearbox _gearbox = new ManualGearbox();
        private readonly JeepneyDrivetrain _tach = new JeepneyDrivetrain();
        private bool _manual;
        private float _gearHintT, _tachLastSpeed;

        /// <summary>Manual transmission is on for this run.</summary>
        public bool Manual => _manual;
        public ManualGearbox Gearbox => _gearbox;
        /// <summary>Engine speed for the rev gauge.</summary>
        public float Rpm => _tach.Rpm;
        /// <summary>Shift light / hints for the HUD.</summary>
        public bool UpshiftHint => _manual && !_reverseGear && _gearbox.Driving && ManualRules.ShouldUpshift(_gearbox.Gear, Mathf.Abs(_speed));
        public bool DownshiftHint => _manual && !_reverseGear && _gearbox.Driving && (ManualRules.ShouldDownshift(_gearbox.Gear, Mathf.Abs(_speed))
                                     || (Mathf.Abs(_speed) < ManualRules.StandingSpeed && _gearbox.Gear >= 3));
        /// <summary>The gear the hints suggest next (0 = none; -1 = none either, R is never suggested).</summary>
        public int SuggestedGear => !_manual || _reverseGear || _gearbox.Stalled ? 0
            : Mathf.Abs(_speed) < ManualRules.StandingSpeed && _gearbox.Gear != 1 && _gearbox.Gear != 2 ? 1
            : UpshiftHint ? _gearbox.Gear + 1 : DownshiftHint ? _gearbox.Gear - 1 : 0;

        private void ResetManual()
        {
            var d = Services.Save.Data;
            _manual = ManualRules.Active(d.manualTransmission, JeepneyCatalog.Get(RunJeepney));
            _gearbox.Reset();
            _tach.Reset();
            _tach.ManualGear = _manual ? 1 : -1;
            _gearHintT = 0f;
            Services.Audio.SetManualGear(_manual ? 1 : -1);
            Services.UI.SetManual(_manual);
        }

        private bool CanShift
        {
            get
            {
                var st = Services.Game.State;
                return _manual && !_dying && (st == GameState.Playing || st == GameState.Starting);
            }
        }

        public void ShiftUp()
        {
            if (!CanShift) return;
            if (_reverseGear) { SelectGear(1); return; }
            Apply(_gearbox.Up(_speed));
        }

        public void ShiftDown()
        {
            if (!CanShift) return;
            if (_reverseGear) return;
            Apply(_gearbox.Down(_speed));
        }

        /// <summary>H-pattern: the knob dropped into a slot (1..5, or HGate.Reverse). False: refused (the knob bounces back).</summary>
        public bool SelectGear(int gear)
        {
            if (!CanShift) return false;
            if (gear == HGate.Reverse)
            {
                if (_reverseGear) return true;
                if (Mathf.Abs(_speed) > 1.0f) { Refuse("R: HUMINTO MUNA!"); return false; }
                ToggleGear();
                SyncManualAudio();
                return _reverseGear;
            }
            if (_reverseGear)
            {
                if (Mathf.Abs(_speed) > 1.0f) { Refuse("HUMINTO MUNA BAGO MAG-ABANTE!"); return false; }
                ToggleGear(); // back to forward gears
                _gearbox.Select(gear, 0f);
                SyncManualAudio();
                return true;
            }
            var r = _gearbox.Select(gear, _speed);
            Apply(r);
            return r != GearShift.Grind;
        }

        /// <summary>START after a stall: crank, catch, and the stick goes to 1st if it was in 3rd or higher.</summary>
        public void RestartEngine()
        {
            if (!_manual || !_gearbox.Stalled || _dying) return;
            _gearbox.Restart();
            if (!_engineDead) Services.Audio.StartEngine();
            Services.Audio.Play(Logic.Audio.Sfx.Sputter, 0.7f, 1.3f);
            _player.Bump(0.05f);
            Haptics.Pulse(20);
            Services.UI.ShowStallStart(false);
            Services.UI.Float($"ANDAR NA! · {_gearbox.Gear}{Ordinal(_gearbox.Gear)} GEAR", UIManager.FloatKind.Info);
            SyncManualAudio();
        }

        private void Refuse(string text)
        {
            Services.UI.Float(text, UIManager.FloatKind.Bad);
            Services.Audio.Play(Logic.Audio.Sfx.GearGrind, 0.8f);
            Haptics.Pulse(30);
        }

        private void Apply(GearShift r)
        {
            switch (r)
            {
                case GearShift.None: return;
                case GearShift.Grind:
                    Services.Audio.Play(Logic.Audio.Sfx.GearGrind, 0.9f);
                    Haptics.Pulse(40);
                    _player.Bump(0.05f);
                    Services.UI.Float("KRRRK! MASYADONG MABILIS PARA SA GEAR NA 'YAN", UIManager.FloatKind.Bad);
                    return;
                case GearShift.Perfect:
                    _score.AddScore(ManualRules.PerfectShiftScore);
                    Services.UI.Float($"SAKTONG KAMBYO! +{ManualRules.PerfectShiftScore}", UIManager.FloatKind.Good);
                    Services.Audio.Play(Logic.Audio.Sfx.ComboUp, 0.5f, 1.2f);
                    break;
            }
            Services.Audio.Play(Logic.Audio.Sfx.Click, 0.9f, 0.6f); // the stick drops into the slot
            Haptics.Pulse(12);
            _player.Bump(0.02f);
            SyncManualAudio();
        }

        private void SyncManualAudio()
        {
            int g = !_manual ? -1 : _reverseGear ? 1 : _gearbox.Gear;
            _tach.ManualGear = g;
            Services.Audio.SetManualGear(g);
            Services.UI.SetManualGear(_reverseGear ? HGate.Reverse : _gearbox.Gear);
        }

        /// <summary>Every frame while driving (after the speed update).</summary>
        private void TickManual(float dt, bool gasHeld, bool brakeHeld)
        {
            if (!_manual) return;
            bool accelerating = Mathf.Abs(_speed) > Mathf.Abs(_tachLastSpeed) + 0.02f;
            _tachLastSpeed = _speed;
            if (_gearbox.Stalled) _tach.Reset(); // the needle drops to idle (engine off)
            else _tach.Tick(dt, _speed, gasHeld, brakeHeld, accelerating);
            if (_dying || Services.Game.State != GameState.Playing) return;
            bool drive = !brakeHeld && !_reverseGear && _loadT <= 0 && !_refuelling && !_fuel.Empty && _intro == null;
            if (_gearbox.Tick(_speed, drive) == GearShift.Stalled)
            {
                // pulling away in too high a gear: the engine dies with a jolt
                Services.Audio.StopEngine();
                Services.Audio.Play(Logic.Audio.Sfx.Sputter, 1f, 0.8f);
                _player.Bump(0.09f);
                _camera.AddShake(0.05f);
                Haptics.Pulse(50);
                Services.UI.Float("NAMATAY ANG MAKINA!", UIManager.FloatKind.Big);
                if (Services.Save.Data.shiftHints) Services.UI.Float("1st gear muna bago umarangkada", UIManager.FloatKind.Info);
                if (_passengers.Route.Count > 0) Services.UI.Say("HALA, NAMATAYAN!", _passengers.RiderHead());
                Services.UI.ShowStallStart(true);
                SyncManualAudio();
            }
            // standing in a high gear with hints on: remind to go down to 1st before pulling away
            _gearHintT -= dt;
            if (Services.Save.Data.shiftHints && !_gearbox.Stalled && _gearHintT <= 0 && Mathf.Abs(_speed) < ManualRules.StandingSpeed && _gearbox.Gear >= 3 && !_reverseGear)
            {
                _gearHintT = 6f;
                Services.UI.Float("KAMBYO PABABA: 1ST GEAR MUNA!", UIManager.FloatKind.Info);
            }
        }

        private static string Ordinal(int g) => g == 1 ? "ST" : g == 2 ? "ND" : g == 3 ? "RD" : "TH";
    }
}
