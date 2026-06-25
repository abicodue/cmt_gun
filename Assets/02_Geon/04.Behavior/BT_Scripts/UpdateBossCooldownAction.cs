using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Update Boss Cooldown", story: "Set [LastAttackTime] to current time", category: "Action", id: "a1b2c3d4-e5f6-7a8b-9c0d-1e2f3a4b5c6d")]
public partial class UpdateBossCooldownAction : Action
{
    [SerializeReference] public BlackboardVariable<float> LastAttackTime;

    protected override Status OnStart()
    {
        // 쿨타임 도장을 현재 시간으로 즉시 갱신 (애니메이션 캔슬 등 꼼수 연타 방지용)
        LastAttackTime.Value = Time.time;
        return Status.Success;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }
}
