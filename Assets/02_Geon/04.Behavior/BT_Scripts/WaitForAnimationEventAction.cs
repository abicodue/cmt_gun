using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Wait For Ranged Attack Event", story: "Wait until the attack animation triggers OnRangedAttackEvent", category: "Action/Enemy", id: "WaitForRangedAttackEvent_Action_1")]
public partial class WaitForAnimationEventAction : Action
{
    private EnemyCombat cachedCombat;

    protected override Status OnStart()
    {
        // 최상단 또는 현재 오브젝트에서 EnemyCombat 컴포넌트 캐싱
        if (cachedCombat == null)
        {
            cachedCombat = GameObject.GetComponent<EnemyCombat>();
        }

        if (cachedCombat == null)
        {
            Debug.LogWarning("[WaitForAnimationEventAction] EnemyCombat 컴포넌트를 찾을 수 없습니다.");
            return Status.Failure; // 컴포넌트가 없으면 무한 대기를 막기 위해 즉시 실패 반환
        }

        // 혹시 이전에 남아있던 플래그가 있다면 깔끔하게 초기화
        cachedCombat.isRangedAttackReady = false;
        
        // 플래그가 켜질 때까지 실행(Running) 상태 돌입
        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (cachedCombat == null) return Status.Failure;

        // EnemyCombat 스크립트에 있는 플래그가 true가 되었는지 매 프레임 확인
        if (cachedCombat.isRangedAttackReady)
        {
            // 발사가 승인되었으므로 다음 공격을 위해 다시 false로 닫아둠
            cachedCombat.isRangedAttackReady = false;
            
            // 대기를 종료하고 다음 노드(Fire Projectile)로 넘어가도록 Success 반환
            return Status.Success;
        }

        // 💡 대기하는 동안(시위를 당기는 동안) 플레이어를 부드럽게 쳐다보도록 강제 회전!
        EnemyController controller = GameObject.GetComponent<EnemyController>();
        if (controller != null && controller.PlayerTransform != null)
        {
            Vector3 lookDir = controller.PlayerTransform.position - GameObject.transform.position;
            lookDir.y = 0;
            if (lookDir.sqrMagnitude > 0.001f)
            {
                GameObject.transform.rotation = Quaternion.Slerp(GameObject.transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 5f);
            }
        }

        // 아직 애니메이션 이벤트가 도달하지 않았으면 계속 대기
        return Status.Running;
    }
}
