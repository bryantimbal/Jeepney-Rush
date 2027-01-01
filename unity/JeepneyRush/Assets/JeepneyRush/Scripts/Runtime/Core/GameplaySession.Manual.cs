using JeepneyRush.Logic;
using JeepneyRush.Logic.Audio;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Manual transmission (Settings ▸ Controls, classic diesel jeepneys only): the driver taps a gear
    /// (1-5, N, R) on the gear selector. Assisted: the clutch works itself. Expert: hold CLUTCH, tap the
    /// gear, release. The gear caps the speed and sets the pulling power; pulling away in 3rd or higher
    /// stalls the engine (START). Speed only: steering is exactly the same as with the automatic.
    /// 2.0: the A | M switch (and Settings) change between automatic and manual during a ride.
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
            Services.UI.SetTransmissionSwitch(TransmissionSwitchable, _manual);
        }

        /// <summary>This run's jeepney can have a manual gearbox (classic diesel jeepneys): the A|M switch shows.</summary>
        public bool TransmissionSwitchable => ManualRules.Available(JeepneyCatalog.Get(RunJeepney));

        /// <summary>
        /// A|M switch (or Settings) during a ride. To manual: the gear that fits the current speed is
        /// engaged (no jolt). To automatic: the automatic takes over (a stalled engine is started again).
        /// The choice is saved for the next rides too.
        /// </summary>
        public void SetTransmission(bool manual)
        {
            var d = Services.Save.Data;
            if (d.manualTransmission != manual) { d.manualTransmission = manual; Services.Save.Save(); }
            if (!TransmissionSwitchable || manual == _manual || _dying) return;
            _manual = manual;
            if (manual)
            {
                _gearbox.Engage(_reverseGear ? 1 : ManualRules.GearFor(_speed)); // reversing: stays in R
                _tachLastSpeed = _speed;
                _gearHintT = 3f;
            }
            else
            {
                if (_gearbox.Stalled)
                {
                    _gearbox.Engage(1);
                    if (!_engineDead) Services.Audio.StartEngine();
                }
                _gearbox.ClutchIn = false;
                Services.UI.ShowStallStart(false);
            }
            Services.UI.SetManual(_manual);
            SyncManualAudio();
            Services.UI.SetTransmissionSwitch(true, _manual);
            Services.Audio.Play(Logic.Audio.Sfx.Click, 0.9f, 0.7f);
            Haptics.Pulse(15);
            Services.UI.Float(_manual ? $"MANUAL NA! · {ManualRules.GearName(_reverseGear ? ManualRules.ReverseGear : _gearbox.Gear).ToUpperInvariant()} GEAR" : "AUTOMATIC NA!", UIManager.FloatKind.Info);
        }

        private bool CanShift
        {
            get
            {
                var st = Services.Game.State;
                return _manual && !_dying && (st == GameState.Playing || st == GameState.Starting);
            }
        }

        private bool Expert => Services.Save.Data.clutchMode == ManualRules.Expert;
        /// <summary>CLUTCH pedal held (Expert needs it to change gear; in Assisted it just lets the jeepney coast).</summary>
        public bool ClutchHeld => _manual && _gearbox.ClutchIn;

        public void SetClutch(bool held)
        {
            if (!_manual || _gearbox.ClutchIn == held) return;
            _gearbox.ClutchIn = held;
            if (held) Services.Audio.Play(Logic.Audio.Sfx.Click, 0.35f, 0.45f); // the pedal goes down
            SyncManualAudio();
        }

        /// <summary>Gear selector: 1..5, 0 = N, ManualRules.ReverseGear = R. False: refused.</summary>
        public bool SelectGear(int gear)
        {
            if (!CanShift) return false;
            int now = _reverseGear ? ManualRules.ReverseGear : _gearbox.Gear;
            if (gear == now) return true;
            if (Expert && !_gearbox.ClutchIn && !_gearbox.Stalled) { Apply(GearShift.NoClutch); return false; }
            if (gear == ManualRules.ReverseGear)
            {
                if (Mathf.Abs(_speed) > 1.0f) { Refuse("R: HUMINTO MUNA!"); return false; }
                ToggleGear();
                SyncManualAudio();
                Services.Audio.Play(Logic.Audio.Sfx.Click, 0.9f, 0.6f);
                return _reverseGear;
            }
            if (_reverseGear)
            {
                if (Mathf.Abs(_speed) > 1.0f) { Refuse("HUMINTO MUNA BAGO MAG-ABANTE!"); return false; }
                ToggleGear(); // back to forward gears
                _gearbox.Select(gear, 0f);
                SyncManualAudio();
                Services.Audio.Play(Logic.Audio.Sfx.Click, 0.9f, 0.6f);
                return true;
            }
            var r = _gearbox.Select(gear, _speed);
            Apply(r, gear);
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

        private void Apply(GearShift r, int gear = 0)
        {
            switch (r)
            {
                case GearShift.None: return;
                case GearShift.NoClutch: // Expert: tapped a gear without the clutch
                    Services.Audio.Play(Logic.Audio.Sfx.GearGrind, 0.9f);
                    Haptics.Pulse(40);
                    _player.Bump(0.04f);
                    Services.UI.Float("KRRRK! TAPAKAN MUNA ANG CLUTCH", UIManager.FloatKind.Bad);
                    return;
                case GearShift.Grind:
                    if (Expert)
                    {
                        Services.Audio.Play(Logic.Audio.Sfx.GearGrind, 0.9f);
                        Haptics.Pulse(40);
                        _player.Bump(0.05f);
                        Services.UI.Float("KRRRK! MASYADONG MABILIS PARA SA GEAR NA 'YAN", UIManager.FloatKind.Bad);
                    }
                    else
                    {
                        // Assisted: the game won't over-rev the engine, the shift is just refused
                        Services.Audio.Play(Logic.Audio.Sfx.Click, 0.6f, 0.4f);
                        Haptics.Pulse(20);
                        Services.UI.Float($"MASYADONG MABILIS PARA SA {ManualRules.GearName(gear).ToUpperInvariant()} GEAR", UIManager.FloatKind.Bad);
                    }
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
            int g = !_manual ? -1 : _gearbox.ClutchIn ? 0 : _reverseGear ? 1 : _gearbox.Gear; // clutch in: the engine revs freely
            _tach.ManualGear = g;
            Services.Audio.SetManualGear(g);
            if (_manual) Services.UI.SetManualGear(_reverseGear ? ManualRules.ReverseGear : _gearbox.Gear);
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
            // the engine only dies when the driver actually pulls away (GAS) in too high a gear: standing in
            // 3rd at a PARA stop is fine, there is time to shift down to 1st (no clutch needed in Assisted)
            bool held = _loadT > 0 || _refuelling || _fuel.Empty || _intro != null;
            bool drive = ManualRules.PullingAway(gasHeld, brakeHeld, _reverseGear, held);
            // the engine is connected to the wheels: crawling far too slowly in 3rd+ lugs it to a stall
            bool free = !brakeHeld && !_reverseGear && !held;
            bool wasLugging = _gearbox.Lugging;
            if (_gearbox.Tick(_speed, drive, free, dt) == GearShift.Stalled)
            {
                bool lugged = Mathf.Abs(_speed) >= ManualRules.StandingSpeed;
                // pulling away in too high a gear: the engine dies with a jolt
                Services.Audio.StopEngine();
                Services.Audio.Play(Logic.Audio.Sfx.Sputter, 1f, 0.8f);
                _player.Bump(0.09f);
                _camera.AddShake(0.05f);
                Haptics.Pulse(50);
                Services.UI.Float("NAMATAY ANG MAKINA!", UIManager.FloatKind.Big);
                if (Services.Save.Data.shiftHints)
                    Services.UI.Float(lugged ? "MASYADONG MABAGAL PARA SA GEAR NA 'YAN: KAMBYO PABABA" : "1st gear muna bago umarangkada", UIManager.FloatKind.Info);
                if (_passengers.Route.Count > 0) Services.UI.Say("HALA, NAMATAYAN!", _passengers.RiderHead());
                Services.UI.ShowStallStart(true);
                SyncManualAudio();
            }
            else if (_gearbox.Lugging && !wasLugging)
            {
                // lugging: the engine shudders (a short warning before it dies)
                _player.Bump(0.03f);
                Haptics.Pulse(25);
                Services.Audio.Play(Logic.Audio.Sfx.Sputter, 0.5f, 0.7f);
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
