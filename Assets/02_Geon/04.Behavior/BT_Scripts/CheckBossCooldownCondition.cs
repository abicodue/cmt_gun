using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Behavior.Condition(name: "Check Boss Cooldown", story: "Check if [Cooldown] has elapsed since [LastAttackTime]", category: "Conditions", id: "5f8a2b1c-9e3d-4a1b-8c7d-6e5f4a3b2c1d")]
public partial class CheckBossCooldownCondition : Condition
{
    [SerializeReference] public BlackboardVariable<float> LastAttackTime;
    [SerializeReference] public BlackboardVariable<float> Cooldown;

    public override bool IsTrue()
    {
        if (LastAttackTime == null || Cooldown == null)
        {
            Debug.LogError("[CheckBossCooldown] 변수 연결 객체가 Null입니다!");
            return false;
        }

        float lastTime = 0f;
        float coolTime = 0f;

        // 🚨 유니티 비헤이비어 바인딩 버그 우회 강제 읽기 (Value 접근 전 수행)
        var bAgent = GameObject.GetComponent<Unity.Behavior.BehaviorGraphAgent>();
        if (bAgent != null && bAgent.BlackboardReference != null)
        {
            if (!string.IsNullOrEmpty(LastAttackTime.Name))
                bAgent.BlackboardReference.GetVariableValue(LastAttackTime.Name, out lastTime);
            else
                lastTime = LastAttackTime.Value; // Fallback
            
            if (!string.IsNullOrEmpty(Cooldown.Name))
                bAgent.BlackboardReference.GetVariableValue(Cooldown.Name, out coolTime);
            else
                coolTime = Cooldown.Value; // Fallback
        }
        else
        {
            // Fallback
            lastTime = LastAttackTime.Value;
            coolTime = Cooldown.Value;
        }

        bool result = Time.time >= lastTime + coolTime;
        
        Debug.LogWarning($"[CheckBossCooldown] IsTrue() -> Time:{Time.time:F1} >= ({LastAttackTime.Name}:{lastTime} + {Cooldown.Name}:{coolTime}) => {result}");
        
        return result;
    }

    public override void OnStart()
    {
        Debug.LogWarning("[CheckBossCooldown] OnStart() 호출됨!");
    }

    public override void OnEnd()
    {
        Debug.LogWarning("[CheckBossCooldown] OnEnd() 호출됨!");
    }
}
