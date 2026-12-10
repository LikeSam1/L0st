using System;
using MekaSim.Common;
using MekaSim.FactorySystem;
using NUnit.Framework;

namespace MekaSim.Tests
{
    public sealed class FactoryProductionLineTests
    {
        [Test]
        public void ProductionLineMovesOreThroughConveyorAndMachineToPart()
        {
            var recipe = new FactoryRecipe(FactoryItem.IronOre, FactoryItem.MachinePart, 2, 3);
            var line = new FactoryProductionLine(recipe);

            Assert.That(line.TryCollectOre(), Is.True);
            Assert.That(line.Stage, Is.EqualTo(FactoryProductionStage.OnConveyor));
            Assert.That(line.TryCollectOre(), Is.False);

            line.Simulate(new SimulationTick(1));
            Assert.That(line.RemainingTicks, Is.EqualTo(1));
            line.Simulate(new SimulationTick(2));
            Assert.That(line.Stage, Is.EqualTo(FactoryProductionStage.Processing));
            Assert.That(line.RemainingTicks, Is.EqualTo(3));

            line.Simulate(new SimulationTick(5));
            Assert.That(line.Stage, Is.EqualTo(FactoryProductionStage.PartReady));
            Assert.That(line.CanCollectPart, Is.True);
            Assert.That(line.TryCollectPart(out var part), Is.True);
            Assert.That(part, Is.EqualTo(FactoryItem.MachinePart));
            Assert.That(line.Stage, Is.EqualTo(FactoryProductionStage.Idle));
            Assert.That(line.OreCollectedCount, Is.EqualTo(1));
            Assert.That(line.PartsCollectedCount, Is.EqualTo(1));
        }

        [Test]
        public void RepeatedOrOlderTicksDoNotAdvanceProduction()
        {
            var line = new FactoryProductionLine(
                new FactoryRecipe(FactoryItem.IronOre, FactoryItem.MachinePart, 3, 2));
            line.TryCollectOre();
            line.Simulate(new SimulationTick(10));

            line.Simulate(new SimulationTick(10));
            line.Simulate(new SimulationTick(9));

            Assert.That(line.RemainingTicks, Is.EqualTo(2));
            Assert.That(line.Stage, Is.EqualTo(FactoryProductionStage.OnConveyor));
        }

        [Test]
        public void RecipeRejectsNonPositiveDurations()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new FactoryRecipe(FactoryItem.IronOre, FactoryItem.MachinePart, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new FactoryRecipe(FactoryItem.IronOre, FactoryItem.MachinePart, 1, 0));
        }

        [Test]
        public void CollectingPartAllowsAnotherOreToStart()
        {
            var line = new FactoryProductionLine(
                new FactoryRecipe(FactoryItem.IronOre, FactoryItem.MachinePart, 1, 1));
            Assert.That(line.TryCollectOre(), Is.True);
            line.Simulate(new SimulationTick(1));
            line.Simulate(new SimulationTick(2));

            Assert.That(line.TryCollectOre(), Is.False);
            Assert.That(line.TryCollectPart(out _), Is.True);
            Assert.That(line.TryCollectOre(), Is.True);
        }
    }
}
