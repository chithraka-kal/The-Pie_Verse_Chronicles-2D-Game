using Cinemachine;
using UnityEngine;

public class BossArenaController : MonoBehaviour
{
    [Header("Arena Wiring")]
    public BossController boss;
    public GameObject entranceBarrier;
    public GameObject exitPortal;
    public CinemachineVirtualCamera bossCamera;

    [Header("Audio")]
    public AudioClip bossMusic;

    [Header("Reset Bounds")]
    public float arenaMinX = 588f;

    private bool fightStarted;
    private bool fightCompleted;
    private Transform playerTransform;
    private AudioSource sceneMusicSource;
    private AudioClip previousMusicClip;
    private int defaultBossCamPriority = 5;

    private void Start()
    {
        if (entranceBarrier != null) entranceBarrier.SetActive(false);
        if (exitPortal != null) exitPortal.SetActive(false);

        if (bossCamera != null)
        {
            defaultBossCamPriority = bossCamera.Priority;
            bossCamera.Priority = 5;
        }

        if (boss != null)
            boss.OnDefeated += HandleBossDefeated;

        GameObject musicObj = GameObject.Find("Music");
        if (musicObj != null)
            sceneMusicSource = musicObj.GetComponent<AudioSource>();
    }

    private void OnDestroy()
    {
        if (boss != null)
            boss.OnDefeated -= HandleBossDefeated;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (fightStarted || fightCompleted) return;
        if (!other.CompareTag("Player")) return;

        playerTransform = other.transform;
        StartBossFight();
    }

    private void Update()
    {
        // If player died & respawned outside the arena at the checkpoint, cleanly reset the fight!
        if (fightStarted && !fightCompleted && playerTransform != null)
        {
            if (playerTransform.position.x < arenaMinX - 2f)
            {
                ResetBossFight();
            }
        }
    }

    private void StartBossFight()
    {
        fightStarted = true;
        if (entranceBarrier != null) entranceBarrier.SetActive(true);
        if (bossCamera != null) bossCamera.Priority = 25;

        if (sceneMusicSource != null && bossMusic != null && sceneMusicSource.clip != bossMusic)
        {
            previousMusicClip = sceneMusicSource.clip;
            sceneMusicSource.clip = bossMusic;
            sceneMusicSource.Play();
        }

        if (boss != null)
        {
            boss.ActivateBoss(playerTransform);
            BossHealthBarUI.EnsureExists().Show(boss);
        }
    }

    private void ResetBossFight()
    {
        fightStarted = false;
        if (entranceBarrier != null) entranceBarrier.SetActive(false);
        if (bossCamera != null) bossCamera.Priority = defaultBossCamPriority;

        if (sceneMusicSource != null && previousMusicClip != null)
        {
            sceneMusicSource.clip = previousMusicClip;
            sceneMusicSource.Play();
        }

        if (boss != null) boss.ResetBoss();
        if (BossHealthBarUI.Instance != null) BossHealthBarUI.Instance.Hide();
    }

    private void HandleBossDefeated()
    {
        fightCompleted = true;
        fightStarted = false;

        if (entranceBarrier != null) entranceBarrier.SetActive(false);
        if (exitPortal != null) exitPortal.SetActive(true);
        if (bossCamera != null) bossCamera.Priority = defaultBossCamPriority;

        if (sceneMusicSource != null && previousMusicClip != null)
        {
            sceneMusicSource.clip = previousMusicClip;
            sceneMusicSource.Play();
        }

        if (BossHealthBarUI.Instance != null) BossHealthBarUI.Instance.Hide();
    }
}
