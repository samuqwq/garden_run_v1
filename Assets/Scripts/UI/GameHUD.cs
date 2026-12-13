using System.Collections;
using System.Collections.Generic;
using GardenRun.Player;
using GardenRun.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GardenRun.UI
{
    /// <summary>World-themed HUD and result screens, driven by the existing game systems.</summary>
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
        [SerializeField] private string objective = "Explora el entorno y completa la misión.";
        [SerializeField] private string displayLevelName;

        private static readonly Color Moss = new Color32(34, 53, 39, 238);
        private static readonly Color MossLight = new Color32(58, 79, 53, 255);
        private static readonly Color Cream = new Color32(245, 235, 211, 255);
        private static readonly Color Amber = new Color32(225, 167, 75, 255);

        private GameSessionManager _session;
        private SugarCarrier _carrier;
        private QueenInteraction _queenInteraction;
        private PlayerInteractionController _interaction;
        private GameObject _retryButtonObject;
        private Button _menuResultButton;
        private Button _menuDefeatButton;
        private Text _missionValue;
        private Text _sugarValue;
        private CanvasGroup _titleGroup;
        private readonly List<AntLifeIconGraphic> _lifeIcons = new List<AntLifeIconGraphic>(3);
        private bool _showingFinalVictory;
        private bool _hasConfiguredObjective;
        private string _finalVictoryMessage = string.Empty;
        private int _lastLives = -1;
        private Font _bodyFont;
        private Font _titleFont;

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

            _bodyFont = Font.CreateDynamicFontFromOSFont("Arial", 20);
            _titleFont = Font.CreateDynamicFontFromOSFont("Georgia", 34);
            ConfigureSourceCanvas();
            BuildThemedHud();
            PrepareResultPanels();

            if (retryButton != null) retryButton.onClick.AddListener(RetryLevel);
            if (continueButton != null) continueButton.onClick.AddListener(LoadNextLevel);
            if (defeatPanel != null) defeatPanel.SetActive(false);
            if (levelCompletePanel != null) levelCompletePanel.SetActive(false);
            GardenRunSettings.Apply();
            UpdateLiveHud(true);
            StartCoroutine(ShowLevelTitle());
        }

        private void OnDestroy()
        {
            if (retryButton != null) retryButton.onClick.RemoveListener(RetryLevel);
            if (continueButton != null) continueButton.onClick.RemoveListener(LoadNextLevel);
            if (_menuResultButton != null) _menuResultButton.onClick.RemoveListener(ReturnToMenu);
            if (_menuDefeatButton != null) _menuDefeatButton.onClick.RemoveListener(ReturnToMenu);
        }

        private void Update()
        {
            if (_session == null) _session = GameSessionManager.Instance;
            if (_session != null)
            {
                UpdateLives(_session.LivesRemaining);
                if (checkpointText != null)
                    checkpointText.text = _session.IsCheckpointNoticeVisible ? _session.CheckpointNotice : string.Empty;

                bool defeated = _session.IsGameOver;
                bool completed = _session.IsLevelCompleted;
                if (defeatPanel != null && defeatPanel.activeSelf != defeated)
                {
                    defeatPanel.SetActive(defeated);
                    if (defeated) AnimatePanel(defeatPanel.transform);
                    GameObject selection = _menuDefeatButton != null ? _menuDefeatButton.gameObject : _retryButtonObject;
                    if (defeated && selection != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(selection);
                }
                if (levelCompletePanel != null && levelCompletePanel.activeSelf != completed)
                {
                    levelCompletePanel.SetActive(completed);
                    if (completed) AnimatePanel(levelCompletePanel.transform);
                    if (completed && continueButton != null && continueButton.gameObject.activeSelf && EventSystem.current != null)
                        EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
                }

                if (completed) UpdateResultMessage();
                if (continueButton != null) continueButton.interactable = _session.CanLoadNextLevel;
            }
            UpdateLiveHud(false);
        }

        private void ConfigureSourceCanvas()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = .5f;
            }
            Transform oldStatus = transform.Find("StatusPanel");
            if (oldStatus != null) oldStatus.gameObject.SetActive(false);
        }

        private void BuildThemedHud()
        {
            Transform oldRoot = transform.Find("GardenRunHUD");
            if (oldRoot != null) Destroy(oldRoot.gameObject);
            GameObject root = new GameObject("GardenRunHUD", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            Stretch(root.GetComponent<RectTransform>());

            GameObject lifePanel = CreatePanel(root.transform, "LifePanel", new Vector2(330, 92), new Vector2(32, -30), new Vector2(0, 1), Moss);
            CreateText(lifePanel.transform, "LivesCaption", "VIDAS", 15, _bodyFont, new Color32(196, 209, 177, 255), TextAnchor.MiddleLeft,
                new Vector2(25, -17), new Vector2(190, 18), new Vector2(0, 1));
            for (int i = 0; i < 3; i++)
            {
                GameObject icon = new GameObject("AntLife_" + (i + 1), typeof(RectTransform), typeof(CanvasRenderer), typeof(AntLifeIconGraphic));
                icon.transform.SetParent(lifePanel.transform, false);
                RectTransform rect = icon.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0, 0);
                rect.pivot = new Vector2(0, .5f);
                rect.sizeDelta = new Vector2(37, 34);
                rect.anchoredPosition = new Vector2(27 + i * 52, 28);
                AntLifeIconGraphic iconGraphic = icon.GetComponent<AntLifeIconGraphic>();
                iconGraphic.color = Amber;
                _lifeIcons.Add(iconGraphic);
            }
            livesText = CreateText(lifePanel.transform, "LivesValue", "3 / 3", 17, _bodyFont, Cream, TextAnchor.MiddleRight,
                new Vector2(-22, -36), new Vector2(96, 28), new Vector2(1, 1));

            Vector2 missionPosition = SceneManager.GetActiveScene().name == "Level_02"
                ? new Vector2(-32, -278)
                : new Vector2(-32, -30);
            GameObject missionPanel = CreatePanel(root.transform, "MissionPanel", new Vector2(445, 128), missionPosition, new Vector2(1, 1), Moss);
            levelText = CreateText(missionPanel.transform, "LevelTitle", "PRADERA", 20, _titleFont, Cream, TextAnchor.MiddleLeft,
                new Vector2(24, -19), new Vector2(390, 28), new Vector2(0, 1));
            objectiveText = CreateText(missionPanel.transform, "MissionCaption", "MISIÓN", 12, _bodyFont, Amber, TextAnchor.MiddleLeft,
                new Vector2(24, -54), new Vector2(130, 18), new Vector2(0, 1));
            _missionValue = CreateText(missionPanel.transform, "MissionValue", "", 16, _bodyFont, Cream, TextAnchor.MiddleLeft,
                new Vector2(24, -74), new Vector2(405, 40), new Vector2(0, 1));

            GameObject sugarPanel = CreatePanel(root.transform, "SugarPanel", new Vector2(320, 54), missionPosition + new Vector2(0, -141), new Vector2(1, 1), new Color32(87, 66, 43, 237));
            _sugarValue = CreateText(sugarPanel.transform, "SugarStatus", "", 16, _bodyFont, Amber, TextAnchor.MiddleLeft,
                new Vector2(18, -4), new Vector2(284, 46), new Vector2(0, 1));

            StyleExistingNotice(checkpointText, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -34), new Vector2(520, 66), 17, Amber);
            StyleExistingNotice(interactionText, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 124), new Vector2(840, 62), 20, Cream);
            StyleExistingNotice(tutorialText, new Vector2(0, 0), new Vector2(0, 0), new Vector2(32, 38), new Vector2(560, 78), 16, Cream);
            // This notice is bottom-left anchored; a centered pivot pushed half of its width off-screen.
            if (tutorialText != null) tutorialText.rectTransform.pivot = Vector2.zero;
        }

        private void UpdateLiveHud(bool force)
        {
            string scene = SceneManager.GetActiveScene().name;
            if (_missionValue != null)
            {
                bool objectiveChangesWithCarry = scene == "Level_01" || scene == "Level_05";
                if (_hasConfiguredObjective && !objectiveChangesWithCarry && !string.IsNullOrWhiteSpace(objective))
                {
                    _missionValue.text = scene == "Level_02" && !objective.ToLowerInvariant().Contains("azúcar")
                        ? objective + " El azúcar no es obligatoria."
                        : objective;
                }
                else
                {
                    _missionValue.text = GetMission(scene);
                }
            }
            if (levelText != null) levelText.text = GardenRunProgression.DisplayName(scene).ToUpperInvariant();
            if (_sugarValue != null)
            {
                bool relevant = scene == "Level_01" || scene == "Level_05" || _carrier != null && _carrier.IsCarryingSugar || _queenInteraction != null;
                _sugarValue.transform.parent.gameObject.SetActive(relevant);
                _sugarValue.text = GetSugarState(scene);
            }
            if (interactionText != null && _interaction != null)
                interactionText.text = string.IsNullOrEmpty(_interaction.CurrentPrompt) ? string.Empty : "E   ·   " + _interaction.CurrentPrompt.Replace("E - ", "");
            if (_session != null) UpdateLives(_session.LivesRemaining, force);
        }

        private string GetMission(string scene)
        {
            switch (scene)
            {
                case "Level_01": return _carrier != null && _carrier.IsCarryingSugar ? "Lleva el cubo de azúcar al hormiguero." : "Encuentra el cubo de azúcar.";
                case "Level_02": return "Llega a la salida. El azúcar no es obligatoria.";
                case "Level_03": return "Cruza el arroyo y alcanza la otra orilla.";
                case "Level_04": return "Supera los canales hasta la salida.";
                case "Level_05": return _queenInteraction != null && _queenInteraction.HasDelivered ? "La colonia recibió su recompensa." : _carrier != null && _carrier.IsCarryingSugar ? "Lleva el azúcar con la reina." : "Recoge el cubo y llévalo con la reina.";
                default: return objective;
            }
        }

        private string GetSugarState(string scene)
        {
            if (_queenInteraction != null && _queenInteraction.HasDelivered) return "◈   AZÚCAR   ·   ENTREGADA";
            if (_carrier != null && _carrier.IsCarryingSugar) return "◈   AZÚCAR   ·   EN TRANSPORTE";
            SugarPickup pickup = FindAnyObjectByType<SugarPickup>();
            if (scene == "Level_05" || scene == "Level_01" || pickup != null) return "◇   AZÚCAR   ·   PENDIENTE";
            return "";
        }

        private void UpdateLives(int lives, bool force = false)
        {
            if (!force && lives == _lastLives) return;
            bool lostLife = _lastLives >= 0 && lives < _lastLives;
            _lastLives = lives;
            for (int i = 0; i < _lifeIcons.Count; i++)
            {
                _lifeIcons[i].SetActiveLife(i < lives);
                if (lostLife && i == lives) StartCoroutine(PulseLife(_lifeIcons[i].rectTransform));
            }
            if (livesText != null) livesText.text = lives + " / 3";
        }

        private IEnumerator PulseLife(RectTransform icon)
        {
            float elapsed = 0;
            while (elapsed < .28f && icon != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float pulse = 1f + Mathf.Sin(elapsed / .28f * Mathf.PI) * .35f;
                icon.localScale = Vector3.one * pulse;
                yield return null;
            }
            if (icon != null) icon.localScale = Vector3.one;
        }

        private IEnumerator ShowLevelTitle()
        {
            if (levelText == null) yield break;
            _titleGroup = levelText.gameObject.AddComponent<CanvasGroup>();
            _titleGroup.alpha = 1;
            yield return new WaitForSecondsRealtime(2.2f);
            float elapsed = 0;
            while (elapsed < .45f)
            {
                elapsed += Time.unscaledDeltaTime;
                _titleGroup.alpha = 1f - elapsed / .45f;
                yield return null;
            }
            _titleGroup.alpha = 1f;
        }

        private void PrepareResultPanels()
        {
            if (defeatPanel != null)
            {
                StyleResultPanel(defeatPanel, new Vector2(720, 390), "La colonia necesita un nuevo intento.");
                Text title = defeatPanel.transform.Find("Title")?.GetComponent<Text>();
                if (title != null) StyleResultText(title, "EXPEDICIÓN INTERRUMPIDA", 31, _titleFont, Cream);
                Text message = defeatPanel.transform.Find("Message")?.GetComponent<Text>();
                if (message != null) StyleResultText(message, "Has perdido las tres vidas. Puedes volver a intentarlo.", 18, _bodyFont, Cream);
                retryButton = retryButton != null ? retryButton : defeatPanel.transform.Find("RetryButton")?.GetComponent<Button>();
                if (retryButton != null)
                {
                    _retryButtonObject = retryButton.gameObject;
                    SetButtonLabel(retryButton, "REINTENTAR", true);
                    PlaceButton(retryButton, new Vector2(.30f, .19f), new Vector2(250, 62));
                }
                _menuDefeatButton = CreatePanelButton(defeatPanel.transform, "ReturnToMenu", "VOLVER AL MENÚ", new Vector2(.69f, .19f), false);
            }
            if (levelCompletePanel != null)
            {
                StyleResultPanel(levelCompletePanel, new Vector2(800, 440), "");
                Text title = levelCompletePanel.transform.Find("Title")?.GetComponent<Text>();
                if (title != null) StyleResultText(title, "OBJETIVO CUMPLIDO", 32, _titleFont, Amber);
                if (levelCompleteText != null) StyleResultText(levelCompleteText, "", 19, _bodyFont, Cream);
                continueButton = continueButton != null ? continueButton : levelCompletePanel.transform.Find("ContinueButton")?.GetComponent<Button>();
                if (continueButton != null)
                {
                    SetButtonLabel(continueButton, "CONTINUAR", true);
                    PlaceButton(continueButton, new Vector2(.30f, .16f), new Vector2(322, 64));
                }
                _menuResultButton = CreatePanelButton(levelCompletePanel.transform, "ReturnToMenu", "VOLVER AL MENÚ", new Vector2(.69f, .16f), false);
            }
        }

        private void UpdateResultMessage()
        {
            if (levelCompleteText == null || _session == null) return;
            string scene = SceneManager.GetActiveScene().name;
            bool final = _showingFinalVictory || scene == "Level_05" && _session.IsLevelCompleted;
            if (final)
            {
                levelCompleteText.text = "¡Azúcar entregada a la reina!\n\nVidas restantes: " + _session.LivesRemaining + "\nLa campaña ha concluido.";
                if (continueButton != null) continueButton.gameObject.SetActive(false);
                if (_menuResultButton != null) SetButtonLabel(_menuResultButton, "VOLVER AL MENÚ", true);
                return;
            }

            string next = GardenRunProgression.DisplayName(_session.NextLevelSceneName);
            levelCompleteText.text = "Vidas restantes: " + _session.LivesRemaining +
                                     "\nSiguiente entorno: " + next;
            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(true);
                SetButtonLabel(continueButton, "CONTINUAR: " + next.ToUpperInvariant(), true);
            }
        }

        private void StyleExistingNotice(Text text, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, int fontSize, Color color)
        {
            if (text == null) return;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            text.font = _bodyFont;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextMinSize = Mathf.Min(14, text.fontSize);
            text.raycastTarget = false;
        }

        private GameObject CreatePanel(Transform parent, string name, Vector2 size, Vector2 position, Vector2 pivot, Color color)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = pivot;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        private Text CreateText(Transform parent, string name, string value, int size, Font font, Color color, TextAnchor alignment,
            Vector2 anchoredPosition, Vector2 rectSize, Vector2 pivot)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = pivot;
            rect.pivot = pivot;
            rect.sizeDelta = rectSize;
            rect.anchoredPosition = anchoredPosition;
            Text text = go.GetComponent<Text>();
            text.text = value;
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextMinSize = Mathf.Min(14, text.fontSize);
            text.raycastTarget = false;
            Shadow shadow = go.GetComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .48f);
            shadow.effectDistance = new Vector2(1, -1);
            return text;
        }

        private void StyleResultPanel(GameObject panel, Vector2 size, string message)
        {
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            Image image = panel.GetComponent<Image>();
            if (image != null) image.color = new Color32(32, 50, 38, 246);
            Outline outline = panel.GetComponent<Outline>();
            if (outline == null) outline = panel.AddComponent<Outline>();
            outline.effectColor = new Color32(220, 164, 73, 230);
            outline.effectDistance = new Vector2(2, -2);
            if (!string.IsNullOrEmpty(message) && levelCompleteText != null) levelCompleteText.text = message;
        }

        private void StyleResultText(Text text, string value, int size, Font font, Color color)
        {
            text.text = value;
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 16;
            text.resizeTextMaxSize = size;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(.1f, .42f);
            rect.anchorMax = new Vector2(.9f, .70f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            if (text.name == "Title")
            {
                rect.anchorMin = new Vector2(.08f, .79f);
                rect.anchorMax = new Vector2(.92f, .94f);
            }
        }

        private Button CreatePanelButton(Transform parent, string name, string label, Vector2 position, bool primary)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Button button = go.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = primary ? Amber : MossLight;
            colors.highlightedColor = primary ? new Color32(244, 194, 98, 255) : new Color32(93, 119, 79, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color32(156, 112, 50, 255);
            colors.disabledColor = new Color32(75, 79, 64, 210);
            button.colors = colors;
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.AddListener(ReturnToMenu);
            Text text = CreateText(go.transform, "Label", label, 15, _bodyFont, Cream, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(230, 54), new Vector2(.5f, .5f));
            text.fontStyle = FontStyle.Bold;
            PlaceButton(button, position, new Vector2(250, 62));
            return button;
        }

        private void PlaceButton(Button button, Vector2 anchor, Vector2 size)
        {
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void SetButtonLabel(Button button, string label, bool primary)
        {
            Image background = button.targetGraphic as Image;
            if (background != null) background.color = Color.white;
            Text text = button.GetComponentInChildren<Text>();
            if (text != null)
            {
                text.text = label;
                text.font = _bodyFont;
                Stretch(text.rectTransform);
                text.rectTransform.offsetMin = new Vector2(12, 6);
                text.rectTransform.offsetMax = new Vector2(-12, -6);
                text.fontSize = 17;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 14;
                text.resizeTextMaxSize = 17;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Truncate;
                text.color = primary ? new Color32(42, 53, 38, 255) : Cream;
                text.fontStyle = FontStyle.Bold;
            }
            ColorBlock colors = button.colors;
            colors.normalColor = primary ? Amber : MossLight;
            colors.highlightedColor = primary ? new Color32(244, 194, 98, 255) : new Color32(93, 119, 79, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color32(156, 112, 50, 255);
            button.colors = colors;
            button.transition = Selectable.Transition.ColorTint;
        }

        private void AnimatePanel(Transform panel)
        {
            StartCoroutine(ScaleResult(panel));
        }

        private IEnumerator ScaleResult(Transform panel)
        {
            if (panel == null) yield break;
            CanvasGroup group = panel.GetComponent<CanvasGroup>();
            if (group == null) group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            panel.localScale = Vector3.one * .9f;
            float t = 0;
            while (t < .22f && panel != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / .22f);
                group.alpha = k;
                panel.localScale = Vector3.Lerp(Vector3.one * .9f, Vector3.one, k);
                yield return null;
            }
            if (panel != null) { group.alpha = 1; panel.localScale = Vector3.one; }
        }

        public void RetryLevel()
        {
            if (_session != null) _session.RetryLevel();
        }

        public void LoadNextLevel()
        {
            if (_session != null) _session.LoadNextLevel();
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded("MainMenu")) SceneManager.LoadScene("MainMenu");
        }

        public void SetObjective(string value)
        {
            objective = value;
            _hasConfiguredObjective = true;
        }

        public void SetLevelName(string value)
        {
            displayLevelName = value;
            if (levelText != null) levelText.text = value;
        }

        public void SetTutorialMessage(string value)
        {
            if (tutorialText != null) tutorialText.text = value;
        }

        public void ShowFinalVictory(string message)
        {
            _showingFinalVictory = true;
            _finalVictoryMessage = "¡Azúcar entregada a la reina!";
            if (levelCompletePanel != null)
            {
                RectTransform resultRect = levelCompletePanel.GetComponent<RectTransform>();
                resultRect.anchorMin = resultRect.anchorMax = resultRect.pivot = new Vector2(.085f, .50f);
                resultRect.sizeDelta = new Vector2(500f, 390f);
                resultRect.anchoredPosition = Vector2.zero;
                if (_menuResultButton != null)
                    PlaceButton(_menuResultButton, new Vector2(.50f, .16f), new Vector2(250f, 62f));
            }
            Text title = levelCompletePanel != null ? levelCompletePanel.transform.Find("Title")?.GetComponent<Text>() : null;
            if (title != null) title.text = "LA REINA RECIBE LA COSECHA";
            if (levelCompletePanel != null) levelCompletePanel.SetActive(true);
            if (levelCompleteText != null)
            {
                levelCompleteText.text = _finalVictoryMessage;
                levelCompleteText.color = Amber;
                levelCompleteText.fontSize = 24;
            }
            if (continueButton != null) continueButton.gameObject.SetActive(false);
            if (_menuResultButton != null) SetButtonLabel(_menuResultButton, "VOLVER AL MENÚ", true);
            if (levelCompletePanel != null) AnimatePanel(levelCompletePanel.transform);
        }
    }
}
