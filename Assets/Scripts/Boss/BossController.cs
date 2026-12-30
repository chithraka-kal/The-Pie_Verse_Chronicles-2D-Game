using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Damageable))]
public class BossController : MonoBehaviour
{
    [Header("Identity & Stats")]
    public string bossName = "Ancient Guardian";
    public int maxHealth = 400;
    public int contactDamage = 25;
    public Vector2 contactKnockback = new Vector2(5f, 3f);

    [Header("Movement & Attacks")]
    public float moveSpeed = 3.2f;
    public float dashSpeed = 9.5f;
    public float leapForceY = 9.5f;
    public float attackInterval = 2.4f;
    public Sprite projectileSprite;
    public Color projectileTint = Color.cyan;
    public Color phase2Tint = new Color(1f, 0.55f, 0.55f, 1f);

    public event Action OnDefeated;

    public Damageable Damageable { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsDefeated { get; private set; }
    public bool IsPhaseTwo => Damageable != null && Damageable.Health <= Damageable.MaxHealth / 2;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Transform player;
    private Vector3 startPosition;
    private Vector3 startScale;
    private Color baseColor = Color.white;
    private Coroutine aiRoutine;
    private float hitCooldown;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        Damageable = GetComponent<Damageable>();
        sr = GetComponent<SpriteRenderer>();

        startPosition = transform.position;
        startScale = transform.localScale;
        if (sr != null) baseColor = sr.color;

        Damageable.MaxHealth = maxHealth;
        Damageable.Health = maxHealth;
        Damageable.damageableDeath.AddListener(HandleDeath);
    }

    private void OnDestroy()
    {
        if (Damageable != null)
            Damageable.damageableDeath.RemoveListener(HandleDeath);
    }

    public void ActivateBoss(Transform targetPlayer)
    {
        if (IsDefeated || IsActive) return;
        player = targetPlayer;
        IsActive = true;
        gameObject.SetActive(true);
        if (aiRoutine != null) StopCoroutine(aiRoutine);
        aiRoutine = StartCoroutine(BossAILoop());
    }

    public void ResetBoss()
    {
        if (IsDefeated) return;
        IsActive = false;
        if (aiRoutine != null) { StopCoroutine(aiRoutine); aiRoutine = null; }

        rb.velocity = Vector2.zero;
        transform.position = startPosition;
        transform.localScale = startScale;
        if (sr != null) sr.color = baseColor;

        Damageable.MaxHealth = maxHealth;
        Damageable.Health = maxHealth;
        Damageable.IsAlive = true;
    }

    private void Update()
    {
        if (hitCooldown > 0f) hitCooldown -= Time.deltaTime;
        if (sr != null && IsActive && !IsDefeated && IsPhaseTwo)
        {
            float pulse = (Mathf.Sin(Time.time * 8f) + 1f) * 0.5f;
            sr.color = Color.Lerp(baseColor, phase2Tint, 0.35f + pulse * 0.45f);
        }
    }

    private IEnumerator BossAILoop()
    {
        yield return new WaitForSeconds(0.6f);
        int patternIndex = 0;

        while (IsActive && !IsDefeated && Damageable.IsAlive)
        {
            if (player == null)
            {
                var pc = FindObjectOfType<PlayerController>();
                if (pc != null) player = pc.transform;
                yield return new WaitForSeconds(0.25f);
                continue;
            }

            float speedMult = IsPhaseTwo ? 1.35f : 1f;
            float interval = IsPhaseTwo ? attackInterval * 0.72f : attackInterval;

            // Approach player briefly
            float chaseTime = 0.9f;
            while (chaseTime > 0f && IsActive && !IsDefeated)
            {
                float dir = Mathf.Sign(player.position.x - transform.position.x);
                FaceDirection(dir);
                rb.velocity = new Vector2(dir * moveSpeed * speedMult, rb.velocity.y);
                chaseTime -= Time.deltaTime;
                yield return null;
            }
            rb.velocity = new Vector2(0f, rb.velocity.y);

            // Cycle 3 attack patterns: Dash -> Leap Slam -> Energy Volley (always in Phase 2, every 3rd in Phase 1)
            int choice = patternIndex % 3;
            patternIndex++;

            if (choice == 0)
                yield return StartCoroutine(PerformDashAttack(speedMult));
            else if (choice == 1)
                yield return StartCoroutine(PerformLeapSlam(speedMult));
            else
                yield return StartCoroutine(PerformEnergyVolley(IsPhaseTwo ? 3 : 1));

            yield return new WaitForSeconds(interval * 0.45f);
        }
    }

    private IEnumerator PerformDashAttack(float speedMult)
    {
        float dir = Mathf.Sign(player.position.x - transform.position.x);
        FaceDirection(dir);

        // Telegraph flash
        if (sr != null) sr.color = Color.white;
        yield return new WaitForSeconds(0.28f);
        if (sr != null) sr.color = baseColor;

        float t = 0.45f;
        while (t > 0f && IsActive && !IsDefeated)
        {
            rb.velocity = new Vector2(dir * dashSpeed * speedMult, rb.velocity.y);
            t -= Time.deltaTime;
            yield return null;
        }
        rb.velocity = new Vector2(0f, rb.velocity.y);
    }

    private IEnumerator PerformLeapSlam(float speedMult)
    {
        float dir = Mathf.Sign(player.position.x - transform.position.x);
        FaceDirection(dir);
        rb.velocity = new Vector2(dir * moveSpeed * 1.4f * speedMult, leapForceY);
        yield return new WaitForSeconds(0.75f);
    }

    private IEnumerator PerformEnergyVolley(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (!IsActive || IsDefeated || player == null) yield break;

            Vector2 dir = ((Vector2)player.position - (Vector2)transform.position).normalized;
            FaceDirection(Mathf.Sign(dir.x));

            GameObject proj = new GameObject($"{bossName}_Bolt");
            proj.transform.position = transform.position + new Vector3(Mathf.Sign(dir.x) * 1.2f, 0.3f, 0f);
            proj.transform.localScale = new Vector3(1.25f, 1.25f, 1f);

            var psr = proj.AddComponent<SpriteRenderer>();
            psr.sprite = projectileSprite != null ? projectileSprite : sr?.sprite;
            psr.color = projectileTint;
            psr.sortingLayerName = "Default";
            psr.sortingOrder = 6;

            var col = proj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.35f;

            proj.AddComponent<Rigidbody2D>();
            var bp = proj.AddComponent<BossProjectile>();
            bp.damage = Mathf.Max(15, contactDamage - 5);
            bp.speed = IsPhaseTwo ? 8.5f : 6.5f;
            bp.direction = dir;

            yield return new WaitForSeconds(0.22f);
        }
    }

    private void FaceDirection(float dir)
    {
        if (Mathf.Approximately(dir, 0f)) return;
        transform.localScale = new Vector3(Mathf.Abs(startScale.x) * (dir > 0 ? 1f : -1f), startScale.y, startScale.z);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!IsActive || IsDefeated || hitCooldown > 0f) return;
        if (collision.gameObject.CompareTag("Player"))
        {
            Damageable pDmg = collision.gameObject.GetComponent<Damageable>();
            if (pDmg != null)
            {
                float dir = Mathf.Sign(collision.transform.position.x - transform.position.x);
                pDmg.Hit(contactDamage, new Vector2(dir * contactKnockback.x, contactKnockback.y));
                hitCooldown = 0.65f;
            }
        }
    }

    private void HandleDeath()
    {
        if (IsDefeated) return;
        IsDefeated = true;
        IsActive = false;
        if (aiRoutine != null) { StopCoroutine(aiRoutine); aiRoutine = null; }
        rb.velocity = Vector2.zero;

        Debug.Log($"[BossController] {bossName} defeated!");
        OnDefeated?.Invoke();
        Destroy(gameObject, 0.6f);
    }
}
