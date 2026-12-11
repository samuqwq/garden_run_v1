using GardenRun.Player;
using UnityEngine;

namespace GardenRun.Enemies
{
    /// <summary>Distance, field-of-view, and obstacle-aware perception for enemy ants.</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyPerception : MonoBehaviour
    {
        [SerializeField] private Transform eyePoint;
        [SerializeField] private AntPlayerController target;
        [SerializeField, Min(0.5f)] private float viewDistance = 9f;
        [SerializeField, Range(15f, 360f)] private float fieldOfView = 110f;
        [SerializeField, Min(0f)] private float alertMemory = 2f;

        private float _alertUntil = -1f;

        public AntPlayerController Target => target;
        public bool IsPlayerVisible { get; private set; }
        public bool IsAlerted => Time.time < _alertUntil;
        public Vector3 LastKnownPlayerPosition { get; private set; }
        public float LastVisibleTime { get; private set; } = -100f;
        public float ViewDistance => viewDistance;

        public void Configure(Transform eyes, float distance, float fov, float memory = 2f)
        {
            eyePoint = eyes;
            viewDistance = Mathf.Max(0.5f, distance);
            fieldOfView = Mathf.Clamp(fov, 15f, 360f);
            alertMemory = Mathf.Max(0f, memory);
        }

        private void Update()
        {
            if (target == null)
                target = FindAnyObjectByType<AntPlayerController>();

            IsPlayerVisible = CanSeePlayer();
            if (!IsPlayerVisible)
                return;

            LastKnownPlayerPosition = target.transform.position;
            LastVisibleTime = Time.time;
            _alertUntil = Time.time + alertMemory;
        }

        private bool CanSeePlayer()
        {
            if (target == null)
                return false;

            Vector3 origin = eyePoint != null
                ? eyePoint.position
                : transform.position + Vector3.up * 0.8f;
            Vector3 destination = target.transform.position + Vector3.up * 0.65f;
            Vector3 toPlayer = destination - origin;
            float distance = toPlayer.magnitude;
            if (distance > viewDistance || distance < 0.05f)
                return false;

            Vector3 horizontalForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 horizontalToPlayer = Vector3.ProjectOnPlane(toPlayer, Vector3.up).normalized;
            if (fieldOfView < 359f && Vector3.Angle(horizontalForward, horizontalToPlayer) > fieldOfView * 0.5f)
                return false;

            RaycastHit[] hits = Physics.RaycastAll(origin, toPlayer / distance, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                Transform hitTransform = hits[i].transform;
                if (hitTransform == null || hitTransform == transform || hitTransform.IsChildOf(transform))
                    continue;

                return hitTransform == target.transform || hitTransform.IsChildOf(target.transform);
            }

            return false;
        }
    }
}
