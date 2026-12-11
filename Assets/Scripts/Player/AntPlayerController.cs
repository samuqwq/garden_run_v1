using UnityEngine;

namespace GardenRun.Player
{
    /// <summary>Camera-relative third-person movement using a CharacterController.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController), typeof(AntInputReader))]
    public sealed class AntPlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0f)] private float walkSpeed = 3.2f;
        [SerializeField, Min(0f)] private float runSpeed = 5.2f;
        [SerializeField, Min(0.1f)] private float acceleration = 18f;
        [SerializeField, Min(0.1f)] private float rotationSharpness = 12f;

        [Header("Jump and gravity")]
        [SerializeField, Min(0.1f)] private float jumpHeight = 1.45f;
        [SerializeField, Min(0.1f)] private float gravityMagnitude = 24f;

        private CharacterController _characterController;
        private AntInputReader _input;
        private Transform _cameraTransform;
        private Vector3 _horizontalVelocity;
        private Vector3 _pendingExternalDisplacement;
        private float _verticalVelocity;
        private float _movementSpeedMultiplier = 1f;
        private float _supportContactHeight = float.NegativeInfinity;

        public bool IsGrounded { get; private set; }
        public bool LandedThisFrame { get; private set; }
        public bool IsRunning { get; private set; }
        public Collider GroundSupportCollider { get; private set; }
        public float CurrentHorizontalSpeed => _horizontalVelocity.magnitude;
        public float VerticalVelocity => _verticalVelocity;
        public float MovementSpeedMultiplier
        {
            get => _movementSpeedMultiplier;
            set => _movementSpeedMultiplier = Mathf.Max(0f, value);
        }

        /// <summary>Queues a small environment displacement to be resolved by the existing controller.</summary>
        public void AddExternalDisplacement(Vector3 displacement)
        {
            _pendingExternalDisplacement = Vector3.ClampMagnitude(
                _pendingExternalDisplacement + displacement,
                0.12f);
        }

        /// <summary>Moves the character safely and clears inherited momentum for respawn.</summary>
        public void TeleportTo(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = _characterController != null && _characterController.enabled;
            if (wasEnabled)
                _characterController.enabled = false;

            transform.SetPositionAndRotation(position, rotation);
            _horizontalVelocity = Vector3.zero;
            _pendingExternalDisplacement = Vector3.zero;
            _verticalVelocity = 0f;
            IsGrounded = false;
            LandedThisFrame = false;

            if (wasEnabled)
                _characterController.enabled = true;
        }

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _input = GetComponent<AntInputReader>();
            Camera mainCamera = Camera.main;
            _cameraTransform = mainCamera != null ? mainCamera.transform : null;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            GroundSupportCollider = null;
            _supportContactHeight = float.NegativeInfinity;
            bool groundedBeforeMove = _characterController.isGrounded;
            if (groundedBeforeMove && _verticalVelocity < 0f)
                _verticalVelocity = -2f;

            Vector2 input = Vector2.ClampMagnitude(_input.MoveValue, 1f);
            Vector3 forward = _cameraTransform != null
                ? Vector3.ProjectOnPlane(_cameraTransform.forward, Vector3.up).normalized
                : Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f)
                forward = transform.forward;

            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 moveDirection = forward * input.y + right * input.x;
            if (moveDirection.sqrMagnitude > 1f)
                moveDirection.Normalize();

            IsRunning = _input.SprintHeld && input.sqrMagnitude > 0.01f;
            float targetSpeed = (IsRunning ? runSpeed : walkSpeed) * _movementSpeedMultiplier;
            Vector3 targetVelocity = moveDirection * (targetSpeed * input.magnitude);
            _horizontalVelocity = Vector3.MoveTowards(
                _horizontalVelocity,
                targetVelocity,
                acceleration * deltaTime);

            if (_input.JumpPressedThisFrame && groundedBeforeMove)
                _verticalVelocity = Mathf.Sqrt(2f * gravityMagnitude * jumpHeight);

            _verticalVelocity -= gravityMagnitude * deltaTime;
            Vector3 frameMotion = (_horizontalVelocity + Vector3.up * _verticalVelocity) * deltaTime;
            frameMotion += _pendingExternalDisplacement;
            _pendingExternalDisplacement = Vector3.zero;
            _characterController.Move(frameMotion);

            IsGrounded = _characterController.isGrounded;
            LandedThisFrame = !groundedBeforeMove && IsGrounded;
            if (IsGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f;

            if (moveDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
                float blend = 1f - Mathf.Exp(-rotationSharpness * deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, blend);
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit == null || hit.normal.y < 0.5f || hit.point.y < _supportContactHeight)
                return;

            _supportContactHeight = hit.point.y;
            GroundSupportCollider = hit.collider;
        }
    }
}
