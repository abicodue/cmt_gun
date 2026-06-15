using UnityEngine;

/// <summary>
    /// 즉시 HP를 회복하는 아이템 효과 SO.
    /// SO_ConsumableData의 effectList에 드래그하여 사용한다.
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_HealHp", menuName = "RpgData/ItemEffect/HealHpEffect")]
    public class HealHpEffect : ItemEffect
    {
        [Header("=== HP 회복 설정 ===")]
        [Tooltip("즉시 회복할 HP 수치")]
        [SerializeField] private float healAmount = 10f;

        public override bool Apply(GameObject target)
        {
            if (target == null) return false;

            PlayerStatus status = target.GetComponent<PlayerStatus>();
            if (status == null)
            {
                Debug.LogWarning("[HealHpEffect] 대상에 PlayerStatus 컴포넌트가 없습니다.");
                return false;
            }

            float previousHp = status.CurrentHp;
            status.RecoverHp(healAmount);

            Debug.Log($"💚 HP 회복: {previousHp:F0} → {status.CurrentHp:F0} (+{healAmount})");
            return true;
        }
    }
