using MekaSim.Common;
using MekaSim.GameState;

namespace MekaSim.FactorySystem
{
    public sealed class FactoryProductionLine : ISimulationSystem
    {
        private readonly FactoryRecipe _recipe;
        private ulong _lastTick;
        private int _remainingTicks;
        private bool _hasLastTick;

        public FactoryProductionLine(FactoryRecipe recipe)
        {
            _recipe = recipe;
        }

        public FactoryRecipe Recipe => _recipe;
        public FactoryProductionStage Stage { get; private set; }
        public int RemainingTicks => _remainingTicks;
        public int OreCollectedCount { get; private set; }
        public int PartsCollectedCount { get; private set; }

        public bool CanCollectOre => Stage == FactoryProductionStage.Idle;
        public bool CanCollectPart => Stage == FactoryProductionStage.PartReady;

        public float Progress
        {
            get
            {
                var duration = Stage == FactoryProductionStage.OnConveyor
                    ? _recipe.ConveyorTicks
                    : Stage == FactoryProductionStage.Processing
                        ? _recipe.ProcessingTicks
                        : 0;
                return duration == 0 ? 0f : 1f - (float)_remainingTicks / duration;
            }
        }

        public bool TryCollectOre()
        {
            if (!CanCollectOre)
            {
                return false;
            }

            OreCollectedCount++;
            Stage = FactoryProductionStage.OnConveyor;
            _remainingTicks = _recipe.ConveyorTicks;
            return true;
        }

        public bool TryCollectPart(out FactoryItem item)
        {
            if (!CanCollectPart)
            {
                item = default;
                return false;
            }

            item = _recipe.Output;
            PartsCollectedCount++;
            Stage = FactoryProductionStage.Idle;
            _remainingTicks = 0;
            return true;
        }

        public void Simulate(SimulationTick tick)
        {
            if (_hasLastTick && tick.Value <= _lastTick)
            {
                return;
            }

            var elapsedTicks = _hasLastTick ? tick.Value - _lastTick : 1UL;
            _lastTick = tick.Value;
            _hasLastTick = true;

            while (elapsedTicks > 0 && IsActive)
            {
                var ticksUntilTransition = (ulong)_remainingTicks;
                if (elapsedTicks < ticksUntilTransition)
                {
                    _remainingTicks -= (int)elapsedTicks;
                    return;
                }

                elapsedTicks -= ticksUntilTransition;
                if (Stage == FactoryProductionStage.OnConveyor)
                {
                    Stage = FactoryProductionStage.Processing;
                    _remainingTicks = _recipe.ProcessingTicks;
                }
                else
                {
                    Stage = FactoryProductionStage.PartReady;
                    _remainingTicks = 0;
                }
            }
        }

        private bool IsActive =>
            Stage == FactoryProductionStage.OnConveyor || Stage == FactoryProductionStage.Processing;
    }
}
