using System.Collections.Generic;
using System.Linq;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Audio;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>The six premium e-jeepneys: unlock rules, perks, digital dashboards and the motor sound.</summary>
    public class EJeepneyTests
    {
        private static readonly string[] Ids = { "eloop", "edilaw", "ekalikasan", "ebus", "ebarangay", "eheritage" };
        private static JeepneyLivery J(string id) => JeepneyCatalog.Get(id);

        [Test]
        public void SixPremiumElectricJeepneys()
        {
            foreach (var id in Ids)
            {
                var j = J(id);
                Assert.AreEqual(id, j.Id);
                Assert.IsTrue(j.Premium && j.ElectricDrive, id);
                Assert.IsTrue(JeepneyPerks.IsElectric(j), id);
                Assert.Less(JeepneyPerks.Smoke(j), 0.01f, id + " has no exhaust");
                Assert.Less(JeepneyPerks.FuelPrice(j), 1f, id + " charges cheaper than diesel");
                StringAssert.StartsWith("ELECTRIC", JeepneyPerks.Text(j), id);
                Assert.AreEqual(DashKind.Electric, DashCluster.For(j), id);
            }
            Assert.AreEqual(Ids.Length, JeepneyCatalog.All.Count(j => j.Premium));
            Assert.IsFalse(J("ejeep").Premium, "the old E-Jeepney is still sold for coins");
            Assert.AreEqual(Ids.Length, Ids.Select(i => J(i).Perk).Distinct().Count(), "each has its own perk");
        }

        [Test]
        public void PremiumJeepneysAreNeverSold()
        {
            var d = SaveValidation.Sanitize(new SaveData { coins = 1000000, gems = 100000 });
            foreach (var id in Ids)
            {
                Assert.IsFalse(Progress.BuyJeepney(d, id), id + ": not for coins");
                Assert.IsFalse(Progress.BuyJeepneyWithGems(d, id), id + ": not for gems");
                Assert.IsFalse(d.Owns(id));
            }
            Assert.AreEqual(1000000, d.coins);
            Assert.AreEqual(100000, d.gems);
        }

        [Test]
        public void ThreeAdsUnlockOneJeepney()
        {
            var d = new SaveData(); d = SaveValidation.Sanitize(d);
            var bus = J("ebus");
            Assert.AreEqual(3, JeepneyPass.AdsLeft(d, bus));
            Assert.IsFalse(JeepneyPass.AddLocal(d, bus));
            Assert.IsFalse(JeepneyPass.AddLocal(d, bus));
            Assert.AreEqual(1, JeepneyPass.AdsLeft(d, bus));
            Assert.IsFalse(d.Owns("ebus"));
            Assert.IsTrue(JeepneyPass.AddLocal(d, bus), "the third ad unlocks it");
            Assert.IsTrue(d.Owns("ebus"));
            Assert.AreEqual(0, JeepneyPass.AdsLeft(d, bus));
            Assert.IsFalse(JeepneyPass.AddLocal(d, bus), "a fourth ad changes nothing");
            Assert.AreEqual(3, JeepneyPass.Watched(d, "ebus"));
            Assert.IsFalse(d.Owns("eloop"), "other jeepneys unaffected");
            Assert.IsFalse(JeepneyPass.AddLocal(d, J("gold")), "coin jeepneys need no ads");
        }

        [Test]
        public void NoAdsUnlocksAllSix()
        {
            var d = new SaveData(); d = SaveValidation.Sanitize(d);
            Progress.GrantProductLocally(d, Products.All.First(p => p.AdFree));
            foreach (var id in Ids) Assert.IsTrue(d.Owns(id), id);
            var e = new SaveData { adFree = true }; e = SaveValidation.Sanitize(e);
            foreach (var id in Ids) Assert.IsTrue(e.Owns(id), "an old No Ads save gets them on load: " + id);
        }

        [Test]
        public void ServerCountsMergeAndNeverGoDown()
        {
            var d = new SaveData(); d = SaveValidation.Sanitize(d);
            JeepneyPass.AddLocal(d, J("eloop"));
            JeepneyPass.AddLocal(d, J("eloop"));
            JeepneyPass.Merge(d, new[] { "eloop:1", "edilaw:3", "gold:3", "nope:2", "bad", null, "ebus:x" });
            Assert.AreEqual(2, JeepneyPass.Watched(d, "eloop"), "the higher count stays");
            Assert.IsTrue(d.Owns("edilaw"), "three ads on the server: owned");
            Assert.IsFalse(d.Owns("gold"), "only premium ids count");
            Assert.AreEqual(0, JeepneyPass.Watched(d, "ebus"));

            var s = SaveValidation.Sanitize(new SaveData { jeepAds = new List<string> { "eloop:9", "eloop:1", "gold:2", "junk", "ebus:0" } });
            CollectionAssert.AreEqual(new[] { "eloop:3" }, s.jeepAds, "clamped, deduplicated, known ids only");
            Assert.IsTrue(s.Owns("eloop"));
        }

        [Test]
        public void PerksDoWhatTheyPromise()
        {
            Assert.Less(JeepneyPerks.DwellFactor(J("eloop")), 1f, "quick boarding");
            Assert.AreEqual(1f, JeepneyPerks.DwellFactor(J("pilipinas")));
            Assert.Greater(JeepneyPerks.BusyStopBonus(J("edilaw")), 0);
            Assert.AreEqual(0, JeepneyPerks.BusyStopBonus(J("eloop")));
            Assert.Greater(JeepneyPerks.FareFactor(J("ekalikasan"), false, EnvironmentKind.Nayon), 1f, "clean air in the province");
            Assert.AreEqual(1f, JeepneyPerks.FareFactor(J("ekalikasan"), false, EnvironmentKind.Manila));
            Assert.Greater(JeepneyPerks.FareFactor(J("eheritage"), false, EnvironmentKind.Intramuros), 1f);
            Assert.Greater(JeepneyPerks.Efficiency(J("ebus")), 1f, "long range");
            Assert.Less(JeepneyPerks.FuelPrice(J("ebarangay")), JeepneyPerks.FuelPrice(J("eloop")), "the cheapest to charge");
            Assert.AreEqual(8, J("ebus").CapacityBonus, "the bus seats as many as the minibus");

            var cfg = new BalanceConfig();
            var normal = new FuelTank(cfg); var bus = new FuelTank(cfg) { Efficiency = JeepneyPerks.Efficiency(J("ebus")) };
            for (int i = 0; i < 100; i++) { normal.Burn(10f, true, 0.1f); bus.Burn(10f, true, 0.1f); }
            Assert.Greater(bus.Fuel, normal.Fuel, "the e-bus goes further on a charge");
        }

        [Test]
        public void EveryElectricJeepneyHumsAndTheModernPuvsShowTheDigitalCluster()
        {
            foreach (var j in JeepneyCatalog.All)
            {
                var k = DashCluster.For(j);
                if (JeepneyPerks.IsElectric(j)) { Assert.AreEqual(DashKind.Electric, k, j.Id); Assert.AreEqual(EngineSound.Electric, JeepneyPerks.EngineSoundFor(j), j.Id); }
                else if (j.Style == JeepneyStyle.Modern) Assert.AreEqual(DashKind.Diesel, k, j.Id);
                else Assert.AreEqual(DashKind.Needle, k, j.Id + " keeps the round gauge");
            }
        }

        [Test]
        public void DashboardShowsTheReadout()
        {
            var cells = new List<DashCluster.Cell>();
            var r = new DashReadout { Speed = 13f, Kmh = 47f, Energy = 0.68f, RangeKm = 31f, PowerKw = 36f, OdoKm = 12384f, TripKm = 4.7f, Riders = 12, Seats = 16, StationM = 1240f, StopM = 180f, Hour = 17.5f };
            DashCluster.Compute(DashKind.Electric, r, cells);
            var keys = cells.Select(c => c.Key).ToList();
            CollectionAssert.AreEquivalent(DashCluster.Keys(DashKind.Electric).ToList(), keys, "every slot gets a cell");
            Assert.AreEqual(keys.Count, keys.Distinct().Count(), "one cell per slot");
            foreach (var c in cells)
            {
                Assert.That(c.U, Is.InRange(0f, 1f), c.Key);
                Assert.That(c.V, Is.InRange(-1f, 0f), c.Key);
                Assert.IsTrue(c.Tint.StartsWith("#") && c.Tint.Length == 7, c.Key);
            }
            string Digits(string id) => string.Concat(cells.Where(c => c.Key.Contains("#" + id)).Select(c => { int n = (int)System.Math.Round(c.U * DashCluster.DigitCells); return n == DashCluster.Blank ? " " : n == DashCluster.Dash ? "-" : n.ToString(); }));
            Assert.AreEqual(" 47", Digits("speed"));
            Assert.AreEqual("012384", Digits("odo"));
            Assert.AreEqual("0047", Digits("trip"), "tenths of a km");
            Assert.AreEqual("1730", Digits("clock"));

            DashCluster.Compute(DashKind.Diesel, r, cells);
            CollectionAssert.AreEquivalent(DashCluster.Keys(DashKind.Diesel).ToList(), cells.Select(c => c.Key).ToList());
        }

        [Test]
        public void DashboardEdgeCases()
        {
            var a = new int[3];
            DashCluster.DigitsOf(0, a); CollectionAssert.AreEqual(new[] { DashCluster.Blank, DashCluster.Blank, 0 }, a);
            DashCluster.DigitsOf(4321, a); CollectionAssert.AreEqual(new[] { 9, 9, 9 }, a, "pinned, never wraps");
            DashCluster.DigitsOf(-1, a); CollectionAssert.AreEqual(new[] { DashCluster.Dash, DashCluster.Dash, DashCluster.Dash }, a, "unknown distance");
            var c = new int[4];
            DashCluster.ClockOf(25.25f, c); CollectionAssert.AreEqual(new[] { 0, 1, 1, 5 }, c);
            DashCluster.ClockOf(float.NaN, c); CollectionAssert.AreEqual(new[] { 0, 0, 0, 0 }, c);
            Assert.AreEqual(0, DashCluster.Frame(0f));
            Assert.AreEqual(1, DashCluster.Frame(0.001f), "a sliver still shows");
            Assert.AreEqual(DashCluster.Frames - 1, DashCluster.Frame(5f));
            Assert.AreEqual(0, DashCluster.Frame(float.NaN));
            Assert.AreEqual(12, DashCluster.PowerBarFrame(0f));
            Assert.AreEqual(24, DashCluster.PowerBarFrame(500f));
            Assert.AreEqual(0, DashCluster.PowerBarFrame(-500f));
            Assert.AreEqual(2, DashCluster.EnergyState(0.05f));
            Assert.AreEqual(1, DashCluster.EnergyState(0.2f));
            Assert.AreEqual(0, DashCluster.EnergyState(0.5f));
            Assert.Less(DashCluster.PowerKw(15f, false, true, false), 0f, "regen when braking");
            Assert.Greater(DashCluster.PowerKw(5f, true, false, true), DashCluster.PowerKw(5f, true, false, false), "pulling away draws more");
            Assert.AreEqual(0f, DashCluster.PowerKw(0f, false, false, false));
            var cfg = new BalanceConfig();
            Assert.Greater(DashCluster.RangeKm(cfg.fuelCapacity, cfg, 1.3f), DashCluster.RangeKm(cfg.fuelCapacity, cfg, 1f));
            Assert.AreEqual(0f, DashCluster.RangeKm(-5f, cfg));
        }

        [Test]
        public void MotorSoundIsBoundedAndRises()
        {
            var syn = new ElectricMotorSynth(44100);
            var buf = new float[4410];
            float Rms() { double s = 0; foreach (var x in buf) { Assert.IsFalse(float.IsNaN(x) || float.IsInfinity(x)); Assert.LessOrEqual(System.Math.Abs(x), 1f); s += x * x; } return (float)System.Math.Sqrt(s / buf.Length); }
            float Crossings() { int n = 0; for (int i = 1; i < buf.Length; i++) if (buf[i - 1] < 0f != buf[i] < 0f) n++; return n; }
            syn.TargetSpeed = 0f; syn.TargetLoad = 0.08f;
            for (int i = 0; i < 10; i++) syn.Render(buf, 0, buf.Length);
            float idle = Rms();
            Assert.Greater(idle, 0.001f, "a soft READY hum at a standstill");
            syn.TargetSpeed = 1f; syn.TargetLoad = 1f;
            for (int i = 0; i < 30; i++) syn.Render(buf, 0, buf.Length);
            Assert.Greater(Rms(), idle, "louder under load");
            float fast = Crossings();
            syn.TargetSpeed = 0.3f; syn.TargetLoad = 0.08f;
            for (int i = 0; i < 30; i++) syn.Render(buf, 0, buf.Length);
            Assert.Greater(fast, Crossings(), "the whine pitch follows the speed");
            syn.TargetRegen = 1f; syn.Surge();
            for (int i = 0; i < 30; i++) syn.Render(buf, 0, buf.Length);
            Rms();
            syn.Reset();
            syn.Render(buf, 0, buf.Length);
            Rms();
            Assert.AreEqual(0f, ElectricMotorSynth.SpeedFraction(0f));
            Assert.AreEqual(1f, ElectricMotorSynth.SpeedFraction(-100f));
        }
    }
}
