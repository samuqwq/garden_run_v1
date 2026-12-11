using GardenRun.Player;
using GardenRun.UI;
using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>Sets the final level's opening guidance and carries its starting sugar to the player.</summary>
    [DisallowMultipleComponent]
    public sealed class AnthillLevelGuide : MonoBehaviour
    {
        [SerializeField] private SugarPickup startingSugar;
        [SerializeField] private GameHUD hud;
        [SerializeField] private string introduction =
            "Has regresado al hormiguero. Lleva el azúcar hasta la cámara de la reina.";

        private void Start()
        {
            if (hud == null)
                hud = FindAnyObjectByType<GameHUD>();
            if (hud != null)
            {
                hud.SetLevelName("El corazón del hormiguero");
                hud.SetObjective("Encuentra la cámara de la reina.");
                hud.SetTutorialMessage(introduction);
                Invoke(nameof(ClearIntroduction), 7f);
            }

            AntPlayerController player = FindAnyObjectByType<AntPlayerController>();
            SugarCarrier carrier = player != null ? player.GetComponent<SugarCarrier>() : null;
            if (startingSugar != null && carrier != null && !carrier.IsCarryingSugar)
                carrier.TryCarry(startingSugar);
        }

        public void NotifyQueenChamberReached()
        {
            if (hud != null)
                hud.SetObjective("Entrega el cubo de azúcar a la reina.");
        }

        private void ClearIntroduction()
        {
            if (hud != null)
                hud.SetTutorialMessage(string.Empty);
        }
    }
}
