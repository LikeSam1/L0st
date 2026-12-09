using MekaSim.Common;

namespace MekaSim.GameState
{
    public interface ISimulationSystem
    {
        void Simulate(SimulationTick tick);
    }
}
