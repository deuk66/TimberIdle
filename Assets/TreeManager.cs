using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TreeManager : MonoBehaviour
{
    [Header("Spawning")]
    [SerializeField] private float spawnInterval = 3f;
    [SerializeField] private int spawnRegionSize = 15;
    [SerializeField] private int maxTreeCount = 20;

    [Header("Tree")]
    [SerializeField] private GameObject oakTreePrefab;
    [SerializeField] private float oakTreeScale = 0.4f;
    [SerializeField] private Vector3 treeColliderPadding = new Vector3(0.12f, 0f, 0.12f);
    [SerializeField] private bool showWoodCounter = true;

    [Header("Debug Occupied Tiles")]
    [SerializeField] private bool showOccupiedTileMarkers = true;
    [SerializeField, Min(0.05f)] private float occupiedTileMarkerSize = 0.14f;
    [SerializeField] private Color occupiedTileMarkerColor = new Color(1f, 0.42f, 0.08f, 1f);

    [Header("Wood Counter UI")]
    [SerializeField] private UIElementSettings woodPanelLayout = new UIElementSettings { anchor = new Vector2(0f, 1f), position = new Vector2(28f, -28f), size = new Vector2(270f, 92f) };
    [SerializeField] private UIElementSettings woodIconLayout = new UIElementSettings { anchor = new Vector2(0f, 1f), position = new Vector2(12f, -12f), size = new Vector2(64f, 64f) };
    [SerializeField] private UIElementSettings woodGrainLayout = new UIElementSettings { anchor = new Vector2(0f, 1f), position = new Vector2(33f, -16f), size = new Vector2(4f, 18f) };
    [SerializeField] private UIElementSettings woodCountLayout = new UIElementSettings { anchor = new Vector2(0f, 1f), position = new Vector2(88f, -13f), size = new Vector2(160f, 60f), content = "0", fontSize = 38 };
    [SerializeField] private string woodCountFormat = "{0}";

    [Header("Chopping")]
    [SerializeField] private float chopDuration = 1.5f;
    [SerializeField] private float chopDistance = 1.15f;
    [SerializeField] private float shakeDistance = 0.12f;
    [SerializeField] private float shakeFrequency = 18f;
    [SerializeField, Min(0.05f)] private float leafSoundInterval = 0.35f;

    private sealed class TreeInstance
    {
        public Transform Root;
        public Vector2Int GridPosition;
        public Vector3 RestPosition;
        public Vector3 ShakeAxis;
        public PlayerManger TargetPlayer;
        public Vector3 LastTargetPlayerPosition;
        public PlayerManger ChoppingPlayer;
        public float ReservationIdleTime;
        public float NextLeafSoundTime;
        public float ChopElapsed;
    }
    private readonly List<TreeInstance> trees = new List<TreeInstance>();
    private readonly List<PlayerManger> players = new List<PlayerManger>();
    private readonly Dictionary<Vector2Int, GameObject> occupiedTileMarkers = new Dictionary<Vector2Int, GameObject>();
    private readonly HashSet<Vector2Int> occupiedTiles = new HashSet<Vector2Int>();
    private readonly List<Vector2Int> staleOccupiedMarkers = new List<Vector2Int>();
    private GameManager gameManager;
    private PlayerHouseManager playerHouseManager;
    private StorageManager storageManager;
    private Vector3 worldOffset;
    private int worldNumber = 1;
    private readonly Dictionary<Material, Material> oakMaterials = new Dictionary<Material, Material>();
    private Material oakRuntimeMaterialTemplate;
    private float spawnTimer;
    private float woodDropMultiplier = 1f;
    private Text woodCountText;
    private Material occupiedTileMarkerMaterial;

    public int WoodCount => GameSaveData.Wood;
    public int WorldNumber => worldNumber;

    public void InitializeWorld(GameManager worldGameManager, PlayerHouseManager worldHouseManager, StorageManager worldStorageManager, Vector3 offset, GameObject treePrefab, bool displayWoodCounter, bool displayOccupiedTileMarkers = true)
    {
        gameManager = worldGameManager;
        playerHouseManager = worldHouseManager;
        storageManager = worldStorageManager;
        worldOffset = offset;
        worldNumber = worldHouseManager != null ? worldHouseManager.WorldNumber : 1;
        if (treePrefab != null)
        {
            oakTreePrefab = treePrefab;
        }
        showWoodCounter = displayWoodCounter;
        showOccupiedTileMarkers = displayOccupiedTileMarkers;
    }

    private void Start()
    {
        gameManager = gameManager != null ? gameManager : GameObject.Find("GameManager")?.GetComponent<GameManager>();
        playerHouseManager = playerHouseManager != null ? playerHouseManager : GameObject.Find("PlayerHouse")?.GetComponent<PlayerHouseManager>();
        storageManager = storageManager != null ? storageManager : GameObject.Find("Storage")?.GetComponent<StorageManager>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        oakRuntimeMaterialTemplate = new Material(shader);
        spawnTimer = Mathf.Max(0.1f, spawnInterval);
        if (showWoodCounter)
        {
            CreateWoodCounterUI();
            UpdateWoodCounter();
        }
        if (showOccupiedTileMarkers)
        {
            CreateOccupiedTileMarkerMaterial();
        }
    }

    private void Update()
    {
        if (GameSaveData.IsInitialTutorialPending)
        {
            return;
        }

        UpdateWoodCounter();
        if (gameManager == null)
        {
            gameManager = FindAnyObjectByType<GameManager>();
        }

        if (gameManager == null)
        {
            return;
        }

        if (showOccupiedTileMarkers)
        {
            RefreshOccupiedTileMarkers();
        }
        else if (occupiedTileMarkers.Count > 0)
        {
            ClearOccupiedTileMarkers();
        }

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            SpawnTreeOnRandomTile();
            spawnTimer = Mathf.Max(0.1f, spawnInterval);
        }

        UpdateChoppingAnimations();
        AssignNearbyTreesToPlayers();
    }

    private void CreateOccupiedTileMarkerMaterial()
    {
        if (occupiedTileMarkerMaterial != null)
        {
            return;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        occupiedTileMarkerMaterial = new Material(shader)
        {
            color = occupiedTileMarkerColor
        };
    }

    private void RefreshOccupiedTileMarkers()
    {
        CreateOccupiedTileMarkerMaterial();
        occupiedTiles.Clear();

        foreach (TreeInstance tree in trees)
        {
            if (tree.Root != null)
            {
                occupiedTiles.Add(tree.GridPosition);
            }
        }

        if (playerHouseManager != null)
        {
            occupiedTiles.Add(playerHouseManager.HouseTile);
        }
        if (storageManager != null)
        {
            occupiedTiles.Add(storageManager.StorageTile);
        }

        foreach (PlayerManger player in players)
        {
            if (player == null)
            {
                continue;
            }

            for (int tileX = 0; tileX < gameManager.FloorWidth; tileX++)
            {
                for (int tileZ = 0; tileZ < gameManager.FloorDepth; tileZ++)
                {
                    Vector2Int tile = new Vector2Int(tileX, tileZ);
                    if (player.IsTileReserved(tile))
                    {
                        occupiedTiles.Add(tile);
                    }
                }
            }
        }

        foreach (Vector2Int tile in occupiedTiles)
        {
            if (occupiedTileMarkers.ContainsKey(tile))
            {
                continue;
            }

            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = $"OccupiedTile_{tile.x}_{tile.y}";
            Collider markerCollider = marker.GetComponent<Collider>();
            if (markerCollider != null)
            {
                markerCollider.enabled = false;
            }

            marker.transform.SetParent(transform, true);
            marker.transform.position = gameManager.GetTileCenter(tile.x, tile.y, worldOffset) + Vector3.up * (occupiedTileMarkerSize * 0.5f + 0.01f);
            marker.transform.localScale = Vector3.one * occupiedTileMarkerSize;
            marker.GetComponent<Renderer>().sharedMaterial = occupiedTileMarkerMaterial;
            occupiedTileMarkers.Add(tile, marker);
        }

        staleOccupiedMarkers.Clear();
        foreach (KeyValuePair<Vector2Int, GameObject> marker in occupiedTileMarkers)
        {
            if (!occupiedTiles.Contains(marker.Key))
            {
                staleOccupiedMarkers.Add(marker.Key);
            }
        }

        foreach (Vector2Int staleTile in staleOccupiedMarkers)
        {
            Destroy(occupiedTileMarkers[staleTile]);
            occupiedTileMarkers.Remove(staleTile);
        }
    }

    private void ClearOccupiedTileMarkers()
    {
        foreach (GameObject marker in occupiedTileMarkers.Values)
        {
            if (marker != null)
            {
                Destroy(marker);
            }
        }

        occupiedTileMarkers.Clear();
    }

    private void OnDestroy()
    {
        if (occupiedTileMarkerMaterial != null)
        {
            Destroy(occupiedTileMarkerMaterial);
        }
    }

    public void RegisterPlayer(PlayerManger player)
    {
        if (player == null)
        {
            return;
        }

        if (player.WorldTreeManager != this || player.WorldNumber != worldNumber)
        {
            Debug.LogWarning($"玩家 {player.name} 的世界 {player.WorldNumber} 與 TreeManager 世界 {worldNumber} 不符，拒絕註冊。", this);
            return;
        }

        if (!players.Contains(player))
        {
            players.Add(player);
        }
    }

    private void NotifyPlayersTreesChanged()
    {
        foreach (PlayerManger player in players)
        {
            if (player != null)
            {
                player.ResetUnreachableTreeTargets();
            }
        }
    }

    public void UnregisterPlayer(PlayerManger player)
    {
        players.Remove(player);
        ReleaseTreeReservation(player);
    }

    public bool TryReserveTree(Vector2Int tileCoordinates, PlayerManger player)
    {
        if (player == null || player.WorldTreeManager != this || player.WorldNumber != worldNumber)
        {
            return false;
        }

        TreeInstance requestedTree = null;
        foreach (TreeInstance tree in trees)
        {
            if (tree.Root == null || tree.GridPosition != tileCoordinates)
            {
                continue;
            }

            if (tree.TargetPlayer != null && tree.TargetPlayer != player)
            {
                return false;
            }

            requestedTree = tree;
            break;
        }

        if (requestedTree == null)
        {
            return false;
        }

        foreach (TreeInstance tree in trees)
        {
            if (tree != requestedTree && tree.TargetPlayer == player && tree.ChoppingPlayer != player)
            {
                tree.TargetPlayer = null;
                tree.ReservationIdleTime = 0f;
            }
        }

        requestedTree.TargetPlayer = player;
        requestedTree.LastTargetPlayerPosition = player.transform.position;
        requestedTree.ReservationIdleTime = 0f;
        return true;
    }

    public void ReleaseTreeReservation(PlayerManger player)
    {
        foreach (TreeInstance tree in trees)
        {
            if (tree.TargetPlayer == player && tree.ChoppingPlayer != player)
            {
                tree.TargetPlayer = null;
                tree.ReservationIdleTime = 0f;
            }
        }
    }

    public bool IsTileReservedByOtherPlayer(Vector2Int tileCoordinates, PlayerManger requestingPlayer)
    {
        foreach (PlayerManger player in players)
        {
            if (player != null && player.WorldTreeManager == this && player != requestingPlayer && player.IsTileReserved(tileCoordinates))
            {
                return true;
            }
        }

        return false;
    }

    private void SpawnTreeOnRandomTile()
    {
        if (trees.Count >= maxTreeCount)
        {
            return;
        }

        List<Vector2Int> availableTiles = new List<Vector2Int>();
        int regionWidth = Mathf.Min(spawnRegionSize, gameManager.FloorWidth);
        int regionDepth = Mathf.Min(spawnRegionSize, gameManager.FloorDepth);
        int firstTopRow = gameManager.FloorDepth - regionDepth;

        for (int x = 0; x < regionWidth; x++)
        {
            for (int z = firstTopRow; z < gameManager.FloorDepth; z++)
            {
                Vector2Int tileCoordinates = new Vector2Int(x, z);
                if (!IsTileOccupied(tileCoordinates))
                {
                    availableTiles.Add(tileCoordinates);
                }
            }
        }

        if (availableTiles.Count == 0)
        {
            return;
        }

        Vector2Int gridPosition = availableTiles[Random.Range(0, availableTiles.Count)];
        Vector3 spawnPosition = gameManager.GetTileCenter(gridPosition.x, gridPosition.y, worldOffset);
        if (oakTreePrefab == null)
        {
            Debug.LogError("Oak Tree Prefab is not assigned on TreeManager.", this);
            return;
        }

        GameObject treeRoot = new GameObject("Tree");
        treeRoot.transform.position = spawnPosition;
        GameObject treeVisual = Instantiate(oakTreePrefab, treeRoot.transform, false);
        treeVisual.name = "OakTreeVisual";
        treeVisual.transform.localPosition = Vector3.zero;
        float randomYRotation = Random.Range(-90f, 90f);
        treeVisual.transform.localRotation = Quaternion.Euler(0f, randomYRotation, 0f);
        treeVisual.transform.localScale *= oakTreeScale;
        ApplyOakMaterials(treeVisual);
        AddColliderFromRenderers(treeRoot, treeVisual);
        trees.Add(new TreeInstance
        {
            Root = treeRoot.transform,
            GridPosition = gridPosition,
            RestPosition = spawnPosition,
            ShakeAxis = GetScreenHorizontalAxis()
        });
        NotifyPlayersTreesChanged();
    }

    private void ApplyOakMaterials(GameObject treeVisual)
    {
        Renderer[] renderers = treeVisual.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer treeRenderer in renderers)
        {
            Material[] sourceMaterials = treeRenderer.sharedMaterials;
            Material[] runtimeMaterials = new Material[sourceMaterials.Length];
            for (int index = 0; index < sourceMaterials.Length; index++)
            {
                Material source = sourceMaterials[index];
                if (source == null)
                {
                    runtimeMaterials[index] = oakRuntimeMaterialTemplate;
                    continue;
                }

                if (!oakMaterials.TryGetValue(source, out Material runtimeMaterial))
                {
                    runtimeMaterial = new Material(oakRuntimeMaterialTemplate)
                    {
                        name = source.name + " (URP)"
                    };
                    if (source.HasProperty("_BaseMap"))
                    {
                        runtimeMaterial.mainTexture = source.GetTexture("_BaseMap");
                    }
                    else if (source.HasProperty("_MainTex"))
                    {
                        runtimeMaterial.mainTexture = source.GetTexture("_MainTex");
                    }

                    runtimeMaterial.color = source.HasProperty("_BaseColor")
                        ? source.GetColor("_BaseColor")
                        : source.color;
                    oakMaterials.Add(source, runtimeMaterial);
                }

                runtimeMaterials[index] = runtimeMaterial;
            }

            treeRenderer.sharedMaterials = runtimeMaterials;
        }
    }

    private void AddColliderFromRenderers(GameObject treeRoot, GameObject treeVisual)
    {
        Renderer[] renderers = treeVisual.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int index = 1; index < renderers.Length; index++)
        {
            bounds.Encapsulate(renderers[index].bounds);
        }

        float verticalOffset = treeRoot.transform.position.y - bounds.min.y;
        treeVisual.transform.position += Vector3.up * verticalOffset;
        bounds.center += Vector3.up * verticalOffset;

        BoxCollider treeCollider = treeRoot.AddComponent<BoxCollider>();
        treeCollider.center = treeRoot.transform.InverseTransformPoint(bounds.center);
        treeCollider.size = bounds.size + treeColliderPadding;
    }

    private bool IsTileOccupied(Vector2Int tileCoordinates)
    {
        foreach (PlayerManger player in players)
        {
            if (player != null && player.IsTileReserved(tileCoordinates))
            {
                return true;
            }
        }

        if ((playerHouseManager != null && playerHouseManager.IsHouseTile(tileCoordinates)) ||
            (storageManager != null && storageManager.IsStorageTile(tileCoordinates)))
        {
            return true;
        }

        foreach (TreeInstance tree in trees)
        {
            if (tree.Root != null && tree.GridPosition == tileCoordinates)
            {
                return true;
            }
        }

        return false;
    }

    public bool TryGetTreeTile(Collider hitCollider, out Vector2Int tileCoordinates)
    {
        tileCoordinates = default;
        if (hitCollider == null)
        {
            return false;
        }

        foreach (TreeInstance tree in trees)
        {
            if (tree.Root != null &&
                (hitCollider.transform == tree.Root || hitCollider.transform.IsChildOf(tree.Root)))
            {
                tileCoordinates = tree.GridPosition;
                return true;
            }
        }

        return false;
    }

    public bool IsTileBlocked(Vector2Int tileCoordinates)
    {
        foreach (TreeInstance tree in trees)
        {
            if (tree.Root != null && tree.GridPosition == tileCoordinates)
            {
                return true;
            }
        }

        return false;
    }

    public void GetTreeTiles(List<Vector2Int> tileCoordinates, PlayerManger requestingPlayer)
    {
        tileCoordinates.Clear();
        if (requestingPlayer == null || requestingPlayer.WorldTreeManager != this || requestingPlayer.WorldNumber != worldNumber)
        {
            return;
        }

        foreach (TreeInstance tree in trees)
        {
            if (tree.Root != null && tree.ChoppingPlayer == null &&
                (tree.TargetPlayer == null || tree.TargetPlayer == requestingPlayer))
            {
                tileCoordinates.Add(tree.GridPosition);
            }
        }
    }

    public bool TrySpendWood(int amount)
    {
        int woodCount = GameSaveData.Wood;
        if (amount <= 0 || woodCount < amount)
        {
            return false;
        }

        GameSaveData.SaveWood(woodCount - amount);
        UpdateWoodCounter();
        return true;
    }

    public void AddStoredWood(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        GameSaveData.SaveWood(GameSaveData.Wood + amount);
        UpdateWoodCounter();
    }

    public void MultiplyTreeGrowthSpeed(float multiplier)
    {
        if (multiplier > 0f)
        {
            spawnInterval = Mathf.Max(0.1f, spawnInterval / multiplier);
        }
    }

    public void IncreaseMaxTreeCount(int amount)
    {
        maxTreeCount = Mathf.Max(0, maxTreeCount + amount);
    }

    public void MultiplyWoodDropAmount(float multiplier)
    {
        if (multiplier > 0f)
        {
            woodDropMultiplier *= multiplier;
        }
    }

    private void AssignNearbyTreesToPlayers()
    {
        ReleaseStalledReservations();
        foreach (PlayerManger player in players)
        {
            if (player == null || player.WorldTreeManager != this || player.WorldNumber != worldNumber ||
                !player.CanStartChopping || player.IsReturningToStorage)
            {
                continue;
            }

            float nearestDistance = chopDistance * chopDistance;
            TreeInstance nearestTree = null;
            foreach (TreeInstance tree in trees)
            {
                if (tree.Root == null || tree.ChoppingPlayer != null || tree.TargetPlayer != player)
                {
                    continue;
                }

                Vector3 offset = player.transform.position - tree.RestPosition;
                offset.y = 0f;
                float diagonalTolerance = 0.15f;
                if (Mathf.Abs(offset.x) > diagonalTolerance && Mathf.Abs(offset.z) > diagonalTolerance)
                {
                    continue;
                }
                float distance = offset.sqrMagnitude;
                if (distance <= nearestDistance)
                {
                    nearestDistance = distance;
                    nearestTree = tree;
                }
            }

            if (nearestTree != null && player.TryStartChopping(chopDuration, nearestTree.RestPosition))
            {
                nearestTree.TargetPlayer = player;
                nearestTree.ChoppingPlayer = player;
                nearestTree.LastTargetPlayerPosition = player.transform.position;
                nearestTree.ReservationIdleTime = 0f;
                nearestTree.NextLeafSoundTime = 0f;
                nearestTree.ChopElapsed = 0f;
                player.SetActivity($"砍伐樹木 ({nearestTree.GridPosition.x}, {nearestTree.GridPosition.y})");
            }
        }
    }

    private void ReleaseStalledReservations()
    {
        float chopDistanceSquared = chopDistance * chopDistance;
        foreach (TreeInstance tree in trees)
        {
            PlayerManger targetPlayer = tree.TargetPlayer;
            if (targetPlayer == null || tree.ChoppingPlayer != null)
            {
                tree.ReservationIdleTime = 0f;
                continue;
            }

            if (!targetPlayer.HasReservedTree)
            {
                tree.TargetPlayer = null;
                tree.ReservationIdleTime = 0f;
                continue;
            }

            Vector3 offset = targetPlayer.transform.position - tree.RestPosition;
            offset.y = 0f;
            Vector3 targetPlayerPosition = targetPlayer.transform.position;
            if ((targetPlayerPosition - tree.LastTargetPlayerPosition).sqrMagnitude > 0.0025f)
            {
                tree.LastTargetPlayerPosition = targetPlayerPosition;
                tree.ReservationIdleTime = 0f;
                continue;
            }

            if (targetPlayer.IsReturningToStorage || offset.sqrMagnitude <= chopDistanceSquared)
            {
                tree.ReservationIdleTime = 0f;
                continue;
            }

            tree.ReservationIdleTime += Time.deltaTime;
            if (tree.ReservationIdleTime < 1.5f)
            {
                continue;
            }

            tree.TargetPlayer = null;
            tree.ReservationIdleTime = 0f;
            targetPlayer.CancelTreeTarget();
            targetPlayer.ResetUnreachableTreeTargets();
        }
    }

    private void UpdateChoppingAnimations()
    {
        for (int index = trees.Count - 1; index >= 0; index--)
        {
            TreeInstance tree = trees[index];
            if (tree.ChoppingPlayer == null)
            {
                continue;
            }

            tree.ChopElapsed += Time.deltaTime;
            float sway = Mathf.Sin(tree.ChopElapsed * shakeFrequency) * shakeDistance;
            tree.Root.position = tree.RestPosition + tree.ShakeAxis * sway;
            if (Time.time >= tree.NextLeafSoundTime)
            {
                GameAudio.PlayLeaf();
                tree.NextLeafSoundTime = Time.time + leafSoundInterval;
            }

            if (tree.ChopElapsed >= chopDuration)
            {
                Transform choppedTree = tree.Root;
                PlayerManger choppingPlayer = tree.ChoppingPlayer;
                choppedTree.position = tree.RestPosition;
                trees.RemoveAt(index);
                NotifyPlayersTreesChanged();
                GameAudio.PlayTreeChopped();
                Destroy(choppedTree.gameObject);
                if (choppingPlayer != null)
                {
                    int woodDrop = Mathf.CeilToInt(Random.Range(2, 4) * woodDropMultiplier);
                    choppingPlayer.AddCarriedWood(woodDrop);
                    choppingPlayer.ClearReservedTree();
                }
            }
        }
    }

    public void MultiplyChopSpeed(float multiplier)
    {
        if (multiplier > 0f)
        {
            chopDuration = Mathf.Max(0.1f, chopDuration / multiplier);
        }
    }

    private void CreateWoodCounterUI()
    {
        GameObject canvasObject = new GameObject("WoodCounterCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject panel = new GameObject("WoodCounterPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        ApplyLayout(panel.GetComponent<RectTransform>(), woodPanelLayout);
        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.035f, 0.055f, 0.045f, 0.94f);
        panelImage.raycastTarget = false;

        Texture2D woodIconTexture = Resources.Load<Texture2D>("wood icon");
        if (woodIconTexture != null)
        {
            Image logIcon = CreateBlock(panel.transform, "WoodIcon", woodIconLayout, Color.white);
            logIcon.sprite = Sprite.Create(
                woodIconTexture,
                new Rect(0f, 0f, woodIconTexture.width, woodIconTexture.height),
                new Vector2(0.5f, 0.5f));
            logIcon.preserveAspect = true;
            logIcon.raycastTarget = false;
        }
        else
        {
            Image logIcon = CreateBlock(panel.transform, "WoodIcon", woodIconLayout, new Color(0.48f, 0.27f, 0.12f));
            logIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            Image woodGrain = CreateBlock(panel.transform, "WoodGrain", woodGrainLayout, new Color(0.76f, 0.52f, 0.25f));
            woodGrain.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -35f);
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        woodCountText = CreateText(panel.transform, font, "WoodCount", woodCountLayout, new Color(0.98f, 0.91f, 0.72f), FontStyle.Bold);
        if (GamePanelStyle.Apply(panelImage, rectangular: true))
        {
            GamePanelStyle.ApplyTextContrast(panel.transform);
        }
    }

    private void UpdateWoodCounter()
    {
        if (woodCountText != null)
        {
            woodCountText.text = string.Format(woodCountFormat, GameSaveData.Wood);
        }
    }

    private static Image CreateBlock(Transform parent, string objectName, UIElementSettings layout, Color color)
    {
        GameObject block = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        block.transform.SetParent(parent, false);
        ApplyLayout(block.GetComponent<RectTransform>(), layout);
        Image image = block.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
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
        text.alignment = TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static void ApplyLayout(RectTransform rect, UIElementSettings layout)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = layout.anchor;
        rect.anchoredPosition = layout.position;
        rect.sizeDelta = layout.size;
    }

    private static Vector3 GetScreenHorizontalAxis()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            return Vector3.right;
        }

        Vector3 axis = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
        return axis.sqrMagnitude > 0f ? axis : Vector3.right;
    }

}
