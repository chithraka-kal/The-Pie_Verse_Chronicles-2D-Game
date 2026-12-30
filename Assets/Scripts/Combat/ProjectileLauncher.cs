using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProjectileLauncher : MonoBehaviour
{
    public Transform launchPoint;
    public GameObject projectilePrefab;

    public void FireProjectile()
    {
       GameObject projectile = Instantiate(projectilePrefab, launchPoint.position, projectilePrefab.transform.rotation);
       Vector3 origScale = projectile.transform.localScale;

        // Flip the projectile facing direction based on character facing direction
        float facingSign = transform.localScale.x >= 0f ? 1f : -1f;
        projectile.transform.localScale = new Vector3(
            Mathf.Abs(origScale.x) * facingSign,
            origScale.y,
            origScale.z
        );
    }
}
