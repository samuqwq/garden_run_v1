using GardenRun.Player;
using GardenRun.UI;
using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>One-time queen interaction that accepts the carried sugar and ends the adventure.</summary>
    [DisallowMultipleComponent]
    public sealed class QueenInteraction : MonoBehaviour, IWorldInteractable
    {
        [SerializeField] private Transform sugarDeliveryPoint;
        [SerializeField] private FinalVictoryController victoryController;
        [SerializeField] private GameHUD hud;
        [SerializeField] private string noSugarMessage =
            "Necesitas traer el cubo de azúcar para completar la expedición.";
        [SerializeField] private string deliveryPrompt = "Presiona E para entregar el cubo de azúcar.";

        private bool _delivered;

        public bool HasDelivered => _delivered;

        public bool CanInteract(GameObject interactor)
        {
            return !_delivered && interactor != null && interactor.GetComponent<SugarCarrier>() != null;
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            SugarCarrier carrier = interactor != null ? interactor.GetComponent<SugarCarrier>() : null;
            return carrier != null && carrier.IsCarryingSugar ? deliveryPrompt : noSugarMessage;
        }

        public void Interact(GameObject interactor)
        {
            if (_delivered || interactor == null)
                return;

            SugarCarrier carrier = interactor.GetComponent<SugarCarrier>();
            if (carrier == null || !carrier.IsCarryingSugar)
            {
                if (hud == null)
                    hud = FindAnyObjectByType<GameHUD>();
                if (hud != null)
                    hud.SetTutorialMessage(noSugarMessage);
                return;
            }

            if (!carrier.TryDeliverSugar(sugarDeliveryPoint))
                return;

            _delivered = true;
            if (victoryController == null)
                victoryController = FindAnyObjectByType<FinalVictoryController>();
            if (victoryController != null)
                victoryController.Begin();
        }
    }
}
