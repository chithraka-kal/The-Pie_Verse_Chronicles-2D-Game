using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MainMenuLevelMapWirer
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string LevelMapArtFolder = "Assets/Art/pi/Main Menu/Level Map";

    private static readonly (string cardName, string sceneName, string scenePath, string screenshotFile, Vector3 camPos)[] LevelMappings =
    {
        ("Level",     "Level 1 - City",                "Assets/Scenes/Level 1 - City.unity",                "level1 ss.png", Vector3.zero),
        ("Level (1)", "Level 2 - Underground Tunnels", "Assets/Scenes/Level 2 - Underground Tunnels.unity", "level2 ss.png", Vector3.zero),
        ("Level (2)", "Level 3 - Forest",              "Assets/Scenes/Level 3 - Forest.unity",              "level3 ss.png", new Vector3(38f, 3.5f, -10f)),
        ("Level (3)", "Level 4 - Alien World",         "Assets/Scenes/Level 4 - Alien World.unity",         "level4 ss.png", new Vector3(14f, 3.5f, -10f)),
        ("Level (4)", "Level 5 - DIgital Relm",        "Assets/Scenes/Level 5 - DIgital Relm.unity",        "level5 ss.png", new Vector3(14f, 3.5f, -10f))
    };

    [MenuItem("Tools/Pie-Verse/Wire MainMenu Level Map")]
    public static void WireMainMenuLevelMap()
    {
        EnsureAllCampaignScenesInBuildSettings();

        // Capture real in-game camera screenshots for Levels 3, 4 & 5 (matching level1 ss.png & level2 ss.png!)
        CaptureMissingLevelScreenshots();

        Scene mainMenu = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

        MenuManager menuManager = Object.FindObjectOfType<MenuManager>(true);
        if (menuManager == null)
        {
            Debug.LogError("[MainMenuLevelMapWirer] Could not find MenuManager in MainMenu.unity!");
            return;
        }

        AudioSource buttonAudio = null;
        GameObject audioObj = GameObject.Find("Button Audio");
        if (audioObj != null)
            buttonAudio = audioObj.GetComponent<AudioSource>();

        GameObject levelSelectPanel = menuManager.levelSelectPanel;
        if (levelSelectPanel == null)
            levelSelectPanel = Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(g => g.name == "LevelSelectPanel" && g.scene == mainMenu);

        if (levelSelectPanel == null)
        {
            Debug.LogError("[MainMenuLevelMapWirer] Could not find LevelSelectPanel in MainMenu.unity!");
            return;
        }

        int wiredCount = 0;
        Transform[] allTransforms = levelSelectPanel.GetComponentsInChildren<Transform>(true);

        foreach (var (cardName, sceneName, _, screenshotFile, _) in LevelMappings)
        {
            Transform card = allTransforms.FirstOrDefault(t => t.name == cardName);
            if (card == null)
            {
                Debug.LogWarning($"[MainMenuLevelMapWirer] Card '{cardName}' not found under LevelSelectPanel.");
                continue;
            }

            Image rootImg = card.GetComponent<Image>();
            Image childImg = card.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.gameObject != card.gameObject);
            if (rootImg == null)
            {
                rootImg = card.gameObject.AddComponent<Image>();
                rootImg.color = new Color(1f, 1f, 1f, 0.01f);
            }
            rootImg.raycastTarget = true;

            // Assign real level preview screenshot sprite to the card's thumbnail Image
            if (childImg != null)
            {
                string spritePath = $"{LevelMapArtFolder}/{screenshotFile}";
                Sprite previewSprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (previewSprite != null)
                {
                    childImg.sprite = previewSprite;
                    childImg.color = Color.white;
                    EditorUtility.SetDirty(childImg);
                }
            }

            Button btn = card.GetComponent<Button>();
            if (btn == null)
                btn = card.gameObject.AddComponent<Button>();

            btn.targetGraphic = childImg != null ? (Graphic)childImg : rootImg;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.85f, 1f, 0.92f, 1f);
            colors.pressedColor = new Color(0.65f, 0.85f, 0.78f, 1f);
            btn.colors = colors;

            while (btn.onClick.GetPersistentEventCount() > 0)
                UnityEventTools.RemovePersistentListener(btn.onClick, 0);

            if (buttonAudio != null)
                UnityEventTools.AddVoidPersistentListener(btn.onClick, buttonAudio.Play);

            UnityEventTools.AddStringPersistentListener(btn.onClick, menuManager.LoadLevel, sceneName);

            EditorUtility.SetDirty(btn);
            wiredCount++;
        }

        EditorSceneManager.MarkSceneDirty(mainMenu);
        EditorSceneManager.SaveScene(mainMenu);
        AssetDatabase.SaveAssets();

        Debug.Log($"[MainMenuLevelMapWirer] Wired {wiredCount}/5 Level Map cards with preview images in MainMenu.unity and enabled all 5 levels in Build Settings!");
    }

    private static void CaptureMissingLevelScreenshots()
    {
        const int width = 1280;
        const int height = 720;

        for (int i = 2; i < LevelMappings.Length; i++)
        {
            var (_, _, scenePath, screenshotFile, camPos) = LevelMappings[i];
            string assetPath = $"{LevelMapArtFolder}/{screenshotFile}";

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Camera cam = Camera.main ?? Object.FindObjectOfType<Camera>();
            if (cam == null) continue;

            // Temporarily hide UI canvases so preview looks clean like level1 ss.png
            var canvases = Object.FindObjectsOfType<Canvas>(false);
            foreach (var c in canvases) c.enabled = false;

            Vector3 prevPos = cam.transform.position;
            float prevSize = cam.orthographicSize;
            RenderTexture prevTarget = cam.targetTexture;

            cam.transform.position = camPos;
            cam.orthographicSize = 5.5f;

            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = prevTarget;
            cam.transform.position = prevPos;
            cam.orthographicSize = prevSize;
            RenderTexture.active = prevActive;
            Object.DestroyImmediate(rt);

            foreach (var c in canvases) c.enabled = true;

            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string fullPath = Path.GetFullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }

            Debug.Log($"[MainMenuLevelMapWirer] Captured in-game Level Map preview: {assetPath}");
        }
    }

    [MenuItem("Tools/Pie-Verse/Reset Level Unlocks (Only Level 1)")]
    public static void ResetLevelUnlocks()
    {
        LevelProgress.ResetProgress();
        Debug.Log("[LevelProgress] Reset progress — only Level 1 is unlocked (set LevelProgress.DevUnlockAll = false to enforce).");
    }

    [MenuItem("Tools/Pie-Verse/Unlock All Levels (Debug)")]
    public static void UnlockAllLevelsDebug()
    {
        LevelProgress.UnlockLevel(LevelProgress.TotalLevels);
        Debug.Log("[LevelProgress] Debug: All 5 levels unlocked.");
    }

    private static void EnsureAllCampaignScenesInBuildSettings()
    {
        var list = EditorBuildSettings.scenes.ToList();

        void EnableOrAdd(string path)
        {
            int idx = list.FindIndex(s => s.path == path);
            if (idx >= 0) list[idx].enabled = true;
            else list.Add(new EditorBuildSettingsScene(path, true));
        }

        EnableOrAdd(MainMenuScenePath);
        foreach (var (_, _, path, _, _) in LevelMappings)
            EnableOrAdd(path);

        EditorBuildSettings.scenes = list.ToArray();
    }
}
