using GardenRun.Player;
using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>Automatically records a safe respawn transform when the ant enters its trigger.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class CheckpointMarker : MonoBehaviour
    {
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private string displayName = "Checkpoint";

        public Transform RespawnPoint => respawnPoint != null ? respawnPoint : transform;
        public string DisplayName => displayName;

        private void Reset()
        {
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            AntPlayerController player = other.GetComponentInParent<AntPlayerController>();
            if (player == null || GameSessionManager.Instance == null)
                return;

            GameSessionManager.Instance.ActivateCheckpoint(this);
        }
    }
}
