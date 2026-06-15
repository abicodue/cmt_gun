using UnityEngine;

/// <summary>
    /// 즉시 스태미나를 회복하는 아이템 효과 SO.
    /// SO_ConsumableData의 effectList에 드래그하여 사용한다.
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_RecoverStamina", menuName = "RpgData/ItemEffect/RecoverStaminaEffect")]
    public class RecoverStaminaEffect : ItemEffect
    {
        [Header("=== 스태미나 회복 설정 ===")]
        [Tooltip("즉시 회복할 스태미나 수치")]
        [SerializeField] private float staminaAmount = 15f;

        public override bool Apply(GameObject target)
        {
            if (target == null) return false;

            PlayerStatus status = target.GetComponent<PlayerStatus>();
            if (status == null)
            {
                Debug.LogWarning("[RecoverStaminaEffect] 대상에 PlayerStatus 컴포넌트가 없습니다.");
                return false;
            }

            float previousStamina = status.CurrentStamina;
            status.RecoverStamina(staminaAmount);

            Debug.Log($"⚡ 스태미나 회복: {previousStamina:F0} → {status.CurrentStamina:F0} (+{staminaAmount})");
            return true;
        }
    }
