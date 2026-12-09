using MekaSim.VoxelRendering;
using MekaSim.VoxelSystem;
using NUnit.Framework;
using UnityEngine;

namespace MekaSim.Tests
{
    public sealed class VoxelRenderingTests
    {
        [Test]
        public void MeshContainsOnlyExposedFaces()
        {
            var chunk = new VoxelChunk(0, 0, 0);
            Assert.That(chunk.TrySetBlock(0, 0, 0, 1), Is.True);

            var singleBlockMesh = VoxelMeshBuilder.Build(chunk);
            try
            {
                Assert.That(VoxelMeshBuilder.CountExposedFaces(chunk), Is.EqualTo(6));
                Assert.That(singleBlockMesh.vertexCount, Is.EqualTo(24));
                Assert.That(singleBlockMesh.triangles, Has.Length.EqualTo(36));
            }
            finally
            {
                Object.DestroyImmediate(singleBlockMesh);
            }

            Assert.That(chunk.TrySetBlock(1, 0, 0, 1), Is.True);
            var adjacentBlocksMesh = VoxelMeshBuilder.Build(chunk);
            try
            {
                Assert.That(VoxelMeshBuilder.CountExposedFaces(chunk), Is.EqualTo(10));
                Assert.That(adjacentBlocksMesh.vertexCount, Is.EqualTo(40));
                Assert.That(adjacentBlocksMesh.triangles, Has.Length.EqualTo(60));
            }
            finally
            {
                Object.DestroyImmediate(adjacentBlocksMesh);
            }
        }

        [Test]
        public void NeighborChunksHideFacesAcrossChunkBoundary()
        {
            var world = new VoxelWorld(2, 1, 1, 13);
            world.TryGetChunk(0, 0, 0, out var leftChunk);
            world.TryGetChunk(1, 0, 0, out var rightChunk);
            var leftBaseFaces = VoxelMeshBuilder.CountExposedFaces(leftChunk, world.GetBlockAtWorldOrAir);
            var rightBaseFaces = VoxelMeshBuilder.CountExposedFaces(rightChunk, world.GetBlockAtWorldOrAir);
            Assert.That(world.TrySetBlockAtWorld(15, 12, 8, 1), Is.True);
            Assert.That(world.TrySetBlockAtWorld(16, 12, 8, 1), Is.True);

            var leftMesh = VoxelMeshBuilder.Build(leftChunk, world.GetBlockAtWorldOrAir);
            var rightMesh = VoxelMeshBuilder.Build(rightChunk, world.GetBlockAtWorldOrAir);
            try
            {
                Assert.That(leftMesh.vertexCount / 4, Is.EqualTo(leftBaseFaces + 5));
                Assert.That(rightMesh.vertexCount / 4, Is.EqualTo(rightBaseFaces + 5));
            }
            finally
            {
                Object.DestroyImmediate(leftMesh);
                Object.DestroyImmediate(rightMesh);
            }
        }

        [Test]
        public void MeshBoundsMatchBlockCoordinates()
        {
            var chunk = new VoxelChunk(0, 0, 0);
            Assert.That(chunk.TrySetBlock(3, 2, 4, 1), Is.True);

            var mesh = VoxelMeshBuilder.Build(chunk);
            try
            {
                Assert.That(mesh.bounds.min, Is.EqualTo(new Vector3(3, 2, 4)));
                Assert.That(mesh.bounds.max, Is.EqualTo(new Vector3(4, 3, 5)));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void FaceCoordinatesSelectHitAndAdjacentCells()
        {
            var localHitPoint = new Vector3(1f, 0.5f, 0.5f);

            Assert.That(
                VoxelChunkView.TryGetLocalCellCoordinate(localHitPoint, Vector3.right, false, out var hitCell),
                Is.True);
            Assert.That(hitCell, Is.EqualTo(new Vector3Int(0, 0, 0)));

            Assert.That(
                VoxelChunkView.TryGetLocalCellCoordinate(localHitPoint, Vector3.right, true, out var adjacentCell),
                Is.True);
            Assert.That(adjacentCell, Is.EqualTo(new Vector3Int(1, 0, 0)));

            Assert.That(
                VoxelChunkView.TryGetLocalCellCoordinate(Vector3.zero, Vector3.left, true, out _),
                Is.False);
            Assert.That(
                VoxelChunkView.TryGetLocalCellCoordinate(localHitPoint, new Vector3(1, 1, 0), true, out _),
                Is.False);
        }

        [Test]
        public void PlacementAndRemovalUseWorldHitAndRespectChunkTransform()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            var gameObject = new GameObject("Voxel chunk test");

            try
            {
                gameObject.transform.SetPositionAndRotation(
                    new Vector3(10, 0, 0),
                    Quaternion.Euler(0, 90, 0));
                var view = gameObject.AddComponent<VoxelChunkView>();
                view.Initialize(new VoxelChunk(0, 0, 0), material);

                var positiveX = gameObject.transform.TransformDirection(Vector3.right);
                var firstHit = gameObject.transform.TransformPoint(new Vector3(1f, 0.5f, 0.5f));
                Assert.That(view.TryPlaceAtWorldHit(firstHit, positiveX, 2), Is.True);
                Assert.That(view.TryPlaceAtWorldHit(firstHit, positiveX, 2), Is.False);
                Assert.That(view.Chunk.TryGetBlock(1, 0, 0, out var placedBlock), Is.True);
                Assert.That(placedBlock, Is.EqualTo(2));

                var placedBlockHit = gameObject.transform.TransformPoint(new Vector3(2f, 0.5f, 0.5f));
                Assert.That(view.TryRemoveAtWorldHit(placedBlockHit, positiveX), Is.True);
                Assert.That(view.Chunk.TryGetBlock(1, 0, 0, out var removedBlock), Is.True);
                Assert.That(removedBlock, Is.EqualTo(VoxelChunk.AirBlockId));

                var boundaryHit = gameObject.transform.TransformPoint(new Vector3(0f, 0.5f, 0.5f));
                Assert.That(view.TryPlaceAtWorldHit(boundaryHit, Vector3.left, 1), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void MeshColliderSupportsRuntimePlacementAndRemoval()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            var gameObject = new GameObject("Voxel raycast test");

            try
            {
                var view = gameObject.AddComponent<VoxelChunkView>();
                var chunk = new VoxelChunk(0, 0, 0);
                Assert.That(chunk.TrySetBlock(0, 0, 0, 1), Is.True);
                view.Initialize(chunk, material);
                Physics.SyncTransforms();

                var placeRay = new Ray(new Vector3(0.5f, 0.5f, 3f), Vector3.back);
                Assert.That(Physics.Raycast(placeRay, out var placeHit, 4f), Is.True);
                Assert.That(placeHit.collider.GetComponent<VoxelChunkView>(), Is.SameAs(view));
                Assert.That(view.TryPlaceAtWorldHit(placeHit.point, placeHit.normal, 2), Is.True);
                Assert.That(view.Chunk.TryGetBlock(0, 0, 1, out var placedBlock), Is.True);
                Assert.That(placedBlock, Is.EqualTo(2));

                Physics.SyncTransforms();
                var removeRay = new Ray(new Vector3(0.5f, 0.5f, 3f), Vector3.back);
                Assert.That(Physics.Raycast(removeRay, out var removeHit, 4f), Is.True);
                Assert.That(view.TryRemoveAtWorldHit(removeHit.point, removeHit.normal), Is.True);
                Assert.That(view.Chunk.TryGetBlock(0, 0, 1, out var removedBlock), Is.True);
                Assert.That(removedBlock, Is.EqualTo(VoxelChunk.AirBlockId));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void RecoloringChangesOnlyTheChunkMaterialInstance()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(shader, Is.Not.Null);
            var sourceMaterial = new Material(shader);
            var gameObject = new GameObject("Voxel material test");

            try
            {
                var view = gameObject.AddComponent<VoxelChunkView>();
                view.Initialize(new VoxelChunk(0, 0, 0), sourceMaterial);
                var originalColor = sourceMaterial.color;
                var recolored = new Color(0.9f, 0.25f, 0.1f, 1f);

                view.SetMaterialColor(recolored);

                var renderedMaterial = gameObject.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.That(renderedMaterial, Is.Not.SameAs(sourceMaterial));
                Assert.That(renderedMaterial.color.r, Is.EqualTo(recolored.r).Within(0.001f));
                Assert.That(renderedMaterial.color.g, Is.EqualTo(recolored.g).Within(0.001f));
                Assert.That(renderedMaterial.color.b, Is.EqualTo(recolored.b).Within(0.001f));
                Assert.That(renderedMaterial.color.a, Is.EqualTo(recolored.a).Within(0.001f));
                Assert.That(sourceMaterial.color, Is.EqualTo(originalColor));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
                Object.DestroyImmediate(sourceMaterial);
            }
        }

        [Test]
        public void CharacterControllerCannotMoveThroughVoxelWall()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            var chunkObject = new GameObject("Voxel collision chunk");
            var playerObject = new GameObject("Voxel collision player");

            try
            {
                var chunk = new VoxelChunk(0, 0, 0);
                for (var z = 0; z < 4; z++)
                {
                    for (var x = 0; x < 5; x++)
                    {
                        chunk.TrySetBlock(x, 0, z, 1);
                    }
                }

                for (var y = 1; y <= 3; y++)
                {
                    chunk.TrySetBlock(2, y, 1, 1);
                }

                chunkObject.AddComponent<VoxelChunkView>().Initialize(chunk, material);
                playerObject.transform.position = new Vector3(0.5f, 1.7f, 1.5f);
                var player = playerObject.AddComponent<VoxelPlayerController>();
                Physics.SyncTransforms();

                player.Move(new Vector3(3f, 0f, 0f));

                Assert.That(playerObject.transform.position.x, Is.LessThan(1.75f));
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
                Object.DestroyImmediate(chunkObject);
                Object.DestroyImmediate(material);
            }
        }
    }
}
