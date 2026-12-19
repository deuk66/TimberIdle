using UnityEngine;

public static class GameSaveData
{
    private const string WoodKey = "TreeIdle.Wood";
    private const string GoldKey = "TreeIdle.Gold";
    private const string MapTwoUnlockedKey = "TreeIdle.MapTwoUnlocked";
    private const string WorldUnlockedKeyPrefix = "TreeIdle.WorldUnlocked.";
    private const string PlayerUpgradeKeyPrefix = "TreeIdle.PlayerUpgrade.";
    private const string TreeUpgradeKeyPrefix = "TreeIdle.TreeUpgrade.";
    private const string TutorialPendingKey = "TreeIdle.TutorialPending";
    private const string SaveSlotPrefix = "TreeIdle.SaveSlot";
    private static int activeSaveSlot = 1;
    private const int MaxPlayerUpgradeLevel = 5;
    private const int MaxTreeUpgradeLevel = 5;

    public static int ActiveSaveSlot => activeSaveSlot;
    public static int Wood => PlayerPrefs.GetInt(GetSlotKey(WoodKey, activeSaveSlot), 0);
    public static int Gold => PlayerPrefs.GetInt(GetSlotKey(GoldKey, activeSaveSlot), 0);
    public static bool IsInitialTutorialPending => PlayerPrefs.GetInt(GetSlotKey(TutorialPendingKey, activeSaveSlot), 0) == 1;
    public static bool MapTwoUnlocked => IsWorldUnlocked(2);

    public static void SaveMapTwoUnlocked(bool unlocked)
    {
        SaveWorldUnlocked(2, unlocked);
    }

    public static bool IsWorldUnlocked(int worldNumber)
    {
        if (worldNumber <= 1)
        {
            return true;
        }

        int legacyDefault = worldNumber == 2 && activeSaveSlot == 1 ? PlayerPrefs.GetInt(MapTwoUnlockedKey, 0) : 0;
        return PlayerPrefs.GetInt(GetSlotKey(WorldUnlockedKeyPrefix + worldNumber, activeSaveSlot), legacyDefault) == 1;
    }

    public static void SaveWorldUnlocked(int worldNumber, bool unlocked)
    {
        if (worldNumber < 2 || worldNumber > 4)
        {
            return;
        }

        int value = unlocked ? 1 : 0;
        PlayerPrefs.SetInt(GetSlotKey(WorldUnlockedKeyPrefix + worldNumber, activeSaveSlot), value);
        if (worldNumber == 2)
        {
            PlayerPrefs.SetInt(GetSlotKey(MapTwoUnlockedKey, activeSaveSlot), value);
        }
        MarkActiveSaveSlotExists();
        PlayerPrefs.Save();
    }

    public static bool HasSaveSlot(int slot)
    {
        if (slot < 1 || slot > 3)
        {
            return false;
        }

        if (PlayerPrefs.GetInt(GetSaveSlotExistsKey(slot), 0) == 1)
        {
            return true;
        }

        if (slot != 1)
        {
            return false;
        }

        if (PlayerPrefs.HasKey(WoodKey) || PlayerPrefs.HasKey(GoldKey) || PlayerPrefs.HasKey(MapTwoUnlockedKey))
        {
            return true;
        }

        for (int upgradeId = 1; upgradeId <= 3; upgradeId++)
        {
            if (PlayerPrefs.HasKey(PlayerUpgradeKeyPrefix + upgradeId) || PlayerPrefs.HasKey(TreeUpgradeKeyPrefix + upgradeId))
            {
                return true;
            }
        }

        return false;
    }

    public static int GetSaveSlotGold(int slot)
    {
        return IsValidSaveSlot(slot) ? PlayerPrefs.GetInt(GetSlotKey(GoldKey, slot), 0) : 0;
    }

    public static int GetSaveSlotWood(int slot)
    {
        return IsValidSaveSlot(slot) ? PlayerPrefs.GetInt(GetSlotKey(WoodKey, slot), 0) : 0;
    }

    public static void SelectSaveSlot(int slot)
    {
        if (!IsValidSaveSlot(slot))
        {
            return;
        }

        bool isNewSlot = !HasSaveSlot(slot);
        activeSaveSlot = slot;
        if (isNewSlot)
        {
            PlayerPrefs.SetInt(GetSlotKey(TutorialPendingKey, slot), 1);
        }
        PlayerPrefs.SetInt(GetSaveSlotExistsKey(slot), 1);
        PlayerPrefs.Save();
    }

    public static void CompleteInitialTutorial()
    {
        PlayerPrefs.DeleteKey(GetSlotKey(TutorialPendingKey, activeSaveSlot));
        PlayerPrefs.Save();
    }

    public static void DeleteSaveSlot(int slot)
    {
        if (!IsValidSaveSlot(slot))
        {
            return;
        }

        PlayerPrefs.DeleteKey(GetSlotKey(WoodKey, slot));
        PlayerPrefs.DeleteKey(GetSlotKey(GoldKey, slot));
        PlayerPrefs.DeleteKey(GetSlotKey(MapTwoUnlockedKey, slot));
        PlayerPrefs.DeleteKey(GetSlotKey(TutorialPendingKey, slot));
        for (int worldNumber = 2; worldNumber <= 4; worldNumber++)
        {
            PlayerPrefs.DeleteKey(GetSlotKey(WorldUnlockedKeyPrefix + worldNumber, slot));
        }
        for (int upgradeId = 1; upgradeId <= 3; upgradeId++)
        {
            for (int worldNumber = 1; worldNumber <= 4; worldNumber++)
            {
                PlayerPrefs.DeleteKey(GetUpgradeKey(PlayerUpgradeKeyPrefix, worldNumber, upgradeId, slot));
                PlayerPrefs.DeleteKey(GetUpgradeKey(TreeUpgradeKeyPrefix, worldNumber, upgradeId, slot));
            }
        }

        PlayerPrefs.DeleteKey(GetSaveSlotExistsKey(slot));
        PlayerPrefs.Save();
    }

    public static int GetPlayerUpgradeLevel(int upgradeId)
    {
        return GetPlayerUpgradeLevel(1, upgradeId);
    }

    public static int GetPlayerUpgradeLevel(int worldNumber, int upgradeId)
    {
        if (worldNumber < 1 || worldNumber > 4 || upgradeId < 1 || upgradeId > 3)
        {
            return 0;
        }

        return Mathf.Clamp(PlayerPrefs.GetInt(GetUpgradeKey(PlayerUpgradeKeyPrefix, worldNumber, upgradeId, activeSaveSlot), 0), 0, MaxPlayerUpgradeLevel);
    }

    public static void SavePlayerUpgradeLevel(int upgradeId, int level)
    {
        SavePlayerUpgradeLevel(1, upgradeId, level);
    }

    public static void SavePlayerUpgradeLevel(int worldNumber, int upgradeId, int level)
    {
        if (worldNumber < 1 || worldNumber > 4 || upgradeId < 1 || upgradeId > 3)
        {
            return;
        }

        PlayerPrefs.SetInt(GetUpgradeKey(PlayerUpgradeKeyPrefix, worldNumber, upgradeId, activeSaveSlot), Mathf.Clamp(level, 0, MaxPlayerUpgradeLevel));
        MarkActiveSaveSlotExists();
        PlayerPrefs.Save();
    }

    public static int GetTreeUpgradeLevel(int upgradeId)
    {
        return GetTreeUpgradeLevel(1, upgradeId);
    }

    public static int GetTreeUpgradeLevel(int worldNumber, int upgradeId)
    {
        if (worldNumber < 1 || worldNumber > 4 || upgradeId < 1 || upgradeId > 3)
        {
            return 0;
        }

        return Mathf.Clamp(PlayerPrefs.GetInt(GetUpgradeKey(TreeUpgradeKeyPrefix, worldNumber, upgradeId, activeSaveSlot), 0), 0, MaxTreeUpgradeLevel);
    }

    public static void SaveTreeUpgradeLevel(int upgradeId, int level)
    {
        SaveTreeUpgradeLevel(1, upgradeId, level);
    }

    public static void SaveTreeUpgradeLevel(int worldNumber, int upgradeId, int level)
    {
        if (worldNumber < 1 || worldNumber > 4 || upgradeId < 1 || upgradeId > 3)
        {
            return;
        }

        PlayerPrefs.SetInt(GetUpgradeKey(TreeUpgradeKeyPrefix, worldNumber, upgradeId, activeSaveSlot), Mathf.Clamp(level, 0, MaxTreeUpgradeLevel));
        MarkActiveSaveSlotExists();
        PlayerPrefs.Save();
    }

    private static string GetUpgradeKey(string prefix, int worldNumber, int upgradeId, int slot)
    {
        string key = worldNumber == 1
            ? prefix + upgradeId
            : $"{prefix}World{worldNumber}.{upgradeId}";
        return GetSlotKey(key, slot);
    }

    public static void SaveWood(int amount)
    {
        PlayerPrefs.SetInt(GetSlotKey(WoodKey, activeSaveSlot), Mathf.Max(0, amount));
        MarkActiveSaveSlotExists();
        PlayerPrefs.Save();
    }

    public static void SaveGold(int amount)
    {
        PlayerPrefs.SetInt(GetSlotKey(GoldKey, activeSaveSlot), Mathf.Max(0, amount));
        MarkActiveSaveSlotExists();
        PlayerPrefs.Save();
    }

    public static void SaveResources(int wood, int gold)
    {
        PlayerPrefs.SetInt(GetSlotKey(WoodKey, activeSaveSlot), Mathf.Max(0, wood));
        PlayerPrefs.SetInt(GetSlotKey(GoldKey, activeSaveSlot), Mathf.Max(0, gold));
        MarkActiveSaveSlotExists();
        PlayerPrefs.Save();
    }

    public static void ResetResources()
    {
        DeleteSaveSlot(activeSaveSlot);
    }

    private static bool IsValidSaveSlot(int slot) => slot >= 1 && slot <= 3;

    private static string GetSlotKey(string key, int slot)
    {
        return slot == 1 ? key : $"{SaveSlotPrefix}{slot}.{key}";
    }

    private static string GetSaveSlotExistsKey(int slot) => $"{SaveSlotPrefix}{slot}.Exists";

    private static void MarkActiveSaveSlotExists()
    {
        PlayerPrefs.SetInt(GetSaveSlotExistsKey(activeSaveSlot), 1);
    }

    public static void QuitApplication()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
