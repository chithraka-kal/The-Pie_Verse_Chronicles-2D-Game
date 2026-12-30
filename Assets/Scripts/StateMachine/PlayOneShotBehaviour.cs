using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayOneShotBehaviour : StateMachineBehaviour
{
    public AudioClip soundToPlay;
    public float volume = 1f;
    public bool playOnEnter = true, playOnExit = false, playAfterDelay = false;

    // Delayed sound timer
    public float playDelay = 0.25f;
    private float timeSinceEntered = 0;
    private bool hasDelayedSoundPlayed = false;

    private void PlaySound(Animator animator)
    {
        if (soundToPlay == null) return;

        // Unity's AudioSource.PlayClipAtPoint forces 3D spatialBlend=1 and clamps volume to [0,1].
        // Since Main Camera (AudioListener) is at z=-10 while the 2D Player is at z=0,
        // 3D rolloff attenuated the sound to ~10% volume. Play 2D for Player (and wider minDistance for enemies).
        float clampedVol = Mathf.Clamp01(volume);
        bool isPlayer = animator.CompareTag("Player");

        GameObject tempObj = new GameObject($"OneShot_{soundToPlay.name}");
        tempObj.transform.position = animator.transform.position;

        AudioSource src = tempObj.AddComponent<AudioSource>();
        src.clip = soundToPlay;
        src.volume = clampedVol;
        src.spatialBlend = isPlayer ? 0f : 0.5f;
        src.minDistance = 12f;
        src.maxDistance = 35f;
        src.Play();

        Object.Destroy(tempObj, soundToPlay.length + 0.1f);
    }

    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (playOnEnter)
        {
            PlaySound(animator);
        }

        timeSinceEntered = 0;
        hasDelayedSoundPlayed = false;
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (playAfterDelay && !hasDelayedSoundPlayed)
        {
            timeSinceEntered += Time.deltaTime;
            if (timeSinceEntered > playDelay)
            {
                PlaySound(animator);
                hasDelayedSoundPlayed = true;
            }
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (playOnExit)
        {
            PlaySound(animator);
        }
    }
}
