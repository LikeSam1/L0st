using MekaSim.FactorySystem;
using NUnit.Framework;

namespace MekaSim.Tests
{
    public sealed class FactoryEconomyTests
    {
        [Test]
        public void StartingMaterialsCoverTheEntireStarterLine()
        {
            var construction = new FactoryConstruction();

            Assert.That(construction.Inventory.IronOreCount, Is.EqualTo(FactoryInventory.StartingIronOre));
            for (var slot = 0; slot < FactoryLayout.ConveyorSlotCount; slot++)
            {
                Assert.That(
                    construction.TryPlaceConveyor(slot, FactoryOrientation.Forward),
                    Is.EqualTo(FactoryConstructionResult.Placed));
            }

            Assert.That(
                construction.TryPlaceMachine(FactoryLayout.MachineSlotIndex, FactoryOrientation.Forward),
                Is.EqualTo(FactoryConstructionResult.Placed));
            Assert.That(construction.Layout.IsOperational, Is.True);
            Assert.That(construction.Inventory.IronOreCount, Is.Zero);
        }

        [Test]
        public void ReorientationCostsNothingAndRemovingRefundsTheBuildCost()
        {
            var construction = new FactoryConstruction();
            Assert.That(
                construction.TryPlaceConveyor(0, FactoryOrientation.Forward),
                Is.EqualTo(FactoryConstructionResult.Placed));

            Assert.That(
                construction.TryPlaceConveyor(0, FactoryOrientation.Right),
                Is.EqualTo(FactoryConstructionResult.Updated));
            Assert.That(
                construction.Inventory.IronOreCount,
                Is.EqualTo(FactoryInventory.StartingIronOre - FactoryConstructionCosts.ConveyorIronOre));

            Assert.That(construction.TryRemoveAt(0), Is.True);
            Assert.That(construction.Inventory.IronOreCount, Is.EqualTo(FactoryInventory.StartingIronOre));
        }

        [Test]
        public void InvalidPlacementAndInsufficientStockDoNotChangeTheLayout()
        {
            var layout = new FactoryLayout();
            var inventory = new FactoryInventory(0);
            var construction = new FactoryConstruction(layout, inventory);

            Assert.That(
                construction.TryPlaceConveyor(FactoryLayout.MachineSlotIndex, FactoryOrientation.Forward),
                Is.EqualTo(FactoryConstructionResult.InvalidPlacement));
            Assert.That(layout.PlacedConveyorCount, Is.Zero);
            Assert.That(
                construction.TryPlaceMachine(0, FactoryOrientation.Forward),
                Is.EqualTo(FactoryConstructionResult.InvalidPlacement));
            Assert.That(layout.HasMachine, Is.False);

            Assert.That(
                construction.TryPlaceConveyor(0, FactoryOrientation.Forward),
                Is.EqualTo(FactoryConstructionResult.InsufficientMaterials));
            Assert.That(
                construction.TryPlaceMachine(FactoryLayout.MachineSlotIndex, FactoryOrientation.Forward),
                Is.EqualTo(FactoryConstructionResult.InsufficientMaterials));

            inventory.AddIronOre(FactoryConstructionCosts.ConveyorIronOre);
            Assert.That(
                construction.TryPlaceConveyor(FactoryLayout.MachineSlotIndex, FactoryOrientation.Forward),
                Is.EqualTo(FactoryConstructionResult.InvalidPlacement));
            Assert.That(inventory.IronOreCount, Is.EqualTo(FactoryConstructionCosts.ConveyorIronOre));
            Assert.That(layout.PlacedConveyorCount, Is.Zero);
        }

        [Test]
        public void CollectedMachinePartsAreStoredInInventory()
        {
            var inventory = new FactoryInventory();

            inventory.AddMachinePart();
            inventory.AddMachinePart();

            Assert.That(inventory.MachinePartCount, Is.EqualTo(2));
        }
    }
}
