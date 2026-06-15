using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using UnityEngine.AI;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Move To Patrol Position", story: "Navigate to [TargetPosition]", category: "Action", id: "MoveToPatrolPosition_Custom_1")]
public partial class MoveToPatrolPositionAction : Action
{
    [SerializeReference] public BlackboardVariable<Vector3> TargetPosition;
    
    private NavMeshAgent agent;

    private float timeoutTimer;

    protected override Status OnStart()
    {
        // 내장 노드의 Self 버그를 피하기 위해 GameObject (자기 자신)을 직접 캐싱
        agent = GameObject.GetComponent<NavMeshAgent>();
        if (agent == null) return Status.Failure;

        if (TargetPosition == null) return Status.Failure;

        timeoutTimer = 10f;

        // 도착지가 내 위치와 똑같다면 바로 성공 처리
        float distance = Vector3.Distance(new Vector3(GameObject.transform.position.x, TargetPosition.Value.y, GameObject.transform.position.z), TargetPosition.Value);
        if (distance <= 0.2f)
        {
            return Status.Success;
        }

        if (agent.isOnNavMesh)
        {
            agent.SetDestination(TargetPosition.Value);
        }

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (agent == null) return Status.Failure;

        timeoutTimer -= Time.deltaTime;

        if (timeoutTimer <= 0f ) {
            return Status.Failure;
        }

        if (!agent.pathPending && agent.remainingDistance <= 0.2f)
        {
            return Status.Success;
        }

        return Status.Running;
    }
}
