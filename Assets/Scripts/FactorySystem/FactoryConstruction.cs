using System;

namespace MekaSim.FactorySystem
{
    public static class FactoryConstructionCosts
    {
        public const int ConveyorIronOre = 1;
        public const int MachineIronOre = 4;
    }

    public enum FactoryConstructionResult
    {
        Placed,
        Updated,
        InsufficientMaterials,
        InvalidPlacement
    }

    public sealed class FactoryConstruction
    {
        public FactoryConstruction()
            : this(new FactoryLayout(), new FactoryInventory())
        {
        }

        public FactoryConstruction(FactoryLayout layout, FactoryInventory inventory)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            Inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        }

        public FactoryLayout Layout { get; }
        public FactoryInventory Inventory { get; }

        public FactoryConstructionResult TryPlaceConveyor(int slot, FactoryOrientation orientation)
        {
            if (slot < 0
                || slot >= FactoryLayout.ConveyorSlotCount
                || !FactoryLayout.IsValidOrientation(orientation))
            {
                return FactoryConstructionResult.InvalidPlacement;
            }

            var isNew = !Layout.HasConveyorAt(slot);
            if (isNew && !Inventory.TrySpendIronOre(FactoryConstructionCosts.ConveyorIronOre))
            {
                return FactoryConstructionResult.InsufficientMaterials;
            }

            if (!Layout.TryPlaceConveyor(slot, orientation))
            {
                if (isNew)
                {
                    Inventory.AddIronOre(FactoryConstructionCosts.ConveyorIronOre);
                }

                return FactoryConstructionResult.InvalidPlacement;
            }

            return isNew ? FactoryConstructionResult.Placed : FactoryConstructionResult.Updated;
        }

        public FactoryConstructionResult TryPlaceMachine(int slot, FactoryOrientation orientation)
        {
            if (slot != FactoryLayout.MachineSlotIndex || !FactoryLayout.IsValidOrientation(orientation))
            {
                return FactoryConstructionResult.InvalidPlacement;
            }

            var isNew = !Layout.HasMachine;
            if (isNew && !Inventory.TrySpendIronOre(FactoryConstructionCosts.MachineIronOre))
            {
                return FactoryConstructionResult.InsufficientMaterials;
            }

            if (!Layout.TryPlaceMachine(slot, orientation))
            {
                if (isNew)
                {
                    Inventory.AddIronOre(FactoryConstructionCosts.MachineIronOre);
                }

                return FactoryConstructionResult.InvalidPlacement;
            }

            return isNew ? FactoryConstructionResult.Placed : FactoryConstructionResult.Updated;
        }

        public bool TryRemoveAt(int slot)
        {
            var isMachine = slot == FactoryLayout.MachineSlotIndex && Layout.HasMachine;
            var refund = isMachine
                ? FactoryConstructionCosts.MachineIronOre
                : FactoryConstructionCosts.ConveyorIronOre;
            if (!Layout.TryRemoveAt(slot))
            {
                return false;
            }

            Inventory.AddIronOre(refund);
            return true;
        }
    }
}
