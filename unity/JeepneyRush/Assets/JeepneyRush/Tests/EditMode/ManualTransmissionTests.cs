using JeepneyRush.Logic;
using JeepneyRush.Logic.Audio;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class ManualTransmissionTests
    {
        private static float SpeedAtRpm(float rpm, int gear) => rpm / JeepneyDrivetrain.RpmAt(1f, gear);

        [Test]
        public void OnlyClassicDieselJeepneysHaveManual()
        {
            foreach (var j in JeepneyCatalog.All)
            {
                bool expected = j.Style == JeepneyStyle.Classic && !JeepneyPerks.IsElectric(j);
                Assert.AreEqual(expected, ManualRules.Available(j), j.Id);
            }
            Assert.IsTrue(ManualRules.Available(JeepneyCatalog.Get("pilipinas")));
            Assert.IsTrue(ManualRules.Available(JeepneyCatalog.Get("cogeo")));
            foreach (var id in new[] { "modern", "ejeep", "edilaw", "ekalikasan", "eheritage", "ebus", "minibus" })
                Assert.IsFalse(ManualRules.Available(JeepneyCatalog.Get(id)), id);
            Assert.IsFalse(ManualRules.Active(false, JeepneyCatalog.Get("pilipinas")), "automatic unless chosen");
            Assert.IsFalse(ManualRules.Active(true, JeepneyCatalog.Get("modern")), "modern PUVs stay automatic");
        }

        [Test]
        public void GearsCoverTheGamesSpeedRange()
        {
            var cfg = new BalanceConfig();
            for (int g = 1; g < 5; g++) Assert.Less(ManualRules.TopSpeed(g), ManualRules.TopSpeed(g + 1));
            Assert.Less(ManualRules.TopSpeed(1), cfg.startSpeed, "1st alone can't keep up with traffic: shift up");
            Assert.GreaterOrEqual(ManualRules.TopSpeed(5), cfg.maxSpeed * cfg.gasMultiplier, "5th reaches the top speed with GAS");
            Assert.AreEqual(0f, ManualRules.TopSpeed(0));
        }

        [Test]
        public void PullIsStrongInTheBandAndWeakWhenLugging()
        {
            Assert.AreEqual(1f, ManualRules.Pull(1, 0f), "1st always pulls away");
            Assert.Less(ManualRules.Pull(2, 0f), 1f, "2nd crawls away");
            Assert.Greater(ManualRules.Pull(2, 0f), ManualRules.Pull(4, 1f));
            Assert.AreEqual(1f, ManualRules.Pull(3, SpeedAtRpm(2000, 3)), 1e-4);
            Assert.Less(ManualRules.Pull(5, SpeedAtRpm(900, 5)), 0.5f, "lugging in 5th");
            Assert.Less(ManualRules.Pull(3, SpeedAtRpm(3100, 3)), 0.7f, "out of breath at the red line");
            Assert.AreEqual(0f, ManualRules.Pull(0, 10f), "neutral");
        }

        [Test]
        public void ShiftingUpAndDownAndGrinding()
        {
            var g = new ManualGearbox();
            Assert.AreEqual(1, g.Gear);
            Assert.AreEqual(GearShift.Ok, g.Up(SpeedAtRpm(1600, 1)));
            Assert.AreEqual(2, g.Gear);
            // at 2500 rpm in 4th, 1st would be far past the red line
            g.Select(4, 0f);
            float v = SpeedAtRpm(2500, 4);
            Assert.AreEqual(GearShift.Grind, g.Select(1, v));
            Assert.AreEqual(4, g.Gear, "the stick bounces back");
            Assert.AreEqual(GearShift.Grind, g.Down(v), "3rd would be past the red line at 2,500 rpm in 4th");
            v = SpeedAtRpm(1900, 4);
            Assert.AreEqual(GearShift.Ok, g.Down(v));
            Assert.AreEqual(3, g.Gear);
            // standing: straight down to 1st, then neutral
            g.Select(5, 0f);
            g.Down(0f);
            Assert.AreEqual(1, g.Gear);
            g.Down(0f);
            Assert.AreEqual(0, g.Gear);
            Assert.AreEqual(GearShift.None, g.Down(0f));
            Assert.AreEqual(0f, g.SpeedCap, "neutral: no drive");
            g.Up(0f);
            Assert.AreEqual(1, g.Gear);
            g.Select(5, 30f);
            Assert.AreEqual(GearShift.None, g.Up(30f), "no 6th gear");
        }

        [Test]
        public void PerfectShiftsNeedTheGreenZoneAndAFreshClimb()
        {
            var g = new ManualGearbox();
            g.Tick(0f, false);
            Assert.AreEqual(GearShift.Ok, g.Up(SpeedAtRpm(1800, 1)), "too early: no bonus");
            g.Select(1, 0f); // back to a stop in 1st
            g.Tick(0f, false);
            Assert.AreEqual(GearShift.Perfect, g.Up(SpeedAtRpm(2600, 1)));
            Assert.AreEqual(GearShift.Perfect, g.Up(SpeedAtRpm(2600, 2)));
            Assert.AreEqual(GearShift.Ok, g.Up(SpeedAtRpm(3050, 3)), "past the green zone");
            // down and up again at speed: no farming the same gear
            float v = SpeedAtRpm(2000, 4);
            g.Down(v);
            Assert.AreEqual(3, g.Gear);
            Assert.AreEqual(GearShift.Ok, g.Up(SpeedAtRpm(2600, 3)));
            Assert.AreEqual(GearShift.Perfect, g.Up(SpeedAtRpm(2600, 4)), "a new gear in the climb still counts");
            Assert.AreEqual(3, g.PerfectShifts);
            // stopping starts a new climb
            g.Select(1, 0f);
            g.Tick(0f, false);
            Assert.AreEqual(GearShift.Perfect, g.Up(SpeedAtRpm(2500, 1)));
            Assert.AreEqual(4, g.PerfectShifts);
            Assert.AreEqual(54, ManualRules.MaxPerfectShifts(3000f));
        }

        [Test]
        public void PullingAwayInThirdStallsAndStartPutsItInFirst()
        {
            var g = new ManualGearbox();
            g.Select(2, 0f);
            Assert.AreEqual(GearShift.None, g.Tick(0f, true), "2nd can pull away");
            g.Select(3, 0f);
            Assert.AreEqual(GearShift.None, g.Tick(0f, false), "holding the brake: no stall");
            Assert.AreEqual(GearShift.Stalled, g.Tick(0f, true));
            Assert.IsTrue(g.Stalled);
            Assert.AreEqual(0f, g.SpeedCap);
            Assert.AreEqual(0f, g.Pull(0f));
            Assert.AreEqual(GearShift.None, g.Tick(0f, true), "stalls once");
            g.Restart();
            Assert.IsFalse(g.Stalled);
            Assert.AreEqual(1, g.Gear);
            Assert.AreEqual(GearShift.None, g.Tick(0f, true));
            // moving in 3rd never stalls (after pulling away in 1st)
            g.Tick(3f, true);
            g.Select(3, 10f);
            Assert.AreEqual(GearShift.None, g.Tick(10f, true));
        }

        [Test]
        public void ShiftLightAndHints()
        {
            Assert.AreEqual(0f, ManualRules.ShiftLight(1000f));
            Assert.AreEqual(1f, ManualRules.ShiftLight(JeepneyDrivetrain.RedLine));
            Assert.IsTrue(ManualRules.ShouldUpshift(2, SpeedAtRpm(2500, 2)));
            Assert.IsFalse(ManualRules.ShouldUpshift(5, SpeedAtRpm(2900, 5)), "no higher gear");
            Assert.IsTrue(ManualRules.ShouldDownshift(4, SpeedAtRpm(900, 4)));
            Assert.IsFalse(ManualRules.ShouldDownshift(1, 1f));
        }

        [Test]
        public void ServerBoundAllowsPerfectShifts()
        {
            int plain = RunBounds.MaxScore(3000f, 0, 0, 0, 0, 0, 0, 0);
            Assert.AreEqual(plain + 500, RunBounds.MaxScore(3000f, 0, 0, 0, 0, 0, 0, 0, 10));
            var r = new RunReport { distance = 3000f, score = 999999999, perfect_shifts = 9999 };
            RunBounds.Clamp(r);
            Assert.AreEqual(54, r.perfect_shifts);
            Assert.AreEqual(plain + 54 * 50, r.score);
        }

        [Test]
        public void EngineSoundFollowsTheDriversGear()
        {
            var d = new JeepneyDrivetrain { ManualGear = 2 };
            float v = SpeedAtRpm(2000, 2);
            for (int i = 0; i < 120; i++) d.Tick(1f / 60f, v, true, false, false);
            Assert.AreEqual(2, d.Gear, "no automatic upshift in manual");
            Assert.AreEqual(2000f, d.Rpm, 60f);
            int shifts = d.ShiftCount;
            d.ManualGear = 3;
            d.Tick(1f / 60f, v, false, false, false);
            Assert.AreEqual(shifts + 1, d.ShiftCount, "a gear change clunks");
            // foot down at the red line: the limiter bounces the revs
            d.ManualGear = 1;
            float top = ManualRules.TopSpeed(1);
            bool dipped = false;
            for (int i = 0; i < 120; i++) { d.Tick(1f / 60f, top, true, false, false); if (i > 60 && d.Rpm < JeepneyDrivetrain.RedLine - 100f) dipped = true; }
            Assert.IsTrue(d.Limiting);
            Assert.IsTrue(dipped, "rev limiter bounce");
            Assert.LessOrEqual(d.Rpm, JeepneyDrivetrain.RedLine);
            // neutral free-revs
            d.ManualGear = 0;
            for (int i = 0; i < 120; i++) d.Tick(1f / 60f, 10f, false, false, false);
            Assert.AreEqual(JeepneyDrivetrain.IdleRpm, d.Rpm, 80f);
        }

        [Test]
        public void ExpertNeedsTheClutchToChangeGearAndTheClutchCutsTheDrive()
        {
            var g = new ManualGearbox();
            Assert.AreEqual(GearShift.NoClutch, g.Select(2, 4f, expert: true), "Expert: no clutch, no shift");
            Assert.AreEqual(1, g.Gear);
            g.ClutchIn = true;
            Assert.IsFalse(g.Driving, "clutch in: the engine is not driving the wheels");
            Assert.AreEqual(0f, g.SpeedCap);
            Assert.AreNotEqual(GearShift.NoClutch, g.Select(2, 4f, expert: true));
            Assert.AreEqual(2, g.Gear);
            g.ClutchIn = false;
            Assert.IsTrue(g.Driving);
            // Assisted: tap a gear, no clutch needed
            Assert.AreNotEqual(GearShift.NoClutch, g.Select(3, 8f));
            Assert.AreEqual(3, g.Gear);
            // standing in 3rd with the clutch held does not stall; letting it out does
            g.ClutchIn = true;
            Assert.AreEqual(GearShift.None, g.Tick(0f, true));
            Assert.IsFalse(g.Stalled);
            g.ClutchIn = false;
            Assert.AreEqual(GearShift.Stalled, g.Tick(0f, true));
            // after a stall a gear can be picked without the clutch (START is what matters)
            Assert.AreEqual(GearShift.Ok, g.Select(1, 0f, expert: true));
            g.Reset();
            Assert.IsFalse(g.ClutchIn);
        }

        [Test]
        public void GearNamesForTheCluster()
        {
            Assert.AreEqual("1st", ManualRules.GearName(1));
            Assert.AreEqual("2nd", ManualRules.GearName(2));
            Assert.AreEqual("3rd", ManualRules.GearName(3));
            Assert.AreEqual("5th", ManualRules.GearName(5));
            Assert.AreEqual("N", ManualRules.GearName(0));
            Assert.AreEqual("R", ManualRules.GearName(ManualRules.ReverseGear));
        }

        [Test]
        public void StoppingAtAParaInThirdDoesNotStallUntilGasIsPressed()
        {
            var g = new ManualGearbox();
            g.Select(3, 12f);
            // stopped at the PARA, riders boarding, then waiting with no pedal: the engine keeps idling
            Assert.IsFalse(ManualRules.PullingAway(false, false, false, true));
            Assert.IsFalse(ManualRules.PullingAway(false, false, false, false));
            for (int i = 0; i < 120; i++) Assert.AreEqual(GearShift.None, g.Tick(0f, ManualRules.PullingAway(false, false, false, false)));
            Assert.IsFalse(g.Stalled);
            // Assisted: tap 1st, no clutch needed, and pull away
            Assert.AreNotEqual(GearShift.NoClutch, g.Select(1, 0f, expert: false));
            Assert.AreEqual(1, g.Gear);
            Assert.AreEqual(GearShift.None, g.Tick(0f, ManualRules.PullingAway(true, false, false, false)));
            Assert.IsFalse(g.Stalled);
        }

        [Test]
        public void PressingGasInThirdFromAStandstillStillStalls()
        {
            var g = new ManualGearbox();
            g.Select(3, 12f);
            Assert.AreEqual(GearShift.Stalled, g.Tick(0f, ManualRules.PullingAway(true, false, false, false)));
            Assert.IsFalse(ManualRules.PullingAway(true, true, false, false), "GAS with BRAKE held is not pulling away");
            Assert.IsFalse(ManualRules.PullingAway(true, false, true, false), "reversing");
            Assert.IsFalse(ManualRules.PullingAway(true, false, false, true), "riders boarding");
        }

        [Test]
        public void PullingAwayInFifthStallsEvenIfTheFirstFrameSurges()
        {
            foreach (int gear in new[] { 3, 4, 5 })
            {
                var g = new ManualGearbox();
                g.Select(gear, 15f);
                g.Tick(0f, false);                                   // standing at the PARA, no GAS
                Assert.IsFalse(g.Stalled);
                Assert.AreEqual(GearShift.Stalled, g.Tick(0.9f, true), $"gear {gear}: GAS from the stop, speed already past the standing limit");
            }
        }

        [Test]
        public void ShiftingUpWhileRollingNeverStalls()
        {
            var g = new ManualGearbox();
            g.Tick(0f, false);
            Assert.AreEqual(GearShift.None, g.Tick(0.3f, true), "1st pulls away");
            Assert.AreEqual(GearShift.None, g.Tick(2f, true));
            g.Select(2, 3f); g.Tick(4f, true);
            g.Select(3, 6f);
            Assert.AreEqual(GearShift.None, g.Tick(6f, true), "into 3rd on the move");
            Assert.AreEqual(GearShift.None, g.Tick(6.5f, true));
        }

        [Test]
        public void SwitchingToManualAtSpeedInAHighGearDoesNotStall()
        {
            var g = new ManualGearbox();
            g.Engage(ManualRules.GearFor(15f));
            Assert.GreaterOrEqual(g.Gear, 3);
            Assert.AreEqual(GearShift.None, g.Tick(15f, true));
        }

        [Test]
        public void RollingWithoutGasThenGasInThirdDoesNotStall()
        {
            var g = new ManualGearbox();
            g.Select(3, 10f);
            g.Tick(0f, false);     // stopped
            g.Tick(2f, false);     // rolls down a slope, no GAS
            Assert.AreEqual(GearShift.None, g.Tick(2.2f, true), "already rolling: 3rd pulls");
        }

        [Test]
        public void ShiftLightBarFillsFromIdleToTheRedLine()
        {
            Assert.AreEqual(0, ManualRules.ShiftLedsLit(0f), "stalled");
            Assert.AreEqual(0, ManualRules.ShiftLedsLit(JeepneyDrivetrain.IdleRpm));
            Assert.AreEqual(ManualRules.ShiftLeds, ManualRules.ShiftLedsLit(JeepneyDrivetrain.RedLine));
            Assert.AreEqual(ManualRules.ShiftLeds, ManualRules.ShiftLedsLit(5000f));
            int last = 0;
            for (float r = 0; r < 3500f; r += 50f) { int n = ManualRules.ShiftLedsLit(r); Assert.GreaterOrEqual(n, last); last = n; }
        }

        [Test]
        public void ShiftLightColoursGoGreenYellowRed()
        {
            int last = 0, yellow = 0;
            for (int i = 0; i < ManualRules.ShiftLeds; i++)
            {
                int z = ManualRules.ShiftLedZone(i);
                Assert.GreaterOrEqual(z, last, "never back to a lower zone");
                last = z;
                if (z == 1) yellow++;
            }
            Assert.AreEqual(0, ManualRules.ShiftLedZone(0));
            Assert.AreEqual(2, ManualRules.ShiftLedZone(ManualRules.ShiftLeds - 1));
            Assert.GreaterOrEqual(yellow, 3, "the shift window is easy to see");
            // all yellow lamps lit = in the window: a perfect upshift from 2nd
            float v = 0f; while (JeepneyDrivetrain.RpmAt(v, 2) < ManualRules.PerfectLow + 20f) v += 0.05f;
            int lit = ManualRules.ShiftLedsLit(JeepneyDrivetrain.RpmAt(v, 2));
            Assert.AreEqual(1, ManualRules.ShiftLedZone(lit - 1), "the last lit lamp is yellow at the start of the window");
        }
    }
}
