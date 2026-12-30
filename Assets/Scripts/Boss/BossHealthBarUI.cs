using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BossHealthBarUI : MonoBehaviour
{
    public static BossHealthBarUI Instance { get; private set; }

    private GameObject barRoot;
    private Image fillImage;
    private TMP_Text titleText;
    private TMP_Text hpText;
    private BossController currentBoss;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) { Destroy(gameObject); return; }
    }

    public static BossHealthBarUI EnsureExists()
    {
        if (Instance != null) return Instance;

        Canvas canvas = FindTargetCanvas();
        GameObject host = new GameObject("BossHealthBarUI");
        if (canvas != null) host.transform.SetParent(canvas.transform, false);

        BossHealthBarUI ui = host.AddComponent<BossHealthBarUI>();
        ui.BuildUI(host.transform);
        return ui;
    }

    private static Canvas FindTargetCanvas()
    {
        GameObject gc = GameObject.Find("GameCanvas");
        if (gc != null)
        {
            Canvas c = gc.GetComponent<Canvas>();
            if (c != null) return c;
        }
        Canvas any = Object.FindObjectOfType<Canvas>();
        if (any != null) return any;

        GameObject go = new GameObject("BossHUDCanvas");
        Canvas created = go.AddComponent<Canvas>();
        created.renderMode = RenderMode.ScreenSpaceOverlay;
        go.AddComponent<CanvasScaler>();
        go.AddComponent<GraphicRaycaster>();
        return created;
    }

    private void BuildUI(Transform parent)
    {
        barRoot = new GameObject("BossBarPanel");
        barRoot.transform.SetParent(parent, false);
        var rootRect = barRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 1f);
        rootRect.anchorMax = new Vector2(0.5f, 1f);
        rootRect.pivot = new Vector2(0.5f, 1f);
        rootRect.anchoredPosition = new Vector2(0f, -22f);
        rootRect.sizeDelta = new Vector2(540f, 58f);

        var bg = barRoot.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.06f, 0.10f, 0.85f);

        // Title
        GameObject titleObj = new GameObject("BossName");
        titleObj.transform.SetParent(barRoot.transform, false);
        var titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 0.52f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(14f, 0f);
        titleRect.offsetMax = new Vector2(-14f, -2f);

        titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.fontSize = 20;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Left;
        titleText.color = new Color(1f, 0.92f, 0.72f, 1f);

        // Bar Track
        GameObject trackObj = new GameObject("BarTrack");
        trackObj.transform.SetParent(barRoot.transform, false);
        var trackRect = trackObj.AddComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 0.12f);
        trackRect.anchorMax = new Vector2(1f, 0.48f);
        trackRect.offsetMin = new Vector2(14f, 0f);
        trackRect.offsetMax = new Vector2(-14f, 0f);
        var trackImg = trackObj.AddComponent<Image>();
        trackImg.color = new Color(0.18f, 0.14f, 0.20f, 1f);

        // Bar Fill
        GameObject fillObj = new GameObject("BarFill");
        fillObj.transform.SetParent(trackObj.transform, false);
        var fillRect = fillObj.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fillImage = fillObj.AddComponent<Image>();
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.color = new Color(0.92f, 0.18f, 0.26f, 1f);

        // HP Readout
        GameObject hpObj = new GameObject("BossHPText");
        hpObj.transform.SetParent(barRoot.transform, false);
        var hpRect = hpObj.AddComponent<RectTransform>();
        hpRect.anchorMin = new Vector2(0f, 0.52f);
        hpRect.anchorMax = new Vector2(1f, 1f);
        hpRect.offsetMin = new Vector2(14f, 0f);
        hpRect.offsetMax = new Vector2(-14f, -2f);

        hpText = hpObj.AddComponent<TextMeshProUGUI>();
        hpText.fontSize = 18;
        hpText.alignment = TextAlignmentOptions.Right;
        hpText.color = Color.white;

        barRoot.SetActive(false);
    }

    public void Show(BossController boss)
    {
        currentBoss = boss;
        if (barRoot == null) BuildUI(transform);
        barRoot.SetActive(true);
        UpdateBar();
    }

    public void Hide()
    {
        currentBoss = null;
        if (barRoot != null) barRoot.SetActive(false);
    }

    private void Update()
    {
        if (currentBoss != null && barRoot != null && barRoot.activeSelf)
            UpdateBar();
    }

    private void UpdateBar()
    {
        if (currentBoss == null || currentBoss.Damageable == null) return;
        int hp = Mathf.Max(0, currentBoss.Damageable.Health);
        int maxHp = Mathf.Max(1, currentBoss.Damageable.MaxHealth);
        float pct = hp / (float)maxHp;

        if (titleText != null)
            titleText.text = currentBoss.IsPhaseTwo ? $"{currentBoss.bossName}  [ENRAGED]" : currentBoss.bossName;
        if (hpText != null)
            hpText.text = $"{hp} / {maxHp}";
        if (fillImage != null)
        {
            fillImage.fillAmount = pct;
            fillImage.color = currentBoss.IsPhaseTwo
                ? new Color(1f, 0.35f, 0.12f, 1f)
                : new Color(0.92f, 0.18f, 0.26f, 1f);
        }
    }
}
