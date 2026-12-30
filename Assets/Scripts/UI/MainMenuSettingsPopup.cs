using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuSettingsPopup : MonoBehaviour
{
    private GameObject popupPanel;
    private RectTransform gearRect;
    private AudioSource buttonAudio;
    private bool isOpen;

    public static void EnsureAttached(MenuManager menuManager)
    {
        if (menuManager == null) return;
        if (menuManager.GetComponent<MainMenuSettingsPopup>() != null) return;
        menuManager.gameObject.AddComponent<MainMenuSettingsPopup>();
    }

    private void Start()
    {
        GameObject audioObj = GameObject.Find("Button Audio");
        if (audioObj != null)
            buttonAudio = audioObj.GetComponent<AudioSource>();

        BuildSettingsUI();
    }

    private void BuildSettingsUI()
    {
        Canvas canvas = FindTargetCanvas();
        if (canvas == null) return;

        // 1. Bottom-Right Round Settings Wheel Button
        GameObject btnObj = new GameObject("SettingsWheelButton");
        btnObj.transform.SetParent(canvas.transform, false);
        gearRect = btnObj.AddComponent<RectTransform>();
        gearRect.anchorMin = new Vector2(1f, 0f);
        gearRect.anchorMax = new Vector2(1f, 0f);
        gearRect.pivot = new Vector2(0.5f, 0.5f);
        gearRect.anchoredPosition = new Vector2(-54f, 54f);
        gearRect.sizeDelta = new Vector2(60f, 60f);

        Image gearImg = btnObj.AddComponent<Image>();
        Sprite gearSprite = LoadGearSprite();
        if (gearSprite != null)
            gearImg.sprite = gearSprite;
        gearImg.preserveAspect = true;
        gearImg.color = Color.white;

        Button gearBtn = btnObj.AddComponent<Button>();
        gearBtn.targetGraphic = gearImg;
        var colors = gearBtn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.75f, 1f, 0.94f, 1f);
        colors.pressedColor = new Color(0.55f, 0.85f, 0.80f, 1f);
        gearBtn.colors = colors;
        gearBtn.onClick.AddListener(TogglePopup);

        // 2. Version Info Popup Card (anchored right above the Settings Wheel)
        popupPanel = new GameObject("VersionSettingsPopup");
        popupPanel.transform.SetParent(canvas.transform, false);
        var popRect = popupPanel.AddComponent<RectTransform>();
        popRect.anchorMin = new Vector2(1f, 0f);
        popRect.anchorMax = new Vector2(1f, 0f);
        popRect.pivot = new Vector2(1f, 0f);
        popRect.anchoredPosition = new Vector2(-24f, 96f);
        popRect.sizeDelta = new Vector2(280f, 118f);

        Image popBg = popupPanel.AddComponent<Image>();
        popBg.color = new Color(0.06f, 0.08f, 0.14f, 0.95f);

        var popOutline = popupPanel.AddComponent<Outline>();
        popOutline.effectColor = new Color(0.45f, 1f, 0.88f, 0.8f);
        popOutline.effectDistance = new Vector2(2f, -2f);

        // Title Text
        CreateLabel(popupPanel.transform, "GameTitleText", "The Pie-Verse Chronicles",
            new Vector2(0f, 0.62f), new Vector2(1f, 0.94f), 18, FontStyles.Bold, new Color(0.45f, 1f, 0.88f, 1f));

        // Version Tag (reads directly from Project Settings -> Player -> Version)
        string ver = string.IsNullOrEmpty(Application.version) ? "1.0" : Application.version;
        CreateLabel(popupPanel.transform, "VersionText", $"Version  v{ver}",
            new Vector2(0f, 0.30f), new Vector2(1f, 0.62f), 20, FontStyles.Bold, Color.white);

        // Subtle Footer
        CreateLabel(popupPanel.transform, "TeamTagText", "SES Team Edition",
            new Vector2(0f, 0.06f), new Vector2(1f, 0.30f), 13, FontStyles.Normal, new Color(0.72f, 0.78f, 0.88f, 0.85f));

        popupPanel.SetActive(false);
    }

    private void TogglePopup()
    {
        if (buttonAudio != null) buttonAudio.Play();

        isOpen = !isOpen;
        if (popupPanel != null)
            popupPanel.SetActive(isOpen);
    }

    private static Sprite LoadGearSprite()
    {
        Texture2D tex = Resources.Load<Texture2D>("UI/settings_gear");
        if (tex == null) return null;
        tex.filterMode = FilterMode.Point;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f);
    }

    private static Canvas FindTargetCanvas()
    {
        Canvas[] canvases = FindObjectsOfType<Canvas>();
        foreach (var c in canvases)
        {
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                return c;
        }
        return canvases.Length > 0 ? canvases[0] : null;
    }

    private static void CreateLabel(Transform parent, string name, string text, Vector2 anchorMin, Vector2 anchorMax, float fontSize, FontStyles style, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        var rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = new Vector2(14f, 0f);
        rect.offsetMax = new Vector2(-14f, 0f);

        var tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
    }
}
