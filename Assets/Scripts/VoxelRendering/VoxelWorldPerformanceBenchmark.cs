using System;
using System.Globalization;
using MekaSim.VoxelSystem;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace MekaSim.VoxelRendering
{
    public sealed class VoxelWorldBenchmarkReport
    {
        internal VoxelWorldBenchmarkReport(
            int seed,
            int chunkCountX,
            int chunkCountY,
            int chunkCountZ,
            int repetitions,
            int exposedFaceCount,
            double generationMedianMilliseconds,
            double meshingMedianMilliseconds)
        {
            Seed = seed;
            ChunkCountX = chunkCountX;
            ChunkCountY = chunkCountY;
            ChunkCountZ = chunkCountZ;
            Repetitions = repetitions;
            ExposedFaceCount = exposedFaceCount;
            GenerationMedianMilliseconds = generationMedianMilliseconds;
            MeshingMedianMilliseconds = meshingMedianMilliseconds;
        }

        public int Seed { get; }
        public int ChunkCountX { get; }
        public int ChunkCountY { get; }
        public int ChunkCountZ { get; }
        public int Repetitions { get; }
        public int ExposedFaceCount { get; }
        public int TriangleCount => ExposedFaceCount * 2;
        public double GenerationMedianMilliseconds { get; }
        public double MeshingMedianMilliseconds { get; }

        public override string ToString()
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "Voxel benchmark v1; seed={0}; chunks={1}x{2}x{3}; repetitions={4}; exposedFaces={5}; triangles={6}; generationMedianMs={7:F3}; meshingMedianMs={8:F3}",
                Seed,
                ChunkCountX,
                ChunkCountY,
                ChunkCountZ,
                Repetitions,
                ExposedFaceCount,
                TriangleCount,
                GenerationMedianMilliseconds,
                MeshingMedianMilliseconds);
        }
    }

    public static class VoxelWorldPerformanceBenchmark
    {
        private const int DefaultRepetitions = 5;

        public static VoxelWorldBenchmarkReport Run(
            int chunkCountX,
            int chunkCountY,
            int chunkCountZ,
            int seed,
            int repetitions = DefaultRepetitions)
        {
            if (repetitions < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(repetitions));
            }

            Measure(chunkCountX, chunkCountY, chunkCountZ, seed);
            var generationTimes = new double[repetitions];
            var meshingTimes = new double[repetitions];
            var expectedFaceCount = -1;

            for (var repetition = 0; repetition < repetitions; repetition++)
            {
                var report = Measure(chunkCountX, chunkCountY, chunkCountZ, seed);
                generationTimes[repetition] = report.GenerationMilliseconds;
                meshingTimes[repetition] = report.MeshingMilliseconds;
                if (expectedFaceCount < 0)
                {
                    expectedFaceCount = report.ExposedFaceCount;
                }
                else if (expectedFaceCount != report.ExposedFaceCount)
                {
                    throw new InvalidOperationException("The deterministic benchmark produced inconsistent mesh counts.");
                }
            }

            Array.Sort(generationTimes);
            Array.Sort(meshingTimes);
            return new VoxelWorldBenchmarkReport(
                seed,
                chunkCountX,
                chunkCountY,
                chunkCountZ,
                repetitions,
                expectedFaceCount,
                Median(generationTimes),
                Median(meshingTimes));
        }

        private static Measurement Measure(int chunkCountX, int chunkCountY, int chunkCountZ, int seed)
        {
            var timer = Stopwatch.StartNew();
            var world = new VoxelWorld(chunkCountX, chunkCountY, chunkCountZ, seed);
            timer.Stop();
            var generationMilliseconds = timer.Elapsed.TotalMilliseconds;
            var exposedFaceCount = 0;
            timer.Restart();

            for (var z = 0; z < chunkCountZ; z++)
            {
                for (var y = 0; y < chunkCountY; y++)
                {
                    for (var x = 0; x < chunkCountX; x++)
                    {
                        world.TryGetChunk(x, y, z, out var chunk);
                        var mesh = VoxelMeshBuilder.Build(chunk, world.GetBlockAtWorldOrAir);
                        exposedFaceCount += mesh.vertexCount / 4;
                        if (Application.isPlaying)
                        {
                            UnityEngine.Object.Destroy(mesh);
                        }
                        else
                        {
                            UnityEngine.Object.DestroyImmediate(mesh);
                        }
                    }
                }
            }

            timer.Stop();
            return new Measurement(generationMilliseconds, timer.Elapsed.TotalMilliseconds, exposedFaceCount);
        }

        private static double Median(double[] values)
        {
            var middle = values.Length / 2;
            return values.Length % 2 == 0
                ? (values[middle - 1] + values[middle]) * 0.5
                : values[middle];
        }

        private readonly struct Measurement
        {
            public Measurement(double generationMilliseconds, double meshingMilliseconds, int exposedFaceCount)
            {
                GenerationMilliseconds = generationMilliseconds;
                MeshingMilliseconds = meshingMilliseconds;
                ExposedFaceCount = exposedFaceCount;
            }

            public double GenerationMilliseconds { get; }
            public double MeshingMilliseconds { get; }
            public int ExposedFaceCount { get; }
        }
    }
}
