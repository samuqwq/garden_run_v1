using GardenRun.Player;
using GardenRun.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GardenRun.UI
{
    /// <summary>Provisional Canvas HUD for level state and contextual notifications.</summary>
    [DisallowMultipleComponent]
    public sealed class GameHUD : MonoBehaviour
    {
        [SerializeField] private Text livesText;
        [SerializeField] private Text levelText;
        [SerializeField] private Text objectiveText;
        [SerializeField] private Text sugarText;
        [SerializeField] private Text interactionText;
        [SerializeField] private Text checkpointText;
        [SerializeField] private GameObject defeatPanel;
        [SerializeField] private Button retryButton;
        [SerializeField] private GameObject levelCompletePanel;
        [SerializeField] private Text levelCompleteText;
        [SerializeField] private Button continueButton;
        [SerializeField] private Text tutorialText;
        [SerializeField] private string objective = "Activa el checkpoint y recoge el azúcar.";
        [SerializeField] private string displayLevelName;

        private GameSessionManager _session;
        private SugarCarrier _carrier;
        private QueenInteraction _queenInteraction;
        private PlayerInteractionController _interaction;
        private GameObject _retryButton;
        private bool _showingFinalVictory;
        private string _finalVictoryMessage = string.Empty;

        private void Start()
        {
            _session = GameSessionManager.Instance;
            _queenInteraction = FindAnyObjectByType<QueenInteraction>();
            AntPlayerController player = FindAnyObjectByType<AntPlayerController>();
            if (player != null)
            {
                _carrier = player.GetComponent<SugarCarrier>();
                _interaction = player.GetComponent<PlayerInteractionController>();
            }

            if (objectiveText != null)
                objectiveText.text = $"Objetivo: {objective}";
            if (levelText != null)
                levelText.text = $"Nivel: {GetLevelLabel()}";
            if (defeatPanel != null)
                defeatPanel.SetActive(false);
            if (defeatPanel != null)
                _retryButton = defeatPanel.transform.Find("RetryButton")?.gameObject;
            if (retryButton == null && _retryButton != null)
                retryButton = _retryButton.GetComponent<Button>();
            if (retryButton != null)
                retryButton.onClick.AddListener(RetryLevel);
            if (levelCompletePanel != null)
                levelCompletePanel.SetActive(false);
            if (continueButton == null && levelCompletePanel != null)
                continueButton = levelCompletePanel.transform.Find("ContinueButton")?.GetComponent<Button>();
            if (continueButton != null)
                continueButton.onClick.AddListener(LoadNextLevel);
        }

        private void OnDestroy()
        {
            if (retryButton != null)
                retryButton.onClick.RemoveListener(RetryLevel);
            if (continueButton != null)
                continueButton.onClick.RemoveListener(LoadNextLevel);
        }

        private void Update()
        {
            if (_session != null)
            {
                if (livesText != null)
                    livesText.text = $"Vidas: {_session.LivesRemaining}";
                if (checkpointText != null)
                {
                    checkpointText.text = _session.IsCheckpointNoticeVisible
                        ? _session.CheckpointNotice
                        : string.Empty;
                }
                if (defeatPanel != null && defeatPanel.activeSelf != _session.IsGameOver)
                {
                    defeatPanel.SetActive(_session.IsGameOver);
                    GameObject retrySelection = _retryButton != null
                        ? _retryButton
                        : retryButton != null ? retryButton.gameObject : null;
                    if (_session.IsGameOver && retrySelection != null && EventSystem.current != null)
                        EventSystem.current.SetSelectedGameObject(retrySelection);
                }

                if (levelCompletePanel != null && levelCompletePanel.activeSelf != _session.IsLevelCompleted)
                {
                    levelCompletePanel.SetActive(_session.IsLevelCompleted);
                    if (_session.IsLevelCompleted && continueButton != null && EventSystem.current != null)
                        EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
                }

                if (_session.IsLevelCompleted && levelCompleteText != null)
                {
                    levelCompleteText.text = _showingFinalVictory
                        ? _finalVictoryMessage
                        : _session.CanLoadNextLevel
                            ? $"¡Nivel completado!\nSiguiente: {_session.NextLevelSceneName}"
                            : $"¡Nivel completado!\nSiguiente: {_session.NextLevelSceneName} (pendiente)";
                }

                if (continueButton != null)
                    continueButton.interactable = _session.CanLoadNextLevel;
            }

            if (sugarText != null)
                sugarText.text = _queenInteraction != null && _queenInteraction.HasDelivered
                    ? "Azúcar: entregada"
                    : _carrier != null && _carrier.IsCarryingSugar
                        ? "Azúcar: transportando"
                        : "Azúcar: no recogida";

            if (interactionText != null)
                interactionText.text = _interaction != null && !string.IsNullOrEmpty(_interaction.CurrentPrompt)
                    ? _interaction.CurrentPrompt
                    : string.Empty;
        }

        public void RetryLevel()
        {
            if (_session != null)
                _session.RetryLevel();
        }

        public void LoadNextLevel()
        {
            if (_session != null)
                _session.LoadNextLevel();
        }

        public void SetObjective(string value)
        {
            objective = value;
            if (objectiveText != null)
                objectiveText.text = $"Objetivo: {objective}";
        }

        public void SetLevelName(string value)
        {
            displayLevelName = value;
            if (levelText != null)
                levelText.text = $"Nivel: {GetLevelLabel()}";
        }

        public void SetTutorialMessage(string value)
        {
            if (tutorialText != null)
                tutorialText.text = value;
        }

        public void ShowFinalVictory(string message)
        {
            _showingFinalVictory = true;
            _finalVictoryMessage = message;
            if (levelCompletePanel != null)
                levelCompletePanel.SetActive(true);
            if (levelCompleteText != null)
                levelCompleteText.text = message;
            if (continueButton != null)
            {
                continueButton.interactable = false;
                continueButton.gameObject.SetActive(false);
            }
        }

        private string GetLevelLabel()
        {
            return string.IsNullOrWhiteSpace(displayLevelName)
                ? SceneManager.GetActiveScene().name
                : displayLevelName;
        }
    }
}
