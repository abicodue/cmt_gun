using System.Collections.Generic;
using UnityEngine;
using Unity.Behavior;

/// <summary>
/// 몬스터의 중앙 통제실 (Brain/Hub).
/// SO_EnemyData와 핵심 컴포넌트 참조를 보유하고, 비헤이비어 트리의 블랙보드 동기화를 담당한다.
/// 
/// 실제 동작(체력, 시야, 공격, 드롭)은 각각의 전담 컴포넌트에 위임된다:
/// - EnemyHealth  : 체력 / 피격 / 사망
/// - EnemySensor  : 시야 감지 / 블랙보드 갱신
/// - EnemyCombat  : 공격 패턴 실행 / 쿨타임 관리
/// - EnemyLoot    : 사망 시 아이템 드롭
/// 
/// [SOLID] 단일 책임 원칙(SRP)에 따라 역할별로 분리된 설계.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class EnemyController : MonoBehaviour
{
    [Header("=== 데이터 참조 ===")]
    [Tooltip("이 몬스터가 사용할 ScriptableObject 데이터 에셋")]
    public SO_EnemyData enemyData;

    [Header("=== 감지 설정 ===")]
    [Tooltip("Passive 도주 및 Hostile 감지에 사용되는 플레이어 인식 반경")]
    [SerializeField] private float detectionRange = 15f;

    [Tooltip("Passive 도주 시 플레이어와 유지할 최소 안전 거리")]
    [SerializeField] private float safeDistance = 20f;

    [Tooltip("공격 쿨타임 대기 시 플레이어와 유지할 정지 거리 (이 거리 이하면 접근 중지)")]
    [SerializeField] private float stopDistance = 2f;

    [Header("=== 순찰 경로 세팅 ===")]
    [Tooltip("이 몬스터가 순찰할 씬 안의 오브젝트들(Waypoints)")]
    [SerializeField] private Transform[] patrolPoints;

    [Header("=== 도주 설정 ===")]
    [Tooltip("피격 시 무조건 도망가는 시간 (초)")]
    [SerializeField] private float hitAggroDuration = 5.0f;

    [Header("=== 전투/모션 설정 ===")]
    [Tooltip("이 태그들이 애니메이터 상태에 있으면 '공격 중(회전 불가)'으로 간주합니다.")]
    public List<string> attackStateTags = new List<string> { "Attack", "FrontLightning", "AoE_Attack", "Attack_Melee" };

    // ─── AI 세팅 ───
    private BehaviorGraphAgent behaviorAgent;

    // ─── 런타임 상태 ───
    private Transform playerTransform;
    private Rigidbody rb;
    private UnityEngine.AI.NavMeshAgent navAgent;
    private Animator animator;

    // ─── 회전 고정(Rotation Lock) 상태 ───
    private bool isRotationLocked = false;
    private Quaternion lockedRotation;

    // ─── Faction 상태 ───
    private bool isProvoked;
    private float hitAggroTimer = 0f;

    // ─── 분리된 서브 컴포넌트 참조 ───
    private EnemyCombat combat;

    // ───────────────────────────────────────────
    //  공개 프로퍼티 (서브 컴포넌트들이 참조)
    // ───────────────────────────────────────────

    /// <summary>참조 중인 SO 데이터를 반환한다.</summary>
    public SO_EnemyData EnemyData => enemyData;

    /// <summary>현재 추적 중인 플레이어 트랜스폼</summary>
    public Transform PlayerTransform => playerTransform;

    /// <summary>Neutral 성향의 도발 여부를 반환한다.</summary>
    public bool IsProvoked => isProvoked;

    /// <summary>Passive 성향의 도주 유지 상태를 반환한다.</summary>
    public bool IsHitAggro => hitAggroTimer > 0f;

    // ───────────────────────────────────────────
    //  초기화
    // ───────────────────────────────────────────

    private void Start()
    {
        // 데이터 유효성 검증
        if (enemyData == null)
        {
            Debug.LogError($"[EnemyController] {gameObject.name}: SO_EnemyData가 할당되지 않았습니다!", this);
            enabled = false;
            return;
        }

        // 플레이어 탐색을 제일 먼저 수행! (블랙보드에 넣기 위함)
        FindPlayer();

        // 1. 비헤이비어 에이전트 초기화
        behaviorAgent = GetComponent<BehaviorGraphAgent>();
        if (behaviorAgent != null)
        {
            behaviorAgent.enabled = true;
        }

        // 2. 블랙보드 동기화
        SyncBlackboardData();

        navAgent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        rb = GetComponent<Rigidbody>();

        // 3. 서브 컴포넌트 캐싱
        combat = GetComponent<EnemyCombat>();
    }

    // ───────────────────────────────────────────
    //  메인 루프
    // ───────────────────────────────────────────
    private void LateUpdate()
    {
        // 공격 모션 중이라면 다른 모든 로직(Behavior Tree 등)이 회전시킨 값을 무시하고, 
        // 공격을 결심했던 첫 프레임의 방향으로 강제 고정시킵니다.
        if (isRotationLocked)
        {
            transform.rotation = lockedRotation;
        }
    }

    // 디버그 로그용 타이머
    private float navDebugTimer = 0f;

    private void Update()
    {
        // 몬스터가 죽었을 경우 AI 업데이트를 중단하여 시체가 회전하거나 공격하는 버그 방지
        EnemyHealth health = GetComponent<EnemyHealth>();
        if (health != null && health.IsDead) return;

        // 애니메이션 이동속도 동기화
        if (navAgent != null && animator != null)
        {
            float speed = navAgent.velocity.magnitude;
            animator.SetFloat("MoveSpeed", speed);
        }

        // [버그 수정] 애니메이터가 공격 모션을 재생 중이거나, 곧 넘어갈 예정(트랜지션)이면 이동 강제 정지!
        if (animator != null && navAgent != null && navAgent.isOnNavMesh)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            AnimatorStateInfo nextStateInfo = animator.GetNextAnimatorStateInfo(0);

            // attackStateTags 리스트에 있는 태그 중 하나라도 일치하면 공격 중인 것으로 간주!
            bool isAttacking = false;
            foreach (string tag in attackStateTags)
            {
                if (stateInfo.IsTag(tag) || nextStateInfo.IsTag(tag))
                {
                    isAttacking = true;
                    break;
                }
            }

            if (isAttacking)
            {
                navAgent.isStopped = true;
                navAgent.velocity = Vector3.zero;
                navAgent.updateRotation = false; // 네비메시에 의한 자동 회전 완벽 차단

                // 공격이 시작된 '첫 프레임'의 방향을 영구 저장(Lock)
                if (!isRotationLocked)
                {
                    isRotationLocked = true;
                    lockedRotation = transform.rotation;
                }
                
                return; // 💡 여기서 Update를 완전히 빠져나가서 다른 이동 로직 개입을 원천 차단
            }
            else
            {
                // 공격 모션이 완전히 끝났다면 브레이크와 로테이션 락을 풀어줍니다.
                navAgent.isStopped = false;
                navAgent.updateRotation = true;
                isRotationLocked = false;
            }
        }

        // Passive 도주 타이머 감소
        if (hitAggroTimer > 0f)
        {
            hitAggroTimer -= Time.deltaTime;
        }

        // 디버그 로그 (1초마다)
        if (Application.isPlaying && behaviorAgent != null && navAgent != null)
        {
            navDebugTimer += Time.deltaTime;
            if (navDebugTimer >= 1f)
            {
                navDebugTimer = 0f;
                if (navAgent != null && behaviorAgent != null)
                {
                    float patrolRadius = 0f;
                    bool canSeeTarget = false;
                    behaviorAgent.BlackboardReference.GetVariableValue("PatrolRadius", out patrolRadius);
                    behaviorAgent.BlackboardReference.GetVariableValue("CanSeeTarget", out canSeeTarget);
                    // Debug.Log($"[네비게이션 추적] 설정속도:{navAgent.speed}, 현재속력:{navAgent.velocity.magnitude:F2}, 경로있음:{navAgent.hasPath}, NavMesh위치함:{navAgent.isOnNavMesh}, 목적지:{navAgent.destination}, 내위치:{transform.position}, 진짜PatrolRadius:{patrolRadius}, CanSeeTarget:{canSeeTarget}");
                }
            }
        }

        // BT가 동작 중이라면, 수동 AI 루프를 중지하여 충돌을 막습니다.
        if (behaviorAgent != null && behaviorAgent.isActiveAndEnabled) return;

        if (enemyData == null || playerTransform == null) return;

        // 수동 AI 루프 (BT가 없는 비상 상황에서만 작동)
        switch (enemyData.faction)
        {
            case Faction.Hostile:
                HandleHostileBehavior();
                break;

            case Faction.Neutral:
                HandleNeutralBehavior();
                break;

            case Faction.Passive:
                HandlePassiveBehavior();
                break;
        }
    }

    // ───────────────────────────────────────────
    //  공개 API (서브 컴포넌트에서 호출)
    // ───────────────────────────────────────────

    /// <summary>
    /// 추적 타겟을 변경하고 블랙보드에 반영한다.
    /// </summary>
    public void SetTarget(Transform newTarget)
    {
        if (newTarget == null) return;
        playerTransform = newTarget;
        if (behaviorAgent != null && behaviorAgent.BlackboardReference != null)
        {
            behaviorAgent.BlackboardReference.SetVariableValue("Target", playerTransform.gameObject);
            behaviorAgent.BlackboardReference.SetVariableValue("CanSeeTarget", true);
        }
    }

    /// <summary>
    /// Neutral 성향을 적대(Hostile) 모드로 전환한다.
    /// </summary>
    public void Provoke()
    {
        isProvoked = true;
    }

    /// <summary>
    /// Passive 성향의 도주 타이머를 활성화한다.
    /// </summary>
    public void ActivateHitAggro()
    {
        hitAggroTimer = hitAggroDuration;

        if (behaviorAgent != null && behaviorAgent.BlackboardReference != null)
        {
            bool isAlreadyFighting = false;
            behaviorAgent.BlackboardReference.GetVariableValue("CanSeeTarget", out isAlreadyFighting);

            behaviorAgent.BlackboardReference.SetVariableValue("CanSeeTarget", true);

            // [버그 수정] 이미 플레이어를 보고 싸우고 있는 중이라면 AI를 재시작하지 않음 (무한 스턴 방지)
            if (!isAlreadyFighting)
            {
                behaviorAgent.Restart();
            }
        }
    }

    /// <summary>
    /// 플레이어를 바라보도록 즉시 회전한다.
    /// </summary>
    public void LookAtPlayer()
    {
        if (playerTransform == null) return;
        Vector3 lookDirection = (playerTransform.position - transform.position).normalized;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection);
        }
    }

    /// <summary>
    /// 비헤이비어 그래프가 안전하게 순찰 좌표를 요청할 수 있는 함수.
    /// </summary>
    public Vector3 GetPatrolPosition(int index)
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return transform.position;

        int safeIndex = Mathf.Abs(index) % patrolPoints.Length;
        Transform point = patrolPoints[safeIndex];

        return point != null ? point.position : transform.position;
    }

    /// <summary>
    /// NavMeshAgent가 공중에 떠있을 때 발생하는 버그를 막기 위한 강제 바닥 스냅 로직.
    /// </summary>
    public void SnapToNavMesh()
    {
        if (navAgent != null)
        {
            UnityEngine.AI.NavMeshHit hit;
            if (UnityEngine.AI.NavMesh.SamplePosition(transform.position, out hit, 5.0f, UnityEngine.AI.NavMesh.AllAreas))
            {
                navAgent.Warp(hit.position);
                // Debug.Log($"[NavMesh 스냅] 몬스터를 공중에서 바닥({hit.position})으로 강제 스냅 완료!");
            }
        }
    }

    // ───────────────────────────────────────────
    //  블랙보드 동기화 (내부)
    // ───────────────────────────────────────────

    /// <summary>
    /// SO_EnemyData의 기획 스탯을 Behavior Graph의 Blackboard로 덮어씌우는 브릿지 함수.
    /// </summary>
    private void SyncBlackboardData()
    {
        if (behaviorAgent == null || enemyData == null) return;

        if (playerTransform != null)
        {
            behaviorAgent.BlackboardReference.SetVariableValue("Target", playerTransform.gameObject);
        }

        behaviorAgent.BlackboardReference.SetVariableValue("Self", gameObject);
        behaviorAgent.BlackboardReference.SetVariableValue("MoveSpeed", enemyData.moveSpeed);
        behaviorAgent.BlackboardReference.SetVariableValue("PatrolSpeed", enemyData.patrolSpeed);
        behaviorAgent.BlackboardReference.SetVariableValue("ChaseSpeed", enemyData.chaseSpeed);
        behaviorAgent.BlackboardReference.SetVariableValue("DetectRadius", enemyData.detectRadius);
        behaviorAgent.BlackboardReference.SetVariableValue("Faction", (int)enemyData.faction);
        behaviorAgent.BlackboardReference.SetVariableValue("SpawnPosition", transform.position);

        if (enemyData.attackPatterns != null && enemyData.attackPatterns.Count > 0)
        {
            behaviorAgent.BlackboardReference.SetVariableValue("AttackRange", enemyData.attackPatterns[0].attackRange);
            behaviorAgent.BlackboardReference.SetVariableValue("AttackCooldown", enemyData.attackPatterns[0].cooldown);
            behaviorAgent.BlackboardReference.SetVariableValue("AttackTrigger", enemyData.attackPatterns[0].patternName);
        }

        if (animator != null)
        {
            behaviorAgent.BlackboardReference.SetVariableValue("SelfAnimator", animator);
        }

        // [버그 수정] 태어나자마자 무조건 스킬을 난사하는 것을 방지하기 위해 쿨타임 변수를 현재 시간(Time.time)으로 강제 덮어씌웁니다.
        // 변수명이 블랙보드와 정확히 일치해야 합니다! (사진에 나와있는 이름 그대로 적용)
        behaviorAgent.BlackboardReference.SetVariableValue("LastAoETime", Time.time);
        behaviorAgent.BlackboardReference.SetVariableValue("LastLightningTime", Time.time);
        behaviorAgent.BlackboardReference.SetVariableValue("LastMeleeTime", Time.time);
        behaviorAgent.BlackboardReference.SetVariableValue("LastSkillTime", Time.time);

        // Debug.Log($"[{enemyData.enemyName}] AI 블랙보드 올인원 동기화 완료! (Target 자동 할당됨)");
    }

    // ───────────────────────────────────────────
    //  플레이어 탐색 (내부)
    // ───────────────────────────────────────────

    /// <summary>
    /// 씬 내 플레이어 오브젝트를 탐색하여 참조를 캐시한다.
    /// </summary>
    private void FindPlayer()
    {
        GameObject playerObj = null;

        // 1차: 확실한 조작/이동 주체인 PlayerController3D를 모두 찾고 진짜(PersistentRoot 소속)를 가려냅니다.
        var controllers = Object.FindObjectsByType<PlayerController3D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var c in controllers)
        {
            playerObj = c.gameObject;
            if (c.transform.root.name == "PersistentRoot")
            {
                break; // PersistentRoot에 속한 녀석이 100% 진짜 플레이어!
            }
        }

        // 2차: 못 찾았을 경우에만 태그로 탐색 (가짜 플레이어 방지)
        if (playerObj == null)
        {
            playerObj = GameObject.FindGameObjectWithTag("Player");
        }

        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
        else
        {
            Debug.LogWarning($"[EnemyController] {enemyData.enemyName}: 씬에서 플레이어를 찾을 수 없습니다! (Player 태그 또는 PlayerInputReader 필요)", this);
        }
    }

    // ───────────────────────────────────────────
    //  수동 AI 폴백 (BT 없을 때만 작동)
    // ───────────────────────────────────────────

    private void HandleHostileBehavior()
    {
        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        if (distanceToPlayer > detectionRange) return;

        if (combat != null)
        {
            bool attacked = combat.TryExecuteAttackPattern(distanceToPlayer);
            if (attacked) return;
        }

        if (distanceToPlayer <= stopDistance)
        {
            LookAtPlayer();
            return;
        }

        MoveTowards(playerTransform.position);
    }

    private void HandleNeutralBehavior()
    {
        if (!isProvoked) return;
        HandleHostileBehavior();
    }

    private void HandlePassiveBehavior()
    {
        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        if (distanceToPlayer < safeDistance)
        {
            FleeFromPlayer();
        }
    }

    // ───────────────────────────────────────────
    //  이동 및 회전 (수동 AI 폴백용)
    // ───────────────────────────────────────────

    private void MoveTowards(Vector3 targetPosition)
    {
        Vector3 direction = (targetPosition - transform.position).normalized;
        direction.y = 0f;

        Vector3 nextPosition = rb.position + direction * enemyData.moveSpeed * Time.deltaTime;
        rb.MovePosition(nextPosition);

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(direction),
                Time.deltaTime * 10f
            );
        }
    }

    private void FleeFromPlayer()
    {
        Vector3 fleeDirection = (transform.position - playerTransform.position).normalized;
        fleeDirection.y = 0f;

        Vector3 nextPosition = rb.position + fleeDirection * enemyData.moveSpeed * Time.deltaTime;
        rb.MovePosition(nextPosition);

        if (fleeDirection.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(fleeDirection),
                Time.deltaTime * 10f
            );
        }
    }

    // ───────────────────────────────────────────
    //  에디터 시각화 (기즈모)
    // ───────────────────────────────────────────

    /// <summary>
    /// 애니메이션 이벤트에서 발소리를 재생하기 위해 호출
    /// </summary>
    public void PlayFootstepSound()
    {
        if (enemyData != null && !string.IsNullOrEmpty(enemyData.walkSoundPath) && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFXAtPoint(enemyData.walkSoundPath, transform.position);
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (enemyData == null) return;

        bool canSee = false;
        float distToTarget = 9999f;
        float attackRange = 0f;

        if (enemyData.attackPatterns != null && enemyData.attackPatterns.Count > 0)
        {
            attackRange = enemyData.attackPatterns[0].attackRange;
        }

        // 플레이 모드일 경우 블랙보드에서 실시간 데이터 가져오기
        if (Application.isPlaying && behaviorAgent != null && behaviorAgent.BlackboardReference != null)
        {
            behaviorAgent.BlackboardReference.GetVariableValue("CanSeeTarget", out canSee);
            behaviorAgent.BlackboardReference.GetVariableValue("DistanceToTarget", out distToTarget);
        }

        Vector3 origin = transform.position + Vector3.up * 1.0f;

        // 1. 탐지 사거리 및 시야각 기즈모
        Color detectColor = canSee ? new Color(1f, 0f, 0f, 0.15f) : new Color(0f, 1f, 0f, 0.15f);
        UnityEditor.Handles.color = detectColor;

        Vector3 forward = transform.forward;
        Vector3 leftBoundary = Quaternion.Euler(0, -enemyData.viewAngle / 2f, 0) * forward;

        UnityEditor.Handles.DrawSolidArc(origin, Vector3.up, leftBoundary, enemyData.viewAngle, enemyData.detectRadius);

        UnityEditor.Handles.color = canSee ? Color.red : Color.green;
        UnityEditor.Handles.DrawWireArc(origin, Vector3.up, leftBoundary, enemyData.viewAngle, enemyData.detectRadius);
        UnityEditor.Handles.DrawLine(origin, origin + leftBoundary * enemyData.detectRadius);
        UnityEditor.Handles.DrawLine(origin, origin + Quaternion.Euler(0, enemyData.viewAngle / 2f, 0) * forward * enemyData.detectRadius);

        // 2. 공격 사거리 기즈모
        bool inAttackRange = canSee && (distToTarget <= attackRange);
        Color attackColor = inAttackRange ? new Color(1f, 0f, 0f, 0.4f) : new Color(1f, 0.5f, 0f, 0.4f);
        UnityEditor.Handles.color = attackColor;

        UnityEditor.Handles.DrawSolidDisc(origin, Vector3.up, attackRange);

        UnityEditor.Handles.color = inAttackRange ? Color.red : new Color(1f, 0.5f, 0f, 1f);
        UnityEditor.Handles.DrawWireDisc(origin, Vector3.up, attackRange);
    }
#endif
}
