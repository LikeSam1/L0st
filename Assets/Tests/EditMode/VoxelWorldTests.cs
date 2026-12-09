using System;
using MekaSim.VoxelSystem;
using NUnit.Framework;

namespace MekaSim.Tests
{
    public sealed class VoxelWorldTests
    {
        [Test]
        public void TerrainGenerationIsDeterministicAndSeeded()
        {
            var first = VoxelTerrainGenerator.GenerateChunk(0, 0, 0, 12345);
            var same = VoxelTerrainGenerator.GenerateChunk(0, 0, 0, 12345);
            var different = VoxelTerrainGenerator.GenerateChunk(0, 0, 0, 54321);

            Assert.That(first.ComputeStableHash(), Is.EqualTo(same.ComputeStableHash()));
            Assert.That(first.ComputeStableHash(), Is.Not.EqualTo(different.ComputeStableHash()));
        }

        [Test]
        public void TerrainHeightAndChunkDataAgreeAcrossHorizontalBoundary()
        {
            const int seed = -91;
            var left = VoxelTerrainGenerator.GenerateChunk(0, 0, 0, seed);
            var right = VoxelTerrainGenerator.GenerateChunk(1, 0, 0, seed);

            for (var z = 0; z < VoxelChunk.EdgeLength; z++)
            {
                var leftHeight = VoxelTerrainGenerator.HeightAt(15, z, seed);
                var rightHeight = VoxelTerrainGenerator.HeightAt(16, z, seed);
                Assert.That(Math.Abs(leftHeight - rightHeight), Is.LessThanOrEqualTo(1));

                for (var y = 0; y < VoxelChunk.EdgeLength; y++)
                {
                    left.TryGetBlock(15, y, z, out var leftBlock);
                    right.TryGetBlock(0, y, z, out var rightBlock);
                    Assert.That(leftBlock, Is.EqualTo(VoxelTerrainGenerator.GetGeneratedBlock(15, y, z, seed)));
                    Assert.That(rightBlock, Is.EqualTo(VoxelTerrainGenerator.GetGeneratedBlock(16, y, z, seed)));
                }
            }
        }

        [Test]
        public void WorldResolvesGlobalCoordinatesAndRejectsOutsideCells()
        {
            var world = new VoxelWorld(2, 1, 2, 77);
            Assert.That(world.ChunkCount, Is.EqualTo(4));
            Assert.That(world.TryGetBlockAtWorld(15, 0, 0, out _), Is.True);
            Assert.That(world.TryGetBlockAtWorld(16, 0, 0, out _), Is.True);
            Assert.That(world.TryGetBlockAtWorld(32, 0, 0, out var outside), Is.False);
            Assert.That(outside, Is.EqualTo(VoxelChunk.AirBlockId));
        }

        [Test]
        public void WorldTracksOnlyChangesFromGeneratedTerrainAndSortsThem()
        {
            var world = new VoxelWorld(2, 1, 1, 8);
            var original = VoxelTerrainGenerator.GetGeneratedBlock(15, 0, 0, world.Seed);
            var changed = original == VoxelChunk.AirBlockId ? (byte)1 : VoxelChunk.AirBlockId;

            Assert.That(world.TrySetBlockAtWorld(15, 0, 0, changed), Is.True);
            Assert.That(world.TrySetBlockAtWorld(16, 0, 0, 9), Is.True);
            var edits = world.CopyEdits();
            Assert.That(edits, Has.Length.EqualTo(2));
            Assert.That(edits[0].X, Is.EqualTo(15));
            Assert.That(edits[1].X, Is.EqualTo(16));

            Assert.That(world.TrySetBlockAtWorld(15, 0, 0, original), Is.True);
            Assert.That(world.CopyEdits(), Has.Length.EqualTo(1));
        }

        [Test]
        public void ApplyingEditsIsAtomicForOutOfBoundsAndDuplicateCoordinates()
        {
            var world = new VoxelWorld(1, 1, 1, 6);
            var edits = new[]
            {
                new VoxelEdit(0, 4, 0, 7),
                new VoxelEdit(16, 0, 0, 8)
            };

            Assert.That(world.TryApplyEdits(edits), Is.False);
            Assert.That(world.CopyEdits(), Is.Empty);
            Assert.That(
                world.TryApplyEdits(new[] { new VoxelEdit(1, 1, 1, 1), new VoxelEdit(1, 1, 1, 2) }),
                Is.False);
            Assert.That(world.CopyEdits(), Is.Empty);
        }
    }
}
