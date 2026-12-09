namespace MekaSim.VoxelSystem
{
    public static class VoxelTerrainGenerator
    {
        public const byte StoneBlockId = 1;
        public const byte SoilBlockId = 2;
        public const byte GrassBlockId = 3;

        private const int BaseHeight = 5;
        private const int NoiseScale = 1000;

        public static int HeightAt(int worldX, int worldZ, int seed)
        {
            var broad = SampleNoise(seed, worldX, worldZ, 16);
            var detail = SampleNoise(unchecked(seed ^ (int)0x6d2b79f5), worldX, worldZ, 8);
            var variation = RoundDivide(broad * 3 + detail, NoiseScale * 2);
            return BaseHeight + variation;
        }

        public static byte GetGeneratedBlock(int worldX, int worldY, int worldZ, int seed)
        {
            if (worldY < 0)
            {
                return VoxelChunk.AirBlockId;
            }

            var height = HeightAt(worldX, worldZ, seed);
            if (worldY > height)
            {
                return VoxelChunk.AirBlockId;
            }

            if (worldY == height)
            {
                return GrassBlockId;
            }

            return worldY >= height - 3 ? SoilBlockId : StoneBlockId;
        }

        public static VoxelChunk GenerateChunk(int chunkX, int chunkY, int chunkZ, int seed)
        {
            var chunk = new VoxelChunk(chunkX, chunkY, chunkZ);
            var originX = chunkX * VoxelChunk.EdgeLength;
            var originY = chunkY * VoxelChunk.EdgeLength;
            var originZ = chunkZ * VoxelChunk.EdgeLength;

            for (var z = 0; z < VoxelChunk.EdgeLength; z++)
            {
                for (var x = 0; x < VoxelChunk.EdgeLength; x++)
                {
                    var height = HeightAt(originX + x, originZ + z, seed);
                    for (var y = 0; y < VoxelChunk.EdgeLength; y++)
                    {
                        var worldY = originY + y;
                        if (worldY <= height)
                        {
                            var blockId = worldY == height
                                ? GrassBlockId
                                : worldY >= height - 3 ? SoilBlockId : StoneBlockId;
                            chunk.TrySetBlock(x, y, z, blockId);
                        }
                    }
                }
            }

            return chunk;
        }

        private static int SampleNoise(int seed, int x, int z, int spacing)
        {
            var gridX = FloorDivide(x, spacing);
            var gridZ = FloorDivide(z, spacing);
            var offsetX = x - gridX * spacing;
            var offsetZ = z - gridZ * spacing;

            var topLeft = CornerValue(seed, gridX, gridZ);
            var topRight = CornerValue(seed, gridX + 1, gridZ);
            var bottomLeft = CornerValue(seed, gridX, gridZ + 1);
            var bottomRight = CornerValue(seed, gridX + 1, gridZ + 1);

            var top = Interpolate(topLeft, topRight, SmoothWeight(offsetX, spacing));
            var bottom = Interpolate(bottomLeft, bottomRight, SmoothWeight(offsetX, spacing));
            return Interpolate(top, bottom, SmoothWeight(offsetZ, spacing));
        }

        private static int CornerValue(int seed, int x, int z)
        {
            unchecked
            {
                uint value = (uint)seed;
                value ^= (uint)x * 0x9e3779b9u;
                value = Mix(value);
                value ^= (uint)z * 0x85ebca6bu;
                value = Mix(value);
                return (int)(value % (NoiseScale * 2 + 1)) - NoiseScale;
            }
        }

        private static uint Mix(uint value)
        {
            unchecked
            {
                value ^= value >> 16;
                value *= 0x7feb352du;
                value ^= value >> 15;
                value *= 0x846ca68bu;
                return value ^ (value >> 16);
            }
        }

        private static int SmoothWeight(int position, int spacing)
        {
            var numerator = position * position * (3 * spacing - 2 * position) * NoiseScale;
            return numerator / (spacing * spacing * spacing);
        }

        private static int Interpolate(int from, int to, int weight)
        {
            return from + (int)(((long)(to - from) * weight) / NoiseScale);
        }

        private static int FloorDivide(int value, int divisor)
        {
            return value >= 0 ? value / divisor : ((value + 1) / divisor) - 1;
        }

        private static int RoundDivide(int value, int divisor)
        {
            return value >= 0
                ? (value + divisor / 2) / divisor
                : -((-value + divisor / 2) / divisor);
        }
    }
}
