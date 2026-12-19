using System.Collections.Generic;
using UnityEngine;

public class StorageManager : MonoBehaviour
{
    [Header("Storage")]
    [SerializeField] private float storageFootprint = 2f;
    [SerializeField] private float depositRadius = 1.15f;

    private GameManager gameManager;
    private readonly List<PlayerManger> players = new List<PlayerManger>();
    private TreeManager treeManager;
    private Vector3 worldOffset;
    private int worldNumber = 1;
    private Vector2Int storageTile;

    public Vector2Int StorageTile => storageTile;
    public TreeManager WorldTreeManager => treeManager;
    public int WorldNumber => worldNumber;
    public bool IsStorageTile(Vector2Int tile) => tile == storageTile;

    public void InitializeWorld(GameManager worldGameManager, TreeManager worldTreeManager, Vector3 offset, int assignedWorldNumber = 1)
    {
        gameManager = worldGameManager;
        treeManager = worldTreeManager;
        worldOffset = offset;
        worldNumber = assignedWorldNumber;
        if (gameManager != null)
        {
            storageTile = new Vector2Int(gameManager.FloorWidth - 1, 0);
        }
    }

    private void Awake()
    {
        gameManager = gameManager != null ? gameManager : GameObject.Find("GameManager")?.GetComponent<GameManager>();
        if (gameManager != null)
        {
            storageTile = new Vector2Int(gameManager.FloorWidth - 1, 0);
        }
    }

    private void Start()
    {
        gameManager = gameManager != null ? gameManager : GameObject.Find("GameManager")?.GetComponent<GameManager>();
        treeManager = treeManager != null ? treeManager : GameObject.Find("TreeManager")?.GetComponent<TreeManager>();
        if (gameManager == null || gameManager.FloorWidth <= 0 || gameManager.FloorDepth <= 0)
        {
            return;
        }

        storageTile = new Vector2Int(gameManager.FloorWidth - 1, 0);
        GameObject storagePrefab = Resources.Load<GameObject>("Storage_House");
        if (storagePrefab == null)
        {
            Debug.LogError("Could not load Assets/Resources/Storage_House.prefab.", this);
            return;
        }

        GameObject storage = Instantiate(storagePrefab, transform, false);
        storage.name = $"StorageHouse_World{worldNumber}";
        Renderer[] renderers = storage.GetComponentsInChildren<Renderer>(true);
        if (!TryGetRendererBounds(renderers, out Bounds bounds))
        {
            Debug.LogError("The Storage_House prefab has no renderers.", this);
            Destroy(storage);
            return;
        }

        storage.transform.position = gameManager.GetTileCenter(storageTile.x, storageTile.y, worldOffset);
        float currentFootprint = Mathf.Max(bounds.size.x, bounds.size.z);
        if (currentFootprint > 0f)
        {
            float targetFootprint = gameManager.TileSize * Mathf.Max(0.1f, storageFootprint);
            storage.transform.localScale = Vector3.one * (targetFootprint / currentFootprint);
        }

        float inwardOffset = gameManager.TileSize * Mathf.Max(0f, storageFootprint - 1f) * 0.5f;
        storage.transform.position += new Vector3(-inwardOffset, 0f, inwardOffset);
        TryGetRendererBounds(renderers, out bounds);
        storage.transform.position += Vector3.down * bounds.min.y;
        TryGetRendererBounds(renderers, out bounds);
        ApplyUrpMaterials(renderers);

        BoxCollider storageCollider = storage.AddComponent<BoxCollider>();
        storageCollider.center = storage.transform.InverseTransformPoint(bounds.center);
        Vector3 scale = storage.transform.lossyScale;
        storageCollider.size = new Vector3(
            bounds.size.x / Mathf.Max(Mathf.Abs(scale.x), 0.0001f),
            bounds.size.y / Mathf.Max(Mathf.Abs(scale.y), 0.0001f),
            bounds.size.z / Mathf.Max(Mathf.Abs(scale.z), 0.0001f));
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
                Texture baseMap = source.HasProperty("_BaseMap")
                    ? source.GetTexture("_BaseMap")
                    : source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null;
                if (baseMap != null)
                {
                    converted.SetTexture("_BaseMap", baseMap);
                }

                Color baseColor = source.HasProperty("_BaseColor")
                    ? source.GetColor("_BaseColor")
                    : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
                converted.SetColor("_BaseColor", baseColor);

                if (source.HasProperty("_BumpMap"))
                {
                    Texture normalMap = source.GetTexture("_BumpMap");
                    if (normalMap != null)
                    {
                        converted.SetTexture("_BumpMap", normalMap);
                        converted.EnableKeyword("_NORMALMAP");
                    }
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

    private void Update()
    {
        if (GameSaveData.IsInitialTutorialPending || treeManager == null || gameManager == null)
        {
            return;
        }

        Vector3 storagePosition = gameManager.GetTileCenter(storageTile.x, storageTile.y, worldOffset);
        float depositRadiusSquared = depositRadius * depositRadius;
        for (int index = players.Count - 1; index >= 0; index--)
        {
            PlayerManger player = players[index];
            if (player == null)
            {
                players.RemoveAt(index);
                continue;
            }

            if (!player.IsReturningToStorage || player.CarriedWood <= 0)
            {
                continue;
            }

            Vector3 playerPosition = player.transform.position;
            playerPosition.y = 0f;
            if ((playerPosition - storagePosition).sqrMagnitude > depositRadiusSquared)
            {
                continue;
            }

            int amount = player.TakeCarriedWood();
            treeManager.AddStoredWood(amount);
            PlayerHouseManager houseManager = player.WorldHouseManager;
            Vector2Int houseTile = houseManager != null
                ? houseManager.HouseTile
                : new Vector2Int(storageTile.x, gameManager.FloorDepth - 1);
            Vector2Int moveAsideTile = new Vector2Int(
                (houseTile.x + storageTile.x) / 2,
                (houseTile.y + storageTile.y) / 2);
            player.CompleteStorageDelivery(amount, moveAsideTile);
            GameAudio.PlayRestock();
        }
    }

    public void RegisterPlayer(PlayerManger player)
    {
        if (player != null && !players.Contains(player))
        {
            players.Add(player);
        }
    }

    public void UnregisterPlayer(PlayerManger player)
    {
        players.Remove(player);
    }
}
