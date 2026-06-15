using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Update Last Attack Time", story: "Set [lastAttackTime] to current time", category: "Enemy AI", id: "408f9571ca5896c857190c9d076d731b")]
public partial class UpdateLastAttackTimeAction : Action
{

    [Tooltip("기록을 덮어씌울 블랙보드 변수")]
    [SerializeReference] public BlackboardVariable<float> lastAttackTime;

    protected override Status OnStart()
    {
        // 💡 공격이 끝난 바로 지금 이 순간의 시간(Time.time)을 블랙보드에 저장합니다.
        lastAttackTime.Value = Time.time;

        return Status.Success; // 즉시 성공 반환
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }

    protected override void OnEnd()
    {
    }
}

