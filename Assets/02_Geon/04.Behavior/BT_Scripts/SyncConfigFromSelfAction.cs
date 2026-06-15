using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Sync Config From Self", story: "Sync [Self] data to Blackboard", category: "Action/Enemy", id: "9512d81d29bcdb8f7034b33ef6097222")]
public partial class SyncConfigFromSelfAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self; // 에러 방지용 유지
    [SerializeReference] public BlackboardVariable<float> AttackRange;
    [SerializeReference] public BlackboardVariable<float> DetectRadius;
    [SerializeReference] public BlackboardVariable<float> ChaseSpeed;
    [SerializeReference] public BlackboardVariable<float> PatrolSpeed;
    [SerializeReference] public BlackboardVariable<float> AttackCooldown;

    // 💡 1. 매 프레임 GetComponent를 하지 않도록 컨트롤러를 기억해둘 변수 (캐싱)
    private EnemyController cachedController;

    protected override Status OnStart()
    {
        // 💡 블랙보드에 Self 변수가 없어도 내장 프로퍼티(GameObject)를 쓰도록 수정!
        // 💡 2. 컨트롤러를 아직 못 찾았다면, 최초 1회만 찾아서 저장해 둠
        if (cachedController == null)
        {
            cachedController = GameObject.GetComponent<EnemyController>();
        }

        if (cachedController == null || cachedController.enemyData == null)
        {
            Debug.LogWarning("SyncConfigFromSelfAction: EnemyData is null.");
            return Status.Failure;
        }

        // 데이터 동기화
        SO_EnemyData config = cachedController.enemyData;

        DetectRadius.Value = config.detectRadius;
        ChaseSpeed.Value = config.chaseSpeed;
        PatrolSpeed.Value = config.patrolSpeed;

        // 💡 3. 사슴(중립)처럼 공격 패턴이 없는 경우를 위한 안전 장치 (에러 방지)
        if (config.attackPatterns != null && config.attackPatterns.Count > 0)
        {
            AttackRange.Value = config.attackPatterns[0].attackRange;
            AttackCooldown.Value = config.attackPatterns[0].cooldown;
        }

        // 💡 4. 값 복사는 1프레임 안에 끝나므로, Running이나 OnUpdate로 넘길 필요 없이 여기서 즉시 Success 반환!
        return Status.Success;
    }
}