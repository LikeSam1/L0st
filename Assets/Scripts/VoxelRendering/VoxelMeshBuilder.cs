using System;
using System.Collections.Generic;
using MekaSim.VoxelSystem;
using UnityEngine;
using UnityEngine.Rendering;

namespace MekaSim.VoxelRendering
{
    public static class VoxelMeshBuilder
    {
        private static readonly Vector3Int[] NeighborOffsets =
        {
            Vector3Int.right,
            Vector3Int.left,
            Vector3Int.up,
            Vector3Int.down,
            new Vector3Int(0, 0, 1),
            new Vector3Int(0, 0, -1)
        };

        private static readonly Vector3[] FaceNormals =
        {
            Vector3.right,
            Vector3.left,
            Vector3.up,
            Vector3.down,
            Vector3.forward,
            Vector3.back
        };

        private static readonly Vector3[] FaceCorners =
        {
            new Vector3(1, 0, 0), new Vector3(1, 1, 0), new Vector3(1, 1, 1), new Vector3(1, 0, 1),
            new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 1, 1), new Vector3(0, 1, 0),
            new Vector3(0, 1, 0), new Vector3(0, 1, 1), new Vector3(1, 1, 1), new Vector3(1, 1, 0),
            new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 0, 1), new Vector3(0, 0, 1),
            new Vector3(0, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 1, 1), new Vector3(0, 1, 1),
            new Vector3(0, 0, 0), new Vector3(0, 1, 0), new Vector3(1, 1, 0), new Vector3(1, 0, 0)
        };

        public static Mesh Build(VoxelChunk chunk)
        {
            return Build(chunk, null);
        }

        public static Mesh Build(VoxelChunk chunk, Func<int, int, int, byte> getBlockAtWorld)
        {
            if (chunk == null)
            {
                throw new ArgumentNullException(nameof(chunk));
            }

            var faceCount = CountExposedFaces(chunk, getBlockAtWorld);
            var vertices = new List<Vector3>(faceCount * 4);
            var normals = new List<Vector3>(faceCount * 4);
            var triangles = new List<int>(faceCount * 6);

            for (var z = 0; z < VoxelChunk.EdgeLength; z++)
            {
                for (var y = 0; y < VoxelChunk.EdgeLength; y++)
                {
                    for (var x = 0; x < VoxelChunk.EdgeLength; x++)
                    {
                        if (!chunk.TryGetBlock(x, y, z, out var blockId) || blockId == VoxelChunk.AirBlockId)
                        {
                            continue;
                        }

                        var blockPosition = new Vector3(x, y, z);
                        for (var face = 0; face < NeighborOffsets.Length; face++)
                        {
                            if (IsFaceExposed(chunk, x, y, z, NeighborOffsets[face], getBlockAtWorld))
                            {
                                AddFace(vertices, normals, triangles, blockPosition, face);
                            }
                        }
                    }
                }
            }

            var mesh = new Mesh
            {
                name = "Voxel Chunk Exposed Faces",
                indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static int CountExposedFaces(VoxelChunk chunk)
        {
            return CountExposedFaces(chunk, null);
        }

        public static int CountExposedFaces(
            VoxelChunk chunk,
            Func<int, int, int, byte> getBlockAtWorld)
        {
            if (chunk == null)
            {
                throw new ArgumentNullException(nameof(chunk));
            }

            var count = 0;
            for (var z = 0; z < VoxelChunk.EdgeLength; z++)
            {
                for (var y = 0; y < VoxelChunk.EdgeLength; y++)
                {
                    for (var x = 0; x < VoxelChunk.EdgeLength; x++)
                    {
                        if (!chunk.TryGetBlock(x, y, z, out var blockId) || blockId == VoxelChunk.AirBlockId)
                        {
                            continue;
                        }

                        for (var face = 0; face < NeighborOffsets.Length; face++)
                        {
                            if (IsFaceExposed(chunk, x, y, z, NeighborOffsets[face], getBlockAtWorld))
                            {
                                count++;
                            }
                        }
                    }
                }
            }

            return count;
        }

        private static bool IsFaceExposed(
            VoxelChunk chunk,
            int x,
            int y,
            int z,
            Vector3Int offset,
            Func<int, int, int, byte> getBlockAtWorld)
        {
            var neighborX = x + offset.x;
            var neighborY = y + offset.y;
            var neighborZ = z + offset.z;
            if (chunk.TryGetBlock(neighborX, neighborY, neighborZ, out var neighborId))
            {
                return neighborId == VoxelChunk.AirBlockId;
            }

            if (getBlockAtWorld == null)
            {
                return true;
            }

            var worldX = chunk.ChunkX * VoxelChunk.EdgeLength + neighborX;
            var worldY = chunk.ChunkY * VoxelChunk.EdgeLength + neighborY;
            var worldZ = chunk.ChunkZ * VoxelChunk.EdgeLength + neighborZ;
            return getBlockAtWorld(worldX, worldY, worldZ) == VoxelChunk.AirBlockId;
        }

        private static void AddFace(
            List<Vector3> vertices,
            List<Vector3> normals,
            List<int> triangles,
            Vector3 blockPosition,
            int face)
        {
            var firstVertex = vertices.Count;
            var cornerOffset = face * 4;
            for (var corner = 0; corner < 4; corner++)
            {
                vertices.Add(blockPosition + FaceCorners[cornerOffset + corner]);
                normals.Add(FaceNormals[face]);
            }

            triangles.Add(firstVertex);
            triangles.Add(firstVertex + 1);
            triangles.Add(firstVertex + 2);
            triangles.Add(firstVertex);
            triangles.Add(firstVertex + 2);
            triangles.Add(firstVertex + 3);
        }
    }
}
