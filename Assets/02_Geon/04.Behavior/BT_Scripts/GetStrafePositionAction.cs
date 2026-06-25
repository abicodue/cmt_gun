using System;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Get Strafe Position", story: "Get a strafe position around [Target] at [Radius] and store in [OutputPosition]", category: "Action", id: "b2c3d4e5-f6a7-8b9c-0d1e-2f3a4b5c6d7e")]
public partial class GetStrafePositionAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Target;
    [SerializeReference] public BlackboardVariable<float> Radius;
    [SerializeReference] public BlackboardVariable<Vector3> OutputPosition;

    protected override Status OnStart()
    {
        if (Target.Value == null)
            return Status.Failure;

        // 타겟의 주변을 맴돌기 위해 랜덤 각도를 구함
        float randomAngle = UnityEngine.Random.Range(0f, 360f);
        
        // 원형 궤도상의 좌표 계산 (x, z 평면)
        Vector3 offset = new Vector3(Mathf.Sin(randomAngle * Mathf.Deg2Rad), 0, Mathf.Cos(randomAngle * Mathf.Deg2Rad)) * Radius.Value;
        Vector3 targetPos = Target.Value.transform.position + offset;

        // NavMesh 상의 갈 수 있는 안전한 지형인지 5유닛 반경 내에서 검사
        NavMeshHit hit;
        if (NavMesh.SamplePosition(targetPos, out hit, 5.0f, NavMesh.AllAreas))
        {
            OutputPosition.Value = hit.position;
            return Status.Success;
        }

        // 지형이 막혀있다면 실패 처리 (상위 Selector가 다른 행동을 찾게 함)
        return Status.Failure;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }
}
