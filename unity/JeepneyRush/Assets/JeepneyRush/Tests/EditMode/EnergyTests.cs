using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class EnergyTests
    {
        [Test]
        public void OnlyTheElectricJeepneysRunOnABattery()
        {
            foreach (var j in JeepneyCatalog.All)
            {
                bool battery = j.Perk == JeepneyPerk.Electric || j.ElectricDrive;
                Assert.AreEqual(battery, JeepneyPerks.UsesBattery(j), j.Id);
                Assert.AreEqual(battery, EnergyWords.For(j).Battery, j.Id);
            }
            Assert.IsTrue(JeepneyPerks.UsesBattery(JeepneyCatalog.Get("ejeep")));
            foreach (var id in new[] { "eloop", "edilaw", "ekalikasan", "ebus", "ebarangay", "eheritage" })
                Assert.IsTrue(JeepneyPerks.UsesBattery(JeepneyCatalog.Get(id)), id + " charges, never fuels");
            Assert.IsFalse(JeepneyPerks.UsesBattery(JeepneyCatalog.Get("modern")), "the diesel modern PUV fuels up");
        }

        [Test]
        public void BatteryWordsNeverMentionGasOrDiesel()
        {
            var e = EnergyWords.Electric;
            foreach (var s in new[] { e.Gauge, e.Station, e.StationAhead, e.StopTo, e.Filling, e.Ask, e.Low, e.Empty, e.Stalled, e.RiderNag, e.CostWord, e.ReceiptLine, e.AlreadyFull, e.Filled(30, 60, 12, false), e.Filled(30, 60, 0, true) })
            {
                StringAssert.DoesNotContain("GAS", s.ToUpperInvariant());
                StringAssert.DoesNotContain("DIESEL", s.ToUpperInvariant());
                StringAssert.DoesNotContain("TANK", s.ToUpperInvariant());
            }
            foreach (var s in e.PriceGrumbles) { StringAssert.DoesNotContain("GASOLINA", s); StringAssert.DoesNotContain("ROLLBACK", s); }
            foreach (var s in e.KitaGrumbles) { StringAssert.DoesNotContain("GAS", s); }
            StringAssert.Contains("50%", e.Filled(30, 60, 12, false));
            StringAssert.Contains("+30 L", EnergyWords.Fuel.Filled(30, 60, 12, false));
        }

        [Test]
        public void StationsHaveEvChargersAndAGreenChargePad()
        {
            var st = PropBuilder.GasStation(3.2f, 2.7f, 14f);
            Assert.Contains("utex:ev_sign", st.SubmeshKeys);
            var pad = PropBuilder.GasPad(3.2f, 2.7f, 14f, true);
            Assert.Contains("utexa:ev_label", pad.SubmeshKeys);
            Assert.IsFalse(pad.SubmeshKeys.Contains("utexa:gas_label"));
            Assert.Contains("utexa:ev_label", PropBuilder.GasMarker(true).SubmeshKeys);
            Assert.Contains("utexa:gas_label", PropBuilder.GasPad(3.2f, 2.7f, 14f).SubmeshKeys);
        }
    }
}
