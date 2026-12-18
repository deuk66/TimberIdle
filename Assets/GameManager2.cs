using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager2 : MonoBehaviour
{
    [System.Serializable]
    private class WorldUpgradePriceTable
    {
        public int[] upgrade1 = new int[5];
        public int[] upgrade2 = new int[5];
        public int[] upgrade3 = new int[5];

        public int GetCost(int upgradeIndex, int levelIndex)
        {
            int[] levelCosts = upgradeIndex switch
            {
                0 => upgrade1,
                1 => upgrade2,
                2 => upgrade3,
                _ => null
            };

            if (levelCosts == null || levelCosts.Length == 0)
            {
                return 0;
            }

            return Mathf.Max(0, levelCosts[Mathf.Clamp(levelIndex, 0, levelCosts.Length - 1)]);
        }
    }

    [Header("Map Two")]
    [SerializeField, Min(0)] private int unlockPrice = 500;
    [SerializeField, Min(0.5f)] private float mapGap = 8f;
    [SerializeField] private GameObject firTreePrefab;

    [Header("Player Upgrade Prices by World")]
    [SerializeField] private WorldUpgradePriceTable[] playerUpgradePricesByWorld =
    {
        CreatePriceTable(100, 200, 300),
        CreatePriceTable(100, 200, 300),
        CreatePriceTable(100, 200, 300),
        CreatePriceTable(100, 200, 300)
    };

    [Header("Tree Upgrade Prices by World")]
    [SerializeField] private WorldUpgradePriceTable[] treeUpgradePricesByWorld =
    {
        CreatePriceTable(50, 100, 150),
        CreatePriceTable(50, 100, 150),
        CreatePriceTable(50, 100, 150),
        CreatePriceTable(50, 100, 150)
    };

    [Header("Additional Worlds")]
    [SerializeField, Min(0)] private int worldThreeUnlockPrice = 1000;
    [SerializeField] private GameObject poplarTreePrefab;
    [SerializeField, Min(0)] private int worldFourUnlockPrice = 2000;
    [SerializeField] private GameObject palmTreePrefab;

    [Header("World Surface Materials")]
    [SerializeField] private Texture2D worldTwoDirtTexture;
    [SerializeField] private Texture2D worldTwoGrassTexture;
    [SerializeField] private Texture2D worldThreeDirtTexture;
    [SerializeField] private Texture2D worldThreeGrassTexture;
    [SerializeField] private Texture2D worldFourDirtTexture;
    [SerializeField] private Texture2D worldFourGrassTexture;
    
    [Header("Debug Occupied Tiles")]
    [SerializeField] private bool showWorldTwoOccupiedTileMarkers = true;
    [SerializeField] private bool showWorldThreeOccupiedTileMarkers = true;
    [SerializeField] private bool showWorldFourOccupiedTileMarkers = true;

    [Header("Map Navigation UI")]
    [SerializeField] private UIElementSettings arrowButtonLayout = new UIElementSettings
    {
        anchor = new Vector2(1f, 0.5f),
        position = new Vector2(-42f, 0f),
        size = new Vector2(82f, 82f),
        content = "→",
        fontSize = 52
    };
    [SerializeField] private UIElementSettings backArrowButtonLayout = new UIElementSettings
    {
        anchor = new Vector2(0f, 0.5f),
        position = new Vector2(42f, 0f),
        size = new Vector2(82f, 82f),
        content = "←",
        fontSize = 52
    };
    [SerializeField] private UIElementSettings unlockPanelLayout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 0.5f),
        size = new Vector2(780f, 460f)
    };
    [SerializeField] private UIElementSettings unlockTitleLayout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 0.8f),
        size = new Vector2(650f, 78f),
        content = "解鎖第二張地圖？",
        fontSize = 42
    };
    [SerializeField] private UIElementSettings unlockPriceLayout = new UIElementSettings
    {
        anchor = new Vector2(0.5f, 0.53f),
        size = new Vector2(650f, 110f),
        fontSize = 36
    };
    [SerializeField] private UIElementSettings unlockButtonLayout = new UIElementSettings
    {
        anchor = new Vector2(0.2f, 0.2f),
        size = new Vector2(260f, 80f),
        content = "解鎖",
        fontSize = 32
    };
    [SerializeField] private UIElementSettings cancelButtonLayout = new UIElementSettings
    {
        anchor = new Vector2(0.8f, 0.2f),
        size = new Vector2(260f, 80f),
        content = "取消",
        fontSize = 32
    };

    private GameManager gameManager;
    private sealed class WorldRuntime
    {
        public int Number;
        public float CenterX;
        public bool IsUnlocked;
        public GameObject Floor;
        public GameObject SystemsRoot;
        public TreeManager TreeManager;
        public PlayerHouseManager HouseManager;
        public StorageManager StorageManager;
        public readonly Dictionary<Material, Material> DirtMaterialInstances = new Dictionary<Material, Material>();
        public readonly Dictionary<Material, Material> GrassMaterialInstances = new Dictionary<Material, Material>();
    }

    private const int WorldCount = 4;
    private readonly WorldRuntime[] worlds = new WorldRuntime[WorldCount];
    private GameObject unlockPanel;
    private Button arrowButton;
    private Button backArrowButton;
    private Text unlockTitleText;
    private Text unlockPriceText;
    private int currentWorldIndex;
    private int pendingUnlockWorldIndex = -1;

    public float MapTwoCenterX => GetWorldCenterX(1);
    public bool IsUnlocked => worlds[1] != null && worlds[1].IsUnlocked;

    public int GetPlayerUpgradeCost(int worldNumber, int upgradeId, int currentLevel)
    {
        return GetWorldUpgradeCost(playerUpgradePricesByWorld, worldNumber, upgradeId, currentLevel);
    }

    public int GetTreeUpgradeCost(int worldNumber, int upgradeId, int currentLevel)
    {
        int cost = GetWorldUpgradeCost(treeUpgradePricesByWorld, worldNumber, upgradeId, currentLevel);
        return upgradeId == 1 ? Mathf.CeilToInt(cost * 1.45f) : cost;
    }

    private static int GetWorldUpgradeCost(WorldUpgradePriceTable[] priceTables, int worldNumber, int upgradeId, int currentLevel)
    {
        int worldIndex = worldNumber - 1;
        if (priceTables == null || worldIndex < 0 || worldIndex >= priceTables.Length || priceTables[worldIndex] == null)
        {
            return 0;
        }

        return priceTables[worldIndex].GetCost(upgradeId - 1, currentLevel);
    }

    private static WorldUpgradePriceTable CreatePriceTable(int upgrade1BasePrice, int upgrade2BasePrice, int upgrade3BasePrice)
    {
        return new WorldUpgradePriceTable
        {
            upgrade1 = CreateLevelPrices(upgrade1BasePrice),
            upgrade2 = CreateLevelPrices(upgrade2BasePrice),
            upgrade3 = CreateLevelPrices(upgrade3BasePrice)
        };
    }

    private static int[] CreateLevelPrices(int basePrice)
    {
        return new[] { basePrice, basePrice * 2, basePrice * 3, basePrice * 4, basePrice * 5 };
    }

    private void Awake()
    {
        gameManager = GetComponent<GameManager>();
        for (int index = 0; index < WorldCount; index++)
        {
            worlds[index] = new WorldRuntime
            {
                Number = index + 1,
                CenterX = GetWorldCenterX(index),
                IsUnlocked = index == 0 || GameSaveData.IsWorldUnlocked(index + 1)
            };
        }
    }

    private void Start()
    {
        gameManager = gameManager != null ? gameManager : FindAnyObjectByType<GameManager>();
        EnsureEventSystem();
        CreateNavigationUI();
        UpdateNavigationButtons();
    }

    public void CreateMapCopy(Transform sourceFloor)
    {
        if (sourceFloor == null)
        {
            return;
        }

        for (int worldIndex = 1; worldIndex < WorldCount; worldIndex++)
        {
            WorldRuntime world = worlds[worldIndex];
            if (world.Floor != null)
            {
                continue;
            }

            world.Floor = Instantiate(sourceFloor.gameObject, sourceFloor.parent);
            world.Floor.name = $"MiningFloor{world.Number}";
            Vector3 mapPosition = sourceFloor.position;
            mapPosition.x = world.CenterX;
            world.Floor.transform.position = mapPosition;
            ApplyWorldSurfaceMaterials(world, worldIndex);
            CreateWorldSystems(world, GetTreePrefab(worldIndex));
        }
    }

    private void ApplyWorldSurfaceMaterials(WorldRuntime world, int worldIndex)
    {
        Texture2D dirtTexture = GetWorldDirtTexture(worldIndex);
        Texture2D grassTexture = GetWorldGrassTexture(worldIndex);
        if (dirtTexture == null && grassTexture == null)
        {
            return;
        }

        foreach (MeshRenderer tileRenderer in world.Floor.GetComponentsInChildren<MeshRenderer>(true))
        {
            Material[] materials = tileRenderer.sharedMaterials;
            if (materials.Length < 5)
            {
                continue;
            }

            if (dirtTexture != null)
            {
                for (int face = 0; face < 4; face++)
                {
                    materials[face] = GetOrCreateTextureMaterial(materials[face], dirtTexture, world.DirtMaterialInstances);
                }
            }

            if (grassTexture != null)
            {
                materials[4] = GetOrCreateTextureMaterial(materials[4], grassTexture, world.GrassMaterialInstances);
            }

            tileRenderer.sharedMaterials = materials;
        }
    }

    private static Material GetOrCreateTextureMaterial(Material source, Texture2D texture, Dictionary<Material, Material> materialInstances)
    {
        if (source == null || texture == null)
        {
            return source;
        }

        if (materialInstances.TryGetValue(source, out Material materialInstance))
        {
            return materialInstance;
        }

        materialInstance = new Material(source);
        if (materialInstance.HasProperty("_BaseMap"))
        {
            materialInstance.SetTexture("_BaseMap", texture);
        }
        materialInstance.mainTexture = texture;
        materialInstance.color = Color.white;
        materialInstances.Add(source, materialInstance);
        return materialInstance;
    }

    private Texture2D GetWorldDirtTexture(int worldIndex)
    {
        switch (worldIndex)
        {
            case 1: return worldTwoDirtTexture;
            case 2: return worldThreeDirtTexture;
            case 3: return worldFourDirtTexture;
            default: return null;
        }
    }

    private Texture2D GetWorldGrassTexture(int worldIndex)
    {
        switch (worldIndex)
        {
            case 1: return worldTwoGrassTexture;
            case 2: return worldThreeGrassTexture;
            case 3: return worldFourGrassTexture;
            default: return null;
        }
    }

    private void CreateWorldSystems(WorldRuntime world, GameObject treePrefab)
    {
        world.SystemsRoot = new GameObject($"World{world.Number}Systems");
        world.SystemsRoot.SetActive(false);
        SceneManager.MoveGameObjectToScene(world.SystemsRoot, gameObject.scene);
        Vector3 worldOffset = Vector3.right * world.CenterX;

        world.TreeManager = CreateWorldComponent<TreeManager>(world, $"TreeManager_World{world.Number}");
        world.HouseManager = CreateWorldComponent<PlayerHouseManager>(world, $"PlayerHouse_World{world.Number}");
        world.StorageManager = CreateWorldComponent<StorageManager>(world, $"Storage_World{world.Number}");
        world.HouseManager.InitializeWorld(gameManager, world.TreeManager, world.StorageManager, worldOffset, world.Number);
        world.StorageManager.InitializeWorld(gameManager, world.TreeManager, worldOffset, world.Number);
        world.TreeManager.InitializeWorld(
            gameManager,
            world.HouseManager,
            world.StorageManager,
            worldOffset,
            treePrefab,
            false,
            GetShowOccupiedTileMarkers(world.Number));
        world.HouseManager.gameObject.AddComponent<PlayerUpgrades>();
        world.StorageManager.gameObject.AddComponent<TreeUpgrades>();

        PlayerManger firstPlayer = GameObject.Find("Player_World1_1")?.GetComponent<PlayerManger>();
        if (firstPlayer == null)
        {
            foreach (PlayerManger player in FindObjectsByType<PlayerManger>())
            {
                if (player.WorldTreeManager == FindAnyObjectByType<TreeManager>())
                {
                    firstPlayer = player;
                    break;
                }
            }
        }
        if (firstPlayer == null)
        {
            Debug.LogError($"Cannot create the player for world {world.Number} because no first-world player exists.", this);
            return;
        }

        PlayerManger worldPlayer = Instantiate(firstPlayer, world.SystemsRoot.transform);
        worldPlayer.name = $"Player_World{world.Number}_1";
        worldPlayer.InitializeWorld(
            gameManager,
            world.TreeManager,
            world.HouseManager,
            world.StorageManager,
            worldOffset,
            world.HouseManager.HouseTile);
        world.SystemsRoot.SetActive(world.IsUnlocked);
    }

    private T CreateWorldComponent<T>(WorldRuntime world, string objectName) where T : Component
    {
        GameObject componentObject = new GameObject(objectName);
        componentObject.transform.SetParent(world.SystemsRoot.transform, false);
        return componentObject.AddComponent<T>();
    }

    private GameObject GetTreePrefab(int worldIndex)
    {
        switch (worldIndex)
        {
            case 1:
                return firTreePrefab;
            case 2:
                return poplarTreePrefab;
            case 3:
                return palmTreePrefab;
            default:
                return null;
        }
    }

    private bool GetShowOccupiedTileMarkers(int worldNumber)
    {
        switch (worldNumber)
        {
            case 2: return showWorldTwoOccupiedTileMarkers;
            case 3: return showWorldThreeOccupiedTileMarkers;
            case 4: return showWorldFourOccupiedTileMarkers;
            default: return false;
        }
    }

    private void OnDestroy()
    {
        foreach (WorldRuntime world in worlds)
        {
            if (world == null)
            {
                continue;
            }

            foreach (Material material in world.DirtMaterialInstances.Values)
            {
                if (material != null)
                {
                    Destroy(material);
                }
            }
            foreach (Material material in world.GrassMaterialInstances.Values)
            {
                if (material != null)
                {
                    Destroy(material);
                }
            }
        }
    }

    private float GetWorldCenterX(int worldIndex)
    {
        if (gameManager == null)
        {
            return 0f;
        }

        float worldSpacing = gameManager.FloorWidth * gameManager.TileSize + mapGap;
        return worldIndex * worldSpacing;
    }

    private int GetWorldUnlockPrice(int worldIndex)
    {
        switch (worldIndex)
        {
            case 1:
                return unlockPrice;
            case 2:
                return worldThreeUnlockPrice;
            case 3:
                return worldFourUnlockPrice;
            default:
                return 0;
        }
    }

    private int GetRequiredUpgradeLevel(int worldIndex)
    {
        switch (worldIndex)
        {
            case 1:
                return 15;
            case 2:
                return 30;
            case 3:
                return 45;
            default:
                return 0;
        }
    }

    private int GetTotalUpgradeLevel()
    {
        int total = 0;
        for (int worldNumber = 1; worldNumber <= WorldCount; worldNumber++)
        {
            for (int upgradeId = 1; upgradeId <= 3; upgradeId++)
            {
                total += GameSaveData.GetPlayerUpgradeLevel(worldNumber, upgradeId);
                total += GameSaveData.GetTreeUpgradeLevel(worldNumber, upgradeId);
            }
        }
        return total;
    }

    private bool CanUnlockWorld(int worldIndex)
    {
        return GetTotalUpgradeLevel() >= GetRequiredUpgradeLevel(worldIndex);
    }

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        SceneManager.MoveGameObjectToScene(eventSystemObject, SceneManager.GetActiveScene());
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void CreateNavigationUI()
    {
        GameObject canvasObject = new GameObject("MapNavigationCanvas");
        SceneManager.MoveGameObjectToScene(canvasObject, gameObject.scene);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        arrowButton = CreateButton(canvas.transform, "MapArrowButton", arrowButtonLayout, OnArrowClicked);
        backArrowButton = CreateButton(canvas.transform, "MapBackArrowButton", backArrowButtonLayout, OnBackArrowClicked);

        unlockPanel = CreatePanel(canvas.transform, "WorldUnlockPanel", unlockPanelLayout);
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        unlockTitleText = CreateText(unlockPanel.transform, font, "UnlockTitle", unlockTitleLayout, Color.white, FontStyle.Bold);
        unlockPriceText = CreateText(unlockPanel.transform, font, "UnlockPrice", unlockPriceLayout, new Color(0.95f, 0.83f, 0.56f), FontStyle.Bold);
        unlockPriceText.resizeTextForBestFit = true;
        unlockPriceText.resizeTextMinSize = Mathf.Min(28, unlockPriceLayout.fontSize);
        unlockPriceText.resizeTextMaxSize = unlockPriceLayout.fontSize;
        CreateButton(unlockPanel.transform, "UnlockWorldButton", unlockButtonLayout, UnlockNextWorld);
        CreateButton(unlockPanel.transform, "CancelUnlockButton", cancelButtonLayout, CloseUnlockPanel);
        if (GamePanelStyle.Apply(unlockPanel.GetComponent<Image>()))
        {
            GamePanelStyle.ApplyTextContrast(unlockPanel.transform);
            unlockPriceText.color = new Color(0.08f, 0.04f, 0.02f);
        }
        unlockPanel.SetActive(false);
        UpdateUnlockPrice();
        UpdateNavigationButtons();
    }

    private void OnArrowClicked()
    {
        GameAudio.PlayMenuButton();
        int nextWorldIndex = currentWorldIndex + 1;
        if (nextWorldIndex >= WorldCount)
        {
            return;
        }

        if (!worlds[nextWorldIndex].IsUnlocked)
        {
            pendingUnlockWorldIndex = nextWorldIndex;
            UpdateUnlockPrice();
            GamePanelController.Show(unlockPanel);
            return;
        }

        SwitchToWorld(nextWorldIndex);
    }

    private void OnBackArrowClicked()
    {
        GameAudio.PlayMenuButton();
        if (currentWorldIndex > 0)
        {
            SwitchToWorld(currentWorldIndex - 1);
        }
    }

    private void UnlockNextWorld()
    {
        if (pendingUnlockWorldIndex <= 0 || pendingUnlockWorldIndex >= WorldCount)
        {
            GameAudio.PlayError();
            return;
        }

        if (!CanUnlockWorld(pendingUnlockWorldIndex))
        {
            GameAudio.PlayError();
            UpdateUnlockPrice();
            return;
        }

        SellManager sellManager = FindAnyObjectByType<SellManager>();
        int price = GetWorldUnlockPrice(pendingUnlockWorldIndex);
        if (sellManager == null || !sellManager.TrySpendGold(price))
        {
            GameAudio.PlayError();
            return;
        }

        WorldRuntime world = worlds[pendingUnlockWorldIndex];
        world.IsUnlocked = true;
        GameSaveData.SaveWorldUnlocked(world.Number, true);
        if (world.SystemsRoot != null)
        {
            world.SystemsRoot.SetActive(true);
        }

        GameAudio.PlayUpgradeButton();
        GamePanelController.Hide(unlockPanel);
        pendingUnlockWorldIndex = -1;
        UpdateNavigationButtons();
    }

    private void CloseUnlockPanel()
    {
        GameAudio.PlayMenuButton();
        GamePanelController.Hide(unlockPanel);
    }

    private void UpdateUnlockPrice()
    {
        if (pendingUnlockWorldIndex < 1 || pendingUnlockWorldIndex >= WorldCount)
        {
            return;
        }

        WorldRuntime world = worlds[pendingUnlockWorldIndex];
        if (unlockTitleText != null)
        {
            unlockTitleText.text = $"解鎖世界 {world.Number}？";
        }
        if (unlockPriceText != null)
        {
            int currentTotal = GetTotalUpgradeLevel();
            int requiredTotal = GetRequiredUpgradeLevel(pendingUnlockWorldIndex);
            unlockPriceText.text = $"解鎖費用：{GetWorldUnlockPrice(pendingUnlockWorldIndex)} 金幣\n總升級等級：{currentTotal}/{requiredTotal}";
        }
    }

    private void UpdateNavigationButtons()
    {
        arrowButton.gameObject.SetActive(currentWorldIndex < WorldCount - 1);
        backArrowButton.gameObject.SetActive(currentWorldIndex > 0);
    }

    private void SwitchToWorld(int worldIndex)
    {
        if (worldIndex < 0 || worldIndex >= WorldCount || !worlds[worldIndex].IsUnlocked)
        {
            return;
        }

        currentWorldIndex = worldIndex;
        UpdateNavigationButtons();
        if (gameManager != null)
        {
            gameManager.PanCameraToWorld(worlds[worldIndex].CenterX);
        }
    }

    private static GameObject CreatePanel(Transform parent, string objectName, UIElementSettings layout)
    {
        GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        ApplyLayout(panel.GetComponent<RectTransform>(), layout);
        panel.GetComponent<Image>().color = new Color(0.035f, 0.055f, 0.045f, 0.98f);
        return panel;
    }

    private static Button CreateButton(Transform parent, string objectName, UIElementSettings layout, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        ApplyLayout(buttonObject.GetComponent<RectTransform>(), layout);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.32f, 0.25f, 0.15f, 0.98f);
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
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = layout.content;
        label.fontSize = layout.fontSize;
        label.fontStyle = FontStyle.Bold;
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        return button;
    }

    private static Text CreateText(Transform parent, Font font, string objectName, UIElementSettings layout, Color color, FontStyle style)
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
        text.alignment = TextAnchor.MiddleCenter;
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
