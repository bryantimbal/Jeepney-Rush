using System;
using JeepneyRush.Logic.Audio;

namespace JeepneyRush.Logic
{
    public enum GearShift { None, Ok, Perfect, Grind, Stalled, NoClutch }

    /// <summary>
    /// Settings ▸ Controls ▸ TRANSMISSION: Automatic (default) or Manual, for the classic diesel
    /// jeepneys only. Modern PUVs keep their automatic, e-jeepneys have a single-speed motor.
    /// Manual changes speed, pulling power and the engine sound — never steering.
    /// </summary>
    public static class ManualRules
    {
        /// <summary>Only the classic diesel jeepneys have the long gear stick (not the classic-shaped e-jeepneys).</summary>
        public static bool Available(JeepneyLivery j) => j != null && j.Style == JeepneyStyle.Classic && !JeepneyPerks.IsElectric(j);

        /// <summary>Manual is on for this run: chosen in Settings and the jeepney has a gear stick.</summary>
        public static bool Active(bool manualChosen, JeepneyLivery j) => manualChosen && Available(j);

        /// <summary>Green zone of the rev gauge: upshifting here is a SAKTONG KAMBYO.</summary>
        public const float PerfectLow = 2300f, PerfectHigh = 2950f;
        /// <summary>The rev gauge's shift light starts filling here (5 lamps up to the red line).</summary>
        public const float ShiftLightStart = 1900f;
        public const int PerfectShiftScore = 50;
        /// <summary>The R button's gear number (N is 0, forward gears 1..5).</summary>
        public const int ReverseGear = -1;
        /// <summary>Settings ▸ Shifting: Assisted (tap a gear, the clutch works itself) or Expert (hold CLUTCH, tap, release).</summary>
        public const int Assisted = 0, Expert = 1;

        /// <summary>
        /// Switching to manual while moving: the lowest gear in which the engine turns at a relaxed
        /// 2500 rpm or less at this speed (so there is no jolt and the gear can still pull). 1st when standing.
        /// </summary>
        public static int GearFor(float speed)
        {
            speed = Math.Abs(speed);
            if (speed < StandingSpeed) return 1;
            for (int g = 1; g <= 5; g++) if (JeepneyDrivetrain.RpmAt(speed, g) <= 2500f) return g;
            return 5;
        }

        /// <summary>
        /// The driver is pulling away (what can stall a high gear): GAS held, not braking, not reversing and
        /// nothing holding the jeepney (riders boarding, refuelling, the terminal intro, an empty tank).
        /// Standing in a high gear without GAS never stalls.
        /// </summary>
        public static bool PullingAway(bool gas, bool brake, bool reverse, bool held) => gas && !brake && !reverse && !held;

        /// <summary>Cluster label: "1st".."5th", "N" or "R".</summary>
        public static string GearName(int gear) => gear == ReverseGear ? "R" : gear <= 0 ? "N"
            : gear + (gear == 1 ? "st" : gear == 2 ? "nd" : gear == 3 ? "rd" : "th");
        /// <summary>
        /// Server bound: a perfect shift needs a climb through the gears (each gear once per climb,
        /// and a new climb only after stopping), so at most one per 60 m driven plus a few.
        /// </summary>
        public static int MaxPerfectShifts(float distance) => (int)(Math.Max(0f, distance) / 60f) + 4;

        /// <summary>Below this the jeepney counts as standing (clutch in: any gear can be chosen).</summary>
        public const float StandingSpeed = 0.6f;
        /// <summary>
        /// Lugging: in 3rd or higher with the clutch out, the engine dies when the wheels drag it below
        /// this (about half its idle: 3rd under ~7 km/h, 4th ~11, 5th ~15), unless BRAKE is held.
        /// </summary>
        public const float LugStallRpm = 400f;
        /// <summary>How long the engine lugs (shudders) below <see cref="LugStallRpm"/> before it dies (s): a short dip survives.</summary>
        public const float LugGrace = 0.7f;

        /// <summary>Slowest the jeepney can crawl in a gear before it lugs the engine to a stall (m/s; 0 for 1st and 2nd).</summary>
        public static float LugStallSpeed(int gear) => gear < 3 ? 0f : LugStallRpm / JeepneyDrivetrain.RpmAt(1f, gear);

        /// <summary>A downshift that would spin the engine past this is refused with a grind.</summary>
        public const float GrindRpm = JeepneyDrivetrain.RedLine + 150f;

        /// <summary>Road speed (m/s) at the red line in a gear: the most that gear can do.</summary>
        public static float TopSpeed(int gear) =>
            gear < 1 ? 0f : JeepneyDrivetrain.RedLine / 60f * 2f * (float)Math.PI * JeepneyDrivetrain.WheelRadius / JeepneyDrivetrain.Ratios[Math.Min(5, gear) - 1];

        /// <summary>
        /// Pulling power in a gear at a speed (multiplies the acceleration): 1st slips the clutch
        /// and always pulls, 2nd can crawl away slowly, higher gears lug at low revs, and the
        /// power fades near the red line.
        /// </summary>
        public static float Pull(int gear, float speed)
        {
            if (gear < 1) return 0f;
            float rpm = JeepneyDrivetrain.RpmAt(speed, gear);
            if (gear == 1) return rpm > 2800f ? Lerp(1f, 0.6f, (rpm - 2800f) / (JeepneyDrivetrain.RedLine - 2800f)) : 1f;
            float low = gear == 2 ? 0.55f : 0.3f;
            if (rpm < 1100f) return low;
            if (rpm < 1500f) return Lerp(low, 1f, (rpm - 1100f) / 400f);
            if (rpm <= 2800f) return 1f;
            return Lerp(1f, 0.6f, (rpm - 2800f) / (JeepneyDrivetrain.RedLine - 2800f));
        }

        /// <summary>0..1 fill of the shift light (5 lamps): empty below <see cref="ShiftLightStart"/>, full at the red line.</summary>
        public static float ShiftLight(float rpm) => Clamp01((rpm - ShiftLightStart) / (JeepneyDrivetrain.RedLine - ShiftLightStart));

        /// <summary>Time to upshift (SHIFT UP glows): in the green zone or above, with a higher gear left.</summary>
        public static bool ShouldUpshift(int gear, float speed) => gear >= 1 && gear < 5 && JeepneyDrivetrain.RpmAt(speed, gear) >= PerfectLow;

        /// <summary>The engine is labouring (hint: shift down).</summary>
        public static bool ShouldDownshift(int gear, float speed) => gear >= 2 && speed > StandingSpeed && JeepneyDrivetrain.RpmAt(speed, gear) < 1100f;

        private static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>
    /// The 5-speed manual gearbox of a classic jeepney (1-3-5 / 2-4-R pattern). 0 is neutral.
    /// Reverse stays the game's R gear (only while stopped). Engine-free so it can be unit tested.
    /// </summary>
    public sealed class ManualGearbox
    {
        public int Gear { get; private set; } = 1;
        public bool Stalled { get; private set; }
        /// <summary>Highest gear already reached with a perfect shift since the jeepney last stood still.</summary>
        public int ClimbTop { get; private set; } = 1;
        /// <summary>Perfect shifts this run (reported to the server, which bounds it).</summary>
        public int PerfectShifts { get; private set; }

        /// <summary>The CLUTCH pedal is held: the engine is disconnected from the wheels (no drive, no stall).</summary>
        public bool ClutchIn { get; set; }

        public void Reset()
        {
            ClutchIn = false;
            Gear = 1;
            Stalled = false;
            ClimbTop = 1;
            PerfectShifts = 0;
            _fromStand = true;
            _lugT = 0f;
            Lugging = false;
        }

        /// <summary>Puts the stick in a gear (the gear selector: any gear). 0 = neutral. Expert: needs the clutch held.</summary>
        public GearShift Select(int gear, float speed, bool expert = false)
        {
            gear = Math.Max(0, Math.Min(5, gear));
            if (gear == Gear) return GearShift.None;
            if (expert && !ClutchIn && !Stalled) return GearShift.NoClutch; // Expert: hold CLUTCH to change gear
            float v = Math.Abs(speed);
            bool standing = v < ManualRules.StandingSpeed;
            if (!standing && gear >= 1 && !Stalled && JeepneyDrivetrain.RpmAt(v, gear) > ManualRules.GrindRpm)
                return GearShift.Grind; // too low a gear for this speed: the gears grind, the stick bounces back
            bool perfect = !Stalled && !standing && Gear >= 1 && gear == Gear + 1 && gear > ClimbTop
                           && JeepneyDrivetrain.RpmAt(v, Gear) >= ManualRules.PerfectLow && JeepneyDrivetrain.RpmAt(v, Gear) <= ManualRules.PerfectHigh;
            Gear = gear;
            // every gear counts once per climb (any upshift into it uses it up); a new climb starts at a stop
            ClimbTop = standing ? Math.Max(1, gear) : Math.Max(ClimbTop, gear);
            if (!perfect) return GearShift.Ok;
            PerfectShifts++;
            return GearShift.Perfect;
        }

        public GearShift Up(float speed) => Gear >= 5 ? GearShift.None : Select(Gear + 1, speed);

        /// <summary>One gear down; while standing straight to 1st (a driver at a stop goes right to first), then neutral.</summary>
        public GearShift Down(float speed)
        {
            if (Gear <= 0) return GearShift.None;
            if (Math.Abs(speed) < ManualRules.StandingSpeed && Gear > 1) return Select(1, speed);
            return Select(Gear - 1, speed);
        }

        /// <summary>
        /// Every frame. <paramref name="drive"/>: the driver is pulling away (GAS held; not braking,
        /// not loading riders, not reversing). Pulling away in 3rd or higher stalls the engine;
        /// just standing in a high gear does not. <paramref name="free"/>: the engine is connected to
        /// the wheels (not braking, not held, not reversing) – crawling in 3rd or higher below
        /// <see cref="ManualRules.LugStallSpeed"/> then stalls it, with or without GAS.
        /// </summary>
        /// <param name="dt">seconds since the last tick (the lugging grace)</param>
        public GearShift Tick(float speed, bool drive, bool free = false, float dt = 0f)
        {
            float v = Math.Abs(speed);
            if (v < ManualRules.StandingSpeed) { ClimbTop = Math.Max(1, Gear); _fromStand = true; }
            Lugging = !Stalled && !ClutchIn && free && Gear >= 3 && !_fromStand && v < ManualRules.LugStallSpeed(Gear);
            _lugT = Lugging ? _lugT + dt : 0f;
            if (Lugging && _lugT >= ManualRules.LugGrace)
            {
                Stalled = true; // lugged: far too slow for this gear
                Lugging = false;
                _lugT = 0f;
                return GearShift.Stalled;
            }
            if (Stalled || ClutchIn || !drive)
            {
                if (v >= ManualRules.StandingSpeed) _fromStand = false; // rolling (e.g. downhill): not a pull-away any more
                return GearShift.None;
            }
            // pulling away: remembered from the stop, so a quick first surge of speed can't skip the check
            if (_fromStand && Gear >= 3)
            {
                _fromStand = false;
                Stalled = true;
                return GearShift.Stalled;
            }
            if (v >= ManualRules.StandingSpeed) _fromStand = false; // rolling: the pull-away is done
            return GearShift.None;
        }

        /// <summary>The jeepney has been standing since it last pulled away (a pull-away in 3rd or higher stalls).</summary>
        private bool _fromStand = true;
        private float _lugT;

        /// <summary>The engine is lugging (shuddering) far below its revs in 3rd or higher: it dies unless the driver shifts down, brakes or clutches.</summary>
        public bool Lugging { get; private set; }

        /// <summary>Puts the gearbox straight into a gear, running, clutch out (switching to manual mid-ride).</summary>
        public void Engage(int gear)
        {
            Gear = Math.Max(0, Math.Min(5, gear));
            Stalled = false;
            ClutchIn = false;
            ClimbTop = Math.Max(1, Gear);
            _fromStand = false; // switched to manual while rolling (GearFor picks 1st when standing)
        }

        /// <summary>START: the engine runs again, with the stick in 1st if it was in 3rd or higher.</summary>
        public void Restart()
        {
            if (!Stalled) return;
            Stalled = false;
            if (Gear >= 3) Gear = 1;
            ClimbTop = Math.Max(1, Gear);
        }

        /// <summary>
        /// Standing in 3rd or higher, engine running, clutch out: the jeepney does not creep off by
        /// itself (it would only stall); GAS here stalls it. Time to shift down to 1st.
        /// </summary>
        public bool HoldsAtStand => !Stalled && !ClutchIn && Gear >= 3 && _fromStand;

        /// <summary>The engine drives the wheels (in gear and running).</summary>
        public bool Driving => !Stalled && Gear >= 1 && !ClutchIn;

        /// <summary>Most the jeepney can do in the current gear (0 in neutral or stalled).</summary>
        public float SpeedCap => Driving ? ManualRules.TopSpeed(Gear) : 0f;

        /// <summary>Pulling power multiplier at this speed.</summary>
        public float Pull(float speed) => Driving ? ManualRules.Pull(Gear, Math.Abs(speed)) : 0f;
    }
}
