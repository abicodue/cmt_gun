using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Get Random Patrol Position", story: "Get random position around [Center] within [Radius] and save to [Result]", category: "Enemy AI", id: "518b078c743f9873d72bc2c949fb877d")]
public partial class GetRandomPatrolPositionAction : Action
{
    [Tooltip("기준이 될 중심점 (보통 몬스터 자신 혹은 시작 위치)")]
    [SerializeReference] public BlackboardVariable<Vector3> Center;

    [Tooltip("배회 반경 (얼마나 멀리까지 갈 것인가)")]
    [SerializeReference] public BlackboardVariable<float> Radius;

    [Tooltip("찾아낸 랜덤 좌표를 저장할 변수")]
    [SerializeReference] public BlackboardVariable<Vector3> Result;

    protected override Status OnStart()
    {
        // Debug.Log("🚨 [GetRandom] 순찰 노드 진입 성공!! (Condition 통과함)");
        
        // 💡 Center 변수가 비어있다면, 자기 자신(몬스터 몸통)을 중심으로 삼도록 방어 코드 추가
        // Center가 Vector3로 변경되었기 때문에 null 체크 로직 수정
        Vector3 origin = Center != null ? Center.Value : GameObject.transform.position;

        // 💡 1. PatrolRadius 값이 0으로 들어오는 버그 원천 차단 (최소 10 보장)
        float actualRadius = Radius.Value > 1f ? Radius.Value : 10f;

        // 2. 내 위치를 기준으로 반경 내의 랜덤한 방향을 하나 찌릅니다.
        // 💡 순찰 시작 전에 확실하게 에이전트를 깨웁니다!
        UnityEngine.AI.NavMeshAgent agent = GameObject.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }

        Vector3 randomDir = UnityEngine.Random.insideUnitSphere * actualRadius;
        randomDir += origin;

        // 3. 그 방향에서 가장 가까운 걸어갈 수 있는 땅(NavMesh)을 찾습니다.
        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDir, out hit, actualRadius * 2f, NavMesh.AllAreas))
        {
            Result.Value = hit.position; // 찾은 좌표를 블랙보드에 저장!
            return Status.Success;
        }

        Debug.LogWarning($"[GetRandom] NavMesh 땅을 찾을 수 없습니다! 반경(Radius): {actualRadius}, origin: {origin}");
        return Status.Failure; // 땅을 못 찾았으면 실패
    }
}