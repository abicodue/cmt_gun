using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    private float damage;
    private GameObject attacker;

    // 발사될 때 발사체에 데미지와 공격자 정보를 세팅해주는 함수
    public void Initialize(float damageAmount, GameObject attackerObj)
    {
        damage = damageAmount;
        attacker = attackerObj;
        
        // 5초 뒤에 자동으로 파괴되도록 설정 (쓰레기 쌓임 방지)
        Destroy(gameObject, 5f);
    }

    private void OnTriggerEnter(Collider other)
    {
        // 1. 플레이어와 부딪혔을 때
        if (other.CompareTag("Player") || other.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            IDamageable target = other.GetComponent<IDamageable>();
            if (target != null && !target.IsDead)
            {
                DamageInfo info = new DamageInfo {
                    RawDamage = damage,
                    Type = DamageType.Ranged,
                    Attacker = attacker,
                    HitPoint = transform.position,
                    HitNormal = -transform.forward,
                    KnockbackForce = 0f
                };
                target.TakeDamage(info);
            }

            // 플레이어에게 맞았으면 투사체 파괴
            Destroy(gameObject);
        }
        // 2. 다른 에너미나 트리거 공간이 아닌, 벽이나 바닥 등에 부딪혔을 때 파괴
        else if (other.gameObject.layer != LayerMask.NameToLayer("Enemy") && !other.isTrigger)
        {
            Destroy(gameObject);
        }
    }
}
