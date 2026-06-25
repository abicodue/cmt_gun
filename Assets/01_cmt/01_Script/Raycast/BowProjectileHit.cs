using UnityEngine;

public class BowProjectileHit : MonoBehaviour
{
    [SerializeField] private float hitReturnDelay = 5f;

    private DamageInfo damageInfo;
    private float lifeTimer;
    private bool hasHit;
    private Rigidbody rb;
    private SimpleObjectPool pool;
    private bool originalIsKinematic;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (rb != null)
        {
            originalIsKinematic = rb.isKinematic;
        }
    }

    public void Init(
        DamageInfo damageInfo,
        float lifeTime,
        SimpleObjectPool pool)
    {
        this.damageInfo = damageInfo;
        this.pool = pool;
        lifeTimer = lifeTime;
        hasHit = false;

        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();

            if (rb != null)
            {
                originalIsKinematic = rb.isKinematic;
            }
        }

        if (rb != null)
        {
            rb.isKinematic = originalIsKinematic;
        }
    }

    private void Update()
    {
        lifeTimer -= Time.deltaTime;

        if (lifeTimer <= 0f)
        {
            ReturnProjectile();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Vector3 hitPoint = transform.position;
        try
        {
            if (other is BoxCollider || other is SphereCollider || other is CapsuleCollider || (other is MeshCollider mc && mc.convex))
            {
                hitPoint = other.ClosestPoint(transform.position);
            }
        }
        catch { }

        Vector3 hitNormal = GetHitNormal();

        HandleHit(other, hitPoint, hitNormal);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.contactCount > 0)
        {
            ContactPoint contact = collision.GetContact(0);
            HandleHit(collision.collider, contact.point, contact.normal);
            return;
        }

        HandleHit(
            collision.collider,
            transform.position,
            GetHitNormal());
    }

    private void HandleHit(
        Collider other,
        Vector3 hitPoint,
        Vector3 hitNormal)
    {
        if (hasHit)
        {
            return;
        }

        if (damageInfo.Attacker != null &&
            other.transform.root == damageInfo.Attacker.transform.root)
        {
            return;
        }

        hasHit = true;
        lifeTimer = hitReturnDelay;

        StopProjectile();

        IDamageable damageable =
            other.GetComponentInParent<IDamageable>();

        if (damageable != null && !damageable.IsDead)
        {
            DamageInfo hitInfo = damageInfo;
            hitInfo.HitPoint = hitPoint;
            hitInfo.HitNormal = hitNormal;

            float damageAmount = damageable.TakeDamage(hitInfo);

            if (DamageNumberSpawner.Instance != null)
            {
                DamageNumberSpawner.Instance.ShowEnemyDamage(
                    damageable,
                    other,
                    damageAmount);
            }
        }
    }

    private Vector3 GetHitNormal()
    {
        Vector3 hitDirection = transform.forward;

        if (rb != null &&
            rb.linearVelocity.sqrMagnitude > 0.0001f)
        {
            hitDirection = rb.linearVelocity.normalized;
        }

        return -hitDirection;
    }

    private void ReturnProjectile()
    {
        if (rb != null)
        {
            rb.isKinematic = originalIsKinematic;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (pool != null)
        {
            pool.ReturnObject(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void StopProjectile()
    {
        if (rb == null)
        {
            return;
        }

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
    }
}
