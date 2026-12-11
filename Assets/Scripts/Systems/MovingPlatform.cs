using GardenRun.Player;
using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>Oscillates a platform and carries a grounded CharacterController standing on it.</summary>
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class MovingPlatform : MonoBehaviour
    {
        [SerializeField] private Vector3 localTravelAxis = Vector3.forward;
        [SerializeField, Min(0f)] private float travelDistance = 1.1f;
        [SerializeField, Min(0.01f)] private float cyclesPerSecond = 0.12f;
        [SerializeField, Min(0f)] private float phaseOffset;

        [Header("Optional waypoint route")]
        [SerializeField] private bool useWaypointRoute;
        [SerializeField] private Vector3[] localWaypoints = { Vector3.zero, new Vector3(0f, 0f, 5f) };
        [SerializeField, Min(0.01f)] private float waypointSpeed = 1.2f;
        [SerializeField, Min(0f)] private float endpointPause = 0.5f;
        [SerializeField] private bool pingPong = true;

        private Collider _platformCollider;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private int _targetWaypoint = 1;
        private int _routeDirection = 1;
        private float _pauseUntil;
        private bool _waitingAtWaypoint;

        private void Awake()
        {
            _platformCollider = GetComponent<Collider>();
            _startPosition = transform.position;
            _startRotation = transform.rotation;
        }

        private void Update()
        {
            AntPlayerController player = FindAnyObjectByType<AntPlayerController>();
            bool isRiding = player != null && player.IsGrounded && player.GroundSupportCollider == _platformCollider;

            if (useWaypointRoute)
            {
                MoveOnWaypointRoute(player, isRiding);
                return;
            }

            Vector3 axis = transform.parent != null
                ? transform.parent.TransformDirection(localTravelAxis).normalized
                : localTravelAxis.normalized;
            float phase = (Time.time + phaseOffset) * cyclesPerSecond * Mathf.PI * 2f;
            Vector3 destination = _startPosition + axis * (Mathf.Sin(phase) * travelDistance);
            Vector3 delta = destination - transform.position;
            transform.position = destination;

            if (delta.sqrMagnitude > 0.000001f && isRiding)
                player.AddExternalDisplacement(delta);
        }

        /// <summary>Configures a reversible or looping path in offsets from the platform's start position.</summary>
        public void ConfigureWaypointRoute(Vector3[] points, float speed, float pauseAtEnds, bool returnToStart = true)
        {
            if (points == null || points.Length < 2)
                return;

            localWaypoints = points;
            waypointSpeed = Mathf.Max(0.01f, speed);
            endpointPause = Mathf.Max(0f, pauseAtEnds);
            pingPong = returnToStart;
            useWaypointRoute = true;
            _targetWaypoint = 1;
            _routeDirection = 1;
            _waitingAtWaypoint = false;
        }

        private void MoveOnWaypointRoute(AntPlayerController player, bool isRiding)
        {
            if (localWaypoints == null || localWaypoints.Length < 2)
                return;

            if (_waitingAtWaypoint)
            {
                if (Time.time < _pauseUntil)
                    return;

                if (pingPong)
                {
                    if (_targetWaypoint >= localWaypoints.Length - 1)
                        _routeDirection = -1;
                    else if (_targetWaypoint <= 0)
                        _routeDirection = 1;

                    _targetWaypoint = Mathf.Clamp(_targetWaypoint + _routeDirection, 0, localWaypoints.Length - 1);
                }
                else
                {
                    _targetWaypoint = (_targetWaypoint + 1) % localWaypoints.Length;
                }

                _waitingAtWaypoint = false;
            }

            Vector3 destination = _startPosition + _startRotation * localWaypoints[_targetWaypoint];
            Vector3 nextPosition = Vector3.MoveTowards(transform.position, destination, waypointSpeed * Time.deltaTime);
            Vector3 delta = nextPosition - transform.position;
            transform.position = nextPosition;

            if (delta.sqrMagnitude > 0.000001f && isRiding && player != null)
                player.AddExternalDisplacement(delta);

            if ((destination - nextPosition).sqrMagnitude <= 0.0001f)
            {
                transform.position = destination;
                bool isEndpoint = _targetWaypoint == 0 || _targetWaypoint == localWaypoints.Length - 1;
                if (isEndpoint)
                {
                    _waitingAtWaypoint = true;
                    _pauseUntil = Time.time + endpointPause;
                }
                else if (!pingPong)
                {
                    _waitingAtWaypoint = true;
                    _pauseUntil = Time.time;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.8f);
            Vector3 axis = transform.parent != null
                ? transform.parent.TransformDirection(localTravelAxis).normalized
                : localTravelAxis.normalized;
            Gizmos.DrawLine(transform.position - axis * travelDistance, transform.position + axis * travelDistance);
        }
    }
}
