using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

/// <summary>
/// 실시간 도망 노드: 타겟(플레이어)의 반대 방향으로 0.5초마다 목적지를 갱신하며 도망친다.
/// 기존 Get Flee Position + Navigate 를 하나로 합쳐서, 플레이어가 쫓아와도 실시간으로 경로를 수정한다.
/// 
/// [사용법] 비헤이비어 트리에서 Check Bool → Set Agent Speed → Flee From Target 순서로 배치.
/// </summary>
[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Flee From Target",
    story: "Flee from [Target] by [FleeDistance]",
    category: "Action/Enemy",
    id: "FleeFromTarget_Custom_1"
)]
public partial class FleeFromTargetAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Target;

    [Tooltip("타겟으로부터 얼마나 멀리 도망갈 것인가")]
    [SerializeReference] public BlackboardVariable<float> FleeDistance = new BlackboardVariable<float>(15f);

    [Tooltip("목적지 재계산 주기 (초). 낮을수록 민첩하지만 성능 부담 증가")]
    [SerializeReference] public BlackboardVariable<float> RecalculateInterval = new BlackboardVariable<float>(0.5f);

    // ─── 런타임 상태 ───
    private NavMeshAgent agent;
    private float recalculateTimer;

    protected override Status OnStart()
    {
        if (Target == null || Target.Value == null)
        {
            Debug.LogWarning("[FleeFromTarget] 타겟이 없어서 도망갈 수 없습니다.");
            return Status.Failure;
        }

        agent = GameObject.GetComponent<NavMeshAgent>();
        if (agent == null || !agent.isOnNavMesh)
        {
            Debug.LogError($"[FleeFromTarget] {GameObject.name}: NavMeshAgent가 없거나 NavMesh 위에 있지 않습니다!");
            return Status.Failure;
        }

        // 시작하자마자 즉시 첫 도망 경로 계산
        recalculateTimer = 0f;
        RecalculateFleeDestination();

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (Target == null || Target.Value == null || agent == null)
        {
            return Status.Failure;
        }

        // 타이머 감소 → 주기마다 도망 목적지를 실시간 갱신
        recalculateTimer -= Time.deltaTime;
        if (recalculateTimer <= 0f)
        {
            recalculateTimer = RecalculateInterval.Value;
            RecalculateFleeDestination();
        }

        // 도망 상태를 유지 (외부에서 BT가 끊어줄 때까지 계속 Running)
        return Status.Running;
    }

    protected override void OnEnd()
    {
        // 노드가 끝나면(BT가 끊으면) 에이전트를 멈춤
        if (agent != null && agent.isOnNavMesh)
        {
            agent.ResetPath();
        }
    }

    /// <summary>
    /// 현재 플레이어 위치를 기준으로 반대 방향의 새로운 도망 좌표를 계산하고,
    /// NavMeshAgent에 즉시 목적지를 설정한다.
    /// </summary>
    private void RecalculateFleeDestination()
    {
        Transform self = GameObject.transform;
        Transform target = Target.Value.transform;

        // 1. 타겟의 반대 방향 계산 (타겟 → 나)
        Vector3 fleeDir = (self.position - target.position).normalized;
        fleeDir.y = 0f;

        // 예외 처리: 위치가 완전히 겹쳐있을 경우 랜덤 방향
        if (fleeDir.sqrMagnitude < 0.01f)
        {
            fleeDir = UnityEngine.Random.insideUnitSphere;
            fleeDir.y = 0f;
            fleeDir.Normalize();
        }

        // 2. 예상 도망 목적지
        Vector3 targetFleePos = self.position + fleeDir * FleeDistance.Value;

        // 3. NavMesh 위의 유효한 위치 찾기
        NavMeshHit hit;
        if (NavMesh.SamplePosition(targetFleePos, out hit, FleeDistance.Value, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
            return;
        }

        // 4. (예외 처리) 등 뒤가 막혀있으면 랜덤 방향으로 피신
        Vector3 randomDir = UnityEngine.Random.insideUnitSphere * FleeDistance.Value;
        randomDir.y = 0f;
        if (NavMesh.SamplePosition(self.position + randomDir, out hit, FleeDistance.Value, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }
}
