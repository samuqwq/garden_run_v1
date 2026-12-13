using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.Rendering;
using GardenRun.Systems;

namespace GardenRun.Player
{
    /// <summary>Smoothed orbit camera with a sphere-cast obstruction check.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class ThirdPersonCameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private AntInputReader input;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.1f, 0f);

        [Header("Orbit")]
        [SerializeField, Min(0.5f)] private float distance = 6f;
        [SerializeField, Min(0.01f)] private float mouseSensitivity = 0.12f;
        [SerializeField] private float minimumPitch = -10f;
        [SerializeField] private float maximumPitch = 65f;
        [SerializeField, Min(0f)] private float positionSmoothTime = 0.08f;

        [Header("Obstruction")]
        [SerializeField, Min(0.05f)] private float collisionRadius = 0.22f;
        [SerializeField, Min(0f)] private float obstructionPadding = 0.12f;
        [SerializeField, Min(0.5f)] private float minimumClearDistance = 1.6f;
        [SerializeField, Range(5f, 45f)] private float avoidanceAngleStep = 15f;
        [SerializeField] private LayerMask obstructionMask = Physics.DefaultRaycastLayers;

        private readonly RaycastHit[] _hits = new RaycastHit[12];
        private Vector3 _positionVelocity;
        private float _yaw;
        private float _pitch;
        private bool _ignoreNextLookDelta;
        private bool _firstPerson;
        private readonly Dictionary<Renderer, ShadowCastingMode> _hidden = new();
        private Transform _cargo;
        private Transform _lastPickup;

        public void Configure(Transform followTarget, AntInputReader inputReader)
        {
            target = followTarget;
            input = inputReader;
        }

        private void Start()
        {
            if (target == null)
            {
                Debug.LogError("ThirdPersonCameraController requires a target.", this);
                enabled = false;
                return;
            }

            _yaw = target.eulerAngles.y;
            _firstPerson = GardenRunSettings.FirstPerson;
            _pitch = _firstPerson ? 0f : Mathf.Clamp(transform.eulerAngles.x, minimumPitch, maximumPitch);
            _cargo = target.Find("CarryAnchor");
            UpdateVisibility();
            LockCursor();
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            UpdateVisibility();
            if (GardenRun.Systems.GameSessionManager.Instance != null &&
                (GardenRun.Systems.GameSessionManager.Instance.IsGameOver ||
                 GardenRun.Systems.GameSessionManager.Instance.IsLevelCompleted))
            {
                UnlockCursor();
                return;
            }

            HandleCursorInput();
            if (Cursor.lockState == CursorLockMode.Locked && input != null)
            {
                if (_ignoreNextLookDelta)
                {
                    _ignoreNextLookDelta = false;
                }
                else
                {
                    Vector2 look = input.LookValue;
                    _yaw += look.x * mouseSensitivity;
                    _pitch = Mathf.Clamp(_pitch - look.y * mouseSensitivity, minimumPitch, maximumPitch);
                }
            }

            if (_firstPerson)
            {
                // Stay inside the controller radius even when orbit and heading disagree.
                transform.position = target.position + Vector3.up * 1.24f;
                transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
                return;
            }

            Vector3 forward = Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.forward;
            Vector3 pivot = target.position + targetOffset;
            Vector3 cameraDirection = -forward;
            ResolveOrbitDirection(pivot, ref cameraDirection, out float allowedDistance);
            float safeDistance = Mathf.Min(distance, allowedDistance);
            Vector3 desiredPosition = pivot + cameraDirection * safeDistance;

            // Smooth only when the requested orbit is clear. When the camera has to avoid
            // geometry, move directly to the tested position so smoothing cannot drag it
            // through a wall or back into the character.
            if (allowedDistance < distance - 0.01f || Vector3.Dot(cameraDirection, -forward) < 0.999f)
            {
                transform.position = desiredPosition;
                _positionVelocity = Vector3.zero;
            }
            else
            {
                Vector3 smoothedPosition = Vector3.SmoothDamp(
                    transform.position,
                    desiredPosition,
                    ref _positionVelocity,
                    positionSmoothTime);

                Vector3 smoothedOffset = smoothedPosition - pivot;
                float smoothedDistance = smoothedOffset.magnitude;
                if (smoothedDistance < minimumClearDistance)
                    smoothedPosition = pivot + smoothedOffset.normalized * minimumClearDistance;

                Vector3 toSmoothedCamera = smoothedPosition - pivot;
                if (IsObstructed(pivot, toSmoothedCamera.normalized, toSmoothedCamera.magnitude))
                {
                    transform.position = desiredPosition;
                    _positionVelocity = Vector3.zero;
                }
                else
                {
                    transform.position = smoothedPosition;
                }
            }

            Vector3 lookDirection = pivot - transform.position;
            if (lookDirection.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(lookDirection, Vector3.up);
        }

        private void ResolveOrbitDirection(Vector3 pivot, ref Vector3 direction, out float allowedDistance)
        {
            allowedDistance = GetClearDistance(pivot, direction, distance);
            if (allowedDistance >= minimumClearDistance)
                return;

            Vector3 preferredDirection = direction;
            float bestDistance = allowedDistance;
            Vector3 bestDirection = direction;

            for (float angle = avoidanceAngleStep; angle <= 180f && bestDistance < minimumClearDistance; angle += avoidanceAngleStep)
            {
                Vector3 positive = Quaternion.AngleAxis(angle, Vector3.up) * preferredDirection;
                float positiveDistance = GetClearDistance(pivot, positive, distance);
                if (positiveDistance > bestDistance)
                {
                    bestDistance = positiveDistance;
                    bestDirection = positive;
                }
                if (angle >= 180f)
                    continue;

                Vector3 negative = Quaternion.AngleAxis(-angle, Vector3.up) * preferredDirection;
                float negativeDistance = GetClearDistance(pivot, negative, distance);
                if (negativeDistance > bestDistance)
                {
                    bestDistance = negativeDistance;
                    bestDirection = negative;
                }
            }

            direction = bestDirection;
            allowedDistance = bestDistance;
        }

        private float GetClearDistance(Vector3 pivot, Vector3 direction, float requestedDistance)
        {
            int hitCount = Physics.SphereCastNonAlloc(
                pivot, collisionRadius, direction, _hits, requestedDistance,
                obstructionMask, QueryTriggerInteraction.Ignore);

            float result = requestedDistance;
            for (int i = 0; i < hitCount; i++)
            {
                Collider hitCollider = _hits[i].collider;
                if (hitCollider == null || hitCollider.transform == target || hitCollider.transform.IsChildOf(target))
                    continue;

                result = Mathf.Min(result, Mathf.Max(0f, _hits[i].distance - obstructionPadding));
            }

            return result;
        }

        private bool IsObstructed(Vector3 pivot, Vector3 direction, float requestedDistance)
        {
            if (requestedDistance <= 0f)
                return false;

            int hitCount = Physics.SphereCastNonAlloc(
                pivot, collisionRadius, direction, _hits, requestedDistance,
                obstructionMask, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                Collider hitCollider = _hits[i].collider;
                if (hitCollider != null && hitCollider.transform != target && !hitCollider.transform.IsChildOf(target))
                    return true;
            }

            return false;
        }

        private void HandleCursorInput()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                    UnlockCursor();
                else
                    LockCursor();
            }
            else if (Cursor.lockState != CursorLockMode.Locked &&
                     Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                LockCursor();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && isActiveAndEnabled && Application.isPlaying)
                LockCursor();
        }

        private void OnDisable()
        {
            UnlockCursor();
            RestoreVisibility();
        }

        private void UpdateVisibility()
        {
            Transform pickup = _cargo && _cargo.childCount > 0 ? _cargo.GetChild(0) : null;
            bool first = GardenRunSettings.FirstPerson;
            if (first == _firstPerson && pickup == _lastPickup && (!first || _hidden.Count > 0)) return;
            RestoreVisibility();
            _firstPerson = first;
            _lastPickup = pickup;
            if (!first) return;
            HideGeometry(target.Find("Visuals"));
            HideGeometry(pickup);
        }

        private void HideGeometry(Transform root)
        {
            if (!root) return;
            foreach (Renderer part in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!part.enabled) continue;
                _hidden.Add(part, part.shadowCastingMode);
                part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }

        private void RestoreVisibility()
        {
            foreach (var entry in _hidden)
                if (entry.Key) entry.Key.shadowCastingMode = entry.Value;
            _hidden.Clear();
        }

        private void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            _ignoreNextLookDelta = true;
        }

        private static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
