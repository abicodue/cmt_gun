using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Trigger Animator State", story: "Set trigger [TriggerName] on [Target] Animator", category: "Action/Animation", id: "d3e4f5g6-h7i8-j9k0-l1m2-n3o4p5q6r7s8")]
public partial class TriggerAnimatorAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Target;
    [SerializeReference] public BlackboardVariable<string> TriggerName;

    private Animator _animator;

    protected override Status OnStart()
    {
        if (Target.Value == null)
        {
            Debug.LogError("[TriggerAnimator] Target(보스 오브젝트) 연결이 누락되었습니다!");
            return Status.Failure;
        }

        _animator = Target.Value.GetComponentInChildren<Animator>();

        if (_animator != null && !string.IsNullOrEmpty(TriggerName.Value))
        {
            Debug.LogWarning($"[TriggerAnimator] 애니메이터에 트리거 발동 요청 됨! 파라미터 이름: '{TriggerName.Value}'");
            _animator.SetTrigger(TriggerName.Value);
            return Status.Success;
        }
        else
        {
            Debug.LogError($"[TriggerAnimator] 실패! Animator 존재 여부: {_animator != null}, 트리거 이름: '{TriggerName?.Value}'");
        }

        return Status.Failure;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }
}
