using GardenRun.Systems;
using UnityEngine;

namespace GardenRun.Player
{
    /// <summary>Owns the carried sugar visual and applies its movement penalty.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AntPlayerController))]
    public sealed class SugarCarrier : MonoBehaviour
    {
        [SerializeField] private Transform carryAnchor;
        [SerializeField, Range(0.1f, 1f)] private float carriedSpeedMultiplier = 0.75f;

        private AntPlayerController _movement;
        private SugarPickup _carriedPickup;

        public bool IsCarryingSugar => _carriedPickup != null;

        private void Awake()
        {
            _movement = GetComponent<AntPlayerController>();
            if (carryAnchor == null)
                carryAnchor = transform.Find("CarryAnchor");
            ApplyMovementModifier();
        }

        public bool TryCarry(SugarPickup pickup)
        {
            if (pickup == null || IsCarryingSugar || carryAnchor == null || !pickup.MarkCollected())
                return false;

            _carriedPickup = pickup;
            Transform sugar = pickup.transform;
            sugar.SetParent(carryAnchor, false);
            sugar.localPosition = Vector3.zero;
            sugar.localRotation = Quaternion.identity;
            sugar.localScale = Vector3.one * 0.28f;
            ApplyMovementModifier();
            return true;
        }

        /// <summary>Places the carried sugar at a destination and clears the carry state.</summary>
        public bool TryDeliverSugar(Transform destination)
        {
            if (_carriedPickup == null)
                return false;

            SugarPickup deliveredPickup = _carriedPickup;
            _carriedPickup = null;
            if (destination != null)
            {
                deliveredPickup.transform.SetParent(null, true);
                deliveredPickup.transform.SetPositionAndRotation(destination.position, destination.rotation);
            }
            else
            {
                deliveredPickup.gameObject.SetActive(false);
            }

            ApplyMovementModifier();
            return true;
        }

        private void ApplyMovementModifier()
        {
            if (_movement != null)
                _movement.MovementSpeedMultiplier = IsCarryingSugar ? carriedSpeedMultiplier : 1f;
        }
    }
}
