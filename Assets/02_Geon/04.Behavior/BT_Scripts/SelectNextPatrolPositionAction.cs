using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Select Next Patrol Position", story: "Select next patrol position from [Self] into [CurrentPatrolPosition] and [CurrentPatrolIndex]", category: "Action/Enemy", id: "select_next_patrol_pos_01")]
public partial class SelectNextPatrolPositionAction : Action
{
    [Tooltip("다음 목적지로 설정될 좌표")]
    [SerializeReference] public BlackboardVariable<Vector3> CurrentPatrolPosition;

    [Tooltip("현재 목적지의 순번(인덱스)")]
    [SerializeReference] public BlackboardVariable<int> CurrentPatrolIndex;

    [Tooltip("몬스터 자신 (에러 방지용)")]
    [SerializeReference] public BlackboardVariable<GameObject> Self;

    protected override Status OnStart()
    {
        // 💡 블랙보드에 Self 변수가 없어도 내장 GameObject를 쓰도록 수정
        // 2. 몬스터 몸통에서 EnemyController와 데이터(SO) 가져오기
        EnemyController enemyController = GameObject.GetComponent<EnemyController>();
        if (enemyController == null || enemyController.EnemyData == null || !enemyController.EnemyData.HasPatrolPoints)
            return Status.Failure;

        // 좌표 리스트 가져오기 (배열 형태라고 가정)
        var patrolPoints = enemyController.EnemyData.GetPatrolPosition;
        int totalPoints = patrolPoints.Length; // 리스트(List)라면 .Count 를 쓰세요!

        if (totalPoints == 0) return Status.Failure;

        // 3. 현재 인덱스에 해당하는 좌표를 블랙보드 변수에 쏙 넣어주기
        CurrentPatrolPosition.Value = patrolPoints[CurrentPatrolIndex.Value];

        // 4. 💡 핵심 방어 코드: 다음 인덱스 계산 (끝에 도달하면 0으로 순환!)
        CurrentPatrolIndex.Value = (CurrentPatrolIndex.Value + 1) % totalPoints;

        // 5. 1프레임 만에 연산이 끝났으므로 즉시 Success 반환!
        return Status.Success;
    }
}