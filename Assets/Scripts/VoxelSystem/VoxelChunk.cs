using System;

namespace MekaSim.VoxelSystem
{
    public sealed class VoxelChunk
    {
        public const int EdgeLength = 16;
        public const int BlockCount = EdgeLength * EdgeLength * EdgeLength;
        public const byte AirBlockId = 0;

        private const ulong FnvOffsetBasis = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        private readonly byte[] _blockIds = new byte[BlockCount];

        public VoxelChunk(int chunkX, int chunkY, int chunkZ)
        {
            ChunkX = chunkX;
            ChunkY = chunkY;
            ChunkZ = chunkZ;
        }

        public int ChunkX { get; }
        public int ChunkY { get; }
        public int ChunkZ { get; }

        public bool TryGetBlock(int x, int y, int z, out byte blockId)
        {
            if (!TryGetIndex(x, y, z, out var index))
            {
                blockId = AirBlockId;
                return false;
            }

            blockId = _blockIds[index];
            return true;
        }

        public bool TrySetBlock(int x, int y, int z, byte blockId)
        {
            if (!TryGetIndex(x, y, z, out var index))
            {
                return false;
            }

            _blockIds[index] = blockId;
            return true;
        }

        public byte[] CopyBlockData()
        {
            return (byte[])_blockIds.Clone();
        }

        public ulong ComputeStableHash()
        {
            var hash = FnvOffsetBasis;
            hash = AppendInt32(hash, ChunkX);
            hash = AppendInt32(hash, ChunkY);
            hash = AppendInt32(hash, ChunkZ);

            for (var index = 0; index < _blockIds.Length; index++)
            {
                hash = AppendByte(hash, _blockIds[index]);
            }

            return hash;
        }

        private static bool TryGetIndex(int x, int y, int z, out int index)
        {
            if ((uint)x >= EdgeLength || (uint)y >= EdgeLength || (uint)z >= EdgeLength)
            {
                index = 0;
                return false;
            }

            index = x + EdgeLength * (y + EdgeLength * z);
            return true;
        }

        private static ulong AppendInt32(ulong hash, int value)
        {
            var bits = unchecked((uint)value);
            hash = AppendByte(hash, (byte)bits);
            hash = AppendByte(hash, (byte)(bits >> 8));
            hash = AppendByte(hash, (byte)(bits >> 16));
            return AppendByte(hash, (byte)(bits >> 24));
        }

        private static ulong AppendByte(ulong hash, byte value)
        {
            unchecked
            {
                return (hash ^ value) * FnvPrime;
            }
        }
    }
}
