using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Set Agent Speed", story: "Set [Self] move speed to [Speed]", category: "Enemy AI", id: "44e50c3b65d7d146365c9f46320c2a1b")]
public partial class SetAgentSpeedAction : Action
{

    [SerializeReference] public BlackboardVariable<GameObject> Self; // 직렬화 오류 방지용 유지
    [SerializeReference] public BlackboardVariable<float> Speed;

    protected override Status OnStart()
    {
        // 💡 블랙보드에 Self 변수가 등록되지 않아 뻗는 버그 해결!
        // Action의 내장 프로퍼티인 GameObject를 직접 사용합니다.
        NavMeshAgent agent = GameObject.GetComponent<NavMeshAgent>();

        if (agent != null)
        {
            // 💡 블랙보드에 있는 속도(ChaseSpeed 또는 PatrolSpeed)를 에이전트에 즉시 적용!
            agent.speed = Speed.Value;
            // Debug.Log($"[SetAgentSpeedAction] 에이전트 스피드 세팅: {Speed.Value}");

            // 멈춰있던 상태(Stop Agent)였다면 다시 움직일 수 있게 브레이크를 풀어줍니다.
            agent.isStopped = false;

            return Status.Success;
        }

        Debug.LogError($"[SetAgentSpeedAction] 치명적 오류: 몬스터({GameObject.name})에게 NavMeshAgent 컴포넌트가 없습니다!");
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

