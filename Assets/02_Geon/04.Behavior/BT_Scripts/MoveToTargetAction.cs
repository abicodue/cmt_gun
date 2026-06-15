using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using UnityEngine.AI;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Move To Target", story: "Navigate to [Target]", category: "Action", id: "MoveToTarget_Custom_1")]
public partial class MoveToTargetAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Target;
    [SerializeReference] public BlackboardVariable<float> Speed = new BlackboardVariable<float>(3.5f);
    [SerializeReference] public BlackboardVariable<float> DistanceThreshold = new BlackboardVariable<float>(0.2f);
    
    private NavMeshAgent agent;

    protected override Status OnStart()
    {
        // 내장 노드의 Self 버그 방지 (직접 GetComponent)
        agent = GameObject.GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError($"[MoveToTarget] NavMeshAgent가 없습니다!");
            return Status.Failure;
        }

        if (Target == null || Target.Value == null)
        {
            Debug.LogWarning($"[MoveToTarget] 타겟이 설정되지 않았습니다!");
            return Status.Failure;
        }

        // Debug.Log($"[MoveToTarget] 추적 시작! 목적지: {Target.Value.name} ({Target.Value.transform.position})");
        agent.speed = Speed.Value;
        
        if (agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(Target.Value.transform.position);
        }

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (agent == null || Target == null || Target.Value == null) return Status.Failure;

        // 타겟이 계속 움직이므로 실시간으로 목적지 갱신
        if (agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(Target.Value.transform.position);
        }

        // 거리 확인 후 종료 조건 (거리가 DistanceThreshold 이하일 경우)
        float distance = Vector3.Distance(new Vector3(GameObject.transform.position.x, Target.Value.transform.position.y, GameObject.transform.position.z), Target.Value.transform.position);
        if (distance <= DistanceThreshold.Value)
        {
            return Status.Success;
        }

        return Status.Running;
    }
}
