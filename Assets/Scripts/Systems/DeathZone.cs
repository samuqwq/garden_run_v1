using GardenRun.Player;
using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>Generic trigger entry point for death volumes; used by the temporary test zone.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class DeathZone : MonoBehaviour
    {
        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<AntPlayerController>() != null &&
                GameSessionManager.Instance != null)
                GameSessionManager.Instance.RegisterPlayerDeath();
        }
    }
}
