using System;

namespace MekaSim.FactorySystem
{
    public sealed class FactoryInventory
    {
        public const int StartingIronOre = FactoryConstructionCosts.ConveyorIronOre
            * FactoryLayout.ConveyorSlotCount + FactoryConstructionCosts.MachineIronOre;

        public FactoryInventory()
            : this(StartingIronOre)
        {
        }

        public FactoryInventory(int startingIronOre)
        {
            if (startingIronOre < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingIronOre));
            }

            IronOreCount = startingIronOre;
        }

        public int IronOreCount { get; private set; }
        public int MachinePartCount { get; private set; }

        public bool TrySpendIronOre(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "The amount must be positive.");
            }

            if (IronOreCount < amount)
            {
                return false;
            }

            IronOreCount -= amount;
            return true;
        }

        public void AddIronOre(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "The amount must be positive.");
            }

            IronOreCount += amount;
        }

        public void AddMachinePart()
        {
            MachinePartCount++;
        }
    }
}
