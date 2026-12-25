using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>Pasada Fever meter and the agawan ng pasahero race rules.</summary>
    public class FeverAgawanTests
    {
        [Test]
        public void FeverFillsFromGoodDrivingAndRunsEightSeconds()
        {
            var f = new FeverMeter();
            Assert.AreEqual(1, f.Multiplier);
            int n = 0;
            while (!f.Add(FeverSource.NearMiss)) { n++; Assert.Less(n, 100); }
            Assert.AreEqual(17, n + 1, "17 near misses fill it from empty");
            Assert.IsTrue(f.Active);
            Assert.AreEqual(2, f.Multiplier);
            Assert.AreEqual(1, f.Activations);
            Assert.IsFalse(f.Add(FeverSource.NearMiss), "gains don't stack while it runs");
            Assert.AreEqual(FeverMeter.Duration, f.TimeLeft, 1e-4);
            Assert.IsFalse(f.Tick(4f));
            Assert.AreEqual(0.5f, f.Value, 1e-4, "the meter drains as the timer");
            Assert.IsTrue(f.Tick(4.01f));
            Assert.IsFalse(f.Active);
            Assert.AreEqual(1, f.Multiplier);
            Assert.AreEqual(0f, f.Value);
        }

        [Test]
        public void CrashesDrainTheMeterAndCutTheFeverShort()
        {
            var f = new FeverMeter();
            for (int i = 0; i < 10; i++) f.Add(FeverSource.Served);
            Assert.AreEqual(0.5f, f.Value, 1e-4);
            f.Add(FeverSource.Crash);
            Assert.AreEqual(0.2f, f.Value, 1e-4);
            f.Add(FeverSource.Crash);
            Assert.AreEqual(0f, f.Value, "never below empty");
            for (int i = 0; i < 5; i++) f.Add(FeverSource.RaceWon);
            Assert.IsTrue(f.Active);
            f.Add(FeverSource.Crash);
            Assert.AreEqual(FeverMeter.Duration - FeverMeter.CrashCut, f.TimeLeft, 1e-4);
            f.Reset();
            Assert.IsFalse(f.Active);
            Assert.AreEqual(0, f.Activations);
        }

        [Test]
        public void AGoodRunFillsTheFeverOnceOrTwice()
        {
            float total = 10 * FeverMeter.Gain(FeverSource.NearMiss) + 60 * FeverMeter.Gain(FeverSource.Overtake) + 10 * FeverMeter.Gain(FeverSource.Served)
                + 8 * FeverMeter.Gain(FeverSource.Smooth) + 150 * FeverMeter.Gain(FeverSource.Coin) + 5 * FeverMeter.Gain(FeverSource.PowerUp);
            Assert.That(total, Is.InRange(1.5f, 3f));
        }

        [Test]
        public void RivalsOnlyOnMultiLaneCityRoads()
        {
            foreach (EnvironmentKind env in System.Enum.GetValues(typeof(EnvironmentKind)))
            {
                var cfg = Environments.ApplyLanes(new BalanceConfig(), env);
                Assert.AreEqual(!Environments.TwoWay(env) && cfg.laneCount >= 3, RivalRules.Allowed(env, cfg.laneCount), env.ToString()); // Intramuros' narrow two-lane streets: no rival
            }
        }

        [Test]
        public void CruisingLosesTheRaceButGasWinsIt()
        {
            var cfg = new BalanceConfig();
            foreach (float v in new[] { 10f, 16f, cfg.maxSpeed })
            {
                float rival = RivalRules.RivalArrival(RivalRules.StopAhead, cfg.stopZoneLength, cfg.playerHalfLength, v);
                float cruise = RivalRules.PlayerArrival(RivalRules.StopAhead, cfg.stopZoneLength, cfg.playerHalfLength, v);
                float gas = RivalRules.PlayerArrival(RivalRules.StopAhead, cfg.stopZoneLength, cfg.playerHalfLength, v * cfg.gasMultiplier);
                Assert.Less(rival, cruise, $"at {v} m/s cruising, the rival gets there first");
                Assert.Less(gas, rival - 1.0f, $"at {v} m/s on GAS you beat it with time to cut in");
                Assert.Greater(RivalRules.SpawnFront(RivalRules.StopAhead - RivalRules.Window, cfg.stopZoneLength, cfg.playerHalfLength), 100f, "it appears well ahead");
                // the window edges keep the same order
                foreach (float ahead in new[] { RivalRules.StopAhead - RivalRules.Window, RivalRules.StopAhead + RivalRules.Window })
                    Assert.Less(RivalRules.PlayerArrival(ahead, cfg.stopZoneLength, cfg.playerHalfLength, v * cfg.gasMultiplier),
                        RivalRules.RivalArrival(ahead, cfg.stopZoneLength, cfg.playerHalfLength, v) - 1.0f);
            }
            Assert.IsFalse(HazardCatalog.Get(HazardKind.RivalJeepney).Soft);
            Assert.IsTrue(HazardCatalog.IsMoving(HazardKind.RivalJeepney));
            Assert.IsFalse(HazardCatalog.StepsAsideOnHorn(HazardKind.RivalJeepney));
        }
    }
}
