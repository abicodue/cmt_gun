using UnityEngine;

public class ZoneField : MonoBehaviour
{
    [SerializeField] private int hpChange = 0;
    [SerializeField] private float interval = 1f;
    [SerializeField] private LayerMask targetLayer;

    private float timer = 0f;

    private void OnCollisionEnter(Collision collision)
    {
        //Debug.Log($"ZoneField Enter: {collision.gameObject.name}");

        if (((1 << collision.gameObject.layer) & targetLayer) == 0)
        {
            return;
        }

        PlayerStatus playerStatus = collision.gameObject.GetComponentInParent<PlayerStatus>();

        if (playerStatus == null)
        {
            return;
        }

        timer = 0f;       
        ApplyHpChange(collision, playerStatus);        
    }

    private void OnCollisionStay(Collision collision)
    {
        //Debug.Log($"ZoneField Stay: {collision.gameObject.name}");

        if (((1 << collision.gameObject.layer) & targetLayer) == 0)
        {
            return;
        }

        PlayerStatus playerStatus = collision.gameObject.GetComponentInParent<PlayerStatus>();

        if (playerStatus == null)
        {
            return;
        }

        timer += Time.deltaTime;

        if (timer >= interval)
        {
            timer = 0f;
            ApplyHpChange(collision, playerStatus);
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        //Debug.Log($"ZoneField Exit: {collision.gameObject.name}");

        if (((1 << collision.gameObject.layer) & targetLayer) == 0)
        {
            return;
        }

        timer = 0f;
    }

    private void ApplyHpChange(Collision collision, PlayerStatus playerStatus)
    {
        if (hpChange < 0)
        {
            Debug.Log($"<color=cyan>{gameObject.name}</color> dps <color=magenta>{collision.gameObject.name}</color> <color=white>{-hpChange}</color> Magical");
            Vector3 hitPoint = collision.contactCount > 0
                ? collision.GetContact(0).point
                : collision.transform.position; // [추가]

            Vector3 hitNormal = collision.contactCount > 0
                ? collision.GetContact(0).normal
                : Vector3.zero; // [추가]

            DamageInfo damageInfo = new DamageInfo // [추가]
            {
                RawDamage = -hpChange,
                Type = DamageType.Magic,
                Attacker = gameObject,
                HitPoint = hitPoint,
                HitNormal = hitNormal,
                KnockbackForce = 0f
            };

            playerStatus.TakeDamage(damageInfo); // [변경]
        }
        else if (hpChange > 0 && playerStatus.CurrentHp != playerStatus.MaxHp)
        {
            Debug.Log($"<color=cyan>{gameObject.name}</color> heals <color=magenta>{collision.gameObject.name}</color> <color=white>{hpChange}</color> Magical");
            playerStatus.RecoverHp(hpChange);
        }
    }
}


