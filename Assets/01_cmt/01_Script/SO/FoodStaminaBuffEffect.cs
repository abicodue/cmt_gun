using UnityEngine;

/// <summary>
/// 음식 섭취 시 일정 시간 동안 최대 스태미나를 증가시키는 버프 효과 SO.
/// SO_ConsumableData의 effectList에 드래그하여 사용한다.
/// 
/// [발헤임 시스템] 음식을 먹으면 MaxStamina가 일시적으로 상승하며,
/// duration 경과 후 자동으로 원래대로 돌아간다.
/// </summary>
[CreateAssetMenu(fileName = "Effect_FoodStaminaBuff", menuName = "RpgData/ItemEffect/FoodStaminaBuffEffect")]
public class FoodStaminaBuffEffect : ItemEffect
{
    [Header("=== 음식 스태미나 버프 설정 ===")]
    [Tooltip("최대 스태미나에 추가될 보너스 수치")]
    [SerializeField] private float staminaBonusAmount = 30f;

    [Tooltip("버프 지속 시간 (초)")]
    [SerializeField] private float buffDuration = 120f;

    public override bool CanApply(GameObject target)
    {
        if (target == null) return false;
        PlayerStatus status = target.GetComponent<PlayerStatus>();
        if (status == null) return false;

        // 스태미나 버프가 이미 돌아가고 있다면 먹을 수 없도록 false 반환
        return !status.HasFoodStaminaBuff;
    }

    public override bool Apply(GameObject target)
    {
        if (target == null) return false;

        PlayerStatus status = target.GetComponent<PlayerStatus>();
        if (status == null)
        {
            Debug.LogWarning("[FoodStaminaBuffEffect] 대상에 PlayerStatus 컴포넌트가 없습니다.");
            return false;
        }

        status.ApplyFoodStaminaBuff(staminaBonusAmount, buffDuration);

        Debug.Log($"🍖 음식 스태미나 버프 적용! 최대스태미나 +{staminaBonusAmount}, 지속시간 {buffDuration}초");
        return true;
    }
}
