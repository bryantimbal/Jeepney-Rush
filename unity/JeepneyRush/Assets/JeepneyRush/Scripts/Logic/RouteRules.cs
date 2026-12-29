using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// Driving rules of the newer routes. Pure functions of world distance and speed, so the
    /// spawner, the session and the tests all agree. None of them touch the steering: they act
    /// on speed, rating, tips and the HUD only.
    /// </summary>
    public static class RouteRules
    {
        // ------------------------------------------------------------------ cobblestones (Intramuros, Vigan)
        /// <summary>Old stone streets: the old city of Intramuros and Vigan's Calle Crisologo.</summary>
        public static bool Cobbled(EnvironmentKind env, float w)
        {
            var s = RouteSections.At(env, w);
            return s == RouteSection.Intramuros || s == RouteSection.Vigan;
        }

        /// <summary>Speed (fraction of the base speed) the riders are comfortable with on cobbles.</summary>
        public const float CobbleComfort = 0.72f;
        /// <summary>BATO-BATO meter: fills this fast per second at full speed over the comfort line, drains when gentle.</summary>
        public const float CobbleFill = 0.9f, CobbleDrain = 0.35f;
        /// <summary>Gentle cobble metres that earn a rider's tip.</summary>
        public const float CobbleGentleTipEvery = 220f;
        public const int CobbleTipCoins = 5;

        /// <summary>
        /// The BATO-BATO meter after <paramref name="dt"/> s at <paramref name="speed"/>: 0 calm .. 1
        /// "the riders have had enough". Over the comfort speed it fills in proportion to the
        /// excess; at or under it it drains.
        /// </summary>
        public static float CobbleMeter(float meter, float speed, float baseSpeed, float dt)
        {
            float limit = Math.Max(0.1f, baseSpeed * CobbleComfort);
            float over = (speed - limit) / limit;
            meter = over > 0f ? meter + CobbleFill * Math.Min(1f, over * 2.5f) * dt : meter - CobbleDrain * dt;
            return Math.Max(0f, Math.Min(1f, meter));
        }

        public static bool CobbleGentle(float speed, float baseSpeed) => speed <= baseSpeed * CobbleComfort + 0.01f;

        // ------------------------------------------------------------------ horn rules
        /// <summary>Vigan's heritage zone: honking is not allowed (the kalesa won't move for it either).</summary>
        public static bool HornBanned(EnvironmentKind env, float w) => RouteSections.At(env, w) == RouteSection.Vigan;

        // ------------------------------------------------------------------ sand (Paoay)
        public static bool Sandy(EnvironmentKind env, float w) => RouteSections.At(env, w) == RouteSection.Paoay;
        /// <summary>Braking on sand at more than this fraction of the base speed makes the jeepney slide.</summary>
        public const float SandSlideSpeed = 0.45f;
        public static bool SandSlide(bool braking, float speed, float baseSpeed) => braking && speed > baseSpeed * SandSlideSpeed;

        // ------------------------------------------------------------------ wind (Bangui, typhoons)
        /// <summary>Bangui's sea wind: gusts along the road (+ tailwind, − headwind), up to ±1.</summary>
        public static float WindAt(EnvironmentKind env, float w)
        {
            if (RouteSections.At(env, w) != RouteSection.Bangui) return 0f;
            double a = Math.Sin(w / 140.0) * 0.7 + Math.Sin(w / 53.0 + 1.3) * 0.3;
            return (float)Math.Max(-1, Math.Min(1, a * 1.15));
        }

        /// <summary>Wind changes the jeepney's top speed by at most this share (tailwind faster, headwind slower).</summary>
        public const float WindSpeedShare = 0.08f;
        public static float WindSpeedFactor(float wind) => 1f + WindSpeedShare * Math.Max(-1f, Math.Min(1f, wind));
        /// <summary>Headwind burns a little more diesel.</summary>
        public static float WindFuelFactor(float wind) => wind < 0f ? 1f + 0.15f * Math.Min(1f, -wind) : 1f;
        public static string WindLabel(float wind) => wind > 0.35f ? "HANGIN SA LIKOD · +BILIS" : wind < -0.35f ? "SALUNGAT NA HANGIN · GAS!" : "";

        // ------------------------------------------------------------------ lahar channel (Bicol)
        /// <summary>Standing still this long inside the channel counts as stopping in it.</summary>
        public const float LaharStopSeconds = 1.2f;
        public static bool LaharStopped(float speed, float stoppedFor, BalanceConfig cfg) => speed <= cfg.stopSpeed + 0.2f && stoppedFor >= LaharStopSeconds;
        /// <summary>Score for crossing a channel without stopping.</summary>
        public const int LaharCleanScore = 120;

        // ------------------------------------------------------------------ river spillway (Sa Aming Nayon)
        /// <summary>
        /// Driving onto the wet slab faster than this share of the run's cruising speed sends up a
        /// wall of water: the engine gets soaked (a short loss of speed, never steering) and the riders
        /// complain. Slower than that is a careful crossing (good for the driver rating).
        /// </summary>
        public const float SpillwaySafeShare = 0.62f, SpillwayFloodedShare = 0.45f;
        /// <summary>After heavy rain (wetness at or above <see cref="SpillwayFloodFrom"/>) the river runs deeper over the slab: cross even slower.</summary>
        public static bool SpillwayFlooded(float wet) => wet >= SpillwayFloodFrom;
        public static bool SpillwayTooFast(float speed, float cruise, bool flooded = false) =>
            speed > Math.Max(3f, cruise * (flooded ? SpillwayFloodedShare : SpillwaySafeShare));
        /// <summary>Speed kept after a splash (less in a flooded crossing), and how long the soaked engine stays weak (s).</summary>
        public const float SpillwaySplashKeep = 0.8f, SpillwayFloodKeep = 0.65f, SpillwaySoakSeconds = 1.6f;
        public const float SpillwayFloodFrom = 0.45f;
        /// <summary>Wet farm roads turn to mud: brakes grip this much less at full wetness (Nayon only).</summary>
        /// <summary>How fast the river (and the film of water across the slab) runs, in texture tiles per second.</summary>
        public const float RiverFlowSpeed = 0.45f, SlabFlowSpeed = 0.7f;
        /// <summary>The spillway slab is rough and rocky: a jolt about every this many metres while crossing.</summary>
        public const float SpillwayBumpEvery = 4.5f;
        /// <summary>Jolt strength on the slab: harder the faster you go (visual and a rumble only, never steering or speed).</summary>
        public static float SpillwayBump(float speed, float cruise) => 0.025f + 0.07f * Math.Max(0f, Math.Min(1f, speed / Math.Max(1f, cruise)));

        public const float MudBrakeLoss = 0.3f;
        public static float MudBrakeGrip(EnvironmentKind env, float wet) => env == EnvironmentKind.Nayon ? 1f - MudBrakeLoss * Math.Max(0f, Math.Min(1f, wet)) : 1f;

        // ------------------------------------------------------------------ crowds (Quiapo)
        /// <summary>A crowd waiting on the road steps clear once the jeepney waits this long close by.</summary>
        public const float CrowdWaitSeconds = 0.9f, CrowdWaitSpeed = 1.6f, CrowdNear = 4f, CrowdFar = 26f;
        public const int CrowdThanksScore = 80, CrowdTipCoins = 3;
        /// <summary>Quiapo's Friday crowds (devotees at the church): more crossings on Fridays.</summary>
        public static float CrowdScale(DayOfWeek day) => day == DayOfWeek.Friday ? 1.8f : 1f;

        // ------------------------------------------------------------------ people on the road (Quiapo crowds, Sa Aming Nayon)
        /// <summary>
        /// How people in your lane ahead clear it. They step clear once the jeepney has been at or
        /// under <see cref="PeopleRule.WaitSpeed"/> (or that share of the cruising speed, whichever is
        /// higher) for <see cref="PeopleRule.WaitSeconds"/> within <see cref="PeopleRule.Far"/> m;
        /// rolling up closer than <see cref="PeopleRule.Near"/> m faster than that makes them scramble
        /// clear (rating). A honk clears the videoke dancers and the kid at once (no thanks, no harm),
        /// but is rude to people crossing and to a bayanihan. Never a crash.
        /// </summary>
        public readonly struct PeopleRule
        {
            public readonly float WaitSpeed, WaitShare, WaitSeconds, Near, Far;
            public readonly int ThanksScore, TipCoins;
            /// <summary>Honking at them is rude (they don't move for it).</summary>
            public readonly bool HornRude;
            /// <summary>A honk makes them step back at once.</summary>
            public readonly bool HornClears;

            public PeopleRule(float waitSpeed, float waitShare, float waitSeconds, float near, float far, int thanksScore, int tipCoins, bool hornRude, bool hornClears)
            {
                WaitSpeed = waitSpeed; WaitShare = waitShare; WaitSeconds = waitSeconds; Near = near; Far = far;
                ThanksScore = thanksScore; TipCoins = tipCoins; HornRude = hornRude; HornClears = hornClears;
            }

            /// <summary>Slow enough for them, given the run's cruising speed.</summary>
            public bool SlowEnough(float speed, float cruise) => speed <= Math.Max(WaitSpeed, WaitShare * cruise);
        }

        public static PeopleRule People(HazardKind k)
        {
            switch (k)
            {
                // a bayanihan: stop and wait while they carry it across (a long wait, a big thank-you)
                case HazardKind.Bayanihan: return new PeopleRule(CrowdWaitSpeed, 0f, BayanihanWaitSeconds, 5f, 30f, 150, 8, true, false);
                // the videoke party: slow down and they dance back to the tent (riders aboard sing along)
                case HazardKind.Videoke: return new PeopleRule(0f, 0.5f, 0.3f, 8f, 40f, VideokeSingScore, 5, false, true);
                // the kid after the ball: brake and he grabs it and runs back (a honk stops him at the edge)
                case HazardKind.BallKid: return new PeopleRule(0f, 0.35f, 0.3f, 7f, 32f, 60, 0, false, true);
                default: return new PeopleRule(CrowdWaitSpeed, 0f, CrowdWaitSeconds, CrowdNear, CrowdFar, CrowdThanksScore, CrowdTipCoins, true, false);
            }
        }

        public const float BayanihanWaitSeconds = 2.2f;
        public const int VideokeSingScore = 100;

        // ------------------------------------------------------------------ palay drying on the road (Sa Aming Nayon)
        /// <summary>Driving over the palay: the grain under the tyres costs a little speed (never steering).</summary>
        public const float PalayKeep = 0.92f;
        /// <summary>Score for driving around the palay (the farmers wave thanks).</summary>
        public const int PalayAvoidScore = 60;

        // ------------------------------------------------------------------ the wooden bridge (Sa Aming Nayon)
        /// <summary>The posted limit on the plank bridge, and the tolerance before it counts as too fast (km/h).</summary>
        public const float BridgeLimitKmh = 20f, BridgeToleranceKmh = 3f;
        /// <summary>On the deck the jeepney eases to this speed by itself (km/h); GAS still adds a little.</summary>
        public const float BridgeCruiseKmh = 16f;
        public static bool BridgeTooFast(float kmh) => kmh > BridgeLimitKmh + BridgeToleranceKmh;
        /// <summary>Speed factor on the deck: the jeepney's target speed comes down to <see cref="BridgeCruiseKmh"/> (never up).</summary>
        public static float BridgeSpeedFactor(float cruise) => Math.Min(1f, BridgeCruiseKmh / 3.6f / Math.Max(1f, cruise));
        /// <summary>Wet planks: the brakes grip this much less at full wetness (on top of the mud).</summary>
        public const float BridgeWetBrakeLoss = 0.35f;
        public static float BridgeBrakeGrip(float wet) => 1f - BridgeWetBrakeLoss * Math.Max(0f, Math.Min(1f, wet));
        /// <summary>The planks clatter under the wheels about every this many metres.</summary>
        public const float BridgeClatterEvery = 1.6f;
        /// <summary>Clatter jolt: harder the faster (visual and a rumble only, never steering or speed).</summary>
        public static float BridgeClatter(float kmh) => 0.012f + 0.06f * Math.Max(0f, Math.Min(1f, kmh / 40f));
        /// <summary>Waiting for the oncoming vehicle to get off the bridge: thanks and a little score.</summary>
        public const int BridgeYieldScore = 120, BridgeYieldCoins = 5, BridgeCleanScore = 80;
        /// <summary>Waiting means stopped (at or under this speed, m/s) in the wait zone while the bridge is taken.</summary>
        public const float BridgeWaitSpeed = 1.2f;

        // ------------------------------------------------------------------ Divisoria market
        /// <summary>Riders with big shopping bags (two seats) are far more common in Divisoria.</summary>
        // ------------------------------------------------------------------ the San Juanico Bridge (Samar-Leyte)
        /// <summary>
        /// No overtaking on the bridge: in the oncoming lane over the water for longer than this (s) is a
        /// rating hit (the lane change itself is never stopped or changed: steering is untouched).
        /// </summary>
        public const float NoOvertakeGrace = 0.9f;
        /// <summary>Stopped on the deck for this long (s): BAWAL HUMINTO (rating).</summary>
        public const float SjStopSeconds = 2.5f;
        /// <summary>The sea wind under the steel arch: the top speed drops to this share (speed only).</summary>
        public const float ArchWindKeep = 0.88f;
        /// <summary>A whole crossing without a hit, an overtake or a stop on the deck.</summary>
        public const int SanJuanicoCleanScore = 300;
        public static bool OvertakeOnBridge(EnvironmentKind env, float w, int lane, int laneCount, float inLaneFor) =>
            Environments.TwoWay(env) && laneCount == 2 && lane == Environments.OncomingLane && RouteSections.OnSanJuanico(env, w) && inLaneFor > NoOvertakeGrace;

        // ------------------------------------------------------------------ Davao City: the speed-limit zone
        /// <summary>The posted limit (km/h), the speed gun's tolerance, and how long after the sign it starts reading.</summary>
        public const float ZoneLimitKmh = 40f, ZoneToleranceKmh = 5f, ZoneGraceSeconds = 1.5f;
        /// <summary>The jeepney eases down to just under the limit by itself in the zone (like on the wooden bridge).</summary>
        public const float ZoneCruiseKmh = 37f;
        /// <summary>The whole zone driven within the limit.</summary>
        public const int ZoneCleanScore = 120;
        public static bool ZoneTooFast(float kmh) => kmh > ZoneLimitKmh + ZoneToleranceKmh;
        public static float ZoneSpeedFactor(float cruise) => Math.Min(1f, ZoneCruiseKmh / 3.6f / Math.Max(1f, cruise));

        /// <summary>Kadayawan, Davao's harvest festival: the whole of August.</summary>
        public static bool Kadayawan(EnvironmentKind env, DateTime day) => env == EnvironmentKind.Davao && day.Month == 8;

                public static float BayongBoost(EnvironmentKind env) => env == EnvironmentKind.Quiapo ? 2.6f : 1f;
    }

    /// <summary>
    /// "PABILI!" stops: a rider asks you to pull over at a roadside stall (hopia in Binondo,
    /// empanada in Vigan, pili and Bicol Express in Albay, sampaguita in Quiapo). Stop at the
    /// stall with riders on board for a tip. Optional: driving past costs nothing.
    /// </summary>
    public static class PabiliRules
    {
        public const float FirstAt = 420f, SpacingMin = 650f, SpacingMax = 1050f;
        public const int TipCoins = 40, ThanksScore = 150;
        /// <summary>The stall's PARA-style box (m).</summary>
        public const float ZoneLength = 9f;
        /// <summary>The HUD asks this far ahead.</summary>
        public const float AskAhead = 140f;

        public static bool Has(EnvironmentKind env) => RouteSections.Has(env);

        /// <summary>What the stall sells here (empty where there is none: the lahar channel and Divisoria, already one big market).</summary>
        public static string Item(EnvironmentKind env, float w)
        {
            switch (RouteSections.At(env, w))
            {
                case RouteSection.Binondo: return "HOPIA";
                case RouteSection.Intramuros: return "TURON";
                case RouteSection.Vigan: return "EMPANADA";
                case RouteSection.Paoay: return "BAGNET";
                case RouteSection.Bangui: return "CHICHACORN";
                case RouteSection.Quiapo: return "SAMPAGUITA";
                case RouteSection.Albay: return ((int)Math.Floor(w / 500f)) % 2 == 0 ? "PILI" : "BICOL EXPRESS";
                case RouteSection.Barrio: return "SUMAN";
                case RouteSection.Bukid: return "BUKO";
                case RouteSection.Tacloban: return "BINAGOL";
                case RouteSection.Samar: return ((int)Math.Floor(w / 500f)) % 2 == 0 ? "BANIG" : "TINAPA";
                case RouteSection.Poblacion: return "POMELO";
                case RouteSection.Prutasan: return "DURIAN";
                default: return ""; // the San Juanico Bridge: no stalls, no stopping
            }
        }

        /// <summary>During a Mayon ashfall one stall per ash bank sells face masks instead.</summary>
        public const string Mask = "FACE MASK";
        /// <summary>The mask stall stands this far into the ash bank (m).</summary>
        public const float MaskInto = 90f;

        /// <summary>Stall colour (sign board) per item.</summary>
        public static string Color(string item) =>
            item == "HOPIA" ? "#C8102E" : item == "EMPANADA" ? "#E07A1F" : item == "PILI" ? "#8C5A2B" : item == "BICOL EXPRESS" ? "#B3261E" : item == "SAMPAGUITA" ? "#2E7D4F"
            : item == "BAGNET" ? "#9C4A1A" : item == "CHICHACORN" ? "#D9A21B" : item == Mask ? "#2B6CB0"
            : item == "SUMAN" ? "#4E7D3A" : item == "BUKO" ? "#6B8E23"
            : item == "BINAGOL" ? "#6A3D8F" : item == "BANIG" ? "#C8102E" : item == "TINAPA" ? "#8C5A2B" : item == "POMELO" ? "#D68C1B" : item == "DURIAN" ? "#4F6B2A" : "#7A4E2D";
    }

    /// <summary>A planned PABILI stall on the right curb.</summary>
    public sealed class PabiliStop
    {
        public int Id;
        public float At;
        public int Lane;
        public string Item;
        public bool Served, Missed;
    }

    /// <summary>
    /// Ashfall from Mayon (Bicol): stretches where fine ash falls, the view closes in and the
    /// road gets slippery (slower lane changes, like a wet road). Visual + traction only.
    /// </summary>
    public sealed class AshfallBanks
    {
        public const float FirstAt = 1700f, GapMin = 1500f, GapMax = 2600f, LengthMin = 260f, LengthMax = 420f, Ramp = 70f;
        /// <summary>The view never closes in below this (m): traffic must stay visible in time.</summary>
        public const float MinVisibility = 90f;
        /// <summary>Ash on the road counts as this much "wetness" for lane changes.</summary>
        public const float Slippery = 0.6f;
        private readonly List<(float from, float to)> _banks = new List<(float, float)>();
        private readonly GameRandom _rng;
        private readonly bool _on;
        private float _plannedTo;

        public static bool Has(EnvironmentKind env) => env == EnvironmentKind.Bicol;

        public AshfallBanks(int seed, EnvironmentKind env)
        {
            _rng = new GameRandom(seed ^ 0x0A5F);
            _on = Has(env);
            _plannedTo = FirstAt;
        }

        public int Count => _banks.Count;

        /// <summary>"ABO SURVIVOR": score for getting through a whole ash bank without a hit.</summary>
        public const int SurvivorScore = 500;
        /// <summary>Most survivor bonuses a run of <paramref name="distance"/> m can hold (the first bank ends after 1,960 m, then one per 1,760 m at most).</summary>
        public static int MaxSurvivals(float distance) => Math.Max(0, (int)(distance / 1700f));
        /// <summary>Densest ash where ash drifts may lie on the road.</summary>
        public const float DriftFrom = 0.25f;

        /// <summary>The ash banks starting before <paramref name="distance"/> (planned on demand).</summary>
        public IReadOnlyList<(float from, float to)> BanksTo(float distance)
        {
            PlanTo(distance);
            return _banks;
        }

        private void PlanTo(float distance)
        {
            if (!_on) return;
            while (_plannedTo < distance + 1200f)
            {
                float from = _plannedTo + _rng.Range(0f, 250f), to = from + _rng.Range(LengthMin, LengthMax);
                _banks.Add((from, to));
                _plannedTo = to + _rng.Range(GapMin, GapMax);
            }
        }

        /// <summary>0 = clear .. 1 = heavy ashfall.</summary>
        public float DensityAt(float distance)
        {
            if (!_on) return 0f;
            PlanTo(distance);
            foreach (var (from, to) in _banks)
            {
                if (distance < from - Ramp || distance > to + Ramp) continue;
                float t = distance < from ? (distance - (from - Ramp)) / Ramp : distance > to ? ((to + Ramp) - distance) / Ramp : 1f;
                t = Math.Max(0, Math.Min(1, t));
                return t * t * (3 - 2 * t);
            }
            return 0f;
        }

        public static float FogEnd(float baseEnd, float density) => baseEnd + (MinVisibility - baseEnd) * Math.Max(0, Math.Min(1, density));
    }

    /// <summary>
    /// Chinese New Year in Binondo: around the festival the Intramuros &amp; Binondo route gets
    /// lanterns, dragon dances on the road and red ampaw envelopes (score). Dates by the lunar
    /// calendar (Manila time); the festive window runs from 7 days before to 14 days after.
    /// </summary>
    public static class ChineseNewYear
    {
        private static readonly DateTime[] Dates =
        {
            new DateTime(2026, 2, 17), new DateTime(2027, 2, 6), new DateTime(2028, 1, 26), new DateTime(2029, 2, 13),
            new DateTime(2030, 2, 3), new DateTime(2031, 1, 23), new DateTime(2032, 2, 11), new DateTime(2033, 1, 31),
            new DateTime(2034, 2, 19), new DateTime(2035, 2, 8), new DateTime(2036, 1, 28),
        };
        public const int DaysBefore = 7, DaysAfter = 14;
        /// <summary>Score an ampaw envelope gives (in place of a coin's score; coins stay coins).</summary>
        public const int AmpawScore = 60;

        public static bool Active(DateTime manilaDate)
        {
            var d = manilaDate.Date;
            foreach (var cny in Dates)
                if (d >= cny.AddDays(-DaysBefore) && d <= cny.AddDays(DaysAfter)) return true;
            return false;
        }

        /// <summary>The festival's date for the year of <paramref name="manilaDate"/> (or the nearest known).</summary>
        public static DateTime DateFor(DateTime manilaDate)
        {
            foreach (var cny in Dates) if (cny.Year == manilaDate.Year) return cny;
            return Dates[Dates.Length - 1];
        }

        public static bool On(EnvironmentKind env, DateTime manilaDate) => env == EnvironmentKind.Intramuros && Active(manilaDate);
    }

    /// <summary>
    /// Signal No. 3 typhoons ("bagyo"): the strongest weather. During a typhoon spell, gusts
    /// slow the jeepney (head-on wind, never a sideways shove on the steering), roofing sheets
    /// ("yero") blow across the road, fallen trees block lanes, the seaside lane takes storm
    /// waves on coastal roads, and evacuees wait at the stops: carry them for free to safety.
    /// </summary>
    public static class TyphoonRules
    {
        /// <summary>Wetness above this is a full typhoon (rain tops out at 0.6).</summary>
        public const float Threshold = 0.85f;
        public static bool On(float wetness) => wetness >= Threshold;

        /// <summary>Gust strength 0..1 at world distance w (deterministic, rolling bursts).</summary>
        public static float Gust(float w)
        {
            double g = 0.55 + 0.3 * Math.Sin(w / 37.0) + 0.15 * Math.Sin(w / 11.0 + 2.1);
            return (float)Math.Max(0, Math.Min(1, g));
        }

        /// <summary>A head-on gust trims the top speed by up to this share.</summary>
        public const float GustSpeedShare = 0.12f;
        public static float SpeedFactor(float gust, float typhoon) => 1f - GustSpeedShare * Math.Max(0, Math.Min(1, gust)) * Math.Max(0, Math.Min(1, typhoon));
        /// <summary>Wind speed shown on the HUD (km/h): Signal No. 3 is 89–117 km/h, gusts higher.</summary>
        public static int WindKmh(float gust) => 90 + (int)Math.Round(60f * Math.Max(0, Math.Min(1, gust)));

        /// <summary>Riders at a stop during a typhoon are evacuees: no fare, but they count double for the rating.</summary>
        public const int EvacueeRatingEvery = 1;
        /// <summary>Coins paid at the end of a run per evacuee carried ("BAYANI" reward).</summary>
        public const int BayaniCoinsPerEvacuee = 4;
        /// <summary>Most evacuees that pay the reward per run (keeps it inside the server's coin bounds).</summary>
        public const int BayaniMaxEvacuees = 40;
        public static int BayaniCoins(int evacuees) => Math.Max(0, Math.Min(BayaniMaxEvacuees, evacuees)) * BayaniCoinsPerEvacuee;

        /// <summary>Storm waves wash over the seaside lane on the coastal roads.</summary>
        public static bool Waves(EnvironmentKind env, float w) => env == EnvironmentKind.Beach || RouteSections.At(env, w) == RouteSection.Bangui;
        /// <summary>The seaside lane (left on the beach highway, where the sea is).</summary>
        public static int SeaLane(EnvironmentKind env, int laneCount) => 0;
    }
}
