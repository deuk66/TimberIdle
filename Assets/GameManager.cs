using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[System.Serializable]
public class UIElementSettings
{
    public Vector2 anchor = new Vector2(0.5f, 0.5f);
    public Vector2 position;
    public Vector2 size = new Vector2(300f, 60f);
    [TextArea] public string content;
    public int fontSize = 24;
}

internal static class GamePanelController
{
    private static GameObject currentPanel;
    private static System.Action onClose;

    public static void Show(GameObject panel, System.Action closeAction = null)
    {
        if (currentPanel == panel && panel.activeSelf)
        {
            return;
        }

        if (currentPanel != null)
        {
            Hide(currentPanel);
        }
        currentPanel = panel;
        onClose = closeAction;
        panel.SetActive(true);
    }

    public static void Hide(GameObject panel)
    {
        if (panel == null)
        {
            return;
        }

        System.Action closeAction = null;
        if (currentPanel == panel)
        {
            currentPanel = null;
            closeAction = onClose;
            onClose = null;
        }
        panel.SetActive(false);
        if (closeAction != null)
        {
            closeAction();
        }
    }
}

internal static class GamePanelStyle
{
    private static Sprite panelSprite;
    private static Sprite darkPanelSprite;
    private static Sprite rectangularPanelSprite;
    private static Sprite rectangularDarkPanelSprite;

    public static bool Apply(Image image, bool dark = false, bool rectangular = false, Texture2D textureOverride = null)
    {
        Sprite sprite = textureOverride != null
            ? null
            : rectangular
                ? (dark ? rectangularDarkPanelSprite : rectangularPanelSprite)
                : (dark ? darkPanelSprite : panelSprite);
        if (sprite == null)
        {
            string resourceName = dark ? "paneldarkui" : "panelui";
            Texture2D texture = textureOverride != null ? textureOverride : Resources.Load<Texture2D>(resourceName);
            if (texture == null)
            {
                Debug.LogError($"Could not load Assets/Resources/{resourceName}.png.", image);
                return false;
            }

            Rect rect = rectangular
                ? new Rect(texture.width * 0.15f, texture.height * 0.1f, texture.width * 0.7f, texture.height * 0.8f)
                : dark
                ? new Rect(texture.width * 71f / 3600f, texture.height * 38f / 1600f,
                    texture.width * 3458f / 3600f, texture.height * 1523f / 1600f)
                : new Rect(texture.width * 78f / 3600f, texture.height * 63f / 1600f,
                    texture.width * 3444f / 3600f, texture.height * 1473f / 1600f);
            Vector4 border = rectangular
                ? Vector4.zero
                : new Vector4(rect.width * 0.11f, rect.height * 0.2f, rect.width * 0.11f, rect.height * 0.2f);
            sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            if (textureOverride == null)
            {
                if (rectangular && dark)
                {
                    rectangularDarkPanelSprite = sprite;
                }
                else if (rectangular)
                {
                    rectangularPanelSprite = sprite;
                }
                else if (dark)
                {
                    darkPanelSprite = sprite;
                }
                else
                {
                    panelSprite = sprite;
                }
            }
        }

        image.sprite = sprite;
        image.type = rectangular ? Image.Type.Simple : Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 4f;
        image.color = Color.white;
        return true;
    }

    public static void ApplyTextContrast(Transform panel)
    {
        foreach (Text text in panel.GetComponentsInChildren<Text>(true))
        {
            if (text.GetComponentInParent<Button>() == null)
            {
                text.color = new Color(0.18f, 0.10f, 0.04f);
            }
        }
    }
}

public class GameManager : MonoBehaviour
{
    [Header("Floor")]
    [SerializeField] private int floorWidth = 30;
    [SerializeField] private int floorDepth = 15;
    [SerializeField] private float tileSize = 1f;// Size of each floor tile
    [SerializeField] private float tileGap = 0.0f;// Gap between floor tiles
    [SerializeField] private float tileThickness = 0.7f;
    [SerializeField] private Texture2D grassTopTexture;
    [SerializeField] private Texture2D dirtSideTexture;
    [SerializeField] private Texture2D[] dirtSideTextureVariants = new Texture2D[0];
    [SerializeField] private float cameraOrthographicSize = 4.4f;
    [SerializeField] private float cameraMoveSpeed = 10f;

    [Header("Look")]
    [SerializeField] private Color tileColorA = new Color(0.30f, 0.25f, 0.18f);
    [SerializeField] private Color tileColorB = new Color(0.38f, 0.31f, 0.21f);
    [SerializeField] private Color baseColor = new Color(0.08f, 0.07f, 0.06f);

    [Header("Tile Textures")]
    [SerializeField] private Texture2D frontTexture;
    [SerializeField] private Texture2D backTexture;
    [SerializeField] private Texture2D leftTexture;
    [SerializeField] private Texture2D rightTexture;
    [SerializeField] private Texture2D topTexture;

    private Transform floorRoot;
    private Material[] tileMaterialsA;
    private Material[] tileMaterialsB;
    private Material[] dirtSideVariantMaterials;
    private Material baseMaterial;
    private Mesh tileMesh;
    private Camera gameCamera;
    private Light worldLight;
    private Vector3 cameraTarget;
    private Vector3 cameraOffset;
    private GameManager2 mapTwoManager;
    private float currentWorldCenterX;
    private Coroutine cameraPanRoutine;
    private bool mapTwoUnlocked;
    private bool isViewingMapTwo;
    private bool isCameraPanning;

    public float TileSize => tileSize;
    public int FloorWidth => floorWidth;
    public int FloorDepth => floorDepth;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateRuntimeGameManager()
    {
        if (SceneManager.GetActiveScene().name != "GameScene")
        {
            return;
        }

        if (FindAnyObjectByType<GameManager>() != null)
        {
            return;
        }

        new GameObject("GameManager").AddComponent<GameManager>();
    }

    private void Start()
    {
        BindFirstWorldPlayer();
        CreateMaterials();
        CreateFloor();
        mapTwoManager = GetComponent<GameManager2>();
        if (mapTwoManager != null)
        {
            mapTwoManager.CreateMapCopy(floorRoot);
        }
        SetupCamera();
        SetupLighting();
    }

    private void BindFirstWorldPlayer()
    {
        PlayerManger player = GameObject.Find("Player_World1_1")?.GetComponent<PlayerManger>();
        TreeManager treeManager = GameObject.Find("TreeManager")?.GetComponent<TreeManager>();
        PlayerHouseManager houseManager = GameObject.Find("PlayerHouse")?.GetComponent<PlayerHouseManager>();
        StorageManager storageManager = GameObject.Find("Storage")?.GetComponent<StorageManager>();
        if (treeManager != null && houseManager != null && storageManager != null)
        {
            houseManager.InitializeWorld(this, treeManager, storageManager, Vector3.zero, 1);
            storageManager.InitializeWorld(this, treeManager, Vector3.zero, 1);
        }

        if (player != null && treeManager != null && houseManager != null && storageManager != null)
        {
            player.SetWorldManagers(this, treeManager, houseManager, storageManager, Vector3.zero);
        }
    }

    private void Update()
    {
        if (GameSaveData.IsInitialTutorialPending || gameCamera == null)
        {
            return;
        }

        if (isCameraPanning)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        Vector3 cameraForward = Vector3.ProjectOnPlane(gameCamera.transform.forward, Vector3.up).normalized;
        Vector3 cameraRight = Vector3.ProjectOnPlane(gameCamera.transform.right, Vector3.up).normalized;
        Vector3 movement = Vector3.zero;
        if (keyboard.wKey.isPressed)
        {
            movement += cameraForward;
        }
        if (keyboard.sKey.isPressed)
        {
            movement -= cameraForward;
        }
        if (keyboard.aKey.isPressed)
        {
            movement -= cameraRight;
        }
        if (keyboard.dKey.isPressed)
        {
            movement += cameraRight;
        }

        if (movement.sqrMagnitude == 0f)
        {
            return;
        }

        movement.Normalize();
        cameraTarget += movement * cameraMoveSpeed * Time.deltaTime;
        float horizontalLimit = Mathf.Max(0f, floorWidth * tileSize * 0.5f - 2f);
        float verticalLimit = Mathf.Max(0f, floorDepth * tileSize * 0.5f - 2f);
        cameraTarget.x = Mathf.Clamp(cameraTarget.x, currentWorldCenterX - horizontalLimit, currentWorldCenterX + horizontalLimit);
        cameraTarget.z = Mathf.Clamp(cameraTarget.z, -verticalLimit, verticalLimit);
        gameCamera.transform.position = cameraTarget + cameraOffset;
        gameCamera.transform.LookAt(cameraTarget);
    }

    public void SetMapTwoUnlocked(bool unlocked)
    {
        mapTwoUnlocked = unlocked;
    }

    public void PanCameraToMap(bool mapTwo)
    {
        PanCameraToWorld(mapTwo && mapTwoManager != null ? mapTwoManager.MapTwoCenterX : 0f);
    }

    public void PanCameraToWorld(float worldCenterX)
    {
        if (gameCamera == null)
        {
            return;
        }

        currentWorldCenterX = worldCenterX;
        if (cameraPanRoutine != null)
        {
            StopCoroutine(cameraPanRoutine);
        }

        cameraPanRoutine = StartCoroutine(PanCameraRoutine(worldCenterX));
    }

    private IEnumerator PanCameraRoutine(float targetX)
    {
        isCameraPanning = true;
        Vector3 startTarget = cameraTarget;
        Vector3 endTarget = new Vector3(targetX, cameraTarget.y, cameraTarget.z);
        const float panDuration = 0.8f;
        float elapsed = 0f;

        while (elapsed < panDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / panDuration));
            cameraTarget = Vector3.Lerp(startTarget, endTarget, progress);
            gameCamera.transform.position = cameraTarget + cameraOffset;
            gameCamera.transform.LookAt(cameraTarget);
            yield return null;
        }

        cameraTarget = endTarget;
        gameCamera.transform.position = cameraTarget + cameraOffset;
        gameCamera.transform.LookAt(cameraTarget);
        cameraPanRoutine = null;
        isCameraPanning = false;
    }

    public bool TryGetTileCenter(Vector3 worldPoint, out Vector3 tileCenter)
    {
        tileCenter = Vector3.zero;
        if (!TryGetTileCoordinates(worldPoint, out Vector2Int tileCoordinates))
        {
            return false;
        }

        tileCenter = GetTileCenter(tileCoordinates.x, tileCoordinates.y);
        return true;
    }

    public bool TryGetTileCoordinates(Vector3 worldPoint, out Vector2Int tileCoordinates)
    {
        return TryGetTileCoordinates(worldPoint, Vector3.zero, out tileCoordinates);
    }

    public bool TryGetTileCoordinates(Vector3 worldPoint, Vector3 worldOffset, out Vector2Int tileCoordinates)
    {
        tileCoordinates = default;
        float worldWidth = floorWidth * tileSize;
        float worldDepth = floorDepth * tileSize;
        Vector3 localPoint = worldPoint - worldOffset;
        float localX = localPoint.x + worldWidth * 0.5f;
        float localZ = localPoint.z + worldDepth * 0.5f;

        if (localX < 0f || localZ < 0f || localX >= worldWidth || localZ >= worldDepth)
        {
            return false;
        }

        tileCoordinates = new Vector2Int(Mathf.FloorToInt(localX / tileSize), Mathf.FloorToInt(localZ / tileSize));
        return true;
    }

    public bool IsInsideGrid(Vector2Int tileCoordinates)
    {
        return tileCoordinates.x >= 0 && tileCoordinates.x < floorWidth &&
               tileCoordinates.y >= 0 && tileCoordinates.y < floorDepth;
    }

    public Vector3 GetTileCenter(int tileX, int tileZ)
    {
        return GetTileCenter(tileX, tileZ, Vector3.zero);
    }

    public Vector3 GetTileCenter(int tileX, int tileZ, Vector3 worldOffset)
    {
        return new Vector3(
            (tileX + 0.5f) * tileSize - floorWidth * tileSize * 0.5f + worldOffset.x,
            0f,
            (tileZ + 0.5f) * tileSize - floorDepth * tileSize * 0.5f + worldOffset.z);
    }

    private void CreateMaterials()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        tileMaterialsA = CreateTileMaterials(shader, tileColorA);
        tileMaterialsB = CreateTileMaterials(shader, tileColorB);
        dirtSideVariantMaterials = CreateVariantMaterials(shader, dirtSideTextureVariants);
        baseMaterial = CreateMaterial(shader, baseColor);
        tileMesh = CreateTileMesh();
    }

    private static Material[] CreateVariantMaterials(Shader shader, Texture2D[] textures)
    {
        List<Material> materials = new List<Material>();
        if (textures != null)
        {
            foreach (Texture2D texture in textures)
            {
                if (texture == null)
                {
                    continue;
                }

                Material material = CreateMaterial(shader, Color.white);
                material.mainTexture = texture;
                materials.Add(material);
            }
        }

        return materials.ToArray();
    }

    private Material[] CreateTileMaterials(Shader shader, Color color)
    {
        Texture2D[] textures =
        {
            dirtSideTexture != null ? dirtSideTexture : backTexture,
            dirtSideTexture != null ? dirtSideTexture : frontTexture,
            dirtSideTexture != null ? dirtSideTexture : leftTexture,
            dirtSideTexture != null ? dirtSideTexture : rightTexture,
            grassTopTexture != null ? grassTopTexture : topTexture,
            null
        };
        Material[] materials = new Material[textures.Length];
        for (int face = 0; face < textures.Length; face++)
        {
            materials[face] = CreateMaterial(shader, textures[face] == null ? color : Color.white);
            if (textures[face] != null)
            {
                materials[face].mainTexture = textures[face];
            }
        }

        return materials;
    }

    private static Material CreateMaterial(Shader shader, Color color)
    {
        Material material = new Material(shader)
        {
            color = color
        };
        material.SetFloat("_Smoothness", 0.15f);
        return material;
    }

    private void CreateFloor()
    {
        floorRoot = new GameObject("MiningFloor").transform;
        floorRoot.SetParent(transform);

        float width = floorWidth * tileSize;
        float depth = floorDepth * tileSize;
        CreateBase(width, depth);

        for (int x = 0; x < floorWidth; x++)
        {
            for (int z = 0; z < floorDepth; z++)
            {
                CreateTile(x, z, width, depth);
            }
        }

    }

    private void CreateBase(float width, float depth)
    {
        GameObject baseObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseObject.name = "FloorBase";
        baseObject.transform.SetParent(floorRoot);
        baseObject.transform.position = new Vector3(0f, -tileThickness - 0.16f, 0f);
        baseObject.transform.localScale = new Vector3(width + 0.36f, 0.32f, depth + 0.36f);
        Renderer baseRenderer = baseObject.GetComponent<Renderer>();
        baseRenderer.sharedMaterial = baseMaterial;
        baseRenderer.enabled = false;
    }

    private void CreateTile(int x, int z, float width, float depth)
    {
        GameObject tileObject = new GameObject($"Tile_{x}_{z}", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
        tileObject.transform.SetParent(floorRoot);
        tileObject.transform.position = new Vector3(
            (x + 0.5f) * tileSize - width * 0.5f,
            -tileThickness * 0.5f,
            (z + 0.5f) * tileSize - depth * 0.5f);
        tileObject.transform.localScale = new Vector3(tileSize - tileGap, tileThickness, tileSize - tileGap);
        tileObject.GetComponent<MeshFilter>().sharedMesh = tileMesh;
        Material[] tileMaterials = (Material[])(((x + z) % 2 == 0 ? tileMaterialsA : tileMaterialsB).Clone());
        Material dirtMaterial = PickRandomVariant(dirtSideVariantMaterials, tileMaterials[0]);
        tileMaterials[0] = dirtMaterial;
        tileMaterials[1] = dirtMaterial;
        tileMaterials[2] = dirtMaterial;
        tileMaterials[3] = dirtMaterial;
        tileObject.GetComponent<MeshRenderer>().sharedMaterials = tileMaterials;
    }

    private static Material PickRandomVariant(Material[] variants, Material fallback)
    {
        return variants.Length == 0 ? fallback : variants[Random.Range(0, variants.Length)];
    }

    private static Mesh CreateTileMesh()
    {
        Vector3[] vertices =
        {
            new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f),
            new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f),
            new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, -0.5f),
            new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f),
            new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, -0.5f),
            new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, 0.5f), new Vector3(-0.5f, -0.5f, 0.5f)
        };
        Vector2[] faceUvs =
        {
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f)
        };
        Vector2[] uvs = new Vector2[24];
        for (int face = 0; face < 6; face++)
        {
            for (int vertex = 0; vertex < 4; vertex++)
            {
                uvs[face * 4 + vertex] = faceUvs[vertex];
            }
        }

        Mesh mesh = new Mesh { name = "TexturedFloorTile" };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.subMeshCount = 6;
        for (int face = 0; face < 6; face++)
        {
            int start = face * 4;
            mesh.SetTriangles(new[] { start, start + 1, start + 2, start, start + 2, start + 3 }, face);
        }
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void SetupCamera()
    {
        gameCamera = Camera.main;
        if (gameCamera == null)
        {
            return;
        }

        if (gameCamera.GetComponent<PhysicsRaycaster>() == null)
        {
            gameCamera.gameObject.AddComponent<PhysicsRaycaster>();
        }

        gameCamera.orthographic = true;
        gameCamera.orthographicSize = cameraOrthographicSize;
        cameraTarget = new Vector3(0f, -0.7f, 0f);
        gameCamera.transform.position = new Vector3(10f, 12f, -10f);
        cameraOffset = gameCamera.transform.position - cameraTarget;
        gameCamera.transform.LookAt(cameraTarget);
        gameCamera.backgroundColor = new Color(0.055f, 0.07f, 0.08f);
        gameCamera.clearFlags = CameraClearFlags.SolidColor;
        SetupSkyBackground();
    }

    private void SetupSkyBackground()
    {
        Texture2D skyTexture = Resources.Load<Texture2D>("sky3");
        if (skyTexture == null)
        {
            Debug.LogWarning("Could not load Assets/Resources/sky3.jpg.");
            return;
        }

        Sprite skySprite = Sprite.Create(
            skyTexture,
            new Rect(0f, 0f, skyTexture.width, skyTexture.height),
            new Vector2(0.5f, 0.5f),
            100f);
        GameObject background = new GameObject("SkyBackground");
        background.transform.SetParent(gameCamera.transform, false);
        background.transform.localPosition = new Vector3(0f, 0f, 100f);

        SpriteRenderer spriteRenderer = background.AddComponent<SpriteRenderer>();
        spriteRenderer.sortingOrder = -10000;
        SetSkyBackground(spriteRenderer, skySprite);

        Texture2D nightTexture = Resources.Load<Texture2D>("night");
        if (nightTexture == null)
        {
            Debug.LogWarning("Could not load Assets/Resources/night.jpg.");
            return;
        }

        Sprite nightSprite = Sprite.Create(
            nightTexture,
            new Rect(0f, 0f, nightTexture.width, nightTexture.height),
            new Vector2(0.5f, 0.5f),
            100f);
        GameObject nightBackground = new GameObject("NightBackground");
        nightBackground.transform.SetParent(gameCamera.transform, false);
        nightBackground.transform.localPosition = background.transform.localPosition;
        SpriteRenderer nightRenderer = nightBackground.AddComponent<SpriteRenderer>();
        nightRenderer.sortingOrder = -9999;
        nightRenderer.color = new Color(1f, 1f, 1f, 0f);
        SetSkyBackground(nightRenderer, nightSprite);

        StartCoroutine(CycleSkyBackground(spriteRenderer, nightRenderer));
    }

    private IEnumerator CycleSkyBackground(SpriteRenderer dayRenderer, SpriteRenderer nightRenderer)
    {
        const float intervalDuration = 90f;
        const float transitionDuration = 12f;
        WaitForSeconds firstInterval = new WaitForSeconds(intervalDuration);
        WaitForSeconds remainingInterval = new WaitForSeconds(intervalDuration - transitionDuration);
        bool isNight = false;
        yield return firstInterval;

        while (dayRenderer != null && nightRenderer != null && gameCamera != null)
        {
            float startNightAmount = isNight ? 1f : 0f;
            isNight = !isNight;
            float targetNightAmount = isNight ? 1f : 0f;
            float elapsed = 0f;

            while (elapsed < transitionDuration)
            {
                if (dayRenderer == null || nightRenderer == null || gameCamera == null)
                {
                    yield break;
                }

                elapsed = Mathf.Min(elapsed + Time.deltaTime, transitionDuration);
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);
                float nightAmount = Mathf.Lerp(startNightAmount, targetNightAmount, progress);
                nightRenderer.color = new Color(1f, 1f, 1f, nightAmount);
                SetWorldLighting(nightAmount);
                yield return null;
            }

            yield return remainingInterval;
        }
    }

    private void SetWorldLighting(float nightAmount)
    {
        if (worldLight == null)
        {
            return;
        }

        Color dayLight = new Color(1f, 0.88f, 0.7f);
        Color afternoonLight = new Color(1f, 0.7f, 0.48f);
        Color nightLight = new Color(0.68f, 0.76f, 1f);
        Color dayAmbient = new Color(0.24f, 0.27f, 0.3f);
        Color afternoonAmbient = new Color(0.26f, 0.23f, 0.22f);
        Color nightAmbient = new Color(0.20f, 0.23f, 0.31f);

        if (nightAmount <= 0.5f)
        {
            float progress = nightAmount * 2f;
            worldLight.color = Color.Lerp(dayLight, afternoonLight, progress);
            worldLight.intensity = Mathf.Lerp(1.15f, 0.95f, progress);
            RenderSettings.ambientLight = Color.Lerp(dayAmbient, afternoonAmbient, progress);
        }
        else
        {
            float progress = (nightAmount - 0.5f) * 2f;
            worldLight.color = Color.Lerp(afternoonLight, nightLight, progress);
            worldLight.intensity = Mathf.Lerp(0.95f, 0.7f, progress);
            RenderSettings.ambientLight = Color.Lerp(afternoonAmbient, nightAmbient, progress);
        }
    }

    private void SetSkyBackground(SpriteRenderer spriteRenderer, Sprite sprite)
    {
        spriteRenderer.sprite = sprite;
        float viewHeight = gameCamera.orthographicSize * 2f;
        float viewWidth = viewHeight * gameCamera.aspect;
        Vector2 spriteSize = sprite.bounds.size;
        float scale = Mathf.Max(viewWidth / spriteSize.x, viewHeight / spriteSize.y);
        spriteRenderer.transform.localScale = Vector3.one * scale;
    }

    private void SetupLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.24f, 0.27f, 0.3f);

        GameObject lightObject = new GameObject("MiningSun");
        lightObject.transform.SetParent(transform);
        lightObject.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        worldLight = lightObject.AddComponent<Light>();
        worldLight.type = LightType.Directional;
        worldLight.intensity = 1.15f;
        worldLight.color = new Color(1f, 0.88f, 0.7f);
        worldLight.shadows = LightShadows.Soft;
    }
}

public static class GameSceneTransition
{
    private static readonly List<Behaviour> PausedBehaviours = new List<Behaviour>();
    private static readonly List<Canvas> HiddenCanvases = new List<Canvas>();
    private static readonly List<AudioListener> PausedAudioListeners = new List<AudioListener>();
    private static Camera gameCamera;
    private static SceneTransitionRunner transitionRunner;
    private static bool gameCameraWasEnabled;
    private static int gameCameraCullingMask;
    private static CameraClearFlags gameCameraClearFlags;
    private static float gameCameraDepth;
    private static bool sessionPaused;
    private static float previousTimeScale = 1f;

    internal static bool IsGamePaused => sessionPaused;

    public static void LoadScene(string sceneName)
    {
        GetTransitionRunner().LoadScene(sceneName);
    }

    public static void OpenSkillTree(string sceneName)
    {
        GetTransitionRunner().OpenSkillTree(sceneName);
    }

    public static void ReturnToGame(string skillTreeSceneName)
    {
        GetTransitionRunner().ReturnToGame(skillTreeSceneName);
    }

    private static SceneTransitionRunner GetTransitionRunner()
    {
        if (transitionRunner == null)
        {
            transitionRunner = Object.FindAnyObjectByType<SceneTransitionRunner>();
            if (transitionRunner == null)
            {
                GameObject runnerObject = new GameObject("SceneTransitionRunner");
                transitionRunner = runnerObject.AddComponent<SceneTransitionRunner>();
            }
        }

        return transitionRunner;
    }

    internal static void PauseGameScene(Scene gameScene)
    {
        previousTimeScale = Time.timeScale;
        PausedBehaviours.Clear();
        HiddenCanvases.Clear();
        PausedAudioListeners.Clear();

        foreach (Camera camera in Object.FindObjectsByType<Camera>())
        {
            if (camera.gameObject.scene == gameScene && camera.CompareTag("MainCamera"))
            {
                gameCamera = camera;
                gameCameraWasEnabled = camera.enabled;
                gameCameraCullingMask = camera.cullingMask;
                gameCameraClearFlags = camera.clearFlags;
                gameCameraDepth = camera.depth;
                camera.cullingMask = 0;
                camera.clearFlags = CameraClearFlags.Depth;
                camera.depth = Mathf.Min(gameCameraDepth, -2f);
                break;
            }
        }

        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
        {
            if (canvas.gameObject.scene == gameScene && canvas.enabled)
            {
                HiddenCanvases.Add(canvas);
                canvas.enabled = false;
            }
        }

        foreach (AudioListener audioListener in Object.FindObjectsByType<AudioListener>())
        {
            if (audioListener.gameObject.scene == gameScene && audioListener.enabled)
            {
                PausedAudioListeners.Add(audioListener);
                audioListener.enabled = false;
            }
        }

        PauseBehaviours(Object.FindObjectsByType<GameManager>(), gameScene);
        PauseBehaviours(Object.FindObjectsByType<TreeManager>(), gameScene);
        PauseBehaviours(Object.FindObjectsByType<PlayerManger>(), gameScene);
        PauseBehaviours(Object.FindObjectsByType<SellManager>(), gameScene);
        PauseBehaviours(Object.FindObjectsByType<PlayerHouseManager>(), gameScene);
        PauseBehaviours(Object.FindObjectsByType<StorageManager>(), gameScene);
        sessionPaused = true;
        Time.timeScale = 0f;
    }

    private static void PauseBehaviours<T>(T[] behaviours, Scene gameScene) where T : Behaviour
    {
        foreach (T behaviour in behaviours)
        {
            if (behaviour.gameObject.scene == gameScene && behaviour.enabled)
            {
                PausedBehaviours.Add(behaviour);
                behaviour.enabled = false;
            }
        }
    }

    internal static void RestoreGameScene()
    {
        Scene gameScene = SceneManager.GetSceneByName("GameScene");
        if (gameScene.isLoaded)
        {
            SceneManager.SetActiveScene(gameScene);
        }

        if (gameCamera != null)
        {
            gameCamera.cullingMask = gameCameraCullingMask;
            gameCamera.clearFlags = gameCameraClearFlags;
            gameCamera.depth = gameCameraDepth;
            gameCamera.enabled = gameCameraWasEnabled;
        }

        foreach (Behaviour behaviour in PausedBehaviours)
        {
            if (behaviour != null)
            {
                behaviour.enabled = true;
            }
        }

        foreach (Canvas canvas in HiddenCanvases)
        {
            if (canvas != null)
            {
                canvas.enabled = true;
            }
        }

        foreach (AudioListener audioListener in PausedAudioListeners)
        {
            if (audioListener != null)
            {
                audioListener.enabled = true;
            }
        }

        Time.timeScale = previousTimeScale;
        gameCamera = null;
        PausedBehaviours.Clear();
        HiddenCanvases.Clear();
        PausedAudioListeners.Clear();
        sessionPaused = false;
    }
}

public class SceneTransitionRunner : MonoBehaviour
{
    private const float WipeDuration = 0.5f;
    private Canvas wipeCanvas;
    private RectTransform wipeRect;
    private Image wipeImage;
    private bool isTransitioning;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        CreateWipeOverlay();
    }

    public void LoadScene(string sceneName)
    {
        if (!isTransitioning)
        {
            StartCoroutine(LoadSceneRoutine(sceneName));
        }
    }

    public void OpenSkillTree(string sceneName)
    {
        if (!isTransitioning)
        {
            StartCoroutine(OpenSkillTreeRoutine(sceneName));
        }
    }

    public void ReturnToGame(string skillTreeSceneName)
    {
        if (!isTransitioning)
        {
            StartCoroutine(ReturnToGameRoutine(skillTreeSceneName));
        }
    }

    private void CreateWipeOverlay()
    {
        GameObject canvasObject = new GameObject("SceneTransitionCanvas");
        canvasObject.transform.SetParent(transform, false);
        wipeCanvas = canvasObject.AddComponent<Canvas>();
        wipeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        wipeCanvas.sortingOrder = 32760;

        GameObject wipeObject = new GameObject("RightToLeftBlackWipe", typeof(RectTransform), typeof(Image));
        wipeObject.transform.SetParent(canvasObject.transform, false);
        wipeRect = wipeObject.GetComponent<RectTransform>();
        wipeRect.anchorMin = new Vector2(1f, 0f);
        wipeRect.anchorMax = Vector2.one;
        wipeRect.pivot = new Vector2(1f, 0.5f);
        wipeRect.offsetMin = Vector2.zero;
        wipeRect.offsetMax = Vector2.zero;
        wipeImage = wipeObject.GetComponent<Image>();
        wipeImage.color = Color.black;
        wipeImage.raycastTarget = false;
        wipeImage.enabled = false;
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        isTransitioning = true;
        if (sceneName == "GameScene")
        {
            GameAudio.PlayTransition();
        }
        yield return AnimateWipe(true);

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        if (loadOperation != null)
        {
            while (!loadOperation.isDone)
            {
                yield return null;
            }
        }

        yield return null;
        yield return AnimateWipe(false);
        isTransitioning = false;
    }

    private IEnumerator OpenSkillTreeRoutine(string sceneName)
    {
        Scene skillTreeScene = SceneManager.GetSceneByName(sceneName);
        if (skillTreeScene.isLoaded)
        {
            yield break;
        }

        isTransitioning = true;
        yield return AnimateWipe(true);

        Scene gameScene = SceneManager.GetSceneByName("GameScene");
        if (!gameScene.isLoaded)
        {
            yield return LoadSceneRoutine(sceneName);
            yield break;
        }

        GameSceneTransition.PauseGameScene(gameScene);
        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if (loadOperation == null)
        {
            GameSceneTransition.RestoreGameScene();
            yield return AnimateWipe(false);
            isTransitioning = false;
            yield break;
        }

        while (!loadOperation.isDone)
        {
            yield return null;
        }

        skillTreeScene = SceneManager.GetSceneByName(sceneName);
        if (skillTreeScene.isLoaded)
        {
            SceneManager.SetActiveScene(skillTreeScene);
        }

        yield return null;
        yield return AnimateWipe(false);
        isTransitioning = false;
    }

    private IEnumerator ReturnToGameRoutine(string skillTreeSceneName)
    {
        isTransitioning = true;
        yield return AnimateWipe(true);

        if (!GameSceneTransition.IsGamePaused)
        {
            yield return LoadSceneRoutine("GameScene");
            yield break;
        }

        Scene skillTreeScene = SceneManager.GetSceneByName(skillTreeSceneName);
        if (skillTreeScene.isLoaded)
        {
            AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(skillTreeScene);
            if (unloadOperation != null)
            {
                while (!unloadOperation.isDone)
                {
                    yield return null;
                }
            }
        }

        GameSceneTransition.RestoreGameScene();
        yield return null;
        yield return AnimateWipe(false);
        isTransitioning = false;
    }

    private IEnumerator AnimateWipe(bool coverScreen)
    {
        wipeImage.enabled = true;
        float elapsed = 0f;
        while (elapsed < WipeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / WipeDuration);
            float easedProgress = progress * progress * (3f - 2f * progress);
            SetWipeCoverage(coverScreen ? easedProgress : 1f - easedProgress);
            yield return null;
        }

        SetWipeCoverage(coverScreen ? 1f : 0f);
        if (!coverScreen)
        {
            wipeImage.enabled = false;
        }
    }

    private void SetWipeCoverage(float coverage)
    {
        wipeRect.anchorMin = new Vector2(1f - coverage, 0f);
        wipeRect.anchorMax = Vector2.one;
        wipeRect.offsetMin = Vector2.zero;
        wipeRect.offsetMax = Vector2.zero;
    }
}

public static class SkillTreeReturnButton
{
    public static void Create(Component owner, string sceneName, UIElementSettings layout, Color color)
    {
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            SceneManager.MoveGameObjectToScene(eventSystemObject, owner.gameObject.scene);
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        GameObject canvasObject = new GameObject("SkillTreeCanvas");
        SceneManager.MoveGameObjectToScene(canvasObject, owner.gameObject.scene);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject buttonObject = new GameObject("ReturnToGameButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(canvas.transform, false);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = buttonRect.anchorMax = buttonRect.pivot = layout.anchor;
        buttonRect.anchoredPosition = layout.position;
        buttonRect.sizeDelta = layout.size;

        Image image = buttonObject.GetComponent<Image>();
        image.color = color;
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => GameSceneTransition.ReturnToGame(sceneName));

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
    }
}
