using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Check Distance Less Than", story: "Check if [Distance] is <= [Threshold]", category: "Action/Custom Conditions", id: "CheckDistLess_Custom_1")]
public partial class CheckDistanceLessThanAction : Action
{
    [SerializeReference] public BlackboardVariable<float> Distance;
    [SerializeReference] public BlackboardVariable<float> Threshold;

    protected override Status OnStart()
    {
        if (Distance == null || Threshold == null)
        {
            Debug.LogError($"[CheckDistance] 변수 누락! Distance: {Distance != null}, Threshold: {Threshold != null}");
            return Status.Failure;
        }

        // 🚨 [강제 읽기] 유니티 비헤이비어 바인딩 버그 우회!
        float actualDistance = Distance.Value;
        float actualThreshold = Threshold.Value;

        var bAgent = GameObject.GetComponent<Unity.Behavior.BehaviorGraphAgent>();
        if (bAgent != null && bAgent.BlackboardReference != null)
        {
            string distName = Distance.Name;
            string threshName = Threshold.Name;

            if (!string.IsNullOrEmpty(distName))
            {
                float bbDist;
                if (bAgent.BlackboardReference.GetVariableValue(distName, out bbDist))
                {
                    actualDistance = bbDist;
                }
            }
            if (!string.IsNullOrEmpty(threshName))
            {
                float bbThresh;
                if (bAgent.BlackboardReference.GetVariableValue(threshName, out bbThresh))
                {
                    actualThreshold = bbThresh;
                }
            }
        }

        Debug.LogWarning($"[CheckDist] 실제거리:{actualDistance:F1} <= 사거리:{actualThreshold:F1} ? => {(actualDistance <= actualThreshold ? "성공(통과)" : "실패(튕김)")}");

        // 거리가 기준치(공격 사거리 등) 이하이면 성공
        if (actualDistance <= actualThreshold)
        {
            return Status.Success;
        }

        // 기준치보다 멀면 실패
        return Status.Failure;
    }
}
