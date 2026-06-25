using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Fire Projectile", story: "Fire projectile from SO_EnemyData at [Target]", category: "Action/Enemy", id: "FireProjectile_Action_1")]
public partial class FireProjectileAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Target;

    private EnemyController cachedController;

    protected override Status OnStart()
    {
        // 1. 타겟이 없으면 실패
        if (Target == null || Target.Value == null)
        {
            Debug.LogWarning("[FireProjectileAction] 타겟이 설정되지 않았습니다.");
            return Status.Failure;
        }

        // 2. 컨트롤러 캐싱 (최초 1회만)
        if (cachedController == null)
        {
            cachedController = GameObject.GetComponent<EnemyController>();
        }

        if (cachedController == null || cachedController.enemyData == null)
        {
            Debug.LogWarning("[FireProjectileAction] EnemyController 또는 SO_EnemyData를 찾을 수 없습니다.");
            return Status.Failure;
        }

        SO_EnemyData config = cachedController.enemyData;

        // 3. 공격 패턴 가져오기 (첫 번째 패턴의 투사체 데이터 활용)
        if (config.attackPatterns == null || config.attackPatterns.Count == 0)
        {
            Debug.LogWarning($"[FireProjectileAction] {config.enemyName}의 공격 패턴이 비어있습니다.");
            return Status.Failure;
        }

        EnemyAttackPattern pattern = config.attackPatterns[0];

        if (pattern.projectilePrefab == null)
        {
            Debug.LogWarning($"[FireProjectileAction] {config.enemyName}의 패턴({pattern.patternName})에 투사체 프리팹이 등록되지 않았습니다.");
            // 프리팹이 없더라도 공격 시도 자체는 한 것으로 간주하여 Success (BT가 막히지 않도록)
            return Status.Success; 
        }

        Transform selfTransform = GameObject.transform;
        Transform targetTransform = Target.Value.transform;

        // 💡 4. 투사체 생성 위치: EnemyCombat에 등록된 FirePoint 활용
        EnemyCombat combat = cachedController.GetComponent<EnemyCombat>();
        Vector3 spawnPosition = (combat != null && combat.firePoint != null)
            ? combat.firePoint.position
            : selfTransform.position + Vector3.up * 1.5f;
        
        // 💡 타겟의 정중앙을 완벽하게 조준 (CapsuleCollider 중앙값 활용)
        Vector3 targetAimPosition = targetTransform.position;
        Collider targetCol = Target.Value.GetComponent<Collider>();
        if (targetCol != null)
        {
            targetAimPosition = targetCol.bounds.center;
        }
        else
        {
            targetAimPosition += Vector3.up * 1.2f;
        }
        
        // 발사 방향 계산
        Vector3 aimDirection = (targetAimPosition - spawnPosition).normalized;
        Quaternion spawnRotation = Quaternion.LookRotation(aimDirection);

        // 💡 몬스터 본체도 타겟을 바라보게 회전 (Y축만 적용하여 위아래로 기울어지는 것 방지)
        Vector3 lookDirection = aimDirection;
        lookDirection.y = 0f;
        if (lookDirection.sqrMagnitude > 0.001f)
        {
            selfTransform.rotation = Quaternion.LookRotation(lookDirection);
        }

        // 💡 5. 다중 풀링 시스템에서 투사체 가져오기 (Instantiate 대체)
        GameObject projectile = null;
        string poolName = pattern.projectilePrefab.name; // 프리팹 이름을 키값으로 사용

        if (EnemyObjectPoolManager.Instance != null)
        {
            // 새 매니저에게 자신의 화살 이름을 알려주고 꺼내옴
            projectile = EnemyObjectPoolManager.Instance.GetObject(poolName);
            if (projectile != null)
            {
                projectile.transform.position = spawnPosition;
                projectile.transform.rotation = spawnRotation;
            }
        }
        
        // 씬에 풀 매니저가 없거나 해당 화살 풀이 없으면 임시로 직접 생성 (안전장치)
        if (projectile == null)
        {
            projectile = UnityEngine.Object.Instantiate(pattern.projectilePrefab, spawnPosition, spawnRotation);
            projectile.name = poolName; // 나중에 헷갈리지 않게 이름 통일
        }

        // 💡 6. ProjectileBase 초기화 (수명, 데미지 전달용)
        ProjectileBase projBase = projectile.GetComponent<ProjectileBase>();
        if (projBase != null)
        {
            projBase.Initialize(pattern.damage, GameObject.gameObject);
        }

        // 💡 7. 물리 속도(linearVelocity) 적용
        Rigidbody projectileRb = projectile.GetComponent<Rigidbody>();
        if (projectileRb != null)
        {
            projectileRb.linearVelocity = spawnRotation * Vector3.forward * pattern.projectileSpeed;
        }

        Debug.Log($"[{config.enemyName}] 투사체 발사! (패턴: {pattern.patternName}, 속도: {pattern.projectileSpeed})");

        // 발사 즉시 종료 (애니메이션 대기는 Wait 노드나 별도의 타이머로 처리)
        return Status.Success;
    }
}
