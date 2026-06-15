using UnityEngine;

public enum ConsumableType
    {
        HpPotion,
        StaminaPotion,
        Arrow 
    }

    [CreateAssetMenu(fileName = "Consumable_New", menuName = "RpgData/ConsumableData", order = 3)]
    public class SO_ConsumableData : SO_ItemData 
    {
        [Header("=== 소모성 전용 속성 ===")]
        public ConsumableType consumableType;

        [Tooltip("사용 시 순차적으로 발동될 효과 리스트 (SO 에셋 드래그)")]
        public ItemEffect[] effectList;
    }
