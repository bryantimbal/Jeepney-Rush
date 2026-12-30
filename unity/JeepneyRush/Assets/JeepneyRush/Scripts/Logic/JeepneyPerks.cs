using System;

namespace JeepneyRush.Logic
{
    /// <summary>Special ability of a jeepney (the new modern PUVs).</summary>
    public enum JeepneyPerk { None, Aircon, Electric, BigCapacity, Heritage, Airport, NightOwl,
        // appended (premium e-jeepneys; their battery comes from JeepneyLivery.ElectricDrive)
        QuickBoard, BusyStops, CleanAir, LongRange, Barangay, HeritageRoute }

    /// <summary>The jeepney's engine sound (see <see cref="JeepneyPerks.EngineSoundFor"/>).</summary>
    public enum EngineSound { Recorded, Synth, Silent,
        /// <summary>Electric motor: whine that rises with speed, inverter shimmer on GAS, regen whine-down when braking.</summary>
        Electric }

    /// <summary>
    /// Jeepney perks and emissions (engine-free rules, also used by the garage text):
    ///  • Aircon PUJ – riders stay patient longer in traffic (complaints come slower)
    ///  • E-Jeepney – charging/fuel stops cost half; no smoke and a silent motor
    ///  • Modern Minibus – the most seats (the catalog stats), slower lane changes
    ///  • Retro-Modern "Sarao" – more barkers call riders, and riders tip more
    ///  • Airport Express – balikbayans board twice as often
    ///  • Night Owl – +10 % fares after dark
    /// Premium e-jeepneys (ElectricDrive: battery, half-price charging, no smoke, electric motor sound) add:
    ///  • E-Loop Shuttle – riders hop on faster at PARA stops
    ///  • Dilaw Retro – one more rider waits at busy stops
    ///  • Kalikasan – +10 % fares on the countryside routes (Nayon, Beach, Bicol)
    ///  • Metro E-Bus – 30 % more range per charge
    ///  • Barangay E-Loop – cheapest to charge (a third of the price)
    ///  • Heritage E-Jeep – +15 % fares in Intramuros and Ilocos
    /// Every modern / closed-body PUV is cleaner and quieter than an old diesel jeepney.
    /// </summary>
    public static class JeepneyPerks
    {
        public const float AirconPatience = 1.6f;      // complaint interval multiplier
        public const int AirconExtraComplaints = 2;    // complaints before anyone walks off
        public const float ElectricFuelPrice = 0.5f;   // fuel price multiplier
        public const float HeritageBarkerBonus = 0.25f;
        public const float HeritageTip = 1.25f;
        public const float AirportBalikbayan = 2f;
        public const float NightOwlFare = 0.10f;
        public const float QuickBoardDwell = 0.6f;     // stop dwell multiplier
        public const int BusyStopFrom = 3, BusyStopExtra = 1;
        public const float CleanAirFare = 0.10f;
        public const float LongRangeEfficiency = 1.3f;
        public const float BarangayFuelPrice = 0.35f;
        public const float HeritageRouteFare = 0.15f;

        /// <summary>Runs on a battery: the E-Jeepney and every premium e-jeepney.</summary>
        public static bool IsElectric(JeepneyLivery j) => j != null && (j.Perk == JeepneyPerk.Electric || j.ElectricDrive);

        public static bool LowEmission(JeepneyLivery j) => j != null && (j.Style == JeepneyStyle.Modern || j.ClosedBody);

        /// <summary>Exhaust smoke amount (1 = old diesel jeepney).</summary>
        public static float Smoke(JeepneyLivery j) => IsElectric(j) ? 0f : LowEmission(j) ? 0.2f : 1f;

        /// <summary>Engine loudness (1 = old diesel jeepney).</summary>
        /// <summary>
        /// Which engine sound a jeepney has: classic jeepneys use the real recordings (engine loop,
        /// pull-away, rev, brake whistle), the modern PUVs keep the original synthesised diesel and
        /// brake, and the E-Jeepney's motor is silent (no rev, no pull-away, no cough).
        /// </summary>
        public static EngineSound EngineSoundFor(JeepneyLivery j) =>
            IsElectric(j) ? EngineSound.Electric : LowEmission(j) ? EngineSound.Synth : EngineSound.Recorded;

        public static float EngineVolume(JeepneyLivery j) => IsElectric(j) ? 0.55f : LowEmission(j) ? 0.6f : 1f;

        /// <summary>The E-Jeepney runs on a battery: it charges at the station's EV chargers instead of buying diesel.</summary>
        public static bool UsesBattery(JeepneyLivery j) => IsElectric(j);
        public static float FuelPrice(JeepneyLivery j) => j?.Perk == JeepneyPerk.Barangay ? BarangayFuelPrice : IsElectric(j) ? ElectricFuelPrice : 1f;
        /// <summary>Range multiplier (energy used per metre is divided by this).</summary>
        public static float Efficiency(JeepneyLivery j) => j?.Perk == JeepneyPerk.LongRange ? LongRangeEfficiency : 1f;
        /// <summary>Stop dwell multiplier (riders hop on faster).</summary>
        public static float DwellFactor(JeepneyLivery j) => j?.Perk == JeepneyPerk.QuickBoard ? QuickBoardDwell : 1f;
        /// <summary>Extra riders waiting at a busy stop (one with at least <see cref="BusyStopFrom"/> waiting).</summary>
        public static int BusyStopBonus(JeepneyLivery j) => j?.Perk == JeepneyPerk.BusyStops ? BusyStopExtra : 0;
        public static float Patience(JeepneyLivery j) => j?.Perk == JeepneyPerk.Aircon ? AirconPatience : 1f;
        public static int ExtraComplaints(JeepneyLivery j) => j?.Perk == JeepneyPerk.Aircon ? AirconExtraComplaints : 0;
        public static float BarkerBonus(JeepneyLivery j) => j?.Perk == JeepneyPerk.Heritage ? HeritageBarkerBonus : 0f;
        public static float TipMultiplier(JeepneyLivery j) => j?.Perk == JeepneyPerk.Heritage ? HeritageTip : 1f;
        public static float BalikbayanBoost(JeepneyLivery j) => j?.Perk == JeepneyPerk.Airport ? AirportBalikbayan : 1f;
        public static float FareFactor(JeepneyLivery j, bool night) => j?.Perk == JeepneyPerk.NightOwl && night ? 1f + NightOwlFare : 1f;
        public static float FareFactor(JeepneyLivery j, bool night, EnvironmentKind env)
        {
            float f = FareFactor(j, night);
            if (j?.Perk == JeepneyPerk.CleanAir && (env == EnvironmentKind.Nayon || env == EnvironmentKind.Beach || env == EnvironmentKind.Bicol)) f *= 1f + CleanAirFare;
            if (j?.Perk == JeepneyPerk.HeritageRoute && (env == EnvironmentKind.Intramuros || env == EnvironmentKind.Ilocos)) f *= 1f + HeritageRouteFare;
            return f;
        }

        /// <summary>Garage text for the perk (null = none).</summary>
        public static string Text(JeepneyLivery j)
        {
            string own = PerkText(j);
            if (j != null && j.ElectricDrive) return "ELECTRIC: half-price charging, no smoke" + (own != null ? " · " + own : "");
            return own;
        }

        private static string PerkText(JeepneyLivery j)
        {
            switch (j?.Perk ?? JeepneyPerk.None)
            {
                case JeepneyPerk.Aircon: return "AIRCON: riders stay patient longer in traffic";
                case JeepneyPerk.Electric: return "ELECTRIC: charging costs half · no smoke, quiet";
                case JeepneyPerk.BigCapacity: return "MINIBUS: most seats, slower lane changes";
                case JeepneyPerk.Heritage: return "CROWD FAVORITE: more barkers, bigger tips";
                case JeepneyPerk.Airport: return "AIRPORT: balikbayans board twice as often";
                case JeepneyPerk.NightOwl: return "NIGHT OWL: +10% fares after dark";
                case JeepneyPerk.QuickBoard: return "QUICK BOARDING: riders hop on faster at PARA stops";
                case JeepneyPerk.BusyStops: return "CROWD PULLER: +1 rider at busy stops";
                case JeepneyPerk.CleanAir: return "CLEAN AIR: +10% fares on Nayon, Beach and Bicol";
                case JeepneyPerk.LongRange: return "BIG BATTERY: +30% range per charge";
                case JeepneyPerk.Barangay: return "BARANGAY: cheapest to charge of all";
                case JeepneyPerk.HeritageRoute: return "HERITAGE: +15% fares in Intramuros and Ilocos";
                default: return LowEmission(j) ? "Modern engine: less smoke, less noise" : null;
            }
        }
    }
}
