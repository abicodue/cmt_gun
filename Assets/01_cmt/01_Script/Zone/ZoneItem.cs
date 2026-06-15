using UnityEngine;

public class ZoneItem : MonoBehaviour
{
    [SerializeField] private int hpChange = 0;
    [SerializeField] private LayerMask targetLayer;

    private void OnTriggerEnter(Collider collision)
    {
        if (((1 << collision.gameObject.layer) & targetLayer) == 0)
        {
            return;
        }

        PlayerStatus playerStatus = collision.transform.root.GetComponent<PlayerStatus>();

        if (playerStatus == null)
        {
            return;
        }

        if (ApplyHpChange(collision, playerStatus))
        {
            Destroy(gameObject);
        }        
    }

    private bool ApplyHpChange(Collider collision, PlayerStatus playerStatus)
    {
        if (hpChange < 0)
        {
            Debug.Log($"<color=cyan>{gameObject.name}</color> dps <color=magenta>{collision.gameObject.name}</color> <color=white>{-hpChange}</color> Magical");
            DamageInfo damageInfo = new DamageInfo // [추가]
            {
                RawDamage = -hpChange,
                Type = DamageType.Magic,
                Attacker = gameObject,
                HitPoint = collision.ClosestPoint(transform.position),
                HitNormal = Vector3.zero,
                KnockbackForce = 0f
            };

            playerStatus.TakeDamage(damageInfo); // [변경]
            return true;
        }
        else if (hpChange > 0 && playerStatus.CurrentHp != playerStatus.MaxHp)
        {
            Debug.Log($"<color=cyan>{gameObject.name}</color> heals <color=magenta>{collision.gameObject.name}</color> <color=white>{hpChange}</color> Magical");
            playerStatus.RecoverHp(hpChange);
            return true;
        }

        return false;
    }
}

