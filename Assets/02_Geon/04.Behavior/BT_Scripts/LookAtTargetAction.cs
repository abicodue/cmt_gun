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

        bool isLookingAtTarget = PerformLookAt();

        // Continuous 체크가 켜져 있으면 영원히 Running, 
        // 꺼져 있다면 목표 각도(5도 이내)에 도달할 때까지 Running을 반환하여 트리를 멈춰세웁니다.
        return Continuous.Value ? Status.Running : (isLookingAtTarget ? Status.Success : Status.Running);
    }

    protected override Status OnUpdate()
    {
        if (Target == null || Target.Value == null) return Status.Failure;

        bool isLookingAtTarget = PerformLookAt();

        return Continuous.Value ? Status.Running : (isLookingAtTarget ? Status.Success : Status.Running);
    }

    /// <summary>
    /// 플레이어 쪽으로 몸을 회전시키고, 완전히 마주보았는지(각도 오차 5도 이내) 여부를 반환합니다.
    /// </summary>
    private bool PerformLookAt()
    {
        Vector3 direction = Target.Value.transform.position - GameObject.transform.position;
        direction.y = 0; // Y축 회전만 (위아래로는 안 쳐다보게)
        
        if (direction.sqrMagnitude <= 0.001f) return true;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        
        // 너무 즉각적으로 팍 돌지 않도록 약간 부드럽게 (회전 속도를 15f 정도로 조금 더 올려서 답답하지 않게 조절)
        GameObject.transform.rotation = Quaternion.Slerp(GameObject.transform.rotation, targetRotation, Time.deltaTime * 15f);

        // 현재 각도와 타겟 각도의 차이를 계산
        float angleDifference = Quaternion.Angle(GameObject.transform.rotation, targetRotation);
        
        // 5도 이내로 마주보게 되면 회전 완료로 간주 (true 반환)
        return angleDifference <= 5f;
    }
}
