using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DoorTrigger : MonoBehaviour
{
    public Animator doorAnimator;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && doorAnimator != null)
        {
            doorAnimator.SetBool("isOpen", true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && doorAnimator != null)
        {
            doorAnimator.SetBool("isOpen", false);
        }
    }
}

