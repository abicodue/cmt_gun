using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Look At Target", story: "Look at [Target]", category: "Action", id: "LookAtTarget_Custom_1")]
public partial class LookAtTargetAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Target;
    
    // 이 노드는 즉시 성공을 반환할지, 아니면 지속적으로 바라볼지 결정
    [SerializeReference] public BlackboardVariable<bool> Continuous = new BlackboardVariable<bool>(false);

    protected override Status OnStart()
    {
        if (Target == null || Target.Value == null) return Status.Failure;

        // 💡 공격/쳐다보기 시 순찰 이동을 완전히 멈추도록 강제 정지!
        UnityEngine.AI.NavMeshAgent agent = GameObject.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null && agent.isOnNavMesh)
        {
            // Debug.Log($"[LookAtTarget] 에이전트 정지 명령 실행! (Target: {Target.Value.name})");
            agent.isStopped = true;
            agent.ResetPath();
        }

        PerformLookAt();

        return Continuous.Value ? Status.Running : Status.Success;
    }

    protected override Status OnUpdate()
    {
        if (Target == null || Target.Value == null) return Status.Failure;

        PerformLookAt();

        return Continuous.Value ? Status.Running : Status.Success;
    }

    private void PerformLookAt()
    {
        Vector3 direction = Target.Value.transform.position - GameObject.transform.position;
        direction.y = 0; // Y축 회전만 (위아래로는 안 쳐다보게)
        
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            // 너무 즉각적으로 팍 돌지 않도록 약간 부드럽게 (원한다면 변경 가능)
            GameObject.transform.rotation = Quaternion.Slerp(GameObject.transform.rotation, targetRotation, Time.deltaTime * 10f);
        }
    }
}
