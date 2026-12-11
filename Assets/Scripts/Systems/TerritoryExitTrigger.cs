using GardenRun.Player;
using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>Completes the enemy-territory level without requiring sugar.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class TerritoryExitTrigger : MonoBehaviour
    {
        [SerializeField] private string nextLevelSceneName = "Level_03";

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<AntPlayerController>() == null)
                return;

            GameSessionManager session = GameSessionManager.Instance;
            if (session != null)
                session.CompleteLevel(nextLevelSceneName);
        }
    }
}
