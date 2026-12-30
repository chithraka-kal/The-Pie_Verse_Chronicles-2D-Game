using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{

    public void Retry()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        PauseMenu.gameIsPaused = false;

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.name == "MainMenu" && PlayerPrefs.HasKey("LastPlayedScene"))
        {
            SceneManager.LoadScene(PlayerPrefs.GetInt("LastPlayedScene"));
        }
        else
        {
            SceneManager.LoadScene(activeScene.buildIndex);
        }
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        PauseMenu.gameIsPaused = false;
        SceneManager.LoadScene("MainMenu"); // Ensure this scene is added in Build Settings
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // Stop play mode in editor
#endif
    }
}
