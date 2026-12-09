using System;
using System.IO;
using MekaSim.VoxelRendering;
using MekaSim.VoxelSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MekaSim.Tests
{
    public sealed class VoxelPersistenceAndPerformanceTests
    {
        [Test]
        public void SaveCodecRoundTripsDeterministicWorldEdits()
        {
            var original = new VoxelWorld(2, 1, 2, 245);
            Assert.That(original.TrySetBlockAtWorld(15, 2, 4, VoxelChunk.AirBlockId), Is.True);
            Assert.That(original.TrySetBlockAtWorld(16, 3, 4, 9), Is.True);

            var data = VoxelWorldSaveCodec.Serialize(original);
            Assert.That(VoxelWorldSaveCodec.Serialize(original), Is.EqualTo(data));
            Assert.That(VoxelWorldSaveCodec.TryDeserialize(data, out var snapshot, out var error), Is.True, error);
            Assert.That(snapshot.ChunkCountX, Is.EqualTo(2));
            Assert.That(snapshot.ChunkCountY, Is.EqualTo(1));
            Assert.That(snapshot.ChunkCountZ, Is.EqualTo(2));
            Assert.That(snapshot.Seed, Is.EqualTo(245));

            var restored = new VoxelWorld(
                snapshot.ChunkCountX,
                snapshot.ChunkCountY,
                snapshot.ChunkCountZ,
                snapshot.Seed);
            Assert.That(restored.TryApplyEdits(snapshot.CopyEdits()), Is.True);
            Assert.That(restored.CopyEdits(), Is.EqualTo(original.CopyEdits()));
            Assert.That(restored.GetBlockAtWorldOrAir(15, 2, 4), Is.EqualTo(VoxelChunk.AirBlockId));
            Assert.That(restored.GetBlockAtWorldOrAir(16, 3, 4), Is.EqualTo(9));
        }

        [Test]
        public void SaveCodecRejectsTruncationAndChecksumCorruption()
        {
            var data = VoxelWorldSaveCodec.Serialize(new VoxelWorld(1, 1, 1, 12));
            var corrupt = (byte[])data.Clone();
            corrupt[corrupt.Length - 1] ^= 0x80;

            Assert.That(VoxelWorldSaveCodec.TryDeserialize(new byte[] { 1, 2, 3 }, out _, out var truncatedError), Is.False);
            Assert.That(truncatedError, Does.Contain("truncated"));
            Assert.That(VoxelWorldSaveCodec.TryDeserialize(corrupt, out _, out var checksumError), Is.False);
            Assert.That(checksumError, Does.Contain("checksum"));
        }

        [Test]
        public void WorldViewSavesAndReloadsLocalEditsFromPersistentStorage()
        {
            var fileName = "MekaSimEditMode-" + Guid.NewGuid().ToString("N") + ".dat";
            var path = Path.Combine(Application.persistentDataPath, fileName);
            var worldObject = new GameObject("Voxel persistence test world");
            try
            {
                var worldView = worldObject.AddComponent<VoxelWorldView>();
                var serializedObject = new SerializedObject(worldView);
                serializedObject.FindProperty("saveFileName").stringValue = fileName;
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
                worldView.InitializeWorld();

                Assert.That(worldView.World.ChunkCount, Is.EqualTo(16));
                Assert.That(worldView.TrySetBlockAtWorld(15, 12, 8, 9), Is.True);
                Assert.That(worldView.TrySetBlockAtWorld(15, 15, 8, 2), Is.True);
                var edgeView = worldObject.GetComponent<VoxelChunkView>();
                Assert.That(edgeView.TryPlaceAtWorldHit(new Vector3(16f, 15.5f, 8.5f), Vector3.right, 1), Is.True);
                Assert.That(worldView.World.GetBlockAtWorldOrAir(16, 15, 8), Is.EqualTo(1));
                Assert.That(worldView.SaveWorld(), Is.True);
                Assert.That(worldView.TrySetBlockAtWorld(15, 12, 8, 8), Is.True);
                Assert.That(worldView.LoadWorld(), Is.True);
                Assert.That(worldView.World.GetBlockAtWorldOrAir(15, 12, 8), Is.EqualTo(9));
                Assert.That(worldView.World.GetBlockAtWorldOrAir(16, 15, 8), Is.EqualTo(1));
                Assert.That(worldView.TrySetBlockAtWorld(15, 12, 8, 10), Is.True);
                Assert.That(worldView.SaveWorld(), Is.True);
                Assert.That(worldView.TrySetBlockAtWorld(15, 12, 8, 8), Is.True);
                Assert.That(worldView.LoadWorld(), Is.True);
                Assert.That(worldView.World.GetBlockAtWorldOrAir(15, 12, 8), Is.EqualTo(10));
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                UnityEngine.Object.DestroyImmediate(worldObject);
            }
        }

        [Test]
        public void BenchmarkProducesRepeatableWorkloadCountsAndTimings()
        {
            var report = VoxelWorldPerformanceBenchmark.Run(4, 1, 4, 1337, 5);

            Assert.That(report.ChunkCountX, Is.EqualTo(4));
            Assert.That(report.ChunkCountY, Is.EqualTo(1));
            Assert.That(report.ChunkCountZ, Is.EqualTo(4));
            Assert.That(report.Repetitions, Is.EqualTo(5));
            Assert.That(report.ExposedFaceCount, Is.GreaterThan(0));
            Assert.That(report.TriangleCount, Is.EqualTo(report.ExposedFaceCount * 2));
            Assert.That(report.GenerationMedianMilliseconds, Is.GreaterThanOrEqualTo(0));
            Assert.That(report.MeshingMedianMilliseconds, Is.GreaterThanOrEqualTo(0));
            TestContext.WriteLine(report.ToString());
        }
    }
}
