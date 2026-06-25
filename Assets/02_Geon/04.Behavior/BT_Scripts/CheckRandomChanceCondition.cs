using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Behavior.Condition(name: "Check Random Chance", story: "Return true with [Percentage] % chance", category: "Conditions", id: "f1e2d3c4-b5a6-9876-5432-1a2b3c4d5e6f")]
public partial class CheckRandomChanceCondition : Condition
{
    [Tooltip("0 ~ 100 사이의 확률 값을 입력하세요.")]
    [SerializeReference] public BlackboardVariable<float> Percentage;

    public override bool IsTrue()
    {
        // 0부터 100 사이의 랜덤 값을 뽑아서 설정한 퍼센트 확률보다 낮으면 성공(True)
        return UnityEngine.Random.Range(0f, 100f) <= Percentage.Value;
    }
}
