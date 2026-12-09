using System;
using System.Collections.Generic;

namespace MekaSim.VoxelSystem
{
    public sealed class VoxelWorld
    {
        private const int MaximumChunkCount = 4096;
        private readonly Dictionary<ChunkCoordinate, VoxelChunk> _chunks =
            new Dictionary<ChunkCoordinate, VoxelChunk>();
        private readonly Dictionary<WorldCellCoordinate, byte> _edits =
            new Dictionary<WorldCellCoordinate, byte>();

        public VoxelWorld(int chunkCountX, int chunkCountY, int chunkCountZ, int seed)
        {
            var chunkCount = (long)chunkCountX * chunkCountY * chunkCountZ;
            if (chunkCountX <= 0 || chunkCountY <= 0 || chunkCountZ <= 0
                || chunkCount > MaximumChunkCount)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkCountX), "World dimensions must be positive and contain at most 4096 chunks.");
            }

            ChunkCountX = chunkCountX;
            ChunkCountY = chunkCountY;
            ChunkCountZ = chunkCountZ;
            Seed = seed;

            for (var chunkZ = 0; chunkZ < ChunkCountZ; chunkZ++)
            {
                for (var chunkY = 0; chunkY < ChunkCountY; chunkY++)
                {
                    for (var chunkX = 0; chunkX < ChunkCountX; chunkX++)
                    {
                        var chunk = VoxelTerrainGenerator.GenerateChunk(chunkX, chunkY, chunkZ, Seed);
                        _chunks.Add(new ChunkCoordinate(chunkX, chunkY, chunkZ), chunk);
                    }
                }
            }
        }

        public int ChunkCountX { get; }
        public int ChunkCountY { get; }
        public int ChunkCountZ { get; }
        public int Seed { get; }
        public int ChunkCount => _chunks.Count;

        public bool TryGetChunk(int chunkX, int chunkY, int chunkZ, out VoxelChunk chunk)
        {
            return _chunks.TryGetValue(new ChunkCoordinate(chunkX, chunkY, chunkZ), out chunk);
        }

        public bool TryGetBlockAtWorld(int worldX, int worldY, int worldZ, out byte blockId)
        {
            if (!TryResolveCell(worldX, worldY, worldZ, out var chunk, out var localX, out var localY, out var localZ))
            {
                blockId = VoxelChunk.AirBlockId;
                return false;
            }

            return chunk.TryGetBlock(localX, localY, localZ, out blockId);
        }

        public byte GetBlockAtWorldOrAir(int worldX, int worldY, int worldZ)
        {
            return TryGetBlockAtWorld(worldX, worldY, worldZ, out var blockId)
                ? blockId
                : VoxelChunk.AirBlockId;
        }

        public bool TrySetBlockAtWorld(int worldX, int worldY, int worldZ, byte blockId)
        {
            if (!TryResolveCell(worldX, worldY, worldZ, out var chunk, out var localX, out var localY, out var localZ))
            {
                return false;
            }

            if (!chunk.TrySetBlock(localX, localY, localZ, blockId))
            {
                return false;
            }

            var coordinate = new WorldCellCoordinate(worldX, worldY, worldZ);
            var generatedBlock = VoxelTerrainGenerator.GetGeneratedBlock(worldX, worldY, worldZ, Seed);
            if (blockId == generatedBlock)
            {
                _edits.Remove(coordinate);
            }
            else
            {
                _edits[coordinate] = blockId;
            }

            return true;
        }

        public VoxelEdit[] CopyEdits()
        {
            var edits = new VoxelEdit[_edits.Count];
            var index = 0;
            foreach (var edit in _edits)
            {
                edits[index++] = new VoxelEdit(edit.Key.X, edit.Key.Y, edit.Key.Z, edit.Value);
            }

            Array.Sort(edits, VoxelEditComparer.Instance);
            return edits;
        }

        public bool TryApplyEdits(VoxelEdit[] edits)
        {
            if (edits == null)
            {
                return false;
            }

            var seen = new HashSet<WorldCellCoordinate>();
            foreach (var edit in edits)
            {
                var coordinate = new WorldCellCoordinate(edit.X, edit.Y, edit.Z);
                if (!IsWithinWorld(edit.X, edit.Y, edit.Z) || !seen.Add(coordinate))
                {
                    return false;
                }
            }

            foreach (var edit in edits)
            {
                TrySetBlockAtWorld(edit.X, edit.Y, edit.Z, edit.BlockId);
            }

            return true;
        }

        public bool IsWithinWorld(int worldX, int worldY, int worldZ)
        {
            return worldX >= 0 && worldX < ChunkCountX * VoxelChunk.EdgeLength
                && worldY >= 0 && worldY < ChunkCountY * VoxelChunk.EdgeLength
                && worldZ >= 0 && worldZ < ChunkCountZ * VoxelChunk.EdgeLength;
        }

        private bool TryResolveCell(
            int worldX,
            int worldY,
            int worldZ,
            out VoxelChunk chunk,
            out int localX,
            out int localY,
            out int localZ)
        {
            if (!IsWithinWorld(worldX, worldY, worldZ))
            {
                chunk = null;
                localX = 0;
                localY = 0;
                localZ = 0;
                return false;
            }

            var chunkX = worldX / VoxelChunk.EdgeLength;
            var chunkY = worldY / VoxelChunk.EdgeLength;
            var chunkZ = worldZ / VoxelChunk.EdgeLength;
            localX = worldX % VoxelChunk.EdgeLength;
            localY = worldY % VoxelChunk.EdgeLength;
            localZ = worldZ % VoxelChunk.EdgeLength;
            return _chunks.TryGetValue(new ChunkCoordinate(chunkX, chunkY, chunkZ), out chunk);
        }

        private readonly struct ChunkCoordinate : IEquatable<ChunkCoordinate>
        {
            public ChunkCoordinate(int x, int y, int z)
            {
                X = x;
                Y = y;
                Z = z;
            }

            private int X { get; }
            private int Y { get; }
            private int Z { get; }

            public bool Equals(ChunkCoordinate other)
            {
                return X == other.X && Y == other.Y && Z == other.Z;
            }

            public override bool Equals(object obj)
            {
                return obj is ChunkCoordinate other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((X * 397) ^ Y) * 397 ^ Z;
                }
            }
        }

        private readonly struct WorldCellCoordinate : IEquatable<WorldCellCoordinate>
        {
            public WorldCellCoordinate(int x, int y, int z)
            {
                X = x;
                Y = y;
                Z = z;
            }

            public int X { get; }
            public int Y { get; }
            public int Z { get; }

            public bool Equals(WorldCellCoordinate other)
            {
                return X == other.X && Y == other.Y && Z == other.Z;
            }

            public override bool Equals(object obj)
            {
                return obj is WorldCellCoordinate other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((X * 397) ^ Y) * 397 ^ Z;
                }
            }
        }

        private sealed class VoxelEditComparer : IComparer<VoxelEdit>
        {
            public static readonly VoxelEditComparer Instance = new VoxelEditComparer();

            public int Compare(VoxelEdit first, VoxelEdit second)
            {
                var compareX = first.X.CompareTo(second.X);
                if (compareX != 0)
                {
                    return compareX;
                }

                var compareY = first.Y.CompareTo(second.Y);
                return compareY != 0 ? compareY : first.Z.CompareTo(second.Z);
            }
        }
    }

    public readonly struct VoxelEdit
    {
        public VoxelEdit(int x, int y, int z, byte blockId)
        {
            X = x;
            Y = y;
            Z = z;
            BlockId = blockId;
        }

        public int X { get; }
        public int Y { get; }
        public int Z { get; }
        public byte BlockId { get; }
    }
}
