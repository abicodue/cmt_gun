using UnityEngine;
// using FinalCoreContracts;

public class ProjectileBase : MonoBehaviour
{
    [Header("발사체 설정")]
    public float damage = 10f;
    public float knockbackForce = 5f;
    public float autoDestroyTime = 3f;

    private float lifeTimer = 0f;
    private GameObject shooter;

    [Header("모델 방향 자동 교정")]
    [Tooltip("체크 시 자식 메쉬의 X축을 90도 회전시켜 화살이 똑바로 날아가게 눕힙니다.")]
    public bool autoFixRotation = true;

    private void Start()
    {
        // 화살이 꼿꼿하게 서서 날아가는 현상을 방지하기 위해 자식 메쉬를 눕혀줍니다.
        if (autoFixRotation && transform.childCount > 0)
        {
            Transform childMesh = transform.GetChild(0);
            childMesh.localEulerAngles = new Vector3(90f, 0f, 0f);
        }
    }

    /// <summary>
    /// 발사 직후 투사체의 데미지와 발사자 정보를 초기화합니다.
    /// </summary>
    public void Initialize(float damage, GameObject shooter)
    {
        this.damage = damage;
        this.shooter = shooter;
    }

    private void OnEnable()
    {
        // 풀에서 꺼내질 때마다 수명 타이머 초기화
        lifeTimer = 0f;
    }

    private void Update()
    {
        lifeTimer += Time.deltaTime;
        if (lifeTimer >= autoDestroyTime)
        {
            // 수명이 다하면 풀로 반환
            ReturnToPool();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // 발사자(자신 또는 자신의 자식 콜라이더들)에게는 맞지 않도록 완벽하게 예외 처리
        if (shooter != null && other.transform.root == shooter.transform.root) return;

        // 부딪힌 대상이 새로운 IDamageable 인터페이스를 가지고 있는지 확인
        IDamageable target = other.GetComponent<IDamageable>();
        if (target != null && !target.IsDead)
        {
            // 데미지 정보 팩스(구조체) 생성
            DamageInfo damageInfo = new DamageInfo
            {
                RawDamage = this.damage,
                Type = DamageType.Ranged,
                Attacker = shooter != null ? shooter : gameObject,
                HitPoint = transform.position,
                HitNormal = -transform.forward, // 임시 법선
                KnockbackForce = this.knockbackForce
            };

            // 타겟에게 데미지 전달
            target.TakeDamage(damageInfo);
        }

        // 지형이든 플레이어든 무언가에 부딪히면 무조건 풀로 반환
        ReturnToPool();
    }

    private void ReturnToPool()
    {
        // 💡 속도를 초기화해야 나중에 다시 꺼냈을 때 이상하게 날아가지 않음
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // 1순위: 다중 풀 매니저에게 자신을 반납 (이름표 기준)
        string poolName = gameObject.name.Replace("(Clone)", "").Trim();

        if (EnemyObjectPoolManager.Instance != null)
        {
            EnemyObjectPoolManager.Instance.ReturnObject(poolName, this.gameObject);
        }
        // 2순위: 혹시나 기존 싱글톤 풀 매니저를 쓰는 녀석이라면 기존 방식 호환
        else if (SimpleObjectPool.Instance != null)
        {
            SimpleObjectPool.Instance.ReturnObject(this.gameObject);
        }
        else
        {
            // 만약 씬에 풀 매니저가 전혀 없다면 그냥 파괴 (에러 방지)
            Destroy(gameObject);
        }
    }
}
