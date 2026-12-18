using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;

internal sealed class UpgradeArrowIndicator
{
    private const float ScreenOffsetRight = 18f;
    private const float ScreenOffsetDown = 28f;
    private static readonly Vector2[] ArrowVertices =
    {
        new Vector2(32f, 63f),
        new Vector2(3f, 34f),
        new Vector2(20f, 34f),
        new Vector2(20f, 4f),
        new Vector2(44f, 4f),
        new Vector2(44f, 34f),
        new Vector2(61f, 34f)
    };
    private static Canvas sharedCanvas;
    private static Sprite arrowSprite;
    private Image arrowImage;
    private RectTransform arrowRect;
    private Transform target;
    private Renderer[] targetRenderers = new Renderer[0];

    public UpgradeArrowIndicator()
    {
        EnsureArrow();
    }

    private void EnsureArrow()
    {
        if (arrowImage != null && arrowRect != null && sharedCanvas != null)
        {
            return;
        }

        Canvas canvas = GetCanvas();
        GameObject arrowObject = new GameObject(
            "UpgradeAvailableArrow",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        arrowObject.transform.SetParent(canvas.transform, false);

        arrowRect = arrowObject.GetComponent<RectTransform>();
        arrowRect.anchorMin = new Vector2(0.5f, 0.5f);
        arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
        arrowRect.pivot = new Vector2(0.5f, 0.5f);
        arrowRect.sizeDelta = new Vector2(88f, 88f);

        arrowImage = arrowObject.GetComponent<Image>();
        arrowImage.sprite = GetArrowSprite();
        arrowImage.color = new Color(0.12f, 0.95f, 0.24f);
        arrowImage.preserveAspect = true;
        arrowImage.raycastTarget = false;
        arrowImage.enabled = false;
    }

    public void Update(Transform newTarget, bool visible)
    {
        if (target != newTarget)
        {
            target = newTarget;
            targetRenderers = target != null ? target.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
        }

        if (!visible || target == null)
        {
            if (arrowImage != null)
            {
                arrowImage.enabled = false;
            }
            return;
        }

        EnsureArrow();
        arrowImage.enabled = false;

        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            return;
        }

        bool hasBounds = false;
        Bounds bounds = default;
        foreach (Renderer targetRenderer in targetRenderers)
        {
            if (targetRenderer == null)
            {
                continue;
            }

            if (hasBounds)
            {
                bounds.Encapsulate(targetRenderer.bounds);
            }
            else
            {
                bounds = targetRenderer.bounds;
                hasBounds = true;
            }
        }

        if (!hasBounds)
        {
            return;
        }

        Vector3 centerScreen = mainCamera.WorldToScreenPoint(bounds.center);
        if (centerScreen.z <= 0f)
        {
            return;
        }

        float right = float.MinValue;
        float top = float.MinValue;
        for (int corner = 0; corner < 8; corner++)
        {
            Vector3 worldCorner = new Vector3(
                (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
            Vector3 screenCorner = mainCamera.WorldToScreenPoint(worldCorner);
            if (screenCorner.z > 0f)
            {
                right = Mathf.Max(right, screenCorner.x);
                top = Mathf.Max(top, screenCorner.y);
            }
        }

        if (right == float.MinValue || top == float.MinValue)
        {
            return;
        }

        RectTransform canvasRect = sharedCanvas.transform as RectTransform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            new Vector2(right + ScreenOffsetRight, top - ScreenOffsetDown),
            null,
            out Vector2 localPosition))
        {
            arrowRect.anchoredPosition = localPosition;
            arrowImage.enabled = true;
        }
    }

    private static Canvas GetCanvas()
    {
        if (sharedCanvas != null)
        {
            return sharedCanvas;
        }

        GameObject canvasObject = new GameObject(
            "UpgradeIndicatorsCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        sharedCanvas = canvasObject.GetComponent<Canvas>();
        sharedCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        sharedCanvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return sharedCanvas;
    }

    private static Sprite GetArrowSprite()
    {
        if (arrowSprite != null)
        {
            return arrowSprite;
        }

        const int textureSize = 64;
        const int antialiasSamples = 4;
        Color32[] pixels = new Color32[textureSize * textureSize];
        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                int coveredSamples = 0;
                for (int sampleY = 0; sampleY < antialiasSamples; sampleY++)
                {
                    for (int sampleX = 0; sampleX < antialiasSamples; sampleX++)
                    {
                        Vector2 point = new Vector2(
                            x + (sampleX + 0.5f) / antialiasSamples,
                            y + (sampleY + 0.5f) / antialiasSamples);
                        if (IsInsideArrow(point))
                        {
                            coveredSamples++;
                        }
                    }
                }

                byte alpha = (byte)(coveredSamples * 255 / (antialiasSamples * antialiasSamples));
                pixels[y * textureSize + x] = new Color32(255, 255, 255, alpha);
            }
        }

        Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.Apply(false, true);
        arrowSprite = Sprite.Create(texture, new Rect(0f, 0f, textureSize, textureSize), new Vector2(0.5f, 0.5f), 100f);
        return arrowSprite;
    }

    private static bool IsInsideArrow(Vector2 point)
    {
        bool inside = false;
        for (int i = 0, j = ArrowVertices.Length - 1; i < ArrowVertices.Length; j = i++)
        {
            Vector2 current = ArrowVertices[i];
            Vector2 previous = ArrowVertices[j];
            if ((current.y > point.y) != (previous.y > point.y) &&
                point.x < (previous.x - current.x) * (point.y - current.y) / (previous.y - current.y) + current.x)
            {
                inside = !inside;
            }
        }
        return inside;
    }
}

public class PlayerUpgrades : MonoBehaviour, IPointerClickHandler
{
    [Header("Player House Panel")]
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
        content = "玩家升級",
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
        content = "背包容量 ×1.25/級",
        fontSize = 36
    };
    [SerializeField] private UIElementSettings upgradeDescription2Layout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 0.5f),
        position = new Vector2(0f, -158f),
        size = new Vector2(480f, 50f),
        content = "砍樹與移動速度 ×1.1/級",
        fontSize = 36
    };
    [SerializeField] private UIElementSettings upgradeDescription3Layout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 0.5f),
        position = new Vector2(500f, -158f),
        size = new Vector2(480f, 50f),
        content = "玩家數量 +1/級",
        fontSize = 36
    };
    [Header("Upgrade Values")]
    [SerializeField] private int[] upgradeCosts = { 100, 200, 300 };

    private GameObject panel;
    private PlayerHouseManager playerHouseManager;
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
        playerHouseManager = GetComponent<PlayerHouseManager>();
        playerHouseManager = playerHouseManager != null ? playerHouseManager : FindAnyObjectByType<PlayerHouseManager>();
        if (playerHouseManager != null)
        {
            worldNumber = playerHouseManager.WorldNumber;
        }
        upgradePriceManager = FindAnyObjectByType<GameManager2>();
        EnsureUIEventSystem();
        for (int index = 0; index < upgradeLevels.Length; index++)
        {
            upgradeLevels[index] = GameSaveData.GetPlayerUpgradeLevel(worldNumber, index + 1);
        }

        CreatePanel();
        RestoreSavedUpgradeEffects();
    }

    private void LateUpdate()
    {
        UpgradePanelUI.FitToCanvas(panel, panelLayout);
        if (panel != null && panel.activeSelf)
        {
            UpgradePanelUI.UpdateCurrencyCounter(currencyText, GameSaveData.Gold, ref displayedCurrency);
        }

        Transform house = transform.Find($"PlayerHouse_World{worldNumber}");
        if (house == null)
        {
            upgradeArrowIndicator?.Update(null, false);
            return;
        }

        if (upgradeArrowIndicator == null)
        {
            upgradeArrowIndicator = new UpgradeArrowIndicator();
        }

        bool canUpgrade = false;
        int gold = GameSaveData.Gold;
        for (int index = 0; index < upgradeLevels.Length; index++)
        {
            if (upgradeLevels[index] < MaxUpgradeLevel && gold >= GetUpgradeCost(index))
            {
                canUpgrade = true;
                break;
            }
        }
        upgradeArrowIndicator.Update(house, canUpgrade);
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
                    Debug.LogWarning($"無法套用玩家升級 {index + 1} 的已保存效果。", this);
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
        GameObject canvasObject = new GameObject("PlayerHousePanelCanvas");
        SceneManager.MoveGameObjectToScene(canvasObject, gameObject.scene);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        panel = new GameObject("PlayerHousePanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        ApplyLayout(panel.GetComponent<RectTransform>(), panelLayout);
        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.08f, 0.09f, 0.075f, 0.97f);
        bool styledPanel = GamePanelStyle.Apply(panelImage, dark: true);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        CreateText(panel.transform, font, "Title", titleLayout, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        CreateButton(panel.transform, font, "CloseButton", closeButtonLayout, ClosePanel);
        UpgradePanelUI.CreateImage(panel.transform, "playerupgradeui", 0, upgradeButton1Layout, this);
        CreateButton(panel.transform, font, "UpgradeButton1", upgradeButton1Layout, () => Upgrade(1));
        CreateUpgradeTexts(panel.transform, font, 0, upgradeButton1Layout, upgradeDescription1Layout);
        UpgradePanelUI.CreateImage(panel.transform, "playerupgradeui", 1, upgradeButton2Layout, this);
        CreateButton(panel.transform, font, "UpgradeButton2", upgradeButton2Layout, () => Upgrade(2));
        CreateUpgradeTexts(panel.transform, font, 1, upgradeButton2Layout, upgradeDescription2Layout);
        UpgradePanelUI.CreateImage(panel.transform, "playerupgradeui", 2, upgradeButton3Layout, this);
        CreateButton(panel.transform, font, "UpgradeButton3", upgradeButton3Layout, () => Upgrade(3));
        CreateUpgradeTexts(panel.transform, font, 2, upgradeButton3Layout, upgradeDescription3Layout);
        if (styledPanel)
        {
            GamePanelStyle.ApplyTextContrast(panel.transform);
        }
        UpgradePanelUI.StyleDescriptions(upgradeDescriptionTexts, styledPanel);
        currencyText = UpgradePanelUI.CreateCurrencyCounter(panel.transform, font, "coin icon", styledPanel, this);
        UpgradePanelUI.UpdateCurrencyCounter(currencyText, GameSaveData.Gold, ref displayedCurrency);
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

        SellManager sellManager = FindAnyObjectByType<SellManager>();
        int cost = GetUpgradeCost(index);
        if (sellManager == null || !sellManager.TrySpendGold(cost))
        {
            GameAudio.PlayError();
            Debug.Log("金幣不足，無法升級。", this);
            return;
        }

        if (!ApplyUpgradeEffect(upgradeId))
        {
            sellManager.AddGold(cost);
            GameAudio.PlayError();
            return;
        }

        upgradeLevels[index]++;
        GameSaveData.SavePlayerUpgradeLevel(worldNumber, upgradeId, upgradeLevels[index]);
        UpdateUpgradeTexts(index);
        Debug.Log($"玩家升級選項 {upgradeId}");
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
            : $"升級金額：{GetUpgradeCost(index)}";
    }

    private bool ApplyUpgradeEffect(int upgradeId)
    {
        switch (upgradeId)
        {
            case 1:
                TreeManager carryTreeManager = GetWorldTreeManager();
                foreach (PlayerManger player in FindObjectsByType<PlayerManger>())
                {
                    if (IsPlayerInWorld(player, carryTreeManager))
                    {
                        player.MultiplyCarryCapacity(1.25f);
                    }
                }
                return true;
            case 2:
                TreeManager treeManager = GetWorldTreeManager();
                if (treeManager == null)
                {
                    return false;
                }
                foreach (PlayerManger player in FindObjectsByType<PlayerManger>())
                {
                    if (IsPlayerInWorld(player, treeManager))
                    {
                        player.MultiplyMoveSpeed(1.1f);
                    }
                }
                treeManager.MultiplyChopSpeed(1.1f);
                return true;
            case 3:
                return AddPlayer();
            default:
                return false;
        }
    }

    private bool AddPlayer()
    {
        GameManager gameManager = playerHouseManager != null ? playerHouseManager.WorldGameManager : FindAnyObjectByType<GameManager>();
        PlayerHouseManager houseManager = playerHouseManager != null ? playerHouseManager : FindAnyObjectByType<PlayerHouseManager>();
        TreeManager treeManager = GetWorldTreeManager();
        StorageManager storageManager = houseManager != null ? houseManager.WorldStorageManager : FindAnyObjectByType<StorageManager>();
        List<PlayerManger> players = new List<PlayerManger>();
        foreach (PlayerManger player in FindObjectsByType<PlayerManger>())
        {
            if (IsPlayerInWorld(player, treeManager))
            {
                players.Add(player);
            }
        }

        if (gameManager == null || houseManager == null || players.Count == 0)
        {
            return false;
        }

        PlayerManger source = players[0];
        Vector2Int spawnTile = houseManager.HouseTile;

        PlayerManger newPlayer = Instantiate(source);
        newPlayer.name = $"Player_World{houseManager.WorldNumber}_{players.Count + 1}";
        newPlayer.InitializeWorld(
            gameManager,
            treeManager,
            houseManager,
            storageManager,
            houseManager.WorldOffset,
            spawnTile);
        for (int level = 0; level < upgradeLevels[0]; level++)
        {
            newPlayer.MultiplyCarryCapacity(1.25f);
        }
        for (int level = 0; level < upgradeLevels[1]; level++)
        {
            newPlayer.MultiplyMoveSpeed(1.1f);
        }
        return true;
    }

    private TreeManager GetWorldTreeManager()
    {
        return playerHouseManager != null && playerHouseManager.WorldTreeManager != null
            ? playerHouseManager.WorldTreeManager
            : FindAnyObjectByType<TreeManager>();
    }

    private static bool IsPlayerInWorld(PlayerManger player, TreeManager treeManager)
    {
        return player.WorldTreeManager == treeManager ||
               (player.WorldTreeManager == null && treeManager == FindAnyObjectByType<TreeManager>());
    }

    private int GetUpgradeCost(int index)
    {
        if (upgradePriceManager != null)
        {
            return upgradePriceManager.GetPlayerUpgradeCost(worldNumber, index + 1, upgradeLevels[index]);
        }

        int baseCost = upgradeCosts != null && index < upgradeCosts.Length
            ? upgradeCosts[index]
            : 0;
        return baseCost * (upgradeLevels[index] + 1);
    }

    private static void CreateButton(Transform parent, Font font, string objectName, UIElementSettings layout, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        ApplyLayout(buttonObject.GetComponent<RectTransform>(), layout);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.32f, 0.2f, 0.16f, 0.98f);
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