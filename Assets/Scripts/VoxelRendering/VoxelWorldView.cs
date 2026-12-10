using System;
using System.IO;
using MekaSim.VoxelSystem;
using UnityEngine;

namespace MekaSim.VoxelRendering
{
    [RequireComponent(typeof(VoxelChunkView))]
    public sealed class VoxelWorldView : MonoBehaviour
    {
        [SerializeField] private int chunkCountX = 4;
        [SerializeField] private int chunkCountY = 1;
        [SerializeField] private int chunkCountZ = 4;
        [SerializeField] private int terrainSeed = 1337;
        [SerializeField] private Material blockMaterial;
        [SerializeField] private string saveFileName = "world-v1.dat";

        private VoxelWorld _world;
        private VoxelChunkView[,,] _chunkViews;

        public VoxelWorld World => _world;
        public int ChunkViewCount => _chunkViews == null ? 0 : _chunkViews.Length;

        private void Awake()
        {
            InitializeWorld();
        }

        private void Update()
        {
            if (KeyboardLayoutSettingsMenu.IsOpen)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.F5))
            {
                SaveWorld();
            }

            if (Input.GetKeyDown(KeyCode.F9))
            {
                LoadWorld();
            }

            if (Input.GetKeyDown(KeyCode.F8))
            {
                Debug.Log(VoxelWorldPerformanceBenchmark.Run(
                    chunkCountX,
                    chunkCountY,
                    chunkCountZ,
                    terrainSeed).ToString(), this);
            }
        }

        public void InitializeWorld()
        {
            if (_world != null)
            {
                return;
            }

            _world = new VoxelWorld(chunkCountX, chunkCountY, chunkCountZ, terrainSeed);
            _chunkViews = new VoxelChunkView[chunkCountX, chunkCountY, chunkCountZ];
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var rootView = GetComponent<VoxelChunkView>();

            for (var z = 0; z < chunkCountZ; z++)
            {
                for (var y = 0; y < chunkCountY; y++)
                {
                    for (var x = 0; x < chunkCountX; x++)
                    {
                        VoxelChunkView view;
                        if (x == 0 && y == 0 && z == 0)
                        {
                            view = rootView;
                        }
                        else
                        {
                            var chunkObject = new GameObject($"Voxel Chunk {x},{y},{z}");
                            chunkObject.transform.SetParent(transform, false);
                            view = chunkObject.AddComponent<VoxelChunkView>();
                        }

                        view.transform.localPosition = new Vector3(
                            x * VoxelChunk.EdgeLength,
                            y * VoxelChunk.EdgeLength,
                            z * VoxelChunk.EdgeLength);
                        view.transform.localRotation = Quaternion.identity;
                        view.Initialize(_world.TryGetChunk(x, y, z, out var chunk) ? chunk : null, _world, this, blockMaterial);
                        _chunkViews[x, y, z] = view;
                    }
                }
            }
        }

        public bool TrySetBlockAtWorld(int worldX, int worldY, int worldZ, byte blockId)
        {
            if (_world == null || !_world.TrySetBlockAtWorld(worldX, worldY, worldZ, blockId))
            {
                return false;
            }

            var chunkX = worldX / VoxelChunk.EdgeLength;
            var chunkY = worldY / VoxelChunk.EdgeLength;
            var chunkZ = worldZ / VoxelChunk.EdgeLength;
            RebuildChunk(chunkX, chunkY, chunkZ);

            var localX = worldX % VoxelChunk.EdgeLength;
            var localY = worldY % VoxelChunk.EdgeLength;
            var localZ = worldZ % VoxelChunk.EdgeLength;
            if (localX == 0) RebuildChunk(chunkX - 1, chunkY, chunkZ);
            if (localX == VoxelChunk.EdgeLength - 1) RebuildChunk(chunkX + 1, chunkY, chunkZ);
            if (localY == 0) RebuildChunk(chunkX, chunkY - 1, chunkZ);
            if (localY == VoxelChunk.EdgeLength - 1) RebuildChunk(chunkX, chunkY + 1, chunkZ);
            if (localZ == 0) RebuildChunk(chunkX, chunkY, chunkZ - 1);
            if (localZ == VoxelChunk.EdgeLength - 1) RebuildChunk(chunkX, chunkY, chunkZ + 1);
            return true;
        }

        public void SetMaterialColor(Color color)
        {
            if (_chunkViews == null)
            {
                return;
            }

            foreach (var view in _chunkViews)
            {
                view.SetMaterialColor(color);
            }
        }

        public bool SaveWorld()
        {
            if (_world == null)
            {
                Debug.LogError("Cannot save because the voxel world is not initialized.", this);
                return false;
            }

            var path = GetSavePath();
            var temporaryPath = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllBytes(temporaryPath, VoxelWorldSaveCodec.Serialize(_world));
                if (File.Exists(path))
                {
                    File.Replace(temporaryPath, path, null);
                }
                else
                {
                    File.Move(temporaryPath, path);
                }

                Debug.Log($"Voxel world saved to {path}", this);
                return true;
            }
            catch (IOException exception)
            {
                Debug.LogError($"Could not save voxel world to {path}: {exception.Message}", this);
                return false;
            }
            catch (UnauthorizedAccessException exception)
            {
                Debug.LogError($"Could not save voxel world to {path}: {exception.Message}", this);
                return false;
            }
        }

        public bool LoadWorld()
        {
            var path = GetSavePath();
            if (!File.Exists(path))
            {
                Debug.LogWarning($"No voxel world save exists at {path}.", this);
                return false;
            }

            byte[] data;
            try
            {
                data = File.ReadAllBytes(path);
            }
            catch (IOException exception)
            {
                Debug.LogError($"Could not read voxel world from {path}: {exception.Message}", this);
                return false;
            }
            catch (UnauthorizedAccessException exception)
            {
                Debug.LogError($"Could not read voxel world from {path}: {exception.Message}", this);
                return false;
            }

            if (!VoxelWorldSaveCodec.TryDeserialize(data, out var snapshot, out var error))
            {
                Debug.LogError($"Could not load voxel world from {path}: {error}", this);
                return false;
            }

            if (snapshot.ChunkCountX != chunkCountX
                || snapshot.ChunkCountY != chunkCountY
                || snapshot.ChunkCountZ != chunkCountZ
                || snapshot.Seed != terrainSeed)
            {
                Debug.LogError("The save dimensions and terrain seed do not match this preview configuration.", this);
                return false;
            }

            var restoredWorld = new VoxelWorld(chunkCountX, chunkCountY, chunkCountZ, terrainSeed);
            if (!restoredWorld.TryApplyEdits(snapshot.CopyEdits()))
            {
                Debug.LogError("The voxel save contains edits outside the configured world.", this);
                return false;
            }

            _world = restoredWorld;
            for (var z = 0; z < chunkCountZ; z++)
            {
                for (var y = 0; y < chunkCountY; y++)
                {
                    for (var x = 0; x < chunkCountX; x++)
                    {
                        _world.TryGetChunk(x, y, z, out var chunk);
                        _chunkViews[x, y, z].Initialize(chunk, _world, this, blockMaterial);
                    }
                }
            }

            Debug.Log($"Voxel world loaded from {path}", this);
            return true;
        }

        private void OnApplicationQuit()
        {
            SaveWorld();
        }

        private void RebuildChunk(int chunkX, int chunkY, int chunkZ)
        {
            if (chunkX >= 0 && chunkX < chunkCountX
                && chunkY >= 0 && chunkY < chunkCountY
                && chunkZ >= 0 && chunkZ < chunkCountZ)
            {
                _chunkViews[chunkX, chunkY, chunkZ].RebuildMesh();
            }
        }

        private string GetSavePath()
        {
            var safeFileName = Path.GetFileName(saveFileName);
            if (string.IsNullOrWhiteSpace(safeFileName))
            {
                throw new InvalidOperationException("The voxel world save file name must not be empty.");
            }

            return Path.Combine(Application.persistentDataPath, safeFileName);
        }
    }
}
