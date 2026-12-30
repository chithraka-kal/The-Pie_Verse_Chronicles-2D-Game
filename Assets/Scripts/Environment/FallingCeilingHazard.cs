using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class FallingCeilingHazard : MonoBehaviour
{
    public int damage = 25;
    public float triggerRangeX = 3.2f;
    public float triggerRangeY = 12f;
    public float shakeDuration = 0.35f;
    public float resetDelay = 3.5f;

    private Rigidbody2D rb;
    private Vector3 startPos;
    private Transform player;
    private bool triggered;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        startPos = transform.position;

        var pc = FindObjectOfType<PlayerController>();
        if (pc != null) player = pc.transform;
    }

    private void Update()
    {
        if (triggered || player == null) return;

        float dx = Mathf.Abs(player.position.x - transform.position.x);
        float dy = transform.position.y - player.position.y;
        if (dx <= triggerRangeX && dy > 0f && dy <= triggerRangeY)
        {
            StartCoroutine(FallAndReset());
        }
    }

    private IEnumerator FallAndReset()
    {
        triggered = true;
        float t = shakeDuration;
        while (t > 0f)
        {
            transform.position = startPos + new Vector3(Random.Range(-0.12f, 0.12f), 0f, 0f);
            t -= Time.deltaTime;
            yield return null;
        }
        transform.position = startPos;

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 2.6f;

        yield return new WaitForSeconds(resetDelay);

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        transform.position = startPos;
        triggered = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            var dmg = other.GetComponent<Damageable>();
            if (dmg != null)
                dmg.Hit(damage, new Vector2(0f, -2f));
        }
    }
}
