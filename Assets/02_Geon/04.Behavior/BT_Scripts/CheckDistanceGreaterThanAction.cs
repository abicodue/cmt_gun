using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Check Distance Greater Than", story: "Check if [Distance] is > [Threshold]", category: "Action/Custom Conditions", id: "CheckDistGreater_Custom_1")]
public partial class CheckDistanceGreaterThanAction : Action
{
    [SerializeReference] public BlackboardVariable<float> Distance;
    [SerializeReference] public BlackboardVariable<float> Threshold;

    protected override Status OnStart()
    {
        if (Distance == null || Threshold == null) return Status.Failure;

        // 거리가 기준치(공격 사거리 등)보다 크면 성공 (즉, 닿지 않았으므로 추적해야 함)
        if (Distance.Value > Threshold.Value)
        {
            return Status.Success;
        }

        // 기준치 이하라면 실패
        return Status.Failure;
    }
}
