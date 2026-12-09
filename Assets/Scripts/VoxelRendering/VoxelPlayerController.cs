using UnityEngine;

namespace MekaSim.VoxelRendering
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class VoxelPlayerController : MonoBehaviour
    {
        private const float PlayerEyeHeight = 1.7f;

        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float fastMoveMultiplier = 2f;
        [SerializeField] private float jumpSpeed = 6f;
        [SerializeField] private float gravity = 20f;
        [SerializeField] private float mouseSensitivity = 2f;

        private CharacterController _characterController;
        private float _yaw;
        private float _pitch;
        private float _verticalSpeed;

        private void Awake()
        {
            EnsureCharacterController();
            var angles = transform.eulerAngles;
            _yaw = angles.y;
            _pitch = angles.x > 180f ? angles.x - 360f : angles.x;
        }

        private void Start()
        {
            SnapToTerrain();
            SetCursorLocked(true);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                SetCursorLocked(false);
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
                {
                    SetCursorLocked(true);
                }

                return;
            }

            _yaw += Input.GetAxisRaw("Mouse X") * mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - Input.GetAxisRaw("Mouse Y") * mouseSensitivity, -85f, 85f);
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);

            var input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f)
            {
                input.Normalize();
            }

            var speed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? fastMoveMultiplier : 1f);
            var horizontal = Quaternion.Euler(0f, _yaw, 0f) * new Vector3(input.x, 0f, input.y);
            var grounded = _characterController.isGrounded;
            if (grounded && _verticalSpeed < 0f)
            {
                _verticalSpeed = -2f;
            }

            if (grounded && Input.GetKeyDown(KeyCode.Space))
            {
                _verticalSpeed = jumpSpeed;
            }

            _verticalSpeed -= gravity * Time.deltaTime;
            Move((horizontal * speed + Vector3.up * _verticalSpeed) * Time.deltaTime);
        }

        public CollisionFlags Move(Vector3 displacement)
        {
            EnsureCharacterController();
            return _characterController.Move(displacement);
        }

        private void EnsureCharacterController()
        {
            if (_characterController == null)
            {
                _characterController = GetComponent<CharacterController>();
            }

            _characterController.height = 1.8f;
            _characterController.radius = 0.3f;
            _characterController.center = new Vector3(0f, -0.9f, 0f);
            _characterController.stepOffset = 0.3f;
            _characterController.skinWidth = 0.08f;
        }

        private void SnapToTerrain()
        {
            var rayOrigin = transform.position + Vector3.up * 32f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out var hit, 64f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                transform.position = hit.point + Vector3.up * PlayerEyeHeight;
            }
        }

        private void OnDisable()
        {
            SetCursorLocked(false);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
