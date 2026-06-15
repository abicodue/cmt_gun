using UnityEngine;
using Unity.Behavior;
// using FinalCoreContracts;

/// <summary>
/// 몬스터의 체력, 피격, 사망을 전담하는 컴포넌트.
/// IDamageable 인터페이스를 구현하여 팀원의 데미지 시스템과 호환된다.
/// 
/// [SRP] EnemyController로부터 분리된 단일 책임 컴포넌트.
/// </summary>
public class EnemyHealth : MonoBehaviour, IDamageable
{
    // ─── 외부 컴포넌트 참조 ───
    private EnemyController controller;
    private EnemyLoot loot;
    private Animator animator;
    private BehaviorGraphAgent behaviorAgent;
    private UnityEngine.AI.NavMeshAgent navAgent;

    // ─── 런타임 상태 ───
    private float currentHp;

    // ─── IDamageable 필수 속성 ───
    public bool IsDead => currentHp <= 0f;
    public float CurrentHealth => currentHp;
    public float MaxHealth => controller != null && controller.EnemyData != null
        ? controller.EnemyData.maxHp : 100f;

    /// <summary>현재 체력 (외부 읽기용)</summary>
    public float CurrentHp => currentHp;

    private void Start()
    {
        controller = GetComponent<EnemyController>();
        loot = GetComponent<EnemyLoot>();
        animator = GetComponentInChildren<Animator>();
        behaviorAgent = GetComponent<BehaviorGraphAgent>();
        navAgent = GetComponent<UnityEngine.AI.NavMeshAgent>();

        if (controller != null && controller.EnemyData != null)
        {
            currentHp = controller.EnemyData.maxHp;
        }
    }

    // ───────────────────────────────────────────
    //  피격 처리
    // ───────────────────────────────────────────

    /// <summary>
    /// IDamageable 인터페이스 구현.
    /// 외부에서 호출하여 이 몬스터에게 데미지를 가한다.
    /// </summary>
    public float TakeDamage(DamageInfo info)
    {
        if (IsDead) return 0f;

        //같은 Enemy 태그를 가진 공격자는 무시 (예: 같은 몬스터의 공격)
        if (info.Attacker != null && info.Attacker.CompareTag("Enemy"))
        {
            return 0f;
        }

        float damageAmount = info.RawDamage;
        currentHp -= damageAmount;

        // 피격 움찔 애니메이션 (체력이 남아있을 때만)
        if (animator != null && currentHp > 0) animator.SetTrigger("Hit");

        SO_EnemyData data = controller.EnemyData;
        Debug.Log($"[{data.enemyName}] 피격! 데미지: {damageAmount} ({info.Type}), 남은 HP: {currentHp}/{MaxHealth}");

        // 어그로 타겟 변경 (공격자를 최우선 타겟으로 전환)
        if (info.Attacker != null)
        {
            controller.SetTarget(info.Attacker.transform);
        }

        // Neutral 성향: 피격 시 적대 전환
        if (data.faction == Faction.Neutral && !controller.IsProvoked)
        {
            controller.Provoke();
            Debug.Log($"[{data.enemyName}] 도발됨! 적대 모드로 전환합니다.");
        }

        // 버그 수정: 피격 시 팩션에 관계없이 무조건 강제 어그로 타이머 가동 (뒤에서 맞았을 때 바보 방지)
        controller.ActivateHitAggro();

        // 사망 판정
        if (currentHp <= 0f)
        {
            Kill();
        }

        return damageAmount;
    }

    /// <summary>
    /// 즉사 처리용 공개 함수.
    /// </summary>
    public void Kill()
    {
        currentHp = 0f;
        Die();
    }

    // ───────────────────────────────────────────
    //  사망 처리
    // ───────────────────────────────────────────

    /// <summary>
    /// 몬스터 사망 처리: 애니메이션 재생, 물리/AI 비활성화, 아이템 드롭 위임.
    /// </summary>
    private void Die()
    {
        SO_EnemyData data = controller.EnemyData;
        Debug.Log($"[{data.enemyName}] 사망!");

        // 사망 애니메이션 재생
        if (animator != null) animator.SetTrigger("Die");

        // 더 이상 공격받거나 길을 막지 않도록 물리 충돌체 및 AI 정지
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
        if (behaviorAgent != null) behaviorAgent.enabled = false;
        if (navAgent != null) navAgent.enabled = false;

        // 아이템 드롭을 EnemyLoot에 위임
        if (loot != null)
        {
            loot.DropItems();
        }

        // 몬스터 오브젝트 지연 파괴 (사망 애니메이션을 볼 수 있도록 3초 대기)
        Destroy(gameObject, 3f);
    }
}
