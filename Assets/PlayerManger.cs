using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerManger : MonoBehaviour
{
    private const int ReservedPathLookAhead = 3;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private int carryCapacity = 10;

    [Header("Appearance")]
    [SerializeField] private float bodyHeight = 0.9f;
    [SerializeField] private float bodyRadius = 0.34f;
    [SerializeField] private float headRadius = 0.24f;
    [SerializeField] private Color bodyColor = new Color(0.86f, 0.32f, 0.12f);
    [SerializeField] private Color headColor = new Color(0.96f, 0.78f, 0.55f);
    [SerializeField] private GameObject axingStickPrefab;
    [SerializeField] private Vector3 axingLocalPosition = Vector3.zero;
    [SerializeField] private Vector3 axingLocalEulerAngles = Vector3.zero;
    [SerializeField] private Vector3 axingLocalScale = Vector3.one;
    [SerializeField] private float choppingYawOffset = 0f;

    private GameManager gameManager;
    private TreeManager treeManager;
    private PlayerHouseManager playerHouseManager;
    private StorageManager storageManager;
    private Vector3 worldOffset;
    private readonly Queue<Vector3> tilePath = new Queue<Vector3>();
    private readonly List<Vector2Int> treeTargets = new List<Vector2Int>();
    private readonly HashSet<Vector2Int> unreachableTreeTargets = new HashSet<Vector2Int>();
    private Vector3 jumpStart;
    private Vector3 jumpDestination;
    private float jumpElapsed;
    private float jumpDuration;
    private bool isJumping;
    private bool isChopping;
    private float chopTimeRemaining;
    private Quaternion choppingBaseRotation;
    private bool isReturningToStorage;
    private int carriedWood;
    private float carryCapacityMultiplier = 1f;
    private float moveSpeedMultiplier = 1f;
    private Animator characterAnimator;
    private float idleAnimationWeight = 1f;
    private float walkingAnimationWeight;
    private float choppingAnimationWeight;
    private bool hasExplicitSpawnPosition;
    private bool isModelHiddenInHouse;
    private bool hasReservedTree;
    private float nextUnreachableTreeRetryTime;
    private string currentActivity;

    public bool IsMoving => isJumping || tilePath.Count > 0;
    public bool CanStartChopping => !IsMoving && !isChopping;
    public bool IsChopping => isChopping;
    public bool IsReturningToStorage => isReturningToStorage;
    public int CarriedWood => carriedWood;
    public bool HasReservedTree => hasReservedTree;
    public TreeManager WorldTreeManager => treeManager;
    public PlayerHouseManager WorldHouseManager => playerHouseManager;
    public int WorldNumber => playerHouseManager != null ? playerHouseManager.WorldNumber : 1;
    public string CurrentActivity => currentActivity;
    private int EffectiveCarryCapacity => Mathf.Max(1, Mathf.CeilToInt(carryCapacity * carryCapacityMultiplier));

    public void InitializeWorld(GameManager worldGameManager, TreeManager worldTreeManager, PlayerHouseManager worldHouseManager, StorageManager worldStorageManager, Vector3 offset, Vector2Int spawnTile)
    {
        SetWorldManagers(worldGameManager, worldTreeManager, worldHouseManager, worldStorageManager, offset);
        tilePath.Clear();
        isJumping = false;
        isChopping = false;
        isReturningToStorage = false;
        carriedWood = 0;
        hasReservedTree = false;
        unreachableTreeTargets.Clear();
        nextUnreachableTreeRetryTime = 0f;
        carryCapacityMultiplier = 1f;
        moveSpeedMultiplier = 1f;
        hasExplicitSpawnPosition = true;
        transform.position = gameManager.GetTileCenter(spawnTile.x, spawnTile.y, worldOffset);
    }

    public void SetWorldManagers(GameManager worldGameManager, TreeManager worldTreeManager, PlayerHouseManager worldHouseManager, StorageManager worldStorageManager, Vector3 offset)
    {
        bool treeManagerChanged = treeManager != worldTreeManager;
        if (treeManager != worldTreeManager)
        {
            if (treeManager != null)
            {
                treeManager.UnregisterPlayer(this);
            }
            treeManager = worldTreeManager;
        }

        if (storageManager != worldStorageManager)
        {
            if (storageManager != null)
            {
                storageManager.UnregisterPlayer(this);
            }
            storageManager = worldStorageManager;
            if (storageManager != null)
            {
                storageManager.RegisterPlayer(this);
            }
        }

        gameManager = worldGameManager;
        playerHouseManager = worldHouseManager;
        worldOffset = offset;
        if (treeManagerChanged && treeManager != null)
        {
            treeManager.RegisterPlayer(this);
        }
    }

    public bool IsTileReserved(Vector2Int tile)
    {
        if (gameManager == null)
        {
            return false;
        }

        if (isJumping && (PositionIsOnTile(jumpStart, tile) || PositionIsOnTile(jumpDestination, tile)))
        {
            return true;
        }

        if (!isJumping && PositionIsOnTile(transform.position, tile))
        {
            return true;
        }

        int reservedPathTiles = isJumping ? 1 : 0;
        foreach (Vector3 queuedTile in tilePath)
        {
            if (reservedPathTiles >= ReservedPathLookAhead)
            {
                break;
            }

            if (PositionIsOnTile(queuedTile, tile))
            {
                return true;
            }

            reservedPathTiles++;
        }

        return false;
    }

    private void Start()
    {
        gameManager = gameManager != null ? gameManager : FindAnyObjectByType<GameManager>();
        treeManager = treeManager != null ? treeManager : FindAnyObjectByType<TreeManager>();
        playerHouseManager = playerHouseManager != null ? playerHouseManager : FindAnyObjectByType<PlayerHouseManager>();
        storageManager = storageManager != null ? storageManager : FindAnyObjectByType<StorageManager>();
        if (treeManager != null)
        {
            treeManager.RegisterPlayer(this);
        }
        if (storageManager != null)
        {
            storageManager.RegisterPlayer(this);
        }

        CreatePlayerModel();

        if (!hasExplicitSpawnPosition && gameManager != null && playerHouseManager != null)
        {
            Vector2Int spawnTile = playerHouseManager.HouseTile;
            transform.position = gameManager.GetTileCenter(spawnTile.x, spawnTile.y, worldOffset);
        }
        UpdateHouseVisibility();
        SetActivity(treeManager == null ? "等待樹木管理器" : "等待樹木");
    }

    private void OnDestroy()
    {
        if (treeManager != null)
        {
            treeManager.UnregisterPlayer(this);
        }
        if (storageManager != null)
        {
            storageManager.UnregisterPlayer(this);
        }
    }

    public void SetSpawnPosition(Vector3 position)
    {
        transform.position = position;
        hasExplicitSpawnPosition = true;
        tilePath.Clear();
        isJumping = false;
        isChopping = false;
        isReturningToStorage = false;
        carriedWood = 0;
        hasReservedTree = false;
        unreachableTreeTargets.Clear();
        nextUnreachableTreeRetryTime = 0f;
    }

    public void MultiplyCarryCapacity(float multiplier)
    {
        if (multiplier > 0f)
        {
            carryCapacityMultiplier *= multiplier;
        }
    }

    public void MultiplyMoveSpeed(float multiplier)
    {
        if (multiplier > 0f)
        {
            moveSpeedMultiplier *= multiplier;
        }
    }

    private void Update()
    {
        if (GameSaveData.IsInitialTutorialPending)
        {
            return;
        }

        HandleShopModeInput();
        if (isChopping)
        {
            UpdateChopping();
            UpdateHouseVisibility();
            UpdateCharacterAnimation();
            return;
        }

        UpdateJumpMovement();
        UpdateAutomaticDestination();
        UpdateHouseVisibility();
        UpdateCharacterAnimation();
    }

    private void UpdateHouseVisibility()
    {
        bool isInsideHouse = gameManager != null && playerHouseManager != null &&
            gameManager.TryGetTileCoordinates(transform.position, worldOffset, out Vector2Int currentTile) &&
            playerHouseManager.IsHouseTile(currentTile);
        if (isInsideHouse == isModelHiddenInHouse)
        {
            return;
        }

        isModelHiddenInHouse = isInsideHouse;
        foreach (Renderer playerRenderer in GetComponentsInChildren<Renderer>(true))
        {
            playerRenderer.enabled = !isInsideHouse;
        }
    }

    public bool TryStartChopping(float duration, Vector3 targetPosition)
    {
        if (!CanStartChopping)
        {
            return false;
        }

        Vector3 chopDirection = targetPosition - transform.position;
        chopDirection.y = 0f;
        if (chopDirection.sqrMagnitude <= 0f)
        {
            return false;
        }

        float absX = Mathf.Abs(chopDirection.x);
        float absZ = Mathf.Abs(chopDirection.z);
        float diagonalTolerance = 0.15f;
        if (absX > diagonalTolerance && absZ > diagonalTolerance)
        {
            return false;
        }

        Vector3 snappedDirection;
        if (absX >= absZ)
        {
            snappedDirection = new Vector3(Mathf.Sign(chopDirection.x), 0f, 0f);
        }
        else
        {
            snappedDirection = new Vector3(0f, 0f, Mathf.Sign(chopDirection.z));
        }

        choppingBaseRotation = transform.rotation;
        transform.rotation = Quaternion.LookRotation(snappedDirection) * Quaternion.Euler(0f, choppingYawOffset, 0f);

        isChopping = true;
        chopTimeRemaining = duration;
        return true;
    }

    private void UpdateChopping()
    {
        chopTimeRemaining -= Time.deltaTime;

        if (chopTimeRemaining <= 0f)
        {
            transform.rotation = choppingBaseRotation;
            isChopping = false;
        }
    }

    private void HandleShopModeInput()
    {
        if (Keyboard.current == null || !Keyboard.current.gKey.wasPressedThisFrame)
        {
            return;
        }

        if (carriedWood <= 0)
        {
            return;
        }

        isReturningToStorage = !isReturningToStorage;
        tilePath.Clear();
        if (isReturningToStorage)
        {
            ReleaseTreeReservation();
        }
    }

    private void UpdateAutomaticDestination()
    {
        if (IsMoving)
        {
            return;
        }

        if (gameManager == null)
        {
            SetActivity("等待地圖管理器");
            return;
        }

        if (!gameManager.TryGetTileCoordinates(transform.position, worldOffset, out Vector2Int currentTile))
        {
            SetActivity("目前位置不在地圖格上");
            return;
        }

        if (carriedWood > 0 && carriedWood >= Mathf.Max(1, EffectiveCarryCapacity - 3))
        {
            isReturningToStorage = true;
            ReleaseTreeReservation();
        }

        if (isReturningToStorage)
        {
            ReleaseTreeReservation();
            if (storageManager == null)
            {
                SetActivity("找不到所屬倉庫");
                return;
            }

            Vector2Int storageTile = storageManager.StorageTile;
            SetActivity($"前往倉庫 ({storageTile.x}, {storageTile.y})，背包 {carriedWood}/{EffectiveCarryCapacity}");
            if (!QueuePathToTile(gameManager.GetTileCenter(storageTile.x, storageTile.y, worldOffset)))
            {
                SetActivity("找不到前往倉庫的路徑");
            }
            return;
        }

        if (treeManager == null)
        {
            SetActivity("等待所屬樹木管理器");
            return;
        }

        if (unreachableTreeTargets.Count > 0 && Time.time >= nextUnreachableTreeRetryTime)
        {
            unreachableTreeTargets.Clear();
        }

        treeManager.GetTreeTiles(treeTargets, this);
        if (treeTargets.Count == 0)
        {
            ReleaseTreeReservation();
            SetActivity("等待樹木生長");
            return;
        }

        List<Vector2Int> shortestPath = null;
        Vector2Int targetTreeTile = default;
        List<Vector2Int> unreachableTargets = new List<Vector2Int>();
        foreach (Vector2Int treeTile in treeTargets)
        {
            if (unreachableTreeTargets.Contains(treeTile))
            {
                continue;
            }

            List<Vector2Int> path = FindPathToClickedTile(currentTile, treeTile);
            if (path == null)
            {
                unreachableTargets.Add(treeTile);
                continue;
            }

            if (shortestPath == null || path.Count < shortestPath.Count)
            {
                shortestPath = path;
                targetTreeTile = treeTile;
            }
        }

        foreach (Vector2Int unreachableTarget in unreachableTargets)
        {
            unreachableTreeTargets.Add(unreachableTarget);
        }
        if (unreachableTargets.Count > 0)
        {
            nextUnreachableTreeRetryTime = Time.time + 0.75f;
        }

        if (shortestPath == null)
        {
            ReleaseTreeReservation();
            SetActivity($"沒有可達樹木（已檢查 {treeTargets.Count} 棵）");
            return;
        }

        if (!treeManager.TryReserveTree(targetTreeTile, this))
        {
            SetActivity($"等待樹木 ({targetTreeTile.x}, {targetTreeTile.y}) 解除預約");
            return;
        }

        hasReservedTree = true;
        SetActivity($"前往樹木 ({targetTreeTile.x}, {targetTreeTile.y})");
        for (int index = 1; index < shortestPath.Count; index++)
        {
            Vector2Int tile = shortestPath[index];
            tilePath.Enqueue(gameManager.GetTileCenter(tile.x, tile.y, worldOffset));
        }
    }

    private bool PositionIsOnTile(Vector3 position, Vector2Int tile)
    {
        return gameManager.TryGetTileCoordinates(position, worldOffset, out Vector2Int positionTile) && positionTile == tile;
    }

    private bool QueuePathToTile(Vector3 destination)
    {
        tilePath.Clear();

        Vector3 currentPosition = isJumping ? jumpDestination : transform.position;
        if (!gameManager.TryGetTileCoordinates(currentPosition, worldOffset, out Vector2Int start))
        {
            return false;
        }

        if (!gameManager.TryGetTileCoordinates(destination, worldOffset, out Vector2Int clickedTile))
        {
            return false;
        }

        List<Vector2Int> path = FindPathToClickedTile(start, clickedTile);
        if (path == null)
        {
            return false;
        }

        for (int index = 1; index < path.Count; index++)
        {
            Vector2Int tile = path[index];
            tilePath.Enqueue(gameManager.GetTileCenter(tile.x, tile.y, worldOffset));
        }

        return true;
    }

    private List<Vector2Int> FindPathToClickedTile(Vector2Int start, Vector2Int clickedTile)
    {
        if (!IsBlocked(clickedTile))
        {
            return FindPath(start, clickedTile);
        }

        List<Vector2Int> shortestPath = null;
        Vector2Int[] directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        foreach (Vector2Int direction in directions)
        {
            Vector2Int adjacentTile = clickedTile + direction;
            if (!gameManager.IsInsideGrid(adjacentTile) || IsBlocked(adjacentTile))
            {
                continue;
            }

            List<Vector2Int> path = FindPath(start, adjacentTile);
            if (path != null && (shortestPath == null || path.Count < shortestPath.Count))
            {
                shortestPath = path;
            }
        }

        return shortestPath;
    }

    private List<Vector2Int> FindPath(Vector2Int start, Vector2Int target)
    {
        if (!gameManager.IsInsideGrid(target) || IsBlocked(target))
        {
            return null;
        }

        Queue<Vector2Int> frontier = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        Vector2Int[] directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        frontier.Enqueue(start);
        cameFrom[start] = start;

        while (frontier.Count > 0)
        {
            Vector2Int current = frontier.Dequeue();
            if (current == target)
            {
                break;
            }

            foreach (Vector2Int direction in directions)
            {
                Vector2Int next = current + direction;
                if (!gameManager.IsInsideGrid(next) || cameFrom.ContainsKey(next) || IsBlocked(next))
                {
                    continue;
                }

                cameFrom[next] = current;
                frontier.Enqueue(next);
            }
        }

        if (!cameFrom.ContainsKey(target))
        {
            return null;
        }

        List<Vector2Int> path = new List<Vector2Int>();
        Vector2Int step = target;
        while (step != start)
        {
            path.Add(step);
            step = cameFrom[step];
        }
        path.Add(start);
        path.Reverse();
        return path;
    }

    private bool IsBlocked(Vector2Int tile)
    {
        return (treeManager != null && treeManager.IsTileBlocked(tile)) ||
               (treeManager != null && treeManager.IsTileReservedByOtherPlayer(tile, this)) ||
               (playerHouseManager != null && playerHouseManager.IsHouseTile(tile)) ||
               (storageManager != null && storageManager.IsStorageTile(tile));
    }

    public int AddCarriedWood(int amount)
    {
        if (amount <= 0)
        {
            return 0;
        }

        int added = Mathf.Min(amount, Mathf.Max(0, EffectiveCarryCapacity - carriedWood));
        carriedWood += added;
        SetActivity($"取得木頭 {added}，背包 {carriedWood}/{EffectiveCarryCapacity}");
        if (carriedWood >= Mathf.Max(1, EffectiveCarryCapacity - 3))
        {
            isReturningToStorage = true;
            tilePath.Clear();
            ReleaseTreeReservation();
        }

        return added;
    }

    public int TakeCarriedWood()
    {
        int amount = carriedWood;
        carriedWood = 0;
        return amount;
    }

    public void CompleteStorageDelivery(int deliveredAmount, Vector2Int moveAsideTile)
    {
        carriedWood = 0;
        isReturningToStorage = false;
        tilePath.Clear();
        if (gameManager != null && QueuePathToTile(gameManager.GetTileCenter(moveAsideTile.x, moveAsideTile.y, worldOffset)))
        {
            SetActivity($"完成入庫 {deliveredAmount}，前往避讓位置 ({moveAsideTile.x}, {moveAsideTile.y})");
            return;
        }

        SetActivity($"完成入庫 {deliveredAmount}，重新尋找樹木");
    }

    public void ClearReservedTree()
    {
        hasReservedTree = false;
    }

    public void ResetUnreachableTreeTargets()
    {
        unreachableTreeTargets.Clear();
        nextUnreachableTreeRetryTime = 0f;
    }

    public void CancelTreeTarget()
    {
        ReleaseTreeReservation();
        tilePath.Clear();
    }

    public void SetActivity(string activity)
    {
        if (currentActivity == activity)
        {
            return;
        }

        currentActivity = activity;
        int worldNumber = playerHouseManager != null ? playerHouseManager.WorldNumber : 1;
        Debug.Log($"[玩家狀態] {name}｜世界 {worldNumber}｜{activity}", this);
    }

    private void ReleaseTreeReservation()
    {
        if (!hasReservedTree)
        {
            return;
        }

        if (treeManager != null)
        {
            treeManager.ReleaseTreeReservation(this);
        }

        hasReservedTree = false;
    }

    private void UpdateJumpMovement()
    {
        if (!isJumping)
        {
            if (tilePath.Count == 0)
            {
                return;
            }

            jumpStart = transform.position;
            jumpDestination = tilePath.Dequeue();
            jumpElapsed = 0f;
            jumpDuration = gameManager.TileSize / Mathf.Max(moveSpeed * moveSpeedMultiplier, 0.01f);
            isJumping = true;

            Vector3 direction = jumpDestination - jumpStart;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }

        jumpElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(jumpElapsed / jumpDuration);
        Vector3 position = Vector3.Lerp(jumpStart, jumpDestination, progress);
        transform.position = position;

        if (progress >= 1f)
        {
            transform.position = jumpDestination;
            isJumping = false;
        }
    }

    private void CreatePlayerModel()
    {
        Transform axing = transform.Find("AxingStickCharacter");
        if (axing == null)
        {
            GameObject prefab = axingStickPrefab;
            if (prefab == null)
            {
                prefab = Resources.Load<GameObject>("StickModel/axing_stick 2");
            }

            if (prefab != null)
            {
                GameObject axingObject = Instantiate(prefab, transform, false);
                axingObject.name = "AxingStickCharacter";
                axingObject.transform.localPosition = axingLocalPosition;
                axingObject.transform.localEulerAngles = axingLocalEulerAngles;
                axingObject.transform.localScale = axingLocalScale;
                axing = axingObject.transform;
            }
        }

        if (axing != null)
        {
            DestroyOldFallbackModels();
            SetupCharacterAnimation(axing.gameObject);
            EnsureVisibleAxe(axing);
            return;
        }

        CreateFallbackModel();
    }

    private void EnsureVisibleAxe(Transform axing)
    {
        foreach (Transform child in axing.GetComponentsInChildren<Transform>(true))
        {
            if (child == null || child == axing)
            {
                continue;
            }

            if (child.name.Contains("Axe_v1") || child.name.Contains("Missing Prefab"))
            {
                DestroyImmediate(child.gameObject);
            }
        }

        Transform rightHand = axing.Find("Root/Hips/Spine/Spine1/Spine2/RightShoulder/RightArm/RightForeArm/RightHand") ??
            axing.Find("RightHand");

        if (rightHand == null)
        {
            foreach (Transform child in axing.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "RightHand")
                {
                    rightHand = child;
                    break;
                }
            }
        }

        if (rightHand == null)
        {
            Debug.LogWarning("Axing right hand could not be found; axe will not be attached.", this);
            return;
        }

        if (rightHand.Find("Axe_v1_Visible") != null)
        {
            return;
        }

        GameObject axePrefab = Resources.Load<GameObject>("StickModel/Axe_v1");
        if (axePrefab == null)
        {
            Debug.LogWarning("Visible Axe_v1 asset could not be loaded.", this);
            return;
        }

        GameObject visibleAxe = Instantiate(axePrefab, rightHand, false);
        visibleAxe.name = "Axe_v1_Visible";
        visibleAxe.transform.localPosition = new Vector3(-0.02241192f, 0.02f, 0.0008436713f);
        visibleAxe.transform.localRotation = new Quaternion(0.54881495f, -0.48060298f, 0.49154294f, 0.47561383f);
        visibleAxe.transform.localScale = Vector3.one;
    }

    private void DestroyOldFallbackModels()
    {
        Transform oldCone = transform.Find("ConeBody");
        if (oldCone != null)
        {
            Destroy(oldCone.gameObject);
        }
        Transform oldHead = transform.Find("RoundHead");
        if (oldHead != null)
        {
            Destroy(oldHead.gameObject);
        }
        Transform kayKit = transform.Find("KayKitCharacter");
        if (kayKit != null)
        {
            Destroy(kayKit.gameObject);
        }
    }

    private void CreateFallbackModel()
    {
        if (transform.Find("ConeBody") != null)
        {
            return;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        GameObject body = new GameObject("ConeBody");
        body.transform.SetParent(transform, false);
        body.AddComponent<MeshFilter>().sharedMesh = CreateConeMesh(bodyRadius, bodyHeight, 24);
        body.AddComponent<MeshRenderer>().sharedMaterial = CreateMaterial(shader, bodyColor);

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "RoundHead";
        head.transform.SetParent(transform, false);
        head.transform.localPosition = new Vector3(0f, bodyHeight + headRadius * 0.65f, 0f);
        head.transform.localScale = Vector3.one * (headRadius * 2f);
        Destroy(head.GetComponent<Collider>());
        head.GetComponent<Renderer>().sharedMaterial = CreateMaterial(shader, headColor);
    }

    private void ScaleCharacterToPlayer(GameObject character)
    {
        Renderer[] renderers = character.GetComponentsInChildren<Renderer>(true);
        if (!TryGetCharacterBounds(renderers, out Bounds bounds) || bounds.size.y <= 0f)
        {
            return;
        }

        float targetHeight = Mathf.Max(0.1f, bodyHeight + headRadius * 2f);
        character.transform.localScale = Vector3.one * (targetHeight / bounds.size.y);
        if (TryGetCharacterBounds(renderers, out bounds))
        {
            Vector3 position = character.transform.position;
            position.y += transform.position.y - bounds.min.y;
            character.transform.position = position;
        }
    }

    private static bool TryGetCharacterBounds(Renderer[] renderers, out Bounds bounds)
    {
        bounds = default;
        bool hasBounds = false;
        foreach (Renderer characterRenderer in renderers)
        {
            if (characterRenderer == null)
            {
                continue;
            }

            if (hasBounds)
            {
                bounds.Encapsulate(characterRenderer.bounds);
            }
            else
            {
                bounds = characterRenderer.bounds;
                hasBounds = true;
            }
        }
        return hasBounds;
    }

    private static void ConvertCharacterMaterials(Renderer[] renderers)
    {
        Shader urpShader = Shader.Find("Universal Render Pipeline/Lit");
        if (urpShader == null)
        {
            return;
        }

        foreach (Renderer characterRenderer in renderers)
        {
            Material[] materials = characterRenderer.sharedMaterials;
            bool changed = false;
            for (int index = 0; index < materials.Length; index++)
            {
                Material source = materials[index];
                if (source == null || source.shader == urpShader)
                {
                    continue;
                }

                Material converted = new Material(urpShader);
                if (source.HasProperty("_MainTex"))
                {
                    converted.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
                }
                if (source.HasProperty("_Color"))
                {
                    converted.SetColor("_BaseColor", source.GetColor("_Color"));
                }
                materials[index] = converted;
                changed = true;
            }

            if (changed)
            {
                characterRenderer.sharedMaterials = materials;
            }
        }
    }

    private void SetupCharacterAnimation(GameObject character)
    {
        characterAnimator = character.GetComponent<Animator>();
        if (characterAnimator == null)
        {
            characterAnimator = character.GetComponentInChildren<Animator>();
        }

        if (characterAnimator == null)
        {
            Debug.LogWarning("Axing Stick animator could not be found.", this);
            return;
        }

        characterAnimator.applyRootMotion = false;
        UpdateCharacterAnimation();
    }

    private void UpdateCharacterAnimation()
    {
        if (characterAnimator == null)
        {
            return;
        }

        int targetStatus;
        if (isChopping)
        {
            targetStatus = 2;
        }
        else if (IsMoving)
        {
            targetStatus = 1;
        }
        else
        {
            targetStatus = 0;
        }

        if (HasIntegerParameter(characterAnimator, "status"))
        {
            characterAnimator.SetInteger("status", targetStatus);
        }
    }

    private static bool HasIntegerParameter(Animator animator, string parameterName)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == parameterName && parameter.type == AnimatorControllerParameterType.Int)
            {
                return true;
            }
        }
        return false;
    }

    private static Material CreateMaterial(Shader shader, Color color)
    {
        Material material = new Material(shader)
        {
            color = color
        };
        material.SetFloat("_Smoothness", 0.2f);
        return material;
    }

    private static Mesh CreateConeMesh(float radius, float height, int segments)
    {
        Vector3[] vertices = new Vector3[segments + 2];
        int[] triangles = new int[segments * 6];
        vertices[0] = new Vector3(0f, height, 0f);
        vertices[1] = Vector3.zero;

        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            vertices[i + 2] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        int triangleIndex = 0;
        for (int i = 0; i < segments; i++)
        {
            int current = i + 2;
            int next = (i + 1) % segments + 2;
            triangles[triangleIndex++] = 0;
            triangles[triangleIndex++] = next;
            triangles[triangleIndex++] = current;
            triangles[triangleIndex++] = 1;
            triangles[triangleIndex++] = current;
            triangles[triangleIndex++] = next;
        }

        Mesh mesh = new Mesh
        {
            name = "PlayerCone"
        };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
