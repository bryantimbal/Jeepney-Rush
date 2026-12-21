namespace JeepneyRush.Logic
{
    /// <summary>
    /// What the jeepney runs on. Diesel and petrol jeepneys fill up at the pumps; the
    /// E-Jeepney runs on a battery and plugs in at the station's EV chargers. Same tank
    /// mechanics (range, cost, credit), different words, pad colour and sounds.
    /// </summary>
    public sealed class EnergyWords
    {
        public bool Battery;
        /// <summary>HUD gauge label.</summary>
        public string Gauge;
        /// <summary>"GAS STATION" / "CHARGING" (HUD distance line, banners).</summary>
        public string Station;
        /// <summary>Upcoming station banner word.</summary>
        public string StationAhead;
        public string StopTo;
        public string Filling;
        public string Ask;
        public string Low;
        public string Empty;
        public string Stalled;
        public string RiderNag;
        /// <summary>Cost word in the HUD fare line and floats ("GAS" / "KURYENTE").</summary>
        public string CostWord;
        /// <summary>Receipt line on the results screen.</summary>
        public string ReceiptLine;
        public string AlreadyFull;
        public string[] PriceGrumbles;
        /// <summary>"{0}" = what is left of the earnings.</summary>
        public string[] KitaGrumbles;

        public static readonly EnergyWords Fuel = new EnergyWords
        {
            Gauge = "GAS", Station = "GAS STATION", StationAhead = "GASOLINAHAN", StopTo = "STOP TO REFUEL",
            Filling = "NAGPAPAGASOLINA...", Ask = "PA-FULL TANK PO!", Low = "PAUBOS NA ANG GAS!", Empty = "UBOS ANG GAS!",
            Stalled = "TIRIK! UBOS ANG GAS", RiderNag = "KUYA, MAGPA-GAS KA NA!", CostWord = "GAS", ReceiptLine = "Gas",
            AlreadyFull = "PUNO PA ANG TANGKE!", PriceGrumbles = Lines.GasPrice, KitaGrumbles = Lines.GasKita,
        };

        public static readonly EnergyWords Electric = new EnergyWords
        {
            Battery = true,
            Gauge = "BATT", Station = "CHARGING", StationAhead = "EV CHARGING", StopTo = "STOP TO CHARGE",
            Filling = "NAGCHA-CHARGE...", Ask = "PA-FULL CHARGE PO!", Low = "LOWBAT NA!", Empty = "LOWBAT! UBOS ANG BATTERY",
            Stalled = "TIRIK! DEAD BATT", RiderNag = "KUYA, MAGPA-CHARGE KA NA!", CostWord = "KURYENTE", ReceiptLine = "Kuryente",
            AlreadyFull = "FULL CHARGE PA!", PriceGrumbles = Lines.PowerPrice, KitaGrumbles = Lines.PowerKita,
        };

        public static EnergyWords For(JeepneyLivery j) => JeepneyPerks.UsesBattery(j) ? Electric : Fuel;
        public static EnergyWords For(bool battery) => battery ? Electric : Fuel;

        /// <summary>Float after a top-up: litres for a tank, percent for a battery.</summary>
        public string Filled(float units, float capacity, int cost, bool credit)
        {
            if (Battery)
            {
                int pct = capacity > 0 ? (int)System.Math.Round(units / capacity * 100f) : 0;
                return credit ? $"UTANG MUNA! +{pct}% CHARGE" : $"FULL CHARGE! +{pct}% · KURYENTE -{cost} SA KITA";
            }
            int litres = (int)System.Math.Round(units);
            return credit ? $"UTANG MUNA! +{litres} L" : $"FULL TANK! +{litres} L · GAS -{cost} SA KITA";
        }
    }
}
