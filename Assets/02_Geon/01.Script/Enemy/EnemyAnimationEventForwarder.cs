using UnityEngine;

/// <summary>
/// 자식 오브젝트(Animator가 붙어있는 모델)에서 발생하는 애니메이션 이벤트를
/// 부모 오브젝트(EnemyCombat 등 핵심 로직)로 전달하는 브릿지 스크립트.
/// </summary>
public class EnemyAnimationEventForwarder : MonoBehaviour
{
    private EnemyCombat enemyCombat;
    private BossCombat_Eikthyr bossCombat; // 보스 전용 컴포넌트 추가

    private void Awake()
    {
        // 최상위 혹은 부모 객체에 있는 EnemyCombat 컴포넌트를 찾아옵니다.
        enemyCombat = GetComponentInParent<EnemyCombat>();
        bossCombat = GetComponentInParent<BossCombat_Eikthyr>(); // 보스인 경우 찾아옴

        if (enemyCombat == null && bossCombat == null)
        {
            Debug.LogWarning($"[EnemyAnimationEventForwarder] 부모 객체에서 전투 컴포넌트(EnemyCombat 또는 BossCombat)를 찾을 수 없습니다! ({gameObject.name})");
        }
    }

    /// <summary>
    /// 애니메이션 타격 프레임에 호출되는 이벤트
    /// </summary>
    public void EnableAttack()
    {
       
    }

    /// <summary>
    /// 타격 판정 종료 프레임 (유니티 에러 방지용)
    /// </summary>
    public void DisableAttack()
    {
        Debug.Log("[디버그] 1. 애니메이션 이벤트(DisableAttack)가 발생했습니다!");
        if (bossCombat != null)
        {
            // 보스용 근접 공격 실행
            Debug.Log("[디버그] 2. BossCombat으로 이벤트를 전달합니다.");
            bossCombat.OnMeleeRamEvent();
        }
        else if (enemyCombat != null)
        {
            // 일반 몬스터용 거리 기반 데미지 로직 실행
            enemyCombat.OnMeleeAttackEvent();
        }
        else
        {
            Debug.LogError("[디버그] 전투 컴포넌트(EnemyCombat 또는 BossCombat)를 찾을 수 없습니다!");
        }
    }

    /// <summary>
    /// 공격 모션 완전 종료 (유니티 에러 방지용)
    /// </summary>
    public void EndAttack()
    {
        // 방법 A(거리 기반)에서는 추가 로직이 필요하지 않으므로 비워둡니다.
    }

    /// <summary>
    /// 원거리 공격(활 발사) 이벤트 포워딩
    /// </summary>
    public void OnRangedAttackEvent()
    {
        if (enemyCombat != null)
        {
            enemyCombat.OnRangedAttackEvent();
        }
    }

    /// <summary>
    /// 활시위 당기기 시작 (가짜 화살 장전) 이벤트 포워딩
    /// </summary>
    public void OnDrawBowEvent()
    {
        if (enemyCombat != null)
        {
            enemyCombat.OnDrawBowEvent();
        }
    }

    /// <summary>
    /// 보스 원거리 번개 발사 전조(차징) 이펙트 포워딩
    /// </summary>
    public void OnChargeStartEvent()
    {
        if (bossCombat != null)
        {
            bossCombat.OnChargeStartEvent();
        }
    }

    /// <summary>
    /// 보스 광역기(AoE) 전조(차징) 이펙트 포워딩
    /// </summary>
    public void OnAoEChargeStartEvent()
    {
        if (bossCombat != null)
        {
            bossCombat.OnAoEChargeStartEvent();
        }
    }

    /// <summary>
    /// 보스 전방 번개 빔 발사 이벤트 포워딩
    /// </summary>
    public void OnFrontLightningEvent()
    {
        if (bossCombat != null)
        {
            bossCombat.OnFrontLightningEvent();
        }
    }

    /// <summary>
    /// 보스 광역 벼락 폭발 이벤트 포워딩
    /// </summary>
    public void OnAoEStompEvent()
    {
        if (bossCombat != null)
        {
            bossCombat.OnAoEStompEvent();
        }
    }
    /// <summary>
    /// 애니메이션 이벤트 발소리 포워딩 (걷기/뛰기)
    /// </summary>
    public void OnFootstepEvent()
    {
        EnemyController controller = GetComponentInParent<EnemyController>();
        if (controller != null)
        {
            controller.PlayFootstepSound();
        }
    }
}
