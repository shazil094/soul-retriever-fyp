using System;
using System.IO;
using UnityEngine;

[Serializable]
public class GameSaveData
{
    public bool hasPlayedHubIntro = false;
    public int highestUnlockedRealm = 1;  // 1 = Level 1, 2 = Level 2, etc.
    public int highestRevealedRealm = 0;  // Tracks which portal has already played its rise animation
    public bool[] completedRealms = new bool[4];
}

public class GlobalSaveManager : MonoBehaviour
{
    public static GlobalSaveManager Instance { get; private set; }

    [Header("Save File Settings")]
    public string saveFileName = "savegame.json";
    public int totalRealms = 4;

    [Header("Live Save Data (Read-Only Preview)")]
    public GameSaveData Data = new GameSaveData();

    private string SaveFilePath => Path.Combine(Application.persistentDataPath, saveFileName);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadGame();
    }

    // =============================
    // PROGRESS API
    // =============================

    public bool HasPlayedHubIntro => Data.hasPlayedHubIntro;
    public int HighestUnlockedRealm => Data.highestUnlockedRealm;
    public int HighestRevealedRealm => Data.highestRevealedRealm;

    public void MarkHubIntroCompleted()
    {
        Data.hasPlayedHubIntro = true;
        if (Data.highestUnlockedRealm < 1) Data.highestUnlockedRealm = 1;
        if (Data.highestRevealedRealm < 1) Data.highestRevealedRealm = 1;
        SaveGame();
    }

    public void MarkRealmRevealed(int realmNumber)
    {
        if (realmNumber > Data.highestRevealedRealm)
        {
            Data.highestRevealedRealm = realmNumber;
            SaveGame();
        }
    }

    /// <summary>
    /// Call this when a realm's boss is defeated (1 = Level 1, 2 = Level 2, etc.).
    /// Marks the realm complete and unlocks the next portal in the Twilight Zone.
    /// </summary>
    public void CompleteRealm(int realmNumber)
    {
        EnsureArraySize();
        int index = realmNumber - 1;

        if (index < 0 || index >= Data.completedRealms.Length)
        {
            Debug.LogWarning($"GlobalSaveManager: Invalid realmNumber {realmNumber}.");
            return;
        }

        Data.completedRealms[index] = true;

        int nextRealm = Mathf.Min(realmNumber + 1, totalRealms);
        if (nextRealm > Data.highestUnlockedRealm)
        {
            Data.highestUnlockedRealm = nextRealm;
        }

        SaveGame();
        Debug.Log($"Realm {realmNumber} completed! Highest unlocked realm is now {Data.highestUnlockedRealm}.");
    }

    public bool IsRealmUnlocked(int realmNumber)
    {
        return realmNumber <= Data.highestUnlockedRealm;
    }

    public bool IsRealmCompleted(int realmNumber)
    {
        EnsureArraySize();
        int index = realmNumber - 1;
        if (index < 0 || index >= Data.completedRealms.Length) return false;
        return Data.completedRealms[index];
    }

    public int GetCompletedRealmCount()
    {
        EnsureArraySize();
        int count = 0;
        for (int i = 0; i < Data.completedRealms.Length; i++)
        {
            if (Data.completedRealms[i]) count++;
        }
        return count;
    }

    // =============================
    // FILE SAVE / LOAD / RESET
    // =============================

    public bool HasSaveFile()
    {
        return File.Exists(SaveFilePath);
    }

    public void SaveGame()
    {
        EnsureArraySize();
        try
        {
            string json = JsonUtility.ToJson(Data, true);
            File.WriteAllText(SaveFilePath, json);
        }
        catch (Exception ex)
        {
            Debug.LogError($"GlobalSaveManager: Failed to save game: {ex.Message}");
        }
    }

    public void LoadGame()
    {
        if (!File.Exists(SaveFilePath))
        {
            Data = new GameSaveData { completedRealms = new bool[totalRealms] };
            return;
        }

        try
        {
            string json = File.ReadAllText(SaveFilePath);
            Data = JsonUtility.FromJson<GameSaveData>(json) ?? new GameSaveData();
            EnsureArraySize();
        }
        catch (Exception ex)
        {
            Debug.LogError($"GlobalSaveManager: Failed to load save file, resetting data. Error: {ex.Message}");
            Data = new GameSaveData { completedRealms = new bool[totalRealms] };
        }
    }

    [ContextMenu("Reset Save Data")]
    public void ResetSaveData()
    {
        Data = new GameSaveData { completedRealms = new bool[totalRealms] };

        if (File.Exists(SaveFilePath))
        {
            File.Delete(SaveFilePath);
        }

        Debug.Log("GlobalSaveManager: Save data cleared.");
    }

    [ContextMenu("Test: Complete Realm 1")]
    public void TestCompleteRealm1() => CompleteRealm(1);

    private void EnsureArraySize()
    {
        if (Data == null) Data = new GameSaveData();

        if (Data.completedRealms == null || Data.completedRealms.Length != totalRealms)
        {
            bool[] resized = new bool[totalRealms];
            if (Data.completedRealms != null)
            {
                int copyLen = Mathf.Min(Data.completedRealms.Length, totalRealms);
                Array.Copy(Data.completedRealms, resized, copyLen);
            }
            Data.completedRealms = resized;
        }
    }
}