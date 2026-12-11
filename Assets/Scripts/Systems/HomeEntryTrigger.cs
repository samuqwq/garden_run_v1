using GardenRun.Player;
using GardenRun.UI;
using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>Completes a level when the ant returns to its entrance carrying the sugar.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class HomeEntryTrigger : MonoBehaviour
    {
        [SerializeField] private string nextLevelSceneName = "Level_02";

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            AntPlayerController player = other.GetComponentInParent<AntPlayerController>();
            if (player == null || GameSessionManager.Instance == null)
                return;

            SugarCarrier carrier = player.GetComponent<SugarCarrier>();
            if (carrier != null && carrier.IsCarryingSugar)
            {
                GameSessionManager.Instance.CompleteLevel(nextLevelSceneName);
                return;
            }

            GameHUD hud = FindAnyObjectByType<GameHUD>();
            if (hud != null)
                hud.SetTutorialMessage("Primero recoge el cubo de azúcar.");
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<AntPlayerController>() == null)
                return;

            GameHUD hud = FindAnyObjectByType<GameHUD>();
            if (hud != null)
                hud.SetTutorialMessage(string.Empty);
        }
    }
}
