using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Check Boss Cooldown Action", story: "Is Cooldown Ready? (Last: [LastAttackTime], Cool: [Cooldown])", category: "Action/Custom Conditions", id: "check_boss_cooldown_action_123")]
public partial class CheckBossCooldownAction : Action
{
    [SerializeReference] public BlackboardVariable<float> LastAttackTime;
    [SerializeReference] public BlackboardVariable<float> Cooldown;

    protected override Status OnStart()
    {
        if (LastAttackTime == null || Cooldown == null)
        {
            Debug.LogError("[CheckBossCooldownAction] 변수 연결 객체가 Null입니다!");
            return Status.Failure;
        }

        float lastTime = 0f;
        float coolTime = 0f;

        // 🚨 유니티 비헤이비어 바인딩 버그 우회 강제 읽기
        var bAgent = GameObject.GetComponent<Unity.Behavior.BehaviorGraphAgent>();
        if (bAgent != null && bAgent.BlackboardReference != null)
        {
            if (!string.IsNullOrEmpty(LastAttackTime.Name))
                bAgent.BlackboardReference.GetVariableValue(LastAttackTime.Name, out lastTime);
            else
                lastTime = LastAttackTime.Value; 
            
            if (!string.IsNullOrEmpty(Cooldown.Name))
                bAgent.BlackboardReference.GetVariableValue(Cooldown.Name, out coolTime);
            else
                coolTime = Cooldown.Value; 
        }
        else
        {
            lastTime = LastAttackTime.Value;
            coolTime = Cooldown.Value;
        }

        bool isReady = Time.time >= lastTime + coolTime;
        
        Debug.LogWarning($"[CheckBossCooldownAction] (현재시간:{Time.time:F1} - 마지막공격:{lastTime}) >= 쿨타임:{coolTime} ? => {(isReady ? "성공(통과)" : "실패(튕김)")}");
        
        return isReady ? Status.Success : Status.Failure;
    }
}
