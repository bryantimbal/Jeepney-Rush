using System;

namespace JeepneyRush.Logic
{
    public enum WalkStep { Steer, Gas, Brake, Horn, Pickup, Dropoff, Refuel }

    /// <summary>
    /// The guided first ride ("Unang Pasada" with Mang Kanor): seven steps the player learns by doing.
    /// The four basics (steer, gas, brake, horn) are taught in order; picking up, dropping off and
    /// refuelling depend on the road, so they count whenever they happen. A step that is not done
    /// within <see cref="StepTimeout"/> seconds is passed so nobody gets stuck. Finishing OR skipping
    /// gives <see cref="Reward"/> coins once (the server pays it, see jr_walkthrough_claim).
    /// </summary>
    public sealed class Walkthrough
    {
        public const int Steps = 7;
        public const int Reward = 200;
        public const float StepTimeout = 90f;
        /// <summary>Seconds of GAS needed for the gas step.</summary>
        public const float GasHold = 1.2f;
        /// <summary>Speed (m/s) the jeepney must have before braking to a stop counts.</summary>
        public const float BrakeFrom = 3f, StoppedBelow = 0.5f;
        /// <summary>The tutorial ride starts with this much diesel so the refuel step can happen.</summary>
        public const float StartFuel = 0.45f;
        /// <summary>The first ride keeps stops close together (the old spacing) so each lesson comes quickly.</summary>
        public const float StopSpacingMin = 220f, StopSpacingMax = 320f;
        /// <summary>Lighter traffic during the tutorial ride.</summary>
        public const float TrafficScale = 0.5f;

        private readonly bool[] _done = new bool[Steps];
        private float _gas, _stepT;
        private bool _brakeArmed;

        /// <summary>Index of the step to show (the first one not done); <see cref="Steps"/> when finished.</summary>
        public int Current { get; private set; }
        public WalkStep Step => (WalkStep)Math.Min(Current, Steps - 1);
        public bool Finished => Current >= Steps;
        public bool Skipped { get; private set; }
        public int DoneCount { get { int n = 0; foreach (var d in _done) if (d) n++; return n; } }
        public bool IsDone(WalkStep s) => _done[(int)s];

        // ---- inputs (each returns true when it completed a step)
        public bool Steered() => Basic(WalkStep.Steer);
        public bool Honked() => Basic(WalkStep.Horn);
        public bool Boarded() => Mark(WalkStep.Pickup);
        public bool Alighted() => Mark(WalkStep.Dropoff);
        public bool Refuelled() => Mark(WalkStep.Refuel);

        public bool Gas(bool held, float dt)
        {
            if (!held || Current != (int)WalkStep.Gas) return false;
            _gas += dt;
            return _gas >= GasHold && Mark(WalkStep.Gas);
        }

        /// <summary>Brake from speed down to a full stop.</summary>
        public bool Braking(bool held, float speed)
        {
            if (Current != (int)WalkStep.Brake) return false;
            if (!held) { _brakeArmed = false; return false; }
            if (speed > BrakeFrom) _brakeArmed = true;
            return _brakeArmed && Math.Abs(speed) < StoppedBelow && Mark(WalkStep.Brake);
        }

        /// <summary>Time passes: a step left undone too long is passed.</summary>
        public bool Tick(float dt)
        {
            if (Finished) return false;
            _stepT += dt;
            return _stepT >= StepTimeout && Mark(Step);
        }

        public void Skip()
        {
            if (Finished) return;
            Skipped = true;
            for (int i = 0; i < Steps; i++) _done[i] = true;
            Current = Steps;
        }

        private bool Basic(WalkStep s) => Current == (int)s && Mark(s);

        private bool Mark(WalkStep s)
        {
            if (Finished || _done[(int)s]) return false;
            _done[(int)s] = true;
            int was = Current;
            while (Current < Steps && _done[Current]) Current++;
            if (Current != was) { _stepT = 0; _brakeArmed = false; }
            return true;
        }

        // ---- text (Mang Kanor, the old driver who teaches you the route)
        public static string Title(WalkStep s) => s switch
        {
            WalkStep.Steer => "LUMIPAT NG LANE",
            WalkStep.Gas => "GAS",
            WalkStep.Brake => "PRENO",
            WalkStep.Horn => "BUSINA",
            WalkStep.Pickup => "SAKAY",
            WalkStep.Dropoff => "BABA",
            _ => "GASOLINAHAN",
        };

        public static string Coach(WalkStep s, SteerMode mode) => s switch
        {
            WalkStep.Steer => mode == SteerMode.Wheel ? "Ikutin ang MANIBELA para lumipat ng lane, iho!"
                : mode == SteerMode.Tilt ? "I-tilt ang phone pakaliwa o pakanan para lumipat ng lane!"
                : "Pindutin ang LEFT o RIGHT para lumipat ng lane!",
            WalkStep.Gas => "Hawakan ang GAS para bumilis. Mas mabilis, mas malaking score!",
            WalkStep.Brake => "Ngayon, hawakan ang BRAKE hanggang tumigil ang jeep.",
            WalkStep.Horn => "Pindutin ang BUSINA: tatabi ang sasakyan sa harap mo.",
            WalkStep.Pickup => "May pasahero! Huminto sa SAKAY arrow (PARA zone) para sumakay sila.",
            WalkStep.Dropoff => "Huminto sa BABA arrow para bumaba sila at magbayad ng pamasahe.",
            _ => "Kalahati na lang ang gas! Huminto sa GAS STATION para mag-full tank.",
        };

        /// <summary>The HUD control to make glow for a step (null = none).</summary>
        public static string Control(WalkStep s) => s switch
        {
            WalkStep.Steer => "steer",
            WalkStep.Gas => "gas",
            WalkStep.Brake => "brake",
            WalkStep.Horn => "horn",
            _ => null,
        };

        public const string Welcome = "Ako si Mang Kanor, 30 taon nang tsuper! Tuturuan kita sa unang pasada mo.";
        public const string Finale = "Ayos! Handa ka nang mamasada. Heto ang +200 coins, pang-gas mo!";
    }

    /// <summary>
    /// One-time tips the first time a feature screen opens. Each id is shown once per device.
    /// </summary>
    public static class FeatureTips
    {
        public static readonly (string id, string title, string text)[] All =
        {
            ("career", "CAREER", "Kumpletuhin ang mga shift para sa bituin at bagong lisensya. Bayaran ang BOUNDARY bago matapos ang shift!"),
            ("garage", "GARAHE", "Bumili ng bagong jeep at i-upgrade ang makina. Ang mga modernong jeep ay may espesyal na perk."),
            ("talyer", "TALYER", "Livery, pintura, sticker, busina at palamuti. Sa LIVERY, ipinta ang pangalan mo at sariling plaka – libre!"),
            ("modes", "GAME MODES", "Rush Hour: maraming pasahero. Night Shift: gabi buong biyahe. Ghost Race: talunin ang multo ng ibang tsuper."),
            ("fleet", "OPERATOR", "Ang mga jeep na hindi mo minamaneho ay pwedeng mamasada para sa iyo. Kolektahin ang kita pagbalik mo!"),
            ("league", "LEAGUE", "Bawat linggo, 30 tsuper ang naglalaban. Ang top ay aakyat sa susunod na liga."),
            ("pass", "PASADA PASS", "Mag-ipon ng XP sa bawat biyahe para sa mga premyo ngayong buwan."),
            ("album", "STICKER ALBUM", "Maghanap ng postcard sa daan. Kumpletuhin ang isang ruta para sa espesyal na premyo."),
            ("barangay", "BARANGAY", "Sumali sa barangay at mag-ambag ng distansya para sa lingguhang tagumpay ng team."),
            ("event", "EVENT", "Kolektahin ang mga PAROL sa daan at palitan ng premyo bago matapos ang event."),
            ("driver", "DRIVER", "Palitan ang damit at sumbrero ng tsuper. Kumuha ng KONDUKTOR para huliin ang mga hindi nagbabayad."),
            ("shop", "SHOP", "Gems at coin packs. Ang ad-free ay nagtatanggal ng mga ad pero may reward ads ka pa rin kung gusto mo."),
            ("online", "ONLINE", "Gumawa ng account para hindi mawala ang progress mo at makasali sa leaderboard."),
        };

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].id == id) return i;
            return -1;
        }
    }

    /// <summary>
    /// When to ask for a Play Store review: only at happy moments, at most once every
    /// <see cref="CooldownDays"/> days, after a few runs, and never in a session that follows a crash of the app.
    /// </summary>
    public static class ReviewPolicy
    {
        public const int CooldownDays = 30, MinRuns = 5;

        /// <param name="lastAskDay">day number of the last ask (-1 = never)</param>
        public static bool ShouldAsk(bool happyMoment, int runs, int today, int lastAskDay, bool crashedLastSession) =>
            happyMoment && !crashedLastSession && runs >= MinRuns && (lastAskDay < 0 || today - lastAskDay >= CooldownDays);
    }

    public enum ThemeMode { System, Light, Dark }

    /// <summary>Accessibility and display options (Settings ▸ Accessibility / Display).</summary>
    public static class Accessibility
    {
        /// <summary>Colour-blind safe pickup / drop-off colours (orange vs blue: told apart with every common colour-vision type).</summary>
        public const string PickupCb = "#FF9F1C", DropCb = "#2B7BFF";
        public const string Pickup = "#FFD100", Drop = "#2BFF88";
        public const float LargeText = 1.2f, BigButtons = 1.25f;
        public const int BatteryFps = 30, NormalFps = 60;

        public static float TextScale(bool large) => large ? LargeText : 1f;
        public static float ButtonScale(bool big) => big ? BigButtons : 1f;
        public static int Fps(bool batterySaver, bool menu) => batterySaver || menu ? BatteryFps : NormalFps;

        /// <summary>Icon that tells good and bad messages apart without colour (the fonts have no check-mark glyphs).</summary>
        public static string MarkIcon(bool good) => good ? "ui_mark_ok" : "ui_mark_bad";

        /// <summary>Dark theme from the setting and (for System) the phone's night mode.</summary>
        public static bool Dark(ThemeMode m, bool systemDark) => m == ThemeMode.Dark || m == ThemeMode.System && systemDark;
    }
}
