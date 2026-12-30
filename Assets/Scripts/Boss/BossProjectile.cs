using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class BossProjectile : MonoBehaviour
{
    public int damage = 20;
    public float speed = 7f;
    public float lifetime = 4f;
    public Vector2 direction = Vector2.left;

    private Rigidbody2D rb;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.velocity = direction.normalized * speed;
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Damageable dmg = other.GetComponent<Damageable>();
            if (dmg != null)
            {
                Vector2 kb = new Vector2(Mathf.Sign(direction.x) * 4f, 2f);
                dmg.Hit(damage, kb);
            }
            Destroy(gameObject);
        }
        else if (other.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            Destroy(gameObject);
        }
    }
}
