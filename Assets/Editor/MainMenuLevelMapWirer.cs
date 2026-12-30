using UnityEditor;
using UnityEngine;

public static class MainMenuLevelMapWirer
{
    [MenuItem("Tools/Pie-Verse/Reset Level Unlocks (Only Level 1)")]
    public static void ResetLevelUnlocks()
    {
        LevelProgress.ResetProgress();
        PlayerTools.ResetTools();
        Debug.Log("[Pie-Verse] Reset level unlocks & SES tools — only Level 1 is unlocked.");
    }

    [MenuItem("Tools/Pie-Verse/Unlock All Levels (Debug)")]
    public static void UnlockAllLevelsDebug()
    {
        LevelProgress.UnlockLevel(LevelProgress.TotalLevels);
        Debug.Log("[Pie-Verse] Debug: All 5 levels unlocked.");
    }
}
