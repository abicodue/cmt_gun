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
        if (lastAttackTime == null || cooldown == null)
        {
            Debug.LogError("[CheckCooldown] 변수 연결 누락!");
            return false;
        }

        float lastTime = lastAttackTime.Value;
        float coolTime = cooldown.Value;

        // 🚨 바인딩 버그 우회
        var bAgent = GameObject.GetComponent<Unity.Behavior.BehaviorGraphAgent>();
        if (bAgent != null && bAgent.BlackboardReference != null)
        {
            if (!string.IsNullOrEmpty(lastAttackTime.Name))
                bAgent.BlackboardReference.GetVariableValue(lastAttackTime.Name, out lastTime);
            if (!string.IsNullOrEmpty(cooldown.Name))
                bAgent.BlackboardReference.GetVariableValue(cooldown.Name, out coolTime);
        }

        bool result = (Time.time - lastTime) >= coolTime;
        Debug.LogWarning($"[CheckCooldown] (Time:{Time.time:F1} - Last:{lastTime}) >= Cool:{coolTime} => {result}");
        
        return result;
    }

    public override void OnStart()
    {
    }

    public override void OnEnd()
    {
    }
}
