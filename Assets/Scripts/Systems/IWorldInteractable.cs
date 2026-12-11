using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>Contract for nearby world objects that can be activated by the player.</summary>
    public interface IWorldInteractable
    {
        bool CanInteract(GameObject interactor);
        string GetInteractionPrompt(GameObject interactor);
        void Interact(GameObject interactor);
    }
}
