using GardenRun.Player;
using UnityEngine;

namespace GardenRun.Environment
{
    /// <summary>Applies a bounded, edge-faded water drift through the player's CharacterController.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class WaterCurrent : MonoBehaviour
    {
        [SerializeField] private Vector3 localFlowDirection = Vector3.forward;
        [SerializeField, Min(0f)] private float strength = 1.1f;

        private BoxCollider _zone;

        public Vector3 FlowDirection => transform.TransformDirection(localFlowDirection).normalized;
        public float Strength => strength;

        public void Configure(Vector3 direction, float force)
        {
            localFlowDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
            strength = Mathf.Max(0f, force);
        }

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            Rigidbody body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        private void Awake()
        {
            _zone = GetComponent<BoxCollider>();
            _zone.isTrigger = true;

            Rigidbody body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        private void OnTriggerStay(Collider other)
        {
            AntPlayerController player = other.GetComponentInParent<AntPlayerController>();
            if (player == null || _zone == null || strength <= 0f)
                return;

            Vector3 localPosition = transform.InverseTransformPoint(player.transform.position) - _zone.center;
            Vector3 halfSize = _zone.size * 0.5f;
            float horizontalEdge = Mathf.Min(
                1f - Mathf.Abs(localPosition.x) / Mathf.Max(halfSize.x, 0.01f),
                1f - Mathf.Abs(localPosition.z) / Mathf.Max(halfSize.z, 0.01f));
            float falloff = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(horizontalEdge));
            if (falloff <= 0f)
                return;

            player.AddExternalDisplacement(FlowDirection * (strength * falloff * Time.fixedDeltaTime));
        }
    }
}
