using UnityEngine;

public class PlayerHouseManager : MonoBehaviour
{
    [Header("House")]
    [SerializeField] private float houseFootprintInTiles = 2f;

    private GameManager gameManager;
    private TreeManager treeManager;
    private StorageManager storageManager;
    private Vector3 worldOffset;
    private int worldNumber = 1;
    private Vector2Int houseTile;

    public Vector2Int HouseTile => houseTile;
    public GameManager WorldGameManager => gameManager;
    public TreeManager WorldTreeManager => treeManager;
    public StorageManager WorldStorageManager => storageManager;
    public Vector3 WorldOffset => worldOffset;
    public int WorldNumber => worldNumber;
    public bool IsHouseTile(Vector2Int tile) => tile == houseTile;

    public void InitializeWorld(GameManager worldGameManager, TreeManager worldTreeManager, StorageManager worldStorageManager, Vector3 offset, int assignedWorldNumber = 1)
    {
        gameManager = worldGameManager;
        treeManager = worldTreeManager;
        storageManager = worldStorageManager;
        worldOffset = offset;
        worldNumber = assignedWorldNumber;
        if (gameManager != null)
        {
            houseTile = new Vector2Int(gameManager.FloorWidth - 1, gameManager.FloorDepth - 1);
        }
    }

    private void Awake()
    {
        gameManager = gameManager != null ? gameManager : FindAnyObjectByType<GameManager>();
        if (gameManager != null)
        {
            houseTile = new Vector2Int(gameManager.FloorWidth - 1, gameManager.FloorDepth - 1);
        }
    }

    private void Start()
    {
        gameManager = gameManager != null ? gameManager : FindAnyObjectByType<GameManager>();
        if (gameManager == null || gameManager.FloorWidth <= 0 || gameManager.FloorDepth <= 0)
        {
            return;
        }

        houseTile = new Vector2Int(gameManager.FloorWidth - 1, gameManager.FloorDepth - 1);
        GameObject housePrefab = Resources.Load<GameObject>("Baker_house");
        if (housePrefab == null)
        {
            Debug.LogError("Could not load Assets/Resources/Baker_house.prefab.", this);
            return;
        }

        GameObject house = Instantiate(housePrefab, transform);
        house.name = $"PlayerHouse_World{worldNumber}";
        Renderer[] renderers = house.GetComponentsInChildren<Renderer>(true);
        if (!TryGetRendererBounds(renderers, out Bounds bounds))
        {
            Debug.LogError("The Baker_house prefab has no renderers.", this);
            Destroy(house);
            return;
        }

        house.transform.position = gameManager.GetTileCenter(houseTile.x, houseTile.y, worldOffset);
        float currentFootprint = Mathf.Max(bounds.size.x, bounds.size.z);
        if (currentFootprint > 0f)
        {
            float targetFootprint = gameManager.TileSize * Mathf.Max(1f, houseFootprintInTiles);
            house.transform.localScale = Vector3.one * (targetFootprint / currentFootprint);
        }

        float inwardOffset = gameManager.TileSize * Mathf.Max(0f, houseFootprintInTiles - 1f) * 0.5f;
        house.transform.position += new Vector3(-inwardOffset, 0f, -inwardOffset);
        if (TryGetRendererBounds(renderers, out bounds))
        {
            house.transform.position += Vector3.down * bounds.min.y;
        }

        ApplyUrpMaterials(renderers);
    }

    private static bool TryGetRendererBounds(Renderer[] renderers, out Bounds bounds)
    {
        bounds = default;
        if (renderers.Length == 0)
        {
            return false;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return true;
    }

    private static void ApplyUrpMaterials(Renderer[] renderers)
    {
        Shader urpShader = Shader.Find("Universal Render Pipeline/Lit");
        if (urpShader == null)
        {
            return;
        }

        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                Material source = materials[i];
                if (source == null || source.shader == urpShader)
                {
                    continue;
                }

                Material converted = new Material(urpShader);
                if (source.HasProperty("_MainTex"))
                {
                    converted.mainTexture = source.GetTexture("_MainTex");
                }
                if (source.HasProperty("_Color"))
                {
                    converted.color = source.GetColor("_Color");
                }
                materials[i] = converted;
                changed = true;
            }

            if (changed)
            {
                renderer.sharedMaterials = materials;
            }
        }
    }
}
