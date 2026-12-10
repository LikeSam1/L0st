using System;

namespace MekaSim.FactorySystem
{
    public readonly struct FactoryRecipe
    {
        public FactoryRecipe(FactoryItem input, FactoryItem output, int conveyorTicks, int processingTicks)
        {
            if (conveyorTicks <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(conveyorTicks), "Conveyor duration must be positive.");
            }

            if (processingTicks <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(processingTicks), "Processing duration must be positive.");
            }

            Input = input;
            Output = output;
            ConveyorTicks = conveyorTicks;
            ProcessingTicks = processingTicks;
        }

        public FactoryItem Input { get; }
        public FactoryItem Output { get; }
        public int ConveyorTicks { get; }
        public int ProcessingTicks { get; }

        public static FactoryRecipe Starter => new FactoryRecipe(
            FactoryItem.IronOre,
            FactoryItem.MachinePart,
            conveyorTicks: 150,
            processingTicks: 200);
    }
}
