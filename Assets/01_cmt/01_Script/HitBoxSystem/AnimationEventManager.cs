using UnityEngine;

public class AnimationEventManager : MonoBehaviour
{
    [SerializeField] private MeleeSweepAttack meleeSweepAttack;
    [SerializeField] private BowAttack bowAttack;

    [SerializeField] private bool showDebug = false;

    private void Awake()
    {
        if (meleeSweepAttack == null)
        {
            meleeSweepAttack = GetComponentInParent<MeleeSweepAttack>();
        }

        if (bowAttack == null)
        {
            bowAttack = GetComponentInParent<BowAttack>();
        }
    }

    public void EnableSweep()
    {
        if (showDebug)
        {
            Debug.Log("[AnimationEventManager] EnableSweep");
        }

        if (meleeSweepAttack != null)
        {
            meleeSweepAttack.BeginSweep();
        }
    }

    public void EndSweep()
    {
        if (showDebug)
        {
            Debug.Log("[AnimationEventManager] EndSweep");
        }

        if (meleeSweepAttack != null)
        {
            meleeSweepAttack.EndSweep();
        }
    }

    public void EndAttack()
    {
        if (showDebug)
        {
            Debug.Log("[AnimationEventManager] EndAttack");
        }

        if (meleeSweepAttack != null)
        {
            meleeSweepAttack.EndAttack();
        }
    }

    public void FireBowProjectile()
    {
        if (showDebug)
        {
            Debug.Log("[AnimationEventManager] FireBowProjectile");
        }

        if (bowAttack != null)
        {
            bowAttack.FirePendingProjectileFromAnimationEvent();
        }
    }
}
