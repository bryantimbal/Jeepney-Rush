using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class HGateTests
    {
        [Test]
        public void DragsThroughNeutralIntoTheNextGear()
        {
            var g = new HGate();
            g.Place(3);
            Assert.AreEqual(3, g.Slot);
            g.DragTo(0.5f, 1f); // 3 -> 4: straight down through the bar
            Assert.AreEqual(4, g.Slot);
            g.DragTo(1f, 0f);   // 4 -> 5: up to the bar, across, up
            Assert.AreEqual(5, g.Slot);
            g.DragTo(0f, 1f);   // 5 -> 2
            Assert.AreEqual(2, g.Slot);
            g.DragTo(0f, 0f);   // 2 -> 1
            Assert.AreEqual(1, g.Slot);
            g.DragTo(1f, 1f);
            Assert.AreEqual(HGate.Reverse, g.Slot);
        }

        [Test]
        public void TheKnobStaysInsideTheGate()
        {
            var g = new HGate();
            g.Place(1);
            g.DragTo(1f, 0f); // straight across the top: walls in the way, it goes via the bar
            Assert.AreEqual(5, g.Slot);
            g.Place(1);
            g.DragTo(0.3f, 0.5f); // finger in the middle of nowhere: the knob is on the bar
            Assert.AreEqual(HGate.Bar, g.Y, 1e-4);
            Assert.AreEqual(HGate.None, g.Slot, "between slots (neutral)");
            g.DragTo(0.3f, 0.05f); // up between two columns: blocked by the wall
            Assert.AreEqual(HGate.Bar, g.Y, 1e-4);
        }

        [Test]
        public void SlotsSitAtTheColumnEnds()
        {
            Assert.AreEqual((0f, 0f), HGate.SlotOf(1));
            Assert.AreEqual((0.5f, 1f), HGate.SlotOf(4));
            Assert.AreEqual((1f, 1f), HGate.SlotOf(HGate.Reverse));
            var g = new HGate();
            g.Place(0);
            Assert.AreEqual(HGate.None, g.Slot);
        }
    }
}
