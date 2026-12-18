using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;

internal static class UpgradePanelUI
{
    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    public static void FitToCanvas(GameObject panel, UIElementSettings panelLayout)
    {
        if (panel != null && panel.activeSelf && panel.transform.parent is RectTransform canvasRect)
        {
            float scale = Mathf.Min(1f, Mathf.Min(
                (canvasRect.rect.width - 24f) / panelLayout.size.x,
                (canvasRect.rect.height - 24f) / panelLayout.size.y));
            panel.transform.localScale = Vector3.one * Mathf.Max(0f, scale);
        }
    }

    public static void StyleDescriptions(Text[] descriptions, bool styledPanel)
    {
        foreach (Text description in descriptions)
        {
            description.fontStyle = FontStyle.Bold;
            description.resizeTextForBestFit = true;
            description.resizeTextMinSize = Mathf.Min(32, description.fontSize);
            description.resizeTextMaxSize = description.fontSize;
            if (styledPanel)
            {
                description.color = new Color(0.08f, 0.04f, 0.02f);
            }
        }
    }

    public static void CreateImage(Transform parent, string resourcePrefix, int index, UIElementSettings buttonLayout, Object context)
    {
        string resourceName = $"{resourcePrefix}{index + 1}";
        Sprite sprite = LoadSprite(resourceName, context);
        if (sprite == null)
        {
            return;
        }

        GameObject imageObject = new GameObject($"UpgradeImage{index + 1}", typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = buttonLayout.anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = buttonLayout.position + new Vector2(0f, 393f);
        rect.sizeDelta = new Vector2(440f, 440f);
        Image image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    public static Text CreateCurrencyCounter(Transform parent, Font font, string iconName, bool styledPanel, Object context)
    {
        GameObject counter = new GameObject("CurrencyCounter", typeof(RectTransform));
        counter.transform.SetParent(parent, false);
        RectTransform counterRect = counter.GetComponent<RectTransform>();
        counterRect.anchorMin = counterRect.anchorMax = counterRect.pivot = new Vector2(0f, 1f);
        counterRect.anchoredPosition = new Vector2(60f, -45f);
        counterRect.sizeDelta = new Vector2(300f, 90f);

        Sprite sprite = LoadSprite(iconName, context);
        if (sprite != null)
        {
            GameObject iconObject = new GameObject("CurrencyIcon", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(counter.transform, false);
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(72f, 72f);
            Image icon = iconObject.GetComponent<Image>();
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        GameObject amountObject = new GameObject("CurrencyAmount", typeof(RectTransform), typeof(Text));
        amountObject.transform.SetParent(counter.transform, false);
        RectTransform amountRect = amountObject.GetComponent<RectTransform>();
        amountRect.anchorMin = amountRect.anchorMax = amountRect.pivot = new Vector2(0f, 0.5f);
        amountRect.anchoredPosition = new Vector2(80f, 0f);
        amountRect.sizeDelta = new Vector2(220f, 90f);
        Text amount = amountObject.GetComponent<Text>();
        amount.font = font;
        amount.fontSize = 40;
        amount.fontStyle = FontStyle.Bold;
        amount.alignment = TextAnchor.MiddleLeft;
        amount.color = styledPanel ? new Color(0.08f, 0.04f, 0.02f) : Color.white;
        amount.resizeTextForBestFit = true;
        amount.resizeTextMinSize = 24;
        amount.resizeTextMaxSize = 40;
        amount.raycastTarget = false;
        return amount;
    }

    public static void UpdateCurrencyCounter(Text amountText, int amount, ref int displayedAmount)
    {
        if (amountText != null && amount != displayedAmount)
        {
            amountText.text = amount.ToString();
            displayedAmount = amount;
        }
    }

    private static Sprite LoadSprite(string resourceName, Object context)
    {
        if (!sprites.TryGetValue(resourceName, out Sprite sprite) || sprite == null)
        {
            Texture2D texture = Resources.Load<Texture2D>(resourceName);
            if (texture == null)
            {
                Debug.LogError($"Could not load Assets/Resources/{resourceName}.png.", context);
                return null;
            }

            sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            sprites[resourceName] = sprite;
        }
        return sprite;
    }
}

public class TreeUpgrades : MonoBehaviour, IPointerClickHandler
{
    [Header("Storage Panel")]
    [SerializeField] private UIElementSettings panelLayout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 0.5f),
        size = new Vector2(1640f, 980f)
    };
    [SerializeField] private UIElementSettings titleLayout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 1f),
        position = new Vector2(0f, -28f),
        size = new Vector2(900f, 128f),
        content = "樹木升級",
        fontSize = 72
    };
    [SerializeField] private UIElementSettings closeButtonLayout = new UIElementSettings
    {
        anchor = Vector2.one,
        position = new Vector2(-50f, -42f),
        size = new Vector2(116f, 116f),
        content = "X",
        fontSize = 50
    };
    [SerializeField] private UIElementSettings upgradeButton1Layout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 0.5f),
        position = new Vector2(-500f, -293f),
        size = new Vector2(320f, 96f),
        content = "升級 1",
        fontSize = 42
    };
    [SerializeField] private UIElementSettings upgradeButton2Layout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 0.5f),
        position = new Vector2(0f, -293f),
        size = new Vector2(320f, 96f),
        content = "升級 2",
        fontSize = 42
    };
    [SerializeField] private UIElementSettings upgradeButton3Layout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 0.5f),
        position = new Vector2(500f, -293f),
        size = new Vector2(320f, 96f),
        content = "升級 3",
        fontSize = 42
    };
    [Header("Upgrade Descriptions")]
    [SerializeField] private UIElementSettings upgradeDescription1Layout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 0.5f),
        position = new Vector2(-500f, -158f),
        size = new Vector2(480f, 50f),
        content = "樹木生長速度 ×1.45/級",
        fontSize = 36
    };
    [SerializeField] private UIElementSettings upgradeDescription2Layout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 0.5f),
        position = new Vector2(0f, -158f),
        size = new Vector2(480f, 50f),
        content = "最大樹木數量 +2/級",
        fontSize = 36
    };
    [SerializeField] private UIElementSettings upgradeDescription3Layout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 0.5f),
        position = new Vector2(500f, -158f),
        size = new Vector2(480f, 50f),
        content = "木頭掉落量 ×1.2/級",
        fontSize = 36
    };
    [Header("Upgrade Values")]
    [SerializeField] private int[] upgradeCosts = { 50, 100, 150 };

    private GameObject panel;
    private StorageManager storageManager;
    private GameManager2 upgradePriceManager;
    private UpgradeArrowIndicator upgradeArrowIndicator;
    private int worldNumber = 1;
    private readonly int[] upgradeLevels = new int[3];
    private readonly Text[] upgradeCostTexts = new Text[3];
    private readonly Text[] upgradeCountTexts = new Text[3];
    private readonly Text[] upgradeDescriptionTexts = new Text[3];
    private Text currencyText;
    private int displayedCurrency = -1;
    private const int MaxUpgradeLevel = 5;

    private void Start()
    {
        storageManager = GetComponent<StorageManager>();
        if (storageManager != null)
        {
            worldNumber = storageManager.WorldNumber;
        }
        upgradePriceManager = FindAnyObjectByType<GameManager2>();
        EnsureUIEventSystem();
        for (int index = 0; index < upgradeLevels.Length; index++)
        {
            upgradeLevels[index] = GameSaveData.GetTreeUpgradeLevel(worldNumber, index + 1);
        }

        CreatePanel();
        RestoreSavedUpgradeEffects();
    }

    private void LateUpdate()
    {
        UpgradePanelUI.FitToCanvas(panel, panelLayout);
        if (panel != null && panel.activeSelf)
        {
            UpgradePanelUI.UpdateCurrencyCounter(currencyText, GameSaveData.Wood, ref displayedCurrency);
        }

        Transform storage = transform.Find($"StorageHouse_World{worldNumber}");
        if (storage == null)
        {
            upgradeArrowIndicator?.Update(null, false);
            return;
        }

        if (upgradeArrowIndicator == null)
        {
            upgradeArrowIndicator = new UpgradeArrowIndicator();
        }

        bool canUpgrade = false;
        int wood = GameSaveData.Wood;
        for (int index = 0; index < upgradeLevels.Length; index++)
        {
            if (upgradeLevels[index] < MaxUpgradeLevel && wood >= GetUpgradeCost(index))
            {
                canUpgrade = true;
                break;
            }
        }
        upgradeArrowIndicator.Update(storage, canUpgrade);
    }

    private void OnDisable()
    {
        upgradeArrowIndicator?.Update(null, false);
    }

    private void RestoreSavedUpgradeEffects()
    {
        for (int index = 0; index < upgradeLevels.Length; index++)
        {
            for (int level = 0; level < upgradeLevels[index]; level++)
            {
                if (!ApplyUpgradeEffect(index + 1))
                {
                    Debug.LogWarning($"無法套用樹木升級 {index + 1} 的已保存效果。", this);
                    break;
                }
            }

            UpdateUpgradeTexts(index);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && panel != null)
        {
            GameAudio.PlayMenuButton();
            GamePanelController.Show(panel);
        }
    }

    private void EnsureUIEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        SceneManager.MoveGameObjectToScene(eventSystemObject, gameObject.scene);
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void CreatePanel()
    {
        GameObject canvasObject = new GameObject("StoragePanelCanvas");
        SceneManager.MoveGameObjectToScene(canvasObject, gameObject.scene);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        panel = new GameObject("StoragePanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        ApplyLayout(panel.GetComponent<RectTransform>(), panelLayout);
        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.08f, 0.09f, 0.11f, 0.97f);
        bool styledPanel = GamePanelStyle.Apply(panelImage, dark: true);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        CreateText(panel.transform, font, "Title", titleLayout, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        CreateButton(panel.transform, font, "CloseButton", closeButtonLayout, ClosePanel);
        UpgradePanelUI.CreateImage(panel.transform, "treeupgradeui", 0, upgradeButton1Layout, this);
        CreateButton(panel.transform, font, "UpgradeButton1", upgradeButton1Layout, () => Upgrade(1));
        CreateUpgradeTexts(panel.transform, font, 0, upgradeButton1Layout, upgradeDescription1Layout);
        UpgradePanelUI.CreateImage(panel.transform, "treeupgradeui", 1, upgradeButton2Layout, this);
        CreateButton(panel.transform, font, "UpgradeButton2", upgradeButton2Layout, () => Upgrade(2));
        CreateUpgradeTexts(panel.transform, font, 1, upgradeButton2Layout, upgradeDescription2Layout);
        UpgradePanelUI.CreateImage(panel.transform, "treeupgradeui", 2, upgradeButton3Layout, this);
        CreateButton(panel.transform, font, "UpgradeButton3", upgradeButton3Layout, () => Upgrade(3));
        CreateUpgradeTexts(panel.transform, font, 2, upgradeButton3Layout, upgradeDescription3Layout);
        if (styledPanel)
        {
            GamePanelStyle.ApplyTextContrast(panel.transform);
        }
        UpgradePanelUI.StyleDescriptions(upgradeDescriptionTexts, styledPanel);
        currencyText = UpgradePanelUI.CreateCurrencyCounter(panel.transform, font, "wood icon", styledPanel, this);
        UpgradePanelUI.UpdateCurrencyCounter(currencyText, GameSaveData.Wood, ref displayedCurrency);
        panel.SetActive(false);
    }

    private void CreateUpgradeTexts(Transform parent, Font font, int index, UIElementSettings buttonLayout, UIElementSettings descriptionLayout)
    {
        upgradeDescriptionTexts[index] = CreateText(
            parent,
            font,
            $"UpgradeDescription{index + 1}",
            descriptionLayout,
            Color.white,
            FontStyle.Normal,
            TextAnchor.MiddleCenter);
        upgradeCostTexts[index] = CreateText(
            parent,
            font,
            $"UpgradeCost{index + 1}",
            CreateUpgradeInfoLayout(buttonLayout, 83f, GetUpgradeCostLabel(index)),
            new Color(0.95f, 0.83f, 0.56f),
            FontStyle.Bold,
            TextAnchor.MiddleCenter);
        upgradeCostTexts[index].resizeTextForBestFit = true;
        upgradeCostTexts[index].resizeTextMinSize = 20;
        upgradeCostTexts[index].resizeTextMaxSize = 30;
        upgradeCountTexts[index] = CreateText(
            parent,
            font,
            $"UpgradeCount{index + 1}",
            CreateUpgradeInfoLayout(buttonLayout, -81f, $"({upgradeLevels[index]}/{MaxUpgradeLevel})"),
            Color.white,
            FontStyle.Normal,
            TextAnchor.MiddleCenter);
    }

    private static UIElementSettings CreateUpgradeInfoLayout(UIElementSettings buttonLayout, float verticalOffset, string content, int fontSize = 30)
    {
        return new UIElementSettings
        {
            anchor = buttonLayout.anchor,
            position = buttonLayout.position + new Vector2(0f, verticalOffset),
            size = new Vector2(buttonLayout.size.x, 44f),
            content = content,
            fontSize = fontSize
        };
    }

    private void ClosePanel()
    {
        GameAudio.PlayMenuButton();
        GamePanelController.Hide(panel);
    }

    private void Upgrade(int upgradeId)
    {
        GameAudio.PlayUpgradeButton();
        int index = upgradeId - 1;
        if (index < 0 || index >= upgradeLevels.Length)
        {
            return;
        }
        if (upgradeLevels[index] >= MaxUpgradeLevel)
        {
            GameAudio.PlayError();
            return;
        }

        TreeManager treeManager = GetWorldTreeManager();
        int cost = GetUpgradeCost(index);
        if (treeManager == null || !treeManager.TrySpendWood(cost))
        {
            GameAudio.PlayError();
            Debug.Log("木頭不足，無法升級。", this);
            return;
        }

        if (!ApplyUpgradeEffect(upgradeId, treeManager))
        {
            treeManager.AddStoredWood(cost);
            GameAudio.PlayError();
            return;
        }

        upgradeLevels[index]++;
        GameSaveData.SaveTreeUpgradeLevel(worldNumber, upgradeId, upgradeLevels[index]);
        UpdateUpgradeTexts(index);
        Debug.Log($"樹木升級選項 {upgradeId}");
    }

    private bool ApplyUpgradeEffect(int upgradeId)
    {
        return ApplyUpgradeEffect(upgradeId, GetWorldTreeManager());
    }

    private TreeManager GetWorldTreeManager()
    {
        return storageManager != null && storageManager.WorldTreeManager != null
            ? storageManager.WorldTreeManager
            : FindAnyObjectByType<TreeManager>();
    }

    private bool ApplyUpgradeEffect(int upgradeId, TreeManager treeManager)
    {
        if (treeManager == null)
        {
            return false;
        }

        switch (upgradeId)
        {
            case 1:
                treeManager.MultiplyTreeGrowthSpeed(1.45f);
                return true;
            case 2:
                treeManager.IncreaseMaxTreeCount(2);
                return true;
            case 3:
                treeManager.MultiplyWoodDropAmount(1.2f);
                return true;
            default:
                return false;
        }
    }

    private void UpdateUpgradeTexts(int index)
    {
        upgradeCountTexts[index].text = $"({upgradeLevels[index]}/{MaxUpgradeLevel})";
        upgradeCostTexts[index].text = GetUpgradeCostLabel(index);
    }

    private string GetUpgradeCostLabel(int index)
    {
        return upgradeLevels[index] >= MaxUpgradeLevel
            ? "已滿級"
            : $"木頭消耗：{GetUpgradeCost(index)}";
    }

    private int GetUpgradeCost(int index)
    {
        if (upgradePriceManager != null)
        {
            return upgradePriceManager.GetTreeUpgradeCost(worldNumber, index + 1, upgradeLevels[index]);
        }

        int baseCost = upgradeCosts != null && index < upgradeCosts.Length
            ? upgradeCosts[index]
            : 0;
        int levelCost = baseCost * (upgradeLevels[index] + 1);
        return index == 0 ? Mathf.CeilToInt(levelCost * 1.45f) : levelCost;
    }

    private static void CreateButton(Transform parent, Font font, string objectName, UIElementSettings layout, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        ApplyLayout(buttonObject.GetComponent<RectTransform>(), layout);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.2f, 0.23f, 0.28f, 0.98f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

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
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
    }

    private static Text CreateText(Transform parent, Font font, string objectName, UIElementSettings layout, Color color, FontStyle style, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        ApplyLayout(textObject.GetComponent<RectTransform>(), layout);
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.text = layout.content;
        text.fontSize = layout.fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static void ApplyLayout(RectTransform rect, UIElementSettings layout)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = layout.anchor;
        rect.anchoredPosition = layout.position;
        rect.sizeDelta = layout.size;
    }
}