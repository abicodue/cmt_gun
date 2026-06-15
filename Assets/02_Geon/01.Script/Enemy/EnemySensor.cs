using UnityEngine;
using Unity.Behavior;

/// <summary>
/// 몬스터의 시야 감지(플레이어 탐색, 거리/각도/장애물 판정)를 전담하는 컴포넌트.
/// 비헤이비어 트리의 블랙보드에 감지 결과를 직접 기록한다.
/// 
/// [SRP] EnemyController로부터 분리된 단일 책임 컴포넌트.
/// </summary>
public class EnemySensor : MonoBehaviour
{
    // ─── 최적화 설정 ───
    private const float VISION_UPDATE_INTERVAL = 0.2f; // 0.2초마다(1초에 5번) 갱신
    private float visionUpdateTimer = 0f;

    // ─── 외부 컴포넌트 참조 ───
    private EnemyController controller;
    private BehaviorGraphAgent behaviorAgent;

    // ─── 상태 변경 감지용 ───
    private bool lastCanSeeTarget = false;
    private bool lastInAttackRange = false;

    private void Start()
    {
        controller = GetComponent<EnemyController>();
        behaviorAgent = GetComponent<BehaviorGraphAgent>();
    }

    private void Update()
    {
        if (!Application.isPlaying) return;
        if (behaviorAgent == null || behaviorAgent.BlackboardReference == null) return;
        if (controller == null || controller.EnemyData == null) return;

        visionUpdateTimer -= Time.deltaTime;
        if (visionUpdateTimer <= 0f)
        {
            visionUpdateTimer = VISION_UPDATE_INTERVAL;
            UpdateVisionSensor();
        }
    }

    // ───────────────────────────────────────────
    //  시야 감지 로직
    // ───────────────────────────────────────────

    /// <summary>
    /// 플레이어와의 거리와 시야각을 계산하여 블랙보드에 즉시 꽂아넣습니다.
    /// </summary>
    private void UpdateVisionSensor()
    {
        SO_EnemyData data = controller.EnemyData;

        // 1. 플레이어 찾기
        Transform playerTransform = controller.PlayerTransform;
        GameObject targetPlayer = playerTransform != null ? playerTransform.gameObject : null;

        // 캐싱된 타겟이 파괴/실종되었다면 다시 탐색 (안전장치)
        if (targetPlayer == null)
        {
            targetPlayer = GameObject.FindGameObjectWithTag("Player");
            if (targetPlayer == null)
            {
                var reader = Object.FindFirstObjectByType<PlayerInputReader>();
                if (reader != null) targetPlayer = reader.gameObject;
            }
            if (targetPlayer != null)
            {
                controller.SetTarget(targetPlayer.transform);
                playerTransform = targetPlayer.transform;
            }
        }

        if (targetPlayer == null)
        {
            behaviorAgent.BlackboardReference.SetVariableValue("CanSeeTarget", false);
            behaviorAgent.BlackboardReference.SetVariableValue("DistanceToTarget", 9999f);
            return;
        }

        // 2. 거리 계산
        float distance = Vector3.Distance(transform.position, targetPlayer.transform.position);
        behaviorAgent.BlackboardReference.SetVariableValue("DistanceToTarget", distance);
        behaviorAgent.BlackboardReference.SetVariableValue("Target", targetPlayer);

        bool visible = false;

        // 3. 시야각 및 장애물 판정
        if (distance <= data.detectRadius)
        {
            Vector3 toTarget = targetPlayer.transform.position - transform.position;
            toTarget.y = 0f;

            float angle = Vector3.Angle(transform.forward, toTarget.normalized);

            if (angle <= data.viewAngle * 0.5f)
            {
                Vector3 origin = transform.position + Vector3.up * 1.5f;
                Vector3 dir = (targetPlayer.transform.position + Vector3.up * 1.0f - origin).normalized;

                RaycastHit[] hits = Physics.RaycastAll(origin, dir, distance, data.obstacleLayer);
                bool blocked = false;
                foreach (var h in hits)
                {
                    if (h.collider.gameObject == this.gameObject || h.collider.transform.root.gameObject == this.gameObject ||
                        h.collider.gameObject == targetPlayer || h.collider.transform.root.gameObject == targetPlayer)
                    {
                        continue;
                    }
                    blocked = true;
                    // Debug.Log($"[EnemySensor] 시야 가려짐! 가림막:{h.collider.gameObject.name}");
                    break;
                }

                if (!blocked)
                {
                    visible = true;
                    // Debug.Log($"[EnemySensor] 발견 성공! (거리:{distance:F1}/{data.detectRadius}, 각도:{angle:F1}/{data.viewAngle * 0.5f})");

                    // Passive 성향: 시야에 자연스럽게 들어왔을 때도 어그로 타이머 충전
                    if (data.faction == Faction.Passive)
                    {
                        controller.ActivateHitAggro();
                    }
                }
            }
            else
            {
                // Debug.Log($"[EnemySensor] 시야각 벗어남 (내 각도:{angle:F1} / 허용각도:{data.viewAngle * 0.5f})");
            }
        }

        // 버그 수정: 피격으로 인한 강제 시야 확보 (팩션 상관없이 공통 적용)
        if (controller.IsHitAggro)
        {
            visible = true;
            // Debug.Log($"[EnemySensor] 피격으로 인한 강제 시야 확보");
        }

        // 4. 블랙보드 강제 동기화
        behaviorAgent.BlackboardReference.SetVariableValue("CanSeeTarget", visible);

        if (visible)
        {
            behaviorAgent.BlackboardReference.SetVariableValue("LastKnownPosition", targetPlayer.transform.position);
        }

        // 5. BT 강제 인터럽트 (상태 변경 시 재평가)
        float atkRange = (data.attackPatterns != null && data.attackPatterns.Count > 0) ? data.attackPatterns[0].attackRange : 5f;
        bool inAttackRange = distance <= atkRange;

        // 현재 애니메이터가 "Attack" 태그 모션을 재생 중인지 확인
        Animator anim = controller.GetComponentInChildren<Animator>();
        bool isAttacking = anim != null && anim.GetCurrentAnimatorStateInfo(0).IsTag("Attack");

        // 공격 중이 아닐 때만 재시작(인터럽트) 허용!
        if (!isAttacking)
        {
            if (visible != lastCanSeeTarget || (visible && inAttackRange != lastInAttackRange))
            {
                // Debug.Log($"[EnemySensor] ⚠️ 상태 변경 감지! (시야: {lastCanSeeTarget}->{visible}, 공격사거리: {lastInAttackRange}->{inAttackRange}) -> BT 강제 재시작!");
                lastCanSeeTarget = visible;
                lastInAttackRange = inAttackRange;
                behaviorAgent.Restart();
            }
        }
    }
}
