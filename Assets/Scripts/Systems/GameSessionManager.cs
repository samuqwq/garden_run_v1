using System.Collections;
using GardenRun.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GardenRun.Systems
{
    /// <summary>Per-level lives, checkpoint respawn, and defeat/retry flow.</summary>
    [DisallowMultipleComponent]
    public sealed class GameSessionManager : MonoBehaviour
    {
        [SerializeField, Min(1)] private int startingLives = 3;
        [SerializeField, Min(0f)] private float respawnDelay = 0.65f;
        [SerializeField] private AntPlayerController player;

        private Vector3 _initialSpawnPosition;
        private Quaternion _initialSpawnRotation;
        private Vector3 _checkpointPosition;
        private Quaternion _checkpointRotation;
        private bool _hasCheckpoint;
        private bool _isRespawning;
        private float _checkpointNoticeUntil;

        public static GameSessionManager Instance { get; private set; }
        public int LivesRemaining { get; private set; }
        public bool IsGameOver { get; private set; }
        public bool IsLevelCompleted { get; private set; }
        public bool IsRespawning => _isRespawning;
        public string NextLevelSceneName { get; private set; } = string.Empty;
        public bool CanLoadNextLevel => !string.IsNullOrWhiteSpace(NextLevelSceneName) &&
                                        Application.CanStreamedLevelBeLoaded(NextLevelSceneName);
        public string CurrentLevelName => SceneManager.GetActiveScene().name;
        public string CheckpointNotice { get; private set; } = string.Empty;
        public bool IsCheckpointNoticeVisible => Time.unscaledTime < _checkpointNoticeUntil;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            GardenRunSettings.Apply();
            if (player == null)
                player = FindAnyObjectByType<AntPlayerController>();

            LivesRemaining = startingLives;
            if (player != null)
            {
                _initialSpawnPosition = player.transform.position;
                _initialSpawnRotation = player.transform.rotation;
                _checkpointPosition = _initialSpawnPosition;
                _checkpointRotation = _initialSpawnRotation;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void ActivateCheckpoint(CheckpointMarker checkpoint)
        {
            if (checkpoint == null || IsGameOver || IsLevelCompleted || _isRespawning)
                return;

            _checkpointPosition = checkpoint.RespawnPoint.position;
            _checkpointRotation = checkpoint.RespawnPoint.rotation;
            _hasCheckpoint = true;
            CheckpointNotice = $"Checkpoint activado: {checkpoint.DisplayName}";
            _checkpointNoticeUntil = Time.unscaledTime + 2.5f;
        }

        public void RegisterPlayerDeath()
        {
            if (IsGameOver || IsLevelCompleted || _isRespawning || player == null)
                return;

            LivesRemaining = Mathf.Max(0, LivesRemaining - 1);
            if (LivesRemaining == 0)
            {
                IsGameOver = true;
                return;
            }

            StartCoroutine(RespawnAfterDelay());
        }

        /// <summary>Reloads this level so its lives, checkpoint, and pickup state are fresh.</summary>
        public void RetryLevel()
        {
            Time.timeScale = 1f;
            string scenePath = SceneManager.GetActiveScene().path;
            if (!string.IsNullOrEmpty(scenePath))
                SceneManager.LoadScene(scenePath);
            else
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void CompleteLevel(string nextLevelSceneName)
        {
            if (IsGameOver || IsLevelCompleted)
                return;

            IsLevelCompleted = true;
            NextLevelSceneName = nextLevelSceneName;
            GardenRunProgression.RecordCompletion(CurrentLevelName);
            if (player != null)
            {
                player.enabled = false;
                PlayerInteractionController interactions = player.GetComponent<PlayerInteractionController>();
                if (interactions != null)
                    interactions.enabled = false;
            }
        }

        public void LoadNextLevel()
        {
            if (CanLoadNextLevel)
                SceneManager.LoadScene(NextLevelSceneName);
        }

        private IEnumerator RespawnAfterDelay()
        {
            _isRespawning = true;
            yield return new WaitForSecondsRealtime(respawnDelay);

            Vector3 spawnPosition = _hasCheckpoint ? _checkpointPosition : _initialSpawnPosition;
            Quaternion spawnRotation = _hasCheckpoint ? _checkpointRotation : _initialSpawnRotation;
            spawnPosition = FindSafePosition(spawnPosition, player.GetComponent<CharacterController>());
            player.TeleportTo(spawnPosition, spawnRotation);
            _isRespawning = false;
        }

        private static Vector3 FindSafePosition(Vector3 preferred, CharacterController controller)
        {
            if (controller == null)
                return preferred;

            float radius = Mathf.Max(0.1f, controller.radius * 0.88f);
            float height = Mathf.Max(controller.height, radius * 2f + 0.1f);
            Vector3[] offsets =
            {
                Vector3.zero,
                Vector3.right * 0.9f,
                Vector3.left * 0.9f,
                Vector3.forward * 0.9f,
                Vector3.back * 0.9f,
                (Vector3.right + Vector3.forward).normalized * 1.25f,
                (Vector3.left + Vector3.forward).normalized * 1.25f,
                (Vector3.right + Vector3.back).normalized * 1.25f,
                (Vector3.left + Vector3.back).normalized * 1.25f
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 candidate = preferred + offsets[i];
                Vector3 lower = candidate + Vector3.up * (radius + 0.02f);
                Vector3 upper = candidate + Vector3.up * (height - radius);
                Collider[] overlaps = Physics.OverlapCapsule(
                    lower,
                    upper,
                    radius,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore);

                bool blocked = false;
                for (int j = 0; j < overlaps.Length; j++)
                {
                    if (overlaps[j] != null && overlaps[j] != controller &&
                        !overlaps[j].transform.IsChildOf(controller.transform))
                    {
                        blocked = true;
                        break;
                    }
                }

                if (!blocked)
                    return candidate;
            }

            return preferred + Vector3.up * 0.1f;
        }
    }
}
