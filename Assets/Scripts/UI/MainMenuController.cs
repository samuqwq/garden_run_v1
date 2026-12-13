using System.Collections;
using GardenRun.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GardenRun.UI
{
    /// <summary>Builds and controls the main, level route, and settings screens.</summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private static readonly Color Moss = new Color32(35, 55, 38, 246);
        private static readonly Color MossLight = new Color32(63, 86, 58, 248);
        private static readonly Color Soil = new Color32(76, 57, 42, 246);
        private static readonly Color Cream = new Color32(245, 235, 211, 255);
        private static readonly Color Amber = new Color32(220, 160, 68, 255);
        private static readonly Color Muted = new Color32(178, 181, 157, 255);

        private Canvas _canvas;
        private GameObject _mainScreen;
        private GameObject _levelsScreen;
        private GameObject _settingsScreen;
        private Button _playButton;
        private Button _thirdPersonButton;
        private Button _firstPersonButton;
        private Text _volumeValue;
        private Text _footerText;
        private Slider _volumeSlider;
        private Font _bodyFont;
        private Font _titleFont;

        private void Awake() => GardenRunSettings.Apply();

        private void Start()
        {
            BuildInterface();
            ShowScreen(_mainScreen, false);
        }

        private void BuildInterface()
        {
            _bodyFont = Font.CreateDynamicFontFromOSFont("Arial", 20);
            _titleFont = Font.CreateDynamicFontFromOSFont("Georgia", 42);
            GameObject canvasObject = new GameObject("GardenRunMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            _mainScreen = CreateScreen("MainScreen");
            _levelsScreen = CreateScreen("LevelRouteScreen");
            _settingsScreen = CreateScreen("SettingsScreen");
            BuildMainScreen(_mainScreen.transform);
            BuildLevelsScreen(_levelsScreen.transform);
            BuildSettingsScreen(_settingsScreen.transform);
            EnsureEventSystem();
        }

        private GameObject CreateScreen(string name)
        {
            GameObject screen = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            screen.transform.SetParent(_canvas.transform, false);
            RectTransform rect = screen.GetComponent<RectTransform>();
            Stretch(rect);
            return screen;
        }

        private void BuildMainScreen(Transform root)
        {
            CreateGradientWash(root, "TitleWash");
            CreateText(root, "Ant Trail", "GARDEN RUN 3D", 60, _titleFont, Cream, TextAnchor.MiddleLeft,
                new Vector2(.08f, .67f), new Vector2(.52f, .8f), new Vector2(0, 0));
            CreateText(root, "Subtitle", "Una aventura a escala de hormiga", 25, _bodyFont, new Color32(213, 205, 174, 255), TextAnchor.MiddleLeft,
                new Vector2(.085f, .61f), new Vector2(.52f, .68f), new Vector2(0, 0));
            _playButton = CreateButton(root, "PlayButton", "JUGAR   ›", new Vector2(.28f, .47f), new Vector2(.26f, .065f), true, () => ShowScreen(_levelsScreen, true));
            CreateButton(root, "SettingsButton", "AJUSTES", new Vector2(.28f, .38f), new Vector2(.26f, .06f), false, () => ShowScreen(_settingsScreen, true));
            CreateButton(root, "ExitButton", "SALIR DEL JUEGO", new Vector2(.28f, .30f), new Vector2(.26f, .06f), false, ExitGame);
            _footerText = CreateText(root, "Footer", "Explora · cruza · vuelve con la recompensa", 15, _bodyFont, Muted, TextAnchor.MiddleLeft,
                new Vector2(.085f, .09f), new Vector2(.52f, .15f), new Vector2(0, 0));
        }

        private static void CreateGradientWash(Transform root, string name)
        {
            const int width = 256;
            var texture = new Texture2D(width, 2, TextureFormat.RGBA32, false, true)
            {
                name = name + "_Gradient",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color[width * 2];
            Color shade = new Color32(20, 34, 27, 255);
            for (int x = 0; x < width; x++)
            {
                float t = Mathf.Clamp01(x / (float)(width - 1) / .72f);
                float fade = t * t * (3f - 2f * t);
                float alpha = .68f * (1f - fade);
                Color pixel = new Color(shade.r, shade.g, shade.b, alpha);
                pixels[x] = pixels[x + width] = pixel;
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);

            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(root, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            Stretch(rect);
            Image image = panel.GetComponent<Image>();
            image.sprite = Sprite.Create(texture, new Rect(0, 0, width, 2), new Vector2(.5f, .5f), 100f);
            image.color = Color.white;
            image.raycastTarget = false;
        }

        private void BuildLevelsScreen(Transform root)
        {
            CreatePanel(root, "RouteWash", new Vector2(1f, .34f), new Vector2(.5f, .82f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Color32(20, 34, 27, 183));
            CreateText(root, "RouteTitle", "ELIGE TU RUTA", 42, _titleFont, Cream, TextAnchor.MiddleCenter,
                new Vector2(.1f, .79f), new Vector2(.9f, .9f), new Vector2(0, 0));
            CreateText(root, "RouteHint", "Los entornos se abren al completar el anterior. Puedes volver a jugar cualquier nivel disponible.", 18, _bodyFont, Muted, TextAnchor.MiddleCenter,
                new Vector2(.12f, .735f), new Vector2(.88f, .79f), new Vector2(0, 0));

            const float cardWidth = .172f;
            const float gap = .018f;
            float total = cardWidth * 5 + gap * 4;
            float start = .5f - total * .5f + cardWidth * .5f;
            for (int i = 0; i < GardenRunProgression.LevelCount; i++)
            {
                int index = i;
                float x = start + i * (cardWidth + gap);
                bool unlocked = GardenRunProgression.IsUnlocked(i);
                bool completed = GardenRunProgression.IsCompleted(GardenRunProgression.SceneAt(i));
                BuildLevelCard(root, index, x, cardWidth, unlocked, completed);
            }

            CreateButton(root, "RouteBack", "VOLVER", new Vector2(.5f, .115f), new Vector2(.18f, .06f), false, () => ShowScreen(_mainScreen, true));
        }

        private void BuildLevelCard(Transform root, int index, float x, float width, bool unlocked, bool completed)
        {
            float height = .4f;
            GameObject card = CreatePanel(root, "LevelCard_" + (index + 1), new Vector2(width, height), new Vector2(x, .48f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                unlocked ? new Color32(40, 57, 42, 239) : new Color32(46, 47, 40, 220));
            Outline outline = card.AddComponent<Outline>();
            outline.effectColor = completed ? Amber : new Color32(156, 144, 105, 190);
            outline.effectDistance = new Vector2(2, -2);
            Button button = card.AddComponent<Button>();
            SetButtonColors(button, unlocked && index == 0);
            button.interactable = unlocked;
            button.onClick.AddListener(() => LoadLevel(index));

            GameObject imageObject = new GameObject("SceneThumbnail", typeof(RectTransform), typeof(RawImage));
            imageObject.transform.SetParent(card.transform, false);
            RectTransform imageRect = imageObject.GetComponent<RectTransform>();
            imageRect.anchorMin = new Vector2(.05f, .42f);
            imageRect.anchorMax = new Vector2(.95f, .95f);
            imageRect.offsetMin = imageRect.offsetMax = Vector2.zero;
            Texture2D thumbnail = Resources.Load<Texture2D>("UI/Thumbnails/Level_0" + (index + 1));
            RawImage raw = imageObject.GetComponent<RawImage>();
            raw.texture = thumbnail;
            raw.color = unlocked ? Color.white : new Color(.43f, .45f, .39f, 1f);

            CreateText(card.transform, "LevelNumber", "0" + (index + 1), 19, _bodyFont, Amber, TextAnchor.MiddleLeft,
                new Vector2(.08f, .32f), new Vector2(.35f, .41f), new Vector2(0, 0));
            CreateText(card.transform, "LevelName", GardenRunProgression.DisplayName(GardenRunProgression.SceneAt(index)), 18, _bodyFont,
                unlocked ? Cream : Muted, TextAnchor.MiddleLeft, new Vector2(.08f, .19f), new Vector2(.92f, .32f), new Vector2(0, 0));
            string state = completed ? "✓ COMPLETADO" : unlocked ? "● DISPONIBLE" : "◆ BLOQUEADO";
            CreateText(card.transform, "LevelState", state, 13, _bodyFont, completed ? Amber : unlocked ? Cream : Muted,
                TextAnchor.MiddleLeft, new Vector2(.08f, .07f), new Vector2(.92f, .18f), new Vector2(0, 0));
        }

        private void BuildSettingsScreen(Transform root)
        {
            CreatePanel(root, "SettingsCard", new Vector2(.52f, .62f), new Vector2(.5f, .53f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Color32(38, 54, 40, 246));
            CreateText(root, "SettingsTitle", "AJUSTES", 44, _titleFont, Cream, TextAnchor.MiddleCenter,
                new Vector2(.24f, .73f), new Vector2(.76f, .84f), new Vector2(0, 0));
            CreateText(root, "PerspectiveLabel", "Perspectiva", 22, _bodyFont, Cream, TextAnchor.MiddleLeft,
                new Vector2(.29f, .62f), new Vector2(.71f, .67f), new Vector2(0, 0));
            _thirdPersonButton = CreateButton(root, "ThirdPerson", "TERCERA PERSONA", new Vector2(.39f, .55f), new Vector2(.24f, .065f), !GardenRunSettings.FirstPerson,
                () => SetPerspective(false));
            _firstPersonButton = CreateButton(root, "FirstPerson", "PRIMERA PERSONA", new Vector2(.65f, .55f), new Vector2(.24f, .065f), GardenRunSettings.FirstPerson,
                () => SetPerspective(true));
            CreateText(root, "VolumeLabel", "Volumen general", 22, _bodyFont, Cream, TextAnchor.MiddleLeft,
                new Vector2(.29f, .43f), new Vector2(.58f, .48f), new Vector2(0, 0));
            _volumeValue = CreateText(root, "VolumeValue", "80%", 20, _bodyFont, Amber, TextAnchor.MiddleRight,
                new Vector2(.64f, .43f), new Vector2(.71f, .48f), new Vector2(0, 0));
            BuildVolumeSlider(root);
            CreateButton(root, "SettingsBack", "VOLVER", new Vector2(.5f, .25f), new Vector2(.20f, .065f), false,
                () => ShowScreen(_mainScreen, true));
            CreateText(root, "SettingsHint", "Los ajustes se conservan al cerrar el juego.", 15, _bodyFont, Muted, TextAnchor.MiddleCenter,
                new Vector2(.27f, .15f), new Vector2(.73f, .20f), new Vector2(0, 0));
        }

        private void BuildVolumeSlider(Transform root)
        {
            GameObject track = new GameObject("MasterVolumeSlider", typeof(RectTransform), typeof(Slider));
            track.transform.SetParent(root, false);
            RectTransform rt = track.GetComponent<RectTransform>();
            Place(rt, new Vector2(.5f, .36f), new Vector2(.42f, .035f));
            Image background = track.AddComponent<Image>();
            background.color = new Color32(20, 31, 24, 255);
            GameObject fillArea = ChildRect(track.transform, "Fill Area", new Vector2(0, 0), new Vector2(1, 1), new Vector2(8, 4), new Vector2(-8, -4));
            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            fill.GetComponent<Image>().color = Amber;
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0, 0);
            fillRect.anchorMax = new Vector2(0, 1);
            fillRect.pivot = new Vector2(0, .5f);
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            GameObject handleArea = ChildRect(track.transform, "Handle Slide Area", new Vector2(0, 0), new Vector2(1, 1), new Vector2(8, 0), new Vector2(-8, 0));
            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            handle.GetComponent<Image>().color = Cream;
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.anchorMin = handleRect.anchorMax = new Vector2(0, .5f);
            handleRect.pivot = new Vector2(.5f, .5f);
            handleRect.sizeDelta = new Vector2(24, 28);
            _volumeSlider = track.GetComponent<Slider>();
            _volumeSlider.direction = Slider.Direction.LeftToRight;
            _volumeSlider.fillRect = fillRect;
            _volumeSlider.handleRect = handleRect;
            _volumeSlider.targetGraphic = handle.GetComponent<Image>();
            _volumeSlider.minValue = 0;
            _volumeSlider.maxValue = 1;
            _volumeSlider.value = GardenRunSettings.MasterVolume;
            _volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            OnVolumeChanged(_volumeSlider.value);
        }

        private void OnVolumeChanged(float value)
        {
            GardenRunSettings.SetMasterVolume(value);
            if (_volumeValue != null) _volumeValue.text = Mathf.RoundToInt(value * 100f) + "%";
        }

        private void SetPerspective(bool firstPerson)
        {
            GardenRunSettings.SetFirstPerson(firstPerson);
            if (_thirdPersonButton != null) SetButtonColors(_thirdPersonButton, !firstPerson);
            if (_firstPersonButton != null) SetButtonColors(_firstPersonButton, firstPerson);
        }

        private void LoadLevel(int index)
        {
            if (!GardenRunProgression.IsUnlocked(index)) return;
            string scene = GardenRunProgression.SceneAt(index);
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("Level is not in Build Settings: " + scene, this);
                return;
            }
            SceneManager.LoadScene(scene);
        }

        private void ExitGame()
        {
            if (Application.isEditor)
            {
                if (_footerText != null) _footerText.text = "La salida se activa en la versión ejecutable.";
                return;
            }
            Application.Quit();
        }

        private void ShowScreen(GameObject screen, bool animate)
        {
            _mainScreen.SetActive(screen == _mainScreen);
            _levelsScreen.SetActive(screen == _levelsScreen);
            _settingsScreen.SetActive(screen == _settingsScreen);
            if (animate) StartCoroutine(FadeIn(screen.GetComponent<CanvasGroup>()));
            SelectFirst(screen);
        }

        private IEnumerator FadeIn(CanvasGroup group)
        {
            group.alpha = 0;
            RectTransform rect = group.GetComponent<RectTransform>();
            rect.localScale = Vector3.one * .985f;
            float elapsed = 0;
            while (elapsed < .18f)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(elapsed / .18f);
                rect.localScale = Vector3.Lerp(Vector3.one * .985f, Vector3.one, group.alpha);
                yield return null;
            }
            group.alpha = 1;
            rect.localScale = Vector3.one;
        }

        private void SelectFirst(GameObject screen)
        {
            if (EventSystem.current == null) return;
            Button first = screen == _mainScreen ? _playButton : screen == _settingsScreen ? _thirdPersonButton : null;
            if (screen == _levelsScreen)
            {
                Transform firstCard = screen.transform.Find("LevelCard_1");
                if (firstCard != null) first = firstCard.GetComponent<Button>();
            }
            if (first != null && first.interactable) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            var module = eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size, bool primary, UnityEngine.Events.UnityAction action)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), position, size);
            Image image = go.GetComponent<Image>();
            image.color = primary ? Amber : MossLight;
            Button button = go.GetComponent<Button>();
            SetButtonColors(button, primary);
            button.onClick.AddListener(action);
            Text text = CreateText(go.transform, "Label", label, 18, _bodyFont, primary ? Moss : Cream, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero);
            text.fontStyle = FontStyle.Bold;
            return button;
        }

        private static void SetButtonColors(Button button, bool primary)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = primary ? Amber : MossLight;
            colors.highlightedColor = primary ? new Color32(245, 193, 98, 255) : new Color32(91, 116, 78, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color32(154, 110, 49, 255);
            colors.disabledColor = new Color32(80, 79, 64, 210);
            colors.colorMultiplier = 1;
            colors.fadeDuration = .12f;
            button.colors = colors;
            button.transition = Selectable.Transition.ColorTint;
        }

        private Text CreateText(Transform parent, string name, string value, int size, Font font, Color color, TextAnchor alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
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
            return text;
        }

        private GameObject CreatePanel(Transform parent, string name, Vector2 size, Vector2 position, Vector2 pivot, Vector2 anchor, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = new Vector2(size.x * 1920, size.y * 1080);
            rt.anchoredPosition = new Vector2((position.x - anchor.x) * 1920, (position.y - anchor.y) * 1080);
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static GameObject ChildRect(Transform parent, string name, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            RectTransform rect = child.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return child;
        }

        private static void Place(RectTransform rect, Vector2 normalizedPosition, Vector2 normalizedSize)
        {
            rect.anchorMin = rect.anchorMax = normalizedPosition;
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(normalizedSize.x * 1920, normalizedSize.y * 1080);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
