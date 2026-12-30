using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SESTeammateNPC : MonoBehaviour
{
    [Header("SES Teammate Info")]
    public string teammateName = "SES Teammate";
    public SESToolType toolToGrant = SESToolType.Torch;
    public string toolDisplayName = "High-Beam Torch (Press F / Torch Key)";
    public Dialogue dialogue;

    private bool hasInteracted;
    private Vector3 basePos;

    private void Start()
    {
        basePos = transform.position;
    }

    private void Update()
    {
        // Gentle idle breathing bob
        float y = Mathf.Sin(Time.time * 2.5f) * 0.06f;
        transform.position = basePos + new Vector3(0f, y, 0f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasInteracted || !other.CompareTag("Player")) return;
        hasInteracted = true;

        PlayerTools.UnlockTool(toolToGrant);

        if (dialogue != null && dialogue.dialogueLines != null && dialogue.dialogueLines.Count > 0 && DialogueManager.Instance != null)
        {
            DialogueManager.Instance.StartDialogue(dialogue);
        }

        StartCoroutine(ShowToolBannerRoutine());
    }

    private IEnumerator ShowToolBannerRoutine()
    {
        Canvas canvas = GameObject.Find("GameCanvas")?.GetComponent<Canvas>() ?? FindObjectOfType<Canvas>();
        if (canvas == null) yield break;

        GameObject banner = new GameObject("ToolUnlockedBanner");
        banner.transform.SetParent(canvas.transform, false);
        var rect = banner.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.82f);
        rect.anchorMax = new Vector2(0.5f, 0.82f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(620f, 54f);

        var bg = banner.AddComponent<Image>();
        bg.color = new Color(0.04f, 0.14f, 0.18f, 0.92f);

        GameObject txtObj = new GameObject("ToolBannerText");
        txtObj.transform.SetParent(banner.transform, false);
        var tRect = txtObj.AddComponent<RectTransform>();
        tRect.anchorMin = Vector2.zero;
        tRect.anchorMax = Vector2.one;
        tRect.offsetMin = new Vector2(14f, 0f);
        tRect.offsetMax = new Vector2(-14f, 0f);

        var txt = txtObj.AddComponent<TextMeshProUGUI>();
        txt.text = $"SES TOOL ACQUIRED:  {toolDisplayName}";
        txt.fontSize = 20;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = new Color(0.35f, 1f, 0.82f, 1f);

        yield return new WaitForSeconds(4.5f);
        if (banner != null) Destroy(banner);
    }
}
