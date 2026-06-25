using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "SenseTarget", story: "SenseTarget", category: "Enemy AI", id: "c83e18923c85f22dbcc9ca3e28f3e21f")]
public partial class SenseTargetAction : Action
{
    // 💡 조장님의 공용 블랙보드 변수들에 완벽 매칭! (오타 LastKnowPosition 유지)
    [SerializeReference] public BlackboardVariable<GameObject> Target;
    [SerializeReference] public BlackboardVariable<bool> CanSeeTarget;
    [SerializeReference] public BlackboardVariable<float> DistanceToTarget;
    [SerializeReference] public BlackboardVariable<Vector3> LastKnownPosition;

    // 최적화를 위해 컨트롤러를 담아둘 방
    private EnemyController controller;
    // 💡 블랙보드 바인딩이 안 될 경우를 대비한 직접 캐싱용
    private UnityEngine.GameObject cachedPlayer;

    protected override Status OnStart()
    {
        // OnUpdate에서 매번 찾지 않고, 노드가 시작될 때 딱 한 번만 찾아옵니다! (성능 최적화)
        controller = GameObject.GetComponent<EnemyController>();

        // 💡 블랙보드의 Target이 비어있다면, 노드가 직접 플레이어를 찾아서 꽂아넣습니다!
        if (Target.Value == null)
        {
            cachedPlayer = FindPlayerInScene();
            if (cachedPlayer != null)
            {
                Target.Value = cachedPlayer;
                // Debug.Log("[SenseTarget] 블랙보드 Target이 비어있어서 직접 플레이어를 찾아 할당했습니다!");
            }
        }

        return Status.Running;
    }

    /// <summary>
    /// 씬에서 플레이어를 태그 → 컴포넌트 순서로 탐색합니다.
    /// </summary>
    private UnityEngine.GameObject FindPlayerInScene()
    {
        // 1차: 확실한 조작/이동 주체인 PlayerController3D를 모두 찾고 진짜(PersistentRoot 소속)를 가려냅니다.
        var controllers = UnityEngine.Object.FindObjectsByType<PlayerController3D>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None);
        UnityEngine.GameObject bestPlayer = null;
        foreach (var c in controllers)
        {
            bestPlayer = c.gameObject;
            if (c.transform.root.name == "PersistentRoot")
            {
                break; // PersistentRoot에 속한 녀석이 100% 진짜 플레이어!
            }
        }
        if (bestPlayer != null) return bestPlayer;

        // 2차: 못 찾았을 경우에만 Player 태그로 탐색
        UnityEngine.GameObject player = UnityEngine.GameObject.FindGameObjectWithTag("Player");
        if (player != null) return player;

        return null;
    }

    protected override Status OnUpdate()
    {
        if (controller == null)
        {
            Debug.LogWarning("[SenseTarget] EnemyController를 찾을 수 없습니다!");
            return Status.Failure;
        }

        // 💡 Target이 여전히 비어있으면 한 번 더 시도
        if (Target.Value == null)
        {
            cachedPlayer = FindPlayerInScene();
            if (cachedPlayer != null)
            {
                Target.Value = cachedPlayer;
            }
            else
            {
                if (CanSeeTarget != null) CanSeeTarget.Value = false;
                if (DistanceToTarget != null) DistanceToTarget.Value = 9999f;
                return Status.Success;
            }
        }

        Transform self = GameObject.transform;
        Transform target = Target.Value.transform;

        // 💡 [추가] 플레이어가 이미 사망했다면(시체라면) 즉시 시야에서 제외하고 어그로를 풉니다!
        IDamageable targetDamageable = target.GetComponent<IDamageable>();
        if (targetDamageable != null && targetDamageable.IsDead)
        {
            if (CanSeeTarget != null) CanSeeTarget.Value = false;
            if (DistanceToTarget != null) DistanceToTarget.Value = 9999f;
            Target.Value = null; // 블랙보드 타겟 초기화
            return Status.Success;
        }

        // 💡 SO_EnemyData에 통합해둔 기획 데이터를 컨트롤러를 통해 직접 꺼내옵니다.
        float detectRadius = controller.enemyData.detectRadius;
        float viewAngle = controller.enemyData.viewAngle;
        LayerMask obstacleLayer = controller.enemyData.obstacleLayer;

        // 1. 거리 계산
        Vector3 toTarget = target.position - self.position;
        float distance = toTarget.magnitude;
        if (DistanceToTarget != null) DistanceToTarget.Value = distance; // 블랙보드 즉시 갱신

        bool visible = false;

        // 2. 시야 로직 (거리 -> 각도 -> 장애물)
        if (distance <= detectRadius)
        {
            Vector3 flatDirection = toTarget;
            flatDirection.y = 0f;

            float angle = Vector3.Angle(self.forward, flatDirection.normalized);

            if (angle <= viewAngle * 0.5f)
            {
                // 눈높이(1.5f)에서 가슴팍(1.0f)으로 레이캐스트
                Vector3 origin = self.position + Vector3.up * 1.5f;
                Vector3 dir = (target.position + Vector3.up * 1.0f - origin).normalized;

                RaycastHit[] hits = Physics.RaycastAll(origin, dir, distance, obstacleLayer);
                bool blocked = false;
                foreach (var h in hits)
                {
                    // 자기 자신이나 플레이어를 맞춘 경우는 장애물이 아님!
                    if (h.collider.gameObject == self.gameObject || h.collider.transform.IsChildOf(self) ||
                        h.collider.gameObject == target.gameObject || h.collider.transform.IsChildOf(target))
                    {
                        continue;
                    }

                    blocked = true;
                    // Debug.Log($"[SenseTarget] 시야 차단됨! 가려진 물체: {h.collider.gameObject.name}");
                    break;
                }
                
                if (!blocked)
                {
                    visible = true;
                    // Debug.Log($"[SenseTarget] 조건 모두 만족! (거리:{distance:F1}/{detectRadius}, 각도:{angle:F1}/{viewAngle * 0.5f}) -> 발견!");
                }
            }
            else
            {
                // Debug.Log($"[SenseTarget] 거리 만족, 각도 실패 (내 각도:{angle:F1} / 허용각도:{viewAngle * 0.5f})");
            }
        }
        else
        {
            // Debug.Log($"[SenseTarget] 거리 실패 (거리:{distance:F1} / 탐지사거리:{detectRadius})");
        }

        // 💡 [추가] 피격으로 인한 강제 시야 확보 (Passive 몬스터용)
        if (controller.enemyData.faction == Faction.Passive && controller.IsHitAggro)
        {
            visible = true;
            // Debug.Log($"[SenseTarget] 피격으로 인한 강제 시야 확보!");
        }

        // 3. 블랙보드 결과 동기화
        if (CanSeeTarget != null) CanSeeTarget.Value = visible;

        if (visible && LastKnownPosition != null)
        {
            LastKnownPosition.Value = target.position;
        }

        // 🚨 [강제 주입] 유니티 비헤이비어 프리뷰 버그로 인한 바인딩 실패를 막기 위해
        // BehaviorGraphAgent의 블랙보드에 직접 접근하여 하드코딩으로 때려 박습니다!
        var bAgent = GameObject.GetComponent<Unity.Behavior.BehaviorGraphAgent>();
        if (bAgent != null && bAgent.BlackboardReference != null)
        {
            bAgent.BlackboardReference.SetVariableValue("CanSeeTarget", visible);
            bAgent.BlackboardReference.SetVariableValue("DistanceToTarget", distance);
            if (visible)
            {
                bAgent.BlackboardReference.SetVariableValue("LastKnownPosition", target.position);
            }
        }

        return Status.Success;
    }
}
