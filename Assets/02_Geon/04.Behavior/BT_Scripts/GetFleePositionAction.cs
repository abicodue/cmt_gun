using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Get Flee Position", story: "Get flee position away from [Target] by [FleeDistance] and save to [Result]", category: "Action/Enemy", id: "GetFleePosition_Custom_1")]
public partial class GetFleePositionAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Target;
    [Tooltip("얼마나 멀리 도망갈 것인가")]
    [SerializeReference] public BlackboardVariable<float> FleeDistance = new BlackboardVariable<float>(15f);
    [SerializeReference] public BlackboardVariable<Vector3> Result;

    protected override Status OnStart()
    {
        if (Target == null || Target.Value == null)
        {
            Debug.LogWarning("[GetFleePosition] 타겟이 없어서 도망갈 수 없습니다.");
            return Status.Failure;
        }

        Transform self = GameObject.transform;
        Transform target = Target.Value.transform;

        // 1. 타겟의 반대 방향 계산 (타겟 -> 나)
        Vector3 fleeDir = (self.position - target.position).normalized;
        fleeDir.y = 0f;

        // 예외 처리: 위치가 완전히 겹쳐있을 경우 랜덤 방향
        if (fleeDir.sqrMagnitude < 0.01f)
        {
            fleeDir = UnityEngine.Random.insideUnitSphere;
            fleeDir.y = 0f;
            fleeDir.Normalize();
        }

        // 2. 예상 도망 목적지 계산
        Vector3 targetFleePos = self.position + fleeDir * FleeDistance.Value;

        // 3. 해당 목적지 근처에서 가장 가까운 걸어갈 수 있는 땅(NavMesh) 찾기
        NavMeshHit hit;
        if (NavMesh.SamplePosition(targetFleePos, out hit, FleeDistance.Value, NavMesh.AllAreas))
        {
            Result.Value = hit.position;
            return Status.Success;
        }

        // 4. (예외 처리) 만약 등 뒤가 절벽이거나 벽으로 막혀있어서 땅을 못 찾았다면,
        // 차선책으로 내 위치 주변의 랜덤한 안전한 위치로라도 피신합니다.
        Vector3 randomDir = UnityEngine.Random.insideUnitSphere * FleeDistance.Value;
        if (NavMesh.SamplePosition(self.position + randomDir, out hit, FleeDistance.Value, NavMesh.AllAreas))
        {
            Result.Value = hit.position;
            return Status.Success;
        }

        return Status.Failure; // 사방이 막혔을 경우 실패
    }
}
