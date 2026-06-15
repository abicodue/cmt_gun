using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "Check Cooldown", story: "Is Cooldown Ready? (LastAttack: [lastAttackTime], Cooldown: [cooldown])", category: "Conditions", id: "29cd69cb68b7a5d0c50177b7c34f7557")]
public partial class CheckCooldownCondition : Condition
{

    [Tooltip("마지막으로 공격했던 시간")]
    [SerializeReference] public BlackboardVariable<float> lastAttackTime;

    [Tooltip("공격 쿨타임 (예: 3초)")]
    [SerializeReference] public BlackboardVariable<float> cooldown;

    public override bool IsTrue()
    {
        // 💡 방어 코드: 변수 연결을 깜빡했을 경우 에러 내지 않고 False 처리
        if (lastAttackTime == null || cooldown == null)
        {
            return false;
        }

        // 현재 시간 - 마지막 공격 시간이 쿨타임보다 크거나 같으면 True 반환
        return Time.time - lastAttackTime.Value >= cooldown.Value;
    }

    public override void OnStart()
    {
    }

    public override void OnEnd()
    {
    }
}
