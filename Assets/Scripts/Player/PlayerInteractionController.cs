using GardenRun.Systems;
using UnityEngine;

namespace GardenRun.Player
{
    /// <summary>Finds the closest usable world interaction and invokes it once per press.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AntInputReader))]
    public sealed class PlayerInteractionController : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float interactionRadius = 2.2f;
        [SerializeField] private Vector3 queryOffset = new Vector3(0f, 0.8f, 0f);

        private readonly Collider[] _overlaps = new Collider[32];
        private AntInputReader _input;
        private IWorldInteractable _currentTarget;
        private int _lastInteractionFrame = -1;

        public string CurrentPrompt { get; private set; } = string.Empty;
        public bool HasTarget => _currentTarget != null;

        private void Awake() => _input = GetComponent<AntInputReader>();

        private void Update()
        {
            FindClosestTarget();
            CurrentPrompt = _currentTarget != null
                ? _currentTarget.GetInteractionPrompt(gameObject)
                : string.Empty;

            if (_input.InteractPressedThisFrame && _lastInteractionFrame != Time.frameCount)
            {
                _lastInteractionFrame = Time.frameCount;
                IWorldInteractable target = _currentTarget;
                if (target != null && target.CanInteract(gameObject))
                    target.Interact(gameObject);

                FindClosestTarget();
                CurrentPrompt = _currentTarget != null
                    ? _currentTarget.GetInteractionPrompt(gameObject)
                    : string.Empty;
            }
        }

        private void FindClosestTarget()
        {
            int count = Physics.OverlapSphereNonAlloc(
                transform.position + queryOffset,
                interactionRadius,
                _overlaps,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);

            IWorldInteractable closest = null;
            float closestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider overlap = _overlaps[i];
                if (overlap == null)
                    continue;

                MonoBehaviour[] behaviours = overlap.GetComponentsInParent<MonoBehaviour>();
                for (int j = 0; j < behaviours.Length; j++)
                {
                    if (!(behaviours[j] is IWorldInteractable interactable) ||
                        !interactable.CanInteract(gameObject))
                        continue;

                    float distance = (overlap.ClosestPoint(transform.position + queryOffset) -
                                      (transform.position + queryOffset)).sqrMagnitude;
                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        closest = interactable;
                    }
                }
            }

            _currentTarget = closest;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position + queryOffset, interactionRadius);
        }
    }
}
