using System;
using MekaSim.VoxelSystem;
using UnityEngine;

namespace MekaSim.VoxelRendering
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public sealed class VoxelChunkView : MonoBehaviour
    {
        private static readonly Color DefaultColor = new Color(0.2f, 0.72f, 0.82f, 1f);

        [SerializeField] private Material blockMaterial;

        private VoxelChunk _chunk;
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private MeshCollider _meshCollider;
        private Mesh _generatedMesh;
        private Material _materialInstance;
        private Material _fallbackMaterial;
        private VoxelWorld _world;
        private VoxelWorldView _worldView;

        public VoxelChunk Chunk => _chunk;

        private void Awake()
        {
            EnsureComponents();
        }

        private void Start()
        {
            if (_chunk == null)
            {
                _chunk = CreateSampleChunk();
            }

            EnsureMaterial();
            RebuildMesh();
        }

        public void Initialize(VoxelChunk chunk, Material material = null)
        {
            Initialize(chunk, null, null, material);
        }

        public void Initialize(
            VoxelChunk chunk,
            VoxelWorld world,
            VoxelWorldView worldView,
            Material material = null)
        {
            if (chunk == null)
            {
                throw new ArgumentNullException(nameof(chunk));
            }

            EnsureComponents();
            _chunk = chunk;
            _world = world;
            _worldView = worldView;
            if (material != null)
            {
                DestroyOwnedObject(_materialInstance);
                _materialInstance = null;
                blockMaterial = material;
            }

            EnsureMaterial();
            RebuildMesh();
        }

        public bool TrySetBlock(int x, int y, int z, byte blockId)
        {
            if (_chunk == null)
            {
                return false;
            }

            if (_world != null)
            {
                if (_worldView == null)
                {
                    throw new InvalidOperationException("A world-backed chunk view requires its world view.");
                }

                return _worldView.TrySetBlockAtWorld(
                    _chunk.ChunkX * VoxelChunk.EdgeLength + x,
                    _chunk.ChunkY * VoxelChunk.EdgeLength + y,
                    _chunk.ChunkZ * VoxelChunk.EdgeLength + z,
                    blockId);
            }

            if (!_chunk.TrySetBlock(x, y, z, blockId))
            {
                return false;
            }

            RebuildMesh();
            return true;
        }

        public bool TryPlaceAtWorldHit(Vector3 point, Vector3 worldNormal, byte blockId)
        {
            if (_chunk == null || blockId == VoxelChunk.AirBlockId
                || !TryGetWorldHitCellCoordinate(point, worldNormal, false, out var hitCell))
            {
                return false;
            }

            var axisNormal = GetLocalFaceNormal(worldNormal);
            var targetCell = hitCell + axisNormal;
            if (_world != null)
            {
                if (_worldView == null)
                {
                    throw new InvalidOperationException("A world-backed chunk view requires its world view.");
                }

                var worldX = _chunk.ChunkX * VoxelChunk.EdgeLength + targetCell.x;
                var worldY = _chunk.ChunkY * VoxelChunk.EdgeLength + targetCell.y;
                var worldZ = _chunk.ChunkZ * VoxelChunk.EdgeLength + targetCell.z;
                return _world.TryGetBlockAtWorld(worldX, worldY, worldZ, out var existingBlock)
                    && existingBlock == VoxelChunk.AirBlockId
                    && _worldView.TrySetBlockAtWorld(worldX, worldY, worldZ, blockId);
            }

            return _chunk.TryGetBlock(targetCell.x, targetCell.y, targetCell.z, out var localBlock)
                && localBlock == VoxelChunk.AirBlockId
                && TrySetBlock(targetCell.x, targetCell.y, targetCell.z, blockId);
        }

        public bool TryRemoveAtWorldHit(Vector3 point, Vector3 worldNormal)
        {
            if (_chunk == null
                || !TryGetWorldHitCellCoordinate(point, worldNormal, false, out var coordinate)
                || !_chunk.TryGetBlock(coordinate.x, coordinate.y, coordinate.z, out var existingBlock)
                || existingBlock == VoxelChunk.AirBlockId)
            {
                return false;
            }

            return TrySetBlock(coordinate.x, coordinate.y, coordinate.z, VoxelChunk.AirBlockId);
        }

        public void SetMaterialColor(Color color)
        {
            EnsureComponents();
            EnsureMaterial();

            if (_materialInstance == null)
            {
                _materialInstance = new Material(blockMaterial)
                {
                    name = "Voxel Prototype Material Instance"
                };
                _meshRenderer.sharedMaterial = _materialInstance;
            }

            _materialInstance.color = color;
        }

        public void RebuildMesh()
        {
            if (_chunk == null)
            {
                throw new InvalidOperationException("A voxel chunk must be initialized before rebuilding its mesh.");
            }

            EnsureComponents();
            EnsureMaterial();

            var previousMesh = _generatedMesh;
            _generatedMesh = _world == null
                ? VoxelMeshBuilder.Build(_chunk)
                : VoxelMeshBuilder.Build(_chunk, _world.GetBlockAtWorldOrAir);
            _meshFilter.sharedMesh = _generatedMesh;
            _meshCollider.sharedMesh = null;
            _meshCollider.sharedMesh = _generatedMesh;

            DestroyOwnedObject(previousMesh);
        }

        public static bool TryGetLocalCellCoordinate(
            Vector3 localHitPoint,
            Vector3 localFaceNormal,
            bool adjacentCell,
            out Vector3Int coordinate)
        {
            var axisNormal = Vector3Int.RoundToInt(localFaceNormal);
            if (axisNormal.sqrMagnitude != 1
                || (localFaceNormal - (Vector3)axisNormal).sqrMagnitude > 0.001f)
            {
                coordinate = default;
                return false;
            }

            var hitCell = Vector3Int.FloorToInt(localHitPoint - (Vector3)axisNormal * 0.001f);
            coordinate = adjacentCell ? hitCell + axisNormal : hitCell;

            return coordinate.x >= 0 && coordinate.x < VoxelChunk.EdgeLength
                && coordinate.y >= 0 && coordinate.y < VoxelChunk.EdgeLength
                && coordinate.z >= 0 && coordinate.z < VoxelChunk.EdgeLength;
        }

        private void EnsureComponents()
        {
            if (_meshFilter == null)
            {
                _meshFilter = GetComponent<MeshFilter>();
                if (_meshFilter == null)
                {
                    _meshFilter = gameObject.AddComponent<MeshFilter>();
                }
            }

            if (_meshRenderer == null)
            {
                _meshRenderer = GetComponent<MeshRenderer>();
                if (_meshRenderer == null)
                {
                    _meshRenderer = gameObject.AddComponent<MeshRenderer>();
                }
            }

            if (_meshCollider == null)
            {
                _meshCollider = GetComponent<MeshCollider>();
                if (_meshCollider == null)
                {
                    _meshCollider = gameObject.AddComponent<MeshCollider>();
                }
            }
        }

        private void EnsureMaterial()
        {
            if (blockMaterial == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    throw new InvalidOperationException("The Universal Render Pipeline/Lit shader is unavailable.");
                }

                _fallbackMaterial = new Material(shader)
                {
                    name = "Voxel Prototype Fallback Material",
                    color = DefaultColor
                };
                blockMaterial = _fallbackMaterial;
            }

            if (_materialInstance == null)
            {
                _meshRenderer.sharedMaterial = blockMaterial;
            }
        }

        private bool TryGetWorldHitCellCoordinate(
            Vector3 worldPoint,
            Vector3 worldNormal,
            bool adjacentCell,
            out Vector3Int coordinate)
        {
            var localPoint = transform.InverseTransformPoint(worldPoint);
            var localNormal = GetLocalFaceNormal(worldNormal);
            return TryGetLocalCellCoordinate(localPoint, localNormal, adjacentCell, out coordinate);
        }

        private Vector3Int GetLocalFaceNormal(Vector3 worldNormal)
        {
            var localNormal = transform.localToWorldMatrix.transpose.MultiplyVector(worldNormal).normalized;
            return Vector3Int.RoundToInt(localNormal);
        }

        private static VoxelChunk CreateSampleChunk()
        {
            var chunk = new VoxelChunk(0, 0, 0);
            for (var z = 4; z <= 11; z++)
            {
                for (var x = 4; x <= 11; x++)
                {
                    chunk.TrySetBlock(x, 0, z, 1);
                }
            }

            for (var y = 1; y <= 4; y++)
            {
                chunk.TrySetBlock(7, y, 7, 1);
            }

            chunk.TrySetBlock(8, 1, 7, 1);
            chunk.TrySetBlock(9, 2, 7, 1);
            return chunk;
        }

        private void OnDestroy()
        {
            if (_meshCollider != null)
            {
                _meshCollider.sharedMesh = null;
            }

            DestroyOwnedObject(_generatedMesh);
            DestroyOwnedObject(_materialInstance);
            DestroyOwnedObject(_fallbackMaterial);
        }

        private static void DestroyOwnedObject(UnityEngine.Object ownedObject)
        {
            if (ownedObject == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(ownedObject);
            }
            else
            {
                DestroyImmediate(ownedObject);
            }
        }
    }
}
