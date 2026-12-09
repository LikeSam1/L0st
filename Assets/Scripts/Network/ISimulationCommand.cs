using MekaSim.Common;

namespace MekaSim.Network
{
    public interface ISimulationCommand
    {
        SimulationTick Tick { get; }
    }

    public interface IAuthoritativeCommandIngress
    {
        void Submit(ISimulationCommand command);
    }
}
