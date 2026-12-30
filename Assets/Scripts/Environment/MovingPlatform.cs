using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour
{
    public Vector3 moveOffset = new Vector3(4f, 0f, 0f);
    public float speed = 2.2f;
    public float waitTime = 0.5f;

    private Vector3 pointA;
    private Vector3 pointB;
    private Vector3 target;
    private float waitTimer;

    private void Start()
    {
        pointA = transform.position;
        pointB = pointA + moveOffset;
        target = pointB;
    }

    private void FixedUpdate()
    {
        if (waitTimer > 0f)
        {
            waitTimer -= Time.fixedDeltaTime;
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.fixedDeltaTime);
        if (Vector3.Distance(transform.position, target) < 0.05f)
        {
            target = (target == pointB) ? pointA : pointB;
            waitTimer = waitTime;
        }
    }
}
