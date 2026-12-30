using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MenuManager : MonoBehaviour
{
    public GameObject mainMenuPanel;
    public GameObject levelSelectPanel;
    public GameObject aboutPanel;
    public GameObject gameOverPanel;

    public int gameStartScene;

    private static readonly (string cardName, int levelNumber)[] LevelCards =
    {
        ("Level",     1),
        ("Level (1)", 2),
        ("Level (2)", 3),
        ("Level (3)", 4),
        ("Level (4)", 5)
    };

    private readonly Dictionary<string, string> originalCardLabels = new Dictionary<string, string>();

    void Start()
    {
        StartCoroutine(DelayedCheckGameOver());
        RefreshLevelButtons();
        MainMenuSettingsPopup.EnsureAttached(this);
    }

    private System.Collections.IEnumerator DelayedCheckGameOver()
    {
        yield return null; // Wait 1 frame to allow UI to initialize
        yield return null; // Wait extra frame to ensure PlayerPrefs is read correctly

        int flag = PlayerPrefs.GetInt("ShowGameOver", 0);

        if (flag == 1)
        {
            // Show Game Over panel
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
                if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            }

            // Clear the flag after use
            PlayerPrefs.SetInt("ShowGameOver", 0);
            PlayerPrefs.Save();
        }
        else
        {
            // Default main menu setup
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
            if (aboutPanel != null) aboutPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
        }
    }

    public void PlayGame()
    {
        // Reset Game Over flag when starting new game
        PlayerPrefs.SetInt("ShowGameOver", 0);
        PlayerPrefs.Save();
        SceneManager.LoadScene(gameStartScene);
    }

    public void OpenLevels()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
        RefreshLevelButtons();
    }

    public void RefreshLevelButtons()
    {
        if (levelSelectPanel == null) return;

        Transform[] allTransforms = levelSelectPanel.GetComponentsInChildren<Transform>(true);
        foreach (var (cardName, levelNumber) in LevelCards)
        {
            Transform card = null;
            for (int i = 0; i < allTransforms.Length; i++)
            {
                if (allTransforms[i].name == cardName)
                {
                    card = allTransforms[i];
                    break;
                }
            }
            if (card == null) continue;

            bool unlocked = LevelProgress.IsLevelUnlocked(levelNumber);

            Button btn = card.GetComponent<Button>();
            if (btn != null)
                btn.interactable = unlocked;

            Image[] imgs = card.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < imgs.Length; i++)
            {
                if (imgs[i].gameObject == card.gameObject) continue;
                imgs[i].color = unlocked ? Color.white : new Color(0.35f, 0.35f, 0.40f, 0.85f);
            }

            TMP_Text label = card.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                if (!originalCardLabels.ContainsKey(cardName))
                    originalCardLabels[cardName] = label.text.Replace(" [LOCKED]", "");

                label.text = unlocked
                    ? originalCardLabels[cardName]
                    : $"{originalCardLabels[cardName]} [LOCKED]";
                label.color = unlocked ? Color.white : new Color(0.65f, 0.65f, 0.70f, 0.9f);
            }
        }
    }

    public void OpenAbout()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (aboutPanel != null) aboutPanel.SetActive(true);
    }

    public void BackToMenu()
    {
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (aboutPanel != null) aboutPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Quit Game");
    }

    public void LoadLevel(string levelName)
    {
        if (!LevelProgress.IsSceneUnlocked(levelName))
        {
            Debug.Log($"[MenuManager] Blocked loading locked level: {levelName}");
            return;
        }

        PlayerPrefs.SetInt("ShowGameOver", 0);
        PlayerPrefs.Save();
        Time.timeScale = 1f;
        PauseMenu.gameIsPaused = false;
        SceneManager.LoadScene(levelName);
    }
    
}
