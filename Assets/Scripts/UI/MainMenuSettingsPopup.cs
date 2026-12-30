using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using TMPro;

[Serializable]
public class RemoteVersionInfo
{
    public string latestVersion;
    public string downloadUrl;
    public string releaseNotes;
}

public class MainMenuSettingsPopup : MonoBehaviour
{
    private const string VersionCheckUrl = "https://chithraka-dev.netlify.app/pie-verse/version.json";
    private const string DefaultItchUrl = "https://chithraka-dev.netlify.app/pie-verse";

    private GameObject popupPanel;
    private GameObject updateBadge;
    private GameObject updateButtonObj;
    private TMP_Text statusText;
    private TMP_Text updateBtnLabel;
    private RectTransform popupRect;
    private AudioSource buttonAudio;

    private bool isOpen;
    private bool updateAvailable;
    private string downloadUrl = DefaultItchUrl;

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
        StartCoroutine(CheckForUpdatesRoutine());
    }

    private void BuildSettingsUI()
    {
        Canvas canvas = FindTargetCanvas();
        if (canvas == null) return;

        // 1. Bottom-Right Round Settings Wheel Button (stationary)
        GameObject btnObj = new GameObject("SettingsWheelButton");
        btnObj.transform.SetParent(canvas.transform, false);
        var gearRect = btnObj.AddComponent<RectTransform>();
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

        // Notification dot on top-right of wheel (hidden until an update is found)
        updateBadge = new GameObject("UpdateBadge");
        updateBadge.transform.SetParent(btnObj.transform, false);
        var badgeRect = updateBadge.AddComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(1f, 1f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(0.5f, 0.5f);
        badgeRect.anchoredPosition = new Vector2(-6f, -6f);
        badgeRect.sizeDelta = new Vector2(20f, 20f);

        Image badgeImg = updateBadge.AddComponent<Image>();
        badgeImg.color = new Color(0.18f, 0.92f, 0.45f, 1f);
        badgeImg.raycastTarget = false;

        CreateLabel(updateBadge.transform, "BadgeBang", "!", Vector2.zero, Vector2.one, 14, FontStyles.Bold, new Color(0.04f, 0.10f, 0.08f, 1f));
        updateBadge.SetActive(false);

        // 2. Version & Update Popup Card (anchored above Settings Wheel)
        popupPanel = new GameObject("VersionSettingsPopup");
        popupPanel.transform.SetParent(canvas.transform, false);
        popupRect = popupPanel.AddComponent<RectTransform>();
        popupRect.anchorMin = new Vector2(1f, 0f);
        popupRect.anchorMax = new Vector2(1f, 0f);
        popupRect.pivot = new Vector2(1f, 0f);
        popupRect.anchoredPosition = new Vector2(-24f, 96f);
        popupRect.sizeDelta = new Vector2(300f, 136f);

        Image popBg = popupPanel.AddComponent<Image>();
        popBg.color = new Color(0.06f, 0.08f, 0.14f, 0.95f);

        var popOutline = popupPanel.AddComponent<Outline>();
        popOutline.effectColor = new Color(0.45f, 1f, 0.88f, 0.8f);
        popOutline.effectDistance = new Vector2(2f, -2f);

        CreateLabel(popupPanel.transform, "GameTitleText", "The Pie-Verse Chronicles",
            new Vector2(0f, 0.72f), new Vector2(1f, 0.96f), 18, FontStyles.Bold, new Color(0.45f, 1f, 0.88f, 1f));

        string ver = string.IsNullOrEmpty(Application.version) ? "1.0" : Application.version;
        CreateLabel(popupPanel.transform, "VersionText", $"Version  v{ver}",
            new Vector2(0f, 0.46f), new Vector2(1f, 0.72f), 20, FontStyles.Bold, Color.white);

        statusText = CreateLabel(popupPanel.transform, "UpdateStatusText", "Checking for updates...",
            new Vector2(0f, 0.24f), new Vector2(1f, 0.46f), 14, FontStyles.Normal, new Color(0.76f, 0.82f, 0.92f, 0.9f));

        // 3. "Update Now" Button (ONLY shown when a newer version is detected online!)
        updateButtonObj = new GameObject("UpdateNowButton");
        updateButtonObj.transform.SetParent(popupPanel.transform, false);
        var ubRect = updateButtonObj.AddComponent<RectTransform>();
        ubRect.anchorMin = new Vector2(0.10f, 0.05f);
        ubRect.anchorMax = new Vector2(0.90f, 0.25f);
        ubRect.offsetMin = Vector2.zero;
        ubRect.offsetMax = Vector2.zero;

        Image ubImg = updateButtonObj.AddComponent<Image>();
        ubImg.color = new Color(0.14f, 0.78f, 0.42f, 1f);

        Button ubBtn = updateButtonObj.AddComponent<Button>();
        ubBtn.targetGraphic = ubImg;
        var ubColors = ubBtn.colors;
        ubColors.normalColor = new Color(0.14f, 0.78f, 0.42f, 1f);
        ubColors.highlightedColor = new Color(0.24f, 0.94f, 0.54f, 1f);
        ubColors.pressedColor = new Color(0.10f, 0.58f, 0.30f, 1f);
        ubBtn.colors = ubColors;
        ubBtn.onClick.AddListener(OnClickUpdateNow);

        updateBtnLabel = CreateLabel(updateButtonObj.transform, "UpdateBtnLabel", "Update Available!",
            Vector2.zero, Vector2.one, 15, FontStyles.Bold, new Color(0.03f, 0.10f, 0.06f, 1f));

        updateButtonObj.SetActive(false);
        popupPanel.SetActive(false);
    }

    private IEnumerator CheckForUpdatesRoutine()
    {
        // Fast silent exit if device has no internet connection (offline-first!)
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            SetStatus("Offline mode", new Color(0.70f, 0.74f, 0.82f, 0.85f));
            yield break;
        }

        using (UnityWebRequest req = UnityWebRequest.Get(VersionCheckUrl))
        {
            req.timeout = 4;
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                SetStatus("Offline mode", new Color(0.70f, 0.74f, 0.82f, 0.85f));
                yield break;
            }

            try
            {
                RemoteVersionInfo info = JsonUtility.FromJson<RemoteVersionInfo>(req.downloadHandler.text);
                if (info == null || string.IsNullOrEmpty(info.latestVersion))
                {
                    SetStatus("Up to date", new Color(0.45f, 1f, 0.75f, 0.9f));
                    yield break;
                }

                string currentVer = string.IsNullOrEmpty(Application.version) ? "1.0" : Application.version;
                if (IsNewerVersion(info.latestVersion, currentVer))
                {
                    updateAvailable = true;
                    downloadUrl = string.IsNullOrEmpty(info.downloadUrl) ? DefaultItchUrl : info.downloadUrl;

                    SetStatus($"New version v{info.latestVersion} available!", new Color(0.35f, 1f, 0.65f, 1f));
                    if (updateBtnLabel != null) updateBtnLabel.text = $"Download v{info.latestVersion}";
                    if (updateBadge != null) updateBadge.SetActive(true);
                    if (updateButtonObj != null) updateButtonObj.SetActive(true);
                    if (popupRect != null) popupRect.sizeDelta = new Vector2(300f, 178f);
                }
                else
                {
                    SetStatus("You're up to date", new Color(0.45f, 1f, 0.75f, 0.9f));
                }
            }
            catch
            {
                SetStatus("Offline mode", new Color(0.70f, 0.74f, 0.82f, 0.85f));
            }
        }
    }

    private static bool IsNewerVersion(string remote, string local)
    {
        string[] rParts = remote.Trim().TrimStart('v', 'V').Split('.');
        string[] lParts = local.Trim().TrimStart('v', 'V').Split('.');
        int maxLen = Mathf.Max(rParts.Length, lParts.Length);

        for (int i = 0; i < maxLen; i++)
        {
            int rVal = (i < rParts.Length && int.TryParse(rParts[i], out int rv)) ? rv : 0;
            int lVal = (i < lParts.Length && int.TryParse(lParts[i], out int lv)) ? lv : 0;
            if (rVal > lVal) return true;
            if (rVal < lVal) return false;
        }
        return false;
    }

    private void SetStatus(string msg, Color color)
    {
        if (statusText == null) return;
        statusText.text = msg;
        statusText.color = color;
    }

    private void TogglePopup()
    {
        if (buttonAudio != null) buttonAudio.Play();

        isOpen = !isOpen;
        if (popupPanel != null)
            popupPanel.SetActive(isOpen);
    }

    private void OnClickUpdateNow()
    {
        if (buttonAudio != null) buttonAudio.Play();
        if (updateAvailable && !string.IsNullOrEmpty(downloadUrl))
            Application.OpenURL(downloadUrl);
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

    private static TMP_Text CreateLabel(Transform parent, string name, string text, Vector2 anchorMin, Vector2 anchorMax, float fontSize, FontStyles style, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        var rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = new Vector2(12f, 0f);
        rect.offsetMax = new Vector2(-12f, 0f);

        var tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        return tmp;
    }
}
