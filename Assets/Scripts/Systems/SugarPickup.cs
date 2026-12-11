using GardenRun.Player;
using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>One-time pickup that attaches its visual to the ant's carry point.</summary>
    [DisallowMultipleComponent]
    public sealed class SugarPickup : MonoBehaviour, IWorldInteractable
    {
        private bool _collected;

        public bool CanInteract(GameObject interactor)
        {
            SugarCarrier carrier = interactor.GetComponent<SugarCarrier>();
            return !_collected && carrier != null && !carrier.IsCarryingSugar;
        }

        public string GetInteractionPrompt(GameObject interactor) => "E - Recoger azúcar";

        public void Interact(GameObject interactor)
        {
            SugarCarrier carrier = interactor.GetComponent<SugarCarrier>();
            if (carrier != null)
                carrier.TryCarry(this);
        }

        public bool MarkCollected()
        {
            if (_collected)
                return false;

            _collected = true;
            Collider[] colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;
            return true;
        }
    }
}
