using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Check Bool Condition", story: "Check if [Variable] is [ExpectedValue]", category: "Action/Custom Conditions", id: "CheckBool_Custom_1")]
public partial class CheckBoolConditionAction : Action
{
    [SerializeReference] public BlackboardVariable<bool> Variable;
    [SerializeReference] public BlackboardVariable<bool> ExpectedValue = new BlackboardVariable<bool>(true);

    protected override Status OnStart()
    {
        // 변수가 할당되지 않았으면 즉시 실패
        if (Variable == null) return Status.Failure;

        // 🚨 [강제 읽기] 유니티 비헤이비어 바인딩 버그 우회!
        // 노드의 Variable.Value는 바인딩이 깨져서 항상 초기값(false)을 반환할 수 있으므로,
        // BehaviorGraphAgent의 블랙보드에서 직접 변수 이름으로 값을 꺼내옵니다.
        bool actualValue = Variable.Value; // 기본값 (바인딩이 정상이면 이걸 씀)

        var bAgent = GameObject.GetComponent<Unity.Behavior.BehaviorGraphAgent>();
        if (bAgent != null && bAgent.BlackboardReference != null)
        {
            string varName = Variable.Name;
            if (!string.IsNullOrEmpty(varName))
            {
                bool bbValue;
                bool getSuccess = bAgent.BlackboardReference.GetVariableValue(varName, out bbValue);
                // Debug.Log($"[CheckBool] 노드에서 직접 {varName} 읽기 시도 - 성공여부:{getSuccess}, 읽은값:{bbValue}");
                if (getSuccess)
                {
                    actualValue = bbValue;
                }
            }
        }

        // Debug.Log($"[CheckBool] 변수:{Variable.Name}, 블랙보드값:{actualValue}, 기대값:{ExpectedValue.Value}, 결과:{(actualValue == ExpectedValue.Value ? "통과!" : "실패")}");

        if (actualValue == ExpectedValue.Value)
        {
            return Status.Success;
        }

        return Status.Failure;
    }
}
