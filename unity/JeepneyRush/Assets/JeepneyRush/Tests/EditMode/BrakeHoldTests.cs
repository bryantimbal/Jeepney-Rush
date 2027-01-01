using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class BrakeHoldTests
    {
        [Test]
        public void TapsBrakeExactlyAsBefore()
        {
            Assert.AreEqual(1f, BrakeHold.Factor(0f));
            Assert.AreEqual(1f, BrakeHold.Factor(0.2f));
            Assert.AreEqual(1f, BrakeHold.Factor(BrakeHold.Delay));
            Assert.AreEqual(1f, BrakeHold.Factor(float.NaN));
        }

        [Test]
        public void HoldingFirmsUpSmoothlyToTheMaximum()
        {
            float last = 1f;
            for (float t = 0.35f; t <= 3f; t += 0.05f)
            {
                float f = BrakeHold.Factor(t);
                Assert.GreaterOrEqual(f, last);
                Assert.LessOrEqual(f - last, 0.05f, "no sudden jump (builds over 0.6 s)");
                last = f;
            }
            Assert.AreEqual(BrakeHold.Max, BrakeHold.Factor(BrakeHold.Delay + BrakeHold.Ramp), 1e-4f);
            Assert.AreEqual(BrakeHold.Max, BrakeHold.Factor(10f), 1e-4f);
        }

        [Test]
        public void AHeldStopFromCityPaceIsShorter()
        {
            var cfg = new BalanceConfig();
            float Stop(bool firm)
            {
                float v = 14f, d = 0f, t = 0f, dt = 1f / 60f; // about 50 km/h
                while (v > 0f) { float a = cfg.brakeDecel * (firm ? BrakeHold.Factor(t) : 1f); v = System.Math.Max(0f, v - a * dt); d += v * dt; t += dt; }
                return d;
            }
            float before = Stop(false), now = Stop(true);
            Assert.Less(now, before * 0.9f, $"{now} m vs {before} m");
            Assert.Greater(now, before * 0.6f, "firmer, not a wall");
        }
    }
}
