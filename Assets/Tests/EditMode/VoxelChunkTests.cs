using MekaSim.VoxelSystem;
using NUnit.Framework;

namespace MekaSim.Tests
{
    public sealed class VoxelChunkTests
    {
        [Test]
        public void NewChunkHasFixedDenseStorageAndStartsAsAir()
        {
            var chunk = new VoxelChunk(-2, 0, 3);

            Assert.That(chunk.ChunkX, Is.EqualTo(-2));
            Assert.That(chunk.ChunkY, Is.EqualTo(0));
            Assert.That(chunk.ChunkZ, Is.EqualTo(3));

            var blockData = chunk.CopyBlockData();
            Assert.That(blockData, Has.Length.EqualTo(VoxelChunk.BlockCount));
            Assert.That(blockData, Is.All.EqualTo(VoxelChunk.AirBlockId));
        }

        [Test]
        public void SetAndGetUseCanonicalXThenYThenZStorageOrder()
        {
            var chunk = new VoxelChunk(0, 0, 0);

            Assert.That(chunk.TrySetBlock(0, 0, 0, 1), Is.True);
            Assert.That(chunk.TrySetBlock(1, 0, 0, 2), Is.True);
            Assert.That(chunk.TrySetBlock(0, 1, 0, 3), Is.True);
            Assert.That(chunk.TrySetBlock(0, 0, 1, 4), Is.True);
            Assert.That(chunk.TrySetBlock(15, 15, 15, 5), Is.True);

            var blockData = chunk.CopyBlockData();
            Assert.That(blockData[0], Is.EqualTo(1));
            Assert.That(blockData[1], Is.EqualTo(2));
            Assert.That(blockData[16], Is.EqualTo(3));
            Assert.That(blockData[256], Is.EqualTo(4));
            Assert.That(blockData[VoxelChunk.BlockCount - 1], Is.EqualTo(5));

            Assert.That(chunk.TryGetBlock(15, 15, 15, out var corner), Is.True);
            Assert.That(corner, Is.EqualTo(5));
        }

        [Test]
        public void OutOfBoundsAccessesFailWithoutChangingChunk()
        {
            var chunk = new VoxelChunk(0, 0, 0);
            var invalidCoordinates = new[]
            {
                new[] { -1, 0, 0 }, new[] { 16, 0, 0 },
                new[] { 0, -1, 0 }, new[] { 0, 16, 0 },
                new[] { 0, 0, -1 }, new[] { 0, 0, 16 }
            };

            foreach (var coordinates in invalidCoordinates)
            {
                Assert.That(chunk.TrySetBlock(coordinates[0], coordinates[1], coordinates[2], 1), Is.False);
                Assert.That(chunk.TryGetBlock(coordinates[0], coordinates[1], coordinates[2], out var blockId), Is.False);
                Assert.That(blockId, Is.EqualTo(VoxelChunk.AirBlockId));
            }

            Assert.That(chunk.ComputeStableHash(), Is.EqualTo(new VoxelChunk(0, 0, 0).ComputeStableHash()));
        }

        [Test]
        public void BlockDataCopiesCannotMutateChunkStorage()
        {
            var chunk = new VoxelChunk(0, 0, 0);
            Assert.That(chunk.TrySetBlock(2, 3, 4, 9), Is.True);

            var copy = chunk.CopyBlockData();
            copy[2 + VoxelChunk.EdgeLength * (3 + VoxelChunk.EdgeLength * 4)] = 7;

            Assert.That(chunk.TryGetBlock(2, 3, 4, out var blockId), Is.True);
            Assert.That(blockId, Is.EqualTo(9));
        }

        [Test]
        public void StableHashMatchesEquivalentChunkEditsAndIncludesPosition()
        {
            var first = new VoxelChunk(-1, 2, 4);
            var second = new VoxelChunk(-1, 2, 4);
            Assert.That(first.TrySetBlock(1, 2, 3, 7), Is.True);
            Assert.That(first.TrySetBlock(15, 15, 15, 5), Is.True);
            Assert.That(second.TrySetBlock(15, 15, 15, 5), Is.True);
            Assert.That(second.TrySetBlock(1, 2, 3, 7), Is.True);

            Assert.That(first.ComputeStableHash(), Is.EqualTo(second.ComputeStableHash()));

            var differentPosition = new VoxelChunk(0, 2, 4);
            Assert.That(differentPosition.TrySetBlock(1, 2, 3, 7), Is.True);
            Assert.That(differentPosition.TrySetBlock(15, 15, 15, 5), Is.True);
            Assert.That(first.ComputeStableHash(), Is.Not.EqualTo(differentPosition.ComputeStableHash()));

            Assert.That(second.TrySetBlock(1, 2, 3, 8), Is.True);
            Assert.That(first.ComputeStableHash(), Is.Not.EqualTo(second.ComputeStableHash()));
        }
    }
}
