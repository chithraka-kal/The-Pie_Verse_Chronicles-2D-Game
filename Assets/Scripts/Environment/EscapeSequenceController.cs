using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;

public class EscapeSequenceController : MonoBehaviour
{
    [Header("Trigger & Timer")]
    public BossController boss;
    public float escapeTimeSeconds = 75f;
    public AudioClip alarmClip;

    [Header("Optional Flashing Red Lights")]
    public Light2D[] warningLights;

    private bool isEscaping;
    private float timeRemaining;
    private GameObject hudRoot;
    private TMP_Text timerText;
    private AudioSource alarmSource;
    private Transform player;

    private void Start()
    {
        if (boss != null)
            boss.OnDefeated += StartEscapeSequence;

        var pc = FindObjectOfType<PlayerController>();
        if (pc != null) player = pc.transform;

        if (alarmClip != null)
        {
            alarmSource = gameObject.AddComponent<AudioSource>();
            alarmSource.clip = alarmClip;
            alarmSource.loop = true;
            alarmSource.volume = 0.35f;
            alarmSource.playOnAwake = false;
        }

        SetWarningLights(false);
    }

    private void OnDestroy()
    {
        if (boss != null)
            boss.OnDefeated -= StartEscapeSequence;
    }

    public void StartEscapeSequence()
    {
        if (isEscaping) return;
        isEscaping = true;
        timeRemaining = escapeTimeSeconds;

        EnsureEscapeHUD();
        if (hudRoot != null) hudRoot.SetActive(true);
        if (alarmSource != null) alarmSource.Play();
        SetWarningLights(true);

        Debug.Log("[EscapeSequence] TUNNEL COLLAPSING! Run to the surface exit!");
    }

    private void Update()
    {
        if (!isEscaping) return;

        timeRemaining -= Time.deltaTime;

        // Pulse warning lights in red emergency strobe
        if (warningLights != null)
        {
            float pulse = (Mathf.Sin(Time.time * 7f) + 1f) * 0.5f;
            for (int i = 0; i < warningLights.Length; i++)
            {
                if (warningLights[i] != null)
                    warningLights[i].intensity = 0.8f + pulse * 1.8f;
            }
        }

        if (timerText != null)
        {
            float clamped = Mathf.Max(0f, timeRemaining);
            timerText.text = $"TUNNEL COLLAPSING! RUN TO THE EXIT:  {clamped:00.0}s";
            timerText.color = (Mathf.Sin(Time.time * 8f) > 0f)
                ? new Color(1f, 0.25f, 0.25f, 1f)
                : new Color(1f, 0.92f, 0.35f, 1f);
        }

        if (timeRemaining <= 0f)
        {
            // Time ran out — reset timer and trigger player respawn!
            timeRemaining = escapeTimeSeconds;
            if (player != null)
            {
                var dmg = player.GetComponent<Damageable>();
                if (dmg != null) dmg.Hit(100, Vector2.zero);
            }
        }
    }

    private void SetWarningLights(bool active)
    {
        if (warningLights == null) return;
        for (int i = 0; i < warningLights.Length; i++)
        {
            if (warningLights[i] != null)
                warningLights[i].enabled = active;
        }
    }

    private void EnsureEscapeHUD()
    {
        if (hudRoot != null) return;

        Canvas canvas = GameObject.Find("GameCanvas")?.GetComponent<Canvas>() ?? FindObjectOfType<Canvas>();
        if (canvas == null) return;

        hudRoot = new GameObject("EscapeTimerPanel");
        hudRoot.transform.SetParent(canvas.transform, false);
        var rect = hudRoot.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -24f);
        rect.sizeDelta = new Vector2(560f, 46f);

        var bg = hudRoot.AddComponent<Image>();
        bg.color = new Color(0.18f, 0.02f, 0.04f, 0.88f);

        GameObject txtObj = new GameObject("EscapeTimerText");
        txtObj.transform.SetParent(hudRoot.transform, false);
        var tRect = txtObj.AddComponent<RectTransform>();
        tRect.anchorMin = Vector2.zero;
        tRect.anchorMax = Vector2.one;
        tRect.offsetMin = new Vector2(12f, 0f);
        tRect.offsetMax = new Vector2(-12f, 0f);

        timerText = txtObj.AddComponent<TextMeshProUGUI>();
        timerText.fontSize = 20;
        timerText.fontStyle = FontStyles.Bold;
        timerText.alignment = TextAlignmentOptions.Center;
        timerText.color = Color.red;
    }
}
