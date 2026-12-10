using MekaSim.FactorySystem;
using NUnit.Framework;

namespace MekaSim.Tests
{
    public sealed class FactoryLayoutTests
    {
        [Test]
        public void LayoutNeedsEveryConveyorAndMachineFacingAlongTheLine()
        {
            var layout = new FactoryLayout();
            Assert.That(layout.TryPlaceMachine(FactoryLayout.MachineSlotIndex, FactoryOrientation.Forward), Is.True);

            for (var slot = 0; slot < FactoryLayout.ConveyorSlotCount; slot++)
            {
                Assert.That(layout.TryPlaceConveyor(slot, FactoryOrientation.Forward), Is.True);
            }

            Assert.That(layout.HasAllComponents, Is.True);
            Assert.That(layout.IsOperational, Is.True);

            Assert.That(layout.TryPlaceConveyor(0, FactoryOrientation.Right), Is.True);
            Assert.That(layout.HasAllComponents, Is.True);
            Assert.That(layout.IsOperational, Is.False);
            Assert.That(layout.TryPlaceConveyor(0, FactoryOrientation.Forward), Is.True);
            Assert.That(layout.IsOperational, Is.True);
        }

        [Test]
        public void PlacementRejectsSlotsReservedForOtherPartsAndInvalidOrientations()
        {
            var layout = new FactoryLayout();

            Assert.That(layout.TryPlaceConveyor(-1, FactoryOrientation.Forward), Is.False);
            Assert.That(layout.TryPlaceConveyor(FactoryLayout.MachineSlotIndex, FactoryOrientation.Forward), Is.False);
            Assert.That(layout.TryPlaceConveyor(0, (FactoryOrientation)99), Is.False);
            Assert.That(layout.TryPlaceMachine(0, FactoryOrientation.Forward), Is.False);
            Assert.That(layout.TryPlaceMachine(FactoryLayout.MachineSlotIndex, (FactoryOrientation)99), Is.False);
            Assert.That(layout.IsOperational, Is.False);
        }

        [Test]
        public void RemovingAPlacedPartInvalidatesTheLineAndFreesItsSlot()
        {
            var layout = new FactoryLayout();
            for (var slot = 0; slot < FactoryLayout.ConveyorSlotCount; slot++)
            {
                layout.TryPlaceConveyor(slot, FactoryOrientation.Forward);
            }

            layout.TryPlaceMachine(FactoryLayout.MachineSlotIndex, FactoryOrientation.Forward);
            Assert.That(layout.IsOperational, Is.True);

            Assert.That(layout.TryRemoveAt(2), Is.True);
            Assert.That(layout.HasConveyorAt(2), Is.False);
            Assert.That(layout.PlacedConveyorCount, Is.EqualTo(3));
            Assert.That(layout.IsOperational, Is.False);
            Assert.That(layout.TryRemoveAt(2), Is.False);
            Assert.That(layout.TryPlaceConveyor(2, FactoryOrientation.Forward), Is.True);
            Assert.That(layout.IsOperational, Is.True);
        }
    }
}
