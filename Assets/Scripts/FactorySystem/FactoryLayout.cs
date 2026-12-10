namespace MekaSim.FactorySystem
{
    public sealed class FactoryLayout
    {
        public const int ConveyorSlotCount = 4;
        public const int MachineSlotIndex = ConveyorSlotCount;
        public const int SlotCount = ConveyorSlotCount + 1;

        private readonly bool[] _hasConveyor = new bool[ConveyorSlotCount];
        private readonly FactoryOrientation[] _conveyorOrientations =
            new FactoryOrientation[ConveyorSlotCount];

        private bool _hasMachine;
        private FactoryOrientation _machineOrientation;

        public int PlacedConveyorCount { get; private set; }
        public bool HasMachine => _hasMachine;

        public bool HasAllComponents => PlacedConveyorCount == ConveyorSlotCount && _hasMachine;

        public bool IsOperational
        {
            get
            {
                if (!HasAllComponents || _machineOrientation != FactoryOrientation.Forward)
                {
                    return false;
                }

                for (var slot = 0; slot < ConveyorSlotCount; slot++)
                {
                    if (!_hasConveyor[slot] || _conveyorOrientations[slot] != FactoryOrientation.Forward)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public bool TryPlaceConveyor(int slot, FactoryOrientation orientation)
        {
            if (slot < 0 || slot >= ConveyorSlotCount || !IsValidOrientation(orientation))
            {
                return false;
            }

            if (!_hasConveyor[slot])
            {
                PlacedConveyorCount++;
            }

            _hasConveyor[slot] = true;
            _conveyorOrientations[slot] = orientation;
            return true;
        }

        public bool TryPlaceMachine(int slot, FactoryOrientation orientation)
        {
            if (slot != MachineSlotIndex || !IsValidOrientation(orientation))
            {
                return false;
            }

            _hasMachine = true;
            _machineOrientation = orientation;
            return true;
        }

        public bool TryRemoveAt(int slot)
        {
            if (slot < 0 || slot >= SlotCount)
            {
                return false;
            }

            if (slot == MachineSlotIndex)
            {
                if (!_hasMachine)
                {
                    return false;
                }

                _hasMachine = false;
                return true;
            }

            if (!_hasConveyor[slot])
            {
                return false;
            }

            _hasConveyor[slot] = false;
            _conveyorOrientations[slot] = default;
            PlacedConveyorCount--;
            return true;
        }

        public bool HasConveyorAt(int slot)
        {
            return slot >= 0 && slot < ConveyorSlotCount && _hasConveyor[slot];
        }

        public bool TryGetConveyorOrientation(int slot, out FactoryOrientation orientation)
        {
            if (!HasConveyorAt(slot))
            {
                orientation = default;
                return false;
            }

            orientation = _conveyorOrientations[slot];
            return true;
        }

        public FactoryOrientation MachineOrientation => _machineOrientation;

        internal static bool IsValidOrientation(FactoryOrientation orientation)
        {
            var value = (int)orientation;
            return value >= (int)FactoryOrientation.Forward
                && value <= (int)FactoryOrientation.Left;
        }
    }
}
