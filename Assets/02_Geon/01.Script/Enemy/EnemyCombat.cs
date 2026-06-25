using System.Collections.Generic;
using UnityEngine;
// using FinalCoreContracts;

/// <summary>
/// 몬스터의 공격 실행 로직(근접/원거리/광역)을 전담하는 컴포넌트.
/// SO_EnemyData에 등록된 공격 패턴을 순회하며 쿨타임과 사거리 조건을 만족하는 패턴을 실행한다.
/// 
/// [SRP] EnemyController로부터 분리된 단일 책임 컴포넌트.
/// </summary>
public class EnemyCombat : MonoBehaviour
{
    // ─── 외부 컴포넌트 참조 ───
    private EnemyController controller;
    private Animator animator;

    // 공격 패턴별 런타임 쿨타임을 추적하기 위한 딕셔너리
    // Key: 패턴 이름 (patternName), Value: 다음 공격 가능 시간 (Time.time)
    private Dictionary<string, float> patternCooldownTimers = new Dictionary<string, float>();

    private void Start()
    {
        controller = GetComponent<EnemyController>();

        if (controller != null && controller.EnemyData != null)
        {
            InitializeCooldownTimers();
        }
    }

    // ───────────────────────────────────────────
    //  쿨타임 관리
    // ───────────────────────────────────────────

    /// <summary>
    /// 모든 공격 패턴에 대해 쿨타임 타이머를 0으로 초기화한다.
    /// </summary>
    private void InitializeCooldownTimers()
    {
        patternCooldownTimers.Clear();

        foreach (EnemyAttackPattern pattern in controller.EnemyData.attackPatterns)
        {
            if (string.IsNullOrEmpty(pattern.patternName))
            {
                Debug.LogWarning($"[EnemyCombat] {controller.EnemyData.enemyName}: 이름이 비어있는 공격 패턴이 있습니다.", this);
                continue;
            }

            if (!patternCooldownTimers.ContainsKey(pattern.patternName))
            {
                patternCooldownTimers[pattern.patternName] = 0f;
            }
        }
    }

    /// <summary>
    /// 지정된 패턴의 다음 발동 가능 시각을 반환한다.
    /// Dictionary에 키가 없으면 즉시 발동 가능(0)을 반환한다.
    /// </summary>
    private float GetCooldownEndTime(string patternName)
    {
        if (patternCooldownTimers.TryGetValue(patternName, out float endTime))
        {
            return endTime;
        }
        return 0f;
    }

    // ───────────────────────────────────────────
    //  공격 패턴 판별 및 실행
    // ───────────────────────────────────────────

    /// <summary>
    /// SO에 등록된 공격 패턴 리스트를 순회하며 실행 조건(쿨타임 + 사거리)을 만족하는
    /// 첫 번째 패턴을 찾아 실행한다. 한 프레임에 하나의 공격만 실행된다.
    /// </summary>
    /// <param name="distanceToPlayer">플레이어까지의 현재 거리</param>
    /// <returns>공격을 실행했으면 true, 아니면 false</returns>
    public bool TryExecuteAttackPattern(float distanceToPlayer)
    {
        foreach (EnemyAttackPattern pattern in controller.EnemyData.attackPatterns)
        {
            if (string.IsNullOrEmpty(pattern.patternName)) continue;

            // 조건 1: 개별 스킬 쿨타임이 준비되었는지 확인
            bool isCooldownReady = Time.time >= GetCooldownEndTime(pattern.patternName);
            if (!isCooldownReady) continue;

            // 조건 2: 플레이어가 해당 패턴의 사거리 내에 있는지 확인
            bool isInRange = distanceToPlayer <= pattern.attackRange;
            if (!isInRange) continue;

            // 두 조건 모두 충족 → 공격 실행
            ExecuteAttack(pattern);

            // 쿨타임 타이머 리셋
            patternCooldownTimers[pattern.patternName] = Time.time + pattern.cooldown;

            // 한 번에 하나의 공격만 실행 (루프 탈출)
            return true;
        }

        return false;
    }

    /// <summary>
    /// 공격 타입(Melee/Ranged/AoE)에 따라 적절한 공격 로직을 분기 실행한다.
    /// </summary>
    private void ExecuteAttack(EnemyAttackPattern pattern)
    {
        // 공격 전 플레이어 방향으로 회전
        controller.LookAtPlayer();

        // 기존에 여기서 사운드를 재생하던 로직을 지우고, 애니메이션 이벤트(OnMeleeAttackEvent 등)로 옮깁니다.

        switch (pattern.attackType)
        {
            case AttackType.Melee:
                ExecuteMeleeAttack(pattern);
                break;

            case AttackType.Ranged:
                ExecuteRangedAttack(pattern);
                break;

            case AttackType.AoE:
                ExecuteAoEAttack(pattern);
                break;
        }
    }

    [Header("Ranged Attack Setup")]
    [Tooltip("화살이 발사될 위치 (에디터에서 몬스터의 손이나 활 오브젝트를 연결해주세요. 비워두면 기본 가슴 높이에서 발사됩니다.)")]
    public Transform firePoint;
    
    [Tooltip("장전 시 손에 들고 있을 가짜 화살 (에디터에서 손에 화살을 배치하고 연결해주세요)")]
    public GameObject dummyArrow;

    [HideInInspector]
    public bool isRangedAttackReady = false; // 비헤이비어 트리가 읽어갈 장전 완료 플래그

    // ───────────────────────────────────────────
    //  개별 공격 타입 실행
    // ───────────────────────────────────────────

    /// <summary>
    /// 원거리 공격 - 활시위를 당기기 시작할 때 호출 (가짜 화살 보여주기)
    /// </summary>
    public void OnDrawBowEvent()
    {
        if (dummyArrow != null)
        {
            dummyArrow.SetActive(true);
        }
    }

    /// <summary>
    /// 원거리 공격용 애니메이션 이벤트 함수 (활시위를 놓는 프레임에 호출)
    /// </summary>
    public void OnRangedAttackEvent()
    {
        // 진짜 화살이 날아가므로 손에 든 가짜 화살은 숨김
        if (dummyArrow != null)
        {
            dummyArrow.SetActive(false);
        }

        // [새로 추가] 원거리 공격 발사 시점에 사운드 재생 (싱크 맞춤)
        if (controller.EnemyData != null && controller.EnemyData.enemyRank != EnemyRank.Boss && !string.IsNullOrEmpty(controller.EnemyData.attackSoundPath) && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFXAtPoint(controller.EnemyData.attackSoundPath, transform.position);
        }

        // 비헤이비어 트리가 대기를 풀고 발사하도록 플래그 온!
        isRangedAttackReady = true;
    }

    /// <summary>
    /// 애니메이션 이벤트에서 호출하여 실제 데미지를 적용하는 함수.
    /// (비헤이비어 트리가 공격 모션만 실행하므로 애니메이션에서 이 함수를 호출해야 데미지가 들어감)
    /// </summary>
    public void OnMeleeAttackEvent()
    {
        Debug.Log("[디버그] 2. EnemyCombat에서 이벤트를 넘겨받았습니다!");
        if (controller.EnemyData == null || controller.EnemyData.attackPatterns.Count == 0)
        {
            Debug.LogError("[디버그] 실패: EnemyData가 없거나 AttackPatterns가 비어있습니다!");
            return;
        }

        // [새로 추가] 근접 타격 모션 시점에 사운드 재생 (싱크 맞춤)
        if (controller.EnemyData.enemyRank != EnemyRank.Boss && !string.IsNullOrEmpty(controller.EnemyData.attackSoundPath) && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFXAtPoint(controller.EnemyData.attackSoundPath, transform.position);
        }
        
        EnemyAttackPattern pattern = controller.EnemyData.attackPatterns[0];
        
        // 데미지 판정 순간에 사거리 내에 있는지 확인 (플레이어가 피했는지 판정, 오차 0.5f 허용)
        float distanceToPlayer = Vector3.Distance(transform.position, controller.PlayerTransform.position);
        Debug.Log($"[디버그] 3. 거리 계산: 현재 거리 = {distanceToPlayer}, 필요 사거리 = {pattern.attackRange + 0.5f}");
        
        if (distanceToPlayer <= pattern.attackRange + 0.5f)
        {
            Debug.Log("[디버그] 4. 사거리 내 타격 성공! 이펙트와 데미지를 적용하러 갑니다.");
            ExecuteMeleeAttack(pattern);
        }
        else
        {
            Debug.LogWarning("[디버그] 실패: 플레이어가 사거리 밖으로 도망쳐서 허공에 빗나갔습니다!");
        }
    }

    /// <summary>
    /// 근접 공격 실행: 사거리 내 플레이어에게 직접 데미지를 가한다.
    /// </summary>
    private void ExecuteMeleeAttack(EnemyAttackPattern pattern)
    {
        Transform player = controller.PlayerTransform;
        Debug.Log($"[{controller.EnemyData.enemyName}] 근접 공격 '{pattern.patternName}' 발동! (데미지: {pattern.damage})");

        // 공격 사운드 재생
        if (pattern.attackSound != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFXAtPoint(pattern.attackSound, transform.position);
        }

        IDamageable target = player.GetComponent<IDamageable>();
        if (target != null && !target.IsDead)
        {
            // 타격 성공 시 이펙트 생성
            if (pattern.attackEffectPrefab != null)
            {
                Instantiate(pattern.attackEffectPrefab, player.position + Vector3.up * 1f, Quaternion.identity);
            }

            DamageInfo info = new DamageInfo {
                RawDamage = pattern.damage,
                Type = DamageType.Melee,
                Attacker = gameObject,
                HitPoint = player.position,
                HitNormal = (player.position - transform.position).normalized,
                KnockbackForce = 0f
            };
            target.TakeDamage(info);
        }
    }

    /// <summary>
    /// 원거리 공격 실행: 투사체 프리팹을 생성하여 플레이어 방향으로 발사한다.
    /// </summary>
    private void ExecuteRangedAttack(EnemyAttackPattern pattern)
    {
        Transform player = controller.PlayerTransform;
        Debug.Log($"[{controller.EnemyData.enemyName}] 원거리 공격 '{pattern.patternName}' 발동! (데미지: {pattern.damage})");

        // 원거리 공격 발사 사운드 재생
        if (pattern.attackSound != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFXAtPoint(pattern.attackSound, transform.position);
        }

        if (pattern.projectilePrefab != null)
        {
            // [최종 수정] 플레이어의 정중앙을 가장 정확하게 찾는 방법 (CapsuleCollider의 중앙값 사용)
            Vector3 targetAimPos = player.position; // 기본값
            Collider mainCollider = player.GetComponent<Collider>(); // 자식 무기 콜라이더가 아닌 '본체' 콜라이더만 가져옴
            if (mainCollider != null)
            {
                targetAimPos = mainCollider.bounds.center;
            }

            // 에디터에서 firePoint를 지정해주면 무조건 거기서 발사 (안 넣으면 대충 가슴 높이)
            Vector3 spawnPosition = firePoint != null ? firePoint.position : transform.position + Vector3.up * 1.5f;
            
            // 목표를 향하는 정확한 회전값 계산
            Quaternion spawnRotation = Quaternion.LookRotation(
                (targetAimPos - spawnPosition).normalized
            );

            GameObject projectile = Instantiate(pattern.projectilePrefab, spawnPosition, spawnRotation);

            Rigidbody projectileRb = projectile.GetComponent<Rigidbody>();
            if (projectileRb != null)
            {
                projectileRb.linearVelocity = spawnRotation * Vector3.forward * pattern.projectileSpeed;
            }
        }
        else
        {
            Debug.LogWarning(
                $"[EnemyCombat] {controller.EnemyData.enemyName}: " +
                $"원거리 패턴 '{pattern.patternName}'에 투사체 프리팹이 할당되지 않았습니다.", this
            );

            // 투사체가 없어도 데미지는 적용 (폴백 처리)
            IDamageable target = player.GetComponent<IDamageable>();
            if (target != null && !target.IsDead)
            {
                DamageInfo info = new DamageInfo {
                    RawDamage = pattern.damage,
                    Type = DamageType.Ranged,
                    Attacker = gameObject,
                    HitPoint = player.position,
                    HitNormal = (player.position - transform.position).normalized,
                    KnockbackForce = 0f
                };
                target.TakeDamage(info);
            }
        }
    }

    /// <summary>
    /// 광역(AoE) 공격 실행: 사거리 내 모든 IDamageable 대상에게 데미지를 가한다.
    /// </summary>
    private void ExecuteAoEAttack(EnemyAttackPattern pattern)
    {
        Debug.Log($"[{controller.EnemyData.enemyName}] 광역 공격 '{pattern.patternName}' 발동! (데미지: {pattern.damage}, 범위: {pattern.attackRange})");

        // 광역 공격 사운드 및 이펙트 스폰 (보스 위치 기준)
        if (pattern.attackSound != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFXAtPoint(pattern.attackSound, transform.position);
        }
        
        if (pattern.attackEffectPrefab != null)
        {
            // 광역 이펙트를 바닥(보스의 발 밑)에 스폰
            Instantiate(pattern.attackEffectPrefab, transform.position, Quaternion.identity);
        }

        Collider[] hitColliders = Physics.OverlapSphere(transform.position, pattern.attackRange);

        foreach (Collider hitCollider in hitColliders)
        {
            if (hitCollider.gameObject == gameObject) continue;

            IDamageable target = hitCollider.GetComponent<IDamageable>();
            if (target != null && !target.IsDead)
            {
                DamageInfo info = new DamageInfo {
                    RawDamage = pattern.damage,
                    Type = DamageType.Magic,
                    Attacker = gameObject,
                    HitPoint = hitCollider.transform.position,
                    HitNormal = (hitCollider.transform.position - transform.position).normalized,
                    KnockbackForce = 0f
                };
                target.TakeDamage(info);
            }
        }
    }
}
