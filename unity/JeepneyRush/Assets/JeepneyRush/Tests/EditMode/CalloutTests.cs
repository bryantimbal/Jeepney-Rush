using System.Collections.Generic;
using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class CalloutTests
    {
        [Test]
        public void CoinRushCountsUpAndMerges()
        {
            var c = Callouts.For("COIN RUSH! +5", PopKind.Big);
            Assert.AreEqual(CalloutShape.Hype, c.Shape);
            Assert.AreEqual("COIN RUSH!", c.Title);
            Assert.AreEqual(5, c.Count);
            Assert.AreEqual("rush", c.Key, "two rushes share a key so the second one keeps counting");
        }

        [Test]
        public void ComboGetsATierWordAndColour()
        {
            Assert.AreEqual("AYOS!", Callouts.For("x2 COMBO!", PopKind.Big).Board);
            Assert.AreEqual("PETMALU!", Callouts.For("x3 COMBO!", PopKind.Big).Board);
            Assert.AreEqual("LODI!", Callouts.For("x4 COMBO!", PopKind.Big).Board);
            var five = Callouts.For("x5 COMBO!", PopKind.Big);
            Assert.AreEqual("SOLID!", five.Board);
            Assert.AreEqual(5, five.Tier);
            Assert.AreEqual(CalloutLook.Pink, five.Look);
        }

        [Test]
        public void NearMissPutsThePointsOnASignBoard()
        {
            var c = Callouts.For("MUNTIK NA! +50", PopKind.Big);
            Assert.AreEqual("MUNTIK NA!", c.Title);
            Assert.AreEqual("+50 · ASTIG!", c.Board);
        }

        [Test]
        public void BumpsAndCrashesAreRedHits_ComboBrokenShatters()
        {
            var hump = Callouts.For("HUMP! ARAY!", PopKind.Bad);
            Assert.AreEqual(CalloutShape.Hit, hump.Shape);
            Assert.AreEqual("ARAY!", hump.Title);
            Assert.AreEqual("HUMP!", hump.Board);
            Assert.AreEqual(CalloutShape.Hit, Callouts.For("BANGGA!", PopKind.Bad).Shape);
            var lag = Callouts.For("LAGPAS! -3", PopKind.Bad);
            Assert.AreEqual("LAGPAS!", lag.Title);
            Assert.AreEqual("-3", lag.Board);
            Assert.AreEqual(CalloutShape.Shatter, Callouts.For("COMBO BROKEN", PopKind.Bad).Shape);
        }

        [Test]
        public void EverydayMessagesStaySmallPills()
        {
            foreach (var (t, k) in new[] { ("UMAGA NA!", PopKind.Good), ("PARA!", PopKind.Info), ("-1 PASAHERO · NAINIP", PopKind.Bad), ("+2 SAKAY!", PopKind.Good) })
            {
                var c = Callouts.For(t, k);
                Assert.AreEqual(CalloutShape.Pill, c.Shape, t);
                Assert.AreEqual(t, c.Title, "pills keep the full text");
            }
        }

        [Test]
        public void LongBigTitlesSplitOrShrink()
        {
            var c = Callouts.For("CONTRACT DONE! +50 · +200", PopKind.Big);
            Assert.AreEqual("CONTRACT DONE! +50", c.Title);
            Assert.AreEqual("+200", c.Board);
            Assert.Less(Callouts.TitleSize("HINAHABOL KA NG PULIS!", 74f), 74f);
            Assert.AreEqual(74f, Callouts.TitleSize("TURBO!", 74f));
        }

        [Test]
        public void LaneGoesSeeThroughOnlyWhenSomethingIsCloseInYourLane()
        {
            var close = new List<PassCandidate> { new PassCandidate { X = 0.3f, Z = 10f, HalfLength = 2f, HalfWidth = 1f, Eligible = true } };
            Assert.IsTrue(Callouts.DangerAhead(close, 1f, 10f));
            var far = new List<PassCandidate> { new PassCandidate { X = 0f, Z = 80f, HalfLength = 2f, HalfWidth = 1f, Eligible = true } };
            Assert.IsFalse(Callouts.DangerAhead(far, 1f, 10f));
            var otherLane = new List<PassCandidate> { new PassCandidate { X = 7f, Z = 10f, HalfLength = 2f, HalfWidth = 1f, Eligible = true } };
            Assert.IsFalse(Callouts.DangerAhead(otherLane, 1f, 10f));
            var behind = new List<PassCandidate> { new PassCandidate { X = 0f, Z = -5f, HalfLength = 2f, HalfWidth = 1f, Eligible = true } };
            Assert.IsFalse(Callouts.DangerAhead(behind, 1f, 10f));
            var fast = new List<PassCandidate> { new PassCandidate { X = 0f, Z = 40f, HalfLength = 2f, HalfWidth = 1f, Eligible = true } };
            Assert.IsTrue(Callouts.DangerAhead(fast, 1f, 25f), "looks further ahead at speed");
        }

        [Test]
        public void MultiplierForMatchesTheLiveMeter()
        {
            Assert.AreEqual(1, ComboMeter.MultiplierFor(0));
            Assert.AreEqual(2, ComboMeter.MultiplierFor(3));
            Assert.AreEqual(5, ComboMeter.MultiplierFor(15));
            Assert.AreEqual(5, ComboMeter.MultiplierFor(99));
        }

        [Test]
        public void ResultsRecordsNeedAnEarlierRunToBeat()
        {
            var d = new SaveData();
            var first = Progress.Apply(d, new RunSummary { Distance = 500, BestChain = 6, NearMisses = 3, Passengers = 8 });
            Assert.IsFalse(first.NewBestChain || first.NewBestNearMisses || first.NewBestPassengers, "a first run is not a record");
            var better = Progress.Apply(d, new RunSummary { Distance = 500, BestChain = 9, NearMisses = 2, Passengers = 9 });
            Assert.IsTrue(better.NewBestChain);
            Assert.IsFalse(better.NewBestNearMisses);
            Assert.IsTrue(better.NewBestPassengers);
            Assert.AreEqual(9, d.bestChain);
            Assert.AreEqual(3, d.bestNearMisses);
        }
    }
}
