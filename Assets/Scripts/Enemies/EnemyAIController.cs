using UnityEngine;

namespace GardenRun.Enemies
{
    /// <summary>Controlled patrol, lookout, and short pursuit behaviours for Level_02.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController), typeof(EnemyPerception))]
    public sealed class EnemyAIController : MonoBehaviour
    {
        [SerializeField] private EnemyBehaviorType behavior;
        [SerializeField] private Transform[] routePoints;
        [SerializeField, Min(0.1f)] private float moveSpeed = 1.6f;
        [SerializeField, Min(0.1f)] private float turnSpeed = 300f;
        [SerializeField, Min(0.1f)] private float waypointTolerance = 0.35f;
        [SerializeField, Min(0f)] private float investigateDuration = 2.5f;
        [SerializeField, Range(0f, 100f)] private float sentinelSweepAngle = 45f;

        private CharacterController _controller;
        private EnemyPerception _perception;
        private int _routeIndex;
        private bool _pursuing;
        private Vector3 _homePosition;
        private Quaternion _watchRotation;

        public EnemyBehaviorType Behavior => behavior;
        public EnemyPerception Perception => _perception;
        public int RoutePointCount => routePoints == null ? 0 : routePoints.Length;

        public void Configure(EnemyBehaviorType type, Transform[] points, float speed,
            float investigationSeconds = 2.5f, float sweepAngle = 45f)
        {
            behavior = type;
            routePoints = points;
            moveSpeed = Mathf.Max(0.1f, speed);
            investigateDuration = Mathf.Max(0f, investigationSeconds);
            sentinelSweepAngle = Mathf.Clamp(sweepAngle, 0f, 100f);
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _perception = GetComponent<EnemyPerception>();
            _homePosition = transform.position;
            _watchRotation = transform.rotation;
        }

        private void Update()
        {
            if (GameSessionManagerIsFrozen())
                return;

            if (behavior == EnemyBehaviorType.Sentinel)
            {
                Watch();
                ApplyGravityOnly();
                return;
            }

            if (_perception.IsPlayerVisible)
                _pursuing = true;
            else if (_pursuing && Time.time - _perception.LastVisibleTime > investigateDuration)
                _pursuing = false;

            Vector3 destination = _pursuing
                ? (_perception.IsPlayerVisible
                    ? _perception.Target.transform.position
                    : _perception.LastKnownPlayerPosition)
                : GetRouteDestination();

            MoveToward(destination);
        }

        private void Watch()
        {
            float yaw = Mathf.Sin(Time.time * 0.6f) * sentinelSweepAngle;
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                _watchRotation * Quaternion.Euler(0f, yaw, 0f),
                turnSpeed * Time.deltaTime);
        }

        private Vector3 GetRouteDestination()
        {
            if (routePoints == null || routePoints.Length == 0)
                return _homePosition;

            Transform point = routePoints[Mathf.Clamp(_routeIndex, 0, routePoints.Length - 1)];
            if (point == null)
                return _homePosition;

            Vector3 offset = point.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude <= waypointTolerance)
                _routeIndex = (_routeIndex + 1) % routePoints.Length;

            return point.position;
        }

        private void MoveToward(Vector3 destination)
        {
            Vector3 offset = destination - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance <= waypointTolerance)
            {
                ApplyGravityOnly();
                return;
            }

            Vector3 direction = offset / distance;
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation,
                turnSpeed * Time.deltaTime);

            Vector3 motion = direction * (moveSpeed * Time.deltaTime);
            if (_controller.isGrounded)
                motion.y = -1.5f * Time.deltaTime;
            else
                motion.y = Physics.gravity.y * Time.deltaTime;

            _controller.Move(motion);
        }

        private void ApplyGravityOnly()
        {
            if (!_controller.isGrounded)
                _controller.Move(Vector3.up * (Physics.gravity.y * Time.deltaTime));
        }

        private static bool GameSessionManagerIsFrozen()
        {
            GardenRun.Systems.GameSessionManager session = GardenRun.Systems.GameSessionManager.Instance;
            return session != null && (session.IsGameOver || session.IsLevelCompleted || session.IsRespawning);
        }
    }
}
