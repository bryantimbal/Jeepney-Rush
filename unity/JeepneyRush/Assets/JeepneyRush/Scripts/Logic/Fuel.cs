using System;

namespace JeepneyRush.Logic
{
    /// <summary>A roadside gas station ("gasolinahan") with a refuelling pad in the right curb lane.</summary>
    public sealed class GasStation
    {
        public int Id;
        /// <summary>World distance (metres since the run started) of the pad centre.</summary>
        public float At;
        public int Lane;
        public bool Resolved;
    }

    /// <summary>The jeepney's diesel tank: burns per metre (more on GAS) plus a little while idling.</summary>
    public sealed class FuelTank
    {
        private readonly BalanceConfig _cfg;
        public float Capacity { get; }
        public float Fuel { get; private set; }
        public float Fraction => Capacity > 0 ? Fuel / Capacity : 0;
        public bool Empty => Fuel <= 0f;
        public bool Low => Fraction <= _cfg.fuelLowFraction;
        /// <summary>Range multiplier: energy used per metre is divided by this (Metro E-Bus big battery).</summary>
        public float Efficiency = 1f;

        public FuelTank(BalanceConfig cfg)
        {
            _cfg = cfg;
            Capacity = Math.Max(1f, cfg.fuelCapacity);
            Fuel = Capacity;
        }

        /// <summary>Burns fuel for <paramref name="metres"/> driven (forward or reverse) over <paramref name="dt"/> seconds.</summary>
        public void Burn(float metres, bool gas, float dt)
        {
            float use = (Math.Abs(metres) * _cfg.fuelPerMetre * (gas ? _cfg.fuelGasFactor : 1f) + Math.Max(0, dt) * _cfg.fuelIdlePerSecond) / Math.Max(0.5f, Efficiency);
            Fuel = Math.Max(0f, Fuel - use);
        }

        /// <summary>Sets the tank to a fraction of its capacity (the guided first ride starts half full).</summary>
        public void SetFraction(float f) => Fuel = Capacity * Math.Max(0f, Math.Min(1f, f));
        public void Add(float litres) => Fuel = Math.Min(Capacity, Fuel + Math.Max(0, litres));

        /// <summary>Metres a full tank lasts while always holding GAS (worst case).</summary>
        public static float RangeOnGas(BalanceConfig cfg) => cfg.fuelCapacity / (cfg.fuelPerMetre * cfg.fuelGasFactor);
    }

    public struct RefuelQuote
    {
        /// <summary>Litres paid for with this run's coins.</summary>
        public float Paid;
        /// <summary>Litres given on credit ("utang muna") when you can't afford enough to reach the next station.</summary>
        public float Credit;
        public int Cost;
        public float Total => Paid + Credit;
    }

    public static class FuelRules
    {
        /// <summary>
        /// Fill-up at a station: as much as the run's coins can buy; if that leaves the tank
        /// below <see cref="BalanceConfig.fuelCreditFraction"/>, the attendant tops it up to
        /// that level on credit so a broke driver is never stranded right after a station.
        /// </summary>
        public static RefuelQuote Quote(float fuel, float capacity, int coins, BalanceConfig cfg, float priceFactor = 1f)
        {
            var q = new RefuelQuote();
            float need = Math.Max(0, capacity - fuel);
            float price = Math.Max(0.0001f, cfg.fuelPricePerLitre * Math.Max(0.05f, priceFactor)); // electric jeepneys pay half
            q.Paid = Math.Min(need, Math.Max(0, coins) / price);
            q.Cost = Math.Min(Math.Max(0, coins), (int)Math.Ceiling(q.Paid * price - 1e-4));
            float floor = capacity * cfg.fuelCreditFraction;
            if (fuel + q.Paid < floor) q.Credit = floor - fuel - q.Paid;
            return q;
        }
    }
}

namespace JeepneyRush.Logic
{
    /// <summary>
    /// LIBRENG GAS · Fuel Subsidy: a floating gas container on the road that tops up the tank for free.
    /// Two always float over the San Juanico Bridge (2.16 km with no station), and on every route one may
    /// float about halfway between two gas stations. Placed by the road's seed (never by how much gas you
    /// have), so a Daily Challenge road is the same for everyone. Stations stay the main way to fill up.
    /// </summary>
    public static class FreeGas
    {
        public const string Label = "LIBRENG GAS · Fuel Subsidy";
        /// <summary>E-Jeepney: the same subsidy, as a charge.</summary>
        public const string BatteryLabel = "LIBRENG KARGA · Charge Subsidy";
        /// <summary>Litres from each container on the San Juanico Bridge.</summary>
        public const float BridgeLitres = 30f;
        /// <summary>Litres from a container between stations.</summary>
        public const float RoadLitres = 15f;
        /// <summary>Chance a container floats between two stations.</summary>
        public const double RoadChance = 0.7;
        /// <summary>Coins instead when the tank is already (nearly) full.</summary>
        public const int FullTankCoins = 15;
        /// <summary>A container between stations that finds no clear spot within this many metres is skipped.</summary>
        public const float GiveUpAfter = 300f;

        /// <summary>Litres actually added to a tank holding <paramref name="fuel"/> of <paramref name="capacity"/>.</summary>
        public static float Added(float fuel, float capacity, float litres) => System.Math.Max(0f, System.Math.Min(litres, capacity - fuel));

        /// <summary>The tank takes less than this: coins instead.</summary>
        public const float FullBelow = 1f;
    }
}
