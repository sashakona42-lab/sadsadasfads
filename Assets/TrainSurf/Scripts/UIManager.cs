using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    private static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
    private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private static readonly Color PanelColor = new Color(0.035f, 0.045f, 0.065f, 0.8f);
    private static readonly Color OverlayColor = new Color(0.015f, 0.02f, 0.03f, 0.86f);
    private static readonly Color AccentColor = new Color(1f, 0.62f, 0.16f, 1f);
    private static readonly Color DarkButtonColor = new Color(0.11f, 0.15f, 0.21f, 1f);
    private static readonly Color DangerButtonColor = new Color(0.62f, 0.13f, 0.11f, 1f);
    private static readonly Color BodyTextColor = new Color(0.94f, 0.96f, 0.98f, 1f);
    private static readonly Color MutedTextColor = new Color(0.64f, 0.72f, 0.8f, 1f);

    private GameManager gameManager;
    private FirstPersonTrainController player;
    private GripSystem grip;
    private WorldScroller world;

    private Font font;
    private Transform canvasRoot;
    private GameObject hudRoot;
    private GameObject pausePanel;
    private GameObject settingsPanel;
    private GameObject gameOverPanel;
    private GameObject dangerPanel;

    private Image gripFill;
    private Image dangerBg;
    private Text distanceText;
    private Text speedText;
    private Text dangerText;
    private Text hintText;
    private Text sensitivityValue;
    private Text volumeValue;
    private Text gameOverReason;
    private Text gameOverStats;
    private Slider sensitivitySlider;
    private Slider volumeSlider;

    private bool settingsOpen;
    private float hintTimer;

    public bool IsSettingsOpen { get { return settingsOpen; } }

    public void Bind(GameManager manager)
    {
        gameManager = manager;
        if (gameManager == null)
        {
            return;
        }

        player = gameManager.player;
        grip = gameManager.grip;
        world = gameManager.world;
    }

    private void Awake()
    {
        TrainSurfSettings.EnsureLoaded();
        font = LoadFont();

        if (gameManager == null)
        {
            gameManager = FindObjectOfType<GameManager>();
        }

        BuildUi();

        if (gameManager != null)
        {
            Bind(gameManager);
            gameManager.ui = this;
        }

        ShowPause(false);
        ShowGameOver(false, string.Empty);
    }

    private Font LoadFont()
    {
        int majorVersion = 2022;
        int.TryParse(Application.unityVersion.Split('.')[0], out majorVersion);
        string fontName = majorVersion >= 6000 ? "LegacyRuntime.ttf" : "Arial.ttf";
        Font loaded = Resources.GetBuiltinResource<Font>(fontName);

        if (loaded == null)
        {
            loaded = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        return loaded;
    }

    private void Update()
    {
        if (gameManager == null)
        {
            gameManager = GameManager.Instance;

            if (gameManager != null)
            {
                Bind(gameManager);
            }
        }

        if (gameManager == null)
        {
            return;
        }

        if (player == null)
        {
            player = gameManager.player;
        }

        if (grip == null)
        {
            grip = gameManager.grip;
        }

        if (world == null)
        {
            world = gameManager.world;
        }

        UpdateHintFade();

        if (gameManager.State == GameState.Running)
        {
            UpdateHud();
        }
    }

    private void UpdateHintFade()
    {
        if (hintText == null)
        {
            return;
        }

        hintTimer += Time.unscaledDeltaTime;
        float alpha = 1f - Mathf.Clamp01((hintTimer - 16f) / 3f);
        hintText.color = new Color(0.86f, 0.9f, 0.95f, 0.82f * alpha);

        if (alpha <= 0f && hintText.gameObject.activeSelf)
        {
            hintText.gameObject.SetActive(false);
        }
    }

    private void UpdateHud()
    {
        if (world != null)
        {
            distanceText.text = (world.DistanceMeters / 1000f).ToString("0.00") + " км";
            speedText.text = Mathf.RoundToInt(world.SpeedKmh) + " км/ч";
        }

        if (grip != null)
        {
            float stamina = Mathf.Clamp01(grip.Stamina);
            gripFill.fillAmount = stamina;
            float comfort = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.55f, stamina));
            gripFill.color = Color.Lerp(new Color(0.92f, 0.2f, 0.16f, 1f), new Color(0.25f, 0.86f, 0.5f, 1f), comfort);
        }

        string label = null;
        float distance = 0f;
        float severity = 0f;

        if (gameManager.PatrolAlert > 0.04f)
        {
            label = "ПАТРУЛЬ ЗАМЕЧАЕТ ВАС";
            distance = 0f;
            severity = Mathf.Max(gameManager.PatrolAlert, 0.55f);
        }
        else if (world != null && player != null)
        {
            string hazardLabel;
            float hazardDistance;
            float hazardSeverity;
            if (world.TryGetNearestThreat(player.transform.position, out hazardLabel, out hazardDistance, out hazardSeverity))
            {
                label = hazardLabel;
                distance = hazardDistance;
                severity = Mathf.Max(0.25f, hazardSeverity);
            }
        }

        if (label != null)
        {
            if (!dangerPanel.activeSelf)
            {
                dangerPanel.SetActive(true);
            }

            dangerText.text = distance > 1f ? label + "  •  " + Mathf.RoundToInt(distance) + " м" : label;
            Color color = Color.Lerp(new Color(1f, 0.78f, 0.15f, 0.82f), new Color(0.86f, 0.12f, 0.1f, 0.95f), severity);
            dangerBg.color = color;
            float pulse = 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * Mathf.Lerp(5f, 13f, severity));
            dangerText.color = new Color(1f, 1f, 1f, pulse);
        }
        else if (dangerPanel.activeSelf)
        {
            dangerPanel.SetActive(false);
        }
    }

    public void ShowPause(bool visible)
    {
        if (pausePanel == null)
        {
            return;
        }

        pausePanel.SetActive(visible);

        if (!visible)
        {
            CloseSettings();
        }
    }

    public void OpenSettings()
    {
        if (settingsOpen || settingsPanel == null)
        {
            return;
        }

        settingsOpen = true;
        sensitivitySlider.SetValueWithoutNotify(TrainSurfSettings.MouseSensitivity);
        volumeSlider.SetValueWithoutNotify(TrainSurfSettings.MasterVolume);
        UpdateSettingLabels();
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (!settingsOpen)
        {
            return;
        }

        TrainSurfSettings.Save();
        settingsOpen = false;

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
    }

    public void ShowGameOver(bool visible, string reason)
    {
        if (gameOverPanel == null)
        {
            return;
        }

        gameOverPanel.SetActive(visible);

        if (hudRoot != null)
        {
            hudRoot.SetActive(!visible);
        }

        if (visible)
        {
            if (gameOverReason != null)
            {
                gameOverReason.text = reason;
            }

            if (gameOverStats != null && world != null)
            {
                gameOverStats.text = "Дистанция: " + (world.DistanceMeters / 1000f).ToString("0.00") + " км     Скорость: " + Mathf.RoundToInt(world.SpeedKmh) + " км/ч";
            }

            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }

            if (settingsPanel != null)
            {
                settingsPanel.SetActive(false);
            }

            settingsOpen = false;
        }
    }

    private void UpdateSettingLabels()
    {
        if (sensitivityValue != null)
        {
            sensitivityValue.text = TrainSurfSettings.MouseSensitivity.ToString("0.0") + "×";
        }

        if (volumeValue != null)
        {
            volumeValue.text = Mathf.RoundToInt(TrainSurfSettings.MasterVolume * 100f) + "%";
        }
    }

    private void BuildUi()
    {
        if (EventSystem.current == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<StandaloneInputModule>();
        }

        GameObject canvasObject = new GameObject("TrainSurf UI");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();
        canvasRoot = canvasObject.transform;

        BuildHud();
        BuildPausePanel();
        BuildSettingsPanel();
        BuildGameOverPanel();
    }

    private void BuildHud()
    {
        RectTransform hud = Stretch("HUD", canvasRoot);
        hudRoot = hud.gameObject;

        RectTransform distPanel = Place("DistancePanel", hud, TopLeft, TopLeft, new Vector2(36f, -32f), new Vector2(372f, 136f));
        AddImage(distPanel, PanelColor, false);
        AddImage(Place("Accent", distPanel, TopLeft, TopLeft, Vector2.zero, new Vector2(6f, 136f)), AccentColor, false);

        AddText(Place("Caption", distPanel, TopLeft, TopLeft, new Vector2(22f, -12f), new Vector2(330f, 22f)), "ДИСТАНЦИЯ", 15, TextAnchor.UpperLeft, MutedTextColor, FontStyle.Bold);
        distanceText = AddText(Place("Distance", distPanel, TopLeft, TopLeft, new Vector2(22f, -32f), new Vector2(335f, 48f)), "0.00 км", 36, TextAnchor.UpperLeft, Color.white, FontStyle.Bold);
        speedText = AddText(Place("Speed", distPanel, TopLeft, TopLeft, new Vector2(22f, -84f), new Vector2(335f, 34f)), "0 км/ч", 25, TextAnchor.UpperLeft, new Color(1f, 0.72f, 0.28f), FontStyle.Bold);

        AddText(Place("GripLabel", hud, BottomCenter, BottomCenter, new Vector2(0f, 92f), new Vector2(420f, 24f)), "ХВАТ", 18, TextAnchor.MiddleLeft, BodyTextColor, FontStyle.Bold);
        AddText(Place("GripHint", hud, BottomCenter, BottomCenter, new Vector2(0f, 92f), new Vector2(420f, 24f)), "ЛКМ / E / SHIFT", 15, TextAnchor.MiddleRight, MutedTextColor, FontStyle.Bold);

        RectTransform gripBgRect = Place("GripBar", hud, BottomCenter, BottomCenter, new Vector2(0f, 56f), new Vector2(420f, 24f));
        AddImage(gripBgRect, new Color(0.03f, 0.04f, 0.06f, 0.86f), false);
        RectTransform gripFillRect = Stretch("Fill", gripBgRect);
        gripFillRect.offsetMin = new Vector2(3f, 3f);
        gripFillRect.offsetMax = new Vector2(-3f, -3f);
        gripFill = AddImage(gripFillRect, new Color(0.25f, 0.86f, 0.5f, 1f), false);
        gripFill.type = Image.Type.Filled;
        gripFill.fillMethod = Image.FillMethod.Horizontal;
        gripFill.fillOrigin = 0;
        gripFill.fillAmount = 1f;

        AddImage(Place("Crosshair", hud, Center, Center, Vector2.zero, new Vector2(7f, 7f)), new Color(1f, 1f, 1f, 0.72f), false);

        RectTransform danger = Place("DangerBanner", hud, TopCenter, TopCenter, new Vector2(0f, -34f), new Vector2(760f, 64f));
        dangerBg = AddImage(danger, new Color(1f, 0.78f, 0.15f, 0.85f), false);
        dangerText = AddText(Stretch("Text", danger), string.Empty, 27, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        dangerPanel = danger.gameObject;
        dangerPanel.SetActive(false);

        hintText = AddText(
            Place("Hint", hud, BottomLeft, BottomLeft, new Vector2(36f, 28f), new Vector2(1300f, 30f)),
            "WASD — бег   SPACE — прыжок   CTRL / C — присесть   ЛКМ / E / SHIFT — хват   ESC — пауза",
            17,
            TextAnchor.MiddleLeft,
            new Color(0.86f, 0.9f, 0.95f, 0.82f),
            FontStyle.Normal);
    }

    private void BuildPausePanel()
    {
        RectTransform panel = Stretch("PausePanel", canvasRoot);
        AddImage(panel, OverlayColor, true);
        pausePanel = panel.gameObject;

        AddText(Place("Title", panel, Center, Center, new Vector2(0f, 226f), new Vector2(1000f, 96f)), "ПАУЗА", 78, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        AddText(Place("Subtitle", panel, Center, Center, new Vector2(0f, 146f), new Vector2(1000f, 36f)), "Состав остановлен. Можно выдохнуть.", 24, TextAnchor.MiddleCenter, MutedTextColor, FontStyle.Normal);

        CreateButton("ПРОДОЛЖИТЬ", panel, new Vector2(0f, 50f), new Vector2(460f, 64f), AccentColor, new Color(0.06f, 0.07f, 0.09f, 1f), 24, ResumeFromUi);
        CreateButton("НАСТРОЙКИ", panel, new Vector2(0f, -30f), new Vector2(460f, 64f), DarkButtonColor, BodyTextColor, 24, OpenSettings);
        CreateButton("НАЧАТЬ ЗАНОВО", panel, new Vector2(0f, -110f), new Vector2(460f, 64f), DarkButtonColor, BodyTextColor, 24, RestartFromUi);
        CreateButton("ВЫХОД", panel, new Vector2(0f, -190f), new Vector2(460f, 64f), DarkButtonColor, BodyTextColor, 24, QuitFromUi);

        AddText(Place("Footer", panel, BottomCenter, BottomCenter, new Vector2(0f, 52f), new Vector2(900f, 28f)), "ESC — продолжить   •   R — рестарт", 18, TextAnchor.MiddleCenter, MutedTextColor, FontStyle.Normal);
    }

    private void BuildSettingsPanel()
    {
        RectTransform panel = Stretch("SettingsPanel", canvasRoot);
        AddImage(panel, new Color(0.015f, 0.025f, 0.04f, 0.97f), true);
        settingsPanel = panel.gameObject;

        AddText(Place("Title", panel, Center, Center, new Vector2(0f, 270f), new Vector2(1000f, 84f)), "НАСТРОЙКИ", 64, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);

        AddText(Place("SensitivityLabel", panel, Center, Center, new Vector2(-40f, 146f), new Vector2(560f, 34f)), "Чувствительность мыши", 24, TextAnchor.MiddleLeft, BodyTextColor, FontStyle.Normal);
        sensitivitySlider = CreateSlider(panel, new Vector2(-40f, 96f), TrainSurfSettings.MinSensitivity, TrainSurfSettings.MaxSensitivity, TrainSurfSettings.DefaultSensitivity, AccentColor);
        sensitivityValue = AddText(Place("SensitivityValue", panel, Center, Center, new Vector2(338f, 96f), new Vector2(110f, 36f)), string.Empty, 24, TextAnchor.MiddleLeft, AccentColor, FontStyle.Bold);
        sensitivitySlider.onValueChanged.AddListener(delegate(float value)
        {
            TrainSurfSettings.MouseSensitivity = value;
            UpdateSettingLabels();
        });

        AddText(Place("VolumeLabel", panel, Center, Center, new Vector2(-40f, -22f), new Vector2(560f, 34f)), "Громкость", 24, TextAnchor.MiddleLeft, BodyTextColor, FontStyle.Normal);
        volumeSlider = CreateSlider(panel, new Vector2(-40f, -72f), 0f, 1f, TrainSurfSettings.DefaultVolume, new Color(0.25f, 0.72f, 0.95f, 1f));
        volumeValue = AddText(Place("VolumeValue", panel, Center, Center, new Vector2(338f, -72f), new Vector2(110f, 36f)), string.Empty, 24, TextAnchor.MiddleLeft, AccentColor, FontStyle.Bold);
        volumeSlider.onValueChanged.AddListener(delegate(float value)
        {
            TrainSurfSettings.MasterVolume = value;
            UpdateSettingLabels();
        });

        CreateButton("НАЗАД", panel, new Vector2(0f, -226f), new Vector2(360f, 60f), DarkButtonColor, BodyTextColor, 24, CloseSettings);
        AddText(Place("Footer", panel, BottomCenter, BottomCenter, new Vector2(0f, 56f), new Vector2(1000f, 28f)), "Изменения применяются сразу и сохраняются автоматически.", 18, TextAnchor.MiddleCenter, MutedTextColor, FontStyle.Normal);

        UpdateSettingLabels();
        settingsPanel.SetActive(false);
    }

    private void BuildGameOverPanel()
    {
        RectTransform panel = Stretch("GameOverPanel", canvasRoot);
        AddImage(panel, new Color(0.07f, 0.012f, 0.016f, 0.9f), true);
        gameOverPanel = panel.gameObject;

        AddText(Place("Title", panel, Center, Center, new Vector2(0f, 230f), new Vector2(1200f, 110f)), "GAME OVER", 86, TextAnchor.MiddleCenter, new Color(1f, 0.3f, 0.24f, 1f), FontStyle.Bold);
        gameOverReason = AddText(Place("Reason", panel, Center, Center, new Vector2(0f, 112f), new Vector2(1300f, 84f)), string.Empty, 31, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold, true);
        gameOverStats = AddText(Place("Stats", panel, Center, Center, new Vector2(0f, 36f), new Vector2(1100f, 40f)), string.Empty, 25, TextAnchor.MiddleCenter, MutedTextColor, FontStyle.Normal);

        CreateButton("ЗАНОВО  (R)", panel, new Vector2(0f, -68f), new Vector2(470f, 64f), AccentColor, new Color(0.06f, 0.07f, 0.09f, 1f), 25, RestartFromUi);
        CreateButton("ВЫХОД", panel, new Vector2(0f, -148f), new Vector2(470f, 64f), DangerButtonColor, BodyTextColor, 25, QuitFromUi);

        gameOverPanel.SetActive(false);
    }

    private void ResumeFromUi()
    {
        if (gameManager != null)
        {
            gameManager.Resume();
        }
    }

    private void RestartFromUi()
    {
        if (gameManager != null)
        {
            gameManager.RestartGame();
        }
    }

    private void QuitFromUi()
    {
        if (gameManager != null)
        {
            gameManager.QuitGame();
        }
    }

    private RectTransform MakeRect(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private RectTransform Stretch(string objectName, Transform parent)
    {
        RectTransform rect = MakeRect(objectName, parent);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    private RectTransform Place(string objectName, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        RectTransform rect = MakeRect(objectName, parent);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private Image AddImage(RectTransform rect, Color color, bool raycastTarget)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return image;
    }

    private Text AddText(RectTransform rect, string content, int fontSize, TextAnchor alignment, Color color, FontStyle style, bool wrap = false)
    {
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.fontStyle = style;
        text.raycastTarget = false;
        text.supportRichText = true;
        text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.lineSpacing = 1.05f;
        return text;
    }

    private Button CreateButton(string label, Transform parent, Vector2 position, Vector2 size, Color backgroundColor, Color textColor, int fontSize, UnityAction onClick)
    {
        RectTransform rect = Place("Button_" + label, parent, Center, Center, position, size);
        Image image = AddImage(rect, backgroundColor, true);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.16f, 1.16f, 1.16f, 1f);
        colors.pressedColor = new Color(0.76f, 0.76f, 0.76f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        AddText(Stretch("Label", rect), label, fontSize, TextAnchor.MiddleCenter, textColor, FontStyle.Bold);

        if (onClick != null)
        {
            button.onClick.AddListener(onClick);
        }

        return button;
    }

    private Slider CreateSlider(Transform parent, Vector2 position, float minValue, float maxValue, float initialValue, Color fillColor)
    {
        RectTransform root = Place("Slider", parent, Center, Center, position, new Vector2(560f, 32f));
        Slider slider = root.gameObject.AddComponent<Slider>();

        RectTransform background = Stretch("Background", root);
        AddImage(background, new Color(0.09f, 0.12f, 0.17f, 1f), true);

        RectTransform fillArea = MakeRect("Fill Area", root);
        fillArea.anchorMin = new Vector2(0f, 0.25f);
        fillArea.anchorMax = new Vector2(1f, 0.75f);
        fillArea.offsetMin = new Vector2(4f, 0f);
        fillArea.offsetMax = new Vector2(-16f, 0f);

        RectTransform fill = MakeRect("Fill", fillArea);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.sizeDelta = new Vector2(10f, 0f);
        Image fillImage = AddImage(fill, fillColor, false);

        RectTransform handleArea = MakeRect("Handle Slide Area", root);
        handleArea.anchorMin = Vector2.zero;
        handleArea.anchorMax = Vector2.one;
        handleArea.offsetMin = new Vector2(10f, 0f);
        handleArea.offsetMax = new Vector2(-10f, 0f);

        RectTransform handle = MakeRect("Handle", handleArea);
        handle.anchorMin = new Vector2(0f, 0f);
        handle.anchorMax = new Vector2(0f, 1f);
        handle.sizeDelta = new Vector2(24f, 0f);
        Image handleImage = AddImage(handle, Color.white, true);

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = minValue;
        slider.maxValue = maxValue;
        slider.wholeNumbers = false;
        slider.value = initialValue;

        return slider;
    }
}
