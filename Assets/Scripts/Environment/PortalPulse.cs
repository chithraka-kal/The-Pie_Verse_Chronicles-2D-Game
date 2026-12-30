using UnityEngine;
using UnityEngine.Rendering.Universal;

public class PortalPulse : MonoBehaviour
{
    [SerializeField] private float bobAmplitude = 0.12f;
    [SerializeField] private float bobSpeed = 2.0f;
    [SerializeField] private float scalePulse = 0.04f;
    [SerializeField] private Light2D portalLight;
    [SerializeField] private float baseIntensity = 2.2f;
    [SerializeField] private float intensityVariance = 0.5f;

    private Vector3 startPos;
    private Vector3 baseScale;

    private void Start()
    {
        startPos = transform.position;
        baseScale = transform.localScale;
        if (portalLight == null)
            portalLight = GetComponentInChildren<Light2D>();
    }

    private void Update()
    {
        float t = Time.time * bobSpeed;
        float wave = Mathf.Sin(t);

        transform.position = startPos + new Vector3(0f, wave * bobAmplitude, 0f);
        float s = 1f + wave * scalePulse;
        transform.localScale = new Vector3(baseScale.x * s, baseScale.y * s, baseScale.z);

        if (portalLight != null)
            portalLight.intensity = baseIntensity + wave * intensityVariance;
    }
}
