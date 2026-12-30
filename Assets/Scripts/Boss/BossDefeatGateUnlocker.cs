using UnityEngine;

public class BossDefeatGateUnlocker : MonoBehaviour
{
    public BossController boss;

    private void Start()
    {
        if (boss != null)
            boss.OnDefeated += UnlockGate;
    }

    private void OnDestroy()
    {
        if (boss != null)
            boss.OnDefeated -= UnlockGate;
    }

    private void UnlockGate()
    {
        gameObject.SetActive(false);
    }
}
