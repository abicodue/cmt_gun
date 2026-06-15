using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using UnityEngine.AI;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "StopAgent ", story: "Stop [Self] NavMeshAgent", category: "Enemy AI", id: "8be99edafc1e0bb4e7b5ef98a566b4e2")]
public partial class StopAgentAction : Action
{

    // 블랙보드에서 내 자신(몬스터)을 받아올 방 (사용 안 함, 에러 방지용)
    [SerializeReference] public BlackboardVariable<GameObject> Self;

    protected override Status OnStart()
    {
        NavMeshAgent agent = GameObject.GetComponent<NavMeshAgent>();

        if (agent != null)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            return Status.Success;
        }

        Debug.LogError($"[StopAgentAction] 치명적 오류: 몬스터({GameObject.name})에게 NavMeshAgent 컴포넌트가 없습니다!");
        return Status.Failure;
    }
}