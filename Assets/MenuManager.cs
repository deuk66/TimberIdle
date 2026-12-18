using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [Header("Main Menu Layout")]
    [SerializeField] private Texture2D logoTexture;
    [SerializeField] private Texture2D logoPanelTexture;
    [SerializeField] private Texture2D startButtonTexture;
    [SerializeField] private Texture2D settingsButtonTexture;
    [SerializeField] private Texture2D exitButtonTexture;
    [SerializeField] private UIElementSettings logoLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.5f), position = new Vector2(-345f, 0f), size = new Vector2(800f, 500f) };
    [SerializeField] private UIElementSettings mainPanelLayout = new UIElementSettings { anchor = new Vector2(0.75f, 0.5f), size = new Vector2(580f, 760f) };
    [SerializeField] private UIElementSettings startButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.82f), size = new Vector2(500f, 222f), content = "開始遊戲", fontSize = 25 };
    [SerializeField] private UIElementSettings settingsButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.5f), size = new Vector2(500f, 222f), content = "設定", fontSize = 25 };
    [SerializeField] private UIElementSettings exitButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.18f), size = new Vector2(500f, 222f), content = "結束遊戲", fontSize = 25 };

    [Header("Settings Layout")]
    [SerializeField] private UIElementSettings settingsPanelLayout = new UIElementSettings { size = new Vector2(1000f, 1000f) };
    [SerializeField] private UIElementSettings settingsTitleLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.82f), position = new Vector2(0f, 60f), size = new Vector2(620f, 70f), content = "設定", fontSize = 44 };
    [SerializeField] private UIElementSettings settingsBackButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.5f), position = new Vector2(0f, -440f), size = new Vector2(500f, 58f), content = "返回", fontSize = 25 };

    [Header("Save Slot Layout")]
    [SerializeField] private UIElementSettings saveSlotsPanelLayout = new UIElementSettings { size = new Vector2(1520f, 820f) };
    [SerializeField] private UIElementSettings saveSlotsTitleLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.92f), size = new Vector2(700f, 64f), content = "選擇存檔", fontSize = 46 };
    [SerializeField] private UIElementSettings[] saveSlotCardLayouts =
    {
        new UIElementSettings { anchor = new Vector2(0.17f, 0.53f), size = new Vector2(390f, 500f) },
        new UIElementSettings { anchor = new Vector2(0.5f, 0.53f), size = new Vector2(390f, 500f) },
        new UIElementSettings { anchor = new Vector2(0.83f, 0.53f), size = new Vector2(390f, 500f) }
    };
    [SerializeField] private UIElementSettings saveSlotNameLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.87f), size = new Vector2(340f, 54f), fontSize = 40 };
    [SerializeField] private UIElementSettings saveSlotDetailsLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.66f), position = new Vector2(0f, 12f), size = new Vector2(340f, 110f), fontSize = 36 };
    [SerializeField] private UIElementSettings saveSlotSelectButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.4f), size = new Vector2(330f, 104f), content = "開始遊戲", fontSize = 36 };
    [SerializeField] private UIElementSettings saveSlotDeleteButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.13f), size = new Vector2(190f, 56f), content = "刪除存檔", fontSize = 22 };
    [SerializeField] private UIElementSettings saveSlotsBackButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.06f), size = new Vector2(230f, 56f), content = "返回主選單", fontSize = 22 };

    private GameObject mainPanel;
    private GameObject settingsPanel;
    private GameObject saveSlotsPanel;
    private readonly Text[] saveSlotDetailsTexts = new Text[3];
    private readonly Button[] saveSlotSelectButtons = new Button[3];
    private readonly Button[] saveSlotDeleteButtons = new Button[3];

    private void Start()
    {
        Camera menuCamera = GetComponent<Camera>();
        if (menuCamera != null)
        {
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = new Color(0.055f, 0.09f, 0.075f);
        }

        EnsureEventSystem();
        CreateMenuUI();
    }

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void CreateMenuUI()
    {
        GameObject canvasObject = new GameObject("MenuCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Texture2D forestTexture = Resources.Load<Texture2D>("forest");
        if (forestTexture == null)
        {
            Debug.LogWarning("Could not load Assets/Resources/forest.jpg.", this);
        }
        CreateBackdrop(canvas.transform, forestTexture);

        mainPanel = new GameObject("MainMenu", typeof(RectTransform));
        mainPanel.transform.SetParent(canvas.transform, false);
        RectTransform mainRect = mainPanel.GetComponent<RectTransform>();
        mainRect.anchorMin = Vector2.zero;
        mainRect.anchorMax = Vector2.one;
        mainRect.offsetMin = Vector2.zero;
        mainRect.offsetMax = Vector2.zero;
        UIElementSettings logoPanelLayout = new UIElementSettings
        {
            anchor = logoLayout.anchor,
            position = logoLayout.position,
            size = logoLayout.size + new Vector2(40f, 40f)
        };
        if (logoPanelTexture == null)
        {
            Debug.LogError("Main menu logo panel texture is not assigned.", this);
        }
        GameObject logoPanel = CreatePanel(mainPanel.transform, "LogoPanel", logoPanelLayout, true, logoPanelTexture);
        RectTransform logoPanelRect = logoPanel.GetComponent<RectTransform>();
        logoPanelRect.pivot = new Vector2(0.5f, 0.5f);
        logoPanelRect.anchoredPosition = logoPanelLayout.position;
        logoPanel.GetComponent<Image>().raycastTarget = false;
        CreateLogo(mainPanel.transform);
        GameObject buttonPanel = CreatePanel(mainPanel.transform, "MenuButtons", mainPanelLayout);
        RectTransform buttonPanelRect = buttonPanel.GetComponent<RectTransform>();
        buttonPanelRect.pivot = new Vector2(0.5f, 0.5f);
        buttonPanelRect.anchoredPosition = mainPanelLayout.position;
        CreateMainMenuButton(buttonPanel.transform, font, "StartButton", startButtonLayout, ShowSaveSlots, startButtonTexture);
        CreateMainMenuButton(buttonPanel.transform, font, "SettingsButton", settingsButtonLayout, ShowSettings, settingsButtonTexture);
        CreateMainMenuButton(buttonPanel.transform, font, "ExitButton", exitButtonLayout, ExitGame, exitButtonTexture);

        saveSlotsPanel = CreatePanel(canvas.transform, "SaveSlotsPanel", saveSlotsPanelLayout);
        CreateText(saveSlotsPanel.transform, font, "SaveSlotsTitle", saveSlotsTitleLayout, new Color(0.93f, 0.79f, 0.49f), FontStyle.Bold);
        for (int slot = 1; slot <= saveSlotDetailsTexts.Length; slot++)
        {
            CreateSaveSlotCard(saveSlotsPanel.transform, font, slot);
        }
        CreateButton(saveSlotsPanel.transform, font, "SaveSlotsBackButton", saveSlotsBackButtonLayout, ShowMainMenu);
        if (saveSlotsPanel.GetComponent<Image>().sprite != null)
        {
            GamePanelStyle.ApplyTextContrast(saveSlotsPanel.transform);
        }

        settingsPanel = CreatePanel(canvas.transform, "SettingsPanel", settingsPanelLayout);
        CreateText(settingsPanel.transform, font, "SettingsTitle", settingsTitleLayout, new Color(0.93f, 0.79f, 0.49f), FontStyle.Bold);
        Color settingsAccent = settingsPanel.GetComponent<Image>().sprite != null
            ? new Color(0.50f, 0.25f, 0.08f)
            : new Color(0.95f, 0.73f, 0.32f);
        RuntimeGameSettings.CreateControls(settingsPanel.transform, font, settingsAccent, new Color(0.12f, 0.16f, 0.14f));
        CreateButton(settingsPanel.transform, font, "SettingsBackButton", settingsBackButtonLayout, ShowMainMenu);
        if (settingsPanel.GetComponent<Image>().sprite != null)
        {
            RuntimeGameSettings.ApplyLightPanelTextStyle(settingsPanel.transform);
        }

        settingsPanel.SetActive(false);
        saveSlotsPanel.SetActive(false);
        RefreshSaveSlots();
    }

    private void CreateMainMenuButton(Transform parent, Font font, string name, UIElementSettings layout, UnityEngine.Events.UnityAction onClick, Texture2D texture)
    {
        Button button = CreateButton(parent, font, name, layout, onClick);
        RectTransform buttonRect = button.GetComponent<RectTransform>();
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = layout.position;
        if (texture == null)
        {
            Debug.LogError($"Main menu button texture is not assigned: {name}.", this);
            return;
        }

        Image image = button.GetComponent<Image>();
        image.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        image.color = Color.white;
        image.preserveAspect = true;
        button.GetComponentInChildren<Text>().gameObject.SetActive(false);
    }

    private void CreateLogo(Transform parent)
    {
        if (logoTexture == null)
        {
            Debug.LogError("Main menu logo texture is not assigned.", this);
            return;
        }

        GameObject logoObject = new GameObject("GameLogo", typeof(RectTransform), typeof(Image));
        logoObject.transform.SetParent(parent, false);
        RectTransform logoRect = logoObject.GetComponent<RectTransform>();
        ApplyLayout(logoRect, logoLayout);
        logoRect.pivot = new Vector2(0.5f, 0.5f);
        logoRect.anchoredPosition = logoLayout.position;
        Image logo = logoObject.GetComponent<Image>();
        // The source image has large transparent margins above and below the artwork.
        Rect artworkRect = new Rect(0f, logoTexture.height * 0.21f, logoTexture.width, logoTexture.height * 0.62f);
        logo.sprite = Sprite.Create(logoTexture, artworkRect, new Vector2(0.5f, 0.5f));
        logo.preserveAspect = true;
        logo.raycastTarget = false;
    }

    private void CreateSaveSlotCard(Transform parent, Font font, int slot)
    {
        UIElementSettings cardLayout = saveSlotCardLayouts != null && slot <= saveSlotCardLayouts.Length
            ? saveSlotCardLayouts[slot - 1]
            : new UIElementSettings { anchor = new Vector2(slot * 0.25f, 0.53f), size = new Vector2(390f, 500f) };
        GameObject card = CreatePanel(parent, $"SaveSlot{slot}", cardLayout);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = cardLayout.position;
        CreateText(card.transform, font, $"SaveSlot{slot}Name", CreateSlotTextLayout(saveSlotNameLayout, $"存檔 {slot}"), Color.white, FontStyle.Bold);
        saveSlotDetailsTexts[slot - 1] = CreateText(card.transform, font, $"SaveSlot{slot}Details", saveSlotDetailsLayout, new Color(0.82f, 0.87f, 0.78f), FontStyle.Normal);
        saveSlotDetailsTexts[slot - 1].resizeTextForBestFit = true;
        saveSlotDetailsTexts[slot - 1].resizeTextMinSize = Mathf.Min(24, saveSlotDetailsLayout.fontSize);
        saveSlotDetailsTexts[slot - 1].resizeTextMaxSize = saveSlotDetailsLayout.fontSize;
        saveSlotSelectButtons[slot - 1] = CreateButton(card.transform, font, $"SaveSlot{slot}SelectButton", saveSlotSelectButtonLayout, () => SelectSaveSlot(slot));
        saveSlotDeleteButtons[slot - 1] = CreateButton(card.transform, font, $"SaveSlot{slot}DeleteButton", saveSlotDeleteButtonLayout, () => DeleteSaveSlot(slot));
        saveSlotDeleteButtons[slot - 1].GetComponent<Image>().color = new Color(0.38f, 0.16f, 0.12f);
    }

    private static UIElementSettings CreateSlotTextLayout(UIElementSettings source, string content)
    {
        return new UIElementSettings
        {
            anchor = source.anchor,
            position = source.position,
            size = source.size,
            content = content,
            fontSize = source.fontSize
        };
    }

    private void RefreshSaveSlots()
    {
        for (int slot = 1; slot <= saveSlotDetailsTexts.Length; slot++)
        {
            bool hasSave = GameSaveData.HasSaveSlot(slot);
            saveSlotDetailsTexts[slot - 1].text = hasSave
                ? $"金幣：{GameSaveData.GetSaveSlotGold(slot)}\n木頭：{GameSaveData.GetSaveSlotWood(slot)}"
                : "空白存檔";
            saveSlotSelectButtons[slot - 1].GetComponentInChildren<Text>().text = hasSave ? "繼續遊戲" : "建立存檔";
            saveSlotDeleteButtons[slot - 1].interactable = hasSave;
        }
    }

    private void ShowSaveSlots()
    {
        mainPanel.SetActive(false);
        settingsPanel.SetActive(false);
        saveSlotsPanel.SetActive(true);
        RefreshSaveSlots();
    }

    private void SelectSaveSlot(int slot)
    {
        GameSaveData.SelectSaveSlot(slot);
        GameSceneTransition.LoadScene("GameScene");
    }

    private void DeleteSaveSlot(int slot)
    {
        GameSaveData.DeleteSaveSlot(slot);
        RefreshSaveSlots();
    }

    private static void CreateBackdrop(Transform parent, Texture2D backgroundTexture)
    {
        GameObject backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
        backdrop.transform.SetParent(parent, false);
        RectTransform rect = backdrop.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = backdrop.GetComponent<Image>();
        if (backgroundTexture != null)
        {
            image.sprite = Sprite.Create(
                backgroundTexture,
                new Rect(0f, 0f, backgroundTexture.width, backgroundTexture.height),
                new Vector2(0.5f, 0.5f));
            image.color = Color.white;
        }
        else
        {
            image.color = new Color(0.055f, 0.09f, 0.075f);
        }
        image.raycastTarget = false;
    }

    private static GameObject CreatePanel(Transform parent, string name, UIElementSettings layout, bool dark = false, Texture2D textureOverride = null)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        ApplyLayout(rect, layout);
        Image image = panel.GetComponent<Image>();
        image.color = new Color(0.035f, 0.065f, 0.052f, 0.96f);
        GamePanelStyle.Apply(image, dark, textureOverride: textureOverride);
        return panel;
    }

    private static Text CreateText(Transform parent, Font font, string name, UIElementSettings layout, Color color, FontStyle style)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        ApplyLayout(rect, layout);
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.text = layout.content;
        text.fontSize = layout.fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(Transform parent, Font font, string name, UIElementSettings layout, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        ApplyLayout(rect, layout);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.35f, 0.28f, 0.16f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() =>
        {
            GameAudio.PlayMenuButton();
            onClick();
        });
        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
        labelObject.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        Text label = labelObject.GetComponent<Text>();
        label.font = font;
        label.text = layout.content;
        label.fontSize = layout.fontSize;
        label.fontStyle = FontStyle.Bold;
        label.color = new Color(0.96f, 0.94f, 0.85f);
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        return button;
    }

    private static void ApplyLayout(RectTransform rect, UIElementSettings layout)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = layout.anchor;
        rect.anchoredPosition = layout.position;
        rect.sizeDelta = layout.size;
    }

    private void ShowSettings()
    {
        mainPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    private void ShowMainMenu()
    {
        settingsPanel.SetActive(false);
        saveSlotsPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    private void ExitGame()
    {
        GameSaveData.QuitApplication();
    }
}