using UnityEngine;

public class TPS_TwoStepHit : MonoBehaviour
{
    [SerializeField]
    private GameObject hitEffectPrefab;

    private SimpleObjectPool bulletPool;
    private Vector3 moveDirection;
    private float moveSpeed;
    private float lifeTimer;
    private DamageInfo damageInfo;

    private bool isReturned;

    public void Init(
        SimpleObjectPool pool,
        Vector3 direction,
        float speed,
        float lifeTime,
        DamageInfo damageInfo)
    {
        bulletPool = pool;
        moveDirection = direction.normalized;
        moveSpeed = speed;

        this.damageInfo = damageInfo;

        lifeTimer = lifeTime;
        isReturned = false;

        if (moveDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(moveDirection);
        }
    }


    private void Update()
    {
        if (isReturned)
        {
            return;
        }

        transform.position += moveDirection * moveSpeed * Time.deltaTime;

        lifeTimer -= Time.deltaTime;

        if (lifeTimer <= 0f)
        {
            ReturnToPool();
        }

    }



    private void OnTriggerEnter(Collider other)
    {
        if (isReturned)
        {
            return;
        }

        if (damageInfo.Attacker != null && other.transform.root == damageInfo.Attacker.transform.root)
        {
            return;
        }

        IDamageable damageable = other.GetComponentInParent<IDamageable>();

        if (damageable != null && !damageable.IsDead)
        {
            DamageInfo hitInfo = damageInfo;
            hitInfo.HitPoint = other.ClosestPoint(transform.position);
            hitInfo.HitNormal = -moveDirection; // [변경]

            float damageAmount = damageable.TakeDamage(hitInfo);

            if (DamageNumberSpawner.Instance != null)
            {
                DamageNumberSpawner.Instance.ShowEnemyDamage(
                    damageable,
                    other,
                    damageAmount);
            }
        }

        if (hitEffectPrefab != null)
        {
            Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
        }

        ReturnToPool();
    }



    private void ReturnToPool()
    {
        if (isReturned)
        {
            return;
        }

        isReturned = true;

        if (bulletPool != null)
        {
            bulletPool.ReturnObject(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }


    // 오브젝트풀링 없이 즉시타격
    /*
    public void HandleHit(RaycastHit hit, AimResult aimResult)
    {
        string aimName = aimResult.didHit ? aimResult.hit.collider.name : "Null";

        string shotName = hit.collider.name;
        Debug.Log($"Camera Aim : {aimName} / Shot Aim : {shotName}");

        HealthComponent hc = hit.collider.GetComponentInParent<HealthComponent>();               

        if (hc != null && hc.IsAlive)
        {
            DamagePayload damage = new DamagePayload
            {
                Amount = damageAmount,
                Attacker = transform
            };

            hc.ApplyDamage(in damage);
        }

        if (hitEffectPrefab != null)
        {
            Instantiate(hitEffectPrefab, hit.point, Quaternion.LookRotation(hit.normal));
        }
    }
    */

}
