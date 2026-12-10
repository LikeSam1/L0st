using MekaSim.VoxelSystem;
using UnityEngine;

namespace MekaSim.VoxelRendering
{
    public sealed class VoxelChunkInteractor : MonoBehaviour
    {
        private static readonly Color[] MaterialColors =
        {
            new Color(0.2f, 0.72f, 0.82f, 1f),
            new Color(0.9f, 0.5f, 0.18f, 1f),
            new Color(0.58f, 0.4f, 0.86f, 1f)
        };

        [SerializeField] private Camera targetCamera;
        [SerializeField] private VoxelWorldView worldView;
        [SerializeField] private byte placementBlockId = 1;
        [SerializeField] private float interactionDistance = 100f;

        private int _materialColorIndex;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = GetComponent<Camera>();
            }

            if (worldView == null)
            {
                worldView = FindFirstObjectByType<VoxelWorldView>();
            }
        }

        private void Start()
        {
            if (targetCamera == null || worldView == null)
            {
                Debug.LogError("Voxel interaction requires a camera and a VoxelWorldView in the scene.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (KeyboardLayoutSettingsMenu.IsOpen)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                _materialColorIndex = (_materialColorIndex + 1) % MaterialColors.Length;
                worldView.SetMaterialColor(MaterialColors[_materialColorIndex]);
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            if (Input.GetMouseButtonDown(0) && TryGetVoxelHit(out var placementHit))
            {
                placementHit.collider.GetComponent<VoxelChunkView>()
                    .TryPlaceAtWorldHit(placementHit.point, placementHit.normal, placementBlockId);
            }

            if (Input.GetMouseButtonDown(1) && TryGetVoxelHit(out var removalHit))
            {
                removalHit.collider.GetComponent<VoxelChunkView>()
                    .TryRemoveAtWorldHit(removalHit.point, removalHit.normal);
            }
        }

        private void OnGUI()
        {
            GUI.Box(
                new Rect(16f, Screen.height - 74f, 640f, 58f),
                $"{KeyboardLayoutSettings.CurrentMovementLabel}: move | Mouse: look | Space: jump | Click L/R: edit voxels\nR: recolor | Shift: fast | F5/F9: save/load | F8: benchmark | Esc: pause/settings");

            var centerX = Screen.width * 0.5f;
            var centerY = Screen.height * 0.5f;
            var previousColor = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(centerX - 6f, centerY - 1f, 12f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(centerX - 1f, centerY - 6f, 2f, 12f), Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        private bool TryGetVoxelHit(out RaycastHit hit)
        {
            var ray = targetCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            return Physics.Raycast(ray, out hit, interactionDistance)
                && hit.collider.GetComponent<VoxelChunkView>() != null;
        }
    }
}
