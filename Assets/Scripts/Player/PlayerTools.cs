using UnityEngine;
using UnityEngine.SceneManagement;

public enum SESToolType
{
    Torch = 1,
    DoubleJumpBoots = 2,
    PlasmaDash = 3,
    AntiVirusBlade = 4
}

public static class PlayerTools
{
    public static bool HasTool(SESToolType tool)
    {
        // Auto-grant tools earned from earlier levels so jumping into Levels 2-5 from the Level Map always works
        int currentLevel = LevelProgress.GetLevelNumberForScene(SceneManager.GetActiveScene().name);
        if (currentLevel > (int)tool) return true;

        return PlayerPrefs.GetInt($"Tool_{tool}", 0) == 1;
    }

    public static void UnlockTool(SESToolType tool)
    {
        PlayerPrefs.SetInt($"Tool_{tool}", 1);
        PlayerPrefs.Save();
        Debug.Log($"[PlayerTools] Unlocked SES Tool: {tool}!");
    }

    public static void ResetTools()
    {
        foreach (SESToolType t in System.Enum.GetValues(typeof(SESToolType)))
            PlayerPrefs.SetInt($"Tool_{t}", 0);
        PlayerPrefs.Save();
    }
}
