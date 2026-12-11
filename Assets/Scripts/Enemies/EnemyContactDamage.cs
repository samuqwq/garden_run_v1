using GardenRun.Player;
using GardenRun.Systems;
using UnityEngine;

namespace GardenRun.Enemies
{
    /// <summary>Registers enemy contact through the existing life/respawn manager.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class EnemyContactDamage : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float hitCooldown = 0.9f;
        private float _nextHitTime;

        private void OnTriggerStay(Collider other)
        {
            if (Time.time < _nextHitTime || other.GetComponentInParent<AntPlayerController>() == null)
                return;

            GameSessionManager session = GameSessionManager.Instance;
            if (session == null || session.IsGameOver || session.IsLevelCompleted || session.IsRespawning)
                return;

            _nextHitTime = Time.time + hitCooldown;
            session.RegisterPlayerDeath();
        }
    }
}
