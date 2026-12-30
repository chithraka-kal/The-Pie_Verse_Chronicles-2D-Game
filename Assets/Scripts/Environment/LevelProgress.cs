using UnityEngine;
using UnityEngine.SceneManagement;

public static class LevelProgress
{
    public const string UnlockedLevelKey = "HighestUnlockedLevel";
    public const int TotalLevels = 5;

    // Development toggle: keep true during development so all 5 levels are playable.
    // Set to false for release to enforce sequential unlocking (Level 1 -> 2 -> 3 -> 4 -> 5).
    public static bool DevUnlockAll = true;

    public static int HighestUnlockedLevel
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedLevelKey, 1), 1, TotalLevels);
        private set
        {
            int clamped = Mathf.Clamp(value, 1, TotalLevels);
            PlayerPrefs.SetInt(UnlockedLevelKey, clamped);
            PlayerPrefs.Save();
        }
    }

    public static bool IsLevelUnlocked(int levelNumber)
    {
        if (DevUnlockAll) return true;
        return levelNumber <= HighestUnlockedLevel;
    }

    public static bool IsSceneUnlocked(string sceneName)
    {
        int levelNum = GetLevelNumberForScene(sceneName);
        if (levelNum <= 0) return true; // Non-level scenes (e.g., MainMenu) are always accessible
        return IsLevelUnlocked(levelNum);
    }

    public static void UnlockLevel(int levelNumber)
    {
        if (levelNumber > HighestUnlockedLevel)
        {
            HighestUnlockedLevel = levelNumber;
            Debug.Log($"[LevelProgress] Unlocked Level {HighestUnlockedLevel}!");
        }
    }

    public static void UnlockNextLevelForCurrentScene()
    {
        string current = SceneManager.GetActiveScene().name;
        int currentLevel = GetLevelNumberForScene(current);
        if (currentLevel >= 1 && currentLevel < TotalLevels)
        {
            UnlockLevel(currentLevel + 1);
        }
    }

    public static void ResetProgress()
    {
        PlayerPrefs.SetInt(UnlockedLevelKey, 1);
        PlayerPrefs.Save();
    }

    public static int GetLevelNumberForScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return 0;
        if (sceneName.StartsWith("Level 1")) return 1;
        if (sceneName.StartsWith("Level 2")) return 2;
        if (sceneName.StartsWith("Level 3")) return 3;
        if (sceneName.StartsWith("Level 4")) return 4;
        if (sceneName.StartsWith("Level 5")) return 5;
        return 0;
    }
}
