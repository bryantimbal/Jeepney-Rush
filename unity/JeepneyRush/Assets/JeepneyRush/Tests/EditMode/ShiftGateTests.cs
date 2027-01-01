using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class ShiftGateTests
    {
        private static void Settle(ShiftGate g) { for (int i = 0; i < 100 && g.Tick(0.02f); i++) { } }
        private static bool Near(float a, float b) => System.Math.Abs(a - b) < 0.01f;

        [Test]
        public void EverySlotEndIsItsGear()
        {
            var g = new ShiftGate();
            foreach (int gear in new[] { 1, 2, 3, 4, 5, ManualRules.ReverseGear, 0 })
            {
                g.Place(gear);
                Assert.AreEqual(gear, g.Slot, "gear " + gear);
            }
        }

        [Test]
        public void DraggingFollowsTheSlotsOnly()
        {
            var g = new ShiftGate();
            g.Place(1);
            // finger straight across to 4 (diagonal): the knob goes down to the bar, across, then down
            g.DragTo(ShiftGate.Cols[1], ShiftGate.Bottom);
            Assert.AreEqual(4, g.Slot);
            Assert.AreEqual(ShiftGate.Cols[1], g.X, 0.001f);
            // a finger between the columns and off the panel: the knob stays on the slot lines
            foreach (var (fx, fy) in new[] { (0.35f, 0.05f), (0.65f, 0.95f), (0.0f, 0.5f), (1f, 0f) })
            {
                g.DragTo(fx, fy);
                bool onColumn = Near(g.X, ShiftGate.Cols[0]) || Near(g.X, ShiftGate.Cols[1]) || Near(g.X, ShiftGate.Cols[2]);
                Assert.IsTrue(onColumn || Near(g.Y, ShiftGate.Bar), $"knob off the slots at {g.X},{g.Y}");
                Assert.That(g.Y, Is.InRange(ShiftGate.Top - 0.001f, ShiftGate.Bottom + 0.001f));
            }
        }

        [Test]
        public void HalfWayIsNoGearAndPushingFarEnoughTakesIt()
        {
            var g = new ShiftGate();
            g.Place(0);
            g.DragTo(ShiftGate.Cols[0], ShiftGate.Bar - 0.08f);
            Assert.AreEqual(ShiftGate.None, g.Slot, "half-way up the 1|2 slot is no gear yet");
            g.DragTo(ShiftGate.Cols[0], ShiftGate.Bar - ShiftGate.Engage - 0.01f);
            Assert.AreEqual(1, g.Slot);
        }

        [Test]
        public void AShiftGlidesThroughNeutralInAboutAFifthOfASecond()
        {
            var g = new ShiftGate();
            g.Place(1);
            g.GlideTo(2);
            Assert.IsTrue(g.Gliding);
            bool passedBar = false;
            float t = 0f;
            float prevY = g.Y;
            while (g.Tick(0.01f) && t < 1f)
            {
                t += 0.01f;
                if (Near(g.Y, ShiftGate.Bar) || (prevY - ShiftGate.Bar) * (g.Y - ShiftGate.Bar) < 0f) passedBar = true; // crossed neutral
                prevY = g.Y;
                Assert.AreEqual(ShiftGate.Cols[0], g.X, 0.001f, "1 to 2 stays in the left column");
            }
            Assert.IsTrue(passedBar);
            Assert.AreEqual(2, g.Slot);
            Assert.That(t, Is.InRange(0.1f, ShiftGate.GlideTime + 0.05f));

            g.GlideTo(5); // 2nd to 5th: up to the bar, across, up
            Settle(g);
            Assert.AreEqual(5, g.Slot);
            Assert.AreEqual(ShiftGate.Top, g.Y, 0.001f);
        }

        [Test]
        public void AKnobAlreadyInTheSlotJustSlidesToItsEnd()
        {
            var g = new ShiftGate();
            g.Place(0);
            g.DragTo(ShiftGate.Cols[2], ShiftGate.Bar + ShiftGate.Engage + 0.02f);
            Assert.AreEqual(ManualRules.ReverseGear, g.Slot);
            g.GlideTo(ManualRules.ReverseGear);
            float minDist = 1f;
            while (g.Tick(0.01f)) minDist = System.Math.Min(minDist, System.Math.Abs(g.Y - ShiftGate.Bar));
            Assert.Greater(minDist, ShiftGate.Engage - 0.001f, "it doesn't go back out to neutral first");
            Assert.AreEqual(ShiftGate.Bottom, g.Y, 0.001f);
        }

        [Test]
        public void ALooseDiagonalFromSecondLandsInThird()
        {
            // fingers rarely go straight up the middle slot: from 2, a drag that ends anywhere up-right toward 3
            foreach (var (fx, fy) in new[] { (0.40f, 0.20f), (0.42f, 0.30f), (0.58f, 0.18f), (0.38f, 0.10f), (0.45f, 0.35f) })
            {
                var g = new ShiftGate();
                g.Place(2);
                // the finger moves in a few steps, like a real drag
                for (int i = 1; i <= 6; i++) g.DragTo(0.2f + (fx - 0.2f) * i / 6f, 0.78f + (fy - 0.78f) * i / 6f);
                Assert.AreEqual(3, g.Slot, $"finger at {fx},{fy} (knob {g.X},{g.Y})");
            }
        }

        [Test]
        public void LettingGoShortOfTheSlotStillTakesTheAimedGear()
        {
            Assert.AreEqual(3, ShiftGate.Intended(0.44f, 0.3f));
            Assert.AreEqual(3, ShiftGate.Intended(0.62f, 0.2f));
            Assert.AreEqual(2, ShiftGate.Intended(0.1f, 0.9f));
            Assert.AreEqual(ManualRules.ReverseGear, ShiftGate.Intended(0.9f, 0.7f));
            Assert.AreEqual(ShiftGate.None, ShiftGate.Intended(0.44f, 0.47f), "near the bar is neutral");
        }

        [Test]
        public void DraggingAlongTheBarStaysInNeutral()
        {
            var g = new ShiftGate();
            g.Place(0);
            g.DragTo(0.7f, ShiftGate.Bar + 0.02f);
            Assert.AreEqual(0, g.Slot);
            Assert.AreEqual(0.7f, g.X, 0.011f);
        }

        [Test]
        public void TapsPickTheNearestGear()
        {
            Assert.AreEqual(1, ShiftGate.Nearest(0.22f, 0.2f));
            Assert.AreEqual(4, ShiftGate.Nearest(0.5f, 0.8f));
            Assert.AreEqual(ManualRules.ReverseGear, ShiftGate.Nearest(0.82f, 0.82f));
            Assert.AreEqual(0, ShiftGate.Nearest(0.5f, 0.5f));
        }

        [Test]
        public void SwitchingToManualPicksAGearThatFitsTheSpeed()
        {
            Assert.AreEqual(1, ManualRules.GearFor(0f));
            int last = 1;
            for (float v = 0f; v < 30f; v += 0.5f)
            {
                int g = ManualRules.GearFor(v);
                Assert.GreaterOrEqual(g, last, "never a lower gear at a higher speed");
                Assert.AreNotEqual(GearShift.Grind, new ManualGearbox().Select(g, v), $"{g} fits {v} m/s");
                last = g;
            }
            Assert.Greater(ManualRules.GearFor(20f), 2);
        }

        [Test]
        public void EngagePutsTheGearboxStraightIntoGearRunning()
        {
            var b = new ManualGearbox();
            b.ClutchIn = true;
            b.Engage(4);
            Assert.AreEqual(4, b.Gear);
            Assert.IsTrue(b.Driving);
            Assert.IsFalse(b.Stalled);
        }

        [Test]
        public void ManualStyleDefaultsToGearButtons()
        {
            var d = new SaveData();
            SaveValidation.Sanitize(d);
            Assert.AreEqual(0, d.manualStyle);
            d.manualStyle = 7;
            SaveValidation.Sanitize(d);
            Assert.AreEqual(0, d.manualStyle);
        }
    }
}
