using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "GetNextPatrolPoint", story: "Get next patrol point", category: "Enemy AI", id: "9136cc448354fea8b84d39b799e2b647")]
public partial class GetNextPatrolPointAction : Action
{
    
    [SerializeReference] public BlackboardVariable<int> currentPointIndex; 
    [SerializeReference] public BlackboardVariable<Vector3> outputPosition;

    protected override Status OnStart()
    {
        // GameObject는 Action 클래스 안에 이미 내장되어 있는 변수입니다.
        EnemyController controller = GameObject.GetComponent<EnemyController>();

        if (controller != null)
        {
            // 컨트롤러에서 좌표 받아오기
            Vector3 targetPos = controller.GetPatrolPosition(currentPointIndex.Value);

            // 블랙보드에 저장 및 인덱스 증가
            outputPosition.Value = targetPos;
            currentPointIndex.Value++;

            return Status.Success;
        }

        Debug.LogWarning("EnemyController를 찾을 수 없습니다!");
        return Status.Failure;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }

    protected override void OnEnd()
    {
    }
}

