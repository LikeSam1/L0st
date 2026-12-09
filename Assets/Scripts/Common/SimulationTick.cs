namespace MekaSim.Common
{
    public readonly struct SimulationTick
    {
        public SimulationTick(ulong value)
        {
            Value = value;
        }

        public ulong Value { get; }
    }
}
