using UnityEngine;

public enum ArmorType
    {
        Helmet,
        Chestplate,
        Leggings,
        Boots
    }

    [CreateAssetMenu(fileName = "Armor_New", menuName = "RpgData/ArmorData", order = 4)]
    public class SO_ArmorData : SO_ItemData
    {
        [Header("=== 방어 장비 전용 속성 ===")]
        public ArmorType armorType;

        [Tooltip("기본 방어력 수치")]
        public int armorDefense;

        [Header("=== 내구도 설정 ===")]
        [Tooltip("이 장비가 가질 수 있는 최대 내구도 수치")]
        public int maxDurability = 100;
    }
