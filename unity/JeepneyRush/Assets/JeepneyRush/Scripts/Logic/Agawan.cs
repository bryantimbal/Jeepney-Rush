using System;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// Agawan ng pasahero: now and then a rival jeepney appears in the curb lane ahead, heading for
    /// the same PARA stop. If it rolls through the stop first it takes the waiting riders ("INAGAW!");
    /// if you get there first they're yours plus a bonus. The rival drives at a steady speed (it never
    /// brakes in front of you), so the spawn checks predict it exactly like any other traffic.
    /// The numbers are set so cruising loses narrowly and holding GAS (or Turbo) wins.
    /// </summary>
    public static class RivalRules
    {
        /// <summary>No race before this distance, and at least <see cref="MinGap"/> metres between races.</summary>
        public const float FirstAt = 400f, MinGap = 500f;
        /// <summary>Chance that an eligible stop gets a rival.</summary>
        public const float Chance = 0.65f;
        /// <summary>Riders that must be waiting for a race to be worth it.</summary>
        public const int MinWaiting = 2;
        /// <summary>
        /// The rival covers this share of the jeepney's way to the stop zone: at cruise it arrives
        /// after 0.62 / 0.72 ≈ 86 % of your time (you lose), on GAS you need 77 % (you win, with time to cut in).
        /// </summary>
        public const float RivalShare = 0.62f;
        /// <summary>The race starts when the stop is this far ahead (± <see cref="Window"/>).</summary>
        public const float StopAhead = 355f, Window = 65f;
        /// <summary>The rival's lane is kept clear this far before a race stop (it appears 190–265 m before it).</summary>
        public const float LaneAhead = 285f;
        /// <summary>Rival speed as a share of the jeepney's cruising speed.</summary>
        public const float SpeedFactor = 0.72f;
        public const int CoinsPerRider = 10, ScoreBonus = 150;
        /// <summary>
        /// Once the race is over a rival that is still ahead floors it and leaves (it never ends up
        /// crawling through the next stop or crossroads). One behind you just keeps its pace.
        /// </summary>
        public const float LeaveSpeed = 38f;

        /// <summary>Only on multi-lane one-way city roads: on two-lane roads the race lane is the only lane you have.</summary>
        public static bool Allowed(EnvironmentKind env, int laneCount) => !Environments.TwoWay(env) && laneCount >= 3;

        public static readonly string[] Names = { "BOSS DAGUL", "KUYA BOGART", "MANG TOMAS", "ATE CHING", "BIG ERNIE", "PATOK PRINCE", "TSONG RAMBO", "LODI JUN" };

        /// <summary>How far ahead of the jeepney's centre the rival's front appears.</summary>
        public static float SpawnFront(float stopAhead, float zoneLength, float playerHalfLength) =>
            stopAhead - zoneLength / 2f - RivalShare * (stopAhead - zoneLength / 2f - playerHalfLength);

        /// <summary>Seconds until the rival's front reaches the start of the stop zone.</summary>
        public static float RivalArrival(float stopAhead, float zoneLength, float playerHalfLength, float cruise) =>
            (stopAhead - zoneLength / 2f - SpawnFront(stopAhead, zoneLength, playerHalfLength)) / Math.Max(0.1f, cruise * SpeedFactor);

        /// <summary>Seconds until the jeepney's front reaches the start of the stop zone at a steady speed.</summary>
        public static float PlayerArrival(float stopAhead, float zoneLength, float playerHalfLength, float speed) =>
            (stopAhead - zoneLength / 2f - playerHalfLength) / Math.Max(0.1f, speed);

        public static readonly string[] Taunts = { "AKIN 'TO, PARE!", "BAGAL MO, BOSS!", "UNAHAN TAYO!", "SA'KIN ANG PASAHERO!" };
        public static readonly string[] Lost = { "SAYANG! AKIN SANA 'YAN!", "SWERTE MO LANG!", "BUKAS BABAWI AKO!", "GRABE, ANG BILIS MO!" };
        public static readonly string[] Barker = { "SAKAY NA, MGA SUKI!", "ITO NA ANG JEEP, SAKAY!", "BILIS, SAKAY NA!" };
    }
}
