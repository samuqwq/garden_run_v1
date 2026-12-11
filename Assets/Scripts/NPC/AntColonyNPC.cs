using UnityEngine;

namespace GardenRun.NPC
{
    /// <summary>Non-blocking allied ant that can stay in place or patrol a short route.</summary>
    [DisallowMultipleComponent]
    public sealed class AntColonyNPC : MonoBehaviour
    {
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField, Min(0f)] private float moveSpeed = 0.8f;
        [SerializeField, Min(0.1f)] private float turnSpeed = 8f;
        [SerializeField] private bool patrol;

        private Transform[] _legs;
        private Quaternion[] _legRestRotations;
        private int _targetIndex;
        private int _direction = 1;
        private float _gait;

        public bool IsPatrolling => patrol && patrolPoints != null && patrolPoints.Length > 1;

        private void Awake()
        {
            Transform visuals = transform.Find("Visuals");
            string[] names =
            {
                "Leg_L_Front", "Leg_R_Front", "Leg_L_Middle",
                "Leg_R_Middle", "Leg_L_Back", "Leg_R_Back"
            };
            _legs = new Transform[names.Length];
            _legRestRotations = new Quaternion[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                _legs[i] = visuals != null ? visuals.Find(names[i]) : null;
                if (_legs[i] != null)
                    _legRestRotations[i] = _legs[i].localRotation;
            }
        }

        public void ConfigurePatrol(Transform[] points, float speed)
        {
            patrolPoints = points;
            moveSpeed = Mathf.Max(0f, speed);
            patrol = points != null && points.Length > 1;
            _targetIndex = 0;
            _direction = 1;
        }

        private void Update()
        {
            bool walking = IsPatrolling;
            if (walking)
            {
                Vector3 target = patrolPoints[_targetIndex].position;
                Vector3 delta = target - transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude < 0.04f)
                {
                    _targetIndex += _direction;
                    if (_targetIndex >= patrolPoints.Length || _targetIndex < 0)
                    {
                        _direction *= -1;
                        _targetIndex += _direction * 2;
                    }
                }
                else
                {
                    Vector3 direction = delta.normalized;
                    transform.position += direction * (moveSpeed * Time.deltaTime);
                    Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation, look, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
                }
            }

            if (walking)
                _gait += Time.deltaTime * 8f;
            for (int i = 0; i < _legs.Length; i++)
            {
                if (_legs[i] == null)
                    continue;
                float phase = _gait + (i % 2 == 0 ? 0f : Mathf.PI) + (i / 2) * 1.1f;
                float swing = walking ? Mathf.Sin(phase) * 18f : 0f;
                _legs[i].localRotation = Quaternion.Slerp(
                    _legs[i].localRotation,
                    _legRestRotations[i] * Quaternion.Euler(swing, 0f, 0f),
                    1f - Mathf.Exp(-12f * Time.deltaTime));
            }
        }
    }
}
