using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class WalkthroughTests
    {
        [Test]
        public void BasicsGoInOrder()
        {
            var w = new Walkthrough();
            Assert.AreEqual(WalkStep.Steer, w.Step);
            Assert.IsFalse(w.Honked(), "horn before its turn does not count");
            Assert.IsFalse(w.Gas(true, 5f), "gas before its turn does not count");
            Assert.IsTrue(w.Steered());
            Assert.AreEqual(WalkStep.Gas, w.Step);
            Assert.IsFalse(w.Gas(true, 0.6f));
            Assert.IsFalse(w.Gas(false, 5f), "only held time counts");
            Assert.IsTrue(w.Gas(true, 0.7f));
            Assert.AreEqual(WalkStep.Brake, w.Step);
        }

        [Test]
        public void BrakeNeedsAStopFromSpeed()
        {
            var w = new Walkthrough();
            w.Steered(); w.Gas(true, 2f);
            Assert.IsFalse(w.Braking(true, 0f), "already standing still: not a brake");
            Assert.IsFalse(w.Braking(true, 8f));
            Assert.IsFalse(w.Braking(true, 2f));
            Assert.IsTrue(w.Braking(true, 0.2f));
            Assert.AreEqual(WalkStep.Horn, w.Step);
        }

        [Test]
        public void ReleasingTheBrakeResets()
        {
            var w = new Walkthrough();
            w.Steered(); w.Gas(true, 2f);
            w.Braking(true, 8f);
            w.Braking(false, 4f);
            Assert.IsFalse(w.Braking(true, 0.2f), "must brake from speed in one go");
        }

        [Test]
        public void RoadStepsCountAnytime()
        {
            var w = new Walkthrough();
            Assert.IsTrue(w.Boarded(), "a pickup during the first steps still counts");
            Assert.AreEqual(WalkStep.Steer, w.Step);
            w.Steered(); w.Gas(true, 2f); w.Braking(true, 8f); w.Braking(true, 0f); w.Honked();
            Assert.AreEqual(WalkStep.Dropoff, w.Step, "pickup already done: skips to drop-off");
            Assert.IsTrue(w.Refuelled());
            Assert.IsFalse(w.Finished);
            Assert.IsTrue(w.Alighted());
            Assert.IsTrue(w.Finished);
            Assert.AreEqual(7, w.DoneCount);
            Assert.IsFalse(w.Boarded(), "nothing counts twice");
        }

        [Test]
        public void StuckStepIsPassedAfterTimeout()
        {
            var w = new Walkthrough();
            Assert.IsFalse(w.Tick(Walkthrough.StepTimeout - 1));
            Assert.IsTrue(w.Tick(2));
            Assert.AreEqual(WalkStep.Gas, w.Step);
            Assert.IsFalse(w.Tick(Walkthrough.StepTimeout - 1), "the timer restarts for each step");
        }

        [Test]
        public void SkipFinishesEverything()
        {
            var w = new Walkthrough();
            w.Skip();
            Assert.IsTrue(w.Finished);
            Assert.IsTrue(w.Skipped);
            Assert.IsFalse(w.Steered());
        }

        [Test]
        public void EveryStepHasText()
        {
            for (int i = 0; i < Walkthrough.Steps; i++)
            {
                var s = (WalkStep)i;
                Assert.IsNotEmpty(Walkthrough.Title(s));
                foreach (SteerMode m in System.Enum.GetValues(typeof(SteerMode))) Assert.IsNotEmpty(Walkthrough.Coach(s, m));
            }
            Assert.AreEqual("gas", Walkthrough.Control(WalkStep.Gas));
            Assert.IsNull(Walkthrough.Control(WalkStep.Pickup));
        }

        [Test]
        public void TipsHaveUniqueIds()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var t in FeatureTips.All) Assert.IsTrue(seen.Add(t.id), t.id);
            Assert.AreEqual(-1, FeatureTips.IndexOf("nope"));
            Assert.AreEqual(0, FeatureTips.IndexOf("career"));
        }

        [Test]
        public void ReviewOnlyAtHappyMomentsAndRarely()
        {
            Assert.IsTrue(ReviewPolicy.ShouldAsk(true, 10, 100, -1, false));
            Assert.IsFalse(ReviewPolicy.ShouldAsk(false, 10, 100, -1, false), "not at a normal moment");
            Assert.IsFalse(ReviewPolicy.ShouldAsk(true, 2, 100, -1, false), "too new");
            Assert.IsFalse(ReviewPolicy.ShouldAsk(true, 10, 100, 80, false), "asked 20 days ago");
            Assert.IsTrue(ReviewPolicy.ShouldAsk(true, 10, 110, 80, false), "30 days later");
            Assert.IsFalse(ReviewPolicy.ShouldAsk(true, 10, 100, -1, true), "never after an app crash");
        }

        [Test]
        public void AccessibilityOptions()
        {
            Assert.AreEqual(30, Accessibility.Fps(true, false));
            Assert.AreEqual(60, Accessibility.Fps(false, false));
            Assert.AreEqual(30, Accessibility.Fps(false, true), "menus always 30");
            Assert.AreEqual(1.2f, Accessibility.TextScale(true));
            Assert.AreEqual(1f, Accessibility.ButtonScale(false));
            Assert.IsTrue(Accessibility.Dark(ThemeMode.System, true));
            Assert.IsFalse(Accessibility.Dark(ThemeMode.Light, true));
            Assert.IsTrue(Accessibility.Dark(ThemeMode.Dark, false));
            Assert.AreNotEqual(Accessibility.PickupCb, Accessibility.DropCb);
        }
    }
}
