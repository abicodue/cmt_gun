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
    private IEnemyHpUI hpUI; // [새로 추가] 결합도가 완전히 분리된 체력바 인터페이스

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

            // [새로 추가] UI 초기화 분기
            if (controller.EnemyData.enemyRank == EnemyRank.Boss)
            {
                // 보스몹은 스폰 즉시 전역 보스 체력바 UI를 띄움
                if (BossHpUI.Instance != null)
                {
                    BossHpUI.Instance.ShowBoss(controller.EnemyData.enemyName, controller.EnemyData.maxHp);
                }

                // [새로 추가] 보스 브금 스르륵 재생!
                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlayBGM("BGM/BossBGM");
                }
            }
            else
            {
                // 일반 몬스터는 피격 시점에 체력바를 동적 생성하도록 Start에서는 아무것도 하지 않습니다.
            }
        }
    }

    private void Update()
    {
        // 일반 몬스터의 체력바가 활성화된 상태일 때만 처리
        if (hpUI != null && controller != null && controller.EnemyData.enemyRank != EnemyRank.Boss)
        {
            // 1. 피격 당해서 분노(어그로) 상태인지 확인
            bool isFighting = controller.IsHitAggro;

            // 2. 피격당하지 않았더라도 플레이어를 시야(CanSeeTarget)에 포착하고 전투 중인지 확인
            if (!isFighting && behaviorAgent != null && behaviorAgent.BlackboardReference != null)
            {
                behaviorAgent.BlackboardReference.GetVariableValue("CanSeeTarget", out isFighting);
            }

            // 전투 중이라면 체력바가 사라지지 않도록 계속 시간을 연장시킵니다.
            if (isFighting)
            {
                hpUI.KeepVisible();
            }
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

        // [추가] 몬스터 등급에 따른 체력바 분기 처리
        if (controller.EnemyData.enemyRank == EnemyRank.Boss)
        {
            // 보스몹의 경우 전역 보스 체력바 갱신
            if (BossHpUI.Instance != null)
            {
                BossHpUI.Instance.UpdateHp(currentHp);
            }
        }
        else
        {
            // 일반 몬스터의 경우, 첫 피격 시점에 체력바를 풀에서 빌려옵니다.
            if (hpUI == null)
            {
                if (EnemyHpUIManager.Instance != null)
                {
                    hpUI = EnemyHpUIManager.Instance.GetHpBar();
                    hpUI?.Initialize(transform, controller.EnemyData.maxHp);
                }
            }

            // 일반몹 체력바 업데이트
            hpUI?.UpdateHp(currentHp);
        }

        // 피격 움찔 애니메이션 (체력이 남아있을 때만)
        if (animator != null && currentHp > 0)
        {
            // [버그 수정] 애니메이터 트리거 큐잉(Trigger Queueing) 방지
            // 피격 전에 BT가 눌러둔 공격 트리거가 피격 모션 이후에 뜬금없이 발사되는 것을 막기 위해,
            // Hit 모션에 들어가기 전에 예약된 모든 트리거를 강제로 싹 다 지워버립니다.
            foreach (AnimatorControllerParameter param in animator.parameters)
            {
                if (param.type == AnimatorControllerParameterType.Trigger)
                {
                    animator.ResetTrigger(param.name);
                }
            }
            
            animator.SetTrigger("Hit");
        }

        // [새로 추가] 일반 몬스터 피격 사운드 재생
        if (controller.EnemyData.enemyRank != EnemyRank.Boss && !string.IsNullOrEmpty(controller.EnemyData.hitSoundPath) && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFXAtPoint(controller.EnemyData.hitSoundPath, transform.position);
        }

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

        // [새로 추가] 사망 사운드 재생 및 오디오 더킹 적용
        if (SoundManager.Instance != null)
        {
            // 보스일 경우 2초짜리 사운드를 3.5초로 늘리기 위해 Pitch(재생 속도)를 약 0.57로 낮춥니다.
            // 속도가 느려지면서 음정이 확 낮아져 훨씬 더 악마적이고 거대한 괴물의 소리가 됩니다!
            float deathPitch = (controller.EnemyData.enemyRank == EnemyRank.Boss) ? 0.57f : 1.0f;
            
            if (controller.EnemyData.enemyRank == EnemyRank.Boss)
            {
                SoundManager.Instance.PlaySFXAtPoint("Geon/BossDieSFX", transform.position, volumeMultiplier: 1.0f, pitch: deathPitch, maxDistance: 50f);
            }
            else if (!string.IsNullOrEmpty(data.deathSoundPath))
            {
                SoundManager.Instance.PlaySFXAtPoint(data.deathSoundPath, transform.position, volumeMultiplier: 1.0f, pitch: deathPitch);
            }
            
            // 보스일 경우 브금을 확 줄여서 신음소리(3초 이상)가 강조되게 만듭니다.
            if (controller.EnemyData.enemyRank == EnemyRank.Boss)
            {
                SoundManager.Instance.DuckBGM(targetVolumeRatio: 0.1f, duckDuration: 3.5f, restoreDuration: 2.0f);
            }
        }

        // 1. 사망 판정 즉시 애니메이터 파라미터 업데이트 (피격, 공격 모션 덮어쓰기 원천 차단)
        if (animator != null)
        {
            animator.SetBool("IsDead", true);
            animator.ResetTrigger("Attack");
            animator.ResetTrigger("Hit");
        }

        // 2. 더 이상 공격받거나 길을 막지 않도록 물리 충돌체 및 AI 최우선 정지
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
        
        // 비헤이비어 트리가 꺼져도 백그라운드에서 발악하며 Idle을 덮어씌우는 것을 원천 차단하기 위해
        // 끄는 것이 아니라 아예 컴포넌트 자체를 산산조각 내서 파괴해버립니다!
        if (behaviorAgent != null) Destroy(behaviorAgent);
        if (navAgent != null) navAgent.enabled = false;

        // [새로 추가] 몬스터가 죽으면 머리 위 체력바를 창고(Pool)로 깔끔하게 반납
        // [수정] 몬스터 등급에 따른 체력바 숨김 처리 분기
        if (controller.EnemyData.enemyRank == EnemyRank.Boss)
        {
            if (BossHpUI.Instance != null)
            {
                BossHpUI.Instance.HideBoss();
            }

            // [새로 추가] 보스가 죽으면 다시 평화로운 메인 브금으로 복귀!
            if (SoundManager.Instance != null)
            {
                // 신음소리와 여운을 느낄 수 있도록 4초 뒤에 일반 브금으로 천천히(4초 동안) 전환합니다.
                SoundManager.Instance.PlayBGM("BGM/MainBGM", fadeDuration: 4f, delay: 4f);
            }
        }
        else
        {
            hpUI?.RemoveBar();
            hpUI = null;
        }

        // 3. 가장 마지막에 사망 애니메이션 재생 
        // (트리가 비동기적으로 꺼지면서 1프레임 뒤에 초기화할 수 있으므로, 아주 살짝 딜레이를 줍니다)
        Invoke(nameof(PlayDeathAnimation), 0.05f);

        // 아이템 드롭을 EnemyLoot에 위임
        if (loot != null)
        {
            loot.DropItems();
        }

        // 몬스터 오브젝트 지연 파괴 (사망 애니메이션을 볼 수 있도록 3초 대기)
        Destroy(gameObject, 3f);
    }

    private void PlayDeathAnimation()
    {
        Debug.Log($"[{gameObject.name}] 사망 딜레이(0.05초) 통과! 애니메이터 트리거 발사!");
        if (animator != null)
        {
            animator.SetTrigger("Die");      // 모든 차단이 끝난 후 안전하게 사망 명령 하달!
        }
    }
}
